using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Original two-place post-war school aeroplane. SI units, local +Z forward.
public sealed class Trainer {
 public GameObject obj;
 Transform prop;
 Actor pupil,coach;
 float[] voice;
 const int gold=0xffbb19, red=0xb92119, ivory=0xffeed0, ink=0x232a2b, rubber=0x151718, steel=0xb6bdba, leather=0x693a25, shade=0x90621c;
 const int paint=0, alloy=1, matte=2, fabric=3, glass=4, mist=5, skinMat=6,eyeMat=7;
 static Material[] stock;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int hex)=>new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
 readonly List<Vector3> p=new List<Vector3>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<Color> col=new List<Color>();
 readonly List<int>[] indices=new List<int>[8];
 readonly List<Vector2Int> seam=new List<Vector2Int>();
 void Patch(int m,int color,int rows,int sides,Func<float,float,Vector3> surface,bool loop=false,float alpha=1){
   Color c=C(color);c.a=alpha;
   var tri=indices[m];
   for(int i=0;i<=rows;i++){
     float u=i/(float)rows;
     if(loop)seam.Add(new Vector2Int(p.Count,p.Count+sides));
     for(int j=0;j<=sides;j++){
       float v=j/(float)sides;
       p.Add(surface(u,v));col.Add(c);uv.Add(new Vector2(u,v));
       if(i*j==0)continue;
       int b=p.Count-1,a=b-sides-2;
       tri.Add(a);tri.Add(a+1);tri.Add(b);
       tri.Add(b);tri.Add(b-1);tri.Add(a);
     }
   }
 }
 void Oval(int m,int color,Vector3 center,float rx,float ry,float rz,int n=12){
   Patch(m,color,Max(4,n/2),n,(u,v)=>{
     float a=PI*(u-.5f),b=v*2*PI;
     return center+V(rx*Cos(a)*Sin(b),ry*Sin(a),rz*Cos(a)*Cos(b));
   },true);
 }
 void Tube(int m,int color,Vector3 a,Vector3 b,float r,float end=-1,int n=9){
   var d=(b-a).normalized;
   var x=Vector3.Cross(d,Abs(d.y)>.9f?Vector3.forward:Vector3.up).normalized;
   var y=Vector3.Cross(d,x);
   Patch(m,color,1,n,(u,v)=>Vector3.Lerp(a,b,u)+(x*Cos(v*PI*2)+y*Sin(v*PI*2))*Lerp(r,end<0?r:end,u),true);
 }
 void Trace(int m,int color,float r,int n,Func<float,Vector3> line,int sides=6){
   Patch(m,color,n,sides,(u,v)=>{
     var d=(line(Min(1,u+.002f))-line(Max(0,u-.002f))).normalized;
     var x=Vector3.Cross(d,Abs(d.z)<.85f?Vector3.forward:Vector3.up).normalized;
     return line(u)+r*(x*Cos(v*2*PI)+Vector3.Cross(d,x)*Sin(v*2*PI));
   },true);
 }
 Transform Finish(string name,Vector3 origin,bool dynamicMesh=false,Actor actor=null){
   var tr=new GameObject(name).transform;tr.SetParent(obj.transform,false);tr.localPosition=origin;
   var mat=new List<Material>();
   foreach(var a in indices)if(a.Count!=0)mat.Add(stock[Array.IndexOf(indices,a)]);
   var mesh=new Mesh{name=name,indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
   if(dynamicMesh)mesh.MarkDynamic();
   mesh.SetVertices(p);mesh.SetColors(col);mesh.SetUVs(0,uv);mesh.subMeshCount=mat.Count;
   int j=0;foreach(var a in indices)if(a.Count!=0){mesh.SetTriangles(a,j++);a.Clear();}
   mesh.RecalculateNormals();var normals=mesh.normals;
   foreach(var pair in seam)normals[pair.x]=normals[pair.y]=(normals[pair.x]+normals[pair.y]).normalized;
   mesh.normals=normals;mesh.RecalculateBounds();
   if(actor!=null)actor.Skin(tr,mesh,mat.ToArray());
   else{
   tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   tr.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mat.ToArray();
   }
   if(!dynamicMesh&&actor==null)mesh.UploadMeshData(true);
   p.Clear();uv.Clear();seam.Clear();col.Clear();return tr;
 }
 // Stations are z, beam radius, vertical radius, thrust-line offset, canopy crown.
 static readonly float[,] S={
 {-4.42f,.008f,.01f,.24f,0},{-4.26f,.078f,.117f,.22f,0},{-3.75f,.139f,.18f,.19f,0},
 {-3,.196f,.256f,.145f,0},{-2,.311f,.383f,.09f,0},{-1.66f,.367f,.43f,.074f,.504f},
 {-1.48f,.388f,.45f,.065f,.716f},{-1.21f,.424f,.477f,.056f,.97f},
 {-.98f,.445f,.497f,.05f,1.047f},{-.6f,.465f,.515f,.046f,1.06f},
 {0,.479f,.528f,.036f,1.052f},{.6f,.472f,.515f,.031f,1.031f},
 {.8f,.462f,.498f,.036f,.998f},{1.05f,.447f,.489f,.036f,.763f},
 {1.25f,.441f,.477f,.043f,.52f},{1.38f,.433f,.461f,.04f,0},
 {2.22f,.415f,.414f,.055f,0},{2.51f,.397f,.38f,.065f,0},{2.65f,.367f,.346f,.07f,0},
 {2.725f,.321f,.299f,.07f,0},{2.758f,.19f,.177f,.07f,0},{2.76f,.005f,.005f,.07f,0}};
 float Station(float z,int k){
   int i=1;while(i<S.GetLength(0)-1&&z>S[i,0])i++;
   return Lerp(S[i-1,k],S[i,k],InverseLerp(S[i-1,0],S[i,0],z));
 }
 float Cut(float z)=>1.07f*Min(InverseLerp(-1.66f,-1.24f,z),InverseLerp(1.25f,.88f,z));
 Vector3 Hull(float z,float a,float d=0)=>V((Station(z,1)+d)*Sin(a),Station(z,3)+(Station(z,2)+d)*Cos(a),z);
 Vector3 Rim(float z)=>Hull(z,Cut(z),.004f);
 Vector3 Canopy(float z,float s){
   var r=Rim(z);float a=s*PI*.5f;
   return V(r.x*Sin(a),r.y+Max(.003f,Station(z,4)-r.y)*Cos(a),z);
 }
 void Body(){
   Patch(paint,gold,115,48,(u,v)=>{
     float z=Lerp(-4.42f,2.76f,u),a=Cut(z);
     return Hull(z,Lerp(a,PI*2-a,v));
   });
   foreach(int side in new[]{-1,1}){
     int s=side;
     // Compound tapered coachlines following the curved skin.
     for(int j=0;j<3;j++){
       int k=j;
       Patch(paint,j==1?red:ivory,120,3,(u,v)=>{
         float z=Lerp(-4.19f,2.676f,u);
         float w=.085f+.103f*Sqrt(u),a=1.47f+.19f*Sin(u*PI)-.29f*Pow(u,6);
         return Hull(z,s*(a+w*(k==0?Lerp(-1.28f,-1,v):k==1?Lerp(-1,1,v):Lerp(1,1.28f,v))),.006f);
       });
     }
     Patch(matte,ink,60,2,(u,v)=>{var r=Rim(Lerp(-1.66f,1.25f,u));return V(s*r.x*(1-v*.1f),r.y-.47f*v,r.z);});
     for(int j=0;j<7;j++){
       float z=1.51f+j*.071f;
       Tube(matte,rubber,Hull(z,s*1.85f,.006f),Hull(z+.038f,s*2.29f,.006f),.016f);
       Tube(alloy,shade,Hull(z-.013f,s*1.85f,.014f),Hull(z+.025f,s*2.29f,.014f),.006f);
     }
     Oval(matte,rubber,V(.208f*s,.062f,2.739f),.109f,.082f,.022f,20);
     for(int j=-2;j<=2;j++)Tube(alloy,0x52524a,V(.128f*s,.061f+j*.021f,2.758f),V(.284f*s,.061f+j*.021f,2.758f),.004f);
     for(int j=0;j<3;j++){
       var pt=Hull(1.75f+j*.154f,2.58f*s);
       Tube(alloy,0x74533f,pt,pt+V(.046f*s,-.125f,-.12f),.039f);
       Oval(matte,rubber,pt+V(.046f*s,-.125f,-.121f),.034f,.025f,.025f);
     }
   }
   foreach(float z in new[]{-3.76f,-2.92f,-2.24f,-1.68f,1.32f,2.43f,2.65f}){
     Trace(matte,shade,.0038f,48,v=>Hull(z,v*2*PI,.003f));
     for(int j=0;j<24;j++)Oval(alloy,0xceb26d,Hull(z+.028f,j*PI/12,.004f),.0065f,.0065f,.0065f,6);
   }
   Patch(matte,0x3e4036,28,16,(u,v)=>Hull(Lerp(1.25f,2.59f,u),(.5f-v)*(.98f-.4f*u),.005f));
   Oval(matte,ink,V(0,-.119f,-.12f),.406f,.114f,1.42f);
 }
 void Hood(){
   Patch(glass,0xffffff,90,30,(u,v)=>Canopy(Lerp(-1.66f,1.25f,u),2*v-1));
   foreach(float z in new[]{-1.25f,-.257f,.753f,.82f}){
     Trace(matte,rubber,.018f,32,u=>Canopy(z,2*u-1),8);
     Trace(paint,gold,.015f,32,u=>Canopy(z,2*u-1)+V(.007f*Sin((u-.5f)*PI),.008f*Sin(u*PI),0),8);
   }
   foreach(float s in new[]{-1f,1f}){
     Trace(alloy,steel,.015f,88,u=>Canopy(Lerp(-1.66f,1.25f,u),s));
     Trace(paint,gold,.012f,28,u=>Canopy(Lerp(.82f,1.25f,u),s*.405f));
     Trace(paint,gold,.009f,24,u=>Canopy(Lerp(-1.66f,-1.25f,u),s*.48f));
     for(int j=0;j<27;j++){
        var pt=Canopy(-1.32f+j*.083f,s);
        Oval(alloy,ink,pt+V(.014f*s,0,0),.005f,.005f,.005f,6);
     }
   }
 }
 // Closed airfoils use cosine-spaced samples, with camber and washout on the main plane.
 Vector3 Foil(int kind,float side,float u,float a,float offset=0){
   float x=.5f-.5f*Cos(a);
   float round=Sqrt(Max(.00005f,1-Pow(Max(0,(u-.87f)/.13f),2)));
   float c=(kind==0?1.96f-.82f*u:kind==1?1.065f-.48f*u:1.32f-.71f*u)*round;
   float z=(kind==0?.063f-.254f*u:kind==1?-3.673f-.184f*u:-3.53f-.475f*u)+(.5f-x)*c;
   float thickness=5*(kind==0?.15f:.1f)*c*(.2969f*Sqrt(x)-.126f*x-.3516f*x*x+.2843f*x*x*x-.1036f*x*x*x*x);
   float y=(a>PI?-1:1)*(offset+thickness);
   if(kind==2)return V(y*side,.22f+u*1.205f,z);
   return V(side*u*(kind==0?5.15f:1.91f),y+(kind==0?-.269f+Max(0,u-.12f)*.358f+c*(.024f*Sin(x*PI)-.025f*x*(1-u)):.239f+.042f*u),z);
 }
 void Wing(int kind,float side){
   float[] cuts={0,.793f,.828f,.86f,1};
   for(int j=0;j<4;j++){
     float f=cuts[j],g=cuts[j+1];
     Patch(paint,j==0?gold:j==2?ivory:red,j==0?14:j==3?16:2,36,(u,v)=>Foil(kind,side,Lerp(f,g,u),v*2*PI),true);
   }
   foreach(float a in new[]{2.06f,2*PI-2.06f}){
      Trace(matte,shade,.005f,32,u=>Foil(kind,side,Lerp(.107f,.968f,u),a,.002f));
      foreach(float r in new[]{.115f,.515f,.962f})
         Trace(matte,shade,.004f,10,u=>Foil(kind,side,r,Lerp(a,PI,u),.002f));
   }
   for(int j=2;j<=11;j++){
      float r=j*.07f;
      Trace(paint,0xe3a329,.0021f,17,u=>Foil(kind,side,r,Lerp(.05f,2.05f,u),.001f));
   }
   if(kind==0){
     Oval(paint,gold,V(side*.406f,-.23f,-.134f),.244f,.146f,1.176f,24);
     Patch(matte,ink,4,12,(u,v)=>Foil(0,side,.101f+u*.055f,Lerp(1.32f,2.035f,v),.01f));
     var tip=Foil(0,side,.997f,.12f);Oval(alloy,steel,tip,.056f,.032f,.095f);
     Oval(paint,side>0?0x07b67a:0xeb1a12,tip+V(.03f*side,.012f,0),.042f,.028f,.067f);
     Gear(side);
   }
 }
 // Painted numerals follow the local airfoil instead of floating on flat placards.
 void Mark(int kind,float sign){
   int[] masks={0x5b,0x07};
   float[,] strokes={{.04f,1,.96f,1},{1,.94f,1,.53f},{1,.47f,1,.06f},{.96f,0,.04f,0},{0,.06f,0,.47f},{0,.53f,0,.94f},{.04f,.5f,.96f,.5f}};
   for(int j=0;j<2;j++)for(int k=0;k<7;k++){
     if((masks[j]&(1<<k))==0)continue;
     float x=strokes[k,0],y=strokes[k,1],dx=strokes[k,2]-x,dy=strokes[k,3]-y;
     Patch(paint,kind==2?red:0x322d24,7,2,(u,v)=>{
       float q=(v-.5f),xx=j*1.42f+x+dx*u+(dx==0?q*.22f:0)-1.21f;
       float yy=y+dy*u+(dy==0?q*.11f:0);
       float r=kind==2?.327f+.313f*yy:.594f+.077f*xx;
       float chord=kind==2?.497f+xx*sign*.161f:.754f-yy*.544f;
       float a=Acos(1-2*chord);
       return Foil(kind,1,r,kind==2&&sign<0?2*PI-a:a,.0048f);
     });
   }
 }
 void Gear(float s){
   Vector3 wheel=V(1.153f*s,-1.13f,.53f);
   Tube(alloy,steel,V(.813f*s,-.29f,.453f),wheel,.059f,.05f);
   Tube(paint,gold,V(.81f*s,-.269f,.446f),Vector3.Lerp(V(.813f*s,-.29f,.453f),wheel,.68f),.083f,.072f);
   Tube(alloy,0x664f34,V(.6f*s,-.32f,-.145f),wheel,.024f);
   Oval(matte,rubber,wheel,.095f,.266f,.266f,28);
   Oval(alloy,steel,wheel,.109f,.146f,.146f,22);
   Oval(paint,red,wheel,.124f,.084f,.084f,16);
   Oval(paint,gold,wheel+V(0,.14f,-.065f),.149f,.198f,.408f,26);
   Oval(paint,red,wheel+V(0,.101f,-.062f),.15f,.048f,.385f,20);
 }
 void Rotor(){
   Oval(alloy,steel,Vector3.zero,.153f,.153f,.163f,24);
   Oval(paint,red,V(0,0,.098f),.15f,.15f,.191f,32);
   foreach(float s in new[]{1f,-1f}){
     foreach(int k in new[]{0,1,2}){
       float a=k==0?.063f:k==1?.88f:.915f,b=k==0?.88f:k==1?.915f:1;
       Patch(matte,k==0?ink:k==1?red:ivory,17,16,(u,v)=>{
         float r=Lerp(a,b,u),c=(.039f+.044f*Sin(r*PI))*Sqrt(1-Pow(r,23));
         float ang=.65f-.53f*r,dx=c*Sin(2*v*PI),dz=.014f*Cos(2*v*PI);
         return V(s*(dx*Cos(ang)+dz*Sin(ang)-.043f*r*r),r*s,dz*Cos(ang)-dx*Sin(ang));
       },true);
     }
   }
   Patch(mist,0x473624,1,96,(u,v)=>V(Cos(v*2*PI)*u,Sin(v*2*PI)*u,0),true,.074f);
 }
 // The teacher and pupil each have an open wrist under the cuff and one
 // welded hand surface. The left thumb crosses the throttle, whereas the
 // right hand curls around the vertical grip. Generated by SeatPilot.cjs.
 sealed class PalmMesh {
    public Vector3[] point;
    public float[] tone;
    public int[] index;
 }
 static PalmMesh[] palms;
 void Palm(int side,Vector3 hand,Vector3 wrist,int skin){
   if(palms==null){
     palms=new PalmMesh[2];
     using(var stream=new System.IO.BinaryReader(Cargo.Open(
                System.IO.Path.Combine(Application.streamingAssetsPath,"TrainerGrip.bytes")))){
       for(int k=0;k<2;k++){
          int nv=stream.ReadInt32(),ni=stream.ReadInt32();
          stream.ReadInt32();stream.ReadBytes(stream.ReadInt32());
          var a=palms[k]=new PalmMesh {point=new Vector3[nv],tone=new float[nv],index=new int[ni]};
          for(int j=0;j<nv;j++){
             a.point[j]=V(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
             stream.ReadInt32();a.tone[j]=.56f+.44f*stream.ReadByte()/255f;
             stream.ReadByte();stream.ReadUInt16();
          }
          for(int j=0;j<ni;j++)a.index[j]=stream.ReadUInt16();
       }
     }
   }
   var mesh=palms[side];int start=p.Count;
   var center=hand+(side==0?V(.009f,.015f,.005f):V(-.023f,0,-.004f));
   var direction=Quaternion.FromToRotation(Vector3.back,(wrist-center).normalized);
   for(int j=0;j<mesh.point.Length;j++){
      var q=mesh.point[j];
      float bend=Ease(-q.z,.042f,.094f);
      var near=side==0?V(0,.027f,q.z):V(.027f,0,q.z);
      var b=Vector3.Lerp(center+q,center+direction*(q-near+Vector3.forward*q.z),bend);
      p.Add(b);var c=C(skin)*mesh.tone[j];c.a=1;col.Add(c);uv.Add(new Vector2(q.x,q.z));
   }
   foreach(var j in mesh.index)indices[skinMat].Add(start+j);
 }
 // All tailoring follows the seated figure's trunk and the bend of each elbow.
 // One continuous closed surface, including both sleeves and both cuffs.
 // Blend weights originate from the same signed field as the rest contour.
 // A shoulder and its adjacent chest panel therefore share vertex indices.
 static Vector3[] suit;
 static float[] tone,armShare,station;
 static int[] suitIndex;
 void Jacket(int cloth){
   if(suit==null){
     using(var r=new System.IO.BinaryReader(Cargo.Open(System.IO.Path.Combine(Application.streamingAssetsPath,"TrainerSuit.bytes")))){
       int n=r.ReadInt32(),nt=r.ReadInt32();
       suit=new Vector3[n];tone=new float[n];armShare=new float[n];station=new float[n];
       suitIndex=new int[nt];
       for(int j=0;j<n;j++){
         suit[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
         tone[j]=r.ReadSingle();armShare[j]=r.ReadSingle();station[j]=r.ReadSingle();
       }
       for(int j=0;j<nt;j++)suitIndex[j]=r.ReadInt32();
     }
   }
   var dye=C(cloth);
   for(int j=0;j<suit.Length;j++){
     var a=suit[j];p.Add(a);var c=dye*tone[j];c.a=1;col.Add(c);
     uv.Add(new Vector2(a.x+a.z*.4f,a.y+a.z*.33f)*6);
   }
   indices[fabric].AddRange(suitIndex);
 }
 // Continue the actual CC0 skin under the collar. Existing speech, gaze and
 // lid blend shapes keep their indices. The source portrait is never edited.
 static void TuckNeck(Portrait face){
    var m=UnityEngine.Object.Instantiate(face.skin.sharedMesh);
    var p=m.vertices;
    var shift=new Vector3[p.Length];
    for(int i=0;i<p.Length;i++){
      var v=p[i];
      float w=(1-Ease(v.y,-.016f,.017f))*(1-Ease(v.z,.042f,.062f));
      shift[i]=V(-v.x*.18f,-.054f,-v.z*.17f)*w;
    }
    int n=m.blendShapeCount;
    m.AddBlendShapeFrame("Collar fit",100,shift,null,null);
    face.skin.sharedMesh=m;face.skin.SetBlendShapeWeight(n,100);
 }
 Transform Uniform(bool senior,float z,float lift,Actor actor){
   int cloth=senior?0x70412b:0x416277, light=senior?0x995e3b:0x68889a, piping=senior?0x442719:0x273f51;
   int belt=senior?0xc4a573:0xb7aa8b, skin=senior?0xbc7954:0xdd9872;
   Vector3 B(float x,float y,float zz)=>V(x,y-.28f,zz);
   Jacket(cloth);
   Vector3 Coat(float h,float a,float d=0){
      float cap=Ease(h,.796f,.996f);
      float w=.154f+.042f*h+.009f*Sin(PI*h)-.114f*cap;
      float depth=.102f+.04f*Sin(PI*h)-.023f*cap;
      return B((w+d)*Sin(a),.208f+.434f*h,(depth+d)*Cos(a)-.018f*h);
   }
   // Double-faced rolled collar. The outer stand, lip and dark lining fold
   // down over the actual neck rather than ending on an exposed cylinder.
   Vector3 Collar(float t,float a){
      float front=.5f+.5f*Cos(a);
      float bend=PI*Clamp01((t-.51f)/.19f);
      float r=.088f-.0115f*Ease(t,0,.54f)-.0065f*(1-Cos(bend));
      float curve=.671f-.024f*Pow(front,3)+.003f*Cos(3*a);
      float h=Lerp(.588f,curve,Min(t/.51f,1))+.0055f*Sin(bend)-.038f*Clamp01((t-.7f)/.3f);
      return B(r*Sin(a),h,(r-.004f)*Cos(a)-.012f);
   }
   Patch(fabric,piping,30,68,(u,v)=>Collar(u,v*PI*2),true);
   Patch(fabric,senior?0x845339:0x496679,12,68,(u,v)=>Collar(u*.489f,v*PI*2)+V(.0009f*Sin(v*PI*2),0,.0009f*Cos(v*PI*2)),true);
   // A recessed zipper ends under two folded front lapels.
   for(int i=0;i<2;i++){
     float s=i==0?-1:1;
     Vector3 Lapel(float u,float v){
       float y=.523f+.095f*u+.024f*v*(.5f-u);
       return Coat((y-.208f)/.434f,s*(.027f+.47f*u+.398f*v),.0075f+.007f*Sin(PI*v));
     }
     Patch(fabric,light,16,10,Lapel);
     Patch(fabric,piping,16,2,(u,v)=>Lapel(u,.03f*v)+V(0,0,.0008f));
     Patch(fabric,piping,28,3,(u,v)=>Coat(.037f+.704f*u,s*(.024f+.035f*v),.005f));
     Vector3 Belt(float u,float v){
        float x=.035f+.087f*Sin(Min(1,u/.695f)*PI*.5f)+.046f*(v-.5f);
        float y=.225f+.349f*Min(1,u/.686f);
        float h=(y-.208f)/.434f;
        float w=.154f+.042f*h+.009f*Sin(PI*h)-.114f*Ease(h,.796f,.996f);
        var a=Coat(h,s*Asin(Clamp(x/w,-.94f,.94f)),.011f+.002f*Sin(v*PI));
        if(u<=.686f)return a;
        float arc=PI*Clamp01((u-.686f)/.314f);
        return B(s*x,.574f+(.054f-.008f*v)*Sin(arc),-.017f+(.104f-.009f*v)*Cos(arc));
     }
     Patch(fabric,belt,53,8,Belt);
     foreach(float v in new[]{.025f,.95f})Patch(fabric,0x8c7449,51,1,(u,k)=>Belt(u,v+.021f*k)+V(0,.00045f,.00065f));
     foreach(float u in new[]{.369f,.42f,.456f})Trace(alloy,steel,.0045f,8,v=>Belt(u,v)+V(0,0,.005f));
     foreach(float v in new[]{0f,1f})Trace(alloy,steel,.0038f,6,u=>Belt(.369f+.087f*u,v)+V(0,0,.005f));
     var shoulder=B(s*.154f,.532f,-.028f);var elbow=B(s*.247f,.311f,.082f);
     var hand=i==1?B(.023f,.359f,.296f):B(-.296f,.298f,.316f);
     var arm=i==0?actor.left:actor.right;
     arm.first=arm.palm=p.Count;arm.shoulder=shoulder;arm.elbow=elbow;arm.hand=hand;
     Palm(i,hand,Vector3.Lerp(elbow,hand,.829f),skin);
     arm.last=p.Count;
   }
   Trace(alloy,0xbb9568,.0036f,27,u=>Coat(.048f+.69f*u,0,.0044f));
   Tube(alloy,steel,Coat(.678f,0,.008f),Coat(.731f,0,.008f),.006f);
   actor.wire=p.Count;
   Trace(matte,rubber,.0033f,51,u=>B(-.116f-.085f*Sin(u*PI),.775f-.418f*u,-.019f+.142f*Sin(u*2.6f)+.003f*Sin(u*82)));
   return Finish(senior?"Instructor · leather flight jacket":"Student · cotton coveralls",V(0,lift+.28f,z),true,actor);
 }
 void Cockpit(bool senior,float z,float lift){
   Vector3 d=V(0,lift,z);
   Oval(fabric,leather,d+V(0,.292f,-.155f),.242f,.341f,.096f,18);
   Oval(fabric,0x442619,d+V(0,.543f,-.162f),.17f,.123f,.093f);
   foreach(float s in new[]{1f,-1f}){
     // A bent continuous leg profile carries the trouser seam over the knee.
     Vector3 Leg(float t,float a){
       float bend=Ease(t,.49f,.825f),ankle=Ease(t,.72f,1);
       float z=Lerp(.027f,.476f,t)+.06f*Sin(PI*t);
       float y=.147f+.065f*Sin(PI*t)-.208f*ankle;
       float r=.087f-.031f*t+.0029f*Sin(36*t+2*Cos(a*2))+.002f*Cos(5*a+3*t);
       return d+V(.116f*s+.017f*s*Sin(PI*t)+r*Cos(a),y+r*Sin(a)*Cos(bend*1.28f),z+r*Sin(a)*Sin(bend*1.28f));
     }
     Patch(fabric,senior?0x584a36:0x335166,46,25,(u,v)=>Leg(u,2*PI*v),true);
     Trace(fabric,senior?0x483824:0x253549,.0013f,42,u=>Leg(u,s>0?.135f:PI-.135f));
     Trace(fabric,0xad8061,.004f,32,u=>d+V(s*.23f*Sin(2*PI*u),.298f+.308f*Cos(2*PI*u),-.118f));
   }
   var panel=d+V(0,.318f,.46f);
   Oval(matte,ink,panel,.338f,.176f,.049f,24);
   for(int j=0;j<9;j++){
     int row=j<5?0:1;float x=(((j<5?j:j-5))-(row==0?2:1.5f))*.094f;
     var top=panel+V(x,.053f-row*.089f,-.047f);
     Oval(alloy,0x958366,top,.041f,.041f,.012f,14);
     Oval(matte,rubber,top+V(0,0,-.006f),.037f,.037f,.012f,14);
     for(int k=0;k<8;k++){
       var b=V(Sin(k*PI*.25f),Cos(k*PI*.25f),0);
       Tube(matte,ivory,top+b*.026f+V(0,0,-.019f),top+b*.033f+V(0,0,-.019f),.0014f,-1,4);
     }
     Tube(matte,ivory,top+V(0,0,-.02f),top+V(.025f*Cos(j*4),.025f*Sin(j*4),-.02f),.0018f,-1,5);
   }
 }
 // Four independent bones per arm. Each target is expressed in aircraft space,
 // so the fingers stay wrapped around the lever when the torso twists or dives.
 sealed class Arm {
   public int first,palm,last,slot;
   public Vector3 shoulder,elbow,hand;
   public Transform lever,clavicle,upper,lower,grip;
   Vector3 gripOffset;
   float humerus,forearm;
   public void Bind(Actor owner,Transform[] bones,int index){
     slot=index;string side=index==2?"Left ":"Right ";
     clavicle=bones[index]=owner.Bone(side+"clavicle",shoulder);
     upper=bones[index+1]=owner.Bone(side+"upper arm",shoulder);
     lower=bones[index+2]=owner.Bone(side+"forearm",elbow);
     grip=bones[index+3]=owner.Bone(side+"hand",hand);
     humerus=(shoulder-elbow).magnitude;forearm=(hand-elbow).magnitude;
     gripOffset=owner.seat+hand-lever.localPosition;
   }
   public void Weigh(Vector3[] vertices,BoneWeight[] w){
     for(int j=first;j<last;j++){
       var q=vertices[j];float d=(hand-q).magnitude;
       float bend=((q-shoulder).magnitude-d)-(humerus-forearm);
       float joint=Ease(bend,-.099f,.103f);
       float wrist=j>=palm?1:1-Ease(d,.051f,.102f);
       float shoulderCap=1-Ease((shoulder-q).magnitude,.033f,.116f);
       w[j]=new BoneWeight{boneIndex0=slot+1,boneIndex1=slot+2,boneIndex2=slot+3,boneIndex3=slot,
         weight0=(1-wrist)*(1-joint)*(1-shoulderCap),weight1=joint*(1-wrist),weight2=wrist,
         weight3=shoulderCap*(1-joint)*(1-wrist)};
     }
   }
   public void Reach(Transform body,Vector3 shrug,float flare){
     var inv=Quaternion.Inverse(body.localRotation);
     var h=inv*(lever.localPosition+lever.localRotation*gripOffset-body.localPosition);
     Vector3 s=shoulder+shrug,axis=(h-s).normalized;
     float reach=Vector3.Distance(s,h);
     // Scapular glide on extended reaches. The elbow keeps a small reserve of bend.
     s+=axis*Max(0,reach-humerus-forearm+.017f);
     reach=Max(.05f,Vector3.Distance(s,h));
     float along=(reach*reach+humerus*humerus-forearm*forearm)/(2*reach);
     float radius=Sqrt(Max(0,humerus*humerus-along*along));
     var guide=elbow-(shoulder+hand)*.5f+V(Sign(shoulder.x)*flare,-.008f,0);
     var e=s+axis*along+Vector3.ProjectOnPlane(guide,axis).normalized*radius;
     clavicle.localPosition=upper.localPosition=s;
     lower.localPosition=e;grip.localPosition=h;
     upper.localRotation=Quaternion.FromToRotation(elbow-shoulder,e-s);
     lower.localRotation=Quaternion.FromToRotation(hand-elbow,h-e);
     grip.localRotation=inv*lever.localRotation;
   }
 }
 sealed class Actor {
    public Transform body,head,neck;
    public Vector3 seat;
    public Portrait real;
    public Arm left=new Arm(),right=new Arm();
    public int wire;
    public void Expression(float speak,float shut,float look,float worry){real.Act(speak,shut,look,worry);}
    static void Rank(ref float a,ref float b,ref int i,ref int j){
      if(a>=b)return;
      float q=a;a=b;b=q;int k=i;i=j;j=k;
    }
    public Transform Bone(string name,Vector3 at){
      var tr=new GameObject(name).transform;tr.SetParent(body,false);tr.localPosition=at;return tr;
    }
    public void Skin(Transform root,Mesh mesh,Material[] materials){
      body=root;seat=root.localPosition;
      var bones=new Transform[10];bones[0]=body;bones[1]=neck=Bone("Neck",V(0,.389f,0));
      left.Bind(this,bones,2);right.Bind(this,bones,6);
      var bind=new Matrix4x4[bones.Length];bind[0]=Matrix4x4.identity;
      for(int i=1;i<bind.Length;i++)bind[i]=Matrix4x4.Translate(-bones[i].localPosition);
      var points=mesh.vertices;var weights=new BoneWeight[points.Length];
      for(int j=0;j<points.Length;j++){
        Vector3 q=points[j];int k=q.x<0?2:6;
        float mix=Ease(Abs(q.x),.031f,.165f)*Ease(q.y,.037f,.248f);
        if(j<suit.Length){
           // The arm part of each weight transitions smoothly into the
           // shoulder yoke. Gaps cannot open since no vertices are duplicated.
           float share=armShare[j],t=station[j];
           float lift=Ease(t,.106f,.39f);
           float fore=Ease(t,.497f,.704f),cuff=Ease(t,.876f,1)*.52f;
           float clavicle=(1-share)*mix+share*(1-lift);
           float a=share*lift;
           if(fore<.999f)
              weights[j]=new BoneWeight{boneIndex0=0,boneIndex1=k,boneIndex2=k+1,boneIndex3=k+2,
                    weight0=(1-share)*(1-mix),weight1=clavicle,weight2=a*(1-fore),weight3=a*fore};
           else
              weights[j]=new BoneWeight{boneIndex0=0,boneIndex1=k,boneIndex2=k+2,boneIndex3=k+3,
                    weight0=(1-share)*(1-mix),weight1=clavicle,weight2=a*(1-cuff),weight3=a*cuff};
           continue;
        }
        if(j>=wire){k=1;mix=Ease(q.y,.267f,.48f);}
        else if(q.y>.32f&&Abs(q.x)<.091f)mix*=1-Ease(q.y,.32f,.354f);
        weights[j]=new BoneWeight{boneIndex0=0,boneIndex1=k,weight0=1-mix,weight1=mix};
      }
      left.Weigh(points,weights);right.Weigh(points,weights);
      // Unity expects influences ordered by descending weight. Lower skinning
      // quality can then retain only the strongest joints without losing hands.
      for(int j=0;j<weights.Length;j++){
        var w=weights[j];float a=w.weight0,b=w.weight1,c=w.weight2,d=w.weight3;
        int v0=w.boneIndex0,v1=w.boneIndex1,v2=w.boneIndex2,v3=w.boneIndex3;
        Rank(ref a,ref b,ref v0,ref v1);Rank(ref c,ref d,ref v2,ref v3);
        Rank(ref a,ref c,ref v0,ref v2);Rank(ref b,ref d,ref v1,ref v3);
        Rank(ref b,ref c,ref v1,ref v2);
        weights[j]=new BoneWeight{boneIndex0=v0,boneIndex1=v1,boneIndex2=v2,boneIndex3=v3,
            weight0=a,weight1=b,weight2=c,weight3=d};
      }
      mesh.bindposes=bind;mesh.boneWeights=weights;
      var r=root.gameObject.AddComponent<SkinnedMeshRenderer>();
      r.bones=bones;r.rootBone=root;r.sharedMesh=mesh;r.sharedMaterials=materials;
      r.localBounds=new Bounds(V(0,.153f,.077f),V(1.25f,1.2f,1.15f));
      r.quality=SkinQuality.Bone4;r.shadowCastingMode=ShadowCastingMode.TwoSided;
    }
    public void Drive(Quaternion stick,Quaternion power,float lift,float shoulders,float brace,float recoil){
      right.lever.localRotation=stick;left.lever.localRotation=power;
      neck.localRotation=head.localRotation;neck.localPosition=head.localPosition;
      float effort=brace*.017f;
      left.Reach(body,V(-effort*.41f,lift-shoulders,.005f*recoil+effort*.71f),.014f*brace);
      right.Reach(body,V(effort*.54f,lift+shoulders,.009f*recoil+effort),.018f*brace+.009f*recoil);
    }
 }
 void Levers(Actor a,float z,float lift){
   var d=V(0,lift,z);
   // Both stations share the same commanded angular displacement.
   Tube(alloy,steel,Vector3.zero,V(0,.271f,.174f),.018f,-1,15);
   Oval(matte,ink,Vector3.zero,.045f,.045f,.045f);
   Tube(matte,rubber,V(0,.265f,.174f),V(0,.378f,.163f),.024f,-1,18);
   for(int j=0;j<8;j++){
     var q=V(0,.277f+j*.012f,.173f-j*.00117f);
     Tube(matte,0x373737,q,q+V(0,.0031f,-.0003f),.0257f,-1,16);
   }
   Oval(alloy,red,V(0,.378f,.163f),.016f,.012f,.017f);
   a.right.lever=Finish("Control column",d+V(0,.035f,.124f));
   Tube(alloy,steel,Vector3.zero,V(.027f,.19f,.043f),.018f,-1,13);
   Oval(matte,rubber,V(.027f,.204f,.045f),.032f,.031f,.028f);
   a.left.lever=Finish("Throttle",d+V(-.314f,.109f,.276f));
 }
 Actor Head(bool senior,float z,float lift){
   int skin=senior?0xd89a75:0xe6ac87,hair=senior?0xc9c2b3:0x38271e;
   Actor a=new Actor();Levers(a,z,lift);a.body=Uniform(senior,z,lift,a);
   a.head=new GameObject(senior?"Instructor · aft":"Student · front").transform;
   a.head.SetParent(a.body,false);a.head.localPosition=V(0,.389f,0);
   Transform Piece(string name,bool live=false){
      var tr=Finish(name,Vector3.zero,live);tr.SetParent(a.head,false);return tr;
   }
   a.real=new Portrait(a.head,senior?"mentor":"pilot");
   TuckNeck(a.real);
   if(senior){
     foreach(float s in new[]{-1f,1f}){
       Vector3 Lens(float r,float t)=>V(s*(.034f+.028f*r*Cos(t)),.126f+.0215f*r*Sin(t),.118f-.006f*r*Cos(t));
       Trace(alloy,0x82613c,.00157f,40,u=>Lens(1,2*PI*u));
       Patch(mist,0x9ed8e2,1,32,(u,v)=>Lens(u,v*2*PI),true,.073f);
       Tube(alloy,0x806139,Lens(1,0),V(s*.086f,.141f,.008f),.0018f);
       Oval(alloy,0xe6cb98,Lens(1,0),.003f,.003f,.003f);
     }
     Trace(alloy,0xa27e46,.00191f,10,u=>V(.012f*Cos(u*PI),.132f+.004f*Sin(u*PI),.124f));
     Piece("Wire spectacles");
   }
   for(int i=0;i<2;i++){
     float s=i==0?-1:1;
     // Cushioned earpieces, plated earcup, spring arms and padded band.
     Oval(matte,rubber,V(s*.095f,.117f,.003f),.025f,.065f,.054f,20);
     Oval(alloy,steel,V(s*.111f,.117f,.003f),.021f,.059f,.048f,20);
     Oval(matte,0x3d453a,V(s*.12f,.117f,.003f),.024f,.054f,.044f,20);
     Oval(alloy,0x918664,V(s*.144f,.117f,.003f),.004f,.012f,.012f);
     Tube(alloy,steel,V(s*.143f,.117f,.003f),V(s*.106f,.208f,-.005f),.0043f);
   }
   for(int j=0;j<3;j++)Trace(matte,0x30251b,.007f,24,u=>V(.118f*Cos(u*PI),.133f+.128f*Sin(PI*u),-.012f+j*.011f));
   Trace(alloy,0x44463f,.0034f,20,u=>V(-.127f+.099f*u*u,.096f-.046f*Sin(u*1.96f),.005f+.136f*Sin(1.57f*u)));
   Oval(matte,ink,V(-.028f,.053f,.139f),.016f,.009f,.009f);
   Piece("Headset · intercom");return a;
 }
 public Trainer(){
   obj=new GameObject("Two-seat civilian trainer · 27");
   if(stock==null||!stock[0]){
     stock=new Material[8];string[] names={"Sunflower enamel","Brushed alloy","Rubber and graphite","Cotton canvas","Perspex","Propeller haze","Skin · warm bounce","Cornea"};
     for(int i=0;i<8;i++){
       var m=stock[i]=Hangar.ShaderMat((i==glass||i==mist)?"Glazing":"Armor");
       m.name=names[i];m.SetColor("_Tint",Color.white);m.SetFloat("_Cull",0);
       m.SetFloat("_Metal",i==alloy?.77f:i==paint?.09f:0);
       m.SetFloat("_Gloss",i==alloy?.73f:i==paint?.55f:.16f);
       if(i==skinMat)m.SetFloat("_Unlit",.148f);
       if(i==eyeMat){m.SetFloat("_Gloss",.46f);m.SetFloat("_Unlit",.22f);}
       if(i==glass)m.SetFloat("_Glass",1);
     }
   }
   for(int j=0;j<indices.Length;j++)indices[j]=new List<int>();
   Body();Hood();
   foreach(float side in new[]{1f,-1f}){Wing(0,side);Wing(1,side);}
   Wing(2,1);Mark(2,1);Mark(2,-1);Mark(0,1);
   Tube(alloy,steel,V(0,.048f,-3.693f),V(0,-.17f,-4.036f),.024f);
   Oval(matte,rubber,V(0,-.187f,-4.035f),.049f,.113f,.113f,16);
   Oval(alloy,steel,V(0,-.187f,-4.035f),.064f,.052f,.052f);
   Cockpit(false,.30f,0);Cockpit(true,-.72f,.02f);
   Finish("Airframe · cabin · occupants",Vector3.zero);
   pupil=Head(false,.30f,0);coach=Head(true,-.72f,.02f);
   Rotor();prop=Finish("Two-blade variable pitch",V(0,.07f,2.84f));
   p.TrimExcess();uv.TrimExcess();col.TrimExcess();seam.TrimExcess();foreach(var a in indices)a.TrimExcess();
   SpeechEnvelope();Pose(0,0);
 }
 // Use the local mono/stereo recording itself. The clip is imported as
 // DecompressOnLoad. The fallback preserves the beats in muted preview builds.
 void SpeechEnvelope(){
   var clip=Resources.Load<AudioClip>("Homecoming");
   if(!clip||clip.loadState!=AudioDataLoadState.Loaded)return;
   int stride=Max(1,clip.frequency/35)*clip.channels;
   float[] wave=new float[clip.samples*clip.channels];
   if(!clip.GetData(wave,0))return;
   voice=new float[wave.Length/stride];
   for(int j=0;j<voice.Length;j++){
     float power=0;
     for(int i=0;i<stride;i++){float sample=wave[j*stride+i];power+=sample*sample;}
     voice[j]=Clamp01((Sqrt(power/stride)-.007f)*5.8f);
   }
 }
 static float Ease(float t,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,t));
 static float Cue(float t,float start,float end,float fade=.16f)=>Ease(t,start,start+fade)*(1-Ease(t,end-fade,end));
 static float Blink(float t,float at)=>Cue(t,at-.083f,at+.135f,.098f);
 float Mouth(float t){
   if(voice==null||voice.Length<4)return .45f+.31f*Sin(25*t)+.14f*Cos(44*t);
   float index=Clamp((t+.041f)*35,1,voice.Length-3);int k=(int)index;
   return Lerp(voice[k-1]*.25f+voice[k]*.5f+voice[k+1]*.25f,voice[k]*.25f+voice[k+1]*.5f+voice[k+2]*.25f,index-k);
 }
 // Explicit functions of story time make pauses and editorial cuts reproduce
 // the same pose. Saccades precede the neck, then the shoulders catch up.
 static float Focus(float t,float on,float off,float arrive,float depart){
   return Ease(t,on,on+arrive)*(1-Ease(t,off,off+depart));
 }
 static float Sight(float t,float on,float off,float arrive,float depart){
   float fast=Focus(t+.156f,on,off,.065f,.075f);
   float slow=Focus(t,on,off,arrive,depart);
   return fast-.75f*slow;
 }
 static float Gust(float t)=>Sin(t*3.7f)+.5f*Cos(t*7.62f);
 static float Rebound(float t,float at,float hz=2.35f){
   float d=t-at;return d<0?0:Exp(-4.4f*d)*Sin(d*hz*2*PI);
 }
 static float Bump(float t){
   return .6f*Rebound(t,13.42f)+Rebound(t,16.23f)-.93f*Rebound(t,17.49f)
         +Rebound(t,18.62f)+1.32f*Rebound(t,20.08f)-1.59f*Rebound(t,21.01f,1.85f)+Rebound(t,23.77f);
 }
 static float Accel(float t)=>.54f*Gust(t)-.19f*Gust(t-.186f)+.69f*Bump(t);
 static float Breath(float t)=>.61f*Sin(t*1.95f)+.32f*Sin(t*2.75f-.31f)+.07f*Cos(t*4.4f);
 public void Pose(float seconds,float strain){
   float t=seconds,a=Clamp01(strain),v=Mouth(t);
   prop.localRotation=Quaternion.AngleAxis(19f-t*7560f,Vector3.forward);
   float teach=Cue(t,6.7f,9.39f),reply=Cue(t,9.86f,12.66f),help=Cue(t,13,18.1f),save=Cue(t,18.25f,24.04f),safe=Cue(t,24.39f,28.03f);
   float tutor=v*(teach*.64f+save),student=v*(reply*.68f+help+safe*.89f);
   // Linked controls. Student overcorrects, instructor takes up pressure and
   // holds aft stick through the pull-out. The throttle follows the left hand.
   float answer=Focus(t,9.32f,10.41f,.32f,.4f),handover=Ease(t,18.23f,18.77f);
   float struggling=a*(1-handover),recover=Focus(t,18.38f,23.42f,.83f,1.36f);
   float stickX=1.42f*Sin(t*.95f)+2.97f*answer+struggling*(7.6f*Sin(3.55f*t)-4*Cos(5.86f*t))
                 -recover*(12+2.4f*Gust(t-.3f))+a*4*Bump(t-.21f);
   float stickZ=1.8f*Cos(t*1.34f)+3*Focus(t,11.05f,12.44f,.47f,.54f)
                +struggling*(12*Sin(3.02f*t)+5*Sin(7*t))+a*handover*(12*Sin((t-13)*.79f)-3.8f*Gust(t-.23f));
   var stick=Quaternion.Euler(Clamp(stickX,-15,10),0,Clamp(stickZ,-15,15));
   var throttle=Quaternion.Euler(3*answer-6*Focus(t,13.28f,18.32f,.62f,.24f)+11*recover+1.7f*a*Sin(4.4f*t),0,0);

   // Instructor checks the controls, gives the handover, then watches the
   // pupil. Short affirmative nods coincide with the two halves of his line.
   float look=Focus(t,6.35f,8.99f,.45f,.53f),check=Focus(t,5.93f,6.34f,.27f,.33f);
   float listen=Focus(t,9.65f,11.84f,.44f,.43f),order=Focus(t,18.25f,19.32f,.27f,.34f);
   float call=Focus(t,19.79f,20.87f,.31f,.27f),glance=Focus(t,19.27f,19.84f,.18f,.26f);
   float nod=6.5f*Rebound(t,6.98f,1.46f)+9.2f*Rebound(t,8.46f,1.39f)+8*Rebound(t,18.65f,1.65f)+9*Rebound(t,20.43f);
   float inhale=Focus(t,6.12f,6.83f,.38f,.53f)+Focus(t,17.82f,18.52f,.48f,.44f)+.73f*Focus(t,19.51f,20.17f,.28f,.43f);
   float breath=Breath(t+.39f),load=a*Accel(t-.087f),lag=a*Accel(t-.192f),jerk=a*Bump(t-.13f);
   float turn=Focus(t,6.53f,8.97f,.48f,.66f);
   coach.body.localPosition=coach.seat+V(.006f*turn+.012f*load,.002f*breath-.011f*load,.008f*recover+.006f*jerk);
   coach.body.localRotation=Quaternion.Euler(.7f*breath+2.8f*turn+4.5f*a+2.4f*order-3.6f*load-3*recover,
      7*turn+3.2f*listen+7*call+4*order+2.5f*jerk,-2.3f*turn-4.3f*load+3*call);
   coach.head.localPosition=V(.002f*look,.389f+.002f*breath-.005f*lag,.004f*look+.005f*order-.003f*lag);
   coach.head.localRotation=Quaternion.Euler(1.5f+8.2f*check+nod+2*listen+11*glance-3*order-3.1f*tutor-4.3f*lag+2*load,
      2.8f*Sin(t*.91f)+22*look+11*listen+25*order+28*call+8.6f*a-8*glance+4.7f*lag,
      -3.7f*look+3.4f*Focus(t,7.53f,8.3f,.39f,.42f)+4.5f*lag-2.3f*jerk+2*call);
   float b1=Blink(t,6.28f)+Blink(t,8.28f)+Blink(t,12.24f)+Blink(t,16.6f)+Blink(t,19.68f)+Blink(t,21.14f)+Blink(t,24.6f);
   float g1=Sight(t,6.35f,8.99f,.45f,.53f)+Sight(t,9.65f,11.84f,.44f,.43f)+Sight(t,18.25f,19.32f,.27f,.34f)
            +Sight(t,19.79f,20.87f,.31f,.27f)-.56f*glance-.42f*Cue(t,7.49f,7.87f,.055f)-.26f*lag;
   coach.Expression(tutor,b1,g1,.24f*teach+.69f*a+.29f*tutor+.15f*glance);
   coach.Drive(stick,throttle,.004f*breath+.009f*inhale+.004f*tutor-.006f*load,
       .009f*turn+.007f*jerk-.008f*order+.006f*call,Clamp01(.35f*a+recover+.35f*tutor),load+.6f*call);

   // The pupil turns over his left shoulder, nods, checks the panel, then
   // spots the waterspout. His upper body is less braced and rebounds later.
   float ack=Focus(t,9.31f,10.4f,.57f,.44f),panel=Focus(t,10.82f,11.45f,.34f,.31f);
   float scan=Focus(t,11.59f,13.43f,.62f,.28f),alarm=Focus(t,12.56f,14.82f,.26f,.61f);
   float flinch=Rebound(t,12.63f,1.51f)+.83f*Rebound(t,17.43f)+Rebound(t,21.23f,1.72f);
   float yes=12.3f*Rebound(t,9.93f,1.54f)+6.7f*Rebound(t,11.76f,1.49f);
   float glanceBack=Focus(t,18.86f,19.69f,.35f,.41f),twist=Focus(t,9.52f,10.59f,.46f,.51f);
   float chest=Breath(t*1.13f-1.72f)+a*.56f*Sin(t*5.29f);
   float shock=a*Accel(t-.164f),drift=a*Accel(t-.302f),knock=a*Bump(t-.19f);
   pupil.body.localPosition=pupil.seat+V(-.009f*twist+.014f*shock,.0025f*chest-.012f*shock,.009f*panel-.011f*flinch);
   pupil.body.localRotation=Quaternion.Euler(1+.64f*chest+3.4f*panel+3*scan+5*struggling-3.4f*flinch-4.5f*shock,
      -9*twist-6*scan-8*glanceBack+3.6f*shock,3*twist+3.1f*alarm-5.4f*shock+2.7f*knock);
   pupil.head.localPosition=V(-.003f*scan,.389f+.0025f*chest-.006f*drift,.005f*panel-.004f*flinch);
   pupil.head.localRotation=Quaternion.Euler(1+yes+10.9f*panel+2*scan-4.8f*student-7.8f*flinch-4.7f*drift+2.9f*shock,
      -46*ack-27*scan-14*alarm-34*glanceBack+4.6f*drift+3*Sin(1.16f*t),2*ack-3*panel+4*scan+6*drift-3*knock);
   float b2=Blink(t,5.5f)+Blink(t,9.36f)+Blink(t,10.78f)+Blink(t,12.48f)+Blink(t,15.28f)+Blink(t,17.53f)+Blink(t,20.23f)+Blink(t,25.53f);
   float g2=-Sight(t,9.31f,10.4f,.57f,.44f)-Sight(t,11.59f,13.43f,.62f,.28f)-Sight(t,18.86f,19.69f,.35f,.41f)
      -.49f*Cue(t,10.03f,10.25f,.052f)-.55f*alarm-.23f*drift;
   pupil.Expression(student,b2,g2,.22f*reply+.54f*alarm+.86f*a+.24f*student);
   pupil.Drive(stick,throttle,.004f*chest+.009f*alarm+.005f*student-.008f*shock,
      -.01f*twist-.007f*scan+.011f*knock+.005f*struggling,.5f*alarm+.65f*struggling+.3f*a,shock+flinch);
 }
}

