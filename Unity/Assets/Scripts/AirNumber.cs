using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Visual reconstruction only. The sequence is not a historical aircraft roster.
// Shares each F4U's original paint, relief and geometry. The two small shared
// atlases contain differences for the left and right body, cowl and rudder.
public static class AirNumber {
    static readonly Dictionary<Material,Material[]> variants = new Dictionary<Material,Material[]>();
    static Texture2D paint,height;
    static Shader shader;
    static bool missing;

    static bool Load(){
        if(paint && height && shader)return true;
        if(missing)return false;
        var root=Application.streamingAssetsPath;
        var sheet=Path.Combine(root,"VF84.png");
        var depth=Path.Combine(root,"VF84Height.bytes");
        shader=Resources.Load<Shader>("Shaders/VF84");
        if(!shader || !shader.isSupported || !Cargo.Has(sheet) || !Cargo.Has(depth)){
            missing=true;
            Debug.LogWarning("VF-84 number resources not found. Keeping original markings.");
            return false;
        }
        var red=Cargo.Bytes(depth);
        var c=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
        if(red.Length!=384*672 || !c.LoadImage(Cargo.Bytes(sheet),true) || c.width!=1024 || c.height!=1792){
            Object.Destroy(c);
            missing=true;
            Debug.LogWarning("Unexpected VF-84 tile dimensions. Keeping original markings.");
            return false;
        }
        paint=c;
        height=new Texture2D(384,672,TextureFormat.R8,true,true);
        height.SetPixelData(red,0);
        height.Apply(true,true);
        paint.name="VF-84 tactical numbers";
        height.name="VF-84 relief";
        foreach(var t in new[]{paint,height}){
            t.filterMode=FilterMode.Trilinear;
            t.wrapMode=TextureWrapMode.Clamp;
            t.anisoLevel=8;
        }
        return true;
    }

    static void Paint(Transform part,int slot){
        if(!part || !part.TryGetComponent<MeshRenderer>(out var renderer))return;
        var current=renderer.sharedMaterial;
        if(!current)return;
        if(!variants.TryGetValue(current,out var set)){
            if(slot==0 || current.name!="navyPaint_F4U-1D")return;
            set=new Material[15];
            set[0]=current;
            variants[current]=set;
        }
        if(!set[slot]){
            if(!Load())return;
            int tile=slot-1;
            var mat=new Material(set[0]);
            mat.shader=shader;
            mat.name="navyPaint_F4U-1D / "+(slot+110);
            mat.SetTexture("_VF84Paint",paint);
            mat.SetTexture("_VF84Height",height);
            mat.SetVector("_VF84Origin",new Vector4((tile&1)*512,(tile>>1)*256,0,0));
            variants[mat]=set;
            set[slot]=mat;
        }
        if(current!=set[slot])renderer.sharedMaterial=set[slot];
    }

    // Call once after Hangar.Get("f4u") or Hangar.Get("f4ul"). 110 restores
    // both unmodified materials. Calling again with a different ID is safe.
    public static void Mark(GameObject plane,int number){
        if(!plane || number<110 || number>124)return;
        var root=plane.transform;
        Paint(root.Find("airframe"),number-110);
        Paint(root.Find("rudder"),number-110);
    }
}
