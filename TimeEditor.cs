using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

partial class Sunlight {
    const int BannerTop=MapHeight-30,CancelX=450;
    readonly TextBox timeEntry=new TextBox{
        BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,
        BackColor=C(0x372b59),ForeColor=Color.White,Visible=false,TabStop=false,
        AccessibleName="UTC date and time",MaxLength=48
    };
    RectangleF bannerBounds;
    bool editingTime,resumeAfterEdit,invalidTime;

    void InitTimeEditor(){
        Controls.Add(timeEntry);
        tips.SetToolTip(timeEntry,"UTC · YYYY-MM-DD HH:mm:ss · Enter applies, Esc cancels");
        timeEntry.TextChanged+=delegate{
            if(invalidTime){invalidTime=false;Invalidate();}
        };
        timeEntry.KeyDown+=(o,e)=>{
            if(e.KeyCode!=Keys.Enter&&e.KeyCode!=Keys.Escape)return;
            e.SuppressKeyPress=true;
            EndTimeEdit(e.KeyCode==Keys.Enter);
        };
        timeEntry.Leave+=delegate{
            if(editingTime)EndTimeEdit(false);
        };
    }
    void LayoutTimeEditor(){
        SetWidgetFont(timeEntry,12*scale);
        timeEntry.SetBounds(offsetX+S(205),offsetY+S(BannerTop+11)-timeEntry.PreferredHeight/2,
            S(154),timeEntry.PreferredHeight);
    }
    bool OverBanner(Point p){
        return warp&&bannerBounds.Contains((p.X-offsetX)/scale,(p.Y-offsetY)/scale);
    }
    const int PlayWidth=44,PauseWidth=50,PlaybackWidth=PlayWidth+PauseWidth;
    bool? PlaybackAt(Point p){
        if(editingTime||!OverBanner(p))return null;
        float x=(p.X-offsetX)/scale;
        if(x<bannerBounds.Right-PlaybackWidth)return null;
        return x<bannerBounds.Right-PauseWidth;
    }
    void DrawTimeBanner(Graphics g,Font font,StringFormat align,Brush dark,Brush ink,Pen edge){
        string text=WarpBanner();
        // Keep both click targets stationary when the time, rate or playback state changes.
        float width=editingTime?360:shadow==null?396:516;
        bannerBounds=new RectangleF((660-width)/2,BannerTop,width,22);
        var state=g.Save();
        g.TranslateTransform(bannerBounds.X,BannerTop);
        using(var shape=Rounded(width,22,11)){
            g.FillPath(dark,shape);
            if(!editingTime){
                float left=width-PlaybackWidth;
                bool playing=warpRate!=0;
                var play=new RectangleF(left,0,PlayWidth,22);
                var pause=new RectangleF(play.Right,0,PauseWidth,22);
                var clip=g.Save();
                g.SetClip(playing?play:pause,System.Drawing.Drawing2D.CombineMode.Intersect);
                g.FillPath(ink,shape);
                g.Restore(clip);
                g.DrawLine(edge,left,0,left,22);
                g.DrawString("Play",font,playing?dark:ink,play,align);
                g.DrawString("Pause",font,playing?ink:dark,pause,align);
            }
            g.DrawPath(edge,shape);
        }
        if(editingTime){
            g.DrawString("UTC",font,ink,new RectangleF(4,0,51,22),align);
            g.DrawString("Apply",font,ink,new RectangleF(209,0,91,22),align);
            g.DrawLine(edge,300,4,300,18);
            g.DrawString("Cancel",font,ink,new RectangleF(300,0,60,22),align);
            if(invalidTime){
                var error=new RectangleF(20,-24,320,22);
                g.FillRectangle(dark,error);
                g.DrawString("Invalid UTC date or time. Use YYYY-MM-DD HH:mm:ss",font,Brushes.LightSalmon,error,align);
            }
        }else g.DrawString(text,font,ink,new RectangleF(0,0,width-PlaybackWidth,22),align);
        g.Restore(state);
    }
    void BeginTimeEdit(){
        resumeAfterEdit=playClock.IsRunning;
        if(resumeAfterEdit)Play(false);
        tips.SetToolTip(this,"");
        editingTime=true;
        invalidTime=false;
        timeEntry.Text=now.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);
        timeEntry.Visible=true;
        timeEntry.BringToFront();
        timeEntry.Focus();
        timeEntry.SelectAll();
        Invalidate();
    }
    static readonly string[] InputFormats={
        "yyyy-M-d H:m:s","yyyy-M-d H:m","yyyy-M-d",
        "d MMM yyyy H:m:s","d MMM yyyy H:m","d MMM yyyy",
        "M/d/yyyy H:m:s","M/d/yyyy H:m","M/d/yyyy",
        "M/d/yyyy h:m tt","M/d/yyyy h:m:s tt","yyyy-M-d'T'H:m:s"
    };
    void EndTimeEdit(bool apply){
        if(!editingTime)return;
        if(apply){
            string input=timeEntry.Text.Trim();
            if(input.EndsWith("UTC",StringComparison.OrdinalIgnoreCase))input=input.Substring(0,input.Length-3).TrimEnd();
            else if(input.EndsWith("Z",StringComparison.OrdinalIgnoreCase))input=input.Substring(0,input.Length-1);
            DateTime target;
            if(!DateTime.TryParseExact(input,InputFormats,CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces|DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out target)){
                invalidTime=true;
                timeEntry.Focus();
                timeEntry.SelectAll();
                Invalidate();
                return;
            }
            replay=null;
            warpAnchor=DateTime.UtcNow;
            SetOffset(target-warpAnchor);
        }
        editingTime=false;
        timeEntry.Hide();
        if(!apply&&resumeAfterEdit)Play(true);
        RefreshTime(true);
    }
    void CheckTimeEditor(){
        SetWarp(true);
        using(var bmp=new Bitmap(Width,Height))
        using(var g=Graphics.FromImage(bmp))OnPaint(new PaintEventArgs(g,ClientRectangle));
        if(nowButton.Left+warpButton.Right!=660||nowButton.Right!=warpButton.Left||Math.Abs(bannerBounds.Left+bannerBounds.Right-660)>.01||
           bannerBounds.Top!=BannerTop||!WarpBanner().Contains("UTC"))throw new Exception("Time controls");
        var pauseX=S((int)bannerBounds.Right-PauseWidth/2);
        var playX=S((int)bannerBounds.Right-PauseWidth-PlayWidth/2);
        var y=S(BannerTop+11);
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,playX,y,0));
        if(editingTime||!playClock.IsRunning)throw new Exception("Banner Play");
        HandleWheel(-120,Keys.Control);
        var rate=warpRate;
        using(var frame=new Bitmap(Width,Height)){
            DrawToBitmap(frame,ClientRectangle);
            frame.Save("preview-playing.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,pauseX,y,0));
        if(editingTime||playClock.IsRunning||warpRate!=0)throw new Exception("Banner Pause");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,playX,y,0));
        if(warpRate!=rate||rate>=0)throw new Exception("Banner resume speed");
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,S(330),S(BannerTop+11),0));
        if(!editingTime)throw new Exception("Banner click");
        timeEntry.Text="2027-02-29 15:48:02";
        EndTimeEdit(true);
        if(!invalidTime||!editingTime)throw new Exception("Invalid date accepted");
        timeEntry.Text="2027-02-06 15:48:02";
        Refresh();
        int applyPoint=(S(BannerTop+11)<<16)+S(397);
        SendMessage(Handle,0x201,1,applyPoint);
        SendMessage(Handle,0x202,0,applyPoint);
        if(editingTime||now!=new DateTime(2027,2,6,15,48,2,DateTimeKind.Utc)||shadow==null||
            shadow.Event.Kind!="Annular")throw new Exception("Jump to annular eclipse");
        BeginTimeEdit();
        using(var preview=new Bitmap(Width,Height)){
            DrawToBitmap(preview,ClientRectangle);
            preview.Save("preview-editor.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        var msg=new Message();
        ProcessCmdKey(ref msg,Keys.Escape);
        if(!warp||editingTime||shadow==null)throw new Exception("Escape during UTC edit");
        foreach(var target in new[]{FirstUtc,new DateTime(2400,2,29,12,30,0,DateTimeKind.Utc),LastUtc}){
            BeginTimeEdit();
            timeEntry.Text=target.ToString("dd MMM yyyy HH:mm:ss 'UTC'",CultureInfo.InvariantCulture);
            EndTimeEdit(true);
            if(now!=target||editingTime)throw new Exception("UTC input "+target);
            PinTip(chosen[0],now);
        }
        MoveWarp(TimeSpan.FromDays(1));
        if(now!=LastUtc)throw new Exception("Calendar limit");
        GoLive();
        Play(true);
        BeginTimeEdit();
        if(playClock.IsRunning)throw new Exception("Editor paused playback");
        EndTimeEdit(false);
        if(!playClock.IsRunning)throw new Exception("Resume canceled edit");
        SetWarp(false);
    }
}
