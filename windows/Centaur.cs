using System;
using System.Collections.Generic;
using static M;

/// Half horse, half person: four legs with hooves, and a torso with two arms where a horse has its neck.
/// The person is the body that everything else knows about, from the waist (hip) to the shoulders (chest), so clothes fit it.
/// The horse hangs on it: tailBase says where its rump is, seen from the waist.
sealed partial class Rig
{
    static readonly V3 Saddle = new V3(-1.5f, 0, -11), Lying = new V3(-9, 0, 0);        // from the waist to the breast of the horse
    static (Pose, float, float, float, float) AdaptCentaur(Pose p, float wind, float time)
    {
        Pose q = p; float back = clamp01(abs(p.rollX) / 2.8f), tuck = p.tuck;
        V3 rump = new V3(p.hip.x - 3, p.hip.y, 4 + 0.7f * p.hip.z), breast = new V3(p.chest.x * 0.85f, p.chest.y, 4 + 0.65f * p.chest.z), d = p.head - p.chest;
        // The person leans less than a cat's neck does. On the back it lies stretched out, or it would be under the ground.
        V3 up = V3.Mix(new V3(d.x * 0.5f, d.y * 0.8f, d.z * 0.8f + 9).Unit, new V3(1, 0, 0.06f), back).Unit;
        V3 waist = breast - V3.Mix(Saddle, Lying, back), chest = waist + up * 14.5f, head = chest + up * 23.5f;
        // Rolling: everything curls up around the middle.
        q.hip = V3.Mix(waist, new V3(3, 0, 23), tuck); q.chest = V3.Mix(chest, new V3(6, 0, 25), tuck); q.head = V3.Mix(head, p.head, tuck); q.tailBase = V3.Mix(rump, new V3(-9, 0, 20), tuck) - q.hip;
        q.hipR = 8.6f; q.chestR = 9.4f;
        // Hands take what a cat would hold up in its paws. On the ground, and while it runs, that is work for the hooves.
        float Reach(V3 paw) => smooth((paw.z - 13) / 10) * (1 - smooth((wind - 0.45f) / 0.2f)) * (1 - tuck) * (1 - back);
        return (q, 0, Reach(p.fl), Reach(p.fr), time);
    }
    V3 Breast => pose.hip + V3.Mix(Saddle, Lying, OnBack) * (1 - pose.tuck);
    V3 Rump => pose.hip + pose.tailBase;

    void CentaurTorso(Style s, float cr, float wind)
    {
        Add(pose.chest, cr * 0.8f, V3.Mix(pose.chest, pose.head, 0.6f), 7 * hs, Part.neck, 5);
        V3 a = Rump, b = Breast, along = (b - a).Unit; float r = 12.4f * s.chub * (1 + 0.18f * pose.tuck);
        Add(a, r * 1.04f, b, r * 0.97f, Part.tail, 5, (new V3(-along.z, 0, along.x) + new V3(0, 0, 0.001f)).Unit, 0, 0.3f);
    }

