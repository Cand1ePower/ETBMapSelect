using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

using System.Drawing;

using System.Threading.Tasks;

[assembly:System.Reflection.AssemblyProduct("ETB选图v1.0.1")]
[assembly:System.Reflection.AssemblyTitle("ETB选图v1.0.1")]
[assembly:System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.1.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.0.1")]

class Eight {
    public const int MaxPlayers = 16;
    [DllImport("kernel32")]
    static extern IntPtr OpenProcess(int rights, bool inherit, int pid);
    [DllImport("kernel32")]
    static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32")]
    static extern bool ReadProcessMemory(IntPtr h, long a, [Out] byte[] b, long n, out long done);
    [DllImport("kernel32")]
    static extern bool WriteProcessMemory(IntPtr h, long a, byte[] b, long n, out long done);
    [DllImport("kernel32")]
    static extern long VirtualQueryEx(IntPtr h, long a, [Out] byte[] info, long len);
    static IntPtr h;
    static long image;
    static int I(byte[] b, int o) { return BitConverter.ToInt32(b, o); }
    static long L(byte[] b, int o) { return BitConverter.ToInt64(b, o); }
    static float F(byte[] b, int o) { return BitConverter.ToSingle(b, o); }
    static byte[] Get(long p, int n) {
        long got;
        var b = new byte[n];
        return p > 65535 && ReadProcessMemory(h, p, b, n, out got) && got == n ? b : null;
    }
    static int Value(long a) {
        var b = Get(a, 4);
        return b == null ? -1 : I(b, 0);
    }
    static void Require(bool ok, string message) {
        if (!ok)
            throw new Exception(message);
    }
    static long[] Match(long a) {
        byte[] u = Get(a, 0x300);
        if (u == null || L(u, 0) != image + 0x4391310 || L(u, 0x108) != image + 0x4391788 || I(u, 8) != 8 ||
            L(u, 32) == 0)
            return null;
        foreach (int offset in new int[] { 0xe0, 0xf0, 0x250 }) {
            var rc = Get(L(u, offset), 16);
            if (rc == null || I(rc, 8) <= 0 || I(rc, 12) <= 0)
                return null;
        }
        long s = L(u, 0x270);
        byte[] v = Get(s, 0xf0);
        if (v == null || L(v, 0xd8) != L(u, 32) || L(v, 0xe8) != L(u, 32) || I(v, 0xc4) != I(u, 12))
            return null;
        int n = I(u, 0x2f8);
        if (n != I(v, 0x98) || n != I(v, 0xa0) || (n < 1 || n > MaxPlayers))
            return null;
        float f = F(v, 24);
        if (!(f >= 1 && f <= 4 && F(v, 28) == f / 4 && F(v, 0x4c) == f && (n >= 5 || n == f)))
            return null;
        return new long[] { a + 0x2f8, s + 0x98, s + 0xa0 };
    }
    static byte[] header = new byte[4], page = new byte[65536], info = new byte[48];
    static List<long[]> Find() {
        var result = new List<long[]>();
        long got;
        // This build allocates menu widgets in 64 KiB pools with 896-byte slots.
        for (long a = 0; VirtualQueryEx(h, a, info, 48) == 48;) {
            long start = L(info, 0), end = start + L(info, 24);
            if (end <= a)
                break;
            a = end;
            if (I(info, 32) != 4096 || I(info, 36) != 4 || I(info, 40) != 0x20000)
                continue;
            for (long pos = (start + 65535) & ~65535L; pos + 65536 <= end; pos += 65536) {
                if (!ReadProcessMemory(h, pos, header, 4, out got) || got != 4 ||
                    I(header, 0) != unchecked((int)0xe3150380))
                    continue;
                if (!ReadProcessMemory(h, pos, page, 65536, out got) || got != 65536)
                    continue;
                for (int off = 65536 - 896; off >= 16; off -= 896) {
                    if (L(page, off) != image + 0x4391310)
                        continue;
                    var t = Match(pos + off);
                    if (t != null)
                        result.Add(t);
                }
            }
        }
        return result;
    }
    static bool Put(IntPtr w, long a, int n) {
        long done;
        return WriteProcessMemory(w, a, BitConverter.GetBytes(n), 4, out done) && done == 4;
    }
    static Process game;
    static long[] current;
    static string key = "";
    public static void Reset() {
        VerifiedPid = 0;
        Newer = false;
        if (h != IntPtr.Zero)
            CloseHandle(h);
        h = IntPtr.Zero;
        if (game != null)
            game.Dispose();
        game = null;
        current = null;
        key = "";
    }
    public const string version = "6637BE8BE5A6C71C2CDEB60D5733DF2230E7C46F768D93229BBAD385158EBA5B";
    internal static volatile int VerifiedPid;
    static bool supported;
    internal static volatile bool Newer;
    static bool Valid(long[] t) {
        if (t == null)
            return false;
        var m = Match(t[0] - 0x2f8);
        return m != null && m.SequenceEqual(t);
    }
    static void Apply(int old, int n) {
        Require(n >= 5 && n <= MaxPlayers && !game.HasExited && Valid(current) && current.All(a => Value(a) == old),
                Ui.T("页面已变化，请等检测完成再试。", "Menu changed. Wait and try again."));
        var t = current;
        long obj = t[0] - 0x2f8;
        IntPtr w = OpenProcess(0x28, false, game.Id);
        Require(w != IntPtr.Zero,
                Ui.T("无法修改，请检查游戏和工具的运行权限。", "Check game and tool permissions."));
        var changed = new List<long>();
        try {
            Require(!game.HasExited && Valid(t),
                    Ui.T("请保持在模式选择页。", "Stay on the mode selection screen."));
            foreach (long a in t.Reverse()) {
                Require(Value(a) == old && Put(w, a, n), Ui.T("写入失败。", "Could not set the player limit."));
                changed.Add(a);
            }
            Thread.Sleep(350);
            Require(Valid(t) && t.All(a => Value(a) == n),
                    Ui.T("未通过回读。", "Could not verify the player limit."));
        } catch {
            var u = Get(obj, 0x278);
            bool restored = false;
            if (u != null && L(u, 0) == image + 0x4391310 && L(u, 0x270) == t[1] - 0x98 && L(u, 8) == identity) {
                foreach (long a in changed)
                    if (Value(a) == n)
                        Put(w, a, old);
                restored = t.All(a => Value(a) == old);
            }
            throw new Exception(restored
                                    ? Ui.T("未能设定，原人数已保留。", "Could not apply. Original limit kept.")
                                    : Ui.T("未能确认人数，请返回主菜单重新进入。", "Reopen Play and try again."));
        } finally {
            CloseHandle(w);
        }
    }
    static long identity;
    public static Status Poll(string expected, int n, bool seekMenu = true) {
        // An idle tray tick only checks process liveness. Recheck uniqueness before hosting.
        var ps = n == 0 && game != null && !game.HasExited ? new[] { game }
                                                           : Process.GetProcessesByName("Backrooms-Win64-Shipping");
        try {
            if (ps.Length != 1) {
                Reset();
                return ps.Length == 0
                           ? new Status(0)
                           : new Status(4, Ui.T("请只运行一个游戏实例。", "Run only one copy of the game."));
            }
            if (game == null || game.HasExited || game.Id != ps[0].Id) {
                Reset();
                var mod = ps[0].MainModule;
                image = mod.BaseAddress.ToInt64();
                using (var file = File.OpenRead(mod.FileName)) using (var hash = SHA256.Create()) supported =
                    BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "") == version;
                Newer = GameVersion.Newer(mod.FileName);
                game = ps[0];
            }
            if (!supported)
                return new Status(3);
            VerifiedPid = game.Id;
            if (!seekMenu && n == 0)
                return new Status(1);
            if (h == IntPtr.Zero)
                h = OpenProcess(0x1010, false, game.Id);
            if (h == IntPtr.Zero)
                return new Status(4, Ui.T("请用相同权限运行游戏和工具。", "Use the same permissions as the game."));
            if (!Valid(current) || n != 0) {
                var all = Find();
                current = all.Count == 1 ? all[0] : null;
                if (all.Count > 1)
                    return new Status(4, Ui.T("请重新点击「玩游戏」。", "Click Play again."));
            }
            if (current == null)
                return new Status(1);
            int old = Value(current[0]);
            var meta = Get(current[0] - 0x2f8, 32);
            if (meta == null || !Valid(current))
                return new Status(1);
            identity = L(meta, 8);
            key = game.Id + "-" + current[0] + "-" + current[1] + "-" + identity + "-" + L(meta, 24);
            if (n != 0) {
                Require(expected == key + "-" + old,
                        Ui.T("菜单或人数已变化，请重新选择。", "Menu or limit changed. Select again."));
                Apply(old, n);
                old = n;
            }
            return new Status(2, "", old, key + "-" + old);
        } finally {
            foreach (var p in ps)
                if (!object.ReferenceEquals(p, game))
                    p.Dispose();
        }
    }
}
class Status {
    public int stage, count;
    public string detail, key;
    public Status(int s, string d = "", int c = 0, string k = "") {
        stage = s;
        detail = d;
        count = c;
        key = k;
    }
}

