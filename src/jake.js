// Aichi E13A1, Model 11. Local origin near wing centre, metres, forward -Z.
// The float tips project ahead of the spinner. Overall length 11.30 m.
import * as T from 'three';
export function jake(){
 const root=new T.Group();root.name='E13A1';root.userData.eye=[0,.82,-.08];root.userData.floatHeight=2.15;
 const pi=Math.PI,tau=pi*2,sides=[-1,1],sin=Math.sin,cos=Math.cos,abs=Math.abs;
 const mix=(a,b,t)=>a+(b-a)*t,V=(...a)=>new T.Vector3(...a),Y=V(0,1,0);
 const green=0x21473c,trim=0x355a48,pale=0xb3bdb2,dark=0x202a2e,metal=0x566261,silver=0x9caaa3,amber=0xe6a333,ink=0x10171b,red=0xb12721,white=0xe1dfc9,leather=0x66513a;
 let seed=301;const rng=()=>(seed=1664525*seed+1013904223>>>0)/4294967296;
 function canvas(w,h,fn,repeat=false){
   const c=document.createElement('canvas');c.width=w;c.height=h;
   fn(c.getContext('2d'),w,h);
   const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;
   if(repeat)t.wrapS=t.wrapT=T.RepeatWrapping;return t;
 }
 const paint=canvas(1024,1024,(g,w,h)=>{
   const r=(x,y,a,b,c)=>{g.fillStyle=c;g.fillRect(x,y,a,b)};
   r(0,0,w,h,'#f6f6f4');
   for(let j=0;j<h;j+=256)for(let i=0;i<w;i+=512){
     r(i,j,512,256,'rgba(45,40,36,'+rng()*.04+')');
     r(i,j,512,1.9,'#687370');r(i,j+1.9,512,1.05,'#fcffff');
     r(i,j,1.94,256,'#737b7a');r(i+1.94,j,1.12,256,'#ffffff');
     for(let q=6;q<512;q+=13.5){
       r(i+q,j+4.5,2.41,2.41,'#646862');r(i+q,j+6.91,2.41,1.21,'#ffffff');
       if(q<256)r(i+4.5,j+q,2.36,2.36,'#656a66');
     }
     for(let s of [1,2,3])for(let q=0;q<256;q+=12.75)r(i+128*s,j+q,1.7,1.7,'#8d9895');
   }
   for(let i=0;i<450;i++){let x=rng()*w,y=rng()*h;r(x,y,rng()*21+.8,.52+rng()*1.5,'#776e673d')}
   for(let i=0;i<86;i++){let x=rng()*w,y=rng()*h,radius=17+rng()*133;
     let grad=g.createRadialGradient(x,y,0,x,y,radius);
     grad.addColorStop(0,'rgba(61,52,35,'+rng()*.105+')');grad.addColorStop(1,'#50482400');
     r(x-radius,y-radius,radius*2,radius*2,grad)
   }
   const pixels=g.getImageData(0,0,w,h),d=pixels.data;
   for(let i=0;i<d.length;i+=4){let a=16*(rng()-.5);d[i]+=a;d[i+1]+=a;d[i+2]+=a}
   g.putImageData(pixels,0,0);
 },true);
 const enamel=new T.MeshStandardMaterial({name:'Aichi lacquer',vertexColors:true,metalness:.17,roughness:.55,map:paint,bumpMap:paint,bumpScale:.045});
 const mech=new T.MeshStandardMaterial({name:'Kinsei 43',vertexColors:true,metalness:.35,roughness:.53});
 const glass=new T.MeshPhysicalMaterial({name:'canopyGlass',vertexColors:true,roughness:.12,metalness:.08,opacity:.211,transparent:true,side:T.DoubleSide,depthWrite:false,clearcoat:.86});
 const suit=new T.MeshStandardMaterial({name:'Crew',vertexColors:true,metalness:.06,roughness:.74});
 const batches=new Map(),cache=new Map();
 function batch(name,mat=enamel,pivot=[0,0,0]){
   if(!batches.has(name))batches.set(name,{name,mat,pivot,p:[],n:[],uv:[],c:[],ix:[]});
   return batches.get(name)
 }
 const hull=batch('airframe'),hard=batch('engine',mech),crew=batch('pilot',suit),glaze=batch('canopy',glass);
 const colors=new Map();
 function emit(b,g,col,m=new T.Matrix4(),uvs=false){
   const a=g.attributes,off=b.p.length/3,normal=new T.Matrix3().getNormalMatrix(m);
   let c=colors.get(col);if(!c){c=new T.Color(col);colors.set(col,c)}
   const p=V(),n=V();
   for(let i=0;i<a.position.count;i++){
      p.fromBufferAttribute(a.position,i).applyMatrix4(m);n.fromBufferAttribute(a.normal,i).applyMatrix3(normal).normalize();
      b.p.push(p.x-b.pivot[0],p.y-b.pivot[1],p.z-b.pivot[2]);b.n.push(n.x,n.y,n.z);
      if(uvs)b.uv.push(a.uv.getX(i),a.uv.getY(i));
      else b.uv.push(p.z/3.41,(p.x*.73+p.y)/3.41);
      b.c.push(c.r,c.g,c.b)
   }
   if(g.index)for(let i of g.index.array)b.ix.push(off+i);else for(let i=0;i<a.position.count;i++)b.ix.push(off+i);
 }
 function finish(){
   for(const b of batches.values()){
     if(!b.ix.length)continue;
     const g=new T.BufferGeometry();g.setIndex(b.ix);
     for(let [key,data,n] of [['position',b.p,3],['normal',b.n,3],['color',b.c,3],['uv',b.uv,2]])g.setAttribute(key,new T.Float32BufferAttribute(data,n));
     const m=new T.Mesh(g,b.mat);m.name=b.name;m.position.set(...b.pivot);m.castShadow=!b.mat.transparent;m.receiveShadow=true;m.visible=b.name!=='propeller';root.add(m);
   }
 }
 function primitive(b,key,make,col,p,scale,r=null){
   if(!cache.has(key))cache.set(key,make());
   const q=r?.isQuaternion?r:new T.Quaternion().setFromEuler(new T.Euler(...(r||[0,0,0])));
   emit(b,cache.get(key),col,new T.Matrix4().compose(V(...p),q,V(...scale)));
 }
 function box(c,p,size,r=null,b=hard){primitive(b,'box',()=>new T.BoxGeometry(),c,p,size,r)}
 function oval(c,p,size,r=null,b=hard,n=14){primitive(b,'s'+n,()=>new T.SphereGeometry(1,n,n>>1),c,p,size,r)}
 function rod(c,a,d,r,n=7,r2=r,b=hard){
   const u=V(...a),v=V(...d).sub(u),l=v.length();if(l<1e-7)return;
   const q=new T.Quaternion().setFromUnitVectors(Y,v.normalize());u.addScaledVector(v,l/2);
   primitive(b,'c'+n+'_'+r2/r,()=>new T.CylinderGeometry(r2/r,1,1,n,1,n<6),c,u.toArray(),[r,l,r],q)
 }
 function line(c,points,r=.009,b=hard,n=5){for(let i=1;i<points.length;i++)rod(c,points[i-1],points[i],r,n,r,b)}
 function grid(b,col,rows,cols,point,flip=false,uv=null){
   const pos=[],ix=[],texture=[];
   for(let j=0;j<=rows;j++)for(let i=0;i<=cols;i++){
     let t=j/rows,u=i/cols;
     pos.push(...point(t,u,j,i));if(uv)texture.push(...uv(t,u,j,i));
     if(i<cols&&j<rows){let a=j*(cols+1)+i,c=a+cols+1;ix.push(a,c,a+1,a+1,c,c+1)}
   }
   if(flip)ix.reverse();
   const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));
   if(uv)g.setAttribute('uv',new T.Float32BufferAttribute(texture,2));
   g.setIndex(ix);g.computeVertexNormals();emit(b,g,col,undefined,!!uv);
 }
 function sample(st,z){
   let i=0;while(i<st.length-2&&z>st[i+1][0])i++;
   const a=st[i],b=st[i+1],t=(z-a[0])/(b[0]-a[0]);
   return a.map((v,k)=>mix(v,b[k],t));
 }
 // Fuselage sections, Z / radius / crown / keel.
 const body=[[-2.09,.57,.58,-.62],[-1.92,.609,.591,-.64],[-1.41,.643,.645,-.666],[-1.06,.642,.664,-.684],
 [-.86,.631,.605,-.69],[-.58,.621,.524,-.689],[-.18,.616,.5,-.682],[.31,.61,.499,-.681],[.86,.59,.49,-.668],[1.47,.565,.49,-.645],[2.04,.534,.49,-.625],
 [2.59,.504,.519,-.599],[2.78,.483,.59,-.57],[3.25,.436,.585,-.493],[4.06,.373,.573,-.341],[4.91,.293,.559,-.176],[5.62,.207,.55,-.028],[6.13,.147,.538,.102],[6.68,.089,.518,.26],[6.99,.057,.474,.351],[7.06,.009,.422,.407]];
 function bpoint(z,a,bias=0){
   const [,w,t,k]=sample(body,z);
   let y=(t+k)*.5+((t-k)*.5+bias)*cos(a);
   return [(w+bias)*sin(a),y,z]
 }
 function fuselage(){
   for(let s of sides){
     for(let [a,d,c] of [[0,2.13,green],[2.13,pi,pale]]){
       grid(hull,c,body.length-1,28,(t,u,j)=>bpoint(body[j][0],s*mix(a,d,u)),s<0,(t,u,j)=>[body[j][0]/3.12,mix(a,d,u)*.197]);
     }
     for(let z of [-1.86,-1.17,-.73,.07,1.11,1.94,2.79,3.62,4.51,5.55]){
       line(0x172d2b,Array.from({length:25},(_,i)=>bpoint(z,s*i*pi/24,.005)),.006);
     }
     for(let [r,c,bias] of [[.525,white,.008],[.478,red,.012]]){
       grid(hard,c,8,42,(t,u)=>bpoint(3.09+r*t*cos(u*tau),s*(1.37+r*t*sin(u*tau)/.502),bias),s<0);
     }
     for(let z of [-1.74,-1.53,-1.32])rod(metal,[s*.59,-.31,z],[s*.69,-.38,z+.25],.073,10,.057);
     for(let z of [-.71,.55,1.61,2.47]){
       box(ink,[s*(sample(body,z)[1]-.035),.086,z],[.087,.048,.21]);
       box(metal,[s*(sample(body,z)[1]+.008),.077,z],[.028,.018,.15])
     }
   }
   // Engine cowling, radial cylinder banks, shutter leaves and exhaust.
   const lip=[[-2.81,.485],[-2.904,.489],[-2.975,.514],[-2.999,.543],[-2.974,.574],[-2.911,.597],[-2.771,.617],[-2.25,.632],[-2.185,.628],[-2.16,.58],[-2.02,.56]];
   grid(hull,0x20292e,lip.length-1,52,(t,u,j)=>[lip[j][1]*sin(tau*u),lip[j][1]*cos(tau*u),lip[j][0]],false,(t,u,j)=>[lip[j][0]/2.22,u*1.91]);
   rod(ink,[0,0,-2.36],[0,0,-2.49],.603,36);
   grid(hard,0x13191b,1,42,(t,u)=>[.504*sin(u*tau),.504*cos(u*tau),-2.87+t*.52],true);
   rod(ink,[0,0,-3.504],[0,0,-3.513],.013,7);
   rod(metal,[0,0,-2.57],[0,0,-3.095],.246,24,.174);
   for(let j=0;j<14;j++){
     let a=j*tau/14,z=j%2===0?-2.684:-2.521;
     const at=r=>[r*sin(a),r*cos(a),z];
     rod(0x464d50,at(.216),at(.493),.083,9,.102);
     for(let k=0;k<5;k++)rod(0x242b2d,at(.273+.039*k),at(.285+.039*k),.105,9);
     rod(silver,[.156*sin(a),.156*cos(a),-2.864],[.46*sin(a+.12),.46*cos(a+.12),z-.093],.012,5)
   }
   for(let j=0;j<22;j++){
     let a=j*tau/22;
     box(j%2?0x1e2a2e:0x253037,[.614*sin(a),.614*cos(a),-2.067],[.166,.041,.254],[0,0,-a]);
   }
   box(0x34443f,[0,-.659,-1.614],[.51,.174,.67]);box(ink,[0,-.664,-1.964],[.422,.119,.043]);
   // Spinner and a separate stationary propeller. Blur is an actual alpha disc.
   const spinner=[[-3.51,.009],[-3.493,.083],[-3.45,.137],[-3.37,.184],[-3.21,.219],[-3.03,.227]];
   grid(hard,0x655446,spinner.length-1,32,(t,u,j)=>[spinner[j][1]*sin(u*tau),spinner[j][1]*cos(u*tau),spinner[j][0]]);
   rod(0x473e36,[0,0,-3.12],[0,0,-3.02],.231,24);
   const prop=batch('propeller',mech,[0,0,-3.09]);
   for(let j=0;j<3;j++){
     const a=tau*j/3;
     oval(0x523d32,[.829*sin(a),.829*cos(a),-3.09],[.115,.686,.036],[0,.29,-a,'ZYX'],prop,18);
     box(amber,[1.416*sin(a),1.416*cos(a),-3.09],[.126,.058,.048],[0,.29,-a,'ZYX'],prop);
   }
   const blurMap=canvas(512,512,(g,w,h)=>{
     const data=g.createImageData(w,h);for(let y=0;y<h;y++)for(let x=0;x<w;x++){
       const i=4*(y*w+x),xx=x-256,yy=y-256,r=Math.hypot(xx,yy)/256;
       let v=r>.914&&r<.96;
       data.data[i]=v?245:93;data.data[i+1]=v?197:73;data.data[i+2]=v?79:63;
       data.data[i+3]=r>1?0:Math.min(190,(.13/(.48+r)+.39*Math.pow(.5+.5*cos(Math.atan2(yy,xx)*3+r*.48),5))*226*(v?.81:1));
     }g.putImageData(data,0,0)
   });
   const blur=new T.Mesh(new T.CircleGeometry(1.51,72),new T.MeshBasicMaterial({name:'propDisk',map:blurMap,transparent:true,opacity:.56,depthWrite:false,side:T.DoubleSide}));
   blur.name='propBlur';blur.position.z=-3.09;root.add(blur);
 }

 // Half-span, local height, leading edge, trailing edge and thickness fraction.
 const wing=[[.18,-.391,-1.121,1.91,.158],[.74,-.383,-1.123,1.81,.155],[1.22,-.37,-1.126,1.729,.153],[1.77,-.362,-1.129,1.691,.149],[2.66,-.349,-1.132,1.62,.143],[3.81,-.331,-1.13,1.495,.132],[4.76,-.245,-1.13,1.376,.126],[5.69,-.154,-1.109,1.247,.115],[6.25,-.102,-1.065,1.107,.106],[6.57,-.071,-1.003,.972,.096],[6.85,-.046,-.929,.789,.09],[7.01,-.026,-.839,.629,.087],[7.14,-.012,-.735,.401,.082],[7.21,0,-.583,.176,.071],[7.25,.007,-.347,-.193,.06]];
 const tail=[[.03,.392,4.95,6.79,.102],[.59,.394,4.99,6.757,.096],[1.26,.397,5.155,6.706,.097],[1.79,.401,5.374,6.572,.092],[2.02,.404,5.502,6.433,.088],[2.17,.409,5.659,6.23,.082],[2.24,.412,5.799,6.086,.08],[2.26,.415,5.922,5.961,.073]];
 const fin=[[.312,0,4.643,6.811,.121],[.593,0,4.889,6.78,.119],[1.18,0,5.198,6.741,.113],[1.508,0,5.362,6.689,.101],[1.735,0,5.513,6.621,.094],[1.931,0,5.699,6.482,.09],[2.044,0,5.872,6.331,.088],[2.083,0,6.019,6.145,.06]];
 function foil(st,s,r,t,side,d=0){
   const [,ref,le,te,thick]=sample(st,r);
   const h=5*thick*(te-le)*(.2969*Math.sqrt(t)-.126*t-.3516*t*t+.2843*t**3-.1036*t**4);
   const z=mix(le,te,t);
   return st===fin?[side*(h+d),r,z]:[s*r,ref+(st===wing?.019*sin(pi*t):0)+side*(h+d),z]
 }
 function rInHinomaru(p){return (abs(p[0])-5.343)**2+(p[2]-.017)**2<.88**2} function wingParts(st,s){
   let rudder=st===fin,main=st===wing,ld=main?.079:.068;
   let hinge=(r)=>main?(r<=3.81?.783:.739):rudder?.59:.672;
   const turns=main?[0,5,11,14]:rudder?[0,7]:[0,6,7];
   for(let side of sides){
     const upper=rudder||side===1;
     let c=upper?green:pale;
     for(let seg=0;seg<turns.length-1;seg++){
       let i=turns[seg],j=turns[seg+1],a=st[i][0],b=st[j][0],hingePos=hinge(.5*(a+b));
       let prefix=rudder?'rudder':main?(seg===0?'flap':'aileron'):'elevator';
       const pivot=foil(st,s,(a+b)*.5,hingePos,1);if(rudder)pivot[0]=0;
       const part=j===st.length-1&&!rudder?hull:batch(prefix+(rudder?'':(s>0?'R':'L')),enamel,pivot);
       const fill=(batch,col,t0,t1,n)=>{
         const pt=(t,u,k)=>foil(st,s,st[i+k][0],mix(t0,t1,u*u*.55+.45*u),side);
         grid(batch,col,j-i,n,pt,rudder?side<0:s*side>0,(t,u,k)=>{let p=pt(t,u,k);return [(rudder?p[1]:p[0])/3.13,p[2]/3.13]});
       };
       fill(hull,main&&seg===0?amber:c,0,ld,7);
       fill(hull,c,ld,hingePos,13);
       fill(part,c,hingePos,1,9);
       let seam=[];
       for(let m=i;m<=j;m++)seam.push(foil(st,s,st[m][0],hingePos,side,.005));
       line(upper?0x10231f:metal,seam,.0072);
       if(main&&seg<2){
         const f=st[j][0];
         line(dark,Array.from({length:18},(_,k)=>foil(st,s,f,k/17,side,.006)),.0092);
       }
       if(part!==hull){
         grid(part,dark,j-i,1,(t,u,k)=>foil(st,s,st[i+k][0],hingePos,u>.5?1:-1),s<0);
         for(let q=1;q<=3;q++){
           const p=foil(st,s,mix(a,b,q*.25),hingePos,side,.008);
           if(!(main&&rInHinomaru(p)))box(upper?trim:silver,p,rudder?[.031,.078,.116]:[.075,.024,.101]);
         }
       }
     }
     if(main){
       // Hinomaru follows the skin on each side, including the dihedral.
       for(let [radius,col,bias] of [[.873,white,.008],[.818,red,.013]]){
         grid(hard,col,9,64,(t,u)=>{
           const r=5.343+radius*t*cos(u*tau),z=.017+radius*t*sin(u*tau);
           const [,ref,le,te]=sample(st,r);return foil(st,s,r,(z-le)/(te-le),side,bias)
         },side*s>0)
       }
       for(let r of [1.02,2.29,3.02,4.84,5.97,6.48]){
         const points=[];
         for(let j=0;j<16;j++){let f=.11+j*.04;points.push(foil(wing,s,r,f,side,.0035))}
         line(upper?0x16352c:0x849089,points,.0039);
       }
       for(let j of [.187,.553]){
         let p=foil(wing,s,3.29,j,side,.003);oval(upper?trim:silver,p,[.064,.016,.095]);
       }
       for(let r of [1.38,2.92,3.62])oval(upper?0x2d423c:0x959d94,foil(wing,s,r,.667,side,.005),[.074,.012,.11]);
     }
   }
   if(main){
     oval(s>0?0x3fb995:0xdc4231,[s*7.17,.001,-.46],[.065,.051,.13]);
     rod(metal,[s*6.07,-.116,-1.032],[s*6.07,-.116,-1.626],.022,7);
     // Wing walk and root trim.
     for(let j=0;j<12;j++){
       const p=foil(wing,s,.87,.125+j*.052,1,.013);
       box(dark,p,[.34,.018,.153],[.055,0,0]);
     }
   }
 }
 function floats(){
   // Upper line, spray chine and lower keel. The step breaks the wetted run.
   const st=[[-4.24,.037,-1.876,-2.015,-2.032],[-4.16,.171,-1.809,-2.005,-2.079],[-3.92,.251,-1.759,-1.994,-2.243],
    [-3.57,.341,-1.718,-1.976,-2.378],[-2.93,.438,-1.68,-1.945,-2.519],[-2.15,.503,-1.666,-1.93,-2.591],
    [-1.4,.547,-1.658,-1.914,-2.615],[-.46,.555,-1.65,-1.899,-2.626],[.216,.551,-1.635,-1.88,-2.626],
    [.234,.55,-1.635,-1.88,-2.444],[.88,.511,-1.622,-1.866,-2.364],[1.6,.427,-1.626,-1.864,-2.241],[2.54,.307,-1.639,-1.855,-2.143],
    [3.43,.163,-1.657,-1.859,-2.044],[3.632,.109,-1.695,-1.871,-2.022],[3.695,.011,-1.742,-1.873,-1.989]];
   for(let s of sides){
     let cx=1.688*s;
     for(let q of sides){
       const point=(j,u)=>{
         let [z,w,top,ch,keel]=st[j],a=u*pi/2;
         return [cx+q*w*sin(a),top+(ch-top)*(1-cos(a)),z]
       };
       grid(hull,green,st.length-1,12,(t,u,j)=>point(j,u),q<0,(t,u,j)=>[st[j][0]/3.18,u*.25]);
       const bottom=(j,u)=>{
         let [z,w,top,ch,keel]=st[j];
         const shelf=mix(ch,keel,.79);
         if(u<=.6)return [cx+q*w*(1+.036*u),mix(ch,shelf,u/.6),z];
         return [cx+q*w*1.0216*(1-(u-.6)*2.5),mix(shelf,keel,(u-.6)*2.5),z]
       };
       grid(hull,pale,st.length-1,10,(t,u,j)=>bottom(j,u),q<0,(t,u,j)=>[st[j][0]/3.18,u*.28]);
       line(trim,st.map((v,j)=>point(j,1)),.013);
       line(0x74817c,st.map((v,j)=>bottom(j,.6)),.013);
       for(let j of [2,5,7,10,13]){
         line(dark,Array.from({length:9},(_,i)=>point(j,i/8)),.009);
         line(metal,Array.from({length:6},(_,i)=>bottom(j,i/5)),.008);
       }
     }
     oval(green,[cx,-1.925,-4.187],[.056,.113,.035]);
     box(metal,[cx,-1.881,3.81],[.107,.178,.413]);
     oval(trim,[cx,-1.913,3.961],[.063,.143,.129]);
     rod(dark,[cx,-1.846,3.722],[cx,-2.13,3.772],.039);
     // Streamlined struts, smaller V braces and crossed steel tension wires.
     for(let [lower,upper,dx] of [[-1.425,-.65,.212],[.661,.572,.166]]){
       const a=V(cx,-1.69,lower),b=V(cx,-.352,upper),u=b.clone().sub(a),m=a.clone().lerp(b,.5);
       oval(trim,m.toArray(),[.081,u.length()*.641,dx],[Math.atan2(u.z,u.y),0,0],hull,16);
       oval(green,[cx,-1.636,lower],[.133,.087,.301],null,hull);
       oval(pale,[cx,-.522,upper],[.149,.098,.27],null,hull);
       rod(green,[s*1.37,-1.717,lower],[s*.449,-.53,upper],.059,8,.086);
       rod(metal,[s*1.36,-1.687,lower],[s*1.56,-1.63,lower],.064,8);
     }
     rod(dark,[cx,-1.651,-1.371],[cx,-.521,.557],.013,6);
     rod(dark,[cx,-1.651,.699],[cx,-.533,-.642],.013,6);
     for(let z of [-2.43,-1.69,-.46,.87])oval(metal,[cx,-1.663,z],[.077,.02,.116]);
     box(trim,[cx,-1.625,-.26],[.58,.038,.55]);
     for(let j=0;j<6;j++)box(metal,[cx,-1.599,-.51+j*.09],[.426,.019,.022]);
   }
 }


 function cockpit(){
   const stations=[[-.961,.231,.538,.652],[-.819,.287,.516,.764],[-.518,.34,.487,.987],[-.413,.355,.478,1.016],
    [.112,.354,.457,1.014],[.291,.357,.459,1.001],[.634,.36,.456,.989],[1.011,.359,.456,.984],[1.463,.352,.455,.978],
    [1.791,.347,.459,.966],[2.217,.334,.47,.952],[2.413,.317,.485,.938],[2.596,.277,.512,.838],[2.704,.204,.528,.699],[2.756,.101,.544,.584]];
   const cap=(z,t,d=0)=>{
     const [,w,a,b]=sample(stations,z);
     const u=t*pi/2;
     return [(w+d)*Math.sign(u)*Math.pow(abs(sin(u)),.784),a+(b-a+d)*Math.pow(Math.max(0,cos(u)),.79),z];
   };
   grid(glaze,0x97bcc4,stations.length-1,28,(t,u,j)=>cap(stations[j][0],u*2-1));
   // Rail shoes, tension rollers and hinge bolts.
   for(let s of sides){
     for(let z of [-.401,.013,.254,.77,1.439,1.73,2.188])oval(metal,cap(z,s*.882,.019),[.016,.021,.022],null,hard,8);
     box(metal,[s*.276,.544,-.103],[.046,.069,.17]);
     box(dark,[s*.289,.582,-.103],[.038,.028,.184]);
   }
   for(let k of [0,2,3,5,6,7,8,9,10,11,13,14])
     line(k===2||k===5?trim:green,Array.from({length:23},(_,j)=>cap(stations[k][0],j/11-1,.005)),k===2||k===5?.016:.012,hull,7);
   for(let s of sides){
     for(let a of [.44,.974])line(green,stations.map(v=>cap(v[0],s*a,.009)),a>.5?.024:.012,hull,6);
     line(trim,stations.slice(5,12).map(v=>cap(v[0],s*.75,.009)),.013,hull,6);
     line(metal,stations.map(v=>cap(v[0],s*.928,-.011)),.013,hard,6);
     box(dark,[.285*s,.47,.546],[.062,.099,2.34]);
     for(let j=0;j<7;j++)box(metal,[s*.242,.532,-.32+j*.061],[.071,.024,.047]);
   }
   // A recessed interior over the cut-down crown of the rear fuselage.
   box(0x1f332c,[0,.483,.934],[.58,.065,3.161]);
   box(ink,[0,.489,.823],[.54,.057,3.128]);
   for(let [z,face] of [[-.08,1],[.898,1],[1.998,-1]]){
     const b=z<0?crew:hard,y=z<0?.795:.789;
     box(0x344738,[0,.611,z+.148*face],[.426,.267,.086],[-.17*face,0,0],b);
     oval(leather,[0,.759,z+.159*face],[.172,.117,.087],null,b);
     oval(0x575e43,[0,.578,z],[.181,.217,.106],null,b);
     oval(0xc39871,[0,y,z],[.102,.121,.111],null,b);
     oval(0x594835,[0,y+.034,z+.029*face],[.118,.119,.126],null,b);
     for(let s of sides){
       oval(0x3a352b,[s*.108,y+.015,z],[.033,.068,.059],null,b);
       oval(0x232622,[s*.044,y+.024,z-.091*face],[.052,.034,.029],null,b);
       oval(0x3b5353,[s*.044,y+.024,z-.113*face],[.039,.024,.011],null,b);
       rod(canvasColor(),[s*.104,.692,z-.061*face],[s*.047,.522,z-.116*face],.019,6,.019,b);
       rod(0x586046,[s*.153,.643,z-.022*face],[s*.186,.531,z-.14*face],.055,7,.046,b);
     }
   }
   function canvasColor(){return 0xaea083}
   rod(0x2a3730,[0,.69,1.18],[0,.972,1.18],.027);
   rod(0x363f39,[0,.943,1.18],[0,1.528,1.19],.04,7,.02);
   line(ink,[[0,1.516,1.191],[0,1.65,3.43],[0,2.074,6.029]],.006,hard,5);
   rod(dark,[0,1.653,3.43],[0,.56,3.43],.005,5);
   // Compact analogue panel. The instrument faces are drawn procedurally.
   box(0x15231c,[0,.589,-.497],[.585,.247,.104]);
   box(metal,[0,.722,-.49],[.574,.027,.145]);
   box(dark,[0,.738,-.47],[.573,.023,.169]);
   const dials=[
     [126,112,78,'空速',0,200,40,0,360,'needleIAS'],
     [316,112,84,'高度',0,10,10,0,360,'needleAlt100'],
     [504,112,79,'方位',0,360,36,205,360,'needleCompass'],
     [692,112,72,'回転',0,36,36,-150,240,'needleRPM'],
     [876,112,79,'圧力',10,50,40,-120,240,'needleMAP'],
     [186,292,63,'燃料',0,100,20,-145,290,'needleFuel'],
     [381,291,66,'時計',0,12,60,0,360,'needleClockHour'],
     [597,291,67,'昇降',-5,5,30,-235,290,'needleVSI'],
     [801,291,67,'温度',0,300,30,-65,97.5,'needleCHT']
   ];
   const gauge=canvas(1024,400,(g,w,h)=>{
     g.fillStyle='#222b26';g.fillRect(0,0,w,h);
     for(let [x,y,r,name,lo,hi,count,initial,sweep] of dials){
       g.save();g.translate(x,y);
       for(let [clr,a] of [['#45504b',1.1],['#090f10',1],['#16211e',.9]]){
         g.fillStyle=clr;g.beginPath();g.arc(0,0,r*a,0,tau);g.fill();
       }
       const step=name==='温度'?15:count===60?5:count===36?6:count===10?1:count===40?8:5;
       for(let k=0;k<=count-(sweep===360?1:0);k++){
         const angle=(initial+sweep*k/count)*pi/180;
         g.save();g.rotate(angle);g.fillStyle='#dddabe';g.fillRect(-1,-r*.87,k%step?2:3.5,k%step?8:13);g.restore();
         if(k%step===0){
           g.font='bold 15px sans-serif';g.textAlign='center';g.fillStyle='#dedac2';
           let label=''+Math.round(mix(lo,hi,k/count));
           if(name==='時計'&&k===0)label='12';
           if(name==='方位'&&k===0)label='N';
           g.fillText(label,r*.612*sin(angle),-r*.612*cos(angle)+5);
         }
       }
       g.textAlign='center';g.font='bold 14px Microsoft YaHei';g.fillStyle='#ddd9bc';g.fillText(name,0,r*.33);
       g.fillStyle='#dbc693';g.beginPath();g.arc(0,0,5,0,tau);g.fill();g.restore();
     }
   });
   const m=new T.Mesh(new T.PlaneGeometry(.553,.217),new T.MeshBasicMaterial({map:gauge,name:'panelInstrument'}));
   m.name='cockpitPanel';m.position.set(0,.591,-.441);root.add(m);
   const luminous=new T.MeshBasicMaterial({name:'dialPhosphor',vertexColors:true});
   for(let [px,py,pr,name,lo,hi,count,start,range,key] of dials){
     const x=(px/1024-.5)*.553,y=.591+(.5-py/400)*.217,r=pr*.00054;
     for(let hand of key==='needleClockHour'?[key,'needleClockMinute']:key==='needleAlt100'?[key,'needleAlt1000']:[key]){
       const short=hand==='needleClockHour'||hand==='needleAlt1000',z=short?-.435:-.4385;
       const handle=batch(hand,luminous,[x,y,z]);
       box(short?0xe9a55c:0xe4e3c6,[x,y+r*(short?.259:.374),z],[short?.0036:.00192,r*(short?.55:.87),.0011],null,handle);
     }
   }

   for(let i of sides){
     box(0x16211f,[i*.259,.708,-.451],[.033,.045,.026]);
     rod(silver,[i*.259,.708,-.432],[i*.259,.708,-.421],.006,8);
     for(let k=0;k<4;k++){
       rod(ink,[i*.254,.534+k*.037,-.434],[i*.254,.534+k*.037,-.411],.008,8);
       rod(k===3?red:metal,[i*.254,.534+k*.037,-.412],[i*.254,.544+k*.037,-.396],.004,6);
     }
   }
   rod(dark,[0,.498,-.247],[0,.619,-.234],.012,8);
   oval(0x534633,[0,.617,-.234],[.019,.047,.019]);
   rod(dark,[-.233,.518,-.137],[-.231,.571,-.134],.009,7);
   oval(0xaf422c,[-.231,.575,-.132],[.017,.018,.019]);
 }
 fuselage();wingParts(wing,-1);wingParts(wing,1);wingParts(tail,-1);wingParts(tail,1);wingParts(fin,1);floats();cockpit();
 finish();return root;
}


