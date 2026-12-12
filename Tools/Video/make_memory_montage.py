"""QF34 (2): the memories of Panther as ONE flowing film - every shot 7 and Panther together, story order, soft dissolves.

Usage (repo root): python Tools/Video/make_memory_montage.py
  in : Art/Video/memory_clips/mem_NN_*.mp4 (Tools/Run-MemoryCaptures.ps1 + encode_memclips.py: the memory camera's two-shots, Panther
       visible in every frame) + the closing moment from Dan's meadow film (Art/Video/cattalus_meadow.mp4, 66.5-71.5 s: her sitting
       against him in the grass)
  out: Art/Video/panther_memories_code.mp4 (1920x1044, 25 fps, grayscale, silent) - played in the ending when Dan's own edit
       (Art/Video/panther_memories.mp4) is not there. Each shot SHOT s (its middle part), DISSOLVE s soft dissolves; ~45-60 s total;
       a drifting foggy border + a slight glow mark them as memories (the centre clear).
  QF72 (3, Dan: "all the memories of Panther should have the dreamlike memory blur, not just some"): the old mist was screen-blended over
       the whole film, so on bright shots it vanished and those read as plain game footage. Now EVERY shot (the meadow too) gets the same
       treatment before the dissolves: the edges blurred (a radial mask: centre sharp, edges soft), a glow at the edges, a gentle bloom,
       a slight softness and haze overall; DISSOLVE 1.0 s. Writes Docs/Previews/qf72/memory_reel_contact.png (one frame of every shot)
       + memory_reel_shots.txt (each shot's start in the film).
"""
import glob, os, shutil, subprocess, sys

ROOT = os.getcwd()
CLIPS = os.path.join(ROOT, "Art", "Video", "memory_clips")
OUT = os.environ.get("MEMREEL_OUT") or os.path.join(ROOT, "Art", "Video", "panther_memories_code.mp4")
SHOT, DISSOLVE = 4.8, 1.0
W, H = 1920, 1044
PREV = os.path.join(ROOT, "Docs", "Previews", "qf72")
MEADOW = (os.path.join(ROOT, "Art", "Video", "cattalus_meadow.mp4"), 66.5, 5.0)
# QF72 (4): shots left out of the reel by eye - the streets: the two-shot camera walks in on her, her head is cut off by the frame's top
# for most of the clip (montage rule: nobody cut off)
PREFER = {}
SKIP = {"mem_12_the_cattalus_streets"}


def ff(name):
    p = shutil.which(name)
    if p: return p
    wg = os.path.join(os.environ.get("LOCALAPPDATA", ""), "Microsoft", "WinGet", "Packages")
    for f in glob.glob(os.path.join(wg, "**", name + ".exe"), recursive=True): return f
    sys.exit(name + " not found")


def dur(fp, path):
    return float(subprocess.run([fp, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path], capture_output=True, text=True).stdout.strip())


