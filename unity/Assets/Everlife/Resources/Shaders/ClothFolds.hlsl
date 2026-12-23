// Folds of clothes in the realistic look. The shapes come from simulated cloth (Tools/folds.mjs, loaded by Unity/ClothLook.cs): one picture each for arm, leg and trunk, laid on by the place on the cloth (aF).
// fold = vertex data aFold: room between cloth and body in metres, strength, 1 = mirrored, rounding of the outline.
#ifndef EVERLIFE_CLOTH_FOLDS
#define EVERLIFE_CLOTH_FOLDS
TEXTURE2D_ARRAY(_ClothFolds); SAMPLER(sampler_ClothFolds); float _FoldsReady;
static const float3 FoldFrom[3] = { float3(0, 0.62, 0.0592), float3(0.03, 0.83, 0.0770), float3(0.86, 0.60, 0.1499) }; // arm, leg, trunk: lower end, length, radius of the simulated piece in metres

struct Folds { float height, across, along, hollow, on; }; // height in metres; slopes per radian around and per metre along
Folds Unpack(float4 t, float3 piece, float flip, float on) { Folds o; o.height = (t.r - 0.502) * 0.04 * on; o.across = (t.g - 0.502) * 3.2 * piece.z * flip * on; o.along = (t.b - 0.502) * 3.2 * on; o.hollow = (t.a - 0.502) * 2; o.on = on; return o; }
/// Where on which picture. strength fades above and below the pictures' range (shoulders); long coats go on with the folds of the lower edge.
void FoldPlace(float4 f, float4 fold, out float2 uv, out float slice, out float3 piece, out float flip, out float on)
{
    slice = f.w < 0.5 ? 2 : f.w < 1.5 ? 1 : 0; piece = FoldFrom[(int)slice]; flip = fold.z > 0.5 ? -1 : 1; float v = (f.z - piece.x) / piece.y; uv = float2(atan2(f.x, f.y) * flip / 6.28318 + 0.5, v);
    on = fold.y * _Folds * _FoldsReady * (slice > 1.5 ? 1 - smoothstep(0.86, 0.99, v) : slice > 0.5 ? 1 - smoothstep(0.9, 1.0, v) : smoothstep(0.0, 0.08, v));
}
/// For the shape. metres: distance between two new points.
float FoldHeight(float4 f, float4 fold, float metres)
{
    float2 uv; float slice, flip, on; float3 piece; FoldPlace(f, fold, uv, slice, piece, flip, on); if (on < 0.01) return 0; float lod = max(_FoldSoft, log2(max(1, metres * 512 / (6.28318 * piece.z))));
    return max(Unpack(SAMPLE_TEXTURE2D_ARRAY_LOD(_ClothFolds, sampler_ClothFolds, uv, slice, lod), piece, flip, on).height, -0.55 * fold.x); // never into the body
}
/// For every pixel.
Folds FoldLook(float4 f, float4 fold)
{
    float2 uv; float slice, flip, on; float3 piece; FoldPlace(f, fold, uv, slice, piece, flip, on); float d = max(dot(f.xy, f.xy), 1e-6); float2 ux = float2((f.y * ddx(f.x) - f.x * ddx(f.y)) / d * flip / 6.28318, ddx(f.z) / piece.y), uy = float2((f.y * ddy(f.x) - f.x * ddy(f.y)) / d * flip / 6.28318, ddy(f.z) / piece.y); // no seam at the back
    float s = exp2(_FoldSoft); return Unpack(SAMPLE_TEXTURE2D_ARRAY_GRAD(_ClothFolds, sampler_ClothFolds, uv, slice, ux * s, uy * s), piece, flip, on);
}
/// Like Relief in ClothLit.hlsl, for slopes that are already known.
float3 Folded(float3 ws, float3 n, float4 f, Folds k, float height, float face)
{
    float d = max(dot(f.xy, f.xy), 1e-6), hx = k.across * (f.y * ddx(f.x) - f.x * ddx(f.y)) / d + k.along * ddx(f.z) + ddx(height) * 0.85, hy = k.across * (f.y * ddy(f.x) - f.x * ddy(f.y)) / d + k.along * ddy(f.z) + ddy(height) * 0.85;
    float3 sx = ddx(ws), sy = ddy(ws), a = cross(sy, n), b = cross(n, sx); float det = dot(sx, a) * face; float3 m = abs(det) * n - sign(det) * (hx * a + hy * b); return dot(m, m) > 1e-20 ? normalize(m) : n;
}
#endif
