// Skin of people. The picture is painted for each person (People/Skin.cs); the material holds the skin colour in linear light, which may be above 1. Materials: Unity/SkinLook.cs. Recipe of the browser look: People/SHADERS.md, 3.
// _LITE (phones): no bumps, no reflections. _EVERLIFE_REAL: SkinReal.hlsl. The first half (LOD 500) also rounds the outline of the head; SkinLook sets Shader.maximumLOD so that phones do not use it.
Shader "Everlife/Skin"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Painted skin", 2D) = "grey" {}
        _Tone ("Skin colour, linear", Vector) = (1, 1, 1, 0)
        _Stubble ("Beard: colour, linear; tiles, 0 = none", Vector) = (0, 0, 0, 0)
        _Scalp ("Hairs on the head: colour, linear; tiles, 0 = none", Vector) = (0, 0, 0, 0)
        _ScalpMore ("Their thickness, hairline lower", Vector) = (0, 0, 0, 0)
        _BumpScale ("Bumps", Float) = 0.55
        _Smoothness ("Smoothness", Range(0, 1)) = 0.44
        _SpecularIntensity ("Highlight strength", Range(0, 1)) = 0.55
        [HideInInspector] _DepthUnits ("", Float) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial) float4 _Tone, _Stubble, _Scalp, _ScalpMore, _BaseMap_TexelSize; float _BumpScale, _Smoothness, _SpecularIntensity, _DepthUnits; CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    #include "SkinLit.hlsl"
    ENDHLSL

    SubShader // strong graphics cards: rounded outline
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" } LOD 500

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex Through
            #include_with_pragmas "SkinRound.hlsl"
            #pragma fragment SkinPixel
            #include_with_pragmas "SkinKeywords.hlsl"
            #include "SkinSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex Through
            #define ROUND_SHADOW
            #include_with_pragmas "SkinRound.hlsl"
            #pragma fragment frag
            #pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex Through
            #include_with_pragmas "SkinRound.hlsl"
            #pragma fragment frag
            float frag (Varyings i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex Through
            #include_with_pragmas "SkinRound.hlsl"
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 frag (Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normal)), 0); } // smoothness 0: no mirror images on skin
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex Through
            #define ROUND_MOVED
            #include_with_pragmas "SkinRound.hlsl"
            #pragma fragment frag
            float4 frag (Moved i) : SV_Target { return Motion(i); }
            ENDHLSL
        }
    }
    SubShader // everything else
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" } LOD 200

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitVertex
            #pragma fragment SkinPixel
            #include_with_pragmas "SkinKeywords.hlsl"
            #include "SkinSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitVertex
            #pragma fragment frag
            float frag (Varyings i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 frag (Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normal)), 0); } // smoothness 0: no mirror images on skin
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MovedVertex
            #pragma fragment frag
            float4 frag (Moved i) : SV_Target { return Motion(i); }
            ENDHLSL
        }
    }
    Fallback Off
}
