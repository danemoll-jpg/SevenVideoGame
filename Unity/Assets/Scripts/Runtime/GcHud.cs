using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>Round 20: one player's HUD on that player's camera (Screen Space - Camera: it fills that camera's viewport, so split
    /// screen gets one per half): position, lap, race time, speed, the held pickup with its button, the countdown, the finish card.
    /// Monochrome, every text on a soft dark panel with a shadow (ChapterUI's rule). Controller buttons only.</summary>
    public class GcHud : MonoBehaviour
    {
        public GcGame Game; public GcRacer R; Text _pos, _lap, _time, _speed, _item, _center, _note, _subs, _warn; Image _itemBox, _icon, _fade; int _players; float _fadeT;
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
            _subs = T("Subtitle", new Vector2(0.5f, 0f), new Vector2(0f, 76f), SubSize, TextAnchor.MiddleCenter, new Vector2(640f, 38f));
            _subs.horizontalOverflow = HorizontalWrapMode.Wrap; _subs.verticalOverflow = VerticalWrapMode.Overflow;   // QF55 (17): FitSubtitle sizes the box
            _note = T("Note", new Vector2(0.5f, 1f), new Vector2(0f, -16f), 22, TextAnchor.MiddleCenter, new Vector2(460f, 38f));
        }
        // ---- QF55 (17): the race subtitle's box fits its caption (CaptionFit: wraps at ~70 % of this player's view, even padding)
        public const int SubSize = 22; public const float SubPadX = 18f, SubPadY = 8f;
        string _subFitText; float _subFitW = -1f, _subFitScale = -1f;
        void FitSubtitle()
        {
            float cw = ((RectTransform)transform).rect.width, scale = Mathf.Max(0.01f, _subs.pixelsPerUnit);
            if (cw < 10f) cw = 1280f;
            if (_subs.text == _subFitText && Mathf.Abs(cw - _subFitW) < 0.5f && Mathf.Abs(scale - _subFitScale) < 0.001f) return;
            _subFitText = _subs.text; _subFitW = cw; _subFitScale = scale;
            var t = CaptionFit.FitText(_font, SubSize, _subs.fontStyle, _subs.text, Mathf.Max(200f, cw * CaptionFit.MaxFrac - 2f * SubPadX), cw * CaptionFit.WideFrac - 2f * SubPadX, scale, out _);
            ((RectTransform)_subs.transform.parent).sizeDelta = new Vector2(t.x + 2f * SubPadX, t.y + 2f * SubPadY);
            var tr = (RectTransform)_subs.transform; tr.offsetMin = new Vector2(SubPadX, SubPadY); tr.offsetMax = new Vector2(-SubPadX, -SubPadY);
        }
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
            bool sub = Time.time < GcVoice.SubtitleUntil && GcVoice.LastSubtitle != null; _subs.text = sub ? GcVoice.LastSubtitle : ""; _subs.transform.parent.gameObject.SetActive(sub);
            if (sub) { FitSubtitle(); CaptionFit.Check("race subtitle", (RectTransform)_subs.transform.parent, _subs); }
            bool note = Time.time < _noteUntil; _note.transform.parent.gameObject.SetActive(note);
        }
    }
}
