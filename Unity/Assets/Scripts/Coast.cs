using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Original fictional flying school on a continuous 43 km stretch of coast.
// Coast.py bakes the geometry, parcel boundaries, roads and runway paint.
// Coordinates are in metres, already in the world's +Z-forward convention.
public sealed class Coast {
    public readonly GameObject obj;
    static Texture2D Sheet(string id){
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
        if(!tex.LoadImage(Cargo.Bytes(Path.Combine(Application.streamingAssetsPath,id+".png")),true))
            throw new InvalidDataException(id);
        tex.name=id;tex.anisoLevel=8;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
        return tex;
    }
    public Coast(){
        obj=new GameObject("Home coast • flying school 35 / 17");
        var mats=new Material[4];
        for(int i=0;i<mats.Length;i++){
            mats[i]=Hangar.ShaderMat(i==2?"CoastSurf":"Coast");
            if(i!=2)mats[i].SetFloat("_Kind",i);
        }
        mats[0].SetTexture("_Land",Sheet("CoastLand"));
        mats[0].SetTexture("_Field",Sheet("CoastField"));
        using(var file=new BinaryReader(Cargo.Open(Path.Combine(Application.streamingAssetsPath,"Coast.bin")))){
            if(file.ReadInt32()!=0x434f4153)throw new InvalidDataException("Coast mesh format");
            int n=file.ReadInt32();
            for(int i=0;i<n;i++){
                int kind=file.ReadInt32(),letters=file.ReadInt32(),vertices=file.ReadInt32(),indices=file.ReadInt32();
                string label=new string(file.ReadChars(letters));
                var m=new Mesh{name=label,indexFormat=vertices>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertexBufferParams(vertices,
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                    new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4));
                var interleaved=file.ReadBytes(20*vertices);
                m.SetVertexBufferData(interleaved,0,0,interleaved.Length,0,MeshUpdateFlags.DontRecalculateBounds);
                var list=new int[indices];
                System.Buffer.BlockCopy(file.ReadBytes(indices*4),0,list,0,indices*4);
                m.SetIndices(list,MeshTopology.Triangles,0,true);
                m.RecalculateBounds();m.UploadMeshData(true);
                var part=new GameObject(label);
                part.transform.SetParent(obj.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=m;
                var renderer=part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=mats[kind];renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
        }
    }
}
