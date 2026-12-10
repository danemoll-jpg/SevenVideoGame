"""QF69 (27): three new candidate voices for the Scree elder (an old, tired, kind worker), saved in the library as
ScreeElderQF69a / b / c, previews in Docs/Previews/qf69/elder/. The pick = the candidate whose median pitch is furthest below
the Barker's band while staying above Tunneler's (thin and reedy, never deep), slowest first on a tie.
Usage (repo root): python Tools/Voice/design_elder_qf69.py
Key: ELEVENLABS_API_KEY environment variable only (never printed or written anywhere).
"""
import base64, importlib.util, json, os, sys

ROOT = os.getcwd()
spec = importlib.util.spec_from_file_location("dv", os.path.join(ROOT, "Tools", "Voice", "design_voice.py"))
dv = importlib.util.module_from_spec(spec); spec.loader.exec_module(dv)

DESC = ("A very old, tired, kind humanoid labourer. Thin, dry, slightly reedy voice, soft and unhurried, speaking slowly with small "
        "pauses between phrases, a little breathy, gentle and plain. Not theatrical, not showy, no announcer energy, not deep, "
        "not gravelly. A quiet old man who has worked all his life and speaks simply.")
TEXT = ("Can you free us too? These controls belong to the city. He locked us out of them. We always ran them. "
        "Now we will run them for ourselves. Send them on, to every world that kept a piece.")


def main():
    out = os.path.join(ROOT, "Docs", "Previews", "qf69", "elder"); os.makedirs(out, exist_ok=True)
    have = {v["name"].strip(): v["voice_id"] for v in dv.req("/voices")["voices"]}
    r = dv.req("/text-to-voice/design", {"voice_description": DESC, "text": TEXT, "model_id": "eleven_multilingual_ttv_v2"})
    res = []
    for i, p in enumerate(r["previews"][:3]):
        tag = "abc"[i]; f = os.path.join(out, f"elder_candidate_{tag}.mp3")
        open(f, "wb").write(base64.b64decode(p["audio_base_64"]))
        hz = dv.pitch(f); dur = len(base64.b64decode(p["audio_base_64"]))
        name = f"ScreeElderQF69{tag}"
        if name not in have:
            try:
                dv.req("/text-to-voice", {"voice_name": name, "voice_description": DESC + " (7: The Observer, QF69 27)",
                                          "generated_voice_id": p["generated_voice_id"]})
                saved = "saved"
            except Exception as e:
                saved = f"not saved ({type(e).__name__})"
        else:
            saved = "already saved"
        res.append({"name": name, "file": f, "hz": round(hz), "bytes": dur, "saved": saved})
        print(f"{name}: median pitch {hz:.0f} Hz, {saved}")
    # the Barker sits at ~300-370 Hz (measured on GC_ANN_*), Tunneler far below; keep the lowest candidate that is still above 110 Hz
    ok = [c for c in res if c["hz"] >= 110] or res
    pick = sorted(ok, key=lambda c: (c["hz"], -c["bytes"]))[0]
    json.dump({"candidates": res, "pick": pick["name"]}, open(os.path.join(out, "elder_candidates.json"), "w"), indent=1)
    print("pick:", pick["name"])


if __name__ == "__main__":
    main()
