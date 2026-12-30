using UnityEngine;
using static UnityEngine.Mathf;

// Single vessel, metres / seconds and degrees. No input, AI or sinking logic.
// Heading is Unity world yaw. Apply the map north offset in the UI only.
// See research/轮机与潜航.md for sources, calibration and simplifications.
public sealed class NavalDrive {
 public float port,starboard,rudderOrder,depthOrder;
 public bool scopeUp;
 public float health=1,water;
 public float depth,knots,maxKnots,heading,rudder,portRPM,starboardRPM,pitch,battery=1,scope,length,beam;
 public bool submarine;
 public Vector3 velocity;

 // Signed rates. Positive turns right, heels to starboard and goes down.
 public float yawRate,roll,depthRate,shaftLimit,wake;
 public bool singleShaft;
 public Vector4 wakeVector,wakeDims;
 public float SurfaceKnots=>spec.top;

 const float Knot=1852f/3600f;
 const float Underway=8.75f;
 readonly Transform hull;
 readonly Hull spec;
 // rate = straight run-up time scale. R and lag define a first-order
 // manoeuvring response, heel scales the transverse acceleration.
 struct Hull {
   public float L,B,top,rev,astern,rate,R,lag,steer,pivot,heel,rollPeriod,wind;
   public Hull(float L,float B,float top,float rev,float astern,float rate,
               float R,float lag,float steer,float pivot,float heel,float rollPeriod,float wind){
     this.L=L;this.B=B;this.top=top;this.rev=rev;this.astern=astern;
     this.rate=rate;this.R=R;this.lag=lag;this.steer=steer;this.pivot=pivot;
     this.heel=heel;this.rollPeriod=rollPeriod;this.wind=wind;
   }
 }
 static Hull Class(int i){
   switch(i){
     // Length, moulded beam, full knots, shaft RPM, astern fraction,
     // surge scale, turn radius, yaw lag, rudder rate, differential authority,
     // heel gain, roll period and windage.
     case 0:return new Hull(263,38.9f,27,225,.353f,93,294.4f,16.14f,2.43f,.274f,3.34f,17.2f,.85f);
     case 1:return new Hull(174.5f,15.2f,35,249,.318f,55,321,8.3f,3.32f,.459f,2.23f,12.8f,.94f);
     case 2:case 3:case 4:
        return new Hull(118.50f,10.8f,35,249,.312f,33,226,5.2f,4.21f,.657f,2.17f,9.1f,1);
     case 5:return new Hull(118.3f,10.36f,35,248,.311f,34,239,5.6f,4.13f,.636f,2.28f,9.7f,1);
     case 6:return new Hull(109.5f,10,33.3f,246,.32f,33,224,5.11f,4.11f,.649f,2.39f,10.2f,1.04f);
     case 7:return new Hull(119.15f,10.8f,35,249,.31f,34,229,5.34f,4.19f,.651f,2.16f,9.27f,1.02f);
     case 8:case 9:case 22:
        return new Hull(134.2f,11.6f,33,246,.325f,41,263,6.25f,3.8f,.614f,2.25f,10.65f,1.08f);
     case 12:case 13:case 17:case 18:case 21:
        return new Hull(188.67f,21.64f,32,228,.306f,62,357,9.6f,2.9f,.41f,2.43f,12.5f,1.63f);
     case 23:case 24:
        return new Hull(100,9.35f,28,239,.354f,31,201,4.83f,4.6f,.683f,2.16f,8.72f,1.08f);
     case 25:case 26:
        return new Hull(94.996f,8.306f,20.25f,249,.428f,27,215,5.07f,4.88f,.94f,1.64f,7.82f,.56f);
     case 27:return new Hull(78.77f,9.1f,19.5f,234,.418f,31,157,4.47f,4.6f,.765f,2.11f,7.98f,1.07f);
     case 28:return new Hull(69.5f,8.6f,17.5f,218,.414f,37,176,4.56f,4.26f,0,2.14f,7.85f,1.09f);
     case 29:return new Hull(251.4f,25.4f,32.5f,216,.302f,75,422,11.87f,2.63f,.362f,2.13f,15.37f,1.49f);
     case 30:return new Hull(260.67f,31.32f,31,207,.30f,86,464,13.76f,2.45f,.334f,2.25f,16.14f,1.53f);
     case 31:return new Hull(135.9f,17.8f,15,117,.42f,78,326,13.6f,2.27f,0,1.88f,12.93f,1.27f);
     case 32:case 33:case 34:
        return new Hull(190.2f,i==34?32.92f:29.66f,21,171,.402f,86,296,11.58f,2.52f,.317f,2.06f,15.24f,.91f);
     case 35:return new Hull(177.7f,32.89f,20.5f,144,.413f,91,302,12.85f,2.31f,.284f,2.04f,15.62f,.94f);
     default: // Essex CVs 10, 11, 14, 15 (long bow), 16, 19, 20.
        return new Hull(i==15?270.67f:265.79f,28.35f,33,222,.302f,79,402,11.09f,2.85f,.392f,2.09f,15.13f,1.58f);
   }
 }
 struct Link {
    public Transform part;
    public Quaternion rot;
    public Vector3 start;
    public Link(Transform t){part=t;rot=Quaternion.identity;start=t?t.localPosition:Vector3.zero;}
    public void Rotate(Quaternion q){if(part)part.localRotation=rot*q;}
    public void Lower(float m){if(part)part.localPosition=start-Vector3.up*m;}
 }
 readonly Link[] prop=new Link[4],blade=new Link[2],bow=new Link[2],stern=new Link[2],mast=new Link[2];
 float shaftPort,shaftStarboard,spinPort,spinStarboard;
 float sway,heave,heaveV,heelV,pitchV,ballast,spread,bowTilt,sternTilt;
 Vector3 residue;
 double batteryCarry;
 static float Blend(float lo,float hi,float x){
    float t=Clamp01((x-lo)/(hi-lo));return t*t*(3-2*t);
 }
 static float Ease(float value,float target,float dt,float tau)=>value+(target-value)*(1-Exp(-dt/tau));
 static float Thrust(float s)=>s*(.29f+.71f*Abs(s));
 static float Stroke(float s,float reverse)=>s>=0?s:s*reverse;
 public NavalDrive(Transform hull,int hullIndex,float initialKnots){
    this.hull=hull;spec=Class(hullIndex);
    submarine=hullIndex==25||hullIndex==26;
    singleShaft=hullIndex==28||hullIndex==31;
    length=spec.L;beam=spec.B;
    var rotation=hull.eulerAngles;
    heading=Repeat(rotation.y,360);
    pitch=Clamp(-DeltaAngle(0,rotation.x),-18,18);
    roll=Clamp(-DeltaAngle(0,rotation.z),-24,24);
    depth=depthOrder=submarine?Clamp(-hull.position.y,0,115):0;
    ballast=spread=depth>.05f?1:0;
    scopeUp=submarine&&depth<14.3f;
    scope=scopeUp?1:0;
    heave=Clamp(hull.position.y+depth,-1.4f,1.4f);
    float wet=submarine?Blend(.02f,6.8f,depth):0;
    maxKnots=Lerp(spec.top,Underway,wet);
    shaftLimit=Lerp(spec.rev,105,wet);
    knots=Clamp(initialKnots,-maxKnots*spec.astern,maxKnots);
    shaftPort=shaftStarboard=knots/maxKnots;
    port=starboard=knots<0?shaftPort/spec.astern:shaftPort;
    portRPM=starboardRPM=shaftPort*shaftLimit;
    float yaw=heading*Deg2Rad;
    velocity=new Vector3(Sin(yaw),0,Cos(yaw))*(knots*Knot);
    for(int j=0;j<4;j++)prop[j]=new Link(hull.Find("NavyScrew"+(j+1)));
    for(int j=0;j<2;j++){
       blade[j]=new Link(hull.Find(j==0?"NavyRudder":"NavyRudder2"));
       if(!submarine)continue;
       bow[j]=new Link(hull.Find("NavyBowPlane"+(j+1)));
       stern[j]=new Link(hull.Find("NavySternPlane"+(j+1)));
       mast[j]=new Link(hull.Find(j==0?"NavyPeriscope":"NavyPeriscope2"));
       // Both rigs reference the fully extended tube centre. Restoring it here
       // also makes reacquiring a previously controlled boat idempotent.
       if(mast[j].part)mast[j].start.y=9.736f;
    }
    Animate();
 }





