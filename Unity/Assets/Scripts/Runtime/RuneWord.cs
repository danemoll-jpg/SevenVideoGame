using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Seven
{
    /// <summary>
    /// QF51 (1) - Kyle / Dan: the seven objects are CRYSTALS to the player ("memory crystals" from the Archive's reveal, FIN_05_05 on).
    /// "Rune" stays only as the internal name in code (RuneTake, RuneSizes ...). Every on-screen text path (objective, hint, subtitle,
    /// title / chapter card, place card, context / teaching / saucer prompts) reports what it shows here; check runs log each hit
    /// and the summary `RUNE WORD (QF51 1)` (must be 0). The build check of the same name scans the data and the objective strings.
    /// </summary>
    public static class RuneWord
    {
        static readonly Regex Rx = new Regex(@"\brunes?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public static int Shown, Hits;
        static readonly List<string> _at = new List<string>();

        public static bool Has(string text) => !string.IsNullOrEmpty(text) && Rx.IsMatch(text);

        public static void Seen(string text, string where)
        {
            if (string.IsNullOrEmpty(text) || DemoBoot.CaptureDir == null) return;
            Shown++;
            if (!Rx.IsMatch(text)) return;
            Hits++;
            if (_at.Count < 12) _at.Add($"{where}: \"{text}\"");
            Log($"RUNE WORD (QF51 1): \"{text}\" shown as {where} - the player-facing word is \"crystal\"");
        }

        public static void Report(string where) =>
            Log($"RUNE WORD (QF51 1) {where}: on-screen texts {Shown}, saying \"rune\" {Hits} (must be 0){(_at.Count > 0 ? " - " + string.Join("; ", _at) : "")}");

        static void Log(string s)
        {
            if (DemoBoot.CaptureDir == null) return;
            if (ChapterCapture.I != null) ChapterCapture.I.Log(s); else UnityEngine.Debug.Log("[Seven] " + s);
        }
    }
}
