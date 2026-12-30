Shader "TenGo/Glazing" {
Properties {
 _MainTex("Albedo",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Emit("Emit",Color)=(0,0,0,1)
 _Gloss("Smoothness",Float)=.43 _Metal("Metal",Float)=.28 _Unlit("Unlit",Float)=0 _Glass("Glass",Float)=0
 _Cull("Cull",Float)=0 _Cut("Clip",Float)=0 _Relief("Detail",2D)="gray"{} _ReliefK("Strength",Float)=0
}
SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull [_Cull] ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "Weather.cginc"
 sampler2D _MainTex;float4 _MainTex_ST,_Tint,_Emit;float _Glass,_Cut;
 struct v2f{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 w:TEXCOORD2;float4 c:COLOR;};
 v2f vert(appdata_full v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.c=v.color;return o;}
 float4 frag(v2f i,float face:VFACE):SV_Target{
   float4 a=tex2D(_MainTex,i.uv)*i.c*_Tint;clip(a.a-_Cut);
   float3 d=normalize(i.w-_WorldSpaceCameraPos),n=normalize(i.n)*sign(face);
   if(_Glass<.5)return float4(atmosphere(a.rgb+_Emit.rgb,i.w),a.a);
   float3 r=reflect(d,n);float f=.042+.958*pow(1.-abs(dot(n,d)),5.);
   float3 env=skyLow(r);
   if(r.y<0){
      float dist=-i.w.y/min(-.00001,r.y);
      float2 p=(r*dist+i.w).xz;
      env=lerp(float3(.023,.073,.093)*(.4+noise2(p*.1)),_Horizon.rgb,saturate(dist*.00017));
   }
   float rain=smoothstep(.85,.995,noise2(i.uv*float2(425,315)+_Chrono*float2(0,-3.5)))*_Weather.y;
   float3 ref=env*(1+f*1.5)+pow(saturate(dot(r,_Sun.xyz)),3000)*_Radiance.rgb*3;
   return float4(atmosphere(lerp(float3(.085,.23,.29),ref,saturate(.51+f))+rain*.32,i.w),saturate((face<0?.055:.155)+f*.64+rain*.15));
 }
 ENDCG
 }
}
}
