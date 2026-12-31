// Painted lines on the road and the car park: the only thing drawn over the ground.
Shader "Mobile Tycoon/Park Marks"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-5" }
        Offset -1, -1
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd
        struct Input { float4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutput o) { o.Albedo = IN.color.rgb; }
        ENDCG
    }
    FallBack "Diffuse"
}
