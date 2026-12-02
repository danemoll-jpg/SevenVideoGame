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
            if (cc != null) return cc.isActiveAndEnabled && !cc.InShot && cc.Rig == null && Her != null && cc.Target == Her;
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

        // ------------------------------------------------------------------------------------------ the watch
        Vector3 _anchor; float _anchorT = -1f; string _anchorObj;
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
            if (_anchorT < 0f || Flat(her.position - _anchor).magnitude > 0.35f) { EndIdle("moved"); _anchor = her.position; _anchorT = Time.time; _anchorObj = ui != null ? ui.Objective : null; }
        }
        void EndIdle(string why)
        {
            if (_anchorT >= 0f)
            {
                float d = Time.time - _anchorT;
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
            string line = $"NATURAL (take 2) ALL: on foot moving {_footMoveAll:0} s, running {(_footMoveAll > 0f ? 100f * _footRunAll / _footMoveAll : 0f):0} %, camera off her heading {(_footMoveAll > 0f ? 100f * _offAxisAll / _footMoveAll : 0f):0} %, idle stretches > 3 s {_idlesAll} (longest {_longestAll:0.0} s)";
            Debug.Log("[Seven] " + line);
            try { File.AppendAllText(Path.Combine(DemoBoot.CaptureDir, "natural_idle.txt"), line + "\n"); } catch { }
        }
    }
}
