using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Bridge station. Metres relative to the camera, +Z toward the bow.
// The 2013 Kure full-size reconstruction informs the girders, overhead dials,
// voice pipes and azimuth repeater. Helm and order repeaters are gathered
// at one position so a single player can perform several historical roles.
// https://yamato-museum.com/note/post_14/
// https://yanesan.livedoor.blog/archives/52031621.html
// Dials and material plates are original artwork, see work/air-navy-panel.py.
public sealed class NavyBridge {
 public readonly GameObject root;
 const int paint=0, bronze=1, black=2, timber=3, dial=4, pane=5, lens=6, deck=7, lume=8;
 const int wall=0xd6d1bb, edge=0xf1ecd9, shadow=0x797961, seal=0x262e31, iron=0x495455,
    grey=0x647171, gold=0xe2ac58, old=0x916335, silver=0xb6b6a8, rubber=0x151b1b, white=0xfff4c3,red=0xe74932;
 static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int hex)=>new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
 readonly Material[] stock=new Material[9];
 static readonly Texture2D[] maps=new Texture2D[2];
 int country=-1;
 Transform rose,helm,speed,rudder,rudderOrder,hour,minute,second;
 readonly Transform[] rpm=new Transform[2],order=new Transform[2],reply=new Transform[2],names=new Transform[20];
 // Sign selects the atlas, magnitude is the one-based nameplate on that
 // sheet. Fleet 0..9, Mission.hullId 10..28, historical ships 29..35.
 static readonly int[] plaque={
     1,2,3,4,5,6,7,8,9,10,
     -1,-2,-3,-4,-5,-6,-7,-8,-9,-10,-11,-12,
     11,12,13,-13,-14,14,15,
     -15,16,17,-16,-17,-18,-19
 };
 readonly List<Vector3> pos=new List<Vector3>(32768);
 readonly List<Vector2> uv=new List<Vector2>(32768);
 readonly List<Color> colors=new List<Color>(32768);
 readonly List<Vector2Int> seams=new List<Vector2Int>();
 readonly List<int>[] tri=new List<int>[9];
 Quaternion basis=Quaternion.identity;
 Vector3 anchor;
 void Frame(Vector3 origin,float pitch=0,float yaw=0,float bank=0){
    anchor=origin;basis=Quaternion.Euler(pitch,yaw,bank);
 }
 static Texture2D Atlas(int nation){
    if(maps[nation])return maps[nation];
    string name=nation==0?"NavyPanel":"NavyPanel_US";
    var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
    if(!tex.LoadImage(Cargo.Bytes(Path.Combine(Application.streamingAssetsPath,name+".png")),true))
       throw new InvalidDataException(name);
    tex.name=name;tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=8;tex.filterMode=FilterMode.Trilinear;
    return maps[nation]=tex;
 }
 void Finishings(int nation){
    if(country==nation)return;
    var texture=Atlas(nation);country=nation;
    for(int j=0;j<stock.Length;j++){
      var m=stock[j];
      if(j!=pane&&j!=lens&&j!=lume)m.mainTexture=texture;
      if(j==paint||j==bronze||j==timber||j==deck){
        m.SetTexture("_Relief",texture);m.SetFloat("_ReliefK",j==deck?.0034f:j==timber?.0019f:.00052f);
      }
    }
    stock[paint].SetColor("_Tint",nation==0?Color.white:new Color(.58f,.702f,.831f));
 }
 static Vector2 UV(int tile,float u,float v){
   // Four pixel inset keeps the neighbouring sheet cells out of lower mips.
   return new Vector2(((tile&3)+.008f+.984f*u)*.25f,1-((tile>>2)+.992f-.984f*v)*.25f);
 }
 void Grid(int material,int color,int n,int m,Func<float,float,Vector3> fn,bool wrap=false,int cell=-1,
     Func<float,float,Vector2> art=null,float opacity=1){
   int tile=cell>=0?cell:material==bronze?13:material==timber?14:material==deck?15:12;
   Color col=C(color);col.a=opacity;
   var faces=tri[material];
   for(int j=0;j<=n;j++){
      float u=j/(float)n;
      if(wrap)seams.Add(new Vector2Int(pos.Count,pos.Count+m));
      for(int i=0;i<=m;i++){
        float v=i/(float)m;
        pos.Add(anchor+basis*fn(u,v));colors.Add(col);
        var st=art==null?new Vector2(u,v):art(u,v);
        uv.Add(material==pane?st:UV(tile,st.x,st.y));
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
    mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);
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
    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=obj.AddComponent<MeshRenderer>();r.sharedMaterials=mats.ToArray();
    r.shadowCastingMode=ShadowCastingMode.Off;
    pos.Clear();colors.Clear();uv.Clear();seams.Clear();return t;
 }
 Transform Mobile(string title,Vector3 origin,Quaternion orientation){
    var t=Flush(title);t.localPosition=origin;t.localRotation=orientation;return t;
 }
 void Label(Vector3 at,float w,int id){
    float h=w*.188f;
    Box(bronze,old,at+Z*.004f,w+.009f,h+.009f,.007f);
    Grid(dial,0xffffff,1,1,(u,v)=>at+V((u-.5f)*w,(v-.5f)*h,-.001f),false,8+id/6,
           (u,v)=>new Vector2(u,(((5-id%6)+.046f+v*.908f)/6f-.008f)/.984f));
    Bolt(at-X*w*.448f-Z*.002f,w*.016f,silver);Bolt(at+X*w*.448f-Z*.002f,w*.016f,silver);
 }
 // Recessed dials with glazed faces, individual screws and hand spindles.
 void Case(float r,int art,bool brass){
    int body=brass?bronze:paint;
    Tube(body,brass?old:iron,Z*.131f,Z*.016f,r*1.12f,r*1.148f,54,true);
    Tube(bronze,brass?gold:grey,Z*.021f,Z*.001f,r*1.174f,r*1.139f,54);
    Disc(bronze,brass?gold:grey,Vector3.zero,r*1.14f,64);
    Ring(bronze,brass?0xfdd991:silver,-Z*.001f,r*1.138f,.003f,64);
    Ring(black,rubber,-Z*.003f,r*.998f,.0055f,64);
    Disc(dial,0xffffff,-Z*.004f,r,72,art);
    Disc(lens,0x85a4a7,-Z*.023f,r*.98f,52,-1,.051f);
    Grid(lens,0xfeffff,1,24,(u,v)=>Radial(X,Y,.093f+.312f*v)*(r*(.934f+.013f*u))-Z*.0234f,false,12,null,.21f);
    for(int j=0;j<8;j++)Bolt(Radial(X,Y,(j+.5f)/8)*r*1.065f-Z*.001f,.0043f,silver);
    Ring(bronze,brass?gold:iron,-Z*.013f,r*1.017f,.0043f,56);
 }
 Transform Needle(Transform joint,string label,float length,float w,int color,float depth,bool dark=false){
   Frame(Vector3.zero);
   Vector3 origin=-Z*depth;
   Grid(dark?black:lume,color,2,1,(u,v)=>origin+V((2*v-1)*w*(1-u*.91f),length*(1.25f*u-.25f),0));
   Grid(dark?black:lume,color,2,1,(u,v)=>origin+V((2*v-1)*w*1.36f*(1-u),length*(.24f*u+.76f),-.0006f));
   Orb(bronze,old,origin,w*1.82f,w*1.82f,.0038f,12);
   Bolt(origin-Z*.0038f,w*.87f,silver,false);
   return Flush(label,joint);
 }
 Transform Pivot(string name){
    var t=new GameObject(name).transform;t.SetParent(root.transform,false);
    t.localPosition=anchor;t.localRotation=basis;return t;
 }
 void Repeaters(){
   for(int j=0;j<5;j++){
     int art=new[]{4,1,3,2,5}[j];float x=(j-2)*.376f;
     var center=V(x,.536f,1.242f);float r=art==3?.106f:.118f;
     Frame(center,-16);
     Box(paint,iron,V(0,0,.119f),.218f,.207f,.041f);
     Case(r,art,art==3||art<3);
     var origin=Pivot("Repeaters · "+art);
     Frame(center);
     Hose(black,rubber,.0088f,21,u=>V(.152f*Sin(PI*u),-.09f-.079f*Sin(PI*u*1.65f)+.101f*u,.097f));
     Tube(bronze,silver,V(.146f,-.034f,.095f),V(.146f,-.001f,.095f),.011f);
     Flush("Cast case "+art);
     if(art==3){
       hour=Needle(origin,"Hours",.058f,.0065f,rubber,.009f,true);
       minute=Needle(origin,"Minutes",.087f,.0052f,rubber,.014f,true);
       second=Needle(origin,"Seconds",.09f,.00175f,red,.019f);
     }else if(art==2){
       rudderOrder=Needle(origin,"Ordered rudder",.103f,.0067f,red,.009f);
       rudder=Needle(origin,"Actual rudder",.093f,.0057f,white,.015f);
     }else if(art==1)speed=Needle(origin,"Log",.098f,.0055f,white,.011f);
     else rpm[art-4]=Needle(origin,"Shaft revolutions",.096f,.0054f,white,.011f);
   }
 }
 void Telegraph(int index){
    int s=index==0?-1:1;
    Vector3 c=V(.503f*s,-.469f,.866f);
    Frame(Vector3.zero);
    var foot=c+V(0,-.112f,.063f);
    Tube(paint,iron,foot,V(foot.x,-1.42f,foot.z),.076f,.109f,26);
    Tube(bronze,old,foot-Y*.104f,foot-Y*.131f,.083f,.084f,24,true);
    Tube(bronze,old,V(foot.x,-1.408f,foot.z),V(foot.x,-1.465f,foot.z),.123f,.16f,24,true);
    Hose(black,rubber,.012f,21,u=>foot+V(.052f*s,-.46f*u,.097f+.078f*Sin(PI*u)));
    Frame(c,21,s*24);
    Case(.124f,6+index,true);
    var basePlate=Pivot(index==0?"Port engine":"Starboard engine");
    for(int j=0;j<9;j++){
       float a=(j-4)*PI/6;
       var v=V(Sin(a),Cos(a),0);
       Tube(black,seal,v*.143f-Z*.01f,v*.149f-Z*.01f,.0031f,-1,6);
    }
    Flush("Engine order transmitter");
    reply[index]=Needle(basePlate,"Engine response",.106f,.0044f,red,.012f);
    Frame(Vector3.zero);
    Tube(bronze,old,-Z*.024f,-Z*.044f,.026f,.023f,28,true);
    Ring(bronze,gold,-Z*.044f,.019f,.003f,24);
    Bolt(-Z*.045f,.012f,old);
    foreach(int side in new[]{-1,1}){
       Tube(bronze,old,V(side*.013f,.011f,-.036f),V(side*.009f,.154f,-.036f),.0054f,.0036f);
       Tube(bronze,gold,V(side*.013f,.011f,-.039f),V(side*.009f,.154f,-.039f),.00245f,.0019f);
    }
    Tube(bronze,gold,V(0,.142f,-.035f),V(0,.167f,-.035f),.013f,.014f,18,true);
    Tube(bronze,gold,V(0,.156f,-.027f),V(0,.156f,-.067f),.011f,.009f,18,true);
    Grid(black,seal,18,18,(u,t)=>V(0,.156f,-.058f-u*.084f)+Radial(X,Y,t)*(.012f+.0048f*Sin(u*PI)+.00097f*Cos(38*u)),true);
    Orb(black,rubber,V(0,.156f,-.139f),.013f,.013f,.01f);
    Tube(bronze,gold,V(0,.156f,-.14f),V(0,.156f,-.148f),.011f,.008f,16,true);
    Grid(black,rubber,1,1,(u,v)=>V((v-.5f)*.014f*u,.115f+.023f*u,-.044f));
    order[index]=Flush("Bell handle",basePlate);
 }
 void Compass(){
    var c=V(0,-.488f,.718f);
    Frame(Vector3.zero);
    Tube(paint,iron,V(0,-.552f,.768f),V(0,-1.456f,.768f),.145f,.173f,46,true);
    Tube(bronze,old,V(0,-.65f,.768f),V(0,-.699f,.768f),.152f,.157f,46);
    Frame(c,55);
    Case(.132f,0,true);
    var basePlate=Pivot("Azimuth repeater");
    // A fixed red lubber line is read against the moving card.
    Grid(lume,red,1,1,(u,v)=>V((v-.5f)*.015f*u,.108f+.033f*u,-.019f));
    Ring(bronze,old,-Z*.026f,.152f,.004f,68);
    for(int i=0;i<72;i++){
       var v=Radial(X,Y,i/72f);
       Tube(black,seal,v*.134f-Z*.007f,v*(i%6==0?.144f:.139f)-Z*.007f,.00089f,-1,4);
    }
    for(int i=0;i<3;i++){
       var foot=Radial(X,Y,(i+.25f)/3)*.133f;
       Tube(bronze,seal,foot-Z*.016f,-Z*.108f,.0021f,.0016f,7);
       Orb(bronze,gold,foot-Z*.016f,.006f,.006f,.006f,8);
    }
    Orb(bronze,gold,-Z*.108f,.007f,.007f,.006f);
    Flush("Binnacle · gimbal and sight");
    Frame(Vector3.zero);
    Disc(dial,0xffffff,-Z*.006f,.1319f,96,0);
    rose=Flush("Gyro compass card",basePlate);
    // Compact auxiliary steering handwheel, visible below the normal sightline.
    Frame(V(0,-.716f,.484f),12);
    var wheel=Pivot("Steering pedestal");
    Tube(paint,grey,Z*.04f,Z*.266f,.062f,.081f,26,true);
    Flush("Steering motor");
    Frame(Vector3.zero);
    Ring(timber,0x95522e,Vector3.zero,.188f,.017f,72,12);
    Ring(bronze,gold,-Z*.016f,.188f,.0026f,72);
    Tube(bronze,old,Z*.05f,-Z*.014f,.059f,.048f,32,true);
    Ring(bronze,gold,-Z*.014f,.04f,.004f,32);
    Bolt(-Z*.017f,.02f,silver);
    for(int j=0;j<8;j++){
       var v=Radial(X,Y,j/8f);
       Tube(bronze,gold,.047f*v,.182f*v,.014f,.0085f);
       Tube(bronze,old,.168f*v,.209f*v,.017f,.016f,14,true);
       Tube(timber,j==2?0xf5de9f:0x854424,.21f*v,.251f*v,.010f,.014f);
       Orb(timber,j==2?0xf5de9f:0x854424,.252f*v,.014f,.014f,.015f);
    }
    helm=Flush("Rudder wheel",wheel);
 }
 // Rolled steel casements with turned dogs, bedding, sills and riveted seams.
 void Window(float width){
    const float low=-.714f,high=.39f;
    float half=width*.5f,y=(low+high)*.5f,h=high-low;
    Plane(pane,0xffffff,V(0,y,.014f),X*width,Y*h);
    Box(paint,wall,V(0,.668f,.042f),width,.56f,.093f);
    Box(paint,wall,V(0,-1.09f,.046f),width,.752f,.101f);
    Box(paint,edge,V(0,high,-.016f),width,.035f,.098f);
    Box(paint,edge,V(0,low-.032f,-.041f),width,.061f,.188f);
    Box(timber,0x784e31,V(0,low-.032f,-.135f),width,.042f,.013f);
    foreach(int s in new[]{-1,1}){
       float x=s*(half-.013f);
       Box(paint,wall,V(x,y,0),.031f,h,.084f);
       Box(black,seal,V(x-.018f*s,y,.002f),.008f,h,.02f);
       Box(paint,edge,V(x,y,-.046f),.032f,h,.014f);
       Box(black,seal,V(0,s<0?low+.005f:high-.018f,.001f),width,.011f,.012f);
       for(int k=0;k<3;k++){
          var q=V(x,y+.378f*(k-1),-.057f);
          Tube(black,iron,q,q-Z*.019f,.013f,-1,11,true);
          Tube(paint,edge,q-Z*.015f,q-Z*.023f-s*.036f*X,.009f,.0072f,8);
          Orb(paint,edge,q-Z*.023f-s*.036f*X,.011f,.011f,.011f,8);
       }
       for(int k=0;k<8;k++){
          float x0=(k-3.5f)*width/8;
          Bolt(V(x0,s<0?low-.069f:.421f,-.004f),.005f,shadow,false);
       }
    }
    Box(paint,edge,V(0,low+.006f,-.007f),.086f,.021f,.024f);
    Bolt(V(0,low+.009f,-.019f),.006f,silver);
    // Each window has a parked wiper and its spindle linkage.
    Tube(paint,iron,V(half*.66f,high-.004f,-.013f),V(half*.66f,high-.004f,.055f),.013f,-1,9,true);
    Tube(black,iron,V(half*.66f,high-.004f,.055f),V(half*.856f,high-.424f,.049f),.0058f);
    Box(black,seal,V(half*.855f,-.125f,.035f),.014f,.82f,.011f);
 }
 void Shell(){
    Frame(V(0,0,1.39f));Window(1.092f);
    for(int s=-1;s<=1;s+=2){
       Frame(V(.959f*s,0,1.39f));Window(.826f);
       Frame(V(1.771f*s,0,1.138f),0,s*32.28f);Window(.945f);
       // The original island and conning tower form the after bulkhead.
       // All 36 hulls leave the forward half clear, even the SS lookout.
       Frame(V(2.171f*s,0,.445f),0,90*s);Window(.89f);
       Frame(Vector3.zero);
       Box(paint,wall,V(2.148f*s,-.262f,.044f),.121f,2.375f,.085f);
       Box(paint,edge,V(2.083f*s,-.267f,.044f),.028f,2.338f,.078f);
       Tube(bronze,old,V(2.032f*s,-.894f,.048f),V(2.032f*s,.204f,.048f),.017f,-1,12,true);
       foreach(float level in new[]{-.87f,.187f})
         Tube(bronze,old,V(2.032f*s,level,.048f),V(2.124f*s,level,.048f),.016f);
       Box(paint,edge,V(1.379f*s,.014f,1.38f),.058f,1.85f,.074f);
       Box(paint,edge,V(2.17f*s,.018f,.89f),.085f,1.851f,.091f);
       foreach(float q in new[]{.56f,1.37f}){
         float x=q*s;
         // Knees curve up into the deckhead. Circular lightening openings
         // are backed by a dark recessed liner with rolled inner edges.
         Grid(paint,wall,26,1,(u,v)=>V(x,Lerp(.432f+.374f*Sqrt(u),.9f,v),1.37f-u*1.35f));
         Hose(paint,edge,.023f,24,u=>V(x,.432f+.374f*Sqrt(u),1.37f-u*1.35f));
         Frame(V(x,.623f,1.28f),0,s*90);
         for(int i=0;i<5;i++){
           float h=.045f+.023f*i;
           var b=V(s*(.087f+.218f*i),h,-.003f);
           Disc(black,0x414846,b,.036f,24);Ring(paint,shadow,b-Z*.001f,.035f,.003f,22,5);
         }
         Frame(Vector3.zero);
       }
       for(int i=0;i<2;i++){
          var pos=V(s*(1.019f+.176f*i),-.303f-.107f*i,1.122f);
          SpeakingTube(pos,s,20+i+2*(s>0?1:0));
       }
       // Caged work light high on each return, outside the aiming area.
       Frame(V(1.226f*s,.524f,1.316f));
       Box(paint,iron,Z*.036f,.201f,.21f,.086f);
       Tube(bronze,old,Z*.016f,-Z*.033f,.09f,.068f,24);
       Orb(lume,0xffdfa1,-Z*.044f,.052f,.041f,.038f,20);
       for(int i=-2;i<=2;i++)Tube(bronze,iron,V(i*.019f,-.064f,-.078f),V(i*.019f,.064f,-.078f),.0027f);
       Ring(bronze,grey,-Z*.079f,.059f,.006f,36);
       Hose(black,rubber,.009f,21,u=>V(-s*.19f*u,.04f-.093f*Sin(u*PI),.03f));
       Binoculars(s);
    }
    Frame(Vector3.zero);
    Box(paint,wall,V(0,.918f,.738f),4.38f,.066f,1.476f);
    Box(paint,edge,V(0,.382f,1.365f),2.75f,.027f,.088f);
    Box(paint,wall,V(0,.37f,1.339f),.31f,.104f,.068f);
    for(int i=0;i<3;i++)Box(paint,wall,V(0,.845f,1.312f-.637f*i),4.38f,.084f,.051f);
    for(int i=0;i<5;i++)for(int j=0;j<2;j++)
       Plane(deck,0x694333,V((i-2)*.871f,-1.46f,1.062f-.708f*j),X*.871f,Z*.708f);
    Flush("Bridge enclosure • dogs, frames and deckhead");
    for(int i=0;i<names.Length;i++){
       Frame(V(0,.365f,1.299f));Label(Vector3.zero,.268f,i);names[i]=Flush("Station plaque "+i);
       names[i].gameObject.SetActive(i==0);
    }
 }
 void SpeakingTube(Vector3 mouth,int s,int id){
    Frame(Vector3.zero);
    var knee=mouth+V(.047f*s,-.207f,.162f);
    Tube(paint,wall,knee,V(knee.x,-1.45f,knee.z),.031f,-1,17);
    foreach(float q in new[]{.114f,.518f}){
       Tube(bronze,old,knee-Y*q,knee-Y*(q+.025f),.035f,-1,14);
       Tube(paint,wall,knee-Y*(q+.013f),knee-Y*(q+.013f)+Z*.13f,.014f);
    }
    Hose(bronze,old,.031f,15,u=>Vector3.Lerp(knee,mouth,u)+V(0,.044f*Sin(u*PI),.025f*Sin(u*PI)),16);
    Frame(mouth,31,s*21);
    Tube(bronze,old,Z*.095f,Z*.034f,.034f,.043f,32);
    Tube(bronze,gold,Z*.035f,-Z*.012f,.043f,.067f,32);
    Ring(bronze,old,Z*.036f,.043f,.0033f,32);
    Disc(black,0x1a1510,-Z*.012f,.067f);
    Ring(bronze,gold,-Z*.014f,.064f,.0046f,42);
    Ring(bronze,old,-Z*.016f,.051f,.0027f,38);
    for(int j=-6;j<=6;j++){
       float d=j*.0077f,h=Sqrt(.051f*.051f-d*d);
       Tube(bronze,old,V(-h,d,-.015f),V(h,d,-.015f),.00108f,-1,4);
    }
    Label(V(0,-.103f,.068f),.118f,id);
 }
 void Binoculars(int s){
    var at=V(s*1.574f,-.113f,.798f);
    Frame(at,0,s*33);
    Tube(paint,iron,-Y*.102f,-Y*1.322f,.059f,.101f,22);
    Tube(bronze,grey,-Y*.084f,-Y*.133f,.111f,.105f,22,true);
    Tube(paint,grey,-Y*.061f,-Y*.098f,.045f,-1,12);
    Box(paint,iron,V(0,-.04f,0),.33f,.108f,.099f);
    Tube(paint,iron,-X*.236f,X*.236f,.026f,-1,15,true);
    foreach(int i in new[]{-1,1}){
       var axis=i*X*.091f;
       Tube(paint,iron,axis-Z*.117f,axis+Z*.196f,.075f,.086f,24,true);
       Tube(bronze,grey,axis+Z*.196f,axis+Z*.227f,.094f,-1,22,true);
       Tube(black,seal,axis-Z*.117f,axis-Z*.166f,.045f,.036f,20);
       Ring(black,rubber,axis-Z*.17f,.033f,.008f,24);
       Disc(bronze,0x29515d,axis-Z*.162f,.029f,26);
       Orb(lens,0x7ec4d1,axis-Z*.166f,.022f,.022f,.011f);
       for(int j=0;j<3;j++)Ring(black,rubber,axis-Z*(.123f+.009f*j),.043f,.0027f,21);
    }
    Ring(bronze,old,-Z*.035f,.037f,.013f,18);
 }
 public NavyBridge(){
    root=new GameObject("Pilothouse interior");root.SetActive(false);
    string[] finish={"Ship enamel","Patinated brass","Bakelite","Oiled teak","Etched scales","Bridge plate glass","Crystal","Deck grating","Ivory pointers"};
    for(int i=0;i<stock.Length;i++){
       tri[i]=new List<int>();
       var m=stock[i]=Hangar.ShaderMat(i==pane||i==lens?"Glazing":"Armor");
       m.name=finish[i];m.SetFloat("_Cull",0);m.SetColor("_Tint",Color.white);
       m.SetFloat("_Metal",i==bronze?.72f:i==paint?.16f:.025f);
       m.SetFloat("_Gloss",i==bronze?.69f:i==paint?.37f:i==black?.38f:.24f);
       m.SetFloat("_Unlit",i==lume?.78f:i==dial?.58f:.048f);
       if(i==pane){m.SetFloat("_Glass",1);m.renderQueue=3006;}
       if(i==lens)m.renderQueue=3021;
    }
    Finishings(0);
    Shell();Repeaters();Compass();Telegraph(0);Telegraph(1);
    pos.TrimExcess();colors.TrimExcess();uv.TrimExcess();seams.TrimExcess();
    foreach(var t in tri)t.TrimExcess();
    Animate(0,0,0,0,0,0,0,0,0);
 }
 public void Place(Transform hull,Vector3 eye,int hullIndex){
    int id=hullIndex>=0&&hullIndex<plaque.Length?plaque[hullIndex]:-20;
    int nation=id>0?0:1;
    Finishings(nation);
    var tr=root.transform;
    if(tr.parent!=hull)tr.SetParent(hull,false);
    tr.localPosition=eye;tr.localRotation=Quaternion.identity;tr.localScale=Vector3.one;
    int tag=Abs(id)-1;
    for(int i=0;i<names.Length;i++)if(names[i].gameObject.activeSelf!=(i==tag))names[i].gameObject.SetActive(i==tag);
 }
 // Clockwise on a rear-facing instrument is -Z in bridge space. The compass
 // card itself counter-rotates, bringing the current course to the fixed mark.
 static void Point(Transform t,float degrees){t.localRotation=Quaternion.AngleAxis(-degrees,Z);}
 public void Animate(float seconds,float headingDeg,float knots,float rudderDeg,float targetRudderDeg,
                     float portOrder,float starboardOrder,float portRPM,float starboardRPM){
    Point(rose,-headingDeg);
    Point(speed,Clamp(knots,-10,40)*6-90);
    Point(rudder,Clamp(rudderDeg,-35,35)*3.4f);
    Point(rudderOrder,Clamp(targetRudderDeg,-35,35)*3.4f);
    Point(helm,Clamp(targetRudderDeg,-35,35)*12);
    for(int i=0;i<2;i++){
       float rev=i==0?portRPM:starboardRPM;
       float demand=i==0?portOrder:starboardOrder;
       Point(rpm[i],Clamp(rev,-250,250)*.568f);
       Point(order[i],Clamp(demand,-1,1)*120);
       Point(reply[i],Clamp(rev/230f,-1,1)*120);
    }
    float time=Repeat(seconds+45000,43200); // Shipboard clock starts at 12:30.
    Point(hour,time/120);Point(minute,time*.1f);Point(second,Floor(time)*6);
 }
}
