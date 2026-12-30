using System;
using System.Collections.Generic;
using static M;

/// Duck, pig, mouse and goat. The duck stands on two legs like the other birds; the others are built like the cat, with a snout, ears and a tail of their own.
sealed partial class Rig
{
    // ---- duck

    /// Plump and upright. At full speed it leans forward, runs with quick little steps and beats its wings.
    static (Pose, float, float, float, float) AdaptDuck(Pose p, float wind, float time)
    {
        float upright = smooth((p.chest.z - 15) / 6) * (1 - p.tuck) * (1 - clamp01(abs(p.rollX) / 2)), go = smooth((wind - 0.5f) / 0.4f) * upright; Pose q = p;
        float Reach(V3 paw) => smooth(max((paw.x - 21) / 10, (paw.z - 13) / 16)) * upright * (1 - smooth((wind - 0.45f) / 0.2f));      // never while running
        float rl = Reach(p.fl), rr = Reach(p.fr), lean = max(rl, rr), sag = 0.45f * (p.hip.z - 33), step = time * 15, sway = sin(step);
        V3 hip = new V3(-6 + 0.35f * (p.hip.x + 17), p.hip.y, max(20 + sag, 16)), chest = new V3(3 + 0.5f * (p.chest.x - 11) + 6 * lean, 2.6f * p.hip.y, 32 + 0.7f * (p.chest.z - 34) + sag - 7 * lean);
        V3 head = new V3(9 + 0.6f * (p.head.x - 23) + 9 * lean, p.head.y + 3.4f * p.hip.y, 55 + 0.75f * (p.head.z - 58) + sag - 10 * lean);
        V3 Foot(V3 f) => new V3(1 + 0.6f * (f.x + 20), f.y * 0.9f, 3.2f + 0.8f * (f.z - 5));
        V3 Run(float y) => new V3(-1 + 13 * y * sin(step), 6.5f * y, 3.2f + 8 * max(0, y * cos(step)));
        V3 T(V3 stand, V3 fast) => V3.Mix(stand, fast, go);
        hip = T(hip, new V3(-9, 1.5f * sway, 21)); chest = T(chest, new V3(6, 2.4f * sway, 30 + 0.8f * sin(step * 2))); head = T(head, new V3(17, 3 * sway, 51 + 1.2f * sin(step * 2 - 0.6f)));
        V3 hl = T(Foot(p.hl), Run(1)), hr = T(Foot(p.hr), Run(-1)); q.lift = p.lift * (1 - go) + go * (2 + sin(step * 2));
        q.hip = V3.Mix(p.hip, hip, upright); q.chest = V3.Mix(p.chest, chest, upright); q.head = V3.Mix(p.head, head, upright); q.hl = V3.Mix(p.hl, hl, upright); q.hr = V3.Mix(p.hr, hr, upright);
        q.hipR = p.hipR * 1.14f; q.headRoll += 0.05f * p.hip.y * upright - 0.07f * sway * go;
        return (q, go, rl, rr, time);
    }

    const float Crisp = 0.3f;
    void DuckHead(Style s)
    {
        // A broad, flat bill that opens to talk. Its plates have sharp rims, because a rounded rim has no depth of its own and tears where it meets the face.
        float m = pose.mouth; V3 low = (U + F * (0.5f * m)).Unit, at = H(18, 0, -7.6f - 4.6f * m);
        Disc(at - low * (2.2f * hs), 5.6f * hs, at + low * (1.2f * hs), 7.8f * hs, Part.horn, Crisp, ink: 1);
        Disc(H(18.6f, 0, -6.4f + m), 9.4f * hs, H(17.4f, 0, -1.2f + m), 6 * hs, Part.horn, Crisp);
        Add(H(9 + 7.4f * m, 2.4f * m, -8 - m), (1 + 3.2f * m) * hs, H(9 + 7.4f * m, -2.4f * m, -8 - m), (1 + 3.2f * m) * hs, Part.paint, 0, side: Ink("B0342F"));      // inside of the bill, deep in the head while it is closed
        if (Style.Covers(s.hat)) return;
        // Three little feathers that won't lie down
        float ink = Ink(s.fur), w = sin(time * 2.3f) * 0.8f, back = 4 * pose.earBack + 6 * go;
        for (int j = -1; j <= 1; j++)
        {
            float tall = (j == 0 ? 11 : 7.5f) * (1 - 0.5f * pose.tuck); V3 a = H(-2 - abs(j) * 2, j * 2, 17), b = H(-4 - back * 0.4f, j * 3.4f, 18 + tall * 0.6f), c = H(-8 - back + w, j * 5.6f, 18 + tall);
            Add(a, 3.4f, b, 2.6f, Part.paint, 2, side: ink); Add(b, 2.6f, c, 1.5f, Part.paint, 1, side: ink);
        }
    }

