"""The songs for the game: SourceArt/Music/m_*.mp3 -> Assets/_Project/Resources/Music/m_*.ogg
Same loudness for all, silence at both ends cut off, tags removed. Where a song neither begins nor ends softly, its end is blended into its beginning so that it can go round.
Nothing is ever played: everything is measured. python Tools/make_music.py [measure | names of the songs to make; none = all]"""
import glob, os, re, subprocess, sys
import numpy as np, soundfile as sf
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); out = os.path.join(root, "Assets/_Project/Resources/Music"); os.makedirs(out, exist_ok=True)
def loud(p):
    e = subprocess.run(["ffmpeg", "-hide_banner", "-i", p, "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr[-900:]
    return [float(re.search(k + r":\s+(-?[\d.]+)", e).group(1)) for k in ("I", "LRA", "Peak")]
db = lambda x: 20 * np.log10(max(1e-6, float(x)))
for p in sorted(glob.glob(os.path.join(root, "SourceArt/Music/m_*.mp3"))):
    n = os.path.basename(p)[:-4]; x, sr = sf.read(p, dtype="float32", always_2d=True); I, lra, pk = loud(p); w = sr // 10; k = len(x) // w; e = np.sqrt((x[:k * w].reshape(k, -1) ** 2).mean(1)); mid = np.median(e); on = np.nonzero(e > 10 ** (-50 / 20))[0]; a, b = on[0] * w, min(len(x), (on[-1] + 1) * w); y = x[a:b]
    es = e[on[0]:on[-1] + 1]; head, tail = db(es[:10].mean()) - db(mid), db(es[-10:].mean()) - db(mid); blend = tail > -14; s = int(sr * 4)
    if blend:   # the last four seconds fade out over the first four
        t = np.linspace(0, np.pi / 2, s)[:, None]; y = np.concatenate([y[-s:] * np.cos(t) + y[:s] * np.sin(t), y[s:-s]])
    print(f"{n:20s} {len(x)/sr:6.1f} s  {I:6.1f} LUFS  range {lra:4.1f}  peak {pk:5.1f}  silence {a/sr:4.1f}/{(len(x)-b)/sr:4.1f} s  first second {head:6.1f} dB, last {tail:6.1f} dB {'blended' if blend else 'ends softly'}  loudest part {np.argmax(np.convolve(e, np.ones(100)/100, 'same'))/10:5.0f} s")
    if sys.argv[1:] == ["measure"] or (sys.argv[1:] and n not in sys.argv[1:]): continue
    q = os.path.join(out, n + ".ogg"); wav = os.path.join(root, "local", "song.wav"); sf.write(wav, y, sr, subtype="FLOAT"); g = -18 - I
    r = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", wav, "-map_metadata", "-1", "-af", f"volume={g:.2f}dB,alimiter=limit=0.89:level=0", "-ar", "44100", "-c:a", "libvorbis", "-q:a", "4", q], capture_output=True, text=True); os.remove(wav); assert r.returncode == 0, r.stderr
    z, zr = sf.read(q, dtype="float32", always_2d=True); I2, _, pk2 = loud(q); print(f"{'':20s} -> {len(z)/zr:6.1f} s {I2:6.1f} LUFS peak {pk2:5.1f}, step from end to start {db(np.abs(z[0]-z[-1]).max()):.0f} dB, {os.path.getsize(q)/1e6:.1f} MB")
