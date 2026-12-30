// Supplemental crew stations. All generated positions use +Z forward (Unity metres).
// Run node work/AirCrewGeometry.cjs from TenGo to rebuild the local patch pack.
const T=require('three'),fs=require('fs'),path=require('path');
const assets=path.resolve('Unity/Assets/StreamingAssets');
const {sin,cos,PI,abs,sqrt,min,max}=Math,TAU=PI*2;
const V=(...a)=>new T.Vector3(...a),X=V(1,0,0),Y=V(0,1,0),Z=V(0,0,1);
const dark=0x23282b,steel=0x606565,nickel=0xa5a8a1,bronze=0xb69353,iron=0x393d3c,rubber=0x181b1d,red=0xb33925,
 rust=0x754933,ivory=0xeee3c3,amber=0xf6ae36,leather=0x60402d,khaki=0x867456,olive=0x536047,sea=0x263d46,green=0x314a41;
const groups=new Map(),poses=[],changes=[];
let current='';
function node(id){current=id;if(!groups.has(id))groups.set(id,new Map())}
function emit(g,col,mat=0){
 const z=groups.get(current);if(!z.has(mat))z.set(mat,{v:[],i:[]});
 let mesh=z.get(mat),offset=mesh.v.length;
 let {position:p,normal:n}=g.attributes;
 for(let j=0;j<p.count;j++)mesh.v.push([p.getX(j),p.getY(j),p.getZ(j),n.getX(j),n.getY(j),n.getZ(j),col]);
 if(g.index)for(let i of g.index.array)mesh.i.push(i+offset);
 else for(let j=0;j<p.count;j++)mesh.i.push(offset+j);
}
function box(col,x,y,z,w,h,d,a=0,b=0,c=0,m=0){
 const g=new T.BoxGeometry(w,h,d);g.rotateX(a);g.rotateY(b);g.rotateZ(c);g.translate(x,y,z);emit(g,col,m)
}
function oval(col,x,y,z,w,h,d,m=0,n=12){
 const g=new T.SphereGeometry(1,n,n>>1);g.scale(w,h,d);g.translate(x,y,z);emit(g,col,m)
}
function rod(col,a,b,r,m=1,s=r,n=12,open=false){
 const p=V(...a),q=V(...b),axis=q.clone().sub(p),L=axis.length();
 const g=new T.CylinderGeometry(s,r,L,n,1,open);g.applyQuaternion(new T.Quaternion().setFromUnitVectors(Y,axis.normalize()));g.translate(...p.lerp(q,.5).toArray());emit(g,col,m)
}
function tube(col,points,r,m=0,steps=0,n=6){
 let curve=new T.CatmullRomCurve3(points.map(v=>V(...v)));
 emit(new T.TubeGeometry(curve,steps||points.length*3,r,n),col,m)
}
function ring(col,x,y,z,r,t,axis='z',m=1,n=32){
 let g=new T.TorusGeometry(r,t,6,n);
 if(axis=='y')g.rotateX(PI/2);if(axis=='x')g.rotateY(PI/2);
 g.translate(x,y,z);emit(g,col,m)
}
function rail(col,x,y,z,w,h,t,m=1){
 for(let s of [-1,1]){box(col,x+s*w*.5,y,z,t,h+t,t,0,0,0,m);box(col,x,y+s*h*.5,z,w,t,t,0,0,0,m)}
}
function bolt(x,y,z,r=.004,c=steel){
 rod(c,[x,y,z],[x,y,z-.004],r,1,r,6);
 box(dark,x,y,z-.0043,r*1.4,r*.22,.0007,0,0,x*47+z*25)
}
function revolved(col,x,y,z,stations,m=0,n=22){
 for(let j=1;j<stations.length;j++){
   const [a,r]=stations[j-1],[b,s]=stations[j];
   rod(col,[x,y,z+a],[x,y,z+b],r,m,s,n,true)
 }
}
// A continuous sectioned palm with flexed fingers and inset seams.
function mitt(s,x,y,z,angle,jp){
 let station=[[-.198,.046,.033,.029],[-.146,.049,.034,.032],[-.112,.037,.027,.02],[-.092,.032,.026,.014],[-.074,.035,.028,.01],[-.048,.041,.036,0],[-.019,.042,.042,-.001],[.014,.04,.038,-.003],[.035,.031,.026,-.008],[.042,.016,.015,-.008],[.044,.002,.001,-.008]];
 let geo=new T.BufferGeometry(),v=[],ix=[],n=18,c=jp?0x503a2f:0x714933;
 for(let i=0;i<station.length;i++)for(let j=0;j<n;j++){
   let [d,rx,ry,u]=station[i],a=j*TAU/n;
   v.push(x+s*(rx*cos(a)+u),y+ry*sin(a)+d*.38,z+d);
   if(i){let k=i*n+j,l=i*n+(j+1)%n;ix.push(k-n,l-n,l,l,k,k-n)}
 }
 if(s<0)ix.reverse();geo.setAttribute('position',new T.Float32BufferAttribute(v,3));geo.setIndex(ix);geo.computeVertexNormals();emit(geo,c,3);
 for(let i=0;i<4;i++){
   let y0=y+.024-i*.0175;
   tube(c,[[x+s*.028,y0-.012,z-.017],[x+s*.034,y0,z+.024],[x+s*.017,y0+.004,z+.045],[x-s*.014,y0+.002,z+.039],[x-s*.022,y0,z+.024]],.0092,3,15,8);
 }
 tube(c,[[x+s*.014,y+.015,z-.039],[x-s*.018,y+.024,z-.022],[x-s*.027,y+.039,z+.007],[x-s*.017,y+.031,z+.023]],.0133,3,13,9);
 for(let i=0;i<3;i++)tube(0x8b5d40,[[x+s*(.02-i*.014),y+.014,z-.078],[x+s*(.024-i*.015),y+.029,z-.047],[x+s*(.026-i*.015),y+.039,z-.014]],.0014,3,8,4);
 tube(jp?green:khaki,[[x+s*.032,y-.068,z-.144],[x+s*.072,y-.101,z-.205],[x+s*.106,y-.149,z-.287]],.052,3,10,14)
}
function rifle(id,heavy=false,jp=false){
 node(id);
 const end=heavy?.986:jp?.701:.773;
 box(iron,0,0,-.014,heavy?.087:.064,.089,.346,0,0,0,1);
 box(steel,0,.038,-.015,.075,.017,.311,0,0,0,1);
 box(dark,0,.049,-.057,.074,.009,.211,0,0,0,1);
 box(dark,0,-.003,-.191,.093,.101,.024,0,0,0,1);
 for(let i=0;i<3;i++)box(steel,0,.023-i*.017,-.203,.052,.0024,.0016,0,0,0,1);
 for(let s of [-1,1]){
   box(steel,s*.041,.011,-.027,.007,.029,.271,0,0,0,1);
   for(let d of [-.155,-.097,.017,.085,.143])rod(nickel,[s*.043,0,d],[s*.048,0,d],.004,1,.0038,6);
   for(let j of [-1,1])bolt(s*.034,j*.034,-.203);
   rod(iron,[s*.031,-.046,-.09],[s*.031,-.059,.136],.006);
 }
 for(let z of [-.146,-.138,-.13,-.121,.089,.097])box(steel,0,.055,z,.068,.003,.002,0,0,0,1);
 revolved(iron,0,0,0,[[.14,.038],[.179,.038],[.194,.031],[.2,.03],[end-.156,.023],[end-.15,.017],[end-.049,.014],[end-.045,.019],[end-.009,.019],[end,.016]],1,22);
 rod(rubber,[0,0,end-.003],[0,0,end+.001],.011,0,.011,18);
 for(let d of [.168,.19,end-.16,end-.139,end-.049,end])ring(steel,0,0,d,d<.2?.037:d<end-.15?.024:.016,.0028,'z',1,18);
 for(let i=0;i<6;i++)for(let j=0;j<10;j++){
   let z=.224+(end-.405)*(j+(i%2)*.45)/10,r=.03-.007*(z-.2)/(end-.35),a=TAU*i/6;
   rod(0x11161a,[r*cos(a),r*sin(a),z],[(r+.001)*cos(a),(r+.001)*sin(a),z],.0076,0,.0072,8)
 }
 if(jp){
    rod(iron,[0,.048,.006],[0,.102,.006],.109,1,.11,40);
    for(let j=0;j<39;j++){
       const a=j*TAU/39,x=cos(a),z=sin(a);
       rod(steel,[x*.108,.056,z*.108+.006],[x*.108,.099,z*.108+.006],.003,1,.003,4);
       rod(dark,[x*.043,.103,z*.043+.006],[x*.101,.103,z*.101+.006],.0019,0,.0019,4);
    }
    ring(nickel,0,.104,.006,.107,.0025,'y');rod(steel,[0,.102,.006],[0,.109,.006],.031);
    tube(rubber,[[-.025,.11,.003],[-.021,.125,.003],[.019,.125,.003],[.026,.11,.003]],.0045,0)
 }else{
    box(iron,0,.057,-.086,.028,.01,.043,0,0,0,1);
    for(let j=-1;j<=1;j++)bolt(.008*j,.06,-.111,.002);
 }
}
rifle('AN-M2-30');rifle('AN-M2-50',true);rifle('Type92',false,true);

