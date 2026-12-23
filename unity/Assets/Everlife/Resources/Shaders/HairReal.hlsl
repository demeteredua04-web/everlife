// Hair of the realistic look (_EVERLIFE_REAL). Included by Hair.shader after HairLit.hlsl. What the vertices carry: People/Hair.Real.cs; the picture of the hairs: People/HairSheet.cs.
// Light on a hair, after Marschner 2003 in the short form of Karis 2016: a hair is a small glass cylinder with colour in it. It mirrors light at its surface (white highlight, moved towards the root), lets light through (glow against the sun, once coloured)
// and throws it back from its far side (second highlight, moved towards the tip, twice coloured). What has wandered from hair to hair is added as soft light.
#ifndef EVERLIFE_HAIR_REAL
#define EVERLIFE_HAIR_REAL
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

float _HairStep; // number of the picture for TAA, -1 = this camera has none (Unity/HairLook.cs)
struct HairIn { float4 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; float4 color : COLOR; float3 two : TEXCOORD1; float4 f : TEXCOORD3; float3 before : TEXCOORD4; };
struct HairV
{
    float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float3 t : TEXCOORD3; half3 color : TEXCOORD4; float3 two : TEXCOORD5; float4 f : TEXCOORD6;
#ifdef EVERLIFE_HAIR_MOVES
    float4 now : TEXCOORD7; float4 before : TEXCOORD8;
#endif
};
HairV HairVertex(HairIn a)
{
    HairV o = (HairV)0; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), _DepthUnits); o.n = TransformObjectToWorldNormal(a.normal); o.t = TransformObjectToWorldDir(a.tangent.xyz); o.uv = a.uv; o.color = a.color.rgb; o.two = a.two; o.f = a.f;
#ifdef EVERLIFE_HAIR_MOVES
    o.now = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, float4(a.position.xyz, 1))); o.before = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(unity_MotionVectorsParams.x == 1 ? a.before : a.position.xyz, 1)));
#endif
    return o;
}
HairV HairShadowVertex(HairIn a)
{
    HairV o = (HairV)0; float3 ws = TransformObjectToWorld(a.position.xyz), n = TransformObjectToWorldNormal(a.normal);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 l = normalize(_LightPosition - ws);
#else
    float3 l = _LightDirection;
#endif
    o.ws = ws; o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l))); o.uv = a.uv; o.two = a.two; return o;
}

// ---- shape ----
/// Four random numbers for a little cube of space.
float4 Dice(float3 cell) { uint3 q = asuint(int3(cell)) * uint3(1597334673u, 3812015801u, 2798796415u); uint n = q.x ^ q.y ^ q.z; uint4 r = n * uint4(1597334673u, 3812015801u, 2798796415u, 1979697957u); r ^= r >> 16; r *= 0x7feb352du; r ^= r >> 15; return float4(r) * 2.3283064e-10; }
/// Very short hair, cut across at one height: a dot for every hair. at = place on the head in metres. layer 0 = the closed base under longer hair, which only breaks up at the hairline.
half Dots(float3 at, float layer, half cover)
{
    float3 p = at * 1700, c = floor(p); float4 h = Dice(c); float size = length(max(abs(ddx(p)), abs(ddy(p)))), d = distance(p - c, 0.3 + 0.4 * h.xyz), r = lerp(0.36, 0.2, saturate(layer / 7)); half one = saturate((r - d) / max(size, 0.02) + 0.5) * step(h.w, cover), many = cover * r * r * 2.4;
    half a = lerp(one, many, saturate(size * 1.1 - 0.35)); return layer < 0.5 ? max(a, smoothstep(0.7, 0.98, cover)) : a;
}
half4 HairPicture(HairV i) // r own number, g height in the lock, b direction, a shape
{
    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); if (i.uv.x < -0.5) { t = half4(Dice(floor(i.two * 1700)).x, 0.75, 0.5, Dots(i.two, round(-1 - i.uv.x), i.uv.y)); } return t;
}
/// Half covered pixels: this picture yes, the next one no; TAA makes the average of it.
void HairCut(half a, float2 pixel) { clip(a - (_HairStep < 0 ? 0.4 : lerp(0.05, 0.95, InterleavedGradientNoise(pixel, (int)_HairStep)))); }

