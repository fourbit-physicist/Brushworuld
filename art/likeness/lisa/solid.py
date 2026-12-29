# solid.py: the seated woman of figure.py brought inside his outline and given his face, as one closed skin.
# From the easel her outline and her face are the painting's; from anywhere else she is the figure.
import struct,time; import numpy as np; from scipy import ndimage as nd; from scipy.interpolate import RegularGridInterpolator as RI
from figure import *; from look import *; import shape as sh
from build import head as M_HEAD,body as M_BODY,arms as M_ARMS,face as M_FACE,z_head as Z_HEAD
Z_HEAD=np.where(M_FACE>.02,nd.gaussian_filter(Z_HEAD,2.5)-0,Z_HEAD); soft_=lambda z,a,s:-s*np.log(np.exp(-(z-a)/s)+1)+a; Z_HEAD=np.where(M_FACE>.02,soft_(Z_HEAD,1.946,.007),Z_HEAD); FO=3193.; W_,H_=1000,1490; t0=time.time()
AX=(axis(-.80,.40,-.13,.13,.0024,.0062),axis(.365,1.80,1.50,1.80,.0024,.0062),axis(1.68,2.30,1.83,2.09,.0024,.0062)); P=[a.astype(np.float32) for a in np.meshgrid(*AX,indexing="ij")]
d=dressed(P); part={k:v.astype(np.float32) for k,v in d.items()}
px=500+P[0]/P[2]*FO; py=395-(P[1]-1.62)/P[2]*FO; M=P[2]/FO
# his outline, open below and at the sides where she goes on past the panel
PAD=300; VEIL=sh.poly([(420,165),(382,198),(352,236),(334,268),(326,300),(322,345),(345,345),(360,280),(400,215)])   # under the veil's edge her hair goes on
mask=(np.maximum(VEIL,np.maximum(np.maximum(sh.head*(np.arange(H_)[:,None]<700),M_BODY),M_ARMS))>.5); big=np.ones((H_+PAD,W_+2*PAD),bool); big[:H_,PAD:PAD+W_]=mask; big[1335:H_]=True; big[:1262,:PAD]=False; big[:1262,PAD+W_:]=False; big[1262:H_,:PAD+20]=True
sd=(nd.distance_transform_edt(~big)-nd.distance_transform_edt(big)).astype(np.float32); sd=nd.gaussian_filter(sd,2)
def on(f,x,y,pad=0): return nd.map_coordinates(f,[np.clip(y,0,f.shape[0]-1).ravel(),np.clip(x+pad,0,f.shape[1]-1).ravel()],order=1).reshape(x.shape)
S=on(sd,px,py,PAD)*M; S=np.where((py>H_-2)|(px<-PAD+2)|(px>W_+PAD-2),-1,S)
face=nd.gaussian_filter(M_FACE.astype(np.float32),2.5); fs=(nd.distance_transform_edt(M_FACE<.5)-nd.distance_transform_edt(M_FACE>.5)).astype(np.float32); FS=on(nd.gaussian_filter(fs,1.5),px,py)*M; zh=on(Z_HEAD.astype(np.float32),px,py)
def rays(D,q=2,z0=1.70,z1=2.28,n=290):
    # where his line of sight first meets her, and how far it stays from her if it never does
    yy,xx=np.mgrid[0:H_:q,0:W_:q].astype(np.float32); Dp=[]; zs=np.linspace(z0,z1,n)
    for z in zs:
        X=(xx-500)/FO*z; Y=1.62-(yy-395)/FO*z; c=[np.interp(v,A,np.arange(len(A))) for v,A in zip((X,Y,np.full_like(X,z)),AX)]; Dp.append(nd.map_coordinates(D,c,order=1,mode="nearest"))
    Dp=np.stack(Dp).astype(np.float32); near=Dp.min(0); i=(Dp<0).argmax(0); hit=(Dp<0).any(0); g=lambda k:np.take_along_axis(Dp,k[None],0)[0]; a=g(i); b=g(np.maximum(i-1,0)); z=zs[i]-(zs[1]-zs[0])*np.clip(a/np.minimum(a-b,-1e-6),0,1); return np.where(hit,z,np.nan),near
