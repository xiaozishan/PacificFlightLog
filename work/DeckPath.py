"""Bake ship-local deck walks from the model data used by Hangar.
Run from TenGo with .venv/Scripts/python.exe work/DeckPath.py.
Requires Python + numpy only. Lengths and heights are in Unity metres.
"""
import sys,struct,json,zlib,math
from pathlib import Path
from collections import deque
import numpy as np
root=Path(__file__).resolve().parents[1]
assets=root/'Unity/Assets/StreamingAssets'
ships=('yamatohelm yahagi isokaze hamakaze yukikaze kasumi hatsushimo asashimo fuyuzuki suzutsuki '
       'bunkerhill essex bataan cabot hornet hancock bennington belleauwood sanjacinto yorktown intrepid langley '
       'hanazuki kaya maki threadfin hackleback shiga cd194 cv8 akagi maru bb48 bb43 bb46 bb37').split()
cv=set(range(10,22))|{29,30}
cvl={12,13,17,18,21}
sub={25,26}

def basis(q):
    x,y,z,w=q
    return np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],
                     [2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],
                     [2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])

def read(h):
    key=ships[h]
    pkg=json.loads((assets/(key+'.json')).read_text('utf8'))
    src=(assets/(key+'.bin')).read_bytes()
    transforms=[];visible=[];pos=[];faces=[];matidx=[];offset=0;base=0
    for part in pkg['parts']:
        b=np.eye(4)
        b[:3,:3]=basis(part['rot'])@np.diag(part['scale'])
        b[:3,3]=part['xyz']
        parent=part['p']
        if parent>=0:b=transforms[parent]@b
        transforms.append(b)
        visible.append(part['visible'] and (parent<0 or visible[parent]))
        n=part['vc']
        if n<1:continue
        live=visible[-1] and not part['lines']
        data=np.frombuffer(src,'<f4',n*12,offset).reshape(n,12);offset+=48*n
        if live:pos.append((data[:,:3]@b[:3,:3].T+b[:3,3])*[1,1,-1])
        for group in part['sub']:
            count=group['count'];indices=np.frombuffer(src,'<u4',count,offset);offset+=4*count
            if live:
                faces.append(indices.astype(np.int32).reshape(-1,3)[:,(0,2,1)]+base)
                matidx.append(np.full(count//3,group['m'],np.int32))
        if live:base+=n
    assert offset==len(src)
    p,ix,m=map(np.concatenate,(pos,faces,matidx))
    return p,ix,m,[mat['name'] for mat in pkg['materials']]

def deckmaterial(h,mats):
    if h==0:return 2
    if h in cv or h>=31:return 2
    return mats.index('Non-slip deck')

def report(h):
    p,ix,m,mats=read(h)
    print(h,ships[h],end=': ')
    t=p[ix];n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    area=np.abs(n[:,1])*.5
    y=t[:,:,1].mean(axis=1)
    top=(np.abs(n[:,1])>.975*np.linalg.norm(n,axis=1))&(y>0)
    mat=deckmaterial(h,mats)
    for j in range(len(mats)):
        ok=top&(m==j)
        if area[ok].sum()<65 and j!=mat:continue
        bins=np.bincount(np.rint(y[ok]*20).astype(int),area[ok])
        print((' *' if j==mat else ' ')+str(j),int(area[ok].sum()),'m2',[(round(k*.05,2),int(bins[k])) for k in np.argsort(-bins)[:4]],end=';')
    tri=top&(m==mat)
    if np.any(tri):print(' X/Y/Z:',np.round(t[tri].min(axis=(0,1)),2),np.round(t[tri].max(axis=(0,1)),2))
    else:print()

if __name__=='__main__' and '--stats' in sys.argv:
    for i in map(int,sys.argv[2:]):report(i)
    sys.exit()


CELL=.125
def chunks(t,offset,width,height,expand):
    # Broad phase. Batch by projected cell count, rather than by triangles,
    # to keep memory bounded for both large deck slabs and chains of rivets.
    lo=t.min(axis=1)[:,(0,2)]-offset
    hi=t.max(axis=1)[:,(0,2)]-offset
    i0=np.maximum(0,np.ceil((lo-expand)/CELL-1e-5).astype('i4'))
    i1=np.minimum([width-1,height-1],np.floor((hi+expand)/CELL+1e-5).astype('i4'))
    d=np.maximum(0,i1-i0+1)
    runs=d[:,0]*d[:,1]
    total=np.cumsum(runs,dtype='i8')
    k=start=0
    while k<len(t):
        end=max(k+1,np.searchsorted(total,start+168000,side='right'))
        index=np.repeat(np.arange(k,end,dtype='i4'),runs[k:end])
        if len(index):
            s=np.arange(len(index),dtype='i4')+runs[index]-(total[index]-start)
            ix=s%d[index,0]+i0[index,0];iz=s//d[index,0]+i0[index,1]
            yield index,ix,iz
        k=end;start=total[k-1]

def raster(t,offset,width,height,deck=None):
    # Conservative XZ cell coverage plus the triangle's vertical interval
    # over that cell. Vertical walls and thin rails must cast obstacles too.
    solid=deck is not None
    r=CELL*.50001 if solid else 1e-7
    out=np.zeros((height,width),bool) if solid else np.full((height,width),-9.,'f4')
    a=t[:,0];e=t[:,1]-a;f=t[:,2]-a
    nx,ny,nz=np.cross(e,f).T
    inv=np.where(ny<0,-1.,1.)
    size=np.abs(ny)
    mxy=r*(abs(nx)+abs(nz))
    for j,ix,iz in chunks(t,offset,width,height,r):
        dx=ix*CELL+offset[0]-a[j,0]
        dz=iz*CELL+offset[1]-a[j,2]
        u=dz*f[j,0]-dx*f[j,2]
        v=dx*e[j,2]-dz*e[j,0]
        ok=(u*inv[j]>=-r*(abs(f[j,0])+abs(f[j,2]))-1e-8)
        ok&=v*inv[j]>=-r*(abs(e[j,0])+abs(e[j,2]))-1e-8
        ok&=(u+v)*inv[j]<=size[j]+r*(abs(f[j,0]-e[j,0])+abs(f[j,2]-e[j,2]))+1e-8
        if not np.any(ok):continue
        ix,iz,j,dx,dz=(v[ok] for v in (ix,iz,j,dx,dz))
        y=a[j,1]*size[j]-(dx*nx[j]+dz*nz[j])*inv[j]
        if not solid:
            np.maximum.at(out,(iz,ix),y/size[j])
        else:
            ground=deck[iz,ix]
            lower,upper=ground+.026,ground+2.26
            valid=(t[j,:,1].max(1)>=lower)&(t[j,:,1].min(1)<=upper)
            valid&=(y+mxy[j]>=size[j]*lower-1.e-7)&(y-mxy[j]<=size[j]*upper+1.e-7)
            out[iz[valid],ix[valid]]=True
    return out

def clearance(mask,steps):
    # Truncated octile distance. Eight-neighbour iteration retains smooth
    # gradients at the corners of vents, gun tubs and transverse bulkheads.
    q=np.where(mask,np.float32(steps+1),np.float32(0))
    for k in range(steps):
        p=np.pad(q,1)
        for dz,dx in ((0,1),(1,0),(1,2),(2,1),(0,0),(0,2),(2,0),(2,2)):
            n=p[dz:dz+q.shape[0],dx:dx+q.shape[1]]
            np.minimum(q,n+(1. if dx==1 or dz==1 else 1.414214),out=q)
    return q*CELL

def surface(h):
    p,ix,m,mats=read(h)
    t=p[ix];n=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    decks=(m==deckmaterial(h,mats))&(np.abs(n[:,1])>.977*np.linalg.norm(n,axis=1))&(t[:,:,1].min(1)>0)
    t0=t[decks]
    x0,y0,z0=t0.min((0,1));x1,y1,z1=t0.max((0,1))
    x0=max(-21,x0)
    x1=min(21,x1)
    if h in cv:x0=7.5
    offset=np.floor(np.array([x0,z0])/CELL)*CELL-2*CELL
    w,d=np.ceil((np.array([x1,z1])-offset)/CELL+3).astype('i4')
    deck=raster(t0,offset,w,d)
    ok=(t[:,:,1].max(1)>y0+.025)&(t[:,:,1].min(1)<y1+2.32)
    ok&=t[:,:,0].max(1)>x0-.5
    obstacle=raster(t[ok],offset,w,d,deck)
    visible=np.isfinite(deck)&(deck>0)
    border=np.zeros_like(visible)
    for axis in (0,1):
        jumps=np.abs(np.diff(deck,axis=axis))>.039
        if axis==0:border[:-1]|=jumps;border[1:]|=jumps
        else:border[:,:-1]|=jumps;border[:,1:]|=jumps
    x=offset[0]+np.arange(w)*CELL;z=offset[1]+np.arange(d)*CELL
    if h in cv:
        # Outside the wingtip line, clear of the carrier's aft parking spots.
        xmin=10.85 if h==29 else 8.85 if h in cvl else 9.12
        obstacle|=x[None,:]<xmin
        obstacle|=z[:,None]<-39
        if h==10:
            # Keep clear of the live crew and the handler's final walk.
            for u,v in ((10.07,21.2),(10.14,69.5),(12.61,111.93),(11.84,113.25),(11.14,114.58),(10.33,115.96),(9.9,116.63)):
                obstacle|=(x[None,:]-u)**2+(z[:,None]-v)**2<.77**2
    # Leave room for the rotating housings. The static meshes are covered
    # exactly above. The reserves also cover their other train bearings.
    if h not in cv:
        pkg=json.loads((assets/(ships[h]+'.json')).read_text('utf8'))
        transforms=[]
        for part in pkg['parts']:
            M=np.eye(4);M[:3,:3]=basis(part['rot'])@np.diag(part['scale']);M[:3,3]=part['xyz']
            if part['p']>=0:M=transforms[part['p']]@M
            transforms.append(M)
            if not part['name'].startswith('Navy_'):continue
            bore=int(part['name'].split('_')[1])
            u,yaw,v=M[:3,3]*[1,1,-1]
            r=10.85 if bore>=440 else 9.32 if bore>=300 else 4.65 if bore>=150 else 3.06 if bore>=100 else 1.82 if bore>=70 else 1.04
            if h in sub:r=min(r,1.87)
            if not x[0]-r<u<x[-1]+r or not z[0]-r<v<z[-1]+r:continue
            a,b=np.searchsorted(x,[u-r,u+r]);c,e=np.searchsorted(z,[v-r,v+r])
            footprint=(x[None,a:b]-u)**2+(z[c:e,None]-v)**2<r*r
            obstacle[c:e,a:b]|=footprint&(abs(deck[c:e,a:b]-yaw)<2.56)
    # Keep the explored patch on an exposed deck, away from the centre
    # of a bridge block even if there is a floor mesh inside it.
    if h in cv:obstacle|=z[:,None]<1
    elif h==0:obstacle|=(z[:,None]<23)|((x[None,:]<6)&(z[:,None]<65))
    elif h==1:obstacle|=z[:,None]<46
    elif 2<=h<=7:obstacle|=z[:,None]>-32
    elif h in (8,9,22):obstacle|=z[:,None]>-32
    elif h in (23,24):obstacle|=z[:,None]>-21
    elif h in sub:obstacle|=z[:,None]<17
    elif h in (27,28):obstacle|=z[:,None]>-9
    elif h==35:obstacle|=z[:,None]<45
    elif h>=31:obstacle|=z[:,None]<(12 if h==31 else 21)
    valid=visible&~border&~obstacle
    edge=clearance(visible&~border,7)
    wall=clearance(valid,13)
    gap=np.minimum(edge-.715,wall-.52)
    return x,z,deck,gap,wall


def groups(mask):
    # Link overlapping uninterrupted runs on adjacent rows. Four-connectivity
    # rules out slipping across a blocked corner via a diagonal neighbour.
    n,k=mask.shape
    rows,left=np.nonzero(np.diff(np.pad(mask.astype('b'),((0,0),(1,1))),axis=1)==1)
    _,right=np.nonzero(np.diff(np.pad(mask.astype('b'),((0,0),(1,1))),axis=1)==-1)
    parent=list(range(len(left)))
    def root(a):
        while parent[a]!=a:
            parent[a]=parent[parent[a]];a=parent[a]
        return a
    lo=0
    for i,y in enumerate(rows):
        while lo<i and rows[lo]<y-1:lo+=1
        j=lo
        while j<i and rows[j]==y-1:
            if left[i]<right[j] and right[i]>left[j]:parent[root(j)]=root(i)
            j+=1
    label=np.zeros(mask.shape,'i4')
    for i in range(len(rows)):label[rows[i],left[i]:right[i]]=1+root(i)
    count=np.bincount(label.reshape(-1));count[0]=0
    return label,[j for j in np.argsort(-count) if count[j]>0]

def describe(h):
    x,z,d,g,w=surface(h)
    label,order=groups(g>0)
    print(h,ships[h])
    for lab in order[:7]:
        y,i=np.nonzero(label==lab)
        print(' %4dm2 X%5.1f..%5.1f Z%6.1f..%6.1f Y%5.2f..%5.2f maxRad %4.2f'%(len(y)*CELL**2,x[i].min(),x[i].max(),z[y].min(),z[y].max(),d[y,i].min(),d[y,i].max(),w[y,i].max()))



def preferred(h):
    """Desired eye composition. Look across the bow run from starboard
    or down an open stretch of the weather deck towards the bridge."""
    if h in cv:
        if h in cvl:return 10.0,51,-150
        if h==29:return 11.83,67,-150
        if h==30:return 12.31,23,-127
        return 11.7,68,-150
    if h==0:return 10.3,72,-169
    if h==1:return 3.84,68,-169
    if h in (8,9,22):return 3.1,-51,-7
    if h in (23,24):return 2.37,-42,-6
    if h==6:return 1.9,-49,-5
    if 2<=h<=7:return 2,-51,-7
    if h in sub:return .87,26,-174
    if h==27:return 2,-28,-7
    if h==28:return 1.65,-24,-7
    if h==31:return 6.43,34,-169
    if h>=32:return 8.1,66,-169
    raise ValueError(h)

def choose(h):
    x,z,d,g,w=surface(h)
    labels,order=groups(g>=.014)
    if not order:raise ValueError('Empty region: '+ships[h])
    active=labels==order[0]
    j,i=np.nonzero(active)
    tx,tz,yaw=preferred(h)
    # Break ties by good headroom and camera clearance, avoiding edge points.
    cost=((x[i]-tx)*.89)**2+((z[j]-tz)*.32)**2+4.9*np.maximum(0,1.45-w[j,i])**2+11*np.maximum(0,.22-g[j,i])**2
    best=np.argmin(cost)
    spawn=np.array([x[i[best]],d[j[best],i[best]],z[j[best]]],dtype='f4')
    # Preserve negative samples around the rim for continuous sliding normals.
    g[(~active)&(g>0)]=-.07
    sl=np.s_[j.min()-2:j.max()+3,i.min()-2:i.max()+3]
    dz,dx=sl;X=x[dx];Z=z[dz]
    field=np.rint(g[sl]*200).clip(-127,127).astype('i1')
    height=np.rint(d[sl]*1000).astype('<i2')
    height[field<-42]=0
    assert field.size>0 and field.max()>=4 and np.count_nonzero(field>=4)>140
    assert np.all(height[field>=0]>0)
    return X,Z,height,field,spawn,yaw

def bake():
    data=bytearray(struct.pack('<4sIf',b'DPW1',len(ships),CELL))
    shared={}
    for h,key in enumerate(ships):
        x,z,d,g,p,yaw=choose(h)
        record=struct.pack('<HHffffff',len(x),len(z),x[0],z[0],*p,yaw)
        record+=d.tobytes()+g.tobytes()
        if record in shared:data+=struct.pack('<HH',0,shared[record])
        else:shared[record]=h;data+=record
        print('%02d %-12s %6.1f m2  at %7.3f %6.3f %7.3f  %4d deg   %4d x %d'%(h,key,np.count_nonzero(g>=3)*CELL**2,*p,yaw,len(x),len(z)))
    packed=zlib.compress(data,9)[2:-4] # raw deflate for System.IO.Compression
    assert zlib.decompress(packed,-15)==data
    print('Raw',len(data),'Deflated',len(packed))
    path=assets/'DeckPath.bin'
    path.write_bytes(packed)

if __name__=='__main__':bake()


