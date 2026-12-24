"""The river's ground, drawn by arithmetic (no pictures needed): mud, gravel and dried, cracked mud. Colour + height in alpha, and a normal map; all tile."""
import numpy as np, pathlib
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
O=pathlib.Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Textures"; N=1024; r=np.random.default_rng(375)
def noise(s): a=nd.gaussian_filter(r.standard_normal((N,N)),s,mode="wrap"); return a/a.std()
def cells(n,jit=1):
    p=r.random((n,2))*N; q=np.concatenate([p+[dx*N,dy*N] for dx in(-1,0,1) for dy in(-1,0,1)]); y,x=np.mgrid[:N,:N]; w=noise(9)*jit*3, noise(9)*jit*3
    d,i=cKDTree(q).query(np.stack([(y+w[0]).ravel(),(x+w[1]).ravel()],1),k=2); return d[:,0].reshape(N,N),d[:,1].reshape(N,N),(i[:,0]%n).reshape(N,N)
def save(n,rgb,h,k):
    lo,hi=np.percentile(h,(.5,99.5)); h=np.clip((h-lo)/(hi-lo),0,1); dx=nd.sobel(h,1,mode="wrap"); dy=nd.sobel(h,0,mode="wrap"); m=np.stack([-dx*k,dy*k,np.ones_like(h)],2); m/=np.linalg.norm(m,axis=2,keepdims=True)
    Image.fromarray((np.dstack([np.clip(rgb,0,1),h])*255).astype(np.uint8),"RGBA").save(O/f"{n}_a.png"); Image.fromarray(((m*.5+.5)*255).astype(np.uint8)).save(O/f"{n}_n.png"); print(n,h.mean())
C=lambda *a: np.array(a)[None,None,:]
# mud: soft lumps, worm casts, pits, flecks of rotted plants
big,mid,fin=noise(40),noise(11),noise(2.2); h=big*.5+mid*.55+fin*.16; d1,d2,_=cells(420); pit=np.exp(-(d1/6)**2); h-=pit*1.6; d3,_,_=cells(260); h+=np.exp(-(d3/9)**2)*1.1
t=np.clip(.5+.16*mid+.10*fin+.12*big,0,1)[...,None]; c=C(.20,.155,.105)*(1-t)+C(.40,.33,.235)*t; c*=1-.45*pit[...,None]; fl=(nd.gaussian_filter(r.standard_normal((N,N)),(1.1,3.4),mode="wrap")); fl=np.clip(fl/fl.std()-2.1,0,1)[...,None]; c=c*(1-fl*.75)+C(.10,.07,.045)*fl*.75; save("mud",c,h,2.0)
# gravel: pebbles of three sizes over sand
H=noise(3)*.05; c=np.repeat((.34+.05*noise(2)+.03*noise(30))[...,None],3,2)*C(1.05,.93,.76)
for n,s in((2600,.62),(900,.7),(240,.74)):
    d1,d2,i=cells(n,1); e=np.clip((d2-d1)/(d2+d1+1e-3)*1.75,0,1); on=r.random(n)<s; dome=np.sqrt(np.clip(e*(2-e),0,1))*on[i]; g=(.26+.24*r.random(n))[i]; tone=np.stack([1+.035*r.standard_normal(n),np.ones(n),1-.05*np.abs(r.standard_normal(n))],1)[i]; k=(dome>.56)[...,None]; col=(g*(.8+.25*dome)+.02*fin)[...,None]*tone*C(1.02,.96,.86); c=np.where(k,col,c*(1-.25*(dome[...,None]>0.02))); H=np.where(k[...,0],dome*(1.6-.0004*n)+.2,H)
save("gravel",c,H,2.4)
# dried mud: plates curling up at their edges, dark cracks between
d1,d2,i=cells(95,2.2); w=d2-d1; crack=np.clip(1-w/7,0,1); d3,d4,_=cells(520,1.5); fine=np.clip(1-(d4-d3)/2.6,0,1)*.45*(w>6); curl=np.exp(-((w-13)/9)**2); h=curl*.55-crack*2.6-fine*.8+mid*.12+fin*.06
t=np.clip(.55+.10*mid+.07*fin+.25*curl+.10*r.standard_normal(95)[i],0,1)[...,None]; c=C(.34,.28,.205)*(1-t)+C(.60,.52,.40)*t; c*=1-.80*np.clip(crack+fine*.6,0,1)[...,None]; save("cracked",c,h,2.3)
