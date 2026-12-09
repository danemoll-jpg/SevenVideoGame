"""Round 20 (Grand Circuit): voice the racers' short taunts / cheers with ElevenLabs, in their existing saved voices
("seven", "Duchess", "Tunneler" - the story's voices). Round 22: Nela (her story voice: a saved "biavianguide" / "nela",
else the premade Bella the mothership chapter uses), Viper ("Viper"). QF37: a Scree ("screeworker"), Ratwing ("Ratwing").

Usage (repo root): python Tools/Voice/generate_gc_voices.py [--force] [--only <id> ...] [--list]
Key: ELEVENLABS_API_KEY environment variable only (never printed or written anywhere).
Reads Unity/Assets/Resources/GrandCircuit/gc_lines.json, writes Unity/Assets/Resources/GcVoice/<id>.mp3
(a missing file = the subtitle only).
"""
import json, os, sys, urllib.request

ROOT = os.getcwd()
KEY = os.environ.get("ELEVENLABS_API_KEY", "").strip()
if not KEY: sys.exit("ELEVENLABS_API_KEY is not set - stopping.")
API = "https://api.elevenlabs.io/v1"
OUT = os.environ.get("GC_VOICE_OUT") or os.path.join(ROOT, "Unity", "Assets", "Resources", "GcVoice")
V2 = {"duchess": {"stability": 0.6, "similarity_boost": 0.8, "style": 0.25, "use_speaker_boost": True, "speed": 0.9},
      "tunneler": {"stability": 0.55, "similarity_boost": 0.8, "style": 0.3, "use_speaker_boost": True},
      # Round 22: the story chapters' own settings for these voices (generate_biaveh / mars / asteroid / cattalus_voices.py)
      "nela": {"stability": 0.7, "similarity_boost": 0.8, "style": 0.1, "use_speaker_boost": True, "speed": 0.9},
      "viper": {"stability": 0.6, "similarity_boost": 0.85, "style": 0.35, "use_speaker_boost": True, "speed": 0.92},
      # QF37: a Scree (Dan's saved "screeworker": calm, never gloating) and Ratwing (his saved "Ratwing": sly) replace the
      # Machinist and Juniper
      "scree": {"stability": 0.45, "similarity_boost": 0.75, "style": 0.3, "use_speaker_boost": True, "speed": 0.9},
      "ratwing": {"stability": 0.45, "similarity_boost": 0.85, "style": 0.35, "use_speaker_boost": True, "speed": 1.0},
      # QF64: the new racers, each with the story chapter's own settings for that voice (generate_cattalus / venus / mars /
      # europa / asteroid_voices.py); the young Cetacean = the designed "CetaceanYoung" (the Keeper's settings, a little quicker)
      "panther": {"stability": 0.62, "similarity_boost": 0.8, "style": 0.2, "use_speaker_boost": True, "speed": 0.92},
      "wormmaster": {"stability": 0.6, "similarity_boost": 0.8, "style": 0.3, "use_speaker_boost": True, "speed": 0.9},
      "worker": {"stability": 0.5, "similarity_boost": 0.8, "style": 0.3, "use_speaker_boost": True},
      "caretaker": {"stability": 0.7, "similarity_boost": 0.8, "style": 0.2, "use_speaker_boost": True, "speed": 0.88},
      "elarim": {"stability": 0.55, "similarity_boost": 0.8, "style": 0.25, "use_speaker_boost": True},
      "cetacean": {"stability": 0.5, "similarity_boost": 0.85, "style": 0.35, "use_speaker_boost": True, "speed": 0.92},
      "machinist": {"stability": 0.8, "similarity_boost": 0.85, "style": 0.05, "use_speaker_boost": True, "speed": 0.86}}
# QF60 (2): the announcer = the story race's Announcer ("TeedOff Barker"), Eleven v3 with his direction as a tag
# Round 22: a role's saved names (first found wins), then a premade by name
FALLBACK = {"nela": (["biavianguide", "nela"], ["bella"])}
V3 = {"stability": 0.5, "similarity_boost": 0.8, "use_speaker_boost": True}


def req(path, body=None, accept="application/json"):
    data = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(API + path, data=data, method="POST" if body is not None else "GET",
                               headers={"xi-api-key": KEY, "Content-Type": "application/json", "Accept": accept})
    with urllib.request.urlopen(r, timeout=180) as resp:
        return resp.read()


