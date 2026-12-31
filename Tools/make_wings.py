"""The griffinfly's wings, cut from the owner's picture: see-through skin with dark veins. -> Assets/_Project/Art/Animals/griffinfly/wings.png (above the front wing, below the hind wing; root left, tip right)"""
import cv2, numpy as np, os
im=cv2.imread('SourceArt/Images/c_griffinfly.png').astype(np.float32); k=im.shape[1]/1254; W,H=2048,512; out=[]
# the right-hand wings: root, tip and half width in the picture (the animal faces down, so its front wing is the lower one)
for (rx,ry),(tx,ty),hw,edge in (((735,672),(1240,575),110,[(0,95),(200,38),(480,2),(620,2),(850,36),(1023,130),(1023,165),(900,204),(700,208),(300,192),(0,150)]),((712,612),(1228,275),108,[(0,98),(120,82),(300,40),(560,14),(850,46),(1020,135),(850,226),(500,236),(200,200),(0,158)])):
    r=np.array([rx,ry])*k; t=np.array([tx,ty])*k; u=(t-r); L=np.linalg.norm(u); u/=L; n=np.array([-u[1],u[0]]); X,Y=np.meshgrid(np.linspace(0,1,W),np.linspace(1,-1,H)); mx=(r[0]+u[0]*L*X+n[0]*hw*k*Y).astype(np.float32); my=(r[1]+u[1]*L*X+n[1]*hw*k*Y).astype(np.float32)
    p=cv2.remap(im,mx,my,cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE); bg=np.array([218,216,216],np.float32); d=np.clip((bg-p).max(2)/150,0,1)
    m=(d>.09).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(61,61))); q,lab,st,_=cv2.connectedComponentsWithStats(m); m=(lab==1+np.argmax(st[1:,4])).astype(np.float32); m=cv2.GaussianBlur(cv2.erode(m,np.ones((5,5))),(0,0),1.5)
    g=np.zeros((H,W),np.uint8); cv2.fillPoly(g,[np.int32(np.array(edge)*2)],1); m*=g
    a=np.clip(.16+d*1.25,0,1)*m; vein=np.clip((d-.16)/.3,0,1)[...,None]; c=p*vein+np.array([150,190,205],np.float32)*(1-vein); out.append(np.dstack([c,a*255]))
o=np.vstack(out); os.makedirs('Assets/_Project/Art/Animals/griffinfly',exist_ok=True); cv2.imwrite('Assets/_Project/Art/Animals/griffinfly/wings.png',np.clip(o,0,255).astype(np.uint8))
v=np.full(o.shape[:2]+(3,),(70,110,70),np.float32); a=o[...,3:]/255; cv2.imwrite('local/wings.jpg',np.uint8(cv2.resize(o[...,:3]*a+v*(1-a),(1024,512))))
