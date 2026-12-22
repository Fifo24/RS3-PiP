using System;
using System.Drawing;
using System.Windows.Forms;

sealed partial class RS3PiP {
    sealed class Slot {
        public readonly string Name;
        public Rectangle Crop;
        public Size Original;
        public IntPtr Thumbnail;
        public readonly ToolStripMenuItem Toggle=new ToolStripMenuItem("Visible");
        public readonly ToolStripMenuItem Menu;
        public Slot(string name) {
            Name=name;
            Menu=new ToolStripMenuItem(name);
            Toggle.Enabled=false;
            Toggle.CheckOnClick=true;
        }
        public bool Active { get { return Toggle.Checked && !Crop.IsEmpty; } }
        public void Release() {
            if (Thumbnail!=IntPtr.Zero) DwmUnregisterThumbnail(Thumbnail);
            Thumbnail=IntPtr.Zero;
        }
    }

    readonly Slot[] slots={
        new Slot("Top left"), new Slot("Top right"),
        new Slot("Bottom left"), new Slot("Bottom right")
    };

    void AddIndicators(ToolStripItemCollection items) {
        ToolStripMenuItem menu=new ToolStripMenuItem("Indicators");
        items.Add(menu);
        foreach (Slot item in slots) {
            Slot slot=item;
            menu.DropDownItems.Add(slot.Menu);
            slot.Menu.DropDownItems.Add("Select / edit region...",null,delegate {
                BeginInvoke(new Action(delegate { Pick(slot,false); }));
            });
            slot.Menu.DropDownItems.Add(slot.Toggle);
            slot.Toggle.Click+=delegate { UpdateSlots(); };
            slot.Menu.DropDownItems.Add("Clear",null,delegate {
                slot.Crop=Rectangle.Empty;
                slot.Toggle.Enabled=slot.Toggle.Checked=false;
                UpdateSlots();
            });
        }
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add("Select four in order...",null,delegate {
            BeginInvoke(new Action(delegate { Pick(null,true); }));
        });
        menu.DropDownItems.Add("Hide all",null,delegate {
            foreach (Slot slot in slots) slot.Toggle.Checked=false;
            UpdateSlots();
        });
        menu.DropDownItems.Add("Show configured",null,delegate {
            foreach (Slot slot in slots) slot.Toggle.Checked=!slot.Crop.IsEmpty;
            UpdateSlots();
        });
    }

    void UpdateSlots() {
        SettingsChanged();
        foreach (Slot slot in slots) {
            slot.Menu.Checked=slot.Active;
            if (!slot.Active) slot.Release();
        }
        if (thumb!=IntPtr.Zero) Fit();
    }

    static Rectangle ScaleCrop(Rectangle crop,Size original,int w,int h) {
        if (crop.IsEmpty) return Rectangle.Empty;
        double sx=(double)w/original.Width,sy=(double)h/original.Height;
        return Rectangle.FromLTRB((int)(crop.Left*sx),(int)(crop.Top*sy),
            Math.Min(w,(int)Math.Ceiling(crop.Right*sx)),Math.Min(h,(int)Math.Ceiling(crop.Bottom*sy)));
    }

    static Rectangle Contain(Rectangle source,Rectangle cell,double factor) {
        double scale=Math.Min((double)cell.Width/source.Width,(double)cell.Height/source.Height)*factor;
        int w=Math.Max(1,(int)Math.Round(source.Width*scale));
        int h=Math.Max(1,(int)Math.Round(source.Height*scale));
        return new Rectangle(cell.Left+(cell.Width-w)/2,cell.Top+(cell.Height-h)/2,w,h);
    }

    int RowHeight(int start) {
        int result=0;
        for (int i=start;i<start+2;i++) {
            if (!slots[i].Active) continue;
            Rectangle src=ScaleCrop(slots[i].Crop,slots[i].Original,width,height);
            int ideal=(int)Math.Ceiling(ClientSize.Width*.5*src.Height/src.Width);
            result=Math.Max(result,ideal);
        }
        return Math.Min(ClientSize.Height/5,result);
    }

    void DrawSlots(int top,int bottom) {
        int w=ClientSize.Width,h=ClientSize.Height;
        for (int i=0;i<4;i++) {
            Slot slot=slots[i];
            if (!slot.Active) continue;
            if (slot.Thumbnail==IntPtr.Zero) {
                IntPtr handle;
                int hr=DwmRegisterThumbnail(Handle,game,out handle);
                if (hr!=0) { SlotError(slot,hr); continue; }
                slot.Thumbnail=handle;
            }
            int l=(i%2==0)?0:w/2, r=(i%2==0)?w/2:w;
            Rectangle cell=new Rectangle(l,i<2?0:h-bottom,r-l,i<2?top:bottom);
            Rectangle src=ScaleCrop(slot.Crop,slot.Original,width,height);
            int error=Render(slot.Thumbnail,src,Contain(src,cell,1));
            if (error!=0) SlotError(slot,error);
        }
    }

    void SlotError(Slot slot,int error) {
        slot.Release();
        slot.Menu.Checked=slot.Toggle.Checked=false;
        tray.ShowBalloonTip(4000,"RS3 PiP",slot.Name+" disabled. DWM error 0x"+error.ToString("X8"),ToolTipIcon.Warning);
        BeginInvoke(new Action(delegate { if (thumb!=IntPtr.Zero) Fit(); }));
    }
}
