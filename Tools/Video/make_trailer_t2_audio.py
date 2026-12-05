"""Trailer T2 ("In a world..."): the announcer's lines, Panther's three trailer-only lines and the trailer's sound effects (ElevenLabs).

Usage (repo root): python Tools/Video/make_trailer_t2_audio.py [--force] [--only vo|cat|sfx] [--ids a01,p2,...]
Key: ELEVENLABS_API_KEY environment variable only (never printed or written anywhere).
- Announcer: the saved "Trailer_Announcer" voice (designed for T1; never designed again), Eleven v3 with a performance tag per line.
- Panther: the saved "cat" voice (the game's own Panther), Eleven v3 with a performance tag; trailer-only lines, never in the game.
- Effects: ElevenLabs Sound Effects (bass drops / braams, risers, whooshes, the crystal chimes): made for this trailer, from no film.
Outputs -> Art/Promo/trailer_t2_audio/vo_<id>.mp3, cat_<id>.mp3, sfx_<id>.mp3 (+ trailer_t2_audio.txt: what was made).
Tools/Video/make_trailer_t2.py cuts the trailer from these + the in-game clips + the game's own voice files and music.
"""
import json, os, sys, time, urllib.request, urllib.error

ROOT = os.getcwd()
KEY = os.environ.get("ELEVENLABS_API_KEY", "").strip()
if not KEY: sys.exit("ELEVENLABS_API_KEY is not set - stopping.")
API = "https://api.elevenlabs.io/v1"
OUT = os.path.join(ROOT, "Art", "Promo", "trailer_t2_audio")
ANN = "Trailer_Announcer"
SERIOUS = "[deep, slow, deadly serious epic movie-trailer voice]"
VO = [
    ("a01", SERIOUS, "In a world..."),
    ("a02", SERIOUS, "where one woman... wakes in a prison... on the Moon..."),
    ("a03", SERIOUS, "with no memory... no ship... no way out..."),
    ("a04", "[deep, rising, heroic movie-trailer voice]", "one hero... will rise."),
    ("a05", SERIOUS, "with the help... of a cat."),
    ("a06", SERIOUS, "Seven worlds. Seven mysteries. One very small ship."),
    ("a07", SERIOUS, "And villains... who all went to the same school... of dramatic speeches."),
    ("a08", "[deep, punchy, dramatic movie-trailer voice]", "Explosions."),
    ("a09", "[deep, punchy, dramatic movie-trailer voice]", "Collapsing bridges."),
    ("a10", "[deep, punchy, dramatic movie-trailer voice]", "Daring climbs."),
    ("a11", "[deep, punchy, dramatic movie-trailer voice]", "Boss fights."),
    ("a12", SERIOUS, "And a deeply... suspicious... cat race."),
    ("a13", "[deep, building, huge epic movie-trailer voice]", "This season... one woman... one cat... will discover..."),
    ("a14", "[deep voice, a beat, thrown, flatly deflated]", "...that."),
    # T2b (Dan): the button's new end - thrown, then recovering
    ("a15", "[deep voice, thrown for a beat, then clearing his throat and recovering into the serious trailer voice]", "...that the cat... is a lot bigger than expected."),
]
CAT = [
    ("p1", "[dry, mildly offended, correcting]", "Excuse me. The cat."),
    ("p2", "[dry, unimpressed, aside]", "Do they rehearse these?"),
    ("p3", "[dry, wry, a little pleased with himself]", "Was that the trailer? I had notes."),
    # T2b (Dan): replace "I contain multitudes." (the game's VEN_B01_13) and p3
    ("p4", "[dry, pleased with himself]", "Surprise."),
    ("p5", "[dry, mildly put out, a little wounded pride]", "That's it? I didn't even get a close-up."),
]
SFX = [
    ("drone", "a low ominous cinematic drone, dark sub bass rumble, faint airy shimmer, very slowly building", 22.0),
    ("braam1", "an enormous movie trailer braam, massive distorted brass and sub bass drop, dark and heavy, long tail", 4.5),
    ("braam2", "a huge cinematic bass drop impact, deep sub boom with a brass blast, long reverb tail", 4.5),
    ("braam3", "an epic trailer brass braam hit with a deep sub drop, gritty and loud", 4.0),
    ("drop", "a deep sub bass drop, a falling low boom, cinematic trailer", 3.0),
    ("hit", "a short punchy cinematic trailer hit, metallic slam with a sub thump", 1.6),
    ("riser", "a cinematic tension riser, strings and noise swelling up to a sharp peak, ending abruptly", 7.0),
    ("riser_short", "a short fast cinematic riser swelling into a cut, ends abruptly", 2.5),
    ("whoosh", "a fast deep cinematic whoosh transition", 1.2),
    ("perc", "an epic trailer percussion loop, big taiko and low drums driving, building tension, cinematic", 16.0),
    ("chime", "a single soft crystal chime, pure glassy bell tone with a gentle shimmer tail", 2.0),
    ("pulse", "a single deep cinematic sub bass pulse, a heartbeat thump", 1.5),
    ("title", "a final epic trailer title impact, enormous low boom with a shimmering tail fading out", 6.0),
    ("stop", "a tape stop sound, music slowing down and grinding to a halt, comedic", 1.5),
]


def req(path, body=None, accept="application/json"):
    data = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(API + path, data=data, method="POST" if body is not None else "GET",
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
    ids = set(sys.argv[sys.argv.index("--ids") + 1].split(",")) if "--ids" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    rep = []
    def log(s): print(s); rep.append(s)
    def want(f, i): return (ids is None or i in ids) and (force or ids is not None or not os.path.exists(f))
    voices = {}
    if only in ("", "vo", "cat"):
        voices = {v["name"].strip(): v["voice_id"] for v in json.loads(req("/voices"))["voices"]}
    for kind, lines, vname, st in (("vo", VO, ANN, {"stability": 0.5, "similarity_boost": 0.85, "use_speaker_boost": True}),
                                   ("cat", CAT, "cat", {"stability": 0.5, "similarity_boost": 0.8, "use_speaker_boost": True})):
        if only not in ("", kind): continue
        vid = voices.get(vname) or next((v for n, v in voices.items() if n.lower() == vname.lower()), None)
        if not vid: sys.exit(f"voice '{vname}' not in the library - stopping (never designed again here)")
        for i, tag, text in lines:
            f = os.path.join(OUT, f"{kind}_{i}.mp3")
            if not want(f, i): log(f"{kind}_{i}: kept"); continue
            a = req(f"/text-to-speech/{vid}?output_format=mp3_44100_192", {"text": f"{tag} {text}", "model_id": "eleven_v3", "voice_settings": st}, "audio/mpeg")
            open(f, "wb").write(a); log(f"{kind}_{i}: {vname}, eleven_v3, {len(a) // 1024} KB  {tag} '{text}'")
    if only in ("", "sfx"):
        for i, prompt, sec in SFX:
            f = os.path.join(OUT, f"sfx_{i}.mp3")
            if not want(f, i): log(f"sfx_{i}: kept"); continue
            a = req("/sound-generation", {"text": prompt, "duration_seconds": sec, "prompt_influence": 0.55}, "audio/mpeg")
            open(f, "wb").write(a); log(f"sfx_{i}: {len(a) // 1024} KB  {sec:.1f} s  '{prompt}'")
    open(os.path.join(OUT, "trailer_t2_audio.txt"), "a", encoding="utf-8").write("\n".join(rep) + "\n")


if __name__ == "__main__":
    main()
