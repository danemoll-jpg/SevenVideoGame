using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>
    /// QF55 (17): the grey subtitle box always fits its caption. ONE layout for every caption box (the chapters' subtitle panel in
    /// <see cref="ChapterUI"/>, the races' subtitle in <see cref="GcHud"/>): the words wrap at ~70 % of the screen (a little wider
    /// only if they would need a third line), a two-line caption is balanced to the narrowest width that still takes two lines, and
    /// the box is the text's own size plus even padding - never wider / taller than needed, never cutting a word off.
    /// Measured with the same TextGenerator settings uGUI's Text uses, so the layout is exactly what is drawn.
    /// Check runs: every caption shown is measured against its box (<see cref="Check"/>) -> <c>CAPTION FIT (QF55 17)</c> per scene
    /// and for the run. <c>-captionfit</c> = the offline self-test: every line of every dialogue file laid out at 1280x800 (the
    /// Deck) and 1920x1080, verified, logged, then the game quits.
    /// </summary>
    public static class CaptionFit
    {
        // ---- the layout (canvas units; the canvases scale with the screen height from 720) -------------------------------
        public const float PadX = 24f, PadTop = 9f, PadBottom = 11f, Gap = 1f, MaxFrac = 0.70f, WideFrac = 0.86f;
        public const float ExcessLimitPx = 40f;
        static readonly TextGenerator _gen = new TextGenerator(256);

        public static TextGenerationSettings Settings(Font f, int size, FontStyle style, float scale, Vector2 extents, TextAnchor anchor = TextAnchor.UpperCenter, bool truncate = false)
        {
            return new TextGenerationSettings
            {
                font = f, fontSize = size, fontStyle = style, lineSpacing = 1f, richText = true, scaleFactor = Mathf.Max(0.01f, scale),
                textAnchor = anchor, alignByGeometry = false, resizeTextForBestFit = false, resizeTextMinSize = 10, resizeTextMaxSize = 40,
                updateBounds = true, color = Color.white, pivot = new Vector2(0.5f, 1f), generationExtents = extents, generateOutOfBounds = true,
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = truncate ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow,
            };
        }
        public static float PrefW(Font f, int size, FontStyle st, string s, float scale)
        {
            var set = Settings(f, size, st, scale, Vector2.zero); set.horizontalOverflow = HorizontalWrapMode.Overflow;
            return _gen.GetPreferredWidth(s ?? "", set) / Mathf.Max(0.01f, scale);
        }
        public static float PrefH(Font f, int size, FontStyle st, string s, float width, float scale)
            => _gen.GetPreferredHeight(s ?? "", Settings(f, size, st, scale, new Vector2(width, 0f))) / Mathf.Max(0.01f, scale);
        public static int LinesAt(Font f, int size, FontStyle st, string s, float width, float scale)
        {
            _gen.Invalidate(); _gen.Populate(s ?? "", Settings(f, size, st, scale, new Vector2(width, 4000f)));
            return Mathf.Max(1, _gen.lineCount);
        }

        /// <summary>One block of wrapped text: the width to wrap it at (= the text's rect width) and its height. maxW = the widest
        /// it may be; wideW = the widest it may become rather than take a third line.</summary>
        public static Vector2 FitText(Font f, int size, FontStyle st, string s, float maxW, float wideW, float scale, out int lines)
        {
            lines = 0;
            if (string.IsNullOrEmpty(s)) return Vector2.zero;
            float pref = PrefW(f, size, st, s, scale) + 1f;
            float w = Mathf.Min(pref, maxW);
            lines = LinesAt(f, size, st, s, w, scale);
            if (lines > 2 && wideW > maxW) { w = Mathf.Min(pref, wideW); lines = LinesAt(f, size, st, s, w, scale); }
            if (lines >= 2)
            {
                // balance: the narrowest width that still takes the same number of lines (no long line over a one-word line)
                float lo = Mathf.Max(40f, pref / (lines + 0.5f)), hi = w; int keep = lines;
                for (int i = 0; i < 9 && hi - lo > 2f; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (LinesAt(f, size, st, s, mid, scale) <= keep) hi = mid; else lo = mid;
                }
                w = Mathf.Ceil(hi) + 1f; lines = LinesAt(f, size, st, s, w, scale);
            }
            return new Vector2(w, Mathf.Ceil(PrefH(f, size, st, s, w, scale)));
        }

        public struct Box { public float W, H, NameW, NameH, TextW, TextH; public int Lines; }
        /// <summary>The chapter subtitle panel: the speaker's name (one line, bold) over the words.</summary>
        public static Box Subtitle(Font f, string name, int nameSize, string text, int textSize, FontStyle textStyle, float canvasW, float scale)
        {
            var b = new Box();
            float maxW = Mathf.Max(200f, canvasW * MaxFrac - 2f * PadX), wideW = Mathf.Max(maxW, canvasW * WideFrac - 2f * PadX);
            if (!string.IsNullOrEmpty(name)) { var n = FitText(f, nameSize, FontStyle.Bold, name, wideW, wideW, scale, out _); b.NameW = n.x; b.NameH = n.y; }
            var t = FitText(f, textSize, textStyle, text, maxW, wideW, scale, out b.Lines); b.TextW = t.x; b.TextH = t.y;
            b.W = Mathf.Max(b.NameW, b.TextW) + 2f * PadX;
            b.H = PadTop + b.NameH + (b.NameH > 0f && b.TextH > 0f ? Gap : 0f) + b.TextH + PadBottom;
            return b;
        }

        // ---- the check: a shown caption vs its box ------------------------------------------------------------------------
        public static int Shown, Lines1, Lines2, Lines3, TooSmall, Excess, RunShown, RunLines3, RunTooSmall, RunExcess;
        public static float WorstExcessPx, RunWorstExcessPx;
        static readonly List<string> _notes = new List<string>();
        static string _lastKey;

        struct Fit { public Rect Bounds; public bool Cut; public int Lines; }
        /// <summary>Where a Text's glyphs really land (in its parent's space) at its current rect, and whether any are cut off.</summary>
        static Fit Measure(Text t)
        {
            var r = new Fit(); var rt = (RectTransform)t.transform;
            var size = rt.rect.size; float ppu = Mathf.Max(0.01f, t.pixelsPerUnit);
            var set = t.GetGenerationSettings(size);
            _gen.Invalidate(); _gen.Populate(t.text, set); int all = _gen.characterCountVisible; r.Lines = _gen.lineCount;
            var v = _gen.verts; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < v.Count; i++) { var p = v[i].position / ppu; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            set.verticalOverflow = VerticalWrapMode.Truncate; set.horizontalOverflow = HorizontalWrapMode.Wrap;
            _gen.Invalidate(); _gen.Populate(t.text, set); r.Cut = _gen.characterCountVisible < all;
            // generator positions are relative to the rect's pivot; Text offsets them by the rect's pivot in its parent
            Vector2 at = rt.localPosition;
            r.Bounds = x0 > x1 ? new Rect(at, Vector2.zero) : Rect.MinMaxRect(x0 + at.x, y0 + at.y, x1 + at.x, y1 + at.y);
            return r;
        }

        /// <summary>Check runs: measure a caption box once per new caption. texts = every Text drawn in the box (the main one first).</summary>
        public static void Check(string where, RectTransform box, params Text[] texts)
        {
            if (DemoBoot.CaptureDir == null || box == null || texts == null || texts.Length == 0 || texts[0] == null) return;
            string key = where + "|" + texts[0].text + "|" + box.rect.size;
            if (key == _lastKey || string.IsNullOrEmpty(texts[0].text)) return;
            _lastKey = key; Shown++; RunShown++;
            var panel = box.rect; Rect content = default; bool any = false, cut = false; int lines = 1;
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i]; if (t == null || string.IsNullOrEmpty(t.text) || !t.gameObject.activeInHierarchy) continue;
                var m = Measure(t); cut |= m.Cut; if (i == 0) lines = Mathf.Max(1, m.Lines);
                content = any ? Rect.MinMaxRect(Mathf.Min(content.xMin, m.Bounds.xMin), Mathf.Min(content.yMin, m.Bounds.yMin), Mathf.Max(content.xMax, m.Bounds.xMax), Mathf.Max(content.yMax, m.Bounds.yMax)) : m.Bounds;
                any = true;
            }
            if (!any) return;
            if (lines <= 1) Lines1++; else if (lines == 2) Lines2++; else { Lines3++; RunLines3++; }
            const float slack = 1.5f;
            bool small = cut || content.xMin < panel.xMin + slack || content.xMax > panel.xMax - slack || content.yMin < panel.yMin + slack || content.yMax > panel.yMax - slack;
            float scale = texts[0].canvas != null ? texts[0].canvas.scaleFactor : 1f;
            // excess = room round the words beyond the designed padding (glyph boxes sit inside the line height: up to ~0.45 of a line is normal)
            float lineH = texts[0].fontSize * 1.15f;
            float exW = (panel.width - content.width) - 2f * PadX, exH = (panel.height - content.height) - (PadTop + PadBottom) - 0.55f * lineH;
            float exPx = Mathf.Max(exW, exH) * scale;
            if (small) { TooSmall++; RunTooSmall++; }
            if (exPx > ExcessLimitPx) { Excess++; RunExcess++; }
            WorstExcessPx = Mathf.Max(WorstExcessPx, exPx); RunWorstExcessPx = Mathf.Max(RunWorstExcessPx, exPx);
            if ((small || exPx > ExcessLimitPx || lines > 2) && _notes.Count < 30)
                _notes.Add($"{where} \"{Short(texts[0].text)}\": box {panel.width:0}x{panel.height:0}, text {content.width:0}x{content.height:0}, {lines} line(s){(cut ? ", CUT OFF" : small ? ", text outside the box" : "")}{(exPx > ExcessLimitPx ? $", {exPx:0} px extra padding" : "")}");
        }
        static string Short(string s) { s = (s ?? "").Replace("\n", " "); return s.Length > 48 ? s.Substring(0, 45) + "..." : s; }

        public static string Summary(string scope, bool run)
        {
            int shown = run ? RunShown : Shown, l3 = run ? RunLines3 : Lines3, small = run ? RunTooSmall : TooSmall, ex = run ? RunExcess : Excess;
            float worst = run ? RunWorstExcessPx : WorstExcessPx;
            return $"CAPTION FIT (QF55 17) {scope}: {shown} captions shown{(run ? "" : $" (1 line {Lines1}, 2 lines {Lines2}, 3+ lines {Lines3})")}, 3+ lines {l3}, box too small / text cut off {small} (must be 0), padding over {ExcessLimitPx:0} px {ex} (must be 0), most extra padding {worst:0} px"
                + (!run && _notes.Count > 0 ? " - " + string.Join("; ", _notes) : "");
        }
        static void Log(string s) { if (ChapterCapture.I != null) ChapterCapture.I.Log(s); else Debug.Log("[Seven] " + s); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SelfTestRequested) { var go = new GameObject("CaptionFitTest"); Object.DontDestroyOnLoad(go); go.AddComponent<Runner>(); return; }
            if (DemoBoot.CaptureDir == null) return;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += s =>
            {
                if (Shown > 0) Log(Summary(s.name, false));
                Shown = Lines1 = Lines2 = Lines3 = TooSmall = Excess = 0; WorstExcessPx = 0f; _notes.Clear(); _lastKey = null;
                ChapterUI.ReportMarker(s.name);
            };
            // the run's totals: ChapterCapture.Finish has already written capture_log.txt when the game quits - appended to it
            Application.quitting += () =>
            {
                var lines = new List<string>();
                if (Shown > 0) lines.Add(Summary("last scene", false));
                if (RunShown > 0) lines.Add(Summary("whole run", true));
                var m = ChapterUI.MarkerSummary("whole run", true); if (m != null) lines.Add(m);
                if (lines.Count == 0) return;
                foreach (var l in lines) Debug.Log("[Seven] " + l);
                try
                {
                    var path = System.IO.Path.Combine(DemoBoot.CaptureDir, "capture_log.txt");
                    if (System.IO.File.Exists(path)) System.IO.File.AppendAllText(path, string.Join(System.Environment.NewLine, lines) + System.Environment.NewLine);
                    else foreach (var l in lines) ChapterCapture.I?.Log(l);
                }
                catch (System.Exception e) { Debug.LogWarning("[Seven] CAPTION FIT: could not append to the log: " + e.Message); }
            };
        }

        // ---- -captionfit: every line of the game laid out offline at the Deck's and 1080p's sizes --------------------------------
        public static bool SelfTestRequested;
        [System.Serializable] class JLine { public string id, speaker, label, text; }
        [System.Serializable] class JFile { public JLine[] lines; }

        static string NameOf(JLine l)
        {
            if (!string.IsNullOrEmpty(l.label)) return l.label;
            switch (l.speaker) { case "seven": return "7"; case "cat": return "Cat"; case "tunneler": return "Tunneler"; }
            return string.IsNullOrEmpty(l.speaker) ? "" : char.ToUpperInvariant(l.speaker[0]) + l.speaker.Substring(1);
        }

        /// <summary>Lays out every line and verifies each box independently (glyphs at the laid-out rect, truncation on).
        /// Returns the report; misfits = lines that failed.</summary>
        public static string SelfTest(out int misfits)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var sources = new List<KeyValuePair<string, JLine[]>>();
            foreach (var p in new[] { "Venus/venus_dialogue", "Europa/europa_dialogue", "Mars/mars_dialogue", "Asteroid/asteroid_dialogue", "Biaveh/biaveh_dialogue", "Cattalus/cattalus_dialogue", "Finale/finale_dialogue" })
            {
                var ta = Resources.Load<TextAsset>(p);
                if (ta != null) { var j = JsonUtility.FromJson<JFile>(ta.text); if (j?.lines != null) sources.Add(new KeyValuePair<string, JLine[]>(p, j.lines)); }
            }
            // Chapter 1's lines: the voice bank (loaded with its scene) or, in the editor / a local build, the json beside it
            var ch1 = new List<JLine>();
            foreach (var vb in Resources.FindObjectsOfTypeAll<VoiceBank>()) foreach (var l in vb.Lines) ch1.Add(new JLine { id = l.Id, speaker = l.Speaker, label = l.Label, text = l.Text });
            if (ch1.Count == 0)
                foreach (var path in new[] { System.IO.Path.Combine(Application.dataPath, "Audio/Voice/voice_lines.json"), System.IO.Path.Combine(Application.dataPath, "../../../Assets/Audio/Voice/voice_lines.json") })
                    if (System.IO.File.Exists(path)) { var j = JsonUtility.FromJson<JFile>(System.IO.File.ReadAllText(path)); if (j?.lines != null) ch1.AddRange(j.lines); break; }
            if (ch1.Count > 0) sources.Insert(0, new KeyValuePair<string, JLine[]>("Chapter 1 (voice_lines)", ch1.ToArray()));
            JLine[] gc = null; { var ta = Resources.Load<TextAsset>("GrandCircuit/gc_lines"); if (ta != null) gc = JsonUtility.FromJson<JFile>(ta.text)?.lines; }

            var sb = new StringBuilder(); misfits = 0; int total = 0;
            var sizes = new[] { new Vector2(1280f, 800f), new Vector2(1920f, 1080f) };
            foreach (var scr in sizes)
            {
                float scale = scr.y / 720f, canvasW = scr.x / scale;    // ChapterUI / GcHud: 1280x720 reference, matched on the height
                int n = 0, bad = 0, l1 = 0, l2 = 0, l3 = 0; float worst = 0f; var badList = new List<string>();
                foreach (var src in sources)
                    foreach (var l in src.Value)
                    {
                        if (l == null || string.IsNullOrEmpty(l.text)) continue;
                        bool italic = l.speaker == "cat";
                        string name = NameOf(l).ToUpperInvariant();
                        var b = Subtitle(font, name, ChapterUI.SubNameSize, l.text, ChapterUI.SubTextSize, italic ? FontStyle.Italic : FontStyle.Normal, canvasW, scale);
                        string why = Verify(font, name, ChapterUI.SubNameSize, l.text, ChapterUI.SubTextSize, italic ? FontStyle.Italic : FontStyle.Normal, b, scale, out float ex);
                        n++; if (b.Lines <= 1) l1++; else if (b.Lines == 2) l2++; else l3++; worst = Mathf.Max(worst, ex);
                        if (b.W > canvasW - 16f) why = (why == null ? "" : why + ", ") + "wider than the screen";
                        if (why != null) { bad++; if (badList.Count < 40) badList.Add($"{src.Key} {l.id}: {why} (\"{Short(l.text)}\")"); }
                    }
                if (gc != null)
                    foreach (var l in gc)
                    {
                        if (l == null || string.IsNullOrEmpty(l.text)) continue;
                        string s = $"{NameOf(l)}: {l.text}";
                        var t = FitText(font, GcHud.SubSize, FontStyle.Normal, s, Mathf.Max(200f, canvasW * MaxFrac - 2f * GcHud.SubPadX), canvasW * WideFrac - 2f * GcHud.SubPadX, scale, out int lines);
                        var b = new Box { TextW = t.x, TextH = t.y, Lines = lines, W = t.x + 2f * GcHud.SubPadX, H = t.y + 2f * GcHud.SubPadY };
                        string why = Verify(font, null, 0, s, GcHud.SubSize, FontStyle.Normal, b, scale, out float ex, GcHud.SubPadX, GcHud.SubPadY, GcHud.SubPadY);
                        n++; if (lines <= 1) l1++; else if (lines == 2) l2++; else l3++; worst = Mathf.Max(worst, ex);
                        if (why != null) { bad++; if (badList.Count < 40) badList.Add($"GrandCircuit {l.id}: {why} (\"{Short(s)}\")"); }
                    }
                total += n; misfits += bad;
                sb.AppendLine($"CAPTION FIT (QF55 17) self-test {scr.x:0}x{scr.y:0}: {n} lines laid out (1 line {l1}, 2 lines {l2}, 3+ lines {l3}), misfits {bad} (must be 0), most extra padding {worst:0} px");
                foreach (var s in badList) sb.AppendLine("    " + s);
            }
            sb.AppendLine($"CAPTION FIT (QF55 17) self-test: {sources.Count + (gc != null ? 1 : 0)} files, {total} layouts, misfits {misfits} - {(misfits == 0 ? "PASS" : "FAIL")}");
            return sb.ToString();
        }

        /// <summary>The independent check of one laid-out box: the glyphs generated at the rects the layout gave (with truncation)
        /// must all be there and inside the box; the room round them must not exceed the padding by more than ExcessLimitPx.</summary>
        static string Verify(Font f, string name, int nameSize, string text, int textSize, FontStyle st, Box b, float scale, out float exPx, float padX = PadX, float padTop = PadTop, float padBottom = PadBottom)
        {
            exPx = 0f; string why = null;
            // the box: x in [-W/2, W/2], y in [0, H] (bottom pivot); the name's rect top-centre at H - padTop, the text's under it
            float top = b.H - padTop; Rect content = default; bool any = false;
            void Block(string s, int size, FontStyle fs, float w, float h, float yTop)
            {
                if (string.IsNullOrEmpty(s)) return;
                var set = Settings(f, size, fs, scale, new Vector2(w, h));
                _gen.Invalidate(); _gen.Populate(s, set); int all = _gen.characterCountVisible;
                var v = _gen.verts; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                for (int i = 0; i < v.Count; i++) { var p = v[i].position / scale; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
                set.verticalOverflow = VerticalWrapMode.Truncate; _gen.Invalidate(); _gen.Populate(s, set);
                if (_gen.characterCountVisible < all) why = "text cut off";
                if (x0 > x1) return;
                var r = Rect.MinMaxRect(x0, y0 + yTop, x1, y1 + yTop);
                content = any ? Rect.MinMaxRect(Mathf.Min(content.xMin, r.xMin), Mathf.Min(content.yMin, r.yMin), Mathf.Max(content.xMax, r.xMax), Mathf.Max(content.yMax, r.yMax)) : r; any = true;
            }
            if (!string.IsNullOrEmpty(name)) { Block(name, nameSize, FontStyle.Bold, b.NameW, b.NameH, top); top -= b.NameH + Gap; }
            Block(text, textSize, st, b.TextW, b.TextH, top);
            if (!any) return "nothing drawn";
            const float slack = 1.5f;
            if (content.xMin < -b.W * 0.5f + slack || content.xMax > b.W * 0.5f - slack || content.yMin < slack || content.yMax > b.H - slack) why = why ?? "text outside the box";
            float lineH = textSize * 1.15f;
            float exW = (b.W - content.width) - 2f * padX, exH = (b.H - content.height) - (padTop + padBottom) - 0.55f * lineH;
            exPx = Mathf.Max(exW, exH) * scale;
            if (exPx > ExcessLimitPx) why = (why == null ? "" : why + ", ") + $"{exPx:0} px extra padding";
            return why;
        }

        class Runner : MonoBehaviour
        {
            IEnumerator Start()
            {
                yield return null;
                string rep; int bad;
                try { rep = SelfTest(out bad); } catch (System.Exception e) { rep = "CAPTION FIT (QF55 17) self-test FAILED to run: " + e; bad = -1; }
                Debug.Log("[Seven] " + rep);
                if (DemoBoot.CaptureDir != null)
                    try { System.IO.Directory.CreateDirectory(DemoBoot.CaptureDir); System.IO.File.WriteAllText(System.IO.Path.Combine(DemoBoot.CaptureDir, "caption_fit.txt"), rep); } catch { }
                yield return null;
                Application.Quit();
            }
        }
    }
}
