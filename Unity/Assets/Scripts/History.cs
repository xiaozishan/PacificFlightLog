using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static ActionFX;
public partial class Sortie {
 Ports harbor;
 int portKey;
 GameObject detachment,flatTop,victim;
 Rig[] escort;
 Deckhand[] staff;
 Transform[] parked;
 bool departure,flightIn,exitLeg;
 float bay,release,flashAge,sink,deckZ,deckVelocity,exitTime,warningTime;
 int roundsLeft;
 Vector3 HistoryTarget=>departure?new Vector3(0,225,3150):new Vector3(0,mission==1?10:5,0);
 string HistoryLabel=>departure?"撤离方向":mission==1?"滨水厂区":mission==2?"军用运输舰":"西弗吉尼亚";
 bool Japanese=>mission==3;
 float RunHeight=>Japanese?18.5f:17.2f;
 void HideHistory(){
   if(illustration!=null)illustration.obj.SetActive(false);
   if(harbor!=null)harbor.obj.SetActive(false);
   if(detachment)detachment.SetActive(false);
   sea.carrier=null;
 }
 GameObject AddHistory(string id,float x,float y,float z,float angle){
    var o=Hangar.Get(id);o.transform.SetParent(detachment.transform,false);
    o.transform.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,angle,0));return o;
 }
 void PortWorld(){
    if(harbor!=null&&portKey==mission){
       harbor.obj.SetActive(true);detachment.SetActive(true);harbor.Damage(0);
       if(victim)victim.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,90,0));
       if(flatTop)sea.carrier=flatTop.transform;
       return;
    }
    if(harbor!=null){harbor.obj.SetActive(false);Destroy(harbor.obj);}
    if(detachment){detachment.SetActive(false);Destroy(detachment);}
    portKey=mission;harbor=new Ports(mission);
    detachment=new GameObject("Historical aircraft and ships • "+opDates[mission]);
    victim=flatTop=null;staff=null;
    if(Japanese){
       victim=AddHistory("bb48",0,0,0,90);
       AddHistory("bb43",0,0,37,90);AddHistory("bb37",226,0,0,90);AddHistory("bb46",226,0,37,90);
    }else if(mission==2){
       victim=AddHistory("maru",0,0,0,90);
       AddHistory("maru",347,0,-548,23);AddHistory("maru",-580,0,-180,111);
       AddHistory("maru",535,0,357,69);AddHistory("maru",-340,0,526,-9);
       AddHistory("maru",694,0,-120,111);
    }
    if(mission!=2){
       flatTop=AddHistory(Japanese?"akagi":"cv8",0,0,-14400,0);
       staff=new Deckhand[4];
       for(int k=0;k<staff.Length;k++){
          var a=staff[k]=new Deckhand(Japanese?2:k==0?0:1,Japanese);
          var j=a.obj.transform;j.SetParent(flatTop.transform,false);
          j.localPosition=new Vector3(Japanese?10.8f:-13.64f,RunHeight+.016f,(Japanese?-29:-18)+k*20.73f);
          j.localRotation=Quaternion.Euler(0,Japanese?-127:125,0);
       }
       sea.carrier=flatTop.transform;parked=new Transform[Japanese?7:6];
       for(int i=0;i<parked.Length;i++){
          var standby=new Rig(Hangar.Get(PlaneKey+"l"));standby.Pose(i,false,0,true,0,0,0,true);standby.Gear(0,14);
          var tr=standby.t;tr.SetParent(flatTop.transform,false);
          tr.localPosition=new Vector3(Japanese?0:(i%2==0?-2:1),RunHeight+(Japanese?1.963f:2.1955f),Japanese?-49-i*10.5f:-42-i*14.85f);
          tr.localRotation=Quaternion.Euler(Japanese?-12.16f:0,0,0);parked[i]=tr;
       }
    }
    escort=new Rig[mission==1?2:5];
    for(int i=0;i<escort.Length;i++){
      var a=escort[i]=new Rig(Hangar.Get(PlaneKey+"l"));a.t.SetParent(detachment.transform,false);
      a.Gear(1,0);a.Pose(0,false,0,true);a.obj.SetActive(false);
    }
 }
 void HistoryStart(bool ai,bool startHere){
    HideAll();mode=Mode.Air;auto=ai;view=0;type=Japanese?2:0;
    paused=dead=success=hide=mapOpen=settings=help=turnOut=departure=flightIn=exitLeg=false;
    cam.orthographic=false;PortWorld();
    if(craft!=backup)Destroy(craft.obj);
    craft=new Rig(Hangar.Get(PlaneKey));craft.obj.SetActive(true);
    f=new Flight{type=type,historic=mission};
    t=real=elapsed=airTime=travel=flap=lookX=lookY=gear=run=lossTime=resume=bay=release=exitTime=warningTime=danger=guns=0;
    sink=flashAge=-1;rate=photo=sorties=heavyHits=hitCount=roundsLeft=0;noted=0;result="";
    shot.Clear();sparks.Clear();tip.Clear();contact=false;dead=false;deck=true;gearUp=false;
    f.rockets=0;f.bomb=Japanese?1:4;f.rounds=mission==2?1600:0;
    f.aimYaw=f.yaw=f.bank=0;f.pitch=Japanese?12.16f:0;f.aimPitch=7;
    f.throttle=ai?1:0;f.speed=f.ias=Japanese?20.5f:27.2f;f.rpm=800;f.heat=118;f.flaps=true;flap=20;
    f.vel=Vector3.zero;deckZ=Japanese?-35:-24.45f;deckVelocity=0;
    if(mission==2||startHere)Gate();
    else{DeckRun(0);Note("加至全油门离舰，收轮后跟随编队。J 跳转至目标区。",9);}
    sea.Conditions(0,0,11,.5f);Lock(true);
 }
 void Gate(){
    contact=true;gearUp=true;deck=false;gear=1;flap=0;rate=0;t=0;f.flaps=false;
    f.aimYaw=f.yaw=f.bank=0;f.pitch=f.aimPitch=0;f.throttle=.69f;f.aoa=.92f;
    f.pos=new Vector3(0,mission==1?435:mission==2?117:85,mission==2?-6460:-5260);
    f.speed=f.ias=Japanese?75:106;f.vel=f.forward*f.speed;airTime=25;f.rpm=2240;
    Note(Japanese?"珍珠港   /   低空平飞，空格投雷，随后撤出港口":mission==1?"东京湾   /   对准临港军工厂房，空格投弹，然后撤离":"辛普森港   /   低空进入，对运输舰投弹，越过港口后爬升",8);
 }
 void DeckRun(float dt){
    if(auto)f.throttle=1;
    f.rpm=Lerp(f.rpm,820+1820*f.throttle,1-Exp(-3*dt));f.map=11+42*f.throttle;
    if(f.throttle>.83f||deckVelocity>.02f)deckVelocity=Max(0,deckVelocity+dt*((Japanese?3.92f:2.69f)*f.throttle-.12f-.00016f*f.speed*f.speed));
    deckZ+=deckVelocity*dt;f.speed=f.ias=deckVelocity+(Japanese?20.5f:27.2f);
    f.pitch=Japanese?Lerp(12.16f,5,S(26,45,f.speed)):5*S(44,54,f.speed);
    float a=f.pitch*Deg2Rad;
    float center=Japanese?1.697f*Cos(a)-.4995f*Sin(a)+.409f:1.5986f*Cos(a)+.47625f*Sin(a)+.5969f;
    f.pos=flatTop.transform.TransformPoint(Japanese?0:-1.8f,RunHeight+center,deckZ);
    f.yaw=f.aimYaw=0;f.bank=0;f.aimPitch=6;f.load=1;f.vel=Vector3.forward*(deckVelocity+14);
    if(deckZ>119){
       if(f.speed<(Japanese?43:50)){Lose("离舰空速不足");return;}
       deck=false;f.pitch=3.7f;f.aimPitch=5;f.aoa=Japanese?6:8.4f;Note("离舰   /   G 收起落架    F 收襟翼    J 直达接敌点",7);
    }
 }
 void HistoryGuns(){
    if(guns>0||f.rounds<4||!contact||dead)return;f.rounds-=4;guns=.083f;sound.Gun();
    for(int j=-1;j<2;j+=2)shot.Add(new Track{kind=0,p=f.pos+craft.t.right*j*1.3f,v=f.forward*860+f.vel});
 }
 void Drop(){
    if(!contact||dead||f.bomb<=0||release>0)return;
    if(Japanese&&(f.pos.y<15||f.pos.y>85||Abs(f.bank)>20||f.ias>110||Abs(f.pitch)>12)){
       Note("保持平飞   /   高度 15–85 m，空速不超过 396 km/h");return;
    }
    f.bomb--;release=Japanese?10:.143f;
    var b=new Track{kind=Japanese?3:2,p=f.pos-Vector3.up*.77f,v=f.vel};
    shot.Add(b);sound.Gun();Note(Japanese?"鱼雷入水后继续直航":"航弹脱离   /   剩余 "+f.bomb,1.1f);
 }
 void PortImpacts(float dt){
    for(int j=sparks.Count-1;j>=0;j--){var a=sparks[j];a.age+=dt;if(a.age>4.5f)sparks.RemoveAt(j);}
    if(flashAge>=0)flashAge+=dt;
    for(int j=shot.Count-1;j>=0;j--){
      var b=shot[j];b.age+=dt;
      b.p+=b.v*dt;if(!b.water)b.v.y-=9.81f*dt;
      float beam=mission==1?68:Japanese?95:67.9f;
      float len=mission==1?84:Japanese?15:9.1f;
      bool on=Abs(b.p.x)<beam&&Abs(b.p.z)<len&&b.p.y<(mission==1?18:Japanese?9:6);
      if(on){
         hitCount++;
         if(b.kind!=0){heavyHits++;flashAge=0;sound.Boom(.9f);Note("命中已确认    /    爬升离开港区",5);}
         sparks.Add(new Strike{p=b.p,water=b.water,size=b.kind==0?2:18});
         shot.RemoveAt(j);
      }else if(b.kind==3&&!b.water&&b.p.y<.18f){
         b.water=true;b.p.y=.09f;b.v.y=0;b.v=b.v.normalized*19;
         sparks.Add(new Strike{p=b.p,water=true,size=4});
      }else if(b.age>75||b.p.y<0){
         if(b.age<20)sparks.Add(new Strike{p=b.p,water=mission!=1,size=b.kind==0?1.3f:9});
         shot.RemoveAt(j);
      }
    }
 }
 void HistorySim(float dt){
    elapsed+=dt;real+=dt;guns-=dt;release-=dt;warningTime-=dt;danger=Max(0,danger-dt);
    if(dead){lossTime+=dt;f.bank+=dt*67;f.vel.y-=dt*18;f.pos+=dt*f.vel;if(lossTime>1.5f)HistoryEnd();return;}
    if(deck){flatTop.transform.position=new Vector3(0,0,-14400+14*elapsed);DeckRun(dt);return;}
    airTime+=dt;if(contact)t+=dt;
    var wind=Vector3.Lerp(Vector3.back*(Japanese?6.5f:13.2f),sea.breeze,S(10,29,airTime))+Airstream.Wind(airTime,sea.rain,f.pos.y,mission);
    if(auto){
       if(airTime>1.5f)gearUp=true;
       if(f.ias>68)f.flaps=false;
       float alt=mission==1?431:Japanese?45:71;
       float altitude=departure?290:contact?alt:Min(290,75+airTime*4.5f);
       f.throttle=Japanese?.52f:.81f;
       if(airTime<24)f.throttle=1;
       f.aimPitch=Clamp((altitude-f.pos.y)*.106f,-7,8);
       var correction=new Vector3(Clamp(-f.pos.x*.32f,-36,36),0,f.speed);
       f.aimYaw=Bearing(correction-wind);
       if(contact&&!departure&&f.bomb>0){
         if(Japanese){if(f.pos.z>=-615&&f.pos.z< -210)Drop();}
         else if(f.BombPoint().z>-(mission==1?53:21))Drop();
       }
       if(!contact&&rate==0&&airTime>15&&resume==0)rate=1;
    }
    gear=MoveTowards(gear,gearUp?1:0,dt*.245f);flap=MoveTowards(flap,f.flaps?20:0,dt*9);f.gearDrag=1-gear;
    bool hand=!auto&&!simTest&&!staging;
    f.Step(dt,hand?Axis(KeyCode.D,KeyCode.A):0,hand?Axis(KeyCode.UpArrow,KeyCode.DownArrow):0,hand?Axis(KeyCode.E,KeyCode.Q):0,hand&&K(KeyCode.LeftShift),wind,airTime);
    if(!contact&&f.pos.z> -5270){contact=true;t=0;rate=0;Note("编队抵达     /     空格投放主挂载，注意脱离高度",7);}
    bay=MoveTowards(bay,contact&&!Japanese&&f.bomb>0&&f.pos.z>-2300?1:0,dt*2);
    if(contact&&Abs(f.pos.z)<2450&&warningTime<0){
       warningTime=.69f+1.36f*N(t);float damage=.003f+.015f*N(47+t);
       f.hp-=damage*(mission==1?.32f:1);danger=damage*16;
    }
    PortImpacts(dt);
    if(!departure&&(f.pos.z>75||f.bomb==0&&f.pos.z> -510)){departure=true;sorties++;Note("向前飞离目标区   /   爬升至 100 米以上",6);}
    if(departure)exitTime+=dt;
    if(f.pos.y<2.8f||f.pos.y<(mission==1?34:27)&&Abs(f.pos.x)<108&&Abs(f.pos.z)<97)Lose("飞行高度过低");
    if(f.hp<=0)Lose("机体失去控制");
    if(Abs(f.pos.x)>7450||f.pos.z< -16500)Lose("偏离任务空域");
    if(!dead&&(departure&&((f.pos.z>2460&&f.pos.y>98&&shot.Count==0)||exitTime>65)||t>175))HistoryEnd();
 }
 void HistoryEnd(){
   success=!dead&&heavyHits>0&&f.pos.y>98;mode=Mode.Report;
   if(!dead)result=success?"任务达成":heavyHits==0?"未命中目标":"未完成撤离";Lock(false);
 }
 void HistoryStep(float dt,bool inputs){
    if(inputs)PilotInput(dt);
    float delta=dt*rates[rate];int n=Max(1,CeilToInt(delta*75));
    for(int j=0;j<n&&mode==Mode.Air;j++)HistorySim(delta/n);
    if(mode!=Mode.Air)return;
    sea.day=Japanese?.61f:1;sea.Conditions(real,mission==2?-.25f:-.09f,11,.57f);
    if(flatTop)flatTop.SetActive(!contact);
    if(staff!=null&&!contact)for(int k=0;k<staff.Length;k++)staff[k].Pose(real+1.86f*k,k==0?Clamp(2.4f+1.45f*f.throttle+deckVelocity*.24f,0,9):-1);
    harbor.obj.SetActive(contact||f.pos.z>-8500);
    if(flashAge>=0){
       if(mission==1)harbor.Damage(Clamp01(heavyHits*.37f+flashAge*.15f));
       else if(victim){victim.transform.rotation=Quaternion.Euler(0,90,Min(14,flashAge*(Japanese?.45f:1.4f)));
        victim.transform.position=Vector3.down*Min(Japanese?2:4.2f,flashAge*.13f);}
    }
    craft.t.SetPositionAndRotation(f.pos,f.attitude);
    craft.Pose(real,view>0,0,f.bomb>0,f.aileron,f.elevator,f.rudder);
    for(int i=1;i<4;i++)craft.On("bomb"+i,f.bomb>i);
    craft.Spin("bayDoorL",88*bay);craft.Spin("bayDoorR",-88*bay);
    craft.Gear(gear,flap);craft.Meters(f,Japanese?7.92f:mission==1?12.1f:13.8f);
    if(view==0){
       var head=Quaternion.Euler(9-f.pitch+lookY,f.yaw+lookX,-f.bank*.29f);
       cam.nearClipPlane=.19f;
       cam.transform.SetPositionAndRotation(f.pos+head*new Vector3(0,3.4f,Japanese?-23:-31),head);
       cam.fieldOfView=!staging&&Held(1)?23:53;
    }else{
       var eye=Japanese?new Vector3(0,.801f,.431f):new Vector3(-.349f,1.064f,3.1242f);
       cam.nearClipPlane=.018f;
       cam.transform.SetPositionAndRotation(craft.t.TransformPoint(eye),f.attitude*Quaternion.Euler((view==1?5:31)+lookY,lookX,0));
       cam.fieldOfView=view==1?77:48;
    }
    if(dead)View(f.pos+new Vector3(-35,25,-51),f.pos,55);
    fx.Begin();
    for(int i=0;i<escort.Length;i++){
       var a=escort[i];bool visible=!deck&&contact;
       a.obj.SetActive(visible);
       if(visible){
          var p=new Vector3((i%2==0?1:-1)*(55+19*i)+12*Sin(t*.082f+i),Max(28,f.pos.y+14-6*i),f.pos.z+111+i*63);
          a.t.SetPositionAndRotation(p+2.6f*Airstream.Drift(t,i),Quaternion.Euler(-f.pitch,0,7*Sin(t*.31f+i))*Airstream.Buffeting(t,i));
          a.Pose(real,false,0,p.z< -360);
       }
    }
    if(contact&&Abs(f.pos.z)<3100)for(int i=0;i<(mission==1?7:17);i++){
       float u=Repeat(t*(.76f+.3f*N(i+4))+.72f*i,1);
       var p=new Vector3((N(i+21)-.5f)*450,14,N(i+53)*200-100);
       var b=f.pos+new Vector3((N(i)-.5f)*153,10+N(i+7)*70,47+N(i+63)*88);
       fx.Beam(Vector3.Lerp(p,b,u),Vector3.Lerp(p,b,u+.047f),.23f,ActionFX.Flare);
       if(u<.1f)fx.Glow(p,3.2f,ActionFX.Flare);
       if(u>.7f)fx.Smoke(b,7,8,new Color(.074f,.067f,.062f,.55f*(1-u)*3),i);
    }
    if(flashAge>=0){fx.Stack(new Vector3(0,11,0),sea.breeze,10,real,true,14);fx.Stack(new Vector3(11,7,3),sea.breeze,7,real,true,61);}
    Traces(delta);Condense(delta);fx.End();
 }
 void PortChart(){
    float x=w*.5f-370,y=h*.5f-234;Box(x,y,740,468,Alpha(ink,.96f));
    Label(opTitles[mission]+"   /   "+opDates[mission],x+46,y+57,650,28,paper);
    Label(otherAction[mission],x+46,y+107,644,18,aqua);
    Label(mission==1?"从有限甲板离舰，飞至东京湾的军工厂房投弹。":Japanese?"从赤城号起飞，在福特岛东岸附近完成低空鱼雷投放。":"随编队飞入辛普森港，在运输舰上空投弹。",x+46,y+169,673,20,paper);
    Label("本关节选历史航段，航路和时间已压缩。",x+46,y+211,670,19,light);
    Line(x+66,y+297,x+672,y+297,light,2);Icon(x+536,y+297,10,crimson);
    Ring(x+Lerp(66,671,InverseLerp(mission==2?-6500:-14400,3500,f.pos.z)),y+297,8,aqua,true);
    Label("进入航线",x+38,y+340,165,17,light);
    Label("目标",x+515,y+340,110,17,crimson);Label("撤离",x+645,y+340,90,17,aqua);
    Label("M   关闭      /      空格   投放      /      撤离时爬高至 100 米以上",x+44,y+404,697,18,paper);
 }
 void TestHistory(){
    int n0=Switch("campaign")=="quick"?1:0;
    for(int j=1;j<4;j++)for(int k=n0;k<2;k++){
       mission=j;Launch(true,k==1);
       for(int i=0;i<4800&&mode==Mode.Air;i++){
          HistoryStep(.05f,false);
          if(i%400==0)Debug.Log("VIGNETTE "+j+" "+i+" "+f.pos+" speed "+f.speed+" t "+t+" stores "+f.bomb);
       }
       Debug.Log("RESULT "+j+" "+k+" "+result+" hits="+heavyHits+" "+f.pos);
    }
    Application.Quit();
 }
}
