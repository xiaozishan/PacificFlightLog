using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// World-space naval ordnance effects. Add events before Tick. There is only
// one transparent draw, independent of the number of shells in the salvo.
public sealed class NavalFX : IDisposable
{
    public readonly GameObject root;
    const int Gun=0, Hit=1, Splash=2;
    const int Soot=0, Fire=1, Mist=2, Jet=3, Glow=4, Trail=5, Chip=6, Foam=7;
    const int MaxEvents=96, MaxParts=3584, MaxVerts=56000;
    const float Tau=PI*2;
    static readonly Vector3 Up=Vector3.up;
    readonly Mesh mesh;
    readonly MeshRenderer draw;
    readonly Material material;
    readonly List<Vector3> verts=new List<Vector3>(MaxVerts);
    readonly List<Color> pigment=new List<Color>(MaxVerts);
    readonly List<Vector4> uv=new List<Vector4>(MaxVerts),flow=new List<Vector4>(MaxVerts);
    readonly List<int> indices=new List<int>(MaxVerts*6);
    readonly Plane[] planes=new Plane[6];
    readonly Event[] events=new Event[MaxEvents];
    readonly Part[] parts=new Part[MaxParts];
    int active,used;
    uint sequence;
    Camera view;
    Vector3 eye,right,up,forward;
    float optical,fill;
    bool disposed;
    struct Event {
        public int type;
        public uint seed;
        public Vector3 p,v,dir,advect;
        public float size,life,age;
    }
    struct Part : IComparable<Part> {
        // Quad half-axes for sprites. End point and curvature for ribbons.
        public Vector3 p,x,y;
        public Color dye;
        public float key,age,seed,width;
        public int mode;
        public int CompareTo(Part other) => other.key.CompareTo(key);
    }
    // All random values are addressed by event and channel. No stateful
    // particle noise or game Random calls are needed when the camera turns.
    static float R(uint seed,int n){
        unchecked {
            uint v=seed+(uint)n*0x9E3779B9u;
            v=(v^(v>>16))*0x7FEB352Du;v=(v^(v>>15))*0x846CA68Bu;
            return ((v^(v>>16))>>8)*(1f/16777216f);
        }
    }
    static float Ease(float a,float b,float x){
        float t=Clamp01((x-a)/(b-a));return t*t*(3-2*t);
    }
    static Vector3 Radial(float a)=>new Vector3(Cos(a),0,Sin(a));
    static float Follow(float t,float drag)=>drag*(1-Exp(-t/drag));
    static Color Data(float light,float heat,float radius,float alpha)=>new Color(light,heat,radius,Clamp01(alpha));

