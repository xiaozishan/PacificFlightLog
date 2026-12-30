using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
public class Ocean : MonoBehaviour {
 Spectrum spectrum;
 public SeaState waves;
 public float paper;
 Material sketch;
 public Transform carrier,submarine;
 public bool mobile,underwater;
 public MobileRender phone;
 public FlightBlur blur;
 public bool blurReady;
 public int shutter;
 public void Shutter(int strength){
    shutter=Clamp(strength,0,2);
    if(blur==null)blur=new FlightBlur(lens);
    blur.Configure(shutter,mobile);
 }
 public Transform underBoat;
 public float underSpeed,underTime;
 Subsea deep;
 public System.Collections.Generic.List<SeaPawn> zone;
 float[] nearest=new float[10];
 void OnDestroy(){blur?.Dispose();phone?.Dispose();spectrum?.Dispose();deep?.Dispose();}
 public Camera lens;public Light key;public int level=2;public int weather;
 public float rain,cloud,visibility,wind,day=1,exposure=.94f;
 public Vector3 breeze,sun;
 GameObject surface,sky;Material post;Texture2D noise;
 Vector4[] wake=new Vector4[10],dims=new Vector4[10];
 public void Init(){
    mobile=Sortie.TouchMode;spectrum=new Spectrum(!mobile);
    lens=GetComponent<Camera>();lens.allowHDR=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);lens.allowMSAA=false;lens.depthTextureMode=DepthTextureMode.Depth;
    lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new Color(.41f,.49f,.52f);
    lens.farClipPlane=27500;lens.nearClipPlane=.32f;lens.renderingPath=RenderingPath.Forward;
    RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.grey;
    key=new GameObject("Break in the clouds").AddComponent<Light>();key.type=LightType.Directional;
    key.shadows=LightShadows.Soft;key.shadowStrength=.87f;key.shadowBias=.06f;key.shadowNormalBias=.28f;key.intensity=1;RenderSettings.sun=key;
    noise=new Texture2D(256,256,TextureFormat.RGBA32,true,true);noise.wrapMode=TextureWrapMode.Repeat;noise.filterMode=FilterMode.Trilinear;
    var rng=new System.Random(70043);var v=new byte[65536];rng.NextBytes(v);
    var pix=new Color32[v.Length];for(int j=0;j<256;j++)for(int i=0;i<256;i++){
       int p=j*256+i;pix[p]=new Color32(v[p],v[((j+17)&255)*256+((i+37)&255)],(byte)rng.Next(256),(byte)rng.Next(256));
    }
    noise.SetPixels32(pix);noise.Apply(true,true);Shader.SetGlobalTexture("_Grain",noise);
    sky=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(sky.GetComponent<BoxCollider>());sky.name="Cloud volume";
    sky.transform.localScale=Vector3.one*12000;var sr=sky.GetComponent<Renderer>();sr.sharedMaterial=Hangar.ShaderMat("Cloud");sr.shadowCastingMode=ShadowCastingMode.Off;
    surface=new GameObject("Gerstner / Pacific");surface.AddComponent<MeshFilter>().sharedMesh=Grid();
    var mr=surface.AddComponent<MeshRenderer>();mr.sharedMaterial=Hangar.ShaderMat("Swell");mr.shadowCastingMode=ShadowCastingMode.Off;
    if(mobile)phone=new MobileRender(mr);else Shader.SetGlobalInt("_Pocket",0);
    post=Hangar.ShaderMat("Lens");sketch=Hangar.ShaderMat("Paper");Quality(mobile?0:2);
 }
 public void Quality(int q){
   level=q;QualitySettings.vSyncCount=0;Application.targetFrameRate=mobile?(q==0?30:60):90;
   if(mobile)phone.Quality(level);
   QualitySettings.shadows=q==0?ShadowQuality.Disable:ShadowQuality.All;
   QualitySettings.shadowDistance=mobile?(q==2?240:130):q==2?680:295;QualitySettings.shadowCascades=mobile?2:4;
   QualitySettings.shadowCascade4Split=new Vector3(.032f,.11f,.35f);
   QualitySettings.shadowResolution=mobile?(q==2?ShadowResolution.High:ShadowResolution.Medium):q==2?ShadowResolution.VeryHigh:ShadowResolution.High;
   if(mobile){
      Shader.SetGlobalInt("_Trace",q==2?8:0);Shader.SetGlobalInt("_Samples",q==2?10:q==1?7:4);post.SetInt("_AO",q==2?6:q==1?3:0);
      key.shadows=q==0?LightShadows.None:LightShadows.Hard;return;
   }
   Shader.SetGlobalInt("_Trace",new[]{0,12,24}[q]);Shader.SetGlobalInt("_Samples",new[]{6,11,20}[q]);post.SetInt("_AO",new[]{0,6,13}[q]);
 }
 Mesh Grid(){
    int n=mobile?200:432,m=mobile?153:332;var mesh=new Mesh{indexFormat=IndexFormat.UInt32};var vertices=new Vector3[(m+1)*n];var ix=new int[n*m*6];
    for(int j=0,h=0;j<=m;j++){
      float r=.04f+6.8f*(Exp(8.3f*j/m)-1);
      for(int i=0;i<n;i++){
         float a=2*PI*i/n;int u=j*n+i,b=j*n+(i+1)%n;vertices[u]=new Vector3(Cos(a)*r,0,Sin(a)*r);
         if(j>0){ix[h++]=u;ix[h++]=b;ix[h++]=u-n;ix[h++]=b-n;ix[h++]=u-n;ix[h++]=b;}
      }
    }
    mesh.vertices=vertices;mesh.triangles=ix;mesh.bounds=new Bounds(Vector3.zero,new Vector3(60000,60,60000));mesh.UploadMeshData(true);return mesh;
 }
 public void Conditions(float t,float kind=0,float hour=12.9f,float progress=1){
    waves=SeaState.Sample(hour,progress,weather,t);
    float front=.5f+.34f*Sin(.049f*t-.7f)+.16f*Sin(t*.125f+1.34f);
    rain=weather==2?.98f:weather==1?0:SmoothStep(0,1,Clamp01((front-.67f)*3.4f))*(.08f+.49f*Sin(PI*Clamp01(progress)));
    cloud=weather==1?1260:weather==2?510:762+38*Sin(t*.036f);
    breeze=waves.wind;wind=breeze.magnitude;
    visibility=weather==1?24000:13000-rain*9100;
    float skyCover=weather==1?.15f:weather==2?1.17f:Clamp01(.75f+.26f*front+kind);
    if(kind>1.5f){
       // The postwar training coast has its own late-summer squall line.
       float storm=SmoothStep(0,1,InverseLerp(7.7f,14.6f,t))*(1-SmoothStep(0,1,InverseLerp(22,28,t)));
       cloud=Lerp(1870,1250,storm);skyCover=Lerp(.36f,1.02f,storm);
       visibility=Lerp(27100,7630,storm);
       rain=storm*.82f; wind=Lerp(6.6f,19.7f,storm);
    }
    sun=Vector3.Lerp(new Vector3(-.82f,.22f,.42f),new Vector3(.31f,.46f,.839f),day).normalized;
    key.transform.rotation=Quaternion.LookRotation(-sun,Vector3.up);
    Vector3 light=Vector3.Lerp(new Vector3(2.33f,1.12f,.46f),new Vector3(1.61f,1.48f,1.27f),day)*(1.12f-.61f*skyCover)*(1-.5f*rain);
    Vector3 air=Vector3.Lerp(new Vector3(.42f,.29f,.244f),new Vector3(.32f,.466f,.65f),day)*(1-.55f*rain);
    Vector3 hor=Vector3.Lerp(new Vector3(.765f,.488f,.311f),new Vector3(.45f,.57f,.69f),day)*(1-.58f*rain);
    float night=1-SmoothStep(0,1,InverseLerp(.07f,.25f,day));
    light=Vector3.Lerp(light,new Vector3(.10f,.127f,.19f),night);
    air=Vector3.Lerp(air,new Vector3(.04f,.067f,.111f),night);
    hor=Vector3.Lerp(hor,new Vector3(.094f,.134f,.183f),night);
    exposure=Lerp(.94f,.43f,night);
    Shader.SetGlobalVector("_Radiance",light);Shader.SetGlobalVector("_AmbientSky",air);Shader.SetGlobalVector("_Horizon",hor);
    Shader.SetGlobalVector("_Sun",sun);Shader.SetGlobalFloat("_Chrono",t);
    Shader.SetGlobalVector("_Weather",new Vector4(2.05f/visibility,rain,cloud,skyCover));
    Shader.SetGlobalVector("_Wind",new Vector4(breeze.x,breeze.z,waves.significant*.57f,wind));
 }
 // Low stratus broken by light from the east-southeast, about 10:06 JST.
 public void LaunchSun(float q){
    sun=new Vector3(-.624f,.778f,.049f).normalized;
    key.transform.rotation=Quaternion.LookRotation(-sun,Vector3.up);
    Shader.SetGlobalVector("_Sun",sun);
    float window=.76f+.103f*Sin(q*.124f)+.043f*Sin(.32f*q+.34f);
    Shader.SetGlobalVector("_Radiance",new Vector3(2.59f,2.18f,1.62f)*window*(1-.48f*rain));
    Shader.SetGlobalVector("_AmbientSky",new Vector3(.247f,.339f,.44f)*(1-.5f*rain));
 }
 public void Place(Vessel[] fleet,bool studio=false) {
    if(!studio)spectrum.Update(Shader.GetGlobalFloat("_Chrono"),waves,level);
    sky.transform.position=lens.transform.position;var p=lens.transform.position;surface.transform.position=new Vector3(p.x,0,p.z);
    surface.SetActive(!studio&&!underwater);sky.SetActive(!studio&&!underwater);
    for(int j=0;j<10;j++){var a=fleet[j];Vector3 x=a.t.position,f=a.t.forward;
      wake[j]=new Vector4(x.x,x.z,f.x,f.z);dims[j]=new Vector4(a.obj.activeSelf?a.length/2:0,a.width/2,Clamp01(a.speed/11),0);}
    if(carrier&&carrier.gameObject.activeInHierarchy&&!fleet[0].obj.activeSelf){
      Vector3 a=carrier.position,d=carrier.forward;
      wake[0]=new Vector4(a.x,a.z,d.x,d.z);dims[0]=new Vector4(130,15,1,0);
    }
    if(submarine&&submarine.gameObject.activeInHierarchy){
       var a=submarine.position;var d=submarine.forward;
       wake[9]=new Vector4(a.x,a.z,d.x,d.z);dims[9]=new Vector4(46.8f,4.1f,Clamp01(.73f+.22f*a.y),0);
    }
    if(zone!=null){
       for(int j=0;j<10;j++){nearest[j]=float.PositiveInfinity;wake[j]=new Vector4(0,0,0,1);dims[j]=Vector4.zero;}
       // Preserve each boat's actual cross-current track. Rank by apparent
       // length, so a carrier and a nearby submarine both leave wakes.
       for(int k=0;k<zone.Count;k++){
          var a=zone[k];
          if(a.Air||a.drive==null||!a.tr.gameObject.activeSelf||a.drive.depth>9||a.tr.position.y< -9)continue;
          float v=(p-a.Pos).sqrMagnitude/Max(1,a.Length);
          if(v>=nearest[9])continue;
          int at=9;while(at>0&&nearest[at-1]>v){nearest[at]=nearest[at-1];wake[at]=wake[at-1];dims[at]=dims[at-1];at--;}
          nearest[at]=v;wake[at]=a.drive.wakeVector;dims[at]=a.drive.wakeDims;
       }
    }
    Shader.SetGlobalVectorArray("_Wake",wake);Shader.SetGlobalVectorArray("_Dims",dims);
    if(mobile&&!studio)phone.Apply(waves,Shader.GetGlobalFloat("_Chrono"),p,wake,dims);
    bool indoor=lens.cullingMask==(1<<27)||lens.cullingMask==(1<<28);
    post.SetFloat("_Exposure",indoor?1.21f:exposure);post.SetFloat("_Rain",studio||indoor?0:rain);post.SetVector("_SunUV",lens.WorldToViewportPoint(p+sun*500));
 }
 void OnRenderImage(RenderTexture src,RenderTexture dest){
   if(underwater&&underBoat){
      if(deep==null)deep=new Subsea();
      deep.Render(src,dest,lens,underBoat,underTime,Max(0,-lens.transform.position.y),underSpeed);return;
   }
   if(!post){Graphics.Blit(src,dest);return;}
   if(!blurReady&&(paper<=.001f||!sketch)){Graphics.Blit(src,dest,post);return;}
   var tmp=RenderTexture.GetTemporary(src.width,src.height,0,src.format);
   try{
     Graphics.Blit(src,tmp,post);
     if(blurReady){blurReady=false;blur.Render(tmp,dest);}
     else {sketch.SetFloat("_Paper",paper);Graphics.Blit(tmp,dest,sketch);}
   }finally{RenderTexture.ReleaseTemporary(tmp);}
 }
}
