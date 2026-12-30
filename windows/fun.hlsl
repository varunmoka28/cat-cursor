// Dressing up for fun: Hat 22 to 28, Accessory 21 to 26. Included by cat.hlsl; Fun.cs builds what sticks out.
// Every piece only says where its shapes are (d: how far away, below 0 inside, in canvas units) and what colour they have (k).
// They are painted in one place, one on top of the other. That keeps the shader small, which matters: all of it runs for every pixel.
float3 layers(float3 c, float4 d, float3 k0, float3 k1, float3 k2, float3 k3, float aa) {
    float4 on = saturate(.5 - d / aa); return lerp(lerp(lerp(lerp(c, k0, on.x), k1, on.y), k2, on.z), k3, on.w);
}
// Two crossing bands for tweed, and where they cross.
float3 tweed(float2 g) { float2 b = abs(frac(g / 9) - .5) * 9 - 2.1; return float3(b, max(b.x, b.y)); }

float funDress(int wear, At q, inout float3 cloth, inout float lit) {
    int part = q.part; bool bird = aBird(q.kind), trunk = part <= 1, suit = wear == 21 || wear == 23, cape = part == 9 && q.T > 1.5;       // the cape of the detective's coat is built, but its cloth is painted here
    // x: units along the body from its middle. y: units around it, 0 on the flank, minus towards the back. s: units from the middle line of the belly, far away on the back.
    float x = (q.A - .5) * q.len, y = (q.arc - 1.57) * q.rad, s = q.dorsal < 0 ? asin(clamp(q.side, -1.0, 1.0)) * q.rad : 99, m = abs(s), leg = q.T * q.len;
    float3 c = u.acc.rgb, gold = float3(1, .80, .26), black = float3(.16, .11, .10), k0 = c, k1 = c, k2 = c, k3 = c; float4 d = 99;
    if (wear == 21) {                                                              // shark: a white belly and three gills
        float g = x - (bird ? 6.5 : 4.0) + .06 * y * y; g -= 4.2 * clamp(round(g / 4.2), -2.0, 0.0);
        k0 = float3(.97, .98, 1); k1 = c * .52; if (trunk) d.x = (q.dorsal + .32) * q.rad; if (part == 0) d.y = max(abs(g) - .95, abs(y + 3) - 5.5);
    } else if (wear == 22) {                                                       // pirate: golden edges, buttons and cuffs, a white shirt, a belt with a buckle
        float b = x + (bird ? -1.0 : 1.5); float2 g = float2(b, bird ? s : y - 1), o = float2(x - 7.5, m - 8.4); o.x = abs(o.x) - 3.5; b = abs(b) - 2.9; g = abs(g);
        k0 = gold; k1 = float3(.96, .94, .90); k2 = black; k3 = gold;
        if (trunk && q.A > 0) { d.x = abs(m - 4.4) - .8; d.y = m - 3.6; } if (part == 0) { d.x = min(d.x, length(o) - 1.7); d.z = b; d.w = abs(max(g.x, g.y) - 3.35) - 1.05; } if (part == 4) d.x = abs(leg - .70 * q.len) - 1.3;
    } else if (wear == 23) {                                                       // dinosaur: spots, a pale belly in bands, a zip
        k0 = c * .70; k1 = lerp(c, float3(1, .97, .78), .72); k2 = k1 * .90; k3 = float3(.42, .46, .50);
        float2 g = float2(frac(q.T * 5) - .5, (q.arc - 1.5) * .55) * 8; if (part == 5 || part == 3) g = float2((q.T - .30) * 12, (q.arc - 1.6) * 6); if (!trunk) d.x = length(g) - 2.2;
        if (part == 0) d.x = min(min(length(float2(x - 8, y + 7)) - 3.4, length(float2(x + 1, y + 1)) - 2.6), min(length(float2(x + 6, y + 9)) - 3.6, length(float2(x + 13, y + 1)) - 3.0));
        if (trunk) { d.y = (q.dorsal + .45) * q.rad; d.z = max(d.y, (abs(frac((part == 0 ? x : leg + 3) / 6.5) - .5) - .12) * 6.5); d.w = m - .9; }
    } else if (wear == 25) {                                                       // chef: a seam and cuffs, two rows of buttons, a blue apron with a white line
        float t = part == 0 ? x : leg + 14, bib = max(x - (bird ? .0 : 3.0), bird ? 1 - y : -y - 5); float2 o = float2((frac(t / 6.5) - .5) * 6.5, m - 3.9);
        k0 = c * float3(.76, .80, .88); k1 = float3(.18, .22, .32); k2 = float3(.235, .353, .525); k3 = float3(.95, .96, .98);
        if (trunk) { d.x = abs(s - 6.6) - .6; d.y = length(o) - 1.5; } if (part == 4) d.x = .63 * q.len - leg;
        if (part == 0) { if (!bird) d.y = min(d.y, length(float2(abs(x - 9) - 3.2, abs(y + 5) - 3.2)) - 1.5); d.z = min(bib, abs(x + 4.5) - 1.6); d.w = abs(bib + 2.2) - .55; }
    } else if (wear == 26) {                                                       // detective: tweed, a belt and cuffs
        d.xyz = tweed(cape ? float2(q.n.x * 26, (q.T - 2) * 22) : trunk ? float2(x, y) : float2(leg + 2, y)); k0 = c * .83; k1 = k0; k2 = c * .67; k3 = c * .50;
        if (part == 0) d.w = abs(x + 3) - 2.2; if (part == 4) d.w = .67 * q.len - leg; if (cape) d.w = (q.T - 2) * 22 - 2.2;
    }
    cloth = layers(c, d, k0, k1, k2, k3, q.aa * 1.5); if (cape) cloth *= lerp(.84, 1.0, saturate(q.n.y + .7));
    // The suits go down to the paws and over the tail, the others have sleeves.
    if (wear == 24 || part == 2 || part == 7 || part == 8 || part == 12) return 0;
    return part == 4 || part == 6 ? ((suit || part == 4) && q.T < .83 ? 1 : 0) : part == 5 ? (suit || (wear == 26 && q.T < .64) ? 1 : 0) : part == 9 ? (cape || (suit && q.kind != 7) ? 1 : 0) : 1;
}

