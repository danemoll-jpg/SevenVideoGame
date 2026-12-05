"""Trailer T2: the funny "In a world..." trailer (TODO.md, Dan 2026-12-05) - the full cut, the 30 s cut and the vertical cut.

Usage (repo root): python Tools/Video/make_trailer_t2.py [--clips Builds/Trailer/clips_t2] [--only full|30|vertical]
Inputs:  Builds/Trailer/clips_t2/<run>/trailer/<name>/f0001.jpg ... (Tools/Run-TrailerT2Captures.ps1: the latest release, 1920x1080 @ 30 fps, no HUD)
         Art/Promo/trailer_t2_audio/vo_*.mp3 (Trailer_Announcer), cat_*.mp3 (Panther's three trailer-only lines), sfx_*.mp3 (ElevenLabs
         Sound Effects: the braams / drops / risers) - Tools/Video/make_trailer_t2_audio.py
         the game's own voice files (Unity/Assets/Audio/Voice, Unity/Assets/Resources/*Voice) and music (Unity/Assets/Audio/Music)
         Art/Promo/poster_wide.png / poster_tall.png (the crystals + the end title), T1's announcer "Seven. The Observer." (trailer_audio/vo_11)
Outputs: Art/Promo/trailer_in_a_world.mp4 (1920x1080), trailer_in_a_world_30s.mp4, trailer_in_a_world_vertical.mp4 (1080x1920), h264 / AAC,
         + Art/Promo/edl_trailer_in_a_world*.txt (every shot and sound, its source and time). Strictly monochrome (hue s=0), no screen text
         from the game (the clips are recorded without it), subtitles off.
No spoilers: nothing from the finale's chamber, Panther's sacrifice, the memories, heaven, the credits, Kyle's quote, the "memory crystals" /
"Observer" reveal lines, Duchess's trade or the race result; villains shown, never beaten or contained.
Reuses T1's segment makers (Tools/Video/make_trailer.py).
"""
import os, sys, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_trailer as mt
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math

ROOT = mt.ROOT
mt.CLIPS = sys.argv[sys.argv.index("--clips") + 1] if "--clips" in sys.argv else os.path.join(ROOT, "Builds", "Trailer", "clips_t2")
mt.TMP = os.path.join(ROOT, "Builds", "Trailer", "work_t2")
ONLY = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else ""
PROMO = mt.PROMO
AUD2 = os.path.join(PROMO, "trailer_t2_audio")
AUD1 = os.path.join(PROMO, "trailer_audio")
W, H, FPS = mt.W, mt.H, mt.FPS
EDL = mt.EDL
GAME_LINES = {   # the game's own lines used (id -> what is said), for the EDL
    "s01_03_cat": "Panther: That would make rescuing you considerably harder.", "s01_04_7": "7: Who said that?",
    "s01_06_7": "7: You're in my head.", "s01_07_cat": "Panther: Only conversationally.",
    "BIA_02_08": "7: All that ship, and they couldn't spare a bigger entrance.",
    "EUR_08_03": "Tunneler: You were supposed to remain where you were put.", "EUR_08_04": "7: I didn't like the accommodation.",
    "EUR_08_05": "Panther: I visited. One star.", "MAR_07_01": "Viper: Do you know what you've opened?",
    "VEN_C06_07": "Wormmaster: Come and do it yourself.", "BIA_05_03": "Ratwing: They've found someone to run their errands.",
    "AST_07_14": "Machinist: Maintenance interruption.", "FIN_08_05": "Tunneler: You don't understand what you're interfering with.",
    "CAT_08L_07": "Duchess: Does yours have the little shelf inside?", "s10_14_7": "7: But it didn't feel like seeing somewhere new.",
    "s10_16_7": "7: Remembering.",
}


# ------------------------------------------------------------------------------------------------ sources
def line_file(i):
    for base in (os.path.join(ROOT, "Unity", "Assets", "Audio", "Voice"), os.path.join(ROOT, "Unity", "Assets", "Resources")):
        for dp, dn, fn in os.walk(base):
            if os.path.basename(dp).startswith("_"): continue
            if i + ".mp3" in fn: return os.path.join(dp, i + ".mp3")
    raise FileNotFoundError(i)