    void DuckLimbs(Style s, V3 axis, V3 dorsal, float cr, float wind)
    {
        foreach (float y in Sides)
        {
            // A short leg and a webbed foot
            V3 root = pose.hip + new V3(2, y * 7, -7), foot = y > 0 ? pose.hl : pose.hr, way = foot - root; if (way.Length > 24) foot = root + way.Unit * 24;
            V3 mid = V3.Mix(root, foot, 0.5f); Add(root, 6.4f, mid, 3.4f, Part.hindleg, 3, t1: 0.5f); Add(mid, 3.2f, foot, 2.7f, Part.hindlow, 1, t0: 0.5f);
            float droop = clamp01((foot.z - 5) / 9); V3 f = new V3(1, 0, -0.7f * droop); V3 Toe(int i) => foot + f * (i == 0 ? 9 : 7.6f) + new V3(0, i * 5, 0);
            for (int i = -1; i <= 1; i++) Add(foot, 3, Toe(i), 2.2f, Part.paw, 1);
            Add(V3.Mix(foot, Toe(1), 0.72f), 2, V3.Mix(foot, Toe(-1), 0.72f), 2, Part.paw, 1);
            o.bones.Add(new[] { Flat(root), Flat(foot), Flat(Toe(0)) });

            // Small wings: folded along the body, out and beating when it runs, and stretched out to tap
            var paw = y > 0 ? pose.fl : pose.fr; float reach = y > 0 ? reachL : reachR, joy = max(go, max(0.55f * smooth(pose.mouth), 0.5f * clamp01(abs(pose.rollX) / 2))) * (1 - pose.tuck), beat = sin(time * 24), swing = 0.3f * (paw.x - 13) * (1 - go);
            V3 a = pose.chest - axis * 1 + new V3(0, y * cr * 0.86f, 0), rest = a - axis * (17 - 5 * pose.tuck) + dorsal * 5 + new V3(swing, y * (3 + 5 * clamp01(wind * 2) * (1 - go)), 0), open = a - axis * 6 + dorsal * 5 + new V3(0, y * 17, 5 + 9 * beat * max(go, 0.4f));
            var tip = Mix3(rest, open, joy, paw, reach); tip.z = Above(tip.z, 5); var bend = V3.Mix(a, tip, 0.5f) + new V3(0, y * (2 + 2 * reach), 1.5f * joy);
            Add(a, 6.8f, tip, 2.8f, Part.forelow, 2, t0: 0.3f);
            o.bones.Add(new[] { Flat(a), Flat(bend), Flat(tip) });
        }
    }

    void DuckTail(Style s, V3 axis, V3 dorsal, float hr, List<V2> line)
    {
        // Turned up, and it wags
        float wag = (3 * sin(time * 5) + 4 * pose.tailSide) * (1 - go) + 3 * sin(time * 15) * go, k = s.tail * (1 - 0.5f * pose.tuck); V3 a = pose.hip - axis * (hr * 0.35f) + dorsal * (hr * 0.62f), b = a + (dorsal * 7 - axis * 3 + new V3(-3, wag * 0.4f, 2)) * k, c = b + (dorsal * 4 + new V3(-3, wag * 0.6f, 7)) * k;
        a.z = Above(a.z, 6); b.z = Above(b.z, 6); c.z = Above(c.z, 5); Add(a, 8, b, 5.4f, Part.tail, 5, dorsal, 0, 0.5f); Add(b, 5.4f, c, 2, Part.tail, 1, dorsal, 0.5f, 1); line.Add(Flat(b)); line.Add(Flat(c));
    }

    // ---- pig, mouse and goat

