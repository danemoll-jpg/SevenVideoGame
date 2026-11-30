using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>
    /// VIDEO HANDOFF (QF46 15): the ONE hand-off every full-screen clip uses, and its check (frames between a clip ending and the next
    /// shot that show the earlier scene: must be 0).
    /// <see cref="Cover"/>: the clip's last frame still covers the screen - a shade (black / white) goes opaque UNDER it, the next
    /// shot is placed there, the clip dissolves to the shade. <see cref="Reveal"/>: the placed shot comes up out of the shade.
    /// What was wrong: the meadow hid its video first (SetVideo(null)) with no shade under it, and only then started a 2.2 s fade to
    /// black - over the held two-shot from before the clip. Six visions had the shade but LIFTED it (Fade to 0, 1.2 s) before
    /// VisionTouch.Back placed the return shot, so the push-in from before the clip came up first. QF44's hand-off work was for the
    /// warp between worlds (TravelPassage.Fold) and QF26's for the pictures themselves: no check looked at the frames after a clip.
    /// </summary>
    public static class VideoHandoff
    {
        /// <summary>End a full-screen clip over a shade (0 black, 1 white). placeNext (optional) places the next shot while the clip still
        /// covers everything; layer = a clip drawn on its own image (heaven) instead of ChapterUI's video layer.</summary>
        public static IEnumerator Cover(string id, ChapterUI ui, float shade, float seconds, System.Action placeNext = null, Graphic layer = null)
        {
            ClipEnded(id);
            ui.SetFade(1f, shade);
            if (placeNext != null) { placeNext(); yield return null; yield return null; NextShotReady(id); }
            float a0 = layer != null ? layer.color.a : ui.VideoAlpha;
            for (float t = 0f; t < seconds && a0 > 0.001f; t += Time.deltaTime)
            {
                ui.SetFade(1f, shade);                       // whatever else was still fading: the shade stays opaque under the clip
                float a = a0 * (1f - Mathf.SmoothStep(0f, 1f, t / seconds));
                if (layer != null) { var c = layer.color; c.a = a; layer.color = c; } else ui.SetVideoAlpha(a);
                yield return null;
            }
            ui.SetFade(1f, shade);
            if (layer != null) layer.enabled = false; else ui.SetVideo(null, 1f, 0f);
        }
        /// <summary>The clip dissolves straight into the next shot, which is placed while the clip still covers everything.</summary>
        public static IEnumerator DissolveTo(string id, ChapterUI ui, float seconds, System.Action placeNext)
        {
            ClipEnded(id); placeNext?.Invoke();
            yield return null; yield return null;
            NextShotReady(id); float a0 = ui.VideoAlpha;
            for (float t = 0f; t < seconds && a0 > 0.001f; t += Time.deltaTime) { ui.SetVideoAlpha(a0 * (1f - t / seconds)); yield return null; }
            ui.SetVideo(null, 1f, 0f);
        }
        /// <summary>The next shot (already placed) comes up out of the shade.</summary>
        public static IEnumerator Reveal(string id, ChapterUI ui, float seconds, float shade)
        {
            yield return null; yield return null;             // the camera stands at its new place
            NextShotReady(id);
            yield return ui.Fade(0f, seconds, shade);
        }

        // ---------------------------------------------------------------- the check: what each frame really showed
        struct View { public Vector3 P, Seven, Cat; public Quaternion R; public float Fov; public int Scene; public bool Any; }
        enum St { Idle, Starting, Covered, Open }
        static readonly List<Graphic> _layers = new List<Graphic>();
        /// <summary>A clip drawn on its own full-screen image.</summary>
        public static void Layer(Graphic g) { if (DemoBoot.CaptureDir != null && g != null) _layers.Add(g); }
        public static int Clips, Failed, Earlier; static readonly List<string> _bad = new List<string>();
        static St _st; static View _seen, _before; static string _id, _tex; static bool _ready, _ended;
        static float _coverT, _clipT, _openT, _nextCat; static int _clipF, _openF, _earlier, _frame = -1; static Transform _cat;
        /// <summary>The last frame of the clip is on screen (before the video layer is hidden).</summary>
        public static void ClipEnded(string id) { _id = id; _ended = true; _ready = false; }
        /// <summary>The next scene's first shot is placed (camera + characters).</summary>
        public static void NextShotReady(string id)
        {
            if (DemoBoot.CaptureDir == null) return;
            if (_st == St.Open) QF45Watch.Log($"VIDEO HANDOFF (QF46 15) {id}: the next shot was ready only AFTER the picture had come back");
            else _ready = true;
        }

        static float ClipAlpha()
        {
            float a = ChapterUI.Live != null ? ChapterUI.Live.VideoAlpha : 0f;
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                if (_layers[i] == null) { _layers.RemoveAt(i); continue; }
                if (_layers[i].isActiveAndEnabled) a = Mathf.Max(a, _layers[i].color.a);
            }
            return a;
        }
        /// <summary>Once per frame, as the player's camera renders it (RenderPipelineManager.beginCameraRendering).</summary>
        internal static void Rendered(Camera cam)
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            var ui = ChapterUI.Live; float clip = ClipAlpha(), fade = ui != null ? ui.FadeAlpha : 0f;
            float vis = cam.cullingMask == 0 ? 0f : (1f - clip) * (1f - fade);        // how much of the game's picture shows through
            var v = new View { P = cam.transform.position, R = cam.transform.rotation, Fov = cam.fieldOfView, Scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetHashCode(), Any = true };
            if (AboardCut.I != null && AboardCut.I.Showing) v.P += Vector3.up * 1e5f;
            var s = ChapterSeven.Live; v.Seven = s != null ? s.transform.position : Vector3.zero;
            if (_cat == null && Time.unscaledTime > _nextCat) { _nextCat = Time.unscaledTime + 1f; var c = Object.FindFirstObjectByType<ChapterCat>(); _cat = c != null ? c.transform : null; }
            v.Cat = _cat != null && _cat.gameObject.activeInHierarchy ? _cat.position : Vector3.zero;
            if (clip > 0.02f) { _clipF = Time.frameCount; _clipT = Time.time; if (ui != null && ui.VideoTexture != null && !string.IsNullOrEmpty(ui.VideoTexture.name)) _tex = ui.VideoTexture.name; }
            switch (_st)
            {
                case St.Idle:
                case St.Starting:
                    if (clip <= 0.02f) { _st = St.Idle; break; }
                    if (_st == St.Idle) { _st = St.Starting; _id = null; _ended = false; _ready = false; _earlier = 0; }
                    if (vis < 0.02f) { _st = St.Covered; _before = _seen; _coverT = Time.time; }
                    break;
                case St.Covered:
                    if (vis >= 0.02f) { _st = St.Open; _openF = Time.frameCount; _openT = Time.time; Judge(v); }
                    else if (clip <= 0.02f && Time.time - _clipT > 30f) End(v, "the picture stayed covered (the next part draws its own)");
                    break;
                case St.Open:
                    if (vis >= 0.02f) { Judge(v); break; }
                    End(v, null);                                                       // covered again before anything new was seen
                    if (clip > 0.02f) { _st = St.Covered; _before = _seen; _coverT = Time.time; }
                    break;
            }
            if (vis >= 0.02f) _seen = v;
        }
        static void Judge(View v)
        {
            if (!Same(v)) { End(v, null); return; }
            _earlier++;
            if (Time.time - _openT > 4f) End(v, null);
        }
        /// <summary>The picture is still the one from before the clip: the same camera, or (unless the next shot was declared placed
        /// under the clip) the same people where they stood, seen from near the same place.</summary>
        static bool Same(View v)
        {
            if (!_before.Any || v.Scene != _before.Scene) return false;
            float d = (v.P - _before.P).magnitude;
            if (d < 0.35f && Quaternion.Angle(v.R, _before.R) < 8f && Mathf.Abs(v.Fov - _before.Fov) < 5f) return true;
            return !_ready && d < 12f && (v.Seven - _before.Seven).magnitude < 0.3f && (v.Cat - _before.Cat).magnitude < 0.5f;
        }
        static void End(View v, string why)
        {
            _st = St.Idle; Clips++; bool ok = _earlier == 0;
            string where = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, name = _id ?? _tex ?? "a full-screen picture";
            if (!ok) { Failed++; Earlier += _earlier; if (_bad.Count < 20) _bad.Add($"{where} {name} ({_earlier})"); }
            string then = why ?? $"{Mathf.Max(0, _openF - _clipF - 1)} frames of plain shade after its last frame";
            string next = why != null ? "" : v.Scene != _before.Scene ? "; the next shot is in another scene" : $"; the next shot: the camera {(v.P - _before.P).magnitude:0.0} m / {Quaternion.Angle(v.R, _before.R):0} deg from the one before the clip, 7 {(v.Seven - _before.Seven).magnitude:0.0} m and Panther {(v.Cat - _before.Cat).magnitude:0.0} m from where they were";
            QF45Watch.Log($"VIDEO HANDOFF (QF46 15) {where} {name}: on screen {_clipT - _coverT:0.0} s, {then}, frames of the earlier scene {_earlier} (must be 0){next}{(_ended ? "" : "; not declared (ClipEnded)")}{(_ready ? "; placed before the picture came back" : "")} - {(ok ? "PASS" : "FAIL")}");
            _id = null; _ended = false; _ready = false; _tex = null; _earlier = 0;
        }
        internal static void Flush() { if (_st == St.Covered || _st == St.Open) End(_seen, "the run ended under it"); }
        public static string Summary() => $"VIDEO HANDOFF (QF46 15) SUMMARY: {Clips} full-screen clips / stills, the earlier scene seen after {Failed} (must be 0), {Earlier} frames of it in all{(_bad.Count > 0 ? ": " + string.Join("; ", _bad) : "")}";
    }
}
