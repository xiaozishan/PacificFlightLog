using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// One instance per scene hull. All local axes are the axes imported by Hangar:
// +Z is the bore, +Y is up, and positive training angles turn to starboard.
// No target selection, lead calculation, hit detection or effects live here.
public sealed class GunBattery
{
    public readonly Mount[] mounts;
    public GunBattery(Transform hull,int hullIndex)
    {
        if(!hull)throw new ArgumentNullException(nameof(hull));
        var all=new List<Mount>(32);
        foreach(Transform p in hull.GetComponentsInChildren<Transform>(true))
        {
            string name=p.name;
            if(!name.StartsWith("Navy_",StringComparison.Ordinal))continue;
            int split=name.IndexOf('_',5);
            if(split<6||!int.TryParse(name.Substring(5,split-5),out int mm))continue;
            int.TryParse(name.Substring(split+1),out int number);
            var el=p.Find("Elevation");
            if(!el)continue;
            var recoil=el.Find("Recoil");
            if(!recoil)continue;
            var tips=new List<Transform>(4);
            for(int i=1;i<=8;i++){
                var tip=recoil.Find("Muzzle"+i);
                if(!tip)break;
                tips.Add(tip);
            }
            if(tips.Count==0)continue;
            all.Add(new Mount(hull,hullIndex,p,el,recoil,tips.ToArray(),mm,number));
        }
        all.Sort((a,b)=>{
            int g=a.group.CompareTo(b.group);
            if(g!=0)return g;
            int c=b.mm.CompareTo(a.mm);
            return c!=0?c:a.number.CompareTo(b.number);
        });
        mounts=all.ToArray();
    }

    public void Tick(float dt)
    {
        if(!(dt>0)||float.IsInfinity(dt))return;
        for(int i=0;i<mounts.Length;i++)mounts[i].UpdateMount(dt);
    }

