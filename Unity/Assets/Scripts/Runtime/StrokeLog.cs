using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (10): the petting hand in EVERY seated talk, debrief and destination choice (QF44 9 only logged a scene when it
    /// withheld the stroke - so the Europa debrief, where she sat on the floor, was never listed at all). One line per scene:
    /// either she strokes him with her palm on his fur, or there is no stroke and her hand rests. A hand moving as if stroking
    /// with nobody under it = FAIL. `STROKE REACH (QF45 10)`.</summary>
    public static class StrokeLog
    {
        class S { public string Stage; public int On, Off, Air; public List<float> Gap = new List<float>(); public float OffFor; }
        static readonly SortedDictionary<string, S> _by = new SortedDictionary<string, S>();
        public static void Frame(string scene, string stage, bool onLap, float stroke, float handWeight, float palmGap, float lift)
        {
            if (DemoBoot.CaptureDir == null) return;
            if (!_by.TryGetValue(scene + " / " + stage, out var s)) _by[scene + " / " + stage] = s = new S { Stage = stage };
            if (onLap && stroke > 0.05f) { s.On++; s.OffFor = 0f; if (handWeight > 0.95f && lift < 0.005f) s.Gap.Add(palmGap); }
            else { s.Off++; s.OffFor += Time.deltaTime; if (handWeight > 0.25f && s.OffFor > 1.2f) s.Air++; }
        }
        public static bool Any => _by.Count > 0;
        public static string Summary()
        {
            var l = new List<string>(); int bad = 0;
            foreach (var kv in _by)
            {
                var s = kv.Value; s.Gap.Sort(); float med = s.Gap.Count > 0 ? s.Gap[s.Gap.Count / 2] : -1f;
                bool ok = s.Air == 0 && (med < 0f || med < 0.05f); if (!ok) bad++;
                l.Add($"{kv.Key}: {(s.On > 30 ? $"in her lap, stroked ({s.On} frames, palm {med * 100f:0.0} cm from the stroke point on his back)" : "no stroke, her hand rests")}{(s.Air > 0 ? $", {s.Air} frames IN THE AIR" : "")} - {(ok ? "PASS" : "FAIL")}");
            }
            return $"STROKE REACH (QF45 10): {_by.Count} seated talks / choices, failed {bad} (must be 0); " + string.Join("; ", l);
        }
    }
}
