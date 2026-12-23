// Leaves, needles, blossoms and fruit of the realistic look: pictures from one sheet (Resources/Nature/leaves), cut out, with light shining through and wind. Meshes: Nature/PlantMesh.cs.
// Grey picture = takes the colour the player chose (a quarter = exactly that colour); a picture with a colour of its own keeps it.
Shader "Everlife/Leaf"
{
    Properties { _LeafC ("Sheet: colour, shape", 2D) = "white" {} _LeafN ("Sheet: relief, thinness, openness", 2D) = "grey" {} _Tint0 ("Leaves", Vector) = (0.06,0.11,0.03,1) _Tint1 ("First blossom", Vector) = (0.5,0.1,0.1,1) _Tint2 ("Second blossom", Vector) = (0.6,0.4,0.05,1) _Gloss ("Shine", Float) = 1 _Least ("Sky light that always arrives", Float) = 0.8 _Grow ("Grows with distance", Float) = 0.22 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "AlwaysRenderMotionVectors"="true" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile_instancing
        #include "Nature.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Tint0, _Tint1, _Tint2; float _Gloss, _Least, _Grow; CBUFFER_END
        TEXTURE2D(_LeafC); TEXTURE2D(_LeafN);
        /// A card of the crown seen from its edge fades away, so that nobody sees that it is flat.
        float Edge (float3 ws, half4 t, half kind) { if (t.w < 0 || kind > 0.17) return 1; float3 g = normalize(cross(ddx(ws), ddy(ws))); return smoothstep(0.10, 0.42, abs(dot(g, normalize(_WorldSpaceCameraPos - ws)))); }
        half3 LeafNormal (half4 r, half3 n, half4 t, bool front) { n = normalize(n); if (t.w < 0 && !front) n = -n; half3 x = normalize(t.xyz - n * dot(t.xyz, n)), y = -cross(n, x); half2 q = (r.xy * 2 - 1) * 1.5; if (t.w > 0 && !front) q = -q * 0.5; return normalize(n * 0.9 + x * q.x + y * q.y); }
        half3 LeafColour (half3 a, half4 c, float3 root)
        {
            half hi = max(a.r, max(a.g, a.b)), lo = min(a.r, min(a.g, a.b)), own = max(max(smoothstep(0.10, 0.22, (hi - lo) / max(hi, 0.01)), smoothstep(0.42, 0.52, lo)), step(0.95, c.w)); // bright white petals keep their colour too
            half3 tint = c.w < 0.17 ? _Tint0.rgb : c.w < 0.5 ? _Tint1.rgb : _Tint2.rgb; half r = c.y, one = Rnd(root.xz * 1.7);
            half3 vary = c.w < 0.17 ? lerp(half3(0.80, 0.88, 0.84), half3(1.22, 1.10, 0.92), r) * lerp(half3(0.88, 0.95, 0.95), half3(1.12, 1.04, 0.90), one) : lerp(0.86, 1.12, r); return lerp(a * 4 * tint, a, own) * vary;
        }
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
            half4 frag (PlantOut i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
            #ifdef LOD_FADE_CROSSFADE
                FADE(i.cs.xy)
            #endif
                half4 a = SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6); Cut(Grown(a.a, i.uv, 4096, _Grow) * Edge(i.ws, i.t, i.c.w), i.cs.xy); half4 r = SAMPLE_TEXTURE2D_BIAS(_LeafN, sampler_trilinear_clamp_aniso4, i.uv, -0.6); half3 n = LeafNormal(r, i.n, i.t, front), v = GetWorldSpaceNormalizeViewDir(i.ws), col = LeafColour(a.rgb, i.c, UNITY_MATRIX_M._m03_m13_m23); half open = i.c.x * lerp(0.45, 1, r.a);
                half blossom = step(0.17, i.c.w); half3 c = LeafLight(col * lerp(0.40, 1.10, r.a * r.a), r.b * lerp(0.95, 0.5, blossom), n, v, i.ws, i.cs, open, _Gloss * lerp(1, 0.35, blossom), 34, _Least); return half4(Haze(c, i.ws), 1);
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
            half4 frag (PlantShade i) : SV_Target { clip(SAMPLE_TEXTURE2D(_LeafC, sampler_trilinear_clamp_aniso4, i.uv).a - 0.42); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex PlantVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include "Plant.hlsl"
            half frag (PlantOut i) : SV_Target
            {
            #ifdef LOD_FADE_CROSSFADE
                FADE(i.cs.xy)
            #endif
                Cut(Grown(SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6).a, i.uv, 4096, _Grow) * Edge(i.ws, i.t, i.c.w), i.cs.xy); return 0;
            }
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
            half4 frag (PlantOut i, bool front : SV_IsFrontFace) : SV_Target
            {
            #ifdef LOD_FADE_CROSSFADE
                FADE(i.cs.xy)
            #endif
                Cut(Grown(SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6).a, i.uv, 4096, _Grow) * Edge(i.ws, i.t, i.c.w), i.cs.xy); return half4(LeafNormal(SAMPLE_TEXTURE2D(_LeafN, sampler_trilinear_clamp_aniso4, i.uv), i.n, i.t, front), 0);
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
            float4 frag (PlantMove i) : SV_Target { Cut(Grown(SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6).a, i.uv, 4096, _Grow), i.cs.xy); return float4(Moved(i.now, i.old), 0, 0); }
            ENDHLSL
        }
        Pass // for the pictures of whole trees that the woods are made of (Unity/Countryside.cs); must stay the last pass
        {
            Name "Card" Tags { "LightMode"="EverlifeCard" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Plant.hlsl"
            float4x4 _CardView; PlantOut vert (PlantIn i) { PlantOut o = (PlantOut)0; o.cs = mul(_CardView, float4(i.p, 1)); o.n = i.n; o.t = i.t; o.uv = i.uv; o.c = i.c; return o; }
            float4 _CardX, _CardZ; struct Two { half4 a : SV_Target0; half4 b : SV_Target1; };
            Two frag (PlantOut i, bool front : SV_IsFrontFace) { half4 a = SAMPLE_TEXTURE2D(_LeafC, sampler_trilinear_clamp_aniso4, i.uv); clip(a.a - 0.4); half4 r = SAMPLE_TEXTURE2D(_LeafN, sampler_trilinear_clamp_aniso4, i.uv); half3 n = LeafNormal(r, i.n, i.t, front); Two o; o.a = half4(LeafColour(a.rgb, i.c, 0) * lerp(0.55, 1, r.a), 1); o.b = half4(half3(dot(n, _CardX.xyz), n.y, dot(n, _CardZ.xyz)) * 0.5 + 0.5, i.c.x * lerp(0.5, 1, r.a)); return o; }
            ENDHLSL
        }
    }
}
