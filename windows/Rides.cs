using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using static M;

/// How the character gets around when the mouse moves. The first ten are vehicles, the others change the running itself.
enum Ride { none, any, bicycle, vacuum, hoverboard, kart, broom, carpet, cloud, rocket, plane, cart, blink, portal, ghosts, rainbow, petals }

/// Everything besides the pose that a frame needs to know: the toy, the vehicle, and how far it is bent out of shape while it jumps through space.
struct Kit { public Plaything toy; public float toyT, toyK; public Ride ride; public float rideK, rolled, lean; public V4 warp;
    public Scene scene; public bool free; public float z, turn, flat; }     // a toy that lies on the screen by itself: how high, how it is turned, how flat it is

static class Rides
{
    public static readonly Ride[] Real = ((Ride[])Enum.GetValues(typeof(Ride))).Where(r => r > Ride.any).ToArray();
    public static bool Vehicle(this Ride r) => r >= Ride.bicycle && r <= Ride.cart;
    public static bool Jumps(this Ride r) => r == Ride.blink || r == Ride.portal;
    public static Ride Read(string s) => Enum.TryParse(s, out Ride r) && Enum.IsDefined(typeof(Ride), r) ? r : Ride.none;
    public static Ride Pick(this Ride r) => r == Ride.any ? Real[Math.Min(Real.Length - 1, (int)random(0, Real.Length))] : r;

