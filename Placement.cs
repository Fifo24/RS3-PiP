using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

sealed partial class RS3PiP {
    readonly Timer saveDelay = new Timer { Interval = 450 };
    bool pendingPlacement, warnedPlacement;
    readonly string placementFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RS3PiP", "window.txt");

    bool settingsReady;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;

    static string EncodeCrop(Rectangle crop,Size size,bool enabled) {
        if (crop.IsEmpty) return "-";
        return string.Format(Inv,"{0},{1},{2},{3},{4},{5},{6}",
            crop.X,crop.Y,crop.Width,crop.Height,size.Width,size.Height,enabled?1:0);
    }
    static bool DecodeCrop(string text,out Rectangle crop,out Size size) {
        crop=Rectangle.Empty;
        size=Size.Empty;
        string[] fields=text.Split(',');
        if (fields.Length!=7) return false;
        int[] a=new int[7];
        for (int i=0;i<7;i++)
            if (!int.TryParse(fields[i],NumberStyles.None,Inv,out a[i]) || a[i]>1000000) return false;
        if (a[2]<16 || a[3]<16 || a[0]+a[2]>a[4] || a[1]+a[3]>a[5] || a[6]>1) return false;
        crop=new Rectangle(a[0],a[1],a[2],a[3]);
        size=new Size(a[4],a[5]);
        return a[6]==1;
    }
    string EncodeSettings(string bounds) {
        string[] data=new string[7];
        data[0]=bounds;
        data[1]=string.Format(Inv,"v2,{0},{1:R},{2:R},{3:R}",pin.Checked?1:0,zoom,focusX,focusY);
        data[2]=EncodeCrop(selection,reference,true);
        for (int i=0;i<4;i++)
            data[i+3]=EncodeCrop(slots[i].Crop,slots[i].Original,slots[i].Active);
        return string.Join(Environment.NewLine,data);
    }
    static double Number(string s,double fallback,double low,double high) {
        double n;
        return double.TryParse(s,NumberStyles.Float,Inv,out n) && n>=low && n<=high ? n : fallback;
    }
    void LoadSettings() {
        try {
            if (!File.Exists(placementFile) || new FileInfo(placementFile).Length>4096) return;
            string[] lines=File.ReadAllLines(placementFile);
            if (lines.Length!=7) return;
            string[] meta=lines[1].Split(',');
            if (meta.Length!=5 || meta[0]!="v2") return;
            pin.Checked=meta[1]=="1";
            DecodeCrop(lines[2],out selection,out reference);
            for (int i=0;i<4;i++) {
                Slot slot=slots[i];
                bool shown=DecodeCrop(lines[i+3],out slot.Crop,out slot.Original);
                slot.Toggle.Enabled=!slot.Crop.IsEmpty;
                slot.Menu.Checked=slot.Toggle.Checked=shown;
            }
            focusX=Number(meta[3],.5,-1,2);
            focusY=Number(meta[4],.5,-1,2);
            SetZoom(Number(meta[2],1,.25,8));
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
    }
    void SettingsChanged() {
        if (settingsReady) QueuePlacement(this,EventArgs.Empty);
    }

    static Rectangle DefaultPlacement() {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        return new Rectangle(area.Right-498, area.Bottom-220, 480, 202);
    }

    Rectangle OnScreen(Rectangle box) {
        Screen screen = Screen.FromRectangle(box);
        if (!screen.WorkingArea.IntersectsWith(box)) screen = Screen.PrimaryScreen;
        Rectangle work = screen.WorkingArea;
        int w = Math.Max(MinimumSize.Width, Math.Min(work.Width,box.Width));
        int h = Math.Max(MinimumSize.Height, Math.Min(work.Height,box.Height));
        int x = Math.Max(work.Left, Math.Min(box.X,work.Right-w));
        int y = Math.Max(work.Top, Math.Min(box.Y,work.Bottom-h));
        return new Rectangle(x,y,w,h);
    }

    Rectangle ReadPlacement() {
        try {
            if (File.Exists(placementFile) && new FileInfo(placementFile).Length<=4096) {
                string[] fields=File.ReadAllText(placementFile).Split('\n')[0].Trim().Split(',');
                int[] v=new int[4];
                if (fields.Length!=4) return DefaultPlacement();
                for (int i=0;i<4;i++) {
                    if (!int.TryParse(fields[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out v[i])
                        || v[i]<-1000000 || v[i]>1000000) return DefaultPlacement();
                }
                if (v[2]>=MinimumSize.Width && v[3]>=MinimumSize.Height)
                    return new Rectangle(v[0],v[1],v[2],v[3]);
            }
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        return DefaultPlacement();
    }

    void SetupPlacement() {
        Bounds=OnScreen(ReadPlacement());
        saveDelay.Tick+=delegate { SavePlacement(); };
        LocationChanged+=QueuePlacement;
        SizeChanged+=QueuePlacement;
    }

    void QueuePlacement(object sender,EventArgs e) {
        if (IsDisposed || Disposing || WindowState!=FormWindowState.Normal) return;
        pendingPlacement=true;
        saveDelay.Stop();
        saveDelay.Start();
    }

    void SavePlacement() {
        saveDelay.Stop();
        if (!pendingPlacement || WindowState!=FormWindowState.Normal) return;
        Rectangle b=OnScreen(Bounds);
        string line=string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3}",b.X,b.Y,b.Width,b.Height);
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(placementFile));
            string temp=placementFile+".tmp";
            File.WriteAllText(temp,EncodeSettings(line));
            if (File.Exists(placementFile)) File.Replace(temp,placementFile,null);
            else File.Move(temp,placementFile);
            pendingPlacement=false;
            return;
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        if (!warnedPlacement) {
            warnedPlacement=true;
            tray.ShowBalloonTip(4000,"RS3 PiP","Could not save settings.",ToolTipIcon.Warning);
        }
    }

    void ResetPlacement() {
        Bounds=OnScreen(DefaultPlacement());
        pendingPlacement=true;
        SavePlacement();
    }
}
