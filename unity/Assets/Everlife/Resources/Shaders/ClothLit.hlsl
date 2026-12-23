// Shared by Cloth.shader and Trim.shader: depth offset, shadow vertices, and URP's lighting with the soft sheen of fabrics (three.js: "Charlie" lobe, roughness 0.5).
// Written against URP 17.7 (Unity 6000.7). The shader that includes this file has declared its UnityPerMaterial block before.
#ifndef EVERLIFE_CLOTH_LIT
#define EVERLIFE_CLOTH_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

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

float3 _LightDirection, _LightPosition; // set by URP while it draws shadow maps
float4 ShadowPosition(float3 position, float3 normal)
{
    float3 ws = TransformObjectToWorld(position), n = TransformObjectToWorldNormal(normal);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 l = normalize(_LightPosition - ws);
#else
    float3 l = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l)));
}

/// Relief without tangents (Mikkelsen, as in the original): h = height in metres, n = normal towards the viewer, face = 1 front, -1 back. Every sign appears twice, so left- or right-handed space and the direction of ddy do not matter.
float3 Relief(float3 ws, float3 n, float h, float face)
{
    float3 sx = ddx(ws), sy = ddy(ws), a = cross(sy, n), b = cross(n, sx); float det = dot(sx, a) * face; float3 m = abs(det) * n - sign(det) * (ddx(h) * a + ddy(h) * b), r = dot(m, m) > 1e-20 ? normalize(m) : n; return normalize(lerp(n, r, 0.85));
}

/// Share of the light that the sheen layer sends back, by the angle of looking or lighting.
half SheenShare(half cosine) { return saturate(exp(-2.69948 * cosine - 0.65042)); }

/// Normal of thin trims, towards the viewer. Not all of their triangles are wound the way their normals point (as in the original), and a normal that points away would mirror the surroundings like glass seen edge-on.
float3 Facing(float3 n, float3 v) { float d = dot(n, v); return d < -0.2 ? -n : d < 0 ? normalize(n - 2.0 * d * v) : n; } // just below 0 it is only the rounded edge of a button

/// Stockings. Browsers mix them into the finished picture, Unity into linear light: there dark ones would look too thin and white ones too thick. This gives the colour and share that end up the same.
/// lit = the cloth in light, cloth = its own colour, a = opacity wanted. Tone mapping and screen together are close to x / (x + k). The leg is not known here, so a middle skin in the same light stands for it; at the outline, where the background shows through, a light grey.
half4 Veil(half3 lit, half3 cloth, float a)
{
    const float k = 0.213; const float3 w = float3(0.2126, 0.7152, 0.0722); float3 leg = lerp(float3(0.42, 0.22, 0.14) * min(dot(lit, w) / (dot(cloth, w) + 0.03), 2.0), 0.7, smoothstep(0.6, 0.9, a));
    float g = dot(leg, w) + k, share = a * g / ((1 - a) * (dot(lit, w) + k) + a * g); float3 y = min(lerp(leg / (leg + k), lit / (lit + k), a), 0.98);
    return half4(max(0, (k * y / (1 - y) - (1 - share) * leg) / share), share);
}

struct Lit { BRDFData brdf; float3 n; half3 v; half sheen, share, nv; bool shiny; };
half3 OneLight(Lit s, Light l)
{
    half3 c = LightingPhysicallyBased(s.brdf, l, s.n, s.v, s.shiny, false);
#ifndef _LITE
    [branch] if (s.sheen > 0)
    {
        half nl = saturate(dot(s.n, l.direction)), nh = saturate(dot(s.n, SafeNormalize(float3(l.direction) + float3(s.v)))), sin2 = max(1 - nh * nh, 0.0078125);
        c = c * (1 - s.sheen * max(s.share, SheenShare(nl))) + l.color * (l.distanceAttenuation * l.shadowAttenuation * nl * s.sheen * 3 * sin2 * sin2 * saturate(0.25 / max(nl + s.nv - nl * s.nv, 1e-3)));
    }
#endif
    return c;
}

/// URP's lighting (UniversalFragmentPBR) with sheen. sheen = strength x 0.35. _LITE: no sheen, no reflections (their average colour instead), true highlights only on smooth things.
half4 Shade(float3 ws, float4 cs, half3 lamps, float3 n, half3 v, half3 albedo, half metallic, half smoothness, half sheen, half alpha, bool transparent)
{
    InputData d = (InputData)0; d.positionWS = ws; d.positionCS = cs; d.normalWS = n; d.viewDirectionWS = v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
    d.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(ws, transparent) : float4(0, 0, 0, 0); 
#ifdef _SCREEN_SPACE_IRRADIANCE
    d.bakedGI = transparent ? SampleSH(n) : SampleScreenSpaceGI(cs.xy, GetInvPreExposureMultiplier()); // light that bounced off the surroundings (realistic look)
#else
    d.bakedGI = SampleSH(n);
#endif
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.metallic = metallic; s.smoothness = smoothness; s.normalTS = half3(0, 0, 1); s.occlusion = 1; s.alpha = alpha;
    Lit x = (Lit)0; x.brdf = InitializeBRDFData(s, false, false); x.n = n; x.v = v; x.sheen = sheen; x.nv = saturate(dot(n, v)); x.share = SheenShare(x.nv);
#ifdef _LITE
    const bool reflections = false; x.shiny = smoothness > 0.35;
#else
    const bool reflections = true; x.shiny = true;
#endif
    half4 mask = CalculateShadowMask(d); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(d, s, transparent); Light sun = GetMainLight(d, mask, ao, true, transparent); MixRealtimeAndBakedGI(sun, n, d.bakedGI);
    URP_LIGHT_ACCUM3 c = GlobalIllumination(x.brdf, CreateEmptyBRDFData(), 0, d.bakedGI, ao.indirectAmbientOcclusion, ws, n, v, d.normalizedScreenSpaceUV, false, reflections);
#ifdef _LITE
    if (!x.shiny) x.brdf.diffuse += x.brdf.specular * 0.4; // the highlight of something matt is so wide that an even share of each light looks the same
#else
    c = c * (1 - sheen * x.share) + d.bakedGI * (sheen * x.share * ao.indirectAmbientOcclusion);
#endif
    c += OneLight(x, sun);
#if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
        c += OneLight(x, GetAdditionalLight(lightIndex, d, mask, ao, true, transparent));
    }
    #endif
    { InputData inputData = d; LIGHT_LOOP_BEGIN(count) c += OneLight(x, GetAdditionalLight(lightIndex, d, mask, ao, true, transparent)); LIGHT_LOOP_END } // the macro looks for "inputData"
#elif defined(_ADDITIONAL_LIGHTS_VERTEX)
    c += lamps * x.brdf.diffuse;
#endif
    return half4(ClampExposed(d.preExposureMultiplier * BlendDistanceFog(c, cs)), alpha);
}
#endif
