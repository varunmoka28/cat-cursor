using System;
using System.Collections.Generic;
using System.Drawing;

/// Shows of pure power, in the character's own colour.
abstract class PowerShow : Scene
{
    /// Always the same number between 0 and 1 for the same i, so nothing has to be remembered.
    protected static double Dice(int i) { double x = Math.Sin(i * 12.9898 + 4.1) * 43758.5453; return x - Math.Floor(x); }
    protected static double Dice(int i, double a, double b) => a + (b - a) * Dice(i);
    /// The colour of its power: `white` mixes it with white, below 0 with black.
    protected V4 Own(double white = 0, double alpha = 1) { var c = Style.Vec(s.accent); float w = (float)Math.Abs(white), to = white < 0 ? 0.08f : 1; return new V4(c.x + (to - c.x) * w, c.y + (to - c.y) * w, c.z + (to - c.z) * w, (float)alpha); }
    /// Goes up from a to b, stays, and goes down again from c to d.
    protected double Hill(double a, double b, double c, double d) => Between(a, b) * (1 - Between(c, d));
    protected static P2 Mix(P2 a, P2 b, double u) => new P2(a.x + (b.x - a.x) * u, a.y + (b.y - a.y) * u);
    protected static P2 Off(P2 a, double x, double y) => new P2(a.x + x, a.y + y);

    /// A jagged line of light with a white middle. The same `seed` gives the same kinks.
    protected void Arc(List<Spark> to, P2 a, P2 b, double w, double w2, V4 c, int seed, double kink, int n = 6)
    {
        double dx = b.x - a.x, dy = b.y - a.y, l = Math.Max(M.hypot(dx, dy), 1); var last = a; var pts = new P2[n + 1];
        for (int i = 0; i <= n; i++) { double u = i / (double)n, j = i == 0 || i == n ? 0 : (Dice(seed * 31 + i) * 2 - 1) * kink; pts[i] = new P2(a.x + dx * u - dy / l * j, a.y + dy * u + dx / l * j); }
        foreach (var g in new[] { Glow.bolt, Glow.core }) for (int i = 0; i < n; i++) Put(to, g, pts[i], pts[i + 1], w + (w2 - w) * i / n, w + (w2 - w) * (i + 1) / n, c);
    }
    /// Lines of light that shoot up all around it.
    protected void Aura(P2 ground, double strong, double small)
    {
        if (strong < 0.02) return; for (int i = 0; i < (light ? 9 : 20); i++)
        {
            double u = (t * Dice(i + 300, 1.2, 2) + Dice(i)) % 1, a = i * 2.4, x = Math.Cos(a) * Dice(i + 320, 32, 50) * small, y = Math.Sin(a) * 15, l = Dice(i + 330, 22, 48) * strong * Math.Sin(u * Math.PI), w = Dice(i + 340, 0.9, 2) * strong * Math.Sin(u * Math.PI); if (w < 0.1) continue;
            var low = Off(ground, x * k, (y + 2 + 62 * u * u) * k); Put(y > 0 ? back : front, Glow.bolt, low, Off(low, 0, l * k), w * k, 0.25 * k, Own(i % 3 == 0 ? 0.6 : 0.1, 0.9));
        }
    }
    /// A stone that floats, and is thrown away at `go`.
    protected void Stone(int i, double from, double go, double high, double wide, double big)
    {
        double born = from + 0.55 * Dice(i + 7), side = i % 2 == 0 ? 1 : -1, x = side * Dice(i, 24, wide), y = Dice(i + 20, -13, 9), up = Between(born, go) * Dice(i + 40, 0.35, 1) * high; if (t < born) return;
        double z = up + 2.5 * Math.Sin(t * 4 + i * 1.7) * Between(born, born + 0.5), turn = t * Dice(i + 60, -1.6, 1.6) + i, fade = 1, u = t - go;
        if (u > 0) { double v = Dice(i + 80, 70, 190); x += side * v * u; z += Dice(i + 90, 40, 150) * u - 330 * u * u; turn += side * u * 7; fade = 1 - u / 0.9; if (z < 0) z = 0; if (fade <= 0) return; }
        Put(y > 0 ? back : front, Glow.rock, Off(feet, x * k, (y + z + 3) * k), Dice(i + 100, 3, 6.4) * big * k * M.smooth((float)((t - born) * 5)), C("8B7F78", Math.Min(1, fade * 2)), turn);
    }
}

