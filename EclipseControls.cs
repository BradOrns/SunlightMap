using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Sunlight {
    Rectangle normalBounds;
    int normalDpi,offsetX,offsetY;
    bool fullScreen;
    Point? dragStart;
    Point dragOrigin;
    void ToggleScreen(){
        if(edit>=0)Commit(edit);
        dragStart=null;
        if(!fullScreen){
            normalBounds=Bounds;normalDpi=windowDpi;
            fullScreen=true;
            var screen=Screen.FromRectangle(Bounds).Bounds;
            LayoutWidget(screen.Width,screen.Location,screen);
        }else{
            fullScreen=false;
            var area=Screen.FromRectangle(normalBounds).WorkingArea;
            LayoutWidget(ScaleWidth(normalBounds.Width,normalDpi,windowDpi),normalBounds.Location,area);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e){
        dragStart=null;
        base.OnMouseUp(e);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(!Capture)dragStart=null;
        base.OnMouseCaptureChanged(e);
    }

    void Visit(Eclipse e,bool play){
        SetWarp(true);
        if(!showShadow){showShadow=true;Save();}
        warpAnchor=DateTime.UtcNow;
        SetOffset((play?e.Origin.AddHours(-3):e.Peak)-warpAnchor);
        replay=play?e:null;
        resumeRate=5.0/60;
        RefreshTime(true);
        if(play)Play(true);
    }
    Eclipse[] Available(){
        DateTime t=DateTime.UtcNow;
        return Catalog.Where(e=>(e.Origin-t).Duration()<=WarpLimit-TimeSpan.FromHours(3)).ToArray();
    }
    void ChooseEclipse(Eclipse[] events){
        bool resume=playClock.IsRunning;
        if(resume)Play(false);
        using(var dialog=new Form{Text="Solar eclipses · Greatest eclipse (UTC)",StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(ScaleWidth(382,96,windowDpi),ScaleWidth(398,96,windowDpi)),MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,
            FormBorderStyle=FormBorderStyle.FixedDialog,Font=System.Drawing.SystemFonts.MessageBoxFont}){
            var rows=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,DataSource=events};
            var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=ScaleWidth(46,96,windowDpi),FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(4)};
            var go=new Button{Text="Go to peak",DialogResult=DialogResult.OK,AutoSize=true};
            var play=new Button{Text="Replay",DialogResult=DialogResult.Yes,AutoSize=true};
            var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,AutoSize=true};
            bar.Controls.AddRange(new Control[]{cancel,play,go});
            dialog.Controls.Add(rows);dialog.Controls.Add(bar);
            dialog.AcceptButton=go;dialog.CancelButton=cancel;
            dialog.Shown+=delegate{
                int index=Array.FindIndex(events,v=>v.Peak>=now.AddHours(-3));
                rows.SelectedIndex=index<0?events.Length-1:index;
                rows.TopIndex=Math.Max(0,rows.SelectedIndex-6);
                rows.Focus();
            };
            rows.DoubleClick+=delegate{dialog.DialogResult=DialogResult.OK;};
            var result=dialog.ShowDialog(this);
            if(result==DialogResult.OK||result==DialogResult.Yes)
                Visit((Eclipse)rows.SelectedItem,result==DialogResult.Yes);
            else if(resume)Play(true);
        }
    }
    ToolStripMenuItem EclipseMenu(){
        var menu=new ToolStripMenuItem("Solar eclipses");
        var items=menu.DropDownItems;
        items.Add(new ToolStripMenuItem("Show eclipse shadows",null,delegate{
            showShadow=!showShadow;RefreshTime(true);Save();
        }){Checked=showShadow});
        items.Add(new ToolStripMenuItem("Show central path",null,delegate{
            showCenter=!showCenter;Invalidate();Save();
        }){Checked=showCenter});
        items.Add(new ToolStripMenuItem("Hide Sun and Moon during eclipses",null,delegate{
            hideSymbols=!hideSymbols;Invalidate();Save();
        }){Checked=hideSymbols});
        items.Add(new ToolStripSeparator());
        var events=Available();
        var previous=events.LastOrDefault(v=>v.Origin.AddHours(3)<now);
        var next=events.FirstOrDefault(v=>v.Origin.AddHours(-3)>now);
        var current=shadow==null?null:shadow.Event;
        items.Add(new ToolStripMenuItem("Previous eclipse",null,delegate{Visit(previous,false);}){Name="previous",Enabled=previous!=null});
        items.Add(new ToolStripMenuItem("Next eclipse",null,delegate{Visit(next,false);}){Name="next",Enabled=next!=null});
        items.Add(new ToolStripMenuItem("Select eclipse…",null,delegate{ChooseEclipse(events);}){Enabled=events.Length!=0});
        var target=current??next;
        items.Add(new ToolStripMenuItem(current==null?"Replay next eclipse":"Replay eclipse",null,
            delegate{Visit(target,true);}){Enabled=target!=null});
        return menu;
    }
}
