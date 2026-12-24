"""Primal Legacy release, made locally (Chastain Rush's Prepare-LauncherRelease.py and Package-LauncherStarter.py in one, without the
soundtrack: this game has no bundled music). Never uploads; Publish-LauncherRelease.py does that.

  python Tools/Launcher/make_release.py --out Builds/Releases/0.1.0 --notes "..."

Reads the version from Assets/_Project/Scripts/Core/GameVersion.cs, the game from Builds/Windows, the launcher from Builds/Launcher
(Build-Launcher.ps1, and -CoreOnly for LauncherChecks.exe). Writes into --out (a new folder):
  assets/game.zip, game-manifest.json, update-catalog.json (both signed with Builds/PublisherPrivate/launcher-signing.pem)
  assets/PrimalLegacy-<version>-starter.zip  (PrimalLegacy/: the launcher, cover, README, state.json, versions/<build>/...)
  INVENTORY.json (what Publish-LauncherRelease.py uploads)
The game carries its launcher (Launcher/PrimalLegacyLauncher.exe + launcher.json) so later launchers can update themselves.
The starter ZIP is extracted again and opened by the launcher's own store (LauncherChecks status) before anything is called done."""
import argparse, base64, hashlib, json, pathlib, re, shutil, subprocess, zipfile
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import padding

ROOT = pathlib.Path(__file__).resolve().parents[2]
REPO = 'danemoll-jpg/PrehistoricSurvival-releases'
FILE_LIMIT = int(1.8 * 1024 ** 3)
SKIP = ('_BurstDebugInformation_DoNotShip', '_BackUpThisFolder_ButDontShipItWithYourGame')

def digest(path):
    h = hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda: f.read(1024 * 1024), b''): h.update(b)
    return h.hexdigest()

def inventory(root):
    out = []
    for p in sorted(root.rglob('*')):
        if p.is_symlink() or p.is_junction(): raise ValueError(f'Linked input forbidden: {p}')
        if p.is_file(): out.append(dict(path=p.relative_to(root).as_posix(), bytes=p.stat().st_size, sha256=digest(p)))
    big = [f for f in out if f['bytes'] >= FILE_LIMIT]
    if big: raise ValueError('Over the 1.8 GiB per-file limit: ' + ', '.join(f['path'] for f in big))
    return out

def sign(payload, key):
    raw = json.dumps(payload, sort_keys=True, separators=(',', ':'), ensure_ascii=False).encode()
    public = json.loads((ROOT / 'Launcher/pinned-key.json').read_text())
    return dict(keyId=public['keyId'], payload=base64.b64encode(raw).decode(),
                signature=base64.b64encode(key.sign(raw, padding.PKCS1v15(), hashes.SHA256())).decode())

def blank_user(root):
    # the compiler writes the build PC's user folder into the game code; the downloads are public
    import getpass
    u = getpass.getuser(); mask = ('player' * 9)[:len(u)]
    for f in root.rglob('*'):
        if not f.is_file(): continue
        b = f.read_bytes(); c = b
        for e in ('ascii', 'utf-16le'): c = c.replace(('Users\\' + u).encode(e), ('Users\\' + mask).encode(e))
        if c != b: f.write_bytes(c)
        if any(u.encode(e) in c for e in ('ascii', 'utf-16le')): raise ValueError('User name still in ' + str(f))

def write(path, obj): path.write_text(json.dumps(obj, indent=2), encoding='utf-8')

