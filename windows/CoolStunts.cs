using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

/// Shows that go at the screen itself.

static class Eye
{
    /// Copies a part of the screen. While the computer is locked or nobody is connected to it Windows refuses that; then the picture stays empty, and nothing is cut or shaken.
    public static bool Sees(this Action<Surface, int, int> grab, Surface to, int x, int y)
    {
        try { grab(to, x, y); Native.GdiFlush(); return true; } catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is System.Runtime.InteropServices.ExternalException) { to.Clear(); return false; }
    }
}

/// Draws a sword, dashes past, and only then the screen notices that it was cut in two.
/// The copy of the screen is made once, in the moment where everything stands still, and only as two halves: together they are hardly larger than the screen. It stays in memory and goes with the show.
sealed class Slash : Scene
{
    const double Dash = 1.2, Copy = 1.64, Open = 1.8, Close = 2.32, Shut = 2.72, Back = 2.95, Home = 3.75;
    public override double Length => 3.95;
    static readonly V4 Hot = C("7FE3FF");
    int dir; double far, slope, along; P2 mid; V2 line; Surface clean; Rectangle cleanAt; bool ready, blind; Sheet upper, lower, gap; float turn;

    int Px(double x) => (int)Math.Round(x * S);
    int Py(double y) => (int)Math.Round(-y * S);
    /// The part of the screen that somebody who stands there covers.
    Rectangle Around(P2 p) => Rectangle.FromLTRB(Px(p.x - 112 * k), Py(p.y + 165 * k), Px(p.x + 112 * k), Py(p.y - 48 * k));

    void Plan()
    {
        ready = true; double left = feet.x - area.x, right = area.z - feet.x; dir = Math.Abs(left - right) < 60 ? (Math.Cos(heading) <= 0 ? -1 : 1) : right > left ? 1 : -1;
        far = Math.Max(0, Math.Min(520 * k, Math.Max(left, right) - 95 * k)); slope = 0.2; if (feet.y + far * slope + 175 * k > area.w) slope = -0.2; if (slope < 0 && feet.y + far * slope - 30 * k < area.y) slope = 0;
        mid = new P2(feet.x + dir * far * 0.5, feet.y + far * 0.5 * slope + 40 * k); double l = Math.Sqrt(1 + slope * slope); line = new V2((float)(1 / l), (float)(dir * slope / l)); along = light ? 400 : 1e5;
        // What it will stand in front of after the dash. It is still somewhere else, so this place can be seen now.
        var q = Around(new P2(feet.x + dir * far, feet.y + far * slope)); var screen = Rectangle.FromLTRB(Px(area.x), Py(area.w), Px(area.z), Py(area.y)); q.Intersect(screen); var here = Rectangle.FromLTRB(Px(feet.x - 72 * k), q.Top, Px(feet.x + 72 * k), q.Bottom);
        if (q.IntersectsWith(here)) q = dir > 0 ? Rectangle.FromLTRB(here.Right, q.Top, q.Right, q.Bottom) : Rectangle.FromLTRB(q.Left, q.Top, here.Left, q.Bottom); if (q.Width > 4 && q.Height > 4) { clean = new Surface(q.Width, q.Height); cleanAt = q; if (!grab.Sees(clean, q.X, q.Y)) { clean.Dispose(); clean = null; } }
    }

