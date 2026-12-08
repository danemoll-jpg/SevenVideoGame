# Music — 7: The Observer (Chapter 1)

Made by Dan in **Suno** (Instrumental on). Chapter 1 is short, so it uses just **three tracks**. Save each as MP3 in
`Unity/Assets/Audio/Music/` with the file name given; Code's music system picks them up by name (missing = silence).
Mood for the whole game: Kyle's art — misty, glowing, gentle, mysterious, a little melancholy; never bombastic.

| File | Title | Where it plays | Style prompt (paste into Suno) |
| --- | --- | --- | --- |
| `main_theme.mp3` | The Observer | Main menu; swells at **the city reveal**; returns for the tractor beam / liftoff | ethereal ambient orchestral, soft wordless female vocal, gentle piano, warm string pads, glassy bells, slow build to a wide hopeful swell, mysterious and tender, cinematic |
| `moon_prison.mp3` | Beneath the Mine | Everything inside the prison and ruins: cell, corridors, sneaking past the Scree, ancient passage | dark ambient, low drones, distant industrial machinery rhythm, metallic echoes, sparse lonely piano notes, faint low choir, cold cavern reverb, slow and uneasy, minimal, loopable |
| `aboard_saucer.mp3` | Free-Range | Aboard the saucer (interior, galley, the cat staying, free exploration after the chapter) | cozy retro-futurist lounge, soft electric piano, brushed drums, warm bass, light vibraphone, gently playful and warm, late-night calm, loopable |

The first vision has **no music** — it fades out and the vision's own shimmer sound carries the moment.

**Status:** all three made by Dan in Suno and saved in `Unity/Assets/Audio/Music/` (2026-11-17).

# Chapter 2 — Venus

Style (Dan, 2026-11-17): deep-space ambient electronica — ethereal evolving synths, reverb-heavy layers, sparse
whispered phrases, meditative; **not** new-age (no harps / flutes). Made by Dan in Suno (with whispers).

| File | Title | Where it plays | Style prompt |
| --- | --- | --- | --- |
| `venus_gardens.mp3` | The First Garden | Venus surface and gardens (VEN_01–04), the temple approach | deep space ambient electronica, ethereal evolving synth textures, layered reverb-heavy pads, slow shimmering drones, sparse whispered vocals, soft sub bass pulse, transcendental, meditative, immersive, vast and luminous, slow build, loopable |
| `venus_underground.mp3` | Venus Underground | Below ground: the burrows / tunnels and the Wormmaster's areas (Round 12) | dark deep space ambient, low evolving drones, cavernous reverb, granular synth textures, distant metallic resonance, slow heavy sub bass, sparse whispered vocals, tense and mysterious, subterranean, immersive, no drums, loopable |
| `venus_wormmaster.mp3` | The Wormmaster | **Made by Dan in Suno (2026-12-08), 2:28, in since QF61 (1.1.0-rc21).** The Wormmaster's fight (`MusicSystem.BossTrack`), from his first attack after "Come and do it yourself." to the holding cell closing, then back to `venus_underground`. Played as an intro (0-21.3 s) + a seamless loop body (21.3-114.6 s, 44 bars at 113 bpm; `venus_wormmaster_intro.ogg` / `_loop.ogg` from `Tools/Music/make_gc_loops.py`, the seam checked), so a 3-5 min fight never hits the song's fade-out. It starts with a beat from the first second (no quiet intro to skip). Ducked under every line like all music. The Grand Circuit's "Venus Gardens" (`gc_venus`, QF50 6's stand-in) no longer plays in the story; the credits list "The Wormmaster" after "Venus Underground" | Dan's Suno prompt (in chat) |

Both ~3:00, 48 kHz stereo. They contain whispered phrases, so **duck the music well under dialogue** (and drop it
further during spoken scenes if a whisper collides with a line). Dan may supply `_instrumental` versions later; if
present, prefer them during dialogue scenes.

**Status:** both made by Dan and saved in `Unity/Assets/Audio/Music/` (2026-11-17).

# Chapter — Europa

Made by Dan in Suno (2026-11-19), both ~3:00, instrumental.

