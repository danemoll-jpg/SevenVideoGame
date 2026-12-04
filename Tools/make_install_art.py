"""QF53 (11) / CLAUDE.md "Install artwork": the Steam / launcher artwork for the main `Seven` folder, made from Dan's illustrated posters
(Art/Promo/poster_tall.png 1024x1536, poster_wide.png 1672x941 - 7 and Panther), never the plain logo (the logo stays the small app icon).

Usage (repo root): python Tools/make_install_art.py
-> Art/Launcher/Install/: Seven-Cover.png (840 square on 7 and Panther, the launcher's own picture), Steam-Grid-Portrait.png 600x900,
   Steam-Grid-Landscape.png 920x430, Steam-Hero.png 1920x620 (no text: the poster's title area filled with its own starfield),
   Steam-Logo.png (the poster's title on transparent), Seven-Icon.png + Seven.ico (the app icon, Art/Launcher's), ARTWORK.txt.
   Also refreshes Art/Launcher/Seven-Cover.png (the launcher window's picture in the starter).
"""
import pathlib, shutil
from PIL import Image, ImageFilter, ImageChops

ROOT = pathlib.Path(__file__).resolve().parents[1]
PROMO = ROOT / "Art/Promo"; LAUNCH = ROOT / "Art/Launcher"; OUT = LAUNCH / "Install"


def fit(im, box, size):
    return im.crop(box).resize(size, Image.LANCZOS)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    tall = Image.open(PROMO / "poster_tall.png").convert("RGB")      # 1024 x 1536
    wide = Image.open(PROMO / "poster_wide.png").convert("RGB")      # 1672 x 941
    W, H = wide.size
    # the cover: square on 7 and Panther (her face, the cat, the seven crystals, the saucer's rim)
    cover = fit(tall, (42, 300, 42 + 940, 300 + 940), (840, 840)); cover.save(OUT / "Seven-Cover.png"); cover.save(LAUNCH / "Seven-Cover.png")
    # the library grid (portrait): the whole tall poster (2:3 exactly)
    tall.resize((600, 900), Image.LANCZOS).save(OUT / "Steam-Grid-Portrait.png")
    # the horizontal capsule (920x430): the wide poster's upper part (faces, title, crystals, saucer)
    ch = int(round(W * 430 / 920)); fit(wide, (0, 0, W, ch), (920, 430)).save(OUT / "Steam-Grid-Landscape.png")
    # the hero (1920x620, no text): the title's corner filled with the poster's own starfield from just below it (flipped, feathered)
    # (the title spans x 0.60-0.97 W, y 0.03-0.34 H; plain starfield with a galaxy at x 0.84-1.0 W, y 0.36-0.66 H)
    x0, y0, x1, y1 = int(W * 0.555), 0, W, int(H * 0.42)          # (the text "THE OBSERVER" sits at y 0.29-0.33 H: covered with margin)
    src = wide.crop((int(W * 0.84), int(H * 0.36), W, int(H * 0.66))).resize((int(W * 0.16), y1), Image.LANCZOS)
    fill = Image.new("RGB", (x1 - x0, y1 - y0))
    for k in range(0, fill.size[0], src.size[0]): fill.paste(src if (k // src.size[0]) % 2 == 0 else src.transpose(Image.FLIP_LEFT_RIGHT), (k, 0))
    feather = 36; mask = Image.new("L", fill.size, 0); mask.paste(255, (feather, 0, fill.size[0], fill.size[1] - feather)); mask = mask.filter(ImageFilter.GaussianBlur(feather / 2))
    clean = wide.copy(); clean.paste(fill, (x0, y0), mask)
    hh = int(round(W * 620 / 1920)); top = int(H * 0.04)
    fit(clean, (0, top, W, top + hh), (1920, 620)).save(OUT / "Steam-Hero.png")
    # the logo: the poster's own title (the 7, its orbit and THE OBSERVER) lifted onto transparency (brightness = opacity)
    tx0, ty0 = int(W * 0.595), int(H * 0.015); t = wide.crop((tx0, ty0, int(W * 0.995), int(H * 0.355)))
    g = t.convert("L"); alpha = g.point(lambda v: 0 if v < 105 else min(255, int((v - 105) * 255 / 120)))
    alpha.paste(0, (0, 0, int(W * 0.665) - tx0, int(H * 0.27) - ty0))   # (a galaxy sits left of the 7, above the text)
    logo = Image.merge("RGBA", (Image.new("L", t.size, 255),) * 3 + (alpha,))
    bbox = alpha.getbbox(); logo = logo.crop(bbox) if bbox else logo
    logo.save(OUT / "Steam-Logo.png")
    # the app icon stays the small "7" (Art/Launcher, made by Tools/make_launcher_art.py)
    for n in ("Seven-Icon.png", "Seven.ico"):
        shutil.copy2(LAUNCH / n, OUT / n)
    (OUT / "ARTWORK.txt").write_text(
        "7: The Observer - artwork for Steam (add SevenLauncher.exe as a non-Steam game) and for the launcher\n"
        "\n"
        "In Steam: right-click the game in the library > Manage > Set custom artwork, or Properties > the icon.\n"
        "  Steam-Grid-Portrait.png   600 x 900    the library grid (portrait capsule)\n"
        "  Steam-Grid-Landscape.png  920 x 430    the horizontal capsule (recent games / Big Picture)\n"
        "  Steam-Hero.png            1920 x 620   the library header behind the title (no text on it)\n"
        "  Steam-Logo.png            transparent  the title shown over the hero\n"
        "  Seven-Icon.png / Seven.ico             the icon (shortcut / Properties > icon)\n"
        "  Seven-Cover.png           840 x 840    the launcher's own picture (it is shown in the launcher window)\n"
        "\n"
        "The launcher keeps these files up to date in this folder with every update.\n", encoding="utf-8")
    for p in sorted(OUT.iterdir()):
        if p.suffix == ".png":
            im = Image.open(p); print(f"{p.name}: {im.size[0]} x {im.size[1]} {im.mode}")
        else:
            print(p.name)


if __name__ == "__main__":
    main()
