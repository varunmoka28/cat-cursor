using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using Orientation = System.Windows.Controls.Orientation;
using Skin = global::Style;
using TextBox = System.Windows.Controls.TextBox;

/// The colours of the window. They follow the character, the way the lights in a display case are set for what stands in it.
sealed class Mood
{
    public enum Part { page, panel, field, raised, line, ink, soft, accent, onaccent, glow, disc, shade }
    public static readonly Part[] Parts = (Part[])Enum.GetValues(typeof(Part));
    readonly Color[] c = new Color[Parts.Length];
    public Color this[Part p] { get => c[(int)p]; private set => c[(int)p] = value; }

    public static Mood Of(Skin s)
    {
        var key = Key(s); var (h, sat, _) = Hsl(key); double k = Math.Min(1, sat / 0.3);       // a grey character gets a grey room
        var (ah, asat, al) = Hsl(s.hero == Power.none || s.animal == Animal.picture ? key : Of(s.accent)); double ak = Math.Min(1, asat / 0.3), vivid = Math.Max(0.55 * ak, Math.Min(0.84, asat)), light = Math.Max(0.64, Math.Min(0.74, al));
        var dark = Hsl(ah, 0.45 * ak, 0.075); while (light < 0.9 && Contrast(dark, Hsl(ah, vivid, light)) < 5) light += 0.01;       // blue has to be lighter before dark words can be read on it
        return new Mood
        {
            [Part.page] = Hsl(h, 0.20 * k, 0.062), [Part.panel] = Hsl(h, 0.15 * k, 0.100), [Part.field] = Hsl(h, 0.13 * k, 0.155), [Part.raised] = Hsl(h, 0.13 * k, 0.225), [Part.line] = Hsl(h, 0.13 * k, 0.175),
            [Part.ink] = Hsl(h, 0.16 * k, 0.955), [Part.soft] = Hsl(h, 0.09 * k, 0.665),
            [Part.accent] = Hsl(ah, vivid, light), [Part.onaccent] = dark,
            [Part.glow] = Lit(h, Math.Min(0.56, sat * 0.85), 0.09), [Part.disc] = Hsl(h, 0.24 * k, 0.36), [Part.shade] = Hsl(h, 0.30 * k, 0.13),
        };
    }
    /// The same light for every colour: green looks far brighter than purple at the same setting. Dark yellow looks like mustard, so it leans to amber.
    static Color Lit(double h, double s, double bright)
    {
        if (h > 0.09 && h < 0.17) h = 0.09 + (h - 0.09) * 0.35;
        double l = 0.22; while (l < 0.46 && Bright(Hsl(h, s, l)) < bright) l += 0.01; return Hsl(h, s, l);
    }
    public static Mood Mix(Mood a, Mood b, double t)
    {
        var m = new Mood(); byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        for (int i = 0; i < m.c.Length; i++) m.c[i] = Color.FromRgb(L(a.c[i].R, b.c[i].R), L(a.c[i].G, b.c[i].G), L(a.c[i].B, b.c[i].B)); return m;
    }

    /// The colour you would name if somebody asked what colour this character is.
    public static Color Key(Skin s)
    {
        if (s.animal == Animal.picture) return Picture(s);
        if (s.hero != Power.none && Skin.Suit(s.pattern)) return Chroma(Of(s.fur2)) > 0.3 ? Of(s.fur2) : Of(s.accent);       // the suit, or the power when the suit is dark
        var all = new List<(Color c, double weight)> { (Of(s.fur), 1), (Of(s.fur2), s.pattern == Pattern.solid && !Skin.Marked(s.animal) ? 0 : 0.95), (Of(s.eye), Skin.Marked(s.animal) ? 0 : 0.61), (Of(s.accessoryColor), s.accessory == Accessory.none || Skin.Marked(s.animal) ? 0 : 1.1) };       // nobody thinks of red for a penguin with a red bow
        var best = all.OrderByDescending(x => Chroma(x.c) * x.weight).First(); return Chroma(best.c) * best.weight > 0.28 ? best.c : Of(s.accent);
    }
    static readonly Dictionary<string, Color> seen = new Dictionary<string, Color>();
    static Color Picture(Skin s)
    {
        string id = s.emoji + "|" + s.imageFile; if (seen.TryGetValue(id, out var hit)) return hit;
        double r = 0, g = 0, b = 0, n = 0;
        using (var p = Still.Thumb(s, 40)) for (int y = 0; y < p.Height; y += 2) for (int x = 0; x < p.Width; x += 2) { var c = p.GetPixel(x, y); double w = Chroma(Color.FromRgb(c.R, c.G, c.B)) * c.A / 255.0; r += c.R * w; g += c.G * w; b += c.B * w; n += w; }
        return seen[id] = n < 0.5 ? Of(s.accent) : Color.FromRgb((byte)(r / n), (byte)(g / n), (byte)(b / n));
    }

    public bool Same(Mood m) => m != null && c.SequenceEqual(m.c);
    public static Color Of(string hex) { var c = Skin.Rgb(hex); return Color.FromRgb(c.R, c.G, c.B); }
    static double Chroma(Color c) => (Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B))) / 255.0;
    public static (double h, double s, double l) Hsl(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), d = hi - lo, l = (hi + lo) / 2;
        return (d == 0 ? 0 : (hi == r ? ((g - b) / d + 6) % 6 : hi == g ? (b - r) / d + 2 : (r - g) / d + 4) / 6, d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1)), l);
    }
    public static Color Hsl(double h, double s, double l) { double v = l + s * Math.Min(l, 1 - l); return Hsv(h, v == 0 ? 0 : 2 * (1 - l / v), v); }
    public static Color Hsv(double h, double s, double v)
    {
        h = (h - Math.Floor(h)) * 6; byte F(double n) { double k = (n + h) % 6; return (byte)Math.Round(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)))); }
        return Color.FromRgb(F(5), F(3), F(1));
    }
    /// How well one colour can be read on another: 4.5 or more is fine for small text.
    public static double Contrast(Color a, Color b)
    {
        double p = Bright(a) + 0.05, q = Bright(b) + 0.05; return Math.Max(p, q) / Math.Min(p, q);
    }
    static double Bright(Color c) { double F(byte x) { double v = x / 255.0; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); } return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B); }
}

