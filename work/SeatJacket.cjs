// Build a single welded, skinned jacket shell. Coordinates in millimetres.
const fs=require('node:fs'),{sin,cos,sqrt,max,min,exp,abs,floor,round,PI,hypot}=Math;
const base='Unity/Assets/StreamingAssets/';
const scale=5.4,N=154,M=106,L=118,B=N*M,field=new Float32Array(B*L),origin=[-415,143,-208];
const clamp=x=>min(1,max(x,0)),smooth=t=>clamp(t)**2*(3-2*clamp(t));
const bell=(x,c,w)=>exp(-((x-c)**2)/(w*w));
const lerp=(a,b,t)=>a+t*(b-a);
function coat(x,y,z){
 // Shape the chest, waist and shoulder yoke before joining both sleeves.
 let h=clamp((y-208)/434),t=smooth((h-.796)/.2);
 let rx=154+42*h+9*sin(h*PI)-114*t;
 let rz=102+40*sin(h*PI)-23*t;
 let depth=z+18*h,a=Math.atan2(x/rx,depth/rz);
 let fold=3.1*sin(40*h+2.8*sin(a*3)+.42*cos(4*a))*(1-h)**1.6+1.2*sin(10*a+h*7);
 fold+=2.1*sin(19*h-5*abs(a)+cos(2*a))*bell(h,.61,.26);
 let d=(sqrt((x/rx)**2+(depth/rz)**2)-1)*rz+fold;
 let top=y-640+4*cos(a),lo=207-y;
 return max(d,top,lo)
}
const coord=(j,k)=>origin[k]+scale*j;
const inside=(x,y,z)=>y*M;
for(let k=0,id=0;k<L;k++)for(let j=0;j<M;j++)for(let i=0;i<N;i++,id++)
 field[id]=coat(coord(i,0),coord(j,1),coord(k,2));
let sleeve=new Float32Array(field.length).fill(1000),arc=new Float32Array(field.length);
let region=new Int8Array(field.length);
// Closed, tapered slices along a smooth shoulder/elbow/wrist path. No
// joint caps. Linear blend weights come from the same field as the surface.
const way=[
 [114,546,-39,62],[150,543,-32,75],[176,529,-24,79],[192,503,-15,76],
 [206,468,-3,72],[218,424,16,70],[232,385,37,67],[241,348,55,62],
 [246,320,78,62]
];
const arms=[way.concat([[250,306,104,61],[256,302,137,61],[266,302,173,57],[275,302,214,51],[282,302,240,47],[285,302,263,42]]),
 way.concat([[235,313,103,62],[207,319,133,62],[168,329,166,59],[120,342,203,52],[94,347,225,48],[67,352,251,42]])];
