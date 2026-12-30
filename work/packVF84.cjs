// Regenerate just the six exterior number areas for the hypothetical
// VF-84 110-124 lineup. Run from TenGo with node work/packVF84.cjs.
// The shipped F4U, its UVs and Armor.shader are only read here.
const fs=require('node:fs'),esbuild=require('esbuild'),browser=require('./test.cjs');
const data='Unity/Assets/StreamingAssets/', shaders='Unity/Assets/Resources/Shaders/';
const read=f=>fs.readFileSync(f,'utf8');
const local=read('src/aircraft.js')+[
 '\nwindow.vfPaint = id=>{',
 '  shapes.f4u.num=String(id);paintCache.clear();',
 '  const mat=painter(shapes.f4u);return [mat.map.image,mat.bumpMap.image];',
 '};'
].join('\n');
// All six origins are divisible by 8, so relief texels in the 1536px
// secondary map line up exactly with their corresponding albedo regions.
const rects=[
 [1784,2256,256,160,0,0], [1784,2856,256,160,256,0],
 [472,2304,128,96,0,160], [472,2872,128,96,128,160],
 [2512,3680,128,96,256,160], [3456,3680,128,96,384,160]
];
async function makeSheets(page){
 const path=require('node:path');
 const result=await esbuild.build({stdin:{contents:local,resolveDir:process.cwd()+'/src'},bundle:true,write:false,
  plugins:[{name:'source',setup(build){
   build.onResolve({filter:/.*/},a=>({namespace:'own',path:a.path==='three'?path.resolve('node_modules/three/build/three.module.js'):path.resolve(a.resolveDir,a.path)}));
   build.onLoad({filter:/.*/,namespace:'own'},a=>({contents:read(a.path),resolveDir:path.dirname(a.path)}));
  }}]});
 await page.addScriptTag({content:result.outputFiles[0].text});
 // Validate the shipped albedo itself. A change of texture layout or paint
 // script should fail the pack instead of silently moving numbers elsewhere.
 const originals=[0,1].map(i=>fs.readFileSync(data+'f4u_'+i+'.png').toString('base64'));
 return page.evaluate(async(rects,originals)=>{
  const make=(w,h)=>{
   const c=document.createElement('canvas');c.width=w;c.height=h;
   return c.getContext('2d',{willReadFrequently:true});
  };
  const png=c=>c.canvas.toDataURL('image/png').split(',')[1];
  const expected=[];
  for(let i=0;i<2;i++){
   const e=new Image();e.src='data:image/png;base64,'+originals[i];await e.decode();
   const c=make(e.width,e.height);c.drawImage(e,0,0);
   expected.push(c.getImageData(0,0,e.width,e.height).data);
   c.canvas.width=1;
  }
  const fields=[make(1024,1792),make(384,672)],board=make(3*272,5*168);
  const refs=[null,null];
  for(let n=110;n<=124;n++){
   const tex=window.vfPaint(n),ox=((n-111)&1)*512,oy=((n-111)>>1)*256;
   let altered=0;
   for(let i=0;i<2;i++){
    const src=tex[i],c=src.getContext('2d'),s=i?.375:1,k=src.width;
    const raster=c.getImageData(0,0,k,k),rgba=raster.data;
    const view=new Uint32Array(rgba.buffer);
    if(n===110){
     refs[i]=view;
     const disk=new Uint32Array(expected[i].buffer);
     let max=0,dd=0;
     for(let j=0;j<k*k;j++)if(disk[j]!==view[j]){
      dd++;
      for(let ch=0;ch<3;ch++)max=Math.max(max,Math.abs(rgba[4*j+ch]-expected[i][4*j+ch]));
     }
     console.log('Shipped vs replicated 110 map '+i+': '+dd+' differing texels, max channel error '+max);
    }else{
     let inside=0,all=0;
     // Chrome's GPU canvas renderer can differ by 1-2 LSB between successive
     // rasterisations. Keep original values in every such unchanged texel.
     const before=new Uint8ClampedArray(refs[i].buffer);
     const significant=(idx,lim=3)=>{
      if(view[idx]===refs[i][idx])return false;
      const j=idx*4;
      return Math.abs(rgba[j]-before[j])>lim||Math.abs(rgba[j+1]-before[j+1])>lim||Math.abs(rgba[j+2]-before[j+2])>lim;
     };
     for(let r=0;r<6;r++){
      let [x,y,w,h,u,v]=rects[r].map(t=>t*s);
      const dst=fields[i].createImageData(w,h);
      let diff=0,pad=1e6;
      for(let j=0;j<h;j++)for(let l=0;l<w;l++){
       let idx=(y+j)*k+x+l;
       const changed=significant(idx),base=changed?rgba:expected[i];
       for(let ch=0;ch<4;ch++)dst.data[(j*w+l)*4+ch]=base[idx*4+ch];
       if(changed&&significant(idx,8)){
        diff++;pad=Math.min(pad,l,j,w-1-l,h-1-j);
       }
      }
      fields[i].putImageData(dst,ox*s+u,oy*s+v);
      if(!i && (!diff||pad<11))throw Error('Number '+n+' region '+r+' invalid. Diff '+diff+' inset '+pad);
      inside+=diff;
     }
     for(let j=0;j<k*k;j++)if(significant(j,8))all++;
     if(all!==inside)throw Error('Atlas '+n+' has '+(all-inside)+' changes outside of saved area.');
     altered+=all;
    }
    if(i===0){
     board.drawImage(src,1784,2856,256,160,(n-110)%3*272,Math.floor((n-110)/3)*168,256,160);
    }
    src.width=1;
   }
   console.log(n+' : '+altered+' changed pixels inside six regions');
  }
  // R8 height map, bottom row first to match Texture2D.SetPixelData.
  const red=fields[1].getImageData(0,0,384,672).data;
  let bytes='';
  for(let y=671;y>=0;y--)for(let x=0;x<384;x++)bytes+=String.fromCharCode(red[4*(y*384+x)]);
  return [png(fields[0]),btoa(bytes),png(board)];
 },rects,originals);
}

