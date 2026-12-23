// Rounds the outline of heads: the graphics card divides the triangles near the camera and lifts the new points onto the curve that the normals describe (Phong tessellation, Boubekeur and Alexa 2008). Not on phones.
// The strength is in aTwo.w; it is 0 below the neck, where clothes lie on the skin. All passes use the same function, so depth stays equal. Define ROUND_MOVED for the motion pass.
#pragma require tessellation tessHW
#pragma hull Hull
#pragma domain Domain
struct Corner { float3 os : INTERNALTESSPOS; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 two : TEXCOORD1; float4 f : TEXCOORD3; float3 before : TEXCOORD4; };
struct Raw { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 two : TEXCOORD1; float4 f : TEXCOORD3; float3 before : TEXCOORD4; };
struct Parts { float edge[3] : SV_TessFactor; float inside : SV_InsideTessFactor; };
Corner Through(Raw a) { Corner o; o.os = a.position.xyz; o.normal = a.normal; o.uv = a.uv; o.two = a.two; o.f = a.f; o.before = a.before; return o; }
/// One new point about every nine pixels.
float Pieces(Corner a, Corner b) { if (a.two.w + b.two.w < 0.02) return 1; float3 p = TransformObjectToWorld(a.os), q = TransformObjectToWorld(b.os); return clamp(distance(p, q) * abs(unity_CameraProjection._m11) * _ScreenParams.y * 0.5 / max(distance((p + q) * 0.5, _WorldSpaceCameraPos), 0.05) / 9, 1, 6); }
Parts Divide(InputPatch<Corner, 3> c) { Parts o; o.edge[0] = Pieces(c[1], c[2]); o.edge[1] = Pieces(c[2], c[0]); o.edge[2] = Pieces(c[0], c[1]); o.inside = (o.edge[0] + o.edge[1] + o.edge[2]) / 3; return o; }
[domain("tri")] [partitioning("fractional_odd")] [outputtopology("triangle_cw")] [outputcontrolpoints(3)] [patchconstantfunc("Divide")]
Corner Hull(InputPatch<Corner, 3> c, uint i : SV_OutputControlPointID) { return c[i]; }
[domain("tri")]
#ifdef ROUND_MOVED
Moved
#else
Varyings
#endif
Domain(Parts parts, OutputPatch<Corner, 3> c, float3 b : SV_DomainLocation)
{
    #define MIX(what) (c[0].what * b.x + c[1].what * b.y + c[2].what * b.z)
    float3 p = MIX(os), lift = 0; float4 two = MIX(two); [unroll] for (int i = 0; i < 3; i++) lift -= b[i] * dot(p - c[i].os, normalize(c[i].normal)) * normalize(c[i].normal); lift *= 0.7 * two.w;
#ifdef ROUND_MOVED
    MovedAttributes a = (MovedAttributes)0; a.position = float4(p + lift, 1); a.before = MIX(before) + lift; a.uv = MIX(uv); return MovedVertex(a);
#else
    Attributes a = (Attributes)0; a.position = float4(p + lift, 1); a.normal = MIX(normal); a.uv = MIX(uv); a.two = two; a.f = MIX(f); a.color = 1;
    #ifdef ROUND_SHADOW
    return ShadowVertex(a);
    #else
    return LitVertex(a);
    #endif
#endif
}
