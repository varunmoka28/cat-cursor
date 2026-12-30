using System;
using System.Collections.Generic;
using static M;

/// Things to eat, with paws and a face. Everything lies on one line from the hip to the head, so that what they are made of stays stacked, however they move.
/// Heights are those of somebody who stands: Lay(30) is always the same slice of a burger, also when it is squashed or rolls over.
sealed partial class Rig
{
    /// How somebody is built: the height of hip, chest and head, how thick they are, how big the head is, how wide a collar has to be, and where the arms begin.
    struct Recipe { public float hip, chest, head, rHip, rChest, scale, neck, arm, side; }
    static readonly Recipe[] Recipes =
    {
        new Recipe { hip = 9, chest = 21, head = 43, rHip = 24, rChest = 23, scale = 1.22f, neck = 25.5f, arm = 21, side = 25 },          // burger
        new Recipe { hip = 12.5f, chest = 20, head = 39, rHip = 14.5f, rChest = 14, scale = 1.32f, neck = 15.5f, arm = 20, side = 14.5f },    // donut
        new Recipe { hip = 22, chest = 23, head = 27, rHip = 18, rChest = 18.5f, scale = 1.06f, neck = 19.5f, arm = 18, side = 14 },      // sushi, which lies down
        new Recipe { hip = 11, chest = 18, head = 32, rHip = 16.5f, rChest = 17.5f, scale = 1.12f, neck = 18.5f, arm = 21, side = 17.5f },    // boba
        new Recipe { hip = 22, chest = 29, head = 49, rHip = 21, rChest = 20.5f, scale = 1.08f, neck = 19, arm = 29, side = 19 },         // avocado
        new Recipe { hip = 16, chest = 27, head = 44, rHip = 13.5f, rChest = 18, scale = 1.2f, neck = 19.5f, arm = 25, side = 17 },       // strawberry
    };
    Recipe Mould => Recipes[(int)owner.dish];
    static float FoodScale(Style s) => Recipes[(int)s.dish].scale;
    /// How wide a collar has to be.
    static float NeckRoom(Style s, float usual) => s.animal == Animal.food ? Recipes[(int)s.dish].neck * max(1, s.chub) : usual;
    static float Mix(float a, float b, float t) => a + (b - a) * t;

