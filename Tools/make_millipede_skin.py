"""Skin for Tools/Blender/millipede.py: v 0-.5 the plates (groove to edge), v .75 the legs."""
import pathlib, numpy as np
from PIL import Image
from scipy import ndimage as nd
O=pathlib.Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Food/millipede"; O.mkdir(parents=True,exist_ok=True); S=512; r=np.random.default_rng(4); n=lambda s:(lambda q:(q-q.min())/(q.max()-q.min()))(nd.gaussian_filter(r.random((S,S)),s,mode='wrap'))
v=np.linspace(0,1,S)[:,None]*np.ones((1,S)); u=np.linspace(0,1,S)[None]*np.ones((S,1)); side=np.abs(u-.5)*2  # 0 underneath .. 1 on top
g=n(3)*.5+n(12)*.5; dark=np.array([44,26,17.]); mid=np.array([96,52,28.]); pale=np.array([176,128,72.]); k=np.clip(v/.42,0,1)[...,None]; c=dark*(1-k)+mid*k; e=np.clip((v-.40)/.07,0,1)[...,None]; c=c*(1-e)+pale*e; c*=(.65+.7*g)[...,None]; belly=np.clip((.35-side)/.2,0,1)[...,None]; c=c*(1-belly*.6)+np.array([150,120,85.])*belly*.6
leg=v>.6; c[leg]=(np.array([150,96,52.])*(.7+.6*g)[...,None])[leg]; Image.fromarray(np.clip(c,0,255).astype(np.uint8)[::-1]).save(O/"millipede_a.png")
h=g*2+n(1.5); q=np.stack([-nd.sobel(h,1)*.25,nd.sobel(h,0)*.25,np.ones_like(h)],2); q/=np.linalg.norm(q,axis=2,keepdims=True); Image.fromarray(((q*.5+.5)*255).astype(np.uint8)[::-1]).save(O/"millipede_n.png"); Image.fromarray(np.clip(70+90*g,0,255).astype(np.uint8)[::-1]).convert("RGB").save(O/"millipede_r.png")

# the worm: pink-brown, a little shiny, a paler band
W=O.parent/"worm"; W.mkdir(exist_ok=True); r2=np.clip(1-np.abs(v-.25)/.25,0,1)[...,None]; c=(np.array([120,62,48.])*(1-r2)+np.array([168,98,78.])*r2)*(.75+.5*g)[...,None]
Image.fromarray(np.clip(c,0,255).astype(np.uint8)[::-1]).save(W/"worm_a.png"); Image.open(O/"millipede_n.png").save(W/"worm_n.png"); Image.fromarray(np.full((S,S),60,np.uint8)).convert("RGB").save(W/"worm_r.png")
