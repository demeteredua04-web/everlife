// Grass of the realistic look, drawn straight from a list of tiles around the camera (Unity/Countryside.cs), without objects: short lawn inside the fence, tall meadow outside, nothing where a house, a path or furniture stands (_NMask).
// A tile is a mesh of blades: position = side -1..1, height 0..1, rank 0..1 (low ranks stay longest when the grass thins out with distance); uv0 = place in the tile, uv1 = two chance numbers.
// _CARDS: whole tufts, seed heads, wild flowers and clover as pictures from the leaf sheet.
Shader "Everlife/Blades"
{
    Properties { _LeafC ("Sheet: colour, shape", 2D) = "white" {} _LeafN ("Sheet: relief, thinness, openness", 2D) = "grey" {} _Dense ("Blades per square metre in the mesh", Float) = 1000 _Reach ("Farthest", Float) = 80 _Much ("How much grass", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+30" "RenderPipeline"="UniversalPipeline" "AlwaysRenderMotionVectors"="true" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile _ _CARDS
        #include "Nature.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Dense, _Reach, _Much; CBUFFER_END
        TEXTURE2D(_LeafC); TEXTURE2D(_LeafN); StructuredBuffer<float4> _Tiles; int _First; float4 _Cards[32], _CardSize[32]; // _CardSize: width, height, 1 = lies flat
        struct A { float3 p : POSITION; float2 at : TEXCOORD0; float2 r : TEXCOORD1; uint id : SV_InstanceID; };
        struct Blade { float3 ws, n; float3 tone; float2 uv; float3 side; float lot, dry; float3 root; };
        /// Is there grass at this place?
        float Grows (float3 ws, float lot, out float verge)
        {
            float2 p = LandAt(ws); float way = Way(p), much; verge = 1;
            if (lot > 0.5) { float2 q = (ws.xz - _NLot.xy) / _NLot.zw; much = SAMPLE_TEXTURE2D_LOD(_NMask, sampler_point_clamp, float2(1 - q.x, q.y), 0).r; }
            else { float street = abs(p.x) < 120 ? (way > 0 ? way - 4.95 : -way - 5.25) : abs(way) - 3.5; verge = smoothstep(0.1, 2.6, street); much = street > 0 ? 1 : 0; }
            return much;
        }
        Blade Grow (A i, float t)
        {
            Blade o = (Blade)0; float4 T = _Tiles[_First + i.id]; float2 q = i.at; if (T.w > 0.5) q = q.yx; if (frac(T.w * 2) > 0.5) q.x = 1 - q.x; if (frac(T.w * 4) > 0.5) q.y = 1 - q.y; float3 root = float3(T.x + q.x * T.z, -0.02, T.y + q.y * T.z); float lot = OnLot(root), verge; float grows = Grows(root, lot, verge); float2 p = LandAt(root); if (dot(p, p) > 3600) root.y += LandHeight(p) - 0.03;
            float3 away = root - _WorldSpaceCameraPos; float far = length(away), v = i.p.y; float2 r = i.r, r2 = frac(r * 7.31 + T.w * 3.7 + r.yx * 3.17); float4 g = SAMPLE_TEXTURE2D_LOD(_NGrain, sampler_linear_repeat, p / 9.3, 0), g2 = SAMPLE_TEXTURE2D_LOD(_NGrain, sampler_linear_repeat, p.yx / 41 + 0.2, 0); float ang = r.x * 6.2832; float3 turn = float3(cos(ang), 0, sin(ang)), right = normalize(cross(float3(0, 1, 0), away)); o.lot = lot; o.root = root; o.tone = GrassTone(p, lot, far);
        #ifdef _CARDS
            float tall = 0, wide = 0; int k = 0; bool flat = false; float want = _Dense * _Much;
            if (lot > 0.5) { float patch = smoothstep(0.52, 0.66, g.g * 0.7 + g2.r * 0.4); k = r.y < 0.80 ? 20 + (int)(r2.x * 2) : r.y < 0.93 ? 22 : 23; if (r.y < 0.80) want *= patch; else want *= smoothstep(0.42, 0.6, g2.g); flat = true; float s = _CardSize[k].y * (0.75 + 0.5 * r2.y); tall = s; wide = s * _CardSize[k].x / _CardSize[k].y; want *= 1 - smoothstep(9, 15, far); }
            else { float f = g2.b * 14 + g.a * 2, spot = smoothstep(0.52, 0.72, g2.g * 0.62 + g.r * 0.45), bloom = lerp(0.035, 0.40, spot); k = r.y > 1 - bloom ? 8 + (int)(fmod(f + r2.x * 1.4, 8)) : r.y > 0.90 - bloom ? 4 + (int)(r2.x * 4) : (int)(r2.x * 4); float s = (0.62 + 0.65 * r2.y) * lerp(0.62, 1.1, g.r) * lerp(0.25, 1, verge) * (1 + 0.35 * smoothstep(20, 60, far)); tall = _CardSize[k].y * s; wide = _CardSize[k].x * s; want *= lerp(1, 0.27, smoothstep(18, 38, far)) * (1 - smoothstep(0.5, 1, far / _Reach)) * verge; }
            float keep = saturate((want - i.p.z * _Dense) / max(1, 0.12 * _Dense)) * grows; tall *= keep; wide *= keep; float4 c = _Cards[k]; o.uv = lerp(c.xy, c.zw, float2(i.p.x * 0.5 + 0.5, v)); o.dry = 0;
            if (flat) { float3 y = float3(-turn.z, 0, turn.x); o.ws = root + float3(0, lerp(0.022, 0.040, r2.y) * keep, 0) + (turn * i.p.x * 0.5 * wide + y * (v - 0.5) * tall) + float3(0, 0.25 * tall * (r.x - 0.5) * i.p.x, 0); o.n = normalize(float3(turn.x * 0.3 * (r2.x - 0.5), 1, turn.z * 0.3)); o.side = turn; }
            else { float3 s = normalize(turn * 0.8 + right * (dot(turn, right) < 0 ? -1 : 1)), lean = turn.zyx * float3(1, 0, -1) * 0.16 * (r2.x - 0.3); float w = Gust(root.xz, t) * _NTime.w; float3 blow = WindWay * (0.10 * w + 0.05 * w * sin(t * 2.1 + root.x * 0.8 + root.z * 0.6 + r.x * 3)); o.ws = root + s * (i.p.x * 0.5 * wide) + float3(0, tall * v, 0) + (lean + blow) * tall * v * v; o.n = normalize(float3(0, 1, 0) + turn * 0.35 - normalize(away) * 0.25); o.side = s; }
        #else
            float want = 2200 * pow(3 / max(3, far), 1.32) * _Much, tall, base; if (lot > 0.5) { tall = 0.050 * (0.55 + 0.80 * r2.x) * (0.80 + 0.45 * g.b); base = 0.0029; } else { want *= lerp(1, 0.42, verge); tall = lerp(0.15, 0.46, saturate(g.r * 0.7 + g2.g * 0.55 - 0.15)) * (0.45 + 0.85 * r2.x) * lerp(0.17, 1, verge); base = 0.0046; } want *= 1 - smoothstep(0.7, 1, far / _Reach);
            float keep = saturate((want - i.p.z * _Dense) / max(1, 0.15 * want)) * grows; tall *= keep; float wide = max(base * (0.7 + 0.6 * r2.y), far * 0.00072) * step(0.01, keep); float3 s = normalize(turn * 0.75 + right * (dot(turn, right) < 0 ? -1 : 1) * 0.8), way = normalize(float3(-turn.z, 0, turn.x) + float3(r2.x - 0.5, 0, r2.y - 0.5) * 1.4);
            float lean = lerp(0.12, 0.85, r.y * r.y) * (lot > 0.5 ? 0.8 : 0.7), w = Gust(root.xz, t) * _NTime.w, ph = root.x * 1.3 + root.z * 0.9 + r.x * 4; float3 blow = (WindWay * (0.10 * w + 0.075 * w * sin(t * 2.3 + ph)) + way * 0.05 * w * sin(t * 3.7 + ph * 1.7)) * (lot > 0.5 ? 0.5 : 1.35);
            float3 off = way * (lean * v * v) + blow * v * v; o.ws = root + s * (i.p.x * wide * (v > 0.9 ? 0 : 1 - 0.35 * v)) + float3(0, tall * v * (1 - 0.35 * lean * v), 0) + off * tall; float3 up = normalize(float3(0, 1, 0) + way * (2 * lean * v)), f = normalize(cross(s, up)); f *= f.y < 0 ? -1 : 1; o.n = normalize(float3(0, 1.1, 0) + f * 0.55 + s * i.p.x * 0.3); o.side = s; o.uv = float2(i.p.x, v);
            o.dry = r2.y > (lot > 0.5 ? 0.96 : 0.90) ? 1 : 0; o.tone *= lerp(float3(0.80, 0.86, 0.80), float3(1.22, 1.14, 1.08), r2.x); o.tone = lerp(o.tone, float3(0.330, 0.275, 0.130), o.dry * 0.8);
        #endif
            return o;
        }
        half3 CardColour (half3 a, half3 tone) { half hi = max(a.r, max(a.g, a.b)), lo = min(a.r, min(a.g, a.b)), own = max(smoothstep(0.10, 0.22, (hi - lo) / max(hi, 0.01)), smoothstep(0.42, 0.52, lo)); return lerp(a * 4 * tone, a, own); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ NATURE_FAR_GRASS
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #define _ADDITIONAL_LIGHTS 1
            #define _CLUSTER_LIGHT_LOOP 1
            #define _ADDITIONAL_LIGHT_SHADOWS 1
            #define _SHADOWS_SOFT_LOW 1
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #ifdef NATURE_FAR_GRASS
                #undef _SCREEN_SPACE_IRRADIANCE
            #endif
            #ifdef _SCREEN_SPACE_IRRADIANCE
                #define _SCREEN_SPACE_OCCLUSION 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NatureLight.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : TEXCOORD2; float2 uv : TEXCOORD3; half4 s : TEXCOORD4; };
            V vert (A i) { V o; Blade b = Grow(i, _NTime.x); o.ws = b.ws; o.cs = TransformWorldToHClip(b.ws); o.n = b.n; o.c = half4(b.tone, i.p.y); o.uv = b.uv; o.s = half4(b.side, b.lot); return o; }
            half4 frag (V i) : SV_Target
            {
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.n);
            #ifdef _CARDS
                half4 a = SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6); Cut(a.a, i.cs.xy); half4 r = SAMPLE_TEXTURE2D_BIAS(_LeafN, sampler_trilinear_clamp_aniso4, i.uv, -0.6); half3 col = CardColour(a.rgb, i.c.rgb * 1.05); n = normalize(n + i.s.xyz * (r.x * 2 - 1) * 0.6); half near = 1 - smoothstep(6, 28, length(i.ws - _WorldSpaceCameraPos)), open = lerp(1, lerp(lerp(0.45, 1, i.c.a), 0.9, i.s.w) * lerp(0.6, 1, r.a), near); col *= lerp(1.12, 1, near); half3 c = LeafLight(col, r.b * 0.8, n, v, i.ws, i.cs, open, 0.4, 24, 0.6);
            #else
                half h = i.c.a, near = 1 - smoothstep(5, 26, length(i.ws - _WorldSpaceCameraPos)), open = lerp(1, lerp(i.s.w > 0.5 ? 0.42 : 0.30, 1.06, h), near); half3 col = i.c.rgb * lerp(1.02, lerp(0.66, 1.14, h), near) * (1 - 0.18 * saturate(1 - abs(i.uv.x) * 3) * h); half3 c = LeafLight(col * open, 0.75 * h, n, v, i.ws, i.cs, 1, 0.75 * h, 26, 1.15);
            #endif
                return half4(Haze(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD1; float2 uv : TEXCOORD3; }; V vert (A i) { V o; Blade b = Grow(i, _NTime.x); o.cs = TransformWorldToHClip(b.ws); o.n = normalize(b.n + float3(0, 1, 0)); o.uv = b.uv; return o; }
            half4 frag (V i) : SV_Target
            {
            #ifdef _CARDS
                Cut(SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6).a, i.cs.xy);
            #endif
                return half4(normalize(i.n), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; float4 now : TEXCOORD0; float4 old : TEXCOORD1; float2 uv : TEXCOORD3; }; V vert (A i) { V o; Blade a = Grow(i, _NTime.x), b = Grow(i, _NTime.y); o.cs = TransformWorldToHClip(a.ws); o.now = mul(_NonJitteredViewProjMatrix, float4(a.ws, 1)); o.old = mul(_PrevViewProjMatrix, float4(b.ws, 1)); o.uv = a.uv; return o; }
            float4 frag (V i) : SV_Target
            {
            #ifdef _CARDS
                Cut(SAMPLE_TEXTURE2D_BIAS(_LeafC, sampler_trilinear_clamp_aniso4, i.uv, -0.6).a, i.cs.xy);
            #endif
                float2 v = i.now.xy / i.now.w - i.old.xy / i.old.w; 
            #if UNITY_UV_STARTS_AT_TOP
                v.y = -v.y;
            #endif
                return float4(v * 0.5, 0, 0);
            }
            ENDHLSL
        }
    }
}
