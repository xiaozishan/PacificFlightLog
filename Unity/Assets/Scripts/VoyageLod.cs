using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Mobile-only, anonymous static render substitutes. No changes to the imported
// hierarchy, material instances, articulation, hit tests or firing transforms.
// Keep enabledForScene false in the gallery and whenever the lens is not ours.
[DisallowMultipleComponent]
public sealed class VoyageLod : MonoBehaviour {
    sealed class Pair {
        public Vector3 low,high;
        public Mesh medium,horizon;
    }
    static readonly Dictionary<string,Pair> library=new Dictionary<string,Pair>();
    static readonly List<VoyageLod> fleet=new List<VoyageLod>(48);
    static Material surface;
    static bool loaded,live;
    static Transform controlled;
    static Camera eye;
    public static Camera lens {
        get=>eye;
        set{if(eye==value)return;RestoreAll();eye=value;}
    }
    public static Transform focus {
        get=>controlled;
        set{
            if(controlled==value)return;
            controlled=value;
            if(!controlled)return;
            for(int i=0;i<fleet.Count;i++){
                var a=fleet[i];if(a&&a.Selected())a.SetLevel(0);
            }
        }
    }
    public static bool enabledForScene {
        get=>live;
        set{live=value;if(!live)RestoreAll();}
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){
        Camera.onPreCull-=BeforeRender;
        fleet.Clear();library.Clear();loaded=live=false;
        controlled=null;surface=null;eye=null;
    }
    static void RestoreAll(){
        for(int i=0;i<fleet.Count;i++)if(fleet[i])fleet[i].SetLevel(0);
    }