 // Four ERA5 partitions. A two-component response per band avoids a single
 // repeated oscillation. Spatial filtering accounts for the waterplane span.
 void Band(Vector4 w,Vector3 point,float time,float phase,float sn,float cs,ref Vector3 sea){
    if(w.z<=.0001f||w.w<=.00001f)return;
    float k=w.w, omega=Sqrt(9.80665f*k);
    float a=cs*w.y+sn*w.x,b=cs*w.x-sn*w.y;
    float u=k*(w.x*point.x+w.y*point.z);
    float p=u-omega*time+phase;
    float q=1.38f*u-1.174734f*omega*time+phase*1.8f;
    float l=k*a*length*.212f,r=k*b*beam*.298f;
    float f=1/Sqrt(1+l*l+r*r);
    float y=w.z*(.308f*Sin(p)+.159f*Sin(q));
    float rise=k*w.z*(.308f*Cos(p)+.218f*Cos(q))*Rad2Deg;
    sea.x+=y*f;
    sea.y+=rise*a*f*.78f;
    sea.z-=rise*b*f*.87f;
 }
 static void Spring(ref float position,ref float rate,float target,float period,float damping,float dt){
    float k=6.2831853f/period;
    rate+=(k*k*(target-position)-2*damping*k*rate)*dt;
    position+=dt*rate;
 }
 // Positive down. The ballast state is independent of the diving planes:
 // a stopped boat can blow, while an underway boat has additional lift.
 float Dive(float dt,float speed,float capability,float flood){
    float goal=Clamp(depthOrder,0,115);
    bool diving=goal>.05f;
    float error=goal-depth-depthRate*2.35f;
    float effort=Clamp(error*.18f,-1,1);
    float hydraulic=.28f+.72f*capability;
    ballast=MoveTowards(ballast,diving?1:0,dt*hydraulic/(diving?13.8f:16.3f));
    spread=MoveTowards(spread,diving||depth>.84f?1:0,dt*hydraulic/5.32f);
    scope=MoveTowards(Clamp01(scope),scopeUp?1:0,dt*hydraulic/7.4f);
    float tanks=Blend(.108f,.84f,ballast);
    float flow=Clamp(speed/3.2f,-1,1);
    float angle=-effort*flow*spread*hydraulic*(effort>0?tanks:1)*9.6f;
    angle*=diving?1:Blend(.4f,4.5f,depth);
    bowTilt=Ease(bowTilt,Clamp(-angle*1.38f+.42f*pitch,-18,18),dt,1.34f);
    sternTilt=Ease(sternTilt,Clamp(angle*1.46f-.39f*pitch,-22,22),dt,1.26f);
    float ballastRate=(effort<0?.416f:.325f)*effort*(effort>0?tanks:1);
    float sink=-(speed*Sin(pitch*Deg2Rad))*spread;
    float vertical=(ballastRate*hydraulic+sink)+flood*flood*.18f;
    if(!diving){
       vertical-=Blend(0,1.42f,depth)*(.29f+.22f*(1-tanks));
       if(depth<.48f)vertical=Min(vertical,-.062f*hydraulic);
    }
    depthRate=Ease(depthRate,Clamp(vertical,-1.46f,1.22f),dt,1.83f);
    depth=Clamp(depth+depthRate*dt,0,115);
    if(depth<=0&&depthRate<0||depth>=115&&depthRate>0)depthRate=0;
    if(!diving&&depth<.006f){depth=0;depthRate=0;}
    return angle;
 }
 void Step(float dt,float time,SeaState sea){
    float damage=1-Clamp01(health),flood=Clamp01(water);
    float drive=Sqrt(1-damage)*(1-.62f*flood);
    float speed=knots*Knot;
    float angle=submarine?Dive(dt,speed,drive,flood):0;
    float wet=submarine?Blend(.02f,6.8f,depth):0;
    float exposed=submarine?Exp(-depth*.341f):1;
    float level=submarine?Max(wet,.79f*Blend(.02f,1,ballast)):0;
    maxKnots=Lerp(spec.top,Underway,level);
    shaftLimit=Lerp(spec.rev,105,level);
    float reverse=spec.astern;
    float a=Clamp(port,-1,1),b=Clamp(starboard,-1,1);
    if(singleShaft)a=b=.5f*(a+b);
    if(submarine){
       // Cubic propulsion demand plus hotel load. The full charge gives 48 h
       // at 2 kn in the reference condition. No invisible battery time warp.
       float watts=.5f*(Pow(Abs(shaftPort),3)+Pow(Abs(shaftStarboard),3));
       bool electric=depth>.32f||ballast>.14f;
       float perHour=electric?-(.009f+.99088f*watts):drive*Lerp(.285f,.064f,Clamp01(watts));
       double ah=battery+batteryCarry+perHour*(double)dt/3600;
       battery=Clamp01((float)ah);
       batteryCarry=ah>0&&ah<1?ah-battery:0;
       if(electric)drive*=Sqrt(Clamp01(battery/.035f));
    }
    float spool=Lerp(spec.rate*.104f,1.76f,level)*(1+damage*.83f);
    shaftPort=Ease(shaftPort,Stroke(a,reverse)*drive,dt,spool);
    shaftStarboard=Ease(shaftStarboard,Stroke(b,reverse)*drive,dt,spool);
    portRPM=shaftPort*shaftLimit;
    starboardRPM=shaftStarboard*shaftLimit;
    spinPort=Repeat(spinPort+portRPM*dt*6,360);
    spinStarboard=Repeat(spinStarboard-starboardRPM*dt*6,360);
    float steering=spec.steer*(1-.66f*damage)*(1-.42f*flood);
    rudder=MoveTowards(rudder,Clamp(rudderOrder,-35,35),dt*steering);
    float nominal=maxKnots*Knot;
    float x=speed/nominal;
    float normal=Clamp01(Abs(x));
    float swing=Sin(rudder*Deg2Rad)/.57357644f;
    float load=1+.77f*flood+.123f*damage;
    float headingRad=heading*Deg2Rad;
    float sn=Sin(headingRad),cs=Cos(headingRad);
    var f=new Vector3(sn,0,cs);var side=new Vector3(cs,0,-sn);
    float waves=Max(0,sea.significant)*exposed;
    float headwind=Max(0,-Vector3.Dot(sea.wind,f)*Sign(speed));
    load+=.024f*waves*(1+headwind*.036f)*Clamp(119/length,.53f,1.48f);
    load+=swing*swing*(.131f+.224f*normal*normal)
         +Min(.235f,.115f*Abs(yawRate)*Deg2Rad*spec.R/Max(2,nominal));
    float rpm=.5f*(Thrust(shaftPort)+Thrust(shaftStarboard));
    float opposed=.5f*(Max(0,-Sign(speed)*shaftPort)+Max(0,-Sign(speed)*shaftStarboard));
    float force=rpm-load*Thrust(x)-x*opposed*1.96f;
    float tau=Lerp(spec.rate,18.5f,level)*(1+.16f*flood);
    speed+=force*nominal/tau*dt;
    if(Abs(speed)<.0012f&&Abs(rpm)<.0002f)speed=0;
    knots=speed/Knot;

    // The rudder reverses with inflow. With the screws opposed, the bow swings
    // towards the slower shaft even when the ship has little headway.
    float diff=(shaftPort-shaftStarboard)*spec.pivot/(1+1.41f*normal);
    float yawTarget=Rad2Deg*(speed/spec.R)*swing*(1-.38f*flood)*(1-.23f*damage)+diff;
    float lag=spec.lag*(1+.5f*(1-normal)+.58f*flood);
    yawRate=Ease(yawRate,yawTarget,dt,lag);
    heading=Repeat(heading+yawRate*dt,360);
    float leeway=Vector3.Dot(sea.wind,side)*exposed*spec.wind*.021f;
    float slip=-yawRate*Deg2Rad*length*.096f*Clamp(speed/1.8f,-1,1);
    sway=Ease(sway,slip+leeway,dt,Max(1.2f,lag*.41f));
    headingRad=heading*Deg2Rad;
    sn=Sin(headingRad);cs=Cos(headingRad);
    var swell=Vector3.zero;
    var pos=hull.position;
    if(exposed>.002f){
       Band(sea.a,pos,time,.811f,sn,cs,ref swell);
       Band(sea.b,pos,time,2.395f,sn,cs,ref swell);
       Band(sea.c,pos,time,4.827f,sn,cs,ref swell);
       Band(sea.local,pos,time,.159f,sn,cs,ref swell);
       if(sea.a.z+sea.b.z+sea.c.z+sea.local.z<=0&&waves>.001f){
          float period=Max(3.4f,sea.peak);
          Band(new Vector4(.8f,.6f,sea.significant,4.0243f/(period*period)),pos,time,.84f,sn,cs,ref swell);
       }
    }
    float speedRise=(submarine?.19f:.26f)*normal*normal;
    float trim=angle+exposed*(swell.y+speedRise)-(submarine?0:.51f*flood);
    float settling=submarine?0:-flood*Min(2.41f,beam*.094f);
    float heel=-yawRate*speed/9.80665f*spec.heel*(1+flood*.24f);
    float turnIn=swing*normal*normal*(1-Clamp01(Abs(yawRate)*spec.R*Deg2Rad/Max(.1f,Abs(speed))));
    float bank=Clamp(heel+turnIn*1.37f+exposed*swell.z,-22,22);
    Spring(ref pitch,ref pitchV,trim,submarine?4.3f:spec.rollPeriod*.453f,.791f,dt);
    Spring(ref roll,ref heelV,bank,spec.rollPeriod,.41f+.33f*wet,dt);
    Spring(ref heave,ref heaveV,swell.x*exposed+settling,2.7f+.009f*length,.733f,dt);
    float advance=speed*Cos(pitch*Deg2Rad);
    velocity=new Vector3(sn*advance+cs*sway,heaveV-depthRate,cs*advance-sn*sway);
    var delta=velocity*dt+residue;
    var next=pos+delta;
    residue=delta-(next-pos);residue.y=0;
    next.y=heave-depth;
    hull.position=next;
 }