def up2(v): return np.repeat(np.repeat(v,2,0),2,1)[:H_,:W_]
slab=np.maximum(np.maximum(zh-P[2],P[2]-zh-.075)*.8,FS+.001)
# where he painted her throat and breast bare, hair and cloth stay behind the skin
SK=sh.poly([(446,520),(592,520),(594,600),(592,680),(588,745),(560,800),(505,806),(425,794),(345,768),(328,735),(362,690),(410,640),(438,592)])>.5; SK=on(nd.gaussian_filter((nd.distance_transform_edt(~SK)-nd.distance_transform_edt(SK)).astype(np.float32),2),px,py)*M
i_=nd.distance_transform_edt(fs>-4,return_distances=False,return_indices=True); ZE=nd.gaussian_filter(Z_HEAD[i_[0],i_[1]].astype(np.float32),15); ZE=np.where(fs>-4,np.minimum(ZE,1.940),Z_HEAD).astype(np.float32); ze=on(nd.gaussian_filter(ZE,1.5),px,py)   # the face's own edge, carried outward
fp=np.maximum(FS,0); low=np.clip((505-py)/190,0,1); low=1-(1-low)**1.5*.6-.4*(py>505)
def joined(fat):
    # cloth where he painted her wider than the figure is
    cloth=part["cloth"]-fat; hair=part["hair"]-fat*np.clip((1.80-P[1])/.05,0,1); skin=add(part["skin"],part["skull"],.02); bare_=np.minimum(-SK*.7,1.985-P[2]); cloth=cut(cloth,np.minimum(bare_,skin+.004),.006); hair=cut(hair,np.minimum(bare_,skin+.004),.006)
    D=add(add(skin,cloth,.004),hair,.008); D=add(D,slab,.006); band=np.maximum(np.maximum((ze+.002+fp*.45-P[2])*.8,P[2]-ze-.05),np.maximum(FS-.022,(1-low)*.05)); D=add(D,band,.006); D=cut(D,S-.0008,.007)
    # and nothing of her comes before her face
    return np.where((FS<.03)&(py<560),np.maximum(D,(np.where(FS<0,zh,ze-fp*1.1)-P[2])*.7),D),hair,cloth,skin
D,*_=joined(0); f0,near=rays(D); inside=mask[::2,::2]&(np.mgrid[0:H_:2,0:W_:2][0]<1470); lack=np.where(inside,np.maximum(near+.004,0),0); print("he painted wider than the figure by at most",lack.max().round(3),"m;",(lack>.012).mean().round(4),"of the panel by over 12 mm, most at",np.array(np.unravel_index(lack.argmax(),lack.shape))[::-1]*2)
np.save("lack.npy",lack); fat=nd.gaussian_filter(nd.maximum_filter(lack,9),8); fat=on(up2(fat).astype(np.float32),px,py); D,hair_,cloth_,skin_=joined(fat)
V,FA=net(D.astype(np.float32),*AX); 
# only the largest piece is her
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc
lab=cc(coo_matrix((np.ones(len(FA)*2),(np.r_[FA[:,0],FA[:,1]],np.r_[FA[:,1],FA[:,2]])),shape=(len(V),)*2),directed=False)[1]; keep=lab==np.bincount(lab).argmax(); FA=FA[keep[FA[:,0]]]
# a little smoothing everywhere but on her face, which then lies exactly where his light and shadow put it
def pan(V): return 500+V[:,0]/V[:,2]*FO,395-(V[:,1]-1.62)/V[:,2]*FO
E_=np.concatenate([FA[:,[0,1]],FA[:,[1,2]],FA[:,[2,0]]]); 
def smooth(V,k):
    for l in (.5,-.52)*k:
        s=np.stack([np.bincount(E_[:,0],V[E_[:,1],t],len(V)) for t in range(3)],1); n=np.maximum(np.bincount(E_[:,0],minlength=len(V)),1)[:,None]; V=V+l*np.where(n>1,s/n-V,0)
    return V
V=smooth(V,6); x,y=pan(V); ring=on(fs,x,y); ring=np.clip(1.6-np.abs(ring-3)/14,0,1)*(V[:,2]<1.99)*(y<560); U_=smooth(V,40); V=V+(U_-V)*ring[:,None]; x,y=pan(V); N=normals(V,FA)
F_,_=rays(D); F_=np.where(np.isnan(F_),np.nan,F_); F_=up2(F_); fz=on(np.nan_to_num(F_,nan=9).astype(np.float32),x,y); z_=on(Z_HEAD.astype(np.float32),x,y); on_face=on(M_FACE.astype(np.float32),x,y)*(np.abs(V[:,2]-z_)<.004)*(on(fs,x,y)<-7)>.97
V[on_face]*=(z_[on_face]/V[on_face,2])[:,None]*[1,0,1]+[0,1,0]; V[on_face,1]=1.62-(y[on_face]-395)/FO*V[on_face,2]; N=normals(V,FA)
ray=V-[0,1.62,0]; ray/=np.linalg.norm(ray,axis=1,keepdims=True); cos=-(N*ray).sum(1); step=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
seen=(V[:,2]<fz+.010)&(cos>-.05); inp=np.where(y>1150,step(0,90,x),step(-2,14,x))*step(W_+2,W_-14,x)*step(H_-6,H_-130,y); bare_=1-seen*step(.10,.38,cos)*inp; bare_*=1-step(560,575,x)*step(632,618,x)*step(630,650,y)*step(815,800,y)*(V[:,2]<1.95); bare_[on_face]=0; bare_=np.clip(bare_,0,1)
g=[RI(AX,k.astype(np.float32),bounds_error=False,fill_value=1)(V) for k in(hair_,cloth_,np.minimum(skin_,np.maximum(slab,(P[2]-1.99))))]; hairy=step(-.004,.004,np.minimum(g[1],g[2])-g[0]); skinny=step(-.002,.002,np.minimum(g[1],g[0])-g[2])*(1-hairy)*step(.095,.075,np.abs(V[:,0]-.01))*step(1.985,1.970,V[:,2])
def even(v,n):
    for _ in range(n): v=.5*v+.5*np.bincount(E_[:,0],v[E_[:,1]],len(V))/np.maximum(np.bincount(E_[:,0],minlength=len(V)),1)
    return v
