using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie {
 static readonly string[] typeId={"f4u","sb2c","tbm","hellcat"};
 static readonly string[] planeName={"F4U-1D   海盗","SB2C-4   地狱俯冲者","TBM-3   复仇者","F6F-5   地狱猫"};
 static readonly string[] jobs={"扫射压制","俯冲轰炸","低空投雷","侦察摄影"};
 static readonly string[] hullId={"bunkerhill","essex","bataan","cabot","hornet","hancock","bennington","belleauwood","sanjacinto","yorktown","intrepid","langley","hanazuki","kaya","maki","threadfin","hackleback","shiga","cd194"};
 static readonly string[] hullName={"邦克山 CV-17","埃塞克斯 CV-9","巴丹 CVL-29","卡伯特 CVL-28","大黄蜂 CV-12","汉考克 CV-19","本宁顿 CV-20","贝劳伍德 CVL-24","圣哈辛托 CVL-30","约克城 CV-10","无畏 CV-11","兰利 CVL-27","花月","榧","槙","细鳞潜鱼 SS-410","刺背鱼 SS-295","志贺","海防第194号"};
 const float course=146.70307f,range=408433.875f;
 static Vector3 Route=>Quaternion.Euler(0,course,0)*Vector3.forward;
 static float Bearing(Vector3 d)=>Repeat(Atan2(d.x,d.z)*Rad2Deg,360);
 static float Slope(Vector3 d)=>Asin(Clamp(d.normalized.y,-1,1))*Rad2Deg;
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 int type,rate,photo,hitCount,heavyHits,sorties,menuPage;
 float run,airTime,elapsed,gear,flap,travel,holdAlt,lookX,lookY,guns,rockDelay,danger,lossTime,resume,filmRate=1;
 bool deck,contact,gearUp,crewOn,was,dead,success,turnOut,mapOpen,settings,simTest;
 string note="",result="";float noted;
 Vector3 destination,origin,avoid,exitPoint;
 Vector3 Aim=>Quaternion.Euler(-f.aimPitch,f.aimYaw,0)*Vector3.forward;
 Vector3 Target=>mission!=0?HistoryTarget:contact?fleet[0].t.position+Vector3.up*12:destination;
 float Remaining{get{var d=Target-f.pos;d.y=0;return d.magnitude;}}
 int[] rates={1,8,32,128};
 GameObject[] other=new GameObject[hullId.Length];
 Rig[] squad=new Rig[5]; Rig backup;
 ActionFX fx;Sounding sound;
 void Note(string s,float d=3.2f){note=s;noted=d;}
 GameObject Ship(int n){if(other[n]==null)other[n]=Hangar.Get(hullId[n]);if(n==0)sea.carrier=other[n].transform;return other[n];}
 void ClearOther(){foreach(var v in other)if(v)v.SetActive(false);}
 void HideAll(){
    sea.blur?.Reset();sea.blurReady=false;
    if(mode==Mode.Fleet)StopWatch();
    ClearBoard();
    EndPlayerLaunch();
    foreach(var a in fleet)a.obj.SetActive(false);ClearOther();foreach(var r in squad)if(r!=null)r.obj.SetActive(false);HideWings();
    fx.Begin();fx.End();if(exhibit)exhibit.SetActive(false);craft.obj.SetActive(false);if(backup!=null)backup.obj.SetActive(false);
    RestoreHull();ClearExtra();HideInterlude();Lock(false);
 }
 void Lock(bool b){bool l=b&&!staging&&!TouchMode;Cursor.lockState=l?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!l;}
 partial void ClearExtra();
 partial void People(float sec,bool atSea);
 partial void SetUp(){
   backup=craft;fx=new ActionFX(cam);sound=gameObject.AddComponent<Sounding>();sound.Init();
   for(int i=0;i<squad.Length;i++){squad[i]=new Rig(Hangar.Get(i<3?"f4ul":i==3?"tbml":"sb2cl"));if(i<3)AirNumber.Mark(squad[i].obj,111+i);squad[i].obj.SetActive(false);squad[i].Pose(0);}
   SetupScars();if(!TouchMode)SetupWings();Recordings();InitUI();FilmInit();ReviewWatches();
   if(Switch("launchcheck")!=null)CheckPlayerLaunch();
   else if(Switch("verify")!=null){simTest=true;TestNav();}
   else if(Switch("campaign")!=null){simTest=true;TestHistory();}
   else if(!staging&&!guiTest)Intro();
 }
 void Aircraft(int n){
   if(craft!=null&&craft!=backup)Destroy(craft.obj);
   backup.obj.SetActive(false);craft=n==0?backup:new Rig(Hangar.Get(typeId[n]));craft.obj.SetActive(true);
   craft.Gear(1,0);
 }
 void Menu(){
   HideAll();Aircraft(0);mode=Mode.Home;paused=settings=hide=mapOpen=help=false;cam.orthographic=false;view=0;sea.day=.7f;real=0;LogbookScene(real);
 }
 void Launch(bool ai,bool startHere=false){
   if(mission!=0){HistoryStart(ai,startHere);return;}
   HideAll();mode=Mode.Air;auto=ai;view=0;paused=dead=success=hide=mapOpen=settings=turnOut=false;
   Aircraft(type);cam.orthographic=false;f=new Flight{type=type};rate=0;gearUp=contact=false;deck=true;
   run=airTime=elapsed=travel=lookX=lookY=guns=rockDelay=danger=lossTime=gear=resume=0;flap=20;holdAlt=480;
   photo=hitCount=heavyHits=sorties=0;result="";destination=Route*range;origin=Vector3.zero;
   t=0;real=0;noted=0;lost=0;Array.Clear(smoke,0,smoke.Length);shot.Clear();sparks.Clear();tip.Clear();foreach(var s in fleet){s.suppress=0;s.hp=1;}
   f.pos=new Vector3(0,19.31f,0);f.speed=f.ias=23;f.pitch=12.46f;f.bank=0;f.yaw=f.aimYaw=course;f.aimPitch=6;
   f.flaps=true;f.throttle=ai?1:0;f.rpm=840;f.map=11;f.heat=128;f.vel=Vector3.zero;
   if(type!=0){f.rockets=0;f.rounds=type==1?400:type==2?800:2400;}if(type==3)f.bomb=0;
   if(startHere||type==3){Enter(false);}
   else if(type==0&&(!simTest||launchCheck)){
      BeginPlayerLaunch();Formation(0,0);
      Note(ai?"自动放飞  ·  F3 舰艏观测    /    V 切换视角":"长按 W 推满油门，等候放飞手势    /    F3 舰艏观测",8);
   }else{Formation(0,0);Note(ai?"编队托管 · 自动离舰后加速巡航":"长按 W 加油门至全功率，沿甲板中线起飞",8);}
   sea.Conditions(real,0,ClockHour,contact?1:0);Lock(true);
 }
 void Enter(bool arrival){
   EndPlayerLaunch();
   ClearOther();ClearExtra();contact=true;deck=false;gearUp=true;gear=1;flap=0;rate=0;t=0;
   foreach(var a in fleet)a.Sail(type==3?-52:0,0,0);
   if(!arrival){
     travel=range-3680;f.pos=type==3?new Vector3(-2200,535,2900):new Vector3(-3010,460,-815);
     f.speed=f.ias=type==2?92:type==1?112:135;f.rpm=2440;f.heat=191;
     f.aimYaw=f.yaw=Bearing(new Vector3(135,0,279)-f.pos);
     f.pitch=f.aimPitch=type==2?-5: -7.2f;f.vel=f.forward*f.speed;
   }else{
     f.pos-=destination;destination=Vector3.zero;
   }
   f.throttle=.73f;f.flaps=false;f.load=1;f.aoa=.6f;
   Note(type==0?"压制大和号防空火力 · R 火箭 / 左键扫射 / 空格投弹":type==1?"按 H 开启减速板，进入俯冲后空格投弹":type==2?"高度 15–75 米，低速平飞，空格投雷":"将大和号置于镜头中央，按空格摄影",7);
 }
 void Formation(float clock,float dt){
   if(contact)return;float d=travel;
   if(d>17500&&!launchWatch){ClearOther();return;}
   Quaternion rot=Quaternion.Euler(0,course,0);
   for(int i=0;i<12;i++){
     var hull=Ship(i);hull.SetActive(true);
     if(i==0&&vfLaunch){
        hull.transform.SetPositionAndRotation(CarrierCentre(clock),CarrierRotation(clock));continue;
     }
     Vector3 local=i==0?new Vector3(1.6f,0,109):new Vector3((i%2==1?-1:1)*(1090+200*i),0,(i%3-1)*1100+(i/4)*2500);
     hull.transform.SetPositionAndRotation(origin+rot*(local+Vector3.forward*clock*14.1f),rot*Quaternion.Euler(.18f*Sin(clock*.51f),0,.39f*Sin(clock*.73f+i)));
   }
 }
 void DeckStep(float dt){
   f.aimPitch=Clamp(f.aimPitch,3,13);f.aimYaw=course;f.yaw=course;
   if(auto)f.throttle=1;
   f.rpm=Lerp(f.rpm,810+1890*f.throttle,1-Exp(-3*dt));f.map=11+43*f.throttle;
   float accel=3.91f*f.throttle-.18f-.000198f*f.speed*f.speed;
   if(f.throttle>.84f||run>.01f)run=Max(0,run+accel*dt);
   float effective=run+14.1f-Vector3.Dot(sea.breeze,Route);
   f.speed=f.ias=effective;travel+=run*dt;f.pitch=Lerp(type==1?13.32845f:type==2?11.0962f:12.4655f,5.3f,S(28,46,effective));
   f.vel=Route*(run+14.1f);float a=f.pitch*Deg2Rad;
   f.pos=Ship(0).transform.TransformPoint(-1.6f,17.2f+(type==1?1.807f*Cos(a)-.431f*Sin(a)+.418f:type==2?1.822f*Cos(a)-.533f*Sin(a)+.425f:1.886f*Cos(a)-.715f*Sin(a)+.406f),-109+travel);
   f.load=1;
   if((effective>52&&travel>115)||travel>=225){
     if(effective<43){Lose("离舰空速不足");return;}
     deck=false;f.pitch=3.8f;f.aoa=9;f.aimPitch=Max(6,f.aimPitch);f.load=1.17f;Note("离舰 · G 收起落架，F 收襟翼，Y 可交给飞行教官",6);
   }
 }
 void Lose(string why){if(dead)return;dead=true;result=why;lossTime=0;Note(why);}
 void Navigate(float dt){
   if(deck){if(vfLaunch)PlayerRoll(dt);else DeckStep(dt);return;}
   airTime+=dt;float d=Remaining;
   if(!contact){
     if(auto){
       if(airTime>1.9f)gearUp=true;
       if(f.ias>68)f.flaps=false;
       float cruise=Min(holdAlt,130+airTime*7);
       var courseVec=(destination-f.pos).normalized*f.speed;
       f.aimYaw=Bearing(courseVec-sea.breeze*S(18,60,airTime));
       f.aimPitch=Clamp((cruise-f.pos.y)*.064f,-6,8);f.throttle=f.speed<108?1:.79f;
       if(!launchWatch&&airTime>22&&rate==0&&resume==0&&d>9000)rate=3;
     }
     if(d<9500)rate=0;
   }else if(auto)Instructor(dt);
   gear=MoveTowards(gear,gearUp?1:0,dt*.235f);flap=MoveTowards(flap,f.flaps?20:0,dt*9);
   f.gearDrag=1-gear;
   float roll=0,el=0,rd=0;
   if(!auto&&!simTest&&!staging){
      roll=Axis(KeyCode.D,KeyCode.A);rd=Axis(KeyCode.E,KeyCode.Q);el=Axis(KeyCode.UpArrow,KeyCode.DownArrow);
   }
   var wind=sea.breeze;
   if(vfLaunch&&airTime<3.4f)wind=Vector3.Lerp(Vector3.Project(wind,Route),wind,S(0,3.4f,airTime));
   wind+=Airstream.Wind(airTime,sea.rain,f.pos.y);
   f.Step(dt,roll,el,rd,!auto&&K(KeyCode.LeftShift),wind,airTime);
   if(!contact){
     travel=range-Remaining;
     if(!launchWatch&&f.pos.sqrMagnitude>7.2e7f){Vector3 shift=new Vector3(f.pos.x,0,f.pos.z);origin-=shift;destination-=shift;f.pos-=shift;}
     if(Remaining<5750)Enter(true);
     if(Remaining>range+25000)Lose("偏离编队航线");
   }else{
     if(Remaining>15300)Lose("飞离任务空域");
     if(!turnOut&&Remaining<340){turnOut=true;exitPoint=f.pos+f.forward*3900;exitPoint.y=435;sorties++;}
     if(turnOut&&Remaining>2770){turnOut=false;}
     foreach(var a in fleet)if(a.live&&a.Contact(f.pos,2)){Lose("撞击舰体");break;}
   }
   if(f.pos.y<2)Lose("触海");if(f.hp<=0)Lose("机体失去控制");
 }

 void Instructor(float dt){
    Vector3 target=Target;float d=Remaining;
    bool torp=type==2&&f.bomb==1,bomber=type==1&&f.bomb==1;
    if(turnOut||t>207){f.aimPitch=Clamp((450-f.pos.y)*.04f,-5,14);if(t<=207)f.aimYaw=Bearing(exitPoint-f.pos);f.throttle=.86f;f.brake=false;return;}
    if(type==3){target.y=375;f.aimYaw=Bearing(target-f.pos);f.aimPitch=d<2400?Slope(Target-f.pos):-.5f;f.throttle=.56f;if(d<1910&&photo==0)Photograph();return;}
    float eta=Min(22,d/Max(f.speed,60));target+=fleet[0].lastVel*eta;var dif=target-f.pos;
    float lead=Bearing(dif-sea.breeze*eta);
    if(torp&&d<2450){
       float fall=Clamp((f.vel.y+Sqrt(Sq(f.vel.y)+19.62f*Max(0,f.pos.y-1.23f)))/9.81f,0,3.7f);
       Vector3 horizontal=new Vector3(f.vel.x,0,f.vel.z),line=Target-f.pos;line.y=0;
       float air=horizontal.magnitude*fall;
       float lo=fall,hi=fall+65;
       for(int r=0;r<11;r++){
         float mid=(lo+hi)*.5f;
         float remaining=(line+fleet[0].lastVel*mid).magnitude;
         if(remaining>air+(mid-fall)*17.2f)lo=mid;else hi=mid;
       }
       Vector3 aim=(line+fleet[0].lastVel*lo).normalized*horizontal.magnitude;
       lead=LerpAngle(lead,Bearing(aim-sea.breeze),1-S(1650,2450,d));
       lead+=Clamp(DeltaAngle(f.yaw,lead)*1.6f,-7,7)*(1-S(950,1750,d));
    }
    f.aimYaw=lead;f.throttle=torp?.38f:bomber?.52f:.78f;f.brake=bomber&&d<1750;
    bool align=Abs(DeltaAngle(f.yaw,lead))<24;
    f.aimPitch=!align?Clamp((405-f.pos.y)*.045f,-7,11):torp?Clamp((39-f.pos.y)*.14f,-11,5):bomber&&d>1400?Clamp((717-f.pos.y)*.042f,-8,8):Clamp(Slope(dif)+.8f,-37,12);
    if(torp&&f.pos.y<125)f.aimPitch=Clamp((42-f.pos.y)*.055f,-3,4);
    if(!torp&&(f.pos.y<115||d<450))f.aimPitch=12;
    if(torp&&d<495)f.aimPitch=10;
    if(align&&d<1330&&d>330){
       if(type==0&&f.rockets>0&&rockDelay<=0)Fire(1);
       if(guns<=0&&type==0)Fire(0);
       if(f.bomb>0&&(torp?(d<615&&f.pos.y<75&&Abs(f.pitch)<9):Vector3.Dot(f.BombPoint()-target,f.forward)>-14))Fire(2);
    }
    if(f.pos.y<25)f.aimPitch=12;
 }
 void PilotInput(float dt){
    if(vfLaunch&&LaunchInput())return;
    if(Down(KeyCode.Y)){auto=!auto;rate=0;resume=0;f.aimPitch=f.pitch;f.aimYaw=f.yaw;Note(auto?"已交给飞行教官 · Y 接管":"手动操纵");}
    if(Down(KeyCode.V))view=(view+1)%(type==3?2:3);
    if(Down(KeyCode.G)&&!deck)gearUp=!gearUp;
    if(Down(KeyCode.F)&&(!vfLaunch||!deck))f.flaps=!f.flaps;
    if(Down(KeyCode.H)&&type==1)f.brake=!f.brake;
    if(Down(KeyCode.T)&&!deck){rate=(rate+1)%(contact?2:4);resume=1;if(rate>0)auto=true;}
    if(Down(KeyCode.J)&&!contact&&!deck){if(mission==0)Enter(false);else Gate();}
    if(Down(KeyCode.X)&&contact){f.aimYaw=Bearing(Target-f.pos);f.aimPitch=Slope(Target-f.pos);}
    bool look=K(KeyCode.C);
    float dx=AX,dy=AY;
    if(look){lookX=Clamp(lookX+2*dx,-160,160);lookY=Clamp(lookY-dy*2,-60,68);}else{lookX=lookY=0;}
    if(auto)return;
    if(!look){
      f.aimYaw=Repeat(f.aimYaw+dx*1.42f,360);f.aimPitch=Clamp(f.aimPitch+dy*1.42f,-78,79);
    }
    if(Abs(Axis(KeyCode.UpArrow,KeyCode.DownArrow))>.08f){f.aimPitch=f.pitch;f.aimYaw=f.yaw;}
    f.throttle=Clamp01(f.throttle+dt*(Axis(KeyCode.W,KeyCode.S)+Axis(KeyCode.LeftShift,KeyCode.LeftControl))*.65f+Wheel*.048f);
    if(!deck){
      if(mission!=0){if(Down(KeyCode.Space))Drop();if(Held(0)&&mission==2)HistoryGuns();return;}
      if(Held(0)&&guns<=0&&type!=3)Fire(0);
      if(Down(KeyCode.R))Fire(1);
      if(Down(KeyCode.Space)){if(type==3)Photograph();else Fire(2);}
    }
 }
 void Air(float dt,bool inputs=true){
   if(inputs)PilotInput(dt);
   float duration=dt*rates[rate];int steps=Max(1,CeilToInt(duration*75));float sub=duration/steps;
   for(int j=0;j<steps;j++){
     elapsed+=sub;real+=sub;guns-=sub;rockDelay-=sub;danger=Max(0,danger-sub*.8f);
     if(dead){lossTime+=sub;f.pos+=f.vel*sub;f.vel.y-=sub*19;f.pos.y=Max(-3,f.pos.y);f.bank+=sub*35;if(lossTime>2.8f){Finish();break;}continue;}
     if(contact){
        t+=sub;foreach(var a in fleet)a.Sail(type==3?-52+t*.1f:t,real,sub);
        if(t>=238||type==3&&t>78){Finish();break;}
     }
     Navigate(sub);Ballistic(sub);
     if(launchWatch&&(dead||LaunchClock>=LongDeck))LeaveLaunchWatch();
   }
   if(mode!=Mode.Air)return;
   if(!contact)Formation(elapsed,dt);
   sea.day=1;sea.Conditions(real,0,contact?ClockHour:Lerp(10.1f,12.5f,Clamp01(travel/range)),contact?1:travel/range);
   craft.t.SetPositionAndRotation(f.pos,vfLaunch&&!dead?PlayerRotation():f.attitude);
   craft.Pose(real,!launchWatch&&(view==1||view==2&&type!=3),f.rockets,f.bomb==1,f.aileron,f.elevator,f.rudder);
   craft.Gear(gear,flap);
   if(vfLaunch)PlayerWheels();
   craft.Meters(f,ClockHour);
   FlightCam(dt);
   fx.Begin();
   if(contact){
      if(type!=3)Raid(t,duration,true);else{foreach(var a in fleet)Stack(a);ReconWing(t);}
   }else{
      if(travel<17500||launchWatch)fx.Stack(Ship(0).transform.TransformPoint(12,32,-15),sea.breeze-Route*13,3.7f,real,false,7);
      if(vfLaunch)JoinLaunchFlight();else CrossWing();
   }
   Traces(duration);Condense(duration);
   if(vfLaunch)PlayerDeck();else People(real,contact);
   fx.End();
   if(dead){fx.Burst(f.pos,16,lossTime);fx.End();}
 }
 void FlightCam(float dt){
    if(launchWatch&&!dead){BowCamera(Ship(0).transform);return;}
    bool zoom=!staging&&Held(1);
    cam.nearClipPlane=view==1||view==2&&type!=3?.026f:.25f;Vector3 p=f.pos;
    Quaternion head=Quaternion.Euler(deck?4:-f.pitch,f.yaw,-f.bank*.28f);
    if(view==0){
       head*=Quaternion.Euler(8+lookY,lookX,0);
       float dist=type==0?19:22;var c=p+head*new Vector3(0,2.43f,-dist);c.y=Max(deck?18.6f:2.8f,c.y);
       cam.transform.SetPositionAndRotation(c,head);cam.fieldOfView=zoom?27:54;
    }else if(type!=3){
       cam.transform.SetPositionAndRotation(craft.t.TransformPoint(Eye),craft.t.rotation*Quaternion.Euler((view==1?5:32)+lookY,lookX,0));cam.fieldOfView=zoom?38:view==1?73:45;
       if(vfLaunch&&deck&&view==1&&deckClock<10.6f&&!zoom&&lookX==0&&lookY==0)SignalLook();
    }else{
       cam.nearClipPlane=.22f;cam.transform.SetPositionAndRotation(p+f.forward*4.4f,f.attitude*Quaternion.Euler(lookY,lookX,0));cam.fieldOfView=zoom?25:62;
    }
    if(!deck)cam.transform.rotation*=Airstream.Camera(real,102,(view==0?.36f:.51f)*(1+sea.rain+danger*.9f));
    if(dead){View(f.pos+new Vector3(32,21,-39),f.pos,56);}
    else if(type!=3&&contact&&t>=216){FinalCamera(t);if(t>217)craft.obj.SetActive(false);}
 }
 void CrossWing(){
    for(int j=0;j<squad.Length;j++){
       var a=squad[j];bool show=!deck&&airTime>10&&f.pos.y>10;a.obj.SetActive(show);
       if(show){
         float off=(j%2==0?1:-1)*(35+j*19);
         var form=Quaternion.Euler(0,f.yaw,0);
         var slot=new Vector3(off+3.1f*Airstream.N(.31f*real,74+j),7+Sin(real*.3f+j)*3,18+j*16+Sin(real*.21f+j)*8);
         a.t.SetPositionAndRotation(f.pos+form*(slot+Airstream.Drift(real,j)*2.2f),
            Quaternion.Euler(-f.pitch,f.yaw+Sin(real*.2f+j),-f.bank*.7f)*Airstream.Buffeting(real,j));
         a.Pose(real+j*.57f);a.Gear(1,0);
       }
    }
 }
 float ClockHour=>type==3?8.53f+t/3600:contact?12+Timeline(t)/60:10.1f+elapsed/3600;
 static float Timeline(float sec){
   float[] times={0,12,19,27,40,70,100,125,147,180,187,212,224,238};float[] minute={32,37,40,43,50,62,82,93,102,122,125,137,143,144};
   for(int j=1;j<times.Length;j++)if(sec<times[j])return Lerp(minute[j-1],minute[j],InverseLerp(times[j-1],times[j],sec));return 144;
 }
 void Finish(){
   EndPlayerLaunch();
   success=!dead&&(type==3?photo>0:type==0?hitCount>0:heavyHits>0);if(!dead)result=success?"任务达成":"未达成个人目标";
   mode=Mode.Report;Lock(false);
 }
 void Photograph(){
   Vector3 d=Target-f.pos;
   if(contact&&d.magnitude<2550&&Vector3.Angle(f.forward,d)<13&&Abs(f.bank)<38){photo++;photoLight=1;nextPhoto="EastChinaSea-"+DateTime.Now.ToString("yyyyMMdd_HHmmssfff");Note("已取得有效侦察照片 · 保持接触至编队接替");}
   else Note("目标需在 2.55 公里内，平稳对正机头");
 }
 static float Sq(float x)=>x*x;
 void TestNav(){
   for(int k=0;k<4;k++){
     type=k;Launch(true);for(int j=0;j<7800&&mode==Mode.Air;j++){
        Air(.05f,false);if(j%400==0||j==280)Debug.Log("TEST "+type+" elapsed="+elapsed+" alt="+f.pos.y+" speed="+f.speed+" range="+Remaining+" T="+t+" hits="+hitCount+" bomb="+f.bomb+" hp="+f.hp);
     }
     Debug.Log("RESULT "+type+" "+result+" / "+hitCount+" / "+heavyHits+" / "+f.pos+" / "+t);
   }
   Application.Quit();
 }
}
