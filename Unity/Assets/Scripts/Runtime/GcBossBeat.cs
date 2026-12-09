using UnityEngine;

namespace Seven
{
    /// <summary>QF65 (Dan): "Do you have any idea who you're passing?" is played like a boss before his fight, not as race chatter. The first
    /// time a player overtakes Viper in a race, the race slows, a framed close-up of his face opens at the top of the screen (a low angle,
    /// a soft white key light on him - as his close-ups in Mars, `MarsDirector.ViperCloseUp`), the music drops under his voice, and he says
    /// it in his own (Mars) voice. Then the race runs on at full speed. Monochrome: the frame is white, the light white.</summary>
    public class GcBossBeat : MonoBehaviour
    {
        public static bool Active; public static int Played; public static Camera Cam;
        const float Slow = 0.35f, In = 0.25f, Out = 0.35f;
        static readonly Rect View = new Rect(0.31f, 0.55f, 0.38f, 0.38f);
        GcRacer _boss; Transform _head; Camera _cam; Light _key; Canvas _frame; float _len, _t0; float _before = 1f;

        /// <summary>Starts the beat for the racer `boss` (Viper) with its line `clip` (its length = the beat's length).</summary>
        public static void Play(GcRacer boss, GcRacer by, AudioClip clip)
        {
            if (Active || boss == null || boss.Visual == null) return;
            var go = new GameObject("GcBossBeat"); var b = go.AddComponent<GcBossBeat>();
            b._boss = boss; b._len = (clip != null ? clip.length : 2.4f) + 0.5f;
            foreach (var an in boss.Visual.GetComponentsInChildren<Animator>()) if (an.isHuman) { b._head = an.GetBoneTransform(HumanBodyBones.Head); if (b._head != null) break; }
            Active = true; Played++;
            GcGame.Log($"GC BOSS BEAT (QF65): {boss.Label} overtaken by {(by != null ? by.Label : "?")} - the race slowed to {Slow:0.00}, his close-up for {b._len:0.0} s{(b._head == null ? " (NO HEAD BONE: framed on the vehicle)" : "")}");
        }

        void Start()
        {
            _t0 = Time.unscaledTime; _before = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            // the close-up camera: above every player's view, in its own framed window
            float depth = 0f; foreach (var c in Camera.allCameras) depth = Mathf.Max(depth, c.depth);
            var main = Camera.main;
            _cam = new GameObject("BossCloseUp").AddComponent<Camera>(); _cam.transform.SetParent(transform, false);
            if (main != null) { _cam.cullingMask = main.cullingMask; _cam.clearFlags = main.clearFlags; _cam.backgroundColor = main.backgroundColor; _cam.farClipPlane = Mathf.Min(main.farClipPlane, 900f); }
            Cam = _cam; _cam.nearClipPlane = 0.05f; _cam.fieldOfView = 30f; _cam.depth = depth + 1f; _cam.rect = View;
            var ud = _cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? _cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            ud.renderPostProcessing = true;
            if (PlaythroughRecorder.Target != null) _cam.targetTexture = PlaythroughRecorder.Target;   // QF65: a recording sees the close-up window too (the screen draws it anyway)
            // the key light: soft, white, from above and to one side of the lens
            _key = new GameObject("BossKey").AddComponent<Light>(); _key.transform.SetParent(transform, false);
            _key.type = LightType.Spot; _key.color = Color.white; _key.intensity = 9f; _key.range = 5f; _key.spotAngle = 48f; _key.shadows = LightShadows.None;
            // QF65: the key light lights his face for the close-up only - on in that camera's render, off for every player's view (it lit an
            // oval of road round him in the race view)
            _key.enabled = false; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += KeyOn; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += KeyOff;
            // the frame: a thin white border round the window, a dark band behind it
            _frame = new GameObject("BossFrame").AddComponent<Canvas>(); _frame.transform.SetParent(transform, false);
            _frame.renderMode = RenderMode.ScreenSpaceOverlay; _frame.sortingOrder = 400;
            void Bar(float x0, float y0, float x1, float y1, Color col)
            {
                var g = new GameObject("Bar"); g.transform.SetParent(_frame.transform, false);
                var im = g.AddComponent<UnityEngine.UI.Image>(); im.color = col; im.raycastTarget = false;
                var rt = im.rectTransform; rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            const float w = 0.0035f;
            Bar(View.xMin - w, View.yMin - w * 1.8f, View.xMax + w, View.yMin, Color.white);
            Bar(View.xMin - w, View.yMax, View.xMax + w, View.yMax + w * 1.8f, Color.white);
            Bar(View.xMin - w, View.yMin, View.xMin, View.yMax, Color.white);
            Bar(View.xMax, View.yMin, View.xMax + w, View.yMax, Color.white);
            MusicSystem.DuckFor(_len + 0.4f);
            Place();
        }

        void LateUpdate() { Place(); Step(); }

        void Place()
        {
            if (_boss == null || _boss.Visual == null) { Finish(); return; }
            var v = _boss.Visual; var up = v.up; var fwd = v.forward;
            var head = _head != null ? _head.position : v.position + up * 1.6f;
            // low, in front of his face and a little to his right: he looks down into the lens as he says it
            var p = head + fwd * 1.15f - up * 0.32f + v.right * 0.22f;
            _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(head + up * 0.04f - p, up));
            var kp = head + fwd * 0.9f + up * 0.75f - v.right * 0.6f;
            _key.transform.SetPositionAndRotation(kp, Quaternion.LookRotation(head - kp, up));
        }

        void Step()
        {
            float t = Time.unscaledTime - _t0;
            // ease into the slow motion, hold it under the line, ease back out (never over a pause: the menu owns timeScale then)
            float k = t < In ? t / In : t < _len ? 1f : 1f - (t - _len) / Out;
            if (GcGame.I == null || !GcGame.I.Paused) Time.timeScale = Mathf.Lerp(_before, Slow, Mathf.Clamp01(k));
            if (t >= _len + Out) Finish();
        }

        void Finish()
        {
            if (!Active) return;
            Active = false;
            if (GcGame.I == null || !GcGame.I.Paused) Time.timeScale = _before;
            Destroy(gameObject);
        }
        void KeyOn(UnityEngine.Rendering.ScriptableRenderContext c, Camera cam) { if (_key != null) _key.enabled = cam == _cam; }
        void KeyOff(UnityEngine.Rendering.ScriptableRenderContext c, Camera cam) { if (_key != null) _key.enabled = false; }
        void OnDestroy() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= KeyOn; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= KeyOff; if (Active) { Active = false; if (GcGame.I == null || !GcGame.I.Paused) Time.timeScale = _before; } }
    }
}
