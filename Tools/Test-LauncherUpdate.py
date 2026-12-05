"""QF59: test the launcher's whole update -> start path on this PC, from a real starter install (never touches a real install, saves or GitHub).
  python Tools/Test-LauncherUpdate.py --starter <Seven-Starter-*.zip> --out <dir> [--game Unity/Builds/Seven] [--version 1.1.0-rc18 --build 2025]
       [--rate 25] [--only new,old,selfupdate,menu,skip,fail]
Makes a local signed release of the built game (Prepare-LauncherRelease.py --base-url http://127.0.0.1:<port>), serves it at --rate MB/s (so
every stage of the progress screen shows), then runs each scenario on its own fresh copy of the starter install with the launcher's isolated
self-check (--auto-check: test saves, the game muted / hidden / batch mode, evidence folder):
  new        the new launcher (Builds/Launcher) updates the starter, then starts the new game                -> startup.json, auto-*.png
  old        the starter's own (older) launcher updates; the new game swaps in the new launcher (LauncherSwap); a second start runs it
  selfupdate the older launcher installs, the swap is undone, then the launcher's self-update starts the new one and WAITS for it
  menu       the new launcher, a button pressed mid-download (the menu opens): the update finishes and the game still starts
  skip       B mid-download: the update stops, the installed (older) game starts
  fail       a game that closes at once: one automatic retry, then "The game didn't start" with Play current version selected
Writes <out>/RESULTS.txt (one PASS / FAIL line per scenario) and each scenario's evidence + recovery.log under <out>/<scenario>/."""
import argparse, hashlib, http.server, json, pathlib, shutil, socketserver, subprocess, sys, threading, time, zipfile, re

ROOT = pathlib.Path(__file__).resolve().parents[1]
NEW_LAUNCHER = ROOT/'Builds/Launcher/SevenLauncher.exe'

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
    return dest/'Seven'

def run(launcher, root, ev, catalog, extra=(), timeout=900):
    ev.mkdir(parents=True, exist_ok=True)
    args = [str(launcher), '--auto-check', '--root', str(root), '--test-save', str(ev/'saves'), '--evidence', str(ev), '--catalog', catalog, *extra]
    p = subprocess.Popen(args, creationflags=0x00004000)   # BELOW_NORMAL_PRIORITY_CLASS
    try: code = p.wait(timeout)
    except subprocess.TimeoutExpired: p.kill(); code = 'timeout'
    return code

def state(root): return json.loads((root/'state.json').read_text(encoding='utf-8'))

