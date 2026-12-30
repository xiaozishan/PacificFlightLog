using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Forward stations reconstructed around the exact exported outer skins.
// Grumman AN 01-85FB-1, figs 1-27 / 1-28 (panel), 1-30 / 1-32 (side views)
// https://fredhaise.space/docs/career-paths/F6F_Pilot_Handbook.pdf#page=34
// Martin twin station, control wheels and overhead throttles, 1944 photograph
// https://www.awm.gov.au/collection/C298579 . The aircraft is an RAAF Mariner.
// Aichi: retains the forward glazing, rails, aft crew and model 11 airframe.
// Gauge spacing, pilot limbs and fittings are interpretive. Both PBM engines
// repeat the common Flight power setting. The atlas is original drawn artwork.
public sealed class ScoutCockpit {
 public readonly GameObject root;
 readonly bool pbm,jake;
 const int paint=0,bronze=1,black=2,timber=3,dial=4,pane=5,lens=6,lume=7,
           cloth=8,signal=9,steel=10,shade=11,deck=8;
 const int seal=0x20231e,iron=0x434644,rope=0x9a875b,old=0x956834,silver=0xb2b8b7,
  gold=0xc69b52,rubber=0x121719,white=0xfaf0d0,red=0xc13827,amber=0xebaa38,olive=0x65734b,
  navy=0x192c35,green=0x315744,leather=0x593d2c,wear=0x393d37;
 readonly int body;
 static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int hex)=>new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
 readonly Material[] stock=new Material[12];
 static Texture2D atlas;
 readonly List<Face> faces=new List<Face>();
 struct Face {public Vector3 center;public Quaternion orient;public int tile;public float radius;}
 struct Dial {public Transform node;public Quaternion orient;public Vector3 at;public int id;public float size;}
 readonly List<Dial> hands=new List<Dial>();
 Transform stick,second,throttle;
 Deckhand copilot;
 bool live;
 static readonly int[] signs={-1,1};


 readonly List<Vector3> pos=new List<Vector3>(32768);
 readonly List<Vector2> uv=new List<Vector2>(32768);
 readonly List<Color> colors=new List<Color>(32768);
 readonly List<Vector2Int> seams=new List<Vector2Int>();
 readonly List<int>[] tri=new List<int>[12];
 Quaternion basis=Quaternion.identity;
 Vector3 anchor;
 void Frame(Vector3 origin,float pitch=0,float yaw=0,float bank=0){
    anchor=origin;basis=Quaternion.Euler(pitch,yaw,bank);
 }
 static Vector2 UV(int tile,float u,float v){
   // Four pixel inset keeps the neighbouring sheet cells out of lower mips.
   return new Vector2(((tile&7)+.008f+.984f*u)*.125f,1-((tile>>3)+.992f-.984f*v)*.125f);
 }
 void Grid(int material,int color,int n,int m,Func<float,float,Vector3> fn,bool wrap=false,int cell=-1,
     Func<float,float,Vector2> art=null,float opacity=1){
   int tile=cell>=0?cell:material==bronze||material==steel?39:material==cloth?40:material==timber?41:material==paint?38:31;
   Color col=C(color);col.a=opacity;
   var faces=tri[material];
   for(int j=0;j<=n;j++){
      float u=j/(float)n;
      if(wrap)seams.Add(new Vector2Int(pos.Count,pos.Count+m));
      for(int i=0;i<=m;i++){
        float v=i/(float)m;
        pos.Add(anchor+basis*fn(u,v));colors.Add(col);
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
    obj.layer=root.layer;obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=obj.AddComponent<MeshRenderer>();r.sharedMaterials=mats.ToArray();
    r.shadowCastingMode=ShadowCastingMode.Off;
    pos.Clear();colors.Clear();uv.Clear();seams.Clear();return t;
 }
 Transform Mobile(string title,Vector3 origin,Quaternion orientation){
    var t=Flush(title);t.localPosition=origin;t.localRotation=orientation;return t;
 }
 // Non-readable Hangar meshes are shared by all aircraft. Cut only the upper
 // skin around the pilot in a private variant, never alter the shared source.
 [Serializable] sealed class Pack {public Part[] parts=null;}
 [Serializable] sealed class Part {public string name=null;public int vc=0;public Sub[] sub=null;}
 [Serializable] sealed class Sub {public int count=0;}
 sealed class Swap {
   public MeshFilter filter;public Mesh normal,open;
   public MeshRenderer hide;public bool former;
   public void Set(bool on){
     if(hide){if(on)former=hide.enabled;hide.enabled=on?false:former;}
     else if(filter){if(on)normal=filter.sharedMesh;filter.sharedMesh=on?open:normal;}
   }
 }
 static readonly Dictionary<string,Mesh> interiors=new Dictionary<string,Mesh>();
 readonly List<Swap> swaps=new List<Swap>();
 bool Pocket(string part,Vector3 p){
   if(jake){
      if(part=="airframe")return p.z>-.36f&&p.z<.635f&&Abs(p.x)<.311f&&p.y>.114f&&p.y<.53f;
      if(p.z> -2.61f&&p.z<.787f&&Abs(p.x)<.297f&&p.y>.447f&&p.y<.523f)return true;
      if(p.z<-.404f||p.z>.659f)return false;
      return (p.y>.118f&&p.y<.766f&&Abs(p.x)<.299f);
   }
   if(pbm){
      if(part=="Riveted sea blue")return p.z>4.725f&&p.z<7.097f&&p.y>.04f&&Abs(p.x)<1.067f;
      return p.z>4.649f&&p.z<7.11f&&p.y>.663f&&Abs(p.x)<1.12f;
   }
   if(part=="Riveted sea blue")return p.z>-.84f&&p.z<.32f&&Abs(p.x)<.445f&&p.y>.101f;
   return p.z>-1.158f&&p.z<.387f&&p.y>.55f&&Abs(p.x)<.49f;
 }
 Mesh Open(BinaryReader read,Part d){
   int n=d.vc;
   var pts=new Vector3[n];var norm=new Vector3[n];var colors=new Color[n];var uv=new Vector2[n];
   var a=new float[12*n];Buffer.BlockCopy(read.ReadBytes(48*n),0,a,0,48*n);
   for(int i=0,j=0;i<n;i++,j+=12){
      pts[i]=V(a[j],a[j+1],-a[j+2]);norm[i]=V(a[j+3],a[j+4],-a[j+5]);
      uv[i]=new Vector2(a[j+6],a[j+7]);colors[i]=new Color(a[j+8],a[j+9],a[j+10],a[j+11]);
   }
   var m=new Mesh{name=d.name+" • recessed cockpit",indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
   m.vertices=pts;m.normals=norm;m.colors=colors;m.uv=uv;m.subMeshCount=d.sub.Length;
   for(int i=0;i<d.sub.Length;i++){
      int q=d.sub[i].count;var ix=new int[q];Buffer.BlockCopy(read.ReadBytes(q*4),0,ix,0,q*4);
      var keep=new List<int>(q);
      for(int j=0;j+2<q;j+=3){
         int x=ix[j],y=ix[j+1],z=ix[j+2];
         if(Pocket(d.name,(pts[x]+pts[y]+pts[z])*(1f/3)))continue;
         keep.Add(x);keep.Add(z);keep.Add(y);
      }
      m.SetTriangles(keep,i,false);
   }
   m.RecalculateBounds();m.UploadMeshData(true);return m;
 }
 void Acquire(string model,Transform hull){
   string path=Path.Combine(Application.streamingAssetsPath,model);
   Pack info=JsonUtility.FromJson<Pack>(Cargo.ReadText(path+".json"));
   using(var read=new BinaryReader(Cargo.Open(path+".bin"))){
      foreach(var d in info.parts){
         if(d.vc==0)continue;
         long next=read.BaseStream.Position+48L*d.vc;
         foreach(var sub in d.sub)next+=4L*sub.count;
         string n=d.name;
         bool remove=jake?n=="pilot"||n=="cockpitPanel"||n.StartsWith("needle",StringComparison.Ordinal):
                                n=="Harness"||(!pbm&&n=="Glazing");
         bool trim=jake?n=="airframe"||n=="engine":n=="Riveted sea blue"||n=="Black oxide"||n=="Glazing"||n=="Flying wires";
         if(trim||remove){
            var slot=hull.Find(n);
            if(slot){
               if(remove)swaps.Add(new Swap{hide=slot.GetComponent<MeshRenderer>()});
               else{
                  var filter=slot.GetComponent<MeshFilter>();
                  string key=model+"/"+n;
                  if(!interiors.TryGetValue(key,out var cut)||!cut){
                     cut=Open(read,d);interiors[key]=cut;
                  }
                  swaps.Add(new Swap{filter=filter,open=cut});
               }
            }
         }
         read.BaseStream.Seek(next,SeekOrigin.Begin);
      }
   }
 }
 void Stock(){
   if(!atlas){
      var t=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
      string file=Path.Combine(Application.streamingAssetsPath,"ScoutPanels.png");
      if(!t.LoadImage(Cargo.Bytes(file),true))throw new InvalidDataException(file);
      t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;
      t.name="Patrol avionics • 1945";atlas=t;
   }
   string[] name={"Zinc chromate","Fasteners","Bakelite","Leather","Dial silk","Laminated glass",
      "Instrument crystal","Dial paint","Flight suit","Sight","Nickel","Gasket"};
   float[] gloss={.32f,.61f,.43f,.26f,.12f,.93f,.84f,.26f,.09f,.12f,.65f,.07f};
   for(int i=0;i<stock.Length;i++){
     tri[i]=new List<int>();bool alpha=i==pane||i==lens||i==signal;
     var m=stock[i]=Hangar.ShaderMat(alpha?"Glazing":"Armor");m.name=name[i];m.mainTexture=atlas;
     m.SetFloat("_Cull",0);m.SetFloat("_Gloss",gloss[i]);m.SetFloat("_Metal",i==steel||i==bronze?.57f:.087f);
     m.SetFloat("_Unlit",i==dial?.80f:i==lume?.94f:i==black?.19f:.084f);
     if(alpha){
       m.renderQueue=i==pane?3022:i==lens?3023:3025;
       m.SetFloat("_Glass",i==pane?1:0);
       m.SetColor("_Tint",new Color(1,1,1,i==lens?.058f:i==signal?.84f:.13f));
     }
     if(i==signal)m.SetColor("_Emit",new Color(1.26f,.26f,.01f));
   }
 }
 public void Show(bool active){
    if(active==live)return;
    live=active;
    foreach(var s in swaps)s.Set(active);
    root.SetActive(active);
 }



 void Tag(float x,float y,float z,int index,float w=.086f){
   Grid(dial,0xffffff,1,1,(u,v)=>V(x+w*(u-.5f),y+w*.137f*(v-.5f),z),false,32+index/8,
       (u,v)=>new Vector2(u,(7-index%8+v)*.125f));
 }
 void Knob(float x,float y,float z,float r,int c){
   var a=V(x,y,z);
   Tube(steel,iron,a+Z*.004f,a-Z*.011f,r*1.19f,r,12,true);
   Tube(black,c,a-Z*.009f,a-Z*.023f,r*.78f,r,14,true);
   Disc(black,c,a-Z*.024f,r*.84f,14);
   Tube(lume,white,a-Z*.024f,a-Z*.024f+V(.28f,.63f,0)*r,r*.078f,-1,5);
 }
 void Lever(Vector3 a,Vector3 b,int tint,float r=.013f){
   Tube(steel,silver,a,b,r*.32f,-1,8,true);
   Orb(black,tint,b,r,r*1.13f,r,11);
   Orb(steel,iron,a,r*.76f,r*.76f,r*.83f,8);
 }
 void Switches(float x,float y,float z,int rows,int cols,int index,float step=.031f){
   float h=(rows+.9f)*step,w=(cols+.47f)*step;
   Box(black,wear,V(x,y,z),w,h,.015f);
   Box(black,seal,V(x,y,z-.008f),w-.006f,h-.006f,.004f);
   for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
      var a=V(x+(i-(cols-1)*.5f)*step,y+(j-rows*.5f)*step,z-.011f);
      Tube(steel,silver,a,a-Z*.004f,.0055f,-1,6,true);
      Lever(a-Z*.004f,a+V(0,(i+j)%3==1?-.007f:.007f,-.014f),i==0&&j==0?red:0xcbc8a8,.0036f);
   }
   Tag(x,y+(rows*.5f-.075f)*step,z-.0108f,index,Min(w-.012f,.124f));
   for(int u=-1;u<2;u+=2)for(int v=-1;v<2;v+=2)
      Bolt(V(x+u*(w*.5f-.007f),y+v*(h*.5f-.006f),z-.011f),.0025f,silver);

 }
 void DialAt(float x,float y,float r,int art,float z=0){
   Vector3 a=V(x,y,z);
   Tube(shade,rubber,a+Z*.013f,a-Z*.001f,1.195f*r,1.14f*r,34,true);
   Tube(black,wear,a-Z*.0008f,a-Z*.0049f,r*1.137f,1.078f*r,36,true);
   Disc(black,rubber,a-Z*.0054f,r*1.05f,36);
   Ring(steel,art>=20&&art<28?old:0x6e7776,a-Z*.006f,r*1.048f,r*.038f,34,6);
   Ring(black,seal,a-Z*.0066f,r*.989f,r*.027f,34,6);
   for(int j=0;j<4;j++)Bolt(a+Radial(X,Y,.125f+.25f*j)*1.134f*r-Z*.006f,r*.056f,silver);
   if(art!=10&&art!=11&&art!=42)Disc(dial,0xffffff,a-Z*.0065f,r*.97f,48,art);
   if(art==42){
      for(int s=-1;s<2;s+=2){
        Grid(black,seal,8,18,(u,v)=>{
          float y=Lerp(.416f,.99f,u),x=(2*v-1)*Sqrt(1-y*y);
          return a+V(x*r,s*y*r,-.013f);
        });
        Tube(steel,iron,a+V(-r*.896f,s*r*.416f,-.014f),a+V(r*.896f,s*r*.416f,-.014f),.0017f,-1,5);
      }
      Tube(lume,amber,a-Y*r*.413f-Z*.014f,a+Y*r*.413f-Z*.014f,.00084f,-1,4);
   }
   if(art==11){
      Tube(lume,amber,a+Y*r-Z*.013f,a+Y*r*.734f-Z*.013f,.0031f,.0004f,6);
      Box(lume,white,a-Z*.013f,r*.913f,.0018f,.001f);Box(lume,white,a-Z*.013f,.0018f,r*.85f,.001f);
   }
   if(art==10){
      Grid(black,rubber,1,40,(u,v)=>a+Radial(X,Y,v)*r*(.733f+.242f*u)-Z*.0141f,true);
      for(int i=-6;i<=6;i++){
        float w=i*PI/18;
        Vector3 v=V(Sin(w),Cos(w),0)*r;
        Tube(lume,white,a+v*.946f-Z*.015f,a+v*(i%3==0?.797f:.864f)-Z*.015f,.00083f,-1,4);
      }
      for(int s=-1;s<2;s+=2){
        Tube(lume,amber,a+X*(s*.68f*r)-Z*.015f,a+X*(s*.133f*r)-Z*.015f,.0015f,-1,6);
        Tube(lume,amber,a+X*(s*.133f*r)-Z*.015f,a-Y*r*.13f-Z*.015f,.0015f,-1,5);
      }
   }
   Grid(lens,0x93afa8,3,38,(u,t)=>a+Radial(X,Y,t)*(r*.99f*u)-Z*(.0167f+.0017f*(1-u*u)),true);
   faces.Add(new Face{center=anchor+basis*(a-Z*.009f),orient=basis,tile=art,radius=r});
 }
 void Hands(){
   Frame(Vector3.zero);
   foreach(var f in faces){
      float r=f.radius;
      int k=f.tile;
      bool pair=k==1||k==21||k==12||k==27||k==2;
      for(int j=0;j<(pair?2:1);j++){
         if(k==42){
            Grid(dial,0xffffff,64,1,(u,v)=>{
                float a=(u-1f/24)*2*PI;
                return V(Sin(a)*r*.97f,(v-.5f)*r*.837f,-Cos(a)*r*.97f);
            },false,42);
         }else if(k==10||k==11)Disc(dial,0xffffff,Vector3.zero,r*.967f,52,k);
         else if(k==2&&j==1)Orb(black,rubber,-Y*.163f*r,r*.083f,r*.083f,.0013f,12);
         else{
           bool small=j>0;
           float len=small?.524f:.814f;
           int c=small?amber:k==18||k==19||k==29?rubber:white;
           float width=r*(small?.049f:.031f);
           Grid(lume,c,1,1,(u,v)=>V((u*2-1)*width*(1-.65f*v),r*Lerp(-.188f,len,v),0));
           Tube(lume,c,Y*(r*len*.77f),Y*(r*len),width*.99f,width*.173f,5);
           Disc(steel,silver,-Z*.0003f,r*.103f,12);Disc(black,seal,-Z*.0005f,r*.065f,12);
         }
         var at=f.center+f.orient*Z*(k==42?r*.97f:-j*.0024f);
         var t=Mobile("Instrument "+k+" / "+j,at,f.orient);
         hands.Add(new Dial{node=t,orient=f.orient,at=at,id=k+64*j,size=r});
      }
   }
 }
 static float Sweep(float v,float lo,float hi)=>-136+272*Clamp01((v-lo)/(hi-lo));
 public void Meters(Flight f,float hours){
    if(f==null)return;
    float rpm=f.rpm,h=Max(0,f.pos.y),ias=Max(0,f.ias)*1.9438445f;
    float hdg=Repeat(f.yaw+205,360),climb=f.vel.y*.1968504f;
    foreach(var d in hands){
       float a=0;var offset=Vector3.zero;
       switch(d.id){
         case 0:a=360*Clamp01(ias/500);break;
         case 20:case 28:a=360*Clamp01(ias/300);break;
         case 1:a=Repeat(h*3.28084f*.36f,360);break;
         case 65:a=Repeat(h*3.28084f*.036f,360);break;
         case 21:a=Repeat(h*.36f,360);break;
         case 85:a=Repeat(h*.036f,360);break;
         case 2:a=Clamp(f.yawRate*8.6f,-51,51);break;
         case 66:offset=X*Clamp(-f.rudder,-1,1)*d.size*.47f;break;
         case 3:case 18:case 23:a=Sweep(rpm,0,4000);break;
         case 4:case 19:a=Sweep(f.map,10,70);break;
         case 5:a=-90+152*Clamp(climb/6,-1,1);break;
         case 6:a=Sweep(f.load,-4,12);break;
         case 7:case 26:a=Sweep(f.heat,0,350);break;
         case 8:a=Lerp(-127,127,f.fuel);break;
         case 9:a=Sweep(rpm*.027f,0,120);break;
         case 10:a=-f.bank;offset=Quaternion.AngleAxis(f.bank,Z)*Y*(-.229f*d.size*Clamp(f.pitch/27,-1,1));break;
         case 11:a=-hdg;break;
         case 42:a=0;break;
         case 12:case 27:a=Repeat(hours*360,360);break;
         case 76:case 91:a=Repeat(hours*30,360);break;
         case 13:a=Sweep(f.heat*.392f,0,120);break;
         case 14:case 29:a=Sweep(rpm*.0073f,0,30);break;
         case 15:a=Sweep((rpm-2000)*.026f,-50,50);break;
         case 16:a=72;break;
         case 17:a=f.flaps?92:-115;break;
         case 22:a=-90+152*Clamp(f.vel.y/20,-1,1);break;
         case 24:a=Sweep(f.map*25.4f-760,-500,700);break;
         case 25:a=Sweep(f.fuel,0,1);break;
       }
       d.node.localPosition=d.at+d.orient*offset;
       d.node.localRotation=d.orient*(d.id==42?Quaternion.AngleAxis(hdg,Y):Quaternion.AngleAxis(-a,Z));
    }
    if(stick){
      stick.localRotation=Quaternion.Euler(-f.elevator*(pbm?6:9),0,-f.aileron*(pbm?35:11));
      if(second)second.localRotation=stick.localRotation;
    }
    if(throttle)throttle.localRotation=Quaternion.AngleAxis((f.throttle-.53f)*(pbm?-49:43),X);
    Reach();
    if(copilot!=null&&live)copilot.Fly(hours*3600f,f.aileron,f.elevator,f.rudder,false);
 }


 void Plate(int m,int tint,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int detail=1){
    Grid(m,tint,detail,detail,(u,v)=>Vector3.Lerp(Vector3.Lerp(a,b,u),Vector3.Lerp(d,c,u),v));
 }
 void Spar(Vector3 a,Vector3 b,float radius,bool rivet=true,int tint=seal){
    Tube(paint,tint,a,b,radius,-1,9,true);
    Vector3 edge=V(-.67f,.34f,-.57f)*radius;
    Tube(steel,iron,a+edge,b+edge,radius*.167f,-1,6);
    if(!rivet)return;
    int count=Max(2,RoundToInt(Vector3.Distance(a,b)/.079f));
    for(int i=0;i<count;i++){
       var p=Vector3.Lerp(a,b,(i+.5f)/count);
       Bolt(p-Z*radius*.92f,.0036f,silver,false);
    }
 }
 void HellcatWindshield(){
    Frame(Vector3.zero);
    Plate(pane,0x8facaf,V(-.225f,-.228f,.722f),V(.225f,-.228f,.722f),V(.187f,.164f,.391f),V(-.187f,.164f,.391f),4);
    Spar(V(-.187f,.164f,.391f),V(.187f,.164f,.391f),.0142f);
    Spar(V(-.225f,-.228f,.722f),V(.225f,-.228f,.722f),.012f);
    for(int s=-1;s<=1;s+=2){
       var low=V(s*.225f,-.228f,.722f);var high=V(s*.187f,.164f,.391f);
       var rim=V(s*.394f,-.348f,.312f);
       var corner=V(s*.308f,.096f,.288f);
       var basePt=V(s*.397f,-.345f,-.425f);
       var back=V(s*.298f,.115f,-.468f);
       Spar(low,high,.0152f);
       Spar(high,corner,.014f);Spar(corner,rim,.013f);Spar(low,rim,.023f);
       Plate(pane,0x94adaf,low,rim,corner,high,4);
       Plate(pane,0x91b0b6,rim,basePt,back,corner,5);
       Spar(rim,basePt,.018f);Spar(basePt,back,.024f);Spar(back,corner,.0112f);
       Plate(pane,0x9abdc4,corner,back,V(0,.225f,-.468f),V(0,.225f,.288f),5);
       Plate(pane,0x98b7b8,high,corner,V(0,.225f,.288f),V(0,.164f,.391f),3);
       Spar(corner,V(0,.225f,.288f),.014f,true);
       Spar(back,V(0,.225f,-.468f),.023f);
       Plate(paint,navy,low,rim,V(s*.68f,-.556f,.41f),V(s*.455f,-.326f,.821f));
       Plate(paint,navy,rim,basePt,V(s*.615f,-.49f,-.415f),V(s*.68f,-.556f,.41f));
       Tube(steel,silver,basePt+V(-s*.016f,.03f,0),rim+V(-s*.016f,.03f,0),.006f,-1,9);
       for(int j=0;j<5;j++){
         var a=Vector3.Lerp(low,rim,(j+.5f)/5);
         Bolt(a-Z*.021f,.0044f,silver);
       }
       // Padded glare shield and the fixed rear armour panel.
       Box(paint,body,V(s*.382f,-.534f,.071f),.053f,.379f,1.015f);
       Box(black,seal,V(s*.38f,-.356f,.084f),.071f,.046f,.968f);
       Box(paint,body,V(s*.37f,-.433f,-.131f),.067f,.092f,.368f);
       for(int j=0;j<6;j++)Bolt(V(s*.36f,-.384f,-.244f+j*.102f),.005f,silver);
    }
    Box(paint,body,V(0,-.328f,-.426f),.76f,.89f,.086f);
    Box(timber,leather,V(0,-.013f,-.258f),.278f,.256f,.105f);
    for(int s=-1;s<2;s+=2){
       var low=V(s*.21f,-.207f,.695f);var high=V(s*.179f,.154f,.376f);
       Tube(steel,wear,low,high,.0053f,-1,7);
       for(int j=0;j<7;j++){
          var p=Vector3.Lerp(low,high,(j+.5f)/7);
          Tube(steel,silver,p,p-Z*.009f,.0036f,.0036f,7,true);
       }
       Box(steel,iron,V(s*.314f,.069f,.268f),.039f,.097f,.016f);
       Bolt(V(s*.314f,.034f,.255f),.005f,silver);
       Bolt(V(s*.314f,.098f,.255f),.005f,silver);
    }
    Box(steel,wear,V(0,.172f,.351f),.143f,.046f,.055f);
    Box(black,seal,V(0,.154f,.328f),.132f,.038f,.024f);
    Box(steel,0x677d83,V(0,.154f,.313f),.116f,.027f,.005f);
 }
 void MarinerWindshield(){
    Frame(V(.438f,0,0));
    var centre=V(0,-.265f,1.198f);
    var upper=V(0,.239f,.783f);
    Spar(centre,upper,.021f);Spar(upper,V(0,.253f,-.93f),.032f);
    for(int s=-1;s<2;s+=2){
       var lower=V(s*.902f,-.276f,.951f);var top=V(s*.813f,.226f,.587f);
       var edge=V(s*1.018f,-.434f,.266f);var rib=V(s*.952f,.169f,.212f);
       var edge2=V(s*.991f,-.408f,-.617f);var rib2=V(s*.92f,.178f,-.562f);
       Spar(centre,lower,.023f);Spar(lower,top,.022f);Spar(top,upper,.026f);
       Spar(lower,edge,.025f);Spar(rib,top,.021f);Spar(rib,edge,.019f);
       Spar(edge,edge2,.025f);Spar(edge2,rib2,.023f);Spar(rib,rib2,.022f);
       Plate(pane,0xa6c5c3,centre,lower,top,upper,6);
       Plate(pane,0x94bfc0,lower,edge,rib,top,4);
       Plate(pane,0x94bfc0,edge,edge2,rib2,rib,5);
       Plate(paint,body,upper,top,rib,V(0,.288f,.224f));
       Plate(paint,body,rib,rib2,V(0,.288f,-.562f),V(0,.288f,.224f));
       Plate(paint,body,lower,edge,V(s*1.11f,-.462f,.46f),V(s*.959f,-.356f,1.24f));
       Plate(paint,navy,edge,edge2,V(s*1.21f,-.61f,-.74f),V(s*1.11f,-.462f,.46f));
       Plate(paint,navy,centre,lower,V(s*.959f,-.356f,1.24f),V(0,-.288f,1.49f));
       Spar(rib,V(0,.283f,.224f),.013f);
       Box(paint,body,V(s*.962f,-.678f,-.031f),.088f,.517f,1.544f);
       Box(paint,body,V(s*.932f,-.653f,.738f),.076f,.56f,.509f);
       // Independent electric wipers and windscreen opening toggles.
       var motor=Vector3.Lerp(upper,top,.641f);
       Box(black,iron,motor,.15f,.063f,.102f);
       var end=Vector3.Lerp(upper,top,.347f)+V(0,-.052f,.04f);
       Tube(steel,wear,motor,end,.007f,-1,7);
       var hinge=end-V(0,.0035f,s*.061f);
       Tube(steel,iron,end,hinge,.008f,-1,7,true);
       Orb(black,wear,hinge,.013f,.013f,.011f,9);
       Bolt(motor-Z*.054f,.009f,silver);
       Tube(black,rubber,end-X*.166f,end+X*.166f-V(0,.007f,s*.122f),.008f,-1,7);
       for(int j=0;j<2;j++){
         var a=Vector3.Lerp(upper,top,j==0?.176f:.868f);
         Tube(steel,silver,a-Z*.048f,a-Z*.095f,.008f,-1,7);
         Tube(black,seal,a-Z*.095f,a-Z*.095f+X*s*.048f,.01f,-1,9,true);
       }
       for(int j=0;j<3;j++)Spar(V(s*(.28f+j*.188f),.227f-j*.026f,.494f),V(s*(.28f+j*.188f),.227f-j*.026f,-.627f),.0063f,false,wear);
    }
    Box(paint,body,V(0,-.314f,-.729f),2.02f,1.12f,.08f);
    Box(paint,body,V(0,.164f,.454f),.34f,.144f,.496f);
    Box(black,wear,V(0,.157f,.204f),.317f,.116f,.009f);
    Tag(0,.185f,.197f,27,.164f);
    for(int s=-1;s<2;s+=2){
      Bolt(V(s*.147f,.192f,.194f),.005f,silver);
      Bolt(V(s*.147f,.114f,.194f),.005f,silver);
      Knob(.103f*s,.131f,.193f,.014f,seal);
      Orb(black,s>0?amber:red,V(.045f*s,.129f,.196f),.008f,.008f,.009f,10);
      Tube(steel,iron,V(s*.158f,.119f,.247f),V(s*.175f,.119f,.586f),.0065f,-1,8);
      Hose(black,rubber,.0124f,17,u=>V(s*(.166f+.129f*Sin(u*2.2f)),.192f+.038f*Sin(u*1.4f),.479f-.486f*u));
    }
    for(int j=-2;j<3;j++){
       float x=.058f*j;
       Box(black,seal,V(x,.123f,.42f),.051f,.123f,.331f);
       Box(steel,iron,V(x,.058f,.42f),.041f,.007f,.286f);
       Box(black,rubber,V(x,.053f,.42f),.015f,.006f,.27f);
       if(Abs(j)>1)Lever(V(x,.049f,.431f),V(x,-.038f,.413f),red);
    }
    // Pilot's overhead engine bank and winding handles from AWM NEA0584.

    Frame(Vector3.zero);
 }
 void JakeTrim(){
    // Original arch, sliding canopy and clear panes stay in place.
    Vector3 Bow(float u){
       float a=(u-.5f)*3.077f;
       return V(.334f*Sign(a)*Pow(Abs(Sin(a)),.784f),-.354f+.497f*Pow(Max(0,Cos(a)),.79f),.445f);
    }
    Hose(black,seal,.006f,38,Bow,8);
    for(int j=0;j<17;j++)Bolt(Bow((j+.5f)/17)-Z*.005f,.0037f,old);
    Frame(Vector3.zero);
    for(int s=-1;s<2;s+=2){
       Box(paint,green,V(s*.318f,-.548f,.029f),.065f,.353f,1.007f);
       Box(black,wear,V(s*.318f,-.385f,.038f),.073f,.039f,1.019f);
       Spar(V(s*.313f,-.341f,-.416f),V(s*.313f,-.341f,.421f),.008f,false,iron);
       for(int j=0;j<5;j++)Bolt(V(s*.275f,-.366f,-.227f+.148f*j),.004f,old);
    }
    Box(paint,green,V(0,-.497f,-.243f),.59f,.453f,.049f);
    Box(timber,leather,V(0,-.113f,-.173f),.281f,.243f,.044f);
 }


 void HellcatPanel(){
    Frame(V(0,-.344f,.577f),9);
    // Rounded floating instrument carrier, separate regulator and power cases.
    Func<float,float> arch=x=>.138f-.071f*Pow(Abs(x)/.308f,2.53f);
    Grid(black,0x272c2a,36,1,(u,v)=>{float x=Lerp(-.306f,.306f,u);return V(x,Lerp(-.133f,arch(x),v),0);});
    Grid(black,seal,36,1,(u,v)=>{float x=Lerp(-.306f,.306f,u);return V(x,arch(x),v*.143f);});
    for(int s=-1;s<2;s+=2){
       Box(black,wear,V(s*.31f,-.035f,.058f),.021f,.19f,.117f);
       Box(paint,body,V(s*.358f,-.14f,.044f),.086f,.247f,.161f);
       Knob(s*.278f,-.076f,0,.012f,wear);
       Knob(s*.304f,-.039f,0,.011f,s==1?white:iron);
       Tag(s*.136f,.115f,-.002f,s==1?21:2,.085f);
       for(int i=0;i<5;i++){
         float x=(.081f+.057f*i)*s;Bolt(V(x,arch(x)-.013f,-.001f),.0032f,silver);
         Bolt(V(x,-.119f,-.001f),.0033f,iron);
       }
    }
    Hose(timber,0x342a22,.013f,36,u=>{float x=(u-.5f)*.7f;return V(x,arch(x)+.012f,-.007f);});
    Spar(V(-.32f,-.139f,.001f),V(.32f,-.139f,.001f),.008f,true,iron);
    DialAt(-.235f,.018f,.036f,12);
    DialAt(-.126f,.051f,.043f,42);
    Box(black,iron,V(0,.024f,-.004f),.122f,.125f,.012f);
    DialAt(0,.024f,.043f,11,-.012f);
    Knob(.049f,-.016f,-.014f,.008f,rubber);
    Knob(-.049f,-.016f,-.014f,.008f,rubber);
    DialAt(.126f,.047f,.047f,10);DialAt(.234f,.019f,.036f,3);
    DialAt(-.194f,-.073f,.0384f,1);DialAt(-.096f,-.073f,.038f,0);
    DialAt(0,-.079f,.035f,2);DialAt(.096f,-.073f,.038f,5);DialAt(.194f,-.073f,.038f,4);
    Box(black,rubber,V(0,-.263f,.049f),.19f,.218f,.141f);
    Tag(0,-.179f,-.027f,40,.162f);
    for(int s=-1;s<2;s+=2){
       Box(black,red,V(.066f*s,-.246f,-.029f),.034f,.098f,.013f);
       Lever(V(.066f*s,-.224f,-.041f),V(.066f*s,-.283f,-.089f),s>0?amber:red,.017f);
    }
    Tag(0,-.227f,-.033f,4,.088f);Knob(0,-.266f,-.03f,.013f,seal);
    Frame(V(.208f,-.589f,.443f),14,15);
    Box(paint,body,V(0,0,.034f),.161f,.213f,.08f);
    Box(black,seal,Vector3.zero,.148f,.204f,.011f);
    DialAt(-.026f,.057f,.031f,7,-.006f);DialAt(.039f,.033f,.0238f,9,-.006f);
    DialAt(-.03f,-.013f,.0235f,13,-.006f);DialAt(.033f,-.039f,.0241f,8,-.006f);
    DialAt(-.032f,-.071f,.02f,14,-.006f);
    Frame(V(-.184f,-.542f,.449f),14,-15);
    Switches(0,0,0,2,4,9,.034f);Tag(0,-.069f,-.014f,10,.127f);
    Knob(.023f,-.102f,-.004f,.017f,red);Knob(-.022f,-.102f,-.004f,.017f,amber);
    // Reflector body, rheostat, optical head and a thin illuminated ring.
    Frame(Vector3.zero);
    Box(black,0x292b28,V(0,-.173f,.562f),.128f,.108f,.165f);
    Box(black,rubber,V(0,-.127f,.564f),.158f,.036f,.162f);
    Tube(black,wear,V(0,-.149f,.554f),V(0,-.09f,.554f),.064f,.056f,24,true);
    Tube(steel,iron,V(0,-.093f,.554f),V(0,-.086f,.554f),.054f,.047f,26,true);
    Orb(steel,0x527682,V(0,-.086f,.554f),.044f,.006f,.044f,17);
    Tag(0,-.185f,.477f,44,.087f);Knob(.037f,-.147f,.467f,.012f,wear);
    Knob(-.036f,-.147f,.469f,.009f,iron);
    for(int s=-1;s<2;s+=2){
      Bolt(V(.052f*s,-.194f,.476f),.0041f,silver);
      Bolt(V(.052f*s,-.132f,.476f),.0041f,silver);
      Tube(black,wear,V(.067f*s,-.108f,.552f),V(.067f*s,-.043f,.551f),.006f,-1,7);
      Hose(black,rubber,.006f,19,u=>V(s*(.061f+.094f*u),-.173f-.039f*Sin(u*PI),.56f-.07f*Sin(u*PI)));
      Tube(steel,iron,V(.071f*s,-.058f,.554f),V(.071f*s,.069f,.485f),.0015f,-1,6);
    }
    Tube(steel,silver,V(-.071f,.069f,.485f),V(.071f,.069f,.485f),.0011f,-1,6);
    for(int s=-1;s<2;s+=2)Spar(V(.065f*s,-.106f,.569f),V(.065f*s,-.038f,.565f),.0052f,false);
    Plate(lens,0xc4dec1,V(-.071f,-.058f,.554f),V(.071f,-.058f,.554f),V(.071f,.069f,.485f),V(-.071f,.069f,.485f),2);
    Ring(signal,amber,V(0,0,.518f),.0241f,.00057f,60,4);
    Orb(signal,amber,V(0,0,.518f),.00087f,.00087f,.00063f,7);
    for(int i=0;i<4;i++){
      var d=Radial(X,Y,i*.25f);
      Tube(signal,amber,Z*.518f+d*.021f,Z*.518f+d*.032f,.00038f,-1,4);
    }
 }
 void MarinerPanel(){
    Frame(V(.438f,-.433f,.777f),9);
    Box(paint,body,V(0,-.108f,.114f),1.879f,.626f,.213f);
    Box(black,wear,V(0,0,.024f),1.824f,.388f,.044f);
    Box(timber,rubber,V(0,.195f,.143f),1.881f,.042f,.329f);
    Tube(timber,0x373331,V(-.931f,.196f,-.024f),V(.931f,.196f,-.024f),.0194f,-1,15,true);
    for(int s=-1;s<2;s+=2){
       float x=.449f*s;
       Box(black,0x2d3431,V(x,0,-.001f),.519f,.352f,.012f);
       for(int j=-2;j<=2;j++){
          Bolt(V(x+.114f*j,.163f,-.008f),.0042f,silver);
          Bolt(V(x+.114f*j,-.163f,-.008f),.0042f,silver);
       }
       DialAt(x-.178f,.094f,.0395f,12,-.008f);
       DialAt(x-.069f,.088f,.045f,28,-.008f);DialAt(x+.067f,.085f,.053f,10,-.008f);
       DialAt(x+.184f,.094f,.038f,5,-.008f);
       DialAt(x-.177f,-.031f,.046f,1,-.008f);DialAt(x-.051f,-.042f,.047f,11,-.008f);
       DialAt(x+.078f,-.029f,.043f,2,-.008f);DialAt(x+.189f,-.026f,.036f,17,-.008f);
       Tag(x,-.135f,-.009f,s<0?30:31,.121f);
       for(int j=0;j<3;j++)Knob(x+s*(.201f-.043f*j),-.136f,-.007f,.011f,j==1?red:wear);
       DialAt(.812f*s,.087f,.0412f,8);DialAt(.816f*s,-.029f,.038f,16);
       Switches(.818f*s,-.214f,0,3,4,21);
       Tag(.814f*s,-.111f,-.012f,14,.124f);
    }
    Box(steel,0x7a8276,V(0,.099f,-.009f),.364f,.151f,.024f);
    for(int j=0;j<4;j++)DialAt((j-1.5f)*.088f,.104f,.0325f,j==0||j==3?19:18,-.023f);
    for(int s=-1;s<2;s+=2){
       DialAt(s*.113f,-.046f,.0434f,7);
       DialAt(s*.035f,-.036f,.0214f,9);
       DialAt(s*.033f,-.091f,.0212f,13);
       Tag(s*.11f,-.13f,-.011f,s<0?24:25);
       for(int j=0;j<3;j++)Bolt(V(s*.169f,.032f+.064f*j,-.022f),.004f,iron);
    }
    Switches(0,-.211f,-.022f,3,10,28,.032f);
    Switches(0,-.342f,-.035f,3,10,29,.032f);
    // Shared throttle pedestal with hinged lid, selector knobs and radio rack.
    Frame(V(.438f,-.754f,.449f),51);
    Box(paint,body,V(0,0,.064f),.368f,.547f,.135f);
    Switches(0,.091f,-.021f,3,9,22,.031f);
    Tag(0,.208f,-.009f,23,.148f);
    for(int s=-1;s<2;s+=2){
       Knob(s*.128f,.2f,-.011f,.013f,s>0?red:rubber);
       Bolt(V(s*.167f,.231f,-.007f),.0056f,silver);
       Tube(steel,iron,V(.168f*s,.227f,-.011f),V(.168f*s,-.171f,-.011f),.005f,-1,8);
    }
    Tag(0,-.008f,-.024f,41,.212f);
    for(int s=-1;s<2;s+=2){
       Box(black,rubber,V(.088f*s,-.102f,-.041f),.149f,.134f,.041f);
       Tag(.088f*s,-.071f,-.067f,s>0?15:16,.125f);
       for(int j=0;j<3;j++)Knob(.088f*s+(j-1)*.041f,-.125f,-.069f,.012f,j==1?white:wear);
    }
    Frame(Vector3.zero);
 }
 void JakePanel(){
    Frame(V(0,-.272f,.432f),8);
    Box(paint,green,V(0,-.081f,.086f),.63f,.424f,.155f);
    Box(black,0x25302c,V(0,0,.014f),.591f,.248f,.032f);
    Tube(timber,leather,V(-.291f,.127f,.004f),V(.291f,.127f,.004f),.016f,-1,15,true);
    for(int j=0;j<5;j++){
       float x=.104f*(j-2);
       DialAt(x,.056f,.0366f,new[]{20,21,11,23,24}[j],-.005f);
       Bolt(V(x,.111f,-.004f),.0037f,old);
    }
    for(int j=0;j<4;j++)DialAt(.114f*(j-1.5f),-.046f,.0344f,new[]{25,27,22,26}[j],-.005f);
    for(int s=-1;s<2;s+=2){
       for(int j=0;j<4;j++)Knob(.264f*s,.071f-.046f*j,-.004f,.0068f,j==0?red:seal);
       Knob(.234f*s,-.076f,-.003f,.012f,old);
       Switches(.203f*s,-.198f,0,3,4,s>0?32:33,.025f);
    }
    for(int s=-1;s<2;s+=2){
       for(int r=0;r<4;r++)Bolt(V(.286f*s,.098f-.065f*r,-.003f),.0037f,old);
       Box(steel,iron,V(.296f*s,.122f,.007f),.044f,.037f,.046f);
       Bolt(V(.295f*s,.12f,-.019f),.006f,old);
       Hose(black,rubber,.008f,14,u=>V(.29f*s-.041f*s*Sin(u*PI),-.151f-.141f*u,-.071f*Sin(PI*u)));
    }
    Tag(0,-.109f,-.005f,42,.155f);
    Switches(0,-.184f,-.009f,2,5,35,.027f);
    Frame(Vector3.zero);
 }



 void Interior(){
   Frame(Vector3.zero);
   float w=pbm?1.94f:jake?.63f:.767f;
   float x=pbm?.438f:0f;
   Box(paint,body,V(x,-1.078f,.176f),w,.075f,1.734f);
   Box(black,seal,V(x,-.751f,pbm?.875f:jake?.517f:.697f),w,.659f,.087f);
   for(int i=0;i<(pbm?2:1);i++){
     float a=i*.876f;
     Box(paint,body,V(a,-.608f,-.101f),.49f,.122f,.483f);
     Box(timber,leather,V(a,-.549f,-.119f),.458f,.093f,.532f);
     Box(timber,0x423629,V(a,-.292f,-.253f),.453f,.514f,.118f);
     for(int s=-1;s<2;s+=2){
       var v=V(a+.143f*s,-.862f,jake?.409f:pbm?.643f:.576f);
       Tube(steel,iron,v-Y*.125f,v+Y*.122f,.015f,-1,8,true);
       Box(steel,iron,v,.119f,.172f,.022f);
       for(int j=0;j<7;j++)Box(black,seal,v+V(0,(j-3)*.022f,-.017f),.113f,.008f,.01f);
     }
   }
   for(int s=-1;s<2;s+=2){
      float dx=(pbm?.433f:jake?.257f:.314f)*s+x;
      if(pbm)dx=x+.865f*s;
      Box(paint,body,V(dx,-.749f,.034f),.159f,.515f,1.223f);
      Box(black,wear,V(dx,-.486f,.029f),.145f,.042f,.825f);
      for(int j=0;j<4;j++){
         Tube(steel,iron,V(dx-s*.061f,-.693f-.041f*j,-.217f),V(dx-s*.061f,-.693f-.041f*j,.527f),.008f,-1,8);
      }
      Frame(V(dx,-.454f,.173f),73,0);
      Switches(0,.121f,0,3,4,jake?37:s<0?17:19,.027f);
      if(s>0||pbm){
         Switches(0,-.083f,0,4,4,jake?36:22,.028f);
         for(int j=0;j<3;j++)Knob((j-1)*.039f,-.189f,-.004f,.011f,j==0?red:seal);
      }else{
         for(int j=-1;j<=1;j++){
            Box(black,seal,V(j*.037f,-.093f,0),.031f,.161f,.014f);
            Box(shade,rubber,V(j*.037f,-.094f,-.008f),.012f,.139f,.003f);
         }
         Tag(0,.016f,-.012f,jake?38:11,.103f);
      }
      Frame(Vector3.zero);
   }
 }
 // Longitudinal cloth sections. A bell shapes muscle volume, a signed fold
 // raises the fabric on one side of a crease and draws it in on the other.
 static float Bell(float t)=>Exp(-t*t);
 static float Crease(float t)=>2.33f*t*Bell(t);
 static float Ramp(float x,float a,float b){
    float t=Clamp01((x-a)/(b-a));return t*t*(3-2*t);
 }
 static float Flat(float t,float e)=>(t<0?-1:1)*Pow(Abs(t),e);
 // Arc length d is measured from the start of the knee bend.
 Vector3 Trouser(int s,float d,float angle,float lift=0){
    float front=Cos(angle),side=Sin(angle),outward=side*s;
    float arc=Clamp(d/.094f,0,1.298f),shin=Max(0,d-.122012f);
    float hip=1-Ramp(d,-.357f,-.025f),patella=Bell((d-.060f)/.061f);
    float calf=Bell((d-.231f)/.069f),ankle=Ramp(d,.247f,.419f);
    float inward=Max(0,-outward),outer=Max(0,outward),back=Max(0,-front);
    float u=Ramp(d,-.368f,.015f);
    float x=s*(.085f+.071f*u-.008f*Ramp(d,.108f,.421f));
    float y=-.528f+(pbm?-.034f:0)+.082f*hip-.094f*(1-Cos(arc))-shin*Sin(arc);
    float z=(jake?.176f:.253f)+Min(d,0)+.094f*Sin(arc)+shin*Cos(arc);
    float wave=.0017f*Sin(angle*7+19*d+s)+.0014f*Cos(4*angle-65*d)*Sin(31*d);
    wave+=.0045f*Crease((d+.232f+.036f*side)/.012f)
         +.0042f*Crease((d+.164f-.048f*outward)/.013f)
         -.0055f*Crease((d+.071f+.023f*outward)/.015f)
         +.0034f*Crease((d+.028f-.014f*outward)/.009f)
         +.0047f*Crease((d-.157f-.017f*side)/.011f)
         +.0055f*Crease((d-.201f+.009f*outward)/.008f)
         +.006f*back*Sin(184*d+1.72f*side)*patella;
    // Full lateral thigh and lower medial teardrop, flat kneecap, two
    // posterior calf heads. The folds stay on this surface across the bend.
    float width=.068f+.028f*hip-.007f*calf-.015f*ankle
            +.008f*outer*Bell((d+.153f)/.101f)+.009f*inward*Bell((d+.048f)/.058f)
            +.0065f*Bell((d-.212f-.019f*inward)/.071f);
    float height=.077f+.025f*hip-.01f*patella-.025f*ankle
            +.009f*Bell((d+.147f)/.104f)*Max(0,front)
            +.007f*Bell(side*1.9f)*patella*Max(0,front)
            +.013f*calf*back-.011f*patella*back;
    float radial=(height+wave+lift)*front;
    return V(x+(width+wave+lift)*side,y+radial*Cos(arc),z+radial*Sin(arc));
 }
 void Boot(int s){
    var basePt=V(.148f*s,-.902f,jake?.344f:.422f);
    // Shaft, stitched welt and asymmetric toe box share the same foot axis.
    Grid(timber,leather,18,20,(u,t)=>{
       float a=t*2*PI,r=.047f+.018f*u+.003f*Sin(24*u+Sin(a))*(1-u)+.004f*Bell((u-.94f)/.04f);
       return basePt+V(-r*Sin(a),.165f*u-.013f,.012f-.044f*u+r*1.12f*Cos(a));
    },true);
    Func<float,float,float,Vector3> shoe=(u,a,k)=>{
       float wide=1-.33f*Bell((u-.33f)/.22f)-.24f*Bell((u-.01f)/.15f);
       float tip=Pow(Clamp01(19*u)*Clamp01(7.5f*(1-u)),.43f);
       float high=.054f+.055f*Bell((u-.30f)/.23f)+.013f*Bell((u-.78f)/.17f);
       return basePt+V(s*.014f*u+(.062f*wide+k)*tip*Flat(Sin(a),.73f),
          -.038f+.5f*high*(1+Flat(Cos(a),.64f))*tip+.017f*Ramp(u,.82f,1),-.065f+.237f*u);
    };
    Grid(timber,0x49362b,23,16,(u,t)=>shoe(u,t*2*PI,0),true);
    Grid(black,rubber,23,10,(u,t)=>shoe(u,t*2*PI,.002f)-Y*(.017f+.036f*Max(0,Cos(t*2*PI))),true);
    Hose(timber,0x896545,.0013f,22,t=>shoe(.77f,(t-.5f)*PI,.0009f),5);
    for(int j=0;j<4;j++){
      float g=.38f+.061f*j;
      Hose(timber,0x85664b,.0018f,11,t=>shoe(g,(t-.5f)*1.186f,.001f)+Y*.001f,5);
    }
 }
 void Legs(){
    int fabric=jake?0x7c6d4a:0x9f916c;
    int hem=jake?0x5e5134:0x7a6a4b;
    Frame(Vector3.zero);
    Grid(cloth,fabric,17,26,(u,t)=>{
      float a=t*2*PI,waist=.129f+.043f*Bell((u-.37f)/.38f);
      return V(-waist*Flat(Sin(a),.79f),-.534f+.205f*u,-.110f+.134f*Flat(Cos(a),.85f)-.045f*u);
    },true);
    for(int s=-1;s<2;s+=2){
       Grid(cloth,fabric,78,26,(u,t)=>Trouser(s,-.382f+.77f*u,t*2*PI),true);
       for(int line=-1;line<=1;line+=2){
          float a=1.177f*line;
          Hose(cloth,hem,.0014f,63,u=>Trouser(s,-.341f+.646f*u,a,.001f),5);
          Hose(cloth,0xb8a47c,.00065f,63,u=>Trouser(s,-.341f+.646f*u,a+.044f,.0012f),4);
       }
       Func<float,float,Vector3> pad=(u,t)=>{
          float a=(t-.5f)*(1.84f-.32f*Pow(2*u-1,6));
          float d=-.012f+.154f*u+.009f*(2*u-1)*Sin(PI*t);
          return Trouser(s,d,a,.003f+.0032f*Sin(PI*t)*Sin(PI*u));
       };
       Grid(cloth,jake?0x756747:0x92835f,19,16,pad);
       for(int i=0;i<=1;i++){
          int b=i;
          Hose(cloth,hem,.0011f,20,t=>pad(b,t),5);
          Hose(cloth,hem,.0011f,19,u=>pad(u,b),5);
          Hose(cloth,0xb6a77e,.00057f,19,u=>pad(u,.043f+.914f*b),4);
          Hose(cloth,0xb6a77e,.00057f,20,t=>pad(.046f+.908f*b,t),4);
       }
       Boot(s);
       // Tensioned lap webbing laid on the cloth, leading to the release.
       Func<float,float,Vector3> strap=(u,t)=>{
          float a=s*(1.37f-2.87f*t);
          var surface=Trouser(s,-.292f+.047f*u+.039f*t,a,.007f);
          return Vector3.Lerp(surface,V(s*.018f,-.365f,.004f+.047f*u),Ramp(t,.607f,1));
       };
       Grid(cloth,0x6e6a4e,6,30,strap);
       for(int i=0;i<2;i++){
         float line=.08f+.84f*i;
         Hose(cloth,0xbcb28e,.0012f,29,t=>strap(line,t),5);
       }
       Box(steel,silver,V(s*.016f,-.365f,.027f),.031f,.014f,.052f);
       // Shoulder and upper arm flow into the elbow turn.
       Vector3 end=V(s*.213f,-.310f,-.063f);
       elbow[s<0?0:1]=end;
       Func<float,float,Vector3> sleeve=(u,a)=>{
          float d=u*.244f-.121f,bend=Clamp(d/.078f,0,1.57f);
          float level=.051f+.011f*Bell((d+.065f)/.076f)+.004f*Bell((d-.052f)/.043f);
          float r=level+.002f*Sin(72*d+3*Sin(a))+.0029f*Cos(168*d+2*Cos(a))*Bell(d/.083f);
          float z=-.078f*Cos(bend),y=.078f*(1-Sin(bend))-Min(0,d);
          return end+V(-s*.034f*(1-u)+Sin(a)*r,y+Cos(a)*r*Sin(bend),z+Cos(a)*r*Cos(bend));
       };
       Grid(cloth,fabric,29,20,(u,t)=>sleeve(u,2*PI*t),true);
       Hose(cloth,hem,.0014f,27,t=>sleeve(t,s*1.32f),5);
    }
    Box(timber,0x604b34,V(0,-.358f,.027f),.055f,.008f,.042f);
    Tube(bronze,old,V(0,-.355f,.027f),V(0,-.349f,.027f),.021f,.019f,21,true);
    Tube(steel,iron,V(0,-.349f,.027f),V(0,-.347f,.027f),.015f,.013f,21,true);
    Tube(steel,silver,V(-.015f,-.344f,.019f),V(.015f,-.344f,.035f),.0047f,.0047f,8,true);
    for(int i=-1;i<=1;i+=2)
       Tube(steel,iron,V(.026f*i,-.358f,.027f),V(.026f*i,-.354f,.027f),.0028f,.0026f,6,true);
 }
 readonly Transform[] forearms=new Transform[2];
 readonly Vector3[] elbow=new Vector3[2];
 void Sleeves(){
    Frame(Vector3.zero);
    for(int j=0;j<2;j++){
       int fabric=jake?0x7e6d48:0x9d8b66;
       int s=j==0?-1:1;
       Func<float,float,float,Vector3> arm=(u,a,extra)=>{
          float side=-Sin(a),front=Cos(a),longSide=side*s;
          float mass=Bell((u-.235f)/.285f),gather=Bell((u-.69f)/.13f);
          float r=.046f-.012f*u+.009f*mass+.005f*Bell(u/.12f)+.005f*gather;
          r+=.0037f*Bell((u-.33f-.106f*longSide)/.198f)
             +.0023f*Sin(a*5+u*6.3f)+.0025f*Sin(41*u+3*side)*gather
             +.0048f*Crease((u-.17f-.058f*front)/.029f)
             -.0043f*Crease((u-.39f+.053f*longSide)/.032f)
             +.0035f*Crease((u-.57f-.049f*front)/.027f)
             -.0047f*Crease((u-.704f+.023f*side)/.026f);
          r+=extra;
          return V(side*r,u,front*(r+.0034f*mass));
       };
       Grid(cloth,fabric,43,20,(u,t)=>arm(-.087f+.918f*u,2*PI*t,0),true);
       Hose(cloth,0x786444,.0013f,40,t=>arm(t*.79f,1.21f*s,.001f),5);
       Hose(cloth,0xb6a478,.00078f,40,t=>arm(t*.79f,1.275f*s,.001f),4);
       Func<float,float,float,Vector3> cuff=(u,a,extra)=>{
          float r=.049f-.012f*u+.0021f*Sin(17*u+1.31f*Cos(a))-.0036f*Bell((u-.40f)/.076f)+extra;
          return V(-Sin(a)*r,.736f+.319f*u,Cos(a)*(r-.0025f));
       };
       Grid(timber,0x63452f,19,22,(u,t)=>cuff(u,PI*2*t,0),true);
       Grid(timber,0x493221,2,22,(u,t)=>cuff(.022f*u,PI*2*t,-.012f*u),true);
       Grid(timber,0x65442e,2,22,(u,t)=>cuff(1-.057f*u,PI*2*t,-.017f*u),true);
       Grid(timber,0x402d20,6,22,(u,t)=>cuff(.262f+.198f*u,PI*2*t,.003f),true);
       for(int i=0;i<=1;i++){
          float edge=.04f+.87f*i;
          Hose(timber,0xb2875d,.00095f,22,t=>cuff(edge,PI*2*t,.0008f),5);
       }
       Box(bronze,old,V(-.043f*s,.851f,-.009f),.006f,.046f,.024f);
       Box(timber,0x57402e,V(-.047f*s,.851f,-.01f),.004f,.028f,.015f);
       forearms[j]=Mobile("Flight suit cuff "+j,elbow[j],Quaternion.identity);
    }
    Reach();
 }
 void Reach(){
    for(int j=0;j<2;j++){
       var handle=j==1||pbm?stick:throttle;
       var hand=pbm?V(j==0?-.162f:.162f,.044f,-.043f):j==1?V(.026f,.409f,-.091f):V(-.025f,.136f,-.043f);
       Vector3 arm=handle.localPosition+handle.localRotation*hand-elbow[j];
       forearms[j].localRotation=Quaternion.FromToRotation(Y,arm);
       forearms[j].localScale=V(1,arm.magnitude,1);
    }
 }
 // A close-fitting glove. Palm cross sections broaden past the thumb base.
 // Each finger follows a single tapering bend around its control grip.
 void Glove(Vector3 centre,int s){
    bool quadrant=s<0&&!pbm;
    float radius=pbm?.015f:quadrant?.023f:.0255f;
    Func<Vector3,Vector3> pose=p=>centre+V(s*(p.x-(pbm?.322f*p.y:0)),p.y,p.z);
    Func<float,float,float,Vector3> palm=(u,a,extra)=>{
       float w=Cos(a),h=Sin(a),baseWidth=.033f+.010f*Bell((u-.625f)/.31f)+.002f*u;
       float r=.034f-.017f*u+.018f*Bell((u-.4f)/.24f)*Max(0,-w);
       float y=-.003f+(baseWidth+extra)*Flat(h,.8f);
       return pose(V(.021f+(radius-.007f)*u+(r+extra)*Flat(w,.82f),y,-.068f+.071f*u+.005f*h));
    };
    Grid(timber,0x785038,19,21,(u,t)=>palm(u,-s*2*PI*t,0),true);
    for(int i=0;i<3;i++){
       float a=(i-1)*.53f;
       Hose(timber,0xa17a53,.00082f,15,u=>palm(.27f+.67f*u,a+.07f*u,.00045f),5);
    }
    for(int j=0;j<4;j++){
       float y=.026f-j*.0186f,rx=radius+.0102f-j*.00049f;
       float sweep=3.34f-.156f*Abs(j-1)-.249f*Max(0,j-2);
       Func<float,float,float,Vector3> finger=(u,a,extra)=>{
          float theta=-.35f+sweep*u;
          float knuckle=.0011f*Bell((u-.181f)/.082f)+.001f*Bell((u-.53f)/.079f)
             -.00067f*Bell((u-.355f)/.044f)-.00072f*Bell((u-.679f)/.041f);
          float r=(.0104f-.002f*u-.00046f*j+knuckle)*Sqrt(Max(0,1-Pow(Max(0,(u-.891f)/.109f),2)))+extra;
          float xz=rx+r*Cos(a)-.006f*Ramp(u,.58f,.97f)-.0031f*Sin(3*PI*u)*Sin(3*PI*u);
          if(quadrant)xz-=j==0?.011f*Ramp(u,.12f,.84f):.004f*j*Ramp(u,.11f,.88f);
          return pose(V(Cos(theta)*xz,y+.0031f*Sin(theta+j*.3f)+r*Sin(a)-.005f*Ramp(u,.53f,.99f),
                   Sin(theta)*xz-.012f*Bell(u/.091f)));
       };
       Grid(timber,j%2==1?0x865d40:0x81563c,21,10,(u,t)=>finger(u,-s*PI*2*t,0),true);
       Hose(timber,0xab8056,.00051f,17,t=>finger(.12f+.81f*t,.67f,.0004f),4);
    }
    // Oblique thumb wraps from the heel of the palm over the rim.
    Func<float,Vector3> axis=t=>{
       float u=1-t;
       return V(.012f,-.013f,-.048f)*(u*u*u)+V(-.031f,-.009f,-.042f)*(3*u*u*t)
          +V(-radius-.027f,.025f,-.017f)*(3*u*t*t)
          +(quadrant?V(-.006f,.034f,-.005f):V(-radius+.002f,pbm?.031f:.043f,.008f))*(t*t*t);
    };
    Func<float,float,float,Vector3> thumb=(u,a,extra)=>{
       var tangent=(axis(u+.001f)-axis(u-.001f)).normalized;
       var across=Vector3.Cross(tangent,Y).normalized;
       float r=(.0205f-.010f*u-.0019f*Bell((u-.492f)/.052f)
                  +.0014f*Bell((u-.571f)/.073f)-.0012f*Bell((u-.753f)/.041f))
             *Sqrt(Max(0,1-Pow(Max(0,(u-.85f)/.15f),2)))+extra;
       return pose(axis(u)+(across*Cos(a)+Vector3.Cross(across,tangent)*Sin(a))*r);
    };
    Grid(timber,0x80553b,20,13,(u,t)=>thumb(u,s*PI*2*t,0),true);
    Hose(timber,0xaa8056,.00064f,18,t=>thumb(.124f+.78f*t,-.62f,.00042f),4);
 }

 Transform Wheel(int i){
   Frame(Vector3.zero);
   for(int s=-1;s<2;s+=2){
     Hose(black,0x24201b,.013f,23,u=>V(s*.152f*Sin(u*2.56f),-.142f*Cos(u*2.56f),0));
     Orb(black,0x24201b,V(s*.152f*Sin(2.56f),-.142f*Cos(2.56f),0),.013f,.013f,.013f,10);
     Tube(steel,iron,Vector3.zero,V(s*.144f,-.031f,0),.015f,.009f,11,true);
     Bolt(V(.07f*s,-.015f,-.012f),.0048f,silver);
     if(i==0)Glove(V(.141f*s,.046f,0),s);
   }
   Tube(black,rubber,Z*.064f,-Z*.012f,.042f,.032f,21,true);
   Ring(steel,silver,-Z*.012f,.024f,.002f,23,5);
   Disc(steel,iron,-Z*.014f,.017f,21);
   return Mobile("Control wheel "+i,V(i*.876f,-.398f,.406f),Quaternion.identity);
 }
 void Controls(){
    Frame(Vector3.zero);
    if(pbm){
       for(int i=0;i<2;i++){
         Tube(paint,iron,V(i*.876f,-.931f,.519f),V(i*.876f,-.398f,.528f),.037f,.026f,12,true);
         Tube(black,seal,V(i*.876f,-.398f,.529f),V(i*.876f,-.398f,.451f),.037f,-1,13,true);
       }
    }
    Flush("Station • upholstery, coaming and deck fittings");
    if(pbm){
       stick=Wheel(0);second=Wheel(1);
       for(int s=-1;s<2;s+=2){
          float x=.046f*s;
          Tube(steel,silver,V(x,0,0),V(x,-.179f,-.034f),.006f,-1,9,true);
          Tube(black,seal,V(x,-.163f,-.034f),V(x,-.213f,-.037f),.014f,-1,12,true);
       }
       throttle=Mobile("Engine pair • overhead",V(.438f,.126f,.418f),Quaternion.identity);
    }else{
       float k=jake?.872f:1;
       Tube(steel,iron,-Y*.217f,V(0,.363f,-.039f),.024f,.017f,12,true);
       Tube(black,rubber,V(0,.343f,-.039f),V(0,.466f,-.045f),.023f,.026f,14,true);
       Orb(black,seal,V(0,.47f,-.045f),.03f,.029f,.032f,12);
       Tube(black,red,V(-.014f,.483f,-.052f),V(-.014f,.498f,-.055f),.008f,-1,9,true);
       Glove(V(0,.411f,-.046f),1);
       stick=Mobile("Control column",V(0,-.756f,.327f*k),Quaternion.identity);
       Tube(steel,iron,Vector3.zero,Y*.125f,.013f,.008f,9,true);
       Orb(black,jake?old:rubber,V(0,.138f,0),.031f,.024f,.024f,13);
       Glove(V(0,.138f,0),-1);
       throttle=Mobile("Throttle quadrant",V(jake?-.234f:-.291f,-.509f,.143f),Quaternion.identity);
    }
 }
 public ScoutCockpit(string model,Transform hull){
    pbm=model=="mariner";jake=model=="jake";
    body=jake?0x445d48:pbm?0x546959:0x64714b;
    root=new GameObject(model+" • pilot eye");
    root.transform.SetParent(hull,false);
    root.transform.localPosition=pbm?V(-.438f,1.306f,5.845f):jake?V(0,.841f,.062f):V(0,1.203f,-.395f);
    root.SetActive(false);
    Acquire(model,hull);Stock();
    if(pbm){MarinerWindshield();MarinerPanel();}
    else if(jake){JakeTrim();JakePanel();}
    else{HellcatWindshield();HellcatPanel();}
    Interior();Legs();Controls();Sleeves();Hands();
    if(pbm){
       copilot=new Deckhand(3,false);
       var seat=copilot.obj.transform;
       seat.SetParent(root.transform,false);seat.localPosition=V(.876f,-1.132f,-.064f);seat.localScale=Vector3.one*.928f;
       copilot.Fly(0,0,0,0,false);
    }
    pos.TrimExcess();colors.TrimExcess();uv.TrimExcess();seams.TrimExcess();
    foreach(var q in tri)q.TrimExcess();
 }
}

