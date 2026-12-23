// One side of the sky picture that shiny things reflect, more blurred for rougher surfaces (Unity/RealLook.cs).
Shader "Everlife/SkyMirror"
{
    SubShader
    {
        Cull Off ZWrite Off
        HLSLINCLUDE
        #include "Sky.hlsl"
        ENDHLSL
        Pass
        {
            Name "Mirror" ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float _Face, _Side, _Rough;
            float4 vert (uint id : SV_VertexID) : SV_POSITION { return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, 0.5, 1); }
            float4 frag (float4 p : SV_POSITION) : SV_Target
            {
                float2 q = p.xy / _Side * 2 - 1; float3 d = _Face < 0.5 ? float3(1, -q.y, -q.x) : _Face < 1.5 ? float3(-1, -q.y, q.x) : _Face < 2.5 ? float3(q.x, 1, q.y) : _Face < 3.5 ? float3(q.x, -1, -q.y) : _Face < 4.5 ? float3(q.x, -q.y, 1) : float3(-q.x, -q.y, -1); d = normalize(d);
                float3 a = normalize(cross(abs(d.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0), d)), b = cross(d, a), sum = 0; float w = 0, alpha = max(1e-3, _Rough * _Rough);
                for (int k = 0; k < 48; k++) { float2 e = float2((k + 0.5) / 48, frac(k * 0.618034)); float ct = sqrt((1 - e.x) / (1 + (alpha * alpha - 1) * e.x)), st = sqrt(1 - ct * ct); float3 h = (a * cos(e.y * TWO_PI) + b * sin(e.y * TWO_PI)) * st + d * ct, l = reflect(-d, h); float n = saturate(dot(l, d)); sum += Sky(l, false) * n; w += n; }
                return float4(sum / max(w, 1e-4), 1);
            }
            ENDHLSL
        }
    }
}
