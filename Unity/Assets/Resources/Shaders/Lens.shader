Shader "TenGo/Lens" {
Properties{_MainTex("Input",2D)="white"{}}
SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.5
 #include "Weather.cginc"
 sampler2D _MainTex;float4 _MainTex_TexelSize,_SunUV;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);int _AO,_Pocket;float _Rain,_Exposure;
 float eye(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));}
 float3 raw(float2 uv){return tex2Dlod(_MainTex,float4(uv,0,0)).rgb;}
 float3 film(float3 x){return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));}
 float4 frag(v2f_img i):SV_Target{
   float2 p=i.uv,du=p,dx=abs(_MainTex_TexelSize.xy);
   #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0)du.y=1-du.y;
   #endif
   float z=eye(du);float3 col=raw(p);float l=dot(col,float3(.25,.64,.11));
   float2 pix=p/dx;
   float rand=frac(52.9829189*frac(dot(pix,float2(.06711,.005837))));
   if(_AO>0&&z<1100){
     float A=0;float radius=clamp(1.5/z,.003,.034)*.52;
     float dzX=eye(du+float2(dx.x,0))-z,dzY=eye(du+float2(0,dx.y))-z;
     [loop]for(int j=0;j<_AO;j++){
        float ang=j*2.39996+rand*6.283185;float R=(j+.5)/_AO;
        float2 s=float2(cos(ang)*dx.x/dx.y,sin(ang))*radius*R;
        float b=eye(du+s);float diff=z-b;float range=max(.02,z*radius*4.5);
        A+=smoothstep(.009,.27,(diff+clamp(dot(s/dx,float2(dzX,dzY)),-range*.2,range*.2))/range)*(1-smoothstep(.36,1,abs(diff)/range));
     }
     col*=1-saturate(1.28*A/_AO)*.91;
   }
   float3 glow=0;float2 sun=_SunUV.xy;
   float2 dir=(sun-p)*.019;
   if(_Pocket!=0){
     float3 plus=raw(p+dx*float2(2,1))+raw(p+dx*float2(-1,-2));
     glow+=max(0,plus*.5-.94)*.115;
     if(_SunUV.z>0&&distance(sun,p)<.9)glow+=max(0,raw(p+dir*5.5)-.6)*.077*saturate(1.-distance(sun,p));
   }else{
   if(_SunUV.z>0){
    [unroll]for(int j=0;j<14;j++){
      float2 s=p+dir*(j+rand);float3 tap=raw(s);
      glow+=max(0,tap-.6)*.011;
    }
    glow*=saturate(1.-distance(sun,p)*1.2);
   }
   [unroll]for(int k=0;k<8;k++){
      float ang=k*2.399963;
      float3 t=raw(p+float2(cos(ang),sin(ang))*dx*(3.+(k+rand)*2.6));
      glow+=max(0,t-1.05)*.019;
   }
   }
   if(_Rain>.03){
     float2 a=p*float2(210,6);a.x+=a.y*3.6;a.y+=_Chrono*8;
     float m=noise2(floor(a)*14.3);
     col+=.127*_Rain*smoothstep(.91,.997,m)*(1-frac(a.x))*sin(3.14*frac(a.y));
   }
   float vignette=1.-.27*pow(saturate(dot(p-.5,p-.5)*2.6),1.23);
   col=film(max(0,(col+glow))*_Exposure*vignette);
   col=lerp(dot(col,float3(.23,.65,.12)).xxx,col,1.065);
   col=col*float3(1.03,1.008,.965)+float3(.003,.008,.014);
   return float4(col+(rand-.5)*.005,1);
 }
 ENDCG
 }
}
}
