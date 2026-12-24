"""All of the game's artwork from Dan's two posters (SourceArt/Title/poster_wide.png 1672x941, poster_tall.png 1024x1536): SourceArt/Title/Artwork (what is
installed beside the launcher, for Steam), Launcher/PrimalLegacy.ico and the game's own first page (Assets/_Project/Art/Title/poster.jpg)."""
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
R = pathlib.Path(__file__).resolve().parents[2]; T = R/'SourceArt/Title'; O = T/'Artwork'; O.mkdir(exist_ok=True)
wide = Image.open(T/'poster_wide.png').convert('RGB'); tall = Image.open(T/'poster_tall.png').convert('RGB'); L = Image.LANCZOS; W, H = wide.size
wide.resize((1440, 810), L).save(O/'PrimalLegacy-Cover.png'); wide.resize((1440, 810), L).save(R/'Launcher/cover.jpg', quality=90); tall.resize((600, 900), L).save(O/'Steam-Grid-Portrait.png')
h = round(W*430/920); wide.crop((0, 12, W, 12+h)).resize((920, 430), L).save(O/'Steam-Grid-Landscape.png')
h = round(W*620/1920); wide.crop((0, 210, W, 210+h)).resize((1920, 620), L).save(O/'Steam-Hero.png')   # below the title: no words on it
# the title by itself: the stone letters are light and warm on a dark, cold sky; cracks inside the letters are closed again
t = wide.crop((285, 40, 1395, 212)); a = np.asarray(t).astype(float); lum = a.mean(2); warm = a[..., 0]-a[..., 2]; m = np.clip((lum+warm*.9-112)/45, 0, 1)
m[:17] = 0; m[118:, :195] = 0; m[118:, 905:] = 0; m[:, 1085:] = 0   # leaves above, the tyrannosaur's back and the clouds below
mi = Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7)); mi = mi.filter(ImageFilter.GaussianBlur(.6)); g = t.convert('RGBA'); g.putalpha(mi); g = g.crop(mi.point(lambda v: 255 if v > 90 else 0).getbbox()); g.save(O/'Steam-Logo.png')
s = 262; i = wide.crop((742, 262, 742+s, 262+s)).resize((256, 256), L).convert('RGBA'); m = Image.new('L', (1024, 1024)); ImageDraw.Draw(m).rounded_rectangle((12, 12, 1012, 1012), 180, fill=255); i.putalpha(m.resize((256, 256), L)); i.save(O/'PrimalLegacy-Icon.png')
for f in (R/'Launcher/PrimalLegacy.ico', O/'PrimalLegacy.ico'): i.save(f, sizes=[(q, q) for q in (256, 128, 64, 48, 32, 24, 16)])
i.save(R/'Assets/_Project/Art/Title/icon.png'); wide.save(R/'Assets/_Project/Art/Title/poster.jpg', quality=94)
(O/'ARTWORK.txt').write_text('''Primal Legacy: the pictures for Steam (after adding PrimalLegacyLauncher.exe as a non-Steam game)

In Steam: right-click the game in the library > Manage > Set custom artwork.
  Steam-Grid-Portrait.png    600 x 900    the library picture
  Steam-Grid-Landscape.png   920 x 430    the wide picture (recent games)
  Steam-Hero.png             1920 x 620   the header behind the title
  Steam-Logo.png             transparent  the title over the header
  PrimalLegacy-Icon.png                   the icon (Properties > the small square beside the name)
  PrimalLegacy-Cover.png                  the launcher's own picture

The game keeps these up to date with every new version.
''', encoding='utf-8')
c = Image.new('RGB', (1960, 1500), (40, 70, 110)); c.paste(Image.open(O/'Steam-Hero.png'), (0, 0)); lg = Image.open(O/'Steam-Logo.png'); c.paste(lg, (20, 640), lg); c.paste(Image.open(O/'Steam-Grid-Landscape.png'), (20, 850)); c.paste(i, (1200, 640), i); q = i.resize((48, 48), L); c.paste(q, (1500, 640), q); q = i.resize((24, 24), L); c.paste(q, (1560, 640), q); p = Image.open(O/'Steam-Grid-Portrait.png').resize((400, 600)); c.paste(p, (1200, 900)); (R/'local').mkdir(exist_ok=True); c.save(R/'local/art.jpg')
