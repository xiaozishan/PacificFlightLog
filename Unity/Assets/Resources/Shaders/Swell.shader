Shader "TenGo/Swell" {
SubShader{
 Tags{"Queue"="Transparent-490" "RenderType"="Transparent"} Cull Off ZWrite On
 GrabPass {"_SeaScene"}
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.5
 #include "Weather.cginc"
 #include "SeaBands.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 sampler2D _SeaScene;
 float4 _Wake[10],_Dims[10]; int _Trace;
 UNITY_DECLARE_TEX2DARRAY(_Displace);
 UNITY_DECLARE_TEX2DARRAY(_Slopes);
 float _Spectral;
 float2 phaseOffset(float2 index){
   float3 r=frac(index.xyx*float3(.1031,.1030,.0973));
   r+=dot(r,r.yzx+33.33);return frac((r.xx+r.yz)*r.zy);
 }
 // Barycentric partition of unity over a triangular lattice. Each node has its own
 // time-coherent phase origin. Variance normalization avoids visible seams.
 float4 sampleBand(float2 p,int band,float footprint,bool displacement){
   float L=extent(band);
   float2 uv=rotateVec(p,orientation(band)*float2(1,-1))/L;
   float2 cell=float2(uv.x-uv.y*.57735027,uv.y*1.15470054)*1.67+band*27.45;
   float2 id=floor(cell),f=frac(cell);
   float side=step(1,f.x+f.y);float2 r=lerp(f,1-f,side);
   float3 weight=max(0,float3(1-r.x-r.y,r));
   weight=normalize(weight*weight*(3-2*weight));
   float lod=clamp(log2(max(.00001,footprint*256./L)),0,8);
   float4 sum=0;
   [unroll]for(int u=0;u<3;u++){
      float2 vertex=u==0?float2(side,side):u==1?float2(1-side,side):float2(side,1-side);
      float2 st=uv+phaseOffset(id+vertex)+.5/256.;
      if(displacement)sum+=weight[u]*UNITY_SAMPLE_TEX2DARRAY_LOD(_Displace,float3(st,band),lod);
      else sum+=weight[u]*UNITY_SAMPLE_TEX2DARRAY_LOD(_Slopes,float3(st,band),lod);
   }
   return sum;
 }
 struct v2f{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 sp:TEXCOORD1;float3 n:TEXCOORD2;float crest:TEXCOORD3;float eye:TEXCOORD4;};
 void swell(inout float3 p,inout float2 grad,inout float crest,float2 orig,float2 dir,float lambda,float A,float offset,float d){
   float k=6.2831853/lambda;float phi=(dot(dir,orig)*k-sqrt(9.81*k)*_Chrono)+offset;
   float s,c;sincos(phi,s,c);A*=(1-smoothstep(lambda*38.,lambda*110.,d))*_Wind.z;
   p.y+=s*A;p.xz+=dir*c*A*.54;grad+=dir*k*c*A;crest+=s*k*A;
 }
 v2f vert(float4 vertex:POSITION){
   v2f o;float3 p=mul(unity_ObjectToWorld,vertex).xyz;
   float2 q=p.xz;float c=0;float2 h=0;float d=length(p-_WorldSpaceCameraPos);
   if(_Spectral>.5) {
     [unroll]for(int j=0;j<5;j++){
        if(d*.013>extent(j)*.6)continue;
        float4 a=sampleBand(q,j,d*.011,true);
        p+=a.xyz;c+=a.w;
     }
   }else{
   swell(p,h,c,q,float2(.8,.6),112.65,.83,1.4,d);swell(p,h,c,q,float2(.066,.998),62.18,.45,3.6,d);
   swell(p,h,c,q,float2(.971,-.239),39.86,.32,0,d);swell(p,h,c,q,float2(.71,.704),23.62,.24,1.37,d);
   swell(p,h,c,q,float2(.89,.455),17.36,.19,4.62,d);swell(p,h,c,q,float2(.6,-.8),12.53,.112,.51,d);
   swell(p,h,c,q,float2(-.68,.733),9.61,.082,2.22,d);swell(p,h,c,q,float2(.98,.2),6.42,.065,5.61,d);
   swell(p,h,c,q,float2(.89,-.455),4.65,.04,.83,d);swell(p,h,c,q,float2(.41,.912),3.1,.029,4.75,d);
   swell(p,h,c,q,float2(.77,.638),1.97,.018,1.62,d);swell(p,h,c,q,float2(-.211,.977),1.1,.011,.28,d);
   }
   o.w=p;o.n=normalize(float3(-h.x,1-c*.42,-h.y));o.crest=c;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.sp=ComputeScreenPos(o.pos);o.eye=-mul(UNITY_MATRIX_V,float4(p,1)).z;return o;
 }
 float2 ripple(float2 p,float t,float k){
   float2 g=tex2D(_Grain,(p*float2(.54,1.26)-t*float2(.74,.24))*k/256).ba;
   return g*2-1;
 }
 float4 frag(v2f i):SV_Target{
   float3 delta=i.w-_WorldSpaceCameraPos;float d=length(delta);float3 v=-delta/d;float2 p=i.w.xz;
   float t=_Chrono; float2 base=p;
   float2 warp=float2(noise2(rotateVec(p,float2(.781,.625))*.0287+21+t*.011),noise2(rotateVec(p,float2(-.31,.951))*.041-t*.012))-.5;
   p+=warp*3.3+float2(noise2(p*.012+31),noise2(p*.014-t*.023))*13.;
   float2 grad=ripple(rotateVec(p,float2(.618,.786)),t,.813)*.048+ripple(rotateVec(p.yx,float2(.31,-.951)),-t*.41,2.46)*.054+ripple(rotateVec(p,float2(.97,.243)),t*.83,7.31)*.065+ripple(p.yx,t*.27,19.35)*.064;
   float3 n=normalize(i.n+float3(grad.x,0,grad.y)*_Wind.z);
   float compression=i.crest;
   if(_Spectral>.5){
     float4 shape=0;
     float pixel=max(length(ddx(base)),length(ddy(base)));
     [unroll]for(int band=0;band<5;band++){
        if(pixel>extent(band)*.32)continue;
        shape+=sampleBand(base,band,pixel*.91,false);
     }
     n=normalize(float3(-shape.x,1.-.54*shape.z,-shape.y)+float3(grad.x,0,grad.y)*.57);
     compression=shape.z*.9;
   }
   p=base;float fr=pow(1.-saturate(dot(n,v)),4.5),f=.025+.93*fr;
   float3 r=reflect(-v,n);float3 sun=_Sun.xyz;
   float3 env=lerp(_Horizon.rgb*.88,skyLow(r)*.89,saturate(r.y*4));
   float ndl=saturate(dot(n,sun)),spec=saturate(dot(sun,r));
   float3 body=lerp(float3(.0055,.024,.042),float3(.018,.102,.133),saturate(.42+i.w.y*.24+warp.y*.18+warp.x*.14+compression*.57));
   body*=.53+.79*ndl;body+=float3(.03,.14,.14)*saturate(i.crest)*pow(saturate(dot(v,-sun)),4);
   float foam=0,occ=0;float nearShip=0;
   float2 spray=p+warp*4.23;
   float grain=noise2(rotateVec(spray,float2(.788,.615))*.254+float2(-t*.25,t*.06));
   float fbm=grain*.51+noise2(spray*.86-t*.33)*.28+noise2(rotateVec(spray,float2(.238,-.971))*2.45+t*.53)*.21;
   float swellBreak=noise2(rotateVec(p,float2(.889,-.457))*.079+t*.075);
   float froth=saturate(.5+.95*(fbm-.5)+.68*(swellBreak-.5));
   [unroll]for(int j=0;j<10;j++){
     float2 offset=p-_Wake[j].xy;
     if(dot(offset,offset)>2300000||_Dims[j].x<1)continue;
     float2 dir=_Wake[j].zw;float z=dot(offset,dir),x=abs(offset.x*dir.y-offset.y*dir.x);
     float l=_Dims[j].x,w=_Dims[j].y;
     float a=l-z,b=-z-l;
     float k=x-w*sqrt(saturate(1.-pow(abs(z)/l,3.4)));
     float wave=abs(x-max(0.,a*.236+(froth-.5)*(2.8+max(0,a)*.041)));
     float kelvin=(1-smoothstep(1,9+a*.038,wave))*(1-smoothstep(l*.8,l*5.5,a))*smoothstep(0,18,a);
     float screw=smoothstep(-6.,1.,b)*(1-smoothstep(0.,l*8,b))*(1-smoothstep(w*.2,1.2*w+max(0.,b)*.115,x));
     float edge=(1.-smoothstep(0,8.,abs(k)))*(1.-smoothstep(l,l+6.,abs(z)));
     float wash=(.76*kelvin+.91*screw+edge)*_Dims[j].z;
     foam+=wash*smoothstep(.18,.81,froth+screw*.13+edge*.13);
     occ+=exp(-abs(k)*.051)*(1.-smoothstep(l,l+42.,abs(z)));
     nearShip=max(nearShip,(1.-smoothstep(l,l*2.8,abs(z)))*(1.-smoothstep(w,w+170,x)));
   }
   if(_Trace>0&&nearShip>.01&&r.y>-.04){
     float3 st=mul(UNITY_MATRIX_V,float4(i.w,1)).xyz;
     float3 rd=mul((float3x3)UNITY_MATRIX_V,r);
     float stepSize=max(.55,.003*d),dist=stepSize;float was=0;
     [loop]for(int m=0;m<_Trace;m++){
       float3 pt=st+rd*dist;
       float4 cp=mul(UNITY_MATRIX_P,float4(pt,1));float2 uv=ComputeScreenPos(cp).xy/cp.w;
       if(any(uv<0)||any(uv>1)||pt.z>-.1)break;
       float dz=-pt.z-LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
       if(dz>0&&dz<max(3.,stepSize*2.5)){
          float4 gp=ComputeGrabScreenPos(cp);float3 bounce=tex2Dlod(_SeaScene,float4(gp.xy/gp.w,0,0)).rgb;
          env=lerp(env,bounce,.87*nearShip*saturate(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y))*18.));break;
       }
       was=dz;dist+=stepSize;stepSize*=1.195;
     }
   }
   float3 col=lerp(body,env,f);
   col+=_Radiance.rgb*(pow(spec,540)*2.9+pow(spec,82.)*.32+pow(spec,11.)*.03);
   col+=flash(i.w)*(.12+f);
   col*=1-.65*saturate(occ);
   foam+=smoothstep(.274,.54,compression+(froth-.56)*.5)*(1.-smoothstep(150,2100,d));
   if(_CoreStorm.z>.001){
      float2 q=p-_CoreStorm.xy;
      float radius=length(q), influence=1.-smoothstep(180,456,radius);
      if(influence>.001){
         float a=atan2(q.y,q.x)-.35*t+radius*.014;
         float2 sw=radius*float2(cos(a),sin(a));
         float whirl=.51*noise2(sw*.052+t*.05)+.33*noise2(sw*.094+t*.23)+.16*grain;
         foam+=_CoreStorm.z*influence*(.32+smoothstep(.22,.79,.74*whirl+.26*fbm));
         col*=1.-_CoreStorm.z*influence*.69;
      }
   }
   col=lerp(col,lerp(float3(.185,.29,.33),float3(.76,.89,.91),fbm)*(.66+.64*ndl),saturate(foam*1.22));
   return float4(atmosphere(col,i.w),1);
 }
 ENDCG
 }
}
}




