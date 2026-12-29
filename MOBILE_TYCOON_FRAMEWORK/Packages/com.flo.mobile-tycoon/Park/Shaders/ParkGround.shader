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
        half _Grain;
        struct Input { float3 worldPos; };
        float hash (float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        float noise (float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
        }
        half cover (float d, float w) { return saturate(.5 - d / w); }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            float broad = noise(p * .16), fine = noise(p * .9);
            float4 d = tex2D(_Field, (p - _Frame.xy) * _Frame.zw) * 4 - 2;
            float road = abs(p.y - _Road.x) - _Road.y;
            d.a = min(d.a, road);
            float walk = min(d.g, d.b), hard = min(walk, d.a), w = max(length(fwidth(p)), .035);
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
