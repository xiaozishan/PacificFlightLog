Shader "TenGo/Cloud" {
SubShader{
 Tags{"Queue"="Background" "RenderType"="Background"} Cull Off ZWrite Off ZTest Always
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "Weather.cginc"
 struct v2f{float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 v2f vert(float4 vertex:POSITION){v2f o;o.pos=UnityObjectToClipPos(vertex);o.ray=mul((float3x3)unity_ObjectToWorld,vertex.xyz);return o;}
 int _Pocket;
 float nebula(float3 q){
   q.xz-=_Wind.xy*_Chrono;
   float3 p=q.xzy*float3(.00135,.00135,.0035);
   float e=noise3(p)*.52+noise3(p*2.11+23.8)*.245+noise3(p*4.32)*.135;
   if(_Pocket==0)e+=noise3(p*9.1)*.069+noise3(p*20.3)*.031;
   else e+=.05;
   if(_CoreStorm.z>.001){
      float2 q2=q.xz-_CoreStorm.xy;
      float str=_CoreStorm.z*(1.-smoothstep(320.,1875.,length(q2)));
      float angle=atan2(q2.y,q2.x)+length(q2)*.0034-.19*_Chrono;
      e+=str*(.12+.045*sin(4*angle)+.1*noise2(q2*.011-.12*_Chrono));
   }
   return saturate((e-.385+.155*(_Weather.w-.65)-.19*pow(abs(q.y-(_Weather.z+310))*.0023,2))*4.5);
 }
 int _Samples;
 float4 frag(v2f i):SV_Target{
   float3 d=normalize(i.ray),o=_WorldSpaceCameraPos;float mu=saturate(dot(d,_Sun.xyz));
   float3 air=skyLow(d);float ch=_Weather.z;
   if(d.y<=0 && o.y<ch-130)return float4(air,1);
   float2 bounds=(float2(ch-130,ch+780)-o.y)/(d.y+1e-6);
   float a=max(0,min(bounds.x,bounds.y)),b=min(21000,max(bounds.x,bounds.y));
   if(a>b)return float4(air,1);
   float stride=min(_Pocket==0?360.:560.,(b-a)/max(1,_Samples));
   float j=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
   float t=a+(.415+.15*j)*stride,trans=1;float3 radiance=0;
   [loop]for(int k=0;k<_Samples;k++,t+=stride){
     float3 q=o+t*d;float dens=nebula(q);
     if(dens<.003)continue;
     float l=_Pocket==0?nebula(q+_Sun.xyz*153):saturate(.58*dens+.3-(q.y-ch)*.00055);
     float scatter=saturate(.31+dens*.42-l*.86+(q.y-ch)*.0008);
     float3 lum=lerp(float3(.104,.139,.174),float3(.66,.726,.76),scatter);
     lum*=(1.-.45*_Weather.y)*(.6+.6*_AmbientSky.rgb);
     lum+=_Radiance.rgb*(.22+pow(mu,16.)*.87)*pow(1.-l,3)*(.45+.55*scatter);
     float extinction=1.-exp(-dens*stride*.009);
     radiance+=trans*extinction*lum;trans*=1.-extinction;if(trans<.012)break;
   }
   float3 sky=radiance+air*trans;
   sky=lerp(sky,_Horizon.rgb,smoothstep(2800,17000,a)*.90);
   return float4(sky,1);
 }
 ENDCG
 }
}
}
