using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// Playthrough take 2 (test code only): the recording's test player plays like a person. Every chapter bot passes the pad state it
    /// sends through <see cref="Shape"/> (on while recording, or with -natural for a test run):
    ///  - running: on foot, with the stick pushed well over, LB (run) is held - never while sneaking or crouched;
    ///  - facing: on foot, the right stick turns the camera smoothly toward where she is going, so the view follows behind / over her
    ///    shoulder in her direction of travel (no walking sideways or backwards across the screen); the pitch eases back to the
    ///    camera's own default. A bot that turns the camera itself (a right stick of its own) is left alone. Riding, fights (the fight
    ///    camera frames both) and cutscenes are left alone too.
    /// It also watches for idling: control with her standing still for over 3 s and nothing going on (no line, no fight) is logged
    /// "NATURAL IDLE" with the place and objective, and each scene ends with a "NATURAL (take 2)" line: time on foot, running %, camera
    /// off her heading %. Writes natural_idle.txt next to the capture log.
    /// </summary>
    public class NaturalPad : MonoBehaviour
    {
        static readonly bool _flag = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-natural") >= 0;
        public static bool On => PlaythroughRecorder.On || _flag;
        static NaturalPad _i;
        const uint LB = 1u << (int)GamepadButton.LeftShoulder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!On || DemoBoot.CaptureDir == null || _i != null) return;
            var g = new GameObject("NaturalPad"); DontDestroyOnLoad(g); _i = g.AddComponent<NaturalPad>();
            SceneManager.sceneLoaded += (sc, m) => { if (_i != null) _i.SceneSummary(sc.name); };
        }

        // ------------------------------------------------------------------------------------------ who she is right now
        static ChapterSeven _s7; static SaucerSeven _ss; static float _findAt;
        static void Find()
        {
            if (Time.unscaledTime < _findAt && (_s7 != null || _ss != null)) return;
            _findAt = Time.unscaledTime + 0.5f;
            _s7 = null; _ss = null;
            foreach (var c in Object.FindObjectsByType<ChapterSeven>(FindObjectsSortMode.None)) if (c.isActiveAndEnabled) { _s7 = c; break; }
            if (_s7 == null) foreach (var c in Object.FindObjectsByType<SaucerSeven>(FindObjectsSortMode.None)) if (c.isActiveAndEnabled) { _ss = c; break; }
        }
        static Transform Her => _s7 != null ? _s7.transform : _ss != null ? _ss.transform : null;
        static bool OnFootFree
        {
            get
            {
                if (PauseMenu.IsOpen) return false;
                if (_s7 != null) return _s7.Current == ChapterSeven.Mode.Free && !_s7.ScriptDriven;
                if (_ss != null) return _ss.Current == SaucerSeven.Mode.Free && !_ss.Frozen;
                return false;
            }
        }
        static bool CameraFree(Camera cam)
        {
            if (cam == null) return false;
            var cc = cam.GetComponent<ChapterCamera>();
            if (cc != null) return cc.isActiveAndEnabled && !cc.InShot && !cc.Glancing && cc.Rig == null && Her != null && cc.Target == Her;
            var sc = cam.GetComponent<SaucerCamera>();
            if (sc != null) return sc.isActiveAndEnabled && !sc.Hold && sc.Current == SaucerCamera.Mode.Walk;
            return false;
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------------------------------ the pad
        static float _sx, _sy, _lastSign = 1f; static int _shapedFrame = -1; static bool _runFrame, _steerFrame;

        /// <summary>The state a bot is about to send, made to play like a person (no change unless <see cref="On"/>).</summary>
        public static GamepadState Shape(GamepadState s)
        {
            s = Unstick(s);                                              // QF75 (4): every test player, recording or not
            if (!On) return s;
            var ls = s.leftStick; float mag = ls.magnitude;
            if (mag < 0.2f) return s;                                   // (another pad's idle state, or a bot standing still)
            Find();
            if (!OnFootFree) return s;
            bool sneak = _s7 != null && (_s7.Sneak || _s7.Crouched);
            if (mag > 0.6f && !sneak) { s.buttons |= LB; _runFrame = true; }
            if (s.rightStick.sqrMagnitude > 0.01f) return s;           // the bot turns the camera itself
            var cam = Camera.main;
            if (!CameraFree(cam)) return s;
            if (_shapedFrame != Time.frameCount)
            {
                _shapedFrame = Time.frameCount;
                float dt = Mathf.Min(Time.deltaTime, 0.1f);
                var f = Flat(cam.transform.forward); if (f.sqrMagnitude < 1e-4f) return s; f.Normalize();
                var r = new Vector3(f.z, 0f, -f.x);
                var dir = (f * ls.y + r * ls.x).normalized;
                float err = Vector3.SignedAngle(f, dir, Vector3.up);
                if (Mathf.Abs(err) > 150f) err = Mathf.Abs(err) * _lastSign;   // straight back: keep turning the way it was going
                else if (Mathf.Abs(err) > 3f) _lastSign = Mathf.Sign(err);
                float want = Mathf.Abs(err) < 4f ? 0f : Mathf.Clamp(err / 55f, -1f, 1f) * 0.75f;
                _sx = Mathf.MoveTowards(_sx, want, dt * 3f);
                float wantY = 0f;
                var cc = cam.GetComponent<ChapterCamera>();
                if (cc != null) { float dp = cc.Pitch - cc.DefaultPitch; if (Mathf.Abs(dp) > 6f) wantY = Mathf.Clamp(dp / 25f, -0.35f, 0.35f); }
                _sy = Mathf.MoveTowards(_sy, wantY, dt * 2f);
                _steerFrame = true;
            }
            s.rightStick = new Vector2(_sx, _sy);
            return s;
        }

        // ------------------------------------------------------------------------------------------ QF75 (4): never run against a thing
        // pushing but not getting anywhere for a moment: let go of the stick (she stands), look where there is room, go round it
        static Vector3 _uLast, _uDir, _uFrom; static float _uSlow, _uHalt, _uGo, _uA, _uTryT; static int _uFrame = -1, _uTries, _uSide = 1;
        static GamepadState Unstick(GamepadState s)
        {
            if ((s.buttons & (1u << (int)GamepadButton.South)) != 0) _uA = Time.time;                // a jump / a climb: pushing at a wall is right
            float mag = s.leftStick.magnitude;
            if (mag < 0.2f) { if (_uFrame != Time.frameCount && Time.time > _uHalt) _uSlow = 0f; return s; }
            Find(); var her = Her; var cam = Camera.main;
            if (her == null || cam == null || !OnFootFree || BossFight.Active != null && !BossFight.Active.Over || Time.time - _uA < 1.2f || _s7 != null && _s7.Crouched) { _uSlow = 0f; _uGo = _uHalt = 0f; _uFrame = -1; return s; }
            var f = Flat(cam.transform.forward); if (f.sqrMagnitude < 1e-4f) return s; f.Normalize(); var r = new Vector3(f.z, 0f, -f.x);
            if (_uFrame != Time.frameCount)
            {
                float dt = Time.deltaTime; bool run = _uFrame >= Time.frameCount - 2;
                if (run && dt > 0f && Time.time >= _uHalt)
                {
                    if (Flat(her.position - _uLast).magnitude / dt < 0.3f) _uSlow += dt; else _uSlow = 0f;
                    if (_uSlow > 0.35f)
                    {
                        _uSlow = 0f; SpotWatch.Stops++; _uHalt = Time.time + 0.35f;
                        if (Time.time - _uTryT > 8f || Flat(her.position - _uFrom).magnitude > 4f) _uTries = 0;
                        _uTryT = Time.time; _uFrom = her.position; _uTries++;
                        var want = (f * s.leftStick.y + r * s.leftStick.x).normalized; _uDir = RoomToward(her.position, want, _uTries);
                        _uGo = _uHalt + 0.55f + 0.3f * Mathf.Min(_uTries, 4); SpotWatch.Detours++;
                        Debug.Log($"[Seven] STUCK STOP (QF75 4): held at {her.position:0.0} - she stops, then goes round ({Vector3.SignedAngle(want, _uDir, Vector3.up):0} deg, try {_uTries})");
                    }
                }
                _uLast = her.position; _uFrame = Time.frameCount;
            }
            if (Time.time < _uHalt) { s.leftStick = Vector2.zero; return s; }
            if (Time.time < _uGo) s.leftStick = new Vector2(Vector3.Dot(_uDir, r), Vector3.Dot(_uDir, f)).normalized * mag;
            return s;
        }
        static Vector3 RoomToward(Vector3 p, Vector3 want, int tries)
        {
            var best = -want; float bs = -1f; if (tries % 2 == 0) _uSide = -_uSide;
            foreach (float a in new[] { 35f, 60f, 85f, 115f, 150f, 180f }) foreach (int sg in new[] { _uSide, -_uSide })
            {
                if (a < 35f + 25f * (tries - 1) && a < 115f) continue;                           // the last way round was not enough: wider
                var d = Quaternion.Euler(0f, a * sg, 0f) * want; var q = p; float got = 0f;
                for (int i = 0; i < 10; i++)
                {
                    var n = q + d * 0.15f; var c = Ground.ClampToArena(n); c.y = q.y; if (Flat(c - q).magnitude < 0.08f) break;
                    if (CameraOccluders.Ready && CameraOccluders.AnyRay(q + Vector3.up * 0.9f, d, 0.4f, CameraOccluders.SolidMask, out _)) break;
                    got += Flat(c - q).magnitude; q = c;
                }
                float sc = got * (1f + 0.5f * Mathf.Cos(a * Mathf.Deg2Rad)) + (sg == _uSide ? 0.05f : 0f);
                if (sc > bs) { bs = sc; best = d; }
            }
            return best;
        }

        // ------------------------------------------------------------------------------------------ the watch
        Vector3 _anchor; float _anchorT = -1f; string _anchorObj;
        // QF76 (4): PAUSES - every still stretch over 5 s and why: the scene's own shot is running (camera staged, a clip, a fade), the player
        // waits for something (Why), or nothing at all (the one kind that must not happen)
        float _staged, _waited; string _why; static string _whyNow; static int _whyFrame = -9; int _pauses, _idlePauses;
        public static void Why(string s) { _whyNow = s; _whyFrame = Time.frameCount; }
        static bool Staged
        {
            get
            {
                var cam = Camera.main; if (cam == null) return true;
                var cc = cam.GetComponent<ChapterCamera>(); if (cc != null && cc.isActiveAndEnabled) return cc.InShot;
                var sc = cam.GetComponent<SaucerCamera>(); return sc == null || !sc.isActiveAndEnabled || sc.Hold || sc.Current != SaucerCamera.Mode.Walk;
            }
        }
        float _footMove, _footRun, _offAxis, _footMoveAll, _footRunAll, _offAxisAll;
        int _idles, _idlesAll; float _longest, _longestAll;
        Vector3 _prev; bool _hasPrev;
        readonly List<string> _idleLines = new List<string>();
        string _scene;

        void Update()
        {
            Find();
            float dt = Time.deltaTime;
            var her = Her;
            bool foot = OnFootFree;
            bool ride = _s7 != null && _s7.Current == ChapterSeven.Mode.Ride && !PauseMenu.IsOpen;
            var ui = FindAnyObjectByType<ChapterUI>();
            bool talk = ui != null && ui.SubtitleVisible;
            bool fight = BossFight.Active != null && !BossFight.Active.Over;
            // facing + running on foot
            if (her != null && _hasPrev && foot && dt > 0f)
            {
                var v = Flat(her.position - _prev) / dt;
                if (v.magnitude > 1.0f)
                {
                    _footMove += dt; if (_runFrame) _footRun += dt;
                    var cam = Camera.main;
                    if (CameraFree(cam) && Vector3.Angle(Flat(cam.transform.forward), v) > 70f) _offAxis += dt;
                }
            }
            _runFrame = false; _steerFrame = false;
            if (her != null) { _prev = her.position; _hasPrev = true; } else _hasPrev = false;
            // idling: control, nothing going on, and she stays put
            bool control = her != null && (foot || ride) && !talk && !fight;
            if (!control) { EndIdle("lost control"); return; }
            if (_anchorT < 0f || Flat(her.position - _anchor).magnitude > 0.35f) { EndIdle("moved"); _anchor = her.position; _anchorT = Time.time; _anchorObj = ui != null ? ui.Objective : null; _staged = _waited = 0f; _why = null; }
            if (Staged) _staged += dt; else if (Time.frameCount - _whyFrame <= 2) { _waited += dt; _why = _whyNow; }
        }
        void EndIdle(string why)
        {
            if (_anchorT >= 0f)
            {
                float d = Time.time - _anchorT;
                if (d > 5f)
                {
                    float idle = d - _staged - _waited; bool bad = idle > 5f; _pauses++; if (bad) _idlePauses++;
                    string p = $"PAUSES (QF76 4): {SceneManager.GetActiveScene().name} {d:0.0} s still at {_anchor:0.0}, objective '{_anchorObj}' - " + (bad ? $"NOTHING GOING ON for {idle:0.0} s of it" : _waited > _staged ? $"the player waits: {_why}" : $"the scene's own shot is running ({_staged:0.0} s)");
                    _idleLines.Add($"[{Time.time:0.0}] {p}"); ChapterCapture.I?.Log(p); Debug.Log("[Seven] " + p);
                }
                if (d > 3f)
                {
                    _idles++; _longest = Mathf.Max(_longest, d);
                    string line = $"NATURAL IDLE (take 2): {SceneManager.GetActiveScene().name} {d:0.0} s still at {_anchor:0.0} until {why}, objective '{_anchorObj}'";
                    _idleLines.Add($"[{Time.time:0.0}] {line}");
                    ChapterCapture.I?.Log(line); PlaythroughRecorder.Mark(line); Debug.Log("[Seven] " + line);
                    try { File.WriteAllText(Path.Combine(DemoBoot.CaptureDir, "natural_idle.txt"), string.Join("\n", _idleLines) + "\n"); } catch { }
                }
            }
            _anchorT = -1f;
        }
        void SceneSummary(string next)
        {
            EndIdle("scene change");
            if (_scene != null && (_footMove > 0f || _idles > 0))
            {
                string line = $"NATURAL (take 2) {_scene}: on foot moving {_footMove:0} s, running {(_footMove > 0f ? 100f * _footRun / _footMove : 0f):0} %, camera off her heading (>70 deg) {(_footMove > 0f ? 100f * _offAxis / _footMove : 0f):0} %, idle stretches > 3 s {_idles} (longest {_longest:0.0} s)";
                ChapterCapture.I?.Log(line); Debug.Log("[Seven] " + line);
            }
            _footMoveAll += _footMove; _footRunAll += _footRun; _offAxisAll += _offAxis; _idlesAll += _idles; _longestAll = Mathf.Max(_longestAll, _longest);
            _footMove = _footRun = _offAxis = 0f; _idles = 0; _longest = 0f; _scene = next; _hasPrev = false;
        }
        void OnApplicationQuit()
        {
            SceneSummary(null);
            string sum = $"PAUSES (QF76 4) SUMMARY: {_pauses} still stretches over 5 s, {_idlePauses} of them with nothing going on (must be 0)"; Debug.Log("[Seven] " + sum);
            string line = $"NATURAL (take 2) ALL: on foot moving {_footMoveAll:0} s, running {(_footMoveAll > 0f ? 100f * _footRunAll / _footMoveAll : 0f):0} %, camera off her heading {(_footMoveAll > 0f ? 100f * _offAxisAll / _footMoveAll : 0f):0} %, idle stretches > 3 s {_idlesAll} (longest {_longestAll:0.0} s)";
            Debug.Log("[Seven] " + line);
            try { File.AppendAllText(Path.Combine(DemoBoot.CaptureDir, "natural_idle.txt"), sum + "\n" + line + "\n"); } catch { }
        }
    }
}
