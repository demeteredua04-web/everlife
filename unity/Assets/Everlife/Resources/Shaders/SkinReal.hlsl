// The realistic look (_EVERLIFE_REAL) of skin, eyes, mouth and tight clothes. Vertex data: Unity/SkinDetail.cs, calculated pictures: Unity/SkinMaps.cs. Included after SkinLit.hlsl, only in forward passes.
#ifndef EVERLIFE_SKIN_REAL
#define EVERLIFE_SKIN_REAL
TEXTURE2D(_SkinScatter); TEXTURE2D(_SkinRelief); SAMPLER(sampler_SkinRelief); TEXTURE2D(_ClothFolds); SAMPLER(sampler_ClothFolds);

half Bright(half3 c) { return dot(c, half3(0.2126, 0.7152, 0.0722)); }
/// Light thrown back by a red carpet or a wooden floor would make faces look burnt, so skin and eyes take only part of its colour.
half3 Calm(half3 light) { return lerp(Bright(light).xxx, light, 0.5); }
/// Relief from true heights: dh = change of height in metres to the next pixel right and up. Unlike BumpNormal its strength does not depend on the distance.
float3 Relief(float3 ws, float3 n, float2 dh, float face)
{
    float3 px = ddx(ws), py = ddy(ws), a = cross(py, n), b = cross(n, px); float det = dot(px, a) * face; float3 g = sign(det) * (dh.x * a + dh.y * b); return normalize(abs(det) * n - g);
}
/// Slope of a repeating relief, as change of height to the next pixel. at = place in tiles, tall = depth in metres times (pixels of the picture / gain in SkinMaps.Pack): 394 for skin, 43 for cloth.
float2 Slope(float2 slope, float2 at, float tall) { return float2(dot(slope, ddx(at)), dot(slope, ddy(at))) * tall; }

/// Share of the surroundings that a shiny surface throws back (Karis 2013).
half3 Mirror(half3 f0, half rough, half nv) { half4 r = rough * half4(-1, -0.0275, -0.572, 0.022) + half4(1, 0.0425, 1.04, -0.04); half a = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y; half2 k = half2(-1.04, 1.04) * a + r.zw; return f0 * k.x + k.y; }
/// The sky's mirror image is the same everywhere, also indoors. Compared with the light that really arrives here it is made darker where the sky is not seen.
half Indoors(half3 around, float3 n) { return clamp(Bright(around) / max(Bright(SampleSH(n)), 1e-3), 0.02, 1.25); }
/// Highlight of one lamp (GGX), in the units of URP's lamps.
half Glint(float3 n, float3 l, half3 v, half nv, half rough, half f0) { float3 h = SafeNormalize(l + v); half nl = saturate(dot(n, l)); return min(nl * PI * DV_SmithJointGGX(saturate(dot(n, h)), nl, nv, rough) * F_Schlick(f0, saturate(dot(l, h))), 40); }

