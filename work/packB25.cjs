const fs=require('node:fs'),esbuild=require('esbuild'),browser=require('./test.cjs');
const args=['mitchell']; const mods={mitchell:['b25b','b25d','b25bl','b25dl'],aircraft:['f4u','tbm','sb2c','f4ul','tbml','sb2cl'],yamato:['yamato'],escorts:['yahagi','isokaze','hamakaze','yukikaze','kasumi','hatsushimo','asashimo','fuyuzuki','suzutsuki']};
mods.carriers=['hornet','hancock','bennington','essex','bunkerhill','yorktown','intrepid'];
mods.light=['belleauwood','sanjacinto','bataan','cabot','langley'];
mods.screen=['hanazuki','kaya','maki','threadfin','hackleback','shiga','cd194'];
mods.scouts=['hellcat','mariner'];mods.jake=['jake'];
(async()=>{const {b,p}=await browser();try{
 await p.exposeFunction('sendBinary',(file,data,str,append=false)=>{if(!/^\w+\.\w+$/.test(file))throw Error("bad filename");(append?fs.appendFileSync:fs.writeFileSync)('Unity/Assets/StreamingAssets/'+file,str?data:Buffer.from(data,'base64'));});
 for(const [mod,ids]of Object.entries(mods)){
  if((args.length&&!args.includes(mod))||!fs.existsSync('src/'+mod+'.js'))continue;
  const func={mitchell:'m.mitchell(id)',yamato:"m.yamato()",aircraft:"m.aircraft(id.replace(/l$/, ''),!id.endsWith('l'))",escorts:"m.escort(id)",light:"m.light(id)",carriers:"m.carrier(id)",screen:"m.screen(id)",scouts:"m.scout(id)",jake:"m.jake()"}[mod];
  const code="import * as m from './"+mod+".js';import {storeModel} from './pack.js';window.packModel=async id=>{let a="+func+";await storeModel(a,id)}";
  const path=require('node:path');
  const r=await esbuild.build({stdin:{contents:code,resolveDir:process.cwd()+'/src'},bundle:true,write:false,plugins:[{name:'localmodules',setup(build){
    build.onResolve({filter:/.*/},a=>({namespace:'own',path:a.path==='three'?path.resolve('node_modules/three/build/three.module.js'):a.path.startsWith('three/addons/')?path.resolve('node_modules/three/examples/jsm/'+a.path.substring(13)):path.resolve(a.resolveDir,a.path)}));
    build.onLoad({filter:/.*/,namespace:'own'},a=>({contents:fs.readFileSync(a.path,'utf8'),resolveDir:path.dirname(a.path)}));
  }}]});
  await p.addScriptTag({content:r.outputFiles[0].text});for(const id of ids)await p.evaluate(id=>window.packModel(id),id)
 }
}finally{await b.close()}})().catch(e=>{console.error(e);process.exitCode=1})