def version():
    text = (ROOT / 'Assets/_Project/Scripts/Core/GameVersion.cs').read_text(encoding='utf-8-sig')
    return re.search(r'Version\s*=\s*"([^"]+)"', text).group(1), int(re.search(r'Build\s*=\s*(\d+)', text).group(1))

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--out', type=pathlib.Path, required=True); p.add_argument('--notes', required=True)
    p.add_argument('--game', type=pathlib.Path, default=ROOT / 'Builds/Windows')
    p.add_argument('--key', type=pathlib.Path, default=ROOT / 'Builds/PublisherPrivate/launcher-signing.pem')
    p.add_argument('--base-url', help='only for a local test of the update')
    a = p.parse_args()
    ver, build = version(); tag = 'v' + ver
    launcher = ROOT / 'Builds/Launcher/PrimalLegacyLauncher.exe'; checks = ROOT / 'Builds/Launcher/LauncherChecks.exe'
    if a.out.exists(): raise ValueError('Output must be a new folder')
    if not (a.game / 'PrimalLegacy.exe').is_file(): raise ValueError('No game build at ' + str(a.game))
    if __import__('getpass').getuser().encode('utf-16le') in launcher.read_bytes(): raise ValueError('The launcher carries the user name: build it with /DNDEBUG')
    if not launcher.is_file() or not checks.is_file(): raise ValueError('Build the launcher first (Build-Launcher.ps1 and -CoreOnly)')
    info = (a.game / 'BUILD_INFO.txt').read_text(encoding='utf-8') if (a.game / 'BUILD_INFO.txt').is_file() else ''
    if f'Primal Legacy {ver} (build {build})' not in info: raise ValueError(f'Builds/Windows is not a {ver} build (BUILD_INFO.txt)')
    key = serialization.load_pem_private_key(a.key.read_bytes(), password=None)
    base = a.base_url or f'https://github.com/{REPO}/releases/download/{tag}'
    work = a.out / 'work'; assets = a.out / 'assets'; starter = work / 'PrimalLegacy'
    runtime = starter / 'versions' / str(build)
    for d in (assets, runtime): d.mkdir(parents=True)
    for item in a.game.iterdir():
        if item.name.endswith(SKIP): continue
        if item.is_dir(): shutil.copytree(item, runtime / item.name)
        else: shutil.copy2(item, runtime / item.name)
    blank_user(runtime)
    (runtime / 'Launcher').mkdir(); shutil.copy2(launcher, runtime / 'Launcher/PrimalLegacyLauncher.exe')
    write(runtime / 'Launcher/launcher.json', dict(build=int(re.search(r'LauncherBuild=(\d+)', (ROOT / 'Launcher/core.hpp').read_text(encoding='utf-8')).group(1))))
    files = inventory(runtime); game_zip = assets / 'game.zip'
    with zipfile.ZipFile(game_zip, 'w', zipfile.ZIP_DEFLATED, compresslevel=5) as z:
        for f in files: z.write(runtime / f['path'], f['path'])
    gm = dict(schema=1, type='game', platform='windows-x64', minLauncher=1, build=build, version=ver, notes=a.notes, saveSchema=1, files=files,
              package=dict(url=base + '/game.zip', bytes=game_zip.stat().st_size, sha256=digest(game_zip)))
    write(assets / 'game-manifest.json', sign(gm, key))
    write(assets / 'update-catalog.json', sign(dict(schema=1, type='catalog', game=base + '/game-manifest.json'), key))
    # The starter: launcher + this game already installed, so the first start needs no download.
    shutil.copy2(launcher, starter / 'PrimalLegacyLauncher.exe')
    for art in sorted((ROOT / 'SourceArt/Title/Artwork').iterdir()): shutil.copy2(art, starter / art.name)   # for Steam; the game renews them after an update
    shutil.copy2(ROOT / 'Docs/Starter/README-LAUNCHER.md', starter / 'README-LAUNCHER.md')
    shutil.copy2(assets / 'game-manifest.json', starter / 'game-manifest.json')
    lic = starter / 'Launcher-Licenses'; lic.mkdir()
    for name in ('JSON-LICENSE.txt', 'MINIZ-LICENSE.txt'): shutil.copy2(ROOT / 'Launcher/vendor' / name, lic / name)
    (starter / 'shared/PersonalMusic').mkdir(parents=True)
    write(starter / 'state.json', dict(schema=1, game=dict(directory=f'versions/{build}', manifest=gm), highestGameBuild=build))
    sfiles = inventory(starter); archive = assets / f'PrimalLegacy-{ver}-starter.zip'
    with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED, compresslevel=5) as z:
        for f in sfiles: z.write(starter / f['path'], 'PrimalLegacy/' + f['path'])
        z.writestr('PrimalLegacy/shared/PersonalMusic/', '')
    if archive.stat().st_size >= 2 * 1024 ** 3: raise ValueError('Starter over the 2 GiB release asset limit')
    # Checks: the launcher's own signature check on both signed files, then its store opens the extracted starter.
    for name in ('game-manifest.json', 'update-catalog.json'):
        r = subprocess.run([str(checks), str(work / 'verify-root'), str(work / 'verify-saves'), 'verify', str(assets / name)], capture_output=True, text=True)
        if r.returncode: raise ValueError(f'Signature check failed for {name}: {r.stderr.strip()}')
    extracted = work / 'extracted'
    with zipfile.ZipFile(archive) as z: z.extractall(extracted)
    if inventory(extracted / 'PrimalLegacy') != sfiles: raise ValueError('Extracted starter differs')
    s = subprocess.run([str(checks), str(extracted / 'PrimalLegacy'), str(work / 'status-saves'), 'status'], capture_output=True, text=True)
    if s.returncode or json.loads(s.stdout)['game']['manifest']['build'] != build: raise ValueError('Launcher cannot open the extracted starter: ' + s.stderr)
    shutil.rmtree(work)
    write(a.out / 'INVENTORY.json', dict(tag=tag, title=f'Primal Legacy {ver}', latest=True, game=dict(version=ver, build=build, notes=a.notes),
                                        assets=inventory(assets), starterFiles=len(sfiles), publication='LOCAL DRAFT ONLY'))
    print(json.dumps(dict(tag=tag, starter=str(archive), starterBytes=archive.stat().st_size, gameZipBytes=game_zip.stat().st_size, files=len(files))))

if __name__ == '__main__': main()
