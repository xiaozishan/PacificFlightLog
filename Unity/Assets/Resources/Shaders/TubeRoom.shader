Shader "TenGo/TubeRoom" {
 Properties {
   _MainTex("Machined surfaces",2D)="white" {}
   _Glass("Glass",Float)=0
   _DepthWrite("Depth write",Float)=1
   _Src("Source",Float)=1
   _Dst("Destination",Float)=0
 }
 SubShader {
   Tags { "Queue"="Geometry" "RenderType"="Opaque" }
   Pass {
    Cull Off ZWrite [_DepthWrite] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.5
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4x4 _ToRoom;
    float4 _Flags[10],_Lighting,_Tint;
    float _Glass;
    struct App {float4 pos:POSITION;float3 normal:NORMAL;float4 col:COLOR;float2 uv:TEXCOORD0;float4 finish:TEXCOORD1;};
    struct Vary {float4 pos:SV_POSITION;half3 n:TEXCOORD0;float3 p:TEXCOORD1;float2 uv:TEXCOORD2;half3 col:COLOR;half3 f:TEXCOORD3;};
    Vary vert(App a){
       Vary o;
       o.pos=UnityObjectToClipPos(a.pos);
       o.p=mul(_ToRoom,mul(unity_ObjectToWorld,a.pos)).xyz;
       o.n=mul((float3x3)_ToRoom,UnityObjectToWorldNormal(a.normal));
       o.col=a.col.rgb;
       o.f=a.finish.xyz;
       o.uv=a.uv;
       float signal=a.finish.w;
       if(signal>9.5){
          int i=(int)floor(signal+.5);
          float4 lamps=_Flags[i<20?i-10:i<30?i-20:i<40?i-30:i-40];
          float state=i<20?lamps.x:i<30?lamps.y:i<40?lamps.z:_Lighting.z;
          o.col*=.047+.953*state;
          o.f.z*=state;
       }
       return o;
    }
    float3 bulb(float3 delta,float3 tint,float3 n,float3 eye,float3 a,float3 spec,float gloss){
       float d=dot(delta,delta)+.001;
       float3 l=delta*rsqrt(d);
       float hx=pow(saturate(dot(n,normalize(l+eye))),gloss);
       return (a*(.06+.94*saturate(dot(n,l)))+spec*hx)*tint/(.68+.713*d);
    }
    float4 frag(Vary i, float side:VFACE):SV_Target {
       float3 n=normalize(i.n)*sign(side),eye=normalize(-i.p);
       float3 a=tex2D(_MainTex,i.uv).rgb*i.col;
       float3 spec=lerp(float3(1.0,1.0,1.0),saturate(a*1.98+.082),saturate(i.f.x*1.85))*i.f.x;
       float night=_Lighting.x;
       float3 key=lerp(float3(1.39,1.049,.73),float3(.879,.126,.059),night)*_Lighting.y;
       float3 cold=lerp(float3(.47,.718,.978),float3(.086,.174,.239),night)*_Lighting.y;
       float3 fill=lerp(float3(.149,.173,.193),float3(.071,.049,.047),night);
       float3 c=a*fill*(.81+.19*n.y);
       c+=bulb(float3(-.743,.586,1.01)-i.p,key,n,eye,a,spec,i.f.y);
       c+=bulb(float3(.931,.413,1.183)-i.p,cold,n,eye,a,spec,i.f.y);
       float3 r=reflect(-eye,n);
       float grazing=pow(1.0-saturate(dot(eye,n)),3.0);
       float band=exp2(-64.0*abs(r.y-.37-.166*r.x));
       float stripe=exp2(-99.0*abs(abs(r.x)-.37));
       c+=spec*((band*.61+stripe*.32+.048)*key+grazing*cold*.76);
       float3 toSlot=i.p-_Tint.xyz;
       float focus=saturate(1.0-dot(toSlot,toSlot)*4.21);
       c+=(a+.039)*float3(.496,.311,.096)*focus;
       float shade=1.0-.276*smoothstep(2.04,2.76,i.p.z);
       shade*=1.0-.37*smoothstep(1.17,1.57,-i.p.y);
       shade*=1.0-.55*smoothstep(1.18,2.11,abs(i.p.x));
       shade*=1.0-.68*smoothstep(.4,4.32,-i.p.z);
       float2 panel=float2(abs(i.p.x),i.p.y);
       // Tight ambient occlusion on the outboard racks and along the rails.
       float rail=abs(panel.x-.557);
       float floorOcclusion=1.0-smoothstep(-1.56,-1.526,panel.y);
       shade*=1.0-.63*floorOcclusion*saturate(1.0-rail*7.2);
       shade*=1.0-.38*smoothstep(1.19,1.44,panel.x)*smoothstep(1.72,2.68,i.p.z);
       float recess=smoothstep(2.61,2.93,i.p.z);
       shade*=1.0-.41*recess;
       c*=shade;
       float wet=1.0-smoothstep(-1.56,-1.275,i.p.y);
       c=lerp(c,c*float3(.26,.43,.51)+cold*(.032+.15*grazing),wet*_Lighting.w);
       c+=a*i.f.z*lerp(float3(1.0,1.0,1.0),float3(1.0,.714,.468),night*saturate(1.1-i.f.z));
       c+=(a+.027)*float3(.294,.057,.016)*_Lighting.z;
       float alpha=1.0;
       if(_Glass>.5){
          c+=key*(.22+.65*band);
          alpha=saturate(.055+.326*grazing+.092*band);
       }
       return float4(c,alpha);
    }
    ENDCG
   }
 }
 Fallback Off
}
