using System;
using System.Collections.Generic;
using static M;

/// Dressing up for fun: Hat 22 to 28, Accessory 21 to 26. fun.hlsl paints what lies flat on the body and the face.
/// Cloth that needs a pattern is built from ear bones (hats, side: Felt) or tail bones (clothes, t from Cloth on), because fun.hlsl may paint those. No real ear has a side of 2, no real tail goes past 1.
sealed partial class Rig
{
    const float Felt = 2, Cloth = 2;

    /// A direction on the head, in head units.
    V3 Hd(float f, float l, float u) => (F * f + L * l + U * u) * hs;
    /// A point on the rim of a hood: `a` along the way it opens (forward and a little down), `r` away from that line, `turn` around it, 0 at the forehead.
    V3 Rim(float a, float r, float turn) { float c = cos(turn) * r; return H(0.94f * a + 0.34f * c, sin(turn) * r, -0.34f * a + 0.94f * c); }
    /// A flat fin: three bones from a line that meet in one tip.
    void Fin(V3 root, V3 along, V3 tip, float r, float thin, Part part, float ink = 0) { for (int i = -1; i <= 1; i++) Add(root + along * i, r, tip + along * (0.12f * i), thin, part, 2, side: ink); }
    /// A little swing that never jumps: a slow wave when it stands, a quick one when it runs.
    float Swing(float slow, float fast, float shift, float wind) => sin(time * slow + shift) * (1 - wind) + sin(time * fast + shift) * wind;

