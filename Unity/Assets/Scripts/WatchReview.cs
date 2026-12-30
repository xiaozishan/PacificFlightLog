using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;

public partial class Sortie {
    // The player and release tests use the same camera, UI, shots, and
    // simulated entities. No diagnostic scene content in a normal game.
    void ReviewWatches(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        string folder=Switch("fleetcheck");
        if(folder==null)return;
        staging=true;StartCoroutine(InspectWatch(folder));
#endif
    }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    string watchFolder;
    int fails,checks;
    HashSet<string> viewsWanted;
    IEnumerator InspectWatch(string folder){
        var tests=InspectSteps(folder);
        while(true){
            object next;
            try{
                if(!tests.MoveNext())break;next=tests.Current;
            }catch(System.Exception ex){Debug.LogException(ex);fails++;break;}
            yield return next;
        }
        Debug.Log("STATION TEST RESULT "+(fails==0?"PASS":"FAIL")+" checks="+checks+" failures="+fails);
        Application.Quit(fails==0?0:1);
    }
    bool FindOnlyOneTaskForce(){
        int count=0;
        foreach(var root in gameObject.scene.GetRootGameObjects()){
            if(root.name=="Transferable watches"&&root.activeInHierarchy)count++;
        }
        return count==1;
    }
    void Confirm(bool ok,string label){
        checks++;
        if(!ok){fails++;Debug.LogError("STATION CHECK failed "+label);}
    }
    void PhotoCheck(string file){
        if(viewsWanted!=null&&!viewsWanted.Contains(file))return;
        if(TouchMode){
           VoyageLod.enabledForScene=mode==Mode.Fleet||mode==Mode.Air;
           VoyageLod.focus=own!=null?own.tr:null;
        }
        sea.Place(fleet);
        var tex=new Texture2D(guiTest.width,guiTest.height,TextureFormat.RGB24,false);
        var before=RenderTexture.active;bool srgb=GL.sRGBWrite;
        cam.Render();RenderTexture.active=guiTest;GL.sRGBWrite=guiTest.sRGB;
        GL.PushMatrix();
        try{
            UISize(guiTest.width,guiTest.height);GL.LoadPixelMatrix(0,w,h,0);
            GL.Clear(true,false,Color.clear);DrawUI();
        }finally{GL.PopMatrix();GL.sRGBWrite=srgb;}
        tex.ReadPixels(new Rect(0,0,guiTest.width,guiTest.height),0,0);RenderTexture.active=before;
        File.WriteAllBytes(Path.Combine(watchFolder,file+".png"),tex.EncodeToPNG());Destroy(tex);
        Debug.Log("FRAMED "+file);
    }
    void GoToSeat(int row,Station role,int eye=1){
        var a=taskForce[row];Confirm(a.Alive,"unavailable "+row);
        if(!a.Alive)return;
        view=eye;
        TakeWatch(a,role,false);noted=0;
        Confirm(job==role&&own==a,"wrong station "+role+" "+a.label);
        Confirm(cam.transform.position.sqrMagnitude<1e13f,"invalid eye "+a.label);
    }
    void PassWatch(float seconds){
        float start=watchTime;int n=RoundToInt(seconds*60);
        for(int k=0;k<n;k++){
            SimulateWatch(1f/60);
            if((k+1)%5==0||k==n-1)RefreshWatch(1f/12);
        }
        Confirm(Abs(watchTime-(start+seconds))<.1f,"step time");
        foreach(var a in taskForce){
            Confirm(a.Pos.sqrMagnitude<1e13f&&a.hp<=1.01f,"movement "+a.label);
        }
    }
    IEnumerator InspectSteps(string path){
        watchFolder=path;Directory.CreateDirectory(path);
        if(Switch("frames")!=null)viewsWanted=new HashSet<string>(Switch("frames").Split(','));
        guiTest=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        guiTest.Create();cam.targetTexture=guiTest;cam.enabled=false;proofInk=new Material(sans.material);
        yield return new WaitForSecondsRealtime(.6f);
        Menu();LogbookScene(2);PhotoCheck("log");
        settings=true;PhotoCheck("options");settings=false;
        ShowBoard();BoardTick(1);PhotoCheck("index");boardRegions=true;PhotoCheck("areas");boardRegions=false;
        Confirm(cards.Count==49,"49 units on opening map");
        SelectCard(0);AcceptStation(Station.Helm);
        Confirm(mode==Mode.Fleet&&sector==0&&taskForce.Count==49,"home to sea");
        var yam=own;PassWatch(.25f);noted=0;PhotoCheck("battle");
        GoToSeat(0,Station.Helm);PhotoCheck("bridge");
        ShowBoard();BoardTick(.18f);PhotoCheck("lapHalf");BoardTick(.2f);PhotoCheck("lap");
        boardList=true;PhotoCheck("roster");boardList=false;
        SelectCard(0);AcceptStation(Station.Engine);noted=0;PhotoCheck("engine");
        Confirm(own==yam&&own.tr==yam.tr&&cam.cullingMask==(1<<27),"engine keeps unit");
        GoToSeat(0,Station.Main);PhotoCheck("main");
        GoToSeat(0,Station.Second);PhotoCheck("secondary");
        GoToSeat(0,Station.Flak);PhotoCheck("antiair");
        GoToSeat(0,Station.Deck,0);PassWatch(.2f);PhotoCheck("walk");
        GoToSeat(0,Station.Deck);PhotoCheck("sailorEye");
        if(Switch("longcheck")!=null){
            for(int k=0;k<4;k++){
                eyeYaw=DeckPath.Yaw(own.hull)+k*57-83;
                RefreshWatch(.04f);
                PhotoCheck("crew"+k);
            }
            GoToSeat(1,Station.Deck,0);PassWatch(.5f);PhotoCheck("cruiserWatch");
            GoToSeat(3,Station.Deck);PassWatch(.5f);PhotoCheck("escortWatch");
        }
        GoToSeat(0,Station.Lookout);PhotoCheck("lookout");
        GoToSeat(10,Station.Pilot);PhotoCheck("corsair");
        GoToSeat(25,Station.Rear);PhotoCheck("gunner");
        GoToSeat(37,Station.Rear);PhotoCheck("turret");
        GoToSeat(37,Station.Pilot);PhotoCheck("tbm");
        GoToSeat(10,Station.Pilot,0);ShowBoard();BoardTick(1);PhotoCheck("sideMap");
        ChooseArea(1);PhotoCheck("nightChart");AcceptStation(Station.Dive);noted=0;
        Confirm(InBoat&&job==Station.Dive&&cam.cullingMask==(1<<28),"Balao room");
        PhotoCheck("sub");GoToSeat(15,Station.Scope);PhotoCheck("scope");
        GoToSeat(15,Station.Tubes);PhotoCheck("tubes");
        Confirm(torpedoRoom!=null&&torpedoRoom.root.activeInHierarchy&&!controlRoom.root.activeSelf,"separate forward room");
        tubeIndex=8;RefreshWatch(.01f);PhotoCheck("astern");
        Confirm(Vector3.Dot(own.tr.forward,cam.transform.forward)<-.9f,"aft view");
        TakeWatch(own,Station.Deck,false);Confirm(job==Station.Tubes,"deck locked while submerged");
        GoToSeat(15,Station.Engine);PhotoCheck("diesels");
        GoToSeat(15,Station.Dive,0);PhotoCheck("undersea");
        Confirm(tubeIndex==8,"selected tube per boat");
        tubeIndex=0;
        if(!TouchMode || Switch("allchecks")!=null){
            var boat=own;float startDepth=own.drive.depth;own.drive.depthOrder=startDepth+15;
            handSub=true;PassWatch(3);
            Confirm(boat.ready!=1023&&boat.drive.depth>startDepth,"dive and torpedo");
            int before=boat.ready;GoToSeat(16,Station.Scope);GoToSeat(15,Station.Tubes);
            Confirm(boat.ready==before&&tubeIndex==1,"tube state persists");
            PhotoCheck("reload");
        }
        yield return null;
        FreeAction(2,0,false);GoToSeat(0,Station.Deck);PassWatch(1);PhotoCheck("flightDeck");
        GoToSeat(0,Station.Helm);PhotoCheck("carrier");
        GoToSeat(12,Station.Pilot);PhotoCheck("first");
        GoToSeat(21,Station.Pilot);PhotoCheck("queue");
        if(Switch("longcheck")!=null){
            freePilot=true;PassWatch(175);
            Confirm(taskForce.FindAll(a=>a.id=="f4u"&&!a.sailing&&a.Alive).Count==15,"15 aircraft airborne");
            PhotoCheck("departed");
        }
        FreeAction(3,10,false);GoToSeat(10,Station.Pilot);PhotoCheck("jake");view=2;RefreshWatch(0);PhotoCheck("jakeDial");
        GoToSeat(11,Station.Pilot);PhotoCheck("mariner");GoToSeat(11,Station.Photo);PhotoCheck("observe");
        GoToSeat(12,Station.Pilot);PhotoCheck("hellcat");
        FreeAction(4,1,false);GoToSeat(1,Station.Pilot);PhotoCheck("mitchell");GoToSeat(1,Station.Photo);PhotoCheck("bombardier");
        yield return null;
        FreeAction(5,0,false);GoToSeat(0,Station.Helm);PhotoCheck("rabaulBridge");
        GoToSeat(6,Station.Rear);PhotoCheck("strafer");
        FreeAction(6,5,false);GoToSeat(5,Station.Pilot);PhotoCheck("kate");
        GoToSeat(4,Station.Deck);PhotoCheck("akagi");
        Confirm(FindOnlyOneTaskForce(),"one active formation in a single frame");
        GoToSeat(0,Station.Main,0);PhotoCheck("row");
        yield return null;
        FreeAction(7,0,false);GoToSeat(0,Station.Main,0);
        priority=taskForce[4];track=fullSalvo=handFire=true;smartHelm=true;
        PassWatch(.5f);PhotoCheck("aim");
        PassWatch(12);PhotoCheck("salvo");
        Debug.Log("STATION GUN time="+watchTime+" active="+ballistics.Active+" impacts="+ballistics.Impacts+" obstruction="+ActiveGun.masked+" reload="+ActiveGun.remaining+" error="+ActiveGun.error);
        var reload=ActiveGun.remaining;
        Confirm(reload>0,"main battery fired");
        handFire=false;GoToSeat(0,Station.Engine);GoToSeat(0,Station.Main);
        Confirm(Abs(reload-ActiveGun.remaining)<.1f,"reload persists");
        if(Switch("longcheck")!=null){
            PassWatch(35);
            Confirm(ballistics.Impacts>0,"damage");
        }
        paused=true;PhotoCheck("pause");help=true;PhotoCheck("help");help=paused=false;
        yield return null;
        QuitFree();mission=type=0;Launch(true,false);Air(.05f,false);
        ShowBoard();BoardTick(.48f);PhotoCheck("pilotboard");
        int carrierIndex=cards.FindIndex(c=>c.hull==10);
        Confirm(carrierIndex>=0,"live carrier");
        if(carrierIndex>=0){
            SelectCard(carrierIndex);AcceptStation(Station.Helm);PassWatch(.15f);
            Confirm(own.hull==10&&taskForce.Exists(c=>c.Air&&c.id=="f4u"),"handover at launch");
            PhotoCheck("handover");
        }
        if(Switch("longcheck")!=null){
            for(int m=0;m<4;m++){
                QuitFree();SelectMission(m);type=0;Launch(true,true);
                if(m==0)Air(.05f,false);else HistoryStep(.05f,false);
                var plane=f;var model=PlaneKey;
                ShowBoard();BoardTick(.48f);PhotoCheck("campaign"+m);
                int at=cards.FindIndex(c=>c.original==plane);
                Confirm(at>=0&&cards[at].id==model,"original pilot "+m);
                int next=cards.FindIndex(c=>m==1?c.hull<0&&c.original==null:c.hull>=0);
                Confirm(next>=0,"campaign has other units "+m);
                if(next>=0){
                    SelectCard(next);
                    AcceptStation(m==1?Station.Pilot:Station.Helm);
                    Confirm(mode==Mode.Fleet&&sector==(m==0?0:m+3),"live operation handover "+m);
                    var restored=taskForce.Find(q=>q.pilot==plane);
                    Confirm(restored!=null&&restored.id==model,"original plane still present "+m);
                    PassWatch(.1f);PhotoCheck("changed"+m);
                    ShowBoard();BoardTick(.48f);
                    int original=cards.FindIndex(c=>c.unit==restored);
                    Confirm(original>=0,"live pilot available "+m);
                    if(original>=0){SelectCard(original);AcceptStation(Station.Pilot);Confirm(own.pilot==plane,"handback "+m);}
                }
                yield return null;
            }
            SelectMission(0);
        }
        QuitFree();Confirm(mode==Mode.Home&&cam.cullingMask==WaterView&&sea.zone==null,"return");
        PhotoCheck("return");
        cam.targetTexture=null;Destroy(proofInk);guiTest.Release();Destroy(guiTest);
    }
#endif
}
