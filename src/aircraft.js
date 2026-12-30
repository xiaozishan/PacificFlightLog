// Original aircraft lofts. Dimensions in metres, Y up, forward -Z. Source notes in research/aircraft.md.
import * as THREE from 'three'

const TAU=Math.PI*2, PI=Math.PI, sin=Math.sin, cos=Math.cos, V=THREE.Vector3
const mix=(a,b,u)=>a+(b-a)*u
// Wing/tail stations: distance from centreline, reference height, LE, TE, thickness ratio.
// Fuselage: longitudinal position, half breadth, top, bottom. Includes front lip return.
const shapes={
 f4u:{
  name:'F4U-1D',num:'110',nose:-3.37,end:6.83,r:.734,prop:-2.99,pr:1.995,blades:3,cowl:-1.66,
  wing:[[.44,-.166,-1.16,1.51,.16],[.74,-.24,-1.17,1.51,.16],[.99,-.324,-1.19,1.51,.16],[1.47,-.526,-1.19,1.51,.16],[1.66,-.60,-1.19,1.51,.16],[1.81,-.644,-1.19,1.51,.16],[1.94,-.663,-1.18,1.51,.159],[2.13,-.665,-1.18,1.51,.156],[2.27,-.658,-1.18,1.51,.153],[2.49,-.628,-1.17,1.48,.151],[3.05,-.546,-1.134,1.403,.144],[3.51,-.475,-1.105,1.334,.14],[4.35,-.352,-1.051,1.208,.133],[5.24,-.22,-.99,1.072,.122],[5.52,-.177,-.968,1.002,.119],[5.71,-.148,-.953,.926,.115],[5.9,-.121,-.919,.792,.115],[6.04,-.101,-.841,.634,.115],[6.15,-.083,-.723,.418,.115],[6.22,-.07,-.58,.188,.115],[6.25,-.065,-.34,-.14,.115]],
  fold:2.27,ail:[3.51,5.71,.743],
  body:[[-2.68,.596,.596,-.596],[-2.747,.601,.601,-.601],[-2.775,.63,.63,-.63],[-2.764,.656,.656,-.656],[-2.731,.69,.69,-.69],[-2.644,.715,.715,-.715],[-2.49,.724,.724,-.724],[-1.88,.733,.733,-.733],[-1.66,.734,.734,-.734],[-1.651,.701,.70,-.69],[-1.53,.717,.738,-.711],[-1.32,.72,.748,-.74],[-1.12,.726,.757,-.768],[-.72,.741,.784,-.804],[-.32,.747,.811,-.826],[.14,.74,.839,-.831],[.54,.734,.864,-.82],[.77,.719,.894,-.802],[1.16,.698,.983,-.774],[1.46,.677,1.065,-.747],[1.78,.656,1.142,-.717],[2.025,.64,1.174,-.69],[2.12,.63,1.166,-.68],[2.59,.592,1.107,-.635],[3.14,.539,1.028,-.571],[4.45,.405,.852,-.405],[5.21,.319,.73,-.283],[5.96,.211,.595,-.142],[6.39,.159,.53,-.045],[6.596,.135,.49,.016],[6.706,.099,.446,.081],[6.793,.061,.392,.153],[6.83,.008,.33,.253]],
  tail:[[.025,.432,5.18,6.61,.105],[.29,.427,5.24,6.59,.102],[1.52,.406,5.457,6.473,.10],[2.10,.399,5.555,6.415,.099],[2.26,.397,5.59,6.37,.097],[2.39,.395,5.66,6.29,.095],[2.48,.394,5.76,6.195,.095],[2.52,.392,5.865,6.1,.095],[2.535,.391,5.95,6.022,.095]],
  fin:[[.465,0,4.29,6.20,.111],[.767,0,4.39,6.107,.108],[.893,0,4.46,6.066,.107],[1.946,0,4.805,5.87,.10],[2.098,0,4.879,5.809,.1],[2.207,0,4.984,5.709,.104],[2.275,0,5.10,5.579,.112],[2.31,0,5.25,5.454,.12],[2.315,0,5.315,5.383,.13]],
  // Canopy station, side-sill width and height, top height.
  hood:[[.52,.121,.842,.897],[.625,.224,.791,.978],[.8,.298,.75,1.111],[1.071,.362,.72,1.305],[1.132,.367,.724,1.328],[1.273,.37,.734,1.35],[1.469,.374,.743,1.353],[1.672,.369,.754,1.325],[1.875,.354,.768,1.264],[2.05,.347,.783,1.218],[2.102,.344,.786,1.193]],eye:[0,1.14,1.421],
 },
 tbm:{
  name:'TBM-3',num:'23',nose:-3.98,end:8.50,r:.798,prop:-3.52,pr:1.98,blades:3,cowl:-2.05,
  body:[[-3.12,.67,.67,-.67],[-3.3,.68,.67,-.7],[-3.31,.721,.73,-.74],[-3.24,.744,.76,-.78],[-2.96,.75,.827,-.856],[-2.39,.76,.95,-.965],[-2.05,.765,1.015,-.987],[-2.03,.733,.978,-.949],[-1.903,.768,1.022,-.992],[-1.24,.775,1.105,-1.039],[-.95,.777,1.108,-1.07],[-.46,.779,1.068,-1.09],[.73,.777,1.04,-1.092],[2.32,.77,1.039,-1.094],[3.33,.738,1.045,-1.018],[3.87,.678,1.03,-.94],[4.47,.60,1.001,-.82],[5.33,.497,.955,-.637],[6.37,.359,.922,-.42],[7.22,.281,.87,-.25],[7.88,.18,.827,-.112],[8.08,.123,.81,-.05],[8.21,.01,.82,.2]],
  wing:[[.56,-.145,-1.016,2.52,.155],[.98,-.144,-1.016,2.52,.15],[2.01,-.142,-1.016,2.504,.15],[3.03,-.025,-.876,2.295,.14],[4.34,.121,-.684,2.04,.133],[5.6,.261,-.514,1.806,.123],[7.86,.516,-.175,1.356,.107],[8.025,.536,-.151,1.31,.105],[8.144,.548,-.132,1.247,.106],[8.22,.557,-.068,.816,.106],[8.255,.56,.12,.24,.11]],fold:2.01,ail:[5.6,8.025,.78],
  tail:[[.02,.826,6.07,7.38,.11],[.67,.823,6.125,8.29,.11],[2.271,.811,6.425,8.048,.11],[2.694,.809,6.494,7.944,.11],[3.025,.807,6.52,7.63,.11],[3.125,.807,6.638,7.416,.106],[3.18,.805,6.79,7.215,.10],[3.186,.805,6.879,7.046,.1]],
  fin:[[.254,0,6.11,8.5,.119],[.926,0,6.21,8.358,.11],[1.131,0,6.327,8.29,.11],[2.49,0,6.886,7.99,.10],[2.623,0,7.009,7.975,.099],[2.674,0,7.238,7.85,.10],[2.712,0,7.469,7.72,.10]],
  hood:[[-1.114,.209,1.035,1.113],[-.982,.324,.94,1.237],[-.687,.454,.909,1.562],[-.314,.487,.904,1.58],[.216,.479,.912,1.566],[.768,.485,.92,1.55],[1.174,.485,.923,1.545],[1.6,.485,.925,1.522],[2.036,.486,.939,1.493],[2.179,.471,.943,1.401],[2.30,.371,.964,1.141]],eye:[0,1.375,-.04]
 },
 sb2c:{
  name:'SB2C-4',num:'42',nose:-3.85,end:7.2,r:.793,prop:-3.35,pr:1.88,blades:4,cowl:-2.167,
  body:[[-3.04,.673,.671,-.67],[-3.143,.69,.675,-.72],[-3.14,.723,.69,-.749],[-3.1,.748,.725,-.806],[-2.95,.767,.76,-.848],[-2.64,.789,.794,-.884],[-2.167,.795,.83,-.892],[-2.15,.76,.775,-.857],[-2.04,.76,.82,-.898],[-1.36,.76,.913,-.928],[-.75,.76,.946,-.939],[-.33,.756,1.006,-.946],[.277,.754,1.039,-.953],[1.26,.744,1.051,-.956],[1.711,.729,1.06,-.941],[2.18,.717,1.076,-.893],[2.83,.699,1.074,-.808],[3.429,.661,1.071,-.731],[3.99,.571,1.053,-.634],[4.58,.498,1.056,-.526],[5.41,.341,1.017,-.335],[6.27,.192,.893,-.094],[6.706,.023,.846,.384]],
  wing:[[.54,-.404,-.784,2.86,.166],[1.04,-.391,-.741,2.724,.156],[1.655,-.357,-.672,2.551,.15],[2.725,-.246,-.676,2.245,.135],[3.37,-.175,-.675,2.052,.13],[4.507,-.056,-.675,1.726,.125],[5.81,.075,-.674,1.356,.119],[6.25,.123,-.674,1.226,.117],[6.627,.168,-.673,1.077,.116],[7.032,.211,-.672,.84,.114],[7.297,.238,-.656,.574,.114],[7.48,.255,-.518,.229,.114],[7.553,.265,-.357,.076,.114],[7.58,.268,-.26,-.106,.114]],fold:3.37,ail:[4.507,7.032,.754],
  tail:[[.012,.774,4.36,6.136,.112],[.598,.77,4.57,6.73,.11],[2.174,.759,5.193,6.64,.109],[2.50,.755,5.32,6.52,.109],[2.68,.752,5.429,6.343,.108],[2.803,.744,5.647,6.135,.108],[2.86,.74,5.85,6.025,.11]],
  fin:[[.379,0,4.105,6.27,.136],[.604,0,4.19,6.902,.115],[.916,0,4.28,7.12,.109],[1.277,0,4.694,7.186,.103],[1.629,0,4.945,7.2,.099],[1.941,0,5.151,7.16,.097],[2.266,0,5.366,7.051,.095],[2.613,0,5.596,6.853,.095],[2.788,0,5.734,6.68,.094],[2.881,0,5.866,6.526,.093],[2.946,0,6.032,6.368,.096],[2.965,0,6.126,6.236,.099]],
  hood:[[-.791,.122,.939,.976],[-.606,.354,.714,1.13],[-.284,.459,.517,1.218],[.015,.468,.517,1.22],[.35,.469,.513,1.219],[.738,.477,.502,1.218],[1.61,.486,.499,1.215],[2.163,.486,.496,1.213],[2.49,.48,.493,1.211],[2.787,.476,.49,1.206],[3.054,.465,.484,1.192],[3.24,.454,.483,1.184],[3.443,.364,.917,1.121]],eye:[0,1.024,.11]
 }
}
const isF=s=>s===shapes.f4u
const isB=s=>s===shapes.tbm
const last=a=>a[a.length-1]
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x))
function interp(stations,x){
 let i=1
 while(i<stations.length-1 && stations[i][0]<x) i++
 let a=stations[i-1],b=stations[i],u=clamp((x-a[0])/(b[0]-a[0]),0,1)
 return a.map((v,j)=>mix(v,b[j],u))
}
const cadCache=new Map(), paintCache=new Map()
function layout(s){
 const rad=last(s.wing)[0], lead=Math.min(...s.wing.map(r=>r[2]))-.09, rear=Math.max(...s.wing.map(r=>r[3]))+.09
 const tmin=s.tail[0][2]-.06,tmax=Math.max(...s.tail.map(r=>r[3]))+.06,fmin=s.fin[0][2]-.048,scale=1985/last(s.tail)[0]/2
 const wing=(x,z,top=true)=>[2048+1988*x/rad,(top?36:1012)+910*(z-lead)/(rear-lead)]
 const body=(z,a)=>[60+3970*(z-s.nose)/(s.end-s.nose),2000+1270*a/TAU]
 const tail=(x,z)=>[1024+x*scale,3340+695*(z-tmin)/(tmax-tmin)]
 const fin=(y,z,starboard=false)=>[2078+(z-fmin)*943/(s.end-fmin+.07)+(starboard?945:0),4054-695*(y-s.fin[0][0])/(last(s.fin)[0]-s.fin[0][0])]
 return {wing,tail,fin,body}
}
// Coating atlas. Coordinates are measured on the developed surface, decals are painted into the skin.
function painter(s){
 if(paintCache.has(s))return paintCache.get(s)
 let c=document.createElement('canvas'); c.width=c.height=isF(s)?4096:2048
 let g=c.getContext('2d'),q=c.width/4096;g.scale(q,q)
 let seed=376123,rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
 let {wing,body,tail,fin}=layout(s)
 const ink='#0d1e2b',snow='#ebefe7',mid='#22374a',base='#274158',dash='#090e145e'
 function box(x,y,w,h,col){g.fillStyle=col;g.fillRect(x,y,w,h)}
 function poly(pts,col,weight=0){g.beginPath();for(let [x,y] of pts)g.lineTo(x,y);if(weight){g.lineWidth=weight;g.strokeStyle=col;g.stroke()}else{g.closePath();g.fillStyle=col;g.fill()}}
 function circle(x,y,r,col,stroke=0){g.beginPath();g.arc(x,y,r,0,TAU);if(stroke){g.strokeStyle=col;g.lineWidth=stroke;g.stroke()}else{g.fillStyle=col;g.fill()}}
 function txt(x,y,h,t,col=snow){g.fillStyle=col;g.textAlign='center';g.textBaseline='middle';g.font='bold '+h+'px Arial';g.fillText(t,x,y)}
 function rivet(a,b,p=11,z=1.5){
  let n=Math.floor(Math.hypot(a[0]-b[0],a[1]-b[1])/p)
  for(let i=0;i<n;i++){let x=mix(a[0],b[0],i/n),y=mix(a[1],b[1],i/n);box(x,y+z,z*1.7,z,'#aac6d05c');box(x,y,z*1.7,z*1.33,'#06090eb9')}
 }
 function seam(pts,w=2,r=true){
  poly(pts.map(([x,y])=>[x+1.4,y+2.1]),'#b8ddf95c',w);poly(pts,'#060a10bd',w)
  if(r)for(let i=1;i<pts.length;i++)rivet(pts[i-1].map(v=>v-5),pts[i].map(v=>v-5))
 }
 function roundel(x,y,a,b){
  g.save();g.translate(x,y);g.scale(a,b);let navy='#132a45'
  box(-2.025,-.54,4.05,1.08,navy);box(-1.895,-.403,3.79,.806,snow);circle(0,0,1.118,navy)
  poly(Array.from({length:10},(_,i)=>[sin(i*PI/5)*(i%2?.382:1),-cos(i*PI/5)*(i%2?.382:1)]),snow);g.restore()
 }
 function arrow(x,y,a,b){g.save();g.translate(x,y);g.scale(a,b);poly([[0,-.5],[.42,-.19],[.143,-.19],[.143,.5],[-.143,.5],[-.143,-.19],[-.42,-.19]],snow);g.restore()}
 function number(x,y,sz,t){
  g.save();g.translate(x,y);g.scale(.77,1);txt(0,0,sz,t)
  box(-sz,-sz*.013,sz*2,sz*.026,base);g.restore()
 }
 function hatch(x,y,w,h,n=3){
  let pts=[[x+n,y],[x+w-n,y],[x+w,y+n],[x+w,y+h-n],[x+w-n,y+h],[x+n,y+h],[x,y+h-n],[x,y+n],[x+n,y]]
  poly(pts,'#7ca1c312');seam(pts,2.7,false);for(let i of [x+7,x+w-7])for(let j of [y+7,y+h-7])circle(i,j,2,dash)
 }
 function wash(x,y,w,h,rgba){
  let gr=g.createLinearGradient(0,y,0,y+h);gr.addColorStop(0,rgba);gr.addColorStop(1,'#10182000');g.fillStyle=gr;g.fillRect(x,y,w,h)
 }
 box(0,0,4096,4096,base)
 const gear=isF(s)?2.27:s.fold
 for(let top of [true,false])for(let sign of [-1,1]){
  const W=(x,z)=>wing(sign*x,z,top)
  const P=(x,v)=>{let r=interp(s.wing,x);return W(x,mix(r[2],r[3],v))}
  let tip=last(s.wing)[0],wStations=[.6,.834,1.391,1.993,gear,gear+.595,gear+1.094,s.ail[0],s.ail[0]+.659,s.ail[0]+1.213,s.ail[1],tip-.18].sort((a,b)=>a-b)
  const run=(a,b,u)=>[P(a,u),...s.wing.filter(r=>r[0]>a&&r[0]<b).map(r=>P(r[0],u)),P(b,u)]
  for(let u of [.066,.285,.693,.967])seam(run(.5,tip,u),u>.8?1.2:2,u<.9)
  for(let i=1;i<wStations.length;i++){
   let x=wStations[i],a=wStations[i-1]
   poly([P(a,.05),P(x,.05),P(x,.732),P(a,.732)],rand()>.5?'#9bc6ec0c':'#07111f19')
   seam([P(x,-.015),P(x,.71)],1.7);rivet(P((x+a)/2,0),P((x+a)/2,.71),10,1.24)
  }
  // fabric ribs and the hinge line of flaps and ailerons
  for(let x=gear+.075;x<tip-.17;x+=.166){
   poly([P(x,.30),P(x,.712)],'#72869b30',7)
   poly([P(x,.30),P(x,.712)],'#0c19212d',3)
   poly([P(x,.779),P(x,.973)],'#7690a435',3)
  }
  seam(run(.78,s.ail[0],.77),6);seam(run(s.ail[0],s.ail[1],s.ail[2]),5.3)
  for(let x of [1.36,gear,s.ail[0],s.ail[1]])seam([P(x,.739),P(x,1.02)],4,false)
  seam([P(gear,-.03),P(gear,1.025)],6,true)
  const [u,v]=P(.69,.114),[u1,v1]=P(1.044,.767)
  if(top){box(u,v,u1-u,v1-v,'#18252dd5');for(let z=0;z<910;z++)box(u+rand()*(u1-u),v+rand()*(v1-v),rand()*5,rand()*8,'#b5bac027');txt((u+u1)/2,v+25,11,'WALK HERE')}
  else{
   if(isF(s)){
      let E=(x,u)=>P(x,wellChord(x,u))
      seam([E(1.416,.442),E(1.748,.442),E(1.748,.141),E(2.12,.141),E(2.12,.442),E(2.258,.442),E(2.258,.743),E(1.416,.743),E(1.416,.442)],3.5)
      seam([E(1.837,.442),E(1.837,.743)],3.5,false);seam([E(1.748,.442),E(2.12,.442)],2.8,false)
   }else{
      let [x,y]=P(1.44,.652)
      circle(x,y,117,'#080f18a9',4);circle(x,y,111,'#aec9dd55',2);seam([[x-53,y-104],[x-53,y-288],[x+56,y-288],[x+56,y-104]],3)
   }
  }
  if(isF(s)){
   for(let j=0;j<3;j++){
    const [x,y]=P(2.52+j*.175,.001);wash(x-13,y,26,137,'#0a0b0dcc')
    for(let i=0;i<16;i++)wash(x-22+rand()*44,y,rand()*7,127+rand()*185,'#0c102132')
    let [a,b]=P(2.45+(.217*j),.363);hatch(a-28,b,56,139,10);box(a-12,b+14,24,7,dash)
   }
   let [x,y]=P(3.25,.373);hatch(x-61,y,122,150,15)
   ;[x,y]=P(2.958,.649);hatch(x-139,y,278,48);txt(x,y+21,13,'AMMUNITION   •   CAL. 50', '#c8cfc7ae')
   ;[x,y]=P(1.258,.462);circle(x,y,34,ink);circle(x,y,31,mid);circle(x,y,21,'#101827');circle(x,y,16,'#7a3735')
   for(let x of [2.065,2.365,3.235,3.984,4.799]){let p=P(x,.801);txt(...p,13,'NO STEP','#e8ece6c5')}
   for(let i=0;i<5;i++){let p=P(2.661+i*.391,.244);circle(...p,13,dash,2);circle(...p,9,'#77889c32')}
  }
  if(s===shapes.sb2c){
   for(let x=1.15;x<4.28;x+=.087)for(let v=.805;v<.97;v+=.055){circle(...P(x,v),6,'#080d16');circle(...P(x,v),6,'#d4e6f054',1.4)}
  }
  let [x,y]=P(tip*.738,.415)
  if((sign===-1)===top)roundel(x,y,isF(s)?192:184,isF(s)?169:146)
  else if(isF(s))arrow(x+sign*90,y,405,425)
  else if(top)number(x,y,124,s.num)
  let [px,py]=P(tip*.93,.55);circle(px,py,13,'#1a2835',2);circle(px,py,6,'#7f9fab4d')
  // Chipped primer around the fold and leading edge, grease behind hinges.
  for(let k=0;k<215;k++){
   let x=.72+rand()*(tip-.77),[u,v]=P(x,.008+rand()**4*.085)
   box(u,v,1+rand()*7,.7+rand()*3,rand()<.66?'#acaca487':'#726e4d77')
  }
  for(let x of [gear,s.ail[0],s.ail[1]]){
   let [a,b]=P(x,.756)
   wash(a-8,b+2,16,97,'#120e0c69')
   for(let k=0;k<28;k++)box(a-8+rand()*16,b-4+rand()*8,1+rand()*5,rand()*3,'#d6daca7a')
  }
  if(top){
   for(let x of [.744,.808,1.253,gear,gear+.13]){
    let [u,v]=P(x,.219)
    for(let k=0;k<108;k++)box(u+rand()*22-11,v+rand()*372,2+rand()*5,1+rand()*3,'#acaba560')
   }
  }
 }
 for(let a=0;a<=TAU;a+=PI/6)seam([body(s.nose+.67,a),body(s.end,a)],1.3)
 let split=isF(s)?[-2.49,-1.885,-1.66,-1.533,-.721,-.55,-.1,.53,.93,1.44,1.895,2.527,3.159,3.802,4.456,5.051,5.646,6.16,6.521]:s.body.slice(4,-1).map(a=>a[0])
 for(let j=1;j<split.length;j++){
  let z=split[j];seam([body(z,-.01),body(z,TAU+.01)],2.31)
  let [x,y]=body(z,0),[a]=body(split[j-1],0)
  box(a,y,x-a,1270,j%3?'#a1bdcf09':'#12223819')
  rivet(body(z+.029,0),body(z+.029,TAU))
 }
 for(let i=0;i<20;i++)seam([body(s.cowl-.219,TAU*i/20),body(s.cowl,TAU*i/20)],3.7,false)
 for(let sign of [-1,1]){
  let B=(z,a=0)=>body(z,PI+sign*(PI/2+a))
  for(let i=0;i<95;i++){
   let [x,y]=B(s.cowl+.06+rand()*.17,.26+rand()*.35)
   g.save();g.translate(x,y);g.rotate(-PI*.5);wash(-rand()*6,0,3+rand()*12,535*rand()+175,'#140e0a24');g.restore()
  }
  let [x,y]=B(isF(s)?3.212:isB(s)?4.89:3.861,-.13)
  roundel(x,y,211,isF(s)?145:119)
  g.save();g.translate(...B(isF(s)?1.383:isB(s)?.61:1.35,-.095));g.scale(sign,1);number(0,0,144,s.num);g.restore()
  g.save();g.translate(...B(s.cowl-.49,-.153));g.scale(sign,1);number(0,0,55,s.num);g.restore()
  ;[x,y]=B(isF(s)?4.56:5.51,-.11);txt(x,y,15,'U.S. NAVY');txt(x,y+18,14,s.name)
  ;[x,y]=B(isF(s)?.126:-1.244,-.32);hatch(x-108,y-33,181,76,14)
  ;[x,y]=B(s.cowl+.287,-.018);hatch(x-32,y-46,64,92,8)
  ;[x,y]=B(.213,.552);txt(x,y,13,'DANGER   •   KEEP CLEAR','#d6d8bba9')
  for(let k=0;k<127;k++){
   let a=rand()*2-1,[xx,yy]=B(s.cowl-.11+rand()*.16,a)
   box(xx,yy,2+rand()*6,rand()*2.2,'#cccebd5f')
  }
 }
 if(isF(s)){
  let [x,y]=body(0,PI)
  circle(x,y,79,ink);circle(x,y,75,mid);circle(x,y,58,'#384e5c');circle(x,y,27,'#121b22');circle(x,y,19,'#983b2c')
  for(let i=0;i<12;i++)circle(x+66*sin(i*TAU/12),y+66*cos(i*TAU/12),4,'#657788')
  for(let e of [-1,1]){
   poly([[x-228,y+210*e],[x+214,y+210*e],[x+214,y+116*e],[x+157,y+74*e],[x+157,y]],'#e2e4d9bd',12)
   poly([[x+25,y+210*e],[x+143,y+79*e]],'#e2e4d9c9',11)
  }
 }
 let fp=(h,r)=>{let a=interp(s.fin,h);return fin(h,mix(a[2],a[3],r))},tp=(x,r)=>{let a=interp(s.tail,Math.abs(x));return tail(x,mix(a[2],a[3],r))}
 for(let sign of [-1,1]){
  for(let v of [.164,.476,.558,.888])seam(s.tail.map(r=>tp(r[0]*sign,v)),v===.558?5:2)
  for(let x=.29;x<last(s.tail)[0]-.1;x+=.193)seam([tp(sign*x,.582),tp(sign*x,.985)],1.65,false)
  for(let x=.46;x<2.13;x+=.368)circle(...tp(x*sign,.32),18,dash,3)
 }
 for(let v of [.136,.503,.924])seam(s.fin.map(r=>fp(r[0],v)),v===.503?5:2)
 for(let y=.817;y<last(s.fin)[0];y+=.159)seam([fp(y,.55),fp(y,.945)],2,false)
 if(isF(s))arrow(...fp(1.571,.419),427,439)
 g.drawImage(c,2078*q,3335*q,945*q,747*q,3023,3335,945,747)
 for(let side of [1,-1]){
  let [x,y]=fp(isF(s)?1.342:1.61,.76)
  g.save();g.translate(x+(side<0?945:0),y);g.scale(side,1)
  number(0,0,isF(s)?56:85,s.num)
  g.restore()
 }
 // Abrasions, rivet wear and salt. Coordinate-stable for all render/video passes.
 for(let i=0;i<22540;i++){
  let x=rand()*4096,y=rand()*4058
  box(x,y,rand()*5,rand()*2,rand()>.6?'#bed1db36':'#0b182f52')
  if(i<2652)box(x,y,rand()*2,rand()*62,'#9baec815')
 }
 for(let i=0;i<1760;i++){
  let x=rand()*4096,y=rand()*4060,w=27+rand()*262,h=27+rand()*262
  wash(x,y,w,h,rand()<.52?'#dfefef04':'#07111f06')
 }
 box(3960,3960,135,135,'#ffffff')
 let map=new THREE.CanvasTexture(c);map.colorSpace=THREE.SRGBColorSpace;map.anisotropy=8;map.name='paint_'+s.name
 let mat=new THREE.MeshStandardMaterial({map,vertexColors:true,side:THREE.DoubleSide,roughness:.365,metalness:.255})
 mat.name='navyPaint_'+s.name
 if(isF(s)){
  let p=document.createElement('canvas');p.width=p.height=1536;let a=p.getContext('2d');a.drawImage(c,0,0,p.width,p.height)
  let d=a.getImageData(0,0,p.width,p.height),dt=d.data
  for(let i=0;i<dt.length;i+=4){let lum=dt[i+1],n=rand()*11;dt[i]=clamp(135+Math.min(0,lum-62)*1.32+n,0,255);dt[i+1]=clamp(187+n*2+Math.abs(lum-62)*.58,0,255);dt[i+2]=0}
  a.putImageData(d,0,0);mat.bumpMap=mat.roughnessMap=new THREE.CanvasTexture(p);mat.bumpScale=.004;mat.roughness=.47
 }
 paintCache.set(s,mat);return mat
}
// Indexed patches preserve continuous normals across airfoil stations.
const zero=[0,0,0],white=[4025,4025],steel=0x707880,black=0x131924,blue=0x233c51
class Batch{
 constructor(){this.p=[];this.c=[];this.u=[];this.ii=[]}
 v(p,u=white,col=0xffffff){
  let id=this.p.length/3;this.p.push(...p);this.u.push(u[0]/4096,1-u[1]/4096)
  this.c.push(...(Array.isArray(col)?col:new THREE.Color(col).toArray()));return id
 }
 grid(n,m,point,rev=false,skip=null){
  let v=this.p.length/3
  for(let i=0;i<=n;i++)for(let j=0;j<=m;j++){
   point(i,j)
   if(i===0||j===0||(skip&&skip(i,j)))continue
   let d=v+i*(m+1)+j,b=d-1,c=d-m-1,a=c-1
   this.ii.push(...(rev?[a,c,b,c,d,b]:[a,b,c,c,b,d]))
  }
 }
 raw(geo,col,p,trans=null){
  if(trans)geo.applyQuaternion(trans)
  let v=this.p.length/3,vs=geo.attributes.position
  const rgb=new THREE.Color(col).toArray()
  for(let i=0;i<vs.count;i++)this.v([vs.getX(i)+p[0],vs.getY(i)+p[1],vs.getZ(i)+p[2]],white,rgb)
  for(let t of geo.index.array)this.ii.push(t+v)
  geo.dispose()
 }
 box(x,y,z,w,h,d,col,rot){this.raw(new THREE.BoxGeometry(w,h,d),col,[x,y,z],rot&&new THREE.Quaternion().setFromEuler(new THREE.Euler(...rot)))}
 oval(x,y,z,rx,ry,rz,col,n=10){this.raw(new THREE.SphereGeometry(1,n,Math.max(5,n/2)).scale(rx,ry,rz),col,[x,y,z])}
 rod(a,b,r,col,n=7,r2=r){let p=new V(...a),v=new V(...b).sub(p)
  this.raw(new THREE.CylinderGeometry(r2,r,v.length(),n),col,p.addScaledVector(v,.5).toArray(),new THREE.Quaternion().setFromUnitVectors(new V(0,1,0),v.normalize()))
 }
 chain(pts,r,c,n=5){for(let i=1;i<pts.length;i++)this.rod(pts[i-1],pts[i],r,c,n)}
 face(pts,col,uv=[]){let id=this.p.length/3;for(let i=0;i<pts.length;i++)this.v(pts[i],uv[i]||white,col);for(let i=1;i<pts.length-1;i++)this.ii.push(id,id+i,id+i+1)}
 build(group,name,mat,pivot=zero,shadows=true){
  if(!this.p.length)return
  let g=new THREE.BufferGeometry()
  g.setAttribute('position',new THREE.Float32BufferAttribute(this.p,3));g.setAttribute('color',new THREE.Float32BufferAttribute(this.c,3));g.setAttribute('uv',new THREE.Float32BufferAttribute(this.u,2))
  g.setIndex(this.ii);g.computeVertexNormals();g.translate(-pivot[0],-pivot[1],-pivot[2])
  let mesh=new THREE.Mesh(g,mat);mesh.castShadow=mesh.receiveShadow=shadows;mesh.name=name;mesh.position.set(...pivot);group.add(mesh);return mesh
 }
}
function skins(s,D,group,mat,b){
 let U=layout(s),m=D?64:16,f=isF(s)
 let stations=s.body,coords=(r,t)=>[r[1]*sin(t),mix(r[3],r[2],.5-.5*cos(t)),r[0]]
 b.grid(stations.length-1,m,(i,j)=>{
  let r=stations[i],a=j*TAU/m
  let shade=1-.22*Math.pow(Math.max(0,cos(a)),2)
  b.v(coords(r,a),U.body(r[0],a),[shade,shade,shade])
 },true,(i,j)=>{
  if(!D)return false
  let z=(stations[i-1][0]+stations[i][0])/2,t=(j-.5)*TAU/m
  let row=interp(s.hood,z)
  return z>s.hood[0][0] && z<last(s.hood)[0] && Math.abs(t-PI)<(f?.57:isB(s)?.665:.724)
 })
 if(D){
  let a=s.cowl
  for(let i=0;i<17;i++){
   let u0=(i-8.5)*.317,u1=u0+.308
   if(f&&i===8)continue
   let p=(t,z,r)=>[sin(t)*r,-cos(t)*r,z]
   b.grid(1,4,(j,k)=>{let t=mix(u0,u1,k/4),z=mix(a-.212,a+.031,j);b.v(p(t,z,s.r+.007+j*.031),U.body(z,(t+TAU)%TAU))},true)
   b.chain([p(u0,a-.21,s.r+.006),p(u0,a+.023,s.r+.038)],.006,inkMetal)
  }
 }
 function foil(kind,sign){
  let r=s[kind],vert=kind==='fin',main=kind==='wing',map=U[kind]
  const a=main?s.ail[0]:r[0][0],z=main?s.ail[1]:last(r)[0]
  const pivot=main?s.ail[2]:vert?.503:.558
  const point=(x,k,up)=>{
   const [_,base,le,te,t]=interp(r,x)
   if(D&&f&&main)k=wellChord(x,k)
   let chord=te-le,dist=(.2969*Math.sqrt(k)-.126*k-.3516*k*k+.2843*k**3-.1036*k**4)*5*t*chord
   let h=base+up*dist+(main?(4*.016*k*(1-k)-.037*(k-.25))*chord:0),p=mix(le,te,k)
   return vert?[h,x,p]:[sign*x,h,p]
  }
  const active=D?new Batch():b,m=D?24:7
  let cuts=[0,.007,.033,.085,.177,.301,.498,.704,1]
  if(D)cuts=Array.from({length:m+1},(_,i)=>.5-.5*cos(PI*i/m))
  cuts=[...cuts.filter(t=>Math.abs(t-pivot)>.018),pivot].sort((a,b)=>a-b)
  const strip=(dst,xs,ks)=>{
   let carve=D&&f&&main&&xs[0][0]===.74&&dst===b
   if(carve){
     xs=[...xs,...[1.416,1.748,2.12,2.258].map(q=>[q])].sort((a,b)=>a[0]-b[0])
     ks=[...ks,.141,.442].sort((a,b)=>a-b)
   }
   for(let e of [1,-1])dst.grid(xs.length-1,ks.length-1,(i,j)=>{
    let x=xs[i][0],p=point(x,ks[j],e)
    dst.v(p,map(vert?x:p[0],p[2],e>0))
   },vert?e<0:e*sign>0,(i,j)=>{
      if(!carve||e>0)return false
      let x=(xs[i][0]+xs[i-1][0])*.5,k=(ks[j]+ks[j-1])*.5
      return k>=.442?x>1.416&&x<2.258:k>.141&&x>1.748&&x<2.12
   })
  }
  if(D){
   let i1=r.findIndex(row=>row[0]===a),i2=r.findIndex(row=>row[0]===z);if(i1<0 || i2<0) throw new Error("Invalid control surface station on "+s.name)
   if(i1>0&&main){
    let flap=new Batch(),inside=r.slice(1,i1+1)
    strip(b,r.slice(0,2),cuts)
    strip(b,inside,cuts.filter(k=>k<=pivot))
    strip(flap,inside,cuts.filter(k=>k>=pivot))
    for(let dst of [b,flap])dst.grid(inside.length-1,1,(i,j)=>{
     let xx=inside[i][0]
     dst.v(point(xx,pivot,j?1:-1),white,dst===b?0x141c20:0x3c4544)
    },dst===flap)
    for(let x of [inside[0][0],a])flap.grid(1,7,(i,j)=>flap.v(point(x,mix(pivot,1,j/7),i?1:-1),white,inkMetal))
    for(let x of (f?[1.01,1.475,1.919,2.325,2.991,3.253]:[1.22,1.89,2.62,3.16,3.872,4.305])){
     let [u,v,w]=point(x,pivot,-1)
     flap.rod([u,v,w-.019],[u,v+.026,w+.155],.023,steel)
    }
    flap.build(group,'flap'+(sign<0?'L':'R'),mat,f?[sign*1.87,-.648,.81]:isB(s)?[sign*2.7,-.115,1.54]:[sign*2.715,-.30,1.58])
   }else if(i1>0)strip(b,r.slice(0,i1+1),cuts)
   if(i2<r.length-1)strip(b,r.slice(i2),cuts)
   let mid=r.slice(i1,i2+1)
   strip(b,mid,cuts.filter(k=>k<=pivot))
   strip(active,mid,cuts.filter(k=>k>=pivot))
   for(let dst of [b,active])dst.grid(mid.length-1,1,(i,j)=>{let x=mid[i][0],p=point(x,pivot,j?1:-1);dst.v(p,white,black)},dst===active)
   for(let x of [a,z])active.grid(1,7,(i,j)=>active.v(point(x,mix(pivot,1,j/7),i?1:-1),white,inkMetal))
   let c=point(a,pivot,1),d=point(a,pivot,-1)
   active.build(group,vert?'rudder':(main?'aileron':'elevator')+(sign<0?'L':'R'),mat,c.map((x,i)=>(x+d[i])*.5))
  }else strip(b,r,cuts)
  if(main&&D){
   let p=point(last(r)[0]-.021,.33,1);b.oval(...p,.021,.023,.067,sign<0?0xe83135:0x43f6af,12)
   let x=sign<0?last(r)[0]*.91:0
   if(x){let h=point(x,0,1);b.rod(h,[h[0],h[1],h[2]-.46],.016,steel)}
   if(f){
    // Intercooler intake mouths, oil cooler vanes and plugged gun ports.
    for(let i=0;i<2;i++){
     let x=i?1.432:1.012,r0=i?.212:.157
     let v=point(x,.004,1);v[2]-=.016
     b.box(...v,r0*2+.041,.205,.089,0x536575,[0,0,-sign*.375])
     b.box(v[0],v[1],v[2]-.036,r0*2,.16,.041,0x0a0f16,[0,0,-sign*.375])
     for(let k=-r0+.019;k<r0;k+=.042)b.box(v[0]+k,v[1]-k*sign*.388,v[2]-.061,.011,.149,.011,0x707575,[0,0,-sign*.375])
    }
    for(let x of [2.51,2.68,2.86]){
     let [xx,y,l]=point(x,0,1)
     b.rod([xx,y,l+.035],[xx,y,l-.02],.046,0x344c61,12)
     b.rod([xx,y,l-.021],[xx,y,l-.026],.029,0x050912,12)
    }
    let p=point(s.fold,0,1);b.rod([p[0],p[1],p[2]+.24],[p[0],p[1],p[2]-.052],.066,blue,12,.046)
    for(let v of [.35,.68,.942]){let [x,y,z]=point(s.fold,v,1);b.box(x,y,z,.084,.035,.128,blue)}
   }
  }
 }
 for(let sign of [-1,1]){foil('wing',sign);foil('tail',sign)}
 foil('fin',1)
}
const inkMetal=0x121c29
function engine(s,D,base,root,mat){
 let z=s.body[0][0],n=isF(s)?9:7
 base.rod([0,0,z+.16],[0,0,z+.09],s.r*.89,0x0c0e12,D?32:10)
 if(D)for(let j=0;j<2;j++)for(let i=0;i<n;i++){
  let t=(i+j*.5)*TAU/n,p=(r,d=0,x=0)=>[r*sin(t)+x*cos(t),r*cos(t)-x*sin(t),z+j*.192+d]
  base.rod(p(.231),p(.627),.099,steel,10,.102)
  for(let k=0;k<8;k++)base.rod(p(.326+k*.033),p(.339+k*.033),.115,0x323940,9)
  for(let x of [-1,1]){base.rod(p(.191,-.143,x*.035),p(.581,-.105,x*.052),.014,0x9f9f93,5);base.oval(...p(.591,-.063,x*.066),.055,.05,.064,0x282f34,6)}
 }
 base.oval(0,0,z-.002,.257,.257,.218,0x606a74,D?22:8)
 let prop=s.prop
 base.rod([0,0,prop+.204],[0,0,prop-.11],.121,0x6f7779,14,.139)
 base.oval(0,0,prop-.12,.131,.131,s.prop-s.nose-.12,0x353e49,D?20:12)
 if(D){
  let blades=new Batch()
  for(let i=0;i<s.blades;i++){
   let a=TAU*i/s.blades,u=(r,x,z)=>[r*sin(a)+x*cos(a),r*cos(a)-x*sin(a),prop+z]
   let sections=[[.09,.04],[.16,.046],[.26,.052],[.51,.094],[.84,.119],[1.22,.127],[1.59,.113],[s.pr-.098,.092],[s.pr-.027,.061],[s.pr,0]]
   blades.grid(sections.length-1,10,(j,k)=>{
    let [r,w]=sections[j],b=.68-.52*r/s.pr,t=k*TAU/10
    blades.v(u(r,cos(t)*w*cos(b),cos(t)*w*sin(b)+sin(t)*.018),white,j<3?steel:j>=7?0xefba33:0x191c21)
   })
   blades.rod(u(.07,0,0),u(.25,0,0),.068,0x858681,8)
  }
  blades.build(root,'propeller',mat,[0,0,prop])
 }
 let disk=new Batch()
 let col=[1,1,1]
 disk.grid(1,40,(r,j)=>disk.v([r*s.pr*cos(TAU*j/40),r*s.pr*sin(TAU*j/40),prop],[2048+r*2048*cos(TAU*j/40),2048+r*2048*sin(TAU*j/40)],col))
 if(!blurMat){
  let c=document.createElement('canvas');c.width=c.height=256
  let g=c.getContext('2d'),r=g.createRadialGradient(128,128,0,128,128,128)
  for(let [l,col] of [[0,'#22283299'],[.258,'#30334046'],[.78,'#24273223'],[.944,'#10171d1d'],[.955,'#e3be4335'],[.996,'#cca84024'],[1,'#dbac4000']])r.addColorStop(l,col)
  g.fillStyle=r;g.fillRect(0,0,256,256)
  let t=new THREE.CanvasTexture(c);t.colorSpace=THREE.SRGBColorSpace
  blurMat=new THREE.MeshBasicMaterial({map:t,transparent:true,side:THREE.DoubleSide,depthWrite:false});blurMat.name='propBlur'
 }
 disk.build(root,'propBlur',blurMat,[0,0,prop],false).visible=!D
}
let blurMat
const glassMat=new THREE.MeshPhysicalMaterial({color:0x93bfcb,roughness:.105,metalness:.09,opacity:.212,depthWrite:false,side:THREE.DoubleSide,transparent:true,clearcoat:.74,clearcoatRoughness:.132})
glassMat.name='canopyGlass'
function cabin(s,D,b,root,mat){
 let glow=new Batch(),crew=D?new Batch():b,f=isF(s),t=isB(s),n=D?(f?72:24):8
 let h=s.hood,point=(i,k)=>{
  const [z,w,y,max]=h[i],a=(k/n-.5)*PI
  return [sin(a)*w,y+(max-y)*Math.pow(Math.max(0,cos(a)),f?.925:.68),z]
 }
 glow.grid(h.length-1,n,(i,k)=>glow.v(point(i,k)))
 for(let i=0;i<h.length;i++){
  if(f&&![0,3,h.length-1].includes(i))continue
  if(!D&&!f&&i%2===1)continue
  let pts=Array.from({length:n+1},(_,k)=>point(i,k))
  if(D&&f){
    const [z,w,y,ht]=h[i]
    const sill=(j,r,d)=>{
      const a=(j/n-.5)*PI
      return [(w+r)*sin(a),y+(ht-y+r)*Math.pow(Math.max(0,cos(a)),.925),z+d]
    }
    const section=[[-.014,-.013],[-.014,.008],[-.011,.014],[.009,.014],[.014,.009],[.014,-.012],[.009,-.015],[-.011,-.015],[-.014,-.013]]
    b.grid(n,section.length-1,(j,k)=>b.v(sill(j,...section[k]),white,k<3?0x162128:0x223849))
    for(const R of [-.010,.009])b.grid(n,6,(j,k)=>b.v(sill(j,R+.002*cos(k*PI/3),.014+.002*sin(k*PI/3)),white,0x10181c))
    if(i===3)for(let k=2;k<n;k+=4)b.rod(sill(k,0,.013),sill(k,0,.0155),.0026,0x6c7071,9)
  }else if(D){
   if(i===0 || i===1)continue
   b.chain(pts,.016,blue,9)
   if(i===2)for(let j=1;j<n;j+=2){
    let [x,y,z]=pts[j]
    b.rod([x,y,z+.015],[x,y,z+.018],.0037,steel,7)
   }
  }
  else for(let j=0;j<n;j++){
   let [x,y,z]=pts[j],[xx,yy]=pts[j+1]
   b.face([[x,y,z-.018],[xx,yy,z-.018],[xx,yy,z+.018],[x,y,z+.018]],0x183145)
  }
 }
 for(let k of [0,n]){
  let rim=h.map((_,i)=>point(i,k));if(f||D)rim=rim.slice(2)
  if(D){
   b.chain(rim,.023,blue)
   b.chain(rim.map(([x,y,z])=>[x*.966,y-.025,z]),.013,black)
   for(let j=0;j<rim.length-1;j++){
    let p=rim[j],q=rim[j+1],u=([x,y,z])=>[x*1.317,y-.078,z]
    b.face([p,q,u(q),u(p)],0x142837)
   }
  }else b.rod(rim[0],last(rim),.035,blue,5)
 }
 if(D&&f)for(const sgn of [-1,1]){
   const base=[sgn*.196,.886,.832],top=point(3,n/2+sgn*13)
   b.rod(base,top,.018,0x152633,12)
   for(const j of [-1,1]){
     const edge=([x,y,z])=>[x+j*.016,y-.002,z+.003]
     b.rod(edge(base),edge(top),.0036,0x090e13,8)
   }
   b.box(sgn*.196,.879,.846,.046,.056,.049,0x253138,[.27,0,0])
   for(let k=0;k<3;k++)b.rod([sgn*.196,.864+k*.012,.875],[sgn*.196,.864+k*.012,.8754],.0031,0x757d7d,8)
 }else if(D)for(let k of [n/4,n*3/4]){
  let pts=h.map((_,i)=>point(i,k))
  b.chain([[pts[1][0],t?1.045:.856,pts[1][2]],...pts.slice(2)],.012,blue)
 }
 if(t){
  glow.oval(0,.989,2.694,.472,.452,.461,0xffffff,16)
  b.rod([0,1.115,2.903],[0,1.409,3.905],.036,black)
  if(D)for(let a of [-1,1])b.chain(Array.from({length:11},(_,i)=>[a*.134,.991+.429*sin(i*PI/10),2.7+.442*cos(i*PI/10)]),.016,blue)
 }
 let [x,y,z]=s.eye
 function pilot(Y,Z){
  crew.oval(0,Y-.241,Z+.018,.203,.235,.149,0x866d4c,D?14:6)
  crew.oval(0,Y-.044,Z,.103,.132,.118,0x554638,D?18:7)
  crew.oval(0,Y-.016,Z-.032,.092,.122,.095,0xc89a75,D?14:6)
  if(!D)return
  crew.oval(0,Y+.038,Z+.017,.117,.095,.121,0xb49c71,14)
  crew.oval(0,Y-.058,Z-.119,.064,.071,.049,0x454c44,12)
  for(let k of [-1,1]){
   crew.oval(k*.106,Y-.024,Z,.028,.064,.055,0x2b2a21)
   crew.oval(k*.044,Y+.009,Z-.106,.062,.036,.031,0x3a3126)
   crew.oval(k*.044,Y+.014,Z-.117,.049,.027,.025,0x131c25)
   crew.rod([k*.036,Y-.298,Z-.146],[k*.142,Y-.129,Z-.065],.027,0xc6ae82)
   crew.rod([k*.142,Y-.166,Z],[k*.159,Y-.318,Z-.28],.065,0x897456)
  }
  crew.chain([[0,Y-.068,Z-.131],[.048,Y-.107,Z-.153],[.086,Y-.172,Z-.15],[.132,Y-.26,Z-.175]],.02,0x2c3228)
 }
 pilot(y,z)
 if(!f)pilot(t?1.21:1.01,t?2.68:2.694)
 if(D){
  crew.build(root,'pilot',attire)
  b.box(0,y-.231,z+.163,.31,.546,.065,0x292d2b)
  b.oval(0,y-.07,z+.135,.129,.141,.044,0x442a1d)
  if(f){
   // Feet troughs and the visible aft face of the forward bulkhead.
   b.box(0,.376,.654,.792,.534,.065,0x19201d)
   b.box(0,.136,1.205,.69,.076,1.07,0x1a2420)
   b.box(0,.32,1.732,.58,.39,.217,0x282c20)
   b.rod([0,.434,.666],[0,.434,.795],.055,0x414643,18)
   b.rod([0,.434,.795],[0,.434,.798],.046,black,18)
   for(let k of [-1,1]){
    b.box(k*.382,.354,1.253,.065,.413,1.023,0x29362b)
    for(let j=0;j<2;j++){
     let X=k*(.332+j*.016),Y=.625+j*.052
     b.rod([X,Y,.832],[X,Y,1.689],.012,0x202723)
     for(let i=0;i<8;i++){
      let zz=.861+.108*i
      b.rod([X,Y,zz],[X,Y,zz+.015],.016,0x505954)
      b.rod([X-.009*k,Y,zz+.007],[X-.017*k,Y,zz+.007],.006,0x979580,6)
     }
    }
    b.rod([k*.309,.555,.846],[k*.309,.555,1.231],.008,0x1d251f,9)
    b.box(k*.31,.562,.951,.031,.041,.045,0x313935)
    b.box(k*.145,.238,.836,.119,.169,.068,0x333836,[.21,0,0])
    b.rod([k*.207,.319,.856],[k*.083,.319,.856],.024,0x6c706b,10)
    for(let i=0;i<5;i++)b.box(k*.145,.19+.023*i,.863+.005*i,.117,.005,.009,steel)
    for(let i=0;i<3;i++){
     let h=.497-.032*i
     b.chain([[k*.054,h,.706],[k*.103,h-.004,.697],[k*.16,h-.04,.711],[k*.19,h-.24,.75]],.011,i===2?0x43483e:0x16181b,8)
     b.rod([k*.098,h-.004,.697],[k*.109,h-.008,.701],.014,steel)
    }
    b.box(k*.274,.478,1.411,.131,.054,.641,0x171d19)
    for(let i=0;i<4;i++){
     let z=1.419+i*.055
     b.rod([k*.279,.504,z],[k*.279,.524,z],.018,steel,10)
     b.rod([k*.279,.521,z],[k*.279,.54,z],.013,black,10)
    }
   }
   b.box(-.252,.533,1.186,.087,.073,.223,0x21221e)
   b.rod([-.264,.54,1.215],[-.229,.616,1.167],.01,steel,8)
   b.rod([-.277,.61,1.16],[-.193,.61,1.16],.019,0x191b19,10)
   b.oval(-.191,.61,1.16,.011,.019,.019,0x75211e)
   for(let e of [-1,1]){
    b.box(e*.347,.59,1.389,.045,.314,.855,0x3b4431)
    b.box(e*.262,.445,1.399,.131,.049,.614,0x2b3426)
    for(let i=0;i<6;i++){
     let a=1.002+.055*i
     b.rod([e*.254,.476,a+.13],[e*.254,.514,a+.122],.007,steel)
     b.oval(e*.254,.522,a+.122,.011,.011,.013,i%2?black:0x7a3b2a,6)
    }
    b.box(e*.188,.854,.704,.113,.058,.06,black,[0,0,-e*.287])
    b.box(e*.188,.853,.737,.11,.045,.007,0x454c49,[0,0,-e*.287])
    for(let j=0;j<1;j++)for(let i=0;i<3;i++){
     let X=e*(.154+.034*i),Y=.866-.0088*i
     b.rod([X,Y,.738],[X,Y,.744],.01,0x151e23,9)
     b.rod([X,Y,.744],[X,Y+.009,.762],.004,0xb3b8ad,7)
     b.oval(X,Y+.012,.763,.006,.005,.007,i===1?0xb6462c:0x9b9584,6)
    }
   }
   b.rod([0,.231,1.25],[0,.511,1.199],.012,0x53604c)
   b.rod([0,.49,1.203],[0,.592,1.24],.017,black)
   b.oval(0,.591,1.241,.022,.022,.023,black)
   // Mk.8 reflector housing and glass combiner
   b.box(0,.905,.735,.089,.042,.083,0x202220)
   b.rod([0,.913,.762],[0,.975,.793],.043,black,24,.054)
   b.rod([0,.973,.792],[0,.983,.792],.049,0x476366,24)
   for(let y of [.932,.944,.955,.968])b.rod([0,y,.786],[0,y+.004,.788],.055,0x393a38,24)
   for(let k of [-1,1]){
    b.rod([k*.039,.922,.773],[k*.079,.922,.773],.019,0x151a18,10)
    b.rod([k*.077,.922,.773],[k*.082,.922,.773],.017,0x757a74,10)
    b.box(k*.094,.853,.705,.059,.034,.02,0x2a2923)
   }
   glow.face([[-.071,1.019,.979],[.071,1.019,.979],[.071,1.214,.824],[-.071,1.214,.824]],0xffffff)
   for(let e of [-1,1]){
    b.chain([[e*.05,.949,.793],[e*.065,1.014,.976],[e*.065,1.042,.951]],.007,black)
    b.rod([e*.064,1.020,.976],[e*.071,1.115,.897],.0035,steel)
   }
   b.rod([-.07,1.019,.979],[.07,1.019,.979],.006,black)
   b.rod([-.07,1.215,.824],[.07,1.215,.824],.0025,steel)
  }
  // radio aerial on the spine
  let p=f?[0,1.524,2.709]:(t?[0,2.028,1.6]:[.231,1.842,-1.18]),q=f?[0,2.372,5.23]:[0,last(s.fin)[0],last(s.fin)[2]]
  b.rod([p[0],f?1.057:t?1.517:.843,p[2]],p,f?.022:.016,blue,8,.009)
  b.rod([0,q[1]-.127,q[2]],q,.014,blue)
  b.rod(p,q,.003,0x212426,4)
  b.rod([0,f?1.15:.884,2.094],q,.0025,0x303537,4)
  b.rod([0,s.tail[0][1]-.52,s.end-1.91],[0,s.tail[0][1]-.421,s.end-.565],.029,inkMetal)
 }
 glow.build(root,'canopy',glassMat,zero,false)
}
function loads(s,D,b,root,mat){
 if(!isF(s))return
 for(let i=0;i<8;i++){
  let sign=i%2?1:-1,x=sign*(3.83-Math.floor(i/2)*.39),y=interp(s.wing,Math.abs(x))[1]-.379
  let a=D?new Batch():b
  if(D)for(let z of [-.562,.54])b.box(x,y+.133,z,.059,.168,.173,blue)
  let end=(z)=>[x,y,z]
  a.rod(end(-1.053),end(.72),.063,0x9a9e9c,D?12:5)
  a.rod(end(-1.29),end(-.625),.046,0x5e5f44,D?12:5,.065)
  a.rod(end(-1.407),end(-1.29),.011,0x606649,D?12:5,.046)
  if(D){
   a.rod(end(-1.224),end(-1.2),.051,0xe1b743,12)
   a.rod(end(.728),end(.749),.061,0x24221d,12)
   for(let k of [-1,1])a.box(x,y,.596,.323,.011,.274,0x8a8e86,[0,0,k*.7854])
   a.build(root,'rocket'+i,ordnance,[x,y,-.221])
  }
 }
 let r=new Batch(),x=.741,y=-.98,z=-.063
 for(let u of [-1,1]){
  b.box(u*x,-.654,-.087,.113,.313,.841,blue)
  b.oval(u*x,-.718,-.152,.097,.12,.531,blue)
 }
 r.oval(x,y,z-.196,.184,.184,.544,0x5c5a40,D?18:8)
 r.rod([x,y,z+.034],[x,y,z+.608],.16,0x56583b,12,.048)
 r.rod([x,y,z-.562],[x,y,z-.529],.14,0xcfab36,12,.15)
 for(let k of [-1,1]){r.box(x,y,z+.543,.394,.018,.373,0x606144,[0,0,.785*k]);r.box(x+k*.142,y,z+.656,.015,.3,.156,0x606144);r.box(x,y+k*.143,z+.656,.3,.015,.156,0x606144)}
 r.build(root,'bomb',ordnance,[x,y,z])
}
export function aircraft(type='f4u',detail=true){
 const id=type+(detail?'_full':'_lod')
 if(cadCache.has(id))return cadCache.get(id).clone()
 let s=shapes[type],root=new THREE.Group(),mat=painter(s),b=new Batch()
 root.name=s.name;root.userData.eye=s.eye.slice()
 skins(s,detail,root,mat,b)
 let mach=detail?new Batch():b;engine(s,detail,mach,root,detail?bare:mat);if(detail)mach.build(root,'radialEngine',bare)
 let cockpit=detail?new Batch():b;cabin(s,detail,cockpit,root,mat);if(detail)cockpit.build(root,'cockpitFrames',powder)
 loads(s,detail,b,root,mat)
 if(detail)panel(root,b,mat,s)
 if(detail)landingGear(root,s)
 if(detail&&!isF(s))bomberCockpit(root,s)
 b.build(root,'airframe',mat)
 cadCache.set(id,root);return root.clone()
}
export function animateAircraft(group,time,roll=0,pitch=0,yaw=0,rockets=8,cockpit=false,bomb=true,retracted=1,flaps=0){
 let corsair=group.name==='F4U-1D',up=clamp(retracted/.875,0,1)
 let q=clamp((retracted-.842)/.158,0,1),open=1-q*q*(3-2*q)
 for(let o of group.children){
  let side=o.name.endsWith('L')?-1:1
  switch(o.name){
   case 'elevatorL':case 'elevatorR':o.rotation.x=-pitch*.393;break
   case 'aileronL':o.rotation.x=roll*.262;break
   case 'aileronR':o.rotation.x=-roll*.262;break
   case 'rudder':o.rotation.y=yaw*.445;break
   case 'gearL':case 'gearR':o.visible=retracted<(corsair?.928:.99);
    if(corsair)o.rotation.set(-up*87*PI/180,side*up*PI*.5,0,'XYZ')
    else o.rotation.z=(group.name==='TBM-3'?96:-91)*(o.name==='gearL'?-1:1)*retracted*PI/180
    break
   case 'wellOuterL':case 'wellOuterR':o.rotation.z=side*open*93*PI/180;break
   case 'wellInnerL':case 'wellInnerR':o.rotation.z=-side*open*93*PI/180;break
   case 'wellFrontL':case 'wellFrontR':o.rotation.x=(1-up)*86*PI/180;break
   case 'tailDoorL':case 'tailDoorR':o.rotation.z=side*open*84*PI/180;break
   case 'gearTail':o.visible=retracted<(corsair?.928:.99);o.rotation.x=corsair?-up*PI/2:retracted*PI/2;break
   case 'flapL':case 'flapR':o.rotation.x=flaps*PI/180;break
   case 'propeller':o.visible=time===0;o.rotation.z=time*141;break
   case 'propBlur':o.visible=time!==0||group.children.length<=5;break
   case 'pilot':o.visible=!cockpit;break
   case 'bomb':o.visible=bomb;break
   default:if(o.name.startsWith('rocket'))o.visible=Number(o.name.slice(6))>=8-rockets
  }
 }
}




