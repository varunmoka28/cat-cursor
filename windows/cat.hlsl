// The Mac shader, in HLSL. It is compiled twice: with PLAIN it leaves out the special coats, outfits, materials and jumps, for characters that have none of them. That one is twice as fast.
struct Prim { float4 a, b, sh, up, info; };
struct U { float4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, lineC, inner, acc, p1, p2, p3, hat, glow, wing, warp, mid; };
cbuffer C0 : register(b0) { U u; };
cbuffer C1 : register(b1) { Prim pr[176]; };                                    // as many as Rig.Most
float4 vs(uint i : SV_VertexID) : SV_Position { float2 p = float2(i & 2, (i << 1) & 2); return float4(p * 2 - 1, 0, 1); }

float cross2(float2 a, float2 b) { return a.x * b.y - a.y * b.x; }
// Exact distance to a capsule whose ends have different radii.
float cone(float2 p, float2 a, float2 b, float ra, float rb) {
    float2 ba = b - a; float l2 = dot(ba, ba), dr = ra - rb;
    if (l2 <= dr * dr + 1e-4) return min(length(p - a) - ra, length(p - b) - rb);
    float l = sqrt(l2); float2 d = ba / l, q = p - a; float2 w = float2(abs(cross2(d, q)), dot(d, q));
    float s = dr / l, c = sqrt(1 - s * s), k = dot(w, float2(-s, c));
    if (k < 0) return length(w) - ra;
    if (k > c * l) return length(w - float2(0, l)) - rb;
    return dot(w, float2(c, s)) - ra;
}
// The solid between two circles on one axis, for hats and skirts. Returns the distance on the screen; z is the depth of its front, t how far along the axis that is, n where it faces.
float disc(float2 p, float4 a, float4 b, out float z, out float t, out float3 n) {
    float3 ax = b.xyz - a.xyz; float h = max(length(ax), .01); float3 u = ax / h; float q = max(abs(u.z), .12);
    float2 o = p - a.xy, e2 = length(u.xy) > 1e-3 ? normalize(u.xy) : float2(0, 1), e1 = float2(-e2.y, e2.x);
    z = -1e4; t = 0; n = float3(0, 0, 1);
    float d = cone(p, a.xy, b.xy, a.w, b.w); if (d > 16) return d;                  // far away, where it doesn't matter
    // Seen at an angle a circle is an oval. How far it is to both of them wrapped up together: the furthest edge, looking from every side.
    float2 m = float2(abs(dot(o, e1)), dot(o, e2)); float up = dot(ax.xy, e2), at = 0; d = -1e3;
    [loop] for (int c = 0; c < 9; c++) { float w = -1.5708 + c * .3927; float2 e = float2(cos(w), sin(w)); float r = length(e * float2(1, q)), v = dot(m, e) - max(a.w * r, up * e.y + b.w * r); if (v > d) { d = v; at = w; } }
    float turn = .2; [loop] for (int f = 0; f < 5; f++) { float best = at; [unroll] for (int j = -1; j <= 1; j += 2) { float w = at + j * turn; float2 e = float2(cos(w), sin(w)); float r = length(e * float2(1, q)), v = dot(m, e) - max(a.w * r, up * e.y + b.w * r); if (v > d) { d = v; best = w; } } at = best; turn *= .5; }
    float k = (b.w - a.w) / h, s0 = dot(o, u.xy), R = a.w + k * s0, A = 1 - u.z * u.z * (1 + k * k), B = -u.z * (s0 + R * k), C = dot(o, o) - s0 * s0 - R * R, root = B * B - A * C;
    if (abs(A) < 1e-4) A = 1e-4;
    if (root >= 0) [unroll] for (int i = -1; i <= 1; i += 2) {
        float y = (-B + i * sqrt(root)) / A, l = s0 + y * u.z, r = a.w + k * l;
        if (l >= 0 && l <= h && r > .01 && y > z) { z = y; t = l / h; n = normalize((float3(o, y) - u * l) / r - k * u); }
    }
    if (abs(u.z) > 1e-3) [unroll] for (int j = 0; j <= 1; j++) {
        float y = (j * h - s0) / u.z, r = j == 0 ? a.w : b.w; float3 x = float3(o, y) - u * (j * h);
        if (dot(x, x) <= r * r && y > z) { z = y; t = j; n = j == 0 ? -u : u; }
    }
    if (z < -9e3) { t = clamp(s0 / max(dot(u.xy, u.xy) * h, 1e-3), 0.0, 1.0); z = t * ax.z; }          // on the rounded rim
    z += a.z; return d;
}
float smin(float a, float b, float k) { if (k < .01) return min(a, b); float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * .25; }
float cover(float d, float aa) { return clamp(.5 - d / aa, 0.0, 1.0); }
float hash(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }
float tri(float x) { return abs(frac(x) - .5) * 2; }                                // up and down between 0 and 1
float hash3(float3 p) { return frac(sin(dot(p, float3(41.3, 289.1, 113.7))) * 43758.5); }
float3 ink(float v) { return float3(floor(v / 65536), floor(fmod(v, 65536) / 256), fmod(v, 256)) / 255; }       // a colour packed into one number by Rig.Ink

bool aBird(int kind) { return kind == 6 || kind == 7 || kind == 16; }
// What a coat or a piece of clothing knows about the point it is painted on.
struct At {
    int pat, kind, part;        // Pattern, Animal, Part
    float A, T;                 // along the body from the hip (0) to the chest (1), and beyond at the round ends; along any other bone
    float dorsal, arc, side;    // 1 on the back and -1 on the belly; the same as an angle, 0 on the back and pi on the belly; -1 to 1 from one flank to the other
    float len, rad;             // the bone's length and thickness in canvas units: (A - .5) * len and (arc - 1.57) * rad are distances in units
    float ear;                  // 1 or -1 on an ear
    bool face, front;           // on the head's ball; and on the half of it that has the face
    float l, uu, f;             // where on that ball: to its left, up and forward. The eyes are at l = +-.43, uu = .03, the mouth at uu = -.42
    float3 n;                   // which way the surface faces on the screen: x right, y up, z towards you
    float time, aa;             // seconds; and the width of one pixel in canvas units, for cover()
};

