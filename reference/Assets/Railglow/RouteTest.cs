using System;
using System.Collections.Generic;
using System.IO;
namespace Railglow {
public static class RouteTest {
 static int total,passed;
 static void Need(bool cond,string label){
     total++;
     if(!cond)throw new InvalidOperationException("FAIL "+label);
     passed++;
 }
 // Derive a tape only from the stage layout, then reapply it to a fresh simulation.
 // Each leg starts at a platform centre, has a planned number of steering frames
 // and a precisely located 8-frame dash when its gap contains a red scanner.
 public static List<int> Plan(Game g, bool verbose){
    List<int> keys=new List<int>();
    for(int s=1;s<6;s++){
       int dx=g.PX(s)-g.PX(s-1);
       int dir=dx>0?Game.Right:Game.Left;
       int ray=g.Ray(s);
       int dashAt=ray==0?-1:(int)Math.Round((Math.Abs(g.X/16.0-ray)-20)/2.25);
       int remain=(int)Math.Round((Math.Abs(g.X/16.0-g.PX(s))-(ray!=0?40:0))/2.25);
       int start=g.Tick;
       for(int i=0;i<68;i++){
         int key=i==0?Game.Jump:0;
         if(i==dashAt)key|=Game.Dash;
         bool cruise=dashAt>=0 && i>=dashAt && i<dashAt+8;
         if(cruise||remain>0)key|=dir;
         if(!cruise)remain--;
         g.Step(key); keys.Add(key);
         if(g.Falls>0)throw new Exception("fall room "+g.Level+" hop "+s+" time "+g.Tick);
         if(g.Ground==s){
           if(verbose)Console.WriteLine("  hop {0} launch={1} dash={2} foot={3} x={4:0.00} y={5} lit={6}",s,start+1,dashAt<0?0:start+dashAt+1,g.Tick,g.X/16.0,g.Y/16,g.Power);
           break;
         }
       }
       if(g.Ground!=s)throw new Exception("miss "+g.Level+" hop "+s+" ground "+g.Ground+" "+g.X/16+" "+g.Y/16);
       if(s<5)for(int i=0;i<4;i++){g.Step(0);keys.Add(0);}
    }
    return keys;
 }
 static Game Run(int level,List<int> seq,int omit, int stop){
    Game g=new Game(false);
    g.Load(level);
    for(int j=0;j<Math.Min(seq.Count,stop);j++){
       g.Step(seq[j]&~omit);if(g.Falls>0)break;
    }
    return g;
 }
 public static int Verify(bool verbose,string folder){
    total=passed=0;
    int ticks=0,boost=0,cracks=0;
    Game all=new Game(false); Need(all.Scene==Game.Title,"boot");all.Step(Game.Start);
    for(int n=0;n<6;n++){
       Game g=new Game(false);g.Load(n);
       var tape=Plan(g,verbose);
       Need(g.Scene==(n==5?Game.End:Game.Clear),"target");
       Need(g.Power==3 && g.Anchor==2 && g.Landings==5,"switches and checkpoint");
       Need(g.Falls==0 && g.Tick==tape.Count,"route");
       ticks+=tape.Count; boost+=g.DashCount;
       int prior=-1;
       List<string> csv=new List<string>();
       csv.Add("tick,buttons,x16,y16,ground,lit,boost,fuse1,fuse3,fuse4,checkpoint,state");
       for(int j=0;j<tape.Count;j++){
          all.Step(tape[j]);
          if(all.Ground>=0&&all.Ground!=prior&&all.Brittle(all.Ground)){
            var c=Run(n,tape,0,j+1);for(int k=0;k<35;k++)c.Step(0);
            Need(c.Ground==all.Ground&&c.Fuse[c.Ground]==1,"fuse holds");
            c.Step(0);Need(c.Ground==-1 && c.Fuse[all.Ground]==0,"collapse on tick36");
            for(int k=0;k<55;k++)c.Step(0);
            Need(c.Falls==1 && c.Ground==c.Anchor && c.Lamps==all.Lamps,"post fall");cracks++;
          }
          prior=all.Ground;
          csv.Add(String.Join(",",new int[]{j+1,tape[j],all.X,all.Y,all.Ground,all.Lamps,all.Boost,all.Fuse[1],all.Fuse[3],all.Fuse[4],all.Anchor,all.Scene}));
       }
       if(folder!=null)File.WriteAllLines(Path.Combine(folder,"route"+(n+1)+".csv"),csv.ToArray());
       Need(all.Level==n&&all.Scene==g.Scene&&all.Total==ticks&&all.Attempts==0,"natural route");
       for(int mask=0;mask<7;mask++){
           var z=Run(n,tape,0,tape.Count-1);
           z.Lamps=mask;z.Step(tape[tape.Count-1]);
           Need(z.Denied>0 && z.Scene==Game.Play,"gate subsets "+n+" "+mask);
       }
       var bad=Run(n,tape,Game.Jump,tape.Count);
       Need(bad.Falls==1 && bad.Ground==0,"without jump");
       var b=Run(n,tape,Game.Dash,tape.Count);
       if(n>0)Need(b.Falls==1 && b.Ground==b.Anchor,"scanner");
       var pause=Run(n,tape,0,10);
       int px=pause.X,py=pause.Y;pause.Step(Game.Pause);
       for(int j=0;j<120;j++)pause.Step(Game.Jump|Game.Left|Game.Dash);
       Need(pause.Tick==10 && pause.X==px && pause.Y==py && pause.Scene==Game.Stopped,"freeze");
       pause.Step(Game.Pause);pause.Step(Game.Restart);
       Need(pause.Tick==0 && pause.Scene==Game.Play&&pause.Power==0&&pause.Ground==0,"restart");
       Console.WriteLine("L{0} t={1} boosts={2} no_dash_fall={3} no_jump_fall={4}",n+1,g.Tick,g.DashCount,n==0?0:b.Tick,bad.Tick);
       all.Step(Game.Start);
    }
    Need(all.Level==0&&all.Scene==Game.Play&&all.Power==0,"new game");
    Game a=new Game(false);a.Step(Game.Start);a.Step(Game.Jump);a.Step(Game.Dash);
    for(int i=0;i<9;i++)a.Step(Game.Dash);
    Need(a.DashCount==1&&!a.Charged,"no second boost before foot contact");
    a.Step(Game.Home);Need(a.Scene==Game.Title,"title");
    var s0=new Game(true);s0.Step(Game.Start);Plan(s0,false);
    Need(s0.Scene==Game.End&&s0.Lamps==7,"practice level");
    Console.WriteLine("{0}/{1} PASS. {2} ticks / {3} dashes / {4} crumbling pads / 42 gate controls",passed,total,ticks,boost,cracks);
    return passed;
 }
}
}