    static (Pose, float, float, float, float) AdaptFood(Pose p, float wind, float time, Dish dish)
    {
        var b = Recipes[(int)dish]; var q = p; float down = smooth(abs(p.rollX) / 2), tuck = p.tuck, up = (1 - tuck) * (1 - down), go = smooth((wind - 0.5f) / 0.4f) * up;
        float Reach(V3 paw) => smooth(max((paw.x - 21) / 10, (paw.z - 13) / 16)) * up * (1 - smooth((wind - 0.45f) / 0.2f));
        float rl = Reach(p.fl), rr = Reach(p.fr), k = clamp(1 + 0.0075f * (p.head.z - 58), 0.72f, 1.06f), sway = 3.2f * p.hip.y;      // k: how far it is squashed when it crouches or sleeps
        float grow = 1 + 0.35f * (p.hipR / 14.5f - 1) * up;
        if (dish == Dish.sushi)
        {
            // A loaf on four short legs. Sitting lifts its front.
            float low = 7 * smooth((40 - p.head.z) / 16), bob = max(-3, min(3, 0.35f * (p.hip.z - 33))), rise = smooth((p.chest.z - 34.5f) / 3.5f) * smooth((25 - p.hip.z) / 7);
            q.hip = new V3(-16 + 0.3f * (p.hip.x + 17), 0.6f * p.hip.y, 22 - low + bob + 2 * rise); q.head = new V3(13 + 0.35f * (p.head.x - 23), p.head.y * 0.5f - sway * 0.3f, 27 - low - bob + 7 * rise);
            q.hip = V3.Mix(q.hip, new V3(-15, 0, 21), down); q.head = V3.Mix(q.head, new V3(15, 0, 21), down); q.hip = V3.Mix(q.hip, new V3(-12, 0, 23), tuck); q.head = V3.Mix(q.head, new V3(12, 0, 23), tuck);
            q.chest = V3.Mix(q.hip, q.head, 0.62f); q.lift += 7 * tuck; q.headPitch = Mix(Mix(p.headPitch * 0.6f, -0.5f, down), 0, tuck);
        }
        else
        {
            bool cup = dish == Dish.boba; if (cup) k = max(k, 0.9f);         // a lid would come down over its eyes
            float lean = (1.5f + 0.42f * (p.head.x - 23) + 0.16f * (58 - p.head.z) + 5 * go) * (cup ? 0.45f : 1), bob = max(-3, min(3, 0.4f * (p.hip.z - 33))) * smooth((p.hip.z - 24) / 5);
            q.hip = new V3(0, p.hip.y, b.hip * k); q.head = new V3(lean, p.head.y * 0.8f + sway * (cup ? 0.6f : 1), b.head * k + bob);
            // On its back it lies along the ground. Rolling, it turns around its own middle.
            float half = (b.head - b.hip) / 2; q.hip = V3.Mix(q.hip, new V3(-half - 4, 0, 19), down); q.head = V3.Mix(q.head, new V3(half - 4, 0, 19), down);
            q.hip = V3.Mix(q.hip, new V3(0, 0, 23 - half), tuck); q.head = V3.Mix(q.head, new V3(0, 0, 19 + half), tuck); q.chest = V3.Mix(q.hip, q.head, (b.chest - b.hip) / (b.head - b.hip));
            q.lift += 11 * tuck; q.headPitch = Mix(Mix(p.headPitch, -1.3f, down), 0.1f, tuck);
        }
        q.headRoll += 0.05f * p.hip.y; q.hipR = b.rHip * grow; q.chestR = b.rChest * (1 + (grow - 1) * 0.5f); return (q, go, rl, rr, time);
    }

    /// A place inside the stack, at the height it has when somebody stands: `f` forward, `y` left.
    V3 Lay(float z, float f = 0, float y = 0)
    {
        var b = Mould; V3 up = (pose.head - pose.hip).Unit, fw = (new V3(up.z, 0, -up.x) + new V3(0.001f, 0, 0)).Unit, left = V3.Cross(up, fw);
        return V3.Mix(pose.hip, pose.head, (z - b.hip) / (b.head - b.hip)) + fw * f + left * y;
    }
    /// The same, on a circle: 0 is the front.
    V3 Edge(float z, float r, float a) => Lay(z, r * cos(a), r * sin(a));

