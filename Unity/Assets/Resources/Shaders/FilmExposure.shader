Shader "TenGo/FilmExposure" {
 Properties { _MainTex ("Image",2D)="black" {} }
 SubShader {
   Cull Off ZWrite Off ZTest Always
   CGINCLUDE
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Weight;
   half4 sampleFilm(v2f_img i):SV_Target {
      float3 c=tex2D(_MainTex,i.uv).rgb;
      #ifdef UNITY_COLORSPACE_GAMMA
      c=GammaToLinearSpace(c);
      #endif
      return float4(c*_Weight,_Weight);
   }
   half4 exposeFilm(v2f_img i):SV_Target {
      float3 c=tex2D(_MainTex,i.uv).rgb;
      #ifdef UNITY_COLORSPACE_GAMMA
      c=LinearToGammaSpace(c);
      #endif
      return float4(c,1);
   }
   ENDCG
   Pass {
      Blend One One
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment sampleFilm
      ENDCG
   }
   Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment exposeFilm
      ENDCG
   }
 }
}