    /// One half of the screen, or over a network only what is close to the cut. `side` 1 is what lies above it.
    unsafe void Half(Surface c, Sheet at, int side)
    {
        if (!grab.Sees(c, at.x, at.y)) { blind = true; return; } uint* px = (uint*)c.bits;
        if (clean != null) for (int y = Math.Max(0, cleanAt.Y - at.y); y < Math.Min(c.h, cleanAt.Bottom - at.y); y++) for (int x = Math.Max(0, cleanAt.X - at.x); x < Math.Min(c.w, cleanAt.Right - at.x); x++) px[y * c.w + x] = ((uint*)clean.bits)[(y + at.y - cleanAt.Y) * clean.w + x + at.x - cleanAt.X];
        double mx = mid.x * S, my = -mid.y * S, dx = line.x, dy = -line.y, band = 78 * S, reach = along * S;
        System.Threading.Tasks.Parallel.For(0, c.h, y =>
        {
            uint* p = (uint*)c.bits + y * c.w; double ey = y + at.y + 0.5 - my;
            for (int x = 0; x < c.w; x++)
            {
                double ex = x + at.x + 0.5 - mx, off = -(ey * dx - ex * dy) * side, a = off + 0.5;     // how far above the cut
                if (a <= 0) { p[x] = 0; continue; } if (a > 1) a = 1;
                if (light) { double u = Math.Abs(ex * dx + ey * dy); a *= Math.Min(1, Math.Max(0, (band - off) / (band * 0.45))) * Math.Min(1, Math.Max(0, (reach - u) / (reach * 0.3))); }
                uint v = p[x]; if (a >= 1) { p[x] = v | 0xFF000000; continue; } uint f = (uint)(a * 256); p[x] = f * 255 / 256 << 24 | (v >> 16 & 255) * f / 256 << 16 | (v >> 8 & 255) * f / 256 << 8 | (v & 255) * f / 256;
            }
        });
    }
    void Cut()
    {
        int l = Px(area.x), t = Py(area.w), r = Px(area.z), b = Py(area.y); if (light) { l = Math.Max(l, Px(mid.x - along)); r = Math.Min(r, Px(mid.x + along)); }
        double mx = mid.x * S, my = -mid.y * S, m = -line.y / line.x, y0 = my + (l - mx) * m, y1 = my + (r - mx) * m, high = Math.Min(y0, y1), low = Math.Max(y0, y1); if (light) { t = Math.Max(t, (int)(high - 80 * S)); b = Math.Min(b, (int)(low + 80 * S)); }
        int Y(double v) => Math.Max(t, Math.Min(b, (int)v)); double wide = 9 * S;
        upper = new Sheet { x = l, y = t, w = r - l, h = Math.Max(1, Y(low + 2) - t) }; upper.paint = (g, c) => Half(c, upper, 1); int from = Math.Min(b - 1, Y(high - 2)); lower = new Sheet { x = l, y = from, w = r - l, h = b - from }; lower.paint = (g, c) => Half(c, lower, -1);
        int top = Y(high - 14 * S), end = Y(low + 14 * S); gap = new Sheet { x = l, y = top, w = r - l, h = Math.Max(1, end - top), alpha = 0 };
        gap.paint = (g, c) =>
        {
            // Darkness, with light along both edges that is only seen while it is wide open.
            g.SmoothingMode = SmoothingMode.AntiAlias; double nx = -line.y * -1, ny = 1, n = Math.Sqrt(nx * nx + ny * ny); nx /= n; ny /= n; double reach = light ? along * S * 0.86 : 1e6, x0 = Math.Max(l - 20, mx - reach), x1 = Math.Min(r + 20, mx + reach);
            PointF P(double x, double off) { double taper = light ? 1 - Math.Pow(Math.Abs(x - mx) / reach, 2) : 1; return new PointF((float)(x - l), (float)(my + (x - mx) * m + off * taper - top)); }
            PointF[] Row(double off) { var a = new PointF[25]; for (int i = 0; i < 25; i++) a[i] = P(x0 + (x1 - x0) * i / 24, off); return a; }
            using (var p = new GraphicsPath()) { p.AddLines(Row(-wide * 1.15)); var back = Row(wide * 1.15); Array.Reverse(back); p.AddLines(back); p.CloseFigure(); using (var q = new SolidBrush(Style.Rgb("07080F"))) g.FillPath(q, p); }
            foreach (int side in new[] { -1, 1 }) foreach (var (w, hex, al) in new[] { (8.0, "2A8CFF", 0.35), (4.5, "7FE3FF", 0.75), (1.8, "FFFFFF", 1.0) }) using (var q = new Pen(Style.Rgb(hex, al), (float)(w * S))) g.DrawLines(q, Row(side * wide * 0.92));
        };
        sheets.Add(gap); sheets.Add(lower); sheets.Add(upper);
    }
    void Uncut() { foreach (var x in sheets) x.win?.Dispose(); sheets.Clear(); upper = lower = gap = null; clean?.Dispose(); clean = null; }
    public override void Dispose() => Uncut();

    P2 On(double u, double off) => new P2(mid.x + line.x * u - line.y * off, mid.y + line.y * u + line.x * off);
    /// A cut of light: it shoots along its way and then gets thin.
    void Streak(double at, double from, double to, double off, double tilt, double w)
    {
        double q = (t - at) / 0.27; if (q <= 0 || q >= 1) return; double go = Math.Min(1, q / 0.28), thin = w * k * Math.Pow(1 - q, 1.6), a0 = dir > 0 ? from : to, a1 = dir > 0 ? to : from, end = a0 + (a1 - a0) * go; P2 P(double u) => On(u, off + tilt * u); var m = P((a0 + end) / 2);
        foreach (var e in new[] { P(a0), P(end) }) { Put(front, Glow.bolt, m, e, thin, thin * 0.1, C("7FE3FF", Math.Min(1, 2.2 * (1 - q)))); Put(front, Glow.core, m, e, thin, thin * 0.1, C("FFFFFF", Math.Min(1, 2.2 * (1 - q)))); }
    }

