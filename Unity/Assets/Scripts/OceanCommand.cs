using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// A transferable, real-time watch. Historical missions retain their scripted
// clock until the player explicitly steps into another station on the chart.
public partial class Sortie {
 enum Station { Helm,Engine,Main,Second,Flak,Lookout,Deck,Dive,Scope,Tubes,Pilot,Rear,Photo }
 static readonly string[] stationTitle={"舰桥","轮机","主炮","副炮","防空炮","瞭望","甲板","潜航","潜望镜","鱼雷舱","飞行员","机枪手","观察员"};
 static readonly string[] zoneNames={"东海空袭","丰后水道","航母编队","晨间搜索","东京湾","辛普森港","珍珠港","舰炮演习"};
 static readonly string[] zoneInfo={"1945.04.07    12:37","1945.04.06    夜间","1945.04.07    10:06","1945.04.07    清晨","1942.04.18","1943.11.02","1941.12.07","自由演习   /   虚构对抗"};
 readonly List<SeaPawn> taskForce=new List<SeaPawn>(96);
 readonly List<UnitCard> cards=new List<UnitCard>(96);
 class UnitCard{
    public string id,label;
    public int hull,number,bow=-1;
    public bool japanese,moored;
    public float speed,course,hp=1;
    public Vector3 pos;
    public Quaternion attitude;
    public SeaPawn unit;
    public Flight original;
 }
 int sector,logHits,logKills;
 float watchTime,watchHour,watchSpeed,flashThrottle,helmTime,fireClock;
 bool watchDay,watchSandbox;
 Transform seaRoot;
 SeaPawn own,priority,bowHolder;
 Station job;
 NavalFX splashes;
 SeaCombat ballistics;
 readonly List<Deckhand> watchDetail=new List<Deckhand>();
 bool InBoat=>own!=null&&own.Sub;
 bool Guns=>job==Station.Main||job==Station.Second||job==Station.Flak;
 bool OnBridge=>job==Station.Helm||job==Station.Engine||job==Station.Dive||job==Station.Scope||job==Station.Tubes||job==Station.Lookout;
 static bool Japan(int h)=>h>=0&&(h<10||h>=22&&h<=24||h==27||h==28||h==30||h==31);
 string HullKey(int n)=>n<10?fleet[n].id:n<29?hullId[n-10]:extraItems[4+n-29];
 string HullLabel(int n)=>n<10?fleet[n].name:n<29?hullName[n-10]:extraTitles[4+n-29];
 static string Wings(string id){
    switch(id){
       case "f4u":return "F4U-1D";
       case "sb2c":return "SB2C-4";
       case "tbm":return "TBM-3";
       case "hellcat":return "F6F-5";
       case "jake":return "E13A1";
       case "mariner":return "PBM-3";
       case "kate":return "B5N2";
       case "b25b":return "B-25B";
       case "b25d":return "B-25D";
    }
    return id;
 }
 static int ShortType(string id)=>id=="sb2c"?1:id=="tbm"||id=="kate"?2:id=="hellcat"?3:0;
 static bool LightRig(string name)=>name=="f4u"||name=="sb2c"||name=="tbm"||name=="kate"||name=="b25b"||name=="b25d";
 static string Canon(string id)=>id.EndsWith("l")&&LightRig(id.Substring(0,id.Length-1))?id.Substring(0,id.Length-1):id;
 static float TrueYaw(float y)=>Repeat(y+205,360);
 UnitCard HullCard(int n,Vector3 p,float head,float kts,bool moor=false){
    var card=new UnitCard{hull=n,pos=p,id=HullKey(n),label=HullLabel(n),course=head,speed=kts,moored=moor,attitude=Quaternion.Euler(0,head,0),japanese=Japan(n)};
    if(n==31)card.label="运输船  "+(1+cards.FindAll(c=>c.hull==31).Count).ToString("00");
    cards.Add(card);return card;
 }
 UnitCard WingCard(string model,int no,Vector3 pos,float yaw,float speed=110,int bow=-1){
    var id=Canon(model);
    var card=new UnitCard{hull=-1,pos=pos,id=id,label=Wings(id)+"   "+no.ToString("000"),number=no,bow=bow,course=yaw,speed=speed,attitude=Quaternion.Euler(0,yaw,0),japanese=id=="jake"||id=="kate"};
    cards.Add(card);return card;
 }
 void AddAttackLine(string id,int count,int start,float alt,float speed,Vector3 source,Vector3 target){
    float az=Bearing(target-source);var head=Quaternion.Euler(0,az,0);
    for(int j=0;j<count;j++){
       var p=source+head*new Vector3(j%2==0?26*j:-26*j,alt+j*6,-59*j);
       WingCard(id,start+j,p,az,speed);
    }
 }
 void SeedOcean(int which){
    sector=which;cards.Clear();
    if(which==0||which==1||which==3){
       for(int i=0;i<10;i++){
          Vector3 pos=fleet[i].initial;
          if(which!=1&&i==7)pos.z-=2100;
          HullCard(i,pos,0,which==1?19:i==7?1.2f:23);
       }
    }
    switch(which){
    case 0:
       AddAttackLine("f4u",15,110,386,134,new Vector3(-2670,0,-1630),Vector3.forward*180);
       AddAttackLine("sb2c",12,201,780,106,new Vector3(-1270,0,2790),Vector3.zero);
       AddAttackLine("tbm",12,301,107,92,new Vector3(3550,0,836),Vector3.zero);
       break;
    case 1:
       for(int i=0;i<3;i++)HullCard(22+i,new Vector3((i-1)*552,0,1490+i%2*215),0,19);
       HullCard(27,new Vector3(-785,0,-1446),9,16);HullCard(28,new Vector3(793,0,-1233),-6,16);
       HullCard(25,new Vector3(-2740,-10.7f,740),94,4.8f);
       HullCard(26,new Vector3(3800,-11.3f,-1725),-58,5.2f);
       break;
    case 2:
       var orientation=Quaternion.Euler(0,course,0);
       for(int i=0;i<12;i++){
          var v=i==0?Vector3.zero:new Vector3((i%2==1?-1:1)*(1150+208*i),0,(i%3-1)*1270+(i/4)*2590);
          HullCard(10+i,orientation*v,course,27.4f);
       }
       for(int i=0;i<15;i++){
          var pose=RunPose(i,0);
          WingCard("f4u",110+i,orientation*pose.p,course,48,i).attitude=orientation*pose.r;
       }
       AddAttackLine("sb2c",4,201,490,103,orientation*new Vector3(-760,0,1750),orientation*Vector3.forward*4500);
       AddAttackLine("tbm",3,301,340,94,orientation*new Vector3(570,0,2350),orientation*Vector3.forward*5100);
       break;
    case 3:
       WingCard("jake",1,new Vector3(188,160,-482),-58,67);
       WingCard("mariner",3,new Vector3(-3370,542,730),87,78);
       WingCard("hellcat",5,new Vector3(2710,641,-571),282,121);
       WingCard("hellcat",6,new Vector3(2825,654,-621),282,122);break;
    case 4:
       HullCard(29,new Vector3(0,0,-14400),0,22);
       AddAttackLine("b25b",16,1,425,110,new Vector3(-95,0,-4010),Vector3.zero);
       break;
    case 5:
       HullCard(31,Vector3.zero,90,0,true);HullCard(31,new Vector3(347,0,-548),23,0,true);
       HullCard(31,new Vector3(-580,0,-180),111,0,true);HullCard(31,new Vector3(535,0,357),69,0,true);
       HullCard(31,new Vector3(-340,0,526),-9,0,true);HullCard(31,new Vector3(694,0,-120),111,0,true);
       AddAttackLine("b25d",8,1,125,101,new Vector3(-17,0,-3110),Vector3.zero);
       break;
    case 6:
       HullCard(32,Vector3.zero,90,0,true);HullCard(33,new Vector3(0,0,37),90,0,true);
       HullCard(35,new Vector3(226,0,0),90,0,true);HullCard(34,new Vector3(226,0,37),90,0,true);
       HullCard(30,new Vector3(0,0,-14400),0,21);
       AddAttackLine("kate",9,101,85,81,new Vector3(10,0,-3000),Vector3.zero);
       break;
    default:
       HullCard(0,new Vector3(-630,0,-1030),8,16);
       HullCard(1,new Vector3(-1210,0,-500),59,24);
       HullCard(2,new Vector3(-279,0,-640),35,26);
       HullCard(8,new Vector3(-1110,0,-1350),58,25);
       HullCard(32,new Vector3(1124,0,2382),242,17);
       HullCard(34,new Vector3(1720,0,1924),230,14);
       HullCard(25,new Vector3(1860,-11.4f,-412),264,4.2f);
       AddAttackLine("f4u",3,110,421,124,new Vector3(2160,0,2780),new Vector3(-500,0,-900));
       WingCard("jake",1,new Vector3(-1460,205,-450),48,66);
       break;
    }
 }
 void RecordWing(Rig r,int code,float speed=110,int slot=-1){
    if(r==null||!r.obj.activeInHierarchy)return;
    var c=WingCard(r.obj.name,code,r.t.position,r.t.eulerAngles.y,speed,slot);c.attitude=r.t.rotation;
 }
 void LiveChart(){
    cards.Clear();
    if(mode==Mode.Fleet){
       foreach(var a in taskForce){
          if(!a.Alive)continue;
          var c=new UnitCard{unit=a,hull=a.hull,id=a.id,label=a.label,japanese=a.japanese,number=a.flightNo,hp=a.hp,
                pos=a.Pos,course=a.tr.eulerAngles.y,speed=a.Air?a.pilot.speed:a.drive.knots,attitude=a.tr.rotation};
          cards.Add(c);
       }
       return;
    }
    sector=mission!=0?mission+3:contact?type==3?3:0:2;
    var player=WingCard(PlaneKey,mission!=0?1:110,f.pos,f.yaw,f.speed,deck&&vfLaunch?0:-1);
    player.original=f;player.attitude=craft.t.rotation;player.hp=f.hp;player.label="本机   "+Wings(PlaneKey);
    if(mission==0){
       for(int i=0;i<fleet.Length;i++){
          var a=fleet[i];if(!a.live)continue;
          HullCard(i,a.t.position,a.t.eulerAngles.y,a.speed/.514444f).hp=Clamp01(1-a.damage);
       }
       for(int i=0;i<other.Length;i++){
          var u=other[i];if(u&&u.activeInHierarchy)HullCard(10+i,u.transform.position,u.transform.eulerAngles.y,27.4f);
       }
       int original=cards.Count;
       if(vfLaunch&&!contact)for(int i=1;i<15;i++)RecordWing(deckPark[i],110+i,51,i);
       if(ai[0]!=null)for(int i=0;i<ai.Length;i++){
          int n=i<14?111+i:i<26?187+i:275+i;
          if(ai[i].obj.activeInHierarchy&&!cards.Exists(z=>z.number==n&&z.hull<0))RecordWing(ai[i],n,i<14?128:i<26?109:92);
       }
       for(int i=0;i<squad.Length;i++){
          int n=i<3?111+i:i==3?325:225;
          if(!cards.Exists(z=>z.hull<0&&z.number==n))RecordWing(squad[i],n);
       }
    }else{
       if(detachment)foreach(Transform x in detachment.transform){
          if(!x.gameObject.activeInHierarchy)continue;
          for(int j=29;j<=35;j++)if(x.name==HullKey(j)&&x.position.y>-4)HullCard(j,x.position,x.eulerAngles.y,j<31?24:0,j>=31);
       }
       if(escort!=null)for(int i=0;i<escort.Length;i++)RecordWing(escort[i],2+i,Japanese?82:104);
       if(parked!=null&&mission!=2&&flatTop&&flatTop.activeInHierarchy)for(int i=0;i<parked.Length;i++){
          var a=parked[i];if(!a||!a.gameObject.activeInHierarchy)continue;
          var c=WingCard(PlaneKey,10+i,a.position,a.eulerAngles.y,35,1+i);c.attitude=a.rotation;
       }
    }
 }
}
