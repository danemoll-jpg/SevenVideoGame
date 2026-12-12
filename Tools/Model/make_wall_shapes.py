"""QF73 (4, Dan): the seven shapes carved on the old passage wall at the finale's junction (FIN_03_07: "There are shapes carved on the
walls. Nobody here can read them."). Each is the real solid (RecordSet's order), seen from a little above, cut into the stone as lines
inside a worn ring; the same carving look as the chamber's names (make_wall_names.carve). Grey only, alpha = the cut.

    python Tools/Model/make_wall_shapes.py
-> Unity/Assets/Resources/Finale/WallShapes/seven_shapes.png
"""
import itertools
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from make_wall_names import ROOT, carve

OUT = os.path.join(ROOT, "Unity", "Assets", "Resources", "Finale", "WallShapes")
S, SS = 340, 3                      # one shape's cell (px), supersampling
P = (1 + 5 ** 0.5) / 2


def norm(v):
    v = np.array(v, float)
    return v / np.linalg.norm(v, axis=1).max()


def cyc(a):
    return [tuple(np.roll(a, k)) for k in range(3)]


def solids():
    sg = (-1, 1)
    cube = list(itertools.product(sg, sg, sg))
    ico = [q for a in sg for b in sg for q in cyc((0, a, b * P))]
    dod = cube + [q for a in sg for b in sg for q in cyc((0, a / P, b * P))]
    tet = [(0, 1, 0)] + [(math.cos(t) * 8 ** 0.5 / 3, -1 / 3, math.sin(t) * 8 ** 0.5 / 3) for t in (0.5, 0.5 + 2 * math.pi / 3, 0.5 + 4 * math.pi / 3)]
    cubo = [q for a in sg for b in sg for q in cyc((a, b, 0))]
    octa = [q for a in sg for q in cyc((a, 0, 0))]
    return [dod, cube, ico, tet, cubo, octa, None]


def rot(ax, ay):
    cx, sx, cy, sy = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay)
    return np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])


ROT = [(0.35, 0.3), (0.5, 0.62), (0.25, 0.2), (0.35, 0.25), (0.4, 0.35), (0.35, 0.4), (0, 0)]


def draw(i, pts):
    n = S * SS
    im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im); c = n / 2; R = n * 0.45; r = n * 0.33
    d.ellipse([c - R, c - R, c + R, c + R], outline=200, width=5 * SS)
    w = 8 * SS
    if pts is None:
        d.ellipse([c - r, c - r, c + r, c + r], outline=255, width=w)
        for k, f in enumerate((0.36, 0.72)):                     # its great circles
            d.ellipse([c - r * f, c - r, c + r * f, c + r], outline=210, width=5 * SS)
        d.ellipse([c - r, c - r * 0.3, c + r, c + r * 0.3], outline=210, width=5 * SS)
        return im
    v = norm(pts) @ rot(*ROT[i]).T
    dist = np.linalg.norm(v[:, None] - v[None], axis=2)
    e = np.min(dist[dist > 1e-6])
    edges = [(a, b) for a in range(len(v)) for b in range(a) if abs(dist[a, b] - e) < 1e-3]
    q = [(c + r * p[0] * 1.08, c - r * p[1] * 1.08) for p in v]
    # faces: planes through three vertices with every vertex on one side; an edge of a face toward the viewer is seen
    seen = set()
    for a, b, k in itertools.combinations(range(len(v)), 3):
        nn = np.cross(v[b] - v[a], v[k] - v[a])
        if np.linalg.norm(nn) < 1e-6:
            continue
        s = (v - v[a]) @ nn
        if s.max() > 1e-6 and s.min() < -1e-6:
            continue
        if s.max() > 1e-6:
            nn, s = -nn, -s
        if nn[2] <= 1e-6:
            continue
        on = [t for t in range(len(v)) if abs(s[t]) < 1e-6]
        for ed in edges:
            if ed[0] in on and ed[1] in on:
                seen.add(ed)
    for a, b in edges:
        if (a, b) not in seen:
            d.line([q[a], q[b]], fill=90, width=3 * SS)
    for a, b in seen:
        d.line([q[a], q[b]], fill=255, width=w)
        for p in (a, b):
            d.ellipse([q[p][0] - w / 2, q[p][1] - w / 2, q[p][0] + w / 2, q[p][1] + w / 2], fill=255)
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    ms = [np.asarray(draw(i, p).resize((S, S), Image.LANCZOS), np.float32) / 255 for i, p in enumerate(solids())]
    m = np.concatenate(ms, axis=1)
    s, a = carve(m)
    rng = np.random.default_rng(7)                                # worn: the cut shallower in patches
    n = Image.fromarray((rng.random((S // 10, S * 7 // 10)) * 255).astype(np.uint8)).resize((S * 7, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(9))
    n = np.asarray(n, np.float32); n = (n - n.min()) / (n.max() - n.min())
    a = a * np.clip(0.62 + 0.6 * n, 0, 1)
    g = (s * 255).astype(np.uint8)
    Image.fromarray(np.dstack([g, g, g, (np.clip(a, 0, 1) * 255).astype(np.uint8)]), "RGBA").save(os.path.join(OUT, "seven_shapes.png"))
    print("seven_shapes.png", m.shape)


if __name__ == "__main__":
    main()
