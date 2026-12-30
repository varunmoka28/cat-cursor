using System;
using System.Collections.Generic;
using static M;

/// The birds and dragons. They use the same moves as the cat: the pose is changed to suit two legs or wings, then built from other bones.
sealed partial class Rig
{
    float time;
    float go;           // 0 on the ground, 1 at full speed: a penguin slides on its belly, the others fly
    float reachL, reachR;   // how far a flipper or wing is stretched out to the pointer

    /// Only depends on numbers that change smoothly, so the character never jumps from one posture to the other.
    static (Pose, float, float, float, float) Adapt(Pose p, Animal a, float wind, float time, Dish dish = Dish.burger)
    {
        if (a == Animal.duck) return AdaptDuck(p, wind, time); if (a == Animal.centaur) return AdaptCentaur(p, wind, time); if (a == Animal.food) return AdaptFood(p, wind, time, dish);
        if (!Style.Bird(a) && !Style.Drake(a)) return (p, 0, 0, 0, time);
        float upright = smooth((p.chest.z - 15) / 6) * (1 - p.tuck) * (1 - clamp01(abs(p.rollX) / 2)), go = smooth((wind - 0.5f) / 0.4f) * upright;
        if (Style.Drake(a)) { p.lift = p.lift * (1 - 0.6f * go) + go * (15 + 3 * sin(time * (a == Animal.dragon ? 11 : 6) - 1)); return (p, go, 0, 0, time); }

        bool penguin = a == Animal.penguin; Pose q = p;
        float Reach(V3 paw) => smooth(max((paw.x - 21) / 10, (paw.z - 13) / 16)) * upright * (1 - smooth((wind - 0.45f) / 0.2f));      // never while running
        float rl = Reach(p.fl), rr = Reach(p.fr), lean = max(rl, rr), sag = 0.5f * (p.hip.z - 33);
        // Standing: the body is turned up, and what the cat does with it is kept, but smaller. Walking sways from side to side.
        V3 hip = penguin ? new V3(-4, 0, 19) : new V3(-9, 0, 25), chest = penguin ? new V3(1, 0, 38) : new V3(5, 0, 37), head = penguin ? new V3(5, 0, 61) : new V3(12, 0, 60);
        hip += new V3(0.35f * (p.hip.x + 17), p.hip.y, sag); hip.z = max(hip.z, 16);
        chest += new V3(0.5f * (p.chest.x - 11) + 7 * lean, 3 * p.hip.y, 0.75f * (p.chest.z - 34) + sag - 8 * lean);
        head += new V3(0.6f * (p.head.x - 23) + 9 * lean, p.head.y + 4 * p.hip.y, 0.75f * (p.head.z - 58) + sag - 10 * lean);
        V3 Foot(V3 f) => new V3((penguin ? 2 : 0) + 0.6f * (f.x + 20), f.y * 0.95f, 3.4f + 0.8f * (f.z - 5));
        V3 hl = Foot(p.hl), hr = Foot(p.hr);
        // At full speed
        float bob = p.chest.z - 30;
        V3 T(V3 stand, V3 fast) => V3.Mix(stand, fast, go);
        if (penguin) { hip = T(hip, new V3(-16, 0, 14.5f)); chest = T(chest, new V3(9, 0, 14 + bob * 0.3f)); head = T(head, new V3(27, 0, 27 + bob * 0.5f)); hl = T(hl, new V3(-36, 7, 9 - bob)); hr = T(hr, new V3(-36, -7, 9 + bob)); q.lift = p.lift * (1 - 0.8f * go); }
        else { hip = T(hip, new V3(-14, 0, 35)); chest = T(chest, new V3(9, 0, 40)); head = T(head, new V3(25, 0, 55)); hl = T(hl, new V3(-31, 5, 27 - bob)); hr = T(hr, new V3(-31, -5, 27 + bob)); q.lift = p.lift * (1 - go) + go * (16 + 4 * sin(time * 11 - 1.2f)); }
        q.hip = V3.Mix(p.hip, hip, upright); q.chest = V3.Mix(p.chest, chest, upright); q.head = V3.Mix(p.head, head, upright); q.hl = V3.Mix(p.hl, hl, upright); q.hr = V3.Mix(p.hr, hr, upright);
        q.hipR = p.hipR * (penguin ? 1.14f : 0.95f); if (penguin) q.headRoll += 0.05f * p.hip.y;
        return (q, go, rl, rr, time);
    }
    Rig((Pose p, float go, float rl, float rr, float time) a, float heading) : this(a.p, heading) { go = a.go; reachL = a.rl; reachR = a.rr; time = a.time; }

