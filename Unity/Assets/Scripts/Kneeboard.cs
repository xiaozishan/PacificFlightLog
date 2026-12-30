using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie {
    KneeboardModel clipboard;
    Camera deskLens;
    RenderTexture leather;
    bool closingMap,boardFirst,boardNew,boardPreviousPause,boardRegions,boardList;
    int boardCursor,boardPage,liveZone,boardFilter,boardIndex;
    float boardTime,boardSpan,boardFull,boardFov;
    Vector3 boardPos;
    Quaternion boardRot;
    Vector2 boardCentre,boardOrigin,boardAnchor;
    int boardMask;
    float propScale,propOffset;
    readonly List<int> roster=new List<int>();
    readonly List<Station> seats=new List<Station>();
    readonly string[] filters={"全部","舰艇","飞机","潜艇"};
    Color marineInk=new Color32(29,74,96,255);
    bool HasLiveWatch=>mode==Mode.Air||mode==Mode.Fleet;
    bool InPersonalView=>mode==Mode.Fleet?view!=0:mode==Mode.Air&&!launchWatch&&view!=0;
    const float SheetWidth=558,SheetHeight=700;
    void DrawLeather(){
        if(clipboard==null){
            clipboard=new KneeboardModel();
            deskLens=new GameObject("Kneeboard optics").AddComponent<Camera>();
            deskLens.enabled=false;deskLens.orthographic=true;deskLens.orthographicSize=.162f;
            deskLens.clearFlags=CameraClearFlags.SolidColor;deskLens.backgroundColor=Color.clear;
            deskLens.cullingMask=1<<29;deskLens.nearClipPlane=.02f;deskLens.farClipPlane=1.25f;
            deskLens.allowHDR=false;deskLens.allowMSAA=false;
            deskLens.transform.position=new Vector3(0,0,-.56f);
        }
        // Include the whole left thigh in first person, even at ultrawide or
        // tablet resolutions. The writing surface stays at the same scale.
        UISize(Screen.width,Screen.height);
        propScale=boardFirst?Max(1,h/900):1;
        propOffset=boardFirst?.11f:0;
        deskLens.orthographicSize=.172f*propScale;
        deskLens.transform.position=new Vector3(-propOffset,0,-.56f);
        int sy=TouchMode?896:Clamp(Screen.height,1024,1664);
        int sx=boardFirst?sy*7/4:sy;
        if(!leather||leather.height!=sy||leather.width!=sx){
            if(leather){leather.Release();Destroy(leather);}
            leather=new RenderTexture(sx,sy,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            leather.name="Kneeboard / cloth and metal";leather.Create();
        }
        clipboard.Legs(boardFirst,mode==Mode.Fleet?own!=null&&own.japanese:mission==3);
        clipboard.root.SetActive(true);
        var before=RenderTexture.active;
        try{
            deskLens.targetTexture=leather;deskLens.Render();
        }finally{
            RenderTexture.active=before;deskLens.targetTexture=null;clipboard.root.SetActive(false);
        }
    }
    void DisposeBoard(){
        if(leather){leather.Release();Destroy(leather);}
        if(clipboard!=null&&clipboard.root)Destroy(clipboard.root);
        if(deskLens)Destroy(deskLens.gameObject);
    }
    void ShowBoard(){
        if(mapOpen||settings||help)return;
        if(!fibre)InitPage();
        boardFirst=InPersonalView;
        boardPreviousPause=paused;paused=false;
        boardPos=cam.transform.position;boardRot=cam.transform.rotation;
        boardFov=cam.fieldOfView;boardMask=cam.cullingMask;cam.cullingMask&=~(1<<29);
        liveZone=sector;
        mapOpen=true;closingMap=false;boardTime=0;
        boardNew=!HasLiveWatch;boardRegions=boardList=false;
        if(boardNew)SeedOcean(mission==0?0:mission+3);
        else {LiveChart();liveZone=sector;}
        int n=mode==Mode.Fleet?cards.FindIndex(c=>c.unit==own):0;
        SetupBoard(Max(0,n));
        Lock(false);ClearHands();skipUiFrame=Time.frameCount;
        sea.blur?.Reset();sea.blurReady=false;
        sound.Event(0,.58f);
        DrawLeather();
    }
    void FoldBoard(){
        if(!mapOpen||closingMap)return;
        closingMap=true;sound.Event(1,.51f);
    }
    void ClearBoard(){
        if(!mapOpen)return;
        cam.transform.SetPositionAndRotation(boardPos,boardRot);cam.fieldOfView=boardFov;
        cam.cullingMask=boardMask;mapOpen=closingMap=false;boardTime=0;paused=boardPreviousPause;
        sector=liveZone;ClearHands();skipUiFrame=Time.frameCount;
        Lock(HasLiveWatch&&!paused);sea.blur?.Reset();
    }
    void BoardTick(float dt){
        if(Down(KeyCode.M)||Down(KeyCode.Escape))FoldBoard();
        if(Down(KeyCode.LeftArrow))ShiftCard(-1);
        if(Down(KeyCode.RightArrow))ShiftCard(1);
        if(Down(KeyCode.Equals)||Wheel>0)BoardZoom(.55f);
        if(Down(KeyCode.Minus)||Wheel<0)BoardZoom(1.82f);
        if(Down(KeyCode.L))boardList=!boardList;
        if(Down(KeyCode.Return)&&seats.Count>0&&boardTime>=.99f){AcceptStation(seats[0]);return;}
        boardTime=Clamp01(boardTime+dt*(closingMap?-4.25f:2.92f));
        if(boardTime<=0&&closingMap){ClearBoard();return;}
        float u=SmoothStep(0,1,boardTime);
        if(boardFirst){
            cam.transform.SetPositionAndRotation(boardPos,boardRot*Quaternion.Euler(48*u,6.8f*u,3.2f*u));
            cam.fieldOfView=Lerp(boardFov,72,u);
        }
        if(mode==Mode.Fleet)FleetSound(dt);
        else {
            sound.Mix(muted,false,(int)mode,mode==Mode.Air?f.rpm:0,0,0);
            sound.Score((int)mode,filmTime,false,contact,false,false,true,dt);
        }
    }
    void ChooseArea(int area){
        bool restored=area<0;
        if(restored){sector=liveZone;LiveChart();}
        else SeedOcean(area);
        boardNew=!restored;boardRegions=boardList=false;
        int focus=restored&&mode==Mode.Fleet?cards.FindIndex(c=>c.unit==own):area==1?15:area==4?1:area==5?6:area==6?5:0;
        SetupBoard(Clamp(focus,0,Max(0,cards.Count-1)));sound.Event(3,.54f);
    }
    void SetupBoard(int n){
        boardFilter=0;boardPage=0;
        var lo=new Vector2(float.MaxValue,float.MaxValue);var hi=-lo;
        for(int i=0;i<cards.Count;i++){
            var a=cards[i].pos;Vector2 q=new Vector2(a.x,a.z);
            lo=Vector2.Min(lo,q);hi=Vector2.Max(hi,q);
        }
        boardOrigin=boardCentre=cards.Count>0?(lo+hi)*.5f:Vector2.zero;
        boardFull=boardSpan=Max(143,Max(hi.x-lo.x,(hi.y-lo.y)*1.99f)*1.17f);
        boardCursor=n;Roster(0);
    }
    void Roster(int filter){
        boardFilter=filter;roster.Clear();
        for(int i=0;i<cards.Count;i++){
            int k=cards[i].hull;
            if(filter==0||filter==1&&k>=0&&k!=25&&k!=26||filter==2&&k<0||filter==3&&(k==25||k==26))roster.Add(i);
        }
        if(roster.Count==0){seats.Clear();boardIndex=boardPage=0;return;}
        SelectCard(roster.Contains(boardCursor)?boardCursor:roster[0]);
    }
    void ShiftCard(int by){
        int n=roster.Count;if(n==0)return;
        SelectCard(roster[(boardIndex+n+by)%n]);
    }
    void SelectCard(int index){
        if(index<0||index>=cards.Count)return;
        boardIndex=Max(0,roster.IndexOf(index));boardCursor=index;boardPage=boardIndex/6;
        var c=cards[boardCursor];
        boardAnchor=new Vector2(c.pos.x,c.pos.z);
        if(boardSpan<boardFull-.1f)boardCentre=boardAnchor;
        seats.Clear();int k=c.hull;
        if(k<0){
            seats.Add(Station.Pilot);
            if(AirCrewPost.Supports(c.id,false))seats.Add(Station.Rear);
            if(AirCrewPost.Supports(c.id,true))seats.Add(Station.Photo);
            return;
        }
        bool sub=k==25||k==26;
        bool deep=sub&&(c.unit!=null?c.unit.drive.depth>.51f:c.pos.y<-.51f);
        seats.Add(Station.Helm);seats.Add(Station.Engine);
        if(sub){seats.Add(Station.Dive);seats.Add(Station.Scope);seats.Add(Station.Tubes);}
        if(!deep){
            for(int i=0;i<3;i++){
                if(c.unit!=null?FirstMount(c.unit,i)>=0:HasGunOnCard(k,i))
                    seats.Add((Station)((int)Station.Main+i));
            }
            seats.Add(Station.Lookout);seats.Add(Station.Deck);
        }
    }
    void BoardZoom(float factor){
        boardSpan=Clamp(boardSpan*factor,76,boardFull);
        boardCentre=boardSpan>=boardFull-.01f?boardOrigin:boardAnchor;
    }
    void AcceptStation(Station seat){
        if(briefing||roster.Count==0||closingMap)return;
        var c=cards[boardCursor];
        bool preview=boardNew;int area=sector;
        bool historical=!preview&&mode==Mode.Air;
        bool personal=boardFirst;
        ClearBoard();
        if(historical&&c.original==f&&seat==Station.Pilot)return;
        if((preview||historical)&&UseBriefing){
            StartCoroutine(Briefing(zoneNames[area],zoneInfo[area],TransferPreparation(c,area,historical,personal,seat)));
            return;
        }
        if(preview||historical)PrepareWaters(area,historical);
        FinishTransfer(c,seat,personal);
    }
    void FinishTransfer(UnitCard c,Station seat,bool personal){
        if(c.unit==null||!c.unit.Alive)return;
        view=personal||seat==Station.Engine||seat==Station.Scope||seat==Station.Tubes||seat==Station.Dive||seat==Station.Rear||seat==Station.Photo?1:0;
        TakeWatch(c.unit,seat);develop=0;sea.paper=0;
    }
}
