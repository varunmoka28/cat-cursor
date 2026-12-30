using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

/// The silly shows. What they have in common: they know where the nose and the rump are, and draw a comic over the character.
abstract class Silly : Scene
{
    readonly List<Action<Graphics>> ink = new List<Action<Graphics>>(); double l, b, r, u; V3 noseAt = new V3(42, 0, 52), rumpAt = new V3(-31, 0, 30), crownAt = new V3(20, 0, 82); bool begun;
    protected P2 nose, rump, crown; protected bool left = true, picture;      // left: which way it looked when the show began
    /// Angles are given for somebody who looks to the left.
    protected float Way(float a) => left ? a : M.wrapAngle(-M.PI - a);
    /// So far along the way `a`, on the ground.
    protected P2 Along(float a, double units) { double w = Way(a); return new P2(Math.Cos(w) * units * k, Math.Sin(w) * 0.42 * units * k); }

    public sealed override void Step()
    {
        if (!begun) { begun = true; left = Math.Cos(heading) <= 0; picture = s.animal == Animal.picture; }
        if (picture) { double d = left ? -1 : 1; P2 P(double x, double y) => new P2(feet.x + shift.x + d * x * k, feet.y + shift.y + y * k); nose = P(26, 26); rump = P(-32, 18); crown = P(0, 66); }
        else { nose = At(noseAt.x, noseAt.y, noseAt.z); rump = At(rumpAt.x, rumpAt.y, rumpAt.z); crown = At(crownAt.x, crownAt.y, crownAt.z); }
        ink.Clear(); l = b = 1e9; r = u = -1e9; Play();
    }
    protected abstract void Play();
    public override void Build(Rig x)
    {
        var p = x.pose; float lift = p.lift; V3 n = x.H(20, 0, -6), c = x.H(0, 0, 20); noseAt = new V3(n.x, n.y, n.z + lift); crownAt = new V3(c.x, c.y, c.z + lift);
        V3 h = s.animal == Animal.centaur ? p.hip + p.tailBase + new V3(-12, 0, 0) : p.hip - new V3(p.hipR * s.chub * 0.95f, 0, 0); rumpAt = new V3(h.x, h.y, h.z + lift - 2);
    }
    /// Something to draw in this frame. It reaches `far` points around `at`.
    protected void Ink(P2 at, double far, Action<Graphics> draw) { ink.Add(draw); l = Math.Min(l, at.x - far); r = Math.Max(r, at.x + far); b = Math.Min(b, at.y - far); u = Math.Max(u, at.y + far); }
    public override RectangleF? Paper => ink.Count == 0 ? (RectangleF?)null : RectangleF.FromLTRB((float)l, (float)b, (float)r, (float)u);
    public override void Paint(Graphics g) { foreach (var x in ink) x(g); }

