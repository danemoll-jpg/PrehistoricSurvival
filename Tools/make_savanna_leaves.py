"""Draws the four plants of the valley into the free cells of the leaf atlas: tall dry grass, green grass, a feathery acacia twig, sedge. The other twelve cells are left as they are."""
import numpy as np, math, random
from pathlib import Path
from PIL import Image, ImageDraw
from scipy import ndimage as nd
P = Path(__file__).resolve().parents[1] / "Assets/_Project/Art/Textures/leaves_a.png"; C = 768; S = 3; rnd = random.Random(12)
def new(): im = Image.new("RGBA", (C*S, C*S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
def col(a, b, t, j=.10): k = 1 + rnd.uniform(-j, j); return tuple(int(max(0, min(255, (a[i]*(1-t) + b[i]*t)*k))) for i in range(3)) + (255,)
def blade(d, x, y, ang, ln, w, bend, c0, c1, n=26):
    """a tapering blade from its foot; angles from straight up, in degrees; pixels of the finished cell"""
    pts = [(x, y)]; a = math.radians(ang); st = ln/n
    for i in range(n): a += math.radians(bend)/n*(.4+1.2*i/n); x += math.sin(a)*st; y -= math.cos(a)*st; pts.append((x, y))
    j = rnd.uniform(-.12, .12)
    for i in range(n):
        t = i/n; ww = w*(min(1, .55+t*2)*(1-t)**.7 + .12); (x0, y0), (x1, y1) = pts[i], pts[i+1]; c = tuple(int(max(0, min(255, (c0[k]*(1-t)+c1[k]*t)*(1+j)))) for k in range(3))+(255,)
        d.line([(x0*S, y0*S), (x1*S, y1*S)], fill=c, width=max(2, int(ww*S))); r = ww*S/2; d.ellipse([x1*S-r, y1*S-r, x1*S+r, y1*S+r], fill=c)
    return pts
def tall():
    im, d = new()
    for i in range(46): f = rnd.uniform(-1, 1); blade(d, C/2+f*120, C-8, f*16+rnd.uniform(-7, 7), rnd.uniform(260, 560), rnd.uniform(5, 9), f*45+rnd.uniform(-30, 30), (118, 104, 52), rnd.choice([(196, 170, 100), (180, 158, 88), (150, 146, 74), (204, 182, 118)]))
    for i in range(17):
        f = rnd.uniform(-1, 1); p = blade(d, C/2+f*105, C-8, f*12+rnd.uniform(-4, 4), rnd.uniform(560, 730), 4.2, f*16+rnd.uniform(-9, 9), (138, 120, 62), (206, 178, 108))
        for k in range(17, len(p)-1):   # the ear
            for s in (-1, 1): x, y = p[k]; ln = 26*(1-(k-17)/12)+9; a = math.atan2(p[k+1][0]-x, y-p[k+1][1]) + s*.42; d.line([(x*S, y*S), ((x+math.sin(a)*ln)*S, (y-math.cos(a)*ln)*S)], fill=col((198, 160, 92), (226, 196, 134), rnd.random()), width=int(5.5*S))
    return im
def green():
    im, d = new()
    for i in range(60): f = rnd.uniform(-1, 1); blade(d, C/2+f*130, C-8, f*20+rnd.uniform(-8, 8), rnd.uniform(300, 690), rnd.uniform(6, 11), f*55+rnd.uniform(-30, 30), (54, 70, 26), rnd.choice([(112, 128, 52), (96, 118, 44), (132, 138, 64), (150, 146, 76)]))
    return im
def acacia():
    im, d = new(); main = blade(d, C/2, C-8, 0, 590, 11, 10, (96, 78, 56), (112, 108, 62))
    def leaf(x, y, ang, ln):
        p = blade(d, x, y, ang, ln, 3.6, rnd.uniform(-14, 14), (96, 108, 50), (110, 128, 58), 22)
        for k in range(2, len(p)-1):
            t = k/len(p); l = 21*(math.sin(math.pi*min(1, t*1.05+.06))**.5)+3; a = math.atan2(p[k+1][0]-p[k][0], p[k][1]-p[k+1][1])
            for s in (-1, 1): b = a+s*1.15; x0, y0 = p[k]; d.line([(x0*S, y0*S), ((x0+math.sin(b)*l)*S, (y0-math.cos(b)*l)*S)], fill=col((74, 98, 40), (122, 146, 66), rnd.random()), width=int(7.5*S))
    for k in range(3, len(main)-1, 1):
        t = k/len(main)
        for s in (-1, 1): leaf(*main[k], s*(74-t*34)+rnd.uniform(-10, 10), (250-90*t)*rnd.uniform(.75, 1.1))
    leaf(*main[-1], 4, 90); return im
def sedge():
    im, d = new()
    for i in range(20):
        f = rnd.uniform(-1, 1); p = blade(d, C/2+f*70, C-8, f*13+rnd.uniform(-3, 3), rnd.uniform(420, 640), 6.5, f*14, (58, 78, 34), (98, 122, 52)); x, y = p[-1]; a0 = math.degrees(math.atan2(p[-1][0]-p[-2][0], p[-2][1]-p[-1][1]))
        for j in range(15): b = a0+(j-7)*15+rnd.uniform(-5, 5); q = blade(d, x, y, b, rnd.uniform(62, 98), 3.4, (b-a0)*.7, (92, 116, 46), (142, 140, 70), 10); r = 3.6*S; X, Y = q[7]; d.ellipse([X*S-r, Y*S-r*1.6, X*S+r, Y*S+r*1.6], fill=col((134, 100, 52), (156, 122, 70), rnd.random()))
    return im
at = np.asarray(Image.open(P).convert("RGBA")).copy(); assert at.shape[0] == C*4
for i, f in enumerate((tall, green, acacia, sedge)):
    im = np.asarray(f().convert("RGBa").resize((C, C), Image.LANCZOS).convert("RGBA")).copy(); im[:6] = 0; im[:, :6] = 0; im[:, -6:] = 0; al = im[..., 3]; ys, xs = np.where(al > 60); idx = nd.distance_transform_edt(al < 200, return_distances=False, return_indices=True)
    g = im[..., :3].astype(float); g = g+(g@np.array([.3, .6, .1])[:, None]-g)*(.38, .16, .22, .15)[i]; im = np.dstack([np.clip(g, 0, 255).astype(np.uint8), al])   # sun-bleached, not golden
    at[3*C:, i*C:(i+1)*C] = np.dstack([im[..., :3][idx[0], idx[1]], al]); print(f.__name__, "half width used", round(2*max(C/2-xs.min(), xs.max()-C/2)/C, 2), "height", round((C-8-ys.min())/C, 2), "covered", round((al > 100).mean(), 2))
Image.fromarray(at, "RGBA").save(P); v = Image.new("RGB", (C*4, C), (150, 175, 205)); r = Image.fromarray(at[3*C:], "RGBA"); v.paste(r, (0, 0), r); v.resize((1536, 384)).save(P.parents[4]/"local/savanna_leaves.jpg")