    void FunHat(Style s, float wind)
    {
        float flat = 1 - 0.45f * OnBack;          // tall parts are lower while it lies on its back
        switch (s.hat)
        {
            case Hat.shark:
            {
                Add(H(-5.3f, 0, 1.6f), 21.3f * hs, H(-5.3f, 0, 1.7f), 21.3f * hs, Part.ear, 0, U, side: Felt);
                Add(H(-1, 0, 15), 13.5f * hs, H(13, 0, 21.5f), 7 * hs, Part.ear, 3, U, side: Felt + 1);
                for (int i = 0; i < 9; i++) { float a = (i - 4) * 0.5f; Add(Rim(6.2f, 18, a), 2.7f * hs, Rim(11, 16.2f, a), 0.7f * hs, Part.white, 0); }
                Fin(H(-7, 0, 20), Hd(6.5f, 0, 0), H(-16 - 2 * wind, 0, 21 + 14 * flat), 5 * hs, 2.8f * hs, Part.hat);
                foreach (float y in Sides) { V3 e = H(8.5f, y * 11.6f, 20); Ball(e, 3.4f * hs, Part.paint, Ink("15202B")); Ball(e + Hd(1.5f, y * 0.9f, 1.9f), 1.1f * hs, Part.white); }
                break;
            }
            case Hat.frog:
            {
                Add(H(-5.8f, 0, 1.6f), 21.3f * hs, H(-5.8f, 0, 1.7f), 21.3f * hs, Part.ear, 0, U, side: Felt);
                foreach (float y in Sides)
                {
                    // Round eyes on top that look a little apart
                    V3 e = H(0, y * 11.5f, 23 + 0.6f * sin(time * 2.3f + y)), look = Hd(1, y * 0.10f, 0.05f);
                    Ball(e, 8 * hs, Part.hat); Ball(e + look * 2.9f, 6.1f * hs, Part.white); Ball(e + look * 6.6f, 3.4f * hs, Part.paint, Ink("1C2420")); Ball(e + look * 9 + Hd(0, 1.2f, 1.5f), 1.1f * hs, Part.white);
                }
                break;
            }
            case Hat.pirate:
            {
                // A dome, and a brim that is folded up into three corners: two at the sides and one behind.
                Add(H(-2.5f, 0, 14), 16.4f * hs, H(-3.5f, 0, 19), 13.5f * hs, Part.trim, 0);
                V3 back = H(-24, 0, 20), mid = H(9, 0, 20.5f);
                foreach (float y in Sides)
                {
                    V3 corner = H(0, y * 27, 20.5f), a = H(10.5f, 0, 30), b = H(7, y * 13, 27), c = H(0, y * 28, 23);
                    Add(mid, 9.6f * hs, corner, 3 * hs, Part.hat, 0); Add(corner, 3 * hs, back, 4 * hs, Part.hat, 0);
                    Add(a, 1.7f * hs, b, 1.7f * hs, Part.gold, 0); Add(b, 1.7f * hs, c, 1.7f * hs, Part.gold, 0); Add(c, 1.7f * hs, back + U * (4 * hs), 1.5f * hs, Part.gold, 0);
                }
                // The skull of a cat
                float white = Ink("FBF7EC"), dark = Ink("221C28");
                Ball(H(15.5f, 0, 23), 6.3f * hs, Part.paint, white); Add(H(17, 1.8f, 17.8f), 3 * hs, H(17, -1.8f, 17.8f), 3 * hs, Part.paint, 0, side: white);
                foreach (float y in Sides) { Add(H(15.5f, y * 3.7f, 26), 2.7f * hs, H(14.5f, y * 5.7f, 32.5f), 0.9f * hs, Part.paint, 0, side: white); Ball(H(20.4f, y * 2.6f, 22.8f), 2 * hs, Part.paint, dark); }
                // A feather that nods
                float nod = Swing(2.1f, 9, 0, wind) * 1.6f, red = Ink("E8483F"); V3 q = H(-1, 15, 25), r = H(-9, 19, 25 + 11 * flat), t = H(-20 - 5 * wind + nod, 21, 26 + 10 * flat);
                Add(q, 1.8f * hs, r, 4 * hs, Part.paint, 1, side: red); Add(r, 4 * hs, t, 1.8f * hs, Part.paint, 1, side: red);
                break;
            }
            case Hat.chef:
            {
                float wob = Swing(2.4f, 8, 0, wind) * 1.1f, up = 30 - 11 * OnBack; V3 V(float f, float l, float u) => H(f, l + 2.5f + wob * (u - 14) / 16, u);
                Disc(H(-1.5f, 0, 10.5f), 16.2f * hs, V(-2, 0, 22), 15.4f * hs, Part.ear, 0.9f, ink: Felt);
                for (int i = 0; i < 6; i++) { float a = (i + 0.5f) * PI / 3; Ball(V(-2.5f + 12.5f * cos(a), 12.5f * sin(a), up - 2 + (i % 2)), 10 * hs, Part.ear, Felt + 1); }
                Ball(V(-3, 0, up + 2), 14 * hs, Part.ear, Felt + 1);
                // The pancake it tossed a moment ago
                V3 p = V(1.5f, -2, up + 14.6f), n = Hd(0.30f, -0.22f, 1).Unit; Disc(p - n * hs, 10.4f * hs, p + n * (1.4f * hs), 9.8f * hs, Part.paint, 1.3f, ink: Ink("D98B32")); Disc(p + n * hs, 8 * hs, p + n * (2 * hs), 7.5f * hs, Part.paint, 0.6f, ink: Ink("F6BE63"));
                Add(p + n * (3 * hs) + L * 1.4f, 2.3f * hs, p + n * (3 * hs) - L * 1.4f, 2.3f * hs, Part.paint, 0, side: Ink("FFF0A0"));
                break;
            }
            case Hat.viking:
            {
                Add(H(-2.4f, 0, 12), 18 * hs, H(-3, 0, 17.5f), 14.5f * hs, Part.shine, 0, side: Ink(s.hatColor));
                Disc(H(-1.6f, 0, 8.5f), 19.6f * hs, H(-2.2f, 0, 14.5f), 19 * hs, Part.trim, 0.9f);
                for (int i = 0; i < 7; i++) { float a = (i - 3) * 0.62f; Ball(H(-1.9f + 19.2f * cos(a), 19.2f * sin(a), 11.6f), 1.9f * hs, Part.gold); }
                float horn = Ink("F7EBCF");
                foreach (float y in Sides)
                {
                    V3 a = H(-3, y * 16, 17), b = H(-2, y * 27, 20), c = H(-1, y * 32, 20 + 11 * flat), d = H(1, y * 28, 20 + 21 * flat);
                    Add(a, 6.6f * hs, H(-2.7f, y * 20, 18), 6.4f * hs, Part.gold, 0);
                    Add(a, 5.6f * hs, b, 5.3f * hs, Part.paint, 1, side: horn); Add(b, 5.3f * hs, c, 3.9f * hs, Part.paint, 1, side: horn); Add(c, 3.9f * hs, d, 1.3f * hs, Part.paint, 1, side: Ink("E3C48F"));
                }
                break;
            }
            case Hat.mushroom:
            {
                // The cap leans to one side. Its dots are painted, a snail travels on top.
                V3 V(float f, float l, float u) => H(f - 0.06f * (u - 12) - 1, l + 0.10f * (u - 12), u - 0.10f * l + 1.6f);
                V3 o0 = V(-1, 0, 11), o1 = V(-1, 0, 15), o2 = V(-1, 0, 21), o3 = V(-1, 0, 27), o4 = V(-1, 0, 31);
                Disc(V(-1, 0, 8.2f), 24 * hs, V(-1, 0, 11.6f), 28.2f * hs, Part.paint, 1.4f, ink: Ink("FBEFD8"));
                Disc(o0, 27.5f * hs, o1, 27 * hs, Part.ear, 0.5f, 0, 0.12f, Felt); Disc(o1, 27 * hs, o2, 23.5f * hs, Part.ear, 0.5f, 0.12f, 0.34f, Felt); Disc(o2, 23.5f * hs, o3, 16.5f * hs, Part.ear, 0.5f, 0.34f, 0.62f, Felt); Disc(o3, 16.5f * hs, o4, 5 * hs, Part.ear, 0.5f, 0.62f, 1, Felt);
                V3 b = V(3, 5 + 1.2f * sin(time * 0.9f), 33.5f), way = Hd(0, -1, 0); float skin = Ink("F2C89A");
                Add(b - way * 6, 1.6f * hs, b + way * 6, 2.3f * hs, Part.paint, 0, side: skin); Add(b + way * 6, 2.3f * hs, b + way * 8 + Hd(0, 0, 4), 2.4f * hs, Part.paint, 1, side: skin);
                Ball(b + Hd(0, 1, 4.6f), 5 * hs, Part.paint, Ink("F09A2E")); Ball(b + Hd(3, 1, 4.8f), 2.8f * hs, Part.paint, Ink("FFD27A"));
                foreach (float y in Sides) Add(b + way * 8 + Hd(0, 0, 5), 0.8f * hs, b + way * (9 + 0.4f * y) + Hd(1.8f * y, 0, 9.5f), 1.1f * hs, Part.paint, 0, side: Ink("6B4A35"));
                break;
            }
            case Hat.detective:
            {
                Add(H(-2.6f, 0, 12.5f), 17.4f * hs, H(-3.2f, 0, 15.5f), 15.6f * hs, Part.ear, 0, U, side: Felt);
                float dark = Ink(Style.Vec(s.hatColor), 0.52f);
                Disc(H(13, 0, 12.6f), 14 * hs, H(13.6f, 0, 14.8f), 13.4f * hs, Part.paint, 0.9f, ink: dark); Disc(H(-14, 0, 9.5f), 13.6f * hs, H(-15, 0, 11.6f), 13 * hs, Part.paint, 0.9f, ink: dark);
                foreach (float y in Sides)
                {
                    // An ear flap that is folded up, and its half of the bow
                    Add(H(-2, y * 17, 16), 4.6f * hs, H(-3, y * 8, 30), 3.2f * hs, Part.ear, 0, U, side: Felt + 1);
                    Add(H(-2.5f, y * 1.5f, 33), 1.6f * hs, H(-2.5f, y * 8.5f, 35.5f + Swing(2, 9, y, wind) * 0.7f), 3.8f * hs, Part.paint, 0, side: Ink("6B3F22"));
                }
                Ball(H(-1.5f, 0, 33.2f), 2.7f * hs, Part.paint, Ink("8A5530"));
                break;
            }
        }
    }