    public NavalFX(){
        root=new GameObject("Naval gunfire and shell splashes");
        mesh=new Mesh{name="NavalFX • sorted cloud and spray geometry",indexFormat=IndexFormat.UInt16};
        mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        draw=root.AddComponent<MeshRenderer>();
        draw.shadowCastingMode=ShadowCastingMode.Off;draw.receiveShadows=false;
        draw.lightProbeUsage=LightProbeUsage.Off;draw.reflectionProbeUsage=ReflectionProbeUsage.Off;
        material=new Material(Resources.Load<Shader>("Shaders/NavalFX")){name="NavalFX • smoke, spray and flash"};
        draw.sharedMaterial=material;draw.enabled=false;
        root.AddComponent<NavalFXResources>().Hold(mesh,material);
    }
    public void Clear(){
        active=used=0;sequence=0;
        if(draw)draw.enabled=false;
        if(mesh)mesh.Clear(false);
        ResetBuffers();view=null;
    }
    // For final teardown only. Clear is sufficient for a replay or restart.
    public void Dispose(){
        if(disposed)return;
        Clear();disposed=true;
        if(root)UnityEngine.Object.Destroy(root);
    }
    public void Flash(Vector3 muzzleWorld,Vector3 forward,int caliberMM,Vector3 shipVelocity){
        if(caliberMM<100||disposed)return;
        Vector3 axis=forward.sqrMagnitude<.0001f?Vector3.forward:forward.normalized;
        Add(Gun,muzzleWorld,axis,shipVelocity,caliberMM);
    }
    public void Impact(Vector3 worldPosition,bool water,int caliberMM,Vector3 targetVelocity){
        if(caliberMM<100||disposed)return;
        Add(water?Splash:Hit,worldPosition,Up,water?Vector3.zero:targetVelocity,caliberMM);
    }
    void Add(int mode,Vector3 p,Vector3 axis,Vector3 velocity,int mm){
        int slot;
        if(active<MaxEvents)slot=active++;
        else {
            // Preserve fresh explosions and the large calibre water columns.
            float best=float.NegativeInfinity;slot=0;
            for(int i=0;i<active;i++){
                var b=events[i];float score=b.age/b.life-.26f*b.size+(b.type==Gun?.19f:0);
                if(score>best){best=score;slot=i;}
            }
        }
        float size=Clamp(Pow(mm/460f,.89f),.245f,1.34f);
        if(mode==Splash&&mm>=500)size*=1.22f;
        float life=mode==Gun?2.4f+4.7f*size:mode==Splash?3.45f+4.86f*Sqrt(size):3.9f+6.8f*size;
        events[slot]=new Event{type=mode,p=p,v=velocity,dir=axis,size=size,life=life,
                               seed=unchecked((++sequence)*0xA4D84B1Du+0xED1336Du)};
    }
    void ResetBuffers(){
        verts.Clear();pigment.Clear();uv.Clear();flow.Clear();indices.Clear();
    }
    bool Seen(Vector3 p,float r){
        for(int i=0;i<6;i++)if(planes[i].GetDistanceToPoint(p)<-r)return false;
        return true;
    }
    void Push(int mode,Vector3 p,Vector3 x,Vector3 y,float radius,Color dye,float seed,float time){
        if(used==MaxParts||dye.a<.002f)return;
        Vector3 centre=mode==Jet?(p+x)*.5f+y*.5f:p;
        float depth=Vector3.Dot(centre-eye,forward);
        float extent=mode==Jet?(x-p).magnitude*.6f+y.magnitude+radius:radius*1.46f;
        if(depth+extent<.12f||!Seen(centre,extent))return;
        if(mode<=Mist){
            // Prevent overlapping clouds filling the entire view when a camera
            // is closer than one puff radius. The immediate core still flashes.
            if(depth<.16f)return;
            float ratio=radius/Max(.06f,depth);
            float near=1-Ease(.34f,1.38f,ratio);
            float area=Min(1,ratio*ratio*optical);
            float limit=mode==Fire?13:6.8f;
            if(fill>limit)near*=Clamp01(1-(fill-limit)/7);
            dye.a*=near;
            if(dye.a<.008f)return;
            fill+=area;
        }
        parts[used++]=new Part{mode=mode,p=p,x=x,y=y,dye=dye,seed=seed,age=time,width=radius,key=depth};
    }
    void Cloud(int mode,Vector3 p,float w,float h,float rot,float seed,float time,Color dye){
        float c=Cos(rot),s=Sin(rot);
        var a=right*c+up*s;var b=up*c-right*s;
        Push(mode,p,a*w,b*h,Max(w,h),dye,seed,time);
    }
    void Halo(Vector3 p,float r,float brightness){
        if(brightness<=.001f)return;
        float depth=Vector3.Dot(p-eye,forward);
        if(depth<.1f)return;
        float size=Min(r,Max(1,depth*1.06f));
        Push(Glow,p,right*size,up*size,size,Data(brightness,0,size,1),0,0);
    }
    void Streak(Vector3 a,Vector3 b,float width,Color color,float seed,int mode=Trail){
        Vector3 y=(a-b)*.5f,p=(a+b)*.5f,x=Vector3.Cross(y,p-eye);
        if(x.sqrMagnitude<1e-9f)return;
        float pixels=Max(0,Vector3.Dot(p-eye,forward))*.00047f;
        width=Max(pixels,width);
        Push(mode,p,x.normalized*width,y,Max(width,y.magnitude),color,seed,0);
    }
    void Ring(Vector3 p,float rad,float width,float time,float seed,float opacity){
        p.y=0;
        Push(Foam,p,Vector3.right*rad,Vector3.forward*width,rad+width,
             Data(rad,width,0,opacity),seed,time);
    }