    public sealed class Mount
    {
        public readonly Transform pivot,elevation;
        public readonly Transform[] muzzles;
        public readonly int mm,number;
        public int group {get; private set;}
        public float reload {get; private set;}
        public float speed {get; private set;}
        public float range {get; private set;}
        public float remaining {get; private set;}
        public bool masked {get; private set;}
        public float error {get; private set;}
        // Unwrapped local bearing limits. Example: 45..315 denotes an aft mount.
        public float yaw {get; private set;}
        public float pitch {get; private set;}
        public float yawMin {get; private set;}
        public float yawMax {get; private set;}
        public float pitchMin {get; private set;}
        public float pitchMax {get; private set;}
        public Vector3 Eye => pivot.TransformPoint(eye);
        public Vector3 Direction => elevation.forward;
        readonly int hullId;
        readonly Transform slide;
        readonly Vector3 home,station;
        Vector3 eye,wish;
        float reference,goalYaw,goalPitch,trainRate,liftRate,trainSpeed,liftSpeed;
        float throwLength,cycleAge=9999,impulse,recovery,overrun;
        int rounds,clip;
        float change;
        bool moving;
        static float Ease(float a,float b,float v){
            float f=Clamp01((v-a)/(b-a));return f*f*(3-2*f);
        }
        internal Mount(Transform hull,int hullIndex,Transform p,Transform el,Transform recoil,Transform[] tips,int caliber,int key)
        {
            pivot=p;elevation=el;slide=recoil;muzzles=tips;mm=caliber;number=key;hullId=hullIndex;
            home=recoil.localPosition;
            station=hull.InverseTransformPoint(p.position);
            Vector3 facing=p.localRotation*Vector3.forward;
            float rest=Atan2(facing.x,facing.z)*Rad2Deg;
            pitch=Asin(Clamp((el.localRotation*Vector3.forward).y,-1,1))*Rad2Deg;
            Configure(rest);
            yaw=Clamp(reference+DeltaAngle(reference,rest),yawMin,yawMax);
            pitch=Clamp(pitch,Minimum(yaw),pitchMax);
            goalYaw=yaw;goalPitch=pitch;
            wish=Quaternion.Euler(-pitch,yaw,0)*Vector3.forward;
            SetPose();
            // The third US turret carries a rotatable spotter-plane rail. Park
            // it athwartships so the inner barrels can elevate below the rail.
            Transform cat=pivot.Find("Catapult");
            if(cat)cat.localRotation=Quaternion.Euler(0,90,0);
        }
        void Spec(int kind,float period,float velocity,float limit,float train,float lift,float down,float up,float stroke)
        {
            group=kind;reload=period;speed=velocity;range=limit;
            trainRate=train;liftRate=lift;pitchMin=down;pitchMax=up;throwLength=stroke;
            impulse=Min(reload*.26f,.032f+.097f*Clamp01(mm/460f));
            recovery=Min(reload*.68f,.065f+.64f*Clamp01(mm/460f));
        }
        void Arc(float centre,float half)
        {
            reference=centre;yawMin=centre-half;yawMax=centre+half;
        }
        void Configure(float rest)
        {
            int h=hullId;
            bool cvl=h==12||h==13||h==17||h==18||h==21;
            bool essex=h>=10&&h<=21&&!cvl;
            bool sub=h==25||h==26;
            bool bb=h>=32&&h<=35;
            bool upper=number>=7&&number<=10||number>=17&&number<=20;
            int side=station.x<0?-1:1;
            float axis=Abs(rest)<90?0:180;
            float trunnion=elevation.localPosition.y;
            // Gameplay cadence and useful engagement envelopes are deliberate
            // approximations. Historical references and limits are in research.
            switch(mm)
            {
            case 460:
                Spec(0,32,780,42000,2,8,-5,45,1.43f);
                Arc(axis,number==1?136:number==2?139:133);
                eye=new Vector3(.8f,5.31f,2.67f);break;
            case 406:
                Spec(0,40,792,31000,2,8,-4,30,1.117f);
                Arc(axis,number==1?122:number==2?131:number==3?117:125);
                eye=new Vector3(.68f,4.93f,2.86f);break;
            case 356:
                Spec(0,h==35?36:34.3f,h==35?792:853,h==35?31000:33000,2,4,-5,30,1.02f);
                Arc(axis,number==1?120:number==2?129:number==3?115:124);
                eye=new Vector3(.65f,4.93f,2.86f);break;
            case 200:
                Spec(0,15,870,21000,4,5,-3,21,.71f);
                Arc(side*104,29);eye=new Vector3(.67f,1.55f,2.26f);break;
            case 155:
                Spec(1,12,925,25500,5.5f,10,-7,55,.62f);
                Arc(axis,number==1?126:108);
                eye=new Vector3(.54f,3.23f,1.65f);break;
            case 152:
                Spec(0,10,855,21000,6,10,-5,55,.56f);
                Arc(axis,128);eye=new Vector3(.57f,3.86f,2.21f);break;
            case 127:
                if(h==0){
                    Spec(2,5,725,14800,7,12,-7,85,.45f);Arc(side*90,64);
                }else if(bb){
                    if(upper){Spec(2,3.85f,657,13000,17,18,-8,82,.41f);Arc(side*90,69);}
                    else{Spec(1,7.5f,960,16500,7,9,-5,16,.38f);Arc(rest,31);}
                }else if(essex||h==29){
                    Spec(0,4,792,15900,20,15,-7,82,.38f);
                    if(essex&&muzzles.Length==2)Arc(axis==0?8:172,121);
                    else Arc(side*(station.z>0?78:102),65);
                }else if(sub){
                    Spec(0,5.5f,657,11500,10,11,-4,38,.34f);Arc(axis,118);
                }else if(h==23||h==24){
                    Spec(0,5.4f,725,14500,7,12,-6,82,.45f);Arc(axis,128);
                }else{
                    Spec(0,8,915,18000,6,12,-5,h==7?75:55,.50f);
                    Arc(axis,number==3?113:128);
                }
                eye=new Vector3(.62f,trunnion+(bb?(upper?.78f:1.81f):sub?.99f:1.99f),
                    bb&&!upper?2.2f:elevation.localPosition.z-.6f);
                break;
            case 120:
                if(h==30){Spec(1,6.5f,825,14200,7,9,-5,72,.42f);Arc(side*90,60);}
                else{Spec(0,8,825,14300,7,9,-5,72,.45f);Arc(axis,121);}
                eye=new Vector3(.53f,trunnion+(h==30?.93f:1.91f),elevation.localPosition.z-.64f);break;
            case 100:
                Spec(0,3.7f,1000,18000,13,16,-8,88,.42f);Arc(axis,number>2?115:128);
                eye=new Vector3(.49f,trunnion+2.13f,1.84f);break;
            case 76:
                if(h==1){Spec(1,2.4f,910,12100,16,21,-5,85,.29f);Arc(side*90,67);}
                else{Spec(0,4.4f,685,9600,10,12,-5,70,.26f);Arc(axis,118);}
                eye=new Vector3(.42f,trunnion+.97f,elevation.localPosition.z-.46f);break;
            case 40:
                Spec(cvl?0:1,.5f,881,5400,24,24,-5,86,.18f);
                SmallArc(axis,side,rest);eye=new Vector3(.17f,trunnion+.87f,-.59f);break;
            case 28:
                Spec(1,.4f,823,3900,30,24,-5,85,.14f);
                SmallArc(axis,side,rest);eye=new Vector3(.16f,trunnion+.79f,-.49f);break;
            case 25:
                Spec(2,.255f,900,3200,18,15,-5,83,.095f);clip=15;change=2.1f;
                SmallArc(axis,side,rest);eye=new Vector3(.16f,trunnion+.83f,-.38f);break;
            default:
                Spec(2,.135f,844,2300,57,48,-7,85,.073f);clip=60;change=3.3f;
                SmallArc(axis,side,rest);eye=new Vector3(.19f,trunnion+.75f,-.43f);break;
            }
        }
        void SmallArc(float axis,int side,float rest)
        {
            if(hullId==0&&pivot.parent.name.StartsWith("Navy_",StringComparison.Ordinal)){
                Arc((pivot.localPosition.x<0?-1:1)*57,91);return;
            }
            if(Abs(station.x)<1.25f){Arc(axis,104);return;}
            if(Abs(station.z)>75&&Abs(Sin(rest*Deg2Rad))<.53f){
                Arc(axis==0?side*32:180-side*32,83);return;
            }
            Arc(side*90,78);
        }

