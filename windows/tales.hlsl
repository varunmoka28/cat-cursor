// Anime and fantasy: Hat 16 to 21, Accessory 15 to 20. Included by cat.hlsl; Tales.cs builds what sticks out.
float talesDress(int wear, At q, inout float3 cloth, inout float lit) {
    int part = q.part; if (wear > 17 || part == 2 || part > 6) return 0;
    float3 cream = float3(1, .957, .87), own = cloth; float x = (q.A - .5) * q.len, flank = abs(q.side);
    if (wear == 15) {                                                              // a white blouse with cuffs, and the collar's flap with a stripe
        float3 blouse = float3(.985, .98, .97); cloth = blouse;
        if (part == 0 && q.dorsal > 0) {
            float d = max((.50 - q.A) * q.len, (flank - .72) * q.rad);
            cloth = lerp(cloth, own, cover(d, q.aa)); cloth = lerp(cloth, blouse, cover(abs(d + 2.6) - .7, q.aa));
        }
        if (part == 1 && q.dorsal > 0) cloth = own;
        if (part == 3) cloth = lerp(cloth, own, step(.36, q.T));
        return part == 0 ? smoothstep(.28, .30, q.A) : part == 1 ? 1.0 : part == 3 ? step(q.T, .47) : 0.0;
    }
    if (wear == 16) {                                                              // blossoms on a kimono
        float2 g = part == 0 ? float2(x / 11 + 9.2, (q.arc - 1.57) * q.rad / 11 + (q.side > 0 ? 20.0 : 30.4)) : float2(q.T * q.len / 11 + 3.4 + part, (q.arc - 1.57) * q.rad / 11 + 5.5); float2 c = floor(g), o = (frac(g) - .5) * 11;
        o -= (float2(hash(c), hash(c + 3.7)) - .5) * 3; float r = length(o), a = atan2(o.y, o.x) + hash(c + 1.3) * 6, m = cover(r - 3.0 - .95 * cos(a * 5), q.aa) * step(.25, hash(c + 9.1));
        cloth = lerp(cloth, dot(own, float3(.3, .59, .11)) > .7 ? float3(.93, .42, .47) : float3(1, .90, .88), m); cloth = lerp(cloth, float3(.98, .76, .28), cover(r - 1.25, q.aa) * m);
        if (part == 0 && (aBird(q.kind)) && q.dorsal < 0) {            // the edges cross on the belly of a bird
            float h = (q.A - .70) * q.len, w = q.side * q.rad;
            cloth = lerp(cloth, own, cover(3 - h - abs(w) * .4, q.aa)); cloth = lerp(cloth, cream, cover(min(max(abs(abs(w) - max(h, 0.0) * .85) - 1.5, -2 - h), max(abs(w + h * .85) - 1.5, abs(h + 3) - 5)), q.aa));
        }
        if (part == 6) cloth = lerp(cloth, cream, smoothstep(.70, .72, q.T));
        return part <= 1 || part == 3 || part == 5 ? 1.0 : part == 4 ? step(q.T, .7) : step(q.T, .78);
    }
    // A wrapped suit: a slanting edge over the back, a sash, and bandages around the legs
    if (part == 0) {
        float e = abs(frac((x + q.side * q.rad * .7) / 13) - .5) * 13;
        cloth = lerp(cloth, lerp(own, float3(1, 1, 1), .20), cover(e - .7, q.aa) * step(.40, q.A)); cloth = lerp(cloth, float3(.886, .224, .29), cover(abs(q.A - .28) * q.len - 2.4, q.aa));
    }
    if (part == 4 || part == 6) { float b = abs(frac(q.T * 5.5 + q.arc * .12) - .5) * 2; cloth = lerp(cream * .97, cream * .70, smoothstep(.76, .86, b)); }
    return 1;
}
void talesMask(int hat, At q, bool over, float fa, inout float3 col, inout float lit) {
    if (hat != 20 || over || q.part == 8) return;                                  // a ninja: a band over the forehead, and a cloth over nose and mouth
    float3 cloth = u.hat.rgb * lerp(.86, 1.0, clamp(q.n.y + .7, 0.0, 1.0));
    if (q.part == 12) { col = cloth; return; }
    if (!q.face) return;
    float band = abs(q.uu - .60) - .15, low = q.uu + .25 - .13 * smoothstep(.30, .0, abs(q.l)) - .10 * smoothstep(.55, .95, abs(q.l));      // up over the nose and at the cheeks
    col = lerp(col, cloth, cover(min(band, low), fa));
    if (q.f > 0) col = lerp(col, cloth * .74, cover(max(abs(low + .20 + .05 * abs(q.l)) - .016, low), fa));                                // a fold
}
