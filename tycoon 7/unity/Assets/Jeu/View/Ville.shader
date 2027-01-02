// Port du shader de js/view/gl.js : instances, une ombre portée douce, matières jouées ici.
// Tout reste dans le repère du web ; les matrices arrivent déjà converties pour la carte graphique.
// Les couleurs sortent en sRGB, comme sur le web (projet en espace gamma).
Shader "Jeu/Ville"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"
        struct Sommet { float3 p; uint n; uint c; uint e; float2 uv; };
        struct Exemplaire { float4 pos, ech, anim; uint4 t; };
        StructuredBuffer<Sommet> _Sommets; StructuredBuffer<Exemplaire> _Instances; int _Debut;
        float4x4 _Vp, _VpOmbre, _Ombre; float _Temps; float3 _Marque, _Feuille;
        struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 c : TEXCOORD1; float3 w : TEXCOORD2; float3 o : TEXCOORD3; float2 uv : TEXCOORD4; nointerpolation int m : TEXCOORD5; nointerpolation float2 lit : TEXCOORD6; };
        float4 Octets(uint v) { return float4(v & 255, v >> 8 & 255, v >> 16 & 255, v >> 24) / 255.; }
        float Signe(uint v) { return max((v > 127 ? (float)v - 256. : (float)v) / 127., -1.); }

        V Preparer(uint iv, uint ii, float4x4 vp)
        {
            Sommet s = _Sommets[iv]; Exemplaire i = _Instances[ii + _Debut]; V o;
            int m = (int)(s.c >> 24); float3 p = s.p, n = float3(Signe(s.n & 255), Signe(s.n >> 8 & 255), Signe(s.n >> 16 & 255)); float b = s.e & 255, pivot = s.e >> 8 & 255, souple = s.e >> 24;
            if (b > .5 && b < 5.)                               // bras et jambes : un seul angle, calculé ici
            {
                float cote = (b < 1.5 || b > 3.5) ? 1. : -1., a = sin(i.anim.x) * i.anim.y * cote;
                if (b < 2.5) a = lerp(a * .8, i.anim.z < 1.5 ? -2.75 + sin(_Temps * 9. + b) * .25 : -1.15, step(.5, i.anim.z));
                if (b < 2.5 && i.anim.w > 0.) a = ((b < 1.5 ? floor(i.anim.w * .001) : fmod(i.anim.w, 1000.)) - 400.) * .01;   // un geste à soi
                float py = pivot * .01, c1 = cos(a), s1 = sin(a), y = p.y - py;
                p.yz = float2(py + y * c1 - p.z * s1, y * s1 + p.z * c1); n.yz = float2(n.y * c1 - n.z * s1, n.y * s1 + n.z * c1);
            }
            if (i.anim.y > 0.) p.y += abs(sin(i.anim.x)) * .05 * min(1., i.anim.y);
            // une échelle négative (barrière) garde le diviseur du web : au moins .001
            p *= i.ech.xyz; n /= max(i.ech.xyz, .001);
            float c = cos(i.pos.w), d = sin(i.pos.w);
            p.xz = float2(p.x * c + p.z * d, p.z * c - p.x * d); n.xz = float2(n.x * c + n.z * d, n.z * c - n.x * d);
            float3 w = p + i.pos.xyz;
            if (m == 3) w.xz += sin(_Temps * 1.3 + i.pos.x * .4 + i.pos.z * .3) * souple * .0006 * float2(1., .6);
            if (m == 15) w.y += sin(_Temps * 3. + w.x * 2.) * .06;
            o.c = Octets(s.c).rgb; float4 t0 = Octets(i.t.x);
            if (m == 2) o.c *= _Marque; else if (m == 3) o.c *= lerp(_Feuille, t0.rgb, t0.a);
            else if (m == 5) o.c *= t0.rgb; else if (m == 6) o.c *= Octets(i.t.y).rgb; else if (m == 7) o.c *= Octets(i.t.z).rgb; else if (m == 8) o.c *= Octets(i.t.w).rgb;
            o.n = n; o.w = w; o.uv = s.uv; o.m = m; o.lit = float2(i.ech.w, souple / 255.);
            o.o = mul(_Ombre, float4(w + normalize(n) * .06, 1.)).xyz;
            o.pos = mul(vp, float4(w, 1.)); return o;
        }
        Texture2D _Signes; SamplerState sampler_Signes;
        float4 Panneau(float2 uv) { return _Signes.Sample(sampler_Signes, float2(uv.x, 1. - uv.y)); }
        ENDHLSL

        Pass
        {
            Name "SCENE"
            HLSLPROGRAM
            #pragma vertex S
            #pragma fragment P
            UNITY_DECLARE_SHADOWMAP(_Carte);
            float3 _Soleil, _Lumiere, _Ciel, _Sol, _Oeil; float _Nuit, _Force;
            V S(uint iv : SV_VertexID, uint ii : SV_InstanceID) { return Preparer(iv, ii, _Vp); }
            float h(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float bruit(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + float2(1, 1)), f.x), f.y); }
            float Lire(float3 p)
            {
                #if defined(UNITY_REVERSED_Z)
                p.z = 1. - p.z;
                #endif
                return UNITY_SAMPLE_SHADOW(_Carte, p);
            }
            float ombre(float3 o)
            {
                float3 p = o * .5 + .5; if (p.x < 0. || p.x > 1. || p.y < 0. || p.y > 1. || p.z > 1.) return 1.;
                float t = 1.2 / 2048.; p.z -= .0006;
                return (Lire(p + float3(-t, -t * .4, 0)) + Lire(p + float3(t * .4, -t, 0)) + Lire(p + float3(t, t * .4, 0)) + Lire(p + float3(-t * .4, t, 0))) * .25;
            }
            float4 P(V v) : SV_Target
            {
                float3 n = normalize(v.n), c = v.c, feu = 0.; float brill = 0.; int m = v.m;
                if (m == 9) { float4 s = Panneau(v.uv); clip(s.a - .35); c = s.rgb; feu = c * _Nuit * .35; }
                if (m == 11) { float g = bruit(v.w.xz * .13) * .55 + bruit(v.w.xz * .9) * .3 + h(floor(v.w.xz * 9.)) * .15; c *= .86 + g * .26; }
                if (m == 12) c *= .93 + bruit(v.w.xz * 2.2) * .08 + h(floor(v.w.xz * 14.)) * .05;
                if (m == 13) { float2 q = v.w.xz / float2(1.25, .8); q.x += (floor(q.y) - 2. * floor(floor(q.y) / 2.)) * .5; float2 f = abs(frac(q) - .5); c *= .955 + h(floor(q)) * .075 - step(.47, max(f.x, f.y)) * .05; }
                c = pow(max(c, 0.), 2.2);
                if (m == 1)
                {
                    float occupe = step(v.lit.y, v.lit.x) * step(.001, v.lit.x);
                    c = lerp(float3(.10, .19, .27), float3(.42, .62, .74), clamp(.35 + bruit(v.w.xy * .5 + v.w.z * .3) * .7, 0., 1.));
                    feu = occupe * _Nuit * float3(1.9, 1.15, .45) * (.65 + v.lit.y * .5); brill = .35; c = lerp(c, c * .35, _Nuit);
                }
                if (m == 4)
                {
                    float q = bruit(v.w.xz * .55 + _Temps * float2(.18, .11)) + bruit(v.w.xz * 1.3 - _Temps * float2(.21, .16)) * .6;
                    c = lerp(float3(.035, .23, .33), float3(.10, .44, .50), q * .6); brill = smoothstep(1.12, 1.32, q) * .8; n = float3(0, 1, 0);
                }
                if (m == 10) feu = c * (.25 + _Nuit * 2.2);
                float o = ombre(v.o), d = max(dot(n, _Soleil), 0.);
                float3 lum = _Lumiere * d * o + lerp(_Sol, _Ciel, n.y * .5 + .5);
                float bas = m == 11 || m == 12 || m == 13 || m == 4 ? 1. : .8 + .2 * smoothstep(0., 1.6, v.w.y);
                float3 r = c * lum * bas + feu;
                float3 hv = normalize(_Soleil + _Oeil); r += _Lumiere * brill * (.12 + pow(max(dot(n, hv), 0.), 40.)) * o;
                r = r * _Force; r = r * (1. + r * .16) / (1. + r * .24); r = pow(max(r, 0.), 1. / 2.2);
                float g = dot(r, float3(.3, .59, .11)); return float4(lerp(float3(g, g, g), r, 1.12), 1.);
            }
            ENDHLSL
        }
        Pass
        {
            Name "OMBRE"
            ColorMask 0
            Offset 1.6, 2
            HLSLPROGRAM
            #pragma vertex S
            #pragma fragment P
            V S(uint iv : SV_VertexID, uint ii : SV_InstanceID) { return Preparer(iv, ii, _VpOmbre); }
            float4 P(V v) : SV_Target { if (v.m == 9) clip(Panneau(v.uv).a - .35); return 0; }
            ENDHLSL
        }
        // Halos des lampadaires et des phares : de la lumière ajoutée au sol.
        Pass
        {
            Name "HALO"
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex S
            #pragma fragment P
            struct H { float4 p, c; };
            StructuredBuffer<H> _Halos; float _Nuit;
            struct W { float4 pos : SV_POSITION; float2 q : TEXCOORD0; nointerpolation float4 c : TEXCOORD1; };
            W S(uint iv : SV_VertexID, uint ii : SV_InstanceID)
            {
                H i = _Halos[ii]; uint k = iv < 3 ? iv : 6 - iv; float2 q = float2(k & 1, k >> 1 & 1) * 2. - 1.; W o; o.q = q; o.c = float4(i.c.rgb * _Nuit, i.c.a);
                float2 d = float2(sin(i.c.a), cos(i.c.a)), w = i.c.a > 9. ? q * i.p.w : (d * (q.y * .5 + .5) * 1.9 + float2(d.y, -d.x) * q.x * .62) * i.p.w;
                o.pos = mul(_Vp, float4(i.p.x + w.x, i.p.y, i.p.z + w.y, 1.)); return o;
            }
            float4 P(W v) : SV_Target { float a = v.c.a > 9. ? max(0., 1. - length(v.q)) : max(0., 1. - abs(v.q.x) * 1.1) * smoothstep(1., -.6, v.q.y) * smoothstep(-1., -.8, v.q.y); return float4(v.c.rgb * a * a, 0.); }
            ENDHLSL
        }
    }
}