    public override void Step()
    {
        if (!ready) Plan(); if (Now(0.3)) sound("draw"); if (Now(Dash)) sound("slash"); bool sticker = s.animal == Animal.picture;
        double go = Between(Dash, Dash + 0.13), home = Between(Back, Home), way = go * (1 - home); shift = new P2(dir * far * way, far * slope * way);
        turn = t < Back ? (dir < 0 ? -2.75f : -0.4f) : t < Home - 0.08 ? (dir < 0 ? -0.25f : -2.9f) : (dir < 0 ? -2.35f : -0.8f);

        // The glint that says it is about to happen
        double shine = (t - 0.74) / 0.36; if (shine > 0 && shine < 1) { var p = sticker ? At(24, 14, 52) : At(52, dir * -10, 47); double big = Math.Sin(shine * Math.PI); Put(front, Glow.star, p, 23 * k * big, C("FFFFFF"), shine * 0.9); Put(front, Glow.star, p, 13 * k * big, Hot, shine * 0.9 + 0.78); }
        if (sticker && t > 0.45 && t < 1.5) { var a = At(14, 0, 34); var b = new P2(a.x + dir * 62 * k * Between(0.45, 0.62), a.y + 17 * k); Put(front, Glow.ribbon, a, b, 2.6 * k, 0.7 * k, C("DDE8F2")); }

        // The dash: the way it came is still in the air, then the cuts
        double air = (t - Dash) / 0.26; if (air > 0 && air < 1) for (int i = 0; i < 6; i++) { double h = 12 + i * 11, start = Math.Min(0.92, air * (0.55 + 0.1 * (i * 3 % 5))) * way; if (way - start < 0.02) continue; Put(back, Glow.ribbon, new P2(feet.x + dir * far * start, feet.y + far * slope * start + h * k), new P2(feet.x + shift.x, feet.y + shift.y + h * k), 0.3 * k, (2.6 - 0.3 * i) * k, C(i % 2 == 0 ? "FFFFFF" : "7FE3FF", 0.75 * (1 - air))); }
        double w = light ? 400 : Math.Max(mid.x - area.x, area.z - mid.x) * 1.04; Streak(Dash + 0.04, -w, w, 0, 0, 10); Streak(Dash + 0.10, -240 * k, 260 * k, 6 * k, 0.42, 6); Streak(Dash + 0.15, -230 * k, 220 * k, -4 * k, -0.62, 5.5);

        // Now the screen notices.
        if (upper == null && t >= Copy && t < Close) Cut();
        if (upper != null)
        {
            double open = t < Close ? 1 - Math.Pow(1 - M.clamp01((float)((t - Open) / 0.16)), 3) : 1 - Math.Pow(M.clamp01((float)((t - Close) / (Shut - Close))), 2.2), slide = 17 * S * open, off = 9 * S * open; if (light) { slide = Math.Round(slide / 3) * 3; off = Math.Round(off / 2) * 2; }
            gap.alpha = t < Open || blind ? 0 : light ? Math.Min(1, Math.Ceiling(open * 6) / 4) : 1; upper.dx = line.x * slide - line.y * off; upper.dy = -line.y * slide - line.x * off; lower.dx = -upper.dx; lower.dy = -upper.dy; if (t >= Shut) Uncut();
        }
        // It closes with a last spark that runs along it, and the sword clicks into its sheath at the same moment.
        double seal = (t - Shut) / 0.24; if (seal > 0 && seal < 1) { double u = (light ? 330 : 520) * k * (2 * seal - 1); Put(front, Glow.star, On(u * dir, 0), 15 * k * Math.Sin(seal * Math.PI), Hot, seal * 3); var c = At(6, dir * -12, 36); Put(front, Glow.star, c, 13 * k * Math.Sin(seal * Math.PI), C("FFFFFF"), 0.4); }
    }

