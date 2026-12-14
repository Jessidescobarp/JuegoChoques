// Acabado de imagen: curva de tono, saturación y viñeta.
Shader "JuegoChoques/Grade"
{
    Properties { _MainTex ("Imagen", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = max(0, tex2D(_MainTex, i.uv).rgb) * 0.82;
                c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
                float grey = dot(c, float3(0.2126, 0.7152, 0.0722));
                c = max(0, lerp(grey.xxx, c, 0.94));
                float2 v = i.uv - 0.5;
                c *= 1.0 - dot(v, v) * 0.45;
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
