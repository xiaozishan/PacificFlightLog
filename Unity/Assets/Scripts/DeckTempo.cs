using UnityEngine;
using static UnityEngine.Mathf;

public partial class Sortie {
    // Editorial time only. The game and the ordinary documentary clip retain
    // the 170 s clock shared by the tires, propellers, deck hands and sea.
    const float TempoLength=98;
    static readonly float[] TimedBow={15.72f,25.88f,36.34f,45.05f,51.75f,57.09f,61.50f,65.50f,69.10f,72.50f,75.75f,78.84f,81.88f,85.04f,91.25f};
    static readonly float[] TimedSpeed={1,1,1,1.07f,1.19f,1.29f,1.39f,1.47f,1.55f,1.63f,1.68f,1.74f,1.72f,1.50f,1};
    // C2 Hermite interpolation. The extra time is taken out of the gaps,
    // easing back into the legible part of each aircraft's takeoff.
    static float DeckClock(float time){
        if(time<=TimedBow[2])return time;
        int end=3;
        while(end<TimedBow.Length&&time>TimedBow[end])end++;
        if(end==TimedBow.Length)return time+(LongDeck-TempoLength);
        int i=end-1;
        float d=TimedBow[end]-TimedBow[i],u=(time-TimedBow[i])/d;
        float a=TimedSpeed[i]*d,b=TimedSpeed[end]*d;
        float extra=ClearBow[end]-ClearBow[i]-(a+b)*.5f;
        return ClearBow[i]+a*u+(b-a)*u*u*u*(1-.5f*u)+extra*u*u*u*(10+u*(-15+6*u));
    }
}