/// A brush whose colour can change all the time. WPF freezes brushes that are shared, unless their colour comes from somewhere else.
sealed class Lamp : System.ComponentModel.INotifyPropertyChanged
{
    Color now; public readonly SolidColorBrush Brush = new SolidColorBrush(); public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
    public Color Color { get => now; set { if (now == value) return; now = value; PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Color))); } }
    public Lamp() { System.Windows.Data.BindingOperations.SetBinding(Brush, SolidColorBrush.ColorProperty, new System.Windows.Data.Binding(nameof(Color)) { Source = this }); }
}

/// The light behind the character. Painted by hand with a little noise, because an ordinary gradient this dark shows stripes.
sealed unsafe class Backdrop
{
    public readonly Image View = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    WriteableBitmap bmp; int w, h; int[] light = new int[0]; readonly int[] noise = new int[4096];
    public Backdrop() { var r = new Random(7); for (int i = 0; i < noise.Length; i++) noise[i] = (int)((r.NextDouble() - r.NextDouble()) * 65536); }

    /// `width` and `height` are the window's, `feet` is where the character stands, `u` the size of one rig unit.
    public void Place(double width, double height, Point feet, double u, double dpi)
    {
        double q = Math.Min(dpi, Math.Sqrt(1400000 / Math.Max(1, width * height))); RenderOptions.SetBitmapScalingMode(View, q < dpi ? BitmapScalingMode.LowQuality : BitmapScalingMode.NearestNeighbor); w = Math.Max(8, (int)Math.Ceiling(width * q)); h = Math.Max(8, (int)Math.Ceiling(height * q)); light = new int[w * h]; View.Width = w / q; View.Height = h / q;
        double fx = feet.X * q, fy = feet.Y * q, z = u * q;
        Parallel.For(0, h, y =>
        {
            double a = (y - (fy - 60 * z)) / (112 * z), b = (y - fy) / (52 * z); a *= a; b *= b;
            for (int x = 0; x < w; x++) { double c = (x - fx) / (150 * z), d = (x - fx) / (190 * z); light[y * w + x] = (int)(65535 * Math.Min(1, 0.92 * Math.Exp(-(a + c * c) * 1.25) + 0.30 * Math.Exp(-(b + d * d)))); }
        });
        if (bmp == null || bmp.PixelWidth != w || bmp.PixelHeight != h) View.Source = bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
    }
    public void Paint(Color page, Color glow)
    {
        if (bmp == null) return;
        bmp.Lock(); byte* to = (byte*)bmp.BackBuffer; int row = bmp.BackBufferStride, w = this.w, h = this.h;
        int r0 = page.R << 16, g0 = page.G << 16, b0 = page.B << 16, r1 = glow.R - page.R, g1 = glow.G - page.G, b1 = glow.B - page.B;
        Parallel.For(0, h, y =>
        {
            byte* p = to + y * row; int n = y * 1597;
            for (int x = 0; x < w; x++, p += 4)
            {
                int l = light[y * w + x], e = noise[(n + x * 7) & 4095] / 2 + 32768;
                p[0] = Clamp(b0 + b1 * l + e); p[1] = Clamp(g0 + g1 * l + e); p[2] = Clamp(r0 + r1 * l + e); p[3] = 255;
            }
        });
        bmp.AddDirtyRect(new Int32Rect(0, 0, w, h)); bmp.Unlock();
    }
    static byte Clamp(int v) => v < 0 ? (byte)0 : v > 0xFFFFFF ? (byte)255 : (byte)(v >> 16);
}

/// The hero's power on the stage. Only the part that has something in it is drawn, which matters a lot without a graphics card, as over Remote Desktop.
sealed class Trail : FrameworkElement, IDisposable
{
    Surface to; WriteableBitmap bmp; Rect box = Rect.Empty; double q = 1;
    public Trail() { IsHitTestVisible = false; }
    /// `feet` is where the character stands and `u` the size of one rig unit, `dpi` the pixels in one unit of the window.
    public void Show(List<Spark> all, Point feet, double u, double dpi)
    {
        q = dpi; int w = 0, h = 0, l = 0, t = 0;
        if (all != null && all.Count > 0)
        {
            var b = Powers.Bounds(all); double X(double x) => (feet.X + (x - Rig.OriginX) * u) * q; double Y(double y) => (feet.Y - (y - Rig.OriginY) * u) * q;
            l = (int)Math.Max(0, Math.Floor(X(b.l))); t = (int)Math.Max(0, Math.Floor(Y(b.t))); w = (int)Math.Min(ActualWidth * q, Math.Ceiling(X(b.r))) - l; h = (int)Math.Min(ActualHeight * q, Math.Ceiling(Y(b.b))) - t;
        }
        if (w <= 0 || h <= 0) { if (!box.IsEmpty) { box = Rect.Empty; InvalidateVisual(); } return; }
        box = new Rect(l / q, t / q, w / q, h / q); w += 2; h += 2;       // an empty edge, so nothing of an earlier and bigger picture shows there
        if (to == null || to.w < w || to.h < h) { int cw = Math.Max(to?.w ?? 0, (w + 127) / 128 * 128), ch = Math.Max(to?.h ?? 0, (h + 127) / 128 * 128); to?.Dispose(); to = new Surface(cw, ch); bmp = new WriteableBitmap(cw, ch, 96, 96, PixelFormats.Pbgra32, null); }
        Renderer.Shared.Draw(all, to, w, h, new V4((float)(l / q / u - feet.X / u + Rig.OriginX), (float)(Rig.OriginY - ((t + h) / q - feet.Y) / u), (float)(w / q / u), (float)(h / q / u)));
        Native.GdiFlush(); bmp.WritePixels(new Int32Rect(0, 0, w, h), to.bits, to.w * to.h * 4, to.w * 4); InvalidateVisual();
    }
    protected override void OnRender(DrawingContext g)
    {
        if (box.IsEmpty) return;
        g.PushClip(new RectangleGeometry(box)); g.DrawImage(bmp, new Rect(box.X, box.Y, to.w / q, to.h / q)); g.Pop();
    }
    public void Dispose() { to?.Dispose(); to = null; }
}

