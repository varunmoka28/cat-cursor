// The future and games: Hat 10 to 15, Accessory 11 to 14. Included by cat.hlsl; Tech.cs builds what sticks out.
static const float3 techOrange = float3(1, .478, .184), techGold = float3(.914, .706, .298);
// Polished like Part.shine
float3 techSteel(float3 c, float3 n) {
    c *= lerp(.66, 1.04, smoothstep(-.75, .55, n.y)) * (1 - .20 * smoothstep(.22, .0, abs(n.y + .12)));
    return lerp(c, ((float3)(1)), .70 * smoothstep(.86, .95, dot(n, float3(-.40, .60, .69))));
}
// A line of light on a dark cloth: d is how far away its middle is, w half its width, both in units.
float3 techLine(float3 col, float3 c, float d, float w, float aa) { col = lerp(col, c, .55 * exp(-max(d - w, 0.0) / 1.7)); return lerp(col, lerp(c, ((float3)(1)), .55 * smoothstep(w, .0, d)), cover(d - w, aa * 1.5)); }
float techBox(float2 g, float2 b, float r) { g = abs(g) - b + r; return length(max(g, 0.0)) + min(max(g.x, g.y), 0.0) - r; }
// A paw, about 6 units to each side
float techPaw(float2 g) { g.x = abs(g.x); return min(max(length(g * float2(.86, 1) + float2(0, 1.7)) - 3.1, -g.y - 4.3), min(length(g - float2(1.75, 3.9)) - 1.55, length(g - float2(4.6, 1.5)) - 1.45)); }

float techDress(int wear, At q, inout float3 cloth, inout float lit) {
    int part = q.part; float on = 0; if (part == 2 || part >= 8) return 0;      // one way out at the end: the compiler takes four times as long with a return in every branch
    bool bird = aBird(q.kind), body = part == 0, limb = part >= 3 && part <= 6; float3 acc = cloth; float aa = q.aa, wide = aa * 1.5;
    // Where a picture goes: on each flank, or on the chest of a bird (on four legs the head hides it). Units from its middle
    float2 flank = float2((q.A - .52) * q.len, ((wear == 13 ? 1.52 : 1.32) - q.arc) * q.rad), chest = float2(asin(clamp(q.side, -1.0, 1.0)) * q.rad, (q.A - .50) * q.len + (q.dorsal > 0 ? 99.0 : 0.0));
    float2 spot = bird ? chest : flank;
    [branch] if (wear == 11) {                                                              // neon jacket
        float d = 99; on = body ? smoothstep(.06, .09, q.A) : part == 1 ? step(q.T, .45) : part == 3 ? 1.0 : part == 4 ? step(q.T, .84) : 0.0;
        cloth = float3(.10, .11, .18); if (body) cloth = lerp(cloth, float3(.17, .19, .30), smoothstep(.0, .06, q.dorsal - .36));
        if (body) { d = min(abs(q.arc - 1.20), q.arc) * q.rad; if (q.dorsal < 0) d = min(d, abs(q.side) * q.rad); d = min(abs(q.A - .13) * q.len, max(d, (.13 - q.A) * q.len)); }
        if (part == 4) d = abs(q.T - .76) * 15; if (part == 3) d = abs(q.T - .36) * 28;
        cloth = techLine(cloth, acc, d, .95, aa); lit = 1;
    } else if (wear == 12) {                                                              // space suit
        float3 grey = float3(.55, .60, .70); on = 1;
        float seam = body ? smoothstep(.80, .92, tri(q.A * 2.6 + .1)) : limb ? smoothstep(.74, .90, tri(q.T * 5)) : 0.0; cloth *= 1 - .17 * seam;
        if (part == 3 || part == 5) cloth = lerp(cloth, techOrange, cover(abs(q.T - .38) * 28 - 1.9, wide));
        if (part == 4 || part == 6) cloth = lerp(cloth, grey, smoothstep(.80, .83, q.T)); if (part == 7) cloth = grey;
        if (body) {                                                                // a panel with little lights that take turns
            float2 g = spot; float b = techBox(g, float2(7.2, 5), 1.8), i = clamp(floor(g.x / 4 + .5), -1.0, 1.0), r = cover(length(g - float2(i * 4, 1.5)) - 1.45, wide); float3 lamp = i < 0 ? float3(1, .32, .28) : i > 0 ? float3(.30, .95, .55) : float3(1, .82, .25);
            cloth = lerp(cloth, float3(.17, .19, .25), cover(b, wide)); cloth = lerp(cloth, float3(.80, .84, .90), cover(abs(b) - .55, wide));
            cloth = lerp(cloth, lerp(lamp * .62, lamp, .5 + .5 * sin(q.time * 2.4 + i * 2.1)), r); cloth = lerp(cloth, float3(.45, .85, 1), cover(techBox(g + float2(0, 2), float2(5, .9), .8), wide)); lit = r;
        }
    } else if (wear == 13) {                                                              // armour: plates that overlap, with gold along the edge; the paw on a red shield
        float3 mail = float3(.36, .39, .47), plate = techSteel(part == 7 ? acc * .9 : acc, q.n); on = part == 1 ? step(q.T, .5) : 1.0; cloth = part == 7 ? plate : mail;
        if (body) {
            float edge = (q.A - .10) * q.len; cloth = lerp(mail, plate, cover(-edge, wide)); cloth *= 1 - .30 * cover(abs((q.A - .34) * q.len) - .6, wide); cloth = lerp(cloth, techGold, cover(abs(edge) - 1.2, wide));
            float2 g = spot * .9; float r = length(g) - 7.6; cloth = lerp(cloth, float3(.70, .13, .20), cover(r, wide)); cloth = lerp(cloth, float3(1, .90, .62), cover(techPaw(g), wide)); cloth = lerp(cloth, techGold, cover(abs(r) - .8, wide));
        }
        bool low = part == 4 || part == 6; if (limb) { cloth = lerp(mail, plate, low ? step(.50, q.T) : step(q.T, .30)); cloth = lerp(cloth, techGold, cover(low ? abs(q.T - .56) * 15 - 1 : abs(q.T - .30) * 28 - 1, wide)); }
    } else if (part <= 1) {                                                        // jetpack: a harness of dark straps with a buckle
        float strap = abs(abs(q.side) - .62) * q.rad - 2.4, belt = body ? abs(q.A - .44) * q.len - 2.7 : 99.0; if ((part == 1 && q.T > .4) || (body && q.A < .44)) strap = 99;
        float buckle = body && q.dorsal < 0 ? techBox(float2(chest.x, (q.A - .44) * q.len), float2(4, 3.6), 1.4) : 99.0;
        cloth = lerp(float3(.17, .19, .25), acc, cover(min(belt, strap) + 1.5, wide)); cloth = lerp(cloth, techGold, cover(buckle, wide)); on = cover(min(min(strap, belt), buckle), wide);
    }
    return on;
}

