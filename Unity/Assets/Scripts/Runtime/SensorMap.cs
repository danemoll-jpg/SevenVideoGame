using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>
    /// QF46 (3) - the saucer's sensor map (the console display in Panther's cutaways, every chapter). It replaces the live top-down
    /// camera picture, which read as grey mush. Everything on it is drawn from the level's own data as clean lines on a dark
    /// screen:
    ///  - the walkable ground's real outline (Ground.Zones, traced - bright), so a road, a room or a bridge reads as one;
    ///  - what lies round it: the mothership's curving shell (BiavehLayout.ShellRise) as contour lines; in the other chapters
    ///    contour lines of what the sensors' rays hit (the level's own meshes);
    ///  - points (the relays: an outline while broken, filled with a halo once restored) and barriers (dashed = open, a solid
    ///    bright bar = closed), read from the chapter's state every frame;
    ///  - the pulsing "7" marker, and Ratwing's jagged wings with the trail behind him once the ship is linked to him.
    /// A chapter can give its own <see cref="Feed"/>; without one the map shows the ground round 7. It is a world-space canvas on
    /// the display's own surface (the same place and size as the console's map aboard).
    /// </summary>
    public class SensorMap : MonoBehaviour
    {
        public class Point
        {
            public Vector3 At; public bool Lit, Ring; public string Label;
            /// <summary>Where its label stands (mm from its icon, to the label's left edge) - a thin line joins them.</summary>
            public Vector2 LabelAt = new Vector2(62f, 0f);
        }
        public class Bar { public Vector3 A, B; public bool Closed; }
        /// <summary>What a chapter's map shows.</summary>
        public class Feed
        {
            public string Header = "SENSORS";
            /// <summary>False = no signal in here (the header, the empty grid and a sweep).</summary>
            public bool Linked = true;
            /// <summary>Metres of the level from the bottom of the map to its top, and the level direction that points up it.</summary>
            public float Span = 110f; public Vector3 Up = Vector3.forward;
            /// <summary>A fixed map of this whole area (x0, z0, width, depth), as large as the display holds; none = it scrolls with the
            /// marker. Shell = the mothership's shell curving up round it, drawn as rising bands round the edge.</summary>
            public Rect? Fit; public bool Shell;
            /// <summary>The area traced for the ground's outline (x0, z0, width, depth); none = round 7.</summary>
            public Rect? Area; public float Step = 1.5f;
            /// <summary>Height of the level's own surface for the contour lines (none = the sensors' rays), and its levels.</summary>
            public Func<float, float, float> Surface; public float[] Levels; public float SurfaceStep = 3f;
            /// <summary>Read every frame: the icons, the barriers, loose lines (pairs of points: a bridge's real segments).</summary>
            public Func<List<Point>> Points; public Func<List<Bar>> Bars; public Func<List<Vector3>> Lines;
        }

        const float HeaderH = 78f;
        /// <summary>Where the tracked marker sits on the screen (0..1 from the bottom left): low, like a heading-up display - and
        /// where his paw can reach it.</summary>
        public static readonly Vector2 Anchor = new Vector2(0.535f, 0.30f);

        Vector2 _size; Font _font; RectTransform _clip, _still; Text _head, _l7, _lRat; readonly List<Text> _labels = new List<Text>();
        SensorLines _grid, _shell, _ground, _live, _top; Transform _text; Feed _feed; Vector3 _builtAt; bool _built; float _scale = 1f; Vector2 _viewMin;
        readonly List<(Vector3 p, float t)> _trail = new List<(Vector3, float)>(); Vector2 _ripple; float _rippleT = 99f;
        public string Header => _head != null ? _head.text : "";
        public bool RatShown { get; private set; }
        public int TrailPoints => _trail.Count;

        /// <summary>Build the canvas on the display (its forward looks at the viewer).</summary>
        public static SensorMap Build(Transform display, Vector2 sizeM)
        {
            var go = new GameObject("SensorMap", typeof(RectTransform)); go.layer = 0;
            go.transform.SetParent(display, false); go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); go.transform.localScale = Vector3.one * 0.001f;
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2.5f;
            var m = go.AddComponent<SensorMap>(); m._size = sizeM * 1000f; ((RectTransform)go.transform).sizeDelta = m._size;
            m._font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            m.Make();
            return m;
        }
        RectTransform Rt(string n, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.layer = 0; go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.pivot = rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
        }
        Text Label(string n, Transform parent, int size, Color col)
        {
            var rt = Rt(n, parent, Vector2.zero, new Vector2(400f, size * 1.5f)); var t = rt.gameObject.AddComponent<Text>();
            t.font = _font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.color = col; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        Image Panel(string n, Vector2 pos, Vector2 size, float v) { var im = Rt(n, transform, pos, size).gameObject.AddComponent<Image>(); im.color = G(v); im.raycastTarget = false; return im; }
        SensorLines Layer(string n, Transform parent) { var rt = Rt(n, parent, Vector2.zero, Vector2.one * 10f); var l = rt.gameObject.AddComponent<SensorLines>(); l.raycastTarget = false; l.color = Color.white; return l; }
        void Make()
        {
            Panel("Back", Vector2.zero, _size, 0.018f);
            float mapH = _size.y - HeaderH;
            _clip = Rt("Map", transform, new Vector2(0f, -HeaderH * 0.5f), new Vector2(_size.x - 12f, mapH - 8f)); _clip.gameObject.AddComponent<RectMask2D>();
            _grid = Layer("Grid", _clip); _shell = Layer("Shell", _clip); _still = Rt("Scroll", _clip, Vector2.zero, Vector2.one * 10f); _ground = Layer("Ground", _still); _live = Layer("Live", _clip);
            _text = Rt("Tags", _clip, Vector2.zero, Vector2.one * 10f); _top = Layer("Markers", _clip);       // the markers and their two labels are above everything
            // the header: the one line of text a glance takes in, with a rule under it
            Panel("HeaderBar", new Vector2(0f, _size.y * 0.5f - HeaderH * 0.5f), new Vector2(_size.x, HeaderH), 0.11f);
            Panel("Rule", new Vector2(0f, _size.y * 0.5f - HeaderH), new Vector2(_size.x, 4f), 0.85f);
            _head = Label("Header", transform, 46, G(0.95f));
            _head.rectTransform.sizeDelta = new Vector2(_size.x - 60f, HeaderH); _head.rectTransform.anchoredPosition = new Vector2(0f, _size.y * 0.5f - HeaderH * 0.5f);
            _l7 = Label("Label7", _clip, 64, G(1f)); _l7.text = "7"; _lRat = Label("LabelRatwing", _clip, 38, G(1f)); _lRat.text = "RATWING";
            _l7.rectTransform.pivot = _lRat.rectTransform.pivot = new Vector2(0f, 0.5f);
            // the display's own grid, the same on every world
            float hx = _size.x * 0.5f, hy = mapH * 0.5f;
            for (float x = -hx + 46f; x < hx; x += 92f) _grid.Add(new Vector2(x, -hy), new Vector2(x, hy), 1.5f, 0.10f);
            for (float y = -hy + 46f; y < hy; y += 92f) _grid.Add(new Vector2(-hx, y), new Vector2(hx, y), 1.5f, 0.10f);
            _grid.Done();
        }
        static Color G(float v) => new Color(v, v, v, 1f);

        // ------------------------------------------------------------------------------------ level -> map
        Vector3 UpDir => _feed != null ? _feed.Up.normalized : Vector3.forward;
        Vector3 RightDir => Vector3.Cross(Vector3.up, UpDir);
        Vector2 M(Vector3 w) => new Vector2(Vector3.Dot(w, RightDir), Vector3.Dot(w, UpDir));
        Vector2 C(Vector3 w) => (M(w) - _viewMin) * _scale - _clip.sizeDelta * 0.5f;

        /// <summary>A cut to the display begins: its outline is traced again from the level as it is now.</summary>
        public void Refresh(Feed feed, Vector3 about)
        {
            _feed = feed ?? Default(); _head.text = _feed.Header; _builtAt = about; _built = true;
            _scale = _clip.sizeDelta.y / Mathf.Max(10f, _feed.Span);
            if (_feed.Fit.HasValue)
            {
                Vector2 a = M(new Vector3(_feed.Fit.Value.xMin, 0f, _feed.Fit.Value.yMin)), b = M(new Vector3(_feed.Fit.Value.xMax, 0f, _feed.Fit.Value.yMax));
                var lo = Vector2.Min(a, b); var size = Vector2.Max(a, b) - lo; float edge = _feed.Shell ? 0.86f : 0.96f;
                _scale = Mathf.Min(_clip.sizeDelta.x * edge / size.x, _clip.sizeDelta.y * edge / size.y);
                _viewMin = lo + size * 0.5f - _clip.sizeDelta * 0.5f / _scale;
            }
            ShellBands(_feed.Linked && _feed.Shell);
            _ground.Clear();
            if (_feed.Linked)
            {
                var segs = new List<Vector3>();
                float halfW = _clip.sizeDelta.x / _scale;
                var area = _feed.Area ?? new Rect(about.x - halfW * 0.75f, about.z - _feed.Span * 0.8f, halfW * 1.5f, _feed.Span * 1.9f);
                var surf = _feed.Surface; var levels = _feed.Levels;
                if (surf == null && CameraOccluders.Ready)
                {
                    float y0 = about.y; surf = (x, z) => CameraOccluders.Raycast(new Vector3(x, y0 + 14f, z), Vector3.down, 60f, out var h) ? h.point.y : y0 - 45f;
                    levels = new[] { y0 - 20f, y0 - 8f, y0 - 3f, y0 + 1.2f, y0 + 4f, y0 + 8f, y0 + 12f };
                }
                if (surf != null && levels != null)
                {
                    Contour(surf, area, _feed.SurfaceStep, levels, segs);
                    for (int i = 0; i + 1 < segs.Count; i += 2) _ground.Add(M(segs[i]) * _scale, M(segs[i + 1]) * _scale, 2.4f, 0.30f);
                    segs.Clear();
                }
                float py = about.y;
                Contour((x, z) => Walk(x, z, py) ? 1f : 0f, area, _feed.Step, new[] { 0.5f }, segs);
                for (int i = 0; i + 1 < segs.Count; i += 2) _ground.Add(M(segs[i]) * _scale, M(segs[i + 1]) * _scale, 5f, 0.80f);
            }
            _ground.Done();
        }
        /// <summary>The shell: the floor of the city bends up on every side - five nested egg-shaped bands closing up toward the edge of
        /// the display (as it rises, the bands come closer together), joined by ribs.</summary>
        void ShellBands(bool on)
        {
            _shell.Clear();
            if (on)
            {
                var h = _clip.sizeDelta * 0.5f - Vector2.one * 5f; var k = new[] { 1f, 0.984f, 0.963f, 0.937f, 0.905f }; const int n = 96;
                Vector2 E(float a, float s) { float c = Mathf.Cos(a), q = Mathf.Sin(a); return new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.34f) * h.x, Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.34f) * h.y) * s; }
                for (int b = 0; b < k.Length; b++) for (int i = 0; i < n; i++) _shell.Add(E(i * Mathf.PI * 2f / n, k[b]), E((i + 1) * Mathf.PI * 2f / n, k[b]), 6.5f - b, 0.78f - b * 0.12f);
                for (int i = 0; i < 40; i++) { float a = (i + 0.5f) * Mathf.PI * 2f / 40f; _shell.Add(E(a, k[4]), E(a, k[0]), 2.5f, 0.42f); }
            }
            _shell.Done();
        }
        static bool Walk(float x, float z, float y)
        {
            foreach (var zn in Ground.Zones) if (zn.Enabled && zn.Contains(x, z) && Mathf.Abs(zn.HeightAt(x, z) - y) < 14f) return true;
            return false;
        }
        static Feed Default()
        {
            string n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string h = n == "Europa" ? "SONAR — UNDER THE ICE" : n == "Mars" ? "SENSORS — MARS SURFACE" : n == "Asteroid" ? "SENSORS — THE ASTEROID" : n == "Venus" ? "SENSORS — VENUS SURFACE"
                     : n == "Cattalus" ? "SENSORS — CATTALUS" : n == "Chapter1" || n == "Finale" ? "SENSORS — THE MOON" : "SENSORS";
            return new Feed { Header = h };
        }

        /// <summary>Contour lines of f over an area (marching squares): pairs of level points.</summary>
        public static void Contour(Func<float, float, float> f, Rect a, float step, float[] levels, List<Vector3> segs)
        {
            int nx = Mathf.Clamp(Mathf.CeilToInt(a.width / step), 2, 260), nz = Mathf.Clamp(Mathf.CeilToInt(a.height / step), 2, 260);
            float sx = a.width / nx, sz = a.height / nz; var v = new float[(nx + 1) * (nz + 1)];
            for (int z = 0; z <= nz; z++) for (int x = 0; x <= nx; x++) v[z * (nx + 1) + x] = f(a.x + x * sx, a.y + z * sz);
            var e = new Vector3[4];
            foreach (var lv in levels)
                for (int z = 0; z < nz; z++)
                    for (int x = 0; x < nx; x++)
                    {
                        float v00 = v[z * (nx + 1) + x], v10 = v[z * (nx + 1) + x + 1], v01 = v[(z + 1) * (nx + 1) + x], v11 = v[(z + 1) * (nx + 1) + x + 1]; int n = 0;
                        bool b00 = v00 < lv, b10 = v10 < lv, b01 = v01 < lv, b11 = v11 < lv;
                        float x0 = a.x + x * sx, z0 = a.y + z * sz;
                        if (b00 != b10) e[n++] = new Vector3(x0 + sx * Mathf.InverseLerp(v00, v10, lv), 0f, z0);
                        if (b10 != b11) e[n++] = new Vector3(x0 + sx, 0f, z0 + sz * Mathf.InverseLerp(v10, v11, lv));
                        if (b01 != b11) e[n++] = new Vector3(x0 + sx * Mathf.InverseLerp(v01, v11, lv), 0f, z0 + sz);
                        if (b00 != b01) e[n++] = new Vector3(x0, 0f, z0 + sz * Mathf.InverseLerp(v00, v01, lv));
                        for (int k = 0; k + 1 < n; k += 2) { segs.Add(e[k]); segs.Add(e[k + 1]); }
                    }
        }

        // ------------------------------------------------------------------------------------ every frame
        /// <summary>Ratwing's place now (called every frame, shown or not, so the trail is the path he really took).</summary>
        public void Track(Vector3? rat)
        {
            float t = Time.time;
            if (!rat.HasValue) { _trail.Clear(); return; }
            if (_trail.Count > 0 && (_trail[_trail.Count - 1].p - rat.Value).magnitude > 60f) _trail.Clear();
            if (_trail.Count == 0 || t - _trail[_trail.Count - 1].t > 0.2f) _trail.Add((rat.Value, t));
            while (_trail.Count > 0 && t - _trail[0].t > 9f) _trail.RemoveAt(0);
        }
        /// <summary>Where a place in the level is on the glass (a world point).</summary>
        public Vector3 WorldOf(Vector3 level) => transform.TransformPoint(_clip.anchoredPosition + C(level));
        /// <summary>His paw on the glass: rings run out from the touch.</summary>
        public void Ripple(Vector3 world) { _ripple = (Vector2)transform.InverseTransformPoint(world) - _clip.anchoredPosition; _rippleT = 0f; }

        public void Show(Vector3 seven, Vector3? rat)
        {
            if (!_built) Refresh(null, seven);
            float t = Time.time; _rippleT += Time.deltaTime;
            var track = rat ?? seven;
            if (!_feed.Fit.HasValue)
            {
                if (_feed.Area == null && new Vector2(track.x - _builtAt.x, track.z - _builtAt.z).magnitude > 25f) Refresh(_feed, track);
                // the tracked marker sits low on the map; the map scrolls under it
                var anchor = new Vector2(Anchor.x * _size.x - (_size.x - _clip.sizeDelta.x) * 0.5f, Anchor.y * _size.y);
                _viewMin = M(track) - anchor / _scale;
            }
            _still.anchoredPosition = -_viewMin * _scale - _clip.sizeDelta * 0.5f;
            _live.Clear(); _top.Clear(); _taken.Clear();
            _l7.enabled = _feed.Linked; RatShown = _feed.Linked && rat.HasValue; _lRat.enabled = RatShown;
            int nl = 0;
            if (_feed.Linked)
            {
                if (_feed.Lines != null) { var ls = _feed.Lines(); for (int i = 0; i + 1 < ls.Count; i += 2) _live.Add(C(ls[i]), C(ls[i + 1]), 5f, 0.80f); }
                if (_feed.Bars != null) foreach (var b in _feed.Bars()) Barrier(C(b.A), C(b.B), b.Closed);
                var pts = _feed.Points != null ? _feed.Points() : null;
                if (pts != null) foreach (var p in pts) Take(C(p.At), new Vector2(64f, 64f));
                // the places' labels: each in its own free spot, on a dark plate, joined to its icon by a thin line
                if (pts != null)
                    foreach (var p in pts)
                    {
                        var c = C(p.At);
                        if (!string.IsNullOrEmpty(p.Label))
                        {
                            var size = TextSize(p.Label, 30); var at = Inside(c + p.LabelAt, size); Take(at + new Vector2(size.x * 0.5f, 0f), size);
                            var near = new Vector2(Mathf.Clamp(c.x, at.x - 5f, at.x + size.x + 5f), Mathf.Clamp(c.y, at.y - size.y * 0.5f, at.y + size.y * 0.5f));
                            _live.Add(near, c + (near - c).normalized * 36f, 2.5f, p.Lit ? 0.75f : 0.45f);
                            Plate(_live, at, size); Tag(nl++, at, p.Label, p.Lit ? 1f : 0.72f);
                        }
                        Icon(c, p, t);
                    }
                Vector2 s7 = C(seven), sr = rat.HasValue ? C(rat.Value) : Vector2.zero;
                // the two markers never sit on top of each other: hers is drawn last, his steps aside with a line to his real place
                if (RatShown && (s7 - sr).magnitude < 88f) { var real = sr; var away = sr - s7; if (away.sqrMagnitude < 1f) away = new Vector2(0.6f, 0.8f); sr = Keep(s7 + away.normalized * 92f, 66f); _top.Add(real, sr, 3f, 0.8f); }
                Take(s7, new Vector2(70f, 70f)); if (RatShown) Take(sr, new Vector2(116f, 76f));
                if (RatShown) { RatIcon(sr, t); Free(_lRat, sr, "RATWING", 38, 74f, 56f); }
                SevenIcon(s7, t); Free(_l7, s7, "7", 64, 46f, 52f);
            }
            else { float y = -_clip.sizeDelta.y * 0.5f + Mathf.Repeat(t * 0.22f, 1f) * _clip.sizeDelta.y; _live.Add(new Vector2(-_size.x, y), new Vector2(_size.x, y), 3f, 0.35f); }
            for (int i = nl; i < _labels.Count; i++) _labels[i].enabled = false;
            if (_rippleT < 0.8f)
            {
                float u = _rippleT / 0.8f;
                foreach (var k in new[] { 0f, 0.28f }) if (u > k) Circle(_ripple, 16f + 100f * (u - k), 6f, 1f - u, 28);
            }
            _live.Done(); _top.Done();
        }
        // ---- labels that never cover each other
        readonly List<Rect> _taken = new List<Rect>();
        void Take(Vector2 c, Vector2 size) => _taken.Add(new Rect(c - size * 0.5f, size));
        static Vector2 TextSize(string s, int font) => new Vector2(s.Length * font * 0.69f, font * 1.15f);
        Vector2 Keep(Vector2 p, float r) { var h = _clip.sizeDelta * 0.5f - Vector2.one * r; return new Vector2(Mathf.Clamp(p.x, -h.x, h.x), Mathf.Clamp(p.y, -h.y, h.y)); }
        /// <summary>A label (its left edge's middle) kept on the map.</summary>
        Vector2 Inside(Vector2 at, Vector2 size) { var h = _clip.sizeDelta * 0.5f - Vector2.one * 12f; return new Vector2(Mathf.Clamp(at.x, -h.x, h.x - size.x), Mathf.Clamp(at.y, -h.y + size.y * 0.5f, h.y - size.y * 0.5f)); }
        void Plate(SensorLines on, Vector2 at, Vector2 size)
        {
            float x0 = at.x - 7f, x1 = at.x + size.x + 5f, y0 = at.y - size.y * 0.5f, y1 = at.y + size.y * 0.5f;
            on.Poly(0.018f, new[] { new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0) });
        }
        /// <summary>A marker's label goes to the side of it where nothing else is (right, left, above, below, the corners).</summary>
        void Free(Text label, Vector2 c, string s, int font, float dx, float dy)
        {
            var size = TextSize(s, font); Vector2 best = c; float bestHit = float.MaxValue;
            foreach (var o in new[] { new Vector2(dx, 0f), new Vector2(-dx - size.x, 0f), new Vector2(dx * 0.7f, dy), new Vector2(dx * 0.7f, -dy), new Vector2(-dx * 0.7f - size.x, dy), new Vector2(-dx * 0.7f - size.x, -dy), new Vector2(-size.x * 0.5f, dy * 1.45f), new Vector2(-size.x * 0.5f, -dy * 1.45f), new Vector2(dx * 1.6f, dy * 1.5f), new Vector2(-dx * 1.6f - size.x, -dy * 1.5f) })
            {
                var at = Inside(c + o, size); var r = new Rect(at.x - 6f, at.y - size.y * 0.5f, size.x + 12f, size.y); float hit = (at - c - o).magnitude * 20f;
                foreach (var q in _taken) { float w = Mathf.Min(q.xMax, r.xMax) - Mathf.Max(q.xMin, r.xMin), h = Mathf.Min(q.yMax, r.yMax) - Mathf.Max(q.yMin, r.yMin); if (w > 0f && h > 0f) hit += w * h; }
                if (hit < bestHit - 1f) { bestHit = hit; best = at; }
            }
            Plate(_top, best, size); Take(best + new Vector2(size.x * 0.5f, 0f), size); label.rectTransform.anchoredPosition = best;
        }
        void Tag(int i, Vector2 at, string s, float v)
        {
            while (_labels.Count <= i) { var l = Label("Tag", _text, 30, G(0.9f)); l.rectTransform.pivot = new Vector2(0f, 0.5f); _labels.Add(l); }
            var t = _labels[i]; t.enabled = true; t.text = s; t.color = G(v); t.rectTransform.anchoredPosition = at;
        }
        void Ring(SensorLines on, Vector2 c, float r, float w, float v, int n = 28)
        {
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; on.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r, w, v); }
        }
        void Dot(SensorLines on, Vector2 c, float r, float v)
        {
            var p = new Vector2[16]; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; p[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            on.Poly(v, p);
        }
        void Circle(Vector2 c, float r, float w, float v, int n = 24)
        {
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; _live.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r, w, v); }
        }
        void Disc(Vector2 c, float r, float v) => Dot(_live, c, r, v);
        void SevenIcon(Vector2 c, float t)
        {
            float u = Mathf.Repeat(t * 0.9f, 1f);
            Dot(_top, c, 30f, 0.02f); Dot(_top, c, 16f + 2.5f * Mathf.Sin(t * 5f), 1f); Ring(_top, c, 28f, 6.5f, 1f); Ring(_top, c, 32f + 42f * u, 5f, 0.95f * (1f - u), 32);
        }
        static readonly Vector2[] Wing = { new Vector2(0f, 13f), new Vector2(9f, 24f), new Vector2(17f, 13f), new Vector2(50f, 31f), new Vector2(41f, 5f), new Vector2(32f, 10f), new Vector2(26f, -9f), new Vector2(16f, -1f), new Vector2(0f, -28f) };
        void RatIcon(Vector2 c, float t)
        {
            for (int i = 1; i < _trail.Count; i++) { float k = i / (float)_trail.Count; _live.Add(C(_trail[i - 1].p), C(_trail[i].p), 3f + 5f * k, 0.15f + 0.65f * k); }
            Dot(_top, c, 56f, 0.02f);
            float f = 1f + 0.10f * Mathf.Sin(t * 8f);
            // jagged wings (each half filled as a fan from his chest)
            foreach (var s in new[] { 1f, -1f })
                for (int i = 0; i + 1 < Wing.Length; i++)
                    _top.Poly(0.97f, new[] { c, c + new Vector2(Wing[i].x * s * f, Wing[i].y), c + new Vector2(Wing[i + 1].x * s * f, Wing[i + 1].y) });
            Ring(_top, c, 60f, 4f, 0.45f + 0.3f * Mathf.Sin(t * 4f), 28);
        }
        void Icon(Vector2 c, Point p, float t)
        {
            if (p.Ring) { Disc(c, 28f, 0.02f); Circle(c, 26f, 4f, p.Lit ? 1f : 0.6f); Circle(c, 16f, 3f, p.Lit ? 0.9f : 0.45f); return; }
            // a relay: its crystal - an outline with a crack while it is broken, filled with a halo and rays once restored
            var d = new[] { c + new Vector2(0f, 25f), c + new Vector2(14f, 0f), c + new Vector2(0f, -25f), c + new Vector2(-14f, 0f) };
            Disc(c, 29f, 0.02f);
            if (p.Lit)
            {
                _live.Poly(1f, d); Circle(c, 34f, 5f, 1f); Circle(c, 42f + 2f * Mathf.Sin(t * 3f), 2.5f, 0.5f);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var r = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); _live.Add(c + r * 47f, c + r * 57f, 4f, 0.8f); }
            }
            else
            {
                for (int i = 0; i < 4; i++) _live.Add(d[i], d[(i + 1) % 4], 4f, 0.6f);
                _live.Add(c + new Vector2(-5f, 13f), c + new Vector2(4f, 1f), 3f, 0.6f); _live.Add(c + new Vector2(4f, 1f), c + new Vector2(-3f, -13f), 3f, 0.6f);
            }
        }
        void Barrier(Vector2 a, Vector2 b, bool closed)
        {
            var d = b - a; float len = d.magnitude; if (len < 1e-3f) return;
            // long enough to read, whatever its size in the level
            var n = d / len; var mid = (a + b) * 0.5f; float L = Mathf.Max(len, 56f); a = mid - n * L * 0.5f; b = mid + n * L * 0.5f;
            var s = new Vector2(-n.y, n.x);
            if (closed) { _live.Add(a, b, 13f, 1f); foreach (var e in new[] { a, b }) _live.Add(e - s * 15f, e + s * 15f, 6f, 1f); return; }
            for (float x = 0f; x < L; x += 16f) _live.Add(a + n * x, a + n * Mathf.Min(L, x + 8f), 4f, 0.45f);
            foreach (var e in new[] { a, b }) _live.Add(e - s * 9f, e + s * 9f, 3f, 0.45f);
        }
    }
}
