using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Railglow;
class RailWindow : Form {
  Game game; Railglow.Canvas view=new Railglow.Canvas();Bitmap image=new Bitmap(Game.W,Game.H,PixelFormat.Format32bppArgb);
  Timer timer=new Timer();Stopwatch wall=new Stopwatch();double elapsed;int held,oneshot,frame;
  public RailWindow(bool demo){
    Text="RAILGLOW  /  Night Line"; ClientSize=new Size(960,540); DoubleBuffered=true;
    MinimumSize=new Size(496,309); BackColor=Color.Black;StartPosition=FormStartPosition.CenterScreen;
    game=new Game(demo); KeyPreview=true; timer.Interval=8;
    timer.Tick+=delegate{
       double time=wall.Elapsed.TotalSeconds*60;
       if(time-elapsed>7)elapsed=time-7;
       if(time<elapsed+1)return;
       while(time>=elapsed+1){game.Step((held&3)|oneshot);oneshot=0;elapsed++;frame++;}
       Blit();Invalidate();
    };
    Shown+=delegate{wall.Start();timer.Start();};
  }
  void Blit(){
    view.Draw(game,frame);
    BitmapData data=image.LockBits(new Rectangle(0,0,Game.W,Game.H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
    Marshal.Copy(view.Pixels,0,data.Scan0,view.Pixels.Length);image.UnlockBits(data);
  }
  protected override void OnPaint(PaintEventArgs e){
    float s=Math.Min(ClientSize.Width/(float)Game.W,ClientSize.Height/(float)Game.H);
    int w=(int)(s*Game.W),h=(int)(s*Game.H);
    e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
    e.Graphics.DrawImage(image,new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h));
  }
  static int Map(Keys k){
    switch(k){
      case Keys.A:case Keys.Left:return Game.Left;case Keys.D:case Keys.Right:return Game.Right;
      case Keys.Space:case Keys.Up:return Game.Jump;case Keys.X:case Keys.ShiftKey:return Game.Dash;
      case Keys.Enter:return Game.Start;case Keys.P:return Game.Pause;case Keys.R:return Game.Restart;case Keys.Escape:return Game.Home;
    }return 0;
  }
  protected override bool IsInputKey(Keys k){return Map(k)!=0||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){int k=Map(e.KeyCode);if((held&k)==0)oneshot|=k;held|=k;}
  protected override void OnKeyUp(KeyEventArgs e){held&=~Map(e.KeyCode);}
  protected override void OnDeactivate(EventArgs e){held=oneshot=0;if(game.Scene==Game.Play)game.Step(Game.Pause);base.OnDeactivate(e);}
  protected override void Dispose(bool d){if(d){timer.Dispose();image.Dispose();}base.Dispose(d);}
  void Snap(string dir,string name){
     Blit();var f=System.IO.Path.Combine(dir,name+".png");
     using(var bmp=new Bitmap(960,540))using(var g=Graphics.FromImage(bmp)){
       g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
       g.DrawImage(image,new Rectangle(0,0,960,540));bmp.Save(f,ImageFormat.Png);
     }
  }
  void CaptureTape(string dir){
     System.IO.Directory.CreateDirectory(dir);
     Snap(dir,"title");
     OnKeyDown(new KeyEventArgs(Keys.Enter)); game.Step(oneshot); OnKeyUp(new KeyEventArgs(Keys.Enter));oneshot=0;
     Snap(dir,"start");
     int count=0;
     for(int n=0;n<=game.Last;n++){
       Game probe=new Game(game.Training);probe.Load(n);
       var keys=RouteTest.Plan(probe,false);
       for(int j=0;j<keys.Count;j++){
         int ev=keys[j];
         foreach(var k in new[]{Keys.A,Keys.D,Keys.Space,Keys.X}){
            if((ev&Map(k))!=0)OnKeyDown(new KeyEventArgs(k));else OnKeyUp(new KeyEventArgs(k));
         }
         game.Step((held&3)|oneshot);oneshot=0;count++;frame++;Blit();
         if(j==66 || j==98 || j==144 || j==18)Snap(dir,"line"+(n+1)+"-"+(j+1));
       }
       if(game.Scene!=Game.Clear&&game.Scene!=Game.End)throw new Exception("desktop route failure");
       if(game.Scene==Game.Clear){Snap(dir,"clear");game.Step(Game.Start);}
     }
     Snap(dir,"end");Console.WriteLine("PASS "+count+" rendered desktop steps via key handlers");
  }
  [STAThread] static void Main(string[] args){
    using(var f=new RailWindow(Array.IndexOf(args,"--starter")>=0)){
      if(args.Length>=2 && args[0]=="--capture")f.CaptureTape(args[1]);else Application.Run(f);
    }
  }
}