// ---- skin ----
struct Flesh { float3 ws, plain, n; half3 v, albedo; half curve, thin, open, rough1, rough2, f0, fuzz, shine; };
/// Light that has wandered under the skin: red turns further around a curved surface than blue. Fine relief shows in blue and green, red is smoothed out by the wandering.
half3 Wander(Flesh k, float3 l, float3 red, float3 green)
{
    float3 d = float3(dot(red, l), dot(green, l), dot(k.n, l)) * 0.5 + 0.5;
    return half3(SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(d.x, k.curve), 0).r, SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(d.y, k.curve), 0).g, SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(d.z, k.curve), 0).b);
}
/// far = how much of the lamp's light reaches the other side of a thin part
void SkinLamp(inout half3 soft, inout half3 shine, Light light, Flesh k, float3 red, float3 green, half nv, half far)
{
    float3 l = light.direction; half3 e = light.color * light.distanceAttenuation; half s = light.shadowAttenuation;
    half3 edge = half3(lerp(s, s * (2 - s), 0.8), s, s * (0.75 + 0.25 * s)); // the border of a shadow glows red
    soft += e * edge * Wander(k, l, red, green);
    soft += e * far * k.thin * half3(1, 0.28 * k.thin, 0.13 * k.thin) * saturate(0.35 - dot(k.plain, l)) * 1.1; // through ears, nostrils, fingers
    half nl = saturate(dot(k.n, l)); s *= saturate(nl + 2 * k.open * k.open - 0.75); shine += e * s * k.shine * lerp(Glint(k.n, l, k.v, nv, k.rough2, k.f0), Glint(k.n, l, k.v, nv, k.rough1, k.f0), 0.8);
    half down = pow(1 - nv, 4); shine += e * s * k.fuzz * down * (0.25 + 0.75 * nl) * saturate(dot(k.plain, l) * 2 + 0.6); // fine hairs catch the light at the outline
}
half4 ShadeSkin(Spot s, Flesh k)
{
    s.n = k.plain; InputData inputData = Inputs(s); half nv = saturate(dot(k.n, k.v)) + 1e-3; float3 red = normalize(lerp(k.plain, k.n, 0.25)), green = normalize(lerp(k.plain, k.n, 0.7));
    // the shadow is asked for a little above the skin: otherwise the skin's own shadow would cut off the red light behind the edge
    inputData.positionWS = k.ws + k.plain * 0.004; Spot lifted = s; lifted.ws = inputData.positionWS; inputData.shadowCoord = Inputs(lifted).shadowCoord;
    half4 mask = CalculateShadowMask(inputData); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, 1, false); half3 soft = 0, shine = 0; bool thin = k.thin > 0.06;
    {
        Light light = GetMainLight(inputData, mask, ao, true, false); half far = 0; [branch] if (thin) { lifted.ws = k.ws + light.direction * 0.014; far = SampleMainLightRealtimeShadow(Inputs(lifted).shadowCoord, false); } SkinLamp(soft, shine, light, k, red, green, nv, far);
    }
    EVERY_LAMP( half far = 0; [branch] if (thin) far = SampleAdditionalLightRealtimeShadow(lightIndex, k.ws + light.direction * 0.014, light.direction); SkinLamp(soft, shine, light, k, red, green, nv, far); )
    s.ws = k.ws; half3 around = Calm(Around(s)); half dark = min(k.open, ao.indirectAmbientOcclusion); soft += around * GTAOMultiBounce(dark, k.albedo) * lerp(half3(1, 1, 1), half3(1.04, 0.99, 0.975), 1 - dark); soft += SampleSH(-k.plain) * Indoors(around, k.plain) * k.thin * half3(0.22, 0.04, 0.015);
    half rough = sqrt(k.rough1); half3 mirror = GlossyEnvironmentReflection(reflect(-k.v, k.n), k.ws, rough, 1, inputData.normalizedScreenSpaceUV, true) * Indoors(around, k.plain) * GetSpecularOcclusionFromAmbientOcclusion(nv, dark, k.rough1);
    shine += mirror * (Mirror(k.f0, rough, nv) * k.shine + k.fuzz * 0.5 * pow(1 - nv, 4));
#if defined(_ADDITIONAL_LIGHTS_VERTEX)
    soft += s.lamps;
#endif
    return Done(s, soft * k.albedo + shine);
}

