// Shared by Hair.shader and Beard.shader: vertex programs, depth offset, normals from screen derivatives, lighting.
// Written against URP 17.7 (Unity 6000.7). The shader that includes this file has declared its UnityPerMaterial block before.
#ifndef EVERLIFE_HAIR_LIT
#define EVERLIFE_HAIR_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; }; // color: linear light, may be a little above 1
struct Varyings
{
    float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 normal : TEXCOORD2; half3 color : TEXCOORD3;
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half3 lamps : TEXCOORD4;
#endif
};

// three.js polygonOffsetUnits on a 24 bit depth buffer: 1 unit = 2^-24 of the depth range, negative = towards the camera.
// ShaderLab's Offset would mean something else on 32 bit float depth. The camera's near plane is that of the original (0.3 m), so the distances are too.
float4 Nearer(float4 cs, float units)
{
#if UNITY_REVERSED_Z
    cs.z -= units * 5.9604645e-8 * cs.w;
#else
    cs.z += units * 1.1920929e-7 * cs.w; // OpenGL: -1 to 1
#endif
    return cs;
}

Varyings LitVertex(Attributes a, float units)
{
    Varyings o = (Varyings)0; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), units); o.normal = TransformObjectToWorldNormal(a.normal); o.uv = a.uv; o.color = a.color.rgb;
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
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l))); o.uv = a.uv; return o;
}

/// Cuts the shape out. With MSAA the edge is spread over one pixel and becomes coverage (three.js alphaToCoverage); without it this is a plain cut. Returns the alpha to write.
half Cut(float a, float cutoff)
{
#ifndef _LITE
    float w = max(fwidth(a), 1e-5); if (IsAlphaToMaskAvailable()) { a = smoothstep(cutoff, cutoff + w, a); if (a <= 0) discard; return a; }
#endif
    clip(a - cutoff); return 1;
}

/// Normal map without tangents, as three.js does it: the directions of u and v come from screen derivatives. The sign of the determinant makes it independent of left- or right-handed space and of which way ddy points.
float3 MapNormal(float3 ws, float2 uv, float3 n, float3 map, float face)
{
    float3 px = ddx(ws), py = ddy(ws), a = cross(py, n), b = cross(n, px); float2 ux = ddx(uv), uy = ddy(uv); float3 t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y; float len = max(dot(t, t), dot(s, s));
    float k = len > 0 ? rsqrt(len) * face * (dot(px, a) < 0 ? -1 : 1) : 0; return normalize((t * map.x + s * map.y) * k + n * map.z);
}

/// Bump from a height picture (Mikkelsen, as three.js perturbNormalArb); dh = change of height to the next pixel right and up.
float3 BumpNormal(float3 ws, float3 n, float2 dh)
{
    float3 px = normalize(ddx(ws)), py = normalize(ddy(ws)), a = cross(py, n), b = cross(n, px); float det = dot(px, a); return normalize(abs(det) * n - sign(det) * (dh.x * a + dh.y * b));
}

/// Hair never turns quite away from the viewer: normals are bent back until dot(n, v) comes near "least".
float3 Lift(float3 n, float3 v, float least) { return normalize(n + v * max(0, least - dot(n, v))); }

/// Full URP lighting. specular: strength of the mirror-like part of a non-metal (1 = 4 %).
half4 Shade(Varyings i, float3 n, half3 v, half3 albedo, half specular, half smoothness, half alpha, bool transparent)
{
    InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
    d.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(i.ws, transparent) : float4(0, 0, 0, 0); d.bakedGI = SampleSH(n);
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    d.vertexLighting = i.lamps;
#endif
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.specular = (0.04 * specular).xxx; s.smoothness = smoothness; s.normalTS = half3(0, 0, 1); s.occlusion = 1; s.alpha = alpha;
#ifdef _LITE
    const bool reflections = false;
#else
    const bool reflections = true;
#endif
    // specular setup, highlights, no premultiplied alpha, no clear coat, receives shadows
    URP_LIGHT_ACCUM4 c = UniversalFragmentPBR(d, s, true, true, false, false, true, transparent, reflections); return half4(ClampExposed(d.preExposureMultiplier * BlendDistanceFog(c.rgb, i.cs)), alpha);
}
#endif
