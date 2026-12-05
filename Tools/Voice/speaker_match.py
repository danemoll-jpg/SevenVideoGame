"""QF55 (19): SPEAKER MATCH - does each voice line's audio sound like its scripted speaker, and is it captioned as them?

Usage (repo root): python Tools/Voice/speaker_match.py
For every line in the game's dialogue data (Chapter 1's voice_lines.json + every Resources/<Chapter>/<chapter>_dialogue.json +
the Grand Circuit's gc_lines.json) it reads the voice file, measures its median pitch (f0, ffmpeg + numpy autocorrelation) and
compares it with that speaker's own median over all their lines: a line far off its speaker's range (more than ~40 % away, or
closer to another speaker who shares the scene) is flagged - a wrong / mixed take. It also checks the caption: the label shown
must be the speaker's (7 -> "7", cat -> "Cat"/"Panther", ...). Who is framed / animating is checked in the game (DialogueFraming).
Writes Docs/Previews/qf55/speaker_match.txt.
"""
import glob, json, os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np

ROOT = os.getcwd()
U = os.path.join(ROOT, "Unity", "Assets")


def lines():
    out = []
    v = json.load(open(os.path.join(U, "Audio", "Voice", "voice_lines.json"), encoding="utf-8"))["lines"]
    for l in v:
        f = os.path.join(U, "Audio", "Voice", l["dir"], l["id"] + ".mp3")
        out.append(("Chapter 1", l["id"], l["speaker"], l.get("label") or l["speaker"], l["text"], f))
    for dj in glob.glob(os.path.join(U, "Resources", "*", "*_dialogue.json")):
        ch = os.path.basename(os.path.dirname(dj)); d = json.load(open(dj, encoding="utf-8"))
        for l in d["lines"]:
            f = os.path.join(U, "Resources", ch + "Voice", l["id"] + ".mp3")
            out.append((ch, l["id"], l["speaker"], l.get("label") or l["speaker"], l["text"], f))
    g = json.load(open(os.path.join(U, "Resources", "GrandCircuit", "gc_lines.json"), encoding="utf-8"))
    for l in g["lines"]:
        out.append(("Grand Circuit", l["id"], l["speaker"], l["speaker"], l["text"], os.path.join(U, "Resources", "GcVoice", l["id"] + ".mp3")))
    return out


