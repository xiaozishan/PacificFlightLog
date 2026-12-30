"""Build the two static distance levels from the shipped vessel meshes.
Use TenGo/.venv/Scripts/python.exe work/VoyageLod.py. No scene imports, downloads
or mesh dependencies. Works on the serialized part hierarchy, in Unity metres.
"""
import sys, struct, json, math, os, time
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw

root=Path(__file__).resolve().parents[1]
assets=root/'Unity/Assets/StreamingAssets'
out=root/'work'
ids='yamato yamatohelm yahagi isokaze hamakaze yukikaze kasumi hatsushimo asashimo fuyuzuki suzutsuki bunkerhill essex bataan cabot hornet hancock bennington belleauwood sanjacinto yorktown intrepid langley hanazuki kaya maki threadfin hackleback shiga cd194 cv8 akagi maru bb48 bb43 bb46 bb37'.split()
fd=set('bunkerhill essex bataan cabot hornet hancock bennington belleauwood sanjacinto yorktown intrepid langley cv8 akagi'.split())
def norm(x):
    return x / np.maximum((x*x).sum(-1,keepdims=True)**.5,1e-12)
def rotation(q):
    x,y,z,w=q
    return np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],
             [2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],
             [2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
def linear(v):
    return np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4)
def srgb(v):
    v=np.clip(v,0,1)
    return np.where(v<=.0031308,v*12.92,1.055*v**(1/2.4)-.055)
