"""QF64: contact sheets of the Meshy turntables (Tools/Blender/qf64_turntables.py) for Dan.
python Tools/Model/qf64_sheets.py -> Docs/Previews/qf64/<name>/<name>_sheet.png (Dan's reference + the 8 angles)
                                   + Docs/Previews/qf64/qf64_contact_sheet.png (every model: reference, two angles, beside its rider)."""
import os
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
D = os.path.join(ROOT, "Docs", "Previews", "qf64"); REF = os.path.join(ROOT, "Art", "Reference", "vehicles")
ORDER = ["tunneler_rig", "scree_bike", "viper_bike", "nela_skimmer", "ratwing_jet", "panther_pod", "wormmaster_sled", "mars_tandem",
         "elarim_glider", "cetacean_aquarium", "machinist_rig", "venus_flyer"]
TITLE = {"tunneler_rig": "Tunneler - drill rig", "scree_bike": "a Scree - four-handled bike", "viper_bike": "Viper - warlord bike",
         "nela_skimmer": "Nela - skimmer", "ratwing_jet": "Ratwing - smuggler's jet", "panther_pod": "Panther - cat-bed pod",
         "wormmaster_sled": "the Wormmaster - sled", "mars_tandem": "the Bridge Crew - tandem", "elarim_glider": "an Elarim - garden glider",
         "cetacean_aquarium": "a young Cetacean - hover aquarium", "machinist_rig": "the Machinist - repair rig", "venus_flyer": "the Venus flyer (creature)"}


def font(n):
    for f in ("arialbd.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try: return ImageFont.truetype(f, n)
        except OSError: pass
    return ImageFont.load_default()


def grey(im): return ImageOps.grayscale(im.convert("RGB")).convert("RGB")


def fit(im, w, h):
    im = im.copy(); im.thumbnail((w, h)); c = Image.new("RGB", (w, h), (40, 40, 40)); c.paste(im, ((w - im.width) // 2, (h - im.height) // 2)); return c


def main():
    W, H = 384, 256; f1, f2 = font(22), font(15)
    rows = []
    for n in ORDER:
        d = os.path.join(D, n)
        tts = [os.path.join(d, f"{n}_tt_{i:02d}.png") for i in range(8)]
        if not all(os.path.exists(t) for t in tts): print("missing turntable", n); continue
        ref = fit(grey(Image.open(os.path.join(REF, n + ".png"))), W, H)
        ims = [fit(Image.open(t).convert("RGB"), W, H) for t in tts]
        sizes = open(os.path.join(d, n + "_sizes.txt")).read().strip().splitlines()
        # the model's own sheet: reference + 8 angles (3 x 3)
        sh = Image.new("RGB", (W * 3, H * 3 + 70), (24, 24, 24)); dr = ImageDraw.Draw(sh)
        for k, im in enumerate([ref] + ims):
            sh.paste(im, ((k % 3) * W, 70 + (k // 3) * H))
        dr.text((10, 8), TITLE[n] + "   (top left: Dan's reference; then every 45 degrees, beside " + sizes[-1].replace("beside: ", "") + ")", fill=(235, 235, 235), font=f1)
        dr.text((10, 40), sizes[0], fill=(190, 190, 190), font=f2)
        sh.save(os.path.join(d, n + "_sheet.png"))
        rows.append((n, ref, ims[1], ims[5], sizes))
    # the contact sheet: one row per model - reference, front three-quarter, back three-quarter
    lab = 300; cw, chh = 256, 171
    cs = Image.new("RGB", (lab + cw * 3, len(rows) * chh + 60), (24, 24, 24)); dr = ImageDraw.Draw(cs)
    dr.text((10, 14), "QF64 - Meshy models, greyscale, beside their riders (for approval)", fill=(240, 240, 240), font=f1)
    for r, (n, ref, a, b, sizes) in enumerate(rows):
        y = 60 + r * chh
        for k, im in enumerate((ref, a, b)): cs.paste(fit(im, cw, chh), (lab + k * cw, y))
        dr.text((10, y + 10), TITLE[n], fill=(235, 235, 235), font=f2)
        dim = sizes[0].split("vehicle ")[1].split(" (")[0] if "vehicle " in sizes[0] else ""
        dr.text((10, y + 34), dim, fill=(170, 170, 170), font=f2)
        dr.text((10, y + 56), sizes[-1].replace("beside: ", "rider: "), fill=(170, 170, 170), font=f2)
    cs.save(os.path.join(D, "qf64_contact_sheet.png")); print("sheets:", len(rows))


if __name__ == "__main__":
    main()
