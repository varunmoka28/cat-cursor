using System;
using static M;

/// Anime and fantasy: Hat 16 to 21, Accessory 15 to 20. tales.hlsl paints what lies flat on the body and the face.
sealed partial class Rig
{
    /// Where down is for this body, also while it rolls over: loose ends hang that way.
    V3 Down => new V3(cx * sy, -sx, -cx * cy);
    /// Lifts a point that is under the ground, also while the body rolls.
    V3 Floor(V3 q, float r) { V3 d = Down, p = q - new V3(0, 0, 23); float h = 23 - (p.x * d.x + p.y * d.y + p.z * d.z); return h < r ? q - d * (r - h) : q; }
    /// A wave that is slow when it stands and quick when it runs. Two waves are mixed, because a changing speed would make it jump.
    float Flutter(float slow, float fast, float shift, float wind) => sin(time * slow + shift) * (1 - wind) + sin(time * fast + shift) * wind;

    /// A loose end of cloth: `n` bones that hang along `hang` and fly along `fly`. The last one can have another colour.
    void Strand(V3 a, V3 hang, V3 fly, float r, float grow, float shift, float wind, Part part, int n, float ink = 0, float tip = -1)
    {
        for (int i = 0; i < n; i++)
        {
            float w = (i + 1f) / n, up = Flutter(2.1f, 12, shift - i * 1.1f, wind) * w, side = Flutter(1.6f, 8, shift + 1.3f - i, wind) * w;
            V3 b = Floor(a + V3.Mix(hang, fly, wind) + new V3(0, side * (1.2f + 1.6f * wind), up * (0.5f + 3.4f * wind)), r + 1); bool last = i == n - 1 && tip >= 0;
            Add(a, r + grow * i / n, b, r + grow * w, last ? Part.paint : part, last ? 0 : 0.6f, side: last ? tip : ink); a = b;
        }
    }

    // ---- hats

