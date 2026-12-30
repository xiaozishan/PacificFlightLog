using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// A visual reconstruction, not a finite-element simulation. The two large
// masses and the torn starboard bottom follow the disposition of the wreck.
// Only this ship's MeshFilters are switched. Hangar's shared assets stay intact.
public class Wreck {
    readonly Transform hull;
    readonly GameObject broken;
    readonly Transform[] pieces = new Transform[3];
    readonly List<Skin> skins = new List<Skin>();
    readonly List<Plate> spray = new List<Plate>();
    readonly Material inside;
    int state = -1;

    class Skin {
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Mesh whole, aft, both;
        public bool visible;
        public void Select(int phase) {
            filter.sharedMesh = phase==0 ? whole : phase==1 ? aft : both;
            renderer.enabled = visible && phase!=3;
        }
    }
    struct Plate {
        public Transform t;
        public Vector3 start, speed, axis;
        public float spin, delay;
    }
    struct V {
        public Vector3 p,n;
        public Vector2 uv;
        public Color c;
        public V(Vector3 pos,Vector3 normal,Vector2 tex,Color color) {
            p=pos; n=normal; uv=tex; c=color;
        }
        public static V Cross(V a,V b,float da,float db) {
            float t=da/(da-db);
            return new V(Vector3.LerpUnclamped(a.p,b.p,t), Vector3.LerpUnclamped(a.n,b.n,t).normalized,
                Vector2.LerpUnclamped(a.uv,b.uv,t), Color.LerpUnclamped(a.c,b.c,t));
        }
    }
    class Batch {
        readonly List<Vector3> p=new List<Vector3>(), normal=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        readonly int[] source;
        public Batch(int n=0) { source=new int[n]; }
        public int Add(V v) {
            int i=p.Count; p.Add(v.p);normal.Add(v.n);uv.Add(v.uv);colors.Add(v.c);return i;
        }
        int Map(int i,V v) {
            if(source[i]==0)source[i]=Add(v)+1;
            return source[i]-1;
        }
        public void Tri(int a,int b,int c) { indices.Add(a);indices.Add(b);indices.Add(c); }
        public void Face(Vector3 a,Vector3 b,Vector3 c,Color color) {
            var n=Vector3.Cross(b-a,c-a).normalized;
            Tri(Add(new V(a,n,Vector2.zero,color)),Add(new V(b,n,Vector2.up,color)),Add(new V(c,n,Vector2.one,color)));
        }
        public void Beam(Vector3 a,Vector3 b,float r,Color color) {
            var d=(b-a).normalized;
            var h=Vector3.Cross(d,Abs(d.y)>.93f?Vector3.right:Vector3.up).normalized*r;
            var k=Vector3.Cross(h,d);
            var l=h+k;
            for(int j=0;j<4;j++){
                var m=j==0?h-k:j==1?-h-k:j==2?k-h:h+k;
                Face(a+l,b+l,b+m,color);Face(a+l,b+m,a+m,color);
                l=m;
            }
        }
        // Clip faces crossing the fracture, retaining the source winding,
        // interpolated UVs and baked vertex occlusion along the new edge.
        public void Clip(V[] v, int[] ix,int first, float[] field,bool positive) {
            int start=-1,last=-1;
            for(int j=0;j<3;j++){
                int a=ix[first+j], b=ix[first+(j+1)%3];
                float x=field[a],y=field[b];
                if((x>=0)==positive){
                    int q=Map(a,v[a]);
                    if(start<0)start=q;else if(last!=start)Tri(start,last,q);
                    last=q;
                }
                if((x>=0)!=(y>=0)){
                    int q=Add(V.Cross(v[a],v[b],x,y));
                    if(start<0)start=q;else if(last!=start)Tri(start,last,q);
                    last=q;
                }
            }
        }
        public void Build(Transform parent,string name,Material mat) {
            if(indices.Count==0)return;
            var m=new Mesh{name=name,indexFormat=p.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(p);m.SetNormals(normal);m.SetUVs(0,uv);m.SetColors(colors);
            m.SetTriangles(indices,0);m.UploadMeshData(true);
            var o=Child(parent,name);
            o.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=o.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
    }

    static Transform Child(Transform parent,string name) {
        Transform t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    // The mobile version cuts the same geometry during the flight in small
    // batches. No worker threads touch Unity meshes, transforms or materials.
    IEnumerator<int> cutting;
    public Wreck(Transform ship,bool incremental=false) {
        hull=ship;
        var originals=ship.GetComponentsInChildren<MeshFilter>(true);
        broken=Child(ship,"Magazine rupture").gameObject;
        broken.SetActive(false);
        pieces[0]=Child(broken.transform,"Inverted afterbody");
        pieces[1]=Child(broken.transform,"Separated bow");
        pieces[2]=Child(broken.transform,"Starboard shell plating");
        inside=Hangar.ShaderMat("Armor");
        inside.name="Fractured steel";inside.SetFloat("_Cull",0);
        inside.SetFloat("_Gloss",.26f);inside.SetFloat("_Metal",.54f);
        cutting=PrepareMeshes(originals).GetEnumerator();
        if(!incremental)Advance(double.PositiveInfinity);
    }
    public bool Ready=>cutting==null;
    public void Advance(double ms){
        if(cutting==null)return;
        double end=Time.realtimeSinceStartupAsDouble+ms*.001;
        do{
            if(!cutting.MoveNext()){
                cutting.Dispose();cutting=null;
                state=-1;Reset();return;
            }
        }while(Time.realtimeSinceStartupAsDouble<end);
    }
    IEnumerable<int> PrepareMeshes(MeshFilter[] originals){
        foreach(var f in originals){
            if(!f || f.transform.parent!=hull)continue;
            var mesh=f.sharedMesh;
            if(!mesh || !mesh.isReadable || !f.gameObject.activeSelf) continue;
            var r=f.GetComponent<MeshRenderer>();
            if(!r || mesh.subMeshCount==0 || mesh.GetTopology(0)!=MeshTopology.Triangles)continue;
            foreach(int progress in Cut(f,r,mesh))yield return progress;
        }
        if(skins.Count!=0)BuildInterior();
    }

    static float Crack(float x,float y) {
        return 56f+.18f*x-.22f*y+Sin(.84f*x+.53f*y)*1.03f+.56f*Sin(1.53f*x-1.91f*y);
    }
    static float PlateField(Vector3 a) {
        float u=(a.z+22)*.055f,v=(a.y+5.5f)*.115f,w=(a.x-17)*.087f;
        return 1-u*u-v*v-w*w+.09f*Sin(a.z*1.39f+a.x)*Cos(a.y*2.2f);
    }
    static Vector3 Dent(Vector3 p,bool port) {
        float dx=port?(p.x+14)*.16f:(p.x+3)*.122f;
        float dz=port?(p.z-72)*.094f:(p.z+43)*.097f;
        float dy=port?p.y*.19f:(p.y-10)*.12f;
        float r=dx*dx+dy*dy+dz*dz;
        if(r>=1)return p;
        float dent=(1-r)*(1-r)*(port?4.3f:5.8f);
        float crimp=(1-r)*Sin(p.z*2.6f+p.x*1.91f+p.y*.5f)*.71f;
        if(port)p.x+=dent+crimp; else p.y-=dent+crimp;
        p.z+=crimp*.61f;
        return p;
    }
    static Mesh Deformed(Mesh source,Vector3[] points,string name) {
        var m=Object.Instantiate(source);m.name=name;
        m.vertices=points;m.RecalculateNormals();m.RecalculateBounds();
        m.UploadMeshData(true);return m;
    }
    IEnumerable<int> Cut(MeshFilter filter,MeshRenderer renderer,Mesh source) {
        var tr=hull.worldToLocalMatrix*filter.transform.localToWorldMatrix;
        var inv=tr.inverse;
        var p=source.vertices;var n=source.normals;var col=source.colors;var tex=source.uv;
        int count=p.Length;
        var v=new V[count];var fore=new float[count];var side=new float[count];
        var d1=new Vector3[count];var d2=new Vector3[count];
        bool changed1=false,changed2=false;
        for(int i=0;i<count;i++){
            if((i&2047)==0)yield return i;
            var a=tr.MultiplyPoint3x4(p[i]);
            var b=Dent(a,false);var c=Dent(b,true);
            d1[i]=inv.MultiplyPoint3x4(b);d2[i]=inv.MultiplyPoint3x4(c);
            changed1|=a!=b;changed2|=b!=c;
            fore[i]=c.z-Crack(c.x,c.y);side[i]=PlateField(c);
            v[i]=new V(c,n.Length==count?tr.MultiplyVector(n[i]).normalized:Vector3.up,
                tex.Length==count?tex[i]:Vector2.zero,col.Length==count?col[i]:Color.white);
        }
        var aft=changed1?Deformed(source,d1,"After deck strike"):source;
        if(changed1)yield return count;
        var both=changed2?Deformed(source,d2,"Port side breach"):aft;
        skins.Add(new Skin{filter=filter,renderer=renderer,whole=source,aft=aft,both=both,visible=renderer.enabled});
        var mats=renderer.sharedMaterials;
        for(int sub=0;sub<source.subMeshCount&&sub<mats.Length;sub++){
            int[] ix=source.GetTriangles(sub);
            var main=new Batch(count);var bow=new Batch(count);var flap=new Batch(count);
            for(int i=0;i<ix.Length;i+=3) {
                if(i%9216==0)yield return i;
                int a=ix[i],b=ix[i+1],c=ix[i+2];
                if(side[a]>=0||side[b]>=0||side[c]>=0) {
                    flap.Clip(v,ix,i,side,true);
                    main.Clip(v,ix,i,side,false);
                }else{
                    if(fore[a]>=0||fore[b]>=0||fore[c]>=0)bow.Clip(v,ix,i,fore,true);
                    if(fore[a]<0||fore[b]<0||fore[c]<0)main.Clip(v,ix,i,fore,false);
                }
            }
            main.Build(pieces[0],source.name,mats[sub]);
            yield return count;
            bow.Build(pieces[1],source.name,mats[sub]);
            flap.Build(pieces[2],source.name,mats[sub]);
        }
    }

    static readonly Color shadow=new Color(.012f,.015f,.018f);
    static readonly Color rib=new Color(.117f,.099f,.086f);
    static readonly Color steel=new Color(.19f,.174f,.159f);
    static readonly Color soot=new Color(.048f,.04f,.035f);
    static Vector3 Section(float x,float y,float recess) {
        return new Vector3(x,y,Crack(x,y)+recess);
    }
    void BuildInterior(){
        // Deck beams, twisted skin and recessed bulkheads. Profile follows
        // the -56 m station of the original starboard/port loft.
        var contour=new List<Vector2>();
        float[] X={0,6,11,14,16,16.4f,16.24f,15.9f,15.4f,14.5f,13.2f,11.4f,8.9f,4,0};
        float[] Y={5.94f,5.94f,5.94f,5.94f,5.94f,5.5f,2.5f,0,-2.5f,-5,-7.5f,-9.6f,-10.2f,-10.32f,-10.4f};
        for(int j=0;j<X.Length;j++)contour.Add(new Vector2(X[j],Y[j]));
        for(int j=X.Length-2;j>0;j--)contour.Add(new Vector2(-X[j],Y[j]));
        for(int half=0;half<2;half++){
            float sign=half==1?1:-1;
            var b=new Batch();
            var center=new Vector3(0,-2,56+sign*5.4f);
            for(int i=0;i<contour.Count;i++){
                Vector2 a=contour[i],q=contour[(i+1)%contour.Count];
                Vector3 u=Section(a.x,a.y,0),v=Section(q.x,q.y,0);
                Vector3 h=Vector3.Lerp(u,center,.094f)+Vector3.forward*(sign*2.4f);
                Vector3 k=Vector3.Lerp(v,center,.094f)+Vector3.forward*(sign*2.4f);
                b.Face(h,k,center,shadow);
                b.Face(u,v,h,soot);b.Face(v,k,h,soot);
                b.Beam(u,v,.16f,steel);
                b.Beam(h,k,.17f,rib);
                var tip=Vector3.Lerp(u,v,.52f)+new Vector3(.45f*Sin(i*2),.53f*Cos(i*8),-sign*(.35f+1.35f*Abs(Sin(i*21))));
                b.Face(u,v,tip,i%3==0?rib:soot);
                if(i%2==0)b.Beam(h,tip,.082f,steel);
            }
            for(int i=-5;i<=5;i++) {
                float x=i*2.67f,low=Abs(i)>4?-6.4f:-9.26f;
                Vector3 a=Section(x,low,sign*.9f),z=Section(x,5.64f,sign*1.2f);
                b.Beam(a,Vector3.Lerp(a,z,.32f+.2f*Sin(i*2)),.116f,rib);
                b.Beam(z,Vector3.Lerp(a,z,.77f+.15f*Cos(i*3)),.117f,rib);
                if(i%3==0)b.Beam(a,z,.09f,soot);
            }
            for(int i=0;i<5;i++) {
                float y=i*2.8f-7.1f,wide=i==0?12.9f:15.25f;
                for(int j=-6;j<6;j++) {
                    if((i*2+j+6)%7==0)continue;
                    Vector3 a=Section(j*wide/6,y,sign*1.26f);
                    Vector3 z=Section((j+1)*wide/6,y+.23f*Sin(i+j),sign*1.26f);
                    b.Beam(a,z,.17f,rib);
                    if((j+i)%3==1)b.Beam(a,z+Vector3.up*2.48f,.093f,steel);
                }
            }
            // A black backing and exposed transverse frames behind the
            // peeled lower starboard shell, entirely inside the main hull.
            if(half==0){
                var mid=new Vector3(9,-3,-22);
                for(int j=0;j<24;j++){
                    float a=2*PI*j/24,t=2*PI*(j+1)/24;
                    Vector3 u=new Vector3(13,-3+6*Sin(a),-22+20*Cos(a));
                    Vector3 w=new Vector3(13,-3+6*Sin(t),-22+20*Cos(t));
                    b.Face(mid,u,w,shadow);b.Beam(u,w,.22f,soot);
                }
                for(int j=-5;j<=5;j++){
                    Vector3 p=new Vector3(15.6f,-9.32f,-22+j*3);
                    b.Beam(p,p+new Vector3(2.55f,10.26f,Sin(j)),.17f,rib);
                    b.Beam(p,p+new Vector3(-8,-.12f,0),.16f,soot);
                }
            }
            b.Build(pieces[half],"Torn frames",inside);
        }
        var rng=new System.Random(19450407);
        for(int i=0;i<19;i++){
            float x=1.1f+2.26f*(float)rng.NextDouble(),y=.54f+1.03f*(float)rng.NextDouble();
            var b=new Batch();
            Vector3 a=new Vector3(-x,-y,0),c=new Vector3(x,-y*.72f,.12f),d=new Vector3(x*.54f,y,0),e=new Vector3(-x*.82f,y*.51f,.38f);
            b.Face(a,c,e,rib);b.Face(c,d,e,i%2==0?soot:steel);
            b.Beam(a,c,.105f,steel);b.Beam(a,e,.082f,soot);
            var t=Child(broken.transform,"Hull plate");
            b.Build(t,"Buckled steel",inside);
            spray.Add(new Plate{
                t=t,start=new Vector3(10+6*Sin(i*8),-4+5*Sin(i*6),i%3==0?-22:56+4*Cos(i)),
                speed=new Vector3(19*Cos(i*2.4f),10+14*(float)rng.NextDouble(),16*Sin(i*2.4f)),
                spin=91+142*(float)rng.NextDouble(),axis=new Vector3(Sin(i),.6f,Cos(i*5)).normalized,delay=(float)rng.NextDouble()*.37f
            });
        }
    }
    void Select(int phase){
        if(state==phase)return;
        state=phase;
        foreach(var s in skins)s.Select(phase);
        broken.SetActive(phase==3 && skins.Count!=0);
    }
    public void Reset(){ Select(0); }
    void Move(int i,Vector3 pivot,Vector3 shift,Quaternion rot) {
        // Mesh positions are in the ship's local frame. Apply rotation
        // about each fragment's own centre before translating in metres.
        Transform t=pieces[i];
        t.SetPositionAndRotation(hull.TransformPoint(pivot)+shift-rot*pivot,rot);
    }
    public void Update(float clock) {
        if(!Ready&&clock>=19)Advance(double.PositiveInfinity);
        int phase=clock<19?0:clock<27?1:clock<224?2:3;
        Select(phase);
        if(phase!=3 || skins.Count==0)return;
        float age=clock-224;
        float peel=1-Exp(-2.15f*age),spring=1-Exp(-1.08f*age);
        Vector3 flat=hull.forward;flat.y=0;
        Quaternion heading=Quaternion.LookRotation(flat.normalized,Vector3.up);
        // Sink the fragments separately while the parent follows the
        // scripted heel and immersion. No accumulated velocities on seeks.
        float fall=Max(0,age-2.52f);
        float lift=(-hull.position.y-5.25f)*spring-4.7f*fall*fall;
        var aft=Quaternion.Slerp(hull.rotation,heading*Quaternion.Euler(-4,-5,181),spring);
        var fore=Quaternion.Slerp(hull.rotation,heading*Quaternion.Euler(8,21,22),spring);
        Move(0,new Vector3(0,0,-34),heading*new Vector3(-4*spring,lift+1.45f*Sin(age*2.1f),-8*peel),aft);
        Move(1,new Vector3(0,0,88),heading*new Vector3(14*spring,lift+9.4f*spring+1.6f*Sin(age*2.58f),17*peel),fore);
        Move(2,new Vector3(15,-5,-22),heading*new Vector3(17*peel+5*age,10*age-3.36f*age*age,3*age),
            hull.rotation*Quaternion.Euler(32*age,22*age,81*age));
        foreach(var p in spray){
            float t=age-p.delay;
            bool show=t>=0 && t<5.6f;
            if(p.t.gameObject.activeSelf!=show)p.t.gameObject.SetActive(show);
            if(!show)continue;
            var origin=new Vector3(hull.position.x,-7.1f,hull.position.z)+heading*Quaternion.Euler(4,0,111)*p.start;
            p.t.SetPositionAndRotation(origin+heading*p.speed*t-Vector3.up*(4.905f*t*t),
                heading*Quaternion.AngleAxis(p.spin*t,p.axis));
        }
    }
}
