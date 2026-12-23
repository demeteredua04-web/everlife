// Ready-made clothes, shoes and simple tight clothes: a grey picture times the vertex colour (linear light). Picture: R = brightness, G = opacity, both plain numbers. Materials: Unity/SkinLook.cs. Recipe of the browser look: People/SHADERS.md, 5.
// _CUT: the edge is trimmed along the vertex number aCut and gets a hem. _HOLES: the picture has an opacity.
Shader "Everlife/Tight"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Brightness R, opacity G", 2D) = "white" {}
        _BumpScale ("Bumps", Float) = 0.9
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _Picture ("Has a picture", Float) = 1
        _Kind ("0 cloth, 1 silk, 2 shoe", Float) = 0
        _Plain ("Pattern blurred away", Float) = 0
        [HideInInspector] _DepthUnits ("", Float) = 0
        [HideInInspector] _AlphaToMask ("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Cull Off

        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_local_fragment _ _CUT
        #pragma multi_compile_local_fragment _ _HOLES
        #if defined(_CUT) || defined(_HOLES)
        #define _ALPHATEST_ON 1
        #endif
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_TexelSize; float _BumpScale, _Smoothness, _Picture, _Plain, _Kind, _DepthUnits; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #include "SkinLit.hlsl"
        #ifdef _ALPHATEST_ON
        /// Cuts the shape out. With MSAA the edge is spread over one pixel and becomes coverage (three.js alphaToCoverage); without it this is a plain cut. Returns the alpha to write.
        half Cut(float a, float cutoff)
        {
        #ifndef _LITE
            float w = max(fwidth(a), 1e-5); if (IsAlphaToMaskAvailable()) { a = smoothstep(cutoff, cutoff + w, a); if (a <= 0) discard; return a; }
        #endif
            clip(a - cutoff); return 1;
        }
        #endif
        /// What is cut away in the simple passes.
        void Trim(float2 uv, float cut)
        {
        #ifdef _CUT
            clip(cut);
        #endif
        #ifdef _HOLES
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).g - 0.5);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            #include_with_pragmas "SkinKeywords.hlsl"
            #ifdef _EVERLIFE_REAL
            #include "SkinReal.hlsl"
            #endif
            float Height(float2 uv) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).r; }
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float face = IS_FRONT_VFACE(side, 1.0, -1.0); float3 n = normalize(i.normal) * face; half3 c = i.color; half alpha = 1; float2 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rg;
            #ifdef _HOLES
                alpha = Cut(t.g, 0.5);
            #endif
            #ifdef _CUT
                #ifndef _LITE
                float edge = max(fwidth(i.cut.x), 1e-6); if (IsAlphaToMaskAvailable()) { alpha *= saturate(i.cut.x / edge + 0.5); clip(alpha - 0.001); } else
                #endif
                clip(i.cut.x);
            #endif
                [branch] if (_Picture > 0.5)
                {
                    float bright = _Plain > 0.5 ? lerp(0.784, SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 6).r, 0.35) : t.r; c *= min(pow(max(bright, 1e-5) / 0.784, 2.2), 3);
                }
            #ifdef _EVERLIFE_REAL
                float shoe = _Kind > 1.5 ? 1 : 0; float2 crease = float2(i.f.x * 5.5, i.f.y * 2.1); half4 folds = SAMPLE_TEXTURE2D(_ClothFolds, sampler_ClothFolds, crease); float2 knit = float2(i.f.x * 70, i.f.y * 95); half near = i.f.z * i.f.z, pull = lerp(0.12, 0.6, near) * i.f.w * (1 - shoe);
                float2 dh = Slope(folds.rg - 0.5, crease, 43 * 0.0045 * pull) + Slope(SAMPLE_TEXTURE2D(_SkinRelief, sampler_SkinRelief, knit).rg - 0.5, knit, 394 * 0.00003 * i.f.w * (1 - shoe)), right = ddx(i.uv), up = ddy(i.uv); dh += _BumpScale > 0 ? float2(Height(i.uv + right) - t.r, Height(i.uv + up) - t.r) * 0.0011 : 0; n = Relief(i.ws, n, dh, face); half worn = lerp(1, 0.78 + 0.36 * folds.b, pull);
            #elif !defined(_LITE)
                if (_BumpScale > 0) n = BumpNormal(i.ws, n, float2(Height(i.uv + ddx(i.uv)) - t.r, Height(i.uv + ddy(i.uv)) - t.r) * _BumpScale, face);
            #endif
            #ifdef _CUT
                if (i.cut.x < 0.0011) c = i.cut.yzw; // the hem
            #endif
                Spot s = NewSpot(i, n, GetWorldSpaceNormalizeViewDir(i.ws)); s.albedo = c; s.smooth = _Smoothness; s.alpha = alpha;
            #ifdef _EVERLIFE_REAL
                s.albedo = min(s.albedo * worn, 0.85); s.occlusion = worn; s.f0 = shoe > 0 ? 0.045 : _Kind > 0.5 ? 0.06 : 0.03; s.smooth = shoe > 0 ? 0.5 : _Kind > 0.5 ? 0.64 : 0.18; return ShadeCloth(s, (1 - shoe) * lerp(half3(0.3, 0.3, 0.3), sqrt(s.albedo), 0.6) * (_Kind > 0.5 ? 0.25 : 0.55));
            #endif
                return Shade(s);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 frag (Varyings i) : SV_Target { Trim(i.uv, i.cut.x); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            float frag (Varyings i) : SV_Target { Trim(i.uv, i.cut.x); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 frag (Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target { Trim(i.uv, i.cut.x); return half4(PackNormalWSToTexture(normalize(i.normal) * IS_FRONT_VFACE(side, 1.0, -1.0)), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma vertex MovedVertex
            #pragma fragment frag
            float4 frag (Moved i) : SV_Target { Trim(i.uv, i.cut.x); return Motion(i); }
            ENDHLSL
        }
    }
    Fallback Off
}
