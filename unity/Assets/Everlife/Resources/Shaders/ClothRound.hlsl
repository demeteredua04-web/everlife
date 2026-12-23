// Realistic look only: the graphics card divides the triangles of clothes near the camera, rounds them (Phong tessellation, as in SkinRound.hlsl) and lifts the folds. All passes use the same function, so depth stays equal.
// Before including: ROUND_SHADOW for shadow maps, ROUND_MOVED for the motion pass, ROUND_BARE for depth.
#pragma require tessellation tessHW
#pragma hull Hull
#pragma domain Domain
struct Corner { float3 os : INTERNALTESSPOS; float3 normal : NORMAL; float4 color : COLOR; float4 two : TEXCOORD1; float4 cut : TEXCOORD2; float4 f : TEXCOORD3; float4 rib : TEXCOORD4; float4 fold : TEXCOORD5; };
struct Parts { float edge[3] : SV_TessFactor; float inside : SV_InsideTessFactor; };
Corner Through(Attributes a) { Corner o; o.os = a.position.xyz; o.normal = a.normal; o.color = a.color; o.two = a.two; o.cut = a.cut; o.f = a.f; o.rib = a.rib; o.fold = a.fold; return o; }
float Pixel(float3 ws) { return max(distance(ws, _WorldSpaceCameraPos), 0.3) * 2 / (abs(unity_CameraProjection._m11) * _ScreenParams.y); } // metres
#define SPACING 8.0
float Pieces(Corner a, Corner b) { float3 p = TransformObjectToWorld(a.os), q = TransformObjectToWorld(b.os); return clamp(distance(p, q) / (Pixel((p + q) * 0.5) * SPACING), 1, 14); }
Parts Divide(InputPatch<Corner, 3> c) { Parts o; o.edge[0] = Pieces(c[1], c[2]); o.edge[1] = Pieces(c[2], c[0]); o.edge[2] = Pieces(c[0], c[1]); o.inside = (o.edge[0] + o.edge[1] + o.edge[2]) / 3; return o; }
[domain("tri")] [partitioning("fractional_odd")] [outputtopology("triangle_cw")] [outputcontrolpoints(3)] [patchconstantfunc("Divide")]
Corner Hull(InputPatch<Corner, 3> c, uint i : SV_OutputControlPointID) { return c[i]; }
[domain("tri")]
#if defined(ROUND_MOVED)
Moved
#elif defined(ROUND_SHADOW) || defined(ROUND_BARE)
Bare
#else
Varyings
#endif
Domain(Parts parts, OutputPatch<Corner, 3> c, float3 b : SV_DomainLocation)
{
    #define MIX(what) (c[0].what * b.x + c[1].what * b.y + c[2].what * b.z)
    float3 p = MIX(os), n = normalize(MIX(normal)), lift = 0; float4 fold = MIX(fold), f = MIX(f); [unroll] for (int i = 0; i < 3; i++) lift -= b[i] * dot(p - c[i].os, normalize(c[i].normal)) * normalize(c[i].normal);
    lift = lift * 0.7 * fold.w + n * FoldHeight(f, fold, Pixel(TransformObjectToWorld(p)) * SPACING); Attributes a = (Attributes)0; a.position = float4(p + lift, 1); a.normal = n; a.cut = MIX(cut); a.f = f; a.rib = MIX(rib); a.fold = fold;
#if defined(ROUND_MOVED)
    a.rib.xyz += lift; return MovedVertex(a);
#elif defined(ROUND_SHADOW)
    return ShadowVertex(a);
#elif defined(ROUND_BARE)
    return BareVertex(a);
#else
    a.color = MIX(color); a.two = MIX(two); return LitVertex(a);
#endif
}
