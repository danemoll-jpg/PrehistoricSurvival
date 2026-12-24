"""Images and 3D models through the Meshy API (Dan's account). The key comes only from MESHY_API_KEY; never printed or saved.

  python Tools/meshy.py balance
  python Tools/meshy.py image [names...]    Tools/art_images.json  -> SourceArt/Images/<name>.png
  python Tools/meshy.py model [names...]    Tools/art_models.json  -> SourceArt/Meshy/<name>/ (model.glb, textures, preview.png)
Names already made are skipped (delete the file, or --force). Credits used are appended to Tools/meshy_credits.csv.
"""
import base64, concurrent.futures as cf, json, os, sys, time, urllib.request, urllib.error
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent
API = "https://api.meshy.ai/openapi/v1/"

def call(method, path, body=None):
    k = os.environ.get("MESHY_API_KEY") or sys.exit("MESHY_API_KEY is not set")
    for attempt in range(6):
        req = urllib.request.Request(API + path, method=method, data=json.dumps(body).encode() if body else None,
                                     headers={"Authorization": "Bearer " + k, "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return json.loads(r.read())
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503) and method == "GET" or e.code == 429: time.sleep(5 * (attempt + 1)); continue
            raise RuntimeError(f"{method} {path}: HTTP {e.code} {e.read()[:300].decode(errors='replace')}") from None
        except (urllib.error.URLError, TimeoutError):
            if method != "GET": raise
            time.sleep(5)
    raise RuntimeError(path + ": gave up")

def get(url, path):
    with urllib.request.urlopen(url, timeout=300) as r: Path(path).write_bytes(r.read())

def wait(kind, tid):
    while True:
        t = call("GET", f"{kind}/{tid}")
        if t["status"] not in ("PENDING", "IN_PROGRESS"): return t
        time.sleep(4)

def log(name, kind, t):
    with open(ROOT / "Tools/meshy_credits.csv", "a") as f: f.write(f"{time.strftime('%Y-%m-%d %H:%M')},{kind},{name},{t.get('consumed_credits')}\n")

def image(name, spec):
    out = ROOT / "SourceArt/Images" / (name + ".png")
    if out.exists() and "--force" not in sys.argv: return f"{name}: have it"
    body = {"ai_model": spec.get("model", "nano-banana-pro"), "prompt": spec["prompt"], "aspect_ratio": spec.get("aspect", "1:1")}
    if spec.get("cutout"): body["remove_background"] = True
    t = wait("text-to-image", call("POST", "text-to-image", body)["result"]); log(name, "image", t)
    if t["status"] != "SUCCEEDED": return f"{name}: {t['status']} {t.get('task_error')}"
    get(t["image_urls"][0], out); return f"{name}: ok"

def model(name, spec):
    out = ROOT / "SourceArt/Meshy" / name
    if (out / "model.glb").exists() and "--force" not in sys.argv: return f"{name}: have it"
    out.mkdir(parents=True, exist_ok=True)
    img = ROOT / "SourceArt/Images" / (spec.get("image", name) + ".png")
    body = {"image_url": "data:image/png;base64," + base64.b64encode(img.read_bytes()).decode(), "ai_model": "latest", "should_remesh": True,
            "topology": "triangle", "target_polycount": spec["tris"], "should_texture": True, "enable_pbr": True, "texture_resolution": spec.get("tex", "2k")}
    tj = out / "task.json"
    tid = json.loads(tj.read_text())["id"] if tj.exists() and "--force" not in sys.argv else call("POST", "image-to-3d", body)["result"]
    tj.write_text(json.dumps({"id": tid}))
    t = wait("image-to-3d", tid); log(name, "model", t)
    if t["status"] != "SUCCEEDED": tj.unlink(); return f"{name}: {t['status']} {t.get('task_error')}"
    get(t["model_urls"]["glb"], out / "model.glb")
    for ch, u in ((t.get("texture_urls") or [{}])[0]).items():
        if u: get(u, out / f"{ch}.png")
    if t.get("thumbnail_url"): get(t["thumbnail_url"], out / "preview.png")
    return f"{name}: ok"

if __name__ == "__main__":
    if sys.argv[1] == "image":   # Dan, 2026-12-24: Meshy credits are for 3D models only
        sys.exit("Pictures are not made with Meshy any more: write the prompt in Docs/MODELS-NEEDED.md and Dan has the picture drawn.")
    mode, names = sys.argv[1], [a for a in sys.argv[2:] if a != "--force"]
    if mode == "balance": print(call("GET", "balance")); sys.exit()
    specs = json.loads((ROOT / f"Tools/art_{mode}s.json").read_text(encoding="utf-8"))
    unknown = [n for n in names if n not in specs]
    if unknown: sys.exit(f"unknown: {unknown}")
    with cf.ThreadPoolExecutor(8) as ex:
        futs = {ex.submit({"image": image, "model": model}[mode], n, specs[n]): n for n in (names or specs)}
        for f in cf.as_completed(futs):
            try: print(f.result(), flush=True)
            except Exception as e: print(f"{futs[f]}: ERROR {e}", flush=True)