static class PaneArt {
    internal static System.Drawing.Drawing2D.GraphicsPath Shape(float x, float y, float w, float h) {
        var p = new System.Drawing.Drawing2D.GraphicsPath();
        float t = h * .24f, lip = h * .10f;
        p.StartFigure();
        p.AddLine(x + t, y, x + w - t, y);
        p.AddLine(x + w - t, y, x + w - t, y + lip);
        p.AddBezier(x + w - t, y + lip, x + w + t * .33f, y + lip * 1.4f, x + w + t * .33f, y + h - lip * 1.4f,
                    x + w - t, y + h - lip);
        p.AddLine(x + w - t, y + h - lip, x + w - t, y + h);
        p.AddLine(x + w - t, y + h, x + t, y + h);
        p.AddLine(x + t, y + h, x + t, y + h - lip);
        p.AddBezier(x + t, y + h - lip, x - t * .33f, y + h - lip * 1.4f, x - t * .33f, y + lip * 1.4f, x + t,
                    y + lip);
        p.CloseFigure();
        return p;
    }
    internal static void Crack(Graphics g, float x, float y, int radius, int seed, int arms, int alpha) {
        var rnd = new Random(seed);
        for (int n = 0; n < arms; n++) {
            double a = (n + rnd.NextDouble() * .65) * Math.PI * 2 / arms;
            PointF cur = new PointF(x, y);
            int count = 3 + rnd.Next(5);
            for (int j = 0; j < count; j++) {
                a += (rnd.NextDouble() - .5) * .49;
                float step = (float)(radius * (.024 + j * .044) * (.7 + rnd.NextDouble()));
                PointF end = new PointF(cur.X + step * (float)Math.Cos(a), cur.Y + step * (float)Math.Sin(a));
                using (var edge = new Pen(Color.FromArgb(alpha / 3, 15, 21, 28), .65f))
                    g.DrawLine(edge, cur.X + .5f, cur.Y + .8f, end.X + .5f, end.Y + .8f);
                using (var pen = new Pen(Color.FromArgb(Math.Min(255, alpha + rnd.Next(16)), 247, 251, 255),
                                         j % 3 == 0 ? 1.1f : .54f)) {
                    g.DrawLine(pen, cur, end);
                    if (j > 1 && rnd.Next(3) == 1)
                        g.DrawLine(pen, cur.X, cur.Y, cur.X + step * .68f * (float)Math.Cos(a + .73),
                                   cur.Y + step * .68f * (float)Math.Sin(a + .73));
                    if (j < 2 && rnd.Next(2) == 0)
                        g.DrawLine(pen, end.X, end.Y, x + (end.X - x) * .56f - (end.Y - y) * .46f,
                                   y + (end.Y - y) * .56f + (end.X - x) * .46f);
                }
                cur = end;
            }
        }
    }
    internal static Bitmap Glass(int w, int h, bool hot) {
        var b = new Bitmap(w, h);
        var rng = new Random(427);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                double a = Math.Abs(x * 2.0 / w - 1), c = Math.Abs(y * 2.0 / h - 1);
                double d = Math.Min(1, Math.Pow(a, 4) * .84 + Math.Pow(c, 3) * .72);
                double grain = rng.NextDouble() * 2 - 1;
                double fog = Math.Sin(.17 * x + .3 * y) + Math.Sin(.25 * y - .31 * x);
                int n = (int)(264 - d * 220 + grain * (3 + 18 * d) + fog * (2 + 4 * d));
                double warm = Math.Max(0, (double)y / h - .48) * 2;
                b.SetPixel(x, y,
                           Color.FromArgb(255, Clamp(n + (int)(d * warm * 30) - (hot ? 64 : 0)),
                                          Clamp(n + (hot ? -22 : 0)),
                                          Clamp(n + (hot ? 22 : 2) + (int)(d * (10 - warm * 28)))));
            }
        using (var g = Graphics.FromImage(b)) {
            using (var outer = Shape(0, 0, w, h)) g.SetClip(outer);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Crack(g, w * .17f, h * .8f, h, 122, 15, 163);
            Crack(g, w * .83f, h * .12f, h, 74, 10, 105);
            using (var s = Shape(1, 1, w - 2, h - 2)) using (
                var edge = new Pen(Color.FromArgb(225, 245, 246, 245), 1.6f)) g.DrawPath(edge, s);
            using (var s = Shape(3, 3, w - 6, h - 6)) using (
                var edge = new Pen(Color.FromArgb(93, 25, 27, 30), .9f)) g.DrawPath(edge, s);
        }
        return b;
    }
    internal static int Clamp(int x) { return Math.Max(0, Math.Min(255, x)); }
    internal static void Caption(Graphics g, RectangleF rect, string text, float size, Color color,
                                 bool bold = false, string family = "Microsoft YaHei UI") {
        using (var f = new Font(
                   family, size, bold ? FontStyle.Bold : FontStyle.Regular,
                   GraphicsUnit.Pixel)) using (var b = new SolidBrush(color)) using (var sf = new StringFormat {
            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter
        }) g.DrawString(text, f, b, rect, sf);
    }
}
sealed class TipButton : Button {
    readonly Bitmap idle = PaneArt.Glass(177, 43, false), lit = PaneArt.Glass(177, 43, true);
    bool hot;
    internal TipButton() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
                 true);
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
    }
    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        if (Width > 0 && Height > 0)
            using (var p = PaneArt.Shape(0, 0, Width, Height)) Region = new Region(p);
    }
    protected override void OnMouseEnter(EventArgs e) {
        hot = true;
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) {
        hot = false;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.DrawImage(hot ? lit : idle, ClientRectangle);
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        PaneArt.Caption(e.Graphics, ClientRectangle, Text, Height * .405f, Color.FromArgb(15, 16, 18));
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            idle.Dispose();
            lit.Dispose();
        }
        base.Dispose(disposing);
    }
}
sealed class StartupTip : Form {
    const int DurationSeconds = 10;
    readonly Stopwatch elapsed = new Stopwatch();
    readonly System.Windows.Forms.Timer countdown = new System.Windows.Forms.Timer { Interval = 100 };
    readonly TipButton ok = new TipButton();
    int remaining = DurationSeconds;
    internal static int SecondsLeft(long elapsedMs) {
        return (int)Math.Max(0, DurationSeconds - elapsedMs / 1000);
    }
    internal static string CountdownText(int seconds) {
        return Ui.T(seconds + " 秒后自动关闭弹窗", "This window closes in " + seconds + (seconds == 1 ? " second." : " seconds."));
    }
    internal string Hint = Ui.T("请打开游戏并点击「玩游戏」", "Launch the game and click Play.");
    internal StartupTip(Icon icon) {
        Text = Ui.Name;
        Icon = icon;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(28, 30, 35);
        ClientSize = new Size(416, 224);
        ok.SetBounds(120, 132, 177, 43);
        ok.Text = Ui.T("知道了", "OK");
        ok.Click += delegate {
            Close();
        };
        AcceptButton = ok;
        CancelButton = ok;
        Controls.Add(ok);
        using (var g = CreateGraphics()) Scale(new SizeF(g.DpiX / 96f, g.DpiY / 96f));
        countdown.Tick += delegate {
            int left = SecondsLeft(elapsed.ElapsedMilliseconds);
            if (left <= 0) {
                countdown.Stop();
                Close();
                return;
            }
            int top = ClientSize.Height * (remaining == left ? 214 : 178) / 224;
            remaining = left;
            Invalidate(new Rectangle(0, top, ClientSize.Width, ClientSize.Height - top));
        };
        Shown += delegate {
            elapsed.Restart();
            countdown.Start();
        };
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.ScaleTransform(ClientSize.Width / 416f, ClientSize.Height / 224f);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using (var wash = new System.Drawing.Drawing2D.LinearGradientBrush(
                   new Rectangle(0, 0, 416, 224), Color.FromArgb(54, 57, 63), Color.FromArgb(22, 23, 27), 73f))
            g.FillRectangle(wash, 0, 0, 416, 224);
        PaneArt.Crack(g, 17, 8, 92, 423, 16, 54);
        PaneArt.Crack(g, 404, 202, 107, 136, 13, 52);
        using (var pen = new Pen(Color.FromArgb(100, 199, 201, 208), 1)) g.DrawRectangle(pen, 6, 6, 403, 211);
        PaneArt.Caption(g, new RectangleF(0, 19, 416, 22), Ui.Name + "   /   " + Ui.Game, 13,
                        Color.FromArgb(181, 187, 190), true, "Segoe UI");
        PaneArt.Caption(g, new RectangleF(0, 44, 416, 49), Ui.T("已开启", "Ready"), 30, Color.White, true);
        PaneArt.Caption(g, new RectangleF(0, 94, 416, 31), Hint, 18, Color.FromArgb(233, 234, 237));
        PaneArt.Caption(g, new RectangleF(0, 181, 416, 25), CountdownText(remaining), 14, Color.FromArgb(204, 209, 216));
        using (var line = new SolidBrush(Color.FromArgb(180, 207, 218, 229)))
            g.FillRectangle(line, 7, 216, (float)(402 * Math.Max(0, 1 - elapsed.ElapsedMilliseconds / (DurationSeconds * 1000.0))), 2);
    }
    protected override void Dispose(bool disposing) {
        if (disposing)
            countdown.Dispose();
        base.Dispose(disposing);
    }
}

