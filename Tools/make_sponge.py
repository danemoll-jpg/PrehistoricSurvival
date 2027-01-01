"""Skins for the Cambrian sea floor: the woven wall of a glass sponge, the leathery bag of a chancelloriid, the fine mud. Drawn, nothing downloaded."""
import numpy as np, pathlib
from PIL import Image
from scipy import ndimage as nd
O=pathlib.Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Textures"; N=1024; rng=np.random.default_rng(518)
Y,X=np.mgrid[0:N,0:N]/N
def noise(f,seed):
    r=np.random.default_rng(seed); a=np.zeros((N,N)); w=1
    for o in range(5):
        k=f*2**o
        if k>N//2: break
        g=r.random((k,k)); g=np.pad(g,2,mode='wrap'); z=nd.zoom(g,N/k,order=3); c=int(2*N/k); a+=w*z[c:c+N,c:c+N]; w*=.5
    a-=a.min(); return a/a.max()
def nrm(h,k): hx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; hy=(np.roll(h,-1,0)-np.roll(h,1,0))*k; n=np.stack([-hx,hy,np.ones_like(h)],2); n/=np.linalg.norm(n,axis=2,keepdims=True); return ((n*.5+.5)*255).astype(np.uint8)
def save(n,c,h,k): Image.fromarray((np.clip(c,0,1)*255).astype(np.uint8)).save(O/f"{n}_a.png"); Image.fromarray(nrm(h,k)).save(O/f"{n}_n.png")
def rib(u,w): d=np.abs((u%1)-.5)*2; return np.clip(1-(1-d)/w,0,1)**.7   # a thread in the middle of every cell edge
w1=noise(6,1); w2=noise(24,2); uu=X+.022*(w1-.5)+.006*(w2-.5); vv=Y+.03*(w2-.5)+.02*(w1-.5)
long_=rib(uu*26,.42); cross=rib(vv*30,.26)*.5; dia=np.maximum(rib((uu*12+vv*10),.16),rib((uu*12-vv*10),.16))*.32
h=np.maximum.reduce([long_,cross,dia]); h=nd.gaussian_filter(h,1.1,mode='wrap')*.8+.25*w2; h/=h.max()
c=(.34+.62*h)[...,None]*np.array([.90,.78,.58])*(.82+.36*w1)[...,None]; pit=np.clip(1-h*2.2,0,1)[...,None]; c=c*(1-pit*.62)+np.array([.10,.05,.03])*pit*.5
save("sponge",c,h,4.5)
# the bag of a chancelloriid: small soft warts
p=rng.random((900,2)); pts=np.concatenate([p+np.array(o) for o in [(0,0),(1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,-1),(1,-1),(-1,1)]])
from scipy.spatial import cKDTree
d,_=cKDTree(pts).query(np.stack([X.ravel(),Y.ravel()],1),k=2); cell=(d[:,1]-d[:,0]).reshape(N,N)*40; h=np.clip(cell,0,1)**.6*.8+.3*w2; h/=h.max()
save("bag",(.45+.5*h)[...,None]*np.array([.80,.56,.50])*(.8+.4*w1)[...,None],h,5)
# fine mud with crumbs and the trails of worms
h=.55*noise(8,5)+.3*noise(48,6)+.25*noise(160,7)
tr=np.zeros((N,N))
for k in range(34):
    x,y=rng.random(2)*N; a=rng.random()*6.28; w=rng.uniform(2,5)
    for i in range(int(rng.uniform(150,700))):
        a+=rng.normal(0,.09); x+=np.cos(a); y+=np.sin(a); tr[int(y)%N,int(x)%N]=max(tr[int(y)%N,int(x)%N],w)
t=np.zeros((N,N))
for w in (2.2,3.4): t=np.maximum(t,np.clip(nd.gaussian_filter((tr>0).astype(float),w,mode='wrap')*w*3.2,0,1))
h=h/h.max(); h=h-.15*t+.08*np.clip(nd.gaussian_filter((tr>0).astype(float),6,mode='wrap')*14-t,0,1)
gr=(nd.gaussian_filter(rng.random((N,N)),1.0,mode='wrap')); gr=(gr-gr.min())/(gr.max()-gr.min()); h=h+.18*gr; h-=h.min(); h/=h.max()
c=(.40+.55*h)[...,None]*np.array([.66,.57,.43])*(.86+.28*w1)[...,None]; save("seamud",c,h,7)
im=Image.open(O/"seamud_a.png").convert("RGB"); im.putalpha(Image.fromarray((np.clip(h,0,1)*255).astype(np.uint8))); im.save(O/"seamud_a.png"); print("done")
