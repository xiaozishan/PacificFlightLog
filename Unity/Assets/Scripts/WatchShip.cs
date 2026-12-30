using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Control changes never replace the pawn. The drive, loaded tubes and each
// mount's train, recoil and magazine state survive every change of station.
public partial class Sortie {
    GunBattery.Mount ActiveGun {
        get {
            var all = own?.battery?.mounts;
            return all != null && batteryIndex >= 0 && batteryIndex < all.Length ? all[batteryIndex] : null;
        }
    }
    int FirstMount(SeaPawn a,int group) {
        var all = a?.battery?.mounts;
        if (all != null) for (int i=0;i<all.Length;i++) if (all[i].group == group) return i;
        return -1;
    }
    void MountNumber(int absoluteIndex) {
        var all = own?.battery?.mounts;
        if (all == null || absoluteIndex < 0 || absoluteIndex >= all.Length) return;
        batteryIndex = absoluteIndex;
        watchAim = all[absoluteIndex].Direction;
        mountYaw = Bearing(watchAim);
        mountPitch = Slope(watchAim);
        handFire = false;
        shipTap = false;
        eyeYaw = eyePitch = 0;
    }
    static bool ShipRack(SeaPawn a) => a.hull == 27 || a.hull == 28;
    static bool ShipScreen(SeaPawn a) => ShipRack(a) || a.hull>=22 && a.hull<=24;
    static bool ShipCharges(SeaPawn a,SeaPawn target) =>
        ShipRack(a) || ShipScreen(a) && target!=null && target.Sub;
    static int ShipTubes(SeaPawn a) {
        int h = a.hull;
        if (a.Sub) return 10;
        if (h == 6) return 6;
        if (h >= 1 && h <= 7) return 8;
        return h == 8 || h == 9 || (h >= 22 && h <= 24) ? 4 : 0;
    }
    bool CanOrdnance(SeaPawn a) => a != null && (ShipRack(a) || ShipTubes(a) != 0);
    string ShipWeapon(SeaPawn a) => !CanOrdnance(a) ? "" :
        ShipCharges(a,a==own ? track?priority:null : a.target) ? "深弹" : "鱼雷";

