using UnityEngine;
using UnityEngine.Rendering;

// Local metres, time supplied by the shot clock. The mesh has no mutable simulation state.
public sealed class Vortex {
    public GameObject obj;
    readonly Material cloud, spray;
    readonly MeshRenderer shell, drops;
    static readonly int State = Shader.PropertyToID("_Twister");
    static MeshRenderer Make(GameObject go, Mesh m, Material mat) {
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = mat;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return r;
    }
    public Vortex() {
        obj = new GameObject("Waterspout");
        cloud = new Material(Resources.Load<Shader>("Shaders/Vortex"));
        spray = new Material(cloud);
        spray.SetInt("_Face", (int)CullMode.Off);
        spray.SetInt("_Compare", (int)CompareFunction.LessEqual);
        spray.renderQueue = 2982;
        // The exit face is rasterised even for shots passing through the box.
        var box = new Mesh { name = "Funnel bounds" };
        var p = new Vector3[8];
        for(int i=0;i<8;i++) p[i]=new Vector3((i&1)==0?-1080:1080,(i&2)==0?-5:1590,(i&4)==0?-1080:1080);
        box.vertices=p;
        box.SetUVs(0,new Vector4[8]);
        box.triangles=new int[]{0,2,3,0,3,1, 4,5,7,4,7,6, 0,4,6,0,6,2, 1,3,7,1,7,5, 0,1,5,0,5,4, 2,6,7,2,7,3};
        box.RecalculateBounds();
        box.UploadMeshData(true);
        shell=Make(obj,box,cloud);
        var child=new GameObject("Whipped spray and airborne fragments");
        child.transform.SetParent(obj.transform,false);
        const int count=12200;
        var m=new Mesh {name="GPU vortex particles"};
        var particles=new Vector3[count*4];
        var uv=new System.Collections.Generic.List<Vector4>(count*4);
        var idx=new int[count*6];
        var random=new System.Random(730761);
        for(int i=0;i<count;i++){
            int v=i*4,j=i*6;
            var seed=new Vector3((float)random.NextDouble(),(float)random.NextDouble(),(float)random.NextDouble());
            float start=(float)random.NextDouble(), kind=i<8100?1:i<11050?2:3;
            for(int k=0;k<4;k++){
                particles[v+k]=seed;
                uv.Add(new Vector4(k==0||k==3?-1:1,k<2?-1:1,start,kind));
            }
            idx[j]=v;idx[j+1]=v+1;idx[j+2]=v+2;idx[j+3]=v;idx[j+4]=v+2;idx[j+5]=v+3;
        }
        m.vertices=particles;
        m.SetUVs(0,uv);
        m.triangles=idx;
        m.bounds=new Bounds(new Vector3(0,635,0),new Vector3(2110,1600,2110));
        m.UploadMeshData(true);
        drops=Make(child,m,spray);
        Pose(0,0);
    }
    public void Pose(float seconds,float power){
        power=Mathf.Clamp01(power);
        var p=obj.transform.position;
        Shader.SetGlobalVector("_CoreStorm",new Vector4(p.x,p.z,power,seconds));
        shell.enabled=drops.enabled=power>.001f;
        if(!shell.enabled)return;
        float phase=Mathf.Repeat(seconds-17.4f,6.71f);
        float flicker=Mathf.Exp(-phase*14f)+.7f*Mathf.Exp(-Mathf.Abs(phase-.155f)*34f);
        Vector4 state=new Vector4(seconds,power,flicker*power,0);
        cloud.SetVector(State,state);
        spray.SetVector(State,state);
    }
}