/// Light gathers in its paws, and leaves as a beam to the edge of the screen.
sealed class Beam : PowerShow
{
    const double Go = 1.9, Stop = 3.05;
    double dir; V3 paws = new V3(8, 0, 24);
    public override double Length => 4.5;
    public override float? Face => dir == 0 ? (float?)null : dir > 0 ? -0.42f : -M.PI + 0.42f;
    public override EyeMode? Eyes => t > 3.75 ? EyeMode.happy : t > 3.3 ? EyeMode.closed : EyeMode.open;

    public override void Pose(ref Pose p)
    {
        // Upright on wide hind legs, both paws at the hip that is turned to you; then everything goes into the push.
        float side = dir > 0 ? -1 : 1, on = Between(0.05, 0.4) * (1 - Between(3.25, 3.7)), push = Between(Go - 0.12, Go + 0.02) * (1 - Between(3.1, 3.5)), full = (float)Hill(0.4, 1.8, 3, 3.2), shake = 1.7f * full * M.sin((float)t * 47), breath = (float)Hill(3.3, 3.6, 4.1, 4.5) * M.sin((float)(t - 3.3) * 11);
        V3 T(V3 rest, V3 load, V3 fire) => V3.Mix(rest, V3.Mix(load, fire, push), on);
        p.hip = T(p.hip, new V3(-12, -2 * side, 22 + 0.4f * shake), new V3(-9, 0, 24)); p.chest = T(p.chest, new V3(1, -1 * side, 37 + 0.5f * shake), new V3(9, 0, 36)); p.head = T(p.head, new V3(11 + 0.3f * shake, -3 * side, 59), new V3(19, 0.5f * shake, 57));
        p.hl = T(p.hl, new V3(-10, 12, 5), new V3(-15, 12, 5)); p.hr = T(p.hr, new V3(-10, -12, 5), new V3(-15, -12, 5));
        p.fl = T(p.fl, new V3(7, side > 0 ? 23 : -15, 31), new V3(32, 4, 31 + 0.6f * shake)); p.fr = T(p.fr, new V3(7, side > 0 ? 15 : -23, 31), new V3(32, -4, 31 - 0.6f * shake));
        p.headPitch = 0.24f + on * (-0.16f - 0.04f * push); p.earBack = 0.75f * on; p.mouth = 0.85f * push + max0(breath) * 0.4f; p.tailUp = 0.98f + 0.4f * on; p.tailWave = 0.1f + 0.2f * full; p.chest.z += breath * 1.6f; p.head.z += breath * 2.2f - 3 * (float)Hill(3.3, 3.6, 4.1, 4.5);
    }
    static float max0(float x) => Math.Max(0, x);
    public override void Build(Rig r) { var a = r.pose.fl; var b = r.pose.fr; paws = new V3((a.x + b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2 + r.pose.lift); }

    public override void Step()
    {
        if (dir == 0) dir = area.z - feet.x >= feet.x - area.x ? 1 : -1; if (Now(0.2)) sound("charge"); if (Now(Go)) { sound("beam"); flock(Act.fall, 0.5); }
        double push = Between(Go, Go + 0.35) * (1 - Between(3.15, 4.1)), small = light ? 0.62 : 1, tick = Math.Floor(t * 18); shift = new P2(-dir * 24 * k * push, 0); var hand = At(paws.x + 4 + 5 * Between(Go - 0.1, Go + 0.1), paws.y, paws.z);
        var ground = Off(feet, shift.x, 0);

        // While it loads: an aura behind it, stones that float up, light that streams in.
        double load = Hill(0.3, 1.5, Go, Go + 0.15);
        Aura(ground, load, small);
        for (int i = 0; i < (light ? 6 : 12); i++) Stone(i, 0.45, Go, 46, light ? 58 : 88, small);
        for (int i = 0; i < (light ? 16 : 40); i++)
        {
            double life = Dice(i + 400, 0.42, 0.7), born = 0.18 + i / (light ? 16.0 : 40) * 1.2, u = (t - born) / life; if (u <= 0 || u >= 1) continue;
            double angle = Dice(i + 420, 0, 2 * Math.PI), far = Dice(i + 440, 58, light ? 82 : 135) * k; P2 On(double v) { double q = 1 - v * v, a = angle + 1.5 * v; return Off(hand, Math.Cos(a) * far * q, Math.Sin(a) * far * q * 0.85); }
            double w = Dice(i + 460, 0.9, 1.9) * k * Math.Min(1, u * 4); Put(front, Glow.ribbon, On(Math.Max(0, u - 0.13)), On(u), w * 0.2, w, Own(i % 3 == 0 ? 0.75 : 0.25, Math.Min(1, u * 3)));
        }
        double ring = Hill(0.5, 1.2, Go - 0.05, Go); if (ring > 0.01) for (int i = 0; i < 2; i++) { double u = (t * 0.9 + i * 0.5) % 1; Put(back, Glow.ring, ground, (62 - 44 * u) * k * small, Own(0.2, 0.55 * ring * Math.Sin(u * Math.PI))); }

        // The ball, which stays in its paws as the mouth of the beam.
        double grow = Between(0.3, Go - 0.1) * (1 - Between(Stop, 3.25)), size = (4 + 13 * grow + 6 * Hill(Go - 0.05, Go + 0.08, Stop, 3.2)) * (1 + 0.07 * Math.Sin(t * 31)) * grow * k * (light ? 0.8 : 1);

        // The beam: a dark rim, its colour, and white inside. It gets thinner at the end instead of paler, so its pieces never show where they overlap.
        double thick = Hill(Go - 0.01, Go + 0.14, Stop - 0.12, 3.25);
        if (t > Go && thick > 0.01)
        {
            double edge = dir > 0 ? area.z + 30 * k : area.x - 30 * k, whole = Math.Abs(edge - hand.x); if (light) whole = Math.Min(whole, 620); double far = whole * Math.Min(1, (t - Go) / 0.2), R = (light ? 11 : 24) * k * thick; const int n = 24;
            double At1(int i) { double u = i / (double)n, x = u * whole; double wave = 1 + 0.08 * Math.Sin(x / (55 * k) - t * 34) + 0.05 * Math.Sin(x / (31 * k) - t * 47), start = 0.62 + 0.38 * M.smooth((float)(u * 7)), end = light && whole >= 619 ? 1 - M.smooth((float)((u - 0.6) / 0.4)) : 1; return R * wave * start * end; }
            P2 On(double x, double y = 0) => new P2(hand.x + dir * x, hand.y + y); double L(int i) => Math.Min(far, i * whole / n);
            // Coils and rings: the half that is behind the beam first.
            double Width(double x) => At1(Math.Min(n, (int)(x / whole * n)));
            void Coils(bool near)
            {
                double coil = Math.Min(far, (light ? 420 : 720) * k); int steps = light ? 26 : 44; for (int c = 0; c < (light ? 1 : 2); c++) for (int i = 0; i < steps; i++)
                {
                    double x = i * coil / steps, y = (i + 1) * coil / steps, a = x / (44 * k) - t * 15 + c * Math.PI, b = y / (44 * k) - t * 15 + c * Math.PI; double Out(double v) => Math.Min(1, v / (30 * k)) * (1.5 - 0.9 * v / coil); if (Math.Cos((a + b) / 2) > 0 != near) continue;
                    double wa = R * Out(x), wb = R * Out(y); Put(front, Glow.ribbon, On(x, Math.Sin(a) * wa), On(y, Math.Sin(b) * wb), 2.2 * k * thick * small * (1 - 0.6 * i / steps), 2.2 * k * thick * small * (1 - 0.6 * (i + 1) / steps), Own(near ? 0.7 : 0.1));
                }
                for (int j = 0; j < (light ? 1 : 3); j++)
                {
                    double u = (t - Go) * 1.7 - j * 0.42; u -= Math.Floor(Math.Max(0, u) / 1.26) * 1.26; if (u <= 0 || u >= 1) continue; double x = Math.Min(far, u * Math.Min(whole, 640 * k)), tall = R * (1.5 + 1.5 * M.smooth((float)(u * 2))), w = 2.6 * k * (1 - u) * small; const int m = 9;
                    for (int i = 0; i < m; i++) { double a = (near ? -0.5 : 0.5) * Math.PI + i * Math.PI / m, b = a + Math.PI / m; Put(front, Glow.ribbon, On(x + Math.Cos(a) * tall * 0.3, Math.Sin(a) * tall), On(x + Math.Cos(b) * tall * 0.3, Math.Sin(b) * tall), w, w, Own(near ? 0.55 : 0)); }
                }
            }
            Coils(false); if (!light) Put(front, Glow.bolt, On(0), On(far), R * 0.62, R * 0.62, Own(0, 0.9));
            foreach (var (share, white) in new[] { (1.0, 0.0), (0.76, 0.5), (0.5, 1.0) }) for (int i = 0; i < n && L(i) < far; i++) Put(front, Glow.ribbon, On(L(i)), On(L(i + 1)), At1(i) * share, At1(i + 1) * share, Own(white));
            Coils(true);
            // The front of it, before it leaves the screen, and drops that it loses on the way.
            if (far < whole) Put(front, Glow.star, On(far), R * 2, Own(0.6), t * 6);
            for (int i = 0; i < (light ? 8 : 22); i++) { double u = (t * Dice(i + 500, 1.4, 2.4) + Dice(i + 520)) % 1, x = (Dice(i + 540) * 0.75 + 0.25 * u) * far; Put(front, Glow.star, On(x, (i % 2 == 0 ? 1 : -1) * Width(x) * (1.05 + 1.3 * u)), Dice(i + 560, 3, 6.5) * k * (1 - u) * thick * small, Own(0.4), i); }
        }
        if (size > 0.4 * k)
        {
            Put(front, Glow.bolt, hand, size * 0.72, Own(0, 0.95)); Put(front, Glow.ribbon, hand, size, Own(0.12)); Put(front, Glow.ribbon, hand, size * 0.78, Own(0.6)); Put(front, Glow.ribbon, hand, size * 0.55, Own(1));
            if (t > 0.7) for (int i = 0; i < (light ? 2 : 4); i++) { double a = Dice((int)tick * 7 + i, 0, 6.283), r = size * Dice((int)tick * 5 + i, 1.5, 2.2); Arc(front, Off(hand, Math.Cos(a) * size * 0.8, Math.Sin(a) * size * 0.8), Off(hand, Math.Cos(a + 0.7) * r, Math.Sin(a + 0.7) * r), 1.1 * k, 0.4 * k, Own(0.3), (int)tick * 11 + i, 4 * k, 3); }
        }

        // The push: a ring over the ground and dust, and in the end sparks and smoke.
        double p = (t - Go) / 0.55; if (p > 0 && p < 1) { double o = 1 - (1 - p) * (1 - p); Put(back, Glow.ring, feet, (16 + (light ? 60 : 105) * o) * k, Own(0.3, 1 - p)); if (!light) Put(back, Glow.ring, feet, (10 + 66 * o) * k, Own(0.8, 0.8 * (1 - p))); }
        for (int i = 0; i < (light ? 5 : 11); i++) { double born = Go + Dice(i + 600) * 0.9, u = (t - born) / 0.8; if (u <= 0 || u >= 1) continue; Put(back, Glow.smoke, Off(feet, shift.x - dir * (14 + 52 * u * Dice(i + 610, 0.5, 1)) * k, (Dice(i + 620, -8, 8) + 16 * u) * k), (5 + 11 * u) * k * small, C("CFC8C0", 0.6 * (1 - u)), i + u); }
        for (int i = 0; i < (light ? 9 : 26); i++)
        {
            double born = Stop + 0.02 + Dice(i + 700) * 0.18, life = Dice(i + 710, 0.5, 0.95), u = (t - born) / life; if (u <= 0 || u >= 1) continue; double x = Dice(i + 720, 8, light ? 170 : 420) * k;
            Put(front, Glow.star, Off(hand, dir * (x + 25 * u * k), (Dice(i + 730, -13, 13) + Dice(i + 740, -26, 8) * u) * k), Dice(i + 750, 4, 9) * k * (1 - u) * small, Own(i % 3 == 0 ? 0.7 : 0.15), i + u * 2);
        }
        for (int i = 0; i < 7; i++) { double born = Stop + 0.1 + i * 0.11, u = (t - born) / 0.75; if (u <= 0 || u >= 1) continue; Put(front, Glow.smoke, Off(hand, dir * (3 + 9 * Dice(i + 800)) * k, (4 + 34 * u) * k), (3.5 + 7 * u) * k, C("DDDAE2", 0.65 * (1 - u)), i + u * 1.5); }
    }
}

/// It calls a cloud, and the lightning comes down into its paw.
sealed class Thunder : PowerShow
{
    const double Strike = 1.6;
    V3 paw = new V3(0, 34, 83), head = new V3(14, 0, 62); int side;
    public override double Length => 4.8;
    public override EyeMode? Eyes => t > 4.1 ? EyeMode.happy : t > 3.35 ? EyeMode.closed : EyeMode.open;

