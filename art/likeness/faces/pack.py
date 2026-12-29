# pack.py: the eleven heads as numbers and one picture with what each wears.
import sys,struct,numpy as np; from PIL import Image; sys.path.insert(0,__file__.rsplit("/",1)[0]); from fit import *
nu,nv=113,89; ks="042 073 079 082 105 027 081 031 112 098 040".split(); iu=np.linspace(0,NU-1,nu); iv=np.linspace(0,NV-1,nv); out=[struct.pack("<iii",len(ks),nu,nv)]; at=np.zeros((1536,2048,3),np.uint8)
for i,k in enumerate(ks):
    d=np.load(S+f"head-{k}.npz"); P=d["P"].copy(); P[:,0]=P[:,-1]=(P[:,0]+P[:,-1])/2; P[0]=P[0].mean(0); P[-1]=P[-1].mean(0); y,x=np.meshgrid(iv,iu,indexing="ij"); g=np.stack([nd.map_coordinates(P[...,c],[y,x],order=1) for c in range(3)],-1); out.append((np.clip(g/.2,-1,1)*32767).round().astype("<i2").tobytes()); T=d["T"].astype(float); e=np.clip(1-np.minimum(np.arange(512),511-np.arange(512))/34,0,1)[None,:,None]*.5; T=T*(1-e)+T[:,::-1]*e; d=dict(T=np.clip(T,0,255).astype(np.uint8)); at[(i//4)*512:(i//4)*512+512,(i%4)*512:(i%4)*512+512]=d["T"][::-1]
Image.fromarray(at).save(S+"van-gogh-faces.jpg",quality=92,subsampling=0); open(S+"van-gogh-faces.bytes","wb").write(b"".join(out)); P0=np.load(S+"p512.npy")
for n,p in dict(eye=(.031,-.0005),inner=(.0185,-.001),outer=(.044,-.0005),top=(.031,.0055),low=(.031,-.0068)).items():
    q=np.where(P0[...,2]>.02,np.hypot(P0[...,0]-p[0],P0[...,1]-p[1]),9); j,i=np.unravel_index(q.argmin(),q.shape); print(n,round(i/511,4),round(j/511,4))