bare_=np.where(on_face,0,even(bare_,5)); hairy=even(hairy,3); skinny=even(skinny,3)
# seen from her right, her face goes over into her hair in shade and fine hair, not along a cut line
fr=on(nd.gaussian_filter(fs,5),x,y); side_=step(455,425,x)*step(150,215,y)*step(560,500,y)*(V[:,2]<2.0)*(np.abs(fr)<40); near_=side_*step(-13,1,fr); wd=step(500,380,y); h_=step(-9,3,fr)*wd+step(0,8,fr)*(1-wd); bare_=np.maximum(bare_,near_*.85); mix_=side_*(fr>-16); hairy=hairy*(1-mix_)+h_*mix_; skinny=skinny*(1-mix_)+(1-h_)*mix_
for k_ in range(6): hairy,skinny,bare_=[np.where(side_>0,even(v_,1),v_) for v_ in(hairy,skinny,bare_)]
bare_=np.where(on_face&(side_*(fr>-13)<=0),0,bare_)
print("skin",len(V),"points",len(FA),"faces",round(time.time()-t0,1),"s")
def pieces(rect,under=None):
    global bare_
    if under is not None: bare_=np.maximum(bare_,on(nd.gaussian_filter(under.astype(np.float32),3),x,y))   # beneath her arms he painted none of her dress
    out=bytearray(); c=y[FA].mean(1)<592
    for k,(sel,r) in enumerate(((c,0),(~c,1))):
        T=FA[sel]; u,inv=np.unique(T,return_inverse=True); T=inv.reshape(-1,3); bb,at4=rect[r]
        # his outline, for the soft edge beside it: left and right in rows
        rows=np.arange(142,592,3) if k==0 else np.arange(592,1330,4); L=[]
        m_=nd.gaussian_filter((mask&np.isfinite(F_)).astype(np.float32),1.2)
        for q in rows:
            i=np.nonzero(m_[q]>.5)[0]; ok=[j for j in(i[0],i[-1])]; L.append([(ok[0],q,np.nanmin(np.r_[F_[q,ok[0]:ok[0]+7],2.0])),(ok[1],q,np.nanmin(np.r_[F_[q,ok[1]-6:ok[1]+1],2.0]))])
        L=np.array(L); L[...,2]=nd.gaussian_filter1d(nd.median_filter(L[...,2],(7,1)),2,axis=0); L[...,0]=nd.gaussian_filter1d(L[...,0],1,axis=0)
        out+=struct.pack("<ii8fi",len(u),-len(T),*bb,*[v/4096 for v in at4],len(L)); code=lambda x,y,z:np.stack([(x+1024)*16,y*16,(z-1)*40000],-1).round().clip(0,65535).astype("<u2")
        out+=code(L[...,0],L[...,1],L[...,2]).tobytes()+code(x_[u],y_[u],V[u,2]).tobytes(); out+=np.concatenate([(N[u]*127).round()+128,bare_[u,None]*255,hairy[u,None]*255,skinny[u,None]*255],1).round().clip(0,255).astype("u1").tobytes()+T.astype("<i4").tobytes()
    return out
x_,y_=pan(V)
if __name__=="__main__":
    import sys
    col=(hairy[:,None]*[.55,.33,.2]+skinny[:,None]*[.95,.78,.6]+(1-hairy-skinny).clip(0)[:,None]*[.5,.5,.62]); T=sys.argv[1]
    pictures(V,FA,col,T+"/solid.jpg",(0,45,90,135,180,225,270,315)); pictures(V,FA,col,T+"/solidhead.jpg",(0,30,60,90,180,240,270,320),mid=(0,1.55,1.96),span=.62)
