using System;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Adult anatomical tree, SI units. The human faces +Z and stands on Y=0.
// Positions are in bind-pose space. The visible skin uses the motion-bearing
// joints; fused and very small bones move in the local frame of their parent.
public sealed class Deckhand
{
    public GameObject obj;
    public Transform[] bones { get; private set; }
    public int style { get; private set; }
    const int Count = 206;
    static readonly Mesh[,] bank = new Mesh[4,2];
    static Material[] cloth;
    static readonly string[] role = {"Deck director","Plane handler","Naval rating","Naval aviator"};
    readonly Vector3[] rest = new Vector3[Count];
    readonly int[,] arm = new int[2,4], leg = new int[2,4], hand = new int[2,5];
    readonly int[,,] fingers = new int[2,5,3];
    readonly int[,] bridge=new int[2,4];
    int count, sacrum, neck, occiput, waist, thorax, lowerJaw;
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Color C(int h) => new Color(((h >> 16)&255)/255f,((h >> 8)&255)/255f,(h&255)/255f).linear;
    int Add(string name,int parent,float x,float y,float z) {
        int n=count++; rest[n]=V(x,y,z);
        Transform t=bones[n]=new GameObject(name).transform;
        t.SetParent(parent<0?obj.transform:bones[parent],false);
        t.localPosition=parent<0?rest[n]:rest[n]-rest[parent];
        return n;
    }
    void Skeleton() {
        bones=new Transform[Count];
        int p=sacrum=Add("Sacrum",-1,0,.921f,-.038f);
        Add("Coccyx",sacrum,0,.855f,-.07f);
        for(int i=5;i>=1;--i){
            p=Add("Lumbar_L"+i,p,0,.958f+(5-i)*.035f,-.025f+(i==3?.014f:0));
            if(i==3)waist=p;
        }
        int[] T=new int[13],N=new int[8];
        for(int i=12;i>=1;--i){
            float a=(12-i)/11f;
            T[i]=p=Add("Thoracic_T"+i,p,0,1.132f+a*.283f,-.045f-.043f*Mathf.Sin(a*3.14159f));
        }
        thorax=T[7];
        for(int i=7;i>=1;--i){
            float a=(7-i)/6f;
            N[i]=p=Add("Cervical_C"+i,p,0,1.434f+a*.113f,-.037f+.042f*a);
        }
        neck=N[5];int breast=Add("Sternum",T[2],0,1.377f,.102f);
        Add("Hyoid",N[3],0,1.49f,.062f);
        occiput=Add("Occipital",N[1],0,1.541f,-.012f);
        int skull=Add("Frontal",occiput,0,1.659f,.065f);
        int wedge=Add("Sphenoid",occiput,0,1.601f,.034f);
        Add("Ethmoid",wedge,0,1.606f,.078f);
        Add("Vomer",wedge,0,1.565f,.08f);
        lowerJaw=Add("Mandible",occiput,0,1.574f,.028f);
        for(int i=0;i<2;++i){
            float s=i==0?-1:1;
            string k=i==0?".L":".R";
            for(int j=1;j<=12;++j)Add("Rib_"+j+k,T[j],s*.028f,rest[T[j]].y,rest[T[j]].z+.006f);
            Add("Parietal"+k,occiput,s*.046f,1.663f,-.023f);
            int ear=Add("Temporal"+k,occiput,s*.061f,1.589f,.014f);
            int mal=Add("Malleus"+k,ear,s*.0614f,1.593f,.0148f);
            int inc=Add("Incus"+k,mal,s*.0582f,1.594f,.015f);
            Add("Stapes"+k,inc,s*.0557f,1.592f,.016f);
            int jaw=Add("Maxilla"+k,skull,s*.029f,1.564f,.085f);
            Add("Nasal"+k,skull,s*.007f,1.596f,.105f);
            Add("Zygomatic"+k,skull,s*.057f,1.589f,.077f);
            Add("Lacrimal"+k,skull,s*.014f,1.608f,.088f);
            Add("Palatine"+k,jaw,s*.016f,1.56f,.054f);
            Add("Inferior_nasal_concha"+k,jaw,s*.013f,1.578f,.078f);
            int clav=arm[i,0]=Add("Clavicle"+k,breast,s*.024f,1.383f,.069f);
            int scap=bridge[i,0]=Add("Scapula"+k,clav,s*.156f,1.388f,-.054f);
            int upper=arm[i,1]=Add("Humerus"+k,clav,s*.186f,1.378f,.001f);
            int elbow=arm[i,2]=Add("Ulna"+k,upper,s*.246f,1.096f,-.018f);
            int radius=bridge[i,1]=Add("Radius"+k,elbow,s*.246f,1.098f,.006f);
            int wrist=arm[i,3]=Add("Scaphoid"+k,elbow,s*.251f,.848f,.062f);
            int lunate=Add("Lunate"+k,wrist,s*.25f,.846f,.046f);
            int tri=Add("Triquetrum"+k,lunate,s*.25f,.842f,.028f);
            Add("Pisiform"+k,tri,s*.234f,.836f,.024f);
            int trapez=Add("Trapezium"+k,wrist,s*.242f,.83f,.076f);
            int trap2=Add("Trapezoid"+k,wrist,s*.253f,.827f,.06f);
            int cap=Add("Capitate"+k,lunate,s*.251f,.826f,.042f);
            int ham=Add("Hamate"+k,tri,s*.251f,.826f,.02f);
            for(int j=0;j<5;j++){
                float z=.086f-j*.019f;
                int a=hand[i,j]=Add("Metacarpal_"+(j+1)+k,j==0?trapez:j==1?trap2:j==2?cap:ham,s*(j==0?.241f:.251f),.817f,z);
                int ph=fingers[i,j,0]=Add("Finger_"+(j+1)+"_proximal"+k,a,s*(j==0?.224f:.248f),j==0?.789f:.754f,z+.013f);
                if(j>0)ph=fingers[i,j,1]=Add("Finger_"+(j+1)+"_middle"+k,ph,s*.245f,.719f+(j==4?.01f:0),z+.016f);
                fingers[i,j,2]=Add("Finger_"+(j+1)+"_distal"+k,ph,s*(j==0?.203f:.239f),j==0?.757f:.697f+(j==4?.017f:0),z+.019f);
            }
            int hip=bridge[i,2]=leg[i,0]=Add("Os_coxae"+k,sacrum,s*.085f,.94f,-.009f);
            int thigh=leg[i,1]=Add("Femur"+k,sacrum,s*.096f,.876f,0);
            int tibia=leg[i,2]=Add("Tibia"+k,thigh,s*.113f,.475f,.012f);
            bridge[i,3]=Add("Patella"+k,tibia,s*.113f,.489f,.061f);
            Add("Fibula"+k,tibia,s*.139f,.457f,.003f);
            int ankle=leg[i,3]=Add("Talus"+k,tibia,s*.136f,.089f,0);
            int heel=Add("Calcaneus"+k,ankle,s*.135f,.056f,-.027f);
            int nav=Add("Navicular"+k,ankle,s*.124f,.069f,.031f);
            int cub=Add("Cuboid"+k,heel,s*.169f,.056f,.039f);
            int med=Add("Medial_cuneiform"+k,nav,s*.116f,.058f,.057f);
            int mid=Add("Intermediate_cuneiform"+k,nav,s*.133f,.056f,.062f);
            int lat=Add("Lateral_cuneiform"+k,nav,s*.148f,.054f,.061f);
            for(int j=0;j<5;++j){
                float x=s*(.111f+.018f*j),z=.145f-.006f*j;
                int a=Add("Metatarsal_"+(j+1)+k,j==0?med:j==1?mid:j==2?lat:cub,x,.051f,.074f);
                a=Add("Toe_"+(j+1)+"_proximal"+k,a,x,.036f,z);
                if(j>0)a=Add("Toe_"+(j+1)+"_middle"+k,a,x,.035f,z+.022f);
                Add("Toe_"+(j+1)+"_distal"+k,a,x,.033f,z+.031f);
            }
        }
        if(count!=Count)throw new InvalidOperationException("Anatomical rig size: "+count);
    }
    sealed class Tailor {
        public readonly bool small;
        public Deckhand harness;
        readonly List<Vector3> p=new List<Vector3>(), n=new List<Vector3>();
        readonly List<Color> c=new List<Color>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<BoneWeight> wt=new List<BoneWeight>();
        readonly List<int>[] tri;
        public Tailor(bool small){
            this.small=small;tri=new List<int>[small?1:4];
            for(int i=0;i<tri.Length;i++)tri[i]=new List<int>();
        }
        void Patch(int rows,int sides,int material,int col,Func<int,float,Vector3> position,Func<int,int> bone,Func<int,float> mix=null,Func<int,BoneWeight> skinWeights=null,Func<int,float,float> dye=null,Func<BoneWeight> perVertex=null){
            var list=tri[small?0:material];
            int start=p.Count;
            Color baseColor=C(col);
            for(int i=0;i<=rows;i++){
                int b=bone(i); float share=mix==null||i==0?0:mix(i);
                var weight=new BoneWeight{boneIndex0=b,weight0=1-share,boneIndex1=i>0?bone(i-1):b,weight1=share};
                if(skinWeights!=null)weight=skinWeights(i);
                for(int j=0;j<sides;j++){
                    float a=j*Mathf.PI*2/sides;
                    Vector3 pos=position(i,a);
                    if(harness!=null){
                        // Webbing rides with the underlying clavicle or waist
                        // rather than cutting across an elevated shoulder.
                        int support=harness.arm[pos.x<0?0:1,0];
                        float lift=EaseAt(Abs(pos.x),.045f,.135f)*EaseAt(pos.y,1.29f,1.447f);
                        if(pos.y>1.24f)weight=Pair(harness.thorax,support,lift);
                        else weight=Pair(harness.waist,harness.thorax,EaseAt(pos.y,1.054f,1.203f));
                    }
                    p.Add(pos);wt.Add(perVertex==null?weight:perVertex());n.Add(Vector3.zero);
                    float gain=(small?1:1+.024f*Mathf.Cos(a*7+i*2.6f))*(.86f+.14f*Mathf.Min(1f,(i+1)*.56f));
                    if(dye!=null)gain*=dye(i,a);
                    c.Add(new Color(baseColor.r*gain,baseColor.g*gain,baseColor.b*gain,1));
                    uv.Add(new Vector2((pos.x+pos.z*.64f)*14,pos.y*14));
                    if(i==0)continue;
                    int lo=start+(i-1)*sides,aa=lo+j,bb=lo+(j+1)%sides;
                    list.Add(aa);list.Add(bb);list.Add(aa+sides);
                    list.Add(bb);list.Add(bb+sides);list.Add(aa+sides);
                }
            }
        }
        public void Ball(int b,int mat,int col,Vector3 center,float x,float y,float z,int res=10){
            int d=small?6:res,m=small?4:Mathf.Max(5,res/2);
            Patch(m,d,mat,col,(i,a)=>{
                float beta=Mathf.PI*(i/(float)m-.5f),r=Mathf.Cos(beta);
                return center+V(x*r*Mathf.Sin(a),y*Mathf.Sin(beta),z*r*Mathf.Cos(a));
            },i=>b);
        }
        public void Cord(int b,int mat,int col,Vector3 a,Vector3 z,float r,float end=-1,int sides=7){
            Quaternion q=Quaternion.FromToRotation(Vector3.up,z-a);
            float h=Vector3.Distance(a,z);
            if(end<0)end=r;
            Patch(3,small?5:sides,mat,col,(i,t)=>{
                float s=i==0||i==3?.0001f:i==1?r:end;
                return a+q*V(Mathf.Sin(t)*s,i<2?0:h,Mathf.Cos(t)*s);
            },i=>b);
        }
        // A closed webbing section follows the measured points on a garment.
        // The long flat faces and rounded selvedge stay visible at grazing angles.
        public void Strap(int b,int m,int color,float width,float height,Vector3 normal,params Vector3[] line){
            if(small)return;
            Patch(line.Length-1,10,m,color,(i,t)=>{
                var axis=(line[Mathf.Min(i+1,line.Length-1)]-line[Mathf.Max(0,i-1)]).normalized;
                Vector3 tangent=Vector3.Cross(axis,normal).normalized;
                Vector3 face=Vector3.Cross(tangent,axis);
                float x=Mathf.Sin(t),z=Mathf.Cos(t);
                return line[i]+tangent*(Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.42f)*width*.5f)
                    +face*(Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),.55f)*height*.5f);
            },i=>b);
        }
        public void Line(int b,int m,int color,float radius,params Vector3[] pts){
            for(int i=1;i<pts.Length;i++)Cord(b,m,color,pts[i-1],pts[i],radius,-1,5);
        }
        static float Smooth(float v){v=Mathf.Clamp01(v);return v*v*(3-2*v);}
        // Quadratic easing at the two ends keeps long seams continuous and
        // distributes flexion over several rings on both sides of the joint.
        public void Loft(int mat,int col,int sides,params (int b,float y,float x,float z,float w,float depth)[] rows){
            if(small){
                Patch(rows.Length-1,7,mat,col,(i,a)=>{
                    var t=rows[i];return V(t.x+t.w*Mathf.Sin(a),t.y,t.z+t.depth*Mathf.Cos(a));
                },i=>rows[i].b,i=>rows[i-1].b!=rows[i].b?.36f:0f);
                return;
            }
            int len=rows.Length-1;
            bool cloth=mat==1 && rows[0].y<1.38f;
            bool trouser=cloth&&rows[0].y<.22f;
            bool sleeve=cloth&&Mathf.Abs(rows[0].x)>.2f;
            int steps=cloth?4:2;
            int n=len*steps;
            float L(float a,float b,float u){return a+(b-a)*u;}
            var center=new Vector3[n+1];var size=new Vector2[n+1];var weights=new BoneWeight[n+1];
            for(int i=0;i<=n;i++){
                int lo=Mathf.Min(len-1,i/steps);
                float u=i/(float)steps-lo;
                var a=rows[lo];var b=rows[lo+1];
                center[i]=V(L(a.x,b.x,u),L(a.y,b.y,u),L(a.z,b.z,u));
                float s=Smooth(u)*.42f+u*.58f;
                size[i]=new Vector2(L(a.w,b.w,s),L(a.depth,b.depth,s));
                weights[i]=new BoneWeight{boneIndex0=a.b,weight0=1};
                for(int j=1;j<=len;j++){
                    if(rows[j-1].b==rows[j].b)continue;
                    float seam=(rows[j-1].y+rows[j].y)*.5f;
                    float span=trouser?.066f:sleeve?.053f:cloth?.027f:.018f;
                    float blend=Smooth((center[i].y-seam+span)/(span*2));
                    if(blend<=0 || center[i].y>rows[Mathf.Min(j+1,len)].y+span)continue;
                    weights[i]=new BoneWeight{boneIndex0=rows[j].b,boneIndex1=rows[j-1].b,weight0=blend,weight1=1-blend};
                }
            }
            float shade=1;
            Patch(n,Mathf.Max(sides,cloth?26:24),mat,col,(i,a)=>{
                var p=center[i];float y=p.y;
                float f=1, ripple=0;
                shade=1;
                if(cloth){
                    float side=p.x<0?-1:1;
                    float fold=trouser?Mathf.Max(1-Mathf.Abs(y-.472f)*7.5f,1-Mathf.Abs(y-.192f)*12):
                        sleeve?Mathf.Max(1-Mathf.Abs(y-1.106f)*7.7f,1-Mathf.Abs(y-.91f)*17):1-Mathf.Abs(y-1.047f)*8;
                    fold=Mathf.Clamp01(fold);
                    float h=y*(trouser?143:169)+2.3f*Mathf.Sin(a+side*y*6)+1.22f*Mathf.Sin(2*a-y*5);
                    float longFold=Mathf.Sin(5*a+3.6f*Mathf.Sin(y*5))+.5f*Mathf.Cos(9*a-7*y);
                    ripple=.0021f*fold*Mathf.Cos(h);
                    float drape=.023f*longFold+fold*(.032f*Mathf.Sin(h)-.011f*Mathf.Sin(2*h+.27f));
                    if(sleeve||trouser)drape+=.068f*fold;
                    f+=drape;
                    shade=.965f+.055f*longFold+fold*(.094f*Mathf.Sin(h)-.053f*Mathf.Cos(h));
                    if(sleeve)shade*=.91f+.09f*side*Mathf.Sin(a);
                    if(trouser)shade*=.918f+.082f*side*Mathf.Sin(a);
                }else if(mat==2){
                    f+=.011f*Mathf.Cos(a*5+y*43)+.009f*Mathf.Sin(8*a-y*11);
                    shade=.96f+.031f*Mathf.Sin(8*a-y*11);
                }
                return p+V(size[i].x*f*Mathf.Sin(a),ripple,size[i].y*f*Mathf.Cos(a));
            },i=>0,null,i=>weights[i],(i,t)=>shade);
        }
        // Flexion uses a quadratic blend through an anatomical support bone.
        // Most sections outside the joint use just one or two influences.
        static BoneWeight Pair(int a,int b,float t){
            t=Clamp01(t);
            if(t>.5f){int j=a;a=b;b=j;t=1-t;}
            return new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t};
        }
        static BoneWeight Roll(int a,int b,int c,float u){
            if(u<=0)return Pair(a,a,0);if(u>=1)return Pair(c,c,0);
            if(u>.5f){u=1-u;int tmp=a;a=c;c=tmp;}
            float x=(1-u)*(1-u),y=u*(2-2*u);
            if(y>x){int tmp=a;a=b;b=tmp;float t=x;x=y;y=t;}
            return new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,weight0=x,weight1=y,weight2=u*u};
        }
        static float EaseAt(float x,float lo,float hi)=>Smooth((x-lo)/(hi-lo));
        static float Spot(float x,float c,float w){float t=(x-c)/w;return Exp(-t*t);}
        static float Hermite(float a,float b,float c,float d,float t){
            float u=c-b,m=(c-a)*.5f,n=(d-b)*.5f;
            if(u*m<=0)m=0;if(u*n<=0)n=0;
            return b+t*(m+t*(3*u-2*m-n+t*(m+n-2*u)));
        }
        // All sewn panels use the very same vertex indices on both sides
        // of a join. Neither sleeve, crotch nor finger roots have end caps.
        // Keep all four optional influences ordered for Unity's skinning.
        static void Rank(ref int a,ref float x,ref int b,ref float y){
            if(y<=x)return;
            int n=a;a=b;b=n;float f=x;x=y;y=f;
        }
        static BoneWeight Four(int a,float x,int b,float y,int h,float z,int d,float w){
            Rank(ref a,ref x,ref b,ref y);Rank(ref h,ref z,ref d,ref w);
            Rank(ref a,ref x,ref h,ref z);Rank(ref b,ref y,ref d,ref w);Rank(ref b,ref y,ref h,ref z);
            return new BoneWeight{boneIndex0=a,weight0=x,boneIndex1=b,weight1=y,
                boneIndex2=h,weight2=z,boneIndex3=d,weight3=w};
        }
        int Thread(Vector3 v,BoneWeight bw,Color color,float gain){
            int index=p.Count;
            p.Add(v);wt.Add(bw);n.Add(Vector3.zero);
            c.Add(new Color(color.r*gain,color.g*gain,color.b*gain,1));
            uv.Add(new Vector2((v.x+v.z*.64f)*14,v.y*14));
            return index;
        }
        void Triangle(int mat,int a,int b,int h){
            var list=tri[small?0:mat];
            list.Add(a);list.Add(b);list.Add(h);
        }
        void Join(int[] prev,int[] next,int mat=1,int skipFrom=-1,int skipTo=-1){
            for(int j=0;j<prev.Length;j++){
                if(j>=skipFrom&&j<skipTo)continue;
                int k=(j+1)%prev.Length;
                int v=prev[j],u=prev[k],a=next[j],b=next[k];
                if(v<0||u<0||a<0||b<0)continue;
                // Alternate the diagonals by length to avoid long skinny
                // triangles where the cloth turns into a curved armhole.
                if((p[u]-p[a]).sqrMagnitude<(p[v]-p[b]).sqrMagnitude){
                    Triangle(mat,v,u,a);Triangle(mat,u,b,a);
                }else{
                    Triangle(mat,v,u,b);Triangle(mat,b,a,v);
                }
            }
        }
        static Vector3 Spline(Vector3 a,Vector3 b,Vector3 v,Vector3 d,float t){
            float u=1-t;
            return a*(u*u*u)+b*(3*t*u*u)+v*(3*t*t*u)+d*(t*t*t);
        }
        int Corners=>small?2:8;
        // On an overhead reach the shirt is also pulled up at the axilla.
        static float SocketPull(float inner)=>.19f*Smooth(inner);
        static int Wrap(int j,int count)=>j<0?j+count:j>=count?j-count:j;
        static int[] Empty(int count){var a=new int[count];for(int i=0;i<count;i++)a[i]=-1;return a;}
        public void Shirt(Deckhand rig,int color){
            int q=Corners,m=6*q,d=4*q;
            var cloth=C(color);
            int pelvis=rig.sacrum,waist=rig.waist,chest=rig.thorax;
            // Horizontal rings beneath the armholes. The two side quarters
            // are left open above the chest, with a curved oval boundary.
            var left=Empty(d);var right=Empty(d);
            for(int k=0;k<2;k++){
                int clav=rig.arm[k,0],s=k==0?-1:1;
                var rim=k==0?left:right;
                for(int j=0;j<d;j++){
                    float a=j*(2*PI/d),u=Sin(a),f=Cos(a);
                    float x=.154f-.011f*u+.004f*(1-u*u);
                    float y=1.352f+.089f*u+.002f*f;
                    float z=-.004f+.088f*f-.004f*u;
                    float inward=Max(0,-u);
                    float gain=.963f-.21f*inward*inward+.017f*Sin(4*a);
                    var joint=Roll(rig.arm[k,1],rig.bridge[k,0],clav,1-SocketPull(inward));
                    rim[Wrap(s*j,d)]=Thread(V(s*x,y,z),joint,cloth,gain);
                }
            }
            int[] prev=null;
            // Below and above the side openings, place vertices on closed rings.
            int[] BodyRing(float y,float w,float h,float z){
                int[] result=new int[m];
                for(int j=0;j<m;j++){
                    float a=j*(PI*2/m),sx=Sin(a),f=Cos(a),u=Abs(sx);
                    float fold=Spot(y,1.035f,.065f),pleat=Sin(5*a+1.1f*y)+.48f*Sin(8*a+17*y)+.32f*Sin(13*a-3*y);
                    float fan=Sin(111*y+1.55f*sx+.47f*Sin(3*a-.74f));
                    float drape=.014f*pleat+.027f*fold*fan;
                    var v=V(sx*w*(1+drape),y+.0026f*fold*Sin(111*y+f),z+f*h*(1+drape));
                    var b=Pair(pelvis,waist,EaseAt(y,.965f,1.048f));
                    if(y>=1.048f)b=Pair(waist,chest,EaseAt(y,1.065f,1.232f));
                    if(y>=1.18f){
                        float lift=EaseAt(y,1.18f,1.317f)*EaseAt(Abs(v.x),.063f,.171f);
                        b=Pair(chest,rig.arm[sx<0?0:1,0],lift);
                    }
                    result[j]=Thread(v,b,cloth,.956f+.046f*pleat+.089f*fold*fan-.045f*u);
                }
                if(prev!=null)Join(prev,result);
                return result;
            }
            prev=BodyRing(.927f,.139f,.098f,0);
            prev=BodyRing(.976f,.152f,.112f,.001f);
            if(!small){
                prev=BodyRing(.993f,.157f,.117f,.004f);
                prev=BodyRing(1.005f,.159f,.119f,.006f);
                prev=BodyRing(1.017f,.16f,.121f,.007f);
            }
            prev=BodyRing(1.029f,.159f,.121f,.007f);
            if(!small){
                prev=BodyRing(1.043f,.155f,.118f,.006f);
                prev=BodyRing(1.057f,.151f,.115f,.005f);
                prev=BodyRing(1.073f,.15f,.113f,.005f);
            }
            prev=BodyRing(1.091f,.153f,.111f,.005f);
            if(!small)prev=BodyRing(1.127f,.161f,.114f,.004f);
            prev=BodyRing(1.173f,.169f,.116f,.003f);
            if(!small)prev=BodyRing(1.21f,.174f,.12f,.002f);

            // For the two cut-outs use the exact same ring addresses in
            // the front panel, back panel, shoulder yoke and sleeve head.
            for(int row=0;row<=q;row++){
                var loop=Empty(m);
                for(int k=0;k<2;k++){
                    int s=k==0?-1:1;
                    var rim=k==0?left:right;
                    loop[Wrap(s*q,m)]=rim[Wrap(s*(row-q/2),d)];
                    loop[Wrap(s*2*q,m)]=rim[Wrap(s*(2*q+q/2-row),d)];
                    if(row==0||row==q)for(int j=1;j<q;j++){
                        int r=row==0? -q/2-j:q/2+j;
                        loop[Wrap(s*(q+j),m)]=rim[Wrap(s*r,d)];
                    }
                }
                for(int panel=0;panel<2;panel++){
                    int offset=panel*3*q;
                    float f=panel==0?1:-1,t=row/(float)q;
                    for(int j=1-q;j<q;j++){
                        int index=Wrap(offset+j,m);
                        int edge=loop[Wrap(offset+(j<0?-q:q),m)];
                        var e=p[edge];int side=e.x<0?0:1;
                        float x=Abs(j/(float)q),outer=x*x;
                        float breadth=.928f+.072f*Sin(PI*t);
                        float z=f*(.119f+.007f*Sin(PI*t)-.018f*t*t)-.003f;
                        z=Lerp(z,e.z,.79f*outer+.21f*outer*outer);
                        float y=Lerp(Lerp(1.253f,1.411f,t),e.y,outer);
                        float width=Sin(.91f*x)/Sin(.91f);
                        float support=EaseAt(x,.22f,1)*breadth;
                        var bw=Pair(chest,rig.arm[side,0],support);
                        loop[index]=Thread(V(width*e.x,y,z),bw,cloth,.957f+.033f*Sin(14*x+t*3.6f));
                    }
                }
                Join(prev,loop);prev=loop;
            }
            // The trapezius slopes up from the sleeve attachments to the neck.
            int capRows=small?2:5;
            var shoulder=prev;
            for(int i=1;i<=capRows;i++){
                float t=i/(float)capRows;
                var loop=new int[m];
                for(int j=0;j<m;j++){
                    float a=j*PI*2/m,u=Sin(a),f=Cos(a);
                    var edge=p[shoulder[j]];
                    var collar=V(.064f*u,1.456f-.007f*f+.002f*Abs(u),.064f*f+.005f);
                    Vector3 v=Vector3.Lerp(edge,collar,t);
                    v.y+=.007f*Sin(t*PI)*(1-.5f*Abs(u));
                    float lift=EaseAt(Abs(edge.x),.04f,.149f)*(1-Smooth(t));
                    var bw=Pair(chest,rig.arm[edge.x<0?0:1,0],lift);
                    loop[j]=Thread(v,bw,cloth,.969f-.12f*t+.016f*Sin(7*a+2*t));
                }
                Join(prev,loop);prev=loop;
            }
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                Garment(color,s,false,rig.arm[i,3],rig.arm[i,2],rig.bridge[i,1],rig.arm[i,1],rig.bridge[i,0],rig.arm[i,0],chest,
                    i==0?left:right,
                    (.838f,.251f,.062f,.034f,.035f),(.851f,.25f,.061f,.039f,.039f),
                    (.874f,.25f,.053f,.044f,.044f),(.89f,.25f,.052f,.052f,.051f),
                    (.911f,.25f,.047f,.051f,.048f),(.96f,.249f,.031f,.054f,.053f),
                    (1.014f,.248f,.014f,.061f,.063f),(1.055f,.247f,-.003f,.058f,.061f),
                    (1.081f,.246f,-.013f,.059f,.058f),(1.096f,.246f,-.019f,.058f,.059f),
                    (1.116f,.244f,-.018f,.057f,.06f),(1.145f,.241f,-.015f,.06f,.063f),
                    (1.17f,.238f,-.011f,.062f,.068f));
            }
        }

        static BoneWeight SeatWeight(float width,float y,int high,int roll,int other,int pelvis,float z=0){
            // The centre strip of the crotch shares the two hip supports.
            // A raised leg can slide forward without pulling the other thigh.
            float front=EaseAt(z,.009f,.106f);
            float eased=EaseAt(y,.763f,.956f);
            float lift=Clamp01((y-.694f)/.271f);
            float t=Lerp(eased,Lerp(lift,Smooth(lift),.35f),front*.53f),u=1-t;
            float seam=(1-EaseAt(width,.003f,.087f))*EaseAt(y,.707f,.787f);
            float join=seam*.243f*(1-EaseAt(y,.802f,.933f));
            float a=u*u*(1-seam),b=2*u*t*(1-seam)+join;
            return Four(high,a,roll,b,other,join,pelvis,Max(0,1-a-b-join));
        }
        public void Trousers(Deckhand rig,int color){
            int q=Corners,d=4*q,m=6*q;
            var cloth=C(color);int pelvis=rig.sacrum;
            int[] prev=null;int[] fork=null;
            int rows=small?5:15;
            for(int i=0;i<=rows;i++){
                float t=i/(float)rows;
                float y=Lerp(.774f,.966f,t);
                float seat=Spot(y,.851f,.074f);
                float breadth=.194f-.008f*t-.027f*EaseAt(t,.415f,1);
                float join=1-EaseAt(t,0,.55f);
                int[] ring=new int[m];
                for(int j=0;j<m;j++){
                    float a=j*2*PI/m,u=Sin(a),f=Cos(a),w=Abs(u);
                    int side=u<0?0:1;
                    float envelope=.120f+.005f*seat-.011f*EaseAt(t,.57f,1);
                    float gather=Spot(y,.813f,.051f)*Max(0,f);
                    float folds=Sin(y*117+7.4f*w-2.1f*w*w+u*.61f+.8f*Sin(8*a));
                    float x=breadth*u*(1+.009f*Sin(8*a+t*4)*(1-t));
                    float z=f*envelope-.003f;
                    float front=Max(0,f),rear=Max(0,-f);
                    z-=.036f*join*(1-EaseAt(w,0,.43f))*f;
                    z+=.008f*join*Spot(w,.54f,.32f)*f;
                    z-=.016f*seat*rear*EaseAt(w,0,.38f);
                    z+=.0041f*folds*gather+.0035f*front*seat*Spot(x,.012f,.013f);
                    z+=.0026f*Sin(10*a+7.5f*t)*Sin(PI*t)*f;
                    float h=y+join*(.013f*(1-w)+.004f*rear);
                    float shade=.955f-.19f*(1-EaseAt(w,.01f,.18f))*seat+.118f*gather*folds+.032f*Sin(10*a+7.5f*t)*Sin(t*PI);
                    shade*=1-.16f*EaseAt(y,.919f,.969f);
                    var bw=SeatWeight(Abs(x),h,rig.leg[side,1],rig.bridge[side,2],rig.bridge[1-side,2],pelvis,z);
                    ring[j]=Thread(V(x,h,z),bw,cloth,shade);
                }
                if(prev==null)fork=ring;else Join(prev,ring);
                prev=ring;
            }
            // Reuse the same strip of vertices, in reverse order, on the two
            // inner seam lines. This makes one manifold with three openings.
            var crotch=new int[q+1];crotch[0]=fork[3*q];crotch[q]=fork[0];
            for(int j=1;j<q;j++){
                float t=j/(float)q;
                Vector3 point=Vector3.Lerp(p[crotch[0]],p[crotch[q]],t);
                point.y+=.009f*Sin(t*PI);
                var bw=SeatWeight(0,point.y,rig.leg[0,1],rig.bridge[0,2],rig.bridge[1,2],pelvis);
                crotch[j]=Thread(point,bw,cloth,.705f-.061f*Sin(t*PI));
            }
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;var seam=new int[d];
                for(int j=0;j<3*q;j++)seam[Wrap(s*(j-q/2),d)]=fork[Wrap(s*j,m)];
                for(int j=0;j<q;j++)seam[Wrap(s*(2*q+q/2+j),d)]=crotch[j];
                Garment(color,s,true,rig.leg[i,3],rig.leg[i,2],rig.bridge[i,3],rig.leg[i,1],
                    rig.bridge[i,2],pelvis,rig.bridge[1-i,2],seam,
                    (.112f,.136f,.004f,.063f,.078f),(.125f,.136f,.003f,.067f,.081f),
                    (.14f,.136f,.001f,.069f,.079f),(.169f,.135f,0,.066f,.073f),
                    (.19f,.134f,-.001f,.067f,.076f),(.236f,.132f,-.004f,.064f,.07f),
                    (.299f,.128f,-.008f,.068f,.081f),(.346f,.125f,-.006f,.073f,.082f),
                    (.401f,.12f,.003f,.069f,.074f),(.441f,.116f,.01f,.067f,.071f),
                    (.475f,.113f,.015f,.07f,.075f),(.508f,.112f,.012f,.071f,.078f),
                    (.538f,.111f,.009f,.073f,.08f),(.579f,.11f,.005f,.079f,.087f),
                    (.644f,.108f,.002f,.085f,.097f));
            }
        }

        void Garment(int col,float s,bool leg,int end,int low,int bend,int high,int roll,int baseBone,int trunk,int[] seam,
            params (float y,float x,float z,float width,float depth)[] stations){
            int d=Corners*4;
            int steps=small?1:3,last=stations.Length-1,rows=last*steps;
            var centre=new Vector3[rows+1];var radii=new Vector2[rows+1];
            for(int i=0;i<=rows;i++){
                int k=Min(i/steps,last-1);float t=i/(float)steps-k;
                var a=stations[Max(0,k-1)];var b=stations[k];var c=stations[k+1];var g=stations[Min(last,k+2)];
                centre[i]=V(Hermite(a.x,b.x,c.x,g.x,t),Hermite(a.y,b.y,c.y,g.y,t),Hermite(a.z,b.z,c.z,g.z,t));
                radii[i]=new Vector2(Hermite(a.width,b.width,c.width,g.width,t),Hermite(a.depth,b.depth,c.depth,g.depth,t));
            }
            float shade=1;
            BoneWeight bone=default;
            Patch(rows,d,1,col,(i,a)=>{
                var v=centre[i];float x=v.x,y=v.y,z=v.z,u=s*Sin(a),f=Cos(a);
                float joint=leg?.475f:1.096f;
                float outer=leg?f:-f;
                float direct=1-EaseAt(outer,-.85f,.65f);
                float crease=Spot(y,joint,leg?.111f:.095f);
                float hem=Spot(y,leg?.177f:.912f,leg?.053f:.037f);
                float diagonal=y*(leg?134:151)+1.76f*f-1.32f*u+.53f*Sin(2*a+s*y*5);
                float drape=Sin(4*a+s*y*5.8f)+.49f*Cos(7*a-2.7f*y)+.34f*Sin(10*a+9*y);
                float line=Sin(diagonal)+.24f*Cos(diagonal*2+.45f);
                float gathers=(crease*(.21f+.73f*direct)+.85f*hem)*(.92f+.22f*u);
                float loosen=1+.017f*drape+gathers*(.037f+.062f*line);
                float edge=Spot(u,1,.023f);
                float seam=Spot(f,.014f,.056f)*edge;
                float height=.0025f*gathers*Cos(diagonal)+.00082f*drape;
                float sweep=crease*(leg?.004f:.003f)*(u+.28f*f);
                shade=(.937f+.055f*drape+.055f*u+gathers*(.129f*line-.056f*Cos(diagonal)))*(1-.15f*seam);
                float pivot=leg?joint+.003f:joint-.002f;
                float span=(leg?.095f:.078f)*(1+.19f*outer);
                float q=.5f+(y-pivot+sweep)/(span*2);
                float blend=q*.62f+.38f*Smooth(q);
                bone=Roll(low,bend,high,blend);
                float w=radii[i].x,h=radii[i].y;
                if(leg){
                    // Vastus lateralis, medial knee, patella, anterior shin and calf.
                    loosen+=.037f*Spot(y,.651f,.103f)*(.5f+.5f*u)
                        +.049f*Spot(y,.565f,.045f)*Max(0,-u)*Max(0,f)
                        +.047f*Spot(y,.478f,.047f)*Max(0,f)
                        +.038f*Spot(y,.337f,.071f)*Max(0,-f)
                        +.027f*Spot(y,.323f,.104f)*Spot(u,-.08f,.29f)*Max(0,f);
                    if(y<.201f)bone=Pair(end,low,EaseAt(y,.096f,.199f));
                    return V(s*(x+w*u*loosen),y+height,z+h*f*loosen);
                }
                loosen+=.048f*Spot(y,1.212f,.066f)*Max(0,f)
                    +.043f*Spot(y,1.183f,.078f)*Max(0,-f)
                    +.056f*Spot(y,1.017f,.053f)*Max(0,.62f*u+.72f*f);
                if(y<.894f)bone=Pair(end,low,EaseAt(y,.815f,.891f));
                return V(s*(x+w*u*loosen),y+height,z+h*f*loosen);
            },i=>0,null,null,(i,t)=>shade,()=>bone);

            var from=new int[d];
            for(int j=0;j<d;j++)from[j]=p.Count-d+j;
            var prev=from;
            var cloth=C(col);
            int lengths=leg?(small?3:11):(small?6:21);
            for(int i=1;i<lengths;i++){
                var ring=new int[d];float t=i/(float)lengths;
                for(int j=0;j<d;j++){
                    float a=j*2*PI/d,u=s*Sin(a),f=Cos(a);
                    Vector3 v=p[from[j]],z=p[seam[j]];
                    if(leg){
                        var k=v+V(-.0025f*s*(1-u),.054f,.0095f*f-.004f);
                        var l=z+V(s*Lerp(.001f,.014f,Max(0,-u)),-.047f,.002f*f);
                        var pt=Spline(v,k,l,z,t);
                        float inner=Max(0,-u),fan=Sin(12*t+1.39f*f+2.55f*u+s*.4f);
                        float fold=Sin(t*PI)*(.0016f+.0044f*inner);
                        pt+=V(s*u*fan*fold,.002f*fold*Cos(14*t),f*fan*fold);
                        float dye=Lerp(.948f+.041f*u,.943f,t)-.178f*inner*EaseAt(t,.14f,1)+11*fan*fold;
                        ring[j]=Thread(pt,SeatWeight(Abs(pt.x),pt.y,high,roll,trunk,baseBone,pt.z),cloth,dye);
                    }else{
                        // Upper arm to shoulder in a single swept surface.
                        // The underarm has a short return, the top of the arm
                        // travels around the deltoid into the trapezius.
                        float highSide=.5f+.5f*u,inside=Max(0,-u);
                        var k=v+V(s*(.003f-.022f*highSide),.037f+.15f*highSide,.003f+.007f*f);
                        var l=z+V(s*(.017f+.119f*highSide),.003f-.014f*highSide,.004f*f);
                        Vector3 pt=Spline(v,k,l,z,t);
                        float fan=Sin(21*t+.87f*f+1.71f*u+.46f*Sin(3*a));
                        float twist=.54f*Cos(6*a-3*t)+.36f*Sin(9*a+4*t);
                        float ridge=Spot(t,.624f+.036f*f,.046f);
                        float drape=Sin(t*PI)*(.0023f*twist+.0042f*inside*fan+.0014f*ridge);
                        float muscle=Spot(t,.228f,.218f)*Sin(t*PI)*(.0036f+.0024f*Max(0,f));
                        pt+=V(s*u*(drape+muscle)*(1-t),u*t*drape,f*(drape+muscle));
                        float follow=Lerp(EaseAt(t,.023f,.965f+.035f*highSide),t,.72f*inside)*(1-SocketPull(inside));
                        float dye=.948f+.039f*u+.053f*twist-.171f*inside*Sin(t*PI)
                            +(.075f*inside+.036f)*fan*Sin(t*PI)-.089f*ridge;
                        float patch=EaseAt(u,.80f,.91f)*EaseAt(t,.061f,.127f)*(1-EaseAt(t,.36f,.419f));
                        float stripe=Spot(t,.191f+.205f*Abs(f),.031f)*patch;
                        var yarn=Color.Lerp(cloth,C(0xcbbfa3),stripe*.85f);
                        ring[j]=Thread(pt,Roll(high,roll,baseBone,follow),yarn,dye*(1-.14f*patch));
                    }
                }
                Join(prev,ring);prev=ring;
            }
            Join(prev,seam);
        }

        // A hand is a single surface. The four finger webs are shared
        // lines in the lower palm, and the thumb grows from a fifth hole
        // cut obliquely into the radial side. Only the wrist remains open.
        public void Hand(Deckhand rig,int side,int mat,int col){
            int s=side==0?-1:1,wrist=rig.arm[side,3],fore=rig.arm[side,2];
            int q=small?2:4,d=4*q,m=10*q;
            int vStart=p.Count,fStart=tri[small?0:mat].Count;
            var pigment=C(col);
            float padding=mat==2?1.074f:1;
            float x0=.248f*s;
            int[] lower=Empty(m);
            int[,] webs=new int[5,q+1];
            float Z(int j)=>.0895f-.019f*j;
            var bw=Pair(wrist,wrist,0);
            for(int j=0;j<=4;j++)for(int k=0;k<=q;k++){
                float x=k*2f/q-1;
                float y=.7575f+.0042f*(1-x*x)+.0032f*Max(0,j-3);
                float w=j==4?.0126f:.0148f;
                var v=V(x0+w*padding*x,y,Z(j));
                float gain=j==0||j==4?.945f:.736f+.133f*Abs(x);
                webs[j,k]=Thread(v,bw,pigment,gain);
            }
            for(int j=0;j<=q;j++){lower[j]=webs[0,j];lower[5*q+j]=webs[4,q-j];}
            for(int k=0;k<=4*q;k++){
                for(int wing=-1;wing<=1;wing+=2){
                    int index=wing>0?q+k:Wrap(-k,m);
                    if(k%q==0){lower[index]=webs[k/q,wing>0?q:0];continue;}
                    float local=(k%q)/(float)q,tip=Sin(PI*local);
                    var a=webs[k/q,wing>0?q:0];var b=webs[k/q+1,wing>0?q:0];
                    var v=Vector3.Lerp(p[a],p[b],local);
                    v.x+=wing*.0039f*tip;v.y-=.0017f*tip;
                    lower[index]=Thread(v,bw,pigment,.915f+.038f*s*wing);
                }
            }
            // Reuse a front web, the two side edges and the following web
            // in reverse order for every finger. Close the nails at one tip.
            int steps=small?2:6;
            for(int index=0;index<4;index++){
                var last=new int[d];
                for(int j=0;j<q;j++){
                    last[j]=webs[index,j];
                    last[q+j]=lower[(index+1)*q+j];
                    last[2*q+j]=webs[index+1,q-j];
                    last[3*q+j]=lower[Wrap(-((index+1)*q-j),m)];
                }
                int finger=index+1;
                int first=rig.fingers[side,finger,0],middle=rig.fingers[side,finger,1],end=rig.fingers[side,finger,2];
                var u=rig.rest[first]+V(0,.0037f+(finger==4?.002f:0),0);
                var v=rig.rest[middle];var h=rig.rest[end];
                var tip=h+V(-s*.007f,finger==4?-.0173f:-.0203f,.001f);
                float r=(finger==4?.00834f:.0091f)*padding;
                for(int row=1;row<3*steps;row++){
                    float t=row/(float)steps;
                    var centre=t<1?Vector3.Lerp(u,v,t):t<2?Vector3.Lerp(v,h,t-1):Vector3.Lerp(h,tip,t-2);
                    var b=t<.5f?Pair(wrist,first,EaseAt(t,0,.45f)):
                        t<1.5f?Pair(first,middle,EaseAt(t,.62f,1.38f)):Pair(middle,end,EaseAt(t,1.59f,2.4f));
                    float crease=Spot(t,1,.12f)+Spot(t,2,.13f);
                    float baseTaper=1-EaseAt(t,0,.62f);
                    float width=r*(1-.149f*t/3+.052f*crease+.02f*Spot(t,2.56f,.26f));
                    float taper=Sqrt(Clamp01(1-Pow(Max(0,(t-2.53f)/.47f),2)));
                    int[] ring=new int[d];
                    for(int j=0;j<d;j++){
                        float angle=(j/(float)d-.125f)*2*PI;
                        float sx=Sin(angle),f=Cos(angle),back=s*sx;
                        float highlight=mat==0?EaseAt(back,.6f,.91f)*Spot(t,2.57f,.32f):0;
                        float radius=width*taper;
                        var pos=centre+V(radius*sx*(1+.306f*baseTaper-.14f*highlight),
                            -radius*back*(.094f+.147f*EaseAt(t,1.3f,2.55f)),radius*f*(1-.079f*baseTaper));
                        float dye=.945f+.048f*back-.117f*crease+.139f*highlight;
                        var tint=Color.Lerp(pigment,C(0xe4aa8b),highlight*.63f);
                        ring[j]=Thread(pos,b,tint,dye);
                    }
                    Join(ring,last,mat);last=ring;
                }
                int terminal=Thread(tip,Pair(end,end,0),pigment,.94f);
                for(int j=0;j<d;j++)Triangle(mat,terminal,last[(j+1)%d],last[j]);
            }

            Vector3 socket=V(s*.2375f,.805f,.092f);
            Vector3 outward=V(-s*.621f,0,.784f).normalized;
            Quaternion turn=Quaternion.FromToRotation(Vector3.forward,outward);
            int[] rim=new int[d];
            for(int j=0;j<d;j++){
                float a=(j/(float)d-.375f)*2*PI;
                var pt=socket+turn*V(Cos(a)*.0176f*padding,Sin(a)*.0198f,0);
                rim[j]=Thread(pt,bw,pigment,.922f+.05f*Sin(a));
            }
            var previous=lower;
            void Palm(float y,float x,float depth,float z,int opening){
                int[] ring=Empty(m);
                var grip=Pair(wrist,fore,EaseAt(y,.832f,.889f));
                for(int j=0;j<=q;j++){
                    float u=j*2f/q-1;
                    if(opening<0){
                        var point=V(.249f*s+x*u,y,z+depth-.004f*u*u);
                        ring[j]=Thread(point,grip,pigment,.933f+.04f*u*s);
                    }else if(opening==0)ring[j]=rim[j];
                    else if(opening==q)ring[j]=rim[3*q-j];
                    else if(j==0)ring[j]=rim[d-opening];
                    else if(j==q)ring[j]=rim[q+opening];
                    var outside=V(.249f*s-x*u,y,z-depth+.005f*u*u);
                    ring[5*q+j]=Thread(outside,grip,pigment,.911f-.043f*u*s);
                }
                for(int wing=-1;wing<=1;wing+=2){
                    var a=p[wing<0?ring[0]:ring[q]];
                    var b=p[wing<0?ring[6*q]:ring[5*q]];
                    for(int i=1;i<4*q;i++){
                        float t=i/(float)(q*4),arc=Sin(t*PI);
                        var pos=Vector3.Lerp(a,b,t);
                        float mound=Spot(t,.241f,.245f)*Spot(y,.791f,.02f);
                        float width=.009f*Pow(arc,.69f);
                        if(wing*s<0)width+=.0047f*mound;
                        pos.x+=wing*width*padding;
                        pos.y=Lerp(pos.y,y,arc);
                        float shade=.917f+.061f*wing*s-.042f*mound;
                        ring[wing<0?m-i:q+i]=Thread(pos,grip,pigment,shade);
                    }
                }
                Join(previous,ring,mat);previous=ring;
            }
            if(!small)Palm(.768f,.014f,.041f,.052f,-1);
            Palm(.778f,.0144f,.043f,.053f,-1);
            for(int i=0;i<=q;i++)Palm(.791f+.028f*i/q,.0146f,.043f,.055f,i);
            Palm(.831f,.0156f,.036f,.059f,-1);
            Palm(.846f,.0169f,.032f,.061f,-1);
            Palm(.874f,.021f,.034f,.051f,-1);

            int root=rig.fingers[side,0,0],distal=rig.fingers[side,0,2];
            Vector3 basePoint=rig.rest[root],lastPoint=rig.rest[distal];
            var target=lastPoint+V(-s*.0131f,-.0186f,.0012f);
            Vector3 tangent=(lastPoint-basePoint).normalized;
            var tipTurn=Quaternion.FromToRotation(Vector3.forward,tangent);
            int[] old=rim;
            for(int i=1;i<steps*3;i++){
                float t=i/(float)steps;
                Vector3 v=t<1?Spline(socket,socket+outward*.009f,basePoint-.009f*tangent,basePoint,t):
                    t<2?Vector3.Lerp(basePoint,lastPoint,t-1):Vector3.Lerp(lastPoint,target,t-2);
                var rot=Quaternion.Slerp(turn,tipTurn,Smooth(t));
                var b=t<1.48f?Pair(wrist,root,EaseAt(t,.49f,1.45f)):Pair(root,distal,EaseAt(t,1.58f,2.44f));
                float taper=Sqrt(Clamp01(1-Pow(Max(0,(t-2.46f)/.54f),2)));
                float radius=padding*(.0123f+.0052f*(1-Smooth(t))-.00185f*EaseAt(t,1,2.78f))*taper;
                var ring=new int[d];
                for(int j=0;j<d;j++){
                    float a=(j/(float)d-.375f)*2*PI;
                    var pt=v+rot*V(Cos(a)*radius,Sin(a)*radius,0);
                    ring[j]=Thread(pt,b,pigment,.949f+.046f*Sin(a)-.108f*Spot(t,2,.12f));
                }
                Join(old,ring,mat);old=ring;
            }
            int lastTip=Thread(target,Pair(distal,distal,0),pigment,.926f);
            for(int j=0;j<d;j++)Triangle(mat,old[j],old[(j+1)%d],lastTip);
            // Smooth the webbing over the metacarpals. Keep the distal
            // creases and wrist opening fixed. This runs once per cached LOD.
            var faces=tri[small?0:mat];
            var sum=new Vector3[p.Count-vStart];
            var count=new int[sum.Length];
            for(int pass=0;pass<(small?2:5);pass++){
                Array.Clear(sum,0,sum.Length);
                for(int i=fStart;i<faces.Count;i+=3){
                    int a=faces[i],b=faces[i+1],k=faces[i+2];
                    sum[a-vStart]+=p[b]+p[k];sum[b-vStart]+=p[k]+p[a];sum[k-vStart]+=p[a]+p[b];
                    if(pass==0){count[a-vStart]+=2;count[b-vStart]+=2;count[k-vStart]+=2;}
                }
                for(int i=0;i<sum.Length;i++){
                    var v=p[i+vStart];
                    float fade=EaseAt(v.y,.735f,.761f)*(1-EaseAt(v.y,.817f,.853f));
                    if(fade>0&&count[i]>0)p[i+vStart]=Vector3.Lerp(v,sum[i]/count[i],.52f*fade);
                }
            }
        }

        public void Lens(int b,float s,float y,float z){
            // Wrapped, squared aviator lenses with a raised, rolled rim.
            Vector3 Ring(float a,float f,float depth){
                float c=Mathf.Cos(a),v=Mathf.Sin(a);
                float x=.0375f+Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.77f)*.0342f*f;
                return V(s*x,y+.0201f*f*Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.76f)+.0029f*c,z+.018f-.29f*x-.32f*x*x+depth);
            }
            Patch(5,24,2,0x352b25,(i,t)=>Ring(t,i==0?.97f:i<3?1.18f:.955f,i==0?-.024f:i==1?-.012f:.001f),i=>b);
            Patch(3,24,3,0x84857e,(i,t)=>Ring(t,i<2?1.09f:.953f,i==0?0:i==3?.002f:.005f),i=>b);
            Patch(4,24,3,0x203946,(i,t)=>Ring(t,(4-i)*.25f,.005f+.004f*i/4),i=>b,null,null,(i,t)=>.66f+.51f*Mathf.Sin(t)+i*.091f);
            Line(b,3,0xb4cac8,.00125f,Ring(.95f,.77f,.0073f),Ring(1.75f,.76f,.0073f),Ring(2.34f,.78f,.0073f));
        }
        public Mesh Stitch(Transform[] chain,Transform root) {
            Mesh mesh=new Mesh{name=small?"Deck crew • distance":"Deck crew • detail",indexFormat=p.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetColors(c);mesh.boneWeights=wt.ToArray();
            var bind=new Matrix4x4[chain.Length];
            for(int i=0;i<chain.Length;i++)bind[i]=chain[i].worldToLocalMatrix*root.localToWorldMatrix;
            mesh.bindposes=bind;mesh.subMeshCount=tri.Length;
            for(int i=0;i<tri.Length;i++)mesh.SetTriangles(tri[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
    static void Buckle(Tailor a,int bone,Vector3 c,float x,float y){
        Vector3 u=Vector3.right*x*.5f,v=Vector3.up*y*.5f;
        a.Line(bone,3,0xae9e78,.0031f,c-u-v,c-u+v,c+u+v,c+u-v,c-u-v);
        a.Cord(bone,3,0x8e795a,c-u,c+u,.0025f);
    }
    Mesh Build(bool far) {
        var a=new Tailor(far);
        int shirt=style==0?0xcb8c20:style==1?0x3c6788:style==2?0x526366:0x90815e;
        int pants=style==2?0x344343:style==3?0x7e714e:0x3d5263;
        int vest=style==2?0x7d6749:style==3?0xc29237:0xa58a54;
        int hat=style==2?0x414c4c:style==3?0x664934:shirt;
        const int hide=0x382b23,web=0x63563d,buckle=0x9f9272,boot=0x292929,ebony=0x1c1f20,skin=0xbc825e,flush=0xac7053;
        int chest=thorax,baseJoint=sacrum,head=occiput;
        a.Shirt(this,shirt);
        a.Trousers(this,pants);
        a.Loft(2,hide,22,(baseJoint,.946f,0,0,.164f,.12f),(baseJoint,.948f,0,0,.168f,.124f),
            (baseJoint,.985f,0,0,.162f,.123f),(baseJoint,.988f,0,0,.158f,.121f));
        a.Loft(0,skin,26,(chest,1.409f,0,.001f,.087f,.08f),(neck,1.447f,0,.003f,.071f,.063f),(neck,1.474f,0,.005f,.059f,.056f),(neck,1.496f,0,.004f,.054f,.054f),(neck,1.522f,0,.006f,.055f,.054f),(head,1.547f,0,.009f,.061f,.057f));
        if(!far){
            // Ribbed crew-neck, inset gusset and a short placket under the collar.
            a.Loft(1,style==3?web:shirt,28,
                (chest,1.385f,0,-.004f,.117f,.108f),(chest,1.424f,0,-.003f,.094f,.09f),
                (chest,1.448f,0,.004f,.086f,.083f),(chest,1.463f,0,.006f,.079f,.074f),
                (chest,1.458f,0,.006f,.066f,.064f));
            a.Loft(2,style==0?0x986829:style==1?0x37536c:hide,26,
                (chest,1.449f,0,.004f,.086f,.082f),(chest,1.456f,0,.005f,.085f,.081f));
            a.Strap(chest,1,hide,.019f,.007f,Vector3.forward,V(0,1.159f,.126f),V(0,1.305f,.129f),V(0,1.382f,.112f),V(0,1.421f,.085f));
            for(int j=0;j<4;j++)a.Ball(chest,3,buckle,V(0,1.286f+.031f*j,.134f-.005f*j),.005f,.005f,.004f,8);
        }
        a.harness=this;
        // Kapok flotation panels with yoke, tie-down webbing, stitched edging.
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            a.Loft(2,vest,14,
                (waist,1.046f,s*.079f,.083f,.052f,.025f),(waist,1.065f,s*.084f,.105f,.067f,.039f),
                (chest,1.164f,s*.086f,.106f,.074f,.047f),(chest,1.304f,s*.09f,.105f,.078f,.051f),
                (chest,1.363f,s*.109f,.079f,.065f,.062f),(chest,1.427f,s*.123f,.027f,.049f,.057f),
                (chest,1.444f,s*.113f,.005f,.019f,.012f));
            if(far)a.Ball(chest,2,vest,V(s*.074f,1.262f,-.096f),.084f,.189f,.058f,12);
            a.Cord(chest,2,web,V(s*.144f,1.158f,.089f),V(s*.139f,1.356f,.113f),.014f);
            if(!far){
                a.Loft(2,vest,22,
                   (waist,1.065f,s*.075f,-.083f,.059f,.039f),
                   (chest,1.129f,s*.081f,-.102f,.073f,.046f),
                   (chest,1.213f,s*.083f,-.112f,.078f,.048f),
                   (chest,1.293f,s*.086f,-.111f,.079f,.049f),
                   (chest,1.36f,s*.088f,-.096f,.079f,.054f),
                   (chest,1.413f,s*.104f,-.061f,.064f,.058f),
                   (chest,1.44f,s*.116f,-.016f,.048f,.039f),
                   (chest,1.448f,s*.111f,.013f,.026f,.028f));
                a.Strap(chest,2,web,.032f,.008f,Vector3.forward,
                    V(s*.112f,1.326f,.151f),V(s*.115f,1.359f,.142f),V(s*.119f,1.416f,.102f),V(s*.119f,1.443f,.064f));
                a.Strap(chest,2,web,.032f,.009f,Vector3.up,
                    V(s*.119f,1.439f,.07f),V(s*.119f,1.45f,.035f),V(s*.119f,1.451f,-.024f),V(s*.119f,1.432f,-.088f));
                int back=style==3?0xccb182:0x675839;
                a.Strap(chest,2,back,.033f,.011f,Vector3.back,
                    V(s*.119f,1.436f,-.079f),V(s*.108f,1.405f,-.13f),V(s*.068f,1.357f,-.156f),
                    V(s*.021f,1.305f,-.158f),V(-s*.019f,1.26f,-.158f),V(-s*.078f,1.188f,-.166f),
                    V(-s*.132f,1.109f,-.146f));
                a.Line(chest,2,0x957e58,.0025f,V(s*.061f,1.151f,-.149f),V(s*.067f,1.27f,-.161f),
                    V(s*.076f,1.34f,-.155f),V(s*.103f,1.409f,-.123f));
                for(int j=0;j<4;j++){
                    float y=1.126f+j*.066f;
                    var mid=V(s*.083f,y,-.161f+Mathf.Abs(1.237f-y)*.101f);
                    a.Line(chest,2,0x7b623e,.0026f,V(s*.022f,y,-.133f),mid,V(s*.145f,y,-.128f));
                }
                Buckle(a,chest,V(s*.091f,1.391f,-.147f),.039f,.029f);
                Buckle(a,chest,V(s*.109f,1.354f,.148f),.038f,.032f);
                a.Strap(chest,2,back,.036f,.011f,Vector3.right,
                    V(s*.124f,1.12f,-.142f),V(s*.169f,1.128f,-.088f),V(s*.182f,1.136f,.01f),
                    V(s*.174f,1.147f,.075f),V(s*.126f,1.163f,.154f));
                // Compact canvas utility pouch with flap and reinforced seams.
                a.Loft(2,style==3?0xa57b3f:0x816d49,16,
                    (chest,1.164f,s*.112f,.141f,.025f,.012f),(chest,1.173f,s*.112f,.15f,.036f,.02f),
                    (chest,1.231f,s*.112f,.148f,.034f,.018f),(chest,1.246f,s*.112f,.145f,.031f,.016f));
                a.Strap(chest,2,back,.064f,.008f,Vector3.forward,V(s*.112f,1.247f,.165f),V(s*.112f,1.219f,.175f));
                a.Ball(chest,3,buckle,V(s*.112f,1.225f,.179f),.0052f,.0052f,.003f,8);
                for(int j=0;j<4;j++){
                    float y=1.103f+j*.067f,z=.148f+(j>0?.005f:0);
                    a.Cord(chest,2,web,V(s*.024f,y,z-.014f),V(s*.087f,y,z),.0025f);
                    a.Cord(chest,2,web,V(s*.087f,y,z),V(s*.154f,y,z-.022f),.0025f);
                }
                a.Cord(chest,2,web,V(s*.104f,1.36f,.135f),V(s*.036f,1.292f,.146f),.008f);
                a.Cord(chest,2,web,V(s*.036f,1.295f,.146f),V(s*.022f,1.09f,.128f),.008f);
                a.Cord(chest,2,web,V(s*.099f,1.355f,.135f),V(s*.119f,1.436f,.046f),.014f);
                a.Ball(chest,3,buckle,V(s*.11f,1.357f,.139f),.014f,.018f,.006f);

                a.Ball(chest,3,buckle,V(s*.117f,1.212f,.16f),.004f,.004f,.003f,6);
            }
        }
        a.harness=null;
        a.Loft(2,web,22,(waist,1.082f,0,.012f,.179f,.146f),(waist,1.11f,0,.012f,.181f,.147f));
        a.Ball(waist,3,buckle,V(0,1.096f,.157f),.027f,.017f,.008f);
        if(!far){
            Buckle(a,baseJoint,V(0,.967f,.127f),.048f,.032f);
            Buckle(a,waist,V(0,1.096f,.167f),.043f,.031f);
            a.Ball(chest,2,hide,V(0,1.278f,-.161f),.027f,.029f,.009f,12);
            a.Ball(chest,3,buckle,V(0,1.278f,-.17f),.009f,.009f,.004f,10);
            for(int j=0;j<10;j++){
                float t=j*Mathf.PI*.2f+.32f;
                var center=V(.167f*Mathf.Sin(t),.973f,.124f*Mathf.Cos(t));
                a.Cord(baseJoint,1,pants,center-Vector3.up*.028f,center+Vector3.up*.025f,.0095f);
            }
            for(int i=0;i<3;i++){
                float y=1.153f+i*.054f;
                a.Cord(chest,2,web,V(-.038f,y,.148f),V(.038f,y,.148f),.0055f);
                a.Ball(chest,3,buckle,V(.004f,y,.15f),.007f,.008f,.004f);
            }
        }
        bool realFace=!far; // Optional detailed head is attached at occiput, in root bind space.
        if(!realFace){
        // Skull silhouette: chin, orbital planes, brow and crown.
        a.Loft(0,skin,40,(lowerJaw,1.495f,0,.066f,.022f,.029f),(lowerJaw,1.508f,0,.052f,.046f,.055f),
            (head,1.527f,0,.026f,.063f,.081f),(head,1.56f,0,.021f,.07f,.088f),
            (head,1.589f,0,.018f,.078f,.092f),(head,1.61f,0,.011f,.077f,.09f),
            (head,1.627f,0,.012f,.076f,.093f),(head,1.658f,0,.011f,.077f,.086f),
            (head,1.698f,0,0,.067f,.075f),(head,1.718f,0,0,.016f,.02f));
        a.Ball(head,0,flush,V(0,1.581f,.106f),.013f,.028f,.019f,12);
        a.Ball(head,0,skin,V(0,1.568f,.116f),.014f,.012f,.014f,12);
        if(!far){
            for(int k=-1;k<=1;k+=2){
                float s=k;
                a.Ball(head,0,flush,V(s*.075f,1.586f,.011f),.012f,.026f,.018f);
                a.Ball(head,0,flush,V(s*.013f,1.563f,.109f),.009f,.006f,.008f);
                a.Ball(head,0,0x663f31,V(s*.009f,1.561f,.12f),.004f,.0023f,.004f);
                a.Ball(head,0,0xd8c5aa,V(s*.031f,1.601f,.096f),.014f,.0052f,.0057f,16);
                a.Ball(head,0,0x3c2b1f,V(s*.031f,1.601f,.101f),.0049f,.0047f,.002f,12);
                a.Ball(head,0,ebony,V(s*.031f,1.601f,.1029f),.0026f,.003f,.001f,10);
                a.Ball(head,0,0xf7e5ca,V(s*.031f-.001f,1.602f,.1039f),.0011f,.001f,.0006f,8);
                a.Ball(head,0,skin,V(s*.042f,1.581f,.089f),.018f,.013f,.0097f,16);
                a.Line(head,0,0x643d2f,.00165f,V(s*.017f,1.6f,.104f),V(s*.028f,1.606f,.102f),V(s*.037f,1.606f,.098f),V(s*.048f,1.6f,.092f));
                a.Line(head,0,0xb27854,.0019f,V(s*.018f,1.599f,.104f),V(s*.031f,1.596f,.102f),V(s*.046f,1.599f,.092f));
                a.Ball(head,0,style==2?0x40352b:hide,V(s*.064f,1.595f,-.034f),.017f,.043f,.048f,16);
                a.Ball(head,0,hide,V(s*.024f,1.569f,-.063f),.047f,.036f,.026f,16);
                a.Cord(head,0,hide,V(s*.015f,1.614f,.105f),V(s*.041f,1.617f,.091f),.0046f,.0032f);
                a.Cord(head,0,hide,V(s*.041f,1.617f,.091f),V(s*.052f,1.611f,.082f),.0031f,.0019f);
                a.Cord(head,0,0x704733,V(s*.016f,1.603f,.103f),V(s*.041f,1.606f,.094f),.0018f);
                a.Cord(lowerJaw,0,0x844435,V(0,1.539f,.109f),V(s*.023f,1.537f,.103f),.0026f,.0016f);
                a.Cord(lowerJaw,0,0x9e5a49,V(0,1.534f,.109f),V(s*.021f,1.535f,.103f),.003f,.0018f);
            }
        }
        }
        if(style==2){
            a.Loft(3,hat,24,(head,1.613f,0,0,.114f,.133f),(head,1.628f,0,0,.102f,.115f),
              (head,1.68f,0,0,.094f,.106f),(head,1.724f,0,0,.068f,.085f),(head,1.741f,0,0,.002f,.002f));
            a.Loft(3,0x2b3333,24,(head,1.611f,0,0,.115f,.134f),(head,1.617f,0,0,.114f,.133f));
            a.Ball(head,3,0x7a795b,V(0,1.651f,.112f),.011f,.015f,.003f);
            if(!far){
                a.Loft(1,0x53503b,36,(head,1.631f,0,0,.103f,.119f),(head,1.648f,0,0,.102f,.116f));
                for(int j=0;j<12;j++){
                    float t=j*Mathf.PI/6;
                    a.Ball(head,3,0x363b37,V(.099f*Mathf.Sin(t),1.664f,.111f*Mathf.Cos(t)),.004f,.004f,.004f,8);
                }
                for(int s=-1;s<=1;s+=2){
                    a.Strap(head,2,0x5b5142,.015f,.004f,Vector3.right,
                       V(s*.097f,1.62f,.01f),V(s*.081f,1.558f,.04f),V(s*.051f,1.508f,.059f),V(0,1.497f,.071f));
                    a.Cord(head,2,0x675b49,V(.088f*s,1.616f,-.051f),V(s*.076f,1.553f,.041f),.005f);
                }
            }
        }else{
            a.Loft(1,hat,20,(head,1.599f,0,-.012f,.083f,.084f),(head,1.651f,0,.002f,.092f,.108f),
              (head,1.695f,0,.002f,.082f,.095f),(head,1.725f,0,0,.047f,.061f),(head,1.729f,0,0,.002f,.003f));
            a.Loft(2,hide,20,(head,1.644f,0,0,.095f,.112f),(head,1.663f,0,0,.094f,.11f));
            for(int s=-1;s<=1;s+=2){
                a.Ball(head,2,hat,V(s*.077f,1.604f,.008f),.022f,.055f,.042f);
                a.Ball(head,2,hide,V(s*.095f,1.592f,.003f),.013f,.035f,.031f);
                a.Ball(head,3,0x363c3b,V(s*.103f,1.596f,.003f),.012f,.026f,.022f);
                if(far)a.Ball(head,2,hide,V(s*.036f,1.654f,.102f),.04f,.024f,.019f);
                if(far)a.Ball(head,3,0x354852,V(s*.036f,1.655f,.112f),.036f,.02f,.013f);
                if(!far){
                    float yg=style==3?1.604f:1.659f,zg=style==3?.109f:.114f;
                    a.Lens(head,s,yg,zg);
                    a.Cord(head,2,hide,V(-.009f,yg+.006f,zg+.014f),V(.009f,yg+.006f,zg+.014f),.0062f);
                    a.Strap(head,2,0x42372c,.021f,.006f,Vector3.right,
                        V(.074f*s,yg,.083f),V(.084f*s,yg,.055f),V(.096f*s,1.645f,.02f),V(.094f*s,1.646f,-.036f),V(.082f*s,1.648f,-.063f));
                    a.Loft(1,hat,18,(head,1.541f,s*.076f,.01f,.01f,.022f),
                        (head,1.559f,s*.081f,.01f,.018f,.036f),(head,1.584f,s*.081f,0,.018f,.052f),
                        (head,1.638f,s*.078f,0,.017f,.051f),(head,1.677f,s*.068f,0,.019f,.03f));
                    var ear=V(.103f*s,1.59f,.003f);var d=Vector3.right*s;
                    a.Cord(head,2,hide,ear-d*.015f,ear+d*.006f,.04f,.041f,24);
                    a.Cord(head,3,0x67695e,ear+d*.006f,ear+d*.009f,.036f,.035f,24);
                    a.Cord(head,2,ebony,ear+d*.009f,ear+d*.018f,.032f,.028f,24);
                    a.Ball(head,2,style==3?0x443a31:hat,ear+d*.015f,.008f,.026f,.026f,18);
                    a.Ball(head,3,0xa79675,ear+d*.023f,.003f,.007f,.007f,10);
                    for(int j=-1;j<=1;j+=2){
                        a.Line(head,3,0x837f71,.0027f,V(.101f*s,1.655f,.006f),
                            ear+V(s*.017f,.033f,j*.021f),ear+V(s*.02f,.007f,j*.025f));
                        a.Ball(head,3,buckle,ear+V(s*.021f,.007f,j*.025f),.004f,.004f,.004f,8);
                    }
                    a.Line(head,2,style==0?0x98712e:hide,.0032f,V(.035f*s,1.677f,.096f),
                        V(.036f*s,1.706f,.07f),V(.035f*s,1.726f,.031f),V(.031f*s,1.729f,-.021f),
                        V(.035f*s,1.71f,-.07f),V(.039f*s,1.683f,-.091f),V(.039f*s,1.63f,-.095f));
                    a.Line(head,2,hide,.0046f,V(.083f*s,1.655f,-.057f),V(.059f*s,1.654f,-.09f),V(0,1.654f,-.115f));
                    if(s<0)a.Line(head,2,ebony,.0036f,ear,ear+V(-.009f,-.032f,-.017f),V(-.092f,1.495f,-.047f),V(-.066f,1.446f,-.071f),V(-.052f,1.411f,-.081f));
                }
            }
            if(style==3){
                a.Ball(head,2,0x485048,V(0,1.539f,.102f),.046f,.039f,.038f,14);
                a.Cord(head,2,0x444736,V(.004f,1.533f,.131f),V(-.094f,1.448f,.145f),.013f);
                a.Cord(chest,2,0x444736,V(-.094f,1.448f,.145f),V(-.11f,1.285f,.147f),.013f);
                if(!far){
                    a.Cord(head,3,0x594f41,V(0,1.545f,.126f),V(0,1.543f,.147f),.022f,.019f,16);
                    for(int k=0;k<26;k++){
                        float u=k/26f;
                        Vector3 point=V(-.105f*Mathf.Min(1,u*2),1.534f-.229f*u,.145f+.025f*Mathf.Sin(u*Mathf.PI));
                        Vector3 tangent=V(k<13?-.005f:0,-.005f,0);
                        a.Cord(k<10?head:chest,2,0x42483e,point,point+tangent,.0175f,.016f,10);
                    }
                }
            }
        }
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            int u=arm[i,1],l=arm[i,2],w=arm[i,3];
            a.Cord(head,2,web,V(s*.083f,1.598f,.023f),V(s*.042f,1.509f,.065f),.005f);
            a.Cord(head,2,web,V(s*.042f,1.509f,.065f),V(0,1.494f,.072f),.005f);
            a.Loft(2,style==2?pants:web,18,
                (w,.838f,s*.251f,.061f,.032f,.034f),(w,.842f,s*.251f,.061f,.043f,.045f),
                (l,.872f,s*.25f,.052f,.047f,.047f),(l,.877f,s*.25f,.051f,.046f,.046f));
            if(!far){
                a.Ball(l,3,buckle,V(s*.296f,.865f,.056f),.003f,.005f,.005f,8);
            }
            int glove=style==0?0xd7d4bc:style==3?hide:skin;
            int palmLayer=style==0||style==3?2:0;
            a.Hand(this,i,palmLayer,glove);
            if(!far&&palmLayer==2){
                a.Loft(2,glove,16,(w,.811f,s*.25f,.059f,.027f,.038f),(w,.833f,s*.25f,.06f,.035f,.04f),
                     (w,.851f,s*.251f,.06f,.044f,.045f));
                a.Loft(2,style==3?0x58412d:0xb6aa89,16,
                     (w,.841f,s*.251f,.061f,.042f,.044f),(w,.85f,s*.251f,.06f,.045f,.046f));
                for(int j=0;j<3;j++){
                    float z=.038f+j*.017f;
                    a.Line(w,2,style==3?0x694c36:0xb5ad99,.0013f,V(s*.274f,.821f,z),V(s*.273f,.791f,z),V(s*.268f,.762f,z+.004f));
                }
            }
            int thigh=leg[i,1],calf=leg[i,2],foot=leg[i,3];
            if(!far){
                a.Loft(1,pants,16,(thigh,.696f,s*.18f,0,.009f,.044f),
                    (thigh,.714f,s*.187f,.001f,.016f,.059f),(thigh,.766f,s*.192f,.003f,.015f,.061f),
                    (thigh,.791f,s*.19f,.003f,.013f,.061f));
                a.Strap(thigh,1,style==3?0x675638:style==2?0x344141:0x344959,.115f,.009f,Vector3.right,
                     V(.196f*s,.806f,0),V(.204f*s,.785f,0),V(.208f*s,.765f,.002f));
                a.Ball(thigh,3,buckle,V(.212f*s,.771f,.003f),.004f,.006f,.006f,8);
            }

            a.Loft(2,hide,16,(foot,.019f,s*.141f,.054f,.062f,.137f),(foot,.055f,s*.14f,.054f,.061f,.136f),
                (foot,.079f,s*.136f,.035f,.063f,.109f),(foot,.107f,s*.136f,.004f,.06f,.084f),
                (foot,.154f,s*.136f,0,.051f,.055f));
            a.Ball(foot,2,boot,V(s*.141f,.019f,.054f),.064f,.019f,.139f,14);
            if(!far){
                for(int j=0;j<4;j++)a.Cord(foot,2,web,V(s*.111f,.113f-j*.009f,.078f+j*.021f),V(s*.161f,.109f-j*.009f,.08f+j*.021f),.0024f);
            }
        }
        return a.Stitch(bones,obj.transform);
    }
    static void Materials() {
        if(cloth!=null&&cloth[0]!=null)return;
        string[] names={"Skin","Twill","Leather and webbing","Hardware and lenses"};
        float[] gl={.23f,.108f,.28f,.72f};
        cloth=new Material[4];
        Texture2D weave=new Texture2D(64,64,TextureFormat.RGBA32,true,true);
        weave.name="Cotton weave";weave.wrapMode=TextureWrapMode.Repeat;
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            float l=.899f+(((x+y*2)&7)<4?.037f:0)+((x&1)==1?.024f:0);
            weave.SetPixel(x,y,new Color(l,l,l,1));
        }
        weave.Apply(true,true);
        for(int i=0;i<4;++i){
            Material m=cloth[i]=Hangar.ShaderMat("Armor");m.name=names[i];
            m.SetColor("_Tint",Color.white);m.SetColor("_Emit",Color.black);
            m.SetFloat("_Gloss",gl[i]);m.SetFloat("_Metal",i==3?.55f:.012f);m.SetFloat("_Cull",0);
            if(i==1||i==2){m.mainTexture=weave;m.SetTexture("_Relief",weave);m.SetFloat("_ReliefK",i==1?.00031f:.00017f);}
        }
    }
    Portrait portrait;
    public Deckhand(int style,bool japanese=false){
        this.style=Mathf.Clamp(style,0,3);
        obj=new GameObject(role[this.style]);
        Skeleton();Materials();
        var levels=new LOD[2];
        for(int l=0;l<2;l++){
            Mesh m=bank[this.style,l];if(!m)bank[this.style,l]=m=Build(l==1);
            GameObject go=new GameObject(l==0?"Clothing and face":"Distant crew");
            go.transform.SetParent(obj.transform,false);
            var r=go.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=m;r.bones=bones;r.rootBone=bones[sacrum];
            r.localBounds=new Bounds(V(0,.1f,0),V(2.1f,2.43f,2.1f));
            r.quality=SkinQuality.Bone4;r.updateWhenOffscreen=false;
            r.sharedMaterials=l==0?cloth:new Material[]{cloth[1]};
            r.shadowCastingMode=l==0?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
            levels[l]=new LOD(l==0?.066f:.0027f,new Renderer[]{r});
        }
        portrait=new Portrait(bones[occiput],style==2||japanese?"rating":"pilot",true);
        levels[0]=new LOD(.066f,new Renderer[]{levels[0].renderers[0],portrait.skin});
        LODGroup lod=obj.AddComponent<LODGroup>();lod.SetLODs(levels);
        lod.localReferencePoint=V(0,.903f,0);lod.size=1.95f;
        Pose(0);
    }
    // Keep the exposed 206-element skeleton. The shoulder blade, radius,
    // hip and kneecap support the moving cloth halfway through a bend.
    // Their bind offsets are preserved about the centre of articulation.
    void Flex(int guide,int joint,float fraction,float offset,bool shoulder=false){
        var b=bones[guide];var q=bones[joint].localRotation;
        var mid=Quaternion.Slerp(Quaternion.identity,q,fraction);
        var push=Vector3.down-q*Vector3.down;
        var delta=rest[guide]-rest[joint];
        var shift=offset*push.magnitude*push;
        // Correct the loss of projected length halfway through a bend.
        // Weighting the three frames by (1-t)^2, 2t(1-t), t^2 gives
        // a factor of .5*cos(angle/2)+.5*scale at the middle ring.
        var scale=V(2-Vector3.Dot(Vector3.right,mid*Vector3.right),
                    2-Vector3.Dot(Vector3.up,mid*Vector3.up),
                    2-Vector3.Dot(Vector3.forward,mid*Vector3.forward));
        if(shoulder){
            // The sleeve slides inward as the raised arm approaches the ear.
            float lift=Ease(-.44f,.79f,(q*Vector3.down).y);
            scale.y=1+.179f*(scale.y-1);
            shift.x-=Sign(rest[joint].x)*.038f*lift;
        }
        b.localScale=scale;
        if(b.parent==bones[joint]){
            var inv=Quaternion.Inverse(q);
            b.localRotation=inv*mid;
            b.localPosition=inv*(mid*Vector3.Scale(delta,scale)+shift);
        }else{
            b.localRotation=mid;
            b.localPosition=bones[joint].localPosition+mid*Vector3.Scale(delta,scale)+shift;
        }
    }
    void Folds(){
        for(int i=0;i<2;i++){
            Flex(bridge[i,0],arm[i,1],.50f,-.0081f,true);
            Flex(bridge[i,1],arm[i,2],.50f,.0021f);
            Flex(bridge[i,2],leg[i,1],.50f,.0017f);
            Flex(bridge[i,3],leg[i,2],.50f,.0037f);
        }
    }

    void Rotate(int i,float x,float y,float z){bones[i].localRotation=Quaternion.Euler(x,y,z);}
    // Analytic shoulder / elbow and hip / knee reach. Solve without a last-frame
    // velocity integrator so a seek into a shot gives the same hand positions.
    void Pin(int a,int b,int c,Vector3 target,Vector3 pole){
        var root=obj.transform;var A=bones[a];var B=bones[b];var C=bones[c];
        A.localRotation=B.localRotation=Quaternion.identity;
        var t=root.TransformPoint(target);
        float l=(B.position-A.position).magnitude,r=(C.position-B.position).magnitude;
        var v=(t-A.position).normalized;
        float d=Clamp(Vector3.Distance(t,A.position),Abs(l-r)+.0001f,l+r-.0001f);
        float along=(d*d+l*l-r*r)/(2*d),height=Sqrt(Max(0,l*l-along*along));
        Vector3 elbow=A.position+along*v+height*Vector3.ProjectOnPlane(root.TransformDirection(pole),v).normalized;
        A.rotation=Quaternion.FromToRotation(B.position-A.position,elbow-A.position)*A.rotation;
        B.rotation=Quaternion.FromToRotation(C.position-B.position,t-B.position)*B.rotation;
    }
    static float Ease(float a,float b,float q){float x=Clamp01((q-a)/(b-a));return x*x*(3-2*x);}
    static float Bell(float q,float c,float width){float x=(q-c)/width;return Exp(-x*x);}
    static float Beat(float a,float b,float c,float d,float t)=>Ease(a,b,t)-Ease(c,d,t);
    void Director(float time,float cue){
        float t=cue>=0?cue:Repeat(time+1.7f,9.4f);
        float idle=Sin(time*2.26f)+.32f*Sin(time*4.7f+2);
        float eyes=Beat(.19f,.28f,2.35f,2.44f,t)+Beat(3.27f,3.39f,5.08f,5.35f,t);
        float check=Beat(.36f,.95f,2.39f,2.89f,t);
        float focus=Beat(3.38f,3.85f,5.33f,6.7f,t);
        float dip=Bell(t,3.91f,.49f)+.36f*Bell(t,2.1f,.55f);
        float push=Beat(3.36f,4.1f,5.95f,7.2f,t);
        float load=Beat(1.22f,2.04f,3.17f,3.97f,t);
        float nod=Bell(t,3.14f,.135f)-.32f*Bell(t,3.34f,.14f);
        float shift=-.053f*load+.083f*push+.009f*idle;
        bones[sacrum].localPosition=rest[sacrum]+V(shift,-.037f-.035f*dip-.011f*load,.031f*dip+.007f*idle);
        Rotate(sacrum,1.8f*dip,5*check+6*push,-2.2f*load+1.3f*push);
        Rotate(waist,2.2f+8*dip+1.2f*idle,8*push+5*check-4*load,3.1f*load-5*push);
        Rotate(thorax,2*idle+4*Bell(t,3.61f,.24f),11*push+5*check-6*load,3.4f*load-5.1f*push);
        Rotate(neck,-6-3*load-6*dip+6*nod,24*check+18*focus+5*load-4*push,-2.7f*load+3.4f*focus);
        Rotate(occiput,-2+3*nod-1.4f*idle,7*check+4*load+7*focus,1.7f*idle);
        portrait.Act(.19f*Bell(t,3.79f,.17f),Bell(t,2.57f,.064f)+Bell(t,4.66f,.067f),Clamp(eyes-.4f*check-.62f*focus,-1,1),.35f+.46f*load);
        for(int i=0;i<2;i++){
           float s=i==0?-1:1,u=t-(i==0?.058f:0);
           var baseAnkle=rest[leg[i,3]]+V(s*.047f,0,s*.092f);
           Plant(i,new Footfall{ankle=baseAnkle,yaw=s*11},V(s*.1f,0,1));
           float up=Beat(.82f,1.81f,3.54f,4.13f,u),start=Beat(.1f,.89f,5.44f,6.43f,u);
           float sweep=Beat(3.54f,3.99f,5.01f,5.88f,u);
           float down=Beat(3.42f,3.91f,5.28f,6.51f,u);
           float lift=up+.075f*Sin(4*u+i)*start+.09f*Bell(u,2.28f,.2f);
           float shoulder=i==1?Lerp(9,124,lift)+28*start-32*Bell(u,3.74f,.26f):Lerp(6,106,lift)+22*start;
           if(i==1)shoulder=Lerp(shoulder,69+4*idle,sweep);
           else shoulder=Lerp(shoulder,14+4*idle,down);
           float curl=-15-42*up-22*Bell(u,3.63f,.18f)+(i==1?18*sweep:0);
           var aim=i==1?17*sweep:4*down;
           Rotate(arm[i,0],-2*up,-s*(5+6*lift),s*(.127f*shoulder-3*dip));
           Rotate(arm[i,1],-16-10*lift+aim,-s*7-11*lift*s,shoulder*.873f*s);
           Rotate(arm[i,2],curl,-s*(5+10*lift),s*(7*lift-3*down));
           Rotate(arm[i,3],7*Sin(u*3.27f)+16*Bell(u,3.98f,.12f),-s*14*up,s*(9+7*push));
           for(int j=0;j<5;j++){
              float curve=(1-up)*13+6+2*idle+(i==1&&j>=2?47*sweep:0);
              if(j==0)curve*=.52f;
              Rotate(fingers[i,j,0],j==0?-20:(j-2)*6,j==0?-s*23:0,-s*curve);
              if(j>0)Rotate(fingers[i,j,1],0,0,-s*curve*.71f);
              Rotate(fingers[i,j,2],0,0,-s*curve*.45f);
           }
        }
    }
    // Distance drives the two stance intervals. Retaining only the phase and
    // velocity keeps a speed change from moving the phase origin along the deck.
    float gaitTime=float.NegativeInfinity,gaitMetres,gaitPhase,gaitLean;
    Vector3 gaitVelocity;
    struct Footfall {
        public Vector3 ankle;
        public float pitch,yaw;
    }
    static Footfall Step(float side,float phase,float stride,float contact,Vector3 direction,
                         float moving,float run,float kneel){
        float lateral=Abs(direction.x),flight=Clamp01((phase-contact)/(1-contact));
        float arch=Sin(PI*flight);
        // During stance d(offset)/d(distance) = -1. The cubic return has
        // matching velocity at toe-off and touchdown, including in reverse.
        float offset=stride*(contact*.5f-phase+flight*flight*(3-2*flight));
        float lift=(.063f+.097f*run)*arch*arch*(1+.27f*Cos(PI*flight));
        float spacing=.146f+.097f*lateral*moving;
        Vector3 pos=V(side*spacing,0,side*.027f*(1-moving))+direction*(offset*moving);
        pos.x+=side*arch*arch*(.019f+.017f*lateral)*moving;
        // Keep a boot on its own side during the closing step of a shuffle.
        pos.x=side*Max(.078f,side*pos.x);
        float toe=Ease(contact-.125f,contact+.055f,phase)*(1-Ease(.57f,.91f,flight));
        float heel=1-Ease(0,.105f,phase)+Ease(.74f,1,flight);
        float angle=((17+13*run)*toe-8*heel)*moving*direction.z+6*arch*run;
        var foot=new Footfall();
        // Right knee goes down. The ball of that foot, not the ankle, stays
        // on the deck as the sole rolls forward onto the toe.
        bool down=side>0;
        foot.pitch=Lerp(angle,down?69:0,kneel);
        foot.yaw=Lerp(side*(9-5*moving)+direction.x*moving*15,down?4:-14,kneel);
        pos=Vector3.Lerp(pos,down?V(.141f,0,-.333f):V(-.187f,0,.336f),kneel);
        float pitch=foot.pitch*Deg2Rad,co=Cos(pitch),si=Sin(pitch);
        // Distance to the sole's support plane for the actual ellipsoid
        // (19 mm half-height, 139 mm half-length, centre 54 mm forward).
        pos.y=.070f*co+.054f*si+Sqrt(.019f*.019f*co*co+.139f*.139f*si*si)
              +lift*moving*(1-kneel)+.034f*Sin(PI*kneel)*(down?1:.64f);
        foot.ankle=pos;
        return foot;
    }
    float ReachHeight(int i,Vector3 hip,Vector3 ankle){
        Vector3 a=rest[leg[i,1]],b=rest[leg[i,2]],c=rest[leg[i,3]];
        float length=(a-b).magnitude+(b-c).magnitude-.005f;
        float x=ankle.x-hip.x,z=ankle.z-hip.z;
        return ankle.y+Sqrt(Max(0,length*length-x*x-z*z))-(hip.y-rest[sacrum].y);
    }

    // A sole stays in the ship's own horizontal frame from touchdown to the
    // next lift. Work locally even when the carrier is kilometres from origin.
    // These anchors are ankle projections, not mesh or pelvis pivots.
    struct StepFrame {
        public Footfall left,right;
        public float body,shoulders,gaze,load,dip,brace,arm;
        public bool interactive;
        public Footfall Get(float s)=>s<0?left:right;
        public void Set(float s,Footfall foot){if(s<0)left=foot;else right=foot;}
    }
    static Quaternion Yaw(float degrees)=>Quaternion.Euler(0,degrees,0);
    static Vector3 Flat(Vector3 v)=>V(v.x,0,v.z);
    static float Swing(float t){
        // Smooth acceleration and braking around a broad, almost constant
        // swing speed. A short toe-off/landing interval is vertical only.
        float u=Clamp01((t-.054f)/.892f);
        const float edge=.27f;
        if(u<edge)return edge*RunIn(u/edge-.5f)/(1-edge);
        if(u>1-edge)return 1-edge*RunIn((1-u)/edge-.5f)/(1-edge);
        return (u-.5f*edge)/(1-edge);
    }
    static float Sole(float angle){
        // Envelope of both the rubber outsole and the leather upper.
        float s=Sin(angle*Deg2Rad),c=Cos(angle*Deg2Rad);
        return .070f*c+.054f*s+Max(.137f*Abs(s),Sqrt(.019f*.019f*c*c+.139f*.139f*s*s));
    }
    static Footfall Stand(Vector3 p,float yaw,float s,float width=.154f,float split=.018f,float turnout=8){
        return new Footfall{ankle=Flat(p)+Yaw(yaw)*V(s*width,.089f,s*split),yaw=yaw+s*turnout};
    }
    static Footfall Relative(Footfall f,Vector3 centre,float yaw){
        f.ankle=Yaw(-yaw)*(f.ankle-Flat(centre));f.yaw=Mathf.DeltaAngle(yaw,f.yaw);return f;
    }
    static Footfall Transfer(Footfall old,Footfall next,float side,float t,float lift,float sweep,float bend){
        if(t<=0)return old;
        if(t>=1)return next;
        float u=Swing(t),arch=Sin(t*PI);
        // Lift before yawing. Freeze both position and orientation before the
        // sole takes weight, so neither heel nor toe pivots on the planks.
        float yaw=old.yaw+Mathf.DeltaAngle(old.yaw,next.yaw)*u;
        Vector3 ankle=Vector3.Lerp(old.ankle,next.ankle,u);
        float arc=4*u*(1-u);
        ankle+=Yaw(yaw)*Vector3.right*(side*sweep*arc);
        float pitch=bend*arc*(.34f+1.27f*Cos(PI*t));
        ankle.y=Sole(pitch)+Lerp(old.ankle.y,next.ankle.y,u)-.089f
                +lift*arch*arch*(1+.13f*Sin(2*PI*t));
        return new Footfall{ankle=ankle,yaw=yaw,pitch=pitch};
    }
    // Unlike reaching for a control in world space, planted legs are solved
    // entirely in mannequin space. A carrier's roll cannot destabilise the IK.
    void Plant(int i,Footfall foot,Vector3 pole,float bodyYaw=0){
        int a=leg[i,1],b=leg[i,2],c=leg[i,3];
        Quaternion pelvis=bones[sacrum].localRotation;
        Vector3 H=bones[sacrum].localPosition+pelvis*(rest[a]-rest[sacrum]);
        Vector3 upper=rest[b]-rest[a],lower=rest[c]-rest[b];
        float l=upper.magnitude,r=lower.magnitude;
        Vector3 delta=foot.ankle-H;
        float d=Clamp(delta.magnitude,Abs(l-r)+.0001f,l+r-.0001f);
        Vector3 axis=delta.normalized;
        float along=(l*l-r*r+d*d)/(2*d);
        Quaternion track=Yaw(bodyYaw+.51f*Mathf.DeltaAngle(bodyYaw,foot.yaw));
        Vector3 bend=Vector3.ProjectOnPlane(track*pole,axis).normalized;
        Vector3 HK=axis*along+bend*Sqrt(Max(0,l*l-along*along));
        Quaternion thigh=Quaternion.FromToRotation(track*upper,HK)*track;
        Quaternion shin=Quaternion.FromToRotation(track*lower,delta-HK)*track;
        bones[a].localRotation=Quaternion.Inverse(pelvis)*thigh;
        bones[b].localRotation=Quaternion.Inverse(thigh)*shin;
        bones[c].localRotation=Quaternion.Inverse(shin)*Quaternion.Euler(foot.pitch,foot.yaw,0);
    }
    static float Bearing(Footfall f,float s)=>f.yaw-8*s;

    // Evaluate a finite sequence from its authored endpoints. The result is
    // independent of the previous frame, shutter sample order, cuts or seeks.
    static void Face(ref StepFrame frame,float t,float start,float beat,float from,float to,int count){
        if(t<start-beat*.34f)return;
        if(t>=start+beat*(count+.27f)){
            frame.left=Stand(Vector3.zero,to,-1);frame.right=Stand(Vector3.zero,to,1);
            frame.body=to;return;
        }
        float p=(t-start)/beat,sign=Sign(to-from);
        for(int j=0;j<count;j++){
            float u=p-j;
            if(u<-.34f)break;
            float side=(j&1)==0?sign:-sign;
            float angle=Lerp(from,to,(j+1f)/(count-1));
            var next=Stand(Vector3.zero,angle,side);
            float swing=(u-.078f)/.831f;
            var old=frame.Get(side);
            var step=Transfer(old,next,side,swing,.051f+.009f*Sin(1.27f*j+beat*28),.022f,6.1f);
            frame.Set(side,step);
            float load=Beat(-.34f,.104f,.76f,1.27f,u);
            frame.load-=side*load;
            frame.dip+=.011f*load*(.6f+.4f*Cos(2*PI*Clamp01(u)));
            frame.arm+=side*.37f*load;
        }
        float centre=(Bearing(frame.left,-1)+Bearing(frame.right,1))*.5f;
        float arc=Lerp(from,to,Ease(.085f,count-.06f,p));
        frame.body=Lerp(centre,arc,.76f);
    }
    static float RunIn(float q){
        if(q<=-.5f)return 0;
        if(q>=.5f)return q;
        float u=q+.5f;return u*u*u*(1-.5f*u);
    }
    static Vector3 LeaveStation(ref StepFrame frame,float q,float anchorX,out float cycle,out float pace){
        // Eleven placements followed by a gathering step. Both the centre of
        // mass and the alternating landing points end exactly 5.43 m away.
        const float beat=.421f,spacing=5.43f/11,heading=-30;
        float p=(q-164.31f)/beat;
        float d=spacing*(RunIn(p-.5f)-RunIn(p-11.5f));
        Vector3 axis=Yaw(heading)*Vector3.forward;
        pace=Ease(0,1,p)*(1-Ease(11,12,p));
        cycle=(p-1)*PI;
        for(int j=0;j<12;j++){
            float t=p-j;
            if(t<-.26f)break;
            float s=(j&1)==0?-1:1;
            float u=(t-.021f)/.951f;
            var next=Stand(axis*(spacing*Min(11,j+1)),heading,s,j>=10?.154f:.124f,j>=10?.018f:0,j>=10?8:4);
            // The exit path crosses the two starboard catapult runners.
            // Match the contact patch to the tops of the rails modelled in
            // carriers.js (deck +.063), then step clear of the raised slot.
            if(j>=6&&j<=9){
                float rail=10.63f+(j<8?.264f:-.264f);
                Vector3 patch=Yaw(next.yaw)*V(s*.005f,0,.054f);
                next.ankle.x=rail-anchorX-patch.x;
                next.ankle.y+=.063f;
            }
            frame.Set(s,Transfer(frame.Get(s),next,s,u,j>=6?.103f:.074f,.014f,13));
            frame.load-=s*.71f*Beat(-.26f,.174f,.7f,1.18f,t);
        }
        frame.dip-=.051f*Beat(6.20f,7.81f,10.1f,11.81f,p);
        return d*axis;
    }
    public void PassingCrew(int station,float q,Vector3 anchor,float[] clearBow){
        float side=station==4?-1:1,baseYaw=-side*161,now=q+1.93f*station;
        float lane=(131.26f-anchor.z)/31;
        int n=0;
        while(n+1<clearBow.Length&&q>clearBow[n]+4.8f-lane)n++;
        bool last=n+1==clearBow.Length;
        float id=station*2.172f+n*1.86f;
        float response=(station==4?-.083f:station==5?.126f:.047f)+.093f*Sin(id);
        float pass=q-clearBow[n]+lane,t=pass-response;
        float watch=baseYaw+side*(77+6*Cos(1.38f*id));
        float beat=(station==4?.408f:station==5?.451f:.389f)+.027f*Sin(id+1.04f);
        float begin=.39f-4*beat;
        float look=baseYaw+side*116,shoulder=baseYaw+side*96;
        float headGoal=Lerp(baseYaw,look,Ease(begin-.63f,-.11f,t));
        float chestGoal=Lerp(baseYaw,shoulder,Ease(begin-.38f,.12f,t));
        StepFrame frame=new StepFrame{left=Stand(Vector3.zero,baseYaw,-1),right=Stand(Vector3.zero,baseYaw,1),body=baseYaw};
        Face(ref frame,t,begin,beat,baseYaw,watch,4);
        if(!last){
            float returnAt=1.27f+.18f*Cos(id*1.17f);
            float period=.473f+.038f*Sin(1.71f*id);
            headGoal=Lerp(headGoal,baseYaw,Ease(returnAt-.54f,returnAt+1.34f,t));
            chestGoal=Lerp(chestGoal,baseYaw,Ease(returnAt-.32f,returnAt+1.54f,t));
            Face(ref frame,t,returnAt,period,watch,baseYaw,4);
        }else{
            // The last aircraft clears the deck. Follow through towards the
            // exit rather than winding back to the original watch position.
            float start=station==7?163.31f:station==4?162.41f:163.06f;
            int count=station==7?2:station==4?5:3;
            float period=station==7?.404f:.459f;
            headGoal=Lerp(headGoal,-30,Ease(start-.39f,start+(count-.67f)*period,q));
            chestGoal=Lerp(chestGoal,-30,Ease(start-.23f,start+(count-.32f)*period,q));
            Face(ref frame,q,start,period,watch,-30,count);
        }
        float phase=0,pace=0;
        Vector3 shift=Vector3.zero;
        if(station==7&&q>=164.18f)shift=LeaveStation(ref frame,q,anchor.x,out phase,out pace);
        float brace=Beat(-.43f,.12f,.49f,1.53f,pass);
        frame.brace=brace;
        frame.shoulders=Clamp(chestGoal-frame.body,-34,34);
        frame.gaze=Clamp(headGoal-frame.body-frame.shoulders,-46,46);
        var tr=obj.transform;
        tr.localPosition=anchor+shift;tr.localRotation=Yaw(frame.body);
        frame.left=Relative(frame.left,shift,frame.body);
        frame.right=Relative(frame.right,shift,frame.body);
        frame.body=0;
        gaitTime=float.NegativeInfinity;
        Perform(now,phase,Vector3.forward,pace,0,-side*brace*.47f,4*Sin(now*.83f)-6*brace,0,frame);
    }


    public void Walk(float seconds,float distanceWalked,float forwardSpeed,float strafeSpeed,
                     float lean,float lookPitch,float work){
        float dt=seconds-gaitTime,ds=distanceWalked-gaitMetres;
        bool reset=dt<0||dt>.6f||ds<-.0001f||ds>3.3f;
        var input=V(strafeSpeed,0,forwardSpeed);
        float follow=reset?1:1-Exp(-17*Max(dt,0));
        gaitVelocity=Vector3.Lerp(gaitVelocity,input,follow);
        gaitLean=Lerp(gaitLean,Clamp(lean,-1,1),follow);
        float speed=gaitVelocity.magnitude;
        Vector3 dir=speed>.001f?gaitVelocity/speed:Vector3.zero;
        float lateral=Abs(dir.x),run=Ease(1.65f,3.7f,speed);
        float moving=Ease(.02f,.69f,speed),k=Ease(0,1,work);
        float stride=Lerp(.64f+.56f*Ease(.12f,1.65f,speed)+.57f*run,
                          .61f+.22f*Ease(.15f,1.5f,speed)+.41f*run,lateral*lateral);
        // Across the deck a foot has less room to travel on the inside.
        // Shorten its support interval before it crosses the opposite boot.
        float contact=Lerp(.556f,.338f,run)-.065f*lateral;
        contact=Min(contact,(.122f+.194f*lateral)/Max(.01f,stride*lateral));
        float metresPerCycle=stride*Max(.084f,moving);
        gaitPhase=Repeat(reset?distanceWalked/metresPerCycle:gaitPhase+Max(0,ds)/metresPerCycle,1);
        gaitTime=seconds;gaitMetres=distanceWalked;
        StepFrame frame=new StepFrame{
            left=Step(-1,gaitPhase,stride,contact,dir,moving,run,k),
            right=Step(1,Repeat(gaitPhase+.5f,1),stride,contact,dir,moving,run,k)};
        Locomote(ref frame,seconds,dt,reset,ds,forwardSpeed,strafeSpeed,k);
        Perform(seconds,gaitPhase*2*PI,dir,moving,run,gaitLean,lookPitch,k,frame);
    }

    // Interactive locomotion. The caller retains the requested root transform
    // and camera heading. This second, deck-space pair of feet is allowed to
    // lag it: the support foot never uses the current transform as its anchor.
    struct Boot {
        public Footfall from,to;
        public float begin,land,lift,sweep,bend,horizon,heading;
        public bool busy;
        public void Finish(float time){
            if(!busy||time<land)return;
            from=to;busy=false;
        }
        public float U(float time)=>busy?Clamp01((time-begin)/(land-begin)):0;
        public Footfall At(float now,float side)=>busy?
            Transfer(from,to,side,U(now),lift,sweep,bend):from;
    }
    struct Walking {
        public Transform deck;
        public Boot left,right;
        public StepFrame repeat;
        public float lastWork;
        public Vector3 previous,correction;
        public float follow,pathRate,bearing;
        public float yaw,lastYaw,rate,next,side,lastMove,torso;
        public bool turning,travelling;
    }
    Walking walk;
    static float MidAngle(float a,float b)=>a+.5f*Mathf.DeltaAngle(a,b);
    static float Direction(Quaternion rotation){
        var v=rotation*Vector3.forward;return Atan2(v.x,v.z)*Rad2Deg;
    }
    static void Separate(ref Footfall boot,Footfall support,float side){
        Vector3 axis=Yaw(MidAngle(boot.yaw,support.yaw))*Vector3.right;
        float want=.165f+.139f*Abs(Sin(Mathf.DeltaAngle(boot.yaw,support.yaw)*Deg2Rad));
        float room=side*Vector3.Dot(boot.ankle-support.ankle,axis);
        if(room<want)boot.ankle+=side*(want-room)*axis;
    }
    static void Load(ref StepFrame f,ref Boot b,float time,float side,bool mobile){
        if(!b.busy)return;
        float u=b.U(time);
        float pressure=Beat(0,.27f,.67f,1,u);
        f.load-=side*pressure*(mobile?.41f:.91f);
        if(!mobile){
            f.dip+=.009f*pressure;
            f.arm+=side*pressure*.29f;
        }
    }
    static Footfall WorkFoot(Footfall posed,Footfall walking,float k,float yaw){
        if(k<.0001f)return walking;
        // The old pose includes an authored lifting arc and sole contact
        // during a descent to one knee. Keep that transition exactly.
        float sign=posed.ankle.x<0?-1:1;
        Footfall rest=Stand(Vector3.zero,0,sign,.146f,.027f,9);
        var basis=Yaw(yaw);
        posed.ankle=basis*posed.ankle+(walking.ankle-basis*rest.ankle)*(1-k);
        posed.yaw+=yaw;
        posed.yaw+=Mathf.DeltaAngle(rest.yaw+yaw,walking.yaw)*(1-k);
        posed.pitch+=walking.pitch*(1-k);
        return posed;
    }
    void Locomote(ref StepFrame f,float time,float dt,bool reset,float ds,float forward,float strafe,float kneel){
        var tr=obj.transform;var deck=tr.parent;
        Vector3 at=Flat(tr.localPosition);
        float desired=Direction(tr.localRotation);
        Vector3 delta=at-walk.previous;
        if(reset||walk.deck!=deck||delta.sqrMagnitude>1.31f){
            walk=new Walking{deck=deck,yaw=desired,torso=desired,lastYaw=desired,previous=at,next=time,
                lastMove=time-1,side=1};
            walk.left.from=Stand(at,desired,-1);
            walk.right.from=Stand(at,desired,1);
            delta=Vector3.zero;dt=0;
        }
        dt=Max(0,dt);
        float turn=Mathf.DeltaAngle(walk.lastYaw,desired);
        bool moves=dt>0&&delta.sqrMagnitude>1e-11f;
        if(!reset&&dt==0&&Abs(turn)<.0001f&&delta.sqrMagnitude<1e-11f&&walk.lastWork==kneel){
            walk.follow=0;f=walk.repeat;return;
        }
        walk.lastWork=kneel;
        // Existing portrait and equipment previews may animate in place,
        // with only a distance accumulator and no moving scene transform.
        if(!deck&&!moves&&Abs(turn)<.001f&&time-walk.lastMove>.35f&&!walk.turning&&
           (ds>.00001f||reset&&(Abs(forward)+Abs(strafe)>.1f))){
            walk.previous=at;walk.lastYaw=desired;
            walk.repeat=f;return;
        }
        Vector3 v=moves?Vector3.ClampMagnitude(delta/dt,5.5f):Vector3.zero;
        float speed=v.magnitude;
        float bearing=Atan2(v.x,v.z)*Rad2Deg;
        float pathDelta=walk.travelling?Mathf.DeltaAngle(walk.bearing,bearing):0;
        walk.bearing=bearing;
        walk.pathRate=dt>0?Lerp(walk.pathRate,Clamp(pathDelta/dt,-340,340),1-Exp(-dt*15)):0;
        if(dt>0)walk.rate=Lerp(walk.rate,Clamp(turn/dt,-340,340),1-Exp(-dt*14));
        walk.previous=at;walk.lastYaw=desired;
        walk.left.Finish(time);walk.right.Finish(time);
        bool translating=speed>.045f;
        if(translating)walk.lastMove=time;
        float lateral=Abs(strafe)/Max(.2f,Sqrt(forward*forward+strafe*strafe));
        float run=Ease(1.68f,3.61f,speed);
        float lead=Atan2(strafe,Max(.34f,Abs(forward)))*Rad2Deg*Ease(.51f,2.7f,speed)*.69f;
        float facing=desired+lead;
        float period=Lerp(.48f,.34f,Ease(.42f,1.92f,speed))-.123f*run-.103f*lateral*(1-.76f*run);
        period=Min(period,.78f/Max(.01f,speed));
        period=Min(period,Max(.154f,45f/Max(12,Max(Abs(walk.rate),Abs(walk.pathRate)))));
        float width=.14f+.109f*lateral*(1-.46f*run);
        float yawError=Mathf.DeltaAngle(walk.yaw,facing);
        float errL=Abs(Mathf.DeltaAngle(Bearing(walk.left.to,-1),facing));
        float errR=Abs(Mathf.DeltaAngle(Bearing(walk.right.to,1),facing));
        if(!walk.left.busy)errL=Abs(Mathf.DeltaAngle(Bearing(walk.left.from,-1),facing));
        if(!walk.right.busy)errR=Abs(Mathf.DeltaAngle(Bearing(walk.right.from,1),facing));
        float left=(Stand(at,facing,-1).ankle-walk.left.from.ankle).magnitude;
        float right=(Stand(at,facing,1).ankle-walk.right.from.ankle).magnitude;
        if(kneel>.07f&&!translating)walk.turning=false;
        else if(!translating&&!walk.left.busy&&!walk.right.busy){
            if(!walk.turning&&(Abs(yawError)>15||Max(left,right)>.071f)){
                walk.turning=true;
                walk.side=Abs(yawError)>15?Sign(yawError):left>right?-1:1;
                walk.next=time;
            }
            if(walk.turning){
                if(Max(errL,errR)<7.5f&&Max(left,right)<.042f)walk.turning=false;
                else if(errL+left*77>errR+right*77+6)walk.side=-1;
                else if(errR+right*77>errL+left*77+6)walk.side=1;
            }
        }
        bool first=translating&&!walk.travelling;
        if(first){
            walk.turning=false;walk.next=time;
            walk.side=Abs(strafe)>.18f?Sign(strafe):left>right?-1:1;
            if(walk.left.busy)walk.side=1;
            if(walk.right.busy)walk.side=-1;
        }
        walk.travelling=translating;
        // A running step may start shortly before the other foot lands.
        // At walking pace, keep a short two-foot weight transfer.
        float side=walk.side;
        ref Boot next=ref (side<0?ref walk.left:ref walk.right);
        ref Boot other=ref (side<0?ref walk.right:ref walk.left);
        float lag=Vector3.Dot(at+Yaw(walk.yaw)*Vector3.right*(side*.132f)-next.from.ankle,v.normalized);
        bool urgent=translating&&lag>.205f;
        bool ready=!other.busy||translating&&run>.13f&&other.U(time)>(urgent?.48f:.59f);
        if((translating||walk.turning)&&!next.busy&&ready&&(time>=walk.next||urgent)){
            float beat=translating?period:.323f;
            if(first)beat=Min(beat*.69f,.344f/Max(.15f,speed));
            float duration=translating?beat*Lerp(.89f,1.29f,run):.315f;
            float horizon=translating?duration+.5f*Max(.12f,2*period-duration):0;
            Footfall support=other.busy?other.to:other.from;
            float anchor=Bearing(support,-side);
            float heading=anchor+Clamp(Mathf.DeltaAngle(anchor,facing+walk.rate*Min(.21f,beat*.54f)),-58,58);
            float start=Min(time,Max(time-dt*.82f,walk.next));
            next.begin=start;next.land=start+duration;next.busy=true;
            next.lift=translating?.069f+.074f*run:.058f;
            next.sweep=translating?.019f:.023f;
            next.bend=translating?12f+run*4:6;
            next.heading=heading;next.horizon=horizon;
            next.to=Stand(at+Along(v,horizon-(time-start),walk.pathRate),heading,side,translating?width:.154f,translating?0:.018f,translating?5:8);
            Separate(ref next.to,support,side);
            walk.side=-side;walk.next=start+beat;
        }
        // Only steer a shoe before the landing phase, never its planted
        // partner. This also responds to a sudden stop or backpedal.
        for(int j=0;j<2;j++){
            ref Boot moving=ref (j==0?ref walk.left:ref walk.right);
            if(!moving.busy||moving.horizon<=0)continue;
            float u=moving.U(time);if(u>=.71f)continue;
            float sign=j==0?-1:1;
            Boot stationary=j==0?walk.right:walk.left;
            Footfall support=stationary.busy?stationary.to:stationary.from;
            float heading=moving.heading+Clamp(Mathf.DeltaAngle(moving.heading,facing),-23,23);
            var goal=Stand(at+Along(v,Max(0,moving.horizon+moving.begin-time),walk.pathRate),heading,sign,width,0,5);
            Separate(ref goal,support,sign);
            float follow=(1-Exp(-21*dt))*(1-Ease(.31f,.71f,u));
            moving.to.ankle=Vector3.Lerp(moving.to.ankle,goal.ankle,follow);
            moving.to.yaw+=Mathf.DeltaAngle(moving.to.yaw,goal.yaw)*follow;
        }
        var l=walk.left.At(time,-1);var r=walk.right.At(time,1);
        ClearBoots(ref l,ref r);
        float weight=MidAngle(l.yaw,r.yaw);
        walk.yaw+=Mathf.DeltaAngle(walk.yaw,weight)*(1-Exp(-dt*28));
        walk.torso+=Mathf.DeltaAngle(walk.torso,desired)*(1-Exp(-dt*10));
        walk.follow=1-Exp(-dt*12);
        f.interactive=kneel<.03f;
        f.body=Mathf.DeltaAngle(desired,walk.yaw);
        f.shoulders=Clamp(Mathf.DeltaAngle(walk.yaw,walk.torso),-30,30);
        f.gaze=Clamp(Mathf.DeltaAngle(walk.yaw+f.shoulders,desired),-49,49);
        Load(ref f,ref walk.left,time,-1,translating);
        Load(ref f,ref walk.right,time,1,translating);
        f.left=WorkFoot(f.left,Relative(l,at,desired),kneel,f.body);
        f.right=WorkFoot(f.right,Relative(r,at,desired),kneel,f.body);
        walk.repeat=f;
    }


    void ReachCentre(ref Vector3 root,Quaternion hip,Footfall left,Footfall right){
        // During a change of pace, the body can lag the requested location for
        // a fraction of a stride. Keep the planted shoes fixed and distribute
        // the reach across the two legs, including any airborne clearance.
        Vector3 l=Flat(left.ankle-hip*(rest[leg[0,1]]-rest[sacrum]));
        Vector3 r=Flat(right.ankle-hip*(rest[leg[1,1]]-rest[sacrum]));
        float a=.316f+Max(0,left.ankle.y-.089f),b=.316f+Max(0,right.ankle.y-.089f);
        Vector3 c=Flat(root);
        if((l-r).sqrMagnitude>(a+b)*(a+b)){
            c=Vector3.Lerp(l,r,a/(a+b));
        }else{
            for(int i=0;i<3;i++){
                c=l+Vector3.ClampMagnitude(c-l,a);
                c=r+Vector3.ClampMagnitude(c-r,b);
            }
        }
        Vector3 correction=Yaw(walk.lastYaw)*(c-Flat(root));
        walk.correction=Vector3.Lerp(walk.correction,correction,walk.follow);
        c=Flat(root)+Yaw(-walk.lastYaw)*walk.correction;
        // Filter the release of pressure, then apply a looser hard bound.
        // A hard acceleration cannot force a support heel to slide.
        float ra=a+.097f,rb=b+.097f;
        if((l-r).sqrMagnitude>=(ra+rb)*(ra+rb))c=Vector3.Lerp(l,r,ra/(ra+rb));
        else for(int j=0;j<2;j++){
            c=l+Vector3.ClampMagnitude(c-l,ra);
            c=r+Vector3.ClampMagnitude(c-r,rb);
        }
        root.x=c.x;root.z=c.z;
    }


    static Vector3 Along(Vector3 velocity,float horizon,float rate){
        float a=.5f*rate*horizon;
        float b=a*Deg2Rad;
        return Yaw(a)*velocity*(horizon*(Abs(b)<.001f?1:Sin(b)/b));
    }
    static void ClearBoots(ref Footfall left,ref Footfall right){
        // Even an abrupt reversal cannot drag a planted boot out of the way.
        // Adjust the lighter shoe in the air, using projected sole dimensions.
        float a=Ease(.00065f,.007f,left.ankle.y-Sole(left.pitch));
        float b=Ease(.00065f,.007f,right.ankle.y-Sole(right.pitch));
        if(a+b<.0001f)return;
        Vector3 axis=Yaw(MidAngle(left.yaw,right.yaw))*Vector3.right;
        float d=Abs(Mathf.DeltaAngle(left.yaw,right.yaw))*Deg2Rad*.5f;
        float gap=Vector3.Dot(right.ankle-left.ankle,axis);
        float outwards=.014f+.129f*Cos(d)+.282f*Sin(d)-gap;
        if(outwards<=0)return;
        Vector3 n=axis*(outwards/Max(1,a+b));
        left.ankle-=n*a;right.ankle+=n*b;
    }

    void Perform(float t,float p,Vector3 dir,float moving,float run,float lean,float lookPitch,float k,StepFrame frame){
        float cycle=Cos(p),step=Sin(p),lateral=Abs(dir.x);
        float live=moving*(1-k),bank=lean*(1-.84f*k);
        float breath=Sin(t*2.24f)+.21f*Sin(t*3.13f+.74f);
        float gust=Sin(t*1.26f+.3f)+.31f*Sin(t*2.53f);
        float wrench=Sin(t*6.8f+.37f*Sin(t*2.13f));
        float push=Sin(t*3.4f+.31f),effort=k*(.65f*wrench+.35f*push);
        Footfall left=frame.left,right=frame.right;

        float sway=frame.interactive?frame.load*(1+.39f*live):-.51f*step*live+frame.load;
        float travel=cycle*live*dir.z+frame.arm;
        if(frame.interactive){
            cycle=Clamp((left.ankle.z-right.ankle.z)/(.48f+.155f*run),-1,1);
            travel=cycle*live+frame.arm;
            step=-frame.load;
        }
        float twist=6.4f*travel+5.2f*live*dir.x+3.1f*bank;
        float hipPitch=2+3.5f*live+2.7f*run*live+5*k;
        float hipRoll=2.6f*sway-2*bank-1.2f*k;
        Quaternion pelvis=Yaw(frame.body)*Quaternion.Euler(hipPitch,twist,hipRoll);
        Vector3 root=rest[sacrum]+V(.029f*sway+.024f*bank+.007f*gust*(1-live),
            -.025f-(.025f-.006f*run+.013f*lateral)*live-.022f*live*(2*cycle*cycle-1)+.0026f*breath,.012f*live*dir.z);
        root=Vector3.Lerp(root,V(-.026f,.525f+.003f*push,-.079f+.006f*wrench),k);
        root+=V(.041f*frame.load,-frame.dip-.023f*frame.brace,0);
        root=Yaw(frame.body)*root;
        if(frame.interactive)ReachCentre(ref root,pelvis,left,right);
        // Lower the pelvis before the two-link solve. This prevents the
        // trailing heel from skating when a boot is close to full extension.
        float maxHeight=float.PositiveInfinity;
        for(int i=0;i<2;i++){
            Vector3 hip=root+pelvis*(rest[leg[i,1]]-rest[sacrum]);
            hip.y+=rest[sacrum].y-root.y;
            maxHeight=Min(maxHeight,ReachHeight(i,hip,i==0?left.ankle:right.ankle));
        }
        float diff=root.y-maxHeight;
        root.y-=.5f*(diff+Sqrt(diff*diff+.00031f));
        bones[sacrum].localPosition=root;bones[sacrum].localRotation=pelvis;

        float down=Clamp(lookPitch,-48,68);
        float bend=7.2f*frame.brace+Lerp(3.1f+5.3f*live+4*run*live+.78f*gust+down*.125f,32,k)+2*effort;
        float shoulderTurn=frame.shoulders-13.3f*travel+6.3f*bank+2.7f*effort;
        float roll=-6*bank-2.7f*dir.x*live-1.55f*sway;
        Rotate(waist,bend*.59f,shoulderTurn*.46f,roll*.68f);
        Rotate(thorax,bend*.41f+breath*.68f,shoulderTurn*.54f+1.15f*gust,roll*.32f);
        float gaze=Lerp(down,56+2*wrench,k)-hipPitch-bend;
        float headTurn=Clamp(frame.gaze+10*bank+7*dir.x*live-shoulderTurn+frame.shoulders-twist+2.33f*gust,-54,54);
        Rotate(neck,gaze*.64f+.74f*step*live,headTurn*.71f,-.43f*(hipRoll+roll));
        Rotate(occiput,gaze*.36f-.68f*breath,headTurn*.29f+1.1f*effort,-.31f*(hipRoll+roll));
        Rotate(lowerJaw,.35f+.33f*breath+.81f*run+.63f*effort,0,0);
        if(portrait!=null&&portrait.skin.isVisible){
            float blink=Repeat(t+.39f*style,4.61f);
            portrait.Act(.027f+.11f*run+.047f*effort,Bell(blink,1.52f,.069f),
                         .27f*gust+.21f*bank,.24f+.21f*live+.27f*k);
        }
        var rig=obj.transform;
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            var foot=i==0?left:right;
            var pole=V(side*(.16f+.13f*lateral*live)+.23f*live*dir.x,0,1);
            pole=Vector3.Lerp(pole,i==0?V(-.21f,.17f,1):V(.05f,-.74f,.68f),k);
            Plant(i,foot,pole,frame.body);

            // Counter-swing the shoulder girdle and keep elbows flexed on
            // the run. An arm further out on the windward side balances a turn.
            float swing=-side*travel;
            float abduct=2+5.7f*frame.brace+5*lateral*live+Max(0,-side*bank)*8+1.1f*gust+4*k;
            Rotate(arm[i,0],-1.3f*live,-side*(1.5f+2*k),side*(.22f*abduct+2*run*live));
            Rotate(arm[i,1],2+21*swing+12*run*swing+6*run*live,
                   -side*(4+6*run*live),side*abduct*.78f+5*dir.x*step*live);
            Rotate(arm[i,2],-7-14*frame.brace-13*live-39*run*live+8*swing+1.35f*breath,-side*4,0);
            Rotate(arm[i,3],-2+3*step*live,-side*4,side*6);
            if(k>0){
                int a=arm[i,1],b=arm[i,2],c=arm[i,3];
                Quaternion upper=bones[a].localRotation,fore=bones[b].localRotation;
                var goal=i==0?V(-.126f,.514f+.008f*push,.502f):
                               V(.084f+.026f*wrench,.491f+.027f*push,.478f+.039f*wrench);
                Pin(a,b,c,goal,V(side*.74f,-.4f,-.92f));
                bones[a].localRotation=Quaternion.Slerp(upper,bones[a].localRotation,k);
                bones[b].localRotation=Quaternion.Slerp(fore,bones[b].localRotation,k);
                var tool=Quaternion.Euler(i==0?-29:-40+9*push,-side*14,side*(21+(i==1?23*wrench:2*push)));
                bones[c].rotation=Quaternion.Slerp(bones[c].rotation,rig.rotation*tool,k);
            }
            for(int j=0;j<5;j++){
                float curl=Lerp(19+8*live+8*run+1.9f*breath,i==0?14:46+6*wrench,k);
                if(j==0)curl*=.52f;
                Rotate(fingers[i,j,0],j==0?-21:(j-2.26f)*(2.1f+k),j==0?-side*23:0,-side*curl);
                if(j>0)Rotate(fingers[i,j,1],0,0,-side*curl*.72f);
                Rotate(fingers[i,j,2],0,0,-side*curl*.49f);
            }
        }
        Folds();
    }
    public void Fly(float t,float roll,float pitch,float rudder,bool rear){
        Body(t,-1);
        float l=Clamp(roll,-1,1),p=Clamp(pitch,-1,1),r=Clamp(rudder,-1,1);
        float scan=Beat(1.16f,1.7f,3.17f,4.1f,Repeat(t,9.7f))-Beat(5.87f,6.41f,7.8f,8.32f,Repeat(t,9.7f));
        float jitter=.29f*Sin(17*t)+.13f*Cos(24.5f*t);
        Rotate(waist,1.6f-2.5f*p+1.5f*Sin(t*2),5.7f*scan+1.3f*l,-2*l+.75f*Sin(t));
        Rotate(thorax,1.4f*Sin(t*1.73f)+jitter,4*scan+2*r,-4*l);
        Rotate(neck,-6-4*p+(rear?-4:0),23*scan+11*l+3*Sin(t),4.8f*l+1.9f*Sin(2*t));
        Rotate(occiput,-1.1f-2*p+jitter,4*scan+1.4f*Sin(t*2.4f),l*3);
        for(int j=0;j<2;j++){
           var handTarget=j==1?V(.079f+.075f*l,.816f,.314f-.057f*p):V(-.18f,.775f+.01f*Sin(t*1.1f),.236f+.024f*p);
           if(rear)handTarget=V(j==0?-.158f:.158f,.854f,.26f);
           Pin(arm[j,1],arm[j,2],arm[j,3],handTarget,V(j==0?-.42f:.42f,-1,-.57f));
           Rotate(arm[j,3],-12+4*p,3*l,j==1?-6:7);
           Rotate(leg[j,2],79+(j==0?1:-1)*5*r,0,0);
        }
        Folds();
    }
    public void Pose(float time,float cue=-1){Body(time,cue);Folds();}
    void Body(float time,float cue){
        gaitTime=float.NegativeInfinity;
        if(style==0){Director(time,cue);return;}
        float breathe=Mathf.Sin(time*2.59f),sway=Mathf.Sin(time*1.37f);
        float work=.5f+.5f*Mathf.Sin(time*1.65f);
        bool sit=style==3;
        Rotate(sacrum,0,0,0);
        if(portrait!=null&&portrait.skin.isVisible){
           float t=Mathf.Repeat(time+style*.527f,3.9f);
           portrait.Act(0,Mathf.Exp(-620*(t-.9f)*(t-.9f)),.5f*sway,.22f+work*.32f);
        }
        float phase=Repeat(time+style*.72f,11.73f);
        float watch=Beat(.63f,1.27f,2.85f,3.59f,phase)-.88f*Beat(5.68f,6.4f,7.65f,8.23f,phase);
        float lean=Beat(.91f,1.84f,2.72f,3.68f,phase)-Beat(5.9f,6.89f,7.55f,8.62f,phase);
        float effort=Bell(phase,4.41f,.64f)+.8f*Bell(phase,9.08f,.75f);
        bones[sacrum].localPosition=rest[sacrum]+V(sit?0:.045f*lean,sit?-.396f:-.018f-.032f*effort,0);
        Rotate(waist,style==1?7+work*8+13*effort:style==2?4+5*effort:-1+2*effort,3*sway+8*lean,2.5f*lean);
        Rotate(thorax,1.2f*breathe,1.6f*sway+5*lean,-2*lean);
        Rotate(neck,(style==1?11:style==2?-11:-3)+5*effort,6*sway+26*watch,1.5f*breathe-1.6f*lean);
        Rotate(occiput,1.4f*sway+4*Bell(phase,3.82f,.22f),3*breathe+6*watch,1.3f*lean);
        Rotate(lowerJaw,.4f+.4f*breathe,0,0);
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            float shoulder,abduction,elbow,handAngle;
            if(style==1){
                shoulder=-15+work*11;abduction=4+2*sway;
                elbow=-53-21*work+32*effort;handAngle=-10+8*lean;
            }else if(style==2){
                shoulder=i==0?-32:-13;abduction=i==0?11:7;
                elbow=i==0?-81:-27;handAngle=-12;
            }else{
                shoulder=i==0?-21:-31;abduction=3;elbow=-43+work*6;handAngle=-8;
            }
            Rotate(arm[i,0],0,0,s*abduction*.116f);
            Rotate(arm[i,1],shoulder,-s*7,abduction*.884f*s);
            Rotate(arm[i,2],elbow,-s*5,0);
            Rotate(arm[i,3],handAngle,0,s*6);
            Rotate(leg[i,1],sit?-85:0,0,s*(sit?1:0));
            Rotate(leg[i,2],sit?84:0,0,0);
            Rotate(leg[i,3],0,s*(sit?3:8),0);
            if(!sit)Plant(i,new Footfall{ankle=rest[leg[i,3]]+V(.025f*s,0,.051f*s),yaw=s*9},V(.1f*s,0,1));
            for(int j=0;j<5;j++){
                float curve=style==0?4+2*breathe:style==1?22+8*work:style==3?43:32;
                if(j==0)curve*=.53f;
                float spread=j==0?-19:style==0?(j-2.4f)*6:(j-2.2f)*2;
                Rotate(fingers[i,j,0],spread,j==0?-s*21:0,-s*curve);
                if(j!=0)Rotate(fingers[i,j,1],0,0,-s*curve*.72f);
                Rotate(fingers[i,j,2],0,0,-s*curve*.43f);
            }
        }
    }
}
