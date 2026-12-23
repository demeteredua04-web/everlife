// The land of the realistic look: lawn and meadow around the lot, fields and woods, hills and mountains 12 km out (Tools/nature/Mountains.cs made the maps). The mesh is flat; the heights are added here.
// _Flat 1: the disc around the lot, which the ray traced light sees too.
Shader "Everlife/Land"
{
    Properties { _Flat ("Flat part around the lot", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+40" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Nature.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Flat; CBUFFER_END
        struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
        V vert (A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); if (_Flat < 0.5) { float2 p = LandAt(o.ws); float2 d = o.ws.xz - _WorldSpaceCameraPos.xz; o.ws.y += LandHeight(p) - dot(d, d) / 12.7e6; } o.cs = TransformWorldToHClip(o.ws); return o; }
        float4 Turf (TEXTURE2D_PARAM(t, s), float2 q, float k, float2 dx, float2 dy) // two layers, turned against each other, so that nothing repeats
        { const float2x2 turn = float2x2(0.809, 0.588, -0.588, 0.809); return lerp(SAMPLE_TEXTURE2D_GRAD(t, s, q, dx, dy), SAMPLE_TEXTURE2D_GRAD(t, s, mul(turn, q) * 0.83 + 0.31, mul(turn, dx) * 0.83, mul(turn, dy) * 0.83), k); }
        struct Soil { float3 col, n; float rough, open; };
        Soil Ground (float3 ws)
        {
            Soil s; float2 p = LandAt(ws); float far = length(ws - _WorldSpaceCameraPos), mid = length(p), way = abs(Way(p)); s.rough = 0.92; s.open = 1; float2 q = ws.xz / 1.6, dx = ddx(q), dy = ddy(q);
            float2 m = p / LAND_WIDE + 0.5; float4 sl = SAMPLE_TEXTURE2D(_NSlope, sampler_linear_clamp, m); UNITY_BRANCH if (far > 1500 && far < 13000) sl = LandSmooth(TEXTURE2D_ARGS(_NSlope, sampler_linear_clamp), m); float3 n = float3(-(sl.x * 2 - 1), 0, sl.y * 2 - 1); if (_Flat > 0.5) { n = 0; sl.w = 1; } n.y = sqrt(saturate(1 - dot(n, n))); s.n = n; s.open = lerp(0.45, 1, sl.w);
            float4 g1 = SAMPLE_TEXTURE2D(_NGrain, sampler_trilinear_repeat_aniso8, p / 23), g2 = 0.5, g3 = 0.5; float2 px = ddx(p), py = ddy(p), e = abs(p) - LAND_NEAR * 0.5; float inside = 1 - smoothstep(-160, -20, max(e.x, e.y)); UNITY_BRANCH if (mid > 45) { g2 = SAMPLE_TEXTURE2D_GRAD(_NGrain, sampler_trilinear_repeat_aniso8, p.yx / 190 + 0.3, px.yx / 190, py.yx / 190); g3 = SAMPLE_TEXTURE2D_GRAD(_NGrain, sampler_trilinear_repeat_aniso8, p / 1130 + 0.6, px / 1130, py / 1130); } float lot = _Flat > 0.5 ? OnLot(ws) : 0;
            float3 col = GrassTone(p, lot, far); g1 = lerp(g1, 0.5, smoothstep(250, 1100, far)); 
            float wood = 0;
            UNITY_BRANCH if (mid > 45 && inside > 0) { float4 f = SAMPLE_TEXTURE2D(_NFields, sampler_trilinear_clamp_aniso4, p / LAND_NEAR + 0.5); wood = f.a * inside; float3 c = f.rgb * 1.5 * (0.86 + 0.28 * g1.g) * (0.92 + 0.16 * g2.r); col = lerp(col, c, smoothstep(45, 90, mid) * inside); }
            // far land: woods, high meadows, rock, a little snow in the shade of the highest peaks
            UNITY_BRANCH if (inside < 1)
            {
                float h = ws.y, steep = 1 - n.y, rag = (g2.r - 0.5) * 0.5 + (g3.r - 0.5) * 0.7 + (g1.r - 0.5) * 0.3; float tan1 = length(n.xz) / max(0.2, n.y); float3 trees = lerp(float3(0.034, 0.054, 0.018), float3(0.062, 0.088, 0.030), saturate(g2.g * 0.7 + g3.g * 0.5 - 0.1)); trees *= 0.62 + 0.76 * g1.a; float3 grass = lerp(float3(0.125, 0.165, 0.050), float3(0.190, 0.198, 0.078), g2.g) * (0.85 + 0.3 * g1.r);
                float high = smoothstep(690, 900, h + rag * 420), low = 1 - smoothstep(60, 190, h + rag * 160 + tan1 * 260); float3 c = lerp(trees, grass, saturate(max(high, low * step(0.46, g3.b * 0.6 + g2.b * 0.4)))); float rock = smoothstep(0.96, 1.34, tan1 + rag * 0.62 + smoothstep(520, 1150, h) * 0.55); float3 stone = lerp(float3(0.165, 0.160, 0.147), float3(0.325, 0.310, 0.288), saturate(g2.g * 0.6 + g1.g * 0.6 - 0.1)) * (0.75 + 0.5 * sin(h * 0.11 + g2.r * 9) * 0.35 + 0.1); c = lerp(c, stone, rock);
                float scree = smoothstep(0.42, 0.62, sl.z + rag * 0.2) * smoothstep(480, 800, h) * (1 - rock); c = lerp(c, float3(0.23, 0.22, 0.20), scree * 0.7); float snow = smoothstep(1000, 1180, h + rag * 330 + n.z * -160) * smoothstep(1.35, 0.75, tan1) ; c = lerp(c, float3(0.72, 0.75, 0.80), snow * 0.85);
                col = lerp(c, col, inside); wood = lerp((1 - saturate(max(high, rock))) * 0.8, wood, inside); s.n = normalize(n + float3(-(g1.r - 0.5), 0, g1.g - 0.5) * lerp(0.35, 0.8, rock) * (1 - inside));
            }
            UNITY_BRANCH if (far < 60 || wood > 0.01) // turf from near
            {
                float near = 1 - smoothstep(16, 58, far), k = smoothstep(0.35, 0.65, g1.r); float3 mean = SAMPLE_TEXTURE2D_LOD(_NTurf, sampler_trilinear_repeat_aniso4, 0.5, 11).rgb; float3 t = Turf(TEXTURE2D_ARGS(_NTurf, sampler_trilinear_repeat_aniso4), q, k, dx, dy).rgb / mean; float4 r = Turf(TEXTURE2D_ARGS(_NTurfN, sampler_trilinear_repeat_aniso4), q, k, dx, dy);
                col *= lerp(1, t, near * (1 - wood)); s.open *= lerp(1, lerp(0.40, 1, r.a), near); float2 tn = (r.xy * 2 - 1) * near; s.n = normalize(s.n + float3(tn.x, 0, tn.y) * 0.9); col = lerp(col, float3(0.070, 0.056, 0.034) * (0.7 + 0.6 * g1.a), wood * (1 - smoothstep(70, 140, far))); col *= lerp(lerp(0.62, 1, saturate(far / 45)), lerp(0.74, 1, saturate(far / 24)), lot);
            }
            UNITY_BRANCH if (abs(p.x) > 119.6 && way < 7) // the street goes on as a country road
            {
                float w = fwidth(way) + 0.02, road = 1 - smoothstep(3.0 - w, 3.0 + w, way + (g1.a - 0.5) * 0.12), verge = 1 - smoothstep(3.0, 4.2, way + (g1.a - 0.5) * 0.8), dash = (1 - smoothstep(0.065 - w, 0.065 + w, way)) * step(frac(p.x / 9), 0.42), rim = (1 - smoothstep(0.05 - w, 0.05 + w, abs(way - 2.78))); col = lerp(col, float3(0.17, 0.15, 0.115), verge * 0.7); float3 tar = float3(0.082, 0.081, 0.080) * (0.85 + 0.3 * g1.a) * (1 - 0.12 * smoothstep(0.7, 0.1, abs(way - 1.5))); tar = lerp(tar, 0.42, saturate(dash + rim) * 0.75); col = lerp(col, tar, road); s.n = lerp(s.n, float3(0, 1, 0), road); s.open = lerp(s.open, 1, road);
            }
            s.col = col; return s;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #define _ADDITIONAL_LIGHTS 1
            #define _CLUSTER_LIGHT_LOOP 1
            #define _ADDITIONAL_LIGHT_SHADOWS 1
            #define _SHADOWS_SOFT_MEDIUM 1
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #ifdef _SCREEN_SPACE_IRRADIANCE
                #define _SCREEN_SPACE_OCCLUSION 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            /// Mountains throw shadows on each other: walk towards the sun over the map of heights.
            float Ridges (float3 ws) { float2 p = LandAt(ws), w = float2(-_NSun.x, _NSun.z); float up = _NSun.y / max(0.05, length(w)), free = 1, k = 55; w = normalize(w); float d = 40; for (int i = 0; i < 9; i++) { float h = SAMPLE_TEXTURE2D_LOD(_NHeight, sampler_linear_clamp, (p + w * d) / LAND_WIDE + 0.5, 0).r * LAND_TOP; free = min(free, (ws.y + d * up + 6 - h) / (6 + d * 0.06)); d += k; k *= 1.42; } return saturate(free); }
            half4 frag (V i) : SV_Target
            {
                Soil s = Ground(i.ws); float far = length(i.ws - _WorldSpaceCameraPos); float2 uv = GetNormalizedScreenSpaceUV(i.cs); Light l = GetMainLight(); half sun = 1; UNITY_BRANCH if (far < 70) { l = GetMainLight(TransformWorldToShadowCoord(i.ws)); sun = lerp(l.shadowAttenuation, 1, GetMainLightShadowFade(i.ws)); } UNITY_BRANCH if (far > 400) sun = Ridges(i.ws); half3 soft = SampleSH(s.n);
            #ifdef _SCREEN_SPACE_IRRADIANCE
                soft = lerp(max(SampleScreenSpaceGI(i.cs.xy, GetInvPreExposureMultiplier()), soft * 0.95), soft, smoothstep(24, 60, far)) * SampleAmbientOcclusion(uv);
            #endif
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws); half d = saturate(dot(s.n, l.direction)), s2 = saturate(dot(s.n, normalize(v + l.direction))); float3 c = s.col * (l.color * sun * d + soft * s.open) + l.color * (sun * d * 0.03 * pow(s2, 14) * (1 - smoothstep(60, 300, far)));
                UNITY_BRANCH if (far < 120) { InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = uv; uint count = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(count) Light a = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); c += s.col * a.color * (a.distanceAttenuation * a.shadowAttenuation * saturate(dot(s.n, a.direction))); LIGHT_LOOP_END }
                return half4(Haze(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half frag (V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (V i) : SV_Target { float far = length(i.ws - _WorldSpaceCameraPos); float3 n = float3(0, 1, 0); if (_Flat < 0.5) { float2 a = SAMPLE_TEXTURE2D(_NSlope, sampler_linear_clamp, LandAt(i.ws) / LAND_WIDE + 0.5).xy * 2 - 1; n = float3(-a.x, sqrt(saturate(1 - dot(a, a))), a.y); } else if (far < 25) { float2 t = SAMPLE_TEXTURE2D(_NTurfN, sampler_trilinear_repeat_aniso4, i.ws.xz / 1.6).xy * 2 - 1; n = normalize(float3(t.x, 1.2, t.y)); } return half4(n, 0); }
            ENDHLSL
        }
        Pass // what the ray tracing sees
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex meta
            #pragma fragment frag
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct MetaIn { float4 p : POSITION; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            float4 meta (MetaIn i) : SV_POSITION { return UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); }
            half4 frag () : SV_Target { MetaInput m = (MetaInput)0; m.Albedo = half3(0.165, 0.230, 0.056); return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
