# 7: GRAND CIRCUIT — the racing mode (unlocked after the credits)

> **Status (2026-11-24):** Dan's idea, planning chat's design; Dan approved the suggestions (non-lethal pickups, 2 players to start,
> monochrome with glowing track lights). A bonus mode built **after** the main game is locked, in stages. Stage 1 = Round 20.
> **Stage 1 built (Round 20, 2026-11-25, release 1.1.0-beta1):** status, proof and every decision made in `TODO.md` ("Round 20 —
> decisions made", "Round 20 — status"); code `Runtime/Gc*.cs` + `Editor/FightDemoBuilderGrandCircuit.cs` (summary in CLAUDE.md).
> **Stage 2 built (Round 21, 2026-11-25, release 1.1.0-beta2):** the five world tracks (`GcTrack.Venus / Mars / Europa / Asteroid /
> Mothership`, their sets in `Editor/FightDemoBuilderGrandCircuit2.cs`), one of each racer per race, the foundry's presses, the AI tuned
> against a human-like driver; status + decisions in `TODO.md` ("Round 21 — status"). Layout tools: `Tools/Model/gc_close.py` (closes a
> track's plan by solving its straights) + `Tools/Model/gc_sim.py geom` (closing error, self-clearance).

## The idea
A Wipeout-style anti-gravity racer using the game's characters, vehicles and worlds: loops, corkscrews, big jumps, boost pads,
shortcuts, AI racers and **split screen**. It unlocks when the player finishes the game (after the credits and Kyle's line: a short
card, "Grand Circuit unlocked", then the main menu shows **Grand Circuit**).

## Look and feel
- **Monochrome with glowing track lights:** the worlds stay in Kyle's misty grayscale; the tracks carry bright white light strips,
  glowing edges, boost pads and gates that pulse, light trails behind the racers. Readable at speed.
- Fast: faster than the story race (top speed ~45–60 m/s with boosts), a strong sense of speed (FOV, streaks, wind, camera shake on
  landings).
- Controller first, button glyphs only (never keyboard keys on screen); keyboard still works for player 1.

## Handling (new: the anti-grav model)
- Vehicles **hover and stick to the track surface** (gravity follows the track's "down"), so loops, corkscrews, banked walls and
  half-pipes work; off the track (a jump), normal gravity until it lands on track again.
- Steer, accelerate, brake, **air-brakes** (LB / RB, Wipeout-style sharp turns), boost (from pads and pickups).
- Bumping other racers pushes, never wrecks; hitting a wall scrapes speed; falling off the course → back on just before the jump
  (QF53: see Reset).
- Each vehicle has stats: top speed, acceleration, handling, weight (who wins a bump).

## Pickups (non-lethal: 7 never kills) — QF53
Glowing pickup pads (three across the road) give one at random, **weighted by place and by the gap to the leader** (Mario Kart style).
**Off in Time Trial** (the pads are hidden and give nothing). Each pickup has its own white icon in the HUD (`GcIcons`), its own effect
and sound. No damage, no destruction, no knock-outs: a slide, a wobble or a short stall at most.
- **Boost**: a burst of speed (2.2 s).
- **Shield**: 5 s; blocks the next push, bump, Bolt, Seeker or Slick once.
- **Push** (telekinesis wave): kept as the **short-range side shove** (the racer ahead within 45 m is nudged off its line, slowed ~1.3 s).
- **Bolt** (new): fired forward, homes onto **the racer directly ahead** (within 90 m on the same stretch: the main line or the
  shortcut), a ~1 s stagger (a wobble, speed x0.8). No one in range: it flies out and fizzles.
- **Slick** (new): dropped 6 m behind; a racer over it loses grip and slides ~1 s (the stick barely bites, the tail swings, speed x0.9).
  It lasts 20 s or until someone hits it; its dropper is safe from it for 1.5 s.
- **Seeker** (new, rare, the back half only, one on the track at a time): a bright telekinesis orb that races along the track at 105 m/s
  to **whoever leads** and spins them out ~1.5 s (speed x0.55, a full spin of the vehicle). The leader's HUD shows **SEEKER** + its
  distance (blinking faster under 90 m) and hears a rising warning tone from 220 m.
- **Comet** (new, the back only: 5th to 7th of 7, never in the last 15 % of the final lap - held that long it is a plain Boost): 7 s of
  autopilot along the racing line at 1.26x the vehicle's top speed (one Comet on the track at a time), passing through other racers (phase: no bumps, no hits, no presses,
  no wall scrapes) with a glowing aura and trail, then control returns with a 1.2 s boost.

| Place (of 7) | Weights |
|---|---|
| 1st | Shield 45, Slick 40, Boost 15 |
| 2nd-3rd | Shield 25, Slick 25, Boost 25, Push 15, Bolt 10 |
| 4th | Boost 30, Bolt 30, Push 20, Slick 10, Shield 10 |
| 5th-7th | Comet 26, Boost 27, Bolt 22, Seeker 10, Push 10, Shield 5 |
More than 150 m behind the leader (5th-7th): + up to 15 Comet and 5 Seeker (full at 450 m). A Seeker / Comet that may not be given
becomes a Boost. Code: `GcGameQF53.RollQF53`.

The AI uses them sensibly: Boost on a straight, Shield when someone is close behind or a Bolt / Seeker is coming, Slick on a straight
just ahead of a chaser (5-45 m), Bolt when someone is within 60 m ahead, Push within 35 m, Seeker / Comet at once (`GcAI.Drive`).

## Boost pads, shortcuts, the presses — QF53
- **Boost pads** (`GcGame.BuildBoostPads`): discrete glowing chevron pads (3.4 x 7 m), **3-6 a lap**: one at the start of each boost
  stretch of the track definition (straights, corner exits, the kickers before the jumps), a second on a straight over 200 m. They sit
  centre / left / right in turn, so some are off the ideal line (a choice). A pad = a short, strong burst (+7 m/s at once, +16 m/s top
  for 1 s) with the speed effects (FOV kick, white speed streaks, the trail flares). The AI takes a pad when it is near its line.
  (rc13 had continuous boost strips along whole straights instead.)
- **Shortcuts** (one per track except the Lunar Loop): signposted (lit arrows on two signs 70 m and 35 m before the fork, a chevron
  arch over the mouth, the gap in the barrier), **narrow** (half-width 5 m vs 8), **two posts to weave between** (a post hit = a hard
  scrape, speed x0.62, never a crash) and **two boost pads inside** (+10 m/s, +16 m/s top for 1.6 s). Measured gain: see TODO.md (QF53).
  Tuning without a build: `-gccutpad <time>,<kick>`, `-gcpad <time>,<kick>`.
- **The Asteroid Foundry's presses** (item 5): passing under a press in the last part of its closing (the block more than half-way
  down, state 0.45-0.95) on its half of the road = an **automatic gate boost** (+6 m/s, a 1.5 s boost, a flash on the block's edge, a
  whoosh); open = neutral; caught as it shuts = a gentle bump back (to 22 m/s, 0.8 s slower). The warning plate blinks for the 0.6 s
  before each press starts down, with a tone near a player. Skilled AI threads a closing press some of the time (its "guts").

## Reset — QF53 (8)
- **The reset button** (View on the controller; R on the keyboard; on the Controls page and the pause page): back on the racing line
  12 m behind where it is (never ahead, never back across the line), facing forward at 94 km/h, ghosted 1.2 s (no bumps either way);
  a 4 s cooldown.
- **Automatic:** a racer that has missed a landing is seen at once (under the landing surface or well wide of it) and is back 0.7 s
  later just before the kicker it fell from at a speed the jump assist carries; a racer that makes no progress for 3 s while on the
  throttle (stuck against scenery) is reset the same way. The AI too. Every reset logs `GC RESET (QF53 8)` with its cause.
- **Why it took so long before (rc13):** a racer that missed a landing fell for up to 6 s (or until 44 m under the track's lowest
  point), waited 1.4 s, and came back at the last of the eight lap gates - up to 1/8 of a lap (~200 m) behind - at 65 km/h.
- The track is walled everywhere else; the jumps' gaps are the only edges.

## Race cameras — QF53 (9)
Y (C on the keyboard) cycles each player's view, saved per player: **far chase** (the old chase, a little higher and further back),
**close chase** (low and tight, kept clear of the vehicle's tail), **cockpit** (from just in front of the rider's eyes: the nose and
the hands below the view, the head behind the lens). The right stick's click (Tab) held = a look behind. Every view keeps the FOV,
streaks and shake and rides the track's frame through loops, corkscrews and jumps. The AI and the ghost are unaffected.

## Racer select — QF53 (7)
The highlighted racer **on their vehicle** (made exactly as in a race), slowly turning on a lit turntable in their world's style
(`GcShowroom`: its own camera far from the tracks, one per player in split screen), the stat bars beside it, and **a quote**, shown at
once and spoken in the racer's voice once it rests on them for 0.7 s (never repeated while scrolling):
- 7: "Try to keep up. Panther's timing me." · Duchess: "I race for the box, darling. The trophy is just packaging." · Tunneler: "Out of
  my way. I dig through what I can't drive around." · Nela: "I know every route in the shell. Do you?" · Viper: "First place is just
  another border. I own this one." · a Scree: "No shifts today. Today, we race." · Ratwing: "Everything has a price. Second place is yours."
  · QF64: Panther: "Finally. A vehicle with a cushion." · the Wormmaster: "Come and race me yourself." · the Bridge Crew: (Worker) "We
  built the bridge." / (Caretaker) "Together. Mostly." · an Elarim: "The garden grew this for me. It knows the way." · a young Cetacean:
  "Mother says no splashing. I will try." · the Machinist: "Vehicle inspected. Seat adjusted. Racing may commence."
Lines: `gc_lines.json` event `select` (GC_*_SELECT), voiced by `Tools/Voice/generate_gc_voices.py` (the Scree = "screeworker").
**Honest stat bars (QF60 1, Dan):** each bar runs from 0 to the field's largest value of that stat in 20 steps (`GcStats.MaxTop` ...),
never from the field's min to its max (that made a 2 % top-speed gap look like half a bar); top speed also shows its km/h.

## The Lunar Loop's start — QF53 (1)
The road "looked blocked" on the start straight: the Moon atmosphere's fog glows were placed for the story's prison level and every
set sits round the same origin, so a glow 18 m round sat in the start tunnel 12 m under the road - a bright fog blob across the
straight. The builder now moves any of the Lunar Loop's glows whose lit radius (x 1.2 + 20 m) reaches the road sideways out into
the cavern beside the circuit, same size and strength (`GcGlowsClear`, log `GC GLOW CLEAR (QF53 1)`). The other worlds' big glows are
their intended distant haze lights and stay.

## Modes
- **Single race** (1–2 players + AI, choose racer and track, 3 laps).
- **Time trial** (1 player, best lap / best race saved, a ghost of your best).
- **Grand Prix** (Stage 3: all tracks in a row, points).
- **Split screen:** 2 players (top / bottom, or side by side as a setting), each with their own camera, HUD (position, lap, speed, pickup),
  controller assignment on the racer-select screen ("Press A to join"). Up to 4 players later if performance allows.

## Difficulty — QF59 (3) (Dan: "not sure I've won once")
**Easy / Normal / Hard** on the Grand Circuit's title page (left / right, or A to cycle) and in Settings ("Grand Circuit difficulty":
the main menu, the pause menu, the ship's console) - one saved value (`GcDifficulty`, PlayerPrefs `seven_gc_difficulty`), **Normal by
default**. Only the Grand Circuit: the story's Cattalus race is untouched. Every number is in `GcDifficulty.cs`:

| | AI pace (of top speed) | AI mistakes | rubber band (AI behind / ahead of the player) | help for a trailing player | pickups |
|---|---|---|---|---|---|
| **Hard** | 0.95-1.0 (as up to rc18) | none | +5 / -5 % | none | as before |
| **Normal** | 0.915-0.95 | one every 14-26 s per driver | +2 / -3 % | up to +2 % top speed | no Bolt / Seeker on a player in the last lap's second half |
| **Easy** | 0.88-0.92 | one every 9-18 s | +1 / -3 % | up to +4 % | as Normal, and never a Seeker on a player |

- **Hard is exactly the AI as it was** (the "before" numbers): `GcAI.Tune` is null on Hard.
- **Mistakes** (`GcAI.MistakeTick`): a wide line out of the bend for ~1.3 s (it can brush the wall), a late lift (~0.7 s off the throttle,
  on the brake), a slow reaction (~1.5 s with the steering 0.3 s late). Never in the first 6 s, in the air, on the shortcut, or within
  70 m of a gap, a loop, a corkscrew, an assisted section, a press or a stretch without walls - a mistake costs time, never a fall.
- **The help for a trailing player** grows from 40 m behind the leader to full at 340 m; the AI is held back less than the player is helped.
  Still a real race: the AI never stops, keeps its pickups, its shortcuts and its own catch-up when behind.
- **Measured** (`-gcdifftest`, below): on every track, 3 laps, a full field, two test drivers playing player 1 through a virtual pad: the
  **human-like** driver (Round 21: 0.16 s late, a little stick noise, lifts in the tight bends) and the **casual** driver (a step weaker: 0.24 s
  late, a shakier stick, lifts earlier, rarely the shortcut). The numbers per difficulty are in `TODO.md` (QF59) and
  `Docs/Previews/qf59/difficulty_test.txt`. Target: Normal = a casual player who knows the track wins about half the races and is almost
  always in the top 3; Easy = most races; Hard = as before (the human-like driver 3.5th-4.4th of 7 on average, about 1 win in 7-14). Measured on rc19: Normal - the casual
  driver won 57 % (top 3 79 %), the human-like 29 % (top 3 79 %); Easy - both 100 %.

## Racers and vehicles
| Racer | Vehicle | Character |
|---|---|---|
| **7** | her hover bike | balanced: the true all-rounder (QF60: top speed = the field's average, neither the fastest nor the slowest at anything) |
| **Duchess** | her teardrop racer (#8) | fast, light, floaty |
| **Tunneler** | his drill rig | slow to start, heavy, wins bumps |
| **Nela** (Round 22) | the Scrambler jet (Dan's ShiftStorm model), astride | light, quick to turn |
| **Viper** (Round 22) | the Scrambler jet, astride | aggressive |
| **a Scree** (QF37) | the Scrambler jet, astride | nimble, quick off the line |
| **Ratwing** (QF37) | the Jetstream jet (Dan's ShiftStorm model), in the open cockpit | fastest at the top, light, loses bumps |
| **Panther** (QF64) | his hover pod: a cat bed with fins | light, quick, the best handling, loses bumps, an average top speed |
| **the Wormmaster** (QF64) | his pulse sled | heavy, strong in bumps, slow to start, a good top speed |
| **the Bridge Crew** (QF64) | their tandem: the Worker steers, the Caretaker behind works the boost | balanced, good acceleration, slightly heavy |
| **an Elarim** (QF64) | a garden glider | graceful, good handling, light |
| **a young Cetacean** (QF64) | a hover aquarium: it swims in a glass tank, leans into turns, the water sloshes | heavy, wins bumps, a steady top speed |
| **the Machinist** (QF64, back) | his repair rig | slow off the line, tough, wins bumps |
(QF37: the Machinist and Juniper, Round 22's racers, left the roster at Dan's call. QF64: the Machinist is back and five more join -
**13 racers, 8 race at once** (`GcStats.FieldSize`): the players' racers + AI drawn for each race from the rest (a seeded shuffle of the
track and a race count: a check run's fields repeat, every racer gets turns; `-gcfield n` sets the size in a check run). Their own
vehicles - Dan's references in `Art/Reference/vehicles/`, made with Meshy image-to-3D (`Tools/Model/meshy_image_to_3d.py` ->
`Art/Source/qf64/`), previews in `Docs/Previews/qf64/` - replace the stand-ins only after Dan approves them.)
**QF64 part 2 (rc23):** Dan approved them: every racer except 7 (her bike) and Duchess (her racer) now drives their own Meshy vehicle - `Tools/Blender/qf64_export.py` -> `Art/Export/qf64/`, built by `FightDemoBuilderGrandCircuitQF64Own.cs` (rider points `Tools/Model/qf64_points.json`); the Tunneler's drill cone spins with his speed (`GcDrillSpin`). Engine sounds (QF65): `GcEngineAudio`, one loop per vehicle kind, pitched by size and speed in the mode.
**Lines (QF64):** each new racer has select / start / pass / passed / hit_other / got_hit / lead / final_lap / win lines in their story
voice (Panther "cat", the Wormmaster "wormmaster", the Bridge Crew = "marsworker" + "caretaker" trading halves in one clip, an Elarim
"Attendant", a young Cetacean the designed "CetaceanYoung", the Machinist "machinist") and the announcer's lead_ / win_ calls. Viper's
"Do you have any idea who you're passing?" (GC_V_PASSED_WHO, `first`) plays the first time he is overtaken in a race.
Vehicles for new racers are built in code in their world's style (no new character models needed; riders sit in / on them).
Ride poses, hands on controls and contact rules from the main game apply.

## Tracks (one per world, built from that world's look)
- **Stage 1:** **Cattalus Grand Circuit (Unlimited)**: the story course rebuilt for anti-grav: a loop through the scratching-post
  column, a corkscrew round the cat-tree towers, a big jump over the toy boulevard, a shortcut through the cardboard quarter.
  **Lunar Loop (the Moon)**: through the hollow Moon's city: a giant loop in the cavern, tunnels, a jump across the mining pit.
- **Stage 2:** Venus gardens (vines, the temple), Mars canyon (big jumps, the crossing), Europa under-ice tube (a glass tube under
  the ice, the Cetaceans outside), the asteroid factory (conveyors, crushers on a fixed rhythm), inside the mothership (the
  interior city, a corkscrew round the shell).

## Music
Reuse `cattalus_race.mp3` for Stage 1; Dan may make new racing tracks per world later (Suno prompts on request).

## Saving
Unlock flag, best times per track / racer, ghosts, the last racer and settings.

## Developer notes (not for players) — QF53 (10)
A hidden unlock code on the main menu opens the Grand Circuit without the story (for showing it on a fresh save): controller - hold
LB + RB and press Up, Up, Down, Down, Y; keyboard - hold Shift and type RACE. A chime and a toast ("Grand Circuit unlocked"), the row
appears at once. It saves only the racing mode's unlock (`GcSave.Unlock` - no chapter, no finished flag, no credits); "Erase saved
progress" clears it. Code `GcUnlockCode`; check `-gcunlocktest`. Never mention it in menus, help, release notes or other public text.

## Testing (QF53 check-run switches)
`-gcqf53 [-gcraces n]` (several AI races per track, the numbers), `-gcshortcuts`, `-gcresettest`, `-gccamtest`, `-gcsplit -gcsplittrack
lunar`, `-gcunlocktest`; add `-noqf53` for rc13's rules (the "before" numbers).
QF59 (3): `-gcdifftest [-gcraces n] [-gcdifflist hard,normal,easy] [-gconly venus,mars]` (the difficulty measured: n races per track, difficulty
and test driver, the views off while racing - ~11 s a race; `GC DIFFICULTY SUMMARY` lines); `-gcdifficulty easy|normal|hard` starts any check
run on that level; tuning without a build: `-gcnormal` / `-gceasy paceLo,paceHi,mistakeMin,mistakeMax,bandBehind,bandAhead,helpPlayer`.

## Build checks
- Every track: the AI completes 3 laps on every vehicle with 0 falls-through; loops / corkscrews traversed at the minimum speed
  (with a speed floor or assist so a slow racer never falls off a loop).
- Split screen at 60 fps on Dan's PC settings (2 players + 4 AI).
- The image-quality gate on race captures (both halves of the split screen).
- No keyboard glyphs; button prompts only.

## Stages
- **Stage 1 (Round 20):** the unlock, the menu, anti-grav handling, pickups, 7 / Duchess / Tunneler, Cattalus Unlimited + Lunar Loop,
  single race + time trial, 2-player split screen, AI.
- **Stage 2:** the other five world tracks.
- **Stage 3:** more racers and vehicles, Grand Prix, up to 4 players.

## QF55 (Dan's Steam Deck playthrough, 2026-12-05): voices, trash talk, wall bounces

- **Racer select (item 32):** the quote is spoken, never written - ~0.3 s after landing on a racer, the previous racer's line stops when
  you move on (one at a time); every quote is loaded when the page opens; the menu music ducks under it.
- **Race voices (item 33):** every line the field can say is loaded at the grid (`GC VOICE LOAD (QF55 33)`: loaded / failed / missing -
  the line to read in a Deck's Player.log), played on a plain 2D voice source on the Voice bus, the music ducked under it. One line at a
  time, never over another, 2.5 s between lines, 14 s per racer, 35 s before a racer repeats an event; chatter comes from racers near a
  player (in split screen, near either). `GC LINES (QF55 33/35)` per race: lines by event and by racer.
  Why they went quiet in rc14: only `start` / `win` reliably fired (`pushed` had been replaced by the QF53 pickups, `pass` needed an AI
  passing a human within 25 m) and the clips were loaded at the moment a line fired.
- **Events (item 35):** `start`, `pass` (an AI passing a player), `pass_<racer>` (overtaking that rival), `passed`, `hit_other` /
  `got_hit` (Push, Bolt, Seeker, Slick - the attacker is remembered per hit), `lead`, `final_lap` (an AI leader / runner-up, or a player),
  `last` (a player's final lap), `win`, `pass_duchess` (QF37). The old `pushed` lines now count as `got_hit` lines.
- **New lines (voiced, `Tools/Voice/generate_gc_voices.py`):**
  - pass_<rival>: 7 -> Tunneler "Should've dug a shortcut." · Tunneler -> 7 "You were meant to stay in your cell." · 7 -> Viper "Both ways,
    Viper. That includes past you." · Viper -> 7 "Borders, little one. I'm drawing one in front of you." · Duchess -> Ratwing "Mind the
    paint, darling." · Ratwing -> Duchess "Everything's for sale. Including that lead." · Scree -> Tunneler "We know every inch of your
    tunnels. You don't." · Tunneler -> Scree "Back to work." · Nela -> Viper "I know this shell better than you know your own tail." ·
    Viper -> Nela "Charming city. Shame about the driver."
  - passed / hit_other / got_hit / lead: Dan's lines as listed in TODO.md QF55 35, one per racer each.
  - final_lap: 7 "Last lap. Let's go!" · Tunneler "Last lap. Last chance for you." · Duchess "One more lap, then a nap." · Nela "Last lap.
    Breathe, and fly." · Viper "Final lap. Nowhere left to hide." · Scree "Last lap! Don't slow down now!" · Ratwing "Last lap. Final offer."
- **Walls deflect (item 34):** a wall hit reflects the heading off the wall (55 %), pushes the racer back toward the middle and eases its nose
  back along the track; speed kept by angle (a glancing touch ~96 %, head-on ~70 %); one bounce per contact (0.3 s), so pressing into a wall
  never grinds speed away. The AI uses the same code. `GC WALLS (QF55 34)` per race (hits, average speed kept). `-noqf53` = the rc13/rc14 scrape.

## QF60 (Dan, 2026-12-06): 7's top speed, honest bars, the announcer in every race
- **7's top speed** was the lowest of the seven (51.4 m/s against 51.5-52.3): now 51.8 (186 km/h), the field's average - 4th of 7, her accel /
  handling unchanged. Stat bars: 0 to the field's maximum (above).
- **The announcer** (`GcVoiceAnnouncer.cs`): the Cat-a-tron's sports announcer from the story race (speaker `announcer`, the saved voice
  "TeedOff Barker" = the Announcer of CAT_07) calls every race. Lines `GC_ANN_*` in `gc_lines.json` (voiced by `generate_gc_voices.py`;
  `GC_ANN_READY` / `_OFF` / `_FINISH` are the story race's takes CAT_07_01 / CALL2 / CALL3):
  - **Big moments, always played** (queued behind a line already playing, dropped if stale): on the grid "Welcome to <track>!" (the lights
    start as he finishes, ~2-3 s), "Racers ready!" with the first light, "GO!" / "And they're off!", a lead change with a player in it
    ("And <racer> takes the lead!"), "Lap two!" (3+ laps), "Final lap!", "Over the line! What a finish!", "<Racer> wins!", "By a whisker!"
    (the runner-up under 0.4 s behind). In a Time Trial: the intro, ready, go, laps and the finish only.
  - **Now and then** (only when nothing is talking or queued, at most one every 9 s, never in the first 6 s): a Seeker hitting the leader,
    other hits ("Ooh, that's gonna leave a mark!"), a Slick, the Comet, a player's wall bounce, a reset, a shortcut, the press gate; an AI-only
    lead change half the time.
  - **One line at a time:** he uses the racers' voice source; while a call of his is queued the racers' chatter waits (their start / win line
    plays after him, other chatter is skipped). Loaded at the grid with the field's lines (`GC VOICE LOAD`).
  - Log per race: `GC ANNOUNCER (QF60 2) <track>: N calls - by event; queued, dropped stale, over another line (0) - PASS` (intro, go,
    finish and the winner played).

## QF65
- **Viper's line (QF67, replaces QF65's boss beat):** the first time a player overtakes Viper in a race he says GC_V_PASSED_WHO ("Do you
  have any idea... who you're passing?", his story voice and the same delivery as MAR_07's speech) as a normal race line: one at a time, the
  race at full speed, no close-up. AI overtakes never use it (`GcVoice.Say(..., first: true)`, logged `Viper's first-pass line N`).
- **The Cetacean's cockpit view** is inside its tank (`GcTankSwimmer.EyeInTank`).
- **Engines:** `GcEngineAudio` on every racer (not the showroom): `bike_hum` for 7, `gc_engine_light / heavy / drill / jet / aquarium` for the rest.

## QF67
- **Racers per race:** `GcSave.Field` (6 / 8 / 13, humans included; 8 by default), the title page's "Racers per race" row. The track's
  home-world racer (`GcStats.Home`) always races there, in a random AI slot; the rest a fresh random mix each race (check runs: seeded).
  `-gcfield n` still overrides it in check runs. Log `GC FIELD SIZE (QF67)`.
- **Normal** = AI pace 0.925-0.96 (was 0.915-0.95): with 8 racers the test drivers win 62 / 48 % (human-like / casual).
