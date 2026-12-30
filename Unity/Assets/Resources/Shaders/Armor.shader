Shader "TenGo/Armor" {
Properties {
 _MainTex("Albedo",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Emit("Emit",Color)=(0,0,0,1)
 _DeckTimber("Flight Deck",Float)=0
 _Gloss("Smoothness",Range(0,1))=.43 _Metal("Metal",Float)=.28 _Unlit("Unlit",Float)=0
 _Cull("Cull",Float)=2 _Cut("Clip",Float)=0 _Relief("Detail",2D)="gray"{} _ReliefK("Strength",Float)=0 _Glass("Glass",Float)=0
}
SubShader {
 Tags{"RenderType"="Opaque" "Queue"="Geometry"} Cull [_Cull]
 Pass {
 Tags{"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "Weather.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "FlightDeck.cginc"
 float4 _Tint,_Emit,_MainTex_ST;sampler2D _MainTex,_Relief;float _Unlit,_Gloss,_Metal,_Cut,_ReliefK;
 float4x4 _HullFrame;float _BurnCount;float4 _BurnMarks[10];
 struct a2v {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 wp:TEXCOORD2;float4 color:COLOR0;SHADOW_COORDS(3)};
 v2f vert(a2v v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.n=UnityObjectToWorldNormal(v.normal);o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;o.color=v.color;TRANSFER_SHADOW(o);return o;}
 float4 frag(v2f i,float face:VFACE):SV_Target{
  float4 a=tex2D(_MainTex,i.uv)*_Tint*i.color;clip(a.a-_Cut);
  float3 N=normalize(i.n)*sign(face);float3 v=normalize(_WorldSpaceCameraPos-i.wp);
  if(_ReliefK>0){
    float h=tex2D(_Relief,i.uv).r*_ReliefK;
    float3 r1=cross(ddy(i.wp),N),r2=cross(N,ddx(i.wp));float det=dot(ddx(i.wp),r1);
    N=normalize(abs(det)*N-sign(det)*(ddx(h)*r1+ddy(h)*r2)+1e-12);
  }
  if(_DeckTimber>.5)a.rgb=navalTimber(a.rgb,i.wp,N);
  float3 l=_Sun.xyz,H=normalize(v+l);
  float nl=saturate(dot(N,l)),nv=saturate(dot(N,v)),nh=saturate(dot(H,N));
  float3 refl=reflect(-v,N);
  float3 f0=lerp(.035.xxx,a.rgb,_Metal);
  float3 F=f0+(1.-f0)*pow(1.-saturate(dot(v,H)),5);
  float r=max(.16,1.-_Gloss),r4=r*r*r*r;
  float G=1./lerp(nv,1.,.5*r*r)/lerp(nl,1.,.5*r*r);
  float D=r4/(3.14159*pow(nh*nh*(r4-1)+1,2));
  float S=SHADOW_ATTENUATION(i);
  float3 direct=(a.rgb*(1.-_Metal*.7)+min(6.,D*G*.22)*F)*nl*_Radiance.rgb*S;
  float3 A=lerp(float3(.17,.235,.28),_AmbientSky.rgb*1.48+.22,N.y*.5+.5);
  float3 diffuse=A*a.rgb*(1.-_Metal*.48);
  float3 ir=lerp(float3(.044,.09,.11),skyLow(refl),smoothstep(-.18,.22,refl.y));
  float3 spec=ir*(f0+(.65-f0)*pow(1.-nv,4))*(.22+_Gloss*.68);
  float3 color=lerp(diffuse+direct+spec+a.rgb*flash(i.wp),a.rgb,_Unlit)+_Emit.rgb;
  if(_BurnCount>.5){
    float3 hull=mul(_HullFrame,float4(i.wp,1)).xyz;
    float shade=0,edge=0;
    [loop]for(int b=0;b<(int)_BurnCount;b++){
       float4 c=_BurnMarks[b];float q=length(hull-c.xyz)/max(.05,c.w);
       if(q>1.56)continue;
       float charEdge=q+.42*(noise3(hull*.62)-.5)+.27*(noise3(hull*2.48)-.5);
       shade=max(shade,1.-smoothstep(.37,1.19,charEdge));
       edge=max(edge,(1-smoothstep(.015,.077,abs(charEdge-.31)))*smoothstep(.43,.78,noise3(hull*1.72)));
    }
    color=lerp(color,color*.099+float3(.009,.005,.003),shade)+float3(1.6,.21,.019)*edge;
  }
  return float4(atmosphere(color,i.wp),1);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
Fallback "Diffuse"
}