    static readonly float[] Sides = { 1, -1 };
    float OnBack => clamp01(abs(pose.rollX) / 2.8f);      // 1 when it lies on its back: long parts are pulled in, or they would leave the picture
    /// Keeps a part above the ground. Fades out while the body turns over, because then the ground is somewhere else.
    float Above(float z, float ground) => z + max(0, ground - z) * (1 - clamp01((abs(pose.rollX) + abs(pose.rollY)) * 1.2f));
    /// A wave that gets quicker at full speed. Two waves are mixed, because a changing speed times a growing clock would make it jump.
    float Wave(float slow, float fast, float shift) => sin(time * slow + shift) * (1 - go) + sin(time * fast + shift) * go;
    static V3 Mix3(V3 a, V3 b, float t, V3 c, float u) => V3.Mix(V3.Mix(a, b, t), c, u);

    // ---- birds

    void BirdHead(Style s)
    {
        float m = pose.mouth, e = s.ears, back = pose.earBack; bool phoenix = s.animal == Animal.phoenix;
        // The beak opens to talk, instead of a painted mouth.
        if (phoenix)
        {
            Add(H(14, 0, -3), 5.4f * hs, H(23, 0, -5 + m), 3.4f * hs, Part.horn, 1); Add(H(23, 0, -5 + m), 3.4f * hs, H(25.5f, 0, -10 + m), 1.3f * hs, Part.horn, 1);
            Add(H(13, 0, -8 - 2 * m), 3.6f * hs, H(20, 0, -9.5f - 7 * m), 1.7f * hs, Part.horn, 1, side: 1);
            if (Style.Covers(s.hat)) return;
            for (int j = -1; j <= 1; j++)
            {
                float tall = (j == 0 ? 25 : 18) * e * (1 - pose.tuck * 0.5f) * (1 - 0.4f * OnBack), away = j * (3 + 5 * e), b = (6 + 9 * back + 8 * go) * (j == 0 ? 1 : 1.2f);
                V3 r = H(-1 - abs(j) * 2, j * 3, 15), k = H(-3 - b * 0.4f, j * 3 + away * 0.6f, 14 + tall * 0.62f), tip = H(-5 - b * 1.7f, j * 3 + away * 1.2f, 14 + tall * (1 - 0.35f * back));
                Add(r, 4.2f, k, 2.6f, Part.crest, 3, t1: 0.55f); Add(k, 2.6f, tip, 3.8f, Part.crest, 1, t0: 0.55f);
            }
        }
        else
        {
            Add(H(14, 0, -4), 5.6f * hs, H(24.5f, 0, -6.5f + m), 2.2f * hs, Part.horn, 1);
            Add(H(13, 0, -8 - 2 * m), 4 * hs, H(20.5f, 0, -8.5f - 8 * m), 1.8f * hs, Part.horn, 1, side: 1);
        }
    }

