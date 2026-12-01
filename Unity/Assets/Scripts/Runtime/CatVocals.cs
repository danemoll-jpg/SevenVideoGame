using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (13): every city cat's voice on Cattalus goes through this one place.
    ///
    /// Where rc9's meowing came from (Dan: "too much meowing, and it's the same meow over and over"): not from any cat. One meow (at
    /// 4.8 s) and one chirp (at 8.7 s) were baked into the crowd bed cat_crowd_ambience, a 9.9 s loop that played from the moment the
    /// scene loaded to the meadow: the same meow every 9.9 s, also under every line. cat_crowd_cheer (the finish, the presentation)
    /// had two more baked in. (The only other one is the "Empty Bowl Crisis" advert's own sad meow, part of that joke.) Both beds
    /// are made again with no animals in them.
    ///
    /// Now: one vocal at a time, from a cat near the camera, 8-15 s after the last one ended, never under a line (and one that is
    /// sounding when a line starts fades out), never the same clip twice running, a little different in pitch and level each time; a
    /// resting cat yawns, a resting cat close by purrs. Never Juniper, Duchess, the Steward (they talk) and never Panther.
    /// </summary>
    public class CatVocals : MonoBehaviour
    {
        public DialoguePlayer Dlg;
        /// <summary>True while the moment has no room for them (the race, a vision, the meadow).</summary>
        public System.Func<bool> Quiet;
        /// <summary>True in a scripted scene: no new vocal (the next line may be a moment away).</summary>
        public System.Func<bool> Scene;
        /// <summary>True while rc9's crowd bed would have been playing (everywhere but the meadow) - for the old count.</summary>
        public System.Func<bool> OldBed;
        public readonly List<CatFolk> Cats = new List<CatFolk>();

        static readonly string[] Awake_ = { "cat_voc_meow_1", "cat_voc_meow_2", "cat_voc_meow_3", "cat_voc_meow_4", "cat_voc_trill_1", "cat_voc_trill_2", "cat_voc_chirp_1", "cat_voc_chirp_2", "cat_voc_mrrp_1" };
        static readonly string[] Resting = { "cat_voc_yawn_1", "cat_voc_mrrp_1", "cat_voc_trill_2" };
        const string PurrId = "cat_voc_purr_1";
        public const float Near = 16f, MinGap = 8f, MaxGap = 15f;
        /// <summary>rc9's bed: one meow and one chirp in every 9.88 s.</summary>
        const float OldLoop = 9.88f; const int OldPerLoop = 2, OldPerCheer = 2;

        public static int Plays, UnderLines, Repeats, Faded, OldCheers; public static float ShortestGap = float.MaxValue, OldSeconds, Seconds;
        static readonly SortedDictionary<string, int> _by = new SortedDictionary<string, int>();
        static readonly List<float> _at = new List<float>();
        float _next, _lastEnd = -99f, _report; string _last; AudioSource _src; float _srcVol; bool _fading;

        /// <summary>A cheer plays (counted for the old / new comparison).</summary>
        public static void Cheer(Vector3 at, float vol) { OldCheers++; AudioKit.Play("cat_crowd_cheer", at, vol); }

        void Start() { _next = Time.time + Random.Range(4f, 8f); _report = Time.time + 120f; }

        void Update()
        {
            Seconds += Time.deltaTime;
            bool quiet = Quiet != null && Quiet();
            if (OldBed == null || OldBed()) OldSeconds += Time.deltaTime;
            bool talk = Dlg != null && Dlg.Busy || QuietTime.On;      // QF48 (21)
            if (_src != null && _src.isPlaying)
            {
                _lastEnd = Time.time;
                if (talk || quiet) { if (!_fading) { _fading = true; Faded++; } _src.volume = Mathf.MoveTowards(_src.volume, 0f, _srcVol * Time.deltaTime / 0.12f); if (_src.volume <= 0.001f) { _src.Stop(); _src = null; } }
            }
            if (Time.time > _report) { _report = Time.time + 120f; Log(Summary()); }
            if (Time.timeScale <= 0f || Time.time < _next) return;
            if (talk || quiet || PauseMenu.IsOpen || Scene != null && Scene()) { _next = Time.time + Random.Range(1.5f, 3.5f); return; }
            var cam = Camera.main; if (cam == null) { _next = Time.time + 1f; return; }
            CatFolk who = null; int n = 0; float dist = 0f;
            foreach (var c in Cats)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(c.transform.position, cam.transform.position); if (d > Near) continue;
                if (Random.Range(0, ++n) == 0) { who = c; dist = d; }
            }
            if (who == null) { _next = Time.time + 1.5f; return; }
            bool resting = who.State == "sleep" || who.State == "lie_down";
            string id = Pick(resting ? (dist < 5f && Random.value < 0.5f ? new[] { PurrId } : Resting) : Awake_);
            if (id == null) { _next = Time.time + 2f; return; }
            var src = AudioKit.Play(id, who.transform.position + Vector3.up * 0.25f, Random.Range(0.42f, 0.62f), 0.07f, AudioKit.Bus.Sfx, Near + 6f);
            if (src == null) { _next = Time.time + MinGap; return; }
            if (id == _last) Repeats++;
            if (Dlg != null && Dlg.Busy) UnderLines++;
            float gap = _lastEnd > 0f ? Time.time - _lastEnd : MaxGap; if (Plays > 0 && _lastEnd > 0f) ShortestGap = Mathf.Min(ShortestGap, gap);
            _src = src; _srcVol = src.volume; _fading = false; _last = id; Plays++; _by.TryGetValue(id, out int k); _by[id] = k + 1; _at.Add(Time.time);
            _lastEnd = Time.time + src.clip.length / Mathf.Max(0.5f, src.pitch);
            _next = _lastEnd + Random.Range(MinGap, MaxGap);
            if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log($"cat vocal {Plays}: {id} from '{who.name}' ({who.State}) {dist:0.0} m away, pitch {src.pitch:0.00}, level {src.volume:0.00}, {(Plays > 1 ? $"{gap:0.0} s after the last" : "the first")}");
        }
        string Pick(string[] pool)
        {
            string got = null; int n = 0;
            foreach (var id in pool) { if (id == _last || AudioKit.Clip(id) == null) continue; if (Random.Range(0, ++n) == 0) got = id; }
            return got;
        }

        public static string Summary()
        {
            int loops = Mathf.FloorToInt(OldSeconds / OldLoop), old = loops * OldPerLoop + OldCheers * OldPerCheer;
            var kinds = new List<string>(); foreach (var kv in _by) kinds.Add($"{kv.Key.Replace("cat_voc_", "")} {kv.Value}");
            return $"CAT VOCALS (QF46 13): {Plays} vocal plays in {Seconds / 60f:0.0} min of Cattalus ({(Plays > 0 ? Seconds / Plays : 0f):0} s each on average; shortest gap {(ShortestGap < 1000f ? ShortestGap : 0f):0.0} s, must be >= {MinGap:0}), " +
                $"under a line {UnderLines} (must be 0; faded out as a line began {Faded}), the same clip twice running {Repeats} (must be 0); {_by.Count} different: {(kinds.Count > 0 ? string.Join(", ", kinds) : "-")}. " +
                $"rc9 over the same time: {old} baked-in ones ({loops} loops of cat_crowd_ambience x {OldPerLoop} + {OldCheers} cheers x {OldPerCheer}), the same two every {OldLoop:0.0} s";
        }
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        void OnDestroy() { if (Seconds > 5f) Log(Summary()); }
    }
}