    public override float? Face => ready ? turn : (float?)null;
    public override EyeMode? Eyes => t > 1.75 && t < Back ? EyeMode.closed : t > Home - 0.1 ? EyeMode.happy : (EyeMode?)null;
    public override void Pose(ref Pose p)
    {
        if (t < Dash)
        {
            float low = Between(0.12, 0.5), reach = Between(0.24, 0.34) * (1 - Between(0.4, 0.58)); p.hip = V3.Mix(p.hip, new V3(-17, 0, 28), low); p.chest = V3.Mix(p.chest, new V3(11, 0, 24), low); p.head = V3.Mix(p.head, new V3(24, 0, 43), low);
            p.fl = V3.Mix(p.fl, new V3(21, 10, 5), low); p.fr = V3.Mix(p.fr, new V3(13, -10, 5), low); p.hl = V3.Mix(p.hl, new V3(-24, 10, 5), low); p.hr = V3.Mix(p.hr, new V3(-17, -10, 5), low); p.headPitch = 0.12f; p.earBack = 0.7f * low; p.tailUp = 0.5f; p.tailCurl = 0.05f; p.headYaw = -dir * 0.75f * reach; if (t > 0.6) p.eyeOpen = 0.62f;
        }
        else if (t < Dash + 0.24) { p.hip = new V3(-18, 0, 27); p.chest = new V3(13, 0, 27); p.head = new V3(29, 0, 44); p.fl = new V3(33, 7, 10); p.fr = new V3(29, -7, 8); p.hl = new V3(-34, 7, 9); p.hr = new V3(-30, -7, 7); p.earBack = 1; p.tailUp = 0.2f; p.tailCurl = 0; p.squash = -0.06f; }
        else if (t < Back)
        {
            // It doesn't look back.
            float up = Between(1.9, 2.05), flick = Between(1.92, 2.0) * (1 - Between(2.08, 2.24)), put = Between(2.36, 2.5) * (1 - Between(2.68, 2.85)), low = 1 - up; p.hip.z -= 5 * low; p.chest.z -= 9 * low; p.head.z -= 12 * low; p.head.z += 3 * up; p.fl.x += 8 * low; p.hl.x -= 5 * low; p.headYaw = dir * 0.6f * flick - dir * 0.7f * put; p.headRoll = 0.25f * dir * flick; p.earBack = 0.3f * low; p.tailUp = 0.75f + 0.1f * M.sin((float)t * 5);
        }
        else if (t < Home)
        {
            float w = (float)((t - Back) * 2 * Math.PI * 2.9), c = M.cos(w), q = M.sin(w); p.fl += new V3(15 * q, 0, 7 * Math.Max(0, c)); p.fr += new V3(-15 * q, 0, 7 * Math.Max(0, -c)); p.hl += new V3(-15 * q, 0, 7 * Math.Max(0, -c)); p.hr += new V3(15 * q, 0, 7 * Math.Max(0, c)); p.lift = 3 * Math.Abs(q); p.tailUp = 0.8f;
        }
    }

    /// The sheath on its side, and the sword: in there, or crosswise in its mouth, which everybody can do.
    public override void Build(Rig r)
    {
        float show = Between(0, 0.22) * (1 - Between(Home - 0.15, Home + 0.05)), hold = Between(0.36, 0.56) * (1 - Between(2.44, 2.66)), hot = Between(Dash - 0.04, Dash) * (1 - Between(1.42, 1.6)); if (show < 0.02f || !ready) return; var pose = r.pose; float y = -dir;
        V3 a = pose.chest + new V3(1, y * (pose.chestR + 2.5f), 5), b = pose.hip + new V3(-15, y * (pose.hipR + 1.5f), 1), along = (b - a).Unit; const float blade = 50; b = a + along * (blade + 2);
        r.Add(a, 2.7f * show, b, 2.1f * show, Part.paint, 0, side: Rig.Ink("22253A")); r.Ball(a, 3 * show, Part.paint, Rig.Ink("E9B949")); r.Ball(b, 2.4f * show, Part.paint, Rig.Ink("E9B949")); r.Ball(V3.Mix(a, b, 0.3f), 3 * show, Part.paint, Rig.Ink("C9384A"));
        V3 mouth = r.H(21, y * 1, -9), side = (r.H(45, y * 9, 3) - r.H(17, 0, -9)).Unit, guard = V3.Mix(a - along * 1.5f, mouth + side * 7, hold), way = V3.Mix(along, side, hold).Unit, over = new V3(0, 0, 1); V3 middle = guard + way * (blade * 0.5f) - over * 1.6f * hold, tip = guard + way * blade; float len = 15;
        r.Add(guard - way * len, 1.9f * show, guard, 1.9f * show, Part.paint, 0, side: Rig.Ink("2A2E48")); for (int i = 0; i < 3; i++) r.Ball(guard - way * (3 + 4.4f * i), 2.15f * show, Part.paint, Rig.Ink("C9384A")); r.Ball(guard - way * len, 2.2f * show, Part.paint, Rig.Ink("E9B949"));
        r.Disc(guard - way * 0.6f, 4.6f * show, guard + way * 0.9f, 4.6f * show, Part.paint, 0.4f, 0, 1, Rig.Ink("E9B949"));
        if (hold < 0.02f) return; float steel = Rig.Ink("D3DFEE"), fat = 1.6f + 1.4f * hold; r.Add(guard, fat * show, middle, 0.92f * fat * show, Part.shine, 0, side: steel); r.Add(middle, 0.92f * fat * show, tip, 0.5f * show, Part.shine, 0, side: steel);
        if (hot > 0.02f) { r.Add(guard, 2 * hot, middle, 1.9f * hot, Part.neon, 0, side: Rig.Ink("7FE3FF")); r.Add(middle, 1.9f * hot, tip, 0.5f * hot, Part.neon, 0, side: Rig.Ink("7FE3FF")); }
    }
}