    void BirdLimbs(Style s, V3 axis, V3 dorsal, float cr, float wind)
    {
        bool penguin = s.animal == Animal.penguin;
        foreach (float y in Sides)
        {
            // A short leg with three toes. On its back the feet stay close to the body.
            V3 root = pose.hip + new V3(1, y * 7, -7) * (1 - 0.6f * go), foot = y > 0 ? pose.hl : pose.hr, way = foot - root; if (way.Length > 24) foot = root + way.Unit * 24;
            var toe = V3.Mix(new V3(1, 0, 0), new V3(-1, 0, -0.2f), go);
            Add(root, penguin ? 7 : 6, V3.Mix(root, foot, 0.55f), penguin ? 5 : 3, Part.hindleg, 3, t1: 0.5f); Add(V3.Mix(root, foot, 0.55f), penguin ? 5 : 3, foot, penguin ? 4 : 2.4f, Part.hindlow, 1, t0: 0.5f);
            for (int i = -1; i <= 1; i++) Add(foot, penguin ? 3.6f : 2.3f, foot + (toe * (i == 0 ? 8 : 6.5f) + new V3(0, i * 4.6f, 0)) * (penguin ? 1 : 0.95f), penguin ? 3 : 1.8f, Part.paw, 1);
            o.bones.Add(new[] { Flat(root), Flat(foot), Flat(foot + toe * 8) });

            var paw = y > 0 ? pose.fl : pose.fr; float reach = y > 0 ? reachL : reachR, swing = 0.35f * (paw.x - 13) * (1 - go);
            if (penguin)
            {
                // Flippers hang at the sides, stick out when it hurries and stretch out to tap.
                V3 a = pose.chest + axis * 1 + new V3(0, y * cr * 0.78f, 0), hang = a - axis * (21 - 5 * pose.tuck) + dorsal * 2 + new V3(swing, y * (7 + 7 * clamp01(wind * 2) - 6 * pose.tuck), 0);
                hang = V3.Mix(hang, a - axis * 13 + new V3(0, y * (17 + 2 * sin(time * 9 + y)), 0), go); hang.z = Above(hang.z, 5);
                var tip = V3.Mix(hang, paw, reach); var mid = V3.Mix(a, tip, 0.5f) + new V3(0, y * (3 + 3 * reach), 0);
                Add(a, 5.4f, mid, 5.6f, Part.foreleg, 3, t1: 0.5f); Add(mid, 5.6f, tip, 3.4f, Part.forelow, 2, t0: 0.5f);
                o.bones.Add(new[] { Flat(a), Flat(mid), Flat(tip) });
            }
            else
            {
                float open = max(smooth((wind - 0.5f) / 0.4f) * (1 - OnBack), max(0.75f * smooth(pose.mouth), 0.6f * clamp01(abs(pose.rollX) / 2))) * (1 - pose.tuck);
                Wing(pose.chest + dorsal * 3 + new V3(0, y * cr * 0.72f, 0), y, axis, dorsal, open, sin(time * 11), paw, reach);
            }
        }
    }