const guns={
 sb2c:{pivot:[0,1.147,-3.053],guns:[-.079,.079],weapon:'AN-M2-30',yaw:16,h:12,lim:[89,-13,72],r:.412},
 tbm:{pivot:[0,1.117,-2.715],guns:[.112],weapon:'AN-M2-50',yaw:-17,h:12,lim:[145,-12,78],r:.445,dome:true},
 b25b:{pivot:[0,1.47,-3.775],guns:[-.235,.235],weapon:'AN-M2-50',yaw:0,h:14,lim:[163,-7,80],r:.471,dome:true},
 kate:{pivot:[0,.802,-2.391],guns:[0],weapon:'Type92',yaw:-18,h:12,lim:[80,-11,70],r:.303,jp:true},
 jake:{pivot:[0,.829,-2.36],guns:[0],weapon:'Type92',yaw:15,h:13,lim:[80,-12,71],r:.309,jp:true},
 mariner:{pivot:[0,2.33,-14.675],guns:[-.181,.181],weapon:'AN-M2-50',yaw:0,h:4,lim:[75,-44,59],r:.488,dome:true}
};guns.b25d=guns.b25b;
const observations={
  sb2c:{pivot:[-.154,1.029,-2.836],yaw:-117,h:-21,lim:[30,-37,25]},
  tbm:{pivot:[.523,-.239,-3.352],yaw:90,h:-12,lim:[41,-45,28]},
  b25b:{pivot:[-.095,.305,5.086],yaw:-8,h:-30,lim:[25,-42,13]},
  b25d:{pivot:[.415,1.061,3.054],yaw:80,h:-13,lim:[34,-33,31]},
  kate:{pivot:[-.164,.816,-.797],yaw:-120,h:-19,lim:[23,-32,19]},
  jake:{pivot:[-.155,.817,-1.103],yaw:-120,h:-21,lim:[23,-35,23]},
  mariner:{pivot:[.773,.163,7.36],yaw:85,h:-14,lim:[39,-44,28]}
};
function cradle(p){
 let {jp,dome,guns:g}=p,brass=jp?0x947841:bronze;
 let axle=jp?.11:g.length===1?.186:g[1]+.082;
 rod(steel,[-axle,-.057,0],[axle,-.057,0],.017,1,.017,18);
 box(dark,0,-.064,.014,axle*1.99,.039,.12,0,0,0,1);
 for(let s of [-1,1]){
   rod(steel,[s*axle,-.057,0],[s*axle,0,0],.021,1,.027,14);
   rod(dark,[s*axle,0,0],[s*(axle+.047),0,0],.034);
   rod(brass,[s*(axle+.048),0,0],[s*(axle+.053),0,0],.017);
   let x=s*(jp?.081:dome?.117:.137),z=dome?-.127:-.132;
   rod(steel,[s*axle,-.057,0],[x,-.076,z],.014);
   rod(rubber,[x,-.137,z],[x,-.003,z],.017,0,.018);
   for(let j=0;j<10;j++)ring(iron,x,-.129+j*.012,z,.016,.0018,'y',1,14);
   for(let y of [-.14,-.012])rod(iron,[x,y-.005,z],[x,y+.005,z],.021);
   rod(red,[x,-.006,z],[x,.006,z],.010,1,.009,12);
   if(!jp){
     let w=g.length===1?(s===-1?.19:.24):axle+.037;
     box(olive,s*w,-.097,.12,.108,.201,.231,0,0,0,0);
     box(iron,s*w,-.003,.12,.114,.011,.244,0,0,0,1);
     rail(steel,s*w,-.088,.003,.084,.152,.003);
     for(let j=-1;j<=1;j++)box(steel,s*w,-.086+j*.044,.003,.047,.003,.002);
     for(let j=0;j<8;j++){
       let u=j/7,x0=g.length===1?g[0]:g[s<0?0:1];
       if(g.length===1&&s>0)continue;
       let xx=x0+s*.035+(s*w-x0-s*.035)*u,yy=.018+.022*sin(PI*u);
       rod(amber,[xx,yy,-.032],[xx,yy,.043],.007,1,.006,7);
       rod(rust,[xx,yy,.04],[xx,yy,.075],.006,1,.001,7);
       rod(iron,[xx,yy,-.011],[xx,yy,.003],.0084,1,.0084,7)
     }
   }
   tube(iron,[[axle*s,-.02,-.02],[s*(axle+.051),-.043,-.102],[s*(axle-.033),-.172,-.127],[.044*s,-.219,.014]],.008,0);
 }
 const y=.167,z=.173;
 if(dome){
   box(iron,0,.038,.062,.092,.089,.139,0,0,0,1);
   for(let i=0;i<4;i++)ring(steel,0,.081+i*.006,.073,.037,.002,'y',1,24);
   rod(0x394c53,[0,.089,.073],[0,.102,.073],.033,1,.031,22);
   box(0x9fd1cf,0,y,z,.157,.152,.005,-.32,0,0,2);
   for(let s of [-1,1]){
      rod(iron,[s*.041,.025,.019],[s*.08,.099,.171],.009);
      rod(steel,[s*.08,.099,.194],[s*.08,.236,.15],.004);
      bolt(s*.052,.072,.065,.005,brass)
   }
   ring(amber,0,y,z,.030,.00086,'z',4,48);
   for(let a=0;a<4;a++){
     let u=cos(PI*.5*a),v=sin(PI*.5*a);
     rod(amber,[u*.021,y+v*.021,z],[u*.042,y+v*.042,z],.00069,4,.00069,6)
   }
   oval(amber,0,y,z,.0012,.0012,.0011,4)
 }else{
   let radius=jp?.071:.079;
   let x=jp?.098:0;
   tube(steel,[[x,0,.131],[x,.072,.155],[0,.084,.173],[0,y-radius,z]],.005,1);
   for(let r of [radius,radius*.55,radius*.19])ring(dark,0,y,z,r,r===radius?.0023:.001,'z',1,48);
   for(let j=0;j<8;j++){
     let a=j*PI/4;
     rod(iron,[.014*cos(a),y+.014*sin(a),z],[radius*cos(a),y+radius*sin(a),z],.00092,1,.00092,6)
   }
   rod(dark,[0,.015,.563],[0,y,.563],.0026,1,.0016);
   oval(ivory,0,y,.562,.003,.003,.003,1)
 }
}
for(let id of ['sb2c','tbm','b25b','kate','mariner']){
 let p=guns[id];node(id+'-cradle');cradle(p);
 let axle=p.jp?.11:p.guns.length===1?.186:p.guns[1]+.082;
 node(id+'-hands');
 for(let s of [-1,1])mitt(s,s*(p.jp?.081:p.dome?.117:.137),-.069,-.143,0,p.jp);
 node(id+'-seat');
 let r=p.r,coat=p.jp?green:id==='b25b'?olive:sea;
 for(let y of [-.232,-.209,-.183])ring(y===-.209?steel:coat,0,y,0,r,y===-.209?.009:.015,'y',0,48);
 for(let i=0;i<36;i++)rod(nickel,[r*cos(i*PI/18),-.175,r*sin(i*PI/18)],[r*cos(i*PI/18),-.165,r*sin(i*PI/18)],.0052,1,.0048,6);
 for(let s of [-1,1]){
   let cx=s*(axle+.032);
   tube(coat,[[cx,.025,0],[cx,-.072,0],[.97*cx,-.147,.072],[s*r*.724,-.218,.146]],.028,0);
   rod(steel,[cx,-.071,0],[s*r*.6,-.225,-.144],.011);
   rod(rubber,[cx,-.06,.13],[cx,-.128,.143],.026);
   box(iron,s*.292,-.19,.151,.13,.071,.123,0,0,s*.245,1);
   for(let j=-1;j<=1;j++)bolt(s*.294+j*.036,-.182,.091,.006,j==1?red:bronze);
   if(p.dome){
      let x=s*(id==='b25b'?.27:.223);
      let radius=sqrt(r*r-x*x);
      const arc=Array.from({length:24},(_,i)=>{let a=-.41+3.94*i/23;return [x,-.081+radius*sin(a),radius*cos(a)]});
      tube(coat,arc,.015,0,28);
      tube(nickel,arc.map(([x,y,z])=>[x*.961,y-.008,z*.979]),.003,1,28);
      for(let j=1;j<10;j++)bolt(x,arc[j][1],arc[j][2]-.015,.0035);
   }
 }
 if(p.dome){
   tube(iron,[[-r,-.069,0],[-r*.7,r*.65,0],[0,r*.83,0],[r*.7,r*.65,0],[r,-.069,0]],.015);
   rod(iron,[-r*.62,-.16,.176],[r*.62,-.16,.176],.013)
 }
}

