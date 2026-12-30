// IJN Akagi, December 1941. Units metres, port -X, forward -Z, Y=mean water level.
import * as T from 'three';
import {NavalRig} from './airNavalRig.js'
export function akagi(){
 const ship=new T.Group();ship.name='赤城 1941.12.07';
 const D=18.5,front=-131.5,stern=129.17,fd=-122,ad=127.17,cv=41;
 ship.userData={flightDeck:D,front:fd,back:ad};
 const grey=0x818586,steel=0x5d6469,edge=0xa0a5a7;
 const pi=Math.PI,tau=2*pi,sides=[-1,1], V=(x,y,z)=>new T.Vector3(x,y,z), axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin,abs=Math.abs,mix=(a,b,t)=>a+(b-a)*t;
 const dark=0x45494d,light=0xc3c4bc,shadow=0x242b35,black=0x151b24,glass=0x213d4c,canvas=0xafa18f,ochre=0x917d5c,rust=0x824332,brass=0xb9975b;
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
     for(let n=0;n<2;n++){
       g.save();g.translate(0,n*256);
       rect(0,0,w,256,'#777d80');
       rect(0,117,w,22,'#6d7579');
       rect(0,139,w,117,'#76372e');
       for(let j=5;j<256;j+=13){
          rect(0,j,w,.65,'#1d242b71');rect(0,j+1,w,.8,'#ffffff42');
          for(let i=j%26*4;i<w;i+=80)rect(i,j,.88,13,'#1d262d51');
       }
       for(let j=0;j<580;j++){
         let x=rand()*w,y=rand()*127,t=3+36*rand(),v=g.createLinearGradient(x,y,x,y+t);
         v.addColorStop(0,'#4c342673');v.addColorStop(1,'#49302000');rect(x,y,rand()*3+.3,t,v);
       }
       g.restore();
     }
   }else{
     const yy=z=>(z+136)/272*h,xx=x=>(x+17)/34*w,white='#eeeede';
     const stripe=(x,z,u,v,r=.27,col=white)=>line(xx(x),yy(z),xx(u),yy(v),col,r*w/34);
     rect(0,0,w,h,'#b19572');
     for(let j=0;j<w;j+=5.36){
       for(let y=-rand()*160;y<h;y+=158){
         rect(j,y,5.36,158,rand()<.55?'rgba(255,220,175,'+(rand()*.39+.08)+')':'rgba(71,44,27,'+rand()*.41+')');
         rect(j,y,5.36,.87,'#3727149e');rect(j+2.13,y+2,1.42,1.24,'#2c1a0f9e');
         for(let t=0;t<3;t++){let x=j+rand()*5;line(x,y,x+.23,y+rand()*148,'#49342538',.71)}
       }
       rect(j,0,.74,h,'#36261994');rect(j+1,0,.8,h,'#ffefcb42');
     }
     for(let [a,b] of [[-135,-105.4],[98.5,136]]){
       rect(0,yy(a),w,yy(b)-yy(a),'#777c80');
       for(let y=yy(a);y<yy(b);y+=51){
         rect(0,y,w,.95,'#191d217b');rect(0,y+1,w,.97,'#ffffff5f');
         for(let x=yy(a)%128;x<w;x+=135)rect(x,y,.95,51,'#1d262d51');
       }
     }
     for(let s of sides)for(let x of [6.8,11.6,14.3])for(let z=-119;z<126;z+=2.5){
       let u=xx(x*s),v=yy(z);g.fillStyle='#443528';g.beginPath();g.arc(u,v,2.54,0,tau);g.fill();
       line(u-2,v,u+2,v,'#a8957c',1.32);
     }
     for(let [x,z,l,d,t] of [[.31,-46.55,15.96,13.1,2.7],[0,10.25,13.19,12.66,.83],[0,75.63,12.86,11.86,.75]]){
       const points=[[-l/2+t,-d/2],[l/2-t,-d/2],[l/2,-d/2+t],[l/2,d/2-t],[l/2-t,d/2],[-l/2+t,d/2],[-l/2,d/2-t],[-l/2,-d/2+t]];
       g.beginPath();points.forEach(([a,b],j)=>j?g.lineTo(xx(x+a),yy(z+b)):g.moveTo(xx(x+a),yy(z+b)));g.closePath();g.fillStyle='#6b7379ed';g.fill();
       for(let [s,col] of [[17,'#23272b'],[12,'#878c8b'],[7,'#bfc0b7'],[3,'#252a30']]){g.strokeStyle=col;g.lineWidth=s;g.stroke()}
       for(let i=-d/2+1;i<d/2-.5;i+=1.15)stripe(x-l/2+t,z+i,x+l/2-t,z+i,.021,'#33393d');
       for(let i=-l/2+t;i<l/2-t;i+=.28)for(let v of sides)stripe(x+i,z+v*d/2-.046,x+i,z+v*d/2+.046,.058,'#2d2e2c')
     }
     stripe(0,fd+.64,0,ad-.18,.73);
     stripe(0,fd+.64,0,ad-.18,.09,'#6e7472');
     for(let s of sides){
       for(let z=-120;z<95;z+=4.93)stripe(s*8.08,z,s*8.08,z+2.91,.62);
       for(let i=1;i<=3;i++)stripe(s*i*1.69,-80,s*.3,-102,.29);
       for(let i=1;i<=3;i++)stripe(s*i*1.26,40.7,s*.3,24.6,.23);
       stripe(s*11.31,-67,s*9.13,-119,.38);
     }
     for(let z of [-68.7,-35.6,18.7,41.2,65.6,87.8,96.6])stripe(-12.4,z,12.4,z,.24);
     for(let [x,z,r] of [[0,75.63,7.55]]){
       g.beginPath();g.arc(xx(x),yy(z),r*w/34,0,tau);g.lineWidth=7;g.strokeStyle='#f5f0dcde';g.stroke();
     }
     for(let j=0;j<10;j++)rect(0,yy(ad-10.75+1.075*j),w,32.5,j%2===0?'#a33229':white);
     for(let i=0;i<6900;i++){
       const x=xx((rand()+rand()+rand()-1.5)*7.3),y=rand()*h;
       line(x,y,x+rand()*4-2,y+rand()*152,rand()<.72?'#211d1b25':'#ead8ac15',rand()*5+.41);
     }
     for(let i=0;i<6200;i++)rect(rand()*w,rand()*h,rand()*12,rand()*2.81,'#cab59f47');
   }

   const pixels=g.getImageData(0,0,w,h),data=pixels.data;
   for(let i=0;i<data.length;i+=4){let v=(rand()-.5)*(kind===2?24:15);data[i]+=v;data[i+1]+=v;data[i+2]+=v}g.putImageData(pixels,0,0);
   const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.wrapS=map.wrapT=kind===0?T.RepeatWrapping:T.ClampToEdgeWrapping;map.anisotropy=8;
   return map;
 }
 const maps=[texture(0),texture(1),texture(2),null,null,null,null],names=['赤城 舰岛与舷台','赤城 吴海军工厂灰','赤城 木质飞行甲板','赤城 炮械与索具','赤城 舰桥与探照灯','赤城 帆布与木艇','赤城 螺旋桨铜合金'];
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
 const rig=new NavalRig(batches,mats,[-14.1,25.46,-15.16],rod)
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


 function ladder(x,z,y,n){
   for(let a of sides)rod(grey,[x,y,z+.33*a],[x,y+.35*n,z+.33*a],.047);
   for(let i=0;i<n;i++)rod(edge,[x,y+.35*i,z-.33],[x,y+.35*i,z+.33],.038,5);
 }
 function hull(){
   const stations=[
    [front,0,7.93,0,-126.45,-7.53],[-129.3,1.78,7.81,.63,-124.7,-8.04],
    [-125,3.75,7.53,1.63,-121.9,-8.24],[-115,6.2,7.31,3.97,-114.63,-8.35],
    [-106,7.83,7.29,5.63,-106,-8.5],[-95,9.53,7.29,7.81,-95,-8.63],
    [-83,11.37,7.29,10.08,-83,-8.71],[-71,12.68,7.29,11.94,-71,-8.71],
    [-56,13.7,7.29,14.15,-56,-8.71],[-46,13.97,7.29,15.18,-46,-8.71],
    [-29,14.26,7.29,15.66,-29,-8.71],[30,14.26,7.29,15.66,30,-8.71],
    [50,14.08,7.29,15.23,50,-8.71],[65,13.73,7.29,14.12,65,-8.61],
    [74,13.22,7.29,12.29,74,-8.39],[81,12.67,7.29,11.43,81,-7.99],
    [91,11.79,7.29,9.57,91,-7.12],[103,10.46,7.29,6.64,103,-5.69],
    [113,8.87,7.29,4.04,113,-4.7],[122,6.44,7.29,1.82,121,-2.57],
    [127.5,3.24,7.37,.67,124,-1.71],[stern,0,7.43,0,125.38,-1.41]
   ];
   function breadth(z,t=1){
     let i=1;while(i<stations.length-1&&z>stations[i][0])i++;
     const a=stations[i-1],b=stations[i];return mix(a[t],b[t],(z-a[0])/(b[0]-a[0]));
   }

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
     for(let [x,z] of [[3.15,106],[7.5,89]]){
       rod(rust,[s*x*.93,-6.11,z-24],[s*x,-7.14,z],.42,9);
       rod(rust,[s*x,-7.14,z-2],[s*x*.54,-3.41,z-5],.35,8);
     rig.screw(s*x,-7.14,z,()=>{
       rod(brass,[s*x,-7.14,z-.6],[s*x,-7.14,z+.98],.52,12,.27,6);
       for(let i=0;i<3;i++)oval(brass,s*x+1.02*sin(i*tau/3),-7.14+1.02*cos(i*tau/3),z,.58,1.03,.137,10,6,[0,s*.47,-i*tau/3,'ZXY']);
     })
     }
     rig.rudder(s*2.44,-3.21,109.83,()=>beveled(rust,s*2.44,112,1,8.52,-8.47,-3.21,.27,.74))
     rod(rust,[s*14.14,-7.16,-37],[s*14.15,-7.18,43],.19);
     for(let y of [3.5,6.31])for(let z=-113;z<124;z+=2.37){
       const a=breadth(z),b=breadth(z,3);
       const x=mix(a,b,y<4?.69:.13);
       if(y>4&&z>60&&z<100)continue;
       rod(shadow,[s*(x-.13),y,z],[s*(x+.071),y,z],.205,9);
       rod(black,[s*(x+.07),y,z],[s*(x+.09),y,z],.146,8);
     }
     let x=s*3.28;
     rod(steel,[x-s,5.15,-125.35],[x+s*.57,5.15,-125.35],.79,14,.62);
     rod(black,[x+s*.56,5.15,-125.35],[x+s*.61,5.15,-125.35],.46,12);
     rod(dark,[x+s*.53,5.37,-125.43],[x+s*.62,4,-124.6],.16);
     for(let u of sides)rod(dark,[x+s*.62,4,-124.6],[x+s*.57,4+u*.82,-124.63],.174,8,.25);
     for(let z of [-117,-110,114,122]){
       cyl(grey,s*2.5,7.88,z,.82,1.2,12,.54);
       cyl(dark,s*2.5,8.51,z,.81,.14);
     }
     for(let [a,b] of [[-127,-94],[-92,54],[57,62],[95,127]]){
       let pts=[];
       for(let z=a;z<=b;z+=1.87)pts.push([s*(breadth(z)-.15),breadth(z,2)+.05,z]);
       rail(pts,.84,.046)
     }
     for(let z of [65.7,79.4,90.8]){
       let x=s*(breadth(z)-.43);
       box(grey,x,7.58,z,1.8,2.22,7.14);
       cyl(dark,x,7.27,z,2.5,.32,20);
       const dir=-s*(pi/2+Math.atan2(2.33,8.8))
       const gun=rig.gun(200,x,8.2,z,dir,-.055,.094,2.4)
       gun.body(()=>frame(x,8.2,z,dir,()=>{
         cyl(grey,0,.07,-.2,2.27,2,24)
         cyl(steel,0,1.067,-.2,2.31,.092,24)
         box(dark,0,.08,-2.437,1.26,1.41,.221)
         oval(steel,0,.16,-2.48,.561,.567,.311,14)
         for(const j of sides)box(steel,j*.667,.111,-2.413,.105,1.668,.26)
       }))
       gun.barrels([0],[
         [steel,2.15,4.72,.42,12,.26],[grey,4.617,9.058,.23,12,.16],[black,9.04,9.103,.106,10]
       ])
     }
   }
   rod(brass,[0,7.46,-130.78],[0,7.46,-131.48],.47,18,.48,6);
   for(let i=0;i<16;i++)oval(brass,.28*sin(i*pi/8),7.46+.28*cos(i*pi/8),-131.51,.059,.219,.075,8,6,[0,0,-i*pi/8]);
   oval(0xc3a04d,0,7.46,-131.55,.117,.117,.079,10,6);
   for(let [z,w,d] of [[-72,18,42],[-14,23,79],[37,22,27],[76,16,53]]){
     beveled(grey,0,z,w,d,7.26,12.26,1.22);
     beveled(steel,0,z,w+.84,d+.6,12.26,12.56,.71);
     for(let s of sides){
       let x=s*w/2;
       for(let t=z-d/2+2;t<z+d/2-2;t+=1.83){
         rod(shadow,[x,10.92,t],[x+.05*s,10.92,t],.18,9);
         if(t%9<1&&t>0)box(edge,x,9.4,t,.19,3.96,.12);
       }
     }
   }
   for(let [z,w,d] of [[-76,19.6,32],[-25,23.8,72],[32,23.5,43],[62,18,17]]){
     beveled(grey,0,z,w,d,12.4,17.91,1.24);
     for(let s of sides){
       let pts=[];
       for(let t=z-d/2+2;t<z+d/2-1;t+=2.31){
         let x=s*w/2;
         pts.push([x+s*1.15,14.74,t]);
         box(steel,x+s*.55,14.59,t,1.4,.26,2.31);
         rod(dark,[x,13.6,t],[x+s*1,14.57,t],.068);
         box(shadow,x,15.91,t,.12,.66,1.31);
         for(let h of [-.22,0,.22])box(grey,x,15.9+h,t,.23,.1,1.3);
         if(abs(t%7)<2)box(edge,x,13.41,t,.29,1.74,.76);
       }
       rail(pts,.86,.035);
     }
   }
 }
 const footprint=[[fd,9.56],[-111,10.1],[-77.3,13.5],[-61.74,14.46],[-42,15.25],[35,15.25],[76,14.89],[96.6,14.28],[116.42,11.7],[ad,11.57]];
 function width(t){let j=1;while(j<footprint.length-1&&t>footprint[j][0])j++;let [a,b]=footprint[j-1],[c,d]=footprint[j];return mix(b,d,(t-a)/(c-a))}
 function flight(){
   const outline=footprint.map(([z,x])=>[x,z]).concat(footprint.slice().reverse().map(([z,x])=>[-x,z]));
   plate(steel,outline,D-.77,D-.08);plate(0xffffff,outline,D-.08,D,1,0,0,2);
   for(let s of sides){
     curve(edge,footprint.map(([z,x])=>[s*x,D-.095,z]),.081);
     for(let z=-117;z<125;z+=3.46){
       const w=width(z);
       rod(steel,[s*(w-4.51),16.57,z],[s*(w-.15),17.87,z],.123);
       if(z>70||z<-92)box(dark,0,17.55,z,w*2-.35,.38,.33);
       if((z>87&&z<110)||(z<-62&&z>-108)){
         box(grey,s*(w+.25),17.55,z,.65,.23,3.36);
         for(let x of [.3,.6,.9,1.2,1.5])rod(steel,[s*(w+x),17.57,z-1.73],[s*(width(z+3.46)+x),17.57,z+1.73],.022,4);
         for(let d of [-1.73,-.86,0,.86])rod(edge,[s*(w+.21),17.56,z+d],[s*(w+1.55),17.59,z+d],.039,4);
       }
     }
     for(let [x,z,h] of [[5,-116,7.29],[5.65,-106,7.29],[7,-95,7.29],[7.47,73,12.42],[7.47,84,12.42],[7.47,95,12.42],[6.57,104,7.29],[5.03,114,7.29],[3.03,121,7.29]]){
       box(grey,s*x,(h+17.72)/2,z,.8,17.72-h,.85);
       for(let u of sides){
         rod(steel,[s*x,15.18,z],[s*x,17.77,z+u*3.44],.131);
         rod(steel,[s*x,15.83,z],[s*x+u*3.53,17.77,z],.196);
       }
       if(z>80)ladder(s*(x+.52),z,h,~~((17.7-h)/.35));
     }
     for(let z of [-74,-59,-12,38,58,75,88]){
       const w=width(z);
       box(grey,s*(w+.54),17.02,z,1.61,.39,4.53);
       if(z>70||z<-49)rail([[-2],[0],[2]].map(([v])=>[s*(w+1.33),17.16,z+v]));
     }
     for(let z of [-35,52,69,83]){
       let x=s*(width(z)+.91);
       box(grey,x-s,16.12,z,3.42,1.21,1.47);
       rod(steel,[x,16.41,z],[x+s*11.8,16.1,z],.133,8,.054);
       for(let u of sides)rod(steel,[x,16.41,z+u*.7],[x+s*8.9,16.17,z],.056);
       if(z>60)wire([x+11.7*s,16.1,z],[s*(width(z===69?52:69)+12.61),16.1,z===69?52:69],.39,.024,7);
     }
   }
   for(let s of sides)for(let [x,a,b,y] of [[7.41,73,95,12.3],[5.08,104,114,7.29],[5.13,-116,-106,7.31]]){
     for(let j=a;j<b-2;j+=11){
       for(let k of sides)rod(steel,[s*x,y+.26,k>0?j:j+10.1],[s*x,17.47,k<0?j:j+10.1],.136);
     }
   }
   for(let z of [18,38,47.7,56,64.8,85.26,95.6]){
     rod(black,[-13.14,D+.05,z],[13.14,D+.05,z],.034,5);
     for(let s of sides)box(steel,13.42*s,D+.07,z,.74,.145,.55);
   }
 }
 // Large single starboard uptake with a flattened oval outlet rolled downward.
 function funnel(){
   let ring=(x,y,tilt,w,d)=>Array.from({length:44},(_,i)=>{
     let a=i*tau/44;return [x+w*sin(a)*sin(tilt),y+w*sin(a)*cos(tilt),-17.85+d*cos(a)]
   });
   let rows=[[10.7,14.45,0,2.65,11.87],[14.42,14.45,0,2.65,11.7],[16.56,14.06,.4,2.53,10.91],[18,13.26,.75,2.46,10.56],[19.02,11.93,1,2.41,10.15],[19.67,10.88,1.12,2.32,9.71]];
   for(let j=1;j<rows.length;j++){
     let a=ring(...rows[j-1]),b=ring(...rows[j]);
     for(let i=0;i<44;i++){let t=(i+1)%44;quad(j<4?grey:shadow,a[i],b[i],b[t],a[t],3)}
     curve(j<4?steel:black,b.concat([b[0]]),.089);
     for(let i=0;i<44;i+=4)rod(steel,a[i],b[i],.041);
   }
   let a=ring(...rows.at(-1));
   for(let i=0;i<44;i++){
     let t=(i+1)%44;quad(black,a[i],a[t],[19.61,10.93,-17.85],[19.64,10.94,-17.84],3);
   }
   for(let i=1;i<22;i++)rod(dark,a[i],a[44-i],.073);
   for(let z of [-26.5,-19,-10.3]){
     rod(steel,[12.7,8.3,z],[18,10.88,z],.213);
     curve(dark,[[12,16.4,z],[15.6,17,z],[18.12,16.26,z],[20.01,14.21,z],[21.17,11.6,z]],.115,8);
   }
 }
 function aa(x,y,z,s,big){
   let r=big?2.99:1.61;
   cyl(steel,x,y,z,r,.42,20);
   box(steel,x-1.84*s,y,z,5,.36,1.78*r);
   for(let a of sides)rod(dark,[x-6.5*s,y-3.83,z+a],[x+.44*s,y-.17,z+a],.17);
   hoop(x,y+.22,z,r,.64,13,s>0?-.34:-pi-.34,s>0?pi+.34:.34);
   cyl(dark,x,y+.65,z,r*.47,.92,16,r*.33);
   const f=big?1:.51
   const gun=rig.gun(big?120:25,x,y+1.22,z,-s*1.42,f*.5,.242)
   frame(x,y+1.22,z,-s*1.42,()=>{
     gun.body(()=>{
       box(grey,0,.02,0,f*2.66,f*1.17,f*1.95);
       for(let t of sides)box(dark,t*1.35*f,.34*f,.68*f,.2*f,.3*f,.78*f);
     })
     gun.tilt(()=>{
       for(let t of sides)box(steel,t*f*.57,.58*f,.16,f*.76,f*.59,f*1.78);
     })
   })
   gun.barrels([-.57*f,.57*f],[
      [steel,0,2.71*f,.23*f,9,.16*f],[grey,2.63*f,5.57*f,.154*f,9,.1*f],[black,5.55*f,5.7*f,.116*f,8]
   ])
 }
 function battery(){
   for(let s of sides){
     for(let z of s>0?[4.19,18.87,47.59]:[4.19,18.87,46.72])aa(s*16.33,12.58,z,s,true);
     for(let z of [-57.21,-48.94,-36.21,55.5,62.1,70.41,79.46])aa(s*(width(z)+1.47),16.04,z,s,false);
   }
 }

 function island(){
   // Port-side bridge, narrow inboard face; cantilevered platforms outboard.
   beveled(grey,-13.49,-8.66,4.27,14.29,12.22,21.39,1.12);
   for(let z of [-14.2,-7.7,-3.3]){
     rod(steel,[-11.07,12.3,z],[-16.12,18.3,z],.35);
     box(dark,-13.23,18.89,z,4.14,.39,.31);
   }
   for(let [x,z,w,d,y,h] of [[-13.86,-8.74,4.77,9.86,21.36,2.54],[-14.1,-9.81,5.2,9.24,23.91,2.19],[-14.16,-9.12,4,6.55,26.13,1.01]]){
     beveled(grey,x,z,w,d,y,y+h,.94);
     if(h>1.1){
       for(let s of sides){
         for(let t=-d/2+1.28;t<d/2-1;t+=.85)box(glass,x+s*w/2,y+h-.66,z+t,.09,.82,.69,null,4);
         for(let t=-w/2+1.29;t<w/2-1;t+=.8)box(glass,x+t,y+h-.66,z+s*d/2,.67,.84,.09,null,4);
         for(let t of sides)box(glass,x+s*(w/2-.47),y+h-.66,z+t*(d/2-.47),.1,.81,1.18,[0,-t*s*pi/4,0],4);
       }
     }
     beveled(steel,x,z,w+.83,d+.89,y+h-.17,y+h+.06,.89);
   }
   for(let y of [21.39,23.93,27.24]){
     const x=-14.01,z=-9.16,w=y>26?2.55:3.13,d=y>26?3.62:5.33;
     beveled(grey,x,z,w*2,d*2,y-.21,y,.83);
     let pts=[];
     for(let s of sides){
       pts.push([x-s*(w-.81),y,z+s*d],[x+s*(w-.81),y,z+s*d],[x+s*w,y,z+s*(d-.81)],[x+s*w,y,z],[x+s*w,y,z-s*(d-.81)]);
     }
     rail(pts.concat([pts[0]]),.86,.038);
   }
   for(let z=-14.4;z<-2.1;z+=1.21){
     for(let y of [15.91,20.3])rod(shadow,[-15.43,y,z],[-15.69,y,z],.213,10);
     rod(grey,[-15.64,13.51,z],[-15.64,17.65,z],.053);
   }
   box(steel,-15.65,15.02,-8.6,1.76,.3,13.4);
   rail(Array.from({length:10},(_,i)=>[-16.48,15.16,-14.8+1.4*i]),.79);
   ladder(-16.57,-7.53,15.04,18);
   ladder(-11.14,-5.8,18.5,15);
   for(let [x,z] of [[-12.71,-11.17],[-15.61,-11.17],[-14.04,-6.57]]){
     cyl(steel,x,27.58,z,.23,.91);
     rod(dark,[x-.32,28.08,z],[x+.33,28.08,z],.14,8);
     for(let s of sides)rod(grey,[x+s*.19,28.16,z+.26],[x+s*.19,28.16,z-.27],.091,8,.15);
   }
   cyl(steel,-14,27.86,-8.82,1.03,1.51);
   cyl(grey,-14,28.82,-8.82,1.11,.85,18,.86);
   oval(grey,-14,29.24,-8.82,.79,.36,.79,12);
   rod(grey,[-16.06,28.85,-8.82],[-11.93,28.85,-8.82],.21,12);
   for(let z of [-17.81,-.44]){
     cyl(steel,-14.47,18.44,z,1.52,.44);
     hoop(-14.47,18.61,z,1.51,.73);
     cyl(dark,-14.47,19.17,z,.31,1.02);
     rod(grey,[-14.11,19.93,z],[-14.96,20.08,z-.25],.58,16);
     rod(0x85a2a9,[-14.96,20.08,z-.25],[-15,20.09,z-.26],.49,16,.49,4);
   }
   const x=-14.03,z=1.71;
   cyl(grey,x,24.14,z,.21,17.1,10,.098);
   cyl(shadow,x,35.01,z,.098,5.23,8,.05);
   for(let s of sides){
     rod(grey,[x+s*1.3,18.47,z+1.51],[x,30.49,z],.15,8,.091);
     rod(dark,[x,30.05,z],[x+s*4.6,31.27,z],.104,6,.064);
     wire([x,34.16,z],[x+s*4.56,31.28,z],.077,.022);
     for(let i=0;i<6;i++)wire([x+s*(1.01+.65*i),30.3+.17*i,z],[x+s*.93,20.22,z-.93+i*.16],.12,.019,4);
     wire([x,31,z],[x+s*.54,26.34,-7],.13,.027);
   }
   for(let q=0;q<7;q++)rod(edge,[x-.57,22+q*.99,z+.55],[x+.56,22+q*.99,z+.55],.051);
   wire([x,35,z],[x,25.99,-9.76],.14,.023);
   // Small naval ensign, with folds aligned to the apparent wind.
   for(let i=0;i<16;i++){
     const pt=(j,k)=>[x+.16*sin(j*.61),34.13-.078*k-.024*j,z+j*.116];
     for(let v=0;v<15;v++){
       let u=(i-6)*.116,t=(v-7)*.078,red=Math.hypot(u,t)<.27||cos(Math.atan2(t,u)*16)>0;
       const a=pt(i,v),b=pt(i+1,v),c=pt(i+1,v+1),d=pt(i,v+1),col=red?0xa33832:0xede9dc;
       quad(col,a,b,c,d,5);quad(col,d,c,b,a,5)
     }
   }
 }
 function tenders(){
   for(let s of sides)for(let [x,y,z] of [[10.27,8.52,-73],[9.14,8.45,-87],[9.08,8.56,103],[10.36,13.38,78],[10.13,13.38,92]]){
     frame(s*x,y,z,0,()=>{
       oval(steel,0,-.24,0,1.28,.83,5.86,14,5);
       oval(ochre,0,.13,0,1.24,.47,5.64,14,5);
       oval(canvas,0,.42,0,1.19,.53,5.43,14,5);
       for(let a of sides){
         box(grey,0,-.82,a*2.72,2.36,.43,.29);
         rod(steel,[-s*1.31,-.86,a*2.61],[0,2.26,a*2.61],.104);
         rod(shadow,[0,.92,a*2.61],[0,2.26,a*2.61],.038);
       }
     })
   }
 }
 hull();flight();funnel();island();battery();tenders();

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



