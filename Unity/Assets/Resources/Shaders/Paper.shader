Shader "TenGo/Paper" {
Properties {
    _MainTex("Developed scene",2D)="white"{}
    _Paper("Paper",Range(0,1))=1
}
SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass {
    CGPROGRAM
    #pragma vertex vert_img
    #pragma fragment frag
    #pragma target 4.5
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float _Paper;

    float fleck(float2 p) {
        float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
        q+=dot(q,q.yzx+33.33);
        return frac((q.x+q.y)*q.z);
    }
    float pulp(float2 p) {
        float2 ip=floor(p),a=frac(p);
        a=a*a*(3.-2.*a);
        return lerp(lerp(fleck(ip),fleck(ip+float2(1,0)),a.x),
                    lerp(fleck(ip+float2(0,1)),fleck(ip+1.),a.x),a.y)-.5;
    }
    // Working in a perceptual space keeps the very dark gloss-sea-blue
    // panels of the fighter distinct. The final mix is in linear light.
    float3 paintSample(float2 p) {
        return sqrt(saturate(tex2Dlod(_MainTex,float4(saturate(p),0,0)).rgb));
    }
    float grey(float3 c){return dot(c,float3(.23,.65,.12));}
    float hatch(float phase,float width,float aa) {
        float d=abs(frac(phase+.5)-.5);
        return 1.-smoothstep(width-aa,width+aa,d);
    }
    float4 frag(v2f_img i):SV_Target {
        float2 uv=i.uv;
        float4 src=tex2Dlod(_MainTex,float4(uv,0,0));
        if(_Paper<=0.)return src;

        float2 texel=abs(_MainTex_TexelSize.xy);
        float aspect=texel.y/texel.x;
        float2 page=float2(aspect,1.)*960.;
        float2 p=uv*page;
        float2 pixel=uv/texel;
        float sand=fleck(floor(pixel))-.5;
        float cloud=pulp(p*.0067);
        float tide=pulp(p*.024+cloud*.92);
        float mottle=pulp(p*.087+tide*1.56);
        float tooth=pulp(p*.351);
        float paperAmount=1.;
        float rim=0.;
        if(_Paper<1.) {
            // The wet edge travels out from the cockpit. Its shape stays
            // locked to the page and is a function of the slider alone.
            float2 d=(uv-float2(.70,.50))*float2(aspect,1.);
            float radius=length(d)/length(float2(.70*aspect,.50));
            float spread=cloud*.116+tide*.066+mottle*.034+tooth*.014+sand*.005;
            float residue=radius+spread*smoothstep(.0,.19,radius)-lerp(-.07,1.19,1.-_Paper);
            paperAmount=smoothstep(-.047,.048,residue);
            rim=(1.-smoothstep(.0,.028,abs(residue-.021)))*.46
                +(1.-smoothstep(.0,.006,abs(residue+.004)))*.35;
            if(residue<-.05)return src;
        }

        // Uneven nib pressure and slight separation of the wash and key line.
        float2 wobble=float2(mottle+tooth*.32,pulp(p*.074+17.)+tooth*.39);
        float2 q=uv+wobble*1.68/page;
        float2 stepUV=max(texel*.87,1.02/page);
        float2 dx=float2(stepUV.x,0),dy=float2(0,stepUV.y);
        float3 c=paintSample(q);
        float3 N=paintSample(q+dy),S=paintSample(q-dy);
        float3 E=paintSample(q+dx),W=paintSample(q-dx);
        float3 NE=paintSample(q+dx+dy),NW=paintSample(q-dx+dy);
        float3 SE=paintSample(q+dx-dy),SW=paintSample(q-dx-dy);
        float3 small=(4.*c+2.*(N+S+W+E)+NE+NW+SE+SW)*.0625;
        float3 gx=(2.*(E-W)+NE+SE-NW-SW)*.25;
        float3 gy=(2.*(N-S)+NE+NW-SE-SW)*.25;
        float edge=sqrt(dot(gx,gx)+dot(gy,gy))*.578;
        float2 wet=uv+(wobble*3.8+float2(cloud,tide)*4.7)/page;
        float3 right=paintSample(wet+dx*3.5),left=paintSample(wet-dx*3.5);
        float3 top=paintSample(wet+dy*3.),bottom=paintSample(wet-dy*3.);
        float3 pool=(right+left+top+bottom)*.25;
        float3 tint=lerp(small,pool,.41);
        float l=grey(tint);
        float local=grey(small);
        float density=1.-smoothstep(.135,.425,l);
        float airframe=1.-smoothstep(.21,.43,min(local,l));
        float blue=saturate((tint.b-tint.r)*4.3);
        float wide=abs(grey(right-left))+.67*abs(grey(top-bottom));
        float seam=grey(small-c);
        float pressure=saturate(.85+.42*mottle+.46*tooth+.31*sand);
        float threshold=lerp(.205,.041,airframe);
        float outline=smoothstep(threshold,threshold+.146,edge+.49*max(0.,seam));
        outline*=.52+.48*smoothstep(.036,.23,wide+edge*.6);
        float scratch=smoothstep(.015,.082,abs(seam)+.26*edge)*airframe;
        float second=smoothstep(.18,.55,wide)*smoothstep(.06,.31,edge)*.42;
        float silhouette=smoothstep(.063,.23,edge)*smoothstep(.44,.81,blue)*airframe;
        float ink=saturate((outline*1.10+.38*scratch+second+silhouette*.55)*pressure);

        // Rag paper, short flax fibres, capillary edges of three diluted
        // passes of indigo. The untouched lights keep the colour of the stock.
        float fibres=pulp(float2(p.x*.13,p.y*.82)+mottle*2.);
        float fibre2=pulp(float2(p.x*.78,p.y*.091)+cloud);
        float grain=sand*.065+tooth*.036+fibres*.029+fibre2*.019;
        float3 paper=float3(.956,.901,.786)+(grain+.033*cloud+.018*tide)*float3(.80,.94,1.18);
        float3 sepia=float3(.153,.112,.086);
        float3 indigo=float3(.135,.237,.307);
        float bleed=.077*cloud+.045*tide+.040*mottle+.024*tooth;
        float tone=1.-l+bleed;
        float wash1=smoothstep(.29,.57,tone);
        float wash2=smoothstep(.49,.70,tone);
        float wash3=smoothstep(.64,.86,tone);
        float load=saturate(.205*wash1+.208*wash2+.46*wash3+blue*.11
                  +.13*density+.043*sin(23.6*tone)*wash1);
        float waterline=1.-smoothstep(.002,.016,abs(tone-.578));
        load=saturate(load+(.043*waterline+.067*mottle+.051*fibres)*wash1);
        float3 art=lerp(paper,indigo,load*.91);
        art+=grain*(.68*load)+.31*(local-l);
        float warm=saturate((c.r-c.b-.052)*3.);
        art=lerp(art,float3(.57,.286,.161),warm*.66);

        // Curved, broken pen strokes. Width is in paper units with a pixel
        // footprint so the crosshatching stays legible at low resolution.
        float2 h=p+float2(1.6*tide+2.1*mottle+.47*tooth,1.7*mottle+.58*tooth);
        float strand=pulp(float2(dot(h,float2(.82,.57))*.032,dot(h,float2(-.57,.82))*.24));
        float band=dot(h,float2(-.56,.83))*.184+cloud*2.1+.085*strand;
        float scale=clamp(960.*texel.y,.43,1.86);
        float h1=hatch(band,.060+.045*density,.101*scale);
        float h2=hatch(dot(h,float2(.79,.61))*.157-tide*.63,.074,.089*scale);
        float h3=hatch(h.y*.253+h.x*.017+.6*tide,.067,.126*scale);
        float lines=h1*smoothstep(.53,.78,tone+.18*strand)*.61
                   +h2*smoothstep(.719,.964,tone+.14*mottle)*.47
                   +h3*smoothstep(.42,.68,tone+.15*fibres)*(1.-airframe)*.19;
        art=lerp(art,sepia,saturate(lines*pressure));
        art=lerp(art,sepia*.78,saturate(ink+rim));
        float3 dry=saturate(art);
        return float4(lerp(src.rgb,dry*dry,paperAmount),src.a);
    }
    ENDCG
    }
}
Fallback Off
}
