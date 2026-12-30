using UnityEngine;
using static UnityEngine.Mathf;
using System;
public partial class Sortie{
 string LocalTime(float a){int seconds=(int)(a*3600);return (seconds/3600).ToString("00")+":"+((seconds/60)%60).ToString("00")+":"+(seconds%60).ToString("00");}
 Vector3 ScreenPos(Vector3 p){var a=cam.WorldToViewportPoint(p);return new Vector3(a.x*w,(1-a.y)*h,a.z);}
 void Icon(float x,float y,float r,Color c){
   Line(x,y-r,x+r,y,c,2.3f);Line(x+r,y,x,y+r,c,2.3f);Line(x,y+r,x-r,y,c,2.3f);Line(x-r,y,x,y-r,c,2.3f);
 }
 void Sight(){
    bool final=mission==0&&type!=3&&contact&&t>216;
    if(final){FilmText(t>=224?"14:23   /   大和号倾覆，弹药库爆炸":"14:20   /   大和号失去平衡",0,h*2.4f-192,58,Color.white,S(216,216.45f,t),4.5f,true);return;}
    Box(0,0,w,155,Alpha(ink,.84f),fadeTop);Box(0,h-143,w,143,Alpha(ink,.64f),fadeBottom);
    if(danger>0){Box(0,0,w,9,Alpha(crimson,danger));Box(0,h-8,w,8,Alpha(crimson,danger));}
    float cx=w*.5f,cy=h*.5f;
    string phase=deck?"甲板滑跑":!contact?"航渡":type==3?"搜索摄影":t<44?"第一波攻击":t<93?"重新集结":t<158?"第二波攻击":"最后攻击";
    if(TouchMode){
       float left=Max(31,px+18);
       Label(mission==0?phase+"  /  "+jobs[type]:opTitles[mission]+"  /  "+phase,left,py+38,479,23,paper,0,null,true,true);
       Label((auto?"托管":"手动")+"   ·   "+HeadingPlane+"  /  "+(mission==0?LocalTime(ClockHour):opDates[mission]),left,py+77,505,18,auto?amber:light,0,null,true,true);
    }else{
    Label(mission==0?phase+"    /    "+jobs[type]:opTitles[mission]+"   /   "+(deck?"起飞":departure?"撤离":contact?"突击":"航渡"),43,41,475,23,paper,0,null,true,true);
    Label((auto?"教官托管":"手动飞行")+"  ·  ×"+rates[rate]+"     "+(mission==0?LocalTime(ClockHour)+"   JST":opDates[mission]),44,78,470,17,auto?amber:light,0,null,true,true);
    Label(HeadingPlane,w-478,38,436,22,paper,2,null,true,true);
    Label(mission!=0?(mission==2?"机枪  "+f.rounds+"    ":"")+(mission==3?"鱼雷  ":"航弹  ")+f.bomb+"      命中  "+heavyHits:type==3?"有效摄影   "+photo:"机炮 / 机枪   "+f.rounds+(type==0?"      火箭   "+f.rockets:"")+(type==2?"      鱼雷   ":"      航弹   ")+f.bomb,w-588,76,545,17,paper,2,null,false,true);
    }
    for(int j=-6;j<=6;j++){
       float head=Repeat(f.yaw+205,360),bearing=Floor(head/5)*5+j*5,x=cx+DeltaAngle(head,bearing)*8.3f;
       bool major=RoundToInt(bearing)%15==0;Box(x,43,1.2f,major?16:8,light);
       if(major)Label(Repeat(bearing,360).ToString("000"),x-27,28,54,15,light,1,latin,true,true);
    }
    Box(cx-2,50,4,16,amber);Label(Repeat(f.yaw+205,360).ToString("000")+"°",cx-54,83,108,22,paper,1,latin,true,true);
    float r=Clamp(Remaining/1000,0,999);
    if(!deck&&view!=2){
      var dest=ScreenPos(Target);Vector3 dif=Target-f.pos;
      if(dest.z<0){dest.x=cx+Sign(DeltaAngle(f.yaw,Bearing(dif)))*w;dest.y=cy;}
      float tx=Clamp(dest.x,68,w-68),ty=Clamp(dest.y,119,h-163);
      if(guide){var c=contact?crimson:aqua;Icon(tx,ty,13,Alpha(ink,.75f));Icon(tx,ty,11,c);
        Label((mission!=0?HistoryLabel:contact?"大和":"航路点")+"   "+r.ToString("0.0")+" km",Clamp(tx-115,8,w-238),ty-29,230,17,paper,1,null,true,true);}
      if(type!=3&&guide&&contact&&f.bomb>0&&type!=2){
         var b=ScreenPos(f.BombPoint());if(b.z>0&&b.y<h-110){Ring(b.x,b.y,23,amber);Box(b.x-3,b.y-3,6,6,amber);}
      }
    }
    if(view!=2&&!dead){
      Vector3 aim=ScreenPos(f.pos+Aim*1350),p=ScreenPos(f.pos+f.forward*1030);
      if(aim.z>0&&view==0&&!deck){Ring(Clamp(aim.x,20,w-20),Clamp(aim.y,90,h-90),23,Alpha(ink,.75f));Ring(Clamp(aim.x,20,w-20),Clamp(aim.y,90,h-90),21,paper);}
      if(p.z>0&&!deck&&Abs(lookX)<7){
        Color c=view==1?amber:paper;Ring(p.x,p.y,13,c);Box(p.x-2,p.y-2,4,4,c);Box(p.x-28,p.y,14,1.8f,c);Box(p.x+14,p.y,14,1.8f,c);Box(p.x,p.y+14,1.8f,11,c);
        if(type==3){Ring(p.x,p.y,h*.174f,light);}
      }
    }
    if(TouchMode){
       float bx=w*.5f-335,y0=h-99;
       if(!launchWatch){
          Box(bx,y0,670,88,Alpha(ink,.63f));
          Label(RoundToInt(f.ias*3.6f)+" km/h       "+RoundToInt(Max(0,f.pos.y))+" m       "+RoundToInt(f.throttle*100)+"%       "+f.load.ToString("0.0")+" G",bx,y0+25,670,24,paper,1,latin,true,true);
          string ammo=mission!=0?"挂载 "+f.bomb:type==3?"照片 "+photo:"机炮 "+f.rounds+(type==0?"   火箭 "+f.rockets:"")+"   挂载 "+f.bomb;
          Label((gear>.98f?"":"轮 ↓   ")+(f.flaps?"襟翼 "+RoundToInt(flap)+"°    ":"")+ammo+"      机体 "+RoundToInt(Clamp01(f.hp)*100)+"%    燃油 "+RoundToInt(f.fuel*100)+"%",bx,y0+63,670,18,aqua,1,null,true,true);
          if(f.stall&&!deck)Label("失速   ·   降低迎角，增加油门",cx-320,cy-159,640,26,amber,1,null,true,true);
          if(deck)Label(auto?"编队依次放飞":"将左侧油门推至顶部，保持至离舰",cx-355,y0-35,710,22,paper,1,null,true,true);
          else if(noted>0&&note.IndexOf(" · ")<0&&note.Length<22)Label(note,cx-390,y0-35,780,21,paper,1,null,true,true);
          if(callTimer>0)Label(callText,cx-405,y0-76,810,23,paper,1,null,true,true);
       }else Label("舰艏观测    /    VF-84    ·    "+FloorToInt(LaunchClock)+" s",cx-355,h-63,710,24,paper,1,null,true,true);
    }else{
    if(view!=2){
      float y=h-122;
      Box(39,y,468,84,Alpha(ink,.77f));
      Label("IAS     km/h",59,y+20,125,14,light,0,latin);Label("ALT     m",199,y+20,113,14,light,0,latin);Label("THR",342,y+20,83,14,light,0,latin);Label("G",439,y+20,75,14,light,0,latin);
      Label((f.ias*3.6f).ToString("000"),56,y+53,125,39,paper,0,latin,true);Label(Max(0,f.pos.y).ToString("000"),197,y+53,127,39,paper,0,latin,true);
      Label((f.throttle*100).ToString("0")+"%",339,y+53,90,26,paper,0,latin,true);Label(f.load.ToString("0.0"),437,y+53,80,26,paper,0,latin,true);
      Label("迎角 "+f.aoa.ToString("0.0")+"°    "+(gear>.98f?"":"起落架 ↓    ")+(f.flaps?"襟翼 "+RoundToInt(flap)+"°    ":"")+(f.brake?"减速板    ":"")+"发动机 "+RoundToInt(f.rpm)+" rpm",42,h-20,628,15,paper,0,null,false,true);
    }
    Label("机体   "+RoundToInt(Max(0,f.hp)*100)+"%    /    燃油   "+RoundToInt(f.fuel*100)+"%",w-388,h-89,341,18,paper,2,null,true,true);
    Box(w-298,h-66,251,4,Alpha(ink,.55f));Box(w-298,h-66,251*Max(f.hp,0),4,f.hp<.32f?crimson:aqua);
    Label("F1 操纵     M 航图     Y 托管     V 视角     P 暂停",w-545,h-31,498,17,paper,2,null,false,true);
    if(f.stall&&!deck)Label("失速   ·   降低迎角，增加油门",cx-320,cy-159,640,25,amber,1,null,true,true);
    if(noted>0)Label(note,cx-475,h-133,950,19,paper,1,null,true,true);
    if(!contact&&!deck&&guide)Label("T  调整速度     ·     J  直达接敌点",cx-288,h-60,576,18,amber,1,null,true,true);
    if(callTimer>0)Label(callText,cx-443,h-181,886,22,paper,1,null,true,true);
    if(CanWatchLaunch&&!contact)Label(launchWatch?"F3 / V  返回     ·     Y  接手":"F3  舰艏固定机位",w-482,h-121,436,17,amber,2,null,true,true);
    }

    if(photoLight>0)Box(0,0,w,h,Alpha(Color.white,photoLight));
 }
 void Chart(){
    float x=w*.5f-412,y=h*.5f-317;
    Box(x,y,824,634,Alpha(ink,.956f));Label(contact?"接敌空域    /    相对位置":"海上航线    /    大圆航段",x+38,y+47,610,25,paper,0,null,true);
    Label("M 关闭",x+638,y+47,147,17,aqua,2);
    for(int i=0;i<13;i++)Box(x+55+i*59,y+91,1,412,Alpha(light,.13f));
    for(int i=0;i<8;i++)Box(x+55,y+91+i*59,709,1,Alpha(light,.13f));
    if(!contact){
       var start=new Vector2(x+505,y+436);var end=new Vector2(x+346,y+150);
       Line(start.x,start.y,end.x,end.y,light,1.4f);
       var pt=Vector2.Lerp(start,end,travel/range);Ring(pt.x,pt.y,8,aqua,true);
       Icon(start.x,start.y,11,amber);Icon(end.x,end.y,11,crimson);
       Label("CV-17   27°10′ N   129°30′ E",x+283,y+470,446,18,light,1);
       Label("战报目标区   30°48′ N   128°53′ E",x+98,y+119,497,18,paper,1);
       Label("剩余  "+(Remaining/1000).ToString("0.0")+" km",x+58,y+527,330,19,aqua);
    }else{
       var center=fleet[0].t.position;float z=Max(2700,Remaining)*1.16f;
       foreach(var a in fleet)if(a.live){Vector3 pos=(a.t.position-center)*193/z;float cx=x+410+pos.x,cy=y+294-pos.z;Icon(cx,cy,a.index==0?12:6,crimson);Label(a.name,cx+9,cy+1,102,14,light);}
       Vector3 self=(f.pos-center)*193/z;Ring(x+410+self.x,y+294-self.z,7,aqua,true);Line(x+410+self.x,y+294-self.z,x+410+self.x+f.forward.x*23,y+294-self.z-f.forward.z*23,aqua);
       Label("本机 / 蓝色     日舰 / 红色    ·    上方为编队初始航向",x+56,y+537,654,16,aqua);
    }
    Label("云底 "+RoundToInt(sea.cloud)+" m    风速 "+sea.wind.ToString("0.0")+" m/s    能见度 "+(sea.visibility/1000).ToString("0.0")+" km    有效波高 "+sea.waves.significant.ToString("0.00")+" m    峰值周期 "+sea.waves.peak.ToString("0.0")+" s",x+55,y+579,725,16,light);
 }
 void Postflight(){
    if(!fibre)InitPage();
    Backdrop();float x=w*.5f-360,y=h*.5f-261;
    Box(x+10,y+10,720,522,Alpha(ink,.45f));Box(x,y,720,522,Color.white,fibre);
    Box(x,y,720,5,seal);
    for(int i=0;i<10;i++)Line(x+25,y+65+43*i,x+690,y+65+43*i,Alpha(pen,.085f),1);
    Label(paused?"暂停飞行":result,x+42,y+75,628,39,pen,0,writing,true);
    Label(opDates[mission],x+409,y+71,262,23,seal,2,latin,true);
    Label(opTitles[mission]+"    /    "+HeadingPlane+(mission==0?"    /    "+jobs[type]:""),x+43,y+139,636,21,pen);
    string score=mission!=0?"主挂载命中   "+heavyHits+"          机体状况   "+RoundToInt(100*Clamp01(f.hp))+"%":type==3?"有效照片   "+photo:"命中记录   "+hitCount+"      主挂载命中   "+heavyHits+"      突击   "+sorties+" 次";
    Label(score,x+44,y+187,640,20,seal);
    Label(paused?"按 Y 可在飞行中交接控制权。":dead?"本次架次结束。可以从起点或接敌空域再次出击。":mission!=0?"本次架次结束。个人战果仅记录本次模拟。":type==3?"侦察窗口结束，航迹交接给后续机群。":"14:23   大和号沉没。个人战果单独记录。",x+44,y+236,646,18,pen);
    if(paused){
       if(Entry("继续飞行",x+42,y+285,310,59,true)){paused=false;Lock(true);}
       if(Entry("操纵说明",x+364,y+285,310,59))help=true;
       if(Entry("画面与声音",x+42,y+355,310,53))settings=true;
       if(Entry("重新出击",x+364,y+355,310,53))Depart(auto);
    }else{
       if(Entry("再次出击",x+42,y+285,310,59,true))Depart(auto);
       if(Entry("从接敌点开始",x+364,y+285,310,59))Depart(auto,true);
       if(Entry("观看大和号纪录片",x+42,y+355,632,53))Cinema();
    }
    if(Entry("返回飞行日志    /    选择历史行动",x+42,y+421,632,58))Menu();
 }
 // Coordinates follow the 3840 x 2160 master in film/titles.py.
 static readonly float[] chapterAt={5,22,28,34,40,82,92,128,140,152};
 static readonly string[] chapterText={
   "04.06    15:20     德山外海   /   第二舰队出航","04.06    夜间     丰后水道   /   潜艇接触",
   "04.07    清晨     九州以南   /   E13A1 零式水上侦察机","04.07    上午     美军侦察机接力跟踪","04.07    10:06     邦克山号   /   第 84 战斗机中队起飞",
   "04.07    12:30     九州西南   /   机群抵达目标海域","04.07    12:37     第一轮空袭","04.07    13:33     后续空袭   /   进水加剧",
   "04.07    14:05     矢矧号沉没","04.07    14:23     倾覆与爆炸"
 };
 static readonly Color filmGold=new Color32(244,194,122,255);
 static float FadeCue(float u,float a,float b,float rise,float fall){
   if(u<a||u>=b)return 0;
   return Min(Clamp01((u-a)/rise),fall>0?Clamp01((b-u)/fall):1);
 }
 void FilmText(string str,float x,float y,float size,Color c,float fade,float outline,bool center=false,Font font=null,bool bold=false){
   if(fade<=0)return;
   float z=1f/2.4f,xx=center?0:x*z,yy=y*z,ww=w-xx,fs=size*z,d=Max(1/scale,outline*z);
   int align=center?1:0;
   Label(str,xx+1.25f,yy+1.65f,ww,fs,Alpha(Color.black,.5f*fade),align,font,bold);
   if(outline>0)for(int i=0;i<8;i++){
       float angle=i*PI*.25f;
       Label(str,xx+Cos(angle)*d,yy+Sin(angle)*d,ww,fs,Alpha(Color.black,.67f*fade),align,font,bold);
   }
   Label(str,xx,yy,ww,fs,Alpha(c,fade),align,font,bold);
 }
 void FilmPanel(){
    float u=filmTime,z=1f/2.4f;
    if(u<4.82f){
       FilmText("大和号的最后航程",172,466,165,new Color32(251,244,232,255),FadeCue(u,.18f,4.82f,.61f,.66f),1.4f,false,serif,true);
       FilmText("天 一 号 作 战     /     1945. 04. 06 — 07",191,282,49,Color.white,FadeCue(u,.21f,4.75f,.73f,.64f),1);
       Box(192*z,607*z,244*z,8*z,Alpha(filmGold,FadeCue(u,.15f,4.73f,.45f,.61f)));
    }
    for(int j=0;j<chapterAt.Length;j++){
       float a=chapterAt[j],fade=FadeCue(u,a+.15f,a+4.1f,.43f,.48f);
       if(fade<=0)continue;
       FilmText(chapterText[j],200,146,48,Color.white,fade,3);
       Box(167*z,119*z,8*z,55*z,Alpha(filmGold,fade));
    }
    for(int j=0;j<cues.Length;j++)if(u>=begins[j]&&u<ends[j])
       FilmText(cues[j],0,h*2.4f-192,66,Color.white,FadeCue(u,begins[j],ends[j],.085f,.11f),4.5f,true);
    if(u>=163.55f){
       Box(0,0,w,h,Alpha(new Color32(7,17,22,255),FadeCue(u,163.55f,169,1.3f,0)));
       float mid=h*1.2f;
       FilmText("行动记录    /    1945 年 4 月 6 — 7 日",0,mid-247,49,filmGold,FadeCue(u,164,169,.42f,.57f),0,true);
       FilmText("《军舰大和战斗详报》    ·    TF 58 行动报告    ·    VF-84 第 40 号战斗报告",0,mid-30,54,new Color32(248,245,238,255),FadeCue(u,164.1f,169,.41f,.55f),0,true);
       FilmText("全片以三维模型重建。飞行小队与通话属情景创作，气象和编队间距含推定。",0,mid+158,43,new Color32(194,204,205,255),FadeCue(u,164.2f,169,.42f,.55f),0,true);
    }
    if(paused||filmBar>0){
       if(Btn("‹ 返回",35,h-157,128,48))Menu();
       if(Btn(paused?"播放":"暂停",w-165,h-157,128,48))paused=!paused;
       Box(38,h-36,w-76,4,Alpha(ink,.78f));Box(38,h-36,(w-76)*u/length,4,filmGold);
       Rect line=new Rect(38,h-49,w-76,32);if(Tap(line))filmTime=Clamp01((mouse.x-38)/(w-76))*length;
    }
 }
 void UISize(float width,float height){scale=Min(width/1600f,height/900f);w=width/scale;h=height/scale;}
 void DrawUI(){
   if(briefing){BriefingPage();return;}
   if(mapOpen){BoardPanel();return;}
   if(settings||help)Panel();
   else if(mode==Mode.Fleet)FleetPanel();
   else if(mode==Mode.Intro)StoryPanel();
   else if(mode==Mode.Home)HomeUI();
   else if(mode==Mode.Film)FilmPanel();
   else if(mode==Mode.Showcase)Catalog();
   else if(paused||mode==Mode.Report)Postflight();
   else if(!hide&&develop<.035f)Sight();
   if(TouchMode)MobileControls();
 }
 void OnGUI(){
   if(staging||simTest||!sans||guiTest)return;
   if(Event.current.type==EventType.Layout||Event.current.type==EventType.MouseMove)return;
   UISize(Screen.width,Screen.height);
   var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
   try{DrawUI();}finally{GUI.matrix=old;}
 }
}
