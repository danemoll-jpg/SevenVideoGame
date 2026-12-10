"""QF69 (23, Dan): the finale chamber's carved world names (FinaleDirectorQF69.WallName).

Each name is cut into the wall under its vision: inscriptional capitals (Perpetua Titling Light, a carved-stone face), the letters
recessed with a bevel lit from above (the upper wall of each cut in shadow, the lower wall catching the light) and a soft inner
glow. Grey only (R = G = B), the alpha = the letters and their bevels (the real wall shows everywhere else). The game draws them
on a curved strip hugging the chamber wall with a depth-tested, lit material (Seven/CarvedText), so anything in front hides them.

    python Tools/Model/make_wall_names.py
-> Unity/Assets/Resources/Finale/WallNames/wallname_<0..6>.png (+ wallnames.txt: the sizes)
The font file is only read (Windows' own copy); it is never copied into the repo or a build.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Unity", "Assets", "Resources", "Finale", "WallNames")
NAMES = ["THE MOON", "VENUS", "EUROPA", "MARS", "THE ASTEROID", "THE BIAVIAN MOTHERSHIP", "CATTALUS"]
FONTS = [r"C:\Windows\Fonts\PERTILI.TTF", r"C:\Windows\Fonts\PER_____.TTF", r"C:\Windows\Fonts\georgia.ttf"]
SS = 2              # supersampling
H = 176             # texture height (px); the capitals fill CAP of it (FinaleDirectorQF69.CapShare = CAP / H)
CAP = 120
TRACK = 0.16        # letter spacing (share of the cap height)
PAD = 22


def font():
    for f in FONTS:
        if os.path.exists(f):
            return f
    sys.exit("no serif titling font found")


def blur(a, r):
    im = Image.fromarray(np.clip(a * 255.0, 0, 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(r)), dtype=np.float32) / 255.0


def render(text, fpath):
    # size the font so a capital is CAP px tall
    probe = ImageFont.truetype(fpath, 200 * SS)
    bb = probe.getbbox("H")
    size = int(round(200 * SS * (CAP * SS) / max(1, bb[3] - bb[1])))
    f = ImageFont.truetype(fpath, size)
    hb = f.getbbox("H"); top = hb[1]
    track = TRACK * CAP * SS
    widths = []
    for ch in text:
        widths.append(f.getlength(ch) if ch != " " else f.getlength(" ") * 1.3)
    w = int(sum(widths) + track * (len(text) - 1) + 2 * PAD * SS)
    img = Image.new("L", (w, H * SS), 0)
    d = ImageDraw.Draw(img)
    x = PAD * SS; y0 = (H * SS - CAP * SS) / 2 - top
    for ch, cw in zip(text, widths):
        if ch != " ":
            d.text((x, y0), ch, fill=255, font=f)
        x += cw + track
    img = img.resize((w // SS, H), Image.LANCZOS)
    return np.asarray(img, dtype=np.float32) / 255.0


def carve(m):
    # the cut: a soft height field inside the letters; light from above-left on its walls
    h = blur(m, 1.6)
    dy = np.zeros_like(h); dx = np.zeros_like(h)
    dy[1:-1, :] = (h[2:, :] - h[:-2, :]) * 0.5
    dx[:, 1:-1] = (h[:, 2:] - h[:, :-2]) * 0.5
    bevel = -(dy * 0.9 + dx * 0.3) * 3.2           # entering a letter from the top (dy > 0) = the shaded upper wall
    core = np.clip((blur(m, 0.8) - 0.55) * 2.6, 0, 1)
    shade = np.clip(0.34 + bevel + 0.22 * core, 0.04, 0.92)
    alpha = np.clip(blur(m, 1.2) * 1.6, 0, 1)
    return shade, alpha


def main():
    fpath = font()
    os.makedirs(OUT, exist_ok=True)
    lines = [f"font {os.path.basename(fpath)}, height {H} px, capitals {CAP} px (cap share {CAP / H:.3f})"]
    for i, n in enumerate(NAMES):
        m = render(n, fpath)
        s, a = carve(m)
        g = (s * 255).astype(np.uint8); al = (a * 255).astype(np.uint8)
        Image.fromarray(np.dstack([g, g, g, al]), "RGBA").save(os.path.join(OUT, f"wallname_{i}.png"))
        lines.append(f"wallname_{i}.png '{n}': {m.shape[1]} x {m.shape[0]} px (aspect {m.shape[1] / m.shape[0]:.2f})")
        print(lines[-1])
    with open(os.path.join(OUT, "wallnames.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
