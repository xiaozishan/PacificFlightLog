// Japanese 1A type military cargo transport, 1943. Metres, +X starboard, -Z forward, mean waterline at Y=0.
import * as T from 'three';
import {NavalRig} from './airNavalRig.js'
export function maru(){
 const ship=new T.Group();ship.name='第一次戦時標準船 1A 型';
 const D=4.55,front=-67.95,stern=67.95,cv=1943;
 ship.userData={length:135.9,beam:17.8,freeboard:D};
 const grey=0x888986,steel=0x606260,edge=0xb9b6ac;
 const pi=Math.PI,tau=2*pi,sides=[-1,1], V=(x,y,z)=>new T.Vector3(x,y,z), axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin,abs=Math.abs,mix=(a,b,t)=>a+(b-a)*t;
 const dark=0x494943,light=0xc3c4bc,shadow=0x242b35,black=0x151b24,glass=0x213d4c,canvas=0xafa18f,ochre=0x917d5c,rust=0x824332,brass=0xb9975b;
 let seed=cv*531; const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 let side=1;
 function texture(kind){
   const c=document.createElement('canvas'), w=c.width=[512,2048,512][kind],h=c.height=[512,512,3584][kind],g=c.getContext('2d');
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
       rect(0,0,w,256,'#757777');
       rect(0,76,w,61,'#646969');rect(0,132,w,11,'#474d4b');
       rect(0,143,w,113,'#76392c');
       for(let j=3;j<256;j+=16){
          rect(0,j,w,.79,'#1d242b83');rect(0,j+1,w,.91,'#ffffff53');
          for(let i=j%32*4;i<w;i+=104){
            rect(i,j,.88,16,'#1d262d6b');
            for(let t=0;t<16;t+=2.6)rect(i+2,j+t,.96,.83,'#2224249b')
          }
          for(let x=0;x<w;x+=8.3)rect(x,j+2,1.13,1.26,'#17141088');
       }
       for(let j=0;j<880;j++){
         let x=rand()*w,y=rand()*127,t=5+44*rand(),v=g.createLinearGradient(x,y,x,y+t);
         v.addColorStop(0,j%4===1?'#2d1e158b':'#703b2691');v.addColorStop(1,'#49302000');
         rect(x,y,rand()*3+.73,t,v);
       }
       for(let j=0;j<4100;j++){
         let x=rand()*w,y=127+rand()*23;rect(x,y,rand()*15,rand()*1.6,j%3===1?'#b6b7a65a':'#412e226d');
       }
       for(let z of [-61,60]){
         let x=(70+(n?z:-z))/140*w;
         for(let y=111;y<175;y+=3){
            rect(x,y,y%6===0?4.8:2.6,.85,'#e0ddcd');rect(x,y,1,3,'#c4c8c4');
         }
       }
       g.restore();
     }
   }else{
     const yy=z=>(z+70)/140*h,xx=x=>(x+10)/20*w;
     rect(0,0,w,h,'#895340');rect(0,0,w,yy(-52),'#767674');rect(0,yy(55.1),w,h,'#777574');
     for(let j=0;j<w;j+=42){
       let d=j%84===0?0:-71;
       for(let y=d;y<h;y+=142){
         rect(j,y,42,142,rand()<.55?'rgba(222,191,159,'+rand()*.19+')':'rgba(52,36,30,'+rand()*.25+')');
         rect(j,y,42,1,'#2f1f1a9e');rect(j,y+1,42,1,'#d8d6bf49');
         for(let t=0;t<11;t++)rect(j+t*3.8,y+2,1.1,1.1,'#472d2361');
       }
       rect(j,0,.89,h,'#382c2594');rect(j+1,0,.8,h,'#dfb29c42');
     }
     for(let i=0;i<9000;i++){
       const x=rand()*w,y=rand()*h;
       line(x,y,x+rand()*12-6,y+rand()*57,rand()<.62?'#21181522':'#e8c6ae12',rand()*3+.34);
     }
     for(let s of sides)for(let z of [-47,-30,-16,21,34,50]){
       let b=xx(4.4*s),d=yy(z);
       g.beginPath();g.arc(b,d,78,0,tau);
       let v=g.createRadialGradient(b,d,0,b,d,80);v.addColorStop(0,'#c7997331');v.addColorStop(.8,'#7444350c');v.addColorStop(1,'#49302000');
       g.fillStyle=v;g.fill();
     }
   }

   const pixels=g.getImageData(0,0,w,h),data=pixels.data;
   for(let i=0;i<data.length;i+=4){let v=(rand()-.5)*(kind===2?24:15);data[i]+=v;data[i+1]+=v;data[i+2]+=v}g.putImageData(pixels,0,0);
   const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.wrapS=map.wrapT=kind===0?T.RepeatWrapping:T.ClampToEdgeWrapping;map.anisotropy=8;
   return map;
 }
 const maps=[texture(0),texture(1),texture(2),null,null,null,null],names=['货轮 上层建筑','货轮 风化舷板','货轮 铅丹甲板','货轮 炮械与索具','货轮 舰桥与探照灯','货轮 帆布与木质','货轮 螺旋桨铜合金'];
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
 const rig=new NavalRig(batches,mats,[1.86,13.38,-12.13],rod)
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
     if(k===2)b.uvs.push((p.x+10)/20,(70-p.z)/140);
     else if(k===1)b.uvs.push((70-side*p.z)/140,1-(144-p.y*14+(side<0?256:0))/512);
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
    [front,0,7.92,0,-65.16,-5.9],[-66.88,1.19,7.88,.43,-64.12,-6.13],[-65.4,2.25,7.62,1.23,-63.15,-6.47],
    [-62,3.97,7.41,2.94,-60.7,-6.74],[-57,5.65,7.22,4.87,-56.11,-6.91],
    [-52.04,6.87,7.15,6.06,-51.9,-6.96],[-52,6.87,5.33,6.06,-51.88,-6.96],
    [-43.7,7.8,4.99,7.6,-43.7,-6.98],[-35.5,8.47,4.67,8.35,-35.5,-7.05],[-27,8.77,D,8.74,-27,-7.1],
    [-19.5,8.9,D,8.88,-19.5,-7.1],[19.5,8.9,D,8.88,19.5,-7.1],[34.1,8.84,D,8.77,34.1,-7.1],
    [44,8.52,4.63,8.3,44,-6.98],[51.4,8.09,4.74,7.25,51.4,-6.41],
    [55.08,7.83,4.8,6.14,55.08,-5.74],[55.12,7.83,7.03,6.14,55.12,-5.74],
    [59.41,7.27,7.07,4.76,59.1,-4.47],[63,6.49,7.1,3.25,61.87,-3.32],
    [65.58,5.12,7.17,2.18,62.91,-1.61],[67.38,2.99,7.21,1.1,63.57,-.93],[stern,0,7.24,0,63.94,-.74]
   ];
   function get(z,i=1){
     let k=1;while(k<stations.length-1&&z>stations[k][0])k++;
     const a=stations[k-1],b=stations[k];return mix(a[i],b[i],(z-a[0])/(b[0]-a[0]));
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
       if(s===1)quad(0xffffff,[-w,y,z],[-a,h,v],[a,h,v],[w,y,z],2);
       rod(dark,[s*w,y,z],[s*a,h,v],.073,6);
     }
     for(let i=1;i<stations.length;i++){
       let [u,v,h]=stations[i-1],[z,w,y]=stations[i];
       if(z-u<.1)continue;
       const e=[s*v,h,u],f=[s*w,y,z],a=[s*v,h+1.01,u],b=[s*w,y+1.01,z];
       if(z<-51.99||z>55.1||u>=-17&&z<19){
         quad(grey,e,a,b,f);quad(steel,f,b,a,e);
         rod(steel,a,b,.086,6);
         for(let t=0;t<z-u;t+=1.22)rod(grey,[s*(get(u+t)-.31),get(u+t,2),u+t],[s*get(u+t),get(u+t,2)+.9,u+t],.061);
       }else{
         const n=Math.ceil((z-u)/1.66);
         rail(Array.from({length:n+1},(_,i)=>[s*mix(v,w,i/n),mix(h,y,i/n),mix(u,z,i/n)]),.95,.039)
       }
       if(u>=-44&&z<=55.08)rod(steel,[s*v,h-.16,u],[s*w,y-.16,z],.125,8);
     }
     for(let z of [-60.2,-57.6,-55,-11.8,-10.2,-8,-6.2,-4,4,6.6,8.21,10,56.7,59.1,61.3,63,64.7]){
       let x=s*(get(z)*.88+get(z,3)*.12),y=abs(z)>51?6.17:3.47;
       rod(steel,[x-s*.17,y,z],[x+s*.11,y,z],.234,10);
       rod(black,[x+s*.11,y,z],[x+s*.137,y,z],.159,10);
     }
     let x=s*2.45;
     rod(steel,[x-s*.76,6.32,-64.28],[x+s*.47,6.32,-64.28],.68,14,.56);
     rod(black,[x+s*.45,6.32,-64.28],[x+s*.56,6.32,-64.28],.36,12);
     rod(dark,[x+s*.57,6.71,-64.28],[x+s*.64,5.12,-63.53],.148,10);
     for(let a of sides)rod(dark,[x+s*.64,5.12,-63.53],[x+s*.65,5.21+a*.57,-63.37],.155,8,.22);
     for(let z of [-62,-55.23,57.01,64.2]){
       let x=s*(get(z)-1.17),y=get(z,2);
       box(steel,x,y+.12,z,.9,.22,1.61);
       for(let a of sides){cyl(dark,x,y+.53,z+.39*a,.25,.8,12,.19);cyl(grey,x,y+.98,z+.39*a,.28,.12,10)}
     }
     for(let z of [-40.2,-16.44,20.13,47.26]){
       let x=s*get(z),y=get(z,2);
       box(dark,x,y-.42,z,.34,.28,2.31);box(grey,x,y-.06,z,.28,.47,1.12);
       rod(steel,[x,y+.05,z-.91],[x,y+.05,z+.91],.11,8);
     }
     rod(rust,[s*7.28,-6.69,-28.16],[s*7.34,-6.57,37],.151);
     for(let z of [-62.3,-59.5]){
       let x=1.38*s;
       cyl(grey,x,7.93,z,.65,.98,14,.47);cyl(steel,x,8.51,z,.71,.25,14);
       cyl(dark,x,8.76,z,.38,.31,12,.51);
     }
     for(let i=0;i<26;i++){
       let t=i/26;
       oval(dark,s*(1.37+.47*t),7.56+.193*t,-58.74-t*5.61,i%2?.053:.119,i%2?.117:.063,.19,8,3)
     }
   }
   rod(rust,[0,-4.01,52.9],[0,-4.58,61.14],.68,14,.46);
     rig.screw(0,-4.57,61.87,()=>{
       rod(brass,[0,-4.57,60.99],[0,-4.57,62.56],.56,16,.34,6);
       for(let i=0;i<4;i++)oval(brass,1.18*sin(i*pi/2),-4.57+1.18*cos(i*pi/2),61.87,.64,1.07,.18,12,6,[0,.59,-i*pi/2,'ZXY']);
     })
     rig.rudder(0,.76,63.88,()=>beveled(rust,0,64.79,.81,3.23,-6.84,.76,.21,.8))
   cyl(steel,0,8.79,67.4,.079,3.38,8,.054);
   cyl(steel,0,9.66,-67.38,.081,3.78,8,.049);
 }
 function cargo(){
   for(let [z,y,l] of [[-46.93,5.13,7.67],[-29.91,4.68,9.34],[-16.67,4.57,6.33],[20.91,4.56,6.53],[33.8,4.56,9.41],[50.1,4.75,7.86]]){
     let w=7.29;
     box(steel,0,y+.32,z,w,.96,l);
     box(dark,0,y+.88,z,w+.36,.17,l+.29);
     beveled(grey,0,z,w+.08,l+.11,y+.97,y+1.12,.21);
     let top=z<-31||z>46?0x937c5e:z<20?0x7d795d:0x8c7355;
     box(top,0,y+1.17,z,w,.17,l,null,5);
     for(let t of sides){
       box(ochre,t*(w*.5-.16),y+1.26,z,.076,.06,l,null,5);
       box(canvas,0,y+1.21,z+t*(l*.5-.16),w,.1,.16,null,5);
       rod(dark,[-w*.51,y+1.29,z+t*l*.51],[w*.51,y+1.29,z-t*l*.51],.052);
       for(let j=-l/2+.41;j<l/2;j+=1.14){
         let x=t*(w*.5+.059);
         box(grey,x,y+.52,z+j,.21,.67,.12);
         rod(steel,[x,y+.74,z+j],[x+.26*t,y-.1,z+j],.066);
         rod(edge,[x,y+.69,z+j],[x,y+1.01,z+j],.037);
       }
     }
     for(let t=-w/2+1.2;t<w/2;t+=1.24)box(0x5b5347,t,y+1.266,z,.042,.042,l,null,5);
     for(let u of [-l*.29,0,l*.29]){
       box(shadow,0,y+1.288,z+u,w+.12,.046,.104);
       for(let s of sides)box(steel,s*3.67,y+1.12,z+u,.099,.38,.14);
     }
   }
   // Port-side stowage. Board seams and diagonal battens are separate silhouettes.
   for(let [x,y,z,n] of [[-5.43,4.67,-33.5,3],[-5.79,D,17.3,3],[5.55,D,-17.4,2],[5.73,4.68,44.38,3]]){
     for(let i=0;i<n;i++){
       let u=z+2.05*i;
       for(let j=0;j<=(i===1?1:0);j++){
         let v=y+.66+j*1.28;
         box(i%2?0x887157:0x847760,x,v,u,1.67,1.23,1.97,null,5);
         for(let s of sides){
           box(ochre,x+s*.81,v,u,.101,1.31,2,null,5);
           box(0x615544,x+s*.65,v,u,.103,1.28,2.01,null,5);
           rod(ochre,[x+s*.87,v-.55,u-.89],[x+s*.87,v+.55,u+.89],.059);
         }
         rod(ochre,[x+.72,v+.66,u-.89],[x-.72,v+.66,u+.89],.061);
       }
     }
   }
   for(let i=0;i<12;i++){
     let x=5.55+.72*(i%3),z=29.41+.73*~~(i/3);
     cyl(steel,x,D+.47,z,.32,.92,12);
     for(let t of [.13,.73,.94])cyl(dark,x,D+t,z,.341,.064,12);
   }
 }
 function winch(x,y,z){
   box(steel,x,y+.14,z,1.92,.32,1.12);
   rod(dark,[x-.95,y+.66,z],[x+.95,y+.66,z],.31,12);
   for(let s of sides){
     box(grey,x+s*.63,y+.46,z,.12,.72,.86);
     for(let d of [.31,.69,.92])rod(steel,[x+s*d,y+.68,z],[x+s*(d+.067),y+.68,z],.43,12);
   }
   for(let i=-3;i<=3;i++)rod(0x787364,[x+i*.084,y+.66,z],[x+i*.084+.041,y+.66,z],.34,10)
 }
 function boom(x,y,z,s,t,high){
   let a=[x,y+.89,z],b=[x+s*(high?4.61:2.77),y+(high?10.83:8.67),z+t*(high?10.1:8.48)];
   rod(grey,a,[x,y+.23,z],.36,12);
   rod(0x8d694b,a,b,high?.229:.188,10,.13,5);
   for(let u of [.046,.51,.95]){
     let p=a.map((v,i)=>mix(v,b[i],u)),q=a.map((v,i)=>mix(v,b[i],u+.021));
     rod(dark,p,q,u>.75?.17:.232,10);
   }
   oval(steel,...b,.21,.27,.23,8,3);
   let hook=[b[0],b[1]-1.84,b[2]];
   rod(shadow,b,hook,.038);
   oval(dark,...hook,.12,.23,.14,8,3);
   const support=[high?0:x,y+(high?13.26:11.72),z-t*(high?.52:.53)];
   rod(steel,support,[x,y+(high?13.26:11.72),z],.11,8);
   rod(steel,[x,y+(high?13.26:11.72),z],[x+.08,y+(high?13.08:11.51),z],.093,8);
   wire(b,[x,y+(high?13.26:11.72),z],.14,.037);
   wire([b[0]+.09,b[1]-.16,b[2]],[x+.07,y+(high?13.15:11.59),z],.23,.027);
   wire(hook,[s*(high?2.36:2.31),y+(high?.23:1.41),z+t*(high?.82:-.53)],.26,.032);
   wire(b,[s*6.73,y-(high?.97:.26),z+t*(high?3.76:3.4)],.25,.031);
 }
 function cargoPosts(){
   for(let [z,y] of [[-40.96,5.02],[41.57,4.61]]){
     box(grey,0,y+.49,z,4.46,1.13,2.55);
     box(steel,0,y+1.11,z,4.63,.19,2.78);
     cyl(grey,0,y+7.31,z,.52,14.62,14,.34);
     cyl(steel,0,y+17.29,z,.21,5.76,10,.12);
     for(let h of [1.53,4.18,7.77,12.86,14.6,20.26])cyl(dark,0,y+h,z,h>15?.22:.55,.21,12);
     ladder(-.49,z,y+1.12,38);
     for(let s of sides){
       for(let t of sides){
         boom(s*.63,y+.58,z+t*.52,s,t,true);
         winch(s*2.36,y,z+t*1.34);
       }
       wire([0,y+14.54,z],[s*6.67,y+.12,z+2.91],.15,.047);
       wire([0,y+14.54,z],[s*6.74,y+.12,z-3.38],.15,.047);
     }
   }
   for(let [z,y] of [[-23.53,4.58],[26.91,4.55]]){
     let t=Math.sign(z);
     box(steel,0,y+.36,z,11.21,.78,1.93);
     for(let s of sides){
       let x=s*4.67;
       cyl(grey,x,y+6.49,z,.41,12.99,12,.31);
       cyl(dark,x,y+13.04,z,.41,.16,12);
       for(let h of [1.17,6.19,11.96])cyl(steel,x,y+h,z,.47,.21,10);
       boom(x,y,z-t*.53,s,-t,false);
       winch(s*2.31,y+.74,z);
       wire([x,y+12.77,z],[s*7.78,y+.09,z+t*3.63],.08,.042);
       wire([x,y+12.77,z],[0,y+1.16,z],.09,.041);
       wire([0,y+12.78,z],[x,y+12.78,z],.16,.029);
     }
     rod(steel,[-4.67,y+11.97,z],[4.67,y+11.97,z],.13,8);
     if(t<0){
       cyl(grey,0,y+14.43,z,.132,5.16,9,.061);
       rod(steel,[-2.56,y+15.42,z],[2.56,y+15.42,z],.055);
       for(let s of sides)wire([0,y+16.95,z],[s*4.69,y+12.76,z],.19,.035);
     }
   }
   wire([0,25.28,-40.96],[0,24.85,41.57],2.71,.034,22);
   for(let s of sides){
     wire([0,25.28,-40.96],[s*2.41,8.44,-63.13],.41,.04);
     wire([0,24.85,41.57],[s*3.08,7.99,64.37],.36,.04);
     wire([0,19.55,-40.96],[s*2.51,19.99,-23.53],.52,.027);
   }
 }

 function vent(x,y,z,s,r=.39){
   cyl(grey,x,y+1.18,z,r,2.36,10);
   oval(grey,x,y+2.35,z,r,r,r,10);
   rod(grey,[x,y+2.35,z],[x+s*r*1.78,y+2.36,z],r,12,r*1.42);
   rod(dark,[x+s*r*1.75,y+2.36,z],[x+s*r*1.81,y+2.36,z],r*1.19,12);
 }
 function deckhouse(){
   beveled(grey,0,.77,17.75,24.36,D-.14,7.39,.48);
   beveled(steel,0,.77,17.87,24.42,7.39,7.58,.5);
   beveled(grey,0,-4.11,10.9,13.77,7.57,9.67,.52);
   beveled(grey,0,-8.13,8.77,5.84,9.64,11.88,.54);
   beveled(steel,0,-8.71,15.38,5.77,11.81,12.01,.54);
   beveled(grey,0,-9.21,8.64,4.51,12,14.12,.42);
   beveled(steel,0,-9.21,9.06,5.05,14,14.23,.46);
   for(let i=-4;i<=4;i++)box(glass,i*.86,13.38,-11.48,.73,.81,.09,null,4);
   for(let i=-6;i<=6;i++)rod(black,[i*.72,8.61,-10.92],[i*.72,8.61,-11.11],.165,9);
   for(let s of sides){
     for(let z=-10.56;z<-7.39;z+=.83)box(glass,s*4.31,13.38,z,.102,.83,.67,null,4);
     for(let z=-10.4;z<12.5;z+=1.28){
       rod(shadow,[s*8.86,6.32,z],[s*8.928,6.32,z],.182,10);
       if(z<2.1)rod(shadow,[s*5.41,8.84,z],[s*5.52,8.84,z],.163,10);
     }
     rail(Array.from({length:16},(_,i)=>[8.77*s,7.56,-11+1.56*i]));
     rail([[4.23*s,12,-11.45],[6.84*s,12,-11.45],[7.55*s,12,-10.81],[7.55*s,12,-6.56],[6.84*s,12,-5.94],[4.21*s,12,-5.94]]);
     rail([[4.14*s,14.24,-7],[4.14*s,14.24,-9.1],[4.14*s,14.24,-11.48],[2*s,14.24,-11.48],[0,14.24,-11.48]]);
     for(let z of [-10.31,-6.71])rod(grey,[s*6.94,7.53,z],[s*6.94,12,z],.112,8);
     for(let z of [-7.52,-2.04]){box(steel,s*5.48,8.55,z,.14,1.84,.92);box(edge,s*5.56,8.61,z,.086,1.72,.71)}
     ladder(5.81*s,-9.38,7.61,12);
     cyl(steel,6.67*s,12.62,-10,.18,1.46);
     rod(dark,[6.67*s,13.46,-9.71],[6.67*s,13.46,-10.42],.31,12);
     rod(0x9aafa9,[6.67*s,13.46,-10.42],[6.67*s,13.46,-10.48],.26,12,.26,4);
     vent(2.91*s,9.67,.54,s,.51);vent(4.04*s,7.58,9.64,s,.45);
     for(let z of [1.74,9.45]){
       curve(grey,[[s*7.84,7.49,z],[s*7.84,10.14,z],[s*7.29,10.71,z],[s*6.45,10.71,z]],.128,8);
       rod(dark,[s*6.48,10.78,z],[s*6.48,8.78,z],.047);
     }
     oval(steel,6.52*s,8.47,5.71,1.27,.81,4.71,16,5);
     oval(ochre,6.52*s,8.74,5.71,1.29,.61,4.65,16,5);
     oval(canvas,6.52*s,9.01,5.71,1.24,.53,4.41,16,5);
     for(let z of [3.06,8.18])box(grey,6.52*s,7.86,z,2.49,.59,.23);
     for(let z of [-50,-38,-26,29,39,53])vent(5.94*s,z<-37?5.17:4.66,z,s,.24);
     wire([s*1.71,16.72,-.74],[s*6.37,7.6,-5.91],.09,.036);
     wire([s*1.71,16.72,-.74],[s*6.37,7.6,2.96],.09,.036);
   }
   cyl(steel,0,10.19,-.75,2.33,1.11,24,2.04);
   cyl(grey,0,14.44,-.75,2.03,8.46,24,1.94);
   cyl(shadow,0,18.73,-.75,1.95,1.59,24,1.96);
   cyl(black,0,19.54,-.75,1.78,.041,24);
   for(let y of [11.4,12.47,14.37,16.7,19.46])cyl(dark,0,y,-.75,2.06,.094,24);
   ladder(2.17,-.75,10.23,26);
   for(let x of [-.89,.89])rod(dark,[x,19.58,-2.31],[x,19.58,.81],.051);
   cyl(grey,0,14.87,-9.42,.46,1.42);cyl(dark,0,15.61,-9.42,.58,.22);
   beveled(grey,0,8.23,5.41,7.39,7.57,8.56,.48);
   for(let s of sides)for(let z=5.34;z<11.7;z+=1.56){
     box(steel,1.23*s,8.66,z,2.24,.22,1.44);
     for(let r of [-.51,.51])box(glass,(1.24+r)*s,8.81,z,.84,.08,1.24,null,4);
   }
 }
 function sternGun(){
   cyl(steel,0,7.98,58.87,2.64,1.77,16,2.53);
   cyl(grey,0,8.93,58.87,3.21,.22,12);hoop(0,9.03,58.87,3.14,.9,16);
   cyl(dark,0,9.71,58.87,.89,1.44,12,.57);
   // A representative 8 cm/40 deck gun (nominal 76.2 mm bore). The
   // individual Type 1A merchants did not carry a uniform defensive fit.
   const gun=rig.gun(76,0,9.71,58.87,pi,.746,.148)
   gun.body(()=>{
     box(grey,0,10.53,58.78,1.13,.94,2.47)
     for(let s of sides)box(steel,s*.72,10.41,58.91,.29,.78,1.55)
   })
   gun.barrels([0],[[dark,.64,3.47,.263,12,.17],[steel,3.44,5.11,.154,12,.116],[black,5.1,5.127,.066,10]])
   for(let s of sides)box(grey,s*2.23,9.46,58.67,.86,.71,1.67);
   ladder(2.67,58.47,7.11,6);
   winch(0,7.17,64.42);
 }
 hull();cargo();cargoPosts();deckhouse();sternGun();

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
   const w=1810,h=840,scale=11,depth=new Float32Array(w*h),px=new Float32Array(count),py=new Float32Array(count),pz=new Float32Array(count);
   const blocked=new Float32Array(count),weights=new Float32Array(count),samples=18;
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



