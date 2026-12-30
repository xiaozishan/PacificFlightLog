using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// CC0 MakeHuman hm08 head. Body mechanics, harness and headwear belong to the parent rig.
public sealed class Portrait {
 sealed class Mold { public Mesh mesh; public Material[] layers; }
 static readonly Dictionary<string,Mold> templates=new Dictionary<string,Mold>();
 static readonly Dictionary<string,Texture2D> maps=new Dictionary<string,Texture2D>();
 public SkinnedMeshRenderer skin;
 static Material Surface(int layer,string name,bool old){
    var a=Hangar.ShaderMat("Portrait");
    string id=new[]{"skin-"+name,old?"skin-grey":"skin-iris","skin-brow","skin-lash","skin-teeth","skin-locks"}[layer];
    if(!maps.TryGetValue(id,out var tex)){
      tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
      tex.LoadImage(Cargo.Bytes(Path.Combine(Application.streamingAssetsPath,id+".png")),true);
      tex.anisoLevel=4;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
      maps[id]=tex;
    }
    a.SetTexture("_MainTex",tex);a.name=id;
    {a.SetFloat("_Layer",layer);a.SetFloat("_Silver",old?1:0);}return a;
 }
 static Mold Read(string name,bool hat){
    string key=name+(hat?"-cap":"-crew");
    if(templates.TryGetValue(key,out var a)&&a.mesh)return a;
    var m=new Mesh{name="Facial motion / "+name};
    var pos=new List<Vector3>();var nor=new List<Vector3>();var uv=new List<Vector2>();
    var mats=new List<Material>();var indices=new List<int[]>();
    var shapes=new[]{new List<Vector3>(),new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
    using(var br=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,"actor-"+name+".bin")))){
       int sections=br.ReadInt32();
       for(int i=0;i<sections;i++){
         int n=br.ReadInt32(),f=br.ReadInt32(),offset=pos.Count;
         if(hat&&(i==4||i==5)){br.BaseStream.Seek(n*68+f*4,SeekOrigin.Current);continue;}
         mats.Add(Surface(i,name,name=="mentor"));
         for(int j=0;j<n;j++){
            var p=Vec(br);pos.Add(p);nor.Add(Vec(br));uv.Add(new Vector2(br.ReadSingle(),br.ReadSingle()));
            for(int k=0;k<3;k++)shapes[k].Add(Vec(br));
            Vector3 ctr=new Vector3(Sign(p.x)*.032f,.128f,.093f);
            shapes[3].Add(i==1?Quaternion.Euler(0,9,0)*(p-ctr)-(p-ctr):Vector3.zero);
         }
         int[] ix=new int[f];for(int j=0;j<f;j++)ix[j]=br.ReadInt32()+offset;
         indices.Add(ix);
       }
    }
    m.SetVertices(pos);Color32[] white=new Color32[pos.Count];for(int j=0;j<white.Length;j++)white[j]=new Color32(255,255,255,255);m.colors32=white;m.SetUVs(0,uv);m.SetNormals(nor);m.subMeshCount=indices.Count;
    for(int i=0;i<indices.Count;i++)m.SetTriangles(indices[i],i);
    string[] keys={"Speech","Lids","Furrow","Gaze"};
    for(int i=0;i<4;i++)m.AddBlendShapeFrame(keys[i],100,shapes[i].ToArray(),null,null);
    m.RecalculateBounds();
    a=new Mold {mesh=m,layers=mats.ToArray()};templates[key]=a;return a;
 }
 static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 public Portrait(Transform parent,string name,bool cap=false){
    var a=Read(name,cap);
    var go=new GameObject("Face • "+name);go.transform.SetParent(parent,false);
    if(cap){
       go.transform.localPosition=new Vector3(0,-.071f,.008f);go.transform.localScale=new Vector3(1.01f,1.025f,.978f);
    }else{
       go.transform.localPosition=new Vector3(0,-.004f,-.005f);go.transform.localScale=new Vector3(1.01f,1.046f,1.026f);
    }
    skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=a.mesh;skin.sharedMaterials=a.layers;
    skin.localBounds=new Bounds(Vector3.up*.126f,Vector3.one*.365f);
    skin.shadowCastingMode=ShadowCastingMode.TwoSided;
 }
 public void Act(float talk,float blink,float gaze,float tension){
    skin.SetBlendShapeWeight(0,Clamp01(talk)*73);
    skin.SetBlendShapeWeight(1,Clamp01(blink)*100);
    skin.SetBlendShapeWeight(2,Clamp01(tension)*98);
    skin.SetBlendShapeWeight(3,Clamp(gaze,-1,1)*100);
 }
}
