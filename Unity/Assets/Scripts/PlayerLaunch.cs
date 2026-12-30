using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie {
 // The player's clock can wait for power, or run slowly during a partial-
 // throttle roll. The remaining 14 machines use that same traffic clock.
 // The carrier, ocean, fuel and flight controls continue in simulation time.
 const float ShipSpeed=14.1f,SignalHold=2.98f;
 static float ReleaseTime=>ClearBow[0]-RunSeconds;
 static Vector3 SpotOffset=>new Vector3(-TakeoffLane,0,-StartZ);
 static Quaternion ShipHeading=>Quaternion.Euler(0,course,0);
 static Quaternion LeadMotion(float sec)=>Quaternion.Euler(.18f*Sin(sec*.51f),0,.39f*Sin(sec*.73f));
 Vector3 CarrierCentre(float sec)=>origin+ShipHeading*(SpotOffset+Vector3.forward*(sec*ShipSpeed));
 Quaternion CarrierRotation(float sec)=>ShipHeading*LeadMotion(sec);
 bool vfLaunch,parkVisible,lightDeck,watchAuto,launchCheck;
 int watchView,watchRate;
 float crankPhase,watchResume,deckClock,launchDistance,taxiRudder,taxiStick,taxiPitch,trackTrim;
 DeckPose leadRoll;
 Quaternion releaseAttitude;
 public bool launchWatch { get; private set; }
 public float LaunchClock=>deck?deckClock:ClearBow[0]+airTime;
 public bool CanWatchLaunch=>vfLaunch&&mode==Mode.Air&&!contact&&!dead&&LaunchClock<LongDeck;

 void BeginPlayerLaunch(){
    SetupWings();vfLaunch=true;launchWatch=false;view=1;
    crankPhase=deckClock=launchDistance=taxiRudder=taxiStick=taxiPitch=trackTrim=0;
    lightDeck=Application.isMobilePlatform||sea.level==0;
    f.throttle=.17f;f.rpm=1110;f.map=18.31f;
    for(int i=1;i<15;i++)AirNumber.Mark(ai[i-1].obj,110+i);
    sea.Conditions(0,0,10.1f,0);
    PlayerRoll(0);
 }
 void EndPlayerLaunch(){
    if(!vfLaunch)return;
    if(launchWatch)LeaveLaunchWatch();
    if(parkVisible)ParkOff();
    for(int i=0;i<14;i++){
       ai[i].obj.SetActive(false);
       AirNumber.Mark(ai[i].obj,110);
    }
    foreach(var a in squad)a.obj.SetActive(false);
    vfLaunch=false;deckClock=0;
 }
 public void ToggleLaunchWatch(){
    if(launchWatch){LeaveLaunchWatch();return;}
    if(!CanWatchLaunch)return;
    watchView=view;watchAuto=auto;watchRate=rate;watchResume=resume;
    launchWatch=true;auto=true;view=2;rate=0;resume=1;lookX=lookY=0;
    Note("舰艏固定机位  ·  VF-84 自动放飞    /    F3 或 V 返回",4);
 }
 void LeaveLaunchWatch(){
    if(!launchWatch)return;
    launchWatch=false;view=watchView;auto=watchAuto;rate=watchRate;resume=watchResume;
    lookX=lookY=0;
    if(!auto&&!deck){f.aimPitch=f.pitch;f.aimYaw=f.yaw;}
    noted=0;
 }
 bool LaunchInput(){
    if(Down(KeyCode.F3)&&(CanWatchLaunch||launchWatch)){ToggleLaunchWatch();return true;}
    if(launchWatch){
       if(Down(KeyCode.V))LeaveLaunchWatch();
       else if(Down(KeyCode.Y)){
          LeaveLaunchWatch();auto=false;rate=0;resume=0;f.aimPitch=f.pitch;f.aimYaw=f.yaw;
          Note("手动操纵");
       }else if(Down(KeyCode.J)&&!deck){LeaveLaunchWatch();Enter(false);}
       return true;
    }
    if(deck){
       taxiRudder=Axis(KeyCode.E,KeyCode.Q);taxiStick=Axis(KeyCode.D,KeyCode.A);
       taxiPitch=Axis(KeyCode.UpArrow,KeyCode.DownArrow);
    }
    return false;
 }

 // Invert the cinematic run-distance polynomial. This keeps the wheel
 // contacts, yaw corrections and next aircraft's turn-in registered to the
 // actual distance travelled, even after the player reduces power.
 static float RollTime(float distance){
    if(distance<=0)return 0;
    if(distance>=RunLength(RunSeconds))return RunSeconds;
    float s=Sqrt(distance/1.752f);
    for(int i=0;i<2;i++)s+=(distance-RunLength(s))/Max(.001f,RunV(s));
    return Min(s,RunSeconds);
 }
 void PlayerRoll(float dt){
    f.aimPitch=Clamp(f.aimPitch,3,13);f.aimYaw=course;
    if(auto)f.throttle=MoveTowards(f.throttle,.17f+.83f*S(1.18f,2.86f,deckClock),dt*1.15f);
    float spool=1-Exp(-3.6f*dt);
    f.rpm=Lerp(f.rpm,800+1900*f.throttle,spool);
    crankPhase=Repeat(crankPhase+3*f.rpm*dt,360);
    f.map=Lerp(f.map,11+43*f.throttle,spool);
    f.heat=Lerp(f.heat,116+100*f.throttle,1-Exp(-.029f*dt));
    f.fuel=Max(0,f.fuel-dt*(.000032f+.000117f*f.throttle));
    f.flaps=true;flap=20;gear=0;f.gearDrag=f.load=1;
    float rolling=dt;
    if(deckClock<ReleaseTime){
       float next=deckClock;
       if(f.throttle>=.85f&&f.rpm>=2290)next=Min(ReleaseTime,deckClock+dt);
       else if(deckClock<SignalHold)next=Min(SignalHold,deckClock+dt);
       rolling=next>=ReleaseTime?Max(0,dt-(next-deckClock)):0;
       deckClock=next;
    }
    if(rolling>0){
       float power=f.fuel>0?InverseLerp(800,2695,f.rpm):0;
       float acc=3.504f*power-.0501f*(deckClock-ReleaseTime)-.32f*(1-power);
       float old=run;
       run=Max(0,run+rolling*acc);
       launchDistance=Min(RunLength(RunSeconds),launchDistance+(old+run)*.5f*rolling);
       deckClock=ReleaseTime+RollTime(launchDistance);
    }
    leadRoll=RunPose(0,deckClock);
    float correction=auto?0:taxiRudder;
    trackTrim=Lerp(trackTrim,.37f*correction*S(8,27,launchDistance),1-Exp(-1.6f*dt));
    leadRoll.p.x+=trackTrim;
    float effective=run+ShipSpeed-Vector3.Dot(sea.breeze,Route);
    // Below flying speed do not use the cinematic lift at the bow.
    float flying=S(41,47,effective);
    float floor=WheelLevel(leadRoll.pitch,leadRoll.oleo);
    leadRoll.p.y=Lerp(floor,leadRoll.p.y,flying);
    f.aileron=Lerp(f.aileron,.046f*Sin(real)+(auto?0:.55f*taxiStick),1-Exp(-7*dt));
    f.elevator=Lerp(f.elevator,leadRoll.control+(auto?0:.46f*taxiPitch),1-Exp(-7*dt));
    f.rudder=Lerp(f.rudder,leadRoll.rudder+.56f*correction,1-Exp(-7*dt));
    var hull=CarrierRotation(elapsed);
    var previous=f.pos;
    f.pos=CarrierCentre(elapsed)+hull*leadRoll.p;
    f.vel=dt>0?(f.pos-previous)/dt:Route*ShipSpeed;
    travel=Max(0,Vector3.Dot(f.pos-origin,Route));
    releaseAttitude=hull*leadRoll.r;
    var angles=releaseAttitude.eulerAngles;
    f.pitch=DeltaAngle(angles.x,0);f.bank=DeltaAngle(angles.z,0);f.yaw=angles.y;
    f.speed=f.ias=effective;f.aoa=f.pitch;
    if(launchDistance<RunLength(RunSeconds))return;
    deck=false;
    if(effective<43){Lose("离舰空速不足");return;}
    // Flight.pitch is the air-path inclination. Ease the painted airframe's
    // nose attitude into that convention while the controls take the load.
    f.pitch=2.3f;f.aoa=11.2f;f.aimPitch=Max(6,f.aimPitch);
    f.load=1.08f;f.vel=f.forward*effective+Vector3.Project(sea.breeze,Route);
    if(!launchWatch)Note("离舰  ·  G 收起落架，F 收襟翼，F3 观察僚机放飞",6);
 }
 Quaternion PlayerRotation(){
    if(deck)return releaseAttitude;
    return Quaternion.Slerp(releaseAttitude,f.attitude,S(0,1.66f,airTime));
 }
 void PlayerWheels(){
    if(deck){
       craft.RollTyres(leadRoll.roll,leadRoll.tail,leadRoll.oleo);
       craft.Spin("propeller",crankPhase);craft.Spin("propBlur",crankPhase);
    }
    else if(airTime<4.4f&&gear<.928f){
       float s=Min(2.53f,airTime);
       craft.RollTyres(leadRoll.roll+run*s*(1-.1976f*s),leadRoll.tail,0);
    }
 }
 void SignalLook(){
    var camera=cam.transform;
    var pos=camera.position;var rotation=camera.rotation;float field=cam.fieldOfView;
    SeatCamera(Ship(0).transform,deckClock,leadRoll);
    float blend=S(6.4f,10.6f,deckClock);
    camera.SetPositionAndRotation(Vector3.Lerp(camera.position,pos,blend),Quaternion.Slerp(camera.rotation,rotation,blend));
    cam.fieldOfView=Lerp(cam.fieldOfView,field,blend);
 }

 // Use the film's detailed models on deck. Small instrument assemblies and
 // the backs of open wheel bays are skipped on mobile, then restored before
 // returning the pool to the documentary.
 void DeckDetails(bool show){
    if(!lightDeck)return;
    for(int i=1;i<15;i++){
       var a=deckPark[i];if(a==null)continue;
       a.On("instrumentBezels",show);a.On("instrumentWindows",show);
       a.On("wheelBayL",show);a.On("wheelBayR",show);
    }
 }
 void ParkOff(){
    HidePark();DeckDetails(true);parkVisible=false;
    for(int i=0;i<8;i++)if(crew[i]!=null)crew[i].obj.SetActive(false);
 }
 void PlayerDeck(){
    float q=LaunchClock;
    if(q>ClearBow[14]+10.8f||!launchWatch&&(cam.transform.position-CarrierCentre(elapsed)).sqrMagnitude>1800*1800){
       if(parkVisible)ParkOff();
       return;
    }
    var hull=Ship(0).transform;
    OthersOnDeck(hull,q);
    // A held launch signal stops the queue but not the idling engines.
    for(int i=1;i<15;i++){
       var a=deckPark[i];if(a==null||!a.obj.activeSelf)continue;
       float high=Airstream.Bend(q-ClearBow[i]+RunSeconds+.625f,1.075f);
       float phase=Repeat(real*3309+high*4776+i*117,360);
       a.Spin("propeller",phase);a.Spin("propBlur",phase);
    }
    if(!parkVisible){DeckDetails(false);parkVisible=true;}
    int head=0;while(head<14&&q>ClearBow[head]+.23f)head++;
    if(q<=ClearBow[14]+.23f){
       var k=head==0&&deck?leadRoll:RunPose(head,q);
       Shader.SetGlobalVector("_RollingWheels",new Vector4(k.p.x,k.p.z,k.p.y-WheelLevel(k.pitch,k.oleo),1));
    }else Shader.SetGlobalVector("_RollingWheels",Vector4.zero);
    bool near=launchWatch||(cam.transform.position-hull.position).sqrMagnitude<500*500;
    for(int i=0;i<8;i++){
       if(!near){if(crew[i]!=null)crew[i].obj.SetActive(false);continue;}
       if(crew[i]==null)crew[i]=new Deckhand(i%3==0?0:1);
       var a=crew[i];var tr=a.obj.transform;
       if(!a.obj.activeSelf)a.obj.SetActive(true);
       if(tr.parent!=hull)tr.SetParent(hull,false);
       tr.localPosition=Stations[i];
       tr.localRotation=Quaternion.Euler(0,Stations[i].x<0?i==0?119:126:-128,0);
       if(i==0)a.Pose(real,Cue(q));else DirectPassingCrew(i,q,a);
    }
 }

 // Preserve the tail number through the hand-off from a detailed takeoff
 // model to an existing airborne Raid rig. Catch-up time increases by
 // section, so the last machines cannot jump to a wing several km away.
 void JoinLaunchFlight(){
    float q=LaunchClock;
    for(int i=1;i<15;i++){
       var a=ai[i-1];
       float age=q-ClearBow[i]-10.8f;
       if(q<=ClearBow[i]+10.8f||launchWatch){
          if(a.obj.activeSelf)a.obj.SetActive(false);
          continue;
       }
       int row=(i-1)/2;float side=i%2==1?1:-1;
       float mix=S(1,54+30*i,age);
       var spacing=new Vector3(side*(38+26*row),10+row*3,-24-34*row);
       var slot=f.pos+Quaternion.Euler(0,f.yaw,0)*(spacing+Airstream.Drift(real,i)*2.3f);
       var facing=Quaternion.Euler(-f.pitch,f.yaw+Sin(real*.2f+i),-f.bank*.7f)*Airstream.Buffeting(real,i);
       if(mix<1){
          var k=RunPose(i,ClearBow[i]+10.8f);
          float launch=elapsed-age;
          var release=CarrierRotation(launch);
          var start=CarrierCentre(launch)+release*k.p;
          Vector3 dir=release*k.r*Vector3.forward;
          float v=ShipSpeed+k.speed;
          float distance=v*age+(124-v)*(age-28*(1-Exp(-age/28)));
          float across=Vector3.Dot(dir,ShipHeading*Vector3.right)*v*age*Exp(-age*.19f);
          float spread=S(2,23,age);
          var offset=new Vector3(Lerp(across,spacing.x-k.p.x,spread),(454-start.y)*(1-Exp(-age*.037f)),distance);
          var climb=start+ShipHeading*(offset+Airstream.Drift(real,i)*spread);
          slot=Vector3.Lerp(climb,slot,mix);
          var level=Quaternion.Euler(-9*Exp(-age*.037f),course+side*2*(1-spread),-side*4*(1-spread));
          var heading=Quaternion.Slerp(release*k.r,level,S(0,8,age));
          facing=Quaternion.Slerp(heading,facing,mix);
       }
       // A human leader may double back during assembly. Keep a vertical
       // passing lane when that puts a joining aircraft across another one.
       if(mix<1){
          slot=ClearJoin(slot,f.pos);
          for(int j=0;j<i-1;j++)if(ai[j].obj.activeSelf)slot=ClearJoin(slot,ai[j].t.position);
       }
       bool show=(slot-f.pos).sqrMagnitude<8000*8000;
       if(a.obj.activeSelf!=show)a.obj.SetActive(show);
       if(!show)continue;
       a.t.SetPositionAndRotation(slot,facing);
       a.Pose(real+i*2.107f);
    }
 }

 static Vector3 ClearJoin(Vector3 slot,Vector3 ahead){
    var d=slot-ahead;float h=d.x*d.x+d.z*d.z;
    if(h<70*70&&Abs(d.y)<10){
       float rise=8*(1-S(18*18,70*70,h));
       slot.y=ahead.y+(d.y<0?-1:1)*Max(Abs(d.y),rise);
    }
    return slot;
 }

 // -launchcheck 1 runs the real deck and flight integrators without drawing
 // thousands of intermediate frames. The original -verify and -deckcheck
 // paths are unchanged. Cover a brake hold, camera return, the complete
 // observed launch, delayed handoff to manual control and a clean restart.
 void CheckPlayerLaunch(){
    launchCheck=simTest=true;mission=type=0;
    bool pass=true;
    for(int weather=0;weather<=2;weather++){
       sea.weather=weather;
       Launch(false);
       const float dt=1/75f;
       for(int i=0;i<750;i++){elapsed+=dt;real+=dt;Navigate(dt);}
       pass&=deck&&run==0&&Abs(deckClock-SignalHold)<.002f&&view==1&&CanWatchLaunch;
       ToggleLaunchWatch();ToggleLaunchWatch();
       pass&=!launchWatch&&!auto&&view==1;
       ToggleLaunchWatch();
       float minHeight=1000,minSpeed=1000,maxError=0,bowTime=-1,bowSpeed=0;
       int cleared=0;
       for(int i=0;i<13500&&!dead&&launchWatch;i++){
          elapsed+=dt;real+=dt;
          sea.breeze=SeaState.Sample(10.1f,travel/range,weather,elapsed).wind;
          Navigate(dt);
          if(deck&&LaunchClock<ClearBow[0]-1.36f){
             float level=(leadRoll.p+leadRoll.r*new Vector3(-1.837f,-1.886f+leadRoll.oleo,.715f)).y-.406f;
             maxError=Max(maxError,Abs(level-DeckHeight));
          }
          if(!deck){
             if(bowTime<0){bowTime=elapsed;bowSpeed=f.ias;}
             minHeight=Min(minHeight,f.pos.y);minSpeed=Min(minSpeed,f.ias);
          }
          while(cleared<15&&LaunchClock>=ClearBow[cleared])cleared++;
          if(launchWatch&&LaunchClock>=LongDeck)LeaveLaunchWatch();
       }
       pass&=!dead&&!deck&&!launchWatch&&!auto&&rate==0&&view==1&&cleared==15&&minHeight>12&&minSpeed>42&&gear>.99f&&flap<.01f&&maxError<.01f;
       Debug.Log("LAUNCH TEST weather="+weather+" cleared="+cleared+" bowTime="+bowTime+" IAS="+bowSpeed+" floor="+minHeight+" minIAS="+minSpeed+" wheelError="+maxError+" travel="+travel+" pass="+pass);
    }
    Launch(true,true);
    pass&=contact&&!vfLaunch&&!CanWatchLaunch;
    Debug.Log("PLAYER LAUNCH RESULT "+(pass?"PASS":"FAIL"));
    Application.Quit(pass?0:1);
 }
}