    void Discharge(Event e,float t,float lod){
        float s=e.size;uint seed=e.seed;
        var axis=e.dir;
        Vector3 a=Vector3.Cross(Abs(axis.y)>.94f?Vector3.right:Up,axis).normalized;
        Vector3 b=Vector3.Cross(axis,a);
        Vector3 basePoint=e.p+e.v*t;
        float duration=.082f+.144f*s,flash=1-Ease(.022f,duration,t);
        if(flash>0){
            float length=s*(5+11*(1-Exp(-t*26)));
            var heart=basePoint+axis*(length*.34f);
            Halo(heart,3.86f*s+length*.42f,.87f*flash);
            float width=s*(1.26f+2.76f*Ease(0,duration*.72f,t));
            Streak(basePoint-axis*.18f,basePoint+axis*length,width*.59f,
                   new Color(11.8f,5.9f,1.6f,.94f*flash),R(seed,1)*81);
            int lobes=s>.58f?7:4;
            for(int j=0;j<lobes;j++){
                float f=(j+.33f)/lobes,n=R(seed,j+12),angle=j*2.39996f+n;
                var off=(a*Cos(angle)+b*Sin(angle))*width*(.12f+.56f*f);
                Vector3 c=basePoint+axis*length*f+off;
                float r=width*(.76f+.53f*n+.32f*f);
                Cloud(Fire,c,r*1.08f,r*(.91f+.24f*n),angle,41*n,t*4.3f,
                    Data(1.6f-flash*.23f,Clamp01((1-f)*.66f+.51f*flash),r,flash*.93f));
            }
            if(lod>.45f)for(int j=0;j<9;j++){
                float n=R(seed,66+j),an=j*2.39996f+n;
                Vector3 tip=basePoint+axis*length*(.24f+n*.92f)+(a*Cos(an)+b*Sin(an))*width*(.55f+n);
                Streak(Vector3.Lerp(heart,tip,.42f),tip,.20f*s,
                    new Color(5.6f,1.75f,.20f,.6f*flash),n);
            }
        }

        // Pressure front outruns the heavy gas. Rolls move around the barrel
        // axis as the core changes from hot umber to dense, cool soot.
        float q=t/e.life,fade=(1-Ease(.15f,.93f,q))*(1-.60f*Ease(.15f,.56f,q));
        float advance=s*(1.2f+9.9f*(1-Exp(-6.2f*t))+2.9f*(1-Exp(-.71f*t)));
        int count=s>.55f?11:6;
        for(int i=0;i<count;i++){
            if(i>=4&&lod<.26f)continue;
            float n=R(seed,124+i),m=R(seed,162+i);
            float age=t-(i<3?0:.13f*n);
            if(age<0)continue;
            float roll=m*Tau+(i%2==0?1:-1)*(.45f+.92f*n)*Log(1+2.6f*age);
            float rad=s*(.22f+3.05f*(1-Exp(-4*age))+2.21f*Sqrt(age))*(i<2?.15f:.29f+.86f*n);
            Vector3 centre=e.p+e.advect+axis*advance*(i==0?.98f:.14f+1.12f*m)
                +(a*Cos(roll)+b*Sin(roll))*rad+Up*(s*(1.67f+n)*age);
            float size=s*(1+3.13f*(1-Exp(-4*age))+1.55f*Sqrt(age))*(.78f+.47f*m);
            float opacity=fade*(.66f+.23f*m)*Ease(0,.094f,age)*(i>=4?Ease(.26f,.59f,lod):1);
            Cloud(Soot,centre,size,size*(.93f+.22f*n),roll,m*93,age,
                Data(.016f+.024f*m+.108f*q,Exp(-5.6f*age)*(.35f+.65f*n),size,opacity));
        }
        // A low broadside blasts spray off the water below the muzzle.
        if(s>.58f&&e.p.y<15&&axis.y<.22f&&t>.085f&&t<1.83f){
            var spot=e.p+axis*(10*s);
            spot.y=0;
            float age=t-.085f;
            if(e.p.y<11.5f)Ring(spot,(4+11*Sqrt(age))*s,1.6f*s,age,R(seed,227)*39,.32f*(1-Ease(.38f,1.63f,age)));
            for(int j=0;j<4;j++){
                float n=R(seed,240+j);
                var p=spot+axis*(5*age)+a*((j-1.5f)*3.7f+2*n);
                p.y=(.37f+2.1f*Sin(PI*age/1.78f))*s;
                Cloud(Mist,p,3*s,2.2f*s,n,32*n,age,Data(.83f,0,3*s,.42f*(1-Ease(.5f,1.7f,age))));
            }
        }
    }