    void CentaurHead(Style s, float wind)
    {
        Fit fit = Style.Fits[s.hat]; bool covered = fit.covers, bare = s.hat == Hat.none; float e = s.ears, calm = 1 - pose.tuck;
        if (fit.ears == 0) return;                          // a helmet or a hood
        foreach (float y in Sides) Add(H(0, y * 17.5f, -2), 3.6f * e, H(-2, y * 20.5f, 0.5f), 4.4f * e, Part.ear, 1, F, side: y);
        // Hair: a cap around the back of the head, a fringe, two locks in front of the ears and a long mane behind.
        Add(H(-4.5f, 0, covered ? 2 : 3.6f), (covered ? 18.2f : 19.4f) * hs, H(-9, 0, -4), 14.5f * hs, Part.mane, 3, null, 0, 0.3f, 1);
        // Under a hat only the fringe that is painted on the forehead is left, or it would come through.
        if (!covered) foreach (var (y, tip, high, big) in new[] { (-4f, -9.5f, 11.5f, 5.6f), (3f, 1.5f, 12f, 6f), (9f, 13f, 9.5f, 5.6f) })
            Add(H(6 - abs(y) * 0.2f, y, 19), big * hs, H(18 - abs(tip) * 0.3f, tip, high), 2.4f * hs, Part.mane, 1, null, 0.1f, 0.7f, big > 5.8f ? 1.05f : 1);
        if (bare)       // a lock that never lies down
        {
            V3 a = H(-2, 0, 21), b = H(-1 - 2 * wind, 2.5f, 27), c = H(4 - 7 * wind, 5 + 0.6f * sin(time * 2.1f), 29); Add(a, 2.6f * hs, b, 2 * hs, Part.mane, 1.5f, null, 0.1f, 0.5f, 1); Add(b, 2 * hs, c, 1 * hs, Part.mane, 0.5f, null, 0.5f, 0.9f, 1);
        }
        foreach (float y in Sides) Add(H(1, y * 16.5f, 6), 4.2f * hs, H(3 - 3 * wind, y * 18.6f, -10), 1.8f * hs, Part.mane, 1, null, 0.1f, 0.7f, 1);
        for (int j = -1; j <= 1; j++)
        {
            float f = sin(time * (2.3f + 0.4f * j) + j * 1.7f) * (0.8f + 1.4f * wind), light = j == 0 ? 1 : 0.94f;
            V3 a = H(-14, j * 6.5f, -5), b = a + V3.Mix(new V3(-2, j * 2.5f, -11), new V3(-11, j * 3, -3 + f), wind * 0.8f) * calm, c = b + V3.Mix(new V3(-1.5f, j * 1.5f + f, -10), new V3(-11, j * 2, -1 - f), wind * 0.8f) * calm;
            Add(a, 7 * hs, b, 6 * hs, Part.mane, 3, null, 0, 0.5f, light); Add(b, 6 * hs, c, 2.2f * hs, Part.mane, 2, null, 0.5f, 1, light);
        }
        if (!bare) return;
        // A laurel wreath, open above the forehead.
        float leaf = Ink("7DBB55"), dark = Ink("5B9A45");
        foreach (float y in Sides) for (int i = 0; i < 5; i++)
        {
            float a = 0.42f + i * 0.47f, r = i == 0 ? 20.2f : 19.6f; V3 q = H(-3 + r * cos(a), y * r * sin(a), 11.5f - 1.1f * i), n = H(-3 + (r + 1.6f) * cos(a - 0.36f), y * (r + 1.6f) * sin(a - 0.36f), 16.5f - 1.1f * i);
            Add(q, 2.9f * hs, n, 1 * hs, Part.paint, 0.5f, side: i % 2 == 0 ? leaf : dark);
        }
    }