/// What the character stands on. The marks around the edge turn with it.
sealed class Turntable : FrameworkElement
{
    const double Wide = 88, Flat = 0.42, Thick = 8;
    Point feet; double u = 1, heading; Mood mood;
    public Turntable() { IsHitTestVisible = false; }
    public void Set(Point feet, double u, double heading, Mood mood) { if (feet == this.feet && u == this.u && heading == this.heading && mood == this.mood) return; this.feet = feet; this.u = u; this.heading = heading; this.mood = mood; InvalidateVisual(); }

    protected override void OnRender(DrawingContext g)
    {
        if (mood == null) return;
        double rx = Wide * u, ry = rx * Flat, t = Thick * u; Color ink = mood[Mood.Part.ink], disc = mood[Mood.Part.disc], shade = mood[Mood.Part.shade];
        Color A(Color c, double a) => Color.FromArgb((byte)(255 * a), c.R, c.G, c.B); Color Between(Color a, Color b, double k) => Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
        g.DrawEllipse(new RadialGradientBrush(new GradientStopCollection { new GradientStop(A(Colors.Black, 0.55), 0.55), new GradientStop(A(Colors.Black, 0), 1) }), null, new Point(feet.X, feet.Y + t + 4 * u), rx * 1.2, ry * 1.26);
        var side = new StreamGeometry(); using (var s = side.Open())
        {
            s.BeginFigure(new Point(feet.X - rx, feet.Y), true, true); s.LineTo(new Point(feet.X - rx, feet.Y + t), true, false);
            s.ArcTo(new Point(feet.X + rx, feet.Y + t), new Size(rx, ry), 0, false, SweepDirection.Counterclockwise, true, false); s.LineTo(new Point(feet.X + rx, feet.Y), true, false);
        }
        g.DrawGeometry(new LinearGradientBrush(new GradientStopCollection { new GradientStop(shade, 0), new GradientStop(Between(shade, disc, 0.75), 0.32), new GradientStop(Between(shade, disc, 0.25), 0.7), new GradientStop(shade, 1) }, 0), null, side);
        g.DrawEllipse(new LinearGradientBrush(Between(disc, shade, 0.45), Between(disc, ink, 0.07), 90), new Pen(new LinearGradientBrush(A(ink, 0.10), A(ink, 0.50), 90), 1), feet, rx, ry);
        g.DrawEllipse(null, new Pen(new SolidColorBrush(A(ink, 0.10)), 1), feet, rx * 0.84, ry * 0.84);
        Point On(double angle, double k) => new Point(feet.X + Math.Cos(angle) * rx * k, feet.Y - Math.Sin(angle) * ry * k);
        Pen thin = new Pen(new SolidColorBrush(A(ink, 0.26)), 1), thick = new Pen(new SolidColorBrush(A(ink, 0.55)), 1.4);
        for (int i = 1; i < 60; i++) { double a = heading + i * Math.PI / 30; g.DrawLine(i % 5 == 0 ? thick : thin, On(a, i % 5 == 0 ? 0.885 : 0.92), On(a, 0.96)); }
        g.DrawEllipse(new SolidColorBrush(mood[Mood.Part.accent]), null, On(heading, 0.92), 3.1 * u, 1.75 * u);       // where the character looks
    }
}

/// Any small drawing.
sealed class Pic : FrameworkElement
{
    readonly Action<DrawingContext, Size> draw;
    public Pic(double w, double h, Action<DrawingContext, Size> d) { draw = d; if (w > 0) Width = w; if (h > 0) Height = h; IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext g) => draw(g, RenderSize);
}