    void Spray(Event e,float t,float lod){
        uint seed=e.seed;
        float s=e.size,sc=Sqrt(s),a=t/sc;
        Vector3 p=e.p;
        float initial=1-Ease(.12f,.79f,a);
        if(initial>0){
            float r=s*(1.35f+6*Ease(0,.43f,a));
            Cloud(Mist,p+Up*r*.42f,r*1.14f,r*.82f,.11f,41*R(seed,8),a,
                  Data(1.54f,0,r,initial*.84f));
        }
        // An on-surface pressure ring and the wider disturbed foam left after
        // the column falls. Both use the same moving spectrum as the sea.
        float front=(1.1f+16.1f*Pow(a+.001f,.68f))*s;
        if(a<4.73f)Ring(p,front,s*(.8f+.95f*a),t,71*R(seed,2),.84f*(1-Ease(.25f,4.73f,a)));
        if(a>.19f)Ring(p,(.9f+6.34f*Sqrt(a))*s,(1+1.08f*Sqrt(a))*s,t,
                      37*R(seed,6),.71f*Ease(.19f,.72f,a)*(1-Ease(.45f,1,t/e.life)));

        // A vertical, much denser core and a petal-like crown. Jet tips and
        // spray drops follow ballistic arcs, with the air taking the fine mist.
        int jets=s>.52f?24:10;
        for(int j=0;j<jets;j++){
            if(lod<.28f&&j>=5)continue;
            float n=R(seed,24+j),m=R(seed,57+j),u=R(seed,85+j);
            float age=a-(j==0?0:n*.071f);
            if(age<=0)continue;
            float velocity=j==0?27.34f:j<=3?22+5*n:9.8f+15.8f*n;
            float h=age*(velocity-4.905f*age);
            if(h<.06f)continue;
            Vector3 dir=Radial(j*2.39996f+m*.67f+R(seed,3)*6);
            float spread=(j==0?.34f:j<4?1.15f+1.3f*m:2.8f+6.1f*m);
            float fade=(1-Ease(.65f,1,age*4.905f/velocity))*Ease(.001f,.102f,age);
            if(j>=5)fade*=Ease(.28f,.59f,lod);
            var outwards=dir*(spread*age*s/(1+.125f*age));
            var peak=p+Up*(h*s)+outwards+e.advect*(.17f+.27f*m);
            var foot=p+outwards*.32f+Up*(s*(-1.17f+Max(0,age-2.05f)*(.37f+1.23f*u)));
            float radius=s*(j==0?4.85f:j<4?3.36f:.66f+1.19f*m)*(.21f+.79f*Ease(0,.58f,age))*(1+.086f*age);
            Vector3 bend=-outwards*(.17f+.28f*m)+dir*(Sin(age*1.3f+u*9)*radius*.46f);
            Push(Jet,foot,peak,bend,radius,Data(.53f+.39f*u,m,radius,fade*(j<4?.94f:.68f)),
                 62*n,age);
            float mist=radius*(.62f+.21f*u+age*.063f);
            float slope=Atan2(-Vector3.Dot(outwards,right),Max(.08f,h*s));
            Cloud(Mist,peak-Up*mist*.67f,mist*.71f,mist*(1.56f+.66f*n),slope,
                179*u,age,Data(.88f+.28f*n,.2f,mist,(j<4?.58f:.31f)*fade));
            if(lod>.42f&&age>.36f&&(j<9||m>.62f)){
                float f=.31f+.42f*n;
                Vector3 knot=Vector3.Lerp(foot,peak,f)+bend*(4*f*(1-f));
                Cloud(Mist,knot,mist*1.38f,mist*1.87f,slope,m*155,age,
                    Data(.73f+.31f*u,.1f,mist,.44f*fade*Ease(.36f,.82f,age)));
            }
            if(j<4&&age>.81f){
                float loft=Ease(.81f,2.35f,age);
                Cloud(Mist,Vector3.Lerp(foot,peak,.54f+.16f*m)+e.advect*.14f,
                    mist*1.22f,mist*1.87f,.06f,55*m,age*.63f,Data(.93f,.18f,mist,.59f*fade*loft));
            }
        }
        int drops=lod>.62f?(s>.56f?134:36):lod>.26f?22:0;
        for(int i=0;i<drops;i++){
            float n=R(seed,130+i),m=R(seed,241+i),u=R(seed,342+i);
            float age=a-.21f*u,speed=6.75f+24*n;
            if(age<=0||age>speed/4.905f)continue;
            var ray=Radial(i*2.39996f+u*2);
            float lateral=2.2f+11.7f*m;
            var delta=ray*(lateral*Follow(age,.98f))+Up*(speed*age-4.905f*age*age);
            Vector3 q=p+delta*s+e.advect*(.25f+.41f*u);
            Vector3 trail=ray*lateral*Exp(-age/.98f)+Up*(speed-9.81f*age);
            Streak(q,q-trail*s*(.031f+.063f*u),s*(.032f+.107f*u*u),
                new Color(.85f,.96f,1.08f,.79f*Ease(0,.21f,age)*(1-Ease(.8f,1,age*4.905f/speed))),u);
        }
        for(int i=0;i<8;i++){
            float n=R(seed,462+i),m=R(seed,513+i);
            var rim=p+Radial(i*2.39996f+n)*s*(1+6.14f*Sqrt(a))*(.41f+.67f*m);
            rim+=e.advect*.31f+Up*s*(.81f+1.37f*Sin(Clamp01(t/e.life)*PI));
            float r=s*(1.21f+3.9f*Ease(0,1.94f,a))*(.84f+.64f*n);
            Cloud(Mist,rim,r*1.4f,r*.8f,.32f*m,121*n,t*.66f,
                  Data(.96f,0,r,(.28f+.31f*Ease(2.64f,4.6f,a))*(1-Ease(.59f,1,t/e.life))));
        }
    }

