using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

// All stations share a single airframe, pilot, fuel supply and ammunition.
// A low-rate navigator requests courses. Flight.Step always integrates the
// same instructor, lift and drag equations, including while viewing a ship.
public partial class Sortie {
    struct AirState {
        public bool ready,fromDeck,staged,wasManual,wasDetail,posed,boost,trigger;
        public float launched,decision,drawAfter,shownGear,shownFlap,phase,trim,runSpeed;
        public float rearDelay,photoDelay,bay,door,roll,pull,rudder,windAt;
        public int rearLeft;
        public Vector3 weather;
        public Quaternion exit;
        public DeckPose wheels;
    }
    struct WharfStrike { public Vector3 point; public float due; public int owner; }
    readonly WharfStrike[] wharf=new WharfStrike[80];
    int wharfCount,wharfHits;
    float airTick;
    Transform airGroup;
    AirState[] airStates=new AirState[96];
    static bool Twin25(SeaPawn a)=>a.id=="b25b"||a.id=="b25d";
    static bool FishRack(SeaPawn a)=>a.id=="tbm"||a.id=="kate";
    static bool ScoutRole(SeaPawn a)=>a.id=="jake"||a.id=="mariner"||a.id=="hellcat";
    static bool FloatPlane(SeaPawn a)=>a.id=="jake"||a.id=="mariner";
    static Vector3 FlatAir(Vector3 v)=>new Vector3(v.x,0,v.z);
    bool FlightHand(SeaPawn a)=>a==own&&job==Station.Pilot&&!freePilot;
    bool VfRun(SeaPawn a)=>a.id=="f4u"&&a.mode>=0&&a.mode<ClearBow.Length&&bowHolder!=null&&bowHolder.hull==10;
    ref AirState StateOf(SeaPawn a){
        if(!ReferenceEquals(airGroup,seaRoot)){
            airGroup=seaRoot;airTick=-1;wharfCount=wharfHits=0;
            Array.Clear(airStates,0,airStates.Length);
        }
        if(a.number>=airStates.Length)Array.Resize(ref airStates,Max(taskForce.Count,a.number+16));
        ref AirState s=ref airStates[a.number];
        if(s.ready)return ref s;
        var p=a.pilot;
        s.ready=true;s.launched=-100;s.rearLeft=a.id=="sb2c"?1400:Twin25(a)?800:a.id=="mariner"?1000:a.id=="tbm"?400:582;
        s.shownFlap=s.shownGear=-1;s.phase=Repeat(137*a.number,360);
        a.airAim=p.forward;
        if(a.sailing&&VfRun(a)&&queueTime>=ClearBow[a.mode]){
            // A snapshot may still see the detailed launch model for 10.8 s
            // after takeoff. Preserve its world-space pose and never respawn it.
            float age=queueTime-ClearBow[a.mode];
            var k=RunPose(a.mode,ClearBow[a.mode]+Min(age,10.8f));
            a.sailing=false;a.gear=k.gear;a.gearDown=age<1.7f;a.flaps=k.flap;
            p.flaps=a.flaps>1;p.speed=p.ias=Max(47,k.speed+14.1f);p.throttle=1;
            p.aoa=9;p.vel=p.forward*p.speed;p.load=1;
            s.fromDeck=true;s.launched=watchTime-age;s.exit=a.tr.rotation;s.wheels=k;
        }
        if(a.sailing){
            bool original=ReferenceEquals(p,f);
            if(!original){
                p.throttle=.17f;p.map=18;p.rpm=1110;p.heat=128;
                if(VfRun(a)){
                    var k=RunPose(a.mode,queueTime);
                    p.rpm=k.rpm;p.throttle=InverseLerp(800,2695,p.rpm);s.runSpeed=k.speed;
                }
            }else s.runSpeed=VfRun(a)||sector==2?run:deckVelocity;
            a.gear=0;a.gearDown=true;a.flaps=20;p.flaps=true;p.brake=false;
        }else if(!s.fromDeck){
            a.gearDown=a.gear<.5f;a.flaps=p.flaps?20:0;
            // The old player may have just left the bow with loaded wings.
            if(p.pos.y<48&&p.ias<70&&p.flaps){
                s.fromDeck=true;s.launched=watchTime;s.exit=a.tr.rotation;
            }
        }
        return ref s;
    }