// Panel dimensions normalized from AN 01-45HA-1, sec. I, fig. 5, main + right-hand sub-panel.
// Needle origin convention: +Y at zero, negative rotation around +Z reads clockwise.
const powder=new THREE.MeshStandardMaterial({vertexColors:true,metalness:.13,roughness:.62,side:THREE.DoubleSide})
powder.name='cockpitParkerized'
const luminous=new THREE.MeshBasicMaterial({vertexColors:true,side:THREE.DoubleSide})
luminous.name='dialPhosphor'
const gaugeGlass=new THREE.MeshPhysicalMaterial({color:0x9edbe6,roughness:.13,opacity:.086,side:THREE.DoubleSide,transparent:true,depthWrite:false})
gaugeGlass.name='dialGlass'
const bare=new THREE.MeshStandardMaterial({vertexColors:true,metalness:.735,roughness:.342,side:THREE.DoubleSide})
bare.name='alloyEngine'
const ordnance=new THREE.MeshStandardMaterial({vertexColors:true,metalness:.32,roughness:.558,side:THREE.DoubleSide})
ordnance.name='ordnanceEnamel'
const attire=new THREE.MeshStandardMaterial({vertexColors:true,metalness:.012,roughness:.795,side:THREE.DoubleSide})
attire.name='pilotCloth'
function panel(root,b,mat,s){
 const f=isF(s),t=isB(s),M=f?.000704:.000776,Z=f?.757:t?-.698:-.538
 let plate=new Batch(),ring=new Batch(),windows=new Batch(),c=document.createElement('canvas');c.width=c.height=2048
 let g=c.getContext('2d');g.scale(1.775,1.775)
 const pos=(x,y,z=0)=>[(x-644)*M,(f?.907:t?1.159:.91)-(y-192)*M,Z+z]
 const uv=(x,y)=>[x*3.55,y*3.55]
 const milk='#f3e9c4',ivory=0xf3ead1,shale=0x181e20
 function disk(x,y,r,color,line=0){
  g.beginPath();g.arc(x,y,r,0,TAU)
  if(line){g.lineWidth=line;g.strokeStyle=color;g.stroke()}
  else{g.fillStyle=color;g.fill()}
 }
 function line(x,y,x2,y2,w,col=milk){g.strokeStyle=col;g.lineWidth=w;g.beginPath();g.moveTo(x,y);g.lineTo(x2,y2);g.stroke()}
 function text(x,y,t,size=9,col=milk,bold=true){g.font=(bold?'bold ':'')+size+'px Arial';g.fillStyle=col;g.textAlign='center';g.textBaseline='middle';g.fillText(t,x,y)}
 function label(x,y,w,h,t,sub=''){
  g.fillStyle='#161b1e';g.fillRect(x-w/2,y-h/2,w,h)
  g.strokeStyle='#aaa793';g.lineWidth=.65;g.strokeRect(x-w/2,y-h/2,w,h)
  text(x,y-(sub?4:0),t,Math.min(10,w/(t.length*.67)));if(sub)text(x,y+6,sub,6)
  for(let side of [-1,1])disk(x+side*(w/2-4),y,1.5,'#999788')
 }
 function tube(x,y,r,col){let [xx,yy,zz]=pos(x,y,.007);ring.raw(new THREE.TorusGeometry(r*M,.00241,8,40),col,[xx,yy,zz])}
 function needle(x,y,name,len,width=2.35,z=.0028,col=ivory,tail=.18){
  let batch=new Batch(),p=pos(x,y,z)
  const local=(u,v)=>[p[0]+u*M,p[1]+v*M,p[2]]
  batch.face([local(-width,-tail*len),local(width,-tail*len),local(width*.73,len*.79),local(0,len),local(-width*.73,len*.79)],col)
  batch.rod(local(0,0),[p[0],p[1],p[2]+.001],.0026,0x89877e,10)
  batch.build(root,'needle'+name,luminous,p,false)
 }
 const contour=f?[[137,529],[166,469],[208,413],[269,354],[346,302],[433,259],[529,224],[616,210],[692,211],[766,222],[872,252],[948,298],[1023,354],[1090,425],[1149,524],[1149,591],[1095,608],[1079,650],[968,650],[944,602],[359,602],[340,650],[221,650],[205,608],[137,594]]:t?
 [[143,428],[157,382],[211,266],[236,239],[278,229],[548,202],[681,200],[846,209],[1008,229],[1039,248],[1125,385],[1138,424],[1127,463],[1107,492],[1071,511],[999,516],[911,516],[890,501],[349,501],[332,525],[228,525],[193,513],[156,481]] :
 [[146,386],[177,316],[266,272],[342,238],[463,215],[581,207],[717,207],[854,219],[963,247],[1042,284],[1117,319],[1144,391],[1144,615],[136,615]]
 const sub=f?[[839,657],[1095,657],[1122,930],[930,930],[899,853]]:t?[[494,503],[787,503],[787,887],[494,887]]:[[211,625],[1071,625],[1042,756],[234,756]]
 function plateFace(pts){
  for(let t of THREE.ShapeUtils.triangulateShape(pts.map(a=>new THREE.Vector2(...a)),[])){
   let p=t.map(i=>pts[i])
   plate.face(p.map(([x,y])=>pos(x,y)),0xffffff,p.map(([x,y])=>uv(x,y)))
  }
  for(let i=0;i<pts.length;i++){
   let a=pts[i],q=pts[(i+1)%pts.length]
   ring.face([pos(...a),pos(...q),pos(...q,-.035),pos(...a,-.035)],shale)
  }
 }
 plateFace(contour);plateFace(sub)
 ring.chain(contour.slice(0,f?15:12).map(([x,y])=>pos(x,y,-.004)),.0121,0x161615,12)
 // black wrinkle finish, maintenance tags, lamp and drop-tank selector
 g.fillStyle='#303536';g.fillRect(0,0,1200,1200)
 let seed=11
 for(let i=0;i<23500;i++){
  seed=seed*48271%2147483647;let x=seed%1142;seed=seed*48271%2147483647;let y=seed%851+165
  g.fillStyle=i%2?'#ffffff12':'#05070836';g.fillRect(x,y,1,1)
 }
 if(f){
 label(636,337,99,31,'CARB. AIR TEMP.','SHIFT TO LOWER BLOWER')
 label(412,584,117,27,'FLAPS  125 KNOTS','GEAR DOWN   170 KNOTS')
 label(539,274,94,33,'F4U-1D   •   NAVY','MODEL   R-2800-8W')
 label(759,274,92,33,'MAX. 2700 R.P.M.','TAKE-OFF    54 IN. HG')
 label(649,303,106,22,'MAGNETO  •  BOTH')
 label(1014,894,115,26,'HYDRAULIC PRESS.','SERVICE   1000 PSI')
 for(let [x,y,col] of [[703,342,0x6c241e],[648,254,0xd1a65e],[522,441,0x141413],[841,457,0x1f221f],[273,579,0x191c1a]]){
  ring.rod(pos(x,y,.001),pos(x,y,.011),.0078,steel,16)
  ring.oval(...pos(x,y,.013),.0066,.0066,.0059,col)
 }
 disk(257,567,44,'#131919');text(257,548,'DROP TANK',10);text(236,568,'LOCK',7);text(241,583,'RELEASE',7)
 ring.rod(pos(261,562,.015),pos(292,621,.02),.007,0x9da094,8)
 }else if(t){
  label(633,236,134,36,'TBM-3  •  U.S. NAVY','WRIGHT  R-2600-20')
  label(651,336,103,25,'AUTO PILOT','TRIM   •   RUDDER')
  label(808,253,118,27,'GYRO CONTROLS','ELEVATOR   •   AILERON')
  label(636,660,129,28,'FUEL SELECTOR','RESERVE   •   MAIN')
  label(634,839,156,26,'DROPPABLE TANKS','LEFT     •     RIGHT')
  for(let j=0;j<5;j++){ring.rod(pos(602+j*58,292,.003),pos(602+j*58,292,.031),.012,black,14);ring.oval(...pos(602+j*58,292,.032),.009,.009,.004,steel)}
  for(let i=0;i<4;i++)for(let j=0;j<2;j++)disk(639+i*20,464+j*14,4,'#101316')
  ring.rod(pos(636,700,.021),pos(714,763,.017),.014,0x96998b,10)
 }else{
  label(645,238,138,29,'SB2C-4  •  U.S. NAVY','WRIGHT  R-2600')
  label(634,688,174,52,'CAUTION   •   DIVE BRAKES','CHECK WING LOCKS')
  label(815,482,96,25,'ALTITUDE','INDICATOR')
  label(439,690,81,24,'AUTO PILOT')
  label(838,688,74,32,'ARMING','SAFE')
  for(let j=0;j<3;j++){
   ring.rod(pos(812+j*20,535),pos(812+j*20,535,.032),.007,steel,10)
   ring.oval(...pos(812+j*20,535,.034),.007,.008,.006,j===1?0x9c3933:black)
  }
  ring.rod(pos(881,655,.025),pos(936,729,.071),.018,0xb1ae96,14)
 }
 // centre, radius, type, minimum, maximum, major count, sweep endpoints, rotatable hand
 let gauges=[
 [275,464,49,'R.P.M.',0,45,9,-150,150,'RPM'],[382,384,49,'ALT',0,10,10,0,360,'Alt100'],[519,375,46,'GYRO'],[648,410,46,'COMPASS',0,360,12,0,360,'Compass'],
 [779,394,56,'HORIZON'],[923,398,47,'HOURS',0,24,12,0,360,'ClockMinute'],[1019,591,46,'ENGINE'],[894,534,45,'CYL. TEMP.',0,4,4,-65,65,'CHT'],
 [771,534,46,'CLIMB',-5,5,10,-235,55,'VSI'],[649,532,46,'TURN'],[527,533,47,'KNOTS',0,20,10,0,360,'IAS'],[401,508,47,'MANIFOLD',10,60,5,-120,180,'MAP'],
 [921,721,46,'FUEL',0,240,6,-145,145,'Fuel'],[1039,721,46,'HYD.',0,2000,4,-90,90,'Hydraulic'],[999,830,47,'VOLTS',0,40,4,-65,65,'Volt']]
 if(!f){
  // TBM-3 AN 01-190EB-1 fig.33-34. SB2C-4E references show the lower centre console.
  const centres=t?
    [[225,431],[388,311],[647,412],[644,575],[791,393],[992,302],[1080,420],[951,426],[359,427],[495,422],[497,309],[276,311],[559,748],[739,747],[987,603]]:
    [[253,360],[480,325],[510,492],[735,328],[675,479],[911,349],[335,473],[935,491],[334,568],[478,355],[612,332],[374,352],[1005,689],[316,691],[1041,441]]
  if(t){centres[14]=[727,790];centres[13]=[727,592];centres[3]=[584,592];centres[12]=[565,783]}
  else{centres[1]=[486,315];centres[9]=[841,355];centres[3]=[722,324];centres[5]=[961,355];centres[7]=[942,488];centres[8]=[335,562];centres[6]=[331,457]}
  gauges=gauges.map((row,i)=>[...centres[i],...(row.slice(2))])
 }
 for(let [x,y,R,type,lo,hi,count,begin,end,hand] of gauges){
  let r=R-5
  let gradient=g.createRadialGradient(x-10,y-9,3,x,y,R);gradient.addColorStop(0,'#1c2223');gradient.addColorStop(.86,'#090e10');gradient.addColorStop(1,'#05080b')
  disk(x,y,R+5,'#141616');disk(x,y,R+1,gradient);disk(x,y,r+2,'#98978b',.61)
  tube(x,y,R,0x1c2021);tube(x,y,R-5,0x4d5050)
  for(let a of [-1,1])for(let d of [-1,1]){
   let u=x+.80*R*a,v=y+.8*R*d
   disk(u,v,5,'#121818');disk(u,v,3,'#9c9d94');line(u-2,v+d,u+2,v-d,1.5,'#464744')
  }
  let mid=pos(x,y,.0083)
  windows.grid(1,36,(i,j)=>windows.v([mid[0]+i*(r-.2)*M*cos(TAU*j/36),mid[1]+i*(r-.2)*M*sin(TAU*j/36),mid[2]]))
  if(hand){
   let ticks=type==='KNOTS'||type==='R.P.M.'?10:5
   for(let i=0;i<=count*ticks;i++){
    let t=i/(count*ticks),a=mix(begin,end,t)*PI/180,u=sin(a),v=-cos(a),big=i%ticks===0
    line(x+r*u,y+r*v,x+(r-(big?6:3))*u,y+(r-(big?6:3))*v,big?1.7:.78)
    if(!big||(end-begin===360&&t===1))continue
    let val=Math.round(mix(lo,hi,t)),sz=type==='HYD.'?7.2:hi>=100?8.8:11
    if(type==='COMPASS')val=['N','3','6','E','12','15','S','21','24','W','30','33'][i/ticks]
    if(type==='HOURS'&&val===0)val=24
    if(type==='CLIMB')val=Math.abs(val)
    text(x+(r-13)*u,y+(r-13)*v,val,sz)
    if(type==='KNOTS'&&i%25===0)text(x+19*u,y+19*v,20+val,6.6,'#aebfb1')
   }
   if(!['COMPASS','HOURS'].includes(type))text(x,y+(type==='KNOTS'?-9:8),type,type==='MANIFOLD'?6.2:7)
   if(type==='R.P.M.')text(x,y+17,'× 100',5.5)
   if(type==='HYD.')text(x,y+18,'LBS / SQ IN',6)
   if(type==='CLIMB')text(x,y+18,'1000 FT',6)
   if(type==='FUEL')text(x,y+18,'U.S. GAL',6)
   if(type==='CYL. TEMP.')text(x,y+18,'100 °C',6)
   if(type==='ALT')text(x,y+18,'FEET',6)
   if(type==='HOURS')needle(x,y,'ClockHour',24,2.75,.00365)
   if(type==='ALT')needle(x,y,'Alt1000',24,3.23,.00365)
   needle(x,y,hand,r-2,type==='HOURS'?1.08:1.9)
  }else if(type==='HORIZON'){
   for(let a=-70;a<=70;a+=10){
    let u=sin(a*PI/180),v=-cos(a*PI/180)
    line(x+r*u,y+r*v,x+(r-6)*u,y+(r-6)*v,a%30===0?2.7:1.2)
   }
   let H=new Batch(),hp=pos(x,y,.0024)
   H.box(...hp,.062,.00165,.00095,ivory)
   for(let s of [-1,1]){H.box(hp[0],hp[1]+.009*s,hp[2],.015,.001,.0008,ivory);H.box(hp[0],hp[1]+.016*s,hp[2],.026,.001,.0008,ivory)}
   H.build(root,'needleHorizon',luminous,hp,false)
   ring.box(mid[0]-.008,mid[1]-.004,mid[2]-.002,.012,.0017,.001,0xffbd4c)
   ring.box(mid[0]+.008,mid[1]-.004,mid[2]-.002,.012,.0017,.001,0xffbd4c)
   ring.oval(mid[0],mid[1]-.004,mid[2]-.002,.0016,.0016,.0011,0xfdb55a,6)
  }else if(type==='TURN'){
   text(x-25,y-13,'L',11);text(x+25,y-13,'R',11)
   line(x-33,y+11,x+33,y+11,11,'#d0d0bd')
   for(let dx of [-7,7])line(x+dx,y+4,x+dx,y+18,2,'#303638')
   disk(x,y+11,5,'#080e10');text(x,y+25,'2 MIN',7)
   needle(x,y,'Turn',35,2.8)
  }else if(type==='GYRO'){
   g.fillStyle='#303a3b';g.fillRect(x-32,y-19,64,21);text(x,y+12,'DIR. GYRO',7)
   text(x,y-10,'15    12    E',11);line(x,y-24,x,y+1,1.9,'#d4b68a')
  }else{
   text(x,y-25,'OIL °C',7);text(x,y+22,'FUEL   OIL',7)
   for(let i=0;i<=12;i++){
    let a=TAU*i/12;line(x+36*sin(a),y-36*cos(a),x+31*sin(a),y-31*cos(a),1.3)
   }
   line(x,y,x-9,y-23,1.9);line(x-11,y+4,x-25,y+12,1.9);line(x+11,y+4,x+19,y-6,1.9)
  }
 }
 let map=new THREE.CanvasTexture(c);map.colorSpace=THREE.SRGBColorSpace;map.anisotropy=8;map.name=f?'AN_01-45HA_1':t?'AN_01-190EB_1':'SB2C_panel'
 let faceMat=new THREE.MeshBasicMaterial({map,side:THREE.DoubleSide});faceMat.name='panelInstrument'
 plate.build(root,'cockpitPanel',faceMat,zero,false)
 ring.build(root,'instrumentBezels',powder)
 windows.build(root,'instrumentWindows',gaugeGlass,zero,false)
}






