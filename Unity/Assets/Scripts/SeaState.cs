using UnityEngine;
using static UnityEngine.Mathf;
// ERA5 swell partitions stored as (source bearing, wave height, peak period).
// Reconstructed directional continua. See research/海况考证.md for grid times.
// Stage axes are rotated 205 degrees from true north. Directions in the dataset
// describe where the waves originate. The GPU needs their propagation vector.
public struct SeaState {
 public Vector4 a,b,c,local;
 public Vector3 wind;
 public float significant,peak;
 public static Vector3 Travel(float from) {
   float r=(from+180-205)*Deg2Rad;
   return new Vector3(Sin(r),0,Cos(r));
 }
 static Vector4 Wave(float from,float height,float period){
   var d=Travel(from);
   return new Vector4(d.x,d.z,height,4.0243f/(period*period));
 }
 public static SeaState Sample(float hour,float progress,int weather,float t) {
   var o=new SeaState();
   float h=Clamp01((hour-12)*.5f);
   float carrier=1-SmoothStep(0,1,Clamp01(progress/.985f));
   float district=SmoothStep(0,1,InverseLerp(12.08f,12.73f,hour));
   float early=1-SmoothStep(0,1,InverseLerp(6,11,hour));
   float from=LerpAngle(LerpAngle(242,Lerp(298,288,h),district),13,early);
   float velocity=Lerp(Lerp(1.48f,Lerp(.2f,1.26f,h),district),4.3f,early);
   // Three hour / site samples. The two swell systems persist as wind slackens.
   float north=Lerp(Lerp(.633f,Lerp(.743f,.715f,h),district),.8f,early);
   float east=Lerp(.363f,Lerp(.341f,.331f,h),district);
   float cross=Lerp(.076f,Lerp(.004f,.096f,Clamp01(2*h)),district);
   float localHeight=Lerp(Lerp(.048f,.001f,district),.244f,early);
   float northT=Lerp(5.496f,5.558f,district);
   float eastT=Lerp(9.49f,9.96f,district);
   float northDir=Lerp(339.07f,348.03f-.78f*h,district);
   float eastDir=Lerp(95.07f,98.32f,district);
   float thirdDir=91.8f;
   float total=Lerp(Lerp(.743f,Lerp(.825f,.799f,h),district),.942f,early);
   if(hour<0){
     // Coastal shots use the scale of the Bungo Channel mouth, not the open Pacific.
     north=.42f;east=.47f;cross=.055f;localHeight=.289f;total=.83f;
     northDir=22;eastDir=119;thirdDir=128;from=7;velocity=5.65f;
     northT=3.15f;eastT=6.4f;carrier=0;
   }
   from=LerpAngle(from,60,carrier);velocity=Lerp(velocity,1.97f,carrier);
   north=Lerp(north,.611f,carrier);east=Lerp(east,1.317f,carrier);
   cross=Lerp(cross,.046f,carrier);localHeight=Lerp(localHeight,.042f,carrier);
   thirdDir=LerpAngle(thirdDir,161.687f,carrier);
   total=Lerp(total,1.497f,carrier);
   northDir=Lerp(northDir,337.11f,carrier);eastDir=Lerp(eastDir,60.37f,carrier);
   northT=Lerp(northT,6.45f,carrier);eastT=Lerp(eastT,9.976f,carrier);
   float localT=hour<0?2.84f:2.46f+.65f*carrier;
   if(weather==1){velocity=3.2f;total*=.7f;localHeight=.07f;}
   if(weather==2){velocity=15.1f;total=3.25f;localT=7.5f;localHeight=2.86f;}
   float factor=total/Sqrt(north*north+east*east+cross*cross+localHeight*localHeight);
   o.a=Wave(northDir,north*factor,northT);o.b=Wave(eastDir,east*factor,eastT);
   o.c=Wave(thirdDir,cross*factor,Lerp(3.4f,8.49f,carrier));o.local=Wave(from,localHeight*factor,localT);
   o.significant=total;o.peak=weather==2?localT:north>east?northT:eastT;
   o.wind=Travel(from)*(velocity*(1+.065f*Sin(.54f*t)+.033f*Sin(.21f*t)));
   return o;
 }
}
