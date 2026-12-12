using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// QF73 (3): from one scene into the next without a black screen. The next scene is loaded in the background while this one still plays
    /// (<see cref="Preload"/>); the last picture is kept (<see cref="Hold"/>) and covers the screen while the scenes change
    /// (<see cref="Go"/>); the new scene puts it up first thing (<see cref="Cover"/>) and dissolves it into its own first shot
    /// (<see cref="Dissolve"/>). Used from the warp to the Moon into FIN_01, and from the berth into the Finale scene.
    /// </summary>
    public class SceneHandoff : MonoBehaviour
    {
        static SceneHandoff _me; static AsyncOperation _op; static string _scene; static RenderTexture _rt; static float _heldAt;
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        /// <summary>A kept picture is waiting to be dissolved into the new scene.</summary>
        public static bool Holding => _rt != null;
        public static bool Ready => _op == null || _op.progress >= 0.89f;

        public static void Preload(string scene)
        {
            if (_op != null) return;
            if (_me == null) { var g = new GameObject("QF73_SceneHandoff"); DontDestroyOnLoad(g); _me = g.AddComponent<SceneHandoff>(); }
            _scene = scene; _op = SceneManager.LoadSceneAsync(scene); if (_op != null) _op.allowSceneActivation = false;
        }
        /// <summary>Waits for the preload, at most this long (game time): the picture on screen goes on meanwhile.</summary>
        public static IEnumerator WaitReady(float most) { for (float t = 0f; t < most && !Ready; t += Time.deltaTime) yield return null; }

        /// <summary>Keeps what the camera shows now and covers the screen with it.</summary>
        public static void Hold(Camera cam, ChapterUI ui)
        {
            if (cam == null || ui == null) return;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            int h = Mathf.Clamp(Screen.height, 720, 1440), w = Mathf.RoundToInt(h * cam.aspect);
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4, name = "QF73_heldFrame" };
            var rq = new UniversalRenderPipeline.SingleCameraRequest { destination = _rt };
            if (RenderPipeline.SupportsRenderRequest(cam, rq)) RenderPipeline.SubmitRenderRequest(cam, rq);
            else { var tt = cam.targetTexture; cam.targetTexture = _rt; cam.Render(); cam.targetTexture = tt; }
            _heldAt = Time.realtimeSinceStartup; Cover(ui);
        }
        static void Cover(ChapterUI ui) { ui.SetVideo(_rt, _rt.width / (float)_rt.height, 1f); ui.SetFade(0f); }
        /// <summary>The new scene's first act: the kept picture on screen (false = none was kept: it starts from black).</summary>
        public static bool CoverIfHeld(ChapterUI ui) { if (_rt == null || ui == null) return false; Cover(ui); return true; }

        /// <summary>Into the scene: the preloaded one is switched on, else it is loaded now.</summary>
        public static void Go(string scene)
        {
            if (_op != null && _scene == scene) { Log($"SCENE HANDOFF (QF73 3): into {scene}, preloaded {_op.progress * 100f:0} %{(_rt != null ? ", the last picture held on screen" : "")}"); _op.allowSceneActivation = true; _op = null; _scene = null; return; }
            if (_op != null) { _op.allowSceneActivation = true; _op = null; _scene = null; }
            SceneManager.LoadScene(scene);
        }
        /// <summary>The kept picture dissolves into the shot that now stands behind it.</summary>
        public static IEnumerator Dissolve(ChapterUI ui, float seconds)
        {
            if (_rt == null) yield break;
            VideoHandoff.ClipEnded("the held picture"); ui.SetFade(0f);
            yield return null; yield return null; VideoHandoff.NextShotReady("the held picture");
            Log($"SCENE HANDOFF (QF73 3): the held picture stood {Time.realtimeSinceStartup - _heldAt:0.0} s (real time, loading included), now dissolving into the next shot");
            for (float t = 0f; t < seconds; t += Time.deltaTime) { ui.SetVideoAlpha(1f - Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
            ui.SetVideo(null, 1f, 0f); if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
        }
    }

    /// <summary>QF73 (3): how long the screen stays black in the finale (from setting course for the Moon to the fades that end it): the
    /// game's own cover (fade / the picture layer) every frame, loading stalls included. No stretch over 1.5 s.</summary>
    [DefaultExecutionOrder(900)]
    public class BlackWatch : MonoBehaviour
    {
        static BlackWatch _me; float _run, _worst; string _worstAt = "-"; bool _over; readonly List<string> _long = new List<string>(); string _at = "-";
        public static bool Any => _me != null;
        public static void Begin() { if (_me != null || DemoBoot.CaptureDir == null && !PlaythroughRecorder.On) return; var g = new GameObject("QF73_BlackWatch"); DontDestroyOnLoad(g); _me = g.AddComponent<BlackWatch>(); }
        /// <summary>The deliberate fades at the end start here: nothing after counts.</summary>
        public static void End() { if (_me != null && !_me._over) { _me.Close(); _me._over = true; Debug.Log("[Seven] " + Summary()); } }
        void Close() { if (_run > _worst) { _worst = _run; _worstAt = _at; } if (_run > 1.5f) _long.Add($"{_run:0.0} s ({_at})"); _run = 0f; }
        void LateUpdate()
        {
            if (_over) return; var ui = ChapterUI.Live; float real = Time.unscaledDeltaTime, dt = real > 0.25f && Time.captureDeltaTime <= 0f ? real : Time.deltaTime;
            bool black = ui != null && ui.FadeAlpha > 0.97f && ui.FadeShade < 0.06f && ui.VideoAlpha < 0.03f;
            if (black) { if (_run <= 0f) _at = SceneManager.GetActiveScene().name + (FinaleDirector.I != null ? ", scenes done: " + FinaleState.LastDone : ""); _run += dt; }
            else if (_run > 0f) Close();
        }
        public static string Summary() => _me == null ? "" : $"BLACK SCREEN (QF73 3): the longest black in the finale {Mathf.Max(_me._worst, _me._run):0.00} s ({_me._worstAt}; at most 1.5 s, the deliberate fades at the end apart){(_me._long.Count > 0 ? "; too long: " + string.Join(", ", _me._long) : "")} - {(_me._long.Count == 0 && _me._run <= 1.5f ? "PASS" : "FAIL")}";
    }
}