 void Animate(){
    Quaternion rudderRotation=Quaternion.AngleAxis(-rudder,Vector3.up);
    for(int i=0;i<2;i++){
       blade[i].Rotate(rudderRotation);
       if(!submarine)continue;
       mast[i].Lower((1-scope)*(i==0?4.74f:2.01f));
       var deploy=Quaternion.AngleAxis((i==0?90:-90)*spread,Vector3.forward);
       bow[i].Rotate(Quaternion.AngleAxis(bowTilt*spread,Vector3.right)*deploy);
       stern[i].Rotate(Quaternion.AngleAxis(sternTilt,Vector3.right));
    }
    for(int i=0;i<4;i++){
        if(!prop[i].part)continue;
        float phase=prop[i].start.x<0?spinPort:spinStarboard;
        prop[i].Rotate(Quaternion.AngleAxis(phase,Vector3.forward));
    }
    // Supply the same layout as Ocean.Place, without taking a fleet wake
    // slot or overriding another ship's global shader data in this component.
    float levers=.5f*(Abs(shaftPort)+Abs(shaftStarboard));
    wake=Clamp01(.84f*Abs(knots)*Knot/11+.317f*levers);
    if(submarine)wake*=1-Blend(.24f,4.12f,depth);
    var p=hull.position;
    float direction=knots<-.13f?-1:1;
    wakeVector=new Vector4(p.x,p.z,direction*Sin(heading*Deg2Rad),direction*Cos(heading*Deg2Rad));
    wakeDims=new Vector4(length*.5f,beam*.5f,wake,0);
 }
 public void Tick(float dt,float time,SeaState sea){
    if(!hull||dt<0||float.IsNaN(dt)||float.IsInfinity(dt))return;
    if(dt>0){
       int substeps=Max(1,CeilToInt(dt*20));
       float step=dt/substeps;
       for(int i=0;i<substeps;i++)Step(step,time-(substeps-i-1)*step,sea);
    }
    hull.rotation=Quaternion.Euler(-pitch,heading,-roll);
    Animate();
 }
}