    void TalesHat(Style s, float wind)
    {
        float hat = Ink(s.hatColor), dark = Ink("232A45");
        switch (s.hat)
        {
            case Hat.ribbon:
            {
                // Two loops with a dark inside, a knot with a pearl, and two ends that hang down behind. It nods a little.
                float nod = Flutter(1.8f, 9, 0, wind); V3 c = H(3, 4, 22.5f);
                foreach (float y in Sides)
                {
                    V3 P(float o, float h, float f) => c + (L * (o * y + h * 0.18f) + U * (h + o * (0.16f - y * 0.18f) + nod * o * 0.05f) + F * (f - o * 0.12f)) * hs;
                    Strand(P(3, -1, -3), (Down * 7 + L * (y * 3.4f) - F * 4) * hs, new V3(-10, y * 2, 2) * hs, 2.8f * hs, 1.6f, y * 2, wind, Part.trim, 3);
                    Add(P(2, 0, 0), 3.4f * hs, P(17, 7, -1), 5.4f * hs, Part.hat, 5); Add(P(2, 0, 0), 3.4f * hs, P(17.5f, -4, -1), 5 * hs, Part.hat, 5); Add(P(17, 7, -1), 5.4f * hs, P(17.5f, -4, -1), 5 * hs, Part.hat, 4);
                    Add(P(7, 0.7f, 4.4f), 1.2f * hs, P(15.5f, 1.6f, 3), 4 * hs, Part.trim, 0);
                }
                Add(c + (U * 2.4f + F * 3) * hs, 4.4f * hs, c + (U * -2.4f + F * 3) * hs, 4.4f * hs, Part.hat, 0); Ball(c + F * (6.4f * hs), 2.1f * hs, Part.white);
                break;
            }
            case Hat.halo:
            {
                // It floats: further up and down than the head goes, and tipped, so that it is an open ring from the front. A glint runs around it.
                float bob = sin(time * 1.9f) * 1.6f; V3 c = H(-4, 0, 42.5f - 19 * max(OnBack, 0.6f * pose.tuck)) + U * bob, e1 = F * 0.93f - U * 0.36f, e2 = L; const int n = 16; V3 At(float a) => c + (e1 * cos(a) + e2 * sin(a)) * (17.5f * hs);
                for (int i = 0; i < n; i++) Add(At(i * 2 * PI / n), 2.3f * hs, At((i + 1) * 2 * PI / n), 2.3f * hs, Part.neon, 0, side: hat);
                Ball(At(time * 0.9f), 3.3f * hs, Part.white);
                break;
            }
            case Hat.horns:
                foreach (float y in Sides)
                {
                    // Out, up and in again, darker towards the tips. One of them wears a ring.
                    V3 a = H(7.5f, y * 6.8f, 14.5f), b = H(8.5f, y * 10.8f, 20.5f), c = H(8, y * 12.4f, 26.5f), m = H(7, y * 11.6f, 30), e = H(5.5f, y * 9, 33.5f);
                    Add(a, 5 * hs, b, 4.3f * hs, Part.hat, 1.5f); Add(b, 4.3f * hs, c, 3.3f * hs, Part.hat, 1); Add(c, 3.3f * hs, m, 2.4f * hs, Part.paint, 0.8f, side: Ink(s.hatColor, 0.55f)); Add(m, 2.4f * hs, e, 0.9f * hs, Part.paint, 0.8f, side: Ink(s.hatColor, 0.28f));
                    if (y > 0) { V3 g = V3.Mix(a, b, 0.72f), n = (b - a).Unit; Disc(g - n * 1.3f, 5.6f * hs, g + n * 1.3f, 5.3f * hs, Part.gold, 0.6f); }
                }
                break;
            case Hat.samurai:
            {
                // The neck guard: three rows of plates. The front of each stays above the eyes, the back goes further down.
                for (int i = 2; i >= 0; i--)
                {
                    float tip = 0.30f + 0.21f * i, c = cos(tip), d = sin(tip), r = 21.5f + 3.1f * i; V3 n = F * -d + U * c, m = H(16.5f, 0, 14.5f) - (F * c + U * d) * (r * hs);
                    Disc(m - n * (1.4f * hs), r * hs, m + n * (4.6f * hs), (r - 5) * hs, i == 1 ? Part.hat : Part.trim, 0.9f); Disc(m - n * (2.2f * hs), (r + 0.4f) * hs, m - n * (0.9f * hs), (r + 0.4f) * hs, Part.gold, 0.6f);
                    if (i == 2) Disc(m - n * (2.9f * hs), (r - 1.3f) * hs, m - n * (2.2f * hs), (r - 1) * hs, Part.paint, 0.4f, ink: Ink(s.hatColor, 0.42f));       // dark inside
                }
                Add(H(-2.4f, 0, 13), 16.6f * hs, H(-3.2f, 0, 16.5f), 15 * hs, Part.hat, 0); Disc(H(-3.2f, 0, 30.5f), 4.6f * hs, H(-3.3f, 0, 33.5f), 3 * hs, Part.gold, 0.9f);
                foreach (float y in Sides)
                {
                    // The crest, the plates that are turned back beside the face, and the cord.
                    V3 a = H(17, y * 2.5f, 17.5f), b = H(17.5f, y * 12, 23), c = H(15.5f, y * 17, 32), d = H(13, y * 16.5f, 41);
                    Add(a, 3.4f * hs, b, 3.4f * hs, Part.gold, 1); Add(b, 3.4f * hs, c, 2.7f * hs, Part.gold, 1); Add(c, 2.7f * hs, d, 0.9f * hs, Part.gold, 1);
                    Disc(H(9, y * 20.5f, 12.5f), 6.4f * hs, H(11, y * 21, 12.8f), 6.2f * hs, Part.gold, 0.8f); Disc(H(11, y * 21, 12.8f), 4.8f * hs, H(12.4f, y * 21.3f, 13), 4.4f * hs, Part.trim, 0.8f);
                    V3 e = H(3, y * 18, 6), f = H(5, y * 16.5f, -9), g = H(8, 0, -20.5f); Add(e, 1.4f, f, 1.4f, Part.paint, 0, side: Ink("FFF1D6")); Add(f, 1.4f, g, 1.4f, Part.paint, 0, side: Ink("FFF1D6"));
                }
                Disc(H(16.5f, 0, 19), 6 * hs, H(19.5f, 0, 19.5f), 5.4f * hs, Part.gold, 0.9f); Ball(H(18.3f, 0, 19.4f), 3.1f * hs, Part.trim);
                break;
            }
            case Hat.ninja:
            {
                // The band and the mask are painted. A plate with a paw on it, and a knot with two long ends.
                Add(H(15.6f, -6.2f, 12), 4.9f * hs, H(15.6f, 6.2f, 12), 4.9f * hs, Part.shine, 0, side: Ink("C9D3E0"));
                Ball(H(20.3f, 0, 11.4f), 1.8f * hs, Part.paint, dark); foreach (float y in Sides) Ball(H(19.6f, y * 2.7f, 13.8f), 1.05f * hs, Part.paint, dark); Ball(H(19.7f, 0, 15), 1.05f * hs, Part.paint, dark);
                V3 k = H(-18.5f, 0, 9); Ball(k, 4 * hs, Part.trim);
                foreach (float y in Sides) Strand(k + L * (y * 1.5f), (Down * 6.5f - F * 4.5f + L * (y * 2.4f)) * hs, new V3(-11.5f, y * 2.2f, 1.5f + y) * hs, 2.5f * hs, 1.6f, y * 1.7f, wind, Part.hat, 4);
                break;
            }
            case Hat.tiara:
            {
                V3 At(float a) => H(-3 + 16.5f * cos(a), 19 * sin(a), 8.5f + 7 * cos(a)); const int n = 8;
                for (int i = 0; i < n; i++) Add(At(-1.75f + 3.5f * i / n), 1.7f * hs, At(-1.75f + 3.5f * (i + 1) / n), 1.7f * hs, Part.hat, 0);
                // Small wings beside the stone, which flutter a little.
                float beat = 0.5f + 0.5f * Flutter(2.3f, 10, 0, wind);
                foreach (float y in Sides) for (int i = 0; i < 3; i++) { float a = 0.82f - 0.40f * i + 0.12f * beat, len = 15.5f - 2.5f * i; Add(H(13.5f, y * 4, 17.5f), 2 * hs, H(12 - i, y * (4 + cos(a) * len), 17 + sin(a) * len), (2.9f - 0.2f * i) * hs, Part.paint, 0, side: Ink("FFFFFF", 1 - 0.07f * i)); }
                Add(H(15, 0, 18), 4.6f * hs, H(14.2f, 0, 26.5f), 1.2f * hs, Part.hat, 0.5f);
                Add(H(17.3f, 0, 16.6f), 3.8f * hs, H(17, 0, 19.6f), 3 * hs, Part.neon, 0, side: Ink("FF5FA8"));
                break;
            }
        }
    }

