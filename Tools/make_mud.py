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
# sand: grains, faint wind ripples that wander, small stones. Red-brown, as the beds of the Karoo are
r=np.random.default_rng(251); y,x=np.mgrid[:N,:N]/N*2*np.pi; big,mid,fin,gr=noise(45),noise(12),noise(2),noise(.8); ph=14*y+1.5*np.sin(x*2+.6*big)+.55*big+.35*mid; rip=np.sin(ph)+.28*np.sin(2*ph+.8); rip*=np.clip(.62+.30*noise(60),0,1); d1,d2,i=cells(700,1); sz=2.2+4.2*r.random(700)[i]**3; peb=np.clip(1-d1/sz,0,1); on=(r.random(700)<.5)[i]; peb=np.sqrt(peb)*on
h=rip*.42+mid*.16+fin*.10+gr*.09+peb*1.1; t=np.clip(.5+.13*rip+.10*mid+.10*fin+.13*gr,0,1)[...,None]; c=C(.40,.285,.200)*(1-t)+C(.69,.54,.395)*t; k=np.clip(peb*3,0,1)[...,None]; c=c*(1-k)+(C(.42,.33,.27)*(.6+.7*r.random(700)[i])[...,None]*(.7+.4*peb[...,None]))*k; save("sand",c,h,.85)
# earth cut by claws: clods, crumbs, stones, dead rootlets
big,mid,fin,gr=noise(36),noise(9),noise(2.4),noise(.9); d1,d2,i=cells(520,3); clod=np.clip((d2-d1)/26,0,1)**.6; h=clod*.9+mid*.45+fin*.28+gr*.1; t=np.clip(.42+.12*mid+.12*fin+.09*gr+.16*(clod-.5),0,1)[...,None]; c=C(.215,.118,.072)*(1-t)+C(.50,.315,.20)*t; c*=(.72+.28*clod)[...,None]
d3,d4,i=cells(240,1.5); s1=3+11*r.random(240)[i]**2.5; st=np.sqrt(np.clip(1-(d3/s1)**2,0,1))*(r.random(240)<.55)[i]; k=np.clip(st*4,0,1)[...,None]; c=c*(1-k)+(C(.46,.38,.31)*(.55+.75*r.random(240))[i][...,None]*(.6+.5*st[...,None]))*k; h=h*(1-k[...,0]*.7)+st*2.0
rt=np.zeros((N,N))
for _ in range(46):
    p=r.random(2)*N; a=r.random()*6.28; L=int(120+r.random()*260); w=r.standard_normal(L).cumsum()*.035
    for q in range(L): rt[int(p[0])%N,int(p[1])%N]=1; p+=np.array([np.sin(a+w[q]),np.cos(a+w[q])])
rt=np.clip(nd.gaussian_filter(rt,1.1,mode="wrap")*4.2,0,1); c=c*(1-rt[...,None]*.8)+C(.36,.27,.18)*rt[...,None]*.8; h+=rt*.7; save("earth",c,h,2.4)
# rock: weathered sandstone in thin beds
big,mid,fin,gr=noise(50),noise(10),noise(2),noise(.8); bed=np.sin(y*11+.5*big+.15*mid)+.5*np.sin(y*27+.9*big); d1,d2,_=cells(26,1.6); cr=np.clip(1-(d2-d1)/4,0,1)*np.clip(.4+.6*noise(70),0,1); h=bed*.4+mid*.4+fin*.2+gr*.08-cr*1.5; t=np.clip(.5+.13*bed+.11*mid+.08*fin+.06*gr,0,1)[...,None]; c=C(.27,.20,.155)*(1-t)+C(.56,.44,.34)*t; li=np.clip(noise(16)*.9+fin*.5-1.35,0,1)[...,None]; c=c*(1-li*.7)+C(.50,.49,.40)*li*.7; c*=(1-.6*cr)[...,None]; save("rock",c,h,2.4)
