"""The map a person holds: the land from above, painted from `land.py`'s own numbers, with the pictures where they stand.

    uv run --no-project --with numpy --with pillow python art/land_map.py <folder of the pictures> <folder for thumbnails>

It writes the picture and, beside it, where on it each place and find can be pointed at. The small spots have no
name on it: the app says a name when one is pointed at. Only pictures in the public domain are printed on it. A photograph under another license, or one not fetched yet, leaves a plain mark."""
import sys,os,math,json
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from pathlib import Path
from land import HERE, APP, Land
L=Land(HERE/'journeys'/'van-gogh.json'); A=sys.argv[1].rstrip('/')+'/'; M=sys.argv[2].rstrip('/')+'/'
OUT=HERE.parent/APP; SPOTS=[]
FREE={r['file'] for r in json.load(open(A+'../manifest.json')) if r['license']=='Public domain'}
X0,X1,Z0,Z1,K=-760,2620,-1000,930,0.95
W,H=int((X1-X0)*K),int((Z1-Z0)*K); rng=np.random.default_rng(1889)
F='/System/Library/Fonts/Supplemental/'
def font(s,b=False): return ImageFont.truetype(F+('Georgia Bold.ttf' if b else 'Georgia.ttf'),s)
def px(x,z): return ((x-X0)*K,(Z1-z)*K)
def rgb(h): return np.array([int(h[i:i+2],16) for i in (1,3,5)],float)
# what the light does to the land, by the hour
hours=[(17,'#ffe2a0',1.0),(18.5,'#f0b878',.86),(21,'#6f86c8',.62),(25.5,'#5474c0',.52),(28,'#7c98d8',.68),(29,'#f4dc9c',.92),(33,'#fffbe8',1.06)]
def lit(h):
    for (a,c,k),(b,d,m) in zip(hours,hours[1:]):
        if h<=b: t=max(0,(h-a)/(b-a)); return (rgb(c)*(1-t)+rgb(d)*t)/255*(k*(1-t)+m*t)
    return rgb(hours[-1][1])/255*hours[-1][2]
wheat,grass,town,water,hill=[ [rgb(c) for c in s] for s in (('#d8b048','#e4c468','#c49c3c','#b8a850'),('#7c9c50','#94ac58','#688c50','#a8b468'),('#b0805c','#c89870','#a89888','#d0b088'),('#4878b8','#5c90c4','#3c68a8','#84b0cc'),('#7088a8','#849cb4','#6c8c90','#94a8b0'))]
crest=L.data['hills']['crest']; wide=L.data['hills']['wide']
def seg(p,a,b):
    dx,dz=b[0]-a[0],b[1]-a[1]; t=min(max(((p[0]-a[0])*dx+(p[1]-a[1])*dz)/(dx*dx+dz*dz),0),1)
    return math.hypot(p[0]-a[0]-t*dx,p[1]-a[1]-t*dz)
S=Image.new('RGB',(W,H),'#40507c'); d=ImageDraw.Draw(S)
sx,sz=L.places['starry-night']['at']
for i in range(120000):
    x,z=rng.uniform(X0-10,X1+10),rng.uniform(Z0-10,Z1+10); n=rng.uniform(12,28)
    a=.35*math.sin(x/160)+.35*math.sin(z/130+x/360)
    if L.wet(x,z): c=water; a=1.1+.2*math.sin(x/40)
    elif min(seg((x,z),p,q) for p,q in zip(crest,crest[1:]))<wide: c=hill
    elif math.hypot(x-sx,z-sz)<210: c=grass; a=math.atan2(z-sz,x-sx)+math.pi/2; a=-a
    elif -620<x<-140 and -560<z<-30 or -61<x<21 and 14<z<113: c=town; a=(0 if rng.random()<.5 else math.pi/2)
    else: c=wheat if math.sin(x/90+1)*math.sin(z/70)+rng.normal(0,.15)>-.1 else grass
    v=c[rng.integers(4)]*lit(L.hour(x,z)+rng.normal(0,.25))*(1+rng.normal(0,.08))
    X,Y=px(x,z); q,r=math.cos(a)*n/2,math.sin(a)*n/2
    d.line((X-q,Y-r,X+q,Y+r),fill=tuple(int(min(max(t,0),255)) for t in v),width=int(rng.integers(4,8)))
for road in L.data['roads']:
    p=[px(*q) for q in road['points']]
    for w,c in ((14,'#30281c'),(8,'#f0e0ac')):
        d.line(p,fill=c,width=w,joint='curve')
        for x,y in p: d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=c)
for id_,p in L.places.items():
    if 'inside' in p: continue
    o=[px(*q) for q in L.outline(id_)]; d.line(o+[o[0]],fill='#f7efd8' if p['scene']=='built' else '#f0a81c',width=6,joint='curve')
