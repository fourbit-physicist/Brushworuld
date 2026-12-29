# figure.py: a seated woman of true proportions, dressed. Everything in meters in the painter's frame: x right, y up, z away from him.
# She sits on a chair that opens to the painter's left; her hips face there, her ribs come half way round, her head nearly all the way.
import numpy as np
f32=np.float32
def rot(p,yaw):   # to a frame whose -z is where the part faces; yaw in degrees toward the painter's left
    a=np.radians(yaw); c,s=np.cos(a),np.sin(a); return p[0]*c-p[2]*s,p[1],p[0]*s+p[2]*c
def facing(yaw): a=np.radians(yaw); return np.array([-np.sin(a),0,-np.cos(a)])
def left(yaw): a=np.radians(yaw); return np.array([np.cos(a),0,-np.sin(a)])
def add(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def cut(a,b,k): return -add(-a,-b,k)
def cap(p,a,b,ra,rb):
    a,b=np.array(a,float),np.array(b,float); d=b-a; t=np.clip(sum((p[i]-a[i])*d[i] for i in range(3))/(d@d),0,1); return np.sqrt(sum((p[i]-a[i]-t*d[i])**2 for i in range(3)))-(ra+(rb-ra)*t)
def ell(p,c,r,yaw=0):
    q=rot([p[i]-c[i] for i in range(3)],yaw); k=np.sqrt(sum((q[i]/r[i])**2 for i in range(3))); g=np.sqrt(sum((q[i]/r[i]**2)**2 for i in range(3))); return k*(k-1)/np.maximum(g,1e-4)
def loft(p,rows,n=2.2):
    # rows from the top down: y, middle x, middle z, half width, half depth, yaw. A body in cross sections, each turned its own way.
    from scipy.interpolate import PchipInterpolator as PI
    R=np.array(sorted(rows),float); y=np.clip(p[1],R[0,0],R[-1,0]); yl=p[1][0,:,0] if p[1].ndim==3 else p[1].ravel(); v=np.clip(yl,R[0,0],R[-1,0]); c=[PI(R[:,0],R[:,i])(v) for i in range(1,6)]
    if p[1].ndim==3: c=[k[None,:,None] for k in c]
    else: c=[k.reshape(p[1].shape) for k in c]
    a=np.radians(c[4]); x,z=p[0]-c[0],p[2]-c[1]; u,w=x*np.cos(a)-z*np.sin(a),x*np.sin(a)+z*np.cos(a); k=(np.abs(u/c[2])**n+np.abs(w/c[3])**n)**(1/n); r=np.sqrt(u*u+w*w); side=r*(1-1/np.maximum(k,1e-3)); side=np.where(k<.2,-np.minimum(c[2],c[3])*(1-k),side)
    over=np.abs(p[1]-y); return np.where(over>0,np.sqrt(np.maximum(side,0)**2+over**2)+np.minimum(side,0)*0,side)
RIBS,HIP,HEAD=33.,78.,18.
SR=np.array([.004,1.405,1.990])-left(RIBS)*.146; SL=np.array([.004,1.405,1.990])+left(RIBS)*.158     # the ends of her shoulders
ER,EL=np.array([-.230,1.192,1.925]),np.array([.212,1.120,1.880])                                         # her elbows
def bare():
    """Her body alone, to judge the proportions: name -> field."""
    return dict(
     skull=lambda p:add(ell(p,(.012,1.672,1.966),(.074,.094,.094),HEAD),ell(p,(-.010,1.600,1.925),(.052,.070,.064),HEAD),.03),
     neck=lambda p:add(cap(p,(.012,1.60,1.978),(.006,1.44,2.004),.049,.056),np.minimum(cap(p,(.008,1.485,2.012),SR+[.02,.012,0],.040,.040),cap(p,(.008,1.485,2.012),SL+[-.02,.012,0],.040,.040)),.05),
     torso=lambda p:loft(p,[(1.455,.004,2.000,.075,.052,RIBS),(1.425,.004,1.996,.145,.062,RIBS),(1.37,.004,1.992,.158,.090,RIBS),(1.29,.006,1.985,.146,.106,36),(1.20,.012,1.982,.128,.096,44),(1.12,.020,1.982,.122,.092,54),(1.02,.034,1.982,.158,.112,68),(.93,.040,1.980,.180,.122,HIP),(.87,.040,1.980,.170,.115,HIP)]),
     bust=lambda p:add(ell(p,np.array([.004,1.285,1.985])+facing(RIBS)*.062-left(RIBS)*.062,(.064,.066,.058),RIBS),ell(p,np.array([.004,1.285,1.985])+facing(RIBS)*.062+left(RIBS)*.062,(.064,.066,.058),RIBS),.06),
     arms=lambda p:np.minimum(add(cap(p,SR,ER,.050,.041),ell(p,SR,(.056,.056,.056)),.02),add(cap(p,SL,EL,.050,.041),ell(p,SL,(.056,.056,.056)),.02)),
     thighs=lambda p:np.minimum(cap(p,(.02,.935,1.90),(-.42,.945,1.870),.080,.058),cap(p,(.03,.935,2.06),(-.42,.945,2.075),.080,.058)),
     shins=lambda p:np.minimum(cap(p,(-.42,.945,1.870),(-.47,.45,1.90),.055,.040),cap(p,(-.42,.945,2.075),(-.47,.45,2.05),.055,.040)))
FLOOR=.372; CHAIR=(.0,.0)
def ridge(a,n,seed): return np.sin(a*n+seed+1.3*np.sin(a*3+seed)+.8*np.sin(a*5.0))*(.65+.35*np.sin(a*7+2*seed))
def dressed(p):
    """What is seen: hair (with the veil on it), skin and cloth, each its own field."""
    B={k:f(p) for k,f in bare().items()}
    body=add(B["torso"],B["bust"]-.004,.05); body=add(body,B["neck"],.045); skin=body
    arm_r=add(cap(p,SR,ER,.056,.070),cap(p,ER+[.0,.005,0],ER+[.03,.02,-.07],.064,.054),.03); arm_l=add(cap(p,SL,EL,.064,.070),cap(p,EL,EL+[-.05,.005,-.03],.068,.056),.03)
    cloth=add(body-.010+.05*np.clip((p[1]-1.44)/.04,0,1),add(B["arms"]-.012,np.minimum(arm_r,arm_l),.02),.030)
    # the mantle: over both shoulders, down her back in one fall and round her left arm, then into the chair
    back=loft(p,[(1.44,.012,2.030,.120,.045,RIBS),(1.38,.016,2.020,.180,.075,RIBS),(1.28,.024,2.012,.206,.092,36),(1.16,.026,2.000,.226,.108,42),(1.04,.024,1.990,.236,.130,50),(.95,.020,1.985,.240,.150,60),(.88,.020,1.985,.240,.155,62)],2.1)
    fallen=np.minimum(cap(p,EL+[.022,-.01,.03],(.238,.93,1.955),.062,.058),cap(p,ER+[.0,-.02,.02],(-.215,.97,1.935),.072,.110)); back=add(back,fallen,.08)
    ang=np.arctan2(p[0]-.02,p[2]-1.94); hang=np.clip((1.40-p[1])/.32,0,1); hang=hang*hang*(3-2*hang)
    back=back-hang*(.0110*ridge(ang,11,.4)+.0050*ridge(ang,21,2.1))
    cloth=add(cloth,back,.045)
    # her skirts: over the thighs, off the knees, down to the boards in folds that open
    th=add(B["thighs"][0:],B["thighs"],.01); lap=add(cap(p,(.0,.935,1.90),(-.42,.950,1.870),.092,.074),cap(p,(.0,.935,2.05),(-.42,.950,2.075),.092,.074),.14)
    fall=loft(p,[(1.00,-.425,1.972,.105,.030,90),(.93,-.430,1.972,.165,.070,90),(.80,-.435,1.972,.185,.095,90),(.60,-.440,1.972,.215,.125,90),(.42,-.445,1.972,.255,.165,90),(FLOOR,-.445,1.972,.265,.175,90)],2.2)
    under=loft(p,[(.93,-.20,1.975,.150,.190,90),(.80,-.21,1.975,.150,.190,90),(.60,-.25,1.975,.165,.180,90),(FLOOR,-.28,1.975,.200,.195,90)],2.4)
    a2=np.arctan2(p[2]-1.972,p[0]+.36); drop=np.clip((.93-p[1])/.30,0,1); wave=drop*(.016*ridge(a2,11,1.7)+.008*ridge(a2,21,.3)); a3=p[2]*0+p[0]; lapw=.0035*np.sin(p[0]*46+7*np.sin(p[2]*9)+p[2]*20)
    cloth=add(cloth,add(lap-lapw,add(fall-wave,under-wave*.8,.10),.06),.10)
    # hair: parted over the skull, falling behind the ears to the shoulders, the thin veil lying on all of it
    s_=B["skull"]
    fallh=loft(p,[(1.776,.008,1.968,.022,.024,HEAD),(1.766,.008,1.968,.050,.055,HEAD),(1.745,.008,1.969,.075,.083,HEAD),(1.71,.007,1.972,.093,.103,HEAD),(1.66,.006,1.976,.101,.108,HEAD),(1.60,.005,1.987,.104,.099,HEAD),(1.54,.004,2.002,.106,.084,20),(1.48,.004,2.022,.116,.076,24),(1.42,.006,2.046,.118,.068,28),(1.36,.010,2.064,.120,.058,30),(1.30,.014,2.078,.106,.046,32),(1.24,.016,2.084,.078,.034,32),(1.20,.016,2.086,.045,.022,32)],2.1)
    ah=np.arctan2(p[0]-.006,p[2]-1.95); w=np.clip((1.70-p[1])/.25,0,1); w=w+1.1*np.clip((1.42-p[1])/.2,0,1); fallh=fallh-w*(.0045*ridge(ah,13,.9)+.0022*ridge(ah,27,.2))
    lock_r=add(cap(p,(-.086,1.64,1.968),(-.093,1.515,1.978),.022,.025),cap(p,(-.093,1.515,1.978),(-.088,1.395,1.972),.025,.007),.03); lock_l=add(cap(p,(.090,1.62,1.945),(.090,1.500,1.930),.020,.028),cap(p,(.090,1.500,1.930),(.072,1.415,1.900),.028,.012),.03)
    hair=add(fallh,np.minimum(lock_r,lock_l),.03)
    return dict(skin=skin,cloth=cloth,hair=hair,skull=s_)
