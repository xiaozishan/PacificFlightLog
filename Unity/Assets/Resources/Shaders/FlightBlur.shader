Shader "TenGo/FlightBlur" {
 Properties { _MainTex("Graded image",2D)="white" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _MainTex_TexelSize;
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  sampler2D_half _CameraMotionVectorsTexture;
  float4 _PreviousU,_PreviousV,_PreviousW,_SeaPlane;
  float4 _ReadDepth; // reciprocal near, far and two near-subject limits
  float4 _Shutter;   // fraction of a frame, height fraction, pixel cap, sample pairs

  // x = reciprocal eye depth, y = opaque geometry mask. A unit normalized
  // depth is the near plane after converting the non-reversed convention.
  float2 rangeAt(float2 uv) {
      float d = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0));
      #if !defined(UNITY_REVERSED_Z)
          d = 1.0-d;
      #endif
      float solid = step(1.e-8,d);
      float inverseZ = lerp(_ReadDepth.y,_ReadDepth.x,d);
      float water = max(0.0,dot(float3(uv,1.0),_SeaPlane.xyz));
      // Do not impose a fake finite depth on a distant sky.
      return float2(lerp(water,inverseZ,solid),solid);
  }
  float2 cameraVelocity(float2 uv,float inverseZ) {
      // Project last frame's relative eye position. invZ = 0 removes translation.
      float4 p = float4(uv,1.0,inverseZ);
      float w = dot(p,_PreviousW);
      if(w < .25) return 0;
      return uv - float2(dot(p,_PreviousU),dot(p,_PreviousV))/w;
  }
  float2 motionAt(float2 uv) {
      return tex2Dlod(_CameraMotionVectorsTexture,float4(uv,0,0)).rg;
  }
  float farEnough(float inverseZ) {
      return 1.0 - smoothstep(_ReadDepth.w,_ReadDepth.z,inverseZ);
  }
  half4 sampleScene(float2 uv) {
      return tex2Dlod(_MainTex,float4(uv,0,0));
  }

  // Reject samples from another surface on both sides of the silhouette.
  // Weights are renormalised, so a bright sky cannot leave a dark fringe.
  float tapWeight(float2 where,float2 depth,float2 velocity,bool movingMesh) {
      float2 at = rangeAt(where);
      float same = 1.0-abs(at.y-depth.y);
      float zmax = max(at.x,depth.x);
      float relative = abs(at.x-depth.x)/max(.000001,zmax);
      float w = same*(1.0-smoothstep(.046,.173,relative))*farEnough(at.x);
      if(movingMesh && w>.001) {
          float2 diff = motionAt(where)-velocity;
          float disagreement = dot(diff,diff)/max(.00000001,dot(velocity,velocity));
          w *= disagreement < 1.14 ? 1.0 - smoothstep(.21,1.14,disagreement) : 0.0;
      }
      return w;
  }
  half4 expose(v2f_img i,bool nativeVectors) {
      float2 p = i.uv;
      half4 center = sampleScene(p);
      float flip = 1.0;
      #if UNITY_UV_STARTS_AT_TOP
          if(_MainTex_TexelSize.y<0) flip = -1.0;
      #endif
      float2 uv = float2(p.x,.5+(p.y-.5)*flip);
      float2 depth = rangeAt(uv);
      float protection = farEnough(depth.x);
      if(protection <= .001) return center;

      // Unity includes the camera contribution in object velocities. In
      // particular, a zero vector on a tracked aircraft must remain zero.
      bool mesh = nativeVectors && depth.y>.5;
      float2 motion = mesh ? motionAt(uv) : cameraVelocity(uv,depth.x);
      float2 pixels = motion * _MainTex_TexelSize.zw;
      float magnitude2 = dot(pixels,pixels);
      if(!(magnitude2>.0001) || !(dot(motion,motion)<.14)) return center;
      float scale = _Shutter.x*protection;
      float limit = min(_Shutter.z,_Shutter.y*_MainTex_TexelSize.w);
      float lengthPx = min(sqrt(magnitude2)*scale,limit);
      if(lengthPx<.67) return center;

      // Ramp in a new sample pair rather than changing the kernel abruptly
      // when a different frame rate shifts the motion by a fraction of a pixel.
      float extent = clamp(lengthPx*.32,1.0,_Shutter.w);
      int pairs = (int)ceil(extent);
      float2 radius = motion*(.5*lengthPx*rsqrt(magnitude2));
      float2 toColor = float2(1.0,flip);
      float2 edge = .5*abs(_MainTex_TexelSize.xy);
      // Depth is point filtered but the graded colour is bilinear. Check
      // the outer texel in that footprint so a dark frame cannot pick up
      // a sliver of sky just before a tap crosses its silhouette.
      float2 fringe = sign(radius)*edge*.999;
      float3 rgb = center.rgb;
      float total = 1.0;
      [loop] for(int k=1; k<=pairs; k++) {
          float t = min(1.0,float(k)/extent);
          float shutter = (1.0-.47*t*t)*saturate(extent+1.0-float(k));
          float2 a = clamp(uv+radius*t,edge,1.0-edge);
          float2 b = clamp(uv-radius*t,edge,1.0-edge);
          float wa = shutter*tapWeight(clamp(a+fringe,edge,1.0-edge),depth,motion,mesh);
          float wb = shutter*tapWeight(clamp(b-fringe,edge,1.0-edge),depth,motion,mesh);
          rgb += sampleScene(p+(a-uv)*toColor).rgb*wa;
          rgb += sampleScene(p+(b-uv)*toColor).rgb*wb;
          total += wa+wb;
      }
      return half4(lerp(center.rgb,rgb/total,smoothstep(.67,1.82,lengthPx)),center.a);
  }
  half4 withMotion(v2f_img i):SV_Target { return expose(i,true); }
  half4 fromDepth(v2f_img i):SV_Target { return expose(i,false); }
  ENDCG

  Pass {
    Name "FULL_VELOCITY"
    CGPROGRAM
    #pragma vertex vert_img
    #pragma fragment withMotion
    #pragma target 3.5
    ENDCG
  }
  Pass {
    Name "DEPTH_REPROJECTION"
    CGPROGRAM
    #pragma vertex vert_img
    #pragma fragment fromDepth
    #pragma target 3.5
    ENDCG
  }
 }
 Fallback Off
}
