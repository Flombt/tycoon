// The whole ground on one surface. _Field holds the distance to four united shapes, in metres:
// r clearing, g paths, b waiting lines, a tarmac. Borders follow the union, never one single strip.
Shader "Mobile Tycoon/Park Ground"
{
    Properties
    {
        [NoScaleOffset] _Field ("Field", 2D) = "white" {}
        _Frame ("Frame", Vector) = (0,0,1,1)
        _Road ("Road", Vector) = (-20,3.3,0,0)
        _Forest ("Forest", Color) = (.3,.5,.3,1)
        _Rim ("Rim", Color) = (.4,.6,.3,1)
        _Soil ("Soil", Color) = (.6,.8,.4,1)
        _Way ("Path", Color) = (.9,.8,.6,1)
        _Curb ("Kerb", Color) = (.8,.7,.5,1)
        _Tarmac ("Tarmac", Color) = (.4,.45,.5,1)
        _Grain ("Grain", Range(0,.2)) = .045
        _Seam ("Deck light", Color) = (.35,.88,.95,1)
        _Deck ("Deck in space", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd
        #pragma target 3.0
        sampler2D _Field;
        float4 _Frame, _Road;
        half4 _Forest, _Rim, _Soil, _Way, _Curb, _Tarmac;
        half _Grain, _Deck;
        half4 _Seam;
        struct Input { float3 worldPos; };
        float hash (float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        float noise (float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
        }
        half cover (float d, float w) { return saturate(.5 - d / w); }
        // One star at most per cell, kept wider than a pixel so that it never flickers while the camera moves.
        half star (float2 p, float size, float w, float rare)
        {
            float2 i = floor(p / size), f = p - (i + .2 + .6 * float2(hash(i + 7.3), hash(i + 41.7))) * size;
            float pick = hash(i + 19.1), r = max(w * .9, size * .035 * (.5 + pick));
            return step(rare, pick) * saturate(1.5 - length(f) / r) * (.35 + .65 * hash(i + 3.9));
        }
        // A deck floating in space: straight hull, lit rim, plates in line with the world, stars all around.
        void deck (float2 p, float4 d, float road, float w, float broad, float fine, inout SurfaceOutput o)
        {
            float edge = min(d.r, road - 1.3), walk = min(d.g, d.b), hard = min(walk, d.a);
            half cloud = noise(p * .035 + 11), veil = noise(p * .09 + 5);
            half3 space = _Forest.rgb * (.75 + .9 * cloud * veil) + half3(.10,.03,.13) * smoothstep(.45, .95, cloud) * (.4 + veil);
            space += half3(.85,.92,1) * star(p, 1.5, w, .45) * .75 + half3(1,.93,.78) * star(p + 3.7, 5.5, w, .5);
            half hull = cover(edge - .55, w);
            space += _Seam.rgb * .42 * exp(-max(edge - .55, 0) * 2.1);
            float2 cell = p / 2.4, near = (.5 - abs(frac(cell) - .5)) * 2.4;
            half joint = saturate(1 - min(near.x, near.y) / max(w, .05)), tone = hash(floor(cell)) - .5;
            half3 c = _Soil.rgb * (1 + tone * .07) * (1 - .16 * joint) * (1 - .07 * saturate(1 - hard / .8));
            c = lerp(_Rim.rgb, c, cover(edge + .12, w));
            float2 tile = (.5 - abs(frac(p / 1.2) - .5)) * 1.2;
            half3 s = _Way.rgb * (1 + (hash(floor(p / 1.2)) - .5) * .035) * (1 - .07 * saturate(1 - min(tile.x, tile.y) / max(w, .04)));
            c = lerp(c, _Curb.rgb, cover(hard - .21, w));
            c = lerp(c, _Tarmac.rgb * (1 + (broad * .65 + fine * .35 - .5) * _Grain), cover(d.a, w));
            c = lerp(c, _Curb.rgb, cover(walk - .21, w));
            c = lerp(c, s, cover(walk, w));
            half lit = cover(abs(edge - .32) - .07, w) * step(0, hard);
            o.Albedo = lerp(0, c, hull) * (1 - lit);
            o.Emission = lerp(space, 0, hull) + _Seam.rgb * lit;
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            float broad = noise(p * .16), fine = noise(p * .9);
            float4 d = tex2D(_Field, (p - _Frame.xy) * _Frame.zw) * 4 - 2;
            float road = abs(p.y - _Road.x) - _Road.y;
            d.a = min(d.a, road);
            float walk = min(d.g, d.b), hard = min(walk, d.a), w = max(length(fwidth(p)), .035);
            if (_Deck > .5) { deck(p, d, road, w, broad, fine, o); return; }
            // The forest gives way with a soft, uneven border.
            float edge = min(d.r, road - 1.3) + (broad - .5) * .9 + (fine - .5) * .5;
            half3 c = lerp(_Forest.rgb, _Rim.rgb, cover(edge - .75, .7));
            c = lerp(c, _Soil.rgb, cover(edge, .5));
            half g = broad * .65 + fine * .35 - .5;
            c *= (1 + g * _Grain * 2) * (1 - .07 * saturate(1 - hard / .8));
            half3 s = lerp(lerp(_Way.rgb, _Curb.rgb, .35), _Way.rgb, cover(d.g, max(w, .3))) * (1 + g * _Grain);
            c = lerp(c, _Curb.rgb, cover(hard - .21, w));
            c = lerp(c, _Tarmac.rgb * (1 + g * _Grain), cover(d.a, w));
            c = lerp(c, _Curb.rgb, cover(walk - .21, w));
            c = lerp(c, s, cover(walk, w));
            o.Albedo = c;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
