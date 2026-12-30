Shader "TenGo/DeckSea" {
SubShader {
 Tags{"Queue"="Geometry+345" "RenderType"="Opaque"}
 Cull Off ZWrite On
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "Weather.cginc"
 // Four directional spectra are integrated on the CPU, so the vertex stage
 // needs only a wavevector, clockwise phase and amplitude. The phase does
 // not depend on the camera, and adjacent comoving rings never restart.
 float4 _SwellPacket[16];
 float4 _Wake[10],_Dims[10];
 int _BoatCount;
 struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half2 gains:TEXCOORD2;};
 V vert(float4 v:POSITION){
  V o;
  float3 p=mul(unity_ObjectToWorld,v).xyz;
  float2 q=p.xz;
  float range=distance(_WorldSpaceCameraPos,p);
  float2 dn=0,disp=0;
  float y=0,peak=0;
  [unroll]for(int j=0;j<16;j++){
    float4 b=_SwellPacket[j];
    float s,c;sincos(dot(b.xy,q)+b.z,s,c);
    float k2=dot(b.xy,b.xy);
    float fade=saturate(1.37-range*range*k2*.0000041);
    float a=b.w*fade;
    dn+=b.xy*(a*c);
    y+=s*a;
    peak+=s*a*min(3.,sqrt(k2));
    disp+=b.xy*(a*c*.43*rsqrt(max(.000003,k2)));
  }
  p.y+=y;p.xz+=disp;
  o.world=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
  o.normal=normalize(float3(-dn.x,1.-.34*peak,-dn.y));
  o.gains=half2(peak,saturate(1.-range*.00065));return o;
 }
 half4 frag(V i):SV_Target{
  float3 p=i.world,eye=_WorldSpaceCameraPos-p;
  float d=max(.001,length(eye));half3 look=eye/d;
  float2 base=p.xz;float t=_Chrono;
  // Independent, non-commensurate world projections keep narrow ripple maps
  // from turning into stripes as the view slides along the flight deck.
  half4 wide=tex2D(_Grain,(base*float2(.0228,.0313)+t*float2(.029,.016))/256.);
  float2 q=base+wide.rg*13.3;
  float2 a=mul(float2x2(.785,.619,-.619,.785),q);
  float2 b=mul(float2x2(-.327,.945,.945,.327),q);
  half4 r=tex2D(_Grain,(a*float2(.543,1.21)-t*float2(.908,.275))/256.);
  half4 s=tex2D(_Grain,(b*float2(1.41,2.04)+t*float2(-.14,1.2))/256.);
  half4 fine=tex2D(_Grain,(q.yx*float2(6.7,8.4)+t*.39)/256.);
  half2 dn=(r.ba+s.gr-1)*.105+(fine.ba-.5)*.13+(wide.ba-.5)*.062;
  half3 n=normalize(i.normal+half3(dn.x,0,dn.y)*max(.42,_Wind.z));
  half fr=1.-saturate(dot(n,look));fr=fr*fr;fr=.027+.923*fr*fr;
  half3 ray=reflect(-look,n);
  half ndl=saturate(dot(n,_Sun.xyz)),glint=saturate(dot(ray,_Sun.xyz));
  half3 sky=lerp(_Horizon.rgb*.91,_AmbientSky.rgb*.80,sqrt(saturate(ray.y)));
  sky+=_Radiance.rgb*pow(glint,12.)*.12;
  half3 water=lerp(half3(.006,.026,.041),half3(.023,.099,.132),saturate(.25+wide.b*.38+i.world.y*.27+i.gains.x*.74))*(.52+.85*ndl);
  half spray=0,occlusion=0;
  half foam=dot(half4(r.x,wide.x,s.y,fine.w),half4(.36,.26,.22,.16));
  [loop]for(int j=0;j<_BoatCount;j++){
    float4 ship=_Dims[j];float2 rel=base-_Wake[j].xy;
    if(ship.x<1||dot(rel,rel)>1900000.)continue;
    float2 tangent=_Wake[j].zw;
    float z=dot(rel,tangent),x=abs(rel.x*tangent.y-rel.y*tangent.x);
    float aft=-z-ship.x;
    if(aft>ship.x*8.||z>ship.x+22.)continue;
    float a=ship.x-z;
    float along=abs(z)/max(1.,ship.x);
    float wall=x-ship.y*sqrt(saturate(1.-along*along*along));
    half shoulder=1.-smoothstep(0,8.,abs(wall));
    shoulder*=1.-smoothstep(.98,1.11,along);
    float kelvin=abs(x-.236*a-(foam-.5)*(6.7+.103*a));
    half wake=(1.-smoothstep(0.,12.+a*.046,kelvin))*smoothstep(1,19,a)*(1.-smoothstep(ship.x,ship.x*6.,a));
    half wash=(1.-smoothstep(ship.y*.18,ship.y*1.26+max(0,aft)*.122,x))*smoothstep(-5.,4.,aft)*(1.-smoothstep(0.,ship.x*7.,aft));
    spray+=(wash+wake*.83+shoulder*.86)*ship.z*smoothstep(.25,.78,foam+.11*wash);
    half edge=(1.-smoothstep(.92,1.28,along))*(1.-smoothstep(0.,27.,abs(wall)));
    occlusion+=edge;
    sky=lerp(sky,half3(.071,.107,.143),saturate(edge*(.82+dn.y)));
  }
  half3 col=lerp(water,sky,fr);
  col+=_Radiance.rgb*(pow(glint,490.)*2.6+pow(glint,80.)*.31+pow(glint,11.)*.033);
  col=(col+flash(p)*(.09+fr))*(1.-.57*saturate(occlusion));
  spray+=smoothstep(.115,.32,i.gains.x+(foam-.6)*.28)*i.gains.y;
  if(_CoreStorm.z>.001){
    half factor=_CoreStorm.z*(1.-smoothstep(165.,473.,length(base-_CoreStorm.xy)));
    spray+=factor*(.15+1.38*foam);col*=1.-.52*factor;
  }
  col=lerp(col,lerp(half3(.26,.36,.4),half3(.76,.873,.91),foam)*(.66+.56*ndl),saturate(spray));
  return half4(lerp(col,_Horizon.rgb,1.-exp(-pow(d*_Weather.x,1.29))),1);
 }
 ENDCG
 }
}
}
