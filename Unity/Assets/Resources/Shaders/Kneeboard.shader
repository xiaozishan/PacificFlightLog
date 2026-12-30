Shader "TenGo/Kneeboard" {
Properties {
    _Kind ("Surface", Float) = 0
    _Japanese ("Flight suit palette", Float) = 0
}
SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Cull Off ZWrite On
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #include "UnityCG.cginc"

        float _Kind,_Japanese;
        float4 _AmbientSky,_Horizon,_Radiance,_Sun;
        struct inputData {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;};
        struct interp {float4 p:SV_POSITION;float3 local:TEXCOORD0;float3 view:TEXCOORD1;float3 n:TEXCOORD2;float3 albedo:COLOR;};

        interp vert(inputData v) {
            interp o;
            o.p=UnityObjectToClipPos(v.vertex);
            o.view=UnityObjectToViewPos(v.vertex);
            o.local=v.vertex.xyz*1000;
            o.n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
            o.albedo=v.color.rgb;
            return o;
        }
        float hash(float2 p) {
            float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float cell(float2 uv) {
            float2 a=floor(uv),f=frac(uv);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                        lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
        }
        float4 frag(interp i):SV_Target {
            // The prop camera can be orthographic or perspective. Keep the
            // cockpit key in view space and tint the fill with the live sky.
            float3 v=normalize(lerp(-i.view,float3(0,0,1),unity_OrthoParams.w));
            float3 n=normalize(i.n+float3(0,0,1e-7));
            if(dot(v,n)<0)n=-n;
            float nv=saturate(dot(n,v));
            float2 p=i.local.xy+float2(.317,.573)*i.local.z;
            float2 q=float2(p.x*.876+p.y*.482,p.y*.876-p.x*.482);
            float px=max(length(ddx(p)),length(ddy(p)));
            float fine=1-smoothstep(.19,.88,px);
            float grain=cell(q*.89)-.5;
            float pore=cell(q*3.7)-.5;
            float mottling=cell(q*.054)-.5;
            float3 c=i.albedo;
            float rough=.55,metal=0,height=0;
            if(_Kind<.5) {
                float burnish=smoothstep(.45,.84,cell(q*.198)+grain*.4);
                height=.102*grain+.069*pore*fine+.12*mottling;
                c*=lerp(float3(1,1,1),float3(.61,.67,.60),_Japanese);
                c*=1+.23*mottling+.15*grain+.12*pore*fine;
                c+=float3(.052,.031,.012)*burnish*(.2+.8*(1-nv));
                rough=.57-.17*burnish;
            } else if(_Kind<1.5) {
                float thread=cos(q.x*6.12)*sin(q.y*7.81);
                float diagonal=sin((q.x-q.y)*3.8);
                height=.049*grain+.047*thread*fine+.034*diagonal*fine;
                c*=lerp(float3(1,1,1),float3(.52,.58,.59),_Japanese);
                c*=1+.16*mottling+.13*grain+fine*(.078*thread+.059*diagonal+.115*pore);
                rough=.92;
            } else if(_Kind<2.5) {
                float scratch=cell(q*float2(.15,3.8))-.5;
                c*=1+.16*grain+.25*scratch*fine+.12*mottling;
                metal=.84;rough=.30+.09*grain+.12*scratch;
                height=.016*scratch*fine;
            } else {
                c*=1+.085*grain+.13*pore*fine;rough=.72;
            }
            float2 bump=float2(ddx(height),ddy(height))/max(.11,px);
            n=normalize(n-float3(bump,0));
            float3 sky=clamp(_AmbientSky.rgb,.045,.95);
            float3 daylight=clamp(_Radiance.rgb*.14,.08,.65);
            float3 sun=mul((float3x3)UNITY_MATRIX_V,_Sun.xyz);
            float3 key=normalize(float3(-.58,.71,.92)+.21*sun);
            float3 halfV=normalize(key+v);
            float specPower=lerp(11,185,pow(1-rough,2));
            float lambert=saturate(dot(n,key));
            float fresnel=pow(1-saturate(dot(n,v)),4);
            float3 soft=lerp(float3(.31,.275,.22),float3(.39,.42,.43)+sky*.33,n.y*.5+.5);
            float3 radiance=c*(soft+lambert*(float3(.63,.59,.55)+daylight*.65));
            float3 reflectance=lerp(float3(.037,.035,.03),c,metal);
            float sheen=pow(saturate(dot(n,halfV)),specPower);
            radiance+=reflectance*(lerp(.135,2.28,metal)*sheen+fresnel*.53);
            float3 bounce=reflect(-v,n);
            float window=smoothstep(-.36,.21,bounce.y)*(1-smoothstep(.32,.78,bounce.y));
            radiance+=metal*(.06+.38*window)*(.55+sky*.39)*sqrt(max(.001,c));
            return float4(max(radiance,0),1);
        }
        ENDCG
    }
}
Fallback "Unlit/Color"
}