// What painting on a face needs. A point on the front of the head has q.front, and q.l, q.uu, q.f say where; q.part 12 is the muzzle, q.part 2 the head's ball.
struct Face { float2 p; float3 F, L, U; float2 at; float R; bool head, masked; float fa; };      // p: this point on the canvas; F, L, U: forward, left and up of the head on the screen; at, R: middle and size of its ball; fa: one pixel, for cover(), in q.l and q.uu
// The coats of the wild ones. The light underside and cheeks go into `col`; the result is how much of the second colour lies on top.
// A: along the body, arc: around it, 0 on the back. al, uu, f: on the face, from its middle, up and forward.
float coat(int kind, int part, float A, float T, float dorsal, float arc, float al, float uu, float f, bool face, inout float3 col) {
    float m = 0, under = 0, zig = .14 * (tri(A * 5.5) - .5); bool front = face && f > 0;
    if (kind <= 12) {                                                              // big cats
        if (part <= 1) under = smoothstep(.30, .38, -dorsal);
        if (part == 12) under = 1;
        if (part == 7) under = .55;
        if (front) under = smoothstep(.0, .04, max(max(.44 - length(float2(al * .9, uu + .57)), .30 - length(float2(al - .72, uu + .36))), .14 - length(float2((al - .40) * .8, uu - .43))));
    }
    if (kind == 10) {                                                              // tiger
        if (part <= 1) {
            float x = (part == 1 ? T * .9 + .3 : A * 4.3) + .06 * sin(arc * 4.5);
            m = smoothstep(.0, .12, tri(x) - lerp(1.04, .58, clamp(dorsal * .62 + .52, 0.0, 1.0)));
            m = max(m, smoothstep(.0, .12, tri(x + .5) - lerp(1.04, .74, clamp(1.05 - abs(dorsal + .30) * 1.9, 0.0, 1.0))));
        }
        if (part >= 3 && part <= 6) m = smoothstep(.0, .14, tri(T * 5.2 + .1) - lerp(.98, .60, clamp(dorsal * .5 + .62, 0.0, 1.0))) * step(.06, T);
        if (part == 9) m = max(smoothstep(.0, .12, tri(T * 6.5) - .56), smoothstep(.92, .94, T));
        if (part == 8) m = smoothstep(.45, .95, T);                                // dark at the top only, or the ear looks like a hole from the side
        if (front) {
            [unroll] for (int i = 0; i < 3; i++) { float y = .47 + .16 * i, w = .30 - .05 * i; m = max(m, smoothstep(.0, .025, .052 * (1 - al / w) - abs(uu - y - al * .28))); }
            m = max(m, smoothstep(.0, .02, .026 - al) * smoothstep(.40, .46, uu));
            [unroll] for (int k = 0; k < 3; k++) { float y = .20 - .23 * k; m = max(m, smoothstep(.0, .025, .055 * clamp((al - .60) / .34, 0.0, 1.0) - abs(uu - y + (al - .6) * .35))); }
        } else if (face) m = smoothstep(.0, .12, tri(uu * 2.1 + .2) - lerp(.96, .60, clamp(uu + .6, 0.0, 1.0)));
    } else if (kind == 11) {                                                       // leopard
        if (part <= 1 || part == 2 || part == 9) {
            // Broken rings with a darker middle. On the head and on the belly they are small dots.
            bool dots = part == 2; float2 g = dots ? float2(al * 4.6 + .5, uu * 5 + 9) : part == 9 ? float2(T * 11, arc * .8 + 3) : float2((part == 1 ? T * .8 + 1.2 : A * 3.5) + 20, arc * 1.9 + .1);
            g.x += .5 * fmod(floor(g.y), 2); float2 c = floor(g), o = frac(g) - .5; float h = hash(c), h2 = hash(c + 7.3); o -= (float2(h, h2) - .5) * .20;
            float r = length(o * float2(1, .92)), a = atan2(o.y, o.x), gap = sin(a * 3 + h * 6.283);
            if (dots) m = (1 - smoothstep(.17, .24, r)) * (front ? smoothstep(.27, .33, max(uu, (al - .62) * 3 - .35)) : 1.0) * (1 - under);
            else if (part == 9 || dorsal < -.42) m = 1 - smoothstep(.22, .29, r);
            else { m = 1 - smoothstep(.0, .05, abs(r - .28) - (.075 + .05 * gap)); col = lerp(col, lerp(u.fur.rgb, u.fur2.rgb, .30), (1 - smoothstep(.24, .30, r)) * .8); }
            if (part == 9) m = max(m, max(smoothstep(.93, .95, T), smoothstep(.0, .1, tri(T * 7) - .5) * step(.66, T)));
        }
        if (part >= 3 && part <= 6) { float2 g = float2(T * 7 + part * 1.7, arc * 1.5 + part); g.x += .5 * fmod(floor(g.y), 2); float2 o = frac(g) - .5; m = (1 - smoothstep(.20, .28, length(o))) * step(.05, T); }
        if (part == 8) m = smoothstep(.45, .95, T) * .9;
    } else if (kind == 12) {                                                       // lion: the mane is built, not painted
        if (part == 9) m = smoothstep(.76, .80, T);
        if (part == 8) m = .25;
    } else if (kind == 13) {                                                       // wolf: a dark saddle, light legs and cheeks
        if (part <= 1) { m = smoothstep(.0, .07, dorsal - .42 + zig); under = smoothstep(.0, .07, -dorsal - .20 + zig); }
        if (part >= 3 && part <= 7) under = part == 3 || part == 5 ? smoothstep(.30, .46, T) : 1;
        if (part == 9) { under = smoothstep(.30, .55, T) * .45; m = smoothstep(.80, .88, T); }
        if (part == 8) m = smoothstep(.25, .55, T) * .85;
        if (part == 12) { under = 1; m = smoothstep(.50, .62, dorsal) * (1 - T) * .7; }
        if (front) {
            under = smoothstep(.0, .05, max(max(.46 - length(float2(al - .64, uu + .34)), .46 - length(float2(al, uu + .58))), .12 - length(float2((al - .36) * .9, uu - .38))));
            m = max(smoothstep(.0, .05, uu - .50 - .22 * tri(al * 2.2 + .5) + al * .15), smoothstep(.0, .04, .13 - al * .9 - max(0.0, .30 - uu) * .22) * smoothstep(-.12, -.02, uu));
            m *= 1 - under;
        } else if (face) { m = smoothstep(.18, .28, uu + zig); under = smoothstep(.10, .25, -uu) * .8; }
    } else if (kind == 14) {                                                       // husky: the second colour is its white mask, belly and legs
        if (part <= 1) m = smoothstep(.0, .06, -dorsal - .02 + zig * .8);
        if (part >= 3 && part <= 7) m = part == 3 ? smoothstep(.06, .20, T) : part == 5 ? smoothstep(.24, .36, T) : 1;
        if (part == 9) m = max(smoothstep(.80, .86, T), smoothstep(.25, .45, -dorsal) * .9);
        if (part == 12) m = 1;
        if (front) {
            m = max(max(.33 - length(float2(al - .43, uu - .02)), .66 - length(float2(al * .92, (uu + .60) * .95))), .115 - length(float2((al - .30) * .75, uu - .47)));
            m = smoothstep(.0, .04, min(m, max(al - .075 - max(0.0, uu) * .10, -.10 - uu)));          // a dark line runs down to the nose
        }
    } else {                                                                       // red panda: dark belly and legs, a light face, rings on the tail
        if (part <= 1) m = smoothstep(.0, .08, -dorsal - .16);
        if (part >= 3 && part <= 7) m = part == 3 ? smoothstep(.08, .22, T) : part == 5 ? smoothstep(.20, .34, T) : 1;
        if (part == 9) { under = smoothstep(.0, .12, tri(T * 6) - .52) * .62 * smoothstep(.08, .14, T); m = smoothstep(.93, .96, T); }
        if (part == 12) under = 1;
        if (part == 8) under = smoothstep(.22, .42, T);
        if (front) {
            under = smoothstep(.0, .04, max(max(.36 - length(float2(al * .9, uu + .52)), .27 - length(float2(al - .74, uu + .20))), .15 - length(float2((al - .42) * .75, uu - .40))));
            float2 g = float2(al - .50, uu + .42); g = float2(g.x * .94 - g.y * .34, g.y * .94 + g.x * .34); m = smoothstep(.0, .04, (1 - length(g / float2(.10, .27))) * .1);          // a tear line under each eye
        }
    }
    col = lerp(col, u.inner.rgb, clamp(under, 0.0, 1.0)); return m;
}