    /// An arm of two bones and a row of feathers. `open` goes from folded along the back to spread out.
    void Wing(V3 root, float y, V3 axis, V3 dorsal, float open, float flap, V3 paw, float reach)
    {
        V3 outw = new V3(0, y, 0), up = new V3(0, 0, 1), fwd = new V3(1, 0, 0);
        V3 elbow = Mix3(root - axis * 5 + outw * 3.5f, root + outw * 15 + up * (9 + 8 * flap) + fwd * 3, open, V3.Mix(root, paw, 0.5f) + outw * 5, reach);
        V3 hand = Mix3(root - axis * 11 + outw * 3 - dorsal * 1, root + outw * 31 + up * (13 + 19 * flap), open, paw, reach);
        const int n = 6;
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f); V3 from = t < 0.45f ? V3.Mix(root, elbow, t / 0.45f) : V3.Mix(elbow, hand, (t - 0.45f) / 0.55f);
            V3 fold = root - axis * (15 + 3.4f * i) + dorsal * (2.4f * i - 7) + outw * (3.4f - 0.7f * i);
            V3 wide = from + fwd * (-23 + 14 * t * t) + outw * (3 + 15 * t * t) + up * ((flap * 7 + 2) * t - 3);
            V3 tip = Mix3(fold, wide, open, from - fwd * 11 + up * 5 + outw * 2, reach);
            Add(from, 4.6f, tip, 3, Part.wing, 0.8f, t0: 0.3f, side: i % 2 == 0 ? 1 : 0.93f);
        }
        Add(root, 4.8f, elbow, 4.2f, Part.wing, 2, t1: 0.1f, side: 1); Add(elbow, 4.2f, hand, 3.8f, Part.wing, 2, t1: 0.1f, side: 1);
        o.bones.Add(new[] { Flat(root), Flat(elbow), Flat(hand) });
    }

    /// A bat's wing: an arm, and five fingers that fan out from its hand with skin between them. `size` 0 is folded away.
    void SkinWing(V3 root, float y, float size, float flap)
    {
        V3 At(float back, float side, float height) => new V3(-back, side * y, height) * size;
        // At rest the wings stand up behind the shoulders. In flight they lie flat and beat.
        V3 hand = root + V3.Mix(At(3, 15, 25), At(-3, 33, 12 + 19 * flap), go), elbow = root + V3.Mix(At(9, 8, 10), At(0, 16, 9 + 8 * flap), go);
        Add(root, 4.6f, elbow, 3.8f, Part.wing, 2, t1: 0.1f, side: 1); V3 last = elbow;
        for (int i = 0; i < 5; i++)
        {
            float t = i / 4f, a = 0.55f - 1.75f * t, b = 0.2f + 1.65f * t, len = 27 - 14 * (t - 0.45f) * (t - 0.45f);
            last = hand + V3.Mix(At(cos(a) * len, 5 - 9 * t, sin(a) * len), At(sin(b) * len, cos(b) * len, (flap * 8 + 1) * cos(b) - 2), go);
            Add(hand, 2.6f, last, 4.9f * (0.5f + 0.5f * size), Part.wing, 2, t0: 0.3f, side: i % 2 == 0 ? 1 : 0.92f);
        }
        Add(elbow, 3.6f, V3.Mix(last, elbow + At(21, 3, -2), go), 4.4f + 1.6f * go, Part.wing, 2, t0: 0.3f, side: 0.92f); Add(elbow, 3.8f, hand, 2.8f, Part.wing, 1, t1: 0.1f, side: 1);
        o.bones.Add(new[] { Flat(root), Flat(elbow), Flat(hand) });
    }

    void BirdTail(Style s, V3 axis, V3 dorsal, float hr, List<V2> line)
    {
        float flat = clamp01(dorsal.z);
        if (s.animal == Animal.penguin)
        {
            V3 a = pose.hip - axis * (4 + (hr - 6) * flat) + dorsal * (hr * 0.75f * (1 - flat)), b = a - axis * (7 + 4 * flat) + dorsal * (9 * (1 - flat)); b.z = Above(b.z, 4);
            Add(a, 6.5f * s.tail, b, 2.4f * s.tail, Part.tail, 4); line.Add(Flat(b)); return;
        }
        // Five plumes. They trail over the ground, and stream behind in flight.
        V3 root = pose.hip - axis * (hr * 0.7f) + dorsal * (hr * 0.25f);
        for (int j = -2; j <= 2; j++)
        {
            int n = 6 - Math.Abs(j) / 2; float len = (j == 0 ? 62 : abs(j) == 1 ? 54 : 38) * s.tail * (1 - 0.6f * pose.tuck) * (1 - 0.15f * OnBack) / n;
            float el = -0.75f + 0.75f * go + 0.25f * (pose.tailUp - 0.98f) + 0.1f * abs(j), sd = j * (0.3f - 0.1f * go) + pose.tailSide * 0.5f; var p = root + new V3(0, j * 2.2f, 0);
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n; var q = p + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * len; q.z = Above(q.z, 4.5f + 1.2f * (2 - abs(j)));
                float R(float t) => (3.4f + 1.6f * t) * (0.6f + 0.4f * s.fluff) + (t == 1 ? 1.6f : 0);
                Add(p, R(t0), q, R(t1), Part.tail, i == 0 ? 4 : 0.8f, null, t0, t1); p = q; if (j == 0) line.Add(Flat(q));
                el += (0.1f + 0.42f * t1) * (1 - 0.7f * go) + pose.tailCurl * 0.2f + 0.1f * Wave(2.2f, 7.2f, j - t1 * 4); sd += (pose.tailSideCurl * 0.3f + 0.07f * j) * (1 - go) + 0.05f * sin(time * 1.7f - t1 * 3 + j * 2);
            }
        }
    }

    // ---- dragons

    void DragonHead(Style s)
    {
        float e = s.ears * (1 - 0.35f * OnBack), back = pose.earBack, m = pose.mouth; bool east = s.animal == Animal.loong, hat = Style.Covers(s.hat);
        Add(H(7, 0, -6), 11 * hs, H(19, 0, -6), 8.2f * hs, Part.muzzle, 5, U);
        foreach (float y in Sides)
        {
            Add(H(-3, y * 14, 5), 6.6f, H(-9 - 6 * back, y * 27, 13 - 9 * back), 2.6f, Part.ear, 3, F, side: y);
            if (!hat)
            {
                // Horns that sweep back, or antlers
                V3 a = H(-4, y * 8, 14), b = H(-8, y * 12, 15 + 9 * e), c = H(-16, y * (east ? 17 : 14), 16 + 17 * e);
                Add(a, 4, b, 3, Part.horn, 1, t1: 0.5f); Add(b, 3, c, 1.5f, Part.horn, 0.5f, t0: 0.5f);
                if (east) Add(b, 2.6f, H(-3, y * 16, 16 + 17 * e), 1.4f, Part.horn, 0.5f, t0: 0.5f);
            }
            if (!east) continue;
            // Long whiskers that float along, and a mane
            V3 p = H(20, y * 6, -8); float w = sin(time * 3 + y) * 2;
            foreach (var (q, r) in new[] { (H(22, y * 11, -6.5f + w * 0.5f), 1.4f), (H(20 - 3 * go, y * 17, -7 + w), 1.3f), (H(16 - 8 * go, y * 22, -10.5f + w * 0.5f), 1.1f), (H(12 - 13 * go, y * 25, -16 - w), 0.9f) }) { Add(p, r + 0.1f, q, r, Part.crest, 0.5f); p = q; }
            Add(H(-8, y * 12, 0), 6, H(-19, y * 20, -4 + w * 0.5f), 2.4f, Part.crest, 2); Add(H(-6, y * 12, -8), 6, H(-14, y * 21, -15 + w * 0.5f), 2.2f, Part.crest, 2);
        }
        if (east) { Add(H(15, 0, -13 - 5 * m), 3.4f, H(15, 0, -22 - 5 * m), 1.4f, Part.crest, 1); Add(H(-11, 0, 9), 7, H(-24, 0, 14), 2.6f, Part.crest, 2); }
        if (!hat) Add(H(-7, 0, 14), 4.5f, H(-13, 0, 24), 1.5f, Part.crest, 1);
        Add(H(-14, 0, 6), 4.5f, H(-22, 0, 12), 1.5f, Part.crest, 1);
    }

    void DragonBack(Style s, V3 axis, V3 dorsal, float hr, float cr, List<V2> line)
    {
        bool east = s.animal == Animal.loong;
        for (int i = 0; i < 4; i++) { float t = i / 3f; var a = V3.Mix(pose.chest, pose.hip, t) + dorsal * (cr + (hr - cr) * t - 2); if (s.accessory != Accessory.cape) Add(a, 4, a + dorsal * 7.5f - axis * 4, 1.3f, Part.crest, 1); }
        if (!east)
        {
            float size = (0.92f + 0.08f * go + 0.03f * (1 - go) * sin(time * 2.2f)) * (1 - 0.75f * pose.tuck) * (1 - 0.3f * clamp01((24 - pose.chest.z) / 10)) * (1 - 0.25f * OnBack);
            foreach (float y in Sides) SkinWing(pose.chest - axis * 10 + dorsal * (cr * 0.75f) + new V3(0, y * 6, 0), y, size, sin(time * 11));
        }
        // A strong tail that ends in a spade, or in a flame for the eastern one
        var p = pose.hip + pose.tailBase * 0.6f; float el = pose.tailUp * (east ? 0.8f : 0.45f) - 0.25f, sd = pose.tailSide; int n = east ? 14 : 11; float seg = (east ? 82 - 16 * OnBack : 60 - 6 * OnBack) * (east && s.tail > 1 ? 1 + (s.tail - 1) * 0.3f : s.tail) * (1 - pose.tuck * 0.55f) / n;     // the eastern one's is as long as the picture allows
        float R(float t) => (east ? 10.5f - 6.5f * t : 10 - 6.8f * t) * (0.75f + 0.25f * s.fluff);
        V3 d = default, over = dorsal;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1f) / n, w = i / (n - 1f), share = 7f / n * (0.55f + 0.9f * w);
            d = new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)); over = new V3(sin(el) * cos(sd), -sin(el) * sin(sd), cos(el)); var q = p + d * seg; q.z = Above(q.z, R(t1) + 0.5f);
            Add(p, R(t0), q, R(t1), Part.tail, i == 0 ? 7 : 1.5f, over, t0, t1);
            if (i % 2 == 1 && i < n - 1) { var a = q + over * (R(t1) - 1.5f); Add(a, 3.4f - 1.4f * t1, a + over * (6.5f - 2.5f * t1) + d * 3, 1, Part.crest, 1); }
            p = q; line.Add(Flat(q));
            el += (pose.tailCurl * 1.16f + (east ? 0.35f * cos(w * 7 + time * 0.8f) : 0.05f)) * share; sd += (pose.tailSideCurl + (pose.tailWave + (east ? 0.12f + 0.25f * go : 0)) * Wave(3.2f, 7.2f, w * -3.4f)) * share;
        }
        V3 wide = V3.Cross(d, over);
        foreach (float y in Sides) Add(p, 3.4f, p + d * (east ? 10 : 3) + wide * (y * (east ? 5 : 7)) + over * (east ? 3 * y : 0), 1.6f, Part.crest, 1);
        Add(p, 4, p + d * (east ? 16 : 13), 1.2f, Part.crest, 1);
    }
}
