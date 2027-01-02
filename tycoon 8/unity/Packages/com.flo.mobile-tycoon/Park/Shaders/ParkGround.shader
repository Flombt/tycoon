// The whole ground on one surface. _Field holds the distance to four united shapes, in metres:
// r clearing, g paths, b waiting lines, a tarmac. Borders follow the union, never one single strip.
Shader "Mobile Tycoon/Park Ground"
{
    Properties
    {
        [NoScaleOffset] _Field ("Field", 2D) = "white" {}
        _Frame ("Frame", Vector) = (0,0,1,1)
        _Road ("Road", Vector) = (-20,3.3,0,0)
        _Bend ("Road turns: from, radius, angle", Vector) = (0,24,1.43,0)
        _Pit0 ("Pit", Vector) = (0,0,-1,-1)
        _Pit1 ("Pit", Vector) = (0,0,-1,-1)
        _Pit2 ("Pit", Vector) = (0,0,-1,-1)
        _Pit3 ("Pit", Vector) = (0,0,-1,-1)
        _Forest ("Forest", Color) = (.3,.5,.3,1)
        _Rim ("Rim", Color) = (.4,.6,.3,1)
        _Soil ("Soil", Color) = (.6,.8,.4,1)
        _Way ("Path", Color) = (.9,.8,.6,1)
        _Curb ("Kerb", Color) = (.8,.7,.5,1)
        _Tarmac ("Tarmac", Color) = (.4,.45,.5,1)
        _Grain ("Grain", Range(0,.2)) = .045
        _Seam ("Deck light", Color) = (.35,.88,.95,1)
        _Deck ("Deck in space", Float) = 0
        [NoScaleOffset] _Land ("Landscape", 2D) = "black" {}
        _LandFrame ("Landscape frame", Vector) = (0,0,1,1)
        _HasLand ("Composed landscape", Float) = 0
        _Meadow ("Meadow", Color) = (.5,.7,.4,1)
        _Heath ("Heath", Color) = (.7,.6,.5,1)
        _Pool ("Pond", Color) = (.4,.7,.8,1)
        _Pool2 ("Pond, other tone", Color) = (.3,.6,.8,1)
        _Bank ("Bank", Color) = (.9,.9,.8,1)
        _Under ("Undergrowth", Range(0,.5)) = .16
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd
        #pragma target 3.0
        sampler2D _Field, _Land;
        float4 _LandFrame;
        half4 _Meadow, _Heath, _Pool, _Pool2, _Bank;
        half _HasLand, _Under;
        float4 _Frame, _Road, _Bend, _Pit0, _Pit1, _Pit2, _Pit3;
        float4 _Orbit0, _Orbit1, _Orbit2;
        float _Explored;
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
        float pit (float2 p, float4 q) { float2 d = abs(p - q.xy) - q.zw; return max(d.x, d.y); }
        // Same turn as ParkRoad.Distance: straight, a piece of circle, then away to the south.
        float street (float2 p)
        {
            float u = abs(p.x) - _Bend.x, v = _Road.x - p.y;
            if (_Bend.x <= 0 || u <= 0) return abs(v);
            float d = sqrt(u * u + v * v), phi = atan2(u, _Bend.y - v), s, c;
            if (phi >= 0 && phi <= _Bend.z) d = min(d, abs(sqrt(u * u + (_Bend.y - v) * (_Bend.y - v)) - _Bend.y));
            sincos(_Bend.z, s, c);
            float2 e = float2(u - _Bend.y * s, v - _Bend.y * (1 - c));
            return e.x * c + e.y * s > 0 ? min(d, abs(e.x * s - e.y * c)) : d;
        }
        half cover (float d, float w) { return saturate(.5 - d / w); }
        // One star at most per cell, kept wider than a pixel so that it never flickers while the camera moves.
        half star (float2 p, float size, float w, float rare)
        {
            float2 i = floor(p / size), f = p - (i + .2 + .6 * float2(hash(i + 7.3), hash(i + 41.7))) * size;
            float pick = hash(i + 19.1), r = max(w * .9, size * .035 * (.5 + pick));
            return step(rare, pick) * saturate(1.5 - length(f) / r) * (.35 + .65 * hash(i + 3.9));
        }
        // Project a lit sphere and its tilted rings into the same view as the station.
        half3 planet(half3 sky, float2 p, float4 orbit, float w, half3 baseColor, float bands)
        {
            if (orbit.z <= 0) return sky;
            float2 d = (p - orbit.xy) / orbit.z;
            float2 q = float2(dot(d, float2(.98, .199)), dot(d, float2(-.199, .98)) * .72);
            float radius = length(q);
            if (radius > 1.86) return sky;
            float aa = w / orbit.z;
            float2 ring = float2(dot(q, float2(.93, .37)), dot(q, float2(-.37, .93)) * 3.8);
            float r = length(ring);
            half dust = cover(abs(r - 1.42) - .16, aa * 3) * .63 + cover(abs(r - 1.68) - .035, aa * 3) * .86;
            half3 ice = lerp(baseColor, half3(1,.95,.8), .65);
            half3 behind = lerp(sky + baseColor * (.34 * exp(-max(radius - 1, 0) * 7)), ice, dust);
            float3 normal = float3(q, sqrt(saturate(1 - dot(q, q))));
            float latitude = dot(q, float2(-.37,.93)) + .07 * normal.z + .032 * noise(q * 8);
            half stripe = smoothstep(.1,.9, noise(float2(latitude * bands, 5)));
            half3 shade = lerp(baseColor * .48, baseColor + .23, stripe);
            half light = saturate(dot(normal, float3(-.57,.65,.5)) + .12);
            half3 globe = shade * (.2 + light) + ice * (.26 * pow(1 - normal.z, 3));
            globe = lerp(globe, ice, dust * step(ring.y, 0));
            return lerp(behind, globe, cover(radius - 1, aa));
        }
        void deck (float2 p, float4 d, float road, float w, float broad, float fine, inout SurfaceOutput o)
        {
            float edge = min(d.r, road - 1.3), walk = min(d.g, d.b), hard = min(walk, d.a);
            half cloud = noise(p * .035 + 11), veil = noise(p * .09 + 5);
            half3 space = _Forest.rgb * (.75 + .9 * cloud * veil) + half3(.10,.03,.13) * smoothstep(.45, .95, cloud) * (.4 + veil);
            // Reduce the smallest stars continuously as more sky enters the frame.
            half fineStars = 1 - smoothstep(.08, .27, w);
            space += half3(.85,.92,1) * star(p, 1.65, w, .57) * (.49 * fineStars);
            space += half3(1,.93,.78) * star(p + 3.7, 5.5, w, .6) * .74;
            space = planet(space, p, _Orbit0, w, half3(.19,.62,1), 8);
            if (_Explored >= 2) space = planet(space, p, _Orbit1, w, half3(1,.43,.18), 17);
            if (_Explored >= 3) space = planet(space, p, _Orbit2, w, half3(.58,.29,.97), 11);
            half hull = cover(edge - .55, w);
            half approach = 1 - smoothstep(38, 63, abs(p.x)) * (1 - smoothstep(_Road.x + 3, _Road.x + 12, p.y));
            space += approach * _Seam.rgb * .42 * exp(-max(edge - .55, 0) * 2.1);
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
            float run = abs(p.x);
            half guidance = cover(abs(road + .4) - .08, w) * (.45 + .55 * smoothstep(13, 21, run));
            half lights = cover(abs(road + 1.18) - .06, w) * cover(abs(frac(run / 3) - .5) - .15, w / 3);
            guidance += lights * .48 * smoothstep(6, 9, run);
            c += _Seam.rgb * guidance;
            hull *= approach;
            half lit = cover(abs(edge - .32) - .07, w) * step(0, hard);
            o.Albedo = lerp(0, c, hull) * (1 - lit);
            o.Emission = lerp(space, 0, hull) + _Seam.rgb * lit * approach;
        }
        // What lies between the groves: one sheet of meadow, heath and undergrowth, drawn across every future lot.
        half3 wilds (float2 p, float w, float broad, float fine)
        {
            half4 l = tex2D(_Land, (p - _LandFrame.xy) * _LandFrame.zw);
            float bank = (l.a - .5) * 8;
            half3 c = lerp(_Forest.rgb, _Meadow.rgb, smoothstep(.36, .64, l.g + (fine - .5) * .16 + (broad - .5) * .2));
            c = lerp(c, _Heath.rgb, smoothstep(.4, .6, l.b + (fine - .5) * .16 + (broad - .5) * .2));
            c *= 1 - _Under * saturate(l.r * step(.6, bank) + (broad - .5) * .35);
            half ripple = noise(float2(p.x * .5 + p.y * .13, p.y * 1.7));
            half3 pool = lerp(_Pool.rgb, _Pool2.rgb, saturate(l.r)) * (.95 + .1 * ripple) * (1 + .09 * smoothstep(-2.4, -.2, bank));
            c = lerp(c, _Bank.rgb * (.94 + .12 * fine), cover(bank - .62 - (fine - .5) * .5, max(w, .22)));
            return lerp(c, pool, cover(bank, max(w, .12)));
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            clip(min(min(pit(p, _Pit0), pit(p, _Pit1)), min(pit(p, _Pit2), pit(p, _Pit3))));
            float broad = noise(p * .16), fine = noise(p * .9);
            float4 d = tex2D(_Field, (p - _Frame.xy) * _Frame.zw) * 4 - 2;
            float bend = _Deck > .5 ? 18 * smoothstep(21, 63, abs(p.x)) : 0;
            float road = street(float2(p.x, p.y + bend)) - _Road.y;
            d.a = min(d.a, road);
            float walk = min(d.g, d.b), hard = min(walk, d.a), w = max(length(fwidth(p)), .035);
            if (_Deck > .5) { deck(p, d, road, w, broad, fine, o); return; }
            // The forest gives way with a soft, uneven border.
            float edge = min(d.r, road - 1.3) + (broad - .5) * .9 + (fine - .5) * .5;
            half3 wild = _HasLand > .5 ? wilds(p, w, broad, fine) : _Forest.rgb;
            // A dark border separates lawn from forest. Against a light meadow it would draw a line, so it melts away.
            half clear = _HasLand > .5 ? smoothstep(.3, .75, tex2D(_Land, (p - _LandFrame.xy) * _LandFrame.zw).g) : 0;
            half3 c = lerp(wild, lerp(_Rim.rgb, lerp(wild, _Soil.rgb, .5), clear), cover(edge - .75, .7));
            c = lerp(c, _Soil.rgb, cover(edge, .5));
            half g = broad * .65 + fine * .35 - .5;
            c *= (1 + g * _Grain * 2) * (1 - .07 * saturate(1 - hard / .8));
            half3 s = lerp(lerp(_Way.rgb, _Curb.rgb, .35), _Way.rgb, cover(d.g, max(w, .3))) * (1 + g * _Grain);
            // Stagger the pavers and filter their joints as they recede.
            float2 tile = p / float2(1.48, .93);
            tile.x += frac(floor(tile.y) * .5);
            float2 seam = (.5 - abs(frac(tile) - .5)) * float2(1.48, .93);
            // Fade narrow joints at a distance to keep the promenade free of aliasing.
            half paverSeam = saturate(1 - min(seam.x, seam.y) / max(w, .044));
            half fade = 1 - smoothstep(.12, .32, w);
            s *= 1 + fade * ((hash(floor(tile)) - .5) * .055 - .095 * paverSeam);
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