// The visor's eyes shine through the dark glass, in every mood the eyes have.
float techEye(float2 e, float l, float fw, out float hole) {
    int mode = int(u.p1.z); float open = u.p1.w, r = length(e), on; hole = 0; if (mode == 0 && open < .25) mode = 2;
    [branch] if (mode == 0) { e.y /= lerp(.4, 1.0, open); r = length(e); hole = cover(r - .46, fw) * (1 - cover(length(e - float2(-.22, .26)) - .20, fw)); on = cover(r - .92, fw); }
    else if (mode == 3) { float a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1); on = cover(r - 1.05, fw) * smoothstep(.35, .6, abs(frac(r * 2.1 - a - u.view.w * 1.5) - .5) * 2); }
    else { float2 g = float2(e.x, e.y * (mode == 1 ? 1 : -1) + .45); on = cover(max(abs(length(g) - 1) - .19, -(g.y - .25)), fw); }
    return on;
}

void techMask(int hat, At q, bool over, float fa, inout float3 col, inout float lit) {
    float al = abs(q.l);
    [branch] if (hat == 10 && over) {
        // One piece of glass from ear to ear, with a notch for the nose
        float half1 = .34 - .06 * al - .09 * smoothstep(.24, .0, al) * step(q.uu, .05), d = abs(q.uu - .05 - .05 * al) - half1, inner = cover(d, fa), hole, r = abs(d) - .035; float3 c = u.hat.rgb;
        float3 g = lerp(lerp(col, c * .10 + float3(.02, .03, .07), .86), c * .55, .30 * smoothstep(-.3, .35, q.uu)); g += c * .20 * smoothstep(.10, .0, abs(q.l * .9 + q.uu * .35 - .95 * sin(q.time * 1.3)));
        float es = .245 * u.p2.w; float2 e = float2(al - .43, q.uu - .03) / es; float fw = max(fa / es / max(.3, abs(q.f)), .02), eye = techEye(e, q.l, fw, hole);
        g = lerp(g, c, .50 * exp(-max(length(e) - .9, 0.0) * 2.6)); g = lerp(g, lerp(c, ((float3)(1)), .55), eye); g = lerp(g, c * .12, hole);
        col = lerp(col, g, inner); col = lerp(col, c, .45 * exp(-max(r, 0.0) * 12)); col = lerp(col, lerp(c, ((float3)(1)), .55 * smoothstep(.0, -.035, r)), cover(r, fa)); lit = max(lit, inner);
    } else if ((hat == 13 || hat == 14) && !over && q.face) {                             // the rim of an open helmet, where the ball of Rig.TechShell comes out of the head
        float d = q.f * 19 + 1.2 - (3.1 + .67 * q.uu * 19); col = lerp(col, hat == 14 ? techGold : float3(.17, .19, .25), cover(d - 2.2, fa * 19));
    }
}
