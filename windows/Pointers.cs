using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

/// One pointer to draw. The place that is clicked is always (0, 0); one unit is one pixel on a screen without zoom.
sealed class PointerDesign
{
    public string id, main, second, rim = "FFFFFF"; public double line = 1.3, glow, shadow = 0.35, speed = 0.5;
    public float lean = -42, reach;     // reach: how far it goes in every direction, for those clicked in their middle
    public bool moves = true; public Action<PointerInk, float> draw;
}

/// What Windows shows a pointer for. The numbers are Windows' own.
enum PointerState { arrow = 32512, text = 32513, busy = 32514, precise = 32515, nwse = 32642, nesw = 32643, we = 32644, ns = 32645, move = 32646, no = 32648, link = 32649, starting = 32650, help = 32651, drag = 0 }

/// Paints in units, in the three colours of the pointer.
sealed class PointerInk
{
    public Graphics g; public Color main, second, rim; public bool hard;       // hard: without soft corners
    public static Color Mix(Color a, Color b, double t) { t = Math.Max(0, Math.Min(1, t)); int M(int x, int y) => (int)Math.Round(x + (y - x) * t); return Color.FromArgb(M(a.A, b.A), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B)); }
    public static Color Light(Color c, double t) => Mix(c, Color.White, t);
    public static Color Dark(Color c, double t) => Mix(c, Color.FromArgb(c.A, 14, 12, 28), t);
    public static Color Fade(Color c, double a) => Color.FromArgb((int)Math.Round(255 * Math.Max(0, Math.Min(1, a))), c);

    static PointF[] Points(float[] p) => Enumerable.Range(0, p.Length / 2).Select(i => new PointF(p[2 * i], p[2 * i + 1])).ToArray();
    public static GraphicsPath Poly(params float[] p) { var g = new GraphicsPath(); g.AddPolygon(Points(p)); return g; }
    /// Curves: a start, then three points for every piece.
    public static GraphicsPath Curve(params float[] p) { var g = new GraphicsPath(); g.AddBeziers(Points(p)); return g; }
    public static GraphicsPath Oval(float x, float y, float rx, float ry) { var g = new GraphicsPath(); g.AddEllipse(x - rx, y - ry, 2 * rx, 2 * ry); return g; }
    public static GraphicsPath Star(float x, float y, float r, float inner, int n)
    {
        var p = new float[4 * n]; for (int i = 0; i < 2 * n; i++) { double a = Math.PI * i / n, q = i % 2 == 0 ? r : r * inner; p[2 * i] = x + (float)(Math.Sin(a) * q); p[2 * i + 1] = y - (float)(Math.Cos(a) * q); }
        return Poly(p);
    }
    /// `round` softens the corners by making the shape that much bigger.
    public void Fill(GraphicsPath p, Color c, float round = 0) { using (var b = new SolidBrush(c)) Fill(p, b, round); }
    /// From one colour at the height y0 to another at y1.
    public void Fill(GraphicsPath p, Color top, Color bottom, float y0, float y1, float round = 0) { using (var b = new LinearGradientBrush(new PointF(0, y0 - 0.5f), new PointF(0, y1 + 0.5f), top, bottom) { WrapMode = WrapMode.TileFlipXY }) Fill(p, b, round); }
    void Fill(GraphicsPath p, Brush b, float round) { g.FillPath(b, p); if (round > 0) using (var e = new Pen(b, round) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(e, p); p.Dispose(); }
    static Pen Round(Color c, float w) => new Pen(c, w) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
    public void Line(GraphicsPath p, Color c, float w) { using (var e = Round(c, w)) g.DrawPath(e, p); p.Dispose(); }
    public void Line(Color c, float w, params float[] p) { using (var e = Round(c, w)) g.DrawLines(e, Points(p)); }
    public void Arc(Color c, float w, float r, double from, double sweep) { using (var e = Round(c, w)) g.DrawArc(e, -r, -r, 2 * r, 2 * r, (float)from, (float)sweep); }
    /// A four-pointed glint. At size 0 it is gone.
    public void Glint(float x, float y, double size, Color c) { if (size > 0.25) Fill(Star(x, y, (float)size, 0.24f, 4), c); }
    public void Inside(GraphicsPath p, Action a) { var s = g.Save(); g.SetClip(p, CombineMode.Intersect); a(); g.Restore(s); p.Dispose(); }
    public void Turned(double degrees, Action a) { var s = g.Save(); g.RotateTransform((float)degrees); a(); g.Restore(s); }
    public void Scaled(double x, double y, Action a) { var s = g.Save(); g.ScaleTransform((float)x, (float)y); a(); g.Restore(s); }
}

/// The pointers one can choose. `t` runs from 0 to 1 and begins again, so everything has to come back to where it was.
static class Pointers
{
    static double Wave(double t, double phase = 0) => Math.Sin(2 * Math.PI * (t + phase));
    /// Swells to 1 at the moment `at` and is gone again soon.
    static double Blink(double t, double at, double width = 0.22) { double d = Math.Abs((t - at + 1.5) % 1 - 0.5); return d > width ? 0 : 0.5 + 0.5 * Math.Cos(Math.PI * d / width); }
    static Color Mix(Color a, Color b, double t) => PointerInk.Mix(a, b, t);
    static Color Light(Color c, double t) => PointerInk.Light(c, t);
    static Color Dark(Color c, double t) => PointerInk.Dark(c, t);
    static Color Fade(Color c, double t) => PointerInk.Fade(c, t);
    static GraphicsPath Poly(params float[] p) => PointerInk.Poly(p);
    static GraphicsPath Curve(params float[] p) => PointerInk.Curve(p);
    static GraphicsPath Oval(float x, float y, float rx, float ry) => PointerInk.Oval(x, y, rx, ry);
    static GraphicsPath Star(float x, float y, float r, float inner, int n) => PointerInk.Star(x, y, r, inner, n);
    static readonly int[] Sides = { -1, 1 }; static readonly Color Night = Color.FromArgb(26, 24, 42);

