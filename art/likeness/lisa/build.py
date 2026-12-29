# build.py: her forms from the outlines and the read depth; saves layers.npz (front and back distance, mask) for each.
import numpy as np; from scipy import ndimage as nd; from scipy.sparse import coo_matrix; from scipy.sparse.linalg import splu
from shape import *
U=1.95/F   # meters per unit at her distance
yy,xx=np.mgrid[0:H,0:W].astype(np.float32); ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def puff(mask,q=2):
    # a cushion over the outline: round at its edge, full in its middle (meters, before scaling)
    m=(mask[::q,::q]>.5); ids=-np.ones(m.shape,int); ids[m]=np.arange(m.sum()); r,c=np.nonzero(m); n=len(r); I=[np.arange(n)];J=[np.arange(n)];V=[np.full(n,4.)]
    for dy,dx in((1,0),(-1,0),(0,1),(0,-1)):
        a=np.clip(r+dy,0,m.shape[0]-1);b=np.clip(c+dx,0,m.shape[1]-1); j=ids[a,b]; ok=(j>=0); I.append(np.arange(n)[ok]);J.append(j[ok]);V.append(np.full(ok.sum(),-1.))
    u=np.zeros(m.shape); u[m]=splu(coo_matrix((np.concatenate(V),(np.concatenate(I),np.concatenate(J)))).tocsc()).solve(np.ones(n)); h=np.sqrt(np.maximum(u,0)*2)*q*U
    return np.maximum(nd.zoom(h,q,order=1)[:H,:W],0).astype(np.float32)
def fill(d,m,s):
    w=np.where(np.isnan(d)|(m<.5),0,1).astype(np.float32); d=np.nan_to_num(d)*w; o=np.zeros_like(d);done=np.zeros_like(d)
    a=nd.gaussian_filter(d,s);b=nd.gaussian_filter(w,s); return np.where(b>1e-4,a/np.maximum(b,1e-4),0)
