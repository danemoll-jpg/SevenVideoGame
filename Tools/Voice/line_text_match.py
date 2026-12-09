"""LINE TEXT MATCH (QF57 / QF63): transcribe voiced lines locally and compare them with their subtitles.
Usage: python Tools/Voice/line_text_match.py [--out <txt>] <id> [<id> ...]
Finds each id's subtitle in Unity/Assets/Audio/Voice/voice_lines.json or Unity/Assets/Resources/*/*_dialogue.json, its audio
(<id>.mp3 anywhere under Unity/Assets/Audio/Voice or Unity/Assets/Resources, the _v1 / _r* archive folders skipped), decodes it
with ffmpeg to 16 kHz mono floats (faster_whisper's own decoder fails with this av version) and transcribes it with
faster-whisper small.en. Similarity = word-level SequenceMatcher ratio after dropping punctuation; < 0.85 = CHECK.
Exit code 1 if any line is MISSING (no text or no audio)."""
import difflib, glob, json, os, re, subprocess, sys
import numpy as np

repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
A = os.path.join(repo, "Unity", "Assets")

def texts():
    t = {}
    for l in json.load(open(os.path.join(A, "Audio/Voice/voice_lines.json"), encoding="utf-8"))["lines"]: t[l["id"]] = l["text"]
    for f in glob.glob(os.path.join(A, "Resources/*/*_dialogue.json")) + [os.path.join(A, "Resources/GrandCircuit/gc_lines.json")]:   # QF64: the Grand Circuit's lines too
        d = json.load(open(f, encoding="utf-8")); lines = d["lines"] if isinstance(d, dict) else d
        for l in lines:
            if "id" in l and "text" in l: t[l["id"]] = l["text"]
    return t

def audio(i):
    for root in (os.path.join(A, "Audio/Voice"), os.path.join(A, "Resources")):
        for p in glob.glob(os.path.join(root, "**", i + ".mp3"), recursive=True):
            rel = os.path.relpath(p, root).replace("\\", "/")
            if rel.startswith(("_v1/", "_r")): continue
            return p
    return None

def norm(s):
    s = s.replace("’", "'").replace("—", " ").replace("…", " ").lower()
    s = s.replace("all right", "alright")
    return re.sub(r"[^a-z0-9' ]+", " ", s).split()

def main():
    args = sys.argv[1:]; out = None
    if "--out" in args: k = args.index("--out"); out = args[k + 1]; del args[k:k + 2]
    from faster_whisper import WhisperModel
    m = WhisperModel("small.en", device="cpu", compute_type="int8")
    T = texts(); rows = ["LINE TEXT MATCH: id | subtitle | transcript (faster-whisper small.en) | similarity"]; bad = 0
    for i in args:
        sub = T.get(i); p = audio(i)
        if sub is None or p is None: rows.append(f"{i} | {sub} | {'(no audio)' if p is None else ''} | - | MISSING"); bad = 1; continue
        raw = subprocess.run(["ffmpeg", "-v", "quiet", "-i", p, "-f", "f32le", "-ac", "1", "-ar", "16000", "-"], capture_output=True).stdout
        seg, _ = m.transcribe(np.frombuffer(raw, np.float32), language="en", beam_size=5)
        tr = " ".join(s.text.strip() for s in seg)
        r = difflib.SequenceMatcher(None, norm(sub), norm(tr)).ratio()
        rows.append(f"{i} | {sub} | {tr} | {r:.2f} | {'OK' if r >= 0.85 else 'CHECK'}")
        print(rows[-1], flush=True)
    if out:
        os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
        open(out, "w", encoding="utf-8").write("\n".join(rows) + "\n")
    sys.exit(bad)

if __name__ == "__main__": main()
