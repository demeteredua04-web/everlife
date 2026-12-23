// All scalp hair and moustaches: one material for everybody (recipe: People/SHADERS-hair.md). Colour = vertex colour (linear light) x picture; the picture's alpha is the shape of the hairs.
// Also used for the priest's stole, because URP's own Lit shader ignores vertex colours. Materials and pictures: Unity/HairLook.cs.
// _LITE (phones): no hair directions, no reflections, plain cut at the edges. _EVERLIFE_REAL (strong PCs): HairReal.hlsl; everything else here stays as the browser has it.
Shader "Everlife/Hair"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [MainTexture] [NoScaleOffset] _BaseMap ("Hairs, shape in alpha", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Direction of the hairs, plain RGB", 2D) = "bump" {}
        _BumpScale ("Strength of the direction", Float) = 0.16
        _Smoothness ("Smoothness", Range(0, 1)) = 0.42
        _SpecularIntensity ("Highlight strength", Range(0, 1)) = 1
        _Cutoff ("Cut", Range(0, 1)) = 0.3
        _ShadowCutoff ("Cut in shadows", Range(0, 1)) = 0.5
        _Lift ("Turned to the viewer (-1 = off)", Range(-1, 1)) = 0.42
        _DepthUnits ("Depth offset, 24 bit units", Float) = 0
        _Hairs ("Realistic look: made of single hairs (0 = cloth)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Cull Off ZWrite On

        HLSLINCLUDE
        #pragma target 3.0
        #define _ALPHATEST_ON 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _BaseColor; float _BumpScale, _Smoothness, _SpecularIntensity, _Cutoff, _ShadowCutoff, _Lift, _DepthUnits, _Hairs; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        #include "HairLit.hlsl"
        #ifndef _EVERLIFE_REAL
        Varyings vert (Attributes a) { return LitVertex(a, _DepthUnits); }
        #endif
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask On Blend One Zero, One One // colour as it is; alpha adds up, for pictures of people with a clear background
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
        #ifdef _EVERLIFE_REAL
            #include "HairReal.hlsl"
            HairV vert (HairIn a) { return HairVertex(a); }
            half4 frag (HairV i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                if (_Hairs > 0.5) return ShadeHair(i); Varyings o = (Varyings)0; o.cs = i.cs; o.ws = i.ws; o.color = i.color; return Shade(o, normalize(i.n) * IS_FRONT_VFACE(side, 1.0, -1.0), GetWorldSpaceNormalizeViewDir(i.ws), i.color * _BaseColor.rgb, _SpecularIntensity, _Smoothness, 1, false); // the stole
            }
        #else
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half alpha = Cut(t.a, _Cutoff); float face = IS_FRONT_VFACE(side, 1.0, -1.0); half3 v = GetWorldSpaceNormalizeViewDir(i.ws); float3 n = normalize(i.normal) * face;
            #ifndef _LITE
                float3 m = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv).xyz * 2 - 1; m.xy *= _BumpScale; n = MapNormal(i.ws, i.uv, n, m, face);
            #endif
                return Shade(i, Lift(n, v, _Lift), v, t.rgb * i.color * _BaseColor.rgb, _SpecularIntensity, _Smoothness, alpha, false);
            }
        #endif
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
        #ifdef _EVERLIFE_REAL
            #include "HairReal.hlsl"
            HairV vertShadow (HairIn a) { return HairShadowVertex(a); }
            half4 frag (HairV i) : SV_Target { if (_Hairs > 0.5) clip(HairPicture(i).a - lerp(0.1, 0.9, InterleavedGradientNoise(i.cs.xy, 0))); return 0; } // thin hair throws a thin shadow
        #else
            Varyings vertShadow (Attributes a) { return ShadowVertex(a); }
            half4 frag (Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _ShadowCutoff); return 0; }
        #endif
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
        #ifdef _EVERLIFE_REAL
            #include "HairReal.hlsl"
            HairV vert (HairIn a) { return HairVertex(a); }
            float frag (HairV i) : SV_Target { if (_Hairs > 0.5) clip(HairPicture(i).a - 0.42); return i.cs.z; }
        #else
            float frag (Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return i.cs.z; }
        #endif
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
        #ifdef _EVERLIFE_REAL
            #include "HairReal.hlsl"
            HairV vert (HairIn a) { return HairVertex(a); }
            half4 frag (HairV i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target { if (_Hairs > 0.5) clip(HairPicture(i).a - 0.42); return half4(PackNormalWSToTexture(normalize(i.n) * (_Hairs > 0.5 ? 1.0 : IS_FRONT_VFACE(side, 1.0, -1.0))), 0); }
        #else
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return half4(PackNormalWSToTexture(normalize(i.normal) * IS_FRONT_VFACE(side, 1.0, -1.0)), 0); }
        #endif
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG // only TAA asks for it, which only the realistic look has
            HLSLPROGRAM
            #define EVERLIFE_HAIR_MOVES
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
        #ifdef _EVERLIFE_REAL
            #include "HairReal.hlsl"
            HairV vert (HairIn a) { return HairVertex(a); }
            float4 frag (HairV i) : SV_Target { if (_Hairs > 0.5) clip(HairPicture(i).a - 0.42); return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.before), 0, 0); }
        #else
            float4 frag (Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
        #endif
            ENDHLSL
        }
    }
    Fallback Off
}
