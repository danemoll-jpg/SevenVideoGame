using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Seven
{
    /// <summary>
    /// QF53 check runs (Docs/RACING_MODE.md "Testing"): -gcqf53 = several AI races per track (-gcraces n, 2 laps each) with the
    /// numbers (pickups by place, catch-ups from the back, comets, gate boosts, pads, resets, lap times) and captures of the new things;
    /// -gcshortcuts = each shortcut timed against the main line by a perfect driver at full speed; -gcresettest = off every jump on
    /// purpose, the reset button, a racer pinned against scenery, in a full field and in split screen; -gcselectclip / -gcrecord = the
    /// recordings (with -record). Add -noqf53 for the rc13 rules (the "before" numbers).
    /// </summary>
    public partial class GcCaptureRun
    {
        // ------------------------------------------------------------------------------------------ several AI races per track
        IEnumerator QF53Run()
        {
            GcGame.ResetProofStats(); GcGame.LapsOverride = 2;
            var lapsBy = new Dictionary<string, List<float>>();
            foreach (var id in GcTrack.Ids)
            {
                if (GcBoot.Only != null && !GcBoot.Only.Contains(id)) continue;
                for (int race = 0; race < GcBoot.Races; race++)
                {
                    Random.InitState(5300 + race * 97 + GcTrack.IndexOf(id) * 13);
                    GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = new int[0]; GcGame.NextPads = new int[0]; Game.Results = null;
                    StartCoroutine(Game.RaceRun());
                    while (!Game.Running) yield return null;
                    var cam = Observer(); var gc = cam.GetComponent<GcCam>(); cam.enabled = false;
                    var want = new Queue<(string what, GcRacer r)>(); var shot = new HashSet<string>();
                    if (race == 0)
                        foreach (var r in Game.Racers) r.Event += (x, e) =>
                        {
                            string k = e == "use:comet" ? "comet" : e == "use:seeker" ? "seeker" : e == "use:slick" ? "slick" : e == "use:bolt" ? "bolt" : e == "boostpad" ? "boostpad" : e == "gateboost" ? "gate_boost" : e == "shortcut" ? "shortcut" : e == "seeker_hit" ? "seeker_hit" : e == "slid" ? "slid" : null;
                            if (k != null && !shot.Contains(k) && want.Count < 3) { shot.Add(k); want.Enqueue((k, x)); }
                        };
                    float t0 = Time.time; int startShots = 0;
                    while (!Game.Over)
                    {
                        // QF53 (1): the Lunar Loop's start, from a chase camera at racing speed
                        if (race == 0 && id == "lunar" && startShots < 12 && Time.time - t0 > startShots * 1.6f + 1f)
                        {
                            var lead = Game.Racers.OrderBy(r => r.Place).First(); startShots++;
                            gc.Target = lead; gc.Snap(); cam.enabled = true; yield return null; yield return null;
                            yield return Shot($"gc_lunar_start_{startShots:00}_s{lead.S:0}", Subj(lead), "the leader at speed out of the start", cam); cam.enabled = false;
                        }
                        if (want.Count > 0)
                        {
                            var (what, r) = want.Dequeue();
                            if (r != null) { gc.Target = r; gc.Snap(); cam.enabled = true; for (int f = 0; f < 8; f++) yield return null; yield return Shot($"gc_{id}_{what}", Subj(r), r.Label + " - " + what, cam); cam.enabled = false; }
                        }
                        yield return null;
                    }
                    while (Game.Results == null) yield return null;
                    if (!lapsBy.TryGetValue(id, out var l)) lapsBy[id] = l = new List<float>();
                    l.AddRange(Game.Racers.SelectMany(r => r.LapTimes));
                    cam.enabled = true; Game.Results = null; Game.Quit(); yield return null;
                }
            }
            GcGame.LapsOverride = 0;
            Log(GcGame.PickStatsLine());
            Log($"GC CATCH-UP (QF53 2{(GcGame.Old ? ", rc13 rules" : "")}): of the racers in the back two after lap 1, {GcGame.CatchUps} of {GcGame.BackStarters} finished 2+ places higher; comets used {GcGame.CometsUsed}, places gained over a comet {GcGame.CometPlacesGained} ({GcGame.CometPlacesGained / (float)Mathf.Max(1, GcGame.CometsUsed):0.0} each)");
            foreach (var kv in lapsBy) Log($"GC LAP TIMES (QF53{(GcGame.Old ? ", rc13 rules" : "")}) {kv.Key}: {kv.Value.Count} laps, best {GcGame.Fmt(kv.Value.Min())}, mean {GcGame.Fmt(kv.Value.Average())}");
        }

        // ------------------------------------------------------------------------------------------ the shortcuts, timed
        /// <summary>QF53 (4): a perfect driver (skill 1) alone at full speed, from 80 m before the fork to 80 m past the join, once on the
        /// main line and once through the shortcut (the same vehicle - 7's bike): the gain = main - shortcut.</summary>
        IEnumerator ShortcutRun()
        {
            var lines = new List<string>();
            foreach (var id in GcTrack.Ids)
            {
                if (GcBoot.Only != null && !GcBoot.Only.Contains(id)) continue;
                Game.BuildTrack(id); var b = Game.Track.Branch; if (b == null) { lines.Add($"{id}: no shortcut"); continue; }
                var t = new float[2]; var posts = new int[2]; var pads = new int[2];
                for (int mode = 0; mode < 2; mode++)
                {
                    Game.SpawnField(new int[0], new int[0], 1);
                    var r = Game.Racers[0]; r.AI = new GcAI(77, 1f) { ShortcutChance = mode == 1 ? 1f : 0f };
                    float a = Game.Track.Wrap(b.JoinFrom - 260f), from = Game.Track.Wrap(b.JoinFrom - 80f), to = Game.Track.Wrap(b.JoinTo + 80f);
                    r.Init(Game.Track, a, 0f); r.V = r.Stats.Top; r.Lap = 1; r.NextGate = GcRacer.GatesPerLap; r.Snap();
                    float span = Game.Track.Ahead(from, to), clock = -1f, d0 = 0f, prevAh = Game.Track.Ahead(from, r.Progress); int guard = 0;
                    while (guard++ < 20000)
                    {
                        float dt = Mathf.Min(Time.deltaTime, 0.05f);
                        r.In = r.AI.Drive(r, Game.Racers, dt); r.Step(dt, Game.Racers); Game.TestTick(dt);
                        float ah = Game.Track.Ahead(from, r.Progress);
                        if (clock < 0f && ah < prevAh && !r.OnShortcut) { clock = 0f; d0 = r.Distance - ah; }   // (it just passed the start mark)
                        else if (clock >= 0f) { clock += dt; if (r.Distance - d0 >= span) break; }
                        prevAh = ah;
                        yield return null;
                    }
                    t[mode] = clock; posts[mode] = r.PostHits; pads[mode] = r.PadBoosts;
                    if (mode == 1 && r.Shortcuts == 0) lines.Add($"{id}: the driver did not take the shortcut");
                }
                lines.Add($"{id}: main {t[0]:0.00} s, shortcut {t[1]:0.00} s -> {(t[0] - t[1] >= 0f ? "saves" : "LOSES")} {Mathf.Abs(t[0] - t[1]):0.00} s (pads on the way {pads[0]} / {pads[1]}, posts hit {posts[1]}; the shortcut {b.Length:0} m vs the main line {Game.Track.Ahead(b.JoinFrom, b.JoinTo):0} m)");
                foreach (var rr in Game.Racers) Destroy(rr.gameObject); Game.Racers.Clear();
            }
            Log($"GC SHORTCUTS (QF53 4{(GcGame.Old ? ", rc13 rules" : "")}): a perfect driver at full speed from 80 m before each fork to 80 m past the join - " + string.Join(" | ", lines));
        }

        // ------------------------------------------------------------------------------------------ off the track on purpose
        /// <summary>QF53 (8): each track with a full field and one player (the human-like bot through a pad): every jump of the lap is
        /// missed on purpose (a hard shove sideways in the air - by the player and by an AI), the reset button pressed on a straight, a
        /// racer pinned against scenery (no progress) - each must be back on the line, facing forward, quickly. Then the same in split screen.</summary>
        IEnumerator ResetRun()
        {
            MakePads(); var all = new List<string>(); float worst = 0f; int missed = 0, back = 0, button = 0, stuck = 0, stuckBack = 0;
            foreach (var id in GcTrack.Ids.Concat(new[] { "lunar#split" }))
            {
                string tid = id.Split('#')[0]; bool split = id.EndsWith("#split");
                if (GcBoot.Only != null && !GcBoot.Only.Contains(tid)) continue;
                GcPads.Device[0] = _pads[0]; GcPads.Device[1] = split ? _pads[1] : null; _bots[0] = GcAI.Human(500); _bots[1] = GcAI.Human(501);
                var drive = StartCoroutine(DriveHumans());
                GcGame.LapsOverride = 1; GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = tid; GcGame.NextRacers = split ? new[] { 0, 1 } : new[] { 0 }; GcGame.NextPads = split ? new[] { 0, 1 } : new[] { 0 }; Game.Results = null;
                StartCoroutine(Game.RaceRun());
                while (!Game.Running) yield return null;
                var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
                var victims = Game.Humans.Concat(Game.Racers.Where(r => !r.Human).Take(1)).ToList();
                var falls0 = victims.ToDictionary(v => v, v => v.Falls); var shoved = new HashSet<(GcRacer, int)>(); bool pressed = false, pinned = false, shotFall = false, shotReset = false; float t0 = Time.time;
                while (!Game.Over && Time.time - t0 < 200f)
                {
                    foreach (var v in victims) if (v.Air && v.AirTime > 0.2f && shoved.Add((v, v.Lap * 1000 + Mathf.RoundToInt(v.S / 100f)))) { v.TestMissJump(); missed++; }   // each jump once a lap (the retry after the reset is ridden normally)
                    if (!shotFall && victims[0].Respawns > 0 && victims[0].GhostT > 0.2f && victims[0].GhostT < 0.7f) { shotFall = true; yield return Shot($"gc_reset_{tid}{(split ? "_split" : "")}_back_after_a_fall", Subj(victims[0]), "back on the line after missing the jump", cams); }
                    var h = Game.Humans[0];
                    if (!pressed && Time.time - t0 > 14f && !h.Air && (h.On.Flags(h.S) & (GcTrack.F.Loop | GcTrack.F.Cork | GcTrack.F.Gap)) == 0)
                    {
                        pressed = true; int before = h.Resets; float s0 = h.S;
                        _pressView[0] = true; for (int f = 0; f < 4; f++) yield return null;
                        button++; Log($"GC RESET TEST (QF53 8) {tid}{(split ? " (split)" : "")}: the reset button (View) on pad 1 at s {s0:0} -> resets {before} -> {h.Resets}, now at s {h.S:0} ({s0 - h.S:0} m back), facing {h.Psi:0} deg, {h.V * 3.6f:0} km/h, ghosted {h.GhostT > 0f}");
                        if (!shotReset) { shotReset = true; yield return Wait(0.15f); yield return Shot($"gc_reset_{tid}{(split ? "_split" : "")}_button", Subj(h), "back on the track after the reset button", cams); }
                    }
                    if (!pinned && Time.time - t0 > 30f) { pinned = true; var v = Game.Racers.Where(r => !r.Human).Skip(1).FirstOrDefault() ?? h; v.TestStuck = 5f; stuck++; int r0 = v.AutoResets; StartCoroutine(WatchStuck(v, r0)); }
                    yield return null;
                }
                foreach (var v in victims) { int f = v.Falls - falls0[v]; back += f; worst = Mathf.Max(worst, v.LastResetTook); }
                stuckBack += _stuckOk; _stuckOk = 0;
                while (Game.Results == null) yield return null;
                all.Add($"{tid}{(split ? " (split)" : "")}: falls {victims.Sum(v => v.Falls)}, resets {Game.Racers.Sum(r => r.Resets)} (automatic {Game.Racers.Sum(r => r.AutoResets)})");
                StopCoroutine(drive); _want[0] = _want[1] = default;
                Game.Results = null; Game.Quit(); yield return null;
            }
            GcGame.LapsOverride = 0; GcPads.Device[1] = null;
            Log($"GC RESET TEST (QF53 8): jumps missed on purpose {missed}, falls -> back on the line {back} (the slowest {worst:0.0} s from leaving the track to back on it, was up to ~7.5 s + a gate up to 1/8 lap back), the reset button {button}, pinned racers {stuck} -> reset by themselves {stuckBack}; " + string.Join(" | ", all));
        }
        int _stuckOk;
        IEnumerator WatchStuck(GcRacer v, int r0) { float t = 0f; while (t < 6f && v != null) { if (v.AutoResets > r0) { _stuckOk++; Log($"GC RESET TEST (QF53 8): {v.Label} pinned against scenery -> reset by itself after {t:0.0} s"); yield break; } t += Time.deltaTime; yield return null; } Log($"GC RESET TEST (QF53 8): {v?.Label} pinned - NOT reset within 6 s"); }

        // ------------------------------------------------------------------------------------------ QF53 (9): the camera angles
        /// <summary>Two tracks (Cattalus: its loop + corkscrew; Mars: its jumps), one player: Y cycles far chase -> close chase -> cockpit
        /// (captured on a straight, in a loop / the corkscrew and in the air for each), R3 held = a look behind; then split screen with
        /// each player on a different view; the choice is saved per player.</summary>
        IEnumerator CamRun()
        {
            MakePads(); int shots = 0;
            foreach (var tid in new[] { "cattalus", "mars", "mars#split" })
            {
                string id = tid.Split('#')[0]; bool split = tid.EndsWith("#split");
                GcSave.SetCam(0, 0); GcSave.SetCam(1, split ? 2 : 0);
                GcPads.Device[0] = _pads[0]; GcPads.Device[1] = split ? _pads[1] : null; _bots[0] = GcAI.Human(610); _bots[1] = GcAI.Human(611);
                var drive = StartCoroutine(DriveHumans());
                GcGame.LapsOverride = 3; GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = split ? new[] { 3, 4 } : new[] { 0 }; GcGame.NextPads = split ? new[] { 0, 1 } : new[] { 0 }; Game.Results = null;
                StartCoroutine(Game.RaceRun());
                while (!Game.Running) yield return null;
                var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray(); var gc = Game.Cams[0];
                yield return GameWait(4f);
                if (split) { yield return Shot($"gc_cam_{id}_split_far_and_cockpit", Subj(Game.Humans[0]), "player 1 far chase, player 2 cockpit", cams); shots++; }
                else
                {
                    for (int m = 0; m < 3; m++)
                    {
                        if (gc.Mode != m) { _pressY[0] = true; for (int f = 0; f < 4; f++) yield return null; }
                        yield return GameWait(0.6f);
                        yield return Shot($"gc_cam_{id}_{GcCam.ModeNames[m].Replace(' ', '_')}_straight", Subj(Game.Humans[0]), "the " + GcCam.ModeNames[m], cams); shots++;
                        _holdR3[0] = true; yield return GameWait(0.3f); yield return Shot($"gc_cam_{id}_{GcCam.ModeNames[m].Replace(' ', '_')}_look_back", Subj(Game.Racers.Where(r => r != Game.Humans[0]).OrderBy(r => Mathf.Abs(r.Distance - Game.Humans[0].Distance)).First()), "looking behind", cams); _holdR3[0] = false; shots++;
                        // the same view through the next loop / corkscrew and the next jump
                        float t0 = Time.time; bool inv = false, air = false;
                        while (Time.time - t0 < 45f && !(inv && air) && !Game.Over)
                        {
                            var h = Game.Humans[0];
                            if (!inv && (h.On.Flags(h.S) & (GcTrack.F.Loop | GcTrack.F.Cork)) != 0 && Upside(h)) { inv = true; yield return Shot($"gc_cam_{id}_{GcCam.ModeNames[m].Replace(' ', '_')}_upside_down", Subj(h), "upside down in the " + GcCam.ModeNames[m], cams); shots++; }
                            if (!air && h.Air && h.AirTime > 0.5f) { air = true; yield return Shot($"gc_cam_{id}_{GcCam.ModeNames[m].Replace(' ', '_')}_in_the_air", Subj(h), "over the jump in the " + GcCam.ModeNames[m], cams); shots++; }
                            yield return null;
                        }
                    }
                    if (Game.Over) Log($"GC CAMERA TEST (QF53 9) {id}: the race ended before every view was captured");
                    Log($"GC CAMERA TEST (QF53 9) {id}: Y cycled far chase -> close chase -> cockpit, now '{GcCam.ModeNames[gc.Mode]}', saved for player 1 = '{GcCam.ModeNames[GcSave.Cam(0)]}' (must match)");
                }
                StopCoroutine(drive); _want[0] = _want[1] = default; while (Game.Results == null && !Game.Over) { Game.Over = true; yield return null; }
                yield return null; Game.Results = null; Game.Quit(); yield return null;
            }
            GcGame.LapsOverride = 0; GcPads.Device[1] = null; GcSave.SetCam(0, 0); GcSave.SetCam(1, 0);
            Log($"GC CAMERA TEST (QF53 9): {shots} captures of the three views (straight, upside down, in the air, looking behind; split screen with a different view per player)");
        }

        IEnumerator GameWait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }
        // ------------------------------------------------------------------------------------------ the recordings (with -record)
        /// <summary>QF53: the racer select scrolling through all seven racers (~1 minute; each quote heard once).</summary>
        IEnumerator SelectClipRun()
        {
            PlaythroughRecorder.File("racer_select");
            var m = Game.Menu; GcGame.NextMode = GcGame.Mode.Race; m.Players = 1; m.Open(); yield return Wait(2f);
            m.Show(GcMenu.Page.Racer); m.Highlight(0, 0); yield return Wait(8f);
            for (int k = 1; k < GcStats.All.Length; k++) { m.Highlight(0, k); yield return Wait(8.2f); }
            m.Highlight(0, 0); yield return Wait(2.5f);
            Log($"GC SELECT CLIP (QF53 7): {GcStats.All.Length} racers shown, quotes spoken {GcVoice.QuotesSpoken}");
            m.Close();
        }
        /// <summary>QF53: one race on the given track from the player's seat (the human-like bot on pad 1, full screen, 3 laps).</summary>
        IEnumerator RecordRun()
        {
            var id = GcBoot.RecordTrack; int k = GcTrack.IndexOf(id);
            MakePads(); GcPads.Device[0] = _pads[0]; _bots[0] = GcAI.Human(900 + k); var drive = StartCoroutine(DriveHumans());
            GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = new[] { k % GcStats.All.Length }; GcGame.NextPads = new[] { 0 }; Game.Results = null;
            PlaythroughRecorder.File($"race_{k + 1}_{id}");
            StartCoroutine(Game.RaceRun());
            while (Game.Results == null) yield return null;
            yield return Wait(4f);
            var h = Game.Humans[0];
            Log($"GC RECORD (QF53): {Game.Track.Name} as {h.Label}: place {h.Place}, {GcGame.Fmt(h.FinishTime)}");
            StopCoroutine(drive); _want[0] = default; Game.Quit();
        }
    }
}
