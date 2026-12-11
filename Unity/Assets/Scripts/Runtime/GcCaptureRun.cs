using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Seven
{
    /// <summary>
    /// Round 20 check runs (with -capture): -gcproof = the AI on every vehicle (two of each) completes 3 laps on both tracks
    /// (falls, fall-throughs, walls, the loop / corkscrew minimum speed, the jump, the shortcut); -gcsplit = the setup pages played
    /// with two virtual pads (player 2 presses A to join), then a 2-player split-screen race against 4 AI, the two human slots
    /// driven by the bot THROUGH those pads, frame time measured; -gcmenu = every page captured; -gctrial = a time trial, then a
    /// second with its ghost. Captures go through the image gate; every on-screen string is checked for keyboard keys.
    /// </summary>
    public partial class GcCaptureRun : MonoBehaviour
    {
        public GcGame Game; ChapterCapture C; int _n;
        readonly Gamepad[] _pads = new Gamepad[2]; readonly GcAI[] _bots = new GcAI[2];
        readonly Dictionary<GcRacer, float> _minAssist = new Dictionary<GcRacer, float>(); readonly Dictionary<GcRacer, int> _loops = new Dictionary<GcRacer, int>(), _corks = new Dictionary<GcRacer, int>(), _jumps = new Dictionary<GcRacer, int>(), _cuts = new Dictionary<GcRacer, int>();
        bool _rosterShots;
        Camera _obs; int _rideN, _rideOff; float _hipsWorst, _palmWorst;
        readonly Dictionary<string, (int n, int off, float hips, float palm, float k)> _ride = new Dictionary<string, (int, int, float, float, float)>();   // Round 22: per rider

        IEnumerator Start()
        {
            C = ChapterCapture.Ensure(); GcSave.ResetTest();
            // QF36: a muted run also PAUSES the listener (DemoBoot), which freezes every source - music timing can't be measured. The
            // Grand Circuit runs unpause it at volume 0: still silent (the output peak is logged at the end and must stay 0)
            if (DemoBoot.Muted) { AudioListener.volume = 0f; AudioListener.pause = false; Log("GC TEST (QF36): the listener unpaused at volume 0 (muted: nothing is heard) so the music's timing runs"); }
            Log($"GC TEST (R20): proof {GcBoot.Proof}, split {GcBoot.Split}, menu {GcBoot.MenuShots}, trial {GcBoot.Trial}, players {GcBoot.Players}; test speed {DemoBoot.TestSpeed}; tracks {GcTrack.Ids.Length}");
            yield return null;
            if (GcBoot.MusicTest) yield return MusicRun();
            if (GcBoot.MenuShots) yield return MenuRun();
            if (GcBoot.Proof) yield return ProofRun();
            if (GcBoot.Split) yield return SplitRun();
            if (GcBoot.Trial) yield return TrialRun();
            if (GcBoot.Players) yield return PlayersRun();
            if (GcBoot.QF53) yield return QF53Run();
            if (GcBoot.DiffTest) yield return DiffRun();             // QF59 (3)                 // QF53: several AI races per track + the numbers
            if (GcBoot.Shortcuts) yield return ShortcutRun();
            if (GcBoot.ResetTest) yield return ResetRun();
            if (GcBoot.CamTest) yield return CamRun();
            if (GcBoot.QF68) yield return QF68Run();   // QF68: no captions in a race, the finish bar
            if (GcBoot.QF65) yield return QF65Run();   // QF65: the Cetacean's view in its tank + Viper's boss beat
            if (GcBoot.SelectClip) yield return SelectClipRun();
            if (GcBoot.Record) yield return RecordRun();
            Log(ImageGate.Summary(DemoBoot.CaptureDir));
            Log(GlyphSummary());
            C.Finish("GC TEST (R20) done");
        }
        void Log(string s) => GcGame.Log(s);

        /// <summary>QF36: every song - the menu's and each track's - plays its intro, hands over into the loop body on the sample and the body
        /// wraps to its start with nothing silent in between (seeks to 1.5 s before each seam, so the run takes ~1 min, not 30).</summary>
        IEnumerator MusicRun()
        {
            var songs = new List<(string what, string song)> { ("the menus", GcTrack.MenuSong()) };
            for (int i = 0; i < GcTrack.Ids.Length; i++) songs.Add((GcTrack.Ids[i], GcTrack.Song(i)));
            int ok = 0;
            foreach (var (what, song) in songs)
            {
                MusicSystem.Play(song, 0.3f); MusicSystem.ResetCounters();
                yield return Wait(1.2f);
                bool looped = MusicSystem.IsLooped, introOn = MusicSystem.IntroTime >= 0f, now = MusicSystem.Current == song;
                bool seek1 = MusicSystem.SeekIntroEnd(1.5f);
                yield return Wait(3f);
                bool handed = MusicSystem.IntroHandovers >= 1 && MusicSystem.BodyTime > 0.5f;
                bool seek2 = MusicSystem.SeekBodyEnd(1.5f);
                yield return Wait(3f);
                bool wrapped = MusicSystem.LoopWraps >= 1 && MusicSystem.BodyTime > 0.5f && MusicSystem.BodyTime < 5f;
                bool pass = now && looped && introOn && seek1 && handed && seek2 && wrapped && MusicSystem.GapFrames == 0 && MusicSystem.LateStarts == 0 && MusicSystem.OverlapSeconds < 0.12f && MusicSystem.MaxSongsOutsideFades <= 1;
                if (pass) ok++;
                Log($"GC MUSIC TEST (QF36) {what}: '{song}' playing {now}, intro + loop {looped}, intro -> loop hand-over {handed}, loop wrap {wrapped}, frames with no song {MusicSystem.GapFrames}, late body starts {MusicSystem.LateStarts}, intro + loop together {MusicSystem.OverlapSeconds * 1000f:0} ms (a seek into a compressed stream lands up to ~0.1 s off), songs at once {MusicSystem.MaxSongsOutsideFades} - {(pass ? "PASS" : "FAIL")}");
            }
            // the hand-over as it really happens (no seek): Europa's song has a 3.1 s intro
            MusicSystem.Play(GcTrack.Song(GcTrack.IndexOf("europa")), 0.3f); MusicSystem.ResetCounters();
            yield return Wait(5f);
            bool nat = MusicSystem.IntroHandovers >= 1 && MusicSystem.BodyTime > 1f && MusicSystem.GapFrames == 0 && MusicSystem.LateStarts == 0 && MusicSystem.OverlapSeconds < 0.02f;
            Log($"GC MUSIC TEST (QF36) natural hand-over (Europa, no seek): hand-overs {MusicSystem.IntroHandovers}, the body at {MusicSystem.BodyTime:0.00} s after 5 s, frames with no song {MusicSystem.GapFrames}, late body starts {MusicSystem.LateStarts}, intro + loop heard together {MusicSystem.OverlapSeconds * 1000f:0} ms - {(nat ? "PASS" : "FAIL")}");
            Log($"GC MUSIC TEST (QF36): {ok} / {songs.Count} songs pass (seeked to each seam), the natural hand-over {(nat ? "passes" : "FAILS")}");
            MusicSystem.Stop(0.5f); yield return Wait(0.6f);
        }

        // ------------------------------------------------------------------------------------------ captures
        IEnumerator Shot(string name, Transform subject, string what, params Camera[] cams)
        {
            cams = cams.Where(c => c != null && c.isActiveAndEnabled).ToArray(); if (cams.Length == 0) yield break;
            yield return new WaitForEndOfFrame();
            var rt = ImageGate.NewRT();
            var prev = cams.Select(c => c.targetTexture).ToArray();
            foreach (var c in cams) c.targetTexture = rt;
            if (subject != null) ImageGate.Expect(subject, what, 1f);
            yield return new WaitForEndOfFrame();
            _n++; var file = $"{_n:00}_{name}.png";
            CheckGlyphs(name);
            Log(ImageGate.Save(rt, cams[0], DemoBoot.CaptureDir, file));
            for (int i = 0; i < cams.Length; i++) cams[i].targetTexture = prev[i];
            rt.Release(); Destroy(rt);
        }
        Camera Observer()
        {
            if (_obs != null) return _obs;
            var go = Instantiate(Game.CamTemplate.gameObject, transform); go.name = "ObserverCam"; go.SetActive(true); _obs = go.GetComponent<Camera>(); _obs.rect = new Rect(0, 0, 1, 1);
            if (go.GetComponent<AudioListener>() == null) go.AddComponent<AudioListener>();
            go.AddComponent<GcCam>(); return _obs;
        }
        IEnumerator SideShot(string name, GcRacer r, Vector3 offsetLocal, float fov = 55f)
        {
            var cam = Observer(); var gc = cam.GetComponent<GcCam>(); gc.enabled = false;
            var p = r.transform.position + r.transform.rotation * offsetLocal;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(r.transform.position - p, r.transform.up)); cam.fieldOfView = fov;
            yield return Shot(name, Subj(r), r.Label + " racing", cam);
            gc.enabled = true;
        }

        // ------------------------------------------------------------------------------------------ the AI proof
        IEnumerator ProofRun()
        {
            int ok = 0, total = 0, falls = 0, through = 0, tracks = 0, dups = 0; float worstMin = 999f; var perRacer = new Dictionary<string, int>();
            foreach (var id in GcTrack.Ids)
            {
                if (GcBoot.Only != null && !GcBoot.Only.Contains(id)) continue;
                tracks++; int k = GcTrack.IndexOf(id);
                GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = new int[0]; GcGame.NextPads = new int[0];
                _minAssist.Clear(); _loops.Clear(); _corks.Clear(); _jumps.Clear(); _cuts.Clear();
                var run = StartCoroutine(Game.RaceRun());
                while (Game.Racers.Count == 0 || (Game.Countdown < 1 && !Game.Running)) yield return null;
                // Round 22: every racer close up once, on the grid during the lights (still): from the open side of its column, then
                // from ahead and above - the rider on the vehicle
                if (!_rosterShots && !Game.Running)
                {
                    _rosterShots = true; var oc = Observer(); var ogc = oc.GetComponent<GcCam>(); ogc.enabled = false;
                    foreach (var rr in Game.Racers.ToList())
                    {
                        float sz = rr.Stats == GcStats.Viper || rr.Stats == GcStats.Machinist ? 1.35f : rr.Stats == GcStats.Ratwing || rr.Stats == GcStats.Elarim ? 1.25f : rr.Stats == GcStats.Wormmaster || rr.Stats == GcStats.Cetacean ? 1.3f : rr.Stats == GcStats.BridgeCrew ? 1.2f : rr.Stats == GcStats.Scree ? 1.1f : rr.Stats == GcStats.Panther ? 0.6f : rr.Stats == GcStats.Tunneler ? 1.3f : 1f, side = rr.X < 0f ? -1f : 1f;
                        // QF64: the side camera stays over the road - a big racer's offset (x its size) from the outer column put it inside
                        // the Lunar Loop's start-tunnel wall: then it films from the inner side instead
                        Game.Track.Frame(rr.S, out _, out _, out var hw); if (Mathf.Abs(rr.X + side * 4.6f * sz) > hw - 0.8f) side = -side;
                        yield return SideShot($"gc_racer_{rr.Stats.VoiceKey}_side", rr, new Vector3(side * 4.6f * sz, 1.4f * sz, 0.8f * sz), 45f);
                        yield return SideShot($"gc_racer_{rr.Stats.VoiceKey}_front", rr, new Vector3(side * 2.2f * sz, 2.0f * sz, 3.4f * sz), 50f);
                    }
                    ogc.enabled = true;
                }
                while (!Game.Running) yield return null;
                var cam = Observer(); var gc = cam.GetComponent<GcCam>(); gc.Target = Game.Racers[0]; gc.Snap();
                foreach (var r in Game.Racers) { var rr = r; r.Event += (x, e) => Count(x, e); }
                yield return Shot($"gc_{id}_grid_go", Subj(Game.Racers[0]), "the grid at the lights", cam);
                if (Game.Racers.Select(r => r.Label).Distinct().Count() != Game.Racers.Count) dups++;
                bool loopShot = false, corkShot = false, jumpShot = false, cutShot = false, landShot = false, packShot = false, sideLoop = false, setShot = string.IsNullOrEmpty(GcTrack.SetPieces[k]), setSide = setShot, pressShot = Game.PressList.Count == 0;
                float t0 = Time.time;
                while (!Game.Over)
                {
                    foreach (var r in Game.Racers)
                    {
                        var f = r.On.Flags(r.S);
                        if ((f & GcTrack.F.Assist) != 0 && !r.Air && r.RespawnT <= 0f) { _minAssist.TryGetValue(r, out var m); _minAssist[r] = m == 0f ? r.V : Mathf.Min(m, r.V); }
                    }
                    // captures from the observer following a racer through the features
                    var focus = Game.Racers.OrderBy(r => r.Slot).FirstOrDefault(r => !r.Finished) ?? Game.Racers[0];
                    if (gc.Target != focus) { gc.Target = focus; gc.Snap(); }
                    var ff = focus.On.Flags(focus.S); float into = 0f;
                    if (!loopShot && (ff & GcTrack.F.Loop) != 0 && Upside(focus)) { loopShot = true; yield return Shot($"gc_{id}_loop_upside_down", Subj(focus), "racing upside down in the loop", cam); }
                    if (!sideLoop && loopShot && (ff & GcTrack.F.Loop) != 0 && !Upside(focus)) { sideLoop = true; yield return SideShot($"gc_{id}_loop_side", focus, new Vector3(-9f, 2.5f, 1f), 60f); }
                    if (!corkShot && (ff & GcTrack.F.Cork) != 0 && Upside(focus) && PackClear(cam, focus)) { corkShot = true; yield return Shot($"gc_{id}_corkscrew", Subj(focus), "rolling through the corkscrew", cam); }
                    if (!jumpShot && focus.Air && focus.AirTime > 0.5f) { jumpShot = true; yield return Shot($"gc_{id}_the_jump", Subj(focus), "in the air over the gap", cam); yield return SideShot($"gc_{id}_the_jump_side", focus, new Vector3(-9f, -1f, 2f), 60f); }
                    if (jumpShot && !landShot && !focus.Air && focus.Landings > 0) { landShot = true; yield return Shot($"gc_{id}_landing", Subj(focus), "landed after the jump", cam); }
                    if (!packShot && Time.time - t0 > 6f) { packShot = true; yield return Shot($"gc_{id}_the_pack", Subj(focus), "the pack", cam); }
                    // Round 21: each track's set-piece (from the racer's view, then from the side), the presses mid-stroke
                    if (!setShot && (ff & GcTrack.F.SetPiece) != 0 && focus.On == focus.Main && FlagRun(focus.Main, focus.S, GcTrack.F.SetPiece) > 25f) { setShot = true; yield return Shot($"gc_{id}_setpiece", Subj(focus), GcTrack.SetPieces[k], cam); }
                    if (setShot && !setSide && (ff & GcTrack.F.SetPiece) != 0 && FlagRun(focus.Main, focus.S, GcTrack.F.SetPiece) > 60f) { setSide = true; yield return SideShot($"gc_{id}_setpiece_side", focus, new Vector3(12f * AwaySide(focus, GcTrack.F.SetPiece), 4f, 6f), 62f); }
                    if (!pressShot && Game.PressList.Any(p => GcGame.PressState(p, Game.PressClock) > 0.3f && GcGame.PressState(p, Game.PressClock) < 0.99f && focus.On.Ahead(focus.S, p.S) is float d && d > 12f && d < 45f)) { pressShot = true; yield return Shot($"gc_{id}_press_coming_down", Subj(focus), "a press coming down ahead", cam); }
                    var cutter = Game.Racers.FirstOrDefault(r => r.OnShortcut && r.S > 20f && r.S < r.On.Length - 30f);
                    if (!cutShot && cutter != null) { cutShot = true; gc.Target = cutter; gc.Snap(); yield return null; yield return null; yield return Shot($"gc_{id}_shortcut", Subj(cutter), "through the shortcut", cam); }
                    if (Time.time - t0 > 3f) foreach (var rd in FindObjectsByType<GcSevenRider>(FindObjectsSortMode.None)) { float pg = Mathf.Max(rd.PalmGaps.x, rd.PalmGaps.y); bool off = rd.HipsGap > 0.05f * rd.K || pg > 0.05f * rd.K; _rideN++; _hipsWorst = Mathf.Max(_hipsWorst, rd.HipsGap); _palmWorst = Mathf.Max(_palmWorst, pg); if (off) _rideOff++; _ride.TryGetValue(rd.Who, out var e); _ride[rd.Who] = (e.n + 1, e.off + (off ? 1 : 0), Mathf.Max(e.hips, rd.HipsGap), Mathf.Max(e.palm, pg), rd.K); }
                    // QF37: Ratwing in the cockpit - hips on the seat, claw tips on the controls (the same 5 cm x his size)
                    if (Time.time - t0 > 3f) foreach (var rw in FindObjectsByType<GcRatRider>(FindObjectsSortMode.None)) { float rk = rw.transform.lossyScale.x / 0.72f, pg = Mathf.Max(rw.ClawGaps.x, rw.ClawGaps.y); bool off = rw.HipsGap > 0.05f * rk || pg > 0.05f * rk; _rideN++; _hipsWorst = Mathf.Max(_hipsWorst, rw.HipsGap); _palmWorst = Mathf.Max(_palmWorst, pg); if (off) _rideOff++; _ride.TryGetValue("Ratwing (cockpit, claws)", out var e); _ride["Ratwing (cockpit, claws)"] = (e.n + 1, e.off + (off ? 1 : 0), Mathf.Max(e.hips, rw.HipsGap), Mathf.Max(e.palm, pg), rk); }
                    if (Time.time - t0 > 1200f) break;
                    yield return null;
                }
                while (Game.Results == null) yield return null;
                for (float w = 0f; w < 14f && !Game.AllStopped; w += Time.deltaTime) yield return null;   // QF46 (12): every racer stops after its last lap
                foreach (var r in Game.Racers)
                {
                    total++; bool done = r.Finished && r.Lap > Game.Laps; if (done) ok++;
                    falls += r.Falls; through += r.FallThroughs; _minAssist.TryGetValue(r, out var mn); if (mn > 0f) worstMin = Mathf.Min(worstMin, mn);
                    if (done) { perRacer.TryGetValue(r.Label, out var c0); perRacer[r.Label] = c0 + 1; }
                    Log($"GC PROOF (R20) {id}: {r.Label} (slot {r.Slot}, {r.Stats.Vehicle}) {(done ? "3 laps in " + GcGame.Fmt(r.FinishTime) : "DID NOT FINISH (lap " + r.Lap + ")")}, place {r.Place}; laps {string.Join(" / ", r.LapTimes.Select(GcGame.Fmt))}; falls {r.Falls}, fall-throughs {r.FallThroughs}, wall hits {r.WallHits}, bumps {r.Bumps}, loops {Get(_loops, r)}, corkscrews {Get(_corks, r)}, jumps {Get(_jumps, r)} (landed {r.Landings}), shortcuts {Get(_cuts, r)}, presses hit {r.PressHits}{(r.AI != null ? $" (dodged {r.AI.PressDodges} frames)" : "")}, jump speed capped {r.JumpCaps}, pickups {r.PadsTaken} (boosts {r.Boosts}, pushed {r.PushesHit}, shielded {r.Shielded}), slowest on a loop / the corkscrew {mn:0.0} m/s");
                }
                if (Game.PressList.Count > 0) Log($"GC PRESSES (R21) {id}: {Game.PressList.Count} presses came down {string.Join(" / ", Game.PressList.Select(p => p.Hits.ToString()))} times on a racer (pushed back + slowed, never wrecked)");
                var ord = Game.Racers.OrderBy(r => r.Place).ToList();
                Log($"GC AI ORDER (R21) {id}: {string.Join(" | ", ord.Select(r => $"{r.Place}. {r.Label} (skill {r.AI?.Skill:0.00}, pace {r.AI?.Pace:0.000}) {GcGame.Fmt(r.FinishTime)}"))}; spread {ord.Last().FinishTime - ord.First().FinishTime:0.0} s");
                Game.Results = null; Game.Quit(); yield return null;
            }
            Log($"GC RIDE POSE (R22): every rider astride, {_rideN} samples - hips off the saddle point / a palm off its grip by more than 5 cm (x the rider's size) in {_rideOff} (worst hips {_hipsWorst * 100f:0.0} cm, palm {_palmWorst * 100f:0.0} cm)");
            foreach (var kv in _ride) Log($"GC RIDE POSE (R22) {kv.Key}: {kv.Value.n} samples, off {kv.Value.off}, worst hips {kv.Value.hips * 100f:0.0} cm, worst palm {kv.Value.palm * 100f:0.0} cm (size {kv.Value.k:0.00} x 7's; the limit {5f * kv.Value.k:0.0} cm)");
            Log($"GC PROOF (R21): {ok} / {total} AI runs completed 3 laps ({tracks} tracks x {GcStats.All.Length} racers, one of each per race - races with a duplicate racer {dups}, must be 0; per racer {string.Join(", ", perRacer.Select(kv => kv.Key + " " + kv.Value + " / " + tracks))}); falls-through {through} (must be 0); falls off {falls}; slowest racer on a loop / the corkscrew {worstMin:0.0} m/s (the assist holds {GcRacer.MinAssistSpeed:0} m/s)");
        }
        static Transform Subj(GcRacer r) => r.Visual != null ? r.Visual : r.transform;
        /// <summary>Round 21: +1 / -1 = the side of the racer (its right / left) away from the middle of the samples with that flag (a
        /// side camera on the spiral's inside stood in the giant vine trunk).</summary>
        static float AwaySide(GcRacer r, GcTrack.F f)
        {
            var t = r.Main; var c = Vector3.zero; int n = 0; for (int i = 0; i < t.Count; i += 3) if ((t.Flag[i] & f) != 0) { c += t.P[i]; n++; }
            if (n == 0) return 1f; c /= n; return Vector3.Dot(r.transform.right, r.transform.position - c) >= 0f ? 1f : -1f;
        }
        /// <summary>How far into a run of samples with that flag s is (0 = not in one).</summary>
        static float FlagRun(GcTrack t, float s, GcTrack.F f) { int i = t.Idx(s), n = 0; while (n < t.Count && (t.Flag[(i - n + t.Count) % t.Count] & f) != 0) n++; return n * GcTrack.Step; }
        static bool Upside(GcRacer r) => Vector3.Dot(r.transform.up, Vector3.up) < -0.3f;
        /// <summary>QF70: the observer's frame is not filled by another racer's body: none within 6 m of the camera or across the line to the
        /// one filmed (rc29's gate caught the corkscrew shot with a pack-mate's hull against the lens; the races aren't step-identical).</summary>
        bool PackClear(Camera cam, GcRacer focus)
        {
            if (cam == null) return true; var c = cam.transform.position; var to = focus.transform.position - c; float len = to.magnitude;
            foreach (var r in Game.Racers)
            {
                if (r == focus) continue; var p = r.transform.position;
                if ((p - c).sqrMagnitude < 36f) return false;
                float t = Vector3.Dot(p - c, to) / Mathf.Max(0.01f, len * len);
                if (t > 0f && t < 1f && Vector3.Distance(p, c + to * t) < 3f) return false;
            }
            return true;
        }
        void Count(GcRacer r, string e)
        {
            if (e == "jump") Inc(_jumps, r); if (e == "shortcut") Inc(_cuts, r);
            var f = r.On.Flags(r.S);
        }
        void LateUpdate()
        {
            // loops / corkscrews passed: counted on the way out (a racer that left an Assist section upright)
            foreach (var r in Game.Racers)
            {
                if (r == null || r.On == null) continue;
                var f = r.On.Flags(r.S); _inLoop.TryGetValue(r, out var was);
                var now = (f & GcTrack.F.Loop) != 0 ? 1 : (f & GcTrack.F.Cork) != 0 ? 2 : 0;
                if (was != 0 && now == 0) { if (was == 1) Inc(_loops, r); else Inc(_corks, r); }
                _inLoop[r] = now;
            }
            Tick();
        }
        readonly Dictionary<GcRacer, int> _inLoop = new Dictionary<GcRacer, int>();
        static void Inc(Dictionary<GcRacer, int> d, GcRacer r) { d.TryGetValue(r, out var n); d[r] = n + 1; }
        static int Get(Dictionary<GcRacer, int> d, GcRacer r) { d.TryGetValue(r, out var n); return n; }

        // ------------------------------------------------------------------------------------------ virtual pads
        uint _held0, _held1; readonly GcControls[] _want = new GcControls[2]; readonly bool[] _pressA = new bool[2], _pressX = new bool[2], _pressView = new bool[2], _pressY = new bool[2], _holdR3 = new bool[2]; readonly int[] _dpad = new int[2];
        void MakePads()
        {
            for (int i = 0; i < 2; i++) if (_pads[i] == null) _pads[i] = InputSystem.AddDevice<Gamepad>("GcTestPad" + (i + 1));
        }
        void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                var p = _pads[i]; if (p == null || !p.added) continue;
                var w = _want[i]; uint bits = 0;
                // (the throttle / brake on the triggers only: A / B held as throttle pressed the menus behind the race)
                if (w.AirL) bits |= 1u << (int)GamepadButton.LeftShoulder; if (w.AirR) bits |= 1u << (int)GamepadButton.RightShoulder;
                if (_pressA[i]) { bits |= 1u << (int)GamepadButton.South; _pressA[i] = false; }
                if (_pressX[i] || w.Use) { bits |= 1u << (int)GamepadButton.West; _pressX[i] = false; }
                if (_pressView[i]) { bits |= 1u << (int)GamepadButton.Select; _pressView[i] = false; }   // QF53 (8): the reset button
                if (_pressY[i]) { bits |= 1u << (int)GamepadButton.North; _pressY[i] = false; } if (_holdR3[i]) bits |= 1u << (int)GamepadButton.RightStick;   // QF53 (9)
                if (_dpad[i] != 0) { bits |= 1u << (int)(_dpad[i] < 0 ? GamepadButton.DpadLeft : GamepadButton.DpadRight); _dpad[i] = 0; }
                InputSystem.QueueStateEvent(p, new GamepadState { leftStick = new Vector2(w.Steer, 0f), rightTrigger = w.Throttle, leftTrigger = w.Brake, buttons = bits });
            }
        }
        IEnumerator Press(int pad, bool a = true, int dpad = 0) { if (a) _pressA[pad] = true; _dpad[pad] = dpad; yield return null; yield return null; _want[pad] = default; yield return null; yield return null; }

        // ------------------------------------------------------------------------------------------ the split-screen race
        IEnumerator SplitRun()
        {
            MakePads(); GcGame.SideBySide = GcBoot.Side; GcGame.LapsOverride = 2;   // Round 21: 2 laps (the testing-time rule; the proof runs 3)
            var m = Game.Menu; m.Open(); yield return Wait(1f);
            // the real pages: player 1 presses A on "Single race"; player 2 presses A to join; each picks a racer; the track
            m.Pads[0] = _pads[0];
            yield return Press(0); yield return Wait(0.5f);
            Log($"GC SPLIT (R20): page {m.PageName}");
            yield return Press(1); yield return Wait(0.5f);
            Log($"GC SPLIT (R20): after player 2 pressed A - players {m.Players} (page {m.PageName})");
            if (m.Players < 2) m.Join(_pads[1]);
            yield return MenuShot("gc_menu_join_two_players");
            yield return Press(0); yield return Wait(0.5f);   // "Race"
            // racer select (Round 21: one of each): player 2 moves left onto 7 too; player 1 locks 7 in -> player 2 is moved off it, 7 is
            // shown taken for player 2 and a press of A on it does nothing; player 2 then moves right (skipping 7) and locks in
            yield return Press(1, false, -1); yield return Wait(0.3f);
            int p2Before = m.Pick[1];
            yield return Press(0); yield return Wait(0.4f);
            bool shownTaken = m.IsTakenFor(1, 0); int p2After = m.Pick[1];
            yield return MenuShot("gc_menu_racer_taken");
            yield return Press(1, false, -1); yield return Wait(0.3f); int p2Left = m.Pick[1];
            Log($"GC RACER SELECT (R21): player 2 on {GcStats.Of(p2Before).Racer}; player 1 locked 7 -> player 2 moved to {GcStats.Of(p2After).Racer}; 7 shown taken for player 2 {shownTaken}; player 2 pressed left -> {GcStats.Of(p2Left).Racer} (7 skipped {p2Left != 0})");
            yield return MenuShot("gc_menu_racer_select_two_players");
            yield return Press(1); yield return Wait(0.6f);
            Log($"GC SPLIT (R20): racers chosen P1 {GcStats.Of(m.Pick[0]).Racer}, P2 {GcStats.Of(m.Pick[1]).Racer} (page {m.PageName})");
            if (m.PageName != "Track") { m.Choose(0, 0); m.Choose(1, 1); m.Show(GcMenu.Page.Track); }
            m.Select(GcTrack.IndexOf(GcBoot.SplitTrack)); yield return Wait(1.2f);   // Round 21: the split race on a Stage 2 track (the biggest set); QF53: -gcsplittrack
            yield return MenuShot("gc_menu_track_select");
            // the bot drives both human slots through the pads
            _bots[0] = GcAI.Human(77); _bots[1] = GcAI.Human(78);   // Round 21: the human-like driver
            var drive = StartCoroutine(DriveHumans());
            yield return Press(0); yield return Wait(1f);
            while (!Game.Running) yield return null;
            var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
            Log($"GC SPLIT (R20): {cams.Length} player views, {(GcGame.SideBySide ? "side by side" : "top / bottom")} - viewports {string.Join(", ", cams.Select(c => c.rect.ToString()))}; the humans {string.Join(", ", Game.Humans.Select(h => h.Label + " pad " + h.PadIndex))}");
            if (GcBoot.SplitTrack == "lunar") { for (float gt = 0f; gt < 1.5f; gt += Time.deltaTime) yield return null; } else yield return Wait(4f);   // QF53 (1): the Lunar start right after GO
            yield return Shot("gc_split_race_start", Subj(Game.Humans[0]), "player 1 in the split screen", cams);
            // QF53 (1): the start from the racers' own cameras at speed, both halves (every 1.5 s through the first ~25 s)
            if (GcBoot.SplitTrack == "lunar") for (int k = 0; k < 14; k++) { for (float gt = 0f; gt < 0.7f; gt += Time.deltaTime) yield return null; var h0 = Game.Humans[0]; yield return Shot($"gc_split_lunar_start_{k:00}_s{h0.S:0}", Subj(h0), "player 1 at speed after the start", cams); }
            float t0 = Time.time; bool loop = false, jump = false, item = false, mid = false;
            while (!Game.Over && Time.time - t0 < 400f)
            {
                var h0 = Game.Humans[0]; var h1 = Game.Humans[1];
                // (the gate measures the subject in the first view - player 1's - so these wait for player 1's own moment)
                if (!loop && (h0.On.Flags(h0.S) & GcTrack.F.Loop) != 0 && Upside(h0)) { loop = true; yield return Shot("gc_split_loop", Subj(h0), "player 1 in the loop", cams); }
                if (!jump && h0.Air && h0.AirTime > 0.4f) { jump = true; yield return Shot("gc_split_jump", Subj(h0), "player 1 over the jump", cams); }
                if (!item && (h0.Item != GcPickup.None || h1.Item != GcPickup.None)) { item = true; yield return Shot("gc_split_pickup_held", Subj(h0), "player 1", cams); }
                if (!mid && Time.time - t0 > 70f) { mid = true; yield return Shot("gc_split_mid_race", Subj(h0), "player 1", cams); }
                yield return null;
            }
            while (Game.Results == null) yield return null;
            var ms = Game.FrameMs.OrderBy(x => x).ToList();
            if (ms.Count > 0) Log($"GC SPLIT FRAME TIME (R20): {ms.Count} race frames on {Game.Track.Name}, mean {ms.Average():0.0} ms ({1000f / ms.Average():0} fps), p95 {ms[(int)(ms.Count * 0.95f)]:0.0} ms, frames over 16.7 ms {ms.Count(x => x > 16.7f) * 100f / ms.Count:0.0} % (2 player views + {Game.Racers.Count - Game.Humans.Count} AI, the check run's window minimized at 1280x720)");
            foreach (var h in Game.Humans) Log($"GC SPLIT (R20): player {Game.Humans.IndexOf(h) + 1} ({h.Label}) place {h.Place}, {GcGame.Fmt(h.FinishTime)}, falls {h.Falls}, fall-throughs {h.FallThroughs}, pickups taken {h.PadsTaken}, shortcuts {h.Shortcuts}, boost pads {h.PadBoosts}, gate boosts {h.GateBoosts}, resets {h.Resets}, laps {string.Join(" / ", h.LapTimes.Select(GcGame.Fmt))}");
            Log(GcGame.PickStatsLine());
            yield return Wait(1.5f);
            yield return MenuShot("gc_menu_results");
            StopCoroutine(drive); _want[0] = _want[1] = default;
            m.Close(); Game.Quit(); GcGame.LapsOverride = 0; yield return null;
        }
        IEnumerator DriveHumans()
        {
            while (true)
            {
                if (Game.Running)
                    for (int i = 0; i < Game.Humans.Count && i < 2; i++) { var h = Game.Humans[i]; _want[i] = _bots[i].Drive(h, Game.Racers, Time.deltaTime); }
                yield return null;
            }
        }
        IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
        IEnumerator MenuShot(string name)
        {
            var cam = Game.Menu.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "MenuCam");
            if (cam == null) yield break;
            yield return Shot(name, null, null, cam);
        }

        // ------------------------------------------------------------------------------------------ menus
        IEnumerator MenuRun()
        {
            var m = Game.Menu; m.Open(); yield return Wait(1.5f);
            yield return MenuShot("gc_menu_title");
            GcGame.NextMode = GcGame.Mode.Race; m.Show(GcMenu.Page.Join); yield return Wait(0.5f); yield return MenuShot("gc_menu_join");
            m.Show(GcMenu.Page.Racer); yield return Wait(0.5f); yield return MenuShot("gc_menu_racer_7");
            m.Choose(0, 1); m.Show(GcMenu.Page.Racer); m.Pick[0] = 1; yield return Wait(0.3f); yield return MenuShot("gc_menu_racer_duchess");
            m.Pick[0] = 2; m.Show(GcMenu.Page.Racer); yield return Wait(0.3f); yield return MenuShot("gc_menu_racer_tunneler");
            for (int k = 3; k < GcStats.All.Length; k++) { m.Pick[0] = k; m.Show(GcMenu.Page.Racer); yield return Wait(0.3f); yield return MenuShot("gc_menu_racer_" + GcStats.Of(k).VoiceKey); }   // Round 22: the new racers
            m.Show(GcMenu.Page.Track); yield return Wait(1f); yield return MenuShot("gc_menu_track_cattalus");
            m.Select(GcTrack.IndexOf("europa")); yield return Wait(1.5f); yield return MenuShot("gc_menu_track_europa");
            m.Select(GcTrack.IndexOf("biaveh")); yield return Wait(1.5f); yield return MenuShot("gc_menu_track_mothership");
            m.Show(GcMenu.Page.Records); yield return Wait(0.5f); yield return MenuShot("gc_menu_best_times");
            m.Show(GcMenu.Page.Title);
        }

        // ------------------------------------------------------------------------------------------ the time trial + its ghost
        IEnumerator TrialRun()
        {
            MakePads(); GcPads.Device[0] = _pads[0]; _bots[0] = GcAI.Human(91); GcGame.LapsOverride = 2;
            var drive = StartCoroutine(DriveHumans());
            for (int k = 0; k < 2; k++)
            {
                GcGame.NextMode = GcGame.Mode.TimeTrial; GcGame.NextTrack = "cattalus"; GcGame.NextRacers = new[] { 0 }; GcGame.NextPads = new[] { 0 };
                Game.Results = null;
                var run = StartCoroutine(Game.RaceRun());
                while (!Game.Running) yield return null;
                var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
                yield return Wait(k == 0 ? 8f : 9f);
                yield return Shot(k == 0 ? "gc_trial_first_run" : "gc_trial_with_ghost", Subj(Game.Humans[0]), "7 in the time trial", cams);
                while (Game.Results == null) yield return null;
                Log($"GC TRIAL (R20): run {k + 1}: {GcGame.Fmt(Game.Humans[0].FinishTime)}, laps {string.Join(" / ", Game.Humans[0].LapTimes.Select(GcGame.Fmt))}; best saved {GcGame.Fmt(GcSave.Best("cattalus", true))}; ghost file {(File.Exists(GcSave.GhostPath("cattalus")) ? "saved" : "MISSING")}");
                Game.Quit(); yield return null;
            }
            StopCoroutine(drive); _want[0] = default; GcGame.LapsOverride = 0;
        }

        // ------------------------------------------------------------------------------------------ Round 21: each racer as the player
        /// <summary>Each racer once as the player (the human-like bot through a virtual pad, the real pad path) in a one-of-each race
        /// against the two AI, one lap each on three of the new tracks: where the human-like driver finishes = the AI tuning's check.</summary>
        IEnumerator PlayersRun()
        {
            MakePads(); GcPads.Device[0] = _pads[0]; GcPads.Device[1] = null;
            var drive = StartCoroutine(DriveHumans());
            var tracks = new[] { "mars", "asteroid", "biaveh" }; int placeSum = 0, n = 0;
            GcGame.LapsOverride = 2;
            // P3 (3): -gcplayersall = every racer on every track (7 x 7), else each racer once on one of three tracks
            int perRacer = GcBoot.PlayersAll ? GcTrack.Ids.Length : 1; int falls = 0, worst = 0;
            for (int run = 0; run < GcStats.All.Length * perRacer; run++)
            {
                int k = run / perRacer;
                _bots[0] = GcAI.Human(300 + run);
                GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = GcBoot.PlayersAll ? GcTrack.Ids[run % perRacer] : tracks[k % tracks.Length]; GcGame.NextRacers = new[] { k }; GcGame.NextPads = new[] { 0 };
                Game.Results = null;
                StartCoroutine(Game.RaceRun());
                while (!Game.Running) yield return null;
                var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
                yield return Wait(10f);
                yield return Shot($"gc_player_{GcStats.Of(k).VoiceKey}_{GcGame.NextTrack}", Subj(Game.Humans[0]), GcStats.Of(k).Racer + " as the player", cams);
                while (Game.Results == null) yield return null;
                var h = Game.Humans[0]; placeSum += h.Place; n++; falls += h.Falls; worst = Mathf.Max(worst, h.Place);
                Log($"GC PLAYER (R21): {h.Label} as the player (human-like driver, pad 1) on {Game.Track.Name}, {Game.Laps} laps: place {h.Place} / {Game.Racers.Count}, {GcGame.Fmt(h.FinishTime)}, falls {h.Falls}, wall hits {h.WallHits}, presses hit {h.PressHits}; the AI: {string.Join(", ", Game.Racers.Where(r => !r.Human).Select(r => $"{r.Label} {r.Place}. {GcGame.Fmt(r.FinishTime)}"))}");
                { float w0 = Time.unscaledTime; while (GcVoice.Draining && Time.unscaledTime - w0 < 14f) yield return null; }   // QF60 (2): the announcer's finish calls
                Game.Quit(); yield return null;
            }
            GcGame.LapsOverride = 0;
            if (GcBoot.PlayersAll) Log($"GC EVERY RACER, EVERY TRACK (P3 3): {n} races as player 1, falls {falls}, worst place {worst}");
            Log($"GC AI TUNING (R22): the human-like driver's average place {placeSum / (float)Mathf.Max(1, n):0.0} of {GcStats.FieldSize} over {n} races (target: racing the AI - the middle of the field, {GcStats.FieldSize * 0.3f:0.0} to {GcStats.FieldSize * 0.65f:0.0})");
            StopCoroutine(drive); _want[0] = default;
        }

        // ------------------------------------------------------------------------------------------ no keyboard glyphs on screen
        int _glyphChecks, _glyphBad; readonly List<string> _glyphWhat = new List<string>();
        static readonly string[] KeyWords = { "Esc", "Enter", "Space", "Shift", "Ctrl", "Tab", "Backspace", "WASD", "Arrow", "Keyboard", "Mouse", "LMB", "RMB" };
        void CheckGlyphs(string shot)
        {
            foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue; _glyphChecks++;
                foreach (var k in KeyWords) if (System.Text.RegularExpressions.Regex.IsMatch(t.text, $@"\b{k}\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) { _glyphBad++; if (_glyphWhat.Count < 6) _glyphWhat.Add($"{shot}: '{t.text}'"); }
                // single keyboard letters shown as a button (A / B / X / Y are the pad's own buttons, never flagged)
                if (System.Text.RegularExpressions.Regex.IsMatch(t.text, @"\b[CDEFGHQRSTW]\s*(/|=)\s", System.Text.RegularExpressions.RegexOptions.None)) { _glyphBad++; if (_glyphWhat.Count < 6) _glyphWhat.Add($"{shot}: '{t.text}'"); }
            }
        }
        string GlyphSummary() => $"GC PROMPTS (R20): {_glyphChecks} on-screen texts checked at the captures, keyboard keys shown {_glyphBad} (must be 0){(_glyphWhat.Count > 0 ? " - " + string.Join(" | ", _glyphWhat) : "")}";
        void OnDestroy() { foreach (var p in _pads) if (p != null && p.added) InputSystem.RemoveDevice(p); }
    }
}