/// Jumps at the glass in front of you and cracks it. Then it is very proud of its paw.
sealed class Smash : Scene
{
    const double Hit = 0.92, Drop = 1.18, Land = 1.58, Heal = 3.05; public override double Length => 4.2;
    bool ready; int dir; P2 at, jump; float turn; double wide, tall; Sheet copy; readonly Sheet[] rings = new Sheet[3]; int seed;
    sealed class Shard { public Sheet pic; public P2 p, v; public double life; } readonly List<Shard> shards = new List<Shard>();
    readonly List<PointF[]> rays = new List<PointF[]>(); readonly List<(int ring, PointF[] pts, int shade)> panes = new List<(int, PointF[], int)>(); readonly List<(int ring, PointF a, PointF b, float w)> cracks = new List<(int, PointF, PointF, float)>();

    void Plan()
    {
        ready = true; double left = feet.x - area.x, right = area.z - feet.x; dir = Math.Abs(left - right) < 60 ? (Math.Cos(heading) <= 0 ? -1 : 1) : right > left ? 1 : -1; turn = dir < 0 ? -2.25f : -0.9f;
        jump = new P2(dir * 58 * k, 46 * k); double c = Math.Cos(turn), q = Math.Sin(turn); at = new P2(feet.x + jump.x + c * 40 * k, feet.y + jump.y + (q * 40 * 0.42 + 46 * 0.9075) * k); wide = light ? 175 : 330; tall = light ? 130 : 235;
        seed = (int)R(0, 1e6); Break(new Random(seed)); int x = (int)Math.Round((at.x - wide) * S), y = (int)Math.Round((-at.y - tall) * S), w = (int)(2 * wide * S), h = (int)(2 * tall * S);
        // A copy of what is behind the glass, so that it can shake. Whoever stands there now is left out of it. Painted at once, because in a moment somebody would be in the way.
        copy = new Sheet { x = x, y = y, w = w, h = h, alpha = 0, paint = (g, p) => Behind(p, x, y) }; sheets.Add(copy);
        for (int i = 0; i < 3; i++) { int n = i; double part = new[] { 0.42, 0.72, 1.0 }[i]; int rw = (int)(w * part), rh = (int)(h * part), rx = x + (w - rw) / 2, ry = y + (h - rh) / 2; rings[i] = new Sheet { x = rx, y = ry, w = rw, h = rh, alpha = 0, paint = (g, p) => Glass(g, n, rw / 2f, rh / 2f) }; sheets.Add(rings[i]); }
        var r = new Random(seed + 1); for (int i = 0; i < (light ? 4 : 8); i++)
        {
            double a = i * 2 * Math.PI / 8 + r.NextDouble() * 0.6, d = (24 + 50 * r.NextDouble()), size = 9 + 9 * r.NextDouble(), start = r.NextDouble() * 6; int n = (int)(2.6 * size * S) + 4; var pts = new PointF[3]; for (int j = 0; j < 3; j++) { double b = start + j * 2.1 + r.NextDouble() * 0.7; pts[j] = new PointF((float)(n / 2.0 + Math.Cos(b) * size * S * (j == 0 ? 1.2 : 0.8)), (float)(n / 2.0 + Math.Sin(b) * size * S)); }
            var pic = new Sheet { w = n, h = n, alpha = 0, paint = (g, p) => { g.SmoothingMode = SmoothingMode.AntiAlias; using (var q1 = new LinearGradientBrush(new RectangleF(0, 0, n, n), Color.FromArgb(225, 236, 247, 255), Color.FromArgb(150, 120, 170, 215), 50f)) g.FillPolygon(q1, pts); using (var o = new Pen(Color.FromArgb(150, 30, 45, 70), (float)(2.2 * S)) { LineJoin = LineJoin.Round }) g.DrawPolygon(o, pts); using (var o = new Pen(Color.White, (float)(1.1 * S)) { LineJoin = LineJoin.Round }) g.DrawPolygon(o, pts); } };
            shards.Add(new Shard { pic = pic, p = new P2(at.x + Math.Cos(a) * d, at.y + Math.Sin(a) * d * 0.8), v = new P2(Math.Cos(a) * (50 + 80 * r.NextDouble()), 50 + 90 * r.NextDouble()), life = 0.75 + 0.35 * r.NextDouble() }); sheets.Add(pic);
        }
    }

