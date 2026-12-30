#ifndef TEN_GO_BANDS
#define TEN_GO_BANDS
// Length in metres. Transform domains are offset AND rotated, not nested octaves.
float extent(int layer){
    return layer==0?1389.73:layer==1?324.381:layer==2?68.8321:layer==3?14.159:2.731;
}
float2 orientation(int layer) {
    return layer==0?float2(.98617,.16575):layer==1?float2(.638365,-.769734):
      layer==2?float2(-.180523,.983571):layer==3?float2(.793201,.60896):float2(-.667589,-.74453);
}
float2 rotateVec(float2 v,float2 r){return float2(dot(v,float2(r.x,-r.y)),dot(v,r.yx));}
#endif
