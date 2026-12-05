"""QF55 (16 / 30): design a new ElevenLabs voice from a description, pick the preview by its measured pitch, save it in the library.

Usage (repo root): python Tools/Voice/design_voice.py <name> <pick: high|low> "<description>" "<preview text>" [--force]
  pick high = the highest-pitched of the previews (the elder Scree: well above Tunneler), low = the lowest (the booming Keeper).
Key: ELEVENLABS_API_KEY environment variable only (never printed or written anywhere).
Writes the previews + their measured median pitch to Docs/Previews/qf55/voices/<name>_preview_<n>.mp3 and prints the choice.
A voice of that name already in the library is kept (pass --force to design again: the old one stays; the new one is saved
under the same name with a suffix and reported).
"""
import base64, json, os, subprocess, sys, urllib.request, struct

ROOT = os.getcwd()
KEY = os.environ.get("ELEVENLABS_API_KEY", "").strip()
if not KEY: sys.exit("ELEVENLABS_API_KEY is not set - stopping.")
API = "https://api.elevenlabs.io/v1"


def req(path, body=None):
    data = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(API + path, data=data, method="POST" if body is not None else "GET",
                               headers={"xi-api-key": KEY, "Content-Type": "application/json", "Accept": "application/json"})
    with urllib.request.urlopen(r, timeout=240) as resp:
        return json.loads(resp.read())


def pitch(mp3):
    """Median f0 (Hz) of the voiced frames: ffmpeg -> 16 kHz mono PCM, autocorrelation per 40 ms frame."""
    raw = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-i", mp3, "-f", "s16le", "-ac", "1", "-ar", "16000", "-"],
                         capture_output=True).stdout
    x = struct.unpack("<%dh" % (len(raw) // 2), raw[:len(raw) // 2 * 2])
    sr, n = 16000, 640; out = []
    for i in range(0, len(x) - n, n):
        f = x[i:i + n]; e = sum(v * v for v in f) / n
        if e < 4e5: continue
        best, lag = 0.0, 0
        for L in range(sr // 400, sr // 60):
            c = sum(f[j] * f[j + L] for j in range(0, n - L, 2))
            if c > best: best, lag = c, L
        if lag: out.append(sr / lag)
    out.sort()
    return out[len(out) // 2] if out else 0.0


def main():
    name, pick, desc, text = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
    have = {v["name"].strip(): v["voice_id"] for v in req("/voices")["voices"]}
    if name in have and "--force" not in sys.argv:
        print(f"{name}: already in the library - kept"); return
    while len(text) < 110: text += " " + text
    r = req("/text-to-voice/design", {"voice_description": desc, "text": text[:900], "model_id": "eleven_multilingual_ttv_v2"})
    outdir = os.path.join(ROOT, "Docs", "Previews", "qf55", "voices"); os.makedirs(outdir, exist_ok=True)
    scored = []
    for i, p in enumerate(r["previews"]):
        f = os.path.join(outdir, f"{name}_preview_{i + 1}.mp3")
        open(f, "wb").write(base64.b64decode(p["audio_base_64"]))
        hz = pitch(f); scored.append((hz, i, p)); print(f"preview {i + 1}: median pitch {hz:.0f} Hz")
    scored.sort(key=lambda s: s[0], reverse=(pick == "high"))
    hz, i, p = scored[0]
    save = name if name not in have else name + "_qf55"
    v = req("/text-to-voice", {"voice_name": save, "voice_description": desc + " (7: The Observer, QF55)", "generated_voice_id": p["generated_voice_id"]})
    print(f"{save}: DESIGNED - preview {i + 1} kept ({hz:.0f} Hz, the {'highest' if pick == 'high' else 'lowest'}), saved in the library")


if __name__ == "__main__":
    main()
