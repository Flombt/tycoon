Shader "Hidden/Tycoon/ParkProof" {
  Properties { _MainTex ("Scène", 2D) = "white" {} _Hud ("Panneau", 2D) = "black" {} }
  SubShader {
    Pass {
      Cull Off ZWrite Off ZTest Always
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment read
      #include "UnityCG.cginc"
      sampler2D _MainTex;
      sampler2D _Hud;
      float4 read(v2f_img i):SV_Target {
        float4 ui=tex2D(_Hud,i.uv);
        float4 scene=tex2D(_MainTex,i.uv);
        return float4(scene.rgb*(1-ui.a)+ui.rgb,1);
      }
      ENDCG
    }
  }
}
