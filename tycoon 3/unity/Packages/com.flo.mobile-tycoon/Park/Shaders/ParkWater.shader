// Pools, rivers and falls: flat colour, moving light lines in metres, no texture.
Shader "Mobile Tycoon/Park Water"
{
    Properties { _Color ("Eau", Color) = (.18,.76,.84,1) _Foam ("Reflets", Color) = (.86,1,1,1) _Flow ("Vitesse", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd vertex:vert
        #pragma target 3.0
        fixed4 _Color, _Foam;
        float _Flow;
        struct Input { float3 worldPos; float3 worldNormal; float2 rive; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.rive = v.texcoord.xy;
        }
        float2 cell (float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5); }
        float edge (float2 p)
        {
            float2 i = floor(p), f = frac(p); float a = 8, b = 8;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
            {
                float2 g = float2(x, y), c = g + .5 + .38 * sin(_Time.y * _Flow * .9 + 6.283 * cell(i + g)) - f;
                float d = dot(c, c);
                if (d < a) { b = a; a = d; } else if (d < b) b = d;
            }
            return sqrt(b) - sqrt(a);
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float fall = step(abs(IN.worldNormal.y), .55);
            float2 p = lerp(IN.worldPos.xz * .78, float2((IN.worldPos.x + IN.worldPos.z) * 2.2, IN.worldPos.y * .7 + _Time.y * _Flow * 1.7), fall);
            float w = 1 - smoothstep(.02, .10, edge(p));
            // Le dégradé de profondeur appartient au même plan que les rides.
            // Les modèles aux UV ordinaires conservent leur teinte d’origine.
            float riveModelee = step(IN.rive.x, -.5);
            float profondeur = riveModelee * smoothstep(0, 1, IN.rive.y);
            fixed3 baseEau = _Color.rgb * (1 - .18 * profondeur);
            float forceReflet = lerp(.34, .18, riveModelee) + .4 * fall;
            o.Albedo = lerp(baseEau, _Foam.rgb, w * forceReflet);
            o.Emission = o.Albedo * .16;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
