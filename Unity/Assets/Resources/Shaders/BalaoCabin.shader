Shader "TenGo/BalaoCabin" {
Properties {
 _MainTex("Instrument atlas",2D)="white" {}
 _Finish("Specular, gloss, lamp, crystal",Vector)=(.08,28,0,0)
 _Night("Rig for red",Range(0,1))=0
 _Pulse("Lamp intensity",Float)=1
 _DepthWrite("Depth write",Float)=1
 _Tint("Lamp tint",Color)=(1,1,1,1)
}
SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
 Cull Off ZWrite [_DepthWrite] Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4x4 _ToStation;
 float4 _Finish,_Tint;
 float _Night,_Pulse;
 struct App {float4 pos:POSITION;float3 normal:NORMAL;float4 col:COLOR;float2 uv:TEXCOORD0;};
 struct Vary {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;float3 v:TEXCOORD2;float2 uv:TEXCOORD3;float4 col:COLOR;};
 Vary vert(App a){
   Vary o;
   float4 w=mul(unity_ObjectToWorld,a.pos);
   o.pos=UnityObjectToClipPos(a.pos);
   o.p=mul(_ToStation,w).xyz;
   o.n=mul((float3x3)_ToStation,UnityObjectToWorldNormal(a.normal));
   o.v=mul((float3x3)_ToStation,_WorldSpaceCameraPos-w.xyz);
   o.uv=a.uv;o.col=a.col;return o;
 }
 float3 bulb(float3 ray,float3 color,float3 n,float3 eye,float3 albedo,float3 spec,float gloss){
   float dd=dot(ray,ray)+.0001;
   float3 l=ray*rsqrt(dd);
   float lambert=saturate(dot(n,l));
   float highlight=pow(saturate(dot(n,normalize(l+eye))),gloss);
   return (albedo*(.12+.88*lambert)+spec*highlight)*color/(.35+dd*1.8);
 }
 float4 frag(Vary i, float side:VFACE):SV_Target {
   float3 n=normalize(i.n)*sign(side),eye=normalize(i.v);
   float3 a=tex2D(_MainTex,i.uv).rgb*i.col.rgb*_Tint.rgb;
   float metal=_Finish.x,shine=_Finish.y,self=_Finish.z;
   float3 reflectivity=lerp(float3(1,1,1),saturate(1.7*a+.08),saturate(metal*2))*metal;
   float3 primary=lerp(float3(1.08,.915,.703),float3(.73,.027,.006),_Night)*_Pulse;
   float3 edge=lerp(float3(.44,.594,.661),float3(.311,.005,.002),_Night);
   float3 fill=lerp(float3(.158,.183,.191),float3(.118,.006,.0026),_Night);
   float3 c=fill*a*(.68+.32*n.y);
   c+=bulb(float3(-.04,.536,.671)-i.p,primary,n,eye,a,reflectivity,shine);
   c+=bulb(float3(.873,.234,.032)-i.p,edge,n,eye,a,reflectivity,shine);
   c+=bulb(float3(-.754,.21,-.169)-i.p,primary*.48,n,eye,a,reflectivity,shine);
   // Soft reflected strips in instrument crystals and brushed brass.
   float3 r=reflect(-eye,n);
   float strip=exp2(-135*abs(r.y-.38-r.x*.16));
   float loop=exp2(-48*abs(length(r.xy-float2(.15,.34))-.081));
   float grazing=pow(1-saturate(dot(n,eye)),3);
   c+=reflectivity*((strip+.7*loop)*primary*.39+edge*grazing*.4);
   c*=saturate(1.1-.22*abs(i.p.x)-.12*abs(i.p.z)-.2*abs(i.p.y));
   if(self>0){
    float3 lit=a*self*lerp(float3(1,1,1),float3(.941,.086,.01),_Night);
    if(self>1.5)lit=lerp(lit,float3(dot(a,float3(.24,.66,.1))*.83,.004,.001),_Night);
    c+=lit*_Pulse;
   }
   float alpha=_Finish.w>0?saturate(.042+.38*grazing+.065*strip):1;
   return float4(c,alpha);
 }
 ENDCG
 }
}
}

