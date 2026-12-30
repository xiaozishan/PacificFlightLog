using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static class Hangar {
 [Serializable] class Pack { public Node[] parts; public Mat[] materials; public Tex[] textures; }
 [Serializable] class Tex { public bool wrap,flip,linear; }
 [Serializable] class Mat { public string name;public float[] rgb,emission,rep;public int tex,bump; public bool unlit,two,trans; public float rough,metal,opacity,cutoff,bumpScale; }
 [Serializable] class Node { public string name; public float[] xyz,rot,scale; public int p,vc;public bool visible,lines; public Sub[] sub;}
 [Serializable] class Sub {public int m,count;}
 static Dictionary<string,GameObject> sources=new Dictionary<string,GameObject>();
 static Dictionary<string,Texture2D> sharedMaps=new Dictionary<string,Texture2D>();
 static Color Col(float[] f,float a=1)=>new Color(f[0],f[1],f[2],a);
 static Vector3 Vec(float[] f)=>new Vector3(f[0],f[1],f[2]);
 public static Material ShaderMat(string path) => new Material(Resources.Load<Shader>("Shaders/"+path));
 // The exported airframe batches each leg and tyre. Split at their authored
 // index boundaries once at import so clones share the new rotating wheels.
 static void Axle(Transform leg,Mesh fixedPart,Material material,Vector3[] p,Vector3[] n,Vector2[] uv,Color[] rgba){
    bool tail=leg.name=="gearTail";
    if(fixedPart.vertexCount!=(tail?1940:4518))return;
    int pivot=tail?1622:1520;
    var at=tail?new Vector3(0,-.542f,-.162f):new Vector3(leg.name=="gearL"?.128f:-.128f,-1.166f,.128f);
    var tyre=new List<int>();var bolts=new List<int>();var face=fixedPart.triangles;
    for(int j=0;j<face.Length;j+=3){
       bool moving=(face[j]<pivot)==tail;
       var group=moving?tyre:bolts;
       for(int h=j;h<j+3;h++){if(((face[h]<pivot)==tail)!=moving)return;group.Add(face[h]-(moving&&!tail?pivot:0));}
    }
    if(tyre.Count==0||bolts.Count==0)return;
    fixedPart.SetTriangles(bolts,0);
    var o=new GameObject(leg.name+"Axle");o.transform.SetParent(leg,false);o.transform.localPosition=at;
    int start=tail?0:pivot,k=tail?pivot:p.Length-pivot;
    var pos=new Vector3[k];for(int j=0;j<k;j++)pos[j]=p[start+j]-at;
    var rim=new Mesh{name=o.name,vertices=pos,normals=new ArraySegment<Vector3>(n,start,k).ToArray(),uv=new ArraySegment<Vector2>(uv,start,k).ToArray(),colors=new ArraySegment<Color>(rgba,start,k).ToArray()};
    rim.SetTriangles(tyre,0);rim.RecalculateBounds();rim.UploadMeshData(true);
    o.AddComponent<MeshFilter>().sharedMesh=rim;o.AddComponent<MeshRenderer>().sharedMaterial=material;
 }
 // Use the same small vertex scratch arrays for every model, including
 // the highest-detail hull. For APK streams, reuse the decoded asset bytes.
 static readonly float[] dataBlock=new float[2048*12];
 static readonly byte[] readBlock=new byte[2048*48];
 static void Transfer(Stream stream,Array destination,int size){
    if(stream is MemoryStream ms&&ms.TryGetBuffer(out var storage)){
       if(size>ms.Length-ms.Position)throw new EndOfStreamException();
       Buffer.BlockCopy(storage.Array,storage.Offset+(int)ms.Position,destination,0,size);
       ms.Position+=size;return;
    }
    for(int done=0;done<size;){
       int count=stream.Read(readBlock,0,Math.Min(size-done,readBlock.Length));
       if(count==0)throw new EndOfStreamException();
       Buffer.BlockCopy(readBlock,0,destination,done,count);done+=count;
    }
 }
 public static void LoadModel(string id){if(!sources.ContainsKey(id))Source(id);}
 static GameObject Source(string id){
    GameObject root;
    if(!sources.TryGetValue(id,out root)){
       string src=Path.Combine(Application.streamingAssetsPath,id);
       if(!Cargo.Has(src+".json")){Debug.LogWarning("Missing model "+id);return new GameObject(id);}
       Pack a=JsonUtility.FromJson<Pack>(Cargo.ReadText(src+".json"));
       var mats=new Material[a.materials.Length];var maps=new Texture2D[a.textures.Length];
       for(int i=0;i<maps.Length;i++){
          var d=a.textures[i];string path=src+"_"+i+".png";string key=Cargo.TextureKey(path);byte[] bytes=null;
          if(key==null){
             bytes=Cargo.Bytes(path);
             using(var hash=System.Security.Cryptography.SHA256.Create())key=Convert.ToBase64String(hash.ComputeHash(bytes));
          }
          key+=d.linear.ToString()+d.wrap;
          if(!sharedMaps.TryGetValue(key,out var t)){
             t=new Texture2D(2,2,TextureFormat.RGBA32,true,d.linear); if(!t.LoadImage(bytes??Cargo.Bytes(path),true))throw new InvalidDataException(Path.GetFileName(path));
             t.wrapMode=d.wrap?TextureWrapMode.Repeat:TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;
             sharedMaps[key]=t;
          }
          maps[i]=t;
       }
       for(int i=0;i<mats.Length;i++){
          var d=a.materials[i]; bool glass=d.name=="canopyGlass", alpha=d.trans||d.opacity<.999f||glass;
          var m=mats[i]=ShaderMat(alpha?"Glazing":"Armor");m.name=d.name;if(d.name=="直通飞行甲板")m.SetFloat("_DeckTimber",1);m.SetColor("_Tint",Col(d.rgb,d.opacity));
          m.SetColor("_Emit",Col(d.emission));m.SetFloat("_Unlit",d.unlit?1:0);m.SetFloat("_Gloss",1-d.rough);
          m.SetFloat("_Metal",d.metal);m.SetFloat("_Cut",d.cutoff);m.SetFloat("_Cull",d.two||glass?0:2);
          m.SetFloat("_Glass",glass?1:0);if(alpha)m.renderQueue=glass?3020:3010;
          if(d.tex>=0){m.mainTexture=maps[d.tex];bool f=a.textures[d.tex].flip;m.mainTextureScale=new Vector2(d.rep[0],d.rep[1]*(f?1:-1));m.mainTextureOffset=new Vector2(d.rep[2],f?d.rep[3]:1-d.rep[3]);}
          if(d.bump>=0){m.SetTexture("_Relief",maps[d.bump]);m.SetFloat("_ReliefK",d.bumpScale);}
       }
       Transform[] tree=new Transform[a.parts.Length];
       using(var br=new BinaryReader(Cargo.Open(src+".bin"))){
         for(int i=0;i<a.parts.Length;i++){
           var d=a.parts[i];var obj=new GameObject(string.IsNullOrEmpty(d.name)?id+"."+i:d.name);
           var t=tree[i]=obj.transform;if(d.p>=0)t.SetParent(tree[d.p],false);
           t.localPosition=Vector3.Scale(Vec(d.xyz),new Vector3(1,1,-1));
           t.localRotation=new Quaternion(-d.rot[0],-d.rot[1],d.rot[2],d.rot[3]);t.localScale=Vec(d.scale);
           obj.SetActive(d.visible);int n=d.vc;if(n==0)continue;
           var mesh=new Mesh{name=obj.name,indexFormat=n>65000?IndexFormat.UInt32:IndexFormat.UInt16};
           var pos=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];var color=new Color[n];
           var b=dataBlock;
           for(int baseIndex=0;baseIndex<n;baseIndex+=2048){
             int count=Math.Min(n-baseIndex,2048);
             Transfer(br.BaseStream,b,count*48);
             for(int j=baseIndex,h=0;j<baseIndex+count;j++,h+=12){
             pos[j]=new Vector3(b[h],b[h+1],-b[h+2]);norm[j]=new Vector3(b[h+3],b[h+4],-b[h+5]);uv[j]=new Vector2(b[h+6],b[h+7]);color[j]=new Color(b[h+8],b[h+9],b[h+10],b[h+11]);
             }
           }
           mesh.vertices=pos;mesh.normals=norm;mesh.colors=color;mesh.uv=uv;mesh.subMeshCount=d.sub.Length;
           var mm=new Material[d.sub.Length];
           for(int s=0;s<d.sub.Length;s++){
             var sub=d.sub[s];int[] ix=new int[sub.count];Transfer(br.BaseStream,ix,ix.Length*4);
             if(!d.lines)for(int j=0;j<ix.Length;j+=3){int q=ix[j+1];ix[j+1]=ix[j+2];ix[j+2]=q;}
             mesh.SetIndices(ix,d.lines?MeshTopology.Lines:MeshTopology.Triangles,s,false);mm[s]=mats[sub.m];
           }
           if(id=="f4u"&&(d.name=="gearTail"||d.name=="gearL"||d.name=="gearR"))Axle(t,mesh,mm[0],pos,norm,uv,color);
           mesh.RecalculateBounds();mesh.UploadMeshData(id!="yamato");
           obj.AddComponent<MeshFilter>().sharedMesh=mesh;var r=obj.AddComponent<MeshRenderer>();r.sharedMaterials=mm;
           r.shadowCastingMode=(mm.Length>0&&mm[0].renderQueue>=3000)?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
         }
       }
       root=tree[0].gameObject;root.name=id;root.SetActive(false);sources[id]=root;
    }
    return root;
 }
 public static GameObject Get(string id){
    var root=Source(id);
    var clone=Object.Instantiate(root);clone.name=id;clone.SetActive(true);
    if(Sortie.TouchMode)VoyageLod.Attach(clone,id);
    return clone;
 }
}
public class Rig {
 public GameObject obj;
 public Transform t;
 Dictionary<string,Transform> byName=new Dictionary<string,Transform>();Vector3 horizon;
 static readonly string[] gearIds={"gearL","gearR","gearTail"};
 readonly bool mitchell,kate,hasDials;
 float poseSeconds,propPhase,propRPM=810;
 readonly Prop port,starboard;
 SeatPilot hands;
 bool occupied;
 float stick,trim,pedals;
 // The disk alone is radially symmetric. A faint moving blade image retains
 // the tip markings in the foreground without animating the entire nacelle.
 sealed class Prop {
   static Material moving;
   readonly Transform blades,disk;
   readonly MeshRenderer renderer;
   readonly Material stopped;
   public Prop(Transform blades,Transform disk){
     this.blades=blades;this.disk=disk;
     renderer=blades.GetComponent<MeshRenderer>();stopped=renderer.sharedMaterial;
     if(!moving){
       moving=Hangar.ShaderMat("Glazing");moving.name="Turning blades";
       moving.SetColor("_Tint",new Color(1,1,1,.072f));moving.renderQueue=3011;
     }
   }
   public void Set(bool parked,float angle){
     var mat=parked?stopped:moving;
     if(renderer.sharedMaterial!=mat){
       renderer.sharedMaterial=mat;
       renderer.shadowCastingMode=parked?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
     }
     blades.localRotation=disk.localRotation=Quaternion.AngleAxis(-angle,Vector3.forward);
   }
 }
 readonly List<Deckhand> cast=new List<Deckhand>();
 void Seat(float x,float y,float z,bool back=false){
    var pilot=new Deckhand(3,kate);var tr=pilot.obj.transform;tr.SetParent(t,false);
    tr.localPosition=new Vector3(x,y-1.124f,z+(back?.063f:-.063f));
    tr.localRotation=Quaternion.Euler(0,back?180:0,0);tr.localScale=Vector3.one*.937f;cast.Add(pilot);
 }
 public Rig(GameObject o,bool detailedPilot=true){
    obj=o;t=o.transform;foreach(var tr in o.GetComponentsInChildren<Transform>(true))byName[tr.name]=tr;
    hasDials=byName.TryGetValue("needleHorizon",out var p);
    if(hasDials)horizon=p.localPosition;
    mitchell=byName.ContainsKey("propBlurL")&&byName.ContainsKey("propBlurR");
    kate=byName.ContainsKey("propBlurMain")&&byName.ContainsKey("tailwheel");
    if(obj.name=="f4u"&&detailedPilot)Seat(0,1.14f,-1.421f);
    if(obj.name=="tbm"){Seat(0,1.375f,.04f);Seat(0,1.21f,-2.68f,true);}
    if(obj.name=="sb2c"){Seat(0,1.024f,-.11f);Seat(0,1.01f,-2.694f,true);}
    if(hasDials&&mitchell){
       Seat(-.349f,1.064f,3.102f);Seat(.349f,1.064f,3.102f);On("copilot",false);
    }
    if(hasDials&&kate){
       Seat(0,.801f,.389f);Seat(0,.754f,-.831f);Seat(0,.709f,-1.961f,true);
       On("rearGunner",false);On("navigator",false);
    }
    if(obj.name=="f4u")port=new Prop(byName["propeller"],byName["propBlur"]);
    if(hasDials&&(mitchell||kate)){
      string side=mitchell?"L":"Main";
      port=new Prop(byName["propeller"+side],byName["propBlur"+side]);
      if(mitchell)starboard=new Prop(byName["propellerR"],byName["propBlurR"]);
    }
 }
 public void On(string name,bool active){if(byName.TryGetValue(name,out var a)&&a.gameObject.activeSelf!=active)a.gameObject.SetActive(active);}
 public void Spin(string name,float z,float x=0,float y=0){if(byName.TryGetValue(name,out var a))a.localRotation=Quaternion.Euler(x,y,-z);}
 public void Pose(float time,bool cockpit=false,int rockets=8,bool bomb=true,float roll=0,float pitch=0,float rudder=0,bool stationary=false){
   float dt=Mathf.Max(0,time-poseSeconds);
   poseSeconds=time;
   if(obj.name=="f4u"){
      occupied=cockpit;
      if(cockpit&&hands==null)hands=new SeatPilot(t);
      if(hands!=null&&hands.root.activeSelf!=cockpit)hands.root.SetActive(cockpit);
      stick=roll;trim=pitch;pedals=rudder;
   }
   Spin("scoutLeft",time*5865);Spin("scoutRight",time*6110+41);
   Spin("aileronL",0,roll*18);Spin("aileronR",0,-roll*18);Spin("elevatorL",0,pitch*22);Spin("elevatorR",0,pitch*22);Spin("rudder",0,0,22*rudder);
   for(int i=0;i<cast.Count;i++){
      bool show=i>0||!cockpit;
      if(cast[i].obj.activeSelf!=show)cast[i].obj.SetActive(show);
      if(show)cast[i].Fly(time+2.18f*i,roll,pitch,rudder,i>0&&!mitchell);
   }
   On("pilot",!cockpit&&cast.Count==0);On("propeller",stationary||port!=null);On("propBlur",!stationary);
   if(port!=null){
     // Model reduction drive from the last engine sample, in simulation time.
     if(!stationary)propPhase=Mathf.Repeat(obj.name=="f4u"?time*7962f:propPhase+dt*propRPM*6f*(mitchell ? .5625f : .6875f),360);
     port.Set(stationary,stationary?0:propPhase);
     starboard?.Set(stationary,stationary?34:propPhase+34+time*7);
   }else if(mitchell){
     Spin("propBlurL",time*1185);Spin("propBlurR",time*1195);
     if(stationary){Spin("propellerL",time*27);Spin("propellerR",34+time*31);}
   }else if(kate){
     Spin("propBlurMain",time*1230);if(stationary)Spin("propellerMain",time*27);
   }else Spin("propBlur",time*1230);
   On("bomb",bomb);
   if(mitchell){
     Spin("rudderR",0,0,22*rudder);
     // AI gives one salvo flag. The player controls individual racks in HistoryStep.
     if(!hasDials){On("bomb1",bomb);On("bomb2",bomb);On("bomb3",bomb);}
   }
   if(mitchell||kate)return;
   for(int i=0;i<8;i++)On("rocket"+i,i<rockets);
 }
 public void RollTyres(float distance,float tailDistance,float compression){
    if(obj.name!="f4u")return;
    Spin("gearLAxle",0,Mathf.Repeat(distance*141.1243f,360));Spin("gearRAxle",0,Mathf.Repeat(distance*141.1243f,360));
    Spin("gearTailAxle",0,Mathf.Repeat(tailDistance*360.35f,360));
    for(int i=0;i<2;i++){
       if(!byName.TryGetValue(gearIds[i],out var a))continue;
       var p=a.localPosition;p.y=-.72f+Mathf.Clamp(compression,0,.085f);a.localPosition=p;
    }
 }
 public void Gear(float up,float degrees){
   if(up>.02f)RollTyres(0,0,0);
   up=Mathf.Clamp01(up);
   if(obj.name=="f4u"){
     float g=Mathf.Clamp01(up/.875f), open=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.842f,1,up));
     foreach(string id in new[]{"L","R"}){
       float s=id=="L"?-1f:1f; On("gear"+id,up<.928f);
       if(byName.TryGetValue("gear"+id,out var a))a.localRotation=Quaternion.AngleAxis(87*g,Vector3.right)*Quaternion.AngleAxis(-90*s*g,Vector3.up);
       Spin("wellOuter"+id,-s*open*93);Spin("wellInner"+id,s*open*93);
       Spin("wellFront"+id,0,-86*(1-g));Spin("tailDoor"+id,-s*open*84);
     }
     On("gearTail",up<.928f);Spin("gearTail",0,90*g);
   }else if(mitchell){
     // Unity +Z points forward. All three legs swing aft about transverse
     // pivots. The shared gearTail slot on the Mitchell is the NOSE strut.
     foreach(string id in gearIds){On(id,up<.997f);Spin(id,0,(id=="gearTail"?111f:106f)*up);}
   }else if(kate){
     // On the B5N2 only the mains fold inboard. Spin negates its Z argument.
     On("gearL",up<.997f);On("gearR",up<.997f);
     Spin("gearL",-91*up);Spin("gearR",91*up);
   }else foreach(string id in gearIds){
     On(id,up<.997f);if(byName.TryGetValue(id,out var a))a.localRotation=id=="gearTail"?Quaternion.Euler(-90*up,0,0):(obj.name=="tbm"||obj.name=="sb2c")?Quaternion.Euler(0,0,(obj.name=="tbm"?96:-91)*(id=="gearL"?-1:1)*up):Quaternion.AngleAxis(96*up,Vector3.right)*Quaternion.AngleAxis((id=="gearL"?-90:90)*up,Vector3.up);
   }
   Spin("flapL",0,-degrees);Spin("flapR",0,-degrees);
 }
 public void Meters(Flight f,float hour){
    if(mitchell||kate){
      // History passes a launch hour, while the Okinawa clock already advances.
      hour+=poseSeconds/3600f;
      propRPM=f.rpm;
    }
    if(occupied&&hands!=null)hands.Pose(poseSeconds,f.throttle,stick,trim,pedals);
    Spin("needleIAS",f.ias*1.94384f*1.8f);Spin("needleRPM",-150+f.rpm/15);
    Spin("needleAlt100",f.pos.y*3.28084f*.36f);Spin("needleAlt1000",f.pos.y*3.28084f*.036f);
    Spin("needleMAP",6*(f.map-30));Spin("needleVSI",-90+Mathf.Clamp(f.vel.y*196.85f/5000,-1,1)*145);
    Spin("needleCompass",f.yaw+205);Spin("needleHorizon",-f.bank);
    if(byName.TryGetValue("needleHorizon",out var h)) h.localPosition=horizon-Vector3.up*Mathf.Clamp(f.pitch*.00065f,-.02f,.02f);
    // The dial artwork uses a 24-hour outer scale and 60 minute ticks.
    Spin("needleTurn",Mathf.Clamp(f.yawRate*2,-22,22));Spin("needleClockHour",hour*15);Spin("needleClockMinute",hour*360);
    Spin("needleCHT",-65+f.heat*.325f);Spin("needleFuel",-145+f.fuel*290);
    Spin("needleHydraulic",-90+Mathf.Clamp01(f.rpm/1800)*137);Spin("needleVolt",-65+(f.rpm>550?28:20)*3.25f);
 }
}
