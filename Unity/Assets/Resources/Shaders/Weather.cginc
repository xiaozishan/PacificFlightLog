#ifndef TENGO_WEATHER
#define TENGO_WEATHER
#include "UnityCG.cginc"
sampler2D _Grain;
float4 _Sun,_Weather,_Wind,_AmbientSky,_Horizon,_Radiance,_Explosion;
float _Chrono;
float4 _CoreStorm;
float noise2(float2 p){return tex2Dlod(_Grain,float4((p+.5)/256.,0,0)).x;}
float noise3(float3 p){
 float z=floor(p.z); float f=frac(p.z);f=f*f*(3.-2.*f);
 float2 st=(p.xy+float2(37.,17.)*z+0.5)/256.;
 float2 xy=tex2Dlod(_Grain,float4(st,0,0)).rg;
 return lerp(xy.x,xy.y,f);
}
float haze(float3 wp){
 float d=distance(wp,_WorldSpaceCameraPos);
 float h=saturate((max(wp.y,_WorldSpaceCameraPos.y)-_Weather.z+60)/180);
 return 1-exp(-pow(d*_Weather.x*(1.+12*h),1.32));
}
float3 skyLow(float3 r){
 float v=saturate(r.y);
 float3 c=lerp(_Horizon.rgb,_AmbientSky.rgb,pow(v,.42));
 float mu=saturate(dot(r,_Sun.xyz));
 return c+_Radiance.rgb*(pow(mu,12)*.125+pow(mu,256)*.68+pow(mu,4500)*4.1);
}
float3 atmosphere(float3 col,float3 pos) {
 float3 d=normalize(pos-_WorldSpaceCameraPos);
 float3 air=lerp(_Horizon.rgb,skyLow(d),.48);
 return lerp(col,air,haze(pos));
}
float3 flash(float3 wp){float3 d=_Explosion.xyz-wp;return float3(1,.46,.13)*_Explosion.w*9000/(9000+dot(d,d));}
#endif