for(let hand of [0,1]){
 const sign=hand?1:-1;
 const path=arms[hand];
 for(let n=0;n<path.length-1;n++){
  let [ax,ay,az,r]=path[n],[bx,by,bz,R]=path[n+1],dx=bx-ax,dy=by-ay,dz=bz-az;
  const lo=(v,k)=>max(0,floor((v-origin[k]-129)/scale));
  const hi=(v,k)=>min([N,M,L][k],Math.ceil((v-origin[k]+129)/scale));
  let x0=lo(min(ax*sign,bx*sign),0),x1=hi(max(ax*sign,bx*sign),0),y0=lo(min(ay,by),1),y1=hi(max(ay,by),1),z0=lo(min(az,bz),2),z1=hi(max(az,bz),2);
  for(let k=z0;k<z1;k++)for(let j=y0;j<y1;j++)for(let i=x0;i<x1;i++){
   let x=sign*coord(i,0)-ax,y=coord(j,1)-ay,z=coord(k,2)-az;
   let u=clamp((x*dx+y*dy+z*dz)/(dx*dx+dy*dy+dz*dz));
   let px=x-u*dx,py=y-u*dy,pz=z-u*dz;
   let d=sqrt(px*px+py*py+pz*pz)-lerp(r,R,u);
   let id=i+N*j+B*k;if(d>=sleeve[id])continue;
   sleeve[id]=d;arc[id]=(n+u)/14;region[id]=sign
  }
 }
}
const weight=new Float32Array(field.length);
for(let k=0,id=0;k<L;k++)for(let j=0;j<M;j++)for(let i=0;i<N;i++,id++){
 if(sleeve[id]>92)continue;
 let x=abs(coord(i,0)),y=coord(j,1),z=coord(k,2),t=arc[id];
 let angle=Math.atan2(z-20,x-224);
 let elbow=bell(t,.61,.101),cap=bell(t,.251,.16);
 let fold=(.93+2.16*elbow+1.42*cap)*(sin(.128*y+.092*z+.047*x+1.44*sin(angle*2))+.53*cos(y*.194-z*.064+x*.077));
 fold+=2.12*sin(.153*z+.03*x+2.49*cos(y*.059))*bell(t,.82,.122);
 let taper=1-smooth((t-.935)/.055);
 let d=sleeve[id]+fold*taper;
 if(t>.89){
  let [ax,ay,az]=arms[region[id]>0?1:0][14];
  let end=(region[id]>0?-(x-ax)*.738+(z-az)*.672:(x-ax)*.15+(z-az)*.988)-3;
  d=max(end,d-2.72*bell(end,-19,14)-.97*sin(end*1.45));
 }
 let blend=3+39*smooth((y-361)/126),fac=clamp(.5+.5*(field[id]-d)/blend);
 field[id]=lerp(field[id],d,fac)-blend*fac*(1-fac);weight[id]=fac;
}
// One vertex per intersected cell; each pair of adjacent quads shares its
// edge indices. The extraction is checked for boundaries and connectivity.
const points=[],indices=[],refs=new Int32Array(field.length).fill(-1),axis=[1,N,B],corners=[0,1,N,N+1,B,B+1,B+N,B+N+1];
// Resolve saddle faces before extracting the net. Keep the surface on
// the side nearest the interpolated zero and avoid folded four-edge seams.
for(let pass=0;pass<6;pass++){
 let fixes=0;
 for(let id=0;id<field.length-B-N-2;id++){
   if(abs(field[id])>13)continue;
   for(let k=0;k<3;k++){
     let a=axis[k],b=axis[(k+1)%3],s=field[id]<0;
     if((field[id+a]<0)===s||(field[id+b]<0)===s||(field[id+a+b]<0)!==s)continue;
     const closest=[id,id+a,id+b,id+a+b].sort((x,y)=>abs(field[x])-abs(field[y]))[0];
     field[closest]=field[closest]<0?.132:-.132;fixes++;
   }
 }
 if(!fixes)break;
}
for(let k=1;k<L-2;k++)for(let j=1;j<M-2;j++)for(let i=1;i<N-2;i++){
 let id=i+N*j+B*k,mask=0;
 for(let c=0;c<8;c++)if(field[id+corners[c]]<0)mask|=1<<c;
 if(mask===0||mask===255)continue;
 let v=[0,0,0],count=0,w=0,t=0;
 for(let c=0;c<8;c++){
   let at=id+corners[c];w+=weight[at];t+=arc[at];
   for(let a=0;a<3;a++){
    let d=axis[a];if((c>>a)&1||(field[at]<0)===(field[at+d]<0))continue;
    let f=field[at]/(field[at]-field[at+d]);
    count++;v[0]+=c&1;v[1]+=(c>>1)&1;v[2]+=(c>>2)&1;v[a]+=f;
   }
 }
 let x=coord(i+v[0]/count,0),y=coord(j+v[1]/count,1),z=coord(k+v[2]/count,2);
 refs[id]=points.length;
 points.push({p:[x,y,z],t:t/8,w:w/8,nei:new Set()});
 for(let a=0;a<3;a++){
   if((field[id]<0)===(field[id+axis[a]]<0))continue;
   let r=axis[(a+1)%3],s=axis[(a+2)%3];
   let x=refs[id],y=refs[id-r],z=refs[id-r-s],w=refs[id-s];
   if(min(x,y,z,w)<0)throw Error('Unclosed cell');
   indices.push(...(field[id]<0?[x,y,z,x,z,w]:[x,w,z,x,z,y]));
 }
}
let edges=new Map();
for(let i=0;i<indices.length;i+=3)for(let j=0;j<3;j++){
  let a=indices[i+j],b=indices[i+(j+1)%3],key=min(a,b)*points.length+max(a,b);
  points[a].nei.add(b);points[b].nei.add(a);edges.set(key,(edges.get(key)||0)+1);
}
let open=0,cross=0;for(let e of edges.values()){if(e===1)open++;if(e>2)cross++;}
if(cross)for(let [key,e]of edges)if(e>2)console.log('Cross',points[key%points.length].p.map(Math.round));
const reach=new Set([0]);for(let i of reach)for(let j of points[i].nei)reach.add(j);
const chi=points.length-edges.size+indices.length/3;
console.log('Topology:',points.length,'vertices',indices.length/3,'triangles',open,'open edges',cross,'nonmanifold',points.length-reach.size,'disconnected',chi,'Euler');
if(open||reach.size<points.length)throw Error('Unexpected boundary');
for(let rep=0;rep<6;rep++){
 let next=[];
 for(let {p,w,t,nei} of points){
  let n=[0,0,0],u=0,b=0;
  for(let j of nei){
   let q=points[j];
   for(let i=0;i<3;i++)n[i]+=q.p[i]/nei.size;
   b+=q.w/nei.size;u+=q.t/nei.size;
  }
  next.push({p:p.map((v,i)=>lerp(v,n[i],rep<3?.36:.11)),w:lerp(w,b,.71),t:lerp(t,u,.51),nei});
 }
 for(let i=0;i<next.length;i++)points[i]=next[i];
}
const bytes=Buffer.alloc(8+points.length*24+indices.length*4);
let at=0;const i32=a=>{bytes.writeUInt32LE(a,at);at+=4},f=a=>{bytes.writeFloatLE(a,at);at+=4};
i32(points.length);i32(indices.length);
for(let {p,w,t} of points){
 const [x,y,z]=p;
 // High-contrast stitching is painted into the same vertices. It cannot
 // detach when the arm changes pose. Slight darkening follows compression.
 let seam=bell(t,.25,.009)*w,binding=smooth((t-.93)/.04)*w;
 let b=.98-.18*seam-.34*binding+.06*sin(x*.022+z*.108)*sin(y*.096+z*.021);
 b-=.17*bell(y,423,44)*bell(abs(x),173,41)*bell(z,48,65);
 b-=.10*bell(y,612,42);
 f(x*.001);f(y*.001-.28);f(z*.001);f(b);f(w);f(t);
}
for(let i of indices)i32(i);
fs.writeFileSync(base+'TrainerSuit.bytes',bytes);
