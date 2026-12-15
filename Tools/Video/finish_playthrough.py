"""QF48 (24): joins each recorded chapter's picture and sound into one MP4 and writes README.txt with each file's length and a
timestamp for every QF48 item, found in marks.txt (what happened when, written by PlaythroughRecorder.cs while it recorded).

Usage (repo root):  python Tools/Video/finish_playthrough.py Builds/Playthrough/rc12 [--keep] [--items=qf51|qf50|qf48]
source.txt in the folder (optional; "<file name>\t<where it comes from>" per line): which chapters are new and which are reused from which rc.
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
# QF63: the story sweep applied + Dan's decisions + Kyle's credits notes, for the rc22 recording (any file: the ids are unique)
ITEMS_QF63 = [
    ('4', r'LINE s10_05_cat', "", 'Panther: "Eat something. You\'ve been staring at that longer than you\'ve been chewing." (the galley)'),
    ('4', r'LINE s10_12_cat', "", '"So that\'s how you knew." (was "Useful.")'),
    ('4', r'LINE s10_29_7', "", 'the galley\'s new order: "We could ask them." -> "Us?" ... "Maybe they can explain what I saw." later'),
    ('4', r'IMPOUND ALARM', "", 'the clamps release: a klaxon and two Scree on the terrace, so "Get aboard!" has a reason'),
    ('4', r'LINE VEN_B01_14', "", '"You got into that prison through a gap I couldn\'t fit my arm through." (B01_05 cut)'),
    ('4', r'PANTHER ABOARD', "", 'Panther pads into the beam, shrinking, and goes aboard on screen'),
    ('4', r'LINE VEN_B02_02', "", '"Only through you, and you keep looking at the road."'),
    ('4', r'LINE VEN_B05_03', "", '"After that, follow the call. It will lead you to him."'),
    ('4', r'LINE VEN_B06_01', "", 'B06 "How\'s the garden?" exchange, now over the quiet court after the fight'),
    ('1', r'LINE VEN_C08_05', "", 'the guardian: "The crystal is still waiting for you. Go to it."'),
    ('4', r'C10 \(QF63', "", 'C10: his offer first, then his nod, then she lifts the cube out'),
    ('4', r'C12 \(QF63', "", 'C12: both crystals in her hands for "These came from different worlds."'),
    ('1', r'LINE VEN_C11_02', "", '"The Moon\'s crystal. Venus has its own." + C11_04 / 09 / 10 (the debrief)'),
    ('4', r'LINE VEN_C13_21', "", '"That\'s not an answer." (was a second "Fair point.")'),
    ('4', r'LINE EUR_01_04', "", '"Curious enough to let you find out."'),
    ('4', r'LINE EUR_03_01', "", '"Oh..." etc. now over the huge Cetacean passing under the bike'),
    ('4', r'LINE EUR_07_03', "", '"The keeper\'s tunnel comes out right beside them."'),
    ('4', r'LINE EUR_09_S1', "", '"Then you\'ll want to know who\'s in it."'),
    ('4', r'LINE EUR_09_T1', "", 'Scree worker: the transports, the lift (sets up the objective)'),
    ('4', r'LINE EUR_09_T2', "", 'Scree worker: the charges (sets up the devices objective)'),
    ('4', r'LINE EUR_13_09', "", '"Listen." now between the call and its answer'),
    ('4', r'LINE EUR_17_06', "", '"That sound I know."'),
    ('1', r'LINE MAR_03_09', "", '"He noticed the crystals."'),
    ('4', r'LINE MAR_05_10', "", 'the caretaker offers the far control + 7 "I\'ll find someone."'),
    ('4', r'LINE MAR_06_H1', "", '"The caretaker\'s at the far control."'),
    ('4', r'LINE MAR_06_D6', "", 'Viper: "Enjoy it. Bridges can be closed again."'),
    ('4', r'LINE MAR_07_P1', "", '"...If he ends up under it, it\'ll hold him."'),
    ('4', r'LINE MAR_12_02b', "", '"About who took it from whom. Each of them had one piece of the story."'),
    ('1', r'LINE MAR_13U_01', "", '"Does the crystal tell us where they went?" (only when Europa isn\'t done yet)'),
    ('4', r'LINE MAR_13C_11', "", '"After. You suggest that before we do anything."'),
    ('4', r'LINE TRV_AST_07', "", '"...or go on to Veyra and come back for it." + the button "Continue to the Biavian contact - Veyra"'),
    ('4', r'LINE BIA_01_01', "", '"So that\'s Veyra." / "That\'s the mothership?" / "The one I knew was in the rings of Saturn."'),
    ('4', r'LINE BIA_05_N1', "", '"...once its district is whole again, they\'ll hear us." (BIA_04_05b cut)'),
    ('4', r'LINE BIA_06_N1', "", '"He cut the cable that held our bridge in line..."'),
    ('4', r'LINE CLB_BIA_A', "", 'Panther: "Hand over hand, then. I\'ll watch from somewhere comfortable."'),
    ('4', r'LINE BIA_07_01', "", '"I can see it. The old door, right through the wall." + BIA_07_N4'),
    ('4', r'BIA_08_03 \(QF63', "", 'the pause: Panther\'s long silent look (no "Hmm."), then "You did the pause."'),
    ('4', r'RELAY MARK', "", "each relay's mark (ring / wave / triangle) flares under her palm"),
    ('4', r'LINE BIA_09_11a', "", 'Ratwing: "...They\'ll never let me live this down."'),
    ('4', r'ROUTING MARKS', "", 'the archive control: the three marks entered in order'),
    ('4', r'LINE BIA_10_01', "", 'Nela: "Every district can hear the others. Even the quiet ones." (BIA_08_N4 cut)'),
    ('4', r'LINE AST_05_P5', "", '"No stairs, I\'m afraid. The diverter\'s up on that terrace."'),
    ('4', r'LINE AST_06_11', "", '"I heard you. I just couldn\'t answer." / "I noticed."'),
    ('4', r'LINE AST_07_10', "", '"That one\'s lit. Bring him to it." / "He\'s bringing himself!" / "Then step aside..."'),
    ('4', r'LINE AST_08_01', "", '"Seven? What did you see?"'),
    ('4', r'LINE AST_09_12', "", 'the Machinist: "That crystal was set aside for whoever came asking. Take it." / "Thank you."'),
    ('4', r'LINE CAT_04_09', "", 'the runner-up prize is now "the Royal Hideaway" (no clash with the Box Deluxe ad)'),
    ('4', r'LINE CAT_06_01', "", '"The climb out of the cardboard quarter tightens halfway up."'),
    ('4', r'LINE CAT_07_06', "", '"Excellent. Keep that up." only after a clean first section'),
    ('4', r'LINE CAT_08W_09', "", '"A saucer is not a box."'),
    ('4', r'LINE CAT_09_07', "", '"The same mark as on the trophy..." / "...the crystals aboard the ship."'),
    ('4', r'LINE CAT_12_03', "", '"The same one as the Moon\'s piece..." / "The crystals do, too."'),
    ('4', r'LINE FIN_02_06', "", '"It\'s the one place I already know the way out of."'),
    ('4', r'LINE FIN_03_C6', "", '"We came for something below. But we won\'t leave you like this."'),
    ('4', r'LINE FIN_03_07', "", '"There are marks on the walls like those." now over the crystals in her case'),
    ('4', r'LINE FIN_04_05', "", '"The marks here. I know them. Not from a vision. From before."'),
    ('4', r'LINE FIN_05_A9', "", '"Starting with the Moon\'s, I\'d guess. Where we started."'),
    ('4', r'LINE FIN_06_08a', "", 'the Archive: "Record incomplete." ... "Observer: witness to every age..." (FIN_06_10a)'),
    ('4', r'LINE FIN_08_06', "", '"I\'ve seen what you do with it. Here. On Europa."'),
    ('4', r'LINE FIN_12_02', "", '"Send them on. To every world that kept a piece." + Nela / Juniper\'s new lines'),
    ('3', r'CREDITS LAYOUT', "", 'the credits: the text on its own grey band on the right, the art beside it'),
    ('2', r'LINE FIN_15_01', "", '7\'s closing lines over Kyle\'s "peak in the sun" (the "Thank you" art is gone)'),
]
# QF65: the story parts of QF65 (the racers' fixes are in the Grand Circuit, not this recording)
ITEMS_QF65 = [
    ("4", r"EUR_11 \(QF64 5\)", "03_", "the Tunneler's rig bores into the dock's ice wall: the dark ribbed bore left behind, no intact wall in front of it"),
    ("4", r"FIN_08 \(QF64 5\)", "08_", "the Tunneler drills in on his rig (its work lamps on); his mining craft for the fight"),
]
# QF69: Dan's 28 small fixes, for the rc28 recording (order Europa first, the mothership before the asteroid)
ITEMS_QF69 = [
    ("1", r"LINE s08_02_cat", "01_", '"Into the glowing beam?" as a question'),
    ("12", r"FLOAT JOKE \(QF69 12\)", "01_", "why she climbs here instead of using telekinesis"),
    ("18", r"ARRIVAL ORDER \(QF69 18\) Venus: the arrival begins", "02_", "7 down the beam first, then the bike (the same on every world)"),
    ("5", r"LINE VEN_B01_10", "02_", "VEN_B01_10, the new line"),
    ("6", r"CRYSTAL TAKE \(QF69 6\)", "02_", "the cube taken once, into her case beside the dodecahedron, no drop"),
    ("7", r"ARRIVAL LOOK-OUT", "03_", "the vanished ship (the whole ship gone) and the look-out at the opening in the ice"),
    ("27", r"LINE EUR_09_S0", "03_", "the Scree worker (the elder's new voice is in the finale's cells, below)"),
    ("9", r"EUR_11 \(QF69 9\)", "03_", "the Tunneler's rig bores out through the dock's outer wall"),
    ("10", r"escape \(QF13 14 / QF69 10\)", "03_", "the base explosion, seen from a safe distance"),
    ("11", r"VANISH CLEAN \(QF69 11\) MAR_01 \(the vanish complete\)", "04_", "Mars arrival: the whole ship vanishes"),
    ("13", r"HOLD \(QF69 13\)", "04_", '"Holding." - the worker holds his wheel still'),
    ("14", r"STAND SPOT \(QF69 14\) Mars, the take", "04_", "her hands on the tetrahedron, clear of the pedestal"),
    ("15", r"BIA_02 STARTLE", "05_", "Nela speaks into her mind (the old \"too sudden\" line is gone)"),
    ("16", r"LEAF FLOP", "05_", "the seedling joke, re-worded"),
    ("17", r"LINE BIA_11_01", "05_", "the memory chamber's lines, re-worded"),
    ("19", r"scene AST_05_blades complete", "06_", "the arc blades, curved the other way (from here on)"),
    ("21", r"STACKS UP", "06_", "the Machinist's back pipes stand up"),
    ("20", r"BOSS machinist: the fight begins", "06_", "his heavier metal footsteps (the fight)"),
    ("22", r"LINE CAT_02_01", "07_", "a real reason to head to the square"),
    ("27", r"LINE FIN_03_C1", "08_", "the Scree elder's new voice (no longer the Barker's)"),
    ("23", r"WALL NAME \(QF69 23\): 'The Moon'", "08_", "the place names carved into the chamber wall"),
    ("24", r"MOON SCREEN", "08_", "the Moon's vision on solid wall"),
    ("25", r"ONE RIG \(QF69 25\): his drill rig", "08_", "the Tunneler fights from his drill rig"),
    ("26", r"LINE FIN_10_06", "08_", '"Don\'t worry... I have eight more." - struggling, breathless'),
    ("28", r"LINE FIN_12_01", "08_", '"Received": every world animated'),
]
ITEMS_QF70 = [
    ("1", r"LINE s08_02_cat", "01_", '"Into the glowing beam?" - Dan\'s own take'),
    ("3", r"FLYER \(QF70 3\): a ", "02_", "the flyer over Panther, his head locked on it, \"Are you even listening?\""),
    ("5", r"LINE VEN_C11_08", "02_", '"I wish I could have seen their face."'),
    ("4", r"TK TAKE \(QF70 4\) Europa", "03_", "the icosahedron lifted by telekinesis, her hands clear of the holder"),
    ("2", r"WHY CLIMB \(QF70 2\)", "04_", "why she climbs down under the old bridge (MAR_06_P1a / P1b)"),
    ("7", r"LINE MAR_06_H5", "04_", '"Carefully. If it snaps, the whole span goes with it."'),
    ("4", r"TK TAKE \(QF70 4\) Mars", "04_", "the tetrahedron lifted by telekinesis, her hands clear of the pedestal"),
    ("5", r"LINE BIA_11_09", "05_", '"It felt like I was waiting with them."'),
    ("5", r"LINE BIA_12_15", "05_", '"As if you\'d been there."'),
    ("6", r"ARCHIVE RUN \(QF70 6\): the archive", "08_", "the archive's light turns to her and scans her, \"A living witness is present.\""),
]
ITEMS_QF71 = [
    ("3", r"IN SATCHEL \(QF71 3\) dodecahedron:", "01_", "the satchel's first crystal: the flap lifted, the dodecahedron slid in, the look inside"),
    ("2", r"LINE VEN_B04_01", "02_", "the great tree on her arrival: the roots, the camera lifting up the trunk, \"That tree's older...\""),
    ("2", r"FIRST TREE \(QF71 2\) match cut", "02_", "the vision's sapling cut straight to the great tree"),
    ("2", r"LINE VEN_C09_01", "02_", '"That sapling... it was the great tree outside." - she turns toward it'),
    ("3", r"IN SATCHEL \(QF71 3\) cube:", "02_", "the cube into the satchel (side, front, the look inside)"),
    ("3", r"IN SATCHEL \(QF71 3\) tetrahedron:", "04_", "the tetrahedron into the satchel (Mars)"),
    ("3", r"OUT OF THE SATCHEL \(QF71 3\): crystal 0", "08_", "the finale: each crystal taken out of the satchel"),
    ("1", r"TEAR \(QF71 1\): a tear on her right cheek", "08_", "FIN_10: the tear on her cheek"),
    ("1", r"TEAR CRYSTAL \(QF71 1\): formed", "08_", "FIN_11: the tear falls and hardens into the crystal"),
    ("1", r"LINE FIN_11_07b", "08_", '"Received." - "All of it." with her hand beside it'),
    ("1", r"TEAR CRYSTAL \(QF71 1\) at FIN_13", "08_", "FIN_13: the eight lights"),
]
ITEMS_QF72 = [
    ("1", r"IN POUCH \(QF72 1\) dodecahedron:", "01_", "the first crystal into the pouch: she touches the clasp, the iris opens, the dodecahedron is drawn in, the look inside"),
    ("1", r"IN POUCH \(QF72 1\) cube:", "02_", "Venus: the cube into the pouch (the iris, the look inside)"),
    ("1", r"IN POUCH \(QF72 1\) icosahedron:", "03_", "Europa: the icosahedron into the pouch"),
    ("1", r"IN POUCH \(QF72 1\) tetrahedron:", "04_", "Mars: the tetrahedron into the pouch"),
    ("1", r"OUT OF THE POUCH \(QF72 1\): crystal 0", "08_", "the finale: each crystal taken out of the clasp's aperture"),
    ("2", r"TEAR \(QF72 2\): FIN_10 - nothing on her face", "08_", "FIN_10: her eyes glisten, nothing on her face"),
    ("2", r"TEAR VIEW \(QF72 2\) 1/5", "08_", "FIN_11 after \"Yes.\": the tear wells at her lower lid and rolls down her cheek"),
    ("2", r"TEAR CRYSTAL CLOSE \(QF72 2\): 3 light", "08_", "the teardrop crystal close-up"),
    ("3+4", r"VIDEO FORMAT \(QF55 3\) panther_memories_gray", "08_", "the memories of Panther: every shot with the memory look, re-recorded (no old Venus clip)"),
]
# QF73: every pocketing, every look inside, the door, the carvings and the arrival after the warp, in every chapter (Dan)
_C73 = [("dodecahedron", "01_", "Chapter 1: the dodecahedron", "1st"), ("cube", "02_", "Venus: the cube", "2nd"), ("icosahedron", "03_", "Europa: the icosahedron", "3rd"),
        ("tetrahedron", "04_", "Mars: the tetrahedron", "4th"), ("octahedron", "05_", "the mothership: the octahedron", "5th"),
        ("cuboctahedron", "06_", "the asteroid: the cuboctahedron", "6th"), ("sphere", "07_", "Cattalus: the sphere", "7th")]
ITEMS_QF73 = [x for k, pre, what, nth in _C73 for x in (
        ("1", r"POCKETING \(QF73 1\) %s" % k, pre, what + " slipped into her right pocket with her right hand alone"),
        ("2", r"LOOK INSIDE \(QF73 2\) %s" % k, pre, "the look inside, %s crystal: its impression forms under it, the space grows" % nth))] + [
    ("4", r"LINE VEN_C12_01", "02_", '"These came from different worlds." over her and the guardian (no second look inside)'),
    ("3", r"WARP END \(QF73 3\)", "", "the warp to the Moon ends on the Moon growing in the window (no black)"),
    ("3", r"title card: 'THE MOON", "08_", "the finale's title, over the Moon ahead of them instead of over black"),
    ("3", r"LINE FIN_02_01", "08_", "the arrival at the berth, dissolved into from the landing (no black)"),
    ("4", r"LINE FIN_03_07", "08_", "the seven shapes carved on the old wall, then her glance (the worker's new line)"),
    ("3", r"DOOR GLOW \(QF73 3\)", "08_", "the door: the Moon crystal glows through her pocket, she looks down at it, nothing in her hands"),
    ("3", r"LINE FIN_05_A6", "08_", '"They\'re the same places we found them." - the light in her pocket, no crystal taken out'),
] + [("3", r"OUT OF HER POCKET \(QF73 1 / 3\): crystal %d" % i, "08_", "%s out of her pocket, the one time, and placed (starts ~3 s earlier)" % n) for i, n in enumerate(
    ("the Moon's dodecahedron", "Venus's cube", "Europa's icosahedron", "Mars's tetrahedron", "the asteroid's cuboctahedron", "the mothership's octahedron", "Cattalus's sphere"))]
# QF74: Chapter 1 - the grate before the float joke, the Moon crystal that draws her (Dan)
ITEMS_QF74 = [
    ("1", r"framing 'the grate across the corridor'", "01_", "the fallen grate blocks the corridor after the cell: the cat stops at it"),
    ("1", r"framing 'the lift, the cat watching'", "01_", "she lifts it aside with telekinesis (the player does it), the cat watching, then his slow look at her"),
    ("1", r"LINE s03_C1", "01_", 'the bulkhead: "Couldn\'t you just float up there?" - now after what he has just seen'),
    ("2", r"LINE s06_A1_cat", "01_", 'the crystal from her point of view, brightening and humming as she nears it: "It\'s getting brighter."'),
    ("2", r"LINE s06_A2_7", "01_", '"Only when I come closer."'),
    ("2", r"LINE s06_A3_cat", "01_", '"I\'d prefer you didn\'t touch it." - then she reaches out, slowly'),
    ("2", r"vision touch \(QF74 2\) moon: a slow reach", "01_", "the touch takes her by surprise (a small start), and the vision begins"),
]
# QF75: the vision touches, Viper's cell, the pocketing arm, the watchable walkthrough (Dan)
ITEMS_QF75 = [("1", r"TOUCH RISE \(QF75 1\) %s" % k, pre, "the vision touch: she stands clear of %s and the crystal rises out to her hand" % h) for k, pre, h in (
    ("moon", "01_", "the pedestal"), ("venus", "02_", "the cube's pedestal"), ("europa", "03_", "the holder"), ("mars", "04_", "the stone pedestal (the one you reported)"),
    ("biaveh", "05_", "the holder"), ("asteroid", "06_", "the mounting"), ("cattalus", "07_", "the trophy"))] + [
    ("2", r"LINE MAR_07_06\b", "04_", "Viper shut in the cell (the test of walking, running and jumping at the bars is only in the check runs, not in this video)"),
] + [("3", r"POCKETING \(QF73 1\) %s" % k, pre, "%s into her pocket: the new arm" % what) for k, pre, what in (
    ("dodecahedron", "01_", "the Moon's crystal"), ("cube", "02_", "Venus's"), ("icosahedron", "03_", "Europa's"), ("tetrahedron", "04_", "Mars's"), ("octahedron", "05_", "the mothership's"), ("cuboctahedron", "06_", "the asteroid's"), ("sphere", "07_", "Cattalus's"))] + [
    ("3", r"OUT OF HER POCKET \(QF73 1 / 3\): crystal %d" % i, "08_", "crystal %d of 7 out of her pocket (starts ~3 s earlier)" % (i + 1)) for i in range(7)] + [
    ("4", r"LINE s04_G1_cat", "01_", '"What is that light?" - the guide light is in view, and the camera stays on it'),
    ("4", r"LINE s07_L1_cat", "01_", "the clamp's release lever, shown as he speaks of it"),
    ("4", r"LINE VEN_B04_01", "02_", "the great tree, shown as they speak of it"),
    ("4", r"LINE VEN_C05_P1", "02_", "the jammed root gate, shown"),
    ("4", r"OBJECTIVE Back up the old steps", "04_", "Mars, the long way back on foot: she runs"),
    ("4", r"OBJECTIVE Cross the aligned bridge", "04_", "Mars, the long bridge on foot: she runs"),
    ("4", r"LINE MAR_06_D2", "04_", "the sentry drones: the camera turns to them as they are mentioned and as they attack"),
    ("4", r"BOSS wormmaster: the fight begins", "02_", "the Wormmaster: straight to each control device"),
    ("4", r"BOSS viper: the fight begins", "04_", "Viper: straight to each pylon"),
    ("4", r"BOSS ratwing: the fight begins", "05_", "Ratwing: straight to each partition station"),
    ("4", r"BOSS machinist: the fight begins", "06_", "the Machinist: the clamps, one after the other"),
    ("4", r"BOSS tunneler: the fight begins", "08_", "the Tunneler's fight"),
    ("4", r"LINE FIN_08_P7", "08_", "the barrier's control: she goes for it as soon as it appears"),
    ("4", r"LINE FIN_08_P8", "08_", "the cut conduit and its control, shown, then done at once"),
]
# QF76: Europa's fireball, two re-voiced lines, the seated talks, the opening held, no idle pauses (Dan)
ITEMS_QF76 = [
    ("1", r"LINE s03_C3", "01_", '"A pity. It would get us out of here a lot faster." - new take, with a glance back the way they came'),
    ("2", r"LINE VEN_C09_03", "02_", '"Someone was holding out a seed..." - new take'),
    ("3", r"BLAST CHASE \(QF76 3\): the fireball on", "03_", "Europa: the fireball comes down the tunnel after her (the whole chase runs ~10 s)"),
    ("3", r"cut to the face framing", "03_", "her face lit by the fire behind her"),
    ("3", r"cut to the side framing", "03_", "the shot from the side"),
    ("3", r"the fireball blasts out of the mouth", "03_", "she bursts out, the fireball blasts out right behind her and throws the bike forward"),
    ("3", r"BLAST STAGING \(QF69 10\): she burst out", "03_", "she stops and looks back: the base goes (as before)"),
    ("4", r"OBJECTIVE Get down to the junction", "08_", "the sneak past the light: she no longer stands waiting by the third cover or gets caught"),
    ("5", r"LINE VEN_C13_03", "02_", '"Convenient. Everyone can argue over it..." - Panther sits down and says it to her face'),
    ("5", r"LINE MAR_13C_02", "04_", '"Hmm. One moment." - said to her, then he turns to the display'),
    ("5", r"LINE MAR_13C_04", "04_", '"They do. The Mars chart gives us the departure route..." - to her, then the records'),
    ("6", r"LINE BIA_07_N4", "05_", '"There\'s a service opening above the glass." - the shot stays on the opening for the whole line'),
]
# QF77: one Venus line re-voiced (Dan)
ITEMS_QF77 = [
    ("1", r"LINE VEN_C11_07", "02_", '"Someone offering a seed. Like they\'d been waiting a long time." - new take (the debrief aboard, after "What did you see?")'),
]
ROUNDS = {"qf77": ITEMS_QF77, "qf76": ITEMS_QF76, "qf75": ITEMS_QF75, "qf74": ITEMS_QF74, "qf73": ITEMS_QF73, "qf72": ITEMS_QF72, "qf71": ITEMS_QF71, "qf48": ITEMS, "qf50": ITEMS_QF50, "qf51": ITEMS_QF51, "qf61": ITEMS_QF61, "qf63": ITEMS_QF63, "qf65": ITEMS_QF65, "qf69": ITEMS_QF69, "qf70": ITEMS_QF70}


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
    for m in sorted(glob.glob(os.path.join(d, "[0-9]*.mp4"))):  # already joined (an earlier run, or reused from an earlier rc)
        n = os.path.basename(m)[:-4]
        if not n.endswith("_video") and n not in [o[0] for o in out]: out.append((n, seconds(m)))
    out.sort(); src = {}
    if os.path.exists(os.path.join(d, "source.txt")):
        src = dict(l.rstrip("\n").split("\t", 1) for l in open(os.path.join(d, "source.txt"), encoding="utf-8") if "\t" in l)
    marks = []
    p = os.path.join(d, "marks.txt")
    if os.path.exists(p):
        for l in open(p, encoding="utf-8", errors="replace"):
            q = l.rstrip("\n").split("\t")
            if len(q) == 3: m, s = q[1].split(":"); marks.append((q[0], int(m) * 60 + float(s), q[2]))
    L = ["7: The Observer - the whole game, recorded on the published build" + (" (which chapter on which rc: see FILES)" if src else ""), "",
         "One file per chapter. The game played through the virtual gamepad from a new save, nothing skipped, at real game speed,",
         "with the game's own sound. The order: Venus, Europa, Mars, the mothership, the asteroid, Cattalus, the finale.", "", "FILES"]
    for n, s in out: L.append(("  %-28s %-8s %s" % (n + ".mp4", clock(s) if s else "RECORDING FAILED", src.get(n, ""))).rstrip())
    L += ["", "WHERE TO LOOK (%s)" % rnd.upper()]
    for item, pat, pre, what in items:
        hit = next((m for m in marks if m[0].startswith(pre) and re.search(pat, m[2])), None)
        L.append("  item %-3s %s  %s" % (item, ("%s.mp4 at %s" % (hit[0], clock(hit[1]))).ljust(40) if hit else "(not found in the recording)".ljust(40), what))
    L += ["", "  Times are where the moment starts (or as close as the log gives). marks.txt lists every line, objective and log entry."]
    open(os.path.join(d, "README.txt"), "w", encoding="utf-8").write("\n".join(L) + "\n"); print("\n".join(L))


if __name__ == "__main__":
    main()