    protected void Say(string text, P2 at, double size, string fill, string edge, double alpha, double turn, double big)
    {
        if (alpha <= 0.01 || big <= 0.02) return; double far = size * k * big * (0.42 * text.Length + 0.9); at.x = Math.Max(area.x + far, Math.Min(area.z - far, at.x)); at.y = Math.Min(area.w - size * k * big, at.y);
        Ink(at, far, g => Word(g, text, at.x, at.y, size * k, fill, edge, alpha, turn, big));
    }
    protected static void Oval(Graphics g, double x, double y, double rx, double ry, string fill, double alpha = 1, string edge = null, double line = 0)
    {
        if (rx < 0.05 || ry < 0.05) return; var q = new RectangleF((float)(x - rx), (float)(y - ry), (float)(2 * rx), (float)(2 * ry));
        if (fill != null) using (var c = new SolidBrush(Style.Rgb(fill, alpha))) g.FillEllipse(c, q); if (edge != null) using (var c = new Pen(Style.Rgb(edge, alpha), (float)line)) g.DrawEllipse(c, q);
    }
    protected static Pen Line(string hex, double w, double alpha = 1) => new Pen(Style.Rgb(hex, alpha), (float)Math.Max(0.1, w)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    protected static PointF F(double x, double y) => new PointF((float)x, (float)y);
    /// A drop, its tip to where it came from.
    protected void Drop(P2 p, P2 v, double size, string fill, string edge, double alpha = 1)
    {
        Ink(p, size * 2.6, g =>
        {
            var st = g.Save(); g.TranslateTransform((float)p.x, (float)p.y); g.RotateTransform((float)(Math.Atan2(v.y, v.x) * 57.29578)); float z = (float)size;
            using (var q = new GraphicsPath()) { q.AddBezier(-2.1f * z, 0, -0.9f * z, 0.35f * z, -0.6f * z, z, 0.1f * z, z); q.AddBezier(0.1f * z, z, 1.35f * z, z, 1.35f * z, -z, 0.1f * z, -z); q.AddBezier(0.1f * z, -z, -0.6f * z, -z, -0.9f * z, -0.35f * z, -2.1f * z, 0); q.CloseFigure(); using (var c = Line("FFFFFF", z * 0.9, alpha)) g.DrawPath(c, q); using (var c = Line(edge, z * 0.35, alpha)) g.DrawPath(c, q); using (var c = new SolidBrush(Style.Rgb(fill, alpha))) g.FillPath(c, q); }
            g.Restore(st);
        });
    }

    protected sealed class Bit { public P2 p, v; public double age, life = 1, r, turn, spin, fall, floor = -1e9; public int n; }
    /// Moves what flies around. `slow` is how quickly the air stops it.
    protected void Fly(List<Bit> all, double slow)
    {
        double f = Math.Exp(-slow * dt); foreach (var x in all) { x.age += dt; x.v.y -= x.fall * k * dt; x.p.x += x.v.x * dt; x.p.y += x.v.y * dt; x.v.x *= f; x.v.y *= f; x.turn += x.spin * dt; if (x.p.y < x.floor) { x.p.y = x.floor; x.v = new P2(); x.spin = 0; } }
        all.RemoveAll(x => x.age >= x.life);
    }
    double owed;
    /// How many new ones there are in this frame, at so many a second.
    protected int Some(double rate) { owed = Math.Min(20, owed + rate * dt * (light ? 0.5 : 1)); int n = (int)owed; owed -= n; return n; }
    /// Quick, and a little too far at first.
    protected double Pop(double at, double time = 0.22) { double q = (t - at) / time; return q <= 0 ? 0 : q >= 1 ? 1 : 1 + 2.4 * Math.Pow(q - 1, 3) + 1.4 * Math.Pow(q - 1, 2); }
    protected float Shake(double fast, double wide) => (float)(Math.Sin(t * fast) * wide);
    protected static void Fan(ref Pose p, V3 up, V3 swing, bool leftPaw) { if (leftPaw) p.fl = up + swing; else p.fr = up + swing; }
}

/// Innocent looks, a lifted rump, and a cloud that comes back to its owner.
sealed class Fart : Silly
{
    const double Bang = 1.25, Over = 2.2, Smell = 2.95; const float Side = -2.9f; readonly List<Bit> cloud = new List<Bit>(); int count;
    public override double Length => 4.9;
    public override float? Face => t < 0.3 ? (float?)null : t > 4.3 ? (float?)null : t < 2.45 ? Way(Side) : Way(-2.2f);
    public override EyeMode? Eyes => t < 0.62 ? EyeMode.open : t < Bang ? EyeMode.closed : t < Smell - 0.35 ? EyeMode.happy : t < Smell ? EyeMode.open : t < 4.35 ? EyeMode.dizzy : EyeMode.closed;
    public override void Pose(ref Pose p)
    {
        float look = Between(0.05, 0.2) * (1 - Between(0.55, 0.7)); p.headYaw = look * 0.75f * M.sin((float)t * 11); p.earBack = 0.25f * look;
        float push = Between(0.6, 0.85) * (1 - Between(Over - 0.1, Over + 0.2)), out1 = Between(Bang, Bang + 0.08) * (1 - Between(Over - 0.15, Over + 0.1));
        p.hip.z += 9 * push + 2 * out1 * Shake(74, 1); p.hip.x += 2 * push; p.chest.z -= 9 * push; p.chest.x += 5 * push; p.head += new V3(6 * push + Shake(81, 0.9 * push), Shake(67, 0.8 * push), -15 * push); p.fl.x += 11 * push; p.fr.x += 11 * push; p.tailUp += 0.75f * push; p.tailWave += 0.5f * out1; p.earBack += 0.8f * push * (1 - out1); p.squash = -0.05f * push * (1 - out1) + 0.04f * out1 * Shake(60, 1); p.lift = 2.5f * out1 * M.abs(Shake(38, 1));
        float ease = Between(Over, Over + 0.25) * (1 - Between(Smell - 0.3, Smell - 0.15)); p.head.z += 3 * ease; p.headPitch += 0.12f * ease; p.hip.z -= 3 * ease;       // so much better
        float sniff = Between(Smell - 0.35, Smell - 0.25) * (1 - Between(Smell, Smell + 0.1)); p.head += new V3(3, 0, 5) * sniff; p.headPitch += (0.3f + Shake(48, 0.07)) * sniff;
        float bad = Between(Smell, Smell + 0.12) * (1 - Between(4.3, 4.6)); p.head += new V3(-5 * bad, Shake(9, 2.5 * bad), 1.5f * bad); p.headRoll = Shake(7, 0.16 * bad); p.earBack += bad; p.mouth = 0.45f * bad; p.tailUp -= 0.5f * bad; Fan(ref p, V3.Mix(p.fl, new V3(33, 3, 40), bad), new V3(0, 6 * bad * Shake(26, 1), 7 * bad * Shake(26, 1)), true);
    }
    protected override void Play()
    {
        if (Now(Bang)) sound("fart"); if (Now(Bang + 0.45)) flock(Act.fall, 0.7);
        var ahead = Along(Side, 1); double way = 40 * (Between(Bang, Over) - Between(3.75, 4.7)); shift = new P2(ahead.x * way, ahead.y * way + (t > Bang && t < Over ? 1.6 * k * Shake(52, 1) : 0)); double d = Math.Max(0.01, M.hypot(ahead.x, ahead.y)), bx = -ahead.x / d, by = -ahead.y / d;
        if (t >= Bang && t < Over) for (int n = Some(19); n > 0; n--) { double q = (Over - t) / (Over - Bang), fast = (60 + 110 * q) * k; cloud.Add(new Bit { p = new P2(rump.x + bx * 5 * k, rump.y + by * 5 * k + R(-3, 3) * k), v = new P2(bx * fast + R(-16, 16) * k, by * fast + R(-14, 26) * k), r = R(8, 15) * (0.6 + 0.4 * q), life = R(2.0, 2.9), turn = R(0, 6), n = count++ }); }
        // What went out behind comes back to its nose.
        double pull = t > Over + 0.1 && t < 4 ? 2.6 : 0; foreach (var x in cloud) { double go = pull * (x.n % 3 == 0 ? 0.35 : 1); x.v.x += (crown.x - x.p.x) * go * dt; x.v.y += ((crown.y + 17 * k - x.p.y) * go + 7 * k) * dt; } Fly(cloud, 2.3);
        double Size(Bit x) => x.r * k * (1 - Math.Exp(-7 * x.age)) * (1 + 0.25 * x.age) * Math.Min(1, (x.life - x.age) * 3.4);
        if (!light) foreach (var x in cloud) { double z = Size(x); if (z > 0.5) Put(back, Glow.smoke, x.p, z * 2.1, C("9FCB4A", 0.30 * Math.Min(1, (x.life - x.age) * 2)), x.turn + x.age); }
        if (cloud.Count > 0)
        {
            foreach (var x in cloud) Ink(x.p, Size(x) + 3 * k, g => Oval(g, x.p.x, x.p.y, Size(x) + 1.7 * k, Size(x) + 1.7 * k, "5E8F2A"));
            foreach (var x in cloud) Ink(x.p, Size(x), g => Oval(g, x.p.x, x.p.y, Size(x), Size(x), "B9DD5E"));
            foreach (var x in cloud) Ink(x.p, Size(x), g => { double z = Size(x); Oval(g, x.p.x - 0.18 * z, x.p.y + 0.22 * z, z * 0.55, z * 0.5, "D6EE8E"); });
            double mx = 0, my = 0; foreach (var x in cloud) { mx += x.p.x; my += x.p.y; } var mid = new P2(mx / cloud.Count, my / cloud.Count); double strong = Between(1.7, 2.0) * (1 - Between(4.0, 4.5));
            if (strong > 0.02) for (int i = -1; i <= 1; i++) { int j = i; var foot = new P2(mid.x + j * 15 * k, mid.y + (13 + 4 * Math.Sin(t * 2.3 + j * 2)) * k); Stink(foot, 21 * k, t * 5 + j * 1.7, strong); }
        }
        double show = Between(Bang, Bang + 0.06) * (1 - Between(2.25, 2.5)); if (show > 0) { double rattle = t < Over ? 1 : 0; Say("PFFFT!", new P2(rump.x + bx * 42 * k + Shake(71, 1.6 * k * rattle), rump.y + by * 42 * k + 43 * k + Shake(83, 1.4 * k * rattle)), 25, "D9F57A", "3E6B1E", show, (left ? -0.12 : 0.12) + Shake(39, 0.05 * rattle), Pop(Bang) * (1 + 0.05 * Shake(44, rattle))); }
        double strain = Between(0.72, 0.85) * (1 - Between(Bang - 0.05, Bang + 0.05)); if (strain > 0) Sweat(strain);
    }
    void Stink(P2 p, double tall, double phase, double alpha) => Ink(new P2(p.x, p.y + tall / 2), tall, g =>
    {
        var q = new PointF[9]; for (int i = 0; i < 9; i++) { double f = i / 8.0; q[i] = F(p.x + Math.Sin(phase - f * 7) * 3.4 * k * (0.4 + f), p.y + f * tall); }
        using (var c = Line("F6FFD8", 4.4 * k, 0.8 * alpha)) g.DrawCurve(c, q); using (var c = Line("5E8F2A", 2.1 * k, alpha)) g.DrawCurve(c, q);
    });
    void Sweat(double a) { for (int i = 0; i < 3; i++) { double q = M.frac((float)(t * 2.1 + i / 3.0)), w = 0.5 + i * 0.55 + (left ? 0 : 0.3); var v = new P2(Math.Cos(w) * 1, Math.Sin(w)); Drop(new P2(crown.x + v.x * (10 + 17 * q) * k, crown.y + v.y * (3 + 15 * q) * k), new P2(-v.x, -v.y), 2.1 * k * (1 - 0.4 * q), "8FD6FF", "3C8FC4", a * Math.Min(1, (1 - q) * 3)); } }
}

/// A belly like a balloon, a very wide mouth, and then nobody wants to have done it.
sealed class Burp : Silly
{
    const double Bang = 0.95, Over = 1.8, Hic = 2.75; readonly List<Bit> bubbles = new List<Bit>();
    public override double Length => 3.7;
    public override float? Face => t < 3.4 ? Way(-2.3f) : (float?)null;
    public override EyeMode? Eyes => t < 0.3 ? EyeMode.open : t < Over ? EyeMode.closed : t < 2.05 ? EyeMode.open : t < Hic ? EyeMode.happy : t < Hic + 0.3 ? EyeMode.open : EyeMode.happy;
    public override void Pose(ref Pose p)
    {
        float full = Between(0.1, 0.8) * (1 - Between(Bang, Bang + 0.4)), wob = Shake(23, 1) * full, open = Between(Bang - 0.05, Bang + 0.04) * (1 - Between(Over - 0.1, Over + 0.05));
        p.hipR += 4.5f * full + 0.5f * wob; p.chestR += 5 * full - 0.5f * wob; p.head += new V3(-5, 0, 3) * full; p.headPitch += 0.22f * full; p.earBack = 0.3f * full + 0.8f * open; p.squash = 0.03f * wob;
        p.head += new V3(8, 0, -1) * open; p.head.y += Shake(63, 0.9 * open); p.headPitch += 0.18f * open; p.mouth = open * (1 + 0.12f * Shake(48, 1)); p.chest.x += 3 * open; p.hip.x -= 2 * open; p.tailUp += 0.5f * open; p.tailWave += 0.4f * open;
        float shy = Between(1.95, 2.15) * (1 - Between(3.35, 3.6)); Fan(ref p, V3.Mix(p.fl, new V3(38, 9, 45), shy), new V3(0, 0, 0), true); p.headRoll = 0.14f * shy + Shake(5, 0.04 * shy); p.headPitch -= 0.1f * shy; p.headYaw = (left ? 0.18f : -0.18f) * shy; p.earBack += 0.5f * shy;
        double h = t - Hic; if (h > 0 && h < 0.3) { p.lift = 9 * M.sin((float)(h / 0.3) * M.PI); p.squash = 0.08f; p.earBack = 0; }
    }
    protected override void Play()
    {
        if (Now(Bang)) sound("burp"); if (Now(Bang + 0.3)) flock(Act.meow, 0.9);
        var ahead = Along(-2.6f, 1); double kick = 9 * (Between(Bang, Bang + 0.12) - Between(Over, 2.3)); shift = new P2(-ahead.x * kick, -ahead.y * kick); double d = Math.Max(0.01, M.hypot(ahead.x, ahead.y)), fx = ahead.x / d, fy = ahead.y / d;
        // Rumbling before it comes
        double rumble = Between(0.25, 0.4) * (1 - Between(Bang - 0.12, Bang)); if (rumble > 0) for (int i = 0; i < 2; i++) { int j = i; double z = (24 + 5 * j + 2 * Math.Sin(t * 21)) * k; var c = new P2(feet.x + shift.x, feet.y + 27 * k); Ink(c, z + 14 * k, g => { foreach (int side in new[] { -1, 1 }) { var q = new PointF[5]; for (int n = 0; n < 5; n++) { double a = (n - 2) * 0.26; q[n] = F(c.x + side * (z + 8 * k + (n % 2 == 0 ? 0 : 2.6 * k)) * Math.Cos(a), c.y + (z + 8 * k) * Math.Sin(a)); } using (var w = Line("FFFFFF", 4 * k, 0.8 * rumble)) g.DrawCurve(w, q); using (var w = Line("6B7280", 1.8 * k, rumble * (j == 0 ? 0.9 : 0.5))) g.DrawCurve(w, q); } }); }
        // Rings that wobble out of the mouth, wider and wider
        var mouth = new P2(nose.x - fx * 2 * k, nose.y - 4 * k); int rings = light ? 3 : 6; for (int i = 0; i < rings; i++)
        {
            double q = (t - Bang - i * (Over - Bang) / rings) / 0.62; if (q <= 0 || q >= 1) continue; double far = (8 + 62 * q) * k, z = (5 + 25 * q) * k, a = Math.Min(1, (1 - q) * 2.2); var c = new P2(mouth.x + fx * far, mouth.y + (fy * far) + 7 * q * k); int seed = i;
            Ink(c, z * 1.4 + 4 * k, g => { var ps = new PointF[14]; for (int n = 0; n < 14; n++) { double an = n * 2 * Math.PI / 14, rr = z * (1 + 0.07 * Math.Sin(an * 4 + t * 26 + seed)); ps[n] = F(c.x + Math.Cos(an) * rr * 0.5, c.y + Math.Sin(an) * rr); } using (var w = Line("FFFFFF", 4.6 * k, 0.75 * a)) g.DrawClosedCurve(w, ps); using (var w = Line("8DB92E", 2.5 * k, a)) g.DrawClosedCurve(w, ps); });
        }
        if (t >= Bang && t < Over) for (int n = Some(15); n > 0; n--) bubbles.Add(new Bit { p = mouth, v = new P2(fx * R(50, 170) * k, fy * 60 * k + R(-15, 45) * k), r = R(2.5, 6.5), life = R(0.8, 1.5), fall = -34, turn = R(0, 6) }); if (Now(Hic)) bubbles.Add(new Bit { p = mouth, v = new P2(fx * 30 * k, 22 * k), r = 7, life = 0.8, fall = -40 }); Fly(bubbles, 2);
        foreach (var x in bubbles)
        {
            double z = x.r * k * Math.Min(1, x.age * 9), gone = (x.life - x.age) / 0.1; var c = new P2(x.p.x + 2 * k * Math.Sin(x.age * 7 + x.turn), x.p.y);
            if (gone < 1) Ink(c, z * 2, g => { using (var w = Line("8DB92E", 1.4 * k, gone)) for (int n = 0; n < 5; n++) { double a = n * 1.2566 + x.turn; g.DrawLine(w, F(c.x + Math.Cos(a) * z, c.y + Math.Sin(a) * z), F(c.x + Math.Cos(a) * z * 1.6, c.y + Math.Sin(a) * z * 1.6)); } });
            else Ink(c, z + 2 * k, g => { Oval(g, c.x, c.y, z, z, "DDF2A0", 0.55, "7FA82A", 1.5 * k); Oval(g, c.x - z * 0.35, c.y + z * 0.35, z * 0.24, z * 0.24, "FFFFFF", 0.95); });
        }
        double show = Between(Bang, Bang + 0.05) * (1 - Between(1.95, 2.2)), rattle = t < Over ? 1 : 0; if (show > 0) Say("BUUURP!", new P2(nose.x + fx * 26 * k + Shake(58, 1.5 * k * rattle), Math.Max(nose.y + 42 * k, crown.y + 13 * k) + Shake(71, 1.3 * k * rattle)), 25, "FFE45C", "A3541A", show, (left ? 0.10 : -0.10) + Shake(33, 0.04 * rattle), Pop(Bang) * (0.85 + 0.25 * Between(Bang, Over)));
        double hic = Between(Hic, Hic + 0.05) * (1 - Between(Hic + 0.4, Hic + 0.6)); if (hic > 0) Say("hic!", new P2(nose.x + fx * 14 * k, crown.y + 9 * k), 15, "FFFFFF", "5B6478", hic, left ? 0.15 : -0.15, Pop(Hic, 0.15));
        double shy = Between(2.05, 2.2) * (1 - Between(3.3, 3.5)); if (shy > 0) { double q = M.frac((float)(t * 0.8)); Drop(new P2(crown.x - fx * 15 * k, crown.y - (1 + 11 * q) * k), new P2(0, -1), 3 * k, "8FD6FF", "3C8FC4", shy * Math.Min(1, (1 - q) * 4)); }
    }
}

/// Two false starts, a storm, and what is left hanging from the nose.
sealed class Sneeze : Silly
{
    const double Bang = 1.55, Bubble = 2.25, Burst = 3.75; const float Side = -2.66f; readonly List<Bit> drops = new List<Bit>(), dust = new List<Bit>();
    public override double Length => 4.7;
    public override float? Face => t < 4.35 ? Way(t < 1.95 ? Side : -2.35f) : (float?)null;
    public override EyeMode? Eyes => t < 0.2 ? EyeMode.open : t < 0.5 ? EyeMode.closed : t < 0.72 ? EyeMode.open : t < 2.0 ? EyeMode.closed : t < Burst ? (t < 2.35 ? EyeMode.dizzy : EyeMode.closed) : EyeMode.open;
    public override void Pose(ref Pose p)
    {
        float one = Between(0.15, 0.4) * (1 - Between(0.5, 0.65)), two = Between(0.72, 1.35) * (1 - Between(Bang - 0.03, Bang + 0.03)), wind = 0.5f * one + two, bang = Between(Bang - 0.02, Bang + 0.05) * (1 - Between(Bang + 0.3, Bang + 0.6));
        p.head += new V3(-10, 0, 6) * wind; p.chest += new V3(-3, 0, 3) * wind; p.headPitch += 0.42f * wind; p.mouth = 0.55f * wind + bang; p.earBack = 0.7f * wind + bang; p.head.y += Shake(70, 0.7 * two); p.chestR += 2.5f * wind;
        p.head += new V3(9, 0, -19) * bang; p.chest += new V3(2, 0, -7) * bang; p.hip.z += 5 * bang; p.headPitch -= 0.35f * bang; p.lift = 8 * M.sin(clamp((t - Bang) / 0.35) * M.PI); p.tailUp += 0.6f * bang; p.squash = -0.08f * bang;
        float dull = Between(2.1, 2.4) * (1 - Between(Burst, Burst + 0.03)), breath = M.sin((float)(t - Bubble) * 5.2f); p.head += new V3(1, 0, -5 + 1.2f * breath) * dull; p.headPitch -= 0.06f * dull; p.chest.z += 0.8f * breath * dull; p.headRoll = 0.10f * dull; p.tailUp -= 0.6f * dull;       // half asleep
        double j = t - Burst; if (j > 0 && j < 0.35) { p.lift = 13 * M.sin((float)(j / 0.35) * M.PI); p.tailUp += 0.6f; p.squash = 0.1f; p.head.z += 4; }
    }
    static float clamp(double x) => (float)Math.Max(0, Math.Min(1, x));
    protected override void Play()
    {
        if (Now(Bang - 0.1)) sound("sneeze"); if (Now(Bang + 0.05)) flock(Act.bothPaws, 0.3); if (Now(Burst)) sound("plop");
        var ahead = Along(Side, 1); double back1 = 46 * (1 - Math.Exp(-9 * Math.Max(0, t - Bang))) * (1 - Between(3.95, 4.6)); shift = new P2(-ahead.x * back1, -ahead.y * back1); double d = Math.Max(0.01, M.hypot(ahead.x, ahead.y)), fx = ahead.x / d, fy = ahead.y / d;
        void Ah(string w, double from, double to, double size, double up) { double a = Between(from, from + 0.1) * (1 - Between(to - 0.1, to)); if (a > 0) Say(w, new P2(nose.x + fx * 16 * k, nose.y + up * k), size, "FFFFFF", "5B6478", a, left ? 0.1 : -0.1, Pop(from)); }
        Ah("ah...", 0.18, 0.62, 13, 21); Ah("AAH...", 0.85, Bang, 18, 27);
        if (Now(Bang))
        {
            for (int i = light ? 12 : 26; i > 0; i--) { double a = R(-0.42, 0.34), v = R(150, 430) * k, c = Math.Cos(a), q = Math.Sin(a); drops.Add(new Bit { p = nose, v = new P2(fx * v * c, fy * v * c + v * q), r = R(1.6, 3.9), life = R(0.7, 1.25), fall = 330, floor = nose.y - (44 + R(-8, 9)) * k, n = i }); }
            for (int i = light ? 4 : 11; i > 0; i--) dust.Add(new Bit { p = nose, v = new P2(fx * R(90, 330) * k, fy * 120 * k + R(-55, 50) * k), r = R(6, 11), life = R(0.45, 0.8), turn = R(0, 6), spin = R(-3, 3) });
        }
        Fly(drops, 1.5); Fly(dust, 3.4); foreach (var x in dust) Put(front, Glow.smoke, x.p, x.r * k * (1 + 2.2 * x.age), C("D8F0F8", 0.72 * Math.Min(1, (x.life - x.age) * 3)), x.turn);
        foreach (var x in drops) { bool flat = x.p.y <= x.floor + 0.01; double a = Math.Min(1, (x.life - x.age) * 4); string c = x.n % 4 == 0 ? "C6E886" : "BDEBFF", e = x.n % 4 == 0 ? "7FA82A" : "56A6CC"; if (flat) Ink(x.p, x.r * 2.4 * k, g => Oval(g, x.p.x, x.p.y, x.r * 1.8 * k, x.r * 0.6 * k, c, a, e, 0.8 * k)); else Drop(x.p, x.v, x.r * k, c, e, a); }
        // Speed lines behind it
        double rush = Between(Bang, Bang + 0.04) * (1 - Between(Bang + 0.22, Bang + 0.42)); if (rush > 0) for (int i = 0; i < 4; i++) { double h = (8 + 14 * i) * k, x0 = 46 * k, len = (18 + 7 * (i % 2)) * k; var a = new P2(feet.x + shift.x + fx * x0, feet.y + h); Put(back, Glow.ribbon, new P2(a.x, a.y), new P2(a.x + fx * len, a.y + fy * len), 1.5 * k, 0.5 * k, C("8FA3B5", 0.75 * rush)); }
        double show = Between(Bang, Bang + 0.04) * (1 - Between(2.1, 2.4)); if (show > 0) Say("ACHOO!", new P2(nose.x + fx * (46 - back1 * 0.4) * k + Shake(66, 1.4 * k * (1 - Between(1.7, 2))), nose.y + 55 * k), 29, "BDEBFF", "2C5F8A", show, (left ? 0.12 : -0.12), Pop(Bang, 0.18));
        // The bubble breathes with it.
        if (t > Bubble && t < Burst)
        {
            double grow = Between(Bubble, 3.3), z = Math.Max(0.4, (3 + 11.5 * grow + 2.6 * Math.Sin((t - Bubble) * 5.2) * grow + 1.6 * Between(3.3, Burst))) * k; var root = new P2(nose.x, nose.y - 1.5 * k); var c = new P2(root.x + fx * z * 0.72, root.y - z * 0.78 + 0.8 * k * Math.Sin(t * 3));
            Ink(c, z + 5 * k, g =>
            {
                using (var w = Line("7FA82A", 5 * k)) g.DrawLine(w, F(root.x, root.y), F(root.x + fx * 1.5 * k, root.y - 2.5 * k)); Oval(g, c.x, c.y, z, z, "D8F0A2", 0.72, "7FA82A", 1.7 * k); using (var w = Line("D8F0A2", 2.6 * k)) g.DrawLine(w, F(root.x, root.y), F(root.x + fx * 1.5 * k, root.y - 2.5 * k));
                Oval(g, c.x - z * 0.36, c.y + z * 0.38, z * 0.26, z * 0.2, "FFFFFF", 0.95); Oval(g, c.x - z * 0.55, c.y + 0.02 * z, z * 0.09, z * 0.09, "FFFFFF", 0.9); using (var w = Line("FFFFFF", 1.2 * k, 0.6)) if (z > 3 * k) g.DrawArc(w, (float)(c.x - z * 0.7), (float)(c.y - z * 0.7), (float)(z * 1.4), (float)(z * 1.4), 285, 60);
            }); last = c;
            double doze = Between(2.6, 2.9) * (1 - Between(Burst - 0.05, Burst)); if (doze > 0) for (int i = 0; i < 2; i++) { double q = M.frac((float)(t * 0.7 + i * 0.5)); Say("z", new P2(crown.x - fx * (8 + 10 * q) * k, crown.y + (15 + 20 * q) * k), 11 + 6 * q, "FFFFFF", "5B6478", doze * Math.Min(1, 4 * q) * (1 - q), 0, 1); }
        }
        double pop = Between(Burst - 0.001, Burst + 0.03) * (1 - Between(Burst + 0.15, Burst + 0.32)); if (pop > 0) { double z = (15 + 60 * (t - Burst)) * k; Ink(last, z * 1.6 + 2 * k, g => { using (var w = Line("7FA82A", 2.2 * k, pop)) for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + 0.2; g.DrawLine(w, F(last.x + Math.Cos(a) * z, last.y + Math.Sin(a) * z), F(last.x + Math.Cos(a) * z * 1.45, last.y + Math.Sin(a) * z * 1.45)); } }); }
        double hey = Between(Burst, Burst + 0.04) * (1 - Between(4.15, 4.35)); if (hey > 0) Say("!", new P2(crown.x, crown.y + 31 * k), 26, "FFE45C", "A3541A", hey, 0, Pop(Burst, 0.15));
    }
    P2 last;
}

