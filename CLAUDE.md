# 7: The Observer — Project Context & Rules

Read this at the start of every session, then read `TODO.md` for the current round.

## What this is
A monochrome 3D adventure game. Heroine: **7**, a full-grown adult (many years old) who travels seven worlds/ages.
The design record lives in Dan's claude.ai Project "7 - The Game" (not in this repo). Standing creative rules that
apply to every asset and scene:
- **7 never kills.** No death animations, no lethal outcomes. Opponents are knocked down, stunned or captured and recover.
- **Strictly monochrome.** Black, white and grays only. No colored glows, lights, UI or effects. Glow = white emission.
- **Non-sexual presentation.** Full-coverage outfits, neutral poses, no camera framing or art emphasis on her body.
- **7 is clearly an adult** in every model and outfit.
- **World look (Kyle, via Dan, 2026-11-16): every world uses the fog/glow atmosphere** of
  `Art/Reference/kyle_world_mood.jpg` — dark foreground silhouettes against a bright, glowing, misty distance;
  strong ground fog; soft light sources inside the fog; huge structures fading into the haze. Start every scene from
  the reusable `Atmosphere` setup instead of building fog from scratch: `Unity/Assets/Atmosphere/Atmosphere.prefab`
  (component + volume profile + `SevenHeightFog` full-screen pass + lights + `Glow*` sources). Knobs, recipe and
  cost in `Docs/ATMOSPHERE.md`.

## How a round runs — STANDING RULES (Dan, 2026-12-01; from the round after QF48 on)
Dan wants each round done in hours, not a day. Rebuilding the whole game and replaying it after every small fix is what made
QF46 / QF48 take 15+ hours.
- **While fixing (fast loop):** build and test only what changed: the chapter(s) and section(s) a fix touches, started at the
  nearest checkpoint (`-<chapter>cp N`, `-testspeed`, `-stopafter`), plus the specific checks for that item. Batch several fixes
  per build. No whole-game runs and no full image gate in this loop.
- **Once, at the end (the proof):** one full build, then whole-game runs A and B from a new save (different chapter orders, real
  button presses for every choice), run **at the same time** as two processes when the PC can manage it, then the release gate,
  then publish. If the proof finds a real problem, fix it with the fast loop and repeat the proof once.
- **What holds a release:** only real problems: a soft-lock, crash, missing step or blocked choice; one of Dan's items for this
  round still broken; or an image-gate result that's new or worse than the last release. Everything else the checks flag is
  **reported**, not chased: one line each under "QF<next>: leftovers from QF<n>'s checks" in TODO.md, for Dan to triage.
- Say in the plain-words summary how long the round took and how many full builds it used.
- **Size the round (Dan, 2026-12-12).** A **small round** (a handful of fixes in one or two chapters, line changes, a shot, a
  sound): fast loop on just those chapters, **one** full build, the release gate, publish. **No whole-game runs A / B** on a small
  round. A **big round** (many chapters, systems every chapter uses, the save, the launcher): the full proof as above. Say which
  size you picked and why at the start of the plain-words summary.
- **Time box (Dan, 2026-12-12):** if a small round reaches about 3 hours, stop chasing: publish what works and list the rest as
  leftovers.
- **Same problem, same fix (Dan, 2026-12-14).** When a check or audit finds another line / spot with the same problem as one of Dan's items
  in this round, fix it the same way in this round and say so in the report (Dan can undo it). Don't only list it.
- **Never rebuild after publishing (Dan, 2026-12-12).** Once the rc is published and the walkthrough has started, the round is
  finished except for delivering the video: anything the walkthrough's checks find goes in the leftovers list for the next round,
  never into another build in this round.
- **Walkthrough videos show the story only (Dan, 2026-12-09):** a playthrough recording (`Run-Playthrough.ps1`) is the story walkthrough;
  never record Grand Circuit races for it (no `-gcrecord` clips). Record one only when Dan asks for a walkthrough.

## Install artwork — STANDING RULE (Dan, 2026-12-04; every release from now on)
Whoever installs the game (the starter zip, and every launcher update) gets the real artwork **in the main `Seven` folder**, next to
`SevenLauncher.exe`, so it can be used for Steam (non-Steam game on the Steam Deck / PC) without hunting for it. Made from Dan's
illustrated promo art (`Art/Promo/poster_tall.png` / `poster_wide.png`, 7 and Panther), never the plain "7 / THE OBSERVER" logo
(the logo is only the small app icon):
- `Seven-Cover.png` (the launcher's own picture): the poster cropped square on 7 and Panther.
- `Steam-Grid-Portrait.png` 600x900 (library grid), `Steam-Grid-Landscape.png` 920x430 (horizontal capsule),
  `Steam-Hero.png` 1920x620 (library header, no text), `Steam-Logo.png` (the title on transparent, for over the hero),
  `Seven-Icon.png` + `Seven.ico` (the app icon).
- A short `ARTWORK.txt` in the same folder saying which file goes in which Steam slot.
Every release also publishes a matching **starter** (`starter-<build>`, never Latest) for new installs and points the GameHub card
(C:\Users\danmo\game-hub) at it and pushes (Dan, 2026-12-05). Existing installs never need it: the launcher updates them.
The launcher copies these into the install folder on every update if they're missing or changed. A release isn't done until the
starter zip and the installed folder both contain them (check it in the release step).

## Recordings — STANDING RULE (Dan, 2026-12-09)
Record **only the game walkthrough** (the story playthrough, one MP4 per chapter) when a round asks for a video. **Never record Grand
Circuit races** (no race videos, no racer-select clips) unless Dan asks for one by name.
- **Only re-record the chapters that changed (Dan, 2026-12-12).** If a round touched only some chapters (e.g. just the finale),
  record **only those chapters** (start each at its chapter / checkpoint with the right save state) and **reuse the newest
  recordings of every other chapter** unchanged (copy them into the new rc's folder so it's complete). Record the whole game
  again only when a change touches every chapter (or Dan asks). The README says which chapters are new and which are reused from
  which rc.

## Show, don't caption — STANDING RULES (Dan, QF18, 2026-11-20; every chapter, now and later)
- **On-screen text is only** titles / chapter cards, objectives, control prompts, menus, subtitles of spoken lines and the
  console's pages. **Never** text describing what the player is supposed to be seeing. **One deliberate exception (QF50 20, Kyle / Dan):**
  FIN_12's "Received" montage names each world in a lower-left card at chapter-title size (`ChapterUI.PlaceCard`, QF51 3), and (QF55 29,
  Kyle's idea) FIN_05's chamber walls name each world under its vision, an engraved lit caption set into the wall (`FinaleDirector.WallName`) - those two only. When a spec describes something to
  show, build it (even simply) — never caption it. Display / window views are built from the real levels (baked at build
  time), so they always match.
- **Objectives come from the story — she can't just know.** Every objective follows from something she was told or saw
  on screen just before (a line, a sight, a display). Never knowledge from nowhere: if the player would ask "how does she
  know that?", add the line / the shot first.
- **No filler tasks.** Every task has (1) a reason the player understands before doing it, (2) a little real play, and
  (3) a visible payoff after it (light running along it, something opening / moving, a person reacting). "Walk up and
  press X at a panel" with nothing before or after is filler — rework it or cut it.
- **Characters shown talking have voiced lines.** No mimed conversations: if a scene shows someone talking, they have
  lines (subtitled + voiced). Proposed lines go in the spec + the line list and get voiced with the existing voices.
- **Every dialogue shot shows the speaker.** Before a line plays, `DialogueFraming` checks (rays from the camera to the
  speaker's head and chest, in frame) that the speaker is visible; if blocked it picks another angle (over the listener's
  shoulder, a side two-shot) or moves the camera — never a shot of a wall. Telepathic Panther lines are exempt.
- **Every interactive objective has a clear done state:** its light changes / dies, it moves or opens, the prompt
  disappears and it can't be used again; counted objectives show a counter ("Pylons 1 / 3").
- **Text over the world is readable:** objectives, prompts, hints, subtitles and marker distances sit on a soft dark
  translucent panel with a text shadow (`ChapterUI` styles) — check captures against the brightest backgrounds.

## Cameras, prompts and the bike — STANDING RULES (Dan, QF21, 2026-11-21; every chapter, now and later)
- **No shot holds on empty space.** A character who walks in a cutscene stays in frame: track / pan with them, cut ahead
  of them, or cut to the next shot when they exit. Scripted: `ChapterCamera.ShotFollow` (the held framing moves with a
  transform; the Asteroid's `TrackWalk`). Automatic in every chapter (`ChapterCameraShots.cs`): a person seen in a held
  shot who walks to its edge with nobody else in frame makes the camera follow them. Every check run logs
  `EMPTY SHOTS (QF21 6)` (must be 0) and `TRACKING (QF21 6)` (out of frame 0 frames).
- **No shot where a big body fills the frame and hides the other one.** `DialogueFraming.Sees` rejects a framing where a
  character over 2.4 m (Machinist, Tunneler, Viper, the keeper) who is not the speaker covers more than half the frame
  (`DialogueFraming.Coverage`). Big characters' conversations: her lines from his side but pulled back and out (her face
  and body clear), his lines from low angles, wide two-shots often (7 small at his feet).
- **Wrong state says so.** An interaction that needs the bike (or needs her on foot) shows what to do when she is in
  the wrong state ("Use the junction from your bike", "Leave the bike first", "Get off - the slab needs telekinesis on
  foot"), the marker points at what she needs (the bike), a companion may say it once - never a silent ignore.
- **Mount before a ride - but never a condition.** Never make her walk back to the bike for no reason: when the next stretch is a
  ride, a companion may suggest the bike first, and a step beside it (an X control) may also be done from the saddle. Nothing waits
  for her to mount first except the ride itself.
- **Telekinesis is her ON-FOOT power (QF45, Dan).** No telekinesis interaction, anywhere, may require the bike: on foot always works.
  From the saddle is only an extra, where she is about to ride on - and on foot must work there too. No "wrong state" prompt ever
  sends her back to the bike for telekinesis. Check runs log `TK ON FOOT OK (QF45 11)` per interaction; build check `TK ON FOOT`.
- **Talking characters stand still.** A big character in conversation is calm and upright (a held, damped idle - not a
  borrowed gesturing talk clip); at most one restrained gesture on a key line. Restrained characters stay locked.

## Staging, pacing and the world — STANDING RULES (Dan, QF23, 2026-11-21; every chapter, now and later)
- **Arrival / strategy talks happen in 7's EGG LOUNGE CHAIR facing the window, with the "vanish ship" effect on (QF24 1).**
  The saucer has TWO chairs - never mix them up: **7's sculpted egg lounge chair on the tulip pedestal by the window**
  (`FightDemoBuilderSaucer.cs` "7's chair", `ChairPivot` / `SeatPoint`: the original chair the vanish reveal was built round)
  and **the pilot's chair at the console** (Round 13, `ShipConsole.PilotSeat`). When they first arrive at a world and talk
  about it and what to do, 7 sits in the EGG chair, Panther in her lap, and the hull fades away round them as the talk starts
  and comes back as it ends (`Chapter1Aboard.HullAway(true/false, tag, shot)`, centred on the egg seat; staging table entry =
  `Stage.Chair` = the egg chair; `_eggSeat` / `SeatT` move every framing, the lap, the stroke and the records display with
  it). Every chapter: EUR_01, MAR_01, AST_01, BIA_01 + BIA_02. **The pilot's chair at the console is only for the
  next-destination choices at the star map** (C13, MAR_13, AST_11, BIA_13: `Stage.ChairCatConsole` / `Stage.Pilot`) and the
  debriefs that use it; **recaps / debriefs keep QF16's varied staging** (sofa, floor, galley, window).
- **Her records are what she has really collected (QF24 2):** `RecordSet` reads the player's OWN saves (+ a completed chapter
  counts), every scene, every start path (Scene Select shows the save's real collection); they rest on `RecordDisplay` (a
  side table with a display ring beside the seat in use), each in its own place - never stacked, never at her knees.
- **One dialogue line at a time, game-wide (QF24 3):** `DialoguePlayer.PlayOne` waits for any line (any player) and its
  reaction to finish; lines fired by events / timers queue; a skipped line's audio stops. Scenes that run a talk beside a
  shot wait for the TALK coroutine, never `Dlg.Busy` (false in the pause between lines). Check runs log `VOICE QUEUE` and
  `VOICE OVERLAP (QF24 3)` (must be 0).
- **What is outside always matches where the saucer is (QF24 4):** window views, the vanish view and every backdrop show the
  saucer's current place, never the previous one; once inside a structure (the mothership after its iris) the story is shown
  from outside the saucer (no cabin shots with the wrong world behind them).
- **The bike's way out stays clear (QF24 5):** nothing stands in front of the bike hold (the hatch's width, out to where the
  bike lands) or in the beam column - build check `HOLD CORRIDOR (QF24 5)` on every scene, fails the build.
- **A line that points at something shows the thing (QF24 7):** "What was that?", "Look at this", "There." - the shot shows
  the thing (her voice over it: `DialogueFraming.Over(...)`) or her clearly looking at it, never her facing elsewhere.
- **Telepathic lines are never over an empty set (QF24 13):** the speaker check exempts Panther's (and an unseen Nela's) lines
  from "the speaker in frame" but not from "something in frame": 7 must be in the shot, or the cutaway to Panther aboard
  (`AboardCut`), or a declared voice-over shot. Exchanges with him: her face for her lines, the cutaway for his.
- **Telekinesis visibly moves what it acts on (QF24 14):** the object rises in her glow, floats and lands / slots in, then the
  effect. Every telekinesis interaction logs `TK MOVED (QF24 14)`; the summary `TK AUDIT` must show 0 completed without moving.
- **Her riding pose is checked every build (QF24 15):** `RIDE POSE (QF24 15)` - her "ride" state vs the pose as made (fails
  the build on a mismatch); in play: hips on the seat, palms in the grips, feet on the panels, head above the fairing. The
  QF23 leg / spine squaring in `ApplyMixamoHumanMap` is ONLY for Mixamo downloads (`squareLegs`), never her own poses.
- **Talking bosses get close-ups (QF24 9):** every line of a boss / villain in a cutscene: a close-up / medium close-up of HIS
  face (low angle when he is above her), a soft white key light so it reads against the fog; her replies over her shoulder.
- **Never lock the player while an NPC walks somewhere.** Either cut (the NPC is already there; at most ~2 s of walking on
  screen - `AsteroidDirector.TrackWalk` cuts longer walks itself), give control back (she can move; the scene picks up when
  she's close), or walk together briefly. Shorten any cutscene beat where nothing happens for more than a couple of seconds.
  Check runs log `WALK CUT (QF23 9)`.
- **Nobody moves without a walk / run animation playing at the matching speed** (a carried item = `MarsFolk.Carry`: the walk
  keeps stepping, the arms hold it). Every check run logs `NPC GLIDE (QF23 13d)` (`NpcGlideProbe`, must be 0).
- **A character's voice matches how they look** (female look → female voice; `MarsFolk.MakeMasculine` = the masculine
  Biavian variant from the same model).
- **Objectives come from the story - checklist item for every chapter:** every objective has a preceding story line (who
  would know: the guide, Panther, 7 herself when she sees it) or an on-screen cause saying what's wrong, why it matters and
  what she'll do; when it's done a line or a visible result shows what it achieved. New lines in the speaker's voice, listed
  for Dan. (Round 17 broke this because the chapter was built from the script's beats, and the script's objectives had no
  lines of their own - the build checked for a *line*, not for a *reason*.)
- **Throwables belong where they lie:** they fit the place (the mothership: Biavian canisters, torn hull panels, planters,
  light-globe housings, partition segments; the asteroid: gears, pipes, gauge plates; Mars: fallen stonework; Venus: stones /
  root chunks) and are placed where they'd have fallen or been left, clearly loose.
- **No help boxes over the middle of the screen; prompts only for what is unique to the place; controller buttons only
  (QF24 17).** Hints sit at the bottom, above the subtitles (`ChapterUI.Hint`). On-screen prompts are only for actions unique
  to that place (a station, a seal, a switch, a device, an objective's telekinesis) - **never for moves the player already
  knows** (dodge, jump, block, punch, kick, takedown, throw, the arc blades): no general-control tips in any boss fight or
  chapter; the full list stays on the pause menu's Controls page. The Ratwing fight's only button prompt is "Close the
  partition (X)" at a station in reach. **Controller buttons only, game-wide:** no keyboard keys in any prompt, hint, objective
  or menu hint (`ControlsLegend.KeyboardPrompts = false`; the keyboard still works). Build check `PROMPTS (QF24 17)` fails on a
  keyboard key in a player-visible string or a general-control tip in a boss fight.
- **A boss bar never stalls silently:** when his energy waits at a phase mark for an objective, the mark pulses
  (`ChapterUI.PulseMark`, `BossFight.WaitingOnObjective`), the place to go is lit (the mothership: a beam over the station)
  and a companion calls it.
- **Nothing passes through the saucer.** Build check on every scene `SAUCER CLEARANCE (QF23 6)` (triangle vs the hull box,
  fails the build) + the same test at runtime in check runs. Moving doors / partitions move relative to their built home
  (never an absolute `localPosition`).
- **Panther's cutaways show the real saucer interior** (`AboardCut`: `Assets/Saucer/SaucerInterior.prefab` placed far below
  the level by `PlaceAboardCut`), never an empty background; the console display shows what the saucer's instruments see (a
  live map round her, her marker, Ratwing's once linked). The first time he "sees" something in a chapter level the cut shows
  that display (`AboardCut.AutoFirstLook`).
- **His purr is heard** whenever a line mentions it and whenever they're close (lap / chair scenes, reunions, free roam on her
  lap): `Purr.Loop` (cat_purr_a/b/c, voice bus, the music ducks under it), swelling with her stroke.
- **Records come from one saved list** (`RecordSet`): the chair arm, the journey's rings - every awarded record, everywhere.
- **A finished chapter's story never replays on a revisit** (the passage, a "visited" card, free exploration -
  `ShipConsole.Revisit` / `Chapter1Aboard.RevisitWorld`; the Moon too). Saves from older builds: `SaveMigration` marks every
  scene of a complete chapter seen. Only progression-critical "due" beats may play later: MAR_13C → the mothership route (while
  neither the asteroid nor the mothership is finished), the Cattalus lead (AST_11B / BIA_13B at the console). Scene Select
  never writes the real route flags.
- **Humanoid avatars use a canonical T-pose reference** for the body AND every clip source (`ApplyMixamoHumanMap`): a
  Mixamo animation download's rest pose is its first frame. Build check `KNEE CHECK (QF23 8)` fails if any NPC's left / right
  knee range differs by more than 8° in its walk.
- **A rune touch really touches** (`VisionTouch.Into`): she steps into reach, the palm faces the shape, the fingertip gap is
  measured and corrected (logged before / after, must end within 1 cm).

## Conversations, climbs, screens and endings — STANDING RULES (Dan, QF45, 2026-11-29; every chapter, now and later)
- **Whoever talks faces her** (a Cetacean too: `Cetacean.TalkTo` - its nose on its mark at her eye level, its face toward her, a
  gentle hover). Cameras are placed from the speaker's measured HEAD, never a pivot. Check runs log `KEEPER FACING (QF45 2)`.
- **No dialogue camera inside a body, inside geometry or outside the playable volume** (`DialogueFraming.BodyAt` / `.Volume`;
  `DIALOGUE CAMERA (QF45 8)` every frame of every line in a shot: all 0).
- **A rune is really taken:** `RuneTake.Take` (both hands on it, lifted clear of its holder, into the rune case beside the others; the
  holder stays empty) and `RuneTake.Exit` before every chapter's way home (`RUNE COLLECTED (QF45 9/15)`, build check). A saved flag
  or a small copy near her hand is not "collected".
- **The bike goes home one way:** `BikeExit.IntoHold` (it flies itself: an even turn nose-first, up into the open hold,
  the camera follows). No beam, column or glow on the bike anywhere (QF48 11) - the beam is only for 7 and Panther.
- **Nobody disappears or jumps on camera** (`VANISH (QF45 7)`): an exit is a door, a ramp, a cut, a shutter closed first, or the edge of
  the frame. **A beaten boss is moved only by something on screen** (the restraint, her telekinesis, his own walk / drive):
  `BOSS END MOVE (QF45 15)`, no jump (a step out of nowhere over 0.5 m, or over 30 m/s).
- **A line that points at something plays after that thing is there, lit and on screen / marked:** `LineTarget.Check` ->
  `LINE TARGET VISIBLE (QF45 16)`.
- **Climbing keeps her whole body off the wall** (`ChapterSevenClimb`: measured from outside with each part's thickness; hands and
  boots back on the holds): a new climbing move calls `OnWall(...)`; `CLIMB CLEARANCE (QF45 12)` 0 frames inside.
- **Screens are mounted** (`MountedScreen`; `SCREEN MOUNT (QF45 5)`): something right behind them, never over a path.
- **Scenery is never a shapeless lump, in any chapter or material:** props are things that belong there (`Shard`, `Strata`,
  `EuropaGrowth`, `FightDemoBuilderQF46Props.cs`, `Markers.Slab / Dot / Root / Splinter`). `Lump()` and `Markers.Rock` are gone
  (QF46). `BLOB PROPS (QF46 6)` tests every mesh by its SHAPE (`BlobShape`) and fails the build in any scene; `BlobWatch` does the
  same for things made at runtime. **No plain boxes** for anything she uses:
  `BaseConsole` (desk / wall / cabinet) with its `ConsoleGlow` states.
- **A petting hand is logged in every seated talk and destination choice:** `STROKE REACH` (Panther in her lap with the palm on
  his fur, or no stroke).

## Music and post-processing — STANDING RULES (Dan, QF24, 2026-11-21; every chapter, now and later)
- **The boss track starts when the fight starts** - its first moment (control back, his bar on screen: `BossFight.Begin` ->
  `MusicSystem.BossTrack`, a short cross-fade), never on entering the area, at the reveal or at the pre-fight talk; the
  area's theme carries the approach.