    /// How somebody sits or stands on it. `rolled` is the way it has come, `lean` how much it leans into a turn (-1 to 1).
    public static void Pose(this Ride r, ref Pose p, float time, float rolled, float lean)
    {
        p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 1.5f * lean, 38); p.head = new V3(10, 4 * lean, 61); p.hipR = 17; p.chestR = 14; p.headRoll = -0.16f * lean; p.headPitch = 0.04f; p.earBack = 0.45f; p.lift = 10;
        p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 10, 5); p.hr = new V3(3, -10, 5); p.tailBase = new V3(-13, 0, -3); p.tailUp = 0.55f; p.tailCurl = 0.10f; p.tailSide = -0.4f * lean + 0.25f * sin(time * 5); p.tailSideCurl = 0.1f * sin(time * 5 - 1);
        switch (r)
        {
            case Ride.bicycle:
            {
                float a = rolled / 26; p.lift = 27 + 0.8f * sin(a * 2); p.hip.y = 1.6f * sin(a); p.chest.x += 2; p.head.x += 3; p.fl = new V3(20, 8, 18); p.fr = new V3(20, -8, 18);
                p.hl = new V3(-2 + 6.5f * cos(a), 7, 16 + 6.5f * sin(a) - p.lift); p.hr = new V3(-2 - 6.5f * cos(a), -7, 16 - 6.5f * sin(a) - p.lift); break;
            }
            case Ride.vacuum: p.lift = 10 + 0.3f * sin(time * 31); p.head.z -= 1; p.headPitch = 0.12f; p.eyeOpen = 0.62f; p.earBack = 0.1f; p.tailSide = 0.7f * sin(time * 2.6f); break;      // perfectly calm about it
            case Ride.hoverboard:
                p.lift = 13 + 1.5f * sin(time * 5); p.hip = new V3(-15, 2.5f * lean, 29); p.chest = new V3(9, 2.5f * lean, 29); p.head = new V3(20, 5 * lean, 52); p.hipR = 15.5f; p.chestR = 13.5f; p.fl = new V3(16, 7, 5); p.fr = new V3(16, -7, 5); p.hl = new V3(-17, 8, 5); p.hr = new V3(-17, -8, 5); p.tailBase = new V3(-11, 0, 4); break;
            case Ride.kart: p.lift = 5 + 0.5f * sin(time * 38); p.hip = new V3(-11, 0, 18); p.chest = new V3(-1, 2 * lean, 37); p.head = new V3(5, 5 * lean, 59); p.fl = new V3(12, 5, 21 - 3 * lean); p.fr = new V3(12, -5, 21 + 3 * lean); p.hl = new V3(8, 7, 8); p.hr = new V3(8, -7, 8); p.earBack = 0.8f; p.tailUp = 0.9f; break;
            case Ride.broom: p.lift = 21 + 2 * sin(time * 4); p.chest = new V3(9, 2 * lean, 34); p.head = new V3(18, 4 * lean, 55); p.fl = new V3(21, 3, 6); p.fr = new V3(24, -3, 6); p.hl = new V3(-8, 11, -3); p.hr = new V3(-8, -11, -3); p.tailUp = 0.35f; p.earBack = 0.7f; break;
            case Ride.carpet: p.lift = 15 + 1.8f * sin(time * 3.4f); p.headPitch = 0.08f; p.earBack = 0.2f; p.tailSide = 0.6f * sin(time * 2.2f); break;
            case Ride.cloud: p.lift = 14 + 2.2f * sin(time * 3); p.fl = new V3(16, 8, 8); p.fr = new V3(16, -8, 8); p.earBack = 0.3f; break;
            case Ride.rocket: p.lift = 21 + 0.7f * sin(time * 29); p.chest = new V3(10, 2 * lean, 32); p.head = new V3(19, 4 * lean, 52); p.fl = new V3(21, 8, 7); p.fr = new V3(21, -8, 7); p.hl = new V3(-5, 13, 2); p.hr = new V3(-5, -13, 2); p.earBack = 1; p.mouth = 0.45f; p.tailUp = 0.25f; break;
            case Ride.plane: p.lift = 15 + 2 * sin(time * 3.7f); p.hip = new V3(-11, 0, 17); p.chest = new V3(5, 2 * lean, 34); p.head = new V3(14, 4 * lean, 56); p.fl = new V3(20, 6, 7); p.fr = new V3(20, -6, 7); p.earBack = 0.7f; break;
            case Ride.cart: { float up = 0.5f + 0.5f * sin(time * 6); p.lift = 13 + 0.6f * sin(time * 27); p.fl = new V3(20, 9, 17 + 10 * up); p.fr = new V3(20, -9, 17 + 10 * (1 - up)); p.mouth = 0.55f; p.earBack = 0.6f; break; }      // paws in the air: wheee
        }
    }

    /// Four of them in one picture, for "surprise me".
    public static Bitmap Mix(Style s, int px)
    {
        var b = new Bitmap(px, px, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; int n = 0; foreach (var r in new[] { Ride.vacuum, Ride.portal, Ride.rocket, Ride.bicycle }) { using (var p = Picture(r, s, px)) g.DrawImage(p, n % 2 * px * 0.48f, n / 2 * px * 0.48f, px * 0.54f, px * 0.54f); n++; } }
        return b;
    }
    /// The tile in the settings: the character on its vehicle, or the trick it does.
    public static Bitmap Picture(Ride r, Style s, int px)
    {
        const float side = 172; float zoom = px / side + 0.0001f; var b = new Bitmap(px, px, PixelFormat.Format32bppPArgb); if (s.animal == Animal.picture) s = Style.Builtins[0];
        using (var g = Graphics.FromImage(b)) using (var to = new Surface(px, px))
        {
            Animator At(Ride x, float t) { var a = new Animator { heading = -2.35f, ride = x, rideShow = x.Vehicle() ? 1 : 0 }; a.play(Act.run); a.seek(t); return a; }
            void Put(Animator a, float dx, float dy, float alpha) { Still.Live(to, a, s, zoom, 34 - dx, 26 - dy); Native.GdiFlush(); using (var i = new ImageAttributes()) { i.SetColorMatrix(new ColorMatrix { Matrix33 = alpha }); g.DrawImage(to.bmp, new Rectangle(0, 0, px, px), 0, 0, px, px, GraphicsUnit.Pixel, i); } }
            void Light(List<Spark> all) { if (all.Count == 0) return; Renderer.Shared.Draw(all, to, px, px, new V4(34, 26, side, side)); Native.GdiFlush(); g.DrawImage(to.bmp, 0, 0); }
            var l = new List<Spark>(); var me = At(r, 0.16f); V4 col = Style.Vec(s.accent);
            switch (r)
            {
                case Ride.blink: Gate.Sparks(l, r, new P2(120, 58), 0.10, col, 1, 3); Light(l); me.warp = new V4(-0.62f, 0.22f, 0, 0.55f); Put(me, -26, 0, 0.75f); me.warp = default; Put(me, 22, 0, 1); break;
                case Ride.portal: Gate.Sparks(l, r, new P2(112, 58), 0.30, col, 1.12, 3); Light(l); me.warp = new V4(-0.22f, -0.22f, 0.5f, 0); Put(me, -4, 0, 1); break;
                case Ride.ghosts: Put(me, 34, 14, 0.25f); Put(At(r, 0.10f), 17, 7, 0.5f); Put(me, -4, 0, 1); break;
                case Ride.rainbow: case Ride.petals:
                    { var t = new Travel(); for (int i = 0; i < 40; i++) t.Step(1 / 60.0, r, s, new P2(120 + (r == Ride.rainbow ? 3.9 : 2.1) * (40 - i), 60 + (r == Ride.rainbow ? 1.5 : 0.9) * (40 - i)), 1, 400, me.heading, default, PowerLevel.full); t.Into(l, 1); Light(l); Put(me, 0, 0, 1); break; }
                default: Put(me, 0, 0, 1); break;
            }
        }
        return b;
    }
}