    // Those that lean are drawn pointing straight up, with their tip at (0, 0), and are turned afterwards.
    public static readonly PointerDesign[] All =
    {
        new PointerDesign { id = "dot", main = "404040", second = "404040", line = 1.5, shadow = 0, lean = 0, reach = 3, moves = false, draw = (k, t) => k.Fill(Oval(0, 0, 3, 3), k.main) },
        new PointerDesign { id = "arrow", main = "FF5A6E", second = "FFB45C", lean = 0, moves = false, draw = Arrow },
        new PointerDesign { id = "neon", main = "19F0FF", second = "FF3DBB", rim = "0B1030", line = 0, glow = 0.8, shadow = 0, lean = 0, draw = Neon },
        new PointerDesign { id = "pixel", main = "5BE37D", second = "1E9E6A", rim = "14162A", line = 0, lean = 0, draw = Pixel },
        new PointerDesign { id = "cross", main = "42FF9B", second = "FF4B5C", rim = "101318", line = 1.1, shadow = 0.15, lean = 0, reach = 12, draw = Cross },
        new PointerDesign { id = "target", main = "38D8FF", second = "FF5C8A", rim = "0C1226", line = 0.9, glow = 0.35, shadow = 0, lean = 0, reach = 15, draw = Target },
        new PointerDesign { id = "shuriken", main = "66708A", second = "F03E54", lean = 0, reach = 14, draw = Shuriken },
        new PointerDesign { id = "katana", main = "D7263D", second = "DCE7F5", glow = 0.15, draw = Katana },
        new PointerDesign { id = "wand", main = "FFD23F", second = "8E5BFF", glow = 0.4, draw = Wand },
        new PointerDesign { id = "comet", main = "FFE14D", second = "4F8BFF", glow = 0.45, draw = Comet },
        new PointerDesign { id = "cupid", main = "FF3F74", second = "FFC2D1", glow = 0.2, draw = Cupid },
        new PointerDesign { id = "bolt", main = "FFD400", second = "FF8A00", glow = 0.5, draw = Bolt },
        new PointerDesign { id = "flame", main = "FF5B1F", second = "FFD23F", rim = "FFF4E0", glow = 0.5, draw = Flame },
        new PointerDesign { id = "crystal", main = "7C6BFF", second = "6FE7FF", glow = 0.3, draw = Crystal },
        new PointerDesign { id = "rocket", main = "FF4757", second = "F2F5FB", rim = "2A2F45", line = 1, draw = Rocket },
        new PointerDesign { id = "planet", main = "FF9E5E", second = "7FE0FF", rim = "2B1F52", line = 1, glow = 0.25, shadow = 0.2, lean = 0, reach = 14, draw = Planet },
        new PointerDesign { id = "portal", main = "9B5CFF", second = "2FE6FF", rim = "150B33", line = 0.6, glow = 0.6, shadow = 0, lean = 0, reach = 13, draw = Portal },
        new PointerDesign { id = "paw", main = "F7B267", second = "FF8FA8", lean = -36, draw = Paw },
        new PointerDesign { id = "fish", main = "FF8A3D", second = "FFF3E2", draw = Fish },
        new PointerDesign { id = "mouse", main = "A9B2C3", second = "FF9FB2", draw = Mouse },
    };
    public static PointerDesign Find(string id) => All.FirstOrDefault(x => x.id == id) ?? All[0];

    // ---- the same pointer in other states
    /// These point somewhere or stand for a place, so they are drawn around it and never turned.
    public static bool Alone(PointerState s) => s == PointerState.busy || s == PointerState.text || s == PointerState.precise || s >= PointerState.nwse && s <= PointerState.move;
    /// The things that can be switched on and off, and what belongs to each.
    public static readonly (string id, PointerState[] states)[] Groups =
    {
        ("link", new[] { PointerState.link }), ("busy", new[] { PointerState.busy }), ("starting", new[] { PointerState.starting }), ("drag", new[] { PointerState.drag }),
        ("size", new[] { PointerState.move, PointerState.we, PointerState.ns, PointerState.nwse, PointerState.nesw }), ("text", new[] { PointerState.text }), ("precise", new[] { PointerState.precise }), ("no", new[] { PointerState.no }), ("help", new[] { PointerState.help }),
    };
    static readonly Color Red = Color.FromArgb(235, 52, 74);
    /// Where the middle of the drawing is, seen from the place that is clicked.
    static PointF Middle(PointerDesign d) => d.reach > 0 ? new PointF(0, 0) : d.lean != 0 ? new PointF(0, 15) : new PointF(7, 11);

