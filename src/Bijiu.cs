using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("鼻啾桌宠")]
[assembly: AssemblyProduct("鼻啾桌宠")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        bool first;
        using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\BijiuPet-63B97F11-41B7-49FF-893B-156D9A90E705", out first))
        {
            if (!first) { wake.Set(); return; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var pet = new Pet())
            {
                pet.Load += delegate
                {
                    RegisteredWaitHandle listener = ThreadPool.RegisterWaitForSingleObject(wake,
                        delegate(object state, bool timeout) { pet.RequestReturn(); }, null, -1, false);
                    pet.FormClosed += delegate { listener.Unregister(null); };
                };
                Application.Run(pet);
            }
        }
    }
}

internal sealed class Pet : Form
{
    private readonly Bitmap atlas;
    private readonly Icon icon;
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private readonly ToolStripMenuItem visibility = new ToolStripMenuItem();
    private readonly ToolStripMenuItem sizes = new ToolStripMenuItem("小象大小");
    private readonly ToolStripMenuItem pin = new ToolStripMenuItem("总在最前");
    private readonly ToolStripMenuItem quiet = new ToolStripMenuItem("安静陪伴");
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Random random = new Random();
    private static readonly int[][] cycles = {
        new[] {0,1,2,3,4,3,2,1}, new[] {0,1,2,3,4,5,6,7}, new[] {0,1,2,3,4,5,6,7},
        new[] {0,1,2,3,0,1,2,3}, new[] {0,1,2,3,4}, new[] {0,1,2,3,4,5,6,7},
        new[] {0,1,2,3,4,5,4,3}, new[] {0,1,2,3,4,5,4,3}
    };
    private static readonly int[] intervals = {330, 115, 115, 155, 130, 245, 230, 270};
    private static readonly int[] baseline = {0,0,0,0,0,17,18,20};
    private static readonly string[] phrases = {"给你一个抱抱", "今天也很喜欢你", "我在呢", "休息一下吧", "啾！"};
    private static readonly float[] scales = {.78f, 1f, 1.32f, 1.65f};
    private int sizeIndex = 1, row, frame, clicks;
    private float dpiScale;
    private string message;
    private long until, nextPose;
    private Point press, origin;
    private bool held, moving;

