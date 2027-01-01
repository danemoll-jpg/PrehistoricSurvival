# The last picture of the Haikouichthys chapter: our own drawing of how such a fish lies in the yellow mudstone of Chengjiang. Made from the side view of our own model picture; it is not a photograph of a find.
import numpy as np
from PIL import Image
from scipy import ndimage as N
r=np.random.default_rng(518); W,H=1600,820
def noise(s,a=1.0):
    return N.gaussian_filter(r.standard_normal((H,W)),(s*a,s)) * s * 3.5
im=Image.open('SourceArt/Images/c_haikouichthys.png').convert('RGB'); x=np.asarray(im).astype(float); e=np.concatenate([x[:8].reshape(-1,3),x[:,:8].reshape(-1,3),x[:,-8:].reshape(-1,3)]); d=np.abs(x-np.median(e,0)).max(2); m=N.binary_fill_holes(N.binary_opening(d>34,iterations=2)); m=N.binary_closing(np.pad(m,40),iterations=22)[40:-40,40:-40]; l,n=N.label(m); m=l==1+np.argmax(N.sum(m,l,range(1,n+1)))
ys,xs=np.where(m); m=m[ys.min():ys.max()+1,xs.min():xs.max()+1]; g=x[ys.min():ys.max()+1,xs.min():xs.max()+1].mean(2); w=1040; h=int(m.shape[0]*w/m.shape[1]); print('fish',m.shape,'->',w,h)
q=lambda a: np.asarray(Image.fromarray(a.astype(np.uint8)).resize((w,h),Image.LANCZOS)).astype(float)
M=np.zeros((H,W)); G=np.zeros((H,W)); oy,ox=(H-h)//2+10,(W-w)//2; M[oy:oy+h,ox:ox+w]=q(m*255)/255; G[oy:oy+h,ox:ox+w]=q(np.where(m,g,g[m].mean()))
# pressed flat: bent a little, torn at the edges, patchy
yy,xx=np.mgrid[0:H,0:W].astype(float); by=yy+34*np.sin((xx-ox)/w*3.0)+noise(7)*1.0-16; bx=xx+noise(8)*1.0; M=N.map_coordinates(M,[by,bx],order=1); G=N.map_coordinates(G,[by,bx],order=1)
nn=lambda s: (lambda a:a/a.std())(noise(s)); patch=np.clip(.80+.20*nn(16)+.12*nn(4),.2,1.15); rim=np.clip(M-N.gaussian_filter(M,14),0,1); relief=(G-N.gaussian_filter(G,26))/60
f=np.clip(M*(.58*patch+.55*rim+np.clip(-relief,-.25,.5)*.8),0,1)
# the stripe along the back, and the blocks of muscle
mid=np.array([ (np.average(np.arange(H),weights=M[:,i]) if M[:,i].sum()>3 else H/2) for i in range(W)]); mid=N.gaussian_filter1d(mid,20); th=N.gaussian_filter1d(M.sum(0),20); f+=M*np.exp(-((yy-(mid-th*.12))/5)**2)*.30*(patch>.5)
u=(xx-ox)/w; zig=np.abs((yy-mid)/np.maximum(th,20))*46; f+=M*np.exp(-((((xx+zig)%23)-11)/2.6)**2)*.13*((u>.28)&(u<.9))
nn=lambda s: (lambda a:a/a.std())(noise(s)); s=nn(90)*.8+nn(26)*.35+nn(7)*.14+nn(1.6)*.05; gy,gx=np.gradient(N.gaussian_filter(s,2)*5-f*3); light=1+np.clip(-(gx*.7+gy*.9),-.5,.5)*.55
base=np.array([205,170,112.])*(1+.05*s[...,None]); base=base*(1-.22*np.clip(nn(75)*.5-.3,0,.8)[...,None]*np.array([.2,.6,1]))
for k in range(2):   # fine cracks
    a=r.uniform(-.5,.5); c=r.uniform(.15,.85)*H; p=np.cumsum(r.standard_normal(W))*.35; p=N.gaussian_filter1d(p,2); base*=1-.35*np.exp(-((yy-(c+a*(xx-W/2)+p))/1.3)**2)[...,None]*(noise(50)>-.2)[...,None]
stain=np.array([112,46,26.]); c=base*(1-np.clip(f,0,.93)[...,None])+stain*np.clip(f,0,.93)[...,None]; c*=light[...,None]; v=1-.5*(((xx-W/2)/(W*.62))**2+((yy-H/2)/(H*.72))**2); c=c*np.clip(v,.25,1)[...,None]+r.normal(0,4,(H,W,1))
Image.fromarray(np.clip(c,0,255).astype(np.uint8)).save('Assets/_Project/Art/Title/fossil.jpg',quality=92)
