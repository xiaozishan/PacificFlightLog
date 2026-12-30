// From TenGo: node work/packYamatoGuns.cjs [--views] [--verify-old] [--dry]
// No write path exists for the original film mesh or its textures.
const browser=require('./test.cjs'),esbuild=require('esbuild'),fs=require('node:fs'),path=require('node:path');
const dir='Unity/Assets/StreamingAssets/',args=new Set(process.argv.slice(2));
const files=new Map();
function sendBinary(file,data,str,append=false){
 if(!/^yamato(helm)?(\.json|\.bin|_[012]\.png)$/.test(file))throw Error('Unexpected file '+file);
 const part=Buffer.from(data,str?'utf8':'base64');
 if(!append)files.set(file,[]);
 files.get(file).push(part);
}
function verifyAndWrite(){
 for(const [file,chunks] of files){
   const data=Buffer.concat(chunks);
   if(!file.startsWith('yamatohelm')){
     const old=fs.readFileSync(dir+file);
     if(!old.equals(data))throw Error('Static model differs: '+file);
     console.log('Byte-identical original',file,old.length);
     continue;
   }
   if(file.endsWith('.png')){
     const same=fs.readFileSync(dir+file.replace('helm','')).equals(data);
     console.log(file,same?'shares original texture data':'independent texture');
   }
   if(!args.has('--dry')){
     if(!fs.existsSync(dir+file)||!fs.readFileSync(dir+file).equals(data))fs.writeFileSync(dir+file,data);
   }
 }
}
// Runs in a fresh headless Chrome tab on a private Puppeteer debugging port.
async function build(T,yamato,storeModel,verifyOld){
 if(verifyOld)await storeModel(yamato(),'yamato');
 const ship=yamato(true),deg=Math.PI/180;
 ship.updateMatrixWorld(true);
 const roots=[];
 ship.traverse(r=>{if(/^Navy_\d+_\d+$/.test(r.name))roots.push(r)});
 const check=(valid,text)=>{if(!valid)throw Error(text)};
 const get=(o,name)=>{const n=o.children.find(v=>v.name===name);check(n,'Missing '+o.name+' / '+name);return n};
 const camera=get(ship,'NavyBridge');
 let tris=0,draws=0,muzzles=0,tipError=0,maxShiftError=0;
 ship.traverse(o=>{
   check(o.scale.equals(new T.Vector3(1,1,1)),'Scaled transform '+o.name);
   if(!o.isMesh)return;
   draws++;tris+=o.geometry.index.count/3;
   for(const attr of Object.values(o.geometry.attributes))
     check(attr.array.every(Number.isFinite),'Bad attribute '+o.name);
 });
 const mount=(cal,n)=>ship.getObjectByName('Navy_'+cal+'_'+n);
 const rigs=[];
 for(const [cal,count] of [[460,3],[155,2],[127,12],[25,52]])for(let n=1;n<=count;n++){
   const base=mount(cal,n),elev=get(base,'Elevation'),slide=get(elev,'Recoil');
   const tips=slide.children.filter(v=>v.name.startsWith('Muzzle'));
   const axis=cal===25?-base.rotation.y/deg:cal===127?(n<=6?-90:90):n===count?180:0;
   check(Math.abs(Math.sin((base.rotation.y+axis*deg)/2))<1e-6,'Yaw '+base.name);
   check(tips.length===(cal===127?2:cal===25&&n>50?1:3),'Muzzle count '+base.name);
   if(cal===25)check(n<=4?base.parent===mount(460,n<=2?2:3):base.parent===ship,'AA mounting '+n);
   for(const tip of tips){
     const near=[],v=new T.Vector3();
     for(const m of slide.children.filter(m=>m.isMesh)){
       const pos=m.geometry.getAttribute('position');
       for(let j=0;j<pos.count;j++){
         v.fromBufferAttribute(pos,j).sub(tip.position);
         if(Math.abs(v.z)<.03&&Math.hypot(v.x,v.y)<(cal===460?.48:.22))near.push(v.clone());
       }
     }
     check(near.length>=14&&Math.abs(Math.min(...near.map(u=>u.z)))<.00005,'No open crown '+base.name);
     const diameter=2*Math.min(...near.map(a=>Math.hypot(a.x,a.y)));
     tipError=Math.max(tipError,Math.abs(diameter-cal/1000));
     check(Math.abs(diameter-cal/1000)<.00005,'Calibre '+base.name);
     muzzles++;
   }
   const pose=(yaw,angle,kick)=>{
     base.rotation.y=-yaw*deg;
     elev.rotation.x=angle*deg;
     slide.position.z=kick;
     base.updateMatrixWorld(true);
   };
   const original=[axis,elev.rotation.x/deg,0];
   for(const [offset,angle,kick] of [[-34,3,.34],[0,0,.42],[47,cal===127?81:39,cal===460?1.43:.45]]){
     pose(axis+offset,angle,0);
     const a=tips.map(t=>t.getWorldPosition(new T.Vector3()));
     pose(axis+offset,angle,kick);
     tips.forEach((t,i)=>{
       const dir=new T.Vector3(0,0,-1).transformDirection(t.matrixWorld);
       const expected=new T.Vector3(Math.sin((axis+offset)*deg)*Math.cos(angle*deg),Math.sin(angle*deg),-Math.cos((axis+offset)*deg)*Math.cos(angle*deg)).transformDirection(base.parent.matrixWorld);
       check(dir.distanceTo(expected)<1e-7,'Local bore '+base.name);
       maxShiftError=Math.max(maxShiftError,a[i].sub(t.getWorldPosition(new T.Vector3())).distanceTo(dir.multiplyScalar(kick)));
     });
   }
   pose(...original);
   rigs.push({base,cal,n,elev,slide,tips,pose,original});
 }
 check(roots.length===69&&muzzles===191&&maxShiftError<1e-6,'Articulation');
 const floaters=['NavyRudder','NavyRudder2','NavyScrew1','NavyScrew2','NavyScrew3','NavyScrew4'].map(name=>get(ship,name));
 for(const part of floaters)check(part.children.some(n=>n.isMesh),'Empty '+part.name);
 ship.updateMatrixWorld(true);
 const ray=new T.Raycaster();
 for(const a of [-73,-45,0,45,73])for(const b of [-25,0,10]){
   ray.set(camera.position,new T.Vector3(Math.sin(a*deg)*Math.cos(b*deg),Math.sin(b*deg),-Math.cos(a*deg)*Math.cos(b*deg)));
   ray.far=1;
   check(!ray.intersectObject(ship,true).length,'Blocked bridge '+a+' '+b);
 }
 console.log(JSON.stringify({draws,tris,muzzles,tipError,maxShiftError,bridge:camera.position,initialElevations:rigs.map(r=>+r.original[1].toFixed(2))}));
 await storeModel(ship,'yamatohelm');
 window.test={T,ship,rigs,floaters,camera,deg};
}
(async()=>{
 const {b,p}=await browser();
 try{
   await p.exposeFunction('sendBinary',sendBinary);
   const code="import * as T from 'three'; import {yamato} from './yamato.js'; import {storeModel} from './pack.js'; window.build=verify=>("+build.toString()+")(T,yamato,storeModel,verify)";
   const r=await esbuild.build({stdin:{contents:code,resolveDir:path.resolve('src')},bundle:true,write:false,plugins:[{name:'localmodules',setup(builder){
     builder.onResolve({filter:/.*/},a=>({namespace:'own',path:a.path==='three'?path.resolve('node_modules/three/build/three.module.js'):path.resolve(a.resolveDir,a.path)}));
     builder.onLoad({filter:/.*/,namespace:'own'},a=>({contents:fs.readFileSync(a.path,'utf8'),resolveDir:path.dirname(a.path)}));
   }}]});
   await p.addScriptTag({content:r.outputFiles[0].text});
   await p.evaluate(verify=>window.build(verify),args.has('--verify-old'));
   verifyAndWrite();
   if(args.has('--views'))await views(p);
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});

async function views(p){
 await p.evaluate(()=>{
   const {T,ship,rigs,floaters,camera,deg}=window.test;
   const v=(x,y,z)=>new T.Vector3(x,y,z), scene=new T.Scene();
   const render=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true,powerPreference:'high-performance'});
   render.setSize(1440,810);render.setPixelRatio(1);
   render.shadowMap.enabled=true;render.shadowMap.type=T.PCFSoftShadowMap;
   const sun=new T.DirectionalLight(0xffe6cb,2.85);
   sun.position.set(87,96,-64);sun.castShadow=true;
   sun.shadow.mapSize.set(3072,3072);
   Object.assign(sun.shadow.camera,{left:-96,right:96,top:96,bottom:-96,near:1,far:350});
   sun.shadow.camera.updateProjectionMatrix();sun.shadow.bias=-.00008;sun.shadow.normalBias=.025;
   scene.add(ship,sun,sun.target,new T.HemisphereLight(0xe2efff,0xc3b9b0,1.48));
   const water=new T.Mesh(new T.PlaneGeometry(12000,12000),new T.MeshStandardMaterial({color:0x285975,metalness:.13,roughness:.4}));
   water.rotation.x=-Math.PI/2;water.receiveShadow=true;scene.add(water);
   scene.background=new T.Color(0xb5ccde);scene.fog=new T.FogExp2(0xc5d7df,.0021);
   const cam=new T.PerspectiveCamera(50,16/9,.08,7500);
   // Repose every free joint exactly as the game does. Never transform ship space geometry.
   window.take=(view)=>{
     for(const rig of rigs){
       const {pose,cal,n,original}=rig;
       pose(...original);
       if(['aimed','recoil','broadside','aft','close','high'].includes(view)){
         if(cal===460)pose(n===3?111:67,view==='high'?44:(n===1?14:19),view==='recoil'?1.43:0);
         else if(cal===155)pose(n===1?55:120,view==='high'?53:24,view==='recoil'?.64:0);
         else if(cal===25)pose(n<=4?(n%2?-66:66):original[0],view==='high'?78:27+8*(n%5),view==='recoil'?.095:0);
         else pose((n<=6?-1:1)*(68+13*(n%3)),view==='high'?79:24+5*(n%6),view==='recoil'?.42:0);
       }
     }
     for(const part of floaters)part.rotation.set(0,part.name.includes('Rudder')?-.49:0,part.name.includes('Screw')?.8:0);
     const presets={
       bridge:[camera.position.toArray(),[0,13,-48],56],
       aimed:[camera.position.toArray(),[0,13,-48],56],
       forward:[[26,20,-78],[0,10,-43],39],
       broadside:[[53,22,-70],[1,11,-36],37],
       close:[[27,17,-64],[3,9,-50],23],
       recoil:[[27,17,-64],[3,9,-50],23],
       aft:[[34,21,84],[0,12,57],34],
       high:[[47,16,-60],[3,13,-37],37],
       medium:[[27,21,8],[12,13,14],38],
       aa25:[[25,13,7],[18.69,9.47,5.39],30],
       screws:[[15,-11,136],[0,-7,112],36],
     };
     const [pos,target,fov]=presets[view];cam.position.set(...pos);cam.lookAt(...target);
     cam.fov=fov;cam.updateProjectionMatrix();
     water.visible=view!=='screws';sun.position.y=water.visible?96:-85;
     render.render(scene,cam);
     return render.domElement.toDataURL('image/png').split(',')[1];
   };
 });
 for(const view of ['bridge','aimed','forward','broadside','close','recoil','aft','high','medium','screws','aa25']){
   const img=Buffer.from(await p.evaluate(name=>window.take(name),view),'base64');
   fs.writeFileSync('work/yamaHelm-'+view+'.png',img);
 }
 console.log('Saved eleven test views to work/yamaHelm-*.png');
}
