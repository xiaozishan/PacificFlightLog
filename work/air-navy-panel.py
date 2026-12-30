"""Original dial artwork, rendered at double resolution into two shipboard atlases.

Run under TenGo/.venv with Pillow and NumPy. Produces only NavyPanel*.png.
The four lower cells hold painted steel, bronze, wood and non-slip mat samples.
Numbers and decorative sectors are in clockwise degrees from the lubber line.
"""
from pathlib import Path
from math import pi, cos, sin, radians
import functools
import numpy as np
from PIL import Image, ImageDraw, ImageFont

dest = Path(__file__).resolve().parents[1] / "Unity/Assets/StreamingAssets"
S=2
N=512
ink='#171e22'
carbon='#101514'
ivory='#eee2bb'
bone='#e1d7b7'
chrome='#dec79e'
red='#cd4b39'
burg='#a52a1a'
teal='#318b79'
@functools.lru_cache(None)
def font(name,sz):
    return ImageFont.truetype('C:/Windows/Fonts/'+name,sz*S)
def pt(x,y):
    return (int(S*x),int(S*y))
def point(a,r):
    return 256+r*sin(radians(a)),256-r*cos(radians(a))
def line(a,b,color,width=2):
    draw.line([pt(*a),pt(*b)],color,round(S*width))
def mark(a,r0,r1,c,w=2):
    line(point(a,r0),point(a,r1),c,w)
def ring(r,color,width=2,start=0,end=360):
    draw.arc([pt(256-r,256-r),pt(256+r,256+r)],start-90,end-90,fill=color,width=round(S*width))