/// The small drawings in the settings, in the character's own colours. Most are drawn on a square of 52.
static class Bits
{
    static Brush B(string hex, double a = 1) { var b = new SolidColorBrush(Mood.Of(hex)) { Opacity = a }; b.Freeze(); return b; }
    static Pen Line(Brush b, double w) => new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
    static Geometry Shape(double x, double y, bool closed, Action<StreamGeometryContext> f) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x, y), closed, closed); f(c); } g.Freeze(); return g; }
    static Geometry Poly(params double[] p) => Shape(p[0], p[1], true, c => { for (int i = 2; i < p.Length; i += 2) c.LineTo(new Point(p[i], p[i + 1]), true, true); });
    static Geometry Bow(double ax, double ay, double bx, double by, double cx, double cy) => Shape(ax, ay, false, c => c.QuadraticBezierTo(new Point(bx, by), new Point(cx, cy), true, true));

    /// `what`: sets, coat, face, shape, extras, sticker, pointer or cursor.
    public static void Draw(DrawingContext g, Size z, string what, Skin s)
    {
        g.PushTransform(new ScaleTransform(z.Width / 52, z.Height / 52)); Brush fur = B(s.fur), two = B(s.fur2); var rim = Line(B("FFFFFF", 0.38), 1.6);       // black fur has to show on a dark window
        void Oval(Brush b, Pen p, double x, double y, double rx, double ry) => g.DrawEllipse(b, p, new Point(x, y), rx, ry);
        switch (what)
        {
            case "sets": { var k = B(s.accessory == Accessory.none ? s.accent : s.accessoryColor); var shirt = Poly(17, 10, 5, 18, 10, 28, 15, 25, 15, 43, 37, 43, 37, 25, 42, 28, 47, 18, 35, 10, 30, 14, 22, 14); g.DrawGeometry(k, Line(B("FFFFFF", 0.38), 6), shirt); g.DrawGeometry(k, Line(k, 3), shirt); var star = new double[20]; for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5, r = i % 2 == 0 ? 8 : 3.6; star[2 * i] = 26 + r * Math.Sin(a); star[2 * i + 1] = 29 - r * Math.Cos(a); } g.DrawGeometry(Brushes.White, Line(Brushes.White, 1.5), Poly(star)); break; }
            case "coat": { var r = new Rect(7, 10, 38, 32); g.DrawRoundedRectangle(fur, rim, r, 13, 13); g.PushClip(new RectangleGeometry(r, 13, 13)); foreach (double x in new[] { 16.0, 26, 36 }) g.DrawGeometry(null, Line(two, 5), Bow(x + 3, 8, x - 4, 20, x + 1, 31)); g.Pop(); break; }
            case "face": Oval(B(s.eye), rim, 26, 26, 19, 19); Oval(B(s.pupil), null, 26, 26, 8.5, 14); Oval(Brushes.White, null, 31, 19, 3.6, 3.6); break;
            case "shape": foreach (double x in new[] { 14.5, 37.5 }) { var e = Poly(x - 9, 42, x, 12, x + 9, 42); g.DrawGeometry(null, Line(B("FFFFFF", 0.38), 6.6), e); g.DrawGeometry(fur, Line(fur, 4), e); g.DrawGeometry(B(s.inner), null, Poly(x - 4, 39, x, 22, x + 4, 39)); } break;
            case "extras": { var k = B(s.accessoryColor); foreach (var p in new[] { Poly(26, 26, 8, 14, 8, 38), Poly(26, 26, 44, 14, 44, 38) }) g.DrawGeometry(k, Line(k, 4), p); Oval(k, Line(B("000000", 0.35), 2), 26, 26, 6.5, 6.5); break; }
            case "pointer": { var a = Poly(13, 7, 13, 38, 20.6, 31.6, 26, 43.4, 32.4, 40.4, 27, 29, 37, 28.4); g.DrawGeometry(null, Line(B("FFFFFF", 0.38), 7), a); g.DrawGeometry(B(s.accent), Line(B(s.accent), 3.6), a); break; }
            case "sticker": Oval(null, Line(B(s.outline), 6), 26, 26, 17, 17); Oval(fur, null, 26, 26, 12.5, 12.5); break;
            default: foreach (var t in new[] { new[] { 26, 34, 13, 10.5 }, new[] { 11, 23, 4.8, 6.5 }, new[] { 20.5, 15, 4.8, 6.5 }, new[] { 31.5, 15, 4.8, 6.5 }, new[] { 41, 23, 4.8, 6.5 } }) Oval(B("FFFFFF", 0.82), null, t[0], t[1], t[2], t[3]); break;
        }
        g.Pop();
    }
    /// The arrow everybody knows.
    public static void Plain(DrawingContext g, Size z) { g.PushTransform(new ScaleTransform(z.Width / 46, z.Height / 46)); g.DrawGeometry(B("FFFFFF"), Line(B("16161C"), 1.8), Poly(15, 8, 15, 32, 20.6, 26.8, 24.6, 36, 28.6, 34.2, 24.8, 25.4, 32, 25)); g.Pop(); }
    /// A circle with a line through it.
    public static void Nothing(DrawingContext g, Size z, Brush b) { var c = new Point(z.Width / 2, z.Height / 2); double r = z.Height * 0.26, q = r * 0.7; g.DrawEllipse(null, Line(b, 2), c, r, r); g.DrawLine(Line(b, 2), new Point(c.X - q, c.Y - q), new Point(c.X + q, c.Y + q)); }
    /// A speech bubble with a tail.
    public static void Bubble(DrawingContext g, Size z, Brush fill)
    {
        double h = z.Height - 7, w = z.Width; if (h < 4 || w < 4) return; double r = Math.Min(13, h / 2);
        g.DrawGeometry(fill, null, new CombinedGeometry(GeometryCombineMode.Union, new RectangleGeometry(new Rect(0, 0, w, h), r, r), Poly(w * 0.22, h - 3, w * 0.18, h + 6, w * 0.42, h - 3)));
    }

    static readonly Dictionary<Power, BitmapSource> icons = new Dictionary<Power, BitmapSource>();
    /// A power by itself, drawn the way it really looks.
    public static unsafe BitmapSource Icon(Power p)
    {
        if (icons.TryGetValue(p, out var hit)) return hit;
        var h = Skin.Builtins.First(x => x.hero == p && Skin.Suit(x.pattern)); V4 a = Skin.Vec(h.accent), b = Skin.Vec(h.accessoryColor); var l = new List<Spark>(); const int N = 112;
        void Put(Glow g, double x, double y, double r, V4 c, double al = 1, double x2 = -1, double y2 = -1, double turn = 0) { c.w = (float)al; l.Add(new Spark { ab = new V4((float)x, (float)y, (float)(x2 < 0 ? x : x2), (float)(y2 < 0 ? y : y2)), color = c, shape = new V4((float)r, (float)r, (float)g, (float)turn) }); }
        switch (p)
        {
            case Power.lightning: { var at = new[] { 25.0, 37, 14, 21, 24, 23, 15, 4 }; foreach (var g in new[] { Glow.bolt, Glow.core }) for (int i = 0; i < 6; i += 2) Put(g, at[i], at[i + 1], 1.9, a, 1, at[i + 2], at[i + 3]); break; }
            case Power.fire: Put(Glow.flame, 13, 13, 9, b); Put(Glow.flame, 28, 14, 9, b); Put(Glow.flame, 20, 19, 15, a); break;
            case Power.ice: Put(Glow.flake, 18, 22, 13, a); Put(Glow.flake, 32, 10, 5.5, b, 1, turn: 0.4); break;
            case Power.quake: { var stone = Skin.Vec("A8937F"); Put(Glow.ring, 20, 12, 15, a, 0.8); Put(Glow.rock, 15, 21, 9.5, stone, 1, turn: 0.3); Put(Glow.rock, 29, 27, 5.5, stone, 1, turn: 1.1); Put(Glow.rock, 29, 12, 4.5, stone, 1, turn: 2); break; }
            case Power.shadow: Put(Glow.smoke, 14, 15, 12, b, 0.9); Put(Glow.smoke, 27, 17, 11, a, 0.9, turn: 2); Put(Glow.smoke, 20, 26, 10, a, 0.8, turn: 4); break;
            default: Put(Glow.star, 18, 21, 15, a); Put(Glow.star, 32, 32, 7, b); Put(Glow.star, 31, 9, 6, b); break;
        }
        using (var to = new Surface(N, N)) { to.Clear(); Renderer.Shared.Draw(l, to, N, N, new V4(0, 0, 40, 40)); Native.GdiFlush(); var i = BitmapSource.Create(N, N, 96, 96, PixelFormats.Pbgra32, null, to.bits, N * N * 4, N * 4); i.Freeze(); return icons[p] = i; }
    }
}

