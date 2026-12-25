using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace Railglow.EditorTools
{
    public static class RailBuild
    {
        const string ScenePath="Assets/Scenes/NightLine.unity";
        [MenuItem("Railglow/Verify reference")]
        public static void Verify(){
            var sc=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool opened=!sc.IsValid()||!sc.isLoaded;
            if(opened)sc=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try{
                int count=0;
                foreach(var obj in sc.GetRootGameObjects())if(obj.GetComponent<RailStation>()!=null)count++;
                if(count!=1)throw new InvalidOperationException("Expected exactly one RailStation");
                if(RouteTest.Verify(false,null)<118)throw new InvalidOperationException("Route coverage");
                var canvas=new Railglow.Canvas();
                var game=new Railglow.Game(false);game.Step(Game.Start);
                canvas.Draw(game,1);
                if(canvas.Pixels.Length!=480*270 || canvas.Pixels[0]==canvas.Pixels[480*100+200])
                    throw new InvalidOperationException("Invalid frame");
                Debug.Log("RAILGLOW_EDITOR_PASS : scene loaded, 118 checks, 480x270 prepared");
            }finally{if(opened)EditorSceneManager.CloseScene(sc,true);}
        }
        [MenuItem("Railglow/Build Windows 64")]
        public static void Build(){
            Directory.CreateDirectory("Build");
            var options=new BuildPlayerOptions{
                scenes=new[]{ScenePath},locationPathName="Build/Railglow.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None};
            string product=PlayerSettings.productName;
            int w=PlayerSettings.defaultScreenWidth,h=PlayerSettings.defaultScreenHeight;
            var mode=PlayerSettings.fullScreenMode;
            bool resize=PlayerSettings.resizableWindow;
            try{
                PlayerSettings.productName="Railglow";
                PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth=960;
                PlayerSettings.defaultScreenHeight=540;
                PlayerSettings.resizableWindow=true;
                var report=BuildPipeline.BuildPlayer(options);
                if(report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors!=0)
                    throw new InvalidOperationException("Build failed");
                Debug.Log("RAILGLOW_BUILD_PASS errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings);
            }finally{
                PlayerSettings.productName=product;
                PlayerSettings.fullScreenMode=mode;
                PlayerSettings.defaultScreenWidth=w;
                PlayerSettings.defaultScreenHeight=h;
                PlayerSettings.resizableWindow=resize;
            }
        }
    }
}

