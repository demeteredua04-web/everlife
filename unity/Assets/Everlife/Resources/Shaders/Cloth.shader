// Sewn clothes, headwear and trims of cloth: 15 fabrics and 12 patterns, calculated for every pixel (recipe: People/SHADERS-clothes.md). Colour = vertex colour (linear light). Materials: Unity/ClothLook.cs, which fills in all numbers.
// Fabric and pattern are numbers in the material, not keywords: a branch on a constant is almost free, 180 shader versions would not be.
// _LITE (phones): pattern, cut and seams stay; no relief, sheen, reflections or mottling, highlights only on smooth fabrics.
Shader "Everlife/Cloth"
{
    Properties
    {
        _Pattern ("Pattern (place in Fabrics.PatternIds)", Float) = 0
        _Weave ("Weave: 0 none, 1 ribbed, 2 knitted, 3 cables, 4 denim", Float) = 0
        _Noise1 ("Relief: frequency around, along, height, fades at", Vector) = (900, 900, 0.00005, 0.0022)
        _Noise2 ("Relief: second frequency, height", Vector) = (0, 0, 0, 0)
        _Mottle ("Mottling: frequency, least, range", Vector) = (0, 1, 0, 0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _Sheen ("Sheen", Range(0, 1)) = 0
        _SeamColour ("Edge in the seam colour", Float) = 0
        _Ribbed ("Ribbed edges", Float) = 0
        _Lace ("Lace", Float) = 0
        _Cover ("Sheer: opacity seen straight on (0 = not sheer)", Range(0, 1)) = 0
        _DepthUnits ("Depth offset, 24 bit units", Float) = 0
        _Folds ("Strength of the folds", Float) = 1
        _FoldSoft ("Softness of the folds: 0 thin cloth, 3 thick wool", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _DstBlendAlpha ("", Float) = 1
        [HideInInspector] _ZWrite ("", Float) = 1
        [HideInInspector] _AlphaToMask ("", Float) = 1
        [HideInInspector] _Cull ("", Float) = 0
    }
    SubShader // realistic look: rounded outline and folds; ClothLook sets Shader.maximumLOD so that nothing else uses it
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" } LOD 500
        Cull [_Cull] ZWrite [_ZWrite]

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask [_AlphaToMask] Blend [_SrcBlend] [_DstBlend], One [_DstBlendAlpha]
            HLSLPROGRAM
            #pragma target 4.6
            #define _ALPHATEST_ON 1
            #define CLOTH_FOLDS 1
            #include "ClothParts.hlsl"
            #pragma vertex Through
            #pragma fragment frag
            #include_with_pragmas "ClothKeywords.hlsl"
            #include "ClothSurface.hlsl"
            #include_with_pragmas "ClothRound.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.6
            #define _ALPHATEST_ON 1
            #define CLOTH_FOLDS 1
            #include "ClothParts.hlsl"
            #pragma vertex Through
            #define ROUND_SHADOW
            #pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include_with_pragmas "ClothRound.hlsl"
            #pragma fragment frag
            half4 frag (Bare i) : SV_Target { ClothCut(i.f, i.cut.x); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.6
            #define _ALPHATEST_ON 1
            #define CLOTH_FOLDS 1
            #include "ClothParts.hlsl"
            #pragma vertex Through
            #define ROUND_BARE
            #include_with_pragmas "ClothRound.hlsl"
            #pragma fragment frag
            float frag (Bare i) : SV_Target { ClothCut(i.f, i.cut.x); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } 
            HLSLPROGRAM
            #pragma target 4.6
            #define _ALPHATEST_ON 1
            #define CLOTH_FOLDS 1
            #include "ClothParts.hlsl"
            #pragma vertex Through
            #define ROUND_BARE
            #include_with_pragmas "ClothRound.hlsl"
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            half4 frag (Bare i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target 
            {
                ClothCut(i.f, i.cut.x);
            #ifdef _WRITE_SMOOTHNESS
                const half shine = _Smoothness; // screen space reflections want to know
            #else
                const half shine = 0;
            #endif
                return half4(PackNormalWSToTexture(normalize(i.cut.yzw) * IS_FRONT_VFACE(side, 1.0, -1.0)), shine);
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma target 4.6
            #define _ALPHATEST_ON 1
            #define CLOTH_FOLDS 1
            #include "ClothParts.hlsl"
            #pragma vertex Through
            #include "ClothMotion.hlsl"
            #define ROUND_MOVED
            #include_with_pragmas "ClothRound.hlsl"
            #pragma fragment frag
            float4 frag (Moved i) : SV_Target { ClothCut(i.f, i.cut); return Motion(i); }
            ENDHLSL
        }
    }
    SubShader // everything else
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" } LOD 200
        Cull [_Cull] ZWrite [_ZWrite]

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask [_AlphaToMask] Blend [_SrcBlend] [_DstBlend], One [_DstBlendAlpha]
            HLSLPROGRAM
            #pragma target 3.5
            #define _ALPHATEST_ON 1
            #include "ClothParts.hlsl"
            #pragma vertex LitVertex
            #pragma fragment frag
            #pragma multi_compile_local_fragment _ _LITE
            #include_with_pragmas "ClothKeywords.hlsl"
            #include "ClothSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #define _ALPHATEST_ON 1
            #include "ClothParts.hlsl"
            #pragma vertex ShadowVertex
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 frag (Bare i) : SV_Target { ClothCut(i.f, i.cut.x); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #define _ALPHATEST_ON 1
            #include "ClothParts.hlsl"
            #pragma vertex BareVertex
            #pragma fragment frag
            float frag (Bare i) : SV_Target { ClothCut(i.f, i.cut.x); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #define _ALPHATEST_ON 1
            #include "ClothParts.hlsl"
            #pragma vertex BareVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            half4 frag (Bare i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target 
            {
                ClothCut(i.f, i.cut.x);
            #ifdef _WRITE_SMOOTHNESS
                const half shine = _Smoothness; // screen space reflections want to know
            #else
                const half shine = 0;
            #endif
                return half4(PackNormalWSToTexture(normalize(i.cut.yzw) * IS_FRONT_VFACE(side, 1.0, -1.0)), shine);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