    /// `t` moves the pointer itself, `turn` what is added to it: that goes round even when the pointer stands still.
    public static void Draw(PointerInk k, PointerDesign d, PointerState state, float t, float turn, double tilt)
    {
        if (!Alone(state))
        {
            k.Turned(tilt + d.lean, () => d.draw(k, t)); if (state == PointerState.arrow) return;
            // Over a link three little lines say that there is something to click.
            if (state == PointerState.link) { float near = d.reach > 0 ? d.reach + 3 : 5; k.Turned(tilt, () => { foreach (int a in new[] { -90, -135, 180 }) { float x = (float)Math.Cos(a * Math.PI / 180), y = (float)Math.Sin(a * Math.PI / 180); k.Line(k.main, 2, x * near, y * near, x * (near + 3.6f), y * (near + 3.6f)); } }); return; }
            // Everything else is a small sign beside it, which stays upright.
            var at = d.reach > 0 ? new PointF(d.reach * 0.72f + 7, d.reach * 0.72f + 7) : d.lean != 0 ? new PointF(21, 3) : new PointF(18.5f, 23.5f); double r = tilt * Math.PI / 180; var old = k.g.Save();
            k.g.TranslateTransform((float)(at.X * Math.Cos(r) - at.Y * Math.Sin(r)), (float)(at.X * Math.Sin(r) + at.Y * Math.Cos(r))); var mode = k.g.CompositingMode;
            k.g.CompositingMode = CompositingMode.SourceCopy; k.Fill(Oval(0, 0, 7.6f, 7.6f), Color.Transparent); k.g.CompositingMode = mode;      // a gap around it, which the outline fills
            if (d.id == "pixel" && state != PointerState.help) Blocks(k, q => Sign(q, state, turn)); else Sign(k, state, turn); k.g.Restore(old); return;
        }
        if (d.id == "pixel") { Blocks(k, q => Around(q, d, state, t, turn)); return; }
        Around(k, d, state, t, turn);
    }
    static void Sign(PointerInk k, PointerState state, float turn)
    {
        if (state == PointerState.starting) Ring(k, 4.6f, 2.5f, turn);
        else if (state == PointerState.drag)
        {
            // The six dots things are taken hold of by, swinging a little.
            if (k.hard) k.g.TranslateTransform(0, 1.45f * (float)Math.Round(0.7 * Wave(turn))); k.Turned(k.hard ? 0 : 11 * Wave(turn), () => { k.Fill(Poly(-3.4f, -4, 3.4f, -4, 3.4f, 4, -3.4f, 4), k.main, k.hard ? 1.6f : 3); foreach (int x in Sides) for (int y = -1; y < 2; y++) k.Fill(Oval(x * 1.7f, y * 2.9f, 0.95f, 0.95f), On(k.main)); });
        }
        else if (state == PointerState.no) { k.Fill(Oval(0, 0, 5.4f, 5.4f), Color.White); k.Line(Oval(0, 0, 4.8f, 4.8f), Red, 2.2f); k.Line(Red, 2.2f, -3.3f, -3.3f, 3.3f, 3.3f); }
        else { float up = 0.7f * (float)Wave(turn); k.g.TranslateTransform(0, up); k.Fill(Oval(0, 0, 6, 6), k.main); var ink = On(k.main); k.Line(Curve(-2.1f, -1.5f, -2.1f, -4.6f, 2.3f, -4.4f, 2.1f, -1.5f, 1.9f, 0.2f, 0, 0, 0, 1.5f), ink, 1.5f); k.Fill(Oval(0, 3.7f, 1, 1), ink); }
    }
    static double Lightness(Color c) => 0.3 * c.R + 0.59 * c.G + 0.11 * c.B;
    static Color On(Color c) => Lightness(c) > 165 ? Night : Color.White;
    /// A ring that goes from one colour to the other and turns.
    static void Ring(PointerInk k, float r, float w, float turn) => k.Turned(360 * turn, () => { const int n = 24; for (int i = 0; i < n; i++) { double u = i / (n - 1.0); k.Arc(Mix(k.second, k.main, u), w * (float)(0.45 + 0.55 * u), r, 285 * u, 285.0 / n); } });
    static void Around(PointerInk k, PointerDesign d, PointerState state, float t, float turn)
    {
        bool tube = d.id == "neon"; void Body(GraphicsPath p, float y0, float y1)
        {
            if (!tube) { k.Fill(p, k.main, Mix(k.main, k.second, 0.55), y0, y1, k.hard ? 0 : 1); return; }
            k.Fill((GraphicsPath)p.Clone(), Color.FromArgb(150, 10, 12, 34)); k.Line((GraphicsPath)p.Clone(), Mix(k.main, k.second, 0.15), 2.2f); k.Line(p, Fade(Color.White, 0.8), 0.7f);
        }
        var thin = Lightness(k.main) > 150 && Lightness(k.rim) > 170 && !tube ? Dark(k.main, 0.3) : k.main;      // thin lines need more contrast
        float push = 1.1f * (float)(0.5 + 0.5 * Wave(t));
        switch (state)
        {
            case PointerState.busy: Ring(k, 14, 3.4f, turn); var m = Middle(d); k.Scaled(d.reach > 0 ? 8.6 / Math.Max(d.reach, 6) : 0.56, d.reach > 0 ? 8.6 / Math.Max(d.reach, 6) : 0.56, () => k.Turned(d.lean, () => { k.g.TranslateTransform(-m.X, -m.Y); d.draw(k, t); })); break;
            case PointerState.text: k.Line(thin, 1.7f, 0, -8, 0, 8); foreach (int s in Sides) k.Line(Curve(-3.4f, s * 9.8f, -1.4f, s * 9.8f, 0, s * 9.2f, 0, s * 7.6f, 0, s * 9.2f, 1.4f, s * 9.8f, 3.4f, s * 9.8f), thin, 1.7f); break;
            case PointerState.precise: for (int i = 0; i < 4; i++) k.Turned(90 * i, () => k.Line(thin, 1.4f, 3.4f, 0, 11, 0)); k.Fill(Oval(0, 0, 0.8f, 0.8f), k.second); break;
            case PointerState.move:
                if (k.hard) push = 0;
                for (int i = 0; i < 4; i++) k.Turned(90 * i, () => Body(Poly(4 + push, -1.1f, 6.8f + push, -1.1f, 6.8f + push, -4.4f, 12 + push, 0, 6.8f + push, 4.4f, 6.8f + push, 1.1f, 4 + push, 1.1f), -4, 4)); k.Fill(Oval(0, 0, 1.9f, 1.9f), k.second); break;
            default:
                k.Turned(state == PointerState.we ? 0 : state == PointerState.ns ? 90 : state == PointerState.nwse ? 45 : -45, () => { float e = 11.4f + push, h = 5.8f + push; Body(Poly(-e, 0, -h, -4.3f, -h, -1.3f, h, -1.3f, h, -4.3f, e, 0, h, 4.3f, h, 1.3f, -h, 1.3f, -h, 4.3f), -4, 4); if (!tube) k.Fill(Poly(-1.3f, -1.9f, 1.3f, -1.9f, 1.3f, 1.9f, -1.3f, 1.9f), k.second, 0.8f); }); break;
        }
    }
    /// The 8-bit pointer's other states: the same shapes, made of its big square pixels with its dark edge.
    static void Blocks(PointerInk k, Action<PointerInk> draw)
    {
        const float z = 1.45f; const int n = 41; const int mid = n / 2;
        using (var b = new Bitmap(n, n))
        {
            using (var g = Graphics.FromImage(b)) { g.PixelOffsetMode = PixelOffsetMode.Half; g.SmoothingMode = SmoothingMode.None; g.TranslateTransform(mid + 0.5f, mid + 0.5f); g.ScaleTransform(1 / z, 1 / z); draw(new PointerInk { g = g, main = k.main, second = k.second, rim = k.rim, hard = true }); }
            var old = k.g.SmoothingMode; k.g.SmoothingMode = SmoothingMode.None; bool On(int x, int y) => x >= 0 && y >= 0 && x < n && y < n && b.GetPixel(x, y).A > 110;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { bool on = On(x, y); if (!on && !On(x - 1, y) && !On(x + 1, y) && !On(x, y - 1) && !On(x, y + 1)) continue; using (var q = new SolidBrush(on ? Color.FromArgb(255, b.GetPixel(x, y)) : k.rim)) k.g.FillRectangle(q, (x - mid - 0.5f) * z, (y - mid - 0.5f) * z, z + 0.02f, z + 0.02f); }
            k.g.SmoothingMode = old;
        }
    }

