Shader "Tycoon/FlightDeck"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct app { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 baseCol : COLOR0;
                half3 normal : TEXCOORD0;
                SHADOW_COORDS(1)
            };
            v2f vert(app v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.baseCol = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.baseCol = GammaToLinearSpace(o.baseCol);
                #endif
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 sky = lerp(half3(.34,.38,.45), half3(.71,.79,.92), .5 + .5*n.y);
                half d = saturate(dot(n,_WorldSpaceLightPos0.xyz)) * SHADOW_ATTENUATION(i);
                return fixed4(i.baseCol * (sky + .55 * d * _LightColor0.rgb), 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