    void FunClothes(Style s, Dress d)
    {
        // up: 0 on four legs, 1 when the body stands. calm: small while it is curled up or on its back.
        float up = smooth((d.axis.z - 0.3f) / 0.5f), calm = (1 - 0.5f * pose.tuck) * (1 - 0.45f * OnBack); V3 Y = new V3(0, 1, 0); bool drake = Style.Drake(s.animal);
        V3 Body(float t, float o) => V3.Mix(pose.hip, pose.chest, t) + d.dorsal * (d.hip + (d.chest - d.hip) * t + o);
        switch (s.accessory)
        {
            case Accessory.shark:
                Fin(Body(0.5f, -3), d.axis * 6, Body(0.5f, 0) + (d.dorsal * 19 - d.axis * 11) * calm, 5, 2.6f, Part.acc);
                Ring(d.Neck(0.3f), d.front, d.collar - 1, 3.2f, Part.acc, 1); if (!drake) Flukes(calm);
                break;
            case Accessory.pirate:
            {
                // The coat gets wider below the belt and has a golden hem. A frill falls from the neck.
                V3 waist = V3.Mix(pose.hip, pose.chest, 0.32f), hem = waist - d.axis * (13 + up); float flare = d.hip + (4 + 1.6f * d.wind) * calm + 0.4f * Swing(2.4f, 11, 0, d.wind);
                Disc(hem + d.axis * 2, flare, hem, flare + 0.8f, Part.gold, 0.8f); Disc(waist, d.hip, hem - d.axis * 0.6f, flare - 0.9f, Part.acc, 0.8f);
                V3 n = d.Neck(0.26f), p = n + d.front * (d.collar + 1); Disc(n - d.neck * 1.5f, d.collar + 3.4f, n + d.neck * 2.5f, d.collar + 0.5f, Part.white, 1);
                for (int i = 0; i < 3; i++) { V3 w = Y * (2.6f + 0.9f * i); Add(p - d.neck * (i * 4.6f) + w, 2.9f, p - d.neck * (i * 4.6f + 1) - w, 2.9f, Part.paint, 0, side: Ink(i % 2 == 0 ? "FFFFFF" : "E6E4EC")); }
                Ball(p + d.front * 2.4f + d.neck, 2.4f, Part.gold);
                break;
            }
            case Accessory.dino:
            {
                float spike = Ink("FFB43A");
                for (int i = 0; i < 4; i++) { float t = 1.02f - 0.33f * i, big = (6.9f - abs(i - 1.2f) * 0.7f) * (drake ? 1.1f : 1); V3 a = Body(t, -1.5f); Add(a, big, a + d.dorsal * (11 * calm) - d.axis * 2, big * 0.45f, Part.paint, 0, side: spike); }
                Ring(d.Neck(0.3f), d.front, d.collar - 1, 3.2f, Part.acc, 1); if (s.animal != Animal.phoenix) TailSpikes(spike);
                break;
            }
            case Accessory.duck:
            {
                // A swim ring. Its head looks over the left flank of those who walk on four legs, and sits in front of a bird's belly.
                float bob = Swing(2, 11, 0, d.wind) * (0.5f + 0.7f * d.wind), g = 0.95f + (PI - 0.95f) * up, R = (d.hip + d.chest) * 0.5f + 2.6f, bill = Ink("FF8A2A"); V3 c = V3.Mix(pose.hip, pose.chest, 0.44f - 0.06f * up) + d.axis * bob;
                V3 Out(float a) => d.dorsal * cos(a) + Y * sin(a); V3 At(float a) { var q = c + Out(a) * R; if (!rolling) q.z = max(q.z, 7); return q; }
                var prev = At(0); for (int i = 1; i <= 18; i++) { var q = At(i * PI / 9); Add(prev, 5.8f, q, 5.8f, Part.acc, 0); prev = q; }
                V3 o = Out(g), look = (d.axis * (1 - up) + o * up + new V3(0, 0, 0.001f)).Unit, tall = (o * (1 - up) + d.axis * up).Unit, side = V3.Cross(tall, look).Unit, n = c + o * (R + 1), h = n + tall * (12 * calm + bob) + look * (3 + 2 * up);
                Add(n, 5.4f, h, 5.6f, Part.acc, 1); Ball(h + tall, 7.9f, Part.acc);
                foreach (float y in Sides)
                {
                    Add(h + look * 6 + side * (1.6f * y), 2.5f, h + look * 10 + side * (1.8f * y), 2.1f, Part.paint, 0, side: bill);
                    V3 e = h + tall * 3 + look * 4.2f + side * (y * 4.4f); Ball(e, 1.9f, Part.paint, Ink("20242C")); Ball(e + (look * 0.8f + side * (0.7f * y) + tall) * 0.8f, 0.8f, Part.white);
                }
                break;
            }
            case Accessory.chef:
            {
                V3 n = d.Neck(0.30f), k = n + d.front * (d.collar + 1.6f) - d.neck, b = Body(0.33f, 1); Ring(n, d.front, d.collar - 0.4f, 3.5f, Part.paint, 1, Ink("E23B36"));
                foreach (float y in Sides) Add(k, 2, k + Y * (y * 4.6f) - d.neck * (6.5f + 0.4f * Swing(2, 8, y, d.wind)), 3.1f, Part.paint, 0, side: Ink("E23B36", 0.92f)); Ball(k + d.front, 2.9f, Part.paint, Ink("E23B36", 1.12f));
                // The bow of the apron, on the back
                foreach (float y in Sides) { float w = Swing(2.2f, 10, y, d.wind) * 0.6f; Add(b, 1.8f, b + Y * (y * 7.5f) + d.dorsal * (3 + w), 3.6f, Part.paint, 0, side: Ink("3C5A86")); Add(b, 1.6f, b - d.axis * (8 * calm) + Y * (y * 4.5f + w) + d.dorsal * 0.5f, 2, Part.paint, 0, side: Ink("3C5A86", 0.85f)); }
                Ball(b + d.dorsal * 1.6f, 2.6f, Part.paint, Ink("3C5A86", 1.15f));
                break;
            }
            case Accessory.detective:
            {
                float w = max(d.chest, d.collar), sway = Swing(2.1f, 9, 0, d.wind) * (0.6f + 1.2f * d.wind); V3 n = d.Neck(0.36f), low = d.Neck(-0.08f) - d.axis * (2 + 2 * up);
                Disc(low, w + 6.5f, n, d.collar - 1, Part.tail, 1.2f, Cloth, Cloth + 1); Ring(n, d.front, d.collar - 1.2f, 3.2f, Part.paint, 1, Ink("F6ECDA"));
                // The magnifying glass on its cord
                V3 o = (d.front + new V3(0.2f, 0, 0)).Unit, r = V3.Cross(o, Y).Unit, c = d.Neck(0.04f) + d.front * (w + 6.5f) + Y * (3 + sway) - d.neck * 5; if (!rolling) c.z = max(c.z, 12);
                foreach (float y in Sides) Add(n + d.front * (d.collar + 1.6f) + Y * (y * 7), 0.8f, c, 0.8f, Part.paint, 0, side: Ink("4A2F1C"));
                Add(c, 1.8f, c + (r + Y * 0.8f).Unit * 14, 2, Part.paint, 0, side: Ink("6B3F22"));
                Disc(c, 7.6f, c + o * 2, 7.6f, Part.gold, 0.7f); Disc(c + o * 1.6f, 5.4f, c + o * 2.6f, 5.4f, Part.paint, 0.5f, ink: Ink("BFE9F7")); Add(c + o * 3 - r * 2.4f + Y * 0.6f, 0.9f, c + o * 3 - r * 0.8f + Y * 2.6f, 0.9f, Part.white, 0);
                break;
            }
        }
    }

