using UnityEngine;

// Built-in forward renderer, perspective camera with DepthTextureMode.Depth.
// Hide Ocean's sky and surface. Keep Conditions() and Spectrum.Update() running.
// Depth is positive below sea level. Speed is signed metres / second.
public sealed class Subsea {
    Material water;
    static readonly int eyeID=Shader.PropertyToID("_SeaEye");
    static readonly int aimID=Shader.PropertyToID("_SeaAhead");
    static readonly int acrossID=Shader.PropertyToID("_SeaAcross");
    static readonly int upID=Shader.PropertyToID("_SeaUp");
    static readonly int localID=Shader.PropertyToID("_SeaToBoat");
    static readonly int positionID=Shader.PropertyToID("_SeaAtBoat");
    static readonly int runID=Shader.PropertyToID("_SeaRun");

    public Subsea(){
        var fx=Resources.Load<Shader>("Shaders/Subsea");
        if(fx && fx.isSupported)
            water=new Material(fx){hideFlags=HideFlags.HideAndDontSave};
    }

    public void Render(RenderTexture src,RenderTexture dest,Camera lens,Transform submarine,
                       float time,float depth,float speed){
        if(!water || !lens || !submarine || lens.orthographic){
            Graphics.Blit(src,dest);
            return;
        }
        // The three rays carry a forward component of one in camera space.
        // Scale by eye-Z before taking length. Blit itself uses an ortho camera.
        var view=lens.transform;
        var p=lens.projectionMatrix;
        var right=view.right/p.m00;
        var up=view.up/p.m11;
        var pos=view.position;
        water.SetVector(eyeID,pos);
        water.SetVector(aimID,view.forward+right*p.m02+up*p.m12);
        water.SetVector(acrossID,right);
        water.SetVector(upID,up);
        water.SetVector(positionID,submarine.InverseTransformPoint(pos));
        water.SetMatrix(localID,submarine.worldToLocalMatrix);
        water.SetVector(runID,new Vector4(time,Mathf.Max(0,depth),speed,lens.farClipPlane));
        Graphics.Blit(src,dest,water,0);
    }

    public void Dispose(){
        if(water)Object.Destroy(water);
        water=null;
    }
}
