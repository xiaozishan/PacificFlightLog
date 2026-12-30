// Resolution-independent Douglas-fir grain and steel tie-down rails.
// Position is measured in metres in the deck's own frame. Derivative
// filtering prevents a picket-fence pattern in long views of the planks.
float _DeckTimber;
float4 _RollingWheels;
float3 navalTimber(float3 a,float3 wp,inout float3 N){
    float3 deck=mul(unity_WorldToObject,float4(wp,1)).xyz;
    float2 p=deck.xz;
    float2 pixel=abs(ddx(p))+abs(ddy(p));
    float fine=1.-smoothstep(.012,.116,pixel.y);
    float board=(p.y+136.)/.1925;
    float seam=min(frac(board),1.-frac(board))*.1925;
    float rr=noise2(float2(floor(board)*7.2143,12.72));
    float grain=noise2(float2(p.x*3.+rr*199.,p.y*96.3+sin(p.x*2.+rr*13.)*.56));
    float coarse=noise2(float2(p.x*.82+rr*56.,p.y*17.3));
    float heel=noise2(p*float2(1.62,.42));
    float scratch=noise2(p*float2(28.42,1.275)+5.4*heel);
    float wear=smoothstep(.39,.89,heel*.54+scratch*.31+grain*.15);
    float fading=(.55-rr)*.041+(.5-grain)*.033;
    float gap=.51*(1.-smoothstep(.001,.004+pixel.y*.44,seam));
    float fleck=.64*coarse+.36*grain;
    a*=1.+fine*((fleck-.5)*.55-gap+.14*(rr-.5));
    a+=fine*float3(.88,.31,.045)*max(0.,fading)*(.52+.5*coarse);
    float strip=(p.y+136.)/3.02538;
    float s=abs(frac(strip+.036)-.5)*3.02538;
    float2 hole=float2((frac((p.x+.21)/.815+.5)-.5)*.815,s)*float2(.94,1.34);
    float slot=length(max(0.,abs(hole)-float2(.028,.005)));
    float plate=1.-smoothstep(.061,.064+pixel.y*.4,s);
    float rivet=1.-smoothstep(.008,.011+pixel.x*.61,length(float2(hole.x-.154,hole.y-.031)));
    float rim=(1.-smoothstep(.039,.042+pixel.x*.36,slot))*.074;
    float3 steel=(a*.31+float3(.043,.053,.061))*(.82+.35*grain)+rim+.089*rivet;
    steel*=.14+.86*smoothstep(.027,.034+pixel.x*.32,slot);
    a=lerp(a,steel,plate*fine);
    float tire=exp(-pow(abs(abs(p.x+1.27)-1.83)*1.9,2));
    a=lerp(a,a*float3(.62,.55,.49),.35*wear+.49*tire*(.38+.55*scratch));
    a+=wear*float3(.028,.017,.006)*(.38+.62*fine);
    float3 tangent=normalize(mul((float3x3)unity_ObjectToWorld,float3(0,0,1)));
    N=normalize(N+tangent*fine*((grain-.5)*.114+(.5-coarse)*.093));
    float2 d=p-_RollingWheels.xy;
    float2 axle=float2(abs(d.x)-1.837,d.y-.73)*float2(3.9,2.28);
    float contact=.66*exp(-dot(axle,axle))+.203*exp(-dot(d*float2(.34,.6),d*float2(.34,.6)));
    return max(.0008,a*(1.-_RollingWheels.w*exp(-5.12*max(0.,_RollingWheels.z))*contact));
}
