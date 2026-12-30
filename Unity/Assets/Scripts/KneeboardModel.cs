using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Camera-layer prop. All dimensions in the builder are millimetres. The exposed
// 204 x 256 mm writing surface belongs to the map renderer at local z = 0.
// Layout reference: Patriots Point, Gerald Hennesy's Corsair kneeboard.
// The sewn leather edge, fittings and cloth colours are an artistic adaptation.
public sealed class KneeboardModel
{
    public readonly GameObject root;
    readonly MeshRenderer board, trousers;
    const int Layer = 29;
    const int Hide = 0, Canvas = 1, Alloy = 2, Detail = 3;
    static Mesh boardMesh, trouserMesh;
    static readonly Material[][] palette = new Material[2][];
    int current = -1;

    public KneeboardModel()
    {
        root = new GameObject("Kneeboard") {layer = Layer};
        if (!boardMesh) boardMesh = new Builder().Board();
        if (!trouserMesh) trouserMesh = new Builder().Lap();
        board = Attach("Leather case & drawing tools",boardMesh);
        trousers = Attach("Flying suit & thigh strap",trouserMesh);
        Legs(false,false);
    }
    MeshRenderer Attach(string name,Mesh mesh)
    {
        var obj = new GameObject(name) {layer = Layer};
        obj.transform.SetParent(root.transform,false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = obj.AddComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return r;
    }
    public void Legs(bool visible,bool japanese)
    {
        trousers.enabled = visible;
        int side = japanese ? 1 : 0;
        if (side == current) return;
        var mats = palette[side];
        if (mats == null || !mats[0])
        {
            var shader = Resources.Load<Shader>("Shaders/Kneeboard");
            if (!shader) shader = Shader.Find("Unlit/Color");
            mats = palette[side] = new Material[4];
            string[] names = {"Oiled leather","Gabardine","Hardware","Lacquer and thread"};
            for (int i=0; i<4; i++)
            {
                var m = mats[i] = new Material(shader) {name="Kneeboard / "+names[i],hideFlags=HideFlags.DontSave};
                m.SetFloat("_Kind",i);
                m.SetFloat("_Japanese",side);
            }
        }
        board.sharedMaterials = trousers.sharedMaterials = mats;
        current = side;
    }

    sealed class Builder
    {
        const float Tau = PI*2;
        const int Leather = 0x69412d, Rim = 0x38251d, Welt = 0x99633d, Saddle = 0x865438;
        const int Steel = 0x909996, Blue = 0x47515a, Nickel = 0xc1c2b7, Brass = 0xb88b4d;
        const int Twill = 0x998e68, Hem = 0x71694e, Wax = 0xc2a273;
        readonly List<Vector3> v = new List<Vector3>(24576);
        readonly List<Color> colors = new List<Color>(24576);
        readonly List<int>[] idx = {new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
        static Color Dye(int c) => new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f).linear;
        int Add(Vector3 p,Color c,float ao=1)
        {
            int i=v.Count;
            v.Add(p*.001f);
            colors.Add(new Color(c.r*ao,c.g*ao,c.b*ao,1));
            return i;
        }
        void Tri(int k,int a,int b,int c)
        {
            var t=idx[k]; t.Add(a);t.Add(b);t.Add(c);
        }
        void Strip(int k,int a,int b,int n,bool loop)
        {
            for(int i=0;i<(loop?n:n-1);i++)
            {
                int j=(i+1)%n;
                Tri(k,a+i,a+j,b+j);Tri(k,a+i,b+j,b+i);
            }
        }
        void Cap(int k,int start,int count,Vector3 centre,Color c,bool reverse)
        {
            int mid=Add(centre,c);
            for(int i=0;i<count;i++) Add(v[start+i]*1000,c);
            for(int i=0;i<count;i++){
                int a=mid+1+i,b=mid+1+(i+1)%count;
                if(reverse)Tri(k,mid,b,a);else Tri(k,mid,a,b);
            }
        }
        Mesh Finish(string name)
        {
            var mesh=new Mesh {name=name,hideFlags=HideFlags.DontSave};
            if(v.Count>65530)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetColors(colors);mesh.subMeshCount=idx.Length;
            for(int i=0;i<idx.Length;i++)mesh.SetTriangles(idx[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
        // Bevelled slabs with separate cap normals, usable at close focus.
        static Vector3 Corner(float w,float h,float r,int i,int n)
        {
            int q=i/(n+1);
            float a=(q+(i%(n+1))/(float)n)*PI*.5f;
            return P((q==1||q==2?-1:1)*(w*.5f-r)+r*Cos(a),(q<2?1:-1)*(h*.5f-r)+r*Sin(a),0);
        }
        void Plate(int k,int col,float x,float y,float z,float w,float h,float d,float rad,float bevel=.38f,int n=6)
        {
            var c=Dye(col);
            int start=v.Count,m=(n+1)*4;
            float b=Min(bevel,Min(rad*.85f,d*.45f));
            for(int l=0;l<4;l++)
            {
                float t=l==0||l==3?b:0;
                Vector3 centre=P(x,y,z+(l<2?-1:1)*(d*.5f-b+t));
                for(int j=0;j<m;j++)Add(centre+Corner(w-2*t,h-2*t,rad-t,j,n),c,l==1?1.21f:l==2?.72f:1);
                if(l>0)Strip(k,start+(l-1)*m,start+l*m,m,true);
            }
            Cap(k,start,m,P(x,y,z-d*.5f),c,true);
            Cap(k,start+3*m,m,P(x,y,z+d*.5f),c,false);
        }
        void Rod(int k,int col,Vector3 a,Vector3 b,float r,float end=-1,int n=10,bool caps=true)
        {
            var c=Dye(col);var d=(b-a).normalized;
            var u=Vector3.Cross(d,Abs(d.z)>.87f?Vector3.up:Vector3.forward).normalized;
            var t=Vector3.Cross(d,u);
            if(end<0)end=r;
            int start=v.Count;
            for(int j=0;j<2;j++)for(int i=0;i<n;i++)
            {
                float f=Tau*i/n;
                Add((j==0?a:b)+(u*Cos(f)+t*Sin(f))*(j==0?r:end),c);
            }
            Strip(k,start,start+n,n,true);
            if(caps){Cap(k,start,n,a,c,true);Cap(k,start+n,n,b,c,false);}
        }
        void Tube(int k,int col,float r,Func<float,Vector3> path,int steps=18,int n=6)
        {
            var c=Dye(col);Vector3 u=Vector3.forward;
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                var p=path(t);
                var d=(path(Min(1,t+.42f/steps))-path(Max(0,t-.42f/steps))).normalized;
                if(Abs(Vector3.Dot(d,u))>.95f)u=Abs(d.y)<.8f?Vector3.up:Vector3.right;
                u=Vector3.Cross(d,Vector3.Cross(u,d)).normalized;
                var q=Vector3.Cross(d,u);int a=v.Count;
                for(int j=0;j<n;j++)Add(p+r*(u*Cos(Tau*j/n)+q*Sin(Tau*j/n)),c);
                if(i>0)Strip(k,a-n,a,n,true);
            }
        }
        void Points(int k,int col,float r,params Vector3[] points)
        {
            Tube(k,col,r,t=>{
                float h=t*(points.Length-1);
                int i=Min((int)h,points.Length-2);
                return Vector3.Lerp(points[i],points[i+1],h-i);
            },points.Length-1,8);
        }
        void Sew(int col,Func<float,Vector3> line,int n,float r=.33f)
        {
            for(int j=0;j<n;j++){
                var a=line((j+.11f)/n);var b=line((j+.83f)/n);
                Rod(Detail,col,a,b,r,-1,5,false);
            }
        }
        void Stud(float x,float y,float z,float r,bool slotted=false)
        {
            Vector3 p=P(x,y,z);
            Rod(Alloy,0x46352a,p+Vector3.forward*.57f,p,r*1.22f,-1,16);
            Rod(Alloy,slotted?Steel:Brass,p,p-Vector3.forward*.66f,r,r*.92f,16);
            Rod(Alloy,slotted?Nickel:0xc69d60,p-Vector3.forward*.65f,p-Vector3.forward*.94f,r*.93f,r*.72f,16);
            if(slotted)Rod(Detail,0x34322c,p+P(-r*.6f,-r*.23f,-.98f),p+P(r*.6f,r*.23f,-.98f),.24f,-1,5);
        }
        void Edge(int col,float width,float height,float radius,float z,bool thread)
        {
            const int n=8;
            for(int i=0;i<(n+1)*4;i++)
            {
                var a=Corner(width,height,radius,i,n)+P(0,0,z);
                var b=Corner(width,height,radius,(i+1)%((n+1)*4),n)+P(0,0,z);
                if(thread)Sew(col,t=>Vector3.Lerp(a,b,t),Max(1,RoundToInt(Vector3.Distance(a,b)/4.05f)),.31f);
                else Rod(Hide,col,a,b,.67f,-1,7,false);
            }
        }
        void SpringClip()
        {
            // Rolled spring clip with a separate lower jaw and central wire grip.
            Plate(Hide,Rim,0,136.1f,.65f,111,14,1.7f,3);
            Plate(Alloy,Blue,0,136.2f,-.45f,105,13.6f,1.35f,2.9f);
            Plate(Alloy,Steel,0,130.48f,-1.7f,92,2.32f,1.7f,1.08f);
            Rod(Alloy,Nickel,P(-50,138,-4.72f),P(50,138,-4.72f),1.18f,-1,16);
            foreach(int s in new[]{-1,1}){
                Stud(s*48,133.53f,-1.3f,2.04f,true);
                Rod(Alloy,Blue,P(s*44,138,-4.72f),P(s*36,138,-4.72f),2.98f,-1,16);
                Rod(Alloy,Steel,P(s*32,138,-4.72f),P(s*22,138,-4.72f),2.98f,-1,16);
                Plate(Alloy,Blue,39*s,136,-2.8f,9.6f,9,3.83f,1.5f);
                Tube(Alloy,Nickel,.54f,t=>P(s*(6+13.6f*t),138+2.12f*Cos(t*Tau*9),-4.72f+2.12f*Sin(t*Tau*9)),92,6);
                Points(Alloy,Steel,.84f,P(s*31,137,-6),P(s*29,143,-9),P(s*25,149,-10),P(s*21,150.4f,-10),P(0,150.4f,-10));
            }
            // Stamped, slightly bowed face of the jaw.
            int start=v.Count;
            for(int i=0;i<=8;i++){
                float f=i/8f;
                for(int s=-1;s<=1;s+=2)Add(P(s*(45-2*f),129.86f+6.94f*f,-2.33f-4.44f*Sin(f*1.35f)),Dye(0x707b7f),.77f+.23f*f);
                if(i>0)Strip(Alloy,start+(i-1)*2,start+i*2,2,false);
            }
            Rod(Alloy,Nickel,P(-44.8f,129.71f,-2.28f),P(44.8f,129.71f,-2.28f),.63f);
            Plate(Alloy,Blue,0,145.2f,-9.05f,42,9.62f,1.58f,2.1f);
            for(int i=-1;i<=1;i++)Rod(Alloy,Steel,P(-16,145.3f+i*2,-9.93f),P(16,145.3f+i*2,-9.93f),.34f);
        }
        void Pencil()
        {
            // The sharpened point is kept away from the user's lap.
            Func<float,Vector3> pt=t=>P(120.4f+t*.019f,t,-2.63f);
            Rod(Detail,0xbd7727,pt(-67),pt(80),4.31f,-1,6);
            Rod(Detail,0xe0b778,pt(80),pt(94.1f),4.26f,.97f,12);
            Rod(Detail,0x353333,pt(94),pt(97.6f),.98f,.13f,12);
            Rod(Alloy,Brass,pt(-78.7f),pt(-66),4.45f,-1,14);
            for(float y=-78;y<=-66;y+=2.27f)Rod(Alloy,0x816537,pt(y),pt(y+.6f),4.57f,-1,14);
            Rod(Detail,0xb16858,pt(-85.12f),pt(-78.6f),3.88f,-1,12);
            Rod(Detail,0xc47a69,pt(-86.13f),pt(-85.1f),3.17f,3.88f,12);
            foreach(float y in new[]{-42f,52f})
            {
                float x=pt(y).x;
                Plate(Hide,Leather,114,y,3.32f,22,15.6f,3.7f,3);
                Plate(Hide,Saddle,111.1f,y,-.38f,12.2f,15.6f,2.72f,2.93f);
                Stud(109.12f,y,-1.69f,1.958f);
                for(int j=-1;j<=1;j+=2)Rod(Hide,Welt,P(x,y+7*j,-2.63f),P(x,y+7.92f*j,-2.63f),5.77f,-1,18);
                Rod(Hide,Saddle,P(x,y-7,-2.63f),P(x,y+7,-2.63f),5.6f,-1,18);
                for(int j=-1;j<=1;j+=2)Sew(Wax,t=>P(x+5.58f*Sin((t-.5f)*PI),y+j*5.36f,-2.63f-5.58f*Cos((t-.5f)*PI)),6,.21f);
            }
        }
        public Mesh Board()
        {
            Plate(Hide,Rim,0,0,8.3f,229,287,5.6f,11.6f,1.81f,10);
            Plate(Canvas,0x54432f,0,0,6.15f,230,288,1.29f,11.3f,.29f);
            Plate(Hide,Leather,0,0,3.92f,231,289,5.22f,11.43f,1.49f,10);
            Plate(Hide,0x35251e,0,0,1.16f,208.2f,260.1f,.74f,2.43f,.23f);
            Edge(Welt,228.3f,286.3f,10.15f,1.1f,false);
            Edge(Rim,223.6f,281.6f,8.21f,1.41f,false);
            Edge(0xb79564,223.4f,281.4f,8.12f,.79f,true);
            Edge(0x462d20,210,262,4.3f,1.28f,false);
            foreach(int s in new[]{-1,1}){
                foreach(int t in new[]{-1,1}){
                    Stud(107.67f*s,134.86f*t,1.04f,2.36f);
                }
                // Bottom edge protector tabs, inset hardware and folded return.
                Plate(Hide,Saddle,s*88,-135.75f,.63f,23.5f,10.7f,2.4f,3);
                Stud(s*88,-135.72f,-.73f,1.93f);
            }
            Plate(Hide,0x533824,0,-135.72f,.53f,76,9.1f,2.52f,3.57f);
            Plate(Alloy,0x81653e,0,-135.54f,-.87f,64,3.48f,1.12f,1.59f);
            for(int i=-1;i<=1;i+=2)Stud(i*34,-135.51f,-.72f,1.29f);
            SpringClip();Pencil();
            return Finish("Kneeboard • laminated case");
        }


        // Arc length s runs from hip, over the patella and down the bent shin.
        // The radial frame follows the bend so the cloth never forms a hard seam.
        static float Ease(float a,float b,float t)
        {
            float u=Clamp01((t-a)/(b-a)); return u*u*(3-2*u);
        }
        static float Fold(float x)
        {
            return x*Exp(-x*x)*2.33f;
        }
        static float Fullness(float t)
        {
            return Exp(-t*t);
        }
        static Vector3 Suit(bool left,float s,float a,float extra=0)
        {
            float bend=Clamp((s-125)/123,0,1.36f);
            float after=Max(0,s-125-123*1.36f);
            float y=Min(s,125)+123*Sin(bend)+after*Cos(bend);
            float z=119+123*(1-Cos(bend))+after*Sin(bend);
            float hip=1-Ease(-263,118,s),knee=Ease(94,171,s),calf=Ease(282,448,s);
            float x=left?-196-81*Ease(-370,280,s):12-24*hip;
            if(left){y+=15;z+=22-17*calf;}
            float rx=78+27*hip-3*knee-9*calf;
            float rz=90+7*hip-16*knee-5*calf;
            float front=Cos(a),side=Sin(a),f=left?-1:1;
            // The outer thigh is fuller near the hip. The inner quadriceps
            // ends lower, just above the medial edge of the kneecap.
            float inner=Max(0,-side*f),outer=Max(0,side*f);
            float kneeCap=Fullness((s-209)/53),back=Max(0,-front);
            float free=left?1:.22f+.78f*Ease(77,163,s);
            rx+=8.1f*outer*Fullness((s+42)/146)
               +9.2f*inner*Fullness((s-106)/62)
               -4.5f*Fullness((s-276)/42)
               +5.7f*Fullness((s-366-24*inner)/76);
            rz+=free*Max(0,front)*(7.4f*Fullness((s+66)/127)
               +kneeCap*(10.1f*Fullness(side*2.17f)-3.9f)
               +3.4f*Fullness((s-274)/23)*Fullness(side*2.8f));
            rz+=back*(-11.2f*kneeCap+14*Fullness((s-379-15*inner)/64));
            float wave=1.68f*Sin(s*.079f+3.2f*side+f)*Cos(3*a+s*.013f)
                      +1.21f*Sin(s*.133f-4*side+f)*Sin(5*a+s*.009f)
                      +1.76f*Cos(8*a+s*.016f+f);
            wave+=4.5f*Fold((s+134-f*side*46)/13)+4.2f*Fold((s+102+f*side*33)/11)
                 +5.6f*Fold((s-79+f*side*38)/14)-4.2f*Fold((s-112-f*side*19)/8)
                 +3.4f*Fold((s-130+side*13)/10)+3.7f*Fold((s-317+20*side)/10);
            // The front stretches taut under the patch. Cloth bunches at
            // the back and forms longer oblique folds along the calf.
            wave*=1-.49f*kneeCap*Max(0,front);
            wave+=5.1f*back*kneeCap*Sin(.187f*s+2.1f*side)
                 +3.7f*Fold((s-344+34*side*f)/10)
                 -4.1f*Fold((s-405-26*side*f)/14);
            if(!left)wave*=1-.65f*Ease(-195,-110,s)*(1-Ease(109,150,s));
            // The circumferential harness slightly compresses the cloth.
            wave-=2.8f*(1-Ease(15,27,Abs(s+210)));
            if(!left)wave-=2.9f*(1-Ease(15,32,Abs(s+19)));
            float radius=(rz+wave+extra)*front;
            return P(x+(rx+wave+extra)*side,y+radius*Sin(bend),z-radius*Cos(bend));
        }
        void Panel(bool left,int k,int colour,int nu,int nv,Func<float,float,Vector3> point,bool loop=false)
        {
            var c=Dye(colour);
            for(int j=0;j<=nv;j++){
                float y=j/(float)nv;
                int start=v.Count;
                for(int i=0;i<(loop?nu:nu+1);i++){
                    float x=i/(float)nu;var p=point(x,y);
                    float occlusion=1;
                    if(!left){
                        float distance=Max(Abs(p.x)-116,Abs(p.y)-146);
                        occlusion=.43f+.57f*Ease(-8,42,distance);
                    }
                    occlusion*=1-.38f*Ease(109,210,p.z);
                    if(!loop)occlusion*=.8f+.2f*Ease(0,.17f,Min(Min(x,1-x),Min(y,1-y)));
                    Add(p,c,occlusion);
                }
                int count=loop?nu:nu+1;
                if(j>0)Strip(k,start-count,start,count,loop);
            }
        }
        void Knee(bool left)
        {
            // Double-thickness canvas patches with curved corners and two darts.
            Func<float,float,Vector3> pad=(u,t)=>{
                float span=.976f-.16f*Pow(2*t-1,6);
                float s=143+139*t+7*Sin(PI*u)*(2*t-1);
                float a=(2*u-1)*span;
                float padHeight=2.36f+3.23f*Sin(PI*u)*Sin(PI*t)+.85f*Sin(t*PI*6)*Sin(PI*u);
                return Suit(left,s,a,padHeight);
            };
            Panel(left,Canvas,0x887c58,24,21,pad);
            for(int i=0;i<2;i++){
                int edge=i;
                Tube(Canvas,Hem,.996f,t=>pad(edge,t),28);
                Tube(Canvas,Hem,.996f,u=>pad(u,edge),27);
                Sew(0xb8a572,t=>pad(.037f+.926f*edge,t)+P(0,.52f,-.76f),28,.39f);
                Sew(0xb8a572,u=>pad(u,.035f+.93f*edge)+P(0,.64f,-.69f),28,.39f);
                Tube(Canvas,0x736747,.72f,t=>pad(.12f+.76f*t,.32f+.36f*edge+.032f*Sin(t*PI)),20);
            }
        }
        void Pocket()
        {
            Func<float,float,Vector3> pocket=(u,t)=>{
                float a=(u-.5f)*(1.46f-.13f*Pow(2*t-1,6))+.07f;
                float y=-114+158*t+9*u;
                float depth=5.5f+5.75f*Sin(u*PI)*Sin(t*PI)-2.18f*Exp(-Pow((u-.51f)*13,2));
                return Suit(true,y,a,depth);
            };
            Func<float,float,Vector3> flap=(u,t)=>Suit(true,12+42*t+7*u-11*(1-t)*Sin(PI*u),(u-.5f)*1.49f+.07f,10+5.4f*(1-t));
            Panel(true,Canvas,0x8e845e,20,23,pocket);
            Panel(true,Canvas,0xa2956d,21,7,flap);
            for(int i=0;i<=1;i++){
                int j=i;
                Tube(Canvas,Hem,1.44f,t=>pocket(j,t),26);
                Tube(Canvas,Hem,1.34f,t=>pocket(t,j),22);
                Sew(0xb9ae87,t=>pocket(.04f+.92f*j,t)+P(0,0,-.66f),32);
                Tube(Canvas,Hem,1.16f,t=>flap(t,j),18);
                Tube(Canvas,Hem,1.22f,t=>flap(j,t),8);
            }
            Sew(0xc5b187,t=>flap(t,.09f)+P(0,0,-.67f),26);
            var p=flap(.5f,.35f);
            Stud(p.x,p.y,p.z-1,4.33f);
            Tube(Canvas,0x766c50,.94f,t=>pocket(.51f,t*.69f),19);
        }
        void Leg(bool left)
        {
            Panel(left,Canvas,Twill,48,128,(u,t)=>Suit(left,-398+882*t,u*Tau),true);
            foreach(int s in new[]{-1,1})
            {
                float seam=s*1.18f;
                Tube(Canvas,Hem,1.49f,t=>Suit(left,-327+725*t,seam,1),96);
                Tube(Canvas,0xaf9f76,.72f,t=>Suit(left,-327+725*t,seam+.038f,1.23f),96);
            }
            Knee(left);
            // A low lap harness. Binding and the two rows of top stitching
            // follow the cloth instead of passing through the leg.
            Func<float,float,Vector3> belt=(u,t)=>Suit(left,-232+44*t+12*Sin(Tau*u)*(left?-1:1),u*Tau,4.69f);
            Panel(left,Canvas,0x686346,48,8,belt,true);
            for(int i=0;i<=1;i++){
                int row=i;
                Tube(Canvas,0x4c4934,1.39f,t=>belt(t,row),48);
                Sew(0xa49b78,t=>belt(t,.09f+row*.82f)+P(0,0,-.64f),116,.41f);
            }
            var b=belt(0,.5f);
            Plate(Hide,Rim,b.x,b.y,b.z-.84f,59,46,3.1f,5.1f);
            Plate(Hide,Saddle,b.x,b.y,b.z-2.43f,49,37,2.21f,4.8f);
            for(int j=-1;j<=1;j+=2){
                float x=b.x+j*19;
                Rod(Alloy,Steel,P(x,b.y-19,b.z-5),P(x,b.y+19,b.z-5),2.37f);
                Rod(Alloy,Steel,P(b.x-19,b.y+18*j,b.z-5),P(b.x+19,b.y+18*j,b.z-5),2.37f);
                Stud(b.x+10*j,b.y,b.z-3.92f,2.72f);
            }
            Rod(Alloy,Nickel,P(b.x,b.y-19,b.z-5),P(b.x,b.y+19,b.z-5),2.12f);
        }
        void ThighStrap()
        {
            Plate(Canvas,0x42392b,0,0,17,155,239,14.35f,19.2f,4.8f);
            // One broad strap around the right thigh. The two brass stays
            // connect to the underside and disappear with the pilot's legs.
            Func<float,float,Vector3> strap=(u,t)=>{
                float a=(u-.5f)*PI*1.43f;
                float x=114*Sin(a),z=94+121*Cos(a);
                float tab=Ease(.414f,.5f,Abs(u-.5f));
                x=Lerp(x,109*Sign(x),tab);
                z=Lerp(z,9,tab);
                return P(x,-40+45*t+1.3f*Sin(a*2),z);
            };
            Panel(true,Hide,Leather,64,7,strap);
            for(int j=0;j<=1;j++){
                int edge=j;
                Tube(Hide,Welt,1.31f,t=>strap(t,edge),72);
                Sew(Wax,t=>strap(t,.082f+.836f*edge)+P(0,0,.19f),110,.36f);
            }
            foreach(int s in new[]{-1,1})
            {
                float x=111*s;
                Plate(Hide,Rim,x,-17,8.5f,24,55,5.13f,5.64f);
                Rod(Alloy,Brass,P(s*121,-43,5),P(s*121,9,5),1.95f);
                Rod(Alloy,Steel,P(s*116,-43,5),P(s*116,9,5),1.76f);
                for(int i=-1;i<=1;i+=2){
                    float y=-17+25*i;
                    Rod(Alloy,Brass,P(s*106,y,5),P(s*122,y,5),1.94f);
                    Stud(108.7f*s,-17+16*i,.98f,1.97f);
                }
                Rod(Alloy,Steel,P(s*111,-18,2.79f),P(s*121,-17,3.47f),1.18f);
            }
        }
        public Mesh Lap()
        {
            Leg(true);Leg(false);Pocket();ThighStrap();
            return Finish("Kneeboard • flying suit");
        }
    }
}


