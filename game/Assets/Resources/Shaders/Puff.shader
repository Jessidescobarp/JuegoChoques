// Partículas: disco suave con ruido. _Dst = 1 suma (chispas), 10 mezcla (humo y polvo).
Shader "JuegoChoques/Puff"
{
    Properties
    {
        _Dst ("Mezcla destino", Float) = 10
        _Noise ("Ruido", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha [_Dst]
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Noise;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2.0;
                float n = noise(i.uv * 5.0) * 0.65 + noise(i.uv * 11.0) * 0.35;
                float a = smoothstep(1.0, 0.15, r + (n - 0.5) * 0.9 * _Noise);
                return fixed4(i.color.rgb * lerp(1.0, 0.75 + 0.5 * n, _Noise), i.color.a * a);
            }
            ENDCG
        }
    }
}
