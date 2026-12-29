import AppKit
import Metal
import MetalKit
import QuartzCore

private let shaderSource = """
#include <metal_stdlib>
using namespace metal;
struct Prim { float4 a, b, sh, up, info; };
struct U { float4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, line, inner, acc, p1, p2, p3, form, tiger, tiger2, tigerAction, tigerAction2; };
struct V { float4 pos [[position]]; };
vertex V vs(uint i [[vertex_id]]) { float2 p = float2((i << 1) & 2, i & 2); V o; o.pos = float4(p * 2 - 1, 0, 1); return o; }

static float cross2(float2 a, float2 b) { return a.x * b.y - a.y * b.x; }
// Exact distance to a capsule whose ends have different radii.
static float cone(float2 p, float2 a, float2 b, float ra, float rb) {
    float2 ba = b - a; float l2 = dot(ba, ba), dr = ra - rb;
    if (l2 <= dr * dr + 1e-4) return min(length(p - a) - ra, length(p - b) - rb);
    float l = sqrt(l2); float2 d = ba / l, q = p - a; float2 w = float2(abs(cross2(d, q)), dot(d, q));
    float s = dr / l, c = sqrt(1 - s * s), k = dot(w, float2(-s, c));
    if (k < 0) return length(w) - ra;
    if (k > c * l) return length(w - float2(0, l)) - rb;
    return dot(w, float2(c, s)) - ra;
}
static float smin(float a, float b, float k) { if (k < .01) return min(a, b); float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * .25; }
static float cover(float d, float aa) { return clamp(.5 - d / aa, 0.0, 1.0); }
static float hash(float2 p) { return fract(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }

static float4 shade(float2 at, constant U &u, constant Prim *pr, texture2d<float> tigerTex, texture2d<float> tigerSDFTex, texture2d<float> tigerActionTex, sampler tigerSampler) {
    float s = u.view.x, aa = 1.3 / s;
    float2 p = float2(at.x, u.view.y - at.y) / s;
    int n = int(u.view.z);
    float D = 1e3, best = -1e4, nearest = 1e3, S = 1e3, dh = 1e3, headZ = -1e4, dl = 1e3, legZ = -1e4;
    float dEar = 1e3, dEar2 = 1e3, contact = 1e3; int win = 0, near = 0; float wt = 0, nt = 0; float3 nrm = float3(0, 0, 1);
    for (int i = 0; i < n; i++) {
        constant Prim &q = pr[i];
        float d = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
        D = smin(D, d, q.up.w);
        float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0);
        float r = mix(q.a.w, q.b.w, t), z = mix(q.a.z, q.b.z, t);
        int part = int(q.info.x);
        if (d < nearest) { nearest = d; near = i; nt = t; }
        if (d < 0) {
            float2 off = p - mix(q.a.xy, q.b.xy, t); float h = sqrt(max(r * r - dot(off, off), 0.0));
            float zz = z + h;
            if (zz > best) { best = zz; win = i; wt = t; nrm = float3(off, h) / r; }
        }
        if (part == 2) { if (d < dh) { dh = d; headZ = z; } }
        if ((part == 4 || part == 6) && d > 0 && d < dl) { dl = d; legZ = z; }
        if (part == 8) { if (q.info.w > 0) dEar = min(dEar, d); else dEar2 = min(dEar2, d); }
        // The shadow lies on the ground, so it is as squashed as the ground is.
        float2 gy = float2(1, 2.1); float ds = cone(p * gy, q.sh.xy * gy, q.sh.zw * gy, q.a.w * .85, q.b.w * .85);
        S = smin(S, ds, 6); if (part == 7) contact = min(contact, ds);
    }
    if (best < -9e3) { win = near; wt = nt; }
    constant Prim &w = pr[win];
    int part = int(w.info.x), pat = int(u.p1.x);
    float T = mix(w.info.y, w.info.z, wt), dorsal = dot(nrm, w.up.xyz);
    float3 vF = u.headF.xyz, vL = u.headL.xyz, vU = u.headU.xyz;
    float2 hq = (p - u.headC.xy) / u.headC.w; float hh = 1 - dot(hq, hq);
    float3 hv = float3(hq, sqrt(max(hh, 0.0)));
    float f = dot(hv, vF), l = dot(hv, vL), uu = dot(hv, vU);
    bool isHead = part == 2 || part == 12;

    float3 col = u.fur.rgb; float m = 0;
    if (part <= 9 || part == 12) {
        if (pat == 1) {
            float wv = .04 * sin(dorsal * 5);
            if (part == 0 || part == 1) { float b = abs(fract((T + (part == 1 ? .1 : 0.0) + wv) * 3.4) - .5) * 2; m = smoothstep(0.0, .12, b - mix(1.02, .60, clamp(dorsal * .75 + .55, 0.0, 1.0))); }
            else if (part == 9) { float b = abs(fract(T * 5.5) - .5) * 2; m = smoothstep(.0, .15, b - .5); }
            else if (part >= 3 && part <= 6) { float b = abs(fract(T * 4 + .2) - .5) * 2; m = smoothstep(.0, .15, b - .72) * step(.2, T); }
            else if (part == 2 && hh > 0) {
                float a = max(0.0, 1 - smoothstep(.35, .95, uu));
                for (int k = -1; k <= 1; k++) { float len = k == 0 ? .30 : .42; m = max(m, (1 - smoothstep(.03, .065, abs(l - k * .2))) * smoothstep(len, len + .08, uu)); }
                if (abs(l) > .72) m = max(m, 1 - smoothstep(.03, .06, min(abs(uu - .02), abs(uu + .24))));
                (void)a;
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
            float2 c = floor(g), o = fract(g) - .5; float r = hash(c);
            m = r > .3 ? 1 - smoothstep(.2, .28, length(o - (r - .5) * .3)) : 0;
            if (part == 2 && f > .3 && uu < .25) m = 0;
            if (part == 7) m = 0;
        } else if (pat >= 6) {                                                 // hero suit
            if (part <= 1 || (part >= 3 && part <= 7)) m = 1;
            if (part == 2 && hh > 0 && f > 0) {
                float se = aa / u.headC.w;
                if (pat == 6) m = cover(max(abs(uu - .03) - .27 + .10 * abs(l) - .05 * smoothstep(.12, .0, abs(l)), abs(l) - .93), se * 1.5);   // eye mask
                else m = 1 - cover(length(float2(l * .92, uu + .62)) - .46, se * 1.5);                       // hood, open around the mouth
            } else if (part == 2 && pat == 7) m = 1;
            if (part == 2 && pat == 6 && hh > 0 && f <= 0) m = 1 - smoothstep(.08, .12, abs(uu - .03));       // the mask's band goes round
            if (part == 8 && pat == 7) m = 1;
        }
        col = mix(col, u.fur2.rgb, clamp(m, 0.0, 1.0));
        if (pat >= 6) {                                                        // boots and belt in the cape's colour
            float ac = part == 7 ? 1.0 : (part == 4 || part == 6) ? smoothstep(.70, .74, T) : part == 0 ? 1 - smoothstep(.055, .075, abs(T - .30)) : 0.0;
            col = mix(col, u.acc.rgb, ac);
        }
        if (u.p3.z == 1 && part == 7 && pat < 6) col = u.inner.rgb;                       // fox socks
        if (u.p3.z == 3 && part == 12) col = u.fur2.rgb;                       // bear muzzle
        if (part == 8 && u.p3.z != 4) {                                        // inside of the ear
            float d = w.info.w > 0 ? dEar : dEar2, low = u.p3.z == 3 ? 1.0 : smoothstep(.12, .5, T);
            col = mix(col, u.inner.rgb, cover(d + 2.9, aa * 2) * smoothstep(.15, .4, vF.z) * low);
        }
    } else if (part == 10) col = u.acc.rgb * mix(.86, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 11) col = float3(.985, .98, .96) * mix(.9, 1.0, clamp(nrm.y + .8, 0.0, 1.0));
    if (part == 11 && u.p2.z < 5 && u.p3.w == 1) col = float3(.95, .75, .25) * mix(.8, 1.05, clamp(nrm.y + .7, 0.0, 1.0));

    // Keep a raised paw legible against a matching coat, especially Midnight.
    if (part == 7 || part == 4 || part == 6) {
        float light = part == 7 ? .72 : .5 * T;
        light *= 1 - smoothstep(.1, .25, dot(col, float3(.3, .59, .11)));       // near-black only: tan and white paws keep their own colour
        col = mix(col, u.line.rgb, light * u.headF.w);
    }
    // Gently darker towards the ground, which gives light coats some volume
    col *= mix(float3(.945, .925, .90), float3(1), smoothstep(-3.0, -.6, (p.y - u.headC.y) / u.headC.w));

    // Soft crease where the head or a leg overlaps the body
    if (!isHead && part != 8 && part < 10 && headZ > best && dh > 0) col = mix(col, u.line.rgb, cover(abs(dh - .5) - .3, aa) * .85 * smoothstep(.12, .4, vF.z) * smoothstep(-.35, .75, dot(normalize(p - u.headC.xy), normalize(float2(-vF.x, -.45)))));
    if (part < 8 && !isHead && legZ + 2 > best && dl < 2) col = mix(col, u.line.rgb, cover(abs(dl - .4) - .25, aa) * .55);

    // Face
    if (isHead && hh > 0 && f > 0) {
        float es = .245 * u.p2.w, ex = .43;
        float2 e = float2(abs(l) - ex, uu - .03) / es; float fw = max(aa / u.headC.w / es * 1.1 / max(.3, abs(f)), .02);
        if (abs(l) < 1) {
            int mode = int(u.p1.z); float open = u.p1.w;
            if (mode == 0 && open < .25) mode = 2;
            if (mode == 0) {
                float2 g = float2(e.x, e.y / mix(.4, 1.0, open)); float r = length(g);
                col = mix(col, u.eye.rgb, cover(r - 1, fw));
                col = mix(col, u.pupil.rgb, cover(r - u.p3.y, fw));
                float gl = u.p3.y > .8 ? .24 : .15;                              // a glint, on the same side in both eyes
                col = mix(col, float3(1), cover(length(g - float2(-.24, .30)) - gl, fw));
            } else if (mode == 3) {
                float r = length(e), a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1);
                float sp = abs(fract(r * 2.1 - a - u.view.w * 1.5) - .5) * 2;
                col = mix(col, u.eye.rgb, cover(r - 1.05, fw) * smoothstep(.35, .6, sp));
            } else {
                float sg = mode == 1 ? 1 : -1; float2 g = float2(e.x, (e.y * sg + .45));
                float arc = max(abs(length(g) - 1) - .17, -(g.y - .25));
                float3 ec = dot(abs(u.eye.rgb - u.fur.rgb), float3(1)) > .5 && u.p3.y < .8 ? u.eye.rgb : u.pupil.rgb;
                if (dot(abs(ec - u.fur.rgb), float3(1)) < .3) ec = u.eye.rgb;
                col = mix(col, ec, cover(arc, fw));
            }
        }
        float fa = aa / u.headC.w * 1.2;
        if (u.p2.x > .03) {                                                     // open mouth
            float k = u.p2.x; float2 g = float2(l, uu + .42);
            float mth = max(length(g / float2(.20, .30 * k)) - 1, (g.y - .12 * k) / .2) * .2;
            col = mix(col, float3(.66, .13, .18), cover(mth, fa));
            col = mix(col, float3(.95, .50, .52), cover(max(mth, (length((g + float2(0, .22 * k)) / float2(.13, .12)) - 1) * .12), fa));
            float tooth = max(abs(abs(l) - .09) - .035 * clamp((g.y + .02) / (.12 * k) , 0.0, 1.0), -g.y - .02);
            col = mix(col, float3(1), cover(max(tooth, mth), fa) * step(.4, k));
        }
        if (u.p2.y >= 0) {                                                      // loading spinner on the forehead
            float2 g = float2(l, uu - .52); float r = length(g), a = atan2(g.x, g.y) / 6.28318;
            float cell = floor(a * 8 + .5), ca = cell / 8 * 6.28318; float2 c = float2(sin(ca), cos(ca)) * .155;
            float on = fract(cell / 8 - u.p2.y);
            float3 sc = dot(u.fur.rgb, float3(.33)) > .5 ? float3(.1) : float3(1);
            col = mix(col, sc, cover(length(g - c) - .036, fa) * mix(.15, 1.0, on * on) * step(r, .3));
        }
    }
    if ((u.p2.z > 0 || u.p3.z == 1 || u.p3.z == 4) && isHead && vF.z > -.25) { // nose, sits on the muzzle tip
        float reach = u.p3.z == 1 ? 1.34 : (u.p3.z == 4 ? 1.36 : (u.p3.z == 3 ? 1.12 : .97));
        float2 c = u.headC.xy + (vF.xy * reach - vU.xy * (reach > 1.05 ? .24 : .26)) * u.headC.w;
        float2 g = (p - c) / u.headC.w; float3 nc = reach > 1.05 ? float3(.1, .07, .07) : float3(.93, .50, .55);
        float w2 = (reach > 1.05 ? .15 : .085) * max(.55, abs(vF.z)), h2 = reach > 1.05 ? .11 : .06;
        col = mix(col, nc, cover((length(g / float2(w2, h2)) - 1) * h2, aa / u.headC.w));
    }

    float inside = cover(D, aa), ow = u.p1.y, rim = cover(D - ow, aa);
    float shadow = u.p3.x * (.85 * smoothstep(9.0, -12.0, S) + .75 * smoothstep(8.0, -5.0, contact));
    float halo = .10 * smoothstep(ow + 3.5, ow, D);                             // keeps the white edge readable on white pages
    float4 c = float4(0, 0, 0, max(shadow, halo));
    c = c * (1 - rim) + float4(u.outline.rgb, 1) * rim;
    c = c * (1 - inside) + float4(col, 1) * inside;

    // The tiger target lives in the same fragment pass as the cat. The
    // transition is a single signed-distance field, rather than a vertical
    // reveal or a colour cross-fade between two complete characters. The
    // silhouette is formed first. The coloured hero is sampled only after
    // the tiger contour has settled.
    if (u.form.w > 0.5 && u.form.x > 0.0001) {
        float2 local = p - u.tiger.xy;
        // The tiger is deliberately locked to the world anchor during the
        // morph. tiger2 is retained in the uniform layout for compatibility,
        // but no action rotation or squash is applied to this path.
        float2 q = local;
        // The near front paw in tiger-hero.png is centered at about 62.5% of
        // the source width. Keeping that point at q=(0,0) makes the real paw
        // sit on the same live pointer anchor in both mirrored views.
        float2 uvLeft = float2(.625 - q.x / u.tiger.z, .015 + q.y / u.tiger.w);
        float2 uvRight = float2(.625 + q.x / u.tiger.z, .015 + q.y / u.tiger.w);
        bool inLeft = uvLeft.x >= 0 && uvLeft.x <= 1 && uvLeft.y >= 0 && uvLeft.y <= 1;
        bool inRight = uvRight.x >= 0 && uvRight.x <= 1 && uvRight.y >= 0 && uvRight.y <= 1;
        // Avoid sampling outside the target's box. The base level is used for
        // the cursor-sized target so generated mip alpha cannot create a seam.
        float4 tigerLeft = float4(0.0);
        float4 tigerRight = float4(0.0);
        float4 actionLeft = float4(0.0);
        float4 actionRight = float4(0.0);
        // Outside the hero box is outside the signed-distance field. Its
        // encoded value is zero, which decodes to a positive distance.
        float4 sdfLeft = float4(0.0);
        float4 sdfRight = float4(0.0);
        if (inLeft) {
            tigerLeft = tigerTex.sample(tigerSampler, clamp(uvLeft, 0.0, 1.0), level(0.0));
            if (u.form.z > .5) sdfLeft = tigerSDFTex.sample(tigerSampler, clamp(uvLeft, 0.0, 1.0), level(0.0));
        }
        if (inRight) {
            tigerRight = tigerTex.sample(tigerSampler, clamp(uvRight, 0.0, 1.0), level(0.0));
            if (u.form.z > .5) sdfRight = tigerSDFTex.sample(tigerSampler, clamp(uvRight, 0.0, 1.0), level(0.0));
        }
        // Begin the real action-frame handoff once the tiger silhouette is
        // established. The eased blend below keeps the first action samples
        // subtle and gives the final frame a clean handoff.
        bool hasAction = u.tigerAction2.z > .5 && u.form.x > .94;
        if (hasAction) {
            // The atlas cell is already normalized. The same canvas size and
            // anchor as the hero are used, so an action frame replaces the
            // hero in place without a second layer or a geometric fake.
            // Atlas cells are square. Use one unit scale for both axes so a
            // frame is never vertically squashed to fit the hero's 150x137
            // rectangular box.
            float actionCellSize = u.tiger.z * max(.1, u.tigerAction2.w);
            float2 cellLeft = u.tigerAction2.xy + float2(-q.x / actionCellSize, q.y / actionCellSize);
            float2 cellRight = u.tigerAction2.xy + float2(q.x / actionCellSize, q.y / actionCellSize);
            // Keep bilinear filtering inside the selected cell. Both mirrored
            // samples are available so a near-vertical heading can cross-fade
            // over a short band instead of flipping the complete tiger in one
            // frame.
            bool inActionLeft = all(cellLeft >= 0.0) && all(cellLeft <= 1.0);
            bool inActionRight = all(cellRight >= 0.0) && all(cellRight <= 1.0);
            float2 inset = float2(.5 / 384.0);
            if (inActionLeft) {
                float2 actionUV = u.tigerAction.xy + clamp(cellLeft, inset, 1.0 - inset) * u.tigerAction.zw;
                actionLeft = tigerActionTex.sample(tigerSampler, actionUV, level(0.0));
            }
            if (inActionRight) {
                float2 actionUV = u.tigerAction.xy + clamp(cellRight, inset, 1.0 - inset) * u.tigerAction.zw;
                actionRight = tigerActionTex.sample(tigerSampler, actionUV, level(0.0));
            }
        }
        float leftAlpha = inLeft ? tigerLeft.a : 0.0;
        float rightAlpha = inRight ? tigerRight.a : 0.0;
        // Keep sampled colours straight until the final shape composition.
        // The render target is composited as premultiplied RGBA, so applying
        // alpha here and again below would darken every translucent edge.
        tigerLeft.a = leftAlpha;
        tigerRight.a = rightAlpha;
        // Lock the starting direction for the entire morph. This avoids the
        // previous two-image cross-fade and keeps a moving pointer from
        // exposing two mirrored bodies in one frame.
        // tiger2.w is a continuous mirror blend. Rig.swift widens the blend
        // around the side-on heading so the mirror never changes abruptly.
        float turnBlend = clamp(u.tiger2.w, 0.0, 1.0);
        float4 tiger = mix(tigerLeft, tigerRight, turnBlend);
        float4 action = mix(actionLeft, actionRight, turnBlend);
        float sdfValue = mix(sdfLeft.r, sdfRight.r, turnBlend);
        // tiger-sdf.png stores signed distance in 0...1. Its 128 source-pixel
        // range maps to 37.5 canvas units at the fixed tiger size.
        // The renderer's SDF convention is negative inside. The generated
        // asset stores positive distance inside, so invert it at decode time.
        float dTiger = (.5 - sdfValue) * 75.0;
        // The 512px SDF is sampled at cursor scale. A small transitional
        // dilation closes sub-pixel gaps at the tail root while the silhouette
        // is changing. The final stage still uses the exact undilated target.
        float dMorphTiger = dTiger - 2.5;
        float morphAvailable = u.form.w > .5 ? 1.0 : 0.0;
        // The silhouette uses twelve connected control silhouettes. Each of
        // the eleven intervals is a small, continuous signed-distance change
        // from the cat toward the tiger. The denser control path matters here
        // because the black-outline portion is the most visible part of the
        // evolution. There is no circular bridge shape and no second
        // character to cross-fade, so every display frame contains one
        // connected shadow.
        float x = clamp(u.form.x, 0.0, 1.0);
        float keyProgress = x * morphAvailable;
        float keyPosition = keyProgress * 11.0;
        float keyIndex = floor(keyPosition);
        float keyMix = smoothstep(0.0, 1.0, fract(keyPosition));
        // These are deliberately non-uniform. The early stages keep the
        // familiar cat mass while the shoulders and muzzle begin to move.
        // The later stages spend more time on the tiger head, legs and tail
        // before the colour handoff. This gives the eye several real,
        // recognizable black-silhouette frames instead of one fast jump.
        float dK1 = mix(D, dMorphTiger, .07);
        float dK2 = mix(D, dMorphTiger, .14);
        float dK3 = mix(D, dMorphTiger, .22);
        float dK4 = mix(D, dMorphTiger, .31);
        float dK5 = mix(D, dMorphTiger, .41);
        float dK6 = mix(D, dMorphTiger, .52);
        float dK7 = mix(D, dMorphTiger, .63);
        float dK8 = mix(D, dMorphTiger, .73);
        float dK9 = mix(D, dMorphTiger, .82);
        float dK10 = mix(D, dMorphTiger, .91);
        float dK11 = dTiger;
        float dShape = D;
        if (keyIndex < 1.0) dShape = mix(D, dK1, keyMix);
        else if (keyIndex < 2.0) dShape = mix(dK1, dK2, keyMix);
        else if (keyIndex < 3.0) dShape = mix(dK2, dK3, keyMix);
        else if (keyIndex < 4.0) dShape = mix(dK3, dK4, keyMix);
        else if (keyIndex < 5.0) dShape = mix(dK4, dK5, keyMix);
        else if (keyIndex < 6.0) dShape = mix(dK5, dK6, keyMix);
        else if (keyIndex < 7.0) dShape = mix(dK6, dK7, keyMix);
        else if (keyIndex < 8.0) dShape = mix(dK7, dK8, keyMix);
        else if (keyIndex < 9.0) dShape = mix(dK8, dK9, keyMix);
        else if (keyIndex < 10.0) dShape = mix(dK9, dK10, keyMix);
        else if (keyIndex < 11.0) dShape = mix(dK10, dK11, keyMix);
        else dShape = dTiger;
        // The low-resolution target SDF can lose the hero's narrow tail base
        // for one late interval. Keep that one structural joint connected,
        // then retire the bridge before the exact final target is shown.
        float tailSide = turnBlend > .5 ? -1.0 : 1.0;
        // The generated SDF has a narrow tail root at cursor scale. Keep a
        // small transitional bridge for the last fraction of the silhouette
        // change. It fades before the final sampled hero, so it cannot alter
        // the finished tiger.
        float dTailBridge = cone(p, u.tiger.xy + float2(tailSide * 42.0, 52.0), u.tiger.xy + float2(tailSide * 66.0, 63.0), 7.0, 5.0);
        float bridgeOn = smoothstep(.72, .80, x) * (1.0 - smoothstep(.95, .995, x));
        dShape = min(dShape, dTailBridge + (1.0 - bridgeOn) * 100.0);
        float shapeAlpha = cover(dShape, aa);
        // Keep the full black silhouette on screen through the final shape
        // stages. Colour starts only after the tiger outline is recognizable.
        float colourProgress = smoothstep(.88, .995, x) * morphAvailable;
        float silhouetteGate = smoothstep(.05, .13, x) * morphAvailable;
        float3 silhouette = mix(u.fur.rgb, u.fur2.rgb, .18);
        // The real frame takes over only after the contour is stable. Follower
        // slows the final spatial interval so this handoff has several display
        // samples even though it still shares the existing locate progress.
        float actionBlend = hasAction ? smoothstep(.94, 1.0, x) : 0.0;
        float3 targetBody = mix(tiger.rgb, action.rgb, actionBlend);
        float3 body = mix(silhouette, targetBody, colourProgress);
        // The atlas frame is a complete character silhouette. Once the
        // action handoff begins, fade from the morph SDF to the frame's own
        // alpha instead of multiplying it by the hero SDF. The latter cuts
        // off moving paws and tails and leaves transparent holes inside the
        // action frame.
        float finalAlpha = mix(shapeAlpha, action.a, actionBlend);
        float rimAlpha = cover(dShape - u.p1.y, aa) * (1.0 - colourProgress);
        // Compose the silhouette as premultiplied RGBA. A zero-alpha pixel
        // must also have zero RGB, otherwise the transparent Metal window can
        // produce a pale rectangle or halo over the desktop.
        float composedAlpha = finalAlpha + rimAlpha * (1.0 - finalAlpha);
        float3 shapeRGB = body * finalAlpha + u.outline.rgb * rimAlpha * (1.0 - finalAlpha);
        float4 shape = float4(shapeRGB, composedAlpha);
        // This is one silhouette field at every stage. The old cat colour and
        // all cat facial details are retired before the tiger contour moves.
        c = mix(c, shape, silhouetteGate);
    }
    return c;
}
// Coat markings have hard edges, so pixels where the colour changes are drawn from four samples.
fragment float4 fs(V in [[stage_in]], constant U &u [[buffer(0)]], constant Prim *pr [[buffer(1)]], texture2d<float> tigerTex [[texture(0)]], texture2d<float> tigerSDFTex [[texture(1)]], texture2d<float> tigerActionTex [[texture(2)]], sampler tigerSampler [[sampler(0)]]) {
    float4 c = shade(in.pos.xy, u, pr, tigerTex, tigerSDFTex, tigerActionTex, tigerSampler); float3 e = fwidth(c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06) return c;
    return (shade(in.pos.xy + float2(-.125, -.375), u, pr, tigerTex, tigerSDFTex, tigerActionTex, tigerSampler) + shade(in.pos.xy + float2(.375, -.125), u, pr, tigerTex, tigerSDFTex, tigerActionTex, tigerSampler) + shade(in.pos.xy + float2(-.375, .125), u, pr, tigerTex, tigerSDFTex, tigerActionTex, tigerSampler) + shade(in.pos.xy + float2(.125, .375), u, pr, tigerTex, tigerSDFTex, tigerActionTex, tigerSampler)) * .25;
}
"""