def mel_fb(sr=16000, n_fft=512, n=26):
    hz = lambda m: 700 * (10 ** (m / 2595) - 1); mel = lambda f: 2595 * np.log10(1 + f / 700)
    pts = hz(np.linspace(mel(80), mel(7600), n + 2)); bins = np.floor((n_fft + 1) * pts / sr).astype(int)
    fb = np.zeros((n, n_fft // 2 + 1))
    for i in range(1, n + 1):
        a, b, c = bins[i - 1], bins[i], bins[i + 1]
        fb[i - 1, a:b] = (np.arange(a, b) - a) / max(1, b - a); fb[i - 1, b:c] = (c - np.arange(b, c)) / max(1, c - b)
    return fb
FB = mel_fb()
DCT = np.cos(np.pi / 26 * (np.arange(26)[None, :] + 0.5) * np.arange(1, 14)[:, None])


def mfcc(x):
    n = 512; fr = np.array([x[i:i + n] * np.hamming(n) for i in range(0, len(x) - n, 256)])
    if len(fr) == 0: return None
    e = (fr ** 2).mean(1); fr = fr[e > 2e5]
    if len(fr) < 5: return None
    sp = np.abs(np.fft.rfft(fr, n)) ** 2
    m = np.log(sp @ FB.T + 1e-6) @ DCT.T
    return m.mean(0)


def f0(path):
    if not os.path.exists(path): return None
    raw = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-i", path, "-f", "s16le", "-ac", "1", "-ar", "16000", "-"],
                         capture_output=True, creationflags=0x4000 if os.name == "nt" else 0).stdout
    x = np.frombuffer(raw, dtype=np.int16).astype(np.float32)
    n, vals = 640, []
    for i in range(0, len(x) - n, n // 2):
        fr = x[i:i + n] - x[i:i + n].mean()
        if (fr * fr).mean() < 2e5: continue
        ac = np.correlate(fr, fr, "full")[n - 1:]
        lo, hi = 16000 // 420, 16000 // 60
        L = lo + int(np.argmax(ac[lo:hi]))
        if ac[L] > 0.35 * ac[0]: vals.append(16000.0 / L)
    return (float(np.median(vals)) if len(vals) >= 3 else None, mfcc(x))


LABELS = {"seven": {"7", "seven"}, "cat": {"cat", "panther", "the cat"}}   # Chapter 1's data labels 7 "seven" (ChapterUI shows "7")


def main():
    ls = lines()
    with ThreadPoolExecutor(6) as ex: res = list(ex.map(lambda l: f0(l[5]), ls))
    hz = [r[0] if r else None for r in res]; mf = [r[1] if r else None for r in res]
    cents = {}
    for l, m in zip(ls, mf):
        if m is not None: cents.setdefault(l[2], []).append(m)
    cents = {k: np.mean(v, 0) for k, v in cents.items() if len(v) >= 3}
    by = {}
    for l, h in zip(ls, hz):
        if h: by.setdefault(l[2], []).append(h)
    med = {k: float(np.median(v)) for k, v in by.items() if len(v) >= 3}
    flagged, caption, missing = [], [], 0
    for l, h in zip(ls, hz):
        ch, i, sp, lab, text, f = l
        if not os.path.exists(f): missing += 1
        if sp in LABELS and lab.lower() not in LABELS[sp]: caption.append(f"{i} ({ch}): speaker {sp}, caption '{lab}'")
        if h is None or sp not in med: continue
        m = med[sp]; ratio = h / m
        # the nearest other speaker of the same chapter
        others = {s: med[s] for s in med if s != sp and any(x[0] == ch and x[2] == s for x in ls)}
        near = min(others.items(), key=lambda kv: abs(np.log(h / kv[1])), default=(None, None))
        closer = near[0] is not None and abs(np.log(h / near[1])) < 0.5 * abs(np.log(ratio)) and abs(np.log(ratio)) > 0.25
        m_ = mf[ls.index(l)]
        tim = None
        if m_ is not None and sp in cents:
            same = [k for k in cents if any(x[0] == ch and x[2] == k for x in ls)]
            dist = {k: float(np.linalg.norm(m_ - cents[k])) for k in same}
            tim = min(dist, key=dist.get) if dist else None
        if (ratio > 1.45 or ratio < 0.69 or closer) and tim is not None and tim != sp:
            flagged.append(f"{i} ({ch}) | scripted {sp} (their median {m:.0f} Hz) | this take {h:.0f} Hz{f' - closer to {near[0]} ({near[1]:.0f} Hz)' if closer else ''}; its timbre is nearest {tim} | '{text}'")
    head = f"SPEAKER MATCH (QF55 19): {len(ls)} lines, voiced {len(ls) - missing}, pitch measured {sum(1 for h in hz if h)}; takes far from their speaker's voice: {len(flagged)}; captions not the speaker's name: {len(caption)}"
    os.makedirs(os.path.join(ROOT, "Docs", "Previews", "qf55"), exist_ok=True)
    with open(os.path.join(ROOT, "Docs", "Previews", "qf55", "speaker_match.txt"), "w", encoding="utf-8") as fo:
        fo.write(head + "\n\nspeaker medians: " + ", ".join(f"{k} {v:.0f} Hz ({len(by[k])})" for k, v in sorted(med.items())) + "\n\nflagged takes (listen to these):\n")
        fo.write("\n".join(flagged) + "\n\ncaptions:\n" + "\n".join(caption) + "\n")
    print(head)


if __name__ == "__main__":
    main()