    // ---- on the tail: its bones are already there, so these are put next to them, in the space of the picture

    List<Prim> TailBones() => o.prims.FindAll(p => p.info.x == (float)Part.tail && p.info.z <= 1);
    void Beside(Prim p, V3 a, float ra, V3 b, float rb, Part part, float ink = 0) => o.prims.Add(new Prim { a = new V4(a, ra), b = new V4(b, rb), sh = new V4(p.sh.z, p.sh.w, p.sh.z, p.sh.w), up = new V4(ViewDir(new V3(0, 0, 1)), 1), info = new V4((float)part, 0, 1, ink) });
    static V3 Point(V4 v) => new V3(v.x, v.y, v.z);

    /// Which way is up on every bone of the tail. It is handed on from bone to bone, so it can't turn over when the tail curls to the side.
    V3[] TailTop(List<Prim> t)
    {
        var top = new V3[t.Count]; V3 y = ViewDir(new V3(0, 1, 0)), over = default;
        for (int i = 0; i < t.Count; i++) { V3 way = (Point(t[i].b) - Point(t[i].a)).Unit; over = i == 0 ? V3.Cross(y, way) : over - way * (over.x * way.x + over.y * way.y + over.z * way.z); top[i] = over = (over + new V3(0, 0, 0.0001f)).Unit; }
        return top;
    }

