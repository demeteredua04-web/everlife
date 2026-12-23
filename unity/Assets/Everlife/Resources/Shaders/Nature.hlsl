// Shared by the plants, the grass, the land and the woods of the realistic look. All values with _N… are set once per frame by Unity/Countryside.cs.
#ifndef EVERLIFE_NATURE
#define EVERLIFE_NATURE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _NSun, _NTop, _NRim, _NShine; // the sky, from RealLook's sky material: direction of the sun, colour overhead, colour at the horizon, sunlight
float4 _NTime;                       // x wind clock, y the same one picture earlier, z number of the picture, w strength of the wind
float4 _NMid;                        // xy: the middle of the land in the world (x, z), zw: half size of the lot
float4 _NLot;                        // the lot in the world: x and z of its corner, width, depth
TEXTURE2D(_NGrain); TEXTURE2D(_NMask); TEXTURE2D_FLOAT(_NHeight); TEXTURE2D(_NSlope); TEXTURE2D(_NFields); TEXTURE2D(_NTurf); TEXTURE2D(_NTurfN);
SAMPLER(sampler_linear_repeat); SAMPLER(sampler_linear_clamp); SAMPLER(sampler_point_clamp); SAMPLER(sampler_trilinear_repeat_aniso8); SAMPLER(sampler_trilinear_repeat_aniso4); SAMPLER(sampler_trilinear_clamp_aniso4);
#define LAND_WIDE 24000.0
#define LAND_NEAR 5120.0
#define LAND_TOP 1600.0

