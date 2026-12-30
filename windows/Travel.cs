using System;
using System.Collections.Generic;
using System.Linq;

/// What a ride leaves behind: ribbons of light, puffs, stars, petals. Works in points, y up, like Powers.
sealed class Travel
{
    sealed class Bit { public P2 p, v; public double age, life, r, grow, turn, spin, sway; public Glow kind; public V4 color; }
    readonly List<Bit> bits = new List<Bit>(); readonly List<(P2 p, double t, bool on)> path = new List<(P2, double, bool)>(); double clock, owed, far; Ride kind; double tail = 0.34;
    public bool Empty => bits.Count == 0 && !path.Exists(x => x.on);
    public void Clear() { bits.Clear(); path.Clear(); }
    static double R(double a, double b) => M.random(a, b);
    static V4 C(string hex, float alpha = 1) { var c = Style.Vec(hex); c.w = alpha; return c; }

    /// `speed` in rig units a second, 0 when it stands; `drift` moves everything, for the preview that runs on the spot.
    public void Step(double dt, Ride ride, Style s, P2 feet, double k, double speed, float heading, P2 drift, PowerLevel level)
    {
        clock += dt; bool light = level == PowerLevel.light; tail = light ? 0.2 : 0.42; if (ride != kind) { Clear(); kind = ride; }
        foreach (var b in bits) { b.age += dt; b.p.x += (b.v.x + drift.x + b.sway * k * Math.Sin(b.age * 5 + b.turn)) * dt; b.p.y += (b.v.y + drift.y) * dt; b.r += b.grow * k * dt; b.turn += b.spin * dt; double f = Math.Exp(-2 * dt); b.v.x *= f; b.v.y *= f; }
        bits.RemoveAll(b => b.age >= b.life || b.r <= 0); for (int i = 0; i < path.Count; i++) { var x = path[i]; x.p.x += drift.x * dt; x.p.y += drift.y * dt; path[i] = x; } path.RemoveAll(x => clock - x.t > tail);
        if (level == PowerLevel.off || ride == Ride.none) { Clear(); return; }
        bool on = speed > 110; var last = path.Count > 0 ? path[path.Count - 1].p : feet; path.Add((feet, clock, on)); if (!on) { owed = 0; return; }
        double cx = Math.Cos(heading), cy = Math.Sin(heading) * 0.42, back = ride == Ride.rocket ? 50 : 30, dx = feet.x - last.x, dy = feet.y - last.y; far += speed * dt; if (M.hypot(dx, dy) > 700) return;
        var rear = new P2(feet.x - cx * back * k, feet.y - cy * back * k); double rate = ride == Ride.rocket ? 60 : ride == Ride.petals ? 46 : ride == Ride.cloud ? 13 : ride == Ride.kart ? 16 : ride == Ride.broom ? 26 : ride == Ride.carpet ? 14 : ride == Ride.plane ? 0 : 0;
        for (owed = Math.Min(8, owed + rate * dt * (light ? 0.5 : 1)); owed >= 1; owed--)
        {
            double u = R(0, 1); var at = new P2(rear.x - dx * u, rear.y - dy * u);
            switch (ride)
            {
                case Ride.rocket: bits.Add(R(0, 1) < 0.55 ? new Bit { p = new P2(at.x + R(-5, 5) * k, at.y + R(12, 20) * k), v = new P2(-cx * 60 * k, -cy * 60 * k), life = 0.34, r = R(6, 10) * k, grow = -20, kind = Glow.flame, color = C(R(0, 1) < 0.5 ? "FF7A1F" : "FFC233") } : new Bit { p = new P2(at.x + R(-5, 5) * k, at.y + R(8, 18) * k), v = new P2(-cx * 30 * k, R(-4, 8) * k), life = 0.7, r = R(5, 8) * k, grow = 13, kind = Glow.smoke, color = C("D5DAE3", 0.6f) }); break;
                case Ride.cloud: bits.Add(new Bit { p = new P2(at.x + R(-10, 10) * k, at.y + R(4, 14) * k), life = 0.6, r = R(6, 9) * k, grow = -8, kind = Glow.smoke, color = C("FFFFFF", 0.85f) }); break;
                case Ride.kart: bits.Add(new Bit { p = new P2(at.x + R(-9, 9) * k, at.y + R(1, 9) * k), v = new P2(R(-10, 10) * k, R(4, 18) * k), life = 0.5, r = R(4, 6) * k, grow = 14, kind = Glow.smoke, color = C("BFC5D0", 0.5f) }); break;
                case Ride.broom: bits.Add(new Bit { p = new P2(at.x + R(-8, 8) * k, at.y + R(12, 30) * k), v = new P2(R(-12, 12) * k, R(-22, 4) * k), life = R(0.5, 0.9), r = R(5, 10) * k, grow = -7, turn = R(-0.4, 0.4), spin = R(-1, 1), kind = Glow.star, color = R(0, 1) < 0.5 ? Style.Vec(s.accent) : C("FFD84A") }); break;
                case Ride.carpet: bits.Add(new Bit { p = new P2(at.x + R(-14, 14) * k, at.y + R(2, 16) * k), v = new P2(0, R(-16, -4) * k), life = 0.8, r = R(4, 7) * k, grow = -5, kind = Glow.star, color = C("FFD84A") }); break;
                case Ride.petals: bits.Add(new Bit { p = new P2(at.x + cx * 20 * k + R(-16, 16) * k, at.y + cy * 20 * k + R(4, 62) * k), v = new P2(-cx * R(10, 40) * k, R(-26, -8) * k), life = R(0.8, 1.5), r = R(6, 10) * k, turn = R(0, 6), spin = R(-3, 3), sway = 26, kind = Glow.petal, color = C(R(0, 1) < 0.55 ? "FFB3CF" : R(0, 1) < 0.5 ? "FF8FB8" : "FFE3EC") }); break;
            }
        }
    }