/// Blink and portal: it leaves at one place and arrives at another. This is only the clock and the shape; the follower moves.
sealed class Hop
{
    public double t = -1; public Ride ride; public bool Busy => t >= 0;
    public static double Out(Ride r) => r == Ride.blink ? 0.10 : 0.24; public static double In(Ride r) => r == Ride.blink ? 0.18 : 0.32;
    /// True for the one frame in which it is gone from here and there already.
    public bool Step(double dt) { if (t < 0) return false; double was = t; t += dt; if (t >= Out(ride) + In(ride)) t = -1; return was < Out(ride) && (t < 0 || t >= Out(ride)); }
    /// Width, height, twist and flash. All zero is the normal shape.
    public V4 Warp
    {
        get
        {
            if (t < 0) return default; float o = (float)(t / Out(ride)), i = (float)((t - Out(ride)) / In(ride)); bool leaving = o < 1; float q = leaving ? o * o : (1 - i) * (1 - i), bounce = leaving ? 0 : 0.14f * sin(clamp01(i * 1.25f - 0.25f) * PI);
            return ride == Ride.blink ? new V4(-0.95f * q + bounce, 0.42f * q - bounce * 0.5f, 0, min(1, 1.2f * q)) : new V4(-0.97f * q + bounce, -0.97f * q + bounce, (leaving ? 2.6f : -2.2f) * q, 0.35f * q);
        }
    }
}

sealed partial class Rig
{
    Ride ride; float rideK, rolled, lean;

    /// A wheel that stands on the ground, seen from the side that faces you: tyre, rim, and spokes that turn.
    void Wheel(Func<float, float, float, V3> G, float x, float y, float r, float half, float rim, int spokes)
    {
        float near = ch > 0 ? -1 : 1; Plate(G(x, y - half, r), r, G(x, y + half, r), r, Part.paint, Ink("2A2D38"), 0.9f); Plate(G(x, y - half - 0.5f, r), r * 0.66f, G(x, y + half + 0.5f, r), r * 0.66f, Part.paint, rim, 0.4f); float o = y + near * (half + 1.1f);
        for (int i = 0; i < spokes; i++) { float a = -rolled / r + i * PI / spokes; Thing(G(x + r * 0.58f * cos(a), o, r + r * 0.58f * sin(a)), 0.75f, G(x - r * 0.58f * cos(a), o, r - r * 0.58f * sin(a)), 0.75f, Part.paint, Ink("8E97A8")); }
        Dot(G(x, o, r), r * 0.17f + 0.6f, Part.paint, Ink("5B6478"));
    }