    void AirWatchControl(float dt){
        var a=own;var p=a.pilot;
        ref var s=ref StateOf(a);
        bool hand=FlightHand(a),rear=job==Station.Rear;
        s.roll=s.pull=s.rudder=0;s.boost=false;
        s.trigger=handFire=!a.sailing&&(hand||rear)&&(Held(0)||Press(0));
        if(hand){
            s.roll=Axis(KeyCode.D,KeyCode.A);s.pull=Axis(KeyCode.UpArrow,KeyCode.DownArrow);
            s.rudder=Axis(KeyCode.E,KeyCode.Q);s.boost=K(KeyCode.LeftShift);
            if(!K(KeyCode.C)){
                p.aimYaw=Repeat(p.aimYaw+AX*1.42f,360);
                p.aimPitch=Clamp(p.aimPitch+AY*1.42f,-78,79);
            }
            if(Abs(s.pull)>.08f){p.aimPitch=p.pitch;p.aimYaw=p.yaw;}
            if(TouchMode&&adjustThrottle>=0)p.throttle=adjustThrottle;
            p.throttle=Clamp01(p.throttle+dt*.65f*(Axis(KeyCode.W,KeyCode.S)+Axis(KeyCode.LeftShift,KeyCode.LeftControl))+Wheel*.048f);
            if(a.sailing)return;
            if(Down(KeyCode.G)&&!FloatPlane(a))a.gearDown=!a.gearDown;
            if(Down(KeyCode.F))p.flaps=!p.flaps;
            if(Down(KeyCode.H)&&a.id=="sb2c")p.brake=!p.brake;
            if(Down(KeyCode.R)&&a.id=="f4u")WingRockets(a);
            if(Down(KeyCode.Space)){
                if(ScoutRole(a))WatchCameraShot(a,ref s);
                else WingDrop(a,ref s,true);
            }
            if(Press(0)&&p.rounds<=0)Note(a.id=="kate"||a.id=="b25b"||FloatPlane(a)?"无前射武器  /  可接管后座":"前射弹药耗尽",1.4f);
        }else if(!a.sailing&&job==Station.Photo){
            if(Press(0)||Down(KeyCode.Space))WatchCameraShot(a,ref s);
            if(Down(KeyCode.R)&&!FloatPlane(a))WingDrop(a,ref s,true);
        }else if(rear&&Press(0)){
            if(s.rearLeft<=0)Note("后座弹药耗尽",1.4f);
            else if(crewPosition!=null&&!crewPosition.CanShoot)Note("机体遮挡  /  移开射线",1.25f);
        }
        // A click may fall entirely between two fixed ticks on a fast display.
        if(s.trigger&&Press(0)){
            if(hand)WingGuns(a);else if(rear)CrewGuns(a,ref s);
        }
    }

    // Save exactly the selected lens, including the roll of the airframe.
    // This does not touch the historical player's camera or queued photo.
    void WatchCameraShot(SeaPawn a,ref AirState s){
        if(s.photoDelay>0)return;
        s.photoDelay=.75f;
        var lens=job==Station.Photo?crewPosition:null;
        var facing=lens!=null?lens.Rotation:a.tr.rotation;
        Vector3 at=lens!=null?lens.Eye:a.Pos+a.tr.forward*(a.Length*.56f);
        var axis=facing*Vector3.forward;
        float field=Held(1)?21:37,best=Cos(.47f*field*Deg2Rad);
        SeaPawn mark=null;
        foreach(var u in taskForce){
            if(u.japanese==a.japanese||u.neutral||!u.Alive)continue;
            var toward=u.Pos-at+(u.Air?Vector3.zero:Vector3.up*5);
            if(toward.sqrMagnitude>3200*3200)continue;
            float line=Vector3.Dot(toward.normalized,axis);
            if(line>best){best=line;mark=u;}
        }
        var camera=cam.transform;var pos=camera.position;var rot=camera.rotation;
        float fov=cam.fieldOfView,near=cam.nearClipPlane;
        var current=cam.targetTexture;var active=RenderTexture.active;
        int width=TouchMode?1024:1920,height=width*9/16;
        RenderTexture target=null;Texture2D photoPlate=null;
        try{
            var dir=Path.Combine(Application.persistentDataPath,"Recon");
            Directory.CreateDirectory(dir);
            target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            camera.SetPositionAndRotation(at,facing);
            // The viewfinder and its rubber eyecup are behind the objective.
            // Keep the eye's line of sight but exclude the camera body itself.
            cam.fieldOfView=field;cam.nearClipPlane=lens!=null?1.32f:.23f;
            cam.targetTexture=target;cam.Render();RenderTexture.active=target;
            photoPlate=new Texture2D(width,height,TextureFormat.RGB24,false);
            photoPlate.ReadPixels(new Rect(0,0,width,height),0,0,false);
            File.WriteAllBytes(Path.Combine(dir,a.id+"-"+DateTime.Now.ToString("yyyyMMdd_HHmmssfff")+".png"),photoPlate.EncodeToPNG());
            photoLight=1;sound.Event(3);
            Note(mark!=null?"侦察照片已保存  /  "+mark.label:"航拍照片已保存  /  Recon",2);
        }catch(Exception ex){
            Debug.LogWarning("Camera plate: "+ex.Message);Note("侦察照片保存失败",2);
        }finally{
            cam.targetTexture=current;RenderTexture.active=active;
            camera.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;cam.nearClipPlane=near;
            if(target)RenderTexture.ReleaseTemporary(target);
            if(photoPlate)Destroy(photoPlate);
        }
    }

