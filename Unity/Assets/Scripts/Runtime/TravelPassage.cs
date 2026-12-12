using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF16 (2) - the journey between worlds, Dan's pick: a "sacred-geometry passage". About 8 s, skippable (Y / Enter /
    /// A / Esc): out of the dark ahead, rings of glowing geometric shapes - the rune solids she has collected so far (the
    /// dodecahedron, the cube, the icosahedron, the tetrahedron) - unfold, turning slowly, and form a corridor; the saucer
    /// glides through it (seen from outside behind it, then through the window); on arrival the rings fold shut behind it and
    /// the destination fills the view. Monochrome, soft glow and haze; never star streaks or a warp tunnel. A soft swelling
    /// hum and a chime; the ship's music ducked. The corridor grows over the game: with one record, rings of that one shape.
    /// Built at runtime from <see cref="TravelStage"/> (the exterior saucer far above the deck, the two materials).
    /// </summary>
    public class TravelPassage : MonoBehaviour
    {
        public static bool Running { get; private set; }
        public static int Journeys { get; private set; }
        static TravelStage Stage => TravelStage.I;

        /// <summary>The shapes she has collected (meshes, unit circumradius).</summary>
        public static List<Mesh> Collected(out string names)
        {
            var l = new List<Mesh>(); var n = new List<string>();
            // QF23 (23): the one saved list of collected records (the dodecahedron always; the cuboctahedron and octahedron too)
            foreach (var r in RecordSet.Collected()) { l.Add(r.Name == "cube" ? CubeMesh() : r.Mesh(1f)); n.Add(r.Name); }
            l.RemoveAll(m => m == null);
            if (l.Count == 0) { l.Add(Icosahedron.Mesh(1f)); n.Add("(none yet: icosahedron stand-in)"); }
            names = string.Join(", ", n);
            return l;
        }

        static Mesh _cube;
        static Mesh CubeMesh()
        {
            if (Stage != null && Stage.CubeMesh != null) return Stage.CubeMesh;
            if (_cube == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); _cube = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); }
            return _cube;
        }
        /// <summary>Play the journey to <paramref name="to"/> (sets the saucer's location at the end). With
        /// <paramref name="holdOpen"/> the rings stay open (the caller plays a scene inside the passage, then <see cref="Close"/>).</summary>
        /// <summary>QF50 (19): the next journey arrives in open space (the first long jump toward Veyra: TRV_AST happens there).</summary>
        public static bool ArriveInSpace;
        static string _from; static int _warps, _warpBad; static readonly List<string> _warpLog = new List<string>();
        public static string WarpSummary() => $"WARP CLEAN (QF50 19): {_warps} journey(s) checked for 2 s after the warp, frames showing the world left behind or not the destination: {_warpBad} journey(s) (must be 0){(_warpLog.Count > 0 ? " - " + string.Join(" | ", _warpLog) : "")}";
        public static bool AnyWarp => _warps > 0;
        public static IEnumerator Run(string to, bool holdOpen = false)
        {
            _from = SaucerLocation.Saved;
            WorldFlags.UseOwnSaves($"setting course for {to}");      // QF38 (8): a Scene Select session ends when the story travels on
            CloseUpFocus.AllOff();
            var go = new GameObject("TravelPassage"); var tp = go.AddComponent<TravelPassage>();
            yield return tp.Play(to, holdOpen);
            if (!holdOpen) Destroy(go);
        }
        public static IEnumerator Close(string to)
        {
            var tp = FindAnyObjectByType<TravelPassage>();
            if (tp == null) { if (to != null) SaucerLocation.Set(to); SaucerLocation.Travelling = false; yield break; }
            yield return tp.Fold(to);
            Destroy(tp.gameObject);
        }

        readonly List<(Transform t, float spin, float delay, float norm)> _shapes = new List<(Transform, float, float, float)>();
        Camera _cam; Vector3 _camPos0; Quaternion _camRot0; float _fov0; AudioSource _hum; bool _skip;
        bool _hold0;

        Transform Shape(Mesh m, Transform parent, Vector3 pos, float size, Material mat)
        {
            var g = new GameObject("PassageShape"); g.transform.SetParent(parent, false); g.transform.position = pos;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.localScale = Vector3.zero;
            if (Stage != null && Stage.Halo != null)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(h.GetComponent<Collider>());
                h.name = "Halo"; h.transform.SetParent(g.transform, false); h.transform.localScale = Vector3.one * 3.2f;
                h.GetComponent<Renderer>().sharedMaterial = Stage.Halo; h.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                h.AddComponent<FaceCamera>();
            }
            g.transform.rotation = Random.rotation;
            g.name = "PassageShape_" + size.ToString("0.0");
            _shapes.Add((g.transform, Random.Range(10f, 28f) * (Random.value < 0.5f ? -1f : 1f), 0f, 1f / Mathf.Max(0.01f, m.bounds.extents.magnitude)));
            return g.transform;
        }

        /// <summary>Rings of shapes along +Z from <paramref name="start"/>, radius r, spacing dz.</summary>
        void Rings(Transform parent, Vector3 start, Vector3 fwd, int rings, int per, float r, float dz, float size, List<Mesh> meshes, Material mat)
        {
            var side = Vector3.Cross(Vector3.up, fwd).normalized; var up = Vector3.Cross(fwd, side);
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < per; k++)
                {
                    float a = (k + (i % 2) * 0.5f) / per * Mathf.PI * 2f;
                    var p = start + fwd * dz * i + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
                    var t = Shape(meshes[(i + k) % meshes.Count], parent, p, size, mat);
                    _shapes[_shapes.Count - 1] = (t, _shapes[_shapes.Count - 1].spin, i * 0.22f + k * 0.03f, _shapes[_shapes.Count - 1].norm);
                }
        }

        bool SkipPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; var gp = UnityEngine.InputSystem.Gamepad.current;
            return (kb != null && (kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) || (gp != null && (gp.buttonNorth.wasPressedThisFrame || gp.buttonSouth.wasPressedThisFrame));
        }

        void Animate(float t, float size)
        {
            foreach (var (tr, spin, delay, norm) in _shapes)
            {
                if (tr == null) continue;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - delay) / 1.2f));      // unfold
                tr.localScale = Vector3.one * size * norm * u;
                tr.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
                tr.Rotate(Vector3.right, spin * 0.35f * Time.deltaTime, Space.Self);
            }
        }

        /// <summary>QF55 (4, Dan): the warp is quicker - choosing the destination to the arrival ~4.6 s (was ~9.9 s: fades 0.4 + 0.35 +
        /// 0.45, outside 4.6, window 3.0, fold 1.1). Same look, compressed: outside 1.9 s (the saucer accelerates harder, the rings unfold
        /// 2.4x faster), the window 1.3 s, the fold 0.6 s, short fades. QF44 1's straight-into-the-arrival and QF50 19's clean hand-off stay.</summary>
        const float OutsideT = 1.9f, WindowT = 1.3f, FoldT = 0.6f, Unfold = 2.4f;
        float _t0;
        IEnumerator Play(string to, bool holdOpen)
        {
            Running = true; Journeys++; _t0 = Time.time;
            var cap = ChapterCapture.I;
            var meshes = Collected(out var names);
            if (cap != null) cap.Log($"travel (QF16 2): the sacred-geometry passage to '{to}' - shapes: {names}");
            SaucerLocation.Travelling = true;
            MusicSystem.Suspend(1.0f);
            AudioKit.Play("course_set", null, 0.6f);
            _hum = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (_hum != null) StartCoroutine(AudioKit.Fade(_hum, 0.55f, 2.5f));
            var dirc = FindAnyObjectByType<SaucerDirector>();
            _cam = dirc != null && dirc.Cam != null ? dirc.Cam.GetComponent<Camera>() : Camera.main;
            if (_cam == null) { Running = false; SaucerLocation.Set(to); SaucerLocation.Travelling = false; MusicSystem.Resume(); yield break; }
            _camPos0 = _cam.transform.position; _camRot0 = _cam.transform.rotation; _fov0 = _cam.fieldOfView;
            var ui = FindAnyObjectByType<ChapterUI>();
            if (dirc != null && dirc.Cam != null) { _hold0 = dirc.Cam.Hold; dirc.Cam.Hold = true; }
            // 1. outside, behind the saucer: the rings unfold ahead and it glides through
            var mat = Stage != null ? Stage.Glow : null;
            if (Stage != null && Stage.Saucer != null)
            {
                if (ui != null) yield return ui.Fade(1f, 0.25f);
                var root = Stage.Saucer; var holder = root.parent != null ? root.parent.gameObject : root.gameObject; holder.SetActive(true);
                var p0 = root.position; var fwd = Vector3.forward;
                var outer = new GameObject("PassageOuter").transform;
                Rings(outer, p0 + fwd * 40f, fwd, 9, 8, 16f, 20f, 2.2f, meshes, mat);
                if (ui != null) StartCoroutine(ui.Fade(0f, 0.3f));
                bool shot = false;
                for (float t = 0f; t < OutsideT && !_skip; t += Time.deltaTime)
                {
                    if (SkipPressed() && t > 0.4f) _skip = true;
                    float tt = t * (4.6f / OutsideT);                               // the old 4.6 s path, flown in 1.9 s
                    root.position = p0 + fwd * (tt * tt * 4.5f + tt * 6f);
                    _cam.transform.position = root.position - fwd * 24f + Vector3.up * 5.5f + Vector3.right * 3f;
                    _cam.transform.rotation = Quaternion.LookRotation(root.position + fwd * 30f - _cam.transform.position);
                    _cam.fieldOfView = 52f;
                    Animate(t * Unfold, 2.2f);
                    if (!shot && t > 1.1f && cap != null) { shot = true; yield return cap.Shot("qf16_02_passage_a_outside_behind_the_saucer"); }
                    yield return null;
                }
                if (ui != null) yield return ui.Fade(1f, 0.2f);
                root.position = p0; holder.SetActive(false);
                Destroy(outer.gameObject); _shapes.Clear();
            }
            // 2. through the window: the corridor passes the ship
            var inner = new GameObject("PassageInner").transform; inner.SetParent(transform, false);
            Rings(inner, new Vector3(0f, 1.2f, 70f), Vector3.forward, 7, 9, 22f, 22f, 2.6f, meshes, mat);
            _cam.transform.position = new Vector3(0f, 1.6f, 4.0f); _cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.08f, 1f)); _cam.fieldOfView = 60f;
            if (ui != null) StartCoroutine(ui.Fade(0f, 0.25f));
            bool shot2 = false;
            float k = holdOpen ? 1f : 3.0f / WindowT;
            for (float t = 0f; t < (holdOpen ? 2.4f : WindowT) && !_skip; t += Time.deltaTime)
            {
                if (SkipPressed() && t > 0.3f) _skip = true;
                inner.position = Vector3.back * t * k * 16f;
                Animate(t * k, 2.6f);
                if (!shot2 && t > (holdOpen ? 1.6f : 0.8f) && cap != null) { shot2 = true; yield return cap.Shot("qf16_02_passage_b_through_the_window"); }
                yield return null;
            }
            if (!holdOpen) yield return Fold(to);
        }

        /// <summary>The rings fold shut behind the saucer; the destination fills the view.</summary>
        IEnumerator Fold(string to)
        {
            if (IntoMoon) { yield return IntoTheMoon(to); yield break; }
            var cap = ChapterCapture.I;
            AudioKit.Play("console_select", null, 0.7f);                    // the chime
            var sizes = new Dictionary<Transform, Vector3>();
            foreach (var s in _shapes) if (s.t != null) sizes[s.t] = s.t.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / FoldT)
            {
                foreach (var s in _shapes) if (s.t != null && sizes.TryGetValue(s.t, out var sc)) { s.t.localScale = sc * (1f - Mathf.SmoothStep(0f, 1f, t)); s.t.Rotate(Vector3.up, s.spin * 6f * Time.deltaTime, Space.World); }
                yield return null;
            }
            // QF50 (19): the window shows the destination BEFORE the fold opens onto it. Here Travelling went false for every journey,
            // and for "biaveh" / "asteroid" the place was left unset - so the windows fell back to the place she had left (Mars after
            // the long jump to Veyra) until the caller set it a few seconds later
            string want;
            if (ArriveInSpace) { ArriveInSpace = false; if (SaucerLocation.System != StarMap.Bia) SaucerLocation.System = StarMap.Bia; SaucerLocation.Travelling = true; want = "space"; }
            else { if (to != null) SaucerLocation.Set(to); SaucerLocation.Travelling = false; want = to ?? SaucerLocation.Saved; }
            StartWarpWatch(_from, want);
            yield return null;
            if (cap != null && _cam != null) { yield return cap.Shot($"qf16_02_passage_c_arrived_{SaucerLocation.Current}"); }
            if (_hum != null) StartCoroutine(AudioKit.Fade(_hum, 0f, 1.2f, true));
            MusicSystem.Resume(2.5f);
            // QF44 (1): fade to black on the destination BEFORE the camera goes back to where she set course - the console view
            // was restored here in full view and only then did the callers fade (0.8-1 s of the console between the warp and the
            // arrival). Every caller fades to black next (or loads the arrival scene), so the cut now goes warp -> black -> arrival.
            var ui = FindAnyObjectByType<ChapterUI>();
            if (ui != null && _cam != null) yield return ui.Fade(1f, 0.3f);
            if (cap != null) cap.Log($"WARP -> ARRIVAL (QF44 1): faded to black on the destination before restoring the camera (fade {(ui != null ? ui.FadeAlpha : -1f):0.00}) - no console view between the warp and the arrival");
            if (_cam != null) { _cam.transform.SetPositionAndRotation(_camPos0, _camRot0); _cam.fieldOfView = _fov0; }
            var dirc = FindAnyObjectByType<SaucerDirector>();
            if (dirc != null && dirc.Cam != null) dirc.Cam.Hold = _hold0;
            { var wl = $"WARP TIME (QF55 4): {Time.time - _t0:0.0} s (game time) from setting course to the arrival's black (was ~9.9 s; target 4-5 s){(_skip ? " - skipped" : "")}"; Debug.Log("[Seven] " + wl); if (cap != null) cap.Log(wl); }
            if (cap != null) cap.Log($"travel (QF16 2): arrived - the saucer is at '{SaucerLocation.Saved}' ({(_skip ? "skipped" : "played in full")})");
            Running = false;
        }

        /// <summary>QF73 (3): the journey to the finale ends on the Moon growing in the window; its last picture covers the scene change.</summary>
        public static bool IntoMoon;
        IEnumerator IntoTheMoon(string to)
        {
            IntoMoon = false; var cap = ChapterCapture.I; var ui = FindAnyObjectByType<ChapterUI>();
            AudioKit.Play("console_select", null, 0.7f);
            var sizes = new Dictionary<Transform, Vector3>(); foreach (var s in _shapes) if (s.t != null) sizes[s.t] = s.t.localScale;
            var eye = _cam != null ? _cam.transform.position : Vector3.up * 1.6f; if (_cam != null) _cam.farClipPlane = Mathf.Max(_cam.farClipPlane, 4000f);
            { var sl = "WARP END (QF73 3): the Moon grows in the window"; Debug.Log("[Seven] " + sl); if (cap != null) cap.Log(sl); }
            const float d0 = 2300f, d1 = 1000f; var ma = MoonApproach.Build(eye, Vector3.forward, d0, 220f); var c0 = ma.Moon.position - eye; var ent = ma.Entrance.position - ma.Moon.position; bool shot = false;
            if (SaucerOutside.I != null) SaucerOutside.I.Show("space");
            SaucerLocation.Set(to);                                     // (Travelling stays on: the window is open space with the Moon ahead until the next scene)
            StartWarpWatch(_from, to);
            const float T = 2.2f;
            for (float t = 0f; t < T || (!SceneHandoff.Ready && t < T + 2.5f); t += Time.deltaTime)
            {
                float f = Mathf.Clamp01(t / FoldT); foreach (var s in _shapes) if (s.t != null && sizes.TryGetValue(s.t, out var sc)) { s.t.localScale = sc * (1f - Mathf.SmoothStep(0f, 1f, f)); s.t.Rotate(Vector3.up, s.spin * 6f * Time.deltaTime, Space.World); }
                float d = Mathf.Lerp(d0, d1, 1f - Mathf.Exp(-1.35f * t)); ma.Moon.position = eye + c0 * (d / d0); ma.Entrance.position = ma.Moon.position + ent;
                if (!shot && t > 1.7f && cap != null) { shot = true; ImageGate.Expect(ma.Moon, "the Moon growing in the window at the warp's end", 0f, "qf73_03_warp"); yield return cap.Shot("qf73_03_warp_end_the_moon_grows_in_the_window"); }
                yield return null;
            }
            if (_hum != null) StartCoroutine(AudioKit.Fade(_hum, 0f, 0.6f, true));
            SceneHandoff.Hold(_cam, ui);
            { var wl = $"WARP TIME (QF55 4 / QF73 3): {Time.time - _t0:0.0} s (game time) from setting course to the Moon in the window, no black after it{(_skip ? " - skipped" : "")}"; Debug.Log("[Seven] " + wl); if (cap != null) cap.Log(wl); }
            SaucerLocation.Travelling = false; Running = false;
        }

        /// <summary>QF50 (19): WARP CLEAN - for 2 s after the fold, every frame: the windows show the destination, never the world left behind.</summary>
        static void StartWarpWatch(string from, string want)
        {
            var g = new GameObject("WarpCleanWatch"); DontDestroyOnLoad(g); g.AddComponent<WarpWatch>().Begin(from, want);
        }
        class WarpWatch : MonoBehaviour
        {
            public void Begin(string from, string want) { StartCoroutine(Watch(from, want)); }
            IEnumerator Watch(string from, string want)
            {
                _warps++; int frames = 0, wrong = 0, old = 0; string seen = null;
                for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
                {
                    if (Running) break;                                       // QF55 (4): the next journey has begun (a check chaining journeys) - its "space" isn't this arrival's
                    var o = SaucerOutside.I;
                    if (o != null && o.isActiveAndEnabled)
                    {
                        frames++; var w = o.Showing;
                        bool ok = w == want || (want == "biaveh" && w == "biaveh") || (want == "space" && w == "space")
                            // FIN_01's own approach: the Moon seen from space (MoonApproach) IS the destination, as WINDOW VIEW counts it
                            || (want == "moon" && w == "space" && (MoonApproach.Current != null || Chapter1Aboard.I != null && Chapter1Aboard.I.FinaleMode));
                        if (!ok) wrong++; if (from != want && w == from) old++;
                        if (!ok && seen == null) seen = w;
                    }
                    yield return null;
                }
                bool bad = wrong > 0 || old > 0; if (bad) _warpBad++;
                var l = $"WARP CLEAN (QF50 19) {from} -> {want}: {frames} frames in the 2 s after the warp, showing the world left behind {old}, not the destination {wrong}{(seen != null ? " (first wrong view: " + seen + ")" : "")} - {(bad ? "FAIL" : "PASS")}";
                _warpLog.Add($"{from}->{want} {(bad ? "FAIL" : "ok")}");
                Debug.Log("[Seven] " + l); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(l);
                Destroy(gameObject);
            }
        }
    }
}
