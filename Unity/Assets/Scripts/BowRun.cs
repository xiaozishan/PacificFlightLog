using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie {
 // 15 F4U-1D in the VF-84 strike report. No individual launch log survives
 // in this source. The centreline intervals, side numbers and spots are
 // staged for the reconstruction. The camera and wheels use the same clock.
 const float DeckCut=19.75f,DocDeck=42,LongDeck=170,DeckShift=DocDeck-23;
 static readonly float[] ClearBow={15.72f,25.88f,36.34f,47.52f,57.91f,68.08f,78.98f,89.53f,99.67f,110.75f,120.91f,131.83f,142.39f,152.73f,163.25f};
 static readonly Vector3[] Stations={
    new Vector3(-9.08f,17.22f,-39.4f),new Vector3(8.6f,17.22f,-40.3f),
    new Vector3(-11.68f,17.22f,-27),new Vector3(10.07f,17.22f,21.2f),
    new Vector3(-13.64f,17.22f,50.8f),new Vector3(10.14f,17.22f,69.5f),
    new Vector3(-11.9f,17.22f,82.37f),new Vector3(12.61f,17.22f,111.93f)
 };
 readonly Rig[] deckPark=new Rig[15];
 bool deckReel;
 const float StartZ=-43.55f,DeckHeight=17.2f,TakeoffLane=-1.46f,RunSeconds=10.25f;
 static float RunLength(float t)=>1.752f*t*t-.00835f*t*t*t;
 static float RunV(float t)=>3.504f*t-.02505f*t*t;
 static float Spool(float a)=>S(-1.7f,.45f,a);
 static float SeatPitch(float compression)=>12.466f-8.54f*compression;
 static float WheelLevel(float pitch,float compression){
    float a=pitch*Deg2Rad;
    return DeckHeight+(1.886f-compression)*Cos(a)-.715f*Sin(a)+.406f;
 }
 void HidePark(){Shader.SetGlobalVector("_RollingWheels",Vector4.zero);for(int i=1;i<deckPark.Length;i++)if(deckPark[i]!=null&&deckPark[i].obj.activeSelf)deckPark[i].obj.SetActive(false);}
 static int AtHead(float q){
    for(int j=0;j<ClearBow.Length;j++)if(q<ClearBow[j]-6.31f)return j;
    return 14;
 }
 static float Cue(float q){int j=AtHead(q);return Clamp(q-ClearBow[j]+14.58f,0,9.4f);}
 struct DeckPose {
    public Vector3 p;public Quaternion r;
    public float speed,rpm,pitch,bank,gear,flap,roll,tail,oleo,rudder,control,air,runAge;
 }
 // In each file only the leading aircraft turns in. Its successor rolls
 // forward to the vacated position before it is waved on. No jumps at cuts.
 static Vector2 Taxi(int i,float q,out float yaw,out float rolled){
    yaw=rolled=0;
    if(i==0)return new Vector2(TakeoffLane,StartZ);
    int row=(i-1)/2,side=i%2==1?-1:1;
    float lane=side*7.057f,z=-58.7f-row*10.83f;
    for(int j=i-2;j>0;j-=2){
       float leave=ClearBow[j]-RunSeconds;
       rolled+=10.83f*S(leave-.9f,leave+4.39f,q);
    }
    z+=rolled;
    // Brake release follows the end of the turn, with enough room for the
    // next wing to clear the leading tail before the files converge.
    float t=InverseLerp(ClearBow[i]-18.02f,ClearBow[i]-11.4f,q);
    float v=t*t*(3-2*t);
    float d=StartZ+58.7f,h=TakeoffLane-lane;
    float turn=v*v*(3-2*v);
    float x=lane+h*(.58f*turn+.42f*turn*turn*(3-2*turn));
    z+=d*v;
    yaw=Atan2(h*6*v*(1-v)*(.58f+2.52f*turn*(1-turn)),d)*Rad2Deg;
    rolled+=Sqrt(d*d+h*h*1.17f)*v;
    return new Vector2(x,z);
 }
 static DeckPose RunPose(int i,float q){
    float since=q-ClearBow[i],duration=RunSeconds+(i==0?0:.183f*Sin(2.39f*i));
    float rs=RunSeconds/duration;
    float age=since+duration,rt=Clamp(age*rs,0,RunSeconds),h=Max(since,0);
    var slot=Taxi(i,q,out float yaw,out float taxi);
    float v=RunV(rt)*rs;
    float runway=RunLength(rt),nose=RunV(RunSeconds)*rs;
    float forward=runway+nose*h+1.39f*h*h-.016f*h*h*h;
    float track=Min(1,S(0,3.4f,age));
    float n=Airstream.Gust(q*.74f,74+i),n2=Airstream.Gust(q,201+i);
    float x=slot.x+track*(.19f*Sin(rt*.79f+i*2.11f)+.14f*n+(i==0?0:.38f*Cos(i*1.98f)));
    float z=slot.y+forward;
    float air=S(-.68f,.62f,since);
    float turn=(i%3==2?-1:1)*(i==0?.53f:1);
    float lateral=Airstream.Bend(h-2.73f,1.65f);
    x+=turn*.662f*lateral*lateral+.13f*n2*air;
    yaw+=track*(.33f*Cos(rt*.79f+i*2.11f)+.18f*n2)+turn*Atan2(lateral*1.3f,47+2*h)*Rad2Deg;
    float expansion=S(-3.33f,-1.1f,since);
    float pavement=.0014f*Sin(runway*2.42f)+.0023f*Sin(runway*.62f)+n*.0033f;
    float compression=(.046f+.006f*Spool(age)+pavement*track)*(1-expansion);
    float tailLift=S(2.31f,6.85f,rt);
    float pitch=Lerp(SeatPitch(compression),3.57f+.19f*n,tailLift);
    pitch+=(4.78f+.35f*Sin(i*1.46f))*S(-2.43f,.29f,since)
        -1.48f*S(.24f,1.24f,since)+2.78f*S(1.41f,4.88f,since);
    float bank=air*(turn*11.3f*S(1.99f,5.7f,h)+.74f*n);
    // Keep the main tyre on the deck through rotation, followed by a small
    // settling motion off the lip into a sustained shallow positive climb.
    float liftoff=.2f*Sin(1.37f*i+.31f);
    float lift=.83f*S(-1.14f+liftoff,.36f,since)-.54f*S(.29f,1.15f,h);
    float rise=Airstream.Bend(h-.59f,.53f);
    lift+=(1.085f+.081f*Sin(i*2.19f))*rise*rise-.034f*rise*rise*rise;
    float y=WheelLevel(pitch,compression)+lift;
    float raised=S(1.7f,6.24f,h),power=Spool(age);
    float spin=Min(2.53f,h);
    return new DeckPose{
       p=new Vector3(x,y,z)+air*.64f*Airstream.Drift(q,49+i),
       r=Quaternion.Euler(-pitch,yaw,-bank)*Airstream.Buffeting(q,49+i,.69f*air),
       gear=raised,flap=20*(1-S(5.6f,9.92f,h)),pitch=pitch,bank=bank,
       speed=v+2.78f*h-.048f*h*h,rpm=Lerp(1103+36*n,2695+9*n,power),roll=taxi+runway+nose*spin*(1-.1976f*spin),
       tail=taxi+RunLength(Min(3.41f,rt))+RunV(3.41f)*Clamp(rt-3.41f,0,1.65f)*(1-.302f*Clamp(rt-3.41f,0,1.65f)),
       oleo=compression,rudder=.13f*n2+power*.15f+Clamp(yaw*.019f,-.4f,.4f),
       control=-.22f*tailLift+.48f*S(-2.5f,-.32f,since)-.18f*S(.24f,1.66f,h),air=air,runAge=age
    };
 }
 static void ShowRun(Rig a,Transform hull,int i,float q,DeckPose k,bool inside){
    if(!a.obj.activeSelf)a.obj.SetActive(true);
    a.t.SetPositionAndRotation(hull.TransformPoint(k.p),hull.rotation*k.r);
    a.Pose(q+i*2.107f,inside,8,true,.048f*Sin(q)+k.bank*.018f,k.control,k.rudder);
    a.Gear(k.gear,k.flap);a.RollTyres(k.roll,k.tail,k.oleo);
 }
 Deckhand deckPilot;int seatedIn=-1;
 void OthersOnDeck(Transform hull,float q){
    int boarding=1;while(boarding<14&&q>ClearBow[boarding]+1.6f)boarding++;
    for(int i=1;i<deckPark.Length;i++){
       if(q>ClearBow[i]+10.8f){
          if(deckPark[i]!=null&&deckPark[i].obj.activeSelf)deckPark[i].obj.SetActive(false);
          continue;
       }
       if(deckPark[i]==null){
          deckPark[i]=new Rig(Hangar.Get("f4u"),false);
          AirNumber.Mark(deckPark[i].obj,110+i);
       }
       var k=RunPose(i,q);var a=deckPark[i];
       ShowRun(a,hull,i,q,k,false);
       if(i==boarding){
          if(deckPilot==null)deckPilot=new Deckhand(3);
          if(i!=seatedIn){
             var tr=deckPilot.obj.transform;tr.SetParent(a.t,false);tr.localPosition=new Vector3(0,.016f,-1.484f);
             tr.localRotation=Quaternion.identity;tr.localScale=Vector3.one*.937f;seatedIn=i;
          }
          a.On("pilot",false);deckPilot.Fly(q+i*.92f,k.bank*.02f,k.control,k.rudder,false);
       }
    }
 }
 void BowCamera(Transform hull){
    // Rigid low starboard installation. Camera is in ship coordinates.
    cam.nearClipPlane=.16f;cam.fieldOfView=50.4f;
    cam.transform.SetPositionAndRotation(hull.TransformPoint(14.18f,18.50f,131.26f),
       hull.rotation*Quaternion.Euler(-1.03f,-144.32f,0));
 }
 void SeatCamera(Transform hull,float q,DeckPose k){
    float look=S(1.04f,2.23f,q)-S(4.79f,6.08f,q);
    float focus=S(1.75f,2.58f,q)-S(4.51f,5.86f,q);
    float ahead=S(1.75f,6.75f,q);
    float load=Spool(k.runAge)*(1-k.air);
    float tail=S(2.5f,6.3f,k.runAge);
    // Harness movement stays small. The deck signal is observed through
    // the port panel before the pilot settles back behind the sight.
    var eye=Eye+new Vector3(-.106f*look-.06f*(1-tail)*ahead,.024f*look+.035f*ahead+.0026f*load*Sin(q*43.5f),-.035f*load+.029f*focus);
    var head=craft.t.TransformPoint(eye);
    var boss=hull.TransformPoint(Stations[0]+Vector3.up*1.29f);
    float tilt=1.76f*look+.19f*Sin(q*1.39f);
    float down=Lerp(33.65f,12.15f,S(1.04f,2.19f,q))-5.72f*tail-1.06f*S(12,15,q)+2.06f*S(15.42f,16.39f,q);
    float yaw=-5.9f*(1-tail)+32.34f*S(16.8f,19.51f,q);
    down+=12.65f*S(16.82f,19.49f,q);
    var dir=Quaternion.Slerp(craft.t.rotation*Quaternion.Euler(down,yaw,0),Quaternion.LookRotation(boss-head,hull.up),look);
    var jitter=Quaternion.Euler((.044f+.046f*load)*Sin(56.1f*q)+.12f*load*Airstream.Gust(q*3,14),.053f*Sin(43*q),tilt);
    cam.nearClipPlane=.026f;cam.fieldOfView=68.2f-6.8f*focus;
    cam.transform.SetPositionAndRotation(head,dir*jitter*Airstream.Camera(q,33,.51f+load*.32f));
 }
 void DirectPassingCrew(int i,float q,Deckhand a){
    if(i==0){a.Pose(q,Cue(q));return;}
    float now=q+1.93f*i;
    var tr=a.obj.transform;
    if(i==7||i==4||i==5){
       float side=i==4?-1:1,baseZ=Stations[i].z;
       float stride=i==7?1.19f:.93f;
       float end=S(162.83f,165.8f,q);
       float distance=Min(5.43f,Airstream.Bend(q-164.7f,.44f)*stride);
       if(i!=7)distance=0;
       float facing=-side*161;
       float lean=0;
       for(int n=0;n<15;n++){
          float pass=q-ClearBow[n]+(131.26f-baseZ)/31;
          float near=S(-1.35f,.46f,pass)*(1-S(.84f,3.51f,pass));
          facing+=side*116*near;
          lean=Max(lean,S(-.4f,.12f,pass)*(1-S(.49f,1.53f,pass)));
       }
       tr.localRotation=Quaternion.Euler(0,LerpAngle(facing,-30,end),0);
       tr.localPosition=Stations[i]+Quaternion.Euler(0,-30,0)*Vector3.forward*distance;
       a.Walk(now,distance,i==7?stride*S(164.26f,165.14f,q)*(1-S(168.93f,169.44f,q)):0,0,-side*lean*.47f,
                  4*Sin(now*.83f)-6*lean,.21f*lean);
    }else a.Pose(now,i==3?Max(0,Cue(q)-1.1f):-1);
 }
 void LaunchSequence(float q){
    sea.LaunchSun(q);
    var heading=Quaternion.Euler(0,-145,0);
    for(int j=0;j<12;j++){
       var a=Ship(j);a.SetActive(true);
       var relative=j==0?Vector3.zero:new Vector3((j%2==0?-1:1)*(835+j*144),0,(j%3-1)*1690+(j/4)*1823);
       float ph=q+.31f*j;
       var motion=Quaternion.Euler(.116f*Sin(.63f*ph)+.048f*Sin(1.1f*ph),0,.305f*Sin(.61f*ph)+.18f*Sin(.84f*ph));
       a.transform.SetPositionAndRotation(heading*(relative+new Vector3(0,.17f*Sin(.71f*ph),q*14.63f)),heading*motion);
    }
    var hull=Ship(0).transform;sea.carrier=hull;
    bool inside=q<DeckCut;view=inside?1:0;
    if(q<25.96f){
       var k=RunPose(0,q);
       ShowRun(craft,hull,0,q,k,inside);
       filmPlane.pos=craft.t.position;filmPlane.pitch=k.pitch;filmPlane.bank=k.bank;
       filmPlane.ias=k.speed+14.63f-Vector3.Dot(sea.breeze,hull.forward);filmPlane.rpm=k.rpm;
       filmPlane.throttle=.17f+.83f*Spool(k.runAge);
       filmPlane.map=16.5f+37.45f*Spool(k.runAge);filmPlane.yaw=craft.t.eulerAngles.y;
       filmPlane.vel=Vector3.up*(RunPose(0,q+.014f).p.y-RunPose(0,q-.014f).p.y)/.028f;
       craft.Meters(filmPlane,10.1f+q/3600);
       if(inside)SeatCamera(hull,q,k);
    }else craft.obj.SetActive(false);
    OthersOnDeck(hull,q);
    int head=0;while(head<14&&q>ClearBow[head]+.23f)head++;
    var rolling=RunPose(head,q);
    float unload=rolling.p.y-WheelLevel(rolling.pitch,rolling.oleo);
    Shader.SetGlobalVector("_RollingWheels",new Vector4(rolling.p.x,rolling.p.z,unload,1));
    if(!inside)BowCamera(hull);
 }
}
