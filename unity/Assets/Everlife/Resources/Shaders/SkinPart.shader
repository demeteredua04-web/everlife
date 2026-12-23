// Small things on a face: teeth and gums (a picture), lashes (one colour, two sided), glasses (picture, see-through, two sided). Materials: Unity/SkinLook.cs sets the numbers. Recipe: People/SHADERS.md, 4.
Shader "Everlife/SkinPart"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.68
        _Metallic ("Metal", Range(0, 1)) = 0
        _Cutoff ("Cut", Range(0, 1)) = 0
        _Mouth ("Inside the mouth", Float) = 0
        [HideInInspector] _DepthUnits ("", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _DstBlendAlpha ("", Float) = 0
        [HideInInspector] _Cull ("", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) half4 _BaseColor; float _Smoothness, _Metallic, _Cutoff, _Mouth, _DepthUnits; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #include "SkinLit.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend [_SrcBlend] [_DstBlend], One [_DstBlendAlpha]
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            #include_with_pragmas "SkinKeywords.hlsl"
            #ifdef _EVERLIFE_REAL
            #include "SkinReal.hlsl"
            #endif
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; clip(t.a - _Cutoff); Spot s = NewSpot(i, normalize(i.normal) * IS_FRONT_VFACE(side, 1.0, -1.0), GetWorldSpaceNormalizeViewDir(i.ws));
                s.albedo = t.rgb * (1 - _Metallic); s.f0 = lerp(0.04, t.rgb, _Metallic); s.smooth = _Smoothness; s.transparent = _Cutoff > 0; s.alpha = s.transparent ? t.a * lerp(0.6, 1, t.a) : 1; // the browser mixes glass with display values, here it is light: a pale lens must be thinner
            #ifdef _EVERLIFE_REAL
                if (_Mouth > 0.5) return ShadeMouth(s, i.f.x);
                if (s.transparent) { half rim = smoothstep(0.7, 0.95, t.a), edge = pow(1 - saturate(abs(dot(s.n, s.v))), 3); s.albedo = lerp(s.albedo.ggg * 0.6, s.albedo, rim); s.alpha = lerp(t.a * 0.22 + edge * 0.35, 1, rim); s.smooth = lerp(0.95, s.smooth, rim); } // clear, colourless lenses that shine at the edge
            #endif
                return Shade(s);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            float frag (Varyings i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normal) * IS_FRONT_VFACE(side, 1.0, -1.0)), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma vertex MovedVertex
            #pragma fragment frag
            float4 frag (Moved i) : SV_Target { return Motion(i); }
            ENDHLSL
        }
    }
    Fallback Off
}
