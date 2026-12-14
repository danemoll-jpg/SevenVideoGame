using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// QF75 (4) - Dan, watching the walkthrough: "she runs in place". Her walk / run clip played whenever the stick was pushed, whether or
    /// not a wall held her. Two halves: the game (<see cref="Held"/>: pushed against something for a moment = she stands, and walks again
    /// the instant she moves) and the test player (NaturalPad: it stops, then goes round). This watcher measures what is seen in every
    /// check run and recording: the longest time a walk / run clip played with her on the spot (STUCK STOP, must stay under 1 s), and every
    /// on-foot stretch over 15 m taken at a walk with nothing in the scene asking for it (WALK STRETCH).
    /// </summary>
    public class SpotWatch : MonoBehaviour
    {
        /// <summary>Is she being held on the spot? Fed every frame she pushes: where she is after the move and how far it should have been.</summary>
        public struct Held
        {
            float _for; Vector3 _last; int _frame;
            public bool Tick(Vector3 pos, float step)
            {
                bool run = _frame == Time.frameCount - 1; float moved = run ? new Vector2(pos.x - _last.x, pos.z - _last.z).magnitude : step;
                _frame = Time.frameCount; _last = pos;
                if (step > 1e-5f && moved < step * 0.15f) _for += Time.deltaTime; else _for = 0f;
                return _for > 0.2f;
            }
        }

        static SpotWatch _i;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (DemoBoot.CaptureDir == null || _i != null) return;
            var g = new GameObject("QF75_SpotWatch"); DontDestroyOnLoad(g); _i = g.AddComponent<SpotWatch>();
            SceneManager.sceneLoaded += (s, m) => { if (_i != null) _i.SceneEnd(s.name); };
        }
        static void Log(string s) { Debug.Log("[Seven] " + s); ChapterCapture.I?.Log(s); }

        public static int Stops, Detours;                                        // the test player's (NaturalPad)
        string _scene; Vector3 _prev; bool _has; float _spot, _spotMax, _spotMaxAll; int _over, _overAll; string _spotAt = "-"; int _stops0, _det0;
        float _walkD, _walkGap; Vector3 _walkFrom; readonly List<string> _walks = new List<string>(); int _walksAll;

        void LateUpdate()
        {
            var s = ChapterSeven.Live; Transform her = null; string st = null; bool free = false, slow = false;
            if (s != null) { her = s.transform; st = s.State; free = s.Current == ChapterSeven.Mode.Free; slow = s.Sneak || s.Crouched; }
            else { var ss = FindAnyObjectByType<SaucerSeven>(); if (ss != null && ss.isActiveAndEnabled) { her = ss.transform; st = ss.State; } }
            float dt = Time.deltaTime; if (her == null || dt <= 0f || PauseMenu.IsOpen) { _has = false; return; }
            if (_has)
            {
                var d = her.position - _prev; float sp = new Vector2(d.x, d.z).magnitude / dt; bool moving = st == "run" || st == "walk" || st == "sneak_walk";
                if (moving && sp < 0.25f) { _spot += dt; if (_spot > _spotMax) { _spotMax = _spot; _spotAt = $"'{st}' at {her.position:0.0}"; } }
                else { if (_spot > 1f) { _over++; Log($"RUN IN PLACE (QF75 4): {_spot:0.0} s of '{st}' on the spot at {her.position:0.0} - FAIL"); } _spot = 0f; }
                // a long walk the scene does not ask for
                var ui = ChapterUI.Live; bool talk = ui != null && ui.SubtitleVisible; bool fight = BossFight.Active != null;
                if (s != null && free && !slow && !talk && !fight && st == "walk" && sp > 0.8f && sp < 3.2f) { if (_walkD <= 0f) _walkFrom = her.position; _walkD += sp * dt; _walkGap = 0f; }
                else if (_walkD > 0f) { _walkGap += dt; if (_walkGap > 0.7f || !free || st == "run") EndWalk(her.position); }
            }
            _prev = her.position; _has = true;
        }
        void EndWalk(Vector3 at)
        {
            if (_walkD > 15f) { _walks.Add($"{_walkD:0} m"); Log($"WALK STRETCH (QF75 4): {_walkD:0} m at a walk, {_walkFrom:0.0} -> {at:0.0}, objective '{(ChapterUI.Live != null ? ChapterUI.Live.Objective : null)}'"); }
            _walkD = 0f; _walkGap = 0f;
        }
        void SceneEnd(string next)
        {
            EndWalk(_prev);
            if (_scene != null && _has) Log($"STUCK STOP (QF75 4) {_scene}: the test player stopped {Stops - _stops0}x at something in its way and went round ({Detours - _det0} detours); longest walk / run on the spot {_spotMax:0.00} s ({_spotAt}), over 1 s {_over}x (must be 0) - {(_over == 0 ? "PASS" : "FAIL")}; walks over 15 m: {(_walks.Count == 0 ? "none" : string.Join(", ", _walks))}");
            _overAll += _over; _walksAll += _walks.Count; _spotMaxAll = Mathf.Max(_spotMaxAll, _spotMax);
            _over = 0; _walks.Clear(); _spotMax = 0f; _spot = 0f; _spotAt = "-"; _stops0 = Stops; _det0 = Detours; _scene = next; _has = false;
        }
        public static string Summary()
        {
            if (_i == null) return "";
            return $"STUCK STOP (QF75 4) SUMMARY: stopped {Stops}x, detours {Detours}; longest walk / run on the spot {Mathf.Max(_i._spotMaxAll, _i._spotMax):0.00} s, over 1 s {_i._overAll + _i._over}x (must be 0); walks over 15 m {_i._walksAll + _i._walks.Count} - {(_i._overAll + _i._over == 0 ? "PASS" : "FAIL")}";
        }
    }
}