    void Detonate(Event e,float t,float lod){
        uint seed=e.seed;
        float s=e.size,q=t/e.life,a=t/Sqrt(s);
        Vector3 anchor=e.p+e.v*t;
        if(a<.64f){
            float pulse=1-Ease(.048f,.57f,a);
            Halo(anchor+Up*s,16.5f*s,3.44f*pulse);
            float spread=s*(1.02f+10.53f*(1-Exp(-6*a)));
            for(int i=0;i<8;i++){
                float n=R(seed,15+i);
                var tip=anchor+(Radial(i*2.4f+n)*(.31f+.75f*n)+Up*(.14f+.93f*R(seed,28+i)))*spread;
                Streak(anchor,tip,.33f*s,new Color(7.8f,2.26f,.18f,pulse*.72f),n);
            }
        }
        // Burning fragments are independent of the moving hull. Fresh
        // flame stays attached at the breach while older smoke peels away.
        for(int i=0;i<12;i++){
            if(lod<.32f&&i>=6)continue;
            float n=R(seed,59+i),m=R(seed,82+i),u=R(seed,108+i);
            float age=a-(i<3?0:.37f*n);
            if(age<0)continue;
            var ray=Radial(i*2.39996f+n*1.36f);
            Vector3 offset=(ray*(.27f+.73f*m)+Up*(.13f+.87f*u))*s*(1.07f+5.37f*(1-Exp(-6*age)));
            float heat=1-Ease(.16f,1.08f+n*.63f,age);
            if(heat>.001f){
                float r=s*(1.12f+2.93f*Ease(0,.47f,age))*(.8f+.45f*m);
                Cloud(Fire,anchor+offset+Up*s*age,r,r*(.98f+.36f*u),n*Tau,n*33,age*1.54f,
                      Data(1.15f,heat*(.58f+.42f*u),r,.97f*heat));
            }
            if(age<.025f)continue;
            var p=e.p+e.advect+offset+Up*((1.76f+2.09f*m)*s*age);
            p+=ray*(.59f*s*Sin(age*.99f+n*4.77f));
            float size=s*(1.32f+2.92f*Sqrt(age))*(.68f+.42f*u);
            float fade=Ease(.025f,.42f,age)*(1-Ease(.32f,1,q));
            Cloud(Soot,p,size,size*(1.16f+.25f*n),m*Tau,86*m,age*.72f,
                Data(.014f+.036f*u+.062f*q,heat*.74f,size,.86f*fade));
        }
        // Residual fire curls out of the hole in staggered tongues.
        if(a<5.7f){
            for(int j=0;j<5;j++){
                float n=R(seed,135+j),m=R(seed,162+j);
                float cycle=Repeat(a*(1.26f+m*.29f)+j*.211f,1);
                float alive=Sin(PI*cycle)*(1-Ease(1.2f,5.7f,a));
                Vector3 p=anchor+Radial(j*2.4f)*s*n*1.93f+Up*s*(.16f+4.12f*cycle);
                float r=s*(.67f+.91f*m)*(1-.45f*cycle);
                Cloud(Fire,p,r,r*1.8f,n-.5f,n*83,a*2,Data(.81f,.68f-.36f*cycle,r,.82f*alive));
            }
        }
        if(a>5.8f||lod<.16f)return;
        int pieces=s>.57f?55:27;
        for(int i=0;i<pieces;i++){
            bool chunk=i<9;
            float n=R(seed,225+i),m=R(seed,315+i),u=R(seed,408+i);
            float life=chunk?2.23f+3.52f*m:.31f+1.25f*m;
            float age=a-.09f*n;
            if(age<0||age>life)continue;
            var ray=Radial(i*2.39996f+u*2);
            float speed=chunk?5.12f+11*n:10+32*n,lift=chunk?6+16*u:3+21*u;
            float drag=chunk?1.41f:.48f;
            var pos=e.p+e.v*Follow(t,drag)+s*(ray*speed*Follow(age,drag)+Up*(lift*age-4.905f*age*age));
            if(pos.y<-.85f)continue;
            float fade=1-Ease(.61f,1,age/life);
            if(chunk){
                float size=s*(.089f+.23f*n);
                float spin=(4.5f+8*n)*age+Tau*m;
                var w=(right*Cos(spin)+up*Sin(spin))*size;
                var h=(-right*Sin(spin)+up*Cos(spin))*(size*(.14f+.5f*Abs(Cos(spin*1.6f))));
                Push(Chip,pos,w,h,size,Data(.032f+.059f*u,Exp(-age*2.5f),size,fade),m,spin);
                if(age<1.61f)Cloud(Soot,pos,2.21f*size,1.8f*size,spin*.27f,m*91,age,Data(.055f,.12f,size,.38f*(1-age/1.61f)));
            }else{
                var trail=(ray*speed*Exp(-age/drag)+Up*(lift-9.81f*age))*s;
                Streak(pos,pos-trail*(.023f+.041f*m),s*(.027f+.047f*u),
                       new Color(8.1f,1.33f+2.75f*u,.09f,.91f*fade),m);
            }
        }
    }


