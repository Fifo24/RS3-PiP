using System;
using System.Drawing;
using System.Windows.Forms;

sealed class RegionPicker : Form {
    public Rectangle Selection;
    Rectangle before;
    Point start;
    int mode;
    const int MoveBox=16, DrawBox=32;

    public RegionPicker(Rectangle area, Rectangle previous) {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.Black;
        Opacity = 0.48;
        Bounds = area;
        Selection = previous;
        Cursor = Cursors.Cross;
        Shown += delegate { Bounds = area; Activate(); };
        MouseCaptureChanged += delegate { if (!Capture) mode=0; };
    }

    protected override void OnPaint(PaintEventArgs e) {
        Graphics g=e.Graphics;
        Rectangle r=Selection;
        if (!r.IsEmpty) {
            using (Brush b=new SolidBrush(Color.FromArgb(36,55,61))) g.FillRectangle(b,r);
            using (Pen p=new Pen(Color.Cyan,3)) g.DrawRectangle(p,r);
            foreach (int x in new int[]{r.Left,r.Left+r.Width/2,r.Right})
                foreach (int y in new int[]{r.Top,r.Top+r.Height/2,r.Bottom})
                    if (x==r.Left || x==r.Right || y==r.Top || y==r.Bottom)
                        g.FillRectangle(Brushes.White,x-4,y-4,9,9);
        }
        int top = r.Top<60 && !r.IsEmpty ? Height-44 : 12;
        string text=Text+"   /   Drag to select   /   Move or resize   /   Enter to apply   /   Esc to cancel";
        if (!r.IsEmpty) text+="     "+r.Width+" x "+r.Height;
        TextRenderer.DrawText(g,text,SystemFonts.MessageBoxFont,
            new Rectangle(0,top,Width,32),Color.White,Color.Black,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    int Hit(Point p) {
        Rectangle r=Selection;
        if (r.IsEmpty || !Rectangle.Inflate(r,7,7).Contains(p)) return DrawBox;
        int x=Math.Abs(p.X-r.Left)<=6 ? 1 : Math.Abs(p.X-r.Right)<=6 ? 2 : 0;
        int y=Math.Abs(p.Y-r.Top)<=6 ? 4 : Math.Abs(p.Y-r.Bottom)<=6 ? 8 : 0;
        return x+y==0 ? MoveBox : x+y;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if (e.Button==MouseButtons.Right) { DialogResult=DialogResult.Cancel; return; }
        if (e.Button!=MouseButtons.Left) return;
        start=e.Location;
        before=Selection;
        mode=Hit(start);
        Capture=true;
    }
    static int Limit(int x,int a,int b) { return Math.Min(b,Math.Max(a,x)); }
    protected override void OnMouseMove(MouseEventArgs e) {
        if (mode==0) {
            switch(Hit(e.Location)) {
                case 1: case 2: Cursor=Cursors.SizeWE; break;
                case 4: case 8: Cursor=Cursors.SizeNS; break;
                case 5: case 10: Cursor=Cursors.SizeNWSE; break;
                case 6: case 9: Cursor=Cursors.SizeNESW; break;
                case MoveBox: Cursor=Cursors.SizeAll; break;
                default: Cursor=Cursors.Cross; break;
            }
            return;
        }
        int dx=e.X-start.X,dy=e.Y-start.Y;
        int l=before.Left,t=before.Top,r=before.Right,b=before.Bottom;
        if (mode==DrawBox) {
            int x=Limit(e.X,0,Width),y=Limit(e.Y,0,Height);
            Selection=Rectangle.FromLTRB(Math.Min(start.X,x),Math.Min(start.Y,y),
                                         Math.Max(start.X,x),Math.Max(start.Y,y));
        } else if (mode==MoveBox) {
            Selection=new Rectangle(Limit(l+dx,0,Width-before.Width),
                Limit(t+dy,0,Height-before.Height),before.Width,before.Height);
        } else {
            if ((mode&1)!=0) l=Limit(l+dx,0,r-16);
            if ((mode&2)!=0) r=Limit(r+dx,l+16,Width);
            if ((mode&4)!=0) t=Limit(t+dy,0,b-16);
            if ((mode&8)!=0) b=Limit(b+dy,t+16,Height);
            Selection=Rectangle.FromLTRB(l,t,r,b);
        }
        Invalidate();
    }
    bool Enough() { return Selection.Width>=16 && Selection.Height>=16; }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (mode!=0 && !Enough()) Selection=before;
        mode=0; Capture=false; Invalidate();
    }
    protected override void OnKeyDown(KeyEventArgs e) {
        if (e.KeyCode==Keys.Escape) DialogResult=DialogResult.Cancel;
        if (e.KeyCode==Keys.Enter && Enough()) DialogResult=DialogResult.OK;
        if (e.KeyCode==Keys.Delete && mode==0) { Selection=Rectangle.Empty; Invalidate(); }
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e) {
        if (e.Button==MouseButtons.Left && Enough() && Selection.Contains(e.Location))
            DialogResult=DialogResult.OK;
    }
}