    void FarmHead(Style s)
    {
        float fit = Style.Fits[s.hat].ears, e = s.ears * (fit < 0.5f ? 0.72f : 1), back = pose.earBack, tuck = pose.tuck, m = pose.mouth; bool under = fit < 1;
        if (s.animal != Animal.goat)
        {
            // The light belly is a bone of its own, a little way out of the body, so it is one piece from the chest to the hind legs. Its t above 2 tells farm.hlsl which one it is.
            V3 way = (pose.chest - pose.hip).Unit, down = (new V3(way.z, 0, -way.x) - new V3(0, 0, 0.001f)).Unit; float hr = pose.hipR * s.chub, cr = pose.chestR * s.chub;
            Add(V3.Mix(pose.hip, pose.chest, 0.2f) + down * (hr * 0.42f), hr * 0.66f, pose.chest + way * (cr * 0.3f) + down * (cr * 0.44f), cr * 0.68f, Part.body, 3, down * -1, 2, 3);
        }
        if (s.animal == Animal.pig)
        {
            Disc(H(12, 0, -5.5f), 8.9f * hs, H(20.6f, 0, -5.8f), 8.5f * hs, Part.horn, Crisp); Disc(H(20.6f, 0, -5.8f), 8.5f * hs, H(22.2f, 0, -5.9f), 7.4f * hs, Part.horn, Crisp); Add(H(9 + 2 * m, 0, -9), 1 + 4.6f * m, H(9.5f + 2.5f * m, 0, -9 - 5.5f * m), 1 + 4 * m, Part.paint, 0, side: Ink("9E2A3A"));       // the mouth is under the snout, and only seen when it talks
            if (fit > 0) foreach (float y in Sides)
            {
                // Wide at the head, then folded forward
                V3 a = H(-2, y * (under ? 13 : 10), under ? 10 : 13), b = H(-0.5f - 5 * back, y * (under ? 19 : 16), (under ? 11 : 14) + 7 * e * (1 - 0.5f * tuck)), c = H(5 - 13 * back, y * (under ? 24 : 21), (under ? 8 : 11) + (3 - 5 * back) * e);
                Add(a, 6.6f, b, 5.8f * e, Part.ear, 5, F, 0, 0.55f, y); Add(b, 5.8f * e, c, 1.9f, Part.ear, 2, F, 0.55f, 1, y);
            }
        }
        else if (s.animal == Animal.mouse)
        {
            Add(H(7, 0, -6), 10 * hs, H(19, 0, -7), 3.8f * hs, Part.muzzle, 5, U); var n = H(22, 0, -6); Add(n, 3 * hs, n + new V3(0, 0, 0.1f), 3 * hs, Part.horn, 0);
            foreach (float y in Sides) Add(H(16.5f, y * 1.4f, -11 - 3 * m), 1.5f * hs, H(16.8f, y * 1.4f, -13.4f - 3 * m), 1.3f * hs, Part.white, 0);
            if (fit > 0) foreach (float y in Sides)
            {
                // Round, as large as saucers
                float r = 11.6f * e * (1 - 0.25f * tuck); V3 c = H(-3 - 5 * back, y * (under ? 19.5f : 15.5f), (under ? 11 : 17.5f) - 5 * back - 4 * tuck), turn = (F * (1 - 0.35f * back) + L * (y * 0.22f)).Unit;
                Disc(c - turn * 1.4f, r, c + turn * 1.4f, r * 0.96f, Part.ear, 1.5f, ink: y);
            }
        }
        else
        {
            Add(H(7, 0, -6), 11 * hs, H(17.5f, 0, -8.5f), 7 * hs, Part.muzzle, 5, U); float w = sin(time * 2.4f) * 1.2f, low = OnBack;
            V3 q = H(13, 0, -15 - 3 * m), r = H(13.5f - 4 * go, w * 0.6f, -23 - 3 * m), t = H(11 - 8 * go, w * 1.6f, -29 - 3 * m + 5 * low); r.z = Above(r.z, 5); t.z = Above(t.z, 4);
            Add(q, 4.6f, r, 3.4f, Part.mane, 2, t1: 0.5f, side: 1); Add(r, 3.4f, t, 1.3f, Part.mane, 1, t0: 0.5f, side: 1);
            foreach (float y in Sides)
            {
                if (fit > 0)
                {
                    V3 a = H(-3, y * 14, 7), b = H(-4 - 5 * back, y * (14 + 9 * e), 6 - 3 * back - 3 * tuck), c = H(-4 - 9 * back, y * (14 + 17 * e), -1 - 5 * back);
                    Add(a, 4.6f, b, 5.2f, Part.ear, 3, F, 0, 0.5f, y); Add(b, 5.2f, c, 2.2f, Part.ear, 2, F, 0.5f, 1, y);
                }
                if (Style.Covers(s.hat)) continue;
                float k = s.ears * (1 - 0.3f * low); V3 h = H(-2, y * 6, 15), i = H(-4.5f, y * 7.6f, 16 + 9 * k), j = H(-11, y * 9.6f, 17 + 15 * k), l = H(-19.5f, y * 11.6f, 17 + 15 * k);
                Add(h, 4.3f, i, 3.7f, Part.horn, 1, t1: 0.35f); Add(i, 3.7f, j, 2.8f, Part.horn, 0.5f, t0: 0.35f, t1: 0.7f); Add(j, 2.8f, l, 1.4f, Part.horn, 0.5f, t0: 0.7f);
            }
        }
    }