        // Relative bearings stay on a single unwrapped interval. A mount at
        // the port stop cannot take a shortcut through the ship to starboard.
        public void Aim(Vector3 worldDir)
        {
            if(!pivot||worldDir.sqrMagnitude<.0000001f)return;
            wish=pivot.parent.InverseTransformDirection(worldDir).normalized;
            float flat=Sqrt(wish.x*wish.x+wish.z*wish.z);
            float bearing=flat<.0001f?yaw:reference+DeltaAngle(reference,Atan2(wish.x,wish.z)*Rad2Deg);
            if(Abs(bearing-reference)>178&&Abs(goalYaw-reference)>45)
                bearing=reference+Sign(goalYaw-reference)*Abs(bearing-reference);
            float up=Atan2(wish.y,flat)*Rad2Deg;
            goalYaw=Clamp(bearing,yawMin,yawMax);
            goalPitch=Clamp(up,Minimum(goalYaw),pitchMax);
            masked=Abs(goalYaw-bearing)>.05f||Abs(up-goalPitch)>.05f;
            moving=Abs(goalYaw-yaw)>.0001f||Abs(goalPitch-pitch)>.0001f;
            UpdateError();
        }
        public bool Fire(Action<Vector3,Vector3,int,float> shot)
        {
            if(shot==null||remaining>0||!pivot||!pivot.gameObject.activeInHierarchy)return false;
            // Fire the actual bores. A clipped pointer can still order a
            // salvo against the stop. AI decides whether to wait for a lead.
            float wait=reload;
            if(clip>0&&++rounds>=clip){rounds=0;wait+=change;}
            remaining=Max(reload*.15f,wait-overrun);
            overrun=0;cycleAge=0;slide.localPosition=home;
            for(int i=0;i<muzzles.Length;i++){
                Transform tip=muzzles[i];
                shot(tip.position,tip.forward,mm,speed);
            }
            return true;
        }
        static float Drive(float position,float target,float rate,float accel,ref float velocity,float dt)
        {
            float d=target-position;
            float desired=Sign(d)*Min(rate,Sqrt(Max(0,2*accel*Abs(d))));
            velocity=MoveTowards(velocity,desired,accel*dt);
            float step=velocity*dt;
            if(Abs(d)<.0001f||(step*d>0&&Abs(step)>=Abs(d))){velocity=0;return target;}
            return position+step;
        }
        void SetPose()
        {
            pivot.localRotation=Quaternion.Euler(0,yaw,0);
            elevation.localRotation=Quaternion.Euler(-pitch,0,0);
        }
        void UpdateError()
        {
            Vector3 actual=Quaternion.Euler(-pitch,yaw,0)*Vector3.forward;
            error=Vector3.Angle(actual,wish);
        }
        internal void UpdateMount(float dt)
        {
            if(!pivot)return;
            if(remaining>0){
                remaining-=dt;
                if(remaining<0){overrun=Min(-remaining,.75f*reload);remaining=0;}
            }else overrun=0;
            if(cycleAge<impulse+recovery){
                cycleAge+=dt;
                float q=cycleAge<impulse?1-Pow(1-cycleAge/impulse,2):1-Ease(impulse,impulse+recovery,cycleAge);
                slide.localPosition=home+Vector3.back*(q*throwLength);
            }
            if(!moving)return;
            float x=Min(dt,180);
            float trainAccel=trainRate*(mm>=300?2.6f:mm>=100?4.4f:8);
            float pitchAccel=liftRate*(mm>=300?3.8f:mm>=100?5.5f:9);
            while(x>0&&moving){
                float step=Min(x,.04f);
                float proposed=Clamp(Drive(yaw,goalYaw,trainRate,trainAccel,ref trainSpeed,step),yawMin,yawMax);
                float floor=Minimum(proposed);
                float ahead=MoveTowards(proposed,goalYaw,trainRate*.36f);
                float aim=Max(goalPitch,Max(floor,Minimum(ahead)));
                float next=Drive(pitch,aim,liftRate,pitchAccel,ref liftSpeed,step);
                if(next+.001f>=floor)yaw=proposed;
                else trainSpeed=0;
                pitch=Clamp(next,Minimum(yaw),pitchMax);
                moving=Abs(goalYaw-yaw)>.0001f||Abs(goalPitch-pitch)>.0001f;
                if(!moving){trainSpeed=liftSpeed=0;}
                x-=step;
            }
            SetPose();UpdateError();
        }


