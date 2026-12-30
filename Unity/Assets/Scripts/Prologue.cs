using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie{
 Trainer trainer;Vortex storm;Coast coast;
 float storyTime,develop,stormPower;int previousWeather;
 AudioSource lines,radio;AudioClip[] clips=new AudioClip[12];
 float callTimer; string callText;
 bool carrierCalled,visualCalled,returnCalled,flakCalled;
 static readonly string[] calls={"甲板已清空。轮到你了。","保持队形，前方有云。","发现舰船。注意防空火力！","已经飞到海湾，看见码头了。","炸弹脱离！撤出去。","干得好，返航吧。","発艦準備よし。   /   准备起飞。","前方に島が見えます。   /   前方发现岛屿。","港を確認。低く飛べ。   /   发现港口，降低高度。","上空に敵機。警戒せよ。   /   上空有敌机，警戒。","左舷に被弾。   /   左舷中弹。","全機、帰投せよ。   /   全机返航。"};
 void Recordings(){
    lines=gameObject.AddComponent<AudioSource>();radio=gameObject.AddComponent<AudioSource>();
    lines.playOnAwake=radio.playOnAwake=false;lines.clip=Resources.Load<AudioClip>("Homecoming");lines.volume=1;
    for(int i=0;i<clips.Length;i++)clips[i]=Resources.Load<AudioClip>("Call"+i);
 }
 void Call(int id){
    if(staging||simTest||!radio||!clips[id])return;
    radio.clip=clips[id];radio.volume=.87f;radio.Play();callTimer=clips[id].length+.2f;callText=calls[id];
 }
 void Dispatch(float dt){
    callTimer-=dt;
    if(dead)return;
    if(deck&&!carrierCalled){Call(mission==3?6:0);carrierCalled=true;}
    if(!deck&&!contact&&airTime>4&&!visualCalled){Call(mission==3?7:1);visualCalled=true;}
    if(contact&&!flakCalled&&t>1){Call(mission==3?8:mission==1?3:2);flakCalled=true;}
    if(!returnCalled&&contact&&mission==0&&t>27&&type!=3){Call(10);returnCalled=true;}
    if(!returnCalled&&contact&&mission!=0&&departure){Call(mission==3?11:4);returnCalled=true;}
 }
 void Intro(){
   HideAll();mode=Mode.Intro;cam.orthographic=false;paused=help=settings=hide=mapOpen=false;
   previousWeather=sea.weather;storyTime=0;develop=0;real=0;Lock(false);AudioListener.pause=false;
   if(trainer==null)trainer=new Trainer();if(storm==null)storm=new Vortex();if(coast==null)coast=new Coast();
   if(!guiTest&&!staging&&lines.clip)lines.Play();
   Drama(0);
 }
 void HideInterlude(){
    if(mode==Mode.Intro)sea.weather=previousWeather;
    Shader.SetGlobalVector("_CoreStorm",Vector4.zero);
    if(coast!=null)coast.obj.SetActive(false);
    if(trainer!=null)trainer.obj.SetActive(false);if(storm!=null)storm.obj.SetActive(false);
    if(lines)lines.Stop();if(radio)radio.Stop();callTimer=0;
    visualCalled=carrierCalled=flakCalled=returnCalled=false;
    develop=0;sea.paper=0;HideHistory();
 }
 void Drama(float u){
    storyTime=u;real=u;float panic=S(10.2f,16.9f,u)*(1-S(23,27,u));stormPower=panic;
    sea.paper=1-S(1.3f,5.1f,u)+S(36.65f,38.9f,u);
    sea.day=.87f;sea.weather=u<9.5f?1:u<13?0:u<28.6f?2:0;
    sea.Conditions(u,u<28.55f?2f:0,10.1f,0);
    cam.nearClipPlane=.048f;
    bool now=u<28.55f;coast.obj.SetActive(now);storm.obj.SetActive(now);trainer.obj.SetActive(now);
    if(!now){
       Shader.SetGlobalVector("_CoreStorm",Vector4.zero);
       backup.obj.SetActive(true);
       float q=u-28.55f;
       var cv=Ship(0);cv.SetActive(true);var tr=cv.transform;
       tr.SetPositionAndRotation(Vector3.forward*q*13,Quaternion.Euler(0,0,.29f*Sin(q*.7f)));
       var a=backup.t;
       a.SetPositionAndRotation(tr.TransformPoint(-1.6f,19.304f,-109),tr.rotation*Quaternion.Euler(-12.46f,0,0));
       view=q<4?1:0;backup.Pose(u,q<4);backup.Gear(0,20);
       if(q<4){cam.nearClipPlane=.024f;cam.transform.SetPositionAndRotation(a.TransformPoint(0,1.14f,-1.421f),a.rotation*Quaternion.Euler(30-q*3.1f,Sin(q*1.57f)*9,0));cam.fieldOfView=71;}
       else View(tr.TransformPoint(-13-2*(q-4),24+1.8f*(q-4),-118-2.36f*(q-4)),tr.TransformPoint(-.5f,20,-104+(q-4)*6),49);
       fx.Begin();People(q,false);fx.End();return;
    }
    storm.obj.transform.position=new Vector3(216-4.35f*(u-18),0,33+9.85f*(u-18));
    storm.Pose(u,S(5.05f,12.54f,u)*(1-S(27,30,u)));
    var b=trainer.obj.transform;
    float gust=1.17f*Airstream.Gust(u*1.38f,93)+.29f*Airstream.N(3.15f*u,203);
    float height=864+8*Sin(.45f*u)-257*S(13.4f,22.68f,u)+140*S(22.5f,28.2f,u)+gust*panic*2.6f;
    float bank=3.2f*Sin(u*.73f)+panic*(gust*21-51*Sin((u-13)*.781f)-7);
    float dx=-231*S(16.8f,28,u);
    float heading=-24*S(17,21,u)+12*S(23,28.8f,u)+panic*gust*3.5f;
    float pitch=-1.3f+2*Sin(.6f*u)+29*S(13.7f,16.2f,u)-16*S(18.9f,21.78f,u)-32*S(21.4f,23.5f,u)+16*S(25.6f,28.4f,u);
    b.SetPositionAndRotation(new Vector3(dx,height,(u-23.47f)*70.3f)+Airstream.Drift(u,76)*(1+panic*3),
      Quaternion.Euler(pitch,heading,-bank)*Airstream.Buffeting(u,76,.68f+panic*1.42f));
    trainer.Pose(u,panic);
    if(u<5.95f){
       View(b.position+new Vector3(15.4f+.27f*u,10.63f-.98f*u,-18+u*1.17f),b.position+new Vector3(-3.1f,0,2.7f),43,-2.8f+.73f*u);
    }else if(u<9.5f){
       View(b.TransformPoint(1.056f,.94f,.38f-(u-6)*.155f),b.TransformPoint(0,.805f,-.68f),32);
    }else if(u<12.87f){
       View(b.TransformPoint(-1.157f,.95f,1.09f-(u-9.5f)*.149f),b.TransformPoint(0,.783f,.286f),33+3*S(11.71f,13,u),bank*.45f);
    }else if(u<15.88f){
       float k=u-12.87f;
       var c=b.position+new Vector3(4.7f-3.48f*k,8.3f-k,-37.6f+3.1f*k);
       View(c,b.position+new Vector3(9.5f,-1.65f+k*.66f,8),89+3.8f*k,bank*.064f);
    }else if(u<18.18f){
       float k=u-15.88f;
       var c=b.position+new Vector3(-9.5f+.89f*k,4,-16.25f-1.53f*k);
       View(c,b.position+new Vector3(3.3f,2-.85f*k,4),59,bank*.21f);
       cam.transform.rotation*=Airstream.Camera(u,471,4.2f);
    }else if(u<21.5f){
       float pull=S(18.22f,21.5f,u);
       View(b.TransformPoint(1.374f-.249f*pull,1.03f,.146f+.037f*gust),b.TransformPoint(0,.636f+.189f*pull,-.65f),39-6*pull,bank*.21f+2*gust);
    }else if(u<24.25f){
       float k=u-21.5f;
       View(b.position+new Vector3(-23-k*2,9.3f-k*2,14-4.25f*k),b.position+Vector3.right*6-Vector3.up*1.8f,55,5*gust);
       cam.transform.rotation*=Airstream.Camera(u,7,3.7f);
    }else{
       float k=u-24.25f;
       var c=b.position+new Vector3(14.8f-1.38f*k,6.93f,-15.4f);
       View(c,b.position+new Vector3(-5.25f,-1.62f,1.8f),48.5f-1.02f*k,bank*.113f);
    }
 }
 void IntroTick(float dt){
   if(Down(KeyCode.Space)||Down(KeyCode.Return)){Menu();return;}
   if(Down(KeyCode.P))paused=!paused;
   if(!paused)storyTime+=dt;
   if(storyTime>=39.1f){Menu();return;}
   if(!paused&&lines.clip&&Abs(lines.time-storyTime)>.32f&&storyTime<38.9f)lines.time=storyTime;
   Drama(storyTime);
 }
 static readonly float[] stageTimes={.8f,3.62f,6.69f,9.84f,13,18.23f,21.31f,24.45f,29.42f,33.14f,35};
 static readonly float[] stageEnds={3.6f,6.34f,9.35f,12.62f,18.03f,21.27f,23.95f,27.91f,32.22f,34.98f,37.6f};
 static readonly string[] dialogue={"战后，我回了家。","后来，我在家乡教年轻人飞行。","轮到你了，山姆。慢慢来。","我来操纵。稳稳地飞。","快看海面！是龙卷风！我控制不住了！","我来！山姆，撑住！","咱俩都得回家！","冲出来了！我能看到机场了！","山姆？你听得见吗？","我认得这块甲板。","现在是……一九四五年。"};
 void StoryPanel(){
    var u=storyTime;
    if(u<5.4f){float f=1-S(4.3f,5.4f,u);Label("归 航",82,h*.245f,650,66,Alpha(ink,f),0,serif,true);Label("序 章    /    沿 海 飞 行 学 校     ·     虚 构 故 事",88,h*.245f+63,600,16,Alpha(ink,f),0,sans,true);}
    float flash=Max(S(27.62f,28.53f,u)*(1-S(28.61f,29.65f,u)),.34f*Exp(-14*Abs(u-17.4f)));
    if(flash>.005f)Box(0,0,w,h,Alpha(paper,flash));
    for(int j=0;j<dialogue.Length;j++)if(u>stageTimes[j]&&u<stageEnds[j]){
       FilmText(dialogue[j],0,h*2.4f-171,TouchMode?77:63,paper,FadeCue(u,stageTimes[j],stageEnds[j],.1f,.13f),5,true);
    }
    if(paused&&!TouchMode)Label("已暂停    /    P 继续",0,h*.44f,w,25,paper,1,sans,true,true);
    if(!TouchMode&&(u<6||paused||u>36))Label("空格   跳过序章",w-325,h-53,265,17,paper,2,sans,true,true);
 }
}