final class Renderer {
    static let shared = Renderer()
    let device: MTLDevice
    private let queue: MTLCommandQueue
    private let pipe: MTLRenderPipelineState
    private let tigerTexture: MTLTexture?
    private let tigerBlackTexture: MTLTexture?
    private let tigerSDFTexture: MTLTexture?
    private let tigerActionTexture: MTLTexture?
    private let tigerBlackActionTexture: MTLTexture?
    private let tigerSampler: MTLSamplerState
    private let emptyTexture: MTLTexture

    private init() {
        guard let d = MTLCreateSystemDefaultDevice(), let q = d.makeCommandQueue() else { fatalError("Metal is not available on this Mac") }
        device = d; queue = q
        let sd = MTLSamplerDescriptor()
        sd.minFilter = .linear; sd.magFilter = .linear; sd.mipFilter = .linear
        sd.sAddressMode = .clampToEdge; sd.tAddressMode = .clampToEdge
        guard let sampler = d.makeSamplerState(descriptor: sd) else { fatalError("Metal sampler is not available") }
        tigerSampler = sampler
        let emptyDesc = MTLTextureDescriptor.texture2DDescriptor(pixelFormat: .rgba8Unorm, width: 1, height: 1, mipmapped: false)
        emptyDesc.usage = [.shaderRead]; emptyDesc.storageMode = .shared
        guard let empty = d.makeTexture(descriptor: emptyDesc) else { fatalError("Metal fallback texture is not available") }
        emptyTexture = empty
        tigerTexture = Self.loadTigerTexture(device: d, name: "tiger-hero", environmentKey: "CATCURSOR_TIGER_ASSET")
        tigerBlackTexture = Self.loadTigerTexture(device: d, name: "tiger-hero-black", environmentKey: "CATCURSOR_TIGER_BLACK_ASSET")
        tigerSDFTexture = Self.loadTigerSDFTexture(device: d)
        tigerActionTexture = Self.loadTigerActionTexture(device: d, name: TigerAnimationCatalog.shared.atlasName, environmentKey: "CATCURSOR_TIGER_ACTIONS")
        tigerBlackActionTexture = Self.loadTigerActionTexture(device: d, name: "tiger-actions-black", environmentKey: "CATCURSOR_TIGER_BLACK_ACTIONS")
        if tigerTexture == nil { print("[CatCursor] tiger texture unavailable, using the procedural cat fallback") }
        if tigerBlackTexture == nil { print("[CatCursor] black tiger texture unavailable, dark skins will use the procedural cat fallback") }
        if tigerSDFTexture == nil { print("[CatCursor] tiger SDF unavailable, disabling the tiger target") }
        if tigerActionTexture == nil { print("[CatCursor] tiger action atlas unavailable, using the static tiger fallback") }
        if tigerBlackActionTexture == nil { print("[CatCursor] black tiger action atlas unavailable, dark skins will use the procedural cat fallback") }
        do {
            let lib = try d.makeLibrary(source: shaderSource, options: nil)
            let pd = MTLRenderPipelineDescriptor()
            pd.vertexFunction = lib.makeFunction(name: "vs"); pd.fragmentFunction = lib.makeFunction(name: "fs")
            pd.colorAttachments[0].pixelFormat = .bgra8Unorm
            pipe = try d.makeRenderPipelineState(descriptor: pd)
        } catch { fatalError("Shader: \(error)") }
    }

