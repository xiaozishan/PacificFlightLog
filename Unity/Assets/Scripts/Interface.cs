using UnityEngine;
using System.Collections;
using System.IO;
using System;
using static UnityEngine.Mathf;
public partial class Sortie {
 GameObject exhibit;Deckhand sample;
 int modelNo,ortho;float az,el,zoom,scale,w,h,spin,fps,dtLast;
 Font serif,sans,latin;
 Texture2D shade,fadeTop,fadeBottom,hoop,dotDisc;
 bool help,photoFlash;float filmBar,photoLight;Vector3 pivot;float radius;
 string nextPhoto;
 RenderTexture guiTest;
 Material proofInk,proofImage;
 static Color ink=new Color(.023f,.051f,.065f),paper=new Color(.975f,.963f,.9f),aqua=new Color(.54f,.92f,.92f),amber=new Color(1,.66f,.29f),light=new Color(.79f,.865f,.866f),crimson=new Color(1,.325f,.227f);
 static Color Alpha(Color c,float a){c.a=a;return c;}
 Texture2D Ramp(int kind){
   int X=kind==0?384:kind>2?160:1,Y=kind==0?1:kind>2?160:256;
   Texture2D t=new Texture2D(X,Y,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;
   for(int i=0;i<X;i++)for(int j=0;j<Y;j++){
      float x=i/(float)X,y=j/(float)Y,v=kind==0?1-S(.07f,.96f,x):kind==1?y*y:(1-y)*(1-y);
      float d=Sqrt((x-.5f)*(x-.5f)+(y-.5f)*(y-.5f));
      if(kind>=3)v=kind==3?1-S(.008f,.019f,Abs(d-.478f)):1-S(.464f,.49f,d);
      t.SetPixel(i,j,new Color(1,1,1,v));
   }
   t.Apply(false,true);return t;
 }
 void InitUI(){
    if(TouchMode){sans=serif=latin=Resources.Load<Font>("LogCJK");}
    if(!sans){
    sans=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},28);
    serif=Font.CreateDynamicFontFromOSFont(new[]{"Noto Serif SC","SimSun","Microsoft YaHei"},76);
    latin=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Arial"},25);
    }
    shade=Ramp(0);fadeTop=Ramp(1);fadeBottom=Ramp(2);hoop=Ramp(3);dotDisc=Ramp(4);
    sea.Quality(PlayerPrefs.GetInt("quality",TouchMode?0:2));muted=PlayerPrefs.GetInt("silent",0)>0;
    guide=PlayerPrefs.GetInt("guide",1)>0;
    sea.Shutter(PlayerPrefs.GetInt("motionBlur",TouchMode?1:2));
    if(Switch("showcase")!=null)StartCoroutine(UICheck());
 }
 static readonly string[] extraItems={"b25b","b25d","kate","trainer","cv8","akagi","maru","bb48","bb43","bb46","bb37"};
 static readonly string[] extraTitles={"B-25B   米切尔","B-25D   米切尔","B5N2   九七式舰攻","第 27 号   双座教练机","大黄蜂 CV-8","赤城","1A 型运输船","西弗吉尼亚 BB-48","田纳西 BB-43","马里兰 BB-46","俄克拉荷马 BB-37"};
 bool isCrew=>modelNo>=35&&modelNo<38;
 bool isAirframe=>modelNo<6||modelNo>=38&&modelNo<=41;
 void Pick(int j){
    if(exhibit)Destroy(exhibit);sample=null;ortho=0;az=35;el=15;zoom=1;spin=0;
    modelNo=(j+49)%49;int n=modelNo;
    if(isCrew){sample=new Deckhand(n-35);exhibit=sample.obj;}
    else if(n==41){var demo=new Trainer();demo.Pose(.7f,0);exhibit=demo.obj;exhibit.SetActive(true);}
    else{
       string id=n>=38?extraItems[n-38]:n<4?typeId[n]:n==4?"mariner":n==5?"jake":n<16?fleet[n-6].id:hullId[n-16];
       exhibit=Hangar.Get(id);if(isAirframe){var rig=new Rig(exhibit);rig.Pose(0,false,8,true,0,0,0,true);rig.Gear(0,10);}
    }
    exhibit.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
    Bounds b=new Bounds(Vector3.zero,Vector3.zero);foreach(var rr in exhibit.GetComponentsInChildren<Renderer>())b.Encapsulate(rr.bounds);
    pivot=b.center;radius=Max(b.size.x,Max(b.size.y,b.size.z));if(isCrew){radius=2;pivot=Vector3.up*.92f;}
    if(!isAirframe&&!isCrew)az=55;cam.nearClipPlane=Max(.008f,.0021f*radius);
 }
 string ExhibitTitle()=>modelNo>=38?extraTitles[modelNo-38]:modelNo<4?planeName[modelNo]:modelNo==4?"PBM-3   水手":modelNo==5?"E13A1   零式水侦":modelNo<16?fleet[modelNo-6].name+"号":modelNo<35?hullName[modelNo-16]:modelNo==35?"飞行甲板引导员":modelNo==36?"航空机务员":"舰上水兵";
 void Museum(int i){
    HideAll();mode=Mode.Showcase;menuPage=0;cam.backgroundColor=new Color(.053f,.102f,.131f);Pick(i);Lock(false);
 }
 void MuseumUpdate(float dt){
   if(Down(KeyCode.LeftArrow))Pick(modelNo-1);
   if(Down(KeyCode.RightArrow))Pick(modelNo+1);
   if(Held(0)&&Input.mousePosition.y>Screen.height*.17f&&Input.mousePosition.y<Screen.height*.84f){
     ortho=0;az-=AX*3.2f;el=Clamp(el-AY*2.8f,-81,81);spin=-1;
   }else if(spin>=0)az+=dt*3;
   zoom=Clamp(zoom*Exp(-Wheel*.111f),.16f,2.1f);
   real+=dt;sea.day=1;sea.Conditions(real,-.36f);if(sample!=null)sample.Pose(real);
   cam.orthographic=ortho!=0;Vector3 focus=pivot;
   if(ortho==0){
     var a=Quaternion.Euler(el,az,0);var dist=radius*(isCrew?2.02f:isAirframe?1.72f:1.285f)*zoom;
     View(focus+a*Vector3.forward*dist,focus,36);
   }else{
     var d=ortho==1?Vector3.right:ortho==2?Vector3.up:Vector3.forward;
     cam.transform.position=focus+d*radius*2;cam.transform.rotation=Quaternion.LookRotation(-d,ortho==2?Vector3.forward:Vector3.up);
     cam.orthographicSize=radius*(isCrew?.79f:ortho==2&&isAirframe?.58f:ortho==3&&!isAirframe?.22f:.41f)*zoom;
   }
 }
 partial void Tick(float dt){
    if(nextPhoto!=null){SaveRecon();nextPhoto=null;}
    fps=Lerp(fps,1/Max(.001f,Time.unscaledDeltaTime),.047f);noted-=dt;photoLight=Max(0,photoLight-dt*2);
    if(!TouchMode&&Down(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
    if(Down(KeyCode.B))sound.Volume((sound.music+1)%3);
    if(Down(KeyCode.U)){muted=!muted;PlayerPrefs.SetInt("silent",muted?1:0);}
    if(mapOpen){BoardTick(dt);return;}
    if((mode==Mode.Air||mode==Mode.Fleet||mode==Mode.Home)&&Down(KeyCode.M)&&!settings&&!help){
       ShowBoard();return;
    }
    if(mode==Mode.Fleet){FleetTick(dt);return;}
    if(mode==Mode.Intro){
       if(Down(KeyCode.Escape))Menu();else IntroTick(dt);
       sound.Mix(muted,paused,(int)mode,0,0,0);
       if(mode==Mode.Intro)sound.Storm(stormPower,storyTime);
       sound.Score((int)mode,storyTime,paused,false,false,false,false,dt);
       return;
    }
    if(Down(KeyCode.Escape)){
      if(settings||help||mapOpen){settings=help=mapOpen=false;}
      else if(mode==Mode.Home){if(menuPage!=0)menuPage=0;else settings=true;}
      else if(mode==Mode.Air){paused=!paused;Lock(!paused);}
      else Menu();
    }
    if(mode==Mode.Home){
       if(!settings&&!help){
         if(Down(KeyCode.Return))Depart(false);
         if(Down(KeyCode.Alpha1))SelectMission(3);
         if(Down(KeyCode.Alpha2))SelectMission(1);
         if(Down(KeyCode.Alpha3))SelectMission(2);
         if(Down(KeyCode.Alpha4))SelectMission(0);
         if(Down(KeyCode.RightArrow))SelectMission(chronology[(Slot+1)%4]);
         if(Down(KeyCode.LeftArrow))SelectMission(chronology[(Slot+3)%4]);
       }
    }else if(mode==Mode.Air){
       if(Down(KeyCode.P)&&!settings&&!help){paused=!paused;Lock(!paused);}
       if(Down(KeyCode.F1)){help=!help;paused=help;Lock(!help);}
       if(Down(KeyCode.Tab))hide=!hide;
       if(!paused&&develop>0){develop=Max(0,develop-dt);sea.paper=S(0,1.72f,develop);cam.fieldOfView=54+8*sea.paper;}
       else if(!paused){if(mission==0)Air(dt);else HistoryStep(dt,true);Dispatch(dt);}
    }else if(mode==Mode.Showcase){MuseumUpdate(dt);}
    else if(mode==Mode.Film){
       if(Down(KeyCode.Space)||Down(KeyCode.P)){paused=!paused;filmBar=3;}
       if(Down(KeyCode.LeftArrow))filmTime=Max(0,filmTime-5);
       if(Down(KeyCode.RightArrow))filmTime=Min(length-.1f,filmTime+5);
       if(filmTime<.01f)filmBar=0;
       else if(!guiTest&&(Abs(AX)>.08f||Abs(AY)>.08f))filmBar=2.5f;
       filmBar-=dt;if(!paused)filmTime+=dt;
       if(filmTime>=length){Menu();return;}Frame(filmTime);
    }
    sound.Mix(muted,paused,(int)mode,f.rpm,contact?t:0,filmTime);
    sound.Score((int)mode,filmTime,paused,contact&&!dead&&!departure,false,callTimer>0,mapOpen,dt);
 }
 void SaveRecon(){
    var dir=Path.Combine(Application.persistentDataPath,"Recon");Directory.CreateDirectory(dir);
    var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
    var rot=cam.transform.rotation;var p=cam.transform.position;var fov=cam.fieldOfView;
    cam.transform.SetPositionAndRotation(f.pos+f.forward*6,Quaternion.LookRotation(Target-f.pos));cam.fieldOfView=17;cam.targetTexture=rt;cam.Render();
    var img=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);RenderTexture.active=rt;img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);RenderTexture.active=null;
    File.WriteAllBytes(Path.Combine(dir,nextPhoto+".png"),img.EncodeToPNG());Destroy(img);cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);cam.fieldOfView=fov;cam.transform.SetPositionAndRotation(p,rot);
 }
 // In offscreen showcase renders there is no window to composite IMGUI into.
 // Draw the same UI primitives directly into the camera target, after the final image effect.
 void ProofStart(Texture tex,Color color){
    proofInk.mainTexture=tex;proofInk.SetPass(0);GL.Begin(GL.QUADS);
    GL.Color(QualitySettings.activeColorSpace==ColorSpace.Linear?color.linear:color);
 }
 void ProofVertex(Vector2 uv,float x,float y){GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);}
 void ProofText(string str,float x,float y,float width,float size,Color color,int align,Font font,bool bold){
    int sz=Max(1,RoundToInt(size*scale));var style=bold?FontStyle.Bold:FontStyle.Normal;
    font.RequestCharactersInTexture(str,sz,style);
    float len=0;CharacterInfo ci;
    foreach(char ch in str)if(font.GetCharacterInfo(ch,out ci,sz,style))len+=ci.advance/scale;
    x+=align==1?(width-len)*.5f:align==2?width-len:0;
    y+=size*.36f;
    ProofStart(font.material.mainTexture,color);
    foreach(char ch in str)if(font.GetCharacterInfo(ch,out ci,sz,style)){
      float l=x+ci.minX/scale,r=x+ci.maxX/scale,top=y-ci.maxY/scale,bt=y-ci.minY/scale;
      ProofVertex(ci.uvTopLeft,l,top);ProofVertex(ci.uvTopRight,r,top);
      ProofVertex(ci.uvBottomRight,r,bt);ProofVertex(ci.uvBottomLeft,l,bt);x+=ci.advance/scale;
    }
    GL.End();
 }
 void Box(float x,float y,float W,float H,Color c,Texture tex=null){
    if(guiTest){
       if(!proofImage)proofImage=Hangar.ShaderMat("ProofImage");
       proofImage.mainTexture=tex?tex:Texture2D.whiteTexture;proofImage.SetPass(0);GL.Begin(GL.QUADS);
       GL.Color(QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);
       ProofVertex(Vector2.up,x,y);ProofVertex(Vector2.one,x+W,y);ProofVertex(Vector2.right,x+W,y+H);ProofVertex(Vector2.zero,x,y+H);
       GL.End();return;
    }
    GUI.color=c;GUI.DrawTexture(new Rect(x,y,W,H),tex?tex:Texture2D.whiteTexture);GUI.color=Color.white;
 }
 void Line(float x,float y,float a,float b,Color c,float thick=1.45f){
    float angle=Atan2(b-y,a-x)*Rad2Deg,len=Vector2.Distance(new Vector2(x,y),new Vector2(a,b));
    if(guiTest){
       GL.PushMatrix();GL.MultMatrix(Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one));
       Box(0,0,len,thick,c);GL.PopMatrix();return;
    }
    // Compose the line transform in GUI units. RotateAroundPivot converts
    // the pivot twice when our safe-area UI is scaled on a phone.
    var m=GUI.matrix;GUI.matrix=m*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one);
    Box(0,0,len,thick,c);GUI.matrix=m;
 }
 void Ring(float x,float y,float radius,Color c,bool filled=false){Box(x-radius,y-radius,radius*2,radius*2,c,filled?dotDisc:hoop);}
 Vector2 mouse=>guiTest?new Vector2(-1,-1):Event.current.mousePosition;
 void Label(string text,float x,float y,float width,float size,Color c,int align=0,Font font=null,bool bold=false,bool shadow=false){
    if(guiTest){
       if(shadow)ProofText(text,x+1,y+2,width,size,Alpha(ink,.89f*c.a),align,font?font:sans,bold);
       ProofText(text,x,y,width,size,c,align,font?font:sans,bold);return;
    }
    GUIStyle sty=new GUIStyle(GUI.skin.label){font=font?font:sans,fontSize=RoundToInt(size),alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,wordWrap=false,clipping=TextClipping.Overflow,padding=new RectOffset(0,0,0,0)};
    if(shadow){sty.normal.textColor=Alpha(ink,.89f);GUI.Label(new Rect(x+1,y+2-size,width,size*2),text,sty);}
    sty.normal.textColor=c;GUI.Label(new Rect(x,y-size,width,size*2),text,sty);
 }
 bool Tap(Rect a){
   if(guiTest||skipUiFrame==Time.frameCount)return false;
   if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&a.Contains(mouse)){Event.current.Use();return true;}return false;
 }
 bool Btn(string str,float x,float y,float W,float H,bool hot=false,int size=19){
    var b=new Rect(x,y,W,H);bool hover=b.Contains(mouse);
    Box(x,y,W,H,hot?(hover?new Color(1,.77f,.45f):amber):hover?Alpha(aqua,.22f):Alpha(ink,.75f));
    if(!hot){Box(x,y,W,1,Alpha(light,.4f));Box(x,y+H-1,W,1,Alpha(light,.21f));}
    Label(str,x,y+H*.5f,W,size,hot?ink:paper,1,null,hot);return Tap(b);
 }
 void Backdrop(){Box(0,0,w,h,new Color(.012f,.037f,.052f,.71f));}
 void Mark(float x,float y){
   Ring(x,y,23,amber);Ring(x,y,13,Alpha(amber,.71f));Box(x-32,y-1,64,2,amber);Box(x-1,y-27,2,13,amber);Box(x-1,y+14,2,13,amber);
   Ring(x,y,4,amber,true);
 }
 
 void Panel(){
   Backdrop();float x=w*.5f-421,y=h*.5f-332;
   Box(x,y,842,664,Alpha(ink,.975f));Box(x,y,6,664,amber);
   Label(help?mode==Mode.Fleet?"岗位与操纵":"飞行与任务":"画面与声音",x+53,y+64,460,39,paper,0,serif,true);
   if(Btn("返回   Esc",x+650,y+36,145,50))help=settings=false;
   if(help){
    string[,] rows={{"鼠标 / 右键 / C","指向希望飞往的方向，机头跟随白圈。右键放大，按住 C 环视。"},{"W / S · 滚轮","增减油门。甲板起飞加至满油门，离舰后保持爬升。"},{"A / D · Q / E · ↑ / ↓","左滚 / 右滚，方向舵，拉杆 / 推杆。Shift 短时加力。"},{"G · F · H","起落架、襟翼、俯冲减速板。离舰后及时收轮和襟翼。"},{"左键 · R · 空格","机枪或机炮、成对发射火箭、投放主挂载或侦察摄影。"},{"V · X · M","切换尾追、座舱、仪表。X 指向大和号，M 打开战术膝板。"},{"Y · T · J","切换托管、改变仿真速度、离舰后跳到接敌点。"},{"P · Tab · F11 · U / B","暂停、隐藏界面、全屏、静音 / 配乐。Esc 打开菜单。"},{"F4U / SB2C","压制防空或俯冲轰炸。投弹预测环为可关闭的辅助显示。"},{"TBM / F6F","15–75 m 低空平飞投雷，或对正目标在 2.55 km 内摄影。"}};
    if(TouchMode){
       rows=new string[,]{{"飞行方向","拖动屏幕中部指向目标，或推动左侧摇杆直接拉杆与横滚。"},{"出发","上拉最左侧油门至 100%，等待甲板引导员发出放飞信号。"},{"离舰之后","轻拉起爬升，收起落架和襟翼。托管会自动执行。"},{"舰艏视角","从第一架起飞到最后一架离舰均可观看，点返回继续操纵。"},{"视角 / 环视","点视角切换。按住环视并滑动，松手回正。"},{"攻击","按住开火扫射，点火箭或投弹。低空平飞时投雷。"},{"托管 / 接手","托管时可看航线，点接手手动飞行。"},{"航渡 / 接敌","点击倍速改变时间流速，点接敌可略过巡航。"},{"膝板","在地图中点选单位、岗位，或浏览其他海域。"},{"图鉴","单指旋转模型，双指捏合放大或缩小。"}};
    }
    if(mode==Mode.Fleet)rows=WatchHelp();
    for(int j=0;j<rows.GetLength(0);j++){
     float t=y+138+47*j;Box(x+54,t-23,737,1,Alpha(light,.13f));Label(rows[j,0],x+54,t,244,18,amber,0,null,true);Label(rows[j,1],x+263,t,535,16,light);
    }
    Label(mode==Mode.Fleet?"选择任务岗位即可接管。同一海域内换人时，原单位的弹药、航速和损伤都会保留。":TouchMode?"左侧拉动油门，圆盘控制俯仰与横滚。滑动空白处指向，按住环视拖动视线。":"战斗阶段压缩时间。个人任务与舰队的历史结局分别结算。",x+53,y+624,740,16,aqua);
   }else{
     string[] title={"渲染质量","天气","显示","辅助标记","声音","配乐   B","动态模糊"};
     string[][] opts={new[]{"性能","均衡","精细"},new[]{"史料天气","晴朗","风雨"},new[]{"窗口","全屏","4K"},new[]{"关闭","开启"},new[]{"静音","开启"},new[]{"关闭","轻柔","标准"},new[]{"关闭","轻微","标准"}};
     int[] sel={sea.level,sea.weather,Screen.width>=3840?2:Screen.fullScreen?1:0,guide?1:0,muted?0:1,sound.music,sea.shutter};
     if(TouchMode){title[2]="帧率";opts[2]=new[]{"自适应","30 帧","60 帧"};sel[2]=sea.phone.cadence;title[5]="配乐";}
     for(int i=0;i<opts.Length;i++){
       float ty=y+128+i*59;Label(title[i],x+55,ty,180,21,paper);
       for(int j=0;j<opts[i].Length;j++)if(Btn(opts[i][j],x+232+186*j,ty-24,170,50,sel[i]==j)){
         if(i==0){sea.Quality(j);PlayerPrefs.SetInt("quality",j);}
         if(i==1)sea.weather=j;
         if(i==2&&TouchMode)sea.phone.Adjust(j);
         else if(i==2){if(j==0)Screen.SetResolution(1600,900,FullScreenMode.Windowed);else if(j==1)Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);else Screen.SetResolution(3840,2160,FullScreenMode.FullScreenWindow);}
         if(i==3){guide=j==1;PlayerPrefs.SetInt("guide",j);}
         if(i==5)sound.Volume(j);
         if(i==6){sea.Shutter(j);PlayerPrefs.SetInt("motionBlur",j);}
         if(i==4){muted=j==0;PlayerPrefs.SetInt("silent",muted?1:0);}
       }
     }
     Label(SystemInfo.graphicsDeviceName+"    /    "+Screen.width+" × "+Screen.height+"    /    "+RoundToInt(fps)+" FPS",x+55,y+537,745,18,aqua);
     Label(TouchMode?"自适应会根据帧耗调整分辨率。性能档目标 30 帧，其他档目标 60 帧。":"均衡与精细启用五频带波谱、环境光遮蔽和海面屏幕空间反射。",x+55,y+584,740,17,light);
     Label(TouchMode?"均衡与精细保留环境光遮蔽。精细档增加近舰水面反射。":"性能档使用较少波分量和云层采样，适合低功耗显卡。",x+55,y+618,745,17,light);
   }
 }
 void Catalog(){
   Box(0,0,w,173,Alpha(ink,.81f),fadeTop);Box(0,h-199,w,199,Alpha(ink,.76f),fadeBottom);
   if(Btn("‹   返回",52,40,120,50))Menu();
   Label("模型档案     /     "+(modelNo+1).ToString("00")+"   —   49",206,65,384,19,light);
   string[] groups={"飞机","日方突击队","美方航母","警戒与搜索","舰员","历史机型","其他舰船"};int[] starts={0,6,16,28,35,38,42,49};
   for(int j=0;j<7;j++)if(Btn(groups[j],w-1026+j*139,40,129,46,modelNo>=starts[j]&&modelNo<starts[j+1],17))Pick(starts[j]);
   if(Btn("‹",48,h/2-42,62,84,false,33))Pick(modelNo-1);
   if(Btn("›",w-110,h/2-42,62,84,false,33))Pick(modelNo+1);
   Label(ExhibitTitle(),62,h-100,680,37,paper,0,serif,true);
   Label(isCrew?"206 块骨骼层级    /    关节联动":"拖动旋转    /    滚轮缩放    /    方向键切换",63,h-50,660,18,light);
   string[] viewList={"透视","侧视","俯视","正视"};
   for(int j=0;j<4;j++)if(Btn(viewList[j],w-585+j*131,h-99,118,48,ortho==j,18)){ortho=j;zoom=1;spin=0;}
 }
 IEnumerator UICheck(){
   string path=Switch("showcase");Directory.CreateDirectory(path);
   guiTest=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   guiTest.Create();cam.targetTexture=guiTest;cam.enabled=false;proofInk=new Material(sans.material);
   yield return new WaitForSecondsRealtime(1);
   foreach(string n in new[]{"home","help","gallery","crew","visor","sailor","pilotface","deck","flight","panel","title","chapter","film","credits","story2","story7","story10","story11","story12","story15","story19","story20","story21","story22","story26","story31","story35","history","doolittle","B25","tokyo","rabaul","pearlStart","pearl","japan","score","jet","maru","trainer"}){
      if(n=="help")help=true;
      if(n=="gallery"){help=false;Museum(6);}
      if(n=="crew")Pick(35);
      if(n=="visor"){zoom=.25f;el=1.4f;az=16; pivot=Vector3.up*1.59f;}
      if(n=="sailor"){Pick(37);zoom=.264f;el=1.4f;az=-29;pivot=Vector3.up*1.57f;}
      if(n=="pilotface"){Pick(35);zoom=.31f;el=-2;az=3;pivot=Vector3.up*1.57f;}
      if(n=="deck"){type=0;Launch(false);}
      if(n=="flight")Launch(true,true);
      if(n=="panel")view=2;
      if(n=="title"){Cinema();filmTime=2;filmBar=0;}
      if(n=="chapter")filmTime=41;
      if(n=="film")filmTime=92;
      if(n=="credits")filmTime=166;
      if(n.StartsWith("story")){
         if(mode!=Mode.Intro)Intro();
         Drama(float.Parse(n.Substring(5)));
      }
      if(n=="history"){Menu();SelectMission(1);}
      if(n=="doolittle")Launch(false);
      if(n=="B25")view=1;
      if(n=="pearlStart"){SelectMission(3);Launch(false);}
      if(n=="tokyo"||n=="rabaul"||n=="pearl"){
         SelectMission(n=="tokyo"?1:n=="rabaul"?2:3);Launch(true,true);
         f.pos.z=-1000;f.pos.y=mission==1?292:mission==2?130:74;HistoryStep(.01f,false);
      }
      if(n=="japan")view=1;
      if(n=="score"){mode=Mode.Report;result="本次行动结束";paused=false;}
      if(n=="jet")Museum(38);
      if(n=="maru")Pick(44);
      if(n=="trainer")Pick(41);
      yield return null;yield return null;yield return new WaitForEndOfFrame();
      var tx=new Texture2D(guiTest.width,guiTest.height,TextureFormat.RGB24,false);
      var before=RenderTexture.active;bool srgb=GL.sRGBWrite;
      cam.Render();RenderTexture.active=guiTest;
      GL.sRGBWrite=guiTest.sRGB;GL.PushMatrix();
      try{
         UISize(guiTest.width,guiTest.height);GL.LoadPixelMatrix(0,w,h,0);
         GL.Clear(true,false,Color.clear);DrawUI();
      }finally{GL.PopMatrix();GL.sRGBWrite=srgb;}
      tx.ReadPixels(new Rect(0,0,guiTest.width,guiTest.height),0,0);RenderTexture.active=before;
      File.WriteAllBytes(Path.Combine(path,n+".png"),tx.EncodeToPNG());Destroy(tx);
   }
   cam.targetTexture=null;Destroy(proofInk);guiTest.Release();Destroy(guiTest);
   Application.Quit();
 }
}
