using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using C=UnityEngine.Color;

// Period industrial waterfronts. Local +Z is the approach, not geographical north.
// Independent of world state: no cameras, vessels, smoke or explosion emitters.
public sealed class Ports {
    public GameObject obj;
    public Vector3 objective;
    readonly System.Random rng;
    readonly Material mat;
    readonly List<V> pos=new List<V>(58000),norm=new List<V>(58000);
    readonly List<Color32> tint=new List<Color32>(58000);
    readonly List<Vector2> uv=new List<Vector2>(58000);
    readonly List<int> ind=new List<int>(95000);
    readonly List<GameObject> intact=new List<GameObject>(),wreck=new List<GameObject>();
    readonly float[] cut={.001f,.19f,.38f,.56f,.72f,.91f};
    GameObject owner;
    int serial;
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    static C Col(int n) { return new C(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f).linear; }
    static readonly C rust=Col(0x904f38),ochre=Col(0xb38454),deck=Col(0x938779),earth=Col(0x8c7c67),
        slate=Col(0x4e5657),black=Col(0x252525),tar=Col(0x343636),gray=Col(0x787a75),
        tin=Col(0x8e9691),plaster=Col(0xbeb09b),white=Col(0xdacfb6),glass=Col(0x33454e),
        brick=Col(0x945e49),wood=Col(0x84664c),leaf=Col(0x4b6030),ash=Col(0x735f56),dirt=Col(0x64594b);
    float Rand(float a,float b) {return a+(b-a)*(float)rng.NextDouble();}
    static V P(float x,float y,float z){return new V(x,y,z);}
    public Ports(bool tokyo) : this(tokyo?1:2) {}
    public Ports(int location) {
        bool tokyo=location==1;
        obj=new GameObject(tokyo?"Tokyo Bay | 18 April 1942":location==3?"Ford Island | 7 December 1941":"Simpson Harbour | 2 November 1943");
        objective=P(0,tokyo?9:4,0);owner=obj;
        rng=new System.Random(tokyo?19420418:location==3?19411207:19431102);
        mat=Hangar.ShaderMat("Armor");mat.name="Weathered waterfront";
        mat.SetFloat("_Cull",0);mat.SetFloat("_Metal",.128f);mat.SetFloat("_Gloss",.23f);
        const int n=256;
        var grain=new Color32[n*n];var texture=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        texture.name="Mineral grain and weathering";texture.wrapMode=TextureWrapMode.Repeat;texture.anisoLevel=4;
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            float a=Rand(.77f,1.05f)+.14f*(PerlinNoise(i*.056f,j*.056f)-.5f)+.11f*(PerlinNoise(i*.35f,j*.038f)-.5f);
            byte t=(byte)(255*Clamp01(a));grain[i*n+j]=new Color32(t,t,t,255);
        }
        texture.SetPixels32(grain);texture.Apply(true,true);mat.mainTexture=texture;
        mat.SetTexture("_Relief",texture);mat.SetFloat("_ReliefK",.065f);
        if(tokyo)Tokyo();else if(location==3)Pearl();else Rabaul();
        Flush();Damage(0);
    }
    public void Damage(float damage) {
        for(int i=0;i<intact.Count;i++){
            bool fail=damage>=cut[i];
            if(intact[i].activeSelf==fail)intact[i].SetActive(!fail);
            if(wreck[i].activeSelf!=fail)wreck[i].SetActive(fail);
        }
    }
    // Combine by locality. Keeping batches below 64k vertices allows 16-bit indices.
    void Flush(){
        if(ind.Count==0)return;
        var m=new Mesh{name="Port section "+(++serial)};
        m.SetVertices(pos);m.SetNormals(norm);m.SetColors(tint);m.SetUVs(0,uv);
        m.SetTriangles(ind,0);m.UploadMeshData(true);
        var o=new GameObject(m.name);o.transform.SetParent(owner.transform,false);
        o.AddComponent<MeshFilter>().sharedMesh=m;var r=o.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
        pos.Clear();norm.Clear();tint.Clear();uv.Clear();ind.Clear();
    }
    void Point(V p,V n,C c){
        pos.Add(p);norm.Add(n);c.a=1;tint.Add(c);
        uv.Add(new Vector2(p.x+p.y*.37f,p.z-p.y*.93f+p.x*.13f)*.067f);
    }
    void Face(V a,V b,V c,V d,C ca,C cb,C cc,C cd,bool tri=false){
        if(pos.Count>61000)Flush();
        int i=pos.Count;
        V n=V.Cross(b-a,c-a).normalized;
        Point(a,n,ca);Point(b,n,cb);Point(c,n,cc);
        ind.Add(i);ind.Add(i+1);ind.Add(i+2);
        if(!tri){Point(d,n,cd);ind.Add(i);ind.Add(i+2);ind.Add(i+3);}
    }
    void Q(V a,V b,V c,V d,C col){Face(a,b,c,d,col,col,col,col);}
    void T(V a,V b,V c,C col){Face(a,b,c,c,col,col,col,col,true);}
    void Block(V p,V h,V u,V v,C color,bool baseFace=false) {
        V a=p-h-v,b=p-h+v,c=p+h+v,d=p+h-v;
        Q(a+u,b+u,c+u,d+u,color*1.13f);
        if(baseFace)Q(a-u,d-u,c-u,b-u,color*.6f);
        C dark=color*.61f;
        Face(a-u,b-u,b+u,a+u,dark,dark,color,color);
        Face(b-u,c-u,c+u,b+u,dark,dark,color,color);
        Face(c-u,d-u,d+u,c+u,dark,dark,color,color);
        Face(d-u,a-u,a+u,d+u,dark,dark,color,color);
    }
    void Box(V p,float w,float h,float d,C c){Block(p,X*(w*.5f),Y*(h*.5f),Z*(d*.5f),c);}
    void Bar(V a,V b,float r,C c) {
        var axis=(b-a).normalized;
        var x=V.Cross(axis,Abs(axis.y)>.95f?X:Y).normalized*r;
        Block((a+b)*.5f,x,V.Cross(axis,x),(b-a)*.5f,c,true);
    }
    void Drum(V p,float h,float lo,float hi,C col,int m=14,bool cap=true) {
        V last=X;
        for(int j=1;j<=m;j++){
            float a=j*2*PI/m;V dir=P(Cos(a),0,Sin(a));
            Face(p+last*lo,p+dir*lo,p+dir*hi+Y*h,p+last*hi+Y*h,col*.72f,col*.72f,col,col);
            if(cap)T(p+Y*h,p+dir*hi+Y*h,p+last*hi+Y*h,col*1.1f);
            last=dir;
        }
    }
    void Floor(V center,float width,float depth,C c){
        V a=X*width*.5f,b=Z*depth*.5f;
        Q(center-a-b,center-a+b,center+a+b,center+a-b,c);
    }
    // Industrial structures with transverse roof trusses and skylight monitors.
    void Shed(V p,float w,float h,float l,C wall,C roof,int level=1) {
        float r=Min(w*.21f,h*.45f);var top=p+h*Y;
        Box(p+Y*(h*.5f),w,h,l,wall);
        for(int s=-1;s<=1;s+=2){
            V e=top+X*(s*(w*.5f+.54f)),ridge=top+Y*r,d=Z*(l*.5f+.62f);
            Q(e-d,e+d,ridge+d,ridge-d,roof*(s<0?1.06f:.89f));
            V end=top+Z*(s*l*.5f);
            T(end-X*w*.5f,end+X*w*.5f,end+Y*r,wall);
            if(level==0)continue;
            Box(end-Y*.565f*h+Z*s*.08f,.39f*w,h*.87f,.19f,tar);
            Box(end-Y*.59f*h+Z*s*.21f,.34f*w,h*.82f,.17f,slate);
            Box(end+Z*s*.16f,.48f*w,.68f,.18f,glass);
            var side=top+X*(s*(w*.5f+.04f));
            Box(side-Y*(h*.34f),.19f,h*.29f,l*.95f,glass);
            int n=CeilToInt(l/6);
            for(int j=0;j<=n;j++) {
                float z=(j/(float)n-.5f)*l;
                Box(side+Z*z-Y*h*.5f,.33f,h,.27f,wall*1.23f);
                if(level==2)Bar(e+Z*z,ridge+Z*z,.087f,tin);
            }
        }
        if(level==2){
            Box(top+Y*(r+.25f),w*.25f,1.18f,l*.7f,glass);
            Box(top+Y*(r+.97f),w*.28f,.24f,l*.73f,tin);
        }
    }
    void Stack(V p,float h,float r) {
        Drum(p,h,r,r*.58f,brick,16,false);
        Drum(p,h*.15f,r*1.34f,r*1.2f,ash);
        for(int i=1;i<8;i++){
            float k=i/8f,b=r*(1.04f-.42f*k);
            Drum(p+Y*h*k,.33f,b,b,slate,16,false);
        }
        Drum(p+Y*(h*.91f),h*.09f,r*.673f,r*.67f,tar,16,false);
        Drum(p+Y*(h-.37f),.42f,r*.68f,r*.68f,ash,16);
        Drum(p+Y*(h+.05f),.12f,r*.54f,r*.54f,black,16);
        for(int s=-1;s<=1;s+=2)Bar(p+X*s*.42f-Z*r*1.16f,p+Y*h+X*s*.42f-Z*r*.78f,.06f,slate);
        for(float y=1;y<h;y+=1.4f){
            V mid=p+Y*y-Z*r*(1.16f-.38f*y/h);
            Bar(mid-X*.47f,mid+X*.47f,.049f,slate);
        }
    }
    void Tank(V p,float r,bool ornate=true){
        float h=r*1.31f;var c=C.Lerp(tin,plaster,Rand(0,1));
        Drum(p,.69f,r*1.15f,r*1.15f,slate,18);
        Drum(p+Y*.69f,h,r,r,c,20,false);
        Drum(p+Y*(h+.69f),r*.17f,r,.72f,gray,20);
        if(!ornate)return;
        for(int j=1;j<=3;j++)Drum(p+Y*(.65f+h*j/3),.16f,r+.17f,r+.17f,slate,20,false);
        Drum(p+Y*(h+.75f),.75f,.87f,.89f,tar,8);
        for(int s=-1;s<=1;s+=2)Bar(p+X*s*.45f-Z*(r+.32f),p+Y*(h+1.65f)+X*s*.45f-Z*(r+.32f),.09f,tar);
        for(float i=.7f;i<h+1.8f;i+=.83f)Bar(p+Y*i-X*.51f-Z*(r+.32f),p+Y*i+X*.51f-Z*(r+.32f),.064f,gray);
    }
    void WaterTower(V p) {
        for(int i=0;i<4;i++){
            float a=i*PI*.5f;
            V d=P(Cos(a),0,Sin(a)),e=P(-d.z,0,d.x);
            Bar(p+d*6,p+d*4+Y*21,.34f,slate);
            for(int j=0;j<4;j++){
                V u=p+Y*(j*5f);float r=6-.5f*j;
                Bar(u+d*r,u+e*r,.18f,rust);
                Bar(u+d*r,u+e*(r-.5f)+Y*5,.12f,rust);
                Bar(u+e*r,u+d*(r-.5f)+Y*5,.12f,rust);
            }
        }
        Drum(p+Y*19,3,2.5f,5.7f,slate);
        Drum(p+Y*22,7,5.7f,5.7f,gray);
        Drum(p+Y*29,2.18f,6.2f,.17f,rust);
        for(int j=0;j<4;j++)Drum(p+Y*(22+j*2),.17f,5.84f,5.84f,tar,14,false);
    }
    void Crane(V p,V dir,float s) {
        V l=V.Cross(Y,dir),a=p+Y*(s*9);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            V r=l*i+dir*j;
            Bar(p+r*(3.25f*s),a+r*1.34f*s,.44f*s,slate);
            Bar(p+r*(3.25f*s),a-r*1.34f*s,.115f*s,slate);
        }
        Box(a,7*s,1.16f*s,7*s,tar);
        Box(a+Y*2*s-dir*2*s,4.8f*s,3.75f*s,5*s,ochre);
        Box(a+Y*3.3f*s-dir*2*s,4.98f*s,1.12f*s,5.12f*s,glass);
        V arm=a+(dir*21+Y*15)*s,top=a+Y*13*s,heel=a-(dir*6-Y*3)*s;
        Bar(heel,top,.25f*s,tar);Bar(top,arm,.063f*s,tar);
        for(int i=-1;i<=1;i+=2){
            Bar(top,a+l*i*2*s,.19f*s,slate);
            V off=l*(1.3f*s*i);
            Bar(a+off,arm+off*.4f,.19f*s,rust);
            Bar(a+off+Y*(2*s),arm+off*.4f+Y*(.9f*s),.16f*s,ochre);
            for(int k=0;k<11;k++){
                V u=V.Lerp(a+off,arm+off*.4f,k/11f),v=V.Lerp(a+off,arm+off*.4f,(k+1)/11f);
                V shift=Y*((2-k*.1f)*s);
                Bar(u+(k%2==0?shift:V.zero),v+(k%2==0?V.zero:shift),.091f*s,rust);
            }
        }
        V hook=arm-Y*12*s;Bar(arm,hook,.051f*s,tar);Box(hook,.65f,.79f,.73f,slate);
    }
    void Pier(V p,V dir,float length,bool crane) {
        V l=V.Cross(Y,dir);
        Block(p+dir*length*.5f-Y*.61f,l*7,Y*.64f,dir*(length*.5f),wood,true);
        for(float k=1;k<length;k+=6){
            for(int s=-1;s<=1;s+=2){
                var q=p+dir*k+l*(s*6.2f);
                Bar(q-Y*6.8f,q+Y*.47f,.44f,tar);
                if(k+6<length)Bar(q-Y*4.6f,q+dir*6-Y,.19f,wood);
            }
            Bar(p+dir*k-l*7,p+dir*k+l*7,.09f,dirt);
        }
        for(int j=0;j<15;j++)Box(p+dir*Rand(3,length*.65f)+l*Rand(-5.2f,5.2f)+Y*.84f,2.2f,1.68f,2.6f,C.Lerp(wood,ochre,Rand(0,1)));
        if(crane)Crane(p+dir*(length-9),dir,.93f);
    }

    void Factory(){
        Box(P(0,3.42f,0),141,1.24f,175,slate);
        for(int lane=-1;lane<=1;lane++){
            for(int k=-6;k<=6;k++){
                var p=P(lane*44,4.1f,k*12);
                Box(p+Y*1.41f,6,2.8f,5.5f,tar);
                Drum(p+Y*2.81f,1.97f,2,1.43f,gray,8);
                Bar(p+X*15,p+X*15+Y*5,.31f,slate);
            }
        }
        Flush();
        for(int group=0;group<cut.Length;group++){
            for(int d=0;d<=1;d++){
                owner=new GameObject((d==0?"Mill bay ":"Collapsed bay ")+group);
                owner.transform.SetParent(obj.transform,false);
                (d==0?intact:wreck).Add(owner);
                for(int lane=-1;lane<=1;lane++)for(int k=-3;k<=3;k++){
                    int rank=Abs(k)+2*Abs(lane);
                    if(group!=rank)continue;
                    var p=P(lane*44,4.05f,k*24);
                    if(d==0){
                        for(int s=-1;s<=1;s+=2){
                            var wall=p+X*21.85f*s;
                            if(s==lane){
                                Box(wall+Y*7,.46f,14,24,brick);
                                for(int row=0;row<2;row++)
                                    Box(wall+X*.28f*s+Y*(4+row*5.82f),.15f,3.56f,23.7f,glass);
                            }
                            if(k==3*s){
                                var e=p+Z*s*11.86f;
                                Box(e+Y*7,44,14,.6f,brick);
                                T(e-X*22+Y*14,e+Y*20,e+X*22+Y*14,brick);
                                Box(e+Z*s*.4f+Y*4.91f,13,9.8f,.22f,tar);
                                Box(e+Z*s*.56f+Y*4.38f,12.5f,8.73f,.2f,slate);
                                Box(e+Z*s*.4f+Y*12.24f,41,2.43f,.29f,glass);
                                for(int j=-6;j<=6;j++)
                                    Box(e+Z*s*.7f+Y*12.24f+X*j*3.3f,.18f,2.44f,.19f,plaster);
                            }
                            var a=p+Y*14+X*22*s;var b=p+Y*20;
                            Q(a-Z*12,b-Z*12,b+Z*12,a+Z*12,s>0?slate:gray);
                            for(int k2=-2;k2<=2;k2++){
                                float z=k2*4.8f-2.4f;
                                Bar(wall+Z*z,wall+Z*z+Y*14,.39f,slate);
                                Bar(a+Z*z+Y*.06f,b+Z*z+Y*.06f,.14f,tin);
                                Bar(a+Z*z,b+Z*z-Y*6,.16f,slate);
                                Bar(a+Z*z,b+Z*z,.18f,slate);
                            }
                            for(int j=1;j<=2;j++){
                                V u=V.Lerp(a,b,j*.31f)+Y*.165f;
                                Q(u-Z*11.6f,u+Z*11.6f,u+Z*11.6f-X*1.5f*s+Y*.4f,u-Z*11.6f-X*1.5f*s+Y*.4f,glass);
                            }
                        }
                        Box(p+Y*20,6,2.6f,24,glass);Box(p+Y*21.5f,7,.47f,24,tin);
                        for(int j=-2;j<=2;j++)Box(p+Y*20+Z*j*5,6.22f,2.7f,.38f,slate);
                    }else{
                        Floor(p+Y*.04f,43.9f,23.9f,black);
                        for(int j=0;j<24;j++){
                            V a=p+P(Rand(-18,18),Rand(0,1.5f),Rand(-8,8));
                            V b=a+P(Rand(-2,4),Rand(2,5),Rand(-4,4));
                            V c=a+P(Rand(1,6),Rand(0,4),Rand(1,6));
                            C col=j%3==0?ash:tar;
                            T(a,b,c,col);T(a,b,a-Z*4,col*.7f);T(b,c,a-Z*4,col*.65f);
                        }
                        for(int s=-1;s<=1;s+=2)for(int j=-2;j<=2;j++){
                            V root=p+X*21*s+Z*j*4.7f;
                            V top=root+P(Rand(-3,3),Rand(3,13),Rand(-2,2));
                            V apex=p+P(Rand(-3,3),Rand(1,6),j*4.7f);
                            Bar(root,top,.42f,tar);Bar(top,apex,.31f,black);
                            Bar(top-Y*2,apex+Y*1.3f,.14f,rust);
                            if(j%2==0)Q(top,top+3*Z,apex+3*Z,apex,slate);
                        }
                    }
                }
                Flush();
            }
        }
        owner=obj;
    }
    void Tokyo(){
        // Reclaimed land, projecting piers, tidal basins and detached moles.
        Box(P(0,-2,2900),12500,10,5000,earth);
        Box(P(0,-2,115),720,10,570,deck);
        for(int s=-1;s<=1;s+=2){
            Box(P(s*845,-2,-159),670,10,1118,gray);
            Box(P(s*2400,-2,100),2120,10,600,slate);
            for(int i=0;i<3;i++){
                Pier(P(s*(104+98*i),3,-166),-Z,Rand(60,104),i<2);
                Pier(P(s*516,3,-573+i*171),-s*X,84,true);
            }
            V end=P(s*355,.72f,-910),far=P(s*1225,.72f,-690);
            Block((end+far)/2,X*(-2*s)+Z*9,Y*1.38f,(end-far)*.5f,slate);
            for(int j=0;j<=133;j++)
                Box(V.Lerp(end,far,j/133f)-Z*9,Pow(Rand(2.45f,3),2),Rand(2,4),Rand(3.3f,8.8f),gray*Rand(.74f,1.2f));
            Drum(end+Y*1.3f,8,3,1.6f,white);
            Drum(end+Y*9.3f,2,1.81f,1.81f,s==1?rust:leaf);
            Drum(end+Y*11.3f,1,2.3f,.1f,tar);
            for(int x=0;x<3;x++)for(int k=0;k<3;k++){
                var a=P((139+x*78)*s,3,-53+k*106);
                Shed(a,46,13,78,brick,k==2?tin:slate,2);
            }
            for(int j=0;j<4;j++){
                float x=s*(577+38*j);
                for(int k=0;k<5;k++)Tank(P(x,3,-642+k*42),Rand(12,16),k%2==0);
                Bar(P(x,4,-666),P(x,4,-433),.64f,tar);
                Stack(P(s*(142+j*39),3,225),Rand(43,73),3.65f);
            }
            for(int k=0;k<8;k++)Shed(P(s*(863+k*39),3,-471),32,16,211,plaster,gray);
            for(int k=0;k<6;k++)for(int j=0;j<6;j++)Shed(P(s*(617+j*98),3,-241+k*105),71,Rand(11,23),84,ash,tin*Rand(.55f,1.1f),0);
            WaterTower(P(105*s,3,-86));
            for(int j=0;j<4;j++)Shed(P(s*(39+j*67),3,322),55,15,114,plaster,gray);
            Floor(P(87*s,3.08f,141),18,520,slate);
            for(int j=-1;j<=1;j+=2)Box(P(87*s+j*.76f,3.23f,141),.19f,.23f,520,black);
            for(int k=0;k<9;k++){
                var a=P(s*87,3.42f,16*k-87);
                Box(a+Y*1.8f,3.4f,3,14,wood);Box(a+Y*3.5f,3.7f,.43f,14.4f,slate);
                for(int j=-3;j<=3;j++)Box(a+Y*1.81f+Z*j*1.88f,3.61f,3,.17f,tar);
            }
        }
        Flush();
        for(int i=-31;i<=31;i++)for(int j=0;j<28;j++){
            float x=i*104,z=465+j*111;
            Floor(P(x,3.13f,z),98,104,(j+i)%4==0?deck:dirt);
            for(int u=-1;u<=1;u+=2)for(int v=-1;v<=1;v+=2){
                float h=Rand(5,17),w=Rand(19,43),l=Rand(23,47);
                var p=P(x+u*24,3.14f,z+v*25);
                if((i+j+v)%4!=0)Shed(p,w,h,l,C.Lerp(ash,plaster,Rand(0,1)),C.Lerp(tar,gray,Rand(0,1)),0);
                else Box(p+Y*h*.5f,w,h,l,gray);
            }
        }
        Ridge(4300,260,false);
        Factory();
    }
    void Palm(V p,float h){
        V top=p+P(Rand(-2.4f,2.4f),h,Rand(-2.4f,2.4f));
        Bar(p,top,.17f,wood);
        float a=Rand(0,6.28f);
        for(int j=0;j<9;j++){
            a+=2.396f;
            V dir=P(Cos(a),0,Sin(a)),side=V.Cross(dir,Y)*h*.056f;
            V mid=top+(dir*.205f+Y*.095f)*h,tip=top+dir*h*Rand(.29f,.49f)+Y*h*Rand(-.21f,.13f);
            C c=C.Lerp(leaf,Col(0x829345),Rand(.05f,.8f));
            T(top,mid+side,mid-side,c);T(mid-side,mid+side,tip,c*.83f);
        }
    }
    void Tree(V p,float h){
        float z=Rand(.23f,.65f);
        var o=p+Y*h*.49f;
        var c=leaf*Rand(.47f,1.42f);
        Drum(o-Y*.45f*h,h*.45f,h*.13f,z*h,c*.71f,5,false);
        Drum(o,.5f*h,h*z,h*.12f,c,5);
    }
    void Ridge(float start,float h,bool green){
        for(int j=0;j<26;j++)for(int i=-66;i<66;i++){
            V a=RidgePt(i,j,h,start),b=RidgePt(i+1,j,h,start),c=RidgePt(i+1,j+1,h,start),d=RidgePt(i,j+1,h,start);
            C col=(green?Col(0x4c6147):Col(0x5a6361))*(.71f+.55f*PerlinNoise(i*.14f,j*.14f));
            Q(a,b,c,d,col);
        }
    }
    V RidgePt(int i,int j,float h,float start){
        float n=PerlinNoise(51+i*.075f,j*.125f)+PerlinNoise(i*.35f,j*.31f)*.3f;
        return P(i*139,-5+h*n*SmoothStep(0,1,j*.095f),start+148*j);
    }

    // Each shore is sampled independently, with terraces above the tide,
    // a beach and a broken, vegetated volcanic rim on the inland side.
    float Coast(int side,float z) {
        float entrance=Exp(-Pow((z+2540+side*350)*.0012f,2));
        float c=830+145*Sin(.0015f*z+side*.86f)+58*Sin(.0034f*z+side*1.27f);
        c+=81*(PerlinNoise(.005f*z,11*side)-.48f);
        return Max(535,c-192*entrance+Max(0,-z-3550)*.58f);
    }
    V ShorePoint(int side,float z,float d){
        float noise=PerlinNoise(z*.00235f+33,d*.003f+side*7);
        float fold=PerlinNoise(z*.0083f,d*.013f);
        float x=side*(Coast(side,z)+d);
        float h;
        if(d<0)h=3.3f+d*.59f;
        else if(d<=182)h=3.3f+noise*.41f;
        else {
            float range=SmoothStep(0,1,(d-182)/740);
            float hill=range*(98+237*noise+93*fold);
            float dx=x-side*(side>0?1930:1590),dz=z+(side>0?1840:760);
            float r=Sqrt(dx*dx+dz*dz);
            float sector=Atan2(dx,dz);
            float u=r*(1+.058f*Sin(sector*7)+.04f*Sin(sector*19)+.029f*Sin(sector*41));
            float cone=Max(0,1-u/1280);
            h=3.45f+hill+range*(side==1?510:346)*(cone*cone*.69f+cone*.31f);
            if(r<190)h-=range*186*(1-r/190);
            h+=range*Sin(r*.037f+sector*20)*6.9f;
        }
        return P(x,h,z);
    }
    C CoastColor(V p,float d,int side){
        if(d<1)return C.Lerp(Col(0x89816a),Col(0xc0a97c),Clamp01((d+14)/14));
        float n=PerlinNoise(p.x*.019f,p.z*.024f);
        if(d<182)return C.Lerp(Col(0x6a723c),Col(0x9c8959),n);
        var c=C.Lerp(Col(0x344d2e),Col(0x6d793e),PerlinNoise(p.x*.0058f,p.z*.0067f));
        float ashLine=side==1?423:360;
        return C.Lerp(c,ash,Clamp01((p.y-ashLine)*.007f))*(.61f+n*.71f);
    }
    void SideShore(int s){
        const int slices=252,depth=68;
        var pts=new V[slices+1,depth+1];var color=new C[slices+1,depth+1];
        for(int i=0;i<=slices;i++)for(int k=0;k<=depth;k++){
            float d=k==0?-20:k==1?-3:k==2?12:k==3?66:k==4?134:k==5?182:182+27*(k-5)+.95f*(k-5)*(k-5);
            float z=-6720+i*32;
            V p=ShorePoint(s,z,d);
            pts[i,k]=p;color[i,k]=CoastColor(p,d,s);
            if(k>0&&i>0)
                Face(pts[i-1,k-1],pts[i,k-1],p,pts[i-1,k],color[i-1,k-1],color[i,k-1],color[i,k],color[i-1,k]);
        }
        Flush();
        for(int i=0;i<1630;i++){
            float z=Rand(-5350,1260),d=Rand(196,840);
            V p=ShorePoint(s,z,d);Tree(p-Y*7,Rand(14,33));
        }
        for(int i=0;i<374;i++){
            float z=Rand(-5370,1260);
            Palm(ShorePoint(s,z,Rand(5,32))-Y*.5f,Rand(8,19));
        }
        for(int i=-106;i<24;i++){
            float z=50*i;
            Q(ShorePoint(s,z,51)+Y*.26f,ShorePoint(s,z,62)+Y*.26f,
              ShorePoint(s,z+50,62)+Y*.26f,ShorePoint(s,z+50,51)+Y*.26f,earth);
        }
        for(int i=-28;i<=8;i++){
            float z=i*142+32*s;
            if(i<-13&&i%3!=0)continue;
            if(i%3==0){
                Pier(ShorePoint(s,z,8)-Y*.61f,-s*X,Rand(76,149),i%2==0);
                for(int j=0;j<3;j++)Tank(ShorePoint(s,z+30*j,144)-Y*.35f,10,false);
            }else{
                for(int j=0;j<2;j++){
                    V p=ShorePoint(s,z+62*j,141)-Y*.36f;
                    Shed(p,31,7.3f,43,wood,j==0?gray:leaf,i>-7?1:0);
                }
            }
            var a=ShorePoint(s,z,95)-Y*.34f;
            Shed(a,29,10,76,earth,i%2==1?slate:tin,i>-6?2:1);
            for(int j=0;j<5;j++){
                var cargo=ShorePoint(s,z-23+j*9,37);
                Box(cargo+Y*1.4f,6,2.66f,4.8f,wood);
            }
        }
        Flush();
    }
    void Rabaul(){
        SideShore(-1);SideShore(1);
        Box(P(0,-2,2769),3700,10,2860,earth);
        Ridge(2140,689,true);
        for(int i=-6;i<=6;i++){
            float x=i*115;
            if(i%2==0)Pier(P(x,3,1342),-Z,Rand(82,147),true);
            for(int j=0;j<6;j++){
                float z=1407+111*j;
                Floor(P(x,3.08f,z),101,98,C.Lerp(leaf,dirt,Rand(0,1)));
                for(int s=-1;s<=1;s+=2){
                    var p=P(x+23*s,3.11f,z);
                    Shed(p,29,Rand(7,12),72,j%2==1?wood:plaster,C.Lerp(tin,slate,Rand(0,1)),j==0?1:0);
                    for(int k=0;k<3;k++)Palm(p+P(Rand(-18,18),0,-43),Rand(9,18));
                }
            }
        }
        WaterTower(P(-525,3,1515));
    }
    // Ford Island, the lower octagonal control room and unpainted S84 tank.
    // The tall control cab above the tank was completed only in 1942.
    void S84(V p){
        Box(p+Y*4.8f,22,9.6f,57,plaster);
        Box(p+Y*9.81f,23,.54f,58,slate);
        for(int s=-1;s<=1;s+=2){
            for(int j=-6;j<=6;j++){
                Box(p+P(s*11.09f,7.11f,j*4.15f),.34f,2.25f,2.3f,glass);
                Box(p+P(s*11.08f,2.48f,j*4.15f),.33f,4.95f,3.65f,tar);
            }
        }
        V tower=p+Z*13;
        for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
            V col=tower+P(s*4,9.7f,k*4);
            Bar(col,col+Y*26,.37f,gray);
            for(int j=0;j<5;j++){
                V a=col+Y*(5.2f*j);
                Bar(a,a+Z*(-k*8),.15f,tin);
                Bar(a,a+X*(-s*8),.15f,tin);
                Bar(a,a+Y*5.2f+Z*(-k*8),.12f,gray);
                Bar(a,a+Y*5.2f+X*(-s*8),.12f,gray);
            }
        }
        Drum(tower+Y*34,3,2,6.1f,gray,22);
        Drum(tower+Y*37,8,6.1f,6.1f,tin,22);
        for(int j=0;j<2;j++)Drum(tower+Y*(37+4*j),.4f,6.4f,6.4f,slate,22,false);
        V cab=p-Z*17;Box(cab+Y*12,8,4,8,white);
        Drum(cab+Y*14,1.2f,4.5f,4.5f,slate,8);
        Drum(cab+Y*15.2f,2.6f,4.5f,5,glass,8);
        Drum(cab+Y*17.8f,1.6f,5.7f,.26f,gray,8);
        Bar(cab+Y*18,cab+Y*25,.098f,slate);
    }
    void HangarBay(V p){
        Box(p+Y*7.25f,79,14.5f,65,plaster);
        for(int k=0;k<14;k++){
            float a=PI*k/14,b=PI*(k+1)/14;
            V u=p+P(0,14.5f+10*Sin(a),32.5f*Cos(a)),v=p+P(0,14.5f+10*Sin(b),32.5f*Cos(b));
            Q(u-X*40,u+X*40,v+X*40,v-X*40,gray);
            for(int s=-1;s<=1;s+=2){
                V off=X*(39.5f*s);
                T(u+off,v+off,p+Y*14.48f+off,plaster);
            }
            for(int r=-4;r<=4;r++)Bar(u+X*r*9.9f,v+X*r*9.9f,.165f,slate);
        }
        for(int s=-1;s<=1;s+=2){
            V end=p+X*(s*39.64f);
            Box(end+Y*6.6f,.56f,13.2f,58,tar);
            for(int k=-7;k<=7;k++){
                if(k<-3&&s>0)continue;
                var panel=end+P(.44f*s,6.46f,k*3.79f);
                Box(panel,.36f,12.93f,3.71f,tin);
                Box(panel+Y*3.1f+X*.21f*s,.18f,3.84f,3.46f,glass);
            }
            for(int j=-9;j<=9;j++)Box(p+P(4*j,9.4f,s*32.62f),3.71f,5.2f,.36f,glass);
        }
    }
    float Ford(float z,int s){
        float k=Clamp01(1-Pow(Abs((z-600)/1400),4));
        return 925+s*(530+43*Sin(z*.005f+s)+18*Sin(z*.0097f))*Sqrt(k);
    }
    void Pearl(){
        C grass=Col(0x7f864c);
        for(int i=0;i<140;i++){
            float z=-800+20*i;
            V a=P(Ford(z,-1),3,z),b=P(Ford(z,1),3,z),c=P(Ford(z+20,1),3,z+20),d=P(Ford(z+20,-1),3,z+20);
            Q(a,b,c,d,grass*(1+.056f*Sin(i*.4f)));
            Q(a,d,d-X*15-Y*6,a-X*15-Y*6,earth);Q(b,c,c+X*15-Y*6,b+X*15-Y*6,earth);
        }
        Floor(P(922,3.15f,545),95,1920,gray);
        Floor(P(922,3.19f,545),71,1900,slate);
        Floor(P(703,3.15f,475),206,1620,deck);
        Floor(P(1138,3.15f,435),180,1598,gray);
        for(int s=-1;s<=1;s+=2){
            for(int i=-2;i<=6;i++)Floor(P(922+91*s,3.2f,219*i+116),115,33,gray);
            for(int i=-3;i<=12;i++){
                float z=i*95;
                Box(P(922+s*37,3.47f,z),.6f,.66f,.6f,white);
                if(i%3==0)Floor(P(922+25*s,3.25f,z),10,1.08f,white);
            }
        }
        for(int i=-2;i<9;i++){
            float z=i*124;
            if(i!=2)HangarBay(P(673,3.18f,z));
            if(i%2==0)HangarBay(P(1143,3.18f,z));
            else for(int j=0;j<3;j++)Shed(P(1088+j*53,3.18f,z),36,8.7f,94,white,gray);
            if(i%3==0)Pier(P(Ford(z,-1)+5,3,z),-X,64,false);
        }
        S84(P(718,3.17f,248));
        for(int k=-3;k<12;k++){
            float z=k*113;
            for(int s=-1;s<=1;s+=2){
                float x=Ford(z,s);
                for(int j=0;j<11;j++)Palm(P(Ford(z+j*8,s)-s*Rand(5,24),3,z+j*8),Rand(8.2f,17));
                if(Abs(x-925)>426){
                    Floor(P(x-87*s,3.09f,z),111,99,dirt);
                    for(int j=0;j<3;j++)Shed(P(x-(49+j*36)*s,3.14f,z),22,6,64,white,k%2==0?rust:gray);
                    for(int j=0;j<6;j++)Tree(P(x-s*Rand(35,136),3,z+42),Rand(8,14));
                }
            }
        }
        Flush();
        Box(P(-1850,-2,102),2590,10,4370,gray);
        Box(P(3130,-2,302),2550,10,4410,earth);
        Box(P(0,-2,4700),9400,10,4460,grass);
        for(int i=-9;i<10;i++){
            V a=P(-552,3,i*191);
            if(i%3!=0)Pier(a,X,135,true);
            for(int j=0;j<5;j++){
                Shed(a-X*(73+132*j),83,18,140,plaster,gray,j==0?1:0);
                Shed(P(1922+132*j,3,i*191),63,14,125,earth,slate,0);
            }
            for(int j=0;j<6;j++)Tank(a-X*(811+53*j),19,false);
        }
        for(int i=-12;i<12;i++)for(int j=0;j<5;j++)
            Shed(P(i*133,3,2541+j*135),92,Rand(8,22),96,plaster,gray,0);
        for(int i=0;i<1000;i++)Tree(P(Rand(-2260,2260),2,Rand(3180,3780)),Rand(11,28));
        Ridge(3210,1040,true);
    }
}

