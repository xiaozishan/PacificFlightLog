using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie{
    Vector2 crewDelta;
    float bootAngle,footClock,walkYaw;
    const float ScopeWater=.46f;
    Vector3 DeckStart(SeaPawn a){
        footClock=0;
        bootAngle=walkYaw=job==Station.Deck?DeckPath.Yaw(a.hull):0;
        return job==Station.Deck?DeckPath.Start(a.hull):Vector3.zero;
    }
    void WalkWatch(float dt){
        if(seaman==null)return;
        // Follow the head with the pelvis at walking speed. Never snap a
        // planted foot by feeding a full mouse delta into the body root.
        footClock+=dt;
        var move=Vector2.ClampMagnitude(new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)),1);
        float f=K(KeyCode.LeftShift)?2.75f:1.47f;
        float yaw=K(KeyCode.C)?walkYaw:eyeYaw;walkYaw=yaw;
        bootAngle=MoveTowardsAngle(bootAngle,yaw,(move.sqrMagnitude>.01f?106:131)*dt);
        walkSpeed=MoveTowards(walkSpeed,move.y*f,dt*5.6f);
        sidestep=MoveTowards(sidestep,move.x*f*.78f,dt*5.1f);
        var rotation=Quaternion.Euler(0,bootAngle,0);
        var step=rotation*new Vector3(sidestep,0,walkSpeed)*dt;
        var next=DeckPath.Move(own.hull,foot,step);
        var travel=next-foot;travel.y=0;foot=next;
        march+=travel.magnitude;
        var actual=Quaternion.Inverse(rotation)*travel/Max(.00001f,dt);
        var person=seaman.obj.transform;
        person.localPosition=foot;person.localRotation=rotation;
        seaman.Walk(footClock,march,actual.z,actual.x,Clamp(own.drive.roll*.074f,-.49f,.49f),-eyePitch*.65f,0);
    }
    void WatchLook(float dt){
        float gain=(Held(1)?.46f:1.56f)*(TouchMode?.77f:1);
        float x=AX*gain,y=AY*gain;bool free=K(KeyCode.C);
        crewDelta=Vector2.zero;
        if(own.Air&&job!=Station.Pilot){
            if(!free)crewDelta=new Vector2(x,y);
        }
        if(job==Station.Pilot&&!free&&!freePilot){
            float t=1-Exp(-dt*13);
            eyeYaw=LerpAngle(eyeYaw,0,t);eyePitch=Lerp(eyePitch,0,t);
        }else if(Guns&&!free){
            if(!track){
                mountYaw=Repeat(mountYaw+x,360);
                mountPitch=Clamp(mountPitch+y,-12,86);
                watchAim=Quaternion.Euler(-mountPitch,mountYaw,0)*Vector3.forward;
            }else if(priority!=null&&ActiveGun!=null){
                watchAim=ballistics.Lead(own,priority,ActiveGun.elevation.position,ActiveGun.speed);
                mountYaw=Bearing(watchAim);mountPitch=Slope(watchAim);
            }
            eyeYaw=eyePitch=0;
        }else{
            if(!own.Air||job==Station.Pilot||free){
                eyeYaw=DeltaAngle(0,eyeYaw+x);
                eyePitch=Clamp(eyePitch+y,-68,view==0&&job!=Station.Deck?30:72);
            }
        }
        if(!own.Air || freePilot || job!=Station.Pilot)
            followZoom=Clamp(followZoom*Exp(-Wheel*.1f),.56f,2.04f);
        if(job==Station.Deck&&!free)eyeYaw=bootAngle+Clamp(DeltaAngle(bootAngle,eyeYaw),-83,83);
        if(job==Station.Pilot&&view!=0)eyeYaw=Clamp(eyeYaw,-154,154);
    }
    static Vector3 PilotEye(SeaPawn a){
        if(a.instruments!=null)return a.instruments.root.transform.localPosition;
        switch(a.id){
            case "b25b":case "b25d":return new Vector3(-.349f,1.064f,3.1242f);
            case "kate":return new Vector3(0,.801f,.431f);
            case "sb2c":return new Vector3(0,1.024f,-.11f);
            case "tbm":return new Vector3(0,1.375f,.04f);
            default:return new Vector3(0,1.14f,-1.421f);
        }
    }
    void WatchVantage(Vector3 p,Quaternion q,float field,float near=.047f){
        cam.nearClipPlane=near;cam.fieldOfView=field;
        cam.transform.SetPositionAndRotation(p,q);
    }
    void PlaneVantage(SeaPawn a){
        var tr=a.tr;bool zoom=Held(1),inside=view!=0;
        if(crewPosition!=null){
            var cp=crewPosition;
            cp.Show(job==Station.Rear||inside);
            cp.Pose(watchTime,crewDelta.x,crewDelta.y,handFire,zoom,inside);
            crewDelta=Vector2.zero;
            if(inside){
                WatchVantage(cp.Eye,cp.Rotation,cp.Fov,.022f);return;
            }
        }
        if(inside){
            float pitch=view==1?5:32;
            var eye=tr.TransformPoint(PilotEye(a));
            WatchVantage(eye,tr.rotation*Quaternion.Euler(pitch-eyePitch,eyeYaw,0),
               zoom?33:view==1?72:46,.026f);
        }else{
            float yaw=tr.eulerAngles.y;
            if(!freePilot&&job==Station.Pilot)yaw=LerpAngle(yaw,a.pilot.aimYaw,.43f);
            var orbit=Quaternion.Euler(11-Clamp(eyePitch,-60,18)-a.pilot.pitch*.64f,yaw+eyeYaw,0);
            if(crewPosition!=null)orbit=crewPosition.Rotation*Quaternion.Euler(11,eyeYaw,0);
            var pos=a.Pos-orbit*Vector3.forward*(a.Length*1.86f*followZoom)+Vector3.up*1.38f;
            if(track&&priority!=null&&job==Station.Pilot){
                var aim=(priority.Pos-a.Pos).normalized;
                pos=a.Pos-aim*(a.Length*1.65f*followZoom)+Vector3.up*4;
            }
            pos.y=Max(a.sailing?a.Pos.y+1.45f:2.25f,pos.y);
            var target=a.Pos+Vector3.up*.96f;
            View(pos,target,zoom?34:59,-a.pilot.bank*.11f);
            cam.nearClipPlane=.24f;
        }
        if(!a.sailing)cam.transform.rotation*=Airstream.Camera(watchTime,472,inside?.59f:.3f);
    }
    void RoomView(SeaPawn a,bool machinery){
        var d=a.drive;GameObject room;
        if(machinery){
            if(engineRoom==null)engineRoom=new EngineWatch();
            room=engineRoom.root;
            engineRoom.night=Max(1-sea.day,a.Sub?.61f:0);

        }else{
            if(controlRoom==null)controlRoom=new BalaoRoom();
            room=controlRoom.root;

        }
        var tr=room.transform;
        if(tr.parent!=a.tr){
            tr.SetParent(a.tr,false);tr.localPosition=machinery?new Vector3(0,3,-6):new Vector3(0,4.5f,10);
            tr.localRotation=Quaternion.identity;
        }
        room.SetActive(true);
        if(machinery)engineRoom.Animate(watchTime,d,a.hull,a.japanese,a.fire);
        else controlRoom.Animate(watchTime,d.depth,d.depthOrder,d.heading,d.knots,d.pitch,d.battery,d.scope,a.ready,sector==1||d.depth>=19);
        cam.cullingMask=1<<(machinery?27:28);
        WatchVantage(tr.position,tr.rotation*Quaternion.Euler((machinery?7:6)-eyePitch,eyeYaw,0),Held(1)?39:69,machinery?.035f:.04f);
    }
    void TubeView(SeaPawn a){
        if(torpedoRoom==null)torpedoRoom=new TubeRoom();
        var room=torpedoRoom.root;
        var seat=room.transform;var d=a.drive;
        bool stern=tubeIndex>=6;
        if(seat.parent!=a.tr)seat.SetParent(a.tr,false);
        if(!room.activeSelf||stern!=(seat.localRotation.w<.5f)){
            sea.blur?.Reset();
            seat.localPosition=new Vector3(0,3.7f,stern?-31:32);
            seat.localRotation=Quaternion.Euler(0,stern?180:0,0);
            eyePitch=eyeYaw=0;
        }
        room.SetActive(true);
        torpedoRoom.Animate(watchTime,d,a.ready,tubeIndex,a.tubeTimes,sector==1||d.depth>=19);
        cam.cullingMask=1<<TubeRoom.Layer;
        WatchVantage(seat.position,seat.rotation*Quaternion.Euler(8-eyePitch,eyeYaw,0),Held(1)?38:68,.035f);
    }
    Vector3 BridgePoint(SeaPawn a){
        if(a.bridge)return a.bridge.localPosition;
        return new Vector3(0,a.Carrier?27:a.Sub?7:a.Length>180?22:12,a.Length*.086f);
    }
    void VesselVantage(SeaPawn a){
        var d=a.drive;var tr=a.tr;
        bool zoom=Held(1);
        if(view!=0&&job==Station.Engine){RoomView(a,true);return;}
        if(view!=0&&InBoat&&job==Station.Tubes){TubeView(a);return;}
        if(view!=0&&InBoat&&(job==Station.Dive||job==Station.Helm&&Submerged(a))){
            RoomView(a,false);return;
        }
        if(job==Station.Deck&&seaman!=null){
            var dir=tr.rotation*Quaternion.Euler((view!=0?4:11)-eyePitch,eyeYaw,0);
            var eye=tr.TransformPoint(foot+Vector3.up*(1.627f+.022f*Sin(march*10.13f)*Clamp01(Abs(walkSpeed)+Abs(sidestep))));
            if(view!=0)WatchVantage(eye,dir,zoom?27:72);
            else {
                var follow=eye-dir*Vector3.forward*(3.84f*followZoom)+tr.up*.22f;
                Vector3 local=tr.InverseTransformPoint(follow);local.y=Max(local.y,foot.y+.41f);
                View(tr.TransformPoint(local),tr.TransformPoint(foot+Vector3.up*1.02f),zoom?38:53);
            }
            return;
        }
        if(Guns&&ActiveGun!=null){
            var g=ActiveGun;
            Vector3 axis=g.Direction;
            var pivot=g.pivot;
            Quaternion sight=Quaternion.LookRotation(axis,pivot.up)*Quaternion.Euler(-eyePitch,eyeYaw,0);
            if(view==1)WatchVantage(g.Eye,sight,zoom?15:g.group==2?64:52,.062f);
            else{
                float range=Clamp(.038f*g.mm+3.1f,5.7f,22)*followZoom;
                Vector3 pos=g.Eye-sight*Vector3.forward*range+pivot.up*range*.39f;
                pos.y=Max(pos.y,g.Eye.y+.54f);
                var point=g.Eye+sight*Vector3.forward*range*.89f;
                cam.nearClipPlane=.15f;View(pos,point,zoom?26:56);
            }
            return;
        }
        if(view!=0){
            if(job==Station.Scope&&a.Sub){
                Vector3 eye=a.scope?a.scope.position:tr.TransformPoint(0,14.3f,10);
                var bearing=Quaternion.Euler(-Clamp(eyePitch,-18,29),d.heading+eyeYaw,0);
                WatchVantage(eye+bearing*Vector3.forward*.16f,bearing,zoom?9.6f:37.5f,.065f);
                return;
            }
            Vector3 point=BridgePoint(a);
            if(job==Station.Helm&&!a.Sub){
                if(wheelhouse==null)wheelhouse=new NavyBridge();
                if(!wheelhouse.root.activeSelf||wheelhouse.root.transform.parent!=tr){
                    wheelhouse.Place(tr,point,a.hull);wheelhouse.root.SetActive(true);
                }
                wheelhouse.Animate(watchTime,d.heading,d.knots,d.rudder,d.rudderOrder,d.port,d.starboard,d.portRPM,d.starboardRPM);
            }else if(job==Station.Lookout)point+=new Vector3(0,a.Sub?.9f:a.Carrier?6:3.94f,1.3f);
            var rot=tr.rotation*Quaternion.Euler(5-eyePitch,eyeYaw,0);
            var eyePosition=tr.TransformPoint(point);
            if(job==Station.Lookout&&track&&priority!=null)rot=Quaternion.LookRotation(priority.Pos-eyePosition,tr.up);
            WatchVantage(eyePosition,rot,zoom?18:68);return;
        }
        // External ship camera remains above the surface unless the selected
        // submarine has dived. Let the user orbit to the shafts underwater.
        bool down=a.Sub&&d.depth>2.8f;
        Vector3 centre=a.Pos+Vector3.up*(a.Sub?1.12f:a.Length*.037f);
        float elevation=(down?5:15.5f)-eyePitch;
        Quaternion orbit=Quaternion.Euler(Clamp(elevation,down?-24:1,80),d.heading+eyeYaw-(down?56:37),0);
        float radius=(a.Sub?.79f:1.13f)*a.Length*followZoom;
        Vector3 p=centre-orbit*Vector3.forward*radius;
        if(track&&priority!=null){
            Vector3 aim=(priority.Pos-centre).normalized;
            p=centre-aim*(radius*.79f)+Vector3.up*radius*.19f;
        }
        p.y=down?Min(-1.16f,p.y):Max(1.64f,p.y);
        View(p,centre,zoom?24:51);cam.nearClipPlane=.32f;
    }
    void WatchCamera(float dt){
        if(own==null)return;
        bool cabin=own.Alive&&view!=0;
        if(wheelhouse!=null&&(!cabin||job!=Station.Helm||InBoat))wheelhouse.root.SetActive(false);
        if(engineRoom!=null&&(!cabin||job!=Station.Engine))engineRoom.root.SetActive(false);
        if(torpedoRoom!=null&&(!cabin||job!=Station.Tubes))torpedoRoom.root.SetActive(false);
        if(controlRoom!=null&&(!cabin||!(job==Station.Dive||job==Station.Helm&&Submerged(own))))
            controlRoom.root.SetActive(false);
        if(seaman!=null)seaman.obj.SetActive(own.Alive&&view==0&&job==Station.Deck);
        cam.cullingMask=WaterView;cam.orthographic=false;cam.nearClipPlane=.045f;
        if(!own.Alive){
            var target=own.Pos;target.y=Max(0,target.y);
            float away=Max(43,own.Length*.97f);
            View(target+new Vector3(-away,away*.4f,-away*.53f),target,49);cam.nearClipPlane=.24f;
        }else if(own.Air)PlaneVantage(own);else VesselVantage(own);
        if(own.hitShake>0)cam.transform.rotation*=Quaternion.Euler(2.7f*Sin(77*watchTime)*own.hitShake,0,1.5f*Sin(41*watchTime)*own.hitShake);
        sea.underwater=InBoat&&cam.cullingMask==WaterView&&cam.transform.position.y<-.06f;
        sea.underBoat=InBoat?own.tr:null;sea.underTime=watchTime;
        sea.underSpeed=InBoat?own.drive.knots*.514444f:0;
    }
}
