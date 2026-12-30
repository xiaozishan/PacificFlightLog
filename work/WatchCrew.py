"""Bake lookout positions and short routes on the actual walking fields.
Run from TenGo with .venv/Scripts/python.exe work/WatchCrew.py after DeckPath.
The posted sailor stays to the side of the spawn camera and outside its chase
boom. Sample the floor and overhead clearance at every step along a patrol.
"""
from DeckPath import assets,ships,read,cv,sub,cvl
import numpy as np
import zlib,struct,math

def maps():
    b=zlib.decompress((assets/'DeckPath.bin').read_bytes(),-15)
    magic,n,s=struct.unpack_from('<4sif',b)
    assert magic==b'DPW1' and n==len(ships) and s==.125
    k=12; out=[]
    for i in range(n):
        w,d=struct.unpack_from('<HH',b,k);k+=4
        if w==0:
            out.append(out[d]);continue
        x,z,X,Y,Z,yaw=struct.unpack_from('<ffffff',b,k);k+=24
        H=np.frombuffer(b,'<u2',count=w*d,offset=k).reshape(d,w)*.001;k+=2*w*d
        gap=np.frombuffer(b,'i1',count=w*d,offset=k).reshape(d,w);k+=w*d
        out.append((x,z,np.array([X,Y,Z]),yaw,H,gap))
    assert k==len(b)
    return out

def cut(t,p,q):
    """Binary sight test, restricted to the observer's bounding box."""
    t=t[((t.max(1)>=np.minimum(p,q))&(t.min(1)<=np.maximum(p,q))).all(1)]
    if not len(t):return False
    a=t[:,0];e=t[:,1]-a;f=t[:,2]-a;u=q-p
    N=np.cross(u,f);den=(N*e).sum(1)
    with np.errstate(divide='ignore',invalid='ignore'):
        x=((p-a)*N).sum(1)/den
        s=np.cross(p-a,e)
        y=(u*s).sum(1)/den;d=(f*s).sum(1)/den
        return ((x>=0)&(y>=0)&(x+y<=1)&(d>.005)&(d<.995)).any()

def places(h,field):
    if h==10:return []
    x,z,start,yaw,H,gap=field
    v=np.deg2rad(yaw)
    j,i=np.indices(gap.shape)
    X=x+i/8;Z=z+j/8
    dx=X-start[0];dz=Z-start[2]
    fore=math.sin(v)*dx+math.cos(v)*dz
    side=math.cos(v)*dx-math.sin(v)*dz
    d=np.hypot(dx,dz)
    free=(gap>=8)&(d>=2.05)&(((fore<0)&((fore< -8)|(np.abs(side)>1.2)))|((fore>=0)&(np.abs(side)>.82)))
    if h in cv:
        # Leave the take-off corridor visible as well as physically clear.
        free&=(side<0)|(fore<0)|(abs(side)>1.58*fore+1.5)
    span=free.sum()/64
    count=1 if h in sub or h in {27,28} else 5 if h in {0,30,32,33,34,35} or (h in cv and h not in cvl and h!=29) else 4 if h in cv or h==31 or h==1 else 3 if span>49 else 2
    rng=np.random.default_rng(867+h)
    wait=np.maximum(42-gap.astype(float),0)/27
    view=np.rad2deg(np.arctan2(abs(side),fore))
    target=4.33+rng.uniform(-.55,.55)
    score=(fore-target)**2+(.84*(abs(side)-2.24))**2+wait+np.maximum(17-view,0)**2+np.maximum(view-46,0)**2*.07
    score+=np.where(side<0,0,.55)
    p,ix,_,_=read(h)
    mesh=p[ix]
    eye=start+[0,1.627,0]
    hull=mesh[((mesh.max(1)>=eye-[12,2,12])&(mesh.min(1)<=eye+[12,2,12])).all(1)]
    candidates=np.argsort(np.where(free,score,np.inf),axis=None)
    def xyz(j,i):return np.array([X[j,i],H[j,i],Z[j,i]])
    queue=[]
    def reserve(j,i,j2,i2,kind):
        nonlocal free
        a,b=xyz(j,i),xyz(j2,i2)
        if h in cv:
            aim=rng.uniform(-133,-93) if len(queue)%2==0 else rng.uniform(-159,-116)
        else:
            aim=(1 if a[0]>0 else -1)*rng.uniform(58,128)
        queue.append((kind,a,b,aim))
        dist=np.hypot(np.maximum(0,np.maximum(min(a[0],b[0])-X,X-max(a[0],b[0]))),
                      np.maximum(0,np.maximum(min(a[2],b[2])-Z,Z-max(a[2],b[2]))))
        free&=dist>1.81
    for n in candidates:
        J,I=np.unravel_index(n,gap.shape)
        if not free[J,I]:break
        point=xyz(J,I)
        if cut(hull,eye,point+[0,1.46,0]) or cut(hull,eye,point+[0,.95,0]):continue
        reserve(J,I,J,I,0)
        print(f'{h:2d} {ships[h]:12s}  {view[J,I]:4.0f} deg, {d[J,I]:4.1f}m',end='')
        break
    assert queue, ('no visible station',h,free.sum(),gap.max())
    # Choose straight patrols on the ship axes. A minimum along the whole
    # route (including both endpoints) guarantees continuous bilinear clearance.
    for n in range(1,count):
        target=(10,16,27,42)[n-1] if n%2 else -10-np.floor(rng.uniform(0,5))
        if h in {0,31,32,33,34,35} and n==3:target=12
        cost=(.52*(fore-target))**2+(abs(side)-3.8)**2*.2+wait*2
        if n in (1,3):
            choices=[]
            for length in (48,36,24,18):
                for axis in (0,1):
                    if gap.shape[axis]<=length:continue
                    good=np.lib.stride_tricks.sliding_window_view(free,length+1,axis=axis).all(-1)
                    if not good.any():continue
                    js,ii=np.where(good)
                    j2=js+length*(axis==0);i2=ii+length*(axis==1)
                    cj=(js+j2)//2;ci=(ii+i2)//2
                    c=cost[cj,ci]+wait[js,ii]+wait[j2,i2]-length*.49
                    k=np.argmin(c)
                    choices.append((c[k],js[k],ii[k],j2[k],i2[k]))
            if choices:
                _,J,I,j2,i2=min(choices);reserve(J,I,j2,i2,1);continue
        if not free.any():break
        J,I=np.unravel_index(np.argmin(np.where(free,cost,np.inf)),gap.shape)
        reserve(J,I,J,I,2)
    print('  '+', '.join('%.2f/%.2f'%(a[0],a[2])+('~%.1fm'%np.linalg.norm(a-b) if kind==1 else '') for kind,a,b,y in queue))
    return queue

if __name__=='__main__':
    b=bytearray(struct.pack('<4si',b'WCR1',len(ships)))
    posts=routes=0
    for h,field in enumerate(maps()):
        x,z,start,yaw,H,gap=field
        points=places(h,field)
        b.extend(struct.pack('B',len(points)))
        for kind,a,c,theta in points:
            for pt in np.linspace(a,c,round(np.linalg.norm(c-a)*8)+1):
                ix=int(round((pt[0]-x)*8));iz=int(round((pt[2]-z)*8))
                assert gap[iz,ix]>=8 and np.linalg.norm(pt-start)>=2
            b.extend(struct.pack('<B7f',kind,*a,*c,theta))
            posts+=1;routes+=kind==1
    print(f'{posts} total posts, {routes} patrols, {len(b)} bytes')
    (assets/'WatchCrew.bin').write_bytes(b)

