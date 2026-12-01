# The blobs (QF46 6): what each was and what it is now
Facts are from the code and git (before = `51f323f4`, first pass = `ee2020b6`, wider pass = `819d4f61`). Counts marked ~ are from scans of saved scenes; "up to" = the builder's attempts, some skipped.

| Chapter / place | What it was | What it is now |
|---|---|---|
| **First pass: every `Lump()` caller** | | |
| Moon, hall | `LooseStone` (1) | a block from the pillar's capital, on its stump |
| Moon, hall / vision chamber | `Rubble` (12), `RuinRubble` (6) | dressed blocks (a few column drums in the hall) |
| Moon, lunar door | the lock collapse (8), `FallenChunks` (7), `HallFallenRib` (2) | blocks + one drum; vault blocks; a length of rib + a block |
| Moon, shaft | `ChasmRubble` (14) | blocks and column drums |
| Venus, gardens | `Shrub` (~129), `Tree` (~94 trees, 4 lumps each, court included) | leaf rosettes with pods; tree ferns |
| Venus, road | hanging plants (63), lamp posts, marker stones | leafy vines from the arches; curled root posts; layered slabs |
| Venus, gully | rubble (40), far lip (9), walkway crust (18), slab chips (6) | rock ledges + blocks; edge blocks; cracked beds; dressed stones |
| Venus, basin / broken channel | mounds (30), channel pieces (8) | ledges on the terrain; the channel's broken stone |
| Venus, control chamber | the devices' cores / crystal (3) | cut six-sided crystals |
| Mars, ravine | `RavineWallRock` (~109), `FloorRubble` (~68; 5 hung over the channel) | layered rock buttresses; fallen blocks + wind-cut ledges, none over the channel |
| Mars, market / plain | goods (16), `Boulders` (140) | tied grain sacks; wind-cut ledges (`RockLedges`) |
| Round 4 cave | hanging ledge (4 lumps), `MouthRim` (~22), `Boulders` (~19) | rock beds (flat underside still at `RatwingCeil`); tilted beds; floor ledges |
| Mothership, garden | blossom lumps on trees / shrubs, lumps on the terrace plants (~115 in all), and beds using the lumpy `Tree` / `Shrub` | a new garden (`BiaGarden`): trees, topiary, ferns, flowers, vines, hedges, a ring sculpture, round benches, set stones |
| Mothership, garden memory + districts | plants built with the old `Tree` / `Shrub` (~20 and ~15 lumps) | the old lump shapes are gone; I didn't re-check each new plant |
| **First pass: every `Markers.Rock` caller** | | |
| Finale, side bay | `AccessRubble`, 16 floating rocks: Dan's "blob curtain". **It was `Markers.Rock`, not `Lump()`** | the curtain of ancient chimes (`ChimeCurtain`) |
| Finale, breach | `BreachRubble` (2-3 a panel, or 8 if the scene was skipped) | flat-faced broken blocks (`Markers.Slab`) in a reworked scene |
| Finale, chips | `FallenStoneChip` | `Markers.Slab` |
| Fights: Viper | plaza debris (8), venom globs (4) | flat-lying blocks; smooth droplets |
| Fights: Wormmaster | root debris (8), wave humps (7) | 5 snapped roots + 3 slabs; 7 arched roots |
| Fights: Machinist, Ratwing, Tunneler | `Markers.Rock`, only if their own debris kit was missing | `Markers.Slab`, same backup use |
| Mars dust / sentry smoke | hard-edged shapes (9 / 5; smooth balls after the first pass) | soft cards that face the camera |
| Viper's eyes, vision arm glow | tiny rocks used as glows | small clean spheres |
| **Other blobs, not from those two generators** | | |
| Fight demo | `RockMesh`: 5 meshes, 40 of the 60 debris pieces if all were placed | chipped stones |
| Mothership, hanging gardens | smooth leaf balls, 10 a bowl (~180 found) | leaf crowns + bowl plants |
| Cattalus, course bushes / leaning tree / quiet corner | smooth leaf balls: 54 / 58 / 2 | leaf crowns / leaf crowns / grass tufts + cardboard-box hedges |
| Cattalus race | hanging toy mice (15) | a snout, seam, ears, eyes, nose and whiskers |
| Cattalus city | cable-car pod (1), hanging transit ball (1) | a plated cable car; the ball stays (story), now with seams and caps |
| Asteroid, the cradle's clamp jaws | four smooth ball pads | ridged grips |
| Grand Circuit, Cattalus | giant ball, yarn and mouse toys (4 heaps, 33 balls found) | `GcToy`: jingle ball (its slots are flat dark inlays), wound yarn ball, mouse |
| Grand Circuit, Mars | smooth ellipsoid rocks (~6,900) | flat-sided slabs + ledges |
| Grand Circuit, Venus | smooth leaf canopies and plants (~160 found) | leaf crowns; the great tree's nine outer crowns on limbs |
| Grand Circuit, mothership | 131 gumdrop towers, many seeming to float | stepped towers on podiums, none over 500 m out, so fewer |
| Grand Circuit, Europa | half-ball ice huts (11) | ice-block huts with a lit doorway |
| Veyra's ring (space shots + window) | up to 700 stretched spheres, like dark pebbles | flat-faced broken ice (`Markers.Splinter`) |
| Europa, craft | 13 egg-shaped hulls and cabins, Tunneler's ship included | plated submarines (frames, bow port, tanks, skids, tail, cabin) |
| Europa, settlement | 4 bare half-shell chambers | ribs, rims, lit windows, a strut to the platform |
| Mars, temple island | smooth 60 m rock core (`IslandRock`) | same core inside layered rock (`IslandStrata`) |
| Old Venus window backdrop (Saucer scene) | 160 dark sphere trees | trunks with leaf crowns |
| Mothership arrival hall | 46 towers' round feet seemed to hang | feet sunk into the floor, on plinths |
| Finale, mining cavern floor | 46 flat dust patches that read as spots (flat discs, not blobs) | same 46 discs in a darker dust (`Fin_cavern_dust`); they are still discs |

