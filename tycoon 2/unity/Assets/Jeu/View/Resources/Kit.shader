// Quatre passes : maillages à facettes avec ombres douces, carte d'ombre, halos, neige.
// Les couleurs sont calculées telles quelles, comme dans la page web : le projet est en espace gamma.
Shader "Vallee/Kit"
{
    SubShader
    {
        Cull Off
        Pass
        {
            Name "Maillage"
            ZWrite On ZTest LEqual Blend Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Kit.cginc"
            UNITY_DECLARE_SHADOWMAP(_Shadow);
            float4 _Sun, _SunCol, _Sky, _Bounce;
            float _Texel;
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 col : TEXCOORD2; float3 s : TEXCOORD3; nointerpolation float kind : TEXCOORD4; };
            V vert(uint id : SV_VertexID, uint which : SV_InstanceID)
            {
                Vertex v = _Vertices[id];
                Item i = _Items[which];
                V o;
                float3 w = Turn(v.p * i.b.xyz, i) + i.a.xyz;
                float4 tone = Tone(v.c);
                float k = floor(tone.a * 4. + .5);
                o.w = w;
                o.n = normalize(Turn(Normal(v.n) / i.b.xyz, i));
                o.kind = k;
                o.col = (k == 1. || k == 3.) ? tone.rgb * i.c.rgb : tone.rgb;
                o.pos = Seen(w, 0);
                float3 q = w + o.n * .09 - _SC.xyz;
                o.s = float3(dot(_SR.xyz, q), dot(_SU.xyz, q), dot(_SF.xyz, q) / 120.) / float3(_Size, _Size, 1.) * .5 + .5;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y); }
            float Lit(float2 uv, float z)
            {
                #if UNITY_REVERSED_Z
                z = 1. - z;
                #endif
                return UNITY_SAMPLE_SHADOW(_Shadow, float3(uv, z));
            }
            float4 frag(V i) : SV_Target
            {
                if (i.kind >= 2. && i.kind < 4.) return float4(lerp(i.col * .94, min(i.col * 1.12 + .04, 1.), _Night), 1.);
                float3 n = normalize(i.n);
                float l = max(0., dot(n, _Sun.xyz)), sh = 1.;
                if (l > 0. && i.s.x > 0. && i.s.x < 1. && i.s.y > 0. && i.s.y < 1.)
                {
                    float d = .75 * _Texel, z = i.s.z - .0009;
                    sh = (Lit(i.s.xy + float2(-d, -d), z) + Lit(i.s.xy + float2(d, -d), z) + Lit(i.s.xy + float2(-d, d), z) + Lit(i.s.xy + float2(d, d), z)) * .25;
                }
                float3 c = i.col;
                if (i.kind == 4.)
                {
                    c *= .965 + .05 * Noise(i.w.xz * .35) + .02 * Noise(i.w.xz * 1.7);
                    float s = Hash(floor(i.w.xz * 7.));
                    if (s > .985) c += .10 * (.5 + .5 * sin(_Clock * 1.7 + s * 4000.)) * (sh * .7 + .3);
                }
                float3 light = lerp(_Bounce.rgb, _Sky.rgb, n.y * .5 + .5) + _SunCol.rgb * l * sh;
                return float4(c * light, 1.);
            }
            ENDCG
        }
        Pass
        {
            Name "Ombre"
            ZWrite On ZTest LEqual Blend Off ColorMask 0
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Kit.cginc"
            float4 vert(uint id : SV_VertexID, uint which : SV_InstanceID) : SV_POSITION
            {
                Item i = _Items[which];
                float3 q = Turn(_Vertices[id].p * i.b.xyz, i) + i.a.xyz - _SC.xyz;
                return Clip(dot(_SR.xyz, q) / _Size, dot(_SU.xyz, q) / _Size, dot(_SF.xyz, q) / 120.);
            }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
        // Lumières chaudes posées au sol, visibles à la tombée du jour.
        Pass
        {
            Name "Halo"
            ZWrite Off ZTest LEqual Blend One One
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Kit.cginc"
            struct V { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float4 t : TEXCOORD1; };
            V vert(uint id : SV_VertexID, uint which : SV_InstanceID)
            {
                static const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
                Item i = _Items[which];
                V o;
                o.p = corners[id % 6];
                o.t = i.c;
                o.pos = Seen(i.a.xyz + float3(o.p.x, 0, o.p.y) * i.a.w, .004);
                return o;
            }
            float4 frag(V i) : SV_Target { float r = 1. - min(1., length(i.p)); return float4(i.t.rgb * r * r * i.t.a * _Night, 0.); }
            ENDCG
        }
        Pass
        {
            Name "Neige"
            ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Kit.cginc"
            float _Pixel;
            float4 _Screen;
            struct V { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float a : TEXCOORD1; };
            float H(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            V vert(uint id : SV_VertexID)
            {
                static const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
                float i = id / 6, a = H(i), b = H(i + .37), c = H(i + .71), s = .5 + .5 * c;
                float2 q = float2(a + sin(_Clock * .4 + i) * .012 + _Clock * .008, b - _Clock * (.022 + .03 * c));
                q -= float2(dot(_R.xyz, _C.xyz) / _Half.x, dot(_U.xyz, _C.xyz) / _Half.y) * .5 * s;
                q = frac(q) * 2. - 1.;
                V o;
                o.p = corners[id % 6];
                o.a = .35 + .5 * c;
                q = q * 1.04 + o.p * (2. + 3.4 * c) * _Pixel / _Screen.xy;
                o.pos = Clip(q.x, q.y, -.5);
                return o;
            }
            float4 frag(V i) : SV_Target { float r = 1. - min(1., length(i.p)); return float4(1, 1, 1, 1) * min(1., r * 1.6) * i.a; }
            ENDCG
        }
    }
}
