"""Trailer T1: cut the trailer (and its 30 s and vertical versions) from the in-game clips, Kyle's art and Dan's posters.

Usage (repo root): python Tools/Video/make_trailer.py [--clips Builds/Trailer/clips] [--only full|30|vertical]
Inputs:  Builds/Trailer/clips/<run>/trailer/<name>/f0001.jpg ... (Tools/Run-TrailerCaptures.ps1: the current build, 1920x1080 @ 30 fps, no HUD)
         Art/Promo/trailer_audio/vo_*.mp3 + sfx_*.mp3 (Tools/Video/make_trailer_audio.py: the Trailer_Announcer voice, the impacts)
         Unity/Assets/Audio/Music/main_theme / moon_tunneler / credits_theme, the in-game lines' own voice files
         Art/Gallery (Kyle's art), Art/Promo/poster_wide.png / poster_tall.png, Art/Video/vision_01_door.mp4
Outputs: Art/Promo/trailer_7_the_observer.mp4 (1920x1080, h264, stereo AAC), Art/Promo/trailer_30s.mp4, Art/Promo/trailer_vertical.mp4
         (1080x1920) + Art/Promo/edl_<cut>.txt (every shot, its source and time, per cut). Everything strictly monochrome (hue s=0).
No spoilers: nothing from the finale's chamber, Panther's sacrifice, the ascent, heaven, the credits or Kyle's quote.
"""
import os, sys, glob, subprocess, shutil, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

ROOT = os.getcwd()
FPS = 30
W, H = 1920, 1080
CLIPS = sys.argv[sys.argv.index("--clips") + 1] if "--clips" in sys.argv else os.path.join(ROOT, "Builds", "Trailer", "clips")
ONLY = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else ""
TMP = os.path.join(ROOT, "Builds", "Trailer", "work")
PROMO = os.path.join(ROOT, "Art", "Promo")
AUD = os.path.join(PROMO, "trailer_audio")
MUS = os.path.join(ROOT, "Unity", "Assets", "Audio", "Music")
VOICE = os.path.join(ROOT, "Unity", "Assets", "Audio", "Voice")
FONT = "C:/Windows/Fonts/arialbd.ttf"           # used to render only (never copied into the repo or a build)
EDL = []


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0: raise RuntimeError(" ".join(cmd[:6]) + " ...\n" + r.stderr[-2000:])


def clip_dir(name):
    m = glob.glob(os.path.join(CLIPS, "*", "trailer", name))
    if not m: raise FileNotFoundError(f"clip '{name}' not recorded (Tools/Run-TrailerCaptures.ps1)")
    return m[0]


def frames(n): return max(1, int(round(n * FPS)))


# ------------------------------------------------------------------------------------------------ video segments (each its own mp4)
def seg_clip(out, name, start, dur, fin=0.0, fout=0.0, push=0.0, size=(W, H)):
    """A recorded game clip from <start> s for <dur> s; optional fades and a slow push-in (zoom factor at the end)."""
    d = clip_dir(name); n = len(glob.glob(os.path.join(d, "f*.jpg")))
    first = 1 + int(start * FPS); count = frames(dur)
    if first + count - 1 > n: first = max(1, n - count + 1)
    vf = []
    if push > 0: vf.append(f"scale={int(W*(1+push))}:{int(H*(1+push))},zoompan=z='1+{push}*on/{count}':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s={W}x{H}:fps={FPS}")
    vf += finish(dur, fin, fout, size)
    run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-start_number", str(first), "-i", os.path.join(d, "f%04d.jpg"),
         "-frames:v", str(count), "-vf", ",".join(vf), "-r", str(FPS), "-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p", out])
    EDL.append(f"{name} [{start:.1f}-{start + dur:.1f} s of the clip]")


