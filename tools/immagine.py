# Immagine originale di sfondo della schermata Partenza: curva di notte in lunga esposizione,
# calcolata in prospettiva (nessuna foto e nessun marchio). I semafori sono spenti: li accende l'app.
# Uso: python3 tools/immagine.py  (servono numpy e Pillow).
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
W,H=2400,1100; HZ=430; F=900; CAM=1.3
rng=np.random.default_rng(7)
def centre(z): return 0.0055*np.maximum(z-6,0)**1.65   # la strada piega a destra
def proj(x,y,z): return (W*0.56+F*x/z, HZ+F*(CAM-y)/z)
def layer(): return Image.new('RGB',(W,H))
def add(acc,img,blur,gain): acc+=np.asarray(img.filter(ImageFilter.GaussianBlur(blur)) if blur else img,np.float32)/255*gain
yy=np.linspace(0,1,H)[:,None]
sky=np.zeros((H,W,3),np.float32)
sky[:]=np.array([9,10,14])/255
glow=np.exp(-((np.arange(H)[:,None]-HZ)/110.0)**2)*np.exp(-((np.arange(W)[None,:]-W*0.7)/620.0)**2)
acc=sky+glow[...,None]*np.array([.20,.10,.09])
z=np.geomspace(1.2,260,460)
# asfalto
road=layer(); d=ImageDraw.Draw(road)
for a,b in zip(z[::-1][:-1],z[::-1][1:]):
    s=int(10+22*np.exp(-b/25))
    d.polygon([proj(centre(a)-4,0,a),proj(centre(a)+4,0,a),proj(centre(b)+4,0,b),proj(centre(b)-4,0,b)],fill=(s,s,s+3))
r=np.asarray(road,np.float32)/255; m=(r.sum(2)>0)[...,None]
grain=rng.normal(0,.016,(H,W,1))
acc=np.where(m,r+grain,acc)
# cordoli
k=layer(); d=ImageDraw.Draw(k)
for a,b in zip(z[:-1],z[1:]):
    red=int(a/2.2)%2==0
    fade=np.exp(-a/45)
    col=tuple(int(c*(0.18+0.82*fade)) for c in ((205,38,44) if red else (214,214,220)))
    for side in (-1,1):
        d.polygon([proj(centre(a)+side*4,0,a),proj(centre(a)+side*4.55,0.02,a),proj(centre(b)+side*4.55,0.02,b),proj(centre(b)+side*4,0,b)],fill=col)
km=np.asarray(k,np.float32)/255; acc=np.where((km.sum(2)>0)[...,None],km,acc)
# scie dei fanali
def trail(x,y,col,z0,z1,width,gain):
    global acc
    im=layer(); d=ImageDraw.Draw(im)
    zz=np.geomspace(z0,z1,260)
    pts=[proj(centre(t)+x+0.05*np.sin(t*.21),y,t) for t in zz]
    for (p,q,t) in zip(pts[:-1],pts[1:],zz):
        d.line([p,q],fill=col,width=max(1,int(width*F/t/900*34)))
    add(acc,im,0,gain); add(acc,im,6,gain*.9); add(acc,im,26,gain*.8); add(acc,im,80,gain*.55)
for x,y,c,w,g in [(1.15,.55,(255,40,35),1.0,.95),(2.55,.55,(255,40,35),1.0,.95),(1.35,.62,(255,130,90),.35,.8),(2.35,.62,(255,130,90),.35,.8),
                  (-2.7,.6,(255,232,200),.8,.75),(-1.5,.6,(255,232,200),.8,.75),(-2.1,.9,(130,170,255),.25,.5)]:
    trail(x,y,c,1.3,220,w,g)
# luci lontane sfocate
b=layer(); d=ImageDraw.Draw(b)
for _ in range(90):
    x=rng.normal(W*.68,430); y=HZ-abs(rng.normal(0,45))-6; s=rng.uniform(2,9)
    c=[(255,190,120),(255,235,210),(150,180,255),(255,90,70)][rng.integers(4)]
    d.ellipse([x-s,y-s,x+s,y+s],fill=c)