    private static func loadTigerTexture(device: MTLDevice, name: String, environmentKey: String) -> MTLTexture? {
        var urls: [URL] = []
        if let explicit = ProcessInfo.processInfo.environment[environmentKey], !explicit.isEmpty {
            urls.append(URL(fileURLWithPath: explicit))
        } else if let bundled = Bundle.main.url(forResource: name, withExtension: "png", subdirectory: "Tiger") { urls.append(bundled) }
        let loader = MTKTextureLoader(device: device)
        let options: [MTKTextureLoader.Option: Any] = [
            .origin: MTKTextureLoader.Origin.bottomLeft,
            .SRGB: false,
            .generateMipmaps: true
        ]
        var seen = Set<String>()
        for url in urls where seen.insert(url.standardizedFileURL.path).inserted {
            if let texture = try? loader.newTexture(URL: url, options: options) { return texture }
        }
        return nil
    }

    private static func loadTigerSDFTexture(device: MTLDevice) -> MTLTexture? {
        var urls: [URL] = []
        if let explicit = ProcessInfo.processInfo.environment["CATCURSOR_TIGER_SDF"], !explicit.isEmpty {
            urls.append(URL(fileURLWithPath: explicit))
        } else if let bundled = Bundle.main.url(forResource: "tiger-sdf", withExtension: "png", subdirectory: "Tiger") { urls.append(bundled) }
        let loader = MTKTextureLoader(device: device)
        let options: [MTKTextureLoader.Option: Any] = [.origin: MTKTextureLoader.Origin.bottomLeft, .SRGB: false, .generateMipmaps: true]
        var seen = Set<String>()
        for url in urls where seen.insert(url.standardizedFileURL.path).inserted {
            if let texture = try? loader.newTexture(URL: url, options: options) { return texture }
        }
        return nil
    }

