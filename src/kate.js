// IJN Type 97-3, 1941. Loft stations and markings are original to this project.
// The common airfoil, radial-engine, crew and gauge builders live with the Mitchell.
import * as THREE from 'three'
import {Batch,atlas,wing,row,engine,propGroups,runningGear,man,instruments,glassMat,powder,bare,attire,ordnance,gearMat} from './mitchell.js'

const {sin,cos,sqrt,PI,abs,max,min,pow,sign}=Math,TAU=2*PI,white=[4025,4025]
const mix=(a,b,t)=>a+(b-a)*t
const iron=0x292e31,steel=0x9c9e91,green=0x354f40,olive=0x615f3c,black=0x161b1b,bronze=0x846e42,linen=0xb6b49f
const hull=[[-1.981,.548,.564,-.563],[-1.829,.585,.599,-.591],[-1.64,.615,.641,-.617],[-1.44,.635,.661,-.643],
[-1.193,.637,.677,-.673],[-1.035,.644,.686,-.692],[-.763,.657,.692,-.704],[-.407,.663,.696,-.721],[.015,.656,.692,-.734],
[.492,.641,.683,-.732],[1.086,.606,.676,-.725],[1.696,.555,.663,-.697],[2.231,.503,.65,-.664],[2.593,.478,.641,-.623],
[2.736,.461,.638,-.606],[3.062,.443,.624,-.579],[3.779,.384,.572,-.511],[4.582,.326,.502,-.436],
[5.251,.268,.419,-.356],[5.862,.211,.336,-.267],[6.471,.131,.253,-.163],[6.854,.073,.173,-.091],
[7.016,.049,.117,-.069],[7.131,.014,.046,-.025],[7.139,.003,.022,.003]]
const hood=[[-1.193,.675],[-1.035,.807],[-.763,.994],[-.407,.996],[.015,.985],[.492,.969],[1.086,.936],[1.696,.906],[2.231,.876],[2.593,.723],[2.736,.647]]
const planes=[[.298,-.453,-1.067,2.184,.16],[.795,-.421,-1.026,2.119,.157],[1.372,-.414,-.996,2.036,.155],
[2.212,-.401,-.949,1.89,.152],[2.387,-.393,-.938,1.859,.15],[3.549,-.273,-.771,1.697,.14],
[4.298,-.195,-.708,1.627,.137],[5.308,-.092,-.618,1.394,.128],[6.756,.046,-.513,1.211,.106],
[7.236,.128,-.462,.979,.097],[7.444,.166,-.405,.81,.092],[7.637,.209,-.279,.52,.088],
[7.726,.226,-.149,.239,.084],[7.76,.234,-.03,.04,.08]]
const horizontal=[[0,.005,5.265,6.988,.123],[.293,.005,5.318,6.967,.121],[.969,.004,5.519,6.902,.119],
[1.946,.004,5.843,6.774,.111],[2.166,.005,5.938,6.738,.104],[2.319,.006,6.064,6.701,.094],
[2.416,.007,6.202,6.626,.089],[2.456,.008,6.384,6.533,.082]]
const vertical=[[.028,0,5.014,7.139,.106],[.292,0,5.167,6.872,.118],[.439,0,5.288,6.839,.125],[1.329,0,5.863,6.766,.119],
[1.556,0,6.019,6.682,.107],[1.674,0,6.136,6.54,.098],[1.745,0,6.248,6.39,.089],[1.757,0,6.283,6.312,.081]]
function liveries(D){
 const u=atlas('kate',D),tex=u.mat.map,g=tex.image.getContext('2d')
 // The Akagi aircraft used a single red band. Repaint it continuously over the lower seam.
 let v=u.body(3.156,0)[0]
 g.fillStyle='#a82a26';g.fillRect(v-29,23,64,1243)
 u.fin=(y,z,right)=>[(right?944:27)+(z-4.97)*389,3886-y*441]
 let Y='#f2c54d'
 for(let k of [-1,1]){
    let xf=k>0?944:27
    g.fillStyle='#365545';g.fillRect(xf-7,2943,915,1040)
    for(let i=0;i<12;i++){
       g.fillStyle='#7e907934';g.fillRect(xf+i*71,2978,70,874)
       g.fillStyle='#0b181963';g.fillRect(xf+i*71,2978,2,874)
       for(let j=0;j<61;j++)g.fillRect(xf+i*71-4,3011+j*14,3,3)
    }
    for(let j=0;j<11;j++){g.fillStyle='#14191c75';g.fillRect(xf+3,3010+j*82,866,2)}
    g.save();g.translate(xf+502,3403);g.scale(-k,1)
    if(D){
       g.fillStyle=Y
       g.fillRect(-382,-129,764,38);g.fillRect(-176,87,353,31);g.fillRect(-176,135,353,31)
    }
    g.fillStyle=D?'#eadec0':'#f2d8b6';g.font='bold 75px Arial';g.textAlign='center';g.textBaseline='middle';g.fillText(D?'AI-311':'AI-313',0,0);g.restore()
    let w=(x,z)=>u.wing(k*x,z,true)
    for(let i=0;i<5;i++){
       let x=1.27+i*.395,[a,b]=w(x,-.85),[c,d]=w(x+.315+.088*i,-.233)
       g.beginPath();g.strokeStyle='#e2e0b7cd';g.lineWidth=3;g.moveTo(a,b);g.lineTo(c,d);g.stroke()
       g.fillStyle='#eee8c7';g.font='bold 16px Arial';g.fillText(4+i*2,c,d+12)
    }
    for(let x of [1.275,1.938,2.53]){
       let [a,b]=w(x,.013)
       for(let [r,c] of [[21,'#192522'],[19,'#7c775a'],[15,'#38443f'],[10,'#7d3c34']]){g.fillStyle=c;g.beginPath();g.arc(a,b,r,0,TAU);g.fill()}
    }
    let [px,py]=w(.762,-.645)
    g.fillStyle='#18221eba';g.fillRect(px-42,py,84,404)
 }
 g.save();g.translate(...u.wing(-3.052,.384,false));g.scale(-1,1);g.fillStyle='#292b26';g.font='bold 131px Arial';g.fillText(D?'11':'13',0,0);g.restore()
 u.tail=(x,z,t)=>[2890+x*351,(t?3010:3502)+max(0,z-5)*204]
 let orig=u.body
 u.body=(z,a)=>orig(z>3.43?3.43+(z-3.43)*.647:z,a)
 tex.needsUpdate=true
 return u
}
function opening(z){return max(0,min(1,(z+1.193)/.43,(2.736-z)/.505))*.708}
function skin(z,a){
 let [,r,h,l]=row(hull,z)
 return [r*sin(a),mix(l,h,.5+.5*cos(a)),z]
}
// A framed, faceted greenhouse. Straight lower rails and a rounded arch are lofted separately from the hull.
function glassPoint(z,s){
 let [x,y]=skin(z,opening(z)),a=s*PI*.5,peak=row(hood,z)[1]
 return [x*sign(s)*pow(abs(sin(a)),.704),y+(peak-y)*pow(max(0,cos(a)),.623),z]
}
function fuselage(b,U,D,hoodGlass){
 let m=D?52:18
 b.grid(hull.length-1,m,(i,j)=>{
    let z=hull[i][0],h=opening(z),a=mix(h,TAU-h,j/m)
    b.v(skin(z,a),U.body(z,a))
 })
 let n=D?26:10
 hoodGlass.grid(hood.length-1,n,(i,j)=>hoodGlass.v(glassPoint(hood[i][0],2*j/n-1),[i*4096/(hood.length-1),j*4096/n]))
 for(let z of [-.763,-.112,.492,1.086,1.696,2.231]){
    let frame=Array.from({length:D?19:9},(_,i)=>glassPoint(z,2*i/(D?18:8)-1))
    b.chain(frame,z===-.763?.021:.016,green,D?7:4)
    if(D)for(let j=2;j<17;j+=3)b.oval(...frame[j],.009,.009,.009,0x767659,6)
 }
 for(let s of [-1,1]){
    for(let f of [1,.474]){
       let pts=hood.map(q=>glassPoint(q[0],s*f));b.chain(pts,f===1?.022:.011,green,D?7:4)
    }
    b.chain(hood.slice(3,-1).map(r=>glassPoint(r[0],s*.825)),.0084,green)
    if(D){
       b.chain(hood.slice(1,-1).map(r=>{let p=glassPoint(r[0],s);return [p[0],p[1]-.018,p[2]]}),.008,steel)
       for(let z of [-.108,.478,1.071,1.69]){
          let p=glassPoint(z,s);b.rod(p,[p[0]-s*.025,p[1]-.12,z],.013,green)
          b.rod(p,[p[0],p[1]+.009,z-.053],.01,steel)
       }
       for(let z of [.399,.768]){
          let p=skin(z,s*1.337)
          b.oval(...p,.019,.099,.138,iron,16)
          hoodGlass.oval(p[0]*1.017,p[1],z,.014,.092,.13,0x515f66,16)
       }
       let z=-1.52
       b.rod(skin(z,s*2.091),[s*.643,-.363,-1.266],.053,0x6f503e,12,.071)
       b.oval(s*.641,-.367,-1.256,.066,.073,.018,0x151612)
    }
    b.oval(s*.598,-.426,.531,.198,.193,1.517,green,D?24:8)
 }
 b.rod([0,.86,1.695],[0,1.468,1.695],.023,0x4a4935,7,.016)
 b.rod([0,1.467,1.695],[0,1.538,6.147],.003,0x655e4b,4)
 b.rod([0,-.482,4.768],[0,-.868,5.939],.022,steel)
 b.rod([0,-.871,5.938],[0,-.893,6.074],.033,iron)
 b.rod([0,-.174,6.509],[0,-.288,6.604],.023,steel)
}
function panelAndCrew(root,b,D,hoodGlass){
 let pit=new Batch(),pilot=new Batch(),crew=new Batch()
 man(pilot,0,.801,-.389,true,D);man(crew,0,.754,.831,true,D)
 const aft=new Batch();man(aft,0,.709,0,true,D)
 const gunner=aft.build(root,'rearGunner',attire);gunner.position.z=1.961;gunner.rotation.y=PI
 pilot.build(root,'pilot',attire);crew.build(root,'navigator',attire)
 pit.box(0,-.038,.718,.807,.05,3.69,olive)
 for(let z of [-.216,1.007,1.785]){
    pit.oval(0,.16,z,.22,.085,.261,0x463421)
    pit.box(0,.388,z,.395,.538,.035,olive)
    if(D)for(let i=-2;i<=2;i++)for(let j=0;j<3;j++)pit.oval(i*.063,.442+j*.079,z,.014,.014,.025,0x23251c,6)
 }
 if(D){
    instruments(root,'B5N2',0,.625,-1.042)
    pit.box(0,.28,-1.094,.663,.631,.069,olive)
    pit.oval(0,.574,-1.248,.304,.064,.144,0x24281f,18)
    // Twin-ring telescopic sight and sunshield.
    pit.rod([0,.624,-1.12],[0,.708,-1.118],.021,black)
    pit.rod([0,.708,-.878],[0,.708,-1.772],.024,0x191e20,18)
    pit.rod([0,.708,-.895],[0,.708,-.839],.041,0x242a25,24)
    hoodGlass.oval(0,.708,-.838,.037,.037,.006,0x678486,16)
    for(let k of [0,1])pit.rod([0,.708,-1.519-k*.162],[0,.708,-1.53-k*.162],.035,bronze,15)
    pit.rod([0,.081,-.671],[0,.361,-.712],.019,olive,12)
    pit.rod([0,.36,-.712],[0,.471,-.708],.021,black)
    pit.oval(0,.47,-.713,.022,.029,.026,black)
    pit.oval(0,.485,-.712,.012,.011,.012,0xb52c21)
    for(let s of [-1,1]){
       pit.box(s*.382,.19,.586,.052,.592,3.171,olive)
       pit.rod([s*.373,.485,-.832],[s*.364,.483,2.296],.013,steel)
       for(let j=0;j<13;j++)pit.rod([s*.355,.466,-.711+j*.212],[s*.355,.461,-.689+j*.212],.011,bronze,5)
       pit.box(s*.318,.268,-.612,.104,.061,.688,0x262721)
       pit.box(s*.132,.126,-1.027,.125,.125,.045,steel)
       for(let i=0;i<7;i++){
          let z=-.832+i*.066
          pit.rod([s*.317,.298,z],[s*.317,.332,z+.005],.006,steel,7)
          pit.oval(s*.317,.333,z+.005,.011,.012,.011,i===3?0x992719:iron)
       }
       pit.chain([[s*.238,.339,-1.026],[s*.237,.315,-.914],[s*.244,.087,-.772]],.012,black)
       pit.rod(glassPoint(-.763,s*.632),glassPoint(-1.035,s*.816),.007,green)
    }
    pit.rod([-.287,.319,-.623],[-.262,.401,-.671],.011,iron)
    pit.rod([-.313,.401,-.671],[-.221,.401,-.671],.022,black)
    pit.box(0,.373,.259,.438,.031,.205,0xb1a27a)
    pit.box(0,.402,1.375,.382,.271,.231,iron)
    for(let j=0;j<5;j++)pit.rod([j*.066-.137,.401,1.491],[j*.066-.137,.403,1.523],.022,steel,9)
    pit.rod([0,.582,2.304],[0,.795,2.971],.019,black)
    pit.box(0,.702,2.578,.078,.094,.331,iron,[-.251,0,0])
    pit.rod([0,.77,2.559],[0,.833,2.559],.101,black,21)
 }
 pit.build(root,'cockpit',powder)
}