    void Hoof(V3 root, V3 foot, bool front, float fat)
    {
        V3 knee = V3.Mix(root, foot, 0.5f) + new V3(front ? 1.5f : 2.5f, 0, 0), ankle = foot + new V3(-0.6f, 0, 4.5f);
        Add(root, (front ? 6.8f : 9) * fat, knee, 5.2f, Part.hindleg, 5, t1: 0.5f); Add(knee, 5.2f, ankle, 5, Part.hindlow, 2, t0: 0.5f);
        Add(foot + new V3(0.4f, 0, 0.6f), 4.9f, foot + new V3(1.8f, 0, -0.8f), 5.5f, Part.paw, 0.5f, t0: 0.6f);
        o.bones.Add(new[] { Flat(root), Flat(knee), Flat(foot) });
    }
    void CentaurLimbs(Style s, float wind)
    {
        V3 b = Breast, r = Rump, ax = (pose.chest - pose.hip).Unit; float fat = 0.5f + 0.5f * s.chub, still = (1 - OnBack) * (1 - pose.tuck);
        foreach (float y in Sides)
        {
            V3 paw = y > 0 ? pose.fl : pose.fr; float reach = y > 0 ? reachL : reachR;
            Hoof(b + new V3(0.5f, y * 6, -3), V3.Mix(paw, new V3(b.x + 4, y * 7, max(5 - pose.lift * 0.35f, b.z - 22)), reach), true, fat); Hoof(r + new V3(-1, y * 6.5f, -2), y > 0 ? pose.hl : pose.hr, false, fat);

            // Arms swing against the legs.
            V3 sh = pose.chest + new V3(0, y * 8.6f, 0) + ax * 0.5f; float swing = clamp((paw.x - 13) * -0.35f, -6, 6) * still, lift = 3 * wind * still;
            V3 hang = V3.Mix(sh - ax * (11.5f - lift) + new V3(4 + swing + 2 * wind, y * 6.5f, 0.6f * sin(time * 2.4f)), pose.hip + new V3(6, y * 4, 3), pose.tuck), way = paw + new V3(0, 0, 3) - sh;
            V3 hand = V3.Mix(hang, sh + way * min(1, 30 / max(way.Length, 1)), reach), elbow = V3.Mix(sh, hand, 0.5f) + new V3(-2.5f, y * 2.5f, -1) * (1 - 0.4f * reach);
            Add(sh, 4.6f, elbow, 3.9f, Part.foreleg, 2, t1: 0.5f); Add(elbow, 3.9f, hand, 3.5f, Part.forelow, 1.5f, t0: 0.5f, t1: 0.84f); Add(hand, 4.1f, hand + (hand - elbow).Unit * 1.5f, 3.9f, Part.forelow, 1, t0: 0.9f);
            o.bones.Add(new[] { Flat(sh), Flat(elbow), Flat(hand) });
            if (y > 0) Bow(hand, still * (1 - reach) * (1 - clamp01(1.6f * max(rideK, toyK))));
        }
    }
    /// A small bow in the left hand. `k` 0 is put away. Always the same number of bones, so nothing else changes its place.
    void Bow(V3 hand, float k)
    {
        k = max(k, 0.02f); float wood = Ink("F0BC4E"), grip = Ink("B5473A"); V3 At(float a) => hand + new V3(8 * (1 - a * a) - 4.5f + 2.5f * a, 3 + 2 * a, 18 * a) * k; float Thick(int n) => (1.1f + 1 - abs(n / 3f - 1)) * k; V3 last = At(-1);
        Add(last, 0.6f * k, At(1), 0.6f * k, Part.paint, 0, side: Ink("FFF6E2"));
        for (int i = 1; i <= 6; i++) { V3 q = At(-1 + i / 3f); Add(last, Thick(i - 1), q, Thick(i), Part.paint, 0.5f, side: i == 3 || i == 4 ? grip : wood); last = q; }
    }

    void CentaurTail(Style s, float hr, float wind, List<V2> line)
    {
        V3 root = Rump + new V3(-10.5f, 0, 5) * (s.chub * (1 - 0.3f * pose.tuck)); const int n = 6; float run = wind * (1 - OnBack);
        for (int j = -1; j <= 1; j++)
        {
            float len = (j == 0 ? 46 : 38) * s.tail * (1 - 0.6f * pose.tuck) / n, el = 0.35f + 0.25f * (pose.tailUp - 0.98f) + 0.12f * run - 0.08f * abs(j), sd = j * 0.16f + pose.tailSide * 0.45f; V3 p = root;
            float R(float t) => (3.2f + 3.4f * sin(PI * min(1, 0.1f + t * 0.8f)) - 2.6f * t) * (0.75f + 0.25f * s.fluff);
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n; V3 q = p + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * len; q.z = Above(q.z, R(t1) + 0.5f);
                Add(p, R(t0), q, R(t1), Part.tail, i == 0 ? 4 : 1.5f, null, 0.4f + 0.6f * t0, 0.4f + 0.6f * t1); p = q; if (j == 0) line.Add(Flat(q));
                el -= (0.62f - 0.42f * run) * (1 - 0.45f * t1) - 0.05f * sin(time * 2.2f - t1 * 3 + j) - 0.09f * run * sin(time * 7.2f - t1 * 4 + j); sd += pose.tailSideCurl * 0.25f + 0.05f * sin(time * 1.7f - t1 * 3 + j * 2);
            }
        }
    }
}