    private static func loadTigerActionTexture(device: MTLDevice, name: String, environmentKey: String) -> MTLTexture? {
        var urls: [URL] = []
        if let explicit = ProcessInfo.processInfo.environment[environmentKey], !explicit.isEmpty {
            urls.append(URL(fileURLWithPath: explicit))
        } else if let bundled = Bundle.main.url(forResource: name.replacingOccurrences(of: ".png", with: ""), withExtension: "png", subdirectory: "Tiger") {
            urls.append(bundled)
        }
        let loader = MTKTextureLoader(device: device)
        let options: [MTKTextureLoader.Option: Any] = [
            .origin: MTKTextureLoader.Origin.bottomLeft,
            .SRGB: false,
            .generateMipmaps: true
        ]
        var seen = Set<String>()
        for url in urls where seen.insert(url.standardizedFileURL.path).inserted {
            if let texture = try? loader.newTexture(URL: url, options: options) { return texture }
        }
        return nil
    }

    private func encode(_ f: RigFrame, to tex: MTLTexture, scale: Float, offset: V2 = V2()) -> MTLCommandBuffer? {
        guard let cb = queue.makeCommandBuffer() else { return nil }
        let rp = MTLRenderPassDescriptor()
        rp.colorAttachments[0].texture = tex; rp.colorAttachments[0].loadAction = .clear; rp.colorAttachments[0].storeAction = .store
        guard let e = cb.makeRenderCommandEncoder(descriptor: rp) else { return nil }
        var u = f.u, prims = f.prims
        u.view.x = scale; u.view.y = Float(tex.height)
        let black = f.tigerPalette == .black
        let hero = black ? tigerBlackTexture : tigerTexture
        let actionAtlas = black ? tigerBlackActionTexture : tigerActionTexture
        let tigerShapeAssets = hero != nil && tigerSDFTexture != nil
        let tigerMotionAssets = tigerShapeAssets && actionAtlas != nil
        u.form.z = tigerShapeAssets ? 1 : 0
        u.form.w = tigerMotionAssets ? 1 : 0
        u.tigerAction2.z = actionAtlas == nil ? 0 : u.tigerAction2.z
        if offset != V2() {
            for i in prims.indices {
                prims[i].a.x -= offset.x; prims[i].a.y -= offset.y; prims[i].b.x -= offset.x; prims[i].b.y -= offset.y
                prims[i].sh -= SIMD4(offset.x, offset.y, offset.x, offset.y)
            }
            u.headC.x -= offset.x; u.headC.y -= offset.y
            u.tiger.x -= offset.x; u.tiger.y -= offset.y
        }
        e.setRenderPipelineState(pipe)
        e.setFragmentBytes(&u, length: MemoryLayout<Uniforms>.stride, index: 0)
        let buf = device.makeBuffer(bytes: prims, length: MemoryLayout<Prim>.stride * prims.count, options: .storageModeShared)
        e.setFragmentBuffer(buf, offset: 0, index: 1)
        e.setFragmentTexture(hero ?? emptyTexture, index: 0)
        e.setFragmentTexture(tigerSDFTexture ?? emptyTexture, index: 1)
        e.setFragmentTexture(actionAtlas ?? emptyTexture, index: 2)
        e.setFragmentSamplerState(tigerSampler, index: 0)
        e.drawPrimitives(type: .triangle, vertexStart: 0, vertexCount: 3)
        e.endEncoding()
        return cb
    }

