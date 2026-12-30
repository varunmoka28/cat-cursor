using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

/// What somebody changed about one pointer. An empty colour, or a number below -900, means: as it was designed.
sealed class PointerLook
{
    public const double Own = -999;
    public string main = "", second = "", rim = "";
    public double line = Own, glow = Own, shadow = Own, tilt = Own, speed = Own;
    public PointerLook Copy() => (PointerLook)MemberwiseClone();
    /// Settings can be edited by hand, so nothing in them is trusted.
    public PointerLook Checked()
    {
        double In(double v, double lo, double hi) => v < -900 || double.IsNaN(v) ? Own : Math.Max(lo, Math.Min(hi, v)); string Hex(string s) => s != null && s.Length == 6 && s.All(Uri.IsHexDigit) ? s : "";
        return new PointerLook { main = Hex(main), second = Hex(second), rim = Hex(rim), line = In(line, 0, 4), glow = In(glow, 0, 1), shadow = In(shadow, 0, 1), tilt = In(tilt, -180, 180), speed = In(speed, 0, 1) };
    }
}

/// Everything that decides what the pointer looks like, taken from the settings at one moment.
sealed class PointerSpec
{
    public PointerDesign design; public string main, second, rim; public double line, glow, shadow, tilt, speed, size = 1, opacity = 1, scale = 1; public bool still;
    public List<PointerState> states = new List<PointerState>();      // which ones there are besides the arrow
    public PointerSpec(PointerDesign d, PointerLook l)
    {
        double Or(double v, double own) => v < -900 ? own : v; string Hex(string v, string own) => string.IsNullOrEmpty(v) ? own : v; l = l ?? new PointerLook();
        design = d; main = Hex(l.main, d.main); second = Hex(l.second, d.second); rim = Hex(l.rim, d.rim); line = Or(l.line, d.line); glow = Or(l.glow, d.glow); shadow = Or(l.shadow, d.shadow); tilt = Or(l.tilt, 0); speed = Or(l.speed, d.speed);
    }
    /// The pointer on the screen: with the character's colours if that was asked for.
    public PointerSpec(Settings s, Style who) : this(Pointers.Find(s.pointer), s.LookOf(s.pointer))
    {
        size = s.pointerSize; opacity = s.pointerOpacity; var plain = s.pointerPlain; foreach (var (id, all) in Pointers.Groups) if (!plain.Contains(id)) states.AddRange(all);
        if (s.pointerMatch) { var m = Mood.Of(who)[Mood.Part.accent]; main = Style.Hex(m.R, m.G, m.B); second = who.animal == Animal.picture ? main : who.fur; }
    }
    public string Key => FormattableString.Invariant($"{design.id} {main} {second} {rim} {line:0.00} {glow:0.00} {shadow:0.00} {tilt:0.0} {speed:0.00} {size:0.00} {opacity:0.00} {scale:0.00} {still} {string.Join(",", states.Select(x => (int)x))}");
}

/// A pointer that is being made: the arrow first, because that is what one looks at, then its other states.
sealed class PointerArt
{
    public string key; public PointerSpec spec; public volatile bool whole; readonly Dictionary<PointerState, PointerFilm> films = new Dictionary<PointerState, PointerFilm>();
    public PointerFilm this[PointerState s] { get { lock (films) return films.TryGetValue(s, out var f) ? f : null; } }
    public PointerArt(PointerSpec s) { spec = s; key = s.Key; films[PointerState.arrow] = PointerFilm.Make(s, PointerState.arrow); }
    /// False if it was given up half-way.
    public bool Finish(Func<bool> stop = null) { foreach (var x in spec.states) { if (stop?.Invoke() == true) return false; if (this[x] != null) continue; var f = PointerFilm.Make(spec, x); lock (films) films[x] = f; } return whole = true; }
}

/// One state of a pointer: its pictures (straight alpha, blue first), the place that is clicked, and how long each picture stays, in sixtieths of a second.
sealed class PointerFilm
{
    public int n, x, y, ticks; public byte[][] frames;

