using System;
using System.Linq;
using System.Globalization;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Sunlight {
    // NASA Five Millennium Catalog. Store t0 in UT so t - t0 is also the
    // polynomial argument in dynamical hours, including across midnight.
    sealed class Eclipse {
        public readonly DateTime Origin,Peak;
        public readonly string Kind;
        public readonly double[] Coeff;
        public Eclipse(string line){
            var p=line.Split(' ');
            Coeff=p.Skip(3).Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray();
            Origin=DateTime.SpecifyKind(DateTime.ParseExact(p[0],"yyyyMMddHH",CultureInfo.InvariantCulture),
                DateTimeKind.Utc).AddSeconds(-Coeff[0]);
            Peak=Origin.AddSeconds(int.Parse(p[1],CultureInfo.InvariantCulture));
            Kind=p[2]=="T"?"Total":p[2]=="A"?"Annular":p[2]=="H"?"Hybrid":"Partial";
        }
        public override string ToString(){
            return Peak.ToString("yyyy MMM dd   HH:mm",CultureInfo.InvariantCulture)+" UTC    "+Kind;
        }
    }
    static readonly Eclipse[] Catalog=Lines("eclipses").Select(s=>new Eclipse(s)).ToArray();
    const double EarthB2=0.99330562001; // squared polar/equatorial radius (WGS84)
    sealed class Shadow {
        public readonly Eclipse Event;
        public readonly double X,Y,SinD,CosD,Mu,L1,L2,F1,F2;
        public Shadow(Eclipse e,DateTime utc){
            Event=e;
            var c=e.Coeff;
            double t=(utc-e.Origin).TotalHours;
            X=c[1]+t*(c[2]+t*(c[3]+t*c[4]));
            Y=c[5]+t*(c[6]+t*(c[7]+t*c[8]));
            double d=(c[9]+t*(c[10]+t*c[11]))*Rad;
            SinD=Math.Sin(d);CosD=Math.Cos(d);
            Mu=(c[12]+t*(c[13]+t*c[14])-c[0]*360/86164.09)*Rad;
            L1=c[15]+t*(c[16]+t*c[17]);
            L2=c[18]+t*(c[19]+t*c[20]);
            F1=c[21];F2=c[22];
        }
        // In the fundamental plane the outer radius is the sum of the
        // apparent disc radii, and the signed inner radius their difference.
        public static double Coverage(double distance,double outer,double inner){
            if(distance>=outer)return 0;
            double sun=(outer+inner)*.5,moon=(outer-inner)*.5;
            if(distance<=Math.Abs(inner))return inner<=0?1:moon*moon/(sun*sun);
            double u=(distance*distance+outer*inner)/(2*distance);
            double a=Math.Acos(Math.Max(-1,Math.Min(1,u/sun)));
            double b=Math.Acos(Math.Max(-1,Math.Min(1,(distance-u)/moon)));
            return Math.Max(0,Math.Min(1,(sun*sun*a+moon*moon*b-distance*Math.Sqrt(
                Math.Max(0,sun*sun-u*u)))/(Math.PI*sun*sun)));
        }
        public double Local(double latitude,double longitude,out string phase){
            double p=latitude*Rad,h=Mu+longitude*Rad,s=Math.Sin(p),c=Math.Cos(p);
            double n=1/Math.Sqrt(c*c+EarthB2*s*s);
            double a=n*c*Math.Cos(h),b=n*EarthB2*s;
            double z=a*CosD+b*SinD;
            double dx=X-n*c*Math.Sin(h),dy=Y-b*CosD+a*SinD;
            double r=Math.Sqrt(dx*dx+dy*dy),inner=L2-z*F2;
            phase=r>Math.Abs(inner)?"Partial":inner<0?"Total":"Annular";
            return s*SinD+c*CosD*Math.Cos(h)<=0?0:Coverage(r,L1-z*F1,inner);
        }
        // Intersect the shadow axis with the sunward side of the ellipsoid.
        public bool Center(out double lat,out double lon){
            double k=1/EarthB2-1,a=1+k*SinD*SinD,b=k*Y*CosD*SinD;
            double disc=b*b-a*(X*X+Y*Y*(1+k*CosD*CosD)-1);
            lat=lon=0;
            if(disc<0)return false;
            double z=(Math.Sqrt(disc)-b)/a,r=z*CosD-Y*SinD;
            lat=Math.Atan2((Y*CosD+z*SinD)/EarthB2,Math.Sqrt(X*X+r*r))/Rad;
            lon=((Math.Atan2(X,r)-Mu)/Rad+900)%360-180;
            return true;
        }
    }

    bool showShadow=true,showCenter,hideSymbols;
    Shadow shadow;
    Eclipse replay;
    readonly double[] east=new double[W],meridian=new double[W];
    void ShadeEclipse(DateTime utc){
        var e=Catalog.FirstOrDefault(v=>Math.Abs((utc-v.Origin).TotalHours)<=3);
        shadow=e==null?null:new Shadow(e,utc);
        var m=shadow;
        if(m==null||!showShadow)return;
        for(int x=0;x<W;x++){
            double h=m.Mu+((x+.5)*360/W-180)*Rad;
            east[x]=Math.Sin(h);meridian[x]=Math.Cos(h);
        }
        // Reject points outside the penumbra before computing disc overlap.
        for(int y=0;y<H;y++){
            double p=LatitudeRadians((y+.5)/H),s=Math.Sin(p),c=Math.Cos(p);
            double n=1/Math.Sqrt(c*c+EarthB2*s*s),r=n*c,b=n*EarthB2*s;
            double dy0=m.Y-b*m.CosD,z0=b*m.SinD;
            if(Math.Abs(m.X)>r+m.L1+.001)continue;
            for(int x=0;x<W;x++){
                double dx=m.X-r*east[x];
                if(Math.Abs(dx)>m.L1+.001)continue;
                double a=r*meridian[x],dy=dy0+a*m.SinD;
                double d2=dx*dx+dy*dy,z=z0+a*m.CosD,outer=m.L1-z*m.F1;
                if(d2>=outer*outer||s*m.SinD+c*m.CosD*meridian[x]<=0)continue;
                double inner=m.L2-z*m.F2,d=Math.Sqrt(d2);
                double f=Shadow.Coverage(d,outer,inner);
                int i=y*W+x;
                // Enhance the penumbra for teaching. The gold rim marks annularity.
                int color=Mix(pixels[i],0x030518,(int)(231*f));
                if(d<=Math.Abs(inner))color=inner<0?0x01020a:
                    inner-d<.0038?0xffcb67:Mix(color,0x100e21,150);
                pixels[i]=Opaque|color;
            }
        }
    }
    string ShadowTip(double lat,double lon){
        if(shadow==null||!showShadow)return "";
        string phase;
        double f=shadow.Local(lat,lon,out phase);
        if(f<=0)return "";
        return phase+" eclipse · "+(phase=="Total"?"100":Math.Min(99.9,100*f).ToString("0.0",CultureInfo.InvariantCulture))+"% of Sun covered";
    }
    // A locator, not a depiction of the width of totality or annularity.
    void DrawLocator(Graphics g){
        double lat,lon;
        if(shadow==null||!showShadow||!shadow.Center(out lat,out lon)||lat<South||lat>North)return;
        float x=(float)(330+lon*660/360),y=MapY(lat);
        using(var rim=new Pen(Color.FromArgb(235,255,222,145),.95f))
        using(var edge=new Pen(Color.FromArgb(190,5,10,22),2.1f)){
            foreach(var pen in new[]{edge,rim})
                for(int i=-1;i<=1;i++)g.DrawEllipse(pen,x+660*i-4,y-4,8,8);
        }
    }
    Eclipse trackEvent;
    readonly List<PointF> centerTrack=new List<PointF>();
    void DrawCenter(Graphics g){
        if(!showCenter||shadow==null||shadow.Event.Kind=="Partial")return;
        if(trackEvent!=shadow.Event){
            trackEvent=shadow.Event;
            centerTrack.Clear();
            for(int i=-360;i<=360;i++){
                double lat,lon;
                if(new Shadow(trackEvent,trackEvent.Origin.AddSeconds(i*30)).Center(out lat,out lon))
                    centerTrack.Add(new PointF((float)(330+lon*660/360),MapY(lat)));
            }
        }
        using(var pen=new Pen(Color.FromArgb(210,255,210,115),1f)){
            pen.DashStyle=DashStyle.Dash;
            var part=new List<PointF>();
            foreach(var p in centerTrack){
                if(part.Count>0&&Math.Abs(p.X-part.Last().X)>330){
                    if(part.Count>1)g.DrawLines(pen,part.ToArray());
                    part.Clear();
                }
                part.Add(p);
            }
            if(part.Count>1)g.DrawLines(pen,part.ToArray());
        }
    }
}