    // One button event can fall between two 60 Hz steps. Keep its edge
    // until a step consumes it, without repeating single-shot launches.
    Transform priorShip,shipCombatScene;
    Station priorStation;
    bool shipTap;
    float shipHandles,shipSplit,shipReportAfter;
    void ShipWatchControl(float dt) {
        var a = own;
        if (a == null || !a.Alive || a.Air) return;
        var d = a.drive;
        if (priorShip != a.tr || priorStation != job) {
            priorShip = a.tr;
            priorStation = job;
            shipTap = handFire = handSub = false;
            shipReportAfter = 0;
            shipHandles = (d.port+d.starboard)*.5f;
            shipSplit = (d.port-d.starboard)*.5f;
            if (Guns) smartHelm = true;
        }
        if (job == Station.Deck) return;
        dt = Clamp(dt,0,.12f);
        float throttle = Axis(KeyCode.W,KeyCode.S);
        int engineTap=(Down(KeyCode.W)?1:0)-(Down(KeyCode.S)?1:0);
        float helm = Axis(KeyCode.D,KeyCode.A);
        float split = d.singleShaft ? 0 : Axis(KeyCode.E,KeyCode.Q);
        if (Abs(throttle)<.045f) throttle=0;
        if (Abs(helm)<.045f) helm=0;
        bool order = throttle != 0 || engineTap != 0 || helm != 0 || split != 0;
        if (smartHelm && order) {
            smartHelm=false;
            Note("手动操舵",1.1f);
        }
        if (smartHelm) {
            if (Down(KeyCode.Y)) {
                a.oldCourse = d.heading;
                a.origin = a.Pos;
            }
            shipHandles = (d.port+d.starboard)*.5f;
            shipSplit = (d.port-d.starboard)*.5f;
        } else {
            if (a.moored && (throttle != 0 || engineTap != 0 || split != 0)) {
                a.moored=false;
                Note("解缆    /    注意邻舰与岸线",2);
            }
            float change = throttle*dt*.46f + engineTap*.061f;
            shipHandles = Clamp(shipHandles+change,-1,1);
            if (Abs(shipHandles)<.025f && throttle == 0) shipHandles=0;
            shipSplit = MoveTowards(shipSplit,split*.92f,dt*1.24f);
            d.port = Clamp(shipHandles+shipSplit,-1,1);
            d.starboard = Clamp(shipHandles-shipSplit,-1,1);
            d.rudderOrder = helm*35;
            a.heading = d.heading;
            a.homeSpeed = shipHandles*d.maxKnots;
        }
        if (Guns) {
            if (Down(KeyCode.F)) {
                fullSalvo = !fullSalvo;
                Note(fullSalvo ? "同组齐射    /    仅射界内炮位参加" : "本炮射击    /    其余炮位托管",1.9f);
            }
            handFire = Held(0);
            shipTap |= Press(0);
        } else shipTap = handFire = false;

        if (a.Sub) {
            int rise = (K(KeyCode.PageUp) || (!Guns && K(KeyCode.R))) ? 1 : 0;
            int dive = (K(KeyCode.PageDown) || (!Guns && K(KeyCode.F))) ? 1 : 0;
            int edge = ((Down(KeyCode.PageDown) || (!Guns && Down(KeyCode.F))) ? 1 : 0)
                      -((Down(KeyCode.PageUp) || (!Guns && Down(KeyCode.R))) ? 1 : 0);
            if (dive != rise || edge != 0) {
                d.depthOrder = Clamp(d.depthOrder+edge*.66f+(dive-rise)*dt*6.3f,0,115);
                if (d.depthOrder<.31f) d.depthOrder=0;
                a.depthHold=d.depthOrder;
            }
            if (Down(KeyCode.G)) {
                d.scopeUp = !d.scopeUp;
                Note(d.scopeUp ? "升潜望镜" : "降潜望镜",1.2f);
            }
            if (Down(KeyCode.H)) {
                tubeIndex = (tubeIndex+1)%10;
                Note((tubeIndex<6?"艏管  ":"艉管  ")+(tubeIndex+1)+((a.ready & (1<<tubeIndex))!=0?"    就绪":"    装填中"),1.4f);
            }
        }
        if (Down(KeyCode.Space) && CanOrdnance(a)) handSub=true;
    }

