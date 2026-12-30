// Essex class fast fleet carriers in Pacific service, April 1945.
// All dimensions in metres. The sea surface is Y=0 and the bow points to -Z.
import * as T from 'three';
import {NavalRig} from './airNavalRig.js'
const ships = {
  hornet:[12,'Hornet','33/3A'], hancock:[19,'Hancock','32/3A'],
  bennington:[20,'Bennington','32/17A'], essex:[9,'Essex','21'],
  bunkerhill:[17,'Bunker Hill','21'], yorktown:[10,'Yorktown','33/10A'],
  intrepid:[11,'Intrepid','22']
};
export function carrier(id) {
 if(!ships[id])throw new Error('Unknown Essex class carrier '+id);
 const [cv,title,scheme]=ships[id],long=cv===19;
 const ship=new T.Group();ship.name='USS '+title+' (CV-'+cv+')';
 ship.userData={flightDeck:17.2,bow:long?'long':'short',measure:scheme};
 const pi=Math.PI,tau=2*pi,sides=[-1,1], V=(x,y,z)=>new T.Vector3(x,y,z), axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin,abs=Math.abs,mix=(a,b,t)=>a+(b-a)*t;
 const mono=scheme==='21',grey=mono?0x465c71:0x82919a,edge=mono?0x718290:0xa0aeb2,steel=mono?0x3e5265:0x606f7a;
 const dark=0x344150,light=0xc3c4bc,shadow=0x242b35,black=0x151b24,glass=0x213d4c,canvas=0xafa18f,ochre=0x917d5c,rust=0x824332,brass=0xb9975b;
 const D=17.2,front=long?-135.33:-132.89,stern=-front,fd=long?-126.5:-131.4,ad=long?133.8:131.36;
 let seed=cv*531; const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 let side=1;
 function texture(kind){
   const c=document.createElement('canvas'), w=c.width=[512,2048,512][kind],h=c.height=[512,512,4096][kind],g=c.getContext('2d');
   const rect=(x,y,u,v,col)=>{g.fillStyle=col;g.fillRect(x,y,u,v)};
   const line=(x,y,u,v,col,r=1)=>{g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.strokeStyle=col;g.lineWidth=r;g.stroke()};
   const polygon=(points,col)=>{g.beginPath();points.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.closePath();g.fillStyle=col;g.fill()};
   if(kind===0){
      rect(0,0,w,h,'#ebeeee');
      for(let i=0;i<512;i+=128){
        rect(0,i,w,1.4,'#959ea3');rect(0,i+2,w,1.2,'#fcfcf4');
        for(let j=0;j<512;j+=15)rect(j,i+5,1.7,1.7,'#a4abb0');
        for(let j=i%256;j<w;j+=256)rect(j,i,1,128,'#959ea3');
      }
      for(let i=0;i<95;i++)rect(rand()*w,rand()*h,rand()*4,30*rand(),'#67554115');
   }else if(kind===1){
      // Separate port and starboard banks, including paint break and a six-foot hull identifier.
      for(let n=0;n<2;n++){
        g.save();g.translate(0,n*256);g.beginPath();g.rect(0,0,w,256);g.clip();
        rect(0,0,w,256,mono?'#44596f':'#94a4af');
        if(scheme==='22'){rect(0,72,w,88,'#415669')}else if(!mono){
          const dim=scheme.startsWith('33')?'#495c6c':'#283547',mid='#687e90',bright='#c0cbce';
          const shift=scheme.includes('17A')?90:scheme.includes('10')?-84:0;
          if(n)g.translate(101,0);
          polygon([[-240,0],[110,0],[321,156],[-240,156]],mid);
          polygon([[2,145],[355+shift,-15],[469+shift,-15],[346,145]],dim);
          polygon([[528,153],[580,92],[483,16],[724,16],[842,85],[672,146]],bright);
          polygon([[543+shift,145],[732,34],[900,17],[1013,73],[925,145]],dim);
          polygon([[872+shift,143],[1095+shift,13],[1281,8],[1257,57],[1094,79],[1182,151]],mid);
          polygon([[1569,145],[1344+shift,26],[1623+shift,16],[1743,147]],dim);
          polygon([[1497,145],[1788,0],[2076,25],[1963,94],[1719,145]],mid);
          if(scheme.includes('17A'))polygon([[944,0],[1278,0],[1224,155],[1052,155]],bright);
          if(n)g.translate(-101,0);
        }
        rect(0,138,w,118,'#27303a');rect(0,151,w,105,'#763831');
        for(let j=7;j<256;j+=15){
          rect(0,j,w,1,'#111a2448');rect(0,j+1,w,.74,'#ededdf43');
          for(let k=j%2*48;k<w;k+=96)rect(k,j,1,15,'#141a2543');
        }
        for(let i=0;i<350;i++){
          const x=rand()*w,y=rand()*122,r=rand()*63+4;
          const grad=g.createLinearGradient(x,y,x,y+r);grad.addColorStop(0,'rgba(83,44,26,'+rand()*.39+')');grad.addColorStop(1,'#78331800');
          rect(x,y,rand()*4+1,r,grad)
        }
        g.font='bold 21px Bahnschrift, sans-serif';g.fillStyle='#dedfd6';g.textAlign='center';g.fillText(String(cv),n?196:1852,93);
        g.restore();
      }
   }else{
     const yy=z=>(z+136)/272*h,xx=x=>(x+17)/34*w;
     rect(0,0,w,h,'#465a6c');
     // Transverse Douglas-fir boards and steel hold-down strips.
     for(let j=0;j<h;j+=2.9){
       rect(0,j,w,2.88,rand()<.5?'rgba(174,155,127,'+rand()*.22+')':'rgba(23,36,55,'+rand()*.41+')');
       rect(0,j,w,.45,'#192331a0');
       for(let x=rand()*49;x<w;x+=90)rect(x,j,.75,2.71,'#10161b99');
     }
     for(let j=0;j<h;j+=45.6){
       rect(0,j,w,3.36,'#313e49');rect(0,j+2.58,w,.78,'#919ca3');
       for(let x=5;x<w;x+=12.33)rect(x,j+.65,2.7,1.65,'#20262e');
     }
     for(let i=0;i<2500;i++){
       let y=rand()*h,x=(rand()+rand()+rand())*140+36;
       line(x,y,x+rand()*4-2,y+rand()*(y>h*.65?100:40),rand()<.64?'#101b2224':'#c2ac8114',rand()*2.8+.22)
     }
     for(let x of [-11.72,-.93,9.34])for(let z=fd+3;z<ad-4;z+=6.43)rect(xx(x)-1.65,yy(z),3.27,30,'#e3dfcdd3');
     for(let z of [-86.76,40.74]){
       let x0=xx(-7.7),y0=yy(z-7.65),a=xx(7.7)-x0,b=yy(z+7.65)-y0;
       g.strokeStyle='#23313d';g.lineWidth=5;g.beginPath();g.roundRect(x0,y0,a,b,19);g.stroke();
       g.strokeStyle='#829299';g.lineWidth=1.6;g.stroke();
       for(let i of [0,1])line(x0+7,y0+8+i*(b-16),x0+a-7,y0+b-8-i*(b-16),'#e1decdbe',3.3);
     }
     for(let [z,a] of [[fd+10.3,0],[ad-10.3,pi]]){
       g.save();g.translate(xx(-1.4),yy(z));g.rotate(a);g.font='700 244px Bahnschrift,Arial';g.textAlign='center';g.textBaseline='middle';
       g.fillStyle='#14212dd8';g.fillText(String(cv),0,9,300);g.restore();
     }
     for(let z of [ad-2.2,fd+2.2])rect(xx(-13.22),yy(z),xx(13.22)-xx(-13.22),3.84,'#ccc8b8c6');
     for(let i=0;i<3500;i++)rect(rand()*w,rand()*h,rand()*9,rand()*2.4,'#c3b39132');
   }
   const pixels=g.getImageData(0,0,w,h),data=pixels.data;
   for(let i=0;i<data.length;i+=4){let v=(rand()-.5)*(kind===2?24:15);data[i]+=v;data[i+1]+=v;data[i+2]+=v}g.putImageData(pixels,0,0);
   const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.wrapS=map.wrapT=kind===0?T.RepeatWrapping:T.ClampToEdgeWrapping;map.anisotropy=8;
   return map;
 }
 const maps=[texture(0),texture(1),texture(2),null,null],names=['舰岛及机械','水线和舰体涂装','直通飞行甲板','索具与火炮','舰桥观察窗'];
 const mats=maps.map((m,i)=>new T.MeshStandardMaterial({
   name:names[i],vertexColors:true,map:m,metalness:[.18,.2,.06,.49,.12][i],roughness:[.62,.61,.82,.44,.19][i],bumpMap:m,bumpScale:[.075,.09,.052,0,0][i],side:i===1?T.DoubleSide:T.FrontSide
 }));

 class Batch{
   constructor(){this.ps=[];this.ns=[];this.cs=[];this.uvs=[];this.ix=[]}
   finish(i){
     if(!this.ix.length)return;
     const g=new T.BufferGeometry();
     for(const [key,array,size] of [['position',this.ps,3],['normal',this.ns,3],['color',this.cs,3],['uv',this.uvs,2]])g.setAttribute(key,new T.Float32BufferAttribute(array,size));
     g.setIndex(this.ix);
     const m=new T.Mesh(g,mats[i]);m.receiveShadow=true;m.castShadow=i!==4;m.name=names[i];ship.add(m);
     this.ps=this.ns=this.uvs=this.cs=this.ix=null;
   }
 }
 const batches=mats.map(()=>new Batch()),colorCache=new Map(),geoCache=new Map();
 const rig=new NavalRig(batches,mats,[15.64,29.72,-29.35],rod)
 let mat=new T.Matrix4();
 function frame(x,y,z,angle,fn){const old=mat;mat=old.clone().multiply(new T.Matrix4().makeRotationY(angle).setPosition(x,y,z));fn();mat=old}
 function put(g,col,x,y,z,sx=1,sy=1,sz=1,rot=null,k=0){
   let c=colorCache.get(col);if(!c){c=new T.Color(col);colorCache.set(col,c)}
   const m=new T.Matrix4().makeScale(sx,sy,sz);
   if(rot)m.premultiply(rot.isQuaternion?new T.Matrix4().makeRotationFromQuaternion(rot):new T.Matrix4().makeRotationFromEuler(new T.Euler(...rot)));
   m.setPosition(x,y,z);m.premultiply(mat);
   const nMat=new T.Matrix3().getNormalMatrix(m);
   const b=batches[k],a=g.attributes, offset=b.ps.length/3, p=V(0,0,0),n=V(0,0,0);
   for(let i=0;i<a.position.count;i++){
     p.fromBufferAttribute(a.position,i).applyMatrix4(m);n.fromBufferAttribute(a.normal,i).applyMatrix3(nMat).normalize();
     b.ps.push(p.x,p.y,p.z);b.ns.push(n.x,n.y,n.z);b.cs.push(c.r,c.g,c.b);
     if(k===2)b.uvs.push((p.x+17)/34,(136-p.z)/272);
     else if(k===1)b.uvs.push((136-side*p.z)/272,1-(144-p.y*8+(side<0?256:0))/512);
     else if(abs(n.y)>.71)b.uvs.push((p.x+.4*p.y)/8,p.z/8);
     else if(abs(n.x)>.71)b.uvs.push(p.z/8,p.y/8);
     else b.uvs.push(p.x/8,p.y/8);
   }
   if(g.index){for(const i of g.index.array)b.ix.push(i+offset)}
   else for(let i=0;i<a.position.count;i++)b.ix.push(i+offset);
 }
 function geo(id,fn){if(!geoCache.has(id))geoCache.set(id,fn());return geoCache.get(id)}
 function box(c,x,y,z,w,h,d,r=null,k=0){put(geo('box',()=>new T.BoxGeometry()),c,x,y,z,w,h,d,r,k)}
 function cyl(c,x,y,z,r,h,n=16,r2=r,k=0){
   const ratio=r2/r;
   put(geo('c'+n+'_'+ratio,()=>new T.CylinderGeometry(ratio,1,1,n)),c,x,y,z,r,h,r,null,k);
 }
 function oval(c,x,y,z,w,h,d,n=12,k=0,r=null){put(geo('o'+n,()=>new T.SphereGeometry(1,n,Math.max(4,n>>1))),c,x,y,z,w,h,d,r,k)}
 function rod(c,a,b,r=.04,n=6,r2=r,k=3){
   const p=V(...a),q=V(...b).sub(p),l=q.length(); if(l<.00001)return;
   const ratio=r2/r,rot=new T.Quaternion().setFromUnitVectors(axis,q.clone().normalize());
   p.addScaledVector(q,.5);put(geo('r'+n+'_'+ratio,()=>new T.CylinderGeometry(ratio,1,1,n,1,n<8)),c,p.x,p.y,p.z,r,l,r,rot,k);
 }
 function curve(c,pts,r=.04,n=6){for(let i=1;i<pts.length;i++)rod(c,pts[i-1],pts[i],r,n)}
 function wire(a,b,sag=.65,r=.035,n=9,col=shadow){
   const pts=[];for(let i=0;i<=n;i++){const t=i/n;pts.push([mix(a[0],b[0],t),mix(a[1],b[1],t)-4*t*(1-t)*sag,mix(a[2],b[2],t)])}curve(col,pts,r,5)
 }
 function mesh(c,pos,ix,k=0){
   const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setIndex(ix);g.computeVertexNormals();
   put(g,c,0,0,0,1,1,1,null,k);
 }
 function quad(c,a,b,d,e,k=0){mesh(c,[...a,...b,...d,...e],[0,1,2,0,2,3],k)}
 // Clockwise around the footprint in X,Z, as seen from above. Separate faces keep crisp edges.
 function loft(c,bottom,top,k=0){
   let n=bottom.length;const points=top.map(p=>new T.Vector2(p[0],p[2]));
   let sign=T.ShapeUtils.area(points)>0;
   for(let i=0;i<n;i++){const j=(i+1)%n;
     if(sign)quad(c,bottom[i],top[i],top[j],bottom[j],k);
     else quad(c,bottom[i],bottom[j],top[j],top[i],k)
   }
   let ix=T.ShapeUtils.triangulateShape(points,[]).flat();
   mesh(c,top.flat(),ix.slice().reverse(),k);mesh(c,bottom.flat(),ix,k);
 }
 function plate(c,points,y0,y1,s=1,dx=0,dz=0,k=0){loft(c,points.map(([x,z])=>[x,y0,z]),points.map(([x,z])=>[x*s+dx,y1,z*s+dz]),k)}
 function beveled(c,x,z,w,d,y0,y1,r,s=1){
   let l=x-w/2,h=x+w/2,a=z-d/2,b=z+d/2;
   plate(c,[[l+r,a],[h-r,a],[h,a+r],[h,b-r],[h-r,b],[l+r,b],[l,b-r],[l,a+r]],y0,y1,s,x*(1-s),z*(1-s));
 }
 function rail(pts,h=.86,t=.043){
   for(let p of pts)rod(steel,p,[p[0],p[1]+h,p[2]],t,5);
   for(let v of [.48,1])curve(v===1?edge:steel,pts.map(p=>[p[0],p[1]+h*v,p[2]]),v===1?t*.92:t*.57,5);
 }
 function hoop(x,y,z,r,h=.8,n=14,start=0,end=tau){
   let pts=[];for(let i=0;i<=n;i++){const a=mix(start,end,i/n);pts.push([x+r*sin(a),y,z+r*cos(a)])}rail(pts,h,.038)
 }

 function hull(){
   // Stations: longitudinal offset, half breadth at weather deck,
   // freeboard, waterline breadth, waterline offset and keel height.
   const stations=[
    [front,0,11.96,0,-124.95,-8.24],
    [front+1.72,2.32,11.76,.81,-122.61,-8.53],
    [-126.77,long?5.38:4.28,11.44,1.61,-120.09,-8.62],
    [-119.4,6.87,11.18,2.93,-115.82,-8.76],
    [-110.42,8.61,10.78,4.68,-108.87,-8.78],
    [-99.85,10.31,10.55,6.92,-99.85,-8.78],
    [-91.84,11.08,10.42,8.61,-91.84,-8.78],
    [-80.71,12.02,10.21,10.14,-80.71,-8.78],
    [-73.98,12.41,10.19,10.93,-73.98,-8.78],
    [-73.81,12.41,8.99,10.94,-73.81,-8.78],
    [-55.61,13.52,8.99,12.87,-55.61,-8.78],
    [-40.2,14.11,8.99,13.85,-40.2,-8.78],
    [-23,14.25,8.99,14.17,-23,-8.78],
    [24,14.25,8.99,14.17,24,-8.78],
    [45,14.25,8.99,14.11,45,-8.78],
    [63.73,14.09,8.99,13.57,63.73,-8.75],
    [74,13.83,8.99,12.83,74,-8.26],
    [88,13.12,8.99,11.37,88,-7.14],
    [99,12.11,8.99,9.82,99,-5.99],
    [110,11.01,9.03,8.18,110,-4.47],
    [118,9.22,9.07,6.22,118,-3.23],
    [126.35,8.14,9.09,3.42,123.9,-1.79],
    [stern-2.38,7.71,9.12,1.64,124.67,-1.34],
    [stern,6.33,9.14,0,124.95,-1.02]
   ];
   for(let s of sides){
     side=s;let pos=[],ix=[],n=11;
     for(let j=0;j<stations.length;j++){
       const [z,w,y,r,m,d]=stations[j];
       let shape=[
         [s*w,y,z],[s*w*.99,y-.25,mix(z,m,.05)],
         [s*mix(w,r,.44),y*.71,mix(z,m,.45)],[s*mix(w,r,.89),y*.34,mix(z,m,.9)],
         [s*r,0,m],[s*r*.997,d*.32,m],[s*r*.987,d*.62,m+.09],
         [s*r*.946,d*.81,m+.2],[s*r*.833,d*.958,m+.31],[s*r*.59,d,m+.36],[0,d,m+.46]
       ];
       for(let i=0;i<n;i++) {
         pos.push(...shape[i]);if(i<n-1&&j<stations.length-1){let a=j*n+i;ix.push(a,a+n,a+1,a+1,a+n,a+1+n)}
       }
     }
     mesh(0xffffff,pos,s<0?ix.reverse():ix,1);
     for(let i=0;i<stations.length-1;i++){
       const [z,w,y]=stations[i],[v,a,h]=stations[i+1];
       if(s===1)quad(steel,[-w,y,z],[-a,h,v],[a,h,v],[w,y,z]);
       rod(dark,[s*w,y,z],[s*a,h,v],.126,6);
     }
     if(s===1){
       const rows=[[6.33,9.14,stern],[6.33*.99,8.89,mix(stern,124.95,.05)],[6.33*.56,9.14*.71,mix(stern,124.95,.45)],[6.33*.11,9.14*.34,mix(stern,124.95,.9)],[0,0,124.95]];
       for(let n=1;n<rows.length;n++){
         let [w,y,z]=rows[n-1],[a,h,u]=rows[n];
         quad(grey,[-w,y,z],[-a,h,u],[a,h,u],[w,y,z])
       }
     }
     for(let [x,z] of [[3.61,101],[7.21,84]]){
       rod(rust,[s*x*.94,-6.18,z-19.51],[s*x,-7.09,z],.38,9);
       rod(rust,[s*x,-7.03,z-2.32],[s*x*.48,-3.94,z-4.66],.31,8);
     rig.screw(s*x,-7.08,z,()=>{
       rod(brass,[s*x,-7.08,z-.56],[s*x,-7.08,z+.94],.49,12,.24);
       for(let i=0;i<4;i++)oval(brass,s*x+.98*sin(i*pi/2),-7.08+.98*cos(i*pi/2),z,.55,.88,.12,8,3,[0,s*.46,-i*pi/2,'ZXY']);
     })
     }
     rig.rudder(s*2.38,-3.21,108.14,()=>beveled(rust,s*2.38,110.35,.78,9.44,-8.88,-3.21,.28,.82))
     rod(rust,[s*13.2,-7.05,-26],[s*13.21,-7.06,53],.17);
     let a=s*(long?5.15:4.49);
     rod(dark,[a-s*.68,8.29,-122.51],[a+s*.45,8.29,-122.51],.89,14,.68,0);
     rod(shadow,[a+s*.39,8.29,-122.51],[a+s*.55,8.29,-122.51],.47,12);
     rod(steel,[a+s*.6,8.62,-122.5],[a+s*.72,7.53,-121.16],.17);
     for(let u of sides)rod(dark,[a+s*.64,7.53,-121.16],[a+s*.62,7.58+u*.82,-121.22],.213,8,.29);
   }
 }
 function platform(){
   // Flight deck with the characteristic waist and portside elevator.
   const left=[[fd,-13.26],[fd+2.1,-13.26],[-75.1,-13.26],[-65,-16.25],[-27.11,-16.25],[-5.22,-16.25],[78.42,-16.25],[88.74,-13.61],[ad-3.3,-13.61],[ad,-13.31]];
   const right=[[fd,16.21],[fd+4,16.43],[-65,16.43],[80,16.39],[105,15.24],[ad,15.12]];
   const outline=left.concat(right.slice().reverse()).map(([z,x])=>[x,z]);
   plate(steel,outline,D-1.47,D-.055);
   plate(0xffffff,outline,D-.071,D,1,0,0,2);
   for(let list of [left,right]){
     for(let j=1;j<list.length;j++){
       let [z,x]=list[j-1],[v,u]=list[j];
       rod(edge,[x,D-.12,z],[u,D-.12,v],.095,6);
       rod(dark,[x,D-.67,z],[u,D-.67,v],.109,6);
     }
   }
   for(let s of sides){
     // Aerofinisher vector and narrow steel flight-deck catapult tracks.
     if(s===1||cv===20||cv===19){
       const x=s===1?10.63:-10.54;
       box(shadow,x,D+.014,fd+26.23,.89,.037,51.74);
       for(let q of sides)box(edge,x+q*.264,D+.04,fd+26.25,.14,.046,51.75);
       box(steel,x,D+.12,fd+51.53,.66,.189,1.31);
     }
     for(let z of [45.87,51.1,56.33,61.56,66.79,72.02,77.25,82.48,87.71,92.94,98.17,103.4,108.63,113.86]){
       if(s===1)rod(dark,[-13.03,D+.071,z],[14.21,D+.071,z],.047,5);
       box(steel,s*13.49,D+.103,z,.77,.23,.34);
     }
     for(let z of [-39.11,-35.61,-32.11,5.33,8.83,12.33,15.83]){
       box(dark,s*10.86,D+.051,z,.96,.117,.47);
     }
     // Lower the hinged lattice radio aerials over the starboard catwalk
     // for flying operations, clear of wings and the camera at the bow.
     if(s>0){
       for(let z of [-126,-81,77,124]){
         const x=16.49;
         box(steel,x,15.54,z,1.22,1.07,1.88);
         rod(dark,[x-.18,15.96,z-.82],[x-.18,15.96,z+.82],.167,10);
         for(const dz of [-1,1])rod(steel,[x,15.87,z+dz*.68],[x+15.26,16.17,z+dz*.38],.117,6,.065);
         for(let i=0;i<7;i++){
           const h=.68-.3*i/7;
           rod(dark,[x+i*2.18,15.87+.043*i,z-h],[x+(i+1)*2.18,15.87+.043*(i+1),z+h-.043],.056,5);
           rod(steel,[x+i*2.18,15.87+.043*i,z+h],[x+i*2.18,15.87+.043*i,z-h],.047,5);
         }
       }
       for(let i=0;i<3;i++){
          let x=28.36+1.43*i;
          wire([x,16.15,-81],[x,16.15,-126],.41,.024,10);
          wire([x,16.15,77],[x,16.15,124],.41,.024,10);
       }
     }
   }
   // Port deck-edge elevator, guide rails, grills and catches.
   const lift=[[-16.18,-27.11],[-22.02,-27.11],[-23.11,-26.01],[-23.11,-6.41],[-21.92,-5.22],[-16.18,-5.22]];
   plate(grey,lift,D-1.11,D-.06);
   plate(0x5d7083,lift,D-.06,D);
   for(let i=0;i<13;i++)box(dark,-19.66,D+.021,-26.19+1.65*i,6.64,.04,.083);
   for(let z of [-26.26,-6.19]){
     box(dark,-15.39,13.04,z,1.19,7.89,1.33);
     rod(steel,[-15.33,10.16,z],[-21.34,16.32,z],.34,8);
   }
   rail(Array.from({length:11},(_,i)=>[-23.03,D,-25.84+i*1.89]),.73,.052);
 }
 function hangar(){
   beveled(dark,0,1,20.46,182.35,8.53,15.84,2.03);
   // Open hangar bays with sliding shutters and gallery deck girders.
   for(let s of sides){
     side=s;
     for(let [z0,z1,x] of [[-106.61,-80.42,9.98],[-80.42,-56.12,11.86],[-56.12,-34.42,13.13],[-34.42,55.92,14.08],[55.92,89.19,13.2],[89.19,112.31,10.04],[112.31,120.55,8.42]]){
       let z=(z0+z1)*.5,l=z1-z0;
       box(steel,s*(x-.41),15.07,z,1.74,1.58,l);
       box(dark,s*(x+.33),9.18,z,.65,.46,l);
       let n=Math.ceil(l/7.61);
       for(let i=0;i<n;i++){
         let mid=z0+l*(i+.5)/n,w=l/n;
         const solid=mid<-91.1||mid>108.12||mid<11.34&&mid>-40.21&&s>0||mid<-41.6&&mid>-54.9;
         box(grey,s*x,12.14,mid-.5*w,.84,6.69,.67);
         if(solid||((i%5)+5)%5===0){
           box(0xffffff,s*x,12.27,mid,.81,6.85,w,null,1);
           if(i%3===1)box(shadow,s*(x+.41),12.62,mid,.16,1.17,1.53);
         }else{
           const open=i%3===2;
           box(shadow,s*(x-.53),11.97,mid,.29,5.82,w-.39);
           const h=open?1.33:5.19;
           box(steel,s*(x+.03),14.56-h/2,mid,.42,h,w-.51);
           for(let j=0;j<h*2;j++)box(grey,s*(x+.28),14.41-j*.48,mid,.13,.23,w-.71);
         }
         const x1=x<11?x+2.07:15.68;
         rod(steel,[s*x,10.62,mid-.5*w],[s*x1,15.92,mid-.5*w],.191,7);
         for(let p=0;p<3;p++){
           let Z=mid-w*.3+p*w*.29;
           box(dark,s*(x+.49),14.92,Z,.17,.47,.84);
           box(edge,s*(x+.59),15.27,Z,.13,.06,1.02);
         }
       }
     }
     for(let z=-64;z<80;z+=3.57){
       let x=14.19-(z<0?.044:.019)*Math.max(0,Math.abs(z)-37);
       rod(dark,[s*(x-.31),6.51,z],[s*(x+.12),6.51,z],.19,8);
     }
     for(let z of [78,89,101,111]){
       let x=Math.abs(z)<90?14.16:11.87;
       oval(0x83878a,s*x,10.56,z,1.03,.7,4.02,9);
       oval(dark,s*x,10.83,z,.94,.56,3.72,9);
       box(grey,s*x,11.16,z,1.15,.73,3.82);
       for(let e of sides){
         rod(dark,[s*(x-1.83),12.8,z+e*2.51],[s*(x+.23),13.87,z+e*2.51],.13,7);
         rod(shadow,[s*(x+.23),13.87,z+e*2.51],[s*(x+.12),11.03,z+e*2.51],.061,5);
       }
     }
     for(let [z0,z1,x] of [[-127,-111,5.14],[122,130,6.43]]){
       for(let q of [z0,z1]){
         box(steel,s*x,12.42,q,.86,7.12,.87);
         rod(grey,[s*x,11.08,q],[s*x*.3,15.76,q],.17,7);
       }
       rod(steel,[s*x,10.43,z0],[s*x,15.74,z1],.21,7);
       rod(steel,[s*x,10.43,z1],[s*x,15.74,z0],.21,7);
     }
     for(let [z0,z1,x] of [[-113,-76,12.93],[-68,-28,16.19],[-4,67,16.42],[81,122,14.95]]){
       if(s>0&&z0===-4)continue;
       let z=(z0+z1)*.5;
       box(steel,s*x,14.83,z,1.95,.29,z1-z0);
       rail(Array.from({length:Math.ceil((z1-z0)/3)},(_,i)=>[s*(x+.86),14.99,z0+3*i]),.92,.064);
     }
   }
 }

 function fiveInch(x,y,z,dir,twin){
   const gun=rig.gun(127,x,y,z,dir,2.7,.15,twin?2.81:1.16)
   frame(x,y,z,dir,()=>{
     cyl(steel,0,.37,0,3.14,.76,16,3.22);
     gun.body(()=>{
     cyl(dark,0,.89,0,2.81,.38,14);
     if(twin){
       beveled(grey,0,.06,4.99,5.79,1.04,3.82,.49,.96);
       beveled(grey,0,.25,4.82,5.36,3.81,4.39,.47,.87);
       box(dark,0,3.06,-2.76,3.06,1.79,.27);
       for(let q of sides){
         oval(dark,q*.81,3.12,-2.81,.49,.57,.31,14)
         for(let r of [-1,1])box(steel,q*.81+r*.526,3.1,-2.922,.082,1.27,.069)
       }
       box(grey,0,4.46,.95,1.37,.33,1.74);
       for(let j of sides){
         box(steel,j*2.26,3.99,.78,.57,.79,.89);
         box(glass,j*2.19,4.08,.32,.44,.33,.06,null,4);
         box(dark,j*2.47,2.54,.83,.11,1.76,.77);
         box(steel,j*2.54,2.54,.83,.08,1.61,.66);
       }
     }else{
       box(steel,0,1.61,.52,1.81,1.66,3.61);
       box(grey,0,2.59,-1.04,3.69,2.96,.55);
       for(let j of sides)box(grey,j*1.86,2.38,.16,.23,2.68,2.74);
     }
     })
   });
   gun.barrels(twin?[-.81,.81]:[0],[
      [shadow,twin?2.59:.92,3.54,.36,10,.29],[steel,3.41,7.24,.22,10,.139],[black,7.22,7.29,.12,10]
   ])
 }
 function bofors(x,y,z,dir){
   const gun=rig.gun(40,x,y,z,dir,1.46,.313)
   frame(x,y,z,dir,()=>{
     cyl(steel,0,-.54,0,1.62,1.09,12,2.34);cyl(dark,0,.04,0,2.33,.14,12);
     for(let i=0;i<9;i++){
       let a=(i-4)*.52;
       box(grey,2.2*sin(a),.62,2.2*cos(a),1.22,1.22,.13,[0,a,0]);
     }
     cyl(steel,0,.58,0,.89,1.01,10);
     gun.body(()=>{
       box(dark,0,1.18,.03,2.58,.61,1.55);
       for(let j of sides)box(grey,1.37*j,1.21,-.11,.17,1.29,1.14);
     })
     gun.tilt(()=>{
       for(let i of [-.94,-.48,.48,.94])box(steel,i,1.46,.51,.32,.74,.46,[.31,0,0]);
     })
   })
   gun.barrels([-.94,-.48,.48,.94],[
      [dark,-.87,.86,.158,6],[black,.82,2.94,.079,8,.064]
   ])
 }
 function batteries(){
   for(let [z,y] of [[-49.12,17.22],[-40.61,18.94],[22.51,18.94],[30.69,17.22]]){
     cyl(grey,15.33,(y+13.73)*.5,z,2.91,y-13.72,18,3.31);
     fiveInch(15.33,y,z,z>0?pi:0,true);
   }
   for(let z of [-96,-87.42,102.48,111.22]){
     rod(steel,[-10.3,10.23,z],[-15.54,15.51,z],.72,8,1.38);
     cyl(grey,-15.31,15.76,z,2.83,1.31,14,3.36);
     fiveInch(-15.31,16.36,z,z>0?pi*.64:pi*.36,false);
   }
   for(let [x,z] of [[15.31,-30.96],[15.31,8.72],[15.31,17.17],[-15.46,-79.44],[-15.46,94.21],[15.09,117.58],[0,ad-1.41]]){
     bofors(x,x===0?11.27:17.26,z,x===0?pi:x<0?pi/2:-pi/2);
   }
   if(long){
     for(let s of sides){cyl(steel,s*2.7,11.95,front+4.42,2.62,.73,14);bofors(s*2.7,12.31,front+4.42,-s*.37)}
   }else bofors(0,12.49,front+1.17,0);
   if(cv!==9&&cv!==10)for(let z of [-23.26,-13.69,-4.97]){
     rod(steel,[13.38,7.51,z],[16.96,12.61,z],.41,8,.68);
     box(steel,15.53,12.43,z,4.99,.63,5.11);
     bofors(16.61,12.76,z,-pi/2);
   }
   for(let [x,z,n] of [[-16.24,-56.14,5],[-16.28,41.76,6],[-16.27,76.57,5],[-14.09,-117.71,5],[16.69,60.09,9],[16.39,-91.11,4],[15.62,106.17,3],[15.62,128.26,3],[-13.92,128.42,3]]){
     let l=n*2.73,s=Math.sign(x);
     box(steel,x,15.94,z,2.51,.49,l);box(grey,x+1.21*s,16.51,z,.19,1.11,l);
     for(let i=0;i<n;i++){
       let t=z+i*2.73-l*.5+1.27;
       cyl(steel,x,16.83,t,.28,1.27,6,.13);
       const gun=rig.gun(20,x,16.83,t,-s*pi*.5,.617,.333);
       gun.body(()=>box(grey,x+.36*s,17.37,t,.13,1.01,1.08));
       gun.barrels([0],[[shadow,-.65,.71,.14,6],[black,.66,1.73,.073,8]]);
     }
   }
 }
 function radar(x,y,z,angle,size,round){
   frame(x,y,z,angle,()=>{
     const w=size,h=round?size*.95:size*.48;
     cyl(dark,0,-.38,0,.56,.86,10);
     rod(steel,[0,-.11,0],[0,h*.64,0],.118);
     if(round){
       let edgePoints=[];
       for(let i=0;i<=20;i++)edgePoints.push([.5*w*sin(i*pi/10),h*.5*(1+cos(i*pi/10)),-.48]);curve(steel,edgePoints,.116);
     }
     for(let i=-5;i<=5;i++){
       let a=i*.091,r=round?Math.sqrt(.25-a*a):.5;
       rod(dark,[w*a,h*(.5-r),-.45],[w*a,h*(.5+r),-.45],.058,5);
       rod(dark,[-r*w,h*(.5+a),-.45],[r*w,h*(.5+a),-.45],.056,5);
     }
     for(let i of sides){
       rod(steel,[0,h*.42,.36],[w*.43*i,h*.64,-.43],.087);
       rod(dark,[w*.36*i,h*.14,-.47],[0,h*.52,-1.68],.058,5);
     }
   })
 }
 function island(){
   const x=15.64;
   beveled(grey,x,-11.16,6.55,40.26,16.33,20.41,.79);
   beveled(steel,x,-18.41,6.04,24.68,20.38,24.38,1.04);
   for(let [z,y,w,d] of [[-20.45,21.4,8.17,19.54],[-21.72,24.39,7.89,17.7],[-22.31,26.31,7.34,14.51],[-23.16,28.33,6.74,11.03],[.78,22.47,7.31,15.38]]){
     beveled(grey,x,z,w,d,y-.32,y,.61);
     box(steel,x,y+.38,z,w-.28,.81,d-.44);
     if(z<0){
       beveled(grey,x,z,w-1.11,d-1.61,y+.33,y+1.94,.77);
       for(let j=-3;j<=3;j++)box(glass,x+j*.61,y+1.37,z-.5*(d-1.59),.51,.62,.18,null,4);
       for(let s of sides){
         for(let j=0;j<5;j++)box(glass,x+s*(w-.98)*.5,y+1.41,z-.5*d+2.46+1.42*j,.16,.58,.98,null,4);
         rail(Array.from({length:6},(_,i)=>[x+s*w*.49,y+.59,z-d*.42+d*.168*i]),.58,.046);
       }
     }
   }
   // Uptakes are enclosed in the island and terminate at paired angled trunks.
   beveled(steel,x,-5.43,5.31,9.49,20.21,31.71,1.41,.92);
   beveled(dark,x,-5.43,5.12,9.04,30.77,32.64,1.32);
   beveled(steel,x,-5.43,5.36,9.34,32.53,32.87,1.34);
   for(let z of [-7.41,-3.39]){
     cyl(black,x,32.88,z,1.83,.16,18);
     for(let n=-2;n<3;n++)rod(steel,[x-1.38,33.04,z+n*.49],[x+1.38,33.04,z+n*.49],.05,5);
   }
   for(let s of sides){
     for(let z of [-7.49,-6.68,-5.29,-4.11]){
       rod(steel,[x+s*2.73,23.04,z],[x+s*2.73,31.94,z+.29],.121,7);
     }
     for(let z of [-26.51,-18.26,-12.41,2.18,6.19]){
       cyl(steel,x+s*3.48,22.69,z,1.11,1.42,12,1.55);
       cyl(dark,x+s*3.48,23.47,z,1.54,.22,14);cyl(grey,x+s*3.48,23.76,z,1.41,.39,14);
       rod(shadow,[x+s*3.41,23.93,z],[x+s*3.41,24.71,z],.16,7);
       rod(steel,[x+s*3.41,24.63,z],[x+s*4.31,24.76,z],.18,7);
     }
     for(let z of [-22.42,-14.43,-2.41,3.66]){
       box(dark,x+s*3.27,19.15,z,.18,1.77,1.26);
       box(steel,x+s*3.39,19.17,z,.08,1.58,1.04);
       rod(light,[x+s*3.48,19.11,z-.31],[x+s*3.48,19.11,z+.13],.057);
     }
   }
   for(let z of [-25.61,3.78]){
     let y=z<0?30.25:24.14;
     cyl(steel,x,y+.31,z,1.33,.91,15);
     box(grey,x,y+1.53,z,2.83,1.51,2.49);
     box(dark,x,y+1.49,z,5.16,.66,.83);
     for(let i of sides)box(grey,x+2.43*i,y+1.54,z,.73,.99,1.08);
     radar(x,y+3.07,z,z<0?0:pi,3.63,false);
   }
   // Forward lattice mast, air-search and surface-search sets.
   let mz=-12.61;
   for(let s of sides)for(let t of sides){
     rod(grey,[x+1.74*s,26.61,mz+t*1.53],[x+s*.44,38.52,mz+t*.41],.133,6);
     for(let i=0;i<5;i++){
       let y=26.61+2.36*i,r=1.71-i*.26;
       rod(steel,[x+s*r,y,mz+t*r*.86],[x-s*(r-.26),y+2.36,mz+t*(r-.26)*.86],.07,5);
       rod(steel,[x+s*r,y,mz+t*r*.86],[x+s*(r-.26),y+2.36,mz-t*(r-.26)*.86],.07,5);
     }
   }
   cyl(steel,x,36.91,mz,2.57,.35,16);hoop(x,37.07,mz,2.42,.86,12);
   rod(dark,[x,37.11,mz],[x,46.35,mz],.27,9,.091);
   rod(steel,[x-7.31,37.21,mz],[x+7.32,37.21,mz],.143,7);
   for(let s of sides){
     rod(steel,[x,34.13,mz],[x+7.18*s,37.22,mz],.104,6);
     wire([x+6.9*s,37.21,mz],[x+2.4*s,23.51,-22.4],.49,.043);
     wire([x+6.9*s,37.21,mz],[x+2.12*s,22.94,6.04],.57,.039);
     wire([x+6.9*s,37.21,mz],[x,42.06,mz],.22,.037);
   }
   radar(x,39.28,mz+1.56,.55+.06*cv,6.06,cv===20||cv===17||cv===19);
   radar(x,33.88,-5.62,1.93,4.26,false);
   rod(dark,[x,32.91,-1.52],[x,39.59,-.48],.16,7,.091);
   wire([x,39.57,-.48],[x,45.81,mz],.31,.039);
   for(let s of sides)for(let j=0;j<4;j++){
     let z=-24.61+j*1.49;
     rod(steel,[x+s*2.47,28.51,z],[x+s*2.57,32.11+(j%2)*1.6,z],.061,5);
   }
   for(let t of sides){
     rod(edge,[x-2.73,24.19,-7.37+t*.32],[x-2.73,31.82,-7.37+t*.32],.047,5)
   }
   for(let j=0;j<19;j++)rod(edge,[x-2.73,24.26+j*.41,-7.69],[x-2.73,24.26+j*.41,-7.05],.045,5);
   // Flagstaff and shaped 48-star-era ensign in the wind.
   rod(steel,[x,24.11,2.71],[x,36.88,2.71],.085,6,.048);
   const p=(u,v)=>[x+.36*sin(8*u+.46*v)*u,36.67-2.24*v+.23*sin(9*u)*u-u*.24,2.71+u*4.03];
   for(let i=0;i<13;i++)for(let j=0;j<16;j++){
     let c=i<7&&j<7?0x1c3047:i%2?0xe3e1d3:0x9f3733;
     let a=p(j/16,i/13),b=p((j+1)/16,i/13),d=p((j+1)/16,(i+1)/13),e=p(j/16,(i+1)/13);
     quad(c,a,b,d,e,3);quad(c,e,d,b,a,3);
   }
   for(let i=0;i<6;i++)for(let j=0;j<8;j++){
     const [u,v,w]=p(.029+j*.053,.041+i*.088);
     box(light,u,v,w,.063,.066,.063,null,3);
   }
 }
 function equipment(){
   // Continuous mast-foot platform and wind deflectors.
   const x=15.64;
   beveled(grey,x,-12.31,5.71,4.84,24.06,26.72,.57);
   box(steel,x,26.78,-12.42,5.91,.22,4.93);
   for(let s of sides){
     box(grey,x+s*2.57,27.01,-12.76,.53,.82,2.42);
     for(let i=0;i<5;i++){
       box(dark,x+s*2.86,24.66+i*.31,-12.61,.17,.11,2.84);
     }
     for(let z of [-24.61,-19.94,-15.41,-12.36]){
       const height=z<-18?29.79:z<-13?28.12:26.74;
       rod(grey,[x+s*2.46,height-.35,z],[x+s*2.46,30.51,z],.098,6);
       rod(steel,[x+s*2.46,30.51,z],[x+s*2.46,33.21,z],.063,5);
     }
     for(let [z,w,y,r] of [[-21.61,4.46,20.61,1.21],[-27.18,3.96,24.53,1.16],[5.88,3.81,21.71,1.03],[-2.67,3.45,23.91,.97]]){
       const a=x+s*w;
       box(steel,x+s*w*.69,y-.32,z,w*.78,.69,2.61);
       cyl(steel,a,y,z,r,.41,12);
       cyl(grey,a,y+.41,z,.34,.83,10);
       rod(grey,[a-s*.49,y+1.1,z],[a+s*.33,y+1.13,z],.57,14);
       rod(shadow,[a+s*.33,y+1.13,z],[a+s*.43,y+1.13,z],.61,14);
       rod(0x80a0ab,[a+s*.43,y+1.13,z],[a+s*.47,y+1.13,z],.49,12,.49,4);
       for(let j of [-.24,0,.24])rod(steel,[a+s*.5,y+.73,z+j],[a+s*.5,y+1.52,z+j],.044,5);
       hoop(a,y+.21,z,r,.64,9);
     }
     for(let z of [-28.82,-23.43,-19.77,-13.57,-7.51,-2.44,2.12,6.23]){
       let X=x+s*3.41;
       rod(steel,[X,17.52,z],[X,20.52,z],.073);
       for(let y of [17.92,19.32,20.18])rod(dark,[X, y,z],[X-s*.29,y,z],.098);
       box(dark,X,20.26,z+.99,.14,.34,.99);
     }
     rod(edge,[x+s*3.34,17.4,-30.15],[x+s*3.34,17.4,8.71],.109,6);
     rod(dark,[x+s*3.39,20.61,-30.15],[x+s*3.39,20.61,8.71],.113,6);
     box(steel,x+s*3.15,21.32,-9.67,1.59,.23,8.22);
     rail(Array.from({length:8},(_,i)=>[x+s*3.77,21.43,-13.61+1.14*i]),.79,.045);
     for(let z of [-31.18,-29.64,-28.11,7.19,8.41]){
       box(grey,x+s*3.44,19.16,z,1.08,1.99,.87);
       for(let i=0;i<6;i++)box(shadow,x+s*4.01,18.49+i*.26,z,.086,.131,.64);
     }
     for(let [z,h] of [[-55.36,16.23],[34.22,16.23],[101.74,16.1],[-100.73,16.13]]){
       const u=s*(abs(z)>80?13.2:16.04);
       box(grey,u,h,z,1.89,1.14,3.64);
       for(let j of [-1,0,1]){
         oval(0x8e918e,u+s*.69,h+.47,z+j*1.12,.54,.49,.47,8);
         rod(steel,[u+s*.06,h+.79,z+j*1.12],[u+s*1.19,h+.79,z+j*1.12],.067,5)
       }
     }
     for(let [z0,z1,xx] of [[-108,-83,13.42],[-66,-31,16.48],[-4,48,16.47],[52,76,16.42],[88,119,14.97]]){
       if(s===1&&z0===-4)continue;
       for(let z=z0;z<z1;z+=5.73){
         let a=s*xx;
         box(steel,a,15.76,z,.73,.71,4.74);
         box(dark,a+s*.39,15.82,z,.12,.32,4.63);
         for(let i=-2;i<=2;i++)box(edge,a+s*.43,15.87,z+i*.94,.16,.62,.113);
         rod(grey,[a-s*.51,13.68,z],[a+s*.24,15.63,z],.169,6);
       }
     }
     for(let z of [-88,-44,-15,52,86]){
       let a=s*(abs(z)>80?12.74:14.59);
       let y0=z<-81?10.64:9.38;
       for(let sign of sides)rod(grey,[a,y0,z+sign*.36],[a,14.58,z+sign*.36],.049,6);
       for(let y=y0;y<14.48;y+=.4)rod(edge,[a,y,z-.36],[a,y,z+.36],.052,6);
       rod(dark,[a,14.48,z],[a-s*1.16,14.48,z],.12,6);
       rod(dark,[a,y0,z],[a-s*1.16,y0,z],.12,6);
     }
     for(let z of [-127.21,127.84]){
       let u=s*(z<0?5.34:7.46);
       cyl(dark,u,z<0?11.64:9.29,z,.39,.74,10);
       rod(steel,[u,z<0?11.51:9.1,z],[u,15.87,z],.31,8);
       rod(grey,[u,11.83,z],[u+s*5.66,15.89,z],.268,8);
     }
     // Life float racks, fuel lines and braces beneath the gun deck.
     for(let z of [-34.1,-22.61,-15.54,-9.66,1.43,11.87,16.95]){
       let xx=s*14.64;
       if(s>0){
         rod(steel,[xx-.87,9.02,z],[xx+3.93,16.71,z],.21,8);
         box(grey,16.69,16.56,z,4.47,.83,4.27);
       }
       if(s>0||z>-3){
         box(steel,xx,13.98,z,.62,1.57,3.62);
         for(let i=0;i<4;i++)box(dark,xx+s*.37,13.42+i*.37,z,.17,.17,3.03);
       }
     }
     // Edge catwalk safety net at both ends of the flight deck.
     for(let [z0,x0] of [[-126.1,13.26],[123.11,13.41]]){
       let xx=s===1?15.41:-x0;
       rod(steel,[xx,15.55,z0],[xx,15.55,z0+6.89],.12);
       rod(grey,[xx-.62*s,15.15,z0],[xx-.62*s,15.15,z0+6.89],.093);
       for(let j=0;j<12;j++)rod(dark,[xx,15.55,z0+.6*j],[xx-.62*s,15.15,z0+.6*j],.042,5);
     }
     for(let i=0;i<5;i++){
       let z=ad-12.12+i*2.23;
       rod(steel,[s*7.44,9.01,z],[s*11.27,15.79,z],.176,7);
       rod(steel,[s*6.14,9.04,z],[s*8.12,10.18,z],.131,6);
     }
   }
   cyl(steel,0,9.95,ad-1.41,1.33,1.92,14); box(grey,0,9.26,ad-1.41,4.9,.41,3.33);
   if(!long)cyl(steel,0,11.95,front+1.17,1.67,1.18,14);
   rod(steel,[15.64,32.78,-5.59],[15.64,33.76,-5.59],.27,8);
   rod(dark,[15.64,33.08,-1.56],[15.64,32.57,-2.16],.26,8);
   rod(steel,[15.64,37.2,-12.64],[15.64,39.37,-11.02],.23,8);
   for(let s of sides){
     rod(steel,[x+1.66*s,27.76,-24.87],[x+1.66*s,29.77,-24.87],.173,7);
     rod(grey,[x+1.66*s,29.19,-24.87],[x+1.96*s,31.31,-25.61],.149,6);
   }
   // Mark the bow deck-edge range line and aft landing light row.
   for(let i=-12;i<=12;i++){
     let x=i*1.01;
     box(dark,x,16.71,ad+.04,.56,.42,.11);
     box(0xcd8a49,x,16.73,ad+.103,.26,.15,.049,null,4);
   }
 }

 hull();hangar();platform();batteries();island();equipment();
 // Bake diffuse skylight visibility using orthographic depth sweeps in a
 // Fibonacci hemisphere. Only occluders within 12 metres affect this layer.
 // This colour data survives interchange and does not depend on the viewer.
 function ambientCorners(){
   let count=0,length=0;
   for(const b of batches){count+=b.ps.length/3;length+=b.ix.length}
   const pos=new Float32Array(3*count),norm=new Float32Array(3*count),ix=new Uint32Array(length);
   let base=0,tri=0;
   for(const b of batches){
     pos.set(b.ps,base*3);norm.set(b.ns,base*3);
     for(const i of b.ix)ix[tri++]=base+i;
     base+=b.ps.length/3;
   }
   const w=2230,h=940,scale=8,depth=new Float32Array(w*h),px=new Float32Array(count),py=new Float32Array(count),pz=new Float32Array(count);
   const blocked=new Float32Array(count),weights=new Float32Array(count),samples=12;
   for(let s=0;s<samples;s++){
     let a=(s+.25)*2.39996323,dy=(s+.54)/samples,rr=Math.sqrt(1-dy*dy),dx=rr*sin(a),dz=rr*cos(a);
     const uz=Math.hypot(dx,dy),ux=-dx*dz/uz,uy=-dy*dz/uz,vx=dy/uz,vy=-dx/uz;
     for(let i=0,j=0;i<count;i++,j+=3){
       const x=pos[j],y=pos[j+1],z=pos[j+2];
       px[i]=w*.5+scale*(ux*x+uy*y+uz*z);
       py[i]=h*.5+scale*(vx*x+vy*y);
       pz[i]=dx*x+dy*y+dz*z;
     }
     depth.fill(-10000);
     for(let i=0;i<length;i+=3){
       let A=ix[i],B=ix[i+1],C=ix[i+2],ax=px[A],ay=py[A],az=pz[A];
       const bx=px[B]-ax,by=py[B]-ay,cx=px[C]-ax,cy=py[C]-ay;
       let area=bx*cy-by*cx;
       if(abs(area)<.09)continue;
       let x0=Math.ceil(Math.min(ax,px[B],px[C])),x1=Math.floor(Math.max(ax,px[B],px[C]));
       if(x0>x1)continue;
       let y0=Math.ceil(Math.min(ay,py[B],py[C])),y1=Math.floor(Math.max(ay,py[B],py[C]));
       for(let y=y0;y<=y1;y++){
         let row=y*w;
         for(let x=x0;x<=x1;x++){
           let u=((x-ax)*cy-(y-ay)*cx)/area;
           if(u<0||u>1)continue;
           let v=(bx*(y-ay)-by*(x-ax))/area;
           if(v<0||u+v>1)continue;
           let z=az+(pz[B]-az)*u+(pz[C]-az)*v;
           if(z>depth[row+x])depth[row+x]=z;
         }
       }
     }
     for(let i=0,j=0;i<count;i++,j+=3){
       const dot=dx*norm[j]+dy*norm[j+1]+dz*norm[j+2];
       if(dot<.09)continue;
       weights[i]+=dot;
       let k=Math.floor(py[i])*w+Math.floor(px[i]),bias=.085/dot;
       for(let p=0;p<4;p++){
         const gap=depth[k+(p&1)+((p>>1)*w)]-pz[i];
         if(gap>bias&&gap<12)blocked[i]+=dot*.25*Math.min(1,(12-gap)*.122);
       }
     }
   }
   base=0;
   for(let k=0;k<batches.length;k++){
     let b=batches[k],power=[.53,.18,0,.47,.25][k];
     for(let j=0;j<b.cs.length;j+=3,base++){
       let attenuation=1-power*blocked[base]/(1.22+weights[base]);
       b.cs[j]*=attenuation;b.cs[j+1]*=attenuation;b.cs[j+2]*=attenuation;
     }
   }
 }
 ambientCorners();

 rig.extract();
 batches.forEach((b,i)=>b.finish(i));
 rig.attach(ship);
 return ship;
}