sealed class GameRoomBar : Form {
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]
    static extern void mouse_event(uint flags, uint dx, uint dy, int data, UIntPtr extra);
    int W = 792;
    const int H = 122, X = 22, End = 322;
    Rectangle submit;
    readonly Bitmap normalGlass = PaneArt.Glass(232, 60, false), activeGlass = PaneArt.Glass(232, 60, true);
    bool dragging;
    int down, hot;
    internal int Count = 8;
    internal bool Busy;
    internal string Notice = "";
    internal Action Submit;
    internal IntPtr Game;
    Point start;
    double factor;
    int center;
    internal GameRoomBar() {
        Text = Ui.T("CDPW · 故事模式", "CDPW · Story");
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        ClientSize = new Size(W, H);
        BackColor = Color.FromArgb(32, 28, 25);
    }
    protected override bool ShowWithoutActivation {
        get { return true; }
    }
    protected override CreateParams CreateParams {
        get {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000080;
            return p;
        }
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x21) {
            m.Result = (IntPtr)3;
            return;
        }
        base.WndProc(ref m);
    }
    static int R(double v) { return (int)Math.Round(v); }
    static bool Amber(int rgb) {
        int r = rgb & 255, g = (rgb >> 8) & 255, b = (rgb >> 16) & 255;
        return rgb != -1 && r >= 62 && r > g + 8 && g > b + 9 && r > b + 34;
    }
    internal static bool Matches(Func<int, int, int> sample) {
        int left = 0, right = 0;
        foreach (Point p in new[] { new Point(-285, 400), new Point(-235, 435), new Point(-126, 394),
                                    new Point(-249, 510), new Point(-314, 250) })
            if (Amber(sample(p.X, p.Y)))
                left++;
        foreach (Point p in new[] { new Point(205, 450), new Point(230, 410), new Point(306, 299),
                                    new Point(341, 511), new Point(303, 290) })
            if (Amber(sample(p.X, p.Y)))
                right++;
        return left >= 3 && right >= 3;
    }
    // Each mode has a wide pale title strip. A yellow scene alone is insufficient.
    internal static bool Banners(Func<int, int, int> sample) {
        foreach (int cx in new[] { -200, 200 }) {
            int count = 0;
            for (int y = 585; y <= 645 && count < 16; y += 15)
                for (int x = cx - 120; x < cx + 120; x += 16) {
                    int c = sample(x, y);
                    if (c < 0)
                        continue;
                    int r = c & 255, g = (c >> 8) & 255, b = (c >> 16) & 255, lo = Math.Min(r, Math.Min(g, b));
                    if (lo > 152 && Math.Max(r, Math.Max(g, b)) - lo < 55)
                        count++;
                }
            if (count < 16)
                return false;
        }
        return true;
    }
    // Read the card area in one transfer, only while the verified game is in front.
    // No frames are stored or transmitted.
    static bool ModeAt(IntPtr h, Point origin, int cx, double scale) {
        int x0 = origin.X + cx - R(330 * scale), y0 = origin.Y + R(240 * scale);
        var size = new Size(R(685 * scale) + 2, R(420 * scale) + 2);
        using (var view = new Bitmap(size.Width, size.Height)) {
            using (var g = Graphics.FromImage(view)) g.CopyFromScreen(x0, y0, 0, 0, size);
            Func<int, int, int> sample = (x, y) => {
                int u = origin.X + cx + R(x * scale), v = origin.Y + R(y * scale);
                if (WindowFromPoint(new Point(u, v)) != h)
                    return -1;
                var c = view.GetPixel(u - x0, v - y0);
                return c.R | (c.G << 8) | (c.B << 16);
            };
            return Matches(sample) && Banners(sample);
        }
    }
    internal bool CheckMode(bool same, bool probeOnly = false) {
        IntPtr h = GetForegroundWindow();
        int pid;
        if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0 || pid == 0 || pid != Eight.VerifiedPid)
            return false;
        Rectangle r;
        Point origin = Point.Empty;
        if (!ClientToScreen(h, ref origin) || !GetClientRect(h, out r) || r.Width < 800 || r.Height < 540)
            return false;
        double scale = Math.Min(r.Height, r.Width) / 933.0;
        int cx = r.Width / 2;
        if (same && (Game != h || origin != start || factor != scale || center != cx))
            return false;
        var point = new Point(origin.X + cx - R(201 * scale), origin.Y + R(427 * scale));
        if (WindowFromPoint(point) != h)
            return false;
        try {
            if (!ModeAt(h, origin, cx, scale) || GetForegroundWindow() != h)
                return false;
        } catch (System.ComponentModel.Win32Exception) {
            return false;
        }
        if (probeOnly)
            return true;
        start = origin;
        center = cx;
        factor = scale;
        Game = h;
        int width = Math.Max(660, R((r.Width - cx) / scale) + 46);
        var
            where =
  new Rectangle(origin.X + cx - R(110 * scale), origin.Y + R(734 * scale), R(width *scale), R(H *scale));
        bool update = Bounds !=
                          where ||
                      Region == null;
        if (update) {
            Bounds =
                where;
            LayoutBar(width, H);
        }
        if (update || !Visible)
            try {
                Sample();
            } catch (System.ComponentModel.Win32Exception) {
                return false;
            }
        return true;
    }
    internal void SetReady(bool ready) {
        if (!ready || !CheckMode(false)) {
            if (Visible)
                Hide();
            dragging = false;
            down = hot = 0;
            return;
        }
        if (!Visible)
            Show();
    }
    static bool Free() { return new[] { 1, 2, 16, 17, 18, 91, 92 }.All(k => GetAsyncKeyState(k) >= 0); }
    internal async Task<bool> Story() {
        if (!Visible || !Free() || !CheckMode(true))
            return false;
        // Only the centre of the Story card is clicked. The game's privacy checkbox is never changed.
        Point p = new Point(start.X + center - R(201 * factor), start.Y + R(427 * factor));
        Point before = Cursor.Position;
        if (WindowFromPoint(p) != Game)
            return false;
        Cursor.Position = p;
        await Task.Delay(160);
        if (!Visible || !CheckMode(true) || !Free() || Cursor.Position != p || WindowFromPoint(p) != Game ||
            GetForegroundWindow() != Game) {
            if (GetForegroundWindow() == Game && Cursor.Position == p)
                Cursor.Position = before;
            return false;
        }
        mouse_event(2, 0, 0, 0, UIntPtr.Zero);
        mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        return true;
    }
    void LayoutBar(int width, int height) {
        W = width;
        submit = new Rectangle(W - 239, 7, 232, 60);
        var r = new Region(new Rectangle(0, R(68 * factor), R(405 * factor), R(46 * factor)));
        using (var shape = PaneArt.Shape(submit.X * (float)factor, submit.Y * (float)factor,
                                         submit.Width * (float)factor, submit.Height * (float)factor))
            r.Union(shape);
        Region = r;
    }
    Bitmap ground;
    // Interpolate the two unoccupied strips immediately above and below the original track.
    void Sample() {
        using (var strips = new Bitmap(R(403 * factor) + 1, R(116 * factor) - R(67 * factor) + 1)) {
            using (var g = Graphics.FromImage(strips))
                g.CopyFromScreen(Bounds.Left, Bounds.Top + R(67 * factor), 0, 0, strips.Size);
            int[] upper = new int[18], lower = new int[18];
            for (int j = 0; j < 18; j++) {
                int x = Bounds.Left + R(j * 403 * factor / 17);
                for (int k = 0; k < 2; k++) {
                    int y = Bounds.Top + R((k == 0 ? 67 : 116) * factor);
                    var c = strips.GetPixel(x - Bounds.Left, y - Bounds.Top - R(67 * factor));
                    int rgb = WindowFromPoint(new Point(x, y)) == Game ? c.R | (c.G << 8) | (c.B << 16) : -1;
                    (k == 0 ? upper : lower)[j] = rgb < 0 || (rgb & 255) > 95 ? 0x191b1f : rgb;
                }
            }
            if (ground == null)
                ground = new Bitmap(407, 50);
            var noise = new Random(15);
            for (int x = 0; x < 407; x++) {
                double col = x * 17.0 / 407;
                int j = (int)col;
                double u = col - j;
                for (int y = 0; y < 50; y++) {
                    double v = y / 49.0;
                    int grain = noise.Next(-2, 3), color = 0;
                    for (int ch = 0; ch < 24; ch += 8) {
                        double top = ((upper[j] >> ch) & 255) * (1 - u) + ((upper[j + 1] >> ch) & 255) * u;
                        double bot = ((lower[j] >> ch) & 255) * (1 - u) + ((lower[j + 1] >> ch) & 255) * u;
                        color = (color << 8) + PaneArt.Clamp(R(top * (1 - v) + bot * v) + grain);
                    }
                    ground.SetPixel(x, y, Color.FromArgb(color | unchecked((int)0xff000000)));
                }
            }
        }
    }
    static void Polygon(Graphics g, Color c, params PointF[] points) {
        using (var b = new SolidBrush(c)) g.FillPolygon(b, points);
    }
    static void Chevron(Graphics g, int x, int direction, bool hot) {
        using (var p = new Pen(hot ? Color.White : Color.FromArgb(156, 160, 162), 1.7f)) {
            g.DrawLines(p, new[] { new Point(x + direction * 3, 84), new Point(x - direction * 3, 90),
                                   new Point(x + direction * 3, 96) });
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.ScaleTransform((float)factor, (float)factor);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (ground != null)
            g.DrawImage(ground, -1, 67, 407, 50);
        if (Notice != "" || Busy) {
            PaneArt.Caption(g, new RectangleF(3, 69, 397, 41),
                            Notice == "" ? Ui.T("正在建房…", "Creating lobby…") : Notice, 18, Color.WhiteSmoke);
        } else {
            int x = X + R((Count - 5) * (End - X) / 11.0);
            g.FillRectangle(Brushes.Black, X, 82, End - X, 16);
            if (x > X)
                using (var track = new System.Drawing.Drawing2D.LinearGradientBrush(
                           new Rectangle(X, 82, x - X, 16),
                           hot == 3 ? Color.FromArgb(162, 197, 218) : Color.FromArgb(113, 126, 143),
                           Color.FromArgb(69, 78, 90), 90f)) g.FillRectangle(track, X, 82, x - X, 16);
            using (var p = new Pen(Color.FromArgb(130, 21, 22, 23), 1.3f)) g.DrawRectangle(p, X, 82, End - X, 16);
            using (var tick = new Pen(Color.FromArgb(98, 212, 216, 224), 1)) for (int j = 0; j < 12; j++) {
                int at = X + R(j * (End - X) / 11.0);
                g.DrawLine(tick, at, 101, at, j == 0 || j == 11 ? 106 : 104);
            }
            var outer = new Rectangle(x - 11, 71, 22, 38);
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(outer, Color.FromArgb(124, 130, 136),
                                                                            Color.FromArgb(248, 248, 247), 90f))
                g.FillRectangle(b, outer);
            using (var p = new Pen(Color.FromArgb(20, 20, 22), 1.5f)) g.DrawRectangle(p, outer);
            Polygon(g, hot == 3 ? Color.FromArgb(186, 218, 236) : Color.FromArgb(218, 218, 216), new PointF(x, 73),
                    new PointF(x - 9, 90), new PointF(x + 9, 90));
            Polygon(g, Color.WhiteSmoke, new PointF(x, 107), new PointF(x - 9, 90), new PointF(x + 9, 90));
            using (var p = new Pen(Color.FromArgb(190, 240, 241, 242), 1)) g.DrawLine(p, x - 9, 90, x, 74);
            PaneArt.Caption(g, new RectangleF(End + 8, 67, 53, 44), Count.ToString(), 29, Color.WhiteSmoke, false,
                            "Georgia");
            Chevron(g, 7, 1, hot == 1);
            Chevron(g, 389, -1, hot == 2);
        }
        g.DrawImage(hot == 4 && !Busy ? activeGlass : normalGlass, submit);
        PaneArt.Caption(g, submit,
                        Busy           ? Ui.T("建房中…", "Creating…")
                        : Notice != "" ? Ui.T("返回", "Back")
                                       : Ui.T("修改并建房", "Host Story"),
                        26, Color.FromArgb(13, 15, 18));
    }
    Point Logical(Point p) { return new Point(R(p.X / factor), R(p.Y / factor)); }
    int Hit(Point p) {
        if (submit.Contains(p))
            return 4;
        if (Notice != "" || p.Y < 66 || p.Y > 115)
            return 0;
        if (p.X <= 14)
            return 1;
        if (p.X >= End + 60)
            return 2;
        return p.X <= End + 11 ? 3 : 0;
    }
    protected override void OnMouseWheel(MouseEventArgs e) {
        if (!Busy && Notice == "" && Hit(Logical(e.Location)) == 3)
            SetValue(Count + Math.Sign(e.Delta));
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            normalGlass.Dispose();
            activeGlass.Dispose();
            if (ground != null)
                ground.Dispose();
        }
        base.Dispose(disposing);
    }

    internal void SetValue(int n) {
        int v = Math.Max(5, Math.Min(Eight.MaxPlayers, n));
        if (Count != v) {
            Count = v;
            Invalidate();
        }
    }
    void FromX(int x) { SetValue(5 + R((x - X) * 11.0 / (End - X))); }
    protected override void OnMouseMove(MouseEventArgs e) {
        if (Busy)
            return;
        var p = Logical(e.Location);
        if (dragging) {
            FromX(p.X);
            return;
        }
        int t = Hit(p);
        if (t != hot) {
            hot = t;
            Cursor = hot != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }
    protected override void OnMouseLeave(EventArgs e) {
        hot = 0;
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        if (!Capture)
            dragging = false;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if (Busy || e.Button != MouseButtons.Left)
            return;
        Point p = Logical(e.Location);
        down = Hit(p);
        if (down == 3) {
            dragging = true;
            Capture = true;
            FromX(p.X);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (Busy || e.Button != MouseButtons.Left)
            return;
        int key = down;
        down = 0;
        dragging = false;
        Capture = false;
        if (key == 0 || key != Hit(Logical(e.Location)))
            return;
        if (key == 1 || key == 2)
            SetValue(Count + (key == 1 ? -1 : 1));
        if (key == 4) {
            if (Notice != "") {
                Notice = "";
                Invalidate();
            } else if (Submit != null)
                Submit();
        }
    }
}

sealed class Room : ApplicationContext {
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    readonly Icon logo = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    bool prompting, preparing;
    int misses;
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 1000 };
    readonly System.Windows.Forms.Timer focus = new System.Windows.Forms.Timer { Interval = 160 };
    readonly RouteFiles files = new RouteFiles();
    readonly Travel travel;
    readonly GameRoomBar bar = new GameRoomBar();
    readonly StartupTip tip;
    Status status = new Status(-1);
    bool reading, hosting, exiting, stopped, requested;
    string posted = "", lastMenu = "";
    internal Room() {
        tray.Icon = logo;
        tray.Text = Ui.Name;
        Ui.Menu(menu, Quit);
        tray.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left)
                Ui.OpenSite();
        };
        tray.ContextMenuStrip = menu;
        travel = new Travel(files);
        travel.Finished = delegate {
            if (exiting)
                Quit();
        };
        tick.Tick += delegate {
            if (!hosting && !exiting) {
                if (files.Waiting && Eight.VerifiedPid == 0)
                    PrepareRoutes();
                Poll();
            }
        };
        focus.Tick += delegate {
            if (!hosting && !exiting) {
                try {
                    bar.SetReady(!travel.Visible && !travel.Sending && status.stage == 2 && posted != status.key);
                } catch {
                    bar.Hide();
                }
            }
        };
        bar.Submit = delegate {
            if (hosting || exiting || status.stage != 2 || !bar.Visible)
                return;
            if (reading) {
                requested = true;
                return;
            }
            CreateRoom();
        };
        tip = new StartupTip(logo);
        tip.FormClosed += delegate {
            if (exiting)
                return;
            tray.Visible = true;
            travel.Start();
            tick.Start();
            Poll();
            CheckVersion();
        };
        tip.Shown += delegate {
            tip.BeginInvoke(new Action(PrepareRoutes));
        };
        tip.Show();
    }
    void CheckVersion() {
        if (exiting || prompting || (!tip.IsDisposed && tip.Visible) || (!files.Newer && !Eight.Newer))
            return;
        prompting = true;
        GameVersion.Prompt();
    }
    async void PrepareRoutes() {
        if (preparing || exiting)
            return;
        preparing = true;
        try {
            await Task.Run(() => files.Sync());
        } catch {
            files.Ready = false;
            files.Waiting = false;
            files.Note = Ui.T("选关组件未就绪", "Level selector unavailable");
        } finally {
            preparing = false;
        }
        if (exiting) {
            Quit();
            return;
        }
        if (!files.Ready && !tip.IsDisposed) {
            tip.Hint = files.Note;
            tip.Invalidate();
        }
        CheckVersion();
    }
    void Accept(Status next) {
        if (status.key != next.key || status.stage != next.stage) {
            posted = "";
            bar.Notice = "";
            if (next.stage == 2 && lastMenu != next.key) {
                bar.Count = next.count >= 5 && next.count <= 16 ? next.count : 8;
                lastMenu = next.key;
            }
            if (next.stage == 0)
                lastMenu = "";
            bar.Invalidate();
        }
        status = next;
        focus.Enabled = next.stage == 2;
        if (!focus.Enabled && bar.Visible)
            bar.SetReady(false);
        CheckVersion();
    }
    async void Poll() {
        if (reading || hosting || exiting)
            return;
        reading = true;
        try {
            bool seek = !travel.Visible && !travel.Sending && bar.CheckMode(false, true);
            if (!seek)
                misses = 0;
            bool scan = seek && misses == 0;
            if (misses > 0)
                misses--;
            var result = await Task.Run(() => Eight.Poll("", 0, scan));
            if (scan && result.stage == 1)
                misses = 3;
            if (!exiting)
                Accept(result);
        } catch {
            Eight.Reset();
            if (!exiting)
                Accept(new Status(4));
        } finally {
            reading = false;
            if (exiting)
                Quit();
            else if (requested) {
                requested = false;
                if (status.stage == 2 && bar.Visible)
                    CreateRoom();
            }
        }
    }
    async void CreateRoom() {
        if (hosting || reading || exiting || status.stage != 2 || posted == status.key || !bar.Visible ||
            !bar.CheckMode(true))
            return;
        hosting = bar.Busy = true;
        string key = status.key;
        int chosen = bar.Count;
        bar.Notice = Ui.T("正在核对人数…", "Checking player limit…");
        bar.Invalidate();
        try {
            var next = await Task.Run(() => Eight.Poll(key, chosen));
            if (exiting)
                return;
            // Eight.Poll includes the observed capacity as the last field of its token.
            string updatedKey = key.Substring(0, key.LastIndexOf('-') + 1) + chosen;
            if (next.stage != 2 || next.key != updatedKey || next.count != chosen) {
                Accept(next);
                bar.Notice = Ui.T("页面已变化，请重新选择", "Menu changed. Select again.");
                return;
            }
            key = updatedKey;
            status = next;
            bar.Notice = Ui.T("已设为 ", "Hosting for ") + chosen + Ui.T(" 人，正在创建故事房", " players…");
            bar.Invalidate();
            if (!await bar.Story()) {
                bar.Notice = Ui.T("人数已设好，请保持游戏在前台后重试", "Limit set. Focus the game and retry.");
                return;
            }
            posted = key;
            bar.Hide();
            await Task.Delay(3200);
            if (!exiting) {
                bool stillHere = bar.CheckMode(true, true);
                var after = await Task.Run(() => Eight.Poll("", 0, stillHere));
                Accept(after);
                if (after.key == key && after.stage == 2 && bar.CheckMode(true)) {
                    posted = "";
                    bar.Notice = Ui.T("仍在模式页，请检查网络后重试", "Check your connection and try again.");
                }
            }
        } catch (Exception e) {
            bar.Notice = e.Message;
        } finally {
            bar.Busy = hosting = false;
            if (exiting)
                Quit();
            else
                bar.Invalidate();
        }
    }
    void Quit() {
        if (stopped)
            return;
        exiting = true;
        tick.Stop();
        focus.Stop();
        if (reading || hosting || preparing || travel.Sending)
            return;
        stopped = true;
        tray.Visible = false;
        Eight.Reset();
        ExitThread();
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            tick.Dispose();
            focus.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            travel.Dispose();
            bar.Dispose();
            tip.Dispose();
            logo.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread]
    public static void Main() {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var gate = new Mutex(false, "Local\\ETB8_Menu_5424")) {
            try {
                if (!gate.WaitOne(0))
                    return;
            } catch (AbandonedMutexException) {
            }
            try {
                using (var ctx = new Room()) Application.Run(ctx);
            } finally {
                gate.ReleaseMutex();
            }
        }
    }
}

sealed class RouteFiles {
    public const string Loader = "Interpose_P.pak", Picker = "LevelSelector.pak";