    // ---- clothes

    /// A bow: two loops, a knot and two ends. `right` is where one loop goes, `up` away from the ends, `outw` away from the body.
    void Bow(V3 c, V3 right, V3 up, V3 outw, float size, Part part, float ink, float knot, float wind, float shift)
    {
        foreach (float y in Sides)
        {
            V3 P(float o, float h) => c + (right * (o * y) + up * h) * size;
            Strand(P(1.5f, -1), (Down * 6 + right * (y * 2.6f) + outw) * size, (new V3(-7, 0, 0) + right * (y * 2)) * size, 1.9f * size, 1, shift + y, wind, part, 2, ink);
            Add(P(1, 0), 2 * size, P(9, 3.4f), 3.4f * size, part, 2.5f, side: ink); Add(P(1, 0), 2 * size, P(9, -1.8f), 3.2f * size, part, 2.5f, side: ink);
        }
        Ball(c + outw * (1.6f * size), 2.9f * size, Part.paint, knot);
    }

    /// Wings are built from points in their own frame: how far back, out to the side and up. On its back, asleep and curled up they are laid along the body; `swing` turns them around their root.
    Func<float, float, float, V3> Wings(Style s, Dress d, float y, float slow, float fast, float swing)
    {
        bool own = s.animal == Animal.dragon; float fold = max(max(pose.tuck, OnBack), smooth((29 - max(pose.chest.z, pose.hip.z)) / 10) * (1 - go)), beat = Flutter(slow, fast, 0, d.wind) * swing * (0.45f + 0.55f * d.wind) * (1 - fold), c = cos(beat), n = sin(beat);
        // The dragon has wings already: these are a small pair behind them.
        float at = own ? 0.95f : 0.22f, r = d.chest + (d.hip - d.chest) * at, size = (own ? 0.62f : s.animal == Animal.phoenix ? 0.86f : 1) * (1 - 0.3f * fold); V3 root = V3.Mix(pose.chest, pose.hip, at) + d.dorsal * (r * 0.86f) + new V3(0, y * 4, 0);
        return (back, side, up) =>
        {
            V3 open = new V3(-back, y * (side * c - up * n), up * c + side * n), shut = d.axis * (-0.62f * up - 0.35f * side) + d.dorsal * (0.16f * back - 0.1f * up) + new V3(0, y * (3 + 0.30f * side), 0);
            return Floor(root + V3.Mix(open, shut, fold) * size, 4);
        };
    }