    void FoodBody(Style s, V3 axis, V3 dorsal, float hr, float cr)
    {
        float w = hr / Mould.rHip; bool dressed = s.accessory >= Accessory.sweater; V3 up = (pose.head - pose.hip).Unit; float Own(string c, float light = 1) => Ink(Style.Vec(c), light);
        switch (s.dish)
        {
            case Dish.burger:
            {
                // From below: bun, patty, cheese that melts, tomato, a frill of lettuce, and the bun with the face.
                Disc(Lay(7), 18.5f * w, Lay(13.5f), 21.5f * w, Part.body, 3.4f);
                Disc(Lay(17), 22.2f * w, Lay(21), 22.2f * w, Part.paint, 3, 0, 1, Own(s.fur2));
                Disc(Lay(24.6f), 24 * w, Lay(25.6f), 24 * w, Part.paint, 1.1f, 0, 1, Own(s.accent));
                foreach (var (a, len, r) in new[] { (-0.55f, 6.5f, 3.6f), (0.28f, 4.2f, 3f), (0.95f, 7f, 3.4f), (2.1f, 5f, 3.6f), (3.2f, 7f, 3.4f), (4.35f, 5f, 3.6f) }) Add(Edge(24.4f, 23.2f * w, a), r, Edge(24.4f - len, 24.6f * w, a), r * 0.72f, Part.paint, 1, side: Own(s.accent));
                Disc(Lay(27.6f), 21.8f * w, Lay(29.4f), 21.8f * w, Part.paint, 1.6f, 0, 1, Ink("E8503A"));
                Leafy(31.8f, 23.6f * w, 15, Own(s.inner), Own(s.inner, 1.22f));
                Add(H(-1, 3.4f, -0.5f), 18.2f * hs, H(-1, -3.4f, -0.5f), 18.2f * hs, Part.head, 3, U);
                break;
            }
            case Dish.donut:
            {
                Add(pose.hip, hr, pose.chest, cr, Part.body, 0, dorsal);
                // The ring leans forward a little, so its hole can be seen.
                V3 f = (F + U * -0.42f).Unit, u = V3.Cross(f, L); V3 On(float a) => pose.head + (f * cos(a) + L * sin(a)) * (13.8f * hs) - u * (0.8f * hs);
                const int n = 14; for (int i = 0; i < n; i++) { float a = i * 2 * PI / n, b = (i + 1) * 2 * PI / n; Add(On(a), 7.3f * hs, On(b), 7.3f * hs, Part.head, 0.5f, u, i / (float)n, (i + 1f) / n); }
                Disc(pose.head - u * (7 * hs), 8 * hs, pose.head - u * (5.5f * hs), 8 * hs, Part.paint, 0.5f, 0, 1, Own(s.fur, 0.5f));
                break;
            }
            case Dish.sushi:
            {
                V3 Up(float t, float h, float y) => V3.Mix(pose.hip, pose.head, t) + dorsal * h + new V3(0, y, 0);
                Add(pose.hip, hr, pose.chest, cr, Part.body, 0, dorsal); Add(pose.chest, cr, V3.Mix(pose.chest, pose.head, 0.5f), 16.4f * hs, Part.neck, 5, dorsal); Add(H(-2, 0, 0), 17.6f * hs, H(0, 0, -2), 17.2f * hs, Part.head, 6, U);
                // The slab lies over it like a blanket that is too long, and hangs down behind.
                float wave = 0.8f * sin(time * 2.4f) * (1 - go) + 1.8f * sin(time * 11) * go;
                foreach (float y in new[] { 0f, 9.5f, -9.5f })
                {
                    float h = y == 0 ? 17.6f : 14.8f, r = y == 0 ? 7 : 6.4f; V3 a = H(9, y * 0.95f, 13.5f), b = Up(0.72f, h + 2.2f, y), c = Up(0.3f, h + 1.4f, y), d = Up(-0.18f, h - 1, y), e = Up(-0.62f, h * 0.42f + wave, y * 0.92f);
                    Add(a, r * 0.72f, b, r, Part.muzzle, 3, dorsal, 0, 0.3f); Add(b, r, c, r, Part.muzzle, 3, dorsal, 0.3f, 0.56f); Add(c, r, d, r, Part.muzzle, 3, dorsal, 0.56f, 0.8f); Add(d, r, e, r * 0.72f, Part.muzzle, 3, dorsal, 0.8f, 1);
                }
                V3 m = V3.Mix(pose.hip, pose.head, 0.22f) + dorsal * 4.2f; Disc(m - axis * 4.5f, 22.4f * w, m + axis * 4.5f, 22.6f * w, Part.paint, 1, 0, 1, Own(s.inner));
                break;
            }
            case Dish.boba:
            {
                // One cup in two parts, so that clothes only cover the lower one.
                Disc(Lay(6.5f), 13.6f * w, Lay(21), 16.6f * w, Part.body, 2.4f, 0, 0.36f); Disc(Lay(21), 16.6f * w, Lay(47), 21.4f * w, Part.head, 2, 0.36f, 1);
                Disc(Lay(49), 23.2f * w, Lay(51.6f), 23.2f * w, Part.paint, 1.4f, 0, 1, Ink("FBFCFF")); if (Style.Covers(s.hat)) break;
                Disc(Lay(52.6f), 20.4f * w, Lay(55.4f), 18 * w, Part.paint, 1.2f, 0, 1, Ink("DCE8F4"));
                // The straw nods when it moves.
                float nod = 1.4f * sin(time * 2.1f) * (1 - go) + 2.2f * sin(time * 9) * go, tall = 1 - 0.35f * OnBack - 0.2f * pose.tuck; V3 foot = Lay(54, -3, -4), top = Lay(54 + 25 * tall, -9 - nod - 3 * go, -11);
                for (int i = 0; i < 5; i++) Add(V3.Mix(foot, top, i / 5f), 3.1f, V3.Mix(foot, top, (i + 1) / 5f), 3.1f, Part.paint, 0, side: Own(s.accent, i % 2 == 0 ? 1 : 1.55f));
                break;
            }
            case Dish.avocado:
            {
                // One smooth pear: the upper part belongs to the face
                float top = 16.2f * hs, mid = hr + (top - hr) * 0.3f; V3 m = V3.Mix(pose.hip, pose.head, 0.3f); Add(pose.hip, hr, m, mid, Part.body, 0, dorsal); Add(m, mid, pose.head, top, Part.head, 0.5f, up);
                if (dressed) break;
                V3 c = Lay(22, hr * 0.60f); float stone = 10.6f * w; Ball(c, stone, Part.paint, Own(s.inner)); V3 shine = c + (Lay(29, 40, 9) - c).Unit * (stone - 1.6f); Add(shine, 2.5f, shine + up * 1.6f, 2.2f, Part.paint, 0, side: Own(s.inner, 1.5f));
                break;
            }
            default:
                float tip = hr * 0.82f, wide = 18.4f * hs, at = 0.42f, half = tip + (wide - tip) * at; V3 low = Lay(13), c0 = V3.Mix(low, pose.head, at); Add(low, tip, c0, half, Part.body, 0, dorsal); Add(c0, half, pose.head, wide, Part.head, 0.5f, up); Add(H(-1, 2.5f, 1.5f), 17.6f * hs, H(-1, -2.5f, 1.5f), 17.6f * hs, Part.head, 6, U);
                break;
        }
    }
    /// A wavy rim of lettuce. It ripples a little.
    void Leafy(float z, float r, int n, float green, float pale)
    {
        V3 P(int i) { float a = i * 2 * PI / n; return Edge(z + (i % 2 == 0 ? 1.7f : -1.5f) + 0.5f * sin(time * 2.2f + i * 2), r + (i % 2 == 0 ? 0.4f : 1.8f), a); }
        Disc(Lay(z - 1), r - 1.5f, Lay(z + 1), r - 1.5f, Part.paint, 1, 0, 1, green);
        for (int i = 0; i < n; i++) Add(P(i), i % 2 == 0 ? 3 : 3.7f, P((i + 1) % n), i % 2 == 0 ? 3.7f : 3, Part.paint, 1, side: i % 2 == 0 ? green : pale);
    }

