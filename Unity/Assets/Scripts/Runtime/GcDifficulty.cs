using UnityEngine;

namespace Seven
{
    public enum GcLevel { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>
    /// QF59 (3) (Dan: "not sure I've won once"): the Grand Circuit's difficulty - Easy / Normal / Hard, saved (PlayerPrefs
    /// "seven_gc_difficulty", check runs "seven_test_gc_difficulty"), shown on the Grand Circuit's title page and in Settings (one value,
    /// both places). Normal is the default. **Hard = the AI as it was up to rc18, number for number** (the "before"); Easy / Normal: a
    /// slower AI, human mistakes, pickups used less ruthlessly on the player near the end, a rubber band that helps a trailing player
    /// more than it holds back the AI. Every number is here (<see cref="Of"/>); measured by -gcdifftest (Docs/RACING_MODE.md).
    /// Only the Grand Circuit mode: the story's Cattalus race is untouched.
    /// </summary>
    public static class GcDifficulty
    {
        public class Tuning
        {
            public float PaceLo, PaceHi;            // the AI's top-speed factor for its lowest / highest skill (skill 0.8 -> Lo, 0.95 -> Hi)
            public float MistakeMin, MistakeMax;    // seconds between an AI driver's mistakes (0 = none)
            public float BandBehind, BandAhead;     // the AI's rubber band: faster by up to BandBehind when behind the best player, slower by up to BandAhead when ahead
            public float HelpPlayer;                // a trailing player's top speed: up to +HelpPlayer when far behind the leader
            public bool GentlePickups;              // no Bolt / Seeker on a player in the last lap's second half (Easy: never a Seeker on a player)
            public bool NoSeekerOnPlayer;
        }

        static readonly Tuning HardT = new Tuning { PaceLo = 0.95f, PaceHi = 1.00f, MistakeMin = 0f, MistakeMax = 0f, BandBehind = 0.05f, BandAhead = 0.05f, HelpPlayer = 0f, GentlePickups = false };
        // QF59 (3) measured with -gcdifftest (14 races per driver, 3 laps, every track): pace 0.92-0.955 = the drivers won 36 / 50 %, 0.91-0.945 =
        // 79 / 79 %; Normal sits between (erring easy: a person on a Steam Deck drives less well than the test drivers). Easy 0.88-0.92 = 93-100 %.
        // QF67: re-measured with 8 racers (21 races per driver): 0.915-0.95 = 71 / 86 % wins (too easy), 0.92-0.955 = 43 / 67 %, 0.925-0.96 =
        // 62 / 48 % (human-like / casual; the median gap to the best AI -0.2 / 0.0 s) - "about half" again
        static readonly Tuning NormalT = new Tuning { PaceLo = 0.925f, PaceHi = 0.96f, MistakeMin = 14f, MistakeMax = 26f, BandBehind = 0.02f, BandAhead = 0.03f, HelpPlayer = 0.02f, GentlePickups = true };
        static readonly Tuning EasyT = new Tuning { PaceLo = 0.88f, PaceHi = 0.92f, MistakeMin = 9f, MistakeMax = 18f, BandBehind = 0.01f, BandAhead = 0.03f, HelpPlayer = 0.04f, GentlePickups = true, NoSeekerOnPlayer = true };
        public static Tuning Of(GcLevel l) { Read(); return OfRaw(l); }
        static Tuning OfRaw(GcLevel l) => l == GcLevel.Hard ? HardT : l == GcLevel.Easy ? EasyT : NormalT;
        public static Tuning Now => Of(Level);

        static string Key => (DemoBoot.CaptureDir != null ? "seven_test_gc_" : "seven_gc_") + "difficulty";
        static bool _read; static int _cmd = -1;
        static void Read()
        {
            if (_read) return; _read = true;
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-gcdifficulty") _cmd = Parse(a[i + 1]);
                // tuning without a build (check runs): -gceasy / -gcnormal paceLo,paceHi,mistakeMin,mistakeMax,bandBehind,bandAhead,helpPlayer
                if (a[i] == "-gceasy" && DemoBoot.CaptureDir != null) Override(EasyT, a[i + 1]);
                if (a[i] == "-gcnormal" && DemoBoot.CaptureDir != null) Override(NormalT, a[i + 1]);
            }
        }
        static void Override(Tuning t, string v)
        {
            var f = v.Split(','); float x;
            System.Func<int, float, float> F = (k, d) => k < f.Length && float.TryParse(f[k], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x) ? x : d;
            t.PaceLo = F(0, t.PaceLo); t.PaceHi = F(1, t.PaceHi); t.MistakeMin = F(2, t.MistakeMin); t.MistakeMax = F(3, t.MistakeMax); t.BandBehind = F(4, t.BandBehind); t.BandAhead = F(5, t.BandAhead); t.HelpPlayer = F(6, t.HelpPlayer);
        }
        public static string Describe(GcLevel l) { var t = Of(l); return $"{Name(l)}: pace {t.PaceLo:0.000}-{t.PaceHi:0.000}, mistakes every {t.MistakeMin:0}-{t.MistakeMax:0} s, band +{t.BandBehind * 100f:0.0} / -{t.BandAhead * 100f:0.0} %, player help +{t.HelpPlayer * 100f:0.0} %, gentle pickups {t.GentlePickups}, no Seeker on a player {t.NoSeekerOnPlayer}"; }
        static int Parse(string s) { s = (s ?? "").ToLowerInvariant(); return s.StartsWith("e") ? 0 : s.StartsWith("h") ? 2 : s.StartsWith("n") ? 1 : -1; }

        /// <summary>The saved difficulty (a check run's -gcdifficulty easy|normal|hard wins until something sets it).</summary>
        public static GcLevel Level
        {
            get { Read(); if (_cmd >= 0) return (GcLevel)_cmd; try { return (GcLevel)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)GcLevel.Normal), 0, 2); } catch { return GcLevel.Normal; } }
            set { Read(); _cmd = -1; try { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); } catch { } }
        }
        public static string Name(GcLevel l) => l == GcLevel.Easy ? "Easy" : l == GcLevel.Hard ? "Hard" : "Normal";
        public static string NameNow => Name(Level);
        /// <summary>Left / right (or A) on a difficulty row: Easy - Normal - Hard, stopping at the ends; A wraps round.</summary>
        public static void Step(int dir, bool wrap = false)
        {
            int v = (int)Level + dir; if (wrap) v = (v + 3) % 3; Level = (GcLevel)Mathf.Clamp(v, 0, 2);
        }
    }
}
