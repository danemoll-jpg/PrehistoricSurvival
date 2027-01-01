"""The leaf atlas of the dying Karoo: the same as leaves_a, but with Glossopteris (long tongue-shaped leaves with a midrib, in clusters, turning yellow) in the laurel's cell,
one fallen Glossopteris leaf instead of the plane leaf, and horsetail relatives with rings of narrow leaves instead of papyrus, which did not exist yet."""
from pathlib import Path
import math, random
import numpy as np
from PIL import Image, ImageDraw
T = Path(__file__).resolve().parents[1] / "Assets/_Project/Art/Textures"; C = 768; S = 3; N = C * S; rnd = random.Random(252); at = Image.open(T/"leaves_a.png").convert("RGBA")
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
def tongue(im, x, y, ang, L, W, bend, base, tip, rib):
    """One leaf from its stalk (x, y); ang in degrees from straight up."""
    d = ImageDraw.Draw(im); n = 60; P = []; a = math.radians(ang); px, py = x, y
    for i in range(n + 1): t = i / n; b = a + bend * t * t; P.append((px, py, b, t)); px += math.sin(b) * L / n; py -= math.cos(b) * L / n
    w = lambda t: W * (math.sin(math.pi * min(1, t * .93 + .03)) ** .62) * (.45 + .85 * t if t < .65 else 1.0) * (1 if t < .9 else max(0, (1 - t) / .1) ** .5)
    for i in range(n):
        (x0, y0, b0, t0), (x1, y1, b1, t1) = P[i], P[i + 1]; w0, w1 = w(t0), w(t1)
        for s in (-1, 1):
            K = 7
            for k in range(K):
                u0, u1 = k / K, (k + 1) / K; c = mix(base, tip, min(1, max(0, t0 * .55 + u0 * .5 + rnd.uniform(-.08, .08)))); c = mix(c, (0, 0, 0), .16 if s < 0 else 0)
                q = lambda X, Y, B, ww, u: (X + math.cos(B) * ww * u * s, Y + math.sin(B) * ww * u * s); d.polygon([q(x0, y0, b0, w0, u0), q(x0, y0, b0, w0, u1), q(x1, y1, b1, w1, u1), q(x1, y1, b1, w1, u0)], fill=c + (255,))
    for i in range(2, n - 3):   # the net of veins, sloping to the edge
        X, Y, B, t = P[i]; ww = w(t)
        for s in (-1, 1): d.line([(X, Y), (X + math.cos(B) * ww * .96 * s + math.sin(B) * ww * .7, Y + math.sin(B) * ww * .96 * s - math.cos(B) * ww * .7)], fill=mix(base, rib, .35) + (255,), width=S)
    d.line([(p[0], p[1]) for p in P[:-3]], fill=rib + (255,), width=int(W * .11) + 1)
def put(cell, im):
    im = im.resize((C, C), Image.LANCZOS); a = np.asarray(im).astype(float); al = a[..., 3:] / 255   # the colour reaches past the edge, so that no dark rim shows from far away
    mean = (a[..., :3] * al).sum((0, 1)) / al.sum(); out = a.copy(); out[..., :3] = a[..., :3] * al + mean * (1 - al); at.paste(Image.fromarray(out.clip(0, 255).astype(np.uint8), "RGBA"), (cell[0] * C, cell[1] * C))
Y1, Y2 = (150, 142, 52), (206, 172, 66); G1, G2 = (86, 112, 42), (150, 158, 62); RIB = (222, 204, 128)
im = Image.new("RGBA", (N, N)); d = ImageDraw.Draw(im); cx = N * .5; d.line([(cx, N * .99), (cx + N * .01, N * .30)], fill=(104, 78, 52, 255), width=int(N * .016))
L = []
for ring, (y, k, ln) in enumerate([(.66, 6, .36), (.44, 6, .36), (.30, 5, .29)]):
    for i in range(k): L.append((y + rnd.uniform(-.02, .02), (i / (k - 1) - .5) * (176 if ring < 2 else 120) + rnd.uniform(-8, 8), ln * rnd.uniform(.85, 1.05)))
L.sort(key=lambda q: -abs(q[1]))
for y, a, ln in L:
    t = rnd.random(); b, e = (G1, G2) if t < .42 else (Y1, Y2) if t < .9 else ((132, 84, 40), (176, 122, 56)); tongue(im, cx, N * y, a, N * ln, N * .037, math.copysign(rnd.uniform(.1, .5), a), b, e, RIB)
put((1, 0), im)
im = Image.new("RGBA", (N, N)); tongue(im, N * .44, N * .97, -4, N * .93, N * .125, .42, (150, 96, 44), (212, 160, 66), (232, 206, 140)); put((0, 2), im)
# Phyllotheca and its kin: thin jointed stems, at every joint a cup of narrow leaves
im = Image.new("RGBA", (N, N)); d = ImageDraw.Draw(im); stems = [(.28 + .44 * (i + rnd.random()) / 8, rnd.uniform(-.16, .16), rnd.uniform(.46, .86)) for i in range(8)]; stems.sort(key=lambda s: -s[2])
for x0, lean, h in stems:
    J = 15; pt = lambda t: (N * (x0 + lean * t ** 1.5), N * (1 - h * t)); tint = rnd.uniform(0, .5); base = mix((70, 92, 40), (150, 132, 58), tint); wd = N * .0085
    for j in range(J):
        a, b = pt(j / J), pt((j + 1) / J); ww = wd * (1 - .6 * j / J); d.line([a, b], fill=mix(base, (30, 34, 16), .25) + (255,), width=int(ww * 2)); d.line([a, b], fill=mix(base, (230, 220, 150), .15) + (255,), width=max(1, int(ww * .8)))
        if j < 2: continue
        r = N * .062 * (1 - .55 * abs(j / J - .55)) * (1.15 - .5 * (j / J) ** 3)
        for q in range(11): w = math.radians(-82 + 164 * q / 10 + rnd.uniform(-5, 5)); e = (b[0] + math.sin(w) * r, b[1] - math.cos(w) * r * .62 - r * .1); m = (b[0] + math.sin(w) * r * .55, b[1] - math.cos(w) * r * .2); c = mix(base, (190, 172, 84), rnd.uniform(.05, .6)); d.line([b, m, e], fill=c + (255,), width=int(N * .0042))
put((3, 3), im)
at.save(T/"leaves_gondwana_a.png"); r = at.resize((1024, 1024)); v = Image.new("RGB", (1024, 1024), (150, 175, 205)); v.paste(r, (0, 0), r); v.save(T.parents[3]/"local/atlas.jpg")