    // Historical shadowing in Bungo. The Pearl Harbor map also compresses
    // the carrier transit. Do not start a surface duel across that gap.
    bool ShipCease => sector == 1 && shipCombatScene != seaRoot;
    bool ShipDuel => sector != 6 || shipCombatScene == seaRoot;
    static bool ShipHostile(SeaPawn a, SeaPawn b) =>
        b != null && b.japanese != a.japanese && !b.neutral && b.Alive;
    static Vector3 ShipLevel(Vector3 v) {
        v.y=0;
        return v;
    }
    static Vector3 ShipCourse(float degrees) {
        float r = degrees*Deg2Rad;
        return new Vector3(Sin(r),0,Cos(r));
    }
    // A ship's navigator and lookout run at a lower, staggered cadence.
    // Give a submerged contact to the screen, never to a gun director.
    void ShipOrders(SeaPawn a,bool autoRudder) {
        var d = a.drive;
        var at = a.Pos;
        a.nextGoal = watchTime + (TouchMode?.59f:.37f) + .037f*(a.number%5);
        a.target=Closest(a,1);
        a.watch=Closest(a,2);
        if (a==own && track && ShipHostile(a,priority)) {
            if (priority.Air) a.watch=priority;
            else a.target=priority;
        }
        if (a.target != null && a.target.Sub && a.target.drive.depth > 2.8f) {
            if (!ShipScreen(a) || ShipCease || (at-a.target.Pos).sqrMagnitude>1800*1800) {
                a.target=null;
                float best=1e12f;
                for (int i=0;i<taskForce.Count;i++) {
                    var b=taskForce[i];
                    if (b.Air || !ShipHostile(a,b) || b.Sub && b.drive.depth>2.8f) continue;
                    float r=(at-b.Pos).sqrMagnitude;
                    if (r<best) {best=r;a.target=b;}
                }
            }
        }
        if (!autoRudder || a.moored) return;
        float ordered = a.homeSpeed;
        float aim = a.oldCourse;
        var enemy = a.target;
        bool exercise = sector==7 && ShipHostile(a,enemy);
        if (a.Sub) {
            if (a!=own) {
                if (d.battery<.034f) a.depthHold=0;
                if (exercise && d.battery>.07f) a.depthHold=(at-enemy.Pos).sqrMagnitude<340*340?31:11.5f;
                d.depthOrder=a.depthHold;
                d.scopeUp=d.depthOrder>0 && d.depthOrder<14;
            }
            if (ShipHostile(a,enemy)) {
                aim=Bearing(enemy.Pos+enemy.velocity*(exercise?48:21)-at);
                if (exercise && (enemy.Pos-at).sqrMagnitude<460*460) aim+=129;
            }
            if (a!=own) ordered=exercise?5.8f:Clamp(ordered,2,6.5f);
        } else if (ShipScreen(a) && !ShipCease && ShipHostile(a,enemy) && enemy.Sub) {
            aim=Bearing(enemy.Pos+enemy.velocity*12-at);
            ordered=d.maxKnots*.84f;
        } else if (exercise) {
            var toward = enemy.Pos + enemy.velocity*15 - at;
            float relative=Bearing(toward);
            float broadside = DeltaAngle(d.heading,relative)>=0 ? 1:-1;
            float separation= a.hull==0 || a.hull>=32 ? 3150 : a.hull==1 ? 2040 : 1550;
            aim=relative-broadside*Clamp(87+(separation-toward.magnitude)*.049f,12,146);
            ordered=Max(ordered,d.maxKnots*.73f);
        } else {
            // Weave at the approach of a strike, then ease back to the
            // original lane. Carriers steaming into the wind hold their line.
            var axis=ShipCourse(a.oldCourse);
            var lateral=new Vector3(axis.z,0,-axis.x);
            aim-=Clamp(Vector3.Dot(at-a.origin,lateral)*.048f,-22,22);
            if (!a.Carrier && (sector==0 || sector==3) && a.watch!=null && (a.watch.Pos-at).sqrMagnitude<3500*3500)
                aim+=Sin(watchTime*(a.hull==0?.049f:.074f)+a.number*1.57f)*(a.hull==0?14:23);
        }
        // Closest approach in a bounded time interval. Keep submerged
        // boats out of the surface traffic calculation.
        float bias=0, speedFactor=1;
        if (!a.Sub || d.depth<6) {
            for (int i=0; i<taskForce.Count; i++) {
                var b=taskForce[i];
                if (b==a || b.Air || !b.Alive || b.Sub && b.drive.depth>6) continue;
                var delta=ShipLevel(b.Pos-at);
                if (delta.sqrMagnitude>1200*1200 || Vector3.Dot(delta,a.tr.forward)<-b.Beam) continue;
                var motion=ShipLevel(b.velocity-a.velocity);
                float t=Clamp(-Vector3.Dot(delta,motion)/Max(.02f,motion.sqrMagnitude),0,46);
                float r=(delta+motion*t).magnitude;
                float guard=.39f*(a.Length+b.Length)+a.Beam+b.Beam;
                if (r>=guard) continue;
                float threat=(1-r/guard)*(1-t/64);
                float s=Vector3.Dot(delta,a.tr.right);
                float steer=s>guard*.13f?-1:1;
                if (threat>Abs(bias)) bias=threat*steer;
                speedFactor=Min(speedFactor,1-.72f*threat);
            }
        }
        a.heading=Repeat(aim+bias*73,360);
        a.Orders(ordered*speedFactor/Max(d.maxKnots,1));
    }