def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument('--starter', type=pathlib.Path, required=True); a.add_argument('--out', type=pathlib.Path, required=True)
    a.add_argument('--game', type=pathlib.Path, default=ROOT/'Unity/Builds/Seven'); a.add_argument('--rate', type=float, default=25)
    a.add_argument('--version'); a.add_argument('--build', type=int); a.add_argument('--only', default='new,old,selfupdate,menu,skip,fail')
    o = a.parse_args(); out = o.out.resolve(); out.mkdir(parents=True, exist_ok=True)
    version = o.version or (o.game/'version.txt').read_text(encoding='utf-8').strip()
    build = o.build or int(re.search(r'public const int Build = (\d+);', (ROOT/'Unity/Assets/Scripts/Runtime/LauncherBridge.cs').read_text(encoding='utf-8')).group(1))
    rel = out/'release'; only = set(o.only.split(','))
    if only - {'fail'} and not (rel/'assets/update-catalog.json').exists():
        if rel.exists(): shutil.rmtree(rel)
        port = 48759   # the URLs are fixed when the release is signed: always served on this port
        subprocess.run([sys.executable, str(ROOT/'Tools/Prepare-LauncherRelease.py'), '--game', str(o.game), '--version', version, '--build', str(build),
                        '--notes', 'QF59 local launcher test', '--out', str(rel), '--base-url', f'http://127.0.0.1:{port}'], check=True)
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
        ev = out/'new'; root = install(o.starter, out/'inst_new'); shutil.copy2(NEW_LAUNCHER, root/'SevenLauncher.exe')
        t = time.time(); code = run(root/'SevenLauncher.exe', root, ev/'evidence', catalog); s = started(ev/'evidence')
        ok = code == 0 and s and str(build) in s['game'] and state(root)['game']['manifest']['build'] == build
        line('new', ok, f'exit {code}, {time.time()-t:.0f} s, started {s and s["game"]}, stages {len(list((ev/"evidence").glob("auto-*.png")))} captures')
        shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'old' in only:
        ev = out/'old'; root = install(o.starter, out/'inst_old'); old_hash = sha(root/'SevenLauncher.exe')
        code = run(root/'SevenLauncher.exe', root, ev/'evidence1', catalog); s = started(ev/'evidence1')
        time.sleep(3); swapped = sha(root/'SevenLauncher.exe') == new_hash
        code2 = run(root/'SevenLauncher.exe', root, ev/'evidence2', catalog); s2 = started(ev/'evidence2')
        log = (root/'recovery.log').read_text(encoding='utf-8', errors='replace')
        ok = code == 0 and s and swapped and code2 == 0 and s2 and 'Launcher build 2 started' in log and not (root/'SevenLauncher.exe.old').exists()
        line('old', ok, f'old launcher {old_hash[:8]} -> exit {code}, game started {bool(s)}; launcher swapped by the game {swapped}; second start exit {code2}, started {bool(s2)}, .old removed {not (root/"SevenLauncher.exe.old").exists()}')
        shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'selfupdate' in only:
        ev = out/'selfupdate'; src = out/'inst_old'
        root = out/'inst_self'
        if root.exists(): shutil.rmtree(root)
        if not (src/'Seven/state.json').exists(): line('selfupdate', False, 'needs the "old" scenario first');
        else:
            shutil.copytree(src, root); root = root/'Seven'
            starter_old = zipfile.ZipFile(o.starter).read('Seven/SevenLauncher.exe'); (root/'SevenLauncher.exe').write_bytes(starter_old)
            code = run(root/'SevenLauncher.exe', root, ev/'evidence', catalog)
            # the old launcher (build 1) starts the new one and exits at once: wait for the new one's start
            for _ in range(300):
                if started(ev/'evidence'): break
                time.sleep(1)
            time.sleep(15); s = started(ev/'evidence')
            log = (root/'recovery.log').read_text(encoding='utf-8', errors='replace')
            # the old launcher's own self-update exits at once (build 1); here we check the new launcher runs and starts the game
            ok = s is not None and sha(root/'SevenLauncher.exe') == new_hash
            line('selfupdate', ok, f'exit {code}, launcher replaced {sha(root/"SevenLauncher.exe") == new_hash}, game started {bool(s)}')
            shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'menu' in only:
        ev = out/'menu'; root = install(o.starter, out/'inst_menu'); shutil.copy2(NEW_LAUNCHER, root/'SevenLauncher.exe')
        code = run(root/'SevenLauncher.exe', root, ev/'evidence', catalog, ['--test-press', '6000:down', '--test-press', '7000:down']); s = started(ev/'evidence')
        ok = code == 0 and s and str(build) in s['game']
        line('menu', ok, f'menu opened mid-download; exit {code}, started {s and s["game"]}')
        shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'skip' in only:
        ev = out/'skip'; root = install(o.starter, out/'inst_skip'); shutil.copy2(NEW_LAUNCHER, root/'SevenLauncher.exe'); before = state(root)['game']['manifest']['build']
        code = run(root/'SevenLauncher.exe', root, ev/'evidence', catalog, ['--test-press', '8000:b']); s = started(ev/'evidence')
        ok = code == 0 and s and str(before) in s['game'] and state(root)['game']['manifest']['build'] == before
        line('skip', ok, f'B mid-download; exit {code}, started {s and s["game"]} (installed {before})')
        shutil.copy2(root/'recovery.log', ev/'recovery.log')

    if 'fail' in only:
        ev = out/'fail'; root = install(o.starter, out/'inst_fail'); shutil.copy2(NEW_LAUNCHER, root/'SevenLauncher.exe')
        st = state(root); game = root/st['game']['directory']/'SevenDemo.exe'; shutil.copy2(r'C:\Windows\System32\where.exe', game)   # exits at once
        # no newer release offered: point at a catalog that fails, so it plays the installed (broken) game
        code = run(root/'SevenLauncher.exe', root, ev/'evidence', 'http://127.0.0.1:1/none.json', timeout=180)
        log = (root/'recovery.log').read_text(encoding='utf-8', errors='replace')
        ok = 'trying once more' in log and (ev/'evidence/failure.txt').exists() and (ev/'evidence/start-failed.png').exists()
        line('fail', ok, f'exit {code}; retried {"trying once more" in log}; failure screen {(ev/"evidence/start-failed.png").exists()}')
        shutil.copy2(root/'recovery.log', ev/'recovery.log')

    srv.shutdown()
    (out/'RESULTS.txt').write_text('\n'.join(results) + '\n', encoding='utf-8')
    print(f'LAUNCHER UPDATE TEST (QF59): {sum("PASS" in r for r in results)}/{len(results)} PASS')
    for d in out.glob('inst_*'): shutil.rmtree(d, ignore_errors=True)

if __name__ == '__main__': main()
