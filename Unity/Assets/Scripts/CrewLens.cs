using UnityEngine;
using static UnityEngine.Mathf;

// A diagnostic pass over the actual carrier choreography. It uses the same
// ship, wind, clock and animated people as the ordered squadron launch.
public partial class Sortie {
    void CrewLens(float time){
        float q=time<9?time:time<15?time-9+162.91f:time-15+2.28f;
        deckReel=true;
        Frame(q);
        int index=time>=9 && time<15 ? 7 : 0;
        var tr=crew[index].obj.transform;
        var deck=Ship(0).transform;
        cam.nearClipPlane=.044f;
        if(time<9){
            var track=Quaternion.Euler(0,77-12*time,0);
            var p=tr.TransformPoint(Vector3.up*.979f+track*Vector3.forward*2.92f);
            View(p,tr.TransformPoint(0,.99f,0),43.5f);
        }else if(time<15){
            var p=tr.position+deck.TransformVector(-2.34f,1.067f,1.94f);
            View(p,tr.position+deck.up*.898f,38.6f);
        }else{
            var p=tr.TransformPoint(Quaternion.Euler(0,118f+(time-15)*15,0)*new Vector3(0,1.588f,1.993f));
            View(p,tr.TransformPoint(0,1.41f,0),37);
        }
    }
}
