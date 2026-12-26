"""Meshy textures -> smaller game textures beside each model; food models as FBX come from Tools/Blender/food.py; the snake's skin and outline from Dan's picture."""
import json, pathlib, numpy as np
from PIL import Image
from scipy import ndimage as nd
R=pathlib.Path(__file__).resolve().parent.parent; S=R/"SourceArt/Meshy"; O=R/"Assets/_Project/Art"
for src,dst,size in [("c_mammal","Animals/mammal",2048),("c_raptor","Animals/raptor",2048),("c_rex","Animals/rex",2048),("c_trike","Animals/trike",2048),("c_didelphodon","Animals/didelphodon",2048),("c_bird","Animals/bird",2048),("c_edmontosaurus","Animals/edmonto",2048),("c_tiktaalik","Animals/tiktaalik",2048),("c_hyneria","Animals/hyneria",2048),("c_thrinaxodon","Animals/thrinaxodon",2048),("c_proterosuchus","Animals/proterosuchus",2048),("c_teilhardina","Animals/teilhardina",2048),("c_owl","Animals/owl",2048),("c_vulpavus","Animals/vulpavus",2048),("c_sifrhippus","Animals/sifrhippus",2048),("c_indohyus","Animals/indohyus",2048),("c_ambulocetus","Animals/ambulocetus",2048),("c_dorudon","Animals/dorudon",2048),("c_basilosaurus","Animals/basilosaurus",2048),("c_australopithecus","Animals/australopithecus",2048),("c_dinofelis","Animals/dinofelis",2048),("c_ekembo","Animals/ekembo",2048),("c_hyainailouros","Animals/hyainailouros",2048),("c_homo_erectus","Animals/homo_erectus",2048),("c_hyneria","Food/minnow",512)]+[(f,f"Food/{f}",512) for f in ("ginkgo_seed","cone","fruit","beetle","grub","fungus")]:
    d=O/dst; d.mkdir(parents=True,exist_ok=True); n=d.name
    for ch in ("base_color","normal","roughness"): Image.open(S/src/f"{ch}.png").convert("RGB").resize((size,size),Image.LANCZOS).save(d/f"{n}_{ {'base_color':'a','normal':'n','roughness':'r'}[ch]}.png")
im=Image.open(R/"SourceArt/Images/c_snake_straight.png").convert("RGB"); a=np.asarray(im).astype(np.float32); bg=np.median(a[:200].reshape(-1,3),0); m=np.abs(a-bg).sum(2)>42; m=nd.binary_opening(nd.binary_fill_holes(m),iterations=2); lab,k=nd.label(m); m=lab==1+np.argmax(nd.sum(m,lab,range(1,k+1)))
ys,xs=np.where(m); x0,x1=xs.min(),xs.max(); prof=[]; H=256; W=2048; tex=np.zeros((H,W,3),np.uint8)
for i in range(W):
    x=x0+(x1-x0)*(i+.5)/W; c=int(round(x)); col=np.where(m[:,c])[0]; t,b=(col.min()+1.5,col.max()-1.5) if len(col)>5 else (a.shape[0]/2,a.shape[0]/2+1); v=np.linspace(t,b,H); tex[:,i]=np.stack([nd.map_coordinates(a[...,q],[v,np.full(H,x)],order=1) for q in range(3)],1); prof.append((b-t)/2/(x1-x0))
prof=nd.gaussian_filter1d(prof,6); d=O/"Animals/snake"; d.mkdir(parents=True,exist_ok=True); Image.fromarray(tex).save(d/"snake_a.png")
json.dump({"halfWidth":[round(float(prof[int(j*(W-1)/95)]),5) for j in range(96)]},open(d/"snake_shape.json","w")); g=tex.mean(2); h=g-nd.gaussian_filter(g,6)
n=np.stack([-nd.sobel(h,1)*.02,nd.sobel(h,0)*.02,np.ones_like(h)],2); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(d/"snake_n.png"); print("snake widest",max(prof),"head",prof[90:140].max())