def tiles(img):
    # Sample a physically filtered source. Keep a second low-pass sample at
    # the boundary of the plating to suppress isolated rivets and seams.
    w,h=img.size
    return np.array(img.resize((max(8,w//8),max(8,h//8)),Image.Resampling.BOX).convert('RGB'),np.float32)/255
def sample(tex,uv):
    q=(uv*np.array([tex.shape[1],tex.shape[0]])-.5)
    i=np.floor(q).astype(np.int32); f=q-i
    a=np.clip(i,0,[tex.shape[1]-1,tex.shape[0]-1])
    b=np.clip(i+1,0,[tex.shape[1]-1,tex.shape[0]-1])
    return (tex[a[:,1],a[:,0]]*(1.-f[:,0:1])+tex[a[:,1],b[:,0]]*f[:,0:1])*(1.-f[:,1:2])+(tex[b[:,1],a[:,0]]*(1.-f[:,0:1])+tex[b[:,1],b[:,0]]*f[:,0:1])*f[:,1:2]
def read(ship):
    pkg=json.loads((assets/(ship+'.json')).read_text('utf8'))
    src=(assets/(ship+'.bin')).read_bytes()
    transforms=[];visible=[];pos=[];uv=[];col=[];faces=[];matidx=[];mips={};offset=0;base=0
    for part in pkg['parts']:
        parent=part['p']
        b=np.eye(4)
        b[:3,:3]=rotation(part['rot'])@np.diag(part['scale'])
        b[:3,3]=part['xyz']
        if parent>0:b=transforms[parent]@b
        transforms.append(b)
        visible.append(part['visible'] and (parent<=0 or visible[parent]))
        n=part['vc']
        if n<1:continue
        live=visible[-1] and not part['lines']
        data=np.frombuffer(src,'<f4',n*12,offset).reshape(n,12);offset+=48*n
        if live:
            xyz=(data[:,:3]@b[:3,:3].T+b[:3,3])*[1,1,-1]
            pos.append(xyz);uv.append(data[:,6:8]);col.append(data[:,8:11])
        for sub in part['sub']:
            count=sub['count'];indices=np.frombuffer(src,'<u4',count,offset);offset+=4*count
            if live:
                faces.append(indices.astype(np.int32).reshape(-1,3)[:,(0,2,1)]+base)
                matidx.append(np.full(count//3,sub['m'],np.int32))
        if live:base+=n
    if offset!=len(src):raise ValueError(ship+' byte count')
    p,u,c,ix,m=map(np.concatenate,(pos,uv,col,faces,matidx))
    colors=np.asarray(c,dtype=np.float32)
    for j,material in enumerate(pkg['materials']):
        v=np.unique(ix[m==j]);tex=material['tex']
        colors[v]*=np.array(material['rgb'])
        if tex<0:continue
        if tex not in mips:
            with Image.open(assets/(ship+'_'+str(tex)+'.png')) as im:mips[tex]=tiles(im)
        cfg=pkg['textures'][tex]
        rep=material['rep']
        t=u[v]*rep[:2]+rep[2:]
        if cfg['flip']:t[:,1]=1.-t[:,1]
        if cfg['wrap']:t%=1.
        val=sample(mips[tex],t)
        colors[v]*=val if cfg['linear'] else linear(val)
    return p,ix,m,colors,u,pkg,mips
def collapse(keys):
    u,ind=np.unique(keys,return_inverse=True)
    return ind,len(u)
def iid(k):
    # All vessel vertices are within 256m of the authoring origin.
    return ((k[:,0].astype(np.int64)+65536)<<36)+((k[:,1].astype(np.int64)+65536)<<18)+k[:,2]+65536
def mean(x,g,n,w=None):
    if w is None:w=np.ones(len(x))
    return np.stack([np.bincount(g,weights=x[:,j]*w,minlength=n) for j in range(x.shape[1])],axis=1)/np.maximum(1e-12,np.bincount(g,w,minlength=n)[:,None])
def extent(x,g,n):
    lo=np.full((n,x.shape[1]),1e10);hi=-lo
    np.minimum.at(lo,g,x);np.maximum.at(hi,g,x)
    return lo,hi
def components(p,ix,m):
    # Weld only coincident vertices of a material, to recover both the
    # indexed and faceted versions of a boiler, mast or turret as one part.
    tag=np.zeros(len(p),np.int64)
    tag[ix.reshape(-1)]=np.repeat(m,3)
    key=iid(np.rint(p*160).astype(np.int32))+(tag<<54)
    code,size=collapse(key)
    edges=code[ix]
    parent=np.arange(size,dtype=np.int32)
    for _ in range(28):
        g=parent[edges]
        lo=np.minimum(g[:,0],np.minimum(g[:,1],g[:,2]))
        hi=np.maximum(g[:,0],np.maximum(g[:,1],g[:,2]))
        moving=lo!=hi
        if not np.any(moving):break
        for j in range(3):np.minimum.at(parent,g[moving,j],lo[moving])
        for j in range(3):parent=parent[parent]
    own,count=collapse(parent[code])
    center=mean(p,own,count)
    q=p-center[own]
    cov=np.empty((count,3,3))
    for k in range(3):
        for j in range(k+1):
            cov[:,j,k]=cov[:,k,j]=np.bincount(own,weights=q[:,k]*q[:,j],minlength=count)
    _,axes=np.linalg.eigh(cov)
    axes[:,:,0]=np.cross(axes[:,:,1],axes[:,:,2])
    local=np.einsum('ij,ijk->ik',q,axes[own])
    lo,hi=extent(local,own,count)
    bounds=hi-lo
    center+=np.einsum('ijk,ik->ij',axes,(lo+hi)*.5)
    material=mean(tag[:,None],own,count)[:,0].round().astype(int)
    faces=own[ix[:,0]]
    return own,faces,count,axes,center,bounds,material

def report(ship):
    p,i,m,c,u,pkg,mips=read(ship)
    own,faces,count,axes,center,bounds,material=components(p,i,m)
    a,b,d=bounds.T
    print(ship, 'bounds', np.round(p.min(0),2),np.round(p.max(0),2),count,'components')
    for j,mat in enumerate(pkg['materials']):
        active=material==j
        print(j,mat['name'],np.sum(m==j),'triangles',np.sum(active),'components',np.sum(active&(b>.5)),np.sum(active&(b>1.5)),np.sum(active&(b>3)),np.sum(active&(d>8)),'wide',np.round(srgb(np.mean(c[np.unique(i[m==j])],axis=0))*255).astype(int))
        if '甲板' in mat['name'] or 'CVL_Wood'==mat['name']:
            v=np.unique(i[m==j]);print('deck bounds',np.round(p[v].min(0),1),np.round(p[v].max(0),1),np.round(u[v].min(0),3),np.round(u[v].max(0),3))
    return
if __name__=='__main__' and '--stats' in sys.argv:
    for s in sys.argv[2:]:report(s)

def hull_surface(ship,source,data,low,high,small):
    p,i,m,c,u,pkg,mips=source
    own,faces,count,axes,center,bounds,material,cavg=data
    shell=np.array([j['name'] in ('Outer strakes','水线和舰体涂装','赤城 吴海军工厂灰','CV8 斑驳海军蓝','CVL_Hull','Escort shell','Antifouling paint','货轮 风化舷板','水线与外板') for j in pkg['materials']])
    if ship in ('yamato','yamatohelm'):
        floor='Hinoki planks'
    elif ship.startswith('bb'):floor='柚木甲板'
    elif ship=='maru':floor='货轮 铅丹甲板'
    else:floor='Non-slip deck'
    floors=np.array([j['name']==floor for j in pkg['materials']])
    ext=high-low;L=np.ptp(p[:,2])
    core=shell[material]&(ext[:,2]>.61*L)&(ext[:,0]>.26*np.ptp(p[:,0]))
    deck=floors[material]&(ext[:,2]>.48*L)&(ext[:,0]>.26*np.ptp(p[:,0]))
    dark=False
    if not any(core):raise ValueError(ship+' principal shell not found')
    if any(deck):deckcolor=np.median(c[deck[own]],axis=0)
    else:deckcolor=np.median(c[core[own]&(p[:,1]>0)],axis=0)*.79
    mask=core[faces];body=i[mask];q=p[body]
    # Transverse stations use the outermost edge intersections on each
    # side. The waterline, chine, bulge, deck edge and keel remain joined.
    e=np.concatenate([body[:,[0,1]],body[:,[1,2]],body[:,[2,0]]])
    e=e[(p[e[:,1],2]-p[e[:,0],2])>1e-6]
    begin=p[e[:,0],2];end=p[e[:,1],2]
    steps=(16 if small else 30) if ship not in ('threadfin','hackleback') else (18 if small else 33)
    s=np.linspace(.006,np.pi-.006,steps+1)
    floorZ=np.min(q[:,:,2]);capZ=np.max(q[:,:,2]);zs=floorZ+(.5-.5*np.cos(s))*(capZ-floorZ)
    sections=[];tones=[];tops=[]
    for j,z in enumerate(zs):
        hit=(begin<=z)&(end>=z)
        if not hit.any():continue
        h=e[hit];alpha=((z-begin[hit])/(end[hit]-begin[hit]))[:,None]
        v=p[h[:,0]]*(1-alpha)+p[h[:,1]]*alpha
        color=c[h[:,0]]*(1-alpha)+c[h[:,1]]*alpha
        v[:,0]=abs(v[:,0])
        order=np.argsort(v[:,1]);v=v[order];color=color[order]
        hmin,hmax=np.min(v[:,1]),np.max(v[:,1])
        if hmax-hmin<.01:continue
        water=np.clip(-.04,hmin,hmax)
        # Condense the transverse profile. Preserve the dark antifouling
        # paint under the waterline rather than blending it up the ship.
        y=np.array([hmin,hmin*.43+water*.57,water,hmax]) if small else np.array([hmin,hmin*.7+water*.3,hmin*.27+water*.73,water,hmax*.43+water*.57,hmax*.84+water*.16,hmax])
        top=color[v[:,1]>.28*hmax]
        bottom=color[v[:,1]<min(-.2,hmin*.28)]
        abv=np.median(top if len(top) else color,axis=0)
        sub=np.median(bottom if len(bottom) else color,axis=0)
        X=np.interp(y,v[:,1],v[:,0]);X[0]=.001
        if ship in ('threadfin','hackleback'):
            y=np.array([hmin,hmin*.47+water*.53,water,hmax*.39+water*.61,hmax]) if small else np.array([hmin,hmin*.74,hmin*.43,hmin*.19,water,hmax*.33,hmax*.5,hmax])
            X=np.interp(y,v[:,1],v[:,0]);X[0]=.001
        # At the top of a cambered plate several hits may be identical in Y.
        X[-1]=max(X[-1],max(v[v[:,1]>=hmax-.025,0]))
        height=np.where(y>.005,1,0)
        C=np.array([sub if yy<water-.01 else abv*(.84 if yy<=water+.001 else 1.) for yy in y])
        sections.append(np.c_[X,y,np.full(len(y),z)])
        tones.append(C)
        tops.append(abv*.91 if ship in ('yamato','yamatohelm') and not -65<z<86 else deckcolor)
    Q=np.array(sections);C=np.array(tones)
    n,k,_=Q.shape
    # Duplicate the sheer line only for the hard normal and material break.
    left=Q*[-1,1,1]
    P=np.concatenate([left,Q[:,::-1],Q[:,-1:],left[:,-1:]],axis=1)
    dc=np.array(tops)[:,None,:]
    Ct=np.concatenate([C,C[:,::-1],dc,dc],axis=1)
    side=norm(np.cross(np.gradient(Q,axis=1),np.gradient(Q,axis=0)))
    side*=np.where(side[:,:,0:1]<0,-1,1)
    up=np.zeros_like(Q[:,-1:]);up[:,:,1]=1
    N=np.concatenate([side*[-1,1,1],side[:,::-1],up,up],axis=1)
    step=2*k+2;idx=np.arange(n*step).reshape(n,step)
    cols=np.r_[np.arange(k-1),np.arange(k,2*k-1),2*k]
    start=idx[:-1,cols].reshape(-1)
    faces=np.vstack([np.stack([start,start+1,start+step],axis=1),np.stack([start+step,start+1,start+step+1],axis=1)])
    return (P.reshape(-1,3),N.reshape(-1,3),Ct.reshape(-1,3),faces),core|deck

def line_marks(ship,p,i,m,c,u,pkg,mips,small):
    if ship not in fd:return None
    j=next(j for j,x in enumerate(pkg['materials']) if '甲板' in x['name'] or x['name']=='CVL_Wood')
    ids=np.unique(i[m==j])
    points=p[ids];st=u[ids];mat=np.linalg.lstsq(np.c_[st,np.ones(len(st))],points,rcond=None)[0]
    im=mips[pkg['materials'][j]['tex']]
    nx,ny=(26,128) if small else (48,320)
    src=Image.fromarray((im*255).astype('uint8'))
    pix=np.asarray(src.resize((nx,ny),Image.Resampling.BOX),float)/255
    light=pix.mean(-1)
    on=light>np.median(light)+( .149 if ship=='akagi' else .086 if small else .12 )
    if ship=='akagi':
        on|=(pix[:,:,0]-.142>pix[:,:,1])&(pix[:,:,1]<.314)
    # Bound the decal to the actual flight deck. Merge colour runs into
    # uninterrupted thin strips so they stay legible at carrier distances.
    zsorted=np.unique(np.round(points[:,2],2))
    port=[];star=[]
    for z in zsorted:
        cut=points[abs(points[:,2]-z)<.011,0]
        port.append(min(cut));star.append(max(cut))
    v=1-(np.arange(ny)+.5)/ny
    z=mat[2,2]+v*mat[1,2]
    x=mat[2,0]+(np.arange(nx)+.5)/nx*mat[0,0]
    on&=(z>min(zsorted))[:,None]&(z<max(zsorted))[:,None]
    on&=(x[None,:]>np.interp(z,zsorted,port)[:,None]+.1)&(x[None,:]<np.interp(z,zsorted,star)[:,None]-.1)
    parts=[]
    for y in range(ny):
        if not on[y].any():continue
        for x in np.flatnonzero(on[y]):
            if not on[y,x]:continue
            w=1
            while x+w<nx and on[y,x+w]:w+=1
            h=1
            while y+h<ny and on[y+h,x:x+w].all():h+=1
            on[y:y+h,x:x+w]=False
            if w*h<2 and small:continue
            corners=np.array([[x,y],[x+w,y],[x+w,y+h],[x,y+h]])/[nx,ny]
            corners[:,1]=1-corners[:,1]
            xyz=np.c_[corners,np.ones(4)]@mat
            xyz[:,1]=np.max(points[:,1])+.048
            parts.append((xyz,linear(np.mean(pix[y:y+h,x:x+w],axis=(0,1)))))
    if not parts:return None
    P=np.vstack([q for q,_ in parts]);N=np.zeros_like(P);N[:,1]=1
    C=np.repeat([q for _,q in parts],4,axis=0)
    I=np.vstack([np.array([[0,1,2],[0,2,3]],int)+j*4 for j in range(len(parts))])
    return P,N,C,I

def bars(data,selection,step):
    own,faces,count,axes,center,bounds,material,cavg=data
    sel=np.flatnonzero(selection)
    if not len(sel):return None
    a=axes[sel];t=center[sel];r=bounds[sel];k=len(sel)
    # Open triangular tubes for prominent poles and exposed barrels.
    base=np.arange(3)*np.pi*2/3
    circle=np.stack([np.cos(base),np.sin(base)],axis=1)
    side=np.einsum('nij,kj->nki',a[:,:,:2],circle)
    radius=np.maximum(.46*r[:,:2].mean(1),min(.128,step*.076))
    v=(a[:,:,2]*r[:,2,None]*.5)[:,None,:]
    start=t[:,None,:]+side*radius[:,None,None]
    P=np.concatenate([start-v,start+v],axis=1).reshape(-1,3)
    N=np.tile(side,(1,2,1)).reshape(-1,3)
    C=np.repeat(cavg[sel],6,axis=0)
    I=np.array([[0,1,3],[3,1,4],[1,2,4],[4,2,5],[2,0,5],[5,0,3]])
    return P,N,C,(I[None]+np.arange(k)[:,None,None]*6).reshape(-1,3)

def combine(pieces,lo,hi):
    at=0;P=[];N=[];C=[];I=[]
    for q in pieces:
        if q is None:continue
        p,n,c,ix=q
        P.append(p);N.append(n);C.append(c);I.append(ix+at);at+=len(p)
    p=np.clip(np.concatenate(P),lo,hi);n=norm(np.concatenate(N));c=np.clip(np.concatenate(C),0,1)
    ix=np.concatenate(I)
    a,b,d=p[ix].transpose(1,0,2)
    face=np.cross(b-a,d-a)
    reverse=(face*n[ix].sum(axis=1)).sum(axis=1)<0
    ix[reverse]=ix[reverse][:,[0,2,1]]
    used,inv=np.unique(ix,return_inverse=True)
    return p[used],n[used],c[used],inv.astype(np.uint16).reshape(-1,3)

def simplify(ship,source,data,small):
    p,ix,m,c,u,pkg,mips=source
    own,faces,count,axes,center,bounds,material,cavg=data
    dx,dy,dz=np.ptp(p,axis=0)
    reach=max(95,dz)
    step=reach/(53 if small else (123 if ship.startswith("yamato") else 145))
    a,b,d=bounds.T
    # For very thin or symmetrical shapes the two principal radii may
    # be equal. Sort the measured ranges before estimating visibility.
    a,b,d=np.sort(bounds,axis=1).T
    low,high=extent(p,own,count)
    y=center[:,1]; top=high[:,1]; bottom=low[:,1]
    A,B,D=p[ix].transpose(1,0,2)
    area0=np.cross(B-A,D-A)
    face_size=np.linalg.norm(area0,axis=1)*.5
    area=np.bincount(faces,weights=face_size,minlength=count)
    length=high-low
    hull=(length[:,2]>.46*dz)&(length[:,0]>.46*dx)&(area>dz*dx*.047)
    # Deck plates and hull strips share the same long-station lattice.
    # Preserve both edges of waterline colour changes.
    underwater=top<-.56
    score=(b+.2*a)*d
    solid=(area>.21*b*d)&(d>.66*step)&(b>.46*step)&(score>step*step*1.73)
    keep=solid&~underwater|hull
    pole=(d>step*2.7)&(b<step*.97)&(a>.015)&(d>4*b)&(area>.38*b*d)
    pole&=(b>step*.18)|((top>.64*dy)&(b>step*.052))
    pole&=(y>dy*.18)&(d<dz*.22)
    pole&=~hull
    # On the horizon a tall mast matters more than ten roof vents of
    # comparable area. Exclude horizontal safety rails and running rigging.
    thin=length[:,1]>dy*.24
    pole|=(top>dy*.68)&thin&(a>.013)&(b<step*1.1)&(d/b.clip(.001)>5)
    # Keep the long barrels, poles and derricks that define the silhouette.
    pole|=(b>.27)&(d>3*b)&(d>2.85)&(d<21)&(a>.47*b)&(abs(axes[:,2,2])>.93)&(y>dy*.106)
    pole|=(b>.056)&(d>2.6*b)&(length[:,1]>3.85)&(abs(axes[:,1,2])>.85)&(y>dy*.21)
    wire=(d>dz*.111)&(d>14*b)&(length[:,1]<d*.79)
    pole&=~wire;keep&=~wire
    if small:pole&=(y>np.max(p[:,1])*.52)|(b>step*.178)|(abs(axes[:,2,2])>.94)&(b>.48)&(a>.36)
    keep&=~pole
    corners=(length[:,0]>.53*dx)&(length[:,2]>.49*dz)&(np.bincount(faces,minlength=count)<148)
    keep|=corners
    shell,removed=hull_surface(ship,source,data,low,high,small)
    keep&=~removed
    use=keep[faces]
    I=ix[use];F=faces[use]
    # Merge only within connected parts. The low side of a thin deck
    # coalesces with the high side rather than with the hull immediately below.
    active=np.unique(I);g=own[active];q=p[active];k=len(active)
    sizes=step*np.array([1.,.79,1.14])*np.ones((k,3))
    cap=hull[g]
    sizes[cap]=reach/(np.array([26,22,12]) if small else np.array([60,55,30]))
    decktop=(bounds[g,0]<step*.67)&cap
    sizes[decktop,0]*=1.84;sizes[decktop,2]*=1.17
    sizes[decktop,1]*=2.5
    orig=corners[g]
    sizes[orig]=.021
    idx=np.rint((q-center[g])/sizes).astype(np.int64)
    idx[cap&~orig,2]=np.rint(q[cap&~orig,2]/sizes[cap&~orig,2]).astype(np.int64)
    # Exact large plates with a small source triangle count preserve deck edge
    # and island alignment. Tiny strips are pruned by the area criterion.
    code=((g.astype(np.int64)<<45)|((idx[:,0]+16384)<<30)|((idx[:,1]+16384)<<15)|(idx[:,2]+16384))
    code^=((q[:,1]<-.04)&cap).astype(np.int64)<<60
    remap,n=collapse(code)
    vertex=np.zeros(len(p),np.int32);vertex[active]=remap
    v=mean(q,remap,n)
    colors=mean(c[active],remap,n)
    faces1=vertex[I]
    keep=np.all(faces1!=faces1[:,[1,2,0]],axis=1)
    faces1=faces1[keep];F=F[keep]
    source_cross=area0[use][keep]
    ta,tb,tc=v[faces1].transpose(1,0,2)
    cross=np.cross(tb-ta,tc-ta)
    valid=np.sum(cross**2,axis=1)>(step*step*.008)**2
    if np.max(faces1)>=1<<20:raise ValueError('index overflow')
    fi=np.sort(faces1[valid].astype(np.int64),axis=1)
    token=(fi[:,0]<<40)|(fi[:,1]<<20)|fi[:,2]
    _,unique=np.unique(token,return_index=True)
    take=np.flatnonzero(valid)[unique]
    cells=faces1[take];fc=F[take]
    cross=cross[take];source_cross=source_cross[take]
    wrong=(cross*source_cross).sum(axis=1)<0
    cross[wrong]*=-1
    normals=norm(cross)
    # Split shading across hard edges. Keep shared surface normals on curved
    # hull plating but never average topsides into the horizontal deck.
    coded=np.round(normals*1.5).astype(np.int64)
    tag=(coded[:,0]+2)*25+(coded[:,1]+2)*5+coded[:,2]+2
    idx,npnt=collapse((cells.astype(np.int64)*256+tag[:,None]).reshape(-1))
    orig=np.zeros(npnt,np.int32);orig[idx]=cells.reshape(-1)
    p2=v[orig];c2=colors[orig]
    n2=norm(mean(np.repeat(normals,3,axis=0),idx,npnt))
    return combine([(p2,n2,c2,idx.reshape(-1,3)),shell,bars(data,pole,step),line_marks(ship,p,ix,m,c,u,pkg,mips,small)],p.min(0),p.max(0))

def process(ship):
    s=read(ship);p,i,m,c,*_=s
    comp=components(p,i,m);own,faces,n,*_=comp
    data=(*comp,mean(c,own,n))
    targets=[simplify(ship,s,data,small) for small in (False,True)]
    print(ship,len(i),*[str(len(x[0]))+'v/'+str(len(x[3]))+'t' for x in targets],flush=True)
    return s,targets
if __name__=='__main__' and '--try' in sys.argv:
    for s in sys.argv[2:]:process(s)

# Orthographic z-buffer used to check projected hull and bridge occupancy.
def render(p,ix,c,scale,center,oblique=False,width=418,height=148):
    aa=2;width*=aa;height*=aa
    direction=norm(np.array([.94,.29,.28]) if not oblique else np.array([.94,1.28,.24]))
    right=norm(np.cross(np.array([0,1,0]),direction))
    basis=np.array([right,np.cross(right,direction),direction])
    s=(p-center)@basis.T*(scale*aa)+[width/2,height/2,0]
    tri=s[ix]
    a,b,d=tri.transpose(1,0,2)
    area=(b[:,0]-a[:,0])*(d[:,1]-a[:,1])-(b[:,1]-a[:,1])*(d[:,0]-a[:,0])
    left=np.maximum(np.floor(tri.min(1)[:,:2]),[0,0]).astype(int)
    high=np.minimum(np.ceil(tri.max(1)[:,:2]),[width-1,height-1]).astype(int)
    right=high-left+1
    active=(abs(area)>.016)&np.all(right>0,axis=1)&(p[ix,1].max(axis=1)>0)
    v=right[:,0]*right[:,1]
    front=np.full((width*height),-1e10)
    ids=np.zeros((width*height),int)
    tri2=tri[:,1:]-a[:,None,:]
    for power in range(1,22):
        subset=np.flatnonzero(active&(v<=2**power)&(v>2**(power-1)))
        if not len(subset):continue
        for faces in np.array_split(subset,max(1,(2**power*len(subset))//1200000)):
            if not len(faces):continue
            local=np.arange(np.max(v[faces]))[None,:]
            px=left[faces,:1]+local%right[faces,:1]
            py=left[faces,1:2]+local//right[faces,:1]
            x,y=px+.5-a[faces,0:1],py+.5-a[faces,1:2]
            dx=tri2[faces,:,0];dy=tri2[faces,:,1]
            q=(x*dy[:,1:2]-y*dx[:,1:2])/area[faces,None]
            r=(y*dx[:,0:1]-x*dy[:,0:1])/area[faces,None]
            keep=(q>=0)&(r>=0)&(q+r<=1)&(py<=high[faces,1:2])
            index=(px+py*width)[keep]
            if not len(index):continue
            fid=faces[np.nonzero(keep)[0]]
            z=a[fid,2]+tri2[fid,0,2]*q[keep]+tri2[fid,1,2]*r[keep]
            np.maximum.at(front,index,z)
            closer=z>=front[index]
            ids[index[closer]]=fid[closer]
    eye=(front>-1e9)&(((np.arange(len(front))//width+.5-height*.5)*basis[1,1]+front*basis[2,1])/(scale*aa)+center[1]>=0)
    light=norm(np.array([.23,.75,-.62]))
    n=norm(np.cross(p[ix[:,1]]-p[ix[:,0]],p[ix[:,2]]-p[ix[:,0]]))
    n*=np.where(n@direction>0,1.,-1.)[:,None]
    mat=c[ix].mean(axis=1)
    col=srgb(mat*(.63+.75*np.clip(n@light,0,1)+.155*n[:,1])[:,None])*255
    panel=np.empty((len(eye),3));panel[:]=[183,202,213]
    panel[eye]=col[ids[eye]]
    return panel.reshape(height//aa,aa,width//aa,aa,3).mean((1,3)),eye.reshape(height//aa,aa,width//aa,aa).mean((1,3))
def verify(ships,angle):
    w,h=418,148
    panel=Image.new('RGB',(w*3,h*len(ships)+21),(16,27,38))
    ink=ImageDraw.Draw(panel)
    for j,tag in enumerate(['source','medium','horizon']):ink.text((j*w+6,3),tag,(248,246,220))
    for row,ship in enumerate(ships):
        s,targets=process(ship)
        p,i,m,c=s[:4]
        center=(p.min(0)+p.max(0))*.5;center[1]=max(p[:,1])*.43
        scale=w*.946/np.ptp(p[:,2])
        for j,(xyz,_,col,ix) in enumerate([(p,None,c,i)]+targets):
            pic,mask=render(xyz,ix,col,scale,center,angle,w,h)
            if j==0:
                orig=pic;source=mask
                label=ship
            else:
                iou=np.minimum(mask,source).sum()/np.maximum(mask,source).sum()
                sigma=(np.abs(pic-orig)*source[:,:,None]).sum()/max(1,3*source.sum())
                label='IoU %.3f    MAE %.2f'%(iou,sigma)
                print(' ',j,label,flush=True)
            panel.paste(Image.fromarray(np.uint8(pic)),(j*w,21+h*row))
            ink.text((j*w+5,25+h*row),label+'    '+str(len(ix)),(16,23,34))
    panel.save(out/('VoyageLod-'+('top' if angle else 'profile')+'.png'))
if __name__=='__main__' and sys.argv[1:2] in (['--profile'],['--top']):verify(sys.argv[2:],sys.argv[1]=='--top')

def encode(target,lo,hi):
    p,n,c,ix=target
    if len(p)>65534:raise ValueError('16-bit asset limit')
    if not np.isfinite(np.r_[p,n,c]).all():raise ValueError('bad vertex')
    if len(ix)==0 or ix.max()>=len(p):raise ValueError('bad index')
    # 12 bytes per vertex. Quantised local metres, signed normal, sRGB.
    # Mesh normals preserve hard edges and use no normal map or texture.
    packed=np.empty((len(p),12),dtype=np.uint8)
    packed[:,:6]=np.round(65535*(p-lo)/(hi-lo)).clip(0,65535).astype('<u2').view(np.uint8).reshape(len(p),6)
    packed[:,6:9]=np.round(n*127+128).clip(1,255).astype('uint8')
    packed[:,9:]=np.round(srgb(c)*255).astype('uint8')
    return struct.pack('<ii',len(p),ix.size)+packed.tobytes()+ix.astype('<u2').tobytes()
def export():
    data=bytearray(struct.pack('<ii',0x31444c56,len(ids)))
    lines=['id,original,medium,horizon']
    for ship in ids:
        s,targets=process(ship)
        p=s[0];lo=p.min(0);hi=p.max(0)
        key=ship.encode('ascii')
        data+=struct.pack('<i',len(key))+key+struct.pack('<6f',*lo,*hi)
        data+=encode(targets[0],lo,hi)+encode(targets[1],lo,hi)
        lines.append(','.join(map(str,(ship,len(s[1]),len(targets[0][-1]),len(targets[1][-1])))))
    (out/'VoyageLod-counts.csv').write_text('\n'.join(lines)+'\n','utf8')
    (assets/'VoyageLod.bin').write_bytes(data)
    print('Wrote',len(data),'bytes')
if __name__=='__main__' and len(sys.argv)==1:export()
