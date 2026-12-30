Shader "TenGo/Coast" {
Properties {
    _Land ("Coastal farmland",2D)="white" {}
    _Field ("Airfield surface",2D)="white" {}
    _Kind ("Surface class",Float)=0
}
SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Cull Off ZWrite On
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 4.0
        #include "Weather.cginc"
        sampler2D _Land,_Field;
        float _Kind;
        struct incoming {float4 p:POSITION;float4 n:NORMAL;float4 c:COLOR;};
        struct v2f {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:TEXCOORD2;};
        v2f vert(incoming v){
            v2f o;
            o.w=mul(unity_ObjectToWorld,v.p).xyz;
            o.pos=UnityObjectToClipPos(v.p);
            o.c=float4(pow(max(0,v.c.rgb),2.2),v.c.a);
            o.n=UnityObjectToWorldNormal(v.n.xyz);return o;
        }
        float grit(float2 p){return tex2D(_Grain,(p+.5)/256).r-.5;}
        float4 frag(v2f i):SV_Target{
            float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
            float3 a=i.c.rgb;
            float2 p=i.w.xz;
            float glint=0;
            [branch]if(_Kind<.5){
                float2 pos=(p+float2(5820,3140))/float2(5160,7168);
                float2 q=p+float2(1550,-760);
                float2 uv=(float2(.994521895*q.x+.104528463*q.y,-.104528463*q.x+.994521895*q.y)+float2(300,680))/float2(448,1360);
                float2 edge=smoothstep(0,.086,min(pos,1-pos));
                a=lerp(a,tex2D(_Land,pos).rgb,edge.x*edge.y);
                float2 fade=smoothstep(0,float2(.113,.044),min(uv,1-uv));
                float airfield=fade.x*fade.y;
                a=lerp(a,tex2D(_Field,uv).rgb,airfield);
                float cliff=.54*i.c.a+.46*saturate((.92-n.y)*2.6);
                float2 strata=float2(p.x*.16+p.y*.103,i.w.y*.71+p.y*.044);
                float relief=grit(p*.095)+.74*grit(p*.246+float2(8,13));
                float fine=grit(p*.944)+.45*grit(p*1.73);
                float forest=saturate((i.w.y-38)*.012)*(1-cliff);
                a*=max(.46,1+(.18*relief+.15*fine+.54*forest*grit(p*.157+15)+.48*cliff*grit(strata))*(1-.77*airfield));
                n=normalize(n+float3(relief,0,fine)*(.083+forest*.29+cliff*.19)*(1-airfield));
                float cloudShadow=noise2((p-_Wind.xy*_Chrono)*.00121+11);
                a*=1-.25*saturate(_Weather.w)*smoothstep(.52,.81,cloudShadow);
            }else if(_Kind>2.5){
                n=normalize(float3(grit(p*.093+_Chrono*.23)*.063,1,grit(p*.17+_Chrono*.19)*.069));
                a=lerp(a,_Horizon.rgb*.56,.12+.29*pow(1-saturate(dot(n,v)),3));
                glint=.72;
            }else{
                if(dot(n,v)<0)n=-n;
                float leaves=saturate(1-abs(i.c.a-.251)*9);
                a*=1+.12*grit(p*.56+i.w.yy*.09);
                a*=1+leaves*.32*saturate(n.y);
                glint=saturate((i.c.a-.36)*2);
            }
            float sun=saturate(dot(n,_Sun.xyz));
            float3 amb=lerp(float3(.23,.21,.185),.7*_AmbientSky.rgb+.22,n.y*.5+.5);
            float sp=pow(saturate(dot(reflect(-v,n),_Sun.xyz)),98)*glint;
            float3 col=a*(amb+sun*_Radiance.rgb*.77)+sp*_Radiance.rgb*.8;
            col+=flash(i.w)*a;
            return float4(atmosphere(col,i.w),1);
        }
        ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
}