    public override void Pose(ref Pose p)
    {
        float up = Between(0.1, 0.55) * (1 - Between(2.5, 2.9)), hit = (float)Hill(Strike, Strike + 0.08, 2.3, 2.9), stiff = (float)Hill(Strike, Strike + 0.12, 3.2, 3.5), buzz = stiff * M.sin((float)t * 45), shake = (float)Hill(3.3, 3.45, 3.95, 4.15), w = M.sin((float)(t - 3.3) * 25);
        p.hip = V3.Mix(p.hip, new V3(-9, 0, 20), up); p.chest = V3.Mix(p.chest, new V3(4, 0, 39), up); p.head = V3.Mix(p.head, new V3(7, side > 0 ? -5 : 5, 61), up); p.hl = V3.Mix(p.hl, new V3(0, 11, 5), up); p.hr = V3.Mix(p.hr, new V3(0, -11, 5), up);
        var high = new V3(0, side > 0 ? 34 : -34, 83); if (side > 0) p.fl = V3.Mix(p.fl, high, up); else p.fr = V3.Mix(p.fr, high, up);
        p.headPitch = 0.24f + 0.3f * up; p.earBack = -0.15f * stiff + 0.4f * shake; p.tailUp = 0.98f + 0.55f * stiff; p.tailCurl = 0.135f - 0.13f * stiff; p.mouth = 0.6f * hit; p.squash = 0.09f * stiff; p.lift = 5 * (float)Hill(Strike, Strike + 0.12, Strike + 0.2, Strike + 0.5);
        p.head.y += 1.1f * buzz + 6 * shake * w; p.hip.y += -0.9f * buzz - 5 * shake * w; p.chest.y += 2 * shake * w; p.headRoll = 0.55f * shake * w; p.tailSide = 0.9f * shake * M.sin((float)(t - 3.3) * 25 - 1);
    }
    public override void Build(Rig r) { var a = side > 0 ? r.pose.fl : r.pose.fr; paw = new V3(a.x, a.y, a.z + 4 + r.pose.lift); head = new V3(r.pose.head.x, r.pose.head.y, r.pose.head.z + r.pose.lift); }