    static readonly V4[] Bow = { C("FF5A5F"), C("FF9F43"), C("FFE14D"), C("5BD66F"), C("4FB4FF"), C("9A6BFF") };
    /// Adds its light to what the power shows.
    public void Into(List<Spark> all, double k)
    {
        void Line(P2 a, P2 b, double ra, double rb, V4 c, Glow g, double turn = 0) => all.Add(new Spark { ab = new V4((float)a.x, (float)a.y, (float)b.x, (float)b.y), color = c, shape = new V4((float)ra, (float)rb, (float)g, (float)turn) });
        if (kind == Ride.rainbow || kind == Ride.hoverboard || kind == Ride.plane)
        {
            // The way it came, in even steps. The rainbow is six bands, the board leaves two lines of light, the paper plane a dotted line.
            var pts = new List<(P2 p, double f)>(); double gap = 11 * k, carry = 0;
            for (int i = path.Count - 1; i > 0; i--) { if (!path[i].on) continue; P2 a = path[i].p, b = path[i - 1].p; double l = M.hypot(b.x - a.x, b.y - a.y); if (l < 0.01 || l > 700) continue; for (; carry <= l && pts.Count < 90; carry += gap) { double u = carry / l; pts.Add((new P2(a.x + (b.x - a.x) * u, a.y + (b.y - a.y) * u), Math.Max(0, 1 - (clock - path[i].t) / tail))); } carry -= l; }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var (p, f) = pts[i]; var (q, g) = pts[i + 1];
                if (kind == Ride.rainbow) for (int n = 0; n < 6; n++) { double wave = 2.4 * Math.Sin(clock * 9 - i * 0.55), h = (38 - n * 5.6 + wave * Math.Min(1, i / 5.0)) * k, h2 = (38 - n * 5.6 + 2.4 * Math.Sin(clock * 9 - (i + 1) * 0.55) * Math.Min(1, (i + 1) / 5.0)) * k; var c = Bow[n]; c.w = (float)Math.Min(1, f * 6); double thin = Math.Min(1, f * 2.2), thin2 = Math.Min(1, g * 2.2), mid = 24 * k; Line(new P2(p.x, p.y + mid + (h - mid) * thin), new P2(q.x, q.y + mid + (h2 - mid) * thin2), 3.1 * k * thin, 3.1 * k * thin2, c, Glow.ribbon); }
                else if (kind == Ride.hoverboard) for (int n = 0; n < 2; n++) { var c = C(n == 0 ? "22E6FF" : "FF4FA8", (float)f); double h = (n == 0 ? 5 : 11) * k; Line(new P2(p.x, p.y + h), new P2(q.x, q.y + h), 1.9 * k * f, 1.9 * k * g, c, Glow.bolt); }
                else if (((int)(far / 11) + i) % 2 == 0 && i > 2) { var c = C("FFFFFF", (float)Math.Min(0.95, f * 1.5)); Line(new P2(p.x, p.y + 14 * k), new P2(p.x + (q.x - p.x) * 0.5, p.y + (q.y - p.y) * 0.5 + 14 * k), 2 * k, 2 * k, c, Glow.ribbon); }
            }
        }
        foreach (var b in bits) { var c = b.color; c.w *= (float)Math.Min(1, (1 - b.age / b.life) * 2.2); Line(b.p, b.p, b.r, b.r, c, b.kind, b.turn); }
    }
}