// Derive the local variant from the current lighting shader so material,
// atmospheric scattering and shadow response match the rest of the aircraft.
function shader(){
 let txt=read(shaders+'Armor.shader');
 function replace(a,b){if(!txt.includes(a))throw Error('Missing shader anchor: '+a);txt=txt.replace(a,b)}
 replace('Shader "TenGo/Armor"', '// Generated by work/packVF84.cjs.\nShader "TenGo/VF84"');
 replace('Properties {','Properties {\n _VF84Paint("Tactical numbers",2D)="white"{} _VF84Height("Numeral relief",2D)="gray"{} _VF84Origin("Number tile",Vector)=(0,0,0,0)');
 replace(' float4 frag(v2f i',`
 sampler2D _VF84Paint, _VF84Height;
 float4 _VF84Origin;
 // Six locations in the original 4096x4096 paint layout. The 512x256 tile
 // consists of two flank markings, two cowl markings and two on the fin.
 // Explicit UV gradients preserve anisotropic filtering inside a patch.
 void vf84(float2 uv, inout float3 rgb, inout float relief){
    float2 p=float2(uv.x,1.-uv.y)*4096.;
    float2 dx=ddx(uv)*4096.,dy=ddy(uv)*4096.;
    bool tail=p.y>3336., cowl=p.x<1190., other=p.y>2635.;
    float2 origin=tail?float2(p.x<3048.?2512.:3456.,3680.):
                  cowl?float2(472.,other?2872.:2304.):float2(1784.,other?2856.:2256.);
    float2 cell=tail?float2(p.x<3048.?256.:384.,160.):
                cowl?float2(other?128.:0.,160.):float2(other?256.:0.,0.);
    float2 size=tail||cowl?float2(128.,96.):float2(256.,160.);
    float2 q=p-origin;
    float2 edge=min(q,size-q);
    float valid=smoothstep(3.,11.,min(edge.x,edge.y));
    // Before mip levels merge neighbouring glyphs the entire marking is
    // already subpixel. Fade out the difference at those distant levels.
    valid*=1.-smoothstep(16.,42.,min(length(dx),length(dy)));
    [branch] if(valid>0.){
       float2 scale=1./float2(1024.,1792.);
       float2 st=(_VF84Origin.xy+cell+q)*scale;
       st.y=1.-st.y;
       float3 col=tex2Dgrad(_VF84Paint,st,dx*scale,dy*scale).rgb;
       float h=tex2Dgrad(_VF84Height,st,dx*scale,dy*scale).r;
       rgb=lerp(rgb,col,valid);relief=lerp(relief,h,valid);
    }
 }
`+' float4 frag(v2f i');
 replace('float4 a=tex2D(_MainTex,i.uv)*_Tint*i.color;',`float4 a=tex2D(_MainTex,i.uv);
  float relief=tex2D(_Relief,i.uv).r;
  float3 rgb=a.rgb;
  vf84(i.uv,rgb,relief);
  a=float4(rgb,a.a)*_Tint*i.color;`);
 replace('float h=tex2D(_Relief,i.uv).r*_ReliefK;', 'float h=relief*_ReliefK;');
 return txt;
}
(async()=>{
 const source=shader();
 const {b,p}=await browser();
 try{
  const [paint,relief,sample]=await makeSheets(p);
  fs.writeFileSync(data+'VF84.png',Buffer.from(paint,'base64'));
  fs.writeFileSync(data+'VF84Height.bytes',Buffer.from(relief,'base64'));
  fs.writeFileSync('work/VF84-check.png',Buffer.from(sample,'base64'));
  fs.writeFileSync(shaders+'VF84.shader',source);
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
