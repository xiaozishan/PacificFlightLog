Shader "TenGo/Portrait"{
Properties {
_MainTex("Epidermis",2D)="white"{}
_Layer("Layer",Float)=0
_Silver("Age",Float)=0
}
SubShader{
 Tags{"RenderType"="Opaque" "Queue"="Geometry"} Cull Off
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
  sampler2D _MainTex;
  float _Layer,_Silver;
  struct Input{float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
  struct Frame{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 wp:TEXCOORD2;SHADOW_COORDS(3)};
  Frame vert(Input v){
   Frame o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.n=UnityObjectToWorldNormal(v.normal);
   o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;TRANSFER_SHADOW(o);return o;
  }
  float4 frag(Frame i,float face:VFACE):SV_Target{
    float4 a=tex2D(_MainTex,i.uv);
    float3 n=normalize(i.n+0.00000001)*sign(face),v=normalize(_WorldSpaceCameraPos-i.wp),l=normalize(_Sun.xyz);
    float ndv=saturate(dot(n,v)),ndl=dot(l,n),ndh=saturate(dot(normalize(v+l),n));
    float s=SHADOW_ATTENUATION(i);
    float3 hemi=lerp(float3(.16,.14,.135),.19+_AmbientSky.rgb*1.11,n.y*.5+.5);
    float3 c=max(a.rgb,.0004);
    if(_Layer<.5){
       float3 wrap=saturate((ndl+float3(.36,.25,.21))/float3(1.36,1.25,1.21));
       float3 rim=float3(.16,.042,.021)*pow(1-ndv,3)*saturate(-ndl);
       c*=float3(.76,.73,.70);
       c=c*(hemi+wrap*_Radiance.rgb*(s*.78+.22))+(rim+pow(ndh,33)*.058*s)*_Radiance.rgb;
    }else if(_Layer<1.5){
       clip(a.a-.25);
       c=c*(hemi+.12+saturate(ndl)*s*_Radiance.rgb)*.66+(.48*pow(ndh,108)+.052*pow(1-ndv,3))*_Radiance.rgb;
    }else{
       clip(a.a-(_Layer>4.5?.36:.34));
       if(_Layer>4.5)c=lerp(c*float3(.46,.33,.25),.18+sqrt(c)*.97,_Silver);
       else if(_Layer<3.5)c=c*.28+.009+_Silver*.028;
       else c*=.39;
       c=c*(hemi+_Radiance.rgb*saturate(ndl)*s)+pow(1-ndv,4)*.022;
    }
    return float4(atmosphere(c,i.wp),1);
  }
  ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
Fallback "Diffuse"
}