def finish(dur, fin, fout, size):
    vf = ["hue=s=0"]
    if size != (W, H): vf.insert(0, f"scale=-2:{size[1]},crop={size[0]}:{size[1]}")
    if fin > 0: vf.append(f"fade=t=in:st=0:d={fin}")
    if fout > 0: vf.append(f"fade=t=out:st={dur - fout:.3f}:d={fout}")
    vf.append("scale=out_range=tv,format=yuv420p")
    return vf


def seg_video(out, path, start, dur, fin=0.0, fout=0.0, size=(W, H)):
    vf = [f"scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H}"] + finish(dur, fin, fout, size)
    run(["ffmpeg", "-y", "-loglevel", "error", "-ss", f"{start}", "-i", path, "-t", f"{dur}", "-an", "-vf", ",".join(vf), "-r", str(FPS),
         "-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p", out])
    EDL.append(f"{os.path.basename(path)} [{start:.1f}-{start + dur:.1f} s]")


def write_frames(out, gen, n, size):
    d = out + "_f"; shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    for i in range(n): gen(i).convert("RGB").save(os.path.join(d, f"f{i + 1:04d}.png"))
    run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(d, "f%04d.png"), "-vf", "hue=s=0,scale=out_range=tv,format=yuv420p",
         "-c:v", "libx264", "-preset", "medium", "-crf", "16", "-pix_fmt", "yuv420p", out])
    shutil.rmtree(d, ignore_errors=True)


