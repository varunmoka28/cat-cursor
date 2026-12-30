// Coats and faces of the food (21). `dish` is the number in the enum Dish. A part of cat.hlsl.
// The way around somebody, 0 in front, taken from where the surface faces.
float turnOf(float3 n) { return atan2(dot(n, u.headL.xyz), dot(n, u.headF.xyz) + 1e-4); }
float2 spin2(float2 o, float a) { return float2(o.x * cos(a) - o.y * sin(a), o.x * sin(a) + o.y * cos(a)); }

float foodCoat(At q, int dish, inout float3 col) {
    int part = q.part; float m = 0, aa = q.aa; float3 cream = float3(1, .955, .85);
    [branch] if (dish == 0) {                                                      // burger: a toasted bun, lighter where it was cut, with sesame on top
        if (part == 0) col = lerp(col, cream, smoothstep(.72, .92, q.T) * .55);
        if (part == 2) {
            col = lerp(lerp(col, cream, .45 * smoothstep(-.10, -.50, q.uu)), col * float3(.95, .86, .76), smoothstep(.45, 1.0, q.uu) * .75);
            if (q.face) {
                const float3 seeds[13] = { float3(0, .80, .60), float3(.38, .74, .55), float3(-.40, .70, .59), float3(.17, .97, .15), float3(-.24, .95, -.15), float3(.55, .80, -.22), float3(-.62, .76, .05), float3(.80, .52, .20), float3(-.84, .46, -.18), float3(.20, .72, -.66), float3(-.34, .56, -.76), float3(.62, .40, -.68), float3(-.70, .20, -.68) };
                float3 v = float3(q.l, q.uu, q.f); float best = 9;
                [loop] for (int i = 0; i < 13; i++) { float3 s = normalize(seeds[i]), d = v - s, t = normalize(float3(.25 * (i % 3 - 1), 1, .001) - s * s.y); float2 g = float2(dot(d, cross(s, t)), dot(d, t)); best = min(best, (length(g / float2(.052 - g.y * .22, .088)) - 1) * .055 + step(.12, dot(d, d)) * 9); }
                col = lerp(col, float3(1, .95, .80), cover(best, aa / u.headC.w * 1.3));
            }
        }
        if (part == 9) m = smoothstep(.66, .69, q.T);
    } else if (dish == 1) {                                                        // donut: icing that runs down the ring, with sprinkles
        if (part == 2) {                                                           // the hole is dark: `side` tells the inside of the ring from the outside
            float ring = q.T * 6.2832, over = q.dorsal - (.36 + .12 * sin(ring * 5 + 1.2) + .07 * sin(ring * 11 + .4)); m = smoothstep(.0, .035, over);
            col = lerp(col, u.inner.rgb, .75 * smoothstep(.0, .06, .11 - abs(q.dorsal + .30)));
            float deep = smoothstep(.20, .85, -q.side) * smoothstep(.75, .1, q.dorsal); col *= 1 - .5 * deep; m *= 1 - .75 * deep;
            if (over > .06 && deep < .3) {
                float2 g = float2(q.T * 26, q.arc * 3.1 + 5); g.x += .5 * fmod(floor(g.y), 2); float2 c = floor(g); c.x = fmod(c.x, 26); float h = hash(c + 3.7), k = frac(h * 7.3); float2 o = spin2(frac(g) - .5, h * 6.28);
                float d = length(float2(max(abs(o.x) - .17, 0.0), o.y)) - .095; float3 tint = k < .25 ? float3(1, 1, 1) : k < .5 ? float3(1, .86, .25) : k < .75 ? u.glow.rgb : float3(.55, .88, .55);
                if (h > .16) { float on = smoothstep(.05, .0, d); col = lerp(col, tint, on); m *= 1 - on; }
            }
        }
        if (part == 9) m = smoothstep(.60, .63, q.T);
        if (part == 4 || part == 6) m = smoothstep(.76, .79, q.T);
    } else if (dish == 2) {                                                        // sushi: grains of rice, and a slice of salmon
        if (part == 12) { m = 1 - .72 * smoothstep(.76, .84, tri(q.T * 7 + .5)); col = float3(1, .93, .87); }
        else if (part <= 2) {
            float2 g = (part == 2 ? float2(q.l, q.uu) * 18 : float2(q.A * q.len, q.arc * q.rad)) / 6 + 20 + part * 3; float h = hash(floor(g)); float2 o = spin2(frac(g) - .5, h * 3.1) * 6;
            float d = length(float2(max(abs(o.x) - 1.0, 0.0), o.y)) - .95; if (h > .25 && !(part == 2 && q.f > .15 && q.uu > -.42 && q.uu < .32 && abs(q.l) < .85)) col = lerp(col * .955, col, smoothstep(.45, .0, abs(d)) < .5 ? 1 : 0);
        }
        if (part == 9) m = smoothstep(.60, .63, q.T);
    } else if (dish == 3) {                                                        // boba: a cup you see the pearls through, milk foam on top
        if (part == 0 || part == 2) {
            float a = turnOf(q.n), h = q.T * 41, up = dot(q.n, u.headU.xyz); col = lerp(col, u.inner.rgb, smoothstep(-.6, .6, h - 34.5 - 1.6 * sin(a * 3) - .9 * sin(a * 7 + 1)));
            if (h < 13.5) { float2 g = float2(a * 1.592 + 5, h / 5.6 + .1); g.x += .5 * fmod(floor(g.y), 2); float2 o = (frac(g) - .5) * 5.6; o += (hash(floor(g)) - .5) * .8; m = cover(length(o) - 2.35, aa * 1.3); if (length(o - float2(-.7, .9)) < .62) { m = 0; col = float3(.80, .66, .58); } }
            if (abs(up) < .7) col = lerp(col, float3(1, 1, 1), .50 * smoothstep(.035, .0, abs(q.n.x + .66) - .055) * smoothstep(.12, .20, q.T) * smoothstep(.95, .85, q.T) * (1 - m));
        }
        if (part == 9) col = lerp(col, u.inner.rgb, .25);
    } else if (dish == 4) {                                                        // avocado: cut open in front
        if (part <= 2) {
            float f = dot(q.n, u.headF.xyz); m = smoothstep(.34, .40, f); col = lerp(col, lerp(u.fur.rgb, u.glow.rgb, .75), smoothstep(.20, .25, f));
        }
        if (part == 9) col *= .92;
    } else {                                                                       // strawberry: seeds in rows, none on the face
        if (part <= 2) {
            float a = turnOf(q.n), h = q.uu * 23 + 44, up = dot(q.n, u.headU.xyz), around = h > 30 ? 12 : h > 17 ? 10 : 8;
            float2 g = float2((a / 6.2832 + .5) * around + .5 * fmod(floor(h / 8.2) + 8, 2), h / 8.2 + 8), o = (frac(g) - .5) * float2(8.6, 8.2);
            bool bare = part == 2 && q.f > .1 && abs(q.l) < .86 && q.uu > -.60 && q.uu < .36; col = lerp(col, col * float3(.88, .80, .80), smoothstep(26.0, 8.0, h) * .5);
            if (!bare && up < .75) { float d = (length(o / float2(1.35 - o.y * .28, 2.0)) - 1) * 1.4; col = lerp(col, col * .80, cover(d - .75, aa * 1.6)); m = cover(d, aa * 1.3); }
        }
        else col = u.inner.rgb;
    }
    return m;
}

void foodFace(At q, Face c, int dish, inout float3 col) {
    if (c.masked || !q.front) return;
    float ay = abs(q.l); float3 dark = u.pupil.rgb;
    // Cheeks, and a mouth like a small w
    float2 g = float2(ay - .67, q.uu + .23); float d = (length(g / float2(.135, .085)) - 1) * .085;
    col = lerp(col, dish == 5 ? float3(1, .62, .68) : float3(1, .50, .50), cover(d, c.fa * 2) * (dish == 5 ? .75 : .62));
    if (u.p2.x < .06) { g = float2(ay - .085, q.uu + .20); d = min(max(abs(length(g) - .085) - .021, g.y), length(float2(ay - .17, q.uu + .20)) - .021); col = lerp(col, dark, cover(d, c.fa)); }
}
