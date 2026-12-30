Shader "TenGo/EngineWatch" {
Properties {
 _MainTex("Engraved scales",2D)="white" {}
 _Glass("Glass",Float)=0
 _DepthWrite("Depth write",Float)=1
 _Src("Source",Float)=1
 _Dst("Destination",Float)=0
}
SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
 Cull Off ZWrite [_DepthWrite] Blend [_Src] [_Dst]
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4x4 _ToStation;
 float4 _Alarms,_Power,_Motion;
 float _Glass,_Japanese;
 struct App {float4 pos:POSITION;float3 normal:NORMAL;float4 col:COLOR;float2 uv:TEXCOORD0;float4 finish:TEXCOORD1;};
 struct Vary {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;float2 uv:TEXCOORD2;half4 col:COLOR;half3 f:TEXCOORD3;};
 Vary vert(App a){
   Vary o;
   float4 w=mul(unity_ObjectToWorld,a.pos);
   o.pos=UnityObjectToClipPos(a.pos);
   o.p=mul(_ToStation,w).xyz;
   o.n=mul((float3x3)_ToStation,UnityObjectToWorldNormal(a.normal));
   o.uv=a.uv+float2(_Japanese*.5,0);
   o.col=a.col;o.f=a.finish.xyz;
   float channel=a.finish.w;
   if(channel<-.5){
      float3 base=lerp(float3(.65,.85,.96),float3(.63,.705,.51),_Japanese);
      o.col.rgb*=lerp(base,float3(.39,.52,.43),_Motion.w);
   }
   if(channel>.5){
      float litLamp=channel<1.5?_Alarms.x:channel<2.5?_Alarms.y:channel<3.5?_Alarms.z:_Alarms.w;
      o.f.z*=litLamp;
      o.col.rgb*=.074+.926*litLamp;
   }
   return o;
 }
 float3 bulb(float3 ray,float3 color,float3 n,float3 eye,float3 albedo,float3 spec,float gloss){
   float dd=dot(ray,ray)+.0001;
   float3 l=ray*rsqrt(dd);
   float lambert=saturate(dot(n,l));
   float highlight=pow(saturate(dot(n,normalize(l+eye))),gloss);
   return (albedo*(.08+.92*lambert)+spec*highlight)*color/(.42+dd*1.34);
 }
 float4 frag(Vary i, float side:VFACE):SV_Target {
   float3 n=normalize(i.n)*sign(side),eye=normalize(-i.p);
   float3 a=tex2D(_MainTex,i.uv).rgb*i.col.rgb;
   float gloss=i.f.y,self=i.f.z;
   float3 spec=lerp(float3(1,1,1),saturate(1.76*a+.073),saturate(i.f.x*1.9))*i.f.x;
   float3 key=lerp(float3(1.07,.853,.625),float3(.748,.172,.077),_Power.y)*_Power.x;
   float3 rim=lerp(float3(.37,.609,.79),float3(.113,.181,.239),_Power.y)*_Power.x;
   float3 fill=lerp(float3(.168,.207,.229),float3(.088,.058,.044),_Power.y);
   float3 c=a*fill*(.68+.32*n.y);
   c+=bulb(float3(-.17,.356,.378)-i.p,key,n,eye,a,spec,gloss);
   c+=bulb(float3(.889,.263,.134)-i.p,rim,n,eye,a,spec,gloss);
   float3 r=reflect(-eye,n);
   float grazing=pow(1-saturate(dot(n,eye)),3);
   float band=exp2(-102.0*abs(r.y-.308-.19*r.x));
   c+=spec*((band*.65+.11)*key+rim*grazing*.62);
   // Bake corner darkening into the room's reference frame. The depth buffer
   // remains isolated from the exterior ocean and the ship's own shadow map.
   float edge=saturate(1.13-.218*abs(i.p.x)-.16*abs(i.p.z)-.214*abs(i.p.y));
   float2 q=float2(abs(i.p.x),i.p.y);
   float hole=min(length(q-float2(.298,-.007))-.128,length(q-float2(.57,-.045))-.10);
   float recess=saturate((i.p.z-.817)*32);
   edge*=1-.57*recess*saturate(1-abs(hole)*32);
   edge*=.74+.26*saturate((i.p.y+.42)*4);
   c*=edge;
   float flicker=1+.16*sin(_Motion.x*19)+.083*cos(_Motion.x*26);
   float fire=_Power.z*flicker*saturate(abs(i.p.x)*.69+.05);
   c+=fire*(a+.027)*float3(1.16,.15,.022);
   float stain=1-smoothstep(-.703,-.315,i.p.y+.021*sin(i.p.x*6+_Motion.x*3));
   c=lerp(c,c*float3(.3,.53,.64)+rim*(.04+.22*grazing),stain*_Power.w);
   if(self>0){
      float3 glow=self>1?float3(1,1,1):lerp(float3(1,1,1),float3(.878,.587,.257),_Power.y);
      c+=a*self*glow*(.79+.21*_Power.x);
   }
   float alpha=1;
   if(_Glass>.5){
      c+=.72*band*key;
      alpha=saturate(.042+.35*grazing+.076*band);
   }
   return float4(c,alpha);
 }
 ENDCG
 }
}
}


