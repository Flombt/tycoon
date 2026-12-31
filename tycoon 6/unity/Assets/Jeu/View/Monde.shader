// Port des shaders de js/view/gl.js : mêmes formules, mêmes constantes. À lire à côté de l'original.
// Passe 0 : objets répétés. Passe 1 : leur ombre. Passe 2 : le sol, entièrement peint ici.
Shader "Trone/Monde"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off ZWrite On ZTest Less

        CGINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"

        struct Sommet { float4 pm, n, c; };
        struct Pose { float4 a, b, c, t; };
        StructuredBuffer<Sommet> _Sommets;
        StructuredBuffer<Pose> _Poses;
        float4 _SunX, _SunY, _SunZ;
        float3 _L, _Eye;
        float _Temps;

        float3 soleil(float3 w) { float4 p = float4(w, 1); return float3(dot(_SunX, p), dot(_SunY, p), dot(_SunZ, p)); }

        UNITY_DECLARE_SHADOWMAP(_Ombre);
        float shadow(float3 s, float bias)
        {
            float3 p = s * .5 + .5;
            if (p.x < 0. || p.x > 1. || p.y < 0. || p.y > 1. || p.z > 1.) return 1.;
            p.z -= bias;
            #if UNITY_UV_STARTS_AT_TOP
            p.y = 1. - p.y;
            #endif
            #if UNITY_REVERSED_Z
            p.z = 1. - p.z;
            #endif
            float t = 1. / 2048., a = 0.;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) a += UNITY_SAMPLE_SHADOW(_Ombre, float3(p.xy + float2(x, y) * t * 1.15, p.z)).r;
            return a / 9.;
        }
        float3 lit(float3 c, float d, float up) { return c * (lerp(float3(.50, .57, .76), float3(1.09, 1.03, .94), d) + float3(.05, .07, .10) * up); }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 s : TEXCOORD2; nointerpolation float m : TEXCOORD3; float3 c : TEXCOORD4; float f : TEXCOORD5; };
            V vert(uint v : SV_VertexID, uint i : SV_InstanceID)
            {
                Sommet S = _Sommets[v]; Pose I = _Poses[i]; float4 p = float4(S.pm.xyz, 1.); float3 n = S.n.xyz;
                V o; float3 w = float3(dot(I.a, p), dot(I.b, p), dot(I.c, p));
                o.n = float3(dot(I.a.xyz, n), dot(I.b.xyz, n), dot(I.c.xyz, n));
                o.w = w; o.m = S.pm.w; o.c = S.pm.w > 4.5 ? S.c.rgb * I.t.rgb : S.c.rgb; o.f = I.t.a; o.s = soleil(w); o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.));
                return o;
            }
            float4 frag(V v) : SV_Target
            {
                float3 n = normalize(v.n); if (dot(n, _Eye) < 0.) n = -n;
                float nl = max(dot(n, _L), 0.), d = smoothstep(0., .62, nl); d *= shadow(v.s, .0016 + .002 * (1. - nl));
                float3 h = normalize(_L + _Eye), r = reflect(-_Eye, n);
                float s = max(dot(n, h), 0.), m = v.m > 4.5 ? v.m - 5. : v.m, fr = pow(1. - max(dot(n, _Eye), 0.), 3.);
                float3 c = lit(v.c, d, n.y * .5 + .5);
                if (m > .5 && m < 1.5) c += float3(1., .98, .95) * (pow(s, 70.) * .75 * (.25 + .75 * d) + fr * .16 + smoothstep(.55, .95, r.y) * .07);
                else if (m > 1.5 && m < 2.5) c = v.c * (.52 + .42 * smoothstep(-.25, .75, r.y) + .28 * d) + float3(1., .95, .8) * pow(s, 38.) * .75 * (.3 + .7 * d);
                else if (m > 2.5 && m < 3.5) c = v.c * 1.04;
                else if (m > 3.5) c = lerp(c, float3(.86, .97, 1.), .18 + .2 * sin(v.w.x * 5. + v.w.z * 4. + v.w.y * 7. - _Temps * 5.)) + pow(s, 40.) * .5;
                return float4(lerp(c, float3(1., .95, .72), v.f), 1.);
            }
            ENDCG
        }

        Pass
        {
            Offset 1.6, 3
            ColorMask 0
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(uint v : SV_VertexID, uint i : SV_InstanceID) : SV_POSITION
            {
                Pose I = _Poses[i]; float4 p = float4(_Sommets[v].pm.xyz, 1.);
                float3 s = soleil(float3(dot(I.a, p), dot(I.b, p), dot(I.c, p)));
                #if UNITY_REVERSED_Z
                s.z = .5 - .5 * s.z;
                #elif !defined(SHADER_API_GLCORE) && !defined(SHADER_API_GLES3)
                s.z = .5 + .5 * s.z;
                #endif
                return float4(s, 1.);
            }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define RECTS 34
            float4 _Aire, _Rect[RECTS], _Tone[RECTS], _Cour;
            float _Portes[7], _Px;
            int _Nombre;
            #define LIEUX 12
            float4 _Lieu[LIEUX], _Genre[LIEUX];
            struct V { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 s : TEXCOORD1; };
            V vert(uint v : SV_VertexID)
            {
                uint k = v < 3u ? v : v == 3u ? 2u : v == 4u ? 1u : 3u; V o; float2 q = float2((k & 1u) != 0u ? 1. : -1., (k & 2u) != 0u ? 1. : -1.); o.p = _Aire.xy + q * _Aire.zw; float3 w = float3(o.p.x, 0., o.p.y); o.s = soleil(w); o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.)); return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            float box(float2 p, float4 r, float k) { float2 q = abs(p - r.xy) - r.zw + k; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - k; }
            float road(float2 p) { p.x = abs(p.x); return p.x < 34. ? abs(p.y + 18.) : p.y > -42. ? abs(length(p - float2(34., -42.)) - 24.) : abs(p.x - 58.); }
            float along(float2 p) { float x = abs(p.x); return x < 34. ? p.x : p.y > -42. ? sign(p.x) * (34. + atan2(x - 34., p.y + 42.) * 24.) : sign(p.x) * (34. + 37.7 - (p.y + 42.)); }
            float in_(float d) { return clamp(.5 - d / _Px, 0., 1.); }
            float4 frag(V v) : SV_Target
            {
                float2 p = v.p; float n = noise(p * .13) * .65 + noise(p * .45) * .35; int i;
                float3 c = lerp(float3(.475, .690, .275), float3(.585, .785, .345), smoothstep(.25, .75, n)); c *= .985 + .03 * step(.5, frac((p.x + p.y * .35) * .11));
                float tuft = hash(floor(p * 2.6)); c *= 1. - .05 * step(.93, tuft);
                for (i = 0; i < LIEUX; i++)      // lac, carrière d'argile, champs, prés, village : des repères quand on recule
                {
                    float4 l = _Lieu[i]; float g = _Genre[i].x; float2 q = p - l.xy; if (abs(q.x) > l.z + 6. || abs(q.y) > l.w + 6.) continue;
                    q = float2(q.x * _Genre[i].y + q.y * _Genre[i].z, q.y * _Genre[i].y - q.x * _Genre[i].z);
                    float d = (length(q / l.zw) - 1.) * min(l.z, l.w) + (noise(p * .4) - .5) * 2.4, b = box(q, float4(0., 0., l.zw), .9);
                    if (g < 1.5) { c = lerp(c, float3(.93, .88, .69), in_(d - 1.1)); float3 e = lerp(float3(.36, .80, .93), float3(.20, .58, .84), smoothstep(-.4, -5., d)); e += .07 * smoothstep(.75, 1., sin(q.y * 2.2 + sin(q.x * .7 + _Temps * .6) * 1.6 - _Temps * .8)); c = lerp(c, e, in_(d)); }
                    else if (g < 2.5) { float e = floor(-d / 2.1), k = frac(-d / 2.1); float3 a = lerp(float3(.88, .68, .50), float3(.70, .45, .32), saturate(e / 4.)); a *= 1. - .16 * smoothstep(.22, .0, k); c = lerp(c, a * (.96 + .07 * noise(p * 1.7)), in_(d)); }
                    else if (g < 3.5) { float k = smoothstep(.42, .58, abs(frac(q.x / 1.5) - .5) * 2.); c = lerp(c, lerp(float3(.63, .45, .31), float3(.53, .37, .25), k), in_(b)); }
                    else if (g < 4.5) { float k = smoothstep(.42, .58, abs(frac(q.x / 2.1) - .5) * 2.); c = lerp(c, lerp(float3(.95, .82, .43), float3(.89, .73, .34), k) * (.97 + .05 * noise(p * 3.)), in_(b)); }
                    else if (g < 5.5) { float3 a = lerp(float3(.70, .85, .41), float3(.77, .88, .47), noise(p * .6)); float2 k = floor(p * 1.4); a = lerp(a, hash(k + 7.) < .5 ? float3(1., .95, .70) : float3(.98, .78, .86), step(.90, hash(k)) * step(length(frac(p * 1.4) - .5), .26)); c = lerp(c, a, in_(d)); }
                    else c = lerp(c, float3(.93, .87, .75) * (.97 + .05 * hash(floor(p / 1.3))), in_(b));
                }
                float slab = 1e3, yard = box(p, _Cour, 1.2), rd = road(p) - 3.35;
                for (i = 0; i < _Nombre; i++) slab = min(slab, box(p, _Rect[i], 1.1));
                float all_ = min(slab, min(yard, rd)); c = lerp(c, float3(.70, .80, .46), in_(all_ - .75) * .55);
                c = lerp(c, float3(.965, .925, .835), in_(min(yard, rd) - .34));
                float3 a = float3(.392, .427, .482) * (.97 + .06 * noise(p * 2.)); c = lerp(c, a, in_(min(yard, rd)));
                float t = along(p), w = .07;
                if (rd < 0. && yard > .4)
                {
                    c = lerp(c, float3(.97, .96, .90), in_(abs(rd + 3.35) - w) * step(.5, frac(t / 3.2)) * step(.3, yard)); c = lerp(c, float3(.97, .96, .90), in_(abs(rd + .42) - .05) * .75);
                }
                if (yard < -.6)      // la cour : une ligne entre l'entrée et la sortie, des flèches dans le sens de chacune
                {
                    float3 e = float3(.97, .96, .90); c = lerp(c, e, in_(abs(p.y + 9.95) - .06) * step(.4, frac(p.x / 2.2)) * step(-17., p.x) * step(p.x, 14.) * .85);
                    float2 q = float2(frac((p.x + 2.) / 9.) * 9. - 4.5, min(abs(p.y + 8.3), abs(p.y + 11.6))); float k = min(max(q.y - .09, abs(q.x - .5) - .8), max(q.y - (q.x + 1.2) * .7, q.x + .3)); if (p.x > -11. && p.x < 14.) c = lerp(c, e, in_(k) * .8);
                }
                for (i = 0; i < 7; i++)
                {
                    float x = _Portes[i]; if (x < -50.) continue;
                    float3 y = i == 6 ? float3(.55, .85, 1.) : float3(1., .80, .27); float side = max(abs(abs(p.x - x) - 1.55) - .07, abs(p.y + 4.3) - 2.5); c = lerp(c, y, in_(side));
                    float2 q = float2(abs(p.x - x), p.y + 7.7); c = lerp(c, y, in_(max(abs(q.y + q.x * .8) - .12, q.x - .55)) * .9);
                }
                if (slab < 1.)
                {
                    c = lerp(c, float3(.985, .955, .885), in_(slab - .30));
                    for (i = 0; i < _Nombre; i++)
                    {
                        float d = box(p, _Rect[i], 1.);
                        if (d < .2)
                        {
                            float3 k = _Tone[i].rgb; float2 g = floor(p / 1.25); float s = g.x + g.y; k *= 1. - .028 * (s - 2. * floor(s / 2.));
                            k = lerp(k, 1., in_(abs(d + .22) - .055) * .55 * _Tone[i].a); c = lerp(c, k, in_(d));
                        }
                    }
                }
                c = lit(c, lerp(.0, .93, shadow(v.s, .0012)), .6); return float4(c, 1.);
            }
            ENDCG
        }
    }
}
