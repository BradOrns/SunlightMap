using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

[assembly: AssemblyVersion("2.0.2.0")]
[assembly: AssemblyFileVersion("2.0.2.0")]
partial class Sunlight : Form {
    // The date line is smaller than the clock so the year and UTC offset fit at 450 px.
    const float DateFontSize=12.5f;
    Font dateFont;
    const int CityFontSize=14, MapHeight=355, WidgetHeight=MapHeight+70;
    const double Rad=Math.PI/180;
    static string[] Lines(string file) {
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file)))
            return r.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    static string Key(string name) {
        return new string(name.ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(char.IsLetterOrDigit).ToArray());
    }
    class Place {
        public string name, country, code, region, zone, cityKey, countryKey, id, iso;
        public bool capital;
        public float lat, lon;
        public TimeZoneInfo tz;
        public float X {get{return 330+lon*660/360;}}
        public float Y {get{return Math.Max(6f,Math.Min(MapHeight-6f,MapY(lat)));}}
        public DateTime eventDate;
        public List<DateTime> moonrise,moonset;
        public DateTime? sunrise,sunset;
        public Place(string line) {
            var p=line.Split('|');
            name=p[0]; country=p[1]; code=p[2]; iso=p[3].ToLowerInvariant(); region=p[4];
            lat=int.Parse(p[5])/100f; lon=int.Parse(p[6])/100f;
            zone=p[7]; capital=p[8]=="1"; id=String.Join("|",p.Take(7));
            cityKey=Key(name); countryKey=Key(country);
        }
        public string Label {get{return name+", "+(code=="US" && region.Length==2?region:code);}}
        public override string ToString(){return name+"  ·  "+(region.Length>0&&region!=name?region+", ":"")+country;}
        public int Rank(string q) {
            if(cityKey==q)return 0;
            if(countryKey==q||iso==q||code.ToLowerInvariant()==q)return capital?1:3;
            if(cityKey.StartsWith(q,StringComparison.Ordinal))return 2;
            if(countryKey.StartsWith(q,StringComparison.Ordinal))return capital?3:4;
            return 9;
        }
    }
    Place[] places=Lines("places").Select(s=>new Place(s)).ToArray(), chosen=new Place[3];
    IEnumerable<Place> Matches(string input) {
        string q=Key(input);
        switch(q){
            case "uk":case "britain":case "england":q="unitedkingdom";break;
            case "america":case "unitedstates":q="usa";break;
            case "nyc":case "newyorkcity":q="newyork";break;
            case "kiev":q="kyiv";break;
            case "uae":q="unitedarabemirates";break;
        }
        if(q.Length==0)return Enumerable.Empty<Place>();
        return places.Select(p=>new{p,r=p.Rank(q)}).Where(a=>a.r<9).OrderBy(a=>a.r).Select(a=>a.p);
    }
    // Solar coordinates from mean longitude, anomaly, and obliquity near J2000.
    static void Solar(DateTime utc,out double lat,out double lon) {
        double d=(utc-new DateTime(2000,1,1,12,0,0,DateTimeKind.Utc)).TotalDays;
        double l=(280.460+.9856474*d)%360, g=(357.528+.9856003*d)*Rad;
        double e=(23.439-.0000004*d)*Rad, a=(l+1.915*Math.Sin(g)+.020*Math.Sin(2*g))*Rad;
        double ra=Math.Atan2(Math.Cos(e)*Math.Sin(a),Math.Cos(a))/Rad;
        lat=Math.Asin(Math.Sin(e)*Math.Sin(a))/Rad;
        lon=((ra-l-utc.TimeOfDay.TotalHours*15+1800)%360)-180;
    }
    // Miller cylindrical projection, with the visible latitude range cropped.
    const double North=80,South=-72;
    // Latitude of the tropics: the Earth's axial tilt, 23°26′.
    const double Tropic=23.4364;
    static double Miller(double latitude){
        return 1.25*Math.Log(Math.Tan(Math.PI/4+.4*latitude*Rad));
    }
    static readonly double TopY=Miller(North),SpanY=TopY-Miller(South);
    const int W=1800;
    static readonly int H=(int)Math.Round(W*SpanY/(2*Math.PI));
    static float MapY(double latitude){
        return (float)(MapHeight*(TopY-Miller(latitude))/SpanY);
    }
    static double LatitudeRadians(double fraction){
        return 1.25*Math.Atan(Math.Sinh(.8*(TopY-fraction*SpanY)));
    }
    byte[] mask=new byte[W*H];
    // Premultiplied ARGB is the format GDI+ scales fastest, which matters during Time warp playback.
    Bitmap world=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
    int[] pixels=new int[W*H];
    double sunLat,sunLon;
    float SunX {get{return (float)(330+sunLon*660/360);}}
    float SunY {get{return MapY(sunLat);}}
    // Truncated lunar periodic series (Meeus, Astronomical Algorithms, ch. 47).
    struct Moon {
        public double lat,lon,lit,distanceKm;
        public bool waxing;
        public float X {get{return (float)(330+lon*660/360);}}
        public float Y {get{return MapY(lat);}}
        public string Phase {get{
            if(lit<.005)return "New Moon";
            if(lit>.995)return "Full Moon";
            if(Math.Abs(lit-.5)<.01)return waxing?"First quarter":"Last quarter";
            return (waxing?"Waxing":"Waning")+(lit<.5?" crescent":" gibbous");
        }}
    }
    Moon moon;
    static double SinD(double deg){return Math.Sin(deg*Rad);}
    static Moon Lunar(DateTime utc){
        double days=(utc-new DateTime(2000,1,1,12,0,0,DateTimeKind.Utc)).TotalDays;
        double t=(days+69.184/86400)/36525;
        double l=218.316448+481267.881234*t-.001579*t*t;
        double d=297.850192+445267.111403*t-.001882*t*t;
        double m=357.529109+35999.050291*t-.000154*t*t;
        double p=134.963396+477198.867506*t+.008741*t*t;
        double f=93.272095+483202.017523*t-.003654*t*t;
        double lambda=l+6.288774*SinD(p)+1.274027*SinD(2*d-p)+.658314*SinD(2*d)
            +.213618*SinD(2*p)-.185116*SinD(m)-.114332*SinD(2*f)
            +.058793*SinD(2*d-2*p)+.057066*SinD(2*d-m-p)+.053322*SinD(2*d+p)
            +.045758*SinD(2*d-m)-.040923*SinD(m-p)-.03472*SinD(d)
            -.030383*SinD(m+p)+.015327*SinD(2*d-2*f)-.012528*SinD(p+2*f)
            +.01098*SinD(p-2*f)+.010675*SinD(4*d-p)+.010034*SinD(3*p);
        double beta=5.128122*SinD(f)+.280602*SinD(p+f)+.277693*SinD(p-f)
            +.173237*SinD(2*d-f)+.055413*SinD(2*d-p+f)+.046271*SinD(2*d-p-f)
            +.032573*SinD(2*d+f)+.017198*SinD(2*p+f)+.009266*SinD(2*d+p-f)
            +.008822*SinD(2*p-f)+.008216*SinD(2*d-m-f);
        double tilt=(23.439291-.013004*t)*Rad;
        double ra=Math.Atan2(SinD(lambda)*Math.Cos(tilt)-Math.Tan(beta*Rad)*Math.Sin(tilt),
                             Math.Cos(lambda*Rad))/Rad;
        double dec=Math.Asin(SinD(beta)*Math.Cos(tilt)+Math.Cos(beta*Rad)*Math.Sin(tilt)*SinD(lambda))/Rad;
        double sidereal=(280.46061837+360.98564736629*days+.000387933*t*t)%360;
        double elong=lambda-(280.46646+36000.76983*t+1.9146*SinD(m)+.02*SinD(2*m));
        double c=Math.Cos(elong*Rad)*Math.Cos(beta*Rad);
        // Account for the Moon's distance as a fraction of the Earth-Sun distance.
        const double r=.00257;
        // Leading distance terms from the same lunar series, in km.
        double distance=385000.56-20905.355*Math.Cos(p*Rad)
            -3699.111*Math.Cos((2*d-p)*Rad)-2955.968*Math.Cos(2*d*Rad)
            -569.925*Math.Cos(2*p*Rad)+246.158*Math.Cos((2*p-2*d)*Rad)
            -204.586*Math.Cos((m-2*d)*Rad)-170.733*Math.Cos((p+2*d)*Rad);
        return new Moon{lat=dec,distanceKm=distance,lon=(ra-sidereal+900)%360-180,
            lit=(1+(r-c)/Math.Sqrt(1-2*r*c+r*r))/2,waxing=SinD(elong)>0};
    }
    static IEnumerable<PointF[]> Outlines(string layer){
        foreach(string ring in Lines(layer)){
            var v=ring.Split(' ').Select(int.Parse).ToArray();
            var points=new PointF[v.Length/2];
            for(int i=0;i<points.Length;i++)
                points[i]=new PointF(W/2+v[i*2]/20f,MapY(v[i*2+1]/100.0)*H/MapHeight);
            yield return points;
        }
    }
    void Coast() {
        using(var b=new Bitmap(W,H))
        using(var g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(var polygon in Outlines("land"))g.FillPolygon(Brushes.White,polygon);
            // Alternate fill preserves the islands within each lake.
            using(var water=new GraphicsPath(FillMode.Alternate)){
                foreach(var polygon in Outlines("lakes"))water.AddPolygon(polygon);
                g.CompositingMode=CompositingMode.SourceCopy;
                g.FillPath(Brushes.Transparent,water);
            }
            var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(data.Scan0,pixels,0,pixels.Length); b.UnlockBits(data);
            for(int i=0;i<mask.Length;i++)mask[i]=(byte)(pixels[i]>>24);
        }
    }
    const int Opaque=unchecked((int)0xff000000);
    static int Mix(int a,int b,int t) {
        int u=256-t;
        return (int)((((long)(a&0xff00ff)*u+(long)(b&0xff00ff)*t)>>8)&0xff00ff)|
            ((((a&0xff00)*u+(b&0xff00)*t)>>8)&0xff00);
    }
    static readonly int[] sea=new int[2001],land=new int[2001];
    // Match the half-maximum width of the sunrise/sunset gradient at the equator.
    const int RimPeak=185,RimSlope=34;
    const float TerminatorWidth=(float)((1+RimPeak/(double)RimSlope)*660/(2000*Math.PI));
    static Sunlight(){
        for(int i=-1000;i<=1000;i++){
            int t=Math.Min(256,Math.Max(0,(i+200)*256/270)),h=Math.Max(0,i*256/1000);
            int rim=Math.Max(0,RimPeak-Math.Abs(i)*RimSlope);
            sea[i+1000]=Mix(Mix(0x0a152b,Mix(0x17506b,0x30869a,h),t),0xffc76e,rim);
            land[i+1000]=Mix(Mix(0x354969,Mix(0x7aa599,0xb0c6ad,h),t),0xffd18a,rim);
        }
    }
    void Light(DateTime utc) {
        Solar(utc,out sunLat,out sunLon);
        moon=Lunar(utc);
        var cos=new double[W];
        for(int x=0;x<W;x++)cos[x]=Math.Cos(((x+.5)/5-180-sunLon)*Rad)*Math.Cos(sunLat*Rad);
        for(int y=0;y<H;y++){
            double phi=LatitudeRadians((y+.5)/H),a=Math.Sin(phi)*Math.Sin(sunLat*Rad),b=Math.Cos(phi);
            for(int x=0;x<W;x++){
                int k=y*W+x,j=1000+(int)(1000*(a+b*cos[x]));
                pixels[k]=Mix(sea[j],land[j],mask[k])|Opaque;
            }
        }
        ShadeEclipse(utc);
        var data=world.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,world.PixelFormat);
        Marshal.Copy(pixels,0,data.Scan0,pixels.Length);world.UnlockBits(data);
    }
    static Color C(int n){return Color.FromArgb(n>>16,(n>>8)&255,n&255);}
    Color[] colors={C(0xffba57),C(0x57e5e1),C(0xf992b9)};
    TextBox[] boxes=new TextBox[3];
    ListBox list=new ListBox();
    Label focusTarget=new Label();
    Timer timer=new Timer{Interval=1000};
    ToolTip tips=new ToolTip();
    string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SunlightMap","widget.txt");
    bool updating,format24;
    int edit=-1;
    float scale;
    DateTime now;
    // Freeze the origin to avoid adding wall time to simulated time.
    DateTime warpAnchor;
    double resumeRate=1;
    bool warp;
    TimeSpan warpOffset;
    // Simulated hours per real second while playing; zero when stopped.
    double warpRate;
    // Every playback speed, slowest in the middle, so the plain wheel reaches them all.
    static readonly double[] WarpRates={-24,-12,-6,-3,-1,-0.25,-5.0/60,-1.0/60,-10.0/3600,
        10.0/3600,1.0/60,5.0/60,0.25,1,3,6,12,24};
    static readonly DateTime FirstUtc=DateTime.SpecifyKind(DateTime.MinValue,DateTimeKind.Utc);
    static readonly DateTime LastUtc=new DateTime(9999,12,31,23,59,59,DateTimeKind.Utc);
    int wheelRemainder;
    // Path choices from before Time warp. Time warp hides both paths, and leaving it restores
    // these. Settings saved during Time warp keep these values.
    bool sunPathBeforeWarp,moonPathBeforeWarp;
    static readonly RectangleF nowButton=new RectangleF((660-46-76)/2,8,46,22);
    static readonly RectangleF warpButton=new RectangleF(nowButton.Right,8,76,22);
    readonly Timer playTimer=new Timer{Interval=40};
    readonly System.Diagnostics.Stopwatch playClock=new System.Diagnostics.Stopwatch();

    static Font Face(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,int w,int l);
    public Sunlight(bool test) : this(test,null) {}
    Sunlight(bool test,string settings) {
        Text="Sunlight Map"; FormBorderStyle=FormBorderStyle.None; DoubleBuffered=true;
        StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
        BackColor=C(0x101d30); ForeColor=C(0xf2f7ff); KeyPreview=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        SetStyle(ControlStyles.StandardDoubleClick|ControlStyles.StandardClick,true);
        Coast();
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=area.Location;
        windowDpi=GetDpiForWindow(Handle);
        int width=DefaultWidth(),savedDpi=0;
        string[] defaults={"Leander","London","Tokyo"};
        for(int i=0;i<3;i++)chosen[i]=Matches(defaults[i]).First();
        Location=new Point(area.Right-width-24,area.Top+24);
        if(settings!=null)path=settings;
        if(!test||settings!=null)try{
            var v=File.ReadAllLines(path);
            if(v.Length>=8){
                width=int.Parse(v[0]); Location=new Point(int.Parse(v[1]),int.Parse(v[2]));
                if(v.Length>10)int.TryParse(v[10],out savedDpi);
                showSunPath=v.Length<9||v[8]!="0";
                showMoonPath=v.Length<10||v[9]!="0";
                // Slot 11 is reserved for older builds. Eclipse shadows are always on.
                showCenter=v.Length>12&&v[12]=="1";
                hideSymbols=v.Length>13&&v[13]=="1";
                TopMost=v[3]=="1";format24=v[4]=="1";
                for(int i=0;i<3;i++)chosen[i]=places.FirstOrDefault(p=>p.id==v[5+i]);
            }
        }catch(Exception){}
        InitTimeEditor();
        focusTarget.Size=new Size(1,1);Controls.Add(focusTarget);
        for(int i=0;i<3;i++){
            int n=i;
            var b=boxes[i]=new TextBox{BorderStyle=BorderStyle.None,BackColor=BackColor,ForeColor=ForeColor,MaxLength=64,AccessibleName="City or country "+(i+1)};
            Controls.Add(b);
            b.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)ToggleScreen();};
            b.Enter+=delegate{if(edit>=0&&edit!=n){int last=edit;edit=-1;RestoreText(last);list.Hide();}edit=n;BeginInvoke((Action)(()=>b.SelectAll()));};
            b.TextChanged+=delegate{if(!updating&&edit==n)Suggest(n);};
            b.KeyDown+=(o,e)=>{
                if(e.KeyCode==Keys.Escape){Finish(n,chosen[n]);}
                else if(e.KeyCode==Keys.Enter){Commit(n);}
                else if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){
                    if(!list.Visible)Suggest(n);
                    if(list.Items.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.KeyCode==Keys.Down?1:-1)));
                }else return;
                e.SuppressKeyPress=true;
            };
            b.Leave+=delegate{BeginInvoke((Action)(()=>{if(edit==n&&!list.Focused&&!b.Focused)Commit(n);}));};
            tips.SetToolTip(b,"Type a city or country. Enter selects, Esc cancels. Clear to remove.");
            RestoreText(n);
        }
        list.BackColor=C(0x213651);list.ForeColor=ForeColor;list.BorderStyle=BorderStyle.None;
        list.Visible=false; list.TabStop=false;list.IntegralHeight=false;
        list.MouseDown+=(o,e)=>{int k=list.IndexFromPoint(e.Location);if(k>=0&&edit>=0&&list.Items[k] is Place)Finish(edit,(Place)list.Items[k]);};
        Controls.Add(list);list.BringToFront();
        if(savedDpi>=96 && savedDpi<=960)width=ScaleWidth(width,savedDpi,windowDpi);
        LayoutWidget(width,Location,Screen.FromPoint(Location).WorkingArea);
        RefreshTime();
        persist=!test||settings!=null;
        saveTimer.Tick+=delegate{saveTimer.Stop();Save();};
        LocationChanged+=delegate{ScheduleSave();};
        SizeChanged+=delegate{ScheduleSave();};
        ready=true;
        if(!test){timer.Tick+=delegate{RefreshTime();};timer.Start();}
        playTimer.Tick+=delegate{RefreshTime(true);};
        if(!test)FormClosing+=delegate{if(edit>=0)Commit(edit);Save();};
        Deactivate+=delegate{if(edit>=0)Commit(edit);};
        Shown+=delegate{ActiveControl=null;};
    }
    // Use the same borderless, region-clipped window as 1.0.3.
    const int WM_DPICHANGED=0x02E0;
    [DllImport("user32.dll")] static extern int GetDpiForWindow(IntPtr hwnd);
    bool ready,applyingDpi;
    int windowDpi=96;

    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);
        windowDpi=GetDpiForWindow(Handle);
    }
    static int ScaleWidth(int width,int oldDpi,int newDpi){
        return (int)Math.Round(width*(double)newDpi/oldDpi);
    }
    int DefaultWidth(){return ScaleWidth(720,96,windowDpi);}
    protected override void WndProc(ref Message m){
        // Flush a pending move before Windows minimizes the widget via the taskbar.
        if(m.Msg==0x0112 && (m.WParam.ToInt64()&0xfff0)==0xf020 && ready && saveTimer.Enabled)
            Save();
        if(m.Msg==WM_DPICHANGED && !applyingDpi){
            int dpi=(int)(m.WParam.ToInt64()&0xffff);
            int old=windowDpi;
            windowDpi=dpi;
            if(ready && dpi>0 && old>0 && WindowState==FormWindowState.Normal){
                applyingDpi=true;
                try{
                    var origin=new Point(Marshal.ReadInt32(m.LParam),Marshal.ReadInt32(m.LParam,4));
                    int width=ScaleWidth(Width,old,dpi);
                    var suggested=Rectangle.FromLTRB(origin.X,origin.Y,
                        Marshal.ReadInt32(m.LParam,8),Marshal.ReadInt32(m.LParam,12));
                    var area=Screen.FromRectangle(suggested).WorkingArea;
                    LayoutWidget(width,origin,fullScreen?Screen.FromRectangle(suggested).Bounds:area);
                }finally{applyingDpi=false;}
            }
            m.Result=IntPtr.Zero;
            return;
        }
        base.WndProc(ref m);
    }

    readonly Timer saveTimer=new Timer{Interval=500};
    bool persist;
    void ScheduleSave(){
        if(!persist||!ready||WindowState!=FormWindowState.Normal)return;
        saveTimer.Stop();
        saveTimer.Start();
    }
    void Save(){
        if(!persist||!ready||WindowState!=FormWindowState.Normal)return;
        saveTimer.Stop();
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var rect=fullScreen?normalBounds:Bounds;
            var values=new[]{rect.Width.ToString(),rect.Left.ToString(),rect.Top.ToString(),TopMost?"1":"0",format24?"1":"0"}
                .Concat(chosen.Select(p=>p==null?"":p.id))
                .Concat(new[]{(warp?sunPathBeforeWarp:showSunPath)?"1":"0",(warp?moonPathBeforeWarp:showMoonPath)?"1":"0",(fullScreen?normalDpi:windowDpi).ToString(),
                    "1",showCenter?"1":"0",hideSymbols?"1":"0"});
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(file,new UTF8Encoding(false))){
                foreach(string value in values)writer.WriteLine(value);
                writer.Flush();
                file.Flush(true);
            }
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{
            try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }

    protected override void Dispose(bool disposing){
        if(disposing){
            ready=false;
            saveTimer.Dispose();
            timer.Dispose();
            playTimer.Dispose();
            tips.Dispose();
            if(dateFont!=null)dateFont.Dispose();
            world.Dispose();
        }
        base.Dispose(disposing);
    }

    void RestoreText(int i){
        updating=true;boxes[i].Text=chosen[i]==null?"":chosen[i].Label;boxes[i].SelectionStart=0;updating=false;
    }
    void Finish(int n,Place p){
        bool changed=chosen[n]!=p;
        edit=-1;list.Hide();chosen[n]=p;RestoreText(n);ActiveControl=null;Invalidate();
        if(changed)Save();
    }
    void Commit(int n){
        if(edit!=n)return;
        if(string.IsNullOrWhiteSpace(boxes[n].Text))Finish(n,null);
        else Finish(n,list.Visible&&list.SelectedItem is Place?(Place)list.SelectedItem:chosen[n]);
    }
    void Suggest(int i){
        var found=Matches(boxes[i].Text).Take(80).ToArray();
        list.BeginUpdate();list.Items.Clear();list.Items.AddRange(found);
        if(found.Length==0)list.Items.Add(boxes[i].Text.Trim()==""?"Enter to clear":"No match · try a nearby city");
        list.SelectedIndex=0;list.EndUpdate();
        int h=Math.Min(7,list.Items.Count)*list.ItemHeight;
        list.SetBounds(offsetX+Math.Min(S(i*220),S(330)),offsetY+S(MapHeight-6)-h,S(330),h);
        list.Show();list.BringToFront();
    }
    void RefreshTime(bool force=false){
        var t=DateTime.UtcNow;
        if(playClock.IsRunning){
            var step=TimeSpan.FromHours(warpRate*playClock.Elapsed.TotalSeconds);
            playClock.Restart();
            SetOffset(warpOffset+step);
        }
        if(warp){
            if(warpOffset==TimeSpan.Zero&&!playClock.IsRunning&&replay==null)warpAnchor=t;
            if(replay!=null && (warpRate>0 && warpAnchor+warpOffset>=replay.Origin.AddHours(3)
                ||warpRate<0 && warpAnchor+warpOffset<=replay.Origin.AddHours(-3))){
                warpOffset=replay.Origin.AddHours(warpRate>0?3:-3)-warpAnchor;
                StopPlay();
                replay=null;
            }
            t=warpAnchor+warpOffset;
        }
        bool changed=force||warp&&t.Second!=now.Second||t.Ticks/TimeSpan.TicksPerMinute!=now.Ticks/TimeSpan.TicksPerMinute;
        now=t;
        if(changed){
            Light(t);
            sunTrack=new[]{SampleTrack(t,false,-1),SampleTrack(t,false,1)};
            moonTrack=new[]{SampleTrack(t,true,-1),SampleTrack(t,true,1)};
            Invalidate();
            if(cardText.Length>0||tips.GetToolTip(this).Length>0)UpdateMapTip(PointToClient(MousePosition));
        }
    }
    int S(int x){return (int)Math.Round(x*scale);}
    void SetWidgetFont(Control control,float size){
        var old=control.Font;
        var next=Face(size);
        if(old.Equals(next)){next.Dispose();return;}
        control.Font=next;
        if(old!=Font)old.Dispose();
    }
    void Fit(int width){
        LayoutWidget(width,Location,Screen.FromRectangle(Bounds).WorkingArea);
    }
    static int ClampWidth(int width,Rectangle r){
        int maximum=Math.Min(r.Width,(int)(r.Height*660.0/WidgetHeight));
        return Math.Min(Math.Max(450,width),maximum);
    }
    void LayoutWidget(int width,Point origin,Rectangle r){
        ClearCard();
        width=ClampWidth(width,r);
        scale=width/660f;
        int height=S(WidgetHeight);
        int x=Math.Max(r.Left,Math.Min(origin.X,r.Right-width));
        int y=Math.Max(r.Top,Math.Min(origin.Y,r.Bottom-height));
        offsetX=fullScreen?(r.Width-width)/2:0;
        offsetY=fullScreen?(r.Height-height)/2:0;
        Bounds=fullScreen?r:new Rectangle(x,y,width,height);
        if(fullScreen)Region=null;
        else using(var outline=Rounded(Width,Height,S(15)))Region=new Region(outline);

        foreach(var b in boxes){
            SetWidgetFont(b,CityFontSize*scale);
            b.SetBounds(offsetX+S(Array.IndexOf(boxes,b)*220+27),offsetY+S(MapHeight+6),S(187),S(19));
        }
        SetWidgetFont(list,14*scale);
        var oldDate=dateFont;
        dateFont=Face(DateFontSize*scale);
        if(oldDate!=null)oldDate.Dispose();
        if(edit>=0 && list.Visible){
            int h=Math.Min(7,list.Items.Count)*list.ItemHeight;
            list.SetBounds(offsetX+Math.Min(S(edit*220),S(330)),offsetY+S(MapHeight-6)-h,S(330),h);
        }
        LayoutTimeEditor();
        if(ready && Visible)Refresh();
        else Invalidate();
    }
    void Zoom(int delta){
        if(fullScreen)return;
        var r=Screen.FromRectangle(Bounds).WorkingArea;
        double steps=Math.Max(-30,Math.Min(30,delta/120.0));
        int width=delta==0?DefaultWidth():(int)Math.Round(Width*Math.Pow(1.1,steps));
        width=ClampWidth(width,r);
        var origin=new Point(Left+(Width-width)/2,Top+(Height-(int)Math.Round(width*WidgetHeight/660.0))/2);
        LayoutWidget(width,origin,r);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keys){
        if(editingTime){
            if(keys==Keys.Enter||keys==Keys.Escape){EndTimeEdit(keys==Keys.Enter);return true;}
            return base.ProcessCmdKey(ref msg,keys);
        }
        if(edit<0 && (keys==Keys.F11||fullScreen&&keys==Keys.Escape)){ToggleScreen();return true;}
        if(warp && edit<0){
            var key=keys&Keys.KeyCode;
            var mods=keys&Keys.Modifiers;
            if(mods==Keys.None && key==Keys.Space){Play(warpRate==0);return true;}
            if(mods==Keys.None && key==Keys.Home){GoLive();Invalidate();return true;}
            if(mods==Keys.None && key==Keys.Escape){SetWarp(false);return true;}
            if(((mods&Keys.Alt)==0) && (key==Keys.Left||key==Keys.Right)){
                WarpStep(key==Keys.Right?120:-120,mods);
                return true;
            }
        }
        if(!fullScreen&&((keys&Keys.Modifiers)==Keys.Control|| (keys&Keys.Modifiers)==(Keys.Control|Keys.Shift))){
            var key=keys&Keys.KeyCode;
            if(key==Keys.Oemplus||key==Keys.Add){Zoom(120);return true;}
            if((keys&Keys.Shift)==0){
                if(key==Keys.OemMinus||key==Keys.Subtract){Zoom(-120);return true;}
                if(key==Keys.D0||key==Keys.NumPad0){Zoom(0);return true;}
            }
        }
        return base.ProcessCmdKey(ref msg,keys);
    }
    ToolStripMenuItem ZoomItem(string label,string hint,int delta){
        return new ToolStripMenuItem(label,null,delegate{Zoom(delta);}){Enabled=!fullScreen,ShortcutKeyDisplayString=hint};
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        HandleWheel(e.Delta,ModifierKeys);
    }
    // Ctrl+wheel resizes in both modes. In Time warp the plain wheel steps through
    // every playback speed, or steps time while paused (Shift steps a day).
    void HandleWheel(int delta,Keys keys){
        if(delta==0||editingTime)return;
        if((keys&Keys.Control)!=0){Zoom(delta);return;}
        if(warp)WarpStep(delta,keys);
    }
    // Arrow keys keep Ctrl for minute and 10-second steps while paused.
    void WarpStep(int delta,Keys keys){
        bool fine=(keys&Keys.Control)!=0,fast=(keys&Keys.Shift)!=0;
        if(warpRate!=0){
            wheelRemainder+=delta;
            int notches=wheelRemainder/120;
            wheelRemainder-=notches*120;
            if(notches==0)return;
            int i=Array.IndexOf(WarpRates,warpRate);
            if(i<0){
                i=0;
                while(i<WarpRates.Length-1&&WarpRates[i]<warpRate)i++;
                if(notches<0)i++;
            }
            SetRate(WarpRates[Math.Max(0,Math.Min(WarpRates.Length-1,i+notches))]);
            return;
        }
        replay=null;
        MoveWarp(TimeSpan.FromSeconds(delta/120.0*(fine?(fast?10:60):fast?86400:3600)));
    }
    void SetOffset(TimeSpan offset){
        if(offset>LastUtc-warpAnchor||offset<FirstUtc-warpAnchor){
            offset=(offset>TimeSpan.Zero?LastUtc:FirstUtc)-warpAnchor;
            StopPlay();
        }
        warpOffset=offset;
    }
    void MoveWarp(TimeSpan step){
        if(warpOffset==TimeSpan.Zero)warpAnchor=DateTime.UtcNow;
        SetOffset(warpOffset+step);
        RefreshTime(true);
    }
    void SetWarp(bool on){
        GoLive();
        if(on && !warp){
            sunPathBeforeWarp=showSunPath;moonPathBeforeWarp=showMoonPath;
            showSunPath=showMoonPath=false;
        }else if(!on && warp){
            showSunPath=sunPathBeforeWarp;showMoonPath=moonPathBeforeWarp;
        }
        warp=on;
        RefreshTime(true);
    }
    void StopPlay(){
        playTimer.Stop();
        playClock.Reset();
        warpRate=0;
        wheelRemainder=0;
    }
    void Play(bool on){
        if(!warp)return;
        if(on==(warpRate!=0))return;
        if(on){
            if(warpOffset==TimeSpan.Zero)warpAnchor=DateTime.UtcNow;
            warpRate=resumeRate;
            wheelRemainder=0;
            playClock.Restart();
            if(ready && !playTimer.Enabled && IsHandleCreated)playTimer.Start();
        }else{
            RefreshTime(true);
            StopPlay();
        }
        Invalidate();
    }
    void SetRate(double rate){
        if(rate==0){Play(false);return;}
        RefreshTime();
        if(playClock.IsRunning)resumeRate=warpRate=rate;
        Invalidate();
    }
    void GoLive(){
        StopPlay();
        replay=null;resumeRate=1;warpAnchor=DateTime.UtcNow;
        warpOffset=TimeSpan.Zero;
        RefreshTime(true);
    }
    static string WarpOffsetText(TimeSpan offset){
        long minutes=(long)Math.Round(Math.Abs(offset.TotalMinutes));
        long days=minutes/1440,hours=minutes/60%24,rest=minutes%60;
        string sign=offset<TimeSpan.Zero?"−":"+";
        if(minutes==0)return "Now";
        if(days>0)return sign+days+" d"+(hours>0?" "+hours+" h":"");
        if(hours>0)return sign+hours+" h"+(rest>0?" "+rest+" min":"");
        return sign+rest+" min";
    }
    static string WarpRateText(double rate){
        if(rate==0)return "Paused";
        double v=Math.Abs(rate);
        string unit=v<1.0/60?"10 s":v<1?Math.Round(v*60)+" min":v==24?"1 day":v+" h";
        return (rate>0?"Forward":"Reverse")+", 1 s = "+unit;
    }
    string WarpBanner(){
        string prefix=shadow==null?"":shadow.Event.Kind.ToUpperInvariant()+" ECLIPSE   ·   ";
        return prefix+now.ToString("dd MMM yyyy HH:mm:ss 'UTC'",CultureInfo.InvariantCulture)+
            "   ·   "+WarpRateText(warpRate==0?resumeRate:warpRate);
    }
    // A dark violet banner and violet clocks show that the map is not live.
    static readonly Color WarpInk=Color.FromArgb(0xc6,0xb2,0xff),WarpMuted=Color.FromArgb(0x9a,0x8c,0xcc);
    void DrawTimeSwitch(Graphics g){
        var accent=warp?WarpInk:C(0x73dfd7);
        using(var font=Face(11,true))
        using(var ink=new SolidBrush(accent))
        using(var dark=new SolidBrush(warp?C(0x1d1440):C(0x101d30)))
        using(var edge=new Pen(accent,.8f))
        using(var align=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
        using(var pill=Rounded(warpButton.Width+nowButton.Width,warpButton.Height,11)){
            var state=g.Save();
            g.TranslateTransform(nowButton.X,nowButton.Y);
            g.FillPath(dark,pill);
            var clip=g.Save();
            var active=warp?warpButton:nowButton;
            active.Offset(-nowButton.X,-nowButton.Y);
            g.SetClip(active,CombineMode.Intersect);
            g.FillPath(ink,pill);
            g.Restore(clip);
            g.DrawPath(edge,pill);
            g.Restore(state);
            g.DrawString("Time Warp",font,warp?dark:ink,warpButton,align);
            g.DrawString("Now",font,warp?ink:dark,nowButton,align);
            if(!warp)return;

            DrawTimeBanner(g,font,align,dark,ink,edge);
        }
    }
    bool? ModeAt(Point p){
        float x=(p.X-offsetX)/scale,y=(p.Y-offsetY)/scale;
        if(warpButton.Contains(x,y))return true;
        if(nowButton.Contains(x,y))return false;
        return null;
    }

    static GraphicsPath Rounded(float w,float h,float radius){
        var outline=new GraphicsPath();
        float d=2*radius;
        outline.AddArc(0,0,d,d,180,90);
        outline.AddArc(w-d,0,d,d,270,90);
        outline.AddArc(w-d,h-d,d,d,0,90);
        outline.AddArc(0,h-d,d,d,90,90);
        outline.CloseFigure();
        return outline;
    }
    const string ShortcutDescription="Sunlight Map – launch at sign-in";
    static bool StartupShortcut(string folder,bool? enable=null){
        if(String.IsNullOrEmpty(folder))throw new IOException("The Startup folder is unavailable.");
        string file=Path.Combine(folder,"Sunlight Map.lnk");
        if(!File.Exists(file)&&enable!=true)return false;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        try{
            dynamic link=shell.CreateShortcut(file);
            try{
                if(File.Exists(file)){
                    if(link.Description!=ShortcutDescription)
                        throw new IOException("A different shortcut named Sunlight Map already exists in Startup.");
                    if(!enable.HasValue)
                        return String.Equals((string)link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
                }
                if(enable==true){
                    Directory.CreateDirectory(folder);
                    link.TargetPath=Application.ExecutablePath;
                    link.WorkingDirectory=Application.StartupPath;
                    link.Description=ShortcutDescription;
                    link.Arguments="";
                    link.Save();
                    return true;
                }
            }finally{Marshal.FinalReleaseComObject(link);}
        }finally{Marshal.FinalReleaseComObject(shell);}
        File.Delete(file);
        return false;
    }
    ToolStripMenuItem StartupItem(string folder){
        var item=new ToolStripMenuItem("Start with Windows");
        try{item.Checked=StartupShortcut(folder);}
        catch(Exception ex){item.Enabled=false;item.ToolTipText=ex.Message;}
        item.Click+=delegate{
            try{
                bool enabled=!item.Checked;
                StartupShortcut(folder,enabled);
                item.Checked=StartupShortcut(folder);
                if(item.Checked!=enabled)throw new IOException("The shortcut change could not be verified.");
            }catch(Exception ex){
                MessageBox.Show(this,"Could not change Start with Windows. "+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        };
        return item;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        ClearCard();
        if(edit>=0)Commit(edit);
        if(e.Button==MouseButtons.Left && OverBanner(e.Location)){
            var playback=PlaybackAt(e.Location);
            if(playback.HasValue)Play(playback.Value);
            else if(!editingTime)BeginTimeEdit();
            else EndTimeEdit((e.X-offsetX)/scale<CancelX);
            return;
        }
        if(editingTime)EndTimeEdit(false);
        if(e.Button==MouseButtons.Right){
            var menu=new ContextMenuStrip();
            menu.Items.Add(StartupItem(Environment.GetFolderPath(Environment.SpecialFolder.Startup,Environment.SpecialFolderOption.DoNotVerify)));
            menu.Items.Add(new ToolStripMenuItem("Always on top",null,delegate{TopMost=!TopMost;Save();Invalidate();}){Checked=TopMost});
            menu.Items.Add(new ToolStripMenuItem("24-hour clocks",null,delegate{format24=!format24;Save();Invalidate();}){Checked=format24});
            menu.Items.Add(PathItem(false));
            menu.Items.Add(PathItem(true));
            menu.Items.Add(EclipseMenu());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(fullScreen?"Restore window":"Full screen",null,delegate{ToggleScreen();}){ShortcutKeyDisplayString="F11"});
            menu.Items.Add(ZoomItem("Increase size","Ctrl++",120));
            menu.Items.Add(ZoomItem("Decrease size","Ctrl+-",-120));
            menu.Items.Add(ZoomItem("Reset size","Ctrl+0",0));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Minimize",null,delegate{Save();WindowState=FormWindowState.Minimized;});
            menu.Items.Add("Exit",null,delegate{Close();});
            menu.Closed+=delegate{BeginInvoke((Action)menu.Dispose);};menu.Show(this,e.Location);return;
        }
        if(e.Button!=MouseButtons.Left)return;
        var mode=ModeAt(e.Location);
        if(mode.HasValue){
            if(mode.Value!=warp)SetWarp(mode.Value);
            return;
        }
        if(e.Clicks==2){ToggleScreen();return;}
        if(e.Y>=offsetY+S(MapHeight)&&e.Y<offsetY+S(WidgetHeight)&&e.X>=offsetX&&e.X<offsetX+S(660)){
            boxes[Math.Min(2,(e.X-offsetX)*3/S(660))].Focus();return;
        }
        if(!fullScreen){dragStart=PointToScreen(e.Location);dragOrigin=Location;Capture=true;}
    }
    static string CityDate(DateTime local,TimeSpan off){
        return local.ToString("ddd, MMM d, \\'yy",CultureInfo.InvariantCulture)+"  (UTC"+
            (off<TimeSpan.Zero?"-":"+")+off.Duration().ToString(@"h\:mm",CultureInfo.InvariantCulture)+")";
    }
    void CityLine(Graphics g,int index,int line,string text,Color color,Font font=null){
        var b=boxes[index];
        font=font??b.Font;
        var bounds=new Rectangle(b.Left,b.Top+line*b.Font.Height,b.Width,font.Height);
        TextRenderer.DrawText(g,text,font,bounds,color,
            TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
    }
    static void Dot(Graphics g,Color c,float x,float y,float radius){
        using(var brush=new SolidBrush(c))g.FillEllipse(brush,x-radius,y-radius,2*radius,2*radius);
    }
    // The Sun's round disc, inside its rays. The Moon is drawn at this same size.
    const float SunRadius=15.125f, SunDisk=SunRadius*.497f;
    enum Artwork { Classic, Shaded, Detailed }
    static Artwork ArtworkFor(int width){
        return width<800?Artwork.Classic:width<=1200?Artwork.Shaded:Artwork.Detailed;
    }
    void Sun(Graphics g,float x,float y){
        if(x+SunRadius<0||x-SunRadius>660)return;
        const int rays=12;
        var outline=new PointF[2*rays];
        for(int i=0;i<outline.Length;i++){
            double angle=i*Math.PI/rays;
            double r=i%2==1?SunRadius*.52:SunRadius*.98;
            outline[i]=new PointF(x+(float)(r*Math.Cos(angle)),y+(float)(r*Math.Sin(angle)));
        }
        if(ArtworkFor(S(660))==Artwork.Classic){
            var yellow=C(0xffef00);
            using(var fill=new SolidBrush(yellow))g.FillPolygon(fill,outline);
            using(var border=new Pen(C(0x222122),.68f)){
                border.LineJoin=LineJoin.Bevel;
                g.DrawPolygon(border,outline);
            }
            Dot(g,yellow,x,y,SunDisk);
            using(var ring=new Pen(C(0xf58c19),.65f))
                g.DrawEllipse(ring,x-SunDisk,y-SunDisk,2*SunDisk,2*SunDisk);
            return;
        }
        using(var gold=new SolidBrush(C(0xffcd10)))g.FillPolygon(gold,outline);
        using(var amber=new SolidBrush(C(0xf7a709))){
            var face=new PointF[3];
            face[0]=new PointF(x,y);
            for(int i=0;i<outline.Length;i+=2){
                face[1]=outline[i];face[2]=outline[i+1];
                g.FillPolygon(amber,face);
            }
        }
        using(var border=new Pen(C(0x102e42),.6f)){
            border.LineJoin=LineJoin.Bevel;
            g.DrawPolygon(border,outline);
        }
        Disc(g,x,y,0xfff887,0xffce0a,0xce7300);
    }

    // Both rims are drawn inside the same outer radius, including at fractional zoom.
    static void Disc(Graphics g,float x,float y,int center,int edge,int rim){
        const float inner=SunDisk-.5f;
        Dot(g,C(rim),x,y,SunDisk);
        using(var path=new GraphicsPath()){
            path.AddEllipse(x-inner,y-inner,2*inner,2*inner);
            using(var fill=new PathGradientBrush(path)){
                fill.CenterColor=C(center);
                fill.SurroundColors=new[]{C(edge)};
                g.FillPath(fill,path);
            }
        }
    }
    static bool AboveHorizon(Place p,DateTime utc){
        double dec,lon;
        Solar(utc,out dec,out lon);
        // Standard apparent sunrise includes refraction and the Sun's radius.
        return SinD(p.lat)*SinD(dec)+Math.Cos(p.lat*Rad)*Math.Cos(dec*Rad)*
            Math.Cos((p.lon-lon)*Rad)>=SinD(-.833);
    }
    static bool MoonAboveHorizon(Place p,DateTime utc){
        var m=Lunar(utc);
        // USNO upper-limb convention on a level horizon. The map coordinates
        // are geocentric, so subtract the lunar radius and 34 arcmin of
        // refraction from the horizontal parallax to get the center altitude.
        double threshold=Math.Asin(6378.137/m.distanceKm)
            -Math.Asin(1737.4/m.distanceKm)-34.0/60*Rad;
        double altitudeSin=SinD(p.lat)*SinD(m.lat)+Math.Cos(p.lat*Rad)
            *Math.Cos(m.lat*Rad)*Math.Cos((p.lon-m.lon)*Rad);
        return altitudeSin>=Math.Sin(threshold);
    }

    static void FindEvents(Place p,DateTime date,Func<Place,DateTime,bool> above,
                           Action<bool,DateTime> record){
        // Scan UTC so short/long local days and skipped midnights work.
        var midnight=DateTime.SpecifyKind(date,DateTimeKind.Utc);
        var start=midnight.AddHours(-14).AddMinutes(-1);
        var end=midnight.AddHours(38);
        bool up=above(p,start);
        for(var t=start.AddMinutes(1);t<=end;t=t.AddMinutes(1)){
            bool next=above(p,t);
            if(next==up)continue;
            up=next;
            var left=t.AddMinutes(-1);
            var right=t;
            for(int step=0;step<10;step++){
                var mid=left.AddTicks((right-left).Ticks/2);
                if(above(p,mid)==up)right=mid;
                else left=mid;
            }
            // Assign the event to its actual local date before rounding in UTC.
            if(TimeZoneInfo.ConvertTimeFromUtc(right,p.tz).Date!=date)continue;
            long minute=TimeSpan.TicksPerMinute;
            long ticks=((right.Ticks+minute/2)/minute)*minute;
            var rounded=TimeZoneInfo.ConvertTimeFromUtc(new DateTime(ticks,DateTimeKind.Utc),p.tz);
            if(rounded.Date!=date)
                rounded=TimeZoneInfo.ConvertTimeFromUtc(new DateTime(ticks-minute,DateTimeKind.Utc),p.tz);
            record(up,rounded);
        }
    }
    static void UpdateEvents(Place p,DateTime date){
        if(p.moonrise!=null&&p.eventDate==date)return;
        p.sunrise=p.sunset=null;
        p.moonrise=new List<DateTime>();
        p.moonset=new List<DateTime>();
        FindEvents(p,date,AboveHorizon,(up,time)=>{
            if(up && !p.sunrise.HasValue)p.sunrise=time;
            if(!up && !p.sunset.HasValue)p.sunset=time;
        });
        // A long local day can include two rises or two sets.
        FindEvents(p,date,MoonAboveHorizon,(up,time)=>(up?p.moonrise:p.moonset).Add(time));
        p.eventDate=date;
    }
    static string MoonTimes(List<DateTime> times,string fmt){
        return times.Count==0?"None today":String.Join(", ",
            times.Select(t=>t.ToString(fmt,CultureInfo.InvariantCulture)));
    }
    string PinTip(Place p,DateTime utc){
        if(p.tz==null)try{p.tz=TimeZoneInfo.FindSystemTimeZoneById(p.zone);}
        catch(TimeZoneNotFoundException){return p.Label+" · Time zone unavailable";}
        var date=TimeZoneInfo.ConvertTimeFromUtc(utc,p.tz).Date;
        if(date==DateTime.MinValue.Date||date==DateTime.MaxValue.Date)
            return p.Label+" · Horizon times unavailable at calendar limit";
        UpdateEvents(p,date);
        var culture=CultureInfo.InvariantCulture;
        string fmt=format24?"HH:mm":"h:mm tt";
        string heading=p.Label+" · "+date.ToString("ddd, MMM d",culture);
        if(p.lat>North)heading+=Environment.NewLine+"North of map area";
        if(p.lat<South)heading+=Environment.NewLine+"South of map area";
        string nl=Environment.NewLine;
        // A tab separates each card label from its value. Plain lines span both columns.
        string solar=!p.sunrise.HasValue && !p.sunset.HasValue
            ?(AboveHorizon(p,utc)?"Midnight sun":"Polar night")
            :"Sunrise\t"+(p.sunrise.HasValue?p.sunrise.Value.ToString(fmt,culture):"None today")+nl+
             "Sunset\t"+(p.sunset.HasValue?p.sunset.Value.ToString(fmt,culture):"None today");
        return heading+nl+solar+nl+
            "Moonrise\t"+MoonTimes(p.moonrise,fmt)+nl+
            "Moonset\t"+MoonTimes(p.moonset,fmt);
    }
    string cardText="";
    PointF cardAnchor;
    string MapTip(float x,float y,out PointF anchor){
        anchor=PointF.Empty;
        if(y<0||y>=MapHeight||x<0||x>=660)return "";
        Place nearest=null;
        double best=100;
        foreach(var p in chosen){
            if(p==null)continue;
            double distance=(x-p.X)*(x-p.X)+(y-p.Y)*(y-p.Y);
            if(distance<=best){nearest=p;best=distance;}
        }
        if(nearest!=null){
            anchor=new PointF(nearest.X,nearest.Y);
            var eclipse=ShadowTip(nearest.lat,nearest.lon);
            return PinTip(nearest,now)+(eclipse==""?"":Environment.NewLine+eclipse);
        }
        if(hideSymbols&&shadow!=null)return "";
        double dx=Math.Abs(x-moon.X),dy=y-moon.Y;
        dx=Math.Min(dx,660-dx);
        double moonDistance=dx*dx+dy*dy;
        dx=Math.Abs(x-SunX);dy=y-SunY;
        dx=Math.Min(dx,660-dx);
        double sunDistance=dx*dx+dy*dy;
        // Where the two overlap, the nearer centre wins.
        // Attach to the visible copy of the symbol at the international date line.
        if(moonDistance<=196&&(sunDistance>256||moonDistance<sunDistance)){
            anchor=new PointF(moon.X+660*(float)Math.Round((x-moon.X)/660),moon.Y);
            return String.Format("{0} · {1:0}% illuminated",moon.Phase,100*moon.lit)
                +Environment.NewLine+Coordinates(moon.lat,moon.lon);
        }
        if(sunDistance>256)return "";
        anchor=new PointF(SunX+660*(float)Math.Round((x-SunX)/660),SunY);
        return "Sun directly overhead"+Environment.NewLine+Coordinates(sunLat,sunLon);
    }
    static string Coordinates(double lat,double lon){
        return String.Format(CultureInfo.InvariantCulture,
            "Latitude\t{0:F2}° {1}\nLongitude\t{2:F2}° {3}",
            Math.Abs(lat),lat<0?"S":"N",Math.Abs(lon),lon<0?"W":"E");
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(dragStart.HasValue&&Capture&&e.Button==MouseButtons.Left){
            var pt=PointToScreen(e.Location);
            int dx=pt.X-dragStart.Value.X,dy=pt.Y-dragStart.Value.Y;
            Location=new Point(dragOrigin.X+dx,dragOrigin.Y+dy);
            return;
        }
        bool onSwitch=ModeAt(e.Location).HasValue||OverBanner(e.Location);
        Cursor=onSwitch?Cursors.Hand:Cursors.Default;
        if(onSwitch){
            ClearCard();
            var playback=PlaybackAt(e.Location);
            tips.SetToolTip(this,playback.HasValue?(playback.Value?"Play (Space)":"Pause (Space)"):
                OverBanner(e.Location)&&!editingTime?"Click to edit UTC date and time":"");
            return;
        }
        UpdateMapTip(e.Location);
    }
    void UpdateMapTip(Point location){
        if(OverBanner(location)||ModeAt(location).HasValue){ClearCard();return;}
        float x=(location.X-offsetX)/scale,y=(location.Y-offsetY)/scale;
        PointF anchor;
        string text=MapTip(x,y,out anchor);
        if(text!=cardText||anchor!=cardAnchor){
            cardText=text;
            cardAnchor=anchor;
            Invalidate();
        }
        // The shadow covers a broad area, so keep its cursor-based readout.
        string tip=text==""&&shadow!=null&&x>=0&&x<660&&y>=0&&y<MapHeight
            ?ShadowTip(LatitudeRadians(y/MapHeight)/Rad,x*360/660-180):"";
        if(tips.GetToolTip(this)!=tip)tips.SetToolTip(this,tip);
    }
    void ClearCard(){
        if(cardText=="")return;
        cardText="";
        Invalidate();
    }
    RectangleF DrawCard(Graphics g){
        if(cardText=="")return RectangleF.Empty;
        RectangleF panelBounds;
        var lines=cardText.Replace("\r","").Split('\n');
        var state=g.Save();
        // Use the demo's 1320 px design units, with a legible minimum font size.
        float unit=Math.Max(.56f,scale/2)/scale;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(unit,unit);
        float x=cardAnchor.X/unit,y=cardAnchor.Y/unit;
        var gold=C(0xffce73);
        using(var title=Face(23,true))
        using(var label=Face(22))
        using(var value=Face(22,true))
        using(var fmt=StringFormat.GenericTypographic)
        using(var edge=new Pen(gold,2))
        using(var bg=new SolidBrush(C(0x101d30)))
        using(var heading=new SolidBrush(gold))
        using(var muted=new SolidBrush(C(0xc0d2e5)))
        using(var bright=new SolidBrush(C(0xf4f7fc))){
            // Let fractional line heights round up without clipping the final line.
            fmt.FormatFlags|=StringFormatFlags.NoClip;
            float width=303,split=161;
            var rows=lines.Skip(1).Select(line=>line.Split('\t')).ToArray();
            foreach(var row in rows)
                if(row.Length==2)split=Math.Max(split,40+g.MeasureString(row[0],label,1000,fmt).Width);
            foreach(var row in rows)
                width=Math.Max(width,(row.Length==2?split:17)+18+g.MeasureString(row.Last(),value,1000,fmt).Width);
            float room=Math.Max(x,660/unit-x)-55;
            width=Math.Min(room,Math.Max(width,35+g.MeasureString(lines[0],title,1000,fmt).Width));
            float top=22+Math.Max(32,g.MeasureString(lines[0],title,(int)(width-34),fmt).Height);
            // A central pin in a narrow window can leave too little space for
            // an eclipse summary or two moonrises on the same local date.
            float height=top;
            var cells=new RectangleF[rows.Length];
            for(int i=0;i<rows.Length;i++){
                float start=rows[i].Length==2?split:17;
                int available=(int)(width-start-17);
                float h=Math.Max(32,g.MeasureString(rows[i].Last(),value,available,fmt).Height);
                cells[i]=new RectangleF(start,height,available,h+6);
                height+=h;
            }
            height+=18;
            bool right=x+42+width<=660/unit-12;
            float left=right?x+42:x-42-width;
            float bottom=(warp?BannerTop-4:MapHeight-6)/unit;
            float above=Math.Max(34/unit,Math.Min(y-height*.645f,bottom-height));
            float endX=right?left:left+width,endY=Math.Max(18,Math.Min(height-18,y-above-40))+above;
            float dx=endX-x,dy=endY-y;
            float gap=15/(float)Math.Sqrt(dx*dx+dy*dy);
            g.DrawLine(edge,x+dx*gap,y+dy*gap,endX,endY);
            panelBounds=new RectangleF(left*unit,above*unit,width*unit,height*unit);
            g.TranslateTransform(left,above);
            using(var panel=Rounded(width,height,16)){
                g.FillPath(bg,panel);g.DrawPath(edge,panel);
            }
            g.DrawString(lines[0],title,heading,new RectangleF(17,10,width-34,top-10),fmt);
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];
                if(row.Length==2)g.DrawString(row[0],label,muted,17,cells[i].Y,fmt);
                g.DrawString(row.Last(),value,bright,cells[i],fmt);
            }
        }
        g.Restore(state);
        return panelBounds;
    }
    protected override void OnMouseLeave(EventArgs e){
        ClearCard();
        tips.SetToolTip(this,"");
        base.OnMouseLeave(e);
    }
    // Map direction, in radians, of the lit limb: the start of the great circle from the
    // sublunar point toward the subsolar point. A short step along it is projected,
    // so the result follows the Miller stretch and crosses 180° longitude correctly.
    float MoonSunAngle(){
        double lat=moon.lat*Rad,sun=sunLat*Rad,dl=(sunLon-moon.lon)*Rad,step=.5*Rad;
        double bearing=Math.Atan2(Math.Sin(dl)*Math.Cos(sun),
            Math.Cos(lat)*Math.Sin(sun)-Math.Sin(lat)*Math.Cos(sun)*Math.Cos(dl));
        double next=Math.Asin(Math.Sin(lat)*Math.Cos(step)+Math.Cos(lat)*Math.Sin(step)*Math.Cos(bearing));
        double east=Math.Atan2(Math.Sin(bearing)*Math.Sin(step)*Math.Cos(lat),
            Math.Cos(step)-Math.Sin(lat)*Math.Sin(next));
        return (float)Math.Atan2(MapY(next/Rad)-moon.Y,east/Rad*660/360);
    }
    // Stylized near-side geography in a unit system with a 100-unit radius.
    // Keep the surface north-up. Only the phase mask follows the Sun.
    static void LunarSurface(Graphics g,float diameter,Artwork artwork){
        using(var sea=new SolidBrush(Color.FromArgb(78,13,24,41))){
            // Oceanus Procellarum, Mare Imbrium and Mare Nubium.
            g.FillClosedCurve(sea,new PointF[]{
                new PointF(-89,-13),new PointF(-76,-44),new PointF(-63,-39),
                new PointF(-54,-47),new PointF(-52,-57),new PointF(-33,-71),new PointF(-9,-62),
                new PointF(-5,-44),new PointF(-13,-38),new PointF(-22,-25),new PointF(-42,-27),
                new PointF(-47,-15),new PointF(-35,1),new PointF(-43,9),new PointF(-38,18),
                new PointF(-16,24),new PointF(-13,42),new PointF(-37,43),
                new PointF(-49,25),new PointF(-71,17),new PointF(-83,24)});
            // Serenitatis, Tranquillitatis, Fecunditatis and Crisium.
            g.FillEllipse(sea,3,-56,36,33);
            g.FillClosedCurve(sea,new PointF[]{
                new PointF(15,-18),new PointF(33,-27),new PointF(42,-22),new PointF(52,-23),
                new PointF(59,-11),new PointF(74,-6),new PointF(69,17),
                new PointF(53,12),new PointF(46,1),new PointF(39,-2),new PointF(23,5)});
            g.FillEllipse(sea,69,-34,16,21);
            g.FillEllipse(sea,-66,27,19,16);
        }
        // Omit subpixel relief in the compact widget.
        if(artwork==Artwork.Shaded)return;
        using(var rays=new Pen(Color.FromArgb(73,255,250,224),Math.Max(1.4f,58/diameter))){
            for(int i=0;i<13;i++){
                double angle=i*2*Math.PI/13;
                float length=angle<Math.PI?16+i%3*4:28+i%4*9;
                g.DrawLine(rays,-14,66,-14+length*(float)Math.Cos(angle),66+length*(float)Math.Sin(angle));
            }
        }
        using(var light=new Pen(Color.FromArgb(174,255,250,227),1.8f))
        using(var shade=new Pen(Color.FromArgb(145,17,27,43),1.8f)){
            Crater(g,light,shade,-14,66,7,5); // Tycho
            Crater(g,light,shade,-34,-15,6,6); // Copernicus
            if(diameter<26)return;
            Crater(g,light,shade,-15,-78,6,3);
            Crater(g,light,shade,52,42,6,5);
            Crater(g,light,shade,40,25,4,4);
            Crater(g,light,shade,-56,58,5,3);
            Crater(g,light,shade,20,69,5,3);
            Crater(g,light,shade,78,28,3,5);
            Crater(g,light,shade,-62,-19,3,4);
            Crater(g,light,shade,1,14,3,3);
        }
    }
    static void Crater(Graphics g,Pen light,Pen shade,float x,float y,float rx,float ry){
        g.DrawArc(shade,x-rx,y-ry,2*rx,2*ry,140,180);
        g.DrawArc(light,x-rx,y-ry,2*rx,2*ry,320,180);
    }
    void DrawMoon(Graphics g,float x,float y){
        if(x+SunDisk<0||x-SunDisk>660)return;
        var artwork=ArtworkFor(S(660));
        bool classic=artwork==Artwork.Classic;
        if(classic){
            Dot(g,Color.FromArgb(110,6,16,32),x,y,1.2f*SunDisk);
            Dot(g,C(0x243450),x,y,SunDisk);
        }else Disc(g,x,y,0x465b76,0x31455e,0xb9e4ed);
        var state=g.Save();
        g.TranslateTransform(x,y);
        float unit=(classic?SunDisk:SunDisk-.5f)/100;
        g.ScaleTransform(unit,unit);
        var surface=g.Save();
        g.RotateTransform(MoonSunAngle()/(float)Rad);
        // The terminator is a half ellipse whose width changes with the phase.
        var edge=new PointF[130];
        for(int k=0;k<=64;k++){
            double angle=Math.PI*k/64;
            float dx=100*(float)Math.Sin(angle);
            float dy=-100*(float)Math.Cos(angle);
            edge[k]=new PointF(dx,dy);
            edge[129-k]=new PointF(dx*(float)(1-2*moon.lit),dy);
        }
        using(var brush=new SolidBrush(C(classic?0xf5f5e9:0xffefca)))g.FillPolygon(brush,edge);
        g.Restore(surface);
        if(classic){
            using(var pen=new Pen(C(0xc1d3e8),9f))g.DrawEllipse(pen,-100,-100,200,200);
        }else LunarSurface(g,2*SunDisk*scale,artwork);
        g.Restore(state);
    }
    bool showSunPath=true,showMoonPath=true;
    PointF[][] sunTrack,moonTrack;

    ToolStripMenuItem PathItem(bool lunar){
        var item=new ToolStripMenuItem(lunar?"Show Moon’s path":"Show Sun’s path");
        item.Checked=lunar?showMoonPath:showSunPath;
        item.Click+=delegate{
            item.Checked=!item.Checked;
            if(lunar)showMoonPath=item.Checked;
            else showSunPath=item.Checked;
            Save();
            Invalidate();
        };
        return item;
    }

    // Unwrap longitudes before drawing translated copies at the map edges.
    static PointF[] SampleTrack(DateTime utc,bool lunar,int direction){
        var pts=new PointF[145];
        for(int i=0;i<pts.Length;i++){
            long ticks=utc.Ticks+direction*5*i*TimeSpan.TicksPerMinute;
            DateTime time=new DateTime(Math.Max(0,Math.Min(DateTime.MaxValue.Ticks,ticks)),DateTimeKind.Utc);
            double lat,lon;
            if(lunar){var m=Lunar(time);lat=m.lat;lon=m.lon;}
            else Solar(time,out lat,out lon);
            float x=(float)(330+lon*660/360);
            if(i>0)x+=660*(float)Math.Round((pts[i-1].X-x)/660);
            pts[i]=new PointF(x,MapY(lat));
        }
        return pts;
    }
    void DrawTrack(Graphics g,bool lunar,PointF[][] halves){
        Color ink=lunar?C(0xf0f9ff):C(0xffe68c);
        float w=Math.Max(1.05f/scale,.76f);
        using(var pen=new Pen(Color.FromArgb(131,ink),w))
        using(var arrow=new SolidBrush(Color.FromArgb(S(660)>1200?205:S(660)<800?116:157,ink))){
            pen.DashPattern=new[]{5.5f,4.5f};
            foreach(int direction in new[]{-1,1}){
                var pts=halves[direction<0?0:1];
                for(int copy=-1;copy<=1;copy++){
                    float start=pts[0].X+660*copy,end=pts[pts.Length-1].X+660*copy;
                    if(Math.Max(start,end)<-8||Math.Min(start,end)>668)continue;
                    var state=g.Save();
                    g.TranslateTransform(660*copy,0);
                    g.DrawLines(pen,pts);
                    const int step=12; // Twelve 5-minute samples per hour.
                    for(int i=step;i<pts.Length;i+=step){
                        // The two solar endpoints nearly coincide.
                        if(i==pts.Length-1 && !lunar && direction<0)continue;
                        var a=pts[Math.Min(pts.Length-1,i-direction)];var b=pts[Math.Min(pts.Length-1,i+direction)];
                        var local=g.Save();
                        g.TranslateTransform(pts[i].X,pts[i].Y);
                        g.RotateTransform((float)(Math.Atan2(b.Y-a.Y,b.X-a.X)/Rad));
                        float h=Math.Max(3.6f/scale,2.8f)*(S(660)<800?.60f:S(660)<=1200?.78f:1);
                        g.FillPolygon(arrow,new[]{new PointF(h,0),new PointF(-h,.75f*h),new PointF(-.55f*h,0),new PointF(-h,-.75f*h)});
                        g.Restore(local);
                    }
                    g.Restore(state);
                }
            }
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.TranslateTransform(offsetX,offsetY);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var muted=C(0xadbed3);
        var state=g.Save();
        using(var map=Rounded(660,MapHeight,15))g.SetClip(map,CombineMode.Intersect);
        // While Time warp plays, the map redraws about 25 times a second. A faster filter keeps
        // that smooth at large sizes. The full-quality filter returns when playback stops.
        g.InterpolationMode=warpRate==0?InterpolationMode.HighQualityBilinear:
            S(660)<1200?InterpolationMode.Bilinear:InterpolationMode.NearestNeighbor;
        g.DrawImage(world,new Rectangle(0,0,660,MapHeight));
        using(var pen=new Pen(Color.FromArgb(28,255,255,255),.7f)){
            for(int lon=-165;lon<180;lon+=15){
                float x=(lon+180)*660f/360;
                g.DrawLine(pen,x,0,x,MapHeight);
            }
            for(int lat=-60;lat<=75;lat+=15)if(lat!=0)g.DrawLine(pen,0,MapY(lat),660,MapY(lat));
        }
        // Tropic of Cancer, Equator and Tropic of Capricorn, in coral and without labels.
        using(var pen=new Pen(Color.FromArgb(92,0xff,0x8a,0x6e),.8f))
            foreach(double lat in new[]{Tropic,0,-Tropic})g.DrawLine(pen,0,MapY(lat),660,MapY(lat));
        DrawCenter(g);
        if(showSunPath)DrawTrack(g,false,sunTrack);
        if(showMoonPath)DrawTrack(g,true,moonTrack);
        // Stacking order, bottom to top: city dots, Sun, Moon.
        for(int j=0;j<chosen.Length;j++){
            var point=chosen[j];
            if(point==null)continue;
            float px=point.X,py=point.Y;
            Dot(g,BackColor,px,py,6);Dot(g,colors[j],px,py,4);Dot(g,BackColor,px,py,1.5f);
        }
        // The Moon passes over the Sun, as in a solar eclipse: draw the Sun first so the Moon covers it.
        if(!hideSymbols||shadow==null){
            for(int i=-1;i<=1;i++)Sun(g,SunX+660*i,SunY);
            for(int i=-1;i<=1;i++)DrawMoon(g,moon.X+660*i,moon.Y);
        }
        DrawLocator(g);
        DrawTimeSwitch(g);
        DrawCard(g);
        g.Restore(state);
        using(var pen=new Pen(C(0x2a3b52),.7f)){
            g.DrawLine(pen,220,MapHeight+10,220,MapHeight+60);g.DrawLine(pen,440,MapHeight+10,440,MapHeight+60);
        }
        for(int i=0;i<3;i++)Dot(g,colors[i],i*220+15,MapHeight+16,4);
        g.ResetTransform();
        for(int i=0;i<3;i++){
            var p=chosen[i];
            if(p==null){CityLine(g,i,1,"+  City or country",muted);continue;}
            if(p.tz==null)try{p.tz=TimeZoneInfo.FindSystemTimeZoneById(p.zone);}
            catch(TimeZoneNotFoundException){CityLine(g,i,1,"Zone unavailable",muted);continue;}
            var local=TimeZoneInfo.ConvertTimeFromUtc(now,p.tz);
            CityLine(g,i,1,local.ToString(format24?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture),warp?WarpInk:ForeColor);
            CityLine(g,i,2,CityDate(local,p.tz.GetUtcOffset(now)),warp?WarpMuted:muted,dateFont);
        }
    }
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        bool test=args.Contains("--test");
        using(var app=new Sunlight(test)){
            if(!test){Application.Run(app);return;}
            try{app.Check();}catch(Exception ex){File.WriteAllText("test-error.txt",ex.ToString());Environment.ExitCode=1;}
        }
    }
    string CheckCard(){
        if(cardText==""||tips.GetToolTip(this)!="")throw new Exception("Expected only a map card");
        using(var image=new Bitmap(Width,Height))
        using(var g=Graphics.FromImage(image)){
            g.ScaleTransform(scale,scale);
            var bounds=DrawCard(g);
            if(bounds.Width<150||bounds.Height<55||bounds.Left<2||bounds.Right>658||
               bounds.Top<30||bounds.Bottom>(warp?BannerTop:MapHeight))
                throw new Exception("Map card bounds "+bounds);
        }
        return cardText;
    }
    void CheckCorners(){
        if(ClientSize!=Size||Height!=S(WidgetHeight))throw new Exception("Frame dimensions "+Size+" / "+ClientSize);
        if(Region.IsVisible(0,0)||Region.IsVisible(Width-1,0)||Region.IsVisible(0,Height-1)||
           Region.IsVisible(Width-1,Height-1)||!Region.IsVisible(Width/2,1)||Height!=S(WidgetHeight))
            throw new Exception("Widget outline");
    }
    void CheckPaths(){
        foreach(var halves in new[]{sunTrack,moonTrack})
            foreach(var pts in halves){
                if(pts.Length!=145)throw new Exception("Track duration");
                for(int i=1;i<pts.Length;i++)
                    if(Math.Abs(pts[i].X-pts[i-1].X)>4||
                       (pts==halves[1]?pts[i].X>=pts[i-1].X:pts[i].X<=pts[i-1].X))
                            throw new Exception("Path direction or wrap");
            }
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".txt");
        try{
            if(!showSunPath||!showMoonPath)throw new Exception("Initial path settings");
            File.WriteAllLines(file,new[]{"720","0","0","0","0","","",""});
            for(int n=0;n<=4;n++){
                using(var view=new Sunlight(true,file)){
                    int expected=new[]{3,2,0,1,3}[n];
                    if(view.showSunPath!=((expected&1)!=0)||view.showMoonPath!=((expected&2)!=0))
                        throw new Exception("Path settings after restart");
                    if(n==4)break;
                    using(var item=view.PathItem(n%2==1))item.PerformClick();
                    if(view.saveTimer.Enabled)throw new Exception("Path save pending");
                }
            }
        }finally{File.Delete(file);}
    }
    void CheckZoom(){
        foreach(int dpi in new[]{96,120,144,192}){
            if(ScaleWidth(720,96,dpi)!=dpi*15/2)throw new Exception("Default DPI width");
        }
        var msg=new Message();
        foreach(Keys plus in new[]{Keys.Oemplus,Keys.Shift|Keys.Oemplus,Keys.Add}){
            Fit(540);
            int before=Width;
            if(!ProcessCmdKey(ref msg,Keys.Control|plus)||Width<=before)
                throw new Exception("Zoom in");
            Keys minus=plus==Keys.Add?Keys.Subtract:Keys.OemMinus;
            if(!ProcessCmdKey(ref msg,Keys.Control|minus)||Math.Abs(Width-before)>1)
                throw new Exception("Zoom out");
        }
        foreach(Keys reset in new[]{Keys.D0,Keys.NumPad0}){
            Fit(DefaultWidth());
            int expected=Width;
            Fit(450);
            if(!ProcessCmdKey(ref msg,Keys.Control|reset)||Width!=expected)
                throw new Exception("DPI reset");
        }
    }
    void CheckTimeWarp(){
        Fit(760);
        var before=Bounds;
        if(warp||warpOffset!=TimeSpan.Zero||warpRate!=0)throw new Exception("Starts live");
        showSunPath=true;showMoonPath=false;
        SetWarp(true);
        if(showSunPath||showMoonPath)throw new Exception("Time warp hides paths");
        SetWarp(false);
        if(!showSunPath||showMoonPath)throw new Exception("Paths restored after Time warp");
        showMoonPath=true;
        SetWarp(true);
        HandleWheel(120,Keys.None);
        if(warpOffset!=TimeSpan.FromHours(1)||Bounds!=before)throw new Exception("Wheel hour");
        if(Math.Abs((now-DateTime.UtcNow).TotalHours-1)>.01)throw new Exception("Warped clock");
        HandleWheel(-120,Keys.Shift);
        if(warpOffset!=TimeSpan.FromHours(-23))throw new Exception("Shift wheel day");
        HandleWheel(60,Keys.None);
        if(warpOffset!=TimeSpan.FromHours(-22.5))throw new Exception("Fractional wheel");
        HandleWheel(-120,Keys.Control);
        if(Width>=before.Width||warpOffset!=TimeSpan.FromHours(-22.5))throw new Exception("Ctrl wheel resizes in Time warp");
        HandleWheel(120,Keys.Control|Keys.Shift);
        if(warpOffset!=TimeSpan.FromHours(-22.5))throw new Exception("Ctrl+Shift wheel moved time");
        Fit(760);
        var msg=new Message();
        ProcessCmdKey(ref msg,Keys.Control|Keys.Left);ProcessCmdKey(ref msg,Keys.Control|Keys.Shift|Keys.Right);
        if(warpOffset!=TimeSpan.FromSeconds(-81050))throw new Exception("Fine arrow keys");
        ProcessCmdKey(ref msg,Keys.Control|Keys.Right);ProcessCmdKey(ref msg,Keys.Control|Keys.Shift|Keys.Left);
        ProcessCmdKey(ref msg,Keys.Right);ProcessCmdKey(ref msg,Keys.Shift|Keys.Left);
        if(warpOffset!=TimeSpan.FromHours(-45.5))throw new Exception("Arrow keys");
        int wider=Width;
        if(!ProcessCmdKey(ref msg,Keys.Control|Keys.Oemplus)||Width<=wider)throw new Exception("Ctrl+Plus in Time warp");
        Fit(760);
        if(WarpOffsetText(TimeSpan.FromHours(38))!="+1 d 14 h"||WarpOffsetText(TimeSpan.FromHours(-5.5))!="−5 h 30 min"||
           WarpOffsetText(TimeSpan.FromMinutes(-20))!="−20 min"||WarpOffsetText(TimeSpan.Zero)!="Now"||
           WarpRateText(-3)!="Reverse, 1 s = 3 h"||WarpRateText(24)!="Forward, 1 s = 1 day")
            throw new Exception("Time warp labels");
        ProcessCmdKey(ref msg,Keys.Space);
        if(warpRate!=1||!playClock.IsRunning)throw new Exception("Play");
        HandleWheel(120,Keys.None);
        if(warpRate!=3)throw new Exception("Wheel speeds up");
        HandleWheel(-60,Keys.None);HandleWheel(-60,Keys.None);
        if(warpRate!=1)throw new Exception("Half notches");
        HandleWheel(-120*4,Keys.None);
        if(warpRate!=10.0/3600)throw new Exception("Wheel reaches 10 seconds");
        HandleWheel(-120,Keys.Shift);
        if(warpRate!=-10.0/3600)throw new Exception("Wheel reverses");
        HandleWheel(-120*20,Keys.None);
        if(warpRate!=-24)throw new Exception("Wheel reaches fastest reverse");
        HandleWheel(120*4,Keys.None);
        if(warpRate!=-1)throw new Exception("Wheel slows reverse");
        var start=warpOffset;
        System.Threading.Thread.Sleep(360);
        RefreshTime();
        double moved=(warpOffset-start).TotalHours;
        if(moved>-.3||moved<-1)throw new Exception("Reverse playback "+moved);
        ProcessCmdKey(ref msg,Keys.Space);
        if(warpRate!=0||playClock.IsRunning)throw new Exception("Pause");
        start=warpOffset;
        System.Threading.Thread.Sleep(50);
        RefreshTime();
        if(warpOffset!=start)throw new Exception("Paused offset moved");
        using(var img=new Bitmap(Width,Height)){
            using(var g=Graphics.FromImage(img))OnPaint(new PaintEventArgs(g,ClientRectangle));
            img.Save("preview-warp.png",ImageFormat.Png);
        }
        if(nowButton.IsEmpty)throw new Exception("Now button");
        var center=new Point((int)((nowButton.X+nowButton.Width/2)*scale),(int)((nowButton.Y+nowButton.Height/2)*scale));
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,center.X,center.Y,0));
        if(warpOffset!=TimeSpan.Zero||warp||!showSunPath||!showMoonPath)throw new Exception("Now button returns live");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,S(353),S(19),0));
        if(!warp)throw new Exception("Time Warp button");
        HandleWheel(240,Keys.None);
        ProcessCmdKey(ref msg,Keys.Home);
        if(warpOffset!=TimeSpan.Zero)throw new Exception("Home returns live");
        HandleWheel(240,Keys.None);Play(true);
        ProcessCmdKey(ref msg,Keys.Escape);
        if(warp||warpOffset!=TimeSpan.Zero||warpRate!=0||playClock.IsRunning||Math.Abs((now-DateTime.UtcNow).TotalMinutes)>1)
            throw new Exception("Leave Time warp");
        if(ProcessCmdKey(ref msg,Keys.Space)||warpRate!=0)throw new Exception("Space outside Time warp");
        TimeFrames();
    }
    // The longest date line must fit its column at every size.
    void CheckDateFits(List<string> lines){
        foreach(int width in new[]{450,760}){
            Fit(width);
            var b=boxes[1];
            int widest=0;string worst="";
            for(int day=0;day<7;day++)
            for(int month=1;month<=12;month++){
                var date=new DateTime(2026,month,28).AddDays(day);
                foreach(var off in new[]{TimeSpan.FromMinutes(765),TimeSpan.FromMinutes(-570),TimeSpan.FromHours(-10)}){
                    string text=CityDate(date,off);
                    int w=TextRenderer.MeasureText(text,dateFont,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width;
                    if(w>widest){widest=w;worst=text;}
                }
            }
            lines.Add(String.Format("Date line at {0} px: widest {1} of {2} px ({3})",width,widest,b.Width,worst));
            if(widest>b.Width)throw new Exception("Date line too wide at "+width);
        }
        Fit(760);
    }
    // Writes frame times for playback to timing.txt. Informational: it does not fail the tests.
    void TimeFrames(){
        var lines=new List<string>{"Screen "+Screen.FromRectangle(Bounds).WorkingArea.Size+", widget "+Size};
        try{CheckDateFits(lines);}
        finally{try{File.WriteAllLines("timing.txt",lines);}catch(IOException){}}
        SetWarp(true);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        const int frames=40;
        for(int i=0;i<frames;i++)MoveWarp(TimeSpan.FromMinutes(3));
        lines.Add(String.Format(CultureInfo.InvariantCulture,"Light and paths: {0:F1} ms/frame",watch.Elapsed.TotalMilliseconds/frames));
        foreach(int width in new[]{760,1300,1920})
        foreach(double rate in new[]{0.0,1.0}){
            float saved=scale;
            scale=width/660f;
            // Set the rate without starting the play clock, so only the paint path changes.
            warpRate=rate;
            using(var img=new Bitmap(width,S(WidgetHeight)))
            using(var g=Graphics.FromImage(img)){
                OnPaint(new PaintEventArgs(g,new Rectangle(0,0,img.Width,img.Height)));
                watch.Restart();
                for(int i=0;i<frames;i++){
                    g.ResetTransform();
                    OnPaint(new PaintEventArgs(g,new Rectangle(0,0,img.Width,img.Height)));
                }
                lines.Add(String.Format(CultureInfo.InvariantCulture,"Paint at {0} px, {1}: {2:F1} ms/frame",
                    width,rate==0?"paused":"playing",watch.Elapsed.TotalMilliseconds/frames));
            }
            warpRate=0;
            scale=saved;
        }
        SetWarp(false);
        try{File.WriteAllLines("timing.txt",lines);}catch(IOException){}
    }
    void CheckMoonTimes(){
        var austin=Matches("Austin").First(p=>p.region=="TX");
        var stamp=new DateTime(2026,12,17,16,0,0,DateTimeKind.Utc);
        string tip=PinTip(austin,stamp);
        Console.WriteLine(tip);
        if(!tip.Contains("Moonrise")||!tip.Contains("Moonset")||!tip.Contains(" PM")||
           austin.moonrise.Count!=1||austin.moonset.Count!=1||
           Math.Abs(austin.moonrise[0].TimeOfDay.TotalMinutes-759)>3||
           Math.Abs(austin.moonset[0].TimeOfDay.TotalMinutes-28)>3)
            throw new Exception("Austin lunar events");
        // Austin's 2026 spring and autumn clock changes. Crossings in UTC
        // exercise both sides of the missing or repeated local hour.
        var spring=new DateTime(2026,3,8,8,0,0,DateTimeKind.Utc);
        var autumn=new DateTime(2026,11,1,7,0,0,DateTimeKind.Utc);
        foreach(var transition in new[]{spring,autumn}){
            var times=new List<DateTime>();
            FindEvents(austin,transition.Date,(city,t)=>t>=transition.AddMinutes(-15)
                && t<transition.AddMinutes(15),(up,time)=>times.Add(time));
            if(times.Count!=2||times[0].Hour!=1||times[0].Minute!=45||
               times[1].Hour!=(transition==spring?3:1)||times[1].Minute!=15)
                throw new Exception("Local time at DST boundary");
        }
        var cached=austin.moonrise;
        format24=true;
        tip=PinTip(austin,stamp.AddMinutes(1));
        if(austin.moonrise!=cached||tip.Contains(" AM")||tip.Contains(" PM")||!tip.Contains("00:"))
            throw new Exception("Lunar cache or 24-hour format");
        format24=false;
        tip=PinTip(austin,stamp.AddHours(-12));
        Console.WriteLine(tip);
        if(austin.moonset.Count!=0||austin.moonrise.Count!=1||!tip.Contains("None today"))
            throw new Exception("Austin local date without moonset");
        var london=Matches("London").First(p=>p.code=="GB");
        tip=PinTip(london,new DateTime(2026,6,21,12,0,0,DateTimeKind.Utc));
        Console.WriteLine(tip);
        if(london.moonrise.Count!=1||london.moonset.Count!=1||
           Math.Abs(london.moonrise[0].TimeOfDay.TotalMinutes-760)>3||
           Math.Abs(london.moonset[0].TimeOfDay.TotalMinutes-34)>3)
            throw new Exception("London summer lunar events");
    }
    void Check(){
        CheckMoonTimes();
        CheckZoom();
        CheckPaths();
        CheckTimeWarp();
        CheckEclipses();
        if(ArtworkFor(450)!=Artwork.Classic||ArtworkFor(799)!=Artwork.Classic||
           ArtworkFor(800)!=Artwork.Shaded||ArtworkFor(1200)!=Artwork.Shaded||
           ArtworkFor(1201)!=Artwork.Detailed)throw new Exception("Artwork width thresholds");
        var sample=new DateTime(2026,12,14);
        if(CityDate(sample,TimeSpan.FromHours(-6))!="Mon, Dec 14, '26  (UTC-6:00)"||
           CityDate(sample,TimeSpan.FromMinutes(345))!="Mon, Dec 14, '26  (UTC+5:45)")
            throw new Exception("City date format");
        if(Math.Abs(MapY(North))>.001||Math.Abs(MapY(South)-MapHeight)>.001||
           Math.Abs(660*SpanY/(2*Math.PI)-MapHeight)>.5)throw new Exception("Miller extent");
        for(int lat=-72;lat<=80;lat++)
            if(Math.Abs(LatitudeRadians(MapY(lat)/(double)MapHeight)/Rad-lat)>.0001)
                throw new Exception("Miller inverse");
        foreach(var lake in new[]{new PointF(-87.3f,47.5f),new PointF(-77.7f,43.7f),new PointF(-82.5f,44.7f),
                                   new PointF(-81.3f,42.1f),new PointF(-86.9f,43.9f)})
            if(mask[(int)(MapY(lake.Y)*H/MapHeight)*W+(int)((180+lake.X)*5)]>100)
                throw new Exception("Lake missing "+lake);
        if(mask[(int)(MapY(43.9)*H/MapHeight)*W+475]<150)throw new Exception("Michigan peninsula missing");
        if(places.Any(p=>p.Y<6||p.Y>MapHeight-6))throw new Exception("Pin outside map");
        var reference=Lunar(new DateTime(1992,4,12,0,0,0,DateTimeKind.Utc));
        if(Math.Abs(reference.lat-13.77)>.1||Math.Abs(reference.lon+65.75)>.1)
            throw new Exception("Lunar position");
        var phases=new[]{"New Moon","First quarter","Full Moon","Last quarter"};
        int index=0;
        foreach(int minute in new[]{9*1440+52,17*1440+343,24*1440+88,30*1440+1140}){
            var stamp=new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc).AddMinutes(minute-1440);
            if(Lunar(stamp).Phase!=phases[index++])throw new Exception("Moon phase "+stamp);
        }
        {
            // The lit limb faces the Sun: the screenshot case (Sun to the lower left) and
            // a case across 180° longitude (Sun to the right, beyond the map edge).
            double savedLat=sunLat,savedLon=sunLon;var savedMoon=moon;
            sunLat=-23.26;sunLon=102.74;moon=new Moon{lat=-10.72,lon=172.17,lit=.31,waxing=true};
            double angle=MoonSunAngle()/Rad;
            if(angle<90||angle>180)throw new Exception("Moon faces Sun "+angle);
            sunLat=5;sunLon=-150;moon=new Moon{lat=5,lon=150,lit=.07,waxing=true};
            angle=MoonSunAngle()/Rad;
            if(Math.Abs(angle)>5)throw new Exception("Moon faces Sun across 180° "+angle);
            sunLat=savedLat;sunLon=savedLon;moon=savedMoon;
        }
        string temp=Path.Combine(Path.GetTempPath(),"Sunlight-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try{
            using(var item=StartupItem(temp)){
                if(item.Checked||!item.Enabled)throw new Exception("Unexpected initial startup state");
                item.PerformClick();
                if(!item.Checked)throw new Exception("Startup enable");
            }
            using(var item=StartupItem(temp)){
                if(!item.Checked)throw new Exception("Startup state did not persist");
                item.PerformClick();
                if(item.Checked||Directory.GetFiles(temp).Length!=0)throw new Exception("Startup disable");
            }
        }finally{
            File.Delete(Path.Combine(temp,"Sunlight Map.lnk"));
            Directory.Delete(temp);
        }
        double a,b;Solar(new DateTime(2026,3,20,12,0,0,DateTimeKind.Utc),out a,out b);
        if(Math.Abs(a)>.5||Math.Abs(b-1.85)>.5)throw new Exception("Equinox");
        foreach(var z in places.Select(p=>p.zone).Distinct())TimeZoneInfo.FindSystemTimeZoneById(z);
        Fit(760);CheckCorners();Opacity=0;Show();Application.DoEvents();using(var img=new Bitmap(Width,Height)){DrawToBitmap(img,ClientRectangle);using(var output=new Bitmap(Width,Height)){
            using(var g=Graphics.FromImage(output)){using(var clip=Rounded(Width,Height,S(15)))g.SetClip(clip,CombineMode.Replace);g.DrawImageUnscaled(img,0,0);}
            output.Save("preview.png",ImageFormat.Png);
        }}
        CheckTimeEditor();
        var june=new DateTime(2026,6,21,1,0,0,DateTimeKind.Utc);
        var london=chosen[1];
        Console.WriteLine(PinTip(london,june));
        if(!london.sunrise.HasValue||!london.sunset.HasValue||
            Math.Abs(london.sunrise.Value.TimeOfDay.TotalMinutes-283)>2||
            Math.Abs(london.sunset.Value.TimeOfDay.TotalMinutes-1281)>2)throw new Exception("London summer time");
        if(!PinTip(chosen[0],june).Contains("Jun 20")||!PinTip(chosen[2],june).Contains("Jun 21"))
            throw new Exception("Local date");
        var arctic=new Place("Tromso|Norway|NO|NOR||6965|1896|W. Europe Standard Time|0");
        if(!PinTip(arctic,june).Contains("Moonrise")||!PinTip(arctic,june.AddMonths(6)).Contains("Moonset")||
           !PinTip(arctic,june).Contains("Midnight sun")||!PinTip(arctic,june.AddMonths(6)).Contains("Polar night"))
            throw new Exception("Polar events");
        foreach(int width in new[]{450,760}){
            Fit(width);
            double savedLat=sunLat,savedLon=sunLon;
            var savedMoon=moon;
            moon.lon=0;
            foreach(int sign in new[]{-1,1}){
                sunLat=sign*23.25;sunLon=sign*179.75;
                foreach(int x in new[]{1,Width-2}){
                    OnMouseMove(new MouseEventArgs(MouseButtons.None,0,x,(int)(SunY*scale),0));
                    var text=CheckCard();
                    if(!text.Contains(sign<0?"23.25° S":"23.25° N")||
                       !text.Contains(sign<0?"179.75° W":"179.75° E"))throw new Exception("Sun hover");
                }
            }
            foreach(int sign in new[]{-1,1}){
                moon=new Moon{lat=sign*12.34,lon=sign*179.56,lit=.37,waxing=true};
                foreach(int x in new[]{1,Width-2}){
                    OnMouseMove(new MouseEventArgs(MouseButtons.None,0,x,(int)(moon.Y*scale),0));
                    var tip=CheckCard();
                    if(!tip.Contains("Waxing crescent · 37% illuminated")||
                       !tip.Contains(sign<0?"12.34° S":"12.34° N")||
                       !tip.Contains(sign<0?"179.56° W":"179.56° E"))throw new Exception("Moon hover");
                }
            }
            sunLat=savedLat;sunLon=savedLon;moon=savedMoon;
            foreach(var p in chosen){
                OnMouseMove(new MouseEventArgs(MouseButtons.None,0,(int)(p.X*scale),(int)(p.Y*scale),0));
                string tip=CheckCard();
                if(!tip.StartsWith(p.Label)||!tip.Contains("Sunrise")||!tip.Contains("Sunset")||
                   !tip.Contains("Moonrise")||!tip.Contains("Moonset"))throw new Exception("Pin hover");
            }
            OnMouseLeave(EventArgs.Empty);
            if(cardText!="")throw new Exception("Tooltip cleanup");
        }
        format24=true;
        if(!PinTip(london,june).Contains("21:"))throw new Exception("24-hour sunset");
        format24=false;
        if(Matches("Japan").First().name!="Tokyo"||Matches("UK").First().name!="London")throw new Exception("Country");
        boxes[1].Focus();Application.DoEvents();boxes[1].Text="Paris";Commit(1);if(chosen[1].name!="Paris")throw new Exception("Selection");
        boxes[1].Focus();boxes[1].Text="";Commit(1);if(chosen[1]!=null)throw new Exception("Clear");
        var before=Bounds;
        HandleWheel(120,Keys.None);
        HandleWheel(-120,Keys.Shift);
        if(Bounds!=before||warpOffset!=TimeSpan.Zero)throw new Exception("Unmodified or Shift wheel resized widget or moved time in Now mode");
        HandleWheel(-120,Keys.Control);
        CheckCorners();int smaller=Width;
        if(smaller>=before.Width)throw new Exception("Ctrl wheel down");
        HandleWheel(120,Keys.Control);
        if(Width<=smaller)throw new Exception("Ctrl wheel up");
        boxes[2].Focus();Application.DoEvents();boxes[2].Text="London";
        int pos=(list.ItemHeight+3)*65536+10;
        SendMessage(list.Handle,0x201,1,pos);SendMessage(list.Handle,0x202,0,pos);
        Application.DoEvents();
        if(chosen[2].code!="CA")throw new Exception("Mouse selection");
        Solar(new DateTime(2026,6,21,0,0,0,DateTimeKind.Utc),out a,out b);
        if(a<23.4||Math.Abs(b)<179)throw new Exception("June solstice");
        Solar(new DateTime(2026,12,21,12,0,0,DateTimeKind.Utc),out a,out b);
        if(a>-23.4||Math.Abs(b)>1)throw new Exception("December solstice");
        var texas=TimeZoneInfo.FindSystemTimeZoneById(Matches("Leander").First().zone);
        if(texas.GetUtcOffset(new DateTime(2026,7,1)).TotalHours!=-5||texas.GetUtcOffset(new DateTime(2026,1,1)).TotalHours!=-6)throw new Exception("DST");
        Console.WriteLine("Passed: "+places.Length+" places");
    }
}


