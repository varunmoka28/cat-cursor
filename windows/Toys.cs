using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using static M;

/// What the character plays with when it is left alone. The first four are the same as in Toys.swift on the Mac.
enum Plaything { none, any, yarn, mouse, feather, fish, ball, laser, butterfly, bubbles, bone, drone, slime, gamepad, hoverboard, ufo, star, sword,
    box, balloon, trampoline, boombox, stealth }       // these only come out onto the screen, see Playground.cs. Stealth is the box turned over

struct Spot { public V3 p; public float turn; public bool back; }

static class Toys
{
    public static readonly Plaything[] Real = { Plaything.yarn, Plaything.mouse, Plaything.feather, Plaything.fish, Plaything.ball, Plaything.laser, Plaything.butterfly, Plaything.bubbles, Plaything.bone, Plaything.drone, Plaything.slime, Plaything.gamepad, Plaything.hoverboard, Plaything.ufo, Plaything.star, Plaything.sword };
    /// What can be thrown onto the screen.
    public static readonly Plaything[] Thrown = Real.Concat(new[] { Plaything.box, Plaything.balloon, Plaything.trampoline, Plaything.boombox }).ToArray();
    /// These are built from bones: see Gear.cs.
    public static bool Solid(this Plaything p) => p >= Plaything.drone;
    public static Plaything Read(string s) => Enum.TryParse(s, out Plaything p) && (p == Plaything.none || p == Plaything.any || Array.IndexOf(Real, p) >= 0) ? p : Plaything.yarn;
    public static Plaything Pick(this Plaything p) => p == Plaything.any ? Real[Math.Min(Real.Length - 1, (int)random(0, Real.Length))] : p == Plaything.none ? Plaything.yarn : p;

    /// One tap of the ball: from which side, how far along, and whether it flies up this time.
    static void Bat(float t, out float side, out float q, out bool high) { float c = t / 0.75f; int n = (int)c; side = n % 2 == 0 ? 1 : -1; q = frac(c); high = n % 5 == 4; }

    const float Heading = 0.9f, Kick = 6 * Heading, BallLap = Kick + 1.8f;     // six headers, then the ball drops and gets kicked up again
    const float Dart = 1.3f;                                                   // how long the laser dot stays in one place
    static float Dice(int n, float salt) => frac(abs(sin(n * 12.9898f + salt * 78.233f)) * 43758.547f);
    static V3 Dot(int n) => new V3(37 + 13 * Dice(n, 1), (n % 2 == 0 ? 1 : -1) * (5 + 16 * Dice(n, 2)), 1);
    const float Fly = 5.4f, Sit = 2.6f;                                        // the butterfly flies around, then sits on a nose
    static float Landed(float t) { float u = t % (Fly + Sit); return smooth((u - Fly + 0.5f) / 0.5f) * (1 - smooth((u - Fly - Sit + 0.4f) / 0.4f)); }
    const float Every = 1.25f, Rise = 1.7f;                                    // a new bubble, and how long it lives until a paw gets it
    /// Bubble number `n`: where it is, how big, and how far it has burst (0 to 1). Every third one is left alone and floats away.
    static bool Bubble(int n, float t, out V3 p, out float r, out float burst)
    {
        float age = t - n * Every; bool free = n % 3 == 2; float life = free ? 3.4f : Rise; burst = clamp01((age - life) / 0.22f); float h = min(age, life);
        float side = n % 2 == 0 ? 1 : -1; r = (free ? 5 : 7.5f) * smooth(h / 0.4f); p = new V3(39 - (free ? 6 : 0), side * (free ? 24 : 11) + 3 * sin(h * 2.6f + n), 6 + (free ? 27 : 24) * h);
        return n >= 0 && age >= 0 && age < life + 0.22f;
    }
    const float Chew = 3.8f, BoneLap = 5.2f;                                   // gnawing, then a throw into the air

    /// 1 between a and b seconds of every lap, with soft ends of `soft` seconds.
    static float Span(float t, float lap, float a, float b, float soft) { float u = t - (float)Math.Floor(t / lap) * lap; return smooth((u - a) / soft) * (1 - smooth((u - b + soft) / soft)); }
    const float DroneLap = 6.6f; public static float Held(float t) => Span(t, DroneLap, 4.1f, 6.1f, 0.28f);      // the drone is caught, and gets away
    const float SlimeLap = 7.4f, Skip = 1.15f;                                 // three hops on the ground, then one onto the head
    /// Where the slime is while it is on the ground, how flat it is (below 0 it is long), and how much of it is on the head.
    public static void Hop(float t, out V3 p, out float flat, out float on)
    {
        float u = t - (float)Math.Floor(t / SlimeLap) * SlimeLap; p = new V3(40, 0, 1); on = Span(t, SlimeLap, 3.6f, 7.0f, 0.55f);
        float Air(float from, float take) { float q = clamp01((u - from) / take); return 4 * q * (1 - q); }
        float Land(float at) => u > at ? (float)Math.Exp(-(u - at) * 5) * cos((u - at) * 17) : 0;
        if (u < 3 * Skip) { int n = (int)(u / Skip); float[] y = { 0, 13, -13, 0 }; float q = clamp01((u - n * Skip) / 0.5f); p.y = y[n] + (y[n + 1] - y[n]) * smooth(q); p.z += 17 * 4 * q * (1 - q); flat = q < 1 ? -0.55f * 4 * q * (1 - q) + (n > 0 ? 0 : 0) : Land(n * Skip + 0.5f) + 0.9f * Span(t, SlimeLap, n * Skip + 0.72f, n * Skip + 1.02f, 0.1f); }
        else { p.z += 22 * Air(3.6f, 0.55f) + 22 * Air(6.45f, 0.55f); flat = -0.5f * (Air(3.6f, 0.55f) + Air(6.45f, 0.55f)) + 0.8f * Land(4.15f) * (u < 6.45f ? 1 : 0) + 0.7f * Land(7) + 0.16f * sin(t * 9) * on; }
    }
    const float PadLap = 6.2f; public static float Won(float t) => Span(t, PadLap, 4.6f, 6, 0.25f);
    const float BoardLap = 4.4f; public static float Flip(float t) { float u = t - (float)Math.Floor(t / BoardLap) * BoardLap; return clamp01((u - 3.1f) / 0.62f); }     // how far it has turned in the air
    static float Ollie(float t) { float q = Flip(t); return 4 * q * (1 - q); }
    const float UfoLap = 8; public static float Beam(float t) => Span(t, UfoLap, 2.6f, 6.4f, 0.5f); static float Taken(float t) => Span(t, UfoLap, 3, 6.6f, 0.9f);
    const float StarLap = 6.5f; public static float Burst(float t) { float u = t - (float)Math.Floor(t / StarLap) * StarLap; return clamp01((u - 5.6f) / 0.9f) % 1; }
    const float SwordLap = 4;
    /// Which way the blade points: 0 is up, more is to the animal's left. One lap ends a full turn further, which looks the same.
    public static float Swing(float t)
    {
        float lap = (float)Math.Floor(t / SwordLap), u = t - lap * SwordLap, a = -0.25f;
        a += -0.75f * smooth(u / 0.25f) + 2.9f * smooth((u - 0.25f) / 0.22f) - 3.8f * smooth((u - 0.95f) / 0.24f) + (1.65f + 2 * PI) * smooth((u - 1.65f) / 0.85f); return a + (lap % 1000) * 2 * PI;
    }

    const float BoxLap = 4; public static float Ducked(float t) => Span(t, BoxLap, 2.1f, 3.1f, 0.22f);      // it hides in the box, and looks out again
    /// Jumping on the trampoline: how high (0 to 1), how far the cloth is pushed down, and which jump it is.
    public static float Jump(float t, out float dip, out int n) { float c = t / 1.05f, q = frac(c); n = (int)Math.Floor(c); dip = 1 - smooth(min(q, 1 - q) / 0.13f); return 4 * q * (1 - q); }
    public static float Beat(float t) => t * 2.1f;

