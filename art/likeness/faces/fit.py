# fit.py: turns the head to stand as the sitter sat, bends it to the marks found in the portrait, and takes the paint off onto it.
import json,sys,numpy as np; from PIL import Image; from scipy import ndimage as nd; from scipy.optimize import least_squares; from scipy.interpolate import RBFInterpolator
sys.path.insert(0,__file__.rsplit("/",1)[0]); from head import *
Image.MAX_IMAGE_PIXELS=None
import os; HERE=os.path.dirname(os.path.abspath(__file__))+"/"; S=os.environ["LUCID_FACES_WORK"].rstrip("/")+"/"; W=os.environ["LUCID_FACES_PAINTINGS"].rstrip("/")+"/"
NAMES=dict(l.rstrip("\n").split("\t") for l in open(HERE+"list.txt")); MARKS={json.loads(l)["file"][3:6]:json.loads(l) for l in open(HERE+"marks.jsonl")}
# For each: a patch of hair (middle and half size, on the check sheet's 440 grid), and the line the hat comes down to (left y, right y), if there is one.
# For each: where on the check sheet his paint is the sitter's own skin or beard (nothing outside it is used), where the hair's strokes come from
# (whose picture, middle, half size on that sheet), how much brighter to take a dark one, and whether the beard runs up the jaw.
WHO={
"073":dict(n="armand",face=[(118,130),(160,116),(210,114),(260,106),(296,132),(312,170),(306,250),(296,310),(240,358),(180,345),(140,300),(113,240),(107,180)],hair=("048",150,95,34)),
"079":dict(n="tanguy",lift=1,face=[(142,84),(172,52),(250,48),(306,80),(316,160),(314,260),(300,312),(262,345),(206,338),(162,306),(132,262),(130,190)],hair=("079",92,60,16),beard=1),
"043":dict(n="straw",face=[(128,170),(150,163),(288,165),(306,190),(314,230),(298,290),(268,322),(215,350),(172,346),(163,318),(144,275),(126,220)],hair=("054",190,40,24),beard=1,gain=1.12),
"082":dict(n="red",half=-1,chin=("082",172,300,14),face=[(112,84),(150,54),(230,49),(296,74),(320,112),(324,200),(324,250),(303,316),(260,350),(200,345),(153,316),(122,270),(107,190),(109,140)],hair=("054",190,40,24),beard=1),
"042":dict(n="martin",face=[(132,130),(200,113),(262,124),(290,146),(300,185),(335,215),(334,250),(338,290),(298,340),(230,345),(173,321),(153,290),(134,250),(129,190)],hair=("041",150,60,30)),
"027":dict(n="augustine",half=1,face=[(122,96),(170,66),(260,56),(324,84),(342,122),(338,200),(320,268),(286,326),(240,358),(203,334),(163,287),(129,230),(117,160)],hair=("027",370,80,30)),
"081":dict(n="mother",face=[(120,114),(180,66),(250,51),(296,80),(318,122),(326,190),(322,258),(286,314),(230,334),(163,315),(119,277),(95,220),(90,170)],hair=("081",55,110,26)),
"031":dict(n="arlesienne",lift=.6,face=[(115,95),(150,62),(210,46),(280,60),(310,94),(316,160),(313,230),(296,298),(248,362),(192,362),(145,306),(110,230),(110,140)],hair=("031",250,22,16)),
"112":dict(n="farmer",face=[(188,100),(215,82),(254,106),(284,134),(306,168),(304,250),(282,316),(240,347),(190,345),(153,326),(127,268),(130,202),(145,155)],hair=("048",150,95,34),gain=1.45),
"050":dict(n="lady",face=[(120,146),(160,137),(250,137),(284,164),(303,192),(318,230),(304,306),(258,344),(212,339),(178,306),(149,268),(125,200)],hair=("041",150,60,30),gain=1.45),
"105":dict(n="zouave",half=-1,face=[(130,100),(158,72),(230,78),(306,76),(322,120),(320,210),(302,290),(262,334),(212,343),(166,320),(132,270),(120,190)],hair=("048",150,95,34)),
"098":dict(n="gold",face=[(136,84),(175,52),(225,48),(270,90),(312,150),(318,210),(306,290),(262,340),(212,345),(166,316),(134,262),(128,170)],hair=("048",150,95,34)),
"047":dict(n="grandmother",face=[(140,110),(170,64),(225,42),(290,90),(330,140),(332,210),(316,290),(268,345),(210,342),(160,310),(134,250),(132,170)],hair=("048",150,95,34)),
"040":dict(n="joseph",even=1,face=[(125,137),(312,137),(322,200),(318,270),(308,330),(250,390),(180,390),(122,330),(114,250),(117,190)],hair=("040",328,394,34),beard=1)}
NU=NV=512; v_,u_=np.meshgrid(np.linspace(0,1,NV),np.linspace(-1,1,NU),indexing="ij")
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def spin(yaw,pitch,roll):
    a,b,c=yaw,pitch,roll; Y=np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]); X=np.array([[1,0,0],[0,np.cos(b),-np.sin(b)],[0,np.sin(b),np.cos(b)]]); Z=np.array([[np.cos(c),-np.sin(c),0],[np.sin(c),np.cos(c),0],[0,0,1]]); return Z@X@Y
