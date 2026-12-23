// What all passes of Cloth.shader need: material block, data of points and pixels, vertex programs for depth and shadows.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Noise1, _Noise2, _Mottle; float _Pattern, _Weave, _Smoothness, _Sheen, _SeamColour, _Ribbed, _Lace, _Cover, _DepthUnits, _Folds, _FoldSoft; CBUFFER_END
#include "ClothLit.hlsl"
#ifdef CLOTH_FOLDS
#include "ClothFolds.hlsl"
#endif
#include "ClothWeave.hlsl"
struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 two : TEXCOORD1; float4 cut : TEXCOORD2; float4 f : TEXCOORD3; float4 rib : TEXCOORD4; float4 fold : TEXCOORD5; };
struct Varyings
{
    float4 cs : SV_POSITION; float4 f : TEXCOORD0; float4 cut : TEXCOORD1; float4 two : TEXCOORD2; float3 ws : TEXCOORD3; float3 normal : TEXCOORD4; half3 color : TEXCOORD5; // two.w = rib
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half3 lamps : TEXCOORD6;
#endif
#ifdef CLOTH_FOLDS
    float4 fold : TEXCOORD7;
#endif
};
struct Bare { float4 cs : SV_POSITION; float4 f : TEXCOORD0; float4 cut : TEXCOORD1; }; // cut.x, then the normal
Bare BareVertex (Attributes a) { Bare o; o.cs = Nearer(TransformObjectToHClip(a.position.xyz), _DepthUnits); o.f = a.f; o.cut = float4(a.cut.x, TransformObjectToWorldNormal(a.normal)); return o; }
Bare ShadowVertex (Attributes a) { Bare o; o.cs = ShadowPosition(a.position.xyz, a.normal); o.f = a.f; o.cut = float4(a.cut.x, 0, 0, 0); return o; }