| File | Title | Where it plays | Style prompt |
| --- | --- | --- | --- |
| `europa_underwater.mp3` | Europa | Under the ice: first descent, the Cetacean settlement, the race route, the temple, the calm after the escape | dreamy ambient underwater soundtrack, slow 70 bpm, warm analog synth pads, soft celesta and glass harmonica, gentle harp arpeggios, deep slow sub bass swells, distant whale-like synth calls, airy wordless female choir, long reverb, floating and weightless, sense of wonder and vast scale, seamless loop |
| `europa_base.mp3` | Europa Base | Tunneler's underwater base: approach, inside the base, freeing the Scree (Suno **Cover** of the Europa track, 1960s spy-thriller style) | 1960s spy thriller soundtrack, brooding and stylish, twangy surf-noir electric guitar riff, punchy brass stabs and muted trumpets, lush dramatic strings, walking double bass, brushed drums, minor-key chromatic melody, tense and cool, secret villain lair, industrial clanks low in the mix, seamless loop |

Because the base track is a cover of the underwater one, they share a melody: cross-fade between them at the base's
pressure chamber. The escape and the debrief follow the spec's own cues (the moment after the escape is meant to be quiet
before the Cetacean calls — fade the music out there and bring `europa_underwater` back in the temple).

**Status:** both made by Dan and saved in `Unity/Assets/Audio/Music/` (2026-11-19).

# Chapter — Mars (made by Dan in Suno, 2026-11-19, both ~3:00, saved in `Unity/Assets/Audio/Music/`)
| File | Where it plays |
| --- | --- |
| `mars_kingdoms.mp3` | The plains, the settlements, the ravine, the maintenance route, the temple, the ride back |
| `mars_viper.mp3` | Viper's intervention / the encounter at the temple approach |

# Chapter — Asteroid (made by Dan in Suno, 2026-11-20, both ~3:00, saved in `Unity/Assets/Audio/Music/`)
| File | Where it plays | Style prompt |
| --- | --- | --- |
| `asteroid_city.mp3` | The receiving chamber onward: the city cavern, the causeway ride, the factory controls, the archive (Dan: "should hit harder") | epic industrial cinematic, 105 bpm, a colossal machine city running at full power with no one left, massive driving drums and hammering anvil strikes, piston and steam-press rhythms, deep sub bass, huge brass swells, a soaring melancholy cello and celesta melody, relentless momentum, awe and loneliness, seamless loop |
| `asteroid_machinist.mp3` | The Machinist encounter (AST_07) | driving cinematic boss encounter, 120 bpm, relentless mechanical ostinato, heavy pistons and anvil percussion, steam hisses, tense low strings and brass, a ticking clockwork motif that speeds up, a duty-bound machine that will not stop, seamless loop |
Quiet moments (AST_06 the lost connection, the vision, AST_09, after the city falls silent, aboard): music fades out — the
script wants the silence (the cavern quiet "for the first time").

# Chapter — Biaveh / the Biavian mothership (made by Dan in Suno, 2026-11-21: mothership 3:38, Ratwing 4:08; in `Unity/Assets/Audio/Music/`)
| File | Where it plays |
| --- | --- |
| `biaveh_mothership.mp3` | The mothership: the arrival along the hull, the interior city, the relay districts, the ride back |
| `biaveh_ratwing.mp3` | Ratwing's appearances (BIA_05 / BIA_07 stingers) and the BIA_09 encounter |
Quiet moments (the quiet passage BIA_08 — near silence, the octahedron chamber + vision, BIA_12 aboard): music fades out.

# Chapter — Cattalus (Round 18)

Made by Dan in Suno, instrumental. Spec: `Docs/CHAPTER_CATTALUS.md`.

