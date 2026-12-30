// 6 April inbound screen and the two US fleet boats. Metres, -Z forward.
import * as THREE from 'three'
import {escort, EscortBatch, EscortMotion} from './escorts.js'

export function screen(id){
 if(['hanazuki','maki','kaya','shiga','cd194'].includes(id))return escort(id)
 if(id==='threadfin'||id==='hackleback')return fleetBoat(id)
 throw Error('Unknown Bungo screen unit '+id)
}
function fleetBoat(id){
 const f=id==='threadfin'
 const group=new THREE.Group()
 const length=94.996,beam=8.3058,draught=4.6482,half=length*.5
 group.name=f?'USS Threadfin · SS-410':'USS Hackleback · SS-295'
 group.userData={id,length,beam,draught,shipClass:'Balao',periscopeTip:[0,14.48,-10.86]}
 const b=Array.from({length:12},(_,i)=>new EscortBatch(i))
 const motion=new EscortMotion(group,b)
 const [hull,timber,paint,metal,glass,bottom,brass,cloth,wood,wire,gun,fit]=b
 const p=(x,y,z)=>new THREE.Vector3(x,y,z), sides=[-1,1],tau=2*Math.PI,{cos,sin,min,max,abs}=Math
 const coal=0x1b242b,slate=0x465158,dark=0x29343b,mid=0x68737a,pale=0x85929b,navy=0x38444b,
   grey=f?0x687781:0x61707b,red=0x743d31,gold=0x997c47,ink=0x121a21,oak=0x505150
 function loft(m,low,high,c,ends=3,upper=c){
  const n=low.length
  for(let i=0;i<n;i++){
   const j=(i+1)%n
   m.face(low[i],high[i],high[j],low[j],c)
  }
  for(let i=1;i<n-1;i++){
   if(ends&1)m.face(low[0],low[i],low[i+1],null,c,.76)
   if(ends&2)m.face(high[0],high[i+1],high[i],null,upper)
  }
 }
 function box(x,y,z,w,h,d,c=slate,m=paint){
  const a=w*.5,b=d*.5
  const side=yy=>[p(x+a,yy,z+b),p(x-a,yy,z+b),p(x-a,yy,z-b),p(x+a,yy,z-b)]
  loft(m,side(y),side(y+h),c)
 }
 function tube(a,b,r,c=dark,m=metal,rt=r,n=8,end=3){
  if(Array.isArray(a))a=p(...a)
  if(Array.isArray(b))b=p(...b)
  const d=b.clone().sub(a).normalize()
  const u=(abs(d.y)>.92?p(1,0,0):p(0,1,0)).cross(d).normalize(),v=u.clone().cross(d)
  const ring=(pos,radius)=>Array.from({length:n},(_,j)=>pos.clone().addScaledVector(u,radius*cos(tau*j/n)).addScaledVector(v,radius*sin(tau*j/n)))
  loft(m,ring(a,r),ring(b,rt),c,end)
 }
 function rod(a,b,r=.031,c=dark,m=wire){
  tube(a,b,r,c,m,r,4,0)
 }
 function cyl(x,y,z,r,h,c=slate,m=metal,n=12,s=1){
  tube([x,y,z],[x,y+h,z],r,c,m,r*s,n)
 }
 function oval(x,y,z,w,h,d,c=slate,m=paint,s=1,c1=c){
  const ring=(t,k)=>Array.from({length:26},(_,i)=>p(x+k*w*cos(tau*i/26),t,z+k*d*sin(tau*i/26)))
  loft(m,ring(y,1),ring(y+h,s),c,3,c1)
 }
 // Longitudinal offsets from the surfaced waterplane. Column 1 is moulded
 // half-width at the saddle tanks, 2 is the edge of the casing, 3 is deck height.
 const knots=[
  [-half,.058,.045,3.61,-2.18],[-46.42,.444,.356,3.584,-3.032],
  [-43.2,1.138,.811,3.469,-3.62],[-39.3,1.72,1.16,3.32,-3.949],
  [-35,2.277,1.516,3.21,-4.208],[-29,2.931,1.995,3.023,-4.414],
  [-23,3.48,2.433,2.769,-4.587],[-19.6,3.682,2.839,2.681,-4.623],
  [-17.62,3.801,2.264,2.61,-4.633],[-10.14,4.087,2.179,2.475,-draught],
  [-3.416,beam*.5,2.166,2.327,-draught],[3.1,beam*.5,2.141,2.224,-draught],
  [13,3.818,2.126,2.057,-4.605],[20,3.478,2.049,1.963,-4.41],
  [27,2.931,1.818,1.848,-4.127],[32,2.378,1.593,1.79,-3.862],
  [36.67,1.862,1.471,1.624,-3.389],[38.7,1.57,1.187,1.603,-3.141],
  [40.213,1.345,1.043,.871,-2.944],[44,.799,.649,.813,-2.437],
  [46.37,.397,.303,.768,-2.086],[half,.047,.026,.526,-1.733]
 ]
 function shape(z,k){
  let j=1
  while(j<knots.length-1&&z>knots[j][0])j++
  const a=knots[j-1],b=knots[j],before=knots[max(0,j-2)],after=knots[min(knots.length-1,j+1)]
  const s=b[0]-a[0],u=(z-a[0])/s
  return a[k]+(b[k]-a[k])*u*u*(3-2*u)+(1-u)*u*s*((1-u)*(b[k]-before[k])/(b[0]-before[0])-u*(after[k]-a[k])/(after[0]-a[0]))
 }
 const deck=z=>shape(z,3),edge=z=>min(shape(z,1)*.94,shape(z,2))
 function section(z,side){
  const w=shape(z,1),d=edge(z),h=deck(z),bot=shape(z,4),
    dz=2.127*max(0,1-(z+half)/12)**1.31-.632*max(0,(z-42)/5.5)
  const t=1-.28*max(0,1-(z+half)/14)-.36*max(0,(z-35)/12.5)
  const profile=[[0,h+.047,0],[d*.96,h+.017,0],[d,h-.039,0],[d,h*.64,.23],[d*.991,h*.524,.37],
   [d+(w-d)*.49,h*.472,.462],[d+(w-d)*.808,h*.391,.539],[w*.962,h*.244,.71],
   [w*.984,h*.128,.82],[w*.998,.061,.961],[w,.005,1],[w*.998,bot*.074,1.07],
   [w*.99,bot*.185,1.155],[w*.963,bot*.304,1.29],[w*.907,bot*.46,1.435],
   [w*.816,bot*.611,1.522],[w*.688,bot*.747,1.606],
   [w*.529,bot*.858,1.75],[w*.38,bot*.94,1.811],[w*.191,bot*.981,1.92],[0,bot,1.951]]
  return profile.map(([x,y,k])=>p(x*side*(1-(1-t)*max(0,-y)/(-bot)),y,z+dz*k))
 }
 const qs=[]
 for(let i=0;i<knots.length-1;i++){
  const z=knots[i][0],span=knots[i+1][0]-z,n=Math.ceil(span/1.187)
  for(let j=0;j<n;j++)qs.push(z+span*j/n)
 }
 qs.push(half)
 const colors=[oak,slate,grey,grey,slate,slate,navy,navy,dark,coal,ink,coal,coal,coal,coal,coal,dark,dark,coal,coal]
 const rows=colors.length
 for(const s of sides){
  let l
  for(const z of qs){
   const r=section(z,s)
   if(l)for(let k=0;k<rows;k++){
    const mat=k===0?timber:k<10?hull:bottom
    const q=colors[k],tint=.961+.038*cos(z*5.718+k*9.271)
    if(s>0)mat.face(l[k],r[k],r[k+1],l[k+1],q,tint)
    else mat.face(r[k],l[k],l[k+1],r[k+1],q,tint)
   }
   l=r
  }
 }
 for(let t of sides){
  const a=section(half*t,t),b=section(half*t,-t)
  for(let k=1;k<rows;k++)hull.face(a[k],b[k],b[k+1],a[k+1],colors[k])
 }
 // Teak grating and the repeated flood slots are aligned to the casing curve.
 for(let s of sides){
  for(let i=1;i<qs.length;i++){
   const a=qs[i-1],b=qs[i]
   const point=(v,dx)=>p(s*edge(v)*dx,deck(v)+.053-.029*dx,v)
   for(let k=1;k<=9;k++){
    const w=k/10
    const a0=point(a,w-.006),a1=point(a,w+.006),b0=point(b,w-.006),b1=point(b,w+.006)
    if(s>0)wood.face(a0,b0,b1,a1,coal)
    else wood.face(b0,a0,a1,b1,coal)
   }
  }
  for(let j=0;j<94;j++){
   const z=-40.14+j*.868
   if(abs(z+34.61)<1.32||z>37.68||abs(z+19.4)<1.953)continue
   const opening=(u,h,offset=.026)=>p(s*(edge(u)+offset),deck(u)*.664+h,u)
   const band=(w,h,c,dy)=>{
     const a=opening(z-w,-h,dy),b=opening(z+w,-h,dy),q=opening(z+w,h,dy),d=opening(z-w,h,dy)
     if(s>0)fit.face(a,d,q,b,c)
     else fit.face(b,q,d,a,c)
   }
   band(.292,.122,pale,.041)
   band(.262,.099,ink,.056)
  }
  for(let z=-38.6;z<35;z+=2.606){
   const h=deck(z)+.068,x=s*edge(z)*.939
   rod([x,h,z],[x,h+.807,z],.032,mid)
   let z1=z+2.606,x1=s*edge(z1)*.939
   if(z1>35)rod([x1,deck(z1),z1],[x1,deck(z1)+.875,z1],.032,mid)
   for(let q of [.41,.807])rod([x,h+q,z],[x1,deck(z1)+.068+q,z1],.016,dark)
  }
  // Fore and aft planes, shafts and twin screws.
  const y=-2.219,x=1.453*s
  tube([x*.758,y+.511,24.09],[x,y,40.534],.151,slate,metal,.144,11)
  for(const k of sides)tube([x,y,39.532],[x+1.184*s*k,-.761,37.21],.103,navy,metal,.173)
  motion.take(motion.screw(x,y,40.531),()=>{
  tube([x,y,39.751],[x,y,41.405],.27,gold,brass,.049,12)
  for(let j=0;j<4;j++){
   const a=tau*j/4+s*.671
   const at=(r,q,d)=>p(x+r*cos(a+q*s),y+r*sin(a+q*s),40.531+d*s)
   const profile=[at(.12,-.43,-.11),at(.777,-.12,.169),at(1.277,.029,.224),at(1.398,.183,.068),at(1.318,.419,-.152),at(.817,.541,-.202),at(.175,.47,-.059)]
   for(let n=2;n<profile.length;n++){
    brass.face(profile[0],profile[n-1],profile[n],null,gold)
    brass.face(profile[0],profile[n],profile[n-1],null,gold)
   }
  }
  })
  const blade=[[-.159,42.059],[1.45,42.405],[3.693,43.374],[3.806,44.804],[3.572,45.382],[.423,45.543]]
  const layer=y=>blade.map(([x,z])=>p(s*x,y,z))
  const low=layer(-1.009),high=layer(-.813)
  if(s<0){low.reverse();high.reverse()}
  motion.take(motion.node('NavySternPlane'+(s<0?1:2),s*.893,-.956,43.218),()=>{
   loft(paint,low,high,slate)
   tube([s*.893,-.956,43.218],[3.609*s,-.956,43.949],.093,mid,metal,.062)
  })
  tube([s*1.267,-.227,-34.635],[s*2.41,-.227,-34.635],.209,mid,metal,.259)
  // Bow planes stowed up alongside the casing.
  const flap=(x)=>[p(x*s,-.185,-35.655),p(x*s,-.17,-33.274),p(x*s,2.041,-33.927),p(x*s,2.483,-34.577),p(x*s,2.323,-35.735)]
  const a=flap(2.494),b=flap(2.329)
  if(s>0){a.reverse();b.reverse()}
  motion.take(motion.node('NavyBowPlane'+(s<0?1:2),s*2.41,-.227,-34.635),()=>{
   loft(paint,a,b,grey)
   tube([s*2.487,-.024,-34.488],[s*2.483,2.229,-34.783],.052,mid,metal,.043)
  })
  // A pair per deck, six forward, four aft. The marker records the axis
  // at the outer door, not the origin of a long inboard tube.
  for(let i=0;i<5;i++){
   const bow=i<3,dir=bow?-1:1
   const y=bow?-1.213-i*.733:-.339-(i-3)*1.218,x=s*(bow?.602:.573)
   const z=bow?-44.187+i*.483:45.29-(i-3)*.421
   tube([x,y,z-dir*2.46],[x,y,z],.332,coal,metal,.318,16)
   tube([x,y,z],[x,y,z+dir*.067],.331,slate,metal,.323,16)
   tube([x,y,z+dir*.067],[x,y,z+dir*.075],.272,ink,metal,.269,16)
   tube([x,y,z+dir*.075],[x,y,z+dir*.086],.231,dark,metal,.225,16)
   motion.node('NavyTube'+(i*2+(s<0?1:2)),x,y,z+dir*.086,group,bow?0:Math.PI)
  }
 }
 // Floodable fairings close the space between the staggered outer doors.
 // Loft each section back into the forebody / stern skeg. Leave the gap
 // between the two after tube levels free for the sternplane bearings.
 for(const bow of [true,false]){
  const levels=bow?[
     [-3.3,-42.06,.36],[-3.105,-42.754,.81],[-2.935,-42.998,.983],
     [-2.517,-43.023,1],[-2.272,-43.304,1.012],[-1.711,-43.551,1.033],
     [-1.417,-43.912,1.03],[-.951,-44.097,.995],[-.751,-44.059,.821],
     [-.41,-43.498,.512],[.12,-42.814,.274]
   ]:[
     [-2.09,43.873,.39],[-1.913,44.58,.827],[-1.767,44.74,.925],
     [-1.239,44.726,.917],[-.9,44.482,.868],[-.67,45.018,.909],
     [-.112,45.159,.94],[.085,45.12,.821],[.378,44.143,.578]
   ]
  const dir=bow?-1:1
  function layer([y,z,w]){
    const out=[[1.15,3.96],[-1.15,3.96],[-1.09,.7],[-1,.259],[-.879,.041],[-.763,0],[0,-.041],[.763,0],[.879,.041],[1,.259],[1.09,.7]]
      .map(([x,d])=>p(x*w,y,z-dir*d))
    return bow?out:out.reverse()
  }
  for(let i=1;i<levels.length;i++)loft(bottom,layer(levels[i-1]),layer(levels[i]),coal,(i===1?1:0)+(i===levels.length-1?2:0))
 }
 // The single balanced rudder drops from the sternplane fairing.
 const rudder=[
  [-.891,43.856],[-1.087,46.647],[-3.546,46.16],[-4.194,45.485],[-4.163,43.304],[-3.016,42.88]
 ]
 const plate=x=>rudder.map(([y,z])=>p(x,y,z))
 motion.take(motion.node('NavyRudder',0,-.85,43.511),()=>{
  loft(paint,plate(-.123),plate(.123),coal)
  tube([0,-.85,43.511],[0,-3.99,43.511],.17,navy,metal,.102,10)
 })
 // Access covers, mooring bitts, tank vents and capstans.
 function hatch(x,z,s=1){
  const h=deck(z)+.063
  cyl(x,h,z,.576*s,.106,navy,metal,18)
  cyl(x,h+.106,z,.48*s,.098,mid,fit,18)
  cyl(x,h+.204,z,.196*s,.046,coal,metal,10)
  for(let i=0;i<8;i++)cyl(x+.399*s*cos(tau*i/8),h+.198,z+.399*s*sin(tau*i/8),.039,.054,pale,fit,5)
 }
 for(const z of [-29.28,-21.47,-3.631,f?2.166:5.498,27.47,34.63])hatch(0,z,z>29?.673:1)
 for(const z of [-35.87,-32.603,19.903,26.42,31.729]){
  for(const s of sides){
   const x=s*edge(z)*.752,y=deck(z)+.049
   box(x,y,z,.456,.108,1.055,dark,fit)
   for(let q of sides){
    cyl(x,y+.095,z+q*.293,.132,.301,slate,fit,7)
    cyl(x,y+.371,z+q*.293,.161,.066,mid,fit,8)
   }
  }
 }
 for(let i=0;i<8;i++){
  const z=4.923+1.846*i
  for(const s of sides){
   const x=s*.959,y=deck(z)+.047
   box(x,y,z,.936,.087,1.329,slate,fit)
   for(let k=-4;k<=4;k++)box(x,y+.085,z+k*.131,.763,.038,.077,ink,fit)
  }
 }

 // Low cut-away late-war fairwater, opposed gun galleries and the open bridge.
 const deckLevel=4.641
 motion.node('NavyBridge',0,7.92,-11.96)
 function stadium(x,z,w,d,y){
  let out=[]
  for(let end of [1,-1])for(let i=0;i<=10;i++){
   let a=Math.PI*i/10+(end===1?0:Math.PI)
   out.push(p(x+w*cos(a),y,z+end*(d-w)+sin(a)*w))
  }
  return out
 }
 loft(paint,stadium(0,-9.57,1.296,5.738,2.194),stadium(0,-9.57,1.331,5.901,deckLevel-.185),grey)
 loft(paint,stadium(0,-9.57,1.694,6.329,deckLevel-.185),stadium(0,-9.57,1.712,6.341,deckLevel),slate,3,navy)
 const outline=stadium(0,-9.57,1.659,6.283,deckLevel)
 for(let i=0;i<outline.length;i++){
  const a=outline[i],d=outline[(i+1)%outline.length]
  if(a.distanceTo(d)>2.17)continue
  for(let h of [.419,.789])rod(a.clone().add(p(0,h,0)),d.clone().add(p(0,h,0)),.028,mid)
  if(i%2===0)rod(a,a.clone().add(p(0,.818,0)),.037,pale)
 }
 for(let s of sides){
  box(s*1.327,2.63,-9.57,.149,.186,7.43,slate,metal)
  for(let i=0;i<8;i++){
   let z=-13.191+i*1.041
   box(s*1.387,3.531,z,.179,.481,.538,slate,fit)
   box(s*1.488,3.673,z,.033,.255,.371,dark,fit)
   rod([s*1.313,3.959,z],[s*1.677,deckLevel-.168,z],.06,mid)
  }
  const za=-7.838
  for(const z of [za-.228,za+.228])rod([s*1.447,deck(za),z],[s*1.447,deckLevel,z],.033,mid)
  for(let i=0;i<8;i++)rod([s*1.457,2.604+i*.244,za-.227],[s*1.457,2.604+i*.244,za+.227],.038,pale)
  for(let h of [.411,.797])rod([s*1.65,deckLevel+h,-14.194],[s*1.65,deckLevel+h,-4.942],.027,mid)
  for(let z=-13;z<=-5;z+=1.24)rod([s*1.65,deckLevel,z],[s*1.65,deckLevel+.798,z],.033,mid)
 }
 loft(paint,stadium(0,-10.256,1.304,2.707,deckLevel),stadium(0,-10.256,1.191,2.568,6.21),grey)
 loft(paint,stadium(0,-10.256,1.197,2.574,6.21),stadium(0,-10.256,1.252,2.62,6.347),pale,3,coal)
 for(let s of sides){
  box(s*.852,6.324,-11.414,.164,.372,.18,dark)
  for(let i of sides)tube([s*.852+.091*i,6.712,-11.822],[s*.852+.091*i,6.652,-11.248],.09,coal,metal,.052)
  tube([s*1.181,5.505,-10.74],[s*1.361,5.51,-10.74],.154,dark,metal,.147)
  tube([s*1.361,5.51,-10.74],[s*1.397,5.51,-10.74],.125,0x234857,glass,.125)
 }
 // Two periscopes, braced shears, aft SD aerial, SJ parabolic antenna.
 for(const [i,z] of [-10.86,-9.716].entries()){
  const h=i?11.752:14.48
  cyl(0,6.291,z,.253,3.472,slate,metal,12,.814)
  cyl(0,9.682,z,.236,.086,coal,metal,14)
  const scope=motion.node(i?'NavyPeriscope2':'NavyPeriscope',0,9.736,z)
  motion.node(i?'NavyScopeEye2':'NavyScopeEye',0,h-.155-9.736,-.22,scope)
  motion.take(scope,()=>{
   cyl(0,9.736,z,.116,h-9.736,pale,metal,12,.661)
   cyl(0,h-.309,z,.136,.309,slate,metal,10)
   cyl(0,h-.383,z,.108,.071,coal,metal,10)
   tube([0,h-.155,z],[0,h-.155,z-.144],.106,coal,metal,.092)
   tube([0,h-.155,z-.144],[0,h-.155,z-.168],.087,0x193545,glass,.08)
  })
  for(let k of sides)tube([k*.608,6.291,z],[k*.258,9.652,z],.087,mid,metal,.062)
 }
 for(let j=0;j<4;j++)box(0,6.941+j*.828,-10.279,.569,.103,1.624,dark,metal)
 for(let s of sides){
  rod([s*.53,6.596,-10.871],[s*.266,9.653,-9.724],.044,pale)
  rod([s*.53,6.596,-9.724],[s*.266,9.653,-10.871],.044,pale)
 }
 const sj=f?-8.633:-8.4
 cyl(0,deckLevel,sj,.209,5.095,slate,metal,10,.733)
 cyl(0,9.733,sj,.189,.599,mid,metal,11)
 const dish=(a,k)=>p(.696*k*cos(a),10.174+.446*k*sin(a),sj-.33*k*k)
 for(let i=0;i<16;i++){
  const a=tau*i/16,b=tau*(i+1)/16
  metal.face(dish(0,0),dish(a,1),dish(b,1),null,navy)
  metal.face(dish(0,0),dish(b,1),dish(a,1),null,mid)
  rod(dish(a,1),dish(b,1),.031,pale)
  if(i%4===0)rod(dish(a,1),[0,10.174,sj-.787],.017,dark)
 }
 const sd=f?-6.877:-6.491
 cyl(0,deckLevel,sd,.134,5.557,mid,metal,10,.809)
 cyl(0,10.161,sd,.098,1.437,pale,metal,9,.483)
 for(let h of [11.172,11.389])rod([-.54,h,sd],[.54,h,sd],.032,mid)
 for(let x of [-.511,-.243,.243,.511])rod([x,11.067,sd],[x,11.521,sd],.027,mid)
 for(let s of sides){
   const from=p(s*.296,9.383,-9.723),end=p(s*1.22,deck(34.319)+.837,34.319),m=from.clone().lerp(end,.53)
   m.y-=.393
   rod(from,m,.016,dark);rod(m,end,.016,dark)
   rod([s*1.22,deck(34.319),34.319],end,.039,mid)
 }
 // Mk 17 five-inch wet mount, Bofors and Oerlikon positions.
 // NavSource's c.1945 SS-295 photo shows a second 5"/25 aft. The precise
 // refit date and the light-AA fit on 6 April are not confirmed.
 function openGun(z,y,dir,k){
  const main=k>1
  const at=(dx,dy,dz)=>[dx*k,y+dy*k,z+dz*k*dir]
  const mm=main?127:dir<0?40:20
  const mount=motion.gun(mm,0,y+.637*k,z,dir<0?0:Math.PI,.281*k)
  cyl(0,y,z,.631*k,.139*k,slate,gun,12)
  cyl(0,y+.139*k,z,.286*k,.576*k,dark,gun,10,.85)
  motion.take(mount.yaw,()=>{
  box(0,y+.639*k,z,.456*k,.365*k,.872*k,navy,gun)
  for(let s of sides){
    tube(at(s*.229,.918,.015),at(s*.398,.918,.015),.168*k,mid,gun,.171*k)
    rod(at(s*.221,.53,-.176),at(s*.419,.379,-.49),.051*k,slate)
    box(s*.408*k,y+.372*k,z-dir*.51*k,.278*k,.081*k,.283*k,oak,wood)
    if(main){
     rod(at(s*.398,.81,.024),at(s*.485,1.253,.074),.042*k,mid)
     rod(at(s*.485,1.253,.074),at(s*.485,1.29,.337),.047*k,coal)
     tube(at(s*.437,.849,-.047),at(s*.437,.849,.077),.158*k,slate,gun,.166*k)
    }
  }
  },i=>i===8?8:10)
  motion.take(mount.elevation,()=>{
    if(main)tube(at(0,1.128,-.193),at(0,1.128,.837),.111*k,slate,gun,.113*k,10)
    else box(0,y+.941*k,z-dir*.297*k,.164*k,.369*k,.299*k,coal,gun)
    box(0,y+.744*k,z-dir*.385*k,.397*k,.321*k,.488*k,slate,gun)
  },10)
  motion.take(mount.recoil,()=>{
    const line=t=>at(0,.918,t)
    tube(line(-.612),line(.899),k*(main?.189:.123),mid,gun,k*(main?.137:.092),10)
    tube(line(.801),line(2.427),k*(main?.128:.076),navy,gun,k*(main?.077:.043),10)
    tube(line(2.359),line(2.451),k*(main?.089:.069),dark,gun,k*(main?.081:.076),10)
    tube(line(2.451),line(2.458),k*(main?.062:.045),ink,gun,k*(main?.062:.045),10)
  },3)
  mount.muzzle(0,2.458*k)
 }
 openGun(-18.978,deck(-18.978)+.041,-1,1.648)
 if(!f)openGun(1.157,deck(1.157)+.041,1,1.648)
 openGun(-14.431,deckLevel,-1,.973)
 openGun(-4.909,deckLevel,1,.836)
 for(const batch of b)batch.finish(group)
 motion.finish()
 return group
}
