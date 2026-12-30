using System;
using static M;

/// The hats and clothes, and what sets a lion or a husky apart from a cat. Knitwear, shirts and sunglasses are painted by cat.hlsl; the rest is built here.
sealed partial class Rig
{
    /// The solid between two circles on one axis: a brim, a lampshade, a skirt. Balls and cones can't do that. `edge` rounds the rim.
    internal void Disc(V3 a, float ra, V3 b, float rb, Part part, float edge = 0.7f, float t0 = 0, float t1 = 1, float ink = 0)
    {
        V3 wa = World(a), wb = World(b); V2 ga = Ground(wa), gb = Ground(wb);
        o.prims.Add(new Prim { a = new V4(Proj(wa), ra), b = new V4(Proj(wb), rb), sh = new V4(ga.x, ga.y, gb.x, gb.y), up = new V4(ViewDir((b - a).Unit), -edge), info = new V4((float)part, t0, t1, ink) });
    }

    // ---- the wild ones

    void Mane(float wind)
    {
        // Two rings of tufts behind the face. They trail a little when it runs, and never go into the ground.
        const int n = 11;
        for (int i = 0; i < n; i++)
        {
            float a = i * 2 * PI / n, c = cos(a), d = sin(a), wave = sin(time * 2.6f + i * 1.9f) * 0.7f, low = c < 0 ? 1.12f : 1;
            V3 root = H(-5, d * 13, c * 13 - 1), tip = H(-7.5f - 7 * wind + wave, d * 25 * (1 - 0.12f * wind), (c * 23.5f * low - 1) * (1 - 0.1f * wind) + wave * 0.5f);
            if (!rolling) { root.z = max(root.z, 6); tip.z = max(tip.z, 5); }
            Add(root, 9 * hs, tip, 5 * hs, Part.mane, 2.5f, null, 0, 1, i % 2 == 0 ? 1 : 0.9f);
        }
        V3 back = V3.Mix(pose.chest, pose.head, 0.35f); Add(H(-6.5f, 0, 2.5f), 17.2f * hs, back + (pose.chest - pose.head).Unit * 5, 14.5f * hs, Part.mane, 5, null, 0, 0.4f, 0.95f);
    }

    // ---- hats

