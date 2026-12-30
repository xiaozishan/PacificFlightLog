// SI station lofts. Unity conversion negates Z, so these aircraft fly down -Z here.
import * as THREE from 'three'
const {sin,cos,PI,sqrt,pow,sign,abs,max,min}=Math,TAU=PI*2,V=THREE.Vector3
const mix=(a,b,t)=>a+(b-a)*t, clamp=(x,a=0,b=1)=>max(a,min(b,x))
const wave=(x,n)=>sign(x)*abs(x)**n
function row(A,z){let j=1;while(j<A.length-1&&A[j][0]<z)j++;let a=A[j-1],b=A[j];return a.map((q,i)=>mix(q,b[i],clamp((z-a[0])/(b[0]-a[0]))))}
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
const glassMat=new THREE.MeshPhysicalMaterial({color:0x93bfcb,roughness:.105,metalness:.09,opacity:.212,depthWrite:false,side:THREE.DoubleSide,transparent:true,clearcoat:.74,clearcoatRoughness:.132})
glassMat.name='canopyGlass'
// Shared dial artwork from the project's own cockpit system. The layout is per airframe.
function instruments(root,model,x0,y0,Z){
 const jp=model==='B5N2',M=jp?.000664:.001137
 let plate=new Batch(),ring=new Batch(),windows=new Batch(),c=document.createElement('canvas');c.width=c.height=1536
 let g=c.getContext('2d');g.scale(1.5,1.5)
 const pos=(x,y,z=0)=>[x0+(x-512)*M,y0-(y-140)*M,Z+z]
 const uv=(x,y)=>[x*4,y*4]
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

 const outline=jp?[[98,492],[98,296],[173,194],[294,148],[730,148],[851,194],[926,296],[926,492]]:[[20,486],[20,219],[95,150],[929,150],[1004,219],[1004,486]]
 g.fillStyle='#323533';g.fillRect(0,0,1024,1024)
 for(let t of THREE.ShapeUtils.triangulateShape(outline.map(a=>new THREE.Vector2(...a)),[])){
    let p=t.map(i=>outline[i])
    plate.face(p.map(([x,y])=>pos(x,y)),0xffffff,p.map(([x,y])=>uv(x,y)))
 }
 for(let i=0;i<outline.length;i++){
    let a=outline[i],q=outline[(i+1)%outline.length]
    ring.face([pos(...a),pos(...q),pos(...q,-.043),pos(...a,-.043)],shale)
 }
 ring.chain(outline.slice(1).map(([x,y])=>pos(x,y,-.006)),.0107,0x161615,10)
 label(512,171,192,28,jp?'九七式三号艦上攻撃機':model+'    •    USAAF',jp?'中島　栄 一一型':'NORTH AMERICAN AVIATION')
 let gauges=[
 [275,464,49,'R.P.M.',0,45,9,-150,150,'RPM'],[382,384,49,'ALT',0,10,10,0,360,'Alt100'],[519,375,46,'GYRO'],[648,410,46,'COMPASS',0,360,12,0,360,'Compass'],
 [779,394,56,'HORIZON'],[923,398,47,'HOURS',0,24,12,0,360,'ClockMinute'],[1019,591,46,'ENGINE'],[894,534,45,'CYL. TEMP.',0,4,4,-65,65,'CHT'],
 [771,534,46,'CLIMB',-5,5,10,-235,55,'VSI'],[649,532,46,'TURN'],[527,533,47,'KNOTS',0,20,10,0,360,'IAS'],[401,508,47,'MANIFOLD',10,60,5,-120,180,'MAP'],
 [921,721,46,'FUEL',0,240,6,-145,145,'Fuel'],[1039,721,46,'HYD.',0,2000,4,-90,90,'Hydraulic'],[999,830,47,'VOLTS',0,40,4,-65,65,'Volt']]

 let loc=jp?[[179,330],[274,247],[417,326],[611,329],[493,244],[739,236],[707,327],[839,331],[312,352],[515,339],[381,224],[614,231],[203,436],[364,449],[791,436]]:
 [[476,256],[141,230],[366,274],[342,399],[246,251],[884,226],[696,257],[795,259],[140,358],[246,383],[76,434],[585,256],[757,386],[883,380],[632,392]]
 if(!jp)loc[10]=[473,421]
 gauges=gauges.map((q,i)=>[...loc[i],jp?39:45,...q.slice(3)])
 if(jp){label(515,432,145,27,'燃料切換弁');label(648,434,97,27,'増槽')}
 else{
   label(453,362,87,23,'PROP PITCH');label(543,362,83,22,'MIXTURE')
   for(let j=0;j<6;j++){let x=538+12*j;line(x,395,x,454,8,'#141414');disk(x,423,7,'#8a8477')}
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
 let map=new THREE.CanvasTexture(c);map.colorSpace=THREE.SRGBColorSpace;map.anisotropy=8;map.name=model+'_dials'
 let faceMat=new THREE.MeshBasicMaterial({map,side:THREE.DoubleSide});faceMat.name='panelInstrument'
 plate.build(root,'cockpitPanel',faceMat,zero,false)
 ring.build(root,'instrumentBezels',powder)
 windows.build(root,'instrumentWindows',gaugeGlass,zero,false)
}







// One airframe atlas in developed coordinates. Panel lines and worn coatings share UVs.
function atlas(model,D){
 const jp=model==='kate',early=model==='b25b',half=jp?7.7597:10.29594
 let c=document.createElement('canvas');c.width=c.height=D?2048:768
 const g=c.getContext('2d');g.scale(c.width/4096,c.width/4096)
 let seed=57931,rand=()=>((seed=seed*16807%2147483647)/2147483647)
 function rect(x,y,w,h,col){g.fillStyle=col;g.fillRect(x,y,w,h)}
 function disk(x,y,r,col){g.fillStyle=col;g.beginPath();g.arc(x,y,r,0,TAU);g.fill()}
 function path(points,col,line=0){g.strokeStyle=g.fillStyle=col;g.beginPath();for(let p of points)g.lineTo(...p);if(line){g.lineWidth=line;g.stroke()}else g.fill()}
 function title(x,y,text,sz,col){g.font='bold '+sz+'px Arial';g.textAlign='center';g.textBaseline='middle';g.fillStyle=col;g.fillText(text,x,y)}
 function seam(x,y,X,Y,w=2){
   path([[x+1.5,y+2],[X+1.5,Y+2]],'#fbfbe551',w)
   path([[x,y],[X,Y]],'#14130fb0',w)
   let n=Math.hypot(X-x,Y-y)/11
   for(let i=0;i<n;i++){let a=mix(x,X,i/n)-5,b=mix(y,Y,i/n)-5;rect(a,b,2.1,2.2,'#161718ca');rect(a,b+2,2,.94,'#f0edc17a')}
 }
 function insignia(x,y,rx,ry){
   g.save();g.translate(x,y);g.scale(rx,ry)
   if(jp){disk(0,0,1,'#a81720');disk(-.05,-.04,.94,'#ae1822')}
   else{
     if(!early){rect(-2.02,-.545,4.04,1.09,'#172c45');rect(-1.9,-.412,3.8,.824,'#ebe7d7')}
     disk(0,0,early?1:1.11,'#192f49')
     path(Array.from({length:10},(_,i)=>[sin(i*PI/5)*(i%2?.382:1),-cos(i*PI/5)*(i%2?.382:1)]),'#eae7da')
     if(early)disk(0,0,.298,'#b72b29')
   }
   g.restore()
 }
 function wear(x,y,w,h,opacity){
    let grad=g.createLinearGradient(x,y,x,y+h)
    grad.addColorStop(0,opacity);grad.addColorStop(1,'#10100c00');g.fillStyle=grad;g.fillRect(x,y,w,h)
 }
 const base=jp?'#365545':early?'#646441':'#6f6a4c',lower=jp?'#bcb9a7':'#898f92',dark='#131719'
 const body=(z,a)=>{let warped=a;if(!jp){let m=a<=PI?PI/2:PI*1.5;warped=m+wave(sin(a-m),.553)*PI/2}return [60+3960*(z+(jp?4.68:6.2))/(jp?10.72:16.4),32+1220*warped/TAU]}
 const wing=(x,z,top)=>[2048+x*1955/half,(top?1340:2170)+722*(z+(jp?1.19:1.19))/(jp?3.39:4.25)]
 const tail=(x,z,top)=>[2900+x*(jp?350:258),(top?3000:3510)+(z-(jp?3.3:7.32))*(jp?180:173)]
 const fin=(y,z,right)=>[(right?940:20)+(z-(jp?3.2:7.55))*(jp?320:364),3950-(y+.12)*(jp?362:319)]
 rect(0,0,4096,4096,base);rect(0,2120,4096,806,lower);rect(1930,3478,1900,562,lower)
 path([...Array.from({length:164},(_,i)=>[i*26,442+sin(i*.585)*8+rand()*9]),...Array.from({length:164},(_,i)=>[(163-i)*26,846+sin(i*.45)*7+rand()*8])],lower)
 if(jp){
    // Worn field camouflage on the upper surfaces.
    for(let i=0;i<525;i++){
       let x=rand()*4040,y=rand()*2090
       if(y<390||y>875)disk(x,y,rand()*164,'#161d110c')
    }
    for(let side of [-1,1]){
      g.save();g.translate(body(3.12,0)[0],side===1?355:975)
      path([[-33,-320],[37,-320],[82,320],[13,320]],'#a82322');g.restore()
    }
 }else{
    // Patches of darker primer at the upper edges, and tread strips by the nacelles.
    for(let k of [-1,1]){let x=wing(k*1.19,0,true)[0];rect(x-35,1369,70,569,'#2e2d26bd');title(x,1520,'STEP',14,'#ddd7b8')}
 }
 for(let i=0;i<35;i++){
   let a=41+115*i,b=116
   rect(a,0,b,1240,i%2?'#e6e6c00b':'#15160710');seam(a,21,a,1263)
   for(let j=12;j<1266;j+=13)rect(a+58,j,2.8,2.1,'#1c211c55')
 }
 for(let a=32;a<=1252;a+=101.67)seam(18,a,4070,a)
 for(let t of [true,false])for(let k of [-1,1]){
   let W=(x,z)=>wing(k*x,z,t)
   for(let i=0;i<=18;i++){
     let x=i*half/18,[u,v]=W(x,-1.15)
     seam(u,v,u,v+709)
     if(i%3===0){rect(u+6,v,87,705,'#e5ecd307');g.strokeStyle='#17191b94';g.lineWidth=2;g.strokeRect(u+24,v+294,57,90)}
     if(i<15){let j=0;while(j++<8)rect(u+rand()*92,v+rand()*525,3+rand()*7,2,'#aaa37173')}
   }
   for(let q of [16,108,229,361,558,675]){
     let [x,y]=W(0,-1.15),[X,Y]=W(half,-.52);seam(x,y+q,X,Y+q*.51)
   }
   for(let x=1;x<half;x+=.14){
      let [u,v]=W(x,1.58-.075*x)
      path([[u,v],[u,v+184]],'#f0eec02b',6);path([[u+1,v],[u+1,v+187]],'#090b0b26',2)
   }
   if(!jp){
      for(let j=0;j<180;j++){
        let [x,y]=W(2.4+rand()*1.29,.18+rand()*.45)
        wear(x,y,rand()*19,135+rand()*381,'#241d1437')
      }
      let [x,y]=W(3.93,.48)
      disk(x,y,26,dark);disk(x,y,22,'#7e7c6b');disk(x,y,15,'#7e3629')
      if(!t&&early){g.save();let [x,y]=W(5.065,.65);g.translate(x,y);g.rotate(PI);title(0,0,k<0?'ARMY':'U.S.',165,'#152235');g.restore()}
   }
   if(jp||(k<0)===t)insignia(...W(half*(jp?.71:.753),jp?.534:.59),jp?195:149,jp?151:127)
   let [x,y]=tail(k*.11,jp?3.48:7.4,t),[a,b]=tail(k*(jp?2.35:3.38),jp?3.48:7.4,t)
   for(let h=48;h<391;h+=95)seam(x,y+h,a,b+h)
   for(let i=0;i<11;i++){let u=mix(x,a,i/11);seam(u,y,u,y+394,1.45)}
 }
 for(let k of [-1,1]){
   let [x,y]=body(jp?2.37:4.43,k<0?PI*1.5:PI*.5)
   g.save();g.translate(x,y);g.scale(k<0?1:-1,k<0?-1:1)
   insignia(0,0,jp?164:146,jp?166:174);g.restore()
   let [xf,yf]=fin(0,jp?3.2:7.55,k>0)
   if(jp)rect(xf,2954,907,995,'#ad2421')
   for(let j=0;j<6;j++)seam(xf+j*153,2975,xf+j*153,3930)
   for(let j=0;j<8;j++)seam(xf,2975+j*131,xf+900,2975+j*131)
   g.save();g.translate(xf+(jp?548:518),jp?3340:3265);g.scale(k>0?-1:1,1)
   title(0,0,jp?'AI-3  1':early?'02344':'130594',jp?79:73,jp?'#f2dfb5':'#efbd4a')
   g.restore()
 }
 for(let i=0;i<24845;i++){
   let x=rand()*4080,y=rand()*4010
   rect(x,y,rand()*6,rand()*3,rand()>.46?'#e1d9af43':'#07080941')
   if(i<2545)wear(x,y,rand()*101,rand()*116,rand()>.5?'#fff5c009':'#0807060c')
 }
 rect(3930,3940,166,156,'#fff')
 let map=new THREE.CanvasTexture(c);map.colorSpace=THREE.SRGBColorSpace;map.anisotropy=8
 let mat=new THREE.MeshStandardMaterial({map,vertexColors:true,side:THREE.DoubleSide,roughness:.58,metalness:.186})
 mat.name=model+'_weatheredEnamel'
 if(D){
    let d=document.createElement('canvas');d.width=d.height=1024;let ctx=d.getContext('2d')
    ctx.drawImage(c,0,0,1024,1024)
    let pic=ctx.getImageData(0,0,1024,1024),a=pic.data
    for(let i=0;i<a.length;i+=4){let l=clamp((a[i+1]-48)/76);a[i]=a[i+1]=a[i+2]=l*83+82+rand()*9}
    ctx.putImageData(pic,0,0);mat.bumpMap=new THREE.CanvasTexture(d);mat.bumpScale=.0031
 }
 return {mat,body,wing,tail,fin}
}
function wing(root,U,b,D,kind,rows,signX,offset=0,a1=0,a2=0,pivot=.72){
 const vert=kind==='fin',main=kind==='wing',id=signX<0?'L':'R',tip=rows.at(-1)[0],uv=U[kind]
 const point=(x,k,e)=>{
   let [_,base,le,te,t]=row(rows,x),c=te-le
   let h=base+5*e*t*c*(.2969*sqrt(k)-.126*k-.3516*k*k+.2843*k**3-.1036*k**4)+(main?(4*.016*k*(1-k)-.032*(k-.25))*c:0)
   return vert?[offset+h,x,mix(le,te,k)]:[signX*x,h,mix(le,te,k)]
 }
 let ks=(D?Array.from({length:23},(_,i)=>.5-.5*cos(i*PI/22)):[0,.03,.15,.37,.643,.833,1]).filter(x=>abs(x-pivot)>.016)
 ks.push(pivot);ks.sort((a,b)=>a-b)
 function strip(dst,r,k){
   for(let e of [-1,1])dst.grid(r.length-1,k.length-1,(i,j)=>{
      let x=r[i][0],p=point(x,k[j],e)
      dst.v(p,uv(vert?x:p[0],p[2],e>0))
   },vert?e<0:e*signX>0)
 }
 function part(name,r){
    let x=r[0][0],dst=new Batch()
    strip(b,r,ks.filter(k=>k<=pivot));strip(dst,r,ks.filter(k=>k>=pivot))
    for(let q of [dst,b])q.grid(r.length-1,1,(i,j)=>q.v(point(r[i][0],pivot,j?1:-1),white,0x212429))
    let p=point(x,pivot,0)
    dst.build(root,name,U.mat,p)
 }
 if(!D)strip(b,rows,ks)
 else if(main){
   strip(b,rows.slice(0,2),ks);part('flap'+id,rows.filter((r,i)=>i&&r[0]<=a1))
   part('aileron'+id,rows.filter(r=>r[0]>=a1&&r[0]<=a2))
   strip(b,rows.filter(r=>r[0]>=a2),ks)
   b.oval(...point(tip-.057,.35,1),.036,.033,.069,signX>0?0x29bd85:0xf82d28)
   if(signX<0){let p=point(tip*.88,0,1);b.rod(p,[p[0],p[1],p[2]-.49],.013,steel)}
 }else part(vert?offset>0?'rudderR':'rudder':'elevator'+id,rows)
 if(D){
    for(let i=1;i<rows.length;i++){
      let a=rows[i-1][0],d=rows[i][0]
      if(main&&(a>=a2||i===1))continue
      for(let e of [1,-1])b.rod(point(a,pivot,e),point(d,pivot,e),.0065,black,5)
    }
    for(let r of rows.slice(1,-1))b.rod(point(r[0],pivot,0),point(r[0],pivot+.043,0),.016,steel)
 }
}

// R-2600 (or Sakae) with twin cylinder rows, pushrods, slotted cowl flaps and variable-pitch blades.
function engine(root,D,b,x,y,z,R,P,color,id,groups,mode){
 const metal=new Batch(),blades=new Batch(),disc=new Batch(),n=D?44:12
 const pt=(a,r,d)=>[x+sin(a)*r,y+cos(a)*r,z+d]
 const rings=[[.65*R,.24],[.67*R,.057],[.705*R,.012],[.765*R,0],[.868*R,.022],[.952*R,.084],[R,.241],[R,1.104],[R*1.03,1.278],[.937*R,1.296]]
 b.grid(rings.length-1,n,(i,j)=>{
    let [r,d]=rings[i];let c=i<2?0x1a1c1b:(j/n>.31&&j/n<.69&&mode!=='kate')?0x81878a:color
    b.v(pt(j*TAU/n,r,d),white,c)
 })
 b.rod([x,y,z+.217],[x,y,z+.199],.835*R,0x141616,n)
 if(D){
   for(let i=0;i<14;i++){
      let t=i*PI/7,p=(r,d,q=0)=>[x+r*sin(t)+q*cos(t),y+r*cos(t)-q*sin(t),z+d+(i%2)*.123]
      metal.rod(p(.186,.08),p(R*.75,.102),.088,steel,9,.096)
      for(let j=0;j<6;j++)b.rod(p(.272+j*.043,.071),p(.291+j*.043,.071),.104,0x303133,8)
      for(let s of [-1,1])metal.rod(p(.154,-.052,s*.034),p(.51,.003,s*.069),.013,0xb0ada1,6)
      b.rod(pt(t,R,1.075),pt(t,1.036*R,1.278),.008,black,5)
      if(mode==='b25d')b.rod(pt(t,R*.93,1.13),pt(t,R*1.05,1.438),.041,0x483629,8,.057)
   }
   for(let i=0;i<24;i++)metal.oval(...pt(i*PI/12,.827*R,.015),.009,.009,.01,0xa79b75,6)
   b.oval(x,y+R*.985,z+.76,.211,.098,.584,color,14)
   b.oval(x,y+R*.985,z+.21,.157,.053,.059,0x121617)
   if(mode==='b25b'){
      metal.rod(pt(id==='L'?4.27:2.02,R*.92,.826),pt(id==='L'?4.27:2.02,R*1.05,2.135),.076,0x695248,10,.09)
   }
 }
 metal.oval(x,y,z+.017,.226,.226,.193,0x6c7372,D?24:8)
 let zp=z-.175
 metal.rod([x,y,z],[x,y,zp-.12],.128,0x85817b,D?19:7)
 metal.oval(x,y,zp-.158,.121,.121,.198,mode==='kate'?0x7c7c75:0x455054,D?21:8)
 metal.build(root,'engine'+id,bare)
 for(let k=0;k<3;k++){
    let angle=k*TAU/3+.31,section=[[.042,.036],[.15,.05],[.36,.085],[.63,.114],[.84,.102],[.943,.082],[.947,.082],[.988,.056],[1,.009]]
    let pt=(r,q,w)=>[x+r*sin(angle)+q*cos(angle),y+r*cos(angle)-q*sin(angle),zp+w]
    let l=D?10:4
    blades.grid(section.length-1,l,(i,j)=>{
       let [u,r]=section[i],a=TAU*j/l,pitch=.824-.672*u
       blades.v(pt(u*P,r*cos(pitch)*cos(a),r*sin(pitch)*cos(a)+.018*sin(a)),white,i<2?steel:i>=6?(mode==='kate'?0xbe3422:0xf8bc29):mode==='kate'?0x988c79:0x171c1e)
    })
    if(D)metal.rod(pt(.07,0,0),pt(.21,0,0),.055,steel)
 }
 blades.build(groups[0],'propeller'+id,powder,[x,y,zp])
 const M=D?50:24
 disc.grid(1,M,(i,j)=>disc.v([x+P*i*cos(j*TAU/M),y+P*i*sin(j*TAU/M),zp],[2048+2047*i*cos(j*TAU/M),2048+2047*i*sin(j*TAU/M)]))
 if(!discMat){
   let c=document.createElement('canvas');c.width=c.height=256;let g=c.getContext('2d'),a=g.createRadialGradient(128,128,3,128,128,128)
   for(let [r,color] of [[0,'#10111399'],[.256,'#25272853'],[.84,'#20191217'],[.948,'#352e1624'],[.959,'#b48a4332'],[1,'#b48a4300']])a.addColorStop(r,color)
   g.fillStyle=a;g.fillRect(0,0,256,256)
   let t=new THREE.CanvasTexture(c);t.colorSpace=THREE.SRGBColorSpace
   discMat=new THREE.MeshBasicMaterial({map:t,side:THREE.DoubleSide,transparent:true,depthWrite:false});discMat.name='propBlur'
 }
 disc.build(groups[1],'propBlur'+id,discMat,[x,y,zp],false)
}
let discMat
function propGroups(root,D){
 return ['propeller','propBlur'].map((name,i)=>{let p=new THREE.Group();p.name=name;p.visible=i?!D:D;root.add(p);return p})
}
function man(b,x,y,z,jp=false,D=true){
 let jacket=jp?0x574533:0x67462c,strap=jp?0xaaa084:0xb2a47d,cap=jp?0x523821:0xa18459
 b.oval(x,y-.315,z+.018,.212,.276,.143,jacket,D?14:7)
 b.oval(x,y+.012,z+.02,.108,.143,.131,cap,D?16:8)
 b.oval(x,y-.031,z-.041,.082,.092,.091,0xc7926c,D?16:7)
 if(!D)return
 b.oval(x,y-.135,z,.107,.061,.09,0xe6daba)
 b.oval(x,y-.018,z-.13,.013,.021,.02,0xc08356)
 b.oval(x,y-.021,z+.128,.072,.048,.044,cap)
 for(let s of [-1,1]){
   b.oval(x+s*.1,y,z+.018,.025,.058,.044,0x1d1e19)
   b.oval(x+s*.117,y,z+.018,.015,.042,.039,0x474434)
   b.oval(x+s*.037,y,z-.113,.042,.033,.023,0x292820)
   b.oval(x+s*.037,y,z-.128,.033,.025,.014,0x465151)
   b.rod([x+s*.095,y+.01,z+.011],[x+s*.046,y,z-.114],.011,leather)
   b.rod([x+s*.147,y-.186,z+.02],[x+s*.219,y-.367,z-.153],.076,jacket,9,.064)
   b.rod([x+s*.219,y-.367,z-.153],[x+s*.128,y-.345,z-.36],.064,jacket,9,.045)
   b.oval(x+s*.128,y-.345,z-.369,.045,.047,.061,leather)
   b.rod([x+s*.118,y-.164,z-.046],[x+s*.083,y-.392,z-.143],.024,strap)
   b.oval(x+s*.094,y-.283,z-.112,.06,.147,.049,jp?0x756446:0xc99029)
 }
}
const leather=0x442d21
function runningGear(root,D,x,y,z,r,w,hinge,side,mode){
 let b=new Batch(),n=D?32:12,profile=[[.01,.57],[.37,.62],[.471,.703],[.506,.862],[.46,.94],[.317,.99],[0,1],[-.317,.99],[-.46,.94],[-.506,.862],[-.471,.703],[-.37,.62],[-.01,.57]]
 if(!D)profile=profile.filter((p,i)=>i%2===0)
 b.grid(profile.length-1,n,(i,j)=>{
   let [a,d]=profile[i],t=TAU*j/n
   b.v([x+w*a,y+r*d*sin(t),z+r*d*cos(t)],white,0x222325)
 })
 b.rod([x+w*.44,y,z],[x-w*.44,y,z],r*.637,0x686961,n)
 for(let s of [-1,1]){
   let p=[x+s*w*.46,y,z]
   b.rod(p,[x+s*w*.54,y,z],r*.49,0x9e9e92,n)
   b.rod(p,[x+s*w*.585,y,z],r*.23,0x53534b,n)
   if(D)for(let j=0;j<9;j++){
     let t=TAU*j/9
     b.oval(x+s*w*.54,y+r*.36*sin(t),z+r*.36*cos(t),.017,r*.073,r*.073,0x2c2d2c,7)
   }
 }
 let a=[x+(x<0?1:-1)*w*.624,y,z]
 let h=[a[0],hinge[1],hinge[2]],q=h.map((e,j)=>mix(a[j],e,.46))
 b.rod(a,[x,y,z],.073,steel)
 b.rod(a,h,.049,0xb0b3b1,D?12:6)
 b.rod(h,q,.097,0x717571,D?12:6,.069)
 b.rod([h[0],h[1],h[2]+.654],[a[0],y+.366,z],.042,0x606563)
 if(D){
    b.chain([[a[0],y+.11,z],[a[0],y+.295,z+.17],[a[0],y+.51,z]],.026,steel)
    for(let j=0;j<4;j++)b.rod([h[0],h[1]-.14-j*.143,h[2]],[h[0],h[1]-.164-j*.143,h[2]],.098-j*.005,0x3b4443)
    b.box(h[0]-.078,h[1]-.284,h[2]+.055,.026,.64,.49,0x7d8688,[.114,0,0])
 }
 let o=b.build(root,side,gearMat,hinge);o.visible=false
}
const gearMat=new THREE.MeshStandardMaterial({vertexColors:true,roughness:.567,metalness:.25,side:THREE.DoubleSide});gearMat.name='runningGear'
function payload(root,D){
 for(let j=0;j<4;j++){
    let b=new Batch(),x=(j%2?1:-1)*.197,y=j<2?-.72:-.367,z=.344
    let rings=[[-.738,.009],[-.71,.079],[-.623,.13],[-.49,.169],[.17,.169],[.326,.146],[.604,.062],[.746,.035],[.764,.005]],n=D?22:7
    b.grid(rings.length-1,n,(i,k)=>b.v([x+rings[i][1]*sin(k*TAU/n),y+rings[i][1]*cos(k*TAU/n),z+rings[i][0]],white,0x505039))
    if(D){
      b.rod([x,y,z-.523],[x,y,z-.493],.167,0xd9a850,16)
      for(let k of [-1,1]){
        b.box(x+k*.113,y,z+.602,.007,.228,.303,0x4a4b32)
        b.box(x,y+k*.113,z+.602,.228,.007,.303,0x4a4b32)
        b.rod([x,y,z+.446],[x+k*.113,y+k*.113,z+.472],.022,0x474931)
      }
    }
    b.build(root,j?'bomb'+j:'bomb',ordnance,[x,y,z])
 }
}
function noseAndHull(root,D,b,U,late,glazing){
 let OD=late?0x6f6a4c:0x646441,frame=0x47472f
 // z from station 242 in metres. Cross-sections are indexed half-beam, upper and lower ordinates.
 let hull=[[-6.116,.041,.035,-.065],[-6.06,.166,.182,-.146],[-5.922,.322,.329,-.29],[-5.711,.49,.473,-.444],
 [-5.29,.563,.651,-.665],[-4.874,.617,.783,-.762],[-4.46,.641,.859,-.817],[-4.037,.662,.902,-.873],
 [-3.88,.691,.928,-.895],[-3.696,.707,1.116,-.912],[-3.537,.71,1.245,-.94],[-3.382,.712,1.287,-.963],
 [-3.1,.717,1.297,-.981],[-2.77,.717,1.297,-.988],[-2.343,.717,1.294,-.99],[-2.059,.717,1.287,-.999],
 [-1.071,.716,1.276,-1.014],[-.594,.709,1.267,-1.011],[.056,.705,1.258,-1.01],[1.186,.682,1.243,-.988],[1.97,.661,1.226,-.973],
 [2.356,.645,1.22,-.938],[3.157,.615,1.19,-.909],[4.052,.574,1.165,-.833],[5.363,.548,1.12,-.709],
 [6.754,.48,1.063,-.537],[7.48,.416,1.028,-.436],[8.29,.394,.967,-.313],[9.13,.346,.895,-.182],[9.52,.293,.837,-.105],
 [9.76,.245,.769,-.036],[9.883,.164,.674,.121],[9.984,.01,.403,.383]]
 const xyz=(z,a,d=0)=>{
   let [_,w,t,l]=row(hull,z),n=z< -5.702||z>7.46?.825:.553
   return [(w+d)*wave(sin(a),n),(t+l)/2+((t-l)*.5+d)*wave(cos(a),n),z]
 }
 let q=D?48:24
 const cockpit=(z,a)=>z> -3.881&&z< -2.342&&abs(a-PI)>PI*.583
 const nose=(z,a)=>!late&&(z< -5.71||(z< -4.46&&abs(a-PI)>.367*PI))
 const cut=(i,j)=>{
    let z=mix(hull[i-1][0],hull[i][0],.5),a=(j-.5)*TAU/q
    return cockpit(z,a)||nose(z,a)||z>9.52
 }
 for(let dst of [b,glazing]){
    dst.grid(hull.length-1,q,(i,j)=>{
      let z=hull[i][0],a=j*TAU/q
      dst.v(xyz(z,a),U.body(z,a))
    },false,(i,j)=>cut(i,j)===(dst===b)||(hull[i][0]>-.594&&hull[i][0]<=1.186&&abs((j-.5)*TAU/q-PI)<PI/6))
 }
 for(let s of [-1,1]){
    let cover=new Batch(),r=hull.filter(v=>v[0]>=-.594&&v[0]<=1.186)
    cover.grid(2,q/12,(i,j)=>{let a=PI-s*TAU*j/q,z=r[i][0];cover.v(xyz(z,a),U.body(z,a))})
    for(let a of [PI,PI-s*PI/6])cover.chain(r.map(v=>xyz(v[0],a,.002)),.0045,inkSteel)
    cover.build(root,s<0?'bayDoorL':'bayDoorR',U.mat,xyz(.23,PI-s*PI/6))
 }
 if(D){
    b.box(0,-.167,.293,.997,.035,1.788,0x3e432e)
    for(let s of [-1,1]){
       b.box(.459*s,-.532,.296,.018,.741,1.786,0x3e412b)
       b.box(0,-.545,.296+s*.875,.916,.788,.031,0x363b2d)
       for(let j=0;j<4;j++)b.rod([s*.436,-.88,-.39+j*.391],[s*.436,-.167,-.39+j*.391],.019,steel)
    }
 }
 let stations=[-3.88,-3.537,-2.77,-2.343]
 if(!late)stations.push(-5.922,-5.711,-5.29,-4.874,-4.46)
 for(let z of stations){
   let a=z< -5.71?PI:z< -3.99?PI*.625:PI*10/24
   b.chain(Array.from({length:D?21:9},(_,i)=>xyz(z,mix(-a,a,i/(D?20:8)),.003)),z< -4?.016:.026,OD,6)
 }
 for(let z of [9.52,9.883])b.chain(Array.from({length:17},(_,i)=>xyz(z,TAU*i/16,.003)),.017,OD,5)
 for(let s of [-1,1]){
   for(let a of [.41667,.223])b.chain(hull.filter(r=>r[0]>=-3.88&&r[0]<=-2.343).map(r=>xyz(r[0],s*a*PI,.005)),.016,OD)
   if(!late)for(let a of [.175,.337,.5,.625])b.chain(hull.slice(0,7).map(r=>xyz(r[0],s*a*PI,.002)),.013,OD)
   b.chain(hull.slice(-4).map(r=>xyz(r[0],s*1.57,.005)),.014,OD)
   if(!late)b.rod([s*.104,.35,9.799],[s*.104,.397,10.461],.017,black)
   if(late){
      b.oval(s*.72,.007,-3.086,.125,.206,.635,OD,D?20:10)
      for(let k of [-1,1]){
         b.rod([s*.754,.063*k,-3.407],[s*.754,.063*k,-4.078],.024,inkSteel)
         b.rod([s*(k<0?.084:.253),.056,-5.846],[s*(k<0?.084:.253),.056,-6.454],.022,inkSteel)
      }
   }
   for(let z of [2.129,5.861,6.532]){
      let p=xyz(z,s*1.44,.003)
      b.oval(...p,.036,.183,.209,frame,12)
      b.oval(p[0]+s*.016,p[1],z,.029,.153,.174,0x243536,12)
   }
   if(D){
     for(let z of [-3.123,-2.453,-1.696])b.rod(xyz(z,s*2.42,.002),xyz(z,s*2.82,.002),.006,frame)
     let x=.625*s;b.box(x,-.687,.529,.023,.44,2.681,0x777967)
   }
 }
 b.chain(hull.slice(8,15).map(r=>xyz(r[0],0,.005)),.018,OD)
 if(!late){
   b.chain(hull.slice(0,7).map(r=>xyz(r[0],0,.003)),.014,OD)
   b.rod([0,.012,-5.769],[0,.02,-6.548],.018,inkSteel)
   b.box(0,-.431,-5.115,.707,.039,1.133,0x47462e)
   b.box(0,-.189,-5.598,.192,.212,.29,inkSteel)
   if(D)man(b,.106,.283,-4.893,false,true)
 }
 b.oval(0,1.191,3.775,.517,.129,.51,frame,D?28:12)
 b.oval(0,1.296,3.775,.389,.273,.366,0x292823,D?16:8)
 glazing.oval(0,1.242,3.775,.497,.478,.499,0xeeeeee,D?24:10)
 for(let s of [-1,1]){
    b.rod([s*.248,1.542,3.773],[s*.248,1.684,4.931],.024,inkSteel)
    b.rod([s*.248,1.542,3.773],[s*.248,1.614,4.329],.045,0x3b3c34)
    b.chain(Array.from({length:11},(_,i)=>[s*.22,1.242+.428*sin(i*PI/10),3.775+.44*cos(i*PI/10)]),.014,OD)
    b.rod([0,1.783,-.541],[s*3.378,2.551,8.444],.0036,0x52504b,4)
 }
 b.rod([0,1.242,-.623],[0,1.801,-.538],.044,OD,7,.018)
 b.oval(0,1.297,-1.354,.129,.143,.262,OD)
 if(late)glazing.oval(0,1.275,-1.967,.277,.214,.238,0xeeeeee,14)
}
const inkSteel=0x282e2d

function flightDeck(root,b,D,late){
 let moss=0x454c39,deck=new Batch(),pilot=new Batch(),copilot=new Batch(),z=-3.765
 deck.box(0,.404,z-.068,1.263,.817,.122,moss)
 deck.box(0,.851,z-.076,1.242,.046,.281,0x282921)
 deck.box(0,.073,-3.081,1.248,.045,1.75,0x414334)
 deck.box(0,.539,-2.32,1.28,1.438,.037,moss)
 for(let s of [-1,1]){
    let x=s*.349
    man(s<0?pilot:D?copilot:deck,x,1.064,-3.102,false,D)
    deck.box(x,.637,-2.914,.434,.742,.063,moss)
    deck.oval(x,.434,-3.101,.221,.054,.23,leather)
    if(!D)continue
    deck.box(s*.625,.446,-3.114,.083,.68,1.491,moss)
    deck.rod([s*.59,.724,-3.794],[s*.59,.724,-2.387],.024,0x2b2d22)
    deck.rod([x,.09,-3.52],[x,.55,-3.433],.022,steel,10)
    deck.rod([x,.55,-3.433],[x,.644,-3.443],.027,inkSteel,10)
    deck.chain(Array.from({length:19},(_,j)=>[x+.148*cos(.121+2.914*j/18),.633-.111*sin(.121+2.914*j/18),-3.46]),.014,black,7)
    for(let k of [-1,1]){
       deck.rod([x+k*.148,.613,-3.46],[x+k*.131,.718,-3.427],.018,black,10)
       deck.oval(x+k*.13,.717,-3.428,.019,.021,.022,steel)
       deck.rod([x+k*.061,.19,-3.65],[x+k*.061,.332,-3.698],.021,steel)
       deck.box(x+k*.061,.342,-3.696,.101,.043,.057,0x35372c)
    }
    for(let k=0;k<12;k++){
      deck.rod([s*.611,.677,-3.732+k*.118],[s*.61,.693,-3.732+k*.118],.006,steel)
      deck.rod([s*.591,.719,-3.711+k*.097],[s*.591,.719,-3.691+k*.097],.027,0x646457)
    }
 }
 if(D){
    instruments(root,late?'B-25D':'B-25B',0,.856,z)
    deck.box(0,.358,-3.543,.231,.235,.414,inkSteel)
    deck.oval(0,.461,-3.422,.107,.071,.153,0x28291d)
    for(let i=0;i<6;i++){
       let x=-.098+i*.0395
       deck.rod([x,.484,-3.431],[x,.668-.018*i,-3.328+i*.012],.007,steel)
       deck.oval(x,.668-.018*i,-3.328+i*.012,.018,.025,.023,i<2?black:i<4?0x913328:0x696763)
    }
    for(let i=0;i<12;i++){
       let x=-.47+.086*i
       deck.rod([x,.398,z+.02],[x,.399,z+.049],.008,steel)
       deck.oval(x,.4,z+.049,.012,.011,.008,0x1b1c1d)
    }
    if(late){
       let lens=new Batch(),x=-.349
       deck.box(x,.9,z+.014,.134,.065,.121,0x242422)
       lens.face([[x-.072,.932,z+.088],[x+.072,.932,z+.088],[x+.072,1.11,z-.056],[x-.072,1.11,z-.056]],0xffffff)
       lens.build(root,'reflectorSight',glassMat,zero,false)
    }
 }
 deck.build(root,'flightDeck',powder)
 pilot.build(root,'pilot',attire);if(D)copilot.build(root,'copilot',attire)
}
export function mitchell(id='b25b'){
 const D=!id.endsWith('l'),late=id.startsWith('b25d'),model=late?'b25d':'b25b'
 const root=new THREE.Group(),b=new Batch(),U=atlas(model,D),glass=new Batch(),groups=propGroups(root,D)
 root.name=id;root.userData.eye=[-.349,1.064,-3.1242]
 const OD=late?0x6f6a4c:0x646441
 noseAndHull(root,D,b,U,late,glass);flightDeck(root,b,D,late)
 const wings=[[.38,.051,-1.039,2.811,.164],[.761,.086,-1.012,2.761,.161],[2.336,.224,-.895,2.544,.154],[2.92,.274,-.852,2.455,.149],[3.636,.339,-.799,2.357,.147],[3.9726,.368,-.776,2.314,.145],[5.04,.361,-.696,2.166,.139],[6.16,.354,-.613,2.009,.133],[7.82,.342,-.493,1.78,.126],[9.446,.334,-.372,1.56,.121],[9.72,.332,-.348,1.482,.119],[9.97,.33,-.259,1.393,.116],[10.153,.329,-.063,1.202,.106],[10.27,.328,.118,.969,.101],[10.29594,.326,.414,.756,.087]]
 const tails=[[0,.894,7.259,9.578,.098],[.423,.894,7.312,9.578,.101],[1.49,.893,7.523,9.571,.101],[2.69,.893,7.783,9.56,.101],[3.141,.892,7.874,9.159,.094],[3.378,.892,7.929,9.108,.083]]
 const fins=[[.011,0,8.51,8.79,.08],[.055,0,8.164,9.132,.086],[.168,0,7.976,9.466,.094],[.358,0,7.842,9.612,.097],[.579,0,7.823,9.668,.102],[.908,0,7.886,9.694,.108],[1.823,0,8.072,9.669,.109],[2.196,0,8.137,9.646,.109],[2.373,0,8.178,9.56,.1],[2.523,0,8.251,9.36,.095],[2.603,0,8.393,9.121,.087],[2.648,0,8.574,8.891,.08]]
 for(let s of [-1,1]){
    let x=s*2.921,side=s<0?'L':'R'
    wing(root,U,b,D,'wing',wings,s,0,6.16,9.72,.737)
    wing(root,U,b,D,'tail',tails,s,0,0,0,.625)
    wing(root,U,b,D,'fin',fins,s,s*3.3782,0,0,.611)
    let rings=[[-1.67,.647,.591,-.661],[-1.247,.669,.629,-.736],[-.863,.675,.677,-.774],[-.276,.647,.708,-.817],[.418,.594,.629,-.79],[1.035,.512,.54,-.693],[1.71,.429,.504,-.566],[2.296,.342,.412,-.409],[2.878,.247,.31,-.266],[3.214,.156,.22,-.139],[3.456,.057,.09,-.063],[3.536,.006,.046,.039]]
    let n=D?32:12
    b.grid(rings.length-1,n,(i,j)=>{
        let [z,r,t,d]=rings[i],u=TAU*j/n
        b.v([x+r*sin(u),mix(d,t,.5+.5*cos(u)),z],white,cos(u)<-.16?0x8a8f92:OD)
    })
    engine(root,D,b,x,.013,-2.627,.668,1.9177,OD,side,groups,model)
    runningGear(root,D,s*2.9464,-1.5986,.47625,.5969,.411,[x,-.422,.36],'gear'+side,model)
    if(D){
       for(let k of [-1,1])b.chain(rings.slice(2,-1).map(([z,r,t,d])=>[x+k*r*.512,mix(d,t,.066),z]),.008,inkSteel)
       b.oval(x,-.787,.495,.229,.035,.684,0x30332e)
       b.oval(3.981*s,.386,-.766,.171,.077,.065,0xbdb58e,16)
       glass.oval(3.981*s,.386,-.798,.188,.091,.076,0xeeeeee,16)
    }
 }
 runningGear(root,D,0,-1.8145,-4.5085,.381,.27,[0,-.677,-4.267],'gearTail',model)
 payload(root,D)
 b.build(root,'airframe',U.mat);glass.build(root,'canopy',glassMat,zero,false)
 return root
}
export {Batch,atlas,wing,row,engine,propGroups,runningGear,man,instruments,glassMat,powder,bare,attire,ordnance,gearMat}