| File | Title | Where it plays | Style prompt |
| --- | --- | --- | --- |
| `cattalus_city.mp3` | Patches of Sun | Cattalus: CAT_01's city reveal, the berth, the streets, the Cat-a-tron square, registration, after the race | playful gentle chamber jazz, lazy sunny afternoon, pizzicato strings, soft clarinet melody, light vibraphone, brushed snare, warm upright bass, little mischievous flourishes and pauses, cozy and affectionate, unhurried 90 bpm, seamless loop |
| `cattalus_race.mp3` | The Grand Circuit | The race only, from the starting lights to the finish (practice lap too) | upbeat retro-futurist racing theme, driving synth bass arpeggio, bright brass stabs, fast brushed drums, playful whistled lead melody, festival crowd energy, cheeky and fun, 140 bpm, seamless loop |
| `cattalus_meadow.mp3` | The Leaning Tree | CAT_10, the meadow cinematic (about 72 s); kept for the heaven ending | tender cinematic piano and warm strings, soft wordless female hum, gentle acoustic guitar, golden afternoon, joyful lift as they run, then settling into stillness and peace, hopeful not sad, no drums, 70 bpm, about 90 seconds with a soft ending |

**Status:** all three made by Dan in Suno and saved in `Unity/Assets/Audio/Music/` (2026-11-22), each ~3:00. The meadow track is
longer than the ~72 s cinematic: start it with the cinematic and fade it out gently over the last seconds of segment 6.

The vision (CAT_09) has no music: the city track fades out and comes back after (QF24 item 20).

# Ending credits (the Moon finale, later)

| File | Title | Where it plays | Made how |
| --- | --- | --- | --- |
| `credits_theme.mp3` | The Observer (Reprise) | The closing credits over Kyle's original art, after the heaven meadow (Dan, 2026-11-22) | Suno **Cover** of `main_theme.mp3` (Dan: "especially since you only hear it in the menu"): fuller, warmer, resolved; ~3–4 min with a real ending, not a loop |

Style prompt for the cover: warm cinematic orchestral reprise, the same melody, soft wordless female vocal carried by full strings and gentle piano, glassy bells, slow and tender, opening intimate then swelling to a wide hopeful peak, a sense of homecoming and peace, ending softly on a held final chord, not loopable

**Status:** made by Dan in Suno ("Seven - Closing Credits", 3:00) and saved as `Unity/Assets/Audio/Music/credits_theme.mp3` (2026-11-22). Pace the credits to the track (~3:00) so the last card lands as the music ends.

# The Moon finale (Round 19; script `Docs/CHAPTER_FINALE.md`, 2026-11-22)

Order: FIN_01 `aboard_saucer` → FIN_02's city reveal `main_theme` (Chapter 1's swell) → FIN_02 berth to FIN_05 `moon_descent` →
FIN_06–07 `moon_witness` → FIN_08 first attack to FIN_09's impact `moon_tunneler` (cut dead at the impact) → FIN_10 and the start of
FIN_11 **silence** → FIN_11 resuming the archive to FIN_13's white `moon_transfer` → FIN_14 `cattalus_meadow` → credits `credits_theme`.

New tracks (Dan, Suno, instrumental):

| File | Title | Where it plays | Style prompt |
| --- | --- | --- | --- |
| `moon_descent.mp3` | Beneath the City | The berth, the service district, the Scree junction, the door, the chamber and the rune placement | dark ambient orchestral, slow 65 bpm, low strings and deep drones, distant soft choir, faint echo of the main theme melody on glassy bells, ancient and vast, a sense of arrival and destiny, cavernous reverb, building quietly, loopable |
| `moon_witness.mp3` | I Was There | FIN_06 the revelation ("Witness recognized", the vision fragments, "Yes. Share it.") and FIN_07 the network opening | intimate and luminous, solo piano and warm low strings, soft wordless female vocal, wonder and grief together, slow 60 bpm, gentle rising arpeggios like light travelling, swelling softly as the network opens, loopable |
| `moon_tunneler.mp3` | Tunneler | FIN_08 the confrontation, from his first attack to the impact in FIN_09 | dark driving industrial orchestral, heavy low percussion and machinery rhythm, grinding metallic textures, urgent low brass, tense string ostinato, minor key, relentless but not heroic, loopable |
| `moon_transfer.mp3` | Seven Ages | FIN_11 resuming the archive, the memories, FIN_12 "Received", FIN_13 the light and the fade to white | tender and grieving then luminous, solo piano and soft strings, wordless female vocal rising, the main theme melody slowly emerging, swelling into a bright transcendent peak, glassy bells, then fading into white silence, about 3 minutes, not loopable |

`moon_transfer` can be a Suno **Cover** of `main_theme.mp3` so the melody carries into the credits.

