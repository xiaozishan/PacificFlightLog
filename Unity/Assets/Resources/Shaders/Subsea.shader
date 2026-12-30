Shader "TenGo/Subsea" {
Properties { _MainTex("Below the surface",2D)="black"{} }
SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 4.5
 #include "Weather.cginc"
 #include "SeaBands.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 UNITY_DECLARE_TEX2DARRAY(_Slopes);
 UNITY_DECLARE_TEX2DARRAY(_Displace);
 float _Spectral;
 int _Samples;
 float4 _SeaEye,_SeaAhead,_SeaAcross,_SeaUp,_SeaAtBoat;
 float4 _SeaRun; // elapsed seconds, submarine depth, signed speed, camera far
 float4x4 _SeaToBoat;
 float3 localDir(float3 w){return mul((float3x3)_SeaToBoat,w);}
 float eyeZ(float2 uv){
    return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
 }
 float4 grain(float2 p,float lod){
    return tex2Dlod(_Grain,float4((p+.5)/256.,0,lod));
 }
 float square1(float x){return x*x;}
 float3 finish(float3 c){
    c=max(c,0.);
    return saturate(c*(2.51*c+.03)/(c*(2.43*c+.59)+.14));
 }

 // Same rotations and triangular domains as the top side of the FFT ocean.
 float2 shiftCell(float2 index){
   float3 r=frac(index.xyx*float3(.1031,.1030,.0973));
   r+=dot(r,r.yzx+33.33);return frac((r.xx+r.yz)*r.zy);
 }
 float3 waveBand(float2 p,int band,float footprint){
   float L=extent(band);
   float2 uv=rotateVec(p,orientation(band)*float2(1,-1))/L;
   float2 cell=float2(uv.x-uv.y*.57735027,uv.y*1.15470054)*1.67+float(band)*27.45;
   float2 id=floor(cell),f=frac(cell);
   float side=step(1.,f.x+f.y);
   float2 r=lerp(f,1.-f,side);
   float3 weight=max(float3(0.,0.,0.),float3(1.-r.x-r.y,r));
   weight=normalize(weight*weight*(3.-2.*weight));
   float lod=clamp(log2(max(.00001,footprint*256./L)),0.,8.);
   float3 sum=float3(0.,0.,0.);
   [unroll]for(int j=0;j<3;j++){
      float2 corner=j==0?float2(side,side):j==1?float2(1.-side,side):float2(side,1.-side);
      float2 st=uv+shiftCell(id+corner)+.5/256.;
      float3 samplePt=float3(st,float(band));
      sum.xy+=weight[j]*UNITY_SAMPLE_TEX2DARRAY_LOD(_Slopes,samplePt,lod).xy;
      if(band<3)sum.z+=weight[j]*UNITY_SAMPLE_TEX2DARRAY_LOD(_Displace,samplePt,lod).y;
   }
   return sum;
 }
 float3 surfaceProfile(float2 p,float footprint,float t){
   float3 q=float3(0.,0.,0.);
   if(_Spectral>.5){
      [unroll]for(int j=0;j<5;j++){
         if(footprint<extent(j)*.28)q+=waveBand(p,j,footprint);
      }
   }else{
      float3 a=float3(dot(p,float2(.04464,.03347))-t*.739+1.4,
                     dot(p,float2(.00667,.10085))-t*.996+3.6,
                     dot(p,float2(.15306,-.03767))-t*1.244);
      float3 h=float3(.83,.45,.32)*_Wind.z;
      float3 k=h*cos(a);
      q=float3(dot(k,float3(.04464,.00667,.15306)),
               dot(k,float3(.03347,.10085,-.03767)),dot(h,sin(a)));
   }
   // Fine wind ripples sampled at a footprint appropriate to their range.
   float2 uv=rotateVec(p,float2(.817,.576));
   float blur=log2(max(.025,footprint));
   float2 warp=(grain(p*.38+t*.064,0.).gb-.5)*1.84;
   float2 g=(grain(uv*.927+warp-t*float2(.48,.18),max(0.,blur)).gb-.5)*.116;
   g+=(grain(uv.yx*3.32-warp+t*float2(.35,-.87),max(0.,blur+1.75)).ba-.5)*.098;
   g+=(grain(p*9.85-t*float2(.31,1.1),max(0.,blur+3.33)).ra-.5)*.082;
   q.xy+=g*(.78+.41*saturate(_Wind.z));
   return q;
 }

 // Horizon and sky through Snell's window. When the transmitted direction
 // goes tangent to the interface the view transitions to total reflection.
 float3 underside(float3 v,float3 n,float3 localPoint,float3 sea,float daylight,float t){
    float mu=saturate(dot(v,n));
    const float eta=1.333;
    float k=1.-eta*eta*(1.-mu*mu);
    float q=sqrt(max(k,0.));
    float3 bent=eta*v+(q-eta*mu)*n;
    float rs=(eta*mu-q)/max(.001,eta*mu+q);
    float rp=(mu-eta*q)/max(.001,mu+eta*q);
    float transmit=smoothstep(-.036,.038,k)*saturate(1.-.5*(rs*rs+rp*rp));
    float sun=saturate(dot(_Sun.xyz,bent));
    float2 w=bent.xz/(.28+max(bent.y,0.));
    float cloud=grain(w*3.6+t*.018,0.).r*.66+grain(w*9.-t*.029,0.).b*.34;
    float3 sky=lerp(_Horizon.rgb,_AmbientSky.rgb,sqrt(saturate(bent.y)));
    sky=lerp(sky,sky.bgr*1.33,saturate(_Weather.w)*smoothstep(.19,.82,cloud));
    sky+=_Radiance.rgb*(.135*pow(sun,13.)+.41*pow(sun,121.)+2.5*pow(sun,1050.));
    float3 rr=reflect(v,n);
    float3 reflected=sea*(.37+.42*saturate(1.+rr.y))+
                     float3(.0015,.015,.019)*daylight;
    // Soft silhouette in the underside reflection even for an offscreen boat.
    float3 scales=float3(.239,.236,.0203);
    float3 mirror=(localPoint+float3(0.,1.36,0.))*scales;
    float3 d=normalize(localDir(rr)*scales);
    float3 miss=mirror-d*min(0.,dot(mirror,d));
    float mask=(1.-smoothstep(.38,1.28,dot(miss,miss)))*exp(-.019*length(localPoint));
    reflected*=1.-.62*mask;
    return lerp(reflected,sky*float3(.68,.92,1.),transmit);
 }
 
 // Project the refracted sun into the surface wave field and integrate shafts
 // over the *visible* part of the ray. The ellipsoid is only a shadow proxy.
 float shafts(float3 v,float3 boatRay,float3 light,float limit,float rnd,float t){
    float2 slope=light.xz/light.y;
    float2 uv0=(_SeaEye.xz-_SeaEye.y*slope)*.108+float2(.086,-.049)*t;
    float2 uvStep=(v.xz-v.y*slope)*.108;
    float3 inv=float3(.246,.287,.0219);
    float3 a=(_SeaAtBoat.xyz+float3(0.,1.51,0.))*inv;
    float3 b=boatRay*inv;
    float3 l=normalize(localDir(light)*inv);
    int count=_Samples>14?10:_Samples>7?7:4;
    float spacing=min(97.,limit)/float(count);
    float sum=0.,norm=0.;
    float blur=max(0.,log2(max(.001,length(uvStep)*spacing*.49)));
    [loop] for(int j=0;j<count;j++){
      float s=(float(j)+.41+.18*rnd)*spacing;
      float3 p=a+s*b;
      float h=dot(p,l);
      float3 off=p-min(0.,h)*l;
      float shadow=smoothstep(.46,1.42,dot(off,off));
      float2 u=uv0+s*uvStep;
      float2 ca=grain(u,blur).rb;
      float band=grain(rotateVec(u,float2(.478,.878))*2.24+.36*ca-t*.154,blur+.14).r;
      float beam=smoothstep(.495,.806,.52*ca.r+.48*band);
      float shade=(.283+1.65*beam)*shadow;
      float weight=exp2(-s*.017);
      sum+=weight*shade;norm+=weight;
    }
    // A thin, surface-focused stratum gives the broad shafts a fine edge.
    float2 lock=uv0+uvStep*min(63.,limit*.75);
    float2 small=grain(rotateVec(lock,float2(.623,.782))*2.28+t*.077,0.).ra;
    float glint=smoothstep(.53,.919,.63*small.x+.37*small.y);
    return (sum/max(.001,norm))*(.93+.457*glint);
 }

 // Moving cellular folds in a light-orthogonal plane, evaluated on solids only.
 float caustic(float2 uv,float t,float d){
    float2 p=uv*.266;
    p+=.61*(grain(p*.89+float2(-.21,.156)*t,0.).ba-.5);
    p+=.213*(grain(p*3.82+float2(.36,.29)*t,0.).rb-.5);
    float2 base=floor(p),q=frac(p);
    float lo=3.,hi=3.;
    [unroll]for(int j=-1;j<=1;j++){
       [unroll]for(int i=-1;i<=1;i++){
          float2 cell=float2(float(i),float(j));
          float4 variation=grain(base+cell,0.);
          float2 r=cell+.23+.54*variation.rg+.176*sin(variation.ba*6.283+t*.61)-q;
          float dd=dot(r,r);
          hi=min(hi,max(lo,dd));lo=min(lo,dd);
       }
    }
    float ridge=exp2(-(sqrt(hi)-sqrt(lo))/(.037+d*.00014));
    float pool=grain(uv*.097+t*.075,0.).r;
    return ridge*(.61+.75*pool)+.39*(pool-.6)-.127;
 }

 // Current-borne specks on three interleaved families of world-space planes.
 // Sampling once at the centre of a cell avoids flicker under camera rotation.
 float dustLayer(float3 eye,float3 v,float limit,float pixel,int copies){
    float orient=smoothstep(.31,.83,abs(v.z));
    if(orient<.001)return 0.;
    float first=floor(eye.z*.27777778)+step(0.,v.z);
    float m=0.;
    [loop]for(int i=0;i<copies;i++){
       float id=first+float(i)*sign(v.z);
       float s=(id*3.6-eye.z)/v.z;
       if(s>=limit||s<.48||s>15.)continue;
       float2 cell=(eye.xy+v.xy*s)*2.91;
       float4 a=grain(floor(cell)+id*float2(37.,19.),0.);
       float2 delta=(frac(cell)-.123-.754*a.rg)*.34364;
       float size=s*(.00025+.00055*a.b+pixel*.45)+.00086;
       float r2=dot(delta,delta)/(size*size);
       float fade=smoothstep(.5,1.72,s)*(1.-smoothstep(6.,15.,s));
       m+=(1.-smoothstep(.05,1.53,r2))*fade*smoothstep(.52,.985,a.a);
    }
    return orient*m;
 }

 // SS-410 / SS-295: axes +/-1.453, -2.219, -40.531 m (submarine local).
 // Only march pixels crossing the finite, depth-clipped twin screw wash.
 float wash(float3 v,float limit,float rnd,float t){
    float speed=abs(_SeaRun.z);
    if(speed<.36)return 0.;
    float pressure=exp2(-.042*_SeaRun.y);
    float strength=smoothstep(.36,4.32,speed)*(.106+.894*pressure);
    float len=min(51.,5.+speed*5.9)*(_SeaRun.z<0.?.61:1.);
    float3 origin=_SeaAtBoat.xyz+float3(0.,2.219,40.531);
    float flip=_SeaRun.z<0.?1.:-1.;
    origin.z*=flip;v.z*=flip;
    float3 rcpV=(2.*step(float3(0.,0.,0.),v)-1.)/max(abs(v),float3(.00001,.00001,.00001));
    float3 a=(float3(-6.,-4.,0.)-origin)*rcpV;
    float3 b=(float3(6.,7.,len)-origin)*rcpV;
    float3 lower=min(a,b),upper=max(a,b);
    float lo=max(0.,max(lower.x,max(lower.y,lower.z)));
    float hi=min(limit,min(upper.x,min(upper.y,upper.z)));
    if(hi<=lo)return 0.;
    int count=_Samples>14?13:_Samples>7?9:6;
    float ds=(hi-lo)/float(count);
    float sum=0.;
    [loop]for(int i=0;i<count;i++){
       float s=lo+(float(i)+.16+.68*rnd)*ds;
       float3 q=origin+v*s;
       float z=q.z,age=z/len;
       float3 flow=float3(q.xy,z-t*(1.031*speed+1.16));
       float2 whorl=grain(float2(flow.z*.233,sign(q.x)*17.+t*.114),0.).gb-.5;
       float2 center=float2(abs(q.x)-1.453-z*.005,q.y-z*(.044+age*.024));
       center+=whorl*(.33+z*.021);
       float radial=length(center)/(1.16+z*.052);
       float ring=exp2(-square1((radial-.84)*4.1));
       float body=1.-smoothstep(.08,1.13,radial);
       float foam=noise3(flow*float3(1.95,1.95,.98))*.68+noise3(flow*5.32)*.32;
       float density=(.58*body+ring*(1.-age))*(.16+smoothstep(.29,.84,foam));
       density*=square1(1.-age)*smoothstep(.02,.97,z)*exp2(-.021*s);
       sum+=density;
    }
    return strength*(1.-exp(-sum*ds*.46));
 }

 float contact(float2 uv,float2 px,float z){
    if(_Samples<7)return 1.;
    float2 x=float2(1.,0.)*px*clamp(216./z,1.1,5.);
    float2 y=float2(0.,1.)*px*clamp(216./z,1.1,5.);
    float4 dz=z-float4(eyeZ(uv-x),eyeZ(uv+x),eyeZ(uv-y),eyeZ(uv+y));
    dz/=max(.21,z*.021);
    float4 a=smoothstep(.025,.31,dz)*(1.-smoothstep(.56,1.9,dz));
    return 1.-.092*dot(a,float4(1.,1.,1.,1.));
 }
 
 float4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv,st=uv,px=abs(_MainTex_TexelSize.xy);
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)st.y=1.-st.y;
    #endif
    float t=_SeaRun.x;
    float rnd=frac(52.9829189*frac(dot(st/px,float2(.06711,.005837))));
    float3 eye=_SeaEye.xyz;
    float dive=max(.02,-eye.y);
    float3 axis=_SeaAhead.xyz+(2.*st.x-1.)*_SeaAcross.xyz+(2.*st.y-1.)*_SeaUp.xyz;
    float rayScale=length(axis);
    float3 v=axis/rayScale;
    float3 local=localDir(v);
    float pixel=2.*length(_SeaUp.xyz)*px.y/rayScale;
    float z=eyeZ(st);
    float hit=z*rayScale;
    bool solid=z<_SeaRun.w*.999&&hit<450.;
    float len=solid?hit:450.;
    float3 target=v*min(hit,480.);
    float3 n=cross(ddx(target),ddy(target));
    n*=rsqrt(max(.00000000001,dot(n,n)));
    n*=sign(-dot(n,v));

    // Signed distance to the underside. A damped Newton correction keeps the
    // reflected light stable near grazing angles and the camera above crests.
    float exitAt=v.y>0.?dive/max(.00001,v.y):1.e6;
    float3 shape=float3(0.,0.,0.);
    if(exitAt<min(400.,len+10.)){
       float2 p=eye.xz+v.xz*exitAt;
       shape=surfaceProfile(p,pixel*exitAt/max(.12,v.y),t);
       float height=clamp(shape.z,-dive*.81,dive*.81);
       float adjust=height/max(.178,v.y-dot(v.xz,shape.xy));
       exitAt=clamp(exitAt+adjust,exitAt*.28,exitAt*1.66);
    }
    bool surface=exitAt<len;
    len=min(exitAt,len);
    float3 pointWS=eye+v*len;
    float visc=1.+.123*_Weather.y;
    float3 sun=normalize(_Sun.xyz+float3(0.,.00001,0.));
    float2 sh=sun.xz*.75019;
    float3 light=float3(sh.x,sqrt(max(.01,1.-dot(sh,sh))),sh.y);
    float mu=saturate(dot(v,light));
    float sky=saturate(.91*_AmbientSky.g+.77*_AmbientSky.b);
    float day=.24+.828*sky;
    float clear=saturate(.92*_Radiance.g)*(1.-.52*_Weather.y);
    float up=saturate(.485+.615*v.y);
    float3 sea=lerp(float3(.003,.022,.052),float3(.022,.148,.207),up*up);
    sea*=day*(1.+clear*(.17+1.21*pow(mu,10.)+1.36*pow(mu,61.)));

    // Integrated Beer-Lambert transport. c controls view-path extinction,
    // k controls downward irradiance. These are graded for third-person range.
    float3 c=float3(.0535,.0147,.0114)*visc;
    float3 k=float3(.041,.0138,.0103);
    float3 trans=exp(-c*len);
    float3 g=c-v.y*k;
    float3 waterLight=exp(-k*dive);
    float3 path=waterLight*c*(1.-exp(-g*len))/g;
    float beams=shafts(v,local,light,len,rnd,t);
    float rays=lerp(.64,beams,clear);
    float3 fog=sea*path*(1.+(rays-.525)*(.864+.824*mu));
    float3 detail=float3(0.,0.,0.);
    if(surface){
       float3 normal=normalize(float3(-shape.x,1.,-shape.y));
       detail=underside(v,normal,_SeaAtBoat.xyz+local*len,sea,day,t);
    }else if(solid){
       float3 raw=tex2Dlod(_MainTex,float4(uv,0.,0.)).rgb;
       float vertical=max(0.,-pointWS.y);
       float facing=saturate(dot(n,light));
       float3 down=exp(-k*vertical);
       float albedo=dot(raw,float3(.263,.648,.089));
       raw=lerp(raw,albedo*float3(.803,1.,1.07),.21+.53*(1.-exp(-vertical*.032)));
       float3 illum=lerp(float3(.34,.70,.84),float3(.76,1.04,1.06),saturate(.61+.47*n.y));
       float grainLight=0.;
       if(vertical<79.&&facing>.015&&_Samples>6){
          float2 w=pointWS.xz-pointWS.y*(light.xz/light.y)+t*float2(.117,-.183);
          grainLight=caustic(w,t,len)*exp2(-vertical*.056)*clear*facing;
       }
       float grazing=1.-saturate(-dot(n,v));
       detail=raw*illum*down*contact(st,px,z)*(1.24+1.97*grainLight);
       float topLight=.53+.47*n.y;
       detail+=float3(.0041,.029,.046)*down*day*(.21+topLight*topLight);
       detail+=float3(.011,.052,.062)*down*day*(.17+.76*facing)*pow(grazing,3.);
    }
    float3 col=detail*trans+fog;
    float3 particles=eye-t*float3(.091,.027,-.046);
    int layers=_Samples>14?3:_Samples>7?2:1;
    float dust=dustLayer(particles,v,len,pixel,layers);
    dust+=dustLayer(particles.yzx,v.yzx,len,pixel,layers);
    dust+=dustLayer(particles.zxy,v.zxy,len,pixel,layers);
    float wake=wash(local,len,rnd,t);
    col+=float3(.226,.346,.392)*wake*day*exp(-k*_SeaRun.y);
    col+=float3(.051,.089,.094)*dust*waterLight*day;
    // Slight gain compensation at depth and lens edge falloff.
    float vignette=1.-.316*smoothstep(.06,.51,dot(uv-.5,uv-.5));
    // Dark adaptation for a night watch. Compensate the close silhouette
    // and the moonlit surface without making distant hulls glow.
    float adaptation=1.+1.53*(1.-smoothstep(.26,.83,day));
    col=finish(col*vignette*adaptation*(1.062+1.19*smoothstep(8.,121.,dive)));
    col+=float3(.0009,.0031,.0062)+(rnd-.5)*.00136;
    return float4(col,1.);
 }
 ENDCG
 }
}
}
