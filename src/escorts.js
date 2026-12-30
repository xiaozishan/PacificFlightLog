// Ten-Go escort fleet. Metres; +Y up, bow -Z, starboard +X.
// Distinct stations for each class. Drawings and choices in research/escorts.md.
import * as THREE from 'three'

const TAU=2*Math.PI, {sin,cos,abs,min,max}=Math, sides=[-1,1]
const V=(x,y,z)=>new THREE.Vector3(x,y,z)
const mix=(a,b,t)=>a+(b-a)*t
const grey=0x78828a,mid=0x69737a, dark=0x454e56, shadow=0x242b31, gun=0x424b56,
      rim=0x9aa2a4, plate=0x878f94, glass=0x19363f, canvas=0xb0aa98,
      tar=0x202429, red=0x793933, bronze=0x997241, linoleum=0x826859,
      wood=0x917964, white=0xdad9cc, wire=0x383f46
// name, class, L, B, T, deck at midships, forecastle, bow height, stem rake,
//                bridge / fwd mast / funnel / torpedo mount / funnel / TT / aft mast / A / Y
const spec={
  hanazuki:  ['花月','Akizuki',134.2,11.6,4.15,3.15,5.2,6.9,2.4, -22.8,-14.9,-7.3,10.5,0,0,19,-42.4,39.2],
  kaya:      ['榧','Matsu',100,9.35,3.30,2.09,4.18,5.72,2.34, -20.94,-13.17,-8.22,-1.28,10.29,0,18.78,-33.3,32.06],
  maki:      ['槙','Matsu',100,9.35,3.30,2.09,4.18,5.72,2.34, -20.94,-13.17,-8.22,-1.28,10.29,0,18.78,-33.3,32.06],
  shiga:     ['志贺','Ukuru',78.77,9.1,3.06,2.43,5.22,6.39,2.34,  -8.97,-2.13,9.4,0,0,0,14.30,-20.6,20.47],
  cd194:     ['第194号海防舰','Tei',69.5,8.6,3.05,2.22,4.65,5.98,2.33, -7.32,-1.78,3.35,0,0,0,13.81,-18.02,17.45],
  yahagi:    ['矢矧','Agano',174.5,15.2,5.63,5.05,5.05,7.48,2.33,   -22.5,-14.3,-3.4,7.6,0,25.9,46.9,-54.3,52.4],
  isokaze:   ['矶风','Kagero',118.5,10.8,3.76,2.52,4.7,6.42,1.66, -27.1,-20.0,-13.2,-5.1,2.4,13.3,22.0,-41.2,36.2],
  hamakaze:  ['滨风','Kagero',118.5,10.8,3.76,2.52,4.7,6.42,1.66, -27.1,-20.0,-13.2,-5.1,2.4,13.3,22.0,-41.2,36.2],
  yukikaze:  ['雪风','Kagero',118.5,10.8,3.76,2.52,4.7,6.42,1.66, -27.1,-20.0,-13.2,-5.1,2.4,13.3,22.0,-41.2,36.2],
  kasumi:    ['霞','Asashio',118.3,10.36,3.69,2.5,4.7,6.3,1.65, -28.4,-22.1,-15.0,-6.1,1.4,10.8,19.7,-41.5,34.1],
  hatsushimo:['初霜','Hatsuharu',109.5,10,3.05,2.61,4.63,5.87,1.58, -24.9,-19.7,-13.1,-4.4,2.5,12.1,21.8,-39,36.1],
  asashimo:  ['朝霜','Yugumo',119.15,10.8,3.75,2.64,4.71,6.45,2.1, -27.8,-20.4,-14.2,-5,2.3,13.3,21.5,-41.5,35.8],
  fuyuzuki:  ['冬月','Akizuki',134.2,11.6,4.15,3.15,5.2,6.9,2.4, -22.8,-14.9,-7.3,10.5,0,0,19,-42.4,39.2],
  suzutsuki: ['凉月','Akizuki',134.2,11.6,4.15,3.15,5.2,6.9,2.4, -22.8,-14.9,-7.3,10.5,0,0,19,-42.4,39.2]
}
const mats=[]
// Material indices remain independent during mesh handoff. Shot-blasted steel,
// linoleum and salt-stained grey are separate from brightwork and antifouling.
const surfaces=[
 ['Escort shell',0,.22,.665,.061],['Non-slip deck',1,.068,.803,.046],
 ['IJN topsides',2,.207,.617,.036],['Blackened gun steel',-1,.505,.402,0],
 ['Bridge panes',-1,.073,.112,0],['Antifouling paint',0,.136,.761,.038],
 ['Manganese bronze',-1,.725,.324,0],['Woven cloth',-1,.013,.934,0],
 ['Weathered teak',1,.033,.79,.022],['Standing rigging',-1,.302,.611,0],
 ['Light grey fittings',2,.281,.509,.036],['Machined deck hardware',-1,.427,.481,0]
]
// One shared atlas set across the entire screen force. All measurements in object space.
function materials(){
 if(mats.length)return mats
 function skin(k){
  if(typeof document==='undefined')return null
  let s=5150+k, random=()=>((s=(Math.imul(s,1664525)+1013904223)>>>0)/4294967296)
  const cv=document.createElement('canvas'), w=cv.width=k===0?2048:1024, h=cv.height=1024, g=cv.getContext('2d')
  function rect(x,y,a,b,c){g.fillStyle=c;g.fillRect(x,y,a,b)}
  rect(0,0,w,h,'#ececec')
  const dx=k===0?512:k===1?128:256,dy=k===0?128:k===1?1024:128
  for(let y=0;y<h;y+=dy)for(let x=((y/dy)%2)*(-dx*.5);x<w;x+=dx) {
   rect(x,y,dx,dy,'rgba(28,35,43,'+random()*.092+')')
   rect(x,y,1.45,dy,'#23344278')
   rect(x+1.5,y,1.3,dy,k===1?'#ffcd75':'#ffffffde')
   rect(x,y,dx,1.2,'#28252380')
   rect(x,y+1.2,dx,1,'#fafafa')
   for(let j=0;j<dx;j+=14){rect(x+j+4,y+3,1.7,1.7,'#3b3a3a96');rect(x+j+4,y+4.7,1.6,1,'#fafafa')}
   if(k===1)for(let j=0;j<dy;j+=18)rect(x+2,y+j,2,1.6,'#171b1eaa')
  }
  for(let i=0;i<440;i++){
   const x=random()*w,y=random()*h,l=10+random()**2*180,a=1+random()*6,
     grd=g.createLinearGradient(x,y,x+(k===1?l:0),y+(k===1?0:l))
   grd.addColorStop(0,'rgba(92,49,29,'+random()*(k===0?.48:.22)+')');grd.addColorStop(1,'#66453800')
   rect(x,y,k===1?l:a,k===1?a:l,grd)
  }
  for(let i=0;i<290;i++){
   const x=w*random(),y=h*random(),r=10+95*random(),grd=g.createRadialGradient(x,y,0,x,y,r)
   grd.addColorStop(0,'rgba(39,32,30,'+random()*.1+')');grd.addColorStop(1,'#372b2400')
   rect(x-r,y-r,r*2,r*2,grd)
  }
  const pic=g.getImageData(0,0,w,h),d=pic.data
  for(let i=0;i<d.length;i+=4){const t=(random()-.5)*23;d[i]+=t;d[i+1]+=t;d[i+2]+=t}
  g.putImageData(pic,0,0)
  const tex=new THREE.CanvasTexture(cv)
  tex.name='Escort-'+['Salt-weathered-plate','Linoleum','Kure-grey'][k]
  tex.wrapT=tex.wrapS=THREE.RepeatWrapping;tex.colorSpace=THREE.SRGBColorSpace;tex.anisotropy=8
  return tex
 }
 const atlas=[skin(0),skin(1),skin(2)]
 for(const [name,k,metalness,roughness,bumpScale] of surfaces){
  const map=atlas[k]||null
  mats.push(new THREE.MeshStandardMaterial({name,vertexColors:true,map,bumpMap:map,bumpScale,metalness,roughness}))
 }
 return mats
}
const pigments=new Map()
function pigment(value){
 if(!pigments.has(value))pigments.set(value,new THREE.Color(value))
 return pigments.get(value)
}
export class EscortBatch{
 constructor(i){this.i=i;this.p=[];this.n=[];this.c=[];this.u=[];this.idx=[]}
 push(point,normal,pig,tint=1){
  const {x,y,z}=point,c=pigment(pig),ny=abs(normal.y)
  this.p.push(x,y,z);this.n.push(normal.x,normal.y,normal.z)
  this.c.push(c.r*tint,c.g*tint,c.b*tint)
  if(this.i===0||this.i===5)this.u.push(z/28.4+.31,y/12+.23)
  else if(this.i===1)this.u.push(z/14,x/14)
  else if(ny>.74)this.u.push(z/8,x/8)
  else this.u.push((abs(normal.x)>abs(normal.z)?z:x)/8,y/8)
 }
 face(a,b,c,d,color,tint=1){
   const idx=this.p.length/3
   const n=new THREE.Vector3().subVectors(b,a).cross(new THREE.Vector3().subVectors(c,a)).normalize()
   if(n.lengthSq()<.01)return
   this.push(a,n,color,tint);this.push(b,n,color,tint);this.push(c,n,color,tint);this.idx.push(idx,idx+1,idx+2)
   if(d){this.push(d,n,color,tint);this.idx.push(idx,idx+2,idx+3)}
 }
 finish(group){
  if(!this.idx.length)return
  const geom=new THREE.BufferGeometry()
  for(const [key,val,n] of [['position',this.p,3],['normal',this.n,3],['color',this.c,3],['uv',this.u,2]])
   geom.setAttribute(key,new THREE.Float32BufferAttribute(val,n))
  geom.setIndex(this.idx);geom.computeBoundingSphere()
  const mesh = new THREE.Mesh(geom,materials()[this.i])
  mesh.castShadow=mesh.receiveShadow=true
  mesh.name=['钢制外板','油毡甲板','上层建筑','炮管与金属附件','舷窗与桥窗','防污漆与水下船体','青铜桨及配件','旗布与防爆帆布','木制附件','信号索具','炮塔及露天兵装','甲板舾装'][this.i]
  group.add(mesh)
 }
}
// Keep the original unscaled construction coordinates and texture projections
// even for moving meshes. Only the vertices emitted during take() are lifted
// from the ship batch and converted to the pivot's local coordinate system.
// This is shared with the submarines. Forward is -Z before Hangar's Z mirror.
export class EscortMotion{
 constructor(root,batches){
   this.root=root;this.b=batches;this.layers=new Map()
   this.serial={};this.nShaft=0
 }
 node(name,x,y,z,parent=this.root,angle=0){
   const n=new THREE.Group()
   n.name=name;n.position.set(x,y,z);n.rotation.y=-angle
   parent.add(n)
   return n
 }
 gun(mm,x,y,z,bearing,up,reach=0,number){
   const no=number??(this.serial[mm]=(this.serial[mm]||0)+1)
   const yaw=this.node('Navy_'+mm+'_'+no,x,y,z,this.root,bearing)
   const elevation=this.node('Elevation',0,up,-reach,yaw)
   const recoil=this.node('Recoil',0,0,0,elevation)
   let tubes=0
   return {yaw,elevation,recoil,
     muzzle:(lateral,length)=>this.node('Muzzle'+(++tubes),lateral,0,-length,recoil)}
 }
 screw(x,y,z){return this.node('NavyScrew'+(++this.nShaft),x,y,z)}
 take(target,fn,style=null){
   const marks=this.b.map(m=>[m.p.length/3,m.idx.length])
   fn()
   target.updateWorldMatrix(true,false)
   const m=target.matrixWorld.clone().invert(),p=V(0,0,0)
   let layers=this.layers.get(target)
   if(!layers){layers=new Map();this.layers.set(target,layers)}
   for(const src of this.b){
     const [v,j]=marks[src.i]
     if(src.idx.length===j)continue
     // Tiny metal fittings share a renderer. Keep all original vertex colours
     // and use separate steel, glazing and blast-bag surfaces on the big guns.
     const mi=typeof style==='function'?style(src.i):style??src.i
     let dst=layers.get(mi)
     if(!dst){dst=new EscortBatch(mi);layers.set(mi,dst)}
     const delta=dst.p.length/3-v
     for(let t=v*3;t<src.p.length;t+=3){
       p.fromArray(src.p,t).applyMatrix4(m);dst.p.push(p.x,p.y,p.z)
       p.fromArray(src.n,t).transformDirection(m);dst.n.push(p.x,p.y,p.z)
       dst.c.push(src.c[t],src.c[t+1],src.c[t+2])
     }
     for(let t=v*2;t<src.u.length;t++)dst.u.push(src.u[t])
     for(let t=j;t<src.idx.length;t++)dst.idx.push(src.idx[t]+delta)
     src.p.length=src.n.length=src.c.length=v*3;src.u.length=v*2;src.idx.length=j
   }
 }
 finish(){
   for(const [node,mats] of this.layers)
     for(const mesh of mats.values())mesh.finish(node)
 }
}
export function escort(id='yahagi'){
 if(!spec[id])throw Error('Unknown IJN escort '+id)
 const [name,cl,L,B,T,deck,fore,prow,rake,bridge,mast,stack,ttA,stack2,ttB,aft,A,Y]=spec[id]
 const ma=cl==='Matsu',uk=cl==='Ukuru',cd=cl==='Tei',pf=uk||cd,aux=ma||pf
 const ag=cl==='Agano',ak=cl==='Akizuki',yu=cl==='Yugumo',ht=cl==='Hatsuharu',as=cl==='Asashio',kg=cl==='Kagero'
 const group=new THREE.Group()
 group.name=name+' / '+id+' · 1945'
 group.userData={id,beam:B,length:L,draught:T,shipClass:cl}
 const batches=surfaces.map((_,i)=>new EscortBatch(i))
 const motion=new EscortMotion(group,batches)
 const [hull,decking,paint,steel,panes,primer,brass,fabric,teak,rigging,ordnance,hardware]=batches
 const half=L/2
 let seed=Array.from(id).reduce((v,c)=>v*17+c.charCodeAt(0),407)>>>0
 const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
 const ring=(x,y,z,w,d,n)=>Array.from({length:n},(_,i)=>V(x+w*cos(TAU*i/n),y,z+d*sin(TAU*i/n)))
 // Plan outlines run from +X to +Z. The roof uses reversed winding.
 function skin(low,high,c,mat=paint,ends=3,top=c){
   const n=low.length
   mat=c===bronze?brass:c===canvas?fabric:c===wood?teak:c===wire?rigging:c===red?primer:mat
   for(let i=0;i<n;i++){
    const j=(i+1)%n;mat.face(low[i],high[i],high[j],low[j],c)
   }
   for(let i=1;i<n-1;i++){
    if(ends&1)mat.face(low[0],low[i],low[i+1],null,c,.81)
    if(ends&2)mat.face(high[0],high[i+1],high[i],null,top)
   }
 }
 function box(x,y,z,w,h,d,c=grey,mat=paint){
  const a=w*.5,b=d*.5
  const layer=yy=>[V(x+a,yy,z+b),V(x-a,yy,z+b),V(x-a,yy,z-b),V(x+a,yy,z-b)]
  skin(layer(y),layer(y+h),c,mat)
 }
 function cyl(x,y,z,w,h,d,c=grey,n=ag?16:10,mat=paint,shrink=1,shift=0){
  skin(ring(x,y,z,w,d,n),ring(x,y+h,z+shift,w*shrink,d*shrink,n),c,mat)
 }
 function rod(a,b,r,c=wire,n=5,rt=r,caps=false,mat=steel){
  if(Array.isArray(a))a=V(...a)
  if(Array.isArray(b))b=V(...b)
  const dir=b.clone().sub(a).normalize(),u=V(0,1,0)
  if(abs(dir.y)>.94)u.set(1,0,0)
  u.cross(dir).normalize()
  const v=u.clone().cross(dir)
  const ring=(p,rad)=>Array.from({length:n},(_,i)=>p.clone().addScaledVector(u,rad*cos(TAU*i/n)).addScaledVector(v,rad*sin(TAU*i/n)))
  skin(ring(a,r),ring(b,rt),c,mat,caps?3:0)
 }
 function cham(x,y,z,w,h,d,c=grey,clip=.19,top=1,offset=0,topColor=c,mat=paint){
  function layer(y,s,z){
   let a=.5*w*s,b=.5*d*s,k=clip*min(w,d)*s
   return [[a,b-k],[a-k,b],[-a+k,b],[-a,b-k],[-a,-b+k],[-a+k,-b],[a-k,-b],[a,-b+k]]
     .map(([i,j])=>V(x+i,y,z+j))
  }
  skin(layer(y,1,z),layer(y+h,top,z+offset),c,mat,3,topColor)
 }
 function rope(a,b,r=.025,sag=0,c=wire){
  if(!sag){rod(a,b,r,c,3,r,false,rigging);return}
  let last=V(...a)
  for(let j=1;j<=4;j++){
   const p=V(...a).lerp(V(...b),j/4);p.y-=sag*j*(4-j)*.25
   rod(last,p,r,c,3,r,false,rigging);last=p
  }
 }
 // Sections taken from class plans, indexed by fraction of LOA from stem.
 const widths=pf?
   [[0,.014],[.029,.246],[.071,.481],[.158,.737],[.292,.913],[.392,.98],[.479,1],[.572,1],[.675,.963],[.791,.854],[.924,.654],[.969,.572],[1,.49]]:
   ma?[[0,.01],[.026,.284],[.08,.472],[.138,.657],[.237,.816],[.354,.946],[.449,1],[.624,.999],[.712,.951],[.839,.867],[.927,.751],[.97,.648],[.993,.397],[1,.063]]:
   ag?
   [[0,.009],[.012,.22],[.026,.39],[.05,.54],[.09,.68],[.14,.79],[.2,.86],[.28,.94],[.39,.997],[.56,1],[.64,.984],[.73,.955],[.8,.884],[.865,.79],[.927,.652],[.972,.491],[.989,.351],[.998,.185],[1,.01]]:
   ak?[[0,.012],[.02,.155],[.06,.35],[.12,.595],[.18,.78],[.28,.927],[.37,.99],[.46,1],[.67,.991],[.8,.908],[.884,.727],[.94,.565],[.981,.436],[.996,.257],[1,.02]]:
   [[0,.016],[.027,.206],[.06,.375],[.11,.584],[.162,.734],[.242,.886],[.335,.961],[.424,1],[.61,1],[.75,.976],[.83,.897],[.906,.77],[.961,.598],[.992,kg?.48:.35],[1,kg?.418:.02]]
 function curve(knots,x){
  let i=1
  while(i<knots.length-1&&x>knots[i][0])i++
  const a=knots[i-1],b=knots[i],before=knots[max(i-2,0)],after=knots[min(i+1,knots.length-1)]
  const span=b[0]-a[0],t=max(0,min(1,(x-a[0])/span))
  const u=(b[1]-before[1])/(b[0]-before[0])*span,v=(after[1]-a[1])/(after[0]-a[0])*span
  return mix(a[1],b[1],t*t*(3-2*t))+t*(1-t)*((1-t)*u-t*v)
 }
 const knuckle=pf?bridge+2.79:ma?-18.03:ag?0:ak?-.126*L:ht?-.157*L:as?-.18*L:-.174*L
 function yDeck(z){
  const t=(z+half)/L
  if(ag)return deck+(prow-deck)*max(0,1-t/.22)**2.25-1.28*max(0,(t-.73)/.27)**1.6
  return mix(fore,deck,max(0,min(1,(z-knuckle)/2.75)))+(prow-fore)*max(0,1-t/(aux?.247:.164))**(aux?1.21:1.85)
 }
 const xDeck=z=>curve(widths,(z+half)/L)*B*.5
 function keel(t){return -T*curve([[0,.66],[.023,.936],[.07,1],[.8,1],[.84,.976],[.875,.70],[.92,.39],[1,.11]],t)}
 const steps=ag?112:66,stations=Array.from({length:steps+1},(_,i)=>i/steps)
 for(const [t] of widths)if(!stations.some(x=>abs(x-t)<.001))stations.push(t)
 if(!ag)for(const z of [knuckle,knuckle+2.75]){
  let t=z/L+.5;if(!stations.some(x=>abs(x-t)<.00001))stations.push(t)
 }
 stations.sort((a,b)=>a-b)
 function section(t,side){
  const z=(t-.5)*L,wd=xDeck(z),y=yDeck(z),bottom=keel(t)
  const flare=1-.38*(max(0,1-t/.22)**1.4)-.054*max(0,(t-.84)/.16)
  const fin=curve([[0,.42],[.1,.74],[.3,1],[.71,1],[.79,.88],[.85,.49],[.91,.23],[1,.12]],t)
  const dz=rake*max(0,1-t/.11)**1.25
  return [[0,y+.085,0],[.78,y+.035,0],[1,y,0],[1,y-.16,.01],[mix(1,flare,.56),y*.58,.35],
   [flare,.15,1],[flare,-.08,1],[flare*.992,bottom*.23,1.01],[flare*.967*mix(1,fin,.25),bottom*.49,1.06],
   [flare*.875*mix(1,fin,.58),bottom*.72,1.18],[.722*fin,bottom*.884,1.4],[.51*fin,bottom*.965,1.61],[0,bottom,1.85]]
   .map(([x,h,k])=>V(side*x*wd,h,z+dz*k))
 }
 const rows=[ag?0x856e65:linoleum,mid,rim,grey,mid,0x383f46,0x563432,red,red,red,0x6c3530,0x63332f]
 for(const side of sides){
   let last=null
   for(const t of stations){
    const here=section(t,side)
    if(last)for(let j=0;j<rows.length;j++){
      const a=here[j],b=last[j],c=last[j+1],d=here[j+1]
      const mat=j<2?decking:j<6?hull:primer
      const base=rows[j],v=1-rand()*.055
      if(side===1)mat.face(b,a,d,c,base,v)
      else mat.face(a,b,c,d,base,v)
    }
    last=here
   }
 }
 for(const t of [0,1]){
  const port=section(t,t?1:-1),stbd=section(t,t?-1:1)
  for(let j=2;j<rows.length;j++)(j<6?hull:primer).face(port[j],stbd[j],stbd[j+1],port[j+1],rows[j])
 }

 // Bilge keels, propeller shafts with A frames, bronze three-bladed screws, rudder.
 for(const side of sides){
  for(let j=0;j<12;j++){
   const blade=(n,t)=>{
    const z=L*(n*.0325-.201)
    return V(side*xDeck(z)*(.827+.075*t*sin(Math.PI*n/12)), -T*(.758+.063*t*sin(Math.PI*n/12)),z)
   }
   const a=blade(j,0),b=blade(j,1),c=blade(j+1,1),d=blade(j+1,0)
   if(j===0){primer.face(a,c,d,null,red);primer.face(d,c,a,null,red)}else if(j===11){primer.face(a,b,d,null,red);primer.face(d,b,a,null,red)}else{primer.face(a,b,c,d,red);primer.face(d,c,b,a,red)}
   rod(b,c,.055,red,4)
  }
  for(let k=0;k<(ag?2:1);k++){
   if(cd&&side<0)continue
   const x=cd?0:side*B*(k?.248:.144),z=half-(ag?(k?21:10.7):cd?5.28:8.4),y=-T*.61
   rod([x*.75,y+.36,z-21],[x,y,z],.132,gun,8,.141,true)
   for(const q of sides)rod([x,y,z-1.68],[x+q*.9,y+T*.49,z-2.2],.149,red,6,.195)
   rod([x,y,z-2.1],[x,y,z+.44],.25,red,9,.19,true)
   motion.take(motion.screw(x,y,z),()=>{
   rod([x,y,z-.27],[x,y,z+.6],.214,bronze,10,.067,true)
   for(let j=0;j<3;j++){
    const a=TAU*j/3+side*.52
    const p=(u,r,dz)=>V(x+cos(a+u)*r,y+sin(a+u)*r,z+dz)
    const l=[p(-.54,.12,0),p(-.18,1.01,.19),p(.04,1.32,.05),p(.39,1.25,-.18),p(.7,.79,-.29),p(.59,.21,.01)]
    for(let i=1;i<l.length-1;i++){
     brass.face(l[0],l[i],l[i+1],null,bronze)
     brass.face(l[0],l[i+1],l[i],null,bronze)
    }
   }
   })
  }
 }
 const rz=half-(ag?5.9:cd?2.44:4.4)
 const rudder=motion.node('NavyRudder',0,-T*.427,rz-(ag?.75:.51))
 motion.take(rudder,()=>cyl(0,-T*.93,rz,.36,T*.97,ag?2.38:1.49,red,10,paint,1.12,.24))
 // The rails follow both the sheer and the edge of the raised forecastle.
 function rail(a,b,h=.94,spacing=2.47){
   const first=V(...a),last=V(...b),n=Math.ceil(first.distanceTo(last)/spacing)
   for(const k of [.45,1])rope([a[0],a[1]+h*k,a[2]],[b[0],b[1]+h*k,b[2]],.026,0,mid)
   for(let i=0;i<n;i++){
     const q=first.clone().lerp(last,i/n)
     rod(q,q.clone().add(V(0,h,0)),.037,plate,4)
   }
 }
 function hole(x,y,z,r,side){
  const q=ag?10:7
  rod([x-side*.05,y,z],[x+side*.07,y,z],r*1.19,plate,q,r*1.14,true)
  rod([x+side*.07,y,z],[x+side*.084,y,z],r,glass,q,r*.92,true,panes)
 }
 for(const side of sides){
  let last=null
  for(let i=0,n=ag?40:29;i<=n;i++){
   let z=(L-1)*(i/n-.5)
   let p=[side*(xDeck(z)-.135),yDeck(z),z]
   if(last)rail(last,p,.92,2.5)
   last=p
  }
  for(let z=-half+8;z<half-4;z+=ag?2.19:2.48){
   if(!ag&&z>knuckle-2&&z<Y+1)continue
   const t=z/L+.5,y=yDeck(z)
   const x=side*xDeck(z)*(1-(.38*max(0,1-t/.22)**1.4+.054*max(0,(t-.84)/.16))*.56*.8/y/.42)
   hole(x,y-.78,z,ag?.157:.124,side)
   if(ag&&t<.23)hole(x*.985,y-2.04,z,.145,side)
  }
  const end=half-.5,from=-half+.5
  for(const z of [from,end]){
   const x=side*(xDeck(z)-.135)
   rod([x,yDeck(z),z],[x,yDeck(z)+.92,z],.037,rim,4)
   for(const h of [.45,.92])rope([x,yDeck(z)+h,z],[0,yDeck(z)+h,z],.029,0,mid)
  }
  // Mooring stations and shuttered cable-reel stands, with contrasting coir.
  function reel(x,z,y,scale){
   const h=.487*scale
   for(let s of sides){
    const dx=x+.418*scale*s
    box(dx,y,z,.114*scale,h,.651*scale,mid,hardware)
    rod([dx-.048,y+h,z],[dx+.048,y+h,z],h,grey,ag?11:7,h,true,hardware)
   }
   rod([x-scale*.37,y+h,z],[x+scale*.37,y+h,z],.363*scale,wood,ag?10:7,.379*scale,true,teak)
   for(let i=-1;i<=1;i++){
    const dx=x+i*scale*.194
    rod([dx-.022,y+h,z],[dx+.022,y+h,z],.385*scale,canvas,ag?10:7,.385*scale)
   }
  }
  for(const z of ag?[-60.09,-32.01,-11.79,36.91,55.31,70.11]:aux?[half-13.729]:[half-16.59]){
   const x=side*(xDeck(z)-2.49)
   reel(x,z,yDeck(z)+.057,ag?1.04:.831)
  }
  // Recessed deck lockers and vents flanking the chain run.
  function fairlead(z,sx,span){
   const x=side*sx,y=yDeck(z)
   box(x,y+.048,z,.481,.145,span,dark,hardware)
   for(const k of sides)rod([x,y+.18,z+k*span*.397],[x,y+.492,z+k*span*.322],.115,mid,6,.083,true,hardware)
   rod([x,y+.482,z-span*.334],[x,y+.482,z+span*.334],.083,plate,5,.083,true,hardware)
  }
  for(const t of [.085,.782,.944])fairlead((t-.5)*L,xDeck((t-.5)*L)-.413,1.109)
  // Side anchors and the bower-chain runs.
  const hawse=-half+(ag?6.8:5.3),hx=xDeck(hawse)*.85*side,hy=yDeck(hawse)-1.02
  hole(hx,hy,hawse,.359,side)
  rod([hx,hy,hawse],[hx+side*.38,hy-.86,hawse-.29],.118,gun,7,.17,true)
  for(const k of sides){
   rod([hx+side*.38,hy-.86,hawse-.29],[hx+side*.47,hy-.68,hawse-.29+k*.67],.125,gun,6,.165,true)
   rod([hx+side*.47,hy-.68,hawse-.29+k*.67],[hx+side*.34,hy-.28,hawse-.29+k*.82],.22,gun,5,.04,true)
  }
  const cap=-half+(ag?19:aux?10.29:12.8)
  const cy=yDeck(cap)+.101
  cyl(side*.9,cy,cap,.723,.267,.739,mid,12,hardware)
  cyl(side*.9,cy+.231,cap,.553,.533,.553,dark,12,hardware)
  cyl(side*.9,cy+.765,cap,.658,.151,.654,plate,12,hardware)
  cyl(side*.9,cy+.923,cap,.395,.07,.382,grey,12,hardware)
  for(let j=0;j<6;j++){
   const t=j*TAU/6
   cyl(side*.9+.471*cos(t),cy+.917,cap+.471*sin(t),.048,.052,.048,gun,5,hardware)
  }
  const cz=cap+1.817,chi=yDeck(cz)+.062
  box(side*.913,chi,cz,.797,.221,1.491,mid,hardware)
  box(side*.913,chi+.217,cz,.843,.107,1.52,plate,hardware)
  for(let j=-1;j<=1;j++)box(side*.913,chi+.325,cz+j*.49,.676,.046,.058,dark,hardware)

  for(let j=0;j<14;j++){
    const from=mix(hawse,cap,j/14),to=mix(hawse,cap,(j+1)/14)
    rod([side*1.09,yDeck(from)+.123,from],[side*1.09,yDeck(to)+.123,to],j%2?.10:.148,shadow,5)
    if(ag)for(let k=0;k<2;k++){
      const f=mix(from,to,k*.5),t=mix(from,to,(k+1)*.5)
      rod([side*1.09,yDeck(f)+.111,f],[side*1.09,yDeck(t)+.111,t],k?.143:.113,gun,6,k?.143:.113,true,hardware)
    }
  }
  for(const t of [.045,.112,.202,.718,.866,.937,.964]){
   let z=(t-.5)*L,x=side*(xDeck(z)-.53),y=yDeck(z)+.022
   box(x,y,z,.63,.12,1.54,dark)
   for(const j of sides){
    cyl(x,y+.12,z+j*.405,.148,.39,.148,dark,6,steel)
    cyl(x,y+.51,z+j*.405,.20,.06,.2,mid,6,steel)
   }
  }
  // Depth-charge bins and throwing racks at the quarters.
  const wz=half-(ag?10.4:6.75),wx=side*(ag?2.25:1.49),wy=yDeck(wz)+.07
  box(wx,wy,wz,.91,.17,4.13,mid)
  for(let j=0;j<7;j++)rod([wx-.34,wy+.43,wz+1.75-j*.56],[wx+.34,wy+.43,wz+1.75-j*.56],.26,gun,7,.26,true)
  for(const q of sides)box(wx+q*.39,wy+.36,wz,.072,.085,4.13,rim)
  for(let j=0;j<2;j++){
   const z=half-(ag?17:10)-2.02*j,x=side*(xDeck(z)-.7),y=yDeck(z)+.04
   cyl(x,y,z,.26,.72,.26,dark,6,steel)
   rod([x,y+.76,z],[x+.49*side,y+1.05,z],.224,gun,8,.238,true)
  }
  // Draft numerals reduced to the alternating long/short marks visible at range.
  for(const t of [.108,.831]){
   let z=(t-.5)*L, x=side*xDeck(z)*(1-.38*max(0,1-t/.22)**1.4)
   for(let j=0;j<14;j++){
    const y=j*.146-.62
    box(x+side*.018+side*max(y-.1,0)*.037,y,z,.062,.047,j%2?.16:.32,white,steel)
   }
  }
 }
 // Armoured twin mounts, stepped blast shields, sighting ports and canvas blast bags.
 function turret(z,y,front=true,sz=1){
   const dir=front?-1:1,w=(ag?5.4:ak?4.97:4.5)*sz,d=(ag?7.36:ak?6.52:5.8)*sz,h=(ag?2.9:ak?3:2.43)*sz,
     tube=(ag?8.23:ak?6.45:6.17)*sz,r=(ag?.18:ak?.117:.141)*sz
   cyl(0,y,z,w*.44,.44,w*.44,dark,ag?24:14)
   cyl(0,y+.35,z,w*.493,.16,w*.493,plate,ag?24:14)
   const number=z===A?1:z===Y?(ak?4:ag||yu?3:2):front?2:ak?3:2
   const ey=y+.48+.54*h,pivot=.482*d,reach=tube+.372*d-pivot
   const mount=motion.gun(ag?152:ak?100:127,0,y+.48,z,front?0:Math.PI,ey-y-.48,pivot,number)
   motion.take(mount.yaw,()=>{
   const cut=ak?.266:.153
   cham(0,y+.48,z,w,h*.69,d,mid,cut,.991,0,mid,ordnance)
   cham(0,y+.48+h*.69,z,w*.998,h*.31,d,grey,cut,ak?.65:.819,-dir*d*.08,plate,ordnance)
   cham(0,y+.56,z,w*1.003,.093,d*1.004,rim,cut)
   const roof=y+.48+h
   const hz=z-dir*d*.208
   // Blast roof hatch and its raised hinges.
   box(0,roof,hz,w*.335,.088,d*.189,dark,hardware)
   box(0,roof+.089,hz,w*.309,.083,d*.172,plate,hardware)
   for(const s of sides){
    const x=s*w*.234,z1=z-dir*d*.382,z2=z+dir*d*.091
    rod([x,roof+.152,z1],[x,roof+.152,z2],.024,plate,4)
    for(const p of [z1,z2])rod([x,roof,p],[x,roof+.153,p],.032,mid,4)
    rod([s*.239,roof+.17,hz-.32*d*.19],[s*.239,roof+.17,hz+.32*d*.19],.042,gun,5)
    for(const t of [-.17,0,.17])rod([s*w*.5,y+.59,z+t*d],[s*w*.5,y+.455+h*.665,z+t*d],.039,plate,4)
    for(let i=0;i<4;i++)box(s*w*.258,y+.64+h*.118*i,z-dir*d*.495,w*.117,.072,.068,gun,hardware)
   }
   for(const side of sides){
     const x=side*w*(ag?.196:.184)
     box(x,ey-.59*sz,z+dir*d*.49,.91*sz,1.28*sz,.21*sz,shadow,steel)
     for(let i=-1;i<=1;i++){
      box(side*w*.5,y+.61+h*.34,z+i*d*.19,.056,.483*sz,.57*sz,dark,steel)
      box(side*(w*.5+.031),y+.67+h*.34,z+i*d*.19,.038,.349*sz,.428*sz,ag?grey:mid,steel)
     }
     box(side*w*.257,y+.47+h,z-dir*.56,.49*sz,.21*sz,.9*sz,grey)
     box(side*w*.257,y+.50+h,z-dir*.56+dir*.456*sz,.37*sz,.08*sz,.04*sz,glass,panes)
     if(ag||ak||kg)for(let j=0;j<4;j++)box(side*w*.499,y+.59+h*.14*j,z,.046,.043,d*.524,rim,steel)
   }
   },i=>i===4?4:i===3||i===11?3:10)
   for(const side of sides){
     const localX=side*w*(ag?.196:.184),x=-dir*localX
     const bore=u=>[x,ey,z+dir*(pivot+u)]
     const end=reach+.13*sz
     motion.take(mount.elevation,()=>{
       rod(bore(-.23*sz),bore(.31*sz),.512*sz,canvas,12,.403*sz,true)
       rod(bore(.29*sz),bore(.72*sz),.42*sz,canvas,12,.26*sz,true)
       rod(bore(.33*sz),bore(.39*sz),.414*sz,0x8b8376,12,.398*sz,false,fabric)
     },7)
     motion.take(mount.recoil,()=>{
       rod(bore(.11*sz),bore(reach),r*1.41,gun,ag?12:8,r*.79,true)
       rod(bore(reach*.314),bore(reach*.36),r*1.32,mid,ag?12:8,r*1.28,true)
       rod(bore(reach*.16),bore(reach*.192),r*1.42,mid,ag?12:8,r*1.41,true)
       rod(bore(reach-.31*sz),bore(end-.038*sz),r*.94,gun,10,r*.98,true)
       rod(bore(end-.041*sz),bore(end),r*.68,tar,10,r*.68,true)
     },3)
     mount.muzzle(localX,end)
   }
 }
 function aa(x,y,z,direction,qty=3){
  const dx=sin(direction),dz=-cos(direction)
  const at=(u,v,h)=>[x+u*dx+v*dz,y+h,z+u*dz-v*dx]
  cyl(x,y,z,.59,.13,.59,mid,8)
  cyl(x,y+.12,z,.263,.703,.263,dark,7,steel)
  const mount=motion.gun(25,x,y+.688,z,direction,.345,.19)
  motion.take(mount.yaw,()=>{
  box(x,y+.688,z,.763,.43,.73,gun,steel)
  // Open shoulder rests and magazines; twin/triple mounts share the same yoke.
  if(qty>1||ag){
   const pad=at(-.379,0,.63)
   box(pad[0],y+.419,pad[2],.457,.249,.461,mid,hardware)
   for(const side of sides){
    const f=at(.168,side*(qty*.12+.074),.965)
    cyl(f[0],y+.48,f[2],.091,.565,.09,mid,6,hardware)
    rod(at(-.159,side*(qty*.12+.103),.912),at(.209,side*(qty*.12+.103),1.033),.061,grey,6)
   }
   if(qty>1){
    const a=at(-.347,0,1.339),b=at(.252,0,1.524)
    rod(at(-.341,0,.667),a,.038,gun,4)
    rod(a,b,.041,dark,4)
    rod(at(.252,-.145,1.527),at(.252,.145,1.527),.036,gun,4)
   }
  }
  if(qty>1)for(const side of sides){
   rod(at(-.4,side*.64,.51),at(.445,side*.64,.74),.072,mid,4)
   rod(at(-.524,side*.64,.48),at(-.24,side*.64,.48),.167,wood,5,.167,true)
  }
  },11)
  motion.take(mount.recoil,()=>{
   for(let j=0;j<qty;j++){
    const v=((qty-1)/2-j)*.24
    rod(at(-.44,v,1.033),at(.355,v,1.033),.132,shadow,5,.116,true)
    rod(at(.22,v,1.033),at(2.04,v,1.033),.065,gun,6,.043,true)
    rod(at(1.933,v,1.033),at(2.04,v,1.033),.051,shadow,6,.054,true)
    const p=at(-.21,v,1.1)
    box(p[0],p[1]-.13,p[2],.154,.47,.18,dark,steel)
    mount.muzzle(-v,1.85)
   }
  },3)
 }
 function aaTub(x,y,z,b,dir,qty=3){
  cyl(x,y,z,b*.8,.14,b*.8,dark,12)
  cyl(x,y+.14,z,b,.132,b,grey,14)
  aa(x,y+.27,z,dir,qty,.47+.41*rand())
  const ux=x-.671*b*sin(dir),uz=z+.671*b*cos(dir)
  box(ux,y+.287,uz,.629,.41,.531,mid,hardware)
  box(ux,y+.702,uz,.652,.071,.572,plate,hardware)
  box(ux,y+.512,uz+.267,.122,.134,.034,dark,hardware)
  for(let i=0;i<10;i++){
   const a=dir+TAU*(i-5)/14,q=a+TAU/14
   const p=(t,h)=>[x+sin(t)*b*.96,y+h,z-cos(t)*b*.96]
   rod(p(a,.79),p(q,.79),.038,mid,4)
   if(i%2===0)rod(p(a,.27),p(a,.82),.046,mid,4)
  }
 }
 // Protected trainable tubes, hoods, rotating drum and reload lockers.
 function torpedoes(z,qty,dir){
  const w=qty*.8,y=deck+.13
  cyl(0,y,z,w*.489,.47,w*.489,dark,12)
  for(let i=0;i<qty;i++){
   let x=(i-(qty-1)/2)*.796
   rod([x,y+.89,z-4.48],[x,y+.89,z+4.48],.361,mid,9,.361,true,paint)
   rod([x,y+.89,z+dir*4.27],[x,y+.89,z+dir*4.54],.378,plate,9,.378,true)
   rod([x,y+.89,z+dir*4.54],[x,y+.89,z+dir*4.57],.322,shadow,9,.32,true)
  }
  cham(0,y+.46,z-dir*.45,w+.33,1.24,5.61,grey,.115,.99,.02)
  cham(0,y+1.7,z-dir*.43,w+.35,.59,5.56,mid,.108,.82,-dir*.56,plate)
  for(const side of sides){
   for(const i of [-1,0,1])box(side*(w*.5+.17),y+.95,z+i*1.23-.44*dir,.069,.43,.62,dark,steel)
   for(let i=-1;i<=1;i++)box(side*.67,y+2.24,z-dir+.93*i,.81,.11,.64,rim)
  }
 }
 function locker(x,y,z,w,d){
  cham(x,y,z,w,1.08,d,mid,.1,.96)
  for(let i=-1;i<2;i++)box(x,y+1.08,z+i*d*.3,w*.94,.087,.14,rim)
  for(let j=0;j<3;j++)box(x+w*.49,y+.15+j*.26,z,.098,.056,d*.86,dark,steel)
 }

 // Unarmoured bridge with flared compass platform, rangefinder, signal deck and binoculars.
 function light(x,y,z,r,dz=-1){
  cyl(x,y,z,r*.56,.63,r*.56,mid,8)
  rod([x,y+.75,z-r*dz],[x,y+.75,z+r*.49*dz],r,mid,11,r*1.11,true,paint)
  rod([x,y+.75,z+r*.49*dz],[x,y+.75,z+r*.57*dz],r*.85,0xc4bf9e,11,r*.85,true,panes)
 }
 const bh=ma?4.066:cd?4.127:uk?4.542:ag?11.3:ak?5.85:ht?4.62:5.29,by=fore+.07, top=by+bh,
  bw=aux?4.53:ag?7.5:ak?5.8:yu?5.38:ht?4.65:4.92,bd=ag?9.69:ak?6.81:5.87,bc=aux?.12:id==='suzutsuki'?.084:ag?.263:.216
 const wing=aux?6.74:ag?11.06:ak?8.81:7.61
 motion.node('NavyBridge',0,top+2.35,bridge-bd*.37)
 cham(0,by,bridge,bw+.38,bh*.69,bd+.34,mid,bc,yu?.813:.937,.18)
 cham(0,by+bh*.66,bridge+.17,bw*.938,bh*.232,bd*.952,grey,bc,1.035,-.16)
 cham(0,top-1.49,bridge+.33,bw+.45,.18,bd+.07,plate,bc)
 cham(0,top-1.31,bridge,bw+.23,1.14,bd+.11,mid,bc,1.047,-.09)
 cham(0,top-.19,bridge-.11,bw+.76,.174,bd+.74,rim,bc)
 cham(0,top-.021,bridge-.11,bw+.679,.76,bd+.656,grey,bc,.997,0,dark)
 box(0,top-1.69,bridge+bd*.27,wing,.17,bd*.52,mid)
 box(0,top-1.52,bridge+bd*.27,wing,.79,bd*.52,plate)
 box(0,top-.725,bridge+bd*.27,wing-.29,.067,bd*.5,dark)
 let nw=id==='suzutsuki'?9:ag?8:7
 let front=bw*(1-2*bc)+.26
 for(let j=0;j<nw;j++){
   const x=(j-(nw-1)*.5)*front/nw
   box(x,top-1.21,bridge-bd*.5-.175,front/nw*.842,.856,.09,glass,panes)
   box(x,top-.36,bridge-bd*.5-.2,front/nw*.916,.056,.21,rim,steel)
 }
 function binoculars(x,y,z,s=.99){
   cyl(x,y,z,.116*s,.734*s,.116*s,mid,6,hardware)
   rod([x-.211*s,y+.726*s,z],[x+.211*s,y+.726*s,z],.072*s,gun,5)
   for(const side of sides){
    const p=x+side*.139*s
    rod([p,y+.75*s,z+.248*s],[p,y+.798*s,z-.268*s],.09*s,dark,6,.116*s,true,hardware)
    rod([p,y+.798*s,z-.268*s],[p,y+.799*s,z-.296*s],.083*s,glass,6,.083*s,true,panes)
   }
 }
 // Binnacles, signal repeaters, lockers and supports for the upper lookout deck.
 for(let side of sides){
  binoculars(side*bw*.313,top+.739,bridge-bd*.247)
  if(ag||ak)binoculars(side*bw*.339,top+.739,bridge-bd*.024)
  const b=side*(bw*.33)
  box(b,top+.723,bridge+.296*bd,.817,.476,1.062,mid,hardware)
  box(b,top+1.2,bridge+.296*bd,.89,.067,1.089,rim,hardware)
  rail([b,top+.74,bridge+.445*bd],[b*.49,top+.74,bridge+.445*bd],.811,1.1)
  const lc=side===1?0x37957a:0xa43d38
  cyl(side*(wing*.493),top-.727,bridge+bd*.173,.118,.259,.118,lc,7,panes)
  const x=side*(bw*.5+.2),z=bridge-bd*.5-.176
  for(let i=0;i<4;i++)box(x,top-1.16,bridge-bd*.146+i*bd*.096,.107,.812,bd*.081,glass,panes)
  for(let i=0;i<3;i++){
   const u=V(side*front*.5,top-1.195,z),v=V(x,top-1.195,z+bw*bc),p=u.clone().lerp(v,(i+.07)/3),q=u.clone().lerp(v,(i+.95)/3)
   let a=p.clone(),b=q.clone();a.y+=.818;b.y+=.818
   if(side===1)panes.face(p,a,b,q,glass);else panes.face(q,b,a,p,glass)
  }
  const sx=side*(wing*.5-.63)
  rod([side*bw*.43,top-3.15,bridge+1],[sx,top-1.67,bridge+.86],.097,mid,5)
  light(sx,top-.655,bridge+1.32,.309,-1)
  for(let i=-1;i<=1;i++)hole(side*(bw*.5+.09),by+1.55,bridge+i*bd*.19,.141,side)
  // Narrow exterior access ladder, ventilation cowls and signal halyards.
  const lx=side*(bw*.5+.29)
  for(const s of sides)rod([lx,by+.221,bridge+s*.302],[side*(bw*.5),by+.221,bridge+s*.302],.048,mid,5)
  for(const k of sides)rod([lx,by,bridge+k*.3],[lx,top-1.47,bridge+k*.3],.052,plate,4)
  for(let j=.3;j<bh-1.5;j+=.371)rod([lx,by+j,bridge-.29],[lx,by+j,bridge+.29],.039,mid,4)
  for(let j=0;j<2;j++){
    const x=side*(bw*.43+j*.72),z=bridge+bd*.416
    cyl(x,by,z,.265,1.61,.265,mid,7)
    cyl(x,by+1.61,z,.363,.17,.363,rim,7)
  }
 }
 const centre=by+bh*.357,fz=bridge-bd*.5-.183
 for(let i=-1;i<=1;i++)holeWindow(i)
 function holeWindow(i){
  const x=i*bw*.136
  rod([x,centre,fz+.46],[x,centre,fz-.034],.205,mid,9,.191,true)
  rod([x,centre,fz-.038],[x,centre,fz-.059],.137,glass,9,.136,true,panes)
 }
 const directorY=top+.72
 if(!aux){
 cyl(0,directorY,bridge+.174*bd,ag?2.04:1.46,ag?2.23:1.32,ag?2.07:1.48,mid,13)
 const dy=directorY+(ag?2.19:1.27),dz=bridge+.174*bd
 cham(0,dy,dz,ag?3.39:2.65,1.23,ag?3.45:2.69,grey,.16,.9,.17)
 rod([-bw*.49,dy+.47,dz],[bw*.49,dy+.47,dz],.214,dark,7,.214,true)
 for(const side of sides){
  box(side*(bw*.49-.19),dy+.13,dz,.63,.78,.77,plate)
  box(side*(bw*.49-.19),dy+.31,dz-.399,.49,.43,.049,glass,panes)
 }
 }else{
  cyl(0,directorY,bridge,1.05,.71,1.098,grey,11)
  rod([-1.593,directorY+.751,bridge],[1.593,directorY+.751,bridge],.195,gun,7,.195,true)
  for(let s of sides)box(s*1.362,directorY+.575,bridge,.398,.543,.53,grey,hardware)
 }
 if(ag){
  cham(0,top-5.76,bridge+1.8,10.9,.219,5.1,plate,.161)
  for(const side of sides){
   const x=side*4.769
   binoculars(x,top-5.542,bridge+2.711,1.16)
   box(x,top-5.542,bridge+.554,.596,.82,.749,plate)
   rail([side*5.4,top-5.55,bridge+.23],[side*5.4,top-5.55,bridge+3.55],.89,1.3)
   cham(side*4.53,by,bridge+2.6,1.71,4.57,4,mid,.109)
   rod([side*3.69,by+2.81,bridge+1.45],[side*5.2,top-5.68,bridge+.81],.124,mid,5)
   for(let j=0;j<5;j++)hole(side*3.751,top-4.31,bridge-2.33+j*1.26,.171,side)
   box(side*4.089,by+.08,bridge-2.31,.081,1.75,.873,plate)
   box(side*4.138,by+.61,bridge-2.31,.03,.34,.47,shadow,steel)
  }
 }
 function funnel(z,y,sx,sz,h,rake){
  const n=ag?24:14
  cham(0,y,z,sx*2.47,1.28,sz*2.67,mid,.18,.94)
  cyl(0,y+.953,z,sx*1.24,.87,sz*1.22,grey,n,paint,.84,rake*.068)
  const pitch=ag?.097:ak?.187:ht?.124:.16
  const annulus=(height,fraction,radius,lean=pitch)=>ring(0,y+height,z+rake*fraction,sx*radius,sz*radius,n)
     .map(p=>{p.y+=lean*(p.z-z-rake*fraction);return p})
  skin(annulus(1.82,.068,1,0),annulus(h-.18,1,.931),grey,paint)
  for(let i=1;i<=3;i++){
   let t=.22+i*.177
   skin(annulus(t*h,t,.999-t*.074,0),annulus(t*h+.091,t,1.011-t*.073,0),dark,steel,0)
  }
  skin(annulus(h-.957,.904,.956),annulus(h-.086,1,.965),shadow,steel,0)
  skin(annulus(h-.096,1,.979),annulus(h+.043,1,.979),dark,steel)
  skin(annulus(h+.044,1,.897),annulus(h+.055,1,.897),tar,steel)
  for(let i=-3;i<=3;i++){
   const z0=z+rake,d=Math.sqrt(1-(i/4)**2)*sz*.922,x=sx*i*.235
   rod([x,y+h+.057-pitch*d,z0-d],[x,y+h+.057+pitch*d,z0+d],.038,gun,5)
  }
  for(let i=-3;i<=3;i++){
   const z0=z+rake,d=Math.sqrt(1-(i/4)**2)*sx*.92,q=sz*i*.235
   rod([-d,y+h+.069+pitch*q,z0+q],[d,y+h+.069+pitch*q,z0+q],.032,dark,4)
  }
  for(const s of sides){
   const x=s*sx*.93
   for(let i=0;i<3;i++){
    const t=.27+i*.238
    rod([x*.838,y+h*t,z+t*rake],[x*1.2,y+h*t,z+t*rake],.054,plate,4)
   }
   const q=z+rake+sz*.709
   rod([s*sx*.612,y+h-.375,q],[s*sx*.953,y+h-.324,q],.054,plate,4)
  }
  for(const side of sides){
   for(let i=-1;i<=(ag?1:0);i++){
    const x=side*sx*(1.031-i*i*.109)
    rod([x,y+1.08,z+i*.39*sz],[x*.93,y+h-.69,z+rake+i*.368*sz],.084,plate,6,.091,true)
   }
   const x=side*sx*.731
   rod([x,y+1.05,z+sz*.844],[x*.99,y+h-.541,z+rake+sz*.771],.126,dark,6,.139,true)
  }
 }
 if(ma){
  funnel(stack-.49,deck+.06,1.046,1.151,7.24,.757)
  funnel(stack2-.518,deck+.06,1.107,1.233,6.396,.639)
 }else if(pf)funnel(stack-.28,deck+.031,1.234,1.041,uk?6.598:6.175,.116)
 else if(ag)funnel(stack-1.11,deck+.05,3.07,3.58,13.05,1.61)
 else if(ak)funnel(stack-.831,deck+.07,2.25,2.76,9.34,1.398)
 else{
  funnel(stack-.775,deck+.07,ht?1.57:1.674,ht?1.73:2.35,ht?8.57:9.76,1.345)
  funnel(stack2-.44,deck+.07,ht?1.17:1.47,ht?1.43:1.65,ht?7.81:8.43,.958)
 }
 // Signal tripod, Type 22 paired horns, Type 13 array, mainmast and stays.
 const fh=ma?19.05:pf?17.437:ag?27.2:ak?21.16:ht?21.86:23.25,rh=ma?12.65:pf?10.436:ag?30.34:ak?14.8:ht?14.56:15.61
 function mastwork(z,y,h,forward){
   const tilt=ag?(forward?-1.04:-.54):forward?(ak?-2.0:-.78):-.81
   const dz=(t)=>z+tilt*t
   const ry=(t)=>mix(y,h,t)
   const wd=ag?4.56:3.51
   const baseY=deck-.04
   rod([0,baseY,z],[0,h,dz(1)],.274,mid,8,.062,true)
   cyl(0,baseY,z,.538,max(.53,y-baseY+.15),.546,mid,10)
   for(const side of sides){
    rod([side*(ag?1.841:1.49),baseY,z+1.77],[0,ry(.81),dz(.81)],.155,grey,6,.074)
    for(let i=1;i<=5;i++){
     const t=i*.126
     rod([0,ry(t),dz(t)],[side*(ag?1.841:1.49)*(1-t/.81),ry(t),dz(t)+1.77*(1-t/.81)],.066,dark,5)
    }
    for(const frac of [.661,.851]){
     const w=frac<.7?wd:wd*.51
     rod([0,ry(frac),dz(frac)],[w*side,ry(frac)+.23,dz(frac)],.093,mid,6,.049)
     rope([side*w,ry(frac)+.23,dz(frac)],[0,ry(frac+.116),dz(frac+.116)],.029)
    }
    if(forward){
     const b=[side*(wing*.483),top-.73,bridge+bd*.435]
     for(let i=0;i<3;i++)rope([side*(wd-i*.564),ry(.661)+.19,dz(.661)],b,.019)
     for(const i of [0,1]){
       const x=side*.72
       rod([x,ry(.612)-i*.718,dz(.612)+.29],[x,ry(.612)-i*.718,dz(.612)-.75],.168,mid,9,.41,true)
       rod([x,ry(.612)-i*.718,dz(.612)-.751],[x,ry(.612)-i*.718,dz(.612)-.787],.351,shadow,8,.349,true)
       rod([x,ry(.612)-i*.718,dz(.612)+.11],[x,ry(.491),dz(.491)+.1],.147,mid,6)
     }
    }
   }
   cyl(0,ry(.51),dz(.51),1.25,.174,1.09,grey,8)
   if(!forward){
    rod([0,ry(.51),dz(.51)],[.842,ry(.51),dz(.51)],.099,plate,4)
    rod([.842,ry(.51),dz(.51)],[.842,ry(.822),dz(.51)],.067,dark,4)
    for(let i=0;i<8;i++){
     let y=ry(.53+.038*i)
     rod([.842,y,dz(.51)-.64],[.842,y,dz(.51)+.64],.038,wire,4)
    }
   }
   if(forward&&(ag||ak)){
    let y=ry(.78),z=dz(.78)-.27
    box(0,y-.15,z,3.7,.16,.56,dark)
    for(let i=0;i<=10;i++)rod([-1.76+i*.352,y,z],[-1.76+i*.352,y+1.45,z],.041,mid,4)
    for(let i=0;i<=4;i++)rod([-1.76,y+i*.36,z],[1.76,y+i*.36,z],.041,dark,4)
   }
   cyl(0,h-.09,dz(1),.117,.17,.115,bronze,8)
   return [0,h,dz(1)]
 }
 const ftip=mastwork(mast,aux?deck:fore,fh,true),rtip=mastwork(aft,deck+1.1,rh,false)
 const frontPost=-half+1.33,rearPost=half-1.3
 rod([0,yDeck(frontPost),frontPost],[0,prow+3.75,frontPost],.089,grey,6,.047)
 rod([0,yDeck(rearPost),rearPost],[0,yDeck(rearPost)+4.8,rearPost],.093,grey,6,.058)
 rod([0,top+.49,bridge-1.42],[0,top+1.74,bridge-1.42],.052,mid,4)
 // Forward halyards return to opposite bridge wings, outside the open
 // compass platform's line of sight and the raised forward gunhouse.
 for(const s of sides)rope([0,prow+3.66,frontPost],[s*wing*.453,top-.74,bridge+.42],.011,.41)
 rope([0,yDeck(rearPost)+4.71,rearPost],rtip,.027,.77)
 rope(ftip,rtip,.027,.96)
 for(const s of sides)rope([s*1.62,fh-(fh-(aux?deck:fore))*.149+.19,mix(mast,ftip[2],.851)],[s*1.62,rh-(rh-deck-1.1)*.149+.19,mix(aft,rtip[2],.851)],.027,.62)

 function boat(x,y,z,w,d){
  const n=ag?20:12
  function boatRing(yy,k){
   return ring(x,yy,z,w*k,d*k,n).map(q=>{
    const v=(q.z-z)/(d*k);q.x=x+(q.x-x)*(1+.26*v)
    q.y+=.38*max(0,-v)**2+.17*max(0,v)
    return q
   })
  }
  skin(boatRing(y,.59),boatRing(y+.63,.946),red,paint)
  skin(boatRing(y+.63,.946),boatRing(y+1,1),plate,paint)
  skin(boatRing(y+.998,1),boatRing(y+1.092,1),wood,paint,3,0x493e36)
  for(let j=-2;j<=2;j++)box(x,y+1.24,z+j*d*.24,w*1.62+j*w*.091,.12,.33,canvas)
  cham(x,y+1.24,z-.325*d,1.24,.684,1.649,plate,.14)
  box(x,y+1.51,z-.325*d-.827,.88,.31,.045,glass,panes)
  for(const s of sides){
   const h=z+s*d*.537
   box(x,y-.27,h,w*1.5,.37,.42,mid)
   rod([x*.72,y-.644,h],[x*.73,y+2.04,h],.083,mid,5)
   rod([x*.73,y+2.04,h],[x,y+2.91,h],.106,mid,5,.065)
   rope([x,y+2.91,h],[x,y+1.14,h],.031)
  }
 }
 function base(z1,z2,w,y,h){
   cham(0,y,z1+(z2-z1)*.5,w,h,z2-z1,mid,.128)
   cham(0,y+h,z1+(z2-z1)*.5,w+.37,.154,z2-z1+.33,rim,.123,1,0,grey)
   for(let s of sides){
    const n=Math.floor((z2-z1)/2.19)
    for(let i=0;i<n;i++){
     const z=mix(z1,z2,(i+.59)/n)
     if(i%3===0) {
      box(s*.5*w,y+.05,z,.149,1.77,.86,grey)
      box(s*(.5*w+.08),y+.32,z-.14,.05,.2,.41,dark,steel)
     }else hole(s*w*.5,y+1.31,z,.102,s)
    }
   }
 }
 function cradle(z1,z2,w,y,h){
  cham(0,y+h,z1+(z2-z1)*.5,w,.208,z2-z1,mid,.171,1,0,grey)
  for(const s of sides)for(const t of [.18,.82]){
   const x=s*w*.362,z=mix(z1,z2,t)
   rod([x,y,z],[x,y+h,z],.139,mid,6)
   rod([x,y+h*.638,z],[s*w*.495,y+h,z],.1,grey,5)
  }
 }
 if(!aux){
 turret(A,fore+.145,true)
 turret(Y,yDeck(Y)+.172,false)
 torpedoes(ttA,ht?3:4,ak?1:-1)
 if(!ak)torpedoes(ttB,ht?3:4,1)
 if(ag){
  // 1945 Yahagi: three twin 15 cm mounts, two twin 8 cm, eight 25 mm triples.
  base(-49.22,-26.16,5.94,fore+.04,2.81)
  turret(-44.6,fore+3.02,true)
  for(const s of sides){
   aaTub(2.99*s,fore+3.04,-35.86,1.84,s*.872)
   aaTub(4.711*s,fore+.164,-29.78,1.653,s*1.224)
   cyl(s*5.346,deck+.037,-17.64,2.653,.394,2.723,mid,14)
   turretSmall(s*5.351,deck+.424,-17.61,s)
   light(s*4.981,deck+2.672,-7.1,.653,s)
   cyl(s*4.981,deck+.03,-7.1,.952,2.623,.93,mid,10)
   boat(s*6.13,deck+.433,-3.62,1.069,4.719)
   // Amidships hatch ways above the trainable torpedo mounts.
   for(const z of [3.48,10.95,20.86,28.75]){
    box(s*4.881,deck+.067,z,.311,4.262,.485,mid)
    box(s*4.881,deck+4.061,z,.907,.21,.779,rim,hardware)
    box(s*4.881,deck+.051,z,.883,.23,.85,dark,hardware)
    for(let i=0;i<5;i++)box(s*5.057,deck+.427+i*.666,z,.049,.121,.128,plate,hardware)
    for(const k of sides)rod([s*4.881,deck+3.115,z],[s*4.881,deck+4.228,z+k*1.318],.109,grey,5)
   }
   locker(s*3.211,deck+.083,16.74,1.653,9.536)
   box(s*4.125,deck+4.27,16.15,5.87,.284,28.735,grey)
   for(const z of [4.25,19.33]){
     aaTub(s*5.877,deck+4.588,z,1.653,s*(z>6?1.91:1.19))
     box(s*4.731,deck+4.553,z+1.71,1.047,.635,1.177,plate)
   }
   for(const x of [1.793,2.958,4.84])box(s*x,deck+4.61,16.37,.116,.071,26.83,rim,steel)
   rail([s*6.929,deck+4.54,6.43],[s*6.929,deck+4.54,17.39],.963,1.62)
   rail([s*6.929,deck+4.54,21.57],[s*6.929,deck+4.54,28.32],.963,1.62)
   rail([s*2.879,deck+3.036,-41.06],[s*2.879,deck+3.036,-37.616],.956,1.56)
   for(const z of [-50.52,-46.09,-41.77,-38.05,-33.23,-25.01,-21.36,33.16,37.39,42.75,48.67,57.21,61.95,65.78])
     aa(s*(xDeck(z)-1.13),yDeck(z)+.099,z,s*(1.539+(rand()-.5)*1.5),1,.41+.424*rand())
  }
  function turretSmall(x,y,z,s){
   cyl(x,y,z,1.592,.418,1.592,dark,13)
   const mount=motion.gun(76,x,y+.41,z,s*Math.PI/2,.91,1.03)
   motion.take(mount.yaw,()=>{
   box(x,y+.41,z,2.085,1.063,2.6,mid)
   box(x,y+1.48,z,2.317,.14,2.772,plate)
   box(x-s*1.041,y+.58,z,.14,.76,.66,grey)
   for(const q of sides){
    box(x+s*1.024,y+.91,z+.439*q,.131,.579,.628,dark)
    box(x-.18*s,y+1.618,z+q*.877,.54,.202,.412,mid)
   }
   },10)
   for(const q of sides){
    const b=z+q*s*.439
    const tube=u=>[x+s*u,y+1.32,b]
    motion.take(mount.elevation,()=>rod(tube(.91),tube(1.664),.267,canvas,10,.148,true),7)
    motion.take(mount.recoil,()=>{
     rod(tube(1.292),tube(4.693),.13,gun,10,.08,true)
     rod(tube(1.944),tube(2.124),.154,mid,9,.141,true)
     rod(tube(4.574),tube(4.693),.091,shadow,10,.098,true)
    },3)
    mount.muzzle(q*.439,4.693-1.03)
   }
  }
  // Aviation trolley rails with circular traversing plates.
  for(const s of sides){
   const y=deck+4.561
   for(const z of [8.517,16.312,25.285]){
    const x=s*2.7
    cyl(x,y,z,1.743,.083,1.743,dark,22,hardware)
    cyl(x,y+.071,z,1.663,.093,1.663,plate,22,hardware)
    cyl(x,y+.157,z,1.551,.081,1.551,mid,22,hardware)
    for(let i=0;i<12;i++){
     const t=TAU*i/12
     cyl(x+cos(t)*1.63,y+.145,z+sin(t)*1.63,.052,.057,.052,gun,5,hardware)
    }
    for(const k of sides)box(x+k*.549,y+.24,z,.132,.072,2.856,rim,hardware)
   }
   for(const z of [10.75,12.99,14.49,22.74,27.33]){
    const x=s*5.857
    box(x,y,z,.981,.138,1.118,mid,hardware)
    box(x,y+.138,z,.91,.103,1.04,plate,hardware)
    for(let j=-2;j<=2;j++)box(x,y+.241,z+.162*j,.76,.042,.066,gun,hardware)
   }
   for(let j=0;j<17;j++){
    const z=3.31+j*1.534
    box(s*6.982,deck+4.098,z,.116,.376,.097,grey,hardware)
    rod([s*6.81,deck+3.917,z],[s*5.689,deck+4.263,z],.059,mid,5)
   }
   // Access stairways on both quarters, including individual tread noses.
   for(const z of [30.6]){
    const x=s*4.552
    for(const k of sides){
     const p=x+k*.532
     rod([p,deck+.089,z+3.957],[p,y,z-.139],.089,mid,6)
     rod([p,deck+1.089,z+3.957],[p,y+1,z-.139],.046,plate,5)
     for(let j=0;j<5;j++){
      let h=mix(deck+.089,y,j*.25),q=mix(z+3.957,z-.139,j*.25)
      rod([p,h,q],[p,h+1,q],.032,mid,4)
     }
    }
    for(let j=0;j<15;j++){
     let h=mix(deck+.089,y,j/15),q=mix(z+3.957,z-.139,j/15)
     box(x,h,q,1.097,.088,.279,plate,hardware)
    }
   }
  }
  // Catapult, lattice cradle and handling crane; empty aviation deck during the attack.
  box(0,deck+4.27,15.98,2.68,.284,28.522,mid)
  cyl(0,deck+.067,35.73,1.123,4.292,1.123,mid,17)
  cyl(0,deck+4.319,35.73,1.521,.37,1.52,grey,19)
  const y=deck+4.672
  for(const s of sides){
   const x=.698*s
   for(const h of [0,1.113])box(x,y+h,32.74,.16,.138,18.814,plate)
   for(let j=0;j<14;j++){
    const z=23.393+j*1.334
    rod([x,y,z],[x,y+1.113,z+1.334],.088,mid,5)
    rod([x,y,z],[x,y+1.113,z],.069,mid,5)
    rod([.698,y+1.113,z],[-.698,y+1.113,z],.063,mid,4)
   }
   box(x*.67,y+1.257,32.74,.137,.137,18.816,rim)
  }
  base(40.31,48.09,5.47,deck+.05,2.846)
  cyl(0,deck+3.032,46.46,1.271,11.413,1.31,mid,16,paint,.627)
  cyl(0,deck+14.42,46.46,1.69,.326,1.68,plate,14)
  for(let s of sides){
   const start=V(s*.66,deck+4.033,45.59),end=V(s*.384,deck+15.066,31.49)
   const p=(t,q)=>start.clone().lerp(end,t).add(V(0,q*.953,q*1.01))
   for(const q of [-.5,.5]){
    rod(p(0,q),p(1,q),.096,mid,6)
    rope(p(.992,q).toArray(),[0,rh-.961,rtip[2]],.029,.14)
   }
   for(let j=0;j<14;j++){
    rod(p(j/14,(j%2)-.5),p((j+1)/14,.5-(j%2)),.084,grey,5)
    if(j%2)rod(p(j/14,0),V(0,0,0).copy(p(j/14,0)).multiply(V(-1,1,1)),.062,mid,4)
   }
   rod(p(1,-.5),p(1,.5),.087,dark,5)
   rope(p(1,0).toArray(),[s*.074,y+3.8,31.49],.041)
  }
  cyl(0,y+3.51,31.49,.197,.31,.191,gun,8)
  for(const s of sides){
   light(s*1.31,deck+3.084,43.64,.537,1)
   rail([s*2.721,deck+3.052,41.11],[s*2.721,deck+3.052,47.31],.91,1.5)
  }
 }else if(ak){
  base(-37.44,-25.63,5.65,fore+.03,2.646)
  turret(-34.06,fore+2.852,true,.992)
  base(22.59,33.635,5.53,deck+.054,2.773)
  turret(30.644,deck+3.03,false,.992)
  locker(0,deck+.041,19.51,3.653,8.955)
  cradle(-4.5,1.5,10.39,deck+.061,2.825)
  cradle(-14.95,-9.51,10.02,deck+.066,3.012)
  light(0,deck+3.25,-1.55,.529)
  for(const s of sides){
   aaTub(s*3.88,deck+3.32,-12.261,1.431,s*1.342)
   aaTub(s*3.92,deck+3.117,-1.621,1.461,s*1.591)
   aaTub(s*2.178,deck+3.002,25.444,1.462,s*2.342)
   boat(s*4.32,deck+.491,4.129,1.037,4.071)
   for(const z of [-39.18,-36.37,-30.12,-26.37,-20.61,-17.289,-15.97,9.181,12.673,14.825,18.613,21.04,28.74,32.75,35.687])
    aa(s*(xDeck(z)-.95),yDeck(z)+.063,z,s*(1.49+(rand()-.5)*1.566),1,.416+.535*rand())
  }
 }else{
  const z0=Y-7.99
  base(aft-3.57,z0+3.37,ht?4.57:5.23,deck+.037,2.554)
  if(yu)turret(z0,deck+2.771,false)
  else {
   aaTub(0,deck+2.761,z0,1.91,2.794)
   if(!ht)aaTub(0,deck+2.761,z0-4.21,1.898,-2.211)
  }
  const az=(bridge+A)*.5+.478
  cradle(az-2.03,az+1.94,3.586,fore+.083,.764)
  aaTub(0,fore+1.09,az,1.514,.158,2)
  const platformZ=stack2-1.54
  cradle(platformZ-1.629,platformZ+(yu?5.076:1.712),9.506,deck+.106,3.033)
  cyl(0,deck+.047,stack2+3.461,.89,3.88,.89,mid,10)
  cyl(0,deck+3.91,stack2+3.461,1.364,.176,1.361,rim,12)
  light(0,deck+4.067,stack2+3.461,.557,1)
  for(const s of sides){
   aaTub(s*3.559,deck+3.365,platformZ,1.434,s*(1.314+.41*rand()))
   if(yu)aaTub(s*3.56,deck+3.345,platformZ+3.37,1.431,s*1.88)
   const x=ht?3.536:3.828
   boat(s*x,deck+.561,stack+1.224,.856,3.799)
   if(!ht)locker(s*2.69,deck+.063,stack-.268,1.318,9.29)
   locker(s*2.401,deck+.053,stack2+1.063,1.156,8.721)
   for(let z of ht?[-30.61,-21.991,14.364,26.625,40.22]:[-37.551,-33.44,-24.616,17.88,21.73,30.181,39.96])
     aa(s*(xDeck(z)-.856),yDeck(z)+.071,z,s*(1.529+(rand()-.5)*1.484),1,.522+.38*rand())
  }
 }
 }else{
  // Matsu and the two coast-defence types carried less enclosed AA guns in place
  // of the large destroyer 12.7 cm Type 3 turrets. Open aft mount reveals the yokes.
  function pedestalGun(z,y,dir,count,shield){
   const q=ma?1.08:.96
   cyl(0,y,z,2.35*q,.17,2.35*q,grey,20,hardware)
   cyl(0,y+.171,z,1.42*q,.327,1.42*q,dark,18,hardware)
   const mount=motion.gun(ma?127:120,0,y+.49,z,dir<0?0:Math.PI,1.141)
   motion.take(mount.yaw,()=>{
   cyl(0,y+.49,z,.843,.978,.813,grey,12,ordnance)
   box(0,y+1.266,z,1.451,.565,1.415,dark,ordnance)
   for(const s of sides){
    box(s*1.155,y+.574,z,.193,1.242,1.049,mid,hardware)
    rod([s*1.334,y+1.201,z],[s*1.49,y+1.201,z],.317,gun,10,.316,true)
    box(s*1.278,y+.776,z-dir*1.136,.546,.123,.59,wood,hardware)
    rod([s*1.162,y+.242,z],[s*1.316,y+.791,z-dir*1.127],.056,mid,6)
   }
   if(shield){
    for(const s of sides){
     // Two-piece angled splash shield with a slot allowing barrel elevation.
     box(s*.866,y+.22,z+1.283*dir,1.161,2.317,.111,mid,ordnance)
     const a=V(s*1.421,y+.24,z+dir*1.28),b=V(s*1.693,y+.24,z-dir*.898)
     const c=V(s*1.793,y+2.996,z-dir*1.228),d=V(s*1.474,y+2.581,z+dir*1.28)
     ordnance.face(a,b,c,d,grey);ordnance.face(d,c,b,a,mid)
     rod(c,d,.069,rim,5);rod(a,d,.061,mid,5)
     for(let i=1;i<3;i++)rod(a.clone().lerp(b,i/3),d.clone().lerp(c,i/3),.051,plate,4)
    }
    box(0,y+.204,z+dir*1.28,.621,1.36,.12,mid,ordnance)
   }
   },i=>i===8?8:10)
   for(let i=0;i<count;i++){
    const lateral=(i-.5*(count-1))*1.236,x=-dir*lateral
    const at=u=>[x,y+1.631,z+dir*u]
    motion.take(mount.elevation,()=>{
     box(x,y+1.377,z-dir*.63,.648,.649,1.061,mid,ordnance)
     rod([x,y+1.943,z-dir*.47],[x,y+1.943,z+dir*1.034],.113,plate,7,.129,true)
     if(shield)rod(at(.641),at(1.903),.413,canvas,10,.224,true)
    },i=>i===7?7:10)
    motion.take(mount.recoil,()=>{
     rod(at(-.61),at(2.741),.275,gun,10,.151,true)
     rod(at(2.715),at(4.973),.166,gun,9,.106,true)
     rod(at(4.731),at(4.998),.14,dark,9,.142,true)
     rod(at(4.998),at(5.034),.098,tar,9,.098,true)
    },3)
    mount.muzzle(lateral,5.034)
   }
  }
  pedestalGun(A,yDeck(A)+.079,-1,1,true)
  pedestalGun(Y,yDeck(Y)+.079,1,cd?1:2,false)
  if(ma){
   torpedoes(ttA,4,-1)
   base(14.01,24.41,4.876,deck+.048,2.247)
   cradle(2.68,6.457,8.132,deck+.069,2.11)
   light(0,deck+2.412,5.06,.487)
   base(-26.61,-23.43,4.07,fore+.065,1.663)
   aaTub(0,fore+1.913,-25.648,1.42,-.249)
   aaTub(0,deck+2.478,22.416,1.476,2.856)
   for(const s of sides){
    aaTub(s*3.149,deck+2.413,4.57,1.371,s*1.484)
    boat(s*3.206,deck+.42,11.937,.895,3.729)
    locker(s*2.99,deck+.045,-7.001,.774,4.213)
    for(const z of [-29.291,-24.347,-20.13,-10.67,17.39,24.533])aa(s*(xDeck(z)-.794),yDeck(z)+.06,z,s*1.73,1,.48)
    rail([s*2.431,deck+2.466,14.89],[s*2.431,deck+2.466,20.928],.861,1.548)
    binoculars(s*1.861,deck+2.456,16.101)
    for(let j=0;j<5;j++)box(s*2.417,deck+1.06+j*.154,15.93,.147,.067,1.562,dark,hardware)
   }
  }else{
   const p=uk?10.836:8.816
   base(p-3.357,p+3.103,4.479,deck+.065,2.227)
   cradle(p-1.821,p+1.82,8.164,deck+.052,2.437)
   cradle(bridge-1.623,bridge+1.55,8.225,fore+.065,.501)
   for(const s of sides){
    aaTub(s*2.979,deck+2.726,p,1.335,s*1.754)
    boat(s*3.141,deck+.543,uk?2.507:2.265,.839,3.504)
    aaTub(s*3.181,fore+.814,bridge,1.319,s*1.156,cd?2:3)
    aa(s*(B*.5-.829),deck+.079,uk?15.075:13.504,s*1.744,1,.426)
    // Additional rolling tracks and depth-charge throwers on the ASW types.
    for(let j=0;j<5;j++){
      const z=half-4.139-j*1.455,x=s*(xDeck(z)-.574)
      cyl(x,deck+.021,z,.211,.467,.211,dark,7,hardware)
      rod([x,deck+.571,z],[x+.499*s,deck+.916,z],.127,gun,7,.097,true)
      rod([x+.358*s,deck+.857,z-.356],[x+.358*s,deck+.857,z+.356],.22,mid,9,.219,true)
    }
    for(let j=0;j<7;j++){
     const z=half-4.861-j*.564,x=s*.623
     rod([x-.332,deck+.402,z],[x+.332,deck+.402,z],.249,gun,7,.251,true)
    }
    box(s*.623,deck+.116,half-6.578,.862,.114,4.318,mid,hardware)
   }
   if(uk)aaTub(0,fore+.065,bridge-4.591,1.396,-.481)
   cyl(0,deck+.078,uk?5.779:6.069,.733,2.349,.746,mid,11,hardware)
   light(0,deck+2.421,uk?5.779:6.069,.471)
  }
 }
 // Quarterdeck hatches, breather pipes, and the lifebuoys secured to the
 // outside of the deckhouse wings.
 function lifesaver(x,y,z){
  const n=16
  for(let i=0;i<n;i++){
   const p=a=>[x,y+.393*cos(a),z+.393*sin(a)]
   rod(p(TAU*i/n),p(TAU*(i+1)/n),.098,i%4===0?canvas:0x984a31,6,.098,false,hardware)
  }
  box(x,y+.361,z,.139,.109,.269,plate,hardware)
 }
 for(const s of sides){
  lifesaver(s*(wing*.5+.061),top-1.161,bridge+.345*bd)
  const z1=half-(ag?19.78:ma?12.795:pf?14.07:16.479)
  const field=ag?[[-62.411,1.758],[-49.782,3.325],[-9.741,2.812],[38.419,2.351],[58.983,1.953],[z1,1.606]]:
    aux?[[z1,1.139]]:[[z1,1.285],[half-11.738,1.195]]
  for(const [z,x] of field){
   if(pf)continue
   const y=yDeck(z)+.074,dx=s*x
   box(dx,y,z,.924,.199,1.468,mid,hardware)
   box(dx,y+.201,z,.981,.111,1.534,plate,hardware)
   for(let i=-2;i<=2;i++)box(dx,y+.312,z+i*.248,.718,.042,.128,dark,hardware)
  }
  for(const z of ag?[-59.436,-52.16,-34.03,-11.93,35.466,49.862,67.35]:aux?[bridge+3.37]:[bridge+3.4,half-17.849]){
   const x=s*(xDeck(z)-1.839),y=yDeck(z)+.08
   cyl(x,y,z,.243,.766,.242,mid,9,hardware)
   cyl(x,y+.742,z,.371,.115,.369,shadow,9,hardware)
   cyl(x,y+.858,z,.402,.131,.399,plate,9,hardware,.784)
  }
  if(ag)lifesaver(s*5.473,top-5.47,bridge+.874)
 }
 // Flag-staff halyard, swept ensign formed by double-sided tessellated cloth.
 const fy=yDeck(rearPost)+4.53
 function flag(u,v){
  return V(.167*sin(10*u+v)*u,fy-v*(ag?1.328:.951)-.294*u+.093*u*sin(8*u),rearPost+u*(ag?2.19:1.531))
 }
 for(let j=0;j<14;j++)for(let i=0;i<23;i++){
   const u=(i+.5)/23,v=(j+.5)/14,dx=(u-.378)*1.54,dy=v-.5
   const c=dx*dx+dy*dy<.067||sin(16*Math.atan2(dy,dx)+1.57)>.073?0x9c2930:white
   const a=flag(i/23,j/14),b=flag((i+1)/23,j/14),d=flag(i/23,(j+1)/14),e=flag((i+1)/23,(j+1)/14)
   fabric.face(a,b,e,d,c);fabric.face(d,e,b,a,c)
 }
 for(const batch of batches)batch.finish(group)
 motion.finish()
 return group
}