#ifndef PLAIN
#include "coats.hlsl"
#include "tech.hlsl"
#include "tales.hlsl"
#include "fun.hlsl"
#endif
// Clothes that are painted on: how much of this point they cover, and their colour there. `lit` is how much it shines by itself.
#ifndef PLAIN
float dress(int wear, At q, inout float3 cloth, inout float lit) {
    float on = 0;       // not with ? and :, because those run every side
    [branch] if (wear <= 14) on = techDress(wear, q, cloth, lit); else if (wear <= 20) on = talesDress(wear, q, cloth, lit); else on = funDress(wear, q, cloth, lit);
    return on;
}
#endif
// What a hat paints on the face: a mask goes under the eyes (over = false), glasses and patches on top of them.
#ifndef PLAIN
void mask(int hat, At q, bool over, float fa, inout float3 col, inout float lit) { if (hat <= 15) techMask(hat, q, over, fa, col, lit); else if (hat <= 21) talesMask(hat, q, over, fa, col, lit); else funMask(hat, q, over, fa, col, lit); }
#endif

#include "farm.hlsl"
#include "centaur.hlsl"
#include "food.hlsl"

float4 shade(float2 at) {
    float s = u.view.x, aa = 1.3 / s;
    float2 p = float2(at.x, u.view.y - at.y) / s;
#ifndef PLAIN
    if (any(u.warp.xyz)) {                                                         // squeezed or twisted, while it jumps through space
        float2 d = p - u.mid.xy, z = max(1 + u.warp.xy, .03); float a = u.warp.z * exp(-dot(d, d) / 5000); d = float2(d.x * cos(a) - d.y * sin(a), d.x * sin(a) + d.y * cos(a)) / z; p = u.mid.xy + d; aa /= clamp(min(z.x, z.y), .3, 1.0);
    }
#endif
    int n = int(u.view.z);
    float D = 1e3, best = -1e4, nearest = 1e3, S = 1e3, dh = 1e3, headZ = -1e4, dl = 1e3, legZ = -1e4, dw = 1e3, wingZ = -1e4;
    float dEar = 1e3, dEar2 = 1e3, contact = 1e3, DG = 1e3, glassZ = -1e4, dn = 1e3, dnZ = 0, glare = 1e-5; float3 glassN = float3(0, 0, 1), glassC = 1, neon = 0; int win = 0, near = 0; float wt = 0, nt = 0; float3 nrm = float3(0, 0, 1);
    [loop] for (int i = 0; i < n; i++) {
        Prim q = pr[i];
        bool flat = q.up.w < 0; float d, fz = 0, ft = 0; float3 fn = float3(0, 0, 1);
        if (flat) d = disc(p, q.a, q.b, fz, ft, fn) + q.up.w; else d = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
        int part = int(q.info.x); if (part != 23) D = smin(D, d, q.up.w);
        float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0); if (flat) t = ft;
        float r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);
#ifndef PLAIN
        if (part == 23) {                                                          // glass: you look through it, so it doesn't hide anything
            DG = min(DG, d); if (d < .6) { float2 off = p - lerp(q.a.xy, q.b.xy, t); float h = sqrt(max(r * r - dot(off, off), 0.0)), zz = flat ? fz : z + h; if (zz > glassZ) { glassZ = zz; glassN = flat ? fn : float3(off, h) / r; glassC = ink(q.info.w); } }
            continue;
        }
#endif
#ifndef PLAIN
        if (part == 22) { float w = exp(-max(d, 0.0) / 2.5); neon += ink(q.info.w) * w; glare += w; if (d < dn) { dn = d; dnZ = z + r; } }
