// What a pixel of skin looks like: browser look and realistic look. Used by both halves of Skin.shader, in the forward pass.
#ifdef _EVERLIFE_REAL
#include "SkinReal.hlsl"
float Painted(float2 uv) { return dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb, float3(0.4, 0.4, 0.2)); }
TEXTURE2D(_SkinStubble);
/// Part of the skin that short hairs cover; one more layer of hairs for each quarter of thickness.
half Hairs(float2 at, float2 dx, float2 dy, half thick) { half4 c = 1 - SAMPLE_TEXTURE2D_GRAD(_SkinStubble, sampler_SkinRelief, at, dx, dy) * saturate(thick * 4 - half4(0, 1, 2, 3)); return 1 - c.x * c.y * c.z * c.w; }
half4 RealSkin(Varyings i, half3 t, half grow, half3 v, float3 plain)
{
    // one unit of the picture is about 1.1 m of skin; a tile of the relief is 4 cm, the second, turned one 9 cm
    float2 big = i.uv * 27.5, wide = float2(i.uv.x * 0.8 - i.uv.y * 0.6, i.uv.x * 0.6 + i.uv.y * 0.8) * 12.2, px = _BaseMap_TexelSize.xy * 1.5; half4 fine = SAMPLE_TEXTURE2D(_SkinRelief, sampler_SkinRelief, big), slow = SAMPLE_TEXTURE2D(_SkinRelief, sampler_SkinRelief, wide); half lips = i.two.x, wet = max(i.two.y, 0), pores = i.two.z * (1 - lips) * (1 - wet);
    float2 own = float2(Painted(i.uv + float2(px.x, 0)) - Painted(i.uv - float2(px.x, 0)), Painted(i.uv + float2(0, px.y)) - Painted(i.uv - float2(0, px.y))) / (2 * px); // the painted picture as height
    float2 dh = Slope(fine.rg - 0.5, big, 394 * 0.00006 * pores) + Slope(slow.rg - 0.5, wide, 394 * 0.00009 * (0.3 + 0.7 * pores)) + float2(dot(own, ddx(i.uv)), dot(own, ddy(i.uv))) * lerp(0.0016, 0.0035, lips);
    // short beard (grow comes from Unity/SkinBeard.cs) and the hairs on the skin of the head
    half hair = 0, shade = 0, patchy = SAMPLE_TEXTURE2D(_SkinRelief, sampler_SkinRelief, i.uv * 95).a, across = i.two.y < 0 ? -2.4 * i.two.y - 1.2 : -2; half3 look = _Stubble.rgb; float tiles = _Stubble.w;
    half head = _ScalpMore.x * saturate(across + _ScalpMore.y + (slow.a - 0.5) * 1.1 + (patchy - 0.5) * 0.9); if (head > grow) { grow = head; look = _Scalp.rgb; tiles = _Scalp.w; }
    UNITY_BRANCH if (_Stubble.w + _Scalp.w > 0.5)
    {
        half thick = saturate(grow * (0.55 + 0.9 * slow.a) + (patchy - 0.5) * 1.5 * grow * (1.35 - grow)); float2 at = i.uv * tiles, dx = ddx(i.uv) * tiles, dy = ddy(i.uv) * tiles; hair = Hairs(at, dx * 0.6, dy * 0.6, thick); shade = max(Hairs(at - float2(0.012, 0.006), dx * 0.6, dy * 0.6, thick) - hair, 0);
        dh += float2(ddx(hair), ddy(hair)) * 0.00011 * saturate(2 - 360 * (length(dx) + length(dy)));
    }
    // the photograph under the paint shows a shaved head: take the colour of the forehead instead
    t = lerp(t, SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, float2(0.795, 0.4828), 6).rgb * lerp(0.92, 1.06, slow.a), 0.85 * saturate(across + 0.6));
    // lips: soft border, fine lines from inside to outside
    float2 la = float2(i.uv.y * 66, i.uv.x * 17); half4 line4 = SAMPLE_TEXTURE2D(_ClothFolds, sampler_ClothFolds, la); t = lerp(t, SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 3.5).rgb, 3 * lips * (1 - lips)); t *= lerp(1, lerp(1.06, 0.80, line4.b), lips * 0.85); dh += Slope(0.5 - line4.rg, la, 43 * 0.00020 * lips);
    Flesh k; k.ws = i.ws; k.plain = plain; k.n = Relief(i.ws, plain, dh, 1); k.v = v; half holes = lerp(1, fine.b, pores), oil = saturate(i.f.z + (slow.a - 0.5) * 0.35);
    half red = smoothstep(0.12, 0.6, t.r / max(t.g, 0.02) - 1) * (1 - lips); t = lerp(t, lerp(Bright(t).xxx, t, 0.45) * 1.04, 0.7 * red); // the picture has reddish shadows painted around the eyes; here the light makes its own
    half3 tint = lerp(half3(1, 1, 1), lerp(half3(0.985, 1.01, 1.02), half3(1.02, 0.965, 0.95), slow.a), 0.8 * (1 - lips)); // skin is never one even colour
    k.albedo = min(_Tone.rgb * t * tint * lerp(0.88, 1, holes), 0.92); k.albedo *= lerp(half3(1, 1, 1), half3(0.90, 0.885, 0.89), saturate(grow * 1.5)) * (1 - 0.42 * shade); k.albedo = lerp(lerp(k.albedo, look * 0.7, 0.4 * grow * grow), look * lerp(0.7, 1.35, slow.a), hair * 0.88);
    k.curve = sqrt(saturate(i.f.x * 1.7 / 150)); k.thin = i.f.y; k.open = i.f.w; k.f0 = lerp(0.028, 0.034, lips);
    half rough = lerp(lerp(0.54, 0.37, oil), lerp(0.27, 0.40, line4.b), lips); rough = lerp(rough, 0.24, wet) + (1 - holes) * 0.12; k.rough1 = rough * rough; rough = min(rough * 1.45, 0.95); k.rough2 = rough * rough; k.shine = holes * lerp(1.1, 1.6, max(oil, lips)); k.fuzz = 0.10 * (1 - lips) * (1 - wet); k.shine *= 1 - 0.55 * hair; k.thin *= 1 - grow;
    return ShadeSkin(NewSpot(i, plain, v), k);
}
#endif
float Height(float2 uv) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).r; }
half4 SkinPixel(Varyings i) : SV_Target
{
    half4 pic = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half3 t = pic.rgb, v = GetWorldSpaceNormalizeViewDir(i.ws); float3 plain = normalize(i.normal), n = plain;
#ifdef _EVERLIFE_REAL
    return RealSkin(i, t, 1 - pic.a, v, plain);
#endif
#ifndef _LITE
    n = BumpNormal(i.ws, n, float2(Height(i.uv + ddx(i.uv)) - t.r, Height(i.uv + ddy(i.uv)) - t.r) * _BumpScale, 1);
#endif
    Spot s = NewSpot(i, n, v); s.albedo = _Tone.rgb * t; s.f0 = 0.04 * _SpecularIntensity; s.smooth = _Smoothness;
    s.emission = s.albedo * half3(0.16, 0.06, 0.035) * (0.25 + pow(saturate(1 - abs(dot(v, plain))), 2.2)); // warm light through the edges
    return Shade(s);
}
