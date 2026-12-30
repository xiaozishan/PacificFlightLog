using UnityEngine;
using static UnityEngine.Mathf;

// Smooth, band-limited gusts. Sampling by simulation time allows the
// cinematics to be scrubbed and multisampled without a frame of random walk.
public static class Airstream {
 static float Knot(int n,int seed){
    uint a=unchecked((uint)n * 747796405u + (uint)seed*2891336453u+27703u);
    a=unchecked(((a>>((int)(a>>28)+4))^a)*277803737u);
    return ((a>>22)^a)/2147483648f-1;
 }
 public static float N(float t,int seed){
    int k=FloorToInt(t);float x=t-k;
    return LerpUnclamped(Knot(k,seed),Knot(k+1,seed),x*x*x*(x*(x*6-15)+10));
 }
 public static float Gust(float t,int id){
    return N(t*.65f,id)*.64f+N(t*1.43f,id+57)*.3f+N(t*3.23f,id+94)*.145f+N(t*6.16f,id+401)*.055f;
 }
 // Integrated smoothstep. Position, velocity, acceleration match the
 // incoming and outgoing line exactly at both ends of the blend.
 public static float Bend(float x,float width){
    if(x>=width)return x;if(x<=-width)return 0;
    float u=(x+width)*.5f/width;return width*u*u*u*(2-u);
 }
 public static Vector3 Drift(float t,int id){
    int k=31*id+173;
    float g=t-.179f*(id%6);
    float x=.61f*N(.49f*g,4)+.41f*N(.74f*t,k)+.10f*N(1.48f*t,k+1);
    float y=.34f*N(.69f*g,5)+.21f*N(.79f*t,k+2)+.063f*N(1.32f*t,k+3)+.021f*N(2.15f*t,k+5);
    float z=.43f*N(.53f*t,k+7);
    return new Vector3(x,y,z);
 }
 public static Quaternion Buffeting(float t,int id,float k=1){
    float u=t-.205f*(id%6);
    int n=18*id+61;
    return Quaternion.Euler(k*(Gust(u,7)*.56f+Gust(t,n)*.44f),k*Gust(t,n+1)*.48f,
            k*(1.42f*Gust(u,15)+1.93f*Gust(t,n+2)));
 }
 public static Vector3 Wind(float t,float rain,float altitude,int n=0){
    float w=(.58f+.82f*rain)*Lerp(.54f,1,InverseLerp(0,90,altitude));
    return new Vector3(Gust(t,130+n)*1.62f,Gust(t,64+n)*1.11f,Gust(t,20+n)*1.8f)*w;
 }
 public static Quaternion Camera(float t,int lens,float strength=1){
    return Quaternion.Euler(strength*(N(t*1.8f,15+lens)*.17f+.048f*N(t*4.1f,574+lens)),strength*N(t*1.7f,170+lens)*.2f,
       strength*(.33f*N(.84f*t,908+lens)+.075f*N(4.28f*t,906+lens)));
 }
}
