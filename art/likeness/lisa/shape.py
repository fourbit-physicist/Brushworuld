# shape.py: how far away each point of her is, along the painter's line of sight. In panel units (1000 wide), one sample per unit.
import numpy as np, sys; from PIL import Image, ImageDraw; from scipy import ndimage as nd; from scipy.sparse import coo_matrix; from scipy.sparse.linalg import spsolve
import os; S=os.environ["LUCID_LISA_WORK"].rstrip("/")+"/lisa4/"; W,H=1000,1490; F=3193.; EX,EY=500.,395.
def poly(p,soft=0):
    # through its points as a smooth closed curve
    p=np.array(p,float); n=len(p); t=np.linspace(0,n,n*12,endpoint=False); i=t.astype(int); f=(t-i)[:,None]; q=lambda k:p[(i+k)%n]
    c=.5*(2*q(0)+(q(1)-q(-1))*f+(2*q(-1)-5*q(0)+4*q(1)-q(2))*f**2+(3*q(0)-q(-1)-3*q(1)+q(2))*f**3)
    m=Image.new("L",(W*3,H*3)); ImageDraw.Draw(m).polygon([tuple(v) for v in c*3],fill=255); m=np.asarray(m.resize((W,H),Image.BOX)).astype(np.float32)/255
    return nd.gaussian_filter(m,soft) if soft else m
def depth(n,box):
    d=np.fromfile(S+f"d_{n}.f32",np.float32).reshape(392,518); k=2048/1100; b=[v*1000/1100 for v in box]; o=np.full((H,W),np.nan,np.float32)
    x0,y0,x1,y1=b; ys,xs=np.mgrid[0:H,0:W]; inb=(xs>=x0)&(xs<x1-1)&(ys>=y0)&(ys<y1-1); u=(xs[inb]-x0)/(x1-x0)*517; v=(ys[inb]-y0)/(y1-y0)*391
    o[inb]=nd.map_coordinates(d,[v,u],order=1); return o
dall=depth("all",(0,0,1100,1639)); dhead=depth("head",(300,130,800,830)); dface=depth("face",(370,210,680,640)); dhand=depth("hands",(80,1100,900,1490))
# --- outlines, read off the grid
head=poly([(505,139),(560,148),(605,168),(640,204),(661,245),(673,290),(679,340),(684,395),(694,440),(699,500),(700,560),(690,640),(676,700),(640,735),(600,745),(585,700),(588,640),(590,580),(578,540),(545,530),(505,540),(465,540),(440,530),(430,560),(415,592),(395,630),(368,675),(348,712),(318,735),(308,690),(318,640),(326,590),(325,540),(318,500),(319,450),(320,400),(323,350),(327,300),(340,258),(364,238),(378,210),(405,175),(450,149)])
face=poly([(452,204),(520,208),(550,226),(568,260),(576,300),(577,350),(574,400),(572,450),(562,490),(538,516),(505,533),(465,533),(432,518),(400,494),(376,462),(366,425),(360,390),(358,345),(360,300),(364,255),(380,224),(410,208)])
if __name__=="__main__":
    print("face range",np.nanmin(dface[face>.9]),np.nanmax(dface[face>.9]))
    for n,(x,y) in dict(nose=(450,418),bridge=(445,345),eyeL=(400,346),eyeR=(505,344),cheekL=(385,410),cheekR=(520,410),lip=(447,458),chin=(447,512),brow=(450,300),top=(450,215),jawR=(560,440),templeR=(565,320),templeL=(364,320),edgeL=(366,425),under=(470,545)).items(): print(n,round(float(dface[y,x]),3) if dface[y,x]==dface[y,x] else None,round(float(dhead[y,x]),3))
