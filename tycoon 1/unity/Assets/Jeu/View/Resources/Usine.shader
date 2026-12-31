// Port des shaders de js/view/gl.js. Passe 0 : couleur. Passe 1 : profondeur vue du soleil. Passe 2 : enseignes.
// Les matrices suivent la convention du web (z de -1 à 1, y vers le haut) ; Clip() les adapte à la carte graphique.
Shader "Usine/Monde"
{
    CGINCLUDE
    #pragma target 4.5
    #include "UnityCG.cginc"
    #include "HLSLSupport.cginc"
    float4x4 _View, _Sun; float _Clock; int _Base;
    struct One { float4 a, b, t; };
    StructuredBuffer<One> _Ones;

    float4 Clip(float4 c)
    {
        #if UNITY_UV_STARTS_AT_TOP
        c.y = -c.y;
        #endif
        #if UNITY_REVERSED_Z
        c.z = (c.w - c.z) * .5;
        #endif
        return c;
    }
    float3 Turn(float3 v, One o)
    {
        float s = sin(o.a.w), k = cos(o.a.w);
        v = float3(v.x * k - v.y * s, v.x * s + v.y * k, v.z);
        return float3(v.x * o.b.x - v.z * o.b.y, v.y, v.x * o.b.y + v.z * o.b.x);
    }
    float3 World(float3 p, float sway, One o)
    {
        float3 w = Turn(p * o.b.zwz, o) + o.a.xyz;
        w.x += sway * .09 * sin(_Clock * 1.6 + w.x * .7 + w.z * .4);          // feuillages
        return w;
    }
    ENDCG

    SubShader
    {
        Cull Off ZTest LEqual ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            UNITY_DECLARE_SHADOWMAP(_Map);
            float3 _Light, _Eye; float _Shade;
            struct A { float3 p : POSITION; float4 n : NORMAL; float4 c : COLOR; float4 m : TEXCOORD0; uint id : SV_InstanceID; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 c : TEXCOORD2; float3 s : TEXCOORD3; float3 m : TEXCOORD4; };
            V vert(A i)
            {
                One o = _Ones[_Base + i.id];
                V v;
                v.w = World(i.p, i.m.w, o);
                v.n = normalize(Turn(i.n.xyz / o.b.zwz, o));
                v.c = lerp(i.c.rgb, o.t.rgb, i.m.x);
                v.m = float3(i.m.y + o.t.a, i.m.z, i.m.x);
                v.s = mul(_Sun, float4(v.w + v.n * .035, 1)).xyz;
                v.pos = Clip(mul(_View, float4(v.w, 1)));
                return v;
            }
            float Lit(float3 vs)
            {
                float3 q = vs * .5 + .5;
                if (q.x < 0 || q.y < 0 || q.x > 1 || q.y > 1 || q.z > 1) return 1;
                float z = q.z - .0012, s = 0;
                #if UNITY_REVERSED_Z
                z = 1 - z;
                #endif
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += UNITY_SAMPLE_SHADOW(_Map, float3(q.xy + float2(i, j) * (1.1 / 2048), z));
                return s / 9;
            }
            float4 frag(V v) : SV_Target
            {
                float3 n = normalize(v.n), base = pow(max(v.c, 0), 2.2);
                float lit = Lit(v.s);
                float d = max(0, dot(n, _Light)), s = d > 0 ? lerp(1, lit, _Shade) : 0;
                float3 sky = lerp(float3(.40, .38, .40), float3(.46, .56, .74), n.y * .5 + .5);
                float ground = lerp(.86, 1, smoothstep(0, 1.1, v.w.y + n.y * 2));
                float3 k = base * (sky * ground + float3(1.16, 1.02, .82) * d * s);
                float3 h = normalize(_Light - _Eye);
                k += v.m.y * (.9 * pow(max(0, dot(n, h)), 46) * s + float3(.16, .2, .26) * pow(1 - max(0, dot(n, -_Eye)), 3) + float3(.05, .07, .1) * smoothstep(.2, .9, n.y));
                k = lerp(k, base * 1.9, saturate(v.m.x));
                k = k * (1 + k * .05) / (1 + k * .34);                        // épaule douce : les blancs gardent du modelé
                return float4(pow(max(k * 1.04, 0), 1 / 2.2), 1);
            }
            ENDCG
        }

        Pass
        {
            Offset 1.6, 2
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float3 p : POSITION; float4 m : TEXCOORD0; uint id : SV_InstanceID; };
            float4 vert(A i) : SV_POSITION { return Clip(mul(_Sun, float4(World(i.p, i.m.w, _Ones[_Base + i.id]), 1))); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Letters;                                              // lettres en champ de distance
            struct A { float3 p : POSITION; float2 u : TEXCOORD0; float4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 u : TEXCOORD0; float4 c : COLOR; };
            V vert(A i) { V v; v.pos = Clip(mul(_View, float4(i.p, 1))); v.u = i.u; v.c = i.c; return v; }
            float4 frag(V v) : SV_Target
            {
                float d = tex2D(_Letters, v.u).a, w = max(fwidth(d), 1e-4);
                float a = saturate((d - .5) / w + .5);
                clip(a - .04);
                return float4(v.c.rgb, a);
            }
            ENDCG
        }
    }
}
