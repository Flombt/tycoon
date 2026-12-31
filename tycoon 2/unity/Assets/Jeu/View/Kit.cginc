// Les instances et la caméra, comme dans js/view/gl.js : douze nombres par instance, sommets de vingt octets.
#ifndef VALLEE_KIT
#define VALLEE_KIT
#include "UnityCG.cginc"
struct Vertex { float3 p; uint n; uint c; };
struct Item { float4 a; float4 b; float4 c; };   // position + cap, échelle + inclinaison, teinte + réserve
StructuredBuffer<Vertex> _Vertices;
StructuredBuffer<Item> _Items;
float4 _R, _U, _F, _C, _Half;
float4 _SR, _SU, _SF, _SC;
float _Size, _Night, _Clock;

float3 Turn(float3 p, Item i)
{
    float c = cos(i.b.w), s = sin(i.b.w);
    p = float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
    c = cos(i.a.w); s = sin(i.a.w);
    return float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
}
float3 Normal(uint n)
{
    int3 v = int3((int)(n << 24) >> 24, (int)(n << 16) >> 24, (int)(n << 8) >> 24);
    return max((float3)v / 127.0, -1.0);
}
float4 Tone(uint c) { return float4(c & 255, (c >> 8) & 255, (c >> 16) & 255, c >> 24) / 255.0; }
// `z` suit le web : de -1 devant à 1 derrière.
float4 Clip(float x, float y, float z)
{
    #if UNITY_UV_STARTS_AT_TOP
    y = -y;
    #endif
    #if UNITY_REVERSED_Z
    z = .5 - z * .5;
    #elif !defined(SHADER_API_GLCORE) && !defined(SHADER_API_GLES3)
    z = z * .5 + .5;
    #endif
    return float4(x, y, z, 1);
}
float4 Seen(float3 w, float nearer)
{
    float3 d = w - _C.xyz;
    return Clip(dot(_R.xyz, d) / _Half.x, dot(_U.xyz, d) / _Half.y, dot(_F.xyz, d) / 180. - nearer);
}
#endif
