// Plain colour without light: helper shapes while building (drawn over everything), the ring, little signs above heads, falling water.
Shader "Everlife/Mark"
{
    Properties { _Color ("Colour", Color) = (1,1,1,0.5) _MainTex ("Picture", 2D) = "white" {} [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Depth test", Float) = 8 }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZTest [_Test] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Color; float _Test; CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; // shapes without colours of their own count as white
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert (A a) { V o; o.p = TransformObjectToHClip(a.p.xyz); o.c = a.c; o.uv = a.uv; return o; }
            half4 frag (V i) : SV_Target { return _Color * i.c * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); }
            ENDHLSL
        }
    }
}
