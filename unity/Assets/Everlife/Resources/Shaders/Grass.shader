// Blades of grass moving in the wind. Vertex colour = colour in linear light; uv.y = height within the blade (0..1); uv2 = the blade's own place on the lot (game coordinates), then cosine and sine of its turn.
Shader "Everlife/Grass"
{
    Properties { _Wind ("Time", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Wind; CBUFFER_END
        float3 Blow (float3 p, float h, float4 at) { float sw = sin(_Wind * 1.7 + at.x * 0.6 + at.y * 0.8) * 0.035 + sin(_Wind * 3.1 + at.x * 2.0) * 0.012; sw *= 1.1 * h * h; p.x -= sw * (at.z + 0.6 * at.w); p.z += sw * (0.6 * at.z - at.w); return p; }
        // realistic look: every blade faces its own way a little, mostly up
        half3 Lean (float4 at) { return normalize(half3(-at.w * 0.35 + sin(at.x * 37.1) * 0.2, 1, at.z * 0.35 + sin(at.y * 29.7) * 0.2)); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _EVERLIFE_REAL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 c : COLOR; half fog : TEXCOORD1; half3 n : TEXCOORD2; };
            V vert (A i)
            {
                V o; o.ws = TransformObjectToWorld(Blow(i.p.xyz, i.uv.y, i.at)); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); o.n = half3(0, 1, 0);
            #ifdef _EVERLIFE_REAL
                o.n = TransformObjectToWorldDir(Lean(i.at)); float r = frac(sin(dot(i.at.xy, float2(12.9898, 78.233))) * 43758.5453); float3 c = i.c.rgb * lerp(float3(0.80, 0.86, 0.72), float3(1.10, 1.04, 0.95), r); o.c = float4(c * lerp(0.62, 1.18, i.uv.y), i.uv.y); // darker near the ground, every blade its own green
            #else
                o.c = float4(i.c.rgb * lerp(0.8, 1.15, i.uv.y), 1);
            #endif
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); half3 n = i.n, soft;
            #ifdef _EVERLIFE_REAL
                n = normalize(n + half3(0, 1.4, 0)); /* a lawn as a whole faces up */ float3 v = GetWorldSpaceNormalizeViewDir(i.ws); half sun = l.shadowAttenuation; half3 c;
              #ifdef _SCREEN_SPACE_IRRADIANCE
                soft = SampleScreenSpaceGI(i.cs.xy, GetInvPreExposureMultiplier());
              #else
                soft = SampleSH(n);
              #endif
              #ifdef _SCREEN_SPACE_OCCLUSION
                soft *= SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs));
              #endif
                half through = pow(saturate(dot(v, -l.direction)), 3) * i.c.a, gloss = pow(saturate(dot(n, normalize(v + l.direction))), 28) * i.c.a; // light shining through the blade, and its waxy shine
                c = i.c.rgb * (l.color * sun * (saturate(dot(n, l.direction)) + through * half3(0.9, 1.1, 0.35)) + soft) + l.color * sun * gloss * 0.035;
            #else
                half3 c = i.c.rgb * (l.color * (saturate(dot(n, l.direction)) * l.shadowAttenuation) + SampleSH(n));
            #endif
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; };
            float4 vert (A i) : SV_POSITION { return TransformObjectToHClip(Blow(i.p.xyz, i.uv.y, i.at)); }
            half frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert (A i) { V o; o.cs = TransformObjectToHClip(Blow(i.p.xyz, i.uv.y, i.at)); o.n = TransformObjectToWorldDir(Lean(i.at)); return o; }
            half4 frag (V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
