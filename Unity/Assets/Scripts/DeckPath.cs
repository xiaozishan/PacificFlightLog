using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;

// Ship-local walking areas, baked from the shipped vessel meshes by
// work/DeckPath.py. Bounds account for the beam of a walking person. Do
// not add vessel velocity, roll or swell here: the deck is the parent.
public static class DeckPath {
    const int Hulls=36;
    const float Margin=3; // 15 mm inside the edge of the body-clearance field
    static Map[] charts;

    sealed class Map {
        public int width,depth;
        public float ox,oz,yaw,metres;
        public Vector3 spawn;
        public byte[] heights,clearance;
        int Node(Vector2 p,out float u,out float v){
            int i=FloorToInt(p.x),j=FloorToInt(p.y);
            u=p.x-i;v=p.y-j;
            return i<0||j<0||i>=width-1||j>=depth-1?-1:j*width+i;
        }
        int Gap(int i)=>unchecked((sbyte)clearance[i]);
        int Height(int i)=>heights[i*2]|(heights[i*2+1]<<8);
        float Field(Vector2 p){
            int i=Node(p,out float u,out float v);
            if(i<0)return -127;
            int k=i+width;
            return Lerp(Lerp(Gap(i),Gap(i+1),u),Lerp(Gap(k),Gap(k+1),u),v);
        }
        Vector3 Surface(Vector2 p){
            int i=Node(p,out float u,out float v);
            if(i<0)return spawn;
            int k=i+width;
            float h=Lerp(Lerp(Height(i),Height(i+1),u),Lerp(Height(k),Height(k+1),u),v);
            return new Vector3(ox+p.x*metres,h*.001f,oz+p.y*metres);
        }
        Vector2 Nearest(Vector2 p){
            // Recovery for a station transfer or a stale position. Ordinary
            // movement stays inside the contour and never invokes this scan.
            float best=float.PositiveInfinity;
            Vector2 answer=new Vector2((spawn.x-ox)/metres,(spawn.z-oz)/metres);
            for(int j=1;j<depth-1;j++){
                float z=j-p.y;
                if(z*z>best)continue;
                for(int i=1;i<width-1;i++){
                    if(Gap(j*width+i)<Margin+1)continue;
                    float x=i-p.x,d=x*x+z*z;
                    if(d<best){best=d;answer=new Vector2(i,j);}
                }
            }
            return answer;
        }
        Vector2 Stop(Vector2 p,Vector2 d){
            float lo=0,hi=1;
            for(int k=0;k<8;k++){
                float mid=(lo+hi)*.5f;
                if(Field(p+d*mid)>=Margin+.012f)lo=mid;else hi=mid;
            }
            return p+d*lo;
        }
        Vector2 Traverse(Vector2 p,Vector2 d){
            Vector2 goal=p+d;
            if(Field(goal)>=Margin+.012f)return goal;
            Vector2 at=Stop(p,d);
            // Slide the unspent displacement along the contour tangent. Using
            // the distance field avoids alternating X/Z snags on a curved bow.
            Vector2 n=new Vector2(
                Field(at+Vector2.right*.54f)-Field(at-Vector2.right*.54f),
                Field(at+Vector2.up*.54f)-Field(at-Vector2.up*.54f)).normalized;
            Vector2 tail=goal-at;
            Vector2 slide=tail-n*Min(0,Vector2.Dot(tail,n));
            float budget=tail.sqrMagnitude;
            if(budget<1e-10f||slide.sqrMagnitude<budget*.0001f)return at;
            Vector2 q=at+slide;
            if(Field(q)>=Margin+.012f)return q;
            // A shallow inward correction follows the curved boundary without
            // altering the player's speed. At an inside corner come to rest.
            for(int k=1;k<=3;k++){
                Vector2 candidate=Vector2.ClampMagnitude(slide+n*(slide.magnitude*.13f*k),Sqrt(budget));
                if(Vector2.Dot(candidate,tail)<=0)break;
                if(Field(at+candidate)>=Margin+.012f)return at+candidate;
            }
            return Stop(at,slide);
        }
        public Vector3 Walk(Vector3 from,Vector3 delta){
            if(!(from.sqrMagnitude<1e12f))return spawn;
            Vector2 p=new Vector2((from.x-ox)/metres,(from.z-oz)/metres);
            if(Field(p)<Margin)p=Nearest(p);
            Vector2 d=new Vector2(delta.x/metres,delta.z/metres);
            if(!(d.sqrMagnitude<1e14f))return Surface(p);
            d=Vector2.ClampMagnitude(d,width+depth);
            Vector2 start=p;float budget=d.magnitude;
            int steps=Max(1,CeilToInt(budget/.42f));d/=steps;
            for(int k=0;k<steps;k++){
                Vector2 q=Traverse(p,d);
                if((q-p).sqrMagnitude<1e-12f)break;
                p=q;
            }
            // Suppress accumulated float error on a long multi-step update.
            if((p-start).sqrMagnitude>budget*budget){
                Vector2 trim=start+Vector2.ClampMagnitude(p-start,budget);
                if(Field(trim)>=Margin)p=trim;
            }
            return Surface(p);
        }
    }

    static Map Get(int hull){
        if(hull<0||hull>=Hulls)return null;
        if(charts!=null)return charts[hull];
        var maps=new Map[Hulls];
        using(var stream=Cargo.Open(Path.Combine(Application.streamingAssetsPath,"DeckPath.bin")))
        using(var data=new DeflateStream(stream,CompressionMode.Decompress))
        using(var r=new BinaryReader(data)){
            if(r.ReadUInt32()!=0x31575044||r.ReadInt32()!=Hulls)throw new InvalidDataException("DeckPath header");
            float metres=r.ReadSingle();
            if(!(metres>.01f&&metres<=.5f))throw new InvalidDataException("DeckPath spacing");
            for(int j=0;j<Hulls;j++){
                int w=r.ReadUInt16(),d=r.ReadUInt16();
                if(w==0&&d<j){maps[j]=maps[d];continue;}
                if(w<3||w>1024||d<3||d>4096)throw new InvalidDataException("DeckPath extent");
                var map=new Map{metres=metres,width=w,depth=d,ox=r.ReadSingle(),oz=r.ReadSingle(),
                    spawn=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),yaw=r.ReadSingle(),
                    heights=r.ReadBytes(w*d*2),clearance=r.ReadBytes(w*d)};
                if(map.clearance.Length!=w*d)throw new EndOfStreamException("DeckPath field");
                maps[j]=map;
            }
        }
        charts=maps;
        return maps[hull];
    }
    public static Vector3 Start(int hull)=>Get(hull)?.spawn??Vector3.zero;
    public static float Yaw(int hull)=>Get(hull)?.yaw??0;
    public static Vector3 Move(int hull,Vector3 from,Vector3 localDelta)=>Get(hull)?.Walk(from,localDelta)??from;
}

