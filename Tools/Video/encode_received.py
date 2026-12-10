"""QF69 (28): FIN_12's moving "Received" shots - a check run's raw frames -> the game's clips.

Usage (repo root): python Tools/Video/encode_received.py <capture dir> [<capture dir> ...]
  <dir>/received/<name>/f0001.jpg ... + clip.json  -> Art/Video/received/<name>.mp4 (h264, 1920x1080, 30 fps, grayscale, no sound)
Build everything copies them to Unity/Assets/Video/received/ and converts them to VP8 WebM (FinaleDirector.ReceivedClips).
A clip is installed only when 7 / Panther / the bike / the saucer were never in frame (clip.json "us_in_frame" 0) and it is 4-6 s long
(longer recordings are trimmed to 5.5 s; shorter than 3.5 s are refused). Art/Video/received/received_clips.json lists each installed clip's source.
"""
import glob, json, os, shutil, subprocess, sys

ROOT = os.getcwd()
OUT = os.path.join(ROOT, "Art", "Video", "received")
FPS = 30
MIN_S, MAX_S = 3.5, 6.0


def ffmpeg():
    p = shutil.which("ffmpeg")
    if p: return p
    wg = os.path.join(os.environ.get("LOCALAPPDATA", ""), "Microsoft", "WinGet", "Packages")
    for f in glob.glob(os.path.join(wg, "**", "ffmpeg.exe"), recursive=True): return f
    sys.exit("ffmpeg not found")


def main():
    if len(sys.argv) < 2: sys.exit(__doc__)
    ff = ffmpeg(); os.makedirs(OUT, exist_ok=True)
    idx_path = os.path.join(OUT, "received_clips.json")
    idx = json.load(open(idx_path, encoding="utf-8")) if os.path.exists(idx_path) else {}
    bad = 0
    for d in sys.argv[1:]:
        for clip in sorted(glob.glob(os.path.join(d, "received", "rec_*"))):
            name = os.path.basename(clip)
            frames = sorted(glob.glob(os.path.join(clip, "f*.jpg")))
            info_p = os.path.join(clip, "clip.json")
            info = json.load(open(info_p, encoding="utf-8")) if os.path.exists(info_p) else None
            if info is None: print(f"{name}: no clip.json - NOT installed"); bad += 1; continue
            if info.get("us_in_frame", 1) != 0: print(f"{name}: 7 / Panther / bike / saucer in frame ({info['us_in_frame']}) - NOT installed"); bad += 1; continue
            secs = len(frames) / FPS
            if secs < MIN_S: print(f"{name}: only {secs:.1f} s ({len(frames)} frames) - NOT installed"); bad += 1; continue
            dst = os.path.join(OUT, name + ".mp4")
            args = [ff, "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(clip, "f%04d.jpg")]
            if secs > MAX_S: args += ["-t", "5.5"]
            args += ["-vf", "scale=1920:1080,format=gray,format=yuv420p", "-an", "-c:v", "libx264", "-preset", "slow", "-crf", "17",
                     "-movflags", "+faststart", dst]
            subprocess.run(args, check=True)
            info["seconds"] = round(min(secs, 5.5) if secs > MAX_S else secs, 2)
            idx[name] = info
            print(f"{name}: {len(frames)} frames ({secs:.1f} s) -> {os.path.relpath(dst, ROOT)}  [{info.get('source', '')}]")
    json.dump(idx, open(idx_path, "w", encoding="utf-8"), indent=1)
    want = ["rec_1_venus", "rec_2_mars", "rec_3_europa", "rec_4_asteroid", "rec_5_mothership", "rec_6_cattalus", "rec_7_cattalus_meadow"]
    have = [n for n in want if os.path.exists(os.path.join(OUT, n + ".mp4"))]
    print(f"RECEIVED CLIPS: {len(have)} / 7 in Art/Video/received" + ("" if len(have) == 7 else " - missing " + ", ".join(n for n in want if n not in have)))
    sys.exit(1 if bad else 0)


main()