def text(x,y,s,f,fill='#fff8e4',anchor='la'): d.text((x,y),s,font=f,fill=fill,anchor=anchor,stroke_width=5,stroke_fill='#141a30')
Image.MAX_IMAGE_PIXELS=None
def small(path,h,key):
    c=M+'small-'+key+'.jpg'
    if not os.path.exists(c):
        im=Image.open(path); im.draft('RGB',(1600,1600)); im=im.convert('RGB'); im.thumbnail((900,900)); im.save(c,quality=92)
    im=Image.open(c).convert('RGB'); return im.resize((int(im.width*h/im.height),h),Image.LANCZOS)
def frame(im,at,o,mid,edge,title,sub,fs,b):
    global d
    cx,cy=px(*at)
    d.line((cx,cy,*mid),fill='#141a30',width=8); d.line((cx,cy,*mid),fill=edge,width=4); d.ellipse((mid[0]-8,mid[1]-8,mid[0]+8,mid[1]+8),fill=edge,outline='#141a30',width=3)
    fr=Image.new('RGB',(im.width+2*b,im.height+2*b),edge); fr.paste(im,(b,b)); S.paste(fr,(int(cx-fr.width/2),int(cy-fr.height/2))); d=ImageDraw.Draw(S)
    if title: text(cx,cy+fr.height/2+4,title,font(fs,True),anchor='ma')
    if sub: text(cx,cy+fr.height/2+fs+9,sub,font(fs-3),'#ffe08a','ma')
    SPOTS.append((id_,cx-fr.width/2,cy-fr.height/2,fr.width,fr.height))
clock={'yellow-house':'late afternoon','poets-garden':'sunset','cafe-terrace':'evening','night-cafe':'ten past midnight','rhone':'deep night','night-road':'the small hours','starry-night':'before sunrise','rising-sun':'sunrise','olive-trees':'morning'}
P=[('yellow','yellow-house',(130,190),190),('garden','poets-garden',(150,-140),170),('cafe','cafe-terrace',(-540,-420),250),('night','night-cafe',(-480,-760),180),('rhone','rhone',(-490,120),190),
('road','night-road',(860,265),250),('starry','starry-night',(1990,560),270),('sunrise','rising-sun',(2010,65),240),('olive','olive-trees',(2260,-330),200)]
for f,id_,at,h in P:
    o=L.outline(id_); mid=px(sum(q[0] for q in o)/len(o),sum(q[1] for q in o)/len(o)); b=L.places[id_]
    frame(small(M+f+'.jpg',h,f),at,o,mid,'#f7efd8' if b['scene']=='built' else '#f0a81c',b['title'],clock[id_],30,9)
Q={'langlois-bridge':(-60,-800),'alyscamps':(-250,-690),'pink-orchard':(170,-560),'sower':(420,-120),'harvest':(620,-740),'red-vineyard':(330,520),'montmajour':(860,790),'siesta':(1090,-690),'poppies':(1700,-640),'plane-trees':(1650,-560),'wheat-cypresses':(1370,-560),'ravine':(1830,-800),'moonrise':(0,0),'twilight':(1190,700),'white-house':(0,0)}
for id_,at in Q.items():
    f=L.finds[id_]
    if f['picture'] not in FREE or not os.path.exists(A+f['picture']):
        print('a mark only:',id_); x,y=px(*f['at']); SPOTS.append((id_,x-50,y-50,100,100)); d.ellipse((x-15,y-15,x+15,y+15),fill='#8fd0c4',outline='#141a30',width=3); continue
    frame(small(A+f['picture'],150,id_),at,None,px(*f['at']),'#8fd0c4',None,None,0,6)
text(*px(-380,560),'THE RHÔNE',font(34,True),'#cfe4f4','mm'); text(*px(2470,300),'THE HILLS',font(34,True),'#dfe8f0','mm')
x,y=px(2080,-930); d.line((x,y,x+400*K,y),fill='#141a30',width=14); d.line((x,y,x+400*K,y),fill='#fff8e4',width=7); text(x+200*K,y-44,'400 meters',font(28),anchor='ma')
x,y=W-70,120; d.line((x,y+40,x,y-30),fill='#fff8e4',width=7); d.polygon((x-14,y-28,x+14,y-28,x,y-60),fill='#fff8e4'); text(x,y+46,'N',font(30,True),anchor='ma')
Z=2048
S.resize((Z,round(H*Z/W)),Image.LANCZOS).save(OUT/'van-gogh-map.jpg',quality=88)
flat={'west':X0,'east':X1,'south':Z0,'north':Z1,'spots':[{'id':i,'x':round(x/W,4),'y':round(y/H,4),'w':round(w/W,4),'h':round(h/H,4)} for i,x,y,w,h in SPOTS]}
(OUT/'van-gogh-map.json').write_text(json.dumps(flat,indent=1)+'\n')
missing=set(L.places)|set(L.finds)
print('cannot be pointed at:',missing-{i for i,*_ in SPOTS})
