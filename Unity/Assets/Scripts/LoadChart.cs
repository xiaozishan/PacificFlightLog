using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;

public partial class Sortie{
    // On mobile keep touch events out of the simulation while instantiating
    // the fleet. Keep meshes and textures shared. A second visit uses the
    // same hangar, wings and deck templates rather than building duplicates.
    bool briefing;
    bool UseBriefing=>TouchMode&&!staging&&!simTest&&!guiTest;
    float briefProgress;
    string briefPlace,briefDate;
    double batchStart;
    bool NextBatch()=>Time.realtimeSinceStartupAsDouble-batchStart>=.013;
    IEnumerator Briefing(string title,string date,IEnumerator work){
        if(briefing)yield break;
        if(!fibre)InitPage();
        briefing=true;briefPlace=title;briefDate=date;briefProgress=0;
        sea.blur?.Reset();sea.blurReady=false;
        ClearHands();taps.Clear();
        bool wasRendering=cam.enabled;
        cam.enabled=false;
        try{
            yield return null;
            while(true){
                batchStart=Time.realtimeSinceStartupAsDouble;
                if(!work.MoveNext())break;
                yield return null;
            }
        }finally{
            cam.enabled=wasRendering;
            briefing=false;
            if(mode==Mode.Fleet||mode==Mode.Air)sea.Place(fleet);
            ClearHands();skipUiFrame=Time.frameCount;
        }
    }
    IEnumerator TransferPreparation(UnitCard selected,int area,bool live,bool personal,Station seat){
        var build=AssembleWatches(area,live);
        while(build.MoveNext())yield return null;
        briefProgress=.95f;
        if(NextBatch())yield return null;
        FinishTransfer(selected,seat,personal);
    }
    IEnumerator FlightPreparation(bool aiControl,bool skip){
        Hangar.LoadModel(PlaneKey);
        if(mission==0){
            bool launch=!skip&&type!=3;
            int n=launch?12:0;
            int total=n+ai.Length;
            for(int j=0;j<n;j++){
                if(!other[j])Ship(j).SetActive(false);
                briefProgress=.8f*(j+1)/total;
                if(NextBatch())yield return null;
            }
            for(int j=0;j<ai.Length;j++){
                BuildRaider(j);
                briefProgress=.8f*(n+j+1)/total;
                if(NextBatch())yield return null;
            }
        }else{
            Hangar.LoadModel(PlaneKey+"l");
            var hulls=mission==1?new[]{"cv8"}:mission==2?new[]{"maru"}:new[]{"akagi","bb48","bb43","bb37","bb46"};
            for(int j=0;j<hulls.Length;j++){
                Hangar.LoadModel(hulls[j]);
                briefProgress=.8f*(j+1)/hulls.Length;
                if(NextBatch())yield return null;
            }
        }
        GoFlying(aiControl,skip);
    }
    void BriefingPage(){
        float x=(w-695)*.5f,y=h*.5f;
        Box(0,0,w,h,linen);
        Box(0,0,w,h,Color.white,fibre);
        for(int i=-13;i<=13;i++)Line(32,y+i*42,w-32,y+i*42,Alpha(pen,.085f),1);
        Line(61,0,61,h,Alpha(seal,.49f));Line(66,0,66,h,Alpha(seal,.3f),1);
        Label("太平洋飞行日志     /     出动准备",x,y-103,505,22,seal,0,writing,true);
        Label(briefDate,x+387,y-103,307,20,pen,2,writing,true);
        Line(x,y-84,x+695,y-84,pen,1.4f);
        Label(briefPlace,x,y-25,512,43,pen,0,writing,true);
        Label(RoundToInt(briefProgress*100)+"%",x+487,y-25,207,29,seal,2,latin,true);
        Box(x,y+36,695,7,Alpha(pen,.16f));Box(x,y+36,695*briefProgress,7,seal);
        Label(briefProgress<.8f?"清点舰艇与机组":"核对岗位与航向",x,y+78,584,21,pen,0,writing);
    }
}