    public static readonly string Data =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CDPW", "ETB");
    public static readonly string Saves =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     "EscapeTheBackrooms", "Saved", "SaveGames");
    public static readonly string Backups = Path.Combine(Data, "Backups");
    public static string Folder(string root) {
        if (string.IsNullOrWhiteSpace(root))
            return null;
        string inner = Path.Combine(root, "EscapeTheBackrooms");
        foreach (string r in new[] { inner, root }) {
            string p = Path.Combine(r, "Content", "Paks");
            if (File.Exists(Path.Combine(r, "Binaries", "Win64", "Backrooms-Win64-Shipping.exe")) &&
                File.Exists(Path.Combine(p, "EscapeTheBackrooms-WindowsNoEditor.pak")))
                return Path.GetFullPath(Path.Combine(p, "interpose_mods"));
        }
        return null;
    }
    public static string Locate() {
        try {
            string saved = Path.Combine(Data, "game.txt");
            if (File.Exists(saved)) {
                var dir = Folder(File.ReadAllText(saved));
                if (dir != null)
                    return dir;
            }
            string steam = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath",
                                                             null) as string;
            if (string.IsNullOrEmpty(steam))
                return null;
            var roots = new List<string> { steam };
            var cfg = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (File.Exists(cfg))
                foreach (string line in File.ReadLines(cfg)) {
                    var parts = line.Split('"');
                    if (parts.Length >= 4 && parts[1].Equals("path", StringComparison.OrdinalIgnoreCase))
                        roots.Add(parts[3].Replace(@"\\", @"\"));
                }
            foreach (string lib in roots) {
                var dir = Folder(Path.Combine(lib, "steamapps", "common", "EscapeTheBackrooms"));
                if (dir != null)
                    return dir;
            }
        } catch {
        }
        return null;
    }
    public static bool Running() {
        foreach (var name in new[] { "Backrooms-Win64-Shipping", "Backrooms" }) {
            var ps = Process.GetProcessesByName(name);
            foreach (var p in ps)
                p.Dispose();
            if (ps.Length > 0)
                return true;
        }
        return false;
    }
    static void Guard(string folder) {
        if (folder == null)
            throw new Exception(Ui.T("请先选择游戏目录。", "Select the game directory first."));
        if (Running())
            throw new Exception(Ui.T("请先退出游戏。", "Close the game first."));
        for (var d = new DirectoryInfo(folder); d != null && d.Parent != null; d = d.Parent)
            if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new Exception(
                    Ui.T("请使用真实目录，避免通过链接安装。", "Use the game directory without links."));
    }
    public static string Backup(string source, string dest) {
        if (!Directory.Exists(source))
            return null;
        Guard(source);
        var files = Directory.GetFiles(source, "*.sav");
        if (files.Length == 0)
            return null;
        var dir = Path.Combine(dest, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" +
                                         Guid.NewGuid().ToString("N").Substring(0, 6));
        Directory.CreateDirectory(dir);
        foreach (var f in files) {
            if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0)
                throw new Exception(Ui.T("存档目录包含链接，已停止。", "The save directory contains a link."));
            var copy = Path.Combine(dir, Path.GetFileName(f));
            File.Copy(f, copy);
            if (!Present(copy, Hash(f)))
                throw new IOException(Ui.T("未能核对存档备份。", "Save backup verification failed."));
        }
        return dir;
    }
    const string LoaderHash = "4C514943690CFA9667734E432E418D089885C593E6761F29459B25E0607270B9";
    const string PickerHash = "B92D1E9BE28F2F502E3A19ED235970C2EA38352C9B7AFD44D577AAABDEB4BC24";
    const string First = "1A0E32196D6088FEB6C545C7C273DD944DCF32486074275D6418675BB2F2103D";
    const string Original = "96DB0B296588CBA2EDA98E0FF58BB6297061EDFA34C377E9C3CE886F44AF4EE0";
    static string Hash(string path) {
        using (var stream = File.OpenRead(path)) using (var sha = SHA256.Create()) return BitConverter
            .ToString(sha.ComputeHash(stream))
            .Replace("-", "");
    }
    static bool Present(string path, string hash) {
        if (!File.Exists(path))
            return false;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || Hash(path) != hash)
            throw new IOException(Ui.T("已存在其他版本的 ", "A different file already exists. Kept ") +
                                  Path.GetFileName(path) + Ui.T("，未覆盖。", "."));
        return true;
    }
    // Migrate only artifacts installed by the earlier CDPW release. No loaders
    // are used at runtime. Unknown files are never replaced.
    internal const string RouteFile = "CDPW_Routes_P.pak";
    internal const string Expected = "E357E27947340D988863D77399B4E803C2BBC82328EF30AE5DF7D40BF6152803";
    internal volatile bool Ready, Waiting, Newer;
    internal string Note;
    internal string GameExe;
    internal static List<string> Legacy(string folder) {
        var result = new List<string>();
        foreach (var leaf in new[] { Loader, Picker, Picker + ".disabled" }) {
            string path = Path.Combine(folder, leaf);
            if (!File.Exists(path))
                continue;
            string hash = Hash(path);
            if (leaf == Loader ? hash != LoaderHash : hash != PickerHash && hash != First && hash != Original)
                throw new IOException(
                    Ui.T("检测到其他版本的选关文件，已保留原文件。", "Unrecognized level files were left intact."));
            if (Present(path, hash))
                result.Add(path);
        }
        return result;
    }
    internal static void Install(string paks, string legacyDir, string saves, string backups) {
        Guard(paks);
        Guard(legacyDir);
        Guard(backups);
        var files = Legacy(legacyDir);
        var dest = Path.Combine(paks, RouteFile);
        bool exists = Present(dest, Expected);
        if (exists && files.Count == 0)
            return;
        byte[] data = RoutePackage.Make(Path.Combine(paks, "EscapeTheBackrooms-WindowsNoEditor.pak"));
        if (RoutePackage.Digest(data) != Expected)
            throw new IOException(Ui.T("未能核对选关组件。", "Level package verification failed."));
        Backup(saves, backups);
        string bak = Path.Combine(backups, "Previous-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" +
                                               Guid.NewGuid().ToString("N").Substring(0, 6));
        if (files.Count != 0)
            Directory.CreateDirectory(bak);
        var copies = new Dictionary<string, string>();
        foreach (string file in files) {
            string target = Path.Combine(bak, Path.GetFileName(file) + ".bak");
            File.Copy(file, target);
            if (!Present(target, Hash(file)))
                throw new IOException(Ui.T("未能备份旧组件。", "Could not back up the previous package."));
            copies[file] = target;
        }
        string temp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var removed = new List<string>();
        bool added = false;
        try {
            if (!exists) {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                    stream.Write(data, 0, data.Length);
                if (!Present(temp, Expected))
                    throw new IOException(Ui.T("组件写入失败。", "Could not write the level package."));
            }
            Guard(paks);
            if (!Legacy(legacyDir).SequenceEqual(files))
                throw new IOException(Ui.T("文件已变化，请重试。", "Files changed. Please retry."));
            foreach (string file in files) {
                Guard(legacyDir);
                if (!Present(file, Hash(copies[file])))
                    throw new IOException(Ui.T("旧组件已变化。", "Previous package changed."));
                File.Delete(file);
                removed.Add(file);
            }
            if (!exists) {
                Guard(paks);
                File.Move(temp, dest);
                added = true;
            }
            if (!Present(dest, Expected) || Legacy(legacyDir).Count != 0)
                throw new IOException(Ui.T("未能确认更新。", "Could not verify the installation."));
        } catch {
            if (added && !Running() && Present(dest, Expected))
                File.Delete(dest);
            foreach (var old in removed)
                if (!File.Exists(old))
                    File.Copy(copies[old], old);
            throw;
        } finally {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }
    internal void Sync() {
        if (Waiting && Running())
            return;
        Waiting = Ready = false;
        var folder = Locate();
        if (folder == null) {
            Note = Ui.T("未找到游戏目录", "Game directory not found");
            return;
        }
        string paks = Path.GetDirectoryName(folder);
        var root = new DirectoryInfo(paks).Parent.Parent.FullName;
        GameExe = Path.Combine(root, "Binaries", "Win64", "Backrooms-Win64-Shipping.exe");
        Newer = GameVersion.Newer(GameExe);
        if (Hash(GameExe) != Eight.version) {
            Note = Ui.T("此版本暂不可用", "This game build is unsupported");
            return;
        }
        if (!Present(Path.Combine(paks, RouteFile), Expected) || Legacy(folder).Count != 0) {
            if (Running()) {
                Waiting = true;
                Note = Ui.T("首次使用选关需重启游戏", "Restart the game to enable level selection");
                return;
            }
            Install(paks, folder, Saves, Backups);
        }
        Ready = true;
        Note = Ui.T("房主按 = 选关", "Host can press = to select a level");
    }
}