def marks(k):
    f=max(MARKS[k]["faces"],key=lambda f:np.ptp([p[0] for p in f["contour"]])); g={n:np.array(f[n],float) for n in f if isinstance(f[n],list)}; al=np.concatenate(list(g.values())); x0,y0=al.min(0); x1,y1=al.max(0); w=max(x1-x0,y1-y0); box=((x0+x1)/2-w,(y0+y1)/2-w*.12-w*1.02,2*w/440)
    out=[]; put=lambda p,x,y,wt=1.:out.append((p[0],p[1],x,y,wt))
    for nm,a,b in(("Eye","leftEye","rightEye"),("Brow","leftBrow","rightBrow")):
        A,B=sorted((g[a],g[b]),key=lambda q:q[:,0].mean())
        for s,q in((-1,A),(1,B)):
            q=q[np.argsort(q[:,0])]; inn,outr=(q[-1],q[0]) if s<0 else (q[0],q[-1])
            if nm=="Eye": put(inn,s*.0185,-.0010,1.3); put(outr,s*.0440,-.0005,1.3); put(q.mean(0),s*.0310,-.0005,1.6)
            else: put(inn,s*.0120,.0190,.5); put(outr,s*.0470,.0180,.5); put(q[np.argmin(q[:,1])],s*.0300,.0235,.5)
    n=g["nose"]; put(n[np.argmin(n[:,0])],-.0165,-.0385,.8); put(n[np.argmax(n[:,0])],.0165,-.0385,.8); put(n[np.argmax(n[:,1])],0,-.0450,.9)
    l=g["lips"]; a,b=l[np.argmin(l[:,0])],l[np.argmax(l[:,0])]; put(a,-.0235,-.0665,1.2); put(b,.0235,-.0665,1.2); m=(a[0]+b[0])/2; mid=l[np.abs(l[:,0]-m)<np.ptp(l[:,0])*.22]; put(mid[np.argmin(mid[:,1])],0,-.0590,1); put(mid[np.argmax(mid[:,1])],0,-.0765,1)
    c=g["contour"]; put(c[len(c)//2],0,-.1080,.7); return np.array(out),c,box
def one(k,P0):
    w=WHO[k]; M,contour,box=marks(k); Pf=P0[:,NU//4:NU*3//4].reshape(-1,3); Pf=Pf[Pf[:,2]>.02]
    from scipy.spatial import cKDTree; tree=cKDTree(Pf[:,:2]); X=np.array([[x,y,Pf[tree.query((x,y),8)[1],2].max()] for x,y in M[:,2:4]]); wt=M[:,4]; img=M[:,:2]*[1,-1]
    def err(q): return ((X@spin(*q[:3]).T)[:,:2]*q[3]*1e3*[1,q[6]]+q[4:6]-img)*wt[:,None]
    sc=np.ptp(img[:12,0])/.1/1e3; best=None
    for y0 in(-.7,0,.7):
        r=least_squares(lambda q:np.concatenate([err(q).ravel(),[q[1]*60*sc*1.2,(q[6]-1)*260*sc]]),[y0,0,0,sc,*img.mean(0),1.],loss="soft_l1",f_scale=6*sc); best=r if best is None or r.cost<best.cost else best
    q=best.x; R=spin(*q[:3]); go=lambda P:(P@R.T)[...,:2]*q[3]*1e3*[1,q[6]]+q[4:6]
    at=go(X); mv=img-at; print(k,w["n"],"turned %.0f, tilted %.0f, leaning %.0f, off by %.1f of %.0f wide"%(*np.degrees(q[:3]),np.sqrt((mv**2).sum(1)).mean(),q[3]*150),flush=True)
    # the outline from ear to chin: the edge of the head at each height goes to the edge that was found
    A=go(P0).reshape(-1,2); src,dst=[*at],[*mv*np.minimum(1,wt)[:,None]]; eye=at[[2,5],1].mean(); chin=contour[len(contour)//2]*[1,-1]
    for i,p in enumerate(contour*[1,-1]):
        if abs(i-len(contour)//2)<3 or p[1]>eye: continue
        near=A[np.abs(A[:,1]-p[1])<2*q[3]]
        if len(near)<5: continue
        x=near[:,0].min() if p[0]<chin[0] else near[:,0].max(); d=p[0]-x; lim=14*q[3]; src.append([x,p[1]]); dst.append([np.clip(d,-lim,lim)*.85,0])
    src,dst=np.array(src),np.array(dst); far=[]
    for a in np.linspace(0,2*np.pi,14)[:-1]: far.append(A.mean(0)+np.array([np.cos(a),np.sin(a)])*175*q[3])
    rb=RBFInterpolator(np.concatenate([src,far])/q[3]/100,np.concatenate([dst,np.zeros((13,2))]),kernel="thin_plate_spline",smoothing=.02)
    D=rb(A/q[3]/100).reshape(NV,NU,2); px=go(P0)+D
    # the bend goes into the shape too, the same on both sides, taken from the side that is seen
    N=normals(P0); see=np.clip((N@R.T)[...,2],0,1); B=np.linalg.inv(R*1.); move=np.concatenate([D/(q[3]*1e3)/[1,q[6]],np.zeros((NV,NU,1))],-1)@B.T; other=move[:,::-1]*[-1,1,1]; a=see**2+.02; b=a[:,::-1]; move=(move*a[...,None]+other*b[...,None])/(a+b)[...,None]
    front=ss(-.03,.03,P0[...,2])[...,None]; P=P0+np.clip(nd.gaussian_filter(move,(5,5,0)),-.012,.012)*front
    # paint
    small=Image.open(S+f"in/{k}.png").size; big=Image.open(W+NAMES[k]).convert("RGB"); z=min(1,2600/max(big.size)); big=np.asarray(big.resize((round(big.width*z),round(big.height*z)),Image.LANCZOS)).astype(np.float32)/255; z=big.shape[1]/small[0]
    x,y=px[...,0],-px[...,1]; pull=lambda x,y:np.stack([nd.map_coordinates(big[...,c],[y*z,x*z],order=1,mode="nearest") for c in range(3)],-1); C=pull(x,y); tx,ty=(x-box[0])/box[2],(y-box[1])/box[2]
    # Only what is the sitter's own: inside the line drawn around the face, and looked at squarely enough.
    from PIL import ImageDraw
    ln=Image.new("L",(1760,1760)); ImageDraw.Draw(ln).polygon([(4*a,4*b) for a,b in w["face"]],fill=255); ln=nd.gaussian_filter(np.asarray(ln).astype(np.float32)/255,14)
    inside=nd.map_coordinates(ln,[np.clip(ty*4,0,1759),np.clip(tx*4,0,1759)],order=1); inside=ss(.55,.95,inside)*(tx>0)*(tx<440)
    V=(P0@R.T); zb=np.full((260,260),-9.); ix=np.clip(((V[...,0]+.13)*1000).astype(int),0,259); iy=np.clip(((V[...,1]+.13)*1000).astype(int),0,259); np.maximum.at(zb,(iy,ix),V[...,2]); zb=nd.maximum_filter(zb,3)
    X_,Y_,Z_=P0[...,0],P0[...,1],P0[...,2]; ear=1-ss(-.001,.0025,np.where(np.abs(X_)>.0655,ell(np.stack([np.abs(X_),Y_,Z_],-1),(.0750,-.012,-.010),(.0105,.0325,.0185)),1))
    ok=ss(.18,.40,see)*inside*ss(.020,.011,zb[iy,ix]-V[...,2])*(1-ear)*ss(-.018,.006,Z_); ok=nd.gaussian_filter(nd.minimum_filter(ok,3),2.)
    if w.get('half'): ok=ok*ss(-.007,.007,X_*w['half'])   # painted half in deep shade: only the lit half is used, on both sides
    if w.get('cheeks'):   # shade at the edge of cheek and jaw stays in the picture: past there the skin is run on
        a_=np.abs(np.arctan2(X_,Z_)); ok=ok*(1-ss(.80,1.02,a_)*ss(-.004,-.016,Y_))*(1-ss(.40,.60,a_)*ss(-.056,-.070,Y_))
    gain=w.get("gain",1.); C=np.clip(C*gain,0,1); C=C if gain<1.3 else C*.86+C.mean(-1,keepdims=True)*.14
    okm=ok[:,::-1]; Cm=C[:,::-1]; a=ss(.25,.75,ok); T=C*a[...,None]+Cm*(1-a[...,None])
    K=np.maximum(ok,okm*(1-a))
    if w.get('join'):   # where the half meets its mirror nothing was painted squarely: what lies beside the middle is carried over it
        n_=float(w['join']); far_=2*n_; c_=np.arange(NU)-(NU-1)/2; to=np.where(np.abs(c_)<far_,np.sign(c_)*(n_+c_**2*(far_-n_)/far_**2),c_)+(NU-1)/2; rows_=np.repeat(np.arange(NV)[:,None],NU,1); T=np.where((Z_>0)[...,None],np.stack([nd.map_coordinates(T[...,c],[rows_,np.repeat(to[None],NV,0)],order=1) for c in range(3)],-1),T); K=np.where(Z_>0,nd.map_coordinates(K,[rows_,np.repeat(to[None],NV,0)],order=1),K)
    # Painted in a strong light from one side: that light is taken out of the paint, all but `flat` of it, and the features stay.
    if w.get("clean"):   # the noise in his deepest shade would come up with the light: there the paint is smoothed first
        l0=nd.gaussian_filter(T@np.array([.3,.55,.15]),1.5); c0=float(w["clean"]); dk=ss(c0,c0*.35,l0)[...,None]; mid0=np.stack([nd.gaussian_filter(nd.median_filter(T[...,c],5),1.6) for c in range(3)],-1); med=np.stack([nd.median_filter(T[...,c],3) for c in range(3)],-1); T=med*(1-dk)+mid0*dk
    if w.get("flat"):
        lum_=lambda c:c@np.array([.3,.55,.15]); q=ss(.5,.95,K); ly=np.log(np.maximum(lum_(T),.03)); size=w.get("soft",12); wide_=nd.gaussian_filter(ly*q,size)/np.maximum(nd.gaussian_filter(q,size),1e-3)
        # Down the middle, where one half meets its own mirror, the ridge of light or shade is taken out as well.
        mid_=np.exp(-(X_/.0065)**2)*(Z_>0)*(0 if w.get('join') else 1); ly_=ly-mid_*(nd.gaussian_filter(ly*q,(2,5))/np.maximum(nd.gaussian_filter(q,(2,5)),1e-3)-wide_)*.8
        mid=np.median(wide_[q>.9]); new=np.log(w.get("light",.52))+(1-w["flat"])*(wide_-mid)+w.get("crisp",.75)*(1+w.get("eyes",0)*np.exp(-((np.abs(X_)-.031)/.017)**2-((Y_-.002)/.012)**2)*(Z_>0))*np.where(ly_>wide_,w.get("shine",1.),1.)*(ly_-wide_); new=new-w.get('calm',0)*np.minimum(ly_-wide_,0)*w.get("crisp",.75)*np.clip(np.exp(-(X_/.017)**4)*ss(-.053,-.046,Y_)*ss(.030,.020,Y_),0,1)*(Z_>0); new=new if not w.get("floor") else (lambda f_,k0:f_+k0*np.logaddexp(0,(new-f_)/k0))(np.log(w.get("light",.52))-w["floor"],.16); even=T*np.exp(np.clip(new-ly,-1.2,2.2))[...,None]
        tone=np.median(T[(q>.9)&(wide_>mid)],0); tone=np.array(w["skin"],float) if w.get("skin") else tone; tone=tone/lum_(tone); k_=w.get("tone",.6); T=np.where(q[...,None]>.01,np.clip(even*(1-k_)+lum_(even)[...,None]*tone*k_,0,1),T)
        run=np.stack([nd.gaussian_filter(T[...,c],(.8,7)) for c in range(3)],-1); m_=(np.exp(-(X_/.0042)**4)*(Z_>0)*(.35 if w.get('join') else .9))[...,None]; T=T*(1-m_)+run*m_
    # The skin of cheeks and forehead, and how it changes over the head: far from the face it is the plain color, near it what is there.
    cheek=(np.abs(np.abs(X_)-.034)<.012)&(Y_<-.012)&(Y_>-.044)&(Z_>.03)&(K>.8); brow=(np.abs(X_)<.035)&(Y_>.028)&(Y_<.050)&(Z_>.03)&(K>.8); pick=cheek|brow; skin0=np.median(T[pick],0); bald=T[pick]
    wide=ss(.45,.95,K); trust=wide.copy()
    acc=T*trust[...,None]; know=trust.copy(); base=.02
    for s in(8,18,38):
        g=nd.gaussian_filter(trust,s,mode=("nearest","wrap")); b_=np.stack([nd.gaussian_filter(T[...,c]*trust,s,mode=("nearest","wrap")) for c in range(3)],-1); m=np.clip(g*2.2,0,1)*(1-np.clip(know,0,1)); acc=acc+b_/np.maximum(g,1e-4)[...,None]*m[...,None]; know=know+m
    left=1-np.clip(know,0,1); low=(acc+skin0*left[...,None])/np.maximum(know+left,1e-3)[...,None]
    # his brush, from the cheek, laid over the parts that were run on: small patches, each from another spot, so that nothing repeats
    gy,gx=np.mgrid[0:NV,0:NU].astype(float); rng=np.random.default_rng(int(k)); fine=T-np.stack([nd.gaussian_filter(T[...,c],6) for c in range(3)],-1); fine=np.clip(fine,-.16,.16)
    def laid(take,cell,reach):
        off=rng.uniform(-1,1,(40,40,2)); lean=rng.uniform(-.3,.3,(40,40)); out=0; tot=0; qx,qy=gx/cell+.3*np.sin(gy/29),gy/cell+.3*np.sin(gx/37); fx,fy=np.floor(qx).astype(int),np.floor(qy).astype(int)
        for ox in(0,1):
            for oy in(0,1):
                cx,cy=fx+ox,fy+oy; lx,ly=qx-cx,qy-cy; e=(np.clip(1-np.abs(lx),0,1)*np.clip(1-np.abs(ly),0,1))**3; o=off[cy%40,cx%40]; r_=lean[cy%40,cx%40]; sx,sy=(lx*np.cos(r_)-ly*np.sin(r_))*cell,(lx*np.sin(r_)+ly*np.cos(r_))*cell
                out=out+take(sx+o[...,0]*reach,sy+o[...,1]*reach)*e[...,None]; tot=tot+e[...,None]
        return out/tot
    fold=lambda t,h:np.abs((t+h)%(4*h)-2*h)-h
    side_=1 if ok[205,325]>=ok[205,186] else -1; cc=325 if side_>0 else 186
    grain=laid(lambda x,y:np.stack([nd.map_coordinates(fine[...,c],[205+fold(y,20),cc+fold(x,20)],order=1) for c in range(3)],-1),34.,12.)
    skin=T*wide[...,None]+np.clip(low+grain*w.get("grain",1.35),0,1)*(1-wide[...,None])
    # Where one side was painted in deep shade, that shade would turn into a stain once both cheeks are seen: raised toward the skin.
    if w.get('lift'):
        lum=skin@np.array([.3,.55,.15]); dim=nd.gaussian_filter(lum,(5,5)); up=np.clip((skin0@np.array([.3,.55,.15]))*.94/np.maximum(dim,.05),1,2.6); here=ss(.030,.044,np.abs(X_))*ss(-.004,-.014,Y_)+ss(.044,.052,np.abs(X_))*ss(-.014,-.004,Y_); here=np.clip(here,0,1)*w['lift']; skin=np.clip(skin*(1+(up-1)*here)[...,None],0,1)*(1-.5*here*np.clip(up-1,0,1))[...,None]+skin0*(.5*here*np.clip(up-1,0,1))[...,None]
    if w.get("warm"):
        g_=lambda x,y,a,b:np.exp(-((np.abs(X_)-x)/a)**2-((Y_-y)/b)**2)*(Z_>0); red=np.clip(.8*g_(.040,-.028,.020,.017)+.7*g_(0,-.036,.014,.012)+1.5*g_(0,-.0672,.021,.0085)+.25*g_(0,-.10,.02,.012),0,1.3)*w["warm"]; skin=np.clip(skin*(1+red[...,None]*np.array([.10,-.16,-.18])),0,1)
    # ears: skin, redder and darker in the hollow
    # drawn as he drew one: the rim's inner line, the fold inside it, the dark bowl, the light lobe
    ez=(Z_+.0085)/.0150; ey=(Y_+.0115)/.0275; er=np.hypot(ez,ey); ea=np.arctan2(ey,ez)
    rim_=np.exp(-((er-.70)/.085)**2)*ss(-1.25,-.55,np.where(ea<-2.2,ea+6.2832,ea))*(1-ss(3.3,3.9,np.where(ea<-2.2,ea+6.2832,ea)))
    fold_=np.exp(-((np.hypot(ez+.05,ey-.06)-.40)/.075)**2)*ss(.1,.6,np.where(ea<-1.2,ea+6.2832,ea))*(1-ss(3.4,4.1,np.where(ea<-1.2,ea+6.2832,ea)))
    bowl=np.exp(-(((ez-.22)/.30)**2+((ey+.10)/.30)**2)**1.4); lobe=np.exp(-(((ez-.05)/.45)**2+((ey+.72)/.24)**2)); crest=np.exp(-((er-.90)/.10)**2)
    ear_=np.clip(skin0*np.array([1.0,.92,.90])+grain*.8,0,1); dark=np.clip(.40*rim_+.24*fold_+.58*bowl,0,.62); ear_=ear_*(1-dark[...,None]*np.array([.72,1.,1.]))*(1+.10*np.clip(lobe+crest,0,1)[...,None]); ear_=np.clip(ear_,0,1)
    rimd=ear*(1-ear)*4; skin=skin*(1-ear[...,None])+ear_*ear[...,None]; skin*=1-.20*rimd[...,None]
    # under the jaw, where the neck begins: the same skin in shade, and never the beard's color
    under=ss(.25,.14,(v_)); shade=np.clip(skin0*np.array([.86,.80,.78])+grain*.7,0,1); skin=skin*(1-under[...,None])+shade*under[...,None]
    # Hair, at the size he painted it: strokes from one place in a picture, laid from the brow back and down to the nape.
    def brush(src,hx,hy,hs,cell=40.,per=.95):
        _,_,hb=marks(src); hsmall=Image.open(S+f"in/{src}.png").size; hbig=Image.open(W+NAMES[src]).convert("RGB"); hz=min(1,2600/max(hbig.size)); hbig=np.asarray(hbig.resize((round(hbig.width*hz),round(hbig.height*hz)),Image.LANCZOS)).astype(np.float32)/255; hz=hbig.shape[1]/hsmall[0]
        return np.clip(laid(lambda x,y:np.stack([nd.map_coordinates(hbig[...,c],[(hb[1]+hb[2]*(hy+fold(y*per,hs)))*hz,(hb[0]+hb[2]*(hx+fold(x*per,hs)))*hz],order=1,mode="nearest") for c in range(3)],-1),cell,hs*.8),0,1)
    H=brush(*w["hair"])*(1.35 if w.get("gain") and w["hair"][0]==k else 1); H=np.clip(H,0,1)
    H=np.clip(H*w.get('hairlight',1.),0,1)
    if w.get("haircolor"): hl=H@np.array([.3,.55,.15]); hl=hl/np.median(hl); H=np.clip(np.array(w["haircolor"],float)*(.42+.58*np.minimum(hl,2.2))[...,None],0,1)   # his strokes, in the color the hair on this head has
    if w.get("even"): hl=H@np.array([.3,.55,.15]); H=H*np.minimum(1,np.percentile(hl,62)/np.maximum(hl,.02))[...,None]
    strand=nd.gaussian_filter(rng.standard_normal((NV,NU)),(4,1.6)); strand/=strand.std(); az=np.abs(np.arctan2(X_,Z_)); woman=k in("027","081","031","112","050","098","047")
    # the edge of the hair: over the brow, down the temple, in front of the ear and around behind it to the nape
    edge=np.interp(az,[0,.35,.75,1.05,1.25,1.42,1.62,1.95,2.3,3.2],[.076,.077,.069,.048,.012,(-.004 if woman else -.026),.024,-.020,-.066,-.074] if not woman else [.080,.074,.057,.036,.010,-.004,.022,-.022,-.062,-.066])
    hair=ss(-.0075,.0065,Y_-edge+strand*.0020)*(1-ear*ss(.026,.016,Y_)); own=ss(.55,.95,K)*ss(.95,.80,az)*ss(.083,.074,Y_); hair=nd.gaussian_filter(hair*(1-own),.7); lift=ss(0,.012,Y_-edge)*(1-own)
    out=np.clip(skin*(1-hair[...,None])+H*hair[...,None]*(.80+.20*lift[...,None]),0,1); P=P+N*(nd.gaussian_filter(hair,3)*.0045)[...,None]
    # A full beard: his own paint of it, run on over the jaw and under the chin, and as thick as it looks.
    if w.get("chin"):
        line=np.interp(az,[0,.22,.45,.8,1.1,1.30,1.45],[-.079,-.072,-.058,-.046,-.026,.000,-.004]); full=ss(.004,-.006,Y_-line+strand*.0022)*ss(1.46,1.34,az)*ss(.135,.185,v_+.006*strand); full=nd.gaussian_filter(full,.8); paint=brush(*w["chin"],cell=34.); paint=paint if not w.get("haircolor") else (lambda l_:np.clip(np.array(w["haircolor"],float)*(.42+.58*np.minimum(l_/np.median(l_),2.2))[...,None]*1.04,0,1))(paint@np.array([.3,.55,.15])); mine=ss(.6,.95,K)*ss(.9,.6,az)*ss(-.100,-.090,Y_)
        out=out*(1-(full*(1-mine))[...,None])+paint*(full*(1-mine))[...,None]; thick=nd.gaussian_filter(full,5); front=ss(1.0,.2,az); P=P+N*(thick*(.0055+.0065*front))[...,None]; P[...,1]-=thick*front*.013*ss(-.075,-.100,Y_)
    # The face narrows from the cheekbones to the chin. The marks only say where eyes, nose and mouth are, so this is said here.
    P[...,0]*=1-w.get("narrow",.12 if w.get("beard") else .21)*ss(-.022,-.092,Y_)*ss(-.055,-.010,Z_); P[...,0]+=np.sign(X_)*w.get("bone",.0040)*np.exp(-((Y_+.016)/.017)**2)*ss(.018,.042,np.abs(X_))*ss(.0,.03,Z_); P[...,0]*=1-.035*np.exp(-((Y_-.022)/.014)**2)*ss(.01,.04,Z_)
    return dict(P=P,T=out,hair=hair,K=K)
def sheet(k):
    b=marks(k)[2]; return np.asarray(Image.open(S+f"in/{k}.png").convert("RGB").crop((int(b[0]),int(b[1]),int(b[0]+440*b[2]),int(b[1]+440*b[2]))).resize((300,300)))/255.
if __name__=="__main__":
    f=S+"p512.npy"; import os
    if not os.path.exists(f): np.save(f,surface(NU,NV))
    P0=np.load(f); rows=[]
    from concurrent.futures import ProcessPoolExecutor as Pool; ks=sys.argv[1:] or list(WHO)
    with Pool(4) as ex: got=list(ex.map(one,ks,[P0]*len(ks)))
    up=lambda a:np.stack([nd.zoom(a[...,c],2,order=1) for c in range(a.shape[-1])],-1)
    for k,g in zip(ks,got):
        np.savez(S+f"head-{k}.npz",P=g["P"].astype(np.float32),T=(g["T"]*255).astype(np.uint8)); N=normals(g["P"]); p,n,t=up(g["P"]),up(N),up(g["T"]); rows.append(np.concatenate([sheet(k)]+[draw(p,n,t,a,0,300,.27,(0,0,1)) for a in(-80,-40,0,40,80,150)],1))
    Image.fromarray((np.clip(np.concatenate(rows,0),0,1)*255).astype("uint8")).save(S+"fit.png")