function indexDial(x,y,z,r){
 rod(steel,[x,y,z],[x,y,z-.013],r,1,r,28);
 rod(dark,[x,y,z-.014],[x,y,z-.017],r*.91,0,r*.88,28);
 for(let i=0;i<24;i++){
  let a=i*PI/12;
  box(ivory,x+r*.74*sin(a),y+r*.74*cos(a),z-.0178,r*.037,r*(i%3?.116:.209),.0006,0,0,-a,5)
 }
 rod(amber,[x,y,z-.019],[x+r*.5,y+r*.34,z-.019],r*.038,5,r*.014,5);
 bolt(x,y,z-.018,r*.1,bronze)
}
for(let jp of [true,false]){
 node(jp?'Konica':'Fairchild');
 const c=jp?iron:dark;
 box(c,0,-.152,.245,.225,.149,.127,0,0,0,3);
 for(let y of [-.215,-.086])box(steel,0,y,.246,.231,.009,.14,0,0,0,1);
 box(rubber,0,-.15,.174,.205,.112,.015);
 rail(iron,0,-.149,.163,.186,.095,.005);
 for(let s of [-1,1]){
    box(c,s*.105,-.147,.246,.024,.129,.143);
    for(let j of [-1,1]){
       bolt(.103*s,-.148+j*.053,.173,.0047);
       rod(steel,[s*.098,-.149+j*.054,.24],[s*.141,-.149+j*.054,.24],.01);
    }
    rod(iron,[s*.082,-.09,.24],[s*.082,-.066,.24],.029,1,.029,26);
    for(let j=0;j<23;j++){
       let a=j*TAU/23;
       rod(nickel,[s*.082+.028*cos(a),-.079,.24+.028*sin(a)],[s*.082+.028*cos(a),-.067,.24+.028*sin(a)],.0015,1,.0015,4)
    }
    rod(rubber,[s*.14,-.211,.24],[s*.14,-.084,.24],.017,0,.019);
    tube(leather,[[s*.111,-.165,.25],[s*.181,-.28,.221],[s*.133,-.321,.078],[s*.126,-.273,-.09]],.011,3);
    let x=s*.074,w=jp?.097:.114;
    rod(steel,[x,-.083,.268],[s*w,-.059,.347],.004);
    for(let j=0;j<6;j++)bolt(s*.091,-.107-j*.016,.159,.0022)
 }
 rod(red,[.14,-.088,.24],[.14,-.075,.24],.012,1,.01);
 indexDial(-.044,-.143,.162,.033);
 indexDial(.026,-.141,.16,.019);
 box(steel,.052,-.172,.157,.061,.016,.003);
 for(let i=0;i<9;i++)box(rubber,.028+i*.006,-.172,.155,.001,.007,.001);
 revolved(rubber,0,-.143,.295,[[0,.071],[.025,.069],[.031,.049],[.067,.055],[.097,.063],[.154,.063]],0,26);
 for(let i=0;i<5;i++)ring(steel,0,-.143,.349+i*.009,.059,.0025);
 let w=jp?.196:.232,h=jp?.129:.148;
 rail(rubber,0,0,.342,w,h,.005);
 rail(steel,0,0,.34,w-.006,h-.006,.0017);
 for(let s of [-1,1]){
   box(ivory,0,s*(h*.5-.012),.341,.0015,.021,.0015,0,0,0,5);
   box(ivory,s*(w*.5-.017),0,.341,.03,.0015,.0015,0,0,0,5)
 }
 box(0x9bc2ca,0,0,.34,w-.008,h-.008,.001,0,0,0,2);
}
node('Greening');
// The B-25B "Mark Twain" sight: a thin sighting arm over a calibrated
// plate. An interpretive model, not an automatic stabilised bombsight.
box(olive,0,-.193,.325,.21,.065,.133,0,0,0,0);
for(let s of [-1,1]){
 rod(steel,[s*.093,-.166,.298],[s*.041,-.047,.397],.006);
 rod(iron,[s*.091,-.206,.322],[s*.16,-.38,.357],.016);
 bolt(s*.071,-.19,.257,.011,bronze);
}
const arc=(r,a,z)=>[sin(a)*r,-.195+r*cos(a),z];
for(let j=0;j<2;j++)tube(j===1?nickel:iron,Array.from({length:33},(_,i)=>arc(.172,-1.28+i*.08,.34-j*.006)),j===1?.012:.018,j===1?1:0,50);
for(let i=-32;i<=32;i++){
 let a=i*.04;rod(i%8?dark:red,arc(.162,a,.322),arc(i%4?.17:.18,a,.322),i%4?.0008:.0015,0,undefined,4)
}
rod(iron,[0,-.194,.319],[0,.002,.318],.0035,1,.0013);
rod(iron,[0,-.154,.289],[0,-.195,.319],.012);
rod(iron,[0,-.084,.35],[0,-.034,.582],.0035);
rod(iron,[0,-.034,.582],[0,0,.582],.002);
rod(steel,[-.093,0,.581],[.093,0,.581],.00088,1);
oval(amber,0,0,.578,.002,.002,.002,5);
indexDial(-.105,-.148,.256,.035);
for(let id of ['tbm','mariner']){
 node(id+'-port');
 let pb=id==='mariner',w=pb?.683:.696,h=pb?.624:.618;
 let c=pb?sea:olive;
 let z=pb?.209:.177;
 for(let s of [-1,1]){
  box(c,0,s*(h*.5+.116),z-.053,w+.69,.245,.097);
  box(c,s*(w*.5+.12),0,z-.053,.25,h,.097);
  box(iron,0,s*(h*.5+.026),z-.103,w+.17,.027,.023);
  box(c,s*(w*.5+.045),0,z-.115,.053,h+.124,.032);
  for(let i=-5;i<=5;i++){
    bolt(i*w/11,s*(h*.5+.024),z-.115,.005);
    bolt(s*(w*.5+.043),i*h/11,z-.13,.006);
  }
 }
 rail(rubber,0,0,z-.085,w,h,.026);
 rail(nickel,0,0,z-.099,w-.018,h-.018,.005);
 box(0xb6d1db,0,0,z-.071,w,h,.002,0,0,0,2);
 indexDial(-.217,-.36,z-.118,.057);
 indexDial(-.077,-.36,z-.118,.057)
}