// ---- eyes ----
/// Turns a direction from the space of triangle side a to that of side b. The eye's own space is a mirror image, hence the minus.
float3 Turn(float3 v, float3 ax, float3 ay, float3 bx, float3 by)
{
    float3 a = cross(ax, ay), b = -cross(bx, by); float la = max(length(a), 1e-20), lb = max(length(b), 1e-20), xx = dot(ax, ax), yy = dot(ay, ay), xy = dot(ax, ay), d = max(xx * yy - xy * xy, 1e-30), vx = dot(v, ax), vy = dot(v, ay);
    return normalize((bx * (vx * yy - vy * xy) + by * (vy * xx - vx * xy)) / d + b / lb * dot(v, a / la) * sqrt(lb / la));
}
/// An eyeball in its own measure: 1 = radius of the iris, z = where it looks. The mesh is only the window through which it is seen.
struct Ball { float3 v, sx, sy, qx, qy; float3 cornea; float2 iris; half clear, depth; };
Ball Look(Varyings i, half3 v, float size)
{
    Ball b; b.qx = ddx(i.f.xyz) * 1000; b.qy = ddy(i.f.xyz) * 1000; b.sx = ddx(i.os) * 1000; b.sy = ddy(i.os) * 1000; b.v = Turn(TransformWorldToObjectDir(v), b.sx, b.sy, b.qx, b.qy);
    float rim = sqrt(max(size * size - 1, 0.1)), bulge = 1.32, mid = rim - sqrt(bulge * bulge - 1), plane = rim - 0.2; float3 q = i.f.xyz; // the clear dome sits on the white like a watch glass; the iris lies a little behind its edge
    float3 o = q - float3(0, 0, mid); float t = dot(o, b.v), h = t * t - dot(o, o) + bulge * bulge; float3 p = q + b.v * (sqrt(max(h, 0)) - t); bool dome = h > 0 && p.z > rim - 0.02;
    float r = length(p.xy); b.clear = dome ? 1 - smoothstep(0.90, 1.04, r) : 0; float3 white = normalize(q), clear = normalize(p - float3(0, 0, mid)); b.cornea = normalize(lerp(white, clear, b.clear));
    float3 in1 = refract(-b.v, clear, 1 / 1.336); float down = dome ? max(0, (p.z - plane) / max(-in1.z, 0.15)) : 0; b.iris = lerp(q.xy, p.xy + in1.xy * down, dome ? 1 : 0); b.depth = down; return b;
}
void EyeLamp(inout half3 soft, inout half3 shine, Light light, Ball b, float3 n, float3 wet, half3 v, half iris, half open)
{
    float3 l = light.direction; half3 e = light.color * light.distanceAttenuation * lerp(0.12, 1, light.shadowAttenuation); float3 il = Turn(TransformWorldToObjectDir(l), b.sx, b.sy, b.qx, b.qy);
    // the dome gathers light on the far side of the iris; the white is soft inside like marble
    float3 in1 = refract(-il, normalize(float3(b.iris * 0.55, 1)), 1 / 1.336); half cup = saturate(dot(normalize(float3(-b.iris * 0.5, 1)), -in1)), lit = saturate(il.z * 1.6 + 0.25); half3 round = SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(dot(n, l) * 0.5 + 0.5, 0.75), 0).rgb;
    soft += e * lerp(round, (0.25 + 1.6 * cup * cup) * lit, iris) * lerp(open, 1, 0.35);
    half nv = saturate(dot(wet, v)) + 1e-3; shine += e * smoothstep(0.05, 0.45, open) * Glint(wet, l, v, nv, 0.012, 0.025);
}
half4 ShadeEye(Spot s, Varyings i, TEXTURE2D_PARAM(pic, sampler_pic))
{
    Ball b = Look(i, s.v, max(i.two.x, 1.2)); half open = saturate(i.f.w * 1.25); float r = length(b.iris); half iris = 1 - smoothstep(0.93, 1.03, r), lid = smoothstep(0.12, 0.85, i.two.w); float2 at = lerp(i.two.yz + 0.121 * b.iris, i.uv, smoothstep(1.15, 1.7, r)); half3 c = SAMPLE_TEXTURE2D_GRAD(pic, sampler_pic, at, 0.121 * ddx(i.f.xy), 0.121 * ddy(i.f.xy)).rgb; // not by the mesh's own places on the picture: a few of them are wrong and would notch the iris
    half3 white = c * half3(0.74, 0.68, 0.64) * lerp(1, half3(0.88, 0.62, 0.56), smoothstep(1.3, 2.3, abs(i.f.x) + abs(i.f.y) * 0.4)); // never pure white, reddish towards the corners
    half3 colour = c * (0.6 + 1.6 * Bright(c)) + c * c * 0.6; colour *= lerp(1, 0.28, smoothstep(0.76, 0.99, r)); // dark ring around the iris
    s.albedo = lerp(white * lerp(0.55, 1, smoothstep(0.98, 1.16, r)), colour, iris);
    float3 n = normalize(i.normal), wet = TransformObjectToWorldDir(Turn(b.cornea, b.qx, b.qy, b.sx, b.sy)); wet = dot(wet, s.v) < 0.02 ? n : wet; s.n = n; InputData inputData = Inputs(s); half4 mask = CalculateShadowMask(inputData); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, 1, false); half3 soft = 0, shine = 0;
    { Light light = GetMainLight(inputData, mask, ao, true, false); EyeLamp(soft, shine, light, b, n, wet, s.v, iris, open); }
    EVERY_LAMP( EyeLamp(soft, shine, light, b, n, wet, s.v, iris, open); )
    half3 around = Calm(Around(s)); half dark = lerp(0.22, 1, open) * lerp(ao.indirectAmbientOcclusion, 1, 0.4); half3 shade = half3(dark, dark * dark * 0.3 + dark * 0.7, dark * dark * 0.4 + dark * 0.6); soft += around * shade * lerp(1, 0.8, iris);
    soft *= lerp(half3(1, 1, 1), half3(0.36, 0.29, 0.28), lid); // the upper lid and its lashes throw a soft shadow
    half nv = saturate(dot(wet, s.v)) + 1e-3; float3 back = reflect(-s.v, wet); half gap = saturate(open * 1.7 - 0.35) * lerp(1, 0.45, saturate(back.y)); // upper lid and lashes cover part of the sky
    shine += GlossyEnvironmentReflection(back, s.ws, 0.12, 1, inputData.normalizedScreenSpaceUV, true) * Indoors(around, n) * gap * Mirror(0.03, 0.12, nv);
