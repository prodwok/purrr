using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Windows shows this as the sender of the welcome message.
[assembly: System.Reflection.AssemblyTitle("Purrr")]

public static class Cat
{
    static readonly Color Wall = Color.FromArgb(232, 221, 205), Fur = Color.FromArgb(43, 41, 46),
        Iris = Color.FromArgb(244, 190, 84), Nose = Color.FromArgb(214, 138, 128);
    static readonly PointF[] Eyes = { new PointF(-34, -64), new PointF(34, -64) };
    const float EyeR = 25, PupilR = 14, Travel = 9;

    // The cat is drawn in its own units, about 320 tall, on a screen whose short side is 800 units.
    static float Scale(Rectangle screen) { return Math.Min(screen.Width, screen.Height) / 800f; }

    static PointF Centre(Rectangle screen) { return new PointF(screen.X + screen.Width / 2f, screen.Y + screen.Height / 2f); }

    // Pupil offset in cat units: points at the mouse, eases to centre when the mouse is close.
    public static PointF Look(PointF eye, PointF mouse)
    {
        float dx = mouse.X - eye.X, dy = mouse.Y - eye.Y;
        float k = Travel / Math.Max(100f, (float)Math.Sqrt(dx * dx + dy * dy));
        return new PointF(dx * k, dy * k);
    }

    public static Rectangle EyeArea(Rectangle screen)
    {
        float s = Scale(screen);
        PointF c = Centre(screen);
        return Rectangle.Ceiling(new RectangleF(c.X - 62 * s, c.Y - 92 * s, 124 * s, 56 * s));
    }

    public static void Draw(Graphics g, Rectangle screen, Point mouse)
    {
        float s = Scale(screen);
        PointF c = Centre(screen);
        GraphicsState saved = g.Save();
        using (var wall = new SolidBrush(Wall)) g.FillRectangle(wall, screen);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(c.X, c.Y);
        g.ScaleTransform(s, s);

        using (var fur = new SolidBrush(Fur))
        using (var iris = new SolidBrush(Iris))
        using (var nose = new SolidBrush(Nose))
        using (var tail = new Pen(Fur, 24) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (var edge = new Pen(Fur, 12) { LineJoin = LineJoin.Round })
        using (var whisker = new Pen(Fur, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (var body = new GraphicsPath())
        {
            g.DrawBezier(tail, 50, 146, 150, 156, 165, 100, 128, 62);

            body.AddBezier(-48, -10, -62, 50, -92, 80, -84, 136);
            body.AddBezier(-84, 136, -82, 158, -66, 158, -50, 158);
            body.AddLine(-50, 158, 50, 158);
            body.AddBezier(50, 158, 66, 158, 82, 158, 84, 136);
            body.AddBezier(84, 136, 92, 80, 62, 50, 48, -10);
            g.FillPath(fur, body);

            foreach (int side in new[] { -1, 1 })
            {
                var ear = new[] { new PointF(side * 78, -78), new PointF(side * 72, -152), new PointF(side * 18, -118) };
                g.FillPolygon(fur, ear);
                g.DrawPolygon(edge, ear);
                g.DrawLine(whisker, side * 78, -40, side * 122, -48);
                g.DrawLine(whisker, side * 76, -32, side * 122, -28);
            }
            g.FillEllipse(fur, -88, -130, 176, 142);

            foreach (PointF eye in Eyes)
            {
                PointF look = Look(eye, new PointF((mouse.X - c.X) / s, (mouse.Y - c.Y) / s));
                g.FillEllipse(iris, eye.X - EyeR, eye.Y - EyeR, EyeR * 2, EyeR * 2);
                float x = eye.X + look.X, y = eye.Y + look.Y;
                g.FillEllipse(fur, x - PupilR, y - PupilR, PupilR * 2, PupilR * 2);
                g.FillEllipse(Brushes.White, x + 2, y - 9, 7, 7);
            }
            g.FillPolygon(nose, new[] { new PointF(-7, -33), new PointF(7, -33), new PointF(0, -25) });
        }
        g.Restore(saved);
    }
}

// One window behind the desktop icons, spanning all monitors, with a cat on each.
class Wallpaper : Control
{
    readonly IntPtr parent, below;
    Point mouse;

    Wallpaper(IntPtr parent, IntPtr below)
    {
        this.parent = parent;
        this.below = below;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        CreateControl();
        Track();
    }

    // Returns null while Explorer is not running.
    public static Wallpaper TryCreate()
    {
        IntPtr progman = FindWindow("Progman", null), ignored;
        if (progman == IntPtr.Zero) return null;
        // Undocumented but long-standing: asks Explorer to make a layer between wallpaper and icons.
        SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out ignored);

        // Windows 11 24H2+: the icons stay inside Progman, so we sit just below them.
        IntPtr icons = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (icons != IntPtr.Zero) return new Wallpaper(progman, icons);

        // Older Windows: the icons move to a WorkerW, and the next WorkerW is the wallpaper layer.
        for (IntPtr w = IntPtr.Zero; (w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero; )
            if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                IntPtr layer = FindWindowEx(IntPtr.Zero, w, "WorkerW", null);
                return layer == IntPtr.Zero ? null : new Wallpaper(layer, IntPtr.Zero);
            }
        return null;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.Parent = parent;
            p.ExStyle |= 0x80000 | 0x8000000; // WS_EX_LAYERED (24H2+ shows only layered children) | WS_EX_NOACTIVATE
            return p;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetLayeredWindowAttributes(Handle, 0, 255, 2);
    }

    // Called on every tick: follows monitor changes and the mouse.
    public void Track()
    {
        Rectangle all = SystemInformation.VirtualScreen;
        Point origin = all.Location;
        ScreenToClient(parent, ref origin);
        if (Bounds != new Rectangle(origin, all.Size))
        {
            SetWindowPos(Handle, below, origin.X, origin.Y, all.Width, all.Height, 0x10); // SWP_NOACTIVATE
            Invalidate();
        }
        if (Cursor.Position == mouse) return;
        mouse = Cursor.Position;
        foreach (Screen s in Screen.AllScreens) Invalidate(Cat.EyeArea(Local(s)));
    }

    static Rectangle Local(Screen s)
    {
        Rectangle r = s.Bounds, all = SystemInformation.VirtualScreen;
        r.Offset(-all.X, -all.Y);
        return r;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Rectangle all = SystemInformation.VirtualScreen;
        e.Graphics.Clear(Color.Black);
        foreach (Screen s in Screen.AllScreens)
            Cat.Draw(e.Graphics, Local(s), new Point(mouse.X - all.X, mouse.Y - all.Y));
    }

    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr result);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32")] static extern bool ScreenToClient(IntPtr h, ref Point p);
}

static class Program
{
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run", RunKey = @"HKEY_CURRENT_USER\" + RunPath;

