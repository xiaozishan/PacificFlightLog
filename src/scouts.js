// Morning scouts over Yamato. All dimensions in metres. Local -Z points forward.
// The loft and paint are generated entirely here; no external artwork is loaded.
import * as T from 'three'
const {PI,cos,sin,abs,max,min,sqrt,atan2}=Math,tau=2*PI,V=(x,y,z)=>new T.Vector3(x,y,z)
const lerp=(a,b,t)=>a+(b-a)*t,sides=[-1,1],span=n=>Array.from({length:n+1},(_,i)=>i/n)
const navy=0x1b3955,sea=0x2b4864,blue=0x66819a,light=0xc9d2d2,ink=0x121a21,steel=0x575e62,rim=0x99a3a7,brass=0xa87f44
const white=0xf0efe5,insignia=0x112748,glass=0x78a4b7
const skins=[]
function material(index){
 if(skins[index])return skins[index]
 const names=['Riveted sea blue','Black oxide','Alloy','Glazing','Unit insignia','Rotating blade','Prop arc','Flying wires','Harness','Navigation lights']
 const pigment=new T.MeshStandardMaterial({name:names[index],vertexColors:true,side:T.DoubleSide,
  roughness:[.438,.477,.311,.106,.482,.261,.267,.491,.773,.239][index],
  metalness:[.191,.373,.658,.137,.108,.19,.13,.488,.029,.338][index]})
 if(index===0&&typeof document!=='undefined'){
  const cv=document.createElement('canvas');cv.width=cv.height=1024
  const g=cv.getContext('2d')
  function rect(x,y,w,h,c){g.fillStyle=c;g.fillRect(x,y,w,h)}
  let s=1939
  const ran=()=>((s=Math.imul(s,1664525)+1013904223>>>0)/4294967296)
  rect(0,0,1024,1024,'#f4f4f4')
  for(let x=0;x<1024;x+=256)for(let y=0;y<1024;y+=128){
   rect(x,y,256,128,'rgba(22,31,41,'+ran()*.092+')')
   rect(x,y,256,1.83,'#2028347e');rect(x,y+1.88,256,1.57,'#ffffff')
   rect(x,y,1.45,128,'#12212e7e');rect(x+1.63,y,1.32,128,'#ffffff')
   for(let j=0;j<16;j++){
    rect(x+6+j*16,y+4.9,2.36,2.29,'#1b253399');rect(x+6+j*16,y+7.19,2.36,1.07,'#ffffff')
    rect(x+5,y+7+j*8,2.63,2.11,'#1e2c3b84');rect(x+5,y+9.1+j*8,2.63,1.23,'#ffffff')
   }
   if(ran()<.31){
    g.strokeStyle='#28314371';g.lineWidth=2;g.beginPath()
    g.arc(x+73,y+66,24,0,tau);g.stroke()
    rect(x+58,y+76,27,3,'#3b404687')
   }
  }
  for(let i=0;i<512;i++){
   const x=ran()*1024,y=ran()*1024,w=ran()**3*158
   const wash=g.createLinearGradient(x,y,x+w,y)
   wash.addColorStop(0,'rgba(39,41,46,'+ran()*.18+')');wash.addColorStop(1,'#13213700')
   rect(x,y,w,.98+ran()*3.77,wash)
  }
  const pixels=g.getImageData(0,0,1024,1024)
  for(let i=0;i<pixels.data.length;i+=4){
   const v=(ran()-.5)*24
   pixels.data[i]+=v;pixels.data[i+1]+=v;pixels.data[i+2]+=v
  }
  g.putImageData(pixels,0,0)
  const tex=new T.CanvasTexture(cv);tex.name='Recessed fasteners and lacquer'
  tex.wrapS=tex.wrapT=T.RepeatWrapping;tex.colorSpace=T.SRGBColorSpace;tex.anisotropy=8
  pigment.map=pigment.bumpMap=tex; pigment.bumpScale=.019
 }
 if([3,5,6].includes(index)){
  pigment.transparent=true; pigment.opacity=index===3?.445:index===5?.115:.129; pigment.depthWrite=false
 }
 return skins[index]=pigment
}
const colors=new Map()
class MeshBin{
 constructor(index){this.i=index;this.pts=[];this.rgb=[];this.uv=[];this.faces=[]}
 vertex(p,c,u=0,v=0){
  this.pts.push(p.x,p.y,p.z)
  if(!colors.has(c))colors.set(c,new T.Color(c))
  const q=colors.get(c)
  this.rgb.push(q.r,q.g,q.b);this.uv.push(u,v)
 }
 tri(a,b,c,pig){
  const n=this.pts.length/3
  this.vertex(a,pig);this.vertex(b,pig);this.vertex(c,pig)
  this.faces.push(n,n+1,n+2)
 }
 quad(a,b,c,d,pig){
  const n=this.pts.length/3
  this.vertex(a,pig);this.vertex(b,pig);this.vertex(c,pig);this.vertex(d,pig)
  this.faces.push(n,n+1,n+2,n,n+2,n+3)
 }
 raw(g,c,m){
  const n=this.pts.length/3,gp=g.attributes.position,uv=g.attributes.uv,v=V(0,0,0)
  for(let i=0;i<gp.count;i++)this.vertex(v.fromBufferAttribute(gp,i).applyMatrix4(m),c,uv.getX(i)*.28,uv.getY(i)*.28)
  if(g.index)for(let i=0;i<g.index.count;i++)this.faces.push(n+g.index.getX(i))
  else for(let i=0;i<gp.count;i++)this.faces.push(n+i)
  g.dispose()
 }
 bake(group){
  if(!this.faces.length)return
  const g=new T.BufferGeometry()
  for(let [k,a,s] of [['position',this.pts,3],['color',this.rgb,3],['uv',this.uv,2]])g.setAttribute(k,new T.Float32BufferAttribute(a,s))
  g.setIndex(this.faces);g.computeVertexNormals();g.computeBoundingSphere()
  const m=new T.Mesh(g,material(this.i));m.name=m.material.name
  m.receiveShadow=true;m.castShadow=!m.material.transparent;group.add(m)
 }
}
function interp(tab,x){
 let n=1
 while(n<tab.length-1&&x>tab[n][0])n++
 const a=tab[n-1],b=tab[n],u=min(1,max(0,(x-a[0])/(b[0]-a[0])))
 return a.map((y,i)=>lerp(y,b[i],u))
}
// Z, half breadth, upper envelope, lower envelope. PBM includes the planing step.
const marinerBody=[
 [-9.219,.176,.329,-.624],[-9.112,.372,.473,-.901],[-8.89,.559,.69,-1.26],[-8.492,.754,.834,-1.623],[-7.855,.893,.934,-1.944],
 [-7.233,1.017,1.025,-2.136],[-6.55,1.092,1.052,-2.268],[-5.803,1.177,1.195,-2.348],[-4.263,1.314,1.392,-2.397],
 [-2.95,1.398,1.445,-2.41],[-1.382,1.486,1.484,-2.402],[.285,1.511,1.552,-2.406],[1.077,1.506,1.554,-2.408],
 [1.105,1.499,1.559,-2.006],[1.765,1.477,1.528,-1.903],[3.195,1.367,1.457,-1.638],[4.848,1.223,1.411,-1.415],
 [6.264,1.137,1.42,-1.271],[7.839,1.042,1.453,-1.183],[9.27,.924,1.59,-1.071],[9.455,.898,1.62,-.643],[9.807,.842,1.668,-.167],
 [10.136,.811,1.714,-.023],[11.481,.706,1.953,.435],[12.719,.614,2.217,.858],[13.896,.562,2.401,1.197],
 [14.706,.511,2.43,1.421],[14.978,.346,2.289,1.504],[15.161,.033,1.935,1.818]
]
const hellcatBody=[
 [-2.976,.628,.554,-.683],[-2.914,.693,.637,-.747],[-2.773,.738,.71,-.827],[-2.379,.774,.784,-.899],[-1.823,.811,.865,-.975],[-1.623,.839,.903,-1.004],
 [-1.585,.764,.881,-.959],[-1.292,.773,.911,-.973],[-.674,.783,.966,-1.006],[-.319,.797,.988,-.998],
 [.049,.803,.915,-.985],[.399,.806,.876,-.977],[.773,.778,1.125,-.967],[1.042,.734,1.325,-.947],[1.595,.663,1.202,-.907],
 [2.251,.602,1.056,-.843],[3.311,.505,.827,-.758],[4.23,.376,.612,-.667],[4.68,.329,.538,-.613],
 [5.28,.263,.497,-.571],[6.011,.197,.359,-.477],[6.447,.12,.214,-.383],[6.612,.026,.041,-.269]
]
// Spanwise station, dihedral height, leading and trailing Z, thickness fraction.
const marinerWing=[
 [0,1.319,-1.243,3.851,.175],[1.024,1.524,-1.226,3.856,.172],[2.266,1.821,-1.177,3.823,.163],
 [3.606,2.101,-1.124,3.587,.154],[4.517,2.125,-1.096,3.453,.153],[7.696,2.188,-.942,2.974,.14],
 [11.612,2.261,-.767,2.368,.128],[15.478,2.332,-.592,1.731,.108],[16.897,2.361,-.532,1.537,.097],
 [17.409,2.372,-.459,1.416,.079],[17.749,2.381,-.278,1.198,.066],[17.943,2.393,.054,.877,.059],[17.984,2.397,.338,.557,.048]
]
const hellcatWing=[
 [.433,-.451,-1.349,1.724,.156],[.991,-.431,-1.307,1.657,.153],[1.728,-.375,-1.261,1.544,.15],[2.058,-.348,-1.222,1.501,.146],
 [2.895,-.261,-1.166,1.364,.143],[4.369,-.095,-1.049,1.12,.126],[5.315,.014,-.971,.959,.111],[6.187,.111,-.896,.779,.102],
 [6.421,.135,-.864,.716,.094],[6.496,.144,-.739,.567,.084],[6.529,.149,-.552,.255,.079],[6.535,.151,-.432,.074,.07]
]
const marinerTail=[[0,1.94,11.778,13.899,.121],[1.679,2.324,11.787,14.537,.109],[3.589,2.771,11.79,14.552,.099],[4.156,2.912,11.82,13.916,.095],[4.39,2.963,12.012,13.697,.091]]
const hellcatTail=[[0,.135,4.654,6.41,.091],[.63,.14,4.846,6.404,.089],[1.86,.142,5.181,6.403,.081],[2.411,.145,5.321,6.384,.079],[2.641,.149,5.379,6.297,.077],[2.799,.152,5.47,6.13,.074],[2.879,.154,5.58,5.95,.064],[2.891,.155,5.68,5.781,.05]]
const marinerFin=[[1.418,4.648,12.348,13.62,.12],[1.593,4.602,11.959,13.982,.126],[2.189,4.48,11.612,14.23,.134],[2.914,4.317,11.643,14.198,.129],[3.961,4.105,11.819,14.027,.119],[4.893,3.896,12.106,13.723,.113],[5.362,3.802,12.304,13.427,.099],[5.572,3.758,12.479,13.182,.087],[5.645,3.744,12.716,12.963,.065]]
const hellcatFin=[[-.201,0,5.678,6.612,.117],[.41,0,4.634,6.546,.115],[.56,0,4.937,6.527,.109],[.753,0,5.037,6.479,.105],[1.295,0,5.326,6.412,.101],[1.694,0,5.565,6.321,.096],[1.822,0,5.696,6.198,.087],[1.888,0,5.831,6.057,.066]]
export function scout(id){
 if(id!=='hellcat'&&id!=='mariner')throw Error('Unknown scout '+id)
 const pbm=id==='mariner',g=new T.Group(),body=pbm?marinerBody:hellcatBody,wing=pbm?marinerWing:hellcatWing
 const bins=Array.from({length:10},(_,i)=>new MeshBin(i))
 const [paint,hardware,alloy,canopy,mark,blur,arc,wires,cloth,lightBin]=bins
 g.name=pbm?'Martin PBM-3 Mariner':'Grumman F6F-5 Hellcat'
 g.userData={id,span:pbm?35.968:13.07,length:pbm?24.38:10.24}
 const sc=pbm?6.26:3.577
 const M=(x,y,z)=>new T.Matrix4().makeTranslation(x,y,z)
 function ell(x,y,z,sx,sy,sz,c,m=paint){
  m.raw(new T.SphereGeometry(1,24,14),c,M(x,y,z).scale(V(sx,sy,sz)))
 }
 function box(x,y,z,w,h,d,c,m=hardware){
  m.raw(new T.BoxGeometry(w,h,d),c,M(x,y,z))
 }
 function rod(a,b,r,c=ink,m=hardware,n=6,rt=r){
  const dir=b.clone().sub(a),len=dir.length()
  if(len<.0001)return
  const mat=new T.Matrix4().makeRotationFromQuaternion(new T.Quaternion().setFromUnitVectors(V(0,1,0),dir.normalize()))
  mat.setPosition(a.clone().lerp(b,.5))
  m.raw(new T.CylinderGeometry(rt,r,len,n,1,false),c,mat)
 }
 function stitch(fn,from,to,n,r,c=ink,m=wires){
   let q=fn(from)
   for(let i=1;i<=n;i++){
    const v=fn(lerp(from,to,i/n))
    rod(q,v,r,c,m,4);q=v
   }
 }
 function surface(m,us,vs,pos,col,uv,reverse=false){
  const base=m.pts.length/3
  for(let i=0;i<us.length;i++){
   const u=us[i]
   for(let j=0;j<vs.length;j++){
    const v=vs[j],point=pos(u,v)
    m.vertex(point,typeof col==='function'?col(u,v,point):col,...uv(u,v,point))
    if(i&&j){
     const n=base+i*vs.length+j,a=n-vs.length-1,b=n-1,d=n-vs.length
     if(reverse)m.faces.push(a,n,b,a,d,n)
     else m.faces.push(a,b,n,a,n,d)
    }
   }
  }
 }
 function polar(z,a,rows=body){
   const [_,w,t,b]=interp(rows,z),s=sin(a),c=cos(a)
   let x=w*s,y=(t+b)*.5+(t-b)*.5*c
   if(pbm&&rows===body){
    const depth=t-b
    x=Math.sign(s)*w*(abs(s)**(c<0?.331:.703))
    if(c<0)y=b+depth*(.39*(1-abs(c))+.11*abs(s))
   }
   return V(x,y,z)
 }
 function fuselage(rows,color,m=paint,dx=0){
   const steps=rows.map(a=>a[0])
   const n=rows===body?44:26
   surface(m,steps,span(n).map(v=>v*tau),(z,a)=>polar(z,a,rows).add(V(dx,0,0)),color,(z,a,p)=>[z/sc,a*(rows===body?.318:.194)])
   for(let i of [0,rows.length-1]){
    const [z,r,top,bot]=rows[i]
    const c=V(dx,(top+bot)/2,z)
    for(let j=0;j<n;j++){
     const v=a=>polar(z,a*tau/n,rows).add(V(dx,0,0))
     m.tri(c,v(j+(i?1:0)),v(j+(i?0:1)),typeof color==='number'?color:navy)
    }
   }
 }
 const hullTint=(z,a)=>pbm?(cos(a)>.54?sea:cos(a)>-.446?blue:light):(z<-2.756?white:navy)
 fuselage(body,hullTint)
 function foil(tab,x,t,s,upper=true,vertical=false,extra=0){
  const [_,d,le,te,r]=interp(tab,x),th=5*r*(.2969*sqrt(max(0,t))-.126*t-.3516*t*t+.2843*t**3-.1036*t**4)
  const camber=vertical?0:.038*t*(1-t)
  const offset=(camber+(upper?th:-th))*(te-le)+(upper?extra:-extra)
  return vertical?V(s*d+offset,x,lerp(le,te,t)):V(s*x,d+offset,lerp(le,te,t))
 }
 function wingSkin(tab,s,vert=false){
  const us=tab.map(v=>v[0]),vs=span(23).map(x=>(1-cos(x*PI))/2)
  const p=(x,t,top,off=0)=>foil(tab,x,t,s,top,vert,off)
  for(let q of [true,false]){
    const topColor=pbm?(vert?sea:q?sea:light):navy
    const uv=(x,t,point)=>[point.z/sc,x/sc]
    surface(paint,us,vs,(x,t)=>p(x,t,q),topColor,uv,vert?!q:q===(s>0))
    const seam=vert?.637:tab===wing?.799:.621
    const offset=pbm?.009:.005
    for(let i=1;i<us.length;i++)rod(p(us[i-1],seam,q,offset),p(us[i],seam,q,offset),offset,ink,wires,4)
    if(tab===wing){
     for(const x of pbm?[4.406,11.616,16.889]:[2.096,4.423,6.285])
      stitch(t=>p(x,t,q,offset),0,.999,11,offset,x<2.12?ink:0x334758)
     for(const x of pbm?[6.791,10.731,14.378]:[2.129,3.671,5.357]){
      const a=p(x,.831,q,.015)
      box(a.x,a.y,a.z,pbm?.093:.056,.043,pbm?.413:.194,sea)
     }
    }
  }
  const colors=pbm?blue:navy
  for(let i=1;i<vs.length;i++){
   const x=us[us.length-1]
   paint.quad(p(x,vs[i-1],true),p(x,vs[i-1],false),p(x,vs[i],false),p(x,vs[i],true),colors)
  }
 }
 for(let s of sides){
  wingSkin(wing,s)
  wingSkin(pbm?marinerTail:hellcatTail,s)
  if(pbm||s===1)wingSkin(pbm?marinerFin:hellcatFin,s,true)
  const p=foil(wing,pbm?17.873:6.467,.334,s)
  ell(p.x,p.y,p.z,pbm?.101:.053,pbm?.081:.04,pbm?.137:.094,s>0?0x4eb98e:0xcc4942,lightBin)
 }

 // US star-and-bars laid onto the actual loft so the markings curve with the skin.
 function emblem(map){
  const loc=(x,y,layer)=>map(x,y,layer*(pbm?.008:.0063))
  function rect(x0,y0,x1,y1,c,layer){
   for(let i=0;i<5;i++)for(let j=0;j<3;j++){
    const p=(a,b)=>loc(lerp(x0,x1,a/5),lerp(y0,y1,b/3),layer)
    mark.quad(p(i,j),p(i+1,j),p(i+1,j+1),p(i,j+1),c)
   }
  }
  function disc(rad,c,star,layer){
   const n=star?10:44,sub=star?5:1,steps=7
   const polar=j=>{const r=rad*(star&&j%2?.382:1);return [sin(tau*j/n)*r,cos(tau*j/n)*r]}
   for(let j=0;j<n;j++){
    const a=polar(j),b=polar(j+1)
    const at=(i,k)=>loc(lerp(a[0],b[0],i/sub)*k/steps,lerp(a[1],b[1],i/sub)*k/steps,layer)
    for(let i=0;i<sub;i++){
     mark.tri(loc(0,0,layer),at(i,1),at(i+1,1),c)
     for(let k=1;k<steps;k++)mark.quad(at(i,k),at(i,k+1),at(i+1,k+1),at(i+1,k),c)
    }
   }
  }
  for(let s of sides){
    rect(s*.653,-.423,s*2.027,.423,insignia,1)
    rect(s*.747,-.289,s*1.916,.289,white,2)
  }
  disc(1.106,insignia,false,3);disc(1,white,true,4)
 }
 for(let s of sides){
  const upper=s<0
  const r=pbm?.984:.531,cx=pbm?12.766:4.849,z0=pbm?.436:-.08
  emblem((u,v,l)=>{
   const x=cx+r*u
   const row=interp(wing,x)
   return foil(wing,x,(z0-r*v-row[2])/(row[3]-row[2]),s,upper,false,l+(pbm?.028:.017))
  })
  const rr=pbm?.619:.493,cz=pbm?5.514:2.615,cy=pbm?.071:-.053
  emblem((u,v,l)=>{
   const z=cz+u*rr,y=cy+v*rr,[_,w,t,b]=interp(body,z)
   const c=(2*y-b-t)/(t-b)
   const x=w*max(0,1-c*c)**(pbm?(c<0?.1655:.3515):.5)
   return V(s*(x+l+(pbm?.027:.015)),y,z)
  })
  if(!pbm){
   // CV-9's paired white diamonds, visible in the May air group photographs.
   for(let k of sides){
    const patch=(x,t)=>foil(hellcatFin,x,t,1,s>0,true,.017)
    for(let i=0;i<8;i++)for(let j=0;j<6;j++){
      const pt=(v,u)=>patch(1.122+v*(u-.5)*.92,.512+k*v*.411)
      const a=i/8,b=(i+1)/8
      if(i===0)mark.tri(pt(a,0),pt(b,j/6),pt(b,(j+1)/6),white)
      else mark.quad(pt(a,j/6),pt(b,j/6),pt(b,(j+1)/6),pt(a,(j+1)/6),white)
    }
   }
  }
 }
 function motor(x,y,z,r,pr){
  const at=(a,b,d)=>V(x+a*r,y+b*r,z+d*r)
  rod(at(0,0,.138),at(0,0,-.016),r*.914,ink,hardware,32,r*.936)
  rod(at(0,0,-.018),at(0,0,-.122),r*.429,steel,alloy,24,r*.343)
  for(let j=0;j<9;j++){
    let a=tau*j/9
    const pt=(u,d)=>at(cos(a)*u,sin(a)*u,d)
    rod(pt(.315,-.057),pt(.845,-.044),r*.143,steel,alloy,8,r*.174)
    for(let i=0;i<4;i++)rod(pt(.492+i*.078,-.071),pt(.519+i*.078,-.071),r*.16,ink,hardware,8,r*.171)
    rod(pt(.217,-.166),pt(.804,-.221),r*.022,rim,alloy,5)
  }
  rod(at(0,0,-.108),at(0,0,-.396),r*.231,rim,alloy,18,r*.165)
  const pz=pbm?z-r*.322:z-r*.393
  ell(x,y,pz,r*.221,r*.221,r*.328,ink,hardware)
  if(!pbm){
   rod(V(x,y,pz-.119),V(x,y,-3.534),.136,steel,alloy,18,.117)
   ell(x,y,-3.534,.119,.119,.094,steel,alloy)
  }
  const lip=pbm?sea:white
  hardware.raw(new T.TorusGeometry(r*.982,.046,9,38),lip,M(x,y,z-.037))
  hardware.raw(new T.TorusGeometry(r*.898,.019,7,38),steel,M(x,y,z-.034))
  const spinner=new T.Group(),blur=new MeshBin(5),arc=new MeshBin(6)
  spinner.position.set(x,y,pz)
  spinner.name=pbm?(x<0?'scoutLeft':'scoutRight'):'scoutLeft'
  const phase=pbm?(x<0?1.173:2.39):.324
  for(let m=0;m<3;m++){
   const v=phase+m*tau/3
   const a=(rho,t)=>V(x+pr*rho*cos(v+t),y+pr*rho*sin(v+t),pz)
   for(let i=0;i<8;i++){
    const t0=lerp(-.285,.039,i/8),t1=t0+.0405
    blur.quad(a(.094,t0),a(.994,t0),a(.994,t1),a(.094,t1),ink)
    arc.quad(a(.937,t0),a(.995,t0),a(.995,t1),a(.937,t1),0xf1b93a)
   }
   rod(at(.18*cos(v),.18*sin(v),-.321),at(.39*cos(v),.39*sin(v),-.321),r*.091,steel,alloy,9,r*.081)
  }
  for(let i=0;i<80;i++){
    const a=tau*i/80,b=tau*(i+1)/80
    const pos=(t,q)=>V(x+pr*q*cos(t),y+pr*q*sin(t),pz+.004)
    blur.quad(pos(a,.162),pos(b,.162),pos(b,.962),pos(a,.962),ink)
    arc.quad(pos(a,.968),pos(b,.968),pos(b,1),pos(a,1),0xc99d4c)
  }
  blur.bake(spinner);arc.bake(spinner)
  for(const el of spinner.children)el.position.copy(spinner.position).multiplyScalar(-1)
  g.add(spinner)
 }
 // Rectangular canopy sections flatten near their crowns. The pilot and window
 // frame are separate meshes behind and in front of the transparent acrylic.
 function cockpit(rows){
  const first=rows[0][0],last=rows.at(-1)[0],zs=rows.map(a=>a[0])
  const p=(z,a,r=0)=>{
   const [_,w,t,b]=interp(rows,z),c=cos(a),s=sin(a)
   return V(Math.sign(s)*(w+r)*(abs(s)**(pbm?.49:.71)),b+(t-b+r)*(max(0,c)**(pbm?.49:.669)),z)
  }
  const vs=span(24).map(t=>t*PI-PI*.5)
  surface(canopy,zs,vs,(z,a)=>p(z,a),glass,(z,a)=>[z,a])
  for(let i=0;i<24;i++){
   for(let z of [first,last]){
    const l=p(z,vs[i]),r=p(z,vs[i+1])
    canopy.tri(l,r,p(z,0),glass)
   }
  }
  const line=pbm?.033:.018
  for(let [z] of rows)stitch(a=>p(z,a,line*.35),-PI*.499,PI*.499,16,line,sea)
  for(let a of [-1.551,-.784,0,.784,1.551]){
   for(let j=1;j<zs.length;j++)rod(p(zs[j-1],a,.009),p(zs[j],a,.009),line*.733,sea,hardware,5)
  }
  for(const x of pbm?[-.438,.438]:[0]){
   const z=pbm?-5.883:.358,h=pbm?1.147:1.089,k=pbm?1.05:.949
   box(x,h-.102,z+.219,.429*k,.439*k,.21,ink,cloth)
   ell(x,h-.199,z+.042,.249*k,.223*k,.193*k,0x6e7055,cloth)
   for(const s of sides){
    rod(V(x+s*.141*k,h-.085,z-.07*k),V(x+s*.112*k,h-.291,z-.141*k),.044*k,0xbea775,cloth,6)
    rod(V(x+s*.151*k,h-.094,z+.051*k),V(x+s*.172*k,h-.232,z-.178*k),.058*k,0x766749,cloth,6)
    ell(x+s*.165*k,h+.081,z,.038*k,.067*k,.072*k,0x433f31,cloth)
   }
   ell(x,h+.057,z,.167*k,.198*k,.183*k,0x916f55,cloth)
   ell(x,h+.138,z,.188*k,.164*k,.199*k,0x695844,cloth)
   ell(x,h+.071,z-.149*k,.149*k,.065*k,.077*k,ink,hardware)
   box(x,h-.157,z-.324*k,.498*k,.257*k,.188*k,ink)
  }
 }
 if(!pbm){
  motor(0,-.039,-2.981,.661,1.977)
  // Hellcat's ventral chin intake and broad rear cowl cooling flaps.
  ell(0,-.612,-2.932,.491,.187,.126,white)
  ell(0,-.616,-2.988,.434,.123,.112,ink,hardware)
  for(const s of sides){
   for(let j=0;j<6;j++){
    const t=.876+j*.332
    const x=(z,a)=>polar(z,s*a).add(V(.022*s,0,0))
    paint.quad(x(-1.856,t),x(-1.856,t+.324),x(-1.621,t+.324),x(-1.621,t),sea)
    rod(x(-1.617,t),x(-1.587,t+.32),.009,ink,wires)
   }
   for(let j=0;j<3;j++){
    const dx=2.362+j*.191
    const pt=foil(wing,dx,.002,s)
    rod(pt,pt.clone().add(V(0,0,-.249+j*.037)),.05,ink,hardware,9,.039)
   }
   // Rounded underwing wheel wells and flush retracted landing gear fairings.
   const a=foil(wing,1.512,.318,s,false)
   ell(a.x,a.y-.016,a.z,.438,.072,.499,sea)
   box(a.x,a.y+.017,a.z+.507,.239,.116,.62,navy)
  }
  cockpit([[-.312,.21,1.022,.859],[-.016,.371,1.355,.832],[.115,.412,1.428,.825],[.687,.411,1.423,.825],[.841,.385,1.392,.873],[1.109,.323,1.337,.977]])
  const mast=V(.045,1.813,1.405)
  rod(V(.045,1.178,1.49),mast,.037,navy,hardware,8,.028)
  rod(mast,V(0,1.902,5.851),.008,ink,wires,4)
  rod(V(0,1.82,5.781),V(0,2.03,5.895),.021,sea,hardware,5)
  // Centre-line ferry tank in the reconnaissance configuration.
  const tank=[[-2.15,.026,-1.451,-1.586],[-2.011,.169,-1.342,-1.711],[-1.587,.287,-1.218,-1.804],[-1.11,.327,-1.199,-1.837],[-.416,.292,-1.207,-1.793],[.226,.201,-1.261,-1.674],[.729,.087,-1.416,-1.599],[1.137,.013,-1.497,-1.538]]
  fuselage(tank,sea)
  for(let z of [-1.121,-.416]){
   box(0,-1.069,z,.16,.478,.19,steel)
   stitch(a=>polar(z,a,tank).add(V(sin(a)*.009,cos(a)*.009,0)),0,tau,18,.014,rim,alloy)
  }
 } else{
  // PBM boat-hull cockpit and glass turrets. A full-height step separates
  // the forward planing bottom from the raised afterbody.
  cockpit([[-7.046,.467,1.059,.887],[-6.588,.914,1.477,.812],[-6.19,1.012,1.587,.776],[-5.69,1.026,1.59,.777],[-5.206,.921,1.555,.921],[-4.701,.64,1.457,1.061]])
  for(const s of sides){
   const nacelle=[
    [-3.958,.587,2.527,1.31],[-3.85,.681,2.625,1.221],[-3.497,.719,2.68,1.162],[-2.943,.758,2.711,1.111],
    [-2.71,.667,2.616,1.143],[-2.325,.756,2.772,1.057],[-1.773,.811,2.821,.986],[-.997,.848,2.816,.93],
    [.21,.867,2.732,.883],[1.217,.851,2.611,.922],[2.081,.817,2.461,1.085],[3.167,.699,2.256,1.388],[3.813,.484,2.077,1.637],[4.174,.093,1.915,1.805]
   ]
   const x=s*3.611
   fuselage(nacelle,(z,a)=>z< -3.836?sea:cos(a)>.12?sea:blue,paint,x)
   motor(x,1.923,-3.965,.619,2.23)
   for(let i=0;i<13;i++){
    const a=tau*i/13
    const p=(t,k)=>V(x+k*sin(t),1.927+k*cos(t),-2.94)
    rod(p(a,.769),p(a+.474,.769),.021,0x172933,hardware,4)
   }
   // Fixed outboard floats and diagonal bracing.
   const x0=s*12.461
   const floats=[[-2.494,.053,-.096,-.207],[-2.286,.278,.006,-.449],[-1.833,.411,.054,-.639],[-.683,.461,.029,-.878],[.356,.442,-.065,-.88],[.385,.438,-.064,-.704],[1.005,.323,-.164,-.569],[1.776,.036,-.272,-.354]]
   fuselage(floats,(z,a)=>cos(a)>.046?blue:navy,paint,x0)
   for(const z of [-1.157,.481]){
    const start=V(x0,-.103,z)
    rod(start,V(x0,2.252,z+.587),.091,sea,hardware,9)
    rod(start,V(s*10.918,2.133,z+.592),.068,0x4c6270,hardware,8)
   }
   rod(V(x0,-.093,-1.112),V(x0,2.184,1.135),.041,navy,hardware,6)
   rod(V(x0,-.105,.395),V(x0,2.219,-.566),.041,navy,hardware,6)
   // Waist windows and upper observation panels.
   for(const z of [-4.494,-3.244,2.48,3.48,4.49,6.13,7.139]){
    const y=z<0?.197:.343
    const p=interp(body,z),a=(2*y-p[2]-p[3])/(p[2]-p[3])
    const x=p[1]*(1-a*a)**.3515
    const pt=u=>V(s*(x+u),y,z)
    rod(pt(-.049),pt(.042),.186,navy,hardware,14)
    rod(pt(.042),pt(.061),.149,0x1c394a,canopy,14)
   }
   for(let z of [-7.372,6.542]){
    const point=(q,t)=>{
      const v=polar(q,s*t)
      v.x+=s*.016;return v
    }
    for(let k of sides)stitch(a=>point(z+.338*k,a),.945,1.594,10,.015,navy)
    for(let a of [.945,1.594])stitch(q=>point(q,a),z-.338,z+.338,6,.015,navy)
    rod(point(z+.112,1.224),point(z+.266,1.224),.028,steel,hardware)
   }
   // Thin spray rails follow the chine of the planing hull.
   for(let i=1;i<body.length;i++){
    const a=body[i-1][0],b=body[i][0]
    if(b>9.455)break
    rod(polar(a,s*2.331),polar(b,s*2.331),.037,navy,hardware,6)
   }
   rod(V(s*.258,2.171,-4.56),V(s*3.796,5.217,12.617),.014,ink,wires,4)
  }
  rod(V(0,1.319,-4.573),V(0,2.168,-4.559),.048,sea,hardware,7)
  rod(V(-.267,2.17,-4.559),V(.267,2.17,-4.559),.041,ink,hardware,7)
  for(const [z,y,r,dir] of [[-8.718,.599,.628,-1],[5.09,1.383,.637,1],[14.655,2.274,.514,1]]){
   ell(0,y,z,r,r*.924,r,0x213947,hardware)
   ell(0,y,z,r*1.016,r*.968,r*1.013,glass,canopy)
   for(let t of [-.681,0,.681]){
    stitch(a=>V((r+.021)*sin(t)*sin(a),y+r*.977*cos(a),z+(r+.014)*cos(t)*sin(a)),0,tau,21,.021,sea,hardware)
   }
   for(let side of sides){
    const pt=V(side*.176,y+.111,z+dir*r*.724)
    rod(pt,pt.clone().add(V(0,.07,dir*.938)),.046,ink,hardware,8)
   }
  }
 }
 for(let bin of bins)bin.bake(g)
 return g
}