# --- the face: an egg turned 20 degrees to her right, with what the shadows say of nose, sockets, lips and chin
cz=1.955; yaw=np.radians(-20); A,B_,C=.0735,.1165,.0925; cx,cy=484.,349.
X=(xx-cx)*U; Y=-(yy-cy)*U; c,s=np.cos(yaw),np.sin(yaw)
# ray z toward the viewer = t; head axes: x'=c X - s t ... solved as a quadratic in t
# fuller below than an egg: the chin stands nearly as far forward as the lips
row=np.sqrt(np.clip(1-np.abs(Y/B_)**np.where(Y<0,5.0,2.5),1e-4,1)); A=A*row; C=C*row; X=X-(-.0*Y)
a2=(s/A)**2+(c/C)**2; b2=2*X*(-c*s/A**2+s*c/C**2); c2=(c*X/A)**2+(s*X/C)**2-1
disc=b2*b2-4*a2*c2; egg=np.where(disc>0,(-b2+np.sqrt(np.maximum(disc,0)))/(2*a2),0)
lo=fill(dface,face,30); hi=(np.nan_to_num(dface)-lo); hi=nd.gaussian_filter(np.where(face>.5,hi,0),1.6)
skin=cz-egg-.098*hi*ss(.3,1,nd.gaussian_filter(face,7))-.009*np.exp(-((xx-449)/34)**2-((yy-510)/22)**2)
# --- hair and veil: a cushion over the whole outline, open below where the locks lie on her breast
longer=np.maximum(head,((yy>600)&(yy<900)&(head[640][None,:]>.5)).astype(np.float32)); ph=puff(longer)
body=poly([(505,470),(560,490),(600,540),(640,560),(700,590),(735,625),(770,665),(810,715),(850,770),(885,830),(905,880),(925,940),(945,1010),(955,1080),(960,1160),(965,1260),(975,1400),(985,1486),(15,1486),(12,1400),(12,1300),(18,1200),(28,1120),(40,1060),(65,1005),(110,975),(150,940),(168,890),(182,840),(195,790),(225,755),(260,715),(300,690),(330,640),(380,600),(430,560),(440,500)])
body=np.maximum(body,nd.gaussian_filter(head,1.5)*(yy>560)); pb=puff(body); print("cushions",ph.max(),pb.max(),ph[380,500])
front_b=1.985-np.minimum(pb*.62,.150)
# neck and breast: the neck a column, the breast full, its shadow as he painted it
neck=.054*np.sqrt(np.clip(1-((xx-520)/88)**2,0,1)); nk=1.992-neck
breast=1.925-.030*np.exp(-((xx-430)/75)**2-((yy-770)/70)**2)-.030*np.exp(-((xx-585)/80)**2-((yy-790)/75)**2)+.00022*np.abs(xx-500)**1.25*.6
t=ss(560,690,yy); chest=nk*(1-t)+np.minimum(breast,front_b+.01)*t
inner=nd.gaussian_filter(poly([(440,480),(600,480),(600,740),(560,800),(500,808),(420,795),(340,770),(330,735),(370,680),(420,610),(445,570)]),16)
z_body=front_b*(1-inner)+chest*inner
dl=np.nan_to_num(dall); z_body-=.10*nd.gaussian_filter((dl-nd.gaussian_filter(dl,45)),3)*ss(790,850,yy)*(body>.5)*ss(1080,1000,yy)
# from the shoulders down she is a body: her breast and the locks on it stay as they were
from body import through
zf_,zb_=through(xx,yy,body); keep_=nd.gaussian_filter(np.clip(np.maximum(inner,(yy<690)*(np.abs(xx-500)<205))*1.,0,1),14); keep_=np.clip(np.maximum(keep_,ss(735,650,yy)*ss(260,190,np.abs(xx-505))),0,1)
fold_=.10*nd.gaussian_filter((dl-nd.gaussian_filter(dl,45)),3)*ss(790,850,yy)*(body>.5)*ss(1080,1000,yy); z_body=z_body*keep_+(zf_-fold_)*(1-keep_)
back0=np.minimum(1.985+pb*.6,2.10); kb_=ss(720,600,yy); back_=np.maximum(back0*kb_+zb_*(1-kb_),z_body+.002)
# hair: around the skull a cushion about the head's middle; the locks rest on the breast
hz=cz+.010-np.minimum(ph*.80,.120)+.034*nd.gaussian_filter(ss(392,350,xx)*ss(225,270,yy)*ss(560,500,yy),6); k=ss(500,592,yy)
# the locks lie on her breast and are one with it: only a swelling there
locks=nd.gaussian_filter(head*ss(520,600,yy),5); z_body-=.016*locks*np.sqrt(np.clip(ph/.05,0,1)); lock=z_body-.004*ss(620,570,yy)+.006*ss(585,625,yy); z_hair=hz*(1-k)+lock*k
f=ss(.25,.85,nd.gaussian_filter(face,5)); z_head=skin*f+np.minimum(z_hair,np.where(disc>0,cz-egg-.004,9))*(1-f)
z_head=nd.gaussian_filter(z_head,2.5)*(1-f)+z_head*f
# under her jaw the head goes in behind the neck, and where the locks lie on her breast they are the body's
off=nd.gaussian_filter(((head<.5)&(yy>533)).astype(np.float32),2.2)*ss(531,541,yy); z_head=z_head*(1-off)+np.maximum(z_head,z_body+.014)*off
low=ss(604,622,yy); z_head=z_head*(1-low)+(z_body+.006)*low
bk=cz+.010+np.minimum(ph*.85,.105); z_back=np.maximum(bk*(1-k)+(z_head+.02)*k,z_head+.0005); headcut=head*ss(622,612,yy)
# --- arms and hands
arms=poly([(110,1090),(135,1055),(190,1040),(240,1055),(270,1085),(330,1092),(390,1112),(440,1132),(480,1152),(530,1172),(545,1190),(600,1182),(660,1172),(720,1175),(765,1200),(780,1240),(760,1290),(700,1318),(620,1330),(560,1335),(480,1345),(400,1360),(320,1372),(285,1382),(270,1350),(240,1318),(226,1285),(232,1245),(262,1222),(300,1205),(255,1205),(200,1205),(150,1190),(115,1150)])
dh=np.where(np.isnan(dhand),0,dhand); dh=nd.gaussian_filter(dh,1.0); pa=puff(arms); z_arms=1.625+(1-dh)*.24; edge=np.minimum(pa*1.1,.03); z_arms=z_arms+.03-edge; j=np.maximum(ss(250,125,xx)*ss(1230,1190,yy),ss(610,775,xx)); z_arms=z_arms*(1-j)+np.minimum(z_arms+.2,z_body-.004-edge*.8)*j
np.savez(S+"layers.npz",head=headcut,z_head=z_head,b_head=z_back,face=face,body=body,z_body=z_body,b_body=back_,arms=arms,z_arms=z_arms,b_arms=np.maximum(z_arms+.0005,1.655+(1-dh)*.24+edge))
for n,(x,y) in dict(nose=(450,418),bridge=(445,345),eyeL=(400,346),eyeR=(505,344),cheekL=(385,410),cheekR=(520,410),lip=(447,458),chin=(447,512),brow=(450,300),templeR=(565,320),edgeL=(366,425)).items(): print(n,round(float(z_head[y,x]),3))

