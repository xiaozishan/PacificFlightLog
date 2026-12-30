using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// First-person insert for the detailed F4U. SeatPilot.cjs separates the four
// existing control meshes, with an index check against the packed aircraft.
// All poses and dimensions use aircraft space, +Z forward, +X starboard.
public sealed class SeatPilot {
    public readonly GameObject root;
    static Mesh[] meshes;
    static int[] finishes;
    static Material[] mats;
    readonly Transform[] part;
    readonly Transform[,] joints=new Transform[2,3];
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

    // Repeating microstructure in garment space, never camera/world space.
    // The same small linear texture darkens the pores and perturbs normals.
    static Texture2D Grain(bool leather){
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        var a=new Color32[n*n];var grain=new float[n*n];
        var random=new System.Random(leather?1944:1945);
        for(int j=0;j<grain.Length;j++)grain[j]=(float)random.NextDouble();
        for(int y=0,j=0;y<n;y++)for(int x=0;x<n;x++,j++){
            float value;
            if(leather){
                float p=grain[j], q=grain[y*n+((x+1)&255)]*.56f+grain[((y+1)&255)*n+x]*.44f;
                value=245-40*p*p*p-31*q*q;
            }else{
                int weave=(x+2*y)&7;
                value=249-26*grain[j]-(weave<=1?25:weave==6?10:0)-((x&3)==0?12:0);
            }
            byte b=(byte)value;
            a[j]=new Color32(b,b,b,255);
        }
        tex.SetPixels32(a);tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;tex.Apply(true,true);
        tex.name=leather?"Glove grain":"Cotton twill";
        return tex;
    }

