// Buildings, props and cars: one palette, one material, instanced.
Shader "Mobile Tycoon/Park Palette"
{
    Properties { _MainTex ("Palette", 2D) = "white" {} _Glow ("Emission", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert addshadow fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _Glow;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb;
            o.Emission = tex2D(_Glow, IN.uv_MainTex).rgb * .55;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
