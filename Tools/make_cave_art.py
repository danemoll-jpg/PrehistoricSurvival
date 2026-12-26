# Charcoal drawings for the painted cave, made from the pictures of the game's own animals: the outline as one drawn line of changing thickness, the main inner lines, and rubbed-in shade.
# Each png: red = how much pigment, green = when that spot is drawn (0 first .. 1 last), blue = ochre instead of charcoal.   python Tools/make_cave_art.py
import cv2, numpy as np, os
from scipy import ndimage as ni
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = R + '/Assets/_Project/Art/Cave/'; rng = np.random.default_rng(36)
KIND = dict(horse=('horse', 27, 17), lion=('cave_lion', 29, 16), mammoth=('mammoth', 27, 19), tiktaalik=('tiktaalik', 16, 11), thrinaxodon=('thrinaxodon', 16, 11), mammal=('mammal', 16, 11), teilhardina=('teilhardina', 16, 11), ape=('ekembo', 16, 11), australopithecus=('australopithecus', 16, 11), homo_erectus=('homo_erectus', 16, 11), basilosaurus=('basilosaurus', 24, 11), dinofelis=('dinofelis', 16, 11))
def noise(h, w, s, seed): r = np.random.default_rng(seed); a = ni.zoom(r.random((int(h / s) + 3, int(w / s) + 3)), s, order=1)[:h, :w]; return a
def mask_of(im, thr=15):
    if im.shape[2] == 4: return im[:, :, 3] > 128
    h, w = im.shape[:2]; f = cv2.GaussianBlur(im, (0, 0), 1.5).astype(np.float32); yy, xx = np.mgrid[0:h, 0:w]; u = xx / w - .5; v = yy / h - .5; A = np.stack([np.ones_like(u), u, v, u * u, v * v, u * v], -1); e = np.zeros((h, w), bool); b = 40; e[:b] = e[:, :b] = e[:, -b:] = e[-b:] = True
    bg = np.zeros_like(f); use = e.copy()
    for _ in range(4):   # the grey background, as a smooth surface through everything that looks like it
        for c in range(3): k = np.linalg.lstsq(A[use][::37], f[:, :, c][use][::37], rcond=None)[0]; bg[:, :, c] = A @ k
        use = np.abs(f - bg).max(2) < 7
    d = f - bg; tint = np.abs(d - d.mean(2, keepdims=True)).max(2); k = (np.abs(d).max(2) > thr) | (tint > 6); k = ni.binary_closing(k, iterations=4); k = ni.binary_opening(k, iterations=2); l, n = ni.label(k); s = ni.sum(k, l, range(1, n + 1)); k = l == 1 + int(np.argmax(s)); hole = ni.binary_fill_holes(k) & ~k; l, n = ni.label(hole); s = ni.sum(hole, l, range(1, n + 1)) if n else []
    for i, q in enumerate(s):
        if q < 2500: k |= l == i + 1
    return k