    void WingGuns(SeaPawn a){
        var p=a.pilot;
        if(a.sailing||a.guns>0||p.rounds<=0||FloatPlane(a)||a.id=="b25b"||a.id=="kate")return;
        bool cannon=a.id=="sb2c",nose=a.id=="b25d";
        int n=Min(p.rounds,a.id=="f4u"||a.id=="hellcat"?6:nose?4:2);
        a.guns=cannon?.104f:.076f;p.rounds-=n;
        var t=a.tr;var right=t.right;var up=t.up;
        float baseX=nose?.32f:cannon?2.74f:a.id=="tbm"?3.35f:2.63f;
        float z=nose?6.64f:cannon?1.64f:a.id=="tbm"?2.18f:1.26f;
        float height=nose?.04f:a.id=="f4u"?-.66f:-.29f;
        // Trace paired representative streams for distant AI. A player sees
        // every muzzle. Both cases consume the complete burst from the belts.
        int rays=a==own?n:Min(n,2);var forward=t.forward;
        for(int i=0;i<rays;i++){
            float side=(i%2==0?-1:1)*(baseX+.157f*(i/2));
            float seed=watchTime*451+7.38f*i+17*a.number;
            var start=t.TransformPoint(side,height,z-.095f*(i/2));
            var dir=forward+right*(.002f*Sin(seed)-side*.00253f)+up*(.0016f+.002f*Cos(seed*1.29f));
            ballistics.Shot(a,start,dir,cannon?20:13,cannon?833:864);
        }
        if(a==own){sound.Gun();fireClock=8;}
    }
    void CrewGuns(SeaPawn a,ref AirState s){
        var mount=crewPosition;
        if(a.sailing||mount==null||!mount.CanShoot||s.rearLeft<=0||s.rearDelay>0)return;
        bool light=mount.Caliber<10;
        s.rearDelay=light?.067f:.08f;
        for(int i=0;i<mount.Barrels&&s.rearLeft>0;i++,s.rearLeft--){
            var muzzle=mount.Barrels>1?mount.BarrelMuzzle(i):mount.Muzzle;
            ballistics.Shot(a,muzzle,mount.Direction,mount.Caliber,light?762:849);
        }
        sound.Gun();fireClock=8;
    }
    void AutoRear(SeaPawn a,ref AirState s){
        if(a.id=="hellcat"||a.id=="f4u"||a==own&&job==Station.Rear||s.rearLeft<=0||s.rearDelay>0)return;
        var u=a.watch;
        if(u==null||!u.Alive||(u.Pos-a.Pos).sqrMagnitude>790*790)return;
        bool twin=Twin25(a),pbm=a.id=="mariner",tbm=a.id=="tbm",hel=a.id=="sb2c";
        Vector3 start=a.tr.TransformPoint(0,twin?1.47f:pbm?2.33f:hel||tbm?1.13f:.82f,
                        twin?-3.775f:pbm?-14.675f:hel?-3.053f:tbm?-2.715f:-2.38f);
        int mm=twin||tbm||pbm?13:8;
        float velocity=mm==13?849:762;
        var line=ballistics.Lead(a,u,start,velocity);
        var local=a.tr.InverseTransformDirection(line);
        if(local.z>-.24f||local.y>(pbm?.85f:.958f)||local.y<(pbm?-.68f:-.11f))return;
        if(!pbm&&Abs(local.x)<.16f&&local.y<.42f)return;
        if(twin&&local.y<.2f&&Abs(Abs(local.x)+.59f*local.z)<.117f)return;
        float n=watchTime*37+3.8f*a.number;
        line+=.009f*(a.tr.up*Sin(n)+a.tr.right*Cos(1.51f*n));
        ballistics.Shot(a,start+line*.95f,line,mm,velocity);
        s.rearDelay=.106f+.064f*Abs(Sin(n));s.rearLeft--;
    }
    void WingRockets(SeaPawn a){
        var p=a.pilot;
        if(a.rocketTime>0||a.sailing||p.rockets<=0)return;
        int n=Min(2,p.rockets);
        for(int i=0;i<n;i++){
            float side=i==0?-1:1;
            p.rockets--;
            var at=a.tr.TransformPoint(side*(2.66f+.39f*(p.rockets/2)),-1,1.34f);
            ballistics.Launch(a,at,a.velocity+a.tr.forward*365-a.tr.right*(side*1.4f)+a.tr.up*4,3);
        }
        a.rocketTime=a==own?.18f:.41f;
        if(a==own){sound.Boom(.25f);fireClock=8;}
    }
    void WingDrop(SeaPawn a,ref AirState s,bool human){
        var p=a.pilot;
        if(a.sailing||a.dropTimer>0)return;
        if(p.bomb<=0){if(human)Note("挂架已空",1.1f);return;}
        bool torpedo=FishRack(a),jp=a.id=="kate";
        if(torpedo&&(p.pos.y<15||p.pos.y>(jp?85:75)||p.ias>(jp?110:115)||Abs(p.bank)>(jp?20:19)||Abs(p.pitch)>(jp?12:10))){
            if(human)Note(jp?"平飞投雷  /  高 15–85 米，空速 ≤ 396 千米每小时":"平飞投雷  /  高 15–75 米，空速 ≤ 414 千米每小时",2.1f);
            return;
        }
        p.bomb--;a.armed=p.bomb>0;a.dropTimer=.143f;
        s.door=1.8f;
        var point=p.pos-a.tr.up*.91f;
        if(Twin25(a))point+=a.tr.right*(p.bomb%2==0?-.21f:.21f)+a.tr.forward*(p.bomb<2?.42f:-.68f);
        ballistics.Launch(a,point,p.vel,torpedo?1:0);
        if(a==own){
            sound.Gun();fireClock=8;
            if(human)Note(torpedo?"鱼雷脱离":"航弹脱离  /  剩余 "+p.bomb,1.5f);
        }
        if(sector==4&&a.id=="b25b"&&wharfCount<wharf.Length){
            float fall=(p.vel.y+Sqrt(Sq(p.vel.y)+19.62f*Max(0,point.y-13)))/9.81f;
            var landing=point+fall*p.vel+(.009f*sea.breeze-Vector3.up*4.905f)*fall*fall;
            if(Abs(landing.x)<73&&Abs(landing.z)<86)
                wharf[wharfCount++]=new WharfStrike{point=landing,due=watchTime+fall,owner=a.number};
        }
    }

