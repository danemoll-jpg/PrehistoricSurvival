"""SourceArt/Images -> Assets/_Project/Art/Textures: seamless tiles (albedo + height in alpha, normal map) and the leaf atlas.
Run with a Python that has PIL, numpy, scipy (on this PC: the python.org install, not the one on PATH)."""
import numpy as np, pathlib
from PIL import Image
from scipy import ndimage as nd
R = pathlib.Path(__file__).resolve().parent.parent; S = R/"SourceArt/Images"; O = R/"Assets/_Project/Art/Textures"; O.mkdir(parents=True, exist_ok=True)

def seamless(a, m):
    """cross-fades the opposite edge in over m pixels, both ways"""
    for ax in (0, 1):
        a = np.moveaxis(a, ax, 0); n = a.shape[0]; w = np.linspace(0, 1, m)[:, None, None]; w = w*w*(3-2*w)
        out = a[:n-m].copy(); out[:m] = a[:m]*w + a[n-m:]*(1-w); a = np.moveaxis(out, 0, ax)
    return a

def tile(name, strength, flat=0.6):
    a = np.asarray(Image.open(S/(name+".png")).convert("RGB")).astype(np.float32)/255
    a = seamless(a, 128); a = np.asarray(Image.fromarray((a*255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS)).astype(np.float32)/255
    g = a.mean(2); low = nd.gaussian_filter(g, 90, mode="wrap"); a = np.clip(a*(1-flat+flat*g.mean()/np.maximum(low, .05))[..., None], 0, 1)
    g = a.mean(2); h = sum(w*(nd.gaussian_filter(g, s, mode="wrap")-nd.gaussian_filter(g, s*6, mode="wrap")) for s, w in ((.7, .5), (2, 1), (6, 1.6)))
    lo, hi = np.percentile(h, (1, 99)); h = np.clip((h-lo)/(hi-lo), 0, 1)
    dx = nd.sobel(h, 1, mode="wrap"); dy = nd.sobel(h, 0, mode="wrap")
    n = np.stack([-dx*strength, dy*strength, np.ones_like(h)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray((np.dstack([a, h])*255).astype(np.uint8), "RGBA").save(O/f"{name}_a.png")
    Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(O/f"{name}_n.png")

for n, s in (("bark", 1.3), ("bark_moss", 1.3), ("wood_inside", 1.2), ("moss", 1.0), ("litter", 1.3), ("nest", 1.2)): tile(n, s)

# leaf atlas 4 x 4 cells of 512: stem at the bottom of each cell, colours bled outwards under the transparent part
CELLS = ["sprig_redwood", "sprig_laurel", "sprig_plane", "sprig_ginkgo", "fern", "cycad", "lichen", "moss_tuft", "dead_leaf", "dead_ginkgo", "dead_redwood", "nest_fibre"]
C = 768; atlas = np.zeros((C*4, C*4, 4), np.uint8); at = atlas.astype(np.float32)
for i, n in enumerate(CELLS):
    im = Image.open(S/(n+".png")).convert("RGBA"); al = np.asarray(im)[..., 3]; ys, xs = np.where(al > 60)
    im = im.crop((xs.min(), ys.min(), xs.max()+1, ys.max()+1)); 
    if n == "lichen": im = im.transpose(Image.FLIP_TOP_BOTTOM)
    P = 10; k = (C-2*P)/max(im.size); im = im.resize((max(1, int(im.width*k)), max(1, int(im.height*k))), Image.LANCZOS)
    cell = np.zeros((C, C, 4), np.uint8); x = (C-im.width)//2; cell[C-P-im.height:C-P, x:x+im.width] = np.asarray(im)
    solid = cell[..., 3] > 200; idx = nd.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    rgb = cell[..., :3][idx[0], idx[1]]; at[(i//4)*C:(i//4+1)*C, (i%4)*C:(i%4+1)*C] = np.dstack([rgb, cell[..., 3]])
    print(n, "width/height", round(im.width/im.height, 2))
Image.fromarray(at.astype(np.uint8), "RGBA").save(O/"leaves_a.png")
