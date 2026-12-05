using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// QF55 (10): how she moved on foot in a check run - time at walking, jogging and running pace (the analog stick sets her pace:
    /// a light push walks, about half jogs, a full push runs; LB forces a run, Alt walks on a keyboard). One line per scene and one at
    /// the end: <c>ANALOG MOVE (QF55 10)</c>. Bots drive her by script (old walk / run) unless the run passes -analogmove.
    /// </summary>
    public class AnalogMoveStats : MonoBehaviour
    {
        public const float WalkMax = 2.4f, JogMax = 3.9f;
        static float _walk, _jog, _run, _analogT, _walkAll, _jogAll, _runAll, _analogAll;
        static AnalogMoveStats _i; static string _scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (DemoBoot.CaptureDir == null || _i != null) return;
            var g = new GameObject("AnalogMoveStats"); DontDestroyOnLoad(g); _i = g.AddComponent<AnalogMoveStats>();
            _scene = SceneManager.GetActiveScene().name;
            SceneManager.sceneLoaded += (sc, m) => { Flush(); _scene = sc.name; };
        }

        /// <summary>One frame of her moving on foot at this ground speed (m/s).</summary>
        public static void Add(float speed, float dt, bool analog)
        {
            if (DemoBoot.CaptureDir == null || dt <= 0f || speed <= 0.05f) return;
            if (speed <= WalkMax) _walk += dt; else if (speed <= JogMax) _jog += dt; else _run += dt;
            if (analog) _analogT += dt;
        }

        static string Line(string what, float w, float j, float r, float a)
        {
            float all = Mathf.Max(0.001f, w + j + r);
            return $"ANALOG MOVE (QF55 10) {what}: on foot moving {w + j + r:0} s - walk (<= {WalkMax:0.0} m/s) {w:0} s ({100f * w / all:0} %), jog {j:0} s ({100f * j / all:0} %), run (> {JogMax:0.0} m/s) {r:0} s ({100f * r / all:0} %); paced by the stick {a:0} s ({(ChapterSeven.Analog ? (ChapterSeven.AnalogInTests ? "analog on in this run" : "analog on for players; this run's bots drive her by script / LB - add -analogmove") : "analog off: -noanalog")})";
        }

        static void Flush()
        {
            if (_walk + _jog + _run > 0.5f)
            {
                string l = Line(_scene ?? "?", _walk, _jog, _run, _analogT);
                ChapterCapture.I?.Log(l); Debug.Log("[Seven] " + l);
            }
            _walkAll += _walk; _jogAll += _jog; _runAll += _run; _analogAll += _analogT;
            _walk = _jog = _run = _analogT = 0f;
        }

        void OnApplicationQuit()
        {
            Flush();
            string l = Line("ALL", _walkAll, _jogAll, _runAll, _analogAll);
            ChapterCapture.I?.Log(l); Debug.Log("[Seven] " + l);
        }
    }
}
