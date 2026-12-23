// Which kinds of light URP may switch on, for the forward pass of Skin, SkinPart, Eye and Tight. Included with #include_with_pragmas. Same list as URP's Lit (17.7) without what people never need (lightmaps, decals, light cookies, light layers, instancing).
#pragma multi_compile_fragment _ _EVERLIFE_REAL
#pragma multi_compile_local_fragment _ _LITE
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
#pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
#pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
#pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
#pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
#pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
#pragma multi_compile _ _EXPOSURE
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
