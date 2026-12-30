using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public class ActionFX{
 public GameObject obj;Mesh mesh;Camera cam;
 List<Vector3> pos=new List<Vector3>();List<Color> colors=new List<Color>();List<Vector4> uv=new List<Vector4>();List<int> tris=new List<int>();
 Vector3 eye,r,u,f;
 public static float N(float x)=>Repeat(Sin(x*12.9898f+17.52f)*4171.12f,1);
 public static Color Fire=new Color(4.7f,1.32f,.165f,1),Flare=new Color(5.5f,3.2f,1.21f,1);
 public ActionFX(Camera camera){
    cam=camera;obj=new GameObject("Tracer, spray and plume batches");
    mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.MarkDynamic();
    obj.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=Hangar.ShaderMat("Spray");mr.shadowCastingMode=ShadowCastingMode.Off;
 }
 public void Begin(){
    pos.Clear();uv.Clear();colors.Clear();tris.Clear();eye=cam.transform.position;r=cam.transform.right;u=cam.transform.up;f=cam.transform.forward;Shader.SetGlobalVector("_Explosion",Vector4.zero);
 }
 void Quad(Vector3 p,Vector3 x,Vector3 y,Color c,float seed,float mode){
    if(c.a<.005f||Vector3.Dot(p-eye,f)<-y.magnitude)return;
    int n=pos.Count;pos.Add(p-x-y);pos.Add(p+x-y);pos.Add(p+x+y);pos.Add(p-x+y);
    uv.Add(new Vector4(-1,-1,seed,mode));uv.Add(new Vector4(1,-1,seed,mode));uv.Add(new Vector4(1,1,seed,mode));uv.Add(new Vector4(-1,1,seed,mode));
    for(int j=0;j<4;j++)colors.Add(c);
    tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
 }
 public void End(){
    mesh.Clear(false);mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
    mesh.bounds=new Bounds(eye,Vector3.one*40000);
 }
 public void Glow(Vector3 p,float s,Color c,float a=1){c.a=a;Quad(p,r*s,u*s,c,0,1);}
 public void Smoke(Vector3 p,float w,float h,Color c,float seed){Quad(p,r*w,u*h,c,seed,0);}
 public void Beam(Vector3 p,Vector3 q,float w,Color c){
   Vector3 y=(p-q)*.5f;var x=Vector3.Cross(y,p-eye).normalized;Quad((p+q)*.5f,x*Max(w,(p-eye).magnitude*.00072f),y,c,0,2);
 }
 public void Stack(Vector3 p,Vector3 wind,float scale,float time,bool fire,float seed){
    int count=fire?39:14;float lifetime=fire?17:8;
    for(int j=count-1;j>=0;j--){
      float a=Repeat(time/lifetime+j/(float)count,1);float n=N(j+seed);
      Vector3 pt=p+(wind+new Vector3(n*2-1,0,0))*a*lifetime+Vector3.up*scale*(fire?13:6)*Pow(a,.8f);
      pt+=r*((n-.5f)*scale*1.6f*(a+.3f))+u*((N(j*3+seed)-.5f)*scale*2*a);
      float s=(.7f+a*3+n*.53f)*scale,v=fire?.034f+n*.017f+a*.045f:.09f;
      Smoke(pt,s,s*1.1f,new Color(v,v*.97f,v*.93f,(1-a)*(fire?.76f:.26f)),j*7.4f+seed+a*1.31f);
    }
    if(fire)for(int j=0;j<12;j++){
      float a=Repeat(time*.83f+.781f*j,1),n=N(seed*27+j);Vector3 q=p+Vector3.up*(a*1.54f*scale)+wind*a*.4f+r*((n-.5f)*scale);
      Smoke(q,scale*(.46f-.27f*a),scale*.95f,new Color(4.7f-3.7f*a,.88f-.76f*a,.031f,(1-a)*.76f),n*432+a*3);
      Glow(q,scale*(.75f-a*.5f),Fire,.45f*(1-a));
    }
 }
 public void Burst(Vector3 p,float size,float a,bool spray=false,bool heavy=false){
   if(a<0||a>(heavy?17:5))return;
   if(spray){
     float h=Max(0,Min(1,a*2.5f)*(1-a/4));
     for(int j=0;j<20;j++){
       float n=N(j+.57f);Vector3 pt=p+r*((n-.5f)*size*1.53f*a)+Vector3.up*h*size*(j/7f);
       float s=(.42f+.22f*n)*size*(.76f+.26f*a);Smoke(pt,s,1.56f*s,new Color(.74f,.86f,.92f,h*.92f),j*33.6f+a);
     }return;
   }
   float t=heavy?a*.35f:a;
   if(t<(heavy?.17f:.7f))Glow(p,size*(2+6*t),Flare,1-t/(heavy?.17f:.7f));
   int count=heavy?145:14;
   for(int j=0;j<count;j++){
      float n=N(1.11f*j),k=N(78+j),l=N(153+j);
      float b=Max(0,t-.54f*k);float rad=size*(.33f+.41f*n+Sqrt(b)*.48f);
      Vector3 pt=p+new Vector3(n-.46f,l*1.55f,k-.5f)*size*Sqrt(b)*1.53f+Vector3.up*size*b*(heavy?1.15f:.64f);
      if(heavy&&j<58)pt=p+new Vector3(n-.5f,.18f*l,k-.5f)*size*1.02f*Sqrt(t)+Vector3.up*size*t*l*1.42f;
      float glow=Clamp01(1.7f-b*(1.95f-n)-l*.8f);
      Color c=Color.Lerp(new Color(.045f,.042f,.04f),new Color(3.1f+2*l,1.22f*glow+.093f,.036f),glow);
      c.a=(heavy?.91f:.76f)*Clamp01((5.9f-t)/3.4f)*Clamp01(b*9);Smoke(pt,rad,rad,c,n*350+b);
   }
   if(heavy){
      Shader.SetGlobalVector("_Explosion",new Vector4(p.x,p.y,p.z,15*Exp(-8*a)+.93f*Exp(-.73f*a)));
      for(int j=0;j<70;j++){
        float ang=j*2.39996f;float h=size*(.9f+N(j*3))*Sqrt(t);Vector3 pt=p+new Vector3(Cos(ang),.026f,Sin(ang))*h;
        Smoke(pt,size*.37f,size*.22f,new Color(.52f,.51f,.46f,Clamp01(1-t*.32f)*.8f),j+t*.7f);
      }
   }
 }
}