    void FoodHead(Style s)
    {
        float e = s.ears, back = pose.earBack; bool hat = Style.Covers(s.hat);
        if (s.dish == Dish.strawberry && !hat)
        {
            // Leaves that hang over the edge, and a stalk
            for (int i = 0; i < 7; i++)
            {
                float a = 0.45f + i * 2 * PI / 7, c = cos(a), d = sin(a), flap = sin(time * 2.3f + i * 1.7f) * 0.6f + back * 1.5f + 2 * go, ink = Ink(Style.Vec(s.inner), i % 2 == 0 ? 1 : 1.18f), far = 17.5f + 4 * (e - 1);
                V3 r = H(-1 + 3 * c, 3 * d, 18), m = H(-1 + 11.5f * c, 11.5f * d, 17.2f), t = H(-1 + far * c, far * d, 11.5f + flap * 0.8f); Add(r, 3.6f, m, 4.2f, Part.paint, 1, side: ink); Add(m, 4.2f, t, 1.5f, Part.paint, 1, side: ink);
            }
            Add(H(-1, 0, 18), 2.9f, H(-3 - 2 * back, 1.5f, 18 + 9 * e), 2.3f, Part.paint, 1, side: Ink(Style.Vec(s.inner), 0.82f));
        }
        if (s.dish == Dish.avocado && !hat)
        {
            V3 a = H(-1.5f, 0, 16), b = H(-3 - back, 0, 23), t = H(-4 - 3 * back, -11 * e, 25 + sin(time * 2.4f) * 0.7f), m = V3.Mix(b, t, 0.5f) + U * 1.5f; float leaf = Ink("74B84A");
            Add(a, 2.6f, b, 2.1f, Part.paint, 1, side: Ink("8A5A34")); Add(b, 1.6f, m, 4.2f, Part.paint, 0, side: leaf); Add(m, 4.2f, t, 1.2f, Part.paint, 0, side: leaf);
        }
        float shown = Style.Fits[s.hat].ears; if (shown <= 0) return; float tall = e * (shown < 0.5f ? 0.6f : 1);
        foreach (float y in Sides) switch (s.dish)
        {
            case Dish.burger: Add(H(-1, y * 11, 10), 8.2f, H(-2 - 5 * back, y * (13.6f + 3 * back), 12 + 6.6f * tall), 4.6f, Part.head, 3, F); break;
            case Dish.donut: Add(H(4, y * 13, 2), 7, H(2 - 4 * back, y * (15.5f + 2 * back), 4 + 6 * tall), 4.6f, Part.paint, 2, F, side: Ink(Style.Vec(s.fur2))); break;
            case Dish.sushi: Add(H(1, y * 13.5f, 7), 7, H(0 - 4 * back, y * (17 + 2 * back), 9 + 7 * tall), 4.6f, Part.head, 3, F); break;
            case Dish.boba:
                Add(H(2, y * 14, 20), 6.2f, H(1 - 3 * back, y * (16.5f + 2 * back), 21 + 7 * tall), 4.2f, Part.paint, 2, F, side: Ink("FBFCFF"));
                Add(H(5.6f, y * 14.5f, 22), 3, H(4.2f - 3 * back, y * (16.4f + 2 * back), 22 + 5 * tall), 2, Part.paint, 0, F, side: Ink(Style.Vec(s.accent), 1.25f)); break;
            case Dish.avocado: Add(H(-2, y * 11.5f, 9.5f), 5, H(-3 - 4 * back, y * (14 + 2 * back), 10 + 7.5f * tall), 4, Part.head, 3, F); break;
        }
    }