/// A lot of work for a small friend, which is then buried with all honours.
sealed class Poop : Silly
{
    const double Out = 1.75, Dig = 2.95, Dug = 3.95, Gone = 4.55; const float Side = -2.95f; readonly List<Bit> sand = new List<Bit>(); P2 spot; double heap;
    public override double Length => 5;
    public override float? Face => t < 0.15 ? (float?)null : t < 2.05 ? Way(Side) : t < 2.7 ? Way(-1.9f) : t < 4.7 ? Way(Side) : (float?)null;
    public override EyeMode? Eyes => t < 0.4 ? EyeMode.open : t < Out ? EyeMode.closed : t < 2.75 ? EyeMode.happy : t < Dig ? EyeMode.open : t < Gone ? EyeMode.happy : EyeMode.open;
    public override void Pose(ref Pose p)
    {
        float look = 1 - Between(0.3, 0.42); p.headYaw = 0.6f * look * M.sin((float)t * 13);
        float squat = Between(0.3, 0.55) * (1 - Between(Out, Out + 0.15)), hard = Between(0.6, Out) * squat; p.hip = V3.Mix(p.hip, new V3(-20, 0, 20), squat); p.chest = V3.Mix(p.chest, new V3(3, 0, 34), squat); p.head += new V3(-7, 0, -4) * squat; p.fl.x -= 4 * squat; p.fr.x -= 4 * squat; p.hl.x += 6 * squat; p.hr.x += 6 * squat;
        p.head.y += Shake(77, 1.3 * hard); p.head.x += Shake(61, 0.8 * hard); p.hip.y += Shake(69, 0.8 * hard); p.squash = -0.07f * hard; p.earBack = 0.9f * hard; p.tailUp += 0.75f * squat; p.tailCurl += 0.05f * squat; p.hipR += 1.5f * hard; p.headPitch += 0.16f * hard;
        double j = t - Out; if (j > 0 && j < 0.32) { p.lift = 12 * M.sin((float)(j / 0.32) * M.PI); p.squash = 0.09f; }
        float proud = Between(2.05, 2.2) * (1 - Between(2.7, 2.85)); p.head += new V3(-3, 0, 5) * proud; p.chest.z += 3 * proud; p.headPitch += 0.18f * proud; p.tailUp += 0.3f * proud; p.tailSide = Shake(12, 0.5 * proud); p.headRoll = Shake(8, 0.08 * proud);
        float dig = Between(Dig, Dig + 0.1) * (1 - Between(Dug - 0.1, Dug)); float a = (float)t * 22, on = M.sin(a); p.hl += new V3(-13 * max0(on), 0, 9 * max0(M.cos(a) * (on > 0 ? 1 : 0)) + 3 * max0(on)) * dig; p.hr += new V3(-13 * max0(-on), 0, 9 * max0(-M.cos(a) * (on < 0 ? 1 : 0)) + 3 * max0(-on)) * dig; p.hip.y += 1.6f * on * dig; p.hip.z += 2.5f * dig; p.head.z += 3 * dig; p.headPitch += 0.15f * dig; p.tailUp += 0.5f * dig;
        float trot = Between(Dug, Dug + 0.1) * (1 - Between(4.8, 5)), w = (float)t * 19; p.fl += new V3(9 * M.sin(w), 0, 7 * max0(M.cos(w))) * trot; p.hr += new V3(9 * M.sin(w), 0, 7 * max0(M.cos(w))) * trot; p.fr += new V3(-9 * M.sin(w), 0, 7 * max0(-M.cos(w))) * trot; p.hl += new V3(-9 * M.sin(w), 0, 7 * max0(-M.cos(w))) * trot; p.lift += 2.5f * M.abs(M.sin(w)) * trot;
    }
    static float max0(float x) => Math.Max(0, x);
    protected override void Play()
    {
        if (Now(0.36)) sound("strain"); if (Now(Out)) { sound("plop"); spot = new P2(rump.x - Along(Side, 7).x, feet.y + shift.y - Along(Side, 34).y); flock(Act.meow, 0.8); }
        // A few steps away from it, some more when the work is done, and home at the end.
        double way = 24 * Between(Out, Out + 0.3) + 16 * Between(Dug, Dug + 0.35) - 40 * Between(4.4, 4.95); shift = Along(Side, way); double bx = left ? 1 : -1;
        double hard = Between(0.55, 0.8) * (1 - Between(Out - 0.05, Out + 0.05)); if (hard > 0)
        {
            for (int i = 0; i < (light ? 3 : 5); i++) { double q = M.frac((float)(t * 2.4 + i * 0.37)), w = 0.25 + i * 0.66; var v = new P2(Math.Cos(w), Math.Sin(w)); Drop(new P2(crown.x + v.x * (13 + 20 * q) * k, crown.y - 3 * k + v.y * (4 + 18 * q) * k), new P2(-v.x, -v.y), 2.5 * k * (1 - 0.4 * q), "8FD6FF", "3C8FC4", hard * Math.Min(1, (1 - q) * 3)); }
            Say("NNNGH", new P2(nose.x - bx * 15 * k + Shake(63, 1.1 * k), nose.y + 27 * k + Shake(79, k)), 15 + 5 * Between(0.6, Out), "FFFFFF", "C0392B", hard, Shake(41, 0.05) + (left ? 0.08 : -0.08), Pop(0.55));
        }
        if (t < Out) return; double end = 1 - Between(Gone, 4.95);
        if (t >= Dig + 0.05 && t < Dug - 0.05) { for (int n = Some(46); n > 0; n--) { var from = new P2(rump.x, feet.y + shift.y + R(2, 8) * k - Along(Side, 20).y); double time = R(0.28, 0.42), goalX = spot.x + R(-13, 13) * k, up = 330 * time / 2; sand.Add(new Bit { p = from, v = new P2((goalX - from.x) / time, (up + R(0, 40)) * k), r = R(1.4, 3.1), life = 0.6, fall = 330, floor = spot.y + R(-3, 8) * k, turn = R(0, 6), n = (int)R(0, 3) }); } heap = Between(Dig + 0.2, Dug); }
        // The friend, sitting on the ground: three rolls and a tip, with a face
        double big = Pop(Out, 0.3), hop = 3.5 * Math.Abs(Math.Sin((t - Out) * 7)) * Math.Exp(-(t - Out) * 3), z = k * 1.12 * end, wob = 0.05 * Math.Sin(t * 9) * (1 - heap); double cx = spot.x, cy = spot.y + hop * k;
        Ink(new P2(cx, cy + 14 * z), 27 * k, g =>
        {
            if (z < 0.02) return; Oval(g, cx + 2 * z, spot.y - 1.5 * z, 17 * z, 4.6 * z, "000000", 0.16 * end); var st = g.Save(); g.TranslateTransform((float)cx, (float)cy); g.RotateTransform((float)(wob * 57.3)); g.ScaleTransform((float)(z * (big < 1 ? 0.45 + 0.55 * big : 2 - big)), (float)(z * Math.Max(0.3, big)));
            var rolls = new[] { (0.0, 5.0, 15.0, 6.2), (0.8, 13.0, 11.0, 5.6), (-0.4, 20.0, 7.0, 4.8) }; PointF[] tip = { F(-4.6, 22), F(-1, 25.5), F(3.4, 31), F(5, 24.5), F(4.8, 20) };
            foreach (var (hex, grow) in new[] { ("FFFFFF", 3.4), ("5A3719", 1.7) }) { foreach (var (x, y, rx, ry) in rolls) Oval(g, x, y, rx + grow, ry + grow, hex); using (var c = Line(hex, 2 * grow)) g.DrawClosedCurve(c, tip, 0.35f, FillMode.Winding); }
            using (var c = new SolidBrush(Style.Rgb("9A6436"))) g.FillClosedCurve(c, tip, FillMode.Winding, 0.35f); for (int i = 2; i >= 0; i--) { var (x, y, rx, ry) = rolls[i]; Oval(g, x, y, rx, ry, "9A6436"); Oval(g, x, y - ry * 0.55, rx * 0.86, ry * 0.42, "85542B"); Oval(g, x - rx * 0.35, y + ry * 0.42, rx * 0.42, ry * 0.26, "C08A55"); }
            foreach (double e in new[] { -4.6, 4.6 }) { Oval(g, e, 11.6, 3.1, 3.7, "FFFFFF"); Oval(g, e + (t < Dig ? -bx * 0.7 : 0), 11.6 + (heap > 0.2 ? 0.9 : 0), 1.75, 2.3, "24140A"); Oval(g, e - 0.5, 12.7, 0.7, 0.8, "FFFFFF"); Oval(g, e * 2.0, 7.7, 2.1, 1.2, "FF9DA8", 0.85); }
            using (var c = new SolidBrush(Style.Rgb("6B1F1F"))) g.FillPie(c, -2.8f, 4.4f, 5.6f, 6f, 180, 180); g.Restore(st);
        });
        if (heap > 0.01) Ink(spot, 32 * k, g => { double h = 11.5 * heap * z; foreach (var (hex, grow) in new[] { ("FFFFFF", 2.6), ("A9834A", 1.3), ("E8C988", 0.0) }) using (var c = new SolidBrush(Style.Rgb(hex))) using (var q = new GraphicsPath()) { double w = 20 * z * (0.6 + 0.4 * heap) + grow * k, y0 = spot.y - 4 * z - grow * k, y1 = spot.y - 4 * z + 1.3 * h + grow * k; q.AddBezier(F(cx - w, y0), F(cx - w * 0.75, y1), F(cx + w * 0.75, y1), F(cx + w, y0)); q.CloseFigure(); g.FillPath(c, q); } for (int i = 0; i < 6; i++) Oval(g, cx + (i * 37 % 23 - 11) * z, spot.y - 1.5 * z + (i * 17 % 7) * 0.75 * h / 7, 0.8 * z, 0.6 * z, "B78F52"); });
        Fly(sand, 0.2); foreach (var x in sand) Ink(x.p, x.r * 1.5 * k, g => Oval(g, x.p.x, x.p.y, x.r * k, x.r * 0.8 * k, new[] { "E8C988", "C9A25E", "F3DDAA" }[x.n], Math.Min(1, (x.life - x.age) * 5), "A9834A", 0.6 * k));
        // Two flies find it at once.
        double buzz = Between(Out + 0.2, Out + 0.5) * end; if (buzz > 0.02) for (int i = 0; i < 2; i++)
        {
            P2 On(double q) { double a = q * (i == 0 ? 5.1 : -4.3) + i * 2.4; return new P2(cx + (21 * Math.Cos(a) + 4 * Math.Sin(q * 11 + i)) * k, spot.y + (29 + 8 * Math.Sin(a * 1.7) + 2.5 * Math.Sin(q * 17)) * k); } var p = On(t); int me = i; double side = On(t + 0.02).x > p.x ? 1 : -1;
            if (!light) for (int n = 2; n < 8; n++) { var q = On(t - n * 0.045); Ink(q, k * 1.5, g => Oval(g, q.x, q.y, 0.75 * k, 0.75 * k, "7B8494", buzz * (1 - n / 8.0))); }
            Ink(p, 7 * k, g => { double f = Math.Sin(t * 90 + me); foreach (int y in new[] { -1, 1 }) Oval(g, p.x - side * k + y * 1.9 * k, p.y + (2.6 + 0.8 * f) * k, 1.8 * k, 2.6 * k, "E6F4FF", 0.85 * buzz, "8FA3B5", 0.6 * k); Oval(g, p.x, p.y, 3 * k, 2.2 * k, "2B2F3A", buzz, "FFFFFF", 0.7 * k); Oval(g, p.x + side * 2.2 * k, p.y + 0.5 * k, 1.1 * k, 1.1 * k, "D8453A", buzz); });
        }
        double glad = Between(Out, Out + 0.1) * (1 - Between(2.6, 2.85)); if (glad > 0) for (int i = 0; i < 5; i++) { double a = i * 1.2566 + t * 0.9, far = (27 + 5 * Math.Sin(t * 6 + i)) * k; Put(front, Glow.star, new P2(cx + Math.Cos(a) * far, cy + 14 * k + Math.Sin(a) * far * 0.8), (6 + 2 * Math.Sin(t * 9 + i * 2)) * k * glad, C(i % 2 == 0 ? "FFD23F" : "FFF3B0", glad), 0.3 * Math.Sin(t * 3 + i)); }
        double ta = Between(Out + 0.02, Out + 0.08) * (1 - Between(2.35, 2.6)); if (ta > 0) Say("PLOP!", new P2(cx + bx * 6 * k, cy + 54 * k), 20, "FFD9A0", "6B4220", ta, left ? -0.12 : 0.12, Pop(Out, 0.18));
    }
}