    // One traffic clock for both parked files. Slow the entire choreography
    // while the pilot at the head waits for rpm or rolls at partial power.
    void WingTick(float dt){
        if(watchTime==airTick)return;
        airTick=watchTime;
        if(own!=null&&own.Air&&own.Alive&&own.sailing&&FlightHand(own)&&VfRun(own)){
            ref var s=ref StateOf(own);
            float release=ClearBow[own.mode]-RunSeconds-(own.mode==0?0:.183f*Sin(2.39f*own.mode));
            float wait=release-(ReleaseTime-SignalHold),last=queueTime-dt;
            // Later launch cues overlap the previous aircraft's final roll.
            // Never freeze that aircraft at the lip when the next pilot waits.
            if(own.mode>0)wait=Max(wait,ClearBow[own.mode-1]+.035f);
            var p=own.pilot;
            if(last<Max(release,wait+.001f)){
                if(queueTime>=wait&&(p.throttle<.85f||p.rpm<2290))queueTime=Max(wait,last);
            }else if(last<ClearBow[own.mode]){
                float fraction=Clamp01((p.rpm-800)/1895);
                float pace=Sqrt(fraction);
                if(last>release+.2f){
                    float full=RunV(Min(last-release,RunSeconds));
                    pace=MoveTowards(Clamp01(s.runSpeed/Max(.1f,full)),pace,dt*.42f);
                }
                queueTime=last+dt*pace;
            }
        }
        if(sector!=4)return;
        for(int j=wharfCount-1;j>=0;j--){
            var hit=wharf[j];if(hit.due>watchTime)continue;
            wharf[j]=wharf[--wharfCount];
            splashes?.Impact(hit.point,false,325,Vector3.zero);
            wharfHits++;harbor?.Damage(Clamp01(wharfHits*.21f));
            if(own!=null&&hit.owner==own.number){logHits++;sound.Boom(.81f);Note("滨水厂区  /  命中",1.7f);}
        }
    }
    void AirRoll(SeaPawn a,ref AirState s,float dt,bool hand){
        var p=a.pilot;
        if(bowHolder==null||!bowHolder.Alive){
            a.hp=p.hp=0;a.fire=.67f;return;
        }
        var deckFrame=bowHolder.tr;bool vf=VfRun(a),jp=a.id=="kate",twin=Twin25(a);
        float ship=Vector3.Dot(bowHolder.velocity,deckFrame.forward);
        float nose=-Vector3.Dot(sea.breeze,deckFrame.forward);
        // Match the headwind stipulated by the two historical deck runs.
        float airflow=ship+Max(twin?15.9f:jp?9.7f:-100,nose);
        float time=queueTime-a.wait;bool clear;
        Vector3 local;Quaternion orientation;
        float clock=watchAnchor+watchTime;
        if(vf){
            int i=a.mode;
            float end=ClearBow[i],interval=RunSeconds+(i==0?0:.183f*Sin(2.39f*i));
            float accelerate=end-interval;
            // Once launched, the ship can still be manoeuvred. Do not send
            // additional AI off a stationary deck into a strong tailwind.
            float gate=i==0?accelerate:Max(accelerate,ClearBow[i-1]+.035f);
            if(!hand&&queueTime>=gate&&queueTime<gate+dt*1.01f&&airflow+RunV(RunSeconds)*RunSeconds/interval<44.5f)
                queueTime=Max(gate-.002f,queueTime-dt);
            var k=RunPose(i,queueTime);s.wheels=k;
            if(!hand)p.throttle=.17f+.83f*S(accelerate-3.16f,accelerate-.88f,queueTime);
            float power=hand?Sqrt(InverseLerp(800,2695,p.rpm)):1;
            s.runSpeed=k.speed*power;
            s.trim=Lerp(s.trim,hand?.36f*s.rudder*S(7,26,k.speed):0,1-Exp(-dt*2));
            local=k.p+Vector3.right*s.trim;orientation=k.r;
            float floor=WheelLevel(k.pitch,k.oleo);
            if(local.y>floor)local.y=Lerp(floor,local.y,S(41,47,s.runSpeed+airflow));
            clear=queueTime>=end;
        }else{
            // Legacy single-ship snapshots retain the exact longitudinal
            // position and groundspeed. Parked rows continue to taxi once
            // the aircraft ahead clears enough space for their wings.
            float start=twin?-24.45f:jp?-35:-109;
            float lane=twin?-1.8f:jp?0:-1.6f;
            float z=a.offset.z,x=a.offset.x;
            if(!s.staged){
                if(a.mode<1)s.staged=true;
                else{
                    float stop=start;
                    for(int i=0;i<taskForce.Count;i++){
                        var other=taskForce[i];
                        if(!other.Air||other.mode>=a.mode||!other.sailing||!other.Alive)continue;
                        stop=Min(stop,other.offset.z-(twin?14.78f:10.46f));
                    }
                    z=MoveTowards(z,Max(z,stop),5.4f*dt);
                    x=MoveTowards(x,lane,1.16f*dt);
                    s.staged=z>=start-.01f&&time>=0;
                }
            }
            if(!hand)p.throttle=MoveTowards(p.throttle,s.staged?1:.21f,dt*.83f);
            float v=s.runSpeed;
            bool ample=airflow>=(twin?25:jp?12:8);
            if(s.staged&&(v>.01f||p.throttle>.84f&&(hand||ample))){
                v=Max(0,v+dt*((twin?2.69f:jp?3.92f:3.91f)*p.throttle-.14f-.00016f*p.speed*p.speed));
                z+=v*dt;
            }
            s.runSpeed=v;
            float effective=v+airflow;
            float pitch=twin?5*S(44,54,effective):jp?Lerp(12.16f,5,S(26,45,effective)):
                         Lerp(a.id=="sb2c"?13.328f:a.id=="tbm"?11.096f:12.466f,5.3f,S(28,46,effective));
            float sin=Sin(pitch*Deg2Rad),cos=Cos(pitch*Deg2Rad);
            float centre=twin?1.5986f*cos+.47625f*sin+.5969f:jp?1.697f*cos-.4995f*sin+.409f:
                   a.id=="sb2c"?1.807f*cos-.431f*sin+.418f:a.id=="tbm"?1.822f*cos-.533f*sin+.425f:1.886f*cos-.715f*sin+.406f;
            local=new Vector3(x,(jp?18.5f:17.2f)+centre,z);
            orientation=Quaternion.Euler(-pitch,0,0);
            s.wheels.roll+=v*dt;s.wheels.tail+=v*dt*(1-S(24,36,effective));
            s.wheels.control=.31f*S(38,51,effective);
            clear=z>=119;
        }
        float spin=1-Exp(-3.6f*dt);
        p.rpm=Lerp(p.rpm,800+1900*p.throttle,spin);
        p.map=Lerp(p.map,11+43*p.throttle,spin);
        p.heat=Lerp(p.heat,116+100*p.throttle,1-Exp(-.029f*dt));
        p.fuel=Max(0,p.fuel-dt*(.000032f+.000117f*p.throttle));
        p.aileron=Lerp(p.aileron,.043f*Sin(clock)+(hand?.55f*s.roll:0),1-Exp(-7*dt));
        p.elevator=Lerp(p.elevator,s.wheels.control+(hand?.46f*s.pull:0),1-Exp(-7*dt));
        p.rudder=Lerp(p.rudder,s.wheels.rudder+(hand?.56f*s.rudder:0),1-Exp(-7*dt));
        var prior=a.offset;a.offset=local;
        p.pos=deckFrame.TransformPoint(local);
        p.vel=bowHolder.velocity+deckFrame.rotation*Vector3.ClampMagnitude((local-prior)/Max(.001f,dt),41);
        p.speed=p.ias=Max(0,s.runSpeed+airflow);
        var current=deckFrame.rotation*orientation;
        var e=current.eulerAngles;
        a.heading=p.yaw=e.y;p.pitch=-DeltaAngle(0,e.x);p.bank=-DeltaAngle(0,e.z);p.load=1;p.aoa=p.pitch;
        p.aimYaw=deckFrame.eulerAngles.y;p.aimPitch=Clamp(p.aimPitch,3,13);
        a.tr.SetPositionAndRotation(p.pos,current);a.velocity=p.vel;
        if(!clear)return;
        a.sailing=false;
        if(p.ias<(twin?50:43)){
            p.hp=a.hp=0;a.fire=.53f;
            if(a==own)Note("离舰空速不足");
            return;
        }
        s.fromDeck=true;s.launched=watchTime;s.exit=current;s.decision=0;
        p.pitch=vf?2.3f:3.7f;p.aoa=vf?11.2f:jp?6:8.5f;p.load=1.08f;
        p.aimPitch=Max(6,p.aimPitch);p.aimYaw=p.yaw;
        a.velocity=p.vel=p.forward*p.speed+Vector3.Project(sea.breeze,deckFrame.forward);
        if(hand)Note("离舰  /  G 收起落架，F 收襟翼",4);
    }

