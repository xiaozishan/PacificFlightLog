using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie {
   void CheckTakeoffs(){
      float lowest=1,tail=1,maxErr=0,gap=99,side=99,velMin=100,velMax=0,back=0;
      int airborne=0;
      var k=new DeckPose[15];var oldPos=new float[15];
      for(int frame=0;frame<170*24;frame++){
        float q=frame/24f;
        for(int i=0;i<15;i++){
           if(q>ClearBow[i]+2)continue;
           var a=k[i]=RunPose(i,q);
           if(frame>0)back=Min(back,a.p.z-oldPos[i]);
           oldPos[i]=a.p.z;
           if(a.runAge>0&&q<ClearBow[i]-1.36f){
              float offset=(a.p+a.r*new Vector3(-1.837f,-1.886f+a.oleo,.715f)).y-.406f-DeckHeight;
              maxErr=Max(maxErr,Abs(offset));
           }
           if(q<ClearBow[i]-.95f){
              float lo=(a.p+a.r*new Vector3(-1.837f,-1.886f+a.oleo,.715f)).y-.406f-DeckHeight;
              float rear=(a.p+a.r*new Vector3(0,-.712f,-5.74f)).y-.159f-DeckHeight;
              lowest=Min(lowest,lo);tail=Min(tail,rear);
           }
           if(a.p.z>=131.26f&&a.p.z-a.speed/24<131.26f){
              float speed=a.speed+16.6f;airborne++;velMin=Min(velMin,speed);velMax=Max(velMax,speed);
           }
           for(int j=0;j<i;j++){
              if(q>ClearBow[j]+2)continue;
              Vector3 dl=a.p-k[j].p;
              gap=Min(gap,dl.magnitude);
              if(Abs(dl.z)<3.56f)side=Min(side,Abs(dl.x)-12.5f);
           }
        }
      }
      Debug.Log("DECK TEST launches="+airborne+" gap="+gap+" parallelWingTipGap="+side+" main="+lowest+" tail="+tail+" contactError="+maxErr+" reverse="+back+" speed="+velMin+".."+velMax);
   }
}
