using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (1): a test run never changes the player's save. Saves are Windows per-user data ("HKCU\Software\Dan\7: The Observer"), one
    /// set for every copy of the game on the PC; a test run (-capture) uses its own keys ("seven_test_...") and its own ghost files
    /// ("test_..."). This proves it: every one of the player's values is read at the start of a test run and again at its end.
    /// Logs "TEST SAVE ISOLATED (QF48 1)".
    /// </summary>
    public static class TestSaveGuard
    {
        static Dictionary<string, string> _before;

        static IEnumerable<string> Keys()
        {
            foreach (var k in new[] { "ch1_aboard", "ch1_progress", "ch1_furthest", "venus", "europa", "mars", "asteroid", "biaveh", "cattalus", "finale", "routes", "ship_at", "ship_sys",
                                      "game_finished", "button_hints", "swim_invert", "vol_music", "vol_sfx", "vol_voice" }) yield return "seven_" + k;
            foreach (var k in new[] { "venus", "europa", "mars", "asteroid", "biaveh", "cattalus", "finale" }) yield return "seven_" + k + "_select";
            foreach (var c in ChapterList.All) { yield return "seven_unlocked_" + c.Id; yield return "seven_done_" + c.Id; }
            foreach (var k in new[] { "unlocked", "last_racer", "last_track", "last_mode", "side", "roster" }) yield return "seven_gc_" + k;
            foreach (var t in GcTrack.Ids)
            {
                yield return "seven_gc_best_race_" + t; yield return "seven_gc_best_trial_" + t; yield return "seven_gc_best_trial_" + t + "_ghost"; yield return "seven_gc_lap_" + t;
                foreach (var s in GcStats.All) yield return "seven_gc_best_" + t + "_" + s.Racer;
            }
        }
        static Dictionary<string, string> Read()
        {
            var d = new Dictionary<string, string>();
            foreach (var k in Keys())
                if (!d.ContainsKey(k)) d[k] = !PlayerPrefs.HasKey(k) ? "-" : PlayerPrefs.GetString(k, "") + "|" + PlayerPrefs.GetInt(k, -12345) + "|" + PlayerPrefs.GetFloat(k, -12345f).ToString("R");
            try { foreach (var f in Directory.GetFiles(Application.persistentDataPath, "gc_ghost_*.bin")) d["file " + Path.GetFileName(f)] = new FileInfo(f).Length + "|" + File.GetLastWriteTimeUtc(f).Ticks; } catch { }
            return d;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (DemoBoot.CaptureDir != null && _before == null) _before = Read(); }

        public static string Summary()
        {
            if (_before == null) return null;
            var now = Read(); var bad = new List<string>(); int set = 0;
            foreach (var kv in now) { if (kv.Value != "-") set++; if (!_before.TryGetValue(kv.Key, out var was) ? kv.Value != "-" : was != kv.Value) bad.Add(kv.Key); }
            foreach (var kv in _before) if (!now.ContainsKey(kv.Key)) bad.Add(kv.Key + " (gone)");
            return $"TEST SAVE ISOLATED (QF48 1): {now.Count} of the player's own values checked at the start and the end ({set} of them set), changed by this run: {bad.Count}{(bad.Count > 0 ? " - " + string.Join(", ", bad) : "")} - {(bad.Count == 0 ? "PASS" : "FAIL")}";
        }
    }
}
