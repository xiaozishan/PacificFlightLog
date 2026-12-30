import * as T from "three";
// Raw mesh interchange. Keep natively animated parts as a hierarchy and bake
// texture transforms separately. Mirroring to Unity coordinates happens on read.
export async function storeModel(root,id){
 const parts=[],materials=[],textures=[],seen=new Map(),tm=new Map(),data=[];
 function tex(t) {
   if(!t?.image)return -1;
   if(tm.has(t.uuid))return tm.get(t.uuid);
   const n=textures.length;tm.set(t.uuid,n);
   let img=t.image;const c=document.createElement("canvas");c.width=img.width;c.height=img.height;
   let x=c.getContext("2d");if(img.data){const pixels=x.createImageData(c.width,c.height);pixels.data.set(img.data);x.putImageData(pixels,0,0)}else x.drawImage(img,0,0);
   let png=c.toDataURL("image/png").split(",")[1];
   textures.push({png,wrap:t.wrapS===T.RepeatWrapping,flip:t.flipY,linear:t.colorSpace!==T.SRGBColorSpace});
   return n;
 }
 function mat(m) {
   if(seen.has(m.uuid))return seen.get(m.uuid);
   let n=materials.length;seen.set(m.uuid,n);let t=m.map;
   materials.push({name:m.name||"",rgb:m.color?.toArray()||[1,1,1],opacity:m.opacity??1,emission:m.emissive?.clone().multiplyScalar(m.emissiveIntensity??1).toArray()||[0,0,0],unlit:!!m.isMeshBasicMaterial,rough:m.roughness??.65,metal:m.metalness??0,tex:tex(t),bump:tex(m.bumpMap||m.roughnessMap),bumpScale:m.bumpScale||.1,trans:!!m.transparent,cutoff:m.alphaTest??0,two:m.side===T.DoubleSide,rep:[t?.repeat?.x??1,t?.repeat?.y??1,t?.offset?.x??0,t?.offset?.y??0]});return n;
 }
 function add(o,p){
   const ni=parts.length, el={name:o.name||"",p,xyz:o.position.toArray(),rot:o.quaternion.toArray(),scale:o.scale.toArray(),visible:o.visible,sub:[],vc:0,lines:!!o.isLine};
   parts.push(el);
   if(o.isInstancedMesh){
     for(let i=0;i<o.count;i++){let a=new T.Mesh(o.geometry,o.material);o.getMatrixAt(i,a.matrix);a.matrix.decompose(a.position,a.quaternion,a.scale);add(a,ni)}
   }else if(o.isMesh||o.isLine){
     const g=o.geometry;if(!g.attributes.normal&&!o.isLine)g.computeVertexNormals();
     const a=g.attributes,pos=a.position,norm=a.normal,col=a.color,uv=a.uv,idx=g.index?.array;
     const N=el.vc=pos.count,V=new Float32Array(N*12);let k=0;
     for(let j=0;j<N;j++){
        V[k++]=pos.getX(j);V[k++]=pos.getY(j);V[k++]=pos.getZ(j);V[k++]=norm?.getX(j)||0;V[k++]=norm?.getY(j)||0;V[k++]=norm?.getZ(j)||0;
        V[k++]=uv?.getX(j)||0;V[k++]=uv?.getY(j)||0;V[k++]=col?.getX(j)??1;V[k++]=col?.getY(j)??1;V[k++]=col?.getZ(j)??1;V[k++]=col?.itemSize===4?col.getW(j):1;
     }
     data.push(V);
     const groups=Array.isArray(o.material)?g.groups:[{start:0,count:idx?.length??N,materialIndex:0}];
     for(const gr of groups){
        const m=Array.isArray(o.material)?o.material[gr.materialIndex]:o.material;
        const I=new Uint32Array(gr.count);for(let j=0;j<gr.count;j++)I[j]=idx?idx[gr.start+j]:gr.start+j;
        el.sub.push({m:mat(m),count:I.length});data.push(I);
     }
   }
   o.children.forEach(v=>add(v,ni));
 }
 add(root,-1);
 for(let i=0;i<textures.length;i++){await window.sendBinary(id+'_'+i+'.png',textures[i].png,false);delete textures[i].png}
 await window.sendBinary(id+'.json',JSON.stringify({parts,materials,textures}),true);
 let bytes=new Uint8Array(await new Blob(data).arrayBuffer());
 for(let i=0;i<bytes.length;i+=750000){
   let chunk=bytes.subarray(i,i+750000),b='';for(let j=0;j<chunk.length;j+=12000)b+=String.fromCharCode.apply(null,chunk.subarray(j,j+12000));
   await window.sendBinary(id+'.bin',btoa(b),false,i>0)
 }
 console.log(id+' '+parts.length+' parts / '+materials.length+' mats / '+textures.length+' tex / '+(bytes.length/1e6).toFixed(1)+'MB');
}