    public override void Step()
    {
        if (side == 0) side = Math.Cos(heading) <= 0 ? 1 : -1; if (Now(Strike)) { sound("thunder"); flock(Act.fall, 0.5); }
        double small = light ? 0.7 : 1, u, tall = Math.Min(172 * k, area.w - feet.y - 24 * k); int tick = (int)(t * 18); var hand = At(paw.x, paw.y, paw.z); var sky = Off(feet, (hand.x - feet.x) * 0.5, Math.Max(tall, 120 * k)); var middle = At(0, 0, 36);

        // The cloud comes together from both sides, dark below, and drifts apart when it has given everything.
        double gone = Between(Strike + 0.5, Strike + 1.5); int puffs = light ? 15 : 20;
        for (int i = 0; i < puffs && gone < 1; i++)
        {
            double born = 0.15 + 0.6 * Dice(i), come = Between(born, born + 0.8), x = (i / (puffs - 1.0) * 2 - 1), from = Math.Sign(x == 0 ? 1 : x) * (1 - come) * 46, high = (1 - x * x) * 24; bool low = i % 2 == 0; if (come <= 0) continue;
            var c = C(low ? "4B5068" : i % 4 == 1 ? "8C92AB" : "737992", 0.97 * come * (1 - gone)); double r = (low ? 23 : 21) * (0.6 + 0.4 * come) * (1 - 0.35 * Math.Abs(x)) * k * (light ? 0.88 : 1) * (1 + 0.25 * gone);
            Put(front, Glow.smoke, Off(sky, (x * 62 * small + from + x * 26 * gone) * k, (low ? -2 : 4 + high * Dice(i + 30, 0.5, 1)) * k + 2.5 * k * Math.Sin(t * 2 + i)), r, c, i * 1.3 + t * 0.25 * (low ? 1 : -1));
        }
        double fill = Hill(0.7, 1.4, Strike, Strike + 0.3); if (fill > 0.02) for (int i = 0; i < (light ? 1 : 3); i++) { double x = Dice(tick * 3 + i, -38, 38) * small; Arc(front, Off(sky, x * k, Dice(tick + i, -4, 5) * k), Off(sky, (x + Dice(tick * 5 + i, -20, 20)) * k, -Dice(tick * 7 + i, 12, 26) * k), 1.3 * k * fill, 0.4 * k, Own(0.35), tick * 13 + i, 5 * k, 4); }
        for (int i = 0; i < (light ? 5 : 11); i++) Stone(i + 30, 0.7, Strike, 30, light ? 52 : 78, small);
        if (t > 0.6 && t < Strike) { double q = Hill(0.6, 1.3, Strike - 0.05, Strike); Put(front, Glow.bolt, hand, 3.4 * k * q, Own(0.2, 0.9)); Put(front, Glow.core, hand, 4.6 * k * q, Own(1)); }

        // One great bolt that keeps its shape, and gets thinner instead of flickering.
        u = (t - Strike) / 0.62;
        if (u > 0 && u < 1)
        {
            double w = 9 * k * small * (1 - u) * (1 - u * 0.35) * Math.Min(1, u * 14 + 0.3); var top = new P2(sky.x + 34 * k, area.w + 12); if (light || top.y - sky.y < 20 * k) top = Off(sky, 5 * k, 10 * k);
            int n = light ? 6 : 11; var pts = new P2[n + 1]; for (int i = 0; i <= n; i++) { double v = i / (double)n; pts[i] = Off(Mix(top, hand, v), i == 0 || i == n ? 0 : (Dice(i + 200) * 2 - 1) * Math.Min(17 * k, (top.y - hand.y) * 0.09) + (i % 2 == 0 ? 5 : -5) * k, 0); }
            var c = Own(0.12, Math.Min(1, (1 - u) * 2.5));
            for (int j = 0; j < (light ? 2 : 5); j++) { int i = 2 + j * 2; double way = j % 2 == 0 ? 1 : -1, l = Math.Min(62 * k, (top.y - hand.y) * 0.3) * Dice(j + 230, 0.7, 1.15); var end = Off(pts[i], way * l, -l * 0.85); if (end.y < feet.y) end.y = feet.y; Arc(front, pts[i], end, w * 0.42, w * 0.07, c, 50 + j, 8 * k, 5); }
            foreach (var g in new[] { Glow.bolt, Glow.core }) for (int i = 0; i < n; i++) Put(front, g, pts[i], pts[i + 1], w * (0.7 + 0.3 * i / n), w * (0.7 + 0.3 * (i + 1) / n), c);
            Put(front, Glow.star, hand, 30 * k * small * (1 - u), Own(0.75, 1), 0.35 + u * 0.5);
        }
        // One soft flash behind it, rings over the ground, and sparks.
        u = (t - Strike) / 0.7; if (u > 0 && u < 1) for (int i = 0; i < 3; i++) Put(back, Glow.smoke, middle, (light ? 62 : 118) * k * (0.75 + 0.25 * u), Own(0.6, 0.26 * Math.Min(1, u * 8) * (1 - u) * (1 - u)), i * 2.1);
        for (int i = 0; i < (light ? 1 : 3); i++) { u = (t - Strike - i * 0.12) / 0.6; if (u <= 0 || u >= 1) continue; double o = 1 - (1 - u) * (1 - u); Put(back, Glow.ring, feet, (12 + ((light ? 66 : 112) - 22 * i) * o) * k, Own(i == 1 ? 0.8 : 0.2, 1 - u)); }
        for (int i = 0; i < (light ? 10 : 24); i++) { double life = Dice(i + 830, 0.45, 0.85); u = (t - Strike) / life; if (u <= 0 || u >= 1) continue; double a = i * 2.4, far = Dice(i + 840, 40, light ? 62 : 104) * (1 - (1 - u) * (1 - u)); Put(i % 2 == 0 ? front : back, Glow.star, Off(middle, Math.Cos(a) * far * k, (Math.Sin(a) * far * 0.75 - 26 * u * u) * k), Dice(i + 850, 5, 10) * k * (1 - u) * small, Own(i % 3 == 0 ? 0.8 : 0.2), a + u * 3); }

        // It is full of it: a glow around it, and small arcs that run over its fur.
        double glow = Hill(Strike + 0.05, Strike + 0.35, 3.0, 3.6);
        if (glow > 0.02)
        {
            Aura(feet, glow, small);
            for (int i = 0; i < (light ? 2 : 5); i++)
            {
                int q = (int)(t * 12 + i * 0.37), z = q * 17 + i * 5; double a = Dice(z, 0, 6.283), b = a + Dice(z + 1, 0.5, 1.2), high = Dice(z + 2, 14, 66); P2 On(double v, double h) => At(Math.Cos(v) * 24 + 2, Math.Sin(v) * 17, h); if (Dice(z + 3) > glow) continue;
                Arc(front, On(a, high), On(b, Math.Max(6, high + Dice(z + 4, -20, 20))), 1.25 * k, 0.4 * k, Own(0.35), z, 5 * k, 4);
            }
        }
        // What is left of it is shaken off.
        for (int i = 0; i < (light ? 7 : 14); i++) { double born = 3.4 + 0.5 * Dice(i + 900); u = (t - born) / 0.55; if (u <= 0 || u >= 1) continue; double way = i % 2 == 0 ? 1 : -1; var from = At(head.x * (i % 3) / 2, 0, 24 + (head.z - 18) * (i % 3) / 2); Put(front, Glow.star, Off(from, way * (15 + Dice(i + 910, 22, 46) * u) * k, (Dice(i + 920, 4, 26) * u - 42 * u * u) * k), Dice(i + 930, 4, 7.5) * k * (1 - u), Own(0.35), i + u * 4); }
    }
}
