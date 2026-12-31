// A whole crowd in one call per outfit: the pose of the 14 rigid parts is read from a
// texture, one row per frame, three texels per part.
Shader "Mobile Tycoon/Park Crowd"
{
    Properties { _MainTex ("Palette", 2D) = "white" {} _Poses ("Poses", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
// Upgrade NOTE: excluded shader from OpenGL ES 2.0 because it uses non-square matrices
#pragma exclude_renderers gles
        #pragma surface surf Lambert vertex:vert addshadow fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D_float _Poses;
        float4 _Poses_TexelSize;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Clip)
        UNITY_INSTANCING_BUFFER_END(Props)
        struct Input { float2 uv_MainTex; };

        float3x4 Part(float row, float part)
        {
            float v = (row + .5) * _Poses_TexelSize.y, u = part * 3;
            return float3x4(
                tex2Dlod(_Poses, float4((u + .5) * _Poses_TexelSize.x, v, 0, 0)),
                tex2Dlod(_Poses, float4((u + 1.5) * _Poses_TexelSize.x, v, 0, 0)),
                tex2Dlod(_Poses, float4((u + 2.5) * _Poses_TexelSize.x, v, 0, 0)));
        }

        void vert (inout appdata_full v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            float4 clip = UNITY_ACCESS_INSTANCED_PROP(Props, _Clip);
            float part = v.texcoord1.x;
            // Third part: the head, turned on its own towards what the person watches.
            if (abs(part - 2) < .5)
            {
                float sine = sin(clip.w), cosine = cos(clip.w);
                v.vertex.xz = float2(v.vertex.x * cosine + v.vertex.z * sine, v.vertex.z * cosine - v.vertex.x * sine);
                v.normal.xz = float2(v.normal.x * cosine + v.normal.z * sine, v.normal.z * cosine - v.normal.x * sine);
            }
            float3x4 m = Part(clip.x, part) * (1 - clip.z) + Part(clip.y, part) * clip.z;
            v.vertex.xyz = mul(m, float4(v.vertex.xyz, 1));
            v.normal = normalize(mul((float3x3)m, v.normal));
        }

        void surf (Input IN, inout SurfaceOutput o) { o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb; }
        ENDCG
    }
    FallBack "Diffuse"
}
