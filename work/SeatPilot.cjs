// Rebuild the cockpit insert. Runs from TenGo with node work/SeatPilot.cjs.
const fs=require('node:fs'),T=require('three');
const base='Unity/Assets/StreamingAssets/';
const {cos,sin,PI,pow,sqrt,abs,min,max}=Math;
const V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z),A=(v)=>Array.isArray(v)?V(...v):v;
const C=x=>new T.Color(x),v0=V(),up=V(0,1,0),X=V(1),Z=V(0,0,1);
const add=(a,b)=>A(a).clone().add(A(b)),sub=(a,b)=>A(a).clone().sub(A(b));
const anchors=[V(),V(-.145,.25,-.853),V(.145,.25,-.853),V(-.244,.546,-1.215),V(0,.231,-1.25)];
const chunks=[];
function out(name,p,n,c,j,style=0){
 let b=Buffer.alloc(20*p.length+2*j.length),o=0;
 if(p.length>65535 || j.some(a=>a<0||a>=p.length)||j.length%3)throw Error(name+' bad index');
 for(let i=0;i<p.length;i++){
  if(!Number.isFinite(p[i].length()+n[i].length()))throw Error(name+' nonfinite');
  for(let a of p[i].toArray()){b.writeFloatLE(a,o);o+=4;}
  for(let a of n[i].toArray())b.writeInt8(Math.round(127*Math.max(-1,Math.min(1,a))),o++);
  b[o++]=0;
  for(let a of c[i].toArray())b[o++]=Math.min(255,Math.round(255*Math.max(a,0)));b[o++]=255;
 }
 for(let a of j){b.writeUInt16LE(a,o);o+=2}
 let h=Buffer.alloc(16);h.writeUInt32LE(p.length,0);h.writeUInt32LE(j.length,4);h.writeUInt32LE(style,8);h.writeUInt32LE(name.length,12);
 chunks.push(Buffer.concat([h,Buffer.from(name),b]));
 console.log(name,p.length,j.length/3)
}
// Identify the exact contiguous triangle runs using the source loft in memory.
// Verify that the ranges still agree with the packed aircraft before splitting.
const ranges=[];
const ss=fs.readFileSync('src/aircraft.js','utf8').replaceAll('\r','').replace("import * as THREE from 'three'","").replaceAll('export function ','function ')
 .replace('b.box(k*.145,.238','hook(k<0?1:2,b);b.box(k*.145,.238')
 .replace('for(let i=0;i<3;i++){\n     let h=.497','hook(0,b);for(let i=0;i<3;i++){\n     let h=.497')
 .replace('b.rod([-.264,.54','hook(3,b);b.rod([-.264,.54')
 .replace('for(let e of [-1,1]){\n    b.box(e*.347','hook(0,b);for(let e of [-1,1]){\n    b.box(e*.347')
 .replace('b.rod([0,.231,1.25]','hook(4,b);b.rod([0,.231,1.25]')
 .replace('// Mk.8 reflector','hook(0,b);// Mk.8 reflector');
