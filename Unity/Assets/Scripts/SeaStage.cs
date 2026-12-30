using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie{
    float queueTime,watchAnchor,watchRepair,seaClock,nextEcho;
    bool rollingGroup;
    int nextNumber;
    bool handFire,handLaunch,handRockets,handSub;
    bool track,followGuns,fullSalvo,freePilot,smartHelm;
    int batteryIndex;
    int tubeIndex{get=>own!=null?own.selectedTube:0;set{if(own!=null)own.selectedTube=value;}}
    static bool Submerged(SeaPawn a)=>a!=null&&a.Sub&&a.drive.depth>.51f;
    static bool SurfacePost(Station role)=>role>=Station.Main&&role<=Station.Deck;
    bool UnsafePost(SeaPawn a,Station role)=>Submerged(a)&&SurfacePost(role);
    float followZoom,eyeYaw,eyePitch,mountYaw,mountPitch,tiltGlass,seaCooldown;
    NavyBridge wheelhouse;
    BalaoRoom controlRoom;
    TubeRoom torpedoRoom;
    EngineWatch engineRoom;
    AirCrewPost crewPosition;
    WatchCrew watchCrew;
    Deckhand seaman,usMarine,jpMarine;
    Vector3 foot,watchForward,watchAim;
    float march,walkSpeed,sidestep;
    const int WaterView=~((1<<29)|(1<<28)|(1<<27));
    void StopWatch(){
        HidePosition();
        watchCrew?.Dispose();watchCrew=null;
        // Destroy runs at the end of the Unity frame. Deactivate first so
        // a camera transfer cannot capture a second fleet at the same origin.
        if(seaRoot){seaRoot.gameObject.SetActive(false);Destroy(seaRoot.gameObject);}
        seaRoot=null;taskForce.Clear();watchDetail.Clear();own=priority=bowHolder=null;
        ballistics?.Dispose();ballistics=null;splashes?.Clear();
        sea.zone=null;sea.underwater=false;sea.underBoat=null;
        cam.cullingMask=WaterView;
        if(harbor!=null)harbor.obj.SetActive(false);
        if(splashes!=null)splashes.root.SetActive(false);
        if(mode==Mode.Fleet)mode=Mode.Home;
        Shader.SetGlobalVector("_Explosion",Vector4.zero);
    }
    void HidePosition(){
        if(own!=null)own.instruments?.Show(false);
        if(crewPosition!=null){crewPosition.Dispose();crewPosition=null;}
        cam.cullingMask=WaterView;sea.underwater=false;
        if(controlRoom!=null&&controlRoom.root){controlRoom.root.SetActive(false);controlRoom.root.transform.SetParent(null,false);}
        if(torpedoRoom!=null&&torpedoRoom.root){torpedoRoom.root.SetActive(false);torpedoRoom.root.transform.SetParent(null,false);}
        if(engineRoom!=null&&engineRoom.root){engineRoom.root.SetActive(false);engineRoom.root.transform.SetParent(null,false);}
        if(wheelhouse!=null&&wheelhouse.root){wheelhouse.root.SetActive(false);wheelhouse.root.transform.SetParent(null,false);}
        if(seaman!=null&&seaman.obj){seaman.obj.SetActive(false);seaman.obj.transform.SetParent(null,false);}
    }
    void KillSea(){
        if(seaRoot)StopWatch();
        torpedoRoom?.Dispose();torpedoRoom=null;
        if(scopeShade)Destroy(scopeShade);
        engineRoom?.Dispose();engineRoom=null;
        splashes?.Dispose();splashes=null;
    }
    void PrepareWaters(int which,bool snapshot){
        var build=AssembleWatches(which,snapshot);
        while(build.MoveNext()){}
    }
    System.Collections.IEnumerator AssembleWatches(int which,bool snapshot){
        float oldTime=mode==Mode.Air?real:0;
        float oldQueue=mode==Mode.Air&&vfLaunch?LaunchClock:0;
        bool fromLive=mode==Mode.Air&&snapshot;
        float oldHour=fromLive&&mission==0?ClockHour:0;
        HideAll();
        mode=Mode.Fleet;
        sector=which;watchSandbox=true;
        dead=contact=departure=turnOut=success=settings=help=hide=mapOpen=paused=false;rate=0;real=0;
        view=0;logHits=logKills=0;noted=0;callTimer=photoLight=0;
        watchHour=fromLive&&oldHour!=0?oldHour:sector==0?12.62f:sector==1?-1:sector==2?10.1f:sector==3?7.2f:sector==4?12.1f:sector==5?13.8f:sector==6?7.91f:12.5f;
        watchTime=0;watchAnchor=fromLive?oldTime:0;queueTime=fromLive?oldQueue:0;nextEcho=-1;
        watchSpeed=1;seaClock=0;seaCooldown=0;flashThrottle=fireClock=watchRepair=0;
        seaRoot=new GameObject("Transferable watches").transform;
        sea.zone=taskForce;sea.day=sector==1?.052f:sector==3||sector==6?.48f:1;
        sea.Conditions(watchAnchor,sector==2?-.19f:0,watchHour,sector==2?0:1);
        if(sector==2)sea.LaunchSun(0);
        if(sector>=4&&sector<=6){
            var n=sector-3;
            // Reuse the authored harbor without creating a second copy of the
            // historical, scripted detachment in the same location.
            if(harbor==null||portKey!=n||!detachment){
                var restore=mission;mission=n;PortWorld();mission=restore;
            }
            harbor.obj.SetActive(true);harbor.Damage(0);if(detachment)detachment.SetActive(false);
        }
        sea.carrier=sea.submarine=null;
        rollingGroup=false;bowHolder=null;
        for(int i=0;i<cards.Count;i++){
            var c=cards[i];var a=new SeaPawn{
                id=c.id,label=c.hull<0?Wings(c.id)+"   "+c.number.ToString("000"):c.label,hull=c.hull,
                number=i,hp=Max(.01f,c.hp),japanese=c.japanese,origin=c.pos,anchor=c.pos,
                oldCourse=c.course,heading=c.course,homeSpeed=c.speed,moored=c.moored,
                nextGoal=.0347f*i,nextAttack=1+i*.239f,flightNo=c.number,offset=Vector3.zero
            };
            if(c.hull>=0){
                a.tr=Hangar.Get(c.hull==0?"yamatohelm":c.id).transform;
                a.tr.SetPositionAndRotation(c.pos,c.attitude);
                a.tr.SetParent(seaRoot,true);
                a.drive=new NavalDrive(a.tr,c.hull,c.speed);
                a.battery=new GunBattery(a.tr,c.hull);
                a.mountDelays=new float[a.battery.mounts.Length];
                a.bridge=a.tr.Find("NavyBridge");
                a.velocity=a.drive.velocity;
                if(a.Sub){
                    a.scope=a.tr.Find("NavyPeriscope/NavyScopeEye");
                    a.tubes=new Transform[10];a.depthHold=a.drive.depth;
                    for(int j=0;j<10;j++)a.tubes[j]=a.tr.Find("NavyTube"+(j+1));
                }
                if(a.hull==10||bowHolder==null&&a.Carrier)bowHolder=a;
                a.drive.Tick(0,watchAnchor,sea.waves);
            }else{
                string key=LightRig(a.id)?a.id+"l":a.id;
                a.body=a.exterior=new Rig(Hangar.Get(key),false);
                a.tr=a.body.t;a.tr.SetParent(seaRoot,false);
                a.tr.SetPositionAndRotation(c.pos,c.attitude);
                a.pilot=c.original??InitialPilot(c);
                a.velocity=a.pilot.vel;
                if(a.id=="f4u")AirNumber.Mark(a.body.obj,Clamp(c.number,110,124));
                a.armed=a.pilot.bomb>0;
                a.mode=c.bow;
                bool liveDeck=c.original!=null&&deck;
                a.sailing=c.bow>=0||liveDeck;
                a.gearDown=a.sailing;
                a.gear=a.gearDown?0:c.original!=null?gear:1;
                if(a.sailing){rollingGroup=true;a.flaps=20;a.pilot.flaps=true;a.offset=Vector3.zero;}
                a.body.Pose(0,false,a.pilot.rockets,a.pilot.bomb>0);a.body.Gear(a.gear,a.flaps);
            }
            taskForce.Add(a);c.unit=a;
            if(briefing){
                briefProgress=.08f+.81f*(i+1)/Max(1,cards.Count);
                if(NextBatch())yield return null;
            }
        }
        foreach(var a in taskForce)if(a.Air&&a.sailing){
           if(bowHolder==null){a.sailing=false;a.pilot.pos.y=Max(65,a.pilot.pos.y);a.pilot.speed=Max(79,a.pilot.speed);continue;}
           a.offset=bowHolder.tr.InverseTransformPoint(a.Pos);
           a.wait=Max(0,a.mode)*13.4f;
           a.count=Max(0,a.mode);
        }
        if(bowHolder!=null&&bowHolder.hull==10&&rollingGroup){
           for(int i=0;i<8;i++){
              var hand=new Deckhand(i%3==0?0:1);var tr=hand.obj.transform;
              tr.SetParent(bowHolder.tr,false);tr.localPosition=Stations[i];tr.localEulerAngles=new Vector3(0,Stations[i].x<0?i==0?119:126:-128,0);
              watchDetail.Add(hand);
           }
        }
        watchCrew=new WatchCrew(TouchMode);
        if(splashes==null)splashes=new NavalFX();
        splashes.Clear();splashes.root.SetActive(true);
        ballistics=new SeaCombat(taskForce,splashes);ballistics.Hit=OnShell;
        cam.nearClipPlane=.05f;cam.orthographic=false;cam.cullingMask=WaterView;
        foreach(var unit in taskForce){unit.target=Closest(unit,unit.Air?0:1);unit.watch=unit.Air?null:Closest(unit,2);}
        sea.Place(fleet);
    }
    Flight InitialPilot(UnitCard c){
        float p=-DeltaAngle(0,c.attitude.eulerAngles.x),roll=-DeltaAngle(0,c.attitude.eulerAngles.z);
        var h=new Flight{pos=c.pos,aimYaw=c.course,yaw=c.course,pitch=p,aimPitch=p,bank=roll,
            type=ShortType(c.id),historic=c.id=="kate"?3:c.id=="b25b"?1:c.id=="b25d"?2:0,
            speed=c.speed,ias=c.speed,rpm=2370,throttle=.75f,
            rockets=c.id=="f4u"?8:0,bomb=c.id=="b25b"||c.id=="b25d"?4:c.id=="hellcat"||c.id=="mariner"||c.id=="jake"?0:1,
            rounds=c.id=="b25b"||c.id=="kate"||c.id=="jake"||c.id=="mariner"?0:c.id=="sb2c"?400:2150};
        h.vel=h.forward*h.speed;return h;
    }
    void OnShell(SeaPawn source,SeaPawn victim,int mm){
        if(source==own||victim==own)fireClock=11;
        if(source==own){
            logHits++;if(!victim.Alive)logKills++;
            if(mm<0||mm>75)Note(victim.label+(victim.Alive?"  ·  命中":"  ·  失去战斗能力"),2.3f);
        }
        if(victim==own){
           own.hitShake=Min(.57f,own.hitShake+(mm>49||mm<0?.51f:.073f));sound.Boom(mm>49||mm<0?.73f:.13f);
        }
    }
    void PickAircraft(SeaPawn a,bool inside){
        if(!a.Air)return;
        if(a.instruments!=null)a.instruments.Show(false);
        if(inside&&a.interior==null){
           if(!LightRig(a.id))a.interior=a.exterior;
           else{
              a.interior=new Rig(Hangar.Get(a.id));
              a.interior.t.SetParent(seaRoot,false);
              if(a.id=="f4u")AirNumber.Mark(a.interior.obj,Clamp(a.flightNo,110,124));
           }
           if(a.id=="jake"||a.id=="hellcat"||a.id=="mariner")a.instruments=new ScoutCockpit(a.id,a.interior.t);
        }
        var next=inside?a.interior:a.exterior;
        if(next==a.body)return;
        var pos=a.Pos;var rot=a.tr.rotation;
        a.body.obj.SetActive(false);a.body=next;a.tr=next.t;
        a.tr.SetPositionAndRotation(pos,rot);a.tr.gameObject.SetActive(true);
    }
    void TakeWatch(SeaPawn a,Station role,bool allowSound=true){
        if(a==null||!a.Alive)return;
        if(UnsafePost(a,role)){
            if(a==own){Note("潜航中，浮出水面后可上甲板",1.9f);return;}
            role=Station.Dive;
        }
        ClearBoard();sea.blur?.Reset();
        HidePosition();
        if(own!=null&&own!=a){
            if(own.Air)PickAircraft(own,false);
            else{own.heading=own.drive.heading;own.homeSpeed=own.drive.knots;own.depthHold=own.drive.depth;}
        }
        own=a;job=role;view=Min(role==Station.Pilot?2:1,view);eyeYaw=eyePitch=march=sidestep=walkSpeed=watchRepair=0;
        mountYaw=a.tr.eulerAngles.y;mountPitch=0;
        crewDelta=Vector2.zero;watchAim=a.tr.forward;
        if(a.Air){
            PickAircraft(a,true);
            if(role==Station.Photo||role==Station.Rear){
                if(AirCrewPost.Supports(a.id,role==Station.Photo)){
                    crewPosition=new AirCrewPost(a.body,a.id,role==Station.Photo);crewPosition.Show(view==1);
                }else job=Station.Pilot;
            }else job=Station.Pilot;
            a.pilot.aimYaw=a.pilot.yaw;a.pilot.aimPitch=a.pilot.pitch;
        }else{
            if(Guns&&FirstMount(a,(int)job-(int)Station.Main)<0)job=Station.Helm;
            if(Guns)MountNumber(FirstMount(a,(int)job-(int)Station.Main));
            if(job==Station.Scope)a.drive.scopeUp=true;
            foot=DeckStart(a);
            if(job==Station.Deck){
                seaman=a.japanese?(jpMarine??(jpMarine=new Deckhand(2,true))):(usMarine??(usMarine=new Deckhand(2,false)));
                eyeYaw=DeckPath.Yaw(a.hull);
                seaman.obj.transform.SetParent(a.tr,false);
                seaman.obj.transform.localPosition=foot;
            }
        }
        if(!a.Sub&&job>=Station.Dive&&job<=Station.Tubes)job=Station.Helm;
        track=false;fullSalvo=false;smartHelm=false;freePilot=false;
        priority=Closest(a,Guns&&job==Station.Flak?2:a.Air?0:1);
        if(priority==null)priority=Closest(a,0);
        handFire=handLaunch=handRockets=handSub=false;
        followZoom=1;paused=hide=mapOpen=help=settings=false;
        if(allowSound)sound.Event(3);
        if(TouchMode){ClearHands();skipUiFrame=Time.frameCount;}
        Lock(true);Note(a.label+"    /    "+stationTitle[(int)job],2);
        RefreshWatch(0);
    }
    void FreeAction(int area,int selected=-1,bool chart=true){
        SeedOcean(area);PrepareWaters(area,false);
        if(selected<0)selected=area==1?15:area==2?0:area==3?10:area==4?1:area==5?6:area==6?5:0;
        var unit=taskForce[Clamp(selected,0,taskForce.Count-1)];
        view=0;TakeWatch(unit,unit.Air?Station.Pilot:unit.Sub?Station.Dive:Station.Helm,false);
        if(chart)ShowBoard();
    }
    void QuitFree(){
        if(mode==Mode.Fleet)StopWatch();
        Menu();
    }
}
