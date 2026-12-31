// Pièces instanciées : mêmes calculs que VS et FS de js/view/gl.js. Passe 0 : ombre ; passe 1 : couleur.
Shader "THOCK/Piece"
{
    CGINCLUDE
    #pragma target 4.5
    #include "UnityCG.cginc"
    struct Vert { float3 corner; float3 normal; };
    struct Inst { float3 pos; float3 size; float4 quat; float4 color; float4 misc; };
    StructuredBuffer<Vert> _Verts; StructuredBuffer<Inst> _Inst;
    float4x4 _ViewM, _LightM;
    float3 spin(float4 q, float3 v) { return v + 2.*cross(q.xyz, cross(q.xyz, v) + q.w*v); }
    // repère de WebGL (z de -1 à 1, image de bas en haut) → repère de la carte graphique
    float4 clip(float4 p) {
        p.z = p.z*.5 + .5;
        #if UNITY_REVERSED_Z
        p.z = 1. - p.z;
        #endif
        #if UNITY_UV_STARTS_AT_TOP
        p.y = -p.y;
        #endif
        return p;
    }
    float3 place(Vert a, Inst i, out float3 n, out float2 flatUv) {
        float r = min(i.misc.x, min(i.size.x, min(i.size.y, i.size.z)));
        float3 p = a.corner*(i.size - r) + a.normal*r; n = a.normal;
        float up = saturate(p.y/i.size.y*.5 + .5), t = lerp(1., i.misc.y, up);
        flatUv = p.xz/i.size.xz; p.xz *= t;
        n = normalize(float3(n.x, n.y + length(n.xz)*(1. - i.misc.y)*i.size.x/(2.*i.size.y), n.z));
        return i.pos + spin(i.quat, p);
    }
    ENDCG
    SubShader
    {
        Cull Front ZWrite On ZTest LEqual
        Pass
        {
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(uint v : SV_VertexID, uint k : SV_InstanceID) : SV_POSITION { float3 n; float2 f; return clip(mul(_LightM, float4(place(_Verts[v], _Inst[k], n, f), 1.))); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            UNITY_DECLARE_SHADOWMAP(_Shadow); sampler2D _Glyphs; float4 _Sun, _Eye, _Sky, _Ground, _Misc;
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 l : TEXCOORD1; float4 color : TEXCOORD2; float3 glyph : TEXCOORD3; nointerpolation float2 misc : TEXCOORD4; };
            V vert(uint v : SV_VertexID, uint k : SV_InstanceID) {
                V o; Vert a = _Verts[v]; Inst i = _Inst[k]; float3 n; float2 f; float3 w = place(a, i, n, f); float m = min(i.size.x, i.size.z);
                o.n = spin(i.quat, n); o.color = i.color; o.misc = i.misc.zw; o.glyph = float3(f.x*i.size.x/m, f.y*i.size.z/m, a.normal.y);
                o.l = mul(_LightM, float4(w, 1.)).xyz; o.pos = clip(mul(_ViewM, float4(w, 1.))); return o;
            }
            float shade(float3 l, float3 n) {
                float3 c = l*.5 + .5;
                if (c.x < 0. || c.x > 1. || c.y < 0. || c.y > 1. || c.z > 1.) return 1.;
                c.z -= .0016 + .003*(1. - max(dot(n, _Sun.xyz), 0.));
                #if UNITY_REVERSED_Z
                c.z = 1. - c.z;
                #endif
                float s = 0.;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) s += UNITY_SAMPLE_SHADOW(_Shadow, float3(c.xy + float2(x, y)*_Misc.x*1.4, c.z));
                return s/9.;
            }
            float4 frag(V v) : SV_Target {
                float3 n = normalize(v.n), alb = v.color.rgb; float e = v.color.a, ink = 0.;
                float2 uv = v.glyph.xy*.62 + .5; float g = floor(v.misc.x + .5);
                float2 at = (float2(fmod(g, 8.), floor(g/8.)) + uv)/8., dx = ddx(at), dy = ddy(at);
                if (v.misc.x >= 0. && v.glyph.z > .5 && uv.x > .02 && uv.x < .98 && uv.y > .02 && uv.y < .98) {
                    ink = tex2Dgrad(_Glyphs, at, dx, dy).r;
                    float lum = dot(alb, float3(.3, .6, .1));
                    float3 pen = lum > .28 ? alb*.13 : lerp(float3(1., 1., 1.), alb*3. + .5, .3);
                    alb = lerp(alb, pen, ink*.92);
                }
                float3 sun = _Sun.xyz, eye = _Eye.xyz, sky = _Sky.xyz;
                float d = max(dot(n, sun), 0.), sh = d > 0. ? shade(v.l, n) : 0.;
                float3 hemi = lerp(_Ground.xyz, sky, n.y*.5 + .5), h = normalize(sun + eye);
                float gl = v.misc.y, sp = pow(max(dot(n, h), 1e-6), lerp(12., 120., gl))*gl*sh, rim = pow(1. - max(dot(n, eye), 0.), 3.);
                float3 c = alb*(hemi*.62 + float3(1.06, 1., .9)*d*sh*.82) + sp*.55 + rim*sky*.10;
                c = lerp(c, v.color.rgb*(1.05 + .5*_Misc.y) + .05, saturate(e)*(1. - ink*.8));
                c = c/(1. + max(max(c.r, max(c.g, c.b)) - .82, 0.)*.75);
                return float4(pow(saturate(c), 1./2.2), saturate(e));
            }
            ENDCG
        }
    }
}