float Rnd (float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float Speck (float2 px) { return InterleavedGradientNoise(px, (int)((uint)_NTime.z & 63u)); } // changes with every picture, so that TAA turns it into soft edges
/// A plant changes smoothly from one level of detail to the next.
#define FADE(px) { float f_ = unity_LODFade.x, s_ = Speck(px); clip(f_ - (f_ < 0 ? -s_ : s_)); }
/// Far away the holes between leaves and needles would eat the leaves: this makes them grow a little.
float Grown (float a, float2 uv, float size, float how = 0.22) { float2 x = ddx(uv) * size, y = ddy(uv) * size; return a * (1 + how * max(0, 0.5 * log2(max(dot(x, x), dot(y, y))) - 0.6)); }
/// Cuts out a leaf with an edge exactly one pixel wide.
void Cut (float a, float2 px) { a = (a - 0.42) / max(fwidth(a), 0.02) + 0.5; clip(a - 0.04 - 0.92 * Speck(px)); }

// ---- place on the land: x to the east, y to the south, metres from its middle ----
float2 LandAt (float3 ws) { return float2(-(ws.x - _NMid.x), ws.z - _NMid.y); }
float LandHeight (float2 p) // smoothed over the grid of the map
{
    float2 q = (p / LAND_WIDE + 0.5) * 2048 - 0.5, i = floor(q), f = q - i, f2 = f * f, f3 = f2 * f, w0 = (1 - f) * (1 - f) * (1 - f) / 6, w1 = (4 - 6 * f2 + 3 * f3) / 6, w3 = f3 / 6, w2 = 1 - w0 - w1 - w3, a = w0 + w1, b = w2 + w3; float2 u = (i - 0.5 + w1 / a) / 2048, v = (i + 1.5 + w3 / b) / 2048;
    #define HH(x, y) SAMPLE_TEXTURE2D_LOD(_NHeight, sampler_linear_clamp, float2(x, y), 0).r
    return LAND_TOP * (a.y * (a.x * HH(u.x, u.y) + b.x * HH(v.x, u.y)) + b.y * (a.x * HH(u.x, v.y) + b.x * HH(v.x, v.y)));
}
/// A map of the land read smoothly: without this the grid of the map shows on steep slopes.
float4 LandSmooth (TEXTURE2D_PARAM(t, s), float2 uv)
{
    float2 q = uv * 2048 - 0.5, i = floor(q), f = q - i, f2 = f * f, f3 = f2 * f, w0 = (1 - f) * (1 - f) * (1 - f) / 6, w1 = (4 - 6 * f2 + 3 * f3) / 6, w3 = f3 / 6, w2 = 1 - w0 - w1 - w3, a = w0 + w1, b = w2 + w3; float2 u = (i - 0.5 + w1 / a) / 2048, v = (i + 1.5 + w3 / b) / 2048;
    return a.y * (a.x * SAMPLE_TEXTURE2D_LOD(t, s, u, 0) + b.x * SAMPLE_TEXTURE2D_LOD(t, s, float2(v.x, u.y), 0)) + b.y * (a.x * SAMPLE_TEXTURE2D_LOD(t, s, float2(u.x, v.y), 0) + b.x * SAMPLE_TEXTURE2D_LOD(t, s, v, 0));
}
float RoadBend (float x) { float a = abs(x) - 140; return a <= 0 ? 0 : 46 * sin(a / 330) * smoothstep(0, 260, a) * sign(x); }
/// How far south of the middle of the street.
float Way (float2 p) { return p.y - 15.4 - RoadBend(p.x); }

// ---- air ----
/// The sky at the horizon in this direction, exactly as Sky.hlsl paints it.
float3 HazeColour (float3 dir) { float s = saturate(dot(dir, _NSun.xyz)); return _NRim.rgb + _NShine.rgb * (0.10 * pow(s, 6) + 0.35 * pow(s, 60)); }
/// Air between the eye and a place: blue light is scattered first, so far things get bluer and paler until they become sky.
float3 Haze (float3 c, float3 ws)
{
    float3 d = ws - _WorldSpaceCameraPos; float far = length(d), up = max(1, abs(d.y)) / 900, thin = (1 - exp(-up)) / up; float3 t = exp(-far * 0.001 * thin * float3(0.062, 0.090, 0.132)); float3 dir = d / max(far, 0.01); dir.y = 0.02; return c * t + HazeColour(normalize(dir)) * (1 - t) * lerp(float3(0.80, 0.90, 1.0), 1, 1 - t);
}

// ---- wind ----
float Gust (float2 at, float t) { return 0.55 + 0.30 * sin(t * 0.43 - at.x * 0.11 + at.y * 0.07) + 0.22 * sin(t * 0.91 + at.x * 0.19 - at.y * 0.15); }
static const float3 WindWay = float3(-0.86, 0, 0.51);

// ---- the ground: lawn inside the fence, meadow outside; the blades standing on it take the same colours ----
/// 1 on the lot, 0 outside.
float OnLot (float3 ws) { float2 p = abs(ws.xz - _NLot.xy - _NLot.zw * 0.5) - _NLot.zw * 0.5 - 0.1; return max(p.x, p.y) < 0; }
/// The colour of the grass here, seen from a distance.
/// far: small patterns turn into their average with distance, or they would show as stripes and lattices.
float3 GrassTone (float2 p, float lot, float far)
{
    float4 a = SAMPLE_TEXTURE2D_LOD(_NGrain, sampler_linear_repeat, p / 61, 0), b = SAMPLE_TEXTURE2D_LOD(_NGrain, sampler_linear_repeat, p.yx / 13.7 + 0.37, 0), c = SAMPLE_TEXTURE2D_LOD(_NGrain, sampler_linear_repeat, p / 4.1 + 0.11, 0); b = lerp(b, 0.5, smoothstep(120, 420, far)); c = lerp(c, 0.5, smoothstep(30, 110, far)); float big = a.r, mid = b.g, clump = c.a, dry = saturate((a.g * 0.6 + b.r * 0.55 - 0.52) * 3);
    float3 lawn = lerp(float3(0.158, 0.258, 0.076), float3(0.222, 0.330, 0.104), saturate(big * 0.55 + mid * 0.55 - 0.05)); lawn = lerp(lawn, float3(0.325, 0.330, 0.140), dry * 0.35); lawn *= 0.93 + 0.14 * clump;
    float3 wild = lerp(float3(0.140, 0.196, 0.048), float3(0.212, 0.262, 0.072), saturate(big * 0.6 + mid * 0.5 - 0.05)); wild = lerp(wild, float3(0.300, 0.282, 0.125), dry * 0.45); wild *= 0.84 + 0.32 * clump; return lerp(wild, lawn, lot);
}
#endif
