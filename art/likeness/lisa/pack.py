# pack.py: her closed skin (solid.py) and her two arms (arms.py) in one file, and one picture with what each wears. Writes lisa-shape.bytes and lisa-paint.jpg.
from build import *
import struct
Z4=4
im4=np.asarray(Image.open(S+"clean2.png").convert("RGB")).astype(np.float32)/255; im4=im4[:H*4,:W*4]
if im4.shape[0]<H*4: im4=np.concatenate([im4,np.repeat(im4[-1:],H*4-im4.shape[0],0)])
def crop(b,k): return im4[b[1]*4:b[3]*4,b[0]*4:b[2]*4] if k==4 else np.asarray(Image.fromarray((im4[b[1]*4:b[3]*4,b[0]*4:b[2]*4]*255).astype("uint8")).resize((round((b[2]-b[0])*k),round((b[3]-b[1])*k)),Image.LANCZOS)).astype(np.float32)/255
def sub(a,b,k): return nd.zoom(a[b[1]:b[3],b[0]:b[2]],k,order=1)
def warm(c,b,k,noisy=True):
    lu=np.array([.3,.59,.11],np.float32); L_=nd.gaussian_filter(c@lu,k); rd=nd.gaussian_filter(c[...,0],k)/np.maximum(nd.gaussian_filter(c[...,1],k),.02); d=(ss(.20,.05,L_)*(1-.85*ss(1.6,2.3,rd)))[...,None]; l=(c@lu)[...,None]; c=c*(1-d)+(l*np.array([1.32,.95,.62],np.float32)*.8+c*.2)*d
    c[...,2]=np.minimum(c[...,2],np.minimum(c[...,0]*.80,c[...,1]*.92)); c[...,0]=np.minimum(c[...,0],c[...,1]*3.0+.05)
    if noisy:
        yb=np.linspace(b[1],b[3],c.shape[0])[:,None]; q=(ss(.13,.05,nd.gaussian_filter(L_,4*k))*ss(760,840,yb))[...,None]; c=c*(1-q)+np.stack([nd.gaussian_filter(c[...,i],3.5*k) for i in range(3)],-1)*q
    return c
def closed(c,s_): return spread(c,s_,(2,4,8,16,40,110))
def edges(xs,pts): p=np.array(pts,float); from scipy.interpolate import PchipInterpolator as PI; return PI(p[:,0],p[:,1])(xs)
g_=lambda b:np.median(im4[b[1]*4:b[3]*4,b[0]*4:b[2]*4].reshape(-1,3),0).round(3); print('sleeve',g_((600,1190,720,1280)),g_((130,1060,230,1170)),'hand',g_((300,1110,430,1200)))
# --- the two arms, each between an upper and a lower line
AT=[(100,1100),(108,1078),(125,1062),(160,1048),(200,1040),(240,1055),(265,1084),(285,1097),(325,1094),(355,1099),(400,1117),(430,1126),(460,1147),(500,1160),(528,1172),(535,1186),(546,1206),(560,1229),(572,1244),(578,1254)]
AB=[(100,1102),(108,1140),(120,1165),(150,1190),(200,1200),(250,1203),(275,1194),(300,1196),(318,1203),(340,1238),(365,1265),(395,1286),(410,1300),(440,1314),(480,1317),(500,1320),(520,1319),(530,1311),(545,1316),(555,1310),(560,1296),(565,1266),(572,1261),(578,1255)]
LT=[(227,1290),(230,1255),(238,1238),(260,1222),(290,1212),(310,1206),(400,1196),(520,1195),(545,1191),(590,1184),(620,1187),(650,1175),(700,1174),(735,1184),(760,1205),(780,1238),(788,1262)]
LB=[(227,1291),(235,1315),(250,1335),(272,1347),(280,1366),(293,1381),(302,1366),(312,1344),(330,1321),(355,1313),(450,1319),(560,1326),(620,1323),(700,1306),(750,1299),(780,1286),(788,1263)]
def between(t,b):
    xs=np.arange(W,dtype=float); m=np.zeros((H,W),np.float32); a,z=int(t[0][0]),int(t[-1][0]); T=edges(xs[a:z+1],t);B=edges(xs[a:z+1],b)
    m[:,a:z+1]=((yy[:,a:z+1]>=T)&(yy[:,a:z+1]<=B)); return m
