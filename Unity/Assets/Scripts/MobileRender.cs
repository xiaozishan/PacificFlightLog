using UnityEngine;
using static UnityEngine.Mathf;

// Operating limits are explicit in Settings. High quality allows short SSR,
// low and balanced omit the opaque frame copy and use the weather sky.
public sealed class MobileRender {
    readonly Vector4[] packet=new Vector4[16];
    readonly Vector4[] wake=new Vector4[10],dims=new Vector4[10];
    readonly float[] range=new float[10];
    readonly float[] freq={.71f,1.04f,1.46f,2.35f,.645f,.91f,1.31f,2.09f,3.34f,1,1.85f,.69f,1.16f,1.96f,3.88f,7.03f};
    readonly float[] angles={-.19f,.17f,-.57f,.54f,.21f,-.25f,.02f,.72f,-.8f,-.49f,.35f,-.27f,.31f,.76f,-.62f,.21f};
    readonly float[] size={.172f,.236f,.168f,.101f,.145f,.219f,.175f,.103f,.085f,.287f,.196f,.159f,.211f,.166f,.113f,.072f};
    readonly Vector2[] rot=new Vector2[16];
    readonly Renderer water;
    readonly Material standard,fast;
    float cooldown,elapsed,sum,surge;
    int frames,stressed,relaxed,lastWidth;
    public int tier,step,limit;
    public int cadence;
    public MobileRender(Renderer surface){
        water=surface;standard=surface.sharedMaterial;fast=Hangar.ShaderMat("DeckSea");
        for(int i=0;i<16;i++)rot[i]=new Vector2(Cos(angles[i]),Sin(angles[i]));
        cadence=PlayerPrefs.GetInt("mobileRate",0);
    }
    public void Quality(int q){
        tier=q;step=0;
        limit=cadence==1?30:cadence==2?60:q==0?30:60;
        Application.targetFrameRate=limit;
        water.sharedMaterial=q==2&&standard.shader.isSupported?standard:fast;
        ResetPressure();
        cooldown=5;
        lastWidth=Screen.width;SetWidth(1);
        Shader.SetGlobalInt("_Pocket",q<2?1:0);
    }
    public void Adjust(int i){
        PlayerPrefs.SetInt("mobileRate",i);cadence=i;Quality(tier);
    }
    void SetWidth(float fraction){
        if(!Application.isMobilePlatform)return;
        int w=Max(Display.main.systemWidth,Display.main.systemHeight),h=Min(Display.main.systemWidth,Display.main.systemHeight);
        if(h<=0||w<=0)return;
        int cap=tier==0?1280:tier==1?1600:1920;
        int width=Min(w,Max(16,RoundToInt(Min(w,cap)*fraction/8f)*8));
        int height=Max(2,RoundToInt(width*(float)h/w*.5f)*2);
        if((width==Screen.width&&height==Screen.height)||width==lastWidth&&step!=0)return;
        Screen.SetResolution(width,height,FullScreenMode.FullScreenWindow);lastWidth=width;
    }
    void ResetPressure(){elapsed=sum=surge=0;frames=stressed=relaxed=0;}
    public void Budget(float dt,bool dynamicShot,bool movingControl){
        if(!Application.isMobilePlatform||cadence!=0||!dynamicShot||dt<=0||dt>.16f){elapsed=sum=surge=0;frames=0;return;}
        if(cooldown>0){cooldown-=dt;return;}
        elapsed+=dt;sum+=Min(dt,.088f);frames++;
        if(dt>1.45f/limit)surge++;
        if(elapsed<1.26f||frames<12)return;
        float ratio=limit*sum/frames;
        stressed=ratio>1.21f||surge>frames*.33f?stressed+1:0;
        relaxed=ratio<1.06f&&surge<frames*.09f?relaxed+1:0;
        elapsed=sum=surge=0;frames=0;
        // Avoid a resolution switch during a gesture unless pressure persists.
        if(movingControl&&stressed<4)return;
        int next=step;
        if(stressed>=2&&step<3)next++;
        else if(relaxed>=7&&step>0)next--;
        if(next==step)return;
        step=next;ResetPressure();cooldown=3.5f;
        SetWidth(step==0?1:step==1?.875f:step==2?.765625f:.6875f);
        Shader.SetGlobalInt("_Samples",Max(3,(tier==2?10:tier==1?7:4)-step));
        Shader.SetGlobalInt("_Trace",tier==2&&step==0?8:0);
        Shader.SetGlobalInt("_Pocket",tier<2||step>0?1:0);
        water.sharedMaterial=tier==2&&step==0&&standard.shader.isSupported?standard:fast;
        Debug.Log("HANDHELD level="+tier+" load="+step+" width="+lastWidth);
    }
    public void Apply(SeaState sea,float time,Vector3 eye,Vector4[] positions,Vector4[] widths){
        if(water.sharedMaterial==standard)return;
        for(int j=0;j<16;j++){
            Vector4 b=j<4?sea.a:j<9?sea.b:j<11?sea.c:sea.local;
            float k=b.w*freq[j];float h=b.z*size[j];
            if(j>=11)h=Max(h,.073f*size[j]);
            var d=rot[j];
            packet[j]=new Vector4((b.x*d.x-b.y*d.y)*k,(b.y*d.x+b.x*d.y)*k,Repeat(1.347f*j*j+.816f*j-time*Sqrt(9.81f*k),2*PI),h);
        }
        Shader.SetGlobalVectorArray("_SwellPacket",packet);
        int n=tier==0?4:6,nw=0;
        for(int j=0;j<n;j++)range[j]=float.PositiveInfinity;
        for(int j=0;j<10;j++){
            var p=positions[j];var q=widths[j];
            if(q.x<1)continue;
            float dx=p.x-eye.x,dz=p.y-eye.z;float r=(dx*dx+dz*dz)/q.x;
            if(r>=range[n-1])continue;
            int at=n-1;
            while(at>0&&range[at-1]>r){
                range[at]=range[at-1];wake[at]=wake[at-1];dims[at]=dims[at-1];at--;
            }
            range[at]=r;wake[at]=p;dims[at]=q;nw=Min(n,nw+1);
        }
        Shader.SetGlobalVectorArray("_Wake",wake);Shader.SetGlobalVectorArray("_Dims",dims);Shader.SetGlobalInt("_BoatCount",nw);
    }
    public void Dispose(){if(fast)Object.Destroy(fast);}
}
