Shader "Mobile Tycoon/Park Glass"
{
    Properties { _Color ("Verre", Color) = (.72,.90,.95,.34) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off ZWrite Off
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade noforwardadd
        fixed4 _Color;
        struct Input { float3 worldPos; };
        void surf (Input IN, inout SurfaceOutput o) { o.Albedo = _Color.rgb; o.Alpha = _Color.a; }
        ENDCG
    }
    FallBack Off
}
