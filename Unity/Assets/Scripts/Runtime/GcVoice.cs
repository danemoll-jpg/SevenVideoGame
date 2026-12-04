using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>Round 20: the racers' short taunts / cheers (Resources/GrandCircuit/gc_lines.json, voiced by
    /// Tools/Voice/generate_gc_voices.py in the story's voices: 7, Duchess, Tunneler). One line at a time, at most one every 8 s;
    /// subtitled on every player's HUD with the speaker's name. pass_duchess (QF37) = Ratwing overtakes Duchess near a player. start = at GO (player 1's racer), pass = a racer overtakes a human,
    /// pushed = a racer near a human is pushed, last = a human starts the final lap, win = the first one home.</summary>
    public static class GcVoice
    {
        [System.Serializable] class Line { public string id, speaker, voice, @event, direction, text; }
        [System.Serializable] class Bank { public string note; public Line[] lines; }
        static Bank _bank; static float _next; static AudioSource _src; static readonly Dictionary<GcRacer, int> _place = new Dictionary<GcRacer, int>();
        public static int Played; public static string LastSubtitle; public static float SubtitleUntil;
        static void Load() { if (_bank != null) return; var ta = Resources.Load<TextAsset>("GrandCircuit/gc_lines"); _bank = ta != null ? JsonUtility.FromJson<Bank>(ta.text) : new Bank { lines = new Line[0] }; }
        // Round 22: every racer of the roster speaks in their own story voice (the speaker key = the racer's name in lower case, 7 = "seven")
        static string Key(GcRacer r) => r.Stats == GcStats.Seven ? "seven" : r.Stats.Racer.ToLowerInvariant();
        static string Name(string sp) { foreach (var st in GcStats.All) if ((st == GcStats.Seven ? "seven" : st.Racer.ToLowerInvariant()) == sp) return st.Racer; return "7"; }
        public static void Reset() { _next = 0f; _place.Clear(); Played = 0; }
        public static bool Say(GcRacer r, string ev, bool force = false)
        {
            Load(); if (r == null || (!force && Time.time < _next)) return false;
            if (_src != null && _src.isPlaying) return false;
            var sp = Key(r); Line pick = null; foreach (var l in _bank.lines) if (l.speaker == sp && l.@event == ev) { pick = l; break; }
            if (pick == null) return false;
            var clip = Resources.Load<AudioClip>("GcVoice/" + pick.id);
            if (clip != null)
            {
                if (_src == null) { var go = new GameObject("GcVoice"); Object.DontDestroyOnLoad(go); _src = go.AddComponent<AudioSource>(); _src.spatialBlend = 0f; }
                _src.clip = clip; AudioKit.Track(_src, AudioKit.Bus.Voice, 1f); _src.Play();
            }
            LastSubtitle = $"{Name(sp)}: {pick.text}"; SubtitleUntil = Time.time + Mathf.Max(1.8f, clip != null ? clip.length + 0.4f : 2.2f);
            _next = Time.time + 8f; Played++;
            GcGame.Log($"GC VOICE (R20): {pick.id} '{pick.text}' ({(clip != null ? $"{clip.length:0.0} s" : "subtitle only")})");
            return true;
        }
        public static void On(GcGame g, GcRacer r, string e)
        {
            if (e == "pushed" && Near(g, r)) Say(r, "pushed");
            else if (e == "lap" && r.Human && r.Lap == g.Laps) Say(r, "last");
            else if (e.StartsWith("finish") || (e == "lap" && r.Lap == g.Laps + 1 && r.Place == 1)) Say(r, "win", true);
        }
        public static void Start(GcGame g) { Reset(); var r = g.Humans.Count > 0 ? g.Humans[0] : g.Racers.Count > 0 ? g.Racers[0] : null; Say(r, "start", true); }
        /// <summary>Every frame of a race: an AI that moved ahead of a human taunts (once in a while).</summary>
        public static void Tick(GcGame g)
        {
            foreach (var r in g.Racers)
            {
                _place.TryGetValue(r, out int was); _place[r] = r.Place;
                if (was == 0 || r.Place >= was) continue;
                // QF37: Ratwing passing Duchess near a player has a word for her (one of each racer: she is always in the field)
                if (r.Stats == GcStats.Ratwing && Near(g, r)) { var d = g.Racers.Find(x => x.Stats == GcStats.Duchess); if (d != null && d.Place == r.Place + 1 && Mathf.Abs(d.Distance - r.Distance) < 25f && Say(r, "pass_duchess")) continue; }
                if (r.Human) continue;
                foreach (var h in g.Humans) { if (h.Place == r.Place + 1 && Mathf.Abs(h.Distance - r.Distance) < 25f) { Say(r, "pass"); break; } }
            }
        }
        // ---- QF53 (7): the racer select's quotes (event "select"), in each racer's own voice, on their own source (never cut by a race line)
        static AudioSource _q;
        static string KeyOf(int racer) { var st = GcStats.Of(racer); return st == GcStats.Seven ? "seven" : st.Racer.ToLowerInvariant(); }
        static Line QuoteLine(int racer) { Load(); var k = KeyOf(racer); foreach (var l in _bank.lines) if (l.speaker == k && l.@event == "select") return l; return null; }
        public static string Quote(int racer) => QuoteLine(racer)?.text ?? "";
        public static int QuotesSpoken;
        public static void SayQuote(int racer)
        {
            var l = QuoteLine(racer); if (l == null) return;
            var clip = Resources.Load<AudioClip>("GcVoice/" + l.id);
            if (_q == null) { var go = new GameObject("GcQuoteVoice"); Object.DontDestroyOnLoad(go); _q = go.AddComponent<AudioSource>(); _q.spatialBlend = 0f; _q.ignoreListenerPause = false; }
            _q.Stop(); if (clip != null) { _q.clip = clip; AudioKit.Track(_q, AudioKit.Bus.Voice, 1f); _q.Play(); }
            QuotesSpoken++;
            GcGame.Log($"GC QUOTE (QF53 7): {GcStats.Of(racer).Racer} - {l.id} '{l.text}' ({(clip != null ? $"{clip.length:0.0} s" : "NO AUDIO")})");
        }
        public static void StopQuote() { if (_q != null) _q.Stop(); }
        static bool Near(GcGame g, GcRacer r) { if (r.Human) return true; foreach (var h in g.Humans) if (Mathf.Abs(h.Distance - r.Distance) < 40f) return true; return false; }
    }
}
