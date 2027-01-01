"""The animal guide: animals.json (text, researched) -> Resources/guide.json, and Dan's pictures -> Resources/Guide/<id>.jpg, all cut to the same shape.
usage: python Tools/make_guide.py <animals.json>"""
import json, sys, os
import numpy as np
from PIL import Image
PIC = {'yi-qi':'yi_qi','hyneria':'hyneria','hallucigenia':'hallucigenia_seven','tree-snake':'snake_straight','toothed-bird':'bird','tyrannosaurus':'rex','triceratops':'trike','primoptynx':'owl','cimolodon':'mammal','acheroraptor':'raptor','eurygnathohippus':'horse','wild-horse':'horse','impala':'antelope','palaeoloxodon':'elephant','homo-erectus':'homo_erectus','homo-sapiens':'ice_age_human','woolly-mammoth':'mammoth','cave-lion':'cave_lion','dorudon':'dorudon_fin','ekembo':'ekembo_clean','theropithecus':'theropithecus_clean'}
W, H = 630, 450
a = json.load(open(sys.argv[1], encoding='utf-8')); out = 'Assets/_Project/Resources/'; ids = set()
for e in a:
    assert e['id'] not in ids; ids.add(e['id'])
    for k in ('known', 'guessed', 'madeUp', 'sources'): assert e[k], (e['id'], k)
    for s in e['sources']: assert s['url'].startswith('https://'), s
    p = f"SourceArt/Images/c_{PIC.get(e['id'], e['id'])}.png"
    if not os.path.exists(p): print('no picture:', e['id']); continue
    im = Image.open(p).convert('RGB'); x = np.asarray(im).astype(float); edge = np.concatenate([x[:8].reshape(-1, 3), x[:, :8].reshape(-1, 3), x[:, -8:].reshape(-1, 3)]); bg = np.median(edge, 0)
    d = np.abs(x - bg).max(2) > 42; ys, xs = np.where(d); t, b = np.percentile(ys, [.2, 99.8]); l, r = np.percentile(xs, [.2, 99.8]); m = .06 * max(r - l, b - t); l -= m; r += m; t -= m; b += m
    w, h = r - l, b - t; cx, cy = (l + r) / 2, (t + b) / 2
    if w / h < W / H: w = h * W / H
    else: h = w * H / W
    box = [int(v) for v in (cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2)]; iw, ih = im.size
    pad = [max(0, -box[0]), max(0, -box[1]), max(0, box[2] - iw), max(0, box[3] - ih)]
    q = np.pad(np.asarray(im), ((pad[1], pad[3]), (pad[0], pad[2]), (0, 0)), mode='edge'); im = Image.fromarray(q).crop((box[0] + pad[0], box[1] + pad[1], box[2] + pad[0], box[3] + pad[1]))
    im.resize((W, H), Image.LANCZOS).save(out + f"Guide/{e['id']}.jpg", quality=90)
if os.path.exists('SourceArt/Images/g_cell.jpg'): Image.open('SourceArt/Images/g_cell.jpg').convert('RGB').resize((W, H), Image.LANCZOS).save(out + 'Guide/first-cell.jpg', quality=90)
json.dump({'animals': a}, open(out + 'guide.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1); print(len(a), 'animals')
