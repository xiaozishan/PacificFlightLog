using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Dedicated observer and defensive positions for free takeover. Bow and ventral
// stations are cut in a local renderer instance and the shared aircraft is never
// edited. See work/AirCrewGeometry.cjs for the sight and seat geometry.
// SB2C gun truck https://www.si.edu/newsdesk/releases/national-air-and-space-museum-unveils-helldiver
// TBF/TBM https://www.history.navy.mil/content/dam/nhhc/research/histories/naval-aviation/naval-aircraft/pdfs/tbm-3s.pdf
// PBM https://www.aahs-online.org/resources/e-library/fm/1944-PBM-Mariner-Flight-Manual.pdf
// B-25B https://historynet.com/dick-cole-last-of-the-doolittle-raiders/
// B5N2 https://www.pearlharboraviationmuseum.org/news/blog-archives/nakajima-b5n2-kate-type-97-3-carrier-attack-aircraft-at-pearl-harbor/
// E13A1 https://pacificwrecks.com/aircraft/e13a/tech.html
// The manual firing stops and optical frames are conservative reconstructions,
// not measured factory calibrations. The B-25D has a solid strafer nose.
public sealed class AirCrewPost : IDisposable {
    public Vector3 Eye { get; private set; }
    public Vector3 Direction { get; private set; }
    public Vector3 Muzzle { get; private set; }
    public Quaternion Rotation { get; private set; }
    public float Fov { get; private set; }
    public int Caliber => RoundToInt(CaliberMm);
    public float CaliberMm { get; private set; }
    public bool CanShoot { get; private set; }
    public int Barrels => station.barrels==null?0:station.barrels.Length;
    public float Azimuth => yaw;
    public float Elevation => pitch;
    public bool Observation => observation;
    public bool Visible => shown;

