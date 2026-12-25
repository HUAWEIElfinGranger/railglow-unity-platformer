// Copy only into the temporary project's Assets/Editor folder.
// This exercises the live scene. Input is supplied as button masks at Game.Step,
// never as injected OS keystrokes. No save data or game script is changed.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Railglow;

namespace Railglow.EditorTools {
 [InitializeOnLoad]
 public static class RailPlayCheck {
    const string Key = "Railglow.QA.Session";
    const string ScenePath="Assets/Scenes/NightLine.unity";
    const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    static int firstFrame=-1, nextLevel=-1, ticks=0, frames=0;
    static int retries=0;
    static string Root { get { return Directory.GetParent(Application.dataPath).Parent.FullName; } }
    static string Mode { get { return new DirectoryInfo(Application.dataPath).Parent.Name; } }
    static RailPlayCheck() {
        if(SessionState.GetBool(Key,false)) Subscribe();
    }
    static void Subscribe() {
        EditorApplication.update-=Pump;
        EditorApplication.update+=Pump;
        EditorApplication.playModeStateChanged-=Changed;
        EditorApplication.playModeStateChanged+=Changed;
    }
    public static void Run() {
        if(!Application.isBatchMode)throw new Exception("For temporary batch projects only.");
        if(Mode!="reference" && Mode!="starter")throw new Exception("Unexpected directory.");
        var sc=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        int count=0;
        foreach(var root in sc.GetRootGameObjects())if(root.GetComponent<RailStation>()!=null)count++;
        Check(count==1,"scene must supply one RailStation before entering Play Mode");
        SessionState.SetBool(Key,true);
        Subscribe();
        Debug.Log("RAIL_PLAY_BEGIN "+Mode+" "+Application.unityVersion);
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange phase) {
        if(!SessionState.GetBool(Key,false))return;
        if(phase==PlayModeStateChange.EnteredEditMode)Fail("Left Play Mode early");
        if(phase==PlayModeStateChange.EnteredPlayMode)Debug.Log("RAIL_PLAY_ENTERED "+Mode);
    }
    static void Check(bool good,string issue) {
        if(!good) throw new InvalidOperationException(issue);
    }
    static void Fail(string msg) {
        SessionState.EraseBool(Key);
        Debug.LogError("RAIL_PLAY_FAIL "+msg);
        EditorApplication.Exit(9);
    }
    static object Field(RailStation station,string name) {
        return typeof(RailStation).GetField(name,PrivateInstance).GetValue(station);
    }
    static void Frame(RailStation station,string tag) {
        typeof(RailStation).GetMethod("Present",PrivateInstance).Invoke(station,null);
        Texture2D tex=(Texture2D)Field(station,"image");
        Check(tex.width==480 && tex.height==270 && tex.format==TextureFormat.BGRA32,"texture dimensions or format");
        byte[] px=tex.GetRawTextureData();
        byte[] memory=(byte[])Field(station,"buffer");
        Check(px.Length==480*270*4 && memory.Length==px.Length,"invalid texture size");
        int changes=0;
        for(int n=0;n<px.Length;n++){
            Check(memory[n]==px[n],"texture upload mismatch");
            if(n>3 && px[n]!=px[n-4])changes++;
        }
        Check(changes>800,"empty drawing");
        File.WriteAllBytes(Path.Combine(Root,Mode+"-"+tag+".bgra"),px);
        frames++;
    }
    static void Pump() {
        if(!SessionState.GetBool(Key,false))return;
        try {
            if(++retries>20000)throw new TimeoutException("Play Mode never became ready");
            if(!EditorApplication.isPlaying || !Application.isPlaying || EditorApplication.isCompiling)return;
            if(firstFrame<0){firstFrame=Time.frameCount;return;}
            if(Time.frameCount<firstFrame+4)return;
            var stations=UnityEngine.Object.FindObjectsOfType<RailStation>();
            Check(stations.Length==1 && stations[0].gameObject.scene.path==ScenePath,"missing or duplicate live object");
            RailStation rs=stations[0];
            Game g=(Game)Field(rs,"state");
            bool training=Mode=="starter";
            Check(g!=null && g.Training==training && Camera.main!=null,"Awake or camera");
            if(nextLevel<0){
                if((int)Field(rs,"frame")<=0)return;
                Check(g.Scene==Game.Title,"title not shown");
                Frame(rs,"title");
                Debug.Log("RAIL_LIVE_FRAME "+Mode+" "+Time.frameCount);
                nextLevel=0;
                return;
            }
            int last=training ? 0:5;
            if(nextLevel>last) {
                Check(g.Scene==Game.End && g.Attempts==0 && g.Total==ticks,"wrong final scene or attempts");
                g.Step(Game.Start);
                Check(g.Level==0 && g.Scene==Game.Play && g.Lamps==0,"replay");
                g.Step(Game.Home);
                Check(g.Scene==Game.Title,"home");
                Check(ticks==(training?199:1271),"record count");
                SessionState.EraseBool(Key);
                EditorApplication.update-=Pump;
                Debug.Log("RAIL_PLAY_PASS "+Mode+" ticks="+ticks+" textures="+frames+" falls=0");
                EditorApplication.Exit(0);
                return;
            }
            g.Step(Game.Start);
            int i=nextLevel;
            Check(g.Level==i && g.Tick==0,"unexpected start");
            string[] lines=File.ReadAllLines(Path.Combine(Root,"qa","route"+(i+1)+".csv"));
            for(int t=1;t<lines.Length;t++){
                int[] v=Array.ConvertAll(lines[t].Split(','),Int32.Parse);
                g.Step(v[1]);
                int[] fields={g.Tick,v[1],g.X,g.Y,g.Ground,g.Lamps,g.Boost,g.Fuse[1],g.Fuse[3],g.Fuse[4],g.Anchor,g.Scene};
                if(training && t==lines.Length-1)v[11]=Game.End;
                Check(v.Length==fields.Length,"route column count");
                for(int k=0;k<fields.Length;k++)
                    if(fields[k]!=v[k])throw new Exception("route "+(i+1)+" row "+t+" col "+k+" expected "+v[k]+" got "+fields[k]);
                if(t==18){
                    int x=g.X,y=g.Y;
                    g.Step(Game.Pause);g.Step(Game.Right|Game.Jump);
                    Check(g.Tick==t && g.Scene==Game.Stopped && x==g.X && y==g.Y,"pause drift");
                    g.Step(Game.Pause);
                }
                if(t==67)Frame(rs,"line"+(i+1));
                ticks++;
            }
            Check(g.Lamps==7 && g.Falls==0 && g.Scene==(i==last?Game.End:Game.Clear),"incomplete route");
            Frame(rs,"end"+(i+1));
            Debug.Log("RAIL_ROUTE "+Mode+" "+(i+1)+" ticks="+g.Tick+" relays=3 falls=0");
            nextLevel++;
        }catch(Exception e){Fail(e.ToString());}
    }
 }
}

