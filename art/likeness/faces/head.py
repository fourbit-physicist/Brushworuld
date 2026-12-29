# head.py: one head, made in code from simple rounded parts, as a radius in every direction from its middle.
# Meters. The eyes are at y 0, the face looks along +z, x is to the right of whoever looks at it.
import numpy as np
EYE=.0315                                                  # half the distance between the pupils
def L(p): return np.sqrt((p*p).sum(-1))
def ell(p,c,r): c,r=np.array(c),np.array(r); q=(p-c)/r; k=L(q); return k*(k-1)/np.maximum(L(q/r),1e-6)
def cap(p,a,b,ra,rb): a,b=np.array(a),np.array(b); d=b-a; t=np.clip(((p-a)@d)/(d@d),0,1); return L(p-a-t[...,None]*d)-(ra+(rb-ra)*t)
def add(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def cut(a,b,k): h=np.clip(.5-.5*(a+b)/k,0,1); return a*(1-h)-b*h+k*h*(1-h)
def head(p):
    q=p.copy(); q[...,0]=np.sqrt(q[...,0]**2+.0022**2); m=lambda c:np.array(c)
    d=ell(q,(0,.033,-.012),(.0735,.083,.094))                           # skull
    d=add(d,ell(q,(0,-.018,.022),(.061,.070,.066)),.030)                # the front of the face
    d=add(d,ell(q,(0,-.062,.026),(.043,.046,.054)),.026)                # jaw
    d=add(d,cap(q,(.056,-.030,-.008),(.018,-.093,.058),.013,.013),.026) # its edge
    d=add(d,ell(q,(0,-.094,.068),(.016,.013,.013)),.018)                # chin
    d=add(d,ell(q,(.040,-.026,.054),(.017,.015,.017)),.030)             # cheekbone
    d=add(d,cap(q,(.012,.0185,.0815),(.043,.0175,.0635),.0060,.0055),.022)# brow
    d=cut(d,ell(q,(.0305,-.001,.0925),(.0165,.0110,.0115)),.016)        # socket
    d=add(d,ell(q,(.0310,-.0005,.0690),(.0128,.0122,.0126)),.0050)      # the ball of the eye
    d=add(d,cap(q,(.0195,.0042,.0770),(.0425,.0036,.0695),.0030,.0028),.0065) # its upper lid
    d=add(d,cap(q,(.0195,-.0055,.0765),(.0410,-.0062,.0695),.0020,.0020),.0070)
    d=add(d,cap(q,(0,.012,.081),(0,-.030,.0990),.0062,.0084),.020)      # nose
    d=add(d,ell(q,(0,-.0345,.1005),(.0098,.0085,.0090)),.010)
    d=add(d,ell(q,(.0112,-.0380,.0880),(.0064,.0062,.0095)),.010)
    d=add(d,ell(q,(0,-.064,.073),(.027,.021,.016)),.014)                # around the mouth
    d=add(d,cap(q,(0,-.0615,.0895),(.0215,-.0655,.0765),.0042,.0014),.0045)
    d=add(d,cap(q,(0,-.0715,.0880),(.0190,-.0670,.0775),.0048,.0014),.0045)
    d=cut(d,cap(q,(0,-.0665,.0955),(.0235,-.0665,.0800),.0012,.0008),.0030)
    d=cut(d,ell(q,(0,-.0820,.0930),(.017,.0050,.0050)),.007)
    e=ell(q,(.0750,-.012,-.010),(.0062,.0290,.0165)); e=cut(e,ell(q,(.0835,-.009,-.007),(.0050,.0180,.0095)),.006)
    return add(d,e,.010)
MID=np.array([0,-.006,.004])
def direction(u,v):
    # u -1..1 around, most of it in front; v 0..1 from under the chin to the crown
    a=np.sign(u)*np.abs(u)**1.45*np.pi; e=(-.5+v)*np.pi*.985; return np.stack([np.sin(a)*np.cos(e),np.sin(e),np.cos(a)*np.cos(e)],-1)
def surface(nu,nv):
    v,u=np.meshgrid(np.linspace(0,1,nv),np.linspace(-1,1,nu),indexing="ij"); w=direction(u,v); r=np.full(u.shape,.150)
    for _ in range(46): r-=np.clip(head(MID+w*r[...,None]),-.004,.02)*.75
    return MID+w*r[...,None]
def normals(P):
    du=np.gradient(P,axis=1); dv=np.gradient(P,axis=0); du[:,0]=du[:,-1]=P[:,1]-P[:,0]+P[:,-1]-P[:,-2]; n=np.cross(du,dv); n/=np.maximum(L(n)[...,None],1e-12); n*=np.sign((n*(P-MID)).sum(-1,keepdims=True)); return n
def draw(P,N,C,yaw,pitch=0,size=300,span=.27,light=(-.4,.5,.8)):
    # many points, nearest one wins
    a,b=np.radians(yaw),np.radians(pitch); R=np.array([[np.cos(a),0,-np.sin(a)],[0,1,0],[np.sin(a),0,np.cos(a)]]); R=np.array([[1,0,0],[0,np.cos(b),-np.sin(b)],[0,np.sin(b),np.cos(b)]])@R
    p=P.reshape(-1,3)@R.T; n=N.reshape(-1,3)@R.T; l=np.array(light)/np.linalg.norm(light); c=(np.ones((len(p),3))*.75 if C is None else C.reshape(-1,3)); c=c*(.25+.85*np.clip(n@l,0,1))[:,None] if light!=(0,0,1) or C is None else c
    x=((p[:,0]/span+.5)*size).astype(int); y=((.5-(p[:,1]-.005)/span)*size).astype(int); k=(x>=0)&(x<size)&(y>=0)&(y<size)&(n[:,2]>-.15); o=np.argsort(p[k,2]); im=np.full((size,size,3),.16); im[y[k][o],x[k][o]]=c[k][o]; return im
if __name__=="__main__":
    from PIL import Image; P=surface(560,560); N=normals(P); print("nose",P[...,2].max(),"wide",P[...,0].max(),"chin",P[...,1].min(),"top",P[...,1].max())
    Image.fromarray((np.clip(np.concatenate([draw(P,N,None,a,b) for a,b in((0,0),(35,0),(65,0),(90,0))],1),0,1)*255).astype("uint8")).save("head.png")
