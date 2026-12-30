using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// A small shared watch for nearby exterior decks. The depots in WatchCrew.bin
// are from the same clearance field as DeckPath, with a second visibility test
// against each hull. No Unity physics queries or scene graph scans in Update.
public sealed class WatchCrew {
    struct Post {
        public byte duty; // 0 binocular watch, 1 short patrol, 2 horizon watch
        public Vector3 a,b;
        public float yaw;
    }
    struct Choice {
        public SeaPawn ship;
        public int index;
        public float score;
    }
    sealed class Uniform {
        public Mesh detailed,distant;
    }
    sealed class Face {
        public Mesh mesh;
        public Material[] layers;
        public Face(SkinnedMeshRenderer r){mesh=r.sharedMesh;layers=r.sharedMaterials;}
    }
    sealed class Arm {
        public Transform upper,elbow,wrist,blade,radius;
        public Transform[] digits=new Transform[15];
        public Arm(Transform[] bones,string side){
            upper=Joint(bones,"Humerus"+side);elbow=Joint(bones,"Ulna"+side);
            wrist=Joint(bones,"Scaphoid"+side);blade=Joint(bones,"Scapula"+side);
            radius=Joint(bones,"Radius"+side);
            for(int j=0;j<5;++j){
                string stem="Finger_"+(j+1);
                digits[3*j]=Joint(bones,stem+"_proximal"+side);
                if(j>0)digits[3*j+1]=Joint(bones,stem+"_middle"+side);
                digits[3*j+2]=Joint(bones,stem+"_distal"+side);
            }
        }
    }
    sealed class Watch {
        public Deckhand actor;
        public Transform root,waist,chest,neck,head,optics;
        public SkinnedMeshRenderer near,far,face;
        public Arm left,right;
        public SeaPawn ship,plane;
        public int index;
        public Post post;
        public bool retained;
        public Vector3 at;
        public float phase,stamp,distance,yaw,pitch,check,attention,flinch,duck;
    }
    readonly bool mobile;
    readonly Watch[] slots;
    readonly Choice[] choices;
    readonly Post[][] stations=new Post[36][];
    readonly Uniform[] uniforms=new Uniform[3];
    readonly Face[] faces=new Face[2];
    readonly MaterialPropertyBlock dye=new MaterialPropertyBlock();
    Mesh binoculars;
    Material finish;
    SeaPawn focus;
    Vector3 lastView;
    float survey=float.NegativeInfinity;
    bool disposed;
    static readonly Vector3 up=Vector3.up;
    static Dictionary<string,int> jointIndex;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Read(BinaryReader r)=>V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Transform Joint(Transform[] b,string name){
        // All Deckhand outfits share the same bone order. Resolve names
        // once, without repeating thousands of native string reads per rig.
        if(jointIndex==null){
            jointIndex=new Dictionary<string,int>(b.Length);
            for(int i=0;i<b.Length;i++)jointIndex[b[i].name]=i;
        }
        if(jointIndex.TryGetValue(name,out int index))return b[index];
        throw new InvalidDataException("Missing crew joint "+name);
    }
    static float Bearing(Vector3 v)=>Atan2(v.x,v.z)*Rad2Deg;
    static float Ease(float x){x=Clamp01(x);return x*x*(3-2*x);}
    static float Pulse(float t,float a,float b,float c,float d)=>Ease((t-a)/(b-a))-Ease((t-c)/(d-c));
    static Vector3 Flat(Vector3 p){p.y=0;return p;}
    static bool Eligible(SeaPawn a){
        return a!=null&&a.hull>=0&&a.hull<36&&a.hull!=10&&!a.neutral&&a.Alive&&
            a.tr.gameObject.activeInHierarchy&&(!a.Sub||((a.drive==null||a.drive.depth<.26f)&&a.Pos.y>-.87f));
    }
    public WatchCrew(bool mobile){
        this.mobile=mobile;
        slots=new Watch[mobile?3:5];choices=new Choice[slots.Length];
        for(int i=0;i<slots.Length;i++)slots[i]=new Watch();
        using(var r=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,"WatchCrew.bin")))){
            if(r.ReadUInt32()!=0x31524357||r.ReadInt32()!=stations.Length)
                throw new InvalidDataException("WatchCrew header");
            for(int h=0;h<stations.Length;h++){
                int n=r.ReadByte();
                if(n>5)throw new InvalidDataException("WatchCrew station count");
                var line=stations[h]=new Post[n];
                for(int i=0;i<n;i++)line[i]=new Post{duty=r.ReadByte(),a=Read(r),b=Read(r),yaw=r.ReadSingle()};
            }
        }
    }
    void Create(Watch s,int style){
        if(s.root){s.root.gameObject.SetActive(false);Object.Destroy(s.root.gameObject);}
        s.actor=new Deckhand(style);
        s.root=s.actor.obj.transform;
        s.actor.obj.SetActive(false);
        var bones=s.actor.bones;
        s.waist=Joint(bones,"Lumbar_L3");s.chest=Joint(bones,"Thoracic_T7");
        s.neck=Joint(bones,"Cervical_C5");s.head=Joint(bones,"Occipital");
        s.left=new Arm(bones,".L");s.right=new Arm(bones,".R");
        var group=s.actor.obj.GetComponent<LODGroup>();
        var lod=group.GetLODs();
        s.near=(SkinnedMeshRenderer)lod[0].renderers[0];
        s.face=(SkinnedMeshRenderer)lod[0].renderers[1];
        s.far=(SkinnedMeshRenderer)lod[1].renderers[0];
        uniforms[style]=new Uniform{detailed=s.near.sharedMesh,distant=s.far.sharedMesh};
        faces[style-1]=new Face(s.face);
        lod[0].screenRelativeTransitionHeight=mobile?.158f:.083f;
        lod[1].screenRelativeTransitionHeight=mobile?.011f:.0052f;
        group.SetLODs(lod);
        if(mobile){s.near.shadowCastingMode=ShadowCastingMode.Off;s.face.shadowCastingMode=ShadowCastingMode.Off;}
        s.optics=null;
    }
    void Dress(Watch s){
        bool japan=s.ship.japanese,deck=s.ship.Carrier&&!japan;
        int style=deck?1:2,portrait=japan?1:0;
        // Both cuts share the very same bind skeleton. Once seen, a uniform
        // change reuses all 206 transforms, both renderers and their materials.
        if(!s.root||uniforms[style]==null)Create(s,style);
        s.near.sharedMesh=uniforms[style].detailed;
        s.far.sharedMesh=uniforms[style].distant;
        if(faces[portrait]==null){
            var other=new Portrait(s.head,japan?"rating":"pilot",true);
            faces[portrait]=new Face(other.skin);
            other.skin.gameObject.SetActive(false);
            Object.Destroy(other.skin.gameObject);
        }
        s.face.sharedMesh=faces[portrait].mesh;s.face.sharedMaterials=faces[portrait].layers;
        Color color=japan?new Color(.93f,1.01f,.89f):deck?new Color(.94f,1.02f,1.04f):new Color(.78f,1.02f,1.46f);
        float wear=.92f+.11f*Sin(s.phase*3.17f);
        color*=wear;color.a=1;
        dye.SetColor("_Tint",color);s.near.SetPropertyBlock(dye,1);s.far.SetPropertyBlock(dye,0);
        s.root.SetParent(s.ship.tr,false);
        s.root.name=s.post.duty==0?"Binocular lookout":deck?"Flight deck watch":"Deck watch";
        if(s.post.duty==0&&!s.optics){
            if(!binoculars)BuildOptics();
            var go=new GameObject("Field glasses");
            s.optics=go.transform;s.optics.SetParent(s.root,false);
            go.AddComponent<MeshFilter>().sharedMesh=binoculars;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        if(s.optics)s.optics.gameObject.SetActive(s.post.duty==0);
        s.actor.Pose(0);
    }
    static void Off(Watch s){
        if(s.root&&s.root.gameObject.activeSelf)s.root.gameObject.SetActive(false);
    }
    static void Release(Watch s){
        Off(s);if(s.root&&s.root.parent)s.root.SetParent(null,false);
        s.ship=s.plane=null;
    }
    void Rank(List<SeaPawn> fleet,SeaPawn player,Camera cam,Vector3 eye,float now){
        Transform camera=cam.transform;
        Vector3 front=camera.forward,right=camera.right,top=camera.up;
        float fy=Tan(.5f*Deg2Rad*cam.fieldOfView),fx=fy*cam.aspect;
        float limit=mobile?106:210;
        focus=player;survey=now;lastView=front;
        int count=0;
        for(int i=0;i<slots.Length;i++)slots[i].retained=false;
        for(int i=0;i<fleet.Count;i++){
            SeaPawn ship=fleet[i];
            if(!Eligible(ship))continue;
            float bound=limit+.58f*ship.Length+9;
            if((eye-ship.Pos).sqrMagnitude>bound*bound)continue;
            Post[] line=stations[ship.hull];
            for(int j=0;j<line.Length;j++){
                Post p=line[j];
                var delta=ship.tr.TransformPoint((p.a+p.b)*.5f+up)-eye;
                float d=delta.sqrMagnitude;
                if(d>limit*limit)continue;
                float z=Vector3.Dot(delta,front);
                float margin=(p.duty==1?5:2.5f)+Max(0,z)*.115f;
                if(z< -margin||Abs(Vector3.Dot(delta,right))>fx*Max(z,0)+margin||
                   Abs(Vector3.Dot(delta,top))>fy*Max(z,0)+margin)continue;
                float score=Sqrt(d)-(player==ship?15:0)-(p.duty==0?2:0);
                for(int k=0;k<slots.Length;k++)if(slots[k].ship==ship&&slots[k].index==j){score-=5;break;}
                int at=count;
                while(at>0&&choices[at-1].score>score)at--;
                if(at>=slots.Length)continue;
                if(count<slots.Length)++count;
                for(int k=count-1;k>at;k--)choices[k]=choices[k-1];
                choices[at]=new Choice{ship=ship,index=j,score=score};
            }
        }
        for(int j=0;j<count;++j){
            for(int k=0;k<slots.Length;k++){
                var slot=slots[k];
                if(slot.ship==choices[j].ship&&slot.index==choices[j].index){
                    slot.retained=true;choices[j].ship=null;break;
                }
            }
        }
        for(int k=0;k<slots.Length;k++){
            var s=slots[k];if(s.retained)continue;
            int j=0;while(j<count&&choices[j].ship==null)++j;
            if(j>=count){if(s.ship!=null)Release(s);continue;}
            Off(s);
            s.ship=choices[j].ship;s.index=choices[j].index;choices[j].ship=null;
            s.post=stations[s.ship.hull][s.index];
            s.phase=Repeat(s.ship.number*3.419f+s.ship.hull*7.63f+s.index*13.413f+1.257f,36.18f);
            s.plane=null;s.stamp=s.check=float.NegativeInfinity;
            s.attention=s.duck=s.flinch=s.distance=0;
            Dress(s);
        }
        for(int i=count;i<choices.Length;i++)choices[i].ship=null;
    }

    static void LookForTraffic(Watch s,List<SeaPawn> fleet,float now){
        // Stagger the search and keep a picked aircraft through a crossing.
        var from=s.ship.tr.TransformPoint(s.at+up*1.5f);
        float best=3800*3800;SeaPawn nearest=null;
        for(int i=0;i<fleet.Count;i++){
            var a=fleet[i];
            if(!a.Air||!a.Alive||a.neutral||a.sailing)continue;
            Vector3 delta=a.Pos-from;
            if(delta.y< -32)continue;
            float d=delta.sqrMagnitude;
            if(d>3800*3800||d<36)continue;
            if(a.japanese==s.ship.japanese)d*=s.ship.Carrier?1.73f:4.8f;
            else if(Vector3.Dot(a.velocity-s.ship.velocity,delta)<0)d*=.74f;
            if(a==s.plane)d*=.62f;
            if(d<best){best=d;nearest=a;}
        }
        s.plane=nearest;
        s.check=now+.37f+.107f*Sin(.47f*s.phase);
    }
    // An end pause, shoulder check and gradual reversal are part of the
    // patrol. Integrate a smooth velocity ramp rather than bouncing at B.
    static void Route(Post p,float t,float phase,out Vector3 point,out float tangent,out float idle){
        point=p.a;tangent=p.yaw;idle=1;
        if(p.duty!=1)return;
        Vector3 run=p.b-p.a;float d=Flat(run).magnitude;
        const float ramp=.49f;
        float cruise=d/(1.02f+.16f*Sin(phase*3.1f));
        float travel=cruise+ramp,wait=3.82f+.89f*Sin(phase*1.9f),half=travel+wait;
        float time=Repeat(t,2*half);
        bool back=time>=half;if(back)time-=half;
        float u;
        if(time<ramp)u=.5f*time*time/ramp;
        else if(time<cruise)u=time-.5f*ramp;
        else if(time<travel)u=cruise-.5f*(travel-time)*(travel-time)/ramp;
        else u=cruise;
        point=Vector3.Lerp(p.a,p.b,back?1-u/cruise:u/cruise);
        float begin=Bearing(run)+(back?180:0);
        float toward=DeltaAngle(begin,p.yaw);
        float pivot=Clamp(Abs(toward),55,125)*Sign(toward);
        float look=Ease((time-travel+.17f)/1.29f);
        float turn=Ease((time-half+1.68f)/1.35f);
        tangent=begin+pivot*look+(180*Sign(pivot)-pivot)*turn;
        idle=look*(1-turn);
    }
    static Vector3 AvoidWalker(Watch s,Vector3 basePoint,Vector3 foot){
        Vector3 separation=Flat(basePoint-foot);
        float d=separation.magnitude;
        if(d>1.45f)return basePoint;
        Vector3 v=s.post.duty==1?Flat(s.post.b-s.post.a).normalized:Quaternion.Euler(0,s.post.yaw,0)*Vector3.forward;
        Vector3 side=Vector3.Cross(up,v);
        float sign=Vector3.Dot(side,separation);
        if(Abs(sign)<.05f)sign=Sin(s.phase);
        side*=Sign(sign);
        float weight=Ease((1.45f-d)/.96f);
        Vector3 away=Vector3.Lerp(separation.normalized,side,s.post.duty==1?.86f:.36f);
        Vector3 shift=DeckPath.Move(s.ship.hull,basePoint,away.normalized*(weight*.89f));
        // On a very narrow catwalk holding short is preferable to walking
        // through the player. The last few centimetres are camera culled.
        if((shift-foot).sqrMagnitude<.66f&&(s.at-foot).sqrMagnitude>.67f)
            return s.at;
        return shift;
    }
    static void Animate(Watch s,List<SeaPawn> fleet,float now,float combat,bool share,Vector3 foot){
        float t=now+s.phase;
        float dt=now-s.stamp;bool fresh=dt<0||dt>.6f;
        if(fresh)dt=0;
        s.stamp=now;
        Route(s.post,t,s.phase,out Vector3 aim,out float tangent,out float idle);
        bool walking=s.post.duty==1;
        if(fresh){s.at=aim;s.distance=0;s.pitch=-5;s.yaw=tangent;}
        if(share)aim=AvoidWalker(s,aim,foot);
        Vector3 previous=s.at;
        // Baked routes are interior points; projecting here also follows
        // actual deck sheer and corrects the Y of each evasive step.
        if(walking||share||(s.at-aim).sqrMagnitude>.00001f){
            var delta=Flat(aim-s.at);
            s.at=DeckPath.Move(s.ship.hull,s.at,Vector3.ClampMagnitude(delta,fresh?2:dt*1.62f));
        }
        Vector3 step=Flat(s.at-previous);
        if(fresh)step=Vector3.zero;
        s.distance+=step.magnitude;
        if(now>=s.check||fresh)LookForTraffic(s,fleet,now);

        float scan=Sin(t*.72f+1.43f*Sin(.38f*t))+.34f*Cos(1.79f*t);
        float watch=Repeat(.047f*t+.4f*Sin(s.phase),1);
        float glance=Pulse(watch,.07f,.17f,.37f,.45f)-Pulse(watch,.52f,.61f,.82f,.91f);
        float yaw=tangent+glance*idle*(walking?11:26);
        float look=-5.8f-7.8f*Sin(.49f*t)-2.5f*scan;
        float alert=0,near=0;
        bool traffic=s.plane!=null&&s.plane.Alive;
        if(traffic){
            var delta=s.ship.tr.InverseTransformPoint(s.plane.Pos+s.plane.velocity*.15f)-s.at-up*1.56f;
            float horizontal=Flat(delta).magnitude;
            float bearing=Bearing(delta);
            bool hostile=s.plane.japanese!=s.ship.japanese;
            near=hostile?Ease((520-delta.magnitude)/414):0;
            alert=hostile?.62f+.33f*combat:.49f;
            alert+=.22f*near;
            float gaze=Clamp01(alert*(walking?.2f+.65f*idle:1));
            float track=Clamp(DeltaAngle(yaw,bearing),-106,106);
            yaw+=track*gaze;
            look=Lerp(look,-Atan2(delta.y,Max(2,horizontal))*Rad2Deg,gaze);
        }
        float smooth=fresh?1:1-Exp(-4.8f*dt);
        s.attention=Lerp(s.attention,alert,smooth);
        float wave=Repeat(t,8.63f+.87f*Sin(s.phase));
        float shock=Pulse(wave,.42f,.72f,1.21f,2.37f);
        float danger=Clamp01(combat*(.43f+near*.47f)+s.ship.hitShake*.9f+.37f*s.ship.fire);
        float flinch=Max(Clamp01(s.ship.hitShake*1.62f),danger*shock);
        s.flinch=Lerp(s.flinch,flinch,fresh?1:1-Exp(-(flinch>s.flinch?13.7f:4.21f)*dt));
        s.duck=Clamp01(danger*.16f+s.flinch);
        float roll=s.ship.drive!=null?s.ship.drive.roll:0;
        float lean=Clamp(.063f*roll+.16f*Sin(.86f*t)+.11f*scan-.22f*s.duck*Cos(s.phase),-.83f,.83f);
        if(fresh){s.yaw=yaw;s.pitch=look;}
        s.yaw=MoveTowardsAngle(s.yaw,LerpAngle(s.yaw,yaw,smooth),dt*(walking?137:91));
        s.pitch=Lerp(s.pitch,Clamp(look,-41,29),smooth);
        var rotation=Quaternion.Euler(0,s.yaw,0);
        s.root.SetLocalPositionAndRotation(s.at,rotation);
        var localSpeed=Quaternion.Inverse(rotation)*step/Max(.001f,dt);
        s.actor.Walk(t,s.distance,localSpeed.z,localSpeed.x,lean,s.pitch+8*s.duck,0);
        float glanceHead=Clamp((walking?11:8)*scan+(walking?0:6)*glance+DeltaAngle(s.yaw,yaw)*.26f,-18,18);
        s.waist.localRotation*=Quaternion.Euler(17*s.duck,0,0);
        s.chest.localRotation*=Quaternion.Euler(10*s.duck,.22f*glanceHead,-5*s.duck*Sin(s.phase));
        s.neck.localRotation*=Quaternion.Euler(4*s.duck,glanceHead*.78f,0);
        if(s.post.duty==0){
            float cycle=Repeat(t,13.18f+1.26f*Cos(s.phase));
            float aimGlasses=Pulse(cycle,.52f,1.54f,6.25f,7.32f);
            float tracking=Ease((s.attention-.4f)/.45f);
            float raise=Max(aimGlasses,tracking*.97f)*(1-Ease(s.duck*1.72f));
            Glasses(s,raise);
        }else{
            // The free hand goes to the rim of the helmet in a gust or
            // during a flinch. Both feet remain on the walking solution.
            float shield=Max(s.duck,Pulse(Repeat(t,13.81f),4.02f,4.82f,6.38f,7.16f)*idle);
            if(shield>.01f){
                Vector3 goal=s.head.TransformPoint(V(.142f,.048f,.086f));
                Reach(s.right,1,goal,s.head.rotation*Quaternion.Euler(-150,5,-11),s.root,shield,14);
            }
        }
    }
    static bool Obstructs(Watch s,Vector3 foot,Vector3 eye){
        if(Flat(s.at-foot).sqrMagnitude<.48f)return true;
        var target=foot+up*1.02f;
        var ray=eye-target;
        float length=Flat(ray).sqrMagnitude;
        if(length<.18f)return false;
        float u=Vector3.Dot(Flat(s.at-target),Flat(ray))/length;
        if(u<0||u>1.08f)return false;
        Vector3 pass=target+ray*u;
        return pass.y<s.at.y+1.91f&&Flat(pass-s.at).sqrMagnitude<.289f;
    }
    public void Update(List<SeaPawn> fleet,SeaPawn player,Camera cam,float seconds,float combat,bool walk,Vector3 playerLocalFoot){
        if(disposed)return;
        bool closed=!cam||fleet==null||(cam.cullingMask&1)==0||cam.transform.position.y<-.04f;
        if(!closed&&!walk&&player!=null&&player.Alive){
            // A detailed aircraft stays loaded in chase view. WatchCamera
            // sets a 22–26 mm near plane inside and 240 mm outside.
            if(player.Air)closed=cam.nearClipPlane<.04f;
            else if(player.bridge)closed=(cam.transform.position-player.bridge.position).sqrMagnitude<.04f;
        }
        if(closed){
            for(int i=0;i<slots.Length;i++)Off(slots[i]);
            survey=float.NegativeInfinity;return;
        }
        var eye=cam.transform.position;
        if(player!=focus||seconds<survey||seconds-survey>(mobile?.27f:.18f)||Vector3.Dot(lastView,cam.transform.forward)<.91f)
            Rank(fleet,player,cam,eye,seconds);
        combat=Clamp01(combat);
        Vector3 eyeLocal=walk&&player!=null&&player.tr?player.tr.InverseTransformPoint(eye):Vector3.zero;
        for(int i=0;i<slots.Length;i++){
            var s=slots[i];if(s.ship==null)continue;
            if(!Eligible(s.ship)||!s.root){Release(s);continue;}
            bool share=walk&&s.ship==player;
            var origin=s.ship.tr.TransformPoint(float.IsNegativeInfinity(s.stamp)?s.post.a:s.at);
            float r2=(origin-eye).sqrMagnitude;
            if(r2>(mobile?111*111:217*217)){Off(s);continue;}
            float interval=(r2<16*16?mobile?.033f:0:r2<42*42?mobile?.072f:.032f:r2<90*90?mobile?.14f:.073f:.171f);
            float dt=seconds-s.stamp;
            if(dt<0||dt>0&&dt>=interval-.0001f)
                Animate(s,fleet,seconds,combat,share,playerLocalFoot);
            bool block=share&&Obstructs(s,playerLocalFoot,eyeLocal);
            bool active=!block&&(s.root.position+up-eye).sqrMagnitude>.29f;
            if(active!=s.root.gameObject.activeSelf)s.root.gameObject.SetActive(active);
            if(s.optics&&s.post.duty==0){
                bool detailed=r2<(mobile?40*40:83*83);
                if(detailed!=s.optics.gameObject.activeSelf)s.optics.gameObject.SetActive(detailed);
            }
        }
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;focus=null;
        for(int i=0;i<slots.Length;i++){
            var s=slots[i];Off(s);
            if(s.root)Object.Destroy(s.root.gameObject);
            s.ship=s.plane=null;choices[i].ship=null;
        }
        if(binoculars)Object.Destroy(binoculars);
        if(finish)Object.Destroy(finish);
    }

    static void Glasses(Watch s,float lift){
        var high=s.head.TransformPoint(V(0,.06f,.176f));
        var low=s.chest.TransformPoint(V(0,.002f,.365f));
        var arc=s.chest.forward*(Sin(PI*lift)*.087f);
        var rotation=Quaternion.Slerp(s.chest.rotation*Quaternion.Euler(57,0,0),s.head.rotation,lift);
        Transform glass=s.optics;
        glass.SetPositionAndRotation(Vector3.Lerp(low,high,lift)+arc,rotation);
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            Vector3 grip=glass.TransformPoint(V(side*.078f,-.067f,-.037f));
            Reach(i==0?s.left:s.right,side,grip,rotation*Quaternion.Euler(-144,-side*3,side*5),s.root,1,31);
        }
    }
    static void Reach(Arm a,float side,Vector3 target,Quaternion wrist,Transform body,float weight,float grip){
        // Arm lengths stay in the parent's bind frame; the resting offset of
        // the wrist matters as much as the elbow. Use the same in-between
        // sleeve frames as Deckhand after overriding the normal arm swing.
        Transform frame=a.upper.parent;
        var d=frame.InverseTransformPoint(target)-a.upper.localPosition;
        Vector3 u=a.elbow.localPosition,v=a.wrist.localPosition;
        float l=u.magnitude,m=v.magnitude;
        float reach=Clamp(d.magnitude,Abs(l-m)+.0001f,l+m-.0001f);
        Vector3 unit=d.normalized;
        Vector3 pole=frame.InverseTransformDirection(body.TransformDirection(V(.78f*side,-.96f,.06f)));
        float along=(reach*reach+l*l-m*m)/(2*reach);
        Vector3 elbow=along*unit+Vector3.ProjectOnPlane(pole,unit).normalized*Sqrt(Max(0,l*l-along*along));
        var qa=Quaternion.FromToRotation(u,elbow);
        var qb=Quaternion.Inverse(qa)*Quaternion.FromToRotation(v,unit*reach-elbow);
        a.upper.localRotation=Quaternion.Slerp(a.upper.localRotation,qa,weight);
        a.elbow.localRotation=Quaternion.Slerp(a.elbow.localRotation,qb,weight);
        Quaternion local=Quaternion.Inverse(frame.rotation*qa*qb)*wrist;
        a.wrist.localRotation=Quaternion.Slerp(a.wrist.localRotation,local,weight);
        Flex(a.blade,a.upper,side,true);Flex(a.radius,a.elbow,side,false);
        for(int i=0;i<a.digits.Length;i++){
            Transform digit=a.digits[i];if(!digit)continue;
            int j=i/3;
            float curl=j==0?17:grip+(j-2)*2;
            float angle=i%3==0?curl:i%3==1?curl*1.17f:curl*.8f;
            var rot=Quaternion.Euler(i%3!=0?0:j==0?-26:(j-2)*2,j==0?-side*19:0,-side*angle);
            digit.localRotation=Quaternion.Slerp(digit.localRotation,rot,weight);
        }
    }
    static void Flex(Transform cloth,Transform joint,float side,bool shoulder){
        Quaternion q=joint.localRotation;
        var mid=Quaternion.Slerp(Quaternion.identity,q,.5f);
        var push=Vector3.down-q*Vector3.down;
        var offset=shoulder?V(-side*.030f,.010f,-.055f):V(0,.002f,.024f);
        var shift=(shoulder?-.0081f:.0021f)*push.magnitude*push;
        var scale=V(2-(mid*Vector3.right).x,2-(mid*Vector3.up).y,2-(mid*Vector3.forward).z);
        if(shoulder){
            scale.y=1+.179f*(scale.y-1);
            shift.x-=side*.038f*Ease(((q*Vector3.down).y+.44f)/1.23f);
        }
        cloth.localScale=scale;
        var at=mid*Vector3.Scale(offset,scale)+shift;
        if(shoulder)cloth.SetLocalPositionAndRotation(joint.localPosition+at,mid);
        else {
            var inv=Quaternion.Inverse(q);
            cloth.SetLocalPositionAndRotation(inv*at,inv*mid);
        }
    }

    void BuildOptics(){
        // Turned bell housings with stepped brass rims, individual objectives,
        // inset coated glass, eyecups, a knurled focus wheel and the hinge.
        var vertices=new List<Vector3>(640);
        var normals=new List<Vector3>(640);
        var colors=new List<Color32>(640);
        var triangles=new List<int>(1800);
        const int sections=14;
        void Turn(float x,float y,float z0,float z1,float r0,float r1,uint rgb,bool fluted=false){
            Color c=new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
            int first=vertices.Count;
            for(int i=0;i<sections;i++){
                float a=i*(PI*2/sections),cs=Cos(a),sn=Sin(a);
                float k=fluted&&i%2==0?1.066f:1;
                var normal=V(cs*(z1-z0),sn*(z1-z0),r0-r1).normalized;
                vertices.Add(V(x+cs*r0*k,y+sn*r0*k,z0));normals.Add(normal);colors.Add(c);
                vertices.Add(V(x+cs*r1*k,y+sn*r1*k,z1));normals.Add(normal);colors.Add(c);
                int u=first+i*2,v=first+((i+1)%sections)*2;
                if(r0>0){triangles.Add(u);triangles.Add(v);triangles.Add(v+1);}
                if(r1>0){triangles.Add(u);triangles.Add(v+1);triangles.Add(u+1);}
            }
        }
        for(int s=-1;s<=1;s+=2){
            float x=.033f*s;
            Turn(x,0,-.058f,-.058f,0,.015f,0x212826);
            Turn(x,0,-.058f,-.045f,.015f,.013f,0x232725);
            Turn(x,0,-.045f,-.042f,.013f,.016f,0x867254);
            Turn(x,0,-.042f,-.027f,.016f,.016f,0x363a35,true);
            Turn(x,0,-.027f,-.021f,.016f,.028f,0x575854);
            Turn(x,0,-.021f,.013f,.028f,.029f,0x282b25,true);
            Turn(x,0,.013f,.021f,.029f,.022f,0x373a34);
            Turn(x,0,.021f,.065f,.022f,.027f,0x242b29);
            Turn(x,0,.065f,.068f,.027f,.027f,0x9e8b6a);
            Turn(x,0,.068f,.077f,.027f,.027f,0x282c2c);
            Turn(x,0,.077f,.077f,.027f,.024f,0x454a48);
            Turn(x,0,.077f,.069f,.024f,.024f,0x141619);
            Turn(x,0,.069f,.072f,.024f,.017f,0x172832);
            Turn(x,0,.072f,.073f,.017f,0,0x235062);
        }
        Turn(0,.007f,-.033f,-.033f,0,.014f,0x7d6d53);
        Turn(0,.007f,-.033f,-.012f,.014f,.014f,0x2a2e2c,true);
        Turn(0,.007f,-.012f,.015f,.013f,.012f,0x545551);
        Turn(0,.007f,.015f,.018f,.012f,0,0x8a785f);
        binoculars=new Mesh{name="Deck watch • binoculars"};
        binoculars.SetVertices(vertices);binoculars.SetNormals(normals);
        binoculars.SetColors(colors);binoculars.SetTriangles(triangles,0);
        binoculars.RecalculateBounds();binoculars.UploadMeshData(true);
        finish=Hangar.ShaderMat("Armor");finish.name="Deck watch • blackened metal";
        finish.SetColor("_Tint",Color.white);finish.SetFloat("_Metal",.48f);
        finish.SetFloat("_Gloss",.61f);finish.SetFloat("_Cull",0);
    }
}