def trimmed(src, tag):
    """A copy without the silence before and after the words (so lines sit tight on the cuts)."""
    out = os.path.join(mt.TMP, "aud_" + tag + ".wav")
    if not os.path.exists(out):
        mt.run(["ffmpeg", "-y", "-loglevel", "error", "-i", src, "-af",
                "silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.03,areverse,"
                "silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.08,areverse", "-ar", "48000", out])
    return out


def source(key):
    if key.startswith("music:"): return os.path.join(mt.MUS, key[6:] + ".mp3")
    if key.startswith("line:"): return trimmed(line_file(key[5:]), key[5:])
    if key.startswith("t1:"): return os.path.join(AUD1, key[3:] + ".mp3")
    if key.startswith(("vo_", "cat_")): return trimmed(os.path.join(AUD2, key + ".mp3"), key)
    return os.path.join(AUD2, key + ".mp3")


def dur_of(key):
    return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", source(key)],
                                capture_output=True, text=True).stdout.strip() or 1)


# ------------------------------------------------------------------------------------------------ extra segments
FONT = mt.FONT


def seg_title(out, dur, poster, size, text, text_at):
    """The logo moment: the poster (7 and Panther, the logo glowing), a white flash on the hit; a line of text fading in at the bottom."""
    p = Image.open(poster).convert("L"); n = mt.frames(dur); portrait = size[0] < size[1]
    f = ImageFont.truetype(FONT, 46 if not portrait else 50)
    sx, sy = size[0] / p.width, size[1] / p.height; oy = 0
    if portrait: sx = sy = size[0] / p.width; oy = int((size[1] - p.height * sy) / 2)
    logo_box = (980, 60, 1640, 320) if not portrait else (180, 40, 860, 285)
    def gen(i):
        t = i / FPS; z = 1.0 + 0.03 * i / n
        if portrait:
            base = Image.new("L", size, 0); pz = p.resize((int(p.width * sx * z), int(p.height * sy * z)), Image.LANCZOS)
            base.paste(pz.crop(((pz.width - size[0]) // 2, 0, (pz.width - size[0]) // 2 + size[0], pz.height)), (0, oy - int((pz.height - p.height * sy) / 2)))
        else: base = mt.fit(p, size, z)
        lb = tuple(int(v) for v in (logo_box[0] * sx, logo_box[1] * sy + oy, logo_box[2] * sx, logo_box[3] * sy + oy))
        logo = base.crop(lb); g = 0.5 + 0.5 * math.sin(t * 2.2) if t > 1.0 else mt.ease(t)
        glow = logo.filter(ImageFilter.GaussianBlur(10)); glow = Image.eval(glow, lambda v: min(255, int(v * (1.0 + 0.9 * g))))
        base.paste(Image.eval(Image.blend(logo, glow, 0.45 * g), lambda v: min(255, v)), lb, Image.eval(logo, lambda v: 255 if v > 60 else int(v * 4)))
        if i < 5: base = Image.eval(base, lambda v, k=i: min(255, v + int(255 * (1 - k / 5))))
        if text and t > text_at:
            dr = ImageDraw.Draw(base); a = mt.ease((t - text_at) / 0.6); bb = dr.textbbox((0, 0), text, font=f)
            x = (size[0] - (bb[2] - bb[0])) / 2; y = size[1] - (bb[3] - bb[1]) - (60 if not portrait else 150)
            band_h = (bb[3] - bb[1]) + 110; y0 = int(y - 45)      # a soft dark band behind the words (the poster's world strip is busy)
            grad = Image.linear_gradient("L").resize((size[0], band_h)).point(lambda v: int(min(255, v * 2.2) * 0.85 * a))
            mask = Image.new("L", size, 0); mask.paste(grad, (0, y0))
            mask.paste(int(215 * a), (0, y0 + band_h // 2, size[0], size[1]))
            base = Image.composite(Image.new("L", size, 0), base, mask); dr = ImageDraw.Draw(base)
            dr.text((x + 2, y + 2), text, fill=0, font=f); dr.text((x, y), text, fill=int(235 * a), font=f)
        if t > dur - 0.5: base = Image.blend(Image.new("L", size, 0), base, max(0.0, (dur - t) / 0.5))
        return base
    mt.write_frames(out, gen, n, size)
    EDL.append(f"title: {os.path.basename(poster)} (the logo glowing) + '{text}'")


# ------------------------------------------------------------------------------------------------ the edit
def C(name, start, dur, push=0.0, fin=0.0, fout=0.0, a=()):
    return {"k": "clip", "name": name, "start": start, "d": dur, "push": push, "fin": fin, "fout": fout, "a": list(a)}
def B(dur, a=()): return {"k": "black", "d": dur, "a": list(a)}
def K(dur, cards, a=()): return {"k": "cards", "d": dur, "cards": cards, "a": list(a)}
def R(dur, a=()): return {"k": "runes", "d": dur, "a": list(a)}
def T(dur, text, text_at, a=()): return {"k": "title", "d": dur, "text": text, "text_at": text_at, "a": list(a)}
# audio entry: (key, at seconds from the segment's start, gain dB) or (key, at, gain, offset, dur, fade_in, fade_out)


def runes_audio(d):
    """T1's crystals, one lighting every ~0.95/8 of the segment: a soft chime + a bass pulse each, building; the last on a big hit."""
    a = []
    for k in range(7):
        t = (k * 0.95) / 8.0 * d + 0.05
        a.append(("sfx_chime", t, -14 + k * 1.2)); a.append(("sfx_pulse", t, -12 + k * 1.2))
    a.append(("sfx_braam3", 6 * 0.95 / 8.0 * d + 0.35, -3))
    return a


FALLBACK = {   # a second-pass clip that was not recorded -> a first-pass shot that works in its place
    "t2_venus_collapse2": ("t2_mars_bridge", 3.4), "t2_machinist_combo": ("t2_viper_strike", 0.5), "t2_rune_touch": ("t2_europa_ice", 0.2),
    "t2_tunneler_window": ("t2_tunneler_exchange", 4.0), "t2_ast_junction": ("t2_machinist_rise", 0.0), "t2_ast_climb2": ("t2_moon_climb", 4.5),
    "t2_duchess_side": ("t2_race", 2.0), "t2_duchess_chase": ("t2_race", 3.5), "t2_cat_gate": ("t2_cattalus", 5.2), "t2_juniper": ("t2_cattalus", 0.5),
}


def resolve(edit):
    import glob as _g
    out = []
    for s in edit:
        if s["k"] == "clip" and not _g.glob(os.path.join(mt.CLIPS, "*", "trailer", s["name"])) and s["name"] in FALLBACK:
            s = dict(s); s["name"], s["start"] = FALLBACK[s["name"]]; print(f"  (fallback: {s['name']} @ {s['start']})")
        out.append(s)
    return out


# T2b: Panther's growth (t2_cat_grows, ClipRecorder "@trcat": a fixed low camera in front of him, framed for his full size)
GROW_AT, GROW_D = 5.0, 3.4          # the clip from just before he starts to grow; "Surprise." once he is full size
SURPRISE_AT = 2.6
STING_D = 3.2


def button_t2b():
    return [
        dict(C("t2_cat_grows", GROW_AT, GROW_D, a=[("sfx_stop", -0.15, -6), ("sfx_whoosh", 0.55, -12), ("cat_p4", SURPRISE_AT, 0)]), cx=0.42),
        C("t2_first_contact", 5.0, 1.3, a=[("vo_a15", 0.15, 0)]),      # thrown...
        C("t2_multitudes", 0.3, 2.7),                                    # ...recovering: 7 beside the full-sized Panther
    ]


def full_edit():
    return resolve([
        # 1. black, a low drone. "In a world..." BRAAAM "...where one woman wakes in a prison on the Moon..."
        B(1.9, [("sfx_drone", 0.0, -5, 0, 22.0, 1.2, 2.5), ("vo_a01", 0.35, 0)]),
        C("t2_first_contact", 9.0, 4.9, push=0.05, a=[("sfx_braam1", 0.0, -2), ("vo_a02", 0.25, 0)]),
        # 2. "...with no memory... no ship... no way out..." -> the voice in her head (the game's own exchange)
        C("t2_cell", 2.0, 2.0, a=[("vo_a03", 0.05, 0)]),
        C("t2_cell", 4.4, 1.6),
        C("t2_first_contact", 14.5, 2.3),
        C("t2_first_contact", 3.7, 4.15, a=[("line:s01_03_cat", 0.1, 0)]),
        C("t2_first_contact", 18.5, 1.35, a=[("line:s01_06_7", 0.05, 0)]),
        C("t2_first_contact", 6.4, 1.85, a=[("line:s01_07_cat", 0.05, 0)]),
        # 3. "...one hero will rise." BRAAAM (the escape) "...with the help of a cat." (a beat) "Excuse me. The cat."
        C("t2_moon_climb", 2.0, 3.45, a=[("sfx_braam2", 0.0, -2), ("vo_a04", 0.1, 0)]),
        C("t2_multitudes", 0.0, 3.6, a=[("vo_a05", 0.05, 0)]),
        C("t2_galley", 4.0, 2.65, a=[("cat_p1", 0.15, 0)]),
        # 4. the setup: quick cuts, the music building; "Seven worlds. Seven mysteries. One very small ship." -> the bigger entrance
        C("t2_saucer_lift", 0.2, 1.5, a=[("sfx_riser_short", -0.3, -8), ("music:main_theme", 0.0, -6, 0.0, 13.0, 0.4, 1.5), ("vo_a06", 0.4, 0)]),
        C("t2_warp", 0.0, 0.9, a=[("sfx_whoosh", -0.1, -6)]),
        C("t2_venus_gardens", 1.0, 1.0),
        C("t2_europa_ice", 4.2, 1.2, a=[("sfx_whoosh", -0.1, -8)]),
        C("t2_mars_bridge", 0.5, 1.0),
        C("t2_ast_junction", 2.5, 1.0),
        C("t2_cat_gate", 0.3, 1.0),
        C("t2_bia_door", 2.0, 5.0, a=[("line:BIA_02_08", 0.3, 0)]),
        # 5. the villains: "And villains... who all went to the same school of dramatic speeches." BRAAAM, a hit on every cut
        B(0.3, [("vo_a07", 0.1, 0), ("sfx_drone", 0.0, -9, 6.0, 7.0, 0.5, 1.0)]),
        C("t2_wormmaster_fight", 3.0, 1.25), C("t2_ratwing_line", 0.3, 1.25), C("t2_viper_line", 0.5, 1.25), C("t2_machinist_rise", 3.6, 1.25),
        C("t2_tunneler_exchange", 5.6, 1.25),
        C("t2_tunneler_exchange", 2.4, 5.6, a=[("sfx_braam1", 0.0, -3), ("line:EUR_08_03", 0.2, 0), ("music:moon_tunneler", 0.0, -10, 4.0, 28.5, 0.3, 0.6)]),
        C("t2_tunneler_exchange", 0.0, 2.3, a=[("line:EUR_08_04", 0.1, 0)]),
        C("t2_tunneler_exchange", 11.3, 1.7, a=[("line:EUR_08_05", 0.1, 0)]),
        C("t2_tunneler_exchange", 13.3, 0.6),
        C("t2_viper_line", 0.0, 1.75, a=[("sfx_hit", 0.0, -4), ("line:MAR_07_01", 0.15, 0)]),
        C("t2_wormmaster_line", 0.0, 2.05, a=[("sfx_hit", 0.0, -4), ("line:VEN_C06_07", 0.15, 0)]),
        C("t2_ratwing_line", 0.0, 2.85, a=[("sfx_hit", 0.0, -4), ("line:BIA_05_03", 0.15, 0)]),
        C("t2_machinist_rise", 3.8, 1.95, a=[("sfx_hit", 0.0, -4), ("line:AST_07_14", 0.15, 0)]),
        C("t2_tunneler_window", 0.3, 3.0, a=[("sfx_hit", 0.0, -4), ("line:FIN_08_05", 0.1, 0)]),
        C("t2_tunneler_exchange", 6.0, 3.85),
        C("t2_first_contact", 4.6, 1.6, a=[("cat_p2", 0.1, 0)]),
        # 6. the action, every cut on a hit
        C("t2_europa_escape", 2.3, 2.0, a=[("vo_a08", 0.0, 0), ("sfx_braam2", 0.0, -3), ("sfx_perc", 0.0, -8, 0.0, 15.2, 0.2, 0.4)]),
        C("t2_mars_bridge", 0.3, 1.6, a=[("vo_a09", 0.0, 0), ("sfx_braam3", 0.0, -4)]),
        C("t2_mars_climb", 3.0, 1.5, a=[("vo_a10", 0.0, 0), ("sfx_hit", 0.0, -5)]),
        C("t2_ast_climb2", 0.0, 0.9),
        C("t2_machinist_cutter", 0.0, 1.2, a=[("vo_a11", 0.0, 0), ("sfx_hit", 0.0, -5)]),
        C("t2_machinist_combo", 0.5, 1.2),
        C("t2_duchess_side", 0.5, 2.3, a=[("vo_a12", 0.1, 0)]),
        C("t2_race", 0.5, 2.2, a=[("sfx_braam1", 0.0, -3)]),
        C("t2_duchess_side", 3.0, 2.9, a=[("line:CAT_08L_07", 0.1, 0)]),
        # 7. the heart: the music drops away; the crystal, the vision's light; "...it didn't feel like seeing somewhere new." "Remembering."
        C("t2_rune_touch", 3.0, 2.6, fin=0.25, a=[("sfx_chime", 0.3, -10), ("sfx_drone", 0.0, -14, 2.0, 8.0, 1.0, 1.5)]),
        C("t2_galley", 0.0, 5.3, a=[("line:s10_14_7", 0.2, 0), ("line:s10_16_7", 2.9, 0)]),
        # 8. the button (T2b, Dan): "This season... one woman... one cat... will discover-" -> Panther grows from small to full size right
        #    in front of the camera -> "Surprise." -> "...that the cat... is a lot bigger than expected." BRAAAM
        C("t2_cat_still", 1.6, 2.3, a=[("sfx_riser", -1.8, -6), ("vo_a13", 0.0, 0), ("sfx_perc", 0.0, -8, 2.0, 4.4, 0.3, 0.1)]),
        C("t2_saucer_lift", 1.5, 2.1),
        *button_t2b(),
        # 8b. the seven crystals, lighting one at a time (T1's effect), on the BRAAAM
        R(3.0, a=[("sfx_braam1", 0.0, -2)]),
        # 9. the titles, then the sting
        K(3.8, [(0.15, 1.8, "FROM DAN MOLL STUDIOS", 72, 0.5), (1.95, 3.75, "BASED ON THE ART OF KYLE G ANDERSON", 60, 0.5)],
          a=[("music:main_theme", 0.0, -7, 0.0, 8.6, 0.6, 1.5)]),
        T(4.6, "COMING TO PC AND STEAM DECK", 2.2, a=[("sfx_title", 0.0, -1), ("t1:vo_11", 0.8, 0)]),
        B(0.4),
        C("t2_first_contact", 3.8, STING_D, fin=0.15, a=[("cat_p5", 0.2, 0)]),    # T2b: "That's it? I didn't even get a close-up."
    ])


def edit_30():
    """Beats 1, 3, 5, 8, 9 (the 30 s slot): "In a world..." -> "...with the help of a cat." / "Excuse me. The cat." -> the villains'
    school of speeches / "Do they rehearse these?" -> "...will discover-" / Panther grows: "Surprise." / "...that the cat is a lot bigger than
    expected." -> the title (T2b)."""
    return resolve([
        B(1.7, [("sfx_drone", 0.0, -5, 0, 8.0, 1.0, 1.5), ("vo_a01", 0.3, 0)]),
        C("t2_first_contact", 9.0, 4.75, push=0.05, a=[("sfx_braam1", 0.0, -2), ("vo_a02", 0.2, 0)]),
        C("t2_multitudes", 0.0, 3.3, a=[("sfx_braam2", 0.0, -5), ("vo_a05", 0.05, 0)]),
        C("t2_galley", 4.0, 2.45, a=[("cat_p1", 0.05, 0)]),
        C("t2_wormmaster_fight", 3.0, 1.2, a=[("vo_a07", 0.1, 0), ("sfx_braam3", 0.0, -5), ("music:moon_tunneler", 0.0, -10, 4.0, 6.7, 0.3, 0.5)]),
        C("t2_ratwing_line", 0.3, 1.2), C("t2_viper_line", 0.5, 1.2), C("t2_machinist_rise", 3.6, 1.2), C("t2_tunneler_exchange", 2.6, 1.9),
        C("t2_first_contact", 4.6, 1.55, a=[("cat_p2", 0.05, 0)]),
        C("t2_cat_still", 1.6, 2.3, a=[("sfx_riser_short", -1.0, -7), ("vo_a13", 0.0, 0)]),
        C("t2_saucer_lift", 1.5, 2.1),
        *button_t2b(),
        T(3.3, "COMING TO PC AND STEAM DECK", 1.4, a=[("sfx_braam1", 0.0, -4), ("sfx_title", 0.0, -1), ("t1:vo_11", 0.6, 0), ("music:main_theme", 0.0, -8, 0.0, 3.3, 0.1, 1.0)]),
    ])


def build(edit, out, size, poster):
    os.makedirs(mt.TMP, exist_ok=True)
    parts, cues, t = [], [], 0.0
    for i, s in enumerate(edit):
        f = os.path.join(mt.TMP, f"{os.path.basename(out)}_{i:02d}.mp4"); k = s["k"]; d = s["d"]
        if k == "clip" and s.get("cx") is not None and size[0] < size[1]:
            # T2b: a shot whose subject is off centre: the phone crop is centred on it (cx = 0..1 across the 16:9 frame), not the middle
            keep = mt.finish
            def finish_cx(dur, fin, fout, sz, cx=s["cx"]):
                vf = keep(dur, fin, fout, sz)
                vf[0] = f"scale=-2:{sz[1]},crop={sz[0]}:{sz[1]}:x='max(0,min(iw-{sz[0]},iw*{cx}-{sz[0] // 2}))':y=0"
                return vf
            mt.finish = finish_cx
            try: mt.seg_clip(f, s["name"], s["start"], d, s["fin"], s["fout"], s["push"], size)
            finally: mt.finish = keep
        elif k == "clip": mt.seg_clip(f, s["name"], s["start"], d, s["fin"], s["fout"], s["push"], size)
        elif k == "black": mt.seg_cards(f, d, [], size); EDL[-1] = "black"
        elif k == "cards": mt.seg_cards(f, d, s["cards"], size)
        elif k == "runes": mt.seg_runes(f, d, size); EDL[-1] = "the seven crystals (poster_wide.png), lighting one at a time (T1's effect)"
        elif k == "title": seg_title(f, d, poster, size, s["text"], s["text_at"])
        EDL.append(f"    -> {os.path.basename(out)}: {t:6.2f}-{t + d:6.2f} s")
        a = list(s["a"]) + (runes_audio(d) if k == "runes" else [])
        for e in a:
            key, at, gain = e[0], e[1], e[2]
            off, dd, fi, fo = (e[3], e[4], e[5], e[6]) if len(e) > 3 else (0.0, None, 0.0, 0.0)
            cues.append((key, max(0.0, t + at), off, dd, gain, fi, fo))
        parts.append(f); t += mt.frames(d) / FPS
    lst = os.path.join(mt.TMP, os.path.basename(out) + "_list.txt")
    open(lst, "w").write("".join(f"file '{p}'\n" for p in parts))
    vid = os.path.join(mt.TMP, os.path.basename(out) + "_video.mp4")
    mt.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-vf", "scale=out_range=tv,format=yuv420p", "-r", str(FPS),
            "-c:v", "libx264", "-preset", "medium", "-crf", "17", "-pix_fmt", "yuv420p", "-color_range", "tv", vid])
    total = t
    args, chains = ["ffmpeg", "-y", "-loglevel", "error", "-i", vid], []
    for j, (key, at, off, dd, gain, fin, fout) in enumerate(cues):
        src = source(key); args += ["-i", src]
        dd = dd if dd else max(0.1, dur_of(key) - off)
        ch = f"[{j + 1}:a]aformat=sample_rates=48000:channel_layouts=stereo,atrim=start={off}:duration={dd},asetpts=PTS-STARTPTS"
        if fin > 0: ch += f",afade=t=in:st=0:d={fin}"
        if fout > 0: ch += f",afade=t=out:st={max(0, dd - fout):.3f}:d={fout}"
        ch += f",volume={gain}dB,adelay={int(at * 1000)}|{int(at * 1000)}[a{j}]"
        chains.append(ch)
        what = GAME_LINES.get(key[5:], "") if key.startswith("line:") else ""
        EDL.append(f"    audio {at:6.2f} s  {key}  ({gain} dB){'  ' + what if what else ''}")
    n = len(chains)
    fc = ";".join(chains) + ";" + "".join(f"[a{j}]" for j in range(n)) + f"amix=inputs={n}:normalize=0:dropout_transition=0,alimiter=limit=0.79:level=disabled,afade=t=out:st={total - 0.6:.3f}:d=0.6[mix]"
    fcf = os.path.join(mt.TMP, os.path.basename(out) + "_fc.txt"); open(fcf, "w").write(fc)
    args += ["-/filter_complex", fcf, "-map", "0:v", "-map", "[mix]", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-ar", "48000", "-ac", "2",
             "-t", f"{total:.3f}", "-movflags", "+faststart", out]
    mt.run(args)
    print(f"{out}: {total:.1f} s, {len(parts)} shots")
    return total


def main():
    os.makedirs(mt.TMP, exist_ok=True)
    if ONLY in ("", "full"):
        EDL.append("== trailer_in_a_world.mp4 (1920x1080)")
        build(full_edit(), os.path.join(PROMO, "trailer_in_a_world.mp4"), (W, H), os.path.join(PROMO, "poster_wide.png"))
    if ONLY in ("", "30"):
        EDL.append("== trailer_in_a_world_30s.mp4 (1920x1080: beats 1, 3, 5, 8, 9)")
        build(edit_30(), os.path.join(PROMO, "trailer_in_a_world_30s.mp4"), (W, H), os.path.join(PROMO, "poster_wide.png"))
    if ONLY in ("", "vertical"):
        EDL.append("== trailer_in_a_world_vertical.mp4 (1080x1920: the full edit, each shot cropped to fill a phone screen, ending on poster_tall.png)")
        build(full_edit(), os.path.join(PROMO, "trailer_in_a_world_vertical.mp4"), (1080, 1920), os.path.join(PROMO, "poster_tall.png"))
    cur, parts = None, {}
    for l in EDL:
        if l.startswith("== "): cur = l.split()[1].replace(".mp4", "")
        parts.setdefault(cur, []).append(l)
    for k, ls in parts.items(): open(os.path.join(PROMO, f"edl_{k}.txt"), "w", encoding="utf-8").write("\n".join(ls) + "\n")


if __name__ == "__main__":
    main()
