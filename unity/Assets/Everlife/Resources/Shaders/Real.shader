// Every solid surface of the realistic look. Colour = the player's colour x the game's own picture, lit on both sides; on top of that fine relief, roughness and tone from a photographed material (Unity/RealFinishes.cs chooses it).
// _Way 3: a detailed model with its own unwrapped pictures: _Photo = lighter/darker than average (a quarter = average) with cushion/frame in alpha, _PhotoR = shade, roughness, metal (Unity/RealModels.cs).
// _Way 0: no photo. 1: laid by the surface's own coordinates (floors, walls, roofs). 2: laid on from three sides in real size, whatever shape the furniture has.
Shader "Everlife/Real"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1,1,1,1) _BaseMap ("Own picture", 2D) = "white" {} _Smoothness ("Smoothness", Range(0,1)) = 0.5 _Metallic ("Metal", Range(0,1)) = 0 [HDR] _EmissionColor ("Glow", Color) = (0,0,0,1) _EmissionMap ("Glow picture", 2D) = "white" {} _Way ("Photo laid how", Float) = 0 _SecondColor ("Colour of the frame", Color) = (1,1,1,1) _Groove ("Depth of the own picture's joints, metres per brightness", Float) = 0 _Metres ("Own picture covers", Float) = 2
        _Photo ("Photo: colour", 2D) = "grey" {} [Normal] _PhotoN ("Photo: relief", 2D) = "bump" {} _PhotoR ("Photo: roughness", 2D) = "grey" {}
        _Scale ("Repeats per metre", Float) = 1 _Relief ("Relief", Float) = 1 _Tone ("How much of the photo's own colour", Range(0,1)) = 0 _Range ("How much the roughness varies", Range(0,1)) = 1 _Turn ("Grain direction", Float) = 0 _Contrast ("How much lighter and darker spots", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor, _SecondColor; half4 _EmissionColor; half _Smoothness, _Metallic, _Relief, _Tone, _Range, _Turn, _Contrast, _Cull, _Way; float _Scale, _Groove, _Metres; float4 _BaseMap_TexelSize; CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_EmissionMap); TEXTURE2D(_Photo); SAMPLER(sampler_trilinear_repeat_aniso8); /* its own name: some passes leave the colour picture out */ TEXTURE2D(_PhotoN); TEXTURE2D(_PhotoR);
        struct Skin { half3 color; half rough, metal, shade; float3 n; };
        half3 Even(half3 c) { half3 mean = max(0.02, SAMPLE_TEXTURE2D_LOD(_Photo, sampler_trilinear_repeat_aniso8, 0.5, 11).rgb); half l = dot(mean, half3(0.2126, 0.7152, 0.0722)), v = dot(c, half3(0.2126, 0.7152, 0.0722)) / l; return lerp(v.xxx, c / l, _Tone); } // the photo without its average brightness
        float2 Lay(float2 p) { return (_Turn > 0.5 ? p.yx : p) * _Scale; }
        void Side(float w, float3 ps, float2 p, float2 dx, float2 dy, float3 u, float3 v, inout half3 col, inout half r, inout float3 d)
        {
            UNITY_BRANCH if (w > 0.01) { col += w * SAMPLE_TEXTURE2D_GRAD(_Photo, sampler_trilinear_repeat_aniso8, p, dx, dy).rgb; r += w * SAMPLE_TEXTURE2D_GRAD(_PhotoR, sampler_trilinear_repeat_aniso8, p, dx, dy).g; float2 t = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_PhotoN, sampler_trilinear_repeat_aniso8, p, dx, dy)).xy; t = _Turn > 0.5 ? t.yx : t; d += w * (u * t.x + v * t.y); }
        }
        /// ps, ns: place and direction on the object
        Skin Look(float2 uv, float3 ps, float3 ns)
        {
            Skin s; float3 n = normalize(ns); s.n = n; s.metal = _Metallic; s.shade = 1; half r = 1; half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb * _BaseColor.rgb; float3 px = ddx(ps), py = ddy(ps); float2 q = uv * _BaseMap_ST.xy * _Scale, ux = ddx(q), uy = ddy(q);
            UNITY_BRANCH if (_Way > 2.5)
            {
                half4 k = SAMPLE_TEXTURE2D_GRAD(_Photo, sampler_trilinear_repeat_aniso8, uv, ux, uy); half3 a = SAMPLE_TEXTURE2D_GRAD(_PhotoR, sampler_trilinear_repeat_aniso8, uv, ux, uy).rgb; float2 t = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_PhotoN, sampler_trilinear_repeat_aniso8, uv, ux, uy)).xy;
                float3 vx = cross(py, n), vy = cross(n, px), tx = vx * ux.x + vy * uy.x, ty = vx * ux.y + vy * uy.y; float j = rsqrt(max(1e-12, max(dot(tx, tx), dot(ty, ty)))); s.n = normalize(n + (tx * t.x + ty * t.y) * j * _Relief);
                s.color = saturate(lerp(1, k.rgb * 4, _Contrast) * lerp(_BaseColor.rgb, _SecondColor.rgb, saturate(k.a * 2 - 1))); s.rough = clamp(a.g, 0.04, 1); s.metal = a.b; s.shade = a.r; return s;
            }
            UNITY_BRANCH if (_Way > 0.5)
            {
                half3 col = 0; r = 0; float3 d = 0;
                UNITY_BRANCH if (_Way > 1.5) { float3 w = pow(abs(n), 6); w /= w.x + w.y + w.z; Side(w.x, ps, Lay(ps.zy), Lay(px.zy), Lay(py.zy), float3(0, 0, 1), float3(0, 1, 0), col, r, d); Side(w.y, ps, Lay(ps.zx), Lay(px.zx), Lay(py.zx), float3(0, 0, 1), float3(1, 0, 0), col, r, d); Side(w.z, ps, Lay(ps.xy), Lay(px.xy), Lay(py.xy), float3(1, 0, 0), float3(0, 1, 0), col, r, d); }
                else { float3 vx = cross(py, n), vy = cross(n, px), tx = vx * ux.x + vy * uy.x, ty = vx * ux.y + vy * uy.y; float k = rsqrt(max(1e-12, max(dot(tx, tx), dot(ty, ty)))); bool turn = _Turn > 0.5; Side(1, ps, turn ? q.yx : q, turn ? ux.yx : ux, turn ? uy.yx : uy, tx * k, ty * k, col, r, d); }
                s.n = normalize(n + d * _Relief); r = lerp(1, r / max(0.05, SAMPLE_TEXTURE2D_LOD(_PhotoR, sampler_trilinear_repeat_aniso8, 0.5, 11).g), _Range); c *= lerp(1, Even(col), _Contrast);
            }
            UNITY_BRANCH if (_Groove > 0) // joints between boards and tiles, from the brightness of the game's own picture
            {
                float2 o = uv * _BaseMap_ST.xy, gx = ddx(o), gy = ddy(o), e = max(_BaseMap_TexelSize.xy, 0.5 * (abs(gx) + abs(gy))); float3 l = float3(0.2126, 0.7152, 0.0722); float mean = max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, 0.5, 11).rgb, l));
                float2 h = float2(dot(SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, o + float2(e.x, 0), gx, gy).rgb - SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, o - float2(e.x, 0), gx, gy).rgb, l), dot(SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, o + float2(0, e.y), gx, gy).rgb - SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, o - float2(0, e.y), gx, gy).rgb, l)) / (2 * e * _Metres * mean) * _Groove;
                float3 vx = cross(py, n), vy = cross(n, px), tx = vx * gx.x + vy * gy.x, ty = vx * gx.y + vy * gy.y; float k = rsqrt(max(1e-12, max(dot(tx, tx), dot(ty, ty)))); s.n = normalize(s.n - (tx * h.x + ty * h.y) * k);
            }
            s.color = saturate(c); s.rough = clamp((1 - _Smoothness) * r, 0.03, 1); return s;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            // The realistic look always has everything switched on, so it needs no other versions; only small pictures and the character editor go without the ray traced light.
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #define _ADDITIONAL_LIGHTS 1
            #define _CLUSTER_LIGHT_LOOP 1
            #define _ADDITIONAL_LIGHT_SHADOWS 1
            #define _SHADOWS_SOFT 1
            #define FOG_LINEAR 1
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #ifdef _SCREEN_SPACE_IRRADIANCE
                #define _SCREEN_SPACE_OCCLUSION 1
                #define _SCREEN_SPACE_REFLECTION 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 ps : TEXCOORD1; float3 n : TEXCOORD2; float2 uv : TEXCOORD3; half fog : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert (A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ps = i.p.xyz; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = i.n; o.uv = i.uv; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Skin k = Look(i.uv, i.ps, front ? i.n : -i.n); InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = TransformObjectToWorldNormal(k.n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
            #ifdef _SCREEN_SPACE_IRRADIANCE
                d.bakedGI = SampleScreenSpaceGI(i.cs.xy, GetInvPreExposureMultiplier());
            #else
                d.bakedGI = SampleSH(d.normalWS);
            #endif
                SurfaceData s = (SurfaceData)0; s.albedo = k.color; s.metallic = k.metal; s.smoothness = 1 - k.rough; s.occlusion = k.shade; s.alpha = 1; s.emission = _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb; half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.fog); return half4(c.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition; struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
            #else
                float3 l = _LightDirection;
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l)));
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ps : TEXCOORD1; float3 n : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert (A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ps = i.p.xyz; o.cs = TransformObjectToHClip(i.p.xyz); o.n = i.n; o.uv = i.uv; return o; }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); Skin k = Look(i.uv, i.ps, front ? i.n : -i.n); return half4(NormalizeNormalPerPixel(TransformObjectToWorldNormal(k.n)), 1 - k.rough); }
            ENDHLSL
        }
        Pass // what the ray tracing sees of the surface
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 p : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; }; V vert (A i) { V o; o.cs = UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); o.uv = i.uv0 * _BaseMap_ST.xy + _BaseMap_ST.zw; return o; }
            half4 frag (V i) : SV_Target { MetaInput m = (MetaInput)0; m.Albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
