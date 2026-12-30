// Battleship Row, 7 December 1941. Dimensions in metres, bow towards -Z.
import * as T from 'three';
export function row(id) {
 const namesById={bb48:'West Virginia',bb46:'Maryland',bb43:'Tennessee',bb37:'Oklahoma'};
 if(!namesById[id])throw Error('Unknown battleship '+id);
 const ok=id==='bb37',tn=id==='bb43',md=id==='bb46',wv=id==='bb48';
 const L=ok?177.7:190.2,H=L/2,beam=ok?32.89:md?32.92:29.66,base=ok?14.5:14.83;
 const ship=new T.Group();ship.name='USS '+namesById[id]+' BB-'+id.slice(2);
 ship.userData={length:L,beam,draft:ok?8.87:9.44};
 const pi=Math.PI,tau=2*pi,sides=[-1,1],V=(x,y,z)=>new T.Vector3(x,y,z),axis=V(0,1,0);
 const cos=Math.cos,sin=Math.sin,abs=Math.abs,mix=(a,b,t)=>a+(b-a)*t;
 const grey=wv?0x465769:md?0x4a5964:tn?0x475b6d:0x4b565f,edge=0x78838a,steel=0x515b63;
 const dark=0x344150,light=0x9da8aa,shadow=0x242b35,black=0x151b24,glass=0x213d4c,canvas=0xafa18f,ochre=0x917d5c,rust=0x824332,brass=0xb9975b;
 let seed=20741;const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
 function texture(kind){
   const c=document.createElement('canvas'),g=c.getContext('2d'),w=c.width=kind===1?2048:512,h=c.height=kind===2?1024:512;
   const rect=(x,y,u,v,col)=>{g.fillStyle=col;g.fillRect(x,y,u,v)};
   rect(0,0,w,h,'#f1f3f0');
   if(kind===1){
     for(let j=0;j<512;j+=256){
       rect(0,j,w,144,wv?'#415365':md?'#4d5e6b':tn?'#475d70':'#485662');
       rect(0,j+144,w,112,'#242d35');
       rect(0,j+155,w,101,'#834435');
       for(let i=0;i<256;i+=14){
         rect(0,j+i,w,.83,'#11182049');
         for(let x=i%28?20:0;x<w;x+=54)rect(x,j+i,.87,14,'#2125253f');
       }
       for(let i=0;i<370;i++)rect(rand()*w,j+65+rand()*136,rand()*2,rand()*24+3,'#492d2142');
       g.fillStyle='#caccca';g.textAlign='center';g.font='bold 10px Bahnschrift,Arial';
       g.fillText(id.slice(2),w*(.5+(j?-1:1)*(H-12)/206),108+j);
     }
   }else if(kind===2){
     rect(0,0,w,h,'#a39477');
     for(let i=0;i<w;i+=5){
       for(let j=-rand()*194;j<h;j+=193){
         rect(i,j,5,193,rand()<.5?'#ffedcf31':'#50361f40');
         rect(i,j,.72,193,'#423024bd');rect(i,j,5,.87,'#41331fa1');
         for(let k=0;k<10;k++)rect(i+rand()*5,j+rand()*166,.58,rand()*38,'#321b1030');
       }
     }
   }else{
     for(let j=0;j<512;j+=104){
       rect(0,j,w,1.6,'#a6b0b2');
       for(let i=0;i<w;i+=19)rect(i,j+4,1.93,1.93,'#848789');
     }
   }
   let px=g.getImageData(0,0,w,h);
   for(let i=0;i<px.data.length;i+=4){
     let u=(rand()-.5)*24;for(let v=0;v<3;v++)px.data[i+v]+=u;
   }
   g.putImageData(px,0,0);
   let t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;
   t.wrapS=t.wrapT=kind===1?T.ClampToEdgeWrapping:T.RepeatWrapping;return t;
 }
 let side=1;
 const maps=[texture(0),texture(1),texture(2),null,null],names=['兵装与舾装','水线与外板','柚木甲板','火炮及桅杆','舰桥玻璃'];

 const mats=maps.map((m,i)=>new T.MeshStandardMaterial({
   name:names[i],vertexColors:true,map:m,metalness:[.18,.2,.06,.49,.12][i],roughness:[.62,.61,.82,.44,.19][i],bumpMap:m,bumpScale:[.075,.09,.052,0,0][i],side:i===1?T.DoubleSide:T.FrontSide
 }));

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
 // Save each joint as an unscaled rigid transform. The artist's world-space
 // UV projections and shared AO are baked before changing the vertex basis.
 const parts=new Map();
 let target=batches,gunIndex=0;
 function pivot(name,parent=ship,x=0,y=0,z=0,yaw=0,pitch=0){
   const o=new T.Group();o.name=name;o.position.set(x,y,z);o.rotation.set(pitch,yaw,0);
   parent.add(o);return o;
 }
 function select(o){
   if(!o){target=batches;return}
   if(!parts.has(o))parts.set(o,mats.map(()=>new Batch()));
   target=parts.get(o);
 }
 // Clear the projecting lip of the forward signal platform when looking down.
 pivot('NavyBridge',ship,0,21.35,ok?-22.68:-17.08);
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
     if(k===2)b.uvs.push(p.x/12,p.z/24);
     else if(k===1)b.uvs.push((103-side*p.z)/206,1-(144-p.y*8+(side<0?256:0))/512);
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

 // Body plan with the quarterdeck break, underwater skeg, bilge and
 // the broad anti-torpedo blisters on Maryland and Oklahoma.
 const cut=ok?13.8:20.56;
 const points=[[-1,0],[-.976,.087],[-.91,.209],[-.795,.412],[-.665,.621],[-.58,.728],[-.42,.889],[-.27,.969],[-.07,1],[.24,1],[.42,.967],[.64,.864],[.774,.699],[.897,.443],[.963,.257],[.989,.115],[1,0]];
 function width(z){
   let u=z/H,i=1;while(i<points.length-1&&u>points[i][0])i++;
   let a=points[i-1],b=points[i];
   return Math.max(.025,base*mix(a[1],b[1],(u-a[0])/(b[0]-a[0])));
 }
 const deck=z=>z>cut?4.98+(z-20)*.004:7.47+.48*Math.max(0,(-z-52)/43);
 function hull(){
   const stations=[];
   for(let i=0;i<=111;i++){let z=mix(-H,H,i/111);if(abs(z-cut)>.43)stations.push(z)}
   stations.push(cut,cut+.06);stations.sort((a,b)=>a-b);
   for(let s of sides){
     side=s;
     const rows=stations.map(z=>{
       const w=width(z),u=z/H,fr=Math.pow(Math.max(0,-u),9),aft=Math.pow(Math.max(0,u),9);
       const extra=(beam*.5-base)*Math.min(1,Math.max(0,(.763-abs(u))*7));
       const b=-(ship.userData.draft)*(1-.53*aft);
       const d=deck(z),wl=w*(1-.36*fr-.12*aft);
       const r=ok?-.12:6.43;
       return [[w,d,0],[w-.023,d-.31,.25],[w*.998,3.12,.65],[wl+extra,2.48,.87],[wl+extra,-1.4,1],
          [wl*.985+extra,b*.43,1],[wl*.925+extra*.81,b*.69,.89],[wl*.825+extra*.56,b*.86,.79],
          [wl*.66,b*.965,.53],[wl*.39,b*.996,.49],[0,b,.46]].map(([x,y,k])=>[s*x,y,z+k*(r*fr-4.45*aft)]);
     });
     let ps=[],ix=[];
     rows.forEach((row,i)=>row.forEach((p,j)=>{
       ps.push(...p);
       if(i&&j){let v=i*11+j,a=v-12,b=v-1,c=v,d=v-11;ix.push(...(s>0?[a,b,c,a,c,d]:[a,c,b,a,d,c]))}
     }));
     mesh(0xffffff,ps,ix,1);
     let pts=[];
     for(let i=0;i<stations.length;i++){
       let z=stations[i],h=deck(z),w=width(z);if(i%2===1&&w>1.1)pts.push([s*(w-.21),h+.015,z]);
       if(i){
         let prev=stations[i-1],e=deck(prev),a=[0,h,z],b=[s*w,h,z],c=[s*width(prev),e,prev],d=[0,e,prev];
         if(s>0)quad(0xffffff,a,b,c,d,2);else quad(0xffffff,a,d,c,b,2);
       }
       if(w>5.6&&i%2===0){
         let holes=z<cut?2:1;
         for(let j=0;j<holes;j++){
           let y=4.03+.53*j+(z<cut?1.41*j:0);
           let x=w+.018;
           oval(black,s*x,y,z,.084,.138,.138,6,3);
         }
       }
     }
     rail(pts,.89,.039);
     for(let z=-64;z<75;z+=8){
       let w=width(z)-1.43,h=deck(z);
       box(steel,w*s,h+.12,z,.77,.24,1.2);
       for(let dz of [-.37,.37])cyl(shadow,w*s,h+.4,z+dz,.21,.46,7);
     }
     for(let x of ok?[4.61]:[3.4,6.97]){
       let z=H-(x>6?22:12.4);
       rod(dark,[x*s,-6.83,z-17],[x*s,-7.04,z],.36,9);
       const n=ok?(s<0?1:2):s<0?(x>6?1:2):(x>6?4:3);
       select(pivot('NavyScrew'+n,ship,s*x,-7.04,z));
       rod(0x977548,[s*x,-7.04,z-.62],[s*x,-7.04,z+.72],.48,12,.27);
       for(let j=0;j<4;j++){
         let a=.51+pi*j*.5;
         oval(0x98794a,s*x+sin(a),-7.04+cos(a),z,.49,1.22,.2,10,3,[0,.32*s,-a,'ZXY']);
       }
       select();
     }
   }
   cyl(dark,0,-5.3,H-8.93,.41,3.1,10);
   select(pivot('NavyRudder',ship,0,-6.9,H-8.93));
   beveled(dark,0,H-7.97,.76,4.96,-9.08,-4.72,.29,.91);
   select();
 }
 function barrelProfile(p,col,profile,n=16){
   const start=V(...p(0)),dir=V(...p(1)).sub(start);
   const g=new T.LatheGeometry(profile.map(([q,r])=>new T.Vector2(r,q*dir.length())),n);
   put(g,col,start.x,start.y,start.z,1,1,1,new T.Quaternion().setFromUnitVectors(axis,dir.normalize()),3);
 }
 function gun(z,j,num,col){
   let y=deck(z),high=j===1||j===2,h=y+(high?3.85:.52),w=num===3?5.21:4.79;
   frame(0,h,z,j<2?0:pi,()=>{
     let rise=h-y;
     cyl(dark,0,-rise*.5,0,w+.39,rise+.18,26);
     cyl(steel,0,.07,0,w,.38,22);
     const caliber=ok||tn?356:406;
     const yaw=pivot('Navy_'+caliber+'_'+(j+1),ship,0,h,z,j<2?0:pi);
     const elevation=pivot('Elevation',yaw,0,1.85+3.3*.052,-3.3,0,Math.atan(.052));
     const recoil=pivot('Recoil',elevation);
     select(yaw);
     const r=[[-w+.93,-5.13],[w-.93,-5.13],[w,-2.42],[w,3.97],[w-1.78,6.59],[-w+1.78,6.59],[-w,3.97],[-w,-2.42]];
     const t=r.map(([x,d])=>[x*.915,d<0?d*.58:d*.958]);
     loft(grey,r.map(([x,d])=>[x,.15,d]),t.map(([x,d])=>[x,3.84,d]));
     plate(col,t,3.84,3.97,.993);
     box(shadow,0,1.78,-4.58,2*w-1.53,1.26,.45,[-.5,0,0]);
     for(let n=0;n<num;n++){
       const x=(n-(num-1)/2)*(num===3?1.8:2.64);
       let a=l=>[x,1.85+l*.052,-l],last=ok||tn?16.54:17.35;
       select(elevation);
       barrelProfile(a,canvas,[[3.07,.83],[3.85,.86],[4.31,.79],[4.49,.82],[4.66,.75],[4.76,.78],[4.95,.64],[5.12,.66],[5.26,.56],[5.38,.58],[5.55,.47]]);
       rod(ochre,a(5.39),a(5.56),.515,14,.477);
       select(recoil);
       const bore=caliber/2000;
       barrelProfile(a,shadow,[[4.98,.456],[5.66,.456],[5.73,.48],[5.82,.48],[5.88,.443],[7.54,.388]],20);
       barrelProfile(a,steel,[[7.51,.388],[7.6,.413],[7.82,.413],[7.85,.383],[11.53,.338],[last-.51,.285]],20);
       barrelProfile(a,shadow,[[last-.59,.285],[last-.52,.31],[last,.305],[last+.04,.286]],20);
       barrelProfile(a,steel,[[last+.04,.286],[last+.04,bore]],20);
       barrelProfile(a,black,[[last+.04,bore],[last-1,bore],[last-1,0]],20);
       pivot('Muzzle'+(n+1),recoil,x,0,-(last+.04-3.3)*Math.hypot(1,.052));
     }
     select(yaw);
     for(let s of sides){
       box(grey,w*s,2.68,2.41,1.13,1.11,1.99);
       box(glass,w*s,2.71,1.38,.74,.34,.09,null,4);
       cyl(steel,s*3.09,4.08,4.33,.34,.29,9);
       box(steel,s*(w-.56),1.63,4.78,.71,.62,1.82);
       // Access ladders, bolt strips and roof hatch lips.
       for(const v of [-.44,.36])rod(steel,[s*w,.39,v],[s*w*.915,3.81,v],.045,5,.045,0);
       for(let i=0;i<9;i++)rod(edge,[s*w*(1-.009*i),.43+.39*i,-.44],[s*w*(1-.009*i),.43+.39*i,.36],.047,5,.047,0);
       for(const d of [-2.49,2.33]){
         cyl(steel,s*2.82,4.015,d,.4,.09,10);
         cyl(col,s*2.82,4.094,d,.35,.08,10);
       }
       box(grey,s*1.83,1.58,6.55,1.31,2.28,.23,[-.072,0,0]);
       for(let x of [1.32,2.35])box(steel,s*x,1.73,6.68,.13,.22,.14);
     }
     box(dark,0,4.19,-.62,1.6,.44,1.28);
     if(j===2){
       // Keep the original fore-and-aft stow in the 1941 scene. The movable
       // installation can slew 90 degrees to clear the gun elevation arc.
       select(pivot('Catapult',yaw,0,4.02,0));
       catapult(0,4.02,3.76,20.84);
     }
     select();
   });
 }
 function catapult(x,y,z,l){
   const support=l>20?0:z-l*.38;
   cyl(steel,x,y+.13,support,1.25,.87,11);
   for(let s of sides)rod(grey,[x+s*2,y-.16,support+1.18],[x+.6*s,y+.42,support+.75],.142,6);
   for(let s of sides){
     let a=x+s*.72;
     for(let h of [0,.69])box(steel,a,y+.42+h,z-l*.5,.18,.14,l);
     for(let j=0;j<14;j++){
       let p=k=>[a,y+.42+(k%2)*.69,z-k*l/14];
       rod(edge,p(j),p(j+1),.092,5);
       if(s===1)rod(grey,p(j),[-.72,y+.42+(j%2)*.69,z-j*l/14],.081,5);
     }
   }
   box(grey,x,y+1.31,z-l*.53,2.39,.26,3.96);
 }
 function mast(z,fwd){
   const y=deck(z),h=ok?34.9:34.45,top=fwd?40.1:41.83;
   if(!ok){
     for(let j=0;j<18;j++){
       let a=tau*j/18;
       for(let s of sides)
         rod(edge,[4.12*cos(a),y,z+4.12*sin(a)],[2.02*cos(a+s*1.87),h,z+2.02*sin(a+s*1.87)],.083,5);
     }
     for(let j=0;j<11;j++){
       let t=j/11,r=Math.hypot(4.12*(1-t)+2.02*t*cos(1.87),2.02*t*sin(1.87));
       let pts=[];for(let k=0;k<=18;k++)pts.push([r*cos(k*tau/18),mix(y,h,t),z+r*sin(k*tau/18)]);
       curve(grey,pts,.065,4);
     }
   }else{
     rod(grey,[0,y,z+.8],[0,h,z+.8],.48,10,.38);
     for(let s of sides)rod(grey,[4.93*s,y,z+(fwd?6:-6)],[1.02*s,h,z-.54],.44,10,.31);
   }
   rod(steel,[0,y,z],[0,h,z],.34,7,.25);
   let dialH=ok?30.45:31.71;
   cyl(light,0,dialH,z,2.11,1.47,14,2.16);cyl(grey,0,dialH-.84,z,2.31,.28,14);
   for(let k=0;k<12;k++){
     let a=tau*k/12;
     box(dark,2.15*sin(a),dialH,z+2.15*cos(a),.47,.8,.083,[0,a,0]);
   }
   beveled(light,0,z,5.18,4.53,h-1.79,h+2.15,.72);
   for(let j=0;j<2;j++){
     let b=h-1.31+2.08*j;
     beveled(grey,0,z,5.46,4.69,b-.32,b-.18,.83);
     for(let s of sides)for(let k=-2;k<=2;k++){
       box(glass,s*2.61,b+.33,z+.62*k,.093,.52,.48,null,4);
       box(glass,k*.68,b+.33,z+2.28*s,.55,.52,.096,null,4);
     }
   }
   box(light,0,h+2.44,z,2.99,.87,2.12);
   rod(edge,[-3.23,h+2.64,z],[3.23,h+2.64,z],.16,8);
   let a=z+(fwd?-2.3:2.82);
   rod(edge,[0,h-1,a],[0,top,a],.127,7,.072);
   rod(edge,[-1.3,top,a],[1.3,top,a],.073);
   rod(steel,[-8.51,h-.19,z],[8.51,h-.19,z],.126);
   for(let s of sides){
      wire([0,h+1.78,z],[s*8.49,h,z],.07,.038);
      for(let k=0;k<4;k++)wire([s*(6+.68*k),h,z],[s*(ok?4:4.4),fwd?16.5:19.8,z],.35,.023,6);
   }
   if(!fwd||ok){
     cyl(grey,0,19.45,z,4.6,.39,18);hoop(0,19.68,z,4.44);
     for(let s of sides)lamp(s*3.56,19.7,z,1.57*s);
   }
   // West Virginia carried an early air search antenna in 1941.
   if(wv&&fwd){
     cyl(steel,0,37.87,z,.58,1.64,9);
     box(steel,0,38.66,z,2.56,.38,1.59);
     for(let s of [-1,0,1])rod(dark,[0,37.82,z],[s*2.92,39.68,z],.076,5);
     for(let k=-2;k<=2;k++)rod(shadow,[-3.18,39.57+k*.29,z],[3.18,39.57+k*.29,z],.056,5);
     for(let k=-7;k<=7;k++)rod(dark,[k*.43,38.86,z],[k*.43,40.28,z],.046,5);
   }
 }
 function lamp(x,y,z,dir){
   frame(x,y,z,dir,()=>{
     cyl(steel,0,.54,0,.36,1.06,8);
     rod(dark,[0,1.47,.55],[0,1.47,-.56],.6,10);
     rod(0xc0ba9f,[0,1.47,-.55],[0,1.47,-.6],.51,10,.51,4);
     for(let s of sides)box(steel,s*.59,1.19,0,.13,.75,.28);
   });
 }
 function funnel(z,w,h){
   cyl(grey,0,(h+9)*.5,z,w,h-9,18,w*.93);
   cyl(shadow,0,h-.42,z,w*.971,1.02,18);
   cyl(black,0,h+.11,z,w*.8,.06,18);
   for(let i=0;i<4;i++)cyl(edge,0,h-i*2.87,z,w*(.983+i*.012),.114,16);
   for(let s of sides){
     rod(steel,[w*s,9,z],[w*s,h,z],.126,6);rod(steel,[0,9,z+w*s],[0,h-.38,z+w*s],.15,6);
     wire([w*s,h-1,z],[4.4*s,10.6,z+4*s],.096,.039);
     for(let k=-1;k<=1;k++)rod(edge,[w*.73*s,h,z+k*.48],[0,h+.37,z+k*.48],.044,5);
   }
 }

 function crane(x,y,z,angle,s=1){
   frame(x,y,z,angle,()=>{
     cyl(grey,0,4.05*s,0,.86*s,8.1*s,10,.57*s);
     cyl(steel,0,7.2*s,0,1.12*s,.63*s,12);
     let p=(x,y,z)=>[x*s,y*s,z*s];
     for(let j of sides){
       rod(steel,p(.5*j,7,0),p(.2*j,13,13),.14);
       rod(grey,p(.45*j,8,0),p(.2*j,13.8,13),.117);
       for(let k=0;k<12;k++){
         let q=t=>p(j*(.5-.3*t/12),7+.48*t+(t%2),t*13/12);
         rod(edge,q(k),q(k+1),.063,4);
       }
     }
     rod(grey,p(0,7,0),p(0,15,0),.19);
     wire(p(0,14.9,0),p(0,13,13),.24,.045);
     rod(shadow,p(0,13,13),p(0,11,13),.072);
     box(shadow,0,10.8*s,13*s,.31,.57,.31);
   });
 }
 function five(x,y,z,angle,open){
   frame(x,y,z,angle,()=>{
     cyl(grey,0,.31,0,open?1.21:1.55,.63,12);
     const yaw=pivot('Navy_127_'+(++gunIndex),ship,x,y,z,angle);
     const slope=open?.33:.022;
     const elevation=pivot('Elevation',yaw,0,1.44,0,0,Math.atan(slope));
     const recoil=pivot('Recoil',elevation);
     select(yaw);
     if(!open){
       beveled(grey,0,0,3.15,2.53,.31,2.95,.45,.94);
       box(shadow,0,1.7,-1.23,.91,1.47,.28);
       for(const s of sides){
         box(steel,.49*s,1.63,-1.37,.09,1.68,.13);
         box(dark,.86*s,2.36,-1.205,.42,.21,.14);
       }
     }else{
       cyl(steel,0,.92,0,.36,.93,8);
       box(grey,0,1.24,.19,1.03,.53,1.28);
       for(let s of sides){
         box(grey,s*.76,1.16,.43,.27,.72,.68);
         rod(shadow,[s*.44,1.44,0],[s*.81,1.44,0],.21,8,.21,0);
         box(ochre,s*.74,1.12,.89,.5,.14,.42);
       }
     }
     const p=t=>[0,1.44+slope*t,-t],l=open?3.36:6.44;
     select(recoil);
     if(open)box(steel,0,1.44-.44*slope,.44,.69,.54,1.16,[Math.atan(slope),0,0],3);
     barrelProfile(p,dark,[[-.15,.24],[1.31,.209],[1.52,.212],[1.58,.18],[1.81,.176]],10);
     barrelProfile(p,steel,[[1.8,.176],[l-.21,.115],[l-.16,.131],[l+.067,.131],[l+.067,.0635]],10);
     barrelProfile(p,black,[[l+.067,.0635],[l-.42,.0635],[l-.42,0]],10);
     pivot('Muzzle1',recoil,0,0,-(l+.067)*Math.hypot(1,slope));
     select();
   });
 }
 function boat(x,y,z,len){
   frame(x,y,z,0,()=>{
     let top=[[-.12,-len*.5],[-1.08,-len*.28],[-1.28,len*.183],[-.98,len*.47],[.98,len*.47],[1.28,len*.183],[1.08,-len*.28],[.12,-len*.5]];
     plate(steel,top.map(([a,b])=>[a*.625,b*.625]),0,1.2,1.6);
     plate(ochre,top.map(([a,b])=>[a*.9,b*.94]),1.2,1.29);
     if(len>10){
       beveled(canvas,0,-.96,1.87,4.59,1.3,2.15,.31);
       box(glass,0,2.39,-.96,1.77,.47,4.24,null,4);box(canvas,0,2.64,-.96,1.92,.125,4.38);
     }else for(let z=-2;z<=2;z++)box(woodColour,0,1.33,z,1.9,.14,.41);
     for(let i of sides)box(dark,0,-.08,i*len*.229,2.07,.42,.31);
   });
 }
 const woodColour=0xb89564;
 function steps(a,b){
   for(let s of sides){
     const w=(p,h)=>[p[0]+s*.49,p[1]+h,p[2]];
     rod(edge,w(a,0),w(b,0),.099,6);rod(edge,w(a,.88),w(b,.88),.047,5);
     for(let p of [a,b])rod(edge,w(p,0),w(p,.88),.053,5);
   }
   for(let j=0;j<10;j++){
     let t=j/10;
     box(steel,mix(a[0],b[0],t),mix(a[1],b[1],t),mix(a[2],b[2],t),1,.067,.27);
   }
 }
 function island(){
   const z=ok?-16.1:-9.6,rear=ok?20.1:27.18;
   const deckEnd=ok?13:19.2;
   beveled(grey,0,-.96,21.12,deckEnd*2+3,7.43,10.26,3.07);
   const outline=[[-5.2,-22.7],[5.2,-22.7],[9,-19.7],[12,-15],[12.53,deckEnd-4],[10.4,deckEnd],[-10.4,deckEnd],[-12.53,deckEnd-4],[-12,-15],[-9,-19.7]];
   plate(grey,outline,10.27,10.67);
   for(let s of sides){
     for(let i=0;i<6;i++){
       const a=ok?[-14.37,-8.85,-3.63,1.42,6.44,11.37]:[-17.66,-11.68,-5.72,.54,6.92,13.5];
       five(s*(i===0?10.1:11.62),7.48,a[i],-s*(1.25+i*.115),false);
     }
     for(let j=0;j<4;j++){
       let d=ok?[-17.68,-10.25,-3.13,5.35]:[-15.12,-7.68,-.52,7.02];
       let x=s*(j===0?10.36:11.66),a=d[j];
       cyl(grey,x,10.63,a,2.3,.37,15);five(x,10.84,a,-s*1.58,true);
       cyl(steel,x*.84,11.32,a+1.83,.5,1.25,7);
     }
     let k=ok?7.87:10.83;
     for(let x of [4.65,7.34,10.46]){
       for(let j of sides){
          let z0=k+(x===10.46?2.57:0)+j*2.32;
          box(steel,s*x,10.81,z0,2.7,.34,.41);
          for(let r of sides)rod(dark,[s*x+r*1.11,10.68,z0],[s*x+r*1.43,12.05,z0],.069,6);
       }
     }
     boat(s*4.65,10.82,k,12.58);
     boat(s*7.34,10.82,k,9.32);
     boat(s*10.46,10.82,k+2.57,8.97);
     crane(s*7.32,10.7,ok?.64:2.49,-s*.072,.956);
     if(!ok)crane(s*5.43,4.93,rear,-s*.18,.847);
   }
   for(let i of [0,1,2]){
     let h=10.67+i*3.22,w=[12.67,9.45,7.94][i],d=[10.56,9.32,8.54][i];
     let a=z-(ok?1.27:2.18);
     beveled(grey,0,a,w,d,h,h+3.18,1.62);
     beveled(i===2?edge:grey,0,a,w+4.11,d+1.85,h+2.98,h+3.31,1.16);
     for(let s of sides){
        for(let j=-2;j<=2;j++)box(glass,s*(w*.5+.037),h+2.18,a+j*1.22,.14,.71,.86,null,4);
        box(grey,s*(w*.5+1.58),h+3.59,a-1.27,.31,.65,4.54);
        rail([[s*(w*.5+1.83),h+3.28,a+3],[s*(w*.5+1.83),h+3.28,a],[s*(w*.5+1.83),h+3.28,a-3]],.78);
     }
     for(let j=-3;j<=3;j++)box(glass,j*.77,h+2.19,a-d/2-.055,.63,.72,.113,null,4);
   }
   cyl(steel,0,19.92,z-2.88,2.58,3.07,16);
   cyl(glass,0,21.35,z-2.88,2.53,.5,16,2.53,4);
   cyl(steel,0,21.81,z-2.88,2.64,.47,16);
   for(let s of sides){
      lamp(s*5.1,20.47,z-3.65,-s*.76);
      cyl(steel,s*6.73,15.31,z-1,1.36,2.82,11);
      box(grey,s*6.74,16.71,z-1,4.65,.61,1.27);
   }
   mast(z,true);mast(rear,false);
   beveled(grey,0,rear,6.1,5.1,5.02,9.2,1.06);
   for(let s of sides){
     steps([s*7.08,4.99,deckEnd+3.99],[s*7.08,7.5,deckEnd+.29]);
     steps([s*8.9,10.7,z+3.13],[s*8.9,13.87,z-.59]);
     for(let j=-4;j<=4;j++){
       let a=z+1.06*j;
       box(steel,s*6.13,11.67,a,.34,1.43,.59);
       box(shadow,s*6.36,11.89,a,.15,.37,.37);
     }
     for(let j=0;j<4;j++){
       let a=rear-1.46+j*.94;
       oval(black,s*3.07,7.78,a,.11,.182,.182,7);
     }
   }
   if(ok)funnel(-4.03,3.36,23.51);
   else{funnel(2.53,1.87,21.58);funnel(17.4,1.87,21.58)}
   for(let s of sides)for(let k of [1.41,3.76]){
      wire([s*k,34.26,z],[s*k,34.26,rear],1.3,.038,14);
      wire([s*k,34.26,z],[0,10.83,-H+.5],2.5,.026,19);
      wire([s*k,34.26,rear],[0,9.81,H-2],1.47,.027,14);
   }
 }
 function fit(){
   const front=ok?-46.3:-44.1;
   for(let s of sides){
     let bx=s*3.95;
     for(let j=0;j<2;j++){
        let a=-H+18.26+j*3.19;
        cyl(shadow,bx,deck(a)+.21,a,.82,.47,14);
        cyl(grey,bx,deck(a)+.69,a,.57,.68,12);
        cyl(steel,bx,deck(a)+1.14,a,.77,.16,11);
     }
     let p=t=>[s*mix(2.7,4.19,t),deck(-H+6+t*14.3)+.27,-H+6+t*14.3];
     for(let j=0;j<48;j++)rod(j%2?tarColour:dark,p(j/48),p((j+1)/48),j%2?.14:.095,6);
     for(let z of [front-11,front-2,front+6,front+14,21,29,37,45,52,60,68]){
       let x=(width(z)-2.76)*s;box(steel,x,deck(z)+.22,z,1.39,.44,2.47);box(grey,x,deck(z)+.52,z,1.54,.22,2.56);
       for(let j=-1;j<=1;j++)box(edge,x,deck(z)+.65,z+j*.75,1.31,.036,.046);
     }
     for(let j=-1;j<=1;j++){
       let z=-H+28.2+j*.55;box(steel,0,deck(z)+.13,z,4,.26,.44)
     }
     for(let z of [-26.52,23.94,58.86]){
       let x=s*(width(z)-2.12);
       cyl(grey,x,deck(z)+.32,z,1.83,.67,13);
       cyl(dark,x,deck(z)+1.17,z,.31,1.43,9);
       box(grey,x,deck(z)+1.94,z,.64,.56,1.17);
       for(let v of [-.22,.22])rod(shadow,[x,deck(z)+1.92,z+v],[x+s*2.39,deck(z)+2.84,z+v],.071,5);
     }
   }
   crane(0,5.37,H-2.83,pi,.573);
   catapult(0,5.28,H-2.41,19.08);
   rod(edge,[0,7.84,-H+.65],[0,14.97,-H+.65],.084,6);
   rod(edge,[0,5.12,H-1.52],[0,14.02,H-.33],.092,6);
   // Forty-eight-star ensign, fixed for the static diorama.
   for(let j=0;j<6;j++)for(let k=0;k<8;k++){
     let a=(k+.5)*.36;
     oval(0xe2dfce,a*.435,13.655-j*.183-.3*a/7,H-.38-.23*a+.26*sin(a*1.34),.04,.037,.089,5,3);
   }
   for(let j=0;j<13;j++)for(let k=0;k<7;k++){
      let a=(u,v)=>[u*.435,13.73-v*.159-.3*u/7,H-.38-.23*u+.27*sin(u*1.34)];
      let col=j<7&&k<3?0x20324c:j%2?0xe8e0ca:0x99433f;
      quad(col,a(k,j),a(k+1,j),a(k+1,j+1),a(k,j+1),3);
      quad(col,a(k,j+1),a(k+1,j+1),a(k+1,j),a(k,j),3);
   }
 }
 const tarColour=0x1f2830;
 hull();
 const axes=ok?[-46.3,-32.5,32.4,48.24]:[-44.03,-30.71,39.1,53.42];
 for(let j=0;j<4;j++)gun(axes[j],j,tn||ok&&(j===0||j===3)?3:2,
    [ok?0x95342d:tn?0xd9d9d4:0x1d2327,ok?0x95342d:tn?0xd9d9d4:0x1d2327,steel,md||ok?0x305c89:0x95332e][j]);
 island();fit();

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
   const w=2010,h=990,scale=9.25,depth=new Float32Array(w*h),px=new Float32Array(count),py=new Float32Array(count),pz=new Float32Array(count);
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
     let b=batches[k],power=[.59,.24,.48,.56,.2][k%mats.length];
     for(let j=0;j<b.cs.length;j+=3,base++){
       let attenuation=1-power*blocked[base]/(1.22+weights[base]);
       b.cs[j]*=attenuation;b.cs[j+1]*=attenuation;b.cs[j+2]*=attenuation;
     }
   }
 }
 ambientCorners([...batches,...Array.from(parts.values()).flat()]);
 batches.forEach((b,i)=>b.finish(i));
 ship.updateMatrixWorld(true);
 for(const [node,list] of parts)list.forEach((b,i)=>b.finish(i,node));
 ship.children.sort((a,b)=>(a.isMesh?0:1)-(b.isMesh?0:1));
 return ship;
}




