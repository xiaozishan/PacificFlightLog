Shader "TenGo/Vortex" {
 Properties {
    [HideInInspector] _Face("Face",Float)=1
    [HideInInspector] _Compare("Depth",Float)=8
    [HideInInspector] _Twister("Clock, strength, flash",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags{"Queue"="Transparent-20" "RenderType"="Transparent" "DisableBatching"="True"}
  Cull [_Face] ZWrite Off ZTest [_Compare] Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Weather.cginc"
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   float4 _Twister;
   int _Samples;
   struct app {float4 v:POSITION;float4 uv:TEXCOORD0;};
   struct v2f {float4 pos:SV_POSITION;float3 local:TEXCOORD0;float4 uv:TEXCOORD1;float4 screen:TEXCOORD2;float4 tint:COLOR;};
   float2 bend(float y,float t){
      return saturate(y*.004)*(float2(47*sin(y*.0058+t*.42),53*sin(y*.0047-t*.23))+float2(.103,-.057)*y);
   }
   float radius(float h){return (102+117*h+428*h*h*h+23*exp(-h*21.))*(.82+.18*_Twister.y);}
   float2 swirl(float2 d,float a){
      float s,c;sincos(a,s,c);
      return float2(c*d.x-s*d.y,s*d.x+c*d.y);
   }
   v2f vert(app v){
      v2f o; o.tint=1;o.uv=v.uv;o.local=v.v.xyz;
      if(v.uv.w>.5){
         float3 r=v.v.xyz;
         float t=_Twister.x,kind=v.uv.w;
         bool mist=kind>1.5&&kind<2.5;
         bool flake=kind>2.5;
         float age=frac(v.uv.z+t*(flake?.075+.072*r.z:mist?.17+.14*r.z:.37+.34*r.z));
         float y=flake?age*(310+800*r.x):mist?age*(58+113*r.x):(.6+sin(3.14159*age)*(6+80*r.x*r.x)+age*5);
         float rad=radius(y/1590.)*(1.+.9*r.y)+(1.-age)*(flake?84:mist?142:230)*(.3+.7*r.x);
         float theta=6.28318*r.y+(.27+.26*r.z)*t-.004*y;
         float2 xz=swirl(float2(rad,0),theta);
         float2 q=xz+bend(y,t);
         float3 center=float3(q.x,y,q.y);
         float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
         float3 view=normalize(eye-center);
         float3 a=normalize(float3(-xz.y,flake?17:mist?10:10-18*age,xz.x));
         float3 b=normalize(cross(view,a)+float3(0,.0001,.0001));
         if(mist) a=normalize(cross(b,view));
         float extent=flake?.25+1.18*r.z:mist?15.+27.*age+13*r.x:.62+3.52*r.z;
         if(flake) b*=cos(t*(4+8*r.x)+6*r.z);
         o.local=center+extent*(a*v.uv.x+b*v.uv.y*(mist?.65:flake?.32:.065));
         float front=smoothstep(-.73,.18,dot(normalize(xz),view.xz));
         float alpha=saturate(min(age,1-age)*6.)*front*_Twister.y;
         float3 tint=flake?float3(.03,.04,.06):float3(.7,.85,.94)*(.55+.42*r.z);
         o.tint=float4(tint+_Twister.z*float3(.42,.58,1),alpha*(mist?.103:flake?.79:.72));
         o.uv.z=r.y*213+t*.51;
      }
      o.pos=UnityObjectToClipPos(float4(o.local,1));
      o.screen=ComputeScreenPos(o.pos);return o;
   }
   float4 frag(v2f i):SV_Target{
      if(i.uv.w>.5){
         float2 p=i.uv.xy;
         float mask=saturate(1.-dot(p,p));
         if(i.uv.w>1.5&&i.uv.w<2.5){
            float n=.67*noise2(p*3.4+i.uv.z)+.33*noise2(p*12.8+i.uv.z);
            mask=smoothstep(0.,1.,mask+(n-.65)*1.15)*mask;
         }
         if(i.uv.w>2.5) mask=saturate(5.*mask);
         float a=mask*i.tint.a;
         return float4(atmosphere(i.tint.rgb,mul(unity_ObjectToWorld,float4(i.local,1)).xyz)*a,a);
      }
      float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
      float3 dir=normalize(i.local-eye);
      float3 inv=rcp(dir+1e-7);
      float3 nearBox=min((float3(-1080,-5,-1080)-eye)*inv,(float3(1080,1590,1080)-eye)*inv);
      float travel=max(0.,max(max(nearBox.x,nearBox.y),nearBox.z));
      float3 wd=mul((float3x3)unity_ObjectToWorld,dir);
      float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
      float endDist=min(length(i.local-eye),depth/max(.001,-mul((float3x3)UNITY_MATRIX_V,wd).z));
      if(dir.y<-.0001)endDist=min(endDist,(-.7-eye.y)/dir.y);
      clip(endDist-travel);
      float t=_Twister.x, power=_Twister.y;
      float3 lightDir=mul((float3x3)unity_WorldToObject,_Sun.xyz);
      float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837))));
      float transmission=1;
      float3 accum=0;
      float avg=0;
      float quality=_Samples<10?1.7:1.;
      [loop]for(int k=0;k<76;k++){
         if(travel>=endDist||transmission<.014)break;
         float3 pos=eye+dir*travel;
         float y=max(0.,pos.y),h=y/1590.;
         float2 d=pos.xz-bend(y,t);
         float R=radius(h);
         float radial=length(d);
         float splash=saturate(1.-y/185.);
         float clearance=radial-1.54*R-217*splash;
         if(clearance>4.){
            travel+=max(3.,clearance/(1.07+1.55*abs(dir.y)));continue;
         }
         float stepSize=min(endDist-travel,quality*(min(37.,R*.10)+1.4+2.1*splash));
         float sampleAt=travel+stepSize*(.17+.64*jitter);
         travel+=stepSize;
         d+=dir.xz*(stepSize*(.17+.64*jitter));
         y=max(0.,eye.y+dir.y*sampleAt);
         radial=length(d);
         float2 a=swirl(d,-.55*t+.007*y+sin(y*.0061-t*.53)*.61);
         float2 b=swirl(d,-.31*t-.0043*y);
         float3 uv=float3(a/(R*.58),(y-58.*t)*.0091);
         float broad=noise3(uv);
         float ridge=noise3(float3(b/(R*.218),y*.018-t*.72)+broad*.9);
         float grain=noise3(uv*5.9+ridge);
         float f=.51*broad+.32*ridge+.17*grain;
         float dist=radial/R;
         float body=1.-smoothstep(.28,1.19,dist+(.55-f)*1.2);
         float tufts=saturate((f-.43)*4.)*(1.-smoothstep(.97,1.5,dist));
         float sprayR=radial/(R+210.*splash);
         float mist=splash*splash*(1.-smoothstep(.19,1.,sprayR+(.48-f)*.62))*saturate(f*2.4-.35);
         float density=(body*(.015+.017*f)+tufts*.017)*(1.-.44*h)+.029*mist;
         density*=smoothstep(0.,.85,power)*(1.-smoothstep(1270.,1589.8,y));
         float alpha=1.-exp(-density*stepSize);
         float face=dot(d,lightDir.xz)/max(radial,.01);
         float rim=saturate(.39+.51*face+.72*(f-.5));
         float3 col=lerp(float3(.019,.026,.041),float3(.27,.33,.405),rim*(.19+.79*saturate(dist)));
         col*=.58+.91*_AmbientSky.rgb;
         col+=.083*_Radiance.rgb*rim*ridge+float3(.045,.05,.066)*grain*grain;
         col=lerp(col,float3(.48,.61,.69)*(.57+.6*f),saturate(mist*1.46));
         col+=float3(.54,.71,1.2)*_Twister.z*(.29+ridge*ridge)*smoothstep(12,190,y);
         accum+=transmission*alpha*col;
         avg+=transmission*alpha*sampleAt;
         transmission*=1.-alpha;
      }
      float opacity=1.-transmission;
      clip(opacity-.002);
      float3 world=_WorldSpaceCameraPos+wd*(avg/opacity);
      return float4(atmosphere(accum/opacity,world)*opacity,opacity);
   }
   ENDCG
  }
 }
}
