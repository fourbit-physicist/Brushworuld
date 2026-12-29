# body.py: a torso, shoulders, upper arms and the mantle over them, as rounded forms; where his line of sight goes in and comes out.
import numpy as np; from scipy import ndimage as nd
def cap(p,a,b,ra,rb):
    a,b=np.array(a,np.float32),np.array(b,np.float32); d=b-a; t=np.clip(((p-a)@d)/(d@d),0,1); return np.sqrt(((p-a-t[...,None]*d)**2).sum(-1))-(ra+(rb-ra)*t)
def ell(p,c,r): q=(p-np.array(c,np.float32))/np.array(r,np.float32); k=np.sqrt((q*q).sum(-1)); return k*(k-1)/np.maximum(np.sqrt(((q/np.array(r,np.float32))**2).sum(-1)),1e-5)
def add(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def her(p):
    d=ell(p,(.015,1.255,1.985),(.150,.215,.112))                                   # chest
    d=add(d,ell(p,(.010,1.02,2.000),(.170,.190,.135)),.06)                          # waist and hips
    d=add(d,cap(p,(-.125,1.385,2.000),(.150,1.380,2.000),.052,.052),.05)            # shoulders
    d=add(d,cap(p,(.01,1.33,2.055),(.01,1.12,2.060),.055,.050),.07)                 # her back
    d=add(d,cap(p,(-.150,1.365,1.995),(-.222,1.175,1.880),.060,.068),.035)          # her right arm in its sleeve
    d=add(d,cap(p,(.180,1.360,1.995),(.248,1.160,1.900),.060,.070),.035)            # her left
    d=add(d,cap(p,(-.225,1.150,1.905),(-.235,.93,1.960),.062,.060),.05)             # the mantle, hanging from both elbows
    d=add(d,cap(p,(.250,1.130,1.920),(.240,.93,1.970),.064,.060),.05)
    d=add(d,ell(p,(.010,1.13,2.035),(.215,.270,.085)),.07)                          # and down her back from the shoulders
    d=add(d,ell(p,(.008,.93,1.965),(.285,.200,.150)),.09)                           # over her lap and the chair, all around
    return d
def through(xx,yy,mask,F=3193.,q=4):
    x,y=xx[::q,::q],yy[::q,::q]; ray=np.stack([(x-500)/F,-(y-395)/F,np.ones_like(x)],-1).astype(np.float32); ray_=np.array([0,1.62,0],np.float32)
    zs=np.linspace(1.70,2.20,126,dtype=np.float32); D=np.stack([her(ray_+ray*z) for z in zs]); 
    # what he painted wider than her forms is cloth over them: it is as far out as his outline says
    near=D.min(0); fat=np.where(mask[::q,::q]>.5,np.maximum(near+.004,0),0); fat=nd.gaussian_filter(fat,2); fat=np.maximum(fat,np.where(mask[::q,::q]>.5,near+.002,0)); D=D-fat
    i=D<0; any_=i.any(0); a=i.argmax(0); b=len(zs)-1-i[::-1].argmax(0); g=lambda k:np.take_along_axis(D,k[None],0)[0]
    st=zs[1]-zs[0]; a0=np.maximum(a-1,0); f=zs[a]-st*np.clip(g(a)/np.minimum(g(a)-g(a0),-1e-6),0,1); b1=np.minimum(b+1,len(zs)-1); k=zs[b]+st*np.clip(-g(b)/np.maximum(g(b1)-g(b),1e-6),0,1)
    ok=any_&(mask[::q,::q]>.5); j=nd.distance_transform_edt(~ok,return_distances=False,return_indices=True); f,k=f[j[0],j[1]],k[j[0],j[1]]; f,k=nd.gaussian_filter(f,1.5),nd.gaussian_filter(k,1.5)
    up=lambda v:np.pad(nd.zoom(v,q,order=1),((0,q),(0,q)),mode="edge")[:xx.shape[0],:xx.shape[1]]; return up(f),up(k)
