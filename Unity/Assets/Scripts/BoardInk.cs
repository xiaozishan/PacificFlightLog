using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie{
    static bool HasGunOnCard(int k,int group){
        if(group==0)return true;
        if(group==2)return k!=31;
        bool lightCarrier=k==12||k==13||k==17||k==18||k==21;
        return k<2||k>=10&&k<=21&&!lightCarrier||k==25||k==26||k==29||k==30||k>=32;
    }
    bool InkKey(string text,float x,float y,float width,float height,bool active=false,int fs=19){
        Rect r=new Rect(x,y,width,height);
        bool hot=r.Contains(mouse);
        var color=active?seal:pen;
        Box(x,y,width,height,active?color:Alpha(color,hot?.19f:.065f));
        if(!active)Line(x,y+height-1,x+width,y+height-1,Alpha(color,hot?.7f:.32f),1);
        Label(text,x+1,y+height*.5f,width-2,fs,active?linen:color,1,writing,true);
        return !closingMap&&boardTime>.86f&&Tap(r);
    }
    void BoardPanel(){
        if(!leather)return;
        float a=SmoothStep(0,1,boardTime);
        float size=SheetHeight*(.344f/.256f)*propScale,pad=TouchMode?Max(0,w-Screen.safeArea.xMax/scale):0;
        float cx=boardFirst?w*.51f:w-381-pad,cy=h*.5f;
        cx+=(1-a)*(boardFirst?-82:780);cy+=(1-a)*(boardFirst?916:94);
        float angle=(1-a)*(boardFirst?-14:5);
        float k=.91f+.09f*a;
        float x=cx-SheetWidth*.5f,y=cy-SheetHeight*.5f;
        Box(0,0,w,h,Alpha(ink,(boardFirst?.41f:.18f)*a));
        var old=guiTest?Matrix4x4.identity:GUI.matrix;
        var mat=Matrix4x4.TRS(new Vector3(cx,cy),Quaternion.Euler(0,0,angle),new Vector3(k,k,1))*Matrix4x4.Translate(new Vector3(-cx,-cy));
        if(guiTest){GL.PushMatrix();GL.MultMatrix(mat);}else GUI.matrix=old*mat;
        try{
           float propWidth=size*leather.width/leather.height;
           Box(cx-propWidth*.5f-propOffset*SheetHeight/.256f,cy-size*.5f,propWidth,size,Color.white,leather);
           Box(x,y,SheetWidth,SheetHeight,Color.white,fibre);
           for(int i=1;i<=22;i++)Box(x+7,y+28*i+30,SheetWidth-14,1,Alpha(marineInk,.065f));
           Line(x+11,y+4,x+11,y+SheetHeight-4,Alpha(seal,.48f),1);
           float left=x+22;
           Label("作战海图",left,y+32,182,29,pen,0,writing,true);
           Label(boardNew?"海域选择":mode==Mode.Air?"任务航迹":"当前编队",left+141,y+34,173,17,seal,0,writing,true);
           if(InkKey(TouchMode?"收起":"收起   M",x+414,y+11,123,43))FoldBoard();
           if(InkKey(zoneNames[sector]+"    ›",left,y+63,225,47,boardRegions,21)){boardRegions=!boardRegions;boardList=false;}
           Label(zoneInfo[sector],left+228,y+86,284,18,pen,2,latin,true);
           if(boardRegions){WatersList(left,y+123);return;}
           for(int i=0;i<4;i++){
               if(InkKey(filters[i],left+i*98,y+120,91,42,boardFilter==i))Roster(i);
           }
           if(InkKey(boardList?"回到海图":"名单",left+392,y+120,122,42,boardList))boardList=!boardList;
           if(boardList)BoardRoster(left,y+170);else PlotBoard(left,y+170);
           if(roster.Count==0){
              Label("此处没有可接管的单位",left,y+494,510,23,seal,1,writing,true);
              Label("点上方海域名称，改看其他海域",left,y+542,510,20,pen,1);
              return;
           }
           var c=cards[boardCursor];float row=y+440;
           if(InkKey("‹",left,row,61,47,false,28))ShiftCard(-1);
           if(InkKey("›",left+453,row,61,47,false,28))ShiftCard(1);
           var dye=c.japanese?seal:marineInk;
           Label(c.label,left+72,row+23,292,c.label.Length>15?19:23,dye,0,null,true);
           Label((boardIndex+1).ToString("00")+" / "+roster.Count.ToString("00"),left+333,row+23,108,16,pen,2,latin,true);
           float vel=c.hull<0?c.speed*3.6f:c.speed;
           string course=((RoundToInt(Repeat(c.course,360))+360)%360).ToString("000");
           string z=c.hull<0?"高度 "+RoundToInt(c.pos.y)+" m":c.hull==25||c.hull==26?"深度 "+Max(0,-c.pos.y).ToString("0.0")+" m":"航向 "+course+"°";
           string line=(c.japanese?"日方":"美方")+"    /    "+vel.ToString("0.#")+(c.hull<0?" km/h":" 节")+"    /    "+z+"    /    状态 "+RoundToInt(c.hp*100)+"%";
           Label(line,left,row+69,515,17,pen,1);
           int cols=seats.Count>8?5:seats.Count>4?4:Max(2,seats.Count);
           float cell=520f/cols;
           for(int i=0;i<seats.Count;i++){
               var role=seats[i];
               bool current=mode==Mode.Fleet&&own==c.unit&&job==role||mode==Mode.Air&&c.original==f&&role==Station.Pilot;
               if(InkKey(stationTitle[(int)role],left+(i%cols)*cell,y+535+54*(i/cols),cell-6,48,current,19)){
                    AcceptStation(role);return;
               }
           }
           if(seats.Count<=4){
             string met="云底 "+RoundToInt(sea.cloud)+" m    风速 "+sea.wind.ToString("0.0")+" m/s    有效波高 "+sea.waves.significant.ToString("0.0")+" m";
             Label(met,left,y+612,514,17,marineInk,1);
           }
           Line(left,y+646,left+514,y+646,Alpha(pen,.37f),1);
           string foot=boardNew?HasLiveWatch?"选择岗位会离开当前海域，进入新的自由行动":"选择一个岗位，开始自由行动":mode==Mode.Air?"换人将进入自由行动，本次历史任务停止结算":"点选岗位即可接管，原岗位交由其他成员操纵";
           Label(foot,left,y+667,514,17,seal,1,writing,true);
        }finally{if(guiTest)GL.PopMatrix();else GUI.matrix=old;}
    }
    void WatersList(float x,float y){
        if(HasLiveWatch&&InkKey("返回当前行动",x,y,514,45,true))ChooseArea(-1);
        for(int i=0;i<8;i++){
            float a=y+55+56*i;
            if(InkKey(zoneNames[i],x,a,225,48,boardNew&&sector==i,21))ChooseArea(i);
            Label(zoneInfo[i],x+235,a+24,278,17,pen,2);
        }
        Label("先选择海域，再从海图或名单中选择舰船和飞机",x,y+544,514,17,seal,1,writing,true);
    }
    void BoardRoster(float x,float y){
        int count=roster.Count;
        if(count==0)return;
        for(int j=0;j<6;j++){
            int n=boardPage*6+j;if(n>=count)break;
            int id=roster[n];var u=cards[id];
            float yy=y+37*j;
            string label=(u.japanese?"日":"美")+"    "+u.label;
            if(InkKey(label,x,yy,514,35,id==boardCursor,18))SelectCard(id);
        }
        int pages=(count+5)/6;
        if(InkKey("上一页",x,y+224,143,37))boardPage=(boardPage+pages-1)%pages;
        if(InkKey("下一页",x+371,y+224,143,37))boardPage=(boardPage+1)%pages;
        Label((boardPage+1)+" / "+pages,x+174,y+242,166,17,pen,1,latin,true);
    }
    Vector2 PlotPoint(Vector3 p,float x,float y){
        float z=478/boardSpan;
        return new Vector2(x+257+(p.x-boardCentre.x)*z,y+130-(p.z-boardCentre.y)*z);
    }
    void PlotBoard(float x,float y){
        var bounds=new Rect(x+10,y+12,494,236);
        Box(x,y,514,261,Alpha(marineInk,.107f));
        for(int j=0;j<13;j++)Line(x+j*42.8f,y,x+j*42.8f,y+261,Alpha(marineInk,j%3==0?.24f:.115f),1);
        for(int j=0;j<=6;j++)Line(x,y+j*43.47f,x+514,y+j*43.47f,Alpha(marineInk,j%3==0?.24f:.115f),1);
        float unit=boardSpan/478;
        float distance=Pow(10,Floor(Log10(unit*91)));
        if(distance*5<=unit*91)distance*=5;else if(distance*2<=unit*91)distance*=2;
        Line(x+17,y+244,x+17+distance/unit,y+244,marineInk,2);
        Label(distance>=1000?(distance*.001f).ToString("0.#")+" km":distance.ToString("0")+" m",x+17,y+229,120,14,marineInk,0,latin,true);
        bool route=!boardNew&&mode==Mode.Air&&mission==0&&!contact;
        if(route){
            Label("CV-17    27°10′ N    129°30′ E",x+13,y+18,287,14,marineInk,0,latin,true);
            Label("余程 "+(Remaining*.001f).ToString("0.0")+" km",x+132,y+239,162,16,pen,1,null,true);
        }else Label("编队坐标   /   000° ↑",x+10,y+16,222,14,pen,0,null,true);
        int hot=-1;float best=25*25;
        for(int n=0;n<roster.Count;n++){
            int i=roster[n];var c=cards[i];
            var p=PlotPoint(c.pos,x,y);if(!bounds.Contains(p))continue;
            float d=(p-mouse).sqrMagnitude;
            if(d<best){hot=i;best=d;}
            Color c0=c.japanese?seal:marineInk;
            var forward=new Vector2(Sin(c.course*Deg2Rad),-Cos(c.course*Deg2Rad));
            var side=new Vector2(-forward.y,forward.x);
            Vector2 nose=p+forward*(c.hull<0?6:9),tail=p-forward*5;
            Line(tail.x,tail.y,nose.x,nose.y,c0,c.hull<0?2:4.1f);
            if(c.hull<0){
                var l=p-side*6;var r=p+side*6;
                Line(l.x,l.y,r.x,r.y,c0,2);
            }else if(c.hull==25||c.hull==26)Ring(p.x,p.y,7,c0);
        }
        if(roster.Count>0){
            var sel=PlotPoint(cards[boardCursor].pos,x,y);
            if(bounds.Contains(sel)){
                Ring(sel.x,sel.y,13,pen);Ring(sel.x,sel.y,17,Alpha(pen,.67f));
                var name=cards[boardCursor].label;
                float len=Clamp(name.Length*13+26,88,236);
                float a=Clamp(sel.x-len*.5f,x+4,x+510-len);
                float b=Clamp(sel.y>y+63?sel.y-37:sel.y+36,y+17,y+242);
                Box(a,b-13,len,26,Alpha(linen,.92f));
                Label(name,a+2,b,len-4,16,pen,1,null,true);
            }
        }
        if(InkKey("−",x+347,y+216,50,41,false,22))BoardZoom(1.82f);
        if(InkKey("＋",x+403,y+216,50,41,false,22))BoardZoom(.55f);
        if(InkKey("全",x+459,y+216,50,41))BoardZoom(1e5f);
        if(hot>=0&&Tap(bounds))SelectCard(hot);
    }
}
