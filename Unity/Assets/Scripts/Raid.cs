using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static ActionFX;
public partial class Sortie {
 class Track{public Vector3 p,v;public float age;public int kind;public bool water;}
 class Strike{public Vector3 p;public float age;public bool water;public float size;}
 struct Vapor{public Vector3 l,r;public float age,amount;}
 List<Vapor> tip=new List<Vapor>();float vaporTick;
 List<Track> shot=new List<Track>();List<Strike> sparks=new List<Strike>();
 Rig[] ai=new Rig[42];Vector3[] loci=new Vector3[42];float[] smoke=new float[42];
 int lost;
 void BuildRaider(int i){
   if(ai[i]!=null)return;
   ai[i]=new Rig(Hangar.Get(i<14?"f4ul":i<26?"sb2cl":"tbml"));ai[i].Pose(0);ai[i].obj.SetActive(false);
 }
 void SetupWings(){
   if(ai[ai.Length-1]!=null)return;
   for(int i=0;i<ai.Length;i++)BuildRaider(i);
 }
 void HideWings(){if(ai[0]==null)return;foreach(var a in ai)if(a!=null)a.obj.SetActive(false);}
 void Fire(int k){
    if(dead||!contact||type==3)return;
    if(k==0&&f.rounds>=(type==0?6:2)&&guns<=0){
       int n=type==0?6:2;guns=type==1?.104f:.076f;f.rounds-=n;
       for(int j=-1;j<=1;j+=2){
         var p=craft.t.TransformPoint(j*2.64f,-.66f,1.26f);
         var v=f.forward*864+f.vel+craft.t.right*(Random.Range(-1.8f,1.8f)-j*4.7f)+craft.t.up*Random.Range(-1,3);
         shot.Add(new Track{kind=k,p=p,v=v});
       }
       sound.Gun();return;
    }
    if(k==1&&f.rockets>0&&rockDelay<=0){
       rockDelay=.18f;
       for(int j=-1;j<=1;j+=2){
         f.rockets--;var p=craft.t.TransformPoint(j*(2.66f+.39f*(f.rockets/2)),-1,1.34f);
         shot.Add(new Track{kind=k,p=p,v=f.vel+f.forward*270-j*craft.t.right*1.4f+craft.t.up*4});
       }
       sound.Boom(.25f);return;
    }
    if(k==2&&f.bomb>0){
       if(type==2&&(f.pos.y<15||f.pos.y>75||f.ias>115||Abs(f.pitch)>10||Abs(f.bank)>19)){
         Note("投雷条件 · 高 15–75 m，空速 ≤ 414 km/h，保持平飞");return;
       }
       if(type==2&&simTest)Debug.Log("RUN OUT "+f.pos+" "+f.vel+" "+t+" d="+Remaining+" ang="+f.yaw+" -> "+f.aimYaw+" heel="+f.bank);
       shot.Add(new Track{kind=type==2?3:2,p=f.pos-craft.t.up,v=f.vel});f.bomb=0;Note(type==2?"鱼雷脱离":"炸弹脱离",1.4f);sound.Gun();
    }
 }
 void Impact(Track b,Vessel a){
   float size=b.kind==0?1.9f:b.kind==1?6.8f:b.kind==2?17:23;
   sparks.Add(new Strike{p=b.p,water=a==null||b.kind==3,size=size});if(a==null)return;
   Char(a,b.p,b.kind);
   if(a.index==0){hitCount++;if(b.kind>=2)heavyHits++;}
   a.suppress=Clamp01(a.suppress+(b.kind==0?.105f:b.kind==1?.285f:.74f));
   a.hp=Max(.16f,a.hp-size*.005f);sound.Boom(Min(1,size*.055f));
   Note(a.name+"号  ·  "+(b.kind==3?"鱼雷命中":b.kind==2?"炸弹命中":"防空火力受抑制")+"   "+RoundToInt(a.suppress*100)+"%",1.9f);
 }
 void Ballistic(float dt){
   for(int j=sparks.Count-1;j>=0;j--){var h=sparks[j];h.age+=dt;if(h.age>(h.size<3?1:4))sparks.RemoveAt(j);}
   for(int j=shot.Count-1;j>=0;j--){
     var b=shot[j];b.age+=dt;var old=b.p;
     if(b.water){b.p+=b.v*dt;if(simTest&&((int)b.age!=(int)(b.age-dt))&&b.age<35)Debug.Log("RUN TEST "+t+" "+fleet[0].t.InverseTransformPoint(b.p));}
     else{
       if(b.kind==1&&b.age<.82f)b.v+=b.v.normalized*dt*135;
       b.p+=b.v*dt;b.v.y-=9.81f*dt;
     }
     if(b.age>(b.water?82:b.kind==0?3.9f:22)){shot.RemoveAt(j);continue;}
     Vessel v=null;
     if(b.p.y<47)foreach(var a in fleet)if(a.live&&(a.Contact(b.p,b.kind==0?.4f:1.2f)||a.Contact((b.p+old)*.5f,.68f))){v=a;break;}
     if(v!=null){Impact(b,v);shot.RemoveAt(j);}
     else if(!b.water&&b.p.y<.23f){
       if(b.kind==3){b.p.y=.05f;b.v.y=0;b.v=b.v.normalized*17.2f;b.water=true;sparks.Add(new Strike{p=b.p,water=true,size=4});}
       else{Impact(b,null);shot.RemoveAt(j);}
     }
   }
 }
 void Traces(float dt){
    foreach(var b in shot){
      var vel=b.v.normalized;
      if(b.kind==0)fx.Beam(b.p,b.p-vel*16,.052f,ActionFX.Flare);
      if(b.kind==1){fx.Glow(b.p,1.04f,ActionFX.Fire);fx.Beam(b.p,b.p-vel*28,.41f,new Color(.73f,.73f,.71f,.77f));}
      if(b.kind>=2)fx.Beam(b.p,b.p-vel*(b.kind==2?1.3f:b.water?59:4.6f),b.water?.7f:.27f,b.water?new Color(.9f,1,1,.72f):Color.black);
    }
    foreach(var h in sparks)fx.Burst(h.p,h.size,h.age,h.water);
    if(guns>.031f&&type!=3)for(int s=-1;s<=1;s+=2)fx.Glow(craft.t.TransformPoint(2.64f*s,-.66f,1.57f),.93f,ActionFX.Flare);
 }
 void Condense(float dt){
   float humidity=Clamp01(.7f+.18f*(1-Abs(f.pos.y-sea.cloud)/1000)+sea.rain*.2f-(sea.weather==1?.31f:0));
   float suction=Abs(f.clNow)*f.ias*f.ias*.000086f+Abs(f.aoa)*.029f;
   float amount=Clamp01((suction-.44f+(humidity-.83f)*2.7f)*1.73f)*S(1.26f,2.2f,Abs(f.load));
   vaporTick+=dt;
   if(!deck&&amount>.02f&&vaporTick>.017f){
     vaporTick=0;float x=f.span*.487f;
     tip.Add(new Vapor{l=craft.t.TransformPoint(-x,-.11f,0),r=craft.t.TransformPoint(x,-.11f,0),amount=amount});
   }
   for(int i=tip.Count-1;i>=0;i--){
     var a=tip[i];a.age+=dt;if(a.age>1.72f){tip.RemoveAt(i);continue;}
     Vector3 delta=(sea.breeze+Vector3.down*1.5f)*dt;
     a.l+=delta;a.r+=delta;tip[i]=a;
     if(i==0||a.age-tip[i-1].age<-.082f)continue;
     var prev=tip[i-1];
     float ang=Vector3.Angle(f.forward,cam.transform.forward)*Deg2Rad;
     Color col=new Color(.89f,.94f,.99f,(1-a.age/1.72f)*a.amount*(.41f+.42f*Abs(Sin(ang))));
     fx.Beam(a.l,prev.l,.144f+a.age*.44f,col);fx.Beam(a.r,prev.r,.144f+a.age*.44f,col);
   }
 }
 void Stack(Vessel a){
   if(!a.live)return;
   int j=a.index;
   Vector3 smokeDir=sea.breeze-a.lastVel;
   if(a.speed>1)fx.Stack(a.t.TransformPoint(0,j==0?30:j==1?18:12,j==0?-24:j==1?3:10),smokeDir,j==0?3.2f:1.4f,real,false,j);
   if(a.damage>.03f){
     if(j==0){
       fx.Stack(a.t.TransformPoint(-4,14,-43),smokeDir,4+Min(5,a.damage*9),real,true,j+17);
       if(a.damage>.41f)fx.Stack(a.t.TransformPoint(-9,9,19),smokeDir,6.6f,real,true,j+14);
     }else fx.Stack(a.t.TransformPoint(1,8,0),smokeDir,4,real,true,j);
   }
   if(a.suppress>.1f)fx.Stack(a.t.TransformPoint(-a.width*.3f,10,-12),smokeDir,3.5f*a.suppress,real,true,65+j);
 }
 Vector3 Ingress(int i,float s,float speed,float bearing,float alt,bool torpedo,bool dive){
    var v=Quaternion.Euler(0,bearing,0);
    float side=(i%4-1.5f)*(torpedo?31:14);
    float grade=torpedo?7:dive?64:23,begin=torpedo?8:1;
    float width=torpedo?3:dive?2.7f:2.54f;
    float h=alt+grade*(Airstream.Bend(-s-begin,width)-Airstream.Bend(-s-begin-680/grade,3.1f))+17*Airstream.Bend(s,2.8f);
    // Shape the approach, then roll out of the firing line onto a curved
    // escape. Round the lateral arc without compromising rack alignment.
    float before=Airstream.Bend(-s-3,4),exit=Airstream.Bend(s,3.62f);
    float sign=Sign(side);
    float a=1-Cos(exit*.047f);
    float lead=(31+6.6f*(i%5))*Sin(.184f*before+.471f*i)*S(0,11,before);
    float x=side+lead+sign*a*speed/.047f;
    float z=(s-exit)*speed+Sin(exit*.047f)*(speed/.047f);
    float u=s+(i%4)*.93f;
    var ripple=Airstream.Drift(u,8+i)*(torpedo?1.19f:1.8f);
    return v*(new Vector3(x,h,z)+ripple);
 }
 void Raid(float clock,float dt,bool game){
    SetupWings();
    Wounds(clock);
    foreach(var a in fleet)Stack(a);
    Vector3 center=fleet[0].t.position;
    for(int i=0;i<ai.Length;i++){
       bool torp=i>=26,dive=i>=14&&!torp;int k=torp?i-26:dive?i-14:i;
       int phase=clock<73?0:clock<158?1:2;
       float pass=(phase==0?torp?14:dive?20:22:phase==1?torp?113:dive?102:98:torp?174:dive?182:172);
       float s=clock-pass-k*.93f-(k/4)*(phase==0?2.3f:4.2f);
       int tar=k>=9&&phase==0?(k%2==0?1:9):0;
       var target=fleet[tar];var a=ai[i];bool show=s>-44&&s<37&&clock<218&&target.obj.activeSelf;
       if(a.obj.activeSelf!=show)a.obj.SetActive(show);if(!show)continue;
       float bearing=torp?76+phase*9+(k/4)*9:dive?122+(k/4)*26:143+(k/4)*8;
       if(phase==2&&torp&&k<5)bearing=287;
       float speed=torp?86:dive?110:132,alt=torp?32+(i%4)*7:dive?135+(k%4)*18:80+(k%4)*18;
       Vector3 p=target.t.position+Ingress(i,s,speed,bearing,alt,torp,dive);
       var off0=Ingress(i,s-.12f,speed,bearing,alt,torp,dive);
       var off1=Ingress(i,s+.12f,speed,bearing,alt,torp,dive);
       Vector3 velocity=(off1-off0)/.24f+target.lastVel;
       Vector3 ahead=p+velocity*.09f;
       float approach=s+.29f;
       float bank=Sign(i%4-1.5f)*Rad2Deg*Atan(speed*.047f/9.81f)*S(-3.62f,3.62f,approach);
       bank+=13.6f*Sin((approach+3)*.184f-.471f*i)*S(2,12,-approach);
       float flutter=1.2f*Airstream.Gust(s,i+263);
       Quaternion rotation=Quaternion.LookRotation(velocity)*Quaternion.Euler(0,0,-bank+flutter)*Airstream.Buffeting(s+i*.93f,i,torp?.58f:.78f);
       bool down=game&&smoke[i]>0;
       if(down){
          float fall=clock-smoke[i];p.y-=8*fall*fall;
          if(p.y<=0){a.obj.SetActive(false);continue;}
          fx.Stack(p,-(ahead-p).normalized*13,2.3f,real,false,i);
       }
       if(down)rotation=Quaternion.LookRotation(velocity-Vector3.up*16*(clock-smoke[i]))*Quaternion.Euler(0,0,(clock-smoke[i])*130);
       a.t.SetPositionAndRotation(p,rotation);loci[i]=p;
       a.Pose(real+i*.3f,false,!torp&&!dive&&s< -4?8:0,s<(torp?-4.8f:-4.4f),flutter*.06f,.16f*Cos(s*1.18f));
       if(down)continue;
       if(!dive&&!torp&&s> -7&&s< -1){
          Vector3 aim=target.t.TransformPoint(-11,12,(k%6-2.4f)*15);
          for(int j=0;j<3;j++){float f0=Repeat(clock*3.3f+.36f*j+i*.07f,1);fx.Beam(Vector3.Lerp(p,aim,f0),Vector3.Lerp(p,aim,f0+.018f),.13f,ActionFX.Flare);}
          if(s>-3.3f&&k%3==0)fx.Burst(aim,3.1f,s+3.3f);
       }
       if(torp){
         float q=s+4.8f;
         if(q>=0&&q<=19){
            var dir=Quaternion.Euler(0,bearing,0)*Vector3.forward;
            Vector3 aim=target.t.TransformPoint(bearing<180?-17:17,0,(k%5-2)*34+(k%4==0?166:0));
            Vector3 head=aim-dir*(19-q)*19;head.y=.32f;
            fx.Beam(head,head-dir*Min(94,q*19),1.24f,new Color(.86f,.95f,1,.84f));fx.Glow(head,.84f,Color.white);
         }
         if(q>19&&q<22)fx.Burst(target.t.TransformPoint(bearing<180?-17:17,1,(k%5-2)*34+(k%4==0?166:0)),k%4==0?12:19,q-19,true);
       }else if(dive){
         float q=s+4.4f;
         var end=target.t.TransformPoint(k%3==0?-46:3,k%3==0?1:11,-45+23*(k%5));
         if(q>0&&q<4.4f){
           var start=target.t.position+Ingress(i,-4.4f,speed,bearing,alt,false,true);
           Vector3 at=Vector3.Lerp(start,end,q/4.4f)+Vector3.up*q*(4.4f-q)*4.9f;
           fx.Beam(at,at+Vector3.up*1.9f,.39f,Color.black);
         }
         if(q>4.4f&&q<8.3f)fx.Burst(end,11,q-4.4f,k%3==0);
       }
    }
    if(clock>5&&clock<215){
       foreach(var a in fleet)if(a.live&&a.damage<.96f){
          int j=a.index;int nr=(int)((j==0?32:6)*(1-a.suppress*.86f)*(1-a.damage*.35f));var sh=a.t;
          for(int k=0;k<nr;k++){
             float timer=clock*(.66f+.39f*N(2*k+j))+k*.713f+j;float age=Repeat(timer,1);
             int pick=(k*7+j+FloorToInt(timer))%ai.Length;
             bool trackPlayer=game&&!dead&&k%4==0&&(f.pos-sh.position).sqrMagnitude<3700000;
             if(!trackPlayer&&!ai[pick].obj.activeSelf)continue;
             Vector3 target=trackPlayer?f.pos:loci[pick];if((target-sh.position).sqrMagnitude>4600000)continue;
             Vector3 origin=sh.TransformPoint(sh.InverseTransformPoint(target).x>0?a.width*.38f:-a.width*.38f,j==0?13:7,(N(k+47)-.5f)*a.length*.6f);
             int seed=k*13+j*43+FloorToInt(timer);
             var bias=new Vector3(N(seed)-.5f,N(seed+9)-.44f,N(seed+17)-.5f)*(trackPlayer?64:103);
             var endpoint=target+bias;Vector3 at=Vector3.Lerp(origin,endpoint,age);
             if(age<.14f)fx.Glow(origin,2.36f,ActionFX.Flare);
             if(age<.76f)fx.Beam(at,at+(endpoint-origin).normalized*Min(27,(endpoint-origin).magnitude*.061f),.18f,k%2==0?ActionFX.Fire:ActionFX.Flare);
             if(age>.7f){
                fx.Smoke(endpoint,5+11*age,4+10*age,new Color(.044f,.039f,.036f,.74f*(1-age)*3),seed*.1f+age);
                if(age<.755f)fx.Glow(endpoint,Min(5f,Vector3.Distance(endpoint,cam.transform.position)*.047f),ActionFX.Fire);
                if(game&&dt>0&&age-.70f<dt*(.66f+.39f*N(2*k+j))&&bias.magnitude<14){
                   if(trackPlayer){f.hp-=.008f*(1-a.suppress);danger=1;sound.Boom(.5f);}
                   else if(smoke[pick]==0&&N(seed+88)<.22f&&lost<5){smoke[pick]=clock;lost++;}
                }
             }
          }
       }
    }
    if(clock>=19&&clock<23)fx.Burst(fleet[0].t.TransformPoint(-3,12,-43),20,clock-19);
    if(clock>=27&&clock<31)fx.Burst(fleet[0].t.TransformPoint(-15,0,72),25,clock-27,true);
    if(clock>=19&&clock<26)Fragments(fleet[0].t.TransformPoint(-3,12,-43),clock-19,.71f,94);
    if(clock>=27&&clock<34)Fragments(fleet[0].t.TransformPoint(-16,2,72),clock-27,.51f,44);
    if(clock>=224){
       float age=clock-224;
       var blast=fleet[0].t.TransformPoint(0,0,52);blast.y=3;
       fx.Burst(blast+Vector3.up*(.3f+24*Min(2.85f,age)),26+76*S(.76f,3.75f,age),age,false,true);
       Fragments(blast,age,1.7f,253);
       if(age<4)for(int i=0;i<12;i++){
          Vector3 site=blast+fleet[0].t.forward*((i-6)*12)+new Vector3(24*Sin(i*4),0,0);
          site.y=1;if(i%2==1)fx.Burst(site,3+3*N(i),age-i*.067f,true);
       }
    }
 }
 void ReconWing(float q){for(int i=0;i<2;i++){var a=squad[i];a.obj.SetActive(true);a.t.SetPositionAndRotation(f.pos+f.attitude*new Vector3(75+i*56,87,13-i*130)+Airstream.Drift(q,i)*2,f.attitude*Airstream.Buffeting(q,i));a.Pose(q);a.Gear(1,0);}}
}