**Why the old check missed them, and what the new one does.** The old `BLOB PROPS` only looked for the text `Lump(` in editor code, and only Europa could fail. It never saw `Markers.Rock` (runtime code, where Dan's curtain came from) or plain `Ellipsoid`s. The new check tests shape, not names, on every scene saved in a batch build (switched-off objects included), and on the view, hologram and saucer prefabs in full builds. In any material it rejects: noisy lumps (0.2-60 m), smooth balls (0.8-400 m, or from 0.5 m in rock, ice, soil or leaf), bare gumdrops (2-400 m), and heaps of 3+ smooth balls that together reach 0.8 m. In scenes it also rejects loose rock-like pieces that touch nothing, and once per build it searches all scripts for the old generators or copies of them. Any hit goes into `BuildFailures`: the player is still written, but the build ends with an error. In check runs (`-capture`), `BlobWatch` tests newly seen meshes every 5 s and at each boss fight's start; it logs FAIL but doesn't stop the run.
**Result:** see the QF46 status in `TODO.md`. The build fails if anything here comes back.

**Allowed on purpose (`BlobShape.Allowed`; noisy lumps never are).** Each entry covers every ball in objects with that text in their name:
- **Any scene:** `GuideLight` (guide light), `BubbleHelmet` (her glass helmet).
- **Mars:** `_Roofs` (masonry domes), `TempleRoof` (the temple's dome), `IslandRock` (its core, now clad).
- **Venus:** `Dais` (turned dais), `Ground_` (the ground itself).
- **Europa:** `BlastShell`, `BlastCore` (the escape's fireball), `Transport0/1/2_Hull` (plated submarines; judged from Tunneler's craft, which the same code builds, not from the transports themselves).
- **Asteroid:** `Cradle_Arm` (pads), `Foundry_Ast_metal` (boiler ends), `Maint_Body_Ast_metal` (System's body), `Hall_FloorLanes_Ast_metal` (hoppers), `Machinist_Coupling` (before they are fitted to him), `Container_Body` (cargo canister).
- **Mothership:** `CityLight`, `District1Light` / `2` / `3`, `Bia_TransitLights`, `Bia_ChamberQF24_Bia_glow` (all lights), `Bia_Temple_Bia_pale_soft` (the memory vault, seen from inside).
- **Cattalus:** `TransitBallBody` (story ball), `MeadowHills` (far hills, 230-370 m), `LeaningTree_Cat_bark` (knuckles in its limbs).
- **Finale:** `ArchivePlatform` (turned platform), `SneakCover_Moon_metal` (a pump's drum).
- **Grand Circuit:** `GcToy_YarnBall` (wound strands, loose tail), `GcToy_JingleBall` (bands, slots, seam), `GcToy_Mouse` (ears, eyes, whiskers, tail); these also match by the parent's name. `GcMothership_Gc_bia_globe` (light globes), `GcEuropa_Gc_europa_tube_ring` (a mast lamp), `GcMothership_Gc_bia_dark`. Parts of the ShiftStorm jets (under `JetstreamModel/` and `ScramblerModel/`) count as imported models.
- **The saucer's furniture, in any scene:** `ChairShell`, `ChairLining`, `PilotShell`, `PilotLining`, `PilotSeatCushion` (chairs), the sofas' arms, `Pods` (console), `WindowGlass` (curved glass).
- **Saucer scene:** `Earth`, `Asteroid_Rock` (the asteroid), `Asteroid_Ring` (distant rivets), `Asteroid_ArchiveLamp`, `Asteroid_RouteLights` (lights).
- **Only while playing** (names that start with these): `Veyra` (planet), `Mothership` (egg-shaped ship), `GuardianOrb` (story orbs), `MsIn_Tower` (terraced towers), `Shield` (Grand Circuit), `PassageShape` (the travel passage); anything with no material is skipped; also `GuideLight` and `BubbleHelmet`. `BlobWatch` uses the list above too, but ignores which scene an entry is for.

**What it still can't see:** imported models and skinned characters; unreadable meshes; particles; open shells (like Europa's old half-domes) when 15 % or more of their edges are open; very flat or thin shapes; pieces under 16 or over 6,000 triangles; shapes past the size limits; a new ball added to an allowed object; parts in different submeshes, which are tested apart. Floating only means touching nothing within 8 cm, so a lump on a thin cord counts as held, and switched-off objects and prefabs aren't checked for it. `BlobWatch` skips meshes over 6,000 vertices and smooth shapes drawn with an additive shader, has no heap or floating test, tests each mesh once (so not again if scaled up), and tests Unity spheres / capsules once per scene and object name. It also can't judge whether a shape reads as the right thing: that still needs a look at the captures.