        // Conservative swept envelopes, in the fixed local reference of the
        // mount. The shoulders let the barrel rise before the edge of a roof.
        static float Ridge(float bearing,float centre,float half,float height,float free)
        {
            float deviation=Abs(DeltaAngle(centre,bearing));
            return Lerp(height,free,Ease(half,half+8,deviation));
        }
        public float Minimum(float bearing)
        {
            float free=pitchMin,side=station.x<0?-1:1;
            float away=Abs(DeltaAngle(reference,bearing));
            float outAngle=side*bearing;
            if(mm==460){
                if(number==1)return Max(Ridge(bearing,0,12,1.7f,free),Lerp(free,7,Ease(118,136,away)));
                if(number==2)return Ridge(bearing,0,31,4.4f,free);
                return Max(Ridge(bearing,180,77,3.7f,free),Lerp(free,4.5f,Ease(115,133,away)));
            }
            if(mm==155){
                if(number==1)return Max(Ridge(bearing,0,37,18,free),Ridge(bearing,0,49,8,free));
                return Ridge(bearing,180,37,16,free);
            }
            if(mm>=350){
                if(number==3)return Ridge(bearing,180,12,5.1f,free);
                if(number==4)return Max(Ridge(bearing,180,10,13,free),Ridge(bearing,180,78,1.8f,free));
                return Ridge(bearing,0,number==2?33:14,number==2?1.2f:.65f,free);
            }
            if(mm==200)return Max(free,-2);
            if(mm==127&&hullId==0){
                int numberOnSide=(number-1)%6;
                // Outboard directors stand above the rear pair of platforms.
                if(numberOnSide==5)return Max(Ridge(outAngle,54,37,52,free),Ridge(outAngle,146,11,2,free));
                if(numberOnSide==3)return Ridge(outAngle,22,10,48,free);
                if(numberOnSide==4)return Ridge(outAngle,163,14,36,free);
                return Lerp(-3,8,Ease(49,65,away));
            }
            if(mm==127&&hullId>=32)return group==1?-2.4f:Lerp(free,1,Ease(54,69,away));
            if(mm==127&&hullId>=10&&hullId<=21){
                if(muzzles.Length==2)return Ridge(bearing,number<=2?0:180,32,2.4f,free);
                return Lerp(-3,4,Ease(43,65,away));
            }
            if(mm==127&&hullId==29)return Lerp(-2,5,Ease(39,65,away));
            if(hullId==30&&mm==120)return Lerp(-3,6,Ease(47,60,away));
            if(mm==76&&hullId==1)return Lerp(-4,9,Ease(55,67,away));
            if(mm>=76){
                float low=station.z>0?1.9f:.35f;
                if(number>=3)low=2.6f;
                return Max(Ridge(bearing,reference,number>=3?32:19,low,free),
                           Lerp(free,4.4f,Ease(100,129,away)));
            }
            if(Abs(station.x)<1.25f)
                return Max(Ridge(bearing,reference,21,8,free),Lerp(-2,10,Ease(83,104,away)));
            return Lerp(-3,6,Ease(51,78,away));
        }
    }
}

