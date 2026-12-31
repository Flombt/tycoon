// Dessine un aplat ou les lettres d'une police dans la planche des enseignes.
Shader "Jeu/Enseigne"
{
    Properties { _MainTex ("Lettres", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex S
            #pragma fragment P
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Lettres;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            V S(A a) { V o; o.p = UnityObjectToClipPos(a.p); o.c = a.c; o.uv = a.uv; return o; }
            float4 P(V v) : SV_Target { return float4(v.c.rgb, v.c.a * (_Lettres > .5 ? tex2D(_MainTex, v.uv).a : 1.)); }
            ENDHLSL
        }
    }
}