- **A vision fades the music down and brings it back.** The shared rune touch -> vision -> return sequence owns it
  (`VisionTouch.Into` suspends, `Back` -> `MusicBack` resumes - or the area's theme); never `MusicSystem.Stop` before a vision.
- **Never silent while she has control.** Boarding the saucer starts the saucer theme every time (`MusicSystem.Board`), from
  any chapter, whatever state the music was in; a stale suspension never survives a scene load; the manager's guard brings
  the area's theme back after ~3.5 s of silence with control (`MUSIC GUARD`) unless a director declared a deliberate, short
  silence (`MusicSystem.Silence(why, seconds)` - the quiet passage). Check runs log `MUSIC (QF24 21)` per scene; build check
  `MUSIC (QF24 18/20/21)`.
- **Every talk gives the gameplay camera back clean.** A cutscene's close-up depth of field (`CloseUpFocus`) is forced off
  within a frame whenever the player has control - skipped or interrupted talks included (`POST FX (QF24 24)`); depth of
  field is only ever driven through `CloseUpFocus` (build check `POST-PROCESSING (QF24 24)`).
- **The star map opens on the system the saucer is in** (QF24 23) and keeps the player's selection while open.
- **The talk after a chapter comes from the save's completion state** (QF24 22): `WorldFlags.NextTalk` - both the asteroid
  and the mothership done (either order) = the Cattalus talk; one = the talk pointing to the other. Build check `NEXT TALK`.

## Scale, screen text and lines — STANDING RULES (Dan, QF25, 2026-11-22; every chapter, now and later)
- **Planets are planet-sized; shots are framed on the story's subject.** A planet behind a ship / station is vastly bigger
  (Veyra: angular radius ≥ 2× the mothership's in every view, far behind it in the haze, a bright limb, broad rings) and is only
  backdrop: every exterior / window shot is framed on what the story is about (the mothership: the egg, the orbs, the iris). An
  establishing shot may open on the backdrop for a moment, then settles on the subject. One builder per composition
  (`VeyraScene.Build(..., eggDir, farClip)`: the subject straight along the view, the planet's distance capped by the camera's far
  clip with the same angular size). Check runs log `EMPHASIS (QF25 1)` per shot (+ summary: mainly the planet must be 0); build
  check `VEYRA SCALE (QF25 1)`.
- **Screen text never moves with the camera.** Subtitles, objectives, prompts, hints and menus render through ONE overlay camera at
  the world origin (`UiOverlay`: never parented to the gameplay camera, stacked on whatever camera is main, the plain UI renderer
  `Resources/UI/ui_renderer`); every Screen-Space-Camera canvas is moved onto it. (A canvas 0.11 m in front of a camera kilometres
  out jitters by float precision - the 0.17.3 shaky subtitles at the iris.) Check runs log `SUBTITLE STILL (QF25 2)` (largest move
  < 0.5 px); build check `SUBTITLE STILL (QF25 2)` shakes a camera 4 km out.
- **No line plays twice.** A numbered range that also takes inserted lines (the mothership's `Say(scene, 2, 2)` takes 02a / 02b)
  never sits beside an explicit id call for the same lines - name such lines by id. Check runs log `VOICE REPEAT (QF25 3)` (an id
  twice in one scene, or two ids with the same text: both 0 unless the line is marked `repeat` - race call-outs, barks); build
  check `DUPLICATE LINES (QF25 3)` scans every chapter's code and dialogue data. Remove old lines and their audio when a script
  changes.

## Image quality — STANDING RULES (Dan, QF26, 2026-11-22; every chapter, now and later)
- **Captures see what the screen sees.** Every capture renders in HDR (`ImageGate.NewRT`, half-float) - URP renders the WHOLE
  frame in a camera target texture's format, so the old 8-bit ARGB32 captures were LDR: HDR blow-outs and NaN could never show
  (the 0.18.0 Cattalus white-out passed every capture). Build check `IMAGE GATE (QF26 2)` fails on a capture path that bypasses it.
- **The image-quality gate runs on every capture of every check run** (`ImageGate.Save`; same picture measures in
  `Tools/image_gate.py`): near-white share ≤ 20 % (white-out), tonal range p95-p5 ≥ 0.30 (fog bank / one flat tone), edge density
  ≥ 6 % unless the range is ≥ 0.45 (nothing to see / a blank slab; a smooth, strongly lit shape is fine) and never < 1 %, near-black
  ≤ 85 %, **no NaN / Inf pixels** (counted in a render WITHOUT post-processing:
  the tonemapper turns NaN into a black speck while bloom's clamp turns it into a 65472-bright source), and **a subject in frame**
  at a readable size, unblocked (the declared one - `ImageGate.Expect(transform, what)` / `ExpectPoint(point, what)` before a
  view of a place or thing - else any character). Fades, title cards, video frames and menus are exempt by name; an `_insert_`
  (a minimal close-up of one thing) skips range / edges but must show its declared subject. Each shot logs
  `IMAGE GATE <file>: PASS / FAIL ...` (+ the fog colour ahead / at the horizon); every run ends `IMAGE GATE (QF26 2): N shots,
  failed F` and writes `image_gate.txt`; a frame with NaN runs `NAN SOURCE (QF26 1)` (re-renders with halves of the renderers
  off and names the meshes). **Control coming back** always takes one gated frame (`ctl_control_back_*`).
- **Every release passes the gate in every chapter:** `powershell -File Tools/Run-ImageGate.ps1` (one short run per chapter /
  scene) -> `Builds/ImageGate/gate_<version>.txt` ending `IMAGE GATE RELEASE (QF26 2): PASS`; `Prepare-ComponentUpdate.py` refuses a
  version without it. PASS = no NaN anywhere, nothing failing in Cattalus, and no failure in another chapter that is not in
  `Tools/image_gate_baseline.json` - the shots that already failed when the gate came in (QF26). **The baseline only shrinks:**
  fix those shots chapter by chapter, never add to it (`-WriteBaseline` was for QF26's introduction only).
- **Look at the captures yourself** before calling anything done, and describe in the status what the key shots show.
- **No zero normals:** a two-sided sheet is built with its back face on its own vertices (`SaveMesh` splits any mesh with a zero
  normal; the Cattalus kit's `Q`); `DissolveLit` never normalizes a zero normal. Build check `NORMALS (QF26 1)` on every scene and
  the window views fails on any.
- **Fog stays below white:** `SevenHeightFog` clamps the fog colour at 1.25; a world's fog colour (tone + the in-fog glows) stays ≤ ~1.0 - glows are a few soft sources
  (radius = `GlowRadius` x child scale.x, intensity = `GlowIntensity` x scale.y); 0.18.0's eight 400-800 m glows summed to ~10.
  Every world shown through the saucer's window has its own haze preset (`SaucerOutside.Looks`); a level staged far from the
  deck sets `Atmosphere.HeightOffset`.

## The ending's lessons — STANDING RULES (Dan, QF30, 2026-11-23; every chapter, now and later)
- **Never leave the player without a next step.** Whenever control returns after a scene there is an active objective from the
  story, its place is highlighted and, where natural, someone says it - unless the moment is declared free (free exploration aboard
  / in a city, a scripted silence: `QF30Watch.Free(why)`), which still ends in a prompt. Check runs log `NO NEXT STEP (QF30 17)`
  (control 15 s with nothing to do); build check `CONTROL RETURNS (QF30 17)` lists every control return without a next step (the
  finale fails the build on any).
- **The place to go is clearly marked.** Every objective's control glows / pulses, a soft light column stands over it, a dead or
  sparking cable leads to it where it is a power objective, the marker sits on it; done = the column goes out and it lights steady
  (`FinaleDirector.Highlight` / `BeaconDone`). Check runs log `OBJECTIVE VIEW (QF30 9)` (is its marker on screen from where it is
  given); `-objviews` captures the player's view as each objective appears (the finale always).
- **Hands let go when the moment ends** - on a skip or interruption too. A hand on a target (SevenTableIK, HoldPose) is released
  when its scripted moment ends and ALWAYS when control comes back (the directors' `Cutscene(false)`); a choice inside a touch
  (FIN_06 "Share it") stays inside the scene. Check runs log `HAND IK LEFT ON (QF30 3)` (must be 0); build check
  `HAND IK RELEASE (QF30 3)`. Hands that rest on a body rest on its surface (palms on the fur, targets from its bones every frame).
- **Nobody stands, kneels or lies inside a prop.** Every staged spot is checked at build time (`STAGING MARKS (QF30 4)`: the floor
  under it, a body-sized capsule clear of every mesh); every capture checks 7's and Panther's limbs against solid geometry
  (`BODY vs PROPS (QF30 4)`); props people stand by get a Ground obstacle matching their VISIBLE footprint (a wide base included).
- **No gliding, no snapped turns.** A kneeling / sitting / lying 7 is pinned where the pose began (`SevenRestPose.PinHere`; the
  wall push never moves a posed body); she rises with an eased Rise(); every change of facing is an animated turn (`TurnTo`).
  Check runs log `POSE DRIFT (QF30 14)`.
- **One component per recurring character part:** Tunneler's drill head is `DrillHead` everywhere (about the cone's own axis,
  never reversing; build check `DRILL AXIS (QF30 5)` in every scene with him). A fix to a character is made in the shared
  component, never re-implemented in a new chapter (QF30 5: the finale's own drill code undid QF13's Europa fix).
- **The arrival view shows the place.** With the hull vanished, the window shows where they are arriving (the Moon itself for
  FIN_01: `MoonApproach`), never a void; every hull-away logs `ARRIVAL VIEW (QF30 1)` and takes a gated frame with the
  destination as its subject.
- **Placements and touches are framed clear:** her hands, the object and its target in view with nothing between (`RuneShot`:
  the first clear framing, logged `RUNE SHOT (QF30 2)`).
- **A place's sounds stay in that place.** On a scene cut every sound of the previous place fades and stops (FIN_13 -> FIN_14:
  `StopWorldAudio`); check runs log `AUDIO CARRY (QF30 22)` at every scene change and `AUDIO AUDIT (QF30 22)` in the ending
  (anything not on its list fails).
- **The credits are a sequence of their own:** on an opaque black layer, the game camera rendering nothing; a frame a second is
  checked (`CREDITS (QF30 23)`). Kyle's closing-lines credit shows only after 7's sign-off in the game. (Dan, 2026-12-14: Kyle now knows about the quote and the
  Grand Circuit, so it no longer has to be kept out of release notes / public text; the `SURPRISE (QF30 24)` check can just report.)
- **Memory and montage stills come from the current build and pass the image gate** - no character floating, cut off, clipping, or
  somewhere they cannot be at that moment (FIN_12's Cattalus stills no longer show 7 and Panther in the square).

## Boss fights — STANDING RULE (Dan, QF17, 2026-11-20; every boss, now and later)
Dan: "So far every boss 'fight' is me pushing buttons and the boss just standing there." Never again:
- **The boss moves and actively attacks her** — several distinct, **telegraphed** attacks (a clear wind-up: his pose, a
  sound, a white light, a white marker on the ground where it lands) that she reads and answers with her own moves
  (**dodge, block, jump, telekinesis, her strikes**).
- **She can lose:** hits knock her back and cost her; enough hits = she goes down → a quick retry. **The retry keeps his
  energy and progress (QF20, Dan):** his bar stays exactly where it was, objectives done stay done, the fight goes on in
  his current phase; she gets up with full health and he backs off for a moment. Still nonlethal for everyone (7 never
  kills; the boss is subdued / pinned / contained, alive).
- **2–3 phases that escalate** (faster, a new attack, the arena changes). Objectives (switches, pylons, devices) only
  *while* he is attacking — never the whole fight.
- **He is beaten by her countering him — the loop (QF18, Dan's design):** an attack he wastes (dodged, blocked, jumped)
  leaves him open → **telekinesis only stuns** (a thrown object that hits = he is stunned ~3–4 s: reels, dazed sway, a
  clear visual + sound) → **she closes in and fights hand to hand** (QF20: **X = punches** jab → cross → hook, **Y = kicks**
  MMA kick / roundhouse alternating, mixing them chains one combo; the finisher — her real strikes do the real damage) → he recovers and fights back, she backs off, dodges / blocks and sets
  up the next stun. The last phase ends with the finisher → her takedown (Y / E) pins him. Never by flipping switches
  while he waits. Proof logs damage by strikes vs throws: **melee does most of the damage.**
- **Every fight objective is explained before the fight (QF48 10, Dan):** before control comes back, a companion line says what the
  objective does to him and why it matters, while the camera shows each objective (lit / pulsing); the objective text counts it
  ("Shut down the 3 pylons to bring Viper down (0/3)") and each one still on keeps a guide light. Wormmaster VEN_C06_P0, Viper MAR_07_P0,
  the Machinist AST_07_P2 + P1, Ratwing BIA_09_N1, the Tunneler FIN_08_P7 + P8. A new boss gets its line in the spec first.
- **A switch in reach always takes the press (QF39, Dan):** during any of his attacks and whatever she is doing, X at a fight
  objective does the objective at once (one shared reach, `BossFight.NearUse`; never a dodge, jump, strike or lunge) and keeps her
  safe for a moment; every objective's text, counter and count come from `BossObjectives` (build check). Prove it under fire
  (`-usefiretest`): every attack type, 0 evades.
- **Energy bars:** the boss's bar on screen during the fight (top centre, his name, drains with her hits, a notch /
  shake on each stun, phase marks), and **her own state** (a small bar + her forehead energy point dims with each hit,
  a white flash when hit).
- **Movement is free:** she is never locked facing the boss; lock-on is an optional toggle (R3 / Tab) for strafing in
  close combat, shown on the controls hint.
- **One data table:** `Unity/Assets/Resources/Bosses/boss_tuning.json` (per boss: her hits, open / stagger times, per
  phase: staggers, tempo, gaps, attacks, combos; per attack: telegraph / active / recover / open, damage, knock, reach,
  which answers work). Dan's feedback = a number change there, no code.
- **Proof every time** (a boss is not done without all four):
  (a) a player-style run that plays the fight → `BOSS <id>: fight length …, attacks N (X/min), hits she took, she went
  down N×, dodged / blocked / jumped, throws, strikes, staggers; MELEE (QF20) punches / kicks (/ blades); RETRY (QF20)
  energy before -> after; phases: …` in `capture_log.txt` (`-bossdownonce` = the pilot lets her go down once mid-fight);
  (b) the **idle test** `-bossidle` (nobody presses anything): `BOSS IDLE TEST (<id>): … knocked down after N s` — must be
  within ~60 s;
  (c) a capture sequence of the boss mid-attack (`boss_<id>_<attack>_telegraph / _active (+ _side)`, staggers);
  (d) a first-time-player fight length of about **3–5 minutes**.
- Code: `Runtime/BossFight.cs` (the shared brain: attacks, telegraph markers, hits, open / stagger / phases, retry, idle
  test, the fight camera, captures), `BossPilot.cs` (how a player plays it: check runs + player-style runs),
  `ViperFight.cs`, `WormmasterFight.cs` (per-boss animation, objectives, arena), 7's side in `ChapterSevenFight.cs`
  (`TakeBossHit`, jump `A`, telekinetic throw `RT`, X on an objective, `MaxFightHits`). A new boss = a subclass + a table entry.

## Saucer — fixed design (Dan, 2026-11-19; never let it drift)
- **One saucer, one prefab (QF13):** `Assets/Saucer/Saucer.prefab` — exterior, belly iris + beam, the bike hold + its
  seamless panel — is built ONCE per build (`FightDemoBuilderSaucerExt.SaucerPrefab()`, from `BuildSaucerExterior` +
  `BuildSaucerBeam` at the one hover height `SaucerBeam.ShipBelly` 3.35 m) and every scene places an **unchanged instance**
  (`PlaceSaucer`). Only where it sits may differ (the Moon's clamped ship sits `HoverLift` lower until it lifts off). No
  per-scene building, sizes, hover tweaks or materials. `CheckSaucer` **fails the build** if a scene's saucer differs from
  the prefab (meshes, materials, scales, overrides, beam + hold present) — build log `SAUCER CHECK (QF13 16)`.
- **The bike always uses the bike hold; the beam is only for 7 (and the cat)** — on every world (QF13: Venus B01 / B07,
  Europa arrival / home). The hold opens with `SaucerHold.Open()` (seam lights, panel sinks into the hull and slides
  round inside it, seam dark again). **QF14: behind it is a real modelled room** (`FightDemoBuilderBikeBay.cs`, after
  `Art/Reference/bike_bay_ref.png`: chrome frame on a bulkhead at r 3.45 m, curved steel walls + chrome ribs, three ceiling
  lights, drawers, control panel, track + cradles) with the bike in its cradles; the panel covers only the hull in front of the
  frame (a full-height slot once open). Never go back to a bay made of the hull sector itself (0.26 m thick at the rim: the
  bike went through its ceiling).
- The ~12 m polished silver disc, glowing rim band, low dome, belly glow. No per-world variants.
- **No ramp, ever.** Getting in and out (for 7) is **the tractor beam**: iris hatch in the belly + cone of light
  (`BuildSaucerBeam` + runtime `SaucerBeam.cs`), the same on the Moon, on Venus and any later world. On a world it
  hovers (underside 3.35 m) so 7 can walk under it to the beam.
- **The bike hatch is seamless when closed** (hull panel + hair-thin seam that glows only while it starts to open); the
  bike bay behind it is the chrome room above (QF14), lit only while open.

## Tech Stack
- Unity **6000.6.1f1**, **URP**, **Input System only** (same as Woodstock Rush / Chastain Rush, so systems can be ported).
- Blender for model cleanup, scripted where possible (`Tools/Blender/*.py`). Find Blender on Dan's PC; record the path under Commands.
- Tripo / Meshy for generated models (Meshy key only via the `MESHY_API_KEY` env var — never write it to the repo, logs or chat).
- Mixamo for rigging and animation (Dan does the uploads/downloads; Code lists exact animations).
- Git remote: `https://github.com/danemoll-jpg/SevenVideoGame.git`, branch `main`.
- Large binaries (`*.glb *.fbx *.psd *.png *.jpg *.wav`) go through **Git LFS** (`.gitattributes`).

## Folder layout
- `Art/Source/` — raw generated models (e.g. `7_normal_v2.glb`). Never edit in place; cleanup writes to `Art/Export/`.
- `Art/Reference/` — approved concept/reference images. **`Art/Reference/README.md` indexes every image and what to use it for** — check it before designing any character, effect or world.
- `Art/Export/` — Blender outputs ready for Mixamo/Unity.
- `Art/Mixamo/7/` and `Art/Mixamo/YBot/` — Dan's Mixamo downloads (see TODO for exact names).
- `Tools/Blender/` — Blender scripts. `Tools/Model/` — non-Blender model scripts.
- `Docs/` — `MODELS-NEEDED.md`, previews (`Docs/Previews/`).
- `Unity/` — the Unity project.

## Code Style & Architecture
- Character pipeline (every character/creature): prompts in `Docs/MODELS-NEEDED.md` → Dan gets images → generate model →
  Blender cleanup (scale, origin, facing, decimate, LODs) → previews → **STOP for Dan** → Dan rigs in Mixamo and downloads
  the listed animations → Code imports as **Humanoid**, wires animations, keeps the previous model as a fallback.
- Rounds run in stages with explicit **STOP** points for Dan. Never skip a stop.

## Testing on Dan's PC — STANDING RULES
1. **Always muted**: start every test run with `-mute` (sets `AudioListener.volume = 0` before any sound). Report the
   measured output level; it must be 0. Sound checks unmute only briefly and say so.
2. **Never steal focus**: prefer batch mode / off-screen rendering for screenshots. Otherwise start minimized with
   run-in-background on. If a test truly needs a visible/focused window, **stop and ask Dan first.**
3. One heavy job at a time at Below Normal priority. Clean up temp files at the end of each round.
4. **Testing must never take hours (Dan, QF6).** All automated testing for a round or quick fix stays under **about
   20 minutes of game time in total**.
   - Run at accelerated game speed where possible (`-testspeed 2`, check runs only).
   - At most **one** player-style run through the chapter.
   - Rely on the trigger rules below (fire at or past, watchdogs, no points of no return), not on repeating runs.
   - 25-run tests (playtest, cat-follow, opening) are not part of testing any more. Use them only to investigate a
     specific bug, with Dan's OK.

## Level / story rules (Dan, QF6) — whole game
- **No points of no return.** The player must never be able to pass a point she can't come back from while something
  the story needs is still behind her. Either the way forward stays closed until it's done (the door or path opens only
  after it), or she can walk back. Every one-way drop, ramp, ledge, stair or jump is listed in `Docs/TRIGGER-AUDIT.md`
  with its verdict. Add new ones there.
- **Story triggers fire at or past their place**, never only at one exact moment or spot. Every step the flow waits on
  is declared (`Chapter1Director.Step`) and watched (`StoryWatchdog`).
- **No required pick-up buttons:** story items are taken by walking up to them (the dodecahedron).

## Commands
- Blender 3.6.1: `F:\blender\blender.exe` (not under Program Files, not on PATH).
  Unity 6000.6.1f1: `C:\Program Files\Unity\Hub\Editor\6000.6.1f1\Editor\Unity.exe`.
- Clean up 7 (from repo root):
  `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/cleanup_7.py -- C:/Users/danmo/SevenVideoGame 50000`
  (args: repo root, target tris, weld 1|0 (default 1), optional output FBX path for experiments).
- Cat (Round 3): `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/cleanup_cat.py -- C:/Users/danmo/SevenVideoGame 18000 [preview_dir]`
  → `Art/Export/cat/cat_v1_rigged.fbx` (+ grayscale texture): squares the body, straightens the head, decimates,
  0.25 m shoulder, scripted 24-bone rig + clips idle/walk/sit/wash/jump/sleep. QF3: also `cat_v1_lap.fbx`, the static
  curled lap cat (legs squashed under the belly, tail laid down, body bent `LAP_CURL_DEG` 290 deg into a ring; `LAP_*`
  knobs; `CAT_LAP_OUT` = experiments; previews `cat_lapmesh_*.png`); `CatCompanion` swaps it in on her lap and settles it
  onto her thighs by measuring both meshes. Must run before the Unity build (~4 min).
- Ratwing (Round 4): `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/cleanup_ratwing.py -- C:/Users/danmo/SevenVideoGame 55000 [preview_dir]`
  (~2 min) → `Art/Export/ratwing/ratwing_v1_rigged.fbx` (+ grayscale texture, `ratwing_metrics.txt`): 2.1 m (`HEIGHT`),
  decimate with the membranes/claws protected, scripted 38-bone rig (body + wing root/upper + 3 two-segment finger
  spars per wing, fan weights on the membranes, jaw, eye-glint bone) and the clips `sequence` (10 s) + `idle`.
  Tuning knobs at the top: `HEIGHT`, `CEIL` (ledge height, = `RatwingCeil` in `FightDemoBuilderRatwing.cs`), `LAND_Z`;
  poses `P_SLEEP … P_STANCE` and the timeline in `seq_pose`. `RW_STAGE=fit` / `RW_STAGE=poses` env = debug renders only.
  Must run before the Unity build.
- Scree (QF4): `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/cleanup_scree.py -- C:/Users/danmo/SevenVideoGame 45000 [preview_dir]`
  (~4 min) → `Art/Export/scree/scree_v1_rigged.fbx` (+ grayscale texture, `scree_metrics.txt`): squares the figure, crown
  `HEIGHT` 1.90 m, abdomen + wing covers straight behind and **tucked `ABD_TUCK` 42° down** (design approved 2026-11-17),
  head straightened, 45k tris, Humanoid-named rig (+ `ScreeB_*` lower arms, `ScreeAbd1-4`, `ScreeAnt1-2`), T-pose rest,
  clips `work` + `alert`; `SC_STAGE=fit` = rest previews only. Unity: `FightDemoBuilderScree.cs` (explicit human map,
  `Scree.controller` = 7's idle / walk / look_around + work / alert), `ScreeRig.cs` (procedural extras), `ScreeGuard.cs`
  (alert → walk → look around; `PostState = "work"` for workers). Missing export → the Y Bot placeholder. Must run before
  the Unity build.
- Characters for Mixamo (S1 / S2 / S3): `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/cleanup_mixamo_body.py -- C:/Users/danmo/SevenVideoGame <viper|reptilian|machinist> [tris 36000; machinist 45000] [preview_dir]`
  (~3 min) → `Art/Export/<name>/<name>_for_mixamo.fbx` (welded, viper 2.3 m / reptilian 1.9 m / machinist 4.0 m, texture embedded;
  `TURN_180` if one ever faces away; reptilian also logs `hip_check` = sash tail / satchel vs the thighs; machinist is
  centred on his legs and logs `plate_check` = the front plate free of the thighs, + `_plate_*` close-ups)
  + `Docs/Previews/<name>/<name>_for_mixamo_sheet.png`. Mixamo download goes to `Art/Mixamo/<name>/<name>_body_mixamo.fbx`.
- Previews: `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/preview_7.py -- C:/Users/danmo/SevenVideoGame`
  (args: repo root, optional FBX, optional output dir).
- Launch Blender/Unity jobs with `Start-Process ... -WindowStyle Hidden -PassThru`, then `$p.PriorityClass = 'BelowNormal'`;
  one at a time.
- Unity project was created with: `Unity.exe -batchmode -nographics -quit -createProject C:\Users\danmo\SevenVideoGame\Unity
  -cloneFromTemplate "<Editor>\Data\Resources\PackageManager\ProjectTemplates\com.unity.template.urp-blank-17.2.1.tgz" -logFile <file>`.
- Measure Mixamo clips (frames, limb-extension peaks = hit timings): a throwaway Blender script over `Art/Mixamo/*/*.fbx`
  (bone `mixamorig:*Hand/*Foot` distance from Hips per frame); results recorded in `TODO.md` Stage B item 5.
- **Build everything** (copy Mixamo FBX into Assets, Humanoid import, grayscale texture, materials, animators,
  Atmosphere prefab/profile/fog renderer feature, generated world meshes (`Assets/Art/World/Generated`, git-ignored),
  scenes `Menu` (demo picker, first) + `Chapter1` (Round 6 Moon level, `FightDemoBuilderChapter1.cs`, voice bank from `Unity/Assets/Audio/Voice`) + `FightDemo` (outdoor hill world) + `FightDemo_Room` (Round 1 room) +
  `Saucer` (Round 3; built by `FightDemoBuilderSaucer.cs`, cat from `Art/Export/cat/`, `Atmosphere_Above` prefab) +
  `Ratwing` (Round 4 cave; `FightDemoBuilderRatwing.cs`, model from `Art/Export/ratwing/`, `Atmosphere_Cave` prefab) +
  the art gallery TV on the saucer (Round 5; `FightDemoBuilderGallery.cs` copies `Art/Gallery` to `Assets/StreamingAssets/Gallery`,
  git-ignored), Windows exe at
  `Unity\Builds\Seven\SevenDemo.exe`, product name "7: The Observer — Demo" (QF2; the old `Builds\FightDemo` is obsolete)):
  `Unity.exe -batchmode -nographics -quit -projectPath C:\Users\danmo\SevenVideoGame\Unity -executeMethod Seven.EditorTools.FightDemoBuilder.BuildAllFromCommandLine -logFile <file>`
  (start with `Start-Process -WindowStyle Hidden`, then `.PriorityClass = 'BelowNormal'`; ~5 min; exit code 0 = ok).
  The scenes are generated: change `FightDemoBuilder.cs`, not the scenes by hand. If the exe crashes with
  "level0 is corrupted", check the build log for "script is missing" (every MonoBehaviour must live in a file of the
  same name), then delete `Unity\Builds\Seven` and build again.
- **Check run** (muted, off-screen, never takes focus): start through `Win32_Process.Create` with
  `Win32_ProcessStartup.ShowWindow = 7` (minimized, not activated) and `PriorityClass = 16384` (Below Normal):
  `SevenDemo.exe -mute -capture <dir> -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile <dir>\Player.log`
  → `<dir>\01_wide.png … 17_head_front.png` (orbit angles, legends, punch, telekinesis lift start/held/release/landing,
  knockdown) + `capture_log.txt` (audio level, feet vs. the ground under each foot, camera height, lift height and
  timing), quits by itself (~50 s). Extra switches: `-quick` (look shots only, ~5 s), `-atmofile <json>` (override
  Atmosphere knobs without rebuilding), `-room` (start in the Round 1 room), `-fight` (skip the menu).
  **Saucer check run:** same with `-saucer` → `01_ship_wide.png … 16_after_stand.png` + `capture_log.txt` (audio, feet /
  paws vs. the floor, lap contact = smallest/median gap + clearance to her hands, QF3 reveal audit = ship renderers still
  visible when revealed (must be 0), reveal timings; QF3 shots `08c–08f` lap, `13c–13e` revealed), ~80 s. **Ratwing check run:** same with `-ratwing` →
  `01_cave_wide.png … 11_after_skip.png` + `capture_log.txt` (audio, eye-glint timing, feet vs. ledge while hanging and
  vs. floor after landing incl. raycasts, wingspan, replay/skip), ~25 s. **Gallery check run:** same with `-gallery`
  (implies `-saucer`) → `G01_tv_across_deck.png … G21_left.png` + `capture_log.txt` (image count vs. JSON vs. files,
  idle timing, next/prev/wrap, aspect ratio of every image measured on the screen and in full view, a real-input test of
  every key/pad binding through virtual devices, audio), ~85 s. **Menu shot:** `-capture <dir> -menu` → `00_menu.png`.
  Monochrome check: max |R−G|,|G−B| over every pixel must be 0 (PIL).
- **Chapter 1 (Round 6)**: scene `Chapter1` (Moon level, built by `FightDemoBuilderChapter1.cs`; layout numbers in
  `Runtime/MoonLayout.cs`; `Atmosphere_Moon` prefab; walkable areas = `Ground.Shape.Zones`, rectangles that must
  overlap ≥ 0.6 m) → scenes 9–10 run in the `Saucer` scene (`Chapter1Aboard`, galley nook in `FightDemoBuilderSaucer.cs`).
  Flow + checkpoints: `Chapter1Director.cs`. Switches: `-chapter1`, `-ch1aboard` (start at scene 9).
  **Chapter 1 check run:** `SevenDemo.exe -mute -chapter1 -capture <dir> …` (autopilot, ~8 min; scene 10 plays every line
  in full) → `01_s01_cell_start.png … s12_pause_*.png` + `capture_log.txt` (objectives, checkpoints, any "SOFT-LOCK?"
  timeouts with positions, voice lines played vs. bank, cat distance, audio peak, `cursorVisible` per shot).
  **Galley check run (Round 10):** `-ch1aboard` (~3.5 min) → scene 9 + scene 10 + exploration + set-course placeholder:
  per-line timing / subtitle / "cat mouth moving", every scripted silence measured, marking close-up facing, marking-up,
  cat muzzle vs. bowl rim, eye close-ups + over-the-shoulder captures.
  **Opening test (QF4):** `SevenDemo.exe -mute -openingtest 25 -capture <dir> …` (~6.5 min) → runs Chapter 1's opening
  25× (idle / door at once / wanders / waits for the cat / runs along the beams, random start spots, frame hitches on
  odd runs); `capture_log.txt` must end `OPENING TEST: 25/25` (cat inside the cell 0 frames each run). The normal Chapter 1
  check run also logs `speaker view scene N …` (occluded / outside the frame during every line: must be 0 %), `WATCHDOG`
  fallbacks, Scree feet and `scree tucked abdomen vs legs` (must say "clears").
  **Cat-follow test (QF5; investigation only, not a standing check since QF6):** `-catfollowtest n` = n player-style runs
  from the cell rescue to the cracked wall (must end `CAT FOLLOW TEST: n/n, soft-locks 0`). `-noqf5catfix` = 0.10.0 (repro).
  The cat's leash (`ChapterCat.Leash`, allowed by `Chapter1Director` only while the player has 7): > 6 m behind or not
  closing in for 3 s → trot after her; blocked → fade (`_Fade` on `Seven/DissolveLit`) and reappear a step behind her out
  of view; route stops also go once 7 has passed them (`ChapterCat.ArcOf`).
  **Player-style run (QF6) — the release check, ONE run (testing rule 4):**
  `SevenDemo.exe -mute -testspeed 2 -playtest 5 -playtestfrom 4 -capture <dir> …` (`PlaytestRun.cs`, run 5 of the habit
  table, ~5 min) → the whole chapter from the main menu to "Set course" in the galley, played like a person.
  - Inputs: a virtual gamepad on the real input actions, the real menus (pause menu, Main menu, Continue), a free camera.
    No autopilot, no teleports.
  - The driver reads only what a player sees: the objective, the context prompt, 7's position or hang, the Scree guard.
  - Run 5's habits: it skips optional bits and ignores the pedestal (the doorway take), falls on purpose, quits to the
    menu and Continues at two checkpoints.
  - Must end `PLAYTEST: 1/1, soft-locks 0`. A soft-lock means the story has not moved for 240 s of game time.
  - `-playtest n` with other `-playtestfrom` values gives other habits (hurry / patient / backtrack / wander). More than
    one run is for investigations only.
  - `-noqf6fix` = the 0.10.1 behaviour (repro of Dan's soft-lock).
  - An autopilot pass alone does not count for a release. **Story triggers (QF6 rule):** no trigger may depend on one exact moment or spot — each fires
  at *or past* its place; every step the flow waits on is declared with `Chapter1Director.Step(...)` and watched by
  `StoryWatchdog` (re-shows the objective; returns 7 to the step if she is ever further along — must stay 0). Audit table:
  `Docs/TRIGGER-AUDIT.md` (update it when a trigger is added).
  **Checkpoints / Continue / Scene Select (QF6):** `Chapter1State.Cp*`: 0 cell · 1 escape (cat leads) · 2 old passage + ruins ·
  3 Scree guard · 4 vision · 5 lunar door + take the shape · 6 city reveal · 7 saucer rescue + beam · 8 aboard · 9 galley ·
  10 free exploration. Each is a restart point (d-pad down), the persistent Continue save (`SaveGame.Progress`, PlayerPrefs
  `seven_ch1_progress`; old `seven_ch1_aboard` saves load as 10) and a **Scene select** entry (main menu + pause menu;
  "Venus — later" listed, not selectable); `Chapter1State.StartAt(cp)` + `SetupCheckpoint` give the state a real playthrough
  has there. **Scene Select test:** `-testspeed 2 -sceneselecttest` (~12 min) → every entry started from the menu (6 from the pause menu)
  and played like a person to the next; must end `SCENE SELECT TEST: 10/10`.
  **Phantom-wall proof (QF3):** every build runs `FightDemoBuilderPhantomCheck.cs` on the Chapter 1 scene →
  `Docs/Previews/qf3/phantom_check.txt` + build log: city (layer 20) triangles in a walkable volume and inside the host
  structure must both be **0**; it also lists every non-city renderer without a collider in a walkable volume (props).
  Build the city host as its outer surface only (never nested boxes: their inner faces cut through the prison).
  **Telepathy sound check** (the one allowed unmuted step):
  `SevenDemo.exe -mute -soundcheck -capture <dir> …` → `soundcheck_log.txt` (~2 s of sound, then muted again).
  **SFX sound check** (Round 7): `-mute -soundcheck sfx -capture <dir> …` → 5 SFX, ≤ 1.2 s each (~5.4 s of sound), muted again.
  Round 7 switches: `-ch1cp <n>` (start Chapter 1 at checkpoint n, QF6 numbering; 6 = the city reveal onward, ~3 min check
  run), `-continue` (like the menu's Continue: the saved checkpoint; test runs use their own `seven_test_*` keys),
  `-cityreveal primary|alternate|off`.
  Chapter 1 check-run extras in `capture_log.txt`: laser-door collision (furthest z), line of sight cell → hidden
  release (must be 0), release panel in in-cell shots, energy point, every sound/music cue (`audio:` lines).
- **City reveal (Round 7, scene 6b)**: `FightDemoBuilderCity.cs` (host structure, hollow-Moon shell, terraces,
  pyramids, Tunneler's machines; layer 20, single-sided outward faces so it vanishes from inside the host; reflection
  probes ignore layer 20); runtime motion `CityMotion.cs`; fog blend `Chapter1Director.CityLook` (city preset numbers there).
- **Audio (Round 7)**: SFX `python Tools/Audio/generate_sfx.py [--force] [--only <id> …]` (ElevenLabs sound
  generation, key only from `ELEVENLABS_API_KEY`) → `Unity/Assets/Audio/SFX/<id>.wav`, list in `Docs/SFX-LIST.md`.
  Music = Dan's Suno MP3s in `Unity/Assets/Audio/Music/` (`Docs/MUSIC.md`). Build everything makes
  `Assets/Resources/Audio/SfxBank|MusicBank.asset` (by name; missing file = silence). Mix buses + volumes:
  `AudioKit.cs`; music cues/cross-fades/ducking: `MusicSystem.cs`; pause menu + Continue save: `PauseMenu.cs`.
- **Voices**: `python Tools/Voice/make_line_list.py` (DIALOGUE.md → `Docs/VOICE-LINES.md` + `Unity/Assets/Audio/Voice/voice_lines.json`;
  6b = scenes 65 primary / 66 alternate; 7's delivery notes from `Tools/Voice/seven_delivery.json`),
  then `python Tools/Voice/generate_voices.py [--speaker seven|cat] [--model v3|v2] [--force] [--only <id> …]` (ElevenLabs, key
  only from `ELEVENLABS_API_KEY`, voices "Seven" / "Cat" by name; 7 = Eleven v3 + audio tags, the cat = multilingual v2)
  → `Unity/Assets/Audio/Voice/<scene>/<id>.mp3` (7's Round 6 takes kept in `_v1/`); Build everything makes `VoiceBank.asset`.
- **Chapter 1 traversal + controls (Round 9)** — **Chapter control scheme** (Xbox / keyboard): left stick / WASD move ·
  right stick / mouse camera (no button; cursor locked while playing) · A / Space jump (grabs a ledge when jumping at it) ·
  X / E interact (doors, touch, sit) · B / C crouch-sneak toggle (at an edge: climb down into a hang) · hanging: up / W (or A)
  climb up, left-right shimmy, B / Space / C let go · RT / right mouse telekinesis · LB / Shift run · R3 / middle mouse / R
  re-centre · Y / Enter skip a line · Start / Esc pause · d-pad down / Backspace restart from the checkpoint. The fight demo
  keeps its own controls + legend; the saucer interacts with X / E (A still works). **No permanent legend in the chapter**:
  teaching prompts appear once each when first needed (`Chapter1Director.TeachWatch`, state in `Chapter1State.Taught`),
  then quiet context prompts (`ControlsLegend.Teach` / `.Context`); pause menu → Controls page, Settings → Button hints On/Off
  (`ControlsLegend.HintsOn`, PlayerPrefs). Traversal data (ledges, assisted jumps, grabs, wall climbs, mantles, climb-down
  spots, the fallen slab, cat stubs) in `Runtime/MoonTraversal.cs`; 7's moves in `ChapterSevenTraversal.cs` (hand IK on the
  lip; `MoonTraversal.HangLift` self-calibrates); level geometry `Editor/FightDemoBuilderTraversal.cs`; zones that are not
  walk-connected are joined only by those moves; `Ground.Zone.Low` = crouch only (the pipe run). Falls into a chasm → white
  fade → `ChapterSeven.LastSafe`. Cat routes = `ChapterCat.Route` (stops with "go" conditions). The vision object is
  `MoonLayout.VisionShape` (dodecahedron; swap the constant for tetrahedron / cube / octahedron). The lunar door chamber
  (`Editor/FightDemoBuilderLunarDoor.cs`, after `Art/Reference/ref_lunar_door.png`, in ruins) opens when 7 touches the
  round mechanism (`MoonLayout.MechanismSpot`). **The first vision = `Art/Video/vision_01_door.mp4`** (copied by Build
  everything to `Unity/Assets/Video/`, played by a VideoPlayer into `ChapterUI.SetVideo`: height filled, sides cropped).
  Mixamo clip measurements: `Docs/Previews/r9/clip_measurements.txt`. Chapter 1 check-run extras: `teach:` shown/cleared +
  `t_<lesson>_xbox|keys` shots, `traversal ok:` steps, `deliberate fall` resets (all must be ok), `hands on the ledge` gaps,
  `cat waits at <route> stop`, `traversal summary`, `LEGEND VISIBLE` (must never appear). The SFX sound check
  (`-soundcheck sfx`) now plays the 5 Round 9 traversal sounds.
- Play: run the exe normally → main menu (QF14: Continue (with a save) · Start new game · one entry per unlocked chapter
  (`Runtime/ChapterList.cs` - add a chapter there) → its page: Play from the start + its sections · Settings · Controls ·
  Quit; long lists scroll, `MenuScroll.cs`). The test demos are off the menu (`-fight` / `-saucer` / `-ratwing` still work).
  Menu shots: `-capture <dir> -menupages` (every page, main + pause, run once per resolution). `-menupick` paths:
  `"Venus|Venus: the debrief"`, `"Europa|Europa: Tunneler's base"`. Xbox controller or keyboard/mouse.
  Esc / Start = pause menu (Resume · Settings · Controls · Scene select · Main menu · Quit, with confirms); fight reset /
  checkpoint restart = Backspace / d-pad down.

- **Auto-update launcher + releases (Round 8; every round now ends with a published release)** — details and
  player instructions (Windows, Steam Deck/Proton) in `Docs/LAUNCHER.md`. `SevenLauncher.exe` (C++, `Launcher/`)
  installs/updates the game from GitHub releases of `danemoll-jpg/seven-releases` (public), verifies the signed catalog
  and starts `versions/<build>/SevenDemo.exe -sevenLauncherReady … -sevenLauncherNonce …` (`LauncherBridge.cs` answers).
  Signing key: `Builds/PublisherPrivate/launcher-signing.pem` (git-ignored; made once by `python Tools/New-LauncherKey.py`;
  **never delete, print or replace it**). Version: `LauncherBridge.Version` / `Build` (0.<round>.<fix>, build =
  round×100+fix; bump every round); Build everything writes `Unity\Builds\Seven\version.txt`. gh: `GH` env var or
  `C:/Users/danmo/Racer/Builds/PublisherTools/...` (not on PATH).
  1. Launcher (only if `Launcher/` changed): `powershell -File Tools/Build-Launcher.ps1 -CoreOnly`, then `powershell -File Tools/Build-Launcher.ps1`
     (VS 18 vcvars64, hidden/Below Normal) → `Builds\Launcher\SevenLauncher.exe` + `LauncherChecks.exe`.
  2. First release of a series: `python Tools/Prepare-LauncherRelease.py --version 0.8.0 --build 800 --notes "…" --out Builds/LauncherRelease-800`;
     later rounds: `python Tools/Prepare-ComponentUpdate.py game --previous-catalog Builds/LauncherRelease-<prev>/assets/update-catalog.json
     --previous-manifest Builds/LauncherRelease-<prev>/assets/game-manifest.json --out Builds/LauncherRelease-<n> --version 0.<r>.0 --build <n> --notes "…"`.
  3. `python Tools/Publish-LauncherRelease.py Builds/LauncherRelease-<n>` (dry run), then add `--publish --confirm-repository danemoll-jpg/seven-releases`
     (becomes Latest; `--resume-draft` if the draft isn't listed yet).
  4. Starter zip for new players: `python Tools/Package-LauncherStarter.py --release Builds/LauncherRelease-<n> --out Builds/LauncherStarter-<n>`,
     then publish it the same way (never Latest; after step 3).
  5. **Disk space (Dan, 2026-11-30):** keep only the newest local release folder. After a release is published, copy the previous
     one's `INVENTORY.json` and `assets/*.json` to `Builds/ReleaseCatalogs/<prev>/` and delete `Builds/LauncherRelease-<prev>`
     (the published copy on GitHub is untouched; the next update only needs the newest folder). Old build logs and capture
     folders from finished rounds can go too. Builds 800–2015 were cleared this way (about 50 GB).

## Kyle's art gallery (TV on the saucer) — how to add or change art
- The art lives in `Art/Gallery/` (Git LFS) with `Art/Gallery/gallery.json`: one line per image, in display order:
  `{ "file": "kyle_new_piece.jpg", "title": "Short plain title", "include": true }`. `include` is required
  (`false` hides a piece without deleting it). The credit line ("Art by Kyle G Anderson") is the `credit` field at the top.
- **Add a piece:** copy the .jpg/.png into `Art/Gallery/`, add its line to `gallery.json` where it should appear
  (watch the commas), then **Build everything** (above). The builder copies `gallery.json` + every included image into
  `Unity/Assets/StreamingAssets/Gallery/` and so into the exe's `SevenDemo_Data/StreamingAssets/Gallery/`.
  Reorder = move lines; hide = `"include": false`; rename = change `title`. Any size/aspect works (shown grayscale,
  never stretched, downscaled to 2048 px on the long side when loading).
- **Without a rebuild:** the game reads `Unity\Builds\Seven\SevenDemo_Data\StreamingAssets\Gallery\gallery.json`
  and the images next to it every time the saucer scene starts, so dropping a file into that built folder and adding
  its line to that built `gallery.json` shows it on the next launch. That copy is overwritten by the next build, so
  make the same change in `Art/Gallery/` too. (Only included images are copied: to switch a hidden piece on in the
  built copy, also copy its file there.)
- Controls on the saucer: walk to the TV in the back nook → A / E "View art"; ← → / LB RB / d-pad / left stick
  = previous / next; Y / F = full view; B / Esc = leave. Code: `GalleryTV.cs` (runtime), `FightDemoBuilderGallery.cs`
  (nook, screen, sofa), shaders `Assets/Gallery/SevenGallery*.shader`.

- **Round 10 — the galley scene (scene 10, Docs/DIALOGUE.md; replaces the old scenes 10–12)**: cutscene in
  `Chapter1Aboard.cs` (`Galley()`; camera: over-the-shoulder both ways on speaker changes, eye close-ups on the key
  lines (`_eyeLines`), two-shot for silences; `CloseUpFocus` = Bokeh DOF from the `Assets/Atmosphere/Galley_Focus.asset`
  profile, which also keeps URP's DOF shaders in the build); 7's arm moves = `SevenTableIK` (IK pass), the cat's eating /
  lean / tilt / ear = `CatPoseOverlay` (ear bones `earL`/`earR` from `cleanup_cat.py`); set = `FightDemoBuilderGalley.cs`
  (tulip table + seats, plate, raised cat feeder, porthole with the Moon). After the scene: objective "Set course for
  Venus", free exploration (Continue starts here); X "Set course" at her galley seat = placeholder (Moon falls away,
  "Chapter 2 — Venus (coming soon)").
- **Dodecahedron** (hand-held, 15 cm, pale stone + faint edge lines, no bloom halo; QF7 glow 0.35 / table 0.3): `ElarimShape.cs`.
  QF7 flow: objective "Take the shape" from entering the chamber; walking up to it (no prompt or button) plays the
  vision as she touches it; she holds it when the vision ends, then puts it in a pocket (`CarriedShape.Where.Pocket`:
  shape, pouch and light all hidden). In the galley she takes it out of the pocket and sets it beside her plate.
  **The lock** (round mechanism, right of the door as in the vision) is buried under a collapse in the present
  (`LockRubble`, `FightDemoBuilderLunarDoor.cs`; ground obstacle). After the vision: "Uncover the lock" (RT telekinesis)
  → "Open the door" (X). The doorway opens only after that (`Docs/TRIGGER-AUDIT.md` rows 14–17).
  **Elarim marking = placeholder** `Art/Marks/elarim_mark_placeholder.png` (`Tools/Model/make_elarim_mark.py`; swap the
  PNG or `MoonLayout.ElarimMarkFile`) — OPEN until Kyle designs it.
- **QF7 cameras / life** (check-run lines):
  - Follow camera (`ChapterCamera.Place`): pulls in or swings round when her body is hidden, and fades collider-less
    props in the way → `follow camera (QF7): … hidden in N of M follow frames`.
  - Cutscene framings in the chamber: `Chapter1Director.FrameHer` (clear lines incl. props and rib meshes, never from
    behind; nothing found = follow view, with the rejection counts) → `framing '<beat>'`. The ruin column south of the
    alcove was moved to (19.15, −37.45) so the alcove beats have a side view.
  - Galley seat: `SaucerSeven.SeatHips` pins her hips to the seat → `SEAT CHECK (QF7)` (frames off the cushion or
    > 5 cm must be 0).
  - Galley cat: plain low bowl, front crouch + paw IK (`CatPoseOverlay.Crouch/PawBack`), and he looks at her when he
    speaks → `cat at his bowl` (paws outside the rim).
  - Head and gaze life: `SevenTableIK.Alive/Talk`, plus the emotion clips `sit_idle`, `sit_talking`, `talking` (from
    `Art/Mixamo/7/emotion/`, copied by Build everything).
  - Galley camera: medium shots, push-ins and reaction holds; no face close-ups.
- **Saucer exterior = silver** (Round 10, replaces the dark hull): materials `Saucer_hull` / `Saucer_under` in
  `FightDemoBuilderChapter1.cs`; `SaucerProbe.cs` = realtime reflection probe riding with the ship (layer 22, never sees itself).
- **Logo: "7" + THE OBSERVER in Arial Bold (image); UI font Liberation Sans if needed.** `python Tools/make_logo.py` →
  `Art/Logo/logo_7_observer{,_white,_dark}.png`, `logo_7.png` (+ `Unity/Assets/Resources/Logo/`); Arial's .ttf is never
  copied into the repo or a build. Used by `Logo.cs` (main menu title, pause header) and `Tools/make_launcher_art.py`
  (cover, icon, poster). UI text stays on Unity's built-in LegacyRuntime font (Arial-metric); bundle Liberation Sans
  Bold (SIL OFL) only if a font must ship.

## Where things stand
**QF77 (2026-12-14): 1.1.0-rc37 (build 2044, `game-2044`) PUBLISHED, Latest + `starter-2044` - VEN_C11_07 re-voiced: 7 "Someone offering a seed. Like they'd been
waiting a long time." (the Venus debrief). Status in `TODO.md`.** Rule learned: `Publish-LauncherRelease.py` hit the unlisted-draft `StopIteration` on both the game and the starter
this time - `--resume-draft` each time (check the draft with `gh release list` first).
**QF76 (2026-12-14): 1.1.0-rc36 (build 2043, `game-2043`) PUBLISHED, Latest + `starter-2043` - Europa's escape: the fireball fills the tunnel 4-5 m behind her the whole way
and bursts out of the mouth after her (`EscapeFireball.cs`, `EuropaDirectorQF76.cs`, `SevenFireball.shader`, `FightDemoBuilderEuropaQF76.cs`, log `BLAST CHASE (QF76 3)`; switch
`-escapeseq` = a capture every few frames of it), s03_C3 + VEN_C09_03 re-voiced, the seated talks (`CatFaces`), BIA_07_N4 held, the player's pauses (`NaturalPad.Why`, `PAUSES (QF76 4)`).
Status + "QF77: leftovers" in `TODO.md`.**
Rules learned: **a coroutine that moves the bike must re-seat her after the move** (`Seven.RideSeat(Bike)`): at 20 m/s one frame's lag puts her 40 cm off the saddle. A mesh built in
world space has its origin at 0: find it by its renderer's `bounds.center`. A marker that moves on when she is within r m needs a player that walks closer than r (the finale's sneak stood
still 0.3 m short). A fireball in an empty dark tunnel reads as a ball: give the tunnel ribs and lamps that rush past. A look-at fix: check WHOSE head the log line measures (the speaker's,
here Panther's). Walkthrough of some chapters only: record from a new save and stop at the first reused chapter; the finale alone = `-finplay -natural -record` (starts at the console, like the
whole game's file 08).
**QF75 (2026-12-13): 1.1.0-rc35 (build 2042, `game-2042`) PUBLISHED, Latest + `starter-2042` - the vision touch from outside the holder's footprint in every
chapter (`VisionTouchRise.cs`, `HandClearCheck` on the touch, forearms and fingers), Viper's cell solid (`MarsDirectorQF75.cs`, `CELL SOLID`), her elbow on its own hinge in and out of
the pocket (`ArmNatural.cs`, `ELBOW NATURAL`), the camera turns to what a line is about (`SubjectLook.cs`, `LINE LOOK (QF75 4)`), and the walkthrough player (`NaturalPad.cs`:
`STUCK STOP`, runs long stretches; `BossPilot`: `OBJECTIVE FOLLOWED`; on with `-record` or `-natural`). Status + "QF76: leftovers" in `TODO.md`.**
Rules learned: **a repeat usually means the check watched the wrong moment or the wrong part**: the pedestal clip was in the touch while only the take was measured, in her forearm
while only the hand bones were tested. "Doesn't clip" is not "looks natural": check the joint's own range too. A pass that changes from run to run is not a fix: her idle sway decides
it, so read the trace for the cause. Collision copied at load is copied in the pose the thing has at load (the raised gate). Never put a held camera among things that
swing. After a fix that changes a pose or a shot, test every crystal and run the whole finale before the second full build, so the proof repeats only once.
**QF74 (2026-12-13): 1.1.0-rc34 (build 2041, `game-2041`) PUBLISHED, Latest + `starter-2041` - Chapter 1: the fallen grate, her first telekinesis, in front of the cat before the
float joke (`Chapter1DirectorQF74.cs` `GrateInTheWay`, log `FLOAT JOKE`), and the Moon crystal that brightens, hums and draws her (`CrystalAnswers` / `CrystalCallsHer`, logs
`CRYSTAL ANSWERS` / `CRYSTAL DIMS`; `VisionTouch.Into(..., surprise: true)` = a slow reach, a start, no vision pose). Status + "QF75: leftovers" in `TODO.md`.**
Rules learned: **moving scenery changes where the wall push puts her**: run SELF CLIP again after it (`-moonhold right,ahead` tries where she holds the crystal). **Before adding a lure, look from where the player enters**: the Moon crystal was behind a column from the door since Round 9. `FrameGroup` (a framing that
holds several points, chosen with `ViewPick`) for any new held shot. `-onlyscenes moon` = Chapter 1 + the player in ~2.5 min.
**QF73 (2026-12-12): 1.1.0-rc33 (build 2040, `game-2040`) PUBLISHED, Latest + `starter-2040` (rc32 + her pocketing hand follows a wall's push) - the plain pocket (`Satchel.cs`: right hand, right hip,
no clasp; check `SELF CLIP`, `SelfClip.cs`), the inside that grows (`SatchelInside.cs`, `IMPRESSION FIT`, `LOOK INSIDE COUNT`), the finale's crystals handled
once (`FinaleDirectorQF73.cs`, `CRYSTAL HANDLING`) and no black after the warp (`SceneHandoff.cs` + `BlackWatch`, `BLACK SCREEN`). Status + "QF74: leftovers"
in `TODO.md`.**
Rules learned: **scene code (coroutines) runs BEFORE the wall push, the arm after it**: a target beside her body set in a coroutine must ride with
her body (`Satchel.PalmTo`), and is tested with a forced push (`-pocketpush 0.13,0` / `-0.13,0`), not only where a check run happens to stand.
**Test her against herself**: a check of a prop vs her body, or of her hands vs a prop, says nothing about her arm vs her own torso. Sort skin
points into arm and body by bone weight, never by distance. The wall push counts her own busy arm. A change to a shared hold's elbow fails Cattalus's
HOLD CHECK: pose the new motion in its own code. Let go of an old hold only once the new arm motion has the hand. A check that leaves out the ending must be told
where the ending starts (`BlackWatch.End()`). A test camera in a live fight must avoid the moving boss. A whole-game run on a busy PC can time out: compare its
`FRAME TIME` lines with the other run before blaming the game.
**QF72 (2026-12-11): 1.1.0-rc31 (build 2038, `game-2038`) PUBLISHED, Latest + `starter-2038` - the iris pouch (`Satchel.cs` rewritten: a 5 cm
clasp on her belt, the crystal clipped by the aperture plane `_PortalClip` / `_SevenPortalPlane` in `SevenDissolveLit`, the look inside with the
objective hidden `ChapterUI.HoldObjective`; logs `POUCH SMALL` / `IN POUCH`), the natural tear (`FinaleDirectorQF71.cs`: wells at her left lower
lid, rolls along her baked skin `SkinAt`, `TEAR CALIB`; FIN_10 nothing on her face; the teardrop crystal close-up), every memory-reel shot with the
memory look (`make_memory_montage.py` `SKIP` / `PREFER`, clips re-recorded). Status + "QF72 leftovers" in `TODO.md`.**
Rules learned: a moving prop (his rig) is not in `CameraOccluders`: a camera spot near it must test its renderers' bounds as well. A point light a
few cm off a lit floor whites out a close insert even at low intensity. A drop "on" a skinned face must be placed on the baked skin every frame
(vertices, not the bone): between vertices it sinks under the skin.
**QF71 (2026-12-11): 1.1.0-rc30 (build 2037, `game-2037`) PUBLISHED, Latest + `starter-2037` - the tear crystal (FIN_10 / FIN_11 / FIN_13,
`FinaleDirectorQF71.cs`, logs `TEAR` / `TEAR CRYSTAL`), Venus's great tree (`FightDemoBuilderVenusQF71.cs`, `VenusLayout.GreatTree*`,
`VenusDirectorQF71.cs`, `FIRST TREE`), the satchel (`Satchel.cs` replaces `RuneCase`: `RuneTake.Stow`, `SatchelInside`, `IN SATCHEL`, `SATCHEL CLEAR`).
Status + "QF72: leftovers" in `TODO.md`.**
Rules learned: a set-up coroutine started from `Start` dies for good if the object is switched off mid-wait (Venus hides 7 on arrival) - restart
it from `OnEnable` and fit on demand. A worn prop must clear the body in climbing and fight poses too, not just walking: try several push-out
directions. A close-up of a glowing thing on a lit floor whites out: dim the floor for the insert.
**QF70 (2026-12-11): 1.1.0-rc29 (build 2036, `game-2036`) PUBLISHED, Latest + `starter-2036` - Dan's 7 fixes (s08_02_cat = Dan's own take,
protected from re-voicing by `Tools/Voice/own_takes.json`; Mars's climb reason `MarsDirectorConduit.WhyClimb`; the Venus flyer distraction
`VenusDirectorQF70.cs` + `FLYER WATCH`; every crystal taken by telekinesis from past the holder's footprint, `RuneTake` + `Footprint` + `HAND
CLEAR` on a vertical volume; softened memory lines; the Archive's living witness `FinaleDirectorQF70.cs`; MAR_06_H5). Status, the walkthrough and
"QF71: leftovers" in `TODO.md`.**
Rules learned: a Venus Panther has no `CatPoseOverlay` (add one for a scripted look, or the head turn is invisible). `-onlyscenes finale` builds
the Scree as Y Bot placeholders: never publish after it, do a full build. A gate shot filmed through a pack of racers needs a clear pack
(`GcCaptureRun.PackClear`): the races aren't step-identical between runs.
**QF69 (2026-12-10): 1.1.0-rc28 (build 2035, `game-2035`) PUBLISHED, Latest + `starter-2035` - Dan's 28 small fixes (crystals taken once,
`CrystalWatch` / `HandClearCheck`; the vanish view hides the whole ship + a look-out in the world; one arrival order `ArrivalOrder`; Europa's
bore + the base blast from 288 m; Tunneler fights on the new rig; carved wall names; the Received montage as clips `Tools/Run-ReceivedCaptures.ps1`;
re-voiced lines; the Scree elder's new voice). Status, previews and "QF70: leftovers" in `TODO.md`.**
Rules learned: a skinned mesh's renderer bounds can be metres too big - measure a body from its bones. A check that watches a crystal must
know about its own scripted moves (`CrystalWatch.Carry`). A new vehicle or prop moves other shots' subjects: frame them with `ViewPick`.
**QF68b (2026-12-09): 1.1.0-rc27 (build 2034, `game-2034`) PUBLISHED, Latest + `starter-2034` - no pop-up notes in a race either (`GcHud` note box gone; check `GC POPUPS (QF68b)` in `-gcqf68`).**
**QF68 (2026-12-09): 1.1.0-rc26 (build 2033, `game-2033`) PUBLISHED, Latest + `starter-2033` - no captions in Grand Circuit races (the voices
still play), the finish bar in `GcHud` (lap ticks, chequered flag, her marker, the rivals' dots, the distance left). Check `-gcqf68`. Status in `TODO.md`.**
Rule (Dan, QF68 + QF68b): **no text pops up in a race, ever** - no captions of the racers' or the announcer's lines and no event notes ("Final lap", "Shortcut", "Slick!"). Only fixed readouts (place, lap, time, speed, pickup, countdown / result, the finish bar, the Seeker's distance). Check `GC POPUPS (QF68b)`.
**QF67 (2026-12-09): 1.1.0-rc25 (build 2032, `game-2032`) PUBLISHED, Latest + `starter-2032` - Viper's race line a normal line again
(QF65's boss beat removed, `GcBossBeat` gone), 8 racers per race with the track's home-world racer (`GcStats.Home`, `GcSave.Field`, the
title page's "Racers per race" 6 / 8 / 13), Normal re-tuned for 8 (AI pace 0.925-0.96). Status in `TODO.md`.**
Rule learned: the field's draw order sets the AI's skill (the first slot is the strongest) - anything forced into the field goes into a random
slot, never first. A racing-only change still gets run A + the gate, but they don't have to be long: run A took 29 min.
**QF65 (2026-12-09): 1.1.0-rc24 (build 2031, `game-2031`) PUBLISHED, Latest + `starter-2031` - the racers fixed (the Bridge Crew under their canopy,
the Tunneler facing his drill, the Wormmaster in his throne: `qf64_points.json` + `GcVehicles` scales), Viper's boss beat when a player passes him
(`GcBossBeat`: slow motion, a framed close-up, his re-voiced line), the Cetacean's cockpit lens in its tank (`GcTankSwimmer.EyeInTank`), engine
sounds (`GcEngineAudio`, five `gc_engine_*` loops), Europa's bore (the intact wall swapped, `EuropaDirector.TunnelerIceWall`; `Strata(..., clipX)`),
the rig's work lamps (`TunnelerDrillRig.WorkLamps`). Check `-gcqf65`. Status + "QF66: leftovers" in `TODO.md`.**
Rule learned: finding a scene object by name at runtime (`Transform.Find`) silently fails when the builder parented it elsewhere: wire it to the
director at build time and log whether it was found.
**QF64 (2026-12-08): 1.1.0-rc23 (build 2030, `game-2030`) PUBLISHED, Latest + `starter-2030` - Dan approved the 12 Meshy models: every Grand Circuit
racer but 7 / Duchess drives their own vehicle (`Tools/Blender/qf64_export.py` -> `Art/Export/qf64/`, rider points `Tools/Model/qf64_points.json`
+ grids `Tools/Model/qf64_grid.py`, builder `FightDemoBuilderGrandCircuitQF64Own.cs` / `GcOwnVehicle`, the drill cone `GcDrillSpin`); 13 racers,
8 race at once (`GcStats.FieldSize`, `-gcfield n`); the Venus flyers (`FightDemoBuilderVenusQF64.cs`, wings on pivots in `VenusFlyer`) + VEN_C01_05-08
back; the Tunneler's drill rig in Europa §11 and FIN_08 (`StoryDrillRig`, runtime `TunnelerDrillRig`). Status + "QF65: leftovers" in `TODO.md`.**
Rules learned: the blob check never allows a NOISY shape (a Meshy mesh's rough piece): split a generated model so no round part stands alone
(the aquarium's glass dome stays joined to its tank). `Run-ImageGate.ps1` needs Python on PATH too (`-Reuse` re-scores without new runs).
**QF63 (2026-12-08): 1.1.0-rc22 (build 2029, `game-2029`) PUBLISHED, Latest + `starter-2029` - Dan's answers on the story sweep (QF62 applied,
68 lines re-voiced, "crystal" everywhere, "Kyle G Anderson"), the credits' grey band on the right again, 7's closing lines over
`kyle_7_peak_sun.jpg` (the "Thank you" piece gone). Status, where each changed line plays and "QF64: leftovers from QF63's checks" in `TODO.md`.**
Rules learned:
- `Tools/Voice/line_text_match.py <ids> --out <txt>` transcribes re-voiced lines (faster-whisper small.en via ffmpeg) against their subtitles.
- A `HoldPose` hold is let go after ~1 s when the game counts the moment as player control (an objective already up): set
  `QF30Watch.HoldAllowed = true` around a scripted hold inside a talk, and false after.
- From Git Bash, `Tools/Run-Check.ps1` needs `-Exe` given explicitly (`$PSScriptRoot` is empty there).
- Never run two check runs at once (the shared `seven_test_*` keys): whole-game A and B run one after the other (~1 h).
- A gate run with `-stopafter` only covers the shots it reaches: when a round moves a chapter's timing, new shots enter the gate. Fix them
  (`ViewPick`, a declared subject); never add them to the baseline.
- If a script says "Python was not found", the Windows Store alias is ahead on PATH: put `C:\Users\danmo\AppData\Local\Python\bin` first.
**QF61 (2026-12-08): 1.1.0-rc21 (build 2028, `game-2028`) PUBLISHED, Latest + `starter-2028` - the Wormmaster's own track (`venus_wormmaster`, intro +
seamless loop from `Tools/Music/make_gc_loops.py`, which now also takes story songs), the Asteroid Foundry race's own `gc_asteroid`, the credits' music
list; the story sweep is "QF62: story sweep findings" in `TODO.md` (for Dan to pick). Status in `TODO.md`.**
Rules learned: a build that exits in seconds with code 198 = Unity's license (the Hub signed out) - Dan signs in, nothing else. **Nothing a check
run waits on before a race / scene starts may run on the real-time clock** (QF60's announcer welcome did: every Grand Circuit race started at a
different game time and the gate's corkscrew shots varied) - in `DemoBoot.Deterministic` runs wait game time.
**QF60 (2026-12-06): 1.1.0-rc20 (build 2027, `game-2027`) PUBLISHED, Latest + `starter-2027` - 7's top speed = the field's average (51.8), the
racer select's bars from 0 to the field's max (`GcStats.MaxTop` ...), the Cat-a-tron's announcer in every Grand Circuit race (`GcVoiceAnnouncer.cs`:
lines `GC_ANN_*` in `gc_lines.json`, voice "TeedOff Barker" = the story's Announcer - there is no ElevenLabs voice named "Announcer"; a short queue
for his big calls on the audio's real-time clock, `GC ANNOUNCER (QF60 2)` per race). Status in `TODO.md`.**
Rules learned: anything timed against audio runs on `Time.unscaledTime` - check runs step game time faster than real time (`-nodeterministic` = a
real-speed check run); in one frame, handle the announcer's event before the racers' chatter, or the chatter takes the voice first.
**QF59 item 3 (2026-12-05): 1.1.0-rc19 (build 2026, `game-2026`) PUBLISHED, Latest + `starter-2026` - the Grand Circuit difficulty (Easy / Normal /
Hard, `GcDifficulty.cs`: every number; Hard = the AI as before, `GcAI.Tune` null; mistakes `GcAI.MistakeTick`; the title page + Settings row
`GameSettings.RaceDifficulty`). Measure: `-gcdifftest [-gcraces n] [-gcdifflist ...]` (`GcCaptureRunQF59.cs`, ~11 s a race, views off); tune
without a build: `-gcnormal` / `-gceasy`; `-gcdifficulty <level>` for any check run. Numbers in `Docs/RACING_MODE.md` and `TODO.md`.**
Rule learned: a win rate from 14 races swings by 20-40 points between runs at nearly the same setting - tune on the median time gap to the
best AI, then confirm the win rate.
**QF59 items 1-2 (2026-12-05): 1.1.0-rc18 (build 2025, `game-2025`) PUBLISHED, Latest + `starter-2025` - launcher build 2: the progress screen,
the game always starts after an update, the self-update waits (Steam), the game swaps in a newer signed launcher (`LauncherSwap.cs`,
`-sevenLauncherBuild`). Test: `python Tools/Test-LauncherUpdate.py --starter <prev starter zip> --out <abs dir>` (6 scenarios). Item 3 (race
difficulty) still open in `TODO.md`.** Rule learned: a launcher change reaches old installs through the OLD launcher's code first - test the update
with the previous starter's own launcher, not just the new one.
**QF58 + Trailer T2b (2026-12-05): 1.1.0-rc17 (build 2024, `game-2024`) PUBLISHED, Latest + `starter-2024` - VEN_B01_13 "Surprise."; the "In a
world..." trailer re-cut (Panther grows in front of the camera: ClipRecorder `<name>@trcat`, `Run-TrailerT2Captures.ps1 -Only t2bvenus`). Status in `TODO.md`.**
**QF57 (2026-12-05): 1.1.0-rc16 (build 2023, `game-2023`) PUBLISHED, Latest + `starter-2023` - Panther's 11 warmer lines (+ 3 of 7's replies),
re-voiced; status in `TODO.md`.** Rule learned: the voice generators' `--only <ids> --force` re-voice single lines; `faster_whisper`'s own
decoder fails with this `av` version - decode with ffmpeg to a float array first.
**QF55 (2026-12-05): 1.1.0-rc15 (build 2022, `game-2022`) PUBLISHED, Latest + `starter-2022` - Dan's Steam Deck playthrough (36 items incl. the
combat overhaul). Status, the Panther tone list and "QF56: leftovers from QF55's checks" in `TODO.md`.**
- **Videos ship as VP8 WebM** (`FightDemoBuilderQF55Video.LoadVideoWebm`: every `Assets/Video/*.mp4` is converted at build, cached in
  `Unity/Library/SevenWebmCache`, not in git); `VideoWatch` logs `VIDEO FORMAT (QF55 3)` per clip played. Never load an MP4 VideoClip
  directly (Proton has no Media Foundation). Build checks VIDEO FORMAT + SCREE SOUND.
- **Shared code:** `GcVoice` (preload at the grid, events incl. trash talk, `GC LINES`), `GcRacer` wall bounce (`GC WALLS`), `EyeFit`,
  `CaptionFit` (`-captionfit`), `ChapterUIMarker` (the objective marker), `ChapterSevenMoves` / `FightFeel` / `FightMoveTips` /
  `ChapterUICombo` (the combat overhaul, `COMBAT (QF55 36)`), `AnalogMoveStats` (`-analogmove` in check runs), `MoonApproach.Dress /
  DiscTexture` (one Moon), `ChapterCamera.HangPitch`, `Tools/Voice/design_voice.py`, `Tools/Voice/speaker_match.py`.
- **Rules learned:**
  - **A voice script that skips existing files keeps old takes under new text** (FIN_04's QF40 rewrite never reached the audio): re-voice
    with `--force` whenever a line's text changes, and transcribe (local faster-whisper small.en; the ElevenLabs key has no speech_to_text).
  - **A Quad's visible face is -forward**: the Cat-a-tron filmed its mark from behind for 30 rounds. Look at the frame, not the name of the shot.
  - **Borrowed clips can lift a body off the floor** (the YBot get_up and the Elarim kneel put Viper's mesh 5 m up): check the body's bounds.
  - **Check runs' auto shot-follow can steal a held shot** (`ChapterCamera.AutoFollowOff` around a staged beat).
  - A mesh built in world space (transform at the origin) is moved by its bounds, not by setting its position.
  - Never `git add -A` generated video: `Unity/Assets/Video/**/*.webm` is ignored now.
**QF53 (2026-12-04): 1.1.0-rc14 (build 2021, `game-2021`) PUBLISHED, Latest + `starter-2021` - the Grand Circuit tuning (Dan's items 1-11; racing mode + the main menu's
hidden code only). Status, numbers and "QF54: leftovers from QF53's checks" in `TODO.md`; the mode's rules in `Docs/RACING_MODE.md`.**
- **Code:** `GcGameQF53.cs` (pickups by place / gap, Seeker / Bolt / Slick, boost pads, shortcut signs + posts, the press gate boost),
  `GcRacer` (Comet, wobble / slide, `ResetToTrack` + the automatic resets), `GcCam` (far / close / cockpit, look back, streaks), `GcShowroom`
  (racer select turntable), `GcIcons`, `GcUnlockCode` (developer-only; Dan 2026-12-14: no longer secret from Kyle - keeping it out of public notes is optional), `GcCaptureRunQF53.cs`.
- **Install artwork (item 11):** `python Tools/make_install_art.py` -> `Art/Launcher/Install/` (from the posters); Build everything copies it
  to the build's `Artwork` folder; `InstallArtwork` (game, launcher starts only) copies it into the main Seven folder; the starter packager
  puts it in the zip. Starter rc14: `https://github.com/danemoll-jpg/seven-releases/releases/download/starter-2021/Seven-Starter-1.1.0-rc14.zip`.
- **Switches:** `-gcqf53 [-gcraces n]`, `-gcshortcuts`, `-gcresettest`, `-gccamtest`, `-gcsplit -gcsplittrack lunar`, `-gcunlocktest`;
  `-noqf53` = rc13's rules (before numbers); `-gcpad t,kick` / `-gccutpad t,kick` tune pads without a build.
- **Rules learned:**
  - **Every set of the Grand Circuit sits round the same origin as the story level its atmosphere came from:** a story level's fog glow
    can land on a racing road (the Lunar Loop's "wall" was a 180 m glow under the start tunnel). Check new atmospheres for that.
  - **Races with no player camera run many times faster than real time** (a 2-lap race in seconds): waits in check runs must be game
    time, not real time, or the captures land far from where intended.
  - A one-lap test race can end while the test waits for a feature: give tests enough laps, and stop waiting when the race is over.
  - **Never run any other check run while a whole-game run is going:** every test process shares the `seven_test_*` keys in the
    registry, and one holding an old copy wrote it back mid-run (run A found the mothership "done" without playing it and waited in
    Cattalus).
**QF51 (2026-12-04): 1.1.0-rc13 (build 2020, `game-2020`) PUBLISHED, Latest - Dan's items after rc12 (crystals, BIA_02 outside, FIN_12's
place names, the Cattalus race's third racer, repeated lines). Status and "QF52: leftovers from QF51's checks" in `TODO.md`. Playthrough
`Builds/Playthrough/rc13/`.**
- **Words:** the seven objects are **crystals** to the player ("memory crystals" from FIN_05_05 on); "rune" is only the code's name.
  `RuneWord` watches every on-screen text path (`ChapterUI` objective / hint / subtitle / titles / place card, `ControlsLegend` prompts);
  build check `RUNE WORD (QF51 1)` (FightDemoBuilderQF51Checks.cs) fails on "rune" in a data file's shown field or an on-screen text call.
- **Checks:** RUNE WORD, RACE FIELD (the story race has exactly 7 and Duchess), PLACE CARD SIZE, `BIA_02 (QF51 2)`.
- **Rules learned:**
  - **A prop that one system moves every frame is on screen for every other system too.** The Cat-a-tron's highlights racer flew the real
    course in every LateUpdate (QF28 4), so it raced in the story race as a second Duchess. Anything placed in a level for a screen to film
    must be switched off when that screen isn't showing it.
  - **A line that opens a repeating moment repeats with it** (Ratwing's partition call opened every phase-mark wait; the stun calls cycled).
    Set-up lines play once per fight; later moments get the next line or none.
  - A new held framing near a big body (an orb, the egg) can sit inside or against it: look at the capture (`bq51_02b` was 45 % white).
  - `BuildScenesFromCommandLine -onlyscenes audio` rebuilds the SFX / music banks (a new sound without a full build); `checks` runs QF51's
    global check. A player-only build after a full build of the same version takes ~3 min.
  - `-astplay -astcp n` waits at the star map at the end (it doesn't quit): give it `-stopafter`.
  - The Bash tool turns a double backslash into a single one even inside a quoted heredoc: write scripts with regexes (or escaped
    quotes) to a file with the Write tool and run that.
**QF50 (2026-12-03): 1.1.0-rc12 (build 2019, `game-2019`) PUBLISHED - Dan's rc11 review, first half (items 1-21; item 22 =
QF51 item 1). Status, why each repeat got through, "QF51: leftovers from QF50's checks" in `TODO.md`. Playthrough `Builds/Playthrough/rc12/`.**
- **Shared code:** `RuneSizes.R` = the one rune size (7.5 cm vertex radius) everywhere; `HoloDisplay` films onto the console's monitor
  (`ShipConsole.ScreenFeed`); `ViewPick` (pick a held framing by rendering each candidate small and measuring it like the gate);
  `ChapterUI.PlaceCard` (FIN_12 only); `GcSave.Lock` on a new game; `TravelPassage` `ArriveInSpace` + `WARP CLEAN`.
- **Checks:** FIRST MENU, RUNE SIZE, SET COURSE, EUROPA ORDER, NPC VS VEHICLE, GATEHOUSE / CONTAINMENT, HOLO ON THE MONITOR, VIEW PICK,
  WARP CLEAN, PLACE CARDS.
- **Rules learned:**
  - **A camera spot chosen by numbers is not checked until someone looks at the frame.** Three QF50 framings passed their ray tests
    and showed a chair back and a flat grey. Use `ViewPick` for any new held framing.
  - A screen's front is `Display.forward`.
  - A gate subject on a screen needs a point just in front of it (the screen blocks its own line).
  - Declare a gate subject right at the shot when other code may set one in between.
  - `BuildScenesFromCommandLine -onlyscenes` knows only the level scenes (no "saucer"): any one scene rebuilds the player with the
    runtime code.
**QF48 (2026-12-01): 1.1.0-rc11 (build 2018, `game-2018`) PUBLISHED, Latest - Dan's playthrough list part 7 (24 items) + the full
playthrough video (`Builds/Playthrough/rc11/`, git-ignored). Status, why each repeat got through, decisions, "For Dan to check (QF48)" and
"QF49: leftovers from QF48's checks" in `TODO.md`.**
- **Shared code (use it, never copy it):** `ChoiceView` + `Chapter1Aboard.ChoiceShot` (every destination choice has its own shot; the
  whole-game run fails a choice made blind), `GuideOrb` (a fixed A* trail; `SetRoute` / `Past`; `GuideOrb.Mark`), `VoiceLevel` +
  `Resources/Voice/voice_levels.json` (`python Tools/Voice/make_voice_levels.py` after any new voice line), `AmbienceDuck`, `QuietTime`
  (no world sound / ads / meows in a vision, a full-screen video or the meadow), `TableHands`, `TrophyCarry`, `BreathHold`,
  `AboardCutView` + `TriSet` (an aboard cut's framing held clear every frame; build check `CheckAboardCameras`), `TestSaveGuard`,
  `DialogueFraming.CatHead / CatTalk / During` (cats filmed at their eye level, re-checked through the line), `BossFight.KeepAmmo / DropIn
  / MaxClosed`, `PlaythroughRecorder` (`-record <dir> -noskips`; `Tools/Run-Playthrough.ps1` + `Tools/Video/finish_playthrough.py`).
- **Checks:** TEST SAVE ISOLATED, MEAL HANDS, CAPE PIN, GUIDE LIGHT / GUIDE SKIP (`-guideskiptest`), VOICE LEVELS, ABOARD CAMERA,
  CHOICE SHOT / CHOICE VISIBLE, ON THE BIKE, STUN OK, RUNE TAKES, AD ORDER, CAT CAMERA / CAT FACE, TROPHY CARRIED, QUIET, CREDITS ART,
  EAR TWITCH. `python Tools/compare_wholegame.py <old> <new>` lists shots that fail now and never failed before.
- **Rules learned:**
  - **A check that measures the wrong thing passes while the picture is broken** (item 19: height only; a bone-space direction read as a
    world one; lines cut to 0.9 s). Measure what the player sees, over the whole line (`-noskips`), and look at the frames.
  - **Look for what a model already carries before fixing a fit:** the capes kept "hanging low" for three rounds because the top of the old
    cape had stayed on the body (Round 13's split). Render the body alone.
  - **A rule in this file can carry a bug:** the BikeExit rule described QF45's beam, so the beam looked intended.
  - Animation clips with keys for a bone the code also turns: restore the bone's rest at the start of each `LateUpdate`, or the turns add up.
  - A test that forces something to photograph it must be left out of the count that checks it (the six forced ads in AD ORDER).
  - A test-only side camera needs clear lines to her feet and head, not just her hips.
  - Changing a mesh's `indexFormat` drops its triangles: set every submesh again afterwards.
**QF46 (2026-11-30): 1.1.0-rc10 (build 2017, `game-2017`) PUBLISHED, Latest - Dan's playthrough list part 6 (21 items: Europa, the
mothership, Cattalus, the finale). Why each repeat got through, decisions and "For Dan to check (QF46)" in `TODO.md`. Still open: "QF47:
leftovers from QF46's checks" there.**
- **`python Tools/compile-check.py`** compiles every script with Unity's own compiler, without opening Unity (~1 min). Run it before
  every build.
- **Shared code (use it, never copy it):**
  - `VideoHandoff.Cover / Reveal / DissolveTo`: every full-screen video; the next shot is ready before the clip goes.
  - `LandingRing`: only visible close to the pad.
  - `SeatSurface` / `SevenRestPoseSeat` / `SevenRestPoseFloor`: the sitting and kneeling fits.
  - `CatDrawnBody`: a cat's drawn body, its paws on the ground, its gait. `CatVocals`: every cat sound, with one shared cooldown.
  - `BlobShape` / `BlobWatch`, `MiningCrane`, `ChimeCurtain`, `ScreePose`, and `SaucerCamera.Clear / FreshView`.
- **Checks:** `QF46Watch.cs`, `QF46Geometry.cs`, `QF46Probe.cs`, `ScreenMountCheck.cs` and `FightDemoBuilderQF46Checks.cs`. They log
  SCREEN MOUNT (from behind and the sides), PAW ON SCREEN, DOOR SWEEP, SEAT CONTACT, WALK FACING, LINE TARGET, BIKE PARK CLEAR,
  VIDEO HANDOFF, ORBIT CLEAN and KIT CARRIED. `Tools/Run-WholeGame.ps1` prints every summary.
- **Files:** the mothership is in `BiavehDirectorQF46.cs` (the airlock climb), Cattalus in `CattalusDirectorQF46.cs`, the finale in
  `FinaleDirectorQF46.cs` + `FinaleLayout`. Each has an `Editor/FightDemoBuilder...QF46.cs`. The mothership reunion (BIA_12) is in
  `Chapter1AboardReunion.cs`: Panther in her lap, legs out (`SevenRestPose.LegReach`), logs `LAP ON THE FLOOR`.
- **FIN_10's hands:** logs `FIN_10 PALMS` / `FIN_10 SURFACE`. Check-run switches: `-oldnearest` (the old surface point) and
  `-fin10near <m>` (how close she kneels). Use both to reproduce the rc9 fault.
- **Rules learned:**
  - **Check what is drawn, not the name of the function that made it.** The blob check searched the editor scripts for `Lump(`; the
    finale's curtain was made at runtime by something else, and other shapes and materials got through too.
  - **Look at the picture as well as the number, and measure the right surface at the right scale.** One seat fit measured her shin
    and left her floating. Duchess's drawn body was measured at 80 % size (`BakeMesh(true)` already has the scale in it).
  - **A whole-game run fails unless the race result is the one wanted.** rc9's "win" run had lost, and nobody noticed.
  - **Anything set per director must be set in EVERY director:** the finale never gave her the arc blades she owns.
  - **A whole-game or gate run must see control come back.** The white screen after the galley was in rc9's captures (86.5 % white).
  - **Ride every route at normal speed too.** `-testspeed 2` (the whole-game runs, the gate) takes 0.04 s steps and jumps past thin
    obstacles: at normal speed the bike hung on the Mars drawbridge's chain and the arcade for 40-120 s, in rc9 as well. Lay a route
    out against ALL the geometry near it: moving one point moved the snag to the next corner.
  - **A setback must not repeat itself.** A race crash put her back one whole toy swing (3.2 s) earlier: the same toy hit her five times
    running. The toys from there to the one she hit now stay aside until she is past it (`CattalusRace.HoldAside`).
  - **The order of `Start` calls is not fixed:** `SaucerCamera.Start` leaves the camera alone once a scene holds it (`Hold`).
  - A build or test script must pass on the exit code of what it runs. The gate only checks the subject it is given: name it, and look.
  - `HoverBike.Held` (the bike takes no input in a talk: set in Mars, Europa, the asteroid, the mothership and Cattalus), `MarsDirector.GoUnseen` (moves a person out of view).
  - Never edit scripts while Unity builds. Very long heredocs fail in Git Bash: write the script to a file and run that.
  - **The gate and both whole-game runs can pass with a key scene broken** (FIN_10 and BIA_12, builds 11-13). Look at the pictures.
  - **One clean run doesn't prove a fix for a fault that varies from run to run.** Reproduce it with the old code on the same build.
  - **If a gate failure changes between runs, find the cause.** Never re-run until it passes, change a limit or add to the baseline.
  - A nearest-surface function must return a point ON the body, not on a plane through it (`FurContact.Nearest`). A contact check that
    only uses the nearest point passes a floating body.
  - A camera placed from where the bike stops can end up inside rock (`ClearAhead`). A ray can't tell when a camera is inside a prop:
    use `RideProbe.Overlap`.
  - After a reverse-angle shot, use `Seven.Place` + `Cam.SnapBehind` so play starts facing the right way. `Place()` frees her, so call
    `Lock(true)` after it in a scene.
  - A component switched off before its `Start` has nothing set up: find what it needs when it's used.
  - Journeys start with `CloseUpFocus.AllOff()`.
  - Stopping a background task leaves its child scripts running: check that none are left before the next test. Two at once spoil both.
  - If publishing stops with `StopIteration`, the draft exists but isn't listed yet: check it, then use `--resume-draft`.
**QF45 (2026-11-29): 1.1.0-rc9 (build 2016, `game-2016`) PUBLISHED, Latest - Dan's playthrough list part 5 (16 items, Europa + the
asteroid). Status, causes, decisions and "For Dan to check (QF45)" in `TODO.md`.**
- **Shared code (use it, never copy it):** `RuneTake` (take a rune + `RuneCase` + the exit check), `BikeExit.IntoHold` (every chapter's bike
  exit), `Cetacean.TalkTo`, `ChapterSevenClimb` (climb clearance + holds IK; `OnWall` / `OnTop`), `ChapterSevenDodge` (four code-driven dodges),
  `QF45Watch` (DIALOGUE CAMERA, VANISH, SCREEN MOUNT, `BossEndMove`, `LineTarget`), `StrokeLog`, `MountedScreen`, `ConsoleGlow`, `QF45Fx`, `Halo`.
  Editor: `FightDemoBuilderQF45.cs` (`Shard`, `EuropaGrowth`, `BaseConsole`, `ScreenBank`, ...; `EuropaTunnelerHangs`).
- **The Machinist:** `MachinistClamps.cs` (lure -> his arm in the jaws -> X at the control, 3 clamps; `LastNeedsObjective` / `FinishHeld`
  in `BossFight`), couplings in `MachinistRig`, the rolling cradle. The diverter climb: `AsteroidDirectorDiverter.cs`.
- **Rules learned:**
  - **Never put code after a `//` comment on the same line.** This has now happened twice: the clamp rigs' `Save` (QF21 - QF45: the
    machines were never drawn) and the hand IK's reach check (QF23 - QF38).
  - `SevenTableIK`: "at rest" is tested BEFORE the weight is stepped. QF38 tested it after, so every vision touch missed until QF45.
  - **A logged "must be ..." that fails nothing gets ignored** (the vision touch, QF38 - QF44). Read those lines in every whole-game run,
    and look at the capture: the number can measure the wrong thing (the asteroid's ring counted as the rune).
  - Check-run frames are 0.04 s long: compare speeds, not metres per frame. `BossEndMove` = a step out of nowhere, or over 30 m/s.
  - From Git Bash, quote Windows paths in single quotes (`'C:\...'`). Unquoted backslashes are eaten and leave a junk folder in the repo.
**QF44 + Trailer T1 (2026-11-28): 1.1.0-rc8 (build 2015, `game-2015`) PUBLISHED, Latest - Dan's playthrough list part 4 (9 items) + the trailer.
Status, decisions and "For Dan to check (QF44 / T1)" in `TODO.md`.**
- **Shared:** `TravelPassage.Fold` fades to black on the destination before the camera goes back (warp -> arrival, `WARP -> ARRIVAL (QF44 1)`);
  `VehicleProbe` (an NPC vehicle's pose on the ground + `VEHICLE PATH (QF44 2)`: its body vs the level, its pitch vs the slope);
  `DialogueFraming` counts lines whose speaker is not in the scene (`SPEAKER NOT IN THE SCENE (QF44 5)`) and never treats the speaker's own model
  as another big body; Venus registers its speakers; the lap stroke only with Panther really in her lap (`STROKE REACH (QF44 9)`).
- **Mars:** the climb under the old bridge (`MarsDirectorConduit.cs`, `MarsLayout.Pier*` / `Frieze` / `BrokenStair*`, the drawbridge-winch climb
  gone from `ClimbSection.Specs`), Viper on his platform for MAR_06_D1 (`ShowViperWatching`), the jammed span section (`HoldAndSwing`, TK
  prompt only while looked at: `Telekinesis(..., lookOnly)`), the temple's two separate symbols + `SymbolJoin`.
- **Trailer:** `python Tools/Video/make_trailer_audio.py` (the `Trailer_Announcer` voice + impacts -> `Art/Promo/trailer_audio/`),
  `powershell -File Tools/Run-TrailerCaptures.ps1` (`ClipRecorder` "<name>@tr": the scene camera at 1920x1080 / 30 fps, `-trailerfps`) ->
  `Builds/Trailer/clips/`, `python Tools/Video/make_trailer.py [--only full|30|vertical]` -> `Art/Promo/trailer_7_the_observer.mp4`,
  `trailer_30s.mp4`, `trailer_vertical.mp4` + `edl_<cut>.txt`.
- **Rule learned:** `Tools/Run-Check.ps1` starts the exe in its own folder - give `-Out` an ABSOLUTE path (a relative one wrote the run into the
  game folder, which would ship with the release).
**QF43 (2026-11-28): 1.1.0-rc7 (build 2014, `game-2014`) PUBLISHED, Latest - Dan's playthrough list part 3 (23 items). Status, decisions and "For Dan to check
(QF43)" in `TODO.md`.**
- **Venus:** `VenusDirectorQF43.cs` (the pulse clock `AmbientPulses` / `PulseNow`, the holding cell `EnsureCell` / `LiftIntoCell` /
  `CloseCell`, C12 re-staged at the cage with the projection), `VenusDirectorDescent.cs` (the way down round the jammed root gate:
  `VenusLayout.CutX0..` slot, `CutLip` / `ChasmJump` / `CutLedgeDown` / `CutSlabStep`, the gate's inner release; `DescentBot`, logs
  `DESCENT (QF43 14)`), `WormmasterFight` (all three devices in phase 1, any order; `PilotOrder`; he defends from his perch), the cage's
  stems separate (`CageOpen`), she takes the real cube (`HoldPose`), `WarpToChamber` after C07, on the bike after C12.
- **Shared:** `ElarimCape` = a 5 x 3 verlet cloth re-skinned at load (top edge on the shoulder line); `RuneHolderCheck` (`RUNE vs HOLDER
  (QF43 19)`); `ClimbSection` specs with a `Lever` the story waits for (`Arm`, `LeverPulled`, `RunBot`, `BotActive` - the playtests pause
  for it): Mars's drawbridge winch, the mothership's bridge controls, the asteroid's junction 2 cab (NOT placed: no free ground there - the bike junction stays) (the optional view-climbs are gone);
  `MusicSystem.DuckFor`; `ControlDevice.Driven` / `PulseNow`; `ChapterSeven.Pace` (walk 2.0 / run 4.6 m/s, clips sped to match).
- **Saucer:** the galley's long window (`FightDemoBuilderGalley` `GalWin*`), the floor light ring flush in a channel (`FloorCove`), the
  exterior's glass band + glass floor panel (`Hull_WindowBand` / `Hull_GlassFloor`), small round stars in three brightness groups, the
  camera's clear colour near-black while travelling between worlds (`SaucerOutside.Show`).
- **Rule learned:** a `MoonTraversal.JumpLink` with `KeepLateral` (the default) needs a real `LateralClamp` - the default (0, 0) sends her
  toward x = 0 (the descent's chasm jump failed until it was set).
**QF42 (2026-11-28): 1.1.0-rc6 (build 2013, `game-2013`) PUBLISHED, Latest. The six ads have their DESIGNED voices (`Ad_Zoomies` …
`Ad_Box`, saved in the ElevenLabs library; the key now has voice_generation). No channel-change glitch: `CatatronScreen.FinishAd` lets the
running ad end, then the race ad (CAT_04) plays once (`race_ad_played` step). She keeps control while it finishes; Panther's CAT_04_P2
calls her back if she is over 9 m away. Status in `TODO.md`.**
**QF41 (2026-11-28): 1.1.0-rc5 (build 2012, `game-2012`) PUBLISHED: the Cat-a-tron commercials. Status in `TODO.md`.**
- `Tools/Audio/make_catatron_ads.py` makes each ad's sound: its own voice (Voice Design; blocked until the key has
  voice_generation, so premade stand-ins for now), the timed lines, effects, a music bed and the mix.
- In the game: `CatatronScreen` `Mode.Ads` (a shuffled rotation, ducked under lines) and `ChannelChange` (the glitch into the race ad).
- Wiring: `FightDemoBuilderQF41.CatatronAds`.
**QF40 (2026-11-27): 1.1.0-rc4 (build 2011, `game-2011`): Dan's playthrough list, part 1. Status, decisions and "For Dan to check
(QF40)" in `TODO.md`.**
- **Lines:**
  - Inserted lines get explicit ids in `Docs/DIALOGUE.md` (`**CAT [s01_07b]:**`), so the rest keep their numbers.
  - The TUNNELER speaker is supported.
  - `Tools/Voice/speak_text.json` = what is spoken when it differs from the subtitle.
  - `Tools/Voice/make_takes.py <id>` = several takes, word gaps / laugh length / energy measured, the best installed, the rest left
    in `Docs/Previews/qf40/<id>_takes/` for Dan.
- **Shared code:**
  - `GuideOrb` (THE guide light, every chapter; directors call `GuideOrb.Drive` from LateUpdate).
  - `ClimbSection` (the climbing section in Venus / Mars / the asteroid / the mothership; placed at load clear of every story place;
    `-climbtest` = two bots, logs `CLIMB TEST (QF40 3)`).
  - `BuildLunarDoorCore` (Chapter 1's door; the finale's twin).
  - `Strata` (layered rock, never `Lump` blobs for scenery).
- **Rules learned:**
  - The ground is one height per spot, and the first zone in `Ground.Zones` wins. A raised walkable zone over the floor must be
    inserted first and match its footprint exactly.
  - A wall climb goes all the way onto the top; a hang needs a grab or a hang-down.
  - Mars never installed its own traversal set (`MoonTraversal.IsMoonSet`).
  - The cat's scripted `GoTo` goes straight to its mark when it stops getting closer.
  - Check runs log `PANTHER WITH HER (QF40 7)`.
**QF39 (2026-11-27): 1.1.0-rc3 (build 2010, `game-2010`) - boss switches + Viper's three pylons (status + "For Dan to check (QF39)" in
`TODO.md`).**
- **A switch in reach ALWAYS takes the press, in every boss fight:**
  - one reach for every switch, `BossFight.NearUse`: the prompt at 3 m, the press counted to 4.2 m;
  - X is kept 0.35 s, and near an un-done switch it never strikes or lunges;
  - the switch is taken from any state (dodge / jump / flinch / block / strike) and gives 0.6 s of safety.
  The cause was QF19's hard 3 m reach plus the knockback: X became a strike whose lunge read as an evade.
- Proof switch `-usefiretest` (`BossPilot.UnderFire`): pad presses during every attack's telegraph / active moment, mid-dodge,
  mid-jump; summary `X OBJECTIVES (QF39 1)` (became an evade must be 0).
- **Boss objective texts + counters come from ONE table, `BossObjectives`** (directors leave `PhaseObjective` null). Build check
  `BOSS OBJECTIVES (QF39 2)` + `SWITCH REACH (QF39 1)` (`FightDemoBuilderQF39Checks.cs`). Viper = 3 pylons, all required.
- The finale's player-style run plays the confrontation on the virtual pad (`FinalePlaytest.FightPad`).
**QF38 (2026-11-26): 1.1.0-rc2 (build 2009, `game-2009`) PUBLISHED - Dan's full-playthrough blockers (status, the branch table, "For Dan to check
(QF38)" in `TODO.md`).**
- **The proof is now ONE whole-game run per order from a new save:**
  `powershell -File Tools/Run-WholeGame.ps1` (`-wholegame mars,asteroid` / `europa,biaveh -catlose`, `WholeGameRun.cs`). The chapter
  bots are chained on the real save, and a pilot plays the aboard part between them. It ends `WHOLE GAME (QF38): PASS`.
  The per-chapter `Run-FullGame.ps1` pieces fake their start state - investigation only.
- **New checks:**
  - `-branchaudit` (`BranchAudit.cs`: every completion order through the one set of branch selectors in `WorldFlags` / `ShipConsole`);
  - `HAND AUDIT (QF38 1)` (`HandAudit.cs`);
  - `WINDOW VIEW (QF38 7)`;
  - `TEMPLE ENTRANCE (QF38 3)` (build + run);
  - `ESCAPE AUTODRIVE (QF38 4)`.
- **Rules learned:**
  - `SaveGame.NewGame` clears EVERY chapter's save (the finale included) and the saucer's place.
  - A Scene Select session ends at the next story journey (`WorldFlags.UseOwnSaves`).
  - Every touch → vision → return ends in `VisionTouch.Finish`.
  - The blades sheathe when anything else takes her arms.
  - No "coming soon" card for a chapter that exists: the talk's destination is picked on the star map and the saucer sets off.
**Polish pass P3 + QF37 (2026-11-26): 1.1.0-rc1 (build 2008, `game-2008`) - the release candidate (story + Grand Circuit); 1.1.0-beta5
(build 2007) = QF37: a Scree on the Scrambler jet and Ratwing seated in the Jetstream (`GcRatRider`) replace the Machinist and Juniper. P3: the
gate baseline 31 -> 15 with real fixes, the open items worked through, a full start-to-credits run (10 / 10 pieces) and every racer x every
track (`-gcplayersall`). Status, decisions and "For Dan to check (P3)" in `TODO.md`.** Next: Dan plays rc1.
**Round 22 (2026-11-25): 1.1.0-beta4 (build 2006, `game-2006`) - Grand Circuit Stage 3: Dan's ShiftStorm jets (`Art/Source/shiftstorm/`,
monochrome + glowing accents: `Editor/FightDemoBuilderGrandCircuit3.cs`) and four new racers - Nela, Viper, the Machinist astride the
Scrambler jet (`GcSevenRider` scaled per rider: `K`, `Tuck`, `Pose`; `GcRider.controller`), Juniper in the Jetstream's cockpit; seven racers,
one of each per race; their lines in `gc_lines.json`. Status, decisions and "For Dan to check (Round 22)" in `TODO.md`.** Next: Dan plays beta4.
**QF36 (2026-11-25): 1.1.0-beta3 (build 2005, `game-2005`) PUBLISHED - the Grand Circuit's racing music: `python Tools/Music/make_gc_loops.py`
(ShiftStorm's loop finder) -> `Unity/Assets/Audio/Music/<name>_intro.ogg` + `_loop.ogg` (Git LFS; the bank takes *.ogg); `MusicSystem.Play`
plays a track with a `_loop` clip as intro + a sample-accurately scheduled loop body; `GcTrack.Music` / `MenuMusic` / `Song`; the song starts on
the first light; `-gcmusictest`. Muted check runs pause the listener (`DemoBoot`): the Grand Circuit's runs unpause it at volume 0.**
**Round 21 (2026-11-25): 1.1.0-beta2 (build 2004, `game-2004`) - Grand Circuit Stage 2: five more tracks (Venus Gardens, Mars Canyon,
Europa Under-Ice, Asteroid Foundry, the Mothership), one of each racer per race, the foundry's presses, the AI tuned against a human-like
driver. Status, decisions and "For Dan to check (Round 21)" in `TODO.md`.** Then QF36 + Round 22 (above).
**QF35 (2026-11-25): 1.0.0-rc9 (build 2003, `game-2003`) PUBLISHED - the Voice's one line in the chamber (FIN_13_V1, timed in
`FinaleDirectorQF31.RisenTogether`).** Iteration tools: `BuildScenesFromCommandLine -onlyscenes mars,finale` (only those scenes + the
player, after a full build of the same version), `Run-ImageGate.ps1 -GameDir <copy of a build>` (gate one release while the next builds).
**QF34b (2026-11-25): 1.0.0-rc8 (build 2002, `game-2002`) PUBLISHED, Latest - FIN_10's hands on him after the shrink (`SevenTableIK.OwnsArms`: `SevenRestPose` leaves those arms to
`SevenTableIK.SolveHeldArms`; the gather lifts his head onto her thighs; `InReach`). Status in `TODO.md` (QF34b).**
**QF34 (2026-11-25): 1.0.0-rc7 (build 2001, `game-2001` - above beta1's 2000: the launcher only installs a higher build) PUBLISHED, Latest
(rc2-rc6 + 1.1.0-beta1 retained). Status, why each repeat didn't hold and "For Dan to check (QF34)" in `TODO.md`.** code: FIN_10's hands bound to his
bones once + eased (`HandsOnHim`, `FurPalm` SmoothDamp correction; check `HAND MOTION (QF34 1)`), the memory montage
(`ClipRecorder` two-shot camera + `both_visible.txt`, `Tools/Video/make_memory_montage.py` -> `Art/Video/panther_memories_code.mp4`, fog border),
Europa's screen at 114 deg + `EuropaScreenWatch` / `EuropaScreenProof` (rays from the gameplay camera), one vertical column at the end,
the mining cranes / wall cracks / Chapter 1 gantry + sconces, `Chapter1AboardFinale.Approach`, the pedestal / table clicks, `FinaleSparkle`.
Iteration builds: `BuildFinaleFromCommandLine` / `BuildGrandCircuitFromCommandLine` (one scene + the player). Next: item 9 (the Voice in the chamber).
**Round 20 (2026-11-25): 1.1.0-beta1 (build 2000, `game-2000`) PUBLISHED, Latest - the Grand Circuit racing mode (below).**
**QF33 (2026-11-24): 1.0.0-rc6 (build 1905, `game-1905`) PUBLISHED, Latest (rc2-rc5 retained).** Dan's heaven film
(`Art/Video/color/heaven_color_game.mp4`, made from his .mov) plays in the ending as one clip, the lines cued by the clip's own clock
(`FinaleDirectorQF31.HeavenOneClip`, `HeavenPanther / HeavenHello / HeavenLaugh / HeavenRestEnd`). Status in `TODO.md`. Then Round 20.
**QF32 (2026-11-24): 1.0.0-rc5 (build 1904, `game-1904`) PUBLISHED, Latest (rc2 / rc3 / rc4 retained). Status + "For Dan to check (QF32)" in
`TODO.md`.** code `MoonExteriorDress.cs` (FIN_01's outside dressed), `FurContact` size match (a large Panther's fur surface was 2.4x too
big), FIN_10 staging (`KneelAtHead`, `SevenRestPose.Drop`, `CatPoseOverlay.Cradle`, the gather after the shrink), Europa's escape guide
line past each support's beam (`ESCAPE GUIDE (QF32 2)`), `ChapterCamera.SettleView` (`CAMERA SETTLE (QF32 5)` - a level view at every
snap), the control-back frame waits for a settled camera. **Never point `Run-ImageGate.ps1` at a published version's exe** (it rewrites
`gate_<version>.txt`; rc4's was overwritten this way). Open: FIN_10's palms 3-6 cm off his fur (target ~1 cm); 31 baseline shots.
**Polish pass P2 (2026-11-24, overnight; status + morning summary at the top of `TODO.md`): 1.0.0-rc4 (build 1903, `game-1903`) PUBLISHED, Latest (rc2 / rc3 retained). Next: FIN_10's hands (out of her reach), Europa's escape light, the gate baseline.** code `FurPalm.cs` (`FurContact`: Panther's drawn surface baked each frame; every hand on him rides it - `PETTING (P2 8)`), `TunnelerBody.cs` + `Editor/FightDemoBuilderTunnelerBody.cs` (Tunneler skinned at build time + body language - `TUNNELER BODY (P2 9)`), `ScreeRig` calm arms (`SCREE ARMS (P2 10)`), `ChapterSevenRide` (the `ride` clip's body is 100x: her body is placed on the saddle in the IK pass, never her root moved - `RIDE ROOT` / `RIDE DIAG (P2 1)`), `PreWarm.cs`, `PerfProbe.cs` (`-perfprobe <s>`), `ImageGate.ExpectSide` (side captures' own subject slot), `Tools/Run-FullGame.ps1` (the whole game, one player-style run per chapter in story order), `Tools/Audio/make_breath_sfx.py` (Panther's breaths, procedural: never a meow).
**Rounds 1–19 + QF1–QF31 built (2026-11-24); 1.0.0-rc3 (`game-1902`, tag `v1.0.0-rc3`) = QF31: Dan's rc2 review - the ending reworked (FIN_09's sacrifice shown, her grief + the memories of Panther + the archive taking them, "Received" with every world's voice and no 7 / Panther in those shots, the light lifting them both, heaven from Dan's clips by name: `Art/Video/color/heaven_01..06.mp4`, his memory edit: `Art/Video/panther_memories.mp4`; the raw clips for it in `Art/Video/memory_clips/`), the fight space (pedestals + table sink, the mining cavern), each rune's vision on its own screen, the walk-on stun. 1.0.0-rc2 (`game-1901`, tag `v1.0.0-rc2`) stays published and untouched (Dan's showable build; never overwrite it). Next: the rest of polish pass P1 (`TODO.md`).** QF31 code: `FinaleDirectorQF31.cs`, `ClipRecorder.cs` (`-memclips` / `-recstills`, `Tools/Run-MemoryCaptures.ps1`, `Tools/Video/encode_memclips.py`), `FrameProbe.cs` (`FRAME TIME (P1 4)` per scene in every check run), `FightDemoBuilderFinaleQF31.cs`; switch `-stuntest n` (`STUN TEST (QF31 10)`). Boss reach is measured to a big body's edge (`BossFight.ReachPad`); a boss's arena must stay on floor she can walk on (QF31: rc2's finale switched the chamber's north band off for her while his arena still reached into it). QF30 = the ending reworked (the "ending's lessons" standing rules above; code `FinaleDirectorQF30*.cs`, `DrillHead`, `TunnelerRig`, `MoonApproach`, `QF30Watch`, `FightDemoBuilderFinaleQF30.cs`, `FightDemoBuilderQF30Checks.cs`). Round 19 = "The Moon Finale" (the last chapter, status + "For Dan to check (Round 19)" in `TODO.md`); QF29 = Europa's ice passage (a player soft-lock: the passage tube stood above the ice) + the release gate's policy (new or worse failures block, deterministic captures). QF28 code: `CattalusCourse.Bank/Edge`, `CattalusRace.RaceTop/GateBoost/SpeedCues/SeatDuchess`, `CatPoseOverlay.Ride`, `HandHold` + `HoldPose` (every hand hold; build check `HOLD CHECK (QF28 5)`), `FightDemoBuilderQF28Checks.cs` (`VEHICLE FRONT (QF28 3)`, `MeasureRacer`, `FogBudget` -> `Atmosphere.FitFogBudget`), `CameraBodyGuard`; `-qf28holds` (hold close-ups). QF27 = Dan's meadow clip in, timed. QF26 = the Cattalus white-out (NaN normals + bloom, captures were LDR): the image-quality gate (standing rules above). Round 18 = Chapter "Cattalus — Panther's homeworld" (first playable pass; the meadow cinematic in-engine until Dan's clips are in). QF25 = Dan's 0.17.3 review (Veyra planet-sized and every mothership shot framed on the ship; screen UI on its own camera at the origin - no shaking subtitles; no line plays twice: the "Scale, screen text and lines" rules above). QF24 = Dan's 0.17.2 review (24 items; the egg-chair, records, one-line-at-a-time, telepathic-framing, prompts, music and post-processing rules above). QF23 = Dan's mothership review (24 items; the "Staging, pacing and the world" standing rules above). Round 17 = Chapter "The Biavian Mothership (Veyra) — the Connected Mind Age" (first playable pass). QF22 = the Biavian contact is the mothership at Veyra (star map, window view, re-voiced lines; `WorldFlags.ContactName`). QF21 = Dan's Asteroid review (the camera rules, wrong-state prompts, mount first, the Machinist's calm / steps / restraint, the blades held out, the foundry hall, System, AST_01's dissolving hull). Round 16 = Chapter "The Asteroid — the Great Machine Age"
(first playable pass). QF20 = the Biaveh discovery can't be missed, kicks on Y,
bosses keep their damage. QF19 = the Viper fight's pylons work (one press). QF18 = show it, don't write it + Dan's Mars review
(the "Show, don't caption" rules above; Mars's ground, ramps, collision, puzzles, story beats, Viper, the boss loop with
energy bars, visions, holograms, window views, the two-level star map). QF17 = real boss fights (the "Boss fights" rule
above: Viper and the Wormmaster rebuilt), the Mars architecture kit, the ramp cut-away rule, the bike-hold rule on every
start path, the Mars clunk pass. QF16 = the view outside per world, the
sacred-geometry passage, varied staging aboard, Panther's cat moments. Round 15 = Chapter "Mars — The Divided Kingdoms" (first playable pass). Round 14 = Chapter "Europa — Beneath the Ice" (first playable pass). Round 11 = Chapter 2 "Venus", part 1 (to VEN_S04); Round 12 = part 2 (to VEN_S08 + destinations). Chapter 1 "The Moon Prison" ends with the galley
scene (Round 10).
- QF5 (Dan's 0.10.0 playtest): the cat can no longer be left behind, and the lock mechanism is on the right as in the
  vision.
- QF6 (Dan's 0.10.1 soft-lock):
  - The shape is taken automatically.
  - There are no points of no return; the doorway stays closed until she has the shape.
  - Every story step is declared and watched.
  - Checkpoints save for Continue, and Scene select is in both menus.
  - New testing rule: under 20 minutes per round.
- QF7 (Dan's 0.10.2 playtest):
  - The follow camera keeps 7's body in view (pull in, swing round, fade collider-less props). Check runs log
    `follow camera (QF7): 7's body hidden in N of M follow frames`.
  - The shape is taken in one step (the vision plays as she touches it), then goes into her pocket (no glow on her).
  - The lock is buried under a collapse until the vision; RT clears it, X opens the door.
  - Galley: hips pinned to the seat (`SEAT CHECK` line), plain bowl + cat front crouch, emotion clips, medium shots
    instead of face close-ups. Facial shape keys were trialled and dropped.

- QF8 (Dan's 0.10.4 play): shared systems Venus builds on —
  - `CameraOccluders` (visual-only meshes as colliders in a separate physics scene; camera, framings and wall checks query it),
    follow camera casts from her body, pulls in / swings / cuts (up to 72°), dithered held fades; `-camsweep` = the camera sweep
    over the traversal route (`CAMERA SWEEP: … under 60 %: N`); check runs log `follow camera visibility (QF8)`.
  - `ShotCheck` (her baked body + hair vs the cat: `cat N % unobstructed`), used for over-the-shoulder framings.
  - `ChapterSevenWalls` (rendered push out of walls, `wall clearance (QF8)` line); `CarriedShape` palm grip + finger curl
    (`grip '…': palm contact error`), `HandLeft` too.
  - `Tools/Voice/retake_no_pause.py <id> <word>` re-takes a line and measures the gap after the word.
- QF9: the door-frame flicker was z-fighting between coplanar level blocks — `FightDemoBuilderZFight.cs` moves them apart at
  every Chapter 1 build (`QF9 z-fighting check … 0 left`, `Docs/Previews/qf9/zfight_check_Chapter1.txt`); architecture
  never fades for the camera (`CameraOccluders.IsLooseProp`); URP shadow bias 1 / 1, main shadow map 4096. `-flickertest`
  = door frames / walls measured frame by frame in motion (`FLICKER TEST: … events N`, `-noqf9fix` = 0.10.5 fade + shadow
  values). **The terrace fight** (fighting tutorial, the two terrace Scree before 6b): `ChapterSevenFight.cs` (7: combo,
  block, dodge, takedown; Attack X/LMB/F, Block LT/Q, Dodge B/Ctrl, Takedown Y/E), `ScreeGuardFight.cs` (slow telegraphed
  punch, dazed after 3 blows, takedown → down → sits up, alive), `Chapter1Director.ExitFight` (arena, first-use prompts,
  restart on knockdown, 90 s watchdog). `-fightonly` = check run from checkpoint 6 that stops at the reveal (~1 min).
- **Round 11 — Venus, part 1** (spec `Docs/CHAPTER2_VENUS.md`):
  - Scene `Venus`: `FightDemoBuilderVenus.cs`, numbers in `Runtime/VenusLayout.cs`, `Atmosphere_Venus`.
  - Flow: `VenusDirector.cs`, C01–C05 + B01–B05. Progression + persistence: `VenusState.cs` (PlayerPrefs `seven_venus`).
  - Dialogue as data: `Tools/Voice/make_venus_lines.py` → `Resources/Venus/venus_dialogue.json`; voices with
    `Tools/Voice/generate_venus_voices.py` → `Resources/VenusVoice/<id>.mp3`.
  - Bike: `HoverBike.cs` + `ChapterSevenRide.cs`. Characters: `ElarimNpc.cs`, `WormCreature.cs`, `VenusFlyer.cs`.
  - Models: `F:lenderlender.exe --background --factory-startup --python Tools/Blender/cleanup_r11.py -- <repo> bike|elarim|worm`
    (Elarim skinned to Dan's Mixamo skeleton from `Art/Mixamo/elarim/elarim_idle.fbx`; Unity uses an explicit Mixamo human
    map). Panther's `stretch` / `lie_down` clips: `cleanup_cat.py`.
  - Switches:
    - `-chapter2`: start Venus (a fresh start in check runs).
    - `-venusskip`: skip every line.
    - `-venusreload`: reload after every committed scene.
    - `-venuschain`: aboard → Set course → Venus.
    - `-venusstatetest`: check the progression / persistence rules.
    - `-chapter2 -quick`: stop after B01.
  - Check-run lines: `scene VEN_… complete`, `RELOAD after …`, `VENUS PART 1 DONE: …`.
- **QF10 (Dan's 0.11.0 play), releases 0.11.1 + 0.11.2 (hands in the bike grips):**
  - Venus ground:
    - Natural sculpted ground: `Runtime/VenusTerrain.cs` is one height function for the builder and the game. The
      `Valley` ground zone uses `Ground.Zone.Field / Mask`; the mesh is built by `Editor/FightDemoBuilderTerrain.cs`.
    - The collapse is a gully, crossed on the bike over the slab she lays with RT (`VenusDirector.Bridge`, saved as
      `VEN_B03_bridge`).
    - Grass: `Seven/Grass` shader, baked chunks (`Editor/FightDemoBuilderGrass.cs`).
  - B01: hull hatch + Panther framing (`FrameAll`, logs "Panther N % off screen").
  - Riding:
    - Bike: 3 m; points in `Art/Export/hoverbike/hoverbike_points.json`, re-measured by raycast in `HoverBike.MeasureBody`.
    - Riding pose = Blender-made racing tuck:
      `F:\blender\blender.exe --background --factory-startup --python Tools/Blender/make_ride_pose.py -- <repo>`
      → `Art/Export/anim/7_ride.fbx` (state `ride`, own avatar), plus IK in `ChapterSevenRide`.
  - Elarim cape: on its own bones (`cleanup_r11.py elarim`), driven by `ElarimCape.cs`.
  - Traversal: mantles and hang-downs work anywhere along their edge (`MoonTraversal.MantleHere` etc.).
  - Fighting feel: `ChapterSevenFight` (numbers + `CameraKick`); fight demo `SevenFighter.AttackSpeed`.
  - Scree voice: `ScreeVoice.cs`, knobs in `ScreeVoiceSettings`.
  - Venus waits: every wait has a hint (45 s) and a skip (2 min).
  - Checks:
    - `-venusplay [-venushintfast] -testspeed 2` = the player-style Venus run, `VenusPlaytest.cs`; must end
      `VENUS PLAYTEST: 1/1`.
    - The C03–C05 "coverage" lines (speaker in frame).
- **Round 12 — QF11 + Venus part 2 (release 0.12.0):**
  - Menu: "Chapter 2 — Venus" always starts fresh (confirm "Start Chapter 2 over?" when a Venus save exists); Continue
    resumes. Scene Select → "Chapter 2 — Venus >" page: 11 entries (`VenusState.SelectEntries`), each on its own save
    slot (`seven_venus_select`; the player's `seven_venus` is never touched).
  - The cat's walk follows his real ground speed (`ChapterCat` / `CatCompanion`; `cat speed vs clip (QF11)` line in every
    check run). The bike is hidden until the hull hatch has opened (`bike vs the hull (QF11)` lines).
  - Part 2 flow: `VenusDirectorPart2.cs` (way down → C06 → encounter → C07 → B06 → C08 → C09/C10 → B07 → aboard);
    debrief + destination screen: `Chapter1AboardVenus.cs` + `DestinationScreen.cs` (the Moon, Venus, Stay aboard).
    Layout: `VenusLayout` (RootPit / tunnels / `Control` zones, devices, troughs); builder `FightDemoBuilderVenus2.cs`;
    `ControlDevice.cs`, `WormmasterRig.cs` (procedural, head tip swells with his voice), `WormCreature` (troughs, telegraph,
    withdraw, calm).
  - Models: `cleanup_r11.py ... wormmaster` (Humanoid-compatible rig + `WmArm*` curl bones + `HeadTip`, ~4 min);
    `F:lenderlender.exe --background --factory-startup --python Tools/Blender/make_kneel_pose.py -- <repo>` (the
    guardian's real kneel; Dan's Mixamo "kneel" never kneels). Both before the Unity build.
  - Vision 2: `Art/Video/vision_02_venus.mp4` (copied by Build everything); still fallback `Resources/Venus/vision_02_still.jpg`.
  - Switches: `-venusselect <id>` (start like a Scene Select entry), `-venusselecttest` (every entry, one capture each),
    `-venusplay2` (player-style run, observation area → destination screen), `-novideo` (still fallback),
    `-venusstopatship`, `-venusquick2` (stop after C05), `-menu -menuvenusconfirm` (menu shot with the confirm).
  - Voices: `generate_venus_voices.py --round 12` (Wormmaster = Dan's voice "wormmaster").
  - Chapter 1 opening shot (2d): `MoonOpening.cs` (procedural screen-space: the Moon + stars + glow, the logo, push-in,
    the dive through the crust, the tunnels → the cell). Plays on "Chapter 1" from the menu and Scene Select's first
    entry (`Chapter1State.Intro`), never on Continue; skippable (A / Esc / Enter). Check: `-openingshot` (~25 s, captures
    `op01–op03` + `s01_cell_start`, then quits).
- **Round 13 (release 0.13.0)** — Dan's 0.12.0 fixes + conversation reactions + the ship's console:
  - Saucer: no ramp anywhere (see "Saucer — fixed design"); Venus hovers it (underside 3.35 m), `VenusDirector.BeamDown/BeamUp`.
  - New game: "Chapter 1" from the menu asks once and clears Chapter 1 / Venus / console progress (`SaveGame.NewGame`);
    `SaveGame.Furthest` = furthest Chapter 1 checkpoint (console Log / Field Guide).
  - Guardian rig: `cleanup_r11.py elarim` welds the Tripo pieces, cuts the cape off (`split_cape`), skins the body alone
    with automatic weights, cape on CapeA/B; bend test previews `elarim_bendtest_*`. `cleanup_r11.py ... elarim_mixamo` →
    `Art/Export/elarim/elarim_body_for_mixamo.fbx` (cape-less body for Mixamo) + `elarim_cape_part.fbx`.
  - Venus: wider slab bridge with ramped ends (`BridgeRampS/N` zones, `BridgeRamps` aprons), bike glides along edges
    (`HoverBike.ClampBike`, `Snags`); bike sound fixed (`EnsureAudio`) + whoosh / lift-off / settle / mount / dismount;
    `CameraShake.Quake` (real shake) + `VenusDirector.Tremor/TremorAndCollapse/Brace` (B03 walkway collapse, C04);
    `VenusWildlife.cs` (birds, insects, distant calls, rustles) + flapping birds (`VenusFlyer.Flap`);
    encounter fights back (`VenusDirectorPart2.Harass`, `WormCreature.Lunge/Stun`, taunts `VEN_ENC_T1-4`);
    C03_11 "Follow me." (`GuardianLeads`); VEN_C12 (`C12()`, the locations display); C11 + C13 in the pilot's chair
    (`Chapter1AboardVenus.VenusDebriefChair / C13`, Panther on her lap via `CatCompanion.HopOntoLap / LapFrame`).
  - Music: `MusicSystem.Suspend/Resume` around both visions (resumes where it left off; 60 s watchdog).
  - Venus dialogue: `make_venus_lines.py` keeps Dan's delivery directions ("7 — casually" → `direction`) and branch ids
    (`VEN_C13_M1`, `_E1`; `VenusDialogue.LineNumber` = 901 / 951); `generate_venus_voices.py` turns directions into v3 tags
    (`TAGS`), `--taunts` = the Wormmaster's encounter barks.
  - Reactions: `Docs/REACTIONS.md`, data `Resources/Reactions/reactions.json`, bank `python Tools/Voice/generate_reactions.py`,
    runtime `Reactions.cs` (hooked in `DialoguePlayer.PlayOne`; `-noreactions` = off).
  - Console: `ShipConsole.cs` (+ star map; Log `Resources/Console/adventure_log.json` = `Docs/ADVENTURE-LOG.md`, Field Guide
    `field_guide.json` = `Docs/FIELD-GUIDE.md`, portraits `Tools/Blender/render_portraits.py` → `Resources/Console/Portraits`).
  - Round 13 check switches: `-r13 bridge|tremor|temple|encounter|console|consolefresh` (focused short runs).
- **QF12 (release 0.13.1)** — Dan's 0.13.0 play (status + "For Dan to check (QF12)" in `TODO.md`):
  - **Builder rule: a mesh name is saved once per build** (`SaveMesh`: repeats get `_2`, logged "mesh name reused") —
    reused names had deleted earlier meshes (empty cube pedestal, two device pylons) and swapped the Moon hull for Venus's.
  - Guardian = Dan's Mixamo rig: `F:lenderlender.exe --background --factory-startup --python Tools/Blender/cleanup_r11.py -- <repo> elarim_rig`
    (Art/Mixamo/elarim/elarim_body_mixamo.fbx + elarim_cape_part.fbx → elarim_v1_rigged.fbx); procedural kneel fallback in `ElarimNpc`.
  - `WormCreature.BaseY` is not serialized — set it at runtime (`RestorePart2`). Particle materials: `AdditiveMatTex` (soft dot), never `AdditiveMat` (squares).
  - Check tools: `-menupick "Label|Label"` (`MenuPilot`: a run starting in the real main menu), `-stopafter <s>`,
    `BodyProbe` ("body still" line), `CameraOccluders.WalkBlockers` ("walk blockers" line).
- **Round 14 — Europa (release 0.14.0)** (spec `Docs/CHAPTER_EUROPA.md`; status, decisions, "For Dan to check" in `TODO.md`):
  - Scene `Europa`: `Editor/FightDemoBuilderEuropa.cs`, numbers + swim volumes + base zones + checkpoints in `Runtime/EuropaLayout.cs`,
    `Atmosphere_Europa`. Flow `EuropaDirector.cs` + `EuropaDirectorBase.cs`; saves `EuropaState.cs` (`seven_europa`, select
    slot `seven_europa_select`); aboard parts (title + chair scene, reunion, debrief) `Chapter1AboardEuropa.cs`.
  - The bike swims: `HoverBike.Swim` (A up / B down, `SwimClamp`). Helmet `BubbleHelmet.cs`. Cetaceans `Cetacean.cs`
    (procedural). Icosahedron `Icosahedron` (code). Guide light = `EuropaDirector.NextMarker`; base rooms routed door to
    door (`RouteTo`); zones must overlap ≥ 0.6 m at doors.
  - Models (before the Unity build): `F:lenderlender.exe --background --factory-startup --python Tools/Blender/cleanup_cetacean.py -- <repo> both`
    (~3 min) and `... cleanup_tunneler.py -- <repo>` (~1 min).
  - Dialogue: `python Tools/Voice/make_europa_lines.py` → `Resources/Europa/europa_dialogue.json` + `Docs/EUROPA-LINES.md`;
    voices `python Tools/Voice/generate_europa_voices.py` → `Resources/EuropaVoice/` (Keeper / Tunneler / Seven / Cat by
    name; Scree = a premade voice).
  - Switches: `-europacp <n>` (check run at checkpoint n), `-europa` (start as from the star map), `-europarace`
    (autopilot rides the race), `-europaplay` (player-style run `EuropaPlaytest.cs`; with
    `-menupick "Scene select|Chapter 2 — Venus|Venus: the debrief"` it starts in the main menu and chooses Europa on the star map).
- **QF13 (release 0.14.1)** — Dan's 0.14.0 play (status + "For Dan to check (QF13)" in `TODO.md`):
  - One saucer prefab (`Assets/Saucer/Saucer.prefab`, `SaucerPrefab` / `PlaceSaucer` / `CheckSaucer`), the bike hold
    (`SaucerHold.cs`, `Seven/HoldInterior`); the bike always uses the hold (Venus B01 / B07, Europa).
  - Guardian: the Elarim FBX is imported **Read/Write on** (ElarimCape reads the cape vertices - it was empty before);
    the cape has four bones (`CapeA/B` chest→hips, `CapeA2/B2` hips→hem; `cleanup_r11.py … elarim_rig`), hangs with
    gravity, is re-seated to the model's height; the walk = `elarim_walk_v2.fbx` if present, else 7's walk, playback
    matched to his speed (`ElarimNpc.WalkMatch`). Check-run lines `guardian (QF13 17) …` (`GuardSeq`, player camera + side).
  - Hand IK lifecycle: `SevenTableIK.ReleaseAll` at every stand-up / dismount + a safety net (out of reach / walking away).
  - Venus: `CollapseWatch` (B03 breaks ahead, on distance + speed); the root pit (ground cells across its edges left out,
    `Tunnel_Headwall`), lamps = `Lantern(...)` (crystal on a root bracket, never a floating box); objectives say where.
  - Bike: land 24 m/s, under water 25 m/s; under water the stick pitches (push forward = dive; Settings "Invert up /
    down", `HoverBike.InvertPitch`), collision under water (`SlideSwim` against `CameraOccluders`), speed streaks + FOV push
    (`ChapterCamera.SpeedKick`).
  - Europa: `Seven/Bubble` helmet + collar; guide light + on-screen marker (`ChapterUI.SetMarker`) + "which way" hints,
    skip after 60 s riding; base cut-away camera (`BaseCutaway`); swim paths checked at load (`ValidateSwimPaths`);
    `SmallCraft` vessels, launch tunnel + docking passage; drill spins (`DrillSpin`); the escape chase (`Detonation`,
    `EscapeBlast`, framings kept inside the tunnel, the burst-out); EUR_16_01..03 cut (`make_europa_lines.py` START).
  - Field guide entries grow: optional `more` paragraphs with their own unlock (`ShipConsole.GuideMore`).
  - Check tools: `ChapterCapture.ShotFrom` (a second angle of the same frame).
- **QF14 (release 0.14.2)** — Dan's 0.14.1 play (status + "For Dan to check (QF14)" in `TODO.md`):
  - Menu: one chapter list (`ChapterList.cs`), chapter → sections pages in the main and pause menus, scrolling lists.
  - The bike bay = a real chrome room (`FightDemoBuilderBikeBay.cs`; `SaucerHold.Sink` / `BayLights` / `BayProbe`).
  - Europa race: "Race again" + the arch re-arms; best time (`EuropaState.RaceBestTime`); `ChapterCamera.RaceMode` (no swings
    or cuts, turns toward the next ring). `-europacp 2 -europarace` runs two races.
  - Base camera: `ChapterCamera.Cutaway` (walls cut away instead of moving the camera; the measure `CutawayJitter /
    CutawayBounces`). Proof run: `-europaplay -europacp 4 -testspeed 2` → `BASE WALK: 1/1, bounces 0`,
    `base_camera_frames.csv`, `qf14_06_walk_*` captures.
  - Guardian walk = `elarim_walk_v2` (root motion not baked, playback matched; `ElarimNpc.CalmSway` damps the hips by a third).
- **QF15 (release 0.14.3)** — the bike camera + walls in Europa (status + "For Dan to check (QF15)" in `TODO.md`):
  - **One riding camera** (`ChapterCameraRide.cs`, partial of `ChapterCamera`): whenever she rides (any world, outside
    cutscenes) none of the on-foot camera logic runs. Behind / above the bike, heading + nose pitch through a two-stage
    first-order lag (never overshoots), turn-rate cap 140°/s, never below her level; non-shell meshes in the way are **cut
    away** (`forceRenderingOff`, held 0.8 s); only shells (names with Ceiling / Floor / Passage / Tunnel / Wall / Hall /
    Tube / Terrain / Ground …) bring it in: wide probe + clearance + look-ahead 0.6 s, eased in 0.5 s, out only after 1.2 s
    clear, dead band 0.5 m; a last guard keeps the camera out of geometry. Hand-overs from a cutscene far round / behind a
    wall and bike teleports (skips) are explicit cuts. Race aim = a slow ease (`_raceW`). Measure in every check run:
    `ride_camera_frames.csv` + `RIDE CAMERA (QF15 1)` line (aim / position shifts, reversals, inside / behind geometry).
  - **Full collision under water**: `RideProbe.cs` (real colliders + every visual mesh, both faces, `Depenetrate`);
    `CameraOccluders.IncludeHuge` (Europa / Mars: no 60 m size cut; two-sided collider copies); the swim clamp's move is
    swept too; flying debris glances off the bike. Measure: `BIKE vs GEOMETRY (QF15 2)`. **Wall test:**
    `-europawalltest -testspeed 2` (`EuropaWallTest.cs`, ~3.5 min) → `WALL TEST (QF15 2): N attempts …, failed 0`.
  - Merged Europa meshes split per piece (`AncientStructure*`, `ChamberSpire*`, `RacePillar*`, `Platform*`) so the camera
    cuts away only the one in its way. Star map input reads every pad (`ShipConsole.ChooseInput`).
  - Europa reunion (EUR_16) cut: the beam-up fades straight into the chair debrief.
- **Round 15 — Mars (release 0.15.0)** (spec `Docs/CHAPTER_MARS.md` incl. Dan's revised sections 10 + 13; status, decisions,
  "For Dan to check" in `TODO.md`):
  - Scene `Mars`: `Editor/FightDemoBuilderMars.cs` (plain, ravine, settlement, checkpoint, maintenance route, rims, mechanism,
    controls, the two spans, the temple island + arena, the temple; `Atmosphere_Mars`); numbers + zones + checkpoints
    `Runtime/MarsLayout.cs`. Flow `MarsDirector.cs` (helpers: `Until`, `RideRoute`, `Interact`, `Telekinesis`, `GuideWalk`,
    `TwoShot` / `ShotClear` = framings with a clear view) + `MarsDirectorFlow.cs` (1-6) + `MarsDirectorTemple.cs` (7-11).
    Saves `MarsState.cs` (`seven_mars`, select slot `seven_mars_select`) + `WorldFlags` (completed-world flags, the
    combined-record / asteroid route flags in `seven_routes`; Biaveh only after Mars + Europa, played once whichever is
    second; the asteroid from the TRV_AST travel event). Aboard: `Chapter1AboardMars.cs` (title + chair arrival, MAR_12,
    MAR_13U / 13C / 13B, `CombinedRecords` - also called after EUR_17 when Europa is finished second -, `TravelAsteroid`,
    `TravelToBiaveh`). Rune = `Tetrahedron` (code).
  - Characters on Dan's Mixamo rigs: `SetupMixamoFolk` (Humanoid, explicit Mixamo map, clips per MODELS-NEEDED);
    `MarsFolk.cs` (walk at its real speed, the Orc walk's hips damped, voice-driven head / body, Viper's hood flare).
  - The bike on land per chapter: `HoverBike.ZoneTest` (Mars = `MarsLayout.BikeZone`).
  - Lines: `python Tools/Voice/make_mars_lines.py` (reads the `**SPEAKER:**` lines and Dan's section-13 tables) →
    `Resources/Mars/mars_dialogue.json` + `Docs/MARS-LINES.md`; voices `python Tools/Voice/generate_mars_voices.py`
    (`Viper` saved voice; premade Daniel = guard, Sarah = worker, Bill = caretaker) → `Resources/MarsVoice/`.
  - Switches: `-marscp <n>` (check run at checkpoint n; 8 = aboard), `-mars` (as from the star map), `-marsplay` (player-style
    run `MarsPlaytest.cs`; with `-menupick "Venus|Venus: the debrief"` it starts in the main menu and picks Mars at VEN_C13),
    `-marspick europa|asteroid|biaveh`, `-routes none|europa|mars` (fake the world flags: neither / Europa done / Mars done).
- **QF16 (release 0.15.1)** — the view outside, the passage, staging, Panther's cat moments (status + "For Dan to check
  (QF16)" in `TODO.md`):
  - **Where the saucer is** = `SaucerLocation` (`Runtime/SaucerOutside.cs`, PlayerPrefs `seven_ship_at`; "space" while
    travelling). Set by each aboard part on start and by every journey on arrival. `SaucerOutside` shows that world's
    backdrop (`Editor/FightDemoBuilderOutside.cs`: Moon + Earth, Venus hills + cloud ceiling, Europa ice + Jupiter, Mars
    plain / walls / ravine / two cities, stars; all at y −200) + its haze preset + the galley porthole disc. The Round 3
    city only for the saucer demo and Chapter 1 scene 9.
  - **Journeys** = `TravelPassage.Run(to)` (~8 s, skippable): rings of her collected solids (dodecahedron always, cube /
    icosahedron / tetrahedron per record), outside shot of the one saucer prefab parked in `TravelStage` (far above the
    deck), then through the window, fold shut. Called from the star map, VEN_C13, the destination screen, MAR_13U, the
    first trip toward Biaveh (`TowardBiaveh`).
  - **Staging table** `Chapter1AboardStaging.Table` (scene → Chair / ChairCatConsole / Sofa / FloorSofa / Window /
    WindowShoulder); `EnterStaging` / `SwitchStaging` / `ExitStaging`; `CutStage` maps the old framing keywords. 7's
    lying / floor-sitting poses = `SevenRestPose.cs` (bones aimed after the animator; Blender pose clips retarget to the
    muscle-zero pose — don't use them).
  - **Cat moments** `Chapter1AboardCatMoments.cs` (scripted C13 / MAR_13C / EUR_01 / MAR_01; ambient loop every 2–4 min
    while free aboard; `CatPoseOverlay.PawTo / TailToward / TailTwitch`, `CatCompanion.ShowCurled`).
  - Check: `-qf16check` (~3.5 min: every ambient moment, then journeys Moon → Venus → Europa → Mars → Moon with window +
    porthole captures, ends `QF16 CHECK: cat moments N, journeys 4`).
- **QF17 (release 0.15.2)** — real boss fights + Mars clean-up (status + "For Dan to check (QF17)" in `TODO.md`):
  - **Boss fights** (rule above): `BossFight.cs` + `BossPilot.cs` + `ViperFight.cs` / `WormmasterFight.cs`, table
    `Resources/Bosses/boss_tuning.json`. Viper: platform (spit, energy sweep, barrier cage; two pylons X under fire) → he
    hunts her (snake strike, tail sweep, spit, the third pylon's sweep) → enraged; the plaza is one open arena (zone
    `Arena`, his raised platform `ViperDais`). Wormmaster: from his dais (lash, sent creatures, slam wave; north device X,
    ledge device RT from below) → he comes down (arm sweep, lash, slam wave; the crystal RT) → the signal fails (shock
    ring, combos); creatures only hurt when he sends one. Switches: `-bossidle` (idle test, ends at her first knockdown),
    `-bosscheck` (the run ends after the fight), `-bossnovice` (the pilot plays like a first-time player). Runs:
    Viper `-marsplay -marscp 5 -bosscheck [-bossnovice]`, idle `-marscp 5 -bossidle`; Wormmaster `-venusplay2 -bosscheck
    [-bossnovice]`, idle `-r13 encounter -bossidle`.
  - **Mars architecture kit** `Editor/FightDemoBuilderMarsArch.cs`: `MBox` / `MBlock` (dressed masonry - battered,
    plinth, chamfer; replaces every cube in the Mars builder), `Tower`, `Gateway`, `ArchInset`, `ReptHouse` (stepped
    terraced houses), `FortressCity`, `RoundSlab` (the temple's older smooth style), `MarsLamp`. No `Block` / `AddBox` in
    `FightDemoBuilderMars.cs` any more.
  - **Cameras never cut away anything she rides or walks on** (`CameraOccluders.MayCutAway` / `IsWalkableName`: ramps,
    stairs, decks, bridges, spans, roads, slabs, platforms, floors; or anything at / under her) - the riding camera and
    the Europa base cut-away. Proof `-rampcheck` (with `-marscp 2` / `-chapter2`) → `RAMP CHECK (QF17 4) … cut-away under her 0`.
  - **Bike hold on every start path**: `BikeHoldWatch` (`BIKE HOLD CHECK (QF17 5) <world>: PASS / FAIL` in every run that
    plays an arrival; `-holdcheck` ends the run once she is on the bike). Mars entered from a save at the landing site
    (Continue, the star map continuing a save, Scene Select "the crossing") plays `Relanding()` (hatch → bike → beam).
- **QF18 (release 0.15.3)** — show it, don't write it + Dan's Mars review (status + "For Dan to check (QF18)" in `TODO.md`):
  - **Standing rules** "Show, don't caption" (top of this file): no descriptive captions, objectives from the story, no
    filler tasks, characters shown talking have voiced lines, every dialogue shot shows the speaker
    (`DialogueFraming`, inside `DialoguePlayer.PlayOne`: every chapter; log `DIALOGUE FRAMING (QF18 7)`), done states,
    readable text over the world (`ChapterUI` soft panels + outlines).
  - **Ground = `MGround`** (flat-topped terrain) in the Mars builder; `MBlock` (battered masonry) only for structures - a
    battered ground block opens a groove at every seam. **Build checks on every scene** (`FightDemoBuilderQF18Checks.cs`):
    `COPLANAR CHECK / FIX (QF18 11)` (any mesh, nudges the smaller of a fighting pair 4 mm), `HOLES CHECK (QF18 13)` (rays
    down over every zone; Mars fails the build above 0), `NPC PLACEMENT (QF18 6)`; reports in `Docs/Previews/qf18/`.
    Runtime: `ZFightProbe.Report` for things that move into place.
  - **Land collision** on every world: `RideProbe.SlideLand` (the bike on land; 7 on foot, `ChapterSeven.FootCollide`),
    measured `BIKE vs GEOMETRY ON LAND (QF18 10)`, `FEET vs GROUND (QF18 16)` (`FeetProbe`); `-landwalltest` (Mars: the
    land bike at full speed into and along walls + on foot, ends `LAND WALL TEST (QF18 10)`).
  - **Mars level**: ramps run out onto landings (`MarsLayout.RampFootZ / RampLanding`), a real channel down the ravine
    floor, the **drawbridge** (`MarsDrawbridge`: raised + chained by one kingdom, the lock broken with TK), the service gate's
    cut **power line** (hold RT to join the ends; `PowerLine` = light that visibly runs), the pier walk outside the bank wall,
    real controls / mechanism / relay / conduit (`FightDemoBuilderMars.cs`), Viper's tech (`MarsPylon`, `MarsSentry`, the
    loudspeaker horn), the landscape (`FightDemoBuilderMarsLand.cs`: dune sea, mesas, boulders, the Cydonia mesa
    `MarsLayout.FaceAt`, a pale sun, `MarsDust`). The Mars folk avatars use a true T-pose reference (their A-pose arms).
  - **Mars story**: named line ids in the spec's tables (`| MAR_06_V1 | Worker | ... |`, `make_mars_lines.py` reads them;
    `MarsDialogue.Ids(...)`); the worker's route lines (MAR_03_11-15), the volunteer (MAR_06_V*), the power chain
    (MAR_06_P1), the sentries (MAR_06_D*), the hold (MAR_06_H*), the guard / caretaker (MAR_11_P*); Viper close-ups
    (`ViperCloseUp`, `OverHerShoulderUp`, `FogThin`, his eye glow).
  - **Boss loop** (rule above): `BossDef.stunTime / strikeDamage / kickDamage / openStrikeScale / dazedAt`,
    `PhaseDef.endAt` (energy marks) in `boss_tuning.json`; `BossFight.Energy`, `DAMAGE (QF18)` in the summary; her full
    chain jab-cross-hook-mma_kick-roundhouse in boss fights; lock-on toggle `ChapterSeven.LockOn` (R3 / Tab);
    `ChapterUI.BossBar / HerBar`; pylon / device done states + counters.
  - **Visions**: `VisionTouch.Into / Back` - the one touch -> vision -> return sequence (Moon, Venus, Europa, Mars).
  - **Aboard**: `HoloDisplay` (navigation hologram from the real level: `Resources/Holo/Holo_<world>`; markers, zoom,
    MAR_13C's two records), window views from the real level (`Resources/Outside/Outside_<world>`, built by
    `FightDemoBuilderWorldViews.cs` after every level; `SaucerOutside.LevelView`), the shoulder perch (`PerchCat`).
  - **Star map** two levels (`StarMap.cs`: our solar system / the Biaveh system / the overview between them, gateways once
    Biaveh is unlocked); `SaucerLocation.System` ("sol" / "biaveh"; the windows show Biaveh's star while there).
- **QF19 (release 0.15.4)** — the Viper fight's pylons work (status + "For Dan to check (QF19)" in `TODO.md`):
  - **Fight objectives are ONE press, instant** (no hold / channel - it is gone from `BossFight`): in reach (pylons /
    the Venus north device: 3 m) X always uses the objective, never a strike, whatever she is doing (`ChapterSevenFight`);
    a strike only with no objective in reach. Prompt "Shut down pylon" / "Shut down device" only in reach.
  - Counters count only what is required (Viper: "Pylons n / 2"; the third emitter belongs to the platform and dies
    with it; the energy sweep only while he is up there). She starts the fight in the plaza's middle (`HerStart`).
  - `MarsPylon`: power beam to his platform while on; shutdown = bang + flash + sparks + shock ring, beam dies, panels
    blow open; `BossFight.NudgeCamera` turns the camera toward it.
  - **Proof rule for any X objective:** the pilot (`BossPilot`) walks up until the prompt shows and presses the pad
    **once**; `X OBJECTIVES (QF19)` in the boss summary: second presses 0, pad presses that went to a strike 0. Never prove
    an objective by mashing or by calling its code.
- **QF20 (release 0.15.5)** — the Biaveh discovery can't be missed + kicks + bosses keep their damage (status + "For Dan to
  check (QF20)" in `TODO.md`):
  - `WorldFlags.CombinedSeen` (set only at the END of MAR_13C + MAR_13B; the old `combined` flag was set halfway and shared by
    every save path); due = Mars + Europa complete and not seen. Whenever due, X at the console plays it in the pilot's chair
    (`ShipConsole.Use` → `Chapter1Aboard.CombinedAtConsole`), then the journey + TRV_AST; also at the second debrief.
    Proof `-qf20check` (`QF20Check.cs`: Dan's save rebuilt on the test keys, one real X press) → `QF20 DISCOVERY CHECK: PASS`.
  - Boss fights: **Y = kick** (`ChapterSevenFight.PickBlow`; takedown only when dazed), X = punches; build check
    `KICK STATES CHECK (QF20 2)` on every chapter scene; Controls page "Fight:" rows; the fairness skip = View / Enter.
  - `BossFight.Retry` keeps his energy / objectives / stuns. `ChapterInput.LockOn` is enabled now (it never was).
- **Round 16 — The Asteroid (release 0.16.0)** (spec `Docs/CHAPTER_ASTEROID.md` incl. Dan's Decisions + the chat's proposed
  lines; status, decisions made, "For Dan to check" in `TODO.md`):
  - Scene `Asteroid`: `Editor/FightDemoBuilderAsteroid.cs` (setup, the Machinist, wiring) + `...AsteroidLevel.cs` (the kit:
    `Riveted`, `PlateWall`, `Gear`, `AstLamp`, `LightRun`; the receiving chamber) + `...AsteroidCavern.cs` (tunnel, cavern
    shell, causeway + junction spans, terraces, rail carriers, flywheels, workstations, the bird) + `...AsteroidHall.cs`
    (the hall, the temple archive, the factory area, the security machines); numbers + zones + checkpoints
    `Runtime/AsteroidLayout.cs`; `Atmosphere_Asteroid`. Machinery at runtime `Runtime/AsteroidMachines.cs` (`AstProduction`
    = preservation mode, `AstSpin`, `AstPiston`, `AstRailCarrier`, `AstArchiveLine`, `AstTurntable`, `AstScanner`,
    `AstMaintBot`, `AstSecurity`, `AstBird`, `AstShutter`, `AstClamp`). Rune = `Cuboctahedron` (code).
  - Flow `AsteroidDirector.cs` (helpers as Mars + security machines + `BladeCut`) + `AsteroidDirectorFlow.cs` (AST_02-04)
    + `AsteroidDirectorHall.cs` (AST_05-09 + home). Saves `AsteroidState.cs` (`seven_asteroid`, select `seven_asteroid_select`;
    the blades are kept on the player's own save). Aboard: `Chapter1AboardAsteroid.cs` (AST_01, AST_10 reunion straight from
    the beam-up, the chair talk, AST_11A / 11B; the Cattalus lead also at the console when due - `WorldFlags.CattalusDue`).
    TRV_AST "Investigate the asteroid" and the star map's asteroid start the chapter; `ChapterList` "The Asteroid".
  - **7's arc blades** `ChapterSevenBlades.cs` (partial of ChapterSeven): RB / G draw / sheathe (`ChapterInput.Blades`),
    X cuts while drawn (on foot: `BladeSwing`; in a boss fight the blade chain, `BossDef.bladeDamage`); her Mixamo clips
    `Art/Mixamo/7/blade/` (+ mirrored slashes); visuals built on her hand bones at runtime; they only stun the living.
  - **The Machinist**: Dan's Mixamo rig via `SetupMixamoFolk("machinist")` (`Machinist.controller`); `MachinistExtras`
    re-skins the front plate onto a `PlateHinge` bone (`MachinistRig` swings it with the thighs), the visor slit glows with
    his voice, power couplings flare on blade hits, two tool assemblies taken into the service-station clamps;
    `MachinistFight.cs` (boss "machinist" in `boss_tuning.json`).
  - Lines: `python Tools/Voice/make_asteroid_lines.py` (every `| AST_.. |` row of the spec) → `Resources/Asteroid/asteroid_dialogue.json`
    + `Docs/ASTEROID-LINES.md`; voices `python Tools/Voice/generate_asteroid_voices.py` (Machinist = Dan's saved voice, System =
    premade) → `Resources/AsteroidVoice/`. SFX `ast_*` in `Tools/Audio/generate_sfx.py`.
  - Switches: `-astcp <n>` (check run at checkpoint n; 0 = AST_01 aboard, 9 = home), `-asteroid` (as from the star map),
    `-astplay` (player-style run `AsteroidPlaytest.cs`: free aboard → console → Biaveh → TRV_AST → the chapter → AST_11; with
    `-astcp n` it starts there - the boss runs), `-astbird` (a check run takes the optional bird).
- **QF21 (release 0.16.1)** — Dan's Asteroid review (status + "For Dan to check (QF21)" in `TODO.md`; standing rules "Cameras,
  prompts and the bike" at the top of this file):
  - Shots: `ChapterCameraShots.cs` (`ChapterCamera.ShotFollow`, automatic follow of a walker, `EMPTY SHOTS (QF21 6)`);
    `AsteroidDirector.TrackWalk` (`TRACKING (QF21 6)`); `DialogueFraming.Coverage` + the big-body rule; blocked lines log why.
    Moving parts (`AstSpin`, rail-carrier cars) are excluded from `CameraOccluders` (frozen copies blocked lines of sight).
  - Machinist: `MachinistRig.Calm` / `Restrained` / `Twitch` / heavy steps (`machinist_step_1..4`, `machinist_hiss`,
    `machinist_servo`; `MACHINIST STEPS (QF21 5)`), `AfterPose`; his framings `HerFromHisSide` / `WideTwoShot` / `MachinistUp`
    (`AsteroidDirectorQF21.cs`; `MACHINIST FRAMING (QF21 7)`); the cradle `AstClamp.OpenUp`; `CLAMPS (QF21 11b)`.
  - AST_01: `ShipReveal.CenterOverride` / `KeepSolid` / `ClearKeep` (the pilot's-chair effect from another seat).
  - System = `AstMaintBot` (legs, iris, grille, fan, stack whistle `ast_steam_whistle`, wall horns, `Tilt`).
  - Wrong state: `AsteroidDirector.Interact(... bikeOnly, bikeLine)`; AST_02_P5 / AST_03_P3 (new Panther lines).
  - Blades: `ChapterSevenBlades` holds them out (arms out, angle per frame vs her bone capsules, the light pulls in rather than
    touch her); `BLADE vs BODY (QF21 9)`; check `-astcp 5 -qf21blades` (idle / walk / run, three angles).
  - The hall: `FightDemoBuilderAsteroidFoundry.cs` (`ClampRig`, `BeltConveyor`, `FlywheelCasing`, `BoilerDrum`, `CrateStack`,
    `CoolingTower`, `Overhead`, `HallDebrisMeshes`), obstacles `AsteroidLayout.HallProps`. The memory screen = a UV'd
    `Seven/GalleryScreen` quad (`MemoryPhase` syncs the video to AST_09; `MEMORY SURFACE (QF21 11a)`).
  - Switches: `-noqf21fix` (no automatic shot follow), `-qf21blades`.
- **Round 17 — The Biavian Mothership (Veyra) (release 0.17.0)** (spec `Docs/CHAPTER_BIAVEH.md` incl. the setting correction +
  Dan's Decisions; status, decisions made, "For Dan to check" in `TODO.md`):
  - Scene `Biaveh`: `Editor/FightDemoBuilderBiaveh.cs` (the interior city on the curving shell - `BiavehLayout.ShellRise` -, the
    berth + overlook (west edge), the route display, the junction under the high bridge, the chasm + suspended bridge, the garden
    (wall, seam, glass, upper opening), the quiet passage (airlock pair), the transfer chamber (platforms, partitions, the
    compartment + barriers), the memory chamber + octahedron, a small aboard set for Panther's cuts; `Atmosphere_Biaveh`);
    numbers + zones + routes + checkpoints `Runtime/BiavehLayout.cs`.
  - Flow `BiavehDirector.cs` (helpers as the asteroid) + `BiavehDirectorFlow.cs` (BIA_03-08) + `BiavehDirectorTemple.cs` (BIA_09-11
    + home); saves `BiavehState.cs` (`seven_biaveh`, select `seven_biaveh_select`) + `BiavehDialogue`; aboard
    `Chapter1AboardBiaveh.cs` (BIA_01/02 with the runtime exterior: Veyra, the egg, the orbs, the iris; BIA_12 reunion on the floor;
    BIA_13 A / B). `WorldFlags.MarkBiavehDone` / `MothershipKnown` / `ContactName`; `ChapterList` "The Biavian Mothership"; Log +
    Field Guide `biaveh>=n`.
  - Nela + residents = Dan's `Art/Mixamo/biavian/biavian_body_mixamo.fbx` via `SetupMixamoFolk("biavian")` (`Biavian.controller`);
    Ratwing = the Round 4 model + `RatwingRig` (procedural flight / cling / stun) + `RatwingFight` (boss "ratwing": swoop / claw
    pass / wing gust, partition stations, stamina; then stage three in the director: seal the compartment only while he is inside,
    `Mistimed` resets the chance). `MemoryEcho` (translucent echoes), `Octahedron` (rune, code), vision 6 =
    `Art/Video/vision_06_mothership.mp4`.
  - Lines: `python Tools/Voice/make_biaveh_lines.py` → `Resources/Biaveh/biaveh_dialogue.json` + `Docs/BIAVEH-LINES.md`; voices
    `python Tools/Voice/generate_biaveh_voices.py` (Nela = premade "Bella", Ratwing = saved "ratwing") → `Resources/BiavehVoice/`.
    SFX `bia_*`, `ratwing_*` in `generate_sfx.py`.
  - Switches: `-biacp <n>` (0 = BIA_01 aboard, 7 = home), `-bia` (as from the star map), `-biaplay` (player-style run
    `BiavehPlaytest.cs`: free aboard → console → the star map → the chapter → BIA_13).
- **QF23 (release 0.17.2)** — Dan's mothership review (status + "For Dan to check (QF23)" in `TODO.md`; standing rules
  "Staging, pacing and the world" at the top of this file):
  - Shared code: `VeyraScene` (the white mothership in Veyra's rings - every view), `IrisAperture` (a real shutter),
    `AboardCut` + `FightDemoBuilderAboardCut` (Panther's cutaways in the real interior, `Assets/Saucer/SaucerInterior.prefab`;
    `AutoFirstLook`), `Purr` (in `AboardCut.cs`), `RecordSet` (the one list of records), `SaveMigration` (older saves; completed
    chapters' scenes marked seen), `SaucerClearance` (+ build check), `NpcGlideProbe` (`NPC GLIDE (QF23 13d)`), `QF23Check`
    (`-qf23revisit`), `FightDemoBuilderQF23Checks` (`KNEE CHECK (QF23 8)` vs Y Bot, `SAUCER CLEARANCE (QF23 6)`).
  - The left knee: `ApplyMixamoHumanMap` squares the legs / feet / spine of every reference pose to a canonical T-pose (a
    Mixamo animation download's rest pose is its first frame).
  - Hands: `SevenTableIK` elbow hints, `PalmTo` (palm onto a surface), `Lean` (after the animator, the arm re-solved);
    `Chapter1Aboard.Stroke` (the lap arms + `LAP ARMS (QF23 5)`); `VisionTouch` steps into reach, leans, measures / corrects the
    fingertip gap; a floating shape drifts to meet her fingers (`floatTo`).
  - Boss fights: `BossFight.Tip` (first-time prompts), `Moment` events, `WaitingOnObjective` + `ChapterUI.PulseMark`; Ratwing:
    `RatwingFight` (blade shocks, the dive counter, `StationBeam`), `RatwingRig` rewritten (idle clip, flap / glide / bank /
    brace, `Seize`, `LookUp` / `Gather`). Hints sit at the bottom of the screen (`ChapterUI.Hint`).
  - Moving doors / partitions are offsets from their built home (`BiavehDirector.Home/Off`).
  - Switches: `-biablades` (the mothership with the arc blades owned), `-qf23revisit`.
- **QF24 (release 0.17.3)** — Dan's 0.17.2 review (status + "For Dan to check (QF24)" in `TODO.md`):
  - Staging: `Chapter1Aboard._eggSeat` / `SeatT` (`Stage.Chair` = 7's egg chair, `Stage.Pilot` = the pilot's chair); `RecordDisplay`
    (the records' side table); `MothershipInterior` (BIA_02 after the iris); `RelayDevice` + `FightDemoBuilderBiavehQF24.RelayPylon`
    / `BiaGarden` / `BiaDetail`; `RuneSizes` (the six runes, `OctaR`); `TkAudit`; `RidePose`; `DialogueFraming.Over` / `VoiceOver` /
    `Props`; `MusicSystem.Board` / `Silence` / `Theme` / `BossTrack` + the guard; `CloseUpFocus` releases on control;
    `WorldFlags.NextTalk`; `ControlsLegend.KeyboardPrompts`.
  - Build checks (`FightDemoBuilderQF24Checks.cs`): `HOLD CORRIDOR (QF24 5)`, `RIDE POSE (QF24 15)`, `NEXT TALK (QF24 22)`, `PROMPTS
    (QF24 17)`, `RUNE TOUCH (QF24 20)`, `MUSIC (QF24 18/20/21)`, `POST-PROCESSING (QF24 24)`, `PANTHER PLACE (QF24 8)`; check-run lines
    `VOICE OVERLAP / VOICE QUEUE (QF24 3)`, `TK AUDIT (QF24 14)`, `MUSIC (QF24 21)`, `POST FX (QF24 24)`, `STAR MAP (QF24 23)`.
  - `ApplyMixamoHumanMap(..., squareLegs)`: the QF23 leg / spine squaring only for Mixamo downloads (never `7_ride`).
  - Switches: `-routes biaveh_astdone` (Dan's order: the asteroid finished first). `Tools/Run-Check.ps1` = the muted, minimized,
    Below Normal check-run launcher (`-Exe <path> -Out <dir> -Args "<switches>"`).
- **Round 18 — Cattalus, Panther's homeworld (release 0.18.0)** (spec `Docs/CHAPTER_CATTALUS.md` incl. "Decisions and reconciliations"
  + "Proposed lines (Round 18, Code)"; status, decisions made, "For Dan to check" in `TODO.md`):
  - Scene `Cattalus`: `Editor/FightDemoBuilderCattalus.cs` (setup: Duchess / racer / trophy / videos, the atmosphere, the cats with
    baked fur variants `CatVariant`, the square, the prizes, the screen + studio, the course, the director wiring) +
    `...CattalusCity.cs` (the kit: `CardboardBox` / `CardboardMansion` / `CatTree` / `ScratchPost` / `Terrace` / `Fountain` /
    `TransitTower` / `LeaningTree` / `HillLine`, `CourseRoad` / `CourseGate` / `CourseToy`); numbers + zones + checkpoints
    `Runtime/CattalusLayout.cs`; the Grand Circuit `CattalusCourse` (one closed spline, 60 m zone pieces switched on round the racer
    so the 450° spiral can pass over itself; gates, toys, corner speeds); `Atmosphere_Cattalus`.
  - Flow `CattalusDirector.cs` (helpers as the mothership) + `CattalusDirectorFlow.cs` (CAT_02-06, the vignettes start) +
    `CattalusDirectorEnd.cs` (the race wrapper, CAT_08W / 08L, CAT_09 + vision 7 with the in-engine mark insert, CAT_10 + the meadow
    cinematic: Dan's clips if in, else `MeadowInEngine`, CAT_11, the vignettes, the bike hold); the race `CattalusRace.cs` (lights,
    gates, Duchess's AI paced from the course, toys, crashes +3 s, positions, Panther's lines); `CatatronScreen.cs` (the screen films
    the real level); `CatFolk.cs` (a city cat: clips at their real speed, `ClipMap`, voice-driven head / ears); `CattalusSphere.cs`
    (the rune + its lines); saves `CattalusState.cs` (`seven_cattalus`, select `seven_cattalus_select`; `RaceResult` kept as it was) +
    `CattalusDialogue`; aboard `Chapter1AboardCattalus.cs` (CAT_01 egg chair + the guided descent to the berth, CAT_12 pilot's chair +
    `HoloDisplay.MarksAlign / MarksJoin` + the Moon hologram + the rise above Cattalus + "To be continued").
  - Models: Duchess = `cleanup_cat.py` with `CAT_NAME=duchess_v1 CAT_SRC=Art/Source/duchess/duchess_v1.glb CAT_OUT=Art/Export/duchess
    CAT_PRE_ROTZ=90 CAT_HEAD_YAW=58 CAT_ATLAS=-0.085,0.318 CAT_NO_LAP=1 CAT_PRE_HEIGHT=0.98 CAT_SHOULDER=0.30 CAT_FLUFF=1` (~5 min;
    QF46 10: `-90` rigged her back to front, her head bone in her tail, from Round 18 to rc9; build check `CAT RIG FRONT`); racer / trophy = `Tools/Blender/cleanup_prop.py --
    <repo> cat_racer 24000 1.5 -90` / `cat_trophy 30000 1.0 0` (the trophy's ring -> `cat_trophy_ring.json`). Before the Unity build.
  - Lines: `python Tools/Voice/make_cattalus_lines.py` -> `Resources/Cattalus/cattalus_dialogue.json` + `Docs/CATTALUS-LINES.md`;
    voices `python Tools/Voice/generate_cattalus_voices.py [--speaker who --force]` (saved voices seven / cat / juniper / Duchess /
    steward / "TeedOff Barker") -> `Resources/CattalusVoice/`. SFX `cat_*` etc. in `generate_sfx.py`. The meadow clips: drop the colour
    masters into `Art/Video/color/cattalus_meadow_01..06.mp4`; Build everything makes the grayscale copies (ffmpeg) and plays them.
  - Switches: `-catcp <n>` (0 = CAT_01 aboard, 3 = the race, 6 = home), `-cattalus` (as from the star map), `-catplay` (player-style
    run `CattalusPlaytest.cs`; with `-catcp 3 -catlose` the runner-up path), `-catlose` (a sloppy rider: Duchess wins).
- **QF26 (release 0.18.1)** — Cattalus white-out (status + "For Dan to check (QF26)" in `TODO.md`; standing rules "Image
  quality" above): `ImageGate.cs` (HDR captures, the gate, the NaN hunt, subjects), `Atmosphere.FogColourAlong` / `Report` /
  `HeightOffset` (`_SevenFogYOff`), `FightDemoBuilderQF26Checks.cs` (`NORMALS`, `IMAGE GATE` paths), `SaveMesh` ->
  `UnshareZeroNormals`, the Cattalus city blocks (`CityBlocks`, 307 homes / cat trees / posts) + sunny `Atmosphere_Cattalus`,
  `Tools/image_gate.py`, `Tools/Run-ImageGate.ps1`. Before / after captures: `Docs/Previews/qf26/before|after*`.
- **QF27 (release 0.18.2)** — the meadow is Dan's clip `Art/Video/cattalus_meadow.mp4` (`CattalusDirectorEnd.MeadowVideo` +
  `MeadowCues`: lines, reactions and sounds by clip time; the meadow track from the first frame, faded over the last 6 s); subtitles
  draw above full-screen video (`ChapterUI.SetVideo`); `ImageGate.Expect(..., forShot)`. Colour masters `Art/Video/color/*.mov` stay out
  of git, untouched (the heaven ending later).
- **Round 19 — The Moon Finale (release 1.0.0-rc1)** (spec `Docs/CHAPTER_FINALE.md`; status, decisions, "For Dan to check" in `TODO.md`):
  scene `Finale` (`Editor/FightDemoBuilderFinale.cs`: Chapter 1's city round the same origin + the service district, the crossing, the
  door, the archive chamber; `FinaleLayout.cs`), flow `FinaleDirector.cs` / `FinaleDirectorFlow.cs` (FIN_02-07) / `FinaleDirectorEnd.cs`
  (FIN_08-15 + the credits), `TunnelerFight.cs` (boss "tunneler"), saves `FinaleState.cs` (`FinaleState.Released` = the one switch),
  FIN_01 aboard `Chapter1AboardFinale.cs`; lines `Tools/Voice/make_finale_lines.py` / `generate_finale_voices.py`; the credits' text
  `Resources/Finale/credits.txt`; FIN_14's colour game copy `Art/Video/color/cattalus_meadow_color_game.mp4` (the .mov untouched).
  `SevenRestPose.Kind.Kneel`. Switches: `-finale`, `-fincp <n>` (0 = FIN_01 aboard), `-finplay` (player-style run `FinalePlaytest.cs`:
  star map -> credits -> menu), `-finretry` (the confrontation's retry).
- **Round 20 — the Grand Circuit racing mode, Stage 1 (release 1.1.0-beta1, PUBLISHED `game-2000`)** (spec `Docs/RACING_MODE.md`; status, decisions, "For Dan
  to check" in `TODO.md`): scene `GrandCircuit` (`Editor/FightDemoBuilderGrandCircuit.cs`: both worlds' sets, the vehicle templates;
  `BuildGrandCircuitFromCommandLine` = that scene + the player only, for iteration - releases use Build everything), tracks as data
  `GcTrack` (turtle pieces sampled every metre, the shortcut a Hermite branch; `GcTrack.Cattalus()` / `Lunar()`), racers in track
  coordinates `GcRacer` (+ `GcAI`), the race / views / pads / pickups `GcGame`, `GcCam`, `GcHud`, `GcMenu` (its own pages), `GcSupport.cs`
  (`GcBoot` switches, `GcSave`, `GcPads`, the ghost), `GcVehicles` + `GcSevenRider` / `GcCatRider`, `GcVoice` (lines
  `Resources/GrandCircuit/gc_lines.json`, voices `python Tools/Voice/generate_gc_voices.py` -> `Resources/GcVoice/`). Unlock: the card
  after the credits (`GcSave.Unlock`), the main menu's **Grand Circuit** row. UiOverlay leaves this scene's HUDs on the players' cameras.
  Switches (with `-capture`): `-racingunlocked`, `-gcproof` (Round 21: one of each racer, 3 laps on every track: `GC PROOF (R21)`),
  `-gcsplit [-gcside]` (the setup pages through two virtual pads, then a split race driven by the bot through the pads: `GC SPLIT`,
  `GC SPLIT FRAME TIME`), `-gcmenu` (every page), `-gctrial` (a time trial, then one with its ghost). Quick tuning without a build:
  `python Tools/Model/gc_sim.py` (a Python model of the tracks, the handling and the AI).
- **Round 21 — Grand Circuit Stage 2 (release 1.1.0-beta2, `game-2004`)** (status, decisions, "For Dan to check" in `TODO.md`): five
  tracks `GcTrack.Venus / Mars / Europa / Asteroid / Mothership` (`GcTrack.Ids` = all seven, `Music` = each world's track, `SetPieces`;
  flags `Press`, `SetPiece`), their worlds `Editor/FightDemoBuilderGrandCircuit2.cs` (`GcCarve` = the one carved ground height for the
  mesh and every prop, `GcSupportsH` skips where the track passes under, the sets `BuildGcVenusSet` ...), the per-track arrays
  `GcGame.Sets / Atmos / Lowest`, the foundry's presses (`GcGame.Press`, `PressAhead` for the AI), `GcMover` (spinning flywheel / gears,
  shuttling rail carrier / crates), the Cetaceans on `Cetacean.Mode.Loop` beside the tube. **One of each racer** (`GcGame.SpawnField`;
  racer select greys the other player's locked racer). **AI:** `GcAI.Pace` from skill, `GcAI.Human` = the human-like test driver.
  Jumps cap the launch speed to land on the ramp (`JumpCaps`). Layout tools: `python Tools/Model/gc_close.py <Track> all [--keep n]`
  (closes a plan by solving its level straights) + `gc_sim.py geom` (closing error, self-clearance) + `gc_sim.py <Track>` (lap times;
  `GC_TRACK_SRC` = another GcTrack.cs). Switches: `-gcproof [-gconly venus,mars]` (one of each racer, 3 laps: `GC PROOF (R21)`,
  `GC AI ORDER`, `GC PRESSES`), `-gcplayers` (each racer as the player via a pad: `GC PLAYER`, `GC AI TUNING (R21)`), `-gcsplit` now
  tests the racer-taken rule (`GC RACER SELECT (R21)`) and races on Venus.
- **QF29:** `-europadivetest` (`EuropaDiveTest.cs`: 60 player-style attempts at the ice passage's mouth, ends `DIVE TEST (QF29 1)`);
  `HoverBike.LastSlide`; the release gate = `Tools/image_gate_score.py` (no new or worse failure vs `image_gate_baseline.json` +
  `image_gate_reference.json`; a chapter without a baseline must pass every shot); check runs step a fixed game time (`Time.captureDeltaTime`
  1/50 s per frame + a seeded random per scene; `-nodeterministic` = real time) - NOT yet deterministic (real-time clocks remain); the boss pilot goes to a waiting objective first.
History in `TODO-ARCHIVE.md`. **Next: make check runs deterministic (game-time clocks), pass the release gate, publish 1.0.0-rc1; then Dan plays it** (Round 19 + QF29 + QF28 status in `TODO.md`).
**Before: Dan plays 0.18.2** (QF27 status in `TODO.md`).
**Before: Dan plays 0.18.1** (QF26 status in `TODO.md`).
**Before: Dan plays 0.18.0** (Round 18 status in `TODO.md`).
**Before: Dan plays 0.17.4** (QF25 status in `TODO.md`).
**Before: Dan plays 0.17.3** (QF24 status in `TODO.md`).
**Before: Dan plays 0.17.2** (QF23 status in `TODO.md`).
**Before: Dan plays 0.17.0** (Round 17 status in `TODO.md`).
**Before: Dan plays 0.16.2** (QF21 + QF22 status in `TODO.md`).
**Before: Dan plays 0.16.0** (Round 16 status in `TODO.md`).
**Before: Dan plays 0.15.5** (QF20 status in `TODO.md`).
**Before: Dan plays 0.15.4** (QF19 status in `TODO.md`).
**Before: Dan plays 0.15.3** (QF18 status in `TODO.md`).
**Before: Dan plays 0.15.2** (QF17 status in `TODO.md`).
**Before: Dan plays 0.15.1** (QF16 status in `TODO.md`).
**Before: Dan plays 0.15.0** (Round 15 status in `TODO.md`).
**Before: Dan plays 0.14.3** (QF15 status in `TODO.md`).
**Before: Dan plays 0.14.2** (QF14 status in `TODO.md`).
**Before: Dan plays 0.14.1** (QF13 status in `TODO.md`).
**Before: Dan plays 0.14.0** (QF12 + Round 14 status in `TODO.md`).
**Before: Dan plays 0.13.1** (Round 13 status in `TODO.md`), then Round 14.
**Before: Dan plays 0.12.0** (Round 12 status in `TODO.md`), then Round 13.
**Before:** Dan plays 0.10.2, then Round 11
(`Docs/ROUND11.md`: Venus / the Elarim; open: Kyle's Elarim marking, first-play length). See `TODO.md`.
