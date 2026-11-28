"""Trailer T1: the announcer voice, his lines and the trailer's sound effects (ElevenLabs).

Usage (repo root): python Tools/Video/make_trailer_audio.py [--force] [--only vo|sfx]
Key: ELEVENLABS_API_KEY environment variable only (never printed or written anywhere).
- Voice: "Trailer_Announcer", designed once with Voice Design (saved in the ElevenLabs library; never designed again while it exists)
  from Dan's description: a deep, gravelly, booming epic movie-trailer announcer, slow and dramatic, huge presence, every phrase
  weighted, classic 'in a world...' delivery.
- Lines -> Art/Promo/trailer_audio/vo_<id>.mp3, effects -> Art/Promo/trailer_audio/sfx_<id>.mp3 (+ trailer_audio.txt: what was made).
Tools/Video/make_trailer.py cuts the trailer from these + the in-game clips + the music.
"""
import json, os, sys, time, urllib.request, urllib.error

ROOT = os.getcwd()
KEY = os.environ.get("ELEVENLABS_API_KEY", "").strip()
if not KEY: sys.exit("ELEVENLABS_API_KEY is not set - stopping.")
API = "https://api.elevenlabs.io/v1"
OUT = os.path.join(ROOT, "Art", "Promo", "trailer_audio")
VOICE = "Trailer_Announcer"
DESC = ("A deep, gravelly, booming epic movie-trailer announcer, slow and dramatic, huge presence, every phrase weighted, "
        "classic 'in a world...' delivery.")
TAG = "[deep, slow, dramatic movie-trailer voice]"
LINES = [
    ("01a", "From Dan Moll Studios..."),
    ("01b", "the studio that brought you... Woodstock Rush..."),
    ("01c", "Chastain Rush..."),
    ("01d", "Hostile Horizon..."),
    ("01e", "and Tee'd Off..."),
    ("02", "comes a classic space adventure... based on the art of the legendary Kyle G Anderson."),
    ("03", "On a hollow Moon... a prisoner who doesn't remember who she is."),
    ("05", "Seven worlds."),
    ("06", "Seven ancient runes."),
    ("07", "And a memory... older than all of them."),
    ("10", "Every age... had a witness."),
    ("11", "Seven. The Observer."),
]
SFX = [
    ("drone", "a low ominous cinematic drone, dark sub bass rumble with a faint airy shimmer, slowly building", 20.0),
    ("boom1", "a huge cinematic trailer boom impact, deep sub hit with a long reverb tail", 4.0),
    ("boom2", "an epic movie trailer braam, massive brass and sub impact, dark and heavy", 4.5),
    ("riser", "a cinematic tension riser, rising whoosh and strings swelling up to a peak, ending abruptly", 6.0),
    ("whoosh1", "a fast deep cinematic whoosh transition", 1.4),
    ("whoosh2", "a sharp airy swoosh for a fast cut", 1.0),
    ("hit", "a short punchy metallic trailer hit with a sub thump", 1.6),
    ("title", "a final epic trailer title impact, enormous low boom with shimmering tail fading out", 6.0),
    ("pulse", "a single deep heartbeat-like sub pulse, cinematic", 1.5),
]


def req(path, body=None, accept="application/json", method=None):
    data = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(API + path, data=data, method=method or ("POST" if body is not None else "GET"),
                               headers={"xi-api-key": KEY, "Content-Type": "application/json", "Accept": accept})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(r, timeout=300) as resp:
                return resp.read()
        except urllib.error.HTTPError as e:
            msg = e.read()[:400]
            if e.code in (429, 500, 502, 503) and attempt < 3:
                time.sleep(4 * (attempt + 1)); continue
            raise RuntimeError(f"HTTP {e.code} on {path}: {msg!r}")


def main():
    force = "--force" in sys.argv
    only = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else ""
    os.makedirs(OUT, exist_ok=True)
    rep = []
    def log(s): print(s); rep.append(s)
    if only in ("", "vo"):
        have = {v["name"].strip(): v["voice_id"] for v in json.loads(req("/voices"))["voices"]}
        if VOICE in have:
            vid = have[VOICE]; log(f"{VOICE}: already in the library (not designed again)")
        else:
            sample = " ".join(t for _, t in LINES)
            r = json.loads(req("/text-to-voice/design", {"voice_description": DESC, "text": sample[:900], "model_id": "eleven_multilingual_ttv_v2"}))
            prev = r["previews"][0]
            v = json.loads(req("/text-to-voice", {"voice_name": VOICE, "voice_description": DESC + " (7: The Observer - the trailer, T1)", "generated_voice_id": prev["generated_voice_id"]}))
            vid = v["voice_id"]; log(f"{VOICE}: DESIGNED from \"{DESC}\" -> saved in the library ({len(r['previews'])} previews, the first kept)")
        for i, text in LINES:
            f = os.path.join(OUT, f"vo_{i}.mp3")
            if os.path.exists(f) and not force: log(f"vo_{i}: kept"); continue
            a = req(f"/text-to-speech/{vid}?output_format=mp3_44100_192", {"text": f"{TAG} {text}", "model_id": "eleven_v3",
                    "voice_settings": {"stability": 0.5, "similarity_boost": 0.85, "use_speaker_boost": True}}, "audio/mpeg")
            open(f, "wb").write(a); log(f"vo_{i}: {len(a) // 1024} KB  '{text}'")
    if only in ("", "sfx"):
        for i, prompt, sec in SFX:
            f = os.path.join(OUT, f"sfx_{i}.mp3")
            if os.path.exists(f) and not force: log(f"sfx_{i}: kept"); continue
            a = req("/sound-generation", {"text": prompt, "duration_seconds": sec, "prompt_influence": 0.55}, "audio/mpeg")
            open(f, "wb").write(a); log(f"sfx_{i}: {len(a) // 1024} KB  {sec:.1f} s  '{prompt}'")
    open(os.path.join(OUT, "trailer_audio.txt"), "a", encoding="utf-8").write("\n".join(rep) + "\n")


if __name__ == "__main__":
    main()
