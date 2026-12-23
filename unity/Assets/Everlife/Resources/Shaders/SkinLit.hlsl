// Shared by Skin, SkinPart, Eye and Tight: vertex programs of all passes, depth offset, relief without tangents, and URP's lighting taken apart so that every material can add its own share.
// Written against URP 17.7 (Unity 6000.7). The shader that includes this file has declared its UnityPerMaterial block (with _DepthUnits) before.
#ifndef EVERLIFE_SKIN_LIT
#define EVERLIFE_SKIN_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; float4 two : TEXCOORD1; float4 cut : TEXCOORD2; float4 f : TEXCOORD3; };
struct Varyings
{
    float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 normal : TEXCOORD2; half3 color : TEXCOORD3; float4 cut : TEXCOORD4; float4 f : TEXCOORD5; half4 two : TEXCOORD6; float3 os : TEXCOORD7;
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half3 lamps : TEXCOORD8;
#endif
};

/// three.js polygonOffsetUnits: 1 unit = 2^-24 of the depth range, negative = towards the camera. Clothes lie millimetres apart; this decides who wins. (Not ShaderLab's Offset: its unit is another one on float depth.)
float4 Nearer(float4 cs, float units)
{
#if UNITY_REVERSED_Z
    cs.z -= units * 5.9604645e-8 * cs.w;
#else
    cs.z += units * 1.1920929e-7 * cs.w; // OpenGL: -1 to 1
#endif
    return cs;
}

Varyings LitVertex(Attributes a)
{
    Varyings o = (Varyings)0; o.os = a.position.xyz; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), _DepthUnits); o.normal = TransformObjectToWorldNormal(a.normal); o.uv = a.uv; o.color = a.color.rgb; o.cut = a.cut; o.f = a.f; o.two = a.two;
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    o.lamps = VertexLighting(o.ws, o.normal);
#endif
    return o;
}

float3 _LightDirection, _LightPosition; // set by URP while it draws shadow maps
Varyings ShadowVertex(Attributes a)
{
    Varyings o = (Varyings)0; float3 ws = TransformObjectToWorld(a.position.xyz), n = TransformObjectToWorldNormal(a.normal);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 l = normalize(_LightPosition - ws);
#else
    float3 l = _LightDirection;
#endif
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l))); o.uv = a.uv; o.cut = a.cut; return o;
}

/// Motion of skinned meshes for TAA. URP's own fallback pass knows no depth offset, so upper layers of clothes would be missing in it.
struct MovedAttributes { float4 position : POSITION; float2 uv : TEXCOORD0; float4 cut : TEXCOORD2; float3 before : TEXCOORD4; };
struct Moved { float4 cs : SV_POSITION; float4 now : TEXCOORD0; float4 before : TEXCOORD1; float2 uv : TEXCOORD2; float4 cut : TEXCOORD3; };
Moved MovedVertex(MovedAttributes a)
{
    Moved o; o.cs = Nearer(TransformObjectToHClip(a.position.xyz), _DepthUnits); o.now = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, float4(a.position.xyz, 1))); o.uv = a.uv; o.cut = a.cut;
    o.before = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(unity_MotionVectorsParams.x == 1 ? a.before : a.position.xyz, 1))); return o;
}
float4 Motion(Moved i) { return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.before), 0, 0); }

/// Bump from a height picture (Mikkelsen, as three.js perturbNormalArb); dh = change of height to the next pixel right and up. Every sign appears twice, so left- or right-handed space and the direction of ddy do not matter.
float3 BumpNormal(float3 ws, float3 n, float2 dh, float face)
{
    float3 px = normalize(ddx(ws)), py = normalize(ddy(ws)), a = cross(py, n), b = cross(n, px); float det = dot(px, a) * face; return normalize(abs(det) * n - sign(det) * (dh.x * a + dh.y * b));
}

// ---- light ----
/// A point of a surface and how it takes up light. f0 = colour of the mirror-like part, coat = strength of a clear layer on top.
struct Spot { float3 ws; float4 cs; float3 n; half3 v, albedo, f0, emission, lamps; half smooth, coat, coatSmooth, alpha, occlusion; bool transparent; };
Spot NewSpot(Varyings i, float3 n, half3 v) { Spot s = (Spot)0; s.ws = i.ws; s.cs = i.cs; s.n = n; s.v = v; s.f0 = 0.04; s.alpha = 1; s.occlusion = 1;
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    s.lamps = i.lamps;
#endif
    return s; }

InputData Inputs(Spot s)
{
    InputData d = (InputData)0; d.positionWS = s.ws; d.positionCS = s.cs; d.normalWS = s.n; d.viewDirectionWS = s.v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(s.cs); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
    d.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(s.ws, s.transparent) : float4(0, 0, 0, 0); return d;
}
/// Soft light from all sides: the ray traced one where URP offers it, otherwise that of the room.
half3 Around(Spot s)
{
    half3 c;
#if defined(_SCREEN_SPACE_IRRADIANCE)
    if (!s.transparent) c = SampleScreenSpaceGI(s.cs.xy, GetInvPreExposureMultiplier()); else
#endif
    c = SampleSH(s.n); return c;
}
half4 Done(Spot s, half3 c) { return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c + s.emission, s.cs)), s.alpha); }

/// URP's loop over all lights. BODY sees "light". The names inputData, mask and ao must exist.
#if defined(_ADDITIONAL_LIGHTS)
    #if USE_CLUSTER_LIGHT_LOOP
        #define EVERY_LAMP(BODY) { [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++) { Light light = GetAdditionalLight(lightIndex, inputData, mask, ao, true, s.transparent); BODY } } { LIGHT_LOOP_BEGIN(0) Light light = GetAdditionalLight(lightIndex, inputData, mask, ao, true, s.transparent); BODY LIGHT_LOOP_END }
    #else
        #define EVERY_LAMP(BODY) { uint lampCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(lampCount) Light light = GetAdditionalLight(lightIndex, inputData, mask, ao, true, s.transparent); BODY LIGHT_LOOP_END }
    #endif
#else
    #define EVERY_LAMP(BODY)
#endif

/// The browser look: three.js MeshPhysicalMaterial in URP's words. _LITE: no reflections (their average colour instead).
half4 Shade(Spot s)
{
    InputData inputData = Inputs(s); BRDFData b = InitializeBRDFDataDirect(s.albedo, s.albedo, s.f0, Max3(s.f0.r, s.f0.g, s.f0.b), 1 - Max3(s.f0.r, s.f0.g, s.f0.b), s.smooth, s.alpha, false), k = CreateEmptyBRDFData(); bool coat = s.coat > 0; if (coat) k = InitializeBRDFDataDirect(1, 0.96, 0.04, 0.04, 0.96, s.coatSmooth, 1, false);
#ifdef _LITE
    const bool reflections = false;
#else
    const bool reflections = true;
#endif
    half4 mask = CalculateShadowMask(inputData); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, s.occlusion, s.transparent); Light sun = GetMainLight(inputData, mask, ao, true, s.transparent);
    URP_LIGHT_ACCUM3 c = GlobalIllumination(b, k, s.coat, Around(s), ao.indirectAmbientOcclusion, s.ws, s.n, s.v, inputData.normalizedScreenSpaceUV, coat, reflections);
    c += LightingPhysicallyBased(b, k, sun, s.n, s.v, s.coat, true, coat);
    EVERY_LAMP(c += LightingPhysicallyBased(b, k, light, s.n, s.v, s.coat, true, coat);)
#if defined(_ADDITIONAL_LIGHTS_VERTEX)
    c += s.lamps * b.diffuse;
#endif
    return Done(s, c);
}
#endif
