using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static M;

[StructLayout(LayoutKind.Sequential)]
struct Prim             // one rounded bone, already projected to the screen
{
    public V4 a, b;     // x, y, depth, radius
    public V4 sh;       // shadow end points on the ground
    public V4 up;       // "back of the cat" direction in view space, w = blend softness, or below 0 for a disc: how round its rim is
    public V4 info;     // part, t0, t1, which ear (1 or -1), or how light a feather or tuft is
}
[StructLayout(LayoutKind.Sequential)]
struct Uniforms
{
    public V4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, line, inner, acc;
    public V4 p1;       // pattern, outline width, eye mode, eye open
    public V4 p2;       // mouth, spinner (-1 = none), nose, eye size
    public V4 p3;       // shadow alpha, pupil size, animal, hat
    public V4 hat;      // its colour, w = what is worn (Accessory)
    public V4 glow;     // the colour of its power, for coats and clothes that shine
    public V4 wing;     // the wings and spines of a dragon, the tips of a phoenix
    public V4 warp, mid;        // how it is bent while it jumps through space, and around which point
}
enum Part { body = 0, neck, head, foreleg, forelow, hindleg, hindlow, paw, ear, tail, acc, white, muzzle, wing, horn, crest, mane, hat, trim, gold,
    paint, shine, neon, glass }     // these four have a colour of their own: side: Ink("FF8800"). Paint is matt, shine is polished metal or plastic, neon is a tube that glows, glass is looked through

sealed class RigFrame
{
    public List<Prim> prims = new List<Prim>(80);
    public Uniforms u;
    public V2 head, earTop, paw, mouth, crown;
    public List<V2[]> bones = new List<V2[]>();
}

/// Canvas: 240 x 220 units, ground point of the cat at (120, 58), y up.
sealed partial class Rig       // Creatures.cs has the birds and dragons, Farm.cs, Centaur.cs and Food.cs those, Wardrobe.cs the hats and clothes
{
    public const int Most = 176;                    // how many bones cat.hlsl has room for
    public const float CanvasW = 240, CanvasH = 220, OriginX = 120, OriginY = 58;
    const float camS = 0.42f, camC = 0.9075f;       // camera looks down about 25 degrees
    public static V2 ProjectGround(float x, float y) => new V2(x, y * camS);

    readonly RigFrame o = new RigFrame();
    Scene scene; internal readonly Pose pose; readonly float ch, sh, cx, sx, cy, sy; readonly bool rolling;
    V3 F, L, U; float hs;

    Rig(Pose p, float heading)
    {
        pose = p; ch = cos(heading); sh = sin(heading); cx = cos(p.rollX); sx = sin(p.rollX); cy = cos(p.rollY); sy = sin(p.rollY);
        rolling = abs(p.rollX) > 0.01f || abs(p.rollY) > 0.01f;
    }
    V3 Rot(V3 v) { if (!rolling) return v; var a = new V3(v.x * cy + v.z * sy, v.y, -v.x * sy + v.z * cy); return new V3(a.x, a.y * cx - a.z * sx, a.y * sx + a.z * cx); }
    V3 World(V3 q)
    {
        const float pivot = 23;
        q.z -= pivot; q = Rot(q); q.z += pivot;
        q.x *= 1 - pose.squash * 0.5f; q.y *= 1 - pose.squash * 0.5f; q.z = q.z * (1 + pose.squash) + pose.lift;
        return new V3(q.x * ch - q.y * sh, q.x * sh + q.y * ch, q.z);
    }
    V3 ViewDir(V3 d) { var q = Rot(d); var w = new V3(q.x * ch - q.y * sh, q.x * sh + q.y * ch, q.z); return new V3(w.x, w.y * camS + w.z * camC, -w.y * camC + w.z * camS); }
    static V3 Proj(V3 w) => new V3(w.x + OriginX, w.y * camS + w.z * camC + OriginY, -w.y * camC + w.z * camS);
    static V2 Ground(V3 w) => new V2(w.x + w.z * 0.24f + OriginX, (w.y - w.z * 0.02f) * camS + OriginY - 1);
    V2 Flat(V3 p) { var q = Proj(World(p)); return new V2(q.x, q.y); }
    internal V3 H(float f, float l, float u) => pose.head + (F * f + L * l + U * u) * hs;

