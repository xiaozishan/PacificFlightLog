Shader "TenGo/Spray" {
SubShader{
 Tags{"Queue"="Transparent+30" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "Weather.cginc"
 struct app{float4 vertex:POSITION;float4 tex:TEXCOORD0;float4 color:COLOR;};
 struct v2f{float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;};
 v2f vert(app v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.tex;o.c=v.color;o.w=v.vertex.xyz;return o;}
 float4 frag(v2f i):SV_Target{
   float2 q=i.uv.xy;float k=i.uv.w;float a=i.c.a;
   float3 col=i.c.rgb;
   if(k<.5){
     float2 p=q*2.15+i.uv.z;
     float n=noise2(p)*.46+noise2(p*2.28)*.27+noise2(p*4.68)*.16+noise2(p*9.69)*.08+noise2(p*21.48)*.03;
     float c=1.-dot(q,q)+1.32*(n-.65);a*=smoothstep(0.,.85,c);
     col*=saturate(.35+n*.81+q.y*.32)+.23;
     col+=flash(i.w)*.087;
   }else if(k<1.5){
     float f=saturate(1.-length(q));a*=f*f;col*=.65+f*f*2.55;
   }else a*=saturate((1.-abs(q.x))*(1.-q.y*q.y)*2.);
   clip(a-.004);return float4(atmosphere(col,i.w),a);
 }
 ENDCG
 }
}
}