// Exterior silhouette of the ventral Type 91. The fairing is biased to starboard.
function torpedo(root,b,D){
 const a=new Batch(),x=.127,rings=[[-2.437,.004],[-2.401,.112],[-2.345,.168],[-2.267,.212],[-2.17,.225],
 [-1.243,.225],[-1.219,.225],[1.824,.224],[2.281,.193],[2.586,.136],[2.736,.089],[2.868,.044],[2.926,.001]]
 const n=D?32:10,y=z=>-.998+.056*z
 a.grid(rings.length-1,n,(i,j)=>{
    let [z,r]=rings[i],t=TAU*j/n
    a.v([x+r*sin(t),y(z)+r*cos(t),z],white,i<6?0x222728:0x858883)
 })
 for(let z of [-.986,.946]){
    b.box(x,-.694,z,.165,.196,.185,0x545340)
    for(let s of [-1,1])b.rod([x+.081*s,-.631,z],[x+.17*s,y(z)+.151,z],.026,steel)
 }
 if(D){
    for(let z of [-1.267,-1.203,-.334,.432,1.736])a.rod([x,y(z),z],[x,y(z+.012),z+.012],.229,0x3c4145,22)
    for(let z of [2.75,2.822])for(let k=0;k<4;k++){
       let t=k*PI*.5+z*7
       a.rod([x,y(z),z],[x+.196*sin(t),y(z)+.196*cos(t),z-.031],.041,0x826635,6,.018)
    }
 }
 for(let s of [-1,1]){
    a.face([[x+.123*s,y(2.04),2.04],[x+.439*s,y(2.271),2.271],[x+.448*s,y(2.696),2.696],[x+.074*s,y(2.728),2.728]],0xb5b5a7)
    a.face([[x,y(2.04)+.114*s,2.04],[x,y(2.272)+.313*s,2.272],[x,y(2.732)+.326*s,2.732],[x,y(2.729)+.05*s,2.729]],0xa4a798)
    a.box(x+s*.313,y(2.581),2.581,.011,.246,.28,0x898c85,[-.052,0,0])
 }
 a.build(root,'bomb',ordnance,[x,-.984,.246])
}
function details(root,D,b,U){
 for(let s of [-1,1]){
    let id=s<0?'L':'R'
    wing(root,U,b,D,'wing',planes,s,0,4.298,7.236,.744)
    wing(root,U,b,D,'tail',horizontal,s,0,0,0,.643)
    let ax=2.19*s
    runningGear(root,D,ax,-1.697,-.4995,.409,.283,[ax,-.428,-.316],'gear'+id,'kate')
    if(!D)continue
    let x=3.549*s
    b.rod([x,-.278,-.774],[x,-.325,1.701],.007,black)
    b.rod([x,-.265,-.777],[x,-.252,-.716],.041,steel,9,.045)
    b.oval(.914*s,-.656,-.344,.422,.064,.418,0x5f6a63,18)
    b.oval(.914*s,-.681,-.344,.374,.052,.381,0x8c968c,18)
    b.box(1.578*s,-.627,-.348,.846,.031,.25,linen)
    b.box(1.578*s,-.644,-.348,.736,.012,.216,0x939c91)
    for(let z of [-.69,-.16,.851,1.363])b.box(x,-.173-.042*(z+.4),z,.051,.046,.096,steel)
    for(let x of [.892,1.37,1.95,2.65,3.04])b.box(x*s,-.501,1.603-.119*x,.058,.068,.314,0x686d60)
 }
 wing(root,U,b,D,'fin',vertical,1,0,0,0,.617)
 let t=new Batch()
 for(let s of [-1,1]){
    t.rod([s*.05,-.176,6.517],[s*.05,-.449,6.647],.019,0x4c5050)
    t.rod([s*.05,-.454,6.666],[s*.051,-.335,6.532],.016,steel)
 }
 t.oval(0,-.458,6.668,.046,.11,.11,0x1f2324,D?18:8)
 t.rod([-.068,-.458,6.668],[.068,-.458,6.668],.064,steel,D?15:7)
 t.build(root,'tailwheel',gearMat,[0,-.204,6.534])
}
export function kate(id='kate'){
 let D=id!=='katel',root=new THREE.Group(),b=new Batch(),g=new Batch(),groups=propGroups(root,D),U=liveries(D)
 root.name=id;root.userData.eye=[0,.801,-.431]
 let casing=new Batch()
 engine(root,D,casing,0,0,-2.64,.719,1.613,0x252d34,'Main',groups,'kate')
 // Short, rounded Sakae cowling and open cowl-flap ring.
 for(let j=2;j<casing.p.length;j+=3)if(casing.p[j]>-2.516)casing.p[j]=-2.516+(casing.p[j]+2.516)*.759
 if(D){
   for(let k=0;k<19;k++){
      let p=(v,d,r)=>[sin(v)*r,cos(v)*r,d],a=k*TAU/19
      casing.rod(p(a,-1.903,.723),p(a,-1.548,.744),.0065,0x131618,5)
      casing.oval(...p(a,-1.956,.719),.009,.009,.009,steel,6)
   }
   casing.oval(0,-.671,-2.131,.18,.146,.32,0x2b3536,18)
   casing.oval(0,-.695,-2.382,.143,.081,.077,0x111716,14)
   for(let k of [-1,1])casing.rod([k*.087,.712,-2.158],[k*.156,.704,-1.563],.006,linen)
 }
 casing.build(root,'sakaeCowling',powder)
 fuselage(b,U,D,g);panelAndCrew(root,b,D,g);details(root,D,b,U);torpedo(root,b,D)
 b.build(root,'airframe',U.mat);g.build(root,'canopy',glassMat,[0,0,0],false)
 return root
}

