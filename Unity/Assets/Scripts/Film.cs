using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie{
 Deckhand[] crew=new Deckhand[14];
 GameObject searchPlane,spotter,jake;Rig lead,jakeRig,searchRig,spotRig;
 bool producing;string movieDir;
 float length=150+DeckShift;
 Flight filmPlane=new Flight();
 partial void ClearExtra(){
   HidePark();
   if(searchPlane)searchPlane.SetActive(false);if(spotter)spotter.SetActive(false);if(jake)jake.SetActive(false);
   if(lead!=null)lead.obj.SetActive(false);foreach(var d in crew)if(d!=null)d.obj.SetActive(false);

 }
 partial void People(float q,bool atSea){

   for(int i=0;i<crew.Length;i++){
     bool us=i<8;
     bool show=us?(!atSea&&other[0]&&other[0].activeSelf):(atSea&&fleet[0].obj.activeSelf&&fleet[0].heel<16);
     if(show&&TouchMode&&mode==Mode.Air&&!us){
         // Keep the air-raid watch out of the skinning pass at long range.
         var watchPoint=fleet[0].t.TransformPoint(i%2==0?-12:12,6.03f,48+(i-8)*4.6f);
         show=(cam.transform.position-watchPoint).sqrMagnitude<140*140;
     }
     if(!show){if(crew[i]!=null)crew[i].obj.SetActive(false);continue;}
     if(crew[i]==null)crew[i]=new Deckhand(us?i%3==0?0:1:2);
     var a=crew[i];a.obj.SetActive(true);var tr=a.obj.transform;tr.SetParent(us?Ship(0).transform:fleet[0].t,false);
     tr.localPosition=us?(mode==Mode.Film||type==0&&mission==0?Stations[i]:new Vector3(i%2==0?9.7f:-12,17.22f,-95+i*15.53f)):new Vector3(i%2==0?-12:12,6.03f,48+(i-8)*4.6f);
     tr.localEulerAngles=new Vector3(0,us?tr.localPosition.x<0?i==0?119:126:-128:i%2==0?-91:101,0);if(us&&mode==Mode.Film){DirectPassingCrew(i,q-40,a);continue;}a.Pose(q+i*2.18f,i==0?(mode==Mode.Film?Cue(q-40):mode==Mode.Air?Clamp(2.4f+1.45f*f.throttle+run*.24f,0,9):2.3f+q*.23f):-1);
   }
 }
 void FilmInit(){
   if(Switch("deckcheck")!=null)CheckTakeoffs();
   movieDir=Switch("movie");if(movieDir!=null){producing=true;staging=true;StartCoroutine(CaptureMovie());}
 }
 void Cinema(){
    deckReel=Switch("deckfilm")!=null;length=deckReel?LongDeck:150+DeckShift;
    HideAll();mode=Mode.Film;cam.orthographic=false;if(craft!=backup)Destroy(craft.obj);craft=backup;view=0;paused=hide=mapOpen=false;type=0;filmTime=0;filmRate=1;rate=0;
    if(!searchPlane){searchPlane=Hangar.Get("hellcat");searchRig=new Rig(searchPlane);}
    if(!spotter){spotter=Hangar.Get("mariner");spotRig=new Rig(spotter);}
    if(!jake){jake=Hangar.Get("jake");jakeRig=new Rig(jake);}
    foreach(var s in fleet)s.suppress=0;
    Array.Clear(smoke,0,smoke.Length);
    if(!staging)sound.Film(true);
    Frame(0);
 }
 void FinalCamera(float clock){
   var s=fleet[0].t;var c=s.position;c.y=2;float a=clock-224;
   if(a<-.01f)View(c+new Vector3(-245+a*7,45+a*3,-136+a*10),c+Vector3.up*9,34,1);
   else if(a<2.56f){
     Vector3 fore=s.forward;fore.y=0;fore.Normalize();var side=Vector3.Cross(Vector3.up,fore);
     View(c+side*(173+13*a)+Vector3.up*(130+a*15)+fore*(20-35*a),c+fore*7+Vector3.up*5,43,1-a);
   }else{
     float u=Clamp01(a/11);
     View(c+new Vector3(-565-u*690,158+u*242,459+u*630),c+Vector3.up*(50+u*405),42+u*8);
   }
 }
 void Frame(float u){
    filmTime=u;
    if(deckReel)u+=40;
    bool onDeck=deckReel||u>=40&&u<40+DocDeck;
    float m=u<40?u:onDeck?40+(u-40)*8/(deckReel?LongDeck:DocDeck):u-15-DeckShift;
    real=m;view=0;cam.nearClipPlane=.31f;sea.day=m<28?.31f:m<40?.75f:1;
    cam.orthographic=false;
    float clock=m<22?-102+m:m<40?-80+(m-22)*3:m<58?m-59:m<76?9+(m-58)*.85f:m<94?18+(m-76)*.82f:m<106?112+(m-94)*3.8f:m<112?181+(m-106)*2.16f:m<118?217+(m-112)*1.165f:224+(m-118)*.86f;
    if(m>=118)clock=224+Min(4.5f,m-118)*.57f+Max(0,m-122.5f)*1.09f;
    t=clock;var sh=fleet[0].t;bool carriers=onDeck; if(!carriers)HidePark();
    sea.Conditions(carriers?u:m,m<51?-.19f:0,m<28?-1:m<34?6.75f:m<40?8.75f:carriers?10.1f:m<58?12.35f:12+Timeline(t)/60,carriers?0:1);
    foreach(var a in fleet){a.Sail(clock,m,0);if(carriers)a.obj.SetActive(false);}
    if(!carriers)ClearOther();else for(int j=12;j<other.Length;j++)if(other[j])other[j].SetActive(false);
    craft.obj.SetActive(m>=40&&m<58&&(!carriers||u<65.96f));foreach(var r in squad)r.obj.SetActive(false);
    searchPlane.SetActive(m>=34&&m<37);spotter.SetActive(m>=37&&m<40);jake.SetActive(m>=28&&m<31);
    if(m<58){HideWings();RestoreHull();}cam.fieldOfView=42;
    var p=sh.position;
    if(m<22){
       for(int i=12;i<=18;i++){if(i==15||i==16)continue;var v=Ship(i);v.SetActive(true);
         v.transform.SetPositionAndRotation(p+new Vector3(i%2==0?-260:345,0,(i-14)*144),Quaternion.Euler(0,8,0));}
       if(m<5){View(sh.TransformPoint(145+m*6,11+m*2,191+m*2),sh.TransformPoint(0,15,15),36);}
       else if(m<12){var b=m-5;View(sh.TransformPoint(-69-b*3,19+b*2,95-b*19),sh.TransformPoint(0,15,30-b*7),48);}
       else if(m<17){var h=fleet[1].t;View(h.TransformPoint(-163,37,133-(m-12)*22),h.TransformPoint(0,10,3),34);}
       else View(p+new Vector3(-900+(m-17)*69,488,-720),p+new Vector3(0,0,120),53,-6);
    }else if(m<28){
       sea.day=.06f;sea.Conditions(m,.04f,-1);float k=m-22;
       var d=Ship(15);d.SetActive(true);var sub=Ship(16);sub.SetActive(true);sub.transform.SetPositionAndRotation(p+new Vector3(600,-12.9f,-2290),Quaternion.Euler(0,-44,0));var a=d.transform;
       var direction=Quaternion.Euler(0,51,0);
       a.SetPositionAndRotation(new Vector3(-1135,-.16f-.28f*S(3,6,k),-931)+direction*Vector3.forward*(7.6f*k),direction*Quaternion.Euler(.63f*S(4,6,k),0,.64f*Sin(1.1f*k)));
       sea.submarine=a;
       View(a.TransformPoint(-77+k*1.34f,14,47-5.9f*k),a.TransformPoint(0,4,7-1.7f*k),38);
    }else if(m<31){
       ScoutPass(m-28,0);
    }else if(m<34){
       var a=fleet[7].t;View(a.TransformPoint(-108,32,-131+31*(m-31)),a.TransformPoint(0,8,0),32);
    }else if(m<40){
       if(m<37)ScoutPass(m-34,1);else ScoutPass(m-37,2);
    }else if(carriers){
       LaunchSequence(u-40);
    }else if(m<63){
       AirSection(m-48,p,sh);
    }else if(m<69){
       float k=m-63;Vector3 dive=sh.position+Ingress(14,clock-20,110,122,135,false,true);
       View(dive+new Vector3(-23+k*.71f,16,11),dive,33,-13);
    }else if(m<76){
       float k=m-69;View(sh.TransformPoint(-111,22+4*k,-83+13*k),sh.TransformPoint(0,16,-38),37);
    }else if(m<82){
       float k=m-76;Vector3 b=sh.position+Ingress(33,clock-14-7*.93f-2.3f,86,85,32+7, true,false);
       View(b+new Vector3(-13+k*3,4,21),b,38,5);
    }else if(m<88){
       View(sh.TransformPoint(-222+(m-82)*8,22,106),sh.TransformPoint(-5,6,36),33,-3);
    }else if(m<94){
       View(sh.TransformPoint(124,46-(m-88)*3,-127+(m-88)*13),sh.TransformPoint(0,11,-28),38,2);
    }else if(m<101){
       View(sh.TransformPoint(-177-(m-94)*19,410,145),sh.position,39,19-3*(m-94));
    }else if(m<106){
       View(sh.TransformPoint(145,38,120-21*(m-101)),sh.TransformPoint(0,16,0),39);
    }else if(m<112){
       var a=fleet[1].t;View(a.position+new Vector3(177,48,-104+(m-106)*6),new Vector3(a.position.x,4,a.position.z),33);
    }else FinalCamera(clock);
    fx.Begin();
    if(m>=58)Raid(clock,0,false);
    else if(!carriers){foreach(var a in fleet)Stack(a);}
    else fx.Stack(Ship(0).transform.TransformPoint(11,33,-18),sea.breeze-Ship(0).transform.forward*14.63f,3,u,false,12);
    People(carriers?u:m,!carriers);fx.End();sea.Place(fleet);
 }
 // Each camera and airframe has an independent, world-space track. The
 // airplane is allowed to traverse the composition instead of turning the
 // horizon with its wings. Offsets follow the 205-degree stage coordinates.
 void ScoutPass(float q,int kind){
    float x=q-1.5f,u=q/3;var rig=kind==0?jakeRig:kind==1?searchRig:spotRig;
    Vector3 eye,centre,at;float field,roll,yaw,pitch,tilt;
    if(kind==0){
       // A slower escorting camera boat-plane. The rising E13A overtakes
       // the lens, takes a little right bank and exposes the ships beyond.
       centre=new Vector3(-135+60*x,54+3.45f*x+.32f*x*x,-832+7.1f*x-1.7f*x*x);
       yaw=Atan2(60,7.1f-3.4f*x)*Rad2Deg;
       pitch=-4.1f-.84f*x-.32f*Sin(2*q);roll=-9.2f-13*S(.02f,2.73f,q);
       eye=new Vector3(-127.5f+43.4f*x,65.5f-.22f*x,-862+2.3f*x);
       at=new Vector3(-134+55.9f*x,52.8f+2.34f*x,-832+7*x-1.1f*x*x);
       field=31;tilt=-1.3f+1.85f*S(.4f,2.96f,q);
    }else if(kind==1){
       // Head-on to profile. The Hellcat drops a wing to take a look below.
       centre=new Vector3(97-100*x,441-8.8f*x-.72f*x*x,-892-43*x+2.1f*x*x);
       yaw=Atan2(-100,-43+4.2f*x)*Rad2Deg;
       pitch=3.2f+.79f*x;roll=2.6f-29*S(0,2.77f,q);
       eye=new Vector3(84-80*x,450.7f-4.66f*x,-922-38.6f*x);
       at=centre+new Vector3(-3.8f+2.6f*x,-.88f-.85f*x,-1.4f+x);
       field=33.5f;tilt=.27f-2.4f*S(0,3,q);
    }else{
       // Looking from above the PBM, track through to the distant wakes.
       centre=new Vector3(-135+66*x,515-3.5f*x,-1015+19*x-.95f*x*x);
       yaw=Atan2(66,19-1.9f*x)*Rad2Deg;
       pitch=1.46f;roll=-14+11.6f*S(.03f,2.8f,q);
       eye=new Vector3(-122+42*x,566+4.1f*x,-1072+4*x);
       at=centre+new Vector3(3.4f-3.4f*x,-2.6f-3.25f*x,2.2f+3*x);
       field=33;tilt=2.1f-1.9f*u;
    }
    // The airframe crosses the same moving layer as the camera aircraft
    // with a different time offset. World-space motion remains continuous.
    var trim=Airstream.Drift(q+3.8f,kind+9);
    centre+=trim*(kind==2?2.28f:1.39f);
    rig.t.SetPositionAndRotation(centre,Quaternion.Euler(pitch,yaw,roll)*Airstream.Buffeting(3.8f+q,kind+9,kind==2?.72f:1.03f));
    rig.Pose(q,false,0,false,.14f*Sin(2.1f*q+.4f),.09f*Sin(3.23f*q),.08f*Cos(1.6f*q));
    View(eye+Airstream.Drift(q+4.38f,18)*.64f,at+trim*.42f,field,tilt);
    cam.transform.rotation*=Airstream.Camera(q,kind,1.12f);
 }
 void AirSection(float k,Vector3 p,Transform sh){
    craft.obj.SetActive(true);craft.Gear(1,0);
    Vector3 left=new Vector3(-19,1,-16),right=new Vector3(23,-1,-21);
    float bank=-10.5f+20.5f*S(1.08f,8.96f,k)-14*S(10.49f,15,k);
    float yaw=79.54f+4.63f*Sin(.258f*k);
    var station=p+new Vector3(-1590+102*k,492-16*k+5.7f*Sin(.46f*k),-1188+18.6f*k-30.7f*(1-Cos(.258f*k)));
    var pos=station+1.58f*Airstream.Drift(k,10);
    var path=Quaternion.Euler(7.8f-1.46f*Cos(.46f*k),yaw,0);
    craft.t.SetPositionAndRotation(pos,path*Quaternion.Euler(0,0,bank)*Airstream.Buffeting(k,10,1.21f));
    bool inside=k>=9.98f;view=inside?1:0;craft.Pose(k,inside);
    for(int j=0;j<2;j++){
       var a=squad[j];a.obj.SetActive(true);
       Vector3 slot=j==0?left:right;
       float lag=.22f+.13f*j;
       var deviation=Airstream.Drift(k-lag,11+j)*1.8f;
       var trim=new Vector3(1.65f*Sin(.38f*k+j),1.43f*Sin(.48f*k+2*j),2.35f*Cos(.43f*k+3*j));
       var attitude=path*Quaternion.Euler(1.28f*Cos(k+j),0,bank*.87f+3.16f*Sin(.69f*k+j))*Airstream.Buffeting(k-lag,11+j);
       a.t.SetPositionAndRotation(station+path*(slot+trim)+deviation,attitude);
       a.Pose(k+.22f*j);a.Gear(1,0);
    }
    if(k<5.7f)View(station+path*new Vector3(-14+1.78f*k,7,41.4f-1.38f*k)+Airstream.Drift(k,6),station+path*new Vector3(2,0,-7),41,-2);
    else if(!inside){
       var point=squad[0].t;View(point.TransformPoint(4.7f,2.1f,-5.6f),station+path*new Vector3(-5,0,-5),40.5f,bank*.48f);
    }else{
       cam.nearClipPlane=.047f;
       filmPlane.pos=pos;filmPlane.throttle=.8f;filmPlane.pitch=-7.5f;filmPlane.ias=107;filmPlane.yaw=352;filmPlane.rpm=2290;filmPlane.map=42;filmPlane.bank=-bank;craft.Meters(filmPlane,12.55f);
       var eye=craft.t.TransformPoint(Eye+Vector3.right*.095f);
       View(eye,sh.position+Vector3.up*54,53-(k-10)*4.28f,bank*.74f);
    }
    cam.transform.rotation*=Airstream.Camera(k,53,inside?.77f:1.2f);
 }
 IEnumerator CaptureMovie(){
   bool prologue=Switch("prologue")!=null,crewLens=Switch("crewfilm")!=null;
   if(prologue)Intro();else Cinema();Directory.CreateDirectory(movieDir);
   cam.enabled=false;Application.targetFrameRate=-1;
   int width=int.Parse(Switch("width")??"1920"),height=width*9/16;
   var rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   cam.targetTexture=rt;rt.Create();var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
   bool tempo=deckReel&&Switch("tempo")!=null&&!crewLens;
   int fps=int.Parse(Switch("rate")??"24");int total=int.Parse(Switch("count")??(fps*(tempo?TempoLength:length)).ToString());int start=int.Parse(Switch("first")??"0");
   int samples=Clamp(int.Parse(Switch("samples")??"1"),1,20);
   bool sharpenPasses=Switch("deckfilm")!=null;
   bool SwitchAA=Switch("aa")!=null;
   float shutter=Clamp01(float.Parse(Switch("shutter")??"0.44",System.Globalization.CultureInfo.InvariantCulture));
   var exposure=Hangar.ShaderMat("FilmExposure");exposure.SetFloat("_Weight",1f/samples);
   var sum=samples>1?new RenderTexture(width,height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear):null;
   if(sum)sum.Create();
   float begin=Time.realtimeSinceStartup;
   for(int n=start;n<start+total;n++){
      if(sum){RenderTexture.active=sum;GL.Clear(false,true,Color.clear);RenderTexture.active=null;}
      int exposureSamples=samples;
      float span=shutter;
      if(sharpenPasses&&n>=DeckCut*fps&&samples>1){
         float gap=9999;
         float clock=tempo?DeckClock(n/(float)fps):n/(float)fps;
         for(int m=1;m<ClearBow.Length;m++)gap=Min(gap,Abs(clock-ClearBow[m]+.24f));
         exposureSamples=gap<.86f?Max(14,samples):samples;
         span=Lerp(.225f,shutter,S(.28f,1.38f,gap));
         if(tempo)span/=Pow(Max(1,(DeckClock((n+1f)/fps)-clock)*fps),.68f);
         exposure.SetFloat("_Weight",1f/exposureSamples);
      }
      for(int j=0;j<exposureSamples;j++){
         // Integrate photons only within the current edit. A single exposure
         // never includes any sub-frame from the previous or following cut.
         float sub=(n+(exposureSamples>1?span*(j+.5f)/exposureSamples:0))/fps;
         if(prologue){Drama(sub);sea.Place(fleet);}else if(crewLens)CrewLens(sub);else Frame(tempo?DeckClock(sub):sub);
         if(samples>1&&SwitchAA){
            cam.ResetProjectionMatrix();
            var P=cam.projectionMatrix;
            P.m02+=2f*((j+.5f)/exposureSamples-.5f)/width;
            P.m12+=2f*(Repeat((j+.5f)*.618033989f,1)-.5f)/height;
            cam.projectionMatrix=P;
         }
         cam.Render();if(sum)Graphics.Blit(rt,sum,exposure,0);
      }
      if(sum)Graphics.Blit(sum,rt,exposure,1);
      RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0,false);RenderTexture.active=null;
      File.WriteAllBytes(Path.Combine(movieDir,n.ToString("D5")+".jpg"),tex.EncodeToJPG(96));
      if(n%48==0)Debug.Log("Render "+n+" / "+total+" in "+(Time.realtimeSinceStartup-begin));
      if(n%5==0)yield return null;
   }
   Application.Quit();
 }
 partial void Stage(string tag){
    if(tag.StartsWith("clothes")&&float.TryParse(tag.Substring(7),out var lensTime)){
       if(mode!=Mode.Film)Cinema();CrewLens(lensTime);
    }else if(tag.StartsWith("intro")&&float.TryParse(tag.Substring(5),out var u)){
       if(mode!=Mode.Intro)Intro();Drama(u);
    }else if(tag.StartsWith("spotcheck")){
       if(mode!=Mode.Film)Cinema();deckReel=true;Frame(float.Parse(tag.Substring(9),System.Globalization.CultureInfo.InvariantCulture));
       var tr=Ship(0).transform;View(tr.TransformPoint(.3f,95,-79),tr.TransformPoint(0,17,-80),70);
    }else if(tag.StartsWith("bow")&&float.TryParse(tag.Substring(3),out var d)){
       if(mode!=Mode.Film)Cinema();deckReel=true;Frame(d);
    }else if(tag.StartsWith("f")&&float.TryParse(tag.Substring(1),out var q)){
       if(mode!=Mode.Film)Cinema();deckReel=false;Frame(q);
    }else if(tag=="deck"||tag=="run"||tag=="cruise"||tag=="target"||tag=="dogfight"||tag=="torpedo"){
      type=tag=="torpedo"?2:0;Launch(true,tag=="target"||tag=="dogfight"||type==2);resume=1;
      int steps=tag=="deck"?1:tag=="run"?160:tag=="cruise"?565:tag=="target"?16:tag=="torpedo"?365:242;
      for(int j=0;j<steps;j++)Air(.05f,false);
    }
 }
}
