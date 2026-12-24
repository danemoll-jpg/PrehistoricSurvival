"""Tests the launcher's whole update -> start path on this PC from a real starter (7: The Observer's Test-LauncherUpdate.py): never touches a real install, saves or GitHub.
  python Tools/Launcher/Test-LauncherUpdate.py --starter <an older ...-starter.zip> --out <dir> [--game Builds/Next] [--rate 60] [--only new,old,menu,skip,fail]
A local signed release of the build is served from this PC; each scenario runs on its own copy of the older install, hidden, muted, with its own saves.
  new   the new launcher updates and starts      old   the installed older launcher (and older name) updates; the game puts the new launcher in place; a second start runs it
  menu  a button mid-download                   skip  B mid-download starts the installed game          fail  a game that closes at once: one retry, then the message"""
import argparse, hashlib, http.server, json, pathlib, shutil, socketserver, subprocess, sys, threading, time, zipfile, re

ROOT = pathlib.Path(__file__).resolve().parents[2]
NEW_LAUNCHER = ROOT/'Builds/Launcher/PrimalLegacyLauncher.exe'

NEW = 'PrimalLegacyLauncher.exe'; OLD = 'PrehistoricSurvivalLauncher.exe'

def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()

def serve(folder, rate):
    class H(http.server.SimpleHTTPRequestHandler):
        def __init__(s, *a, **k): super().__init__(*a, directory=str(folder), **k)
        def log_message(s, *a): pass
        def copyfile(s, src, dst):
            chunk = 256 * 1024; per = chunk / (rate * 1024 * 1024)
            while True:
                b = src.read(chunk)
                if not b: break
                t = time.time(); dst.write(b); d = per - (time.time() - t)
                if d > 0: time.sleep(d)
    class S(socketserver.ThreadingMixIn, http.server.HTTPServer): daemon_threads = True
    srv = S(('127.0.0.1', 0), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
    return srv

def install(starter, dest):
    if dest.exists(): shutil.rmtree(dest)
    dest.mkdir(parents=True)
    with zipfile.ZipFile(starter) as z: z.extractall(dest)
    return next(p for p in dest.iterdir() if p.is_dir())

def run(launcher, root, ev, catalog, extra=(), timeout=900):
    ev.mkdir(parents=True, exist_ok=True)
    args = [str(launcher), '--auto-check', '--root', str(root), '--test-save', str(ev/'saves'), '--evidence', str(ev), '--catalog', catalog, *extra]
    # on the hidden desktop, below normal priority: nothing may ever appear on Dan's screen
    line = subprocess.list2cmdline(args[1:]).replace('"', '`"')
    r = subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', f'& "{ROOT}/Tools/run_hidden.ps1" -Exe "{launcher}" -ArgList "{line}" -TimeoutSec {timeout}'], capture_output=True, text=True)
    (ev/'run.txt').write_text(r.stdout + r.stderr, encoding='utf-8'); m = re.search(r'EXIT (-?\d+)', r.stdout); return int(m.group(1)) if m else 'no exit: ' + r.stdout[-200:]

def state(root): return json.loads((root/'state.json').read_text(encoding='utf-8'))

def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument('--starter', type=pathlib.Path, required=True); a.add_argument('--out', type=pathlib.Path, required=True)
    a.add_argument('--game', type=pathlib.Path, default=ROOT/'Builds/Next'); a.add_argument('--rate', type=float, default=25)
    a.add_argument('--version'); a.add_argument('--build', type=int); a.add_argument('--only', default='new,old,menu,skip,fail')
    o = a.parse_args(); out = o.out.resolve(); out.mkdir(parents=True, exist_ok=True)
    version = o.version or re.search(r'Version = "([^"]+)"', (ROOT/'Assets/_Project/Scripts/Core/GameVersion.cs').read_text(encoding='utf-8')).group(1)
    build = o.build or int(re.search(r'public const int Build = (\d+);', (ROOT/'Assets/_Project/Scripts/Core/GameVersion.cs').read_text(encoding='utf-8')).group(1))
    rel = out/'release'; only = set(o.only.split(','))
    if only - {'fail'}:
        if rel.exists(): shutil.rmtree(rel)
        port = 48759   # the URLs are fixed when the release is signed: always served on this port
        subprocess.run([sys.executable, str(ROOT/'Tools/Launcher/make_release.py'), '--game', str(o.game),
                        '--notes', 'The second chapter: out of the water, as Tiktaalik.', '--out', str(rel), '--base-url', f'http://127.0.0.1:{port}'], check=True)
    port = 48759
    class H(http.server.SimpleHTTPRequestHandler):
        def __init__(s, *x, **k): super().__init__(*x, directory=str(rel/'assets'), **k)
        def log_message(s, *x): pass
        def copyfile(s, src, dst):
            chunk = 256 * 1024; per = chunk / (o.rate * 1024 * 1024)
            while True:
                b = src.read(chunk)
                if not b: break
                t = time.time(); dst.write(b); d = per - (time.time() - t)
                if d > 0: time.sleep(d)
    class S(socketserver.ThreadingMixIn, http.server.HTTPServer): daemon_threads = True; allow_reuse_address = True
    (rel/'assets').mkdir(parents=True, exist_ok=True)
    srv = S(('127.0.0.1', port), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
    catalog = f'http://127.0.0.1:{port}/update-catalog.json'
    new_hash = sha(NEW_LAUNCHER); results = []
    def line(name, ok, why): results.append(f'{name}: {"PASS" if ok else "FAIL"} - {why}'); print(results[-1], flush=True)
    def started(ev):
        j = ev/'startup.json'; return json.loads(j.read_text()) if j.exists() else None

    if 'new' in only:
        ev = out/'new'; root = install(o.starter, out/'inst_new'); shutil.copy2(NEW_LAUNCHER, root/NEW)
        t = time.time(); code = run(root/NEW, root, ev/'evidence', catalog); s = started(ev/'evidence')
        ok = code == 0 and s and str(build) in s['game'] and state(root)['game']['manifest']['build'] == build
        line('new', ok, f'exit {code}, {time.time()-t:.0f} s, started {s and s["game"]}, stages {len(list((ev/"evidence").glob("auto-*.png")))} captures')
        (root/'recovery.log').exists() and shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'old' in only:
        ev = out/'old'; root = install(o.starter, out/'inst_old'); old_hash = sha(root/OLD)
        code = run(root/OLD, root, ev/'evidence1', catalog); s = started(ev/'evidence1')
        time.sleep(3); swapped = sha(root/OLD) == new_hash
        code2 = run(root/OLD, root, ev/'evidence2', catalog); s2 = started(ev/'evidence2')
        log = (root/'recovery.log').read_text(encoding='utf-8', errors='replace')
        ok = code == 0 and s and swapped and code2 == 0 and s2 and 'Launcher build 2 started' in log and not (root/'PrehistoricSurvivalLauncher.exe.old').exists()
        line('old', ok, f'old launcher {old_hash[:8]} -> exit {code}, game started {bool(s)}; launcher swapped by the game {swapped}; second start exit {code2}, started {bool(s2)}, .old removed {not (root/"PrehistoricSurvivalLauncher.exe.old").exists()}')
        (root/'recovery.log').exists() and shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'menu' in only:
        ev = out/'menu'; root = install(o.starter, out/'inst_menu'); shutil.copy2(NEW_LAUNCHER, root/NEW)
        code = run(root/NEW, root, ev/'evidence', catalog, ['--test-press', '6000:down', '--test-press', '7000:down']); s = started(ev/'evidence')
        ok = code == 0 and s and str(build) in s['game']
        line('menu', ok, f'menu opened mid-download; exit {code}, started {s and s["game"]}')
        (root/'recovery.log').exists() and shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'skip' in only:
        ev = out/'skip'; root = install(o.starter, out/'inst_skip'); shutil.copy2(NEW_LAUNCHER, root/NEW); before = state(root)['game']['manifest']['build']
        code = run(root/NEW, root, ev/'evidence', catalog, ['--test-press', '8000:b']); s = started(ev/'evidence')
        ok = code == 0 and s and str(before) in s['game'] and state(root)['game']['manifest']['build'] == before
        line('skip', ok, f'B mid-download; exit {code}, started {s and s["game"]} (installed {before})')
        (root/'recovery.log').exists() and shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'fail' in only:
        ev = out/'fail'; root = install(o.starter, out/'inst_fail'); shutil.copy2(NEW_LAUNCHER, root/NEW)
        st = state(root); game = root/st['game']['directory']/'PrehistoricSurvival.exe'; shutil.copy2(r'C:\Windows\System32\where.exe', game)   # exits at once
        # no newer release offered: point at a catalog that fails, so it plays the installed (broken) game
        code = run(root/NEW, root, ev/'evidence', 'http://127.0.0.1:1/none.json', timeout=180)
        log = (root/'recovery.log').read_text(encoding='utf-8', errors='replace')
        ok = 'trying once more' in log and (ev/'evidence/failure.txt').exists() and (ev/'evidence/start-failed.png').exists()
        line('fail', ok, f'exit {code}; retried {"trying once more" in log}; failure screen {(ev/"evidence/start-failed.png").exists()}')
        (root/'recovery.log').exists() and shutil.copy2(root/'recovery.log', ev/'recovery.log')

    srv.shutdown()
    (out/'RESULTS.txt').write_text('\n'.join(results) + '\n', encoding='utf-8')
    print(f'LAUNCHER UPDATE TEST : {sum("PASS" in r for r in results)}/{len(results)} PASS')
    for d in out.glob('inst_*'): shutil.rmtree(d, ignore_errors=True)

if __name__ == '__main__': main()
