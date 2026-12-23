// Buttons, zips, buckles, bows and cords, and the vestments of priests: one colour or a painted picture, both sides visible, with the depth offset that keeps them in front of the cloth (URP's own Lit shader has none). Materials: Unity/ClothLook.cs.
// _LITE (phones): no reflections, highlights only on smooth things.
Shader "Everlife/Trim"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [MainTexture] [NoScaleOffset] _BaseMap ("Picture", 2D) = "white" {}
        _Metallic ("Metal", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _DepthUnits ("Depth offset, 24 bit units", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Cull Off ZWrite On

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _BaseColor; float _Metallic, _Smoothness, _DepthUnits; CBUFFER_END
        #include "ClothLit.hlsl"
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
        struct Bare { float4 cs : SV_POSITION; float3 normal : TEXCOORD0; float3 ws : TEXCOORD1; };
        Bare BareVertex (Attributes a) { Bare o; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), _DepthUnits); o.normal = TransformObjectToWorldNormal(a.normal); return o; }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Varyings
            {
                float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 normal : TEXCOORD2;
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 lamps : TEXCOORD3;
            #endif
            };
            Varyings vert (Attributes a)
            {
                Varyings o = (Varyings)0; o.ws = TransformObjectToWorld(a.position.xyz); o.cs = Nearer(TransformWorldToHClip(o.ws), _DepthUnits); o.normal = TransformObjectToWorldNormal(a.normal); o.uv = a.uv;
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.lamps = VertexLighting(o.ws, o.normal);
            #endif
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 lamps = i.lamps;
            #else
                half3 lamps = 0;
            #endif
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                return Shade(i.ws, i.cs, lamps, Facing(normalize(i.normal), v), v, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb, _Metallic, _Smoothness, 0, 1, false);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vert (Attributes a) : SV_POSITION { return ShadowPosition(a.position.xyz, a.normal); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex BareVertex
            #pragma fragment frag
            float frag (Bare i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex BareVertex
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            half4 frag (Bare i) : SV_Target
            {
            #ifdef _WRITE_SMOOTHNESS
                const half shine = _Smoothness; // screen space reflections want to know
            #else
                const half shine = 0;
            #endif
                return half4(PackNormalWSToTexture(Facing(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.ws))), shine);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
