# arms.py: her two forearms and hands as closed skins of their own, each finger a finger, trimmed to the outlines he painted.
import struct; import numpy as np; from scipy import ndimage as nd; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc
from figure import add,cut,cap,ER,EL; from look import net,normals
FO=3193.; W_,H_=1000,1490; step=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
def at(x,y,z): return np.array([(x-500)/FO*z,1.62-(y-395)/FO*z,z])          # a place on the panel, so far away
def chain(p,pts,k=.004):
    d=None
    for (a,ra),(b,rb) in zip(pts,pts[1:]): c=cap(p,a,b,ra,rb); d=c if d is None else add(d,c,k)
    return d
def right(p):
    # her right arm lies on top: the sleeve from her elbow, the back of the hand, four fingers over the other sleeve, the thumb behind
    sleeve=chain(p,[(ER,.060),(at(185,1122,1.800),.040),(at(262,1146,1.742),.029)],.02)
    wrist=(at(285,1146,1.733),.0235); K=[(at(452,1163,1.678),.0125),(at(452,1196,1.672),.0125),(at(426,1228,1.669),.0120),(at(396,1254,1.673),.0110)]
    palm=None
    for k in K: c=cap(p,wrist[0],k[0],wrist[1],k[1]+.002); palm=c if palm is None else add(palm,c,.012)
    f=[chain(p,[K[0],(at(515,1205,1.671),.0095),(at(566,1248,1.668),.0078)]),chain(p,[K[1],(at(502,1252,1.664),.0092),(at(546,1304,1.664),.0075)]),chain(p,[K[2],(at(470,1282,1.662),.0088),(at(516,1311,1.666),.0072)]),chain(p,[K[3],(at(432,1290,1.668),.0082),(at(474,1308,1.674),.0068)]),chain(p,[(at(390,1150,1.700),.013),(at(470,1165,1.692),.0092),(at(522,1178,1.692),.0070)])]
    hand=palm
    for g in f: hand=add(hand,g,.005)
    return sleeve,hand
def left(p):
    # her left arm lies on the arm of the chair, the hand closed over its end
    sleeve=chain(p,[(EL,.062),(at(745,1252,1.800),.040),(at(610,1254,1.722),.036),(at(410,1262,1.706),.031)],.03)
    wrist=(at(405,1258,1.704),.024); K=[(at(262,1240,1.728),.0115),(at(300,1238,1.714),.0125),(at(330,1262,1.700),.0125),(at(352,1290,1.694),.0115)]
    palm=None
    for k in K: c=cap(p,wrist[0],k[0],wrist[1],k[1]+.002); palm=c if palm is None else add(palm,c,.012)
    f=[chain(p,[K[0],(at(243,1288,1.722),.0092),(at(264,1332,1.712),.0076)]),chain(p,[K[1],(at(262,1288,1.704),.0095),(at(272,1338,1.692),.0078)]),chain(p,[K[2],(at(292,1318,1.690),.0095),(at(293,1368,1.684),.0078)]),chain(p,[K[3],(at(322,1318,1.690),.0085),(at(306,1352,1.696),.0070)])]
    hand=palm
    for g in f: hand=add(hand,g,.005)
    return sleeve,hand
def on(f,x,y): return nd.map_coordinates(f,[np.clip(y,0,f.shape[0]-1).ravel(),np.clip(x,0,f.shape[1]-1).ravel()],order=1).reshape(x.shape)
def rays(D,AX,box,q=2,n=230):
    x0,y0,x1,y1=box; yy,xx=np.mgrid[y0:y1:q,x0:x1:q].astype(np.float32); zs=np.linspace(AX[2][0],AX[2][-1],n); L=[]
    for z in zs:
        X=(xx-500)/FO*z; Y=1.62-(yy-395)/FO*z; L.append(nd.map_coordinates(D,[np.interp(v,A,np.arange(len(A))) for v,A in zip((X,Y,np.full_like(X,z)),AX)],order=1,mode="nearest"))
    L=np.stack(L).astype(np.float32); near=L.min(0); i=(L<0).argmax(0); hit=(L<0).any(0); g=lambda k:np.take_along_axis(L,k[None],0)[0]; a,b=g(i),g(np.maximum(i-1,0)); z=zs[i]-(zs[1]-zs[0])*np.clip(a/np.minimum(a-b,-1e-6),0,1)
    big=lambda v,e:(lambda o:(o.__setitem__((slice(y0,y1),slice(x0,x1)),np.repeat(np.repeat(v,q,0),q,1)[:y1-y0,:x1-x0]),o)[1])(np.full((H_,W_),e,np.float32)); return big(np.where(hit,z,np.nan),np.nan),big(near,1.)