    /// Where the toy is after `t` seconds of play, in cat space. The cat's pose follows the same clock.
    public static Spot At(this Plaything toy, float t)
    {
        var s = new Spot();
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f, g = 2 * PI * smooth(u / 2.8f);
                s.p = new V3(48 + 7 * sin(2 * g), 22 * sin(g), 5); s.back = u < 2.8f && cos(g) < 0;
                if (u > 3.1f && u < 4.6f) { s.p.y = sin(t * 42) * 0.7f; s.turn = sin(t * 31) * 0.05f; }
                break;
            }
            case Plaything.feather:
                s.p = new V3(37 + 3 * sin(t * 2.3f), 15 * sin(t * 1.9f), 47 + 9 * sin(t * 3.1f)); s.turn = 0.45f * sin(t * 1.9f + 1.2f) + 0.12f * sin(t * 9); break;
            case Plaything.fish:
            {
                float u = t % 6.4f; V3 floor = new V3(42, 0, 6), held = new V3(-1, 0, 53);
                if (u < 2.1f) { float q = frac(u / 0.7f), hop = 4 * q * (1 - q); s.p = floor + new V3(0, 0, 13 * hop); s.turn = sin(q * 2 * PI) * 0.5f; }
                else if (u < 5.4f) { float k = smooth((u - 2.1f) / 0.4f); s.p = V3.Mix(floor, held, k) + new V3(0, sin(t * 15) * 0.8f * k, sin(t * 15) * 1.2f * k + 10 * sin(k * PI)); s.turn = k * (0.25f + sin(t * 15) * 0.09f); }
                else { float k = smooth((u - 5.4f) / 0.5f); s.p = V3.Mix(held, floor, k) + new V3(0, 0, 10 * sin(k * PI)); s.turn = (1 - k) * 0.25f; }
                break;
            }
            case Plaything.ball:
            {
                float u = t % BallLap, top = 95, x = 10; s.turn = t * 2 * PI / 1.2f;
                if (u < Kick) { float q = frac(u / Heading); s.p = new V3(x, 0, top + 30 * 4 * q * (1 - q)); }
                else if (u < Kick + 0.8f) { float q = (u - Kick) / 0.8f; s.p = V3.Mix(new V3(x, 0, top), new V3(37, 0, 8.5f), q); s.p.z = 8.5f + (top - 8.5f) * (1 - q * q) + 10 * q * (1 - q); }
                else if (u < Kick + 1.1f) s.p = new V3(37, 0, 8.5f);
                else { float q = (u - Kick - 1.1f) / 0.7f; s.p = V3.Mix(new V3(37, 0, 8.5f), new V3(x, 0, top), q); s.p.z += 34 * 4 * q * (1 - q) * 0.6f; }
                break;
            }
            case Plaything.laser:
            {
                int n = (int)(t / Dart); float q = t / Dart - n; s.p = V3.Mix(Dot(n), Dot(n + 1), smooth((q - 0.8f) / 0.2f)) + new V3(sin(t * 23) * 0.6f, cos(t * 19) * 0.6f, 0); break;
            }
            case Plaything.butterfly:
            {
                float k = Landed(t); V3 air = new V3(38 + 9 * sin(t * 1.7f + 1), 21 * sin(t * 1.3f), 57 + 13 * sin(t * 2.6f) + 3 * sin(t * 9));
                s.p = V3.Mix(air, new V3(33, 0, 65), k); s.turn = (0.35f * sin(t * 1.9f) + 0.1f * sin(t * 7)) * (1 - k); s.back = cos(t * 1.3f) < 0 && k < 0.5f; break;
            }
            case Plaything.bubbles: s.p = new V3(39, 11 * cos(t * PI / Every) , 28 + 8 * sin(t * 1.7f)); break;       // only what the head follows: the bubbles have places of their own
            case Plaything.bone:
            {
                float u = t % BoneLap, gnaw = sin(t * 13); s.p = new V3(40, gnaw * 0.6f, 14 + gnaw * 0.8f); s.turn = 0.10f + 0.10f * sin(t * 6.5f);
                if (u > Chew) { float q = (u - Chew) / (BoneLap - Chew); s.p.z += 46 * 4 * q * (1 - q); s.p.x -= 6 * sin(q * PI); s.turn += 2 * PI * smooth(q); }
                break;
            }
            case Plaything.drone:
            {
                float k = Held(t); V3 air = new V3(43 + 5 * sin(t * 1.9f), 23 * sin(t * 1.4f), 62 + 11 * sin(t * 2.3f)); s.p = V3.Mix(air, new V3(33 + sin(t * 31) * 0.8f, sin(t * 27) * 1.2f, 22 + sin(t * 37) * 0.9f), k); break;
            }
            case Plaything.slime: Hop(t, out s.p, out _, out _); break;
            case Plaything.gamepad: s.p = V3.Mix(new V3(36, 0, 8), new V3(31, 0, 46), Won(t)) + new V3(0, sin(t * 10.4f) * 0.5f, sin(t * 13) * 0.4f); break;
            case Plaything.hoverboard: s.p = new V3(1, 0, 8); break;      // the board follows the paws, not the other way round
            case Plaything.ufo:
            {
                float k = Beam(t); V3 air = new V3(26 * cos(t * 1.5f), 20 * sin(t * 1.5f), 112 + 5 * sin(t * 2.7f)); s.p = V3.Mix(air, new V3(2, 0, 131 + 1.5f * sin(t * 3)), k); break;
            }
            case Plaything.star: s.p = new V3(35 * cos(t * 2.4f), 35 * sin(t * 2.4f), 44 + 17 * sin(t * 1.7f)); break;
            case Plaything.box: case Plaything.stealth: case Plaything.trampoline: break;
            case Plaything.balloon: s.p = new V3(9 + 2 * sin(t * 1.1f), 6 * sin(t * 1.5f), 139 + 2.5f * sin(t * 2.2f)); break;
            case Plaything.boombox: s.p = new V3(0, -53, 0); break;
            case Plaything.sword: { float a = Swing(t); s.p = new V3(30, 7 * sin(a) - 3, 34 + 5 * cos(a)); break; }
            default:
            {
                Bat(t, out float a, out float q, out bool high); float e = 1 - (1 - q) * (1 - q);
                s.p = new V3(42, a * 12 * (1 - 2 * e), 8.5f + (high ? 34 : 4) * 4 * q * (1 - q)); s.turn = -s.p.y / 8.5f; break;
            }
        }
        return s;
    }

    /// The pose that goes with the toy.
    public static void Pose(this Plaything toy, ref Pose p, float t)
    {
        float y = toy.At(t).p.y, z = toy.At(t).p.z;
        p.tailBase = new V3(-13, 0, -4); p.tailUp = 0.35f; p.tailCurl = 0.1f; p.tailSide = sin(t * 5) * 0.6f; p.tailSideCurl = sin(t * 5 - 0.9f) * 0.12f;
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f; p.tailBase = new V3(-11, 0, 5); p.tailUp = 1;
                if (u < 2.8f)           // low in front, back end wiggling
                {
                    float w = u > 1.7f ? 1 : 0.3f;
                    p.hip = new V3(-15, sin(t * 17) * 2.6f * w, 33); p.chest = new V3(9, 0, 20); p.head = new V3(20, y * 0.22f, 35); p.headPitch = -0.12f; p.headYaw = y * 0.034f;
                    p.fl = new V3(25, 6, 5); p.fr = new V3(25, -6, 5); p.tailSide = sin(t * 9) * 0.5f;
                }
                else if (u < 3.1f)      // jump
                {
                    p.lift = 15 * sin((u - 2.8f) / 0.3f * PI); p.squash = 0.07f;
                    p.hip = new V3(-10, 0, 35); p.chest = new V3(15, 0, 33); p.head = new V3(28, 0, 49); p.headPitch = -0.25f; p.fl = new V3(36, 6, 20); p.fr = new V3(36, -6, 20);
                }
                else if (u < 4.6f)      // got it
                {
                    float b = sin(t * 12) * 1.3f;
                    p.hip = new V3(-13, 0, 36); p.chest = new V3(15, 0, 21); p.head = new V3(25, 0, 38 + b); p.headPitch = -0.3f + b * 0.04f; p.headRoll = sin(t * 6) * 0.12f;
                    p.fl = new V3(42, 6, 7); p.fr = new V3(42, -6, 7); p.squash = u < 3.25f ? -0.1f : 0; p.tailSide = sin(t * 11) * 0.5f;
                }
                else { p.hip = new V3(-14, 0, 28); p.chest = new V3(6, 0, 29); p.head = new V3(17, 0, 51); p.headRoll = 0.2f; p.headPitch = -0.1f; p.fl = new V3(24, 7, 5); p.fr = new V3(20, -7, 5); }
                break;
            }
            case Plaything.feather:
            {
                float c = t / 0.7f, q = frac(c); bool jump = (int)c % 4 == 3, left = y > 0;
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, y * 0.18f, 63); p.hipR = 18; p.chestR = 14;
                p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5); p.headYaw = y * 0.03f; p.headPitch = 0.1f + (z - 47) * 0.02f; p.headRoll = y * 0.01f;
                if (jump && q < 0.6f) { float k = sin(q / 0.6f * PI); p.lift = 9 * k; p.hip.z += 8 * k; p.squash = 0.06f * k; p.fl = new V3(31, y + 5, z - 8); p.fr = new V3(31, y - 5, z - 8); }
                else { var to = q < 0.45f ? new V3(30, y, z - 6 + 6 * cos(q / 0.45f * PI)) : new V3(23, left ? 8 : -8, 27); if (left) p.fl = to; else p.fr = to; }
                break;
            }
            case Plaything.fish:
            {
                float u = t % 6.4f;
                if (u < 2.1f)
                {
                    float q = frac(u / 0.7f); bool left = (int)(u / 0.7f) % 2 == 0;
                    Crouch(ref p); p.head.z += (z - 6) * 0.35f; p.headPitch = -0.3f + (z - 6) * 0.025f;
                    var paw = q < 0.25f ? new V3(38, left ? 3 : -3, 9) : new V3(28, left ? 7 : -7, 5 + 14 * smooth((q - 0.6f) / 0.3f)); if (left) p.fl = paw; else p.fr = paw;
                }
                else if (u < 5.4f)      // on its back, hugging and kicking
                {
                    float k = sin(t * 15) * 6;
                    p.rollX = PI * 0.92f; p.lift = 2; p.hip = new V3(-16, 0, 33); p.chest = new V3(12, 0, 34); p.head = new V3(31, 0, 33); p.headPitch = -0.6f; p.headYaw = 0.3f;
                    p.fl = new V3(13, 9, -4); p.fr = new V3(13, -9, -4); p.hl = new V3(-15 + k, 7, -2); p.hr = new V3(-15 - k, -7, -2); p.tailUp = 0; p.tailCurl = 0.03f; p.tailBase = new V3(-13, 0, 0);
                }
                else Crouch(ref p);
                break;
            }
            case Plaything.ball:
            {
                float u = t % BallLap, q = frac(u / Heading), hit = u < Kick ? 1 - smooth(min(q, 1 - q) / 0.16f) : 0;
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38 + 2 * hit); p.head = new V3(9, 0, 61 + 6 * hit); p.hipR = 18; p.chestR = 14; p.squash = 0.04f * hit - (u < Kick ? 0.03f : 0);
                p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5); p.headPitch = u < Kick ? 0.42f : 0.35f - 0.75f * smooth((95 - z) / 60);
                if (u > Kick + 0.75f && u < Kick + 1.15f) p.fl = new V3(27, 5, 6); else if (u >= Kick + 1.15f && u < Kick + 1.45f) p.fl = new V3(33, 2, 24);
                break;
            }
            case Plaything.laser:
            {
                float q = frac(t / Dart); Crouch(ref p); p.hip = new V3(-13, sin(t * 19) * 1.8f * (q < 0.45f ? 1 : 0.2f), 27); p.chest = new V3(7, 0, 23); p.head = new V3(18, y * 0.25f, 39); p.hipR = 15.5f; p.chestR = 13.5f; p.headYaw = y * 0.036f; p.headPitch = -0.2f;
                p.tailBase = new V3(-11, 0, 4); p.tailUp = 0.9f; p.tailSide = sin(t * 8) * 0.5f;
                if (q > 0.45f && q < 0.86f) { bool left = y > 0; var paw = new V3(min(toy.At(t).p.x - 3, 44), y, 6); if (q < 0.52f) paw.z = 22; if (left) p.fl = paw; else p.fr = paw; p.chest.x += 4; p.head.x += 4; p.head.z -= 2; }
                break;
            }
            case Plaything.butterfly:
            {
                float k = Landed(t), c = t / 0.8f, q = frac(c); bool left = y > 0;
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, y * 0.14f * (1 - k), 62 + k); p.hipR = 18; p.chestR = 14; p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5);
                p.headYaw = y * 0.028f * (1 - k); p.headPitch = V3.Mix(new V3(0.12f + (z - 57) * 0.02f, 0, 0), new V3(0.16f, 0, 0), k).x; p.headRoll = y * 0.008f * (1 - k) + 0.05f * sin(t * 2) * k; p.tailSide = sin(t * (5 - 0 * k)) * 0.6f * (1 - 0.7f * k);
                if (k < 0.05f && (int)c % 3 != 0 && q < 0.5f) { var to = new V3(29, y * 0.8f, z - 9 + 7 * cos(q * 2 * PI)); if (left) p.fl = to; else p.fr = to; }       // reaches for it, always a little late
                break;
            }
            case Plaything.bubbles:
            {
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, 0, 62); p.hipR = 18; p.chestR = 14; p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5);
                // Follows the oldest bubble that is still there, and taps it at the end of its life.
                for (int n = Math.Max(0, (int)((t - 3.7f) / Every)); n <= (int)(t / Every); n++)
                {
                    if (n % 3 == 2 || !Bubble(n, t, out var b, out _, out _)) continue; float left = n * Every + Rise - t;
                    p.head.y = b.y * 0.2f; p.headYaw = b.y * 0.03f; p.headPitch = -0.25f + (b.z - 10) * 0.013f; if (left < 0.22f) { var paw = new V3(b.x - 5, b.y, b.z - 3 - 14 * max(0, left - 0.08f) / 0.14f); if (b.y > 0) p.fl = paw; else p.fr = paw; }
                    break;
                }
                break;
            }
            case Plaything.bone:
            {
                float u = t % BoneLap; bool up = u > Chew + 0.05f && u < BoneLap - 0.15f;       // lies down with the bone between its paws
                p.hip = new V3(-14, 0, 17); p.chest = new V3(7, 0, 19); p.head = new V3(18, 0, up ? 41 : 35 + sin(t * 13) * 1.1f); p.hipR = 17; p.chestR = 14; p.headPitch = up ? 0.1f + (z - 30) * 0.012f : -0.28f; p.headRoll = up ? 0 : 0.16f * sin(t * 2.2f); p.mouth = up ? 0.7f : 0.28f + 0.28f * sin(t * 13);
                p.fl = new V3(32, 8, 5); p.fr = new V3(32, -8, 5); p.hl = new V3(-4, 12, 5); p.hr = new V3(-4, -12, 5); p.tailBase = new V3(-13, 0, 0); p.tailUp = 0.7f; p.tailSide = sin(t * 11) * 0.55f; p.earBack = up ? -0.1f : 0.15f;
                break;
            }
            case Plaything.drone:
            {
                float k = Held(t), c = t / 0.9f, q = frac(c), u = t % DroneLap; bool left = y > 0; V3 d = toy.At(t).p;
                Upright(ref p); p.head.y = y * 0.16f; p.headYaw = y * 0.028f; p.headPitch = 0.08f + (z - 60) * 0.02f; p.headRoll = y * 0.008f;
                if (k < 0.05f && (int)c % 2 == 1 && q < 0.5f && u < 3.9f) { var to = new V3(29, y * 0.8f, z - 12 + 6 * cos(q * 2 * PI)); if (left) p.fl = to; else p.fr = to; }
                if (u > 3.85f && u < 4.4f) { p.lift = 12 * sin(clamp01((u - 3.85f) / 0.5f) * PI); p.squash = 0.06f; p.fl = new V3(d.x - 4, d.y + 6, d.z); p.fr = new V3(d.x - 4, d.y - 6, d.z); }        // got it
                else if (k > 0.05f) { float w = 1 - k; p.hip = V3.Mix(new V3(-13, 0, 30), p.hip, w); p.chest = V3.Mix(new V3(9, 0, 27), p.chest, w); p.head = V3.Mix(new V3(18, 0, 49 + sin(t * 25) * 0.8f), p.head, w); p.headPitch = -0.45f * k + p.headPitch * w; p.hipR = 15.5f; p.fl = new V3(d.x - 3, d.y + 8, d.z - 1); p.fr = new V3(d.x - 3, d.y - 8, d.z - 1); p.tailSide = sin(t * 12) * 0.6f; }
                break;
            }
            case Plaything.slime:
            {
                Hop(t, out _, out _, out float on); float u = t % SlimeLap, q = frac(u / Skip); int n = (int)(u / Skip);
                Upright(ref p); p.head.y = y * 0.22f * (1 - on); p.headYaw = y * 0.034f * (1 - on); p.headPitch = (-0.32f + (z - 1) * 0.02f) * (1 - on) + 0.12f * on + 0.10f * sin(t * 4.5f) * on; p.headRoll = 0.07f * sin(t * 2.2f) * on; p.earBack = 0.55f * on; p.squash = -0.05f * Span(t, SlimeLap, 4.1f, 4.4f, 0.1f);
                if (u < 3 * Skip && q > 0.56f && q < 0.9f) { var paw = new V3(38, y, 17 - 5 * sin((q - 0.56f) / 0.34f * PI)); if (n % 2 == 0) p.fl = paw; else p.fr = paw; }     // pokes it
                break;
            }
            case Plaything.gamepad:
            {
                float w = Won(t), b = t * 5.2f; Crouch(ref p); p.head.x -= 2; p.head.z += 1.4f * sin(t * 10.4f) * (1 - w); p.headPitch = -0.30f * (1 - w) + 0.18f * w; p.headRoll = 0.10f * sin(t * 2.6f) * (1 - w); p.headYaw = 0.12f * sin(t * 1.7f); p.tailSide = sin(t * 7) * 0.6f;
                p.hip = V3.Mix(p.hip, new V3(-9, 0, 18), w); p.chest = V3.Mix(p.chest, new V3(3, 0, 38), w); p.head = V3.Mix(p.head, new V3(9, 0, 63 + 2 * sin(t * 12)), w); p.mouth = 0.75f * w;
                V3 l = new V3(33, 11, 13 + 1.6f * sin(b * PI)), r = new V3(33, -11, 13 - 1.6f * sin(b * PI)); p.fl = V3.Mix(l, new V3(28, 11, 45), w); p.fr = V3.Mix(r, new V3(28, -11, 45), w); break;      // holds it up when it wins
            }
            case Plaything.hoverboard:
            {
                float air = Ollie(t), lean = sin(t * 2.1f); p.lift = 12 + 1.6f * sin(t * 3.4f) + 19 * air; p.squash = 0.05f * air - 0.10f * Span(t, BoardLap, 2.75f, 3.12f, 0.14f) - 0.08f * Span(t, BoardLap, 3.72f, 4.0f, 0.1f);
                p.hip = new V3(-15, 2.5f * lean, 29 + 3 * air); p.chest = new V3(9, 2.5f * lean, 30 + 3 * air); p.head = new V3(20, 4 * lean, 53 + 2 * air); p.headRoll = -0.14f * lean; p.headPitch = 0.05f; p.fl = new V3(16, 7, 5 + 7 * air); p.fr = new V3(16, -7, 5 + 7 * air); p.hl = new V3(-17, 8, 5 + 6 * air); p.hr = new V3(-17, -8, 5 + 6 * air);
                p.tailBase = new V3(-11, 0, 4); p.tailUp = 0.45f + 0.2f * air; p.tailSide = -0.5f * lean; p.earBack = 0.35f; p.mouth = 0.6f * air; break;
            }
            case Plaything.ufo:
            {
                float k = Taken(t), look = 1 - Span(t, UfoLap, 2.9f, 6.9f, 0.6f); V3 d = toy.At(t).p; Upright(ref p); Pose fly = p;
                p.head.y = d.y * 0.12f * look; p.headYaw = 0.9f * look * d.y / 26; p.headPitch = 0.42f * look; if (look > 0.6f && frac(t / 1.1f) < 0.4f) { var paw = new V3(22, d.y > 0 ? 9 : -9, 52); if (d.y > 0) p.fl = paw; else p.fr = paw; }
                float a = t * 7; fly.hip = new V3(-15, 0, 31); fly.chest = new V3(9, 0, 33); fly.head = new V3(20, 0, 55); fly.fl = new V3(17 + 4 * sin(a), 8, 6); fly.fr = new V3(17 - 4 * sin(a), -8, 6); fly.hl = new V3(-17 - 4 * sin(a), 8, 6); fly.hr = new V3(-17 + 4 * sin(a), -8, 6); fly.headPitch = -0.12f; fly.headRoll = 0.16f * sin(t * 2.4f); fly.tailUp = 0.5f; fly.tailSide = 0.7f * sin(t * 3); fly.mouth = 0.55f;
                p.hip = V3.Mix(p.hip, fly.hip, k); p.chest = V3.Mix(p.chest, fly.chest, k); p.head = V3.Mix(p.head, fly.head, k); p.fl = V3.Mix(p.fl, fly.fl, k); p.fr = V3.Mix(p.fr, fly.fr, k); p.hl = V3.Mix(p.hl, fly.hl, k); p.hr = V3.Mix(p.hr, fly.hr, k);
                p.headPitch = p.headPitch * (1 - k) + fly.headPitch * k; p.headRoll = fly.headRoll * k; p.tailUp = p.tailUp * (1 - k) + fly.tailUp * k; p.tailSide = fly.tailSide; p.mouth = fly.mouth * k; p.hipR = 18 - 3 * k; p.lift = (24 + 2.5f * sin(t * 2.6f)) * k; p.earBack = 0.4f * k; break;
            }
            case Plaything.star:
            {
                float a = wrapAngle(t * 2.4f), seen = smooth((1.9f - abs(a)) / 0.7f), b = Burst(t); Upright(ref p); p.headYaw = clamp(a, -1.1f, 1.1f) * 0.75f * seen; p.head.y = 3 * sin(a) * seen; p.headPitch = 0.06f + (z - 44) * 0.012f; p.headRoll = 0.08f * sin(t * 2.4f);
                p.fl = new V3(21, 4, 29 + 1.5f * sin(t * 5)); p.fr = new V3(21, -4, 29 + 1.5f * sin(t * 5)); p.tailUp = 0.6f; p.tailCurl = 0.25f; p.tailSide = 0.8f * sin(t * 2.4f); if (b > 0) { p.fl = new V3(17, 15, 47); p.fr = new V3(17, -15, 47); p.mouth = 0.7f; p.headPitch = 0.25f; } break;       // claps, and throws up its paws at the end
            }
            case Plaything.sword:
            {
                float a = Swing(t), u = t % SwordLap, hold = Span(t, SwordLap, 2.55f, 3.95f, 0.3f); Upright(ref p); p.fr = V3.Mix(toy.At(t).p, new V3(18, -20, 50), hold); p.fl = V3.Mix(new V3(20, 9, 27), new V3(15, 10, 22), hold); p.chest.y = 2 * sin(a) * (1 - hold); p.head.y = 3 * sin(a) * (1 - hold); p.headYaw = 0.16f * sin(a) * (1 - hold); p.headPitch = 0.04f + 0.14f * hold; p.headRoll = -0.08f * sin(a) * (1 - hold);
                p.squash = 0.04f * hold; p.mouth = 0.6f * (Span(t, SwordLap, 0.25f, 0.65f, 0.1f) + Span(t, SwordLap, 0.95f, 1.35f, 0.1f)); p.tailUp = 0.5f; p.tailSide = sin(t * 4) * 0.5f; break;
            }
            case Plaything.box:
            {
                float d = Ducked(t), look = sin(t * 1.7f) * (1 - d); Upright(ref p); p.lift = 3; p.chest = new V3(1, 0, 38 - 13 * d); p.head = new V3(5, 3 * look, 63 - 25 * d); p.headYaw = 0.55f * look; p.headRoll = 0.1f * look; p.headPitch = 0.08f - 0.2f * d; p.earBack = 0.5f * d;
                p.fl = V3.Mix(new V3(25, 9, 31), new V3(13, 7, 10), d); p.fr = V3.Mix(new V3(25, -9, 31), new V3(13, -7, 10), d); p.tailBase = new V3(-10, 0, 12); p.tailUp = 1.45f; p.tailCurl = 0.05f; p.tailSide = 0.35f * sin(t * 4); break;
            }
            case Plaything.stealth:
            {
                float a = t * 9; p.hip = new V3(-11, 0, 24); p.chest = new V3(6, 0, 25); p.head = new V3(12, 0, 30); p.hipR = 14; p.chestR = 13; p.lift = 1.2f * abs(sin(a)); p.earBack = -0.1f;
                p.fl = new V3(13 + 7 * sin(a), 6, 5 + 4 * max(0, cos(a))); p.hr = new V3(-14 + 7 * sin(a), -6, 5 + 4 * max(0, cos(a))); p.fr = new V3(13 - 7 * sin(a), -6, 5 + 4 * max(0, -cos(a))); p.hl = new V3(-14 - 7 * sin(a), 6, 5 + 4 * max(0, -cos(a))); p.tailBase = new V3(-12, 0, -4); p.tailUp = 0.1f; p.tailCurl = 0.12f; p.tailSide = 0.4f * sin(t * 5); break;
            }
            case Plaything.trampoline:
            {
                float h = Jump(t, out float dip, out int n), q = frac(t / 1.05f); p.lift = 14 - 6 * dip + 36 * h; p.squash = 0.05f * h - 0.13f * dip; p.mouth = 0.6f * h; p.earBack = 0.35f * (q < 0.5f ? 1 : -0.3f); p.tailUp = q < 0.5f ? 0.1f : 1.3f; p.headPitch = 0.12f;
                if (n % 3 == 2) { p.rollY = wrapAngle(2 * PI * smooth((q - 0.14f) / 0.72f)); p.fl = new V3(13, 6, 13); p.fr = new V3(13, -6, 13); p.hl = new V3(-9, 7, 13); p.hr = new V3(-9, -7, 13); p.hip.z -= 4; p.head = new V3(18, 0, 51); }      // a somersault
                else if (n % 3 == 1) { p.fl = new V3(17, 7 + 13 * h, 5 + 24 * h); p.fr = new V3(17, -7 - 13 * h, 5 + 24 * h); p.hl = new V3(-22, 7.5f + 11 * h, 5 + 6 * h); p.hr = new V3(-22, -7.5f - 11 * h, 5 + 6 * h); }      // a star
                else { p.hip = V3.Mix(new V3(-17, 0, 33), new V3(-9, 0, 24), h); p.chest = V3.Mix(new V3(11, 0, 34), new V3(3, 0, 44), h); p.head = V3.Mix(new V3(23, 0, 58), new V3(9, 0, 67), h); p.fl = new V3(13 + 5 * h, 7 + 5 * h, 5 + 47 * h); p.fr = new V3(13 + 5 * h, -7 - 5 * h, 5 + 47 * h); p.hl.x = -20 + 14 * h; p.hr.x = -20 + 14 * h; }
                break;
            }
            case Plaything.balloon:
            {
                float a = sin(t * 1.5f); V3 hand = new V3(10, 4 * a, 86); p.lift = 15 + 3 * sin(t * 2.2f); p.hip = new V3(-5, -4 * a, 25); p.chest = new V3(1, 0, 46); p.head = new V3(5, 1.5f * a, 68); p.hipR = 15.5f; p.chestR = 13; p.headPitch = 0.3f; p.headRoll = -0.1f * a; p.mouth = 0.35f;
                p.fl = hand + new V3(0, 3.5f, 0); p.fr = hand + new V3(0, -3.5f, -5); p.hl = new V3(-3 + 5 * sin(t * 5), 8 - 5 * a, 3); p.hr = new V3(-3 - 5 * sin(t * 5), -8 - 5 * a, 3); p.tailBase = new V3(-11, 0, -8); p.tailUp = -0.25f; p.tailCurl = 0.16f; p.tailSide = 0.5f * sin(t * 2.4f); break;
            }
            case Plaything.boombox:
            {
                float b = Beat(t) * PI, a = sin(b), up = abs(cos(b)); bool wave = (int)(Beat(t) / 8) % 2 == 1;      // eight beats of one step, eight of another
                p.hip = new V3(-6, 5 * a, 23 + 2 * up); p.chest = new V3(0, -1.5f * a, 45 + 2 * up); p.head = new V3(4, 4 * a, 67 + 3 * up); p.hipR = 16.5f; p.chestR = 13.5f; p.headRoll = 0.2f * a; p.headPitch = 0.05f + 0.12f * up; p.mouth = 0.45f * (1 - up);
                p.hl = new V3(0, 10, 5 + 7 * max(0, a)); p.hr = new V3(0, -10, 5 + 7 * max(0, -a)); p.tailBase = new V3(-12, 0, -8); p.tailUp = 0.5f; p.tailSide = -0.9f * a;
                if (wave) { p.fl = new V3(10, 15, 66 + 7 * sin(b * 2)); p.fr = new V3(10, -15, 66 - 7 * sin(b * 2)); } else { p.fl = new V3(17, 9, 34 + 26 * max(0, a)); p.fr = new V3(17, -9, 34 + 26 * max(0, -a)); }
                break;
            }
            default:
            {
                Bat(t, out float a, out float q, out bool high);
                Crouch(ref p); p.head.y = y * 0.3f; p.headYaw = y * 0.035f; p.headRoll = -y * 0.008f;
                if (high) { p.head.z += (z - 8) * 0.3f; p.headPitch += (z - 8) * 0.022f; }
                V3 hit = new V3(36, a * (12 - 10 * min(1, q / 0.25f)), 11), wait = new V3(30, -a * 13, 7 + 11 * smooth((q - 0.45f) / 0.3f));
                if (q < 0.35f) { if (a > 0) p.fl = hit; else p.fr = hit; }
                if (q > 0.45f) { if (a > 0) p.fr = wait; else p.fl = wait; }
                break;
            }
        }
    }
    static void Crouch(ref Pose p)
    {
        p.hip = new V3(-11, 0, 18); p.chest = new V3(6, 0, 30); p.head = new V3(17, 0, 50); p.hipR = 18; p.chestR = 14; p.headPitch = -0.22f;
        p.fl = new V3(19, 7, 5); p.fr = new V3(19, -7, 5); p.hl = new V3(-1, 11, 5); p.hr = new V3(-1, -11, 5);
    }
    static void Upright(ref Pose p)
    {
        p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, 0, 62); p.hipR = 18; p.chestR = 14; p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5);
    }
    public static bool Happy(this Plaything toy, float t) => toy == Plaything.boombox ? (int)(Beat(t) / 4) % 2 == 1 : toy == Plaything.trampoline ? Jump(t, out _, out _) > 0.55f : toy == Plaything.balloon ? frac(t / 4) > 0.55f : toy == Plaything.drone ? Held(t) > 0.8f : toy == Plaything.slime ? Span(t, SlimeLap, 4.3f, 6.3f, 0.1f) > 0.5f : toy == Plaything.gamepad ? Won(t) > 0.5f : toy == Plaything.hoverboard ? Ollie(t) > 0.3f : toy == Plaything.star ? Burst(t) > 0 : toy == Plaything.sword ? Span(t, SwordLap, 2.7f, 3.9f, 0.1f) > 0.5f : toy == Plaything.mouse ? t % 5.6f > 3.2f && t % 5.6f < 4.6f : toy == Plaything.fish ? t % 6.4f > 2.6f && t % 6.4f < 5.3f : toy == Plaything.butterfly ? Landed(t) > 0.95f : toy == Plaything.bone ? t % BoneLap > 1.2f && t % BoneLap < Chew : toy == Plaything.bubbles && t > 4 && frac((t - Rise) / Every) < 0.18f;

    /// A bird stands upright, so its head is further back than the cat's. What lands on the head goes there too.
    static V3 Perch(Plaything toy, float t, bool penguin) => toy == Plaything.ball ? new V3(penguin ? -12 : -6, 0, -4.5f) * smooth((toy.At(t).p.z - 40) / 50) : toy == Plaything.butterfly ? new V3(penguin ? -9 : -4, 0, -4) * Landed(t) : new V3();

    // ---- drawings. Canvas units, y up.
    public static void Draw(Graphics g, Animator a, Animal who, RigFrame f)
    {
        if (a.toy.Solid()) return; var look = a.stage?.skin ?? a.toy; if (a.stage != null && a.stage.trick == null) { Carried(g, a, f, who == Animal.picture); return; }
        var s = a.toy.At(a.toyTime); if (Style.Bird(who) || who == Animal.food) s.p += Perch(a.toy, a.toyTime, who != Animal.phoenix); float h = a.heading, k = a.toyShow * (a.stage != null && a.toy != Plaything.bubbles ? look.Grip() : 1);
        PointF On(V3 v) => new PointF(120 + v.x * cos(h) - v.y * sin(h), 58 + (v.x * sin(h) + v.y * cos(h)) * 0.42f + v.z * 0.9075f);
        if (a.toy == Plaything.bubbles && look == a.toy)
        {
            for (int n = Math.Max(0, (int)((a.toyTime - 3.7f) / Every)); n <= (int)(a.toyTime / Every); n++) if (Bubble(n, a.toyTime, out var b, out float r, out float burst)) { var c = On(b); var was = g.Save(); g.TranslateTransform(c.X, c.Y); Film(g, r * k, burst, k); g.Restore(was); }
            return;
        }
        PointF p = On(s.p), low = On(new V3(s.p.x, s.p.y, 0)); float far = max(0.4f, 1 - s.p.z / 90), w = look == Plaything.fish || look == Plaything.bone ? 26 : 19;
        if (look != Plaything.laser) using (var b = new SolidBrush(Color.FromArgb((int)(clamp01(0.15f * a.toyShow * far) * 255), 0, 0, 0))) g.FillEllipse(b, low.X - w / 2 * far + 2, low.Y - 4, w * far, 6.5f * far);
        if (a.toy == Plaything.feather && look == a.toy)     // the string goes up and fades
        {
            var top = new PointF(120 + (p.X - 120) * 0.45f, Rig.CanvasH - 4); PointF Q(float q) => new PointF(p.X + (top.X - p.X) * q * q, p.Y + (top.Y - p.Y) * q);
            for (int i = 0; i < 14; i++) using (var n = Round(Color.FromArgb((int)(clamp01((1 - i / 14f) * 0.9f * a.toyShow) * 255), Style.Rgb("8A6A5A")), 1.3f)) g.DrawLine(n, Q(i / 14f), Q((i + 1) / 14f));
        }
        if (k < 0.02f) return;
        var st = g.Save(); g.TranslateTransform(p.X, p.Y); g.ScaleTransform(k * (s.back ? -1 : 1), k); g.RotateTransform(s.turn * (cos(h) <= 0 ? -1 : 1) * 57.29578f); look.Paint(g, a.toyTime); g.Restore(st);
    }
    /// In the mouth, or on the head, while it runs. From behind, the head hides what is in the mouth.
    static void Carried(Graphics g, Animator a, RigFrame f, bool flat)
    {
        var st = a.stage; bool mouth = st.carry == Carry.mouth, left = cos(a.heading) < 0; if (mouth && sin(a.heading) > 0.5f) return; var c = flat ? new V2(120 + (mouth ? left ? -25 : 25 : 0), mouth ? 82 : 126) : mouth ? f.mouth : f.crown;       // pictures have no bones to hold on to
        float rest = st.skin == Plaything.butterfly ? 3 : st.skin.Rest();
        var was = g.Save(); g.TranslateTransform(c.x, c.y + (mouth ? 0 : rest * st.skin.Grip() * 0.8f + st.bounce)); g.ScaleTransform(left ? -st.skin.Grip() : st.skin.Grip(), st.skin.Grip()); g.RotateTransform((mouth ? 0.12f * sin(a.time * 14) : st.skin.Rolls() ? -a.time * 4 : 0) * 57.29578f); st.skin.Paint(g, a.time); g.Restore(was);
    }

    // ---- lying on the screen
    /// Yarn and footballs roll, everything else slides.
    public static bool Rolls(this Plaything p) => p == Plaything.yarn || p == Plaything.ball;
    /// How high its middle is when it lies on the ground.
    public static float Rest(this Plaything p)
    {
        switch (p)
        {
            case Plaything.yarn: return 8.5f; case Plaything.ball: return 9; case Plaything.laser: case Plaything.slime: return 1; case Plaything.star: return 12; case Plaything.balloon: return 30; case Plaything.bubbles: return 10;
            case Plaything.box: case Plaything.stealth: case Plaything.trampoline: case Plaything.boombox: return 0; case Plaything.sword: case Plaything.gamepad: case Plaything.hoverboard: return 4.5f; default: return 6;
        }
    }
    /// How big it is in the paws while somebody plays on the screen, and how big when it lies there.
    public static float Grip(this Plaything p) => p.Solid() ? 1 : p == Plaything.yarn ? 1.35f : 1.2f;
    /// So much bigger than in quiet moments, so it can be seen and clicked.
    public static float Loose(this Plaything p) => p == Plaything.yarn ? 1.7f : !p.Solid() ? 1.55f : p == Plaything.slime || p == Plaything.star || p == Plaything.gamepad ? 1.15f : 1;
    /// Half the side of its picture, and how far its middle is above the point it stands on.
    public static float Half(this Plaything p) => p.Solid() ? 48 : 27;
    static float Middle(Plaything p) => p == Plaything.slime ? 11 : p == Plaything.box || p == Plaything.boombox ? 17 : p == Plaything.trampoline ? 9 : p == Plaything.balloon ? -4 : p == Plaything.stealth ? 26 : 0;
    /// How far above the ground the middle of its picture is, in units on the screen.
    public static float Above(this Plaything p, float z) => (z + Middle(p)) * 0.9075f;
    /// One toy without anybody, in the middle of a square picture. `z` is how high it is, `scale` pixels per unit.
    public static void Alone(Surface to, Plaything toy, float t, float heading, float z, float turn, float flat, bool back, float scale, Style s)
    {
        float half = to.w / 2f / scale, mid = toy.Above(z);
        if (toy.Solid()) { Renderer.Shared.Draw(Rig.Alone(new Kit { toy = toy, toyT = t, toyK = 1, free = true, z = z, turn = turn, flat = flat }, t, heading, s, global::Pose.Rest), to, scale, Rig.OriginX - half, Rig.OriginY + mid - half); return; }
        to.Clear(); using (var g = Graphics.FromImage(to.bmp))
        {
            Effects.Setup(g, to.h, scale, -half, mid - half); float far = max(0, 1 - z / 60), w = toy == Plaything.fish || toy == Plaything.bone ? 26 : 19;
            if (toy != Plaything.laser && far > 0) using (var b = new SolidBrush(Color.FromArgb((int)(0.17f * far * 255), 0, 0, 0))) g.FillEllipse(b, -w / 2 * far + 2, -4, w * far, 6.5f * far);
            g.TranslateTransform(0, z * 0.9075f + (toy == Plaything.feather ? 6 : 0)); if (back) g.ScaleTransform(-1, 1); g.RotateTransform(turn * 57.29578f); g.ScaleTransform(1 + 0.3f * flat, 1 - 0.3f * flat); toy.Paint(g, t);
        }
    }
    static Pen Round(Color c, float w) => new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    static PointF P(float x, float y) => new PointF(x, y);
    static GraphicsPath Oval(float x, float y, float rx, float ry) { var p = new GraphicsPath(); p.AddEllipse(x - rx, y - ry, 2 * rx, 2 * ry); return p; }
    static void Bow(GraphicsPath p, PointF a, PointF b, PointF c) => p.AddBezier(a, P(a.X + (b.X - a.X) * 2 / 3, a.Y + (b.Y - a.Y) * 2 / 3), P(c.X + (b.X - c.X) * 2 / 3, c.Y + (b.Y - c.Y) * 2 / 3), c);
    static GraphicsPath Arc(PointF a, PointF b, PointF c) { var p = new GraphicsPath(); Bow(p, a, b, c); return p; }
    static GraphicsPath Curve(PointF a, PointF b, PointF c, PointF d) { var p = new GraphicsPath(); p.AddBezier(a, b, c, d); return p; }

    /// A soap bubble of radius r, or the drops that are left of it.
    static void Film(Graphics g, float r, float burst, float show)
    {
        if (r < 0.5f) return; Color C(string k, float al) => Color.FromArgb((int)(clamp01(al * show) * 255), Style.Rgb(k));
        if (burst > 0) { using (var b = new SolidBrush(C("8FD3F5", 1 - burst))) for (int i = 0; i < 8; i++) { float q = i * PI / 4 + 0.3f, d = r * (0.9f + 0.7f * burst), e = 1.5f * (1 - 0.5f * burst); g.FillEllipse(b, cos(q) * d - e, sin(q) * d - e, 2 * e, 2 * e); } return; }
        using (var b = new SolidBrush(C("BFE6FB", 0.30f))) g.FillEllipse(b, -r, -r, 2 * r, 2 * r); using (var n = Round(C("FAFAF7", 0.75f), 2.4f)) g.DrawEllipse(n, -r, -r, 2 * r, 2 * r);
        using (var n = Round(C("5FB4E6", 0.95f), 1.1f)) g.DrawEllipse(n, -r, -r, 2 * r, 2 * r); using (var n = Round(C("F29BC9", 0.8f), 1)) g.DrawArc(n, -r * 0.78f, -r * 0.78f, r * 1.56f, r * 1.56f, 200, 75); using (var n = Round(C("F7D774", 0.8f), 1)) g.DrawArc(n, -r * 0.78f, -r * 0.78f, r * 1.56f, r * 1.56f, 290, 40);
        using (var b = new SolidBrush(C("FFFFFF", 0.95f))) g.FillEllipse(b, -r * 0.52f, r * 0.22f, r * 0.42f, r * 0.34f);
    }

    /// One toy around (0, 0), about 26 units wide.
    public static void Paint(this Plaything toy, Graphics g, float t)
    {
        var all = new List<GraphicsPath>(); GraphicsPath Keep(GraphicsPath p) { all.Add(p); return p; }
        void Edge(params GraphicsPath[] l) { using (var n = Round(Style.Rgb("FAFAF7"), 3.6f)) foreach (var p in l) g.DrawPath(n, p); }
        void Fill(GraphicsPath p, string k) { using (var b = new SolidBrush(Style.Rgb(k))) g.FillPath(b, p); using (var n = Round(Color.FromArgb(56, 0, 0, 0), 0.7f)) g.DrawPath(n, p); }
        void Line(GraphicsPath p, string k, float w, float al = 1) { using (var n = Round(Color.FromArgb((int)(al * 255), Style.Rgb(k)), w)) g.DrawPath(n, p); }
        switch (toy)
        {
            case Plaything.mouse:
            {
                float wag = sin(t * 14) * 3, w = 1.2f + abs(cos(t * 9)) * 3.4f;
                var tail = Keep(Curve(P(-10, -2), P(-15, -5), P(-18, 5 - wag), P(-23, 1 + wag))); var body = Keep(new GraphicsPath()); body.AddBezier(P(13, -2), P(8, 11), P(-11, 12), P(-11, -4)); body.AddBezier(P(-11, -4), P(-9, -6), P(10, -6), P(13, -2)); body.CloseFigure();
                var key = Keep(new GraphicsPath()); key.AddLine(-3, 6, -3, 10); key.StartFigure(); key.AddEllipse(-3 - w, 10, w, 4.4f); key.StartFigure(); key.AddEllipse(-3, 10, w, 4.4f); var ear = Keep(Oval(3.5f, 6, 3.6f, 3.8f));
                Edge(tail, body, ear, key); Line(tail, "E58B98", 1.8f); Line(key, "D9A02B", 1.7f); Fill(body, "9AA6B5"); Fill(ear, "B9C3CF"); Fill(Keep(Oval(3.7f, 5.8f, 2, 2.2f)), "F0A9B4"); Fill(Keep(Oval(8, 1.6f, 1.2f, 1.4f)), "1D1D1F"); Fill(Keep(Oval(13, -1.6f, 1.4f, 1.3f)), "E58B98"); break;
            }
            case Plaything.feather:
            {
                float f = sin(t * 11) * 0.06f; var l = new List<GraphicsPath>(); var turns = new[] { -0.62f - f, 0.62f + f, 0 };
                for (int i = 0; i < 3; i++) { float n = i == 2 ? 19 : 15; var p = Keep(new GraphicsPath()); p.AddBezier(P(0, 0), P(-6.5f, -n * 0.35f), P(-4, -n * 0.9f), P(0, -n)); p.AddBezier(P(0, -n), P(4, -n * 0.9f), P(6.5f, -n * 0.35f), P(0, 0)); p.CloseFigure(); using (var m = new Matrix()) { m.Rotate(turns[i] * 57.29578f); p.Transform(m); } l.Add(p); }
                var bead = Keep(Oval(0, 0, 2.8f, 2.8f)); Edge(l.Concat(new[] { bead }).ToArray()); var cols = new[] { "37A6A0", "F0A33A", "E0567A" }; for (int i = 0; i < 3; i++) Fill(l[i], cols[i]);
                foreach (float q in turns) { var p = Keep(new GraphicsPath()); p.AddLine(0, 0, sin(q) * 11, -cos(q) * 11); Line(p, "FFFFFF", 0.9f, 0.7f); } Fill(bead, "7A4B2E"); break;
            }
            case Plaything.fish:
            {
                float w = sin(t * 13) * 2; var fin = Keep(new GraphicsPath()); fin.AddLine(-8, 0, -16.5f, 6.5f + w); Bow(fin, P(-16.5f, 6.5f + w), P(-12.5f, w), P(-16.5f, -6.5f + w)); fin.CloseFigure();
                var body = Keep(new GraphicsPath()); body.AddBezier(P(14, 0), P(8, 10.5f), P(-4, 9), P(-10, 0)); body.AddBezier(P(-10, 0), P(-4, -9), P(8, -10.5f), P(14, 0)); body.CloseFigure();
                Edge(fin, body); Fill(fin, "F08A4B"); Fill(body, "4FA9D8"); foreach (float x in new[] { -4.5f, -0.5f, 3.5f }) Line(Keep(Arc(P(x, 4.6f), P(x + 2.6f, 0), P(x, -4.6f))), "FFFFFF", 1.2f, 0.75f);
                var eye = Keep(new GraphicsPath()); eye.AddLine(7.6f, 3, 10, 0.6f); eye.StartFigure(); eye.AddLine(10, 3, 7.6f, 0.6f); Line(eye, "1D1D1F", 1.1f); break;
            }
            case Plaything.ball:
            {
                var o = Keep(Oval(0, 0, 9, 9)); Edge(o); Fill(o, "FFFFFF"); var st = g.Save(); g.SetClip(o, CombineMode.Intersect);
                GraphicsPath Five(float x, float y, float r, float at) { var p = Keep(new GraphicsPath()); p.AddPolygon(Enumerable.Range(0, 5).Select(i => P(x + r * cos(at + i * 2 * PI / 5), y + r * sin(at + i * 2 * PI / 5))).ToArray()); return p; }
                for (int i = 0; i < 5; i++) { float q = PI / 2 + i * 2 * PI / 5; var seam = Keep(new GraphicsPath()); seam.AddLine(cos(q) * 3.4f, sin(q) * 3.4f, cos(q) * 7, sin(q) * 7); Line(seam, "23262E", 0.9f); Fill(Five(cos(q) * 8.6f, sin(q) * 8.6f, 3.2f, q + PI), "23262E"); }
                Fill(Five(0, 0, 3.6f, PI / 2), "23262E"); g.Restore(st); using (var n = Round(Color.FromArgb(90, 0, 0, 0), 0.8f)) g.DrawPath(n, o); break;
            }
            case Plaything.laser:
            {
                float beat = 1 + 0.12f * sin(t * 21);
                foreach (var (r, al) in new[] { (9f, 0.10f), (6.8f, 0.16f), (4.8f, 0.30f) }) using (var b = new SolidBrush(Color.FromArgb((int)(al * 255), 255, 40, 40))) g.FillEllipse(b, -r * beat, -r * beat * 0.62f, 2 * r * beat, 2 * r * beat * 0.62f);
                using (var b = new SolidBrush(Style.Rgb("FF2D2D"))) g.FillEllipse(b, -3.2f, -2.2f, 6.4f, 4.4f); using (var b = new SolidBrush(Style.Rgb("FFD9D4"))) g.FillEllipse(b, -1.5f, -0.9f, 3, 1.9f); break;
            }
            case Plaything.butterfly:
            {
                float open = 0.35f + 0.65f * abs(cos(t * 9)); var wings = new List<GraphicsPath>();
                foreach (float x in new[] { -1f, 1f }) { var p = Keep(new GraphicsPath()); p.AddBezier(P(0, 1), P(x * 5 * open, 13), P(x * 15 * open, 12), P(x * 11.5f * open, 3)); p.AddBezier(P(x * 11.5f * open, 3), P(x * 10 * open, 0), P(x * 3 * open, 0), P(0, 0)); p.CloseFigure(); wings.Add(p); p = Keep(new GraphicsPath()); p.AddBezier(P(0, 1), P(x * 12 * open, 2), P(x * 11 * open, -9), P(x * 4.5f * open, -8)); p.AddBezier(P(x * 4.5f * open, -8), P(x * 2 * open, -7), P(x * open, -3), P(0, -2)); p.CloseFigure(); wings.Add(p); }
                var body = Keep(Oval(0, 0, 1.5f, 5.2f)); Edge(wings.Concat(new[] { body }).ToArray()); for (int i = 0; i < 4; i++) Fill(wings[i], i % 2 == 0 ? "F58A3C" : "FFC24B");
                foreach (float x in new[] { -1f, 1f }) { Fill(Keep(Oval(x * 8 * open, 6.4f, 2 * open, 2)), "FFF3D6"); Fill(Keep(Oval(x * 5.2f * open, -4.4f, 1.4f * open, 1.4f)), "E0567A"); Line(Keep(Arc(P(0, 4.5f), P(x * 1.4f, 8), P(x * 3.4f, 9.4f))), "3A2A2E", 0.9f); }
                Fill(body, "3A2A2E"); break;
            }
            case Plaything.bubbles:
                foreach (var (x, y, r) in new[] { (-3f, -3f, 8.6f), (8f, 6.5f, 5.2f), (-7.5f, 9f, 3.6f) }) { var st = g.Save(); g.TranslateTransform(x, y); Film(g, r, 0, 1); g.Restore(st); }
                break;
            case Plaything.bone:
            {
                var o = Keep(new GraphicsPath { FillMode = FillMode.Winding }); o.AddRectangle(new RectangleF(-9, -2.7f, 18, 5.4f)); foreach (float x in new[] { -10f, 10f }) foreach (float y in new[] { -3.1f, 3.1f }) { o.StartFigure(); o.AddEllipse(x - 3.9f, y - 3.9f, 7.8f, 7.8f); }
                using (var n = Round(Style.Rgb("FAFAF7"), 4.4f)) g.DrawPath(n, o); using (var n = Round(Style.Rgb("C9AE82"), 1.5f)) g.DrawPath(n, o); using (var b = new SolidBrush(Style.Rgb("FFF1D2"))) g.FillPath(b, o); Line(Keep(Arc(P(-6, 1), P(0, 1.7f), P(5, 1))), "FFFFFF", 1.2f, 0.9f); break;
            }
            default:
            {
                string k = Model.Accent; var o = Keep(Oval(0, 0, 8.5f, 8.5f)); var end = Keep(Curve(P(6, -6), P(10, -11), P(12, -1), P(17, -5)));
                Edge(o, end); Line(end, k, 1.5f); Fill(o, k); var st = g.Save(); g.SetClip(o, CombineMode.Intersect);
                foreach (var q in new[] { Arc(P(-2, -8), P(-6, -1), P(-1, 8)), Arc(P(2, -8), P(-1, -1), P(4, 7)) }) Line(Keep(q), "000000", 1, 0.25f);
                foreach (var q in new[] { Arc(P(-8, 3), P(1, 8), P(8, 1)), Arc(P(-8, -1), P(1, 4), P(8, -2)), Arc(P(-7, -5), P(1, 0), P(7, -5)) }) Line(Keep(q), "FFFFFF", 1, 0.6f);
                g.Restore(st); break;
            }
        }
        foreach (var p in all) p.Dispose();
    }
    static readonly Dictionary<Plaything, (string key, Bitmap b)> tiles = new Dictionary<Plaything, (string, Bitmap)>();
    /// For the menu, made once. The yarn has the colour of the character.
    public static Bitmap Tile(Plaything toy) { string key = toy == Plaything.yarn || toy == Plaything.any ? Model.Accent : ""; if (tiles.TryGetValue(toy, out var x) && x.key == key) return x.b; var b = Picture(toy, 56); tiles[toy] = (key, b); return b; }
    /// For the tiles in the settings.
    public static Bitmap Picture(Plaything toy, int px)
    {
        if (toy.Solid())
        {
            // From the bones, cut out around the toy.
            var s = Style.Builtins[0].Copy(); s.accent = "22E6FF"; float t = toy == Plaything.sword ? 3.4f : toy == Plaything.ufo ? 0.2f : toy == Plaything.hoverboard ? 3.32f : 0.62f; var pose = global::Pose.Rest; if (toy == Plaything.hoverboard) pose.lift = 22; var f = Rig.Alone(new Kit { toy = toy, toyT = t, toyK = 1, free = toy > Plaything.sword, z = toy == Plaything.balloon ? 30 : 0 }, t, toy == Plaything.hoverboard ? -0.55f : toy == Plaything.gamepad ? -1.5f : -2.2f, s, pose); f.u.p3.x = 0;
            float l = 999, r = -999, lo = 999, hi = -999; foreach (var p in f.prims) foreach (var e in new[] { p.a, p.b }) { if ((int)p.info.x == (int)Part.glass && toy == Plaything.ufo && e.w > 12) continue; l = min(l, e.x - e.w); r = max(r, e.x + e.w); lo = min(lo, e.y - e.w); hi = max(hi, e.y + e.w); }
            float side = max(r - l, hi - lo) + (toy == Plaything.slime ? 11 : toy > Plaything.sword ? 10 : 24); using (var to = new Surface(px, px)) { Renderer.Shared.Draw(f, to, px / side, (l + r - side) / 2, (lo + hi - side) / 2); return new Bitmap(to.bmp); }
        }
        var b = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            Effects.Setup(g, px, px / 38f);
            if (toy == Plaything.any) for (int i = 0; i < 4; i++) { var st = g.Save(); g.TranslateTransform(i % 2 == 0 ? 10.3f : 27.7f, i < 2 ? 28 : 9.5f); g.ScaleTransform(0.52f, 0.52f); if (Real[i] == Plaything.feather) g.TranslateTransform(0, 9); Real[i].Paint(g, 0.1f); g.Restore(st); }
            else if (toy == Plaything.none) using (var n = Round(Color.FromArgb(90, 0, 0, 0), 1.7f)) { g.DrawEllipse(n, 9.9f, 9.9f, 18.2f, 18.2f); g.DrawLine(n, 12.6f, 12.6f, 25.4f, 25.4f); }
            else { g.TranslateTransform(19 + (toy == Plaything.mouse ? 3 : 0), 19 + (toy == Plaything.feather ? 9 : toy == Plaything.mouse ? -3 : 0)); g.ScaleTransform(1.05f, 1.05f); toy.Paint(g, 0.1f); }
        }
        return b;
    }
    /// Test sheet: every toy, played with the real springs, a picture every 0.35 s.
    public static void Sheet(string path)
    {
        const int cw = 200, chh = 184, cols = 18;
        using (var o = new Bitmap(cw * 9, chh * 2 * Real.Length, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(o))
        {
            g.Clear(Style.Rgb("F4F4F2"));
            for (int n = 0; n < Real.Length; n++)
            {
                var a = new Animator { heading = n % 2 == 0 ? -2.35f : -0.8f, toys = Real[n] }; a.play(Act.play); var s = n < 4 ? Style.Builtins[new[] { 1, 0, 8, 4 }[n]] : Array.Find(Style.Builtins, x => x.id == new[] { "tiger", "midnight", "redpanda", "penguin", "husky", "calico", "bunny", "panda", "fox", "siamese", "marmalade", "voltpaw" }[n - 4]);
                for (int k = 0; k < cols; k++) { for (int i = 0; i < 21; i++) a.step(1 / 60f); using (var to = new Surface(cw, chh)) { Still.Live(to, a, s, cw / 240f); Native.GdiFlush(); g.DrawImage(to.bmp, k % 9 * cw, (n * 2 + k / 9) * chh); } }
            }
            o.Save(path, ImageFormat.Png);
        }
    }
}