    // Intercept by matching horizontal travel during the drop and the wet
    // run to SeaCombat. Only the navigator sees this estimate. After release
    // an air torpedo never samples the target's position again.
    static Vector3 TorpLine(Flight p,Vector3 relative,Vector3 motion){
        float fall=Clamp((p.vel.y+Sqrt(Sq(p.vel.y)+19.62f*Max(0,p.pos.y-.91f)))/9.81f,0,4);
        float air=FlatAir(p.vel).magnitude*fall;
        float eta=fall;
        for(int i=0;i<5;i++)eta=fall+Max(0,(relative+motion*eta).magnitude-air)/23;
        return relative+motion*eta;
    }
    void PickAirGoal(SeaPawn a,bool initial){
        if(!initial&&a.nextGoal>watchTime)return;
        a.nextGoal=watchTime+.91f+(a.number%13)*.049f;
        var p=a.pilot;
        a.watch=Closest(a,2);
        if(a.watch!=null&&a.watch.sailing)a.watch=null;
        bool fighter=a.id=="hellcat"||a.id=="f4u"&&p.bomb==0;
        if(a==own&&track&&priority!=null&&priority.Alive&&a.japanese!=priority.japanese)a.target=priority;
        else if(fighter&&a.watch!=null&&(a.watch.Pos-p.pos).sqrMagnitude<5100*5100)a.target=a.watch;
        else{
            if(a.target==null||!a.target.Alive||a.target.Air||initial)
                a.target=Closest(a,1);
            // In the initial strike most sections keep the capital ship as
            // their objective. Others engage screens on the line of approach.
            if(sector==0&&!a.japanese&&a.number%4!=0&&(initial||a.target==null)){
                foreach(var h in taskForce)if(h.hull==0&&h.Alive){a.target=h;break;}
            }
            if(a.target==null&&p.rounds>0)a.target=a.watch;
        }
        if(a.target!=null&&a.target.Sub&&a.target.Pos.y< -4)a.target=null;
    }
    void WingOrders(SeaPawn a,ref AirState s,float age){
        var p=a.pilot;
        bool initial=s.decision<=0;
        PickAirGoal(a,initial);
        var u=a.target;
        bool visible=u!=null&&u.Alive;
        bool land=sector==4&&a.id=="b25b"&&p.bomb>0;
        bool enemyAir=visible&&u.Air&&!land;
        bool fish=FishRack(a)&&p.bomb>0;
        bool dive=a.id=="sb2c"&&p.bomb>0;
        bool carrier=bowHolder!=null&&bowHolder.Alive&&bowHolder.japanese==a.japanese;
        bool transit=s.fromDeck&&age<16;
        bool circle=!land&&(!visible||FloatPlane(a)||p.bomb==0&&p.rounds==0||sector==3&&!enemyAir);
        Vector3 dest=land?(harbor!=null?harbor.objective:new Vector3(0,9,0)):
                     visible?u.Pos+(enemyAir?Vector3.zero:Vector3.up*7):carrier?bowHolder.Pos:a.origin;
        var delta=dest-p.pos;
        var flat=FlatAir(delta);float dist=flat.magnitude;
        Vector3 motion=visible&&!land?u.velocity:Vector3.zero;
        bool extend=a.away&&a.attackTime>watchTime;
        if(!extend)a.away=false;
        float alt=306+17*(a.number%9),speed=FloatPlane(a)?84:fish?87:Twin25(a)?104:dive?107:126;
        float pitch=0,turn=p.yaw;
        p.brake=false;
        if(transit){
            turn=a.oldCourse;
            if(carrier)turn=bowHolder.drive.heading;
            turn+=(a.flightNo%2==0?1:-1)*(3+a.flightNo%5)*S(3,13,age);
            pitch=Min(7,3.85f+S(53,73,p.ias)*3.2f);speed=114;
        }else if(extend){
            turn=Bearing(a.goal-p.pos);
            pitch=Clamp((alt-p.pos.y)*.05f,-4,12);
        }else if(circle){
            // A common search orbit around the convoy or carrier, separated
            // in height by section. Empty bombers return to their own side.
            if(carrier&&(sector==2||p.bomb==0&&!FloatPlane(a)))dest=bowHolder.Pos;
            else if(sector==3&&a.id=="jake"){
                foreach(var h in taskForce)if(h.hull==0&&h.Alive){dest=h.Pos;break;}
            }
            flat=FlatAir(dest-p.pos);dist=flat.magnitude;
            float radius=(a.id=="jake"?1040:1840)+(a.number%7)*89;
            turn=Bearing(flat)+(a.japanese?1:-1)*(90-Clamp((dist-radius)*.052f,-75,86));
            if(FloatPlane(a))alt=a.id=="jake"?194:515;
            pitch=Clamp((alt-p.pos.y)*.047f,-7,9);
        }else if(enemyAir){
            float eta=Min(5.8f,delta.magnitude/Max(91,p.speed)*.63f);
            var lead=delta+(motion-sea.breeze)*eta;
            if(delta.sqrMagnitude<1400*1400)lead=ballistics.Lead(a,u,p.pos,864);
            turn=Bearing(lead);
            pitch=Clamp(Slope(lead),-22,23);
            if(delta.sqrMagnitude<106*106){a.goal=p.pos+p.forward*1350;a.attackTime=watchTime+5;a.away=true;}
        }else{
            float eta=Clamp(dist/Max(65,p.speed),0,46);
            Vector3 approach=flat+FlatAir(motion)*eta;
            if(fish&&dist<2250)
                approach=Vector3.Lerp(approach,TorpLine(p,flat,FlatAir(motion)),1-S(1040,2250,dist));
            var runDir=approach.normalized*Max(53,p.speed)-FlatAir(sea.breeze);
            turn=Bearing(runDir);
            float err=Abs(DeltaAngle(p.yaw,turn));
            bool aligned=err<24;
            if(fish)alt=dist>3600?137:44+(a.number%3)*2;
            else if(a.id=="b25d")alt=84+5*(a.number%4);
            else if(land)alt=421+(a.number%6)*7;
            else if(dive)alt=673+12*(a.number%8);
            else alt=337+(a.number%7)*14;
            pitch=Clamp((alt-p.pos.y)*.063f,-8,9);
            if(aligned&&dist<3050&&!land&&!fish){
                if(dive){
                    p.brake=dist<2010&&p.ias>102;
                    if(dist<1820)pitch=Clamp(Slope(delta+motion*eta)+1.4f,-28,3);
                }else if(a.id!="b25d")pitch=Clamp(Slope(delta+motion*eta)+.54f,-15,5);
                else if(dist<1280)pitch=Clamp(Slope(delta)+1.2f,-4,3);
                if(p.pos.y<(dive?202:a.id=="b25d"?75:126)||dist<440)pitch=Max(pitch,6);
            }
            if(fish&&dist<1600&&p.pos.y<100)pitch=Clamp((alt-p.pos.y)*.058f,-3.6f,5);
            if(Twin25(a)&&dist<2190&&p.bomb>0)s.door=1.2f;
            if(dist<250||dist<770&&err>61){
                a.goal=p.pos+FlatAir(p.forward).normalized*4900;
                a.attackTime=watchTime+17+a.number%7;a.away=true;
                turn=p.yaw;pitch=10;p.brake=false;
            }
        }
        float lift=0;
        if(!transit){
            // Stagger collision checks with guidance updates. Only aircraft
            // within one short closure interval need a closest-pass test.
            foreach(var b in taskForce){
                if(!b.Air||b==a||b.sailing||b.hp<=0)continue;
                var gap=b.pilot.pos-p.pos;
                if(gap.sqrMagnitude>370*370)continue;
                var v=b.velocity-a.velocity;
                float t0=Clamp(-Vector3.Dot(gap,v)/Max(.01f,v.sqrMagnitude),0,1.65f);
                var close=gap+t0*v;
                if(close.sqrMagnitude>34*34||Abs(close.y)>9)continue;
                lift=(a.number>b.number||p.pos.y<97?1:-1)*6.7f;
                break;
            }
        }
        turn=DeltaAngle(p.yaw,turn);
        float limit=p.ias<76?6:Twin25(a)||a.id=="mariner"?11:enemyAir?29:19;
        if(p.pos.y<97)limit=Min(limit,7);
        if(Abs(turn)>44&&pitch<0)pitch=2;
        p.aimYaw=Repeat(p.yaw+Clamp(turn,-limit,limit),360);
        p.aimPitch=Clamp(pitch+lift,-30,23);
        p.throttle=transit?1:Clamp((fish?.51f:dive?.55f:.73f)+(speed-p.ias)*.033f,.24f,1);
        s.decision=watchTime+(dist<1760||enemyAir?.088f:.178f)+.004f*(a.number%5);
    }
    void AiRunWeapons(SeaPawn a,ref AirState s){
        var p=a.pilot;var u=a.target;
        bool land=sector==4&&a.id=="b25b"&&p.bomb>0;
        if(!land&&(u==null||!u.Alive)||a.away)return;
        bool air=!land&&u.Air;
        Vector3 d=land?(harbor!=null?harbor.objective:new Vector3(0,9,0))-p.pos:
                      u.Pos-p.pos+(air?Vector3.zero:Vector3.up*7);
        if(d.sqrMagnitude>1830*1830)return;
        var dir=p.forward;
        if(Vector3.Dot(dir,d)<0)return;
        float range=d.magnitude;
        var drift=land?Vector3.zero:u.velocity;
        bool observer=a==own&&job==Station.Photo;
        if(!land&&p.rounds>0&&a.guns<=0&&range<1290&&range>110){
            var aim=ballistics.Lead(a,u,p.pos,a.id=="sb2c"?833:864);
            float tolerance=air?.99942f:.9977f;
            if(Vector3.Dot(dir,aim)>tolerance&&Repeat(watchTime+.41f*a.number,2.1f)<1.28f)WingGuns(a);
        }
        if(air||observer)return;
        if(p.rockets>0&&range<1100&&range>306&&a.rocketTime<=0&&Vector3.Dot(dir,ballistics.Lead(a,u,p.pos,365))>.9981f)
            WingRockets(a);
        if(p.bomb<=0||a.dropTimer>0)return;
        if(FishRack(a)){
            if(range>760||range<290)return;
            var aim=TorpLine(p,FlatAir(d),FlatAir(drift));
            if(Vector3.Dot(aim.normalized,FlatAir(p.vel).normalized)>(range>465?.99932f:.994f))
                WingDrop(a,ref s,false);
        }else{
            float time=(p.vel.y+Sqrt(Sq(p.vel.y)+19.62f*Max(0,-d.y-.91f)))/9.81f;
            var err=FlatAir(d+(drift-p.vel)*time-.009f*sea.breeze*time*time);
            float scatter=land?74:Twin25(a)?59:48;
            if(err.sqrMagnitude<scatter*scatter&&Vector3.Dot(err,dir)<(Twin25(a)?26:1.8f))
               WingDrop(a,ref s,false);
        }
    }

