"""Hand-laid UV sheets, gold leaf transfers and seeded enamel wear in sRGB."""
import sys
from pathlib import Path
from math import sin, cos, pi, tau
import numpy as np
# Pillow is provided by the host interpreter on this workstation.
try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    sys.path.append(str(Path(sys.base_prefix)/'Lib/site-packages'))
    from PIL import Image, ImageDraw, ImageFont

SIZE=1024
PAD=6
tiles=dict(face=(0,0,432,552),dial=(432,0,336,336),side=(768,0,256,336),
           inside=(0,552,240,304),top=(240,552,240,224),velvet=(480,552,224,288),
           back=(704,552,320,304),shelf=(240,776,240,248),invoice=(0,856,240,168),
           letter=(480,840,224,184),floor=(704,856,320,168))
pigments=dict(green='345c50',edge='537468',front='345549',bronze='996136',brass='d59c48',
              gold='ffcf68',black='1d2022',iron='424145',rust='834527',lining='772939',
              felt='88283a',wood='4a2421',paper='d1b07b',wax='9d1621',steel='93918b',
              glass='e1e1e1')
for i,name in enumerate(pigments):
    tiles[name]=(432+74*(i%8),336+108*(i//8),74,108)
rng=np.random.default_rng(907)
leaf='#e5b760'
ochre='#ba8946'


def noise(w,h,scale):
    samples=rng.normal(size=(max(2,h//scale),max(2,w//scale))).astype('f')
    return np.asarray(Image.fromarray(samples).resize((w,h),Image.Resampling.BICUBIC))


def text(im,pos,msg,size,color=leaf,font='georgiab.ttf',angle=0):
    f=ImageFont.truetype(font,size)
    x,y,r,b=f.getbbox(msg)
    patch=Image.new('RGBA',(r-x+8,b-y+8))
    ImageDraw.Draw(patch).text((4-x,4-y),msg,color,font=f)
    patch=patch.rotate(angle,resample=Image.Resampling.BICUBIC,expand=True)
    im.paste(patch,(round(pos[0]-patch.width/2),round(pos[1]-patch.height/2)),patch)


def seal(im,x,y,s):
    """The winged keyhole is also the side casting's foundry stamp."""
    d=ImageDraw.Draw(im)
    def pt(a,b): return (round(x+a*s),round(y+b*s))
    for sign in (-1,1):
        for i in range(3):
            u,v=100-16*i,-20+13*i
            d.polygon([pt(sign*a,b) for a,b in [(24,8*i-10),(u-15,v+2),(u,v-4),
                       (u-10,v+7),(u-17,v+10),(25,8*i-4)]],ochre if i==1 else leaf)
    for r in (27,23):
        d.ellipse([pt(-r,-r),pt(r,r)],outline=leaf,width=max(1,int(s*2)))
    d.ellipse([pt(-16,-16),pt(16,10)],fill=leaf)
    d.polygon([pt(-10,3),pt(-7,15),pt(7,15),pt(10,3)],leaf)
    for a in (-7,7):
        d.ellipse([pt(a-5,-8),pt(a+5,1)],fill='#24362e')
    d.polygon([pt(0,0),pt(-3,6),pt(3,6)],'#24362e')
    for a in (-4,0,4):
        d.line([pt(a,10),pt(a,16)],'#24362e',max(1,int(s*2)))
    for a in (-1,1):
        d.polygon([pt(0,29*a),pt(5,34*a),pt(0,41*a),pt(-5,34*a)],leaf)


def decorate(k,im):
    d=ImageDraw.Draw(im)
    w,h=im.size
    cx,cy=w/2,h/2
    if k=='dial':
        # Space is mapped to a 150 mm round field. Text baselines follow the rim.
        for r,c,l in [(159,leaf,2),(96,ochre,1),(82,leaf,2)]:
            d.ellipse((cx-r,cy-r,cx+r,cy+r),outline=c,width=l)
        for i in range(100):
            a=tau*i/100
            def polar(r): return (cx+r*sin(a),cy-r*cos(a))
            major=i%10==0
            d.line([polar(133 if major else 138 if i%5==0 else 144),polar(155)],
                   '#fff3ba' if i%5 else '#ffcf58',5 if major else 3 if i%5==0 else 2)
            if major:
                text(im,polar(114),str(i),32,'#fff6ca','arialbd.ttf',-i*3.6)
            if i%5==0:
                x,y=polar(89)
                d.ellipse((x-2,y-2,x+2,y+2),fill=ochre)
    if k in ('face','side','inside','back','top'):
        for gap,l in [(8,2),(13,1)]:
            c=20
            pts=[(gap,c+gap),(c+gap,gap),(w-gap-c,gap),(w-gap,c+gap),
                 (w-gap,h-gap-c),(w-gap-c,h-gap),(c+gap,h-gap),(gap,h-gap-c)]
            d.line(pts+pts[:1],ochre,l)
        for sx in (-1,1):
            for sy in (-1,1):
                def corner(x,y): return (x if sx>0 else w-x,y if sy>0 else h-y)
                d.polygon([corner(*p) for p in [(19,39),(19,53),(25,39),(39,25),(53,19),(39,19)]],leaf)
                d.polygon([corner(*p) for p in [(23,23),(24,30),(30,24)]],leaf)
                for i in (0,1):
                    q=lambda u,v:corner(v,u) if i else corner(u,v)
                    d.line([q(47,24),q(68,24),q(72,20)],ochre)
        if k=='face':
            for j,c in enumerate('MOURNVALE'):
                t=(j-4)*.091
                text(im,(cx+329*sin(t),380-329*cos(t)),c,30,leaf,angle=-t*180/pi)
            text(im,(cx,84),'S A F E   W O R K S',12,leaf)
            for s in (-1,1):
                d.line([(cx+s*67,86),(cx+s*129,99)],ochre,2)
                for b in (143,154,165):
                    x=cx+s*b
                    d.polygon([(x-4,274),(x,268),(x+4,274),(x,280)],ochre)
            seal(im,cx,466,.86)
            for s in (-1,1):
                d.line([(cx+s*21,501),(cx+s*96,501)],ochre)
                d.polygon([(cx+s*92,501),(cx+s*101,497),(cx+s*110,501),(cx+s*101,505)],leaf)
        if k=='side':
            seal(im,cx,cy,.91)
        if k=='inside':
            seal(im,cx,cy,.78)
            text(im,(cx,cy+56),'Nº  0013',17,leaf)
    if k=='invoice':
        for y in range(49,h-10,13):
            d.line([(15,y),(w-15,y)],'#997859')
            for x in range(25,w-25,46):
                d.line([(x,y-6),(x+int(rng.integers(10,38)),y-6)],'#77583b',2)
        text(im,(cx,22),'ESTATE  LEDGER',18,'#553e33')
        text(im,(cx+26,cy+14),'OVERDUE',27,'#932921','arialbd.ttf',15)
    if k=='letter':
        for y in (0,h):
            d.line([(0,y),(cx,cy+8),(w,y)],'#815b42',3)
        text(im,(cx,cy-40),'M. V.',20,'#855a41')
    if k in ('shelf','velvet','floor'):
        d.rounded_rectangle((7,7,w-7,h-7),radius=10,outline='#b9734c',width=2)
        if k=='velvet':
            for a in range(-h,w+h,48):
                for b in (-1,1):
                    d.line([(a,0),(a+b*h,h)],'#5d1729',2)
                    d.line([(a+2,0),(a+2+b*h,h)],'#9e3745',1)
        else:
            for i in range(197):
                x,y=rng.integers(10,w-10),rng.integers(10,h-10)
                d.line([(x,y),(x+int(rng.integers(1,4)),y)],'#dfb68a')


def paint(key):
    _,_,w,h=tiles[key]
    w,h=w-2*PAD,h-2*PAD
    enamel=key in ('face','side','top','back','inside','green','edge','front')
    colour=dict(face='356454',side='325846',top='426854',back='345345',inside='324c43',
                dial='19191b',velvet='802539',shelf='8e3040',invoice='cfb785',
                letter='edd3a1',floor='8e3040').get(key,pigments.get(key))
    img=Image.new('RGB',(w,h),'#'+colour)
    decorate(key,img)
    pixels=np.array(img,dtype=float)
    y,x=np.mgrid[:h,:w]
    dist=np.minimum(np.minimum(x,w-x-1),np.minimum(y,h-y-1))
    fine=noise(w,h,1)
    blot=noise(w,h,6)+.65*noise(w,h,2)+.55*fine
    grain=noise(w,h,24)+.45*noise(w,h,10)+.5*blot
    if key=='glass':
        return pixels*(1-.35*y[:,:,None]/h)
    if key=='dial':
        return pixels+(fine*4+blot*3)[:,:,None]
    if enamel or key in ('iron','rust','bronze','brass','gold','steel'):
        # Fractured paint edges, iron exposed in the chips, oxide halos.
        loss=blot+.33*grain
        if key not in pigments:
            loss+=np.maximum(0,3.8-dist*.19)+1.4*(y/h)**5
            pixels*=np.clip(.95+.09*(1-y/h)-.33*(y/h)**6,.5,1.1)[:,:,None]
            scratches=Image.new('L',(w,h))
            pen=ImageDraw.Draw(scratches)
            for i in range(w//3):
                a,b=rng.integers(w),rng.integers(h)
                pen.line([(a,b),(a+int(rng.integers(-12,10)),b+int(rng.integers(2,7)))],int(rng.integers(30,200)))
            loss+=np.asarray(scratches)/55.
        if enamel:
            pixels[loss>3.1]=(112,57,32)
            pixels[loss>3.8]=(64,39,29)
            pixels[loss>4.65]=(142,124,96)
            pixels[loss>5.7]=(188,163,126)
            pixels[(loss>2.65)&(loss<=3.1)]*=.67
        else:
            pixels[loss>2.45]*=(.46,.42,.4)
            if key=='brass': pixels*=(.97,.92,.9)
        strength=.48 if key in ('green','edge','front','iron') else 1
        pixels+=((grain*9+blot*6)*strength)[:,:,None]
    else:
        pixels+=(grain*6+fine*6)[:,:,None]
    if key in pigments:
        # The second coordinate within a swatch encodes geometric occlusion.
        pixels*=(1-.60*y/(h-1))[:,:,None]
    return pixels


def atlas(shadows):
    rgb=np.zeros((SIZE,SIZE,3),dtype='u1')
    for key,(x,y,w,h) in tiles.items():
        tile=paint(key)
        if key in shadows:
            tile*=shadows[key][:,:,None]
        rgb[y:y+h,x:x+w]=np.pad(tile.clip(0,255).astype('u1'),((PAD,PAD),(PAD,PAD),(0,0)),mode='edge')
    return rgb
