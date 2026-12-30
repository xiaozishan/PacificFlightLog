using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The desktop instructor and the phone use the same control loop. Virtual
// keys have distinct pressed and held states. A touch keeps ownership until
// lift even if a roll crosses a trigger, or the order of fingers changes.
public partial class Sortie {
 struct Pad {
    public Rect rect;
    public KeyCode key;
    public string caption;
    public bool lit,round,primary;
 }
 struct Drag {
    public int id;
    public KeyCode key;
    public int kind;
    public Vector2 anchor;
 }
 readonly Pad[] pads=new Pad[42];
 readonly Drag[] heldFinger=new Drag[12];
 readonly HashSet<KeyCode> taps=new HashSet<KeyCode>(),holds=new HashSet<KeyCode>();
 int padN,dragN,skipUiFrame=-1;
 float px,py,pw,ph,pinch,lastPinch;
 Vector2 dragXY,stickXY,stickCentre;
 Rect handle;
 bool stickVisible,throttleVisible,panHold;
 float throttleLevel,adjustThrottle=-1;
 bool padTouched,screenAuto;
 bool Down(KeyCode k)=>Input.GetKeyDown(k)||(TouchMode&&taps.Contains(k));
 bool K(KeyCode k)=>Input.GetKey(k)||(TouchMode&&holds.Contains(k));
 float AX=>TouchMode?dragXY.x:Input.GetAxisRaw("Mouse X");
 float AY=>TouchMode?dragXY.y:Input.GetAxisRaw("Mouse Y");
 float Wheel=>TouchMode?pinch:Input.mouseScrollDelta.y;
 bool Held(int n)=>!TouchMode?Input.GetMouseButton(n):holds.Contains(n==0?KeyCode.Mouse0:KeyCode.Mouse1);
 bool Press(int n)=>!TouchMode?Input.GetMouseButtonDown(n):taps.Contains(n==0?KeyCode.Mouse0:KeyCode.Mouse1);
 float Axis(KeyCode plus,KeyCode minus){
    float val=(K(plus)?1:0)-(K(minus)?1:0);
    if(!TouchMode||!stickVisible||val!=0)return val;
    if(plus==KeyCode.D)return stickXY.x;
    if(plus==KeyCode.UpArrow||plus==KeyCode.W&&!throttleVisible)return stickXY.y;
    return 0;
 }
 void PadKey(KeyCode key,string text,float x,float y,float rw=105,float rh=62,bool lit=false,bool primary=false){
    pads[padN++]=new Pad{rect=new Rect(x,y,rw,rh),caption=text,key=key,lit=lit,primary=primary};
 }
 void RoundKey(KeyCode key,string text,float x,float y,float radius,bool lit=false,bool primary=false){
    pads[padN++]=new Pad{rect=new Rect(x-radius,y-radius,2*radius,2*radius),caption=text,key=key,lit=lit,round=true,primary=primary};
 }
 void LeftStick(float throttle=-1){
    stickVisible=true;stickCentre=new Vector2(px+206,py+ph-186);
    throttleVisible=throttle>=0;throttleLevel=throttle;
    if(throttleVisible)handle=new Rect(px+14,py+ph-459,76,357);
 }
 void ClearHands(){dragN=0;stickXY=dragXY=Vector2.zero;lastPinch=pinch=0;holds.Clear();}
 void PadLayout(){
    padN=0;stickVisible=throttleVisible=false;
    var safe=Screen.safeArea;
    px=safe.x/scale;pw=safe.width/scale;ph=safe.height/scale;py=(Screen.height-safe.yMax)/scale;
    if(pw<480||ph<260){px=py=0;pw=w;ph=h;}
    if(settings||help||mapOpen)return;
    float right=px+pw-23,bottom=py+ph-24,top=py+20;
    if(mode==Mode.Intro){
       PadKey(KeyCode.P,paused?"继续":"暂停",right-238,top,108,58);
       PadKey(KeyCode.Space,"跳过",right-116,top,116,58);return;
    }
    if(mode==Mode.Fleet){FleetPad(right,bottom,top);return;}
    if(mode!=Mode.Air||paused||dead||develop>.08f)return;
    PadKey(KeyCode.P,"暂停",right-91,top,91,63);
    PadKey(KeyCode.M,"膝板",right-194,top,94,63,mapOpen);
    PadKey(KeyCode.V,launchWatch?"返回":"视角",right-297,top,94,63);
    PadKey(KeyCode.Y,auto?"接手":"托管",right-400,top,94,63,auto);
    if(CanWatchLaunch||launchWatch)PadKey(KeyCode.F3,launchWatch?"返舱":"舰艏",right-503,top,94,63,launchWatch);
    if(launchWatch)return;
    if(!deck){
       if(!contact)PadKey(KeyCode.J,"接敌",right-113,top+84,113,62);
       PadKey(KeyCode.T,"×"+rates[rate],right-113,top+(!contact?159:84),113,62,rate>0);
    }
    RoundKey(KeyCode.Mouse1,"放大",right-63,bottom-315,49);
    RoundKey(KeyCode.C,"环视",right-180,bottom-315,49);
    if(auto)return;
    LeftStick(f.throttle);
    PadKey(KeyCode.Q,"左舵",px+101,bottom-49,102,59);
    PadKey(KeyCode.E,"右舵",px+215,bottom-49,102,59);
    PadKey(KeyCode.LeftShift,"加力",px+13,bottom-49,77,59);
    if(!deck){
       PadKey(KeyCode.G,"起落架",px+19,top+100,126,62,!gearUp);
       PadKey(KeyCode.F,"襟翼",px+19,top+175,126,62,f.flaps);
       if(type==1&&mission==0)PadKey(KeyCode.H,"减速板",px+19,top+250,126,62,f.brake);
       if(contact)RoundKey(KeyCode.X,"目标",right-299,bottom-315,49);
       if(mission==2||mission==0&&type!=3)RoundKey(KeyCode.Mouse0,"开火",right-98,bottom-145,82,false,true);
       if(mission==0&&type==0)RoundKey(KeyCode.R,"火箭",right-261,bottom-183,56,f.rockets>0);
       bool torpedo=mission==3||mission==0&&type==2;
       RoundKey(KeyCode.Space,mission==0&&type==3?"拍摄":torpedo?"投雷":"投弹",right-225,bottom-52,55,type==3||f.bomb>0);
    }
 }
 partial void FleetPad(float right,float bottom,float top);
 void Register(int id,Vector2 p){
    var d=new Drag{id=id,anchor=p};
    for(int i=padN-1;i>=0;i--)if(pads[i].rect.Contains(p)){
       d.kind=1;d.key=pads[i].key;taps.Add(d.key);skipUiFrame=Time.frameCount;
       if(d.key==KeyCode.C)d.kind=4;
       break;
    }
    if(d.kind==0&&throttleVisible&&handle.Contains(p))d.kind=3;
    else if(d.kind==0&&stickVisible&&(p-stickCentre).sqrMagnitude<139*139)d.kind=2;
    if(dragN<heldFinger.Length)heldFinger[dragN++]=d;
 }
 void Contact(int id,Vector2 p,Vector2 delta,bool began,bool ended){
    int index=0;while(index<dragN&&heldFinger[index].id!=id)index++;
    if(began&&index==dragN)Register(id,p);
    if(index==dragN)return;
    var d=heldFinger[index];
    if(ended){
       if(d.kind==2)stickXY=Vector2.zero;
       heldFinger[index]=heldFinger[--dragN];return;
    }
    switch(d.kind){
      case 1:holds.Add(d.key);break;
      case 2:
       var raw=new Vector2(p.x-stickCentre.x,stickCentre.y-p.y)/95f;
       stickXY=raw.magnitude<=.083f?Vector2.zero:raw.normalized*Clamp01((raw.magnitude-.083f)/.917f);break;
      case 3:adjustThrottle=Clamp01((handle.yMax-p.y-18)/(handle.height-36));throttleLevel=adjustThrottle;break;
      case 4:holds.Add(KeyCode.C);panHold=true;goto default;
      default:
       if(!began)dragXY+=delta*(mode==Mode.Showcase?.068f:.104f);
       if(mode==Mode.Showcase)holds.Add(KeyCode.Mouse0);
       if(mode==Mode.Film)filmBar=3.55f;
       break;
    }
 }
 Vector2 Finger(Vector2 raw)=>new Vector2(raw.x/scale,(Screen.height-raw.y)/scale);
 void MobileInput(){
    taps.Clear();holds.Clear();pinch=0;adjustThrottle=-1;dragXY=Vector2.zero;panHold=false;
    UISize(Screen.width,Screen.height);PadLayout();
    if(mapOpen||settings||help||mode==Mode.Report||(mode==Mode.Home)||paused&&mode!=Mode.Intro&&mode!=Mode.Film){
       ClearHands();return;
    }
    int n=Input.touchCount;
    if(n>0){
       for(int i=0;i<n;i++){
          var t=Input.GetTouch(i);var phase=t.phase;
          Contact(t.fingerId,Finger(t.position),t.deltaPosition/scale,phase==TouchPhase.Began,phase==TouchPhase.Ended||phase==TouchPhase.Canceled);
       }
       if(n==2&&mode==Mode.Showcase){
          float gap=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
          if(lastPinch>20&&gap>20)pinch=Log(gap/lastPinch)*8;
          lastPinch=gap;holds.Remove(KeyCode.Mouse0);dragXY=Vector2.zero;
       }else lastPinch=0;
    }else if(!Application.isMobilePlatform&&(Input.GetMouseButton(0)||Input.GetMouseButtonUp(0))){
       Contact(-1,Finger(Input.mousePosition),new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*9,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
    }else ClearHands();
    if(mode==Mode.Air&&!auto&&adjustThrottle>=0)f.throttle=adjustThrottle;
 }
 void MobileControls(){
    if(!TouchMode||settings||help||mapOpen)return;
    PadLayout();
    if(stickVisible){
       var c=stickCentre;
       Ring(c.x,c.y,118,Alpha(ink,.39f),true);Ring(c.x,c.y,112,Alpha(paper,.58f));
       Line(c.x-85,c.y,c.x+85,c.y,Alpha(light,.29f));Line(c.x,c.y-85,c.x,c.y+85,Alpha(light,.29f));
       var thumb=c+new Vector2(stickXY.x,-stickXY.y)*82;
       Ring(thumb.x,thumb.y,34,Alpha(aqua,.58f),true);Ring(thumb.x,thumb.y,34,Alpha(paper,.9f));
       if(throttleVisible){
          var a=handle;float at=a.yMax-18-(a.height-36)*throttleLevel;
          Box(a.x+8,a.y,a.width-16,a.height,Alpha(ink,.46f));
          for(int i=0;i<=10;i++)Box(a.x+18,a.y+18+i*(a.height-36)*.1f,i%5==0?38:16,2,Alpha(paper,.78f));
          Box(a.center.x-3,at,6,a.yMax-at-16,aqua);Box(a.x,at-7,a.width,14,amber);
          Label(RoundToInt(throttleLevel*100)+"%",a.x-15,a.y-21,a.width+30,22,paper,1,latin,true,true);
       }
    }
    for(int i=0;i<padN;i++){
       var d=pads[i];var r=d.rect;bool down=holds.Contains(d.key);
       Color rim=down?amber:d.primary?new Color(1,.55f,.32f):d.lit?aqua:paper;
       Color fill=down?Alpha(amber,.89f):d.primary?new Color(.48f,.106f,.045f,.58f):d.lit?new Color(.07f,.211f,.24f,.79f):Alpha(ink,.56f);
       if(d.round){Ring(r.center.x,r.center.y,r.width*.5f,fill,true);Ring(r.center.x,r.center.y,r.width*.48f,Alpha(rim,.76f));}
       else{Box(r.x,r.y,r.width,r.height,fill);Box(r.x,r.yMax-2,r.width,2,Alpha(rim,.7f));}
       Label(d.caption,r.x,r.center.y,r.width,d.primary?29:23,down?ink:paper,1,null,true,!down);
    }
 }
}
