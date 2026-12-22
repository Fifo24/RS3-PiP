using System;
using System.IO;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

sealed partial class RS3PiP {
    public static void CheckSettings(string path) {
        File.WriteAllText(path,"20,20,360,180");
        using (RS3PiP a=new RS3PiP(path)) {
            if (a.Width!=360 || a.Height!=180) throw new Exception("Legacy placement");
            a.reference=new Size(3440,1440);
            a.selection=new Rectangle(50,60,800,400);
            a.pin.Checked=true;
            a.focusX=.25; a.focusY=.75;
            a.SetZoom(2.375);
            for (int i=0;i<4;i++) {
                a.slots[i].Original=a.reference;
                a.slots[i].Crop=new Rectangle(i*200,40,150,30);
                a.slots[i].Toggle.Checked=i!=2;
            }
            a.UpdateSlots();
            a.SavePlacement();
            a.timer.Stop(); a.timer.Dispose(); a.saveDelay.Dispose(); a.tray.Dispose();
        }
        using (RS3PiP b=new RS3PiP(path)) {
            if (!b.pin.Checked || b.zoom!=2.375 || b.focusX!=.25 || b.focusY!=.75 ||
                b.selection!=new Rectangle(50,60,800,400) || b.reference!=new Size(3440,1440))
                throw new Exception("Main view");
            for (int i=0;i<4;i++)
                if (b.slots[i].Active!=(i!=2) || b.slots[i].Crop!=new Rectangle(i*200,40,150,30)
                    || b.slots[i].Original!=b.reference || !b.slots[i].Toggle.Enabled)
                    throw new Exception("Indicator "+i);
            b.timer.Stop(); b.timer.Dispose(); b.saveDelay.Dispose(); b.tray.Dispose();
        }
    }
}
static class SettingsTest {
    [STAThread] public static void Main() {
        Thread.CurrentThread.CurrentCulture=new CultureInfo("hu-HU");
        Application.EnableVisualStyles();
        string path=Path.GetTempFileName();
        try { RS3PiP.CheckSettings(path); }
        finally { File.Delete(path); }
    }
}