// ---- light ----
struct Fibre { float3 ws, t, n, b; half3 v, colour, deep; half4 f; half id, shine; float tv; };
half HairLuma(half3 c) { return dot(c, half3(0.2126, 0.7152, 0.0722)); }
/// Share of the light from direction d that comes through the hair around this point and past the head.
half Reaches(Fibre s, float3 d) { return saturate(s.f.x + s.f.y * dot(s.t, d) + s.f.z * dot(s.n, d) + s.f.w * dot(s.b, d)); }
float Bell(float w, float x) { return exp(-0.5 * x * x / (w * w)) / (2.5066 * w); }
half Edge5(half f0, float c) { float k = 1 - c; float k2 = k * k; return f0 + (1 - f0) * k2 * k2 * k; }
half3 HairLamp(Fibre s, float3 l, half3 e)
{
    half open = Reaches(s, l); if (open < 0.004 || HairLuma(e) < 1e-4) return 0;
    float tl = dot(s.t, l), sum = tl + s.tv, away = cos(0.5 * abs(asin(clamp(s.tv, -1, 1)) - asin(clamp(tl, -1, 1)))); float3 lp = l - tl * s.t, vp = s.v - s.tv * s.t; float round = dot(lp, vp) * rsqrt(dot(lp, lp) * dot(vp, vp) + 1e-4), halfRound = sqrt(saturate(0.5 + 0.5 * round)), vl = dot(s.v, l);
    const float wide = 0.13; float shift = 0.035 + (s.id - 0.5) * 0.09;
    // at the surface
    half3 shine = Bell(wide * 1.3 * max(halfRound, 0.25), sum + 2 * shift) * 0.25 * halfRound * Edge5(0.0465, sqrt(saturate(0.5 + 0.5 * vl))) * s.shine;
    // through it
    float bend = 1.19 / away + 0.36 * away, k = 1 / bend, h = halfRound * (1 + k * (0.6 - 0.8 * round)), f = Edge5(0.0465, away * sqrt(saturate(1 - h * h))); shine += Bell(wide * 0.75, sum - shift) * exp(-3.65 * round - 3.98) * (1 - f) * (1 - f) * pow(s.colour, 0.5 * sqrt(saturate(1 - h * h * k * k)) / away);
    // back from the far side
    f = Edge5(0.0465, away * 0.5); shine += Bell(wide * 1.7, sum - 4 * shift) * exp(17 * round - 16.78) * (1 - f) * (1 - f) * f * pow(s.colour, 0.8 / away) * 1.6;
    // from hair to hair
    half soft = lerp(saturate((dot(s.n, l) + 0.45) / 1.45), sqrt(saturate(1 - tl * tl)), 0.4); half3 tint = lerp(s.deep, s.colour, open);
    return e * open * (shine * PI + soft * tint);
}
#if defined(_ADDITIONAL_LIGHTS)
    #define HAIR_LAMP(i) { Light light = GetAdditionalLight(i, s.ws, half4(1, 1, 1, 1), false); half reach = SampleAdditionalLightRealtimeShadow(i, s.ws + light.direction * 0.045, light.direction); sum += HairLamp(s, light.direction, light.color * light.distanceAttenuation * reach); }
    #if USE_CLUSTER_LIGHT_LOOP
        #define HAIR_LAMPS { [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++) HAIR_LAMP(lightIndex) } { LIGHT_LOOP_BEGIN(0) HAIR_LAMP(lightIndex) LIGHT_LOOP_END }
    #else
        #define HAIR_LAMPS { uint lampCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(lampCount) HAIR_LAMP(lightIndex) LIGHT_LOOP_END }
    #endif
#else
    #define HAIR_LAMPS
#endif

half4 ShadeHair(HairV i)
{
    half4 p = HairPicture(i); half3 v = GetWorldSpaceNormalizeViewDir(i.ws); float3 flat = normalize(cross(ddx(i.ws), ddy(i.ws))); bool stub = i.uv.x < -0.5; half a = p.a; if (!stub) a = saturate(a * 1.3) * smoothstep(0.02, 0.2, abs(dot(flat, v))); HairCut(a, i.cs.xy); // sheets seen from their edge would be hard lines
    Fibre s; s.ws = i.ws; s.v = v; s.t = normalize(i.t); s.n = normalize(i.n - s.t * dot(i.n, s.t)); s.b = cross(s.n, s.t); s.f = i.f; if (!stub) { float3 lean = normalize(s.t + s.b * ((p.b * 2 - 1) * 1.5 * i.two.y)); s.t = lean; } s.id = p.r; s.tv = dot(s.t, v);
    half3 base = clamp(i.color * _BaseColor.rgb, 0.0008, 0.93); s.colour = pow(base, 1 + (p.r - 0.5) * 0.5); half high = lerp(0.42, 1.08, p.g); s.colour *= high; s.deep = s.colour * s.colour / max(HairLuma(s.colour), 1e-3) * 0.75; s.deep = lerp(s.deep, s.colour, 0.35); s.shine = lerp(0.45, 1.5, p.r) * high * _SpecularIntensity;
    half3 sum = 0; float2 screen = GetNormalizedScreenSpaceUV(i.cs); InputData inputData = (InputData)0; inputData.positionWS = s.ws; inputData.normalizedScreenSpaceUV = screen; // for LIGHT_LOOP_BEGIN
    { float3 at = s.ws + _MainLightPosition.xyz * 0.045; Light light = GetMainLight(); half reach = MainLightShadowsAvailable() ? SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(at, false), false) : 1; sum += HairLamp(s, light.direction, light.color * light.distanceAttenuation * reach); } // the hair's own shadow is in s.f already, so the shadow is asked for a little nearer to the lamp
    HAIR_LAMPS
    // light from all sides
    half3 around;
#if defined(_SCREEN_SPACE_IRRADIANCE)
    around = SampleScreenSpaceGI(i.cs.xy, GetInvPreExposureMultiplier());
#else
    around = SampleSH(s.n);
#endif
    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(screen, 1, false); half open = saturate(s.f.x * 1.9) * lerp(1, ao.indirectAmbientOcclusion, 0.4); sum += around * open * lerp(s.deep, s.colour, open);
    float3 out1 = normalize(normalize(v - s.t * s.tv) + s.n * 0.6), back = reflect(-v, out1); half here = clamp(HairLuma(around) / max(HairLuma(SampleSH(s.n)), 1e-3), 0.02, 1.25); sum += GlossyEnvironmentReflection(back, s.ws, 0.5, 1, screen, true) * here * Reaches(s, back) * (0.045 * s.shine + 0.10 * s.colour);
    return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(sum, i.cs)), 1);
}
#endif