**Status:** all four made by Dan in Suno and saved in `Unity/Assets/Audio/Music/` (2026-11-22), ~3:00 each: "Beneath the Moon City" = `moon_descent.mp3`, "I Was There" = `moon_witness.mp3`, "Tunneler on the Moon" = `moon_tunneler.mp3`, "Seven Ages" = `moon_transfer.mp3`. `moon_transfer` plays once: time FIN_11–FIN_13 so the fade to white lands near its end (fade it out if the scenes run shorter).


# Grand Circuit (the racing mode) — racing versions (Dan, Suno; proposed 2026-11-25)

Wipeout-style electronic racing music, one per track, each a **Suno Cover of that world's own theme** (so the melody carries) with the
style prompt below. ~3:00, seamless loop, instrumental. Save as `Unity/Assets/Audio/Music/<file>`; missing = the world's normal theme.

| File | Track | Cover of | Style prompt |
| --- | --- | --- | --- |
| `gc_menu.mp3` | The Grand Circuit menus / racer select | `main_theme.mp3` | sleek futuristic electronic, warm analog synth pads, steady 110 bpm groove, glassy arpeggios, subtle breakbeat, anticipation, cool and stylish, seamless loop |
| `gc_cattalus.mp3` | Cattalus Grand Circuit (Unlimited) | `cattalus_race.mp3` | high-energy big beat electronica, 140 bpm, punchy breakbeats, funky slap synth bass, bright brass stabs, playful whistled lead, cheeky and fast, festival energy, seamless loop |
| `gc_moon.mp3` | Lunar Loop | `moon_prison.mp3` | dark driving drum and bass, 174 bpm, rolling reese bass, cold metallic percussion, industrial machinery hits, distant choir pads, tense and relentless, seamless loop |
| `gc_venus.mp3` | Venus Gardens | `venus_gardens.mp3` | euphoric progressive trance, 138 bpm, shimmering evolving synths, lush reverb pads, soft whispered vocal chops, driving four-on-the-floor kick, luminous and soaring, seamless loop |
| `gc_mars.mp3` | Mars Canyon | `mars_kingdoms.mp3` | aggressive breakbeat with epic edge, 150 bpm, huge war drums layered with electronic breaks, distorted synth bass, heroic brass riffs, dusty and fierce, seamless loop |
| `gc_europa.mp3` | Europa Under-Ice | `europa_underwater.mp3` | liquid drum and bass, 172 bpm, fluid rolling breaks, deep sub bass, airy female vocal pads, glassy bell arpeggios, whale-like synth calls, cool and flowing, seamless loop |
| `gc_asteroid.mp3` | Asteroid Foundry | `asteroid_city.mp3` | hard industrial techno, 135 bpm, pounding kick, clanking metal percussion, mechanical rhythms, gritty acid bass line, pistons and steam textures, relentless, seamless loop |
| `gc_mothership.mp3` | The Mothership | `biaveh_mothership.mp3` | soaring futuristic synthwave, 128 bpm, wide shimmering pads, gated drums, pulsing arpeggiated bass, ethereal choir, sleek and majestic, seamless loop |

**Status (2026-11-25):** made by Dan and saved in `Unity/Assets/Audio/Music/`: `gc_menu` ("Grand Circuit Menu"), `gc_cattalus`
("Cattalus Grand Circuit"), `gc_moon` ("Lunar Loop"), `gc_venus` ("Venus Gardens"), `gc_mars` ("Mars Canyon"), `gc_europa`
("Europa Under-Ice"), `gc_mothership` ("The Mothership"), 3:28–4:18 each. **No `gc_asteroid`** (Dan, out of Suno downloads): the
Asteroid Foundry track uses `asteroid_city.mp3` ("Asteroid City"), already right for it. **QF61 (2026-12-08): `gc_asteroid.mp3` ("Asteroid
Foundry", a Suno Cover of `asteroid_city`, 2:56) made by Dan**; its intro (0-15.7 s) + loop (15.7-172.7 s, 91 bars at 139 bpm) are cut from it
now, not from `asteroid_city`. The credits list all eight racing songs in a "the Grand Circuit" sub-list after "Closing Credits".