    const int Steps = 24;
    /// Takes a few hundredths of a second, so it is done away from the cat's and the window's threads.
    public static PointerFilm Make(PointerSpec s, PointerState state = PointerState.arrow) => Make(s, state, s.size);
    static PointerFilm Make(PointerSpec s, PointerState state, double size)
    {
        double unit = Math.Max(0.4, size * s.scale); bool moves = s.design.moves && s.speed > 0.01 && !s.still && state != PointerState.text && state != PointerState.precise, turns = !s.still && (state == PointerState.busy || state == PointerState.starting || state == PointerState.drag || state == PointerState.help);
        int count = !moves && !turns ? 1 : unit > 2.6 ? Steps / 2 : Steps, fine = unit > 2.2 ? 2 : unit > 1.3 ? 3 : 4, ticks = moves ? (int)Math.Round(7 - 6 * s.speed) : 4, rounds = ticks > 2 ? 2 : 1;
        int m = (int)Math.Ceiling((39 + Math.Max(Math.Max(s.line, s.glow * 9), s.shadow > 0.01 ? 6 : 0)) * unit), n = 2 * m;      // first a big sheet with the clicked place in its middle, later cut to what is used
        int l = m, r = m, t = m, b = m; var made = new float[count][];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2)) }, i => { float at = i / (float)count; made[i] = Paint(s, state, moves ? at : 0.3f, turns ? at * rounds % 1 : 0, n, unit, fine); });
        foreach (var p in made) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (p[4 * (y * n + x) + 3] > 0.012f) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > b) b = y; }
        int side = Math.Max(32, Math.Max(r - l, b - t) + 1); if (side > 256) return Make(s, state, size * 250 / side);       // Windows knows no bigger pointers
        l = Math.Max(0, l - (side - (r - l + 1)) / 2); t = Math.Max(0, t - (side - (b - t + 1)) / 2);
        byte[] Cut(float[] p)
        {
            var o = new byte[side * side * 4];
            for (int y = 0; y < side && t + y < n; y++) for (int x = 0; x < side && l + x < n; x++)
                {
                    int f = 4 * ((t + y) * n + l + x), to = 4 * (y * side + x); float a = p[f + 3]; if (a < 0.004f) continue;
                    for (int c = 0; c < 3; c++) o[to + c] = (byte)Math.Round(255 * Math.Min(1, p[f + c] / a)); o[to + 3] = (byte)Math.Round(255 * Math.Min(1, a) * s.opacity);
                }
            return o;
        }
        return new PointerFilm { n = side, x = m - l, y = m - t, ticks = count < Steps ? 2 * ticks : ticks, frames = made.Select(Cut).ToArray() };
    }

    /// One picture. Its colours already contain their share of the alpha.
    static unsafe float[] Paint(PointerSpec s, PointerState state, float t, float turn, int n, double unit, int fine)
    {
        int N = n * fine; float z = (float)(unit * fine); var body = new byte[N * N * 4]; Color main = Style.Rgb(s.main), edge = Style.Rgb(s.rim);
        using (var bmp = new Bitmap(N, N, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.TranslateTransform(N / 2f, N / 2f); g.ScaleTransform(z, z);
                Pointers.Draw(new PointerInk { g = g, main = main, second = Style.Rgb(s.second), rim = edge }, s.design, state, t, turn, s.tilt);
            }
            var d = bmp.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(d.Scan0, body, 0, body.Length); bmp.UnlockBits(d);
        }
        // The outline, the glow and the shadow all come from how far a pixel is from the shape.
        bool any = s.line > 0.02 || s.glow > 0.01 || s.shadow > 0.01; var far = any ? Distance(body, N) : null; var o = new float[n * n * 4];
        float line = (float)s.line * z, reach = (float)s.glow * 9 * z, soft = 3.6f * z, share = 1f / (fine * fine), strength = (float)(0.35 + 0.45 * s.glow), dark = (float)s.shadow; int dx = (int)(0.9 * z), dy = (int)(1.7 * z);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int i = y * N + x; float cb = 0, cg = 0, cr = 0, ca = 0, ba = body[4 * i + 3] / 255f;
                void Over(float b, float g, float r, float a) { float k = 1 - a; cb = b * a + cb * k; cg = g * a + cg * k; cr = r * a + cr * k; ca = a + ca * k; }
                if (any && ba < 1)
                {
                    if (dark > 0.01 && x >= dx && y >= dy) { float e = 1 - Math.Max(0, far[i - dy * N - dx] - line) / soft; if (e > 0) Over(0.03f, 0.02f, 0.03f, dark * e * e); }
                    if (reach > 0.1) { float e = 1 - Math.Max(0, far[i] - line * 0.5f) / reach; if (e > 0) Over(main.B / 255f, main.G / 255f, main.R / 255f, strength * e * e); }
                    if (line > 0.05) { float e = Math.Min(1, line + 0.5f - far[i]); if (e > 0) Over(edge.B / 255f, edge.G / 255f, edge.R / 255f, e); }
                }
                float left = 1 - ba; ca = ba + ca * left; if (ca <= 0) continue; int to = 4 * (y / fine * n + x / fine);
                o[to] += (body[4 * i] / 255f + cb * left) * share; o[to + 1] += (body[4 * i + 1] / 255f + cg * left) * share; o[to + 2] += (body[4 * i + 2] / 255f + cr * left) * share; o[to + 3] += ca * share;
            }
        return o;
    }
    /// How far every pixel is from the shape (Felzenszwalb and Huttenlocher's way: first along the columns, then along the rows).
    static float[] Distance(byte[] body, int n)
    {
        const float Far = 1e9f; var f = new float[n * n]; for (int i = 0; i < f.Length; i++) f[i] = body[4 * i + 3] >= 128 ? 0 : Far; float[] a = new float[n], d = new float[n], z = new float[n + 1]; var v = new int[n];
        void Pass()
        {
            int k = -1; for (int q = 0; q < n; q++)
            {
                if (a[q] >= Far) continue; float s = -Far;
                while (k >= 0) { int p = v[k]; s = (a[q] + q * (float)q - a[p] - p * (float)p) / (2f * (q - p)); if (s > z[k]) break; k--; s = -Far; }
                v[++k] = q; z[k] = s;
            }
            if (k < 0) { for (int q = 0; q < n; q++) d[q] = Far; return; }
            for (int q = 0, j = 0; q < n; q++) { while (j < k && z[j + 1] < q) j++; float w = q - v[j]; d[q] = w * w + a[v[j]]; }
        }
        for (int x = 0; x < n; x++) { for (int y = 0; y < n; y++) a[y] = f[y * n + x]; Pass(); for (int y = 0; y < n; y++) f[y * n + x] = d[y]; }
        for (int y = 0; y < n; y++) { Array.Copy(f, y * n, a, 0, n); Pass(); for (int x = 0; x < n; x++) f[y * n + x] = (float)Math.Sqrt(d[x]); }
        return f;
    }

    // ---- handing it to Windows
    /// A pointer of its own every time: Windows keeps the one it is given.
    public IntPtr Cursor()
    {
        var f = frames; if (f.Length == 1) return One(f[0]); var file = Ani(f); var c = Native.CreateIconFromResourceEx(file, file.Length, false, 0x30000, 0, 0, 0); return c != IntPtr.Zero ? c : One(f[0]);
    }
    IntPtr One(byte[] pixels)
    {
        int row = (n + 15) / 16 * 2; var mask = new byte[row * n]; for (int i = 0; i < mask.Length; i++) mask[i] = 255;
        var info = new Native.ICONINFO { x = x, y = y, mask = Native.CreateBitmap(n, n, 1, 1, mask), color = Native.CreateBitmap(n, n, 1, 32, pixels) }; var c = Native.CreateIconIndirect(ref info); Native.DeleteObject(info.mask); Native.DeleteObject(info.color); return c;
    }
    /// What an .ani file has in it. Windows moves such a pointer by itself, which costs this app nothing. Every part has an even length, so none needs padding.
    public byte[] Ani(byte[][] f)
    {
        var o = new MemoryStream(); var w = new BinaryWriter(o); void Tag(string s) { foreach (char c in s) w.Write((byte)c); }
        void Words(params int[] v) { foreach (int i in v) w.Write((short)i); } void Longs(params int[] v) { foreach (int i in v) w.Write(i); }
        int row = (n + 31) / 32 * 4, picture = 40 + n * n * 4 + row * n, icon = 22 + picture, list = 4 + f.Length * (8 + icon);
        Tag("RIFF"); Longs(4 + 8 + 36 + 8 + list); Tag("ACON"); Tag("anih"); Longs(36, 36, f.Length, f.Length, 0, 0, 0, 0, ticks, 1); Tag("LIST"); Longs(list); Tag("fram");
        foreach (var p in f)
        {
            Tag("icon"); Longs(icon); Words(0, 2, 1); w.Write((byte)(n & 255)); w.Write((byte)(n & 255)); Words(0, x, y); Longs(picture, 22, 40, n, 2 * n); Words(1, 32); Longs(0, n * n * 4 + row * n, 0, 0, 0, 0);
            for (int j = n - 1; j >= 0; j--) w.Write(p, j * n * 4, n * 4);
            for (int j = n - 1; j >= 0; j--) { var bits = new byte[row]; for (int i = 0; i < n; i++) if (p[4 * (j * n + i) + 3] == 0) bits[i / 8] |= (byte)(128 >> i % 8); w.Write(bits); }
        }
        return o.ToArray();
    }

    /// How far a pointer of Windows is from what was meant, on white: 0 is the same, 255 the opposite. For the tests.
    public double Off(IntPtr cursor, int step = 0)
    {
        using (var s = new Surface(n + 8, n + 8))
        {
            using (var g = Graphics.FromImage(s.bmp)) g.Clear(Color.White); if (!Native.DrawIconEx(s.dc, 0, 0, cursor, 0, 0, step, IntPtr.Zero, 3)) return 255; Native.GdiFlush();
            var p = frames[step % frames.Length]; var q = new byte[s.w * s.h * 4]; Marshal.Copy(s.bits, q, 0, q.Length); double off = 0, all = 0;
            for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) for (int c = 0; c < 3; c++) { double a = x < n && y < n ? p[4 * (y * n + x) + 3] / 255.0 : 0, want = 255 + (a > 0 ? p[4 * (y * n + x) + c] - 255 : 0) * a; if (a > 0 || q[4 * (y * s.w + x) + c] < 250) all++; off += Math.Abs(want - q[4 * (y * s.w + x) + c]); }
            return off / Math.Max(1, all);
        }
    }
    /// How solid it is around the place that is clicked, and how much of it there is.
    public (int there, int all) Solid(int step, double within = 3) { int o = 0, near = 0; var p = frames[step]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int a = p[4 * (j * n + i) + 3]; if (a > 127) o++; if (M.hypot(i - x, j - y) < within) near = Math.Max(near, a); } return (near, o); }
    /// How different two steps of the movement are.
    public double Between(int a, int b) { double o = 0; for (int i = 3; i < frames[a].Length; i += 4) o += Math.Abs(frames[a][i] - frames[b][i]); return o / 255; }

    // ---- showing it in the window and in pictures
    public Bitmap Picture(int step = 0) { var b = new Bitmap(n, n, PixelFormat.Format32bppArgb); var d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(frames[step % frames.Length], 0, d.Scan0, n * n * 4); b.UnlockBits(d); return b; }
    /// The whole pointer in the middle of a square, as big as fits.
    public static Bitmap Tile(PointerSpec s, int side, PointerState state = PointerState.arrow)
    {
        s.still = true; s.scale = 1; s.size = 1; s.opacity = 1; if (state != PointerState.arrow) s.scale = 1.9; var a = Make(s, state); Rectangle Used(PointerFilm q) { int l = q.n, r = 0, t = q.n, b = 0; for (int y = 0; y < q.n; y++) for (int x = 0; x < q.n; x++) if (q.frames[0][4 * (y * q.n + x) + 3] > 24) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); } return Rectangle.FromLTRB(l, t, Math.Max(l, r) + 1, Math.Max(t, b) + 1); }
        var u = Used(a); if (state == PointerState.arrow) { s.scale = Math.Min(s.design.id == "dot" ? 2.4 : 9, side * 0.94 / Math.Max(u.Width, u.Height)); a = Make(s); u = Used(a); }
        var o = new Bitmap(side, side, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(o)) using (var p = a.Picture()) g.DrawImage(p, (side - u.Width) / 2 - u.X, (side - u.Height) / 2 - u.Y, a.n, a.n); return o;
    }
    /// All of them on light and dark, for the README and for looking at them: `--pointers file.png`.
    public static void Sheet(string file)
    {
        const int cols = 5, w = 300, h = 178; int rows = (Pointers.All.Length + cols - 1) / cols;
        using (var b = new Bitmap(cols * w, rows * h)) using (var g = Graphics.FromImage(b)) using (var f = new Font("Segoe UI", 12.5f)) using (var mid = new StringFormat { Alignment = StringAlignment.Center })
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Style.Rgb("F3F3F1"));
            for (int i = 0; i < Pointers.All.Length; i++)
            {
                int x = i % cols * w, y = i / cols * h; var d = Pointers.All[i]; using (var night = new SolidBrush(Style.Rgb("1C1E26"))) g.FillRectangle(night, x + w / 2, y, w / 2, h - 34);
                using (var big = Tile(new PointerSpec(d, null), 96)) { g.DrawImage(big, x + 12, y + 24); g.DrawImage(big, x + w / 2 + 12, y + 24); }
                var one = Make(new PointerSpec(d, null) { still = true }); using (var p = one.Picture()) { foreach (int half in new[] { 0, w / 2 }) g.DrawImage(p, x + half + 124 - one.n / 2, y + 26 - one.n / 2, one.n, one.n); }
                g.DrawString(Lang.L("pointer." + d.id), f, Brushes.Black, new RectangleF(x, y + h - 31, w, 28), mid);
            }
            b.Save(file, ImageFormat.Png);
        }
    }
    /// Every pointer in every state, on light and on dark: `--pointermoves file.png`.
    public static void Moves(string file)
    {
        const int cell = 96; var all = new[] { PointerState.arrow, PointerState.link, PointerState.busy, PointerState.starting, PointerState.drag, PointerState.move, PointerState.we, PointerState.nwse, PointerState.text, PointerState.precise, PointerState.no, PointerState.help };
        using (var b = new Bitmap(all.Length * cell, Pointers.All.Length * cell)) using (var g = Graphics.FromImage(b))
        {
            for (int i = 0; i < Pointers.All.Length; i++) for (int j = 0; j < all.Length; j++)
                {
                    using (var back = new SolidBrush(Style.Rgb((i + j) % 2 == 0 ? "F3F3F1" : "1C1E26"))) g.FillRectangle(back, j * cell, i * cell, cell, cell); var a = Make(new PointerSpec(Pointers.All[i], null) { scale = 1.8 }, all[j]); float z = Math.Min(1, 94f / a.n);
                    using (var p = a.Picture(5)) g.DrawImage(p, j * cell + cell / 2 - a.n * z / 2, i * cell + cell / 2 - a.n * z / 2, a.n * z, a.n * z);
                }
            b.Save(file, ImageFormat.Png);
        }
    }
}

/// Makes the pointer that is wanted, one after another and beside everything else. Until a new one is ready the last one stays.
sealed class PointerMaker
{
    volatile PointerArt ready; volatile bool busy; volatile string wanted; string failed;
    public PointerArt Ready => ready;
    public void Want(Settings set, Style who, double scale) => Want(new PointerSpec(set, who) { scale = scale, still = Native.Remote });      // over Remote Desktop every new picture has to be sent
    public void Want(PointerSpec s)
    {
        string key = wanted = s.Key; var old = ready; if (busy || key == old?.key && old.whole || key == failed) return; busy = true;
        Task.Run(() => { try { var a = key == old?.key ? old : new PointerArt(s); ready = a; a.Finish(() => wanted != key); } catch (Exception e) when (e is ArgumentException || e is OutOfMemoryException || e is ExternalException || e is AggregateException) { failed = key; } finally { busy = false; } });
    }
}
