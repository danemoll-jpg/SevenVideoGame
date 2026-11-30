"""Fast compile check without opening Unity (QF46): runs Unity's own Roslyn compiler over the game + editor scripts, with the
references of the last Unity build (Library/Bee/*.rsp). Output goes to a temp folder; nothing in the project is touched.
Usage: python Tools/compile-check.py"""
import glob, os, re, subprocess, sys, tempfile
repo = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
unity = os.path.join(repo, "Unity"); data = r"C:\Program Files\Unity\Hub\Editor\6000.6.1f1\Editor\Data"
dag = [d for d in glob.glob(os.path.join(unity, "Library/Bee/artifacts/*E.dag")) if os.path.exists(os.path.join(d, "Assembly-CSharp-Editor.rsp"))][0]
tmp = tempfile.mkdtemp(prefix="seven_cc_"); bad = 0
for name, folder in (("Assembly-CSharp", "Runtime"), ("Assembly-CSharp-Editor", "Editor")):
    keep = []
    for line in open(os.path.join(dag, name + ".rsp"), encoding="utf-8-sig"):
        s = line.strip()
        if re.match(r'^"?Assets/Scripts/.*\.cs"?$', s) or s.startswith(("-out", "/out", "-refout", "/refout", "-analyzerconfig", "/analyzerconfig")): continue
        if name.endswith("Editor") and re.search(r'Assembly-CSharp\.ref\.dll', s): s = '-r:"%s"' % os.path.join(tmp, "Assembly-CSharp.dll")
        keep.append(s)
    src = [p for p in glob.glob(os.path.join(unity, "Assets/Scripts/**/*.cs"), recursive=True)
           if (os.sep + "Editor" + os.sep in p) == name.endswith("Editor")]
    rsp = os.path.join(tmp, name + ".rsp")
    open(rsp, "w", encoding="utf-8").write("\n".join(keep + ['-out:"%s"' % os.path.join(tmp, name + ".dll")] + ['"%s"' % p for p in src]))
    r = subprocess.run([os.path.join(data, "DotNetSdk", "dotnet.exe"), os.path.join(data, "DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll"), "@" + rsp],
                       cwd=unity, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode: print((r.stdout + r.stderr)[:1500])
    errs = sorted({l for l in (r.stdout + r.stderr).splitlines() if ": error " in l or l.startswith("error ")})
    print("%s: %d files, %s" % (name, len(src), "OK" if not errs and r.returncode == 0 else "%d error(s)" % max(1, len(errs))))
    for e in errs[:40]: print("  " + e)
    if errs or r.returncode: bad = 1; break
sys.exit(bad)
