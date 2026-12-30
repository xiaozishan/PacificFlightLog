using UnityEngine;
using static UnityEngine.Mathf;

// Air-relative point-mass equations. The instructor requests lift and bank,
// subject to dynamic pressure, lift limit, elevator lag and induced drag.
public class Flight {
 public Vector3 pos,vel;
 public float yaw,pitch,bank,aimYaw,aimPitch,ias,rpm,map,heat,fuel,yawRate,load,throttle,speed,hp,lift,aileron,elevator,rudder;
 public bool stall,flaps,brake;public int type;public float aoa,clNow,gearDrag,induced,rollInertia;
 public int historic;
 bool twin=>historic==1||historic==2;
 public float span=>twin?20.59f:historic==3?15.52f:type==1?15.16f:type==2?16.51f:type==3?13.06f:12.5f;
 public int rounds=2350,rockets=8,bomb=1;
 public Quaternion attitude=>Quaternion.Euler(-pitch,yaw,-bank);
 public Vector3 forward=>attitude*Vector3.forward;
 public Flight(){
    pos=new Vector3(-3060,515,-541);yaw=aimYaw=76.2f;pitch=aimPitch=-9.35f;bank=0;
    speed=ias=132;throttle=.82f;rpm=2480;map=44;heat=191;fuel=.73f;hp=1;load=1;
    vel=forward*speed;
 }
 public void Step(float dt,float da,float de,float dr,bool wep,Vector3 wind,float t){
    float alt=Max(0,pos.y),dens=Exp(-alt/9500);
    float boost=wep&&heat<259?1.12f:throttle;
    if(hp<.45f)boost*=.48f+hp;
    rpm=Lerp(rpm,LerpUnclamped(800,2700,boost),1-Exp(-2.83f*dt));
    map=Lerp(map,11+boost*43+Max(0,boost-1)*40,1-Exp(-4.5f*dt));
    heat=Lerp(heat,116+100*boost+Max(0,boost-1)*525-7*speed/133,1-Exp(-.029f*dt));fuel=Max(0,fuel-dt*(.000032f+.000117f*boost));
    float m=(type==1?5380:type==2?5770:type==3?4700:4770)+fuel*673+rocketMass+(type==2?1000:type==1?454:227)*bomb+rounds*.042f;
    float area=type==1?39.2f:type==2?45.5f:type==3?31.03f:29.17f;
    if(twin){area=56.67f;m=9510+1420*fuel+227*bomb;}
    if(historic==3){area=37.7f;m=2790+455*fuel+800*bomb;}
    float qS=.5f*1.225f*dens*speed*speed*area;
    float clMax=(flaps?1.91f:1.45f)*(1-.18f*(1-hp));
    float maxG=Min(type==2?4.3f:type==1?6.4f:8.1f,qS*clMax/(m*9.81f));
    if(twin)maxG=Min(maxG,3.7f);
    float dy=DeltaAngle(yaw,aimYaw),dp=aimPitch-pitch;
    float gSide=Clamp(dy*.135f,-5.5f,5.5f);
    float gUp=Clamp(dp*.215f,-2.9f,6.9f)+Cos(pitch*Deg2Rad);
    float bankTarget=Clamp(Atan2(gSide,Max(.38f,gUp))*Rad2Deg,-78,78);
    float rollRate=Clamp(DeltaAngle(bank,bankTarget)*3.6f,-102,102);
    if(Abs(da)>.01f)rollRate=da*123;
    rollRate*=Clamp(ias/95,.24f,1)*Clamp(1.5f-Abs(speed-118)*.007f,.55f,1);
    float efficiency=Clamp01(hp+.29f);
    aileron=Lerp(aileron,rollRate/110,1-Exp(-7*dt));
    rollInertia=Lerp(rollInertia,aileron*110*efficiency*Pow(12.5f/span,2),1-Exp(-6*dt));
    float buffet=(stall?18:2.45f+Abs(wind.y)*2.1f)*Airstream.Gust(t,35+historic*3+type);
    bank=DeltaAngle(0,bank+(rollInertia+buffet*12.5f/span)*dt);
    float phi=bank*Deg2Rad;
    float desired=gUp*Cos(phi)+gSide*Sin(phi);
    if(Abs(de)>.1f)desired=de>0?7.6f:-3.1f;
    float want=Clamp(desired,-Min(3,maxG*.68f),maxG);
    float alpha=Atan2(wind.y,speed)*Rad2Deg;
    float cmdCl=want*m*9.81f/Max(3000,qS);
    float trim=flaps?.39f:.18f;
    float dial=(cmdCl-trim)/.091f;
    if(de>.2f&&desired>maxG)dial+=Min(11,(desired-maxG)*2);
    aoa=Lerp(aoa,dial+alpha,1-Exp(-5.5f*dt));
    float critical=(clMax-trim)/.091f;
    clNow=Clamp(trim+.091f*aoa,-clMax*.68f,clMax)*Exp(-.076f*Max(0,aoa-critical));
    load=Clamp(clNow*qS/(m*9.81f),-4,9.5f);
    stall=aoa>critical+1.2f||qS*clMax/(m*9.81f)<.96f;
    if(stall){load=Min(load,.63f*maxG);bank+=dt*9*Sin(t*2.23f);aimPitch=Min(aimPitch,-12);}
    rudder=Lerp(rudder,dr,1-Exp(-7*dt));elevator=Clamp((load-1)/5,-1,1);
    yawRate=Rad2Deg*9.81f*(load*Sin(phi)+Clamp(dy*.027f,-.24f,.24f)+rudder*.72f)/(Max(35,speed)*Max(.32f,Cos(pitch*Deg2Rad)));
    yaw=Repeat(yaw+dt*yawRate,360);
    pitch=Clamp(pitch+dt*(Rad2Deg*9.81f*(load*Cos(phi)-Cos(pitch*Deg2Rad))/Max(30,speed)+alpha*.18f),-85,85);
    float parasite=(type==2?.031f:type==1?.0275f:.0206f)+gearDrag*.024f+rockets*.00044f+bomb*.0019f+(flaps?.046f:0)+(1-hp)*.014f+(stall?.083f:0)+(brake?.082f:0);
    float ground=Clamp01((pos.y-1.5f)/span*2);
    induced=clNow*clNow/(PI*.827f*span*span/area)*(.51f+.49f*ground);
    float drag=qS*(parasite+induced+.004f*rudder*rudder+.024f*Pow(Clamp01((ias-180)/55),2));
    float power=fuel>0?(type==1?1.42e6f:type==2?1.416e6f:1.50e6f)*boost*Min(1,dens*1.47f)*.807f:0;
    if(twin||historic==3)power=fuel>0?(twin?2.54e6f:.745e6f)*boost*Min(1,dens*1.47f)*.807f:0;
    float thrust=Min(twin?40900:21200,power/Max(50,speed));
    speed=Clamp(speed+dt*((thrust-drag)/m-9.81f*Sin(pitch*Deg2Rad)),23,257);
    ias=speed*Sqrt(dens);
    vel=forward*speed+wind;
    pos+=vel*dt;
    if(ias>220||heat>264)hp-=dt*.025f;
    if(flaps&&ias>118)flaps=false;
 }
 public float rocketMass=>rockets*61;
 public Vector3 BombPoint(){
    float tm=(vel.y+Sqrt(vel.y*vel.y+19.62f*Max(0,pos.y-7)))/9.81f;
    return pos+vel*tm-Vector3.up*(4.905f*tm*tm);
 }
}
public class Vessel {
 public string id,name;
 public float length,width,speed,hp=1,suppress,damage,heading,heel;
 public GameObject obj;public Transform t;public int index;public Vector3 lastVel,initial;
 public bool live=>obj.activeSelf&&t.position.y>-4;
 static string[] ids={"yamato","yahagi","isokaze","hamakaze","yukikaze","kasumi","hatsushimo","asashimo","fuyuzuki","suzutsuki"};
 static string[] names={"大和","矢矧","矶风","滨风","雪风","霞","初霜","朝霜","冬月","凉月"};
 static float[] L={263,174.5f,118.5f,118.5f,118.5f,118.3f,109.5f,119.15f,134.2f,134.2f};
 static float[] W={38.9f,15.2f,10.8f,10.8f,10.8f,10.4f,10,10.8f,11.6f,11.6f};
 static float[] X={0,-432,472,-685,925,-993,450,180,-144,939};
 static float[] Z={0,684,970,131,-540,-571,-890,-1980,-1080,355};
 public Vessel(int i){
    index=i;id=ids[i];name=names[i];length=L[i];width=W[i];obj=Hangar.Get(id);t=obj.transform;
    initial=new Vector3(X[i],0,Z[i]);
 }
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public void Sail(float t0,float waves,float dt){
    float u=t0;int i=index;bool bb=i==0;
    float stop=i==0?215:i==1?24:i==3?33:i==7?-70:i==9?43:i==5?169:i==2?182:1000;
    float sink=i==0?224:i==1?187:i==3?36:i==7?10:1000;
    float s=Min(u,stop);
    float x=(bb?139:161)*Sin(.022f*s+i*.72f)+(bb?63:98)*Sin(.052f*s+.7f*i)-Sin(.7f*i)*98;
    float vx=(bb?139:161)*.022f*Cos(.022f*s+i*.72f)+(bb?63:98)*.052f*Cos(.052f*s+.7f*i);
    float z=12.45f*s-3.2f*Max(0,s-133)-4.1f*Max(0,s-184);
    float vz=(12.45f-(s>133?3.2f:0)-(s>184?4.1f:0));
    if(i==7&&u<0)z=12.45f*u+Max(0,1+u/70)*-650;
    lastVel=u>stop?Vector3.zero:new Vector3(vx,0,vz);speed=lastVel.magnitude;
    float k=S(sink-6,sink+5,u);float y=Sin(waves*.73f+i)*.28f-.28f-(bb?42:25)*S(sink-2,sink+8,u);
    heading=Atan2(vx,vz)*Rad2Deg;
    heel=bb?3*S(26,30,u)-2*S(35,46,u)+6*S(121,129,u)-4*S(130,143,u)+11*S(149,195,u)+11*S(204,217,u)+90*S(217,225,u)+32*S(225,229,u):82*k;
    heel+=Sin(waves*.64f+i*2.5f)*(bb?.52f:1.7f);
    if(bb)y-=S(123,217,u)*2.33f;
    t.SetPositionAndRotation(initial+new Vector3(x,y,z),Quaternion.Euler(Sin(waves*.495f+i)*.32f+k*7,heading,heel));
    bool active=u<sink+7;if(active!=obj.activeSelf)obj.SetActive(active);
    suppress=Max(0,suppress-dt*.013f);
    damage=bb?S(18,20,u)*.18f+S(26,28,u)*.12f+S(90,160,u)*.38f+S(174,214,u)*.32f:i==7?S(4,8,u):S(stop-2,stop+1,u);
 }
 public bool Contact(Vector3 point,float pad=0){
    Vector3 p=t.InverseTransformPoint(point);float longitudinal=Abs(p.z)*2/length;
    if(longitudinal>1||p.y< -4)return false;
    float height=index==0?(longitudinal<.3f?30:longitudinal<.6f?13:8):index==1?13:8;
    return p.y<height+pad&&Abs(p.x)<width*.49f*Sqrt(Max(.04f,1-Pow(longitudinal,3.5f)))+pad;
 }
}

