using System;
using System.IO;
using System.Collections.Generic;
using Railglow;

public static class Audit {
    static void Require(bool pass,string error) { if(!pass)throw new Exception(error); }
    static int[] Parse(string s) {return Array.ConvertAll(s.Split(','),Int32.Parse);}
    public static void Main(string[] args){
        Game g=new Game(false);
        g.Step(Game.Start);
        int variations=0,total=0,completed=0;
        for(int level=0;level<6;level++){
            var rows=File.ReadAllLines(Path.Combine(args[0],"route"+(level+1)+".csv"));
            var tape=new List<int>();
            int energy=0;
            Require(g.Level==level && g.Tick==0,"start");
            for(int k=1;k<rows.Length;k++){
                var val=Parse(rows[k]);tape.Add(val[1]);
                g.Step(val[1]);total++;
                int[] fields={g.Tick,val[1],g.X,g.Y,g.Ground,g.Lamps,g.Boost,g.Fuse[1],g.Fuse[3],g.Fuse[4],g.Anchor,g.Scene};
                Require(val.Length==fields.Length,"field count");
                for(int j=0;j<fields.Length;j++){
                    Require(fields[j]==val[j],"route "+(level+1)+" tick "+k+" column "+j);
                }
                if(g.Lamps!=energy){
                    Require(g.Ground==1||g.Ground==2||g.Ground==4,"invalid relay");energy=g.Lamps;
                }
            }
            Require(g.Scene==(level==5?Game.End:Game.Clear)&&g.Lamps==7&&g.Falls==0,"wrong outcome");
            int tests=0,wins=0;
            for(int k=0;k<tape.Count;k++)if((tape[k]&Game.Dash)!=0){
                foreach(int delta in new int[]{-3,-2,-1,1,2,3}){
                    Game trial=new Game(false);
                    trial.Load(level);
                    for(int i=0;i<tape.Count;i++){
                        int buttons=tape[i];if(i==k)buttons&=~Game.Dash;if(i==k+delta)buttons|=Game.Dash;
                        trial.Step(buttons);
                    }
                    if(trial.Scene==g.Scene&&trial.Falls==0&&trial.Lamps==7)wins++;
                    tests++;
                }
            }
            variations+=tests;completed+=wins;
            Console.WriteLine("Trace L"+(level+1)+" : "+g.Tick+" steps verified. Shifted dashes won "+wins+"/"+tests+".");
            g.Step(Game.Start);
        }
        Require(total==1271 && variations==60 && completed==60,"input timing");
        Console.WriteLine("PASS 1271 records / all 60 shifted dashes");
    }
}
