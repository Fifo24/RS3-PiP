using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading;

[assembly: System.Reflection.AssemblyTitle("RS3 PiP")]
[assembly: System.Reflection.AssemblyProduct("RS3 PiP")]
[assembly: System.Reflection.AssemblyVersion("0.6.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.6.0.0")]

sealed partial class RS3PiP : Form {
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct Props {
        public uint flags;
        public Rect dest, source;
        public byte opacity;
        public int visible, clientOnly;
    }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref Props props);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumb);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    IntPtr game, thumb;
    int pid, width, height;
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    protected override bool ShowWithoutActivation { get { return true; } }

    RS3PiP() : this(null) {}
    RS3PiP(string testPath) {
        if (testPath!=null) placementFile=testPath;
        Text = "RS3 PiP";
        BackColor = Color.Black;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(160,100);
        SetupPlacement();
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        tray.Icon = Icon;
        tray.Text = "RS3 PiP - waiting for rs2client.exe";
        tray.ContextMenuStrip = new ContextMenuStrip();
        SetupMenu();
        LoadSettings();
        settingsReady=true;
        pin.CheckedChanged+=delegate { SettingsChanged(); };
        tray.ContextMenuStrip.Items.Add("Exit RS3 PiP", null, delegate { Close(); });
        tray.Visible = testPath==null;
        Resize += delegate { if (thumb != IntPtr.Zero) Fit(); };
        ContextMenuStrip = tray.ContextMenuStrip;
        MouseCaptureChanged += delegate { if (!Capture) pressed = false; };
        timer.Tick += delegate { RefreshPreview(); };
        timer.Interval = 150;
        timer.Start();
    }

    bool pressed, dragging;
    Point origin;
    Rectangle initial;
    int edges;
    const int LeftEdge = 1, RightEdge = 2, TopEdge = 4, BottomEdge = 8;

    int Hit(Point pt) {
        const int grip = 8;
        int x = pt.X < grip ? LeftEdge : pt.X >= Width-grip ? RightEdge : 0;
        int y = pt.Y < grip ? TopEdge : pt.Y >= Height-grip ? BottomEdge : 0;
        return x | y;
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        edges = Hit(e.Location);
        origin = Control.MousePosition;
        initial = Bounds;
        dragging = false;
        pressed = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if (!pressed) {
            switch (Hit(e.Location)) {
                case LeftEdge: case RightEdge: Cursor = Cursors.SizeWE; break;
                case TopEdge: case BottomEdge: Cursor = Cursors.SizeNS; break;
                case 5: case 10: Cursor = Cursors.SizeNWSE; break;
                case 6: case 9: Cursor = Cursors.SizeNESW; break;
                default: Cursor = Cursors.Hand; break;
            }
            return;
        }
        Point now = Control.MousePosition;
        int dx = now.X-origin.X, dy = now.Y-origin.Y;
        if (!dragging && Math.Abs(dx)<4 && Math.Abs(dy)<4) return;
        dragging = true;
        if (edges == 0) {
            Location = new Point(initial.X+dx, initial.Y+dy);
            return;
        }
        int l = initial.Left, r = initial.Right, t = initial.Top, b = initial.Bottom;
        if ((edges & LeftEdge)!=0) l = Math.Min(l+dx, r-MinimumSize.Width);
        if ((edges & RightEdge)!=0) r = Math.Max(r+dx, l+MinimumSize.Width);
        if ((edges & TopEdge)!=0) t = Math.Min(t+dy, b-MinimumSize.Height);
        if ((edges & BottomEdge)!=0) b = Math.Max(b+dy, t+MinimumSize.Height);
        Bounds = Rectangle.FromLTRB(l,t,r,b);
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        bool activate = pressed && !dragging && edges == 0 && e.Button == MouseButtons.Left;
        if (e.Button == MouseButtons.Left) { pressed = false; Capture = false; }
        base.OnMouseUp(e);
        if (activate && Valid() && SetForegroundWindow(game) && !pin.Checked) StopPreview();
    }

    bool Valid() {
        int owner;
        return game != IntPtr.Zero && IsWindowVisible(game)
            && GetWindowThreadProcessId(game, out owner) != 0 && owner == pid;
    }

    void FindGame() {
        game = IntPtr.Zero;
        foreach (Process p in Process.GetProcessesByName("rs2client")) {
            using (p) {
                try {
                    IntPtr h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    game = h;
                    pid = p.Id;
                    if (h == GetForegroundWindow()) break;
                } catch (InvalidOperationException) {}
                  catch (System.ComponentModel.Win32Exception) {}
            }
        }
    }

    void StopPreview() {
        foreach (Slot slot in slots) slot.Release();
        if (thumb != IntPtr.Zero) DwmUnregisterThumbnail(thumb);
        thumb = IntPtr.Zero;
        if (Visible) Hide();
    }

    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Rect r);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
    readonly ToolStripMenuItem pin = new ToolStripMenuItem("Keep PiP visible in game");
    readonly ToolStripMenuItem zoomMenu = new ToolStripMenuItem("Zoom");
    Rectangle selection, destination, view;
    Size reference;
    double zoom=1, focusX=.5, focusY=.5;
    int offsetX, offsetY;

    readonly TrackBar zoomSlider = new TrackBar();
    readonly Label zoomLabel = new Label();

    void SetupSlider() {
        // Equal lengths per doubling: 25, 50, 100, 200, 400, 800%.
        int unit=Math.Max(16, SystemFonts.MenuFont.Height);
        zoomLabel.TextAlign=ContentAlignment.MiddleCenter;
        zoomLabel.AutoSize=false;
        zoomLabel.Size=new Size(17*unit,2*unit);
        zoomLabel.BackColor=SystemColors.Menu;
        zoomLabel.ForeColor=SystemColors.MenuText;
        zoomSlider.AutoSize=false;
        zoomSlider.Size=new Size(17*unit,3*unit);
        zoomSlider.BackColor=SystemColors.Menu;
        zoomSlider.AccessibleName="Preview zoom";
        zoomSlider.SetRange(0,500);
        zoomSlider.TickFrequency=100;
        zoomSlider.SmallChange=1;
        zoomSlider.LargeChange=10;
        zoomSlider.Scroll+=delegate { SetZoom(Math.Pow(2,(zoomSlider.Value-200)/100.0)); };
        zoomMenu.DropDownItems.Add(new ToolStripControlHost(zoomLabel));
        zoomMenu.DropDownItems.Add(new ToolStripControlHost(zoomSlider));
        zoomMenu.DropDownItems.Add("Fit selection (100%)",null,delegate { SetZoom(1); });
    }

    void SetupMenu() {
        ToolStripItemCollection items=tray.ContextMenuStrip.Items;
        items.Add("Select / edit region...",null,delegate { BeginInvoke(new Action(delegate { Pick(null,false); })); });
        items.Add("Show full game",null,delegate { selection=Rectangle.Empty; SetZoom(1); });
        AddIndicators(items);
        pin.CheckOnClick=true;
        items.Add(pin);
        items.Add(zoomMenu);
        items.Add("Reset window position and size",null,delegate { ResetPlacement(); });
        SetupSlider();
        items.Add(new ToolStripSeparator());
        SetZoom(1);
    }
    Rectangle Area(int w,int h) {
        if (selection.IsEmpty) return new Rectangle(0,0,w,h);
        return ScaleCrop(selection,reference,w,h);
    }
    void Pick(Slot target,bool all) {
        timer.Stop();
        StopPreview();
        try {
            if (!Valid()) FindGame();
            if (!Valid()) { MessageBox.Show("Open RuneScape before selecting a region."); return; }
            if (IsIconic(game)) ShowWindow(game,9);
            SetForegroundWindow(game);
            Rect r;
            Point p=Point.Empty;
            if (GetForegroundWindow()!=game || !GetClientRect(game,out r) ||
                !ClientToScreen(game,ref p) || r.right<16 || r.bottom<16) {
                MessageBox.Show("Bring the game to the foreground and try again from the tray.");
                return;
            }
            Size size=new Size(r.right,r.bottom);
            Slot[] steps=all ? slots : new Slot[]{target};
            foreach (Slot slot in steps) {
                Rectangle old=slot==null ? ScaleCrop(selection,reference,size.Width,size.Height)
                    : ScaleCrop(slot.Crop,slot.Original,size.Width,size.Height);
                if (old.Width<16 || old.Height<16) old=Rectangle.Empty;
                using (RegionPicker picker=new RegionPicker(new Rectangle(p,size),old)) {
                    picker.Text=slot==null ? "Main view" : slot.Name;
                    if (picker.ShowDialog()!=DialogResult.OK) break;
                    if (slot==null) {
                        selection=picker.Selection;
                        reference=size;
                        SetZoom(1);
                    } else {
                        slot.Crop=picker.Selection;
                        slot.Original=size;
                        slot.Toggle.Enabled=slot.Toggle.Checked=true;
                    }
                }
            }
            UpdateSlots();
        } finally {
            if (!IsDisposed) { RefreshPreview(); timer.Start(); }
        }
    }
    void SetZoom(double value) {
        zoom=Math.Max(.25,Math.Min(8,value));
        if (zoom<=1.000001) focusX=focusY=.5;
        zoomSlider.Value=Math.Max(0,Math.Min(500,(int)Math.Round(200+100*Math.Log(zoom,2))));
        string percent=Math.Round(zoom*100)+"%";
        zoomLabel.Text="25%          Zoom  "+percent+"          800%";
        zoomSlider.AccessibleDescription=percent;
        zoomMenu.Text="Zoom ("+percent+")";
        SettingsChanged();
        if (thumb!=IntPtr.Zero) Fit();
    }
    protected override void OnMouseWheel(MouseEventArgs e) {
        if (!destination.Contains(e.Location)) return;
        if (destination.Contains(e.Location) && e.Delta>0) {
            Rectangle a=Area(width,height);
            double u=(double)(e.X-destination.Left)/destination.Width;
            double v=(double)(e.Y-destination.Top)/destination.Height;
            double next=Math.Max(1,Math.Min(8,zoom*Math.Pow(1.25,e.Delta/120.0)));
            focusX=(view.Left-a.Left+u*view.Width)/a.Width+(.5-u)/next;
            focusY=(view.Top-a.Top+v*view.Height)/a.Height+(.5-v)/next;
        }
        SetZoom(zoom*Math.Pow(1.25,e.Delta/120.0));
    }
    void Fit() {
        if (width<=0 || height<=0 || ClientSize.Width<=0 || ClientSize.Height<=0) return;
        Rectangle a=Area(width,height);
        int sw=Math.Max(1,(int)Math.Round(a.Width/Math.Max(1,zoom)));
        int sh=Math.Max(1,(int)Math.Round(a.Height/Math.Max(1,zoom)));
        int x=Math.Max(0,Math.Min(a.Width-sw,(int)Math.Round(a.Width*focusX-sw*.5)));
        int y=Math.Max(0,Math.Min(a.Height-sh,(int)Math.Round(a.Height*focusY-sh*.5)));
        view=new Rectangle(a.Left+x,a.Top+y,sw,sh);
        int top=RowHeight(0),bottom=RowHeight(2);
        Rectangle center=new Rectangle(0,top,ClientSize.Width,ClientSize.Height-top-bottom);
        destination=Contain(view,center,Math.Min(1,zoom));
        int hr=Render(thumb,view,destination);
        if (hr!=0) { Failed(hr); return; }
        DrawSlots(top,bottom);
    }
    int Render(IntPtr handle,Rectangle view,Rectangle destination) {
        Props p=new Props();
        // DWM source coordinates include the non-client frame.
        p.flags=1|2|8|16;
        p.visible=1;
        p.clientOnly=0;
        p.source.left=offsetX+view.Left; p.source.top=offsetY+view.Top;
        p.source.right=offsetX+view.Right; p.source.bottom=offsetY+view.Bottom;
        p.dest.left=destination.Left; p.dest.top=destination.Top;
        p.dest.right=destination.Right; p.dest.bottom=destination.Bottom;
        return DwmUpdateThumbnailProperties(handle,ref p);
    }

    void Failed(int hr) {
        StopPreview();
        tray.Text = "RS3 PiP - DWM error 0x" + hr.ToString("X8");
        timer.Interval = 2000;
    }

    void RefreshPreview() {
        if (!Valid()) {
            StopPreview();
            FindGame();
            if (!Valid()) {
                timer.Interval = 1200;
                tray.Text = "RS3 PiP - waiting for rs2client.exe";
                return;
            }
        }
        timer.Interval = 150;
        IntPtr active = GetForegroundWindow();
        int owner;
        GetWindowThreadProcessId(active, out owner);
        Rect r;
        if ((owner == pid && !pin.Checked) || IsIconic(game) || !GetClientRect(game, out r)
            || r.right <= 0 || r.bottom <= 0) {
            StopPreview();
            tray.Text = "RS3 PiP - standby";
            return;
        }
        Rect window;
        Point originScreen=Point.Empty;
        if (!GetWindowRect(game,out window) || !ClientToScreen(game,ref originScreen)) {
            StopPreview(); return;
        }
        int ox=originScreen.X-window.left, oy=originScreen.Y-window.top;
        bool changed = ox!=offsetX || oy!=offsetY || width != r.right || height != r.bottom;
        offsetX=ox; offsetY=oy;
        width = r.right;
        height = r.bottom;
        if (thumb == IntPtr.Zero) {
            IntPtr t;
            int hr = DwmRegisterThumbnail(Handle, game, out t);
            if (hr != 0) { Failed(hr); return; }
            thumb = t;
            changed = true;
        }
        if (changed) Fit();
        if (thumb != IntPtr.Zero && !Visible) {
            Show();
            tray.Text = "RS3 PiP - live";
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        settingsReady=false;
        timer.Stop();
        StopPreview();
        LocationChanged-=QueuePlacement;
        SizeChanged-=QueuePlacement;
        SavePlacement();
        saveDelay.Dispose();
        tray.Visible = false;
        tray.Dispose();
        timer.Dispose();
        base.OnFormClosed(e);
        Application.ExitThread();
    }

    [STAThread]
    static void Main() {
        bool first;
        using (Mutex instance = new Mutex(true, @"Local\RS3PiP_1", out first)) {
            if (!first) return;
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            using (RS3PiP app = new RS3PiP()) {
                IntPtr handle = app.Handle;
                Application.Run();
            }
        }
    }
}
