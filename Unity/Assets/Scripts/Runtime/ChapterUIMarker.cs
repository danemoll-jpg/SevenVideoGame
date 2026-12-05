using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>
    /// QF55 (17): the subtitle panel sized to every caption (<see cref="CaptionFit"/>).
    /// QF55 (26): the objective marker, one implementation for every chapter on foot and on the bike (replaces QF13 9's small
    /// triangle). On screen: a pin ABOVE the objective - a glowing diamond ring with a bold downward chevron under it, a soft
    /// pulse, the distance under the chevron on a soft dark panel; it grows as she gets closer (within limits) and is lifted
    /// clear of the thing itself (flipped below it, chevron up, when there is no room above). Off screen / behind her: a bold
    /// arrow at the screen's edge pointing the way to turn, with the distance. Bright white with a dark rim and shadow (reads on
    /// fog and on black), strictly monochrome. Hidden in cutscenes, conversations, visions, videos, title cards, the pause menu
    /// and races; fades out within 2.5 m of the objective. The guide orbs (GuideOrb, QF48 8) call SetMarker through Drive and
    /// coexist: the pin sits above the last orb. Check runs log <c>OBJECTIVE MARKER (QF55 26)</c>.
    /// </summary>
    public partial class ChapterUI
    {
        // ---- QF55 (17): the subtitle panel --------------------------------------------------------------------------------
        public const int SubNameSize = 17, SubTextSize = 24; public const float SubY = 140f;
        string _subLaidText, _subLaidName; float _subLaidW = -1f, _subLaidScale = -1f; FontStyle _subLaidStyle;
        void LayoutSubtitle()
        {
            if (_subPanel == null) return;
            var canvasRt = (RectTransform)_subPanel.transform.parent;
            float cw = canvasRt.rect.width, scale = Mathf.Max(0.01f, _subText.pixelsPerUnit);
            if (cw < 10f) cw = 1280f;
            var b = CaptionFit.Subtitle(_font, _subName.text, SubNameSize, _subText.text, SubTextSize, _subText.fontStyle, cw, scale);
            ((RectTransform)_subPanel.transform).sizeDelta = new Vector2(b.W, b.H);
            var nr = (RectTransform)_subName.transform; nr.sizeDelta = new Vector2(Mathf.Max(1f, b.NameW), Mathf.Max(1f, b.NameH)); nr.anchoredPosition = new Vector2(0f, -CaptionFit.PadTop);
            var tr = (RectTransform)_subText.transform; tr.sizeDelta = new Vector2(Mathf.Max(1f, b.TextW), Mathf.Max(1f, b.TextH));
            tr.anchoredPosition = new Vector2(0f, -CaptionFit.PadTop - b.NameH - (b.NameH > 0f ? CaptionFit.Gap : 0f));
            _subLaidText = _subText.text; _subLaidName = _subName.text; _subLaidW = cw; _subLaidScale = scale; _subLaidStyle = _subText.fontStyle;
        }
        void SubtitleLate()
        {
            if (_subPanel == null) return;
            bool on = _subPanel.activeSelf;
            if (on)
            {
                // the canvas may only get its real size / scale after the first line (or the window changes): lay out again
                float cw = ((RectTransform)_subPanel.transform.parent).rect.width;
                if (_subText.text != _subLaidText || _subName.text != _subLaidName || _subText.fontStyle != _subLaidStyle || Mathf.Abs(cw - _subLaidW) > 0.5f || Mathf.Abs(_subText.pixelsPerUnit - _subLaidScale) > 0.001f) LayoutSubtitle();
                CaptionFit.Check("subtitle", (RectTransform)_subPanel.transform, _subText, _subName);
            }
            // QF23 (17) hints sit above the subtitles: above a two-line one too
            if (_hint != null)
            {
                float y = on ? Mathf.Max(232f, SubY + ((RectTransform)_subPanel.transform).rect.height + 30f) : 232f;
                var hr = (RectTransform)_hint.transform; if (Mathf.Abs(hr.anchoredPosition.y - y) > 0.5f) { hr.anchoredPosition = new Vector2(0f, y); if (_hintPanel != null) ((RectTransform)_hintPanel.transform).anchoredPosition = new Vector2(0f, y); }
            }
        }

        // ---- QF55 (26): the objective marker ------------------------------------------------------------------------------
        Vector3? _markAt;
        RectTransform _mk, _mkChevRt, _mkRingRt, _mkGlowRt, _mkArrowRt, _mkDistRt, _mkDistPanelRt;
        Image _mkGlow, _mkRing, _mkChev, _mkArrow, _mkDistPanel; Text _mkDist; CanvasGroup _mkGroup;
        /// <summary>Check runs: the marker's state this frame ("on screen" / "edge arrow" / "off").</summary>
        public string MarkerState { get; private set; } = "off";
        /// <summary>Why a set marker is not drawn this frame (null when drawn or not set): cutscene / conversation / vision / race ...</summary>
        public string MarkerHiddenWhy { get; private set; }
        public Vector2 MarkerScreen { get; private set; }
        public void SetMarker(Vector3? world) { Build(); _markAt = world; if (_mk == null) BuildMarker(); }

        const float CoverH = 1.6f;       // the pin starts above a point this far over the objective (the thing / the last guide orb)
        const float NearFade = 2.5f, NearFull = 4.0f;

        void BuildMarker()
        {
            var root = _hint.transform.parent;
            var go = new GameObject("ObjectiveMarker", typeof(RectTransform)); go.transform.SetParent(root, false);
            _mk = (RectTransform)go.transform; _mk.anchorMin = _mk.anchorMax = new Vector2(0.5f, 0.5f); _mk.pivot = new Vector2(0.5f, 0f); _mk.sizeDelta = new Vector2(10f, 10f);
            _mkGroup = go.AddComponent<CanvasGroup>(); _mkGroup.interactable = false; _mkGroup.blocksRaycasts = false;
            Image Img(string n, Sprite sp, Vector2 size)
            {
                var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(_mk, false);
                var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = size;
                var im = g.AddComponent<Image>(); im.sprite = sp; im.raycastTarget = false; return im;
            }
            _mkGlow = Img("Glow", GlowSprite(), new Vector2(84f, 84f)); _mkGlowRt = _mkGlow.rectTransform;
            _mkRing = Img("Ring", RingSprite(), new Vector2(40f, 40f)); _mkRingRt = _mkRing.rectTransform;
            _mkChev = Img("Chevron", ChevronSprite(), new Vector2(30f, 30f)); _mkChevRt = _mkChev.rectTransform;
            _mkArrow = Img("EdgeArrow", ArrowSprite(), new Vector2(52f, 52f)); _mkArrowRt = _mkArrow.rectTransform;
            _mkDistPanel = Panel(_mk, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(60f, 24f), 0.5f, true); _mkDistPanelRt = _mkDistPanel.rectTransform;
            _mkDist = MakeText(_mk, "", 18, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(140f, 24f)); _mkDist.fontStyle = FontStyle.Bold;
            _mkDist.horizontalOverflow = HorizontalWrapMode.Overflow;
            { var ol = _mkDist.GetComponent<Outline>(); if (ol != null) { ol.effectColor = new Color(0f, 0f, 0f, 0.85f); ol.effectDistance = new Vector2(1.2f, -1.2f); } }
            _mkDistRt = _mkDist.rectTransform; _mkDistRt.anchorMin = _mkDistRt.anchorMax = new Vector2(0.5f, 0f); _mkDistRt.pivot = new Vector2(0.5f, 0.5f);
            _mkGlow.transform.SetAsFirstSibling();
            go.SetActive(false);
        }

        float _herLookup = -9f; Transform _her;
        Vector3? HerPos()
        {
            if (_her == null && Time.unscaledTime - _herLookup > 1f) { _herLookup = Time.unscaledTime; var s = ChapterSeven.Live; _her = s != null ? s.transform : null; }
            return _her != null && _her.gameObject.activeInHierarchy ? _her.position : (Vector3?)null;
        }

        string HiddenWhy(Camera cam)
        {
            if (_fade != null && _fade.color.a > 0.5f) return "fade";
            if (_video != null && _video.enabled && _video.color.a > 0.1f) return "video";
            if (_title != null && _title.color.a > 0.3f) return "title card";
            if (PauseMenu.IsOpen) return "pause";
            if (VisionTouch.Open != null || QuietTime.On) return "vision";
            if (CattalusRace.AnyRunning) return "race";
            var cc = cam.GetComponent<ChapterCamera>(); if (cc != null && cc.RaceMode) return "race";
            bool control = true; try { control = MusicSystem.HasControl == null || MusicSystem.HasControl(); } catch { }
            if (!control) return DialoguePlayer.AnyBusy || SubtitleVisible ? "conversation" : "cutscene";
            return null;
        }

        void UpdateMarker()
        {
            if (_mk == null) return;
            var cam = Cam != null ? Cam : Camera.main;
            MarkerHiddenWhy = null;
            if (!_markAt.HasValue || cam == null) { HideMarker(); return; }
            string why = HiddenWhy(cam);
            if (why != null) { MarkerHiddenWhy = why; HideMarker(); Count(why); return; }

            var w = _markAt.Value;
            var canvasRt = (RectTransform)_mk.parent; var size = canvasRt.rect.size;
            if (size.x < 10f) { HideMarker(); return; }
            var her = HerPos();
            float dist = Vector3.Distance(her ?? cam.transform.position, w);
            float herFlat = her.HasValue ? Vector3.Distance(new Vector3(her.Value.x, 0f, her.Value.z), new Vector3(w.x, 0f, w.z)) : dist;
            float near = her.HasValue && Mathf.Abs(her.Value.y - w.y) < 3.5f ? herFlat : dist;
            float alpha = Mathf.InverseLerp(NearFade, NearFull, near);
            float dy = w.y - (her.HasValue ? her.Value.y + 1f : cam.transform.position.y - 1.5f);
            string info = dist >= 1000f ? $"{dist / 1000f:0.0} km" : $"{Mathf.Max(1f, dist):0} m";
            if (dy > 4f) info += "  ↑"; else if (dy < -4f) info += "  ↓";
            float s = Mathf.Lerp(1.3f, 0.85f, Mathf.InverseLerp(5f, 70f, dist));   // bigger the closer, within limits
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI * 0.7f);

            var vp = cam.WorldToViewportPoint(w);
            Vector2 ToCanvas(Vector3 v) => new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
            float hx = size.x * 0.5f, hy = size.y * 0.5f;
            bool onScreen = vp.z > 0.05f && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.05f && vp.y < 0.95f;
            _mk.gameObject.SetActive(true);
            _mkGroup.alpha = alpha;
            _mkDist.text = info;
            _mkDistPanelRt.sizeDelta = new Vector2(_mkDist.preferredWidth + 18f, 24f);
            Vector2 pos;
            if (onScreen)
            {
                var p = ToCanvas(vp);
                var tv = cam.WorldToViewportPoint(w + Vector3.up * CoverH);
                float lift = tv.z > 0.05f ? Mathf.Clamp(ToCanvas(tv).y - p.y, 0f, 150f) : 0f;
                float stackH = 80f * s;
                bool below = p.y + Mathf.Max(14f, lift + 6f) + stackH > hy - 6f;   // no room above it: under it, chevron pointing up
                _mkGlow.enabled = _mkRing.enabled = _mkChev.enabled = true; _mkArrow.enabled = false;
                _mk.localScale = Vector3.one * s;
                if (!below)
                {
                    pos = new Vector2(p.x, p.y + Mathf.Max(14f, lift + 6f));
                    _mk.pivot = new Vector2(0.5f, 0f);
                    _mkDistRt.anchoredPosition = new Vector2(0f, 12f); _mkDistPanelRt.anchoredPosition = _mkDistRt.anchoredPosition;
                    _mkChevRt.anchoredPosition = new Vector2(0f, 37f); _mkChevRt.localRotation = Quaternion.identity;
                    _mkRingRt.anchoredPosition = new Vector2(0f, 64f);
                }
                else
                {
                    pos = new Vector2(p.x, p.y - 14f);
                    _mk.pivot = new Vector2(0.5f, 0f);
                    _mkChevRt.anchoredPosition = new Vector2(0f, -15f); _mkChevRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
                    _mkRingRt.anchoredPosition = new Vector2(0f, -44f);
                    _mkDistRt.anchoredPosition = new Vector2(0f, -76f); _mkDistPanelRt.anchoredPosition = _mkDistRt.anchoredPosition;
                }
                pos.x = Mathf.Clamp(pos.x, -hx + 40f * s, hx - 40f * s);
                _mkRingRt.localScale = Vector3.one * (1f + 0.07f * pulse);
                _mkGlowRt.anchoredPosition = _mkRingRt.anchoredPosition; _mkGlow.color = new Color(1f, 1f, 1f, 0.22f + 0.28f * pulse);
                MarkerState = "on screen";
                if (Counting) { _mOn++; _rOn++; if (alpha < 0.99f) { _mNear++; _rNear++; } _mMinS = Mathf.Min(_mMinS, s); _mMaxS = Mathf.Max(_mMaxS, s);
                    // never over the thing: the pin's lowest drawn edge (or highest, below it) vs the objective point
                    float edge = below ? pos.y - 90f * s : pos.y; if (!below && edge < p.y + 8f || below && pos.y > p.y - 8f) { _mCover++; _rCover++; } }
            }
            else
            {
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (vp.z < 0.05f)
                {
                    // behind the camera: the arrow sits at the side she should turn to (low on that edge), never mirrored up / down
                    var local = cam.transform.InverseTransformPoint(w);
                    d = new Vector2(local.x >= 0f ? 1f : -1f, -0.3f);
                }
                if (d.sqrMagnitude < 1e-6f) d = Vector2.right;
                d.Normalize();
                float ex = hx - 44f, ey = hy - 50f;
                float k = Mathf.Min(ex / Mathf.Max(1e-4f, Mathf.Abs(d.x)), ey / Mathf.Max(1e-4f, Mathf.Abs(d.y)));
                pos = d * k;
                _mkGlow.enabled = _mkRing.enabled = _mkChev.enabled = false; _mkArrow.enabled = true;
                _mk.localScale = Vector3.one; _mk.pivot = new Vector2(0.5f, 0f);
                _mkArrowRt.anchoredPosition = Vector2.zero;
                _mkArrowRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                _mkArrowRt.localScale = Vector3.one * (1f + 0.08f * pulse);
                float off = 34f + Mathf.Abs(d.x) * _mkDistPanelRt.sizeDelta.x * 0.5f + Mathf.Abs(d.y) * 14f;   // the label inward, clear of the arrow
                _mkDistRt.anchoredPosition = -d * off; _mkDistPanelRt.anchoredPosition = _mkDistRt.anchoredPosition;
                MarkerState = "edge arrow";
                if (Counting) { _mEdge++; _rEdge++; }
            }
            _mk.anchoredPosition = pos;
            MarkerScreen = pos;
        }
        void HideMarker() { MarkerState = "off"; if (_mk != null && _mk.gameObject.activeSelf) _mk.gameObject.SetActive(false); }

        // ---- the check (OBJECTIVE MARKER (QF55 26)) ------------------------------------------------------------------------
        static bool Counting => DemoBoot.CaptureDir != null;
        static int _mOn, _mEdge, _mNear, _mCover, _rOn, _rEdge, _rNear, _rCover; static float _mMinS = 9f, _mMaxS;
        static readonly Dictionary<string, int> _mWhy = new Dictionary<string, int>(), _rWhy = new Dictionary<string, int>();
        static void Count(string why)
        {
            if (!Counting) return;
            _mWhy[why] = _mWhy.TryGetValue(why, out var n) ? n + 1 : 1; _rWhy[why] = _rWhy.TryGetValue(why, out var r) ? r + 1 : 1;
        }
        static string Why(Dictionary<string, int> d) { var l = new List<string>(); int all = 0; foreach (var kv in d) { l.Add($"{kv.Key} {kv.Value}"); all += kv.Value; } return $"{all}{(l.Count > 0 ? " (" + string.Join(", ", l) + ")" : "")}"; }
        /// <summary>The marker's frames: drawn on screen / as the edge arrow / hidden while one was set (by reason). Null if no marker was set.</summary>
        public static string MarkerSummary(string scope, bool run)
        {
            int on = run ? _rOn : _mOn, edge = run ? _rEdge : _mEdge, near = run ? _rNear : _mNear, cover = run ? _rCover : _mCover; var why = run ? _rWhy : _mWhy;
            if (on + edge == 0 && why.Count == 0) return null;
            return $"OBJECTIVE MARKER (QF55 26) {scope}: frames on screen {on} (faded at the objective {near}), edge arrow {edge}, hidden while set {Why(why)}"
                + (run ? "" : $", size x{(_mMinS > 8f ? 0f : _mMinS):0.00}-x{_mMaxS:0.00}") + $", pin over the objective point {cover} (must be 0)";
        }
        public static void ReportMarker(string scene)
        {
            var s = MarkerSummary(scene, false);
            if (s != null) { if (ChapterCapture.I != null) ChapterCapture.I.Log(s); else Debug.Log("[Seven] " + s); }
            _mOn = _mEdge = _mNear = _mCover = 0; _mMinS = 9f; _mMaxS = 0f; _mWhy.Clear();
        }

        // ---- the sprites (generated once; white core, dark rim + shadow, alpha anti-aliased) ------------------------------------
        static Sprite _sRing, _sChev, _sArrow, _sGlow;
        delegate float Sdf(float x, float y);
        static Sprite ShapeSprite(int n, Sdf sd, float rim)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = sd(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f);
                    float core = Mathf.Clamp01(0.5f - d);
                    float dark = Mathf.Max(Mathf.Clamp01((rim - d) / 1.2f) * 0.9f, Mathf.Clamp01(1f - (d - rim) / (rim * 1.6f)) * 0.35f);
                    float a = core + (1f - core) * dark;
                    byte g = (byte)(a > 1e-4f ? 255f * core / a : 0f);
                    px[y * n + x] = new Color32(g, g, g, (byte)(255f * Mathf.Clamp01(a)));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / Mathf.Max(1e-6f, vx * vx + vy * vy));
            float dx = wx - vx * t, dy = wy - vy * t; return Mathf.Sqrt(dx * dx + dy * dy);
        }
        static float Poly(float x, float y, Vector2[] p)
        {
            float d = float.MaxValue; bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                d = Mathf.Min(d, Seg(x, y, p[j].x, p[j].y, p[i].x, p[i].y));
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            }
            return inside ? -d : d;
        }
        static Sprite RingSprite()
        {
            if (_sRing != null) return _sRing; const int N = 96; const float S2 = 1.41421356f;
            float R = N * 0.38f, T = N * 0.10f, C = N * 0.11f;
            _sRing = ShapeSprite(N, (x, y) =>
            {
                float l1 = Mathf.Abs(x) + Mathf.Abs(y);
                float ring = Mathf.Max((l1 - R) / S2, -((l1 - (R - T * S2)) / S2));
                float dot = (l1 - C) / S2;
                return Mathf.Min(ring, dot);
            }, N * 0.06f);
            return _sRing;
        }
        static Sprite ChevronSprite()
        {
            if (_sChev != null) return _sChev; const int N = 96;
            float ax = -N * 0.32f, ay = N * 0.14f, bx = 0f, by = -N * 0.18f, cx = N * 0.32f, half = N * 0.085f;
            _sChev = ShapeSprite(N, (x, y) => Mathf.Min(Seg(x, y, ax, ay, bx, by), Seg(x, y, bx, by, cx, ay)) - half, N * 0.06f);
            return _sChev;
        }
        static Sprite ArrowSprite()
        {
            if (_sArrow != null) return _sArrow; const int N = 96;
            var p = new[] { new Vector2(0f, N * 0.40f), new Vector2(N * 0.33f, -N * 0.30f), new Vector2(0f, -N * 0.13f), new Vector2(-N * 0.33f, -N * 0.30f) };
            System.Array.Reverse(p);
            _sArrow = ShapeSprite(N, (x, y) => Poly(x, y, p), N * 0.06f);
            return _sArrow;
        }
        static Sprite GlowSprite()
        {
            if (_sGlow != null) return _sGlow; const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float r = new Vector2(x + 0.5f - N * 0.5f, y + 0.5f - N * 0.5f).magnitude / (N * 0.5f);
                    float a = Mathf.Clamp01(1f - r); a *= a;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255f * a));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            _sGlow = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return _sGlow;
        }
    }
}