# --- what each form wears: his paint inside its outline, carried outward past it, and what he left unseen made up from what is beside it
im=np.asarray(Image.open(S+"clean2.png").resize((W*2,H*2),Image.LANCZOS)).astype(np.float32)/255
def spread(c,ok,ss_=(1.5,3,6,12,30,80)):
    o=c*ok[...,None]; done=ok.astype(np.float32).copy()
    for q in ss_:
        z=max(1,int(q//6)); a=np.stack([nd.gaussian_filter((c[...,i]*ok)[::z,::z],q/z) for i in range(3)],-1); b=nd.gaussian_filter(ok[::z,::z].astype(np.float32),q/z); f=a/np.maximum(b,1e-5)[...,None]
        if z>1: f=nd.zoom(f,(c.shape[0]/f.shape[0],c.shape[1]/f.shape[1],1),order=1); b=nd.zoom(b,(c.shape[0]/b.shape[0],c.shape[1]/b.shape[1]),order=1)
        t=np.clip(b*3,0,1)*(1-done); o+=f*t[...,None]; done+=t
    return o/np.maximum(done,1e-4)[...,None]
up=lambda m:nd.zoom(m,2,order=1); er=lambda m,n:nd.binary_erosion(up(m)>.5,iterations=n)
y2=np.mgrid[0:H*2,0:W*2][0]/2
Lm=nd.gaussian_filter(im@np.array([.3,.59,.11],np.float32),2)
# old varnish and the camera made his darkest browns violet; the dark dress has lost its drawing, and what is left there is noise
d_=ss(.20,.05,Lm)[...,None]; l_=(im@np.array([.3,.59,.11],np.float32))[...,None]; im=im*(1-d_)+(l_*np.array([1.32,.95,.62],np.float32)*.8+im*.2)*d_
q_=(ss(.13,.05,nd.gaussian_filter(Lm,8))*ss(760,840,y2))[...,None]; im=im*(1-q_)+np.stack([nd.gaussian_filter(im[...,i],7) for i in range(3)],-1)*q_
c_head=spread(im,er(head,10)); c_arms=spread(im,er(arms,3))
seen=er(body,4)&~nd.binary_dilation(up(arms)>.5,iterations=4)&(y2>541)&~nd.binary_dilation(up(face)>.4,iterations=7); c_body=spread(im,seen)
rng=np.random.default_rng(3); n=nd.gaussian_filter(rng.normal(size=im.shape[:2]),(14,3)); n/=n.std(); a_=nd.gaussian_filter((up(arms)>.5).astype(np.float32),6); c_body*=(1+.06*n*a_)[...,None]
c_body*=(1-.72*ss(552,520,y2))[...,None]
for k_,v in dict(head=c_head,body=c_body,arms=c_arms).items(): Image.fromarray((np.clip(v,0,1)*255+.5).astype("uint8")).save(S+f"c_{k_}.png")
