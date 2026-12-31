// Dessine la planche des lettres : première ligne de l'image en v = 0, comme la texture du jeu web.
Shader "THOCK/Lettre"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) {
                V o; o.uv = uv; float2 c = p.xy/512. - 1.;
                #if UNITY_UV_STARTS_AT_TOP
                c.y = -c.y;
                #endif
                o.pos = float4(c, .5, 1.); return o;
            }
            float4 frag(V v) : SV_Target { return tex2D(_MainTex, v.uv).a; }
            ENDCG
        }
    }
}