def join_mp3(parts, beat=0.22, together=False):
    """The halves of a two-voice line as one mp3 (ffmpeg: decode, a short silence between, encode)."""
    import subprocess, tempfile
    with tempfile.TemporaryDirectory() as td:
        ins = []
        for i, a in enumerate(parts):
            f = os.path.join(td, f"p{i}.mp3"); open(f, "wb").write(a); ins.append(f)
        args = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y"]
        for f in ins: args += ["-i", f]
        n = len(ins); chain = "".join(f"[{i}:a]aresample=44100,aformat=channel_layouts=mono{',apad=pad_dur=' + str(beat) if i < n - 1 else ''}[a{i}];" for i in range(n))
        if together:   # said at once (the Bridge Crew's "We did it!"): mixed, the second voice a beat late
            chain = "".join(f"[{i}:a]aresample=44100,aformat=channel_layouts=mono,adelay={i * 60}[a{i}];" for i in range(n)) + "".join(f"[a{i}]" for i in range(n)) + f"amix=inputs={n}:normalize=0,volume=0.8[o]"
        else: chain += "".join(f"[a{i}]" for i in range(n)) + f"concat=n={n}:v=0:a=1[o]"
        out = os.path.join(td, "out.mp3")
        subprocess.run(args + ["-filter_complex", chain, "-map", "[o]", "-b:a", "128k", out], check=True)
        return open(out, "rb").read()


def main():
    force = "--force" in sys.argv
    only = [a for a in sys.argv[sys.argv.index("--only") + 1:] if not a.startswith("--")] if "--only" in sys.argv else None
    d = json.load(open(os.environ.get("GC_LINES") or os.path.join(ROOT, "Unity/Assets/Resources/GrandCircuit/gc_lines.json"), encoding="utf-8"))
    allv = json.loads(req("/voices"))["voices"]
    saved = {v["name"].strip().lower(): v for v in allv if v.get("category") != "premade"}
    premade = {v["name"].split(" ")[0].strip().lower(): v for v in allv if v.get("category") == "premade"}
    for role, (names, pre) in FALLBACK.items():
        hit = next((saved[n] for n in names if n in saved), None) or next((premade[n] for n in pre if n in premade), None)
        if hit: saved[role] = hit; print(f"{role}: {hit['name']} ({hit.get('category')})")
    for name in sorted({l["voice"].lower() for l in d["lines"]}):
        print(f'{name}: {"saved voice" if name in saved else "MISSING"}')
    if "--list" in sys.argv: return
    os.makedirs(OUT, exist_ok=True)
    made, kept, failed = 0, 0, []
    for l in d["lines"]:
        if only and l["id"] not in only: continue
        v = saved.get(l["voice"].lower())
        if not v: failed.append(l["id"] + " (no voice)"); continue
        path = os.path.join(OUT, l["id"] + ".mp3")
        if os.path.exists(path) and not force: kept += 1; continue
        text = l["text"]
        if l["speaker"] == "seven" or l["direction"]:
            model, st = "eleven_v3", V3
            if l["direction"]: text = f'[{l["direction"]}] ' + text
        else:
            model, st = "eleven_multilingual_v2", V2[l["speaker"]] if l["speaker"] in V2 else None
        try:
            if l.get("parts"):
                # QF64: a line in two voices (the Bridge Crew) - each half in its own voice, joined with a short beat between
                halves = []
                for pt in l["parts"]:
                    pv = saved.get(pt["voice"].lower())
                    if not pv: raise RuntimeError("no voice " + pt["voice"])
                    halves.append(req(f"/text-to-speech/{pv['voice_id']}?output_format=mp3_44100_128", {"text": pt["text"], "model_id": "eleven_multilingual_v2", "voice_settings": V2[pt["speaker"]]}, "audio/mpeg"))
                audio = join_mp3(halves, together=bool(l.get("together")))
            else:
                audio = req(f"/text-to-speech/{v['voice_id']}?output_format=mp3_44100_128", {"text": text, "model_id": model, "voice_settings": st}, "audio/mpeg")
        except Exception as e:
            failed.append(f'{l["id"]}: {type(e).__name__} {getattr(e, "code", "")} {e if isinstance(e, RuntimeError) else ""}'); continue
        open(path, "wb").write(audio); made += 1
        print(f'{l["id"]}  {model}  {len(audio)//1024} KB  {text}')
    print(f"done: {made} made, {kept} kept; failed: {len(failed)} {failed}")


if __name__ == "__main__":
    main()