    internal void Add(V3 a, float ra, V3 b, float rb, Part part, float k, V3? up = null, float t0 = 0, float t1 = 1, float side = 0)
    {
        V3 wa = World(a), wb = World(b); V2 ga = Ground(wa), gb = Ground(wb);
        o.prims.Add(new Prim { a = new V4(Proj(wa), ra), b = new V4(Proj(wb), rb), sh = new V4(ga.x, ga.y, gb.x, gb.y), up = new V4(ViewDir(up ?? new V3(0, 0, 1)), k), info = new V4((float)part, t0, t1, side) });
    }
    internal void Ball(V3 c, float r, Part part, float ink = 0, float k = 0) => Add(c, r, c + new V3(0, 0, 0.1f), r, part, k, side: ink);
    /// A colour as one number, for paint, shine, neon and glass. `light` below 1 makes it darker, above 1 lighter.
    public static float Ink(string hex, float light = 1) => Ink(Style.Vec(hex), light);
    public static float Ink(V4 c, float light = 1) { float B(float x) => (float)Math.Round(255 * clamp01(light <= 1 ? x * light : x + (1 - x) * (light - 1))); return B(c.x) * 65536 + B(c.y) * 256 + B(c.z); }
    void Leg(V3 root, V3 paw, bool front)
    {
        var knee = V3.Mix(root, paw, 0.52f) + new V3(front ? -2 : 4, 0, 0); var foot = paw + new V3(3.2f, 0, 0);
        Add(root, front ? 8 : 9.4f, knee, 6.7f, front ? Part.foreleg : Part.hindleg, 6, t1: 0.5f);
        Add(knee, 6.7f, paw, 6, front ? Part.forelow : Part.hindlow, 4, t0: 0.5f);
        Add(paw, 6.2f, foot, 6, Part.paw, 2);
        o.bones.Add(new[] { Flat(root), Flat(knee), Flat(paw), Flat(foot) });
    }

    public static RigFrame Build(Pose pose, Style s, float heading, EyeMode eyes, float spinner, float time, float shadow = 1, float wind = 0, Kit kit = default)
    {
        if (kit.toy == Plaything.trampoline && kit.toyK > 0) pose.lift = min(pose.lift, 14) + max(0, pose.lift - 14) * (Style.Drake(s.animal) || s.animal == Animal.centaur ? 0.3f : s.animal == Animal.bunny ? 0.4f : Style.Bird(s.animal) ? 0.7f : 1);      // the tall ones don't jump as high, or they would leave the picture
        if (kit.toy == Plaything.trampoline && kit.toyK > 0 && Style.Drake(s.animal)) pose.rollY = 0;       // and nobody turns a somersault with wings and a tail like that
        // Birds and dragons don't fly or slide while something carries them.
        var r = new Rig(Adapt(pose, s.animal, wind * (1 - clamp01(kit.rideK * 1.6f)), time, s.dish), heading) { toy = kit.toy, toyT = kit.toyT, toyK = kit.toyK, ride = kit.ride, rideK = kit.rideK, rolled = kit.rolled, lean = kit.lean, owner = s, scene = kit.scene }; r.time = time;
        var f = r.Run(s, eyes, spinner, time, shadow, wind); f.u.warp = kit.warp; f.u.mid = new V4(OriginX, OriginY + 38, 0, 0); return f;
    }

