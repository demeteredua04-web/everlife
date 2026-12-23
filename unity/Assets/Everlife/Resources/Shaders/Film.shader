// Fills the colour table that Unity puts over the finished picture (replaces URP's LutBuilderHdr, see Editor/Setup.cs): costs nothing extra per pixel.
// It holds the film curve of the browser game (three.js ACESFilmicToneMapping by Stephen Hill). The exposure comes before it, from Unity/Stage.cs.
Shader "Hidden/Everlife/Film"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Film"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _Lut_Params, _ColorFilter, _HueSatCon; // the simple controls of "Color Adjustments" still work: filter, saturation, contrast
            float3 Film (float3 c)
            {
                c = mul(float3x3(0.59719, 0.35458, 0.04823, 0.07600, 0.90834, 0.01566, 0.02840, 0.13383, 0.83777), c);
                c = (c * (c + 0.0245786) - 0.000090537) / (c * (0.983729 * c + 0.4329510) + 0.238081);
                return saturate(mul(float3x3(1.60475, -0.53108, -0.07367, -0.10208, 1.10813, -0.00605, -0.00327, -0.07276, 1.07602), c));
            }
            float4 frag (Varyings i) : SV_Target
            {
                float3 c = max(0, LogCToLinear(GetLutStripValue(i.texcoord, _Lut_Params))) * _ColorFilter.rgb; c = pow(c / 0.18, _HueSatCon.z) * 0.18; float l = dot(c, float3(0.2126, 0.7152, 0.0722)); c = max(0, l + (c - l) * _HueSatCon.y); return float4(Film(c), 1);
            }
            ENDHLSL
        }
    }
}
