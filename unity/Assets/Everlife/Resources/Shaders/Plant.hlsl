// Points of a plant (Nature/PlantMesh.cs) and how the wind moves them. Used by Leaf.shader and Bark.shader; the including file declares UnityPerMaterial first.
struct PlantIn { float3 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float4 c : COLOR; float2 uv : TEXCOORD0; float4 w : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct PlantOut { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float2 uv : TEXCOORD3; half4 c : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
float3 Blown (float3 p, float3 n, float4 w, float4 c, float t)
{
    float3 at = TransformObjectToWorld(p), root = UNITY_MATRIX_M._m03_m13_m23; float s = length(UNITY_MATRIX_M._m00_m10_m20), own = Rnd(root.xz) * 40, g = Gust(root.xz, t) * _NTime.w; float3 side = float3(WindWay.z, 0, -WindWay.x);
    at += WindWay * (w.z * s * (0.055 * g + 0.020 * g * sin(t * 1.25 + own))) + side * (w.z * s * 0.014 * g * sin(t * 0.93 + own * 1.7)); // the whole plant leans
    float a = t * 1.9 + w.x * 2.6 + own, b = t * 3.3 + w.x * 4.1 + own; at += (WindWay * sin(a) + float3(0, 0.55, 0) * sin(b) + side * 0.6 * sin(a * 0.83 + 2)) * (w.y * s * g); // branches swing
    float f = t * (6 + 5 * c.y) + c.y * 50 + dot(p, float3(7, 9, 8)); at += TransformObjectToWorldDir(n) * (c.z * s * 0.0075 * (0.4 + g) * sin(f)); return at; // leaves flutter
}
PlantOut PlantVertex (PlantIn i)
{
    PlantOut o = (PlantOut)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ws = Blown(i.p, i.n, i.w, i.c, _NTime.x); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w); o.uv = i.uv; o.c = i.c; return o;
}
struct PlantMove { float4 cs : SV_POSITION; float4 now : TEXCOORD0; float4 old : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
PlantMove PlantMoved (PlantIn i) { PlantMove o = (PlantMove)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float3 a = Blown(i.p, i.n, i.w, i.c, _NTime.x), b = Blown(i.p, i.n, i.w, i.c, _NTime.y); o.cs = TransformWorldToHClip(a); o.now = mul(_NonJitteredViewProjMatrix, float4(a, 1)); o.old = mul(_PrevViewProjMatrix, float4(b, 1)); o.uv = i.uv; return o; }
float2 Moved (float4 now, float4 old) { float2 v = now.xy / now.w - old.xy / old.w; 
#if UNITY_UV_STARTS_AT_TOP
    v.y = -v.y;
#endif
    return v * 0.5; }
#ifdef PLANT_SHADOW
float3 _LightDirection, _LightPosition;
struct PlantShade { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
PlantShade PlantShadow (PlantIn i)
{
    PlantShade o = (PlantShade)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float3 w = Blown(i.p, i.n, i.w, i.c, _NTime.x);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - w);
#else
    float3 l = _LightDirection;
#endif
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, l, l))); o.uv = i.uv; return o;
}
#endif
