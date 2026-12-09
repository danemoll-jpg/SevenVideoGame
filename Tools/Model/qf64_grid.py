"""QF64: draw a Unity-axes metre grid over the export's orthographic previews (side: z forward to the LEFT, y up; top: x across,
z forward DOWN the image) -> Docs/Previews/qf64/export/<name>_side_grid.png / _top_grid.png, for reading rider points.
python Tools/Model/qf64_grid.py [names] [--points] (with --points: the points from qf64_points.json drawn as dots)."""
import json, os, sys
from PIL import Image, ImageDraw
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
EXP = os.path.join(ROOT, "Art", "Export", "qf64"); PREV = os.path.join(ROOT, "Docs", "Previews", "qf64", "export")
args = [a for a in sys.argv[1:] if not a.startswith("--")]; PTS = "--points" in sys.argv
pts = {}
if PTS:
    for it in json.load(open(os.path.join(ROOT, "Tools", "Model", "qf64_points.json")))["items"]: pts.setdefault(it["vehicle"], {})[it["point"]] = it["at"]
for name in sorted(os.listdir(EXP)):
    if args and name not in args: continue
    info = json.load(open(os.path.join(EXP, name, name + "_info.json")))
    for v in info["views"]:
        if v["view"] not in ("side", "top"): continue
        im = Image.open(os.path.join(PREV, f"{name}_{v['view']}.png")).convert("RGB"); W, H = im.size; d = ImageDraw.Draw(im)
        cx, cy, cz = v["center"]; o = v["ortho"]
        # Blender -> Unity: unity z = -blender y, unity y = blender z, unity x = -blender x (FBX import mirrors x)
        if v["view"] == "side":
            def px(uz, uy): return ((-uz - cy) / o + 0.5) * W, (0.5 - (uy - cz) / o) * H
            ra = [(-cy - o / 2, -cy + o / 2), (cz - o / 2, cz + o / 2)]
        else:
            def px(ux, uz): return ((-ux - cx) / o + 0.5) * W, (0.5 - (-uz - cy) / o) * H
            ra = [(-cx - o / 2, -cx + o / 2), (-cy - o / 2, -cy + o / 2)]
        step = 0.25
        import math
        for i in range(math.floor(min(ra[0]) / step), math.ceil(max(ra[0]) / step) + 1):
            a = i * step; x0, _ = px(a, 0) if v["view"] == "side" else px(a, 0)
            col = (200, 0, 0) if abs(a) < 1e-6 else ((90, 90, 90) if i % 4 == 0 else (170, 170, 170))
            d.line([(x0, 0), (x0, H)], fill=col, width=1)
            if i % 2 == 0: d.text((x0 + 2, 2), f"{'z' if v['view']=='side' else 'x'}{a:+.1f}", fill=(0, 0, 160))
        for i in range(math.floor(min(ra[1]) / step), math.ceil(max(ra[1]) / step) + 1):
            a = i * step; _, y0 = px(0, a)
            col = (200, 0, 0) if abs(a) < 1e-6 else ((90, 90, 90) if i % 4 == 0 else (170, 170, 170))
            d.line([(0, y0), (W, y0)], fill=col, width=1)
            if i % 2 == 0: d.text((2, y0 + 2), f"{'y' if v['view']=='side' else 'z'}{a:+.1f}", fill=(0, 0, 160))
        for k, p in (pts.get(name, {}) or {}).items():
            if not isinstance(p, list): continue
            x, y, z = p
            q = px(z, y) if v["view"] == "side" else px(x, z)
            d.ellipse([q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], fill=(255, 0, 255)); d.text((q[0] + 6, q[1] - 6), k, fill=(255, 0, 255))
        d.text((W - 260, H - 16), ("side: forward <- (z+), up (y+)" if v["view"] == "side" else "top: forward = down (z+)"), fill=(0, 0, 0))
        im.save(os.path.join(PREV, f"{name}_{v['view']}_{'pts' if PTS else 'grid'}.png"))
print("ok")
