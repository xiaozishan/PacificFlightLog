import * as THREE from 'three'
import {NavalRig} from './airNavalRig.js'
const sin=Math.sin,cos=Math.cos,TAU=Math.PI*2,V=THREE.Vector3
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

// Independence-class light carriers, normalized from ONI 222-US, issue 1 September 1945, p.41.
const hullNo={belleauwood:24,langley:27,cabot:28,bataan:29,sanjacinto:30}
const deckFront=-77.3,deckEnd=88.5,deckH=14
const seaBlue=0x384e63,grey=0x788897,lightgrey=0x95a1aa,shadow=0x2b3946,rail=0x677785
function material(name,metalness,roughness,map){
 let m=new THREE.MeshStandardMaterial({side:THREE.DoubleSide,vertexColors:true,metalness,roughness,map:map||null})
 m.name=name;return m
}
function texture(w,h,draw){
 let c=document.createElement('canvas');c.width=w;c.height=h
 let g=c.getContext('2d');draw(g,w,h)
 let t=new THREE.CanvasTexture(c);t.anisotropy=8;t.colorSpace=THREE.SRGBColorSpace
 return t
}
function deckpaint(no){
 return texture(1024,4096,(g,w,h)=>{
  let seed=no,random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)
  let zscale=h/(deckEnd-deckFront), xscale=w/30
  function rect(x,y,ww,hh,col){g.fillStyle=col;g.fillRect(x,y,ww,hh)}
  rect(0,0,w,h,'#4d6273')
  for(let y=0;y<h;y+=4.64){
   rect(0,y,w,.94,'#1c2b39c9')
   for(let x=-random()*172;x<w;x+=189){
    let l=Math.floor(random()*40)
    rect(x,y+1,189,3,'rgba('+(60+l)+','+(73+l)+','+(84+l)+',0.48)')
    rect(x,y+1,1,3,'#1a233355')
   }
  }
  for(let y=80;y<h;y+=58.15){
   rect(0,y,w,2.8,'#273440');rect(0,y+2,w,.6,'#8b9391')
   for(let x=17;x<w;x+=22){
    rect(x,y-1,5,5,'#2c3639');rect(x+1,y,3,2,'#131a21')
   }
  }
  for(let i=0;i<11500;i++)rect(random()*w,random()*h,random()*34,1,'#bac2b927')
  function block(x,z,ww,hh,col){rect(512+(x-ww/2)*xscale,(z-deckFront-hh/2)*zscale,ww*xscale,hh*zscale,col)}
  for(let z of [-43.5,40]){
   block(0,z,13.43,13.44,'#152530');block(0,z,13.24,13.27,'#a2aca4')
   block(0,z,13.14,13.15,'#394956')
   for(let d=-6.46;d<6.52;d+=.184)block(0,z+d,13,.156,'#4b606c')
   for(let d of [-6.41,6.41])block(0,z+d,12.93,.069,'#e0d4a7')
  }
  for(let i=0;i<6600;i++){
   let x=512+(random()-.5)*405,y=294+random()*3590
   rect(x,y,random()*6,random()*92,'#11161d12')
  }
  for(let z=-61;z<76;z+=6)block(0,z,.169,2.8,'#e3e5daa0')
  for(let x of [-8.6,8.6])block(x,4,.149,154,'#c4ccc192')
  for(let x of [-3.44,3.44]){
   block(x,-49,.278,54,'#1d262c');block(x,-49,.137,54,'#808885')
   block(x,-49,.058,54,'#121c21')
  }
  for(let e of [-1,1]){
   g.save();g.translate(512,(-deckFront+(e===-1?-70.2:81.24))*zscale)
   g.scale(xscale,zscale);if(e===-1)g.rotate(Math.PI)
   g.font='bold 13.1px Arial';g.fillStyle='#d6daccd1';g.textAlign='center';g.textBaseline='middle'
   g.fillText(String(no),0,.29);g.restore()
  }
  for(let i=0;i<3250;i++)rect(random()*w,random()*h,random()*12,random()*8,'#35445337')
 })
}
function skinpaint(no){
 return texture(2048,256,(g,w,h)=>{
  let seed=no,rand=()=>((seed=Math.imul(16807,seed)>>>0)/4294967296)
  g.fillStyle='#ffffff';g.fillRect(0,0,w,h)
  for(let y=0;y<h;y+=13){
   for(let x=-(y%2)*43;x<w;x+=79){
    let c=226+rand()*23|0
    g.fillStyle='rgb('+c+','+c+','+c+')';g.fillRect(x,y,79,13)
    g.fillStyle='#5f6d762e';g.fillRect(x,y,79,.87);g.fillRect(x,y,.8,13)
   }
  }
  for(let i=0;i<2900;i++){
   let x=rand()*w,y=rand()*h,len=rand()*59
   let a=g.createLinearGradient(0,y,0,y+len);a.addColorStop(0,i%4?'#18233623':'#8234123a');a.addColorStop(1,'#59341d00')
   g.fillStyle=a;g.fillRect(x,y,rand()*4,len)
  }
 })
}
function shipHull(root,no){
 const top=new Batch(),body=new Batch(),deck=new Batch()
 // bow to stern, half-width at designed waterline and forecastle
 const strakes=[[-94.335,.06,.11,8.47],[-93.14,.35,.832,8.33],[-90.6,1.262,1.694,8.18],[-86.6,2.398,2.884,8],[-79.9,3.922,4.492,7.556],[-70.7,5.97,6.625,6.975],[-63.11,7.692,8.07,6.612],[-56,8.902,9.297,6.38],[-46.5,10.074,10.156,6.071],[-34,10.702,10.33,6.017],[-17.2,10.821,10.337,6.01],[11.1,10.821,10.338,6.04],[34,10.71,10.314,6.169],[45,10.225,10.017,6.309],[57,9.211,9.664,6.553],[68,8.157,8.972,6.779],[77,6.545,8.174,7.038],[84.6,4.769,7.161,7.312],[89.6,2.474,6.398,7.429],[91.61,.6,5.735,7.481],[92.718,.08,4.907,7.521]]
 const layers=[[1,1,0,0],[.96,1,0,0],[.11,1,0,0],[.028,1,0,0],[0,1,0,0],[-.125,1,.003,0],[-.243,.984,.011,0],[-.698,.919,.062,0],[-.883,.787,.109,0],[-.962,.586,.14,0],[-1,.372,.185,0],[-1,0,.192,0]]
 for(let e of [-1,1]){
  body.grid(strakes.length-1,layers.length-1,(i,j)=>{
   let [z,w,x,h]=strakes[i],[t,f,q]=layers[j]
   let p=[e*(t>0?w*(1-t)+x*t:w*f),t>0?t*h:t*7.316,z*(1-q)]
   let c=j===0?0x788793:j===1?0x42596f:j===2?0x374f66:j<6?0x191f22:0x813b33
   body.v(p,[2048+21.68*z,2254-213*p[1]],c)
  },e<0)
 }
 for(let i=1;i<strakes.length;i++){
  let [z,,x,h]=strakes[i],[a,,w,y]=strakes[i-1]
  top.face([[-w,y,a],[-x,h,z],[x,h,z],[w,y,a]],0x505e66)
 }
 for(let [z,w,h] of [[92.718,4.91,7.52],[-94.335,.108,8.47]])top.face([[-w,h,z],[w,h,z],[.08,0,z],[-.08,0,z]],seaBlue)
 let strips=[[-77.3,-8.92,8.92],[-44.5,-10.91,10.91],[-40.1,-10.97,11.04],[-38.7,-12.975,11.132],[-24.6,-12.975,11.132],[-21.74,-11.132,11.132],[-19.9,-11.132,14.3],[11.35,-11.132,14.3],[12.55,-11.132,11.132],[88.5,-11.132,11.132]]
 deck.grid(strips.length-1,1,(i,j)=>{
  let [z,left,right]=strips[i],x=j?right:left
  deck.v([x,deckH,z],[2048+x*4096/30,4096*(z-deckFront)/(deckEnd-deckFront)])
 })
 for(let i=1;i<strips.length;i++){
  let a=strips[i-1],r=strips[i]
  for(let k of [1,2])top.face([[a[k],14,a[0]],[r[k],14,r[0]],[r[k],13.48,r[0]],[a[k],13.48,a[0]]],0x5c7083)
  top.face([[a[1],13.48,a[0]],[r[1],13.48,r[0]],[r[2],13.48,r[0]],[a[2],13.48,a[0]]],shadow)
 }
 for(let row of [strips[0],strips[strips.length-1]])top.box(0,13.744,row[0],row[2]*2,.51,.11,grey)
 for(let z=24.4;z<79;z+=4.73){
  top.rod([-10.34,14.06,z],[10.34,14.06,z],.044,0x1b232a,5)
  for(let side of [-1,1])top.box(side*10.44,14.061,z,.35,.13,.27,black)
 }
 body.build(root,'plating',material('CVL_Hull',.32,.571,skinpaint(no)))
 top.build(root,'deckGirders',material('CVL_Structural',.45,.55))
 deck.build(root,'flightDeck',material('CVL_Wood',.051,.83,deckpaint(no)))
}
function fitting(b,d,no,rig){
 for(let e of [-1,1]){
  for(let s of [0,1]){
   let x=e*(2.375+s*2.35),z=82.91-s*6.56,h=-5.024+s*.236
   b.rod([x*.869,h,61],[x,h,z],.219,shadow,7)
   b.rod([x,h,z-1.989],[x,h+2.268,z-4.719],.247,rail,5)
   rig.screw(x,h,z,()=>{
     b.rod([x,h,z-.637],[x,h,z+.762],.389,0x917334,9,.146)
     for(let t=0;t<4;t++){
      let a=t*TAU/4
      b.box(x+.846*sin(a),h+.846*cos(a),z,.678,1.365,.164,0x92763f,[.131,.372,-a])
     }
   })
  }
  // Outboard drains, davits, boat rails, bridge vending and signal locker details.
  for(let z of [-50.7,-41,-31,-27,-18,-9,12,23,39,52,65]){
   let x=e*9.495
   d.rod([x,13.332,z],[x,6.382,z],.117,rail,6)
   for(let y of [7.235,9.957,12.422])d.rod([x,y,z],[x,y+.214,z],.165,shadow,6)
  }
  for(let z of [-55.71,-25,7,29,53,71.9]){
   let x=e*(z>64?8.129:9.465)
   for(let r of [-1,1])d.box(x,9.944,z+r*.495,.069,5.62,.074,rail)
   for(let i=0;i<14;i++)d.box(x,7.411+i*.388,z,.084,.061,1,rail)
  }
  for(let z of [-39,1,28,54,78]){
   let x=e*11.866
   b.rod([x,11.982,z],[x*1.488,12.317,z-.178],.089,rail,6,.049)
   for(let t of [-1,1])d.rod([x,12.15,z+t*3.139],[x*1.488,12.317,z-.178],.024,shadow,4)
   b.rod([x*.776,9.89,z],[x,12.215,z],.104,rail,4)
  }
  for(let z of [-36,-20,4,17,27,57]){
   let x=e*10.284
   for(let i=0;i<4;i++){
    let zz=z+i*.636
    b.box(x,8.301,zz,.703,1.375,.554,grey)
    d.box(x,8.984,zz,.764,.121,.602,shadow)
    d.box(x+e*.378,8.606,zz,.048,.145,.193,lightgrey)
   }
  }
  for(let z of [-74,-67,-56,-46,-26,-3,2,18,30,45,59,81]){
   let x=e*(z<-54?10.3:11.595)
   for(let i=0;i<5;i++){
    d.box(x,13.378,z+i*.822,.928,.197,.708,0x384557)
    d.box(x,13.489,z+i*.822,.964,.044,.742,rail)
   }
  }
  for(let z of [-91.31,-88.33,-85.47]){
   let x=e*(1.25+(z+91.31)*.228)
   b.rod([x,8.12,z],[x,8.593,z],.159,shadow)
   b.rod([x,8.566,z],[x,8.714,z],.237,rail)
  }
  // Life rafts located beneath the edge of the flight deck
  for(let z of [-35.22,-31.19,-16.512,26.512,39.221,43.21,65.22]){
   let y=9.188,x=e*9.69
   if(e>0&&(z<0))continue
   b.box(x,y,z,.36,1.159,3.231,shadow)
   for(let a of [-1,1]){
    b.rod([x+e*.188,y+.711*a,z-1.341],[x+e*.188,y+.711*a,z+1.341],.197,0x737366,7)
    b.rod([x+e*.188,y-.566,z+1.46*a],[x+e*.188,y+.566,z+1.46*a],.213,0x737366,7)
   }
   for(let i=0;i<7;i++)d.box(x+.307*e,y,z-1.108+.347*i,.097,1.401,.123,0x7e887f)
  }
 }
 rig.rudder(0,-2.13,85.92,()=>b.box(0,-3.75,86.85,.528,4.277,3.618,0x843632,[-.154,0,0]))
 for(let z of [-41.953,-15.448,-2.198,16.565])for(let k of [-1,1]){
  let x=k*9.918
  d.box(x,10.028,z,.208,1.241,2.39,shadow)
  for(let h=0;h<7;h++)d.box(x+.133*k,9.52+h*.168,z,.132,.061,2.297,rail)
 }
 for(let k of [-1,1]){
  let x=12.67+k*1.8
  b.box(x,16.975,-27.638,.277,1.302,2.563,rail)
  for(let r=0;r<6;r++)d.box(x+k*.171,16.531+r*.167,-27.638,.061,.077,2.425,shadow)
 }
}
function hangar(b,d){
 b.box(0,9.771,6.25,18.13,7.471,126.72,grey)
 b.box(0,10.087,-60,13.8,6.96,6.56,grey)
 b.box(0,9.957,72.32,14.8,7.06,6.66,seaBlue)
 for(let k of [-1,1]){
  // Flight deck supports, longitudinal catwalk and outboard hangar shutters.
  for(let z=-54;z<72;z+=5.9){
   b.box(k*9.193,9.894,z,.34,7.114,.193,grey)
   b.rod([k*9.23,11.19,z],[k*10.987,13.476,z],.126,shadow,4)
   b.box(k*9.303,12.95,z,.31,.544,4.914,shadow)
  }
  for(let z of [-45,-34,-8,20,35,49,62]){
   b.box(k*9.15,9.603,z,.157,5.723,7.092,shadow)
   for(let i=0;i<8;i++)b.box(k*9.264,7.274+i*.615,z,.12,.533,6.691,i%2?0x657585:0x5f7080)
   for(let i of [-1,1])b.box(k*9.366,9.376,z+i*3.589,.219,5.606,.25,lightgrey)
  }
  for(let [x,y,z,l] of [[10.81,7.493,-1.066,97.09],[11.56,12.564,1.4,113.4],[11.485,12.564,68,19.94],[10.139,12.564,-63,20.68]]){
   b.box(k*x,y,z,1.472,.223,l,grey)
   for(let h of [.434,.929])d.box(k*(x+.676),y+h,z,.057,.055,l,rail)
   for(let t=z-l*.5;t<z+l*.5;t+=3.958)d.box(k*(x+.677),y+.515,t,.065,1.061,.065,rail)
  }
  for(let z of [-74,-69,-64,76.72,81.57,86.4]){
   let x=k*(z<0?4.994:6.03)
   b.box(x,10.451,z,.438,6.212,.382,grey)
   b.rod([x,7.434,z],[x*1.55,13.48,z],.19,grey,5)
   b.rod([x,8.071,z],[x*.296,13.48,z],.201,grey,5)
   b.box(0,13.08,z,17.67,.825,.365,grey)
  }
  for(let z=-48;z<69;z+=3.252){
   d.box(k*10.436,5.028,z,.178,.462,.423,shadow)
   d.box(k*10.443,5.297,z,.192,.061,.509,grey)
  }
  for(let z of [-33,4,24,60]){
   b.rod([k*10.055,11.432,z],[k*10.471,12.259,z-1.26],.099,grey)
   b.rod([k*10.053,11.369,z],[k*10.488,12.23,z+1.181],.099,grey)
   b.oval(k*10.537,10.075,z,.803,.556,2.621,0xacb1a6,9)
   b.oval(k*10.537,10.331,z,.63,.38,2.052,shadow,8)
  }
 }
 for(let x of [-5,5]){
  b.box(x,13.115,6.656,.323,.766,163.411,grey)
  for(let z of [-74,-69,77,82])b.rod([x,7.274,z],[x,13.297,z+4.473],.136,grey,5)
 }
 for(let x of [-1.16,1.16]){
  b.rod([x,8.184,-90.874],[x,8.143,-83.39],.13,black)
  b.rod([x,7.711,-89.975],[x,8.722,-89.975],.33,shadow,9)
 }
}
function armament(b,d,rig){
 function gun(x,y,z,dx,dz,n=2){
  let r=n===1?1.018:n===2?2.11:2.736
  const Q=(a,h,f)=>[x+dx*f-dz*a,y+h,z+dz*f+dx*a]
  b.rod(Q(0,-.286,0),Q(0,0,0),r,grey,12)
  b.rod(Q(0,0,0),Q(0,.035,0),r*.932,shadow,12)
  for(let i=0;i<9;i++){
   let t=(i-4.5)*.466,u=t+.467
   b.face([Q(r*sin(t),0,r*cos(t)),Q(r*sin(u),0,r*cos(u)),Q(r*sin(u),.824,r*cos(u)),Q(r*sin(t),.824,r*cos(t))],grey)
  }
  d.rod(Q(0,.025,0),Q(0,.985,0),n===1?.15:.471,shadow,8)
  const gun=rig.gun(n===1?20:40,x,y,z,Math.atan2(-dx,-dz),1.262,.263)
  gun.body(()=>{
   d.box(x,y+1.139,z,dx?.458:Math.max(n*.397,.324),.328,dz?.458:Math.max(n*.397,.324),shadow)
   if(n>1)for(let q of [-1,1]){
    let a=q*n*.236,u=a+.414*q
    d.face([Q(a,.362,.356),Q(u,.362,.356),Q(u,1.734,.21),Q(a,1.532,.21)],grey)
    d.rod(Q(u,.061,-.69),Q(u,.471,-.69),.24,shadow,5)
   }
  })
  gun.barrels(Array.from({length:n},(_,i)=>(i-(n-1)/2)*.412),[
    [0x596875,-.569,.373,.167,6],[0x202d39,.349,n===1?1.589:2.599,n===1?.047:.073,8,.043]
  ])
 }
 gun(0,8.67,-83.173,0,-1,4)
 gun(0,8.088,91.54,0,1,4)
 for(let k of [-1,1]){
  for(let z of (k<0?[-51.6,-43.32,-5.232,34.888,72.62]:[-51.34,-43.01,35.2,47.505,72.75])){
   let x=k*(z<-41?12.854:13.51)
   b.box(k*11.369,12.167,z,4.043,.667,4.324,grey)
   for(let w of [-1,1])b.rod([9*k,7.517,z+w*1.458],[x,12.148,z+w*1.458],.194,grey,4)
   gun(x,12.492,z,k,0,2)
  }
  for(let z of [-71,-62,-29.4,17,25,55,59,83]){
   let x=k*(z<-56?11.591:12.56)
   b.box(x*.917,12.201,z,2.2,.4,2.634,grey)
   gun(x,12.582,z,k,0,1)
  }
 }
}
function island(b,d,glass){
 // Position of the four independent uptakes measured against the waterline sketch.
 for(let z of [-19.433,-12.402,6.25,13.535]){
  b.rod([8.491,7.588,z],[15.932,10.762,z],1.523,0x5c7183,10,1.57)
  b.rod([15.932,10.111,z],[15.932,18.34,z],1.527,0x778997,12)
  b.rod([15.932,17.698,z],[15.932,18.425,z],1.563,0x36414a,12)
  b.rod([15.932,18.425,z],[15.932,18.47,z],1.404,0x0c1318,12)
  for(let h of [11.888,13.203,15.634,17.669])d.rod([15.932,h,z],[15.932,h+.081,z],1.574,shadow,12)
  for(let v of [-.52,0,.52])d.box(15.932+v,18.505,z,.062,.105,2.57,shadow)
  for(let k of [-1,1])d.rod([11.387,7.369,z+1.302*k],[16.112,13.85,z+1.302*k],.128,rail,5)
  for(let h of [14.487,15.369,16.251,17.134])d.box(17.494,h,z,.154,.093,.942,shadow)
 }
 b.box(12.94,10.842,-27.638,4.07,7.529,8.65,grey)
 b.box(12.626,16.193,-28.164,3.317,4.562,7.619,grey)
 b.box(12.7,18.617,-28.204,4.74,.514,9.519,lightgrey)
 b.box(12.834,19.987,-28.421,3.376,2.276,7.933,grey)
 b.box(12.789,21.345,-28.714,4.158,.342,8.15,lightgrey)
 b.box(12.829,21.996,-27.004,2.942,1.103,3.41,shadow)
 for(let side of [-1,1]){
  let x=12.834+side*1.729
  for(let i=0;i<10;i++)glass.box(x,20.343,-31.867+i*.761,.084,.866,.638,0x233c4a)
  for(let i=0;i<4;i++)glass.box(11.691+i*.759,20.343,-28.421+side*4.003,.625,.866,.087,0x203643)
  for(let j=0;j<3;j++)for(let i=0;i<5;i++)d.box(x,14.726+.991*j,-30.712+i*1.222,.139,.312,.312,shadow)
  for(let i=0;i<13;i++)d.box(12.7+side*2.264,19.32,-32.684+i*.73,.061,.944,.061,rail)
  for(let y of [19.251,19.729])d.box(12.7+side*2.264,y,-28.214,.06,.05,9.18,rail)
 }
 // Tripod, upper galleries, yardarms, shrouds and open lattice air-search antenna.
 const X=12.73,Z=-26.043
 b.rod([X,20.86,Z],[X,33.655,Z],.276,rail,9,.135)
 for(let k of [-1,1]){
  b.rod([X+1.291*k,21.259,Z-3.596],[X,30.46,Z],.178,grey,6,.096)
  b.rod([X+.733*k,22.563,Z+.614],[X+5.017*k,25.719,Z],.073,steel,5)
  for(let x of [1.322,2.535,3.748,4.892])d.rod([X+k*x,25.694,Z],[X+k*.279,21.539,Z-3.01],.014,black,4)
  d.rod([X+k*1.925,25.722,Z],[X,30.358,Z],.027,rail,5)
  d.rod([X,k*.33+30.364,Z],[14.66,19.734,2.464],.017,black,4)
 }
 for(let [y,w] of [[24.81,5],[25.728,10.212],[27.076,6.601],[30.143,3.82]])b.box(X,y,Z,w,.136,.209,rail)
 for(let [y,r] of [[23.1,1.656],[26.661,1.016],[28.71,.831]])b.rod([X,y,Z],[X,y+.151,Z],r,grey,10)
 for(let [x,y,z,w,h] of [[X,29.536,Z+1.362,5.23,3.211],[14.66,21.677,3.081,3.863,2.663]]){
  b.rod([x,y-4.185,z],[x,y,z],.109,grey,7)
  for(let i=0;i<=11;i++)d.box(x-w/2+i*w/11,y,z,.044,h,.085,shadow)
  for(let i=0;i<=7;i++)d.box(x,y-h/2+i*h/7,z,w,.046,.087,shadow)
  for(let k of [-1,1])d.rod([x-k*w/2,y-h/2,z],[x+k*w/2,y+h/2,z],.052,rail,4)
 }
 b.rod([14.66,11.95,3.081],[14.66,18.115,3.081],.29,grey)
 // Deck-edge aircraft recovery crane
 b.rod([12.809,9.3,-35.419],[12.809,19.912,-35.419],.68,grey,10,.541)
 for(let k of [-1,1]){
  let x=12.809+k*.424
  b.rod([x,15.849,-35.419],[x,22.983,-46.239],.151,grey,5)
  b.rod([x,19.753,-35.419],[x,22.983,-46.239],.103,grey,5)
  for(let i=0;i<6;i++){
   let f=i/6,t=(i+1)/6
   b.rod([x,15.849+7.134*f,-35.419-10.82*f],[x,19.753+3.23*t,-35.419-10.82*t],.059,rail,5)
   b.rod([x,19.753+3.23*f,-35.419-10.82*f],[x,15.849+7.134*t,-35.419-10.82*t],.047,rail,5)
  }
 }
 d.rod([12.809,22.984,-46.239],[12.809,19.793,-46.239],.021,black,5)
 d.oval(12.809,19.774,-46.239,.129,.213,.134,steel,7)
}
export function light(id){
 const no=hullNo[id]
 if(!no)throw new Error('Unknown Independence-class ship '+id)
 let root=new THREE.Group();root.name='CVL-'+no;root.userData.deck=14
 let b=new Batch(),d=new Batch(),g=new Batch()
 const mats=[material('CVL_NavySteel',.282,.64),material('CVL_Machinery',.584,.438),material('CVL_BridgeGlass',.428,.096)]
 const rig=new NavalRig([b,d,g],mats,[10.14,21.82,-33.64],(c,a,b,...args)=>d.rod(a,b,args[0],c,...args.slice(1)))
 shipHull(root,no);hangar(b,d);armament(b,d,rig);island(b,d,g);fitting(b,d,no,rig)
 rig.extract()
 b.build(root,'hangarAndIsland',mats[0])
 d.build(root,'railingsAndGuns',mats[1])
 g.build(root,'bridgeWindows',mats[2])
 rig.attach(root)
 return root
}