    static Vector3 ReadVector(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Mesh ReadHull(BinaryReader r,string name,Pair pair,byte[] lut){
        int n=r.ReadInt32(),count=r.ReadInt32();
        if(n<=0||n>=65535||count<=0||count>160000||count%3!=0)throw new InvalidDataException(name);
        var stream=r.ReadBytes(n*12);var vertices=new Vector3[n];var normals=new Vector3[n];var colors=new Color32[n];
        var scale=(pair.high-pair.low)/65535;
        for(int j=0,t=0;j<n;j++,t+=12){
            var v=new Vector3(stream[t]+256*stream[t+1],stream[t+2]+256*stream[t+3],stream[t+4]+256*stream[t+5]);
            vertices[j]=pair.low+Vector3.Scale(v,scale);
            normals[j]=new Vector3(stream[t+6]-128,stream[t+7]-128,stream[t+8]-128)/127;
            // A transverse section can pinch to a point at the stem.
            // The two tangents there coincide; use the outward end normal.
            if(normals[j].sqrMagnitude<.25f)
                normals[j]=v.z>=32767.5f?Vector3.forward:Vector3.back;
            colors[j]=new Color32(lut[stream[t+9]],lut[stream[t+10]],lut[stream[t+11]],255);
        }
        var indices=new ushort[count];
        Buffer.BlockCopy(r.ReadBytes(count*2),0,indices,0,count*2);
        var model=new Mesh{name=name,vertices=vertices,normals=normals,colors32=colors};
        model.SetIndices(indices,MeshTopology.Triangles,0,false);
        model.bounds=new Bounds((pair.high+pair.low)*.5f,pair.high-pair.low);
        // Wreck only cuts readable source skins.
        model.UploadMeshData(true);return model;
    }
    static void Load(){
        if(loaded)return;loaded=true;
        string file=Path.Combine(Application.streamingAssetsPath,"VoyageLod.bin");
        if(!Cargo.Has(file))return;
        try{
            byte[] lut=new byte[256];
            for(int i=0;i<256;i++)lut[i]=(byte)RoundToInt(255*GammaToLinearSpace(i/255f));
            using(var r=new BinaryReader(Cargo.Open(file))){
                if(r.ReadInt32()!=0x31444c56)throw new InvalidDataException("VoyageLod header");
                int count=r.ReadInt32();
                for(int i=0;i<count;i++){
                    string id=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
                    var pair=new Pair{low=ReadVector(r),high=ReadVector(r)};
                    pair.medium=ReadHull(r,id+" M",pair,lut);
                    pair.horizon=ReadHull(r,id+" H",pair,lut);
                    library[id]=pair;
                }
            }
            surface=Hangar.ShaderMat("Armor");
            surface.name="Distant fleet";
            surface.SetFloat("_Cull",0);surface.SetFloat("_Gloss",.32f);
            surface.SetFloat("_Metal",.14f);
        }catch(Exception ex){
            library.Clear();Debug.LogWarning("Distant fleet unavailable. "+ex.Message);
        }
    }

    Renderer[] skins;
    bool[] former;
    MeshFilter[] watched;
    Mesh[] original;
    MeshRenderer proxy;
    MeshFilter slot;
    Transform ship;
    Pair pair;
    Vector3 middle,size;
    int detail,candidate;
    float since;
    bool registered;
    public int Level=>detail;

    public static void Attach(GameObject hull,string id){
        if(!Application.isPlaying||Application.isEditor||!hull||string.IsNullOrEmpty(id))return;
        Load();
        if(!library.TryGetValue(id,out var data)||hull.GetComponent<VoyageLod>())return;
        var a=hull.AddComponent<VoyageLod>();
        a.pair=data;a.ship=hull.transform;
        a.middle=(data.high+data.low)*.5f;a.size=data.high-data.low;
        a.skins=hull.GetComponentsInChildren<Renderer>(true);
        a.former=new bool[a.skins.Length];
        if(id=="yamato"||id=="yamatohelm"){
            var primary=new List<MeshFilter>();
            foreach(var f in hull.GetComponentsInChildren<MeshFilter>(true)){
                if(f.sharedMesh&&f.transform.parent==a.ship)primary.Add(f);
            }
            a.watched=primary.ToArray();
            a.original=new Mesh[a.watched.Length];
            for(int i=0;i<a.watched.Length;i++)a.original[i]=a.watched[i].sharedMesh;
        }
        if(a.isActiveAndEnabled)a.Register();
    }
    void Register(){
        if(registered||pair==null)return;
        registered=true;
        if(fleet.Count==0)Camera.onPreCull+=BeforeRender;
        fleet.Add(this);
    }
    void OnEnable(){Register();}
    void OnDisable(){
        if(!registered)return;
        SetLevel(0);registered=false;fleet.Remove(this);
        if(fleet.Count==0)Camera.onPreCull-=BeforeRender;
    }
    void OnDestroy(){
        OnDisable();
        if(proxy)Destroy(proxy.gameObject);
    }
    bool Selected()=>controlled&&(controlled==ship||controlled.IsChildOf(ship));
    bool Damaged(){
        if(watched==null)return false;
        for(int j=0;j<watched.Length;j++)
            if(!watched[j]||watched[j].sharedMesh!=original[j])return true;
        // When the magazines rupture Wreck hides every intact renderer.
        return skins.Length>0&&skins[0]&&!skins[0].enabled;
    }
    void CreateProxy(){
        var o=new GameObject("Distant ship silhouette");
        o.transform.SetParent(ship,false);o.layer=gameObject.layer;
        slot=o.AddComponent<MeshFilter>();
        proxy=o.AddComponent<MeshRenderer>();proxy.forceRenderingOff=true;
        proxy.sharedMaterial=surface;proxy.shadowCastingMode=ShadowCastingMode.Off;
        proxy.receiveShadows=false;proxy.lightProbeUsage=LightProbeUsage.Off;
        proxy.reflectionProbeUsage=ReflectionProbeUsage.Off;
        proxy.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
    }
    void SetLevel(int next){
        candidate=next;if(next==detail)return;
        if(next==0){
            if(proxy){proxy.forceRenderingOff=true;slot.sharedMesh=null;proxy.localBounds=new Bounds(Vector3.zero,Vector3.zero);}
            for(int j=0;j<skins.Length;j++)if(skins[j]&&!former[j])skins[j].forceRenderingOff=false;
        }else{
            if(!proxy)CreateProxy();
            slot.sharedMesh=next==1?pair.medium:pair.horizon;
            proxy.localBounds=slot.sharedMesh.bounds;proxy.gameObject.layer=gameObject.layer;
            if(detail==0){
                for(int j=0;j<skins.Length;j++){
                    var r=skins[j];if(!r)continue;
                    former[j]=r.forceRenderingOff;
                    if(!former[j])r.forceRenderingOff=true;
                }
            }
            proxy.forceRenderingOff=false;
        }
        detail=next;
    }
    // Evaluate once the lens and the floating origin have their final frame
    // transforms. Off-axis ship views use the projected long axis, not merely
    // the world distance; looking down the bow retains a physical near zone.
    static void BeforeRender(Camera cam){
        if(cam!=eye||!live)return;
        if(cam.orthographic){RestoreAll();return;}
        float h=Max(1,cam.scaledPixelHeight);
        float focal=.5f*h/Max(.004f,Tan(.5f*cam.fieldOfView*Deg2Rad));
        float threshold=Clamp(.405f*h,276,465);
        var t=cam.transform;var at=t.position;var dir=t.forward;
        float now=Time.unscaledTime;
        for(int i=0;i<fleet.Count;i++){
            var a=fleet[i];if(a)a.Resolve(at,dir,focal,threshold,now);
        }
    }
    void Resolve(Vector3 at,Vector3 dir,float focal,float threshold,float now){
        if(Selected()||Damaged()){SetLevel(0);return;}
        var v=ship.TransformPoint(middle)-at;
        float distance=Max(.1f,v.magnitude);
        var scale=ship.lossyScale;
        float len=Abs(scale.z*size.z);
        if(distance<Max(118,len*1.07f+58)){SetLevel(0);return;}
        float along=Abs(Vector3.Dot(v,ship.forward))/distance;
        float projected=len*Sqrt(Max(0,1-along*along))+Max(Abs(size.x*scale.x),Abs(size.y*scale.y))*(.22f+.82f*along);
        float depth=Max(distance*.63f,Vector3.Dot(v,dir)-.32f*len*along);
        float px=focal*projected/depth;
        // The two bands deliberately do not overlap. A camera cut to a close
        // view is immediate, receding ships have to settle before a downgrade.
        int next=px>=threshold*(detail==0?.90f:1.06f)?0:
                 px<threshold*(detail==2?.373f:.306f)?2:1;
        if(next<=detail){SetLevel(next);return;}
        if(candidate!=next){candidate=next;since=now;}
        if(now-since>=.105f||px<threshold*.193f)SetLevel(next);
    }
}