def ease(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def seg_cards(out, dur, cards, size=(W, H)):
    """Black with white titles fading in / out: cards = [(t0, t1, text, px, y_frac)]."""
    fonts = {}
    def font(px):
        if px not in fonts: fonts[px] = ImageFont.truetype(FONT, int(px * 1.05 if size[0] < size[1] else px))
        return fonts[px]
    def gen(i):
        t = i / FPS; im = Image.new("L", size, 0); dr = ImageDraw.Draw(im)
        for t0, t1, text, px, yf in cards:
            if t < t0 or t > t1: continue
            a = min(ease((t - t0) / 0.6), ease((t1 - t) / 0.6))
            f = font(px); bb = dr.textbbox((0, 0), text, font=f)
            dr.text(((size[0] - (bb[2] - bb[0])) / 2, size[1] * yf - (bb[3] - bb[1]) / 2), text, fill=int(235 * a), font=f)
        return im
    write_frames(out, gen, frames(dur), size)
    EDL.append("cards: " + " / ".join(c[2] for c in cards))


def fit(im, size, zoom=1.0, cx=0.5, cy=0.5):
    im = im.convert("L"); s = max(size[0] / im.width, size[1] / im.height) * zoom
    r = im.resize((int(im.width * s) + 1, int(im.height * s) + 1), Image.LANCZOS)
    x = int((r.width - size[0]) * cx); y = int((r.height - size[1]) * cy)
    return r.crop((x, y, x + size[0], y + size[1]))


def seg_art(out, files, dur, size=(W, H)):
    """Kyle's art: a slow push-in on each piece, dissolving into the next."""
    imgs = [Image.open(os.path.join(ROOT, "Art", "Gallery", f)) for f in files]
    n = frames(dur); per = n / len(imgs)
    def gen(i):
        k = min(len(imgs) - 1, int(i / per)); u = (i - k * per) / per
        a = fit(imgs[k], size, 1.0 + 0.10 * (k * per + i - k * per) / per)
        if k + 1 < len(imgs) and u > 0.78:
            b = fit(imgs[k + 1], size, 1.0); a = Image.blend(a, b, ease((u - 0.78) / 0.22))
        if i < 10: a = Image.blend(Image.new("L", size, 0), a, i / 10)
        return a
    write_frames(out, gen, n, size)
    EDL.append("Kyle's art: " + ", ".join(files))


RUNES = [(474, 505), (590, 465), (710, 445), (840, 430), (978, 445), (1096, 465), (1215, 510)]   # on poster_wide.png (1672x941)


def seg_runes(out, dur, size=(W, H)):
    """The seven runes from the poster, each lighting in turn."""
    p = Image.open(os.path.join(PROMO, "poster_wide.png")).convert("L")
    box = (380, 330, 1310, 600); band = p.crop(box)
    sc = size[0] / band.width * 0.92 if size[0] > size[1] else size[0] / band.width
    band = band.resize((int(band.width * sc), int(band.height * sc)), Image.LANCZOS)
    dim = ImageEnhance.Brightness(band).enhance(0.35)
    n = frames(dur)
    def gen(i):
        t = i / n; im = Image.new("L", size, 0); lit = dim.copy()
        mask = Image.new("L", band.size, 0); md = ImageDraw.Draw(mask)
        for k, (x, y) in enumerate(RUNES):
            on = ease((t * 8.0 - k * 0.95))
            if on <= 0: continue
            cx, cy = (x - box[0]) * sc, (y - box[1]) * sc; r = 62 * sc
            md.ellipse((cx - r, cy - r, cx + r, cy + r), fill=int(255 * on))
        mask = mask.filter(ImageFilter.GaussianBlur(6 * sc))
        lit.paste(ImageEnhance.Brightness(band).enhance(1.25), (0, 0), mask)
        glow = lit.filter(ImageFilter.GaussianBlur(14 * sc)); lit = Image.blend(lit, Image.eval(Image.blend(lit, glow, 0.5), lambda v: min(255, int(v * 1.2))), 0.35)
        im.paste(lit, ((size[0] - band.width) // 2, (size[1] - band.height) // 2))
        if i < 6: im = Image.blend(Image.new("L", size, 0), im, i / 6)
        return im
    write_frames(out, gen, n, size)
    EDL.append("the seven runes (poster_wide.png), lighting in turn")


def seg_poster(out, path, dur, logo_box, studio_at, size=(W, H)):
    """The end title: the poster, a slow push-in, the logo glowing; small 'Dan Moll Studios'."""
    p = Image.open(path).convert("L"); n = frames(dur)
    f = ImageFont.truetype(FONT, 30 if size[0] > size[1] else 34)
    portrait = size[0] < size[1]
    sx, sy = size[0] / p.width, size[1] / p.height
    oy = 0
    if portrait: sx = sy = size[0] / p.width; oy = int((size[1] - p.height * sy) / 2)     # the whole tall poster, black above / below
    def gen(i):
        t = i / FPS; z = 1.0 + 0.035 * i / n
        if portrait:
            base = Image.new("L", size, 0); pz = p.resize((int(p.width * sx * z), int(p.height * sy * z)), Image.LANCZOS)
            base.paste(pz.crop(((pz.width - size[0]) // 2, 0, (pz.width - size[0]) // 2 + size[0], pz.height)), (0, oy - int((pz.height - p.height * sy) / 2)))
        else: base = fit(p, size, z)
        lb = tuple(int(v) for v in (logo_box[0] * sx, logo_box[1] * sy + oy, logo_box[2] * sx, logo_box[3] * sy + oy))
        logo = base.crop(lb); g = 0.5 + 0.5 * math.sin(t * 2.2) if t > 1.0 else ease(t)
        glow = logo.filter(ImageFilter.GaussianBlur(10)); glow = Image.eval(glow, lambda v: min(255, int(v * (1.0 + 0.9 * g))))
        base.paste(Image.eval(Image.blend(logo, glow, 0.45 * g), lambda v: min(255, v)), lb, Image.eval(logo, lambda v: 255 if v > 60 else int(v * 4)))
        if i < 4: base = Image.eval(base, lambda v: min(255, v + int(255 * (1 - i / 4))))    # the white flash on the impact
        if t > studio_at:
            dr = ImageDraw.Draw(base); a = ease((t - studio_at) / 0.8); txt = "Dan Moll Studios"; bb = dr.textbbox((0, 0), txt, font=f)
            dr.text(((size[0] - (bb[2] - bb[0])) / 2, size[1] - (bb[3] - bb[1]) - (40 if size[0] > size[1] else 90)), txt, fill=int(220 * a), font=f)
        if t > dur - 1.0: base = Image.blend(Image.new("L", size, 0), base, max(0.0, (dur - t) / 1.0))
        return base
    write_frames(out, gen, n, size)
    EDL.append(f"end title: {os.path.basename(path)}")


# ------------------------------------------------------------------------------------------------ the three edits
def edit_full():
    """~86 s: (start, segment builder) in order; audio cues in absolute seconds."""
    v = [
        ("cards", 13.8, [(0.6, 3.0, "DAN MOLL STUDIOS", 88, 0.5), (5.4, 7.4, "Woodstock Rush", 72, 0.5), (7.7, 9.7, "Chastain Rush", 72, 0.5),
                         (9.9, 11.8, "Hostile Horizon", 72, 0.5), (12.0, 13.6, "Tee'd Off", 72, 0.5)]),
        ("art", 6.7, ["kyle_7_silhouette_fog.jpg", "kyle_7_riding_city.jpg", "kyle_ratwing.jpg"]),
        ("clip", "tr_moon_cell", 1.2, 5.5, 0.4, 0.0, 0.04),
        ("clip", "tr_moon_panther", 0.0, 4.0, 0.0, 0.0, 0.0),
        ("clip", "tr_saucer_bay", 0.8, 2.6, 0.0, 0.0, 0.0),
        ("clip", "tr_saucer_lift", 0.0, 2.4, 0.0, 0.0, 0.0),
        ("clip", "tr_venus_gardens", 0.5, 1.3, 0, 0, 0), ("clip", "tr_mars_bridge", 0.8, 1.3, 0, 0, 0), ("clip", "tr_europa_ice", 0.1, 1.3, 0, 0, 0),
        ("clip", "tr_ast_junction", 0.2, 1.3, 0, 0, 0), ("clip", "tr_bia_iris", 1.0, 1.3, 0, 0, 0), ("clip", "tr_cattalus", 1.0, 1.3, 0, 0, 0),
        ("runes", 2.6),
        ("clip", "tr_mars_rune", 4.6, 2.3, 0, 0, 0),
        ("vision", os.path.join(ROOT, "Art", "Video", "vision_01_door.mp4"), 2.0, 1.6, 0.15, 0.3),
        ("clip", "tr_ast_city", 0.0, 1.6, 0, 0, 0), ("clip", "tr_ratwing", 1.8, 1.7, 0, 0, 0), ("clip", "tr_wormmaster", 0.0, 1.2, 0, 0, 0),
        ("clip", "tr_mars_sentries", 0.3, 1.5, 0, 0, 0), ("clip", "tr_tunneler_screen", 0.3, 1.5, 0, 0, 0), ("clip", "tr_venus_tk", 0.3, 1.6, 0, 0, 0),
        ("clip", "tr_mars_climb", 1.0, 2.0, 0, 0, 0), ("clip", "tr_europa_escape", 0.2, 1.5, 0, 0, 0), ("clip", "tr_ast_foundry", 0.0, 1.6, 0, 0, 0),
        ("clip", "tr_mars_viper", 0.3, 1.4, 0, 0, 0), ("clip", "tr_europa_ice", 4.2, 1.4, 0, 0, 0),
        ("clip", "tr_venus_find_him", 1.4, 2.6, 0, 0, 0),
        ("clip", "tr_beam_banter", 0.0, 5.6, 0, 0.25, 0),
        ("black", 3.6),
        ("poster", os.path.join(PROMO, "poster_wide.png"), 11.0),
    ]
    return v


def cues_full(times):
    """Audio (absolute seconds from the shot starts). Music: main_theme -> moon_tunneler (the build) -> silence -> credits_theme."""
    T = lambda k: times[k]
    c = [
        ("sfx_drone", 0.0, 0, 20.0, -6, 1.5, 3.0),
        ("vo_01a", 0.7, 0, None, 0, 0, 0), ("vo_01b", 3.3, 0, None, 0, 0, 0), ("vo_01c", 7.6, 0, None, 0, 0, 0),
        ("vo_01d", 9.8, 0, None, 0, 0, 0), ("vo_01e", 11.9, 0, None, 0, 0, 0),
        ("music:main_theme", 13.0, 0.0, T("runes") - 13.0 + 0.4, -7, 2.5, 1.2),
        ("vo_02", T("art") + 0.3, 0, None, 0, 0, 0),
        ("sfx_boom1", T("tr_moon_cell"), 0, None, -2, 0, 0),
        ("vo_03", T("tr_moon_cell") + 0.4, 0, None, 0, 0, 0),
        ("line:s01_first_contact/s01_03_cat", T("tr_moon_panther") + 0.3, 0, None, -1, 0, 0),
        ("sfx_boom2", T("tr_saucer_bay"), 0, None, -3, 0, 0),
        ("vo_05", T("tr_saucer_bay") + 0.7, 0, None, 0, 0, 0),
        ("sfx_whoosh2", T("tr_venus_gardens") - 0.15, 0, None, -6, 0, 0), ("sfx_whoosh2", T("tr_europa_ice") - 0.15, 0, None, -8, 0, 0),
        ("sfx_whoosh2", T("tr_bia_iris") - 0.15, 0, None, -8, 0, 0),
        ("vo_06", T("runes") + 0.1, 0, None, 0, 0, 0), ("sfx_pulse", T("runes"), 0, None, -4, 0, 0),
        ("sfx_riser", T("tr_mars_rune") - 0.5, 0, None, -6, 0, 0),
        ("vo_07", T("tr_mars_rune") + 0.3, 0, None, 0, 0, 0),
        ("sfx_hit", T("vision"), 0, None, -4, 0, 0),
        ("music:moon_tunneler", T("tr_ast_city"), 8.0, T("black") - T("tr_ast_city"), -4, 0.3, 0.05),
        ("sfx_whoosh1", T("tr_ast_city") - 0.1, 0, None, -6, 0, 0), ("sfx_hit", T("tr_wormmaster"), 0, None, -7, 0, 0),
        ("sfx_hit", T("tr_tunneler_screen"), 0, None, -7, 0, 0), ("sfx_whoosh1", T("tr_europa_escape") - 0.1, 0, None, -7, 0, 0),
        ("sfx_boom1", T("tr_venus_find_him"), 0, None, -6, 0, 0),
        ("line:VenusVoice/VEN_C04_14", T("tr_venus_find_him") + 0.25, 0, None, 0, 0, 0),
        ("line:s08_boarding/s08_04_cat", T("tr_beam_banter") + 0.3, 0, None, 0, 0, 0),
        ("line:s08_boarding/s08_05_7", T("tr_beam_banter") + 3.4, 0, None, 0, 0, 0),
        ("vo_10", T("black") + 0.4, 0, None, 0, 0, 0),
        ("sfx_title", T("poster"), 0, None, -1, 0, 0),
        ("music:credits_theme", T("poster"), 0.0, 11.0, -6, 0.05, 2.0),
        ("vo_11", T("poster") + 1.1, 0, None, 0, 0, 0),
    ]
    return c


def edit_30():
    return [
        ("cards", 2.7, [(0.3, 2.6, "DAN MOLL STUDIOS", 88, 0.5)]),
        ("clip", "tr_moon_cell", 1.2, 4.0, 0.3, 0.0, 0.04),
        ("clip", "tr_saucer_bay", 0.8, 1.4, 0, 0, 0), ("clip", "tr_saucer_lift", 0.0, 1.2, 0, 0, 0),
        ("clip", "tr_venus_gardens", 0.5, 0.9, 0, 0, 0), ("clip", "tr_mars_bridge", 0.8, 0.9, 0, 0, 0), ("clip", "tr_europa_ice", 0.1, 0.9, 0, 0, 0),
        ("clip", "tr_bia_iris", 1.0, 0.9, 0, 0, 0), ("runes", 1.8),
        ("clip", "tr_ast_city", 0.0, 1.2, 0, 0, 0), ("clip", "tr_ratwing", 1.9, 1.2, 0, 0, 0), ("clip", "tr_wormmaster", 0.0, 1.2, 0, 0, 0),
        ("clip", "tr_mars_climb", 1.0, 1.2, 0, 0, 0), ("clip", "tr_europa_escape", 0.2, 1.1, 0, 0, 0),
        ("clip", "tr_venus_find_him", 1.4, 2.4, 0, 0, 0),
        ("black", 2.6),
        ("poster", os.path.join(PROMO, "poster_wide.png"), 4.4),
    ]


def cues_30(times):
    T = lambda k: times[k]
    return [
        ("sfx_drone", 0.0, 0, 8.0, -7, 0.5, 2.0), ("vo_01a", 0.3, 0, None, 0, 0, 0),
        ("music:main_theme", 2.3, 0.0, T("tr_ast_city") - 2.3, -8, 1.0, 0.4),
        ("sfx_boom1", T("tr_moon_cell"), 0, None, -2, 0, 0), ("vo_03", T("tr_moon_cell") + 0.2, 0, None, 0, 0, 0),
        ("sfx_boom2", T("tr_saucer_bay"), 0, None, -4, 0, 0), ("vo_05", T("tr_saucer_bay") + 0.3, 0, None, 0, 0, 0),
        ("vo_06", T("tr_europa_ice"), 0, None, 0, 0, 0), ("sfx_pulse", T("runes"), 0, None, -4, 0, 0),
        ("music:moon_tunneler", T("tr_ast_city"), 8.0, T("black") - T("tr_ast_city"), -4, 0.2, 0.05),
        ("sfx_whoosh1", T("tr_ast_city") - 0.1, 0, None, -6, 0, 0), ("sfx_hit", T("tr_mars_climb"), 0, None, -7, 0, 0),
        ("line:VenusVoice/VEN_C04_14", T("tr_venus_find_him") + 0.2, 0, None, 0, 0, 0),
        ("vo_10", T("black") + 0.2, 0, None, 0, 0, 0),
        ("sfx_title", T("poster"), 0, None, -1, 0, 0), ("music:credits_theme", T("poster"), 0.0, 4.4, -6, 0.05, 1.2),
        ("vo_11", T("poster") + 0.6, 0, None, 0, 0, 0),
    ]


def source(key):
    if key.startswith("music:"): return os.path.join(MUS, key[6:] + ".mp3")
    if key.startswith("line:"):
        rel = key[5:]
        for base in (VOICE, os.path.join(ROOT, "Unity", "Assets", "Resources")):
            for ext in (".mp3", ".wav"):
                p = os.path.join(base, rel + ext)
                if os.path.exists(p): return p
        raise FileNotFoundError(key)
    return os.path.join(AUD, key + ".mp3")


def build(edit, cues, out, size, poster):
    os.makedirs(TMP, exist_ok=True)
    parts, times, t = [], {}, 0.0
    for i, s in enumerate(edit):
        f = os.path.join(TMP, f"{os.path.basename(out)}_{i:02d}.mp4"); k = s[0]
        if k == "clip": key, d = s[1], s[3]
        elif k in ("black", "runes", "art", "cards"): key, d = k, s[1]
        elif k == "vision": key, d = "vision", s[3]
        else: key, d = "poster", s[2]
        times.setdefault(key, t)
        if k == "clip": seg_clip(f, s[1], s[2], s[3], s[4], s[5], s[6], size)
        elif k == "cards": seg_cards(f, s[1], s[2], size)
        elif k == "art": seg_art(f, s[2], s[1], size)
        elif k == "runes": seg_runes(f, s[1], size)
        elif k == "black": seg_cards(f, s[1], [], size)
        elif k == "vision": seg_video(f, s[1], s[2], s[3], s[4], s[5], size)
        elif k == "poster": seg_poster(f, poster, s[2], (980, 60, 1640, 320) if size[0] > size[1] else (180, 40, 860, 285), s[2] * 0.45, size)
        EDL.append(f"    -> {out}: {t:6.2f}-{t + d:6.2f} s")
        parts.append(f); t += frames(d) / FPS
    lst = os.path.join(TMP, os.path.basename(out) + "_list.txt")
    open(lst, "w").write("".join(f"file '{p}'\n" for p in parts))
    vid = os.path.join(TMP, os.path.basename(out) + "_video.mp4")
    run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-vf", "scale=out_range=tv,format=yuv420p", "-r", str(FPS), "-c:v", "libx264", "-preset", "medium", "-crf", "17", "-pix_fmt", "yuv420p", "-color_range", "tv", vid])
    total = t
    # the mix
    args, chains = ["ffmpeg", "-y", "-loglevel", "error", "-i", vid], []
    for j, (key, at, off, dur, gain, fin, fout) in enumerate(cues(times)):
        src = source(key); args += ["-i", src]
        dd = dur if dur else max(0.1, float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", src], capture_output=True, text=True).stdout.strip() or 1) - off)
        ch = f"[{j + 1}:a]aformat=sample_rates=48000:channel_layouts=stereo,atrim=start={off}:duration={dd},asetpts=PTS-STARTPTS"
        if fin > 0: ch += f",afade=t=in:st=0:d={fin}"
        if fout > 0: ch += f",afade=t=out:st={max(0, dd - fout):.3f}:d={fout}"
        ch += f",volume={gain}dB,adelay={int(at * 1000)}|{int(at * 1000)}[a{j}]"
        chains.append(ch)
        EDL.append(f"    audio {at:6.2f} s  {key}  ({gain} dB)")
    n = len(chains)
    fc = ";".join(chains) + ";" + "".join(f"[a{j}]" for j in range(n)) + f"amix=inputs={n}:normalize=0:dropout_transition=0,alimiter=limit=0.89,afade=t=out:st={total - 0.8:.3f}:d=0.8[mix]"
    args += ["-filter_complex", fc, "-map", "0:v", "-map", "[mix]", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-ar", "48000", "-ac", "2", "-t", f"{total:.3f}", "-movflags", "+faststart", out]
    run(args)
    print(f"{out}: {total:.1f} s, {len(parts)} shots")
    return total


def main():
    made = []
    if ONLY in ("", "full"):
        EDL.append("== trailer_7_the_observer.mp4 (1920x1080)")
        made.append(build(edit_full(), cues_full, os.path.join(PROMO, "trailer_7_the_observer.mp4"), (W, H), os.path.join(PROMO, "poster_wide.png")))
    if ONLY in ("", "30"):
        EDL.append("== trailer_30s.mp4 (1920x1080)")
        made.append(build(edit_30(), cues_30, os.path.join(PROMO, "trailer_30s.mp4"), (W, H), os.path.join(PROMO, "poster_wide.png")))
    if ONLY in ("", "vertical"):
        EDL.append("== trailer_vertical.mp4 (1080x1920: the full edit, each shot cropped to fill a phone screen, ending on poster_tall.png)")
        e = [s if s[0] != "poster" else ("poster", os.path.join(PROMO, "poster_tall.png"), s[2]) for s in edit_full()]
        made.append(build(e, cues_full, os.path.join(PROMO, "trailer_vertical.mp4"), (1080, 1920), os.path.join(PROMO, "poster_tall.png")))
    # one edit list per cut (a run with --only rewrites only its own): Art/Promo/edl_<cut>.txt
    cur, parts = None, {}
    for l in EDL:
        if l.startswith("== "): cur = l.split()[1].replace(".mp4", "")
        parts.setdefault(cur, []).append(l)
    for k, ls in parts.items(): open(os.path.join(PROMO, f"edl_{k}.txt"), "w", encoding="utf-8").write("\n".join(ls) + "\n")


if __name__ == "__main__":
    main()