    void Headwear(Style s, float wind)
    {
        float tilt = sin(time * 2) * 2; V3 top;
        switch (s.hat)
        {
            case Hat.santa:
                var prev = H(1, 12.5f, 14.5f);
                for (int i = 1; i <= 10; i++) { float a = i / 10f * 2 * PI; var q = H(1 + 10 * -sin(a), 12.5f * cos(a), 14.5f); Add(prev, 3.6f, q, 3.6f, Part.white, 0); prev = q; }
                Add(H(0, 0, 17), 11.5f, H(-5, 4, 33), 5.5f, Part.hat, 0);
                Add(H(-5, 4, 33), 5.5f, H(-12, 14 + tilt, 34), 2.6f, Part.hat, 1);
                Add(H(-13, 18 + tilt, 30), 4.8f, H(-13, 18 + tilt, 30.1f), 4.8f, Part.white, 0);
                break;
            case Hat.crown:
                // Red velvet inside a gold band, and five points with a ball on each.
                Add(H(-1.5f, 0, 18.5f), 10 * hs, H(-1.6f, 0, 19), 10 * hs, Part.acc, 0);
                Disc(H(-1, 0, 15), 12.4f * hs, H(-1.4f, 0, 22), 13.2f * hs, Part.hat, 0.9f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 2 * PI / 5, c = cos(a), d = sin(a);
                    Add(H(-1.3f + 11.6f * c, 11.6f * d, 21), 4.4f * hs, H(-1.8f + 13.6f * c, 13.6f * d, 31), 1.2f * hs, Part.hat, 0.5f);
                    Add(H(-1.9f + 13.8f * c, 13.8f * d, 33), 2.5f * hs, H(-1.9f + 13.8f * c, 13.8f * d, 33.1f), 2.5f * hs, Part.gold, 0);
                    Add(H(-1.1f + 12.6f * c, 12.6f * d, 18.4f), 1.9f * hs, H(-1.1f + 12.6f * c, 12.6f * d, 18.5f), 1.9f * hs, Part.acc, 0);
                }
                break;
            case Hat.leaf:      // the Vietnamese palm-leaf hat, with a ribbon under the chin
                foreach (float y in Sides) { V3 a = H(1, y * 18.8f, 9), b = H(3, y * 17.6f, -9), c = H(6, 0, -20.5f); Add(a, 1.1f, b, 1.1f, Part.acc, 0); Add(b, 1.1f, c, 1.1f, Part.acc, 0); }
                Disc(H(-0.5f, 0, 11.5f), 26 * hs, H(-2.5f, 0, 32.5f), 1.6f * hs, Part.hat, 0.7f);
                break;
            case Hat.beanie:
                Add(H(-2.6f, 0, 14.6f), 15.8f * hs, H(-4.2f, 0, 18), 13.6f * hs, Part.hat, 0);
                Disc(H(-1.6f, 0, 9.5f), 18.2f * hs, H(-3, 0, 16), 17.6f * hs, Part.trim, 1.2f);
                Add(H(-5.5f, 0, 33.5f), 5.6f * hs, H(-5.5f, 0, 33.6f), 5.6f * hs, Part.white, 0);
                break;
            case Hat.cap:
                Add(H(-2.4f, 0, 11.5f), 16.6f * hs, H(-3.4f, 0, 14), 15.4f * hs, Part.hat, 0);
                Disc(H(11.5f, 0, 11.6f), 14 * hs, H(12.1f, 0, 13.4f), 13.4f * hs, Part.trim, 0.8f);
                Add(H(-3.4f, 0, 29.4f), 2 * hs, H(-3.4f, 0, 29.5f), 2 * hs, Part.trim, 0);
                break;
            case Hat.wizard:
                float high = 1 - 0.28f * OnBack; top = H(-5, 1.5f, 15 + 19 * high);        // lower when it lies down, or the tip would leave the picture
                Disc(H(-1, 0, 13.4f), 23.5f * hs, H(-1.2f, 0, 15), 23 * hs, Part.hat, 0.8f);
                Disc(H(-1.2f, 0, 15), 13.6f * hs, top, 5 * hs, Part.hat, 0.6f); Disc(H(-1.2f, 0, 15.2f), 14 * hs, H(-2, 0.2f, 19.4f), 12.6f * hs, Part.gold, 0.5f);
                Add(top, 5.1f * hs, H(-11 - 4 * wind, 7 + tilt, 15 + 25.5f * high), 2 * hs, Part.hat, 1);
                Add(H(-12 - 4 * wind, 8.5f + tilt, 15 + 26 * high), 2.9f * hs, H(-12 - 4 * wind, 8.5f + tilt, 15.1f + 26 * high), 2.9f * hs, Part.gold, 0);
                break;
            case Hat.flowers:
                for (int i = 0; i < 8; i++)
                {
                    // A flower is a flat disc with a gold heart, turned outwards.
                    float a = (i + 0.5f) * PI / 4, c = cos(a), d = sin(a), r = i % 2 == 0 ? 6.4f : 5.4f; V3 q = H(-1 + 13.2f * c, 13.2f * d, 14.4f), n = H(-1 + 15.6f * c, 15.6f * d, 16);
                    Disc(q, r * hs, n, r * 0.86f * hs, i % 2 == 0 ? Part.hat : Part.white, 1); Add(n, 2.6f * hs, n + (n - q) * 0.2f, 2.4f * hs, Part.gold, 0);
                }
                break;
            case Hat.headphones:
                top = H(3, 20.5f, 3);
                for (int i = 1; i <= 8; i++) { float a = i / 8f * PI; V3 q = H(3, 20.5f * cos(a), 3 + 19.5f * sin(a)); Add(top, 2.3f * hs, q, 2.3f * hs, Part.hat, 0); top = q; }
                foreach (float y in Sides) { Disc(H(2, y * 16, 0.5f), 9.2f * hs, H(2, y * 19.5f, 0.5f), 8.8f * hs, Part.trim, 0.9f); Disc(H(2, y * 19.5f, 0.5f), 7.8f * hs, H(2, y * 23, 0.5f), 6.4f * hs, Part.hat, 1.1f); }
                break;
            default: if (s.hat >= Hat.shark) FunHat(s, wind); else if (s.hat >= Hat.ribbon) TalesHat(s, wind); else if (s.hat >= Hat.visor) TechHat(s, wind); break;
        }
    }

    // ---- clothes

    /// A soft ring around the neck.
    void Ring(V3 c, V3 forward, float r, float thick, Part part, float k = 0, float ink = 0)
    {
        var prev = c + forward * (r * 0.9f);
        for (int i = 1; i <= 10; i++) { float a = i / 10f * 2 * PI; var q = c + (forward * (cos(a) * 0.9f) + new V3(0, 1, 0) * sin(a)) * r; Add(prev, thick, q, thick, part, k, side: ink); prev = q; }
    }

    /// Where clothes go: along the body and up from the back, how thick it is at the hip and at the chest, the neck and how wide a collar there has to be.
    struct Dress { public V3 axis, dorsal, neck, front; public float hip, chest, collar, wind; public Func<float, V3> Neck; }

