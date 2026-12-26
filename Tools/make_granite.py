"""The boulders of the valley: weathered granite, grains of three minerals, dark water stains, cracks and pale lichen. Tiles. Colour + height in alpha, and a normal map."""
import re, pathlib
src = (pathlib.Path(__file__).resolve().parent/"make_mud.py").read_text(encoding="utf8"); exec(src.split("# mud:")[0].replace("default_rng(375)", "default_rng(88)"))
big, mid, fin, gr = noise(80), noise(14), noise(3), noise(1.1); d1, d2, i = cells(9000, .3); m = r.random(9000)[i]; edge = np.clip((d2-d1)/2.2, 0, 1)
g = np.where(m < .42, .60, np.where(m < .82, .50, .30)) + .05*gr; c = g[..., None]*np.where(m[..., None] < .42, C(1.06, .93, .82), np.where(m[..., None] < .82, C(1, .97, .92), C(.95, .95, 1)))
c = c*.55 + .45*(.49+.05*fin)[..., None]*C(1.04, .96, .87); c *= (1+.07*mid+.08*big)[..., None]                       # weathering softens the grain
st = np.clip(noise(46)*.7+mid*.25-.55, 0, 1)[..., None]; c = c*(1-.42*st)                                            # dark stains
a1, a2, _ = cells(7, 6); w = noise(55); cr = np.clip(1-(a2-a1)/3.2, 0, 1)*np.clip(.2+.8*w, 0, 1); c *= (1-.72*cr)[..., None]
l1, l2, k = cells(150, 2.5); s = (4+26*r.random(150)**3)[k]*(r.random(150) < .5)[k]; li = np.clip((s-l1+fin*1.6)/3, 0, 1)*np.clip(.6+.25*gr, 0, 1); c = c*(1-.75*li[..., None])+C(.60, .61, .50)*(.75*li[..., None])
pit = np.clip(noise(5)-1.5, 0, 1); h = big*.25+mid*.45+fin*.22+gr*.12+edge*.12-cr*2.4-pit*.8+li*.15; save("granite", c, h, 2.0)
