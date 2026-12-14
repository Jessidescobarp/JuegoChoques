// Cielo procedural: degradado, bruma en el horizonte, sol y nubes suaves.
Shader "JuegoChoques/Sky"
{
    Properties
    {
        _Top ("Arriba", Color) = (0.13, 0.34, 0.74, 1)
        _Horizon ("Horizonte", Color) = (0.68, 0.78, 0.9, 1)
        _SunDir ("Dirección del sol", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Top, _Horizon;
            float4 _SunDir;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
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

            float fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int i = 0; i < 5; i++) { v += noise(p) * a; p = p * 2.03 + 5.3; a *= 0.5; }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 sky = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.5));

                float2 uv = d.xz / (up + 0.18);
                float cloud = smoothstep(0.5, 0.78, fbm(uv * 1.1 + float2(_Time.y * 0.004, 3.0))) * smoothstep(0.03, 0.25, d.y);
                sky = lerp(sky, float3(1.0, 0.96, 0.92), cloud * 0.8);

                float sun = saturate(dot(d, normalize(_SunDir.xyz)));
                sky += float3(1.0, 0.8, 0.5) * (pow(sun, 8) * 0.18 + pow(sun, 900) * 4.0);
                return fixed4(sky, 1);
            }
            ENDCG
        }
    }
}