#endif
        if (d < nearest) { nearest = d; near = i; nt = t; }
        if (d < 0) {
            float2 off = p - lerp(q.a.xy, q.b.xy, t); float h = sqrt(max(r * r - dot(off, off), 0.0));
            float zz = flat ? fz : z + h;
            if (zz > best) { best = zz; win = i; wt = t; nrm = flat ? fn : float3(off, h) / r; }
        }
        if (part == 2) { if (d < dh) { dh = d; headZ = z; } }
        if ((part == 4 || part == 6) && d > 0 && d < dl) { dl = d; legZ = z; }
        if (part == 13 && d > 0 && d < dw) { dw = d; wingZ = z; }
        if (part == 8) { if (q.info.w > 0) dEar = min(dEar, d); else dEar2 = min(dEar2, d); }
        // The shadow lies on the ground, so it is as squashed as the ground is.
        float2 gy = float2(1, 2.1); float ds = cone(p * gy, q.sh.xy * gy, q.sh.zw * gy, q.a.w * .85, q.b.w * .85);
        S = smin(S, ds, 6); if (part == 7) contact = min(contact, ds);
    }
    if (best < -9e3) { win = near; wt = nt; }
#ifndef PLAIN
    neon /= glare;
#endif
    Prim w = pr[win];
    int part = int(w.info.x), pat = int(u.p1.x), kind = int(u.p3.z);                // 5 panda, 6 penguin, 7 phoenix, 8 dragon, 9 eastern dragon, 10 tiger, 11 leopard, 12 lion, 13 wolf, 14 husky, 15 red panda, 16 duck, 17 pig, 18 mouse, 19 goat, 20 centaur, 21 food (then u.headF.w is the dish)
    bool bird = aBird(kind), drake = kind == 8 || kind == 9;
    float T = lerp(w.info.y, w.info.z, wt), dorsal = dot(nrm, w.up.xyz);
    float3 vF = u.headF.xyz, vL = u.headL.xyz, vU = u.headU.xyz;
    float2 hq = (p - u.headC.xy) / u.headC.w; float hh = 1 - dot(hq, hq);
    float3 hv = float3(hq, sqrt(max(hh, 0.0)));
    float f = dot(hv, vF), l = dot(hv, vL), uu = dot(hv, vU);
    bool isHead = part == 2 || part == 12;
    // Along the body from the hip (0) to the chest (1), and further where it is round at the ends; and around it, from the back (0) to the belly (pi).
    float3 ax = w.b.xyz - w.a.xyz; float A = part == 0 && best > -9e3 && dot(ax, ax) > 1 ? dot(float3(p, best) - w.a.xyz, ax) / dot(ax, ax) : T, arc = acos(clamp(dorsal, -1.0, 1.0));

    float3 col = u.fur.rgb; float m = 0, lit = 0; float3 crossway = cross(ax, w.up.xyz);
    At q; q.pat = pat; q.kind = kind; q.part = part; q.A = A; q.T = T; q.dorsal = dorsal; q.arc = arc; q.side = dot(nrm, crossway / max(length(crossway), 1e-3)); q.len = max(length(ax), 1.0); q.rad = w.a.w; q.ear = part == 8 ? w.info.w : 0;
    q.face = part == 2 && hh > 0; q.front = q.face && f > 0; q.l = l; q.uu = uu; q.f = f; q.n = nrm; q.time = u.view.w; q.aa = aa;
    if (part <= 9 || part == 12) {
        if (pat == 1) {
            float wv = .04 * sin(dorsal * 5);
            if (part == 0 || part == 1) { float b = abs(frac((T + (part == 1 ? .1 : 0.0) + wv) * 3.4) - .5) * 2; m = smoothstep(0.0, .12, b - lerp(1.02, .60, clamp(dorsal * .75 + .55, 0.0, 1.0))); }
            else if (part == 9) { float b = abs(frac(T * 5.5) - .5) * 2; m = smoothstep(.0, .15, b - .5); }
            else if (part >= 3 && part <= 6) { float b = abs(frac(T * 4 + .2) - .5) * 2; m = smoothstep(.0, .15, b - .72) * step(.2, T); }
            else if (part == 2 && hh > 0) {
                float a = max(0.0, 1 - smoothstep(.35, .95, uu));
                [unroll] for (int k = -1; k <= 1; k++) { float len = k == 0 ? .30 : .42; m = max(m, (1 - smoothstep(.03, .065, abs(l - k * .2))) * smoothstep(len, len + .08, uu)); }
                if (abs(l) > .72) m = max(m, 1 - smoothstep(.03, .06, min(abs(uu - .02), abs(uu + .24))));
                
            }
        } else if (pat == 2) {
            if (part == 0) m = smoothstep(.12, .2, -dorsal - .1);
            if (part == 1) m = smoothstep(.0, .1, -dorsal - .15);
            if (part == 7) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.72, .76, T);
            if (part == 9) m = smoothstep(.74, .76, T);
            if (part == 2 && hh > 0 && f > 0) m = max(smoothstep(.0, .06, .50 - length(float2(l * .95, uu + .52))), smoothstep(0.0, .03, .10 - abs(l) - max(0.0, uu) * .12) * step(uu, .7) * step(-.5, uu) * (u.p3.z == 1 ? 0.0 : 1.0));
            if (part == 12) m = step(dorsal, .25);
        } else if (pat == 3) {
            if (part == 0) m = step(.42, sin(T * 6.5 + 1.2) * .7 + dorsal * .75);
            if (part == 2 && hh > 0) m = step(.0, l * 1.1 + uu * .55 - .28 + .06 * sin(uu * 9));
            if (part == 8) m = w.info.w > 0 ? 1 : 0;
            if (part == 9) m = step(.35, T);
            if (part == 5) m = step(T, .3);
            if (u.p3.z == 4 && part == 8) m = 1;
        } else if (pat == 4) {
            if (part >= 7 && part <= 9) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.45, 1.0, T);
            if (part == 2 && hh > 0) m = 1 - smoothstep(.45, .95, length(float2(l, uu + .22)) + (f < 0 ? 1.0 : 0.0));
            if (part == 12) m = 1;
        } else if (pat == 5) {
            float2 g = part == 2 ? float2(l, uu) * 2.6 + 7 : float2(T * 4 + part * 3.1, dorsal * 2.1 + 9);
            float2 c = floor(g), o = frac(g) - .5; float r = hash(c);
            m = r > .3 ? 1 - smoothstep(.2, .28, length(o - (r - .5) * .3)) : 0;
            if (part == 2 && f > .3 && uu < .25) m = 0;
            if (part == 7) m = 0;
        } else if (pat == 0 && kind == 5) {                                    // panda
            if (part >= 3 && part <= 8) m = part == 5 ? smoothstep(.10, .14, T) : 1;
            if (part == 0) m = smoothstep(.60, .64, T);
            if (part == 1) m = 1 - smoothstep(.20, .24, T);
            if (part == 2 && f > 0) { float2 g = float2(abs(l) - .46, uu + .02); g = float2(g.x * .88 + g.y * .47, g.y * .88 - g.x * .47); m = 1 - smoothstep(.95, 1.05, length(g / float2(.29, .40))); }
        } else if (pat == 0 && kind == 6) {                                    // penguin
            if (part <= 1) m = smoothstep(.0, .05, -dorsal - .02);
            if (part == 2 && hh > 0 && f > 0) m = smoothstep(.0, .04, max(.47 - length(float2(abs(l) - .37, uu - .02)), .62 - length(float2(l, (uu + .52) * .9))));
        } else if (pat == 0 && kind == 7) {                                    // phoenix
            if (part <= 1) m = smoothstep(.0, .75, -dorsal) * .85;
            if (part == 9) m = smoothstep(.25, .9, T);
            if (part == 2 && hh > 0 && f > 0) m = smoothstep(.0, .04, max(.36 - length(float2(abs(l) - .40, uu - .02)), .40 - length(float2(l, uu + .40)))) * .9;
        } else if (pat == 0 && drake) {                                        // dragon: a pale belly in plates
            if (part <= 1 || part == 9) m = smoothstep(.0, .05, -dorsal - (part == 9 ? .30 : .16)) * (1 - .22 * smoothstep(.36, .44, abs(frac((T + (part == 1 ? .1 : 0.0)) * (part == 9 ? 9 : 4.5)) - .5)));
            if (part == 12) m = smoothstep(.0, .06, -dorsal - .05);
            if (part == 2 && hh > 0 && f > 0) m = smoothstep(.0, .05, .34 - length(float2(l * .8, uu + .62)));
        } else if (pat == 0 && kind >= 16) { [branch] if (kind <= 19) m = farmCoat(q, col); else if (kind == 20) m = centaurCoat(q, col); else m = foodCoat(q, int(u.headF.w), col); }
        else if (pat == 0 && kind >= 10) m = coat(kind, part, A, T, dorsal, arc, abs(l), uu, f, part == 2 && hh > 0, col);
        else if (pat == 6 || pat == 7) {                                       // hero suit
            if (part <= 1 || (part >= 3 && part <= 7)) m = 1;
            if (part == 2 && hh > 0 && f > 0) {
                float se = aa / u.headC.w;
                if (pat == 6) m = cover(max(abs(uu - .03) - .27 + .10 * abs(l) - .05 * smoothstep(.12, .0, abs(l)), abs(l) - .93), se * 1.5);   // eye mask
                else m = 1 - cover(length(float2(l * .92, uu + .62)) - .46, se * 1.5);                       // hood, open around the mouth
            } else if (part == 2 && pat == 7) m = 1;
            if (part == 2 && pat == 6 && hh > 0 && f <= 0) m = 1 - smoothstep(.08, .12, abs(uu - .03));       // the mask's band goes round
            if (part == 8 && pat == 7) m = 1;
        }
        col = lerp(col, u.fur2.rgb, clamp(m, 0.0, 1.0)); if (kind == 20 && pat > 0 && pat < 6) centaurSkin(q, col);
