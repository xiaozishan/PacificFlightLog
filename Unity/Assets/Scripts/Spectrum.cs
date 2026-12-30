using UnityEngine;
using UnityEngine.Rendering;
public sealed class Spectrum {
 ComputeShader compute;
 RenderTexture src,tmp,shape,slope;
 int e,h,v,s;float last=-100;
 public const int Bands=5;
 public bool Ready=>compute!=null;
 RenderTexture Make(bool mips){
   var rt=new RenderTexture(256,256,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear){
     dimension=TextureDimension.Tex2DArray,volumeDepth=Bands,enableRandomWrite=true,useMipMap=mips,autoGenerateMips=false,
     wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
   rt.Create();return rt;
 }
 public Spectrum(bool enable=true){
   Shader.SetGlobalFloat("_Spectral",0);
   if(!enable||!SystemInfo.supportsComputeShaders||!SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBFloat)||!SystemInfo.supports2DArrayTextures)return;
   compute=Resources.Load<ComputeShader>("Shaders/OceanFFT");if(!compute)return;
   e=compute.FindKernel("Evolve");h=compute.FindKernel("Horizontal");v=compute.FindKernel("Vertical");s=compute.FindKernel("Surface");
   src=Make(false);tmp=Make(false);shape=Make(true);slope=Make(true);
   foreach(int k in new[]{e,h,v,s})compute.SetTexture(k,"_A",src);
   foreach(int k in new[]{h,v})compute.SetTexture(k,"_B",tmp);
   compute.SetTexture(s,"_Shape",shape);compute.SetTexture(s,"_Slope",slope);
   Shader.SetGlobalTexture("_Displace",shape);Shader.SetGlobalTexture("_Slopes",slope);
 }
 public void Update(float t,SeaState sea,int level){
   if(!Ready||level==0){Shader.SetGlobalFloat("_Spectral",0);return;}
   Shader.SetGlobalFloat("_Spectral",1);
   last=t;
   compute.SetFloat("_Seconds",t);
   compute.SetVector("_Primary",sea.a);compute.SetVector("_Secondary",sea.b);
   compute.SetVector("_Third",sea.c);compute.SetVector("_WindSea",sea.local);
   compute.Dispatch(e,32,32,Bands);
   compute.Dispatch(h,256,Bands,1);compute.Dispatch(v,256,Bands,1);
   compute.Dispatch(s,32,32,Bands);
   shape.GenerateMips();slope.GenerateMips();
 }
 public void Dispose(){foreach(var rt in new[]{src,tmp,shape,slope})if(rt)rt.Release();}
}
