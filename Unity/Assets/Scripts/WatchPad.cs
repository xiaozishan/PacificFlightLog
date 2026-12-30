using UnityEngine;
using static UnityEngine.Mathf;
public partial class Sortie {
    partial void FleetPad(float right,float bottom,float top){
        if(own==null||paused||mapOpen||settings||help)return;
        var a=own;bool pilot=job==Station.Pilot;
        PadKey(KeyCode.P,"暂停",right-91,top,91,63);
        PadKey(KeyCode.M,"膝板",right-194,top,94,63);
        if(!a.Alive)return;
        PadKey(KeyCode.V,view>0?"外视":"第一视角",right-329,top,124,63);
        if(pilot||!a.Air&&job!=Station.Deck){
            bool autoNow=a.Air?freePilot:smartHelm;
            PadKey(KeyCode.Y,autoNow?"接手":"托管",right-433,top,94,63,autoNow);
        }
        PadKey(KeyCode.T,"×"+watchSpeed,right-92,top+78,92,62,watchSpeed>1);
        if(priority!=null){
            PadKey(KeyCode.N,"换目标",right-112,top+155,112,61);
            RoundKey(KeyCode.X,track?"解锁":"跟踪",right-297,bottom-313,49,track);
        }
        RoundKey(KeyCode.Mouse1,"放大",right-60,bottom-313,49);
        RoundKey(KeyCode.C,"环视",right-178,bottom-313,49);
        if(a.Air){
            if(job==Station.Rear){RoundKey(KeyCode.Mouse0,"开火",right-96,bottom-144,82,false,true);return;}
            if(job==Station.Photo){
                RoundKey(KeyCode.Mouse0,"拍摄",right-96,bottom-144,82,false,true);
                if(a.pilot.bomb>0)RoundKey(KeyCode.R,"主挂载",right-261,bottom-180,56);return;
            }
            if(freePilot)return;
            var p=a.pilot;
            LeftStick(p.throttle);
            PadKey(KeyCode.Q,"左舵",px+101,bottom-50,102,59);
            PadKey(KeyCode.E,"右舵",px+215,bottom-50,102,59);
            PadKey(KeyCode.LeftShift,"加力",px+13,bottom-50,77,59);
            if(!a.sailing){
                if(!FloatPlane(a))PadKey(KeyCode.G,"起落架",px+20,top+106,122,60,a.gearDown);
                PadKey(KeyCode.F,"襟翼",px+20,top+178,122,60,p.flaps);
                if(a.id=="sb2c")PadKey(KeyCode.H,"减速板",px+20,top+250,122,60,p.brake);
                if(p.rounds>0)RoundKey(KeyCode.Mouse0,"开火",right-98,bottom-145,82,false,true);
                if(a.id=="f4u")RoundKey(KeyCode.R,"火箭",right-261,bottom-183,56,p.rockets>0);
                RoundKey(KeyCode.Space,ScoutRole(a)?"拍摄":FishRack(a)?"投雷":"投弹",right-225,bottom-52,55,p.bomb>0);
            }
            return;
        }
        LeftStick();
        if(job==Station.Deck){
            PadKey(KeyCode.LeftShift,"快走",px+156,bottom-46,100,58);
            PadKey(KeyCode.Alpha4,"舰桥",right-120,bottom-131,120,65);return;
        }
        if(!a.drive.singleShaft){
            PadKey(KeyCode.Q,"左差速",px+63,bottom-49,128,60);
            PadKey(KeyCode.E,"右差速",px+203,bottom-49,128,60);
        }
        int j=0;
        for(int g=0;g<3&&!Submerged(a);g++){
            if(FirstMount(a,g)<0)continue;
            int k=g+(int)Station.Main;bool active=(int)job==k;
            PadKey((KeyCode)((int)KeyCode.Alpha1+g),active?"下一座":stationTitle[k],px+21,top+108+74*j,125,61,active);j++;
        }
        if(Submerged(a)){
            PadKey(KeyCode.Alpha7,"潜航室",px+21,top+108,125,61,job==Station.Dive);
            PadKey(KeyCode.Alpha8,"潜望镜",px+21,top+182,125,61,job==Station.Scope);
            PadKey(KeyCode.Alpha9,"鱼雷舱",px+21,top+256,125,61,job==Station.Tubes);
            PadKey(KeyCode.Alpha5,"轮机",px+21,top+330,125,61,job==Station.Engine);
        }else if(job!=Station.Helm)PadKey(KeyCode.Alpha4,"舰桥",px+21,top+108+74*j++,125,61);
        if(InBoat){
            PadKey(KeyCode.PageUp,"上浮",px+164,top+108,105,61);
            PadKey(KeyCode.PageDown,"下潜",px+164,top+182,105,61);
            PadKey(KeyCode.G,"升降镜",px+164,top+256,105,61,a.drive.scopeUp);
            PadKey(KeyCode.H,"换管",px+164,top+330,105,61);
        }
        if(Guns){
            RoundKey(KeyCode.Mouse0,"开火",right-96,bottom-144,81,false,true);
            RoundKey(KeyCode.F,fullSalvo?"齐射":"单座",right-255,bottom-195,53,fullSalvo);
            if(CanOrdnance(a)){
                if(InBoat)PadKey(KeyCode.Space,"鱼雷",right-330,bottom-112,112,64);
                else RoundKey(KeyCode.Space,ShipWeapon(a),right-223,bottom-56,52);
            }
        }else if(CanOrdnance(a))RoundKey(KeyCode.Space,ShipWeapon(a),right-83,bottom-150,72,false,true);
    }
    string[,] WatchHelp(){
        if(TouchMode)return new string[,]{
            {"膝板","选择海域或当前行动。点海图标志或名单，再选岗位。"},
            {"外视 / 第一视角","滑动空白处环顾。按住放大，观察目标轮廓。"},
            {"甲板","左摇杆走动，滑动转身。按住快走加速。"},
            {"舰桥 / 轮机","左摇杆上下改变车令，左右操舵。差速调整左右轴。"},
            {"炮位","点主炮、副炮或防空炮，重复点可换炮座。滑动瞄准。"},
            {"开火 / 齐射","跟踪可辅助瞄准。同组齐射只含处于射界内的炮。"},
            {"潜航","按上浮或下潜改变定深。潜望镜露出水面后才能观察。"},
            {"鱼雷 / 深弹","换管选择艏艉，按鱼雷发射。反潜舰可以投深弹。"},
            {"飞行员","左侧调油门，滑动指引飞行，摇杆直接拉杆和滚转。"},
            {"机组","切换后座可控制机枪。观察员点拍摄，照片保存在本机。"}};
        return new string[,]{
            {"M  /  V  /  T","膝板换人、第一或第三人称、改变时间倍率。"},
            {"W S  /  A D  /  Q E","增减车令、操舵、双轴差速。Y 托管。"},
            {"1  2  3","主炮、副炮、防空炮。重复按同一数字切换炮座。"},
            {"4  5  6","舰桥、轮机、甲板。甲板上 WASD 行走，Shift 快走。"},
            {"左键  /  F  /  右键","开炮、单座或同组齐射、放大。炮管转到位后开火。"},
            {"X  /  N","切换跟踪与辅助预瞄、切换跟踪目标。"},
            {"7  8  9","潜航室、潜望镜、鱼雷舱。G 升降潜望镜。"},
            {"R F  /  H  /  空格","上浮下潜（炮位用 PgUp 或 PgDn）、选管、发射。"},
            {"飞行员","鼠标指向，W S 油门，G F 收轮收襟翼，R 火箭，空格投弹。"},
            {"机组","后座左键开火，观察员左键拍摄、R 释放挂载。"}};
    }
}