#ifndef PLAIN
        if (pat >= 8) col = special(q, lit);
#endif
        if (pat == 6 || pat == 7) {                                            // boots and belt in the cape's colour
            float ac = part == 7 ? 1.0 : (part == 4 || part == 6) ? smoothstep(.70, .74, T) : part == 0 ? 1 - smoothstep(.055, .075, abs(T - .30)) : 0.0;
            col = lerp(col, u.acc.rgb, ac);
        }
        if (u.p3.z == 1 && part == 7 && pat < 6) col = u.inner.rgb;            // fox socks
        if (u.p3.z == 3 && part == 12 && pat < 8) col = u.fur2.rgb;            // bear muzzle
        if (bird && pat < 6 && (part == 7 || (part == 6 && kind != 6))) col = u.inner.rgb;   // a bird's feet
        if (part == 8 && u.p3.z != 4 && pat < 8) {                             // inside of the ear
            float d = w.info.w > 0 ? dEar : dEar2, low = kind == 3 || (kind >= 10 && kind <= 12) ? 1.0 : smoothstep(.12, .5, T);
            col = lerp(col, kind == 15 && pat == 0 ? u.fur2.rgb : u.inner.rgb, cover(d + 2.9, aa * 2) * smoothstep(.15, .4, vF.z) * low);
        }
        int wear = int(u.hat.w);
#ifndef PLAIN
        if (wear >= 11) { float3 cloth = u.acc.rgb; float shine = 0, on = clamp(dress(wear, q, cloth, shine), 0.0, 1.0); col = lerp(col, cloth, on); lit = lerp(lit, shine, on); }
        else
