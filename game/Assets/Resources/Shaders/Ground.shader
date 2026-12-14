// Roca, tierra y asfalto con detalle procedural (sin texturas).
Shader "JuegoChoques/Ground"
{
    Properties
    {
        _Color ("Base", Color) = (0.6, 0.45, 0.28, 1)
        _Light ("Claro", Color) = (0.85, 0.68, 0.42, 1)
        _Grass ("Pasto", Color) = (0.3, 0.33, 0.14, 1)
        _GrassAmount ("Cantidad de pasto", Range(0, 1)) = 0.5
        _Scale ("Escala", Float) = 1.2
        _Bump ("Relieve", Float) = 1
        _Strata ("Estratos", Range(0, 1)) = 0
        _Gloss ("Brillo", Range(0, 1)) = 0.1
        _Road ("Asfalto", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert nolightmap nodynlightmap
        #pragma target 3.0

        fixed4 _Color, _Light, _Grass;
        float _GrassAmount, _Scale, _Bump, _Strata, _Gloss, _Road;

        struct Input
        {
            float3 worldPos;
            float up;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.up = UnityObjectToWorldNormal(v.normal).y;
        }

        float hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1) * 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(
                lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x),
                     lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x),
                     lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float fbm(float3 p)
        {
            return noise(p) * 0.5 + noise(p * 2.03 + 7.1) * 0.27 + noise(p * 4.1 + 3.7) * 0.15 + noise(p * 8.3) * 0.08;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos * _Scale;
            float h = fbm(p);
            float large = noise(IN.worldPos * 0.07);
            float bands = sin(IN.worldPos.y * 1.7 + large * 9.0 + h * 2.0) * 0.5 + 0.5;
            float mixAmount = saturate(lerp(h, bands, _Strata * 0.5) * 1.5 - 0.3 + (large - 0.5) * 0.5);

            float3 albedo = lerp(_Color.rgb, _Light.rgb, mixAmount);
            float grass = smoothstep(0.42, 0.62, noise(IN.worldPos * 0.3 + 11.0) * 0.6 + h * 0.4) * smoothstep(0.6, 0.85, IN.up);
            albedo = lerp(albedo, _Grass.rgb * (0.6 + h), grass * _GrassAmount);
            albedo *= 0.75 + 0.5 * h;

            // Asfalto: huellas de llantas en cada carril y grietas finas.
            float lane = abs(abs(IN.worldPos.x) - 2.45);
            float tracks = smoothstep(0.45, 0.0, abs(lane - 0.8)) * (0.6 + 0.4 * large);
            float crack = smoothstep(0.02, 0.004, abs(noise(IN.worldPos * 0.55 + h * 0.8) - 0.5)) * step(0.45, large);
            albedo *= lerp(1.0, (1.0 - 0.22 * tracks) * (1.0 - 0.55 * crack), _Road);

            // El relieve se apaga con la distancia para que no titile.
            float fade = saturate(1.0 - distance(IN.worldPos, _WorldSpaceCameraPos) / 140.0);
            float e = 0.12;
            float2 slope = float2(fbm(p + float3(e, 0, 0)) + fbm(p + float3(0, e, 0)) * 0.5 - h * 1.5,
                                  fbm(p + float3(0, 0, e)) + fbm(p + float3(0, e, 0)) * 0.5 - h * 1.5) / e;
            o.Normal = normalize(float3(-slope * _Bump * fade * 0.5, 1));
            o.Albedo = albedo;
            o.Smoothness = _Gloss;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