// Standalone route commands for the three 1.6.0 controllers. Only the user's
// unmodified local game supplies cooked objects. No game or mod files in the EXE.
static class RoutePackage {
    internal const string Channel = "CDPWRoutes";
    public static string Level(string id) {
        string level = Routes.Find(id) [2].Replace(' ', '_');
        Require(level.Length > 0 && level.All(c => char.IsLetterOrDigit(c) || c == '_'));
        return level;
    }
    static void Require(bool ok) {
        if (!ok)
            throw new InvalidDataException(
                Ui.T("游戏资源不匹配，请使用 1.6.0 (5424)。", "Expected game data for 1.6.0 (5424)."));
    }
    static byte[] Hash(byte[] bytes) { using (var s = SHA1.Create()) return s.ComputeHash(bytes); }
    internal static string Digest(byte[] bytes) {
        using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(bytes)).Replace("-", "");
    }
    static int I(byte[] b, int pos) { return BitConverter.ToInt32(b, pos); }
    static void Set(byte[] b, int pos, int n) { Buffer.BlockCopy(BitConverter.GetBytes(n), 0, b, pos, 4); }
    static void Add(byte[] b, int pos, int n) { Set(b, pos, checked(I(b, pos) + n)); }
    static void Str(BinaryWriter w, string text) {
        var b = System.Text.Encoding.ASCII.GetBytes(text);
        w.Write(b.Length + 1);
        w.Write(b);
        w.Write((byte)0);
    }
    static byte[] Read(BinaryReader r, long start, string expected) {
        var s = r.BaseStream;
        s.Position = start + 8;
        long packed = r.ReadInt64(), size = r.ReadInt64();
        Require(size > 0 && size < 262144 && packed > 0 && packed < 262144 && r.ReadInt32() == 1);
        var sha1 = r.ReadBytes(20);
        int count = r.ReadInt32();
        Require(count >= 1 && count <= 4);
        long[] from = new long[count], to = new long[count];
        for (int i = 0; i < count; i++) {
            from[i] = r.ReadInt64();
            to[i] = r.ReadInt64();
            Require(from[i] >= 53 + 16 * count && to[i] > from[i] + 6 && to[i] - from[i] <= packed);
        }
        Require(r.ReadByte() == 0);
        var raw = new byte[(int)size];
        int offset = 0;
        for (int i = 0; i < count; i++) {
            s.Position = start + from[i];
            byte[] z = r.ReadBytes((int)(to[i] - from[i]));
            Require(z.Length == to[i] - from[i] && z[0] == 0x78);
            if (count == 1)
                Require(Hash(z).SequenceEqual(sha1));
            using (var block = new MemoryStream(z, 2, z.Length - 6, false)) using (
                var def = new System.IO.Compression.DeflateStream(
                    block, System.IO.Compression.CompressionMode.Decompress)) {
                int n;
                while (offset < raw.Length && (n = def.Read(raw, offset, raw.Length - offset)) > 0)
                    offset += n;
                Require(def.ReadByte() == -1);
            }
        }
        Require(offset == raw.Length && Digest(raw) == expected);
        return raw;
    }
    // A Kismet branch counts decoded bytecode bytes. A function index is four
    // bytes on disk and an eight-byte pointer in the Win64 running script.
    sealed class Code {
        readonly MemoryStream buf = new MemoryStream();
        readonly BinaryWriter w;
        int refs;
        internal int Pc {
            get { return (int)buf.Length + 4 * refs; }
        }
        internal Code() { w = new BinaryWriter(buf); }
        void Byte(byte token) { w.Write(token); }
        void Call(int fn) {
            Require(fn < 0);
            Byte(0x68);
            w.Write(fn);
            refs++;
        }
        void Literal(string text) {
            Byte(0x1F);
            w.Write(System.Text.Encoding.ASCII.GetBytes(text));
            Byte(0);
        }
        void Slot(int fn, string name) {
            Call(fn);
            Literal(Channel + "/" + name);
            Byte(0x25);
            Byte(0x16);
        }
        int IfFalse() {
            Byte(0x07);
            int p = (int)buf.Length;
            w.Write(0);
            return p;
        }
        void Here(int p) {
            long end = buf.Position;
            buf.Position = p;
            w.Write(Pc);
            buf.Position = end;
        }
        void Return() {
            Byte(0x04);
            Byte(0x0B);
        }
        internal byte[] Build(int server, int exists, int consume, int command) {
            // The original Settings event is untouched unless our short-lived request
            // is armed. The server only accepts these constant destinations, once.
            int normal = IfFalse();
            Slot(exists, "active");
            int reject = IfFalse();
            Call(server);
            Byte(0x17);
            Byte(0x16);
            var failures = new List<int>();
            foreach (var row in Routes.rows.Where(x => x[2] != "")) {
                string map = Level(row[0]);
                int next = IfFalse();
                Slot(exists, map);
                failures.Add(IfFalse());
                Slot(consume, map);
                Call(command);
                Byte(0x17);
                Literal("servertravel /Game/Maps/" + map + "?listen");
                Byte(0x2A);
                Byte(0x16);
                Return();
                Here(next);
            }
            Here(reject);
            foreach (int pos in failures)
                Here(pos);
            Return();
            Here(normal);
            return buf.ToArray();
        }
    }
    static void Edit(ref byte[] header, ref byte[] exports) {
        byte[] a = header, d = exports;
        int n = I(a, 41), namesAt = I(a, 45), ec = I(a, 57), eo = I(a, 61), ic = I(a, 65), io = I(a, 69),
            deps = I(a, 189);
        Require(a.Length == I(a, 24) && namesAt == 193 && I(a, 117) == n && I(a, 169) == a.Length + d.Length - 4);
        Require(eo == io + 28 * ic && I(a, 73) == eo + 104 * ec && deps + I(a, 185) * 4 == a.Length);
        var names = new List<string>();
        var imports = new List<string>();
        int p = namesAt;
        while (names.Count < n) {
            int len = I(a, p);
            Require(len > 0);
            names.Add(System.Text.Encoding.ASCII.GetString(a, p + 4, len - 1));
            p += len + 8;
        }
        Require(p == io);
        for (int i = 0; i < ic; i++)
            imports.Add(names[I(a, io + i * 28 + 20)]);
        int function = 0;
        for (int i = 0; i < ec; i++) {
            int q = eo + i * 104;
            if (names[I(a, q + 16)] == "InpActEvt_Settings_K2Node_InputActionEvent") {
                Require(function == 0);
                function = q;
            }
        }
        Require(function != 0 && I(a, function + 28) == 143);
        int at = I(a, function + 36) - a.Length;
        Require(I(d, at + 75) == 36 && I(d, at + 79) == 48 && d[at + 83] == 0x64 && d[at + 130] == 0x53);
        var extraNames = new MemoryStream();
        var extraImports = new MemoryStream();
        var nw = new BinaryWriter(extraNames);
        var iw = new BinaryWriter(extraImports);
        // Serialized UE4 FNames include two 16-bit case hashes.
        string[] add = { "DoesSaveGameExist", "DeleteGameInSlot", "ExecuteConsoleCommand" };
        uint[] nameHashes = { 0x8FED604C, 0xD46812F4, 0xEFB4782D };
        for (int i = 0; i < add.Length; i++) {
            if (imports.Contains(add[i]))
                continue;
            Require(!names.Contains(add[i]));
            Str(nw, add[i]);
            nw.Write(nameHashes[i]);
            iw.Write((long)names.IndexOf("/Script/CoreUObject"));
            iw.Write((long)names.IndexOf("Function"));
            int outer = imports.IndexOf(i == 2 ? "KismetSystemLibrary" : "GameplayStatics");
            Require(outer >= 0);
            iw.Write(-outer - 1);
            iw.Write((long)names.Count);
            names.Add(add[i]);
            imports.Add(add[i]);
        }
        int[] refs = new[] { "IsServer", add[0], add[1], add[2] }.Select(k => -1 - imports.IndexOf(k)).ToArray();
        var code = new Code();
        byte[] insert = code.Build(refs[0], refs[1], refs[2], refs[3]);
        Add(d, at + 75, code.Pc);
        Add(d, at + 79, insert.Length);
        exports = d.Take(at + 83).Concat(insert).Concat(d.Skip(at + 83)).ToArray();
        int namesSize = (int)extraNames.Length, meta = namesSize + (int)extraImports.Length,
            total = meta + refs.Length * 4;
        int dep = I(a, function + 84), depEnd = dep + I(a, function + 88) + I(a, function + 92);
        int here = deps + depEnd * 4;
        Add(a, function + 92, refs.Length);
        for (int i = 0; i < ec; i++) {
            int q = eo + i * 104;
            int off = I(a, q + 36) - a.Length;
            Add(a, q + 36, total + (off > at ? insert.Length : 0));
            if (q == function)
                Add(a, q + 28, insert.Length);
            if (I(a, q + 84) >= depEnd)
                Add(a, q + 84, refs.Length);
        }
        Add(a, 24, total);
        Set(a, 41, names.Count);
        Set(a, 117, names.Count);
        Add(a, 61, meta);
        Set(a, 65, imports.Count);
        Add(a, 69, namesSize);
        Add(a, 73, meta);
        Add(a, 165, meta);
        Add(a, 169, total + insert.Length);
        Add(a, 185, refs.Length);
        Add(a, 189, meta);
        using (var b = new MemoryStream()) {
            var w = new BinaryWriter(b);
            w.Write(a, 0, io);
            w.Write(extraNames.ToArray());
            w.Write(a, io, eo - io);
            w.Write(extraImports.ToArray());
            w.Write(a, eo, here - eo);
            foreach (int r in refs)
                w.Write(r);
            w.Write(a, here, a.Length - here);
            header = b.ToArray();
        }
        Require(header.Length == I(header, 24) && I(header, 169) == header.Length + exports.Length - 4);
    }
    static void Entry(BinaryWriter w, long pos, byte[] data) {
        w.Write(pos);
        w.Write((long)data.Length);
        w.Write((long)data.Length);
        w.Write(0);
        w.Write(Hash(data));
        w.Write((byte)0);
        w.Write(0);
    }
    static void Controller(BinaryReader source, BinaryWriter pak, BinaryWriter index, string name, long ax,
                           string ah, long dx, string dh) {
        byte[] a = Read(source, ax, ah), d = Read(source, dx, dh);
        Edit(ref a, ref d);
        foreach (bool asset in new[] { true, false }) {
            byte[] bytes = asset ? a : d;
            Str(index, "EscapeTheBackrooms/Content/" + name + (asset ? ".uasset" : ".uexp"));
            Entry(index, pak.BaseStream.Position, bytes);
            Entry(pak, 0, bytes);
            pak.Write(bytes);
        }
    }
    internal static byte[] Make(string original) {
        using (var source = new BinaryReader(new FileStream(
                   original, FileMode.Open, FileAccess.Read,
                   FileShare.Read))) using (var pak =
                                                new BinaryWriter(
                                                    new MemoryStream())) using (var index =
                                                                                    new BinaryWriter(
                                                                                        new MemoryStream())) {
            Str(index, "../../../");
            index.Write(6);
            Controller(source, pak, index, "Multiplayer/Lobby_PlayerController", 21199970304,
                       "517F7D4DE533C997E6E300A7E98341EA90A9685874065B54C2F23025AB357D20", 21199977655,
                       "099E7DAC3EA985B5105198956E7A99F33C556CD92AEEF9E7A02323B59A5A3671");
            Controller(source, pak, index, "Multiplayer/MP_PlayerController", 21199996928,
                       "7B904E516033A9C12C6ADC074EA53159FD4A54BDAB337C82174BADD89628E6EB", 21200009543,
                       "A63D502A221C52E9DB109E80420F09B66DE8430D65002DF238D451C8032284F9");
            Controller(source, pak, index, "NebulaLobbyUI/Blueprints/Lobby_PlayerController_Nebula", 21277188096,
                       "6A1DAA5DA91E0BD30821A8190961D6420CD7D9806ED67EF0AE54A398EA613793", 21277197857,
                       "6AF4883EA57DC18D6F70318B68088D5F05EEEF06EBAEA8AD155B2B3540A43609");
            byte[] idx = ((MemoryStream)index.BaseStream).ToArray();
            long start = pak.BaseStream.Position;
            pak.Write(idx);
            pak.Write(new byte[17]);
            pak.Write(0x5A6F12E1);
            pak.Write(8);
            pak.Write(start);
            pak.Write((long)idx.Length);
            pak.Write(Hash(idx));
            pak.Write(new byte[160]);
            return ((MemoryStream)pak.BaseStream).ToArray();
        }
    }
}

sealed class Travel : NativeWindow, IDisposable {
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint code);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, uint message, IntPtr w, IntPtr l);
    const int Equal = 0xBB;
    readonly TravelTree tree = new TravelTree();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 150 };
    readonly RouteFiles files;
    IntPtr game;
    bool registered, held, disposed, warmed;
    internal bool Sending { get; private set; }
    internal bool Visible {
        get { return tree.Visible; }
    }
    internal Action Finished;
    internal Travel(RouteFiles f) {
        files = f;
        CreateHandle(new CreateParams { Parent = (IntPtr)(-3), Caption = "CDPW" });
        tree.Travel = Go;
        tree.KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Escape) {
                e.SuppressKeyPress = true;
                CloseMap(true);
            } else if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                tree.Choose("ok");
            }
        };
        tree.FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                CloseMap(true);
            }
        };
        timer.Tick += delegate {
            Update();
        };
    }
    internal void Start() { timer.Start(); }
    static bool IsGame(IntPtr h) {
        int pid;
        return h != IntPtr.Zero && GetWindowThreadProcessId(h, out pid) != 0 && pid > 0 &&
               pid == Eight.VerifiedPid && !IsIconic(h);
    }
    bool Position() {
        Rectangle r;
        Point origin = Point.Empty;
        if (!IsGame(game) || !GetClientRect(game, out r) || !ClientToScreen(game, ref origin) || r.Width < 800 ||
            r.Height < 480)
            return false;
        double scale = Math.Min((r.Width - 16) / 1420.0, (r.Height - 16) / 864.0);
        int w = (int)Math.Round(scale * 1420), h = (int)Math.Round(scale * 864);
        var rect = new Rectangle(origin.X + (r.Width - w) / 2, origin.Y + (r.Height - h) / 2, w, h);
        if (tree.Bounds != rect)
            tree.Bounds = rect;
        return true;
    }
    void Bind(bool want) {
        if (!want && registered) {
            UnregisterHotKey(Handle, 1);
            registered = false;
        }
        if (want && !registered)
            registered = RegisterHotKey(Handle, 1, 0x4000, Equal);
    }
    void Update() {
        var fg = GetForegroundWindow();
        bool inside = IsGame(fg) || (tree.Visible && fg == tree.Handle && IsGame(game));
        if (!Sending && tree.Visible && (!inside || !Position()))
            CloseMap(false);
        bool listen = inside && files.Ready;
        Bind(listen);
        if (listen && !warmed) {
            warmed = true;
            Task.Run(() => {
                foreach (var row in Routes.rows.Where(x => x[2] != "").Take(19))
                    Routes.Scene(row);
            });
        }
        bool key = listen && !registered && GetAsyncKeyState(Equal) < 0;
        if (key && !held && !Sending && GetAsyncKeyState(17) >= 0 && GetAsyncKeyState(18) >= 0 &&
            GetAsyncKeyState(16) >= 0)
            ShowOrClose();
        held = key;
        int interval = tree.Visible || listen && !registered ? 25
                       : inside                              ? 65
                       : Eight.VerifiedPid == 0              ? 400
                                                             : 120;
        if (timer.Interval != interval)
            timer.Interval = interval;
    }
    protected override void WndProc(ref Message msg) {
        if (msg.Msg == 0x312 && msg.WParam == (IntPtr)1) {
            ShowOrClose();
            return;
        }
        base.WndProc(ref msg);
    }
    void ShowOrClose() {
        if (disposed || Sending || !files.Ready)
            return;
        if (tree.Visible) {
            CloseMap(true);
            return;
        }
        game = GetForegroundWindow();
        if (!Position())
            return;
        try {
            using (var p = Process.GetProcessById(
                       Eight.VerifiedPid)) if (!string.Equals(p.MainModule.FileName, files.GameExe,
                                                              StringComparison.OrdinalIgnoreCase)) return;
        } catch {
            return;
        }
        if (GetForegroundWindow() != game)
            return;
        tree.ResetSelection();
        ShowTree();
    }
    void ShowTree() {
        if (!Position())
            return;
        tree.Show();
        tree.Activate();
        SetForegroundWindow(tree.Handle);
    }
    void CloseMap(bool restore) {
        if (Sending || !tree.Visible)
            return;
        bool ours = GetForegroundWindow() == tree.Handle;
        tree.Hide();
        tree.ResetSelection();
        if (restore && ours && IsGame(game))
            SetForegroundWindow(game);
    }
    static readonly byte[] Stamp = System.Text.Encoding.ASCII.GetBytes("CDPW.ROUTE.5424");
    static void Clean(string name) {
        if (!File.Exists(name))
            return;
        var file = new FileInfo(name);
        if ((file.Attributes & FileAttributes.ReparsePoint) != 0 || file.Length != Stamp.Length ||
            !File.ReadAllBytes(name).SequenceEqual(Stamp))
            throw new IOException(Ui.T("请求文件已占用", "Request file in use"));
        File.Delete(name);
    }
    static FileStream Marker(string path, bool temporary) {
        var s = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete,
                               4096, temporary ? FileOptions.DeleteOnClose : FileOptions.None);
        try {
            s.Write(Stamp, 0, Stamp.Length);
            s.Flush();
            return s;
        } catch {
            s.Dispose();
            throw;
        }
    }
    static void ClearChannel(string dir) {
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
            throw new IOException();
        Clean(Path.Combine(dir, "active.sav"));
        foreach (var row in Routes.rows.Where(r => r[2] != ""))
            Clean(Path.Combine(dir, RoutePackage.Level(row[0]) + ".sav"));
    }
    async Task<bool> Request(string id) {
        string dir = Path.Combine(RouteFiles.Saves, RoutePackage.Channel);
        ClearChannel(dir);
        string level = Path.Combine(dir, RoutePackage.Level(id) + ".sav");
        using (Marker(level, false)) {
        }
        try {
            using (Marker(Path.Combine(dir, "active.sav"), true)) {
                if (!IsGame(game) || GetForegroundWindow() != game || GetAsyncKeyState(27) < 0)
                    return false;
                // Only the verified game's own window receives this mapped action.
                if (!PostMessage(game, 0x100, (IntPtr)27, (IntPtr)0x10001))
                    return false;
                await Task.Delay(75);
                if (IsGame(game))
                    PostMessage(game, 0x101, (IntPtr)27, new IntPtr(unchecked((int)0xC0010001)));
                for (int i = 0; i < 48; i++) {
                    if (!File.Exists(level))
                        return true;
                    if (!IsGame(game))
                        break;
                    await Task.Delay(50);
                }
                return false;
            }
        } finally {
            Clean(level);
        }
    }
    async void Go(string id) {
        if (disposed || Sending || !tree.Visible || !IsGame(game) || GetForegroundWindow() != tree.Handle)
            return;
        Sending = tree.Busy = true;
        tree.Refresh();
        string error = "";
        try {
            SetForegroundWindow(game);
            tree.Hide();
            await Task.Delay(150);
            if (!await Request(id))
                error = Ui.T("房主进入大厅或关卡后再试", "Try again as host in a lobby or level.");
        } catch {
            error = Ui.T("未能发送请求，请检查游戏和存档目录", "Check the game and save directories.");
        } finally {
            Sending = tree.Busy = false;
            if (!disposed && error != "" && IsGame(game) && GetForegroundWindow() == game) {
                tree.Message = error;
                ShowTree();
            } else
                tree.ResetSelection();
            if (Finished != null)
                Finished();
        }
    }
    public void Dispose() {
        if (disposed)
            return;
        disposed = true;
        timer.Stop();
        timer.Dispose();
        Bind(false);
        tree.Dispose();
        DestroyHandle();
    }
}