const source=new Function('THREE','hook',ss+';const cockpit=new Batch();cabin(shapes.f4u,true,cockpit,new THREE.Group(),{});return cockpit;')(T,(slot,b)=>ranges.push([b.ii.length,slot]));
const nodes=JSON.parse(fs.readFileSync(base+'f4u.json')).parts;
let offset=0;const buf=fs.readFileSync(base+'f4u.bin');
for(let d of nodes){
 if(d.name==='cockpitFrames'){
  const count=d.sub[0].count,idx=new Uint32Array(buf.buffer,buf.byteOffset+offset+48*d.vc,count),verts=new Float32Array(buf.buffer,buf.byteOffset+offset,d.vc*12);
  if(source.p.length!==d.vc*3||source.ii.length!==idx.length||ranges.length!==8||idx.some((v,i)=>v!==source.ii[i]))throw Error('Mesh layout changed '+JSON.stringify(ranges));
  let masks=[[],[],[],[],[]],selected=0;
  for(let k=0;k<count;k+=3){
    for(let [j,r]of ranges)if(k===j)selected=r;
    masks[selected].push(idx[k],idx[k+2],idx[k+1])
  }
  for(let i=0;i<5;i++){
   let pos=[],n=[],colors=[],ix=[],used=new Map();
   for(let ref of masks[i]){
     let k=ref*12;
     if(!used.has(ref)){
      used.set(ref,pos.length);
      pos.push(V(verts[k],verts[k+1],-verts[k+2]).sub(anchors[i]));
      n.push(V(verts[k+3],verts[k+4],-verts[k+5]));
      colors.push(new T.Color(verts[k+8],verts[k+9],verts[k+10]).convertLinearToSRGB())
     }
     ix.push(used.get(ref))
   }
   out(['Cockpit shell','Pedal L','Pedal R','Throttle','Control column'][i],pos,n,colors,ix)
  }
 }
 offset+=d.vc*48+d.sub.reduce((s,a)=>s+a.count*4,0);
}
let positions=[],normals=[],colors=[],indices=[];
function emit(name,style=1,length=1){
 if(length!==1)for(let p of positions)p.z/=length;
 if(length!==1)for(let n of normals)n.z*=length,n.normalize();
 out(name,positions,normals,colors,indices,style);positions=[];normals=[];colors=[];indices=[];
}
function surface(rings,sides,evalPt,col,flip=false){
 const start=positions.length;
 for(let i=0;i<=rings;i++)for(let j=0;j<sides;j++){
  let a=i/rings,b=j*PI*2/sides;
  let [p,k=1]=evalPt(a,b,i,j);
  positions.push(p);colors.push(C(col).convertLinearToSRGB().multiplyScalar(k))
 }
 for(let i=0;i<=rings;i++)for(let j=0;j<sides;j++){
  let a=start+i*sides+j,b=a+(j+1===sides?1-sides:1),c=a+sides,d=b+sides;
  if(i<rings)indices.push(...(flip?[a,c,b,b,c,d]:[a,b,c,b,d,c]));
  let u=sub(positions[b],positions[j===0?a+sides-1:a-1]),v=sub(positions[i===rings?a:c],positions[i===0?a:a-sides]);
  normals.push(u.cross(v).normalize().multiplyScalar(flip?-1:1));
 }
}
function rope(list,r,col,seg=10,steps=list.length*3,wrinkle=0){
 let spline=new T.CatmullRomCurve3(list.map(A)),basis=null,base,side;
 surface(steps,seg,(t,p,i,j)=>{
  if(!j){
   let dir=spline.getTangent(t);
   base=spline.getPoint(t);
   if(!basis)basis=abs(dir.x)<.87?X.clone():up.clone();
   basis.sub(dir.clone().multiplyScalar(basis.dot(dir))).normalize();
   side=dir.clone().cross(basis);
  }
  let k=typeof r==='function'?r(t):r;
  let fold=wrinkle*(.6*sin(71*t+sin(p*2))+.38*sin(39*t-p));
  let point=base.clone().addScaledVector(basis,k*(1+fold)*cos(p)).addScaledVector(side,k*(1+fold)*sin(p));
  return [point,1+fold*.92-.037*(1-cos(p))];
 },col);
}
function oval(x,y,z,a,b,c,tone,n=16){
 surface(Math.floor(n*.57),n,(t,p)=>{
   let q=(t*.998-.499)*PI;
   return [V(x+cos(p)*a*cos(q),y+sin(p)*b*cos(q),z+c*sin(q)) , .94+.05*sin(p)];
 },tone)
}
function band(list,start,end,r,c,n=6){
 const path=new T.CatmullRomCurve3(list.map(A));
 rope(Array.from({length:n},(_,j)=>path.getPoint(start+(end-start)*j/(n-1))),r,c,5,n);
}
function ring(c,rx,ry,r,col,tilt=0){
 rope(Array.from({length:25},(_,j)=>add(c,[rx*cos(j*PI/12),ry*sin(j*PI/12),tilt*cos(j*PI/12)])),r,col,7,27)
}
function taper(t){return .09+.91*sqrt(min(1,t/.09,(1-t)/.12))}
const leather=0x986445,dark=0x5a3625,light=0xbe8860,stitch=0xd3a274,uniform=0xb8a177;
// A single extracted surface for the gloved hand. All construction below
// is in mm in the grip frame: X through the metacarpals, Y along the row
// of fingers, Z toward the front of the aeroplane. No joint-cap meshes.
const clamp=(x,a=0,b=1)=>min(b,max(a,x));
const pulse=(x,c,w)=>Math.exp(-pow((x-c)/w,2));
const smooth=x=>clamp(x)*clamp(x)*(3-2*clamp(x));
function glove(left,bare=false){
 const step=bare?3.6:1.86,nx=bare?50:90,ny=bare?49:92,nz=bare?64:126,o=[-62,-76,-157],sl=nx*ny;
 const data=new Float32Array(nx*ny*nz).fill(100);
 const map=(x,y,z)=>(left?V(y,x,z):V(x,y,z)).multiplyScalar(.001);
 const merge=(a,b,k)=>min(a,b)-.25*k*pow(max(0,1-abs(a-b)/k),2);
 // Metacarpal fan and flared wrist. The little-finger side is lower and
 // the heel of the hand blends up into the thumb, leaving room for the grip.
 const stations=[
  [-139,35,-1,20,21],[-133,35,-1,31,34],[-126,34,-1,40,42],[-119,34,-1,42,44],
  [-103,32,-1,39,40],[-92,30,-1,36,37],[-78,28,0,34,34],[-65,25,0,32,34],
  [-52,21,0,32,39],[-40,21,1,32,43],[-29,23,2,26,44],[-18,29,2,21,45],
  [-7,32,3,17,45],[6,32,4,15,42],[14,31,4,12,37],[21,27,6,8,31],[27,26,5,4,22]
 ];
 if(bare)stations.splice(0,7,[-101,29,0,19,26],[-92,28,0,23,30],[-74,26,0,26,31]);
 function row(z){
  let i=1;while(i<stations.length-1&&stations[i][0]<z)i++;
  let a=stations[i-1],b=stations[i],f=clamp((z-a[0])/(b[0]-a[0]));
  return a.map((v,j)=>v+(b[j]-v)*f);
 }
 for(let iz=0;iz<nz;iz++){
  let z=o[2]+step*iz,[,xc,yc,w,h]=row(z);
  for(let iy=0;iy<ny;iy++)for(let ix=0;ix<nx;ix++){
    let x=o[0]+step*ix,y=o[1]+step*iy,angle=Math.atan2((y-yc)/h,(x-xc)/w);
    let u=(x-xc)/w,v=(y-yc)/h;
    let radius=(pow(pow(abs(u),2.35)+pow(abs(v),2.35),1/2.35)-1)*w;
    let fold=bare?0:(1.21*sin(z*.48+1.65*sin(3*angle))+.86*sin(z*.79+2.3*cos(2*angle)))*pulse(z,-89,25);
    let extensor=1.36*cos((y-.11*z)*.33)*pulse(z,-22,29)*smooth((x-26)/12);
    let end=max(z-27,(bare?-101:-139)-z);
    data[iz*sl+iy*nx+ix]=max(radius+fold-extensor,end);
  }
 }
 // Variable radii at MCP, PIP, DIP and fingertip. The thumb crosses the
 // edge of the palm and bears on the side of the control, not on a fist cap.
 function digit(path,web){
  let curve=new T.CatmullRomCurve3(path.map(q=>V(...q.slice(0,3))));
  let last=null,r0=0;
  for(let k=0;k<=(path.length-1)*3;k++){
   let t=k/3,j=min(path.length-2,Math.floor(t)),r=path[j][3]+(path[j+1][3]-path[j][3])*(t-j);
   let p=curve.getPoint(t/(path.length-1));
   if(k!==0){
    let dir=sub(p,last),inv=1/dir.lengthSq();
    const box=(v,key)=>[max(0,Math.floor((min(last[key],p[key])-o[v]-24)/step)),Math.ceil((max(last[key],p[key])-o[v]+24)/step)];
    let [x0,x1]=box(0,'x'),[y0,y1]=box(1,'y'),[z0,z1]=box(2,'z');
    for(let iz=z0;iz<=min(nz-1,z1);iz++)for(let iy=y0;iy<=min(ny-1,y1);iy++)for(let ix=x0;ix<=min(nx-1,x1);ix++){
     let dx=o[0]+step*ix-last.x,dy=o[1]+step*iy-last.y,dz=o[2]+step*iz-last.z;
     let f=clamp((dx*dir.x+dy*dir.y+dz*dir.z)*inv);
     let dist=sqrt((dx-dir.x*f)**2+(dy-dir.y*f)**2+(dz-dir.z*f)**2)-r0-(r-r0)*f;
     let at=iz*sl+iy*nx+ix;
     data[at]=merge(data[at],dist,web*(1-smooth((t-.44)/1.13))+.48);
    }
   }
   last=p;r0=r;
  }
 }
 for(let j=0;j<4;j++){
  let y=[34,12.2,-9.25,-28.6][j],s=[1,1.025,.941,.85][j]*(bare?.92:.953),a=[0,2.5,.15,-3.6][j],b=[0,1,0,-4][j];
  if(!left&&!bare){
   // The index slips down the *front* of the grip towards the trigger.
   // Each phalanx is lower on the far side. The other digits close in a
   // staggered spiral under it, leaving a diagonal web beneath the thumb.
   digit([[32,y*.91,-16,11.95*s],[34-.98*j,y+3,3,11.52*s],[28,y+1,19+a,10.59*s],
    [13,y-4.7,29+a,10.25*s],[-4,y-10,28.75+a,9.71*s],[-19,y-15,22+b,9.23*s],
    [-26,y-18,9,8.82*s],[-26,y-19,-3.1-b,8.56*s],[-22,y-19,-12-b*2,7.61*s]],4.3);
   continue;
  }
  digit([[32,y*.88,-13,12.3*s],[35,y,4,11.5*s],[30,y,20+a,11.35*s],
    [14,y+1.15,30+a,10.42*s],[-3,y+1.18,30.2+a,10*s],[-20,y+.32,24+b,9.65*s],
    [-27.4,y,12,9.6*s],[-28.2,y-1,1-b,8.9*s],[-25.2,y-2,-10-b*2,8.1*s]],5.2);
 }
 if(left&&bare)digit([[24,19,-52,17],[5,23,-40,16],[-13,29,-29,14],[-27,27,-16,12.5],[-32,20,-5,11],[-29,14,6,10.4]],7.2);
 else if(left)digit([[24,19,-52,17],[5,25,-43,16],[-13,37,-35,14],[-24,43,-24,12.5],[-27,48,-6,11],[-23,50,8,10.4]],7.2);
 else if(!bare)digit([[24,13,-52,18.3],[4,17,-41,17.2],[-13,23,-33,16],[-22,33,-25,14.4],[-23,45,-14,13.1],[-19,55,-5,11.5],[-11,60,2,10.1]],7);
 else digit([[23,19,-51,18],[2,18,-45,16.8],[-13,21,-38,15.6],[-23,32,-31,14.8],[-24,44,-21,13.1],[-20,52,-8,11.8],[-15,55,5,10.3]],7.3);
 // Negative folds separate the finger gussets. The inter-finger web stays
 // joined under the palm, with daylight between the bent distal pads.
 if(!bare){
   for(let iz=0;iz<nz;iz++)for(let iy=0;iy<ny;iy++)for(let ix=0;ix<nx;ix++){
    let x=o[0]+step*ix,y=o[1]+step*iy,z=o[2]+step*iz;
    if(x<1||z< -16)continue;
    let f=left?1.1*smooth(z/20):3-11*smooth((35-x)/35);
    let margin=max(0,-z-6,x*-1+4);
    let cut=1.39-min(...[23.2,1.4,-19.1].map(line=>abs(y-line-f)))-.41*margin;
    let j=iz*sl+iy*nx+ix;
    data[j]=max(data[j],cut);
   }
 }
 // Extract a welded surface net. Every cell has a single vertex shared
 // across dorsal skin, web spaces, creases and all three finger segments.
 let refs=new Int32Array(data.length).fill(-1),axes=[1,nx,sl],corners=[0,1,nx,nx+1,sl,sl+1,sl+nx,sl+nx+1];
 for(let z=1;z<nz-2;z++)for(let y=1;y<ny-2;y++)for(let x=1;x<nx-2;x++){
  let id=x+y*nx+z*sl,mask=0;
  for(let c=0;c<8;c++)if(data[id+corners[c]]<0)mask|=1<<c;
  if(mask===0||mask===255)continue;
  let v=[0,0,0],normal=[0,0,0],count=0;
  for(let c=0;c<8;c++){
    let at=id+corners[c];
    for(let a=0;a<3;a++){
     let d=axes[a];normal[a]+=data[at+d]-data[at-d];
     if((c>>a)&1||data[at]<0===data[at+d]<0)continue;
     let t=data[at]/(data[at]-data[at+d]);
     count++;v[0]+=c&1;v[1]+=(c>>1)&1;v[2]+=(c>>2)&1;v[a]+=t;
    }
  }
  let px=o[0]+(x+v[0]/count)*step,py=o[1]+(y+v[1]/count)*step,pz=o[2]+(z+v[2]/count)*step;
  const unit=V(...normal).normalize();
  let occlusion=0;
  for(let r of [3,6,10]){
    let qx=Math.round(x+unit.x*r),qy=Math.round(y+unit.y*r),qz=Math.round(z+unit.z*r);
    if(qx<0||qx>=nx||qy<0||qy>=ny||qz<0||qz>=nz)continue;
    occlusion+=clamp(1-data[qx+qy*nx+qz*sl]/(r*step)-.12)*.141;
  }
  let folds=.29*sin(py*.68+1.38*cos(px*.27)+pz*.082)+.21*sin(.88*pz+.81*cos(py*.43)+.07*px);
  let fold=bare?0:folds*(pulse(px,-21,18)*pulse(py,31,15)+pulse(pz,-53,22));
  refs[id]=positions.length;positions.push(map(px+fold*unit.x,py+fold*unit.y,pz+fold*unit.z));normals.push(map(...normal).normalize());
  let creases=pulse(pz,14,22)*pow(.5+.5*cos((py-1.2)*.295),5)*smooth((abs(px)-9)/21);
  let gusset=left||bare?0:pulse(px+.87*(py-13),0,1.36)*pulse(py,26,13)*pulse(pz,-43,13);
  let tone=.96+.047*sin(.14*pz+.06*py)+.022*cos(.38*pz+.15*px)-.20*creases-occlusion+.091*fold-.27*gusset;
  if(!bare&&!left){
    let b=positions.at(-1),a=smooth((pz+75)/45);
    b.z-=.305*b.y*a-.004;
    let thenar=pulse(px,-18,13)*pulse(py,47,16);
    b.y+=.118*b.x*a-.012+.005*thenar;
    b.x-=.0055*thenar+.017*smooth((py-36)/19)*smooth((4-px)/8);
    const ridge=pulse(px+17,1,15)*pulse(py,41,13);
    tone-=ridge*(.072+.127*pow(.5+.5*cos(py*1.07-.43*px),5));
  }
  tone+=.41*pulse(pz,-117,1.25)+.29*pulse(pz,-74,1.26)-.32*pulse(pz,-77,1.46)-.29*pulse(pz,-90,1.24);
  colors.push(C(pz< -69?0x744528:0x94603c).convertLinearToSRGB().multiplyScalar(tone));
  if(bare){
    let b=positions.at(-1),q=Math.hypot(px,pz),delta=(left?9.6:5.7)*smooth((pz+78)/53);
    let extend=delta/max(1,q);
    if(left)b.y*=1+extend;else b.x*=1+extend;
    b.z*=1+extend;
    if(left){
      let clasp=smooth((pz+68)/45),curl=clasp*smooth((8-px)/38);
      b.x*=1-.14*clasp-.16*curl;
      b.z*=1-.45*curl-.18*clasp*smooth((abs(py)-12)/21);
      b.y*=1-.34*clasp*smooth((abs(py)-12)/21);
    }
    colors[colors.length-1]=C(0xffffff).multiplyScalar(min(1,1.04*tone));
  }
  for(let a=0;a<3;a++){
   let d=axes[a];if((data[id]<0)===(data[id+d]<0))continue;
   let r=axes[(a+1)%3],s=axes[(a+2)%3];
   let i=refs[id],j=refs[id-r],k=refs[id-r-s],l=refs[id-s];if(min(i,j,k,l)<0)continue;
   if((data[id]<0)!==left)indices.push(i,j,k,i,k,l);else indices.push(i,k,j,i,l,k);
  }
 }
 if(bare){emit(left?'Left palm':'Right palm',3);return;}
 function shell(z,p){
  let [,xc,yc,w,h]=row(z),scale=pow(pow(abs(cos(p)),2.35)+pow(abs(sin(p)),2.35),-1/2.35);
  return map(xc+cos(p)*(w*scale+1),yc+sin(p)*(h*scale+1),z)
 }
 for(let a of [-.69,-.18,.3,.77]){
  let seam=Array.from({length:27},(_,j)=>shell(-68+j*2.64,a+.04*sin(j*.21)));
  if(!left)for(let b of seam){let a=smooth((b.z*1000+75)/45);b.z-=.305*b.y*a-.004;b.y+=.118*b.x*a-.012}
  rope(seam,.00067,0x674128,5,28);for(let j=0;j<25;j+=2)rope([seam[j],seam[j+1]],.00076,0xb88c65,5,2)
 }
 emit(left?'Throttle glove':'Column glove',2);
}
glove(true);glove(false);
glove(true,true);glove(false,true);
fs.writeFileSync(base+'TrainerGrip.bytes',Buffer.concat(chunks.splice(-2,2)));
// Each trouser leg is one continuous bent loft. The front panel is stretched
// across the knee, darted behind it and loosely gathered at the boot top.
for(let s of [-1,1]){
 const id=s<0?' L':' R';
 function sleeve(t,p){
  let w=.058+.009*pulse(t,.28,.19)-.024*smooth((t-.34)/.68)-.013*smooth((t-.813)/.186);
  let tension=sin(PI*5*t+1.8*cos(p+.36))+sin(PI*11.3*t+.7*cos(3*p-.23)+1.8*cos(p+1.1));
  let fold=(.0017+.0022*pulse(t,.22,.24)+.0013*pulse(t,.78,.12))*tension;
  let bias=.04*cos(3*p+2.9*t)+.026*sin(6*p-6*t)+.028*cos(2*p+3*t);
  let k=w*(1+bias)+fold+.0011*sin(34*t+4.6*sin(p));
  return [V(cos(p)*k,sin(p)*k*.936+.0034*sin(PI*t),t*.265),.934+fold*13+.04*sin(p)+.029*cos(49*t+3*p)];
 }
 surface(62,35,sleeve,0xb9a57e);
 for(let a of [0,.055,PI-.04,PI+.036]){
  rope(Array.from({length:50},(_,i)=>sleeve(i/49,a+.21*s*i/49)[0]),.0011,a===0||a>PI?0x796046:0xd2ba87,6,50);
 }
 for(let [t,r,col]of [[.7,.001,0x775a3f],[.72,.001,0xe6c490],[.831,.0012,0x7a6443]]){
   rope(Array.from({length:33},(_,i)=>sleeve(t,PI*i/16)[0]),r,col,6,34)
 }
 let button=sleeve(.764,1.29)[0];oval(...button.toArray(),.005,.002,.005,0x6b4e33,12);
 emit('Sleeve'+id,1,.265);
 // Garment-axis stations mapped to anatomical landmarks in the rest pose.
 const path=new T.CatmullRomCurve3([[.098,.388,-1.521],[.105,.425,-1.39],[.12,.46,-1.259],[.136,.484,-1.174],[.141,.482,-1.137],[.145,.464,-1.101],[.145,.43,-1.068],[.146,.363,-1.021],[.145,.30,-.996],[.145,.248,-.98]].map(([x,y,z])=>V(s*x,y,z)));
 function leg(t,p){
  const axis=path.getTangent(t),origin=path.getPoint(t),side=V(1,0,0),out=axis.clone().cross(side).normalize();
  side.copy(out).cross(axis).normalize();
  let kneecap=pulse(t,.483,.125),below=pulse(t,.74,.092),outer=pow(max(0,sin(p)),1.7);
  let width=.078-.029*t+.006*pulse(t,.205,.12)-.0045*pulse(t,.365,.08)+.004*below;
  let depth=width+.007*pulse(t,.22,.18)+.011*kneecap*outer+.006*below;
  let slack=(.65+.6*(1-outer))*(1-.76*kneecap*outer);
  let wrinkle=.0023*sin(42*t+1.7*sin(2*p)+.68*sin(5*p))+.0015*cos(7*p-22*t);
  for(let [a,b,c,w]of [[.18,.046,2,.010],[.25,-.043,1,.018],[.326,.032,.1,.012],[.382,.026,1,.008],[.59,.061,2,.011],[.66,.05,1,.012],[.89,.035,1,.015]]){
   let delta=t-a-b*sin(p+c)-.008*cos(3*p+c);
   wrinkle+=.0045*(pulse(delta,0,w)-.69*pulse(delta,w*1.59,w*1.03));
  }
  let q=slack*wrinkle;
  let lateral=.0048*s*pow(sin(p),2)*pulse(t,.417,.093);
  let at=origin.addScaledVector(side,cos(p)*(width+q)+lateral).addScaledVector(out,sin(p)*(depth+q));
  return [at,.905+q*12+.054*outer-.102*below*(1-outer)+.024*cos(7*p+23*t)];
 }
 surface(110,44,leg,0xb6a078);
 for(let a of [.19,.232,PI-.23,PI-.19]){
   let seam=Array.from({length:104},(_,i)=>leg(i/103,a+s*.095*sin(i*.055))[0]);
   rope(seam,.00105,(a===.19||a>PI-.2)?0x796342:0xe0c491,6,106);
 }
 let pocket=(t,p)=>{let v=leg(.105+.18*t,1.067+.875*p)[0];v.y+=.002;return v};
 for(let p of [0,1])rope(Array.from({length:22},(_,i)=>pocket(i/21,p)),.0015,0x786043,5,22);
 for(let t of [0,.15,1])rope(Array.from({length:22},(_,i)=>pocket(t,i/21)),.0013,0xd3bc8e,6,22);
 emit('Continuous trouser'+id,1);
 // High lace-up shoes. The sole follows the inclined pedal face.
 let boot=(q,p)=>{
  let w=.045+.008*sin(q*PI)+.006*sin(2*q*PI),d=.053+.009*sin(PI*q);
  let shape=sqrt(max(.0004,min(1,q/.121,(1-q)/.11)));
  return [V(w*shape*cos(p),-.073+.223*q,-.095+.035*q-.037*sin(PI*q)+d*shape*sin(p)),.86+.131*q+.031*sin(p*6+q*42)]
 };
 surface(48,30,boot,0x65422c,true);
 for(let t of [.772,.795,.816]){
  let cap=Array.from({length:27},(_,i)=>{let p=boot(t,PI+i*PI/26)[0];p.z-=.0017;return p});
  rope(cap,.00135,t===.795?0x936f4c:0x412915,5,28);
 }
 oval(0,.007,-.128,.054,.069,.064,0x63432f);
 for(let j=0;j<5;j++){
   let y=.036+j*.011,z=boot((y+.073)/.223,PI*1.5)[0].z-.002;
   for(let u of [-1,1]){
    oval(u*.022,y,z,.0046,.0046,.002,0x8e7a55,8);
    rope([[u*.022,y,z],[0,y+.005,z-.005],[-u*.022,y+.011,z+.003]],.0022,0x302619,6,8);
   }
 }
 for(let u of [-1,1]){
  let edge=Array.from({length:16},(_,i)=>boot(.08+i*.056,u<0?PI*.94:.18)[0]);
  rope(edge,.0033,0x261f1c,6,22)
 }
 emit('Boot'+id,2)
}
// Pedestal boot and quadrant retain the original moving handles.
surface(42,30,(t,p)=>{let k=.061-.04*t+.005*cos(30*t);return [V(k*cos(p),.171+.107*t,-1.106+k*sin(p)),.85+.14*cos(30*t)]},0x282723,true);
oval(-.244,.555,-1.197,.029,.039,.047,0x3b4140);
emit('Column boot',0);
// Trigger cap, safety collar, and heel rests.
// Bakelite switch housing, inset release button, separate forward trigger.
surface(18,30,(t,p)=>{
 let radius=.017+.0075*smooth(t*3)-.003*smooth((t-.78)*5);
 let bias=pow(abs(cos(p)),.75)*Math.sign(cos(p)),front=pow(abs(sin(p)),.77)*Math.sign(sin(p));
 return [V(radius*bias,.344+.033*t+.002*front,.019-.005*t+radius*front),.86+.08*t]
},0x1e2223,true);
surface(7,30,(t,p)=>[V(.021*(1-t*.998)*cos(p),.377+.002*sin(p)*(1-t),.014+.021*(1-t*.998)*sin(p))],0x202426,true);
oval(-.004,.379,.010,.010,.005,.010,0xb13924);
rope([[-.014,.348,.035],[-.016,.343,.041],[-.017,.323,.044]],.0043,0x7e2b19,9,11);
for(let side of [-1,1])oval(.014*side,.378,.022,.0027,.0017,.0027,0x958f7d,10);
for(let j=0;j<9;j++){
 let y=.274+j*.01;rope(Array.from({length:20},(_,i)=>V(.0175*cos(i*PI*2/19),y,.047-(y-.26)*.353+.0175*sin(i*PI*2/19))),.0015,0x333230,6,21);
}
emit('Grip binding',0);
let h=Buffer.alloc(4);h.writeUInt32LE(chunks.length);fs.writeFileSync(base+'SeatPilot.bin',Buffer.concat([h,...chunks]));
