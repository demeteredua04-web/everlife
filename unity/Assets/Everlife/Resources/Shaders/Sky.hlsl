// The colours of the sky, shared by Sky.shader and SkyMirror.shader.
#include "UnityCG.cginc" // the engine draws the sky the old way: URP's own include would put it in the wrong place
#define TWO_PI 6.28318530718
float4 _SkySun, _SkyTop, _SkyRim, _SkyGround, _SkyShine; float _SkyClouds, _SkyTime;
float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y); }
float Clouds(float2 p, int steps) { float a = 0, w = 0.5; for (int k = 0; k < steps; k++) { a += w * N(p); p = p * 2.03 + 17.1; w *= 0.5; } return a; }
float3 Sky(float3 d, bool fine)
{
    float up = d.y; float3 c = lerp(_SkyRim.rgb, _SkyTop.rgb, 1 - pow(1 - saturate(up), 3.2)); float s = saturate(dot(d, _SkySun.xyz)); c += _SkyShine.rgb * (0.10 * pow(s, 6) + 0.35 * pow(s, 60) + 4 * smoothstep(0.9994, 0.9999, s) * fine);
    if (up > 0.02) { float2 p = d.xz / (up + 0.12) * 1.15 + _SkyTime * 0.004; float k = smoothstep(0.62 - 0.35 * _SkyClouds, 0.95 - 0.25 * _SkyClouds, Clouds(p, fine ? 6 : 3) * 1.25) * smoothstep(0.02, 0.22, up); float3 lit = _SkyRim.rgb * 0.95 + _SkyShine.rgb * (0.22 + 0.25 * pow(s, 3)); c = lerp(c, lit, k * 0.85); }
    return lerp(lerp(_SkyGround.rgb, _SkyRim.rgb, smoothstep(-0.22, -0.02, up)), c, smoothstep(-0.03, 0.02, up)); // haze hides the edge of the world
}
