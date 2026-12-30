using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Arcade combat for the free-control scene. The unit controller owns movement,
// weapon selection, reload timers and death animations. Only shot simulation
// and the normalized damage bars are advanced here. No Unity physics objects
// or transforms are created for individual rounds.
public sealed class SeaCombat : IDisposable
{
    public Action<SeaPawn,SeaPawn,int> Hit;
    public int Active => active;
    public int Impacts {get; private set;}
    readonly List<SeaPawn> all;
    readonly NavalFX effects;
    readonly Dictionary<SeaPawn,Damage> wounds=new Dictionary<SeaPawn,Damage>(96);
    readonly List<Damage> touched=new List<Damage>(96);
    const int Bomb=-1,AirTorp=-2,SubTorp=-3,Rocket=-4,Charge=-5;
    const int MaxRounds=8192,MaxPuffs=512;
    const float Cell=320,Gravity=9.81f;
    const int HashMask=2047;
    static readonly Vector3 Up=Vector3.up;
    static readonly Color WaterTint=new Color(.66f,.81f,.89f);
    static readonly Color Hot=new Color(6.5f,2.79f,.49f);
    static readonly Color Dim=new Color(.044f,.047f,.052f);
    // Fixed pools. Leave room for deck salvos and falling stores in a large
    // air battle. Skipping a visual tracer never suppresses its collision.
    struct Round {
        public SeaPawn owner;
        public Vector3 p,v;
        public float age,until,wetAge,runDepth;
        public int tag,seed;
        public bool wet;
    }
    readonly Round[] rounds=new Round[MaxRounds];
    int active,serial,puffSerial;
    bool disposed;
    Vector3 wind,pull=Vector3.down*Gravity;
    float now,backTime;
    static bool Finite(Vector3 v)=>v.sqrMagnitude<1e16f;
    static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
    static float Noise(int i){
        unchecked{uint x=(uint)i*0x9E3779B9u+0xA25CF195u;
        x^=x>>15;x*=0x7FEB352Du;x^=x>>16;return (x>>8)*(1f/16777216f);}
    }
    static float Ease(float a,float b,float x){x=Clamp01((x-a)/(b-a));return x*x*(3-2*x);}
    static Vector3 Surface(Vector3 p)=>new Vector3(p.x,0,p.z);
    public SeaCombat(List<SeaPawn> all,NavalFX effects){
        this.all=all??throw new ArgumentNullException(nameof(all));
        this.effects=effects;
        Reserve(Max(128,all.Count));
    }

    // The same game acceleration and inherited velocity are used here and
    // in Advance. Point the reticle partway up the visible hull, rather than
    // at its pivot under the waves. An unreachable goal stays a finite bearing.
    public Vector3 Lead(SeaPawn owner,SeaPawn target,Vector3 origin,float speed){
        Vector3 fallback=owner!=null&&owner.tr?owner.tr.forward:Vector3.forward;
        if(disposed||target==null||!target.tr||!Finite(origin))return fallback;
        Vector3 r=target.tr.position-origin;
        if(target.hull>=0)r.y+=Deck(target.hull)*.43f;
        if(!Finite(r)||r.sqrMagnitude<.0001f)return fallback;
        if(!(speed>1)||float.IsInfinity(speed))return r.normalized;
        Vector3 rel=target.velocity-(owner!=null?owner.velocity:Vector3.zero);
        float t=Min(110,r.magnitude/speed);
        Vector3 d=r;
        for(int k=0;k<9;k++){
            d=r+(rel-pull*(.5f*t))*t;
            float nt=Min(110,d.magnitude/speed);
            if(Abs(t-nt)<.000025f)break;
            t=nt;
        }
        return d.sqrMagnitude>.001f&&Finite(d)?d.normalized:r.normalized;
    }
    static float Duration(int mm){
        if(mm<16)return 3.7f;
        if(mm<25)return 4.1f;
        if(mm<40)return 5.35f;
        if(mm<76)return 8.25f;
        if(mm<150)return 31;
        if(mm<300)return 48;
        return 112;
    }
    public void Shot(SeaPawn owner,Vector3 pos,Vector3 dir,int mm,float speed){
        if(disposed||owner==null||mm<1||!Finite(pos)||!Finite(dir)||dir.sqrMagnitude<1e-7f||
           !(speed>0&&speed<8000)||!(owner.velocity.sqrMagnitude<=1000000))return;
        if(active>=MaxRounds-(mm<76?1024:256))return;
        dir.Normalize();
        int seed=unchecked(++serial);
        rounds[active++]=new Round{owner=owner,p=pos,v=dir*speed+owner.velocity,tag=mm,seed=seed,until=Duration(mm)};
        if(mm>=100)effects?.Flash(pos,dir,mm,owner.velocity);
        else if(mm>=16||(seed&1)!=0)PuffAt(Muzzle,pos,owner.velocity,dir,.22f+.019f*mm,.065f,seed);
    }
    public void Launch(SeaPawn owner,Vector3 pos,Vector3 velocity,int kind){
        if(disposed||owner==null||kind<0||kind>4||!Finite(pos)||!(velocity.sqrMagnitude<=64000000)||active>=MaxRounds)return;
        int tag=-1-kind;
        var b=new Round{owner=owner,p=pos,v=velocity,tag=tag,seed=unchecked(++serial),
            until=tag==Rocket?14:tag==Bomb?98:tag==Charge?126:tag==AirTorp?240:370};
        if(tag==Rocket)PuffAt(Muzzle,pos,owner.velocity,velocity.normalized,1.8f,.154f,b.seed);
        if((tag==SubTorp||tag==AirTorp||tag==Charge)&&pos.y<=0)Enter(ref b,false);
        rounds[active++]=b;
    }