    void TalesClothes(Style s, Dress d)
    {
        V3 left = new V3(0, 1, 0); float wind = d.wind, r = d.collar, acc = Ink(s.accessoryColor), tall = smooth((d.axis.z - 0.3f) / 0.5f);
        switch (s.accessory)
        {
            case Accessory.sailor:
            {
                // The collar: a wide cone with a white stripe. Its square flap on the back is painted.
                Disc(d.Neck(0.10f), r + 4.4f, d.Neck(0.42f), r - 1, Part.acc, 0.8f); Disc(d.Neck(0.13f), r + 4.3f, d.Neck(0.18f), r + 3.6f, Part.white, 0.4f);
                // Pleats, light and dark in turn. Beside black the other one is lighter, not darker.
                V4 dye = Style.Vec(s.accessoryColor); float other = Ink(dye, dye.x * 0.3f + dye.y * 0.59f + dye.z * 0.11f < 0.16f ? 1.17f : 0.74f);
                float wide = (7.5f - 1.5f * tall) * (1 - 0.4f * pose.tuck) + 2.5f * wind; V3 waist = V3.Mix(pose.hip, pose.chest, 0.40f + 0.08f * tall), hem = waist - d.axis * (7 + 7 * tall); const int n = 14;
                Disc(waist + d.axis, d.hip * 0.98f, hem + d.axis * 2, d.hip + wide, Part.acc, 0.8f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * 2 * PI / n, w = wide + Flutter(2.2f, 9, a * 2, wind) * (0.4f + wind); V3 o = d.dorsal * cos(a) + left * sin(a);
                    Add(waist + o * (d.hip - 2.6f), 2.6f, Floor(hem + o * (d.hip + w - 2.5f), 5), 4.6f, Part.paint, 0, side: i % 2 == 0 ? acc : other);
                }
                Bow(d.Neck(0.10f) + d.front * (r + 5.5f), left, d.neck, d.front, 1.15f, Part.paint, Ink("E8354A"), Ink("B81F38"), wind, 0);
                break;
            }
            case Accessory.kimono:
            {
                float cream = Ink("FFF4DE"), sash = Ink("F5BE48"), cord = Ink("2E6F8E"); V3 mid = V3.Mix(pose.hip, pose.chest, 0.44f); float rad = d.hip + (d.chest - d.hip) * 0.44f;
                // The collar crosses in front, one side over the other. On a bird tales.hlsl paints that, because its whole belly is in sight.
                Disc(d.Neck(0.16f), r + 1.2f, d.Neck(0.40f), r - 0.6f, Part.paint, 0.9f, ink: cream);
                if (!Style.Bird(s.animal))
                {
                    V3 A(float y) => d.Neck(0.26f) + d.front * (r * 0.62f) + left * (y * r * 0.80f); V3 v = pose.chest + d.front * (d.chest + 1.2f) - d.neck * 2;
                    Add(A(-1), 2, v, 2, Part.paint, 0, side: cream); Add(A(1), 2.2f, v, 2.2f, Part.paint, 0, side: cream); Add(v, 2.2f, v + (v - A(1)) * 0.6f - d.front * 5, 2, Part.paint, 0, side: cream);
                }
                // The obi with its cord, and a big bow on the back
                Disc(mid - d.axis * 6, rad + 1.5f, mid + d.axis * 6, rad + 1.3f, Part.paint, 0.9f, ink: sash); Disc(mid - d.axis * 1.2f, rad + 2.3f, mid + d.axis * 1.2f, rad + 2.3f, Part.paint, 0.6f, ink: cord);
                V3 up = V3.Mix(d.axis, d.dorsal, 0.25f).Unit; Bow(mid + d.dorsal * (rad + 4), left, up, d.dorsal, 1.45f * (1 - 0.25f * OnBack), Part.paint, sash, cord, wind, 1);
                // Wide sleeves
                if (!Style.Bird(s.animal)) foreach (float y in Sides)
                {
                    V3 a = pose.chest + new V3(0, y * 6, -3), p = y > 0 ? pose.fl : pose.fr, m = V3.Mix(a, p, 0.30f), e = V3.Mix(a, p, 0.72f) + new V3(-1.5f + Flutter(2, 9, y, wind) * 0.8f, 0, 0);
                    Disc(m, 7.6f, e, 10, Part.acc, 0.9f); Disc(V3.Mix(m, e, 0.9f), 9.9f, V3.Mix(m, e, 1.06f), 10.3f, Part.paint, 0.6f, ink: cream);
                }
                break;
            }
            case Accessory.ninja:
            {
                float red = Ink("E2394A"), deep = Ink("B3243A"); V3 c = d.Neck(0.30f), k = c - d.front * (r - 1);
                Ring(c, d.front, r + 0.4f, 4, Part.paint, 1, red); Ball(k + d.dorsal * 2, 4.4f, Part.paint, deep);
                foreach (float y in Sides) Strand(k + left * (y * 2) + d.dorsal * 2, Down * 5 + new V3(-6, y * 3, 0), new V3(-13, y * 2.4f, 3 + y), 3.2f, 1.8f, y * 1.9f, wind, Part.paint, 4, y > 0 ? red : deep);
                // A short sword across the back
                V3 way = (d.axis * (0.62f + 0.2f * tall) + d.dorsal * ((0.52f - 0.36f * tall) * (1 - OnBack)) - left * (0.42f + 0.16f * tall)).Unit, m = V3.Mix(pose.hip, pose.chest, 0.26f + 0.16f * tall) + d.dorsal * (d.hip + 5 - 3 * tall - 2.5f * OnBack), high = m + way * 9;
                Add(m - way * 16, 2.4f, high, 2.9f, Part.shine, 0, side: Ink("A8703F")); Disc(high, 5.4f, high + way * 1.9f, 5.4f, Part.gold, 0.6f); Add(high + way * 3, 2.4f, high + way * 12, 2.6f, Part.paint, 0, side: Ink("F1E6D2")); Ball(high + way * 13.5f, 2.9f, Part.gold);
                break;
            }
            case Accessory.angel:
                // The lower feathers are a little cooler and darker, or white ones would run together.
                V4 tint = Style.Vec(s.accessoryColor); float Shade(float k) => Ink(new V4(tint.x * (1 - 0.19f * k), tint.y * (1 - 0.115f * k), tint.z * (1 - 0.03f * k), 1));
                foreach (float y in Sides)
                {
                    var P = Wings(s, d, y, 2.2f, 10, 0.42f); V3 root = P(0, 0, 0), arm = P(2, 13, 19), hand = P(5, 27, 29); V3 Along(float t) => t < 0.45f ? V3.Mix(root, arm, t / 0.45f) : V3.Mix(arm, hand, (t - 0.45f) / 0.55f);
                    for (int i = 0; i < 6; i++) { float t = i / 5f; Add(Along(t), 4.2f, P(12 - 2 * t, 9 + 33 * t, -10 + 40 * t * t), 4.9f, Part.paint, 0, side: Shade(i % 2 == 0 ? 0.62f : 0.95f)); }
                    for (int i = 0; i < 4; i++) { float t = (i + 0.5f) / 4; Add(Along(t), 4.4f, P(6 - 2 * t, 9 + 23 * t, 2 + 23 * t), 5, Part.paint, 0, side: Shade(i % 2 == 0 ? 0.12f : 0.36f)); }
                    Add(root, 4.6f, arm, 5, Part.acc, 2); Add(arm, 5, hand, 4.8f, Part.acc, 2);
                }
                Disc(d.Neck(0.16f), r + 3, d.Neck(0.40f), r - 1, Part.acc, 1); Ball(d.Neck(0.16f) + d.front * (r + 3), 3, Part.gold);
                break;
            case Accessory.bat:
                foreach (float y in Sides)
                {
                    var P = Wings(s, d, y, 2.0f, 9, 0.42f); V3 root = P(0, 0, 0), arm = P(3, 11, 15), hand = P(5, 24, 33); float skin = Ink(s.accessoryColor, 1.28f), skin2 = Ink(s.accessoryColor, 1.18f);
                    V3[] tip = { P(13, 49, 30), P(16, 45, 10), P(16, 31, -4), P(14, 14, -8) };
                    // Skin between the fingers, which stick out of it
                    for (int i = 1; i < 4; i++) Add(hand, 3, V3.Mix(V3.Mix(tip[i - 1], tip[i], 0.5f), hand, 0.36f), 7.2f, Part.paint, 1.5f, side: i % 2 == 0 ? skin : skin2);
                    Add(arm, 5, V3.Mix(tip[2], tip[3], 0.5f) + (arm - tip[3]) * 0.35f, 6, Part.paint, 1.5f, side: skin);
                    foreach (var q in tip) Add(hand, 2.6f, q, 1.3f, Part.acc, 0.8f);
                    Add(root, 4, arm, 3.4f, Part.acc, 1); Add(arm, 3.4f, hand, 3, Part.acc, 1); Add(hand, 2.6f, P(3, 26, 41), 1, Part.gold, 0.5f);
                }
                // A collar that stands up, with a red stone
                Disc(d.Neck(0.14f), r - 0.4f, d.Neck(0.40f), r + 4, Part.acc, 0.8f); Ball(d.Neck(0.18f) + d.front * (r + 2.5f), 3.2f, Part.shine, Ink("E8354A"));
                break;
            case Accessory.fairy:
            {
                V4 pink = Style.Vec("FF9AE0"), own = Style.Vec(s.accessoryColor);
                foreach (float y in Sides)
                {
                    var P = Wings(s, d, y, 2.6f, 12, 0.40f);
                    foreach (bool top in new[] { true, false })
                    {
                        // Every wing is a drop of glass with a glowing rim. Its colour wanders between two.
                        float w = 0.5f + 0.5f * sin(time * 1.3f + (top ? 0 : 1.8f) + y * 0.6f); var m = new V4(own.x + (pink.x - own.x) * w, own.y + (pink.y - own.y) * w, own.z + (pink.z - own.z) * w, 1);
                        float ox = top ? 30 : 23, uz = top ? 27 : -5, rad = top ? 15.5f : 10.5f, len = hypot(ox, uz), ux = ox / len, uy = uz / len; int n = top ? 7 : 4;
                        Add(P(2, 2, 2), 2.5f, P(top ? 15 : 11, ox, uz), rad, Part.glass, 0, side: Ink(m)); V3 last = P(2, 2, top ? 5 : 0);
                        // Only the far end glows, or the light would fall on the face.
                        for (int j = 0; j <= n; j++)
                        {
                            float a = 1.75f - 3.5f * j / n, far = rad * (1 + (top ? 0.16f : 0) * max(0, 1 - 1.3f * abs(a - 0.55f))), c = cos(a) * far, e = sin(a) * far; V3 q = P(top ? 15 : 11, ox + ux * c - uy * e, uz + uy * c + ux * e); bool glow = top && j > 1 && j < n - 1;
                            Add(last, 1.4f, q, 1.4f, glow ? Part.neon : Part.paint, 0, side: glow ? acc : Ink(s.accessoryColor, 1.25f)); last = q;
                        }
                    }
                }
                break;
            }
        }
    }
}