void funMask(int hat, At q, bool over, float fa, inout float3 col, inout float lit) {
    if (over) {
        if (hat == 24 && q.part == 2) {                                            // an eye patch, with a golden edge so that it shows on black fur too
            float d = length(float2((q.l - .43) * .95, q.uu - .02)) - .30 * u.p2.w;
            col = lerp(lerp(col, float3(1, .80, .26), cover(d - .045, fa)), lerp(u.hat.rgb, float3(1, 1, 1), .14), cover(d, fa));
        }
    } else {
        if (hat == 24 && q.part == 2) col = lerp(col, lerp(u.hat.rgb, float3(1, 1, 1), .14), cover(abs(q.uu + .45 * q.l - .213) - .042, fa));       // its strap goes all around
        if (q.part == 8 && q.ear > 1.5) {
            // The cloth of the hat itself. F, L, U: which way it faces, seen from the head. rim: the edge around the face. The pieces are numbered from 2.
            float3 n = q.n, c = u.hat.rgb, white = float3(.97, .98, 1), gum = float3(.93, .45, .50), k0 = c, k1 = c, k2 = c, light = lerp(.84, 1.0, saturate(n.y + .7)); bool first = q.ear < 2.5; float4 d = 99;
            float F = dot(n, u.headF.xyz), L = dot(n, u.headL.xyz), U = dot(n, u.headU.xyz), R = q.rad, rim = .34 * U - .94 * F, turn = atan2(L, F) / 6.28318, back = F < 0 ? 99 : 0;
            if (hat == 22) { k0 = white; k1 = gum; if (first) { d.x = (U + .28) * R; d.y = (rim + .45) * R; } }      // shark: a white throat, and the gums
            else if (hat == 23) {                                                  // frog: a light rim, a smile above the forehead, cheeks
                k0 = lerp(c, float3(1, 1, .8), .55); k1 = c * .28; k2 = float3(1, .55, .62); d.x = (rim + .50) * R;
                d.y = max(abs(U - .71 - .55 * L * L) * 1.5 * R - 1, (abs(L) - .60) * R) + back; d.z = (length(float2(abs(L) - .78, U - .50)) - .16) * R + back;
            } else if (hat == 25) {                                                // chef: a pleated band, and the puff
                k0 = c * .87; if (first) d.x = (abs(frac(turn * 15) - .5) - .16) * 6; light = lerp(float3(.80, .84, .92), float3(1, 1, 1), smoothstep(-.7, .35, n.y));
            } else if (hat == 27) {                                                // mushroom: pale dots in two rows around the cap. r: how far it is around at this height
                float h = q.T, r = 6.28318 * min(min(29 - 16 * h, 32 - 25 * h), 35.3 - 30.3 * h); bool low = h < .54; float2 g = low ? float2(turn * 6 + .25, .31) : float2(turn * 4 + .60, .72);
                k0 = float3(1, .96, .87); d.x = length(float2((frac(g.x) - .5) * r / (low ? 6 : 4), (h - g.y) * 32.4)) - (low ? 4.9 : 3.7); light = lerp(.80, 1.0, smoothstep(.0, .45, h));
            } else if (hat == 28) { if (!first) c = lerp(c, float3(1, 1, 1), .16); d.xyz = tweed(first ? float2(L * 1.2 * R + 4.5, F * 1.2 * R) : float2(q.T * q.len, F * R)); k0 = k1 = c * .83; k2 = c * .67; }     // deerstalker
            if (n.z > .9999) d = 99;                                               // just outside of all bones nobody knows which way it faces
            col = layers(c, d, k0, k1, k2, c, q.aa * 1.5) * light; lit = 0;
        }
    }
}