    void Emit(Vector3 pos,float x,float y,Vector3 local,ref Part p){
        verts.Add(pos);pigment.Add(p.dye);
        uv.Add(new Vector4(x,y,p.seed,p.mode));
        flow.Add(new Vector4(local.x,local.y,local.z,p.age));
    }
    void Connect(int i){
        indices.Add(i);indices.Add(i+1);indices.Add(i+3);
        indices.Add(i);indices.Add(i+3);indices.Add(i+2);
    }
    void Stamp(ref Part p){
        int n=verts.Count;
        Vector3 x=p.x,y=p.y;
        float inv=1/Max(.001f,p.width);
        Emit(p.p-x-y,-1,-1,(-x-y)*inv,ref p);Emit(p.p+x-y,1,-1,(x-y)*inv,ref p);
        Emit(p.p-x+y,-1,1,(-x+y)*inv,ref p);Emit(p.p+x+y,1,1,(x+y)*inv,ref p);
        Connect(n);
    }
    void WaterJet(ref Part p){
        int steps=p.key<320?12:5;
        Vector3 axis=p.x-p.p;
        Vector3 side=Vector3.Cross(axis,(p.p+p.x)*.5f-eye).normalized;
        if(side.sqrMagnitude<.5f)side=right;
        for(int i=0;i<=steps;i++){
            float f=i/(float)steps;
            float wobble=.14f*Sin(p.age*2.3f+p.seed+f*11)*Sin(f*PI);
            Vector3 centre=p.p+axis*f+p.y*(f*(1-f)*4)+side*(p.width*wobble);
            float radius=p.width*(1.49f-.86f*f+.12f*Sin(f*16+p.seed+p.age*1.75f));
            if(i==steps)radius*=.33f;
            var w=side*radius;
            Emit(centre-w,-1,f,-side,ref p);Emit(centre+w,1,f,side,ref p);
            if(i>0)Connect(verts.Count-4);
        }
    }
    void Breaker(ref Part p){
        int steps=p.key<310?68:36;
        int strips=p.key<310?3:2;
        float r=p.x.x,w=p.y.z;
        for(int j=0;j<strips;j++){
            for(int i=0;i<=steps;i++){
                float theta=Tau*i/steps;
                float wav=.27f*Sin(7*theta+p.seed+p.age)+.17f*Cos(11*theta+p.seed*.7f-p.age);
                Vector3 rad=Radial(theta);
                for(int k=0;k<=1;k++){
                    float u=-1+2f*(k+j)/strips;
                    float radius=Max(.14f,r+w*(u+wav));
                    Vector3 anchor=p.p+rad*radius;
                    anchor.y=.104f+.118f*(1-Abs(u))+.036f*wav;
                    Emit(anchor,u,theta,rad,ref p);
                }
                if(i>0)Connect(verts.Count-4);
            }
        }
    }
    public void Tick(float dt,Camera cam,Vector3 wind){
        if(disposed||!root)return;
        if(active==0||!cam){draw.enabled=false;return;}
        view=cam;
        dt=Max(0,dt);
        var tr=view.transform;
        eye=tr.position;right=tr.right;up=tr.up;forward=tr.forward;
        GeometryUtility.CalculateFrustumPlanes(view,planes);
        float lens=Tan(Clamp(view.fieldOfView,8,140)*.5f*Deg2Rad);
        optical=1/Max(.02f,lens*lens*view.aspect);
        used=0;fill=0;ResetBuffers();
        // Visit newest events first so a fresh salvo always receives its flash.
        for(int i=active-1;i>=0;i--){
            Event e=events[i];float t=e.age;
            if(t>=e.life){events[i]=events[--active];continue;}
            float reach=(e.type==Gun?36:e.type==Hit?48:64)*e.size+e.advect.magnitude;
            if(Seen(e.p,reach+12)){
                float dist=(e.p-eye).magnitude;
                float lod=1-Ease(140*e.size+90,620*e.size+320,dist);
                if(e.type==Gun)Discharge(e,t,lod);
                else if(e.type==Hit)Detonate(e,t,lod);
                else Spray(e,t,lod);
            }
            // Exact integral of exponential velocity decay. The wind is
            // integrated per frame instead of moving old smoke when gusts turn.
            float tau=e.type==Gun?.62f:e.type==Hit?.96f:1.06f;
            float inherit=Follow(t+dt,tau)-Follow(t,tau);
            e.advect+=e.v*inherit+wind*((dt-inherit)*(e.type==Splash?.61f:.83f));
            e.age+=dt;events[i]=e;
        }
        if(used==0){draw.enabled=false;return;}
        Array.Sort(parts,0,used);
        int begin=used,remaining=MaxVerts;
        while(begin>0){
            var next=parts[begin-1];
            int amount=next.mode==Foam?(next.key<310?414:148):
                       next.mode==Jet?(next.key<320?26:12):4;
            if(remaining<amount)break;
            remaining-=amount;begin--;
        }
        for(int i=begin;i<used;i++){
            if(parts[i].mode==Jet)WaterJet(ref parts[i]);
            else if(parts[i].mode==Foam)Breaker(ref parts[i]);
            else Stamp(ref parts[i]);
        }
        mesh.Clear(true);
        mesh.SetVertices(verts);mesh.SetColors(pigment);
        mesh.SetUVs(0,uv);mesh.SetUVs(1,flow);
        mesh.SetTriangles(indices,0,false);
        mesh.bounds=new Bounds(eye,Vector3.one*(view.farClipPlane*2+500));
        draw.enabled=true;
    }
}

// The simulation owner is a plain C# object. This companion also frees the
// two native allocations when the enclosing mission destroys the root directly.
sealed class NavalFXResources : MonoBehaviour
{
    Mesh geometry;
    Material shading;
    public void Hold(Mesh mesh,Material mat){geometry=mesh;shading=mat;}
    void OnDestroy(){
        if(geometry)Destroy(geometry);
        if(shading)Destroy(shading);
    }
}

