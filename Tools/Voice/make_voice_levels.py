"""QF48 (9): how loud every voiced line is, and the gain each one plays with, so every speaker lands within +-2 LU of one target.

Usage (repo root):  python Tools/Voice/make_voice_levels.py      (run it after voicing lines; needs ffmpeg)
Writes Unity/Assets/Resources/Voice/voice_levels.json (read by VoiceLevel.cs) and prints the table. The takes themselves are
never touched: the gain (and the whales' clearer middle range) is applied while a line plays.

Each line's integrated loudness (LUFS, EBU R128) is measured as it is heard: the whales through their EQ, the telepathic voices
with their source's level. A speaker's lines move together so their median is on the target (7 stays where she is, the reference);
then any line still more than 2 LU off is brought to that limit, so a whisper stays softer than a shout.
"""
import collections, glob, json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

TARGET, LIMIT = -16.0, 1.9
WHALE = "lowshelf=f=160:g=-3,equalizer=f=900:t=q:w=0.7:g=9,equalizer=f=2500:t=q:w=0.8:g=4"      # = VoiceLevel.cs's whale EQ
TELEPATHIC = {"cat", "nela", "juniper", "duchess", "steward"}                                     # the _cat source: volume 0.9 + its filters
TELE_DB = -1.3
A = os.path.join("Unity", "Assets")


def lufs(path, af=None):
    f = (af + "," if af else "") + "ebur128"
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", f, "-f", "null", "-"], capture_output=True, text=True).stderr
    i = r.rfind("I:")
    try: return float(r[i + 2:r.find("LUFS", i)])
    except ValueError: return None


def main():
    who = {}
    for js in glob.glob(os.path.join(A, "Resources", "*", "*_dialogue.json")):
        for l in json.load(open(js, encoding="utf-8"))["lines"]: who[l["id"]] = l["speaker"]
    vl = json.load(open(os.path.join(A, "Audio", "Voice", "voice_lines.json"), encoding="utf-8"))
    for l in (vl["lines"] if isinstance(vl, dict) else vl):
        sp = str(l.get("speaker") or l.get("Speaker") or "").lower(); who[l.get("id") or l.get("Id")] = "seven" if sp in ("7", "seven") else sp
    for n in range(1, 5): who[f"VEN_ENC_T{n}"] = "wormmaster"      # (his barks in the fight are in the code, not in a line list)
    for w in ("AST", "BIA", "FIN"):
        for n in "AB": who[f"CLB_{w}_{n}"] = "cat"                         # (the climbs' lines: ClimbSection.cs)
    files = {}
    for p in glob.glob(os.path.join(A, "Resources", "*Voice", "*.mp3")) + glob.glob(os.path.join(A, "Audio", "Voice", "**", "*.mp3"), recursive=True):
        if "_v1" in p or "GcVoice" in p: continue
        k = os.path.splitext(os.path.basename(p))[0]
        if k in who: files[k] = p
    def one(k):
        sp = who[k]; return k, sp, lufs(files[k], WHALE if sp == "keeper" else None)
    with ThreadPoolExecutor(4) as ex: rows = [r for r in ex.map(one, sorted(files)) if r[2] is not None and r[2] > -60]
    by = collections.defaultdict(list)
    for k, sp, v in rows: by[sp].append(v + (TELE_DB if sp in TELEPATHIC else 0.0))
    shift = {sp: 0.0 if sp == "seven" else TARGET - sorted(v)[len(v) // 2] for sp, v in by.items()}
    out, after = [], collections.defaultdict(list)
    for k, sp, v in rows:
        heard = v + (TELE_DB if sp in TELEPATHIC else 0.0)
        want = max(TARGET - LIMIT, min(TARGET + LIMIT, heard + shift[sp])); gain = max(-6.0, min(12.0, want - heard))
        out.append({"id": k, "gain": round(gain, 1)}); after[sp].append(heard + gain)
    os.makedirs(os.path.join(A, "Resources", "Voice"), exist_ok=True)
    json.dump({"target": TARGET, "lines": out}, open(os.path.join(A, "Resources", "Voice", "voice_levels.json"), "w", encoding="utf-8"), indent=0)
    print(f"{len(out)} lines, target {TARGET} LUFS as heard")
    bad = 0
    for sp in sorted(by):
        b, a = sorted(by[sp]), sorted(after[sp]); off = sum(1 for x in a if abs(x - TARGET) > 2.0); bad += off
        print(f"  {sp:12} {len(a):3} lines: before median {b[len(b)//2]:.1f} ({b[0]:.1f} to {b[-1]:.1f}) -> after {a[len(a)//2]:.1f} ({a[0]:.1f} to {a[-1]:.1f}), over 2 LU off: {off}")
    print("SPEAKER LEVELS (QF48 9):", "PASS" if bad == 0 else f"{bad} lines over 2 LU from the target")


if __name__ == "__main__":
    main()
