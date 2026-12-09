using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>Round 20: one player's HUD on that player's camera (Screen Space - Camera: it fills that camera's viewport, so split
    /// screen gets one per half): position, lap, race time, speed, the held pickup with its button, the countdown, the finish card,
    /// the finish bar (QF68). No captions in a race (QF68, Dan): the voices play, nothing is written.
    /// Monochrome, every text on a soft dark panel with a shadow (ChapterUI's rule). Controller buttons only.</summary>
    public class GcHud : MonoBehaviour
    {
        public GcGame Game; public GcRacer R; Text _pos, _lap, _time, _speed, _item, _center, _note, _warn, _toGo; Image _itemBox, _icon, _fade; int _players; float _fadeT;
        float _noteUntil; Font _font;
        public static GcHud Make(Camera cam, GcGame game, GcRacer r, int players)
        {
            var go = new GameObject("Hud_" + cam.name);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = players > 1 ? 0.5f : 1f;
            var h = go.AddComponent<GcHud>(); h.Game = game; h.R = r; h._players = players; h.Build();
            r.Event += h.OnEvent;
            return h;
        }
        Text T(string name, Vector2 anchor, Vector2 pos, int size, TextAnchor al, Vector2 box, bool panel = true)
        {
            var root = new GameObject(name, typeof(RectTransform)); root.transform.SetParent(transform, false);
            var rt = (RectTransform)root.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = box;
            if (panel) { var im = root.AddComponent<Image>(); im.color = new Color(0f, 0f, 0f, 0.42f); im.raycastTarget = false; }
            var tg = new GameObject("Text", typeof(RectTransform)); tg.transform.SetParent(root.transform, false); var tr = (RectTransform)tg.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(10, 2); tr.offsetMax = new Vector2(-10, -2);
            var t = tg.AddComponent<Text>(); t.font = _font; t.fontSize = size; t.alignment = al; t.color = new Color(0.96f, 0.96f, 0.96f); t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = tg.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.8f); sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }
        void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _pos = T("Position", new Vector2(0f, 1f), new Vector2(18f, -14f), 46, TextAnchor.MiddleLeft, new Vector2(190f, 64f));
            _lap = T("Lap", new Vector2(1f, 1f), new Vector2(-18f, -14f), 28, TextAnchor.MiddleRight, new Vector2(220f, 44f));
            _time = T("Time", new Vector2(1f, 1f), new Vector2(-18f, -64f), 22, TextAnchor.MiddleRight, new Vector2(220f, 34f));
            _speed = T("Speed", new Vector2(1f, 0f), new Vector2(-18f, 16f), 30, TextAnchor.MiddleRight, new Vector2(200f, 46f));
            _item = T("Item", new Vector2(0f, 0f), new Vector2(18f, 16f), 24, TextAnchor.MiddleLeft, new Vector2(270f, 64f));
            _itemBox = _item.transform.parent.GetComponent<Image>();
            ((RectTransform)_item.transform).offsetMin = new Vector2(76f, 2f);
            // QF53 (3): the held pickup's own icon, left of its name
            { var ig = new GameObject("Icon", typeof(RectTransform)); ig.transform.SetParent(_item.transform.parent, false); var irt = (RectTransform)ig.transform; irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.pivot = new Vector2(0f, 0.5f); irt.anchoredPosition = new Vector2(10f, 0f); irt.sizeDelta = new Vector2(52f, 52f); _icon = ig.AddComponent<Image>(); _icon.raycastTarget = false; _icon.preserveAspect = true; }
            // QF53 (3): the Seeker's warning for the leader (top centre, under the note)
            _warn = T("SeekerWarning", new Vector2(0.5f, 1f), new Vector2(0f, -62f), 26, TextAnchor.MiddleCenter, new Vector2(340f, 44f));
            // QF53 (8): a short fade while a racer is put back on the track
            { var fg = new GameObject("ResetFade", typeof(RectTransform)); fg.transform.SetParent(transform, false); fg.transform.SetAsFirstSibling(); var frt = (RectTransform)fg.transform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero; _fade = fg.AddComponent<Image>(); _fade.color = new Color(0f, 0f, 0f, 0f); _fade.raycastTarget = false; }
            _center = T("Center", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), 72, TextAnchor.MiddleCenter, new Vector2(520f, 110f));
            BuildFinishBar();   // QF68 (Dan): no captions in a race - the bottom centre shows how far it is to the finish
            _note = T("Note", new Vector2(0.5f, 1f), new Vector2(0f, -16f), 22, TextAnchor.MiddleCenter, new Vector2(460f, 38f));
        }
        // ---- QF68 (Dan): race captions are gone (unreadable while driving). In their place, bottom centre: how close she is to the
        // finish - one line for the whole race (lap marks on it, the chequered finish at its right end), her marker riding along it,
        // the other racers as small grey dots, and the distance left beside the flag.
        public const float BarLen = 460f, BarX0 = -290f;
        RectTransform _barFill, _me; readonly System.Collections.Generic.List<RectTransform> _dots = new System.Collections.Generic.List<RectTransform>();
        RectTransform _barRoot; int _ticksFor = -1; readonly System.Collections.Generic.List<GameObject> _ticks = new System.Collections.Generic.List<GameObject>();
        public float BarFraction { get; private set; } public float MetresToGo { get; private set; }
        static Sprite _checker;
        RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color c, Vector2 pivot)
        {
            var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false);
            var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var im = g.AddComponent<Image>(); im.color = c; im.raycastTarget = false; return rt;
        }
        void BuildFinishBar()
        {
            var root = new GameObject("FinishBar", typeof(RectTransform)); root.transform.SetParent(transform, false);
            _barRoot = (RectTransform)root.transform; _barRoot.anchorMin = _barRoot.anchorMax = _barRoot.pivot = new Vector2(0.5f, 0f);
            _barRoot.anchoredPosition = new Vector2(0f, 18f); _barRoot.sizeDelta = new Vector2(620f, 42f);
            var bg = root.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.58f);   // a little darker than the other panels: the white track lines run behind it bg.raycastTarget = false;
            Box("Track", root.transform, new Vector2(BarX0, 0f), new Vector2(BarLen, 4f), new Color(0.45f, 0.45f, 0.45f, 0.9f), new Vector2(0f, 0.5f));
            _barFill = Box("Done", root.transform, new Vector2(BarX0, 0f), new Vector2(0f, 4f), new Color(0.95f, 0.95f, 0.95f, 1f), new Vector2(0f, 0.5f));
            // the finish: a small chequered flag square at the line's end
            if (_checker == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) tex.SetPixel(x, y, ((x + y) & 1) == 0 ? Color.white : new Color(0.08f, 0.08f, 0.08f, 1f));
                tex.Apply(); _checker = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }
            Box("FlagPole", root.transform, new Vector2(BarX0 + BarLen, -11f), new Vector2(2f, 24f), new Color(0.9f, 0.9f, 0.9f, 1f), new Vector2(0.5f, 0f));
            var flag = Box("Flag", root.transform, new Vector2(BarX0 + BarLen + 1f, 13f), new Vector2(18f, 14f), Color.white, new Vector2(0f, 1f));
            flag.GetComponent<Image>().sprite = _checker;
            _toGo = T("ToGo", new Vector2(0.5f, 0f), new Vector2(0f, 0f), 20, TextAnchor.MiddleRight, new Vector2(96f, 30f), false);
            var tg = (RectTransform)_toGo.transform.parent; tg.SetParent(root.transform, false); tg.anchorMin = tg.anchorMax = new Vector2(0.5f, 0.5f);
            tg.pivot = new Vector2(1f, 0.5f); tg.anchoredPosition = new Vector2(306f, 0f);
            // her marker: a white diamond with a dark rim, above the dots
            var rim = Box("Me", root.transform, new Vector2(BarX0, 0f), new Vector2(16f, 16f), new Color(0f, 0f, 0f, 0.85f), new Vector2(0.5f, 0.5f));
            rim.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Box("Fill", rim, Vector2.zero, new Vector2(11f, 11f), Color.white, new Vector2(0.5f, 0.5f));
            _me = rim;
        }
        void EnsureTicks(int laps)
        {
            if (_ticksFor == laps) return; _ticksFor = laps;
            foreach (var g in _ticks) Destroy(g); _ticks.Clear();
            for (int k = 1; k < laps; k++)
            {
                var t = Box("LapMark" + k, _barRoot, new Vector2(BarX0 + BarLen * k / laps, 0f), new Vector2(2f, 12f), new Color(0.7f, 0.7f, 0.7f, 0.9f), new Vector2(0.5f, 0.5f));
                t.SetSiblingIndex(2); _ticks.Add(t.gameObject);
            }
        }
        float RaceFraction(GcRacer r, float total)
        {
            if (r.Finished) return 1f;
            return Mathf.Clamp01(r.Distance / total);
        }
        void UpdateFinishBar()
        {
            int laps = Mathf.Max(1, Game.Laps); float total = Mathf.Max(1f, Game.Track.Length * laps);
            EnsureTicks(laps);
            float f = RaceFraction(R, total); BarFraction = f; MetresToGo = R.Finished ? 0f : Mathf.Max(0f, total - Mathf.Max(0f, R.Distance));
            _barFill.sizeDelta = new Vector2(BarLen * f, 4f);
            _me.anchoredPosition = new Vector2(BarX0 + BarLen * f, 0f);
            float m = MetresToGo;
            _toGo.text = R.Finished ? "" : m >= 1000f ? $"{m / 1000f:0.0} km" : $"{Mathf.CeilToInt(m / 10f) * 10} m";
            // the others: small grey dots (drawn under her marker)
            int n = 0;
            foreach (var o in Game.Racers)
            {
                if (o == R) continue;
                if (n >= _dots.Count) { var d = Box("Rival", _barRoot, Vector2.zero, new Vector2(9f, 9f), new Color(0.78f, 0.78f, 0.78f, 1f), new Vector2(0.5f, 0.5f)); var ol = d.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0f, 0f, 0.9f); ol.effectDistance = new Vector2(1.5f, -1.5f); _dots.Add(d); }
                var dot = _dots[n++]; dot.gameObject.SetActive(true);
                dot.anchoredPosition = new Vector2(BarX0 + BarLen * RaceFraction(o, total), 0f);
                dot.SetSiblingIndex(_me.GetSiblingIndex());   // just under her marker
            }
            for (int i = n; i < _dots.Count; i++) _dots[i].gameObject.SetActive(false);
            _me.SetAsLastSibling();
            // check runs: the marker only moves forward (a reset puts it back a little), and reaches the flag at the finish
            if (Game.Running && f + 0.02f < _barMax) _barBack++;
            _barMax = Mathf.Max(_barMax, f);
            if (R.Finished && !_barLogged) { _barLogged = true; GcGame.Log($"GC FINISH BAR (QF68): {R.Label} reached {_barMax * 100f:0}% at the finish, {_barBack} frames behind its furthest point (resets), race captions drawn 0"); }
        }
        float _barMax; int _barBack; bool _barLogged;
        void OnEvent(GcRacer r, string e)
        {
            if (e == "lap" && r.Lap > 1 && r.Lap <= Game.Laps) Note(r.Lap == Game.Laps ? "Final lap" : $"Lap {r.Lap}   {GcGame.Fmt(r.LastLap)}", 2.5f);
            else if (e == "shortcut") Note("Shortcut", 1.6f);
            else if (e == "pushed") Note("Pushed!", 1.2f);
            else if (e == "use:comet") Note("Comet!", 1.6f);
            else if (e == "comet_end") Note("Back in control", 1.2f);
            else if (e == "slid") Note("Slick!", 1.2f);
            else if (e == "bolt_hit") Note("Hit by a bolt", 1.2f);
            else if (e == "seeker_hit") Note("The Seeker got you", 1.6f);
            else if (e == "gateboost") Note("Gate boost!", 1.4f);
            else if (e.StartsWith("reset:")) { Note("Back on the track", 1.4f); _fadeT = 0.45f; }
            else if (e == "respawn") _fadeT = 0.35f;
            else if (e == "shielded") Note("Shield held", 1.2f);
            else if (e.StartsWith("fall:")) Note("Back on the track", 1.6f);
        }
        void Note(string s, float t) { _note.text = s; _noteUntil = Time.time + t; }
        static string Ord(int n) => n + (n % 100 >= 11 && n % 100 <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");
        void LateUpdate()
        {
            if (R == null || Game == null) return;
            bool trial = Game.Racers.Count == 1;
            _pos.text = trial ? "TIME TRIAL" : $"{Ord(R.Place)} / {Game.Racers.Count}"; _pos.fontSize = trial ? 26 : 46;
            int lap = Mathf.Clamp(R.Lap, 1, Game.Laps);
            _lap.text = R.Finished ? "Finished" : $"Lap {lap} / {Game.Laps}";
            float t = R.Finished ? R.FinishTime : Game.Running ? Time.time - Game.RaceT0 : 0f;
            _time.text = GcGame.Fmt(t) + (R.BestLap > 0f ? $"   best {GcGame.Fmt(R.BestLap)}" : "");
            _speed.text = $"{Mathf.RoundToInt(R.V * 3.6f)} km/h";
            bool has = R.Item != GcPickup.None;
            _item.text = has ? $"{GcIcons.Name(R.Item)}   X" : "";
            _itemBox.enabled = has; _icon.enabled = has; if (has) _icon.sprite = GcIcons.Get(R.Item);
            // QF53 (3): the Seeker coming for the leader - its name blinking, the distance
            float sk = Game.SeekerFor(R); bool warn = sk >= 0f && sk < 400f;
            _warn.transform.parent.gameObject.SetActive(warn && (sk < 90f ? Mathf.Repeat(Time.time * 6f, 1f) < 0.6f : Mathf.Repeat(Time.time * 2.5f, 1f) < 0.7f));
            if (warn) _warn.text = $"SEEKER   {Mathf.RoundToInt(sk)} m";
            // QF53 (8): the reset fade (in and out over ~0.4 s)
            if (_fadeT > 0f) _fadeT = Mathf.Max(0f, _fadeT - Time.deltaTime); _fade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(_fadeT / 0.2f) * 0.85f);
            string c = Game.Countdown > 0 ? Game.Countdown.ToString() : Game.Countdown == 0 ? "GO" : R.Finished && !trial ? $"{Ord(R.Place)} place" : R.Finished ? GcGame.Fmt(R.FinishTime) : R.RespawnT > 0f ? "" : "";
            _center.text = c; _center.transform.parent.gameObject.SetActive(c.Length > 0);
            UpdateFinishBar();
            bool note = Time.time < _noteUntil; _note.transform.parent.gameObject.SetActive(note);
        }
    }
}
