// Les programmes graphiques du jeu web (js/view/gl.js), repris ligne à ligne.
// Tout est calculé et mélangé en valeurs d'écran dans une image à part, comme le fait un canevas web ;
// la dernière passe seule convertit pour l'affichage de Unity, réglé en lumière linéaire.
Shader "Orbitri/Station"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"

        struct Vertex { float3 pos, nor, col; float mat; };
        struct Instance { float4 r0, r1, r2, tint; };
        StructuredBuffer<Vertex> _Vertices;
        StructuredBuffer<Instance> _Instances;
        int _Base;
        float4x4 _View, _Sun;

        // du repère du web (y vers le haut, profondeur −1..1) à celui de la carte graphique, image à l'endroit
        float4 Clip(float4 p)
        {
            #if UNITY_UV_STARTS_AT_TOP
            p.y = -p.y;
            #endif
            p.z = p.z * .5 + .5;
            #if UNITY_REVERSED_Z
            p.z = 1 - p.z;
            #endif
            return p;
        }
        float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        struct Quad { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        Quad Full(uint id : SV_VertexID) { Quad o; o.uv = float2(id & 1, id >> 1) * 2; o.pos = Clip(float4(o.uv * 2 - 1, 0, 1)); return o; }

        struct Solid { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0, nor : TEXCOORD1, col : TEXCOORD2; float mat : TEXCOORD3; float4 tint : TEXCOORD4; float3 sun : TEXCOORD5; };
        Solid Body(uint vid : SV_VertexID, uint iid : SV_InstanceID)
        {
            Vertex v = _Vertices[vid]; Instance m = _Instances[_Base + iid]; Solid o;
            float4 p = float4(v.pos, 1); float3 w = float3(dot(m.r0, p), dot(m.r1, p), dot(m.r2, p));
            o.wpos = w; o.nor = float3(dot(m.r0.xyz, v.nor), dot(m.r1.xyz, v.nor), dot(m.r2.xyz, v.nor)); o.col = v.col; o.mat = v.mat; o.tint = m.tint;
            o.sun = mul(_Sun, float4(w + o.nor * .03, 1)).xyz; o.pos = Clip(mul(_View, float4(w, 1)));
            return o;
        }
        float4 Shade(uint vid : SV_VertexID, uint iid : SV_InstanceID) : SV_POSITION
        {
            Instance m = _Instances[_Base + iid]; float4 p = float4(_Vertices[vid].pos, 1);
            return Clip(mul(_Sun, float4(dot(m.r0, p), dot(m.r1, p), dot(m.r2, p), 1)));
        }

        float3 _Light, _Eye, _Glow, _Ambient; float _Belt, _Alpha, _Move;
        UNITY_DECLARE_SHADOWMAP(_Shadow);
        float lightAt(float3 sun)
        {
            float3 q = sun * .5 + .5; if (q.x < .01 || q.x > .99 || q.y < .01 || q.y > .99 || q.z > 1) return 1;
            float s = 0, t = 1. / 2048.; q.z -= .0012;
            #if UNITY_REVERSED_Z
            q.z = 1 - q.z;
            #endif
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += UNITY_SAMPLE_SHADOW(_Shadow, q + float3(i * t, j * t, 0) * 1.15);
            return s / 9;
        }
        float rule(float v, float w) { float d = abs(frac(v + .5) - .5), a = fwidth(v); return 1 - smoothstep(w, w + a * 1.4, d); }
        // matière : 0..1 brillance, >1 lumière propre, -1 sol, -2 tapis (couleur = distance, travers, sens), -3 bord lumineux
        float4 Paint(Solid i) : SV_Target
        {
            float3 N = normalize(i.nor), V = -_Eye, base = i.col, glow = 0; float gloss = saturate(i.mat), alpha = _Alpha;
            // les dérivées se prennent hors des branches
            float s = i.col.r - _Belt * i.col.b * _Move, x = i.col.g, rib = rule(s * 3.2, .06), a = fwidth(s) / 2.1;
            float2 p = i.wpos.xz; float seam = max(rule(p.x / 2, .008), rule(p.y / 2, .008));
            if (dot(N, V) < 0) N = -N;
            if (i.mat < -2.5) { base = _Glow * .25; glow = _Glow * 1.5; }
            else if (i.mat < -1.5)
            {
                base = float3(.045, .055, .075); base *= 1 - .35 * rib;
                float chev = frac((s + abs(x) * .45) / 2.1);
                base = lerp(base, float3(.95, .55, .06), (smoothstep(0, a, chev) - smoothstep(.1, .1 + a, chev)) * step(abs(x), .42) * .85); gloss = .25;
            }
            else if (i.mat < -.5)
            {
                // sol : grandes dalles, usure légère, bandes peintes transmises par la couleur
                float2 c = floor(p / 2); float r = hash(c + 3);
                base = lerp(float3(.265, .305, .385), float3(.32, .355, .425), r);
                if (r > .93) base *= .86;
                base *= 1 - .22 * seam;
                float2 b = abs(frac(p / 2) - .5) * 2; float bolt = 1 - smoothstep(0, .05, abs(length(b - .88) - .03)); base *= 1 - .18 * bolt;
                float edge = i.col.r; base = lerp(base, base * .78, (1 - smoothstep(.25, .95, edge)) * .75);
                float band = smoothstep(.36, .42, edge) - smoothstep(.62, .68, edge), hz = step(.5, frac((p.x + p.y) * .55));
                base = lerp(base, lerp(float3(.13, .15, .2), float3(.92, .48, .05), hz), band * .8); gloss = .18;
            }
            else if (i.mat > 1) glow = i.col * (i.mat - 1);
            base *= i.tint.rgb;
            float l = dot(N, _Light), sh = l > 0 ? lightAt(i.sun) : 0, d = max(l, 0) * sh;
            float3 amb = lerp(float3(.17, .17, .25), _Ambient, N.y * .5 + .5);
            float ao = lerp(.72, 1, smoothstep(0, 1.1, i.wpos.y + (i.mat < -.5 ? 2 : 0)));
            float3 lit = base * (amb * ao + float3(1.22, 1.1, .93) * d);
            float3 H = normalize(_Light + V); lit += float3(1, .95, .85) * pow(max(dot(N, H), 0), lerp(12, 70, gloss)) * gloss * .75 * sh;
            float rim = pow(1 - max(dot(N, V), 0), 3); lit += _Glow * rim * .14 * (1 - gloss * .4);
            lit += glow + i.tint.a * (i.tint.rgb * .5 + .5);
            if (_Alpha < 1) { alpha = lerp(_Alpha, .85, rim); lit += float3(.5, .7, .8) * rim * .4; }
            lit = lit / (1 + max(max(lit.r, lit.g), lit.b) * .16) * 1.05;
            return float4(pow(max(lit, 0), .4545), alpha);
        }
        ENDHLSL

        Pass { Name "Plein" ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Body
            #pragma fragment Paint
            ENDHLSL }

        Pass { Name "Verre" ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Body
            #pragma fragment Paint
            ENDHLSL }

        Pass { Name "Ombre" ZWrite On ZTest LEqual ColorMask 0 Offset 1.5, 3
            HLSLPROGRAM
            #pragma vertex Shade
            #pragma fragment None
            float4 None() : SV_Target { return 0; }
            ENDHLSL }

        // La planète sous la station. _Dirt : 1 = orbite encombrée, 0 = ciel rendu.
        Pass { Name "Ciel" ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Full
            #pragma fragment Sky
            float2 _Size, _Pan; float _Clock, _Dirt, _Zoom; float3 _Sea, _Land, _Cloud, _Air, _Deep;
            float h3(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1, 0, 0)), f.x), lerp(h3(i + float3(0, 1, 0)), h3(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(h3(i + float3(0, 0, 1)), h3(i + float3(1, 0, 1)), f.x), lerp(h3(i + float3(0, 1, 1)), h3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { float a = .5, s = 0; for (int i = 0; i < 5; i++) { s += a * noise(p); p = p * 2.03 + 7.1; a *= .5; } return s; }
            float4 Sky(Quad i) : SV_Target
            {
                float2 p = (i.uv * _Size - _Size * .5) / min(_Size.x, _Size.y); p = p * _Zoom + _Pan;
                float2 c = float2(-.42, -.62); float R = 1.42; float2 q = (p - c) / R; float d = length(q);
                float3 sun = normalize(float3(.75, .55, .42)), col = 0; float cover = 0;
                if (d < 1)
                {
                    float3 n = float3(q, sqrt(1 - d * d)); float a = _Clock * .006, ca = cos(a), sa = sin(a);
                    float3 m = float3(n.x * ca + n.z * sa, n.y * .94 - n.z * .34 * ca, -n.x * sa + n.z * ca);
                    float h = fbm(m * 2.1 + 1.7), e = smoothstep(.50, .56, h);
                    float3 sea = lerp(_Deep, _Sea, smoothstep(.3, .52, h)), land = lerp(_Land, _Land * float3(1.35, 1.2, .9), smoothstep(.56, .72, h)); land = lerp(land, .92, smoothstep(.72, .9, abs(m.y) + h * .2));
                    float3 s = lerp(sea, land, e);
                    float cl = fbm(m * float3(3, 5.2, 3) + float3(_Clock * .008, 3, 0) + fbm(m * 4) * .7); cl = smoothstep(.52, .78, cl); s = lerp(s, _Cloud, cl * .88);
                    float day = dot(n, sun), lit = smoothstep(-.18, .55, day);
                    s *= lerp(.1, 1.12, lit); if (e < .5) s += float3(1, .85, .6) * pow(max(dot(reflect(-sun, n), float3(0, 0, 1)), 0), 22) * .1 * (1 - cl);
                    float city = step(.74, noise(m * 46)) * e * (1 - cl) * (1 - smoothstep(-.12, .12, day)); s += float3(1, .66, .25) * city * .5;
                    // brume de débris : ce que l'usine fait disparaître
                    float muck = fbm(m * float3(2.6, 7, 2.6) + float3(_Clock * .014, 0, 4)), veil = _Dirt * (.42 + .5 * smoothstep(.35, .7, muck));
                    s = lerp(s, float3(.36, .29, .27) * (.25 + .85 * lit), clamp(veil, 0, .9));
                    float air = pow(1 - n.z, 2.6); s = lerp(s, lerp(_Air, float3(.6, .42, .32), _Dirt * .65) * (.18 + lit), air * .85);
                    col = s; cover = 1;
                }
                float halo = exp(-max(d - 1, 0) * R * 8.5), side = smoothstep(-.7, .8, dot(normalize(q), normalize(sun.xy)));
                col += lerp(_Air, float3(.62, .42, .3), _Dirt * .65) * halo * (1 - cover) * (.16 + .85 * side);
                float neb = fbm(float3(p * 1.3, 2)); float3 deep = lerp(float3(.018, .028, .075), float3(.075, .05, .15), smoothstep(.35, .75, neb));
                col += deep * (1 - cover);
                return float4(pow(col, .4545), 1 - cover * .999 - halo * .6 * (1 - cover));
            }
            ENDHLSL }

        Pass { Name "Etoiles" ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Full
            #pragma fragment Stars
            sampler2D _Dome; float2 _Size, _Pan; float _Clock, _Ratio;
            float4 Stars(Quad i) : SV_Target
            {
                float4 c = tex2D(_Dome, i.uv); float2 p = (i.uv * _Size - _Size * .5) / _Ratio + _Pan * min(_Size.x, _Size.y) / _Ratio * .9; float s = 0;
                for (int k = 0; k < 2; k++)
                {
                    float g = k == 0 ? 34 : 78; float2 j = floor(p / g), f = p - j * g; float h = hash(j + k * 17.); float2 o = float2(hash(j + 1.7), hash(j + 9.1)) * .8 + .1; float r = k == 0 ? .75 : 1.35;
                    s += step(.35, h) * (1 - smoothstep(0, r, length(f - o * g))) * (.35 + .65 * h) * (.75 + .25 * sin(_Clock * (.6 + h * 2) + h * 40));
                }
                return float4(c.rgb + s * c.a * float3(.95, .97, 1), 1);
            }
            ENDHLSL }

        // halo additif, ou fumée opaque si l'opacité est négative
        Pass { Name "Halos" ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Spread
            #pragma fragment Halo
            struct Glow { float4 at, col; }; StructuredBuffer<Glow> _Glows; float2 _Scale;
            struct V2F { float4 pos : SV_POSITION; float2 q : TEXCOORD0; float4 col : TEXCOORD1; };
            V2F Spread(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                static const float2 corner[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
                Glow g = _Glows[iid]; V2F o; o.q = corner[vid]; o.col = g.col; float4 p = mul(_View, float4(g.at.xyz, 1)); p.xy += o.q * abs(g.at.w) * _Scale; o.pos = Clip(p); return o;
            }
            float4 Halo(V2F i) : SV_Target { float d = 1 - dot(i.q, i.q); if (d < 0) discard; float a = i.col.a < 0 ? smoothstep(0, .5, d) : d * d, k = abs(i.col.a); return float4(i.col.rgb * a * k, i.col.a < 0 ? a * k : 0); }
            ENDHLSL }

        // cadrans du calque (js/view/overlay.js) : disque crème, part écoulée, moyeu, ombre douce
        Pass { Name "Cadrans" ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Spread
            #pragma fragment Dial
            struct Mark { float4 at, col; }; StructuredBuffer<Mark> _Marks; float2 _Screen; float _Ratio;   // at : x, y, rayon, part (pixels du web)
            struct V2F { float4 pos : SV_POSITION; float2 q : TEXCOORD0; nointerpolation float4 at : TEXCOORD1; nointerpolation float4 col : TEXCOORD2; };
            V2F Spread(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                static const float2 corner[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
                Mark g = _Marks[iid]; V2F o; o.at = g.at; o.col = g.col; o.q = corner[vid] * (g.at.z + 9); float2 p = (g.at.xy + o.q) / _Screen * 2 - 1; o.pos = Clip(float4(p.x, -p.y, 0, 1)); return o;
            }
            float4 Dial(V2F i) : SV_Target
            {
                float r = i.at.z, l = length(i.q), k = _Ratio; float disc = saturate((r - l) * k + .5), ink = saturate((r * .8 - l) * k + .5), hub = saturate((r * .2 - l) * k + .5);
                float soft = (1 - smoothstep(-5, 5, length(i.q - float2(0, 2)) - r)) * .45;
                float turn = frac(atan2(i.q.x, -i.q.y) / 6.2831853), edge = k * max(l, .5) * 6.2831853, pie = i.at.w >= .9999 ? 1 : i.at.w <= 0 ? 0 : min(saturate((i.at.w - turn) * edge + .5), saturate(turn * edge + .5));
                float3 cream = float3(1, .9725, .9137), c = lerp(cream, float3(.1059, .1647, .3216), ink); c = lerp(c, i.col.rgb, ink * pie); c = lerp(c, cream, hub);
                float a = disc + soft * (1 - disc); return float4((c * disc + float3(.031, .055, .133) * soft * (1 - disc)) / max(a, .0001), a);
            }
            ENDHLSL }

        // vers l'écran : les valeurs sont déjà celles à afficher
        // copie vers l'image de l'écran (_Encode = 0), puis conversion pour l'affichage (_Encode = 1)
        Pass { Name "Affichage" ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Full
            #pragma fragment Show
            sampler2D _Picture; float _Encode;
            float4 Show(Quad i) : SV_Target
            {
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_Encode > .5) uv.y = 1 - uv.y;            // l'écran n'est pas retourné comme une image intermédiaire
                #endif
                float3 c = tex2D(_Picture, uv).rgb;
                if (_Encode > .5) c = float3(GammaToLinearSpaceExact(c.r), GammaToLinearSpaceExact(c.g), GammaToLinearSpaceExact(c.b));
                return float4(c, 1);
            }
            ENDHLSL }
    }
}
