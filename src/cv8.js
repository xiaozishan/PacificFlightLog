// USS Hornet (CV-8), Yorktown class. 18 April 1942. Three bow -Z. Unity mirrors Z.
import * as T from 'three';
import {NavalRig} from './airNavalRig.js'
export function cv8(){
 const ship=new T.Group();ship.name='USS Hornet (CV-8) 18 April 1942';
 const D=17.2,front=-125.7,stern=122.7,fd=-122.4,ad=125.7,cv=8;
 ship.userData={flightDeck:D,front:fd,back:ad,noseStripe:-1.8,portStripe:-4.7464};
 const grey=0x707f8c,steel=0x475a6c,edge=0x9daab1;
 const pi=Math.PI,tau=2*pi,sides=[-1,1], V=(x,y,z)=>new T.Vector3(x,y,z), axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin,abs=Math.abs,mix=(a,b,t)=>a+(b-a)*t;
 const dark=0x344150,light=0xc3c4bc,shadow=0x242b35,black=0x151b24,glass=0x213d4c,canvas=0xafa18f,ochre=0x917d5c,rust=0x824332,brass=0xb9975b;
 let seed=cv*531; const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 let side=1;
 function texture(kind){
   const c=document.createElement('canvas'), w=c.width=[512,2048,1024][kind],h=c.height=[512,512,8192][kind],g=c.getContext('2d');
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
     // Modified Measure 12, separately painted sides.
     for(let n=0;n<2;n++){
       g.save();g.translate(0,n*256);
       rect(0,0,w,256,'#7b8e9e');
       for(let [col,level,mag] of [['#60758a',63,27],['#354d65',99,23]]){
         const q=n*82.27+level*3.71;
         const wave=Array.from({length:1025},(_,j)=>[j*2,level+mag*(.59*sin(j*.049+q)+.51*cos(j*.094+q*.17)+.18*sin(j*.174))]);
         polygon([[0,256],...wave,[2048,256]],col);
       }
       rect(0,138,w,118,'#222934');rect(0,151,w,105,'#72342a');
       for(let j=6;j<256;j+=14){
          rect(0,j,w,.62,'#15213575');rect(0,j+1,w,.64,'#e4e5eb3b');
          for(let i=j%28*4;i<w;i+=89)rect(i,j,.84,14,'#1c283943');
       }
       for(let j=0;j<380;j++){
         let x=rand()*w,y=rand()*123,t=3+37*rand(),v=g.createLinearGradient(x,y,x,y+t);
         v.addColorStop(0,'#492f2379');v.addColorStop(1,'#49302000');rect(x,y,rand()*3+.3,t,v);
       }
       g.font='bold 13px Arial';g.fillStyle='#c6cccd';g.fillText('8',n?154:1884,90);g.restore();
     }
   }else{
     const yy=z=>(z+136)/272*h,xx=x=>(x+17)/34*w;
     rect(0,0,w,h,'#526173');
     for(let j=0;j<h;j+=4.69){
       rect(0,j,w,4.69,rand()<.5?'rgba(204,171,126,'+(rand()*.31+.09)+')':'rgba(44,49,54,'+rand()*.46+')');
       rect(0,j,w,.79,'#192331a8');
       for(let x=rand()*96;x<w;x+=180){
          rect(x,j,1,4.64,'#10161ba1');
          line(x+2,j+1.9,x+rand()*147,j+2.2,'#261e1426',.77);
       }
     }
     for(let j=0;j<h;j+=91.8){
       rect(0,j,w,5.94,'#293646');rect(0,j+1,w,3.7,'#738292');
       for(let x=1;x<w;x+=8.8){
         rect(x,j+1.3,3.87,2.6,'#141d27');rect(x+5,j+2,1.46,1.66,'#bac0bf');
       }
     }
     for(let [x,z] of [[0,-81.1],[2.23,25.7],[0,98.35]]){
       const a=xx(x-6.705),b=yy(z-7.31),c=xx(13.41)-xx(0),d=yy(14.62)-yy(0);
       for(let [s,col] of [[15,'#1b2531'],[11,'#667683'],[6,'#abb0ac'],[2,'#25313a']]){
         g.strokeStyle=col;g.lineWidth=s;g.beginPath();g.roundRect(a,b,c,d,34);g.stroke()
       }
       for(let j=26;j<c-20;j+=7)for(let u of [b,b+d])rect(a+j,u-2,1.8,2.1,'#1e2738');
       for(let j=28;j<d-22;j+=7)for(let u of [a,a+c])rect(u-1,b+j,2.3,1.8,'#202739');
     }
     for(let x of [ship.userData.noseStripe,ship.userData.portStripe])
       rect(xx(x)-3.6,yy(fd+.9),7.2,yy(38)-yy(fd+.9),'#dfdfd4f0');
     for(let i=0;i<6900;i++){
       const x=xx((rand()+rand()+rand()-1.5)*7-1.54),y=rand()*h;
       line(x,y,x+rand()*3-1.5,y+rand()*141,rand()<.61?'#101b221d':'#c2ac8114',rand()*5+.41);
     }
     for(let i=0;i<5600;i++)rect(rand()*w,rand()*h,rand()*14,rand()*3.2,'#cab59f39');
   }
   const pixels=g.getImageData(0,0,w,h),data=pixels.data;
   for(let i=0;i<data.length;i+=4){let v=(rand()-.5)*(kind===2?24:15);data[i]+=v;data[i+1]+=v;data[i+2]+=v}g.putImageData(pixels,0,0);
   const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.wrapS=map.wrapT=kind===0?T.RepeatWrapping:T.ClampToEdgeWrapping;map.anisotropy=8;
   return map;
 }
 const maps=[texture(0),texture(1),texture(2),null,null,null,null],names=['CV8 舰岛与舷台','CV8 斑驳海军蓝','CV8 木质飞行甲板','CV8 炮械与索具','CV8 舰桥与探照灯','CV8 帆布与软木','CV8 螺旋桨铜合金'];
 const mats=maps.map((m,i)=>new T.MeshStandardMaterial({
   name:names[i],vertexColors:true,map:m,metalness:[.18,.2,.06,.49,.12,.03,.77][i],roughness:[.62,.61,.82,.44,.19,.94,.36][i],bumpMap:m,bumpScale:[.075,.09,.052,0,0,0,0][i],side:i===1?T.DoubleSide:T.FrontSide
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
 const rig=new NavalRig(batches,mats,[14.12,27.64,-34.76],rod)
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
   const stations=[
    [front,0,11.8,0,-117.35,-7.46],[-124.5,1.95,11.7,.46,-116.1,-7.94],
    [-121,3.61,11.56,1.17,-114.46,-8.19],[-115,5.84,11.2,2.72,-110.3,-8.29],
    [-106,7.41,10.94,4.42,-104,-8.42],[-95,8.97,10.73,6.33,-95,-8.5],
    [-84,10.13,10.61,8.06,-84,-8.5],[-72.4,10.95,10.41,9.5,-72.4,-8.5],
    [-72.28,10.97,9.04,9.53,-72.28,-8.5],[-57,11.95,9.04,11.4,-57,-8.5],
    [-42,12.5,9.04,12.18,-42,-8.5],[-26,12.7,9.04,12.69,-26,-8.5],
    [28,12.7,9.04,12.69,28,-8.5],[52,12.68,9.04,12.48,52,-8.5],
    [67,12.57,9.04,11.83,67,-8.2],[84,11.68,9.04,10.54,84,-7.19],
    [98,10.63,9.04,8.66,98,-5.81],[110,9.46,9.04,5.93,110,-4.04],
    [117,8.52,9.07,3.05,116,-2.11],[121,7.44,9.10,1.22,117,-1.3],
    [stern,6.33,9.14,0,117.35,-.94]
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
       const rows=[[6.33,9.14,stern],[6.33*.99,8.89,mix(stern,117.35,.05)],[6.33*.56,9.14*.71,mix(stern,117.35,.45)],[6.33*.11,9.14*.34,mix(stern,117.35,.9)],[0,0,117.35]];
       for(let n=1;n<rows.length;n++){
         let [w,y,z]=rows[n-1],[a,h,u]=rows[n];
         quad(grey,[-w,y,z],[-a,h,u],[a,h,u],[w,y,z])
       }
     }
     for(let [x,z] of [[3.61,101],[7.21,84]]){
       rod(rust,[s*x*.94,-6.18,z-19.51],[s*x,-7.09,z],.38,9);
       rod(rust,[s*x,-7.03,z-2.32],[s*x*.48,-3.94,z-4.66],.31,8);
     rig.screw(s*x,-7.08,z,()=>{
       rod(brass,[s*x,-7.08,z-.56],[s*x,-7.08,z+.94],.49,12,.24,6);
       for(let i=0;i<4;i++)oval(brass,s*x+.98*sin(i*pi/2),-7.08+.98*cos(i*pi/2),z,.55,.88,.12,8,6,[0,s*.46,-i*pi/2,'ZXY']);
     })
     }
     if(s===1)rig.rudder(0,-3.21,104.14,()=>beveled(rust,0,106.35,1.07,9.44,-8.49,-3.21,.28,.82))
     rod(rust,[s*11.81,-7.05,-26],[s*11.811,-7.06,53],.17);
     let a=s*4.13;
     rod(dark,[a-s*.68,8.29,-119.61],[a+s*.45,8.29,-119.61],.89,14,.68,0);
     rod(shadow,[a+s*.39,8.29,-119.61],[a+s*.55,8.29,-119.61],.47,12);
     rod(steel,[a+s*.6,8.62,-119.6],[a+s*.72,7.53,-118.26],.17);
     for(let u of sides)rod(dark,[a+s*.64,7.53,-118.26],[a+s*.62,7.58+u*.82,-118.32],.213,8,.29);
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
 // Widened waist, rounded flight-deck corners, folded antennae.
 const footprint=[[fd,9.34],[-121.5,10.11],[-116,10.16],[-110.3,11.7],[-92,11.84],[-76,12.73],[-55,13.04],[33,13.1],[70,12.35],[88,11.8],[121.1,11.72],[124.93,11.2],[ad,10.65]];
 function width(t){let j=1;while(j<footprint.length-1&&t>footprint[j][0])j++;let [a,b]=footprint[j-1],[c,d]=footprint[j];return mix(b,d,(t-a)/(c-a))}
 function platform(){
   const outline=footprint.map(([z,x])=>[-x,z]).concat(footprint.map(([z,x])=>[x,z]).reverse());
   plate(steel,outline,D-1.45,D-.035);plate(0xffffff,outline,D-.047,D,1,0,0,2);
   for(let s of sides){
     for(let x of [7.88*s]){
       box(dark,x,D+.004,-96.88,.49,.016,50.85);
       for(let q of sides)box(edge,x+q*.159,D+.017,-96.88,.047,.024,50.85);
     }
     for(let z of [-95,-93,-43,-41,12,14,38,40]){
       box(dark,10.74*s,D+.02,z,.89,.05,.52);
       box(grey,10.74*s,D+.044,z,.63,.036,.28);
     }
     for(let i=0;i<14;i++){
       let z=44.5+i*5.72,x=width(z)-.29;
       box(dark,x*s,D+.076,z,.44,.18,.27);
       if(s==1)rod(steel,[-x,D+.048,z],[x,D+.048,z],.026,5);
     }
     for(let j=1;j<footprint.length;j++){
       let [z,x]=footprint[j-1],[u,a]=footprint[j];
       for(let [y,r]of [[16.99,.086],[16.22,.111]])rod(y>16.5?edge:dark,[s*x,y,z],[s*a,y,u],r);
     }
     for(let z=-119.5;z<124.6;z+=2.73){
       let x=width(z);
       box(steel,s*(x+.42),15.91,z,1.19,.27,2.72);
       rod(grey,[s*(x-.44),14.91,z],[s*(x+.96),15.83,z],.083);
       box(dark,s*(x+.94),16.29,z,.091,.43,2.53);
       box(grey,s*(x+.96),16.35,z,.16,.62,.138);
       if(z<-96||z>105||z>-72&&z<-48){
          rod(steel,[s*x,16.72,z],[s*(x+2.14),16.41,z],.056);
          for(let i=0;i<4;i++)rod(dark,[s*(x+.46+i*.56),16.69-i*.09,z-1.37],[s*(x+.46+i*.56),16.69-i*.09,z+1.37],.033,5);
       }
     }
     for(let z of [-69,-36,35,68]){
       let x=width(z)+.4;
       box(steel,s*x,16.06,z,1.01,1.26,1.44);
       for(let r of sides)rod(dark,[s*x,16.24,z+r*.45],[s*(x+9.44),16.48,z+r*.13],.068,6,.043);
       for(let j=0;j<9;j++)rod(steel,[s*(x+j),16.27,z+(.45-.032*j)*(-1)**j],[s*(x+j+1),16.27,z-(.41-.032*j)*(-1)**j],.041,5);
     }
   }
   for(let z of [fd,ad])for(let i=-8;i<=8;i++){
     box(dark,i,16.76,z,.79,.46,.094);box(0xd19143,i,16.76,z+Math.sign(z)*.056,.18,.14,.058,null,4);
   }
 }
 function ladder(x,z,y,n){
   for(let a of sides)rod(grey,[x,y,z+.33*a],[x,y+.35*n,z+.33*a],.047);
   for(let i=0;i<n;i++)rod(edge,[x,y+.35*i,z-.33],[x,y+.35*i,z+.33],.038,5);
 }
 function hangar(){
   beveled(shadow,0,2.4,18.43,173.5,8.83,15.92,1.34);
   for(let s of sides){
     side=s;
     for(let [a,b,x] of [[-92,-73,9.19],[-73,-56,10.92],[-56,-33,11.83],[-33,39,12.34],[39,63,12.1],[63,84,11.37],[84,103,9.28]]){
        const count=Math.ceil((b-a)/8.72),step=(b-a)/count;
        box(steel,s*x,15.18,(a+b)/2,1.35,1.53,b-a);
        box(grey,s*x,9.27,(a+b)/2,.86,.48,b-a);
        for(let i=0;i<count;i++){
          let z=a+(i+.5)*step;
          box(grey,x*s,12.07,z-step/2,.77,6.31,.57);
          rod(steel,[s*x,10.47,z-step/2],[s*width(z),15.89,z-step/2],.16);
          if(s===1&&z>-34&&z<8||z<-78||z>87||i%4===3)box(0xffffff,x*s,12.08,z,.52,6.17,step,null,1);
          else{
            box(shadow,s*(x-.61),12.04,z,.23,5.71,step);
            let h=i%3===0?1.29:5.43;
            box(steel,s*x,14.65-h*.5,z,.36,h,step-.52);
            for(let j=0;j<h/.383;j++)box(grey,s*(x+.24),14.55-j*.383,z,.134,.17,step-.67);
          }
          for(let j=-1;j<=1;j++){
            box(shadow,s*(x+.66),15.24,z+step*j*.28,.16,.46,.78);
            box(edge,s*(x+.76),15.54,z+step*j*.28,.08,.08,.9);
          }
        }
     }
     for(let z=-62;z<=81;z+=2.68){
       let x=12.68-.031*Math.max(0,-z-36)-.036*Math.max(0,z-54);
       rod(black,[s*(x-.42),6.43,z],[s*(x+.11),6.43,z],.149,9);
     }
     for(let [z,x,y] of [[-119,3.38,11.55],[-113,4.87,11.3],[-107,5.77,10.88],[-100,6.44,10.76],[-94,7.21,10.51],[103,7.33,9.12],[110,6.92,9.12],[117,6.78,9.12],[121,5.98,9.16]]){
       box(steel,x*s,(y+15.91)/2,z,.56,15.91-y,.61);
       rod(grey,[x*s,y+.14,z],[s*width(z),15.94,z],.198);
       rod(steel,[x*s,y+.14,z],[0,15.81,z],.147);
       rod(steel,[x*s,y+.14,z],[x*s,15.81,z+(z<0?6:-6)],.113);
     }
     for(let z of [30.4,45.7,73.9,85.3]){
       let x=s*(z>70?12.48:13.34);
       oval(grey,x,10.72,z,1.06,.83,4.7);oval(dark,x,11,z,.96,.59,4.4);
       box(edge,x,11.41,z,1.09,.61,3.62);
       for(let e of sides){
         rod(grey,[x-s*1.53,11.04,z+e*2.87],[x+.28*s,13.91,z+e*2.87],.138);
         rod(dark,[x+.28*s,13.91,z+e*2.87],[x,11.28,z+e*2.87],.044);
       }
     }
     for(let z of [-54,-19,21,52,69])ladder(s*(z>60?11.98:12.86),z,9.47,17);
     for(let z of [-83,-64,-28,-22,-16,-10,-4,2,8,17,48,60,102,108,114]){
       let x=s*(width(z)+.42);
       for(let j of sides){
         rod(canvas,[x,14.52+j*.54,z-1.41],[x,14.52+j*.54,z+1.41],.139,7,.139,5);
         rod(canvas,[x,14.03,z+j*1.41],[x,15.03,z+j*1.41],.15,7,.15,5);
       }
       for(let i=-1;i<=1;i++)box(grey,x,14.5,z+1.17*i,.29,1.45,.124);
       for(let i of sides)rod(steel,[x,15.15,z+i*1.21],[x-s*.39,15.94,z+i*1.21],.094);
     }
   }
 }
 function batteries(){
   // Two forecastle Oerlikons under the flight deck lip.
   for(let s of sides){
     const x=s*2.3;
     cyl(steel,x,11.79,-122.05,1.21,.31,16);
     cyl(grey,x,12.5,-122.05,.21,1.21,8,.13);
     const gun=rig.gun(20,x,12.5,-122.05,-s*.208,.601,.264)
     gun.body(()=>box(grey,x,13.11,-122.47,.91,.92,.13,[0,-s*.28,0]))
     gun.barrels([0],[[dark,-.369,1.77,.085,8]])
     rail([[s*1.24,11.8,-124.26],[s*2.33,11.67,-123.77],[s*3.19,11.59,-122.91],[s*4.42,11.42,-119.22],[s*5.64,11.27,-115.01]],.73,.043);
   }
   // Eight open 5"/38 mounts on the four quarter galleries.
   for(let s of sides)for(let e of sides){
     const x=s*13.23,t=e<0?-82.35:98.21;
     box(steel,x,11.2,t,6.38,.73,16.95);box(grey,x+3*s,12.01,t,.24,1.43,16.95);
     for(let r of sides){
       let z=t+r*4.1;
       rod(steel,[x-s*4,6.9,z],[x+s*1.4,11,z],.53,9,.88);
       const gun=rig.gun(127,x,11.56,z,e<0?-s*.56:pi+s*.56,1.804,.1075)
       frame(x,11.56,z,e<0?-s*.56:pi+s*.56,()=>{
         cyl(dark,0,.19,0,2.42,.37,18);cyl(grey,0,.71,0,1.01,1.11,14,.82);
         gun.body(()=>{
         box(steel,0,1.51,.21,1.08,1.44,2.88);
         for(let q of sides){
           box(grey,q*.88,1.44,0,.25,1.51,2.85);
           cyl(steel,q*1.52,.87,.44,.39,.29,9);
           rod(dark,[q*.73,1.54,-.8],[q*.73,1.51,1.2],.153,7);
         }
         })
       });
       gun.barrels([0],[
         [steel,.43,3.32,.34,10,.24],[dark,3.31,6.65,.215,10,.127],[black,6.65,6.72,.093,8]
       ])
     }
     let aa=e<0?-63:51;
     box(steel,s*14.07,15.82,aa,2.74,.5,14.58);box(grey,s*15.37,16.42,aa,.195,1.16,14.51);
     for(let i=0;i<5;i++){
       let z=aa+(i-2)*2.74;
       cyl(steel,s*14.19,16.59,z,.29,1.23,9,.137);
       const gun=rig.gun(20,s*14.19,16.59,z,-s*pi*.5,.674,.37)
       gun.body(()=>box(grey,s*14.47,17.15,z,.13,1.06,.96))
       gun.barrels([0],[[dark,-.73,.59,.142,6],[black,.59,1.73,.062,8]])
       rod(steel,[12.43*s,13.89,z],[14.98*s,15.91,z],.115);
     }
   }
   for(let [x,z,rot]of [[13.42,-39.37,-.63],[13.42,16.33,-1.92],[-13.72,-73,1.22],[-13.72,63,2.2]]){
     const gun=rig.gun(28,x,16.78,z,rot,1.42,.313)
     frame(x,16.78,z,rot,()=>{
       cyl(steel,0,-.78,0,1.31,1.81,16,2.17);
       cyl(dark,0,.09,0,2.17,.23,16);
       for(let i=-5;i<=5;i++)box(grey,2.08*sin(i*.486),.67,2.08*cos(i*.486),1.1,1.05,.117,[0,i*.486,0]);
       cyl(grey,0,.69,0,.71,.93);
       gun.body(()=>box(steel,0,1.36,0,1.91,.57,1.72));
       gun.tilt(()=>{
         for(let j of [-.66,-.32,.32,.66])box(grey,j,1.81,.12,.24,.72,.48,[.36,0,0]);
       })
     })
     gun.barrels([-.66,-.32,.32,.66],[[dark,-1,.79,.13,6],[black,.79,2.68,.06,8]])
   }
 }
 function island(){
   const x=14.12;
   box(steel,x,16.59,-11.39,5.32,1.72,47.9);
   for(let z=-33;z<12;z+=4.83){
     rod(steel,[11.82,9.06,z],[16.42,16.42,z],.22,7);
     rod(steel,[11.98,12.11,z],[16.41,16.42,z],.13,7);
   }
   beveled(grey,x,-11.31,4.93,43.46,17.2,23.48,.77);
   beveled(steel,x,-24.46,5.24,16.71,23.42,25.47,.76);
   for(let s of sides){
     for(let i=0;i<21;i++){
       let z=-31.66+1.98*i;
       rod(dark,[x+s*2.39,20.22,z],[x+s*2.51,20.22,z],.154,9);
       if(i%4===0){
          box(dark,x+s*2.52,18.23,z,.14,1.86,.98);
          box(steel,x+s*2.58,18.21,z,.16,1.68,.82);
          rod(edge,[x+s*2.69,18.23,z-.25],[x+s*2.69,18.23,z+.03],.041);
       }
     }
     box(steel,x+s*2.71,21.97,-10.98,.83,.28,42.18);
     rail(Array.from({length:32},(_,i)=>[x+s*3.09,22.08,-31.82+i*1.338]),.89,.043);
     for(let z of [-24.36,-6.34,6.94])ladder(x+s*2.69,z,17.34,14);
   }
   // Island bridge with rounded weather shields, open overhead galleries and aft fly control.
   for(let [z,y,w,d] of [[-29.52,21.84,6.48,9.11],[-28.15,23.99,6.44,12.19],[-28.3,26.02,5.94,11.55],[6.46,23.47,6.26,7.72]]){
      beveled(edge,x,z,w,d,y-.23,y,.95);
      beveled(grey,x,z,w-.16,d-.21,y,y+1.03,1.02);
      if(z<0&&y<25){
        beveled(steel,x,z,w-1.14,d-1.03,y+.39,y+2.05,1.18);
        for(let i=-2;i<=2;i++)box(glass,x+i*.58,y+1.51,z-d/2+.54,.48,.61,.15,null,4);
        for(let s of sides)for(let j=0;j<6;j++)
          box(glass,x+s*(w*.5-.57),y+1.54,z-d*.5+2.05+j*.94,.16,.65,.82,null,4);
      }else{
        for(let s of sides)for(let i=-2;i<=2;i++){
          let z0=z+i*1.22;
          rod(dark,[x+s*2.47,y+.93,z0],[x+s*2.47,y+1.5,z0],.068);
          rod(steel,[x+s*2.31,y+1.52,z0],[x+s*2.73,y+1.66,z0],.14);
        }
      }
   }
   // Massive trunk and the three funnel cap grilles.
   beveled(grey,x,-3.54,4.63,19.67,23.23,31.88,1.22,.961);
   beveled(dark,x,-3.54,4.57,18.79,31.83,32.22,1.07);
   for(let z of [-9.6,-3.55,2.5]){
     oval(black,x,32.22,z,1.86,.34,2.8,16);
     for(let j=-4;j<=4;j++){
       let h=1.78*Math.sqrt(1-j*j/22);
       curve(steel,[[x-h,32.32,z+j*.55],[x,32.91,z+j*.55],[x+h,32.32,z+j*.55]],.066);
     }
   }
   for(let s of sides){
      let a=x+s*2.36;
      for(let z of [-11.56,-4.94,1.28,3.81])rod(steel,[a,23.42,z],[a,31.87,z],.108);
      box(edge,a,30.82,-3.61,.83,.19,18.41);
      rail(Array.from({length:12},(_,j)=>[a+s*.38,30.91,-12.54+j*1.62]),.71,.037);
      ladder(a+s*.12,-.86,23.51,22);
      for(let z of [-20.1,-9.18,1.7,8.12]){
         let X=x+s*2.64,Y=z<-15?25.57:24.19;
         cyl(steel,X,Y-.54,z,.72,1.04,13,1.37);hoop(X,Y,z,1.31,.75,12);
         cyl(grey,X,Y+.57,z,.19,1.12);
         rod(steel,[X-s*.45,Y+1.4,z],[X+s*.38,Y+1.4,z],.46,12);
         rod(0x97b8c2,[X+s*.35,Y+1.4,z],[X+s*.47,Y+1.4,z],.422,14,.422,4);
         for(let j=-1;j<=1;j++)rod(dark,[X+s*.49,Y+1.03,z+j*.19],[X+s*.49,Y+1.77,z+j*.19],.029);
      }
   }
   for(let [z,y]of [[-28.13,26.42],[8.43,24.84]]){
      cyl(steel,x,y+.58,z,1.51,1.19,16);box(grey,x,y+1.91,z,2.43,1.61,2.19);
      box(dark,x,y+2.11,z,4.26,.5,.62);
      for(let s of sides)box(edge,x+s*2.02,y+2.16,z,.48,.73,.89);
      radar(x,y+3.33,z,z>0?pi:0,2.87,false);
   }
   let mz=-21.73;
   rod(grey,[x,24,mz-1],[x,37.23,mz],.31,9,.18);
   for(let s of sides){
      rod(steel,[x+s*1.95,23.3,mz+3.93],[x,37,mz],.226,8,.172);
      rod(steel,[x,31.77,mz],[x+s*8.36,35.41,mz],.099);
      wire([x+s*8.25,35.41,mz],[x,40.87,mz],.31,.033);
      for(let i=0;i<5;i++)wire([x+s*(4.41+i*.89),35.41,mz],[x+s*1.72,23.96,mz-8.8+i*.49],.62,.027);
   }
   cyl(steel,x,35.36,mz,2.61,.23,10);hoop(x,35.49,mz,2.51,.76,12);
   rod(steel,[x,35.49,mz],[x,45.82,mz],.17,8,.048);
   for(let [y,w]of [[35.39,8.71],[41.64,3.42]]){
     rod(steel,[x-w,y,mz],[x+w,y,mz],.093);
     for(let s of sides)wire([x+s*w,y,mz],[x,y+2.71,mz],.14,.029);
   }
   radar(x,36.29,mz+1,.08,4.58,false);
   wire([x,41.67,mz],[x,39.99,6.17],.33,.048);
   // Hose racks, floodlights, signal lockers and forward deck winch controls.
   for(let j=0;j<6;j++){
     let z=-30.31+j*6.63;
     box(steel,11.28,17.92,z,.46,1.42,1.3);
     box(edge,11.21,18.71,z,.49,.15,1.35);
     for(let k=-2;k<3;k++)box(dark,11.04,18.08+.135*k,z,.081,.08,.91);
     rod(dark,[11.12,18.22,z+1.31],[11.54,18.22,z+1.31],.47,14);
     for(let k=-1;k<2;k++)rod(grey,[11.06,18.38,z+1.31+k*.24],[11.06,17.5,z+1.31+k*.24],.055);
   }
   for(let z of [-25.43,-19.33,-3.82,6.83]){
     rod(steel,[x-3.26,21.82,z],[x-3.26,22.87,z],.108);
     rod(grey,[x-3.15,22.95,z],[x-3.54,22.74,z],.245,9);
     rod(0xf1d49e,[x-3.54,22.74,z],[x-3.57,22.73,z],.209,9,.209,4);
   }
   // Aft lattice crane, hoist winch, reeved rigging.
   const z0=13.62;
   cyl(grey,x,19.83,z0,.71,5.32,12,.49);
   cyl(dark,x,22.55,z0,.88,.32,11);
   rod(steel,[x,22.51,z0],[x,27.47,z0],.19);
   for(let s of sides){
     for(let i=0;i<=10;i++){
       let r=.57-i*.034;
       let X=x+s*r;
       for(let q of sides){
         if(i<10){
           rod(steel,[X,22.73+q*r+i*.53,z0+i],[X-s*.034,23.26+q*(r-.034)+i*.53,z0+i+1],.083);
           rod(steel,[X,22.73+q*r+i*.53,z0+i],[X-s*.034,23.26-q*(r-.034)+i*.53,z0+i+1],.058);
         }
         rod(steel,[X,22.73+q*r+i*.53,z0+i],[x-s*r,22.73+q*r+i*.53,z0+i],.057)
       }
     }
     wire([x+s*.2,27.42,z0],[x+s*.25,28.25,z0+10],.22,.053);
   }
   rod(black,[x,28.05,z0+10],[x,23.72,z0+10],.056);
   cyl(dark,x,23.6,z0+10,.21,.44);
   // Flagstaff and shaped 48-star-era ensign in the wind.
   rod(steel,[x,24.11,6.17],[x,40.46,6.17],.085,6,.048);
   const p=(u,v)=>[x+.36*sin(8*u+.46*v)*u,40.31-2.24*v+.23*sin(9*u)*u-u*.24,6.17+u*4.03];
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

 hull();hangar();platform();batteries();island();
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
     let b=batches[k],power=[.53,.18,.16,.47,.25,.33,.28][k];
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



