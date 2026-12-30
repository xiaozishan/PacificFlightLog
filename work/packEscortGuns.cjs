// From TenGo/ use "node work/packEscortGuns.cjs [ids...] [--plates] [--check]".
// Every run creates its own ephemeral Chrome process and debugging port.
const fs=require('node:fs'),path=require('node:path'),build=require('esbuild'),browser=require('./test.cjs')
const main=['yahagi','isokaze','hamakaze','yukikaze','kasumi','hatsushimo','asashimo','fuyuzuki','suzutsuki']
const screen=['hanazuki','kaya','maki','shiga','cd194','threadfin','hackleback']
const args=process.argv.slice(2),pick=args.filter(i=>!i.startsWith('--'))
const ids=pick.length?pick:main.concat(screen),check=args.includes('--check'),plates=args.includes('--plates')
for(const id of ids)if(!main.includes(id)&&!screen.includes(id))throw Error('Unknown escort '+id)
const dir='Unity/Assets/StreamingAssets/',stage='work/esc-guns/'
fs.mkdirSync(stage,{recursive:true})
const source=`
import * as T from 'three'
import {escort} from './escorts.js'
import {screen as early} from './screen.js'
import {storeModel} from './pack.js'
let view,world,camera
function verify(root,id){
 const names=new Set(),counts={},positions=[],matrix=()=>new T.Matrix4()
   const pos=new T.Vector3(),forward=new T.Vector3(0,0,-1)
 const eu=a=>a.toArray().map((x,i)=>+(x*(i===2?-1:1)).toFixed(5))
 const assert=(ok,reason)=>{if(!ok)throw Error(id+' '+reason)}
 root.updateMatrixWorld(true)
 const mounts=root.children.filter(c=>c.name.startsWith('Navy_'))
 assert(mounts.length&&root.getObjectByName('NavyRudder')&&root.getObjectByName('NavyScrew1')&&root.getObjectByName('NavyBridge'),'missing control nodes')
 let draws=0,tris=0
 root.traverse(o=>{
   assert(o.scale.distanceToSquared(new T.Vector3(1,1,1))===0,'bad node scale')
   if(!o.isMesh)return
   const g=o.geometry
   for(const a of Object.values(g.attributes))assert(a.array.every(Number.isFinite),'nonfinite vertex')
   assert(g.index.array.every(v=>v<g.attributes.position.count),'index overrun')
   draws++;tris+=g.index.count/3
 })
 for(const gun of mounts){
   assert(/^Navy_[0-9]+_[0-9]+$/.test(gun.name)&&!names.has(gun.name),'name '+gun.name)
   names.add(gun.name)
   const e=gun.children.find(t=>t.name==='Elevation'),r=e.children.find(t=>t.name==='Recoil')
   const muzzle=r.children.filter(t=>t.name.startsWith('Muzzle'))
   assert(muzzle.length&&r.children.some(m=>m.isMesh)&&gun.children.some(m=>m.isMesh),'geometry omitted '+gun.name)
   assert(Math.abs(e.quaternion.w-1)<1e-6&&r.position.lengthSq()===0,'pose origin')
   const mm=gun.name.split('_')[1],key=mm+'x'+muzzle.length
   counts[key]=(counts[key]||0)+1
   const loc=gun.position.clone(),start=gun.rotation.y
   positions.push({name:gun.name,pivot:eu(loc),azimuth:Math.round(-start*180/Math.PI*100)/100,
                   trunnion:eu(e.getWorldPosition(pos)),ports:muzzle.map(m=>eu(m.getWorldPosition(pos)))})
   for(let j=0;j<muzzle.length;j++){
     const m=muzzle[j],len=-m.position.z
     assert(m.name==='Muzzle'+(j+1)&&m.position.y===0&&len>0,'muzzle axis '+gun.name)
     assert(!j||m.position.x>muzzle[j-1].position.x,'tube order')
     // Each marker must sit on the bore centre of the actual muzzle ring.
     const ring=new T.Vector3(),seen=new Set();let n=0
     for(const mesh of r.children)if(mesh.isMesh){
       const p=mesh.geometry.getAttribute('position')
       for(let k=0;k<p.count;k++){
         pos.fromBufferAttribute(p,k)
         if(Math.abs(pos.z+len)<1e-4&&Math.hypot(pos.x-m.position.x,pos.y)<Math.min(.22,+mm*.00245)){
           const key=pos.x.toFixed(5)+'/'+pos.y.toFixed(5)
           if(!seen.has(key)){seen.add(key);ring.add(pos);n++}
         }
       }
     }
     assert(n>4&&ring.multiplyScalar(1/n).distanceTo(m.position)<.012,gun.name+' muzzle mismatch '+j+' '+n)
   }
   for(const [a,b,shift] of [[-.81,.24,.071],[1.32,.69,.015]]){
     gun.rotation.y=start+a;e.rotation.x=b;r.position.z=shift;gun.updateMatrixWorld(true)
     for(const m of muzzle){
       const far=m.getWorldPosition(new T.Vector3())
       const bore=e.localToWorld(new T.Vector3(m.position.x,0,0))
       const vector=far.sub(bore),axis=forward.clone().applyQuaternion(m.getWorldQuaternion(new T.Quaternion()))
       assert(Math.abs(axis.y-Math.sin(b))<1e-5&&vector.distanceTo(axis.multiplyScalar(-m.position.z-shift))<1e-4,'articulation '+gun.name)
     }
   }
   gun.rotation.y=start;e.rotation.x=0;r.position.z=0
 }
 root.updateMatrixWorld(true)
 const navigation={}
 for(const obj of root.children)if(obj.name.startsWith('Navy')&&!obj.name.startsWith('Navy_')){
   navigation[obj.name]=eu(obj.position)
   if(!obj.name.startsWith('NavyPeriscope'))continue
   const primary=obj.name==='NavyPeriscope',eye=obj.getObjectByName(primary?'NavyScopeEye':'NavyScopeEye2')
   const max=eye.getWorldPosition(pos).clone()
   obj.position.y-=primary?4.74:2.01
   const min=eye.getWorldPosition(pos).clone()
   assert(Math.abs(max.y-(primary?14.325:11.597))<1e-4&&min.y<9.61,'scope travel')
   obj.position.y+=primary?4.74:2.01
   navigation[eye.name]=eu(max)
 }
 return {id,counts,tris,draws,bridge:eu(root.getObjectByName('NavyBridge').position),navigation,positions}
}
async function photos(root,id){
 if(!view){
   view=new T.WebGLRenderer({antialias:true,preserveDrawingBuffer:true})
   view.setSize(1280,640);view.shadowMap.enabled=true;view.shadowMap.type=T.PCFSoftShadowMap
   view.toneMapping=T.ACESFilmicToneMapping;view.toneMappingExposure=1.12
   world=new T.Scene();world.background=new T.Color(0xafbec6)
   world.add(new T.HemisphereLight(0xeef4ff,0xafb0ad,1.94))
   const light=new T.DirectionalLight(0xfff6de,3.21)
   light.position.set(65,128,-94);light.castShadow=true;light.shadow.normalBias=.022;light.shadow.bias=-.00005
   light.shadow.mapSize.set(2048,2048);Object.assign(light.shadow.camera,{left:-100,right:100,top:100,bottom:-100,near:10,far:295})
   world.add(light)
 }
 world.add(root)
 const mounts=root.children.filter(o=>o.name.startsWith('Navy_'))
 const gun=mounts.find(t=>t.name.split('_')[1]!=='25')
 const focus=gun.position.clone().add(new T.Vector3(0,1.25,-.76))
 const sub=id==='threadfin'||id==='hackleback'
 const save=async(tag,from,target,fov)=>{
   camera=new T.PerspectiveCamera(fov,2,.025,515)
   camera.position.copy(from);camera.lookAt(target);view.render(world,camera)
   await window.savePlate(id+'-'+tag,view.domElement.toDataURL().split(',')[1])
 }
 const offset=new T.Vector3(...(sub?[8,5,-8]:[13.5,8.5,-14.8]))
 await save('zero',focus.clone().add(offset),focus,sub?34:48)
 const bridge=root.getObjectByName('NavyBridge').position.clone()
 await save('bridge',bridge,bridge.clone().add(new T.Vector3(0,-.18,-1)),62)
 if(sub){
   const mast=root.getObjectByName('NavyPeriscope'),aft=root.getObjectByName('NavyPeriscope2')
   const position=new T.Vector3(8,14,-15),look=new T.Vector3(0,10.67,-10.12)
   await save('scope',position,look,50)
   mast.position.y-=4.74;aft.position.y-=2.01
   await save('stowed',position,look,50)
   mast.position.y+=4.74;aft.position.y+=2.01
   await save('bow',new T.Vector3(6,-3.7,-50),new T.Vector3(0,-.47,-44),37)
   await save('stern',new T.Vector3(6,-4,50),new T.Vector3(0,-1.24,43),38)
 }
 for(const a of mounts){
   const e=a.getObjectByName('Elevation'),small=a.name.startsWith('Navy_25')
   a.rotation.y+=small?.25:(a.position.z<0?-.99:.99);e.rotation.x=small?.54:.38
   e.getObjectByName('Recoil').position.z=small?.047:.24
 }
 await save('action',focus.clone().add(offset),focus,sub?34:48)
 await save('fleet',new T.Vector3(root.userData.length*.69,root.userData.length*.26,-root.userData.length*.31),new T.Vector3(0,4,0),41)
 world.remove(root)
}
window.exportBoat=async (id,earlyShip,plates,check)=>{
  const boat=earlyShip?early(id):escort(id),result=verify(boat,id)
  if(!check)await storeModel(boat,id)
  if(plates)await photos(boat,id)
  boat.traverse(c=>{if(c.isMesh)c.geometry.dispose()})
  return result
}
`
;(async()=>{
 const {b,p}=await browser()
 try{
   const r=await build.build({stdin:{contents:source,resolveDir:path.resolve('src')},bundle:true,write:false,plugins:[{
    name:'project-modules',setup(bundler){
     bundler.onResolve({filter:/.*/},a=>({namespace:'project',path:a.path==='three'?path.resolve('node_modules/three/build/three.module.js'):path.resolve(a.resolveDir,a.path)}))
     bundler.onLoad({filter:/.*/,namespace:'project'},a=>({contents:fs.readFileSync(a.path,'utf8'),resolveDir:path.dirname(a.path)}))
    }}]})
   await p.exposeFunction('sendBinary',(file,data,str,append=false)=>{
      if(!/^\w+\.(json|bin|png)$/.test(file))throw Error('bad filename')
      ;(append?fs.appendFileSync:fs.writeFileSync)(stage+file,str?data:Buffer.from(data,'base64'))
   })
   await p.exposeFunction('savePlate',(file,s)=>fs.writeFileSync(stage+file+'.png',Buffer.from(s,'base64')))
   await p.addScriptTag({content:r.outputFiles[0].text})
   for(const id of ids){
     const info=await p.evaluate((...args)=>window.exportBoat(...args),id,screen.includes(id),plates,check)
     const {positions,navigation,...log}=info
     console.log(JSON.stringify(log))
     fs.writeFileSync(stage+id+'-controls.json',JSON.stringify(info,null,2))
     if(check)continue
     const json=JSON.parse(fs.readFileSync(stage+id+'.json','utf8')),bin=fs.readFileSync(stage+id+'.bin')
     if(bin.length!==json.parts.reduce((s,x)=>s+48*x.vc+x.sub.reduce((u,m)=>u+4*m.count,0),0))throw Error(id+' byte count')
     for(const name of [...json.textures.map((_,i)=>id+'_'+i+'.png'),id+'.bin',id+'.json']){
       const dest=dir+name
       if(!fs.existsSync(dest)||!fs.readFileSync(dest).equals(fs.readFileSync(stage+name)))fs.copyFileSync(stage+name,dest)
     }
   }
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