    void Vehicle()
    {
        if (rideK < 0.03f || !ride.Vehicle()) return; float k = toyK = rideK, t = time, up = pose.lift, tilt = 0.20f * lean; V3 X = Stand(new V3(1, 0, 0)), Y = Stand(new V3(0, 1, 0)), Z = new V3(0, 0, 1);
        V3 y0 = (Y * cos(tilt) + Z * sin(tilt)).Unit, z0 = (Z * cos(tilt) - Y * sin(tilt)).Unit; V3 G(float a, float b, float d) => (X * a + y0 * b + z0 * d) * k; float col = Ink(owner.accent); float P(string c) => Ink(c);
        void Pipe(float ax, float ay, float az, float bx, float by, float bz, float r, float ink, Part part = Part.paint, float melt = 0) => Thing(G(ax, ay, az), r, G(bx, by, bz), r, part, ink, melt);
        switch (ride)
        {
            case Ride.bicycle:
            {
                float red = P("E8483F"), dark = P("2A2D38"), a = rolled / 26; Wheel(G, -25, 0, 12, 1.5f, P("F4F6FA"), 3); Wheel(G, 27, 0, 12, 1.5f, P("F4F6FA"), 3);
                Pipe(-25, 0, 12, -3, 0, 13, 1.5f, red); Pipe(-3, 0, 13, -10, 0, 30, 1.7f, red); Pipe(-9, 0, 28, 18, 0, 31, 1.7f, red); Pipe(-3, 0, 13, 18, 0, 29, 1.7f, red); Pipe(27, 0, 12, 17, 0, 38, 1.6f, red); Pipe(17, 0, 38, 17, 0, 43, 1.4f, P("C9D2DE"), Part.shine);
                Pipe(17, -10, 44, 17, 10, 44, 1.3f, P("C9D2DE"), Part.shine); foreach (float b in Sides) { Pipe(16, b * 8, 44, 15, b * 11.5f, 44, 2, dark); Pipe(-3 + b * 6.5f * cos(a), b * 5, 13 + b * 6.5f * sin(a), -3 + b * 6.5f * cos(a), b * 9, 13 + b * 6.5f * sin(a), 1.7f, dark); Pipe(-3, b * 4, 13, -3 + b * 6.5f * cos(a), b * 4.5f, 13 + b * 6.5f * sin(a), 1, P("8E97A8")); }
                Pipe(-15, 0, 31, -6, 0, 31, 2.8f, dark); Plate(G(29, 0, 30), 6, G(29, 0, 39), 8.5f, Part.paint, P("C98F55"), 0.6f); foreach (var (b, c) in new[] { (-3.5f, "FF7AA8"), (3.5f, "FFD23F"), (0f, "FFFFFF") }) Dot(G(29 + (b == 0 ? 3 : -1), b, 41.5f), 3, Part.paint, P(c)); break;
            }
            case Ride.vacuum:
            {
                float hum = 0.3f * sin(t * 31); Plate(G(0, 0, 1.4f), 22, G(0, 0, 7.6f + hum), 21.5f, Part.paint, P("30364A"), 1.2f); Plate(G(0, 0, 7.6f + hum), 19, G(0, 0, 8.8f + hum), 18, Part.paint, P("F1F4F9"), 0.6f);
                for (int i = 0; i < 5; i++) { float a = -0.8f + i * 0.4f, b = a + 0.4f; Pipe(22.6f * cos(a), 22.6f * sin(a), 4.8f, 22.6f * cos(b), 22.6f * sin(b), 4.8f, 1.5f, P("22E6FF"), Part.neon); }
                Dot(G(17, 0, 9.4f), 1.6f, Part.neon, P(frac(t * 1.2f) < 0.6f ? "5BE37D" : "22E6FF")); foreach (float b in Sides) for (int i = 0; i < 2; i++) { float a = b * t * 9 + i * PI / 2; Pipe(17 + 5.5f * cos(a), b * 17 + 5.5f * sin(a), 1.2f, 17 - 5.5f * cos(a), b * 17 - 5.5f * sin(a), 1.2f, 0.8f, P("FFD23F")); }
                // Crumbs that disappear underneath.
                for (int i = 0; i < 3; i++) { float q = frac(rolled / 110 + i / 3f); Dot(G(52 - 30 * q, (i - 1) * 11 * (1 - q * 0.6f), 1.6f), 2.3f * smooth(q * 4) * (1 - smooth((q - 0.75f) * 4)), Part.paint, P(new[] { "D8A25C", "9AA3AF", "C58BD8" }[i])); }
                break;
            }
            case Ride.hoverboard: Board(Stand(new V3(1, 0, max(4.5f, up - 6.5f))) * 1, 0.25f * lean, 32); break;
            case Ride.kart:
            {
                float red = P("E8483F"), white = P("F6F7FA"); foreach (float b in new[] { -7f, 0, 7 }) Pipe(-22, b, 9, 24, b, 8, 5, red, melt: 4); Thing(G(22, 0, 9), 8, G(39, 0, 6.5f), 4, Part.paint, red, 4); foreach (float b in Sides) { Pipe(-20, b * 13, 11, 10, b * 13, 10, 4.4f, red, melt: 3); Pipe(-27, b * 9, 12, -31, b * 10, 25, 1.3f, P("2A2D38")); }
                Pipe(-31, -15, 27, -31, 15, 27, 2.6f, white); Wheel(G, -21, -19, 8.5f, 3, P("FFD23F"), 2); Wheel(G, -21, 19, 8.5f, 3, P("FFD23F"), 2); Wheel(G, 23, -17, 7, 2.6f, P("FFD23F"), 2); Wheel(G, 23, 17, 7, 2.6f, P("FFD23F"), 2);
                Plate(G(14, 0, 23), 5.5f, G(12.6f, 0, 24.4f), 5.5f, Part.paint, P("2A2D38"), 0.5f); Plate(G(27, 0, 14.4f), 4.4f, G(28, 0, 15.2f), 4.2f, Part.paint, white, 0.3f); foreach (float b in Sides) Thing(G(-28, b * 5, 10), 2.2f, G(-32 - 6 * (0.6f + 0.4f * sin(t * 40 + b)), b * 5, 10), 0.8f, Part.neon, P("FF9A2F")); break;
            }
            case Ride.broom:
            {
                float z = up + 5; Pipe(38, 0, z + 3, -18, 0, z - 1, 1.9f, P("8A5A34")); foreach (var (b, d) in new[] { (0f, 0f), (4.5f, 1f), (-4.5f, 1f), (2.5f, -3.5f), (-2.5f, -3.5f) }) Thing(G(-19, b * 0.4f, z - 1 + d * 0.3f), 3, G(-42 - 1.5f * sin(t * 9 + b), b * 1.7f, z - 1 + d * 1.5f + 0.8f * sin(t * 7 + b)), 4.2f, Part.paint, P(b == 0 ? "F5C44E" : "E3A934"), 1.5f);
                Plate(G(-20, 0, z - 1), 4.6f, G(-23, 0, z - 1), 5.2f, Part.paint, P("C8324A"), 0.6f); Dot(G(39, 0, z + 3), 2.6f, Part.neon, col); break;
            }
            case Ride.carpet:
            {
                float z = up - 3; float W(float x) => z + 2.6f * sin(x * 0.11f - t * 7) * (0.35f + abs(x) / 50); for (int i = 0; i < 11; i++) { float x = -35 + i * 7; bool edge = i == 0 || i == 10, band = i == 2 || i == 8; Pipe(x, -17, W(x), x, 17, W(x), 3.3f, P(edge || band ? "F6C443" : "7A2F8F"), melt: 2.5f); }
                foreach (float a in Sides) foreach (float b in Sides) { float x = a * 35; Thing(G(x + a * 2, b * 17, W(x)), 2.2f, G(x + a * 8, b * 19, W(x) - 2 + 1.5f * sin(t * 8 + a + b)), 1.2f, Part.paint, P("F6C443")); }
                foreach (float b in Sides) Dot(G(26, b * 8, W(26) + 2), 2.2f, Part.paint, P("22C3C9")); break;
            }
            case Ride.cloud:
            {
                float z = up - 5; float puff = P("FFFFFF"), blue = P("E3EEFF"); void Puff(float a, float b, float d, float r, float ink) => Dot(G(a, b, z + d + 0.8f * sin(t * 3 + a)), r, Part.paint, ink, 5);
                Puff(0, 0, -2, 13, blue); foreach (float b in Sides) { Puff(-14, b * 9, 0, 10, puff); Puff(4, b * 12, 0, 10.5f, puff); Puff(19, b * 7, 0, 9, puff); } Puff(28, 0, -1, 8, puff); Puff(-27, 0, 0, 8, puff); Puff(-38, 2 * sin(t * 4), 1.5f, 5.5f, puff); Puff(-46, 4 * sin(t * 4 - 0.8f), 3.5f, 3.2f, blue); break;
            }
            case Ride.rocket:
            {
                float z = max(12, up - 5); float red = P("E8483F"), white = P("F3F6FB"); Pipe(-20, 0, z, 19, 0, z, 10.5f, white, Part.shine); Thing(G(20, 0, z), 9.6f, G(40, 0, z), 2, Part.shine, red); Plate(G(12, 0, z), 11, G(15.5f, 0, z), 11, Part.paint, red, 0.6f);
                foreach (float b in Sides) Thing(G(-16, b * 9, z - 1), 4, G(-32, b * 20, z - 6), 2.2f, Part.paint, red); Thing(G(-18, 0, z + 8), 3.6f, G(-32, 0, z + 18), 2, Part.paint, red); Plate(G(-28, 0, z), 7, G(-33, 0, z), 8.4f, Part.paint, P("4A5268"), 0.7f);
                float f = 1 + 0.16f * sin(t * 41) + 0.10f * sin(t * 67); Thing(G(-35, 0, z), 6.4f, G(-35 - 19 * f, 0, z), 1.2f, Part.neon, P("FF7A1F")); Thing(G(-35, 0, z), 4, G(-35 - 11 * f, 0, z), 0.8f, Part.neon, P("FFD23F")); float near = ch > 0 ? -1 : 1; Plate(G(3, near * 9.6f, z + 1), 5, G(3, near * 11, z + 1), 4.6f, Part.paint, P("59C2FF"), 0.5f); break;
            }
            case Ride.plane:
            {
                // A folded sheet of paper: two wings, and the keel you would hold.
                float z = up - 3, white = P("FFFFFF"), shade = P("DCE6F2"); for (int i = 0; i < 5; i++) foreach (float b in Sides) { float w = 3 + i * 6; Thing(G(42, b * 1, z - 1), 1, G(-29 - i * 1.5f, b * w, z + 1.6f + 0.4f * i), 3.6f, Part.paint, i == 0 || i == 3 ? shade : white, 1.2f); }
                Thing(G(42, 0, z - 1), 1, G(-26, 0, z - 9), 2.4f, Part.paint, shade, 1); Thing(G(42, 0, z - 1), 1, G(-28, 0, z - 4), 2.4f, Part.paint, white, 1); break;
            }
            case Ride.cart:
            {
                float steel = P("C9D2DE"), red = P("E8483F"); Plate(G(0, 0, 11), 17, G(0, 0, 13), 18, Part.paint, P("8E97A8"), 0.8f);
                foreach (float d in new[] { 15f, 22, 29 }) { float w = 14 + (d - 15) * 0.18f, f = 22 + (d - 15) * 0.25f, r = d == 29 ? 1.9f : 1.2f, ink = d == 29 ? red : steel; Part part = d == 29 ? Part.paint : Part.shine; foreach (float b in Sides) Pipe(-20, b * w, d, f, b * w, d, r, ink, part); Pipe(f, -w, d, f, w, d, r, ink, part); Pipe(-20, -w, d, -20, w, d, r, ink, part); }
                foreach (float b in Sides) { Pipe(22, b * 14, 13, 25.5f, b * 16.4f, 29, 1.3f, steel, Part.shine); Pipe(-20, b * 14, 13, -20, b * 16.4f, 29, 1.3f, steel, Part.shine); Pipe(-20, b * 14, 29, -30, b * 13, 38, 1.4f, steel, Part.shine); Pipe(18, b * 12, 11, 19, b * 13, 5, 1.2f, steel, Part.shine); Pipe(-16, b * 12, 11, -17, b * 13, 5, 1.2f, steel, Part.shine); Plate(G(19, b * 13 - 1.3f, 3.6f), 3.6f, G(19, b * 13 + 1.3f, 3.6f), 3.6f, Part.paint, P("2A2D38"), 0.6f); Plate(G(-17, b * 13 - 1.3f, 3.6f), 3.6f, G(-17, b * 13 + 1.3f, 3.6f), 3.6f, Part.paint, P("2A2D38"), 0.6f); }
                Pipe(-30, -14, 38, -30, 14, 38, 2.2f, red); break;
            }
        }
    }
    /// The hoverboard, as a toy and as a vehicle: a dark deck with light along both edges.
    void Board(V3 c, float turn, float nose)
    {
        float k = toyK; V3 X = Stand(new V3(1, 0, 0)), Y = Stand(new V3(0, 1, 0)), Z = new V3(0, 0, 1), y = Y * cos(turn) + Z * sin(turn), up = Z * cos(turn) - Y * sin(turn); V3 G(float a, float b, float d) => c + (X * a + y * b + up * d) * k;
        foreach (float b in new[] { -6.5f, 0, 6.5f }) Thing(G(-24, b, 0), 3, G(25, b, 0), 3, Part.paint, Ink("2B2F48"), 4);
        foreach (float b in Sides) { foreach (float a in Sides) Thing(G(a * 24.5f, b * 3.5f, 0), 3, G(a * nose, b * 2.4f, 3.4f), 2.5f, Part.paint, Ink("2B2F48"), 4); Thing(G(-23, b * 10, 0.4f), 1.2f, G(24, b * 10, 0.4f), 1.2f, Part.neon, Ink(b > 0 ? "22E6FF" : "FF4FA8")); Plate(G(b * 16, 0, -2.6f), 4.6f, G(b * 16, 0, -4), 3.6f, Part.neon, Ink("9A7BFF"), 0.4f); }
    }
}
