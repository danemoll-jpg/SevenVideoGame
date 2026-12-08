"""QF48 (24): joins each recorded chapter's picture and sound into one MP4 and writes README.txt with each file's length and a
timestamp for every QF48 item, found in marks.txt (what happened when, written by PlaythroughRecorder.cs while it recorded).

Usage (repo root):  python Tools/Video/finish_playthrough.py Builds/Playthrough/rc12 [--keep] [--items=qf51|qf50|qf48]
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

# QF50: the items of Dan's rc11 review (first half), for the rc12 recording
ITEMS_QF50 = [
    ("1", r"main menu: 'Start new game'", "01_", "the main menu on a new save: no Grand Circuit row (it appears only after the credits, see 08_)"),
    ("2", r"RUNE COLLECTED", "04_", "she lifts the tetrahedron off its pedestal and puts it away (the holder stays empty)"),
    ("3", r"LINE s05_04_7", "01_", "after slipping past the Scree guard: \"Come on. Before he turns around.\""),
    ("4", r"SET COURSE \(QF50 4\)", "01_", "end of Chapter 1: \"Set course at the console\" - she walks there and presses X herself"),
    ("5", r"WARP -> ARRIVAL", "01_", "the warp to Venus: only the one main window band, no row of windows above it"),
    ("6", r"BOSS MUSIC \(QF24 18\) wormmaster", "02_", "the Wormmaster fight starts on the Venus race track"),
    ("7", r"LINE VEN_B05_01", "02_", "the guardian's re-worded line about where the bike can go"),
    ("8", r"LINE VEN_C05_00", "02_", "the creature observation area: the re-written VEN_C05 talk"),
    ("9", r"RUNE SIZE", "02_", "the cube in her hands: every rune the same size now (also 01_, 03_, 04_, 05_)"),
    ("10", r"LINE VEN_C12_20", "02_", "the guardian's new VEN_C12_20 (she has the cube with her)"),
    ("11", r"LINE EUR_08_05", "03_", "Panther's new reply to \"I didn't like the accommodation.\""),
    ("12", r"EUROPA ORDER", "03_", "freeing the Scree: the lead-in first (they hear where they are being taken)"),
    ("13", r"EUROPA ORDER", "03_", "she learns breaking the drills destroys the base BEFORE she frees the Scree (the terminal's schematic)"),
    ("14", r"LINE MAR_03_11", "04_", "the worker with the maintenance route: he walks round the water-filter transport"),
    ("15", r"LINE MAR_06_D5", "04_", "Viper's new MAR_06_D5 after she stops his sentries"),
    ("16", r"LINE MAR_07_04", "04_", "7's new MAR_07_04 (no \"your people\")"),
    ("17", r"BOSS viper: fight length", "04_", "end of the Viper fight: the cell is set up beforehand and closes on screen"),
    ("18", r"VIEW PICK \(QF50 18\) ma01", "04_", "the navigation picture ON the console's monitor (no graphics floating over it)"),
    ("19", r"LINE BIA_01_01", "05_", "after the warp to Veyra: no Mars landscape left in the window (look just before this)"),
    ("20", r"PLACE CARD \(QF50 20\)", "08_", "FIN_12 \"Received\": each world's name in a small card, lower left"),
    ("21", r"LINE FIN_05_06", "08_", "the Archive calls her \"Observer\""),
]
# QF51: Dan's items after rc12, for the rc13 recording (order Europa first, the mothership before the asteroid)
ITEMS_QF51 = [
    ("1", r"OBJECTIVE Touch the crystal", "02_", "the objectives call them crystals (\"Touch the crystal\"; also 01_ \"Take the crystal\", 03_ / 04_ \"Go to the crystal\")"),
    ("1", r"LINE FIN_05_05", "08_", "the reveal: the Archive says \"Memory crystals received.\", then \"Observer recognized.\""),
    ("2", r"BIA_02 \(QF51 2\): from here", "05_", "BIA_02: from Nela's welcome to the berth, only exterior shots (the orb leading them, the door, the iris, inside)"),
    ("2", r"BIA_02 \(QF51 2\): her breath", "05_", "the held breath is heard over the saucer edging up to the open iris; \"There. Plenty of room.\" after the shut"),
    ("3", r"PLACE CARD \(QF50 20\)", "08_", "FIN_12 \"Received\": each world's name, now title-card size, at least 2.5 s each"),
    ("4", r"RACE FIELD \(QF51 4\) at the start", "07_", "the story race: only 7 and Duchess on the course (no ghost racer)"),
    ("5", r"LINE BIA_08_03", "05_", "Panther's \"Hmm.\" (was a second \"Mm-hmm.\")"),
    ("5", r"LINE BIA_09_S1", "05_", "the Ratwing fight: each stun call once (S1, S2, S3), never again later or after a retry"),
    ("5", r"LINE BIA_09_09", "05_", "7's \"Ready.\" at the control (was a second \"I see him.\")"),
    ("5", r"LINE AST_08_01", "06_", "Panther's \"You've gone quiet.\" (was a second \"Seven?\")"),
]
# QF61: the new music, for the rc21 recording
ITEMS_QF61 = [
    ("1", r"BOSS MUSIC \(QF24 18\) wormmaster", "02_", "the Wormmaster fight: his own track (venus_wormmaster) starts with the fight and loops until he is pinned (~1:20 later)"),
    ("3", r"CREDITS: credits_theme", "08_", "the credits roll; the music list (with each world's track) is in the text's second half"),
]
ROUNDS = {"qf48": ITEMS, "qf50": ITEMS_QF50, "qf51": ITEMS_QF51, "qf61": ITEMS_QF61}


def seconds(f):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f], capture_output=True, text=True).stdout.strip()
    try: return float(r)
    except ValueError: return 0.0


def clock(s): return "%d:%02d:%02d" % (s // 3600, s % 3600 // 60, s % 60) if s >= 3600 else "%d:%02d" % (s // 60, s % 60)


def main():
    d = sys.argv[1]; keep = "--keep" in sys.argv; out = []
    rnd = next((a[len("--items="):] for a in sys.argv if a.startswith("--items=")), "qf50"); items = ROUNDS[rnd]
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
    L += ["", "WHERE TO LOOK (%s)" % rnd.upper()]
    for item, pat, pre, what in items:
        hit = next((m for m in marks if m[0].startswith(pre) and re.search(pat, m[2])), None)
        L.append("  item %-3s %s  %s" % (item, ("%s.mp4 at %s" % (hit[0], clock(hit[1]))).ljust(40) if hit else "(not found in the recording)".ljust(40), what))
    L += ["", "  Times are where the moment starts (or as close as the log gives). marks.txt lists every line, objective and log entry."]
    open(os.path.join(d, "README.txt"), "w", encoding="utf-8").write("\n".join(L) + "\n"); print("\n".join(L))


if __name__ == "__main__":
    main()