def leaky(im):
    h, w = im.shape[:2]; m = np.zeros((h + 2, w + 2), np.uint8); a = cv2.GaussianBlur(im, (0, 0), 1.2)
    for p in [(2, 2), (w - 3, 2), (2, h - 3), (w - 3, h - 3), (w // 2, 2)]: cv2.floodFill(a, m, p, 0, (3, 3, 3), (3, 3, 3), 4 | cv2.FLOODFILL_MASK_ONLY | (255 << 8))
    k = ni.binary_opening(m[1:-1, 1:-1] == 0, iterations=2); l, n = ni.label(k); s = ni.sum(k, l, range(1, n + 1)); return l == 1 + int(np.argmax(s))
for name, (src, ww, hh) in KIND.items():
    im = cv2.imread(f'{R}/SourceArt/Images/c_{src}.png', cv2.IMREAD_UNCHANGED); m = mask_of(im) if im.shape[2] == 4 or src in ('horse', 'cave_lion', 'basilosaurus', 'teilhardina') else leaky(im); im = im[:, :, :3]; ys, xs = np.where(m); im = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; m = m[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    H = 512; W = int(round(H * ww / hh / 4)) * 4; s = min(W * .90 / m.shape[1], H * .90 / m.shape[0]); w, h = int(m.shape[1] * s), int(m.shape[0] * s); im = cv2.resize(im, (w, h), interpolation=cv2.INTER_AREA); m = cv2.resize(m.astype(np.uint8) * 255, (w, h), interpolation=cv2.INTER_AREA); x0, y0 = (W - w) // 2, (H - h) // 2
    M = np.zeros((H, W), np.uint8); M[y0:y0 + h, x0:x0 + w] = m; G = np.full((H, W), 0, np.float32); g = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32); G[y0:y0 + h, x0:x0 + w] = g; ins = M > 128; mean = G[ins].mean(); G[~ins] = mean
    ink = np.zeros((H, W), np.float32); when = np.ones((H, W), np.float32); near = np.full((H, W), 1e9, np.float32); wob = [ni.gaussian_filter1d(rng.standard_normal(4000), 40, mode='wrap') * 9 for _ in range(3)]
    def dab(x, y, r, a, t):
        i0, i1, j0, j1 = int(max(0, y - r - 3)), int(min(H, y + r + 4)), int(max(0, x - r - 3)), int(min(W, x + r + 4))
        if i0 >= i1 or j0 >= j1: return
        yy, xx = np.mgrid[i0:i1, j0:j1]; d = np.hypot(xx - x, yy - y); v = np.clip(r + .8 - d, 0, 1) * a; ink[i0:i1, j0:j1] = np.maximum(ink[i0:i1, j0:j1], v); k = d < near[i0:i1, j0:j1]; near[i0:i1, j0:j1][k] = d[k]; when[i0:i1, j0:j1][k] = t
    def smooth(c, sg): return np.stack([ni.gaussian_filter1d(c[:, i].astype(float), sg, mode='wrap' if len(c) > 400 else 'nearest') for i in (0, 1)], 1)
    # the outline, from the head round the back
    c = max(cv2.findContours((cv2.GaussianBlur(M, (0, 0), 2.2) > 128).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0]; c = smooth(c, 3); n = len(c); top = int(np.argmin(c[:, 1])); c = np.roll(c, -top, 0)
    for i in range(0, n, 1): f = i / n; q = int(f * 3999); th = 2.7 + 1.5 * np.sin(f * 21 + 1) + wob[0][q] * 1.2; dab(c[i, 0] + wob[1][q] * 1.3, c[i, 1] + wob[2][q] * 1.3, max(1.2, th), min(1, .86 + .22 * wob[0][(q * 3) % 4000]), .02 + f * .62)
    if name in ('horse', 'lion', 'mammoth'): os.makedirs(R + '/Assets/_Project/Resources/Cave', exist_ok=True); open(R + f'/Assets/_Project/Resources/Cave/{name}.txt', 'w', newline='\n').write('\n'.join(f'{c[int(i * (n - 1) / 119), 0] / W:.4f} {1 - c[int(i * (n - 1) / 119), 1] / H:.4f}' for i in range(120)))
    # the inner lines: legs in front of the body, eye, mouth, folds; fur and spots are smoothed away first
    b = cv2.bilateralFilter(np.clip(G, 0, 255).astype(np.uint8), 15, 40, 13); b = cv2.GaussianBlur(b, (0, 0), 2.6); core = ni.binary_erosion(ins, iterations=9); e = cv2.Canny(b, 14, 34, L2gradient=True) > 0; e &= core; l, k = ni.label(e, np.ones((3, 3))); ls = []
    for j in range(1, k + 1):
        yy, xx = np.where(l == j)
        if len(xx) >= (26 if src not in ('dinofelis', 'tiktaalik') else 20): ls.append((xx, yy))
    ls.sort(key=lambda q: -len(q[0])); ls = ls[:46]
    for j, (xx, yy) in enumerate(ls):
        t = .66 + .22 * j / max(1, len(ls))
        for x, y in zip(xx, yy): dab(x, y, 1.15 + 1.0 * noise(1, 1, 1, int(x) // 23 + int(y) // 19 * 71)[0, 0], .80, t)
    # rubbed-in shade where the animal is dark, and along the inside of the line
    dist = ni.distance_transform_edt(ins); low = cv2.GaussianBlur(G, (0, 0), 7); sh = np.clip((mean - low) / 60 + .22, 0, 1) * .55 + np.exp(-dist / 15) * .34; sh *= ins * (.55 + .7 * noise(H, W, 5, 3)) * (.6 + .6 * noise(H, W, 34, 4)); late = np.clip(.80 + .2 * (np.mgrid[0:H, 0:W][1] / W), 0, 1)
    use = sh > ink; ink = np.maximum(ink, sh); when = np.where(use, late, when); grain = .60 + .55 * noise(H, W, 1.6, 9); ink = np.clip(cv2.GaussianBlur(ink.astype(np.float32), (0, 0), .8) * grain, 0, 1)
    och = np.zeros_like(ink); cv2.imwrite(OUT + name + '.png', (np.dstack([och, np.clip(when, 0, 1), ink]) * 255).astype(np.uint8)); print(name, W, H, len(ls), 'lines')
# your own hand: held against the wall while red ochre is blown round it
H, W = 512, 444; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); d = np.full((H, W), 1e9, np.float32)
def cap(x0, y0, x1, y1, r0, r1):
    global d; dx, dy = x1 - x0, y1 - y0; t = np.clip(((xx - x0) * dx + (yy - y0) * dy) / (dx * dx + dy * dy), 0, 1); d = np.minimum(d, np.hypot(xx - x0 - t * dx, yy - y0 - t * dy) - (r0 + (r1 - r0) * t))
cap(222, 330, 218, 290, 62, 60); cap(222, 340, 226, 520, 50, 40)
for a in [(176, 270, 140, 138, 19, 14), (208, 258, 198, 96, 20, 15), (241, 262, 256, 108, 19, 14), (270, 282, 306, 160, 17, 12), (176, 336, 92, 262, 23, 15)]: cap(*a)
r = np.hypot((xx - 218) / 178, (yy - 262) / 205); spray = np.clip(1.5 - r * 1.35 + (noise(H, W, 44, 5) - .5) * .7, 0, 1); ink = spray * np.clip((d + 1.5) / 7, 0, 1) * (.55 + .6 * noise(H, W, 1.5, 6)); dots = noise(H, W, 2, 7) > .93; ink = np.clip(ink + dots * np.clip(1.25 - r, 0, 1) * (d > 4) * .7, 0, 1); when = np.clip(r / 1.15 + (noise(H, W, 30, 8) - .5) * .25, 0, 1)
cv2.imwrite(OUT + 'hand.png', (np.dstack([np.ones_like(ink), when, ink]) * 255).astype(np.uint8))
