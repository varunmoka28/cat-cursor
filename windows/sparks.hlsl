// The heroes' powers: the Mac's spark shader, in HLSL. One quad per spark.
struct Spark { float4 ab, color, shape; };
cbuffer C0 : register(b0) { float4 view; };             // x, y, width, height of the part of the world in the picture, y up
cbuffer C1 : register(b1) { Spark s[1024]; };
struct V { float4 pos : SV_Position; float2 p : TEXCOORD0; nointerpolation float4 color : TEXCOORD1; nointerpolation float4 ab : TEXCOORD2; nointerpolation float4 shape : TEXCOORD3; };

V vs(uint v : SV_VertexID, uint i : SV_InstanceID) {
    Spark q = s[i]; float2 a = q.ab.xy, b = q.ab.zw, d = b - a; float len = length(d); d = len > .001 ? d / len : float2(1, 0);
    float r = max(q.shape.x, q.shape.y), pad = q.shape.z == 0 ? r * 4 + 3 : r * 1.5 + 2;                    // Powers.Bounds uses the same padding
    float2 c = float2(v & 2 ? 1 : -1, v & 1 ? 1 : -1);                                                      // clockwise: Direct3D skips the other side
    float2 p = (c.x > 0 ? b : a) + d * c.x * pad + float2(-d.y, d.x) * c.y * pad;
    V o; o.pos = float4((p - view.xy) / view.zw * 2 - 1, 0, 1); o.p = p; o.color = q.color; o.ab = q.ab; o.shape = q.shape; return o;
}
// How far along the line p is (0 to 1), and how far away from it.
float2 along(float2 p, float2 a, float2 b) { float2 ba = b - a; float t = clamp(dot(p - a, ba) / max(dot(ba, ba), 1e-4), 0.0, 1.0); return float2(t, length(p - a - ba * t)); }

float4 fs(V i) : SV_Target {
    float2 a = i.ab.xy, b = i.ab.zw, p = i.p; float aa = length(fwidth(p)) * .7, r = i.shape.x, A = i.color.a; float3 col = i.color.rgb; int kind = int(i.shape.z + .5);
    if (kind == 0) {                                            // lightning: coloured edge, soft glow
        float2 t = along(p, a, b); float d = t.y, w = lerp(i.shape.x, i.shape.y, t.x);
        float edge = clamp(.5 - (d - w * 1.25 - .5) / aa, 0.0, 1.0), glow = .34 * exp(-d * d / (w * w * 5 + 2)) * step(.05, w);
        float al = max(edge, glow) * A; return float4(col * al, al);
    }
    if (kind == 7) {                                            // its white core
        float2 t = along(p, a, b); float al = clamp(.5 - (t.y - lerp(i.shape.x, i.shape.y, t.x) * .55) / aa, 0.0, 1.0) * A; return float4(al, al, al, al);
    }
    float2 q = (p - a) / max(r, .01); float e = aa / max(r, .01), cs = cos(i.shape.w), sn = sin(i.shape.w); float2 g = float2(q.x * cs + q.y * sn, -q.x * sn + q.y * cs);
    if (kind == 8) {                                            // a flat band of colour
        float2 t = along(p, a, b); float al = clamp(.5 - (t.y - lerp(i.shape.x, i.shape.y, t.x)) / aa, 0.0, 1.0) * A; return float4(col * al, al);
    }
    if (kind == 9) {                                            // a petal: a drop with a notch
        float d = length(float2(g.x * 1.55, g.y + .12 * g.x * g.x)) - .95 + .5 * smoothstep(.55, 1.0, g.y) * smoothstep(.22, .0, abs(g.x)); float al = clamp(.5 - d / (e * 1.6), 0.0, 1.0) * A; return float4(lerp(col, float3(1, 1, 1), smoothstep(.2, -.9, g.y) * .55) * al, al);
    }
    if (kind == 10) {                                           // a portal: a bright rim around a whirl with stars in it
        float2 o = float2(q.x / .68, q.y); float R = length(o), an = atan2(o.y, o.x), w = i.shape.w; float rim = 1 - smoothstep(.0, .13, abs(R - .86 - .02 * sin(an * 5 + w * 1.7)));
        float in1 = 1 - smoothstep(.84, .90, R), arm = .5 + .5 * sin(an * 3 + R * 9 - w * 2.4); float3 deep = lerp(col * .16, float3(.03, .02, .10), .5), c3 = lerp(deep, col * .85, arm * smoothstep(.12, .85, R) * .75);
        float2 sp = floor(o * 9 + w * .25); c3 += step(.93, frac(sin(dot(sp, float2(12.99, 78.2))) * 43758.5)) * smoothstep(.8, .2, R) * .8; c3 = lerp(c3, lerp(col, float3(1, 1, 1), smoothstep(.5, 1.0, rim) * .8), rim);
        float al = max(max(in1, rim), .55 * exp(-max(R - .9, 0.0) * 9)) * smoothstep(1.45, 1.1, R) * A; return float4(lerp(col, c3, max(in1, rim)) * al, al);
    }
    if (kind == 1) {                                            // flame: a drop with a hot middle
        float d = length(float2(q.x * (1 + max(0.0, q.y) * .55), q.y * (q.y > 0 ? .78 : 1.0)));
        float al = smoothstep(1.0, .72, d) * A; return float4(lerp(col, float3(1, .96, .72), smoothstep(.62, .1, length(q + float2(0, .22)))) * al, al);
    }
    if (kind == 2) {                                            // snowflake: six arms with a dark enough edge for white pages
        float an = atan2(g.y, g.x), s6 = 3.14159 / 3; an = abs(frac(an / s6 + .5) - .5) * s6; float2 h = length(g) * float2(cos(an), sin(an));
        float d = max(h.y - .09, h.x - 1); float2 n = h - float2(.52, 0); d = min(d, max(abs(n.y - n.x) - .09, max(n.x - .26, -n.x)));
        float in1 = clamp(.5 - d / e, 0.0, 1.0), rim = clamp(.5 - (d - .13) / e, 0.0, 1.0) * .85, al = max(in1, rim) * A; return float4(lerp(col, float3(1, 1, 1), in1) * al, al);
    }
    if (kind == 3) {                                            // four-pointed star
        float2 h = abs(g); float d = sqrt(h.x) + sqrt(h.y) - 1, al = clamp(.5 - d / (e * 1.5 + .02), 0.0, 1.0), glow = .25 * exp(-dot(g, g) * 5);
        float k = max(al, glow) * A; return float4(lerp(col, float3(1, 1, 1), smoothstep(-.35, -.75, d)) * k, k);
    }
    if (kind == 4) {                                            // ring on the ground
        float d = abs(length(float2(q.x, q.y / .5)) - .86) - .09, al = clamp(.5 - d / (e * 1.6), 0.0, 1.0) * A * .9; return float4(col * al, al);
    }
    if (kind == 5) {                                            // smoke
        float d = min(length(g - float2(.25, .1)) / .72, min(length(g + float2(.32, -.08)) / .62, length(g + float2(0, .28)) / .66)), al = smoothstep(1.0, .55, d) * A; return float4(col * al, al);
    }
    float d = max(max(abs(g.x), abs(g.y)), (abs(g.x) + abs(g.y)) * .72) - .8, inn = clamp(.5 - (d + .16) / e, 0.0, 1.0), all1 = clamp(.5 - d / e, 0.0, 1.0) * A;   // stone
    return float4(lerp(float3(.98, .97, .95), col * (q.y > 0 ? 1.12 : .85), inn) * all1, all1);
}
