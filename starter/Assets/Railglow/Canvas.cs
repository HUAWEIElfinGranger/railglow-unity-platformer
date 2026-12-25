using System;
using System.Collections.Generic;
namespace Railglow
{
    /// Original 480x270 pixel art. One cached district, one ARGB drawing buffer.
    public sealed class Canvas
    {
        const int W=Game.W,H=Game.H;
        const int Ink=0x101529, Paper=0xfff4ca, Gold=0xffc04f, Rose=0xff5678, Aqua=0x60ffee, Pale=0xadced4;
        public int[] Pixels=new int[W*H];
        int[] sky=new int[W*H];
        int pano=-1;
        uint seed;
        int R(int max){seed=unchecked(1664525u*seed+1013904223u);return (int)((seed>>8)%(uint)max);}
        public static int Mix(int a,int b,int p){
            int u=256-p;
            return ((((a&0xff00ff)*u+(b&0xff00ff)*p)>>8)&0xff00ff)|((((a&0xff00)*u+(b&0xff00)*p)>>8)&0xff00);
        }
        public void Dot(int x,int y,int c){if((uint)x<W&&(uint)y<H)Pixels[y*W+x]=c|(-16777216);}
        public void Box(int x,int y,int w,int h,int c){
            int y0=Math.Max(0,y),y1=Math.Min(H,y+h),x0=Math.Max(0,x),x1=Math.Min(W,x+w);
            int rgba=c|(-16777216);
            for(int v=y0;v<y1;v++){int end=v*W+x1;for(int a=v*W+x0;a<end;a++)Pixels[a]=rgba;}
        }
        void Glow(int x,int y,int r,int c,int power){
            for(int a=Math.Max(0,y-r);a<=Math.Min(H-1,y+r);a++)
            for(int b=Math.Max(0,x-r);b<=Math.Min(W-1,x+r);b++){
                int v=r*r-(a-y)*(a-y)-(b-x)*(b-x);
                if(v>0){int u=v*power/(r*r);Dot(b,a,Mix(Pixels[b+a*W],c,u*u/power));}
            }
        }
        void Line(int x,int y,int a,int b,int c){
            int n=Math.Max(1,Math.Max(Math.Abs(a-x),Math.Abs(b-y)));
            for(int i=0;i<=n;i++)Dot(x+(a-x)*i/n,y+(b-y)*i/n,c);
        }
        void Rim(int x,int y,int w,int h,int c){Box(x+2,y,w-4,h,c);Box(x,y+2,w,h-4,c);Box(x+1,y+1,w-2,h-2,c);}
        static readonly string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:/.-+!?<>";
        // Five-bit rows, seven rows per glyph. This alphabet is drawn here, no font imports.
        static readonly string[] Shapes={
        "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E","1F10101E10101F","1F10101E101010",
        "0F10101711110F","1111111F111111","0E04040404040E","0702020212120C","11121418141211","1010101010101F",
        "111B1515111111","11191515131111","0E11111111110E","1E11111E101010","0E11111115120D","1E11111E141211",
        "0F10100E01011E","1F040404040404","1111111111110E","11111111110A04","1111111515150A","11110A040A1111",
        "11110A04040404","1F01020408101F","0E11131519110E","040C040404040E","0E11010204081F","1E01010601011E",
        "02060A121F0202","1F10101E01011E","0E10101E11110E","1F010204080808","0E11110E11110E","0E11110F01010E",
        "00040000000400","01010204081010","00000000000606","0000001F000000","0004041F040400","04040404040004",
        "0E110102040004","02040810080402","08040201020408"};
        static int[,] glyphs=MakeGlyphs();
        static int[,] MakeGlyphs(){
            int[,] a=new int[Shapes.Length,7];
            for(int i=0;i<Shapes.Length;i++)for(int j=0;j<7;j++)a[i,j]=Convert.ToInt32(Shapes[i].Substring(j*2,2),16);
            return a;
        }
        void Text(int x,int y,string s,int c,int z=1){
            foreach(char ch in s){
                int k=Alphabet.IndexOf(Char.ToUpperInvariant(ch));
                if(k>=0)for(int j=0;j<7;j++)for(int i=0;i<5;i++)if((glyphs[k,j]&(16>>i))!=0)Box(x+i*z,y+j*z,z,z,c);
                x+=6*z;
            }
        }
        void Center(int x,int y,string s,int c,int z=1){Text(x-(s.Length*6-1)*z/2,y,s,c,z);}
        static readonly int[] SkyTop={0x181845,0x182b49,0x121239,0x281c54,0x162849,0x25163e};
        static readonly int[] SkyMid={0xb35987,0x4399a2,0x6d4aa1,0xc75672,0x45759f,0x983773};
        static readonly int[] Horizon={0xffbc76,0xffd899,0xf28ca4,0xffce78,0x75ddd9,0xff9874};
        void Skyline(int level){
            seed=(uint)(117+level*371);
            int top=SkyTop[level],mid=SkyMid[level],low=Horizon[level],sx=level%2==0?338:121;
            for(int y=0;y<H;y++){
                int col=y<100?Mix(top,mid,y*255/100):Mix(mid,low,Math.Min(255,(y-100)*255/85));
                Box(0,y,W,1,col);
            }
            for(int i=0;i<265;i++){int x=R(W),y=R(112);Dot(x,y,Mix(top,Paper,50+R(150)));
                if(i<11){Line(x-1,y,x+1,y,Pale);Line(x,y-1,x,y+1,Pale);Dot(x,y,Paper);}}
            Glow(sx,86,88,low,142);
            for(int y=-34;y<=34;y++){
                int w=(int)Math.Sqrt(34*34-y*y);
                if(y>0 && (y%6==1 || (y>=14&&y%6==2)))continue;
                Box(sx-w,86+y,2*w+1,1,Mix(0xfff2ba,0xff826b,3*(34+y)));
            }
            for(int i=0;i<40;i++){
                int x=R(510)-40,y=58+R(74),w=6+R(60);
                int c=Mix(Pixels[y*W+Math.Max(0,x)],low,35+R(80));
                Box(x,y,w,1,c);Box(x+w/3,y-2,w/2,2,c);Box(x+w/2+3,y-3,w/5,1,c);
            }
            // Three separate depth planes. Beacon masts and lit storefronts are seeded per district.
            for(int band=0;band<3;band++){
                int x=-9;
                while(x<W){
                    int wide=9+R(20+band*7);
                    int y=104+band*36+R(57)-(R(5)==0?26:0);
                    int c=Mix(Mix(mid,Ink,100+band*65),top,R(65));
                    int lit=Mix(c,low,band==2?148:88);
                    Box(x,y,wide,H-y,c);Box(x+3,y-R(10),wide/2,10,c);
                    Box(x+wide-3,y,3,H-y,Mix(c,Ink,53));
                    if(R(3)==0){
                        Box(x+6,y-19,1,19,c);Dot(x+6,y-20,Paper);
                        Box(x+4,y-10,5,10,c);Box(x+2,y-2,wide-4,2,c);
                    }
                    for(int row=y+4;row<244;row+=5)for(int xx=x+3;xx<x+wide-3;xx+=4){
                        if(R(3)==0)Box(xx,row,2,2,R(8)==0?Mix(c,Aqua,117):lit);
                    }
                    if(band>0 && R(3)==1){
                        int light=R(2)>0?0xd75b92:0x519cba;
                        Box(x+wide-4,y+9,5,20,Ink);Box(x+wide-3,y+10,3,18,light);
                        for(int j=0;j<4;j++)Box(x+wide-3,y+11+4*j,2,2,Ink);
                    }
                    x+=wide-1;
                }
            }
            for(int y=182;y<248;y++)for(int x=0;x<W;x++)Dot(x,y,Mix(Pixels[y*W+x],0x0d1326,(y-182)*3));
            for(int x=0;x<480;x++){
                int y=56+(int)(16*Math.Sin((x+25)*Math.PI/509));
                Dot(x,y,Mix(top,Ink,85));Dot(x,y-4,Mix(top,Ink,72));
                if(x%24==0){Box(x,y-4,1,8,Ink);Box(x-1,y+3,3,2,Gold);}
            }
            for(int x=0;x<W;x+=80){Box(x,224,6,32,Ink);Line(x,246,x+29,225,Ink);Line(x+1,246,x+30,225,Ink);}
            Box(0,224,480,4,Ink);Box(0,224,480,1,0x506283);
            for(int x=2;x<W;x+=12)Box(x,226,6,1,0x654652);
            Array.Copy(Pixels,sky,Pixels.Length);pano=level;
        }
        void Background(int n,int t){
            if(pano!=n)Skyline(n);else Array.Copy(sky,Pixels,sky.Length);
            int rail=((t*2+n*90)%839)-305;
            for(int j=0;j<4;j++){
                int x=rail+j*64;
                Rim(x,210,62,14,0x151932);Box(x+2,212,58,1,0xba5775);Box(x+2,220,58,1,0x72608e);
                for(int w=4;w<57;w+=8)Box(x+w,214,6,4,((j+w)%5)==2?0x916987:0xd49784);
                Box(x+62,219,2,3,Ink);if(j==3){Box(x+60,216,2,2,Paper);Glow(x+62,216,11,Gold,105);}
            }
            for(int i=0;i<68;i++){
                int x=(2465+i*97-t/3)%493,y=44+(i*157+t/5)%187;
                if(x>=0&&x<W)Dot(x,y,Mix(Pixels[y*W+x],Paper,88));
            }
        }
        void Bolt(int x,int y,int c){for(int i=0;i<5;i++){Box(x+2-i,y-4+i,3,1,c);Box(x+1-i,y+i,3,1,c);}}
        void Lamp(int x,int y,bool on,bool save){
            int c=on?Aqua:Gold;
            Glow(x,y-12,19,c,100);Box(x-1,y-9,3,9,Ink);
            for(int i=-8;i<=8;i++){
                int a=8-Math.Abs(i);
                Box(x-a,y-15+i,2*a+1,1,Ink);
                if(a>1)Box(x-a+2,y-15+i,2*a-3,1,c);
            }
            if(on){Line(x-3,y-15,x-1,y-13,Ink);Line(x-1,y-13,x+3,y-18,Ink);}
            else Bolt(x,y-15,Ink);
            if(save){Box(x+12,y-30,1,30,Ink);Box(x+13,y-30,11,8,Ink);Box(x+13,y-29,9,6,c);Box(x+16,y-27,3,2,Ink);}
        }
        void Gate(int x,int y,bool open,int t){
            int c=open?Aqua:Rose;
            Glow(x,y-19,32,c,92);
            Rim(x-14,y-37,28,37,Ink);Box(x-11,y-33,22,33,0x254062);Box(x-9,y-30,18,30,Ink);
            Box(x-10,y-30,2,30,c);Box(x+8,y-30,2,30,c);
            if(!open){
                for(int j=0;j<5;j++)Box(x-7,y-8-4*j,14,2,0x692e53);
                Box(x-3,y-14,7,5,c);Box(x-2,y-18,5,4,c);Box(x-1,y-17,3,3,Ink);
            }else{
                for(int j=0;j<4;j++)Box(x-6,y-((t/3+6*j)%23)-2,12,1,0x2f887e);
            }
            Center(x,y-35,"END",c);
        }
        void Tile(Game g,int i,int t){
            int x=g.PX(i),y=g.PY(i),w=g.Radius(i),f=g.Fuse[i],l=x-w;
            int c=g.Brittle(i)?0xff704e:0x60c2de;
            if(f==0){for(int j=0;j<5;j++)Box(l+j*w/2,y,2,1,0x98627d);return;}
            if(f>0 && f<14 && (t/2)%2==1)c=Paper;
            Box(l-1,y-1,2*w+2,10,Ink);Box(l,y,2*w,2,c);Box(l+1,y+2,2*w-2,1,Paper);
            for(int j=3;j<w*2-6;j+=9)Box(l+j,y+5,6,2,0x405276);
            Box(l+4,y+9,2*w-8,3,Ink);Box(l+8,y+12,2*w-16,2,0x233050);
            for(int j=-1;j<=1;j+=2){
                int a=x+j*(w-10);
                Box(a-4,y+11,8,5,Ink);Box(a-3,y+16,6,1,c);Box(a-1,y+18,2,(t/5+i)%4+2,c);
            }
            if(g.Brittle(i)){
                for(int j=3;j<2*w-6;j+=9)Line(l+j,y+7,l+j+4,y+4,c);
                if(f>0)Box(l,y+9,f*2*w/36,2,c);
            }
            if(Game.Bit(i)!=0)Lamp(x,y,(g.Lamps&Game.Bit(i))!=0,i==2);
            if(i==5)Gate(x,y,g.Lamps==7,t);
        }
        void Beam(int x,int t){
            Box(x-3,47,7,194,0x511f4a);Box(x-1,47,3,194,Rose);Box(x,47,1,194,0xffecae);
            for(int y=50+t%20;y<235;y+=20){Box(x-4,y,9,1,0xff7386);Dot(x-5,y-1,Gold);Dot(x+5,y-1,Gold);}
            Rim(x-7,38,15,13,Ink);Box(x-5,48,11,2,Rose);Text(x-2,40,"!",Gold);Glow(x,53,12,Rose,80);
        }
        void Courier(int x,int y,int dir,int t,bool hover,bool dash,int sx=1){
            // Sprite origin at shoe level, gold hardhat and transit pass, knitted red scarf.
            string[] suit={
             "      iiii     ",
             "    iiywwyii   ",
             "   iyywyyyyyi  ",
             "  ioyyyyyyyyoi ",
             "  ioyyyyyyyyoi ",
             " ixyyyyyyyyyyyi",
             " ioiiiiiiiiiii ",
             " ioiittttttiti ",
             "  iiitaattatai ",
             "   iittitttiti ",
             " iiirrrrrrrri  ",
             "iyyiwoooooyoi  ",
             "iooiwwoywwyoi  ",
             " iiioooyyyoi   ",
             "   iiiiiiiii   ",
             "   iwwi iwwi   ",
             "  iiiii iiiii  "};
            for(int j=0;j<12;j++){
                int h=(int)(1.7*Math.Sin((j+t/2)*.6));
                Box(x+(-4-j)*dir*sx,y+(-7+h)*sx,sx,2*sx,j<=9?Rose:Gold);
            }
            for(int i=0;i<suit.Length;i++)for(int j=0;j<suit[i].Length;j++){
                char p=suit[i][j];if(p==' ')continue;
                int c=p=='i'?Ink:p=='w'?Paper:p=='o'?0xd86c32:p=='r'?Rose:p=='a'?Aqua:p=='t'?0x234057:Gold;
                int u=(j-7)*dir,v=i-17;
                if(i>14 && (hover||dash||(t!=0 && (t/6)%2==0)) && j<7){u-=2;v-=1;}
                Box(x+u*sx,y+v*sx,sx,sx,c);
            }
        }
        void DrawTitle(int t,bool demo){
            for(int i=0;i<4;i++){
                int x=318+i*42,y=165-(int)(Math.Sin(i)*9);
                Box(x-1,y,44,64,Ink);Box(x,y,41,2,0x5893b1);
                for(int j=0;j<7;j++)Box(x+6,y+8+j*7,30,3,j%3==2?0x824956:0x293452);
            }
            Courier(386,157+(int)(Math.Sin(t*.07)*2),-1,t,false,false,4);
            for(int j=0;j<8;j++){
                int y=47+j*6;int w=13-j;
                Box(18,y,w,4,j<4?Aqua:Gold);
            }
            Text(31,28,demo?"POWER SERVICE / TRAINING BUILD":"POWER SERVICE / NIGHT LINE 06",Paper);
            Text(36,55,"RAIL",Ink,6);Text(36,51,"RAIL",Paper,6);
            Text(36,102,"GLOW",Ink,6);Text(36,98,"GLOW",Gold,6);
            Rim(28,153,258,67,Ink);
            Text(40,163,"LIGHT THREE RELAYS. REACH THE TRAM.",Paper);
            Text(40,178,demo?"PRACTICE ON ONE ROOFTOP LINE.":"DASH IN MID-AIR THROUGH RED BEAMS.",Aqua);
            Rim(39,195,121,16,Gold);Text(47,200,"ENTER  >  DEPART",Ink);
            if((t/23)%2==0)Text(166,200,">>",Gold);
            Text(303,233,"NIGHT MAINTENANCE / 01",Pale);
        }
        static readonly string[] Cues={"LAND ON THE THREE YELLOW RELAYS","JUMP - THEN DASH THROUGH RED","ORANGE TILES BREAK AFTER 0.6 S","WESTBOUND   /   HEAD LEFT","BOOST AT THE TOP OF YOUR JUMP","LAST SERVICE   /   HEAD LEFT"};
        void Hud(Game g,int t){
            Box(0,0,W,33,Ink);Box(0,33,W,1,0x664578);
            Rim(9,7,24,18,Gold);Text(15,13,"0"+(g.Level+1),Ink);
            Text(41,8,Game.Names[g.Level],Paper);
            for(int i=0;i<6;i++){int x=41+i*13;Box(x,20,11,3,i<=g.Level?Aqua:0x48506a);}
            Text(153,7,"RELAYS",Pale);
            for(int j=0;j<3;j++){
                int c=(g.Lamps&(1<<j))==0?0x634852:Gold;
                Box(154+j*12,18,9,5,c);
            }
            Text(223,12,g.Training?"TRAINING":g.Charged?"DASH OK":"CHARGING",g.Charged?Aqua:Pale);
            Text(309,12,"FALLS "+g.Falls,Pale);
            Text(396,12,(g.Tick/60).ToString("00")+"."+((g.Tick%60)*100/60).ToString("00")+" S",Paper);
            Box(0,240,W,30,Ink);Box(0,240,W,1,0x475271);
            string cue=g.Denied>0?"GATE LOCKED - LIGHT ALL THREE":g.Power==3?"POWER ON - ENTER THE TRAM GATE":Cues[g.Level];
            if(g.Shake>0)cue="RECONNECTED AT LAST SAFE PAD";
            Center(240,244,cue,g.Denied>0?Rose:Gold);
            Center(240,258,g.Training?"A D  MOVE     SPACE  JUMP     R  RETRY     P  PAUSE":"A D  MOVE     SPACE  JUMP     X  DASH     R  RETRY     P  PAUSE",Pale);
        }
        void Panel(Game g){
            bool pause=g.Scene==Game.Stopped, end=g.Scene==Game.End;
            for(int j=34;j<240;j++)for(int i=0;i<W;i++)Dot(i,j,Mix(Pixels[j*W+i],Ink,146));
            Rim(94,79,292,111,Ink);Rim(96,81,288,107,Gold);Rim(97,82,286,105,Ink);
            Center(240,93,pause?"SERVICE PAUSED":end?(g.Training?"TRAINING COMPLETE":"CITY ONLINE"):"LINE POWERED",Paper,2);
            string msg= pause?"PRESS P TO RESUME":end?"ENTER  /  NEW SHIFT":"ENTER  /  NEXT LINE";
            Center(240,121,(g.Level+1)+" / "+(g.Last+1)+"   RELAYS "+g.Power+"/3   FALLS "+g.Attempts, Aqua);
            Rim(153,140,174,18,Gold); Center(240,146,msg,Ink);
            Center(240,170,"ESC   /   RETURN TO TITLE",Pale);
        }
        public void Draw(Game g,int anim){
            bool cover=g.Scene==Game.Title;
            int n=cover?0:g.Level, t=cover?(anim%600000):g.Tick%600000;
            Background(n,t);
            if(cover){DrawTitle(t,g.Training);return;}
            for(int i=1;i<6;i++)if(g.Ray(i)!=0)Beam(g.Ray(i),t);
            for(int i=0;i<6;i++)Tile(g,i,t);
            int x=g.X/16,y=g.Y/16;
            if(!g.Charged){
                for(int j=8;j>=0;j--){
                    int a=g.TrailX[j]/16,v=g.TrailY[j]/16;
                    Box(a-4,v-10,9,2,Mix(Aqua,0x414090,23*j));Dot(a-2,v-6,Aqua);Dot(a+2,v-13,Paper);
                }
            }
            if(g.Flash>0){
                for(int j=0;j<7;j++){
                    int u=(j-3)*(13-g.Flash);
                    Box(x+u,y-2-(12-g.Flash)*(j%3+1)/2,2,2,j%2==0?Aqua:Gold);
                }
            }
            Glow(x,y-8,16,Gold,52);
            Courier(x,y,g.Dir,g.TrailX[0]!=g.X?t:0,g.Ground<0,g.Boost>0);
            if(g.Tick<75 && Math.Abs(x-g.PX(0))<9 && g.Scene==Game.Play){
                int z=g.PX(0);Center(z,g.PY(0)-36,"YOU",Paper);
                Center(z,g.PY(0)-28,g.PX(1)>z?">>>":"<<<",Gold);
            }
            Hud(g,t);
            if(g.Scene!=Game.Play)Panel(g);
        }
    }
}
