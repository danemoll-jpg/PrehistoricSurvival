"""The leaf atlas of the Jurassic forest: the same as leaves_a, but the first cell is a flat conifer spray whose side shoots stand apart (from afar the old one looked like an oak leaf),
and the dead wreath of needles is a bare grey twig with a few lichen threads, for the drowned trees."""
import numpy as np, math, random
from pathlib import Path
from PIL import Image, ImageDraw
from scipy import ndimage as nd
T = Path(__file__).resolve().parents[1] / "Assets/_Project/Art/Textures"; C = 768; S = 2; rnd = random.Random(160); at = np.asarray(Image.open(T/"leaves_a.png").convert("RGBA")).copy()
def sheet():
    global d; im = Image.new("RGBA", (C*S, C*S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); return im
def line(x0, y0, x1, y1, c, w): d.line([(x0*S, y0*S), (x1*S, y1*S)], fill=tuple(c)+(255,), width=max(1, int(w*S)))
def path(x, y, ang, ln, bend, step=4):
    P = []; n = int(ln/step)
    for i in range(n+1): P.append((x, y, ang+bend*i/n)); a = math.radians(ang+bend*i/n); x += math.sin(a)*step; y -= math.cos(a)*step
    return P
def shoot(P, w, long, bare=0):
    n = len(P)-1
    for i in range(n): line(*P[i][:2], *P[i+1][:2], (96, 78, 50), w*(1-.7*i/n)+1)
    for i in range(int(n*bare), n+1):
        t = i/max(n, 1)
        for s in (-1, 1):
            b = math.radians(P[i][2]+s*rnd.uniform(44, 60)*(1.05-t*.55)); l = long*rnd.uniform(.85, 1.05)*(1-.35*t*t); x0, y0 = P[i][:2]; k = rnd.random()*.6+.4*t; line(x0, y0, x0+math.sin(b)*l, y0-math.cos(b)*l, [int(p*(1-k)+q*k) for p, q in zip((46, 78, 38), (118, 150, 74))], 4.2)
def put(im, col, row, a0=200):
    p = np.asarray(im.convert("RGBa").resize((C, C), Image.LANCZOS).convert("RGBA")).copy(); p[:6] = 0; p[:, :6] = 0; p[:, -6:] = 0; al = p[..., 3]; idx = nd.distance_transform_edt(al < a0, return_distances=False, return_indices=True); at[row*C:(row+1)*C, col*C:(col+1)*C] = np.dstack([p[..., :3][idx[0], idx[1]], al]); print("covered", (al > 100).mean())
im = sheet(); main = path(C/2, C-10, 0, 735, 4); n = len(main)
for k in range(13):
    f = .16+k*.061; x, y, a = main[int(f*(n-1))]; s = 1 if k % 2 else -1; ln = (290 if f < .5 else 290*(1-(f-.5)*1.55))*rnd.uniform(.88, 1.05)*(1 if f > .25 else .85); shoot(path(x, y, a+s*rnd.uniform(50, 60), ln, -s*18), 5, 27)
shoot(main, 9, 26, .12); put(im, 0, 0)
im = sheet()
def twig(x, y, ang, ln, w, deep):
    P = path(x, y, ang, ln, rnd.uniform(-22, 22)); n = len(P)-1; g = rnd.randint(-10, 10)
    for i in range(n): line(*P[i][:2], *P[i+1][:2], (128+g, 120+g, 104+g), w*(1-.7*i/n)+1.5)
    if deep:
        for q in range(5 if deep > 1 else 3): i = int(n*rnd.uniform(.25, .95)); twig(*P[i][:2], P[i][2]+rnd.choice((-1, 1))*rnd.uniform(28, 62), ln*rnd.uniform(.3, .55), w*.55, deep-1)
twig(C/2, C-10, 0, 690, 15, 2); put(im, 2, 2, 160)
Image.fromarray(at, "RGBA").save(T/"leaves_jurassic_a.png"); r = Image.fromarray(at, "RGBA").resize((1024, 1024)); v = Image.new("RGB", (1024, 1024), (150, 175, 205)); v.paste(r, (0, 0), r); v.save(T.parents[3]/"local/atlas.jpg")