add(acc,b,5,.55); add(acc,b,22,.7)
# riflessi sull'asfalto bagnato
onroad=((r.sum(2)>0)).astype(np.float32)[...,None]
ref=layer(); d=ImageDraw.Draw(ref)
for x,y,c,w in [(1.15,.55,(255,40,35),1.0),(2.55,.55,(255,40,35),1.0),(-2.7,.6,(255,232,200),.8),(-1.5,.6,(255,232,200),.8)]:
    zz=np.geomspace(1.3,220,200)
    for a,bb in zip(zz[:-1],zz[1:]):
        d.line([proj(centre(a)+x,-y*.8,a),proj(centre(bb)+x,-y*.8,bb)],fill=c,width=max(2,int(w*F/a/900*70)))
rf=np.asarray(ref.resize((W,H//14),Image.BILINEAR).resize((W,H),Image.BICUBIC).filter(ImageFilter.GaussianBlur(9)),np.float32)/255
noise=np.asarray(Image.fromarray((rng.random((H//6,W//40))*255).astype(np.uint8)).resize((W,H),Image.BICUBIC),np.float32)[...,None]/255
acc+=rf*onroad*(0.15+1.1*noise**2)
# guardrail
g=layer(); d=ImageDraw.Draw(g)
zz=np.geomspace(2.5,220,120)
for side in (-6.4,6.4):
    for h in (.55,.85):
        for a,bb in zip(zz[:-1],zz[1:]):
            f=np.exp(-a/60); d.line([proj(centre(a)+side,h,a),proj(centre(bb)+side,h,bb)],fill=(int(70*f)+18,)*3,width=max(1,int(36/a)+1))
    for a in np.arange(5,120,3.2):
        d.line([proj(centre(a)+side,0,a),proj(centre(a)+side,.9,a)],fill=(int(80*np.exp(-a/40))+14,)*3,width=max(1,int(60/a)))
add(acc,g,0,.8)
# portale di partenza con cinque semafori
Z=17.0; c0=centre(Z)
gan=layer(); d=ImageDraw.Draw(gan); mask=Image.new('L',(W,H)); md=ImageDraw.Draw(mask)
def box(x0,x1,y0,y1,col):
    q=[proj(c0+x0,y0,Z),proj(c0+x1,y1,Z)]
    r_=[q[0][0],q[1][1],q[1][0],q[0][1]]; d.rectangle(r_,fill=col); md.rectangle(r_,fill=255)
for x in (-5.6,5.4): box(x,x+.2,0,5.0,(34,36,42))
box(-5.6,5.6,4.55,5.0,(30,32,38)); box(-5.6,5.6,4.97,5.01,(96,100,112))
for i in range(5):
    x=-2.2+i*1.1
    box(x-.42,x+.42,3.55,4.55,(12,12,15))
    for yy_ in (3.82,4.25):
        px,py=proj(c0+x,yy_,Z); rad=F*.17/Z
        col=(46,22,24)
        d.ellipse([px-rad,py-rad,px+rad,py+rad],fill=col)
        print('lampada',i,round(px-rad,1),round(py-rad,1),round(2*rad,1))
ga=np.asarray(gan,np.float32)/255; a_=np.asarray(mask,np.float32)[...,None]/255
acc=acc*(1-a_)+ga*a_
vx=(np.arange(W)[None,:]-W/2)/(W/2); vy=(np.arange(H)[:,None]-H/2)/(H/2)
acc*=(1-.32*(vx**2+vy**2*.6))[...,None]
acc=1-np.exp(-acc*1.35)               # compressione delle alte luci, come una pellicola
acc+=rng.normal(0,.011,(H,W,1))
Image.fromarray((np.clip(acc,0,1)*255).astype(np.uint8)).save('src/SimBoost.App/Assets/pista.jpg',quality=88)
# Percorsi di due scie, per le luci che scorrono nell'app.
for x in (-1.5,1.15):
    pts=[proj(centre(t)+x+0.05*np.sin(t*.21),.6 if x<0 else .55,t) for t in np.geomspace(1.6,200,24)]
    print('scia',x,'M '+' L '.join(f'{p:.0f},{q:.0f}' for p,q in pts))