    internal Pet()
    {
        Text = "鼻啾桌宠";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = true;
        Cursor = Cursors.Hand;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("elephant.png"))
        using (var source = new Bitmap(stream))
            atlas = source.Clone(new Rectangle(0,0,source.Width,source.Height), PixelFormat.Format32bppPArgb);
        icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon = icon;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpiScale = g.DpiX / 96f;
        BuildMenu();
        tray = new NotifyIcon { Text = "鼻啾桌宠 · 双击显示，右键退出", Icon = icon, ContextMenuStrip = menu };
        tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ReturnPet(); };
        timer.Tick += delegate { Advance(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80; // Layered tool window, with per-pixel input transparency.
            return cp;
        }
    }

    private void BuildMenu()
    {
        menu.ShowImageMargin = false;
        menu.ShowCheckMargin = true;
        menu.Font = new Font("Microsoft YaHei UI", 10f);
        menu.Padding = new Padding(2,5,2,5);
        menu.Opening += delegate { visibility.Text = Visible ? "藏到托盘" : "叫回鼻啾"; };
        visibility.Click += delegate
        {
            if (Visible) { timer.Stop(); Hide(); }
            else ReturnPet();
        };
        menu.Items.Add(visibility);
        menu.Items.Add("回到屏幕右下角", null, delegate { PlaceDefault(); ReturnPet(); });
        menu.Items.Add(new ToolStripSeparator());
        string[] labels = {"迷你", "标准", "大号", "超大"};
        for (int i = 0; i < labels.Length; i++)
        {
            int choice = i;
            var option = new ToolStripMenuItem(labels[i]) { Checked = i == sizeIndex };
            option.Click += delegate
            {
                Point feet = new Point(Left + Width/2, Bottom);
                sizeIndex = choice;
                foreach (ToolStripMenuItem item in sizes.DropDownItems) item.Checked = item == option;
                Size s = CanvasSize();
                Bounds = new Rectangle(Clamp(new Point(feet.X-s.Width/2, feet.Y-s.Height), s), s);
                Render();
            };
            sizes.DropDownItems.Add(option);
        }
        menu.Items.Add(sizes);
        pin.Checked = true;
        pin.CheckOnClick = true;
        pin.Click += delegate { TopMost = pin.Checked; };
        menu.Items.Add(pin);
        quiet.CheckOnClick = true;
        quiet.Click += delegate
        {
            message = null;
            Pose(0);
        };
        menu.Items.Add(quiet);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出鼻啾", null, delegate { Close(); });
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PlaceDefault();
        tray.Visible = true;
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        Say("右键点我就能退出", 6200);
        Pose(3);
    }

    private Size CanvasSize()
    {
        float scale = dpiScale * scales[sizeIndex];
        return new Size((int)Math.Round(216 * scale), (int)Math.Round(244 * scale));
    }

    private void PlaceDefault()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        Size s = CanvasSize();
        Bounds = new Rectangle(area.Right - s.Width - 8, area.Bottom - s.Height, s.Width, s.Height);
    }

    private static Point Clamp(Point pos, Size size)
    {
        Rectangle area = Screen.FromRectangle(new Rectangle(pos, size)).WorkingArea;
        return new Point(Math.Max(area.Left, Math.Min(area.Right-size.Width, pos.X)),
                         Math.Max(area.Top, Math.Min(area.Bottom-size.Height, pos.Y)));
    }

    private void OnDisplayChanged(object sender, EventArgs e)
    {
        Post(delegate { Location = Clamp(Location, CanvasSize()); });
    }

    private void Post(Action action)
    {
        try { if (IsHandleCreated && !IsDisposed) BeginInvoke(action); }
        catch (InvalidOperationException) { /* The window just closed. */ }
    }

    internal void RequestReturn() { Post(ReturnPet); }

    private void ReturnPet()
    {
        Location = Clamp(Location, CanvasSize());
        if (!Visible) Show();
        BringToFront();
        Say("我回来啦", 2000);
        Pose(3);
    }

    private void Say(string text, int milliseconds)
    {
        message = text;
        until = clock.ElapsedMilliseconds + milliseconds;
    }

    private void Pose(int state)
    {
        row = state;
        frame = 0;
        if (row == 0) nextPose = clock.ElapsedMilliseconds + random.Next(16000,34000);
        Render();
        timer.Stop();
        timer.Interval = intervals[row];
        if (!(quiet.Checked && row == 0)) timer.Start();
    }

    private void Advance()
    {
        if (held && !moving) return;
        if (row == 0 && clock.ElapsedMilliseconds >= nextPose && !held && !menu.Visible)
        {
            Pose(new[] {3,6,7}[random.Next(3)]);
            return;
        }
        frame++;
        if (frame >= cycles[row].Length)
        {
            if (row != 0 && !moving)
            {
                if (quiet.Checked) message = null;
                Pose(0);
                return;
            }
            frame = 0;
        }
        Render();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        press = MousePosition;
        origin = Location;
        held = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!held || (MouseButtons & MouseButtons.Left) == 0) return;
        Point p = MousePosition;
        int dx = p.X-press.X, dy = p.Y-press.Y;
        if (!moving && Math.Abs(dx)+Math.Abs(dy) < 5*dpiScale) return;
        moving = true;
        message = null;
        int direction = dx < 0 ? 2 : 1;
        if (!quiet.Checked && row != direction) Pose(direction);
        Location = Clamp(new Point(origin.X+dx, origin.Y+dy), CanvasSize());
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right) { menu.Show(MousePosition); return; }
        if (!held || e.Button != MouseButtons.Left) return;
        bool dragged = moving;
        held = moving = false;
        Capture = false;
        if (dragged) { Pose(0); return; }
        Say(phrases[clicks % phrases.Length], 2400);
        Pose(new[] {4,3,6,7,4}[clicks % phrases.Length]);
        clicks = (clicks+1) % phrases.Length;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (held && !Capture && (MouseButtons & MouseButtons.Left) != 0)
        {
            held = moving = false;
            Pose(0);
        }
    }

    private void Render()
    {
        Size size = CanvasSize();
        using (var layer = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(layer))
            {
                g.ScaleTransform(size.Width/216f, size.Height/244f);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int x = cycles[row][frame]*192;
                int y = 54 + baseline[row];
                if (row == 4) y -= new[] {0,9,17,9,0}[frame];
                g.DrawImage(atlas, new Rectangle(12, y, 192, 208), x, row*208, 192, 208, GraphicsUnit.Pixel);
                if (message != null && clock.ElapsedMilliseconds < until) DrawNote(g, message);
            }
            Present(layer);
        }
    }

    private static void DrawNote(Graphics g, string text)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var font = new Font("Microsoft YaHei UI", 15, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var outline = new Pen(Color.FromArgb(245,174,204), 1.2f))
        using (var paper = new SolidBrush(Color.FromArgb(255,249,252)))
        using (var ink = new SolidBrush(Color.FromArgb(103,41,78)))
        using (var shape = new GraphicsPath())
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            float width = Math.Min(208, g.MeasureString(text, font).Width + 26);
            float left = 108-width/2, right = 108+width/2;
            shape.AddArc(left,5,34,34,90,180);
            shape.AddArc(right-34,5,34,34,270,180);
            shape.AddLines(new[] { new Point(115,39), new Point(108,46), new Point(101,39) });
            shape.CloseFigure();
            g.FillPath(paper, shape);
            g.DrawPath(outline, shape);
            g.DrawString(text, font, ink, new RectangleF(left,4,width,35), format);
        }
    }

    private void Present(Bitmap layer)
    {
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        IntPtr bitmap = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            bitmap = layer.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(dc, bitmap);
            Point dest = Location, src = Point.Empty;
            Size size = layer.Size;
            Blend blend = new Blend { constantAlpha = 255, alphaFormat = 1 };
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref dest, ref size, dc, ref src, 0, ref blend, 2))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        finally
        {
            if (old != IntPtr.Zero) SelectObject(dc, old);
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            DeleteDC(dc);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            timer.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            icon.Dispose();
            atlas.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential, Pack=1)]
    private struct Blend { public byte operation, flags, constantAlpha, alphaFormat; }
    [DllImport("user32.dll", SetLastError=true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr target, ref Point dest, ref Size size,
        IntPtr source, ref Point origin, int color, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
}