    func draw(_ f: RigFrame, in layer: CAMetalLayer) {
        guard layer.drawableSize.width > 1, let dr = layer.nextDrawable(),
              let cb = encode(f, to: dr.texture, scale: Float(layer.drawableSize.width) / canvasW) else { return }
        cb.present(dr); cb.commit()
    }

    var tigerAssetAvailable: Bool { tigerTexture != nil }
    var tigerBlackAssetAvailable: Bool { tigerBlackTexture != nil }
    var tigerSDFAssetAvailable: Bool { tigerSDFTexture != nil }
    var tigerActionAssetAvailable: Bool { tigerActionTexture != nil }
    var tigerBlackActionAssetAvailable: Bool { tigerBlackActionTexture != nil }

    func tigerAssetsAvailable(for palette: TigerPalette) -> Bool {
        let hero = palette == .black ? tigerBlackTexture : tigerTexture
        let actions = palette == .black ? tigerBlackActionTexture : tigerActionTexture
        return hero != nil && tigerSDFTexture != nil && actions != nil
    }

    /// Still picture. `crop` is in canvas units (origin bottom left).
    func image(_ f: RigFrame, crop: CGRect, scale: CGFloat) -> CGImage? {
        let w = Int(crop.width * scale), h = Int(crop.height * scale)
        let td = MTLTextureDescriptor.texture2DDescriptor(pixelFormat: .bgra8Unorm, width: w, height: h, mipmapped: false)
        td.usage = [.renderTarget, .shaderRead]
        td.storageMode = device.hasUnifiedMemory ? .shared : .managed
        guard let tex = device.makeTexture(descriptor: td), let cb = encode(f, to: tex, scale: Float(scale), offset: V2(Float(crop.minX), Float(crop.minY))) else { return nil }
        if td.storageMode == .managed, let b = cb.makeBlitCommandEncoder() { b.synchronize(resource: tex); b.endEncoding() }
        cb.commit(); cb.waitUntilCompleted()
        var data = [UInt8](repeating: 0, count: w * h * 4)
        tex.getBytes(&data, bytesPerRow: w * 4, from: MTLRegionMake2D(0, 0, w, h), mipmapLevel: 0)
        guard let p = CGDataProvider(data: Data(data) as CFData) else { return nil }
        return CGImage(width: w, height: h, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!,
                       bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue), provider: p, decode: nil, shouldInterpolate: true, intent: .defaultIntent)
    }

    /// Developer-only GPU timing probe. The live app never calls this path.
    func gpuTimes(_ f: RigFrame, scale: Float, frames: Int) -> [Double] {
        let w = max(1, Int(canvasW * scale)), h = max(1, Int(canvasH * scale))
        let td = MTLTextureDescriptor.texture2DDescriptor(pixelFormat: .bgra8Unorm, width: w, height: h, mipmapped: false)
        td.usage = [.renderTarget]; td.storageMode = device.hasUnifiedMemory ? .shared : .managed
        guard let tex = device.makeTexture(descriptor: td) else { return [] }
        var times: [Double] = []; times.reserveCapacity(frames)
        for _ in 0..<frames {
            guard let cb = encode(f, to: tex, scale: scale) else { continue }
            cb.commit(); cb.waitUntilCompleted()
            let ms = (cb.gpuEndTime - cb.gpuStartTime) * 1000
            if ms.isFinite && ms > 0 { times.append(ms) }
        }
        return times
    }
}