    /// Round spikes along the upper side of the tail, smaller towards its tip.
    void TailSpikes(float ink)
    {
        var t = TailBones(); if (t.Count < 8) return; var top = TailTop(t);
        for (int i = 0; i < 5; i++)
        {
            int j = (int)((i + 0.6f) / 5 * t.Count); var p = t[j]; V3 a = Point(p.a), way = (Point(p.b) - a).Unit, over = top[j]; float big = 4.6f - 0.5f * i, r = p.a.w;
            Beside(p, a + over * (r - 1.5f), big, a + over * (r + 5.5f - 0.6f * i) + way * 1.5f, big * 0.45f, Part.paint, ink);
        }
    }

    /// The tail fin of a fish, at the tip of any tail but the phoenix's plumes.
    void Flukes(float calm)
    {
        var t = TailBones(); if (t.Count == 0 || t.Count > 20) return; var p = t[t.Count - 1];
        V3 b = Point(p.b), way = (b - Point(p.a)).Unit, over = TailTop(t)[t.Count - 1]; float k = t.Count < 3 ? 0.75f : 1;
        Beside(p, b - way * 2, 4.2f * k, b + (way * 9 + over * 11) * (k * calm), 1.8f, Part.acc); Beside(p, b - way * 2, 4.2f * k, b + (way * 7 - over * 9) * (k * calm), 1.8f, Part.acc);
    }
}