    void FarmTail(Style s, V3 axis, V3 dorsal, float hr, List<V2> line)
    {
        float shy = 1 - pose.tuck * 0.55f, side = pose.tailSide;
        if (s.animal == Animal.pig)
        {
            // A corkscrew
            const int n = 13; V3 outw = (dorsal * 0.5f - axis).Unit, up = V3.Cross(outw, new V3(0, 1, 0)), across = (outw + new V3(0, 0.75f, 0)).Unit, root = pose.hip - axis * (hr * 0.8f) + dorsal * (hr * 0.42f), p = root; float k = s.tail * shy, wig = 0.3f * sin(time * 4.5f);
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, before = (i - 1f) / n, a = -1.57f + t * 8 + wig * t, r = 6.4f * k * (1 - 0.25f * t), stem = min(1, t * 3);
                var q = root + outw * ((3 + 4 * stem + 3 * t) * k) + across * (r * cos(a)) + up * (r * (sin(a) + stem)) + new V3(0, 2 * side * t, 0); q.z = Above(q.z, 3);
                Add(p, 2.7f - 0.9f * before, q, 2.7f - 0.9f * t, Part.tail, i == 1 ? 3 : 0.4f, null, before, t); p = q; line.Add(Flat(q));
            }
            return;
        }
        if (s.animal == Animal.mouse)
        {
            const int n = 15; var p = pose.hip + pose.tailBase; float el = pose.tailUp * 0.62f - 0.2f, sd = side, seg = 66 * s.tail * shy / n; float R(float t) => t == 0 ? 3.8f : 2.7f - 1.4f * t;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n, w = i / (n - 1f), share = 7f / n * (0.55f + 0.9f * w); var q = p + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * seg; q.z = Above(q.z, 3);
                Add(p, R(t0), q, R(t1), Part.tail, i == 0 ? 4 : 0.6f, null, t0, t1); p = q; line.Add(Flat(q));
                el += (pose.tailCurl * 0.9f + 0.16f * cos(w * 6 + time * 1.6f)) * share; sd += (pose.tailSideCurl + (pose.tailWave * 1.5f + 0.06f) * sin(time * 3.2f - w * 4)) * share;
            }
            return;
        }
        // The goat's is short and points up
        float wag = 0.35f * sin(time * 6) * (1 - 0.6f * pose.tuck) + side * 0.5f, tall = s.tail * shy; V3 u = pose.hip - axis * (hr * 0.72f) + dorsal * (hr * 0.45f), v = u + (dorsal * 5 - axis * 6 + new V3(0, 4 * wag, 0)) * tall, z = v + (dorsal * 9 - axis * 1.5f + new V3(0, 8 * wag, 0)) * tall;
        v.z = Above(v.z, 5); z.z = Above(z.z, 4); Add(u, 6, v, 5, Part.tail, 4, null, 0, 0.5f); Add(v, 5, z, 1.8f, Part.tail, 1, null, 0.5f, 1); line.Add(Flat(v)); line.Add(Flat(z));
    }
}