    static void Load(Material metal){
        if(meshes!=null && meshes[0])return;
        mats=new[]{metal,Hangar.ShaderMat("Armor"),Hangar.ShaderMat("Armor")};
        for(int k=1;k<=2;k++){
            var m=mats[k];
            m.name=k==1?"Khaki drill":"Russet flying leather";
            m.SetFloat("_Metal",.025f);
            m.SetFloat("_Gloss",k==1?.132f:.352f);
            m.SetFloat("_Cull",0);
            var detail=Grain(k==2);
            m.mainTexture=detail;
            m.SetTexture("_Relief",detail);m.SetFloat("_ReliefK",k==1?.00032f:.00044f);
        }
        using(var f=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,"SeatPilot.bin")))){
            int count=f.ReadInt32();
            meshes=new Mesh[count];finishes=new int[count];
            for(int j=0;j<count;j++){
                int n=f.ReadInt32(),ni=f.ReadInt32();
                finishes[j]=f.ReadInt32();
                var m=meshes[j]=new Mesh{name=new string(f.ReadChars(f.ReadInt32()))};
                var p=new Vector3[n];var normal=new Vector3[n];var color=new Color[n];
                var uv=new Vector2[n];bool span=j==7||j==10;
                for(int i=0;i<n;i++){
                    p[i]=V(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                    var a=p[i];float z=a.z*(span?.305f:1);
                    uv[i]=new Vector2(a.x+.46f*a.y+.18f*z,z+.47f*a.y-.26f*a.x)*(finishes[j]==1?8.5f:10.5f);
                    normal[i]=V(f.ReadSByte(),f.ReadSByte(),f.ReadSByte()).normalized;f.ReadByte();
                    Color c=new Color32(f.ReadByte(),f.ReadByte(),f.ReadByte(),f.ReadByte());
                    color[i]=c.linear;
                }
                var triangles=new int[ni];for(int i=0;i<ni;i++)triangles[i]=f.ReadUInt16();
                m.vertices=p;m.normals=normal;m.colors=color;m.uv=uv;m.triangles=triangles;
                if(j==8||j==11){
                    // A single surface from hip through patella to ankle.
                    // Three independent displacement fields retain the contour
                    // of the bent knee when either foot pushes its pedal.
                    var w=new BoneWeight[n];
                    for(int a=0;a<n;a++){
                        var v=p[a];
                        float move=SmoothStep(0,1,(v.z+1.455f)/.278f);
                        float toe=SmoothStep(0,1,(.49f-v.y+(v.z+1.11f)*.42f)/.256f);
                        float x=1-move,y=move*(1-toe),z=move*toe;
                        int ix=0,iy=1,iz=2;
                        if(x<y){(x,y)=(y,x);(ix,iy)=(iy,ix);}
                        if(x<z){(x,z)=(z,x);(ix,iz)=(iz,ix);}
                        if(y<z){(y,z)=(z,y);(iy,iz)=(iz,iy);}
                        w[a]=new BoneWeight{boneIndex0=ix,boneIndex1=iy,boneIndex2=iz,
                            weight0=x,weight1=y,weight2=z};
                    }
                    m.bindposes=new[]{Matrix4x4.identity,Matrix4x4.identity,Matrix4x4.identity};
                    m.boneWeights=w;
                }
                m.RecalculateBounds();m.UploadMeshData(true);
            }
        }
    }

    public SeatPilot(Transform f4u){
        root=new GameObject("F4U | seated aviator");
        root.transform.SetParent(f4u,false);root.SetActive(false);
        var shell=f4u.Find("cockpitFrames");
        if(!shell)return;
        Load(shell.GetComponent<MeshRenderer>().sharedMaterial);
        shell.GetComponent<MeshFilter>().sharedMesh=meshes[0];
        part=new Transform[meshes.Length];
        for(int i=1;i<part.Length;i++){
            var t=part[i]=new GameObject(meshes[i].name).transform;
            // The original movable parts must remain on the aeroplane when
            // the first-person body is hidden for an exterior camera.
            t.SetParent(i==14?part[4]:finishes[i]==0?shell:root.transform,false);
            if(i==8||i==11){
                int k=i==8?0:1;
                var bones=new Transform[3];
                for(int b=0;b<3;b++){
                    bones[b]=joints[k,b]=new GameObject(b==0?"Hip":b==1?"Knee":"Ankle").transform;
                    bones[b].SetParent(t,false);
                }
                var skin=t.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.rootBone=t;skin.bones=bones;skin.quality=SkinQuality.Bone4;
                skin.sharedMaterial=mats[1];skin.sharedMesh=meshes[i];
                var bounds=meshes[i].bounds;bounds.Expand(.17f);skin.localBounds=bounds;
                skin.shadowCastingMode=ShadowCastingMode.Off;
                continue;
            }
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[i];
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mats[finishes[i]];
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
        Pose(0,.36f,0,0,0);
    }
    static void Span(Transform segment,Vector3 a,Vector3 b){
        var d=b-a;
        segment.localPosition=a;
        segment.localRotation=Quaternion.LookRotation(d,Vector3.up);
        segment.localScale=V(1,1,d.magnitude);
    }
    public void Pose(float seconds,float throttle01,float roll,float pitch,float rudder){
        if(part==null)return;
        float t=seconds,gas=Clamp01(throttle01),effort=.38f+.62f*gas;
        float pulse=Sin(30.3f*t)*.086f+Sin(65.41f*t)*.042f;
        var q=Quaternion.Euler(-10*Clamp(pitch,-1,1)+pulse*effort,0,-13.2f*Clamp(roll,-1,1)+.14f*Sin(10.4f*t));
        var fuel=Quaternion.Euler(Lerp(-35,29,gas)+.12f*Sin(t*11),0,0);
        part[3].SetLocalPositionAndRotation(V(-.244f,.561f,-1.181f),fuel);
        part[4].SetLocalPositionAndRotation(V(0,.267f,-1.106f),q);
        for(int k=0;k<2;k++){
            float side=2*k-1;
            bool left=k==0;
            int i=7+3*k;
            float input=Clamp(rudder,-1,1)*side;
            var pedal=V(side*.145f,.25f+.003f*input,-.853f+.042f*input);
            var shoe=Quaternion.Euler(-3.8f*input,0,0);
            part[1+k].SetLocalPositionAndRotation(pedal,shoe);
            part[i+2].SetLocalPositionAndRotation(pedal,shoe);
            var ankle=pedal+shoe*V(0,.015f,-.129f);
            joints[k,1].localPosition=V(side*.004f*input,-.012f*input+.0018f*Sin(3.2f*t+k),.017f*input);
            joints[k,2].localPosition=ankle-V(side*.145f,.265f,-.982f);
            var turn=left?fuel:q;
            var grip=part[3+k].localPosition+turn*(left?V(.009f,.064f,.055f):V(0,.320f,.025f));
            part[5+k].SetLocalPositionAndRotation(grip,turn);
            var wrist=grip+turn*(left?V(0,.035f,-.126f):V(.035f,-.012f,-.122f));
            float breathe=.004f*Sin(t*2.13f+.7f*k)+.0012f*effort*Sin(34*t+.61f*k);
            var elbow=V(left?-.242f:.199f+.027f*roll,(left?.612f:.563f)+breathe,-1.46f+.026f*gas);
            Span(part[i],elbow,wrist);
        }
    }
}
