// Fabrics, patterns and weave, calculated for every pixel: the same formulas as People/Fabrics.Weave.cs, explained in People/SHADERS-clothes.md.
// Uses the material block of Cloth.shader. f = vertex data aF: xy = direction around trunk or limb (0 = front), z = length along it in metres, w = 0 trunk, 1 leg, 2 arm.
// Everything here is float on purpose: the hash takes fractions of large products and falls apart in half precision.
#ifndef EVERLIFE_CLOTH_WEAVE
#define EVERLIFE_CLOTH_WEAVE
#define TURN 6.28318

float  Wrap(float a, float n) { return a - n * floor(a / n); } // unlike fmod also right for negative a
float  Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float  Noise(float3 x)
{
    float3 i = floor(x), t = frac(x); t = t * t * (3.0 - 2.0 * t);
    return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), t.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), t.x), t.y),
                lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), t.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), t.x), t.y), t.z);
}

/// A place on the cloth, worked out once per pixel.
struct Spot { float4 f; float radius, turn, px; float3 p; }; // turn: -pi to pi; px: size of a pixel in metres; p: on a cylinder, so that noise has no seam
Spot MakeSpot(float4 f)
{
    Spot s; s.f = f; s.radius = f.w < 0.5 ? 0.158 : f.w < 1.5 ? 0.092 : 0.058; s.turn = atan2(f.x, f.y); s.p = float3(normalize(f.xy + 1e-5) * s.radius, f.z);
    s.px = max(fwidth(f.z), length(fwidth(f.xy)) * s.radius) + 1e-6; return s;
}
float  Around(float size, Spot s) { return max(4.0, floor(TURN * s.radius / size + 0.5)); }
float2 Cells(float size, Spot s) { float n = Around(size, s); return float2(s.turn / TURN * n + n, s.f.z / size); } // a whole number of cells goes around
float  Soft(float size, float px) { return 1.0 - smoothstep(0.22, 0.6, px / size); } // fades detail before it flickers
float  Rosette(float2 q, float r, float turned) { return length(q) - r * (0.72 + 0.28 * cos((atan2(q.y, q.x) + turned) * 5.0)); }
float2 Shifted(float2 q) { q.x += Wrap(floor(q.y), 2.0) * 0.5; return q; }

/// The original looks at 9 cells for each pixel. A flower with its leaf reaches at most 0.78 + 1.67 x 0.345 = 1.36 cells from the left edge of its own cell, that is never past the middle of the next one: the 4 nearest cells are enough and give the same picture.
void Flowers(float size, float r, float share, Spot s, inout float k, inout float k2)
{
    float2 q = Cells(size, s), c = floor(q - 0.5); float n = Around(size, s), w = s.px / size;
    [unroll] for (int i = 0; i < 2; i++) [unroll] for (int j = 0; j < 2; j++)
    {
        float2 g = c + float2(i, j); float3 h = float3(Wrap(g.x, n), g.y, 3.0); float a = Hash(h);
        [branch] if (a <= share)
        {
            float2 d = q - g - (float2(Hash(h + 5.1), Hash(h + 9.7)) * 0.56 + 0.22); float rr = r * (0.55 + 0.6 * Hash(h + 2.3)), l = length(d);
            k = max(k, (1.0 - smoothstep(-w, w, Rosette(d, rr, a * 6.0))) * (0.72 + 0.28 * smoothstep(0.0, rr, l))); k2 = max(k2, 1.0 - smoothstep(-w, w, l - rr * 0.22)); // petals, middle
            float sb, cb; sincos(a * 20.0, sb, cb); float2 e = d - float2(cb, sb) * rr * 1.25; e = float2(cb * e.x + sb * e.y, cb * e.y - sb * e.x);
            k2 = max(k2, (1.0 - smoothstep(-w, w, length(e * float2(1.0, 2.4)) - rr * 0.42)) * (1.0 - k) * 0.8); // leaf
        }
    }
}

