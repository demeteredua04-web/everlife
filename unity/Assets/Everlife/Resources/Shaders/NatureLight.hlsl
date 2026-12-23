// Light on leaves and blades: sun with shadows, light shining through, soft light from the sky and from ray tracing, lamps. Include after URP's Lighting.hlsl. NATURE_FAR: no shadows, lamps or ray traced light.
/// least: the sky's share that always arrives, for places outdoors; plants stand inside the simple shape that the ray tracing sees, which would leave them black.
half3 SoftLight (float2 px, half3 n, float2 uv, half least)
{
#if defined(_SCREEN_SPACE_IRRADIANCE) && !defined(NATURE_FAR)
    return max(SampleScreenSpaceGI(px, GetInvPreExposureMultiplier()), SampleSH(n) * least) * lerp(1, SampleAmbientOcclusion(uv), 0.7);
#else
    return SampleSH(n);
#endif
}
/// thin: how much light comes through. open: how much of the sky the place sees. gloss: strength of the waxy shine.
half3 LeafLight (half3 col, half thin, half3 n, half3 v, float3 ws, float4 cs, half open, half gloss, half shine, half least = 0.8)
{
#ifdef NATURE_FAR
    Light l = GetMainLight(); l.shadowAttenuation = smoothstep(0.30, 0.98, open);
#else
    Light l = GetMainLight(TransformWorldToShadowCoord(ws)); l.shadowAttenuation = lerp(l.shadowAttenuation, smoothstep(0.30, 0.98, open), GetMainLightShadowFade(ws)); // too far for real shadows: hidden places stay dark
#endif
    half3 sun = l.color * l.shadowAttenuation, through = col * half3(1.10, 1.12, 0.40) * thin; half d = dot(n, l.direction), look = saturate(dot(v, -l.direction)); half3 h = normalize(v + l.direction); half s = saturate(dot(n, h)), f = 0.04 + 0.96 * pow(1 - saturate(dot(v, h)), 5);
    half3 c = sun * (col * saturate(d * 0.86 + 0.14) + through * (saturate(0.25 - d * 0.75) * 0.75 + pow(look, 4) * 1.1)); c += sun * (gloss * f * (shine + 2) * 0.045 * pow(s, shine) * saturate(d * 2)); half3 soft = SoftLight(cs.xy, n, GetNormalizedScreenSpaceUV(cs), least) * half3(1.12, 1.0, 0.74); /* the leaves around keep the blue */ open = lerp(0.30, 1, open); c += soft * (col * 1.25 + through * 0.8) * open; /* light is thrown from leaf to leaf many times: shade under trees is green, never black */ c += soft * gloss * 0.012 * open;
#if defined(_ADDITIONAL_LIGHTS) && !defined(NATURE_FAR)
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs); uint count = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(count) Light a = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1)); half q = dot(n, a.direction); c += a.color * (a.distanceAttenuation * a.shadowAttenuation) * (col * saturate(q * 0.8 + 0.2) + through * saturate(-q) * 0.6); LIGHT_LOOP_END
#endif
    return c;
}
