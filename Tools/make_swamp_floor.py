# The floor of the coal swamp: dead needles and bits of bark, dark and wet. No broad leaves: there were none 318 million years ago.
from PIL import Image
import numpy as np, shutil
T='Assets/_Project/Art/Textures/'
a=np.asarray(Image.open(T+'nest_a.png').convert('RGBA')).astype(float)/255; c=a[...,:3]; l=c.mean(-1,keepdims=True); c=l+(c-l)*.55; c=c**1.5*np.array([.62,.56,.48])
a=np.concatenate([np.clip(c,0,1),a[...,3:]],-1); Image.fromarray((a*255).astype('uint8')).save(T+'swampfloor_a.png'); shutil.copy(T+'nest_n.png',T+'swampfloor_n.png')
