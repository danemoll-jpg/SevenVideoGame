using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (15): a boss at the end of his fight is moved only by something on screen. From the moment it is over until the
    /// director says so, his step every frame: more than 0.5 m in one frame = a jump = FAIL. `BOSS END MOVE (QF45 15)`.</summary>
    public static class BossEndMove
    {
        static string _id; static Transform _t, _body; static Vector3 _last, _first; static float _worst, _t0, _at, _secs = 20f, _prev, _top; static int _jumps; static string _jumpAt = "-"; static int _frames; static bool _on;
        public static int Checked, Failed; static readonly List<string> _bad = new List<string>();
        public static void Begin(string id, Transform boss, float seconds = 20f)
        {
            if (_on && _id == id) return;
            if (_on) End();
            if (boss == null) return;
            _id = id; _t = boss; var an = boss.GetComponentInChildren<Animator>(); _body = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null; if (_body == null) _body = boss;
            _first = _last = _body.position; _worst = 0f; _frames = 0; _on = true; _t0 = Time.time; _secs = seconds; _prev = 0f; _jumps = 0; _jumpAt = "-"; _top = 0f;
        }
        public static void Tick()
        {
            if (!_on || _body == null || !_body.gameObject.activeInHierarchy) { if (_on && _body == null) _on = false; return; }
            float d = (_body.position - _last).magnitude; _frames++; if (d > _worst) { _worst = d; _at = Time.time - _t0; }
            // a JUMP is a step out of nowhere (more than 0.5 m and more than twice the frame before it) or faster than anything here
            // can move (30 m/s = 0.5 m in a 60 fps frame); a check run's frame is 0.04 s long, so a fast but smooth flight or shove
            // covers more than 0.5 m in it - that is motion on screen, not a jump
            if (d > 0.5f && (d > 2f * _prev + 0.1f || d / Mathf.Max(0.001f, Time.deltaTime) > 30f)) { _jumps++; if (_jumps == 1) _jumpAt = $"{d:0.00} m at {Time.time - _t0:0.0} s (the frame before {_prev:0.00} m, {d / Mathf.Max(0.001f, Time.deltaTime):0} m/s)"; }
            _top = Mathf.Max(_top, d / Mathf.Max(0.001f, Time.deltaTime)); _prev = d;
            _last = _body.position;
            if (Time.time - _t0 > _secs) End();
        }
        public static void End()
        {
            if (!_on) return; _on = false; Checked++;
            bool ok = _jumps == 0; if (!ok) { Failed++; _bad.Add(_id); }
            QF45Watch.Log($"BOSS END MOVE (QF45 15) {_id}: {_frames} frames over {Time.time - _t0:0.0} s after the fight, his body's largest step in one frame {_worst:0.00} m (at {_at:0.0} s), top speed {_top:0} m/s, jumps {_jumps} (must be 0{(_jumps > 0 ? "; first " + _jumpAt : "")}), {(_last - _first).magnitude:0.0} m in all - {(ok ? "PASS" : "FAIL")}");
        }
        public static string Summary() => $"BOSS END MOVE (QF45 15) SUMMARY: {Checked} boss ending(s) checked, jumps in {Failed} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }

    /// <summary>QF45 (16): a fight line that points at something ("the clamp beside you", "the glowing couplings") plays only when
    /// the thing is there, lit, and on screen - or the marker shows where it is. `LINE TARGET VISIBLE (QF45 16)`.</summary>
    public static class LineTarget
    {
        public static int Checked, Failed; static readonly List<string> _bad = new List<string>();
        public static void Check(string line, string what, Transform target, bool lit) => Check(line, what, target != null && target.gameObject.activeInHierarchy ? target.position : (Vector3?)null, lit);
        public static void Check(string line, string what, Vector3? target, bool lit)
        {
            Checked++;
            bool there = target.HasValue; var at = target ?? Vector3.zero; string where = "not in the scene"; bool seen = false;
            if (there)
            {
                var cam = Camera.main; var v = cam != null ? cam.WorldToViewportPoint(at) : Vector3.zero;
                bool inFrame = v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f; bool clear = cam != null && ChapterCamera.ClearLine(cam.transform.position, at);
                bool marked = ChapterUI.Live != null && !string.IsNullOrEmpty(ChapterUI.Live.MarkerState) && ChapterUI.Live.MarkerState != "none" && ChapterUI.Live.MarkerState != "off";
                seen = inFrame && clear || marked;
                where = $"{(inFrame ? "in frame" : "off screen")}{(clear ? "" : ", something in front of it")}, marker {(ChapterUI.Live != null ? ChapterUI.Live.MarkerState : "none")}, {(cam != null ? Vector3.Distance(cam.transform.position, at) : 0f):0.0} m";
            }
            bool ok = there && lit && seen; if (!ok) { Failed++; _bad.Add(line); }
            QF45Watch.Log($"LINE TARGET VISIBLE (QF45 16) {line}: {what} - exists {(there ? "yes" : "NO")}, lit {(lit ? "yes" : "NO")}, {where} - {(ok ? "PASS" : "FAIL")}");
        }
        public static string Summary() => $"LINE TARGET VISIBLE (QF45 16) SUMMARY: {Checked} pointing line(s) checked, failed {Failed} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }

    /// <summary>
    /// QF45's checks in every check run (created with the capture object):
    ///  - DIALOGUE CAMERA (8): while a line plays in a shot, every frame - the camera is never inside a body (Cetaceans by their
    ///    mesh, people by feet to head), never inside geometry, never outside the director's playable volume;
    ///  - VANISH (7): a character in full view never disappears (or jumps) while the camera holds the same shot;
    ///  - SCREEN MOUNT (5): every <see cref="MountedScreen"/> has something right behind it and stands clear of the walking space;
    ///  - BOSS END MOVE (15), LINE TARGET VISIBLE (16), CLIMB CLEARANCE (12, <see cref="ClimbClearance"/>), KEEPER FACING (2).
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class QF45Watch : MonoBehaviour
    {
        public static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        // ---- dialogue camera
        static int _frames, _body, _geo, _vol; static readonly SortedDictionary<string, string> _bad = new SortedDictionary<string, string>();
        static int _vanish; static readonly List<string> _vanished = new List<string>();
        static int _screens, _screensBad;
        DialoguePlayer _dlg; float _find; UnityEngine.SceneManagement.Scene _scene; float _sceneAt; bool _screensDone;
        Vector3 _camP, _camF; float _camFov;
        class Seen { public Transform T, Body; public Vector3 P; public bool InView; }
        readonly List<Seen> _people = new List<Seen>(); float _peopleAt;

        void Awake() { if (GetComponent<QF46Probe>() == null) gameObject.AddComponent<QF46Probe>(); }      // QF46: the newer checks run beside this one
        void LateUpdate()
        {
            BossEndMove.Tick();
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc != _scene) { _scene = sc; _sceneAt = Time.time; _screensDone = false; _people.Clear(); _dlg = null; _peopleAt = 0f; }
            if (!_screensDone && Time.time - _sceneAt > 2.5f) { _screensDone = true; Screens(); }
            var cam = Camera.main; if (cam == null) return;
            bool dark = ChapterUI.Live != null && ChapterUI.Live.FadeAlpha > 0.6f;
            if (_dlg == null && Time.unscaledTime > _find) { _find = Time.unscaledTime + 1f; _dlg = FindAnyObjectByType<DialoguePlayer>(); }
            var cc = cam.GetComponent<ChapterCamera>(); var p = cam.transform.position;
            bool aboardCut = AboardCut.I != null && AboardCut.I.Showing;
            if (_dlg != null && _dlg.Current != null && cc != null && cc.InShot && !dark && !aboardCut)
            {
                DialogueFraming.CatTick(_dlg.Current, cam);                  // QF48 (19)
                _frames++; string why = null;
                if (DialogueFraming.BodyAt(p, 0f, out var who)) { _body++; why = "inside " + who; }
                else if (DialogueFraming.Volume != null && !DialogueFraming.Volume(p)) { _vol++; why = "outside the playable volume"; }
                else if (_frames % 5 == 0 && RideProbe.Overlap(p, 0.04f, null, null, true, out var g)) { _geo++; why = "inside geometry: " + g; }
                if (why != null && !_bad.ContainsKey(_dlg.Current.Id) && _bad.Count < 40) { _bad[_dlg.Current.Id] = why; Log($"DIALOGUE CAMERA (QF45 8) {_dlg.Current.Id}: the camera at {p} is {why}"); }
            }
            Vanish(cam, dark || aboardCut);
        }

        void Vanish(Camera cam, bool skip)
        {
            var t = cam.transform;
            bool held = (t.position - _camP).magnitude < 0.6f && Vector3.Angle(t.forward, _camF) < 6f && Mathf.Abs(cam.fieldOfView - _camFov) < 3f;
            _camP = t.position; _camF = t.forward; _camFov = cam.fieldOfView;
            if (Time.time > _peopleAt)
            {
                _peopleAt = Time.time + 1.5f;
                foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.isHuman && a.GetComponent<ChapterSeven>() == null) Add(a.transform, a.GetBoneTransform(HumanBodyBones.Hips));
                foreach (var c in Cetacean.All) Add(c.transform, null);
                foreach (var b in FindObjectsByType<TunnelerBody>(FindObjectsSortMode.None)) Add(b.transform, b.Chest);
                foreach (var r in FindObjectsByType<RatwingRig>(FindObjectsSortMode.None)) Add(r.transform, r.ChestBone);
                _people.RemoveAll(x => x.T == null);
            }
            foreach (var s in _people)
            {
                if (s.T == null) continue;
                bool on = s.T.gameObject.activeInHierarchy; var at = s.Body != null ? s.Body.position : s.T.position;
                if (s.InView && held && !skip)
                {
                    bool gone = !on, jumped = on && (at - s.P).magnitude > 1.5f && !(BossFight.Active != null && !BossFight.Active.Over && (BossFight.Active.transform == s.T || s.T.IsChildOf(BossFight.Active.transform) || BossFight.Active.transform.IsChildOf(s.T)));      // (a boss's own telegraphed lunge is that fast)
                    if ((gone || jumped) && Clear(t.position, s.P))
                    {
                        _vanish++; if (_vanished.Count < 25) _vanished.Add(s.T.name);
                        Log($"VANISH (QF45 7) {_scene.name}: '{s.T.name}' {(gone ? "disappeared" : $"jumped {(at - s.P).magnitude:0.0} m")} in full view at {s.P} ({Vector3.Distance(t.position, s.P):0.0} m from a held camera)");
                    }
                }
                s.P = at; s.InView = false;
                if (on) { var v = cam.WorldToViewportPoint(at); s.InView = v.z > 0.3f && v.z < 45f && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.97f && Drawn(s.T); }
            }
        }
        static bool Drawn(Transform t) { var r = t.GetComponentInChildren<SkinnedMeshRenderer>(); return r == null || r.enabled && !r.forceRenderingOff; }
        static bool Clear(Vector3 a, Vector3 b) => ChapterCamera.ClearLine(a, b + Vector3.up * 0.4f);
        void Add(Transform t, Transform body) { foreach (var s in _people) if (s.T == t) return; _people.Add(new Seen { T = t, Body = body, P = body != null ? body.position : t.position }); }

        void Screens()
        {
            foreach (var m in FindObjectsByType<MountedScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mf = m.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds; var fr = m.transform.TransformDirection(m.Front).normalized; int backed = 0, n = 0;
                foreach (var (x, y) in new[] { (0f, 0f), (-0.8f, -0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (0.8f, 0.8f) })
                {
                    n++; var local = b.center + (Mathf.Abs(m.Front.z) > 0.5f ? new Vector3(b.extents.x * x, b.extents.y * y, 0f) : new Vector3(0f, b.extents.y * y, b.extents.z * x));
                    var w = m.transform.TransformPoint(local) + fr * 0.12f;
                    bool hit = Physics.Raycast(w, -fr, m.Behind + 0.3f, ~0, QueryTriggerInteraction.Ignore);
                    if (!hit && CameraOccluders.Ready) hit = CameraOccluders.Raycast(w, -fr, m.Behind + 0.3f, out _, CameraOccluders.AllMask);
                    // (the saucer has no occluder set: what is drawn right behind it - another mesh's bounds round the point behind the screen)
                    if (!hit && !CameraOccluders.Ready) { var back = w - fr * 0.2f; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (r.transform == m.transform || r.bounds.size.magnitude > 6f) continue; if (r.bounds.Contains(back)) { hit = true; break; } } }
                    if (hit) backed++;
                }
                // the walking space: nothing of it over walkable floor more than 0.7 m out from its mount, below head height
                var c = m.transform.TransformPoint(b.center); var size = Vector3.Scale(b.size, m.transform.lossyScale); float bottom = c.y - size.y * 0.5f;
                var ahead = c - fr * 0.9f; bool behindWalk = false;
                foreach (var z in Ground.Zones) if (z.Contains(ahead.x, ahead.z) && z.Contains(c.x, c.z)) { float h = z.HeightAt(c.x, c.z); if (bottom - h < 2.1f && c.y > h) behindWalk = true; }
                // on its own post in the open: fine only if the floor under its whole width is blocked (nobody can walk through it)
                if (behindWalk && m.Standing) { bool all = true; foreach (float x in new[] { -0.9f, -0.45f, 0f, 0.45f, 0.9f }) { var q = c + Vector3.Cross(Vector3.up, fr) * (size.x * 0.5f * x); bool hit = false; foreach (var o in Ground.Obstacles) if ((new Vector2(q.x, q.z) - o.C).magnitude < o.R) { hit = true; break; } all &= hit; } if (all) behindWalk = false; }
                bool routes = ScreenMountCheck.Routes(m, out var seen);        // QF46 (1): from behind and the sides, along every route past it
                bool ok = backed >= 4 && !behindWalk; _screens++; if (!ok || !routes) _screensBad++;
                Log($"SCREEN MOUNT (QF45 5) {_scene.name}: {m.What} at {c} - backed at {backed} of {n} points{(behindWalk ? ", people walk BEHIND it" : "")}, bottom edge {bottom:0.0} m - {(ok ? "PASS" : "FAIL")}");
                Log($"SCREEN MOUNT (QF46 1) {_scene.name}: {m.What} from behind - {seen} - {(routes ? "PASS" : "FAIL")}");
            }
        }

        public static void Report()
        {
            BossEndMove.End();
            if (_frames > 0) Log($"DIALOGUE CAMERA (QF45 8) SUMMARY: {_frames} frames of lines in shots - the camera inside a body {_body}, inside geometry {_geo}, outside the playable volume {_vol} (all must be 0){(_bad.Count > 0 ? "; lines: " + string.Join(", ", _bad.Keys) : "")}");
            if (EuropaDirector.KeeperLines > 0) Log($"KEEPER FACING (QF45 2) SUMMARY: {EuropaDirector.KeeperLines} keeper lines, its face turned away in {EuropaDirector.KeeperAway} (must be 0)");
            Log($"VANISH (QF45 7) SUMMARY: characters that disappeared or jumped in a held shot {_vanish} (must be 0){(_vanished.Count > 0 ? ": " + string.Join(", ", _vanished) : "")}");
            if (StrokeLog.Any) Log(StrokeLog.Summary());
            if (_screens > 0) Log($"SCREEN MOUNT (QF45 5) SUMMARY: {_screens} screens, not mounted / in the way / seen from behind {_screensBad} (must be 0); {ScreenMountCheck.Summary()}");
            if (BossEndMove.Checked > 0) Log(BossEndMove.Summary());
            if (LineTarget.Checked > 0) Log(LineTarget.Summary());
            if (MachinistRig.LitStuns > 0) Log($"COUPLINGS (QF45 16): a coupling burned in {MachinistRig.LitStuns} stuns, struck {MachinistRig.Struck}x");
            if (ClimbClearance.Frames > 0) Log(ClimbClearance.Summary());
            if (DodgeStats.Count > 0) Log(DodgeStats.Summary());
            BiavehDirector.ReportQF46();
            QF46Probe.Report();
        }
    }
}
