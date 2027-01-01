"""The skin of the big deep-bodied fish (Pycnodus) of the Basilosaurus chapter: scales, bands, an eye, darker back, pale belly. u runs from the nose to the tail, v from the belly (0) to the back (1)."""
import os
import numpy as np
from PIL import Image, ImageFilter
N = 1024; r = np.random.default_rng(5); u, v = np.meshgrid((np.arange(N) + .5) / N, 1 - (np.arange(N) + .5) / N)
def noise(k, s):
    a = r.random((k, k)); return np.asarray(Image.fromarray((a * 255).astype('uint8')).resize((N, N), Image.BICUBIC).filter(ImageFilter.GaussianBlur(s)), float) / 255 - .5
back, side, belly = np.array([62, 74, 70.]), np.array([176, 150, 92.]), np.array([222, 214, 188.])
t = np.clip((v - .12) / .76 + noise(9, 8) * .25, 0, 1)[..., None]
c = np.where(t < .45, belly + (side - belly) * (t / .45), side + (back - side) * ((t - .45) / .55))
band = np.clip(np.sin(u * 34 + np.sin(v * 7) * .7 + noise(7, 10) * 3) * 1.6, 0, 1) * np.clip((u - .28) * 7, 0, 1) * np.clip((v - .25) * 3, 0, 1)
c = c * (1 - .42 * band[..., None])
a, b = u * 46, v * 58; row = np.floor(b); x = (a + (row % 2) * .5) % 1 - .5; y = b - row - .5
sc = np.clip(1 - np.sqrt(x * x * 1.3 + (y + .1) ** 2) * 1.5, 0, 1); body = np.clip((u - .27) * 14, 0, 1)
c = c * (1 + (sc - .45) * .42 * body)[..., None] * (1 + noise(64, 2) * .3)[..., None]
gill = np.exp(-((u - .265 - .05 * np.sin(v * 3.1)) / .006) ** 2) * (np.abs(v - .46) < .17); c *= (1 - .55 * gill)[..., None]
d = np.hypot((u - .165) * 1.04, (v - .565) / 1.1)
c[d < .034] = [196, 158, 62]; c[d < .029] = [205, 170, 80]; c[d < .018] = [12, 14, 14]; h = np.hypot((u - .16) * 1.04, (v - .573) / 1.1); c[h < .005] = [235, 240, 240]
m = np.exp(-((v - .475 - (u - .03) * .1) / .006) ** 2) * (u < .075); c *= (1 - .6 * m)[..., None]
o = 'Assets/_Project/Art/Food/deepfish'; os.makedirs(o, exist_ok=True); Image.fromarray(np.clip(c, 0, 255).astype('uint8')).save(o + '/deepfish_a.png'); Image.fromarray(np.clip(c, 0, 255).astype('uint8')).resize((400, 400)).save('local/giant/fish.png')
