using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>QF14: one chapter of the game as the menus show it (see <see cref="ChapterList"/>).</summary>
    public sealed class ChapterDef
    {
        /// <summary>Short id: the unlock key ("seven_unlocked_&lt;id&gt;").</summary>
        public string Id;
        /// <summary>The menu entry and the title of its page.</summary>
        public string Name;
        /// <summary>QF48 (1): the save says this chapter is FINISHED. Once true it is remembered for this playthrough (so replaying it
        /// from the start doesn't take it off the list); a new game forgets it.</summary>
        public System.Func<bool> Done;
        /// <summary>The short name the Continue row uses.</summary>
        public string Short;
        /// <summary>"Play from the start" resets saved progress (null = never): the menus ask first with <see cref="Confirm"/>.</summary>
        public System.Func<bool> HasProgress;
        public string Confirm;
        public System.Action PlayFromStart;
        /// <summary>The chapter's sections (Scene Select entries), each with the state a real playthrough has there.</summary>
        public System.Func<(string label, System.Action start)[]> Sections;
    }

    /// <summary>
    /// QF14 (Dan): THE chapter list - the main menu (one entry per unlocked chapter → its page: "Play from the start", its
    /// sections, "Back") and the pause menu's Scene select both read this table. A new chapter = one new row here.
    /// QF48 (1): only chapters FINISHED in this playthrough are listed ("Replay chapter" on the main menu, "Scene select" in the
    /// pause menu). Read from the player's own saves and remembered in "seven_done_&lt;id&gt;" (check runs: "seven_test_done_&lt;id&gt;");
    /// a new game clears them. Until rc10 every chapter ever REACHED was remembered for good ("seven_unlocked_&lt;id&gt;"), kept
    /// through a new game - and through a reinstall, since saves are per Windows user, not per copy of the game. That is why Dan's
    /// fresh install listed everything up to the mothership. Those old marks are ignored, and removed by a new game.
    /// </summary>
    public static class ChapterList
    {
        public const string PlayFromStartLabel = "Play from the start";

        public static readonly ChapterDef[] All =
        {
            new ChapterDef
            {
                Id = "moon", Name = "Chapter 1 — The Moon", Short = "The Moon", Done = () => SaveGame.Furthest >= Chapter1State.CpExplore || VenusState.OwnReached,
                // the new-game path (Round 13 0c): every chapter's progress is reset, the opening shot plays
                HasProgress = () => SaveGame.AnyProgress, Confirm = "This replaces your saved progress. Start a new game?",
                PlayFromStart = () => { SaveGame.NewGame(); Chapter1State.Reset(); Chapter1State.Intro = true; SceneManager.LoadScene("Chapter1"); },
                Sections = MoonSections,
            },
            new ChapterDef
            {
                Id = "venus", Short = "Venus", Name = "Venus",
                Done = () => WorldFlags.VenusDone,
                HasProgress = () => VenusState.OwnHasProgress, Confirm = "Start Venus over? Your Venus progress will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); VenusState.StartFresh(); },
                Sections = VenusSections,
            },
            new ChapterDef
            {
                Id = "europa", Short = "Europa", Name = "Europa",
                Done = () => EuropaState.OwnComplete,
                HasProgress = () => EuropaState.OwnHasProgress, Confirm = "Start Europa over? Your Europa progress will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); EuropaState.StartFresh(); },
                Sections = EuropaSections,
            },
            new ChapterDef
            {
                Id = "mars", Short = "Mars", Name = "Mars",
                Done = () => MarsState.OwnComplete,
                HasProgress = () => MarsState.OwnHasProgress, Confirm = "Start Mars over? Your Mars progress will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); MarsState.StartFresh(); },
                Sections = MarsSections,
            },
            new ChapterDef
            {
                Id = "asteroid", Short = "The Asteroid", Name = "The Asteroid",
                Done = () => AsteroidState.OwnComplete || WorldFlags.AsteroidDone,
                HasProgress = () => AsteroidState.OwnHasProgress, Confirm = "Start the Asteroid over? Your progress there will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); AsteroidState.StartFresh(); },
                Sections = AsteroidSections,
            },
            new ChapterDef
            {
                Id = "biaveh", Short = "The Mothership", Name = "The Biavian Mothership",
                Done = () => BiavehState.OwnComplete || WorldFlags.BiavehDone,
                HasProgress = () => BiavehState.OwnHasProgress, Confirm = "Start the Biavian Mothership over? Your progress there will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); BiavehState.StartFresh(); },
                Sections = BiavehSections,
            },
            new ChapterDef
            {
                Id = "cattalus", Short = "Cattalus", Name = "Cattalus",
                Done = () => CattalusState.OwnComplete,
                HasProgress = () => CattalusState.OwnHasProgress, Confirm = "Start Cattalus over? Your progress there will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); CattalusState.StartFresh(); },
                Sections = CattalusSections,
            },
            new ChapterDef
            {
                Id = "finale", Short = "Back to the Moon", Name = "The Moon: Somewhere to Come Back To",
                Done = () => FinaleState.OwnComplete || WorldFlags.GameFinished,
                HasProgress = () => FinaleState.OwnHasProgress, Confirm = "Start the Moon finale over? Your progress there will be reset.",
                PlayFromStart = () => { Chapter1State.Reset(); FinaleState.StartFresh(); },
                Sections = FinaleSections,
            },
        };
        static (string label, System.Action start)[] FinaleSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in FinaleState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); FinaleState.StartAt(c); })); }
            return l.ToArray();
        }

        static (string label, System.Action start)[] MoonSections()
        {
            var l = new List<(string label, System.Action start)>();
            for (int cp = Chapter1State.CpCell; cp <= Chapter1State.CpGalley; cp++)
            {
                int c = cp;
                l.Add((Chapter1State.CpName(c), () => { Chapter1State.StartAt(c); Chapter1State.Intro = c == Chapter1State.CpCell; }));
            }
            return l.ToArray();
        }
        static (string label, System.Action start)[] VenusSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, id) in VenusState.SelectEntries) { string e = id; l.Add((label, () => { Chapter1State.Reset(); VenusState.StartAt(e); })); }
            return l.ToArray();
        }
        static (string label, System.Action start)[] EuropaSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in EuropaState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); EuropaState.StartAt(c); })); }
            return l.ToArray();
        }

        static (string label, System.Action start)[] MarsSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in MarsState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); MarsState.StartAt(c); })); }
            return l.ToArray();
        }

        static (string label, System.Action start)[] CattalusSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in CattalusState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); CattalusState.StartAt(c); })); }
            return l.ToArray();
        }
        static (string label, System.Action start)[] BiavehSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in BiavehState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); BiavehState.StartAt(c); })); }
            return l.ToArray();
        }
        static (string label, System.Action start)[] AsteroidSections()
        {
            var l = new List<(string label, System.Action start)>();
            foreach (var (label, cp) in AsteroidState.SelectEntries) { int c = cp; l.Add((label, () => { Chapter1State.Reset(); AsteroidState.StartAt(c); })); }
            return l.ToArray();
        }

        public static int IndexOf(ChapterDef c) => System.Array.IndexOf(All, c);
        public static ChapterDef ById(string id) => System.Array.Find(All, c => c.Id == id);

        public static bool IsUnlocked(ChapterDef c)
        {
            if (SaveGame.WasDone(c.Id)) return true;
            if (c.Done == null || !c.Done()) return false;
            SaveGame.MarkDone(c.Id);
            return true;
        }
        public static List<ChapterDef> Unlocked()
        {
            var l = new List<ChapterDef>();
            foreach (var c in All) if (IsUnlocked(c)) l.Add(c);
            return l;
        }

        /// <summary>Check runs only (-menupages, -menupick): every chapter open, on the test keys (never the player's).</summary>
        public static void UnlockAllForTest()
        {
            if (DemoBoot.CaptureDir == null) return;
            foreach (var c in All) SaveGame.MarkDone(c.Id);
        }

        /// <summary>Start a section, logged the same way from both menus.</summary>
        public static void StartSection(ChapterDef c, int i, string from)
        {
            var s = c.Sections();
            if (i < 0 || i >= s.Length) return;
            Debug.Log($"[Seven] scene select{from}: {c.Name} - {s[i].label}");
            s[i].start();
        }
        public static void StartFromBeginning(ChapterDef c, string from)
        {
            Debug.Log($"[Seven] {c.Name}: play from the start{from}");
            c.PlayFromStart();
        }
    }
}