def main():
    fm, fp = ff("ffmpeg"), ff("ffprobe")
    shots = []
    report = []
    for c in sorted(glob.glob(os.path.join(CLIPS, "mem_*.mp4"))):
        d = dur(fp, c); want = min(SHOT, d); s = max(0.0, (d - want) / 2.0)
        bv = os.path.splitext(c)[0] + ".both.txt"
        if os.path.exists(bv):
            # the stretch of the clip where 7 AND Panther are both in view for the most frames (all of them, ideally)
            v = open(bv).read().strip()
            for w in (want, 4.2, 3.6):                      # a shorter shot when only a shorter stretch has both of them in view
                w = min(w, want); n = int(round(w * 25)); best, bi = -1, 0
                for i in range(0, max(1, len(v) - n + 1)):
                    k = v[i:i + n].count("1")
                    if k > best: best, bi = k, i
                if best >= n * 0.96: break
            want = n / 25.0; s = bi / 25.0; report.append(f"{os.path.basename(c)[:-4]} {best}/{n}")
            if best < n * 0.96: report[-1] += " DROPPED (7 and Panther must both be in every shot)"; continue
        nm = os.path.basename(c)[:-4]
        if nm in SKIP: report[-1] += " DROPPED (her head cut off by the frame - looked at in QF72)"; continue
        if nm in PREFER: s, want = PREFER[nm]; report[-1] += f" (from {s:.1f} s: she is whole in the frame there)"
        shots.append((c, s, want))
    if os.path.exists(MEADOW[0]): shots.append(MEADOW)
    if len(shots) < 2: sys.exit("not enough clips")
    # QF72 (3): the memory look's two still layers - the edge mask (0 in the clear centre .. 1 at the edges) and the edge glow
    os.makedirs(PREV, exist_ok=True)
    tmp = os.path.join(os.environ.get("TEMP", ROOT), "seven_memreel"); os.makedirs(tmp, exist_ok=True)
    import numpy as np
    from PIL import Image
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    r = np.hypot((xx / W - 0.5) * 2.0, (yy / H - 0.5) * 2.0 * 0.92)
    m = np.clip((r - 0.42) / 0.62, 0, 1); m = m * m * (3 - 2 * m)
    Image.fromarray((m * 255).astype(np.uint8), "L").save(os.path.join(tmp, "mask.png"))
    Image.fromarray((m * 92).astype(np.uint8), "L").save(os.path.join(tmp, "glow.png"))
    args = [fm, "-y", "-loglevel", "error"]
    for c, s, d in shots: args += ["-ss", f"{s:.2f}", "-t", f"{d:.2f}", "-i", c]
    nI = len(shots)
    args += ["-loop", "1", "-framerate", "25", "-i", os.path.join(tmp, "mask.png"), "-loop", "1", "-framerate", "25", "-i", os.path.join(tmp, "glow.png")]
    parts = [f"[{nI}:v]format=gray,split={nI}" + "".join(f"[mk{i}]" for i in range(nI)), f"[{nI + 1}:v]format=gray,split={nI}" + "".join(f"[gl{i}]" for i in range(nI))]
    for i, (c, s, d) in enumerate(shots):
        grade = ",eq=contrast=1.35:brightness=0.06:gamma=1.15" if "escape" in os.path.basename(c) else ""   # the prison corridor read as one dark tone
        parts.append(f"[{i}:v]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},fps=25{grade},format=gray,setpts=PTS-STARTPTS,split=3[a{i}][b{i}][c{i}]")
        parts.append(f"[b{i}]gblur=sigma=18[bl{i}];[a{i}][bl{i}][mk{i}]maskedmerge[vm{i}]")              # the edges blurred, the centre clear
        parts.append(f"[c{i}]gblur=sigma=26[bb{i}];[vm{i}][bb{i}]blend=all_mode=screen:all_opacity=0.24[vb{i}]")  # a gentle bloom
        parts.append(f"[vb{i}][gl{i}]blend=all_mode=screen:shortest=1[vg{i}]")                             # the glowing edges
        parts.append(f"[vg{i}]gblur=sigma=1.1,eq=contrast=0.9:brightness=0.025,trim=duration={d:.2f},setpts=PTS-STARTPTS[v{i}]")   # soft overall, a little haze
    cur, t = "v0", shots[0][2]; starts = [0.0]
    for i in range(1, len(shots)):
        off = t - DISSOLVE
        parts.append(f"[{cur}][v{i}]xfade=transition=fade:duration={DISSOLVE}:offset={off:.2f}[x{i}]")
        cur = f"x{i}"; t = off + shots[i][2]; starts.append(off)
    parts.append(f"[{cur}]format=yuv420p,fade=t=in:st=0:d=0.8,fade=t=out:st={t - 1.0:.2f}:d=1.0[out]")
    args += ["-filter_complex", ";".join(parts), "-map", "[out]", "-an", "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-movflags", "+faststart", "-t", f"{t:.2f}", OUT]
    subprocess.run(args, check=True)
    # the contact sheet: one frame from the middle of every shot (clear of the dissolves)
    names = [os.path.splitext(os.path.basename(c))[0] if c != MEADOW[0] else "meadow (Dan's film, 66.5 s)" for c, _, _ in shots]
    thumbs = []
    with open(os.path.join(PREV, "memory_reel_shots.txt"), "w") as fh:
        for i, (c, s, d) in enumerate(shots):
            at = starts[i] + d * 0.5; fh.write(f"{i + 1:2d}  {at - d * 0.5:6.2f} s  {names[i]}  (source {os.path.basename(c)} from {s:.2f} s, {d:.2f} s)\n")
            fpng = os.path.join(tmp, f"t{i:02d}.png")
            subprocess.run([fm, "-y", "-loglevel", "error", "-ss", f"{at:.2f}", "-i", OUT, "-frames:v", "1", "-vf", "scale=480:-1", fpng], check=True)
            thumbs.append(fpng)
    from PIL import ImageDraw
    cols = 4; rows = (len(thumbs) + cols - 1) // cols; tw, th = 480, int(480 * H / W)
    sheet = Image.new("L", (cols * tw, rows * (th + 24)), 0); dr = ImageDraw.Draw(sheet)
    for i, fpng in enumerate(thumbs):
        im = Image.open(fpng).convert("L"); x, y = (i % cols) * tw, (i // cols) * (th + 24)
        sheet.paste(im, (x, y)); dr.text((x + 6, y + th + 5), f"{i + 1}. {names[i]}", fill=230)
    sheet.save(os.path.join(PREV, "memory_reel_contact.png"))
    print("both in view (frames of each shot): " + ", ".join(report))
    print(f"{len(shots)} shots ({', '.join(os.path.splitext(os.path.basename(c))[0] for c, _, _ in shots)}) -> {os.path.relpath(OUT, ROOT)}, {dur(fp, OUT):.1f} s")


if __name__ == "__main__":
    main()
