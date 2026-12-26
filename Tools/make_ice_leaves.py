"""The leaf atlas of the Ice Age valley: the same as leaves_a, but with a pine twig of long needles in the first cell, and the green plants of the last row dried by the frost."""
import numpy as np, math, random
from pathlib import Path
from PIL import Image, ImageDraw
from scipy import ndimage as nd
T = Path(__file__).resolve().parents[1] / "Assets/_Project/Art/Textures"; C = 768; S = 2; rnd = random.Random(5); at = np.asarray(Image.open(T/"leaves_a.png").convert("RGBA")).copy()
im = Image.new("RGBA", (C*S, C*S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
def line(x0, y0, x1, y1, c, w): d.line([(x0*S, y0*S), (x1*S, y1*S)], fill=c+(255,), width=int(w*S))
def shoot(x, y, ang, ln, w, long, bare=.18):
    n = int(ln/4); pts = []
    for i in range(n+1): pts.append((x, y)); a = math.radians(ang+8*math.sin(i*.05)); x += math.sin(a)*4; y -= math.cos(a)*4
    for i in range(n): line(*pts[i], *pts[i+1], (104, 78, 54), w*(1-.6*i/n)+1)
    for i in range(int(n*bare), n+1):
        t = i/n
        for s in (-1, 1):
            for _ in range(2):   # two needles from one place, long, a little bent, pointing forward
                b = math.radians(ang+s*rnd.uniform(18, 62)*(1.1-t*.75)); l = long*rnd.uniform(.7, 1.05); x0, y0 = pts[i]; m = (x0+math.sin(b)*l*.55, y0-math.cos(b)*l*.55); b2 = b-s*.16; e = (m[0]+math.sin(b2)*l*.5, m[1]-math.cos(b2)*l*.5)
                k = rnd.random(); c = tuple(int(p*(1-k)+q*k) for p, q in zip((40, 66, 44), (98, 126, 84))); line(x0, y0, *m, c, 4.4); line(*m, *e, c, 3.4)
shoot(C/2, C-10, 0, 560, 13, 150, .42); shoot(C/2+2, C-190, -44, 270, 8, 135); shoot(C/2, C-250, 42, 280, 8, 135); shoot(C/2, C-390, -34, 200, 7, 120); shoot(C/2, C-430, 32, 190, 7, 120)
p = np.asarray(im.convert("RGBa").resize((C, C), Image.LANCZOS).convert("RGBA")).copy(); p[:6] = 0; p[:, :6] = 0; p[:, -6:] = 0; al = p[..., 3]; idx = nd.distance_transform_edt(al < 200, return_distances=False, return_indices=True); at[:C, :C] = np.dstack([p[..., :3][idx[0], idx[1]], al]); print("covered", (al > 100).mean())
for i, (k, c) in enumerate(((.35, (186, 168, 128)), (.86, (176, 158, 112)), (0, None), (.9, (164, 140, 98)))):
    if k: q = at[3*C:, i*C:(i+1)*C, :3].astype(float); l = q@np.array([.3, .6, .1]); at[3*C:, i*C:(i+1)*C, :3] = np.clip(q*(1-k)+(l/max(l.mean(), 1)*.95)[..., None]*np.array(c)*k, 0, 255)
Image.fromarray(at, "RGBA").save(T/"leaves_ice_a.png"); r = Image.fromarray(at, "RGBA").resize((1024, 1024)); v = Image.new("RGB", (1024, 1024), (150, 175, 205)); v.paste(r, (0, 0), r); v.save(T.parents[3]/"local/atlas.jpg")