def make(which,mask,body,over=None):
    """One arm as a skin. body: how far her body is along each line of sight; over: what lies before this arm already."""
    lo,hi,box=((-.29,1.085,1.63),(.075,1.275,1.99),(80,1020,620,1350)) if which is right else((-.165,1.055,1.65),(.285,1.215,1.95),(200,1150,960,1410))
    AX=[np.arange(a,b,.0021) for a,b in zip(lo,hi)]; P=[a.astype(np.float32) for a in np.meshgrid(*AX,indexing="ij")]; px=500+P[0]/P[2]*FO; py=395-(P[1]-1.62)/P[2]*FO; M=P[2]/FO
    sl,ha=which(P); m=mask>.5; sd=nd.gaussian_filter((nd.distance_transform_edt(~m)-nd.distance_transform_edt(m)).astype(np.float32),1.2); S=on(sd,px,py)*M; fb=np.nan_to_num(body,nan=9.).astype(np.float32); S=S-np.maximum(P[2]-on(fb,px,py)+.004,0)*2      # inside her sleeves nothing is trimmed
    # where he painted the arm wider than this, it is wider; not between the fingers, where the other sleeve shows
    _,near=rays(add(sl,ha,.006),AX,box); lack=np.where(m,np.clip(near+.003,0,.02),0)
    if which is right: yy,xx=np.mgrid[0:H_,0:W_]; lack*=1-step(425,455,xx)*step(1185,1200,yy)
    fat=on(nd.gaussian_filter(nd.maximum_filter(lack,9),6).astype(np.float32),px,py); print(which.__name__,"wider by at most",lack.max().round(4))
    D=cut(add(sl-fat,ha-fat,.004),S,.005); V,F=net(D.astype(np.float32),*AX); lab=cc(coo_matrix((np.ones(len(F)*2),(np.r_[F[:,0],F[:,1]],np.r_[F[:,1],F[:,2]])),shape=(len(V),)*2),directed=False)[1]; F=F[(lab==np.bincount(lab).argmax())[F[:,0]]]
    E=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]); n=np.maximum(np.bincount(E[:,0],minlength=len(V)),1); mean=lambda v:np.bincount(E[:,0],v[E[:,1]],len(V))/n
    for l in(.5,-.52)*6: V=V+l*np.where(n[:,None]>1,np.stack([mean(V[:,t]) for t in range(3)],1)-V,0)
    N=normals(V,F); x=500+V[:,0]/V[:,2]*FO; y=395-(V[:,1]-1.62)/V[:,2]*FO; Fz,_=rays(D,AX,box); ray=V-[0,1.62,0]; ray/=np.linalg.norm(ray,axis=1,keepdims=True); cos=-(N*ray).sum(1)
    fz=on(np.nan_to_num(Fz,nan=9.).astype(np.float32),x,y); bare=1-(V[:,2]<fz+.006)*(cos>-.05)*step(.04,.30,cos)
    if over is not None: bare=np.maximum(bare,step(.35,.65,on(nd.gaussian_filter(over.astype(np.float32),1.5),x,y)))
    from scipy.interpolate import RegularGridInterpolator as RI
    s,h=[RI(AX,k.astype(np.float32),bounds_error=False,fill_value=1)(V) for k in(sl,ha)]; gold=step(-.0015,.0015,h-s)
    for _ in range(3): bare=.5*bare+.5*mean(bare); gold=.5*gold+.5*mean(gold)
    print(which.__name__,len(V),"points",len(F),"faces"); return dict(V=V,F=F,N=N,x=x,y=y,bare=bare,gold=gold,front=Fz)
def record(a,bb,at4):
    u,inv=np.unique(a["F"],return_inverse=True); T=inv.reshape(-1,3); o=struct.pack("<ii8fi",len(u),-len(T),*bb,*[v/4096 for v in at4],0)
    q=np.stack([(a["x"][u]+1024)*16,a["y"][u]*16,(a["V"][u,2]-1)*40000],-1).round().clip(0,65535).astype("<u2").tobytes()
    return o+q+np.concatenate([(a["N"][u]*127).round()+128,a["bare"][u,None]*255,a["gold"][u,None]*255,np.full((len(u),1),255.)],1).round().clip(0,255).astype("u1").tobytes()+T.astype("<i4").tobytes()