class TravelTree : Form {
    // Coordinates are logical pixels, scaled together with the game.

    static readonly string[] chapters = { "LEVEL 0", "LEVEL FUN", "LEVEL 7", "LEVEL 3999", "ENDINGS" };
    static readonly string[] trunk = { "0 1 hub 2 3 4 5 boil 2b", "fun 37 run end 94 king 6",
                                       "7 8 manila water court 8b 9 base 10",
                                       "3999 pair snack dash 188 pool park plus 52 55",
                                       "a bunker 421 garden grass b" };
    internal static readonly Dictionary<string, string> via = new Dictionary<string, string> {
        { "1", "0" },        { "boil", "5" },     { "2b", "5" },      { "manila", "8" },  { "water", "8" },
        { "court", "8" },    { "8b", "8" },       { "pair", "3999" }, { "park", "pool" }, { "55", "52" },
        { "a", "52" },       { "garden", "421" }, { "b", "grass" },   { "c", "stairs" },  { "d", "kitty" },
        { "final", "3999" }, { "winter", "plus" }
    };
    internal static string Target(string id) { return via.ContainsKey(id) ? via[id] : id; }
    internal static string Title(string id) { return Routes.Find(id)[1]; }
    internal string Pick;
    internal string Message = "";
    internal bool Busy;
    internal Action<string> Travel;

    string hover = "", down = "";
    readonly Dictionary<string, Rectangle> boxes = new Dictionary<string, Rectangle>();
    readonly List<Tuple<string, string>> links = new List<Tuple<string, string>>();
    readonly Dictionary<string, string> parent = new Dictionary<string, string>();
    static Color ink = Color.FromArgb(46, 43, 33), paper = Color.FromArgb(238, 231, 206),
                 gold = Color.FromArgb(248, 197, 67), muted = Color.FromArgb(110, 100, 74);

    internal TravelTree() {

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = ink;
        AutoScaleMode = AutoScaleMode.None;
        Text = Ui.T("层级路线图  ·  CDPW", "Level routes  ·  CDPW");
        MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(W, H);
        Build();
    }
    protected override CreateParams CreateParams {
        get {
            var p = base.CreateParams;
            p.ExStyle |= 0x80;
            return p;
        }
    }
    // Scene artwork is created on demand, once per visible level.
    static void Fill(Graphics g, Color c, Rectangle r) { using (var b = new SolidBrush(c)) g.FillRectangle(b, r); }

    // One continuous spine. Only a real fork or a merge leaves the centre lane.
    const int W = 1420, H = 864, MapTop = 14, MapBottom = 798, MapLeft = 304;
    const int View = MapBottom - MapTop, Row = 56, CardHeight = 42, Inset = (Row - CardHeight) / 2;
    const int Step = 41, Middle = 817, SpineWidth = 342;
    readonly string[] index = Routes.rows.Where(x => x[2] != "").Select(x => x[0]).ToArray();
    readonly int[] starts = new int[trunk.Length];
    readonly Scenery scenery = new Scenery();
    int scroll, listScroll, drag, grip, HeightMap;
    readonly Dictionary<string, string> refId = new Dictionary<string, string>();
    readonly Rectangle confirm = new Rectangle(1012, 804, 385, 45);
    readonly Rectangle dir = new Rectangle(14, 72, 271, Step * 19);
    readonly Rectangle board = new Rectangle(MapLeft + 9, MapTop, W - MapLeft - 32, View);
    readonly HashSet<string> path = new HashSet<string>(), walk = new HashSet<string>();
    string landing;
    static Rectangle Lane(int col, int line) {
        int y = MapTop + Inset + line * Row;
        if (col == 1)
            return new Rectangle(Middle - SpineWidth / 2, y, SpineWidth, CardHeight);
        return col == 0 ? new Rectangle(325, y, 265, CardHeight) : new Rectangle(1106, y, 284, CardHeight);
    }
    void Place(string key, int col, int line, string from) {
        boxes.Add(key, Lane(col, line));
        refId.Add(key, key.Split(':')[0]);
        if (from != null) {
            links.Add(Tuple.Create(from, key));
            parent.Add(key, from);
        }
    }
    void Build() {
        int i = 0;
        string previous = null;
        for (int group = 0; group < trunk.Length; group++) {
            starts[group] = i;
            foreach (string key in trunk[group].Split(' ')) {
                Place(key, 1, i++, previous);
                previous = key;
            }
        }
        Branch("1", 2, 0, "stairs", "c");
        Branch("fun", 2, 0, "party");
        Branch("6", 2, 0, "kitty", "d");
        Branch("3999", 2, 0, "final");
        Branch("plus", 2, 0, "winter", "b25");
        links.Add(Tuple.Create("party", "37"));
        links.Add(Tuple.Create("b25", "52"));
        Branch("a", 0, 1, "1:back", "stairs:back", "c:back");
        Branch("a", 2, 1, "6:back", "kitty:back", "d:back");
        Place("3999:back", 1, i++, "b");
        Place("final:back", 1, i++, "3999:back");
        links.Add(Tuple.Create("c:back", "3999:back"));
        links.Add(Tuple.Create("d:back", "3999:back"));
        HeightMap = i * Row;
    }
    void Branch(string from, int col, int offset, params string[] steps) {
        int line = (boxes[from].Y - MapTop - Inset) / Row + offset;
        foreach (string key in steps) {
            Place(key, col, line++, from);
            from = key;
        }
    }
    void Trace() {
        path.Clear();
        walk.Clear();
        landing = null;
        if (Pick == null)
            return;
        string goal = Target(refId[Pick]);
        for (string node = Pick; node != null && path.Add(node);
             node = parent.ContainsKey(node) ? parent[node] : null) {
            if (refId[node] == goal) {
                landing = node;
                break;
            }
            walk.Add(node);
        }
        // The shortcut back to LEVEL 1 re-enters from LEVEL 0, outside this
        // particular branch. Do not mark the other endings as walking directions.
        if (landing == null) {
            walk.Clear();
            path.Clear();
            path.Add(Pick);
            landing = goal;
        }
    }
    internal void ResetSelection() {
        Pick = null;
        Trace();
        Message = "";
        hover = down = "";
        Busy = false;
        drag = 0;
        Invalidate();
    }