// F4U-1D 32 x 8 main wheels. Struts hinge aft while the axle rolls flat.
const gearMaterial=new THREE.MeshStandardMaterial({vertexColors:true,roughness:.58,metalness:.28,side:THREE.DoubleSide})
gearMaterial.name='landingGear'
// Keep the inboard flap hinge clear of the aft edge of the Corsair wheel bay.
function wellChord(x,k){
 let w=clamp((x-1.29)/.126,0,1)*clamp((2.48-x)/.219,0,1)
 return k+.08*w*(k<.743?k/.743:(1-k)/.257)
}
function corsairWells(root,s,side){
 let m=painter(s),U=layout(s),id=side<0?'L':'R'
 let metal=new Batch(),hull=0x283340,inside=0x3f4d4f
 const P=(x,t,d=0)=>{
    let [_,base,le,te,q]=interp(s.wing,x),k=wellChord(x,t),c=te-le
    let r=(.2969*Math.sqrt(k)-.126*k-.3516*k*k+.2843*k**3-.1036*k**4)*5*q*c
    return [side*x,base-r+(4*.016*k*(1-k)-.037*(k-.25))*c+d,mix(le,te,k)]
 }
 let edge=[[1.416,.442],[1.748,.442],[1.748,.141],[2.12,.141],[2.12,.442],[2.258,.442],[2.258,.743],[1.416,.743],[1.416,.442]]
 for(let i=1;i<edge.length;i++){
    let [x,k]=edge[i-1],[y,l]=edge[i]
    metal.grid(1,12,(j,n)=>{
       let p=P(mix(x,y,n/12),mix(k,l,n/12));if(j)p[1]=-.574
       metal.v(p,white,j?hull:inside)
    })
    metal.chain(Array.from({length:13},(_,j)=>P(mix(x,y,j/12),mix(k,l,j/12),-.002)),.0064,0x233140,5)
 }
 metal.box(side*1.843,-.567,.542,.831,.033,.924,hull)
 metal.box(side*1.94,-.576,-.36,.344,.041,.921,hull)
 for(let i=0;i<6;i++){
   let x=1.483+i*.143
   metal.rod([side*x,-.588,.145],[side*x,-.595,.929],.011,inside,6)
 }
 metal.rod([side*1.763,-.726,-.587],[side*2.131,-.726,-.587],.074,steel,12)
 metal.build(root,'wheelBay'+id,gearMaterial)
 function cover(name,left,right,start,end,pivot){
   let door=new Batch()
   for(let j of [0,1])door.grid(8,12,(u,v)=>{
      let x=mix(left,right,u/8),k=mix(start,end,v/12)
      let p=P(x,k,.016*j)
      door.v(p,j?white:U.wing(p[0],p[2],false),j?0x324357:0xffffff)
   },side<0?j===1:j===0)
   for(let [a,b,c,d] of [[left,start,left,end],[right,start,right,end],[left,start,right,start],[left,end,right,end]]){
     door.grid(1,12,(u,v)=>door.v(P(mix(a,c,v/12),mix(b,d,v/12),.016*u),white,0x283541))
     door.chain(Array.from({length:7},(_,j)=>P(mix(a,c,j/6),mix(b,d,j/6),.016)),.0062,steel)
   }
   for(let u of [.123,.391,.689,.901]){
      let t=mix(start,end,u)
      door.chain(Array.from({length:8},(_,j)=>P(mix(left+.031,right-.031,j/7),t,.018)),.009,0x48535a)
      for(let x of [left+.036,right-.036])door.oval(...P(x,t,.025),.007,.007,.007,steel,6)
   }
   door.build(root,name+id,m,pivot)
 }
 cover('wellInner',1.416,1.835,.442,.743,P(1.416,.576))
 cover('wellOuter',1.839,2.258,.442,.743,P(2.258,.576))
 cover('wellFront',1.748,2.12,.141,.442,P(1.934,.141))
}
function landingGear(root,s){
 function wheel(a,x,y,z,r,t,tail=false){
  let square=[[-.91,.43],[-1,.64],[-.956,.85],[-.83,.94],[-.62,.985],[-.46,.99],[-.43,.962],[-.366,.962],[-.355,.997],[-.12,1],[-.097,.98],[.097,.98],[.12,1],[.355,.997],[.366,.962],[.43,.962],[.46,.99],[.62,.985],[.83,.94],[.956,.85],[1,.64],[.91,.43]]
  a.grid(square.length-1,32,(i,j)=>{
   let [u,v]=square[i],ang=j*TAU/32
   a.v([x+t*u,y+r*v*cos(ang),z+r*v*sin(ang)],white,i%8===4?0x111419:0x222427)
  },true)
  for(let k of [-1,1]){
   function P(u,v=0,q=0){return [x+k*t*u,y+v*r*cos(q),z+v*r*sin(q)]}
   a.rod(P(0),P(.91),r*.515,0x7e8781,24)
   a.rod(P(.91),P(.931),r*.403,0x474d4d,24)
   a.rod(P(.931),P(1.14),r*.189,0x989e93,14)
   a.rod(P(1.14),P(1.21),r*.104,0x424947,10)
   if(!tail)for(let i=0;i<8;i++){
    let ang=i*TAU/8
    a.rod(P(.92,.315,ang),P(1.014,.315,ang),.032,0x292b2b,7)
    a.rod(P(.934,.234,ang+.39),P(1.067,.234,ang+.39),.014,0xb1b7aa,6)
   }
  }
 }
 if(!isF(s)){bomberGear(root,s,wheel);return}
 for(let k of [-1,1]){
  let a=new Batch(),x=1.965*k
  corsairWells(root,s,k)
  function rod(y,z,h,w,r,c,r2=r){a.rod([x,y,z],[x,h,w],r,c,12,r2)}
  rod(-.72,-.587,-1.374,-.666,.067,0x98a29f,.054)
  rod(-1.371,-.666,-1.77,-.709,.041,0xced0c7)
  rod(-1.595,-.691,-1.886,-.715,.057,0x777e81)
  rod(-1.363,-.65,-1.485,-.472,.021,steel)
  rod(-1.485,-.472,-1.636,-.688,.021,steel)
  for(let h of [-.85,-.942,-1.29,-1.37,-1.66,-1.788])rod(h,-.585+(h+.66)*.106,h-.038,-.585+(h+.66)*.106,.071,0x535b5f)
  a.rod([x,-1.886,-.715],[1.875*k,-1.886,-.715],.055,0x707675,12)
  a.chain([[x-.066*k,-.648,-.594],[x-.079*k,-1.33,-.714],[x-.066*k,-1.547,-.815],[x-.077*k,-1.84,-.816],[x-.096*k,-1.891,-.72]],.009,0x212527)
  a.rod([x,-.754,-.592],[x,-.975,-.616],.079,0x6a797a,14)
  for(let j=0;j<8;j++){
     let c=TAU*j/8
     a.oval(x+Math.sin(c)*.073,-.924,-.609+Math.cos(c)*.073,.009,.019,.009,0x344752,7)
  }
  wheel(a,1.837*k,-1.886,-.715,.406,.108)
  a.build(root,k<0?'gearL':'gearR',gearMaterial,[x,-.72,-.587]).visible=false
 }
 let a=new Batch()
 wheel(a,0,-.712,5.74,.159,.06,true)
 for(let k of [-1,1]){
  a.rod([k*.082,-.712,5.74],[k*.078,-.465,5.634],.021,steel,8)
  a.rod([k*.081,-.463,5.632],[0,-.447,5.63],.031,steel)
  let door=new Batch()
  door.box(.072*k,-.154,5.778,.14,.014,.784,blue,[-.138,0,0])
  door.rod([.071*k,-.191,5.424],[.071*k,-.093,6.113],.009,steel)
  door.build(root,k<0?'tailDoorL':'tailDoorR',gearMaterial,[.144*k,-.154,5.778])
 }
 a.rod([0,-.455,5.634],[0,-.061,5.575],.047,steel,12)
 a.rod([0,-.451,5.65],[0,-.115,5.933],.017,steel)
 a.build(root,'gearTail',gearMaterial,[0,-.17,5.578]).visible=false
}