    static void Arrow(PointerInk k, float t)
    {
        GraphicsPath A() => Poly(1, 1, 1, 18.6f, 5.4f, 15, 8.6f, 21.8f, 12, 20.2f, 8.9f, 13.6f, 14.6f, 13.3f);
        k.Fill(A(), k.main, k.second, 1, 20, 2); k.Inside(A(), () => k.Fill(Poly(1.6f, 3, 1.6f, 15.8f, 3.6f, 14.2f, 3.6f, 5), Fade(Color.White, 0.4)));
    }
    static void Neon(PointerInk k, float t)
    {
        GraphicsPath A() => Poly(1.2f, 1.2f, 1.2f, 21, 6.6f, 15.8f, 15.2f, 15.4f); double beat = 0.5 + 0.5 * Wave(t);
        k.Fill(A(), Color.FromArgb(150, 10, 12, 34)); k.Line(A(), Mix(k.main, k.second, 0.1 + 0.15 * beat), 2.6f);
        using (var p = A()) k.Line(Mix(k.main, k.second, 0.95), 2.6f, Along(p.PathPoints, t, 0.36));       // the other colour runs around it
        k.Line(A(), Fade(Color.White, 0.6 + 0.3 * beat), 0.8f);
    }
    /// The part of a closed line that begins at `from` (0 to 1) and goes on for `length` of it.
    static float[] Along(PointF[] p, double from, double length)
    {
        int n = p.Length; var at = new double[n + 1]; for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; at[i + 1] = at[i] + M.hypot(b.X - a.X, b.Y - a.Y); }
        var o = new List<float>(); for (int j = 0; j <= 48; j++)
        {
            double s = (from + length * j / 48) % 1 * at[n]; int i = 0; while (i < n - 1 && at[i + 1] < s) i++; float f = (float)((s - at[i]) / (at[i + 1] - at[i])); var a = p[i]; var b = p[(i + 1) % n];
            o.Add(a.X + (b.X - a.X) * f); o.Add(a.Y + (b.Y - a.Y) * f);
        }
        return o.ToArray();
    }
    static readonly string[] Grid = { "#", "##", "#o#", "#oo#", "#oox#", "#ooox#", "#oooox#", "#ooooox#", "#oooooox#", "#ooooooox#", "#ooooox####", "#oo#oox#", "#o# #oox#", "##  #oox#", "#    #oox#", "     #oox#", "      ##" };
    static void Pixel(PointerInk k, float t)
    {
        const float z = 1.45f; var old = k.g.SmoothingMode; k.g.SmoothingMode = SmoothingMode.None; int shine = (int)(t * 34) - 4;
        for (int y = 0; y < Grid.Length; y++) for (int x = 0; x < Grid[y].Length; x++)
            {
                char c = Grid[y][x]; if (c == ' ') continue; int d = x + y - shine;
                using (var b = new SolidBrush(c == '#' ? k.rim : d == 0 || d == 1 ? Light(k.main, 0.75) : c == 'x' ? k.second : x == 1 ? Light(k.main, 0.35) : k.main)) k.g.FillRectangle(b, x * z, y * z, z + 0.02f, z + 0.02f);
            }
        k.g.SmoothingMode = old;
    }
    static void Cross(PointerInk k, float t)
    {
        float gap = 4.2f + 1.6f * (float)(0.5 - 0.5 * Wave(t, 0.25)); for (int i = 0; i < 4; i++) k.Turned(90 * i, () => k.Fill(Poly(gap, -0.95f, gap + 6.4f, -0.95f, gap + 6.4f, 0.95f, gap, 0.95f), k.main));
        k.Fill(Oval(0, 0, 1.3f, 1.3f), k.second);
    }
    static void Target(PointerInk k, float t)
    {
        for (int i = 0; i < 3; i++) { k.Arc(k.main, 1.7f, 11.2f, 120 * (i + t), 78); k.Turned(120 * (i + t) + 9, () => k.Fill(Poly(0, -12.6f, -1.8f, -15.6f, 1.8f, -15.6f), k.main)); }
        for (int i = 0; i < 4; i++) k.Arc(k.second, 1.6f, 7, 45 + 90 * (i - t) - 17, 34); k.Fill(Oval(0, 0, 1.4f, 1.4f), Light(k.main, 0.6));
    }
    static void Shuriken(PointerInk k, float t) => k.Turned(90 * t, () =>
    {
        for (int i = 0; i < 4; i++) k.Turned(90 * i, () => { k.Fill(Curve(0, -14, -0.6f, -9, -2.6f, -6, -5, -4.2f, -3, -2, -1, -1, 0, 0), Light(k.main, 0.45)); k.Fill(Curve(0, -14, 1.4f, -9, 3, -6, 4.2f, -5, 3, -3, 1, -1, 0, 0), Dark(k.main, 0.25)); });
        k.Fill(Oval(0, 0, 4.7f, 4.7f), k.main); k.Line(Oval(0, 0, 3.4f, 3.4f), k.second, 1.7f); k.Fill(Oval(0, 0, 1.6f, 1.6f), Dark(k.main, 0.75));
    });
    static void Katana(PointerInk k, float t)
    {
        GraphicsPath B() => Curve(0, 0, 2.4f, 3, 3.4f, 9, 2.9f, 15, 2.6f, 19, 1.9f, 22, 1.1f, 25.4f, 0.4f, 25.4f, -0.4f, 25.4f, -1.1f, 25.4f, 0.2f, 19, 0.9f, 10, 0, 0);      // long, slim and a little bent
        k.Fill(B(), Light(k.second, 0.3), Dark(k.second, 0.08), 0, 25, 0.8f);
        k.Inside(B(), () => { k.Fill(Curve(0, 0, 0.9f, 10, 0.6f, 19, -0.5f, 25.4f, -1, 25.4f, -1.6f, 25.4f, -2.4f, 25.4f, -2.4f, 19, -1.6f, 8, 0, 0), Dark(k.second, 0.4)); float y = -6 + 40 * t; k.Fill(Poly(-4, y, 5, y - 3, 5, y, -4, y + 3), Color.White); });
        k.Fill(Oval(0, 26, 3.7f, 1.4f), Color.FromArgb(255, 214, 110), Color.FromArgb(190, 132, 40), 24, 28); k.Fill(Poly(-1.1f, 27.6f, 1.1f, 27.6f, 0.5f, 36, -1.7f, 36), k.main, 0.7f);
        for (int i = 0; i < 3; i++) { float y = 27.8f + 2.7f * i, x = -0.2f * i; k.Fill(Poly(x, y, x + 1, y + 1.35f, x, y + 2.7f, x - 1, y + 1.35f), Light(k.second, 0.2)); }
        k.Fill(Oval(-0.6f, 36.3f, 1.8f, 0.9f), Dark(k.main, 0.35));
    }
    static void Wand(PointerInk k, float t)
    {
        k.Fill(Poly(-1.3f, 3, 1.3f, 3, 1.7f, 28, -1.7f, 28), Light(k.second, 0.2), Dark(k.second, 0.3), 0, 28, 0.6f); k.Fill(Poly(-1.5f, 10.6f, 1.5f, 10.6f, 1.5f, 12.6f, -1.5f, 12.6f), Light(k.main, 0.2)); k.Fill(Poly(-1.7f, 25, 1.7f, 25, 1.8f, 28.4f, -1.8f, 28.4f), k.main, 0.5f);
        float r = 6.8f + 0.5f * (float)Wave(t); k.Fill(Star(0, 0, r, 0.52f, 5), Light(k.main, 0.45), k.main, -6, 6, 1.4f); k.Fill(Star(0, 0, r * 0.5f, 0.52f, 5), Light(k.main, 0.75));
        k.Glint(9.8f, -2.5f, 3.4 * Blink(t, 0.15), Light(k.main, 0.35)); k.Glint(8.2f, 10, 2.9 * Blink(t, 0.5), Light(k.second, 0.4)); k.Glint(-8.8f, 7, 3.1 * Blink(t, 0.8), Light(k.main, 0.5));
    }
    static void Comet(PointerInk k, float t)
    {
        foreach (int i in new[] { 0, 2, 1 }) { float x = (i - 1) * 4.1f, end = (i == 1 ? 32 : 25) + 1.8f * (float)Wave(t, i * 0.33); k.Fill(Curve(x - 2.1f, 9, x - 1.6f, 16, x - 0.4f, end - 4, x * 0.75f, end, x + 0.4f, end - 4, x + 1.6f, 16, x + 2.1f, 9), Light(k.second, i == 1 ? 0.7 : 0.45), i == 1 ? k.second : Dark(k.second, 0.12), 10, 27); }
        k.Fill(Star(0, 8, 7.4f, 0.55f, 5), Light(k.main, 0.5), Mix(k.main, Color.FromArgb(255, 140, 20), 0.25), 1, 15, 1.5f); foreach (int s in Sides) k.Fill(Oval(s * 1.6f, 7.4f, 0.85f, 1.3f), Night);
        k.Glint(8.4f, 16, 2.8 * Blink(t, 0.2), Color.White); k.Glint(-7.8f, 21, 2.6 * Blink(t, 0.65), Light(k.second, 0.55));
    }
    static void Cupid(PointerInk k, float t)
    {
        k.Line(Mix(k.second, Color.FromArgb(150, 90, 60), 0.55), 1.8f, 0, 12, 0, 29); foreach (int s in Sides) for (int i = 0; i < 2; i++) { float y = 21.5f + 3.6f * i; k.Fill(Poly(0, y, s * 4.2f, y + 3.1f, s * 4.2f, y + 6.5f, 0, y + 3.5f), i == 0 ? k.second : Light(k.second, 0.4), 0.3f); }
        double z = 1 + 0.07 * (Blink(t, 0.2, 0.12) + 0.7 * Blink(t, 0.42, 0.12));      // two beats, as hearts do
        k.Scaled(z, z, () =>
        {
            k.Fill(Curve(0, 0.4f, -3, 4, -8.4f, 6.8f, -8.4f, 11.4f, -8.4f, 16.4f, -1.4f, 17, 0, 12.6f, 1.4f, 17, 8.4f, 16.4f, 8.4f, 11.4f, 8.4f, 6.8f, 3, 4, 0, 0.4f), Light(k.main, 0.12), Dark(k.main, 0.12), 0, 16, 0.6f);
            k.Line(Curve(-5.8f, 11.6f, -5.8f, 9.4f, -4.4f, 7.9f, -3, 6.7f), Fade(Color.White, 0.75), 1.5f);
        });
    }
    static void Bolt(PointerInk k, float t)
    {
        float j = 0.5f * (float)Wave(3 * t); GraphicsPath B() => Poly(0.4f, 0.6f, -5.4f + j, 14.6f, -0.6f, 14.2f, -4.4f - j, 29.4f, 7 + j, 11, 1.8f, 11.4f, 5.6f, 2.6f);
        k.Fill(B(), Light(k.main, 0.25), k.second, 0, 28, 1.1f); k.Inside(B(), () => k.Fill(Poly(0.4f, 1, -4.6f, 13.4f, -2.6f, 13.2f, 2.4f, 1.6f), Fade(Color.White, 0.55 + 0.3 * Wave(t))));
        if (Blink(t, 0.3, 0.1) > 0.4) k.Line(Light(k.main, 0.3), 1.1f, 7.6f, 14, 9.6f, 16.4f, 7.8f, 17.4f, 10, 20.4f); if (Blink(t, 0.75, 0.1) > 0.4) k.Line(Light(k.main, 0.3), 1.1f, -6.6f, 5, -8.6f, 7.4f, -7, 8.4f, -9, 11);
    }
    static void Flame(PointerInk k, float t)
    {
        float a = 1.7f * (float)Wave(t), b = 1.7f * (float)Wave(t, 0.33), c = 1.3f * (float)Wave(2 * t, 0.1);
        k.Fill(Curve(0, 0, 1 + a, 6, 5.4f + b, 8, 7.8f, 13.4f, 9.6f + c, 8.6f + a, 9.2f, 7, 9.6f, 7.4f, 13, 14, 11.4f, 27.6f, 0, 27.6f, -11, 27.6f, -11.4f, 17, -7.4f + c, 11, -6.8f, 13, -5.6f, 14, -4.6f, 14, -4.6f, 8, -1.6f + a, 5, 0, 0), k.main, Dark(k.main, 0.1), 0, 27);
        k.Fill(Curve(0.4f + a * 0.6f, 9.6f, 1.4f, 14, 6.6f, 15, 6.6f, 20.4f, 6.6f, 28, -6.4f, 28, -6.4f, 20.6f, -6.4f, 16.4f, -1.6f + b * 0.5f, 14.4f, 0.4f + a * 0.6f, 9.6f), Mix(k.main, k.second, 0.75), k.second, 9, 24);
        k.Fill(Curve(b * 0.5f, 17, 0.6f, 19.6f, 3, 20, 3, 23, 3, 27, -3, 27, -3, 23, -3, 20.4f, -0.8f, 19.6f, b * 0.5f, 17), Light(k.second, 0.75));
    }
    static void Crystal(PointerInk k, float t)
    {
        GraphicsPath All() => Poly(0, 0, 6.6f, 9, 5, 23.4f, 0, 28.6f, -5, 23.4f, -6.6f, 9);
        k.Fill(All(), k.main, 0.6f); k.Fill(Poly(0, 0, -2.2f, 10.4f, -6.6f, 9), Light(k.second, 0.55)); k.Fill(Poly(0, 0, 2.4f, 10.4f, -2.2f, 10.4f), Light(k.second, 0.15)); k.Fill(Poly(0, 0, 6.6f, 9, 2.4f, 10.4f), Mix(k.main, k.second, 0.4));
        k.Fill(Poly(-6.6f, 9, -2.2f, 10.4f, -1.6f, 21.6f, -5, 23.4f), Mix(k.main, k.second, 0.7)); k.Fill(Poly(-2.2f, 10.4f, 2.4f, 10.4f, 1.8f, 21.6f, -1.6f, 21.6f), Light(k.main, 0.25), k.main, 10, 21); k.Fill(Poly(2.4f, 10.4f, 6.6f, 9, 5, 23.4f, 1.8f, 21.6f), Dark(k.main, 0.28)); k.Fill(Poly(-5, 23.4f, -1.6f, 21.6f, 1.8f, 21.6f, 5, 23.4f, 0, 28.6f), Dark(k.main, 0.12));
        k.Inside(All(), () => { float y = -12 + 52 * t; k.Fill(Poly(-8, y + 5, 8, y - 5, 8, y - 1.6f, -8, y + 8.4f), Fade(Color.White, 0.6)); }); k.Glint(5.4f, 8, 3.6 * Blink(t, 0.3), Color.White); k.Glint(-5.4f, 21, 2.8 * Blink(t, 0.75), Color.White);
    }
    static void Rocket(PointerInk k, float t)
    {
        float f = 1.6f * (float)Wave(2 * t); k.Fill(Curve(-3, 20, -4.6f, 24, -1.6f, 27 + f, 0, 30.4f + f, 1.6f, 27 + f, 4.6f, 24, 3, 20), Color.FromArgb(255, 122, 24)); k.Fill(Curve(-1.7f, 20, -2.4f, 23, -0.6f, 24.6f + f, 0, 26.4f + f, 0.6f, 24.6f + f, 2.4f, 23, 1.7f, 20), Color.FromArgb(255, 226, 92));
        foreach (int s in Sides) k.Fill(Curve(s * 3.4f, 12.6f, s * 6, 14, s * 8, 17, s * 7.8f, 22.4f, s * 6.4f, 20.4f, s * 5, 19.8f, s * 3, 19.8f), k.main, Dark(k.main, 0.25), 12, 22);
        GraphicsPath B() => Curve(0, 0.3f, 3.6f, 3.4f, 5.2f, 7.4f, 5, 12, 4.9f, 15.6f, 4.2f, 18.4f, 3.4f, 20.6f, 1.2f, 21.2f, -1.2f, 21.2f, -3.4f, 20.6f, -4.2f, 18.4f, -4.9f, 15.6f, -5, 12, -5.2f, 7.4f, -3.6f, 3.4f, 0, 0.3f);
        k.Fill(B(), k.second, 0.3f); k.Inside(B(), () => { k.Fill(Poly(1.8f, -1, 8, -1, 8, 24, 1.8f, 24), Fade(Dark(k.second, 0.6), 0.28)); k.Fill(Poly(-8, -2, 8, -2, 8, 6, -8, 6), k.main); k.Fill(Poly(-8, 17.4f, 8, 17.4f, 8, 19, -8, 19), k.main); });
        k.Fill(Oval(0, 11, 2.9f, 2.9f), Dark(k.main, 0.55)); k.Fill(Oval(0, 11, 2, 2), Color.FromArgb(118, 214, 255)); k.Fill(Oval(-0.7f, 10.2f, 0.7f, 0.7f), Color.White);
    }
    static void Planet(PointerInk k, float t) => k.Turned(-20, () =>
    {
        void Moon() { double a = 2 * Math.PI * t; k.Fill(Oval(14.4f * (float)Math.Cos(a), 5 * (float)Math.Sin(a), 1.7f, 1.7f), Light(k.second, 0.5)); }
        GraphicsPath Half(float from) { var p = new GraphicsPath(); p.AddArc(-12.6f, -3.6f, 25.2f, 7.2f, from, 180); return p; }
        if (t >= 0.5) Moon(); k.Line(Half(180), Dark(k.second, 0.25), 2.3f); k.Fill(Oval(0, 0, 7.6f, 7.6f), Light(k.main, 0.3), Dark(k.main, 0.3), -7, 7);
        k.Inside(Oval(0, 0, 7.6f, 7.6f), () => { k.Fill(Poly(-9, -4.4f, 9, -4.4f, 9, -2.6f, -9, -2.6f), Fade(Light(k.main, 0.6), 0.6)); k.Fill(Poly(-9, 2.6f, 9, 2.6f, 9, 5, -9, 5), Fade(Dark(k.main, 0.5), 0.4)); }); k.Line(Half(0), k.second, 2.3f); if (t < 0.5) Moon();
    });
    static void Portal(PointerInk k, float t)
    {
        k.Fill(Oval(0, 0, 11, 11), Color.FromArgb(215, 16, 8, 40));
        for (int i = 0; i < 3; i++) k.Turned(120 * (i + t), () => { for (int j = 0; j < 26; j++) { double u = j / 25.0, a = u * 2.5, r = 11.4 - 8 * u; float q = (float)(1.9 - 1.3 * u); k.Fill(Oval((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r), q, q), Mix(k.main, k.second, u)); } });
        k.Line(Oval(0, 0, 11.4f, 11.4f), k.main, 1.8f); for (int i = 0; i < 3; i++) k.Arc(Light(k.second, 0.3), 1.3f, 11.4f, 120 * (i + t) + 20, 34); k.Fill(Oval(0, 0, 1.8f, 1.8f), Color.White);
    }
    static void Paw(PointerInk k, float t)
    {
        double z = 1 - 0.05 * (0.5 + 0.5 * Wave(t)); k.Scaled(2 - z, z, () =>
        {
            Color fur = Light(k.main, 0.12), stripe = Dark(k.main, 0.28);
            k.Fill(Curve(-5, 11, -4.4f, 18, -4.8f, 24, -5.4f, 30, -2, 31.4f, 2, 31.4f, 5.4f, 30, 4.8f, 24, 4.4f, 18, 5, 11), k.main, Dark(k.main, 0.12), 8, 30, 0.6f);
            foreach (int s in Sides) foreach (float y in new[] { 20f, 24.4f }) k.Line(Curve(s * 4.7f, y, s * 3.6f, y + 0.4f, s * 2.6f, y + 0.4f, s * 1.6f, y), stripe, 1.3f);
            foreach (int s in Sides) { k.Fill(Oval(s * 6.6f, 7.4f, 3.1f, 3.1f), fur); k.Fill(Oval(s * 2.7f, 3.5f, 3.5f, 3.5f), fur); }
            k.Fill(Oval(0, 10, 7.6f, 6.6f), fur, k.main, 4, 16); foreach (int s in Sides) { k.Fill(Oval(s * 6.6f, 7.2f, 1.6f, 1.9f), k.second); k.Fill(Oval(s * 2.6f, 3.5f, 1.6f, 1.9f), k.second); }
            k.Fill(Curve(0, 7.8f, 2.8f, 7.8f, 5.2f, 11.4f, 4.2f, 13.4f, 3, 15.2f, 1.4f, 13.8f, 0, 13.8f, -1.4f, 13.8f, -3, 15.2f, -4.2f, 13.4f, -5.2f, 11.4f, -2.8f, 7.8f, 0, 7.8f), k.second);
        });
    }
    static void Fish(PointerInk k, float t)
    {
        float w = 2.6f * (float)Wave(t), v = 1.2f * (float)Wave(t, 0.2); var fin = Dark(k.main, 0.12);
        k.Fill(Curve(0, 17, -1 + w * 0.4f, 20, -5 + w, 23, -6.6f + w, 28.4f, -3 + w, 27.6f, -1 + w, 26, w * 0.9f, 24.6f, 1 + w, 26, 3 + w, 27.6f, 6.6f + w, 28.4f, 5 + w, 23, 1 + w * 0.4f, 20, 0, 17), k.main, fin, 17, 28, 0.4f);
        k.Fill(Curve(4.6f, 6.4f, 8.4f, 7.6f, 9.4f + v, 11.6f, 9 + v, 15.6f, 7, 14.4f, 5.4f, 14.4f, 3.6f, 15), fin, 0.3f); k.Fill(Curve(-4.4f, 9.4f, -7, 10.6f, -7.6f - v, 13, -7.2f - v, 15.4f, -5.4f, 14.2f, -4.6f, 14, -3.4f, 13.6f), fin, 0.3f);
        GraphicsPath B() => Curve(0, 0.2f, 4.6f, 2.4f, 6.2f, 6.2f, 5.6f, 10.6f, 5, 14.6f, 2.8f, 18.4f, 0, 21, -2.8f, 18.4f, -5, 14.6f, -5.6f, 10.6f, -6.2f, 6.2f, -4.6f, 2.4f, 0, 0.2f); k.Fill(B(), Light(k.main, 0.12), k.main, 0, 20, 0.3f);
        k.Inside(B(), () => { foreach (float y in new[] { 7.6f, 13 }) k.Line(Curve(-7, y + 1.4f, -3, y - 0.8f, 3, y - 0.8f, 7, y + 1.4f), k.second, 2.1f); }); k.Fill(Oval(-2.3f, 4.2f, 1.9f, 1.9f), Color.White); k.Fill(Oval(-2.3f, 4, 1.15f, 1.15f), Night);
    }
    static void Mouse(PointerInk k, float t)
    {
        float w = 2.4f * (float)Wave(t); k.Line(Curve(0, 20, 1 + w, 24, -4 - w, 26, -1 - w, 31, 0.6f - w, 33.4f, 3.4f - w, 32.8f, 4 - w, 31), k.second, 1.7f);
        foreach (int s in Sides) { k.Fill(Oval(s * 5.2f, 8.4f, 3.7f, 3.7f), k.main); k.Fill(Oval(s * 5.2f, 8.5f, 2.2f, 2.2f), k.second); }
        k.Fill(Curve(0, 0.6f, 2.4f, 1.6f, 4.4f, 5.4f, 5, 8.6f, 7.8f, 14, 7, 22, 0, 22, -7, 22, -7.8f, 14, -5, 8.6f, -4.4f, 5.4f, -2.4f, 1.6f, 0, 0.6f), Light(k.main, 0.22), Dark(k.main, 0.08), 0, 22, 0.5f);
        foreach (int s in Sides) k.Fill(Oval(s * 2.1f, 5.6f, 0.95f, 1.1f), Night); k.Fill(Oval(0, 1.1f, 1.3f, 1.1f), k.second);
    }
}
