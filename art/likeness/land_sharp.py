# land_sharp.py: her valley at the full detail of the panel. Run after land_source.py, before land.py. It writes src2.npz, which land.py takes.
import os,numpy as np; from PIL import Image; from scipy import ndimage as nd
S=os.environ["LUCID_LISA_WORK"].rstrip("/")+"/"   # lisa2/orig3000.png is the panel, 3000 across; lisa_land/src.npz comes from land_source.py
d=np.load(S+"lisa_land/src.npz"); a=d["a"].astype(np.float32); o=np.asarray(Image.open(S+"lisa2/orig3000.png").convert("RGB"))
# Cracks are thin and dark, losses thin and pale: both are taken out at full size, before anything is made smaller.
q=np.stack([nd.median_filter(o[:,:,c],size=(7,7)) for c in range(3)],-1); lo,lm=o.astype(np.float32).mean(-1),q.astype(np.float32).mean(-1)
bad=np.clip((np.abs(lo-lm)-5)/9,0,1)[...,None]; o=o*(1-bad)+q*bad
o=np.asarray(Image.fromarray(o.astype("uint8")).resize((2000,round(o.shape[0]*2000/o.shape[1])),Image.LANCZOS)).astype(np.float32)[:a.shape[0]]
B=lambda x,s:np.stack([nd.gaussian_filter(x[...,c],s) for c in range(3)],-1)
np.savez(S+"lisa_land/src2.npz",a=np.clip(B(a,24)+(o-B(o,24)),0,255).astype("uint8"),her=d["her"])   # the clean colors, with the panel's own detail
