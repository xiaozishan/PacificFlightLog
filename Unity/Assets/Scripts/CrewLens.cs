using UnityEngine;
using static UnityEngine.Mathf;

// Two continuous human-scale shots, in deck coordinates. The second is
// fixed for the change of support, then pans to let the man walk through
// the frame. Do not attach it to the spine or the planted boot.
public partial class Sortie {
    void CrewLens(float time){
        bool forward=time>=9;
        float q=forward?time-9+156.78f:time;
        deckReel=true;Frame(q);
        var deck=Ship(0).transform;
        cam.nearClipPlane=.064f;
        if(!forward){
            float drift=S(0,9,time);
            var p=Stations[0]+new Vector3(3.40f-.16f*drift,1.12f+.18f*drift,-1.12f-.19f*drift);
            var target=Stations[0]+new Vector3(0,.994f,.18f);
            View(deck.TransformPoint(p),deck.TransformPoint(target),38);
        }else{
            var start=Stations[7];
            float walk=Min(5.4f,Airstream.Bend(q-164.7f,.59f)*1.19f);
            Vector3 stride=Quaternion.Euler(0,-30,0)*Vector3.forward;
            var p=start+new Vector3(-4.55f,.84f,-1.25f)+stride*(walk*.63f);
            var target=start+Vector3.up*.956f+stride*(.21f+walk*.78f);
            View(deck.TransformPoint(p),deck.TransformPoint(target),30.7f);
        }
    }
}
