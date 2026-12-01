"""QF48 (24): joins each recorded chapter's picture and sound into one MP4 and writes README.txt with each file's length and a
timestamp for every QF48 item, found in marks.txt (what happened when, written by PlaythroughRecorder.cs while it recorded).

Usage (repo root):  python Tools/Video/finish_playthrough.py Builds/Playthrough/rc11 [--keep]
"""
import glob, os, re, subprocess, sys

# item, what to look for in marks.txt (regular expression), which file it must be in ('' = any), what Dan sees there
ITEMS = [
    ("1", r"menu|MENU", "01_", "the main menu (no save: Start new game only)"),
    ("2", r"LINE s10_03_cat", "01_", "Panther: \"I just got you out of a cell...\""),
    ("3", r"LINE s10_05_cat|QF48 3", "01_", "the first meal (the bites start ~20 s earlier; another comes after \"Yes.\")"),
    ("4", r"LINE VEN_B01_19", "02_", "the bike on Venus: nothing on its underside"),
    ("5", r"LINE VEN_C03_01", "02_", "the guardian's cape; C04 has the attendant"),
    ("6", r"LINE VEN_C06_P0$", "02_", "the three control devices explained; then the fight"),
    ("7", r"LINE EUR_03_09", "03_", "the cut aboard the saucer while she rides"),
    ("8", r"OBJECTIVE Explore beneath the ice|GUIDE", "03_", "the still guide orbs (every chapter; here under the ice)"),
    ("9", r"LINE EUR_04_01", "03_", "the Keeper's voice"),
    ("10", r"LINE MAR_07_P0$", "04_", "the three pylons explained; the platform drops a step with each"),
    ("11", r"BIKE EXIT", "03_", "the bike flies itself aboard (the entry is written as the hull closes: look ~12 s earlier)"),
    ("12", r"LINE BIA_02_11", "05_", "\"There. Plenty of room.\" (the held breath ~8 s earlier)"),
    ("13", r"LINE BIA_05_11", "05_", "the ear twitch"),
    ("14", r"ON THE BIKE \(QF48 14\)", "05_", "back on the bike after the rune"),
    ("15", r"CHOICE SHOT \(QF48 15\)", "05_", "choosing the asteroid after the mothership"),
    ("15", r"CHOICE SHOT \(QF48 15\)", "06_", "choosing Cattalus after the asteroid"),
    ("16", r"BOSS machinist: the fight begins", "06_", "the Machinist's fight"),
    ("17", r"LINE AST_09_11", "06_", "\"Start there.\", then she takes the rune, once"),
    ("18", r"CAT-A-TRON|LINE CAT_03_01", "07_", "the Cat-a-tron's ads (from here to the race ad)"),
    ("19", r"LINE CAT_03_01", "07_", "Juniper, from her eye level; Duchess: the line before the race"),
    ("20", r"LINE CAT_09_P2", "07_", "she lifts the trophy, carries it, sets it down"),
    ("21", r"LINE CAT_10_04", "07_", "the meadow (the vision is a few minutes earlier): no ads, no meows"),
    ("22", r"CREDITS: credits_theme", "08_", "the credits roll (the commercials' credit)"),
    ("23", r"credits art \(QF48 23\).*tunneler", "08_", "Kyle's pieces shown whole (here Tunneler)"),
]


def seconds(f):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f], capture_output=True, text=True).stdout.strip()
    try: return float(r)
    except ValueError: return 0.0


def clock(s): return "%d:%02d:%02d" % (s // 3600, s % 3600 // 60, s % 60) if s >= 3600 else "%d:%02d" % (s // 60, s % 60)


def main():
    d = sys.argv[1]; keep = "--keep" in sys.argv; out = []
    for v in sorted(glob.glob(os.path.join(d, "*_video.mp4"))):
        name = os.path.basename(v)[:-len("_video.mp4")]; wav = os.path.join(d, name + ".wav"); mp4 = os.path.join(d, name + ".mp4")
        cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", v] + (["-i", wav] if os.path.exists(wav) else []) + ["-c:v", "copy"] + (["-c:a", "aac", "-b:a", "192k"] if os.path.exists(wav) else []) + ["-movflags", "+faststart", mp4]
        if subprocess.run(cmd).returncode: out.append((name, None)); print("FAILED", name); continue
        sv, sa = seconds(v), seconds(wav) if os.path.exists(wav) else 0.0
        out.append((name, seconds(mp4))); print("%s: picture %.1f s, sound %.1f s -> %s" % (name, sv, sa, mp4))
        if not keep and abs(sv - sa) < 2.0:
            os.remove(v); os.remove(wav)
    marks = []
    p = os.path.join(d, "marks.txt")
    if os.path.exists(p):
        for l in open(p, encoding="utf-8", errors="replace"):
            q = l.rstrip("\n").split("\t")
            if len(q) == 3: m, s = q[1].split(":"); marks.append((q[0], int(m) * 60 + float(s), q[2]))
    L = ["7: The Observer - the whole game, recorded on the published build", "",
         "One file per chapter. The game played through the virtual gamepad from a new save, nothing skipped, at real game speed,",
         "with the game's own sound. The order: Venus, Europa, Mars, the mothership, the asteroid, Cattalus, the finale.", "", "FILES"]
    for n, s in out: L.append("  %-28s %s" % (n + ".mp4", clock(s) if s else "RECORDING FAILED"))
    L += ["", "WHERE TO LOOK (QF48)"]
    for item, pat, pre, what in ITEMS:
        hit = next((m for m in marks if m[0].startswith(pre) and re.search(pat, m[2])), None)
        L.append("  item %-3s %s  %s" % (item, ("%s.mp4 at %s" % (hit[0], clock(hit[1]))).ljust(40) if hit else "(not found in the recording)".ljust(40), what))
    L += ["", "  Times are where the moment starts (or as close as the log gives). marks.txt lists every line, objective and log entry."]
    open(os.path.join(d, "README.txt"), "w", encoding="utf-8").write("\n".join(L) + "\n"); print("\n".join(L))


if __name__ == "__main__":
    main()
