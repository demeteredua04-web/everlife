// Trunks, branches and the earth of flower beds in the realistic look. Pictures from Tools/nature: _BarkC grey (a quarter = exactly the chosen colour), _BarkN relief, roughness, openness.
Shader "Everlife/Bark"
{
    Properties { _BarkC ("Colour", 2D) = "grey" {} _BarkN ("Relief, roughness, openness", 2D) = "grey" {} _Tint0 ("Colour of the bark", Vector) = (0.12,0.09,0.06,1) _Own ("Picture has its own colour", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "AlwaysRenderMotionVectors"="true" }
        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile_instancing
        #include "Nature.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Tint0; float _Own; CBUFFER_END
        TEXTURE2D(_BarkC); TEXTURE2D(_BarkN);
        half3 BarkNormal (half4 r, half3 n, half4 t) { n = normalize(n); half3 x = normalize(t.xyz - n * dot(t.xyz, n)), y = -cross(n, x); half2 q = r.xy * 2 - 1; return normalize(n * sqrt(saturate(1 - dot(q, q))) + x * q.x + y * q.y); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex PlantVertex
            #pragma fragment frag
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #define _ADDITIONAL_LIGHTS 1
            #define _CLUSTER_LIGHT_LOOP 1
            #define _ADDITIONAL_LIGHT_SHADOWS 1
            #define _SHADOWS_SOFT_LOW 1
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #ifdef _SCREEN_SPACE_IRRADIANCE
                #define _SCREEN_SPACE_OCCLUSION 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NatureLight.hlsl"
            #include "Plant.hlsl"
            half4 frag (PlantOut i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
            #ifdef LOD_FADE_CROSSFADE
                FADE(i.cs.xy)
            #endif
                half4 a = SAMPLE_TEXTURE2D_BIAS(_BarkC, sampler_trilinear_repeat_aniso8, i.uv, -0.5), r = SAMPLE_TEXTURE2D_BIAS(_BarkN, sampler_trilinear_repeat_aniso8, i.uv, -0.5); half3 n = BarkNormal(r, i.n, i.t), v = GetWorldSpaceNormalizeViewDir(i.ws), col = lerp(a.rgb * 4 * _Tint0.rgb, a.rgb, _Own); half open = i.c.x * lerp(0.35, 1, r.a);
                return half4(Haze(LeafLight(col, 0, n, v, i.ws, i.cs, open, 0.35, 12), i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex PlantShadow
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #define PLANT_SHADOW
            #include "Plant.hlsl"
            half4 frag (PlantShade i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex PlantVertex
            #pragma fragment frag
            #include "Plant.hlsl"
            half frag (PlantOut i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex PlantVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include "Plant.hlsl"
            half4 frag (PlantOut i) : SV_Target
            {
            #ifdef LOD_FADE_CROSSFADE
                FADE(i.cs.xy)
            #endif
                return half4(BarkNormal(SAMPLE_TEXTURE2D(_BarkN, sampler_trilinear_repeat_aniso8, i.uv), i.n, i.t), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma vertex PlantMoved
            #pragma fragment frag
            #include "Plant.hlsl"
            float4 frag (PlantMove i) : SV_Target { return float4(Moved(i.now, i.old), 0, 0); }
            ENDHLSL
        }
        Pass // see Leaf.shader; must stay the last pass
        {
            Name "Card" Tags { "LightMode"="EverlifeCard" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Plant.hlsl"
            float4x4 _CardView; PlantOut vert (PlantIn i) { PlantOut o = (PlantOut)0; o.cs = mul(_CardView, float4(i.p, 1)); o.n = i.n; o.t = i.t; o.uv = i.uv; o.c = i.c; return o; }
            float4 _CardX, _CardZ; struct Two { half4 a : SV_Target0; half4 b : SV_Target1; };
            Two frag (PlantOut i) { half4 a = SAMPLE_TEXTURE2D(_BarkC, sampler_trilinear_repeat_aniso8, i.uv), r = SAMPLE_TEXTURE2D(_BarkN, sampler_trilinear_repeat_aniso8, i.uv); half3 n = BarkNormal(r, i.n, i.t); Two o; o.a = half4(a.rgb * 4 * _Tint0.rgb, 1); o.b = half4(half3(dot(n, _CardX.xyz), n.y, dot(n, _CardZ.xyz)) * 0.5 + 0.5, i.c.x * lerp(0.4, 1, r.a)); return o; }
            ENDHLSL
        }
    }
}
