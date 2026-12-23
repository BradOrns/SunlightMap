using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;

partial class Sunlight {
    void CheckEclipses(){
        if(Catalog.Length!=687)throw new Exception("Eclipse catalog");
        foreach(var e in Catalog){
            var model=new Shadow(e,e.Peak);
            double lat,lon;
            if(model.Center(out lat,out lon)){
                string type;
                double f=model.Local(lat,lon,out type);
                if(f<.75||type=="Partial"||e.Kind=="Partial")
                    throw new Exception("Unexpected central shadow "+e+" "+f+" "+type);
            }
        }
        var total=Catalog.Single(e=>e.Peak.Year==2024&&e.Peak.Month==4);
        var ring=Catalog.Single(e=>e.Peak.Year==2027&&e.Peak.Month==2);
        var partial=Catalog.Single(e=>e.Peak.Year==2025&&e.Peak.Month==3);
        foreach(var e in new[]{total,ring,partial}){
            Visit(e,false);
            double lat,lon;
            bool center=shadow.Center(out lat,out lon);
            if(e==partial && (center||ShadowTip(61,-77)==""))throw new Exception("Partial eclipse");
            if(e!=partial){
                double x=e==total?25.29:-31.30,y=e==total?-104.13:-48.45;
                if(!center||Math.Abs(lat-x)>.04||Math.Abs(lon-y)>.04||!ShadowTip(x,y).StartsWith(e.Kind))
                    throw new Exception("NASA greatest eclipse "+e+" "+lat+" "+lon);
                if(ShadowTip(-x,y+180)!="")throw new Exception("Night eclipse");
            }
            showCenter=true;
            using(var img=new Bitmap(Width,Height)){
                DrawToBitmap(img,ClientRectangle);
                img.Save("preview-"+e.Kind+".png",ImageFormat.Png);
            }
        }
        showCenter=false;
        Visit(total,false);
        var savedTime=now;
        System.Threading.Thread.Sleep(50);
        RefreshTime();
        if(now!=savedTime)throw new Exception("Paused eclipse drift");
        int core=pixels[(int)(MapY(25.29)*H/MapHeight)*W+(int)((180-104.13)*5)];
        if(core!=(Opaque|0x01020a))throw new Exception("Missing total eclipse shadow");
        using(var menu=EclipseMenu()){
            if(menu.DropDownItems.Cast<ToolStripItem>().Any(item=>item.Text=="Show eclipse shadows"))
                throw new Exception("Unexpected shadow toggle");
            menu.DropDownItems["next"].PerformClick();
            if(now<=total.Peak)throw new Exception("Next eclipse");
        }
        using(var menu=EclipseMenu())menu.DropDownItems["previous"].PerformClick();
        if(now!=total.Peak)throw new Exception("Previous eclipse");
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<20;i++)MoveWarp(TimeSpan.FromSeconds(30));
        File.AppendAllText("timing.txt","Eclipse render "+watch.Elapsed.TotalMilliseconds/20+" ms/frame"+Environment.NewLine);
        Visit(total,true);
        var before=Bounds;
        if(warpRate!=5.0/60)throw new Exception("Replay default");
        HandleWheel(-120,Keys.Control);
        if(warpRate!=1.0/60||Bounds!=before)throw new Exception("Fine playback");
        HandleWheel(-120,Keys.Control|Keys.Shift);
        if(warpRate!=-10.0/3600)throw new Exception("Reverse ten seconds");
        HandleWheel(120,Keys.Shift);
        if(warpRate!=6)throw new Exception("Fast playback");
        warpOffset=total.Origin.AddHours(3)-warpAnchor;
        RefreshTime(true);
        if(playClock.IsRunning||now!=total.Origin.AddHours(3))throw new Exception("Replay end");
        SetWarp(false);
        SendMessage(Handle,0x201,1,6553700);
        SendMessage(Handle,0x202,0,6553700);
        SendMessage(Handle,0x203,1,6553700);
        SendMessage(Handle,0x202,0,6553700);
        if(!fullScreen||Bounds!=Screen.FromRectangle(before).Bounds)throw new Exception("Full screen");
        SendMessage(Handle,0x201,1,6553700);
        SendMessage(Handle,0x202,0,6553700);
        SendMessage(Handle,0x203,1,6553700);
        SendMessage(Handle,0x202,0,6553700);
        if(fullScreen||Bounds!=before)throw new Exception("Restore");
        CheckCorners();
    }
}