    int Limit(bool left) { return Math.Max(0, left ? index.Length * Step - dir.Height : HeightMap - View); }
    void MoveBy(bool left, int change) {
        if (Busy)
            return;
        int n = Math.Min(Limit(left), Math.Max(0, (left ? listScroll : scroll) + change));
        if (n == (left ? listScroll : scroll))
            return;
        if (left)
            listScroll = n;
        else
            scroll = n;
        down = hover = "";
        Invalidate();
    }
    Rectangle Bar(bool left) {
        var r = left ? dir : board;
        int h = r.Height * r.Height / (Limit(left) + r.Height);
        return new Rectangle(
            r.Right + 2, r.Top + (r.Height - h) * (left ? listScroll : scroll) / Math.Max(1, Limit(left)), 10, h);
    }
    Point Logical(Point p) { return new Point(p.X * W / ClientSize.Width, p.Y * H / ClientSize.Height); }
    string Hit(Point p) {
        if (confirm.Contains(p))
            return "ok";
        if (dir.Contains(p)) {
            int i = (p.Y - dir.Top + listScroll) / Step;
            return i < index.Length ? "#" + index[i] : "";
        }
        if (board.Contains(p)) {
            p.Y += scroll;
            foreach (var kv in boxes)
                if (kv.Value.Contains(p))
                    return kv.Key;
        }
        return "";
    }
    protected override void OnMouseWheel(MouseEventArgs e) {
        bool left = Logical(e.Location).X < MapLeft;
        MoveBy(left, -e.Delta * (left ? Step : Row) / 60);
    }
    void Slide(Point p) {
        bool left = drag == 1;
        Rectangle r = left ? dir : board;
        MoveBy(left, (p.Y - grip - r.Y) * Limit(left) / Math.Max(1, r.Height - Bar(left).Height) -
                         (left ? listScroll : scroll));
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        var p = Logical(e.Location);
        if (drag != 0) {
            Slide(p);
            return;
        }
        string id = Hit(p);
        if (hover != id) {
            hover = id;
            Cursor = id == "" ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }
    protected override void OnMouseLeave(EventArgs e) {
        hover = "";
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        if (!Capture)
            drag = 0;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if (Busy || e.Button != MouseButtons.Left)
            return;
        var p = Logical(e.Location);
        foreach (bool left in new[] { true, false }) {
            var r = left ? dir : board;
            if (p.X >= r.Right - 3 && p.X <= r.Right + 17 && p.Y >= r.Y && p.Y <= r.Bottom) {
                var b = Bar(left);
                drag = left ? 1 : 2;
                grip = p.Y >= b.Top && p.Y < b.Bottom ? p.Y - b.Y : b.Height / 2;
                down = "";
                Capture = true;
                Slide(p);
                return;
            }
        }
        down = Hit(p);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        if (drag != 0) {
            drag = 0;
            Capture = false;
            return;
        }
        string key = down;
        down = "";
        if (e.Button == MouseButtons.Left && key != "" && key == Hit(Logical(e.Location)))
            Choose(key);
    }
    internal void Choose(string key) {
        if (Busy)
            return;
        if (key == "ok") {
            if (Pick != null && Travel != null)
                Travel(Target(refId[Pick]));
            return;
        }
        bool fromIndex = key.StartsWith("#");
        if (fromIndex)
            key = key.Substring(1);
        if (!boxes.ContainsKey(key))
            return;
        Pick = key;
        Message = "";
        Trace();
        int y = boxes[key].Y - MapTop - Inset;
        if (fromIndex) {
            if (y < scroll + Row || y + 2 * Row > scroll + View)
                MoveBy(false, y - scroll - 4 * Row);
        } else {
            int iy = Array.IndexOf(index, Target(refId[key])) * Step;
            if (iy < listScroll || iy + Step > listScroll + dir.Height)
                MoveBy(true, iy - listScroll - Step * 9);
            int first = walk.Count == 0 ? y : boxes[landing].Y - MapTop - Inset;
            if (first < scroll)
                MoveBy(false, first - scroll);
            else if (y + Row > scroll + View)
                MoveBy(false, y + Row - scroll - View);
        }
        Invalidate();
    }
    static readonly Color road = Color.FromArgb(67, 56, 31), branch = Color.FromArgb(105, 87, 52),
                          ochre = Color.FromArgb(164, 89, 3);
    static readonly Color plain = Color.FromArgb(255, 252, 238), trace = Color.FromArgb(255, 239, 192);
    static readonly Color lane = Color.FromArgb(229, 218, 181), rule = Color.FromArgb(195, 180, 136);
    void Link(Graphics g, string from, string to, bool active) {
        Rectangle a = boxes[from], b = boxes[to];
        bool manual = active && walk.Contains(to);
        bool vertical = a.X == b.X, left = b.X < a.X;
        int x = a.X + a.Width / 2, y = a.Y + a.Height / 2, xx = b.X + b.Width / 2, yy = b.Y + b.Height / 2;
        var points = new List<Point>();
        bool down = vertical;
        if (vertical) {
            yy = b.Top - 1;
            points.Add(new Point(x, a.Bottom));
        } else {
            xx = left ? b.Right + 1 : b.Left - 1;
            if (to == "3999:back" || from == "party" && to == "37") {
                points.Add(new Point(x, a.Bottom));
                points.Add(new Point(x, yy));
            } else {
                int exit = left ? a.Left : a.Right;
                points.Add(new Point(exit, y));
                if (y != yy) {
                    int bend = (exit + xx) / 2;
                    points.Add(new Point(bend, y));
                    points.Add(new Point(bend, yy));
                }
            }
        }
        points.Add(new Point(xx, yy));
        bool main = vertical && x == Middle;
        Color c = active ? ochre : main ? road : branch;
        using (var pen = new Pen(c, active ? 4 : main ? 3 : 2)) using (var brush = new SolidBrush(c)) {
            pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
            if (manual && !vertical)
                pen.DashPattern = new float[] { 2f, 1.2f };
            g.DrawLines(pen, points.ToArray());
            int d = left ? 10 : -10;
            int h = 9;
            var head = down ? new[] { new Point(xx, yy), new Point(xx - 6, yy - h), new Point(xx + 6, yy - h) }
                            : new[] { new Point(xx, yy), new Point(xx + d, yy - 6), new Point(xx + d, yy + 6) };
            g.FillPolygon(brush, head);
        }
        // Only an optional exit gets a caption, anchored to the arrow itself.
        string hint = Ui.Branch(Routes.Find(refId[to])[3]);
        if (!vertical && !left && a.Y == b.Y && hint.Length > 0) {
            int width = Math.Min(98, (Ui.Chinese ? (Small ? 22 : 17) : 11) * hint.Length + 10);
            var r = new Rectangle((a.Right + b.Left - width) / 2 - 3, y - 14, width, 28);
            Fill(g, paper, r);
            Label(g, hint, r, 17, active ? ochre : road, true, true);
        }
    }
    readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    readonly Dictionary<string, Font> labels = new Dictionary<string, Font>();
    readonly StringFormat near =
        new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Near,
                           Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
    readonly StringFormat middle =
        new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center,
                           Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        if (labels != null)
            labels.Clear();
        ClearCards();
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            foreach (var face in fonts.Values)
                face.Dispose();
            ClearCards();
            scenery.Dispose();
            fonts.Clear();
            labels.Clear();
            near.Dispose();
            middle.Dispose();
        }
        base.Dispose(disposing);
    }
    bool Small {
        get { return ClientSize.Width < 1150; }
    }
    void Label(Graphics g, string text, Rectangle r, int size, Color color, bool bold = false, bool center = false,
               string family = "Microsoft YaHei UI") {
        var sf = center ? middle : near;
        using (var b = new SolidBrush(color)) {
            int points = Small ? Math.Max(22, size) : size;
            if (Small && family == "Segoe UI") {
                family = "Bahnschrift Condensed";
                points = Math.Max(25, Math.Min(30, (int)Math.Ceiling(16.3 * W / ClientSize.Width)));
                r.Offset(0, points / 6);
            }
            string style = family + (bold ? "-b" : "-r");
            string key = style + points + "/" + r.Width + "/" + text;
            Font face;
            if (!labels.TryGetValue(key, out face)) {
                for (;; points--) {
                    string fontKey = style + points;
                    if (!fonts.TryGetValue(fontKey, out face))
                        fonts[fontKey] = face =
                            new Font(family, points, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                    if (points <= 15 || g.MeasureString(text, face).Width <= r.Width)
                        break;
                }
                labels[key] = face;
            }
            g.DrawString(text, face, b, r, sf);
        }
    }
    // Cache a neutral card at the actual device resolution. A scroll then moves
    // one composited image, including artwork, type and border. Highlights stay live.
    readonly Dictionary<string, Bitmap> cards = new Dictionary<string, Bitmap>();
    void ClearCards() {
        if (cards == null)
            return;
        foreach (var bitmap in cards.Values)
            bitmap.Dispose();
        cards.Clear();
        if (sheets != null)
            for (int i = 0; i < sheets.Length; i++)
                ReleaseSheet(i);
    }
    void DirectoryCard(Graphics g, Rectangle r, string[] row, bool selected, bool over) {
        if (selected || over) {
            DrawCard(g, r, row, selected, over, false, false, true);
            return;
        }
        float sx = ClientSize.Width / (float)W, sy = ClientSize.Height / (float)H;
        string key = row[0];
        int pad = (int)Math.Ceiling(Math.Max(sx, sy) * 2);
        Bitmap bitmap;
        if (!cards.TryGetValue(key, out bitmap)) {
            bitmap =
                new Bitmap((int)Math.Ceiling(r.Width * sx) + 2 * pad, (int)Math.Ceiling(r.Height * sy) + 2 * pad,
                           System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var surface = Graphics.FromImage(bitmap)) {
                surface.TextRenderingHint = g.TextRenderingHint;
                surface.SmoothingMode = g.SmoothingMode;
                surface.TranslateTransform(pad, pad);
                surface.ScaleTransform(sx, sy);
                DrawCard(surface, new Rectangle(0, 0, r.Width, r.Height), row, false, false, false, false, true,
                         false);
            }
            cards[key] = bitmap;
        }
        var state = g.Save();
        g.ResetTransform();
        g.DrawImageUnscaled(bitmap, (int)Math.Round(r.X * sx) - pad, (int)Math.Round(r.Y * sy) - pad);
        g.Restore(state);
    }

    void DrawCard(Graphics g, Rectangle r, string[] row, bool selected, bool over, bool traced, bool stop,
                  bool directory, bool revisit = false) {
        bool direct = row[2] != "", main = r.Width == SpineWidth;
        Color back = stop || selected && direct ? gold
                     : selected                 ? Color.FromArgb(255, 242, 196)
                     : over                     ? Color.FromArgb(255, 231, 160)
                     : traced                   ? trace
                                                : plain;
        Fill(g, back, r);
        string title = row[1];
        int art = directory ? 87 : main ? 101 : 79;
        if (title.Length > 12 && (directory || stop))
            art = directory ? 68 : main ? 77 : 52;
        if (Small && !main && (directory || stop) && title.Length > 13)
            art = directory ? 44 : 33;
        if (revisit)
            art = 55;
        if (!direct && !Small && main && Title(Target(row[0])).Length >= 13)
            art = 66;
        g.DrawImage(Routes.Scene(row), r.Right - art, r.Y, art, r.Height);
        Color outline = selected ? ink
                        : stop   ? ochre
                        : traced ? Color.FromArgb(178, 121, 32)
                        : main   ? Color.FromArgb(137, 122, 79)
                                 : Color.FromArgb(175, 159, 115);
        // A dashed card stays dashed on hover and selection. Keep its gaps
        // visible over the illustration, even when the artwork is dark.
        float weight = selected || stop ? 3f : directory ? 1f : 2f;
        if (!direct && !traced && !selected)
            outline = muted;
        using (var pen = new Pen(outline, weight)) {
            if (!direct) {
                using (var clear = new Pen(back, weight + 0.6f)) g.DrawRectangle(clear, r);
                pen.DashPattern = new[] { 9f / weight, 5f / weight };
            }
            g.DrawRectangle(pen, r);
        }
        int start = directory ? 10 : 13;
        if (stop) {
            var badge = new Rectangle(r.X + 7, r.Y + 6, Small || !Ui.Chinese ? 56 : 50, r.Height - 12);
            Fill(g, ink, badge);
            Label(g, Ui.T("落点", "Start"), badge, 17, gold, true, true);
            start = badge.Right - r.X + 5;
        }
        int tail = r.Width - art + art / 3 - start - 2;
        if (Small && !main && !directory && title.Length > 13)
            tail += 9;
        bool origin = !direct && !directory && !Small && (selected || over);
        if (revisit)
            title = Ui.T("回访  ", "Back to  ") + title;
        var nameRect = new Rectangle(r.X + start, r.Y, tail, origin ? 22 : r.Height);
        if (revisit && Small) {
            Label(g, Ui.T("回访", "Back"), new Rectangle(nameRect.X, nameRect.Y, 55, nameRect.Height), 17, ink,
                  true);
            nameRect.X += 55;
            nameRect.Width -= 55;
            title = row[1];
        }
        Label(g, title, nameRect, main ? 19 : 18, ink, true, false, "Segoe UI");
        if (origin) {
            string caption = Ui.T("从 ", "From ") + Title(Target(row[0])) + Ui.T(" 出发", "");
            Label(g, caption, new Rectangle(r.X + start, r.Y + 21, r.Width - start - art / 2, 20), 15, road);
        }
    }
    void Chapter(Graphics g, int number) {
        var spot = Lane(0, starts[number]);
        var tag = new Rectangle(spot.X, spot.Y + 4, Small ? 50 : 43, 32);
        Fill(g, ink, tag);
        Label(g, (number + 1).ToString("00"), tag, 18, gold, true, true, "Segoe UI");
        Label(g, chapters[number], new Rectangle(spot.X + 54, spot.Y, spot.Width - 54, spot.Height), 20, ink, true,
              false, "Segoe UI");
        Fill(g, rule, new Rectangle(spot.X, spot.Bottom + 4, spot.Width, 2));
    }
    // The art, arrows and unselected cards share a single device-pixel surface
    // per chapter. Scroll only moves surfaces. Only interactive highlights redraw.
    readonly Bitmap[] sheets = new Bitmap[trunk.Length];
    void ReleaseSheet(int chapter) {
        if (sheets[chapter] == null)
            return;
        sheets[chapter].Dispose();
        sheets[chapter] = null;
    }
    Bitmap PrintChapter(int i, int top, int end, int x0, int y0, float sx, float sy) {
        var bitmap = new Bitmap((int)Math.Ceiling(board.Right * sx) - x0, (int)Math.Round(end * sy) - y0,
                                System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bitmap)) {
            g.Clear(paper);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TranslateTransform(-x0, -y0);
            g.ScaleTransform(sx, sy);
            var spine = new Rectangle(Middle - SpineWidth / 2 - 17, top - 1, SpineWidth + 34, end - top + 2);
            Fill(g, lane, spine);
            scenery.Draw(g, i, top, end - top, board, spine);
            Chapter(g, i);
            foreach (var link in links) {
                var a = boxes[link.Item1];
                var b = boxes[link.Item2];
                if (Math.Max(a.Bottom, b.Bottom) >= top && Math.Min(a.Top, b.Top) <= end)
                    Link(g, link.Item1, link.Item2, false);
            }
            foreach (var kv in boxes) {
                if (kv.Value.Top < top || kv.Value.Top >= end)
                    continue;
                DrawCard(g, kv.Value, Routes.Find(refId[kv.Key]), false, false, false, false, false,
                         kv.Key == "1:back" || kv.Key == "6:back");
            }
        }
        return bitmap;
    }
    void PaintTree(Graphics g) {
        float sx = ClientSize.Width / (float)W, sy = ClientSize.Height / (float)H;
        int dx = (int)Math.Floor(board.Left * sx), dy = (int)Math.Round(scroll * sy);
        var save = g.Save();
        g.SetClip(board);
        g.ResetTransform();
        for (int i = 0; i < starts.Length; i++) {
            int top = MapTop + starts[i] * Row;
            int end = MapTop + (i + 1 == starts.Length ? HeightMap : starts[i + 1] * Row);
            if (top >= MapBottom + scroll || end <= MapTop + scroll) {
                // Keep the cache bounded at high resolutions.
                if (sx > 1.65f)
                    ReleaseSheet(i);
                continue;
            }
            int y0 = (int)Math.Round(top * sy);
            if (sheets[i] == null)
                sheets[i] = PrintChapter(i, top, end, dx, y0, sx, sy);
            g.DrawImageUnscaled(sheets[i], dx, y0 - dy);
        }
        g.TranslateTransform(0, -dy);
        g.ScaleTransform(sx, sy);
        if (path.Count > 1)
            foreach (var link in links)
                if (path.Contains(link.Item1) && path.Contains(link.Item2))
                    Link(g, link.Item1, link.Item2, true);
        foreach (var kv in boxes) {
            var r = kv.Value;
            if (r.Bottom < MapTop + scroll || r.Y > MapBottom + scroll)
                continue;
            bool stop = landing == kv.Key && kv.Key != Pick;
            bool selected = kv.Key == Pick, over = kv.Key == hover, traced = path.Contains(kv.Key);
            if (stop || selected || over || traced)
                DrawCard(g, r, Routes.Find(refId[kv.Key]), selected, over, traced, stop, false,
                         kv.Key == "1:back" || kv.Key == "6:back");
        }
        g.Restore(save);
    }
    void Confirm(Graphics g, string dest) {
        bool enabled = Pick != null && !Busy;
        Color face = !enabled ? Color.FromArgb(215, 205, 174) : hover == "ok" ? Color.LightGoldenrodYellow : gold;
        Fill(g, face, confirm);
        string action = Busy           ? Ui.T("跳转中…", "Warping…")
                        : dest == null ? Ui.T("确  定", "Confirm")
                                       : Ui.T("确认传送到  ", "Warp to  ") + Title(dest);
        Label(g, action, confirm, 21, enabled ? ink : Color.FromArgb(91, 83, 64), true, true);
        if (!String.IsNullOrEmpty(Message))
            Label(g, Message, new Rectangle(MapLeft + 18, confirm.Y, confirm.X - MapLeft - 36, confirm.Height), 18,
                  ink, true);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.ScaleTransform(ClientSize.Width / (float)W, ClientSize.Height / (float)H);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Fill(g, paper, new Rectangle(6, 6, MapLeft - 9, H - 12));
        Fill(g, paper, new Rectangle(MapLeft + 6, 6, W - MapLeft - 12, H - 12));
        Fill(g, gold, new Rectangle(13, 13, 279, 52));
        g.DrawImage(Routes.Scene(Routes.Find("0")), 146, 13, 146, 52);
        Label(g, Ui.T("传送点  〉〉", "Warp points  »"), new Rectangle(21, 13, 174, 52), 24, ink, true);
        string dest = Pick == null ? null : Target(refId[Pick]);
        var state = g.Save();
        g.SetClip(dir);
        for (int i = 0; i < index.Length; i++) {
            int y = dir.Top + i * Step - listScroll;
            if (y + Step < dir.Top || y >= dir.Bottom)
                continue;
            var row = Routes.Find(index[i]);
            DirectoryCard(g, new Rectangle(16, y + 2, 263, Step - 5), row, dest == index[i],
                          hover == "#" + index[i]);
        }
        g.Restore(state);
        PaintTree(g);
        foreach (bool left in new[] { true, false }) {
            var bar = Bar(left);
            var r = left ? dir : board;
            Fill(g, Color.FromArgb(212, 201, 166), new Rectangle(bar.X, r.Y, bar.Width, r.Height));
            Fill(g, muted, bar);
        }
        Confirm(g, dest);
    }
}

