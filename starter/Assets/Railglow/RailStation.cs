using System;
using UnityEngine;

namespace Railglow
{
    // The player, input tests and the small Windows preview share one Rules + Canvas implementation.
    public sealed class RailStation : MonoBehaviour
    {
        public const bool IsPractice = true;
        Game state;
        Canvas screen;
        Texture2D image;
        byte[] buffer;
        int queue, frame;
        double accumulator;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootIfEmpty(){
            if(UnityEngine.Object.FindObjectOfType<RailStation>()==null)
                new GameObject("Night Line").AddComponent<RailStation>();
        }
        void Awake(){
            var cam=Camera.main;
            if(cam==null){
                var obj=new GameObject("Transit Camera"); obj.tag="MainCamera";
                cam=obj.AddComponent<Camera>();
            }
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.cullingMask=0;
            state=new Game(IsPractice);
            screen=new Canvas();
            image=new Texture2D(Game.W,Game.H,TextureFormat.BGRA32,false);
            image.filterMode=FilterMode.Point; image.wrapMode=TextureWrapMode.Clamp;
            buffer=new byte[Game.W*Game.H*4];
            Present();
        }
        void Present(){
            screen.Draw(state,frame);
            Buffer.BlockCopy(screen.Pixels,0,buffer,0,buffer.Length);
            image.LoadRawTextureData(buffer); image.Apply(false,false);
        }
        static bool Down(KeyCode k){return Input.GetKeyDown(k);}
        void Update(){
            if(Down(KeyCode.UpArrow)||Down(KeyCode.Space))queue|=Game.Jump;
            if(Down(KeyCode.X)||Down(KeyCode.LeftShift))queue|=Game.Dash;
            if(Down(KeyCode.Return)||Down(KeyCode.KeypadEnter))queue|=Game.Start;
            if(Down(KeyCode.Escape))queue|=Game.Home;
            if(Down(KeyCode.P))queue|=Game.Pause;
            if(Down(KeyCode.R))queue|=Game.Restart;
            int move=0;
            if(Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.A))move|=Game.Left;
            if(Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.D))move|=Game.Right;
            accumulator+=Math.Min(.1,Time.unscaledDeltaTime)*Game.StepHz;
            if(accumulator<1.0)return;
            while(accumulator>=1.0){state.Step(move|queue);queue=0;accumulator-=1;frame++;}
            Present();
        }
        void OnApplicationFocus(bool hasFocus){
            if(!hasFocus && state!=null){queue=0;accumulator=0;if(state.Scene==Game.Play)state.Step(Game.Pause);}
        }
        void OnGUI(){
            if(Event.current.type!=EventType.Repaint || image==null)return;
            float s=Math.Min(Screen.width/(float)Game.W,Screen.height/(float)Game.H);
            float w=Game.W*s,h=Game.H*s;
            // Canvas index zero is upper left. UV zero in Unity is lower left.
            GUI.DrawTextureWithTexCoords(new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h),image,new Rect(0,1,1,-1),false);
        }
        void OnDestroy(){if(image!=null)Destroy(image);}
    }
}