    // A compact horizontal hash grid is rebuilt once per simulation step.
    // Each inserted box covers the unit's full displacement over that step.
    // A query visits only opposing cells, even for a large formation.
    struct Body {
        public SeaPawn pawn;
        public Quaternion inv;
        public Vector3 centre,v,lo,hi;
        public float length,beam,deck,draft,roof;
        public bool carrier,sub,air,largeAir;
        public int seen;
    }
    struct Entry { public int next,body; }
    readonly int[] heads=new int[HashMask+1];
    Body[] bodies;
    Entry[] links;
    int used,bucket,stamp;
    void Reserve(int n){
        bodies=new Body[n];links=new Entry[9*n];
    }
    static int Hash(int x,int z,bool faction){
        unchecked{return ((x*186581123)^(z*67867967)^(faction?0x4AC03:0))&HashMask;}
    }
    static float Deck(int h){
        if(h==0)return 8.8f;
        if(h>=10&&h<=21)return h==12||h==13||h==17||h==18||h==21?14.6f:17.45f;
        if(h==29)return 17.2f;
        if(h==30)return 18.5f;
        if(h==25||h==26)return 1.49f;
        if(h==27||h==28)return 3.25f;
        if(h>=32)return 6.39f;
        if(h==1)return 5.54f;
        return h==31?4.55f:4.16f;
    }
    void Grid(float delta){
        if(all.Count>bodies.Length)Reserve(Max(all.Count,bodies.Length*2));
        Array.Clear(heads,0,heads.Length);
        int old=used;used=bucket=0;
        for(int i=0;i<all.Count;i++){
            var unit=all[i];
            if(unit==null||!unit.Alive||!unit.tr||unit.neutral)continue;
            Vector3 at=unit.tr.position,v=unit.velocity;
            if(!Finite(at)||!(v.sqrMagnitude<=1000000))continue;
            Quaternion q=unit.tr.rotation;
            int h=unit.hull;
            bool air=h<0,sub=h==25||h==26,carrier=(h>=10&&h<=21)||h==29||h==30;
            float length=Clamp(unit.Length,3,315),beam=Clamp(unit.Beam,2,72);
            float deck=air?0:Deck(h);
            float draft=sub?5.9f:carrier?8.7f:h==0?10.6f:h>=32?9.6f:Clamp(.32f*beam,2.55f,7);
            float roof=air?.236f*length:sub?7.4f:carrier?deck+19:h==0?39.2f:h>=32?30:deck+Min(19,.084f*length);
            Vector3 eX=q*Vector3.right*(beam*(carrier?.79f:.57f)+1);
            Vector3 eY=q*Up*(roof+1),eZ=q*Vector3.forward*(length*.525f+1);
            Vector3 ext=new Vector3(Abs(eX.x)+Abs(eY.x)+Abs(eZ.x),Abs(eX.y)+Abs(eY.y)+Abs(eZ.y),Abs(eX.z)+Abs(eY.z)+Abs(eZ.z));
            Vector3 prev=at-v*delta,lo=Vector3.Min(prev,at)-ext,hi=Vector3.Max(prev,at)+ext;
            bodies[used]=new Body{pawn=unit,inv=Quaternion.Inverse(q),v=v,centre=at,lo=lo,hi=hi,
                length=length,beam=beam,deck=deck,draft=draft,roof=roof,air=air,carrier=carrier,sub=sub,
                largeAir=air&&(unit.id=="b25b"||unit.id=="b25d"||unit.id=="mariner")};
            int x0=FloorToInt(lo.x/Cell),x1=FloorToInt(hi.x/Cell),z0=FloorToInt(lo.z/Cell),z1=FloorToInt(hi.z/Cell);
            for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
                if(bucket>=links.Length)Array.Resize(ref links,2*links.Length);
                int hash=Hash(x,z,unit.japanese);
                links[bucket]=new Entry{next=heads[hash],body=used};
                heads[hash]=++bucket;
            }
            used++;
        }
        if(old>used)Array.Clear(bodies,used,Min(old,bodies.Length)-used);
    }
    static bool Slab(float p,float v,float min,float max,ref float a,ref float b){
        if(Abs(v)<1e-7f)return p>=min&&p<=max;
        float near=(min-p)/v,far=(max-p)/v;
        if(near>far){float t=far;far=near;near=t;}
        a=Max(a,near);b=Min(b,far);return a<=b;
    }
    static void Box(Vector3 o,Vector3 v,float x,float y,float z,float w,float h,float l,ref float first){
        float a=0,b=Min(1,first);
        if(Slab(o.y-y,v.y,-h,h,ref a,ref b)&&Slab(o.x-x,v.x,-w,w,ref a,ref b)&&Slab(o.z-z,v.z,-l,l,ref a,ref b))
            first=Min(first,a);
    }
    static bool Oval(Vector3 o,Vector3 v,ref float start,ref float end){
        float aa=Vector3.Dot(v,v),cc=Vector3.Dot(o,o)-1;
        if(aa<1e-10f)return cc<=0;
        float bb=Vector3.Dot(v,o),d=bb*bb-aa*cc;
        if(d<0)return false;
        float root=Sqrt(d);
        start=Max(start,(-bb-root)/aa);end=Min(end,(-bb+root)/aa);
        return start<=end;
    }
    static void Ellipsoid(Vector3 o,Vector3 v,float x,float y,float z,float w,float h,float l,ref float first){
        float a=0,b=Min(1,first);
        if(Oval(new Vector3((o.x-x)/w,(o.y-y)/h,(o.z-z)/l),new Vector3(v.x/w,v.y/h,v.z/l),ref a,ref b))
            first=Min(first,a);
    }
    static void Intersect(ref Body b,Vector3 origin,Vector3 delta,int tag,ref float first){
        float length=b.length,beam=b.beam;
        float shell=tag<0?(tag==AirTorp||tag==SubTorp?.32f:.23f):Clamp(.105f+.0016f*tag,.108f,.75f);
        if(b.air){
            // Fuselage, a tapered wing, tailplane and fin. A twin-engine
            // nacelle can take a hit without filling the gap to the wingtip.
            float r=.084f*length+shell;
            Ellipsoid(origin,delta,0,0,.012f*length,r,r*1.17f,.493f*length+shell,ref first);
            Ellipsoid(origin,delta,0,-.022f*length,.027f*length,.508f*beam+shell,.028f*length+shell,.157f*length+shell,ref first);
            Ellipsoid(origin,delta,0,.027f*length,-.364f*length,.215f*beam+shell,.022f*length+shell,.085f*length+shell,ref first);
            Ellipsoid(origin,delta,0,.086f*length,-.372f*length,.029f*length+shell,.127f*length+shell,.094f*length+shell,ref first);
            if(b.largeAir)for(int s=-1;s<=1;s+=2)
                Ellipsoid(origin,delta,s*.18f*beam,0,.095f*length,.68f+shell,.83f+shell,.156f*length,ref first);
            return;
        }
        if(b.sub){
            Ellipsoid(origin,delta,0,-1.92f,0,.512f*beam+shell,4.12f+shell,.502f*length+shell,ref first);
            Box(origin,delta,0,3.88f,.042f*length,.167f*beam+shell,3.34f+shell,.066f*length,ref first);
            return;
        }
        // Horizontal hull sections are rounded at bow and stern. Separate
        // deck, island and bridge shapes leave clear space over the hull.
        float top=b.deck+shell,low=-b.draft-shell;
        float a=0,f=Min(1,first);float w=.559f*beam+shell,l=.508f*length+shell;
        if(Slab(origin.y,delta.y,low,top,ref a,ref f)&&Slab(origin.x,delta.x,-.5f*beam-shell,.5f*beam+shell,ref a,ref f)
            &&Oval(new Vector3(origin.x/w,0,origin.z/l),new Vector3(delta.x/w,0,delta.z/l),ref a,ref f))
            first=Min(first,a);
        if(Max(origin.y,origin.y+delta.y)<b.deck-3-shell)return;
        if(b.carrier){
            Box(origin,delta,0,b.deck-1.1f,0,.592f*beam+shell,1.1f+shell,.477f*length,ref first);
            float side=b.pawn.hull==30?-1:1;
            Box(origin,delta,side*.49f*beam,b.deck+8,.045f*length,.136f*beam+shell,9+shell,.073f*length,ref first);
        }else{
            float height=b.roof-b.deck;
            Box(origin,delta,0,b.deck+.15f*height,-.011f*length,.303f*beam+shell,.188f*height+shell,.208f*length,ref first);
            Box(origin,delta,0,b.deck+.49f*height,(b.pawn.hull==0?.013f:.105f)*length,.157f*beam+shell,.51f*height+shell,.047f*length,ref first);
            if(b.pawn.hull==0||b.pawn.hull>=32)for(int s=-1;s<=1;s+=2)
                Box(origin,delta,0,b.deck+2.2f,s*.252f*length,.214f*beam+shell,2.7f+shell,.086f*length,ref first);
        }
    }


    // Test relative swept segments, including a moving aircraft crossing an
    // entire firing line inside a single step. The nearest surface wins even
    // if the scene list or grid traversal happens to be back-to-front.
    int Trace(ref Round b,Vector3 end,float delta,float limit,out float when){
        int marker=unchecked(++stamp),found=-1;
        float first=limit+.00001f;
        Vector3 lo=Vector3.Min(b.p,end),hi=Vector3.Max(b.p,end),span=end-b.p;
        int x0=FloorToInt(lo.x/Cell),x1=FloorToInt(hi.x/Cell);
        int z0=FloorToInt(lo.z/Cell),z1=FloorToInt(hi.z/Cell);
        bool enemy=!b.owner.japanese;
        for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
            int head=heads[Hash(x,z,enemy)];
            while(head!=0){
                Entry link=links[head-1];head=link.next;
                ref Body shape=ref bodies[link.body];
                if(shape.seen==marker)continue;
                shape.seen=marker;
                if(shape.hi.y<lo.y||shape.lo.y>hi.y||shape.hi.x<lo.x||shape.lo.x>hi.x||shape.hi.z<lo.z||shape.lo.z>hi.z)continue;
                SeaPawn target=shape.pawn;
                if(target==b.owner||target.japanese!=enemy||target.hp<=0||target.water>=1||b.wet&&shape.air)continue;
                if(b.tag==Charge&&b.wet&&!shape.sub)continue;
                Vector3 local=shape.inv*(b.p-shape.centre+shape.v*backTime);
                Vector3 motion=shape.inv*(span-shape.v*delta);
                float prior=first;
                Intersect(ref shape,local,motion,b.tag,ref first);
                if(first<prior)found=link.body;
            }
        }
        when=Min(limit,first);return found;
    }
    void Enter(ref Round b,bool splash){
        b.wet=true;b.wetAge=0;
        Vector3 heading=Flat(b.v);
        if(splash){
            b.p.y=0;
            effects?.Impact(b.p,true,b.tag==Charge?105:128,Vector3.zero);
            PuffAt(Spray,b.p,Vector3.zero,Up,1.75f,.91f,b.seed);
        }
        if(b.tag==Charge){b.v=heading*.16f-Up*6.25f;return;}
        float speed=b.tag==AirTorp?23:heading.magnitude;
        if(speed<1)speed=23;
        if(heading.sqrMagnitude<.0001f&&b.owner.tr)heading=Flat(b.owner.tr.forward);
        if(heading.sqrMagnitude<.0001f)heading=Vector3.forward;
        b.runDepth=b.tag==SubTorp&&b.v.y<-.8f?Clamp(b.p.y+b.v.y*5,-105,-1.5f):-1.5f;
        b.v=heading.normalized*speed;
    }
    static Vector3 Local(ref Body shape,Vector3 p,float ago)=>shape.inv*(p-shape.centre+shape.v*ago);
    static Vector3 Nearest(ref Body shape,Vector3 local){
        if(shape.air)return Vector3.ClampMagnitude(local,shape.length*.2f);
        float z=Clamp(local.z,-.47f*shape.length,.47f*shape.length);
        float x=.48f*shape.beam*(1-.61f*Ease(.25f,.49f,Abs(z)/shape.length));
        return new Vector3(Clamp(local.x,-x,x),Clamp(local.y,-shape.draft,shape.deck),z);
    }
    bool ChargeNear(ref Round b,float ago){
        if(b.wetAge<.56f)return false;
        for(int i=0;i<used;i++){
            ref Body shape=ref bodies[i];
            if(!shape.sub||shape.pawn.japanese==b.owner.japanese||shape.pawn.hp<=0||shape.pawn.water>=1)continue;
            Vector3 p=Local(ref shape,b.p,ago);
            if((Nearest(ref shape,p)-p).sqrMagnitude<156.25f)return true;
        }
        return false;
    }
    // True removes the projectile. Preserve the rest of the small time step on
    // water entry so release timing is unchanged at lower simulation rates.
    bool Advance(ref Round b,float delta){
        bool charge=b.tag==Charge;
        Vector3 end;
        if(b.wet){
            if(charge){float k=Max(0,1-2.3f*delta);b.v.x*=k;b.v.z*=k;}
            end=b.p+b.v*delta;
            if(!charge)end.y=MoveTowards(b.p.y,b.runDepth,delta*3.75f);
        }else end=b.p+(b.v+pull*(delta*.5f))*delta;
        bool crossing=!b.wet&&end.y<=0;
        float limit=crossing?(b.p.y<=0?0:b.p.y/Max(.000001f,b.p.y-end.y)):1;
        int hit=Trace(ref b,end,delta,limit,out float t);
        float oldAge=b.age,step=t*delta;
        b.p+=(end-b.p)*t;b.age+=step;
        if(!b.wet)b.v+=pull*step;
        else b.wetAge+=step;
        if(hit>=0){
            Detonate(ref b,hit,b.wet,backTime-step);return true;
        }
        if(crossing){
            b.p.y=0;
            if(b.tag==SubTorp||b.tag==AirTorp||charge){
                Enter(ref b,true);
                if(delta-step<.000001f)return false;
                backTime-=step;bool done=Advance(ref b,delta-step);backTime+=step;
                return done;
            }
            Detonate(ref b,-1,true,backTime-step);return true;
        }
        if(b.wet&&charge&&(b.wetAge>16||ChargeNear(ref b,backTime-step))){
            Detonate(ref b,-1,true,backTime-step);return true;
        }
        if(b.tag==Rocket&&b.age<2.9f&&FloorToInt(oldAge*25)!=FloorToInt(b.age*25))
            PuffAt(Exhaust,b.p,wind*.72f,Up,1.78f,.75f,b.seed+FloorToInt(b.age*25));
        return b.age>=b.until||!Finite(b.p);
    }
    public void Step(float dt,float time,Vector3 wind){
        if(disposed||!(dt>0&&dt<=60)||!Finite(wind))return;
        this.wind=wind;pull=wind*.018f-Up*Gravity;
        now=time;
        if(active>0){
            Grid(dt);
            int n=Min(240,CeilToInt(dt/.05f));
            float tick=dt/n;
            for(int k=0;k<n;k++){
                backTime=(n-k)*tick;
                for(int i=active-1;i>=0;i--){
                    if(!Advance(ref rounds[i],tick))continue;
                    if(disposed)return;
                    rounds[i]=rounds[--active];rounds[active]=default;
                }
            }
        }
        Progress(dt);
    }


    // Arcade tuning. These are game health budgets and effect sizes, not a
    // model of material penetration, historical payloads or explosive yield.
    static float Capacity(int h){
        if(h==0)return 3.55f;
        if(h>=32)return 2.72f;
        if(h==29||h==30)return 1.88f;
        if(h>=10&&h<=21)return h==12||h==13||h==17||h==18||h==21?1.29f:1.91f;
        if(h==1)return 1.03f;
        if(h==25||h==26)return .504f;
        if(h==27||h==28)return .395f;
        return h==31?.54f:.59f;
    }
    static float Power(int tag,bool air){
        if(air){
            if(tag<0||tag>=76)return 1.7f;
            return tag>=40?.531f:tag>=25?.217f:tag>=20?.136f:tag>=12?.061f:.035f;
        }
        if(tag==AirTorp||tag==SubTorp)return .575f;
        if(tag==Charge)return .59f;
        if(tag==Bomb)return .297f;
        if(tag==Rocket)return .087f;
        return tag>=250?.237f*Pow(tag/410f,1.24f):tag>=76?.037f*Pow(tag/127f,1.82f):
            tag>=20?.00148f*Pow(tag/25f,2.03f):tag>=12?.000136f:.000063f;
    }
    static int Size(int tag)=>tag==AirTorp||tag==SubTorp?533:tag==Charge?331:tag==Rocket?124:tag==Bomb?369:tag;
    static float Radius(int tag)=>tag==Charge?42:tag==Bomb?28:tag==AirTorp||tag==SubTorp?22:tag==Rocket?9:tag>=100?tag*.038f:0;
    void Detonate(ref Round b,int hit,bool water,float ago){
        Impacts++;
        int tag=b.tag,mm=Size(tag);
        bool sea=water||b.p.y<-.2f;
        Vector3 p=sea?Surface(b.p):b.p,motion=hit>=0?bodies[hit].v:Vector3.zero;
        if(mm>=100){
            int plume=sea?RoundToInt(mm*Lerp(1,.45f,Ease(-7,-98,b.p.y))):mm;
            effects?.Impact(p,sea,plume,motion);
            if(hit>=0&&sea&&b.p.y>-7.5f)
                effects?.Impact(p+Up*.9f,false,Max(100,mm/2),motion);
            if(sea&&b.p.y<-.5f)PuffAt(Bubbles,b.p,Vector3.zero,Up,mm*.015f,3.15f,b.seed);
        }else if(sea){
            if(mm>=20||Noise(b.seed)<.66f)
                PuffAt(Spray,p,Vector3.zero,Up,.211f+mm*.017f,.4f+mm*.009f,b.seed);
        }else{
            PuffAt(Spark,p,motion,-b.v.normalized,.29f+mm*.018f,.315f+mm*.007f,b.seed);
        }
        if(hit>=0){
            ref Body target=ref bodies[hit];
            Hurt(ref b,ref target,Local(ref target,b.p,ago),1,sea);
            if(disposed)return;
        }
        float radius=Radius(tag);
        if(radius<=0)return;
        for(int i=0;i<used;i++){
            if(i==hit)continue;
            ref Body shape=ref bodies[i];
            SeaPawn other=shape.pawn;
            if(other==b.owner||other.japanese==b.owner.japanese||other.hp<=0||other.water>=1)continue;
            if((tag==Charge&&!shape.sub)||(b.wet&&shape.air))continue;
            Vector3 local=Local(ref shape,b.p,ago);
            if(Abs(local.z)>shape.length*.5f+radius||Abs(local.x)>shape.beam*.5f+radius||Abs(local.y)>shape.roof+radius)continue;
            Vector3 edge=Nearest(ref shape,local);
            float d=(edge-local).magnitude;
            if(d>=radius)continue;
            float k=1-Ease(0,radius,d);
            k*=tag==Charge?.94f:shape.air?.58f:.42f;
            if(k>.012f)Hurt(ref b,ref shape,edge,k,sea);
            if(disposed)return;
        }
    }
    sealed class Damage {
        public SeaPawn unit;
        public Vector3 point,second;
        public float secondHeat,hot,trailTime,floodDelay;
        public int trailCount,trailNext;
        public readonly Trail[] trail;
        public readonly Burns burns=new Burns();
        public Damage(SeaPawn p){
            unit=p;
            point=p.Air?Vector3.zero:Up*(Deck(p.hull)+.55f);
            trail=new Trail[48];
        }
    }
    struct Trail { public Vector3 at,drift; public float born,heat; }
    Damage Register(SeaPawn p){
        if(!wounds.TryGetValue(p,out var d)){
            d=new Damage(p);wounds.Add(p,d);touched.Add(d);
        }
        return d;
    }
    void Hurt(ref Round round,ref Body body,Vector3 point,float power,bool wet){
        SeaPawn p=body.pawn;
        if(p.hp<=0||p.water>=1||!p.tr)return;
        int tag=round.tag;
        bool torp=tag==AirTorp||tag==SubTorp;
        float burn,flood=0,loss=Power(tag,body.air)*power;
        if(body.air){
            if(body.largeAir)loss*=p.id=="mariner"?.435f:.62f;
            else if(p.id=="tbm"||p.id=="sb2c")loss*=.82f;
            loss*=Lerp(.83f,1.14f,Noise(round.seed+19));
            // Wingtip strikes tear fabric but don't promise an engine fire.
            bool outboard=Abs(point.x)>.27f*body.beam;
            if(outboard)loss*=.77f;
            burn=loss*(outboard?.28f:point.z>0?1.16f:.67f);
        }else{
            float capacity=Capacity(p.hull);
            float zone=1-Ease(.25f,.48f,Abs(point.z)/body.length);
            float level=1-Ease(.45f,body.deck*.61f+.6f,point.y);
            loss*=(.87f+.13f*zone)/capacity;
            if(tag>0&&tag<50)loss*=Lerp(.88f,.16f,Clamp01((capacity-.45f)*.65f));
            burn=loss*(wet?.34f:Lerp(.91f,1.68f,1-level));
            if(tag==Bomb||tag==Rocket)burn*=1.29f;
            if(torp||tag==Charge)flood=loss*1.68f;
            else if(tag<0||tag>=76)flood=loss*(wet?1.08f:.049f+level*.71f);
            else if(tag>=25)flood=loss*level*.135f;
        }
        if(loss<=0)return;
        Damage d=Register(p);
        p.hp=Clamp01(p.hp-loss);
        p.fire=Clamp01(p.fire+burn);
        p.water=Clamp01(p.water+flood);
        if(p.water>=1)p.hp=0;
        if(flood>.001f)d.floodDelay=12;
        if(body.air||tag<0||tag>=20){
            float radius=body.air?Clamp(.13f+.008f*Size(tag),.14f,1.26f):Clamp(.27f+.028f*Size(tag),.34f,15);
            d.burns.Add(point,radius*(.54f+.46f*power));
        }
        // Local-space hotspots stay on the turning hull. Indirect hits are
        // already projected to the nearest section of the victim.
        Vector3 spot=point;
        if(!body.air){
            spot.x*=.76f;
            spot.y=Max(body.deck+.29f,point.y);
        }
        if(burn>d.hot*.72f||d.hot<.00012f){
            if(!body.air&&(d.point-spot).sqrMagnitude>81&&d.hot>d.secondHeat){
                d.second=d.point;d.secondHeat=d.hot;
            }
            d.point=spot;d.hot=burn;
        }else if(!body.air&&(d.point-spot).sqrMagnitude>81&&d.secondHeat<burn){
            d.second=spot;d.secondHeat=burn;
        }
        // Keep the last substantial fire anchored when a stray tracer lands.
        Hit?.Invoke(round.owner,p,tag);
    }
    void Progress(float dt){
        // Also recognize damage supplied by a scenario or a collision.
        for(int i=0;i<all.Count;i++){
            var p=all[i];
            if(p!=null&&p.tr&&!p.neutral&&(p.fire>0||p.water>0||p.hp<.78f)&&!wounds.ContainsKey(p))Register(p);
        }
        for(int i=0;i<touched.Count;i++){
            var d=touched[i];var p=d.unit;
            if(!p.tr||!p.tr.gameObject.activeSelf)continue;
            float heat=p.fire,water=p.water;
            if(p.hp>0&&water<1){
                if(p.Air){
                    p.hp=Clamp01(p.hp-dt*heat*heat*.043f);
                    p.fire=Clamp01(heat-dt*(heat>.59f?.002f:.016f));
                }else{
                    d.floodDelay-=dt;
                    float worsening=Ease(.48f,.85f,water);
                    float pump=d.floodDelay>0?0:.0029f*p.hp;
                    p.water=Clamp01(water+dt*(.0072f*worsening-pump));
                    p.hp=Clamp01(p.hp-dt*(heat*heat*.0054f+water*water*.0059f));
                    p.fire=Clamp01(heat-dt*(.002f+.008f*p.hp));
                }
            }
            if(p.water>=1)p.hp=0;
            d.hot*=Max(0,1-.061f*dt);d.secondHeat*=Max(0,1-.078f*dt);
            if(now<d.trailTime)continue;
            float strength=Clamp01(Max(p.fire,p.Air?1-p.hp-.27f:(1-p.hp)*.63f));
            if(strength<=.019f)continue;
            Vector3 source=p.tr.TransformPoint(d.point);
            if(source.y<-.37f)continue;
            d.trailTime=now+(p.Air?.046f:.271f);
            // Emit in world space. A turn or a subsequent hit must not rotate
            // an existing smoke column or teleport it to a different deck.
            d.trail[d.trailNext]=new Trail{at=source,drift=p.Air?wind*.57f:wind*.84f+p.velocity*.17f,born=now,heat=strength};
            d.trailNext=(d.trailNext+1)%d.trail.Length;d.trailCount=Min(d.trail.Length,d.trailCount+1);
        }
    }


    // Transient effects share the parent's single transparent batch. Draw is
    // independent of the number of simulation substeps and never ages rounds.
    const int Muzzle=1,Spray=2,Spark=3,Exhaust=4,Bubbles=5;
    struct Puff {
        public int type,seed;
        public Vector3 p,v,axis;
        public float born,r,life;
    }
    readonly Puff[] puffs=new Puff[MaxPuffs];
    void PuffAt(int type,Vector3 p,Vector3 v,Vector3 axis,float r,float life,int seed){
        int n=unchecked(puffSerial++)&(MaxPuffs-1);
        puffs[n]=new Puff{type=type,p=p,v=v,axis=axis,r=r,life=life,born=now,seed=seed};
    }
    static Color A(Color c,float opacity){c.a=opacity;return c;}
    static void PuffDraw(ActionFX fx,ref Puff f,Vector3 eye,float t,bool near){
        float a=Clamp01(t/f.life),k=1-a,r=f.r,n=Noise(f.seed),phase=n*174.87f;
        Vector3 p=f.p+f.v*t;
        switch(f.type){
        case Muzzle:
            if((p-eye).sqrMagnitude<.42f)return;
            Vector3 tip=p+f.axis*r*(1.19f+.7f*n+.55f*a);
            fx.Beam(p,tip,.135f*r,A(Hot,k));
            fx.Glow((p+tip)*.5f,r*(1.2f+.44f*a),ActionFX.Flare,.67f*k);
            if(near)fx.Smoke(tip,r*.61f,r*.31f,new Color(.83f,.59f,.32f,.41f*k),phase+a);
            break;
        case Spray:
            float h=r*4.7f*Sin(PI*Pow(a,.69f));
            fx.Smoke(p+Up*(.54f*h),(.48f+.72f*a)*r,h*.7f+.1f, A(WaterTint,.88f*k),phase+3*a);
            if(near){
                Vector3 tilt=new Vector3(Cos(phase),0,Sin(phase))*r;
                fx.Smoke(p+Up*.23f*r,r*(.83f+2.31f*a),r*.36f,A(WaterTint,k*.58f),phase+1);
                for(int s=-1;s<=1;s+=2)
                    fx.Beam(p+tilt*(s*a*.3f),p+tilt*(s*a*1.31f)+Up*h*(s>0?.75f:.47f),r*.113f,A(WaterTint,k*.88f));
            }
            break;
        case Spark:
            if(a<.42f)fx.Glow(p,r*(1.85f+a),Hot,1-a/.42f);
            fx.Smoke(p+Up*a*r,r*(.48f+1.47f*a),r*(.7f+1.5f*a),A(Dim,.74f*k),phase+a*1.3f);
            if(near&&a<.65f)for(int j=0;j<4;j++){
                float ang=phase+j*2.398f;
                Vector3 axis=(new Vector3(Cos(ang),.22f+Noise(f.seed+j*3),Sin(ang))+f.axis*1.09f);
                Vector3 q=p+axis*(r*a*4.62f)-Up*(4.9f*t*t);
                fx.Beam(q,q-axis*(.63f*r),.032f*r,A(Hot,k*k));
            }
            break;
        case Exhaust:
            float size=r*(.64f+a+n*.45f);
            fx.Smoke(p+Up*a,size,size,new Color(.43f,.46f,.49f,.48f*k),phase+a);
            break;
        case Bubbles:
            if(eye.y<1||p.y>-6)for(int j=0;j<(near?12:3);j++){
                float ang=phase+j*2.4f,spread=r*Sqrt(a);
                Vector3 q=p+new Vector3(Cos(ang),Noise(f.seed+3*j)*1.9f,Sin(ang))*spread;
                q.y=Min(-.11f,q.y+4*t);float s=spread*(.36f+.61f*Noise(f.seed+j));
                fx.Smoke(q,s,s*1.36f,A(WaterTint,k*.5f),ang+a);
            }
            break;
        }
    }
    static void Wake(ActionFX fx,ref Round b,Vector3 eye,float time,float d2){
        if(b.tag==Charge){
            if(eye.y>1&&b.p.y<-2||d2>700*700)return;
            for(int j=0;j<6;j++){
                float a=Repeat(time*1.08f+j/6f,1),s=.24f+.72f*a;
                Vector3 q=b.p+Up*(a*Min(9,6*b.wetAge));q.y=Min(0,q.y);
                fx.Smoke(q,s,s*1.6f,A(WaterTint,.29f*(1-a)),j+b.seed*.003f+a);
            }
            return;
        }
        float speed=b.v.magnitude;
        Vector3 dir=b.v/Max(.1f,speed),across=Vector3.Cross(Up,dir);
        float reach=Min(62,b.wetAge*speed);
        if(reach<.1f)return;
        bool under=eye.y<-.25f;
        float strength=under?1:Ease(-8,-1.75f,b.p.y);
        if(strength<=0)return;
        Vector3 head=under?b.p:Surface(b.p)+Up*.29f;
        float vis=Min(1,reach*.167f)*strength;
        if(!under){
            fx.Beam(head,head-dir*reach,.59f,A(WaterTint,.46f*vis));
            for(int s=-1;s<=1;s+=2){
                Vector3 start=head-dir*.49f+across*(.14f*s);
                fx.Beam(start,start+(-dir+across*(.112f*s))*reach,.23f,A(WaterTint,.273f*vis));
            }
        }
        int count=d2<550*550?20:d2<1800*1800?9:4;
        for(int j=0;j<count;j++){
            float a=Repeat(time*speed/62+j/(float)count,1);
            float n=Noise(b.seed+j);
            Vector3 c=head-dir*(a*reach)+across*(n-.5f)*(.4f+a*4);
            if(under)c+=Up*Min(-.28f-c.y,a*1.53f);
            else c.y+=.16f*Sin(time*3+j);
            float w=(under?.25f:.36f)+a*1.31f+n*.28f;
            fx.Smoke(c,w,w*(under?1:.58f),A(WaterTint,(1-a)*vis*(under?.65f:.83f)),n*451+a);
        }
    }
    static void TrailDraw(ActionFX fx,Damage d,float time,float dist){
        var p=d.unit;
        int stride=dist<670*670?1:dist<1700*1700?2:4;
        for(int j=stride-1;j<d.trailCount;j+=stride){
            int ix=(d.trailNext+d.trail.Length-d.trailCount+j)%d.trail.Length;
            var sample=d.trail[ix];float t=time-sample.born;
            if(t<0||t>=2.24f)continue;
            float k=t/2.24f,n=Noise(ix+117*p.number),power=sample.heat;
            Vector3 q=sample.at+sample.drift*t+Up*(4.75f*k+2*n*k);
            float w=(.49f+.96f*n+k*2.63f)*(.72f+.85f*power);
            Color c=Color.Lerp(new Color(.31f,.33f,.35f),Dim,Clamp01(power*1.89f));
            fx.Smoke(q,w,w*1.12f,A(c,(1-k)*(.29f+.5f*power)),n*134+k*1.1f);
            if(t<.27f&&power>.36f){
                fx.Glow(q,w*1.32f,ActionFX.Fire,.58f*(1-t/.27f));
                fx.Smoke(q,w*.67f,w*.67f,A(Hot,.71f*(1-t/.27f)),n*151+k);
            }
        }
    }
    static void Column(ActionFX fx,Damage d,float time,float d2,float scale){
        int stride=d2<1080*1080?1:d2<2900*2900?2:5;
        for(int j=0;j<d.trailCount;j++){
            int ix=(d.trailNext+d.trail.Length-d.trailCount+j)%d.trail.Length;
            if(ix%stride!=0&&j+1<d.trailCount)continue;
            var s=d.trail[ix];float t=time-s.born;
            if(t<0||t>=13)continue;
            float a=t/13,n=Noise(ix+31*d.unit.number),swell=Noise(ix+810);
            float w=scale*(.36f+Sqrt(s.heat)*1.3f);
            float spread=(.57f+3.21f*a+.7f*n)*w;
            Vector3 q=s.at+s.drift*t+new Vector3((n-.43f)*1.36f*a,11.3f*Pow(a,.81f)+.6f,(swell-.48f)*1.54f*a)*w;
            float c=Lerp(.117f,.039f,Ease(.04f,.47f,s.heat))+.057f*a+.014f*n;
            float alpha=(1-a)*Lerp(.33f,.85f,Ease(.03f,.25f,s.heat));
            fx.Smoke(q,spread,spread*1.18f,new Color(c,c*.971f,c*.897f,alpha),n*413+a*1.39f);
        }
    }
    static void Blaze(ActionFX fx,Vector3 p,Vector3 drift,float width,float time,float d2,int seed){
        if(p.y<0)return;
        if(d2>2400*2400){fx.Glow(p+Up*width,width*1.7f,Hot,.68f);return;}
        int count=d2>790*790?5:10;
        for(int i=0;i<count;i++){
            float n=Noise(seed+i*67),a=Repeat(time*(.74f+.36f*n)+.612f*i,1);
            Vector3 q=p+drift*a*.36f+new Vector3((n-.5f)*1.1f,.3f+1.94f*a,(Noise(i+seed)-.5f)*.81f)*width;
            float fade=1-a;
            fx.Smoke(q,width*(.51f-.27f*a),width*(.8f+.13f*n),
                new Color(4.6f-3.79f*a,1.09f-.99f*a,.032f,.79f*fade),n*421+a*2.9f);
            if((i&1)==0)fx.Glow(q,width*(.91f-.53f*a),ActionFX.Fire,.57f*fade);
        }
    }
    void Wounds(ActionFX fx,Vector3 eye,Vector3 forward,float time){
        for(int i=0;i<touched.Count;i++){
            var d=touched[i];var p=d.unit;Transform tr=p.tr;
            if(!tr||!tr.gameObject.activeSelf){d.burns.Unbind();continue;}
            Vector3 at=tr.position,rel=at-eye;float d2=rel.sqrMagnitude;
            bool viewed=Vector3.Dot(rel,forward)>-210;
            d.burns.Draw(tr,viewed&&d2<(p.Air?510*510:1430*1430));
            if(!viewed||d2>(p.Air?5100*5100:12500*12500))continue;
            if(p.Air){
                TrailDraw(fx,d,time,d2);
                if(p.fire>.29f&&d2<700*700){
                    Vector3 q=tr.TransformPoint(d.point);
                    fx.Glow(q,1.3f+p.fire,Hot,.46f*p.fire);
                }
                continue;
            }
            float scale=Clamp(p.Beam*.26f,2.35f,9.5f);
            Column(fx,d,time,d2,scale);
            float heat=Max(p.fire,Max(0,.2f-p.hp));
            if(heat<.027f)continue;
            Vector3 source=tr.TransformPoint(d.point);
            if(source.y<-.37f)continue;
            float w=scale*(.12f+Sqrt(heat)*1.25f);
            Vector3 drift=wind*.8f-p.velocity*.66f;
            Blaze(fx,source,drift,w,time,d2,p.number*77);
            if(d.secondHeat>.025f&&heat>.12f&&d2<1690*1690)
                Blaze(fx,tr.TransformPoint(d.second),drift,w*.68f,time+.3f,d2,p.number*77+398);
        }
    }


    readonly Stores stores=new Stores();
    public void Draw(ActionFX fx,Camera cam,float time){
        if(disposed||fx==null||!cam)return;
        Vector3 eye=cam.transform.position,forward=cam.transform.forward;
        Vector3 right=cam.transform.right,up=cam.transform.up;
        float yLimit=cam.orthographic?3000:Tan(cam.fieldOfView*Deg2Rad*.5f);
        float xLimit=yLimit*cam.aspect;
        bool Visible(Vector3 delta,float pad){
            float z=Vector3.Dot(delta,forward)+pad;
            return z>0&&Abs(Vector3.Dot(delta,right))<pad+xLimit*z&&Abs(Vector3.Dot(delta,up))<pad+yLimit*z;
        }
        int remaining=2100;
        for(int i=active-1;i>=0;i--){
            ref Round b=ref rounds[i];int tag=b.tag;
            if(tag>0&&tag<20&&b.seed%3!=1)continue;
            Vector3 offset=b.p-eye;
            if(!Visible(offset,b.wet?75:tag>=76?52:19))continue;
            float d2=offset.sqrMagnitude;
            if(tag<0){
                if(d2>5900*5900)continue;
                if(d2<(tag==AirTorp||tag==SubTorp?960*960:520*520))stores.Show(cam,ref b);
                if(b.wet)Wake(fx,ref b,eye,time,d2);
                else if(tag==Rocket&&b.age<2.9f){
                    Vector3 dir=b.v.normalized;float flame=1-Ease(2.3f,2.9f,b.age);
                    fx.Beam(b.p-dir*.58f,b.p-dir*3.34f,.132f,A(Hot,flame));
                    fx.Glow(b.p-dir,1.35f,ActionFX.Flare,.83f*flame);
                }else if(d2>320*320&&d2<1280*1280)
                    fx.Beam(b.p,b.p-b.v.normalized*(tag==AirTorp?5.2f:1.36f),.17f,A(Dim,.83f));
                continue;
            }
            bool heavy=tag>=76;
            if(!heavy&&(d2>3850*3850||remaining--<=0)||d2>15800*15800||d2<.54f)continue;
            float streak=Min(b.age,heavy?.023f:.012f);
            if(streak<=0)continue;
            float width=heavy?Max(.087f,tag*.00067f):.017f+.00065f*tag;
            Color tracer=b.owner.japanese?new Color(4.21f,.71f,.147f):new Color(4.62f,2.31f,.58f);
            Vector3 tail=b.p-b.v*streak;
            // Stop the tail short of a gun-sight camera at the muzzle.
            if(Vector3.Dot(tail-eye,offset)<.1f)tail=Vector3.Lerp(b.p,tail,.42f);
            fx.Beam(b.p,tail,width,A(tracer,heavy?.93f:.78f));
            if(heavy||d2<960*960)
                fx.Glow(b.p,Max(Sqrt(d2)*.00147f,width*4),Hot,heavy?.58f:.41f);
            if(heavy&&d2<3990*3990)
                fx.Beam(tail,tail-(b.p-tail)*1.4f,width*1.38f,new Color(.49f,.45f,.38f,.24f));
        }
        for(int i=0;i<puffs.Length;i++){
            ref Puff f=ref puffs[i];float age=time-f.born;
            if(f.life<=0||age<0||age>=f.life)continue;
            Vector3 rel=f.p-eye;float r=rel.sqrMagnitude;
            if(r<=1790*1790&&Visible(rel,48))PuffDraw(fx,ref f,eye,age,r<450*450);
        }
        Wounds(fx,eye,forward,time);
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;
        for(int i=0;i<touched.Count;i++)touched[i].burns.Unbind();
        touched.Clear();wounds.Clear();Hit=null;
        Array.Clear(rounds,0,active);Array.Clear(bodies,0,used);
        used=active=0;stores.Dispose();
    }

    // Hardware rendering is isolated here; combat math is independent of
    // cameras, materials, colliders, draw distance and the Unity frame rate.
    sealed class Burns {
        static readonly int Frame=Shader.PropertyToID("_HullFrame");
        static readonly int Count=Shader.PropertyToID("_BurnCount");
        static readonly int Marks=Shader.PropertyToID("_BurnMarks");
        readonly Vector4[] hot=new Vector4[6];
        int count;
        Transform root;
        bool changed;
        MaterialPropertyBlock block;
        Renderer[] candidates;
        readonly List<Renderer> bound=new List<Renderer>(12);
        public void Add(Vector3 p,float radius){
            int slot=0;
            for(int i=0;i<count;i++){
                Vector4 a=hot[i];
                if(((Vector3)a-p).sqrMagnitude<.168f*(a.w+radius)*(a.w+radius)){
                    if(radius>a.w){
                        hot[i]=new Vector4(p.x,p.y,p.z,radius);changed=true;
                    }
                    return;
                }
                if(hot[i].w<hot[slot].w)slot=i;
            }
            if(count<hot.Length)slot=count++;
            else if(hot[slot].w>radius)return;
            hot[slot]=new Vector4(p.x,p.y,p.z,radius);changed=true;
        }
        public void Unbind(){
            for(int i=0;i<bound.Count;i++){
                Renderer r=bound[i];
                if(!r)continue;
                r.GetPropertyBlock(block);block.SetFloat(Count,0);r.SetPropertyBlock(block);
            }
            bound.Clear();
        }
        public void Draw(Transform tr,bool near){
            if(count==0||!near){if(bound.Count>0){Unbind();changed=true;}return;}
            if(root!=tr){
                root=tr;changed=true;
                candidates=tr.GetComponentsInChildren<Renderer>(true);
                if(block==null)block=new MaterialPropertyBlock();
            }
            if(changed){
                Unbind();changed=false;
                // Avoid writing a property block every frame to hundreds of
                // independent gun, wheel and propeller renderers.
                for(int i=0;i<candidates.Length&&bound.Count<24;i++){
                    Renderer r=candidates[i];
                    if(!r||!(r is MeshRenderer))continue;
                    Bounds box=r.bounds;
                    for(int j=0;j<count;j++){
                        float range=hot[j].w*1.53f+.15f;
                        if(box.SqrDistance(tr.TransformPoint(hot[j]))>range*range)continue;
                        bound.Add(r);break;
                    }
                }
            }
            Matrix4x4 frame=tr.worldToLocalMatrix;
            for(int i=0;i<bound.Count;i++){
                Renderer r=bound[i];if(!r)continue;
                r.GetPropertyBlock(block);
                block.SetMatrix(Frame,frame);block.SetFloat(Count,count);block.SetVectorArray(Marks,hot);
                r.SetPropertyBlock(block);
            }
        }
    }


    // Reuse four small, vertex-coloured visual silhouettes for every release.
    // The two torpedo variants share their visual geometry.
    sealed class Stores {
        readonly Mesh[] pool=new Mesh[4];
        Material material;
        static Mesh Build(int type){
            bool torp=type==1,rocket=type==2,drum=type==3;
            float radius=torp?.267f:drum?.32f:rocket?.083f:.215f;
            float length=torp?5.34f:drum?.84f:rocket?1.67f:1.84f;
            Color steel=new Color(.152f,.166f,.166f),brass=new Color(.55f,.305f,.043f);
            Color paint=torp?new Color(.093f,.106f,.119f):new Color(.114f,.122f,.061f);
            Color dark=paint*.41f;dark.a=1;
            var pos=new List<Vector3>(272);var colors=new List<Color>(272);
            var triangles=new List<int>(1260);
            const int detail=16;
            void Vertex(Vector3 p,Color colour){pos.Add(p);colors.Add(colour);}
            void Quad(int a,int b,int c,int d){
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(a);triangles.Add(c);triangles.Add(d);
            }
            void Ring(float z,float r,Color color){
                int start=pos.Count;
                for(int j=0;j<detail;j++){
                    float a=j*(2*PI/detail);
                    Vertex(new Vector3(radius*r*Cos(a),radius*r*Sin(a),z*length),color);
                    if(start==0)continue;
                    int x=start+j,y=start+(j+1)%detail;
                    Quad(x-detail,y-detail,y,x);
                }
            }
            if(drum){
                Ring(-.5f,.01f,dark);Ring(-.5f,.94f,dark);Ring(-.47f,1,steel);
                for(int j=-1;j<=1;j+=2){
                    float s=.327f*j;
                    Ring(s-.048f,1,paint);Ring(s-.044f,1.058f,dark);
                    Ring(s+.045f,1.058f,steel);Ring(s+.049f,1,paint);
                }
                Ring(.47f,1,paint);Ring(.5f,.94f,steel);Ring(.5f,.01f,dark);
            }else{
                Ring(-.5f,.025f,dark);Ring(-.498f,torp?.26f:.42f,dark);
                Ring(-.48f,torp?.28f:.47f,steel);
                Ring(-.42f,torp?.53f:.52f,paint);
                Ring(-.27f,torp?.95f:.76f,paint);
                Ring(-.166f,1,paint);Ring(.214f,1,paint);
                Ring(.217f,1.004f,brass);Ring(.24f,1.004f,brass);
                Ring(.243f,1,paint);Ring(.338f,torp?1:.931f,paint);
                Ring(.402f,torp?.953f:.80f,torp?dark:paint);
                Ring(.457f,.61f,torp?dark:paint);Ring(.491f,.28f,steel);Ring(.5f,.01f,steel);
                int finStart=pos.Count;
                for(int j=0;j<4;j++){
                    float a=j*PI*.5f+.25f*PI;
                    Vector3 axis=new Vector3(Cos(a),Sin(a),0)*radius;
                    Vector3 side=Vector3.Cross(axis,Vector3.forward)*.055f;
                    float span=torp?1.47f:rocket?1.98f:1.24f;
                    for(int s=-1;s<=1;s+=2){
                        Vertex(axis*.16f+side*s-Vector3.forward*(length*.489f),dark);
                        Vertex(axis*span+side*s-Vector3.forward*(length*.491f),steel);
                        Vertex(axis*(span*.87f)+side*s-Vector3.forward*(length*.382f),paint);
                        Vertex(axis*.46f+side*s-Vector3.forward*(length*.258f),dark);
                    }
                    int k=finStart+8*j;
                    Quad(k,k+1,k+2,k+3);Quad(k+7,k+6,k+5,k+4);
                    for(int v=0;v<3;v++)Quad(k+v,k+v+4,k+v+5,k+v+1);
                }
            }
            Mesh m=new Mesh{name="Free command • store "+type};
            m.SetVertices(pos);m.SetColors(colors);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public void Show(Camera camera,ref Round b){
            int type=b.tag==Bomb?0:b.tag==Rocket?2:b.tag==Charge?3:1;
            Mesh mesh=pool[type];
            if(!mesh)mesh=pool[type]=Build(type);
            if(!material){
                material=Hangar.ShaderMat("Armor");
                material.name="Free command • stores";material.SetFloat("_Cull",0);
                material.SetFloat("_Metal",.39f);material.SetFloat("_Gloss",.42f);
            }
            Vector3 axis=b.v.sqrMagnitude>.0001f?b.v.normalized:Vector3.forward;
            Quaternion q=Quaternion.LookRotation(axis,Abs(axis.y)>.99f?Vector3.right:Up);
            if(type==3)q*=Quaternion.Euler(0,0,b.age*111);
            Graphics.DrawMesh(mesh,Matrix4x4.TRS(b.p,q,Vector3.one),material,0,camera,0,null,
                ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
        }
        public void Dispose(){
            for(int i=0;i<pool.Length;i++)if(pool[i])UnityEngine.Object.Destroy(pool[i]);
            if(material)UnityEngine.Object.Destroy(material);
        }
    }
}


