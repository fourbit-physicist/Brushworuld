# leonardo.py: fit.py's heads for Leonardo's people, from his own pictures. python leonardo.py 201 ...
# The finder of features is made for photographs: here they are marked by hand, on the check sheet's grid of 440.
import sys,os,json; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
import fit,numpy as np; from PIL import Image; from scipy import ndimage as nd
S=fit.S
fit.NAMES=dict(l.rstrip("\n").split("\t") for l in open(HERE+"/leonardo.txt"))
BY=json.load(open(HERE+"/leonardo.json"))
fit.WHO={k:dict(v["how"],face=v["face"],hair=tuple(v["hair"])) for k,v in BY.items()}
if "chin" in str(BY): 
    for k,v in fit.WHO.items():
        if v.get("chin"): v["chin"]=tuple(v["chin"])
def box(k): return BY[k]["box"]
def marks(k):
    # box: where the sheet lies on in/<k>.png, left, top and pixels to one of its 440
    m=BY[k]["marks"]; out=[]; put=lambda n,x,y,wt=1.: n in m and out.append((*m[n],x,y,wt))
    for s,side in((-1,"left"),(1,"right")):
        put(side+" eye inner",s*.0185,-.0010,1.3); put(side+" eye outer",s*.0440,-.0005,1.3); put(side+" eye",s*.0310,-.0005,1.6)
        put(side+" brow inner",s*.0120,.0190,.5); put(side+" brow outer",s*.0470,.0180,.5); put(side+" brow",s*.0300,.0235,.5)
        put(side+" nostril",s*.0165,-.0385,.8); put(side+" mouth",s*.0235,-.0665,1.2)
    put("nose",0,-.0450,.9); put("lip",0,-.0590,1); put("lower lip",0,-.0765,1); put("chin",0,-.1080,.7)
    b=box(k); a=np.array(out,float); a[:,0]=b[0]+a[:,0]*b[2]; a[:,1]=b[1]+a[:,1]*b[2]
    return a,np.array(BY[k]["outline"],float)*b[2]+np.array(b[:2]),b
fit.marks=marks
if __name__=="__main__":
    f=S+"p512.npy"
    if not os.path.exists(f): np.save(f,fit.surface(fit.NU,fit.NV))
    P0=np.load(f); rows=[]; up=lambda a:np.stack([nd.zoom(a[...,c],2,order=1) for c in range(a.shape[-1])],-1)
    for k in sys.argv[1:] or list(fit.WHO):
        g=fit.one(k,P0); np.savez(S+f"head-{k}.npz",P=g["P"].astype(np.float32),T=(g["T"]*255).astype(np.uint8)); p,n,t=up(g["P"]),up(fit.normals(g["P"])),up(g["T"])
        rows.append(np.concatenate([fit.sheet(k)]+[fit.draw(p,n,t,a,0,300,.27,(0,0,1)) for a in(-80,-40,0,40,80,150)],1))
    Image.fromarray((np.clip(np.concatenate(rows,0),0,1)*255).astype("uint8")).resize((2100,300*len(rows))).save(S+"fit.png")
