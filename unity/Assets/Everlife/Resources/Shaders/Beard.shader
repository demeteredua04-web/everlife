// Beards (picture kind "haj") and, with _BROWS, eyebrows (kind "szor"). Colour = vertex colour (linear light); picture: R = brightness, G = alpha, as unpacked by Unity/HairLook.cs.
// Beards are cut out with alpha to coverage; brows are blended over the skin and write no depth (set by HairLook through the blend properties below). _LITE (phones): no bumps, no reflections, plain cut.
// _EVERLIFE_REAL: strands keep the colour of the hair (the original turns bright ones black), and the full beard ends in single hairs; those of _SkinStubble (Unity/SkinBeard.cs) lie on the skin below. aF.x = 1 marks the full beard (SkinFit.cs).
// Not carried over from the original: its very faint white cloth sheen (0.1 beards, 0.25 brows), which URP does not have.
Shader "Everlife/Beard"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Brightness R, alpha G", 2D) = "black" {}
        _BumpScale ("Bumps", Float) = 0.08
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _SpecularIntensity ("Highlight strength", Range(0, 1)) = 0.12
        _Darken ("Bright strands go dark", Range(0, 1)) = 1
        _Cutoff ("Cut", Range(0, 1)) = 0.24
        _ShadowCutoff ("Cut in shadows", Range(0, 1)) = 0.5
        _Lift ("Turned to the viewer (-1 = off)", Range(-1, 1)) = 0.22
        _DepthUnits ("Depth offset, 24 bit units", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _SrcBlendAlpha ("", Float) = 1
        [HideInInspector] _DstBlendAlpha ("", Float) = 1
        [HideInInspector] _ZWrite ("", Float) = 1
        [HideInInspector] _AlphaToMask ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Cull Off

        HLSLINCLUDE
        #pragma target 3.0
        #define _ALPHATEST_ON 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float _BumpScale, _Smoothness, _SpecularIntensity, _Darken, _Cutoff, _ShadowCutoff, _Lift, _DepthUnits; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #include "HairLit.hlsl"
        struct Point { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; float4 f : TEXCOORD3; };
        Varyings vert (Point p) { Attributes a = (Attributes)0; a.position = p.position; a.normal = p.normal; a.uv = p.uv; a.color = p.color; Varyings o = LitVertex(a, _DepthUnits); if (p.f.x > 0.5) o.color = -o.color - 0.001; return o; } // colour below 0 = full beard
        #ifdef _EVERLIFE_REAL
        TEXTURE2D(_SkinStubble); SAMPLER(sampler_SkinStubble);
        /// Opacity of the full beard: towards its border only single hairs are left. A blurred version of the picture tells how near the border is.
        float Thinned(float2 uv, float a)
        {
            float2 at = float2(-uv.x - uv.y, uv.x - uv.y) * 3.3; half4 h = 1 - SAMPLE_TEXTURE2D_BIAS(_SkinStubble, sampler_SkinStubble, at, -0.7); float full = smoothstep(0.42, 0.96, SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, 4.4).g); return min(a, full * 1.1 + (1 - h.x * h.y * h.z * h.w) * 0.6 - 0.25);
        }
        #endif
        /// Opacity for all passes that draw depth.
        float Shape(Varyings i) { float a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).g;
        #ifdef _EVERLIFE_REAL
            if (i.color.g < 0) a = Thinned(i.uv, a);
        #endif
            return a; }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha] ZWrite [_ZWrite] AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _EVERLIFE_REAL
            #pragma multi_compile_local_fragment _ _BROWS
            #pragma multi_compile_local_fragment _ _LITE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            float Height(float2 uv) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).r; }
            half4 frag (Varyings i) : SV_Target
            {
                float2 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rg; half3 c = abs(i.color), v = GetWorldSpaceNormalizeViewDir(i.ws); float3 n = normalize(i.normal); // not turned round on the back, as in the original
            #ifdef _BROWS
                clip(t.g - _Cutoff); half alpha = t.g; float g = max(pow(max(t.r, 1e-5) / 0.588, 1.1), 0.55); const bool transparent = true;
            #elif defined(_EVERLIFE_REAL)
                half alpha = Cut(Shape(i), _Cutoff); const bool transparent = false; half l = dot(c, half3(0.2126, 0.7152, 0.0722)); c = lerp(l.xxx, c, 0.72); float g = lerp(0.34, 1.45, smoothstep(0.12, 0.95, t.r));
                n = BumpNormal(i.ws, n, float2(Height(i.uv + ddx(i.uv)) - t.r, Height(i.uv + ddy(i.uv)) - t.r) * 0.3); return Shade(i, Lift(n, v, _Lift), v, c * g, 0.55, 0.36, alpha, transparent);
            #else
                half alpha = Cut(t.g, _Cutoff); float g = pow(max(t.r, 1e-5) / 0.588, 0.55); c *= 1 - _Darken * smoothstep(0.55, 0.78, t.r); const bool transparent = false;
            #endif
            #ifndef _LITE
                n = BumpNormal(i.ws, n, float2(Height(i.uv + ddx(i.uv)) - t.r, Height(i.uv + ddy(i.uv)) - t.r) * _BumpScale);
            #endif
                return Shade(i, Lift(n, v, _Lift), v, c * min(g, 3) + 0.012 * g, _SpecularIntensity, _Smoothness, alpha, transparent);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 frag (Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).g - _ShadowCutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _EVERLIFE_REAL
            float frag (Varyings i) : SV_Target { clip(Shape(i) - _Cutoff); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _EVERLIFE_REAL
            half4 frag (Varyings i) : SV_Target { clip(Shape(i) - _Cutoff); return half4(PackNormalWSToTexture(normalize(i.normal)), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
