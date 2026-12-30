import * as T from 'three'

// Capture recorded primitives in the original builders. Occlusion is baked on
// the intact hull first, then each span is transformed into its pivot's frame.
// This keeps texture projections, normals, colours and material slots intact.
export class NavalRig {
 constructor(batches,materials,eye,rod){
   this.materials=materials
   this.records=batches.map(batch=>({batch,ranges:[]}))
   this.parts=[];this.count={};this.rod=rod
   this.node('NavyBridge',eye)
 }
 node(name,point=[0,0,0],parent=null){
   const t=new T.Group();t.name=name;t.position.fromArray(point)
   if(parent)parent.add(t);else this.parts.push(t)
   return t
 }
 capture(node,draw){
   const marks=this.records.map(({batch:b})=>[(b.ps||b.p).length/3,(b.ix||b.ii).length])
   draw()
   this.records.forEach(({batch:b,ranges},k)=>{
     const [v,i]=marks[k],v1=(b.ps||b.p).length/3,i1=(b.ix||b.ii).length
     if(i1>i)ranges.push({node,v,i,v1,i1})
   })
 }
 screw(x,y,z,draw){
   this.count.screw=(this.count.screw||0)+1
   this.capture(this.node('NavyScrew'+this.count.screw,[x,y,z]),draw)
 }
 rudder(x,y,z,draw){
   this.count.rudder=(this.count.rudder||0)+1
   this.capture(this.node(this.count.rudder===1?'NavyRudder':'NavyRudder'+this.count.rudder,[x,y,z]),draw)
 }
 gun(mm,x,y,z,yaw,pivot,rise,lead=0){
   const slot=this.count[mm]=(this.count[mm]||0)+1
   const mount=this.node('Navy_'+mm+'_'+slot,[x,y,z]),e=this.node('Elevation',[0,pivot+rise*lead,-lead],mount)
   const recoil=this.node('Recoil',[0,0,0],e)
   mount.rotation.y=yaw;e.rotation.x=Math.atan(rise)
   const len=Math.hypot(1,rise),sn=Math.sin(yaw),cs=Math.cos(yaw)
   let tubes=0
   // Segments use projected longitudinal distance from the trunnion, with
   // physical bore length used for the marker. Parked poses retain their rake.
   const barrels=(offsets,segments)=>{
     this.capture(recoil,()=>{
       for(const side of offsets){
         const point=d=>[x+side*cs-d*sn,y+pivot+d*rise,z-side*sn-d*cs]
         for(const [color,d0,d1,...args] of segments)this.rod(color,point(d0),point(d1),...args)
         this.node('Muzzle'+(++tubes),[side,0,-len*(segments.at(-1)[2]-lead)],recoil)
       }
     })
   }
   return {mount,e,recoil,barrels,body:draw=>this.capture(mount,draw),tilt:draw=>this.capture(e,draw)}
 }
 extract(){
   for(const root of this.parts)root.updateMatrixWorld(true)
   this.records.forEach(({batch:b,ranges},slot)=>{
     if(!ranges.length)return
     const p=b.ps||b.p,n=b.ns,c=b.cs||b.c,u=b.uvs||b.u,ix=b.ix||b.ii
     let read=0,head=0,dv=0,di=0
     // Compact static geometry in place, one complete primitive at a time.
     const retain=(v,i)=>{
       if(dv){
         for(const attr of [p,c,n])if(attr)attr.copyWithin((read-dv)*3,read*3,v*3)
         u.copyWithin((read-dv)*2,read*2,v*2)
         for(let j=head;j<i;j++)ix[j-di]=ix[j]-dv
       }
     }
     for(const {node,v,i,v1,i1} of ranges){
       if(read>v||head>i)throw Error('Overlapping deck fittings: '+node.name)
       retain(v,i)
       const geom=new T.BufferGeometry()
       for(const [name,a,size] of [['position',p,3],['normal',n,3],['color',c,3],['uv',u,2]]){
         if(a)geom.setAttribute(name,new T.Float32BufferAttribute(a.slice(v*size,v1*size),size))
       }
       const faces=ix.slice(i,i1).map(k=>k-v)
       if(faces.some(k=>k<0||k>=v1-v))throw Error('Nonlocal deck face: '+node.name)
       geom.setIndex(faces)
       if(!n)geom.computeVertexNormals()
       geom.applyMatrix4(node.matrixWorld.clone().invert())
       const mesh=new T.Mesh(geom,this.materials[slot])
       mesh.castShadow=slot!==4;mesh.receiveShadow=true
       mesh.name=mesh.material.name||'Fitting';node.add(mesh)
       read=v1;head=i1;dv+=v1-v;di+=i1-i
     }
     retain(p.length/3,ix.length)
     for(const attr of [p,c,n])if(attr)attr.length-=dv*3
     u.length-=dv*2;ix.length-=di
   })
 }
 attach(ship){ship.add(...this.parts)}
}