    void ShipWatchMotion(SeaPawn a,float dt) {
        if (a==null || a.Air || !a.Alive || !(dt>0)) return;
        if (a!=own && a.tr==priorShip) priorShip=null;
        var d=a.drive;
        bool navigator=a!=own || job==Station.Deck || smartHelm;
        if (watchTime>=a.nextGoal) ShipOrders(a,navigator);
        if (a.moored) {
            a.Orders(0);
            d.rudderOrder=0;
        } else if (navigator) {
            float turn=DeltaAngle(d.heading,a.heading);
            float courseError=turn-d.yawRate*(4.1f+.043f*d.length);
            d.rudderOrder=Clamp(courseError*1.44f,-35,35)*(d.knots<-.2f?-1:1);
        }
        d.health=a.hp;
        d.water=a.water;
        d.Tick(dt,watchAnchor+watchTime,sea.waves);
        a.velocity=d.velocity;
        if (a.moored) {
            var p=a.Pos;
            p.x=a.anchor.x;p.z=a.anchor.z;
            a.tr.position=p;
            a.velocity.x=a.velocity.z=0;
            d.velocity=a.velocity;
        }
        ShipStores(a,dt);
        // Aim and ammunition stay on simulation time, including speed-up.
        // A held gun is stepped at 60 Hz. Other mounts can share an update.
        a.attackTime+=dt;
        bool held=a==own && Guns;
        float cadence=a==own?0:TouchMode?.066f:.033f;
        if (a.attackTime>=cadence) {
            a.battery.Tick(a.attackTime);
            a.attackTime=0;
            ShipBattery(a,held);
        }
    }
    void ShipWatchPose(SeaPawn a) {
        if (a==null || a.Air || !a.Alive || a.battery==null) return;
        // Bring a newly selected sight up to date immediately, including
        // frames with no fixed simulation step. Recoil stays on fixed time.
        if (a!=own || !Guns || ActiveGun==null || a.Sub && a.drive.depth>.6f) return;
        var m=ActiveGun;
        var dir=track && ShipHostile(a,priority)
            ? ballistics.Lead(a,priority,m.elevation.position,m.speed) : watchAim;
        if (dir.sqrMagnitude>.001f) m.Aim(dir);
    }

