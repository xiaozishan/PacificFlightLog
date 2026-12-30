using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie {
    Texture2D scopeShade;
    void WatchPause(){
        if(!fibre)InitPage();
        Backdrop();float x=w*.5f-353,y=h*.5f-258;
        Box(x+10,y+10,706,516,Alpha(ink,.42f));Box(x,y,706,516,Color.white,fibre);
        Box(x,y,706,6,seal);
        Label("暂停行动",x+41,y+66,361,38,pen,0,writing,true);
        Label(zoneNames[sector],x+367,y+69,288,23,seal,2,writing,true);
        Label(own.label+"    /    "+stationTitle[(int)job],x+44,y+126,625,24,pen,0,null,true);
        Label("命中 "+logHits+"    击毁 "+logKills+"    当前状态 "+RoundToInt(100*own.hp)+"%    行动 "+FloorToInt(watchTime)+" 秒",x+43,y+169,625,18,seal);
        if(Entry("继续行动",x+42,y+208,301,60,true)){paused=false;Lock(true);}
        if(Entry("打开膝板",x+361,y+208,303,60))ShowBoard();
        if(Entry("操纵说明",x+42,y+282,301,55))help=true;
        if(Entry("画面与声音",x+361,y+282,303,55))settings=true;
        if(Entry("重新开始此海域",x+42,y+354,622,54))FreeAction(sector);
        if(Entry("返回飞行日志",x+42,y+424,622,54))QuitFree();
    }
    static string Azimuth(float degrees)=>((RoundToInt(Repeat(degrees,360))+360)%360).ToString("000")+"°";
    void SightMark(Vector3 p,Color c,float radius,bool cross=true){
        var q=ScreenPos(p);if(q.z<0||q.x<4||q.y<4||q.x>w-4||q.y>h-4)return;
        Ring(q.x,q.y,radius,Alpha(ink,.62f));Ring(q.x,q.y,radius-1,c);
        if(cross){
            Line(q.x-radius-6,q.y,q.x-4,q.y,c);
            Line(q.x+4,q.y,q.x+radius+6,q.y,c);
            Line(q.x,q.y-radius-6,q.x,q.y-4,c);
            Line(q.x,q.y+4,q.x,q.y+radius+6,c);
        }
    }
    void ScopeMask(){
        if(!scopeShade){
            const int n=512,wide=n*3;scopeShade=new Texture2D(wide,n,TextureFormat.RGBA32,false);scopeShade.wrapMode=TextureWrapMode.Clamp;
            var pxls=new Color32[wide*n];
            for(int j=0;j<n;j++)for(int i=0;i<wide;i++){
                float r=Vector2.Distance(new Vector2(i+.5f,j+.5f),new Vector2(wide/2,n/2))*2/n;
                pxls[j*wide+i]=new Color32(0,0,0,(byte)(255*Clamp01(.56f*S(.68f,.962f,r)+.44f*S(.948f,.958f,r))));
            }
            scopeShade.SetPixels32(pxls);scopeShade.Apply(false,true);
        }
        float x=.5f*w,y=.5f*h;
        Color sight=new Color32(21,32,29,219);
        // Use the same texels for the vignette and its surround on linear and gamma targets.
        float side=(w-h*3)*.5f;
        if(side>0){Box(0,0,side+1,h,Color.black);Box(w-side-1,0,side+1,h,Color.black);}
        Box(side,0,h*3,h,Color.white,scopeShade);
        Ring(x,y,h*.481f,Alpha(amber,.31f));Ring(x,y,h*.472f,Alpha(ink,.51f));
        for(int i=-22;i<=22;i++){
            float k=x+i*h*.0187f,ht=i%5==0?17:7;
            Line(k,y-ht*.25f,k,y+ht,sight,1.65f);
            if(i%5==0&&i!=0)Label(Abs(i).ToString(),k-20,y+33,40,14,sight,1,latin,true);
        }
        Line(x-h*.42f,y,x-7,y,sight,1.65f);Line(x+7,y,x+h*.42f,y,sight,1.65f);
        Line(x,y+9,x,y+.33f*h,sight,1.9f);
        for(int j=1;j<9;j++)Line(x-6,y+j*29,x+6,y+j*29,sight,1.8f);
        if(cam.transform.position.y<ScopeWater)Label("镜头在水下",x-156,y-93,312,22,amber,1,null,true,true);
        Label(Held(1)?"6 ×":"1.5 ×",x-56,y+h*.38f,112,20,paper,1,latin,true,true);
    }
    void FleetPanel(){
        if(own==null)return;
        if(paused){WatchPause();return;}
        if(!own.Alive){
            float x=w*.5f,y=h*.5f;
            Box(x-361,y+90,722,160,Alpha(ink,.82f));
            Label("失去战斗能力    /    "+own.label,x-348,y+133,696,24,paper,1,null,true);
            if(Btn("接管其他单位    M",x-287,y+176,275,53,true))ShowBoard();
            if(Btn("返回日志",x+14,y+176,272,53))QuitFree();
            return;
        }
        bool scope=job==Station.Scope&&view==1;
        if(scope)ScopeMask();
        if(hide)return;
        var a=own;var d=a.drive;var f0=a.pilot;
        float cx=w*.5f,cy=h*.5f;
        var gun=Guns?ActiveGun:null;
        float bearing=Bearing(cam.transform.forward);
        Box(0,0,w,143,Alpha(ink,.84f),fadeTop);
        Box(0,h-161,w,161,Alpha(ink,.8f),fadeBottom);
        float x0=TouchMode?Max(27,px+18):42;
        Label(a.label+"   /   "+stationTitle[(int)job],x0,40,552,23,paper,0,null,true,true);
        bool underAI=a.Air?freePilot||job!=Station.Pilot:smartHelm||job==Station.Deck;
        string pilotState=underAI?a.Air?"飞行托管":"航行托管":a.Air?"手动飞行":"手动操舵";
        Label(zoneNames[sector]+"   ·   "+pilotState+"   ×"+watchSpeed,x0,76,474,18,underAI?amber:light,0,null,true,true);
        if(!TouchMode){
            Label("M  膝板换人      V  视角      P  暂停",w-541,39,500,19,paper,2,null,true,true);
            Label("F1  操作说明      Y  托管      T  倍速",w-541,73,500,17,light,2,null,false,true);
        }
        for(int i=-7;i<=7;i++){
            int mark=RoundToInt(bearing*.2f)*5+5*i;
            float dx=(mark-bearing)*5.25f;
            float y=mark%15==0?34:22;
            Line(cx+dx,13,cx+dx,y,Alpha(light,.78f),1.5f);
            if(mark%15==0)Label(((mark+360)%360).ToString("000"),cx+dx-23,45,46,14,light,1,latin,true,true);
        }
        Line(cx-8,56,cx,47,amber,2);Line(cx,47,cx+8,56,amber,2);
        Label(Azimuth(bearing),cx-87,75,174,21,paper,1,latin,true,true);
        if(priority!=null&&priority.Alive&&guide&&!scope&&cam.cullingMask==WaterView){
            Vector3 look=priority.Pos+Vector3.up*(priority.Air?0:Max(1,priority.Beam*.33f));
            var screen=ScreenPos(look);
            if(screen.z>0&&screen.x>55&&screen.x<w-55&&screen.y>119&&screen.y<h-100){
               var col=track?amber:crimson;float dist=(look-a.Pos).magnitude;
               Icon(screen.x,screen.y,11,col);
               Label(priority.label+"    "+(dist<1000?RoundToInt(dist)+" m":(dist*.001f).ToString("0.0")+" km"),
                 screen.x-188,screen.y-36,376,17,col,1,null,true,true);
            }
        }
        if(guide&&gun!=null){
            if(!track)SightMark(gun.Eye+watchAim*2100,Alpha(paper,.91f),21,false);
            SightMark(gun.Eye+gun.Direction*2100,gun.masked?crimson:amber,11);
        }else if(guide&&a.Air&&job==Station.Pilot&&view!=2){
            SightMark(a.Pos+a.tr.forward*1400,Alpha(amber,.87f),13);
            if(!freePilot)SightMark(a.Pos+a.airAim*1450,Alpha(paper,.91f),22,false);
        }else if(job==Station.Rear&&crewPosition!=null)SightMark(crewPosition.Eye+crewPosition.Direction*1200,crewPosition.CanShoot?amber:crimson,13);
        if(job==Station.Photo&&view!=0){
            float r=h*.28f;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                float px0=cx+i*r*1.4f,py0=cy+j*r;
                Line(px0,py0,px0-i*56,py0,paper,2);Line(px0,py0,px0,py0-j*52,paper,2);
            }
        }
        string nav,work,oper;
        if(a.Air){
            nav=RoundToInt(f0.ias*3.6f)+" km/h     "+RoundToInt(a.Pos.y)+" m     油门 "+RoundToInt(f0.throttle*100)+"%     "+f0.load.ToString("0.0")+" G";
            work=(a.gear<.15f?"轮下":"轮上")+"   襟翼 "+RoundToInt(a.flaps)+"°   弹药 "+f0.rounds+"   挂载 "+f0.bomb;
            if(a.id=="f4u")work+="   火箭 "+f0.rockets;
            if(job==Station.Rear)work="后座弹药 "+airStates[a.number].rearLeft+"    "+(crewPosition!=null&&crewPosition.CanShoot?"射界良好":"机体遮挡");
            if(job==Station.Photo)work="观察员   /   拍摄后自动存入 Recon";
            oper=job==Station.Pilot?"W S  油门    G  收放轮    F  襟翼    左键  机枪    空格  主挂载":"鼠标控制视线    左键执行操作    右键放大";
        }else{
            nav=d.knots.ToString("0.0")+" 节    航向 "+Azimuth(d.heading)+"    舵 "+RoundToInt(d.rudder)+"°    车令 "+RoundToInt(50*(d.port+d.starboard))+"%";
            work="左轴 "+RoundToInt(d.portRPM)+"    右轴 "+RoundToInt(d.starboardRPM)+" RPM";
            if(d.singleShaft)work="主轴 "+RoundToInt(d.portRPM)+" RPM";
            oper="W S  车令    A D  操舵    Q E  差速    1 2 3  炮位    4  舰桥    5  轮机    6  甲板";
            if(a.Sub){
                nav=d.knots.ToString("0.0")+" 节    深度 "+d.depth.ToString("0.0")+" m    定深 "+RoundToInt(d.depthOrder)+" m    电量 "+RoundToInt(d.battery*100)+"%";
                work=(tubeIndex<6?"艏":"艉")+"管 "+(tubeIndex+1)+"    "+((a.ready&(1<<tubeIndex))!=0?"就绪":"装填 "+CeilToInt(a.tubeTimes[tubeIndex])+" s")+"    潜望镜 "+RoundToInt(d.scope*100)+"%";
                oper="R F  上浮下潜    G  升降镜    H  选管    空格  发射    7 8 9  潜艇岗位";
            }
            if(gun!=null){
                work=gun.mm+" mm    "+(fullSalvo?"齐射":"单座")+"  "+(batteryIndex+1)+"    仰角 "+gun.pitch.ToString("0.0")+"°    "+
                      (gun.masked?"转舵或换炮位":gun.remaining>.01f?"装填 "+gun.remaining.ToString("0.0")+" s":gun.error>2?"转动中":"就绪");
                oper="左键  开火    F  齐射    X  跟踪瞄准    N  换目标    1 2 3  换座";
            }else if(job==Station.Deck){work="甲板行走";oper="W A S D  移动    Shift  快走    C  环视    4  返回舰桥";}
            else if(!a.Sub&&CanOrdnance(a))work+="    "+ShipWeapon(a)+(a.torpCD>.02f?" "+CeilToInt(a.torpCD)+" s":"就绪");
        }
        string health="状态 "+RoundToInt(a.hp*100)+"%";
        if(a.fire>.01f)health+="  火势 "+RoundToInt(a.fire*100)+"%";
        if(!a.Air&&a.water>.01f)health+="  进水 "+RoundToInt(a.water*100)+"%";
        float shift=TouchMode?0:25;
        Label(nav,cx-437,h-75-shift,874,22,paper,1,null,true,true);
        Label(work+"    /    "+health,cx-426,h-36-shift,852,18,a.hp<.41f?crimson:aqua,1,null,true,true);
        if(!TouchMode)Label(oper,cx-480,h-24,960,16,light,1,null,false,true);
        if(noted>0)Label(note,cx-470,h-163,940,21,amber,1,null,true,true);
        if(photoLight>0)Box(0,0,w,h,Alpha(Color.white,photoLight*.66f));
    }
}
