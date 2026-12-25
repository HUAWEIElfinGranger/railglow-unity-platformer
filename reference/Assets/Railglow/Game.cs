using System;
namespace Railglow
{
    /// Coordinates are 1/16 logical pixel. Positions denote the centre of the courier's feet.
    public sealed class Game
    {
        public const int Left=1, Right=2, Jump=4, Dash=8, Start=16, Pause=32, Restart=64, Home=128;
        public const int Title=0, Play=1, Stopped=2, Clear=3, End=4;
        public const int W=480,H=270,StepHz=60;
        public readonly bool Training;
        public int Scene, Level, X,Y,VY,Dir,Ground, Grace,Buffer,Boost,Tick,Lamps,Falls,Anchor,DashCount,Shake,Flash,Denied,Total,Attempts;
        public int LastLanding, Landings;
        public bool Charged;
        public int[] Fuse=new int[6],TrailX=new int[9],TrailY=new int[9];
        public static readonly string[] Names={"Foundry Row","Sky Market","The Spires","Cable Town","Relay Six","Midnight Pier"};
        // x centres, top edge, half-width, scanner position to cross on the way to this platform
        public static readonly int[,,] Floors={
          {{32,210,35,0},{108,184,30,0},{187,162,29,0},{266,181,28,0},{343,150,27,0},{434,144,45,0}},
          {{30,181,30,0},{110,155,28,0},{215,176,33,162},{288,146,24,0},{366,160,25,0},{440,130,40,0}},
          {{33,207,33,0},{136,174,27,85},{212,146,25,0},{293,168,24,0},{395,141,21,344},{458,134,22,0}},
          {{450,199,30,0},{344,161,23,396},{269,129,27,0},{185,167,24,0},{89,129,25,137},{22,148,22,0}},
          {{29,163,29,0},{111,179,21,0},{213,134,26,161},{315,167,22,264},{385,128,19,0},{458,117,22,0}},
          {{450,205,30,0},{349,159,20,400},{284,126,25,0},{184,164,20,234},{115,133,19,0},{21,101,21,68}}
        };
        public static readonly int[] Fragile={0,0,8,10,24,26};
        public int PX(int n){return Floors[Level,n,0];}
        public int PY(int n){return Floors[Level,n,1];}
        public int Radius(int n){return Floors[Level,n,2];}
        public int Ray(int n){return Training?0:Floors[Level,n,3];}
        public bool Brittle(int n){return (Fragile[Level]&(1<<n))!=0;}
        public static int Bit(int n){return n==1?1:n==2?2:n==4?4:0;}
        public int Power{get{return (Lamps&1)+((Lamps>>1)&1)+((Lamps>>2)&1);}}
        public int Last{get{return Training?0:5;}}
        public Game(bool training){Training=training;Load(0);Scene=Title;}
        void Respawn(){
            X=16*PX(Anchor); Y=16*PY(Anchor); Ground=Anchor;
            VY=Boost=Buffer=0; Grace=5;Charged=true;Dir=Math.Sign(PX(1)-PX(0));
            for(int i=0;i<6;i++)Fuse[i]=-1;
            for(int j=0;j<TrailX.Length;j++){TrailX[j]=X;TrailY[j]=Y;}
        }
        public void Load(int n){
            Level=n; Scene=Play; Lamps=Falls=Anchor=Tick=DashCount=Denied=Flash=Shake=Landings=LastLanding=0;
            Respawn();
        }
        public void Step(int keys)
        {
            if((keys&Home)!=0){Load(0);Scene=Title;Total=Attempts=0;return;}
            if(Scene==Title || Scene==End){
                if((keys&Start)!=0){Load(0);Total=Attempts=0;}
                return;
            }
            if((keys&Restart)!=0){if(Scene!=Clear)Load(Level);return;}
            if(Scene==Clear){if((keys&Start)!=0)Load(Level+1);return;}
            if((keys&Pause)!=0){Scene=Scene==Stopped?Play:Stopped;return;}
            if(Scene!=Play)return;
            Tick++;Total++;
            if(Flash>0)Flash--; if(Shake>0)Shake--;if(Denied>0)Denied--;
            for(int j=8;j>0;j--){TrailX[j]=TrailX[j-1];TrailY[j]=TrailY[j-1];}
            TrailX[0]=X;TrailY[0]=Y;
            int move=((keys&Right)!=0?1:0)-((keys&Left)!=0?1:0);
            for(int j=0;j<6;j++)if(Fuse[j]>0)Fuse[j]--;
            if(Ground>=0 && Fuse[Ground]==0)Ground=-1;
            if(Boost==0 && move!=0)Dir=move;
            if((keys&Jump)!=0)Buffer=6;
            if(Ground>=0)Grace=5;
            if(Grace>0 && Buffer>0 && Boost==0){VY=-100;Buffer=Grace=0;Ground=-1;}
            if((keys&Dash)!=0 && Charged && Ground<0 && Boost==0 && !Training){
                Charged=false;Boost=8;DashCount++;Grace=0;
            }
            int oldY=Y;
            if(Boost>0){X+=Dir*80; Boost--;}
            else{
                X+=move*36;
                VY=Math.Min(VY+5,156);
                Y+=VY;
                for(int i=1;i<6;i++){
                    if(Ray(i)!=0 && Math.Abs(X-Ray(i)*16)<=4*16){Lose();return;}
                }
                int prev=Ground; Ground=-1;
                if(VY>=0){
                    for(int i=0;i<6;i++){
                        int floor=PY(i)*16;
                        if(Fuse[i]==0 || Math.Abs(X-PX(i)*16)>(Radius(i)+3)*16 || oldY>floor || Y<floor)continue;
                        Ground=i;Y=floor;VY=0;Charged=true;
                        if(i!=prev){Landings++;LastLanding=Tick;Flash=10;}
                        if(Brittle(i)&&Fuse[i]<0)Fuse[i]=36;
                        if(i==2)Anchor=2;
                        Lamps|=Bit(i);
                        break;
                    }
                }
            }
            X=Math.Max(5*16,Math.Min((W-5)*16,X));
            if(Grace>0 && Ground<0)Grace--;
            if(Buffer>0)Buffer--;
            if(Y>282*16){Lose();return;}
            if(Ground==5 && Math.Abs(X-16*PX(5))<15*16){
                if(Lamps==7)Scene=Level==Last?End:Clear;else Denied=48;
            }
        }
        void Lose(){Falls++;Attempts++;Respawn();Shake=14;Flash=0;}
    }
}