    // Hand firing uses the actual bores. The AI has a small, correlated
    // director error plus separate per-round dispersion. All variation is
    // indexed by the simulation clock and mount, never by rendered frames.
    Action<Vector3,Vector3,int,float> shipShot;
    SeaPawn firingShip;
    float shipSpread;
    uint shipNoise;
    float ShipNoise() {
        unchecked { shipNoise=shipNoise*1664525u+1013904223u; }
        return (shipNoise>>8)*(2f/16777216f)-1f;
    }
    void ShipRound(Vector3 p,Vector3 dir,int mm,float speed) {
        if (shipSpread>0) {
            var noise=new Vector3(ShipNoise(),ShipNoise(),ShipNoise());
            dir=(dir+noise*shipSpread).normalized;
        }
        ballistics.Shot(firingShip,p,dir,mm,speed);
    }
    void ShipFire(SeaPawn a,GunBattery.Mount m,int index,bool manual,bool air) {
        if (m.remaining>0) return;
        if (shipShot==null) shipShot=ShipRound;
        firingShip=a;
        shipSpread=manual?0:air?(m.mm<50?.043f:.025f):m.mm<50?.012f:.0086f;
        unchecked { shipNoise=(uint)(a.number*211007+index*34841+RoundToInt(watchTime*1111)); }
        bool fired=m.Fire(shipShot);
        firingShip=null;
        if (!fired) return;
        if (manual && (sector!=6 || track && !air)) shipCombatScene=seaRoot;
        if (a!=own) return;
        if (manual || m.mm>=100) {
            fireClock=Max(fireClock,3);
            a.hitShake=Max(a.hitShake,Clamp(m.mm*.00065f,.014f,.32f));
        }
        if (watchTime>=shipReportAfter && sound!=null && (manual || m.mm>=76)) {
            if (m.mm>=76) sound.Boom(Clamp(m.mm*.0037f,.31f,1));
            else sound.Gun();
            shipReportAfter=watchTime+(m.mm>=76?.27f:.078f);
        }
    }
    void ShipBattery(SeaPawn a,bool held) {
        if (a.neutral || a.battery==null || ballistics==null) return;
        bool click=held && shipTap;
        if (held) shipTap=false;
        if (a.Sub && a.drive.depth>.6f) {
            if (click) Note("浮出水面后才能使用甲板炮",1.7f);
            return;
        }
        var mounts=a.battery.mounts;
        var gun=held?ActiveGun:null;
        bool authorized=!ShipCease;
        var surface=authorized && ShipDuel && ShipHostile(a,a.target) ? a.target:null;
        if (surface!=null && surface.Sub && surface.drive.depth>2.8f) surface=null;
        var flyer=authorized && ShipHostile(a,a.watch) && !a.watch.sailing ? a.watch:null;
        if (gun==null && surface==null && flyer==null) return;
        var at=a.Pos;
        float surfaceRange=surface==null?1e8f:(surface.Pos-at).magnitude;
        float airRange=flyer==null?1e8f:(flyer.Pos-at).magnitude;
        bool locked=held && track && ShipHostile(a,priority);
        bool trigger=held && (handFire || click);
        bool mobile=TouchMode;
        int load=mobile && sea.phone!=null?sea.phone.step:0;
        for (int i=0; i<mounts.Length; i++) {
            var m=mounts[i];
            bool manual=gun!=null && (i==batteryIndex || fullSalvo && m.group==gun.group);
            if (manual) {
                Vector3 wanted=locked?ballistics.Lead(a,priority,m.elevation.position,m.speed):watchAim;
                if (wanted.sqrMagnitude<.001f) wanted=m.Direction;
                m.Aim(wanted);
                if (!trigger) continue;
                if (m.masked || (locked || fullSalvo) && m.error>(m.mm<50?2.1f:.55f)) {
                    if (click && !fullSalvo) Note(m.masked?"射界受限    /    转舵或切换炮位":"炮身跟进中    /    长按开火",1.25f);
                    continue;
                }
                ShipFire(a,m,i,true,locked && priority.Air);
                continue;
            }
            if (!authorized || watchTime<a.mountDelays[i]) continue;
            bool light=m.mm<50;
            float refresh=light?(mobile?.144f:.092f):m.mm>150?.29f:.156f;
            refresh*=1+.16f*load;
            a.mountDelays[i]=watchTime+refresh*(.91f+.038f*(i%7));
            bool dual=m.pitchMax>=65 || m.mm<=76;
            float ceiling=light?Min(m.range,2450):Min(m.range,5550);
            bool antiAir = dual && airRange<ceiling &&
                (m.group==2 || light || surfaceRange>m.range || airRange<Min(2300,surfaceRange*.7f));
            var target=antiAir?flyer:surface;
            if (target==null || !antiAir && surfaceRange>Min(m.range,light?1500:26500)) continue;
            if (light && !antiAir && surfaceRange>900 && m.mm<28) continue;
            if (antiAir && airRange<45) continue;
            var dir=ballistics.Lead(a,target,m.elevation.position,m.speed);
            float phase=watchTime*(antiAir?1.8f:.29f)+a.number*5.37f+i*.616f;
            float miss=antiAir?(light?.036f:.026f):m.mm>200?.012f:.0087f;
            dir+=new Vector3(Sin(phase),Cos(phase*1.21f)*.74f,Sin(phase*.67f))*miss;
            m.Aim(dir);
            if (m.masked || m.remaining>0 || m.error>(antiAir?2.08f:light?1.21f:.36f)) continue;
            // Stagger short AA bursts and individual directors. Small guns
            // thin their fire on slower phones before the round pool fills.
            if (watchTime<1.6f+.193f*((i*11+a.number*5)%24)) continue;
            if (light) {
                float duty=antiAir?.285f:.21f;
                if (mobile) duty*=.78f-.084f*load;
                if (Repeat(watchTime*.207f+i*.619f+a.number*.37f,1)>duty || ballistics.Active>(mobile?1100:2600)) continue;
            }
            ShipFire(a,m,i,false,antiAir);
        }
    }

