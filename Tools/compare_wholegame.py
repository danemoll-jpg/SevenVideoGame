"""QF48: compares the pictures of two sets of whole-game runs. Lists every shot that FAILS the image gate in the new runs and never failed in
the old ones (a whole-game run has ~210 known failures, mostly side angles of fights, so new ones are easy to miss: the QF48 ones were).
LOOK at each listed picture: it can be a new fault, a timing difference, or a shot sitting on its limit.

Usage (repo root):  python Tools/compare_wholegame.py Builds/WholeGame/<old> Builds/WholeGame/<new>
"""
import glob, os, re, sys
PAT = re.compile(r"IMAGE GATE \d+_(\S+)\.png: (PASS|FAIL) - (.*)")


def load(d):
    out = {}
    for run in sorted(glob.glob(os.path.join(d, "*", "capture_log.txt"))):
        for l in open(run, encoding="utf-8", errors="replace"):
            m = PAT.search(l)
            if m: out.setdefault(m[1], []).append((os.path.basename(os.path.dirname(run))[:1], m[2], m[3][:150]))
    return out


def main():
    old, new = load(sys.argv[1]), load(sys.argv[2])
    rows = []
    for n, r in new.items():
        bad = [x for x in r if x[1] == "FAIL"]
        if not bad: continue
        o = old.get(n)
        if o and any(x[1] == "FAIL" for x in o): continue
        runs = {x[0] for x in bad}; rows.append((-len(runs), n, "no such shot before" if not o else "passed before", bad[0][2]))
    for k, n, was, what in sorted(rows): print(f"{-k} run(s)  {n}  [{was}]  {what}")
    print(f"{len(rows)} shots fail now and never failed before - look at each")


if __name__ == "__main__":
    main()
