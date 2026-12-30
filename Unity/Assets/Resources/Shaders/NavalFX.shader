Shader "TenGo/NavalFX" {
SubShader {
 Tags { "Queue"="Transparent+26" "RenderType"="Transparent" "IgnoreProjector"="True" }
 ZWrite Off ZTest LEqual Cull Off
 Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Weather.cginc"
 #include "SeaBands.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 UNITY_DECLARE_TEX2DARRAY(_Displace);
 float _Spectral;
 // Match the triangular patch blending, wavelengths and distance fade in Swell.
 // Only the foam annulus evaluates the water transform, in the vertex stage.
 float2 phaseOffset(float2 index){
   float3 r=frac(index.xyx*float3(.1031,.1030,.0973));
   r+=dot(r,r.yzx+33.33);return frac((r.xx+r.yz)*r.zy);
 }
 float3 bandShift(float2 p,int band,float footprint){
   float L=extent(band);
   float2 uv=rotateVec(p,orientation(band)*float2(1,-1))/L;
   float2 cell=float2(uv.x-uv.y*.57735027,uv.y*1.15470054)*1.67+band*27.45;
   float2 id=floor(cell),f=frac(cell);
   float side=step(1,f.x+f.y);float2 r=lerp(f,1-f,side);
   float3 weight=max(0,float3(1-r.x-r.y,r));
   weight=normalize(weight*weight*(3-2*weight));
   float lod=clamp(log2(max(.00001,footprint*256./L)),0,8);
   float3 sum=0;
   [unroll]for(int u=0;u<3;u++){
      float2 vertex=u==0?float2(side,side):u==1?float2(1-side,side):float2(side,1-side);
      float2 st=uv+phaseOffset(id+vertex)+.5/256.;
      sum+=weight[u]*UNITY_SAMPLE_TEX2DARRAY_LOD(_Displace,float3(st,band),lod).xyz;
   }
   return sum;
 }
 void ripple(inout float3 p,float2 orig,float2 dir,float lambda,float A,float offset,float d){
   float k=6.2831853/lambda;float angle=(dot(dir,orig)*k-sqrt(9.81*k)*_Chrono)+offset;
   float s,c;sincos(angle,s,c);A*=(1-smoothstep(lambda*38.,lambda*110.,d))*_Wind.z;
   p.y+=s*A;p.xz+=dir*c*A*.54;
 }
 float3 seaSurface(float3 p){
   float2 q=p.xz;float d=length(p-_WorldSpaceCameraPos);
   if(_Spectral>.5){
      [unroll]for(int j=0;j<5;j++){
         if(d*.013<=extent(j)*.6)p+=bandShift(q,j,d*.011);
      }
   }else{
      ripple(p,q,float2(.8,.6),112.65,.83,1.4,d);ripple(p,q,float2(.066,.998),62.18,.45,3.6,d);
      ripple(p,q,float2(.971,-.239),39.86,.32,0,d);ripple(p,q,float2(.71,.704),23.62,.24,1.37,d);
      ripple(p,q,float2(.89,.455),17.36,.19,4.62,d);ripple(p,q,float2(.6,-.8),12.53,.112,.51,d);
      ripple(p,q,float2(-.68,.733),9.61,.082,2.22,d);ripple(p,q,float2(.98,.2),6.42,.065,5.61,d);
      ripple(p,q,float2(.89,-.455),4.65,.04,.83,d);ripple(p,q,float2(.41,.912),3.1,.029,4.75,d);
      ripple(p,q,float2(.77,.638),1.97,.018,1.62,d);ripple(p,q,float2(-.211,.977),1.1,.011,.28,d);
   }
   return p;
 }
 struct app { float4 vertex:POSITION; float4 uv:TEXCOORD0; float4 flow:TEXCOORD1; float4 dye:COLOR; };
 struct v2f {
    float4 pos:SV_POSITION;float4 tex:TEXCOORD0;float4 flow:TEXCOORD1;
    float4 w:TEXCOORD2;float4 sp:TEXCOORD3;float4 dye:TEXCOORD4;
 };
 v2f vert(app v){
    v2f o;
    float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
    UNITY_BRANCH if(v.uv.w>6.5)world=seaSurface(world);
    o.w=float4(world,-mul(UNITY_MATRIX_V,float4(world,1)).z);
    o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
    o.sp=ComputeScreenPos(o.pos);o.tex=v.uv;o.flow=v.flow;o.dye=v.dye;
    return o;
 }
 float liquid(float2 p){
   return noise2(p)*.49+noise2(p*2.13+43)*.263+noise2(p*4.73-81)*.16+noise2(p*9.59)*.087;
 }
 float softZ(v2f i,float span){
   float raw=SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.sp));
   return saturate((LinearEyeDepth(raw)-i.w.w)/span);
 }
 float4 frag(v2f i):SV_Target{
    float2 q=i.tex.xy;
    float seed=i.tex.z,mode=i.tex.w,t=i.flow.w,r2=dot(q,q);
    float3 camera=i.w.xyz-_WorldSpaceCameraPos,ray=normalize(camera);
    float distanceToEye=length(camera);
    float a=i.dye.a,light=i.dye.x,heat=i.dye.y,rad=i.dye.z;
    float3 col=0;
    float emit=0;
    UNITY_BRANCH if(mode<2.5){
       clip(1-r2);
       float dz=sqrt(saturate(1-r2));
       float3 local=i.flow.xyz;
       float3 p=local*1.78+float3(seed,seed*.615-t*.59,seed*.827+t*.27);
       // Integrate a short view ray through each cloudlet. The chord's
       // length approaches zero at its edge; illumination uses the front
       // sample and an offset towards the sun to pick out the rolled ridges.
       float3 front=p-ray*(dz*.88),back=p+ray*(dz*.74);
       float n0=noise3(front),n1=noise3(p+.23),n2=noise3(back);
       float curl=.46*n0+.35*n1+.19*n2;
       float medium=noise3(front*2.39+curl*1.11);
       float fine=noise3(front*5.32+medium*1.73);
       float density=.51*curl+.29*medium+.20*fine;
       float core=1-r2+1.79*(density-.585);
       clip(core-.001);
       float body=smoothstep(0,.87,core)*smoothstep(0,.57,dz);
       float3 N=normalize(local-ray*dz+float3(medium-.5,n1-.5,fine-.5)*.69);
       float nl=saturate(dot(N,_Sun.xyz)*.54+.46);
       float lit=saturate(.47+1.74*(n0-noise3(front+.61*_Sun.xyz)));
       float rim=pow(1-dz,2);
       a*=body*softZ(i,max(.16,rad*.57));
       if(mode<.5){
          float shade=.34+nl*(.54+.83*lit)+.31*density;
          float3 ambient=.58+.51*_AmbientSky.rgb;
          col=light*(ambient+.12*_Radiance.rgb)*shade;
          col+=float3(.37,.29,.225)*rim*nl*.25;
          col+=float3(1.34,.32,.041)*(heat*heat)*(.24+lit);
          a*=saturate(.66+core*.57);
       }else if(mode<1.5){
          float flame=saturate(.88*heat+.65*core+.91*(fine-.67)-.44);
          float3 coal=float3(1.27,.086,.009);
          float3 bright=lerp(float3(5.9,1.32,.063),float3(13.2,8.49,3.2),flame*flame);
          col=light*lerp(coal,bright,flame)*(.68+1.04*density);
          emit=.34;
       }else{
          float brightness=.42+.35*nl+.47*lit+.18*density;
          col=light*float3(.68,.825,.88)*brightness*(.64+.44*_AmbientSky.rgb+.084*_Radiance.rgb);
          col+=.18*nl*rim;
          a*=.91;
       }
    }else if(mode<3.5){
       // Vertical streaks move up the jet first. Turbulence and gravity
       // then break each tip into finer wisps and individual falling drops.
       float phase=t*(1.64-.20*t);
       float ripple=noise2(i.w.xz*.68+seed+i.w.y*.71-t*.86)-.5;
       float2 st=float2(q.x*3.33+seed+ripple*.85,q.y*14.8-phase*2.4+seed*.613);
       float n=liquid(st);
       float cut=liquid(float2(q.x*12.6+n*1.6,q.y*16.34-phase*1.76)+seed);
       float edge=1-abs(q.x)+1.97*(n-.56)+.96*(cut-.5)+ripple*.23;
       float top=1-q.y+.24*(n-.63)+.095*(cut-.51);
       float tail=smoothstep(0,.09,q.y);
       float dissolve=smoothstep(1.05,5.5,t);
       a*=smoothstep(.005,.42,edge)*smoothstep(0,.19,top)*tail;
       a*=smoothstep(.08+.29*dissolve,.57+.19*dissolve,.58*n+.42*cut);
       a*=softZ(i,max(.18,rad*.48));
       float3 N=normalize(i.flow.xyz-ray*sqrt(saturate(1-q.x*q.x))+float3(n-.44,.25,cut-.48));
       float l=saturate(dot(N,_Sun.xyz)*.63+.55);
       float3 water=lerp(float3(.13,.24,.315),float3(.81,.894,.936),saturate(.81*n+.39*cut+.37*q.y));
       col=water*(.52+.46*l+.4*cut)*light*(.61+.48*_AmbientSky.rgb+.105*_Radiance.rgb);
       col+=.44*pow(saturate(cut+n*.42),7)*l;
    }else if(mode<4.5){
       clip(1-r2);
       float f=saturate(1-sqrt(r2));
       a*=f*f*softZ(i,max(.16,rad*.21));
       col=light*(float3(.92,.32,.042)+float3(5,3.4,1.39)*pow(f,5));
       emit=1;
    }else if(mode<5.5){
       a*=saturate((1-abs(q.x))*(1-q.y*q.y)*2.16);
       col=i.dye.rgb*(.62+.64*(1-abs(q.x)));
       emit=step(1.27,col.r)*.81;
    }else if(mode<6.5){
       clip(.98-abs(q.y+q.x*.16)-abs(q.x)*(.27+seed*.25));
       float edge=step(.67,abs(q.y+q.x*.16));
       col=light*(.52+.78*step(0,q.y+seed-.56))+.34*edge*saturate(sin(t));
       col+=float3(4.4,.78,.06)*heat*(.36+edge);
    }else{
       float2 st=i.w.xz*.78+float2(.34,-.91)*t+seed;
       float n=liquid(st*.67);
       float air=noise2(st*5.47+seed);
       float f=abs(q.x+1.12*(n-.5)+.12*(air-.5));
       float foam=1-smoothstep(.12,.95,f);
       float broken=smoothstep(.37,.79,n+.21*air);
       a*=foam*broken*(1-smoothstep(.82,1,abs(q.x)));
       col=lerp(float3(.17,.35,.41),float3(.79,.905,.944),saturate(n*.91+air*.37+foam*.28));
       col*=.74+.37*_AmbientSky.rgb+.077*_Radiance.rgb;
    }
    clip(a-.002);
    float fog=1-exp(-distanceToEye*_Weather.x);
    col=lerp(col,_Horizon.rgb*(1-emit),fog);
    return float4(col*a,a*(1-emit));
 }
 ENDCG
 }
}
}