static class Routes {
    // ID | 标题 | 游戏地图名 | 分支标记 | 下一目的地 | 图标 | 色调
    internal const string Source = @"0|LEVEL 0|Level0||1|door|D19F32
1|LEVEL 1|||hub,stairs|car|768791
hub|LEVEL HUB|TheHub||2|door|796342
2|LEVEL 2|Pipes||3|pipes|AB7043
3|LEVEL 3|ElectricalStation||4|bolt|B94C21
4|LEVEL 4|Office||5|desk|849587
5|LEVEL 5|Hotel||boil|bell|A55D30
boil|LEVEL 5 · BOILER|||2b|pipes|B53318
2b|LEVEL 2 · II|||fun|ladder|B5883E
fun|LEVEL FUN|LevelFun||37,party|balloon|DC8F29
37|LEVEL 37|Poolrooms||run|pool|4AADB7
run|LEVEL !|LevelRun||end|cross|D92720
end|LEVEL END|TheEnd||94|tape|8F7039
94|LEVEL 94|Level94||king|house|78AA58
king|LEVEL 94 · CASTLE|AnimatedKingdom||6|castle|795B9F
6|LEVEL 6|LightsOut||7,kitty|lidar|255E63
7|LEVEL 7|OceanMap||8|sea|246981
8|LEVEL 8|CaveLevel||manila|cave|68503E
manila|LEVEL MANILA|||water|desk|997647
water|LEVEL 0.11|||court|pool|939154
court|LEVEL 188|||8b|windows|AC8147
8b|LEVEL 8 · II|||9|cave|574F4D
9|LEVEL 9|Level9||base|house|354578
base|LEVEL OUTPOST|AbandonedBase||10|cross|54887C
10|LEVEL 10|Level10||3999|mill|CEA750
3999|LEVEL 3999|Level3999||pair,final|arcade|633990
pair|LEVEL 0.2 / 0.1|||snack|bolt|948852
snack|LEVEL 6.1|Snackrooms||dash|desk|B0523B
dash|LEVEL !~!|LevelDash||188|bell|972035
188|LEVEL 188 · II|Level188 Expanded||pool|windows|506687
pool|LEVEL 37 · II|Poolrooms Expanded||park|pool|396A9D
park|LEVEL 37.2|||plus|sea|4194AA
plus|LEVEL FUN+|LevelFun Expanded||52,winter|balloon|AE457D
52|LEVEL 52|Level52||55|desk|927357
55|LEVEL 55.1|||a|camera|586468
a|ENDING A|||bunker,1,6|door|AE8538
bunker|LEVEL BUNKER|Bunker||421|door|707574
421|LEVEL 421|LP LevelPlasticMariana||garden|sea|BA5391
garden|LEVEL OVERGROWTH|||grass|ladder|759840
grass|LEVEL GRASSROOMS|Grassrooms Expanded||b|house|67863A
b|ENDING B|||3999|windows|776A5C
stairs|LEVEL 922|Level922|楼上刷卡|c|ladder|817761
c|ENDING C|||3999|house|A4B05D
kitty|LEVEL 974|Level974|刷卡|d|house|D97699
d|ENDING D|||3999|balloon|D86391
final|FINAL ESCAPE||集齐A–D||arcade|CA8F2F
party|LEVEL AFTERPARTY|L AfterParty|气球门|37|balloon|8D39AC
winter|LEVEL 298||跳井|b25|snow|739FBC
b25|LEVEL B25|L B25||52|sofa|BC823A";
    internal static readonly string[][] rows =
        Source.Replace("\r", "").Split('\n').Select(s => s.Split('|')).ToArray();
    static readonly Dictionary<string, string[]> byId =
        rows.ToDictionary(x => x[0], StringComparer.OrdinalIgnoreCase);
    internal static string[] Find(string id) { return byId[id]; }
    static readonly Dictionary<string, Lazy<Bitmap>> art =
        rows.ToDictionary(x => x[0], x => new Lazy<Bitmap>(() => PaintScene(x)));
    internal static Bitmap Scene(string[] r) { return art[r[0]].Value; }
    static Bitmap PaintScene(string[] r) {
        var b = new Bitmap(320, 112);
        var c = ColorTranslator.FromHtml("#" + r[6]);
        using (var g = Graphics.FromImage(b)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var grad = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 320, 112), c,
                                                                               Color.FromArgb(27, 24, 19), 90f))
                g.FillRectangle(grad, 0, 0, 320, 112);
            var k = Brushes.Black;
            var w = Brushes.Cornsilk;
            using (var light = new SolidBrush(Color.FromArgb(210, 255, 242, 180))) using (
                var shadow = new SolidBrush(Color.FromArgb(
                    150, 17, 16, 15))) using (var hue =
                                                  new SolidBrush(
                                                      c)) using (var line =
                                                                     new Pen(Color.FromArgb(80, 16, 14, 10), 2)) {
                Action<Brush, int, int, int, int> rect = (f, x, y, a, h) => g.FillRectangle(f, x, y, a, h);
                Action<Brush, int[]> poly = (f, a) => g.FillPolygon(
                    f, Enumerable.Range(0, a.Length / 2).Select(j => new Point(a[2 * j], a[2 * j + 1])).ToArray());
                string t = r[5];
                bool outside = "house castle mill sea snow".Split().Contains(t);
                if (!outside) {
                    poly(hue, new[] { 0, 0, 320, 0, 258, 38, 166, 38 });
                    poly(shadow, new[] { 0, 0, 320, 0, 258, 38, 166, 38 });
                    for (int x = -100; x < 500; x += 50)
                        g.DrawLine(line, x, 0, 210 + (x - 210) / 4, 40);
                    for (int j = 0; j < 4; j++)
                        rect(light, 150 + j * 13, 3 + j * 10, 98 - j * 21, 7 - j);
                    poly(hue, new[] { 0, 112, 320, 112, 258, 76, 166, 76 });
                    for (int x = -80; x < 510; x += 52)
                        g.DrawLine(line, x, 112, 210, 60);
                    for (int y = 79; y < 112; y += (y - 71))
                        g.DrawLine(line, 0, y, 320, y);
                    rect(shadow, 288, 0, 16, 112);
                } else {
                    g.FillEllipse(light, 148, 12, 36, 36);
                    g.FillEllipse(shadow, 0, 62, 330, 110);
                    g.FillEllipse(t == "snow" ? w : hue, 174, 72, 270, 85);
                }
                switch (t) {
                case "door":
                    rect(k, 201, 29, 56, 68);
                    rect(light, 206, 34, 45, 61);
                    poly(shadow, new[] { 208, 36, 236, 42, 236, 90, 208, 96 });
                    rect(k, 229, 64, 4, 4);
                    break;
                case "car":
                    rect(k, 142, 65, 135, 25);
                    poly(k, new[] { 155, 66, 177, 42, 247, 42, 268, 66 });
                    rect(hue, 181, 46, 62, 16);
                    rect(light, 151, 70, 24, 8);
                    rect(light, 245, 70, 24, 8);
                    for (int x = 160; x < 260; x += 84)
                        rect(k, x, 87, 15, 10);
                    break;
                case "pipes":
                    for (int y = 17; y < 90; y += 26) {
                        rect(k, 80, y, 240, 20);
                        rect(hue, 80, y + 2, 240, 7);
                        rect(light, 80, y + 4, 240, 2);
                        rect(shadow, 238, y - 3, 18, 25);
                    }
                    g.DrawEllipse(Pens.Red, 188, 31, 52, 52);
                    g.DrawEllipse(Pens.Red, 190, 33, 48, 48);
                    break;
                case "bolt":
                    rect(k, 188, 21, 69, 79);
                    poly(light, new[] { 229, 26, 202, 64, 220, 62, 212, 92, 244, 48, 227, 50 });
                    break;
                case "camera":
                    rect(k, 160, 32, 119, 63);
                    rect(k, 180, 22, 33, 14);
                    g.FillEllipse(light, 193, 37, 51, 51);
                    g.FillEllipse(shadow, 200, 44, 37, 37);
                    rect(w, 252, 39, 15, 10);
                    break;
                case "sofa":
                    rect(hue, 146, 39, 147, 55);
                    rect(shadow, 151, 43, 137, 28);
                    rect(k, 137, 61, 22, 40);
                    rect(k, 279, 61, 22, 40);
                    rect(light, 159, 71, 120, 10);
                    break;
                case "desk":
                    rect(k, 135, 66, 144, 9);
                    rect(k, 155, 74, 7, 30);
                    rect(k, 262, 74, 7, 30);
                    rect(k, 191, 29, 57, 34);
                    rect(light, 196, 34, 47, 23);
                    rect(k, 214, 60, 10, 9);
                    rect(hue, 165, 44, 18, 22);
                    break;
                case "bell":
                    rect(k, 115, 82, 200, 30);
                    g.FillPie(light, 182, 40, 79, 75, 180, 180);
                    rect(k, 175, 77, 94, 6);
                    rect(w, 216, 32, 12, 8);
                    break;
                case "ladder":
                    for (int y = 0; y < 115; y += 14)
                        rect(light, 195, y, 54, 5);
                    rect(k, 191, 0, 7, 112);
                    rect(k, 247, 0, 7, 112);
                    break;
                case "balloon":
                    for (int j = 0; j < 3; j++) {
                        int x = 154 + j * 36, y = j == 1 ? 6 : 27;
                        g.DrawLine(Pens.White, x + 21, y + 43, 217, 111);
                        g.FillEllipse(new[] { Brushes.Crimson, Brushes.Gold, Brushes.DodgerBlue }[j], x, y, 42, 49);
                        g.FillEllipse(light, x + 9, y + 7, 7, 10);
                    }
                    break;
                case "pool":
                    for (int x = 98; x < 300; x += 68) {
                        rect(w, x, 0, 23, 91);
                        rect(shadow, x, 0, 7, 91);
                    }
                    rect(Brushes.CadetBlue, 0, 73, 320, 40);
                    for (int j = 0; j < 16; j++)
                        rect(light, 95 + j * 71 % 202, 75 + j * 17 % 35, 24, 1);
                    break;
                case "cross":
                    rect(k, 181, 17, 86, 86);
                    rect(w, 215, 28, 18, 63);
                    rect(w, 193, 51, 63, 18);
                    break;
                case "tape":
                    rect(k, 153, 33, 123, 59);
                    rect(light, 161, 41, 107, 32);
                    for (int x = 169; x < 240; x += 64)
                        g.FillEllipse(shadow, x, 45, 26, 26);
                    break;
                case "castle":
                case "house":
                    rect(k, 180, 49, 76, 43);
                    poly(k, new[] { 164, 52, 218, 12, 272, 52 });
                    rect(light, 207, 60, 19, 32);
                    if (t == "castle")
                        for (int x = 158; x < 250; x += 85) {
                            rect(k, x, 22, 32, 70);
                            rect(light, x + 10, 32, 9, 21);
                            poly(k, new[] { x - 6, 24, x + 16, 0, x + 37, 24 });
                        }
                    break;
                case "lidar":
                    rect(shadow, 0, 0, 320, 112);
                    for (int x = 88; x < 320; x += 6)
                        for (int y = 0; y < 112; y += 7)
                            g.FillEllipse(Brushes.Aquamarine, x, y + 9 * (float)Math.Sin(x * .06 + y * .02), 2, 2);
                    break;
                case "sea":
                    rect(hue, 0, 72, 320, 40);
                    poly(w, new[] { 204, 78, 214, 25, 231, 25, 242, 78 });
                    rect(k, 205, 20, 34, 13);
                    rect(light, 211, 22, 23, 8);
                    poly(light, new[] { 226, 25, 318, 5, 318, 28 });
                    for (int j = 0; j < 10; j++)
                        rect(shadow, j * 61 % 289, 77 + j * 7 % 33, 51, 2);
                    break;
                case "cave":
                    for (int j = 0; j < 11; j++) {
                        int x = j * 32;
                        poly(k, new[] { x - 20, 0, x + 40, 0, x, 17 + j * 37 % 68 });
                        poly(shadow, new[] { x - 30, 112, x + 48, 112, x, 92 - j * 31 % 42 });
                    }
                    break;
                case "windows":
                    rect(shadow, 90, 0, 230, 112);
                    for (int x = 100; x < 320; x += 28)
                        for (int y = 5; y < 112; y += 25)
                            rect((x + y) % 3 == 0 ? light : k, x, y, 16, 18);
                    break;
                case "mill":
                    rect(k, 209, 41, 15, 58);
                    for (int j = 0; j < 4; j++) {
                        g.TranslateTransform(216, 44);
                        g.RotateTransform(28 + j * 90);
                        rect(k, 0, -3, 50, 7);
                        rect(light, 16, -10, 34, 7);
                        g.ResetTransform();
                    }
                    break;
                case "arcade":
                    rect(k, 184, 9, 74, 103);
                    rect(Brushes.HotPink, 190, 15, 62, 10);
                    rect(Brushes.Cyan, 194, 30, 54, 34);
                    rect(k, 175, 68, 89, 18);
                    rect(Brushes.Red, 235, 71, 14, 6);
                    break;
                case "snow":
                    for (int j = 0; j < 50; j++)
                        g.FillEllipse(w, 90 + j * 71 % 230, j * 37 % 80, 3, 3);
                    g.FillEllipse(w, 187, 40, 57, 60);
                    g.FillEllipse(w, 194, 10, 42, 42);
                    rect(k, 203, 25, 5, 5);
                    rect(k, 221, 25, 5, 5);
                    rect(Brushes.Red, 193, 46, 49, 8);
                    break;
                }
            }
        }
        var data = b.LockBits(new Rectangle(0, 0, 320, 112), System.Drawing.Imaging.ImageLockMode.ReadWrite,
                              b.PixelFormat);
        var buf = new byte[320 * 112 * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        var rng = new Random(34);
        for (int i = 0; i < buf.Length; i += 4) {
            int grain = rng.Next(-10, 11);
            for (int j = 0; j < 3; j++)
                buf[i + j] = (byte)Math.Min(255, Math.Max(0, buf[i + j] + grain));
            buf[i + 3] = (byte)Math.Min(255, (i / 4 % 320) * 1.55);
        }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        b.UnlockBits(data);
        return b;
    }
}