    void Clothes(Style s, V3 axis, V3 dorsal, float hr, float cr, float wind)
    {
        V3 f = (pose.head - pose.chest).Unit, fw = (new V3(f.z, 0, -f.x) + new V3(0.001f, 0, 0)).Unit; bool slim = s.animal == Animal.centaur; float wide = max(s.chub, hs), r = NeckRoom(s, (slim ? 10 : 12.4f) * wide);        // a person's neck is thin, and lower under the head
        V3 Neck(float t) => V3.Mix(pose.chest, pose.head, slim ? t * 0.5f : t);
        switch (s.accessory)
        {
            case Accessory.scarf:
            {
                Ring(Neck(0.36f), fw, r + 0.6f, 4.3f, Part.acc, 1); V3 knot = V3.Mix(Neck(0.32f) + fw * (r + 1.5f) + new V3(0, 5, 0), Neck(0.36f) - fw * (r - 1), smooth(wind * 1.6f - 0.6f)); Add(knot, 4.4f, knot - f, 4.2f, Part.acc, 0);
                // Two ends: they hang down the chest, or fly behind the neck.
                foreach (float y in Sides)
                {
                    float flap = sin(time * (3 + 12 * wind) + y) * (0.8f + 3.6f * wind), len = y > 0 ? 1 : 0.76f;
                    V3 down = new V3(0.5f + flap * 0.3f, 1.5f * y, -11 * len), back = new V3(-15 * len, 3 * y, 4 + flap); V3 way = V3.Mix(down, back, clamp01(wind * 1.1f));
                    V3 a = knot + new V3(0, y * 2, 0), b = a + way, c = b + V3.Mix(way * 0.75f, way * 0.8f + new V3(0, 0, -flap * 1.4f), wind); if (!rolling) { b.z = max(b.z, 5); c.z = max(c.z, 4); }
                    Add(a, 3.4f, b, 3.9f, Part.acc, 0.5f); Add(b, 3.9f, c, 4.1f, Part.acc, 0.5f); Add(c, 4.1f, c + (c - b) * 0.22f, 4, Part.white, 0);
                }
                break;
            }
            case Accessory.sweater: Ring(Neck(0.30f), fw, r - 0.6f, 4, Part.acc, 1); break;
            case Accessory.hoodie:
            {
                Ring(Neck(0.27f), fw, r - 0.4f, 3.4f, Part.acc, 1);
                // The hood lies on the shoulders, and two strings hang from the collar.
                V3 h = Neck(0.24f) - fw * (r - 1); Add(h + new V3(0, 7, 0), 5.6f, h + new V3(-3, 0, -3), 7, Part.acc, 3); Add(h + new V3(-3, 0, -3), 7, h + new V3(0, -7, 0), 5.6f, Part.acc, 3);
                foreach (float y in Sides) { V3 a = Neck(0.22f) + fw * (r + 2.2f) + new V3(0, y * 4, 0), b = a - f * 9 + new V3(0, y * (0.6f + 0.6f * sin(time * 3 + y)), 0); Add(a, 1.1f, b, 1.1f, Part.white, 0); Add(b, 1.7f, b - f * 1.4f, 1.7f, Part.white, 0); }
                break;
            }
            case Accessory.star: Ring(Neck(0.27f), fw, r - 1.4f, 2.5f, Part.gold); break;
            case Accessory.skirt:
            {
                // Lace below and the skirt on top of it. Somebody who stands upright has a long one, on four legs it is a short, wide tutu.
                float tall = smooth((axis.z - 0.3f) / 0.5f), wideness = (8 - 1.6f * tall) * (1 - 0.35f * pose.tuck) * (1 + 0.10f * sin(time * 2.4f)) + 2.5f * wind; V3 waist = V3.Mix(pose.hip, pose.chest, 0.44f + 0.08f * tall), hem = waist - axis * (5 + 8.5f * tall);
                Disc(waist, hr * 0.96f, hem - axis * 1.8f, hr + wideness + 0.4f, Part.white, 0.8f); Disc(waist + axis * 0.8f, hr, hem, hr + wideness, Part.acc, 0.8f);
                break;
            }
            default:
                var d = new Dress { axis = axis, dorsal = dorsal, neck = f, front = fw, hip = hr, chest = cr, collar = r, wind = wind, Neck = Neck };
                if (s.accessory >= Accessory.shark) FunClothes(s, d); else if (s.accessory >= Accessory.sailor) TalesClothes(s, d); else if (s.accessory >= Accessory.neon) TechClothes(s, d);
                break;
        }
    }
}
