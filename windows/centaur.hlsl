// Coat and face of the centaur (20). A part of cat.hlsl.
// fur is the horse, fur2 its hair and tail, inner the skin of the person. The barrel of the horse is painted as the first part of its tail.
float centaurCoat(At q, inout float3 col) {
    float3 skin = u.inner.rgb, pale = lerp(u.fur.rgb, float3(1, .97, .92), .72); float m = 0;
    // A short tunic, with a hem in the colour of its power. The horse begins below it.
    float3 cloth = float3(.97, .94, .86), trim = u.glow.rgb;
    if (q.part == 0) { float hem = q.A - .02 + .08 * (tri(q.arc * 2.2) - .5); col = lerp(col, lerp(trim, cloth, smoothstep(.12, .16, hem)), smoothstep(.0, .05, hem)); }
    else if (q.part == 1 && q.T < .30) col = lerp(cloth, trim, smoothstep(.17, .20, q.T));
    else if (q.part == 3 && q.T < .40) col = lerp(cloth, trim, smoothstep(.28, .31, q.T));
    else if (q.part == 2) {                                                        // skin, and hair above a fringe with five points
        float hair = q.front ? smoothstep(.0, .02, q.uu - .56 + .20 * pow(tri(q.l * 2.3 + .12), .8) + .10 * abs(q.l)) : smoothstep(-.45, -.40, q.uu);
        col = lerp(skin, u.fur2.rgb, hair);
    } else if (q.part <= 4 || q.part == 12) col = q.part == 3 || q.part == 4 ? skin * float3(.985, .945, .93) : skin;        // arms a little darker, to be seen in front of the chest
    else if (q.part == 8) col = skin * float3(.97, .90, .87);
    else if (q.part == 9) { if (q.T > .35) m = 1; else col = lerp(col, pale, .45 * smoothstep(.72, .95, -q.dorsal)); }
    else if (q.part == 6) col = lerp(col, pale, smoothstep(.0, .03, q.T - .74 + .10 * (tri(q.arc * 1.6) - .5)));                             // white socks
    else if (q.part == 7) col = u.fur2.rgb * .80;
    return m;
}
// Under another pattern only the horse gets the markings; the person keeps its skin.
void centaurSkin(At q, inout float3 col) { float3 own = col; centaurCoat(q, own); if (q.part <= 4 || q.part == 7 || q.part == 8 || q.part == 12) { col = q.part == 0 ? lerp(col, own, smoothstep(.0, .05, q.A - .10)) : own; } }
void centaurFace(At q, Face c, inout float3 col) {
    if (!q.front) return;
    float al = abs(q.l), x = al - .43; float3 skin = u.inner.rgb;
    col = lerp(col, lerp(skin, float3(1, .42, .45), .42), smoothstep(1.0, .55, length(float2(al - .64, q.uu + .27) / float2(.17, .11))) * .85);      // rosy cheeks
    col = lerp(col, u.fur2.rgb, cover(length(float2(x - clamp(x, -.11, .11), q.uu - .40 + x * x * 2.2)) - .030, c.fa));                              // eyebrows
    col = lerp(col, skin * float3(.88, .68, .62), cover(length(float2(q.l * .75, q.uu + .22)) - .035, c.fa));                                       // a dot of a nose
    if (!c.masked && u.p2.x < .03) { float y = q.uu + .47 - q.l * q.l * 2.2; col = lerp(col, float3(.48, .20, .18), cover(max(abs(y) - .026, al - .15), c.fa)); }        // a smile
}
