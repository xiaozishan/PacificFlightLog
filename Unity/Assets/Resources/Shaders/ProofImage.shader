Shader "TenGo/ProofImage" {
 Properties{ _MainTex ("Image", 2D)="white"{} }
 SubShader { Tags{"Queue"="Overlay"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Input{float4 p:POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR;};
 struct Vary{float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR;};
 Vary vert(Input a){Vary v;v.p=UnityObjectToClipPos(a.p);v.uv=a.uv;v.tint=a.tint;return v;}
 float4 frag(Vary v):SV_Target{return tex2D(_MainTex,v.uv)*v.tint;}
 ENDCG
 }
 }
}
