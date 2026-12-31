"""Bark of the coal swamps, painted by rule (alpha = height): scalebark (Lepidodendron: slanting rows of leaf cushions), ribbark (Sigillaria: upright ribs with a column of leaf scars), reedbark (Calamites: fine ribs and joints).
In the game x runs round the trunk and y along it. -> Assets/_Project/Art/Textures"""
import numpy as np, pathlib
from PIL import Image
from scipy import ndimage as nd
O=pathlib.Path(__file__).resolve().parent.parent/"Assets/_Project/Art/Textures"; S=1024; r=np.random.default_rng(318)
def n(s,t=None): q=nd.gaussian_filter(r.random((S,S)),(t or s,s),mode='wrap'); return (q-q.min())/(q.max()-q.min())
Y,X=np.mgrid[0:S,0:S]/S; ss=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
def save(name,h,c,k):
    h=(h-h.min())/(h.max()-h.min()); q=np.stack([-nd.sobel(h,1,mode='wrap')*k,nd.sobel(h,0,mode='wrap')*k,np.ones_like(h)],2); q/=np.linalg.norm(q,axis=2,keepdims=True)
    Image.fromarray(((q*.5+.5)*255).astype(np.uint8)).save(O/f"{name}_n.png"); Image.fromarray(np.dstack([np.clip(c,0,255),h*255]).astype(np.uint8),'RGBA').save(O/f"{name}_a.png")
def mix(a,b,t): return np.array(a,float)*(1-t[...,None])+np.array(b,float)*t[...,None]
fine,mid,big,fib=n(1.2),n(7),n(60),n(1.1,14)
# ---- cushions: a lattice in two offset rows; every cushion pointed above and below, a small scar with three dots above its middle, a keel down the middle
NX,NY=7,4; wx=(n(30)-.5)*.030; wy=(n(34)-.5)*.022; best=np.full((S,S),9.); U=np.zeros((S,S)); V=np.zeros((S,S)); I=np.zeros((S,S))
for o in (0,.5):
    x=(X+wx)*NX+o; y=(Y+wy)*NY+o; i=np.floor(x); j=np.floor(y); u=(x-i-.5)*2; v=(y-j-.5)*2; d=np.abs(u)**1.15+np.abs(v)**1.15; m=d<best; best=np.where(m,d,best); U=np.where(m,u,U); V=np.where(m,v,V); I=np.where(m,(i%NX)*31+(j%NY)*7+o*50,I)
tone=(np.sin(I*12.9898)*43758.5453)%1; cush=ss(1.02,.62,best); keel=np.exp(-(U/.09)**2)*ss(-.05,.25,V)*ss(.95,.6,V); sc=np.abs(U/.36)+np.abs((V+.22)/.20); scar=ss(1.05,.9,sc); rim=np.exp(-((sc-1.05)/.16)**2); dots=sum(np.exp(-(((U-a)/.045)**2+((V+.20)/.05)**2)) for a in (-.16,0,.16))
h=cush*(.62+.16*np.cos(U*1.4))+keel*.10*cush+rim*.10*cush-scar*.10-dots*.12+fine*.05+mid*.08+fib*.05; c=mix((44,36,27),(118,101,76),np.clip(cush*.9+.15*mid,0,1)); c*=(.80+.32*tone)[...,None]*(.80+.35*fine)[...,None]*(.85+.3*big)[...,None]; c=c*(1-.40*scar[...,None])+np.array([92,70,46.])*.40*scar[...,None]; g=ss(.52,.78,mid*.6+big*.5)*cush; c=c*(1-.35*g[...,None])+np.array([84,98,58.])*.35*g[...,None]; save('scalebark',h,c,5)
# ---- ribs
N=9; x=(X+(n(40,90)-.5)*.018)*N; i=np.floor(x); u=(x-i-.5)*2; rib=np.sqrt(np.clip(1-np.abs(u)**2.6,0,1)); y=Y*7+((i%2)*.5+(np.sin(i%N*7.7)*.13)); v=(y-np.floor(y)-.5)*2; sc=np.maximum(np.abs(u)/.52+np.abs(v)*.42,np.abs(v)/.46); scar=ss(1.05,.88,sc); rim=np.exp(-((sc-1.02)/.14)**2); dots=sum(np.exp(-(((u-a)/.06)**2+((v)/.07)**2)) for a in (-.2,0,.2)); h=rib*.8+rim*.08*rib-scar*.07-dots*.10+fib*.12+fine*.05; tone=(np.sin((i%N)*12.99)*437.5)%1; c=mix((40,34,28),(126,112,92),np.clip(rib*.85+.1*mid,0,1))*(.82+.25*tone)[...,None]*(.74+.40*fib)[...,None]*(.86+.28*big)[...,None]; c=c*(1-.45*scar[...,None])+np.array([84,66,48.])*.45*scar[...,None]; save('ribbark',h,c,5)
# ---- reeds
N=22; x=X*N; u=(x-np.floor(x)-.5)*2; rib=np.sqrt(np.clip(1-np.abs(u)**2,0,1)); y=Y*2; v=np.abs(y-np.floor(y)-.5)*2; joint=ss(.955,.985,v); h=rib*.45*(1-joint)+joint*.5+fine*.05+fib*.1; c=mix((58,70,36),(128,142,80),np.clip(rib*.7+.3*fib,0,1))*(.8+.3*big)[...,None]*(.85+.25*fine)[...,None]; c=c*(1-.6*joint[...,None])+np.array([92,74,44.])*.6*joint[...,None]; save('reedbark',h,c,3)