    RigFrame Run(Style s, EyeMode eyes, float spinner, float time, float shadow, float wind)
    {
        // Torso
        var axis = (pose.chest - pose.hip).Unit;
        var dorsal = (new V3(-axis.z, 0, axis.x) + new V3(0, 0, 0.001f)).Unit;
        float hr = pose.hipR * s.chub, cr = pose.chestR * s.chub;
        bool duck = s.animal == Animal.duck, centaur = s.animal == Animal.centaur, food = s.animal == Animal.food, farm = Style.Farm(s.animal) && !duck;
        if (!food) Add(pose.hip, hr, pose.chest, cr, Part.body, 0, dorsal);

        // Head frame
        float cyaw = cos(pose.headYaw), syaw = sin(pose.headYaw), cp = cos(pose.headPitch), sp = sin(pose.headPitch), cr2 = cos(pose.headRoll), sr = sin(pose.headRoll);
        F = new V3(cyaw * cp, syaw * cp, sp); V3 L0 = new V3(-syaw, cyaw, 0), U0 = V3.Cross(F, L0);
        L = L0 * cr2 + U0 * sr; U = U0 * cr2 - L0 * sr; hs = s.head * (s.animal == Animal.food ? FoodScale(s) : 1.1f);
        var neckEnd = V3.Mix(pose.chest, pose.head, 0.6f);
        float R = 19 * hs;
        if (food) FoodBody(s, axis, dorsal, hr, cr);
        else
        {
            if (centaur) CentaurTorso(s, cr, wind); else Add(pose.chest, cr * 0.92f, neckEnd, 13 * hs, Part.neck, 9, dorsal);
            Add(H(-1.5f, 0, 2), 18 * hs, H(3, 0, -3), 16 * hs, Part.head, 8, U);
        }
        bool fox = s.animal == Animal.fox, wolf = s.animal == Animal.wolf, husky = s.animal == Animal.husky, bigCat = Style.BigCat(s.animal), redPanda = s.animal == Animal.redpanda;
        if (Style.Snout(s.animal)) Add(H(8, 0, -6), 10 * hs, H(fox ? 23 : wolf ? 21.5f : husky ? 19.5f : 19, 0, -7), (fox ? 3.2f : wolf ? 4.8f : husky ? 5.4f : 7) * hs, Part.muzzle, 5, U);
        if (bigCat) Add(H(8, 0, -7), 9.6f * hs, H(13.5f, 0, -7), 7.6f * hs, Part.muzzle, 4, U);
        if (redPanda) Add(H(8, 0, -6), 8.5f * hs, H(15.5f, 0, -7), 4.6f * hs, Part.muzzle, 4, U);
        if (s.animal == Animal.lion) Mane(wind);
        if (Style.Bear(s.animal)) Add(H(8, 0, -6), 9 * hs, H(15, 0, -6), 7 * hs, Part.muzzle, 3, U);

        // Ears
        float e = s.ears, back = pose.earBack; bool bird = Style.Bird(s.animal), drake = Style.Drake(s.animal);
        if (duck) DuckHead(s); else if (bird) BirdHead(s); else if (drake) DragonHead(s); else if (farm) FarmHead(s); else if (centaur) CentaurHead(s, wind); else if (food) FoodHead(s);
        else if (Style.Fits[s.hat].ears > 0) foreach (float side in new[] { 1f, -1f })
        {
            if (s.animal == Animal.bunny)
            {
                float flop = 0.12f + back * 0.7f;
                V3 mid = H(-3 - 18 * flop, side * 9, 12 + 22 * e), tip = H(-4 - 46 * flop, side * (11 + 6 * flop), 10 + 46 * e * (1 - flop * 0.5f));
                Add(H(-1, side * 7, 11), 6, mid, 7.2f, Part.ear, 5, F, 0, 0.5f, side);
                Add(mid, 7.2f, tip, 3.6f, Part.ear, 3, F, 0.5f, 1, side);
            }
            else if (bigCat) Add(H(-2, side * 12.5f, 12), 6.6f * e, H(-3 - 4 * back, side * 14.5f, 16.5f), 6.2f * e, Part.ear, 2, F, side: side);
            else if (Style.Bear(s.animal)) Add(H(-2, side * 12, 12), 7 * e, H(-3 - 4 * back, side * 14, 17), 7 * e, Part.ear, 2, F, side: side);
            else if (s.animal == Animal.dog)
            {
                Add(H(-2, side * 13, 12), 6, H(-3 - 6 * back, side * 20, 6), 7.5f * e, Part.ear, 3, F, t1: 0.5f, side: side);
                Add(H(-3 - 6 * back, side * 20, 6), 7.5f * e, H(-2 - 12 * back, side * 21, 6 - 15 * e), 6 * e, Part.ear, 2, F, t0: 0.5f, side: side);
            }
            else
            {   // Two bones, wide in the middle, for a leaf shape instead of a spike.
                bool under = Style.Fits[s.hat].ears < 1;       // only the upper half comes through such a hat, and nothing through a leaf hat
                float tall = ((redPanda ? 19 : 24) - 6 * back) * e * (1 - pose.tuck * 0.55f) * (Style.Fits[s.hat].ears < 0.5f ? 0.4f : 1);
                V3 mid = H(-2.5f - 4 * back, side * (11 + 2 * back), 9 + tall * 0.5f), tip = H(-4 - 11 * back, side * (13 + 6 * back), 9 + tall);
                Add(H(-2, side * 9, under ? 12 : 7), under ? 4 : 10.5f, mid, under ? 5.6f : 6.9f, Part.ear, 6, F, 0, 0.5f, side);
                Add(mid, under ? 5.6f : 6.9f, tip, 1.5f + pose.tuck * 3, Part.ear, 5, F, 0.5f, 1, side);
            }
        }

        if (duck) DuckLimbs(s, axis, dorsal, cr, wind); else if (bird) BirdLimbs(s, axis, dorsal, cr, wind); else if (centaur) CentaurLimbs(s, wind); else if (food) FoodLimbs(s, axis, dorsal, wind);
        else
        {
            Leg(pose.chest + new V3(0, 6, -3), pose.fl, true); Leg(pose.chest + new V3(0, -6, -3), pose.fr, true);
            Leg(pose.hip + new V3(-1, 7, -3), pose.hl, false); Leg(pose.hip + new V3(-1, -7, -3), pose.hr, false);
        }

        // Tail
        var tp = pose.hip + pose.tailBase; float el = pose.tailUp, sd = pose.tailSide;
        var tail = new List<V2> { Flat(pose.hip), Flat(tp) };
        if (duck) DuckTail(s, axis, dorsal, hr, tail); else if (bird) BirdTail(s, axis, dorsal, hr, tail); else if (farm) FarmTail(s, axis, dorsal, hr, tail); else if (centaur) CentaurTail(s, hr, wind, tail); else if (food) FoodTail(s, axis, dorsal, hr, tail);
        else if (drake) DragonBack(s, axis, dorsal, hr, cr, tail);
        else if (s.animal == Animal.bunny || Style.Bear(s.animal))
        {
            var n = pose.hip + new V3(-hr * 0.95f, 0, 4);
            Add(n, 7 * s.tail, n + new V3(-1, 0, 1), 7 * s.tail, s.animal == Animal.bunny && !Style.Special(s.pattern) ? Part.white : Part.tail, 1);
        }
        else
        {
            const int n = 18; bool lion = s.animal == Animal.lion; float seg = 60 * s.tail * (1 - pose.tuck * 0.55f) / n, curl = husky ? 1.45f : 1;       // a husky carries it over its back
            float Rad(float t) => 5.2f - 2.2f * t + (s.fluff - 1) * 4.2f * sin(PI * min(1, 0.12f + t * 0.86f)) + (t == 0 ? 0.8f : 0) + (lion ? 4.6f * sin(PI * clamp01((t - 0.76f) / 0.27f)) - 0.9f * t : 0);
            for (int i = 0; i < n; i++)
            {
                var q = tp + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * seg;
                if (!rolling) q.z = max(q.z, 4.5f);
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                Add(tp, Rad(t0), q, Rad(t1), Part.tail, i == 0 ? 7 : 1.5f, new V3(-1, 0, 0), t0, t1);
                tp = q; tail.Add(Flat(q));
                // Curls more towards the tip, with a slow wave running down it.
                float w = (float)i / (n - 1), share = 7f / n * (0.55f + 0.9f * w);
                el += pose.tailCurl * curl * 1.16f * share; sd += (pose.tailSideCurl + pose.tailWave * sin(time * 3.2f - w * 3.4f)) * share;
            }
        }

        // Accessories
        if (s.accessory == Accessory.collar || s.accessory == Accessory.bow)
        {
            V3 n = V3.Mix(pose.chest, pose.head, centaur ? 0.2f : 0.42f), f = (pose.head - pose.chest).Unit, fw = (new V3(f.z, 0, -f.x) + new V3(0.001f, 0, 0)).Unit;
            float r = NeckRoom(s, (centaur ? 10 : 12.6f) * max(s.chub, hs)); var prev = n + fw * (r * 0.9f);
            for (int i = 1; i <= 10; i++) { float a = i / 10f * 2 * PI; var q = n + (fw * (cos(a) * 0.9f) + new V3(0, 1, 0) * sin(a)) * r; Add(prev, 2.6f, q, 2.6f, Part.acc, 0); prev = q; }
            var c = n + fw * (r + 2.5f) - f;
            if (s.accessory == Accessory.collar) Add(c - f * 2.5f, 4, c - f * 3, 4, Part.white, 0);
            else
            {
                foreach (float y in new[] { 1f, -1f }) Add(c + new V3(0, y, 0), 1.6f, c + new V3(0, y * 8.5f, 0) + f * 0.5f, 5, Part.acc, 0);
                Add(c + fw * 2, 2.6f, c + fw * 2, 2.5f, Part.white, 0);
            }
        }
        else if (s.accessory == Accessory.cape)
        {
            // Three soft strands from the shoulders, close enough to read as one cloth.
            V3 along = (pose.hip - pose.chest).Unit, n = V3.Mix(pose.chest, pose.head, centaur ? 0.15f : 0.3f);
            foreach (float y in new[] { 0f, -1f, 1f })
            {
                float flap = sin(time * (4 + 13 * wind) + y * 1.3f) * (0.6f + 4.4f * wind);
                V3 a = n + new V3(-3, y * 7, 3), b = V3.Mix(pose.chest, pose.hip, 0.55f) + dorsal * (hr + 1.5f + 5 * wind) + new V3(0, y * 9, flap * 0.4f);
                V3 c = pose.hip + dorsal * (hr + 0.5f + 9 * wind) + along * (6 + 10 * wind) + new V3(0, y * 12, flap);
                V3 d = c + V3.Mix(new V3(-5, y * 2, -14), new V3(-19, y * 3, 3 - flap * 1.7f), wind);
                if (!rolling) { c.z = max(c.z, 7); d.z = max(d.z, 5); }
                Add(a, 5, b, 5.5f, Part.acc, 3); Add(b, 5.5f, c, 6, Part.acc, 3); Add(c, 6, d, 5, Part.acc, 3);
            }
            V3 f = (pose.head - pose.chest).Unit, fw = (new V3(f.z, 0, -f.x) + new V3(0.001f, 0, 0)).Unit, m = V3.Mix(pose.chest, pose.head, centaur ? 0.2f : 0.4f);
            float r = NeckRoom(s, (centaur ? 10 : 12.4f) * max(s.chub, hs)); var prev = m + fw * (r * 0.9f);
            for (int i = 1; i <= 10; i++) { float g = i / 10f * 2 * PI; var q = m + (fw * (cos(g) * 0.9f) + new V3(0, 1, 0) * sin(g)) * r; Add(prev, 2.8f, q, 2.8f, Part.acc, 0); prev = q; }
        }
        else Clothes(s, axis, dorsal, hr, cr, wind);
        Headwear(s, wind); Gear(); Vehicle(); scene?.Build(this);

        // Face frame, colours and switches for the shader
        var hc = Proj(World(H(1.2f, 0, 0))); var fur = Style.Vec(s.fur); float lum = fur.x * 0.3f + fur.y * 0.59f + fur.z * 0.11f;
        float Line(float x) => lum < 0.25f ? x + (1 - x) * 0.26f : x * 0.72f;
        o.u.headC = new V4(hc, R); o.u.headF = new V4(ViewDir(F), (int)s.dish); o.u.headL = new V4(ViewDir(L), 0); o.u.headU = new V4(ViewDir(U), 0);
        o.u.fur = fur; o.u.fur2 = Style.Vec(s.fur2); o.u.eye = Style.Vec(s.eye); o.u.pupil = Style.Vec(s.pupil);
        o.u.outline = Style.Vec(s.outline); o.u.inner = Style.Vec(s.inner); o.u.acc = Style.Vec(s.accessoryColor);
        o.u.line = new V4(Line(fur.x), Line(fur.y), Line(fur.z), 1);
        o.u.p1 = new V4((int)s.pattern, 3.4f * s.outlineWidth, (int)eyes, pose.eyeOpen);
        o.u.p2 = new V4(bird ? 0 : pose.mouth, spinner, s.nose ? 1 : 0, s.eyeSize);
        o.u.p3 = new V4(0.17f * shadow, s.pupilSize, (int)s.animal, (int)s.hat);
        o.u.hat = Style.Vec(s.hatColor); o.u.hat.w = (int)s.accessory; o.u.glow = Style.Vec(s.accent); o.u.wing = Style.Vec(s.WingColour);
        o.u.view.z = o.prims.Count; o.u.view.w = time;
        o.head = new V2(hc.x, hc.y); o.earTop = new V2(hc.x, max(Flat(H(-4, 13, 38)).y, Flat(H(-4, -13, 38)).y));
        o.paw = Flat(V3.Mix(pose.fl, pose.fr, clamp01((pose.fr.x - pose.fl.x) / 12 + 0.5f)) + new V3(5, 0, -4));
        o.mouth = Flat(H(bird ? 24 : 20, 0, -9)); o.crown = Flat(H(-2, 0, 17));
        o.bones.Add(tail.ToArray());
        o.bones.Add(new[] { Flat(pose.hip), Flat(V3.Mix(pose.hip, pose.chest, 0.5f)), Flat(pose.chest), Flat(neckEnd), Flat(pose.head) });
        o.bones.Add(new[] { Flat(pose.head), Flat(H(-2, 9, 14)), Flat(H(-4, 13, 36)) }); o.bones.Add(new[] { Flat(pose.head), Flat(H(-2, -9, 14)), Flat(H(-4, -13, 36)) });
        return o;
    }
}
