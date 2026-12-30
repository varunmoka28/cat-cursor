// Coats and faces of the duck (16), pig (17), mouse (18) and goat (19). A part of cat.hlsl.
// The result is how much of the second colour lies on top; anything else is mixed into `col`.
float farmCoat(At q, inout float3 col) {
    int part = q.part; float m = 0, al = abs(q.l);
    if (q.kind == 16) {                                                            // duck: a light belly, wings a shade darker
        if (part <= 1) m = smoothstep(.0, .22, -q.dorsal - .30);
        if (part == 3 || part == 4) col *= float3(.96, .91, .84);
        return m;
    }
    if (q.kind == 17) {                                                            // pig: a pale belly and trotters with a cleft
        if (part == 0 && q.T > 1.5) m = .8;
        if (part == 7) col = u.inner.rgb * .86 * (1 - .35 * smoothstep(.15, .10, abs(q.side)) * step(.25, q.T));
        if (part == 4 || part == 6) col = lerp(col, u.inner.rgb * .86, smoothstep(.84, .87, q.T));
        return m;
    }
    if (q.kind == 18) {                                                            // mouse: a white belly and cheeks, pink hands and tail
        if (part == 0 && q.T > 1.5) m = 1;
        if (part == 12) m = smoothstep(.10, -.05, q.dorsal);
        if (part == 7 || part == 9) col = u.inner.rgb;
        if (part == 4 || part == 6) col = lerp(col, u.inner.rgb, smoothstep(.90, .93, q.T));
        if (part == 9) col *= 1 - .09 * smoothstep(.55, .75, tri(q.T * 15));
        if (q.front) m = smoothstep(.0, .05, .50 - length(float2(al * .85, q.uu + .66)));
        return m;
    }
    // goat: a dark stripe on its back and through each eye, and dark stockings
    if (part <= 1) m = smoothstep(.0, .06, q.dorsal - .84 + .05 * sin(q.A * 9));
    if (part == 4 || part == 6) { m = smoothstep(.62, .68, q.T) * (1 - smoothstep(.90, .92, q.T)); col = lerp(col, u.inner.rgb, smoothstep(.90, .92, q.T)); }
    if (part == 7) col = u.inner.rgb * (1 - .35 * smoothstep(.15, .10, abs(q.side)) * step(.25, q.T));
    if (part == 8) m = 1;
    if (q.front) m = smoothstep(.0, .05, .20 - abs(al - .44 + .10 * q.uu)) * smoothstep(-.52, -.40, q.uu) * smoothstep(.92, .80, q.uu);
    else if (q.face) m = smoothstep(.0, .05, .30 - al) * smoothstep(.0, .1, q.uu);
    return m;
}

// Where a point lies on an upright plane in front of the face, `far` units before the middle of the head: to its left and up, in units of the head's radius.
float2 before(Face c, float far) {
    float2 d = (c.p - c.at) / c.R - c.F.xy * far; float k = c.L.x * c.U.y - c.L.y * c.U.x; k = abs(k) < .08 ? .08 : k;
    return float2(d.x * c.U.y - d.y * c.U.x, c.L.x * d.y - c.L.y * d.x) / k;
}
float bow(float2 g, float r, float w) { return max(abs(length(g) - r) - w, g.y + r * .35); }      // a smile: the lower part of a ring

void farmFace(At q, Face c, inout float3 col) {
    float2 hq = (c.p - c.at) / c.R; bool ball = c.head && dot(hq, hq) < 1 && q.f > 0, bare = !c.masked && q.pat < 6; float al = abs(q.l), fa = c.fa; float3 dark = lerp(u.fur.rgb * .45, u.pupil.rgb, .35);
    if (ball && bare && q.part == 2) {                                             // blush
        float2 g = float2(al - .70, q.uu + .30); col = lerp(col, lerp(col, float3(1, .42, .46), q.kind == 18 ? .28 : q.kind == 19 ? .40 : .62), smoothstep(1.0, .55, length(g / float2(.17, .12))));
    }
    if (q.kind == 16) {                                                            // the holes in its bill
        if (q.part == 14 && c.F.z > .15 && q.n.y > .1) { float2 g = before(c, 1.02); col = lerp(col, col * .55, cover(length(float2(abs(g.x) - .105, g.y + .09)) - .028, fa)); }
    } else if (q.kind == 17) {
        if (q.part == 14 && c.F.z > .1) { float2 g = before(c, 1.12); g.x = abs(g.x) - .145; g.y += .30; col = lerp(col, col * .42, cover((length(g / float2(.062, .105)) - 1) * .07, fa)); }
    } else if (q.kind == 18) {
        if (q.front && bare && al > .50 && al < .92) {                             // whiskers
            float x = (al - .50) / .42, y = q.uu + .36; [unroll] for (int i = -1; i <= 1; i++) col = lerp(col, dark, .7 * cover(abs(y - i * (.07 + .10 * x)) - .012, fa));
        }
    } else {
        int hat = int(u.p3.w), mode = int(u.p1.z); float open = u.p1.w;
        if (ball && mode == 0 && open >= .25 && hat < 9) {                         // a goat's pupil lies on its side
            float2 e = float2(al - .43, q.uu - .03) / (.245 * u.p2.w); float fw = max(fa / (.245 * u.p2.w) / max(.3, abs(q.f)), .02); e.y /= lerp(.4, 1.0, open); float r = length(e);
            if (r < 1.1) {
                float2 b = abs(e - float2(0, -.02)) - float2(.36, .16); float slot = length(max(b, 0.0)) + min(max(b.x, b.y), 0.0) - .36;
                float3 x = lerp(u.eye.rgb, u.pupil.rgb, cover(slot, fw)); x = lerp(x, u.pupil.rgb, cover(.86 - r, fw)); x = lerp(x, (float3)(1), cover(length(e - float2(-.27, .24)) - .19, fw)); col = lerp(col, x, cover(r - 1, fw));
            }
        }
        if (ball && (mode == 1 || mode == 2 || mode == 0 && open < .25) && hat < 9) {          // closed eyes are dark, on the stripe and beside it
            float es = .245 * u.p2.w; float2 g = float2((al - .43) / es, (q.uu - .03) / es * (mode == 1 ? 1 : -1) + .45); col = lerp(col, u.pupil.rgb, cover(max(abs(length(g) - 1) - .17, .25 - g.y), max(fa / es / max(.3, abs(q.f)), .02)));
        }
        if (c.head && !c.masked && c.F.z > -.2) {                                  // a soft nose, and the line down to its smile
            float2 at = c.at + (c.F.xy * 1.20 - c.U.xy * .33) * c.R, g = (c.p - at) / c.R; float wide = .15 * max(.55, abs(c.F.z)); float3 nose = lerp(u.inner.rgb, u.pupil.rgb, .45);
            col = lerp(col, nose, cover((length(g / float2(wide, .085)) - 1) * .085, fa));
            if (c.F.z > .2 && bare && u.p2.x <= .03) { float2 s = before(c, 1.17); s.y += .33; col = lerp(col, nose, cover(max(abs(s.x) - .014, max(s.y, -.17 - s.y)), fa)); col = lerp(col, nose, cover(bow(float2(abs(s.x) - .085, s.y + .15), .085, .014), fa)); }
        }
    }
}
