// The special coats: Pattern 8 and up. Included by cat.hlsl, which has the helpers (cover, tri, hash, hash3, smin) and the colours: u.fur, u.fur2, u.inner, u.acc, u.glow (the power colour).

// The same point, measured in canvas units, so that a star or a stone is as big on a tail as on the back.
struct Spot {
    float3 P;                   // where it is in the part's own space: along it, and two ways across; on the head to its left, up and forward
    float2 g;                   // the skin laid out flat: along the part, around it. The head has several such maps: face, sides, top and back
    float L, F;                 // -1 to 1: how far it faces the animal's left, and its front
    float al, eye, E, R;        // |l|; how far from the middle of the eye, whose edge is at 1; the units from that edge; the head's radius in units
};
Spot spot(At q) {
    Spot s; s.R = u.headC.w; float es = .245 * u.p2.w; s.al = abs(q.l); s.eye = length(float2(s.al - .43, q.uu - .03)) / es; s.E = (s.eye - 1) * es * s.R;
    // Legs and tail swing, so their own `dorsal` turns over. The body (always the first bone) tells where front and left are.
    float3 F = normalize(pr[0].b.xyz - pr[0].a.xyz + float3(1e-4, 0, 0)), U = pr[0].up.xyz, L = cross(F, U); s.L = dot(q.n, L); s.F = dot(q.n, F);
    if (q.part <= 1) { float x = q.part == 0 ? q.A * q.len : q.T * q.len + 41; s.P = float3(x, q.dorsal * q.rad, q.side * q.rad); s.g = float2(x, atan2(q.side, q.dorsal + 1e-5) * q.rad); }
    else if (q.part == 2) {
        s.P = float3(q.l, q.uu, q.f) * s.R; float3 a = abs(float3(q.l, q.uu, q.f * (q.f > 0 ? 1.3 : 1.0)));
        s.g = s.R * (a.z > max(a.x, a.y) ? float2(q.l, q.uu) + (q.f > 0 ? 6 : 12) : a.x > a.y ? float2(-q.f, q.uu) + (q.l > 0 ? 18 : 24) : float2(q.l, -q.f) + 30);
    }
    else if (q.part == 12) { s.P = float3(q.l, q.uu, q.f) * s.R; s.g = (float2(q.l, q.uu) + 6) * s.R; }
    else if (q.part == 8) { float x = q.T * 22 + 11 * q.ear; s.P = float3(x, q.dorsal * 5, q.side * 5); s.g = float2(x, atan2(q.side, q.dorsal + 1e-5) * 5); }
    else if (q.part == 9) { s.P = float3(q.T * 60 + 90, (s.F + dot(q.n, U)) * 3.5, s.L * 5); s.g = float2(q.T * 60 + 90, atan2(s.L, (s.F + dot(q.n, U)) * .7 + 1e-5) * 5); }
    else { float x = q.T * 27 + (q.part >> 1) * 50 + (q.part == 7 ? 27 : 0); s.P = float3(x, s.F * 6.4, s.L * 6.4); s.g = float2(x, atan2(s.L, s.F + 1e-5) * 6.4); }
    return s;
}
float2 turn(float2 p, float a) { float c = cos(a), s = sin(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }
bool isLeg(int part) { return part >= 3 && part <= 6; }
bool isLow(int part) { return part == 4 || part == 6; }

// Stones: the space is filled with random points; x is how far it is to the border between the two nearest, y the number of the nearest.
float2 stones(float3 p) {
    float3 c = floor(p - .5); float a = 9, b = 9, id = 0;
    [loop] for (int i = 0; i < 8; i++) {
        float3 k = c + float3(i & 1, (i >> 1) & 1, i >> 2); float h = hash3(k); float3 o = k + .5 + (float3(h, frac(h * 57.31), frac(h * 173.7)) - .5) * .62 - p; float d = length(o);
        if (d < a) { b = a; a = d; id = h; } else b = min(b, d);
    }
    return float2(b - a, id);
}
// The distance to a star with four points that are r long.
float spark(float2 p, float r) { p = abs(p); return (sqrt(p.x + .02) + sqrt(p.y + .02) - sqrt(r)) * sqrt(r) * .8; }
// A field of twinkling stars in squares of `size`: how much of this point is star.
float stars(float2 g, float size, float r, float share, bool points, At q) {
    float2 c = floor(g / size); float h = hash(c), k = frac(h * 91.7); if (h > share) return 0;
    float2 o = g - (c + .5) * size - (float2(k, frac(h * 377.1)) - .5) * (size - 2.4 * r);
    float t = .62 + .38 * sin(q.time * (1.2 + 1.6 * k) + h * 40); return cover(points ? spark(o, r * 1.5 * (.7 + .3 * t)) : length(o) - r, q.aa) * t;
}
// The distance to a cherry blossom with five notched petals.
float blossom(float2 p, float r) { float k = (frac(atan2(p.x, p.y + 1e-5) / 1.2566 + .5) - .5) * 1.2566, l = length(p); float2 q = float2(abs(sin(k)), cos(k)) * l / r; return max(length((q - float2(0, .60)) * float2(1, .92)) - .385, (q.y - q.x * 1.3 - .86) * .6) * r; }

float3 galaxy(At q, Spot s, inout float lit) {
    float3 P = s.P * .085; float w = sin(P.x * 1.7 + sin(P.y * 2.3 + q.time * .13) * 1.2) + sin(P.y * 2.1 - P.z * 1.6 + 1.3 + sin(P.x * 1.9)) + .6 * sin(P.z * 3.1 + P.x * 2.2 + q.time * .17);
    float neb = smoothstep(-.7, 1.9, w), core = smoothstep(1.0, 2.3, w), band = 9;
    if (q.part <= 1) band = abs(abs(s.g.y) - 15 - 5 * sin(s.g.x * .11)); else if (q.part == 9) band = abs(s.P.z + 3 * sin(q.T * 9)) + 1;
    if (q.part == 2 && !q.front) band = abs(q.uu - .30 - .35 * q.l) * s.R;
    if (q.part == 7 || q.part == 9) neb = max(neb, smoothstep(.45, 1.0, q.T)); if (q.part == 8) neb = max(neb, smoothstep(.2, .9, q.T));
    if (q.front) { neb = max(neb, exp(-max(s.eye - 1, 0.0) * 1.5)); core = max(core * .4, .85 * exp(-max(s.eye - 1, 0.0) * 3.0)); float c = length(float2(s.al - .62, q.uu + .36)) / .2; core = max(core, .7 * exp(-c * c)); }
    if (q.part == 12) { neb = .75; core = .15; } if (q.part == 7) { neb = 1; core = .25; }
    float3 col = lerp(u.fur.rgb, u.fur2.rgb, neb * .85); col = lerp(col, u.inner.rgb, core * .55);
    float milk = exp(-band * band / 16); col = lerp(col, lerp(u.glow.rgb, ((float3)(1)), .35), milk * .60);
    if (q.part == 8 && q.dorsal > 0) col = lerp(col, u.inner.rgb, .45 * smoothstep(.35, .8, q.dorsal) * smoothstep(1.0, .4, q.T));
    float st = max(stars(s.g, 5.2, .62, .55, false, q), stars(s.g + 31, 9, 1.05, .5, false, q)); if (milk > .25) st = max(st, stars(s.g + 7, 3, .5, .7, false, q));
    st = max(st, stars(s.g + 77, 14, 3.0, .55, true, q)); if (q.front) st *= smoothstep(1.35, 1.6, s.eye) * smoothstep(-.35, -.1, q.uu); if (q.part == 12 || q.part == 7) st = 0;
    col = lerp(col, float3(1, .98, .92), st); lit = max(st, .45 * neb);
    if (q.front) {                                                                 // a crescent moon on the forehead
        float2 m = float2(q.l, q.uu - .60) * s.R; float d = max(length(m) - 4.3, 3.7 - length(m - float2(2.1, 1.2))); col = lerp(col, float3(1, .93, .66), cover(d, q.aa)); if (d < 0) lit = 1;
    }
    if (q.part == 0) {                                                             // and a planet with a ring on each flank
        float2 m = turn(float2(s.g.x - q.len * .30, abs(s.g.y) - q.rad * 1.25), .5); float ring = abs(length(m * float2(1, 3.2)) - 8.2) * .55 - .65, ball = length(m) - 4.8;
        col = lerp(col, lerp(u.inner.rgb, float3(1, .90, .70), smoothstep(-.6, .6, sin(m.y * 1.5))), cover(ball, q.aa)); col = lerp(col, float3(1, .96, .85), cover(ring, q.aa) * (ball < 0 && m.y < 0 ? 0 : 1)); if (min(ball, ring) < 0) lit = .8;
    }
    return col;
}

float3 circuit(At q, Spot s, inout float lit) {
    float d = 9, run = 0, seed = 0; float3 base = lerp(u.fur.rgb, u.fur2.rgb, .35 + .65 * smoothstep(-.4, .9, q.n.y));       // d: units to the nearest line; run: along it
    if (q.part == 1) d = abs(q.T * q.len - 3) - .8;
    else if (q.part == 0) {                                                        // tracks along the body that step aside in slanted bends, with a node here and there
        float y = abs(s.g.y), x = s.g.x; float bend = 3 * clamp(tri(x / 26) * 3 - 1, 0.0, 1.0), lane = floor((y + bend) / 8.8 + .5), o = (y + bend) - lane * 8.8; if (y < 4) { lane = 0; o = y; }
        d = abs(o) * .92 - .85; run = x; seed = hash(float2(lane, 3));
        float nx = x - (floor(x / 19 - seed) + .5 + seed) * 19; float nd = length(float2(nx, o)); d = max(d, 2.0 - nd); d = min(d, abs(nd - 2.4) - .8); d = max(d, max(x - q.len * 1.02, -x - 7));
    } else if (q.part == 2) {
        float x = s.al * s.R, y = q.uu * s.R;
        if (q.f > 0) {
            d = abs(s.E - 1.3) - .75;                                              // a lit ring around the eye, from which tracks run to the forehead and the cheek
            float up = max(abs(x - 8.2 + clamp(y - 9.0, 0.0, 3.4)) - .75, max(5 - y, y - 16)); if (s.E > 1.6) d = min(d, up);
            float chip = abs(abs(x) + abs(y - 10.2) - 2.6) * .75 - .65; d = min(d, chip);
            float low = max(abs(y + 6.2 + max(0.0, x - 10.5) * .9) - .75, 8.4 - x); d = min(d, low); float nd = length(float2(x - 7.4, y + 6.2)); d = max(d, 1.6 - nd); d = min(d, abs(nd - 1.7) - .7);
            run = y > 0 ? y * 1.4 : x;
        } else { float o = y - 7.4 * floor(y / 7.4 + .5); d = abs(o) - .75; run = q.f * s.R; seed = hash(float2(floor(y / 7.4 + .5), 8)); }
    } else if (q.part == 8) { d = (abs(q.dorsal - .26) - .32) * 3.5; base = lerp(base, u.inner.rgb, step(.5, q.dorsal)); run = q.T * 22; }
    else if (q.part == 9) { d = tri(q.T * 4 + .5) * 7.5 - .9; if (q.T > .92) d = -1; run = q.T * 60; }
    else if (q.part == 7) base = u.inner.rgb;
    else if (isLeg(q.part)) { d = min(abs(s.F), s.F > 0 ? abs(s.L) : 1.0) * 6.4 - .8; if (isLow(q.part)) d = min(d, (abs(q.T - .90) - .035) * 27); if (q.T > .43 && q.T < .64) { float nd = length(float2((q.T - .535) * 27, s.F * 6.4)); d = max(d, 1.4 - nd); d = min(d, abs(nd - 1.7) - .75); } run = q.T * 27; seed = q.part * .13; }
    float on = cover(d, q.aa), pulse = pow(1 - abs(frac(run / 34 - q.time * .42 + seed) - .5) * 2, 6);
    float3 col = lerp(base, u.glow.rgb, .30 * exp(-max(d, 0.0) / 1.7)); col = lerp(col, lerp(u.glow.rgb * .86, ((float3)(1)), pulse * .9), on); lit = max(on, .3); return col;
}

float3 hologram(At q, Spot s, inout float lit) {
    bool tail = q.part == 9; float v = (tail ? 0 : q.n.x * .24 + q.n.y * .34) + dot(s.P, tail ? float3(.022, 0, 0) : float3(.007, .012, .008)) + q.time * .055, x = frac(v) * 3;
    float3 a = u.fur.rgb, b = u.fur2.rgb, c = u.glow.rgb, col = x < 1 ? lerp(a, b, smoothstep(0.0, 1.0, x)) : x < 2 ? lerp(b, c, smoothstep(0.0, 1.0, x - 1)) : lerp(c, a, smoothstep(0.0, 1.0, x - 2));
    col = lerp(col, u.inner.rgb, .45 * smoothstep(.2, 1.0, sin(v * 18.85)));
    col = lerp(col, ((float3)(1)), tail ? .4 * smoothstep(.6, 1.0, sin(q.T * 19)) : smoothstep(.16, .04, abs(q.n.x * .6 + q.n.y * .8 - .55)) * .7);
    if (q.part == 8) col = lerp(col, u.fur2.rgb * .95, .6 * smoothstep(.3, .6, q.dorsal) * smoothstep(1.0, .5, q.T));
    float st = stars(s.g, 15, 3.2, q.front ? 0 : .5, true, q);
    if (q.front) {
        col = lerp(col, ((float3)(1)), .75 * exp(-max(s.eye - 1, 0.0) * 4));
        st = max(st, cover(spark(float2(q.l, q.uu - .58) * s.R, 9), q.aa)); float2 h = float2(s.al - .66, q.uu + .32) * s.R; col = lerp(col, u.fur2.rgb * float3(1, .80, .90), .85 * cover(length(h * float2(1, 1.3)) - 3.2, q.aa * 2));
    }
    lit = .7; return lerp(col, ((float3)(1)), st);
}

float3 lava(At q, Spot s, inout float lit) {
    float2 v = stones(s.P / (q.part == 2 ? 13.0 : 11.5) + 20); float beat = .5 + .5 * sin(q.time * 1.5 + s.P.x * .10), hot = 0;
    if (q.part == 7) hot = .85; else if (isLow(q.part)) hot = smoothstep(.70, 1.05, q.T) * .8; else if (q.part == 9) hot = smoothstep(.62, 1.0, q.T); else if (q.part == 8) hot = smoothstep(.6, 1.0, q.T) * .30;
    float open = .5 + .5 * sin(dot(s.P, float3(.23, .31, .19)) + 2 * sin(s.P.y * .13));             // some cracks are wide open, others only a dark seam
    float w = .010 + .10 * smoothstep(.10, .85, open) + .03 * beat + .16 * hot, d = (v.x - w) * 6.5;
    if (q.front) d = min(d, s.E - 1.7 - .4 * beat);
    if (q.part == 12) d += 1.0;
    float flow = .5 + .5 * sin(dot(s.P, float3(.32, .45, .27)) - q.time * 1.8);
    float3 rock = u.fur.rgb * (.85 + .75 * v.y); rock = lerp(rock, u.fur2.rgb * .62, hot * .75); rock *= 1 - .45 * smoothstep(1.6, .2, d) * (1 - open); rock = lerp(rock, rock * 1.35 + .03, smoothstep(.2, .9, q.n.y) * .7);
    float on = cover(d, q.aa * 1.4); float3 fire = lerp(u.fur2.rgb, u.inner.rgb, clamp(smoothstep(.0, -.55, d) * .75 + flow * .45, 0.0, 1.0)); fire = lerp(fire, float3(1, .97, .80), smoothstep(.75, 1.0, flow) * smoothstep(-.2, -.7, d) * .6);
    if (q.part == 7) { lit = 1; return lerp(u.fur2.rgb * .86, u.inner.rgb, clamp(smoothstep(-.7, .8, q.n.y) * .75 + flow * .3, 0.0, 1.0)); }
    float3 col = lerp(rock, u.glow.rgb, .45 * open * exp(-max(d, 0.0) / .9)); lit = max(on, .4 * hot); return lerp(col, fire, on);
}

float3 crystal(At q, Spot s, inout float lit) {
    float3 P = s.P; if (q.part == 2 || q.part == 12) P.x = abs(P.x) + 3; float2 v = stones(P / (q.part == 2 ? 12.5 : q.part <= 1 ? 13.5 : 11.0) + 11);       // the face is cut the same on both sides
    float h = v.y, k = frac(h * 37.7); float3 col = h < .35 ? lerp(u.fur.rgb * .74, u.fur.rgb, h / .35) : h < .72 ? lerp(u.fur.rgb, u.inner.rgb, (h - .35) / .37) : lerp(u.inner.rgb, u.fur2.rgb, (h - .72) / .28);
    col *= lerp(.84, 1.06, smoothstep(-.7, .8, q.n.y)); col = lerp(col, u.glow.rgb, .25 * k);
    col = lerp(col, lerp(u.fur2.rgb, ((float3)(1)), .5), .70 * cover((v.x - .045) * 6.5, q.aa));
    col = lerp(col, ((float3)(1)), .85 * pow(.5 + .5 * sin(q.time * (.7 + .5 * k) + h * 60), 14));
    float st = stars(s.g, 17, 3.4, .5, true, q);
    if (q.front) {                                                                 // a cut gem on the forehead
        st = 0; float2 m = float2(s.al, q.uu - .56) * s.R; float d = max(m.x * .80 + max(-m.y, m.y * .45) * .62 - 3.7, m.y - 3.6); col = lerp(col, m.y > 1.3 ? ((float3)(1)) : m.x < 1.7 + m.y * .3 ? u.fur2.rgb : lerp(u.glow.rgb, u.fur.rgb, .3), cover(d, q.aa)); col = lerp(col, u.glow.rgb * .62, cover(abs(d) - .5, q.aa));
        col = lerp(col, lerp(u.fur2.rgb, ((float3)(1)), .4), .85 * cover(s.E - 1.7, q.aa));
    }
    lit = .6; return lerp(col, ((float3)(1)), st);
}

float3 pixel(At q, Spot s, inout float lit) {
    bool head = q.part == 2 || q.part == 12; float size = head ? s.R * .20 : 4.2; float2 c = floor(s.g / size + (head ? .5 : 0.0)), m = (c + (head ? 0.0 : .5)) * size; float chk = fmod(abs(c.x + c.y), 2);
    float v;                                                                       // 0 dark, 1 the main colour, 2 light; what is in between is dithered
    if (q.part <= 1) v = abs(m.y) > q.rad * 2.35 ? 1.75 : 2.35 - abs(m.y) / q.rad * .95; else if (q.part == 2) v = 1.25 + floor(q.uu / .20 + .5) * .19; else if (q.part == 12) v = 2; else if (q.part == 9) v = 1.5 - .5 * sin(c.x * 1.05); else if (q.part == 8) v = q.dorsal > .45 ? 2 : .9; else if (q.part == 7) v = 0; else v = 1.45 - (m.x - (q.part >> 1) * 50) / 27 * 1.1;
    v = clamp(v, 0.0, 2.0); float r = floor(v + (chk > .5 ? .70 : .30)); float3 col = r < .5 ? u.fur2.rgb : r < 1.5 ? u.fur.rgb : u.inner.rgb; col *= 1 - .05 * hash(c);
    if (q.front) {
        float2 k = floor(float2(s.al, q.uu) / .20 + .5);                           // blocks counted from the middle of the face
        if (k.x >= 1 && k.x <= 3 && k.y >= -1 && k.y <= 1) col = u.inner.rgb;
        if ((k.x == 3 || k.x == 4) && k.y == -2) col = float3(1, .50, .52);
        if ((k.y == 2 && k.x <= 2) || (k.y == 3 && (k.x == 0 || k.x == 2))) col = k.y == 2 && k.x == 0 ? float3(.95, .27, .33) : u.glow.rgb;        // a little crown
    }
    if (q.part == 0) {                                                             // a heart on each flank, as if it were one more life
        float2 k = floor(float2(s.g.x - q.len * .42, abs(s.g.y) - q.rad * 1.35) / 2.5 + .5); float x = abs(k.x), y = -k.y; bool on = (y == 2 && x >= 1 && x <= 2) || ((y == 1 || y == 0) && x <= 3) || (y == -1 && x <= 2) || (y == -2 && x <= 1) || (y == -3 && x == 0);
        if (on) col = k.x == -2 && y == 1 ? float3(1, .97, .88) : float3(.95, .27, .33);
    }
    return col;
}

float3 candy(At q, Spot s, inout float lit) {
    float d = 9; float3 col = lerp(u.fur.rgb, u.inner.rgb, .25 * smoothstep(.2, -.8, q.n.y));                               // d: units outside the icing
    if (q.part <= 1) { float x = s.g.x * .42 + (s.g.y > 0 ? 0 : 2); d = abs(s.g.y) - q.rad * 1.35 - 2.6 * sin(x) - 1.7 * sin(x * 1.73 + 1); }
    else if (q.part == 2) { float a = atan2(q.l, q.f); d = (.40 + .10 * cos(a * 6) + .05 * sin(a * 3 + 1) - .22 * smoothstep(.55, 1.3, abs(a)) - q.uu) * s.R; }
    else if (q.part == 8) d = -3;
    float on = cover(d, q.aa);
    if (d > 0) col = lerp(col, col * float3(.93, .84, .86), smoothstep(2.4, .0, d));
    float3 ice = lerp(u.fur2.rgb, ((float3)(1)), .55 * smoothstep(.12, .04, abs(q.n.y - .62)) * smoothstep(.5, -.3, q.n.x)); ice *= 1 - .12 * smoothstep(-1.8, .0, d);
    if (q.part == 8) ice = lerp(ice, u.inner.rgb, smoothstep(.45, .6, q.dorsal) * smoothstep(.95, .6, q.T));
    if (q.part <= 2) {                                                             // sprinkles
        float2 c = floor(s.g / 6.8); float h = hash(c), k = frac(h * 71.3); float2 o = turn(s.g - (c + .5) * 6.8 - (float2(k, frac(h * 311)) - .5) * 2, h * 40); o.x = max(abs(o.x) - 1.25, 0.0);
        ice = lerp(ice, k < .3 ? ((float3)(1)) : k < .55 ? u.glow.rgb : k < .8 ? float3(1, .84, .32) : float3(.56, .48, .95), cover(length(o) - 1.05, q.aa) * smoothstep(-1.4, -1.9, d) * step(h, .85));
    }
    col = lerp(col, ice, on);
    if (q.part == 0 && (aBird(q.kind))) { float x = q.A * q.len; col = lerp(col, u.glow.rgb, cover(length(float2(x - q.len * (x > q.len * .4 ? .62 : .18), 3.1416 * q.rad - abs(s.g.y))) - 2.4, q.aa)); }      // birds show their front: two gumdrop buttons
    if (q.part == 9) col = lerp(((float3)(1)), u.fur2.rgb, smoothstep(-.12, .12, sin(q.T * 36 + s.L * .9)));                // a candy cane
    if (q.part == 7) col = u.glow.rgb; if (isLow(q.part)) col = lerp(col, u.glow.rgb, cover((.86 + .035 * sin(atan2(s.L, s.F + 1e-5) * 4) - q.T) * 27, q.aa));
    if (q.front) {                                                                 // lollipops for cheeks
        float2 m = float2(s.al - .66, q.uu + .33) * s.R; float r = length(m), sw = sin(atan2(m.y, m.x + 1e-5) * 3 + r * 1.3); col = lerp(col, lerp(((float3)(1)), u.fur2.rgb, smoothstep(-.25, .25, sw)), cover(r - 3.7, q.aa));
    }
    return col;
}

float3 skeleton(At q, Spot s, inout float lit) {
    float d = 9, y = abs(s.g.y), mid = sqrt(max(1 - q.n.z * q.n.z, 0.0));          // mid: how far from the middle of a limb. Its bone shows through from every side
    if (q.part == 0) {
        float x = s.g.x; d = y - 2.0 - .9 * smoothstep(.4, .7, tri(x / 8.2));
        float rx = x + y * .10, rib = abs(rx - (floor(rx / 8.2) + .5) * 8.2) - 1.75 + y * .012; float front = 3.1416 * q.rad - y; rib = max(rib, max(q.len * .36 - x, 4.2 - front)); d = min(d, rib); d = max(min(d, max(front - 2.4, q.len * .42 - x)), x - q.len * 1.06);
        float2 hip = float2(x - q.len * .02, y - q.rad * .95); d = min(d, max(length(hip) - 6.2, 2.4 - length(hip - float2(.5, .6))));
    } else if (q.part == 1) d = y - 2.6 + 1.2 * smoothstep(.6, .9, tri(q.T * 4));
    else if (q.part == 2 || q.part == 12) {
        float x = s.al * s.R, v = q.uu * s.R;
        if (q.part == 12) d = -9;
        else if (q.f > 0) d = max(min(length(float2(x, (v - 3.5) * 1.02)) - 15.2, max(x - 8.5 + .15 * max(-v - 8, 0.0), max(v, -v - 15.5))), 2.7 - s.E);      // skull and jaw, with dark sockets
        else d = 9;
        if (q.f > 0) {                                                             // teeth and a small nose
            float teeth = max(min(abs(v + 10.2) - .55, max(abs(x - 3.4 * floor(x / 3.4 + .5)) - .5, abs(v + 10.2) - 2.6)), x - 7.4); d = max(d, -teeth);
            if (q.part == 2) d = max(d, 2.3 - length(float2(x * 1.1, v + 4.6)));
        }
    }
    else if (q.part == 8) d = q.dorsal > .15 ? max((mid - .52) * 6, (q.T - .84) * 22) : 9;
    else if (q.part == 9) d = mid * 4.6 - 2.5 + 1.7 * smoothstep(.55, .95, tri(q.T * 8));
    else if (q.part == 7) d = mid * 6.2 - 4.4;
    else if (isLeg(q.part)) { d = mid * 6.5 - 1.9 - 1.5 * smoothstep(3.6, 1.6, min(abs(q.T - .53), abs(q.T - 1)) * 27); d = max(d, .7 - abs(q.T - .53) * 27); }
    float on = cover(d, q.aa); float3 bone = u.fur2.rgb * lerp(.90, 1.0, smoothstep(-.8, .4, q.n.y)), col = lerp(u.fur.rgb, u.inner.rgb, .5 * smoothstep(.1, .95, q.n.y));
    col = lerp(col, u.glow.rgb, .30 * exp(-max(d, 0.0) / 1.5)); col = lerp(col, lerp(bone, u.glow.rgb, .10 + .06 * sin(q.time * 1.6)), on);
    if (q.front) { float ring = cover(abs(s.E - .5) - .7, q.aa); col = lerp(col, u.glow.rgb, ring); on = max(on, ring); }
    lit = max(on, .3); return col;
}

float3 robot(At q, Spot s, inout float lit) {
    float seam = 9, bolt = 9, light = 9, dark = 0; float3 on = u.glow.rgb;         // units to the nearest seam, rivet and lamp; and whether this is the dark metal
    if (q.part == 0) {
        float x = s.g.x, y = abs(s.g.y), a = q.len * .08, b = q.len * .92, e = q.rad * .62; seam = min(min(abs(x - a), abs(x - b)), min(abs(y - e), abs(y - q.rad * 2.2)));
        bolt = min(length(float2(x - a - 3, y - e - 3)), length(float2(x - b + 3, y - e - 3))); bolt = min(bolt, length(float2(x - q.len * .5, y - e + 3))) - 1.15;
        // A row of lamps on each flank, that light up one after the other.
        float2 m = float2(x - q.len * .5, y - q.rad * 1.45); dark = cover(length(max(abs(m) - float2(9.4, 2.2), 0.0)) - 1.8, q.aa); float i = clamp(floor(m.x / 6.6 + .5), -1.0, 1.0); light = length(m - float2(i * 6.6, 0)) - 2.3;
        on = lerp(u.glow.rgb * .32, lerp(u.glow.rgb, ((float3)(1)), .25), smoothstep(.1, .9, .5 + .5 * sin(q.time * 2.6 - i * 1.6)));
        float heart = length(float2(x - q.len * .60, 3.1416 * q.rad - y)); if (heart < 6 && (aBird(q.kind))) { dark = 1; bolt = 9; seam = 9; light = heart - 3.6; on = lerp(u.glow.rgb, ((float3)(1)), .35 + .3 * sin(q.time * 1.7)); }      // birds stand upright and have one on the chest
    } else if (q.part == 1) dark = smoothstep(-.1, .1, sin(q.T * 26)) * .55 + .45;
    else if (q.part == 2) {
        float x = s.al * s.R, y = q.uu * s.R;
        if (q.f > 0) {
            seam = min(max(x, 8.0 - y), abs(length(float2(x * .92, y - 1)) - 14.6)); seam = min(seam, max(abs(y - 8.0), x - 13)); bolt = min(length(float2(x - 9.5, y - 10.8)), length(float2(x - 11.6, y + 6.2))) - 1.2;
            dark = cover(s.E - 2.6, q.aa); light = min(abs(s.E - .55) - .7, length(float2(x * .7, y - 12.6)) - 1.7);
        } else seam = min(abs(y - 8), abs(q.f * s.R + 5));
    }
    else if (q.part == 8) { dark = cover((.55 - q.dorsal) * 5, q.aa) * step(q.T, .86); light = (.86 - q.T) * 22; seam = abs(light); }
    else if (q.part == 9) { dark = cover((.40 - tri(q.T * 7)) * 4.3, q.aa); light = (.93 - q.T) * 60; }
    else if (q.part == 7) dark = 1;
    else if (isLeg(q.part)) { dark = cover((abs(q.T - .53) - .085) * 27, q.aa); light = length(float2((q.T - .53) * 27, s.F * 6.4)) - 1.3; on = u.fur.rgb; if (isLow(q.part)) dark = max(dark, step(.90, q.T)); }
    float hi = smoothstep(-.75, .55, q.n.y) * .38 + .70 - .10 * smoothstep(.2, .0, abs(q.n.y + .15)); float3 metal = u.fur.rgb * hi; metal = lerp(metal, ((float3)(1)), .55 * smoothstep(.09, .04, abs(q.n.y * .8 - q.n.x * .5 - .60)));
    float3 col = lerp(metal, u.fur2.rgb * hi, dark); col = lerp(col, u.fur2.rgb * .85, cover(seam - .55, q.aa) * (1 - dark)); col = lerp(col, u.fur2.rgb, cover(bolt, q.aa) * (1 - dark)); col = lerp(col, ((float3)(1)), cover(bolt + .75, q.aa) * .8);
    float l = cover(light, q.aa); lit = l; return lerp(col, on, l);
}

float3 sakura(At q, Spot s, inout float lit) {
    float3 col = u.fur.rgb, white = float3(1, .985, .98); float low = 0;
    if (q.part == 7) low = 1; else if (isLow(q.part)) low = smoothstep(.55, 1.0, q.T); else if (q.part == 9) low = smoothstep(.35, 1.0, q.T); else if (q.part <= 1) low = .55 * smoothstep(-.1, 1.0, q.dorsal); else if (q.part == 2) low = .75 * smoothstep(.15, 1.0, q.uu);
    if (q.part == 8) low = q.dorsal > .3 ? smoothstep(.05, .5, q.T) : .6;
    col = lerp(col, u.fur2.rgb, low);
    if (q.part <= 1 || q.part == 9) {                                              // petals that drift down
        float2 g = s.g; if (q.part <= 1) g.y = abs(g.y) - q.time * 1.6; else g.x -= q.time * 1.6; g += 1.2 * sin(q.time * .8); float2 c = floor(g / 15); float h = hash(c + 5); float2 o = turn(g - (c + .5) * 15 - (float2(h, frac(h * 77)) - .5) * 5, h * 30 + .6 * sin(q.time * .7 + h * 9));
        float d = max(length(o - float2(1.3, 0)), length(o + float2(1.3, 0))) - 2.9; if (h < .5) col = lerp(col, u.glow.rgb, .8 * cover(d, q.aa) * (q.part <= 1 ? smoothstep(.25, .0, q.dorsal) : 1.0));
    }
    if (q.part <= 1 || (q.part == 2 && !q.front)) {                                // blossoms on the back
        float2 g = s.g / 15; g.x += .5 * fmod(abs(floor(g.y)), 2); float2 c = floor(g); float h = hash(c); float2 o = turn((frac(g) - .5) * 15 - (float2(h, frac(h * 57)) - .5) * 2.4, h * 6); float d = blossom(o, 5.4 + 1.3 * frac(h * 91));
        if (h > .88 || (q.part <= 1 && cos((c.y + .5) * 15 / q.rad) < -.32)) d = 9;
        col = lerp(col, u.glow.rgb, .35 * cover(d - .9, q.aa)); col = lerp(col, lerp(u.fur2.rgb, white, smoothstep(.5, 3.6, length(o))), cover(d, q.aa)); if (d < 1) col = lerp(col, u.glow.rgb, cover(length(o) - 1.0, q.aa));
    }
    if (q.front) {                                                                 // blushing cheeks, and two blossoms on the forehead
        col = lerp(col, white, .65 * exp(-max(s.eye - 1, 0.0) * 2.6)); float r = length(float2(s.al - .66, (q.uu + .30) * 1.35)) * s.R / 3.7; col = lerp(col, u.glow.rgb, .62 * exp(-r * r));
        float2 o = float2(q.l - .30, q.uu - .60) * s.R; float d = blossom(turn(o, .25 + .12 * sin(q.time * .9)), 7.6); col = lerp(col, u.glow.rgb, cover(d - 1.0, q.aa) * .75); col = lerp(col, lerp(u.fur2.rgb, white, smoothstep(.8, 4.6, length(o))), cover(d, q.aa)); col = lerp(col, u.glow.rgb, cover(length(o) - 1.4, q.aa));
        o = float2(q.l + .40, q.uu - .66) * s.R; d = blossom(turn(o, .9), 4.4); col = lerp(col, white, cover(d, q.aa)); col = lerp(col, u.glow.rgb, cover(length(o) - .9, q.aa));
    }
    lit = .35; return col;
}

float3 gold(At q, Spot s, inout float lit) {
    float3 n = q.n; float y = n.y + .10 * sin(n.x * 3.2 + 1), cut = 9; if (q.part == 9) y = .25 + .30 * s.L + .35 * dot(n, pr[0].up.xyz);      // cut: units to the nearest engraved line
    float3 col = lerp(u.inner.rgb * .82, u.inner.rgb, smoothstep(-1.0, -.45, y)); col = lerp(col, u.fur.rgb, smoothstep(-.45, -.05, y)); col = lerp(col, u.inner.rgb * 1.05, (q.part == 9 ? 0 : .75) * smoothstep(.13, .0, abs(y - .10)));
    col = lerp(col, lerp(u.fur.rgb, u.fur2.rgb, .55), smoothstep(.14, .45, y)); col = lerp(col, u.fur2.rgb, smoothstep(.55, .85, y));
    if (q.part == 8) cut = max(abs(q.dorsal - .55) * 5, (q.T - .9) * 22); else if (q.part == 9) cut = min(tri(q.T * 3 + .2), tri(q.T * 3 + .08)) * 10;
    if (isLow(q.part)) cut = abs(abs(q.T - .84) - .045) * 27;
    if (q.part == 0) { float2 m = float2(s.g.x - q.len * .30, abs(s.g.y) - q.rad * 1.2); float r = length(m); cut = r < 1.5 || r > 12 ? 9 : abs(r - 7.5 + 1.6 * atan2(m.y, m.x + 1e-5)); }
    if (q.front) {                                                                 // a line around the eyes, and a small sun on the forehead
        col = lerp(col, u.fur2.rgb, .85 * exp(-max(s.E, 0.0) / 1.6)); cut = abs(s.E - 3.0); float2 m = float2(s.al, q.uu - .58) * s.R; float r = length(m), ray = abs(frac(atan2(m.x, m.y + 1e-5) / 1.0472 + .5) - .5) * 1.0472 * r;
        cut = min(cut, abs(r - 3.2)); if (m.y > -3.4) cut = min(cut, max(ray, max(5 - r, r - 7.4)));
    }
    col = lerp(col, u.inner.rgb * .62, cover(cut - .5, q.aa));
    col = lerp(col, ((float3)(1)), (q.part == 9 ? 0 : .95) * smoothstep(.965, .985, dot(n, normalize(float3(-.42, .62, .66)))));
    float w = frac(q.time * .16) * 5 - 1.5; col = lerp(col, ((float3)(1)), .55 * smoothstep(.16, .0, abs(n.x * .8 + n.y * .5 + 1.2 - w))); lit = .6; return col;      // now and then a gleam runs over it
}

float3 bee(At q, Spot s, inout float lit) {
    float3 col = u.fur.rgb; float d = 9;                                           // d: units outside the dark colour
    if (q.part == 0) { float x = s.g.x / q.len; d = max((abs(frac(x * 1.9 + .12) - .5) - .28) * q.len / 1.9, (x - .93) * q.len); }
    else if (q.part == 9) d = min((tri(q.T * 3.5) - .30) * 8.5, (.88 - q.T) * 60);
    else if (q.part == 7 || q.part == 8) d = -9; else if (isLeg(q.part)) d = (.22 - q.T) * 27;
    col = lerp(col, u.fur2.rgb, cover(d, q.aa * 1.5));
    if (q.part == 8) col = lerp(col, u.inner.rgb, smoothstep(.80, .86, q.dorsal) * smoothstep(.66, .60, q.T));
    if (q.part <= 1) {                                                             // a fluffy collar, in tufts
        float t = q.part == 1 ? -9 : .86 * q.len - s.g.x - 2.2 * sqrt(max(1 - pow(tri(s.g.y / 6.5), 2), 0.0)); col = lerp(col, u.inner.rgb * .84, cover(t - 1.0, q.aa)); col = lerp(col, u.inner.rgb, cover(t, q.aa));
    }
    if (q.part == 0) {                                                             // small wings lie on the back
        float2 m = turn(float2(s.g.x - q.len * .52, abs(s.g.y) - q.rad * .62), -.35); m.x = -m.x; float w = length(m * float2(.62, 1.10 - .025 * m.x)) - 6.8; col = lerp(col, float3(.93, .98, 1), .92 * cover(w, q.aa)); col = lerp(col, float3(.62, .80, .92), cover(min(abs(w) - .5, max(abs(m.y) - .45, abs(m.x) - 5)), q.aa));
    }
    if (q.part == 12) col = u.inner.rgb;
    if (q.part == 2) {
        float x = s.al * s.R, y = q.uu * s.R;
        if (q.f > 0) {
            col = lerp(col, u.inner.rgb, max(cover(s.E - 2.0, q.aa), cover(length(float2(x * .9, y + 9.5)) - 7.8, q.aa)));
            float up = y + x * x * .045; col = lerp(col, u.fur2.rgb, cover(min(max(abs(up - 10.6) - 1.7 + x * .16, x - 9), 16.2 - up), q.aa * 1.3));        // the stripes go on over the forehead
            col = lerp(col, float3(1, .56, .36), .85 * cover(length(float2(x - 12.8, (y + 6.2) * 1.2)) - 2.9, q.aa));
        } else col = lerp(col, u.fur2.rgb, cover(min(abs(y - 2) - 3.2, 14 - y), q.aa));
    }
    return col;
}

// Paints one point. `lit` is how much it shines by itself, so it isn't darkened towards the ground.
float3 special(At q, inout float lit) {
    Spot s = spot(q); float3 col = 0;
    [branch] if (q.pat == 8) col = galaxy(q, s, lit);
    else [branch] if (q.pat == 9) col = circuit(q, s, lit);
    else [branch] if (q.pat == 10) col = hologram(q, s, lit);
    else [branch] if (q.pat == 11) col = lava(q, s, lit);
    else [branch] if (q.pat == 12) col = crystal(q, s, lit);
    else [branch] if (q.pat == 13) col = pixel(q, s, lit);
    else [branch] if (q.pat == 14) col = candy(q, s, lit);
    else [branch] if (q.pat == 15) col = skeleton(q, s, lit);
    else [branch] if (q.pat == 16) col = robot(q, s, lit);
    else [branch] if (q.pat == 17) col = sakura(q, s, lit);
    else [branch] if (q.pat == 18) col = gold(q, s, lit);
    else [branch] if (q.pat == 19) col = bee(q, s, lit);
    return col;
}
// How strongly the whole character glows around its edge, in the power colour.
float aura(int pat) { return pat == 9 ? .70 : pat == 11 ? .42 : pat == 8 ? .34 : pat == 15 ? .28 : 0; }