    static int NextShipTube(SeaPawn a,int begin,int count) {
        for (int i=0;i<count;i++) {
            int index=(begin+i)%count;
            if ((a.ready & (1<<index))!=0) return index;
        }
        return -1;
    }
    static float DeckFishStation(int hull,int index) {
        // Positions match the drum centres in escorts.js after the +Z import.
        switch (hull) {
            case 1:return index<4?-7.6f:-25.9f;
            case 5:return index<4?6.1f:-10.8f;
            case 6:return index<3?4.4f:-12.1f;
            case 7:return index<4?5:-13.3f;
            case 8:case 9:case 22:return -10.5f;
            case 23:case 24:return 1.28f;
            default:return index<4?5.1f:-13.3f;
        }
    }
    static Vector3 ShipFishAim(Vector3 p,SeaPawn target,float speed) {
        // Underwater runs are straight at a set water speed. Unlike a
        // shell, a torpedo no longer inherits its launcher's velocity.
        var delta=ShipLevel(target.Pos-p);
        var relative=ShipLevel(target.velocity);
        float t=delta.magnitude/speed;
        for (int k=0;k<6;k++) t=(delta+relative*t).magnitude/speed;
        return (delta+relative*t).normalized;
    }
    void ShipStores(SeaPawn a,float dt) {
        if (!CanOrdnance(a) || a.neutral || ballistics==null) return;
        int count=ShipTubes(a);
        a.torpCD=Max(0,a.torpCD-dt);
        if (count>0) {
            int mask=(1<<count)-1;
            a.ready&=mask;
            if (a.ready!=mask) for (int i=0;i<count;i++) {
                if ((a.ready & (1<<i))!=0) continue;
                a.tubeTimes[i]=Max(0,a.tubeTimes[i]-dt);
                if (a.tubeTimes[i]<=0) a.ready|=1<<i;
            }
        }
        bool station=a==own && job!=Station.Deck;
        bool order=station && handSub;
        if (order) handSub=false;
        // The helmsman and submarine attack team reserve the ship's
        // weapons. Other watches leave them with the weapons officer.
        if (!order) {
            if (station && (job==Station.Helm || job==Station.Dive ||
                job==Station.Scope || job==Station.Tubes)) return;
            if (a.torpCD>0 || ShipCease || !ShipDuel || watchTime<a.nextAttack) return;
            a.nextAttack=watchTime+1.03f+.07f*(a.number%4);
            if (!ShipHostile(a,a.target) || watchTime<12+a.number%6) return;
        }
        if (a.torpCD>0) {
            if (order) Note("准备下一发    /    "+CeilToInt(a.torpCD)+" s",1.2f);
            return;
        }
        var victim=order?(track && ShipHostile(a,priority) && !priority.Air?priority:null):a.target;
        if (ShipCharges(a,victim)) {
            var aft=a.tr.TransformPoint(new Vector3(a.side==0?1.6f:-1.6f,2,-.486f*a.Length));
            if (!order && (!victim.Sub || (ShipLevel(aft-victim.Pos)-ShipLevel(victim.velocity)*(victim.drive.depth/6.25f)).sqrMagnitude>44*44)) return;
            a.side=1-a.side;
            ballistics.Launch(a,aft,a.velocity-a.tr.forward*2.45f,4);
            a.torpCD=order?3.3f:8.3f;
            if (order) {
                shipCombatScene=seaRoot;
                Note("深弹离架",1.24f);
                sound?.Gun();
            }
            return;
        }
        if (a.Sub && a.drive.depth>22) {
            if (order) Note("上浮至 22 米以内再发射",1.7f);
            return;
        }
        if (!order) {
            float d=(victim.Pos-a.Pos).sqrMagnitude;
            if (victim.Sub || d<390*390 || d>(a.Sub?3900*3900:3200*3200)) return;
        }
        int tube=order && a.Sub?Clamp(tubeIndex,0,9):NextShipTube(a,a.reloadIndex,count);
        if (tube<0 || (a.ready & (1<<tube))==0) {
            if (order) Note(a.Sub?"本管装填中    /    H 换管":"发射管装填中",1.4f);
            return;
        }
        float speed=a.Sub?23.2f:24.5f;
        Vector3 origin,dir;
        if (a.Sub) {
            if (!order) {
                var aim=ShipFishAim(a.Pos,victim,speed);
                int begin=Vector3.Dot(a.tr.forward,aim)<0?6:0;
                tube=NextShipTube(a,begin,count);
                if (tube<0) return;
            }
            var t=a.tubes!=null && tube<a.tubes.Length?a.tubes[tube]:null;
            origin=t?t.position:a.tr.TransformPoint(new Vector3(0,-1.55f,tube<6?44.26f:-45.3f));
            origin.y=Min(origin.y,-.19f);
            var bore=ShipLevel(t?t.forward:tube<6?a.tr.forward:-a.tr.forward).normalized;
            dir=victim==null?bore:ShipFishAim(origin,victim,speed);
            if (Vector3.Dot(bore,dir)<.49f) {
                if (order) Note("目标超出本管射角    /    H 选艏艉管",1.82f);
                return;
            }
        } else {
            var desired=victim!=null?ShipFishAim(a.Pos,victim,speed):ShipLevel(watchAim).normalized;
            float angle=DeltaAngle(a.drive.heading,Bearing(desired));
            float side=angle<0?-1:1;
            if (Abs(angle)<38 || Abs(angle)>142) {
                if (!order || victim!=null) {
                    if (order) Note("转向目标侧舷    /    发射角 38°–142°",1.8f);
                    return;
                }
                angle=side*90;
            }
            origin=a.tr.TransformPoint(new Vector3(side*(.5f*a.Beam+.55f),a.hull==1?5.75f:3.5f,DeckFishStation(a.hull,tube)));
            // The fixed exterior tube covers are not articulated. Start
            // at the rail on the chosen broadside to avoid clipping the hull.
            dir=victim!=null?ShipFishAim(origin,victim,speed):ShipCourse(a.drive.heading+angle);
        }
        if (!order) {
            var uncertainty=Sin(1.73f*a.number+watchTime*.29f)*2.48f;
            dir=Quaternion.Euler(0,uncertainty,0)*dir;
        }
        ballistics.Launch(a,origin,dir*speed,2);
        a.ready&=~(1<<tube);
        a.tubeTimes[tube]=a.Sub?96:142;
        a.reloadIndex=(tube+1)%count;
        a.torpCD=order?(a.Sub?1.65f:1.89f):a.Sub?38:52;
        if (!order) return;
        shipCombatScene=seaRoot;
        int next=NextShipTube(a,a.reloadIndex,count);
        if (next>=0) tubeIndex=next;
        Note((a.Sub?(tube<6?"艏管  ":"艉管  ")+(tube+1):Vector3.Dot(dir,a.tr.right)<0?"左舷":"右舷")+"    /    鱼雷发射",1.7f);
        sound?.Gun();
    }
}
