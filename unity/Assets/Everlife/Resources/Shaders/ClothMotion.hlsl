// Motion of clothes for TAA (smoothing over several pictures); without it moving clothes smear. As in SkinLit.hlsl.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
struct Moved { float4 cs : SV_POSITION; float4 now : TEXCOORD0; float4 before : TEXCOORD1; float4 f : TEXCOORD2; float cut : TEXCOORD3; };
/// rib: in this pass Unity puts the place in the picture before there.
Moved MovedVertex(Attributes a)
{
    Moved o; o.cs = Nearer(TransformObjectToHClip(a.position.xyz), _DepthUnits); o.now = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, float4(a.position.xyz, 1))); o.f = a.f; o.cut = a.cut.x;
    o.before = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, float4(unity_MotionVectorsParams.x == 1 ? a.rib.xyz : a.position.xyz, 1))); return o;
}
float4 Motion(Moved i) { return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.before), 0, 0); }