/// Picks a colour without leaving the app's own look. Changes show while you drag.
sealed class Picker : Popup
{
    const double W = 224, H = 136;
    readonly Border square, strip; readonly Ellipse dot; readonly Border mark; readonly TextBox hex; readonly WrapPanel near = new WrapPanel { Margin = new Thickness(-3, 12, -3, 0) }, ready = new WrapPanel { Margin = new Thickness(-3, 2, -3, -3) }; readonly TextBlock say = new TextBlock { VerticalAlignment = VerticalAlignment.Center }; readonly TextBlock title = new TextBlock { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
    /// Colours that suit an animal, for a quick start.
    static readonly string[] Paints = { "FFFFFF", "8A5A3C", "F08A2C", "F3CB57", "D8382E", "F2A0B5", "8E4FD0", "3E86D0" };
    double h, s, v; bool filling; Action<string> put;

    public Picker()
    {
        AllowsTransparency = true; StaysOpen = false; Placement = PlacementMode.Left; HorizontalOffset = 6; VerticalOffset = -120; PopupAnimation = Theme.Still ? PopupAnimation.None : PopupAnimation.Fade;
        Brush Over(Color a, Color b, double angle) => new LinearGradientBrush(a, b, angle);
        dot = new Ellipse { Width = 16, Height = 16, Stroke = Brushes.White, StrokeThickness = 2.5, IsHitTestVisible = false, Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = 0.6 } };
        mark = new Border { Width = 8, Height = 22, CornerRadius = new CornerRadius(4), BorderBrush = Brushes.White, BorderThickness = new Thickness(2.5), IsHitTestVisible = false, Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = 0.6 } };
        square = new Border { Width = W, Height = H, CornerRadius = new CornerRadius(8), Cursor = Cursors.Cross, Child = new Border { CornerRadius = new CornerRadius(8), Background = Over(Colors.White, Color.FromArgb(0, 255, 255, 255), 0), Child = new Border { CornerRadius = new CornerRadius(8), Background = Over(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) } } };
        var rainbow = new GradientStopCollection(); for (int i = 0; i <= 6; i++) rainbow.Add(new GradientStop(Mood.Hsv(i / 6.0, 1, 1), i / 6.0));
        strip = new Border { Width = W, Height = 14, CornerRadius = new CornerRadius(7), Background = new LinearGradientBrush(rainbow, 0), Cursor = Cursors.Hand };
        Drag(square, p => { s = p.X; v = 1 - p.Y; }); Drag(strip, p => h = Math.Min(0.9999, p.X));
        hex = new TextBox { MaxLength = 7, Width = 92, FontFamily = Theme.Mono };
        hex.TextChanged += (o, e) => { string t = hex.Text.Trim().TrimStart('#'); if (filling || t.Length != 6 || !t.All(Uri.IsHexDigit)) return; Read(t); Draw(false); put?.Invoke(t.ToUpperInvariant()); };
        var pad = new Canvas { Width = W, Height = H }; pad.Children.Add(square); pad.Children.Add(dot); var bar = new Canvas { Width = W, Height = 22, Margin = new Thickness(0, 12, 0, 12) }; Canvas.SetTop(strip, 4); bar.Children.Add(strip); bar.Children.Add(mark);
        var foot = new DockPanel(); say.SetResourceReference(TextBlock.ForegroundProperty, "soft"); DockPanel.SetDock(hex, Dock.Right); foot.Children.Add(hex); foot.Children.Add(say);
        var all = new StackPanel(); foreach (UIElement x in new UIElement[] { title, pad, bar, foot, near, ready }) all.Children.Add(x);
        Child = Theme.Sheet(all, new Thickness(16));
    }
    void Drag(Border b, Action<Point> f)
    {
        void Go(MouseEventArgs e) { var p = e.GetPosition(b); f(new Point(Math.Max(0, Math.Min(1, p.X / b.Width)), Math.Max(0, Math.Min(1, p.Y / b.Height)))); Draw(true); put?.Invoke(Now); }
        b.MouseLeftButtonDown += (o, e) => { b.CaptureMouse(); Go(e); }; b.MouseMove += (o, e) => { if (b.IsMouseCaptured) Go(e); }; b.MouseLeftButtonUp += (o, e) => b.ReleaseMouseCapture();
    }
    string Now { get { var c = Mood.Hsv(h, s, v); return Skin.Hex(c.R, c.G, c.B); } }
    void Read(string code)
    {
        var c = Mood.Of(code); double hi = Math.Max(c.R, Math.Max(c.G, c.B)) / 255.0, lo = Math.Min(c.R, Math.Min(c.G, c.B)) / 255.0;
        v = hi; s = hi == 0 ? 0 : 1 - lo / hi; if (hi > lo) h = Mood.Hsl(c).h;         // a grey keeps the hue that was chosen before
    }
    void Draw(bool text)
    {
        square.Background = new SolidColorBrush(Mood.Hsv(h, 1, 1)); dot.Fill = new SolidColorBrush(Mood.Hsv(h, s, v)); Canvas.SetLeft(dot, s * W - 8); Canvas.SetTop(dot, (1 - v) * H - 8); Canvas.SetLeft(mark, h * W - 4);
        if (text) { filling = true; hex.Text = "#" + Now; filling = false; }
    }
    /// `others` are the character's own colours, so matching one of them takes a single click.
    public void Open(string name, UIElement by, string code, IEnumerable<string> others, Action<string> put)
    {
        IsOpen = false; this.put = null; title.Text = name; say.Text = Lang.L("edit.colourCode"); AutomationProperties.SetName(hex, say.Text); h = 0; Read(code); Draw(true); near.Children.Clear(); ready.Children.Clear(); var own = others.Select(o => o.ToUpperInvariant()).Distinct().Take(8).ToList();
        foreach (var x in own.Concat(Paints))
        {
            string c = x; var b = new Button { Style = (System.Windows.Style)Theme.Styles["bare"], Margin = new Thickness(3), Cursor = Cursors.Hand, Content = Theme.Chip(Mood.Of(c), 22) }; AutomationProperties.SetName(b, "#" + c);
            b.Click += (o, e) => { Read(c); Draw(true); put(c); }; (near.Children.Count < own.Count ? near : ready).Children.Add(b);
        }
        this.put = put; PlacementTarget = by; IsOpen = true;
    }
}

