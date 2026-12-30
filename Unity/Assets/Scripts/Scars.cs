using UnityEngine;
using static UnityEngine.Mathf;
using static ActionFX;

public partial class Sortie {
 Wreck splitHull;
 class Scorch {
    public Renderer[] skins;
    public Vector4[] spots=new Vector4[10];
    public int count;
    public MaterialPropertyBlock block=new MaterialPropertyBlock();
    public int marked;
    public Scorch(Transform hull){skins=hull.GetComponentsInChildren<Renderer>(true);}
    public void Reset(){
       if(marked>0)foreach(Renderer r in skins)if(r)r.SetPropertyBlock(null);
       marked=count=0;
    }
    public void Push(Vector3 p,float radius){
       if(count==spots.Length)return;
       spots[count++]=new Vector4(p.x,p.y,p.z,radius);
    }
    public void Draw(Transform ship) {
       if(marked==0&&count==0)return;
       block.SetMatrix("_HullFrame",ship.worldToLocalMatrix);
       block.SetFloat("_BurnCount",count);
       block.SetVectorArray("_BurnMarks",spots);
       foreach(Renderer r in skins)if(r)r.SetPropertyBlock(block);
       marked=count;
    }
 }
 Scorch[] scars=new Scorch[10];
 Vector4[,] manualMarks=new Vector4[10,5];
 int[] marks=new int[10];
 void SetupScars(){
   for(int i=0;i<10;i++)scars[i]=new Scorch(fleet[i].t);
   if(!TouchMode)splitHull=new Wreck(fleet[0].t);
 }
 void RestoreHull(){
    splitHull?.Reset();for(int i=0;i<10;i++){scars[i].Reset();marks[i]=0;}
 }
 void Char(Vessel ship,Vector3 position,int kind){
   var p=ship.t.InverseTransformPoint(position);int i=ship.index;
   float r=kind==0?1.6f:kind==1?5.4f:kind==2?11.6f:13.2f;
   int slot=0;
   for(int j=0;j<marks[i];j++){
      var a=manualMarks[i,j];
      if(Vector3.Distance(p,(Vector3)a)<.37f*(r+a.w)){
        a.w=Min(16f,Max(a.w,r)+.02f);manualMarks[i,j]=a;return;
      }
      if(a.w<manualMarks[i,slot].w)slot=j;
   }
   if(marks[i]<5)slot=marks[i]++;
   else if(r<manualMarks[i,slot].w)return;
   manualMarks[i,slot]=new Vector4(p.x,p.y,p.z,r);
 }
 void Wounds(float q) {
   if(splitHull==null&&q>=0)splitHull=new Wreck(fleet[0].t,TouchMode&&q<19);
   splitHull?.Update(q);
   for(int j=0;j<10;j++){
     var s=fleet[j];var ch=scars[j];ch.count=0;
     if(j==0){
       if(q>=19)ch.Push(new Vector3(-3,11,-43),15.4f*S(19,19.4f,q));
       if(q>=27)ch.Push(new Vector3(-16,1.3f,72),11.1f*S(27,27.3f,q));
       if(q>118)ch.Push(new Vector3(-16,2,-9),13*S(118,119,q));
       if(q>149)ch.Push(new Vector3(-8,10,19),10*S(149,150,q));
       if(q>184)ch.Push(new Vector3(-14,0,-65),15*S(184,185,q));
     }else if(s.damage>.04f)ch.Push(new Vector3(1,6,0),5+10*s.damage);
     for(int k=0;k<marks[j];k++){
        Vector4 a=manualMarks[j,k];ch.Push((Vector3)a,a.w);
     }
     ch.Draw(s.t);
   }
 }
 void Fragments(Vector3 pivot,float time,float scale,int count){
   if(time<0||time>11)return;
   for(int j=0;j<count;j++){
     float a=N(616+j)*2*PI,tilt=N(331+j),r=N(44+j);
     float age=time-.32f*tilt;
     if(age<0)continue;
     Vector3 dir=new Vector3(Cos(a),0,Sin(a));
     Vector3 v=(dir*(8+31*r)+Vector3.up*(4+30*tilt))*scale;
     var p=pivot+dir*(r*6+.2f)+v*age-Vector3.up*4.9f*age*age;
     if(p.y<=0){
       var drop=(v.y+Sqrt(v.y*v.y+19.6f*Max(0,pivot.y)))/9.8f;
       float tail=age-drop;
       if(tail>=0&&tail<.6f&&j%4==0){
          p=pivot+dir*(r*6+.2f)+v*drop;p.y=tail*4;
          fx.Smoke(p,scale*(1+tail),scale*(2+tail*1.9f),new Color(.82f,.89f,.99f,.77f*(1-tail/.6f)),j*5+age);
       }
       continue;
     }
     Vector3 tip=Quaternion.Euler(age*289,a*129,age*(310+760*r))*Vector3.up*(.56f+r*1.8f)*scale;
     bool red=j%5==0&&age<1.47f;
     var color=red?new Color(3,.66f,.033f):new Color(.027f,.023f,.021f);
     fx.Beam(p,p+tip,scale*(.13f+r*.22f),color);
     if(red)fx.Glow(p,.81f*scale,ActionFX.Fire,1-age/1.47f);
   }
 }
}
