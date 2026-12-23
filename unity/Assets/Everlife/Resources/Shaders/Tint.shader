// Paints a pattern in the player's colour, once per pattern and colour. Formula: top of Core/Art.cs.
Shader "Hidden/Everlife/Tint"
{
    Properties { _MainTex ("Pattern (data)", 2D) = "white" {} _Tint ("sRGB numbers of the colour", Vector) = (1,1,1,1) }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint;
            float4 frag (v2f_img i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv); float3 s = saturate(t.rgb + t.a * _Tint.rgb);
                float3 lin = s <= 0.04045 ? s / 12.92 : pow((s + 0.055) / 1.055, 2.4); return float4(lin, 1);
            }
            ENDCG
        }
    }
}