#endif
        if (wear >= 6 && (part <= 1 || (part >= 3 && part <= 6))) {                 // knitwear, a shirt, overalls, the top of a dress
            float3 cloth = u.acc.rgb, cream = float3(.985, .96, .90); float on = 0; bool light = dot(u.acc.rgb, float3(.3, .59, .11)) > .62;
            float len = max(length(ax), 1.0), side = part <= 1 ? abs(dot(nrm, normalize(cross(ax, w.up.xyz) + float3(0, 0, 1e-4)))) : 0;
            if (wear <= 8) {
                on = part == 0 ? smoothstep(.10, .13, A) : part == 1 ? step(T, .40) : part == 3 ? (wear == 8 ? step(T, .27) : 1.0) : part == 4 ? (wear == 8 ? 0.0 : step(T, .84)) : 0.0;
                float hem = part == 0 ? 1 - smoothstep(.19, .21, A) : part == 4 ? smoothstep(.75, .77, T) : 0.0;
                if (wear == 6) {                                                    // stripes
                    float3 knit = light ? u.acc.rgb * .62 : cream; float b = part == 0 ? max(smoothstep(.0, .06, .055 - abs(A - .42)), smoothstep(.0, .06, .055 - abs(A - .68))) : part == 3 ? smoothstep(.0, .03, .055 - abs(T - .32)) : 0.0;
                    cloth = lerp(cloth, knit, b * 8 > 1 ? 1.0 : b * 8);
                }
                if (wear <= 7) cloth *= 1 - .16 * hem;
                if (wear == 8) {                                                    // a star on each side, or on a bird's chest
                    if (part == 3) cloth = lerp(cloth, float3(1, .82, .20), smoothstep(.20, .22, T));
                    if (part == 0) {
                        float2 g = bird ? float2(asin(min(side, 1.0)) * w.a.w + (dorsal > 0 ? 99.0 : 0.0), (A - (kind == 6 ? .44 : .33)) * len) * (kind == 6 ? 1.2 : 1.6) : float2((A - .56) * len, (1.35 - arc) * w.a.w); float a = atan2(g.x, g.y), k = abs(frac(a / 1.2566 + .5) - .5) * 1.2566, r = length(g);
                        float2 h = r * float2(sin(k), cos(k)); float e = dot(h - float2(0, 8.2), normalize(float2(6.35, 1.85 + 2.6)));
                        cloth = lerp(cloth, light ? float3(.86, .20, .16) : float3(1, .82, .20), cover(e, aa * 1.5));
                    }
                }
            } else if (wear == 9) {
                // Trousers with a bib in front, and straps over the shoulders.
                float strap = smoothstep(.0, .04, .13 - abs(side - .50)) * (part == 1 ? step(T, .42) : step(.3, A)), bib = smoothstep(.0, .03, min(1.12 - A, -dorsal - .62));
                on = part <= 1 ? max(part == 0 ? max(1 - smoothstep(.56, .59, A), bib) : 0.0, strap) : part == 5 ? 1.0 : part == 6 ? step(T, .80) : 0.0;
                if (part == 0) { cloth = lerp(cloth, light ? cloth * .7 : lerp(cloth, float3(1, 1, 1), .45), smoothstep(.0, .015, .022 - abs(A - .53)) * (1 - strap) * (1 - bib)); cloth = lerp(cloth, float3(1, .82, .25), cover(length(float2((A - (dorsal < 0 ? 1.02 : .57)) * len, (side - .50) * w.a.w)) - 2.1, aa * 1.5)); }
                if (part == 6) cloth = lerp(cloth, lerp(cloth, float3(1, 1, 1), .45), smoothstep(.70, .72, T));
            } else on = part == 0 ? smoothstep(.40, .43, A) : part == 1 ? step(T, .12) : part == 3 ? step(T, .16) : part == 5 ? 1.0 : 0.0;
            col = lerp(col, cloth, on);
        }
    } else if (part == 10) col = u.acc.rgb * lerp(.86, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 11) col = float3(.985, .98, .96) * lerp(.9, 1.0, clamp(nrm.y + .8, 0.0, 1.0));
    else if (part == 13) col = (kind == 8 ? lerp(u.fur.rgb, u.wing.rgb, smoothstep(.12, .2, T)) : lerp(lerp(u.fur.rgb, u.fur2.rgb, smoothstep(.45, .85, T)), u.wing.rgb, smoothstep(.88, .96, T))) * w.info.w;
    else if (part == 14) col = u.inner.rgb * lerp(.84, 1.0, clamp(nrm.y + .7, 0.0, 1.0)) * (w.info.w > 0 ? .86 : 1.0);
    else if (part == 15) col = (kind == 7 ? lerp(u.fur.rgb, u.wing.rgb, smoothstep(.2, .85, T)) : u.wing.rgb) * lerp(.88, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 16) { col = lerp(u.fur2.rgb, lerp(u.fur2.rgb, u.fur.rgb, .35), smoothstep(.2, 1.0, T)) * w.info.w * lerp(.86, 1.0, clamp(nrm.y + .8, 0.0, 1.0)); }      // mane
    else if (part == 17) {                                                         // a hat
        col = u.hat.rgb * lerp(.86, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
        if (int(u.p3.w) == 3) col *= 1 - .13 * smoothstep(.72, .95, tri(T * 6.5 + .5)) - .10 * smoothstep(.06, .02, T) - .05 * smoothstep(.86, 1.0, tri(atan2(nrm.y, nrm.x) * 5));     // rings and ribs of a palm-leaf hat
    }
    else if (part == 18) col = lerp(u.hat.rgb * .70, u.hat.rgb * .82, clamp(nrm.y + .5, 0.0, 1.0));
    else if (part == 19) col = float3(1, .80, .26) * lerp(.82, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 20) col = ink(w.info.w) * lerp(.87, 1.0, clamp(nrm.y + .7, 0.0, 1.0));                         // anything, in a colour of its own

#ifndef PLAIN
    else if (part == 21) {                                                         // the same, but polished: a dark horizon, a bright sky and a glint
        col = ink(w.info.w); col *= lerp(.66, 1.04, smoothstep(-.75, .55, nrm.y)) * (1 - .20 * smoothstep(.22, .0, abs(nrm.y + .12)));
        col = lerp(col, ((float3)(1)), .70 * smoothstep(.86, .95, dot(nrm, float3(-.40, .60, .69))));
    }
    else if (part == 22) { col = lerp(ink(w.info.w), ((float3)(1)), .85 * smoothstep(.30, .85, -dn / max(lerp(w.a.w, w.b.w, wt), .1))); lit = 1; }   // a neon tube, white in the middle

    // A neon tube also lights what is next to it.
    float beat = .90 + .10 * sin(u.view.w * 3.1);
    if (part != 22 && dn < 40) col = lerp(col, neon, .34 * beat * exp(-max(dn, 0.0) / 4) * smoothstep(-16, -4, dnZ - best));
#endif

    // Gently darker towards the ground, which gives light coats some volume
    col *= lerp(lerp(float3(.945, .925, .90), ((float3)(1)), smoothstep(-3.0, -.6, (p.y - u.headC.y) / u.headC.w)), ((float3)(1)), lit);

    // Soft crease where the head or a leg overlaps the body
    if (!isHead && part != 8 && part < 10 && headZ > best && dh > 0) col = lerp(col, u.lineC.rgb, cover(abs(dh - .5) - .3, aa) * .85 * smoothstep(.12, .4, vF.z) * smoothstep(-.35, .75, dot(normalize(p - u.headC.xy), normalize(float2(-vF.x, -.45)))));
    if ((part < 8 || (kind == 20 && part == 9)) && (!isHead || kind == 21) && legZ + 2 > best && dl < 2) col = lerp(col, u.lineC.rgb, cover(abs(dl - .4) - .25, aa) * .55);

    if (part < 10 && !isHead && wingZ + 2 > best && dw < 2) col = lerp(col, u.lineC.rgb, cover(abs(dw - .4) - .25, aa) * .55);
    if (kind == 7 && part == 9 && w.info.z == 1) { float e = length(p - w.b.xy); col = lerp(lerp(col, u.wing.rgb, cover(e - 5.6, aa * 2)), u.fur.rgb, cover(e - 2.3, aa * 1.5)); }     // an eye on every plume

    // Face
    int hat = int(u.p3.w);
#ifndef PLAIN
    if (hat >= 10 && (isHead || part == 8)) mask(hat, q, false, aa / u.headC.w * 1.2, col, lit);
#endif
    if (isHead && hh > 0 && f > 0) {
        float es = .245 * u.p2.w, ex = .43;
        float2 e = float2(abs(l) - ex, uu - .03) / es; float fw = max(aa / u.headC.w / es * 1.1 / max(.3, abs(f)), .02);
        if (abs(l) < 1) {
            int mode = int(u.p1.z); float open = u.p1.w;
            if (mode == 0 && open < .25) mode = 2;
            if (mode == 0) {
                float2 g = float2(e.x, e.y / lerp(.4, 1.0, open)); float r = length(g);
                col = lerp(col, u.eye.rgb, cover(r - 1, fw));
                col = lerp(col, u.pupil.rgb, cover(r - u.p3.y, fw));
                float gl = u.p3.y > .8 ? .24 : .15;                              // a glint, on the same side in both eyes
                col = lerp(col, ((float3)(1)), cover(length(g - float2(-.24, .30)) - gl, fw));
            } else if (mode == 3) {
                float r = length(e), a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1);
                float sp = abs(frac(r * 2.1 - a - u.view.w * 1.5) - .5) * 2;
                col = lerp(col, u.eye.rgb, cover(r - 1.05, fw) * smoothstep(.35, .6, sp));
            } else {
                float sg = mode == 1 ? 1 : -1; float2 g = float2(e.x, (e.y * sg + .45));
                float arc = max(abs(length(g) - 1) - .17, -(g.y - .25));
                float3 ec = dot(abs(u.eye.rgb - u.fur.rgb), ((float3)(1))) > .5 && u.p3.y < .8 ? u.eye.rgb : u.pupil.rgb;
                if (dot(abs(ec - u.fur.rgb), ((float3)(1))) < .3) ec = u.eye.rgb;
                if (kind >= 5) ec = dot(abs(u.eye.rgb - col), ((float3)(1))) > .5 ? u.eye.rgb : u.pupil.rgb;    // these have markings around the eyes
                col = lerp(col, ec, cover(arc, fw));
            }
        }
        float fa = aa / u.headC.w * 1.2;
#ifndef PLAIN
        if (hat >= 10) mask(hat, q, true, fa, col, lit);
#endif
        if (hat == 9) {                                                                  // sunglasses
            float2 g = float2(abs(l) - ex, uu - .01), b = abs(g - float2(0, .02)) - float2(.17, .10); float lens = length(max(b, 0.0)) + min(max(b.x, b.y), 0.0) - .14 + max(0.0, -g.y) * .10;
            float frame = min(lens - .045, max(abs(uu - .11 - .05 * (1 - abs(l) / .15)) - .035, abs(l) - .16)); frame = min(frame, max(abs(uu - .12) - .035, .70 - abs(l)));
            col = lerp(col, u.hat.rgb, cover(frame, fa));
            float3 glass = lerp(float3(.05, .06, .09), float3(.25, .29, .38), clamp((uu + .25) * 1.5, 0.0, 1.0)); glass = lerp(glass, float3(.80, .88, .98), .75 * smoothstep(.02, .0, abs(g.x * .8 + g.y * .6 + .07) - .03));
            col = lerp(col, glass, cover(lens, fa));
        }
        if (u.p2.x > .03 && hat != 20) {                                        // open mouth, unless a ninja's mask covers it
            float k = u.p2.x; float2 g = float2(l, uu + .42);
            float mth = max(length(g / float2(.20, .30 * k)) - 1, (g.y - .12 * k) / .2) * .2;
            col = lerp(col, float3(.66, .13, .18), cover(mth, fa));
            col = lerp(col, float3(.95, .50, .52), cover(max(mth, (length((g + float2(0, .22 * k)) / float2(.13, .12)) - 1) * .12), fa));
            float tooth = max(abs(abs(l) - .09) - .035 * clamp((g.y + .02) / (.12 * k) , 0.0, 1.0), -g.y - .02);
            col = lerp(col, ((float3)(1)), cover(max(tooth, mth), fa) * step(.4, k));
        }
        if (u.p2.y >= 0) {                                                      // loading spinner on the forehead
            float2 g = float2(l, uu - .52); float r = length(g), a = atan2(g.x, g.y) / 6.28318;
            float cell = floor(a * 8 + .5), ca = cell / 8 * 6.28318; float2 c = float2(sin(ca), cos(ca)) * .155;
            float on = frac(cell / 8 - u.p2.y);
            float3 sc = dot(u.fur.rgb, ((float3)(.33))) > .5 ? ((float3)(.1)) : ((float3)(1));
            col = lerp(col, sc, cover(length(g - c) - .036, fa) * lerp(.15, 1.0, on * on) * step(r, .3));
        }
    }
    if (kind >= 16) {                                                              // snouts, smiles and blushes of the later ones
        Face c; c.p = p; c.F = vF; c.L = vL; c.U = vU; c.at = u.headC.xy; c.R = u.headC.w; c.head = isHead; c.masked = hat == 20; c.fa = aa / u.headC.w * 1.2;
        [branch] if (kind <= 19) farmFace(q, c, col); else if (kind == 20) centaurFace(q, c, col); else foodFace(q, c, int(u.headF.w), col);
    } else if (hat == 20) { }
    else if (drake && isHead && vF.z > -.25) {                                       // nostrils
        float2 c = u.headC.xy + (vF.xy * 1.22 - vU.xy * .16) * u.headC.w, sd = vL.xy * .17 * u.headC.w;
        col = lerp(col, u.lineC.rgb * .55, cover((min(length(p - c - sd), length(p - c + sd)) / u.headC.w - .042), aa / u.headC.w));
    } else if ((u.p2.z > 0 || kind == 1 || kind == 4 || kind == 13 || kind == 14) && isHead && vF.z > -.25) { // nose, sits on the muzzle tip
        float reach = kind == 1 ? 1.34 : kind == 4 ? 1.36 : kind == 3 || kind == 5 ? 1.12 : kind == 13 ? 1.33 : kind == 14 ? 1.25 : kind == 15 ? 1.07 : kind >= 10 ? 1.09 : .97;
        float2 c = u.headC.xy + (vF.xy * reach - vU.xy * (reach > 1.05 ? .24 : .26)) * u.headC.w;
        float2 g = (p - c) / u.headC.w; float3 nc = kind >= 10 && kind <= 12 ? float3(.72, .34, .32) : reach > 1.05 ? float3(.1, .07, .07) : float3(.93, .50, .55);
        float w2 = (reach > 1.05 ? .15 : .085) * max(.55, abs(vF.z)), h2 = reach > 1.05 ? .11 : .06;
        col = lerp(col, nc, cover((length(g / float2(w2, h2)) - 1) * h2, aa / u.headC.w));
    }

    float inside = cover(D, aa), ow = u.p1.y, rim = cover(D - ow, aa);
    float shadow = u.p3.x * (.85 * smoothstep(9.0, -12.0, S) + .75 * smoothstep(8.0, -5.0, contact));
    float halo = .10 * smoothstep(ow + 3.5, ow, D);                             // keeps the white edge readable on white pages
    float4 c = float4(0, 0, 0, max(shadow, halo));
