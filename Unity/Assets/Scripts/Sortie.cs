using UnityEngine;
using System;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;
public partial class Sortie:MonoBehaviour {
 Camera cam;Ocean sea;Vessel[] fleet=new Vessel[10];Rig craft;Flight f;
 enum Mode {Home,Air,Showcase,Film,Report,Intro,Fleet}
 Mode mode=Mode.Home;
 float t,real,filmTime,offset;
 int view; bool auto,paused,muted,hide,guide=true;
 Vector3 Eye=>type==1?new Vector3(0,1.024f,-.11f):type==2?new Vector3(0,1.375f,.04f):new Vector3(0,1.14f,-1.421f);
 public static string Switch(string key){
    var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-"+key);return i>=0&&i<a.Length-1?a[i+1]:null;
 }
 string capture;bool staging;int testIndex;
 public static bool TouchMode{get;private set;}
 static int MobileWidth(int level)=>level==0?1280:level==1?1600:1920;
 public static void ScreenFit(int level){
    if(!Application.isMobilePlatform)return;
    int wide=Max(Display.main.systemWidth,Display.main.systemHeight),high=Min(Display.main.systemWidth,Display.main.systemHeight);
    if(wide<=0||high<=0)return;
    int width=Min(wide,MobileWidth(level));int height=RoundToInt((float)width*high/wide/2)*2;
    if(Screen.width!=width||Screen.height!=height)Screen.SetResolution(width,height,FullScreenMode.FullScreenWindow);
 }
 void OnApplicationQuit(){KillSea();DisposeBoard();Cargo.Close();}
 void Start(){
    TouchMode=Application.isMobilePlatform||Switch("touch")!=null;
    if(TouchMode){
       Screen.orientation=ScreenOrientation.AutoRotation;
       Input.multiTouchEnabled=true;
       ScreenFit(PlayerPrefs.GetInt("quality",0));
    }
    Cargo.Init();
    Debug.Log("TEN-GO / "+SystemInfo.graphicsDeviceName);
    cam=new GameObject("Lens").AddComponent<Camera>();cam.gameObject.AddComponent<AudioListener>();
    sea=cam.gameObject.AddComponent<Ocean>();sea.Init();
    if(TouchMode)VoyageLod.lens=cam;
    for(int j=0;j<10;j++)fleet[j]=new Vessel(j);
    craft=new Rig(Hangar.Get("f4u"));f=new Flight();
    capture=Switch("plates");staging=capture!=null;
    SetUp();
    if(capture!=null){Directory.CreateDirectory(capture);StartCoroutine(Plates());}
 }
 partial void SetUp();
 partial void Tick(float dt);
 partial void Stage(string tag);
 bool staged=false;
 IEnumerator Plates(){
    cam.enabled=false;
    var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
    cam.targetTexture=rt;rt.Create();
    var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
    string[] tags=(Switch("shots")??"home,side,sea,cockpit,dials,chase").Split(',');
    foreach(var phase in tags){
      string[] tokens=phase.Split('_');string tag=tokens[0];
      Shader.SetGlobalFloat("_OceanStudy",tokens.Length>1?int.Parse(tokens[1]):0);
      staged=true;ClearExtra();
      sea.day=1;sea.Conditions(10);t=0;
      foreach(var u in fleet)u.Sail(0,3,0);
      cam.nearClipPlane=.19f;craft.obj.SetActive(true);craft.Pose(2);
      var s=fleet[0].t;craft.t.position=new Vector3(-7,163,-240);
      craft.t.rotation=Quaternion.Euler(0,16,12);
      switch(tag){
      case "home":Home(4);break;
      case "side":View(s.TransformPoint(-261,57,182),s.TransformPoint(0,10,0),32);break;
      case "sea":View(s.TransformPoint(-67,6,92),s.TransformPoint(0,14,5),40);break;
      case "cockpit":case "dials":cam.nearClipPlane=.027f;craft.Pose(0,true);craft.Meters(f,12.67f);
         cam.transform.SetPositionAndRotation(craft.t.TransformPoint(Eye),craft.t.rotation*Quaternion.Euler(tag=="dials"?32:6,0,0));cam.fieldOfView=tag=="dials"?43:73;break;
      case "chase":View(craft.t.TransformPoint(0,4,-17),craft.t.TransformPoint(0,2,0),49);break;
      default:staged=false;Stage(tag);break;}
      sea.Place(fleet);yield return null;yield return new WaitForEndOfFrame();
      cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=null;File.WriteAllBytes(Path.Combine(capture,phase+".png"),tex.EncodeToPNG());Debug.Log("PLATE "+phase);testIndex++;
    }
    Application.Quit();
 }
 void View(Vector3 p,Vector3 target,float field,float tilt=0){
    cam.fieldOfView=field;cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p)*Quaternion.AngleAxis(tilt,Vector3.forward));
 }
 void Home(float sec){
    sea.day=.68f;sea.Conditions(sec,-.27f);
    foreach(var a in fleet)a.Sail(sec-22,sec,0);
    var anchor=fleet[0].t.position;
    craft.t.SetPositionAndRotation(anchor+new Vector3(118,113,-345),Quaternion.Euler(-4,-24,18+Sin(sec*.3f)*4));
    craft.Pose(sec);var ctr=craft.t.position;
    Vector3 p=ctr+new Vector3(-17.6f+Sin(sec*.16f)*.94f,4.4f+Cos(sec*.27f),-11.4f);
    Vector3 to=ctr-p;Vector3 right=Vector3.Cross(Vector3.up,to).normalized;
    cam.nearClipPlane=.28f;View(p,ctr-right*3.39f+Vector3.up*.4f,36,-4);
 }
 int cachedView=-1,cachedRole=-1;Mode sceneAtLastFrame;
 void LateUpdate(){
    if(!sea||!cam||staging||guiTest||simTest||briefing)return;
    if(TouchMode){
        if(!paused&&!mapOpen&&((mode==Mode.Air&&mission==0&&type!=3)||mode==Mode.Film)){
            if(splitHull==null)splitHull=new Wreck(fleet[0].t,true);
            if(!splitHull.Ready)splitHull.Advance(3.1);
        }
        bool active=mode==Mode.Air||mode==Mode.Film||mode==Mode.Fleet||mode==Mode.Intro;
        if(VoyageLod.enabledForScene!=active)VoyageLod.enabledForScene=active;
        VoyageLod.focus=mode==Mode.Fleet&&own!=null?own.tr:null;
    }
    bool inside=view!=0&&(mode==Mode.Air||mode==Mode.Fleet||mode==Mode.Film);
    bool pure=mode==Mode.Fleet&&view!=0&&(job==Station.Scope||Guns||job==Station.Photo||job==Station.Rear);
    bool live=mode==Mode.Air||mode==Mode.Film||mode==Mode.Intro||mode==Mode.Fleet;
    bool allow=live&&!pure&&!paused&&!settings&&!help&&!mapOpen&&!sea.underwater&&sea.paper<.001f;
    if(cachedView!=view||sceneAtLastFrame!=mode||cachedRole!=(int)job)sea.blur?.Reset();
    cachedView=view;cachedRole=(int)job;sceneAtLastFrame=mode;
    sea.blurReady=sea.blur!=null&&sea.blur.Prepare(allow,inside,Time.unscaledDeltaTime,sea.phone?.step??0);
 }
 void Update(){
    if(staging||briefing)return;
    var dt=Min(.06f,Time.unscaledDeltaTime);
    if(TouchMode)MobileInput();
    if(mode==Mode.Home&&!mapOpen){real+=dt;LogbookScene(real);}
    if(TouchMode)sea.phone.Budget(Time.unscaledDeltaTime,!paused&&!mapOpen&&mode!=Mode.Home&&mode!=Mode.Report&&mode!=Mode.Showcase,Input.touchCount>0);
    Tick(dt);sea.Place(fleet,mode==Mode.Showcase);
 }
}
