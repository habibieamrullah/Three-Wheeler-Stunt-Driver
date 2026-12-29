"""Builds the app icon, feature graphic and framed screenshots.
Raw renders come from Unity: -executeMethod MadBajaj.EditorTools.ProjectSetup.AllAndStoreCapture"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops, ImageEnhance
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); RAW=R+'/Builds/StoreRaw/'; OUT=R+'/StoreListing/'; ICON=R+'/Assets/_Game/Art/Icon/'
FONT=R+'/Assets/_Game/Fonts/Bangers.ttf'; NAVY=(16,20,46)
def dilate(a,r):
    # round outline: blur then threshold with a soft edge
    b=a.filter(ImageFilter.GaussianBlur(r*.62)); return b.point(lambda v:max(0,min(255,int((v-22)*9))))
def sticker(im,white,navy):
    p=white+navy+8; c=Image.new('RGBA',(im.width+2*p,im.height+2*p)); c.paste(im,(p,p)); a=c.getchannel('A')
    o=Image.new('RGBA',c.size)
    for r,col in((white+navy,NAVY),(white,(255,255,255))):
        if r: o.paste(Image.new('RGBA',c.size,col+(255,)),(0,0),dilate(a,r))
    o.alpha_composite(c); return o
def car(name,h,white=0,navy=0,rot=0):
    im=Image.open(RAW+f'car_{name}.png'); im=im.rotate(rot,Image.BICUBIC,expand=True); im=im.crop(im.getchannel('A').getbbox())
    im=im.resize((int(im.width*h/im.height),h),Image.LANCZOS); rgb=ImageEnhance.Color(im.convert('RGB')).enhance(1.25); rgb=ImageEnhance.Contrast(rgb).enhance(1.1); rgb.putalpha(im.getchannel('A'))
    return sticker(rgb,white,navy)
def burst(n,cx,cy,rays=16):
    S=n; im=Image.new('RGB',(S,S)); g=Image.radial_gradient('L').resize((S*2,S*2)).crop((S-int(cx*S),S-int(cy*S),2*S-int(cx*S),2*S-int(cy*S)))
    im=Image.composite(Image.new('RGB',(S,S),(244,74,22)),Image.new('RGB',(S,S),(255,214,64)),g.point(lambda v:min(255,int(v*1.5))))
    m=Image.new('L',(S,S)); d=ImageDraw.Draw(m)
    for k in range(rays):
        a=2*math.pi*k/rays+.1; b=a+math.pi/rays; L=S*2; d.polygon([(cx*S,cy*S),(cx*S+L*math.cos(a),cy*S+L*math.sin(a)),(cx*S+L*math.cos(b),cy*S+L*math.sin(b))],fill=70)
    return Image.composite(Image.new('RGB',(S,S),(255,240,150)),im,m)
def text(s,size,fill,stroke,shadow=0,squeeze=1):
    f=ImageFont.truetype(FONT,size); b=f.getbbox(s,stroke_width=stroke); im=Image.new('RGBA',(b[2]-b[0]+20,b[3]-b[1]+20+shadow)); d=ImageDraw.Draw(im); o=(10-b[0],10-b[1])
    if shadow: d.text((o[0],o[1]+shadow),s,font=f,fill=NAVY,stroke_width=stroke,stroke_fill=NAVY)
    d.text(o,s,font=f,fill=fill,stroke_width=stroke,stroke_fill=NAVY); return im
def icons():
    N=2048; bg=burst(N,.5,.52); c=car('Blue_hero',1500,26,30)
    if c.width>1880: c=c.resize((1880,int(c.height*1880/c.width)),Image.LANCZOS)
    full=bg.convert('RGBA'); sh=Image.new('RGBA',(N,N)); sh.paste((90,20,0,150),((N-c.width)//2+20,(N-c.height)//2+60),c.getchannel('A')); full.alpha_composite(sh.filter(ImageFilter.GaussianBlur(30))); full.alpha_composite(c,((N-c.width)//2,(N-c.height)//2))
    full=full.convert('RGB'); full.resize((1024,1024),Image.LANCZOS).save(ICON+'Icon.png'); full.resize((512,512),Image.LANCZOS).save(OUT+'graphics/icon-512.png')
    burst(1024,.5,.5).resize((432,432),Image.LANCZOS).save(ICON+'IconBack.png')
    F=1296; s=.56*F/max(c.size); k=c.resize((int(c.width*s),int(c.height*s)),Image.LANCZOS); f=Image.new('RGBA',(F,F)); f.alpha_composite(k,((F-k.width)//2,(F-k.height)//2)); f.resize((432,432),Image.LANCZOS).save(ICON+'IconFore.png')
def glow(base,pts,col,r):
    g=Image.new('RGB',base.size); ImageDraw.Draw(g).polygon(pts,fill=col); return ImageChops.screen(base,g.filter(ImageFilter.GaussianBlur(r)))
def feature():
    S=2; W,H=1024*S,500*S; im=Image.open(RAW+'bg_L03_5.png').convert('RGB').resize((W,H),Image.LANCZOS); im=ImageEnhance.Color(im).enhance(1.35); im=ImageEnhance.Contrast(im).enhance(1.1)
    # speed lines from the vanishing point
    m=Image.new('L',(W,H)); d=ImageDraw.Draw(m); import random; random.seed(4)
    for _ in range(70):
        a=random.uniform(0,2*math.pi); r=random.uniform(560,900); w=random.uniform(.004,.013); p=lambda a,r:(W*.62+r*math.cos(a)*1.3,H*.5+r*math.sin(a)*.8); d.polygon([p(a,r),p(a-w,2600),p(a+w,2600)],fill=95)
    im=Image.composite(Image.new('RGB',(W,H),(255,245,220)),im,m)
    # dark side for the title
    g=Image.linear_gradient('L').rotate(90).resize((W,H)).point(lambda v:int(max(0,150-v*1.1))); g=ImageChops.lighter(g,ImageChops.invert(g).point(lambda v:0)); im=Image.composite(Image.new('RGB',(W,H),(44,16,74)),im,g)
    c=car('Blue_hero',int(H*.84),9,11,6); x,y=W-c.width-60,(H-c.height)//2-6
    im=im.convert('RGBA'); sh=Image.new('RGBA',(W,H)); sh.paste((30,5,40,170),(x+16,y+34),c.getchannel('A')); im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(22))); im.alpha_composite(c,(x,y))
    t=Image.new('RGBA',(1200,900)); a=text('MAD',330,(255,210,63),14,16); b=text('BAJAJ',430,(255,138,31),16,20); t.alpha_composite(a,(20,20)); t.alpha_composite(b,(20,a.height-10)); t=t.crop(t.getbbox()).rotate(4,Image.BICUBIC,expand=True)
    im.alpha_composite(t,(90,(H-t.height)//2)); im.convert('RGB').resize((1024,500),Image.LANCZOS).save(OUT+'graphics/feature-1024x500.png')
LANGS=('id','en')
def shots():
    import json; L=json.load(open(OUT+'screenshots.json',encoding='utf-8'))
    for lang in LANGS:
        for i,s in enumerate(L,1):
            im=Image.open(R+f'/Builds/Shots_{lang}/{s.get("file_"+lang,s["file"])}.png').convert('RGB').resize((1920,1080),Image.LANCZOS).convert('RGBA')
            if s.get(lang):
                t=text(s[lang],92,(255,210,63),9,9); t=t.rotate(2,Image.BICUBIC,expand=True); im.alpha_composite(t,((1920-t.width)//2,s.get('y',150)))
            im.convert('RGB').save(OUT+f'screenshots/{lang}/{i:02}.png')
if __name__=='__main__':
    for n in sys.argv[1:] or('icons','feature','shots'): globals()[n]()