    /// Rays from the paw outwards, and pieces of rings between them. 1 is the edge of the picture.
    void Break(Random r)
    {
        const int n = 13; double J(double a) => (r.NextDouble() * 2 - 1) * a; float[] steps = { 0.05f, 0.14f, 0.27f, 0.42f, 0.58f, 0.76f, 0.95f }; var ends = new int[n];
        for (int i = 0; i < n; i++) { double a = (i + J(0.32)) * 2 * Math.PI / n; var p = new PointF[steps.Length]; for (int j = 0; j < p.Length; j++) { a += J(0.10); double d = steps[j] * (1 + J(0.13)); p[j] = new PointF((float)(Math.Cos(a) * d), (float)(Math.Sin(a) * d)); } rays.Add(p); ends[i] = i % 3 == 0 ? 7 : 4 + r.Next(3); }
        int Ring(int j) => j < 3 ? 0 : j < 5 ? 1 : 2;
        for (int i = 0; i < n; i++)
        {
            var p = rays[i]; var q = rays[(i + 1) % n]; cracks.Add((0, new PointF(), p[0], 1.7f)); for (int j = 1; j < ends[i]; j++) cracks.Add((Ring(j), p[j - 1], p[j], 1.75f - 0.2f * j));
            int both = Math.Min(ends[i], ends[(i + 1) % n]); for (int j = 0; j < both; j++) { if (r.NextDouble() < 0.86 - 0.13 * j) { var m = new PointF((p[j].X + q[j].X) / 2 * (float)(0.94 + J(0.05)), (p[j].Y + q[j].Y) / 2 * (float)(0.94 + J(0.05))); cracks.Add((Ring(j), p[j], m, 1.05f)); cracks.Add((Ring(j), m, q[j], 1.05f)); } if (j > 0 && r.NextDouble() < 0.62) panes.Add((Ring(j), new[] { p[j - 1], p[j], q[j], q[j - 1] }, r.Next(4))); }
            if (ends[i] > 4) { var e = p[ends[i] - 2]; double a = Math.Atan2(e.Y, e.X) + (r.Next(2) * 2 - 1) * 0.5; cracks.Add((Ring(ends[i] - 1), e, new PointF(e.X + (float)Math.Cos(a) * 0.13f, e.Y + (float)Math.Sin(a) * 0.13f), 0.8f)); }
        }
    }
    void Glass(Graphics g, int ring, float cx, float cy)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; float w = (float)(wide * S), h = (float)(tall * S), z = (float)S; PointF P(PointF p) => new PointF(cx + p.X * w, cy + p.Y * h);
        foreach (var (n, pts, shade) in panes) if (n == ring) using (var q = new SolidBrush(new[] { Color.FromArgb(46, 255, 255, 255), Color.FromArgb(30, 20, 30, 50), Color.FromArgb(70, 225, 242, 255), Color.FromArgb(40, 90, 130, 175) }[shade])) g.FillPolygon(q, Array.ConvertAll(pts, P));
        foreach (int pass in new[] { 0, 1 }) foreach (var (n, a, b, thick) in cracks) if (n == ring) using (var q = new Pen(pass == 0 ? Color.FromArgb(150, 22, 30, 46) : Color.FromArgb(245, 255, 255, 255), thick * z * (pass == 0 ? 2.3f : 1)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(q, P(a), P(b));
        if (ring > 0) return; var hole = new PointF[rays.Count]; for (int i = 0; i < hole.Length; i++) hole[i] = P(new PointF(rays[i][0].X * (i % 2 == 0 ? 1.1f : 0.62f), rays[i][0].Y * (i % 2 == 0 ? 1.3f : 0.75f))); using (var q = new SolidBrush(Color.FromArgb(215, 14, 18, 30))) g.FillPolygon(q, hole); using (var q = new Pen(Color.White, 1.3f * z) { LineJoin = LineJoin.Round }) g.DrawPolygon(q, hole);
    }
    unsafe void Behind(Surface c, int left, int top)
    {
        if (!grab.Sees(c, left, top)) return; double fx = feet.x * S - left, fy = -(feet.y + 52 * k) * S - top, rx = 74 * k * S, ry = 84 * k * S, cx = c.w / 2.0, cy = c.h / 2.0;
        System.Threading.Tasks.Parallel.For(0, c.h, y =>
        {
            uint* p = (uint*)c.bits + y * c.w; for (int x = 0; x < c.w; x++)
            {
                double ex = (x - cx) / cx, ey = (y - cy) / cy, d = Math.Sqrt(ex * ex + ey * ey), a = Math.Min(1, Math.Max(0, (1 - d) / 0.35)); ex = (x - fx) / rx; ey = (y - fy) / ry; d = Math.Pow(ex * ex * ex * ex + ey * ey * ey * ey, 0.25); a *= Math.Min(1, Math.Max(0, (d - 1) / 0.2));
                uint v = p[x], f = (uint)(a * 256); p[x] = Math.Min(255, f * 255 / 256) << 24 | (v >> 16 & 255) * f / 256 << 16 | (v >> 8 & 255) * f / 256 << 8 | (v & 255) * f / 256;
            }
        });
    }
    void Away(Sheet x) { if (x == null) return; x.win?.Dispose(); sheets.Remove(x); }
    public override void Dispose() { foreach (var x in sheets) x.win?.Dispose(); sheets.Clear(); shards.Clear(); copy = null; }

    public override void Step()
    {
        if (!ready) Plan(); if (Now(Hit - 0.02)) sound("smash"); if (Now(Hit + 0.15)) flock(Act.fall, 0.5);
        // Back a little, up to the glass, and down again
        double wind = Between(0.3, 0.66) * (1 - Between(0.74, 0.84)), up = Between(0.74, Hit), fall = M.clamp01((float)((t - Drop) / (Land - Drop))); fall *= fall; double y = up * (1 - fall), x = up * (1 - Between(Drop, Land)); shift = new P2(jump.x * x - dir * 13 * k * wind, jump.y * y);

        double hit = t - Hit; if (hit > 0 && hit < 0.55)
        {
            double q = hit / 0.55, f = Math.Exp(-7 * hit) * 7 * S, sx = Math.Sin(hit * 62) * f, sy = Math.Cos(hit * 49) * f * 0.7; if (light) { sx = Math.Round(sx / 3) * 3; sy = Math.Round(sy / 3) * 3; } if (q > 0.85) sx = sy = 0; foreach (var r in rings) { r.dx = sx; r.dy = sy; } if (copy != null) { copy.alpha = 1; copy.dx = -sx; copy.dy = -sy; }
            Flash(hit);
        }
        else if (hit >= 0.55 && copy != null) { Away(copy); copy = null; foreach (var r in rings) r.dx = r.dy = 0; }
        // The cracks run outwards, and close from the outside in.
        for (int i = 0; i < 3; i++)
        {
            double close = Heal + (2 - i) * 0.26; rings[i].alpha = Math.Round(20 * M.clamp01((float)((hit - 0.045 * i) / 0.03)) * (1 - Between(close, close + 0.24))) / 20;
            double run = (t - close) / 0.3; if (run > 0 && run < 1) for (int j = 0; j < 5; j++) { double a = j * 2 * Math.PI / 5 + i, d = new[] { 0.2, 0.5, 0.8 }[i] * (1 - 0.3 * run); Put(front, Glow.star, new P2(at.x + Math.Cos(a) * wide * d, at.y + Math.Sin(a) * tall * d), 9 * k * Math.Sin(run * Math.PI), C(j % 2 == 0 ? "FFFFFF" : "BFE9FF"), run * 2); }
        }
        foreach (var d in shards) { double a = hit - 0.03; if (a <= 0) continue; if (a >= d.life) { if (d.pic.alpha > 0) d.pic.alpha = 0; continue; } d.pic.x = (int)((d.p.x + d.v.x * a) * S) - d.pic.w / 2; d.pic.y = (int)(-(d.p.y + d.v.y * a - 480 * a * a) * S) - d.pic.h / 2; d.pic.alpha = Math.Min(1, Math.Ceiling((1 - a / d.life) * 6) / 3); }

        double proud = (t - 1.98) / 0.42; if (proud > 0 && proud < 1) Put(front, Glow.star, At(30, -20, 58), 15 * k * Math.Sin(proud * Math.PI), C("FFF3C4"), proud);
        // Dust where it lands, and a breath over the paw
        double land = (t - Land) / 0.5; if (land > 0 && land < 1) foreach (int j in new[] { -2, -1, 1, 2 }) Put(back, Glow.smoke, new P2(feet.x + j * (12 + 14 * land) * k, feet.y + (2 + 5 * land) * k), (6 + 5 * land) * k, C("C9CDD6", 0.6 * (1 - land)), j);
        double puff = (t - 2.45) / 0.6; if (puff > 0 && puff < 1) for (int j = 0; j < 3; j++) { double u = M.clamp01((float)(puff * 1.5 - j * 0.2)); if (u <= 0 || u >= 1) continue; var p = At(30 + 10 * u, -20 - 10 * u, 50 + 16 * u + 3 * j); Put(front, Glow.smoke, p, (3 + 6 * u) * k, C("DDE3EC", 0.8 * (1 - u)), j + u); }
    }
    void Flash(double hit)
    {
        double q = hit / 0.3; if (q >= 1) return; double o = 1 - (1 - q) * (1 - q); Put(front, Glow.smoke, at, (24 + 46 * o) * k, C("FFFFFF", 0.7 * (1 - q)), 0.7); Put(front, Glow.star, at, (92 * (1 - q * 0.7)) * k * (1 - q * q), C("FFE9A8", 1 - q), 0.35); Put(front, Glow.star, at, 60 * k * (1 - q), C("FFFFFF"), 1.1);
        for (int i = 0; i < 12; i++) { double a = i * 2 * Math.PI / 12 + 0.2 * (i % 3), d0 = (20 + 95 * o) * k, d1 = d0 + (16 + 26 * (i % 3)) * k * (1 - q); Put(front, Glow.bolt, new P2(at.x + Math.Cos(a) * d0, at.y + Math.Sin(a) * d0 * 0.85), new P2(at.x + Math.Cos(a) * d1, at.y + Math.Sin(a) * d1 * 0.85), 0.4 * k, 2.2 * k * (1 - q), C(i % 2 == 0 ? "FFFFFF" : "FFC94D", 1 - q)); }
    }

    public override float? Face => !ready ? (float?)null : t < Land ? turn : t < 3.3 ? (dir < 0 ? -1.95f : -1.2f) : dir < 0 ? -2.35f : -0.8f;
    public override EyeMode? Eyes => t > 1.95 && t < 2.4 || t > 2.85 ? EyeMode.happy : (EyeMode?)null;
    public override void Pose(ref Pose p)
    {
        if (t < 0.74) { float w = Between(0.25, 0.62), shake = M.sin((float)t * 44) * 0.8f * w; p.hip = V3.Mix(p.hip, new V3(-19, shake, 25), w); p.chest = V3.Mix(p.chest, new V3(6, shake, 27), w); p.head = V3.Mix(p.head, new V3(16, 0, 49), w); p.fr = V3.Mix(p.fr, new V3(6, -13, 27), w); p.earBack = 0.7f * w; p.headPitch = 0.3f; p.squash = -0.08f * w; if (t > 0.4) p.eyeOpen = 0.7f; }
        else if (t < Drop) { float up = Between(0.74, Hit); p.lift = 13 * up; p.hip = new V3(-15, 0, 29); p.chest = new V3(13, 0, 35); p.head = new V3(23, 2, 58); p.headPitch = 0.3f; p.fr = new V3(38, -3, 46); p.fl = new V3(16, 11, 21); p.hl = new V3(-28, 8, 11); p.hr = new V3(-22, -8, 7); p.earBack = 0.9f; p.tailUp = 0.5f; p.squash = 0.06f; if (t > Hit - 0.05) p.mouth = 0.7f; }
        else if (t < Land) { p.lift = 13 * (1 - Between(Drop, Land)); p.fl = new V3(17, 9, 14); p.fr = new V3(17, -9, 16); p.hl.z = p.hr.z = 9; p.tailUp = 1.3f; p.earBack = -0.1f; }
        else if (t < Land + 0.16) { p.squash = -0.14f; p.chest.z -= 5; p.head.z -= 8; }
        else
        {
            // Look at that.
            float show = Between(1.75, 1.95) * (1 - Between(3.1, 3.35)), blow = Between(2.38, 2.48) * (1 - Between(2.72, 2.85)); p.hip = V3.Mix(p.hip, new V3(-12, 0, 24), show); p.chest = V3.Mix(p.chest, new V3(5, 0, 37), show); p.head = V3.Mix(p.head, new V3(12, 1, 61), show); p.fr = V3.Mix(p.fr, new V3(27, -19, 47 + 1.5f * M.sin((float)t * 7)), show); p.headRoll = -0.16f * show; p.headYaw = -0.4f * show; p.headPitch = 0.1f + 0.05f * show; p.mouth = 0.3f * blow; p.tailUp = 1 + 0.15f * M.sin((float)t * 6); if (t > 3.3) p.squash = 0.04f * M.sin((float)(t - 3.3) * 14);
        }
    }
}