#ifndef PLAIN
    if (DG < 900) rim = max(rim, cover(DG - ow, aa) * (1 - cover(DG, aa)));
#endif
    c = c * (1 - rim) + float4(u.outline.rgb, 1) * rim;
    // Light that leaves the character: from neon tubes, and from coats that glow
#ifndef PLAIN
    float beam = max(.72 * beat * exp(-max(dn, 0.0) / 6) - .03, 0.0), around = pat >= 8 ? aura(pat) * beat * exp(-max(D, 0.0) / 6) : 0.0;
    c = c * (1 - around) + float4(u.glow.rgb, 1) * around; c = c * (1 - beam) + float4(neon, 1) * beam;
#endif
    c = c * (1 - inside) + float4(col, 1) * inside;
#ifndef PLAIN
    if (DG < aa) {
        float g = cover(DG, aa) * (best > glassZ ? 1 - inside : 1.0), edge = pow(clamp(1 - glassN.z, 0.0, 1.0), 2.5), k = g * lerp(.13, .62, edge);
        c = c * (1 - k) + float4(glassC, 1) * k;
        k = g * max(.80 * smoothstep(.90, .95, dot(glassN, float3(-.50, .62, .60))), .38 * smoothstep(.10, .0, abs(dot(glassN.xy, float2(.6, -.7)) - .62)) * smoothstep(.0, .3, glassN.x));
        c = c * (1 - k) + ((float4)(1)) * k;
    }
