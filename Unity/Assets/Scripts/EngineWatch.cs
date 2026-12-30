using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// A composite WWII manoeuvring station, seen from the operator's eye.
// https://maritime.org/doc/fleetsub/chap3.php lists the submarine control
// stand, gages, switchboard and engine shutdown in the upper manoeuvring room.
// https://www.usskidd.com/how-fast-could-she-go/ describes shaft tachometers.
// One playable position combines instruments that might occupy several rooms.
// Japanese tags, paired wheel geometry and lamp placement are interpretive.
// The bilge and lube repeaters show relative indications, not measured pressures.
public sealed class EngineWatch {
 public readonly GameObject root;
 public const int Layer=27;
 public float night;
 const int paint=0, bronze=1, black=2, timber=3, dial=4, lens=5, deck=6, pointer=7,
     bulb=8, run=9, fault=10, steel=11, shade=12, flame=13, flood=14, enamel=15;
 const int rubber=0x121a19,wall=0xbdbba5, edge=0xe5e4cb, iron=0x485457, seal=0x232b2a, old=0xbe8540,
     brass=0xf0bd6c, silver=0xb7c5bb, hose=0x1c2526, red=0xb13728, cool=0x407d79,
     warm=0xffefb5, white=0xffffff, copper=0xb56e43, shadow=0x101716;
 static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int n)=>new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f).linear;
 readonly Material[] stock=new Material[2];
 readonly List<Mesh> meshes=new List<Mesh>(24);
 readonly List<Vector4> finish=new List<Vector4>(32768);
 readonly Vector4[] surface={
   // reflectivity, exponent, incandescence, signal
   new Vector4(.14f,33,0,0),new Vector4(.72f,52,0,0),new Vector4(.076f,24,0,0),
   new Vector4(.17f,27,0,0),new Vector4(.026f,14,.421f,0),new Vector4(.59f,82,0,0),
   new Vector4(.14f,22,0,0),new Vector4(.098f,21,.77f,0),new Vector4(.14f,22,2.32f,0),
   new Vector4(.4f,32,1.86f,1),new Vector4(.4f,32,3.6f,2),new Vector4(.48f,65,0,0),
   new Vector4(.009f,12,0,0),new Vector4(.4f,32,4.1f,3),new Vector4(.4f,32,3.6f,4),
   new Vector4(.16f,38,0,-1)
 };
 readonly Transform[] panel=new Transform[3],wheels=new Transform[2],meters=new Transform[6];
 readonly Transform[] orders=new Transform[2],answers=new Transform[2],levels=new Transform[2];
 readonly Transform[] levers=new Transform[2];
 Transform motors,steam;
 bool released;
 int setting=-1;
 static readonly int stationID=Shader.PropertyToID("_ToStation"),powerID=Shader.PropertyToID("_Power"),
  lampsID=Shader.PropertyToID("_Alarms"),flagID=Shader.PropertyToID("_Japanese"),motionID=Shader.PropertyToID("_Motion");



 readonly List<Vector3> pos=new List<Vector3>(32768);
 readonly List<Vector2> uv=new List<Vector2>(32768);
 readonly List<Color> colors=new List<Color>(32768);
 readonly List<Vector2Int> seams=new List<Vector2Int>();
 readonly List<int>[] tri=new List<int>[2];
 Quaternion basis=Quaternion.identity;
 Vector3 anchor;
 void Frame(Vector3 origin,float pitch=0,float yaw=0,float bank=0){
    anchor=origin;basis=Quaternion.Euler(pitch,yaw,bank);
 }
 static Vector2 UV(int tile,float u,float v){
   // Four pixel inset keeps the neighbouring sheet cells out of lower mips.
   return new Vector2(((tile&3)+.009f+.982f*u)*.125f,1-((tile>>2)+.991f-.982f*v)*.125f);
 }
 void Grid(int material,int color,int n,int m,Func<float,float,Vector3> fn,bool wrap=false,int cell=-1,
     Func<float,float,Vector2> art=null,float opacity=1){
   int tile=cell>=0?cell:material==bronze||material==steel?29:material==timber?30:material==deck?31:28;
   Color col=C(color);col.a=opacity;
   var faces=tri[material==lens?1:0];
   for(int j=0;j<=n;j++){
      float u=j/(float)n;
      if(wrap)seams.Add(new Vector2Int(pos.Count,pos.Count+m));
      for(int i=0;i<=m;i++){
        float v=i/(float)m;
        pos.Add(anchor+basis*fn(u,v));colors.Add(col);finish.Add(surface[material]);
        var st=art==null?new Vector2(u,v):art(u,v);
        uv.Add(UV(tile,st.x,st.y));
        if(i==0||j==0)continue;
        int b=pos.Count-1,a=b-m-2;
        faces.Add(a);faces.Add(b-1);faces.Add(b);
        faces.Add(b);faces.Add(a+1);faces.Add(a);
      }
   }
 }
 void Plane(int m,int c,Vector3 at,Vector3 across,Vector3 up){
   Grid(m,c,1,1,(u,v)=>at+across*(u-.5f)+up*(v-.5f));
 }
 void Box(int m,int c,Vector3 at,float w,float h,float depth){
    var x=X*w;var y=Y*h;var z=Z*depth;
    Plane(m,c,at-z*.5f,-x,y);Plane(m,c,at+z*.5f,x,y);
    Plane(m,c,at+x*.5f,-z,y);Plane(m,c,at-x*.5f,z,y);
    Plane(m,c,at+y*.5f,x,-z);Plane(m,c,at-y*.5f,x,z);
 }
 static void Axes(Vector3 d,out Vector3 x,out Vector3 y){
    x=Vector3.Cross(Abs(d.y)>.94f?Z:Y,d).normalized;y=Vector3.Cross(d,x);
 }
 static Vector3 Radial(Vector3 x,Vector3 y,float u)=>x*Cos(u*2*PI)+y*Sin(u*2*PI);
 void Disc(int m,int c,Vector3 at,float radius,int n=36,int tile=-1,float alpha=1){
    Grid(m,c,1,n,(r,t)=>at+Radial(X,Y,t)*(r*radius),true,tile,
     (r,t)=>new Vector2(.5f+.499f*r*Cos(t*PI*2),.5f+.499f*r*Sin(t*PI*2)),alpha);
 }
 void Tube(int m,int c,Vector3 a,Vector3 b,float r,float end=-1,int n=12,bool cap=false){
    Vector3 d=(b-a).normalized;Axes(d,out var x,out var y);if(end<0)end=r;
    Grid(m,c,1,n,(u,t)=>Vector3.Lerp(a,b,u)+Radial(x,y,t)*Lerp(r,end,u),true);
    if(cap){
       Grid(m,c,1,n,(u,t)=>a+Radial(x,-y,t)*(r*u),true);
       Grid(m,c,1,n,(u,t)=>b+Radial(x,y,t)*(end*u),true);
    }
 }
 void Ring(int m,int c,Vector3 at,float r,float wire,int n=48,int k=8){
    Grid(m,c,k,n,(u,t)=>at+Radial(X,Y,t)*(r+wire*Cos(2*PI*u))+Z*(wire*Sin(2*PI*u)),true);
 }
 void Orb(int m,int c,Vector3 at,float x,float y,float z,int n=14){
   Grid(m,c,Max(4,n/2),n,(u,t)=>{
      float a=(u-.5f)*PI;
      return at+V(x*Cos(a)*Sin(t*2*PI),y*Sin(a),z*Cos(a)*Cos(t*2*PI));
   },true);
 }
 void Hose(int m,int c,float r,int n,Func<float,Vector3> path,int sides=9){
   Grid(m,c,n,sides,(u,t)=>{
     var d=(path(Min(1,u+.001f))-path(Max(0,u-.001f))).normalized;
     var x=Vector3.Cross(d,Abs(d.z)<.95f?Z:Y).normalized;
     return path(u)+Radial(x,Vector3.Cross(d,x),t)*r;
   },true);
 }
 void Bolt(Vector3 at,float r,int c=iron,bool notch=true){
   Tube(bronze,c,at,at-Z*r*.48f,r,r*.88f,6,true);
   if(notch){
     var d=V(Cos(at.x*71+at.y*7),Sin(at.x*71+at.y*7),0);
     Tube(black,rubber,at-Z*r*.48f-d*r*.65f,at-Z*r*.48f+d*r*.65f,r*.092f,-1,4);
   }
 }
 Transform Flush(string title,Transform parent=null){
    var mesh=new Mesh{name=title,indexFormat=pos.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
    meshes.Add(mesh);mesh.SetVertices(pos);mesh.SetUVs(1,finish);mesh.SetColors(colors);mesh.SetUVs(0,uv);
    var mats=new List<Material>();
    for(int i=0;i<tri.Length;i++)if(tri[i].Count>0)mats.Add(stock[i]);
    mesh.subMeshCount=mats.Count;
    int k=0;
    for(int i=0;i<tri.Length;i++)if(tri[i].Count>0){
       mesh.SetTriangles(tri[i],k++,false);tri[i].Clear();
    }
    mesh.RecalculateBounds();mesh.RecalculateNormals();var normal=mesh.normals;
    foreach(var p in seams)normal[p.x]=normal[p.y]=(normal[p.x]+normal[p.y]).normalized;
    mesh.normals=normal;mesh.UploadMeshData(true);
    var obj=new GameObject(title);var t=obj.transform;t.SetParent(parent?parent:root.transform,false);
    obj.layer=Layer;obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=obj.AddComponent<MeshRenderer>();r.sharedMaterials=mats.ToArray();
    r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    finish.Clear();pos.Clear();colors.Clear();uv.Clear();seams.Clear();return t;
 }
 Transform Item(string name,Vector3 pos,Quaternion orientation){
    var t=Flush(name);t.localPosition=pos;t.localRotation=orientation;return t;
 }
 // Elliptical elbows and lagging bands follow the local tangent of the pipe.
 void Elbow(Vector3 pt,float r,float size,int s){
    Hose(timber,wall,size,17,t=>pt+V(s*r*Cos(t*PI*.5f),r*Sin(t*PI*.5f),0),14);
 }
 void Flange(Vector3 pt,float size,int side){
    Frame(pt,0,0,side);
    Tube(steel,iron,-Z*.011f,Z*.024f,size*1.38f,-1,20,true);
    Tube(black,seal,Z*.004f,Z*.011f,size*1.4f,-1,20);
    for(int i=0;i<8;i++){
       float a=PI*.25f*i;
       var q=V(Cos(a)*size*1.145f,Sin(a)*size*1.145f,-.027f);
       Tube(steel,silver,q,q+Z*.067f,size*.087f,-1,6,true);
    }
    Frame(Vector3.zero);
 }
 void Handwheel(float radius,int tint,int spokes,bool grip){
    float tube=.087f*radius;
    Ring(paint,tint,Vector3.zero,radius,tube,48,9);
    Ring(steel,silver,Z*.004f,radius-tube*.55f,tube*.49f,41,7);
    for(int i=0;i<spokes;i++){
       float a=(float)i/spokes;
       var rim=Radial(X,Y,a)*radius;
       Tube(paint,tint,Z*(radius*.19f),rim,tube*1.34f,tube*.75f,9);
    }
    Tube(steel,iron,Z*(radius*.37f),-Z*.006f,radius*.198f,radius*.212f,18,true);
    Tube(bronze,brass,-Z*.006f,-Z*.014f,radius*.166f,radius*.142f,6,true);
    Ring(black,hose,-Z*.015f,radius*.072f,.002f,12,5);
    if(grip){
       var p=Y*radius;
       Tube(bronze,old,p+Z*.014f,p-Z*.038f,.013f,.009f,14,true);
       Grid(timber,0x683c23,15,14,(u,v)=>{
          float r=.0115f+.006f*Sin(u*PI)+.0015f*Cos(16*u);
          return p-Z*(.026f+u*.057f)+Radial(X,Y,v)*r;
       },true);
       Tube(steel,silver,p-Z*.081f,p-Z*.087f,.0135f,.012f,15,true);
       Bolt(p-Z*.087f,.005f,old);
       for(int i=-1;i<=1;i+=2){
          Hose(bronze,brass,tube*1.05f,4,u=>Radial(X,Y,.25f+i*(.043f+.011f*u))*radius,8);
       }
    }
 }
 void Light(Vector3 pt,float r,float pitch=0){
    Frame(pt,pitch);
    Tube(steel,seal,Z*.116f,Z*.018f,r*.77f,r*1.15f,23,true);
    Ring(bronze,old,Z*.018f,1.07f*r,.012f,24,6);
    Orb(bulb,0xffe2ac,Vector3.zero,.82f*r,.82f*r,.76f*r,19);
    for(int j=0;j<6;j++){
       var side=Radial(X,Y,j/6f)*r;
       Hose(steel,iron,.0034f,12,t=>side*Cos(t*1.57f)-Z*(r*.895f*Sin(t*1.57f)),5);
    }
    Ring(steel,iron,-Z*(r*.64f),.69f*r,.0034f,24,5);
    Frame(Vector3.zero);
 }
 void Workshop(){
    Frame(Vector3.zero);
    Box(paint,0x758179,V(0,-.31f,2.67f),3.75f,2.74f,.067f);
    Box(paint,wall,V(0,.923f,.21f),3.71f,.042f,5.1f);
    Box(paint,0x536266,V(0,-.31f,-1.99f),3.75f,2.74f,.067f);
    Box(deck,iron,V(0,-1.47f,.201f),3.73f,.054f,5.1f);
    for(int i=-3;i<=3;i++){
       float u=i*.447f;
       Box(steel,iron,V(u,-.314f,2.57f),.034f,2.58f,.135f);
       Box(paint,0x6c7974,V(0,.847f,u),3.61f,.108f,.05f);
       Box(paint,shadow,V(u,-1.438f,.14f),.021f,.007f,4.2f);
    }
    Box(black,seal,V(0,.526f,2.43f),1.18f,.539f,.21f);
    for(int i=-6;i<=6;i++){
       float y=.526f+.0365f*i;
       Box(paint,0x4a5b5a,V(0,y,2.28f),1.12f,.024f,.067f);
       Box(steel,greyMetal,V(0,y+.008f,2.243f),1.12f,.003f,.012f);
    }
    for(int s=-1;s<2;s+=2){
       Box(paint,0x798780,V(1.794f*s,-.321f,.156f),.067f,2.76f,5.1f);
       for(int i=0;i<5;i++){
          float x=(.53f+i*.174f)*s;
          Tube(paint,i%2==1?greyMetal:iron,V(x,.728f,-1.9f),V(x,.728f,2.46f),.066f,-1,11);
          for(int b=0;b<4;b++){
             float z=.41f+.58f*b;
             Tube(steel,0x737e76,V(x,.728f,z),V(x,.728f,z+.026f),.076f,-1,13);
          }
       }
       // Insulated riser, elbow and a bolted transfer manifold.
       float px=1.128f*s;
       Tube(timber,wall,V(px,-1.42f,1.186f),V(px,.273f,1.186f),.101f,-1,23);
       Elbow(V(.902f*s,.273f,1.186f),.226f,.101f,s);
       Tube(timber,wall,V(.902f*s,.499f,1.186f),V(.674f*s,.499f,1.186f),.101f,-1,19);
       Tube(steel,iron,V(.708f*s,.499f,1.186f),V(.681f*s,.499f,1.186f),.12f,-1,17,true);
       Tube(steel,seal,V(.674f*s,.499f,1.186f),V(.674f*s,.499f,2.59f),.092f,-1,18);
       for(int i=0;i<15;i++){
         float y=.223f-.103f*i;
         Tube(steel,i==1||i==6?copper:greyMetal,V(px,y,1.186f),V(px,y+.009f,1.186f),.105f,-1,18);
       }
       for(int i=0;i<3;i++){
         float x=s*(.79f+.072f*i);
         Tube(steel,i==0?copper:iron,V(x,-1.416f,1.317f),V(x,.663f,1.317f),.028f,-1,12);
         for(int j=-2;j<=2;j++){
           var p=V(x,j*.276f,1.317f);
           Tube(bronze,old,p,p+Y*.027f,.036f,-1,8,true);
         }
       }
       for(int i=0;i<2;i++){
          float y=i==0?-.29f:.028f;
          var centre=V(s*(i==0?1.044f:.98f),y,1.082f);
          Tube(paint,0x4c6764,centre+Z*.361f,centre-Z*.121f,.088f,.057f,12,true);
          Flange(centre,.087f,0);
          Frame(centre-Z*.161f);
          Handwheel(i==0?.102f:.091f,i==0?cool:red,5,false);
          Frame(Vector3.zero);
       }
       for(int j=0;j<5;j++){
          float x=s*(.283f+j*.053f),h=.334f-.018f*j;
          Hose(steel,j%2==0?copper:old,.0105f,18,t=>{
             float a=t*PI*.5f;
             return V(x,h-.105f*(1-Sin(a)),1.089f+.175f*(1-Cos(a)));
          },8);
          Tube(steel,j%2==0?copper:old,V(x,h,1.264f),V(x,h,2.52f),.0105f,-1,8);
          Tube(bronze,brass,V(x,.238f,1.089f),V(x,.264f,1.089f),.018f,-1,7,true);
       }
       // Switchboard banks, insulated cables, bolted covers and water lines.
       Box(paint,0x566a64,V(.848f*s,-.205f,1.834f),.814f,1.484f,.334f);
       for(int i=-3;i<4;i++){
          Box(paint,0x394a48,V(.863f*s,i*.147f,1.64f),.686f,.132f,.041f);
          for(int j=0;j<6;j++){
            float x=s*(.594f+j*.111f);
            Tube(black,seal,V(x,i*.147f,1.62f),V(x,i*.147f,1.568f),.028f,.018f,9,true);
          }
       }
       Box(enamel,0xb8bbae,V(s*1.563f,-.353f,.312f),.233f,1.819f,1.823f);
       for(int i=-2;i<=2;i++){
          float z=i*.388f+.233f;
          Box(paint,iron,V(s*1.392f,-.355f,z),.114f,1.805f,.026f);
          Tube(steel,silver,V(1.294f*s,-.495f,z),V(1.294f*s,.39f,z),.033f,-1,10);
       }
       Light(V(1.209f*s,.377f,1.437f),.097f,-19);
    }
    Light(V(0,.431f,1.189f),.084f,-21);
    Tube(paint,seal,V(0,.431f,1.288f),V(0,.857f,1.288f),.026f,-1,12);
    // Grated deck and the outboard guard rail at the edge of the pit.
    for(int i=-8;i<=8;i++)Box(steel,0x586362,V(i*.16f,-1.418f,1.23f),.032f,.04f,2.425f);
    for(int i=0;i<4;i++){
       var p=V(.577f*(i-1.5f),-.616f,1.802f);
       Tube(steel,old,p,p-Y*.774f,.029f,-1,10);
    }
    Tube(steel,old,V(-1.48f,-.601f,1.802f),V(1.48f,-.601f,1.802f),.032f,-1,12);
    Flush("Frames, overhead lagging and auxiliary manifolds");
 }
 const int greyMetal=0x8c9b92;
 void Cabinet(){
    Frame(Vector3.zero);
    Box(enamel,0x819999,V(0,-.448f,1.093f),1.43f,1.348f,.232f);
    Box(steel,shadow,V(0,-.061f,.949f),1.456f,.593f,.075f);
    Box(enamel,0x91a79f,V(0,-.059f,.924f),1.448f,.585f,.064f);
    Box(paint,0x354443,V(0,.239f,.998f),1.513f,.04f,.369f);
    Box(steel,greyMetal,V(0,.229f,.814f),1.5f,.019f,.012f);
    Box(bulb,0xffdf93,V(0,.218f,.852f),1.239f,.011f,.027f);
    Box(black,seal,V(0,-.626f,1.027f),1.439f,.578f,.215f);
    for(int s=-1;s<2;s+=2){
       float x=s*.704f;
       Box(paint,iron,V(x,-.396f,.843f),.039f,1.305f,.209f);
       Box(steel,greyMetal,V(x,-.356f,.729f),.012f,1.183f,.013f);
       for(int i=0;i<8;i++)Bolt(V(x,.187f-i*.092f,.728f),.0067f,silver,false);
       Box(paint,seal,V(s*.29f,.014f,.885f),.325f,.377f,.021f);
       Box(enamel,0x768780,V(s*.29f,.014f,.875f),.317f,.371f,.017f);
       Box(enamel,0x9aaea2,V(s*.565f,-.066f,.876f),.223f,.46f,.035f);
       for(int i=-1;i<=1;i+=2){
          Bolt(V(.29f*s+.143f*i,.182f,.861f),.0063f,silver);
          Bolt(V(.29f*s+.143f*i,-.155f,.861f),.0063f,silver);
          Bolt(V(.565f*s+.092f*i,-.272f,.853f),.0058f,silver);
       }
       // Bilge sight tubes have a moving blue column between graduated guards.
       var p=V(.110f*s,-.162f,.802f);
       Box(black,shadow,p+V(0,.085f,.042f),.037f,.209f,.046f);
       Tube(steel,wall,p,p+Y*.177f,.0114f,-1,11);
       Tube(lens,white,p,p+Y*.177f,.0158f,-1,14);
       for(int j=0;j<=10;j++){
          var q=p+V(-.018f*s,.0177f*j,-.016f);
          Box(steel,j%5==0?brass:wall,q,j%5==0?.023f:.012f,.0017f,.002f);
       }
       for(int j=0;j<=1;j++){
          var q=p+Y*.177f*j;
          Tube(bronze,old,q-Y*.014f,q+Y*.014f,.021f,-1,11,true);
          Tube(steel,greyMetal,q,q+Z*.077f,.018f,-1,9);
       }
       // Dome gong and spring striker of the local answer telegraph.
       var gong=V(.565f*s,.138f,.831f);
       Tube(black,seal,gong+Z*.049f,gong+Z*.012f,.049f,-1,16,true);
       Orb(bronze,0xdfae5e,gong,.055f,.055f,.035f,20);
       Bolt(gong-Z*.035f,.0085f,old);
       Tube(steel,silver,gong+V(.066f*s,-.067f,-.008f),gong+V(.066f*s,.008f,-.012f),.0041f,-1,7);
       Orb(steel,iron,gong+V(.065f*s,.01f,-.012f),.011f,.011f,.011f,9);
       // Outboard locking handles and local valve rods.
       for(int j=0;j<2;j++){
          var p1=V(s*(.408f+.056f*j),-.218f,.811f);
          Box(paint,iron,p1+Z*.015f,.036f,.068f,.023f);
          Tube(bronze,old,p1+Z*.024f,p1-Z*.017f,.013f,.011f,10,true);
          Tube(steel,silver,p1-Z*.017f,p1+V(0,j%2==0?.035f:-.032f,-.047f),.004f,-1,7);
          var grip=p1+V(0,j%2==0?.035f:-.032f,-.047f);
          Tube(black,j==0?red:seal,grip,grip-Z*.018f,.009f,.011f,9,true);
       }
       for(int i=0;i<3;i++){
          float z=.924f+.064f*i,r=.013f+i*.005f;
          var top=V(s*(.808f+.053f*i),-.312f,z);
          Tube(steel,i==0?copper:iron,top,top-Y*.94f,r,-1,9);
          Tube(steel,i==0?copper:iron,top,top-X*(s*.235f),r,-1,9);
       }
    }
    Box(paint,shadow,V(0,-.026f,.868f),.174f,.389f,.048f);
    Box(enamel,0x869386,V(0,-.023f,.853f),.169f,.38f,.039f);
    Box(black,hose,V(0,-.26f,.717f),.343f,.099f,.115f);
    Box(steel,iron,V(0,-.26f,.662f),.338f,.094f,.028f);
    for(int j=0;j<4;j++){
       var p=V((j-1.5f)*.066f,-.239f,.632f);
       Tube(black,shadow,p+Z*.023f,p-Z*.003f,.022f,.021f,17,true);
       Ring(bronze,old,p-Z*.004f,.017f,.0035f,18,5);
       Orb(j==2?flame:j==1?fault:j==0?run:flood,j==2?0xff4222:j==1?0xffae28:j==0?0x5af093:0x47caff,
          p-Z*.005f,.015f,.015f,.012f,14);
       Tag(p+V(0,-.041f,.013f),.061f,.025f,16+j);
    }
    Box(black,shadow,V(0,-.491f,.766f),1.51f,.061f,.472f);
    Box(timber,0x60432c,V(0,-.475f,.762f),1.502f,.034f,.458f);
    Tube(bronze,0xd8a258,V(-.75f,-.467f,.525f),V(.75f,-.467f,.525f),.014f,-1,13,true);
    for(int s=-1;s<2;s+=2) {
       var pt=V(.605f*s,-.397f,.727f);
       Tube(steel,silver,pt-X*.074f,pt+X*.074f,.014f,-1,10);
       for(int i=-1;i<=1;i+=2)
          Tube(steel,silver,pt+X*(i*.069f),pt+V(i*.069f,-.071f,.057f),.013f,-1,10);
    }
    // Log sheets clipped to a leather-backed writing slope below the lamps.
    Frame(V(0,-.426f,.691f),-13);
    Box(timber,0x442416,Vector3.zero,.196f,.014f,.227f);
    Box(timber,0xab9876,Y*.009f,.161f,.007f,.202f);
    Grid(paint,0xe6e4d0,2,6,(u,t)=>V((u-.5f)*.161f,.013f+.0012f*Sin(t*PI),(t-.5f)*.202f),false,27);
    Tube(steel,greyMetal,V(-.044f,.02f,.093f),V(.044f,.02f,.093f),.006f,-1,12,true);
    Box(steel,iron,V(0,.018f,.088f),.071f,.004f,.024f);
    for(int s=-1;s<=1;s+=2){
       Tube(bronze,old,V(.031f*s,.017f,.091f),V(.031f*s,.022f,.091f),.0034f,-1,6,true);
       Tube(steel,iron,V(.083f*s,-.01f,-.082f),V(.083f*s,-.07f,.084f),.006f,-1,8);
    }
    var pencil=V(.068f,.019f,-.082f);
    var end=V(.019f,.019f,.065f);
    Tube(paint,0xb96226,pencil,end,.0038f,-1,6,true);
    Tube(timber,0xe2b786,end,end+V(-.004f,0,.012f),.0038f,.00055f,6,true);
    Tube(steel,silver,pencil,pencil+V(.003f,0,-.009f),.0042f,-1,10,true);
    Frame(Vector3.zero);
    Flush("Gongs, bilge tubes, annunciators and enamel switchboard");
 }

 void Tag(Vector3 p,float w,float h,int cell){
    Box(steel,old,p+Z*.003f,w+.004f,h+.004f,.004f);
    Grid(dial,white,1,1,(u,t)=>p+V((u-.5f)*w,(t-.5f)*h,0),false,cell);
 }
 // The chart is on its own plane behind the pointer and a bowed crystal.
 void Bezel(Vector3 p,float r,bool bright){
    Tube(shade,shadow,p+Z*.071f,p+Z*.014f,1.19f*r,1.188f*r,30,true);
    Tube(paint,seal,p+Z*.011f,p+Z*.001f,1.14f*r,1.106f*r,40,true);
    Ring(bronze,bright?brass:old,p-Z*.004f,r*1.049f,.058f*r,43,8);
    Ring(steel,silver,p-Z*.005f,r*1.112f,.015f*r,42,5);
    Ring(black,hose,p-Z*.004f,r*.989f,.025f*r,41,5);
    Grid(lens,white,4,39,(u,t)=>p+Radial(X,Y,t)*(.975f*r*u)-Z*(.011f+.012f*(1-u*u)),true);
    for(int i=0;i<4;i++)Bolt(p+Radial(X,Y,(i+.5f)*.25f)*r*1.154f-Z*.005f,r*.035f,old);
 }
 static Vector3 Tacho(int s)=>V(.298f*s,-.007f,.806f);
 static Vector3 Bell(int s)=>V(.570f*s,-.045f,.785f);
 static Vector3 Aux(int s)=>V(.567f*s,-.218f,.796f);
 static Vector3 Mid(int s)=>V(0,.089f*s-.017f,.778f);
 const float tachR=.111f,bellR=.087f,auxR=.0505f,midR=.060f;
 void Moulding(){
    Frame(Vector3.zero);
    for(int s=-1;s<2;s+=2){
       Bezel(Tacho(s),tachR,false);
       Bezel(Bell(s),bellR,true);
       Bezel(Aux(s),auxR,false);
       Bezel(Mid(s),midR,false);
       // Two main spindle housings run out towards the watch stander.
       var p=WheelAt(s);
       var m=Quaternion.Euler(21,0,0)*Z;
       Tube(steel,iron,p+m*.046f,p+m*.301f,.038f,.055f,18,true);
       Tube(bronze,old,p+m*.058f,p+m*.104f,.049f,-1,14,true);
       Tube(paint,seal,p+m*.24f,p+m*.278f,.064f,-1,16,true);
       Box(black,shadow,V(s*.285f,-.239f,.856f),.194f,.083f,.029f);
       Box(enamel,0x6a7c72,V(s*.285f,-.239f,.831f),.189f,.072f,.022f);
       for(int j=-1;j<=1;j++){
          var q=V(s*.285f+j*.057f,-.237f,.808f);
          Tube(steel,silver,q+Z*.015f,q-Z*.007f,.017f,-1,14,true);
          Tube(black,j==1?red:seal,q-Z*.007f,q-Z*.024f,.012f,-1,14,true);
       }
    }
    Flush("Armoured gauge collars and spindle glands");
    for(int mode=0;mode<3;mode++){
       bool sub=mode==1,one=mode==2;
       Tag(V(0,.189f,.801f),.205f,.036f,12+mode);
       for(int j=0;j<2;j++){
          int s=j*2-1;
          Disc(dial,white,Tacho(s),tachR,52,0);
          Disc(dial,white,Bell(s),bellR,48,1);
          Disc(dial,white,Aux(s),auxR,36,4+j);
          Disc(dial,white,Mid(s),midR,40,(sub?6:2)+(1-j));
          Tag(V(.298f*s,.152f,.846f),.199f,.044f,(sub?25:one?10:8)+j);
       }
       panel[mode]=Flush(mode==1?"Electric motor scales":mode==2?"Single screw scales":"Engine room scales");
    }
 }
 Transform Hand(Vector3 p,float radius,int kind,string name){
    Frame(Vector3.zero);
    int tint=kind==0?warm:kind==1?shadow:0xcc341f;
    float full=kind==2?.95f:kind==1?.816f:.90f;
    float w=radius*(kind==1?.032f:.023f);
    Grid(pointer,tint,4,1,(u,t)=>{
       float width=w*(u<.25f?1.52f:u<.51f?1:u<.91f?1.34f:.14f);
       return V((2*t-1)*width,radius*Lerp(-.26f,full,u),0);
    });
    Tube(bronze,old,-Z*.002f,Z*.001f,.081f*radius,.086f*radius,14,true);
    if(kind!=2)Bolt(-Z*.003f,.044f*radius,brass,false);
    return Item(name,p-Z*(kind==2?.003f:.006f),Quaternion.identity);
 }
 static Vector3 WheelAt(int s)=>V(s*.265f,-.296f,.599f);
 void Controllers(){
    Frame(Vector3.zero);
    for(int j=0;j<2;j++){
       int s=j*2-1;
       meters[j]=Hand(Tacho(s),tachR,0,"Shaft tachometer");
       meters[j+2]=Hand(Mid(s),midR,j==0?1:0,j==0?"Bilge or battery":"Lube or depth");
       meters[j+4]=Hand(Aux(s),auxR,j,"Available power and load");
       orders[j]=Hand(Bell(s),bellR,2,"Bridge order");
       answers[j]=Hand(Bell(s),bellR,1,"Local answer");
       Tube(paint,0x3facc8,Vector3.zero,Y*.171f,.0129f,-1,12,true);
       levels[j]=Item("Bilge sight tube",V(.110f*s,-.162f,.802f),Quaternion.identity);
       Handwheel(.124f,s<0?0x9c3428:0x2e7367,6,true);
       wheels[j]=Item("Throttle handwheel",WheelAt(s),Quaternion.identity);
    }
    // Submarine selector bank with arcing handles and cable lugs.
    for(int j=-1;j<=1;j+=2){
       var p=V(j*.532f,-.393f,.689f);
       Box(paint,iron,p,.202f,.112f,.214f);
       Box(black,seal,p+V(0,.057f,-.011f),.173f,.012f,.127f);
       Box(enamel,0x8d9794,p-Z*.109f,.197f,.103f,.014f);
       for(int i=-3;i<=3;i++){
          float a=i*.285f;
          Tube(steel,silver,p+V(.085f*Sin(a),.027f,.046f*Cos(a)),
             p+V(.093f*Sin(a),.069f,.051f*Cos(a)),.008f,-1,8,true);
       }
       for(int i=0;i<4;i++){
         float x=.445f+i*.048f;
         Tube(black,seal,V(x*j,-.397f,.782f),V(x*j,-.407f,.983f),.021f,-1,13);
       }
       Tag(V(j*.532f,-.402f,.572f),.134f,.035f,24);
       for(int i=-1;i<=1;i+=2)for(int k=-1;k<=1;k+=2)
          Bolt(V(j*.532f+i*.084f,-.392f+k*.037f,.57f),.0056f,silver);
    }
    motors=Flush("Motor control contactors");
    for(int j=0;j<2;j++){
       Tube(steel,silver,Vector3.zero,Y*.123f,.01f,.0085f,10,true);
       Tube(black,seal,Y*.107f-X*.036f,Y*.107f+X*.036f,.017f,-1,12,true);
       levers[j]=Item("Electric drive changeover",V((j==0?-1:1)*.532f,-.374f,.668f),Quaternion.identity);
    }
    for(int s=-1;s<2;s+=2){
       for(int i=0;i<3;i++){
         var p=V(s*(.486f+.049f*i),-.308f,.784f);
         Tube(steel,copper,p,p-Y*.12f,.009f,-1,9);
         Tube(steel,old,p-Y*.046f,p-Y*.07f,.015f,-1,7,true);
       }
       Tag(V(s*.541f,-.324f,.741f),.107f,.035f,21);
    }
    steam=Flush("Lubrication pump return lines");
 }
 void Telephone(){
    Frame(V(-.827f,-.063f,.912f),0,15);
    Box(paint,0x40504d,V(0,-.01f,.033f),.169f,.329f,.076f);
    Box(black,hose,V(0,-.01f,-.005f),.159f,.307f,.018f);
    Tag(V(0,.121f,-.018f),.158f,.026f,23);
    Tube(black,hose,V(-.043f,-.099f,-.074f),V(-.043f,.07f,-.074f),.019f,-1,14,true);
    for(int i=0;i<2;i++){
       var q=V(-.043f,i==0?-.123f:.078f,-.076f);
       Tube(black,seal,q+Z*.038f,q-Z*.036f,.018f,.038f,19,true);
       Ring(steel,greyMetal,q-Z*.032f,.035f,.0034f,18,6);
       for(int k=0;k<9;k++)Disc(black,shadow,q-Z*.037f+Radial(X,Y,k/9f)*.019f,.0033f,6);
    }
    for(int j=0;j<3;j++)Bolt(V(.045f,.039f-.064f*j,-.034f),.014f,old);
    Hose(black,hose,.0048f,68,t=>V(-.042f+.148f*t+.0051f*Sin(28*PI*t),-.141f-.255f*Sin(PI*t),-.062f+.014f*t+.006f*Cos(28*PI*t)),6);
    Frame(Vector3.zero);
    Flush("Sound powered telephone");
 }

 void Stock(){
    var atlas=Resources.Load<Texture2D>("EngineWatch");
    var shader=Resources.Load<Shader>("Shaders/EngineWatch");
    if(!atlas||!shader)throw new InvalidOperationException("Missing engineering station resources");
    for(int i=0;i<2;i++){
       tri[i]=new List<int>();
       var m=stock[i]=new Material(shader){name=i==0?"Machine shop finishes":"Dial crystal",mainTexture=atlas};
       if(i==1){
          m.SetFloat("_Glass",1);m.SetFloat("_DepthWrite",0);m.renderQueue=3022;
          m.SetInt("_Src",5);m.SetInt("_Dst",10);
       }
    }
 }
 public EngineWatch(){
    root=new GameObject("Engine room • throttle board"){layer=Layer};
    root.SetActive(false);
    Stock();Workshop();Cabinet();Telephone();Moulding();Controllers();
    pos.TrimExcess();colors.TrimExcess();uv.TrimExcess();seams.TrimExcess();finish.TrimExcess();
    foreach(var t in tri)t.TrimExcess();
    Configure(0);
 }
 void Configure(int mode){
    if(mode==setting)return;
    for(int i=0;i<3;i++)panel[i].gameObject.SetActive(i==mode);
    motors.gameObject.SetActive(mode==1);steam.gameObject.SetActive(mode!=1);
    foreach(var t in levers)t.gameObject.SetActive(mode==1);
    setting=mode;
 }
 static float Telegraph(float order){
    float a=Abs(order);
    return Sign(order)*(a<.028f?0:a<=.26f?30:a<=.55f?60:a<=.81f?90:120);
 }
 static void Rotate(Transform t,float clockwise){
    t.localRotation=Quaternion.AngleAxis(-clockwise,Z);
 }
 static float Arc(float f)=>-140+280*Clamp01(f);
 public void Animate(float time,NavalDrive drive,int hull,bool japanese,float fire){
    if(released||drive==null)return;
    bool sub=drive.submarine||hull==25||hull==26;
    bool one=drive.singleShaft||hull==28||hull==31;
    Configure(sub?1:one?2:0);
    float health=Clamp01(drive.health),water=Clamp01(drive.water),heat=Clamp01(fire);
    float combined=(drive.port+drive.starboard)*.5f;
    float load=0,limit=Max(1,drive.shaftLimit);
    float phase=Repeat(time,600);
    for(int j=0;j<2;j++){
       float order=Clamp(j==0?drive.port:drive.starboard,-1,1);
       float rpm=j==0?drive.portRPM:drive.starboardRPM;
       if(one){
          order=j==0?Max(0,combined):Min(0,combined);
          float shared=(drive.portRPM+drive.starboardRPM)*.5f;
          rpm=j==0?Max(0,shared):Min(0,shared);
       }
       float fraction=rpm/limit;
       float answer=fraction>=0?fraction:fraction/.37f;
       float jitter=Min(1,Abs(fraction)*8)*(.31f+1.42f*(1-health))*Sin(phase*(21+3*j));
       load+=.5f*Abs(fraction);
       Rotate(meters[j],Arc((rpm+100)/350)+jitter);
       Rotate(orders[j],Telegraph(order));
       Rotate(answers[j],Telegraph(answer));
       wheels[j].localRotation=Quaternion.Euler(21,0,0)*Quaternion.AngleAxis(-order*(sub?132:291),Z);
       if(sub)Rotate(levers[j],order*38);
       levels[j].localScale=V(1,Max(.016f,water+.019f*water*Sin(phase*3+j)),1);
    }
    if(one)load*=2;
    float capacity=health*(1-.63f*water);
    float oil=capacity*(.34f+.42f*load);
    Rotate(meters[2],Arc(sub?drive.battery:water));
    Rotate(meters[3],Arc(sub?drive.depth/120:oil));
    Rotate(meters[4],Arc(capacity));Rotate(meters[5],Arc(load));
    float warning=.72f+.28f*Sin(phase*7.43f);
    var alerts=new Vector4(load>.006f?1:0,health<.92f?warning:0,heat>.01f?warning:0,water>.025f?warning:0);
    float glow=.44f+.56f*health;
    glow*=1+.007f*Sin(phase*53)-.08f*(1-health)*Cos(phase*21);
    var matrix=root.transform.worldToLocalMatrix;
    var power=new Vector4(glow,Clamp01(night),heat,water);
    var motion=new Vector4(phase,load,health,sub?1:0);
    for(int i=0;i<2;i++){
       var m=stock[i];
       m.SetMatrix(stationID,matrix);m.SetVector(powerID,power);m.SetVector(motionID,motion);
       m.SetVector(lampsID,alerts);m.SetFloat(flagID,japanese?1:0);
    }
 }
 public void Dispose(){
    if(released)return;released=true;
    if(root)UnityEngine.Object.Destroy(root);
    foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
    foreach(var m in stock)if(m)UnityEngine.Object.Destroy(m);
    meshes.Clear();
    // The atlas and shader come from Resources and can be shared by another station.
 }
}

