using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF51 build checks (Dan's items after rc12).
    ///  - RUNE WORD (QF51 1): the seven objects are "crystals" to the player ("memory crystals" from the Archive's reveal). No
    ///    player-visible string says "rune": every dialogue / console / Grand Circuit data file's shown fields (text, label, title,
    ///    name, ...), the credits, and every string literal passed to an on-screen text call in the runtime code (Objective, Hint,
    ///    Title, PlaceCard, Prompt, Context, Teach, Interact's prompt). FAILS. The runtime half (every text actually shown in a
    ///    check run) is RuneWord.Report.
    /// Reports: Docs/Previews/qf51/*.txt.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        static string QF51Dir { get { var d = Path.Combine(RepoRoot, "Docs", "Previews", "qf51"); Directory.CreateDirectory(d); return d; } }

        static readonly Regex RuneRx = new Regex(@"\brunes?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly string[] ShownKeys = { "text", "label", "title", "name", "titleBefore", "textBefore", "nameUnlock", "more", "subtitle" };
        static readonly Regex UiCallRx = new Regex(@"\b(Objective|SetObjective|Hint|Title|ShowTitle|PlaceCard|PlaceCardIn|Prompt|Context|Teach|Interact|Telekinesis)\s*\(", RegexOptions.Compiled);

        public static void QF51GlobalChecks()
        {
            var sb = new StringBuilder(); int bad = 0, fields = 0, calls = 0;
            // data: every json under Resources + Chapter 1's voice lines + the credits
            var files = Directory.GetFiles(Path.Combine(Application.dataPath, "Resources"), "*.json", SearchOption.AllDirectories).ToList();
            var ch1 = Path.Combine(Application.dataPath, "Audio", "Voice", "voice_lines.json"); if (File.Exists(ch1)) files.Add(ch1);
            var keyRx = new Regex("\"(" + string.Join("|", ShownKeys) + ")\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);
            foreach (var f in files)
            {
                var all = File.ReadAllText(f);
                foreach (Match m in keyRx.Matches(all))
                {
                    fields++;
                    if (RuneRx.IsMatch(m.Groups[2].Value)) { bad++; sb.AppendLine($"DATA  {Path.GetFileName(f)}  {m.Groups[1].Value}: \"{m.Groups[2].Value}\""); }
                }
            }
            var credits = Path.Combine(Application.dataPath, "Resources", "Finale", "credits.txt");
            if (File.Exists(credits)) foreach (var l in File.ReadAllLines(credits)) { fields++; if (RuneRx.IsMatch(l)) { bad++; sb.AppendLine($"CREDITS  \"{l}\""); } }
            // code: string literals in on-screen text calls (logs, gate subjects and step names are not shown)
            var strRx = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts", "Runtime"), "*.cs"))
            {
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    var l = lines[i]; int cm = l.IndexOf("//"); if (cm >= 0 && !l.Substring(0, cm).Contains("\"")) l = l.Substring(0, cm);
                    var m = UiCallRx.Match(l); if (!m.Success || l.Contains("Log(")) continue;
                    calls++;
                    foreach (Match s in strRx.Matches(l.Substring(m.Index)))
                    {
                        // Interact / Telekinesis: the prompt is the 2nd argument; the 3rd is a log name - check every literal anyway, a
                        // log name saying "rune" is renamed too (cheap, and nothing can slip through a mis-parsed argument list)
                        if (RuneRx.IsMatch(s.Groups[1].Value)) { bad++; sb.AppendLine($"CODE  {Path.GetFileName(f)}:{i + 1}  \"{s.Groups[1].Value}\""); }
                    }
                }
            }
            var head = $"RUNE WORD (QF51 1): {files.Count} data files ({fields} shown fields) + {calls} on-screen text calls in the runtime code - saying \"rune\": {bad} (must be 0; the player-facing word is \"crystal\")";
            File.WriteAllText(Path.Combine(QF51Dir, "rune_word.txt"), head + "\n" + sb);
            Log(head);
            if (bad > 0) BuildFailures.Add(head);
        }
    }
}
