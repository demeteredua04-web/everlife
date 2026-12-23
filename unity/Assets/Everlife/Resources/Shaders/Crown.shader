// Invisible stand-in for the crown of a tree or a bush: only the ray traced light sees it (it cannot see cut-out leaves). See Unity/Greenery.cs.
Shader "Everlife/Crown"
{
    Properties { _BaseColor ("Colour", Color) = (0.05,0.09,0.03,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            float4 vert (A i) : SV_POSITION { return UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); }
            half4 frag () : SV_Target { MetaInput m = (MetaInput)0; m.Albedo = _BaseColor.rgb; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
