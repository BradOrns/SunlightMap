using System;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
class ScreenCheck{
 [DllImport("dwmapi.dll")]static extern int DwmFlush();
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,int op);
 static volatile bool done=false;
 static int vertical,blank,duplicate,missing,single;static int total,white,black,normal,other;
 // Only sample two narrow strips inside the test stage; no desktop images saved.
 static void Watch(){
 using(var b=new Bitmap(1060,710))
 using(var g=Graphics.FromImage(b)){
 var src=GetDC(IntPtr.Zero);
 while(!done){
 DwmFlush();
 var dc=g.GetHdc();
 BitBlt(dc,0,0,1060,220,src,1600,820,0xCC0020);
 BitBlt(dc,0,0,2,702,src,1720,960,0xCC0020);
 g.ReleaseHdc(dc);
 int w=0,k=0,navy=0,count=0;
 for(int x=10;x<1060;x+=4){
 var p=b.GetPixel(x,135);
 if(p.G>248 && p.R>248 && p.B>248)w++;
 if(p.G<5 && p.R<5 && p.B<5)k++;
 if(p.B>30 && p.G<190 && p.R<183)navy++;
 if(p.R==201 && p.G==57)count++;
 }
 // Project the Moon's ivory pixels onto the x-axis and count separated clusters.
 var data=b.LockBits(new Rectangle(0,0,1060,220),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
 int lastMoon=-100,groups=0;
 try{
 unsafe{
 for(int x=150;x<1010;x+=2){
 int hits=0;
 for(int y=1;y<219;y+=2){
 byte* p=(byte*)data.Scan0+y*data.Stride+x*4;
 if(p[2]>=242 && p[1]>=234 && p[0]>=196 && p[0]<=237)hits++;
 }
 if(hits>=2){if(x-lastMoon>12)groups++;lastMoon=x;}
 }
 }
 }finally{b.UnlockBits(data);}
 if(groups>1)duplicate++;else if(groups==1)single++;else missing++;
 int vw=0,vb=0,run=0,maxrun=0,last=0;
 for(int y=15;y<697;y+=3){
 var p=b.GetPixel(0,y);
 if(p.G>248 && p.R>248 && p.B>248){vw++;run++;if(run>maxrun){maxrun=run;last=y;}}else run=0;
 if(p.G<5 && p.R<5 && p.B<5)vb++;
 }
 if(maxrun>=4){vertical++;if(vertical<7)Console.WriteLine("white run "+maxrun*3+" end y "+last);}
 if(vb>4)blank++;
 total++;
 if(w>4)white++;
 else if(k>4)black++;
 else if(navy>70)normal++;
 else other++;
 }
 ReleaseDC(IntPtr.Zero,src);
 }}
 [STAThread]static void Main(string[] args){
 Application.EnableVisualStyles();
 var t=Assembly.LoadFrom("SunlightMap.exe").GetType("Sunlight");
 if(Screen.PrimaryScreen.Bounds.Width<2680||Screen.PrimaryScreen.Bounds.Height<1680){Console.WriteLine("This display check needs a primary display at least 2680 by 1680 pixels.");Environment.ExitCode=2;return;}
 using(var stage=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,TopMost=true,Bounds=new Rectangle(520,240,2160,1440),BackColor=Color.FromArgb(201,57,66)})
 using(var f=(Form)Activator.CreateInstance(t,new object[]{true})){
 stage.Show();f.TopMost=true;
 var field=t.GetField("moon",BindingFlags.NonPublic|BindingFlags.Instance);
 object moon=field.GetValue(f);
 // A full moon well away from the seam keeps the marker easy to identify.
 var lat=t.GetMethod("LatitudeRadians",BindingFlags.Static|BindingFlags.NonPublic);
 moon.GetType().GetField("lat").SetValue(moon,(double)lat.Invoke(null,new object[]{212.5/355})*180/Math.PI);
 moon.GetType().GetField("lon").SetValue(moon,128.0);
 moon.GetType().GetField("lit").SetValue(moon,1.0);
 field.SetValue(f,moon);
 f.Location=new Point(1240,728);f.Show(stage);Application.DoEvents();
 var wheel=t.GetMethod("ResizeFromWheel",BindingFlags.Instance|BindingFlags.NonPublic);
 var zoom=t.GetMethod("Zoom",BindingFlags.Instance|BindingFlags.NonPublic);
 DwmFlush();DwmFlush();
 if(f.Region==null||f.FormBorderStyle!=FormBorderStyle.None)throw new Exception("Expected region-clipped borderless form");
 var worker=new Thread(Watch);worker.Start();
 for(int loop=0;loop<(args.Length==0?8:int.Parse(args[0]));loop++){
 for(int n=0;n<10;n++){
 wheel.Invoke(f,new object[]{120,Keys.Control});
 Application.DoEvents();
 if(loop%2==0)Thread.Sleep(n%3*3);
 }
 for(int step=0;step<10;step++)wheel.Invoke(f,new object[]{-120,Keys.Control}); zoom.Invoke(f,new object[]{0});f.Location=new Point(1240,728);Application.DoEvents();
 }
 done=true;worker.Join();if(total==0||other!=0||white!=0||black!=0||vertical!=0||blank!=0||duplicate!=0||missing!=0)Environment.ExitCode=1;
 Console.WriteLine("One moon "+single+" multiple "+duplicate+" missing "+missing);
 Console.WriteLine("frames "+total+" white "+white+" black "+black+" widget "+normal+" other "+other+" verticalWhite "+vertical+" verticalBlack "+blank);
 }}}
