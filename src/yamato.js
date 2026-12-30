// IJN Yamato, 7 April 1945. Coordinates in metres from midships at sea level.
// Longitudinal offsets increase aft. Mesh batching happens during construction.
import * as T from 'three';

export function yamato() {
 // The film and the sinking sequence need a flat hull. Only yamato(true)
 // groups the weapon mounts and underwater machinery into interactive rigs.
 const helm=arguments[0]===true;
 const ship = new T.Group(); ship.name='大和 / Yamato • 1945';
 const pi=Math.PI,tau=2*pi,sides=[-1,1], V=(x,y,z)=>new T.Vector3(x,y,z), axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin, abs=Math.abs, mix=(a,b,t)=>a+(b-a)*t;
 const grey=0x737c83, edge=0x929a9e, steel=0x626c73, dark=0x40474d, light=0xaab0ae, shadow=0x292e33, black=0x14191e, glass=0x19333d, canvas=0xb9ac8b, ochre=0x9f8563, rust=0x81493b, brass=0xbf9050;
 let seed=407; const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 function texture(kind){
   const c=document.createElement('canvas'), w=c.width=kind===1?2048:1024,h=c.height=kind===2?2048:1024,g=c.getContext('2d');
   function rect(x,y,a,b,col){g.fillStyle=col;g.fillRect(x,y,a,b)}
   rect(0,0,w,h,'#efefef');
   if(kind===2){
     // Staggered hinoki courses, black caulking, fasteners and fine grain.
     for(let x=0;x<w;x+=16) {
       let offset=Math.floor(rand()*4)*128;
       for(let y=-512+offset;y<h;y+=512){
         const b=Math.round(150+rand()*43);
         rect(x,y,16,512,'rgb('+b+','+Math.round(.873*b)+','+Math.round(.69*b)+')');
         for(let i=0;i<92;i++)rect(x+rand()*15,y+rand()*510,rand()*1.2,rand()*73,rand()<.5?'#ffffff27':'#261e112a');
         rect(x,y,1.1,512,'#271e1499');rect(x,y,16,1.1,'#271e1488');
         for(let p of [3,12]) for(let v of [5,506])rect(x+p,y+v,1.4,1.4,'#392a17ad');
       }
     }
   } else {
     let pitch=kind===1?84:256;
     for(let y=0;y<h;y+=pitch){
       const x0=-(y/pitch%2)*256;
       for(let x=x0;x<w;x+=512){
         rect(x,y,512,pitch,'rgba(50,47,41,'+rand()*.07+')');
         rect(x,y,512,1.35,'#32393762');rect(x+1,y+1.35,512,1,'#ffffff');
         rect(x,y,1.4,pitch,'#31353b72');rect(x+1.4,y,1,pitch,'#ffffffca');
         for(let n=0;n<512;n+=16){rect(x+n,y+3,1.8,1.8,'#484d5283');rect(x+n,y+4.8,1.8,1,'#fff')}
       }
     }
     for(let i=0;i<(kind===1?850:200);i++){
       let x=rand()*w,y=rand()*h,b=rand()*rand()*180;
       let grad=g.createLinearGradient(x,y,x,y+b);grad.addColorStop(0,'rgba(91,48,25,'+rand()*.28+')');grad.addColorStop(1,'#50271800');
       rect(x,y,rand()*6+.5,b,grad);
     }
   }
   for(let i=0;i<150;i++){
     let x=rand()*w,y=rand()*h,r=rand()*98+25,grad=g.createRadialGradient(x,y,0,x,y,r);
     grad.addColorStop(0,'rgba(25,24,23,'+rand()*.11+')');grad.addColorStop(1,'#13171700');
     rect(x-r,y-r,r*2,r*2,grad);
   }
   const pixels=g.getImageData(0,0,w,h),d=pixels.data;
   for(let i=0;i<d.length;i+=4){const v=(rand()-.52)*(kind===2?27:18);d[i]+=v;d[i+1]+=v;d[i+2]+=v}
   g.putImageData(pixels,0,0);
   const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.wrapT=map.wrapS=T.RepeatWrapping;map.anisotropy=8;
   map.name=['吴海军工厂灰漆','船体板材与锈斑','桧木甲板'][kind];return map;
 }
 const paint=texture(0),hullmap=texture(1),wood=texture(2);
 const mats=[paint,hullmap,wood,null,null].map((m,i)=>new T.MeshStandardMaterial({
   name:['Kure grey','Outer strakes','Hinoki planks','Gunmetal','Glass'][i],
   vertexColors:true,map:m,metalness:[.24,.25,.03,.44,.15][i],roughness:[.64,.68,.85,.39,.14][i],
   bumpMap:m,bumpScale:[.082,.14,.07,0,0][i],side:i===1?T.DoubleSide:T.FrontSide
 }));
 const names=['上层建筑及兵装','外板与水下结构','主甲板','炮管与索具','舰桥舷窗'];
 class Batch{
   constructor(){this.ps=[];this.ns=[];this.cs=[];this.uvs=[];this.ix=[]}
   finish(i,parent=ship){
     if(!this.ix.length)return;
     const g=new T.BufferGeometry();
     for(const [key,array,size] of [['position',this.ps,3],['normal',this.ns,3],['color',this.cs,3],['uv',this.uvs,2]])g.setAttribute(key,new T.Float32BufferAttribute(array,size));
     g.setIndex(this.ix);
     if(parent!==ship)g.applyMatrix4(parent.matrixWorld.clone().invert());
     const m=new T.Mesh(g,mats[i]);m.receiveShadow=true;m.castShadow=i!==4;m.name=names[i];parent.add(m);
     this.ps=this.ns=this.uvs=this.cs=this.ix=null;
   }
 }
 const batches=mats.map(()=>new Batch()),colorCache=new Map(),geoCache=new Map();
 // Author every surface in the same coordinates, including the texture
 // projection and sky-visibility bake. Unpose to rigid local space only once.
 const moving=new Map(),mounts=new Map();
 let target=batches,dpCount=0,mainCount=0,subCount=0,aaCount=0;
 function pivot(name,parent=ship,x=0,y=0,z=0,yaw=0,pitch=0){
   if(!helm)return null;
   const o=new T.Group();o.name=name;o.position.set(x,y,z);o.rotation.set(pitch,yaw,0);
   parent.add(o);return o;
 }
 function select(parent=null){
   if(!parent){target=batches;return}
   if(!moving.has(parent))moving.set(parent,mats.map(()=>new Batch()));
   target=moving.get(parent);
 }
 pivot('NavyBridge',ship,0,33.69,-1.83);
 let mat=new T.Matrix4();
 function frame(x,y,z,angle,fn){const old=mat;mat=old.clone().multiply(new T.Matrix4().makeRotationY(angle).setPosition(x,y,z));fn();mat=old}
 function put(g,col,x,y,z,sx=1,sy=1,sz=1,rot=null,k=0){
   let c=colorCache.get(col);if(!c){c=new T.Color(col);colorCache.set(col,c)}
   const m=new T.Matrix4().makeScale(sx,sy,sz);
   if(rot)m.premultiply(rot.isQuaternion?new T.Matrix4().makeRotationFromQuaternion(rot):new T.Matrix4().makeRotationFromEuler(new T.Euler(...rot)));
   m.setPosition(x,y,z);m.premultiply(mat);
   const nMat=new T.Matrix3().getNormalMatrix(m);
   const b=target[k],a=g.attributes, offset=b.ps.length/3, p=V(0,0,0),n=V(0,0,0);
   for(let i=0;i<a.position.count;i++){
     p.fromBufferAttribute(a.position,i).applyMatrix4(m);n.fromBufferAttribute(a.normal,i).applyMatrix3(nMat).normalize();
     b.ps.push(p.x,p.y,p.z);b.ns.push(n.x,n.y,n.z);b.cs.push(c.r,c.g,c.b);
     if(k===2)b.uvs.push(p.x/9.6,p.z/19.2);
     else if(k===1)b.uvs.push(p.z/38+p.x*.0005,p.y/19);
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
 function hatch(x,y,z,w=.95,d=1.6){
   box(dark,x,y+.07,z,w,.14,d);beveled(grey,x,z,w*.92,d*.94,y+.14,y+.27,.12);
   for(let a of sides)box(edge,x+a*w*.25,y+.27,z,.075,.065,d*.84);
 }
 // z, deck half breadth, freeboard, waterline half breadth, keel Y,
 // half breadth near turn of bilge, z at waterline, z at lower bow.
 const sections=[
 [-131.5,0,8.42,0,-7.86,0,-125,-128.36],[-131,2.3,8.35,.09,-8.56,.69,-124.8,-128.07],
 [-130,3.95,8.26,.24,-9.15,1.52,-124.4,-127.54],[-128,5.25,8.12,.56,-9.58,2.23,-123.4,-126.33],
 [-125,6.0,7.93,1.21,-9.94,2.89,-121.5,-124.25],[-120,6.68,7.6,2.45,-10.23,3.57,-118,-119.55],
 [-111,7.8,7.08,4.17,-10.3,4.89,-110.4,-111],[-102,9.1,6.7,5.91,-10.33,6.15],
 [-90,10.99,6.43,8.51,-10.35,7.95],[-82,12.51,6.25,10.38,-10.36,9.35],
 [-70,14.46,6.08,13,-10.38,11.32],[-62,15.96,6,14.7,-10.4,13.29],[-52,17.25,5.89,16.56,-10.4,15.6],
 [-43,18.19,6.18,17.94,-10.4,17.11],[-33,18.94,6.9,19.1,-10.4,18.4],[-24,19.24,7.39,19.45,-10.4,18.85],
 [-15,19.25,7.58,19.45,-10.4,18.92],[25,19.25,7.58,19.45,-10.4,18.92],[52,19.25,7.58,19.45,-10.4,18.6],
 [60,19.18,7.58,19.25,-10.36,17.62],[69,18.8,7.58,18.85,-9.98,16.42],
 [75,18.14,7.58,18.03,-9.5,14.28],[78,17.52,7.58,17.52,-9.28,12.76],
 [84,15.22,7.58,16.33,-8.89,10.58],[92,13.73,7.58,14.34,-8.42,7.27],[99,12.6,7.58,12.2,-7.46,5.27],
 [104,11.6,7.58,10.56,-6.63,3.87],[107,10.71,7.58,9.39,-6.0,3.06],[108,10.4,7.53,9.01,-5.82,2.83],
 [108.4,10.29,5.32,8.89,-5.74,2.75],[112,9.55,5.32,7.41,-5.01,2.11],
 [120,6.32,5.31,4.02,-3.72,1.66],[127,3.58,5.3,1.64,-2.62,.91],[130,1.66,5.29,.74,-2.31,.5],[131.5,0,5.28,0,-2.14,0]
 ];
 for(let row of sections)if(row.length===6)row.push(row[0],row[0]);
 function sample(z){
   let i=0;while(i<sections.length-2&&z>sections[i+1][0])i++;
   const a=sections[i],b=sections[i+1],t=(z-a[0])/(b[0]-a[0]);return a.map((x,k)=>mix(x,b[k],t));
 }
 const deck=z=>sample(z)[2],beam=z=>sample(z)[1];
 function shell(){
   let stations=[];
   for(let i=0;i<sections.length-1;i++){
     const a=sections[i],b=sections[i+1],n=Math.max(1,Math.ceil((b[0]-a[0])/2.2));
     for(let j=0;j<n;j++)stations.push(sample(mix(a[0],b[0],j/n)))
   }
   stations.push(sections.at(-1));
   for(let s of sides){
     const strakes=stations.map(([z,w,y,a,d,v,wz,bz])=>{
       let dz=wz-z;
       return [[s*w,y,z],[s*Math.max(0,w-.02),y-.18,z+dz*.04],[s*mix(w,a,.33),y*.72,z+dz*.43],[s*mix(w,a,.68),y*.38,z+dz*.93],[s*a,.12,wz],[s*a,-.22,wz],[s*mix(a,v,.14),d*.24,wz+(bz-wz)*.12],[s*mix(a,v,.54),d*.48,wz+(bz-wz)*.61],[s*v,d*.71,bz],[s*v*.91,d*.84,bz],[s*v*.79,d*.94,bz+Math.min(.14,131.5-bz)],[s*v*.61,d*.989,bz+Math.min(.34,131.5-bz)],[0,d,bz+Math.min(.64,131.5-bz)]];
     });
     for(const [c,start,end] of [[steel,0,4],[dark,4,5],[0x873c35,5,12]]){
       let pos=[],ix=[],n=end-start+1;
       for(let i=0;i<strakes.length;i++)for(let j=start;j<=end;j++){
         pos.push(...strakes[i][j]);if(j<end&&i<strakes.length-1){
           let a=i*n+j-start;ix.push(a,a+n,a+1,a+1,a+n,a+n+1)
         }
       }
       if(s<0)ix.reverse();mesh(c,pos,ix,1)
     }
     curve(edge,strakes.map(q=>q[0]),.104,7);
     curve(dark,strakes.map(q=>q[2]),.089,7);
     curve(steel,strakes.map(q=>q[3]),.038,5);
     let pts=[];for(let z=-131;z<131;z+=2.2){
       if((z>=3&&z<30)||(z>75&&z<108)){
         if(pts.length>1)rail(pts);pts=[];continue;
       }
       pts.push([s*(beam(z)-.16),deck(z)+.08,z]);
     }
     if(pts.length>1)rail(pts);
     for(let z=-113;z<126;z+=3.1){
       const [,w,y,a]=sample(z);
       if(z>74&&z<111)continue;
       const xx=s*mix(w,a,.293);rod(dark,[xx-s*.14,y*.766,z],[xx+s*.135,y*.766,z],.15,10);
       rod(black,[xx+s*.125,y*.766,z],[xx+s*.15,y*.766,z],.093,10);
     }
     for(let z=-48;z<66;z+=9.25){let [,w,y,a]=sample(z);rod(dark,[s*(mix(w,a,.84)+.06),1.41,z],[s*(mix(w,a,.416)+.06),4.52,z],.095,6)}
     curve(rust,[-48,-43,-24,20,52,60,68].map(z=>[s*sample(z)[5]*.83,sample(z)[4]*.927,z]),.31,6);
   }
   // Tessellated deck follows the gradual sheer and carries the contact shadow bake.
   function deckGrid(i0,i1,kind){
     const divs=kind===2?56:26,pts=[],idx=[];
     let col=0;
     for(let i=i0;i<=i1;i++){
       const a=stations[i],b=stations[Math.min(i+1,i1)];
       const n=i===i1?1:Math.ceil((b[0]-a[0])/.75);
       for(let t=0;t<n;t++){
         let [z,w,y]=sample(mix(a[0],b[0],t/n));
         for(let j=0;j<=divs;j++){
           pts.push(w*(j*2/divs-1),y,z);
           if(col>0&&j<divs){const p=(col-1)*(divs+1)+j,q=p+divs+1;idx.push(p,q,q+1,p,q+1,p+1)}
         }
         col++;
       }
     }
     mesh(kind===2?0xd3d2cd:steel,pts,idx,kind);
   }
   let j0=stations.findIndex(p=>p[0]>=-87.5),j1=stations.findIndex(p=>p[0]>=64.25);
   deckGrid(0,j0,0);deckGrid(j0,j1,2);deckGrid(j1,stations.length-1,0);

   // Twin centreline rudders, four shafts and handed four-blade propellers.
   for(const [z,l] of [[104,4.1],[120.5,8.25]]){
     cyl(rust,0,-6,z,.48,5,12);
     select(pivot(z>110?'NavyRudder':'NavyRudder2',ship,0,-7.65,z));
     beveled(0x813932,0,z,1.1,l,-10.25,-5.62,.38,1.14);
     box(rust,0,-9.37,z,1.28,.19,l);
     select();
   }
   for(let s of sides)for(let [x,z] of [[4.2,113],[9.4,102]]){
     rod(rust,[s*x*.84,-6.92,z-29],[s*x,-7.65,z],.52,14,.39,0);
     rod(rust,[s*x,-7.55,z-3],[s*x*.71,-3.6,z-4.5],.42,9);
     const idx=s<0?(x>5?1:2):(x>5?4:3);
     select(pivot('NavyScrew'+idx,ship,s*x,-7.65,z));
     rod(brass,[s*x,-7.65,z-.69],[s*x,-7.65,z+1.14],.58,16,.32);
     for(let p=0;p<4;p++){
       const a=tau*p/4+.31;
       oval(0xa78352,s*x+sin(a)*1.41,-7.65+cos(a)*1.41,z,.75,1.13,.18,10,3,[0,s*.33,-a,'ZXY']);
     }
     select();
   }
 }

 // Revolve an open-section profile around the actual bore, including the
 // interior return lip. Profile coordinates are [axial station, radius].
 function turned(color,point,profile,segments=24,k=3,pleats=false){
   const origin=V(...point(0)),dir=V(...point(1)).sub(origin);
   const g=new T.LatheGeometry(profile.map(([d,r])=>new T.Vector2(r,d*dir.length())),segments);
   if(pleats){
     const p=g.attributes.position;
     for(let j=0;j<p.count;j++){
       const a=tau*Math.floor(j/profile.length)/segments,t=(j%profile.length)/(profile.length-1);
       const r=1+.042*sin(8*a+4*t)+.019*cos(5*a-3*t);
       p.setXYZ(j,p.getX(j)*r,p.getY(j)+.065*sin(4*a+t*3),p.getZ(j)*r);
     }
     g.computeVertexNormals();
   }
   put(g,color,origin.x,origin.y,origin.z,1,1,1,new T.Quaternion().setFromUnitVectors(axis,dir.normalize()),k);
 }
 function gunTube(point,secondary){
   const f=secondary?.56:1,rd=secondary?.66:1;
   const bore=secondary?.0775/f:.23;
   const profile=(c,p,k=3)=>turned(c,point,p.map(([d,r])=>[d,r*rd]),28,k);
   profile(steel,[[7.62,.52],[8.68,.52],[10.63,.48],[11.12,.47],[11.16,.45],[13.03,.43],[19.56,.337],[19.76,.33]],0);
   profile(dark,[[8.65,.52],[8.7,.555],[8.78,.555],[8.81,.521]]);
   profile(dark,[[10.57,.483],[10.62,.51],[10.7,.51],[10.73,.484]]);
   profile(dark,[[10.95,.476],[11,.5],[11.14,.5],[11.18,.46]]);
   profile(dark,[[12.8,.437],[12.84,.453],[12.91,.453],[12.95,.432]]);
   // Recessed tube, bevelled crown and a shadowed back face.
   turned(dark,point,[[19.55,.335*rd],[19.6,.36*rd],[19.86,.36*rd],[19.923,.342*rd]],28);
   turned(steel,point,[[19.923,.342*rd],[19.923,bore+.015],[19.899,bore]],28);
   turned(black,point,[[19.899,bore],[18.32,bore],[18.32,0]],28);
 }
 function battery(z,y,forward,secondary=false,roofGuns=false){
   frame(0,y,z,forward?0:pi,()=>{
     const f=secondary?.56:1,old=mat;
     mat=mat.clone().scale(V(f,f,f));
     const base=(y-deck(z)+.38)/f;
     cyl(steel,0,-base/2,0,7.42,base,36);
     cyl(dark,0,-.17,0,7.58,.44,40);
     cyl(grey,0,-.54,0,7.55,.25,40);
     const turret=pivot(secondary?'Navy_155_'+(++subCount):'Navy_460_'+(++mainCount),ship,0,y,z,forward?0:pi);
     if(helm)mounts.set(z,turret);
     select(turret);
     const footprint=[[-4.8,-7.47],[4.8,-7.47],[6.42,-4.91],[6.24,2.85],[5.74,7.71],[4.89,8.4],[-4.89,8.4],[-5.74,7.71],[-6.24,2.85],[-6.42,-4.91]];
     const crown=[[-4.16,-4.31],[4.16,-4.31],[4.91,-3.45],[5.59,3],[5.4,6.69],[4.71,7.19],[-4.71,7.19],[-5.4,6.69],[-5.59,3],[-4.91,-3.45]];
     const roofY=v=>3.34+(v+4.31)*.103;
     const top=crown.map(([x,v])=>[x,roofY(v),v]);
     loft(grey,footprint.map(([x,v])=>[x,0,v]),top);
     plate(dark,footprint,-.04,.09);
     curve(edge,top.concat([top[0]]),.073,6);
     for(let s of sides){
       // Optical rangefinder arms, sight ports and access ladders.
       const aft=helm&&secondary?-3.26:0;
       box(steel,s*5.79,2.77,5.2+aft,4.58,1.59,2.69);
       beveled(edge,s*7.53,5.16+aft,1.82,2.89,1.92,3.62,.25,.92);
       box(dark,s*7.59,2.79,3.781+aft,1.29,.73,.08);
       box(glass,s*7.59,2.8,3.732+aft,.9,.47,.068,null,4);
       box(steel,s*5.11,3.81,5.08+aft,.95,.32,2.9);
       rod(dark,[s*5.65,1.97,-2.8],[s*6.06,1.97,-2.8],.31,12);
       for(let a of [-.31,.31])rod(dark,[s*6.42,.16,a+.7],[s*5.44,4,a+.7],.046);
       for(let i=0;i<11;i++)rod(edge,[s*(6.42-.098*i),.28+i*.36,.4],[s*(6.42-.098*i),.28+i*.36,1],.058);
       for(let z=-3;z<6.9;z+=2.04)rod(steel,[s*1.2,roofY(z)+.024,z],[s*4.65,roofY(z)+.024,z],.033);
     }
     const el=secondary?(helm?Math.tan(9*pi/180):.082):.095;
     const elevation=pivot('Elevation',turret,0,1.52*f,-5*f,0,Math.atan(el));
     const recoil=pivot('Recoil',elevation);
     const spread=helm?(secondary?1.55/f:3.5):3.13;
     let muzzle=0;
     for(let x of [-spread,0,spread]){
       const rd=secondary?.75:1;
       const point=q=>[x,1.52+el*(q-5),-q];
       if(helm){
         // Raised gunport coamings stay attached to the armoured face.
         select(turret);
         for(const s of sides){
           const u=x+1.1*s*rd;
           rod(dark,[u,.23,-7.29],[u,3.08,-4.6],.075,8);
           rod(edge,[u,.23,-7.33],[u,3.08,-4.64],.04,7);
         }
         select(elevation);
         rod(shadow,point(4.71),point(6.23),1.27*rd,20);
         const folds=[[5.55,1.25],[5.88,1.23],[6.09,1.14],[6.13,1.17],[6.32,1.13],[6.4,1.04],[6.61,1.10],[6.88,.94],[7.06,.98],[7.27,.84],[7.38,.90],[7.61,.76],[7.72,.78],[7.94,.67],[8.13,.69],[8.26,.56],[8.55,.54]];
         turned(canvas,point,folds.map(([d,r])=>[d,r*rd]),32,0,true);
         rod(ochre,point(8.31),point(8.53),.586*rd,22,.566*rd,0);
         rod(dark,point(8.49),point(8.61),.543*rd,22);
         select(recoil);
         gunTube(point,secondary);
         pivot('Muzzle'+(++muzzle),recoil,x*f,0,-(19.923-5)*Math.hypot(1,el)*f);
         continue;
       }
       // Canvas blast bags and stepped jackets with dark open muzzles.
       rod(dark,point(5.06),point(6.35),1.21*rd,14);
       rod(canvas,point(5.71),point(7.49),1.16*rd,14,.79*rd,0);
       rod(ochre,point(7.47),point(8.51),.79*rd,14,.57*rd,0);
       for(let i=0;i<4;i++)rod(canvas,point(6.28+i*.52),point(6.4+i*.52),rd*(1.1-.136*i),14);
       rod(steel,point(8.45),point(11.06),.52*rd,16,.47*rd,0);
       rod(steel,point(11),point(19.9),.45*rd,16,.34*rd,0);
       for(let q of [8.6,10.58,11.11,12.8,19.78])rod(dark,point(q-.08),point(q+.08),rd*(q<11.14?.52:q<14?.46:.366),16);
       rod(black,point(19.895),point(19.923),rd*(secondary?.202:.23),16);
     }
     select(turret);
     for(let x of [-2.75,2.75]){
       cyl(steel,x,3.98,.87,.54,.28,10);
       box(light,x,4.19,.87,.3,.19,.29);
     }
     if(helm){
       // Rear inspection plates, lifting lugs, roof reinforcements and
       // service covers rotate with the turret, including its AA platform.
       for(let s of sides){
         for(let i=0;i<5;i++){
           const v=1.82+i*.96;
           rod(steel,[s*4.96,roofY(v),v],[s*4.97,roofY(v)+.22,v],.05);
           if(i)rod(dark,[s*4.97,roofY(v-.96)+.22,v-.96],[s*4.97,roofY(v)+.22,v],.055);
         }
         box(steel,s*2.47,1.48,8.02,1.75,2.03,.18,[-.258,0,0]);
         box(grey,s*2.47,1.48,8.13,1.61,1.91,.09,[-.258,0,0]);
         for(const u of [-.65,.65])for(const h of [.8,2.1])
           box(dark,s*2.47+u,h,8.2+(1.48-h)*.26,.23,.14,.11);
         for(const v of [-3.45,5.62]){
           cyl(dark,s*1.71,roofY(v)+.076,v,.58,.15,16);
           cyl(grey,s*1.71,roofY(v)+.182,v,.51,.08,16);
         }
       }
       for(const v of [-2.55,-.24,2.12,4.55,6.59])
         rod(steel,[-4.37,roofY(v)+.018,v],[4.37,roofY(v)+.018,v],.046);
     }
     if(roofGuns)for(let s of sides)aa(s*4.13,4.69,3.27,false,0.15*s,turret);
     select();
     mat=old;
   });
 }
 // The enclosed AA gunhouses have a real U-shaped opening. Cutting through
 // both the front and roof gives the barrels clearance at high elevation.
 function slottedShield(r0,r1,y0,y1,width,back,col){
   const contour=(r,y)=>{
     const pts=[[-width,y,back],[width,y,back]];
     const start=Math.asin(width/r);
     for(let i=0;i<=24;i++){
       const a=mix(start,tau-start,i/24);
       pts.push([r*sin(a),y,-r*cos(a)]);
     }
     return pts;
   };
   loft(col,contour(r0,y0),contour(r1,y1));
 }
 function type96(y,z,a,xs,length,turret){
   const elevation=pivot('Elevation',turret,0,y,z,0,a);
   const recoil=pivot('Recoil',elevation);
   select(recoil);
   let i=0;
   for(const x of xs){
     const p=q=>[x,y+q*sin(a),z-q*cos(a)];
     // The box magazine, breech, cooling collar, tapered jacket and open
     // flash suppressor travel together on this short-recoil game rig.
     rod(shadow,p(-.67),p(.61),.117,8,.095);
     box(steel,...p(-.28),.21,.25,.72,[a,0,0],3);
     box(steel,x,y+.35*cos(a)-.18*sin(a),z+.18*cos(a)+.35*sin(a),.134,.49,.249,[a,0,0],3);
     rod(black,p(.57),p(length-.25),.069,10,.042);
     for(const q of [.71,.84,.97])rod(dark,p(q),p(q+.06),.084,8);
     turned(dark,p,[[length-.27,.044],[length-.16,.043],[length-.02,.063],[length,.062]],12);
     turned(steel,p,[[length,.062],[length,.0125]],12);
     turned(black,p,[[length,.0125],[length-.105,.0125],[length-.105,0]],12);
     pivot('Muzzle'+(++i),recoil,x,0,-length);
   }
 }
 function aa(x,y,z,closed,angle=0,parent=ship){
   frame(x,y,z,-angle,()=>{
     cyl(dark,0,.08,0,1.78,.16,14);
     cyl(steel,0,.25,0,1.72,.21,14,1.88);
     const turret=pivot('Navy_25_'+(++aaCount),parent,x,y,z,-angle);
     select(turret);
     if(closed){
       if(helm){
         cyl(grey,0,.66,0,1.83,.66,24);
         cyl(shadow,0,1.006,0,1.78,.032,24);
         slottedShield(1.83,1.83,.984,1.31,.67,.57,grey);
         slottedShield(1.85,1.49,1.295,1.70,.67,.57,edge);
         for(const s of sides){
           rod(dark,[s*.69,1.02,-1.69],[s*.69,1.32,-1.69],.043,6,.043,0);
           rod(dark,[s*.69,1.32,-1.69],[s*.69,1.71,-1.32],.043,6,.043,0);
           rod(steel,[s*.69,1.71,-1.32],[s*.69,1.71,.57],.044,6,.044,0);
           box(steel,s*.552,1.19,-.17,.12,.46,.47);
           box(dark,s*.965,1.21,-1.55,.31,.118,.14);
         }
         box(steel,0,.851,-1.81,1.46,.15,.13);
       }else{
         cyl(grey,0,.82,0,1.83,.98,14);
         cyl(edge,0,1.49,0,1.85,.42,14,1.49);
         box(shadow,0,1.37,-1.44,1.6,.96,1.08);
       }
       for(let s of sides){
         box(steel,s*1.17,1.73,.09,.51,.14,1.19);
         for(let i=0;i<5;i++)box(dark,s*1.17,1.805,i*.23-.36,.41,.025,.07);
       }
       cyl(grey,0,1.71,.81,.46,.18,10);
     }else{
       for(let i=0;i<7;i++){
         const a=(i-3)*.61;
         box(steel,1.66*sin(a),.61,1.66*cos(a),1.11,.66,.12,[0,a,0]);
       }
       cyl(dark,0,.69,0,.47,.81,8);
       for(let s of sides){
         box(steel,s*.78,.98,.1,.21,.88,1.3);
         box(dark,s*.89,.76,.83,.55,.22,.54);
         box(ochre,s*1.07,.64,-.72,.41,.55,.43);
       }
     }
     const a=.38+rand()*.39;
     if(helm){
       type96(1.38,-.12,a,[-.42,0,.42],2.39,turret);
       select(parent===ship?null:parent);
       return;
     }
     for(let u of [-.42,0,.42]){
       const pt=q=>[u,1.38+q*sin(a),-.12-q*cos(a)];
       rod(shadow,pt(-.76),pt(1.08),.142,7);
       rod(black,pt(.91),pt(2.25),.081,7,.057);
       rod(dark,pt(2.21),pt(2.39),.082,7,.097);
       box(steel,u,1.77,-.26,.25,.53,.33,[a,0,0]);
     }
   })
 }
 function dp(x,y,z,s,closed){
   frame(x,y,z,-s*pi/2,()=>{
     cyl(steel,0,.35,0,3.22,.71,20);cyl(dark,0,.78,0,3.03,.15,20);
     const turret=pivot('Navy_127_'+(++dpCount),ship,x,y,z,-s*pi/2);
     select(turret);
     if(closed){
       cyl(grey,0,1.65,0,3.03,1.65,20);cyl(grey,0,2.86,0,3.03,.79,20,2.38);
       box(dark,0,2.52,-1.79,2.24,1.68,2.11);
       box(steel,0,3.31,1.13,1.27,.15,1.38);
       for(let i=0;i<6;i++)box(dark,0,3.39,.6+i*.2,1.14,.04,.096);
       for(let j of sides)cyl(dark,j*1.46,3.28,.97,.21,.11,8);
     }else{
       for(let i=0;i<12;i++){
         let a=(i-5.5)*.416;
         box(grey,3*sin(a),1.54,3*cos(a),1.31,1.65,.18,[0,a,0]);
       }
       cyl(dark,0,1.39,0,1.64,1.14,12);
       for(let j of sides){
         box(grey,j*1.23,1.98,0,.74,1.82,2.36);box(dark,j*1.27,2.91,0,.71,.12,1.85);
         box(steel,j*1.87,1.62,.27,.73,1.41,1.23);
         rod(dark,[j*1.24,2.14,0],[j*1.82,2.14,0],.34,10);
       }
     }
     const a=.28+rand()*.48;
     const elevation=pivot('Elevation',turret,0,2.45,0,0,a);
     const recoil=pivot('Recoil',elevation);
     let muzzle=0;
     if(helm)for(const j of sides){
       if(closed){
         // Protective shield roof slots, edging and upper inspection covers.
         box(shadow,j*.63,3.256,-1.12,.91,.038,2.48);
         box(shadow,j*.63,2.85,-2.585,.91,1.02,.135,[-.68,0,0]);
         box(dark,j*.63,2.12,-2.947,.91,.77,.118);
         box(steel,j*1.16,3.276,-1.02,.076,.09,2.35);
       }else{
         box(steel,j*1.92,2.18,.19,.96,.23,1.67);
         box(ochre,j*2.08,1.41,1.12,.62,.16,.55);
         rod(shadow,[j*1.68,2.63,.17],[j*2.08,2.63,.17],.21,10);
       }
     }
     for(let u of [-.63,.63]){
       const pt=q=>[u,2.45+q*sin(a),-q*cos(a)];
       if(helm){
         select(elevation);
         rod(dark,pt(-1.33),pt(1.71),.41,12);
         box(steel,u,2.45-.48*sin(a),.48*cos(a),.78,.81,2.15,[a,0,0]);
         select(recoil);
         rod(steel,pt(-1.69),pt(2.48),.338,14);
         rod(dark,pt(2.16),pt(2.44),.394,14);
         turned(dark,pt,[[2.43,.206],[3.37,.194],[3.42,.209],[3.57,.209],[3.61,.177],[6.63,.14],[6.69,.151],[6.78,.151]],14);
         turned(steel,pt,[[6.78,.151],[6.78,.0635]],14);
         turned(black,pt,[[6.78,.0635],[6.18,.0635],[6.18,0]],14);
         pivot('Muzzle'+(++muzzle),recoil,u,0,-6.78);
         continue;
       }
       rod(steel,pt(-1.68),pt(2.48),.338,10);
       rod(dark,pt(2.43),pt(6.74),.206,10,.14);
       rod(black,pt(6.73),pt(6.78),.081,10);
       rod(dark,pt(2.16),pt(2.44),.394,10);
     }
     select();
   })
 }
 function antiAircraft(){
   beveled(steel,0,18.3,9.9,49,7.31,13.72,1.82);
   for(let s of sides){
     beveled(steel,s*7.29,21,6.19,30,7.46,12.61,1.4);
     beveled(grey,s*12.2,17.9,5.82,24,7.48,9.74,1.1);
     for(let [x,z] of [[12,7],[11.4,17.24],[12.4,26.8]]){
       cyl(steel,s*x,8.57,z,3.22,2.34,20);
       dp(s*x,9.69,z,s,true);
     }
     for(let [x,z] of [[7.52,11.12],[6.82,22.71],[7.12,30.86]]){
       cyl(steel,s*x,10.0,z,3.14,5.44,20);
       dp(s*x,12.52,z,s,false);
     }
     for(let z of [5.39,11.08,16.77,22.46,28.15]){
       cyl(steel,s*18.69,7.47,z,1.15,1.43,14,2.1);aa(s*18.69,8.16,z,true,s*pi/2);
     }
     for(let [x,z,y] of [[15.21,2.18,9.36],[11.6,-.18,10.77],[15.34,33.14,9.54],[11.84,36.21,10.69],[7.5,38.33,11.41]]){
       cyl(grey,s*x,(y+7.4)/2,z,1.93,y-7.4,14,2.06);aa(s*x,y,z,true,s*1.54);
     }
     for(let [x,z,y] of [[5.1,-2.32,12.27],[7.64,1.24,13.32],[4.32,34.29,15.02],[2.82,42.07,16.09]]){
       cyl(steel,s*x,(y+7.4)/2,z,1.67,y-7.4,14);cyl(grey,s*x,y-.64,z,1.67,1.25,14,2.14);
       aa(s*x,y,z,false,s*1.47);
     }
     for(let [x,z] of [[10.48,-37.24],[9.2,-18.1],[9.01,-5.9],[11.04,43.86],[9.11,49.04],[10.04,71.27],[3.02,126.2]]){
       aa(s*x,deck(z)+.055,z,false,z>120?pi:s*1.32);
       if(z<120)for(let i=-2;i<=2;i++){
         let a=i*.36;
         box(ochre,s*(x+2.05*cos(a)),deck(z)+.32,z+2.05*sin(a),.49,.53,.81,[0,-s*a,0]);
         box(canvas,s*(x+2.05*cos(a)),deck(z)+.6,z+2.05*sin(a),.48,.11,.79,[0,-s*a,0]);
       }
     }
     for(let [x,z] of [[15.06,97.1],[14.03,103.25]]){cyl(grey,s*x,7.33,z,1.82,1.14,14,2.18);aa(s*x,7.88,z,true,s*1.71)}
   }
 }
 function tower(){
   beveled(grey,0,2.91,9.64,13.09,7.41,18.74,2.37);
   cyl(steel,0,14.77,-3.11,3.09,8.36,22);
   cyl(grey,0,18.84,-3.11,3.13,.41,22);
   for(let j=-4;j<5;j++){
     let a=j*.29;
     box(shadow,3.08*sin(a),18.21,-3.11-3.08*cos(a),.59,.22,.14,[0,-a,0]);
   }
   beveled(steel,0,2.94,7.36,11.11,17.59,24.06,1.84,.95);
   beveled(grey,0,3.29,6.21,8.16,23.59,33.33,1.37,.93);
   for(let [y,w,d] of [[18.97,9.82,12.36],[23.93,8.28,10.61],[32.91,6.81,8.94],[35.29,7.68,9.05]]){
     beveled(steel,0,3.06,w,d,y,y+.29,1.1);beveled(edge,0,3.06,w+.22,d+.19,y+.25,y+.34,1.1);
   }
   beveled(dark,0,2.81,6.44,8.61,33.13,34.62,1.44);
   beveled(grey,0,2.81,7.38,9.07,34.23,35.32,1.44);
   for(let i=-4;i<=4;i++)box(glass,i*.43,33.69,-1.51,.33,.54,.11,null,4);
   for(let s of sides){
     for(let i=0;i<8;i++)box(glass,s*3.23,33.7,.27+i*.71,.12,.61,.5,null,4);
     for(let i=0;i<4;i++)box(glass,s*3.64,19.76,1.21+i*.96,.16,.55,.76,null,4);
     for(let [x,z,y,r] of [[4.8,.45,19.91,1.6],[5.84,3.21,21.35,1.44],[4.8,5.78,23.66,1.62],[3.63,1.65,26.48,1.31],[3.48,5.94,28.07,1.5],[3.2,1.14,31.99,.91]]){
       cyl(steel,s*x,y-1.53,z,r*.44,1.87,12,r);cyl(grey,s*x,y-.14,z,r,.96,12);
       box(steel,s*x*.74,y-.73,z,x*.56,.54,r*1.36);
       cyl(dark,s*x,y+.61,z,r*.57,.79,12);oval(grey,s*x,y+1.03,z,r*.59,.48,r*.59);
       box(dark,s*(x+r*.48),y+1.01,z,.42,.36,.69);
       hoop(s*x,y+.3,z,r,.61,11);
     }
     rod(dark,[s*2.1,27.86,7.39],[s*2.1,34.11,7.39],.08);
     for(let j=0;j<14;j++)rod(edge,[s*2.09,27.86+j*.43,7.38],[s*1.39,27.86+j*.43,7.38],.045);
   }
   for(let j=-5;j<=5;j++){
     let a=j*.26;
     box(canvas,3.59*sin(a),35.81,2.99-4.46*cos(a),1.06,.67,.48,[0,-a,0]);
   }
   // Director, 15-m binocular rangefinder and paired Type 21 mattress frames.
   cyl(steel,0,36.38,3.37,2.1,1.64,24);cyl(dark,0,37.43,3.37,2.52,.54,24);
   cyl(grey,0,38.15,3.37,2.31,1.36,24);cyl(steel,0,39.43,3.37,1.62,1.22,22);
   cyl(edge,0,40.16,3.37,1.66,.23,22,1.02);
   box(steel,0,36.74,3.36,15.43,1.05,1.47);
   for(let s of sides){
     box(grey,s*7.38,36.72,3.42,.84,1.42,1.89);
     box(glass,s*7.39,36.82,2.44,.57,.67,.13,null,4);
     box(dark,s*3.01,37.08,3.44,.53,1.69,1.84);
     for(let i=0;i<10;i++)box(shadow,s*(2.31+i*.46),38.13,4.57,.055,1.75,.13);
     for(let j=0;j<6;j++)box(dark,s*4.38,37.28+j*.34,4.57,4.22,.063,.13);
     rod(steel,[s*2.46,36.51,4.33],[s*6.56,38.95,4.56],.062);
     rod(steel,[s*6.51,36.51,4.33],[s*2.31,38.95,4.56],.062);
   }
   box(steel,0,34.42,7.72,2.37,.36,4.78);box(dark,0,35.07,9.72,2.41,.93,.47);
   curve(dark,[[0,39.73,4.62],[0,41.1,6.12],[0,43.27,6.39]],.1);
   rod(shadow,[0,40.01,3.4],[0,42.31,3.4],.076);rod(dark,[-1,41.39,3.4],[1,41.39,3.4],.068);
   // Aft director tower.
   cyl(steel,0,15.92,39.56,2.22,9.61,19);cyl(grey,0,19.28,39.56,3.15,1.21,18);
   cyl(dark,0,20.82,39.56,2.18,1.94,18);box(grey,0,20.84,39.56,6.89,1.23,1.28);
   cyl(grey,0,22.58,39.56,1.53,1.67,16);cyl(edge,0,23.52,39.56,1.56,.24,16,1.05);
   hoop(0,19.87,39.56,3.15);
 }
 function funnel(){
   beveled(steel,0,19,8.08,17.41,13.22,18.48,1.29,.92);
   function ring(y,f=1){
     const pts=[];for(let i=0;i<36;i++){
       let a=tau*i/36,z=4.22*f*cos(a);
       pts.push([2.26*f*sin(a),y-(y>28?z*.217:0),19.23+(y-17)*.354+z]);
     }return pts;
   }
   for(let [a,b,c,f] of [[17.92,21.8,grey,1.19],[21.8,28.93,steel,1],[28.93,30.69,shadow,1],[30.68,30.93,dark,1.04]]){
     loft(c,ring(a,f),ring(b));curve(dark,ring(b,1.02).concat([ring(b,1.02)[0]]),.089);
   }
   loft(black,ring(30.95,.91),ring(30.98,.91));
   for(let s of sides)for(let j=-2;j<3;j++){
     const x=2.28*s*Math.sqrt(1-(j*.37)**2),z=20.96+j*1.55;
     curve(dark,[[x,21.47,z],[x+s*.22,22.03,z+.19],[x+s*.22,28.15,z+2.35],[x,28.35,z+2.58]],.14,8);
     rod(edge,[x+s*.22,24.09,z+.91],[x+s*.22,24.28,z+.98],.183,8);
   }
   for(let j=-3;j<=3;j++){
     const z=24.14+j,dx=2.12*Math.sqrt(1-j*j/16);
     rod(steel,[-dx,30.99-j*.217,z],[dx,30.99-j*.217,z],.083);
   }
   rod(steel,[0,31.88,20.01],[0,30.15,28.14],.098);
   rod(dark,[0,15.32,30.6],[0,41.34,38.07],.36,10,.238);
   rod(dark,[0,23.41,32.94],[0,37.88,43.67],.25,9,.122);
   for(let s of sides){
     rod(steel,[s*6.51,12.72,36.6],[0,29.51,34.76],.23,9,.148);
     rod(shadow,[s*7.27,34.41,41.09],[0,32.33,35.42],.12);
     rod(shadow,[s*7.27,34.41,41.09],[0,35.51,36.49],.105);
     wire([s*7.27,34.41,41.09],[s*2.15,12.51,62.18],.41);
     wire([s*7.27,34.41,41.09],[s*1.8,34.31,7.31],.82);
     wire([s*4.3,35.47,4.11],[s*.04,32.61,35.68],1.47);
   }
   for(let [y1,y2] of [[28.57,31.49],[32.17,35.02],[34.91,35.44]])rod(dark,[0,y1,30.6+(y1-15.32)*.287],[0,y2,32.94+(y2-23.41)*.741],.118);
   cyl(grey,0,18.41,30.91,1.68,5.32,12);cyl(steel,0,21.11,30.91,2.16,.62,12);hoop(0,21.42,30.91,2.06);
   rod(dark,[0,20.33,30.91],[0,27.41,31.18],.139);
   for(let p=0;p<6;p++)rod(steel,[-1.71,22.94+p*.71,31.2],[1.71,22.94+p*.71,31.2],.064);
   rod(steel,[0,8.21,-129.58],[0,13.38,-129.58],.12,8,.059);
   rod(steel,[0,5.2,130.51],[0,15.44,131.38],.143,8,.068);
   // Keep the bow stay above the upper observation windows in bridge view.
   if(helm)wire([0,13.18,-129.57],[0,42.21,3.4],1.46,.012,23);
   else wire([0,13.18,-129.57],[0,34.82,1.19],1.46,.049,23);
   wire([0,37.81,43.67],[0,15.39,131.34],.73,.046,19);
   wire([0,40.53,37.93],[0,35.19,8.01],1,.048,12);
 }
 // Additional deck fittings and stern machinery.
  function capstan(x,z,r=1){
   const h=deck(z);
   cyl(dark,x,h+.09,z,r*1.16,.24,22);cyl(grey,x,h+.26,z,r,.24,20,.75*r);
   cyl(steel,x,h+.49,z,r*.71,.31,18);cyl(grey,x,h+.72,z,r*.75,.24,20,r);
   cyl(edge,x,h+.88,z,r*1.03,.11,20);cyl(steel,x,h+.95,z,r*.87,.11,20);
   for(let j=0;j<8;j++){let a=j*pi/4;cyl(dark,x+.71*r*cos(a),h+1.028,z+.71*r*sin(a),.058,.067,6)}
 }
 function bollard(x,z){
   let y=deck(z);
   box(steel,x,y+.1,z,1.05,.24,2.31);
   for(let dz of sides){
     cyl(dark,x,y+.38,z+dz*.57,.287,.54,12);cyl(grey,x,y+.69,z+dz*.57,.35,.12,12);
   }
 }
 function locker(x,y,z,w,h,d,along=1){
   box(steel,x,y+h/2,z,w,h,d);
   box(grey,x,y+h+.04,z,w+.1,.11,d+.06);
   for(let sign of sides){
     let X=x+sign*(w/2+.039);box(dark,X,y+h*.5,z,.09,h*.79,d*.83);
     for(let j=0;j<6;j++)box(grey,X+sign*.065,y+(.21+j*.11)*h,z,.13,h*.046,d*.78,[0,0,-sign*.33])
   }
 }
 function deckstrip(c,a,b,w,height=.036){
   const p=V(...a),q=V(...b),v=q.clone().sub(p).cross(axis).normalize().multiplyScalar(.5*w);
   p.y+=height;q.y+=height;
   quad(c,p.clone().add(v).toArray(),q.clone().add(v).toArray(),q.clone().sub(v).toArray(),p.clone().sub(v).toArray());
 }
 function anchors(){
   // Gold imperial chrysanthemum at the flared stem.
   rod(ochre,[0,7.92,-130.51],[0,7.92,-131.42],.86,32,.93);
   for(let layer of [0,1])for(let i=0;i<16;i++){
     let a=(i+.5*layer)*pi/8,rr=.516-layer*.069;
     oval(layer?0xd3a342:0x8c622e,rr*sin(a),7.92+rr*cos(a),-131.452-.07*layer,.113,.429,.087,10,3,[0,0,-a]);
   }
   oval(0xc59844,0,7.92,-131.62,.19,.19,.066,12,3);
   capstan(0,-100.97,.97);
   for(let s of sides){
     let p=s*4.47,y=deck(-123.76);
     oval(shadow,p,y+.04,-123.76,.85,.081,1.29);
     oval(steel,p,y+.08,-123.77,.673,.111,1.05);
     oval(black,p,y+.19,-123.76,.46,.093,.76);
     capstan(s*3.7,-92.41,1.19);
     // Hawse holes, anchor stock and flukes.
     const q=4.51;
     rod(steel,[s*(q-.58),5.89,-124.1],[s*(q+.18),5.89,-124.1],.87,18,.72,0);
     rod(shadow,[s*(q+.15),5.89,-124.1],[s*(q+.23),5.89,-124.1],.54,16);
     rod(dark,[s*(q+.29),5.92,-124.12],[s*(q+.58),5.62,-122.41],.192,8,.137);
     rod(steel,[s*(q+.36),5.18,-124.49],[s*(q+.36),6.59,-124.49],.127,9);
     for(let u of sides){
       rod(dark,[s*(q+.36),5.9+u*.65,-124.58],[s*(q+.51),5.91+u*.86,-123.61],.18,8,.31);
       rod(grey,[s*(q+.51),5.91+u*.86,-123.61],[s*(q+.58),5.73+u*.71,-123.09],.32,8,.08);
     }
     const path=z=>[s*mix(4.49,3.72,(z+123.76)/31.36),deck(z),z];
     for(let z=-123;z<-94;z++)deckstrip(0x565a5e,path(z),path(z+1.01),1.04);
     // Alternating flat and upright chain links.
     for(let i=0;i<75;i++){
       let z=-123.2+i*.39,[x,y]=path(z);
       let pts=[];
       for(let j=0;j<=8;j++){let a=j*pi/4;
         pts.push([x+(i%2?0:.172*sin(a)),y+.211+(i%2?.157*sin(a):0),z+.297*cos(a)]);
       }
       curve(i%2?0x292a2c:0x3d4042,pts,.066,5);
     }
     for(let x of [-1.71,1.72]){
       rod(shadow,[s*4.48,y+.33,-123.87],[s*(4.1+x),deck(-115)+.11,-115],.071);
       cyl(grey,s*(4.1+x),deck(-115)+.21,-115,.21,.34,10);
     }
     for(let z of [-121,-101.2,-62.8,-12.31,59.4,110.4,121]){
       let x=s*(z===-121?1.42:beam(z)-1.22);bollard(x,z);
     }
     for(let z of [-83,-56,-39.56,-27,-11,42.68,57.98,71,114.25])hatch(s*beam(z)*.61,deck(z),z,1.05,1.93);
     for(let z of [-88,-80,-68,-48,-36,-22,-11.3,40.7,58.6,67.5]){
       box(0xe3ddd0,s*(beam(z)-.61),deck(z)+.064,z,.64,.047,.83);
     }
     // Forward spray deflector and small ready-use lockers.
     const platePts=[[0,5.97,-64.52],[s*6.02,5.97,-64.52],[s*10.33,5.97,-62.07]];
     for(let j=0;j<2;j++){
       let u=platePts[j],v=platePts[j+1],a=u.slice(),b=v.slice();a[1]+=1.01;b[1]+=1.01;
       if(s===1)quad(steel,u,a,b,v);else quad(steel,v,b,a,u);
       if(s===1)quad(grey,v,b,a,u);else quad(grey,u,a,b,v);
       rod(edge,a,b,.078);
     }
     for(let i=1;i<=6;i++){
       const z=-64.52+Math.max(0,i*1.47-6)*.575;
       rod(steel,[s*i*1.47,6.99,z],[s*i*1.47,6.01,z+.71],.085);
     }
     locker(s*5.1,6.03,-63.64,1.21,.86,1.21);
     locker(s*8.1,6.03,-62.5,1.31,.66,1.11);
     // Companionway and safety lines.
     for(let z of [-61.15,-37.83,-8.15,46.9,65.46]){
       const a=s*(beam(z)-.14),h=deck(z);
       wire([a,h+1.07,z],[s*(beam(z+4.4)-.14),deck(z+4.4)+1.07,z+4.4],.64,.043,7,dark);
       cyl(steel,a,h+.59,z,.104,1.22,7);
     }
   }
   locker(2.22,deck(-87.12),-87.12,3.05,1.11,3.27);box(ochre,2.22,deck(-87.12)+1.224,-87.12,2.23,.063,1.51);
   locker(-1.09,deck(-82.91),-82.91,1.43,.74,1.44);
   for(let x=-4;x<=4;x+=1.5){for(let z=-126;z<-87;z+=2)deckstrip(0x8d8f8e,[x,deck(z),z],[x,deck(z+2),z+2],.113,.057)}
 }
 function aviation(){
   const p=7.69;
   for(let s of sides){
     const deckEdge=[[10.17,76],[18.94,72.88],[17.51,78],[17.51,98.53],[16.17,100.64],[15.38,105.71],[11.1,108.61],[10.63,113.15],[8.09,113.61],[5.23,108.31],[3.53,108.31],[3.53,105.11],[0,105.11],[0,76]];
     plate(steel,deckEdge.map(([x,z])=>[s*x,z]),7.38,p);
     // Recessed side openings below the flight deck, with ribs, rails and ladders.
     const pts=[];
     for(let z=77;z<104;z+=2){
       let x=s*beam(z);rod(dark,[x-s*.1,3.62,z],[x+s*.72,7.43,z],.131,7);
       rod(steel,[x-s*.32,5.43,z],[s*16.71,7.4,z],.128,6);
       pts.push([x+s*.39,4.56,z]);
     }rail(pts,.64,.039);
     for(let x of [13.7,14.36,15.02,15.68,16.34,17.01]){
       box(0x545e60,s*x,p+.011,87,.104,.03,18.12);
     }
     for(let z=78;z<96;z+=.32)box(dark,s*15.41,p+.023,z,3.71,.037,.056);
     // Dual trolley railways, turntables, tie-down stripes and linoleum walkways.
     let paths=[[[s*14.54,p,68.6],[s*9.83,p,108.03]],[[s*8.43,p,108.62],[0,p,87.93]],[[s*11.12,p,100.87],[0,p,100.87]]];
     for(let [a,b] of paths){
       let swing=V(...a).sub(V(...b)).cross(axis).normalize().multiplyScalar(.46);
       for(let i of sides){
         let pt=c=>V(...c).addScaledVector(swing,i).add(V(0,.097,0)).toArray();
         rod(dark,pt(a),pt(b),.087,7);rod(edge,pt(a).map((v,j)=>j===1?v+.062:v),pt(b).map((v,j)=>j===1?v+.062:v),.048,5);
       }
     }
     deckstrip(0x8b5741,[s*12.84,p,67],[s*8.43,p,107],1.43);
     deckstrip(light,[s*13.91,p,67],[s*9.16,p,107],.13,.055);
     for(let x of [4.72,10.97]){
       cyl(dark,s*x,p+.177,100.87,1.32,.175,18);cyl(grey,s*x,p+.273,100.87,1.22,.087,18);
       for(let i of sides)box(dark,s*x,p+.329,100.87+.41*i,2.28,.06,.104);
     }
     // Twin Kure catapults, exposed lattice beams.
     let x=s*9.73;
     cyl(steel,x,6.36,114.64,1.05,3.27,21,2.05);cyl(dark,x,8.03,114.64,2.13,.29,22);
     for(let i of sides){
       let xx=x+.58*i;
       for(let y of [8.36,9.24])box(y===8.36?steel:grey,xx,y,117.71,.184,.164,18.09);
       for(let j=0;j<16;j++){
         let a=108.71+j*1.126,b=a+1.126;
         rod(dark,[xx,8.42,a],[xx,9.17,b],.063);
         rod(steel,[xx,9.17,a],[xx,8.42,b],.063);
         rod(steel,[xx,8.42,a],[xx,9.17,a],.071);
       }
     }
     box(grey,x,8.42,117.71,1.03,.184,18.13);
     box(shadow,x,9.13,117.71,.44,.14,18.14);
     box(steel,x,9.32,110.41,1.67,.35,2.61);
     for(let a of sides)box(grey,x+a*.58,9.72,110.41,.21,.56,2.08);
     wire([x,9.39,112.06],[x,9.42,126.71],.12,.047);
     rail(Array.from({length:9},(_,i)=>[s*17.22,7.69,79+i*2]),.74,.041);
     // Aft hangar hatch and crane-side track.
     box(shadow,s*1.72,p+.022,106.21,3.38,.085,2.91);
     box(dark,s*1.56,5.46,111.96,3.11,.26,7.04);
     rod(steel,[s*3.9,5.48,111.91],[s*3.9,5.48,124.39],.093);
     rod(steel,[s*4.42,5.48,112.02],[s*4.42,5.48,122.19],.077);
     for(let j=0;j<5;j++)box(edge,s*2.72,5.52+j*.44,110.29-j*.46,1.01,.17,.46);
     locker(s*2.44,7.69,104.93,1.17,.87,1.77);
   }
   cyl(dark,0,7.86,87.93,1.37,.21,20);cyl(grey,0,8.02,87.93,1.19,.11,20);
   // Plane retrieval crane in the stowed position.
   cyl(grey,0,6.32,123.63,1.38,2.13,16,.94);cyl(dark,0,7.55,123.63,1.53,.41,16);
   for(let s of sides){
     let x=s*.66;
     rod(steel,[x,7.62,123.66],[x,8.86,123.66],.16);
     for(let y of [8.02,9.21]){
       rod(steel,[x,y,123.39],[x*.44,y+.77,105.86],.099);
       rod(steel,[x,y,123.39],[x*.83,y+.29,129.2],.098);
     }
     for(let i=0;i<16;i++){
       let a=i/16,b=(i+1)/16;
       rod(dark,[x*(1-.56*a),(i%2?9.23:8.04)+.77*a,123.39-17.53*a],[x*(1-.56*b),(i%2?8.04:9.23)+.77*b,123.39-17.53*b],.071);
     }
     for(let i=0;i<5;i++)rod(dark,[x,8.03+i*.054,123.52+i*1.1],[x*.86,9.25+i*.054,124.62+i*1.1],.063);
     wire([x*.39,10.36,105.73],[x*.85,9.68,129.19],.41,.034,9);
   }
   box(grey,0,8.53,127.52,1.71,.76,3.27);
   rod(steel,[-.55,9.74,105.79],[.55,9.74,105.79],.47,12);rod(shadow,[0,9.74,105.68],[0,8.26,105.68],.044);
 }

 function superstructure(){
   for(let s of sides){
     // Semi-enclosed Type 94 high angle directors and access galleries.
     for(let z of [5.2,29.92]){
       const x=s*8.14;
       cyl(steel,x,13.92,z,1.19,4.81,14,1.56);
       cyl(dark,x,16.17,z,1.66,.32,16);
       cyl(grey,x,17.02,z,1.61,1.49,16,1.47);
       cyl(edge,x,17.87,z,1.61,.19,16);cyl(grey,x,18.11,z,1.46,.33,16,1.09);
       box(steel,x,17.43,z,.79,.92,5.07);
       for(let side of sides){
         box(grey,x,17.44,z+side*2.27,1.06,1.11,.76);
         box(glass,x+s*.54,17.48,z+side*2.31,.09,.52,.51,null,4);
       }
       for(let j=0;j<4;j++)rod(edge,[x+s*1.65,14.63+j*.36,z-.41],[x+s*1.65,14.63+j*.36,z+.41],.044);
       rod(dark,[x+s*1.13,13.01,z],[x+s*1.63,16.07,z],.066);
       rod(dark,[x+s*1.84,12.73,z],[x+s*1.63,16.07,z],.067);
     }
     // Four large searchlights, individual yokes, reflector glazing and guards.
     for(let z of [20.49,26.11]){
       let x=4.29*s;
       cyl(steel,x,15.98,z,.92,4.46,16,1.39);cyl(grey,x,18.34,z,1.84,.45,20);
       cyl(steel,x,18.79,z,.59,.54,12);hoop(x,18.55,z,1.71,.82,15);
       for(let i of sides)box(grey,x,19.62,z+i*.91,.42,1.46,.25);
       rod(grey,[x-s*.63,20.11,z],[x+s*.61,20.16,z],.876,18);
       rod(dark,[x+s*.61,20.16,z],[x+s*.76,20.16,z],.926,18);
       rod(0x6c8c98,[x+s*.77,20.16,z],[x+s*.79,20.16,z],.798,18,.798,4);
       for(let i=-1;i<=1;i++){
         rod(dark,[x+s*.83,19.44,z+.34*i],[x+s*.83,20.88,z+.34*i],.036,5);
         rod(steel,[x+s*.84,20.16+i*.34,z-.72],[x+s*.84,20.16+i*.34,z+.72],.033,5);
       }
     }
     for(let z of [12.06,15.93,30.19]){
       let x=4.2*s;locker(x,14.91,z,1.56,3.86,1.81);
       rod(steel,[x+.21*s,12.62,z+.69],[x+.21*s,15.59,z+.69],.53,10);
       cyl(grey,x,18.97,z,.91,.37,14);
       for(let n=-2;n<3;n++)box(dark,x,19.19,z+.21*n,1.19,.06,.083);
     }
     for(let z of [3.91,10.83,16.75,22.36,28.09,33.76]){
       let x=s*15.43;
       locker(x,7.62,z,1.39,1.66,1.33);
       box(dark,x,8.67,z+.74,.42,.37,.18);
     }
     for(let [z,l] of [[-53,1.38],[-47.61,1.9],[-40,1.2],[-30.28,1.62],[-11.34,1.39],[1.26,1.27],[37.62,1.57],[55,1.01],[61.38,1.26]]){
       let x=s*(beam(z)-.77),y=deck(z);
       box(steel,x,y+.14,z,.83,.34,l);box(steel,x,y+.48,z,.96,.17,l+.07);
       for(let j of sides)rod(dark,[x,y+.51,z+.41*j],[x,y+.86,z+.41*j],.105,7);
     }
     for(let [x,z] of [[8.61,-40.73],[8.87,-24.36],[9.43,55.73]]){
       hatch(s*x,deck(z),z,2.26,1.26);locker(s*(x+.26),deck(z),z+1.64,1.51,.78,.69);
     }
     for(let [x,z,y] of [[5.1,2,20.27],[4.77,5.16,25.8],[3.31,2.01,29.2],[3.21,3.97,31.31],[3.58,39.4,19.22]]){
       let l=z>30?1.73:2.04;
       box(steel,s*x,y,z,.17,.92,l+.33);
       for(let j=0;j<6;j++)box(dark,s*(x+.11),y-.3+j*.124,z,.102,.067,l);
     }
     // Exterior ladders and inclined supports on both sides of the bridge.
     for(let [z,y0,y1,x] of [[7.11,19.1,33.21,3.53],[8.93,12.17,19.19,4.16],[3.77,24.09,33.11,3.18],[38.99,15.2,21.4,2.38]]){
       for(let t of sides)rod(dark,[x*s,y0,z+t*.32],[x*s,y1,z+t*.32],.055);
       for(let y=y0;y<y1;y+=.39)rod(edge,[x*s,y,z-.32],[x*s,y,z+.32],.041);
       for(let y=y0+.77;y<y1;y+=1.63)rod(steel,[x*s,y,z],[s*(x-.92),y,z],.073);
     }
     // Type 22 surface search horns and bearing platforms.
     rod(steel,[s*3.11,31.44,-.03],[s*3.82,31.73,-.31],.166,9);
     for(let h of [31.29,31.96]){
       rod(steel,[s*3.79,h,.14],[s*3.79,h,-.63],.138,10,.45);
       rod(shadow,[s*3.79,h,-.64],[s*3.79,h,-.67],.37,12);
     }
     cyl(grey,s*3.47,26.12,1.19,.44,.71,12);
     rod(black,[s*3.47,26.53,1.12],[s*4.37,27.03,.31],.121,7);
     rail([[s*4.83,19.3,8.04],[s*4.83,19.3,6.24],[s*4.83,19.3,4.61]],.76);
     for(let z of [8.68,10.86,37.97]){
       let x=s*3.26;rod(steel,[x,12.02,z],[x,20.39,z],.12,8);
       rod(dark,[x,20.27,z],[x,22.05,z],.087);
       rod(steel,[x-.4,21.26,z],[x+.4,21.26,z],.071);
     }
     for(let z of [7.62,10.68]){
       const a=[s*2.42,34.44,z],b=[s*3.04,24.22,8.14+(z-8)*.12];
       wire(a,b,.34,.039,12);
       wire([s*1.89,34.5,z],b,.28,.034,12);
       box(grey,s*2.31,34.43,z,.33,.24,1.55);
     }
     for(let j=0;j<6;j++)rod(steel,[s*3.28,32.66,.32+j*.91],[s*2.96,31.73,.32+j*.91],.083);
   }
   for(let z of [-12.86,48.19]){
     select(mounts.get(z<0?-12.85:z));
     const y=z<0?15.4:14.08;
     rod(dark,[0,y,z],[0,y+3.15,z],.093);
     for(let s of sides)rod(steel,[s*.94,y,z],[0,y+2.32,z],.062);
     cyl(grey,0,y+2.52,z,.226,.19,8);
     select();
   }
   // The two single 25 mm mounts supplement fifty three-gun positions.
   for(let s of sides){
     let x=s*3.73,z=35.89;
     cyl(grey,x,16.68,z,.25,1.09,8);
     if(helm){
       const turret=pivot('Navy_25_'+(++aaCount),ship,x,16.13,z,-s*pi/2);
       frame(x,16.13,z,-s*pi/2,()=>{
         select(turret);
         box(dark,0,.94,.04,.38,.31,.45);
         type96(1.04,0,Math.atan2(1.09,1.89),[0],Math.hypot(1.89,1.09),turret);
         select();
       });
     }else{
       rod(shadow,[x,17.17,z],[x+s*1.89,18.26,z],.063,7);
       box(dark,x,17.26,z,.45,.31,.24);
     }
     cyl(steel,x,16.13,z,.91,.17,10);
   }
   for(let j=0;j<14;j++){
     let y=34.52+j*.438,z=30.6+(y-15.32)*.287;
     rod(edge,[-.39,y,z+.26],[.39,y,z+.26],.04,5);
   }
   for(let s of sides)rod(dark,[s*.32,34.49,36.42],[s*.32,40.78,38.19],.062);
   for(let s of sides)for(let i=0;i<3;i++){
     wire([s*(6.61-1.31*i),34.42,41.02-.4*i],[s*(2.11-.92*i),20.74,39.08],.54,.028,10,steel);
   }
 }
 function flags(){
   // Historical naval ensign and rank pennant. Both sides use actual folded geometry.
   for(let [x,y,z,w,h] of [[-3.19,35.07,41.15,3.93,2.56],[0,41.17,38.12,1.91,1.23]]){
     const p=(u,v)=>[x+.32*sin(8*u+v*1.3)*u+.21*u,y-h*v+.23*sin(10*u+v)*u-.17*u,z+u*w];
     rod(steel,[x,y,z],[x,y-h,z],.042,6);
     if(x)wire([-6.12,34.42,41.09],[x,y,z],.13,.033);
     let nx=x?62:40,ny=x?42:28;
     for(let i=0;i<nx;i++)for(let j=0;j<ny;j++){
       const u=(i+.5)/nx,v=(j+.5)/ny,dx=(u-.365)*w/h,dy=v-.5;
       const red=dx*dx+dy*dy<.054||cos(16*Math.atan2(dy,dx))>0;
       const a=p(i/nx,j/ny),b=p((i+1)/nx,j/ny),c=p((i+1)/nx,(j+1)/ny),d=p(i/nx,(j+1)/ny);
       const color=red?0xb22224:0xf4edda;
       quad(color,a,b,c,d,3);quad(color,d,c,b,a,3);
     }
   }
 }
  function bridgeFace(){
   for(let j=-2;j<=2;j++){
     for(let [y,z] of [[20.38,-2.63],[23.36,-2.46],[28.91,-.604],[31.9,-.49]]){
       const x=j*.66;
       rod(dark,[x,y,z+.22],[x,y,z-.079],.152,10);
       rod(glass,[x,y,z-.08],[x,y,z-.111],.103,10,.103,4);
     }
   }
   for(let s of sides){
     for(let j=0;j<5;j++){
       const z=.34+j*.89;
       const x=s*3.63;
       box(dark,x,20.24,z,.19,.49,.64);
       box(glass,x+s*.083,20.26,z,.082,.36,.51,null,4);
     }
     for(let [low,high,z,x] of [[24.3,29.79,-.66,1.77],[19.28,23.95,-2.67,1.68]]){
       for(let side of sides)rod(steel,[s*x+side*.252,low,z],[s*x+side*.252,high,z],.041,6);
       for(let y=low;y<high;y+=.344)rod(edge,[s*x-.252,y,z],[s*x+.252,y,z],.036,6);
     }
     rod(grey,[s*1.81,29.8,-.67],[s*2.46,32.97,-.86],.067);
     rod(grey,[s*1.69,24.06,-.67],[s*2.64,24.06,-.96],.062);
     box(dark,s*2.46,32.49,-.86,.19,.72,.32);
     rail([[s*3.54,24.27,-1.25],[s*2.75,24.27,-2.19],[s*1.8,24.27,-2.19]],.76);
     box(steel,s*1.44,30.21,-.81,.69,.43,.71);
     rod(grey,[s*1.44,30.24,-.81],[s*1.44,30.81,-1.31],.12,9,.19);
     box(grey,s*2.08,34.45,8.74,3.11,.23,4.22);
     rail([[s*3.59,34.56,6.89],[s*3.59,34.56,8.62],[s*3.59,34.56,10.78],[s*2.04,34.56,10.78],[s*.53,34.56,10.78]],.74);
     box(steel,s*2.69,24.06,8.36,1.74,.29,1.56);
     box(steel,s*2.53,15.93,35.91,2.93,.23,1.74);
     rod(dark,[s*3.97,15.92,35.89],[s*4.03,14.04,34.46],.084);
     for(let [z,y] of [[-51.1,6.8],[-28.91,9.84],[64.83,8.28]]){
       select(mounts.get(z));
       const f=z<0?1:-1;
       rod(dark,[s*3.68,y+3.5,z+f*(-4.3)],[s*3.68,y+3.99,z+f*1.29],.057);
       for(let j=0;j<4;j++){
         let d=-4.16+j*1.71;
         rod(steel,[s*3.68,y+3.23+(d+4.31)*.103,z+f*d],[s*3.68,y+3.51+(d+4.31)*.103,z+f*d],.035)
       }
       select();
     }
   }
   box(grey,0,27.01,-.92,1.31,.29,1.36);
   box(steel,0,27.38,-1.19,.79,.62,.87);
   box(glass,0,27.43,-1.66,.64,.37,.073,null,4);
   box(steel,0,21.78,-2.59,2.31,.76,.33);
   for(let i=-6;i<=6;i++)box(shadow,i*.15,21.77,-2.76,.088,.58,.062);
 }
 function finishDeck(){anchors();aviation();superstructure();bridgeFace();flags()}

 shell();battery(-51.1,6.81,true);battery(-28.91,9.85,true,false,true);battery(64.83,8.29,false,false,true);
 battery(-12.85,12.86,true,true);battery(48.19,11.54,false,true);
 tower();funnel();antiAircraft();finishDeck();
 // Bake diffuse skylight visibility using orthographic depth sweeps in a
 // Fibonacci hemisphere. Only occluders within 12 metres affect this layer.
 // This colour data survives interchange and does not depend on the viewer.
 function ambientCorners(batches){
   let count=0,length=0;
   for(const b of batches){count+=b.ps.length/3;length+=b.ix.length}
   const pos=new Float32Array(3*count),norm=new Float32Array(3*count),ix=new Uint32Array(length);
   let base=0,tri=0;
   for(const b of batches){
     pos.set(b.ps,base*3);norm.set(b.ns,base*3);
     for(const i of b.ix)ix[tri++]=base+i;
     base+=b.ps.length/3;
   }
   const w=2200,h=940,scale=8,depth=new Float32Array(w*h),px=new Float32Array(count),py=new Float32Array(count),pz=new Float32Array(count);
   const blocked=new Float32Array(count),weights=new Float32Array(count),samples=21;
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
     let b=batches[k],power=[.64,.35,.72,.51,.36][k%mats.length];
     for(let j=0;j<b.cs.length;j+=3,base++){
       let attenuation=1-power*blocked[base]/(1.22+weights[base]);
       b.cs[j]*=attenuation;b.cs[j+1]*=attenuation;b.cs[j+2]*=attenuation;
     }
   }
 }
 ambientCorners([...batches,...Array.from(moving.values()).flat()]);
 batches.forEach((b,i)=>b.finish(i));
 if(helm){
   ship.updateMatrixWorld(true);
   for(const [node,list] of moving)list.forEach((b,i)=>b.finish(i,node));
   // Preserve the original material/texture encounter order in pack.js.
   ship.children.sort((a,b)=>(a.isMesh?0:1)-(b.isMesh?0:1));
 }
 return ship;
}