#endif
#ifndef PLAIN
    c.rgb = lerp(c.rgb, lerp(((float3)(1)), u.glow.rgb, .30) * c.a, clamp(u.warp.w, 0.0, 1.0));
#endif
    return c;
}
// Coat markings have hard edges, so pixels where the colour changes are drawn from four samples.
#ifdef PLAIN
float4 fs(float4 pos : SV_Position) : SV_Target {
    float4 c = shade(pos.xy); float3 e = fwidth(c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06) return c;
    const float2 near[4] = { float2(-.125, -.375), float2(.375, -.125), float2(-.375, .125), float2(.125, .375) };
    float4 all = 0; [loop] for (int i = 0; i < 4; i++) all += shade(pos.xy + near[i]); return all * .25;
}
#else
// The large one would take ten times as long to compile with shade() in it twice. So it is drawn in two rounds: everything once, then again only the edges.
Texture2D once : register(t0);
float4 fs(float4 pos : SV_Position) : SV_Target { return shade(pos.xy); }
float4 edges(float4 pos : SV_Position) : SV_Target {
    int2 at = int2(pos.xy); float4 c = once.Load(int3(at, 0)); float3 e = abs(once.Load(int3(at.x ^ 1, at.y, 0)).rgb - c.rgb) + abs(once.Load(int3(at.x, at.y ^ 1, 0)).rgb - c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06) return c;
    const float2 near[4] = { float2(-.125, -.375), float2(.375, -.125), float2(-.375, .125), float2(.125, .375) };
    float4 all = 0; [loop] for (int i = 0; i < 4; i++) all += shade(pos.xy + near[i]); return all * .25;
}
#endif
