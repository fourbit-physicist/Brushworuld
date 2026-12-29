# pack_leonardo.py: Leonardo's heads as numbers and one picture, in the order of LeonardoFaces.cs. Four across, three down.
import sys,os,struct,numpy as np; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from PIL import Image; from scipy import ndimage as nd
S=os.environ["LUCID_FACES_WORK"].rstrip("/")+"/"; ks=sys.argv[1:] or "201 202 203".split(); nu,nv,N=113,89,512
iu,iv=np.linspace(0,N-1,nu),np.linspace(0,N-1,nv); out=[struct.pack("<iii",len(ks),nu,nv)]; at=np.zeros((1536,2048,3),np.uint8)
for i,k in enumerate(ks):
    d=np.load(S+f"head-{k}.npz"); P=d["P"].copy(); P[:,0]=P[:,-1]=(P[:,0]+P[:,-1])/2; P[0]=P[0].mean(0); P[-1]=P[-1].mean(0); y,x=np.meshgrid(iv,iu,indexing="ij")
    g=np.stack([nd.map_coordinates(P[...,c],[y,x],order=1) for c in range(3)],-1); out.append((np.clip(g/.2,-1,1)*32767).round().astype("<i2").tobytes())
    T=d["T"].astype(float); e=np.clip(1-np.minimum(np.arange(N),N-1-np.arange(N))/34,0,1)[None,:,None]*.5; T=T*(1-e)+T[:,::-1]*e
    at[(i//4)*N:(i//4)*N+N,(i%4)*N:(i%4)*N+N]=np.clip(T,0,255).astype(np.uint8)[::-1]
Image.fromarray(at).save(S+"faces-leonardo.jpg",quality=93,subsampling=0); open(S+"faces-leonardo.bytes","wb").write(b"".join(out))