m1=between(AT,AB); m2=between(LT,LB)
from solid import F_,pieces
z_body=np.where(np.isfinite(F_),F_,z_body).astype(np.float32); back_=z_body+.05
import arms as ar
r_=ar.make(ar.right,m1,F_); on_top=np.isfinite(r_["front"]); l_=ar.make(ar.left,m2,F_,on_top); own2=nd.binary_erosion((m2>.5)&~nd.binary_dilation(on_top,iterations=3),iterations=2)
# --- pictures
RH=(290,130,710,632); RB=(0,460,1000,1490); RA=(95,1030,795,1390)
kH,kB,kA=4,2,2.9
def dress(b,k,seen_): c=warm(crop(b,k),b,k); s_=nd.zoom(seen_[b[1]:b[3],b[0]:b[2]].astype(np.float32),k,order=1)[:c.shape[0],:c.shape[1]]>.5; s_=np.pad(s_,((0,c.shape[0]-s_.shape[0]),(0,c.shape[1]-s_.shape[1])),mode="edge"); return closed(c,s_)
E=lambda m,n:nd.binary_erosion(m>.5,iterations=n)
tH=dress(RH,kH,E(head,5)|(E(longer,5)&(yy>600)&(yy<660))|((yy>505)&(yy<640)&(xx>345)&(xx<670)))
# beside her right temple his sky shows through the veil: her hair is hair to its edge there
xh,yh=np.meshgrid(np.linspace(RH[0],RH[2],tH.shape[1]),np.linspace(RH[1],RH[3],tH.shape[0])); up_=lambda m:nd.map_coordinates(m.astype(np.float32),[yh,xh],order=1); do=up_(nd.distance_transform_edt(head>.5)); fo=up_(face)
lh=nd.gaussian_filter(tH@np.array([.3,.59,.11],np.float32),4); wh=np.maximum(ss(9,3,do),ss(.17,.24,lh)*ss(26,16,do))*ss(425,400,xh)*ss(575,545,yh)*ss(.5,.1,nd.gaussian_filter(fo,6)); wh=nd.gaussian_filter(wh,3)[...,None]
rn=np.random.default_rng(5).normal(size=tH.shape[:2]).astype(np.float32); rn=nd.gaussian_filter(rn,(16,2.2)); rn/=rn.std(); low_=np.median(tH[(xh>332)&(xh<350)&(yh>380)&(yh<500)],0); top__=np.median(tH[(xh>405)&(xh<450)&(yh>165)&(yh<190)],0); print("hair",low_,top__); q_=ss(235,310,yh)[...,None]; tone=top__*(1-q_)+low_*q_; tH=tH*(1-wh)+tone*(1+.16*rn[...,None])*wh
arm_=nd.binary_dilation((m1>.5)|(m2>.5),iterations=4); tB=dress(RB,kB,E(body,3)&((xx>330)|E(body,11)|(yy>1100))&~(((xx-838)/34)**2+((yy-1174)/36)**2<1)&~arm_&(yy>524)&~nd.binary_dilation(face>.4,iterations=2))
yb=np.linspace(RB[1],RB[3],tB.shape[0])[:,None,None]; tB*=1-.72*ss(526,506,yb)
t1=dress(RA,kA,nd.binary_erosion(on_top,iterations=2)); t2=dress(RA,kA,own2)
# paint turns dark where a form turns away
for t_,m_ in((t1,m1),(t2,m2)):
    d_=nd.zoom(nd.gaussian_filter(nd.distance_transform_edt(m_>.5).astype(np.float32),.7)[RA[1]:RA[3],RA[0]:RA[2]],kA,order=1); d_=np.pad(d_,((0,max(0,t_.shape[0]-d_.shape[0])),(0,max(0,t_.shape[1]-d_.shape[1]))),mode="edge")[:t_.shape[0],:t_.shape[1]]; xa=np.linspace(RA[0],RA[2],t_.shape[1])[None]; sl=ss(262,240,xa) if m_ is m1 else ss(575,600,xa); lo=.80+.15*sl; t_*=(lo+(1-lo)*ss(0,4.0,d_))[...,None]
at=np.zeros((4096,4096,3),np.float32); at[:]=(.07,.055,.04); rect=[]
def put(t,x,y,b): at[y:y+t.shape[0],x:x+t.shape[1]]=t[:4096-y,:4096-x]; rect.append((b,(x,y,t.shape[1],t.shape[0])))
put(tH,0,0,RH); put(tB,0,2030,RB); put(t1,2060,0,RA); put(t2,2060,1060,RA); print([r[1] for r in rect])
Image.fromarray((np.clip(at,0,1)*255+.5).astype("uint8")).save(S+"lisa-paint.jpg",quality=91,subsampling=0)
o=bytearray(struct.pack('<i',4)); o+=pieces(rect,nd.binary_erosion((m1>.5)|(m2>.5),iterations=6)); o+=ar.record(r_,*rect[2]); o+=ar.record(l_,*rect[3])
open(S+"lisa-shape.bytes","wb").write(o); print(len(o)//1024,"KB")
