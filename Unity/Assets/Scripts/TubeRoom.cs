using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Museum-inspired room for a game, not a functioning weapons installation.
// See research/潜艇鱼雷舱.md. Eye at (0,0,0) facing local +Z, down 8°, 68° vertical.
// The parent isolates layer 28 and turns this dry interior aft when appropriate.
public sealed class TubeRoom {
 public readonly GameObject root;
 public const int Layer=28;
 const int paint=0,bronze=1,black=2,timber=3,dial=4,lens=5,deck=6,pointer=7,
     bulb=8,ready=9,spent=10,steel=11,shade=12,selected=13,fired=14,blue=15;
 const int rubber=0x131d1e,wall=0xc5c5b4, edge=0xe5e5ce, iron=0x485457, seal=0x232b2a, old=0xab6733,
     brass=0xeebe72,silver=0xbcc5bd,hose=0x1c2526,red=0xa73826,cool=0x407a76,navy=0x334745,
     warm=0xffedbe,white=0xffffff,copper=0xb77246,shadow=0x091012,mint=0x84958b;
 static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int n)=>new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f).linear;
 readonly Material[] stock=new Material[2];
 readonly List<Mesh> meshes=new List<Mesh>(22);
 readonly List<Vector4> finish=new List<Vector4>(32768);
 readonly Vector4[] surface={
   // Reflectivity, specular exponent, emission, indicator bank.
   new Vector4(.142f,33,0,0),new Vector4(.72f,51,0,0),new Vector4(.082f,22,0,0),
   new Vector4(.16f,29,0,0),new Vector4(.031f,18,.43f,0),new Vector4(.48f,88,0,0),
   new Vector4(.13f,23,0,0),new Vector4(.111f,21,.51f,0),new Vector4(.18f,25,2.9f,0),
   new Vector4(.41f,45,1.73f,10),new Vector4(.35f,38,2.71f,20),new Vector4(.56f,65,0,0),
   new Vector4(.021f,14,0,0),new Vector4(.35f,43,2.7f,30),new Vector4(.31f,37,4.83f,40),
   new Vector4(.22f,36,.07f,0)
 };
 readonly Transform[] wheels=new Transform[10],lockers=new Transform[10],meters=new Transform[4];
 readonly Transform[] ends=new Transform[2];
 readonly Vector4[] lamps=new Vector4[10];
 int tubeNo,end=-1;
 bool released;
 static readonly int toRoomID=Shader.PropertyToID("_ToRoom"),lightID=Shader.PropertyToID("_Lighting"),
    flagID=Shader.PropertyToID("_Flags"),tintID=Shader.PropertyToID("_Tint");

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
        pos.Add(anchor+basis*fn(u,v));colors.Add(col);var f=surface[material];if(f.w>0)f.w+=tubeNo;finish.Add(f);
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
 void Cap(int m,int c,Vector3 at,Vector3 x,Vector3 y,float radius,int n,int tile=-1){
    if(tile<0)tile=m==bronze || m==steel?29:m==timber?30:28;
    int start=pos.Count;
    var f=surface[m];if(f.w>0)f.w+=tubeNo;
    var color=C(c);var indices=tri[m==lens?1:0];
    pos.Add(anchor+basis*at);finish.Add(f);colors.Add(color);uv.Add(UV(tile,.5f,.5f));
    for(int j=0;j<n;j++){
       float t=j*(2*PI/n),a=Cos(t),b=Sin(t);
       pos.Add(anchor+basis*(at+(x*a+y*b)*radius));finish.Add(f);colors.Add(color);
       uv.Add(UV(tile,.5f+.498f*a,.5f+.498f*b));
       indices.Add(start);indices.Add(start+j+1);indices.Add(start+(j+1)%n+1);
    }
 }
 void Disc(int m,int c,Vector3 at,float radius,int n=36,int tile=-1){
    Cap(m,c,at,X,Y,radius,n,tile);
 }
 void Tube(int m,int c,Vector3 a,Vector3 b,float r,float end=-1,int n=12,bool cap=false){
    Vector3 d=(b-a).normalized;Axes(d,out var x,out var y);if(end<0)end=r;
    Grid(m,c,1,n,(u,t)=>Vector3.Lerp(a,b,u)+Radial(x,y,t)*Lerp(r,end,u),true);
    if(cap){
       Cap(m,c,a,x,-y,r,n);
       Cap(m,c,b,x,y,end,n);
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

 // Narrow raised lettering. A pair of digits gives the position on the
 // engraver's 4x6 grid, / lifts the pen. The printing is part of the mesh.
 static string Stroke(char s){
   switch(s){
    case '0':case 'O':return "010516364541301001";
    case '1':return "142620/1040";
    case '2':return "051636454331010040";
    case '3':return "063645443313/3342413000";
    case '4':return "360242/3630";
    case '5':return "4606033342413000";
    case '6':return "4536160501103041423303";
    case '7':return "064620";
    case '8':return "13334445361605041302011030414233";
    case '9':return "011030414536160504133343";
    case 'A':return "000516364540/0242";
    case 'B':return "00063645433303/3342413000";
    case 'C':return "4536160501103041";
    case 'D':return "00062645412000";
    case 'E':return "46060040/0333";
    case 'F':return "000646/0333";
    case 'G':return "45361605011030414323";
    case 'H':return "0006/4046/0343";
    case 'I':return "0646/2620/0040";
    case 'K':return "0006/460240";
    case 'L':return "060040";
    case 'M':return "0006234640";
    case 'N':return "00064046";
    case 'P':return "00063645443303";
    case 'R':return "00063645443303/2340";
    case 'S':return "453616050413334241300001";
    case 'T':return "0646/2620";
    case 'U':return "060110304146";
    case 'V':return "062046";
    case 'W':return "0600234046";
    case 'Y':return "062346/2320";
    default:return "";
   }
 }
 void Stamp(string text,Vector3 p,float width,float height,int m=pointer,int tint=warm){
   float unit=width/(text.Length*6-2),stroke=Min(height*.148f,unit*.98f);
   for(int k=0;k<text.Length;k++){
      string path=Stroke(text[k]);Vector3 a=p;
      bool start=true;
      for(int j=0;j<path.Length;){
         if(path[j]=='/'){start=true;j++;continue;}
         float x=(k*6+path[j++]-'0')*unit-width*.5f;
         float y=(path[j++]-'0'-3)*height/6;
         Vector3 b=p+V(x,y,0);
         if(!start && Vector3.Distance(a,b)>.0001f){
            var tangent=(b-a).normalized;
            Plane(m,tint,(a+b)*.5f,b-a+tangent*(stroke*.7f),Vector3.Cross(tangent,Z)*stroke);
         }
         start=false;a=b;
      }
   }
 }
 void Tag(Vector3 p,string word,float w,float h){
    Box(bronze,brass,p+Z*.008f,w+.023f,h+.018f,.016f);
    Box(black,seal,p-Z*.002f,w,h,.006f);
    Stamp(word,p-Z*.008f,w*.827f,h*.586f);
    Bolt(p-X*(w*.458f)-Z*.006f,.007f,brass,false);
    Bolt(p+X*(w*.458f)-Z*.006f,.007f,brass,false);
 }
 void Pipe(Vector3 a,Vector3 b,float r,int tint,int mat=paint){
    Tube(mat,tint,a,b,r,-1,10,true);
    var d=(b-a).normalized;
    float l=Min(.061f,Vector3.Distance(a,b)*.146f);
    for(int i=0;i<2;i++){
       var p=(i==0?a:b)+d*(i==0?l:-l);
       Tube(steel,iron,p-d*r*.7f,p+d*r*.7f,r*1.18f,-1,9);
       Tube(bronze,old,p-d*r*.46f,p+d*r*.46f,r*1.29f,-1,8);
    }
 }
 void Valve(Vector3 p,float r,int color,int sides=5){
    Tube(steel,silver,p+Z*.13f,p,r*.255f,-1,8,true);
    for(int i=0;i<sides;i++){
       var d=Radial(X,Y,(float)i/sides);
       Tube(paint,color,p+Z*(r*.24f),p+d*r,r*.083f,r*.067f,6);
    }
    Ring(paint,color,p,r,r*.095f,24,5);
    Bolt(p-Z*.003f,r*.18f,brass,false);
 }
 void Lamp(Vector3 p,float radius,int channel,int tint){
    Tube(black,seal,p+Z*.051f,p,radius*1.49f,radius*1.29f,12,true);
    Ring(bronze,brass,p-Z*.002f,radius*1.1f,radius*.13f,18,5);
    Orb(channel,tint,p-Z*.007f,radius,radius,.78f*radius,12);
 }
 void Caged(Vector3 p,float r){
    Tube(paint,wall,p+Y*.146f,p+Y*.046f,r*.68f,r*1.17f,12,true);
    Tube(bronze,old,p+Y*.066f,p+Y*.043f,r*1.14f,r*1.14f,14,true);
    Orb(bulb,warm,p,r*.83f,r*1.32f,r*.83f,16);
    for(int i=0;i<9;i++){
       var s=Radial(X,Z,(float)i/9);
       Tube(steel,iron,p+s*r+Y*.042f,p+s*r-Y*r,.005f,-1,5);
       Tube(steel,iron,p+s*r-Y*r,p-Y*(r*1.47f),.005f,-1,5);
    }
    Frame(p,90);Ring(steel,iron,Z*(r*.55f),r,.005f,22,5);Frame(Vector3.zero);
 }
 static Vector3 Seat(int n){
    if(n<6)return V((n%2==0?-1:1)*.575f,.454f-.766f*(n/2),2.217f-.024f*(n/2));
    return V((n%2==0?1:-1)*.62f,.291f-1.126f*((n-6)/2),2.131f-.043f*((n-6)/2));
 }
 void Door(int n){
    tubeNo=n;
    Vector3 site=Seat(n);
    float s=Sign(site.x);
    Frame(site);
    // Cast boss with stepped bronze sealing faces and a rubber recess.
    Tube(shade,shadow,Z*.81f,Z*.035f,.369f,.367f,32,true);
    Tube(paint,mint,Z*.726f,Z*.057f,.356f,.334f,32);
    Tube(bronze,old,Z*.082f,Z*.016f,.352f,.347f,40,true);
    Tube(bronze,brass,Z*.024f,-Z*.009f,.341f,.329f,40,true);
    Ring(bronze,brass,-Z*.011f,.322f,.014f,40,6);
    Tube(black,rubber,-Z*.009f,-Z*.027f,.309f,.307f,40,true);
    Grid(bronze,0xb38753,5,40,(u,v)=>Radial(X,Y,v)*(.302f*u)-Z*(.025f+.072f*(1-u*u)),true);
    Ring(steel,iron,-Z*.033f,.298f,.012f,36,5);
    Ring(bronze,old,-Z*.057f,.229f,.015f,36,6);
    for(int j=0;j<12;j++){
        var v=Radial(X,Y,(j+.5f)/12);
        Bolt(v*.325f-Z*.019f,.014f,silver,false);
        if(j%2==0)Tube(bronze,0xb78349,v*.116f-Z*.086f,v*.262f-Z*.044f,.019f,.014f,7);
        if(j%3==0){
           var d=v*.288f;
           Tube(steel,iron,d-Z*.018f,d-Z*.056f,.027f,.025f,8,true);
           Bolt(d-Z*.057f,.018f,brass,false);
        }
    }
    // Four knuckles, strap hinge, grab handle and lock linkage.
    for(int k=-1;k<=1;k+=2){
        Box(steel,iron,V(.302f*s,k*.129f,-.054f),.178f,.067f,.057f);
        Box(bronze,old,V(.303f*s,k*.129f,-.088f),.169f,.052f,.022f);
        Bolt(V(.247f*s,k*.13f,-.099f),.014f,silver,false);
        Box(black,seal,V(.402f*s,k*.139f,.104f),.07f,.091f,.37f);
        Tube(bronze,brass,V(.393f*s,k*.128f-.042f,-.076f),V(.393f*s,k*.128f+.042f,-.076f),.045f,-1,10,true);
    }
    Tube(steel,silver,V(.393f*s,-.194f,-.076f),V(.393f*s,.194f,-.076f),.028f,-1,12,true);
    var grip=V(-.277f*s,0,-.095f);
    for(int j=-1;j<=1;j+=2)
        Tube(bronze,brass,grip+V(0,j*.078f,.056f),grip+V(0,j*.078f,-.047f),.017f,-1,8,true);
    Tube(black,seal,grip+V(0,-.08f,-.042f),grip+V(0,.08f,-.042f),.019f,-1,9,true);
    Tube(steel,iron,-Z*.093f,-Z*.142f,.079f,.064f,16,true);
    Tube(bronze,brass,-Z*.135f,-Z*.205f,.063f,.086f,20,true);
    Disc(black,rubber,-Z*.21f,.081f,30);
    Ring(bronze,brass,-Z*.212f,.078f,.005f,24,5);
    Stamp((n+1).ToString(),-Z*.216f,n==9?.109f:.062f,.092f);
    for(int side=-1;side<=1;side+=2){
       var v=V(.10f*side,.255f,-.068f);
       Lamp(v,.024f,side<0?ready:spent,side<0?0x69fca1:0xff512a);
    }
    // Cream selector faceplate. Its two opposed arrows remain identifiable
    // independently of the colour used for the ready and reload lamps.
    for(int j=-1;j<=1;j+=2){
      var at=V(0,.251f*j,-.066f);
      for(int k=-1;k<=1;k+=2)Plane(selected,0xffda76,at+X*(k*.019f),V(.052f,j*k*.037f,0),V(0,.025f,0));
    }
    var edgePos=V(.454f*s,.233f,.109f);
    Pipe(edgePos-Y*.1f,edgePos+Y*.104f,.022f,copper,bronze);
    Box(steel,iron,edgePos,.088f,.078f,.104f);
    Valve(edgePos-Z*.072f,.047f,n%3==0?red:navy,4);
    Frame(Vector3.zero);
 }
 void MovingParts(int n){
    var site=Seat(n);float s=Sign(site.x);
    var hub=site-Z*.166f;
    Frame(Vector3.zero);
    Ring(black,0x262724,Vector3.zero,.175f,.0165f,38,7);
    Ring(steel,silver,Z*.003f,.164f,.0043f,36,5);
    for(int j=0;j<5;j++){
       var v=Radial(X,Y,j*.2f);
       Tube(bronze,0xcd9858,Z*.02f+v*.039f,v*.173f,.0165f,.011f,7);
    }
    Tube(steel,silver,Y*.172f+Z*.017f,Y*.172f-Z*.055f,.014f,-1,8,true);
    Tube(timber,0x7f471f,Y*.172f-Z*.053f,Y*.172f-Z*.123f,.016f,.02f,10,true);
    Bolt(Y*.172f-Z*.124f,.009f,silver,false);
    wheels[n]=Item("Handwheel "+(n+1),hub,Quaternion.identity);
    Tube(bronze,brass,Z*.041f,-Z*.013f,.027f,-1,9,true);
    Tube(steel,seal,Vector3.zero,-X*(s*.089f),.016f,.011f,8);
    Tube(paint,red,-X*(s*.079f),-X*(s*.16f),.018f,.021f,9,true);
    Bolt(-Z*.014f,.012f,silver,false);
    lockers[n]=Item("Safety catch "+(n+1),site+V(-s*.196f,-.214f,-.092f),Quaternion.identity);
 }

 void Bank(int b){
    bool aft=b!=0;
    int lo=aft?6:0,count=aft?4:6;
    for(int n=lo;n<lo+count;n++)Door(n);
    Tag(V(0,.725f,1.987f),aft?"AFTER":"FORWARD",.473f,.115f);
    Tag(V(0,.615f,1.986f),"TUBES",.336f,.078f);
    for(int s=-1;s<=1;s+=2){
       var col=V(s*1.088f,0,2.436f);
       Pipe(col-Y*1.595f,col+Y*.683f,.041f,copper,bronze);
       Tube(steel,iron,col-Y*1.575f,col-Y*1.496f,.078f,.061f,10,true);
       Pipe(col+Y*.683f,col+Y*.683f+Z*.712f,.044f,mint);
       for(int k=0;k<(aft?2:3);k++){
          float y=aft?.215f-1.12f*k:.4f-.77f*k;
          Vector3 p=col+Y*y;
          Box(steel,iron,p,.16f,.126f,.23f);
          Tube(bronze,brass,p,p-Z*.152f,.055f,-1,10,true);
          Valve(p-Z*.192f,.095f,(s>0 || k%2!=0)?seal:red);
          Hose(bronze,brass,.012f,9,u=>p+V(-s*.45f*u,.15f*Sin(u*PI),-.033f),7);
       }
       if(aft){
          Pipe(V(.335f*s,-.28f,2.42f),V(1.342f*s,-.28f,2.42f),.036f,copper,bronze);
          for(int j=0;j<3;j++){
             var p=V((.415f+.213f*j)*s,-.28f,2.355f);
             Box(paint,mint,p,.125f,.127f,.156f);
             Valve(p-Z*.124f,.073f,j==0?red:seal,5);
          }
       }
       for(int k=0;k<4;k++){
          var p=V((.188f+k*.027f)*s,-.44f,2.66f);
          Pipe(p-Y*1.153f,p+Y*1.356f,.009f,k==0?brass:wall,k==0?bronze:paint);
       }
    }
    // Independent centre column. All numbers are indexed to the same
    // physical doors as the exterior model. Aft view reverses left/right.
    Box(paint,navy,V(0,-.78f,2.152f),.332f,.706f,.25f);
    Box(steel,iron,V(0,-.794f,2.012f),.347f,.651f,.051f);
    Box(black,rubber,V(0,-.795f,1.981f),.317f,.61f,.02f);
    Tag(V(0,-.542f,1.956f),"STATUS",.253f,.052f);
    for(int n=lo;n<lo+count;n++){
       tubeNo=n;float s=Sign(Seat(n).x);
       var p=V(s*.075f,-.67f-(n-lo)/2*(aft?.235f:.132f),1.955f);
       Stamp((n+1).ToString(),p+X*(s*.024f),n==9?.056f:.033f,.054f);
       Lamp(p-X*(s*.029f),.017f,ready,0x69fca1);
       Lamp(p+Y*.033f-X*(s*.029f),.011f,spent,0xf66127);
       Plane(selected,warm,p-Y*.048f,.09f*X,-Y*.011f);
    }
    for(int s=-1;s<=1;s+=2){
       Pipe(V(s*.11f,-1.58f,2.066f),V(s*.11f,-1.08f,2.066f),.021f,iron,steel);
       Bolt(V(s*.131f,-1.065f,1.954f),.012f,brass);
    }
    if(aft){
       // Twin runs of shaft guards and their inspection plates distinguish
       // the stern compartment without a second copy of the whole room.
       for(int s=-1;s<=1;s+=2){
          Tube(paint,navy,V(s*.716f,-1.48f,-.68f),V(s*.716f,-1.48f,2.57f),.205f,-1,18,true);
          for(int i=0;i<5;i++){
             var q=V(s*.716f,-1.48f,.362f+i*.49f);
             Tube(steel,iron,q,q+Z*.043f,.217f,-1,16);
          }
       }
    }
    ends[b]=Flush(aft?"After room • tubes 7–10":"Forward room • tubes 1–6");
 }
 void Hull(){
    // Rounded lining, ribs, tread plate, centre walkway and cable brackets.
    Grid(paint,0xbabeb0,1,38,(u,v)=>V(Sin(v*2*PI)*2.05f,-.686f+1.733f*Cos(v*2*PI),-4.4f+u*7.54f),true);
    Box(paint,0x858f87,V(0,-.37f,3.1f),4.15f,3.33f,.138f);
    Box(paint,mint,V(0,-.37f,-4.41f),4.15f,3.33f,.138f);
    Box(deck,0x45564e,V(0,-1.611f,-.74f),3.953f,.086f,8.717f);
    for(int i=0;i<9;i++){
       float z=-3.91f+i*.807f;
       for(int j=0;j<20;j++){
          float a=(j/19f-.5f)*4.55f;
          var p=V(Sin(a)*1.984f,-.686f+Cos(a)*1.683f,z);
          var q=V(Sin(a+.24f)*1.984f,-.686f+Cos(a+.24f)*1.683f,z);
          Tube(paint,i%2==0?wall:mint,p,q,.056f,-1,6);
       }
       Box(deck,i%2==0?0x58665f:0x536259,V(0,-1.558f,z),1.724f,.043f,.796f);
       for(int s=-1;s<=1;s+=2)Box(steel,silver,V(s*.557f,-1.526f,z),.039f,.026f,.8f);
    }
    for(int s=-1;s<=1;s+=2){
       for(int k=0;k<6;k++){
          float x=s*(.175f+k*.152f);
          float y=.896f-.214f*x*x;
          var p=V(x,y,0);
          float r=k==3?.061f:k==5?.052f:.032f;
          Pipe(p-Z*4.27f,p+Z*3.013f,r,k==2?copper:k==5?navy:wall,k==2?bronze:paint);
          for(int j=0;j<4;j++){
             var q=p+Z*(.31f+.731f*j);
             Tube(steel,iron,q,q+Z*.033f,r+.007f,-1,10);
          }
       }
       for(int k=0;k<5;k++){
          var p=V(s*(1.863f-k*.07f),-.512f+k*.207f,0);
          Pipe(p-Z*4.28f,p+Z*2.97f,.056f,k%3==0?copper:wall,k%3==0?bronze:paint);
       }
       for(int j=0;j<3;j++){
          var p=V(s*(1.267f+.07f*j),-.298f,2.631f);
          Pipe(p-Y*1.28f,p+Y*.84f,.034f,j!=1?brass:wall,j!=1?bronze:paint);
          Tube(steel,iron,p+Y*.84f,p+Y*.84f+Z*.45f,.038f,-1,10,true);
          Tube(steel,iron,p-Y*1.287f,p-Y*1.212f,.061f,.049f,10,true);
          Valve(p+Y*(j*.393f-.273f)-Z*.101f,.093f,j==1?red:navy);
       }
       // Outboard pipe runs anchored to a rib and the side of the box.
       for(int j=0;j<3;j++){
          Vector3 p=V(s*1.537f,.268f-j*.168f,2.635f);
          Tube(steel,iron,p-X*(s*.341f),p+X*(s*.22f),.023f,-1,8);
          Tube(steel,silver,p-Y*.055f,p+Y*.055f,.037f,-1,8,true);
          Hose(j==1?black:bronze,j==1?hose:copper,.015f,10,
             u=>p+V(s*.081f*Sin(u*PI),-(.428f+.057f*j)*Sin(u*PI),-1.19f*u),7);
       }
       for(int j=0;j<2;j++){
          var p=V(1.37f*s,-.556f,2.327f-j*.101f);
          Hose(black,hose,.018f,14,t=>p+V(s*(.244f*Cos(t*PI)+.063f*j),-.59f*Sin(t*PI),-.074f*Sin(t*PI)),7);
          for(int i=-1;i<=1;i+=2){
             var q=p+X*(s*(i*.244f+.063f*j));
             Pipe(q-Y*.04f,q+Y*.068f,.022f,brass,bronze);
             Tube(steel,iron,q+Y*.068f,q+Y*.068f+Z*.486f,.023f,-1,7);
          }
       }
       Frame(V(s*1.785f,-.082f,1.379f),0,s*62);
       Box(paint,mint,Vector3.zero,1.246f,.833f,.247f);
       for(int k=0;k<3;k++){
          float x=(k-1)*.398f;
          var p=V(x,0,-.138f);
          Box(paint,wall,p,.378f,.72f,.039f);
          Box(black,rubber,p-Y*.124f-Z*.031f,.087f,.114f,.029f);
          Tube(bronze,brass,p-Y*.124f-Z*.039f,p-Y*.093f-Z*.08f,.021f,-1,8,true);
          Tube(black,seal,p-Y*.093f-Z*.079f,p-Y*.074f-Z*.097f,.023f,-1,8,true);
          Tag(p+V(0,.033f,-.027f),k==0?"AIR":k==1?"LIGHTS":"VENT",.221f,.043f);
          for(int j=0;j<5;j++)Box(black,seal,p+V(0,.126f+j*.032f,-.024f),.239f,.012f,.009f);
          Bolt(p+V(.146f,.314f,-.022f),.012f,silver);
          Bolt(p-V(.146f,.314f,.022f),.012f,silver);
       }
       Frame(Vector3.zero);
       // Lanyards and insulation bands carry colour across the valve rack.
       var beam=V(1.293f*s,-.499f,2.272f);
       Box(steel,iron,beam,.649f,.093f,.091f);
       for(int j=0;j<6;j++){
          var p=beam+V(s*(j-2.5f)*.1f,0,-.046f);
          Bolt(p,.014f,brass,false);
       }
       Caged(V(s*.971f,.634f,1.646f),.081f);
       Caged(V(s*1.14f,.394f,-1.393f),.074f);
    }
    Caged(V(0,.785f,.74f),.087f);
    Box(paint,wall,V(0,-.38f,-4.24f),1.21f,2.27f,.15f);
    Tube(steel,iron,V(0,-.466f,-4.22f),V(0,-.466f,-4.094f),.512f,-1,32,true);
    Frame(V(0,-.466f,-4.027f),0,180);
    Ring(bronze,brass,Vector3.zero,.478f,.021f,34,5);Valve(Vector3.zero,.214f,seal);
    Frame(Vector3.zero);
    Flush("Pressure hull • pipes and lamps");
 }
 void Racks(){
    for(int s=-1;s<=1;s+=2){
       // Rounded, inert spare shapes on the racks. Ribbons of webbing hang
       // from the berth above. Aisle-side edges carry clipped brass rails.
       for(int j=0;j<2;j++){
          var p=V(s*1.273f,-.749f-j*.497f,0);
          float r=.239f;
          Tube(steel,0x252b29,p-Z*4.235f,p+Z*1.105f,r,-1,24,true);
          Tube(bronze,0xbe834a,p+Z*1.103f,p+Z*1.352f,r+.002f,-1,24);
          Grid(bronze,0xb3783d,9,24,(u,v)=>p+Z*(1.351f+.192f*Sin(u*PI*.5f))+Radial(X,Y,v)*(r*Cos(PI*.5f*u)),true);
          for(int k=0;k<4;k++){
             var a=p+Z*(1.079f-.665f*k);
             Tube(steel,k==0?brass:iron,a,a+Z*.043f,r+.007f,-1,20);
             Box(steel,silver,a-Y*.249f,.591f,.055f,.061f);
             Bolt(a+V(-s*.26f,-.151f,-.03f),.018f,brass,false);
          }
       }
       for(int i=0;i<3;i++){
          var p=V(s*1.318f,-.229f+i*.468f,-1.531f);
          Box(timber,0x667458,p,.738f,.098f,4.771f);
          Tube(paint,wall,p-X*(s*.39f)-Z*2.381f,p-X*(s*.39f)+Z*2.418f,.024f,-1,10,true);
          for(int j=0;j<9;j++){
             float z=-1.83f+j*.512f;
             var q=p+V(-s*.363f,.043f,z);
             Tube(timber,wall,q,q+V(.004f*s,.415f,.033f),.012f,-1,6);
             Tube(steel,iron,q,q-Z*.021f,.022f,-1,8,true);
          }
          var r=p+Z*2.409f;
          Tube(paint,wall,r-X*.39f,r+X*.39f,.023f,-1,10,true);
          for(int j=0;j<3;j++){
             Vector3 a=r+X*(s*(j-1)*.204f);
             Grid(timber,0x9b9f7c,4,4,(u,v)=>a+V((u-.5f)*.211f,-.048f-.08f*v-.027f*Sin(u*PI),.025f+.014f*Sin(PI*v)),false);
          }
       }
       Pipe(V(.921f*s,-1.57f,.867f),V(.921f*s,.704f,.867f),.026f,wall);
    }
    Flush("Canvas berths and stowage");
 }

 void Gauge(Vector3 p,float r,int type){
    Tube(black,seal,p+Z*.134f,p+Z*.008f,r*1.18f,r*1.11f,24,true);
    Tube(bronze,brass,p+Z*.021f,p,r*1.15f,r*1.082f,32,true);
    Ring(bronze,old,p,r*1.059f,r*.044f,28,6);
    Ring(steel,silver,p-Z*.004f,r,r*.025f,30,5);
    for(int i=0;i<4;i++)Bolt(p+Radial(X,Y,(i+.5f)*.25f)*(r*1.1f)-Z*.004f,r*.037f,iron,false);
    if(type<3)Disc(dial,white,p-Z*.004f,r,40,type==0?6:type==1?7:3);
    else{
      Disc(black,0x172528,p-Z*.004f,r,40);
      for(int j=-12;j<=12;j++){
         Vector3 d=Radial(X,Y,.25f-j/44f);
         float w=j%4==0?.029f:.016f;
         float h=j%4==0?.203f:.112f;
         Plane(pointer,Abs(j)>8?0xff8960:warm,p-Z*.009f+d*((.908f-.5f*h)*r),d*(r*h),Vector3.Cross(d,Z)*(r*w));
      }
      Stamp("TRIM",p-Y*(r*.392f)-Z*.011f,r*.814f,r*.226f);
      Stamp("0",p+Y*(r*.566f)-Z*.011f,r*.097f,r*.146f);
      for(int s=-1;s<=1;s+=2)Stamp("20",p+X*(r*.645f*s)+Y*(r*.154f)-Z*.011f,r*.218f,r*.13f);
    }
    Grid(lens,0x9dced1,3,24,(u,v)=>p+Radial(X,Y,v)*(r*.983f*u)-Z*(.022f+.006f*(1-u*u)),true);
 }
 void Instruments(){
    Frame(Vector3.zero);
    Box(steel,seal,V(0,.074f,2.222f),.339f,1.066f,.216f);
    Box(paint,mint,V(0,.074f,2.098f),.331f,1.038f,.046f);
    for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2)
       Bolt(V(.142f*j,.073f+.471f*i,2.063f),.012f,brass);
    Vector3[] centres={V(0,.078f,1.967f),V(-1.231f,.159f,1.947f),V(1.231f,.159f,1.947f),V(0,.39f,1.967f)};
    for(int i=0;i<4;i++){
       var p=centres[i];float r=i==0||i==3?.126f:.106f;
       if(i==1 || i==2)Pipe(p+Z*.099f,p+Z*.613f,.078f,navy);
       Gauge(p,r,i);
    }
    Tag(V(0,-.141f,2.037f),"IMPULSE",.267f,.065f);
    for(int s=-1;s<=1;s+=2){
       var p=V(s*.099f,-.268f,2.033f);
       Tube(steel,iron,p+Z*.055f,p,.052f,.048f,13,true);
       Tube(black,seal,p,p-Z*.047f,.033f,-1,12,true);
       Bolt(p-Z*.047f,.015f,brass);
    }
    // A common red annunciator also registers a shot on the far bank.
    Lamp(V(0,-.283f,2.011f),.037f,fired,0xff542f);
    Flush("Repeater gauges • independent trim indicator");
    for(int i=0;i<4;i++){
       float r=i==0||i==3?.126f:.106f;
       int tint=i==1||i==2?rubber:warm;
       Tube(i==1||i==2?black:pointer,tint,-Y*(r*.19f),Y*(r*.839f),r*.037f,r*.009f,6,true);
       Disc(bronze,brass,-Z*.004f,r*.091f,12);
       Bolt(-Z*.004f,r*.049f,iron,false);
       meters[i]=Item("Pointer "+i,centres[i]-Z*.014f,Quaternion.identity);
    }
 }
 void Stock(){
    var atlas=Resources.Load<Texture2D>("EngineWatch");
    var shader=Resources.Load<Shader>("Shaders/TubeRoom");
    if(!atlas||!shader)throw new InvalidOperationException("Missing submarine instrument material");
    for(int i=0;i<2;i++){
       tri[i]=new List<int>();
       var m=stock[i]=new Material(shader){name=i==0?"Bronze and enamel":"Instrument crystal",mainTexture=atlas};
       if(i==1){
          m.SetFloat("_Glass",1);m.SetFloat("_DepthWrite",0);m.renderQueue=3022;
          m.SetInt("_Src",5);m.SetInt("_Dst",10);
       }
    }
 }
 public TubeRoom(){
    root=new GameObject("Submarine • torpedo room"){layer=Layer};
    root.SetActive(false);
    Stock();Hull();Racks();Bank(0);Bank(1);Instruments();
    for(int i=0;i<10;i++)MovingParts(i);
    Configure(false);
    pos.TrimExcess();colors.TrimExcess();uv.TrimExcess();seams.TrimExcess();finish.TrimExcess();
    foreach(var t in tri)t.TrimExcess();
 }
 void Configure(bool aft){
    int bank=aft?1:0;
    if(bank==end)return;
    end=bank;
    ends[0].gameObject.SetActive(!aft);
    ends[1].gameObject.SetActive(aft);
    for(int j=0;j<10;j++){
       bool visible=(j>=6)==aft;
       wheels[j].gameObject.SetActive(visible);
       lockers[j].gameObject.SetActive(visible);
    }
 }
 // The brief telltale and recovery motions are illustrative. The inboard
 // doors remain seated during the shot. No real firing sequence is modelled.
 public void Animate(float time,NavalDrive drive,int readyMask,int selectedTube,float[] tubeTimes,bool night){
    if(released || drive==null || !root)return;
    int choice=Clamp(selectedTube,0,9);
    Configure(choice>=6);
    float phase=Repeat(time,900);
    float flash=0;
    for(int n=0;n<10;n++){
       bool loaded=(readyMask&(1<<n))!=0;
       float seconds=tubeTimes!=null && n<tubeTimes.Length ? Clamp(tubeTimes[n],0,96):0;
       float reload=loaded?0:Clamp01(seconds/96);
       float discharge=loaded?0:SmoothStep(0,1,InverseLerp(94.9f,95.83f,seconds));
       if(discharge>flash)flash=discharge;
       float selected=n==choice?1:0;
       float pulse=1+.048f*Sin(phase*5);
       lamps[n]=new Vector4(loaded?1:0,loaded?0:.83f+.17f*Cos(phase*4),selected*pulse,discharge);
       if((n>=6)!=(end==1))continue;
       float swing=Sin(PI*Clamp01(reload));
       float latch=(n%2==0?1:-1)*(9+31*selected+13*swing+14*discharge);
       lockers[n].localRotation=Quaternion.AngleAxis(latch,Z);
       float action=SmoothStep(0,1,Clamp01(reload))*720;
       wheels[n].localRotation=Quaternion.AngleAxis(n*59+action+discharge*8,Z);
    }
    meters[0].localRotation=Quaternion.AngleAxis(140-280*Clamp01(drive.depth/120),Z);
    meters[1].localRotation=Quaternion.AngleAxis(140-280*Clamp01(drive.battery),Z);
    meters[2].localRotation=Quaternion.AngleAxis(140-280*Clamp01(drive.water),Z);
    meters[3].localRotation=Quaternion.AngleAxis(-Clamp(drive.pitch,-30,30)*360/110,Z);
    float power=Lerp(.47f,1,drive.health)*(1+.007f*Sin(phase*17)+.004f*Cos(phase*29)-.09f*flash);
    var mat=root.transform.worldToLocalMatrix;
    var light=new Vector4(night?1:0,power,flash,Clamp01(drive.water));
    var key=Seat(choice);
    var tint=new Vector4(key.x,key.y,key.z,lamps[choice].x);
    for(int i=0;i<2;i++){
       stock[i].SetMatrix(toRoomID,mat);
       stock[i].SetVector(lightID,light);
       stock[i].SetVector(tintID,tint);
       stock[i].SetVectorArray(flagID,lamps);
    }
 }
 public void Dispose(){
    if(released)return;
    released=true;
    if(root)UnityEngine.Object.Destroy(root);
    foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
    foreach(var m in stock)if(m)UnityEngine.Object.Destroy(m);
    meshes.Clear();
 }
}