    void FoodLimbs(Style s, V3 axis, V3 dorsal, float wind)
    {
        var b = Mould; bool loaf = s.dish == Dish.sushi; float fat = pose.hipR / b.rHip * s.chub, up = 1 - pose.tuck, flat = OnBack, air = max(pose.tuck, flat);
        foreach (float y in Sides)
        {
            V3 foot = y > 0 ? pose.hl : pose.hr, paw = y > 0 ? pose.fl : pose.fr; float reach = y > 0 ? reachL : reachR;
            if (loaf)
            {
                // Four stubs under the loaf. A front one stretches out to tap.
                V3 hind = V3.Mix(pose.hip, pose.head, 0.05f) - dorsal * 11 + new V3(0, y * 9, 0), fore = V3.Mix(pose.hip, pose.head, 0.86f) - dorsal * 12 + new V3(0, y * 9.5f, 0);
                V3 hf = V3.Mix(new V3(-14 + 0.6f * (foot.x + 20), y * 10, 5 + 0.8f * (foot.z - 5)), hind - dorsal * 9, air), ff = V3.Mix(V3.Mix(new V3(14 + 0.6f * (paw.x - 13), y * 10, 5 + 0.8f * (paw.z - 5)), fore - dorsal * 9, air), paw, reach);
                Stub(hind, 6.8f, hf, 5.6f, Part.hindleg, Part.hindlow); Stub(fore, 6.4f, ff, 5.6f, Part.foreleg, Part.forelow); continue;
            }
            // Feet that peep out in front, and short arms at the sides.
            float front = s.dish == Dish.burger ? 15 : s.dish == Dish.avocado ? 13 : s.dish == Dish.donut ? 8 : 9;
            V3 root = Lay(b.hip + 1, front * 0.55f, y * 8.5f), stand = new V3(pose.hip.x + front + 0.55f * (foot.x + 20), y * 9.5f + pose.hip.y * 0.6f, 5 + 0.75f * (foot.z - 5)), to = V3.Mix(stand, Lay(b.hip - 5, front + 1, y * 10), air), way = to - root;
            if (way.Length > 26) to = root + way.Unit * 26; Stub(root, 6.2f, to, 5.8f, Part.hindleg, Part.hindlow);
            float swing = 0.45f * (paw.x - 13) * (1 - go), r = b.side * fat; V3 a = Lay(b.arm, 2, y * (r - 2)), hang = Lay(b.arm - 6.5f + 2 * pose.tuck, 8 + swing * up, y * (r + 4.5f - 3 * pose.tuck)), fly = Lay(b.arm + 3 + 2.2f * sin(time * 13 + y), -8, y * (r + 9));
            V3 hand = V3.Mix(V3.Mix(V3.Mix(hang, fly, go), Lay(b.arm + 5 + 1.5f * sin(time * 6 + y), 7, y * (r + 6)), flat), paw, reach); Stub(a, 5, hand, 4.9f, Part.foreleg, Part.forelow);
        }
    }
    void Stub(V3 a, float ra, V3 b, float rb, Part first, Part second)
    {
        var m = V3.Mix(a, b, 0.5f); Add(a, ra, m, (ra + rb) / 2, first, 2, t1: 0.5f); Add(m, (ra + rb) / 2, b, rb, second, 2, t0: 0.5f); o.bones.Add(new[] { Flat(a), Flat(m), Flat(b) });
    }