def text(x,y,value,sz,color,angle=0,style='ARIALNB.TTF',stroke=0):
    if any(ord(c)>255 for c in value):
        style='msgothic.ttc'
    f=font(style,sz)
    if not angle:
        draw.text(pt(x,y),value,color,font=f,anchor='mm',stroke_width=round(stroke*S))
    else:
        side=round(S*(len(value)+1.5)*sz)
        layer=Image.new('RGBA',(side,side))
        ImageDraw.Draw(layer).text((side//2,side//2),value,color,font=f,anchor='mm',stroke_width=round(stroke*S))
        layer=layer.rotate(-angle,resample=Image.Resampling.BICUBIC)
        im.paste(layer,(int(x*S)-side//2,int(y*S)-side//2),layer)
def arcLabel(a,r,value,sz,color,stroke=0):
    text(*point(a,r),value,sz,color,a,stroke=stroke)
def anchor(x,y,col):
    line((x,y-13),(x,y+12),col,2.6)
    line((x-9,y-4),(x+9,y-4),col,2.2)
    draw.ellipse([pt(x-4,y-17),pt(x+4,y-9)],outline=col,width=3)
    draw.arc([pt(x-14,y-13),pt(x+14,y+12)],20,160,fill=col,width=4)
    for s in (-1,1):line((x+13*s,y+2),(x+8*s,y+3),col,2)
def rose():
    ring(230,ink,4)
    ring(185,ink,3)
    ring(129,ink,3)
    ring(124,ink,1)
    for i in range(360):
        mark(i,186 if not i%10 else 195 if not i%5 else 211,228,burg if i==0 else ink,3 if not i%10 else 1.7)
    for i in range(0,360,30):
        label=str(i)
        cardinal=['N','E','S','W']
        if not i%90:
            arcLabel(i,154,cardinal[i//90],42,burg if not i else ink)
        else:
            arcLabel(i,156,label,33,ink)
    for i in range(0,360,22):
        if i//22>=16:break
        a=i/22*22.5
        m=122 if not i%88 else 103 if not i%44 else 67
        for s in (-1,1):
            vs=[point(a,m),point(a+s*21,24),point(a,0)]
            draw.polygon([pt(*x) for x in vs],(burg if i==0 else ink) if s<0 else '#c4a66b',outline=ink,width=S)
    for r,c in ((18,ink),(14,ivory),(8,ink)):
        ring(r,c,r)
def dial(t,jp):
    if t==1:
        start,end,lo,hi,big,small=-150,150,-10,40,5,1
        label='速 力' if jp else 'SHIP SPEED'
        unit='節' if jp else 'KNOTS'
    elif t==2:
        start,end,lo,hi,big,small=-119,119,-35,35,5,1
        label='舵 角' if jp else 'RUDDER'
        unit='度' if jp else 'DEGREES'
    else:
        start,end,lo,hi,big,small=-142,142,-250,250,50,10
        label=(('左' if t==4 else '右')+' 舷 軸') if jp else ('PORT' if t==4 else 'STBD')
        unit='毎 分 回 轉' if jp else 'R.P.M.'
    def a(n):return start+(end-start)*(n-lo)/(hi-lo)
    ring(227,chrome,2)
    ring(220,'#a4382b',7,start,a(0)-2)
    ring(220,teal,7,a(0)+2,end)
    for i in range(lo,hi+1,small):
        bigmark=i%big==0
        mark(a(i),177 if bigmark else 192,208,ivory,5 if bigmark else 3)
        if bigmark:
            text(*point(a(i),149),str(abs(i)),36 if t<=2 else 31,'#ff8b67' if i<0 else ivory)
    ring(113,'#826e4c',2,start,end)
    text(256,182,label,28 if jp else 26,ivory,stroke=.38)
    text(256,330,unit,24 if jp else 23,ivory,stroke=.3)
    if t==2:
        text(119,359,'左' if jp else 'PORT',24,'#ff9471')
        text(393,359,'右' if jp else 'STBD',24,'#7ac4ac')
        text(256,399,'實 舵' if jp else 'ACTUAL',20,ivory)
        text(256,428,'令 舵' if jp else 'ORDER',20,'#ff7755')
    elif t==1:
        text(256,399,'對 水' if jp else 'LOG',18,bone)
        anchor(256,431,chrome)
    else:
        text(158,260,'後' if jp else 'A S',23,'#ff8060')
        text(354,260,'前' if jp else 'A H',23,'#75bda4')
        anchor(256,406,chrome)
def clock(jp):
    ring(226,ink,3)
    for i in range(60):
        mark(i*6,186 if i%5==0 else 201,221,ink,6 if i%5==0 else 2)
        if i%5==0:
            text(*point(i*6,156),str(i//5 or 12),51,ink,style='timesbd.ttf')
            text(*point(i*6,103),str(i//5+12 if i else 24),21,burg)
    anchor(256,190,ink)
    text(256,316,'艦 内 時' if jp else 'SHIP TIME',17,ink,stroke=.3)
def telegraph(index,jp):
    ring(227,ink,5)
    ring(220,ink,2)
    ring(188,ink,2)
    ring(89,ink,2)
    for a in range(-135,136,30):
        mark(a,89,220,ink,2.8)
    for i in range(-4,5):
        a=i*30
        c=burg if i<0 else ink
        if not i:
            arcLabel(0,150,'停' if jp else 'STOP',40 if jp else 31,burg,1)
            arcLabel(0,205,'0',18,ink)
            continue
        arcLabel(a,204,('後進' if i<0 else '前進') if jp else ('ASTERN' if i<0 else 'AHEAD'),21 if jp else 19,c,.5)
        if jp:
            word=['微速','半速','強速','全速'][abs(i)-1]
            for j,ch in enumerate(word):arcLabel(a,158-j*39,ch,32,c,.7)
        else:
            word=['SLOW','HALF','FULL','FLANK'][abs(i)-1]
            arcLabel(a,140,word,25,c)
    for a in [135,-135]:
        mark(a,89,227,ink,3)
    text(256,389,('左 舷' if index==6 else '右 舷') if jp else ('PORT' if index==6 else 'STBD'),34,ink,stroke=.7)
    text(256,424,'機 械 令' if jp else 'ENGINE',20,ink)
    anchor(256,322,ink)
def namePlates(t,jp):
    # Alternating countries use the same UV rectangles. Row numbers are
    # mapped to fleet indices by the plaque table in NavyBridge.Place.
    names=['大 和','矢 矧','磯 風','濱 風','雪 風','霞','初 霜','朝 霜','冬 月','涼 月',
           '花 月','榧','槇','志 賀','第百九十四號海防艦','赤 城','一Ａ型貨物船','艦 橋','艦 橋','艦 橋',
           '操 舵','機 關','砲 術','見 張']
    en=['BUNKER HILL','ESSEX','BATAAN','CABOT','HORNET  CV-12','HANCOCK',
        'BENNINGTON','BELLEAU WOOD','SAN JACINTO','YORKTOWN','INTREPID','LANGLEY',
        'THREADFIN','HACKLEBACK','HORNET  CV-8','WEST VIRGINIA','TENNESSEE',
        'MARYLAND','OKLAHOMA','NAVIGATION','HELM','ENGINE','GUNNERY','LOOKOUT']
    for i in range(6):
        index=(t-8)*6+i
        y=512/6*i
        label=(names if jp else en)[index]
        size=50 if jp else 53
        while font('msgothic.ttc' if jp else 'ARIALNB.TTF',size).getlength(label)>418*S:size-=1
        draw.rounded_rectangle([pt(6,y+4),pt(505,y+81)],radius=12,fill='#182323',outline=chrome,width=S*3)
        draw.rounded_rectangle([pt(13,y+10),pt(498,y+75)],radius=8,outline='#c4aa78',width=round(S*1.5))
        text(256,y+42.3,label,size,ivory,stroke=.85)
def material(t,rng):
    y,x=np.mgrid[0:N*S,0:N*S]/S
    u,v=x*2*pi/N,y*2*pi/N
    if t==15:
        # Rubber deck grating.
        dx=np.abs((x+16)%32-16)
        dy=np.abs((y+16)%32-16)
        d=np.maximum(dx,dy)
        v=np.clip((d-7)*.33,.06,.96)
        return np.stack([v,.92*v,.86*v],-1)
    if t==14:
        v=.76+.071*np.cos(v*32+2*np.cos(4*u+v))+.052*np.sin(v*94+4*np.sin(v*5+u*2))
        v+=.012*np.cos(328*v)
    elif t==13:
        v=.83+.046*np.sin(u*12+v*6)+.036*np.sin(u*6-v*8)+.016*np.sin(176*v)
        v+=rng.uniform(-.054,.054,(N*S,1))
    else:
        v=.92+.025*np.sin(u*6+v*5)+.023*np.cos(2*u-v*9)
    return np.stack([v,v,v],-1)
for jp in (True,False):
    sheet=Image.new('RGB',(N*4,N*4))
    rng=np.random.default_rng(19450407)
    for t in range(16):
        im=Image.new('RGB',(S*N,S*N),ivory if t in (0,3,6,7) else carbon)
        draw=ImageDraw.Draw(im)
        if t==0:rose()
        elif t in (1,2,4,5):dial(t,jp)
        elif t==3:clock(jp)
        elif t in (6,7):telegraph(t,jp)
        elif t<=11:namePlates(t,jp)
        img=np.array(im,dtype=np.float32) if t<12 else material(t,rng)*255
        if t<8:
            y,x=np.mgrid[-1:1:complex(S*N),-1:1:complex(S*N)]
            img*=np.clip(1-.04*x-.06*y-.39*(x*x+y*y)**12,.51,1.06)[:,:,None]
        img+=rng.normal(0,3.8 if t<12 else 6,(S*N,S*N,1))
        img=np.clip(img,0,255).astype(np.uint8)
        sheet.paste(Image.fromarray(img).resize((N,N),Image.Resampling.LANCZOS),(t%4*N,t//4*N))
    sheet.save(dest/('NavyPanel.png' if jp else 'NavyPanel_US.png'))
