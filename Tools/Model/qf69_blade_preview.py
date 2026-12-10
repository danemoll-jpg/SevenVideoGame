"""QF69 (19): the arc blade's crescent before / after, drawn offline from the same maths as ChapterSevenBlades.ArcPoint /
ArcConcave / Crescent (length 0.78 m, 64 deg of bend before / 55 deg after, width 6 cm -> 6 mm, the first 8 % narrowed into the fist), beside
Kyle's sketch (Art/Reference/kyle_7_blades_sketch.jpg).

The blade's root space: +z = out of the fist on the thumb side, +y = -fingers (toward her wrist / elbow). With her fists up
behind her head as in the sketch, +z runs out sideways and +y points up. Before QF69 the bend went toward -y (the tip curling
down toward her knuckles, the concave edge leading a slash); now toward +y with the bend gathering toward the tip (angle ~ u^2, 55 deg):
the tip sweeps up and back, the inner edge stays nearly straight out of the fist, and the outer (convex) edge leads a slash.

Usage (repo root): python Tools/Model/qf69_blade_preview.py  -> Docs/Previews/qf69/arc_blades_old_vs_new.png
"""
import math, os
import numpy as np
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from PIL import Image

L, W0, W1 = 0.78, 0.06, 0.006
BOW = 64.0

def arc(sign, pw, bow, n=128):
    pts, p = [], np.zeros(2)          # (z, y)
    b = math.radians(bow)
    for i in range(n):
        s = (i + 0.5) / n; a = b * s ** pw
        pts.append(p.copy()); p = p + np.array([math.cos(a), sign * math.sin(a)]) / n
    pts.append(p.copy())
    return np.array(pts) * L

def ribbon(sign, pw, bow, n=24):
    c = arc(sign, pw, bow)
    up, lo = [], []
    for i in range(n + 1):
        u = i / n; k = min(128, int(u * 128)); p = c[k]
        a = math.radians(bow) * u ** pw
        conc = np.array([-math.sin(a), sign * math.cos(a)])         # (z, y) of the concave side
        w = (W0 + (W1 - W0) * u) * (0.5 + 0.5 * u / 0.08 if u < 0.08 else 1.0)
        up.append(p + conc * w * 0.5); lo.append(p - conc * w * 0.5)
    return np.array(up), np.array(lo), c

def main(root=os.getcwd()):
    out = os.path.join(root, "Docs", "Previews", "qf69"); os.makedirs(out, exist_ok=True)
    fig = plt.figure(figsize=(15, 9), facecolor="black")
    sk = Image.open(os.path.join(root, "Art", "Reference", "kyle_7_blades_sketch.jpg")).convert("L")
    ax0 = fig.add_axes([0.02, 0.52, 0.96, 0.45]); ax0.imshow(sk, cmap="gray"); ax0.axis("off")
    ax0.set_title("Kyle's sketch: long blades out of the fists, a nearly straight inner edge, the tip sweeping up and back", color="white", fontsize=12)
    for j, (title, sign, pw, bow) in enumerate([("BEFORE (QF21-QF68): even 64 deg arc toward the knuckles - the tip curls DOWN", -1, 1.0, 64.0),
                                           ("AFTER (QF69): straight out of the fist, 55 deg gathered at the tip - the tip sweeps UP", 1, 2.0, 55.0)]):
        ax = fig.add_axes([0.04 + j * 0.49, 0.04, 0.45, 0.42], facecolor="black")
        up, lo, c = ribbon(sign, pw, bow)
        for side in (-1, 1):          # both hands, mirrored, as in the sketch (fists in the middle)
            poly = np.vstack([up, lo[::-1]]) * np.array([side, 1]) + np.array([side * 0.12, 0])
            ax.fill(poly[:, 0], poly[:, 1], color="white", alpha=0.95)
            ax.add_patch(plt.Circle((side * 0.08, 0), 0.05, color="#777777"))    # her fist
            # the cutting (convex) edge: dashed, and the direction a slash moves (knuckles first = -y here)
            outer = lo * np.array([side, 1]) + np.array([side * 0.12, 0])
            ax.plot(outer[:, 0], outer[:, 1], "--", color="#aaaaaa", lw=1)
        ax.annotate("", xy=(0.55, -0.22), xytext=(0.55, -0.08), arrowprops=dict(arrowstyle="->", color="#cccccc"))
        ax.text(0.58, -0.17, "a slash moves this way\n(knuckles first)", color="#cccccc", fontsize=9)
        lead = "outer (convex) edge leads" if sign > 0 else "inner (concave) edge leads"
        ax.text(-0.95, -0.47, f"dashed = the convex edge; {lead}", color="#cccccc", fontsize=9)
        ax.set_xlim(-1.0, 1.0); ax.set_ylim(-0.5, 0.45); ax.set_aspect("equal"); ax.axis("off")
        ax.set_title(title, color="white", fontsize=11)
    p = os.path.join(out, "arc_blades_old_vs_new.png")
    fig.savefig(p, dpi=110, facecolor="black"); print("wrote", p)
    # the numbers: the tip's rise and the inner edge's straightness over the first half
    for name, sign, pw, bow in (("before", -1, 1.0, 64.0), ("after", 1, 2.0, 55.0)):
        c = arc(sign, pw, bow)
        half = c[:65]; dev = np.abs(half[:, 1]).max()
        print(f"{name}: tip at {c[-1][0]:.2f} m out, {c[-1][1]:+.2f} m (+ = up in the sketch pose); centreline off straight over the first half {dev * 100:.1f} cm")

if __name__ == "__main__":
    main()
