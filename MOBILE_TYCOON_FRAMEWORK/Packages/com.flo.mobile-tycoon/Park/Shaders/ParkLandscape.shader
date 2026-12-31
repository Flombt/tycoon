// Trees, rocks and undergrowth of the shared library. One palette per game; each plant leans a little towards
// warm or cool, light or dark, from the place where it stands. Leaves are single faces drawn on both sides.
Shader "Mobile Tycoon/Park Landscape"
{
    Properties { [NoScaleOffset] _MainTex ("Palette", 2D) = "white" {} _Vary ("Variation", Range(0,.3)) = .1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Leaf vertex:vert addshadow noforwardadd nolightmap nodynlightmap
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex;
        half _Vary;
        struct Input { float2 uv_MainTex; half3 lean; half facing : VFACE; };
        half4 LightingLeaf (SurfaceOutput s, half3 dir, half atten)
        {
            half d = saturate(dot(s.Normal, dir) * s.Gloss);
            return half4(s.Albedo * _LightColor0.rgb * (d * atten), 1);
        }
        float draw (float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float2 at = float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m23);
            half own = draw(floor(at * 7.3)) - .5, field = sin(at.x * .061 + 1.3) * sin(at.y * .053);
            // Two neighbours of one kind never have the same green: lighter or darker, warmer or cooler.
            o.lean = 1 + _Vary * ((own * 1.9 + field * .55) + half3(1.7, .35, -1.3) * (draw(floor(at * 5.1) + 17) - .5));
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * IN.lean;
            o.Gloss = IN.facing > 0 ? 1 : -1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
