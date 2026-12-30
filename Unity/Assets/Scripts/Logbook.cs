using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie {
 int mission;
 static readonly int[] chronology={3,1,2,0};
 int Slot=>System.Array.IndexOf(chronology,mission);
 static readonly string[] opTitles={"天一号作战","杜立特空袭东京","拉包尔空袭","珍珠港突袭"};
 static readonly string[] opDates={"1945. 04. 07","1942. 04. 18","1943. 11. 02","1941. 12. 07"};
 static readonly string[] opSmall={"东海    /    坊之岬","东京湾    /    本州","辛普森港    /    新不列颠","福特岛    /    瓦胡岛"};
 static readonly string[] opTag={"OPERATION TEN-GO","DOOLITTLE RAID","SIMPSON HARBOR","PEARL HARBOR"};
 static readonly string[] extraPlane={"","B-25B   米切尔","B-25D   米切尔","B5N2   九七式舰攻"};
 static readonly string[] otherAction={"","大黄蜂号  CV-8    /    短距起飞与轰炸","陆航编队    /    港湾低空突击","赤城号    /    第一波鱼雷攻击"};
 string HeadingPlane=>mission==0?planeName[type]:extraPlane[mission];
 Color pen=new Color32(34,49,58,255),seal=new Color32(152,55,38,255),linen=new Color32(241,228,196,255);
 Font writing;
 Texture2D fibre;
 Rig illustration;
 void InitPage(){
    writing=TouchMode?sans:Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","FangSong","SimSun","Microsoft YaHei UI"},36);
    int n=512;
    fibre=new Texture2D(n,n,TextureFormat.RGBA32,true);
    var pix=new Color32[n*n];var random=new System.Random(71);
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
       int v=(int)(random.Next(-5,6)+9*PerlinNoise(.031f*x,.051f*y)+8*PerlinNoise(.082f*x,.048f*y));
       pix[x+y*n]=new Color32((byte)(228+v),(byte)(216+v),(byte)(188+v),255);
    }
    fibre.SetPixels32(pix);fibre.Apply(true,true);
 }
 void SelectMission(int n){
    if(mission==n)return;
    mission=n;
    if(illustration!=null){Destroy(illustration.obj);illustration=null;}
 }
 string PlaneKey=>mission==1?"b25b":mission==2?"b25d":mission==3?"kate":typeId[type];
 void LogbookScene(float u){
    sea.paper=1;sea.day=.72f;
    if(mission==0&&type==0){
       if(illustration!=null)illustration.obj.SetActive(false);
       backup.obj.SetActive(true);Home(2.1f+u*.113f);return;
    }
    foreach(var s in fleet)s.obj.SetActive(false);
    backup.obj.SetActive(false);sea.Conditions(3+u*.22f);
    if(illustration==null||illustration.obj.name!=PlaneKey){
       if(illustration!=null)Destroy(illustration.obj);
       illustration=new Rig(Hangar.Get(PlaneKey));illustration.Pose(2,false,0,true,0,0,0,true);illustration.Gear(1,0);
    }
    var a=illustration;a.obj.SetActive(true);a.t.SetPositionAndRotation(new Vector3(0,155,0),Quaternion.Euler(-6,16,18));
    float factor=mission==1||mission==2?1.67f:1.22f;
    Vector3 p=a.t.position+factor*new Vector3(-13.65f,5.3f,-17.7f);
    Vector3 side=Vector3.Cross(Vector3.up,(a.t.position-p)).normalized;
    View(p,a.t.position-side*(3.93f*factor),37.5f+Sin(.14f*u)*.6f,-3);
 }
 void Depart(bool ai,bool skip=false){
    if(briefing)return;
    if(UseBriefing){StartCoroutine(Briefing(opTitles[mission],opDates[mission],FlightPreparation(ai,skip)));return;}
    GoFlying(ai,skip);
 }
 void GoFlying(bool ai,bool skip){
    Launch(ai,skip);if(mission==0)Air(.002f,false);else HistoryStep(.002f,false);
    develop=1.78f;sea.paper=1;
 }
 bool Entry(string text,float x,float y,float width,float height,bool solid=false,int size=21){
    Rect rect=new Rect(x,y,width,height);bool over=rect.Contains(mouse);
    if(solid)Box(x,y,width,height,over?seal:pen);
    else{
       if(over)Box(x,y,width,height,Alpha(seal,.12f));
       Line(x,y+height,x+width,y+height-.6f,Alpha(pen,.47f),1);
    }
    Label(text,x+1,y+height/2,width-2,size,solid?linen:over?seal:pen,1,writing,true);
    return Tap(rect);
 }
 void HomeUI(){
    if(!fibre)InitPage();
    float x=84,y=h*.5f-423;
    Box(0,0,w*.71f,h,Alpha(linen,.89f),shade);
    for(int k=0;k<20;k++)Line(45,y+62+k*43,w-50,y+62+k*43,Alpha(pen,.08f),1);
    Line(59,0,59,h,Alpha(seal,.39f));Line(64,0,64,h,Alpha(seal,.22f),.9f);
    for(int i=0;i<5;i++){float cy=79+(h-158)*i/4;Ring(26,cy,9,Alpha(pen,.36f),true);Ring(26,cy,7,pen,true);Ring(26,cy,11,Alpha(seal,.21f));}
    Label("太平洋飞行日志",x,y+40,430,32,pen,0,writing,true);
    Label("P I L O T ’ S   L O G     /    P A C I F I C",x+263,y+42,420,15,seal,0,latin,true);
    Line(x,y+70,w-78,y+70,Alpha(pen,.64f),1.75f);
    Label("VOL.  01     /     1941 — 1945",w-480,y+40,396,18,pen,2,latin,true);
    Label("历  史  行  动",x,y+116,220,19,seal,0,null,true);
    for(int i=0;i<4;i++){
       int j=chronology[i];float ty=y+142+i*55;
       var b=new Rect(x,ty,543,53);bool hot=b.Contains(mouse);
       if(j==mission||hot)Box(x,ty,543,53,Alpha(j==mission?seal:pen,j==mission?.115f:.06f));
       Color c=j==mission?seal:pen;
       Label((i+1).ToString("00"),x+12,ty+26,54,18,c,0,latin,true);
       Label(opDates[j],x+71,ty+26,154,20,c,0,latin);
       Label(opTitles[j],x+233,ty+26,275,26,c,0,writing,j==mission);
       if(j==mission){Ring(x+23,ty+25,19,Alpha(seal,.75f));Label("›",x+497,ty+25,30,26,seal,1);}
       if(Tap(b))SelectMission(j);
    }
    Label(HeadingPlane,x+2,y+411,442,32,pen,0,sans,true);
    if(mission==0){
       if(Entry("‹",x+421,y+383,48,47,false,27))type=(type+3)%4;
       if(Entry("›",x+486,y+383,48,47,false,27))type=(type+1)%4;
    }
    Label(mission==0?(type==3?"埃塞克斯号    /    晨间摄影侦察":"邦克山号  CV-17    /    408 km    /    "+jobs[type]):otherAction[mission],x+2,y+464,563,20,pen);
    if(Entry(mission==2||mission==0&&type==3?"开始任务     ›":"甲板出击     ›",x,y+506,265,63,true,26))Depart(false);
    if(Entry("全程托管",x+284,y+506,247,63,false,23))Depart(true);
    if(Entry("直达接敌空域",x,y+588,257,50))Depart(false,true);
    if(Entry("操纵说明",x+278,y+588,253,50))help=true;
    if(Entry("大和号纪录片   02′49″",x,y+665,259,52,false,20))Cinema();
    if(Entry("舰机与人员图鉴",x+278,y+665,253,52))Museum(0);
    if(Entry("海空接管",x,y+749,180,61,true,22))ShowBoard();
    if(Entry("重播序章",x+191,y+752,141,55,false,18))Intro();
    if(Entry("设置",x+340,y+752,89,55,false,18))settings=true;
    if(Entry("退出",x+439,y+752,92,55,false,18))Application.Quit();
    float rx=w-202;
    Ring(rx,y+178,55,Alpha(seal,.72f));Ring(rx,y+178,49,Alpha(seal,.67f));
    Label(mission==3?"日  方":"美  方",rx-51,y+167,102,20,seal,1,writing,true);
    Label("NO. 0"+(Slot+1),rx-51,y+192,102,14,seal,1,latin,true);
    Label(opSmall[mission],w-767,y+734,683,29,pen,2,writing,true);
    Label(opTag[mission],w-767,y+777,683,20,seal,2,latin,true);
 }
}