/// k: how much pattern colour, k2: how much of the second tone (leaves, thin lines), green: leaves are green whatever the colour. _Pattern = place in Fabrics.PatternIds; one material has one pattern, so only one branch ever runs.
void Pattern(Spot s, out float k, out float k2, out float green)
{
    k = 0; k2 = 0; green = 0; int no = (int)(_Pattern + 0.5); float ap = s.px, w, d; float2 q, u;
    [branch] if (no == 0) return;
    [branch] if (no == 6) Flowers(0.075, 0.3, 0.9, s, k, k2);
    else if (no == 7) Flowers(0.034, 0.27, 0.72, s, k, k2);
    else if (no == 1) { u = frac(Shifted(Cells(0.03, s))) - 0.5; w = ap / 0.03; k = 1.0 - smoothstep(0.2 - w, 0.2 + w, length(u)); } // dots
    else if (no == 2) { d = frac(s.f.z / 0.052); w = ap / 0.052; k = smoothstep(0.0, w, d - 0.3) * (1.0 - smoothstep(0.0, w, d - 0.62)); } // stripes
    else if (no == 3) { d = abs(frac(Cells(0.019, s).x) - 0.5); k = 1.0 - smoothstep(0.09, 0.09 + ap / 0.019, d); } // pinstripes
    else if (no == 4) { w = ap / 0.022; u = smoothstep(0.25 - w, 0.25 + w, abs(frac(Cells(0.022, s)) - 0.5)); k = (u.x + u.y) * 0.5; } // gingham
    else if (no == 5) { w = ap / 0.085; u = abs(frac(Cells(0.085, s)) - 0.5); q = 1.0 - smoothstep(0.17 - w, 0.17 + w, u); u = 1.0 - smoothstep(0.012, 0.012 + w, abs(u - 0.33)); k = (q.x + q.y) * 0.42; k2 = max(u.x, u.y) * 0.75; } // tartan
    else if (no == 8) // cherries
    {
        u = frac(Shifted(Cells(0.058, s))) - 0.5; w = ap / 0.058; d = min(length(u + float2(0.08, 0.08)), length(u - float2(0.09, -0.1))) - 0.075; k = 1.0 - smoothstep(-w, w, d);
        d = min(abs(u.x - 0.05 + u.y * 0.35), abs(u.x - 0.03 - u.y * 0.4)); k2 = (1.0 - smoothstep(0.01, 0.01 + w, d)) * step(-0.03, u.y) * step(u.y, 0.14); k2 = max(k2, 1.0 - smoothstep(-w, w, length((u - float2(0.1, 0.14)) * float2(1.0, 1.9)) - 0.07)); green = 1;
    }
    else if (no == 9) { u = frac(Shifted(Cells(0.034, s))) - 0.5; w = ap / 0.034; k = 1.0 - smoothstep(-w, w, length(u) - 0.17 * (0.68 + 0.32 * cos(atan2(u.y, u.x) * 5.0 - 1.57))); } // stars
    else if (no == 10) { d = abs(s.turn - 1.5708); if (s.f.w <= 0.5) d = min(d, abs(s.turn + 1.5708)); d *= s.radius; k = max(1.0 - smoothstep(0.0032, 0.0032 + ap, abs(d - 0.011)), 1.0 - smoothstep(0.0032, 0.0032 + ap, d)); } // side stripes
    else if (no == 11) { d = abs(frac(Cells(0.024, s).x) - 0.5); k = smoothstep(0.35, 0.65, abs(frac((s.f.z + d * 0.024) / 0.006) - 0.5) * 2.0) * 0.32 * Soft(0.006, ap); } // herringbone
}