/// One end of a jump: the flash of a blink, or a portal. Drawn in a small window of its own, because the two ends can be far apart.
sealed class Gate : IDisposable
{
    readonly Layer win = new Layer(false); readonly List<Spark> all = new List<Spark>(); P2 at; Ride kind; double age = 9; V4 color; int seed; bool shown;
    public bool Open => age < Life(kind); static double Life(Ride r) => r == Ride.blink ? 0.42 : 0.62;
    public void Place(Ride r, P2 p, string hex) { kind = r; at = p; age = 0; color = Style.Vec(hex); seed++; }
    public void Step(double dt, double k, double S, double alpha, IntPtr cat)
    {
        age += dt; if (!Open || alpha < 0.01) { if (shown) { shown = false; win.Show(false); } return; }
        all.Clear(); Sparks(all, kind, at, age, color, k, seed); double half = 95 * k; int n = (int)Math.Ceiling(2 * half * S), l = (int)Math.Floor((at.x - half) * S), t = (int)Math.Floor((-at.y - 38 * k - half) * S);
        var c = win.Canvas(n, n); Renderer.Shared.Draw(all, c, n, n, new V4((float)(l / S), (float)(-(t + n) / S), (float)(n / S), (float)(n / S))); win.Present(l, t, alpha); if (!shown) { shown = true; win.Show(true); } win.Below(cat);
    }
    /// The same picture every time for the same age, so it needs no memory. `p` is where the feet are.
    public static void Sparks(List<Spark> all, Ride r, P2 p, double age, V4 color, double k, int seed)
    {
        double q = age / Life(r); if (q >= 1) return; var mid = new P2(p.x, p.y + 38 * k); double Dice(int i) => M.frac((float)Math.Abs(Math.Sin(i * 12.9898 + seed * 78.233)) * 43758.547f);
        void Put(P2 a, P2 b, double ra, double rb, V4 c, Glow g, double turn = 0) => all.Add(new Spark { ab = new V4((float)a.x, (float)a.y, (float)b.x, (float)b.y), color = c, shape = new V4((float)ra, (float)rb, (float)g, (float)turn) });
        V4 Fade(V4 c, double al) { c.w = (float)Math.Max(0, Math.Min(1, al)); return c; }
        if (r == Ride.blink)
        {
            double o = 1 - (1 - q) * (1 - q); Put(p, p, (14 + 52 * o) * k, 0, Fade(color, 1.3 * (1 - q)), Glow.ring); double tall = 74 * k * (1 - q * 0.4), thin = 5.5 * k * (1 - q) * (1 - q);
            Put(new P2(mid.x, mid.y - tall * 0.5), new P2(mid.x, mid.y + tall * 0.72), thin, thin * 0.35, Fade(color, 1.6 * (1 - q)), Glow.bolt); Put(new P2(mid.x, mid.y - tall * 0.5), new P2(mid.x, mid.y + tall * 0.72), thin, thin * 0.35, Fade(color, 1.6 * (1 - q)), Glow.core);
            for (int i = 0; i < 9; i++) { double a = i * 2 * Math.PI / 9 + Dice(i), d = (12 + 42 * Dice(i + 20)) * o * k + 6 * k; var at = new P2(mid.x + Math.Cos(a) * d, mid.y + Math.Sin(a) * d * 0.9 + 6 * q * k); double rad = (5 + 7 * Dice(i + 40)) * k * (1 - q); Put(at, at, rad, rad, Fade(i % 3 == 0 ? new V4(1, 1, 1, 1) : color, 2 * (1 - q)), Glow.star, Dice(i + 60)); }
        }
        else
        {
            double open = M.smooth((float)(q / 0.22)) * (1 - M.smooth((float)((q - 0.68) / 0.32))), rad = 47 * k * open * (1 + 0.03 * Math.Sin(age * 21)); if (rad > 1) Put(mid, mid, rad, rad, Fade(color, 1), Glow.portal, age * 5.5);
            for (int i = 0; i < 8; i++) { double a = i * 2 * Math.PI / 8 + age * 4.5, far = (1.02 + 0.25 * Dice(i) + 0.3 * q) * rad; var at = new P2(mid.x + Math.Cos(a) * far * 0.68, mid.y + Math.Sin(a) * far); double z = (3 + 4 * Dice(i + 9)) * k * open; Put(at, at, z, z, Fade(i % 2 == 0 ? new V4(1, 1, 1, 1) : color, open), Glow.star, a); }
        }
    }
    public void Dispose() => win.Dispose();
}