// Avenger main struts fold outboard. On the Helldiver they fold inboard.
function bomberGear(root,s,wheel){
 const t=isB(s),dir=t?-1:1,X=t?1.669:2.487,Y=t?-1.822:-1.807,Z=t?-.533:-.431,R=t?.425:.418
 for(let k of [-1,1]){
  let x=k*(X+dir*.216),a=new Batch(),pivot=[x,t?-.144:-.268,t?-.101:-.149],bottom=[x,Y,Z]
  let u=(f,dx=0,dz=0)=>[x+dx*k,mix(pivot[1],Y,f),mix(pivot[2],Z,f)+dz]
  a.rod(u(0),u(.69),.071,0x909e9f,10,.062)
  a.rod(u(.68),u(.928),.046,0xcfd2cb,12)
  a.rod(u(.907),bottom,.066,steel,12)
  a.rod(bottom,[k*X,Y,Z],.058,steel,12)
  a.rod(u(.635),u(.777,0,.169),.018,steel)
  a.rod(u(.777,0,.169),u(.912),.019,steel)
  a.rod(u(.543),u(.315,-dir*.446,.21),.029,steel)
  a.rod(u(.315,-dir*.446,.21),u(.034,-dir*.881,.314),.041,0x8e9492)
  for(let h of [.14,.397,.603,.686,.945])a.rod(u(h),u(h+.023),.079,0x454d56)
  a.chain([u(.01,-.057),u(.51,-.088,.068),u(.87,-.084,.083),u(.957,-.083,.061),u(.99,-.08)],.009,0x202526)
  let cover=t?.249:.435
  a.box(...u(.436,dir*.108),.029,.761,cover,blue,[t?.249:.174,0,0])
  for(let h of [.264,.346,.465,.579])a.box(...u(h,dir*.081),.038,.018,cover*.929,steel,[t?.249:.174,0,0])
  wheel(a,k*X,Y,Z,R,.122)
  a.build(root,k<0?'gearL':'gearR',gearMaterial,pivot).visible=false
 }
 let a=new Batch(),z=t?6.097:5.865,y=t?-.805:-.598,h=t?-.253:-.094
 wheel(a,0,y,z,t?.147:.143,.051,true)
 for(let k of [-1,1]){
  a.rod([k*.076,y,z],[k*.076,y+.199,z-.134],.024,steel,8)
  a.rod([k*.076,y+.199,z-.134],[0,y+.247,z-.124],.026,steel,8)
 }
 a.rod([0,y+.201,z-.122],[0,h,z-.174],.047,steel,10)
 a.rod([0,y+.201,z-.124],[0,h,z+.106],.018,steel,8)
 a.build(root,'gearTail',gearMaterial,[0,h,z-.17]).visible=false
}
function bomberCockpit(root,s){
 const t=isB(s),h=t?1.159:.91,z=t?-.698:-.538,b=new Batch(),green=0x374534,metal=0x677068
 b.box(0,h-.527,z-.126,.848,.777,.111,green)
 b.oval(0,h-.118,z-.309,.421,.122,.289,black,32)
 b.box(0,h-.02,z-.066,.132,.061,.123,0x181c20)
 b.rod([0,h,z-.026],[0,h+.036,z-.023],.052,0x202422,18)
 b.rod([0,h+.037,z-.024],[0,h+.043,z-.021],.04,0x384146,20)
 let sight=new Batch(),eye=s.eye[1]
 sight.face([[-.061,eye-.095,z+.135],[.061,eye-.095,z+.135],[.061,eye+.069,z-.021],[-.061,eye+.069,z-.021]],0xffffff)
 sight.build(root,'reflectorSight',glassMat,zero,false)
 for(let k of [-1,1]){
  b.rod([k*.04,h+.012,z-.02],[k*.061,eye-.095,z+.135],.006,black)
  b.rod([k*.061,eye-.095,z+.135],[k*.061,eye+.069,z-.021],.0025,steel)
 }
 b.box(0,h-.796,z+.49,.898,.062,1.442,green)
 b.box(0,h-.646,z+.562,.411,.097,.46,0x31382f)
 b.box(0,h-.356,z+.843,.427,.63,.09,green)
 b.rod([0,h-.707,z+.461],[0,h-.405,z+.472],.016,metal)
 b.rod([0,h-.405,z+.472],[0,h-.312,z+.421],.019,black)
 b.oval(0,h-.305,z+.421,.021,.022,.023,black)
 for(let k of [-1,1]){
  b.box(k*.426,h-.397,z+.494,.059,.539,1.018,green)
  b.rod([k*.413,h-.129,z-.011],[k*.413,h-.129,z+.95],.019,0x202523,9)
  b.rod([k*.409,h-.156,z-.01],[k*.409,h-.156,z+.93],.005,0x737873,7)
  for(let h0 of [.062,.119,.176,.223])b.rod([k*.401,h-.135,z+h0],[k*.393,h-.135,z+h0],.005,0x696f6f,6)
  for(let j=0;j<3;j++){
   let xx=k*(.214+j*.041)
   b.rod([xx,h-.628,z+.017],[xx,h-.41,z+.011],.013,0x1a1c1b,8)
   b.rod([xx,h-.613,z+.02],[xx,h-.591,z+.018],.017,metal,8)
   b.rod([xx,h-.455,z+.013],[xx,h-.437,z+.012],.017,metal,8)
  }
  b.box(k*.345,h-.409,z+.536,.139,.082,.877,0x212921)
  b.rod([k*.391,h-.147,z+.063],[k*.391,h-.147,z+.912],.018,metal,10)
  b.rod([k*.379,h-.189,z+.056],[k*.379,h-.189,z+.92],.008,black)
  for(let i=0;i<6;i++){
   let a=z+.193+i*.063
   b.rod([k*.342,h-.372,a],[k*.342,h-.34,a-.006],.009,steel)
   b.oval(k*.342,h-.34,a-.006,.01,.009,.013,i===1?0xc2361d:0x353636)
   b.rod([k*.391,h-.147,a],[k*.391,h-.147,a+.012],.021,0x4d584c,10)
  }
  b.box(k*.162,h-.671,z+.075,.14,.155,.048,metal)
  b.rod([k*.217,h-.601,z+.129],[k*.109,h-.601,z+.129],.021,0x525954,12)
  for(let i=0;i<5;i++)b.box(k*.162,h-.638-i*.021,z+.106,.124,.009,.029,0x202624)
  for(let i=0;i<3;i++)b.chain([[k*.202,h-.36-i*.022,z-.006],[k*.213,h-.431-i*.023,z+.062],[k*.25,h-.749,z+.052]],.011,0x282721)
 }
 b.box(-.318,h-.309,z+.306,.093,.104,.179,0x373a32)
 b.rod([-.318,h-.279,z+.306],[-.286,h-.186,z+.341],.009,0x626864)
 b.rod([-.351,h-.192,z+.341],[-.238,h-.192,z+.341],.018,black)
 b.oval(-.236,h-.192,z+.341,.009,.019,.019,0x993123)
 if(!t){
  b.box(.332,h-.31,z+.027,.061,.116,.038,green)
  b.rod([.331,h-.299,z+.042],[.331,h-.299,z+.075],.018,metal)
  b.rod([.331,h-.299,z+.075],[.31,h-.375,z+.075],.009,metal)
  b.rod([.31,h-.375,z+.075],[.31,h-.375,z+.109],.014,black)
 }
 b.build(root,'bombardierControls',powder)
}