/// The menu of the icon next to the clock, in the same dark look.
sealed class MenuLook : System.Windows.Forms.ToolStripProfessionalRenderer
{
    static readonly System.Drawing.Color Page = System.Drawing.Color.FromArgb(30, 30, 33), Over = System.Drawing.Color.FromArgb(54, 54, 59), Line = System.Drawing.Color.FromArgb(58, 58, 63), Ink = System.Drawing.Color.FromArgb(244, 243, 240), Soft = System.Drawing.Color.FromArgb(160, 159, 164), Gold = System.Drawing.Color.FromArgb(229, 180, 55);
    sealed class Colours : System.Windows.Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color ToolStripDropDownBackground => Page; public override System.Drawing.Color MenuBorder => Line; public override System.Drawing.Color MenuItemBorder => Page;
        public override System.Drawing.Color CheckBackground => Over; public override System.Drawing.Color CheckSelectedBackground => Over; public override System.Drawing.Color CheckPressedBackground => Over; public override System.Drawing.Color ButtonSelectedBorder => Gold;
        public override System.Drawing.Color ImageMarginGradientBegin => Page; public override System.Drawing.Color ImageMarginGradientMiddle => Page; public override System.Drawing.Color ImageMarginGradientEnd => Page;
    }
    public MenuLook() : base(new Colours()) { RoundedEdges = false; }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);
    /// Dresses a menu. Windows 11 rounds its corners as well.
    public static void Dress(System.Windows.Forms.ToolStripDropDown m)
    {
        m.Renderer = new MenuLook(); m.BackColor = Page; m.ForeColor = Ink; m.Font = new System.Drawing.Font("Segoe UI", 9.75f); m.Padding = new System.Windows.Forms.Padding(2, 5, 2, 5);
        void Round() { int r = 2; DwmSetWindowAttribute(m.Handle, 33, ref r, 4); } if (m.IsHandleCreated) Round(); m.HandleCreated += (o, e) => Round();
    }
    protected override void OnRenderMenuItemBackground(System.Windows.Forms.ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return; var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; var r = new System.Drawing.Rectangle(4, 1, e.Item.Width - 9, e.Item.Height - 3); const int d = 12;
        using (var p = new System.Drawing.Drawing2D.GraphicsPath()) using (var b = new System.Drawing.SolidBrush(Over)) { p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); g.FillPath(b, p); }
    }
    protected override void OnRenderItemText(System.Windows.Forms.ToolStripItemTextRenderEventArgs e) { bool keys = e.Item is System.Windows.Forms.ToolStripMenuItem i && e.Text == i.ShortcutKeyDisplayString; e.TextColor = keys || !e.Item.Enabled ? Soft : Ink; base.OnRenderItemText(e); }
    protected override void OnRenderArrow(System.Windows.Forms.ToolStripArrowRenderEventArgs e) { e.ArrowColor = Soft; base.OnRenderArrow(e); }
    protected override void OnRenderSeparator(System.Windows.Forms.ToolStripSeparatorRenderEventArgs e) { using (var p = new System.Drawing.Pen(Line)) e.Graphics.DrawLine(p, 10, e.Item.Height / 2, e.Item.Width - 12, e.Item.Height / 2); }
    protected override void OnRenderItemCheck(System.Windows.Forms.ToolStripItemImageRenderEventArgs e)
    {
        if (e.Item.Image != null) { base.OnRenderItemCheck(e); return; }
        var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; var r = e.ImageRectangle; float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f, k = r.Width / 28f;
        using (var p = new System.Drawing.Pen(Gold, 1.8f)) g.DrawLines(p, new[] { new System.Drawing.PointF(x - 6 * k, y), new System.Drawing.PointF(x - 1.5f * k, y + 4.5f * k), new System.Drawing.PointF(x + 6.5f * k, y - 5 * k) });
    }
}

