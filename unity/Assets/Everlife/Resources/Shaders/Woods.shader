// Tens of thousands of far trees: each one a picture of a real tree of the game, taken from eight sides when the game starts (Unity/Countryside.cs), turned towards the eye and lit by the sun of the moment.
Shader "Everlife/Woods"
{
    Properties { _WoodC ("Trees: colour, shape", 2D) = "black" {} _WoodN ("Trees: relief, openness", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest+10" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Nature.hlsl"
        TEXTURE2D(_WoodC); TEXTURE2D(_WoodN); StructuredBuffer<float4> _Trees; float4 _WoodSize[8]; float4 _WoodGrid; // _Trees: x, z, height, kind + chance. _WoodSize: half width and height of each kind's picture. _WoodGrid: kinds, size in pixels
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; half3 side : TEXCOORD2; half2 c : TEXCOORD3; };
        V vert (uint id : SV_VertexID, uint n : SV_InstanceID)
        {
            const float2 corner[6] = { float2(-1, 0), float2(-1, 1), float2(1, 1), float2(-1, 0), float2(1, 1), float2(1, 0) }; V o; float4 t = _Trees[n]; float2 q = corner[id]; int kind = (int)t.w; float r = frac(t.w); float3 at = float3(_NMid.x - t.x, 0, _NMid.y + t.y); float2 e = at.xz - _WorldSpaceCameraPos.xz; at.y = LandHeight(t.xy) - 0.15 - dot(e, e) / 12.7e6; float3 to = normalize(float3(-e.x, 0, -e.y)), side = cross(float3(0, 1, 0), -to);
            float s = t.z / _WoodSize[kind].y; o.ws = at + side * (q.x * _WoodSize[kind].x * s) + float3(0, q.y * _WoodSize[kind].y * s, 0); o.cs = TransformWorldToHClip(o.ws); float a = (atan2(to.x, to.z) - r * 61) / 6.2831853 * 8; float k = floor(a + 0.5); k -= 8 * floor(k / 8); o.uv = float2((k + q.x * 0.495 + 0.5) / 8, (kind + 0.005 + q.y * 0.99) / _WoodGrid.x); o.side = side; o.c = half2(r, q.y); return o;
        }
        half4 Shape (V i) { half4 a = SAMPLE_TEXTURE2D_BIAS(_WoodC, sampler_trilinear_clamp_aniso4, i.uv, -0.7); float2 d = i.uv * _WoodGrid.yz, x = ddx(d), y = ddy(d); float lod = max(0, 0.5 * log2(max(dot(x, x), dot(y, y))) - 0.7); a.rgb /= max(a.a, 0.05); a.a *= 1 + lod * 0.28; Cut(a.a, i.cs.xy); return a; }
        half3 Relief (V i, out half open) { half4 r = SAMPLE_TEXTURE2D(_WoodN, sampler_trilinear_clamp_aniso4, i.uv); r /= max(0.05, SAMPLE_TEXTURE2D(_WoodC, sampler_trilinear_clamp_aniso4, i.uv).a); open = saturate(r.a); half3 q = r.xyz * 2 - 1, to = cross(half3(0, 1, 0), i.side); return normalize(i.side * q.x + half3(0, q.y + 0.15, 0) + to * q.z); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define NATURE_FAR 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NatureLight.hlsl"
            half4 frag (V i) : SV_Target { half4 a = Shape(i); half open; half3 n = Relief(i, open), v = GetWorldSpaceNormalizeViewDir(i.ws); half r = i.c.x; half3 col = a.rgb * lerp(half3(0.72, 0.80, 0.80), half3(1.25, 1.12, 0.88), frac(r * 7.3)) * lerp(0.5, 1, smoothstep(0.02, 0.36, i.c.y)); open *= lerp(0.40, 1, smoothstep(0, 0.65, i.c.y)); return half4(Haze(LeafLight(col * lerp(0.6, 1, open), 0.55, n, v, i.ws, i.cs, open, 0.3, 14), i.ws), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (V i) : SV_Target { Shape(i); half open; return half4(Relief(i, open), 0); }
            ENDHLSL
        }
    }
}
