// Halo lumineux et image finale : BRIGHT, BLUR et FINAL de js/view/gl.js.
Shader "THOCK/Halo"
{
    CGINCLUDE
    #pragma target 4.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _Tex, _Bloom; float4 _Dir;
    struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    V vert(uint i : SV_VertexID) {
        V o; o.uv = float2((i << 1) & 2, i & 2); float2 p = o.uv*2. - 1.;
        #if UNITY_UV_STARTS_AT_TOP
        p.y = -p.y;
        #endif
        o.pos = float4(p, 0., 1.); return o;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            float4 frag(V v) : SV_Target { float4 c = tex2D(_Tex, v.uv); return float4(c.rgb*c.a, 1.); }
            ENDCG }
        Pass { CGPROGRAM
            float4 frag(V v) : SV_Target {
                float3 c = tex2D(_Tex, v.uv).rgb*.2;
                for (int i = 1; i < 6; i++) { float w = .16*exp(-float(i*i)/11.)*1.05; c += (tex2D(_Tex, v.uv + _Dir.xy*float(i)*1.5).rgb + tex2D(_Tex, v.uv - _Dir.xy*float(i)*1.5).rgb)*w; }
                return float4(c, 1.);
            }
            ENDCG }
        Pass { CGPROGRAM
            float4 frag(V v) : SV_Target {
                float3 c = tex2D(_Tex, v.uv).rgb, b = tex2D(_Bloom, v.uv).rgb; c = 1. - (1. - c)*(1. - b*(.75 + .5*_Dir.x));
                c *= 1. - smoothstep(.45, .95, distance(v.uv, float2(.5, .5)))*.22; return float4(c, 1.);
            }
            ENDCG }
    }
}
