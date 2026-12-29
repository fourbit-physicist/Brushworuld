import numpy as np; from PIL import Image; from scipy import ndimage as nd
Image.MAX_IMAGE_PIXELS=None
import os; S=os.environ["LUCID_LISA_WORK"].rstrip("/")+"/"   # the work folder: lisa2/clean.png is the panel without its cracks, lisa2/layers.npz her outline
im=Image.open(S+"lisa2/clean.png").convert("RGB").crop((0,0,4000,3760)).resize((2000,1880),Image.LANCZOS); a=np.asarray(im)
d=np.load(S+"lisa2/layers.npz"); h=np.maximum(d["head"],d["body"])[:940]>.5
her=nd.binary_dilation(h,iterations=9); yy,xx=np.mgrid[0:940,0:1000]
# the veil beside her cheek, wider than her outline
V=[(362,236),(345,250),(330,263),(318,285),(313,310),(312,335),(317,352),(308,369),(301,392),(300,420),(303,450),(304,480),(308,510),(316,540),(326,566)]
v=np.interp(yy[:,0],[p[1] for p in V],[p[0] for p in V]); her|=(yy>225)&(yy<575)&(xx>v[:,None]-9)&(xx<500)
np.savez(S+"lisa_land/src.npz",a=a,her=her); b=a.copy(); m=np.kron(her,np.ones((2,2),bool)); b[m]=(b[m]*.35).astype("uint8")+np.array([90,0,60],"uint8"); Image.fromarray(b).resize((1400,1316)).save(S+"lisa_land/src.jpg",quality=90)