#if defined(_ADDITIONAL_LIGHTS_VERTEX)
    soft += s.lamps;
#endif
    return Done(s, soft * s.albedo + shine);
}

// ---- teeth and gums ----
half4 ShadeMouth(Spot s, half open)
{
    half deep = saturate(open * 3.4 - 0.04); InputData inputData = Inputs(s); half4 mask = CalculateShadowMask(inputData); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, 1, false); half3 soft = 0, shine = 0; half nv = saturate(dot(s.n, s.v)) + 1e-3; half3 albedo = s.albedo * half3(0.92, 0.84, 0.72);
    { Light light = GetMainLight(inputData, mask, ao, true, false); half3 e = light.color * light.distanceAttenuation * light.shadowAttenuation; soft += e * SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(dot(s.n, light.direction) * 0.5 + 0.5, 0.8), 0).rgb; shine += e * Glint(s.n, light.direction, s.v, nv, 0.05, 0.04); }
    EVERY_LAMP( half3 e = light.color * light.distanceAttenuation * light.shadowAttenuation; soft += e * SAMPLE_TEXTURE2D_LOD(_SkinScatter, sampler_LinearClamp, float2(dot(s.n, light.direction) * 0.5 + 0.5, 0.8), 0).rgb; shine += e * Glint(s.n, light.direction, s.v, nv, 0.05, 0.04); )
    half3 around = Around(s); soft += around * ao.indirectAmbientOcclusion; shine += GlossyEnvironmentReflection(reflect(-s.v, s.n), s.ws, 0.25, 1, inputData.normalizedScreenSpaceUV, true) * Indoors(around, s.n) * Mirror(0.04, 0.25, nv) * 0.5;
    return Done(s, (soft * albedo + shine) * deep * lerp(half3(1, 0.6, 0.52), 1, saturate(open * 3.6))); // red darkness further in
}

// ---- tight clothes ----
/// kind: 0 cotton, 1 silk, 2 shoes. sheen = light caught by the fibres at the outline.
void ClothLamp(inout half3 soft, inout half3 shine, Light light, Spot s, half3 sheen, half nv, half rough)
{
    float3 l = light.direction; half3 e = light.color * light.distanceAttenuation * light.shadowAttenuation; half nl = saturate(dot(s.n, l)); float3 h = SafeNormalize(l + s.v); soft += e * nl; shine += e * Glint(s.n, l, s.v, nv, rough, s.f0.g); shine += e * nl * sheen * D_CharlieNoPI(saturate(dot(s.n, h)), 0.5) * V_Ashikhmin(nl, nv);
}
half4 ShadeCloth(Spot s, half3 sheen)
{
    InputData inputData = Inputs(s); half4 mask = CalculateShadowMask(inputData); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, s.occlusion, false); half3 soft = 0, shine = 0; half nv = saturate(dot(s.n, s.v)) + 1e-3, pr = 1 - s.smooth, rough = max(pr * pr, 0.02);
    { Light light = GetMainLight(inputData, mask, ao, true, false); ClothLamp(soft, shine, light, s, sheen, nv, rough); }
    EVERY_LAMP( ClothLamp(soft, shine, light, s, sheen, nv, rough); )
    half3 around = Around(s); soft += around * GTAOMultiBounce(ao.indirectAmbientOcclusion, s.albedo); shine += around * sheen * pow(1 - nv, 3) * ao.indirectAmbientOcclusion;
    shine += GlossyEnvironmentReflection(reflect(-s.v, s.n), s.ws, pr, 1, inputData.normalizedScreenSpaceUV, true) * Indoors(around, s.n) * Mirror(s.f0, pr, nv) * GetSpecularOcclusionFromAmbientOcclusion(nv, ao.indirectAmbientOcclusion, rough);
#if defined(_ADDITIONAL_LIGHTS_VERTEX)
    soft += s.lamps;
#endif
    return Done(s, soft * s.albedo + shine);
}
#endif
