using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie {
    bool EnemyUnit(SeaPawn source,SeaPawn other,int kind){
        if(other==null||other==source||source.japanese==other.japanese||other.neutral||
           kind==1&&other.Air||kind==2&&!other.Air||!other.Alive)return false;
        if(other.Sub&&other.drive.depth>3){
            return (source.hull==27||source.hull==28||source.hull>=22&&source.hull<=24)&&
                     (other.Pos-source.Pos).sqrMagnitude<1800f*1800;
        }
        return true;
    }
    SeaPawn Closest(SeaPawn a,int kind){
        if(a==null||!a.tr)return null;
        float radius=float.MaxValue;SeaPawn nearest=null;
        var pos=a.Pos;
        for(int i=0;i<taskForce.Count;i++){
            var b=taskForce[i];if(!EnemyUnit(a,b,kind))continue;
            float distance=(pos-b.Pos).sqrMagnitude;
            if(distance<radius){radius=distance;nearest=b;}
        }
        return nearest;
    }
    int Interest=>job==Station.Flak||job==Station.Rear?2:own.Air?0:1;
    void FindPriority(bool cycle){
        if(cycle&&priority!=null){
            for(int i=1;i<=taskForce.Count;i++){
                var next=taskForce[(priority.number+i)%taskForce.Count];
                if(EnemyUnit(own,next,Interest)){priority=next;return;}
            }
        }
        priority=Closest(own,Interest)??Closest(own,0);
        if(priority==null)track=false;
    }
    void ChangeMount(int group){
        if(own.Air)return;
        if(Submerged(own)){Note("潜航中，浮出水面后可使用火炮",1.9f);return;}
        int index=FirstMount(own,group);
        if(index<0){Note("本舰没有这一组火炮",1.3f);return;}
        var role=(Station)((int)Station.Main+group);
        if(job!=role)TakeWatch(own,role);
        else {
            var all=own.battery.mounts;
            for(int i=1;i<=all.Length;i++){
                int n=(batteryIndex+i)%all.Length;
                if(all[n].group!=group)continue;
                MountNumber(n);break;
            }
            eyeYaw=eyePitch=0;sea.blur.Reset();sound.Event(3);
        }
    }
    void WatchKeys(float dt){
        if(Down(KeyCode.Tab))hide=!hide;
        if(Down(KeyCode.T)){
            watchSpeed=watchSpeed<1.5f?2:watchSpeed<3?4:1;
            sea.blur.Reset();Note("时间倍率    ×"+watchSpeed,1.3f);
        }
        if(!own.Alive)return;
        if(!own.Air){
            if(Down(KeyCode.Alpha1))ChangeMount(0);
            if(Down(KeyCode.Alpha2))ChangeMount(1);
            if(Down(KeyCode.Alpha3))ChangeMount(2);
            if(Down(KeyCode.Alpha4))TakeWatch(own,Station.Helm);
            if(Down(KeyCode.Alpha5))TakeWatch(own,Station.Engine);
            if(Down(KeyCode.Alpha6))TakeWatch(own,Station.Deck);
            if(InBoat&&Down(KeyCode.Alpha7))TakeWatch(own,Station.Dive);
            if(InBoat&&Down(KeyCode.Alpha8))TakeWatch(own,Station.Scope);
            if(InBoat&&Down(KeyCode.Alpha9))TakeWatch(own,Station.Tubes);
        }
        if(Down(KeyCode.V)){
            view=(view+1)%(job==Station.Pilot?3:2);eyeYaw=eyePitch=0;followZoom=1;
            sound.Event(view>0?0:1,.38f);sea.blur.Reset();
        }
        if(Down(KeyCode.Y)){
            if(job==Station.Pilot)freePilot=!freePilot;
            else if(!own.Air&&job!=Station.Deck){
                smartHelm=!smartHelm;
                own.heading=own.drive.heading;own.homeSpeed=own.drive.knots;own.depthHold=own.drive.depth;
            }
        }
        if(!EnemyUnit(own,priority,0))FindPriority(false);
        if(Down(KeyCode.X)||Down(KeyCode.N)){
            bool next=Down(KeyCode.N);
            if(next||priority==null)FindPriority(next);
            track=priority!=null&&(next||!track);
            Note(priority==null?"目前没有可跟踪的目标":track?"跟踪    "+priority.label:"自由瞄准",1.6f);
        }
        WatchLook(dt);
        if(own.Air)AirWatchControl(dt);else ShipWatchControl(dt);
    }
    void LosingWatch(SeaPawn a,float dt){
        if(!a.tr.gameObject.activeSelf)return;
        if(a.deadAt<=0){
            a.deadAt=Max(.0001f,watchTime);
            a.lossPose=a.tr.rotation;a.lossVector=a.velocity;
            a.origin=a.Pos;a.hp=0;
            splashes.Impact(a.Pos+Vector3.up*(a.Air?0:6),false,a.Air?100:240,a.velocity);
            if(a==own){
                view=0;HidePosition();track=false;watchSpeed=1;
                sound.Boom(.8f);Note("已失去战斗能力    打开膝板接管其他岗位",6);
            }
        }
        float loss=watchTime-a.deadAt;
        if(a.Air){
            if(loss<16&&a.Pos.y>-.2f){
                a.lossVector.y-=9.8f*dt;a.lossVector*=Exp(-.036f*dt);
                var p=a.Pos+a.lossVector*dt;
                a.tr.SetPositionAndRotation(p,a.lossPose*Quaternion.Euler(Min(85,loss*17),2*loss,loss*72));
                if(p.y<=-.2f){
                    splashes.Impact(new Vector3(p.x,0,p.z),true,207,a.lossVector*.1f);
                    a.Hide();
                }
            }else a.Hide();
        }else{
            float progression=Clamp01(loss/(a.Sub?18:43));
            float angle=SmoothStep(0,1,progression);
            Vector3 sink=a.origin+a.lossVector*(10*(1-Exp(-loss*.1f)))-Vector3.up*(angle*(21+a.Beam*1.4f)+loss*.055f);
            a.tr.SetPositionAndRotation(sink,a.lossPose*Quaternion.Euler(12*progression,5*progression,(a.number%2==1?-1:1)*103*angle));
            a.drive.wakeDims.z=Max(0,a.drive.wakeDims.z-dt*.14f);
            if(progression>=1)a.Hide();
        }
    }
    void SimulateWatch(float interval){
        if(interval<=0)return;
        // Resolve the whole wall-clock interval even on 90/120 Hz displays.
        // A fast-forward frame uses more substeps, never a larger timestep.
        int n=Max(1,CeilToInt(interval*60-.00001f));
        float dt=interval/n;
        sea.Conditions(watchAnchor+watchTime,sector==2?-.19f:0,watchHour+watchTime/3600,sector==2?0:1);
        if(sector==2)sea.LaunchSun(watchTime);
        for(int j=0;j<n;j++){
            watchTime+=dt;queueTime+=dt;
            fireClock=Max(0,fireClock-dt);flashThrottle=Max(0,flashThrottle-dt);
            for(int i=0;i<taskForce.Count;i++){
                var a=taskForce[i];
                if(!a.Alive){LosingWatch(a,dt);continue;}
                if(a.Air)AirWatchMotion(a,dt);else ShipWatchMotion(a,dt);
                a.hitShake=Max(0,a.hitShake-dt);
            }
            if(own.Alive&&job==Station.Deck)WalkWatch(dt);
            ballistics.Step(dt,watchTime,sea.breeze);
        }
        if(!own.Alive&&own.deadAt<=0)LosingWatch(own,0);
        if(own.Alive&&UnsafePost(own,job)){
            TakeWatch(own,Station.Dive,false);
            Note("甲板已封闭，转入潜航室",2);
        }
    }
    void RefreshWatch(float dt){
        if(own==null||ballistics==null)return;
        sea.paper=0;
        for(int i=0;i<taskForce.Count;i++){
            var a=taskForce[i];if(!a.Alive)continue;
            if(a.Air)AirWatchPose(a);else ShipWatchPose(a);
        }
        if(bowHolder!=null&&bowHolder.Alive){
            for(int i=0;i<watchDetail.Count;i++){
                var hand=watchDetail[i];
                if(queueTime<=LongDeck)DirectPassingCrew(i,queueTime,hand);
                else if(i==0||i==3)hand.Pose(watchTime+i,-1);
            }
        }
        WatchCamera(dt);
        watchCrew?.Update(taskForce,own,cam,watchTime,Clamp01(fireClock/3),job==Station.Deck,foot);
        fx.Begin();
        ballistics.Draw(fx,cam,watchTime);
        fx.End();splashes.Tick(dt,cam,sea.breeze);
    }
    void FleetSound(float dt){
        if(own==null)return;
        bool diver=InBoat&&own.drive.depth>2;
        bool fire=fireClock>0;
        sound.Mix(muted,paused,own.Air?1:6,own.Air&&own.Alive?own.pilot.rpm:0,fire?11:0,watchTime);
        if(!own.Air)sound.Bridge(own.Alive?own.drive.knots/Max(1,own.drive.maxKnots):0,diver,view!=0,fire);
        sound.Score(6,watchTime,paused,fire,diver,callTimer>0,mapOpen,dt);
    }
    void FleetTick(float dt){
        if(Down(KeyCode.Escape)){
            if(settings||help)settings=help=false;
            else {paused=!paused;Lock(!paused);}
        }
        if(Down(KeyCode.P)&&!settings&&!help){paused=!paused;Lock(!paused);}
        if(Down(KeyCode.F1)){help=!help;paused=help;Lock(!paused);}
        if(!paused&&own!=null){
            WatchKeys(dt);
            float elapsed=dt*watchSpeed;SimulateWatch(elapsed);RefreshWatch(elapsed);
        }
        FleetSound(dt);
    }
}
