// The sky of the realistic look: colours from Unity/RealLook.cs, soft clouds, brighter around the sun, and the meadow outside the lot below the horizon.
// ONE pass only: Unity paints every pass of a sky shader over the whole screen. What shiny things reflect is made by SkyMirror.shader.
Shader "Everlife/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        HLSLINCLUDE
        #include "Sky.hlsl"
        ENDHLSL
        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert (float4 p : POSITION) { V o; o.p = UnityObjectToClipPos(p); o.d = p.xyz; return o; }
            float4 frag (V i) : SV_Target { return float4(Sky(normalize(i.d), true), 1); }
            ENDHLSL
        }
    }
}
