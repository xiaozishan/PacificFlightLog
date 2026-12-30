Shader "TenGo/CoastSurf" {
SubShader{
    Tags { "Queue"="Transparent-446" "RenderType"="Transparent" }
    Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
    Pass{
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 4.0
        #include "Weather.cginc"
        struct v2f {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 coastal:TEXCOORD1;};
        v2f vert(float4 vertex:POSITION,float4 c:COLOR){
            v2f o;
            vertex.y+=.48*saturate(_Wind.z)+.23*sin(vertex.z*.11+_Chrono*1.42);
            o.w=mul(unity_ObjectToWorld,vertex).xyz;
            o.pos=UnityObjectToClipPos(vertex);o.coastal=c.xyz;
            return o;
        }
        float4 frag(v2f i):SV_Target{
            float t=_Chrono;
            float2 p=i.w.xz;
            float beach=i.coastal.g,inlet=i.coastal.b;
            float d=i.coastal.r*248-8;
            float patch=noise2(p*.033+t*.019);
            float a=noise2(p*.117+float2(t*.43,0));
            float b=tex2D(_Grain,(p*.66+float2(t*.36,t*.14))/256).r;
            float broad=noise2(p*.007);
            float width=(.72+.66*beach)*(.74+.69*broad);
            float dist=(d+(patch-.5)*15+(a-.5)*5)/width;
            float breaker=dist+t*3.71+4.81*sin(p.y*.067+t*.4);
            float front=pow(saturate(.5+.5*cos(breaker*.202)),6);
            float lace=smoothstep(.29,.77,a*.41+b*.27+patch*.32);
            float foam=(front*(.45+.77*lace)+lace*.48)*(1-smoothstep(3,86,dist));
            foam+=.83*(1-smoothstep(1,14,abs(dist)))*(.42+.74*b);
            foam*=1-inlet*.92;
            float shelf=(1-smoothstep(17,162,dist))*(.39+.22*patch);
            float opacity=saturate(shelf+foam)*smoothstep(-7,1,d);
            float3 tint=lerp(float3(.031,.197,.204),float3(.117,.252,.222),beach*(1-smoothstep(0,99,dist)));
            tint=lerp(tint,float3(.73,.84,.82),saturate(foam*1.31));
            tint*=.29+.56*_AmbientSky.rgb+.6*_Radiance.rgb*max(0,_Sun.y);
            return float4(atmosphere(tint,i.w),opacity);
        }
        ENDCG
    }
}
}