    sealed class Station {
        public Vector3 at;
        public float heading,up,sector,minimum,maximum,length;
        public float[] barrels;
        public string weapon;
    }
    sealed class Part {
        public Mesh mesh;
        public Material surface;
    }
    sealed class Patch {
        public string piece;
        public int offset,n,indices;
        public int[] skip;
        public float[] added;
        public Mesh result;
        public Mesh Make(BinaryReader file) {
            if(result)return result;
            file.BaseStream.Position=offset;
            int count=n+added.Length/12;
            var raw=new float[count*12];
            Buffer.BlockCopy(file.ReadBytes(n*48),0,raw,0,n*48);
            Array.Copy(added,0,raw,n*12,added.Length);
            var pos=new Vector3[count];var normal=new Vector3[count];
            var uv=new Vector2[count];var colors=new Color[count];
            for(int j=0,i=0;j<count;j++,i+=12){
                float s=j<n?-1:1;
                pos[j]=new Vector3(raw[i],raw[i+1],s*raw[i+2]);
                normal[j]=new Vector3(raw[i+3],raw[i+4],s*raw[i+5]).normalized;
                uv[j]=new Vector2(raw[i+6],raw[i+7]);
                colors[j]=new Color(raw[i+8],raw[i+9],raw[i+10],raw[i+11]);
            }
            var ix=new int[indices];Buffer.BlockCopy(file.ReadBytes(4*indices),0,ix,0,indices*4);
            var kept=new List<int>(indices+count-n);
            for(int j=0,i=0;j<indices;){
                if(i<skip.Length&&j==skip[i]){j+=skip[i+1];i+=2;continue;}
                kept.Add(ix[j]);kept.Add(ix[j+2]);kept.Add(ix[j+1]);j+=3;
            }
            for(int j=n;j<count;j++)kept.Add(j);
            result=new Mesh{name=piece+" / crew opening",indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            result.vertices=pos;result.normals=normal;result.uv=uv;result.colors=colors;
            result.SetTriangles(kept,0);result.UploadMeshData(true);
            return result;
        }
    }
    sealed class Swap {
        public MeshFilter slot;
        public Mesh normal,staffed;
        public void Set(bool on){
            if(!slot)return;
            if(on){normal=slot.sharedMesh;slot.sharedMesh=staffed;}
            else if(slot.sharedMesh==staffed)slot.sharedMesh=normal;
        }
    }
    static readonly Dictionary<string,Station> info=new Dictionary<string,Station>();
    static readonly Dictionary<string,Part[]> shapes=new Dictionary<string,Part[]>();
    static readonly Dictionary<string,List<Patch>> ports=new Dictionary<string,List<Patch>>();
    static readonly Material[] finish=new Material[6];
    static readonly Color[] tone=new Color[256];
    static string Key(string id,bool observation)=>id+(observation?"/observer":"/gunner");
    static string Decode(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static string TypeOf(string id){
        switch(id){
            case "tbml":return "tbm";case "sb2cl":return "sb2c";case "b25bl":return "b25b";
            case "b25dl":return "b25d";case "katel":return "kate";default:return id;
        }
    }
    public static bool Supports(string id,bool observation){
        switch(TypeOf(id)){
            case "sb2c":case "tbm":case "b25b":case "b25d":case "kate":case "jake":case "mariner":return true;
            default:return false;
        }
    }
    static void ReadPack(){
        if(info.Count!=0)return;
        for(int i=0;i<tone.Length;i++){
            float f=Mathf.GammaToLinearSpace(i/255f);tone[i]=new Color(f,f,f,1);
        }
        for(int i=0;i<finish.Length;i++){
            var m=finish[i]=Hangar.ShaderMat(i==2?"Glazing":"Armor");
            m.name="Crew station "+i;
            m.SetFloat("_Cull",0);m.SetFloat("_Gloss",i==2?.92f:i==1?.64f:i==3?.17f:.36f);
            m.SetFloat("_Metal",i==1?.47f:i==0?.14f:0);
            m.SetFloat("_Unlit",i==4?1:i==5?.67f:.102f);
            if(i==2){m.renderQueue=3023;m.SetColor("_Tint",new Color(1,1,1,.086f));m.SetFloat("_Glass",0);}
            if(i==4)m.SetColor("_Emit",new Color(.63f,.187f,.024f));
        }
        using(var r=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,"AirCrew.bin")))){
            if(r.ReadInt32()!=0x41435031)throw new InvalidDataException("Aircrew geometry");
            for(int group=r.ReadInt32();group>0;group--){
                string k=Decode(r);var parts=shapes[k]=new Part[r.ReadInt32()];
                for(int h=0;h<parts.Length;h++){
                    int m=r.ReadInt32(),n=r.ReadInt32(),count=r.ReadInt32();
                    var pos=new Vector3[n];var nor=new Vector3[n];var col=new Color[n];
                    for(int i=0;i<n;i++){
                        pos[i]=V(r);nor[i]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte())/127;
                        col[i]=new Color(tone[r.ReadByte()].r,tone[r.ReadByte()].r,tone[r.ReadByte()].r,1);
                    }
                    int[] ix=new int[count];for(int i=0;i<count;i++)ix[i]=r.ReadUInt16();
                    var mesh=new Mesh{name=k,vertices=pos,normals=nor,colors=col};
                    mesh.SetTriangles(ix,0);mesh.UploadMeshData(true);
                    parts[h]=new Part{mesh=mesh,surface=finish[m]};
                }
            }
            for(int i=r.ReadInt32();i>0;i--){
                string id=Decode(r);bool obs=r.ReadInt32()!=0;
                var st=info[Key(id,obs)]=new Station{at=V(r),heading=r.ReadSingle(),up=r.ReadSingle(),sector=r.ReadSingle(),minimum=r.ReadSingle(),maximum=r.ReadSingle()};
                if(obs)continue;
                st.weapon=Decode(r);st.barrels=new float[r.ReadInt32()];
                for(int j=0;j<st.barrels.Length;j++)st.barrels[j]=r.ReadSingle();
                st.length=r.ReadSingle();
            }
            for(int i=r.ReadInt32();i>0;i--){
                string key=Key(Decode(r),r.ReadInt32()!=0);
                var p=new Patch{piece=Decode(r),offset=r.ReadInt32(),n=r.ReadInt32(),indices=r.ReadInt32(),skip=new int[2*r.ReadInt32()]};
                for(int j=0;j<p.skip.Length;j++)p.skip[j]=r.ReadInt32();
                int count=r.ReadInt32()*12;p.added=new float[count];
                Buffer.BlockCopy(r.ReadBytes(count*4),0,p.added,0,count*4);
                if(!ports.TryGetValue(key,out var a))ports[key]=a=new List<Patch>();
                a.Add(p);
            }
        }
    }

    readonly string id;
    readonly Transform aircraft,root,turn,tilt;
    readonly Transform[] moving;
    readonly GameObject gloves;
    readonly Station station;
    readonly bool observation;
    readonly List<Swap> swaps=new List<Swap>();
    readonly List<Renderer> occupants=new List<Renderer>();
    readonly List<bool> forced=new List<bool>();
    bool shown,masked,disposed;
    float yaw,pitch;
    Transform Node(string name,Transform parent){
        var obj=new GameObject(name);obj.layer=aircraft.gameObject.layer;
        obj.transform.SetParent(parent,false);return obj.transform;
    }
    Transform Attach(string name,Transform parent){
        var group=Node(name,parent);
        foreach(var s in shapes[name]){
            var go=Node(s.surface.name,group).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=s.mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=s.surface;r.shadowCastingMode=ShadowCastingMode.Off;
        }
        return group;
    }
    void Register(Transform t){
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)){occupants.Add(r);forced.Add(false);}
    }
    void HideSeat(bool hide){
        if(masked==hide)return;
        for(int j=0;j<occupants.Count;j++){
            var r=occupants[j];if(!r)continue;
            if(hide)forced[j]=r.forceRenderingOff;
            r.forceRenderingOff=hide||forced[j];
        }
        masked=hide;
    }
    public AirCrewPost(Rig plane,string id,bool observation){
        if(plane==null||!Supports(id,observation))throw new ArgumentException("Unsupported crew station");
        this.id=TypeOf(id);this.observation=observation;aircraft=plane.t;
        ReadPack();
        station=info[Key(this.id,observation)];
        string asset=TypeOf(plane.obj.name)==this.id?plane.obj.name:id;
        if(ports.TryGetValue(Key(asset,observation),out var mods)){
            using(var file=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,asset+".bin")))){
                foreach(var mod in mods){
                    var t=aircraft.Find(mod.piece);if(!t)continue;
                    var f=t.GetComponent<MeshFilter>();
                    if(f&&f.sharedMesh&&f.sharedMesh.vertexCount==mod.n)
                       swaps.Add(new Swap{slot=f,staffed=mod.Make(file)});
                }
            }
        }
        // Detailed crew are separate LOD rigs. Hide only the selected seat and
        // do not interfere with Rig.Pose, which still flies the other crew.
        foreach(Transform tr in aircraft){
            Vector3 p=tr.localPosition;
            if(tr.GetComponent<LODGroup>()){
               bool match=this.id=="kate"?Abs(p.z+(observation?.831f:1.961f))<.21f:
                    this.id=="sb2c"||this.id=="tbm"&&!observation?p.z< -2:
                    this.id=="b25d"&&observation&&p.x>.2f;
               if(match)Register(tr);
            }
            if(this.id=="kate"&&tr.name==(observation?"navigator":"rearGunner")||
               this.id=="b25d"&&observation&&tr.name=="copilot")Register(tr);
        }
        root=Node(observation?"Observer station":"Defensive armament",aircraft);
        root.gameObject.SetActive(false);root.localPosition=station.at;
        turn=Node("Traverse",root);tilt=Node("Elevation",turn);
        yaw=station.heading;pitch=station.up;
        if(observation){
            if(this.id=="tbm"||this.id=="mariner")Attach(this.id+"-port",root).localRotation=Quaternion.Euler(0,90,0);
            Attach(this.id=="b25b"?"Greening":this.id=="jake"||this.id=="kate"?"Konica":"Fairchild",tilt);
        }else{
            string mount=this.id=="jake"?"kate":this.id=="b25d"?"b25b":this.id;
            Attach(mount+"-seat",turn);Attach(mount+"-cradle",tilt);
            gloves=Attach(mount+"-hands",tilt).gameObject;
            moving=new Transform[Barrels];for(int j=0;j<Barrels;j++)moving[j]=Attach(station.weapon,tilt);
            CaliberMm=station.weapon=="Type92"?7.7f:station.weapon=="AN-M2-30"?7.62f:12.7f;
        }
        Pose(0,0,0,false,false,true);
    }

    public void Show(bool visible){
        if(disposed||shown==visible)return;
        shown=visible;root.gameObject.SetActive(visible);
        foreach(var s in swaps)s.Set(visible);
        if(!visible){HideSeat(false);CanShoot=false;}
    }
    // Local-space silhouette blocks. Test both bores, including fin and
    // stabiliser, engine arcs and the cockpit roof in forward quadrants.
    static bool Block(Ray r,float x,float y,float z,float dx,float dy,float dz){
        return new Bounds(new Vector3(x,y,z),new Vector3(dx,dy,dz)).IntersectRay(r);
    }
    bool Forbidden(Ray r){
        switch(id){
            case "sb2c":
                return Block(r,0,1.78f,-5.97f,.46f,2.56f,2.57f)||Block(r,0,.78f,-5.81f,5.74f,.32f,2.47f)||
                       Block(r,0,.43f,-4.55f,1.12f,1.29f,2.49f);
            case "tbm":
                return Block(r,0,1.58f,-7.39f,.4f,2.36f,2.29f)||Block(r,0,.82f,-7.12f,6.44f,.33f,2.23f)||
                       Block(r,0,.53f,-4.83f,1.35f,1.04f,3.2f)||Block(r,0,1.07f,-.58f,1.08f,1.09f,2.99f)||
                       Block(r,0,.11f,-.59f,16.55f,.93f,3.74f);
            case "kate":case "jake":
                return Block(r,0,1.2f,-5.82f,.37f,1.98f,2.32f)||Block(r,0,.41f,-5.8f,4.95f,.37f,2.03f)||
                       Block(r,0,.12f,-3.9f,.93f,.98f,2.41f);
            case "b25b":case "b25d":
                return Block(r,0,.41f,-8.64f,6.72f,.74f,2.48f)||Block(r,3.37f,1.31f,-8.65f,.48f,3.14f,2.43f)||
                       Block(r,-3.37f,1.31f,-8.65f,.48f,3.14f,2.43f)||Block(r,0,.21f,-6.63f,1.12f,1.79f,4.91f)||
                       Block(r,0,.53f,1.53f,1.48f,1.58f,7.38f)||Block(r,0,.18f,.78f,19.92f,.91f,3.67f)||
                       Block(r,2.97f,.36f,2.2f,1.89f,2.65f,3.13f)||Block(r,-2.97f,.36f,2.2f,1.89f,2.65f,3.13f);
        }
        return false;
    }
    public Vector3 BarrelMuzzle(int index){
        if(observation||disposed)return Eye;
        var t=moving[Clamp(index,0,moving.Length-1)];
        return t.TransformPoint(0,0,station.length);
    }
    public void Pose(float seconds,float azimuthDeltaDeg,float upDeltaDeg,bool firing,bool zoom,bool firstPerson){
        if(disposed||!aircraft)return;
        yaw=Clamp(yaw+azimuthDeltaDeg,(observation?station.heading:0)-station.sector,(observation?station.heading:0)+station.sector);
        pitch=Clamp(pitch+upDeltaDeg,station.minimum,station.maximum);
        turn.localRotation=Quaternion.Euler(0,(observation?0:180)+yaw,0);
        tilt.localRotation=Quaternion.Euler(-pitch,0,0);
        HideSeat(shown&&firstPerson);
        Rotation=tilt.rotation;Direction=Rotation*Vector3.forward;
        Fov=zoom?(observation?21:29):observation?66:70;
        float back=Lerp(.421f,.234f,SmoothStep(0,1,InverseLerp(25,63,pitch)));
        Eye=observation?tilt.position:tilt.TransformPoint(0,.167f,-back);
        if(observation){CanShoot=false;Muzzle=Eye;return;}
        if(gloves.activeSelf!=firstPerson)gloves.SetActive(firstPerson);
        Quaternion dir=turn.localRotation*tilt.localRotation;
        CanShoot=shown;
        for(int j=0;j<Barrels;j++){
            var start=station.at+dir*new Vector3(station.barrels[j],0,.023f);
            if(Forbidden(new Ray(start,dir*Vector3.forward)))CanShoot=false;
        }
        float cycle=seconds*(CaliberMm>10?12.5f:15);
        for(int j=0;j<Barrels;j++){
            float stroke=CanShoot&&firing?.018f*Exp(-4.7f*Repeat(cycle+j*.5f,1)):0;
            moving[j].localPosition=new Vector3(station.barrels[j],0,-stroke);
        }
        Muzzle=BarrelMuzzle(Barrels==1?0:FloorToInt(cycle*2)&1);
    }
    public void Dispose(){
        if(disposed)return;
        if(root){Show(false);UnityEngine.Object.Destroy(root.gameObject);}
        disposed=true;CanShoot=false;
    }
}
