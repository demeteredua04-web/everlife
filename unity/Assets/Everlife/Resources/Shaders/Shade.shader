// The shade under trees that are too far away for real shadows: a soft patch on the ground, stretched away from the sun, as dark as the sky leaves it. Drawn by Unity/Countryside.cs for the woods and (_Near) for the trees around the garden.
Shader "Everlife/Shade"
{
    Properties { _Near ("Fades out where real shadows are", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-200" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend DstColor Zero ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Nature.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Near; CBUFFER_END
            StructuredBuffer<float4> _Trees; struct V { float4 cs : SV_POSITION; float2 q : TEXCOORD0; float dark : TEXCOORD1; };
            V vert (uint id : SV_VertexID, uint n : SV_InstanceID)
            {
                const float2 corner[6] = { float2(-1, -1), float2(-1, 1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(1, -1) }; V o; float4 t = _Trees[n]; float2 q = corner[id]; Light l = GetMainLight(); float3 s = l.direction; float2 away = -normalize(s.xz + 1e-4); float reach = min(3.5, length(s.xz) / max(0.05, s.y)), h = t.z, wide = h * ((int)t.w == 4 || (int)t.w == 5 ? 0.24 : 0.40);
                float3 at = float3(_NMid.x - t.x, 0, _NMid.y + t.y); float a = h * 0.10 * reach - wide, b = h * 0.95 * reach + wide; float2 p = away * lerp(a, b, q.x * 0.5 + 0.5) + float2(-away.y, away.x) * (q.y * wide * 1.15); at.xz += p; float2 e = at.xz - _WorldSpaceCameraPos.xz; float far = length(e); float2 m = LandAt(at); at.y = (dot(m, m) > 3600 ? LandHeight(m) : 0) - dot(e, e) / 12.7e6 + 0.12 + far * 0.0012;
                o.cs = TransformWorldToHClip(at); o.q = q; float sun = Luminance(l.color) * saturate(s.y), sky = Luminance(SampleSH(half3(0, 1, 0))); o.dark = sun / max(1e-4, sun + sky) * 0.85 * exp(-far * 0.00025) * saturate(s.y * 12) * (_Near > 0.5 ? smoothstep(48, 60, far) : 1); return o;
            }
            half4 frag (V i) : SV_Target { float r = length(i.q); return half4((1 - i.dark * smoothstep(1, 0.35, r)).xxx, 1); }
            ENDHLSL
        }
    }
}