    void AirGuard(SeaPawn a,float age){
        var p=a.pilot;
        if(age>1.8f)a.gearDown=false;
        if(p.ias>69)p.flaps=false;
        if(p.ias<54){p.flaps=true;p.brake=false;p.throttle=1;}
        float sinkRate=Max(0,-p.vel.y);
        float floor=age<10?8:FishRack(a)&&p.bomb>0?24:55;
        float spare=Clamp((p.ias*p.ias/2560-1)*7.6f,4,Twin25(a)||a.id=="kate"?16:21);
        float recovery=floor+sinkRate*(1.28f+Abs(p.bank)*.021f)+sinkRate*sinkRate/(2*spare);
        if(p.pos.y<=recovery){
            p.aimYaw=p.yaw;p.brake=false;
            p.aimPitch=Max(p.aimPitch,Clamp(5+sinkRate*.26f,6,17));
            if(p.ias<82)p.throttle=1;
        }
        if(p.ias<58){
            p.aimYaw=p.yaw;
            p.aimPitch=Min(p.aimPitch,p.pos.y>86?-3:4);
        }
        if(p.ias<45&&p.pos.y>79)p.aimPitch=-9;
    }
    bool ShipContact(SeaPawn a,float age){
        var p=a.pilot;
        float wing=Min(9,a.Beam*.425f);
        float lower=p.pos.y-Abs(Sin(p.bank*Deg2Rad))*wing;
        if(lower<(a.id=="mariner"?2.76f:1.7f))return true;
        if(lower>56)return false;
        foreach(var ship in taskForce){
            if(ship.Air||!ship.Alive||age<3.2f&&ship==bowHolder)continue;
            if((p.pos-ship.Pos).sqrMagnitude>167*167)continue;
            var v=ship.tr.InverseTransformPoint(p.pos);
            if(Abs(v.z)>ship.Length*.506f||Abs(v.x)>ship.Beam*.53f+1.4f)continue;
            float z=Abs(v.z)/ship.Length;
            float top=ship.Sub?4:ship.Carrier?(ship.hull==30?18.5f:17.3f):
                      ship.hull==0?(z<.19f?34:z<.34f?16:9):ship.hull>=32?(z<.24f?23:8):z<.27f?14:6;
            if(ship.Carrier&&v.x*(ship.hull==30?-1:1)>8&&z<.12f)top+=13;
            if(v.y<top+1.4f)return true;
        }
        return sector==4&&p.pos.y<31&&Abs(p.pos.x)<108&&Abs(p.pos.z)<97;
    }
    void AirWatchMotion(SeaPawn a,float dt){
        if(!a.Alive||dt<=0)return;
        ref var s=ref StateOf(a);
        WingTick(dt);
        var p=a.pilot;
        p.hp=a.hp;
        bool hand=FlightHand(a);
        a.guns-=dt;a.dropTimer-=dt;a.rocketTime-=dt;
        s.rearDelay-=dt;s.photoDelay-=dt;s.door-=dt;
        s.phase=Repeat(s.phase+3*p.rpm*dt,360);
        if(a.sailing){AirRoll(a,ref s,dt,hand);a.airAim=p.forward;return;}
        float age=watchTime-s.launched;
        if(hand){
            if(!s.wasManual)a.away=false;
            if(s.trigger)WingGuns(a);
            if(a.nextGoal<=watchTime)PickAirGoal(a,false);
        }else{
            if(s.wasManual)s.decision=0;
            if(watchTime>=s.decision)WingOrders(a,ref s,age);
            AirGuard(a,age);
            if(age>4)AiRunWeapons(a,ref s);
        }
        if(a==own&&job==Station.Rear&&s.trigger)CrewGuns(a,ref s);
        if(age>2.5f)AutoRear(a,ref s);
        s.wasManual=hand;
        if(Twin25(a))s.bay=MoveTowards(s.bay,s.door>0?1:0,dt*3);
        a.gear=MoveTowards(a.gear,a.gearDown?0:1,dt*.235f);
        a.flaps=MoveTowards(a.flaps,p.flaps?20:0,dt*9);p.gearDrag=1-a.gear;
        float time=watchAnchor+watchTime;
        if(a==own||watchTime>=s.windAt){
            s.weather=Airstream.Wind(time,sea.rain,p.pos.y,a.number);
            s.windAt=watchTime+.084f;
        }
        var wind=sea.breeze;
        if(s.fromDeck&&age<5){
            var axis=s.exit*Vector3.forward;
            wind=Vector3.Lerp(Vector3.Project(wind,axis),wind,S(0,4.6f,age));
        }
        p.Step(dt,hand?s.roll:0,hand?s.pull:0,hand?s.rudder:0,hand&&s.boost,wind+s.weather,time);
        a.velocity=p.vel;a.heading=p.yaw;a.hp=p.hp;
        var pose=p.attitude;
        if(s.fromDeck&&age<1.66f)pose=Quaternion.Slerp(s.exit,pose,S(0,1.66f,age));
        a.tr.SetPositionAndRotation(p.pos,pose);
        if(a==own)a.airAim=Quaternion.Euler(-p.aimPitch,p.aimYaw,0)*Vector3.forward;
        if(ShipContact(a,age)){
            a.hp=p.hp=0;a.fire=.82f;
            if(a==own)Note(p.pos.y<5?"触海":"撞击舰体",2);
        }
    }
    void AirWatchPose(SeaPawn a){
        ref var s=ref StateOf(a);
        bool current=own==a,detail=ReferenceEquals(a.body,a.interior);
        bool inside=current&&job==Station.Pilot&&view!=0;
        var rig=a.body;var p=a.pilot;
        bool change=!s.posed||s.wasDetail!=detail;
        if(!current&&!change&&s.drawAfter>watchTime&&!a.sailing)return;
        float time=watchAnchor+watchTime;
        if(!current){
            float dist=(cam.transform.position-a.Pos).sqrMagnitude;
            s.drawAfter=watchTime+(dist>2700*2700?.235f:dist>920*920?.092f:dist>370*370?.035f:0);
            time+=a.number*.571f;
        }
        s.posed=true;s.wasDetail=detail;
        rig.Pose(time,inside,p.rockets,p.bomb>0,p.aileron,p.elevator,p.rudder);
        if(Twin25(a)){
            rig.On("bomb1",p.bomb>1);rig.On("bomb2",p.bomb>2);rig.On("bomb3",p.bomb>3);
            rig.Spin("bayDoorL",88*s.bay);rig.Spin("bayDoorR",-88*s.bay);
        }
        if(change||a.gear!=s.shownGear||a.flaps!=s.shownFlap){
            rig.Gear(a.gear,a.flaps);s.shownGear=a.gear;s.shownFlap=a.flaps;
        }
        if(a.id=="f4u"){
            if(a.sailing){
                rig.RollTyres(s.wheels.roll,s.wheels.tail,s.wheels.oleo);
                rig.Spin("propeller",s.phase);rig.Spin("propBlur",s.phase);
            }else if(s.fromDeck&&a.gear<.96f){
                float spin=Min(2.53f,watchTime-s.launched);
                rig.RollTyres(s.wheels.roll+s.runSpeed*spin*(1-.1976f*spin),s.wheels.tail,0);
            }
        }
        if(current){
            float hour=(watchHour<0?20.5f:watchHour)+watchTime/3600;
            rig.Meters(p,hour-(Twin25(a)||a.id=="kate"?time/3600:0));
            a.instruments?.Show(inside);
            if(inside)a.instruments?.Meters(p,hour);
        }
    }
}