    void FoodTail(Style s, V3 axis, V3 dorsal, float hr, List<V2> line)
    {
        // The boba has a pearl at the end of its tail, the others a tail like a cat's or a stalk that curls.
        var b = Mould; bool stalk = s.dish == Dish.strawberry || s.dish == Dish.avocado; const int n = 9; float seg = (stalk ? 27 : 33) * s.tail * (1 - 0.5f * pose.tuck) / n, el = pose.tailUp * 0.75f + 0.1f, sd = pose.tailSide * 0.8f, thick = stalk ? 0.72f : 1;
        V3 p = s.dish == Dish.sushi ? pose.hip - axis * (hr * 0.8f) + dorsal : Lay(b.hip + 4, -hr * (s.dish == Dish.burger ? 0.93f : 0.82f)); float R(float t) => (5 - 1.6f * t) * thick;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1f) / n, w = i / (n - 1f), share = 7f / n * (0.55f + 0.9f * w); var q = p + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * seg; q.z = Above(q.z, 5);
            Add(p, R(t0), q, R(t1), Part.tail, i == 0 ? 4 : 1.2f, new V3(-1, 0, 0), t0, t1); p = q; line.Add(Flat(q));
            el += (pose.tailCurl * (stalk ? 2.2f : 1.5f) + 0.05f) * share; sd += (pose.tailSideCurl + pose.tailWave * sin(time * 3.2f - w * 3.4f)) * share;
        }
        if (s.dish == Dish.boba) Ball(p, 5.4f, Part.paint, Ink(Style.Vec(s.fur2)), 0.5f);
    }
}
