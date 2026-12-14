// Material único para carros, camiones, rocas y árboles.
// Color en el vértice; en uv2: x = brillo, y = metal, z = emisión.
Shader "JuegoChoques/Prop"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert nolightmap nodynlightmap
        #pragma target 3.0

        struct Input
        {
            float4 tint;
            float3 props;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.tint = v.color;
            #ifndef UNITY_COLORSPACE_GAMMA
            o.tint.rgb = GammaToLinearSpace(v.color.rgb);
            #endif
            o.props = v.texcoord1.xyz;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = IN.tint.rgb;
            o.Smoothness = IN.props.x;
            o.Metallic = IN.props.y;
            o.Emission = IN.tint.rgb * IN.props.z;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