/// Copies of the last few pictures that stay where they were and fade: the look of being too fast for the eye.
sealed class Ghosts : IDisposable
{
    sealed class One { public Layer win = new Layer(false); public int x, y; public double age = 9; public bool shown; }
    readonly One[] all = { new One(), new One(), new One(), new One(), new One() }; double since; int next; P2 left; const double Life = 0.30;
    public bool Showing => all.Any(x => x.age < Life);
    public unsafe void Step(double dt, bool on, Surface now, int x, int y, P2 pos, double k, string hex, double alpha, IntPtr cat, PowerLevel level)
    {
        since += dt; if (on && level != PowerLevel.off && since > (level == PowerLevel.light ? 0.09 : 0.05) && M.hypot(pos.x - left.x, pos.y - left.y) > 14 * k)
        {
            since = 0; left = pos; var g = all[next++ % all.Length]; g.x = x; g.y = y; g.age = 0; var to = g.win.Canvas(now.w, now.h); Native.GdiFlush(); var c = Style.Rgb(hex); uint* a = (uint*)now.bits, b = (uint*)to.bits;
            // Half its own colours, half the colour of its power. The bytes are premultiplied, so everything is scaled by how solid the pixel is.
            for (int i = now.w * now.h; i-- > 0;) { uint v = *a++, al = v >> 24; if (al == 0) { *b++ = 0; continue; } uint R = ((v >> 16 & 255) + al * c.R / 255) / 2, G = ((v >> 8 & 255) + al * c.G / 255) / 2, B = ((v & 255) + al * c.B / 255) / 2; *b++ = al << 24 | R << 16 | G << 8 | B; }
        }
        foreach (var g in all)
        {
            g.age += dt; if (g.age >= Life || alpha < 0.01) { if (g.shown) { g.shown = false; g.win.Show(false); } continue; }
            g.win.Present(g.x, g.y, alpha * 0.55 * (1 - g.age / Life)); if (!g.shown) { g.shown = true; g.win.Show(true); } g.win.Below(cat);
        }
    }
    public void Dispose() { foreach (var g in all) g.win.Dispose(); }
}