function variants(id,obs,n){
 let cuts=[],box=(...p)=>cuts.push(p),is=(...names)=>names.includes(n);
 if(obs){
    if(id==='tbm'&&is('airframe'))box(.39,1.03,-.557,.079,-3.706,-2.998);
    if(id==='mariner'&&is('Riveted sea blue','Black oxide','Flying wires'))box(.5,1.28,-.158,.485,7.011,7.708);
    if(id==='b25b'&&is('airframe'))box(-.202,.411,-.404,.53,4.484,5.307);
    if(id==='jake'&&is('engine'))box(-.245,.245,.523,1.012,-1.155,-.635)
 }
 if((id==='sb2c'||id==='tbm'&&!obs)&&is('pilot','airframe'))box(-.246,.246,.55,1.39,-2.952,-2.38);
 if(!obs){
    if(id==='tbm'&&is('airframe','cockpitFrames'))box(-.39,.39,.886,1.495,-3.954,-2.24);
    if(id==='sb2c'&&is('canopy','cockpitFrames','airframe'))box(-.53,.53,.58,1.34,-3.47,-2.188);
    if(id==='b25b'||id==='b25d'){
      if(n==='airframe')box(-.571,.571,1.185,1.751,-4.995,-3.231);
    }
    if(id==='kate'){
       if(is('canopy','airframe'))box(-.48,.48,.445,1.04,-2.795,-1.738);
       if(is('cockpit'))box(-.128,.128,.541,.867,-3.04,-2.28)
    }
    if(id==='jake'){
       if(is('airframe','canopy'))box(-.394,.394,.536,1.05,-2.791,-1.612);
       if(n==='engine')box(-.415,.415,.519,1.05,-2.791,-1.612)
    }
    if(id==='mariner'&&is('Riveted sea blue','Black oxide','Flying wires'))box(-.564,.564,1.787,2.91,-16.13,-14.059);
 }
 return cuts;
}
function source(model){
 let pkg=JSON.parse(fs.readFileSync(path.join(assets,model+'.json'))),d=fs.readFileSync(path.join(assets,model+'.bin'));
 let offset=0;
 for(let p of pkg.parts){
   p.offset=offset;
   if(!p.vc)continue;
   p.v=[];p.i=[];
   for(let i=0;i<p.vc;i++){
     let a=[];for(let j=0;j<12;j++)a.push(d.readFloatLE(offset+4*j));
     a[2]*=-1;a[5]*=-1;p.v.push(a);offset+=48
   }
   for(let sub of p.sub)for(let i=0;i<sub.count;i+=3){
      p.i.push(d.readInt32LE(offset),d.readInt32LE(offset+8),d.readInt32LE(offset+4));offset+=12
   }
 }
 if(offset!==d.length)throw Error(model+' offset');
 return pkg
}
// Split only crossing polygons. Every untouched triangle still addresses
// the original atlas and normals. Interior fragments keep the source UVs.
function clip(p,cut){
 let out=[];
 for(let j=0;j<6;j++){
   let axis=j>>1,k=j%2?-1:1,c=cut[j],a=p[p.length-1],keep=[],lost=[];
   for(let b of p){
     let sa=(a[axis]-c)*k,sb=(b[axis]-c)*k;
     if((sa>=0)!==(sb>=0)){
       let u=sa/(sa-sb),v=a.map((x,i)=>x+(b[i]-x)*u);
       keep.push(v);lost.push(v)
     }
     if(sb>=0)keep.push(b);else lost.push(b);
     a=b
   }
   if(keep.length<3)return null;
   if(lost.length>=3)out.push(lost);p=keep
 }
 return out
}
function patch(model,obs,part){
 let id=model.endsWith('l')?model.slice(0,-1):model,cuts=variants(id,obs,part.name);
 if(obs&&model==='b25dl'&&part.name==='flightDeck')cuts=[[.119,.568,.473,1.242,2.951,3.375]];
 if(model==='sb2cl'&&part.name==='airframe')cuts=[[-.528,.527,.493,1.308,-3.483,-2.232]];
 if(!obs&&model==='tbml'&&part.name==='airframe')cuts=[[-.39,.39,.528,1.495,-3.954,-2.239]];
 if(!cuts.length||!part.vc)return null;
 if(part.sub.length!==1)throw Error(model+part.name+' submeshes');
 let skip=[],extra=[],show=[];
 for(let i=0;i<part.i.length;i+=3){
   let p=part.i.slice(i,i+3).map(j=>part.v[j]),rest=clip(p,cuts[0]);
   if(id==='b25b'&&obs&&part.name==='airframe'&&p.every(v=>abs(v[0])<.105&&v[1]>-.305&&v[1]<-.075&&v[2]>5.41&&v[2]<5.8))rest=[];
   if(rest===null){show.push(...p);continue}
   let prev=skip.at(-1);
   if(prev&&prev[0]+prev[1]===i)prev[1]+=3;else skip.push([i,3]);
   for(let f of rest)for(let j=2;j<f.length;j++){
       extra.push(f[0],f[j-1],f[j]);show.push(f[0],f[j-1],f[j])
   }
 }
 if(!skip.length)return null;
 return {model,obs,part,skip,extra,show}
}
const allModels=['sb2c','tbm','b25b','b25d','kate','jake','mariner','sb2cl','tbml','b25bl','b25dl','katel'];
function pack(){
 let bytes=Buffer.alloc(48*1024*1024),o=0;
 function int(v){bytes.writeInt32LE(v,o);o+=4}
 function str(s){let x=Buffer.from(s);int(x.length);x.copy(bytes,o);o+=x.length}
 function f(v){if(!Number.isFinite(v))throw Error('Invalid float');bytes.writeFloatLE(v,o);o+=4}
 function u(v){bytes.writeUInt8(v&255,o++)}
 function vec(a){for(let q of a)f(q)}
 int(0x41435031);int(groups.size);
 for(let [name,list]of groups){
   str(name);int(list.size);
   for(let [m,g]of list){
      int(m);int(g.v.length);int(g.i.length);
      for(let [x,y,z,nx,ny,nz,c]of g.v){
        vec([x,y,z]);for(let v of [nx,ny,nz])u(Math.round(v*127));u(c>>16);u(c>>8);u(c)
      }
      if(g.v.length>65535)throw Error(name+' vertices');
      for(let i of g.i){bytes.writeUInt16LE(i,o);o+=2}
   }
 }
 int(Object.keys(guns).length*2);
 for(let obs of [false,true])for(let id of Object.keys(guns)){
    let p=(obs?observations:guns)[id];
    str(id);int(+obs);vec(p.pivot);f(p.yaw);f(p.h);vec(p.lim);
    if(!obs){
       str(p.weapon);int(p.guns.length);vec(p.guns);
       f(p.jp?.702:p.weapon==='AN-M2-50'?.987:.774)
    }
 }
 console.log('geometry',o);
 let offset=o,n=0;int(n);
 for(let model of allModels){
    let pkg=source(model);
    for(let obs of [false,true])for(let p of pkg.parts){
       let a=patch(model,obs,p);if(!a)continue;
       n++;str(model);int(+obs);str(p.name);int(p.offset);int(p.vc);int(p.i.length);
       int(a.skip.length);for(let [x,y] of a.skip){int(x);int(y)}
       int(a.extra.length);for(let v of a.extra)vec(v);
    }
 }
 bytes.writeInt32LE(n,offset);
 console.log('crew patches',n,'bytes',o);
 fs.writeFileSync(path.join(assets,'AirCrew.bin'),bytes.subarray(0,o))
}
if(require.main===module)pack();
module.exports={groups,guns,observations,patch,source,allModels};
