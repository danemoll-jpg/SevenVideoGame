using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// Round 14 — Chapter "Europa — Beneath the Ice" (Docs/CHAPTER_EUROPA.md, sections 2-16; section 1 and 16-17 aboard are
    /// in Chapter1AboardEuropa). A first playable pass on the Venus systems: the hover bike now swims (HoverBike.Swim), the
    /// dialogue is data (EuropaDialogue, voices in Resources/EuropaVoice), the Cetaceans swim procedurally (Cetacean),
    /// checkpoints save for Continue / Scene Select (EuropaState). Every wait on the player has a hint (45 s) and a skip
    /// (2 min), as on Venus; story triggers fire at or past their place; the way to go is shown by a soft white guide light
    /// (and on the settlement leg by the Cetacean guide). Strictly monochrome; nobody is killed or hurt (the guards stand
    /// aside, the workers walk out, Tunneler escapes; the escape ride's crash = a white flash and a retry from its start).
    /// </summary>
    public partial class EuropaDirector : MonoBehaviour
    {
        public ChapterSeven Seven;
        public ChapterCamera Cam;
        public ChapterInput Input;
        public DialoguePlayer Dlg;
        public ChapterUI UI;
        public ControlsLegend Legend;
        public HoverBike Bike;
        public SaucerBeam SaucerBeam;
        public Transform Saucer;
        /// <summary>QF13 (5): the bike always uses the bike hold (out on arrival, in going home); the beam is only for 7.</summary>
        public SaucerHold Hold;
        public Atmosphere Atmo;
        public BubbleHelmet Helmet;
        public Cetacean Keeper, Guide, HugeOne;
        public Cetacean[] Pod;                       // the settlement's Cetaceans (calm loops)
        public Transform[] Vehicles;                 // small vehicles moving between the platforms
        public Transform[] RaceRings, Rivals;
        public Transform RaceRegistration;
        public Transform Tunneler, TunnelerHead, TunnelerCraft;
        /// <summary>QF64 (5): the bore his drill rig leaves in the dock's ice wall (hidden until he drills).</summary>
        public Transform TunnelerBore; public GameObject TunnelerIceWall;   // QF65: the intact wall, hidden as the bore opens
        public Camera ScreenCam; public Renderer Screen;
        public GameObject[] Barriers;                // close in section 8
        public GameObject DoorHolding, DoorTransport, DoorMachine, WindowShutter;
        public Transform[] Scree;                    // the workers (placeholder figures where the model is missing)
        public Animator[] ScreeAnims;
        public Transform[] Transports;               // the evacuation transports (leave one by one)
        public Transform[] DeviceSlots; public Renderer[] DeviceGlows;
        public Renderer[] BasePanels;                // transport access, lift power, schematic
        public Renderer SchematicTerminal, CameraLens; public Transform CameraFixture;   // QF50 (13): the lone worker's terminal + Tunneler's camera on it
        public Transform[] EscapeSupports; public Transform EscapeCollapse;
        public ParticleSystem Ruptures, Bubbles;
        public Transform Rune, RecordIco;
        public Light[] BaseLights;
        public UnityEngine.Video.VideoClip Vision3;
        public Transform GuideLight;

        public static EuropaDirector I { get; private set; }
        bool Auto => DemoBoot.CaptureDir != null && !DemoBoot.PlayerSim;
        bool Shots => DemoBoot.CaptureDir != null && Cap != null && !PlaythroughRecorder.On;
        ChapterCapture Cap => ChapterCapture.I;
        Vector3 P7 => Seven.transform.position;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        string _objective; bool _cut;
        public string ObjectiveNow => _objective;
        /// <summary>The next place to go (the guide light) - what a player sees; the player-style run steers by it.</summary>
        public Vector3? NextMarker { get; private set; }
        public string WaitingFor { get; private set; }
        public bool SkipOffered { get; private set; }
        public bool ChapterDone { get; private set; }
        public int Hints { get; private set; }
        public int Skips { get; private set; }
        public int Crashes { get; private set; }
        public float HintAfter => DemoBoot.VenusHintFast ? 12f : Bike != null && Bike.Riding ? 25f : 45f;
        // QF13 (9): ~60 s without progress in a riding section (was 120 s everywhere)
        public float SkipAfter => DemoBoot.VenusHintFast ? 30f : Bike != null && Bike.Riding ? 60f : 120f;
        AudioSource _amb, _drill;

        // ------------------------------------------------------------------------------------------ setup
        void Start()
        {
            if (Transports != null) foreach (var tr in Transports) if (tr != null) NpcGlideProbe.Boardable.Add(tr);   // QF50 (14): the workers board them
            I = this;
            if (DemoBoot.CaptureDir != null && !EuropaState.SceneSelectRun && !DemoBoot.Continue && DemoBoot.EuropaCp >= 0) EuropaState.ResetForTest();
            int startCp = DemoBoot.EuropaCp >= 0 && DemoBoot.CaptureDir != null ? DemoBoot.EuropaCp : EuropaState.Checkpoint;
            if (DemoBoot.EuropaCp >= 0 && DemoBoot.CaptureDir != null && !EuropaState.SceneSelectRun) FakeProgress(startCp);
            // the first frame is black (the arrival's title card was aboard; any other start fades in)
            UI.SetFade(1f);
            Legend.SetLayout(ControlsLegend.Layout.Chapter); Legend.HidePanels = true;
            if (DemoBoot.CaptureDir != null) { ChapterCapture.Ensure(); Cap.Attach(Cam.GetComponent<Camera>()); StartCoroutine(FirstFrame()); }
            if (Auto) { Seven.ScriptDriven = true; Dlg.AutoSkipAfter = DemoBoot.VenusSkip ? 0f : 0.9f; Cap.Log($"Europa check run: {EuropaState.Summary()}"); }
            Bike.Rider = Seven; Bike.Input = Input; Bike.Swim = true; Bike.SavesToVenus = false; Bike.SwimClamp = p => EuropaLayout.SwimClamp(p, 1.2f);
            Bike.Bubbles = Bubbles;
            // characters and the helmet are never walls (the wall push / camera checks only see the level)
            var ex = new List<Transform> { Seven.transform, Bike.transform };
            if (Helmet != null && Helmet.Sphere != null) ex.Add(Helmet.Sphere);
            if (Helmet != null && Helmet.Collar != null) ex.Add(Helmet.Collar);          // QF15: her helmet's collar is never a wall either
            foreach (var c in new Component[] { Keeper, Guide, HugeOne, Tunneler, TunnelerCraft, GuideLight }) if (c != null) ex.Add(c.transform);
            if (Pod != null) foreach (var c in Pod) if (c != null) ex.Add(c.transform);
            foreach (var arr in new[] { Scree, Rivals, Vehicles, DeviceSlots }) if (arr != null) foreach (var t in arr) if (t != null) ex.Add(t);
            // QF15 (2): every surface, whatever its size (the bike's sweep and the ride camera use this copy)
            CameraOccluders.IncludeHuge = true;
            CameraOccluders.Build(ex.ToArray());
            Bike.Held = () => _cut; HoverBike.IgnoreRoots = ex.ToArray(); ChapterCamera.RideIgnore = ex.ToArray();
            ChapterCamera.RideArea = () => RideAreaName(Bike != null ? Bike.transform.position : P7);
            ValidateSwimPaths();
            CollectBaseWalls();
            Dlg.LineStarted += OnLine;
            _amb = AudioKit.Loop("europa_amb_underwater", null, null, 0f, AudioKit.Bus.Ambience);
            if (Tunneler != null) Tunneler.gameObject.SetActive(false);
            DialogueFraming.Volume = CameraVolume;               // QF45 (8)
            StartCoroutine(Flow(startCp));
            StartCoroutine(World());
            StartCoroutine(Watchdog());
        }

        void FakeProgress(int cp)
        {
            // check runs started at a checkpoint (-europacp n): the state a real playthrough has there (like Scene Select)
            for (int c = 0; c <= cp; c++) EuropaState.Reach(c);
            string[] doneBy = { "", "EUR_01|EUR_02", "EUR_03", "EUR_04|EUR_05", "EUR_06|EUR_07", "EUR_08", "EUR_09|EUR_10", "EUR_11|EUR_12|EUR_13", "EUR_14|EUR_15" };
            for (int c = 1; c <= cp && c < doneBy.Length; c++) foreach (var id in doneBy[c].Split('|')) if (id.Length > 0) EuropaState.CompleteScene(id);
            if (cp > EuropaLayout.CpWorkers) for (int i = 0; i < 3; i++) EuropaState.PlaceDevice("dev_" + i);
        }

        IEnumerator FirstFrame()
        {
            Cap.Log($"first frame (Europa): fade {UI.FadeAlpha:0.00} (1 = black)");
            yield return Cap.Shot("e00_first_frame");
        }

        void OnDestroy() { if (Dlg != null) Dlg.LineStarted -= OnLine; if (DialogueFraming.Volume == CameraVolume) DialogueFraming.Volume = null; }

        /// <summary>Under each Keeper line a soft whale call (starting a beat before, trailing after - the spec's convention);
        /// under each Scree line Dan's Scree noise; the keeper's head and fins move with the voice.</summary>
        void OnLine(VoiceBank.Line l)
        {
            if (l.Speaker == "keeper")
            {
                AudioKit.Play(UnityEngine.Random.value < 0.5f ? "europa_call_deep" : "europa_call_answer", Keeper != null ? Keeper.transform.position : (Vector3?)null, 0.07f, 0.08f, AudioKit.Bus.Sfx, 300f);      // QF48 (9): it lay over the Keeper's own voice, in the same low range
                if (Keeper != null) Keeper.Voice = FindVoiceSource();
                if (DemoBoot.CaptureDir != null) StartCoroutine(KeeperFacing(l));       // QF45 (2)
            }
            else if (Keeper != null) Keeper.Voice = null;
            // QF55 (1, Dan): no Scree noise layered under their lines any more
            if (l.Speaker == "tunneler") StartCoroutine(TunnelerTalks(l));
        }
        AudioSource _voiceSrc;
        AudioSource FindVoiceSource() { if (_voiceSrc == null) { var go = GameObject.Find("Voice_7"); if (go != null) _voiceSrc = go.GetComponent<AudioSource>(); } return _voiceSrc; }

        // QF13 (11): Dan - the drill head must SPIN like a drill when he talks (MODELS-NEEDED: "twists/spins driven by the
        // voice"), not twist back and forth. Before, its angle only grew while a syllable was loud and snapped back to rest
        // after every line - a twitch. Now it is a real drill: a continuous rotation about its own axis (the cone's axis =
        // his body's up through the collar socket), faster on louder syllables, spinning down smoothly when he stops (it
        // keeps its angle - never snaps back), with a slight forward nod on stressed words.
        // QF30 (5): the drill is the shared DrillHead component now (the same in the finale): talking drives its loudness.
        DrillHead _drillHead;
        public float DrillMaxSpeed => _drillHead != null ? _drillHead.MaxSpeed : 0f;
        public int DrillTurns => _drillHead != null ? _drillHead.Turns : 0;
        public DrillHead Drill => _drillHead;
        IEnumerator TunnelerTalks(VoiceBank.Line l)
        {
            var src = FindVoiceSource(); var buf = new float[256];
            if (TunnelerHead == null) yield break;
            if (_drillHead == null) _drillHead = DrillHead.On(TunnelerHead, Tunneler);
            float t0 = Time.time;
            while (Dlg.Current == l && Time.time - t0 < 12f)
            {
                float lvl = 0f;
                if (src != null && src.isPlaying) { src.GetOutputData(buf, 0); foreach (var v in buf) lvl = Mathf.Max(lvl, Mathf.Abs(v)); }
                if (lvl <= 0.0001f && (src == null || !src.isPlaying || DemoBoot.Muted)) lvl = 0.25f + 0.2f * Mathf.Abs(Mathf.Sin((Time.time - t0) * 7.3f)) * Mathf.Abs(Mathf.Sin((Time.time - t0) * 2.1f));   // no audible voice (muted runs): a syllable rhythm
                _drillHead.Talk = Mathf.Clamp01(lvl * 2.2f) + 0.001f;      // always turning while he speaks, faster on loud syllables
                yield return null;
            }
            _drillHead.Talk = 0f;
        }

        // ------------------------------------------------------------------------------------------ helpers
        IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }
        void Objective(string s) { s = Where(s); _objective = s; UI.SetObjective(s); Log("objective: " + s); }
        // QF13 (8): Dan - "Explore beneath the ice" says nothing ("what exactly?"). Every objective says what to do AND where
        // (the guide marker shows the way on the riding legs). Kept short enough for the objective box (two lines at most).
        string Where(string s)
        {
            if (s == null) return null;
            switch (s)
            {
                case "Dive through the passage in the ice": return "Ride down the ice passage - follow the white light into the water";
                case "Explore beneath the ice": return "Ride down into the great chamber under the ice";
                case "Follow the guide to the settlement": return "Follow the young Cetacean to the settlement";
                case "Explore the settlement - the race arch is open - then return to the keeper": return "Explore the settlement (the race starts at the lit arch) - then go back to the keeper";
                case "Race: through the rings": return "Race: through every ring - follow the light";
                case "Return to the keeper": return "Go back to the keeper at the receiving platform (X)";
                case "Follow the keeper": return EuropaState.Checkpoint >= EuropaLayout.CpTemple ? "Follow the keeper to the temple" : "Follow the keeper to the damaged passage";
                case "Follow the keeper to the old service tunnel": return s;
                case "Investigate Tunneler's underwater base": return "Ride down the old service tunnel into Tunneler's base";
                case "Park in the access bay": return "Park in the access bay beside the dock (X to get off)";
                case "Go in through the pressure chamber": return "Walk into the pressure chamber at the end of the dock";
                case "Find the workers": return "Find the workers - follow the corridor north to the control room";
                case "Reach the worker holding area": return "Open the barred door in the control room's west wall (X at its panel)";
                case "Find a way to stop the drills": return "Find a way to stop the drills - the worker at the terminal in the control room's west corner";   // QF50 (13)
                case "Free the workers behind the door": return "Free the workers behind the barred door in the control room's west wall";               // QF50 (12)
                case "Get everyone to the transports - restore power to the evacuation lift": return "Get everyone to the transports - the lift's power panel in the transport dock (west)";
                case "Free the workers": return "Free the workers in the holding area (west)";
                case "Restore power to the evacuation lift": return "Restore the evacuation lift's power - the panel in the transport dock (west)";
                case "Talk to the worker at the schematic": return "Talk to the worker at the schematic on the holding area's north wall";
                case "Wait until everyone is clear": return "Wait by the transports until everyone is clear";
                case "Return to the bike": return "Back to the bike: through the control room, south down the corridor to the dock";
                case "Get out!": return "Get out! Ride flat out down the tunnel ahead";
                case "Go to the crystal": return "Go to the glowing crystal at the temple's heart";
                case "Return to the saucer": return "Follow the light up to the saucer";
            }
            if (s.StartsWith("Place the demolition devices")) return s.Replace("Place the demolition devices", "Place the demolition devices in the machinery section (east)");
            return s;
        }
        public string ObjectiveNowText => _objective;
        void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) Cap?.Log(s); }
        IEnumerator Shot(string name) { if (!Shots) yield break; yield return Cap.Shot(name); }
        void Shoot(Vector3 pos, Vector3 look, float fov = 50f, float ease = 1f) { Cam.Subjects.Clear(); Cam.Shot(pos, look, ease, ease <= 0.05f, fov); }
        IEnumerator Cutscene(bool on)
        {
            _cut = on;
            if (!Bike.Riding) Seven.Lock(on);
            if (!on) FollowCamera();
            yield return null;
        }
        float _wayHintAt;
        // QF13 (13): riding, the camera sits a little further back and lower (the 2.4-3 m bike stays readable at speed).
        // QF13 (7): on foot inside the base (narrow 4 m rooms under a 3.6 m ceiling) the camera stays close and high over
        // her shoulder, and the base's walls fade out of its way instead of standing between it and her (BaseCamera).
        void FollowCamera()
        {
            if (Bike.Riding) { Cam.Target = Bike.transform; Cam.Distance = 8.2f; Cam.LookHeight = 1.2f; Cam.AutoBehind = true; Cam.DefaultPitch = 12f; }
            else if (InBase(P7)) { Cam.Target = Seven.transform; Cam.Distance = 2.7f; Cam.LookHeight = 1.5f; Cam.AutoBehind = true; Cam.DefaultPitch = 24f; }   // stays behind her walking direction in the narrow rooms
            else { Cam.Target = Seven.transform; Cam.Distance = 3.8f; Cam.LookHeight = 1.45f; Cam.AutoBehind = Auto; Cam.DefaultPitch = 15f; }
            // QF14 (6): cut-away mode is on from the very first follow frame after a cutscene (it used to come back one
            // frame later, and that one frame of the old wall logic could cut the camera round)
            Cam.Cutaway = !Bike.Riding && InBase(P7) ? _baseWallSet : null;
            Cam.Follow();
        }
        /// <summary>QF15 (1): where the bike is, for the riding-camera log (settlement, descent, approach, race, the way home ...).</summary>
        string RideAreaName(Vector3 p)
        {
            if (p.y > EuropaLayout.WaterY) return "ice passage (surface)";
            if (Cam != null && Cam.RaceMode) return "race";
            if (p.z < 128f && p.x > -20f && p.x < 20f) return "ice passage";
            if (p.z > 440f && p.x < -140f) return "base outside / bay";
            if (p.x < -160f && p.z > 250f) return "escape tube";
            if (p.x < -150f && p.z < 250f) return (p - EuropaLayout.TempleCentre).magnitude < 50f ? "temple" : "open water";
            if (p.z > 312f || p.x < -30f && p.z > 340f) return "approach";
            if (EuropaState.Checkpoint >= EuropaLayout.CpHome || (p.z < 200f && p.x < -40f)) return "way home";
            if (p.x > 60f && p.z > 240f) return "settlement";
            return "great chamber (descent)";
        }
        static bool InBase(Vector3 p) => p.y < EuropaLayout.BaseY + 3f && p.y > EuropaLayout.BaseY - 1f && p.x < -146f && p.x > -227f && p.z > 443f && p.z < 510f;
        IEnumerator Say(string scene, int from = 1, int to = 99)
        {
            var ls = EuropaDialogue.Scene(scene, from, to);
            if (ls.Count == 0) { Log($"no lines for {scene} {from}-{to}"); yield break; }
            yield return Dlg.PlayLines(ls, false);
        }
        bool Complete(string id) { bool first = EuropaState.CompleteScene(id); Log($"scene {id} complete{(first ? "" : " (already done)")}"); return first; }
        void Checkpoint(int cp) { if (EuropaState.Reach(cp)) Log($"checkpoint {cp}: {EuropaLayout.CpNames[cp]} (saved for Continue)"); }
        bool SkipButton()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; var gp = UnityEngine.InputSystem.Gamepad.current;
            return (kb != null && kb.enterKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);
        }

        /// <summary>Wait for a story condition (Venus's rule): check runs log a soft-lock after autoTimeout; a player without
        /// progress gets the hint after <see cref="HintAfter"/> s (the guide light pulses) and a skip after
        /// <see cref="SkipAfter"/> s (Y / Enter: white fade, the step is done for her).</summary>
        IEnumerator Until(Func<bool> cond, string what, float autoTimeout, string hint, Vector3? at, Action skip)
        {
            float t0 = Time.time, since = Time.time, best = at.HasValue ? Vector3.Distance(P7, at.Value) : 0f; bool hinted = false;
            WaitingFor = what; SkipOffered = false;
            while (!cond())
            {
                if (Auto && Time.time - t0 > autoTimeout) { Cap.Soft++; Cap.Log($"SOFT-LOCK? waiting for '{what}' {autoTimeout:0}s (7 at {P7})"); skip?.Invoke(); break; }
                bool busy = _cut || PauseMenu.IsOpen || Dlg.Busy;
                if (busy) { since += Time.deltaTime; yield return null; continue; }
                if (at.HasValue) { float d = Vector3.Distance(Bike.Riding ? Bike.transform.position : P7, at.Value); if (d < best - 2f) { best = d; since = Time.time; } }
                if (!Auto)
                {
                    if (!hinted && hint != null && Time.time - since > HintAfter) { hinted = true; Hints++; var hx = at.HasValue && Bike.Riding ? WhichWay(at.Value) + ". " + hint : hint; UI.Hint(hx, 8f); Log($"HINT: '{what}' -> \"{hx}\""); if (at.HasValue) ShowGuide(at.Value); }
                    // QF13 (9): far off course (she rode away from the light): say which way, at once and again every 12 s
                    if (at.HasValue && Bike.Riding)
                    {
                        float dNow = Vector3.Distance(Bike.transform.position, at.Value);
                        if (dNow > best + 30f && Time.time > _wayHintAt) { _wayHintAt = Time.time + 12f; var wh = WhichWay(at.Value); UI.Hint(wh, 6f); Hints++; Log($"OFF COURSE (QF13 9): {dNow:0} m from the light (best {best:0}) -> \"{wh}\""); }
                    }
                    if (!SkipOffered && skip != null && Time.time - since > SkipAfter) { SkipOffered = true; UI.Hint("Y: skip this step", 6f); Log($"SKIP OFFERED: '{what}'"); }
                    if (SkipOffered && SkipButton())
                    {
                        Skips++; Log($"SKIP taken: '{what}'");
                        yield return UI.Fade(1f, 0.5f, 1f);
                        try { skip?.Invoke(); } catch (Exception e) { Log("skip failed: " + e.Message); }
                        yield return null; yield return UI.Fade(0f, 0.7f, 1f);
                        break;
                    }
                }
                yield return null;
            }
            WaitingFor = null; SkipOffered = false;
            if (DemoBoot.CaptureDir != null) Cap?.Log($"ok: {what} ({Time.time - t0:0.0}s)");
        }

        /// <summary>The context prompt on screen right now (X), or null - what a player sees.</summary>
        public string Prompt { get; private set; }
        void SetPrompt(string label) { Prompt = label; Legend.Context(ControlsLegend.Btn.Interact, label); }
        public bool Riding => Bike != null && Bike.Riding;
        public bool InCutscene => _cut;

        // QF13 (9): the guide is always findable - the light itself (bigger, brighter, a halo that cuts through the fog and
        // keeps its size on screen however far away it is) AND the on-screen marker (ChapterUI.SetMarker: a diamond on it, or
        // an arrow at the screen's edge with the distance and an up / down cue when it is off screen or behind her)
        void ShowGuide(Vector3 at) { NextMarker = at; UI.SetMarker(at); if (GuideLight != null) { GuideLight.gameObject.SetActive(true); } }
        void HideGuide() { GuideOrb.SetRoute(null); NextMarker = null; UI.SetMarker(null); }   // QF40 (6): GuideOrb fades it out
        // ---- QF13 (7): inside the base the walls never stand between the camera and her - any wall / door / barrier whose
        // box the line camera -> her head crosses is cut away (not drawn) while it is in the way; the camera stays close
        Renderer[] _baseWalls; int _cutFrames, _baseFrames, _blockedFrames;
        void CollectBaseWalls()
        {
            var list = new List<Renderer>();
            var root = GameObject.Find("TunnelerBase");
            // QF14 (6): every part of the base except its floors (QF13 listed walls / doors / barriers only - the window hall's
            // glass and frames, the screen and the lamps were left out, and the camera sat inside them, black, for a moment)
            if (root != null) foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { var n = r.name; if (n.StartsWith("Floor") || n.StartsWith("DockBulkhead") || n == "WindowShutter") continue; if (r.transform.position.y > EuropaLayout.BaseY + 100f) continue; list.Add(r); }   // QF45 (7): his dock's bulkheads and shutter are never cut away (that is how his ship was seen through the walls); nor his studio
            _baseWalls = list.ToArray(); _baseWallSet = new HashSet<Renderer>(list);
            ScreenMountCheck.WouldCut = CutsAway; ScreenMountCheck.CutSet = _baseWalls; ScreenMountCheck.CutWhere = InBase;      // QF46 (1): the screens' check looks past the walls this camera cuts away
            Log($"base camera (QF13 7): {_baseWalls.Length} walls / doors can be cut away when they stand between the camera and her");
        }
        // QF14 (6): the camera no longer pulls in for these walls (ChapterCamera.Cutaway) - they are cut away instead,
        // checked on the lines to her head, chest and hips, and kept cut for 0.6 s after the last frame they were in the
        // way (no on / off flicker as the line grazes a wall's edge)
        /// <summary>The rule: the part is in the way from the camera to her head, chest or hips, or the camera is in it - and it may be cut.</summary>
        static bool CutsAway(Renderer r, Vector3 cam, Vector3 her)
        {
            var b = r.bounds; b.Expand(0.15f);
            bool inWay = b.Contains(cam);
            foreach (var h in CutHeights)
            {
                if (inWay) break;
                var q = her + Vector3.up * h; var sq = q - cam; float lq = sq.magnitude;
                if (lq > 0.05f && b.IntersectRay(new Ray(cam, sq / lq), out float d) && d < lq - 0.25f) inWay = true;
            }
            return inWay && CameraOccluders.MayCutAway(r, her);          // QF17 (4): never a floor, a stair or anything under her
        }
        static readonly float[] CutHeights = { 1.45f, 1.1f, 0.6f };
        HashSet<Renderer> _baseWallSet; readonly Dictionary<Renderer, float> _cutUntil = new Dictionary<Renderer, float>();
        System.IO.StreamWriter _camCsv;
        void BaseCutaway()
        {
            if (_baseWalls == null) return;
            bool inside = !Bike.Riding && InBase(P7) && !_cut;
            var want = inside ? _baseWallSet : null;
            if (Cam.Cutaway != want) { Cam.Cutaway = want; if (inside) Log("base camera (QF14 6): cut-away mode on - walls never move the camera"); }
            // QF15 (1): outside the base this loop leaves the renderers alone (it used to set every base part visible each
            // frame - undoing the ride camera's cut-aways of the base's outside)
            if (!inside) { if (_cutUntil.Count > 0) { foreach (var kv in _cutUntil) if (kv.Key != null) kv.Key.forceRenderingOff = false; _cutUntil.Clear(); } return; }
            var cam = Cam.transform.position; var head = P7 + Vector3.up * 1.45f; var seg = head - cam; float len = seg.magnitude;
            bool any = false, blocked = false; float now = Time.time;
            foreach (var r in _baseWalls)
            {
                if (r == null) continue;
                bool hide = false;
                if (inside && len > 0.05f)
                {
                    if (CutsAway(r, cam, P7)) _cutUntil[r] = now + 0.6f;
                    hide = _cutUntil.TryGetValue(r, out var until) && now < until;
                }
                if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
                any |= hide;
            }
            if (inside && DemoBoot.CaptureDir != null)
            {
                if (_camCsv == null) { _camCsv = new System.IO.StreamWriter(System.IO.Path.Combine(DemoBoot.CaptureDir, "base_camera_frames.csv")); _camCsv.WriteLine("frame,time,room,cam_dist,walls_cut,jitter,bounces"); }
                _camCsv.WriteLine($"{Time.frameCount},{Time.time:0.000},{EuropaLayout.ZoneAt(P7)},{Cam.LastCutawayDist:0.000},{_cutUntil.Count(kv => now < kv.Value)},{ChapterCamera.CutawayJitter},{ChapterCamera.CutawayBounces}");
            }
            if (inside)
            {
                _baseFrames++; if (any) _cutFrames++;
                if (Physics.Linecast(cam, head, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider != null && !hit.collider.transform.IsChildOf(Seven.transform))
                { var hr = hit.collider.GetComponent<Renderer>(); if (hr == null || !hr.forceRenderingOff) { blocked = true; _blockedFrames++; } }
                if (Shots && Time.frameCount % 240 == 0) Log($"base camera (QF13 7): {_baseFrames} frames inside, walls cut away in {_cutFrames}, her head hidden behind something still drawn in {_blockedFrames}{(blocked ? " (now)" : "")}");
            }
        }

        // ---- QF13 (10): swim paths stay in open water - every loop segment of the settlement Cetaceans and every shuttle
        // path of the small vehicles is swept against the level's meshes; a blocked one is lifted until it is clear
        void ValidateSwimPaths()
        {
            if (!CameraOccluders.Ready) return;
            bool Blocked(Vector3 a, Vector3 b, float r) { var d = b - a; float l = d.magnitude; if (l < 0.01f) return false; return CameraOccluders.SphereCast(a, r, d, out _, l) || CameraOccluders.SphereCast(b, r, -d, out _, l); }
            int podBad = 0, podFixed = 0;
            if (Pod != null) foreach (var c in Pod)
                {
                    if (c == null || c.Points == null || c.Points.Length < 2) continue;
                    var p = c.Points; int n = p.Length; float r = 2.4f * c.transform.lossyScale.x;
                    for (int k = 0; k < n; k++)
                    {
                        int k1 = (k + 1) % n;
                        if (!Blocked(p[k], p[k1], r)) continue;
                        podBad++;
                        for (int up = 0; up < 12 && Blocked(p[k], p[k1], r); up++) { p[k] += Vector3.up * 2f; p[k1] += Vector3.up * 3f; }
                        if (!Blocked(p[k], p[k1], r)) podFixed++;
                    }
                    c.Points = p;
                }
            int vehBad = 0, vehFixed = 0;
            if (Vehicles != null) for (int i = 0; i < Vehicles.Length; i++)
                {
                    var v = Vehicles[i]; if (v == null) continue;
                    var c0 = v.position;
                    Vector3 At(Vector3 o, float t) => o + new Vector3(Mathf.Sin(t * 0.12f + i * 1.7f) * 14f, Mathf.Sin(t * 0.3f + i) * 1.2f, Mathf.Cos(t * 0.1f + i) * 6f);
                    bool Bad(Vector3 o) { for (int s = 0; s < 64; s++) if (Blocked(At(o, s * 1.6f), At(o, (s + 1) * 1.6f), 1.6f)) return true; return false; }
                    if (!Bad(c0)) continue;
                    vehBad++;
                    for (int up = 1; up <= 12; up++) { var o = c0 + Vector3.up * 2.5f * up; if (!Bad(o)) { v.position = o; vehFixed++; break; } }
                }
            SwimPathReport = $"swim paths (QF13 10): settlement Cetaceans - {podBad} loop segments crossed geometry, {podFixed} lifted clear; small vehicles - {vehBad} paths crossed geometry, {vehFixed} lifted clear";
            Log(SwimPathReport);
        }
        public string SwimPathReport { get; private set; }

        void LateUpdate()
        {
            BaseCutaway(); ClosedLeaves();                       // QF46 (8): nobody stands in a closed leaf
            if (Bike != null && Bike.Riding && Shots && Time.frameCount % 300 == 0) Log($"bike (QF13 10/13): at {Bike.transform.position:0.0}, speed {Bike.Speed:0.0} m/s, pitch {Bike.SwimPitch:0} deg, wall slides so far {Bike.WallSlides} (last along '{Bike.LastSlide}', depenetrations {Bike.Depenetrations}), camera speed push {Cam.SpeedKick:0.00}");
            // hidden during cutscenes (marker too); inside the base's small rooms the light stays small (no halo filling the room)
            // QF40 (6): the one shared guide light (GuideOrb) - eased lead ahead of her, never through a wall, fades near / in cutscenes
            if (GuideLight != null && Cam != null) GuideOrb.Drive(GuideLight, NextMarker, _cut, Cam.GetComponent<Camera>() ?? Camera.main, Seven.transform, UI, 0f, InBase(GuideLight.position) ? 0.22f : 1f, InBase(GuideLight.position) ? 0f : 0.035f);
        }
        /// <summary>QF13 (9): which way the light is, in words, from where she is facing.</summary>
        string WhichWay(Vector3 at)
        {
            var from = Bike.Riding ? Bike.transform.position : P7; var fwd = Bike.Riding ? Bike.transform.forward : Seven.transform.forward;
            var to = at - from; var flat = Flat(to);
            float ang = Vector3.SignedAngle(Flat(fwd), flat, Vector3.up);
            string h = Mathf.Abs(ang) > 120f ? "behind you" : ang > 35f ? "to your right" : ang < -35f ? "to your left" : "ahead";
            string v = to.y > Mathf.Max(6f, flat.magnitude * 0.25f) ? " and above" : to.y < -Mathf.Max(6f, flat.magnitude * 0.25f) ? " and below" : "";
            string lead = Mathf.Abs(ang) > 120f ? "Turn around - the light is " : "The light is ";
            return $"{lead}{h}{v} ({flat.magnitude:0} m)";
        }

        /// <summary>Ride a route: the guide light moves ahead along the points as she reaches them (at or past each: the
        /// nearest point ahead counts); the autopilot steers the bike along them.</summary>
        IEnumerator RideRoute(Vector3[] pts, string what, float radius = 7f, float autoTimeout = 120f)
        {
            int k = 0;
            if (Auto) StartCoroutine(AutoSwim(pts, radius * 0.6f));
            while (k < pts.Length)
            {
                // at or past: any later point already within reach skips ahead
                for (int j = pts.Length - 1; j >= k; j--) if (Vector3.Distance(Bike.transform.position, pts[j]) < radius) { k = j + 1; break; }
                if (k >= pts.Length) break;
                GuideOrb.SetRoute(pts); ShowGuide(pts[k]);
                int kk = k;
                yield return Until(() => Vector3.Distance(Bike.transform.position, pts[kk]) < radius || ReachedAfter(pts, kk, radius), $"{what} ({kk + 1}/{pts.Length})", autoTimeout,
                    "Follow the white light (left stick: steer and dive / climb, RT forward)", pts[kk], () => PlaceRiding(pts[kk]));
                k = kk + 1;
            }
            HideGuide();
        }
        bool ReachedAfter(Vector3[] pts, int k, float r) { for (int j = k + 1; j < pts.Length; j++) if (Vector3.Distance(Bike.transform.position, pts[j]) < r) return true; return GuideOrb.Past(pts, k, Bike.transform.position, 30f); }   // QF48 (8): at or past it

        void PlaceRiding(Vector3 at)
        {
            Bike.Place(at, Bike.transform.eulerAngles.y);
            if (!Bike.Riding) { Bike.Mount(); FollowCamera(); }
        }

        /// <summary>Check runs: the bike steered at each point in turn (yaw toward it, up / down toward its height).</summary>
        bool _autoSwim;
        IEnumerator AutoSwim(Vector3[] pts, float r)
        {
            _autoSwim = true; Bike.ScriptDriven = true;
            for (int pi = 0; pi < pts.Length; pi++)
            {
                var p = pts[pi];
                if (DemoBoot.GuideSkipTest && pts.Length > 1 && pi < pts.Length - 1) { var dir = Flat(pts[pi + 1] - pts[pi]).normalized; var beside = p + Vector3.Cross(Vector3.up, dir) * 14f + dir * 4f; if (ChapterCamera.ClearLine(p, beside)) p = beside; }
                for (float t0 = Time.time; Vector3.Distance(Bike.transform.position, p) > r && Time.time - t0 < 40f && _autoSwim;)
                {
                    var to = p - Bike.transform.position; var f = Flat(to);
                    float err = Vector3.SignedAngle(Flat(Bike.transform.forward), f, Vector3.up);
                    Bike.ScriptSteer = Mathf.Clamp(err / 30f, -1f, 1f);
                    Bike.ScriptThrottle = Mathf.Abs(err) > 70f ? 0.25f : Mathf.Clamp(f.magnitude / 6f, 0.35f, 1f);
                    Bike.ScriptRise = Mathf.Clamp(to.y / 2.5f, -1f, 1f);
                    yield return null;
                }
                if (!_autoSwim) break;
            }
            Bike.ScriptSteer = 0f; Bike.ScriptThrottle = 0f; Bike.ScriptRise = 0f;
            _autoSwim = false;
        }
        void StopAutoSwim() { _autoSwim = false; Bike.ScriptSteer = 0f; Bike.ScriptThrottle = 0f; Bike.ScriptRise = 0f; }

        IEnumerator StopBike(float seconds = 2f)
        {
            if (Auto) StopAutoSwim();      // QF46: the autopilot lets go too (it rode on through the keeper's talk)
            bool sd = Bike.ScriptDriven; Bike.ScriptDriven = true; Bike.ScriptThrottle = -1f; Bike.ScriptSteer = 0f; Bike.ScriptRise = 0f;
            for (float t = 0f; t < seconds && Bike.Speed > 0.3f; t += Time.deltaTime) yield return null;
            Bike.ScriptThrottle = 0f; Bike.ScriptDriven = sd || Auto;
        }

        IEnumerator WalkSeven(Vector3 to, float timeout)
        {
            bool sd = Seven.ScriptDriven; Seven.ScriptDriven = true; Seven.Lock(false);
            for (float t0 = Time.time; Flat(to - P7).magnitude > 0.35f && Time.time - t0 < timeout;) { Seven.ScriptMove = Flat(to - P7).normalized * 0.8f; yield return null; }
            Seven.ScriptMove = Vector3.zero; Seven.ScriptDriven = sd;
        }

        // ---- the base's rooms and doors: the guide light (and the check run's walk) go door to door, never through a wall
        static char RoomOf(Vector3 p)
        {
            if (p.x < -209.4f) return 'T';
            if (p.x < -191.4f) return 'H';
            if (p.x > -170.6f) return 'M';
            if (p.z > 493.2f) return 'W';
            if (p.z > 480.6f) return 'C';
            return 'S';
        }
        static readonly Dictionary<string, Vector3> Doors = new Dictionary<string, Vector3>
        {
            { "SC", new Vector3(-181f, EuropaLayout.BaseY, 480.6f) }, { "CH", new Vector3(-191.8f, EuropaLayout.BaseY, 488f) }, { "HT", new Vector3(-209.1f, EuropaLayout.BaseY, 488f) },
            { "CM", new Vector3(-170.3f, EuropaLayout.BaseY, 488f) }, { "CW", new Vector3(-181f, EuropaLayout.BaseY, 493.3f) },
        };
        static Vector3 RoomCentre(char r) => r switch { 'S' => new Vector3(-181f, 0f, 466f), 'C' => new Vector3(-181f, 0f, 487f), 'H' => new Vector3(-200f, 0f, 488f), 'T' => new Vector3(-217f, 0f, 488f), 'M' => new Vector3(-159f, 0f, 490f), _ => new Vector3(-181f, 0f, 499f) };
        /// <summary>The door points between where she is and the target, then the target (a breadth-first walk over the rooms).</summary>
        public static List<Vector3> RouteTo(Vector3 from, Vector3 to)
        {
            var l = new List<Vector3>();
            if (Mathf.Abs(from.y - EuropaLayout.BaseY) > 2f || Mathf.Abs(to.y - EuropaLayout.BaseY) > 2f) { l.Add(to); return l; }
            char a = RoomOf(from), b = RoomOf(to);
            var prev = new Dictionary<char, char>(); var q = new Queue<char>(); q.Enqueue(a); prev[a] = a;
            while (q.Count > 0) { var c = q.Dequeue(); if (c == b) break; foreach (var k in Doors.Keys) { char n = k[0] == c ? k[1] : k[1] == c ? k[0] : '\0'; if (n == '\0' || prev.ContainsKey(n)) continue; prev[n] = c; q.Enqueue(n); } }
            if (!prev.ContainsKey(b)) { l.Add(to); return l; }
            var path = new List<char>(); for (char c = b; c != a; c = prev[c]) path.Add(c); path.Reverse();
            char cur = a;
            foreach (var c in path)
            {
                var key = Doors.ContainsKey("" + cur + c) ? "" + cur + c : "" + c + cur; var d = Doors[key];
                var across = RoomCentre(c) - RoomCentre(cur); across = Mathf.Abs(across.x) > Mathf.Abs(across.z) ? new Vector3(Mathf.Sign(across.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(across.z));
                if ((d - from).sqrMagnitude > 0.5f) l.Add(d - across * 1.1f);     // in front of the door, then through it
                l.Add(d + across * 1.3f);
                cur = c;
            }
            if ((to.z < 456.5f && to.z > 446f) && a != 'S') { l.Insert(l.Count, new Vector3(-181f, EuropaLayout.BaseY, 458f)); }
            l.Add(to);
            return l;
        }
        /// <summary>Show the way (door to door) until she is at the spot - runs alongside a wait.</summary>
        IEnumerator GuideTo(Vector3 spot, Func<bool> done)
        {
            while (!done())
            {
                var r = RouteTo(P7, spot);
                int k = 0; while (k < r.Count - 1 && Flat(r[k] - P7).magnitude < 0.7f) k++;
                ShowGuide(r[k] + Vector3.up * 1.2f);
                yield return Wait(0.25f);
            }
        }
        IEnumerator WalkRoute(Vector3 to, float timeout)
        {
            float t0 = Time.time;
            var r = RouteTo(P7, to);
            foreach (var p in r) { if (Time.time - t0 > timeout) break; yield return WalkSeven(p, Mathf.Max(2f, timeout - (Time.time - t0))); }
        }

        /// <summary>On foot: walk up to a spot and press X (the context prompt shows when she is there). Check runs walk it.</summary>
        IEnumerator Interact(Vector3 spot, string label, string what, string hint, Action skipped = null, float radius = 1.6f)
        {
            bool reached = false;
            StartCoroutine(GuideTo(spot, () => reached));
            var con = ConsoleGlow.Near(spot); if (con != null) con.Now = ConsoleGlow.State.Objective;        // QF45 (6): the terminal she needs pulses
            bool hit = false;
            IEnumerator Prompt()
            {
                while (!hit)
                {
                    bool close = Flat(spot - P7).magnitude < radius && Mathf.Abs(spot.y - P7.y) < 1.2f;
                    bool near = close && Seven.Current == ChapterSeven.Mode.Free;
                    SetPrompt(near ? label : close && Riding ? "Leave the bike first" : null);   // QF21 (4): the wrong state says so
                    if (near && (Auto || Input.Interact.WasPressedThisFrame())) hit = true;
                    yield return null;
                }
                SetPrompt(null);
            }
            StartCoroutine(Prompt());
            if (Auto) StartCoroutine(WalkRoute(spot, 40f));
            yield return Until(() => hit, what, 60f, hint, spot, () => { Seven.Place(spot, Flat(spot - P7)); hit = true; skipped?.Invoke(); });
            hit = true; reached = true;
            if (con != null) con.Now = ConsoleGlow.State.Done;
            HideGuide();
        }

        static void Glow(Renderer r, float v) { if (r == null) return; var m = r.material; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white * v); }
        void Teach(params (ControlsLegend.Btn, string)[] items) => Legend.Teach(items);

        // ------------------------------------------------------------------------------------------ the world's life
        IEnumerator World()
        {
            if (Pod != null) foreach (var c in Pod) if (c != null && c.Points != null && c.Points.Length > 0) c.Loop(c.Points, c.Speed);
            if (HugeOne != null) HugeOne.gameObject.SetActive(false);
            float vt = 0f;
            var v0 = new Vector3[Vehicles != null ? Vehicles.Length : 0];
            for (int i = 0; i < v0.Length; i++) v0[i] = Vehicles[i].position;
            while (true)
            {
                vt += Time.deltaTime;
                // the small vehicles shuttle between the platforms
                for (int i = 0; i < v0.Length; i++) if (Vehicles[i] != null)
                    {
                        float s = Mathf.Sin(vt * 0.12f + i * 1.7f);
                        var p = v0[i] + new Vector3(s * 14f, Mathf.Sin(vt * 0.3f + i) * 1.2f, Mathf.Cos(vt * 0.1f + i) * 6f);
                        var d = p - Vehicles[i].position; if (d.sqrMagnitude > 1e-4f) Vehicles[i].rotation = Quaternion.Slerp(Vehicles[i].rotation, Quaternion.LookRotation(d), Time.deltaTime * 2f);
                        Vehicles[i].position = p;
                    }
                // the ambience and the light: under water vs at the surface
                bool under = (Bike.Riding ? Bike.transform.position.y : P7.y) < EuropaLayout.WaterY;
                if (_amb != null) AudioKit.SetBaseVolume(_amb, Mathf.MoveTowards(_amb.volume, under ? 0.8f : 0.15f, Time.deltaTime * 0.4f));
                if (Helmet != null) Helmet.On = under || _helmetForced;
                yield return null;
            }
        }
        bool _helmetForced = true;

        IEnumerator Watchdog()
        {
            // the story flow must keep moving; nothing here may teleport her except a skip the player takes
            while (!ChapterDone) { yield return Wait(5f); }
        }

        // ------------------------------------------------------------------------------------------ the flow
        IEnumerator Flow(int cp)
        {
            Restore(cp);
            yield return null; yield return null;
            if (cp <= EuropaLayout.CpArrival) BikeHoldWatch.Begin("europa", Hold, Bike, Saucer);   // QF17 (5)
            if (cp <= EuropaLayout.CpArrival) { yield return Arrival(); Checkpoint(EuropaLayout.CpDescent); }
            else yield return UI.Fade(0f, 1.2f);
            if (EuropaState.Checkpoint <= EuropaLayout.CpDescent) { yield return Descent(); Checkpoint(EuropaLayout.CpSettlement); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpSettlement) { yield return Settlement(); Checkpoint(EuropaLayout.CpApproach); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpApproach) { yield return Machinery(); yield return Approach(); Checkpoint(EuropaLayout.CpBase); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpBase) { yield return BaseContact(); Checkpoint(EuropaLayout.CpWorkers); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpWorkers) { yield return Workers(); Checkpoint(EuropaLayout.CpEscape); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpEscape) { yield return EscapeAll(); Checkpoint(EuropaLayout.CpTemple); }
            if (EuropaState.Checkpoint <= EuropaLayout.CpTemple) { yield return Temple(); Checkpoint(EuropaLayout.CpHome); }
            yield return Home();
        }

        /// <summary>Put everything where the checkpoint says (reload, Continue, Scene Select).</summary>
        void Restore(int cp)
        {
            foreach (var z in EuropaLayout.Zones) SetZone(z.Name, z.On);
            if (Saucer != null) Saucer.position = EuropaLayout.SaucerAt + (cp <= EuropaLayout.CpArrival ? Vector3.up * 80f : Vector3.zero);
            if (Barriers != null) foreach (var b in Barriers) if (b != null) b.SetActive(b.name == "Door_WindowHall" && cp < EuropaLayout.CpEscape);   // QF45 (5/7): the hallway to the window is shut until the evacuation is done
            ShipHidden(true);
            if (Rune != null) Rune.gameObject.SetActive(cp <= EuropaLayout.CpTemple && !EuropaState.SceneDone("EUR_15"));   // QF45 (9): once taken, its socket stays empty
            if (RecordIco != null) RecordIco.gameObject.SetActive(false);
            if (Transports != null) foreach (var t in Transports) if (t != null) t.gameObject.SetActive(cp <= EuropaLayout.CpWorkers);
            if (EscapeCollapse != null) EscapeCollapse.gameObject.SetActive(cp > EuropaLayout.CpEscape);
            for (int i = 0; DeviceGlows != null && i < DeviceGlows.Length; i++) { bool on = EuropaState.HasDevice("dev_" + i); if (DeviceSlots != null && i < DeviceSlots.Length && DeviceSlots[i] != null) DeviceSlots[i].gameObject.SetActive(on); }
            if (cp > EuropaLayout.CpWorkers && Scree != null) foreach (var s in Scree) if (s != null) s.gameObject.SetActive(false);
            Vector3 at; float yaw = 0f; bool riding = true;
            switch (cp)
            {
                case EuropaLayout.CpArrival: at = EuropaLayout.BikeDown; riding = false; break;
                case EuropaLayout.CpDescent: at = EuropaLayout.Dive[EuropaLayout.Dive.Length - 1]; break;
                case EuropaLayout.CpSettlement: at = EuropaLayout.Descent[EuropaLayout.Descent.Length - 1]; yaw = 40f; break;
                case EuropaLayout.CpApproach: at = EuropaLayout.Receiving + new Vector3(-3f, 0f, -3f); yaw = 45f; break;
                case EuropaLayout.CpBase: at = EuropaLayout.BayPark; yaw = 270f; riding = false; break;
                case EuropaLayout.CpWorkers: at = EuropaLayout.BayPark; yaw = 270f; riding = false; break;
                case EuropaLayout.CpEscape: at = EuropaLayout.BayPark; yaw = 200f; riding = false; break;
                case EuropaLayout.CpTemple: at = EuropaLayout.OpenWaterStop; yaw = 160f; break;
                default: at = EuropaLayout.Home[EuropaLayout.Home.Length - 1]; break;
            }
            Bike.Place(at, yaw);
            if (cp == EuropaLayout.CpArrival) { Bike.gameObject.SetActive(false); Seven.gameObject.SetActive(false); }
            else if (riding) { Seven.gameObject.SetActive(true); Bike.Mount(); }
            else
            {
                Seven.gameObject.SetActive(true);
                var stand = cp == EuropaLayout.CpBase ? EuropaLayout.DockStep : cp == EuropaLayout.CpWorkers ? (EuropaState.SceneDone("EUR_09") ? EuropaLayout.HoldingSpot + Vector3.right * 2f : EuropaLayout.ControlSpot) : EuropaLayout.WindowSpot - Vector3.forward * 2f;   // QF50 (13): section 9 starts in the control room
                bool penOpen = cp > EuropaLayout.CpWorkers || EuropaState.SceneDone("EUR_09");   // QF50 (12): the pen's door opens in section 9 now
                if (cp >= EuropaLayout.CpWorkers) { SetZone("HoldingDoor", penOpen); SetZone("WindowHall", cp >= EuropaLayout.CpEscape); if (DoorHolding != null) DoorHolding.SetActive(!penOpen); }
                if (cp >= EuropaLayout.CpEscape) { SetZone("TransportDoor", true); SetZone("MachineDoor", true); if (DoorTransport != null) DoorTransport.SetActive(false); if (DoorMachine != null) DoorMachine.SetActive(false); }
                Seven.Place(stand, Vector3.forward);
            }
            if (Keeper != null) { Keeper.transform.position = cp >= EuropaLayout.CpTemple ? EuropaLayout.TempleCentre + new Vector3(10f, 4f, 6f) : EuropaLayout.KeeperAt; Keeper.HoldHere(); }
            if (Guide != null) { Guide.transform.position = cp <= EuropaLayout.CpDescent ? EuropaLayout.Descent[2] + new Vector3(20f, -6f, 30f) : EuropaLayout.Receiving + new Vector3(3f, 1f, 2f); Guide.HoldHere(); }
            bool baseNow = cp >= EuropaLayout.CpBase && cp <= EuropaLayout.CpEscape;
            MusicSystem.Play(baseNow ? "europa_base" : "europa_underwater", 2.5f);
            FollowCamera(); Cam.SnapBehind();
            Log($"restore: {EuropaState.Summary()} -> {(riding ? "riding" : "on foot")} at {at}");
        }
        void SetZone(string name, bool on) { var z = Ground.FindZone(name); if (z != null) z.Enabled = on; }

        // ------------------------------------------------------------------------------------------ 2: arrival + the dive
        IEnumerator Arrival()
        {
            yield return Cutscene(true);
            // extreme wide: the saucer crosses the immense pale ice field (fractures like veins), comes to hover over the shelf
            var land = EuropaLayout.SaucerAt; var from = land + new Vector3(-110f, 34f, -80f);
            Saucer.position = from;
            Shoot(land + new Vector3(34f, 12f, -34f), from, 55f, 0.01f);
            StartCoroutine(UI.Fade(0f, 1.6f));
            AudioKit.Play("saucer_descent", null, 0.7f);
            bool shot = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 7f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Saucer.position = Vector3.Lerp(from, land, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 8f;
                Cam.Shot(land + new Vector3(34f, 12f, -34f), Saucer.position, 2f, false, 55f);
                if (!shot && t > 0.45f) { shot = true; ImageGate.Expect(Saucer, "the saucer crossing the ice field", 0f, "e01_"); StartCoroutine(Shot("e01_extreme_wide_ice_field")); }
                yield return null;
            }
            Saucer.position = land;
            // QF69 (18): one order on every world (ArrivalOrder.Run) - 7 comes down in the beam first (in her bubble helmet; Panther
            // watches from inside), THEN the bike comes out of the bike hold and settles on the shelf beside her (QF13 5 had the bike first)
            yield return ArrivalOrder.Run("Europa", EuropaSevenDown(land), HoldBikeOut(EuropaLayout.BikeDown, 0f));
            // she walks to the bike; insert: her hands settle into the fairing's recessed grips
            yield return WalkSeven(EuropaLayout.BikeDown - Bike.transform.right * 1.05f, 6f);
            Seven.Lock(true);
            Bike.Mount(); FollowCamera();
            // QF26 (2): the insert from its own camera (0.18.2's Shoot came right after Mount, and the riding camera took the frame
            // back: the capture was a white wall of hull and haze)
            yield return Wait(0.8f);
            { var g = Bike.GripL.position; ImageGate.Expect(Bike.transform, "her hands in the grips", 0f, "e04_");
              if (Shots && Cap != null) yield return Cap.ShotFrom("e04_insert_hands_in_the_grips", g - Bike.transform.right * 0.9f + Vector3.up * 0.35f + Bike.transform.forward * 0.5f, g, 32f); }
            Shoot(Bike.transform.position + Bike.transform.forward * 4.5f + Bike.transform.right * 2.5f + Vector3.up * 1.2f, Bike.transform.position + Vector3.up * 1f, 46f, 0.6f);
            yield return Say("EUR_02");
            Complete("EUR_02");
            yield return Cutscene(false);
            // gameplay: a gentle passage down through the ice into the water - teach steering, ascent, descent, braking
            Objective("Dive through the passage in the ice");
            StartCoroutine(TeachSwim());
            StartCoroutine(IceLinkLine());                     // QF69 8: under the ice Panther only hears her
            MusicSystem.Play("europa_underwater", 4f);
            yield return RideRoute(EuropaLayout.Dive, "the ice passage", 6f);
            Teach();
            Log($"dive done: bike at {Bike.transform.position} (under water: {Bike.transform.position.y < EuropaLayout.WaterY})");
        }
        /// <summary>QF69 (8): once the bike is under the water, Panther says the link is down to her voice (EUR_02_P1) - once.</summary>
        IEnumerator IceLinkLine()
        {
            float t0 = Time.time;
            while (Bike != null && Bike.transform.position.y > EuropaLayout.WaterY - 1.5f && Time.time - t0 < 40f) yield return null;
            yield return Wait(1.2f);
            Log("PANTHER LINK (QF69 8): under the ice - voice only (EUR_02_P1)");
            yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_02_P1"), false);
        }
        /// <summary>QF69 (18): the arrival's first half - 7 down the beam onto the shelf, the helmet seal check.</summary>
        IEnumerator EuropaSevenDown(Vector3 land)
        {
            Shoot(land + new Vector3(10f, 2.2f, 9f), land + new Vector3(0f, 2.2f, 0f), 46f, 0.01f);
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            Seven.gameObject.SetActive(true); Seven.Lock(true); Seven.BeginFloat();
            _helmetForced = true;
            bool s2 = false;
            if (SaucerBeam != null) yield return SaucerBeam.Lower(Seven.transform, 3.4f, Vector3.forward, t => { if (!s2 && t > 0.5f) { s2 = true; StartCoroutine(Shot("e02_beam_7_helmet")); } });
            Seven.EndFloat(); Seven.Place(EuropaLayout.SevenDown, Vector3.forward); Seven.Lock(true);
            if (SaucerBeam != null) StartCoroutine(SaucerBeam.Open(false));
            // insert: the helmet seal check - a soft tone
            var head = Seven.Bone(HumanBodyBones.Head);
            if (head != null) Shoot(head.position + Seven.transform.forward * 0.85f + Seven.transform.right * 0.35f, head.position, 30f, 0.01f);
            yield return Wait(0.6f);
            AudioKit.Play("europa_seal_tone", null, 0.6f);
            if (Helmet != null) Helmet.Pulse();
            yield return Shot("e03_insert_helmet_seal");
            yield return Wait(0.6f);
        }
        // ---- QF13 (5): the bike hold (Saucer prefab, SaucerHold) - the same opening, glide and close as Venus B01 / B07
        void ShowBike(bool on)
        {
            foreach (var r in Bike.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var l in Bike.GetComponentsInChildren<Light>(true)) l.enabled = on;
        }
        bool _holdShot;
        IEnumerator HoldBikeOut(Vector3 settle, float settleYaw)
        {
            if (Hold == null) { Bike.gameObject.SetActive(true); Bike.Place(settle, settleYaw); yield break; }
            var dir = Hold.Dir; var tan = Vector3.Cross(Vector3.up, dir); var mouth = Hold.Mouth;
            float yawOut = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, bottomIn = Hold.transform.position.y + Hold.BottomIn;
            Bike.gameObject.SetActive(true); ShowBike(false);
            Bike.Glide(Hold.Inside, yawOut, bottomIn);
            var camAt = mouth + dir * 6.2f + tan * 2.6f - Vector3.up * 0.3f;
            Shoot(camAt, mouth - Vector3.up * 0.1f, 42f, 0.01f);
            yield return Wait(1.0f);
            if (Saucer != null) ImageGate.Expect(Saucer, "the saucer's seamless hull", 0f, "qf13_05a");   // QF26 (2)
            yield return Shot("qf13_05a_europa_hull_seamless");
            yield return Hold.Open(null, s =>
            {
                if (s > 0.02f) ShowBike(true);     // QF14 (3): the room behind the panel - the bike sits in its cradles
                if (!_holdShot && s > 0.5f) { _holdShot = true; if (Saucer != null) ImageGate.Expect(Saucer, "the hold opening in the hull", 0f, "qf13_05b"); StartCoroutine(Shot("qf13_05b_europa_hold_opening_player_view")); }
            });
            ShowBike(true);
            ImageGate.Expect(Bike.transform, "the bike in the open hold", 0f, "qf13_05c");   // QF26 (2)
            yield return Shot("qf13_05c_europa_hold_open_bike_inside");
            if (Cap != null)          // QF14 (3): the bay straight on (the reference's view)
            {
                var axis = Hold.transform.position + Vector3.up * (SaucerBeam.ShipBelly + 0.72f);
                ImageGate.Expect(Bike.transform, "the bike in its cradles in the bay", 0f, "bay_straight");   // QF26 (2)
                yield return Cap.ShotFrom("qf14_03_europa_bay_straight_on", axis + dir * 7.2f, axis + dir * 2.0f, 30f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.8f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Bike.Glide(Vector3.Lerp(Hold.Inside, Hold.Outside, u), yawOut, bottomIn);
                Cam.Shot(camAt + dir * 1.5f * u, Bike.transform.position + Vector3.up * (bottomIn - Bike.transform.position.y + 0.4f), 0.8f, false, 42f);
                if (t > 0.6f && t - Time.deltaTime / 2.8f <= 0.6f) { ImageGate.Expect(Bike.transform, "the bike gliding out", 0f, "qf13_05d"); StartCoroutine(Shot("qf13_05d_europa_bike_glides_out_of_the_hold")); }
                yield return null;
            }
            StartCoroutine(CloseHoldLater(1.2f));
            float settleBottom = settle.y + Bike.HoverHeight - 0.12f; var outAt = Hold.Outside;
            Shoot((outAt + settle) * 0.5f + Vector3.Cross(Vector3.up, Flat(settle - outAt).normalized) * -7.5f + Vector3.up * 1.6f, (outAt + settle) * 0.5f + Vector3.up * 0.6f, 48f, 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.0f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Bike.Glide(Vector3.Lerp(outAt, settle, u), Mathf.LerpAngle(yawOut, settleYaw, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.2f))), Mathf.Lerp(bottomIn, settleBottom, u * u));
                yield return null;
            }
            Bike.EndGlide(); Bike.Place(settle, settleYaw);
            while (Hold.IsOpen) yield return null;
            if (Saucer != null) ImageGate.Expect(Saucer, "the hull seamless again", 0f, "qf13_05e");   // QF26 (2)
            yield return Shot("qf13_05e_europa_bike_out_hull_seamless_again");
            Log("QF13 (5): the bike came out of the bike hold and settled on the shelf; the hold closed seamlessly (7 comes down in the beam)");
        }
        IEnumerator CloseHoldLater(float s) { yield return Wait(s); yield return Hold.Close(); }
        IEnumerator HoldBikeIn()
        {
            yield return BikeExit.IntoHold("Europa", Hold, Bike, Cam, ShowBike, "qf45_exit_eur");   // QF45 (9): the one shared exit
        }

        IEnumerator GlideBike(Vector3 to, float seconds)
        {
            var p0 = Bike.transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { Bike.transform.position = Vector3.Lerp(p0, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Bike.Place(to, 0f);
        }
        IEnumerator TeachSwim()
        {
            // QF13 (12): flying controls - the stick steers left / right AND up / down (push forward = dive, pull back = climb)
            Teach((ControlsLegend.Btn.Move, HoverBike.InvertPitch ? "Steer - push up to climb, pull back to dive" : "Steer - push forward to dive, pull back to climb"), (ControlsLegend.Btn.Tk, "Forward"));
            yield return Wait(2.6f); if (Auto) yield return Shot("t_swim_steer_and_pitch"); yield return Wait(4.4f);
            Teach((ControlsLegend.Btn.Block, "Brake"));
            yield return Wait(5f);
            Teach();
        }

        // ------------------------------------------------------------------------------------------ 3: first descent - wonder
        IEnumerator Descent()
        {
            Objective("Explore beneath the ice");
            if (HugeOne != null) { HugeOne.gameObject.SetActive(true); HugeOne.transform.position = EuropaLayout.HugeOnePath0; HugeOne.Loop(new[] { EuropaLayout.HugeOnePath1, EuropaLayout.HugeOnePath0 }, 5.5f); }
            // uninterrupted riding; the lines come as she goes (at or past their place)
            if (Auto) StartCoroutine(AutoSwim(EuropaLayout.Descent, 5f));
            ShowGuide(EuropaLayout.Descent[0]);
            if (Shots)
            {
                // QF13 (9) check: she faces away from the light (as Dan did) - the edge arrow and the "which way" hint
                ChapterCapture.HoldControlShot(1.6f);   // QF30 (gate): the control-back frame is the player's view, not this staged test (the bike turned away)
                float y0 = Bike.transform.eulerAngles.y; Bike.transform.rotation = Quaternion.Euler(0f, y0 + 180f, 0f); Cam.SnapBehind();
                yield return Wait(0.4f);
                var wh = WhichWay(EuropaLayout.Descent[0]); UI.Hint(wh, 3f);
                Log($"guide marker (QF13 9) facing away from the light: marker {UI.MarkerState} at {UI.MarkerScreen}, hint \"{wh}\"");
                ImageGate.Expect(Bike.transform, "7 on the bike, the light behind her", 0f, "qf13_09_light_behind");
                if (Cap != null) yield return Cap.ShotFrom("qf13_09_light_behind_her_edge_arrow", Bike.transform.position - Bike.transform.forward * 2.6f + Bike.transform.right * 1.2f - Vector3.up * 1.0f, Bike.transform.position + Vector3.up * 1.6f, 52f);
                Bike.transform.rotation = Quaternion.Euler(0f, y0, 0f); Cam.SnapBehind();
                yield return Wait(0.3f);
                Log($"guide marker (QF13 9) facing the light: marker {UI.MarkerState}");
                { float cd = Cam.Distance; Cam.Distance = 4.6f; Cam.SnapBehind(); yield return Wait(0.2f); yield return Shot("qf13_09_light_ahead_marker_on_it"); Cam.Distance = cd; Cam.SnapBehind(); }   // QF43: closer (5.3 % edges in the white fog at 7.4 m)
            }
            yield return Until(() => Bike.transform.position.z > EuropaLayout.Descent[0].z - 4f, "into the great chamber", 60f, "Ride on into the great chamber", EuropaLayout.Descent[0], () => PlaceRiding(EuropaLayout.Descent[0]));
            HideGuide();
            Shoot(Bike.transform.position + new Vector3(-6f, 3f, -10f), Bike.transform.position + new Vector3(10f, -6f, 40f), 58f, 1.6f);
            yield return Wait(1.6f);
            yield return Shot("e05_wide_below_the_ice");
            // QF63 (QF62 EUR_03_01-04): the huge Cetacean's pass and its deep call start FIRST and the camera cuts to it; "Oh..." /
            // "They're beneath me." then play over the creature passing below (a declared voice-over), never over an empty shot.
            // Its scale reads as it continues beyond the frame.
            if (HugeOne != null)
            {
                var b = Bike.transform.position;
                HugeOne.transform.position = b + Bike.transform.right * -60f + Vector3.down * 16f + Bike.transform.forward * 8f;
                HugeOne.transform.rotation = Quaternion.LookRotation(Bike.transform.right);
                HugeOne.GlideTo(b + Bike.transform.right * 70f + Vector3.down * 15f + Bike.transform.forward * 10f, 9f);   // QF63: 9 s (was 6.5) - in view through the four lines
                // QF63 (gate): the held framing is picked like the gate measures it (ViewPick), aimed where the creature passes at
                // mid-line - the old fixed spot 19 m above it gave one flat fog tone (range 0.23-0.27 < 0.30).
                var mid = b + Bike.transform.right * 5f + Vector3.down * 15.5f + Bike.transform.forward * 9f;
                var fw = Bike.transform.forward; var rt = Bike.transform.right;
                var cands = ViewPick.Ring(mid, new[] { -fw + rt * 0.5f, -fw, -fw - rt * 0.5f, -rt, rt, fw }, new[] { 11f, 14f, 8f, 18f }, new[] { 6f, 9f, 3f, 12f });
                cands.Insert(0, b + fw * -6f + Vector3.up * 3.5f + rt * 4f);   // the old spot, kept if it passes
                ViewPick.Pick(Camera.main, cands, mid, 60f, out var camAt, out var howPick);
                Log($"e06 (QF63 gate): framing {howPick}");
                Shoot(camAt, mid, 60f, 1.0f);
                HugeOne.Call("europa_call_deep", 0.9f, 500f);
                yield return Wait(1.2f);
                bool said = false;
                IEnumerator Lines() { yield return DialogueFraming.Over("the huge Cetacean passing beneath the bike (QF63, QF62 EUR_03)", Say("EUR_03", 1, 4)); said = true; }   // Oh... / What is it? / They're beneath me. / Who?
                StartCoroutine(Lines());
                yield return Wait(3.3f);
                yield return Shot("e06_the_huge_one_beneath_the_bike");
                Log($"the huge Cetacean passes beneath the bike: {Vector3.Distance(HugeOne.transform.position, Bike.transform.position):0} m away, length 26 m vs the 3 m bike (QF63: EUR_03_01-04 over it)");
                yield return new WaitUntil(() => said);
            }
            else { FollowCamera(); yield return Say("EUR_03", 1, 4); }
            yield return Say("EUR_03", 5, 5);                   // I think it's who we came to meet.
            if (HugeOne != null) HugeOne.Call("europa_call_deep", 1f, 600f);
            yield return Wait(1.5f);
            StartCoroutine(StopBike(1.2f));
            yield return Say("EUR_03", 6, 8);                   // Did you hear that? / Through your connection. A little. / I wish you could see this.
            yield return PantherWarmAndDry();                   // QF45 (1): I'm sure it's lovely. I'm also sure it's wet. ...
            if (HugeOne != null) HugeOne.Loop(new[] { EuropaLayout.HugeOnePath1 + Vector3.down * 20f, EuropaLayout.HugeOnePath0 + Vector3.down * 20f }, 4f);
            FollowCamera();
            Complete("EUR_03");
            // let the next stretch remain quiet
            Log("descent: a quiet stretch after Panther's answer (no lines)");
            Objective("Follow the lights down toward the settlement");
            yield return RideRoute(new[] { EuropaLayout.Descent[2], EuropaLayout.Descent[3] }, "the quiet stretch", 8f);
        }

        // ------------------------------------------------------------------------------------------ 4-5: the settlement, the keeper, the race
        IEnumerator Settlement()
        {
            Objective("Follow the guide to the settlement");
            // the guide accompanies the bike (chirps, swims alongside) toward the inhabited structures
            if (Guide != null)
            {
                Guide.transform.position = Bike.transform.position + Bike.transform.forward * 12f + Bike.transform.right * 4f;
                Guide.Follow(Bike.transform, new Vector3(3.2f, 0.6f, 4f), 9f);
                Guide.Call("europa_dolphin_chirp", 0.8f, 60f);
                StartCoroutine(GuideChirps());
            }
            yield return Wait(0.5f);
            if (Shots) { Shoot(Bike.transform.position + Bike.transform.right * 7f + Vector3.up * 1.5f + Bike.transform.forward * 4f, Bike.transform.position + Bike.transform.forward * 2f, 50f, 0.6f); yield return Wait(0.8f); yield return Shot("e07_the_guide_alongside"); FollowCamera(); }
            yield return RideRoute(EuropaLayout.ToSettlement, "to the settlement", 8f);
            yield return RideRoute(new[] { EuropaLayout.Receiving }, "the receiving platform", 5f);
            yield return StopBike();
            // the meeting space: she stops at the receiving platform (helmet on), the guide turns beside her, the keeper
            yield return Cutscene(true);
            if (Guide != null) { Guide.GlideTo(EuropaLayout.Receiving + new Vector3(3f, 1f, 2.5f), 3f); }
            // QF45 (2): the keeper comes round to face her; its face and hers in every shot
            var mid = (Bike.transform.position + EuropaLayout.KeeperAt) * 0.5f;
            Shoot(mid + new Vector3(-22f, 6f, -14f), mid + Vector3.up * 2f, 54f, 0.01f);
            StartCoroutine(StageKeeper(EuropaLayout.KeeperAt - Bike.transform.position, false));
            yield return Wait(1.6f);
            yield return Shot("e08_wide_meeting_space_keeper");
            for (float t = 0f; t < 5f && Keeper != null && (Keeper.MarkError > 2.5f || Keeper.FacingError > 30f); t += Time.deltaTime) yield return null;
            yield return TalkWithKeeper("EUR_04", "qf45_02",
                (1, "two"),                 // You followed the old approach.
                (2, "her"),                 // The Elarim gave us the location.
                (3, "keeper"),              // Then someone still remembers the route.
                (4, "her"),                 // We're looking for your temple.
                (5, "keeper"),              // And you have brought other histories with you.
                (6, "close"));              // I'm trying to understand them.
            KeeperFrame("two");
            // a distant mechanical pulse interrupts the water; the keeper becomes still
            AudioKit.Play("europa_extraction_pulse", null, 0.9f);
            CameraShake.Quake(0.6f, 0.4f);
            yield return Wait(1.0f);
            yield return TalkWithKeeper("EUR_04", "qf45_02", (7, "her"), (8, "keeper"));   // What was that? / Something that does not belong here.
            Complete("EUR_04");
            yield return Cutscene(false);
            // section 5: before the mission advances - explore the settlement, or the optional race
            yield return ExploreAndRace();
            Complete("EUR_05");
        }
        IEnumerator GuideChirps() { for (int i = 0; i < 6 && Guide != null; i++) { yield return Wait(UnityEngine.Random.Range(5f, 9f)); Guide.Call("europa_dolphin_chirp", 0.6f, 60f); } }

        // QF14 (4): the race can be run again - "Race again" right after a finish (X), and the registration arch stays open
        // for another race any time she is free in the settlement (it re-arms once she has ridden 12 m away from it). The
        // best place and the best time are kept (EuropaState).
        bool _racing, _raceArmed = true, _raceAgain, _raceIntroDone; int _races;
        IEnumerator ExploreAndRace()
        {
            Objective("Explore the settlement - the race arch is open - then return to the keeper");
            UI.Hint("Optional: ride through the registration arch to race. Return to the keeper (X) when you are ready.", 7f);
            bool toKeeper = false, raceNow = false;
            float since = Time.time;
            ShowGuide(EuropaLayout.KeeperAt + new Vector3(-6f, -2f, -6f));
            IEnumerator Watch()
            {
                while (!toKeeper)
                {
                    if (_racing) { yield return null; continue; }          // the race owns the prompt while it runs
                    bool nearK = Vector3.Distance(Bike.transform.position, EuropaLayout.KeeperAt) < 12f && Time.time - since > 3f;
                    SetPrompt(nearK ? "Talk to the keeper" : null);
                    if (nearK && (Input.Interact.WasPressedThisFrame())) toKeeper = true;
                    float dArch = Vector3.Distance(Bike.transform.position, EuropaLayout.RaceRegistration);
                    if (dArch > 12f) _raceArmed = true;
                    if (_raceArmed && RaceRegistration != null && dArch < 6f) { raceNow = true; _raceArmed = false; }
                    yield return null;
                }
                SetPrompt(null);
            }
            StartCoroutine(Watch());
            int autoRaces = DemoBoot.EuropaRace ? 2 : 0;
            if (Auto && DemoBoot.EuropaRace) { StartCoroutine(AutoSwim(new[] { EuropaLayout.RaceRegistration }, 3f)); }
            else if (Auto) toKeeper = true;
            while (!toKeeper)
            {
                if (raceNow)
                {
                    raceNow = false;
                    do { _raceAgain = false; yield return Race(); } while (_raceAgain);
                    since = Time.time;
                    if (Auto && _races >= autoRaces) toKeeper = true;
                }
                if (!Auto && Time.time - since > SkipAfter * 2f) { Log("explore: long enough - the keeper calls her back"); toKeeper = true; }
                yield return null;
            }
            HideGuide();
            Log($"settlement: back to the keeper (race {(EuropaState.RaceEntered ? "entered " + _races + "x, best place " + EuropaState.RaceBest + ", best time " + EuropaState.RaceBestTime.ToString("0.0") + " s" : "not entered - optional")})");
        }

        // ---- the optional race (section 5): rings through carved arches, under ice shelves, round the pillars; three rivals
        IEnumerator Race()
        {
            _racing = true; _races++;
            yield return StopBike(1f);
            var start = EuropaLayout.RaceRegistration;
            var g0 = EuropaLayout.RaceGates[0];
            var sf = Flat(g0 - start);
            float startYaw = Quaternion.LookRotation(sf.sqrMagnitude > 0.01f ? sf : Vector3.forward).eulerAngles.y;
            if (!_raceIntroDone)
            {
                _raceIntroDone = true;
                yield return Cutscene(true);
                Shoot(EuropaLayout.RaceRegistration + new Vector3(8f, 3f, -6f), EuropaLayout.RaceRegistration + Vector3.up * 1f, 48f, 0.01f);
                yield return Say("EUR_05R");
                yield return Shot("e09_race_registration");
                yield return Cutscene(false);
            }
            else
            {
                // another race: a quick white fade back to the arch, facing the first ring
                yield return UI.Fade(1f, 0.35f, 1f);
                Bike.Place(start, startYaw); Cam.SnapBehind();
                yield return null;
                yield return UI.Fade(0f, 0.45f, 1f);
            }
            Objective("Race: through the rings");
            var rp = new Vector3[Rivals != null ? Rivals.Length : 0]; var rk = new int[rp.Length]; var rs = new float[] { 19f, 21.5f, 23.5f };   // QF13 (13): retuned for the 25 m/s bike (a close race, beatable flat out)
            for (int i = 0; i < rp.Length; i++) { rp[i] = start + new Vector3(2f + i * 2f, 0.5f * i, -2f); if (Rivals[i] != null) { Rivals[i].gameObject.SetActive(true); Rivals[i].position = rp[i]; } }
            int gate = 0; bool overtook = false; int behind0 = -1;
            // QF14 (5): the race camera - behind the bike, it follows her steering and never swings or cuts on its own; at
            // the start and after every ring it turns smoothly toward the next ring for a moment
            Cam.RaceMode = true; Cam.RaceAim = g0; Cam.RaceAimUntil = Time.time + 3.5f;
            if (Auto) StartCoroutine(AutoSwim(EuropaLayout.RaceGates, 5f));
            UI.Hint("3 . 2 . 1", 1.5f); yield return Wait(1.5f);
            float t0 = Time.time;
            if (_races == 1) StartCoroutine(RaceCameraShots());
            int swings0 = ChapterCamera.Swings, cuts0 = ChapterCamera.Cuts;
            while (gate < EuropaLayout.RaceGates.Length && Time.time - t0 < 150f)
            {
                var g = EuropaLayout.RaceGates[gate];
                ShowGuide(g);
                if (Vector3.Distance(Bike.transform.position, g) < 6f)
                {
                    gate++; AudioKit.Play("energy_point", g, 0.5f);
                    if (gate < EuropaLayout.RaceGates.Length) { Cam.RaceAim = EuropaLayout.RaceGates[gate]; Cam.RaceAimUntil = Time.time + 2.2f; RaceRingPassed?.Invoke(gate); }
                    continue;
                }
                // the rivals fly the same line at their own pace
                int ahead = 0;
                for (int i = 0; i < rp.Length; i++)
                {
                    if (Rivals[i] == null || rk[i] >= EuropaLayout.RaceGates.Length) { if (rk[i] >= EuropaLayout.RaceGates.Length) ahead++; continue; }
                    var tg = EuropaLayout.RaceGates[rk[i]]; var d = tg - rp[i];
                    if (d.magnitude < 3f) rk[i]++;
                    rp[i] += d.normalized * Mathf.Min(d.magnitude, rs[i % rs.Length] * Time.deltaTime);
                    Rivals[i].position = rp[i]; if (d.sqrMagnitude > 0.01f) Rivals[i].rotation = Quaternion.LookRotation(d);
                    if (rk[i] > gate || (rk[i] == gate && d.magnitude < Vector3.Distance(Bike.transform.position, tg))) ahead++;
                }
                if (behind0 < 0) behind0 = ahead;
                if (!overtook && behind0 > 0 && ahead < behind0 && gate >= 2) { overtook = true; StartCoroutine(Say("EUR_05O")); StartCoroutine(Shot("e10_race_clean_overtake")); }
                if (gate == 3 && Shots && !_raceShot) { _raceShot = true; StartCoroutine(Shot("e10b_race_round_the_pillars")); }
                yield return null;
            }
            Cam.RaceMode = false; Cam.RaceAim = null;
            HideGuide();
            float time = Time.time - t0;
            int place = 1; for (int i = 0; i < rk.Length; i++) if (rk[i] >= EuropaLayout.RaceGates.Length) place++;
            bool finished = gate >= EuropaLayout.RaceGates.Length;
            if (!finished) place = rp.Length + 1;
            EuropaState.RaceResult(place);
            bool best = finished && EuropaState.RaceTime(time);
            Log($"race {_races} (optional): finished place {place} of {rp.Length + 1} in {time:0.0}s{(best ? " (new best time)" : "")}, gates {gate}/{EuropaLayout.RaceGates.Length}, overtake {(overtook ? "yes" : "no")}, camera swings / cuts during the race {ChapterCamera.Swings - swings0} / {ChapterCamera.Cuts - cuts0} (QF14 5: must be 0 / 0)");
            yield return StopBike(1.5f);
            UI.Hint(finished ? $"Place {place} of {rp.Length + 1}  -  {time:0.0} s" + (best ? "  (best time)" : $"  (best {EuropaState.RaceBestTime:0.0} s)") : "Out of time", 5f);
            if (_races == 1) yield return Say(place == 1 ? "EUR_05W" : "EUR_05L");
            AudioKit.Play("europa_extraction_pulse", null, 0.8f);                // a distant extraction pulse again; the mood settles
            for (int i = 0; i < rp.Length; i++) if (Rivals[i] != null) Rivals[i].gameObject.SetActive(false);
            Objective("Return to the keeper - or race again at the arch");
            // "Race again" right here: X within 8 s (or until she rides 20 m on)
            var at = Bike.transform.position;
            SetPrompt("Race again");
            if (Shots && _races == 1) StartCoroutine(Shot("qf14_04_race_again_offer"));
            for (float t = 0f; t < 8f && Vector3.Distance(Bike.transform.position, at) < 20f; t += Time.deltaTime)
            {
                if (Input.Interact.WasPressedThisFrame() || (Auto && DemoBoot.EuropaRace && _races == 1 && t > 1.5f)) { _raceAgain = true; break; }
                yield return null;
            }
            SetPrompt(null);
            if (_raceAgain) Log("race: Race again (X)");
            _racing = false;
        }
        /// <summary>QF14 (5) check: called with the next ring's index each time she passes one.</summary>
        public event Action<int> RaceRingPassed;
        IEnumerator RaceCameraShots()
        {
            // the race camera through 3 rings: captures 0.3, 1.2 and 2.4 s after each of the first three rings
            if (!Shots) yield break;
            void On(int g) { if (g <= 3) StartCoroutine(Seq(g)); }
            IEnumerator Seq(int g)
            {
                float last = 0f;
                foreach (var at in new[] { 0.3f, 1.2f, 2.4f }) { yield return Wait(at - last); last = at; yield return Shot($"qf14_05_race_ring{g}_{at:0.0}s".Replace('.', '_')); }
            }
            RaceRingPassed += On;
            while (_racing) yield return null;
            RaceRingPassed -= On;
        }
        bool _raceShot;
    }
}