    [STAThread]
    static void Main()
    {
        bool first;
        using (new Mutex(true, "purrr-wallpaper", out first))
        {
            if (!first) return;
            Wallpaper wall = null;
            bool greeted = false;
            using (var tray = new NotifyIcon { Text = "Purrr", Icon = new Icon(typeof(Program).Assembly.GetManifestResourceStream("purrr.ico"), SystemInformation.SmallIconSize), Visible = true })
            using (var timer = new System.Windows.Forms.Timer { Interval = 16 })
            {
                string exe = "\"" + Application.ExecutablePath + "\"";
                var startup = new MenuItem("Start with Windows") { Checked = exe.Equals(Registry.GetValue(RunKey, "Purrr", null)) };
                startup.Click += delegate
                {
                    if (startup.Checked) using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunPath, true)) run.DeleteValue("Purrr", false);
                    else Registry.SetValue(RunKey, "Purrr", exe);
                    startup.Checked = !startup.Checked;
                };
                tray.ContextMenu = new ContextMenu(new[] { startup, new MenuItem("Exit", delegate { Application.Exit(); }) });
                SystemEvents.DisplaySettingsChanged += delegate { if (wall != null) wall.Invalidate(); };
                timer.Tick += delegate
                {
                    // If Explorer restarts it destroys our window, so make a new one.
                    if (wall == null || !wall.IsHandleCreated) wall = Wallpaper.TryCreate();
                    else wall.Track();
                    timer.Interval = wall == null ? 1000 : 16;
                    if (wall == null || greeted) return;
                    greeted = true;
                    tray.ShowBalloonTip(5000, "Your cat is waiting for you", "Press Win+D to say hi. To exit, right-click the cat in the tray.", ToolTipIcon.None);
                };
                timer.Start();
                Application.Run();
                if (wall != null) wall.Dispose();
            }
        }
    }
}