/// Colour of the cloth (linear light). cut: aCut (x = distance from the cutting line in metres, yzw = seam colour).
/// With folds (realistic look): valleys are darker, denim is worn on the crests.
#ifdef CLOTH_FOLDS
half3 ClothColour(Spot s, half3 tint, half3 two, float4 cut, Folds fold)
#else
half3 ClothColour(Spot s, half3 tint, half3 two, float4 cut)
#endif
{
    float k, k2, green; Pattern(s, k, k2, green); half3 leaf = _Pattern > 4.5 && _Pattern < 5.5 ? two * 0.35 + 0.35 : lerp(two * 0.55 + half3(0.02, 0.06, 0.01), half3(0.03, 0.14, 0.03), green);
    half3 c = lerp(lerp(tint, two, saturate(k)), leaf, saturate(k2));
    [branch] if (_Weave > 3.5) // denim: worn on the front, twill, side seams on the legs
    {
        float ap = s.px, front = s.f.w > 0.5 ? smoothstep(0.1, 1.0, s.f.y) : 0.35;
    #ifdef CLOTH_FOLDS
        front = smoothstep(-0.2, 1.0, s.f.y) * (s.f.w > 0.5 ? lerp(0.3, 1.0, smoothstep(0.80, 0.60, s.f.z)) * (1.0 - 0.5 * smoothstep(0.42, 0.22, s.f.z)) : 0.3); front = saturate(front + 1.3 * max(0, fold.hollow)); // one pair of trousers, not a patch over the hips
    #endif
        c = lerp(c, c * 0.45 + half3(0.42, 0.5, 0.6) * (0.35 + 0.65 * dot(tint, half3(0.6, 0.6, 0.6))), front * (0.16 + 0.42 * Noise(s.p * float3(9, 9, 5))));
    #ifndef _LITE
        c *= 0.86 + 0.28 * abs(frac((s.turn * s.radius + s.f.z * 0.7) / 0.0019) - 0.5) * 2.0 * Soft(0.0019, ap);
    #else
        c *= 0.86 + 0.14 * Soft(0.0019, ap);
    #endif
        if (s.f.w > 0.5 && s.f.w < 1.5)
        {
            float a = abs(abs(s.turn) - 1.5708) * s.radius; c *= 1.0 - 0.34 * (1.0 - smoothstep(0.0008, 0.0022 + ap, a));
            c = lerp(c, half3(0.42, 0.22, 0.07), (1.0 - smoothstep(0.0005, 0.0009 + ap, abs(a - 0.004))) * step(0.35, frac(s.f.z / 0.006)) * 0.55);
        }
    }
#ifndef _LITE
    [branch] if (_Mottle.z > 0) c *= _Mottle.y + _Mottle.z * Noise(s.p * _Mottle.x); // wool is never quite one colour
#endif
    if (_SeamColour > 0.5) { if (cut.x < 0.0014) c = cut.yzw; } else if (cut.x < 0.0009) c *= 0.82;
#ifdef CLOTH_FOLDS
    c *= 1.0 - 0.42 * saturate(-fold.hollow * 1.6); // little light gets into a fold
#endif
    return c;
}

/// Leaves out noise finer than a pixel. Where trunk and sleeve meet, the place on the cloth jumps within a few pixels; without this, the shoulders of leather and quilted jackets glitter (the original does).
float Calm(float frequency, float px) { return 1.0 - smoothstep(0.8, 1.6, px * frequency); }

/// Height of the weave in metres.
float ClothHeight(Spot s, float rib)
{
    float px = s.px, h = 0;
    [branch] if (_Noise1.z > 0) h = Noise(s.p * _Noise1.xxy) * _Noise1.z * (_Noise1.w > 0 ? Soft(_Noise1.w, px) : Calm(max(_Noise1.x, _Noise1.y), px));
    [branch] if (_Noise2.y > 0) h += Noise(s.p * _Noise2.x) * _Noise2.y * Calm(_Noise2.x, px);
    [branch] if (_Weave > 0.5)
    {
        if (_Weave < 1.5) h += abs(frac(Cells(0.0052, s).x) - 0.5) * 0.0021 * Soft(0.0052, px); // ribbed
        else if (_Weave < 2.5) { float x = Cells(0.0075, s).x; h += ((0.5 + 0.5 * cos(TURN * x)) * 0.0011 + abs(frac(s.f.z / 0.0058 + abs(frac(x) - 0.5)) - 0.5) * 0.0011) * Soft(0.0075, px); } // knitted
        else if (_Weave < 3.5) // cables
        {
            float x = (frac(Cells(0.05, s).x) - 0.5) * 2.0, t = 0.23 * sin(s.f.z * 105.0); h += (max(0.0, 0.42 - abs(x - t)) + max(0.0, 0.42 - abs(x + t))) * 0.0068; if (abs(x) > 0.66) h += (0.5 + 0.5 * cos(x * 42.0)) * 0.001 * Soft(0.006, px);
        }
        else h += abs(frac((s.turn * s.radius + s.f.z * 0.7) / 0.0019) - 0.5) * 0.00028 * Soft(0.0019, px); // denim
    }
    [branch] if (_Ribbed > 0.5) h = lerp(h, (0.5 + 0.5 * cos(TURN * Cells(0.0062, s).x)) * 0.0024 * Soft(0.0062, px), smoothstep(0.3, 0.6, rib)); return h;
}

/// Lace: 1 = thread, 0 = hole. Solid from afar.
float Lace(Spot s, float cut)
{
    float2 l = frac(Cells(0.013, s)) - 0.5, n = abs(abs(l) - 0.5); float a = Rosette(l, 0.34, 0); return (a < 0 && a > -0.13) || min(n.x, n.y) < 0.07 || length(l) < 0.09 || cut < 0.0035 || s.px > 0.0045 ? 1 : 0;
}

/// For the passes without colour: throws away what is cut off, and the holes of lace.
void ClothCut(float4 f, float cut) { Spot s = MakeSpot(f); clip(cut); [branch] if (_Lace > 0.5) clip(Lace(s, cut) - 0.5); }
#endif
