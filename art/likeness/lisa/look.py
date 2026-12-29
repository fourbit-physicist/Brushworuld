# look.py: a field as a surface (surface nets on a grid that is finer about her head), and pictures of it from all around.
import numpy as np
def axis(a,b,fa,fb,fine,coarse):
    out=[a]
    while out[-1]<b:
        v=out[-1]; d=0 if fa<=v<=fb else min(abs(v-fa),abs(v-fb)); out.append(v+fine+(coarse-fine)*min(d/.06,1))
    return np.array(out)
def net(D,X,Y,Z):
    s=D<0; n=np.zeros([k-1 for k in D.shape],np.int8)
    for i in(0,1):
        for j in(0,1):
            for k in(0,1): n+=s[i:D.shape[0]-1+i,j:D.shape[1]-1+j,k:D.shape[2]-1+k]
    c=np.argwhere((n>0)&(n<8)); idx=-np.ones(n.shape,np.int64); idx[tuple(c.T)]=np.arange(len(c)); A=(X,Y,Z); acc=np.zeros((len(c),3)); cnt=np.zeros(len(c))
    corner=lambda o:D[c[:,0]+o[0],c[:,1]+o[1],c[:,2]+o[2]]; pos=lambda o:np.stack([A[t][c[:,t]+o[t]] for t in range(3)],1)
    for ax in range(3):
        for a in(0,1):
            for b in(0,1):
                o=[0,0,0]; o[(ax+1)%3]=a; o[(ax+2)%3]=b; q=o.copy(); q[ax]=1; u,v=corner(o),corner(q); m=(u<0)!=(v<0); t=np.where(m,u/np.where(m,u-v,1),0)[:,None]; acc+=np.where(m[:,None],pos(o)*(1-t)+pos(q)*t,0); cnt+=m
    V=acc/cnt[:,None]; F=[]
    for ax in range(3):
        b1,b2=(ax+1)%3,(ax+2)%3; sl=[slice(None)]*3; sl2=[slice(None)]*3; sl[ax]=slice(0,-1); sl2[ax]=slice(1,None); s0,s1=s[tuple(sl)],s[tuple(sl2)]; e=np.argwhere(s0!=s1); e=e[(e[:,b1]>0)&(e[:,b2]>0)&(e[:,b1]<D.shape[b1]-1)&(e[:,b2]<D.shape[b2]-1)]
        def at(d1,d2): g=e.copy(); g[:,b1]-=d1; g[:,b2]-=d2; return idx[tuple(g.T)]
        a,b,c_,d=at(1,1),at(0,1),at(0,0),at(1,0); f=s0[tuple(e.T)]; F+=[np.where(f[:,None],np.stack([a,b,c_],1),np.stack([a,c_,b],1)),np.where(f[:,None],np.stack([a,c_,d],1),np.stack([a,d,c_],1))]
    F=np.concatenate(F); return V,F[(F>=0).all(1)]
def normals(V,F):
    n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); N=np.zeros_like(V)
    for i in range(3):
        for t in range(3): N[:,t]+=np.bincount(F[:,i],n[:,t],len(V))
    return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
def pictures(V,F,col,path,yaws,mid=(-.05,1.22,1.97),span=1.25,s=700,tilt=0):
    from PIL import Image
    N=normals(V,F); k=(np.array([[1,0,0],[0,1,0],[0,0,1],[.5,.5,0],[0,.5,.5],[.5,0,.5],[.34,.33,.33]])); P=np.concatenate([(V[F]*w[None,:,None]).sum(1) for w in k]); M=np.concatenate([(N[F]*w[None,:,None]).sum(1) for w in k]); C=np.concatenate([(col[F]*w[None,:,None]).sum(1) for w in k]); M/=np.linalg.norm(M,axis=1,keepdims=True); im=[]
    for yaw in yaws:
        a=np.radians(yaw); c,q=np.cos(a),np.sin(a); R=np.array([[c,0,-q],[0,1,0],[q,0,c]]).T; r=(P-mid)@R; m=M@R; l=.22+.78*np.clip(m@(np.array([-.45,.6,-.66])),0,1); X=((r[:,0]/span+.5)*s).astype(int); Y=((.5-r[:,1]/span)*s).astype(int); ok=(m[:,2]<.05)&(X>=0)&(X<s)&(Y>=0)&(Y<s); o=np.argsort(-r[ok,2]); I=np.full((s,s,3),.30); I[Y[ok][o],X[ok][o]]=(C[ok]*l[ok,None])[o]; im.append(I)
    h=(len(im)+1)//2 if len(im)>4 else len(im); im+= [im[0]*0]*((-len(im))%h); Image.fromarray((np.clip(np.concatenate([np.concatenate(im[i:i+h],1) for i in range(0,len(im),h)]),0,1)*255).astype("uint8")).save(path,quality=90)