/// Everything the window's controls look like.
static class Theme
{
    /// The fonts of the chosen language come after Windows' own.
    public static FontFamily Text => new FontFamily("Segoe UI Variable Text, " + Lang.Font); public static FontFamily Display => new FontFamily("Segoe UI Variable Display, " + Lang.Font);
    public static readonly FontFamily Mono = new FontFamily("Cascadia Mono, Consolas");
    /// Some people turn animations off in Windows.
    public static bool Still => !SystemParameters.ClientAreaAnimation;

    public static Border Chip(Color c, double size) { var b = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = new SolidColorBrush(c), BorderThickness = new Thickness(1.5) }; b.SetResourceReference(Border.BorderBrushProperty, "ring"); return b; }
    /// The box that menus and the colour picker sit in.
    public static FrameworkElement Sheet(UIElement child, Thickness padding)
    {
        Border Box() { var b = new Border { CornerRadius = new CornerRadius(14), Margin = new Thickness(18) }; b.SetResourceReference(Border.BackgroundProperty, "field"); return b; }
        var under = Box(); under.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = 0.5 }; var on = Box(); on.Padding = padding; on.BorderThickness = new Thickness(1); on.SetResourceReference(Border.BorderBrushProperty, "raised"); on.Child = child;
        var g = new Grid(); g.SetResourceReference(TextElementForeground, "ink"); g.Children.Add(under); g.Children.Add(on); return g;
    }
    static readonly DependencyProperty TextElementForeground = System.Windows.Documents.TextElement.ForegroundProperty;

    public static readonly ResourceDictionary Styles = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-3' CornerRadius='12' BorderThickness='2' BorderBrush='{DynamicResource accent}'/></ControlTemplate></Setter.Value></Setter></Style>

  <Style x:Key='pill' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='Background' Value='{DynamicResource field}'/><Setter Property='FontSize' Value='13'/><Setter Property='Height' Value='34'/><Setter Property='Padding' Value='14,0'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid x:Name='g'><Border Background='{TemplateBinding Background}' CornerRadius='10'/><Border x:Name='o' CornerRadius='10' Background='White' Opacity='0'/><ContentPresenter Margin='{TemplateBinding Padding}' VerticalAlignment='Center' HorizontalAlignment='Center'/></Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='.09' Duration='0:0:.12'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:.2'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='g' Property='Opacity' Value='.72'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='g' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='primary' TargetType='Button' BasedOn='{StaticResource pill}'><Setter Property='Background' Value='{DynamicResource accent}'/><Setter Property='Foreground' Value='{DynamicResource onaccent}'/><Setter Property='FontWeight' Value='SemiBold'/></Style>
  <Style x:Key='move' TargetType='Button' BasedOn='{StaticResource pill}'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='{DynamicResource soft}'/><Setter Property='Height' Value='30'/><Setter Property='Padding' Value='11,0'/>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger><Trigger Property='Tag' Value='on'><Setter Property='Background' Value='{DynamicResource accent}'/><Setter Property='Foreground' Value='{DynamicResource onaccent}'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger></Style.Triggers>
  </Style>
  <Style x:Key='seg' TargetType='Button' BasedOn='{StaticResource pill}'>
    <Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='{DynamicResource soft}'/>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger><Trigger Property='Tag' Value='on'><Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger></Style.Triggers>
  </Style>
  <Style x:Key='bare' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource soft}'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Background='Transparent'><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger></Style.Triggers>
  </Style>
  <Style x:Key='tile' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource soft}'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid><Border CornerRadius='14' Background='{TemplateBinding Background}'/><Border x:Name='o' CornerRadius='14' Background='White' Opacity='0'/><ContentPresenter x:Name='c'><ContentPresenter.RenderTransform><TranslateTransform/></ContentPresenter.RenderTransform></ContentPresenter><Border x:Name='r' CornerRadius='14' BorderThickness='2' BorderBrush='{DynamicResource accent}' Opacity='0'/></Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
          <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='.06' Duration='0:0:.14'/><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.Y)' To='-3' Duration='0:0:.18'><DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction></DoubleAnimation></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:.2'/><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.Y)' To='0' Duration='0:0:.2'/></Storyboard></BeginStoryboard></Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='r' Property='BorderBrush' Value='{DynamicResource ink}'/><Setter TargetName='r' Property='Opacity' Value='1'/></Trigger>
        <Trigger Property='Tag' Value='on'><Setter TargetName='r' Property='BorderBrush' Value='{DynamicResource accent}'/><Setter TargetName='r' Property='Opacity' Value='1'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger><Trigger Property='Tag' Value='on'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger></Style.Triggers>
  </Style>

  <Style x:Key='choice' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource soft}'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid><Border CornerRadius='11' Background='{DynamicResource field}'/><Border x:Name='o' CornerRadius='11' Background='White' Opacity='0'/><ContentPresenter/><Border x:Name='r' CornerRadius='11' BorderThickness='2' BorderBrush='{DynamicResource accent}' Opacity='0'/></Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='.08' Duration='0:0:.12'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='o' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:.2'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='r' Property='BorderBrush' Value='{DynamicResource ink}'/><Setter TargetName='r' Property='Opacity' Value='1'/></Trigger>
        <Trigger Property='Tag' Value='on'><Setter TargetName='r' Property='BorderBrush' Value='{DynamicResource accent}'/><Setter TargetName='r' Property='Opacity' Value='1'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger><Trigger Property='Tag' Value='on'><Setter Property='Foreground' Value='{DynamicResource ink}'/></Trigger></Style.Triggers>
  </Style>
  <Style TargetType='ToolTip'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='{DynamicResource raised}' CornerRadius='7' Padding='9,5'><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <DockPanel x:Name='g' Background='Transparent' MinHeight='34'>
        <Grid DockPanel.Dock='Right' Width='40' Height='24' Margin='10,0,0,0'><Border CornerRadius='12' Background='{DynamicResource raised}'/><Border x:Name='a' CornerRadius='12' Background='{DynamicResource accent}' Opacity='0'/>
          <Ellipse x:Name='k' Width='18' Height='18' Fill='White' HorizontalAlignment='Left' Margin='3,0,0,0'><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse></Grid>
        <ContentPresenter VerticalAlignment='Center'/></DockPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'>
          <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='a' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:.16'/><DoubleAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.X)' To='16' Duration='0:0:.18'><DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction></DoubleAnimation></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='a' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:.16'/><DoubleAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.X)' To='0' Duration='0:0:.18'><DoubleAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></DoubleAnimation.EasingFunction></DoubleAnimation></Storyboard></BeginStoryboard></Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='g' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style x:Key='part' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='IsTabStop' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent' Height='24'><Border Background='{TemplateBinding Background}' Height='4' CornerRadius='2'/></Border></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='Height' Value='24'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Track x:Name='PART_Track'>
      <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Background='{DynamicResource accent}' Style='{StaticResource part}'/></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Background='{DynamicResource raised}' Style='{StaticResource part}'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Width='18' Height='18'><Thumb.Template><ControlTemplate TargetType='Thumb'>
        <Ellipse x:Name='e' Fill='White' Stroke='{DynamicResource panel}' StrokeThickness='2' RenderTransformOrigin='.5,.5'><Ellipse.RenderTransform><ScaleTransform/></Ellipse.RenderTransform></Ellipse>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='e' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.15' Duration='0:0:.12'/><DoubleAnimation Storyboard.TargetName='e' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.15' Duration='0:0:.12'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='e' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Duration='0:0:.15'/><DoubleAnimation Storyboard.TargetName='e' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Duration='0:0:.15'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger></ControlTemplate.Triggers>
      </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='CaretBrush' Value='{DynamicResource ink}'/><Setter Property='SelectionBrush' Value='{DynamicResource accent}'/><Setter Property='Height' Value='34'/><Setter Property='Padding' Value='9,0'/><Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' Background='{DynamicResource page}' BorderBrush='{DynamicResource raised}' BorderThickness='1' CornerRadius='9'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource accent}'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <ControlTemplate x:Key='open' TargetType='ToggleButton'><Border x:Name='b' Background='{DynamicResource field}' BorderThickness='1' BorderBrush='{DynamicResource raised}' CornerRadius='9'><Path Data='M0,0 L4.5,4.5 L9,0' Stroke='{DynamicResource soft}' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,1,12,0'/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource raised}'/></Trigger></ControlTemplate.Triggers></ControlTemplate>
  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='Height' Value='34'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/><Setter Property='MaxDropDownHeight' Value='340'/><Setter Property='ScrollViewer.HorizontalScrollBarVisibility' Value='Disabled'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'><Grid>
      <ToggleButton Template='{StaticResource open}' Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'/>
      <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='12,0,30,0' VerticalAlignment='Center'/>
      <Popup x:Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade' Placement='Bottom' HorizontalOffset='-14' VerticalOffset='-8'>
        <Grid MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'><Border Margin='14' CornerRadius='12' Background='{DynamicResource field}'><Border.Effect><DropShadowEffect BlurRadius='14' ShadowDepth='4' Direction='270' Opacity='.5'/></Border.Effect></Border>
          <Border Margin='14' CornerRadius='12' Background='{DynamicResource field}' BorderBrush='{DynamicResource raised}' BorderThickness='1' Padding='5'><ScrollViewer MaxHeight='{TemplateBinding MaxDropDownHeight}' VerticalScrollBarVisibility='Auto'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer></Border></Grid>
      </Popup></Grid>
      <ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='{DynamicResource ink}'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border x:Name='b' Background='Transparent' CornerRadius='8' Padding='10,7'><DockPanel><Path x:Name='v' Visibility='Hidden' DockPanel.Dock='Right' Data='M0,4 L3.5,7.5 L10,0' Stroke='{DynamicResource accent}' StrokeThickness='1.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round' VerticalAlignment='Center' Margin='14,0,2,0'/><ContentPresenter/></DockPanel></Border>
      <ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter TargetName='v' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource raised}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <ControlTemplate x:Key='shelf' TargetType='ScrollViewer'><Grid><Grid.RowDefinitions><RowDefinition/><RowDefinition Height='Auto'/></Grid.RowDefinitions><Grid x:Name='edges'><ScrollContentPresenter x:Name='PART_ScrollContentPresenter' CanContentScroll='{TemplateBinding CanContentScroll}'/></Grid><ScrollBar x:Name='PART_HorizontalScrollBar' Grid.Row='1' Margin='28,0' Orientation='Horizontal' Maximum='{TemplateBinding ScrollableWidth}' ViewportSize='{TemplateBinding ViewportWidth}' Value='{Binding HorizontalOffset, Mode=OneWay, RelativeSource={RelativeSource TemplatedParent}}' Visibility='{TemplateBinding ComputedHorizontalScrollBarVisibility}'/></Grid></ControlTemplate>
  <Style x:Key='blank' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='IsTabStop' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='grip' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Border Background='Transparent'><Border x:Name='b' CornerRadius='3' Margin='1' Background='{DynamicResource ink}' Opacity='.16'/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='.32'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='b' Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/><Setter Property='MinWidth' Value='0'/><Setter Property='MinHeight' Value='0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Style='{StaticResource blank}'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Style='{StaticResource blank}'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource grip}'/></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter Property='Width' Value='Auto'/><Setter Property='Height' Value='8'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageLeftCommand' Style='{StaticResource blank}'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageRightCommand' Style='{StaticResource blank}'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource grip}'/></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Trigger></Style.Triggers>
  </Style>
</ResourceDictionary>");
}
