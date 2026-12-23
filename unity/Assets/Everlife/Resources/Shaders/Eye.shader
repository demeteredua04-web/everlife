// Eyes: the picture of iris and white with a clear, wet layer on top. The iris is a shallow hollow in the mesh. Materials: Unity/SkinLook.cs, one per eye colour. Recipe of the browser look: People/SHADERS.md, 4.
Shader "Everlife/Eye"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Iris and white of both eyes", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0, 1)) = 0.84
        _CoatSmoothness ("Smoothness of the wet layer", Range(0, 1)) = 0.97
        [HideInInspector] _DepthUnits ("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Smoothness, _CoatSmoothness, _DepthUnits; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #include "SkinLit.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            #include_with_pragmas "SkinKeywords.hlsl"
            #ifdef _EVERLIFE_REAL
            #include "SkinReal.hlsl"
            #endif
            half4 frag (Varyings i) : SV_Target
            {
            #ifdef _EVERLIFE_REAL
                return ShadeEye(NewSpot(i, normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.ws)), i, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
            #endif
                Spot s = NewSpot(i, normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.ws)); s.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; s.smooth = _Smoothness; s.coatSmooth = _CoatSmoothness;
            #ifndef _LITE
                s.coat = 1;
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
            half4 frag (Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normal)), 0); }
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
