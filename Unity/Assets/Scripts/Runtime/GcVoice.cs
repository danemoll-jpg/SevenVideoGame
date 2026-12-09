using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>Round 20: the racers' short taunts / cheers (Resources/GrandCircuit/gc_lines.json, voiced by
    /// Tools/Voice/generate_gc_voices.py in the story's voices). QF55 (33 / 35, Dan): the chatter is back and grew into trash talk.
    ///  - Why it went quiet: rc14's in-race lines only had `start`, `pass` (an AI passing a human within 25 m), `pushed` (QF53's pickups
    ///    replaced most pushes, so it almost never fired), `last` (a human's final lap) and `win`; one line per 8 s for the whole field.
    ///    rc14's own check run played only start + win. On the Deck the clips were also loaded at the moment a line fired (an unloaded
    ///    clip + Play on a slow first read can come out silent), unlike the story's lines, which are all loaded with the chapter.
    ///  - Now: every clip of the field is loaded at the grid (Resources + LoadAudioData, the way the story's banks are; `GC VOICE LOAD`
    ///    says how many loaded / failed - the line to read in a Deck's Player.log), played on a plain 2D voice source on the Voice bus
    ///    (the story's settings), the music ducked under it.
    ///  - Events: start, pass / pass_&lt;racer&gt; (overtaking that rival), passed, hit_other / got_hit (Push, Bolt, Seeker, Slick), lead,
    ///    final_lap (an AI leader / runner-up), last (a human's final lap), win, pass_duchess (QF37). One line at a time, never over
    ///    another, 2.5 s between lines, 14 s per racer, 35 s before the same racer repeats an event; chatter comes from racers near a
    ///    human (or the humans), so it's about what the player sees. `GC LINES` per race: played by event and racer.</summary>
    public static partial class GcVoice
    {
        [System.Serializable] class Line { public string id, speaker, voice, @event, direction, text; public bool first; }   // QF64: first = the event's first line of a race (Viper's "Do you have any idea who you're passing?")
        [System.Serializable] class Bank { public string note; public Line[] lines; }
        static Bank _bank; static AudioSource _src; static readonly Dictionary<GcRacer, int> _place = new Dictionary<GcRacer, int>();
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<GcRacer, float> _racerNext = new Dictionary<GcRacer, float>();
        static readonly Dictionary<string, float> _evNext = new Dictionary<string, float>();
        static readonly Dictionary<string, int> _byEvent = new Dictionary<string, int>(), _bySpeaker = new Dictionary<string, int>();
        static float _gapUntil; static GcRacer _leader; static float _raceT0; static readonly HashSet<string> _firstDone = new HashSet<string>();
        public static int Played; public static string LastSubtitle; public static float SubtitleUntil;
        public const float Gap = 2.5f, PerRacer = 14f, SameEvent = 35f;
        static void Load() { if (_bank != null) return; var ta = Resources.Load<TextAsset>("GrandCircuit/gc_lines"); _bank = ta != null ? JsonUtility.FromJson<Bank>(ta.text) : new Bank { lines = new Line[0] }; }
        // Round 22: every racer of the roster speaks in their own story voice (the speaker key = the racer's name in lower case, 7 = "seven")
        static string Key(GcRacer r) => r.Stats.VoiceKey;   // QF64: "bridge_crew"
        static string Name(string sp) { if (sp == Announcer) return "Announcer"; foreach (var st in GcStats.All) if (st.VoiceKey == sp) return st.Racer; return "7"; }
        public static void Reset()
        {
            _place.Clear(); _racerNext.Clear(); _evNext.Clear(); _byEvent.Clear(); _bySpeaker.Clear(); _firstDone.Clear();
            Played = 0; _gapUntil = 0f; _leader = null; _raceT0 = Time.time; if (_src != null) _src.Stop();
        }
        static AudioClip ClipOf(string id)
        {
            if (_clips.TryGetValue(id, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("GcVoice/" + id); if (c != null) { c.LoadAudioData(); _clips[id] = c; }
            return c;
        }
        /// <summary>At the grid: load every line the field can say (the countdown gives the loads ~3 s).</summary>
        public static void Preload(GcGame g)
        {
            Load(); var keys = new HashSet<string>(g.Racers.Select(Key)) { Announcer }; int n = 0, missing = 0;
            foreach (var l in _bank.lines) if (keys.Contains(l.speaker)) { n++; if (ClipOf(l.id) == null) missing++; }
            _preloaded = n; _missing = missing; _checkAt = Time.unscaledTime + 3f; _checked = false;
        }
        static int _preloaded, _missing; static float _checkAt; static bool _checked;
        static void CheckLoads()
        {
            if (_checked || Time.unscaledTime < _checkAt) return; _checked = true;
            int loaded = 0, failed = 0, pending = 0; var bad = new List<string>(); string fmt = null;
            foreach (var kv in _clips)
            {
                var c = kv.Value; if (c == null) continue; fmt ??= $"{c.loadType}, {c.frequency} Hz, {c.channels} ch";
                if (c.loadState == AudioDataLoadState.Loaded) loaded++; else if (c.loadState == AudioDataLoadState.Failed) { failed++; if (bad.Count < 6) bad.Add(kv.Key); } else pending++;
            }
            GcGame.Log($"GC VOICE LOAD (QF55 33): {_preloaded} lines for this field, clips loaded {loaded}, still loading {pending}, failed {failed}{(bad.Count > 0 ? " (" + string.Join(", ", bad) + ")" : "")}, missing files {_missing} ({fmt ?? "no clips"}) - {(failed == 0 && _missing == 0 ? "PASS" : "FAIL")}");
        }
        static AudioSource Src()
        {
            if (_src != null) return _src;
            _src = DialoguePlayer.MakeSource("GcVoice", false, false); Object.DontDestroyOnLoad(_src.gameObject);
            _src.priority = 0; _src.bypassReverbZones = true; AudioKit.Track(_src, AudioKit.Bus.Voice, 1f);
            return _src;
        }
        public static bool Busy => (_src != null && _src.isPlaying) || (_q != null && _q.isPlaying) || Time.time < _gapUntil;

        /// <summary>One line for racer r and event ev (a random one if there are several). force = start / win (no cooldowns).</summary>
        public static bool Say(GcRacer r, string ev, bool force = false)
        {
            Load(); if (r == null) return false;
            if (force && QueueRacer(r, ev)) return true;                             // QF60 (2): a start / win line waits for the announcer
            if (!force && _queue.Count > 0) return false;                           // QF60 (2): the chatter waits while he has a call queued
            if (_src != null && _src.isPlaying) return false;                       // never over another line
            if (!force)
            {
                if (Busy) return false;
                if (_racerNext.TryGetValue(r, out var rn) && Time.time < rn) return false;
                if (_evNext.TryGetValue(Key(r) + "|" + ev, out var en) && Time.time < en) return false;
            }
            // QF65: a line marked "first" is a boss beat (BossBeat below) - never picked as ordinary chatter
            var sp = Key(r); var opts = _bank.lines.Where(l => l.speaker == sp && l.@event == ev && !l.first).ToList();
            if (opts.Count == 0) return false;
            var pick = opts[Random.Range(0, opts.Count)];
            var clip = ClipOf(pick.id);
            if (clip != null) { var s = Src(); s.Stop(); s.clip = clip; s.Play(); MusicSystem.DuckFor(clip.length + 0.3f); }
            float len = clip != null ? clip.length : 2.2f;
            LastSubtitle = $"{Name(sp)}: {pick.text}"; SubtitleUntil = Time.time + Mathf.Max(1.8f, len + 0.4f);
            _gapUntil = Time.time + len + Gap; _racerNext[r] = Time.time + len + PerRacer; _evNext[sp + "|" + ev] = Time.time + SameEvent;
            Played++; string evKey = ev.StartsWith("pass_") ? "pass_<rival>" : ev;
            _byEvent[evKey] = (_byEvent.TryGetValue(evKey, out var a) ? a : 0) + 1; _bySpeaker[Name(sp)] = (_bySpeaker.TryGetValue(Name(sp), out var b) ? b : 0) + 1;
            GcGame.Log($"GC VOICE (R20/QF55): {pick.id} [{ev}] '{pick.text}' ({(clip != null ? $"{clip.length:0.0} s, {clip.loadState}" : "subtitle only - NO AUDIO")})");
            return true;
        }
        /// <summary>QF65 (Dan): Viper's "Do you have any idea who you're passing?" played like a boss before his fight (GcBossBeat: the race
        /// slows, his framed close-up, the music under him) - once a race, only when a player overtakes him; it takes the voice from any chatter.</summary>
        /// <summary>QF65 check runs only: start the beat as if `by` had just passed `boss`.</summary>
        public static bool TestBossBeat(GcRacer boss, GcRacer by) => BossBeat(boss, by);
        static bool BossBeat(GcRacer boss, GcRacer by)
        {
            Load(); var sp = Key(boss);
            var line = _bank.lines.FirstOrDefault(l => l.speaker == sp && l.@event == "passed" && l.first && !_firstDone.Contains(l.id));
            if (line == null || GcBossBeat.Active) return false;
            _firstDone.Add(line.id);
            var clip = ClipOf(line.id); var s = Src(); s.Stop();
            if (clip != null) { s.clip = clip; s.Play(); }
            float len = clip != null ? clip.length : 2.4f;
            LastSubtitle = $"{Name(sp)}: {line.text}"; SubtitleUntil = Time.time + (len + 0.6f) * 0.4f;   // game time runs slow under it
            _gapUntil = Time.time + len + Gap; _racerNext[boss] = Time.time + len + PerRacer;
            Played++; _byEvent["boss_beat"] = (_byEvent.TryGetValue("boss_beat", out var a) ? a : 0) + 1;
            GcBossBeat.Play(boss, by, clip);
            GcGame.Log($"GC VOICE (QF65): {line.id} [boss beat] '{line.text}' ({(clip != null ? $"{clip.length:0.0} s" : "NO AUDIO")})");
            return true;
        }
        static bool Has(GcRacer r, string ev) { Load(); var sp = Key(r); foreach (var l in _bank.lines) if (l.speaker == sp && l.@event == ev) return true; return false; }

        public static void On(GcGame g, GcRacer r, string e)
        {
            CheckLoads(); var hitBy = r.HitBy; AnnOn(g, r, e); r.HitBy = hitBy;   // QF60 (2): the announcer first
            if (e == "pushed" || e == "seeker_hit" || e == "bolt_hit" || e == "slid")
            {
                var by = r.HitBy; r.HitBy = null;
                if (!Near(g, r) && (by == null || !Near(g, by))) return;
                // the human's side first (their own racer reacting, or bragging), then either at random
                bool attackerFirst = by != null && (by.Human || (!r.Human && Random.value < 0.5f));
                if (attackerFirst) { if (!Say(by, "hit_other")) Say(r, "got_hit"); }
                else { if (!Say(r, "got_hit") && by != null) Say(by, "hit_other"); }
            }
            else if (e == "lap" && r.Lap == g.Laps && !r.Finished)
            {
                if (r.Human) Say(r, Has(r, "last") && Random.value < 0.5f ? "last" : "final_lap");
                else if (r.Place <= 2 && Near(g, r)) Say(r, "final_lap");
            }
            else if (e.StartsWith("finish") || (e == "lap" && r.Lap == g.Laps + 1 && r.Place == 1)) Say(r, "win", true);
        }
        public static void Start(GcGame g)
        {
            Reset(); if (_clips.Count == 0) Preload(g);
            Big("go", 2f);                                                          // QF60 (2): "GO!" / "And they're off!", then the racer's start line
            var r = g.Humans.Count > 0 ? g.Humans[0] : g.Racers.Count > 0 ? g.Racers[0] : null; Say(r, "start", true);
        }
        /// <summary>Every frame of a race: overtakes (who passed whom), the lead changing.</summary>
        public static void Tick(GcGame g)
        {
            CheckLoads(); Pump();
            var was = new Dictionary<GcRacer, int>(_place);
            foreach (var r in g.Racers) _place[r] = r.Place;
            if (was.Count == 0 || Time.time - _raceT0 < 6f) { _leader = g.Racers.Find(x => x.Place == 1); return; }   // the start's shuffle isn't news
            // QF60 (2): the lead change first - the announcer calls it before the overtake's chatter (else the pass line took the voice)
            var lead = g.Racers.Find(x => x.Place == 1);
            if (lead != null && lead != _leader) { var wasLead = _leader; _leader = lead; if (!AnnLead(g, lead, wasLead) && !lead.Finished && Near(g, lead)) Say(lead, "lead"); }
            foreach (var r in g.Racers)
            {
                if (!was.TryGetValue(r, out int before) || r.Place >= before || r.Finished) continue;
                // the one it passed: now right behind it, and was ahead of it a frame ago
                var p = g.Racers.Find(x => x != r && x.Place == r.Place + 1 && was.TryGetValue(x, out int xb) && xb < before);
                if (p == null || Mathf.Abs(p.Distance - r.Distance) > 25f) continue;
                if (!Near(g, r) && !Near(g, p)) continue;
                if (r.Human && !p.Human && BossBeat(p, r)) continue;   // QF65: a player overtaking Viper the first time = his boss beat
                string rival = "pass_" + Key(p);
                var tries = new List<System.Func<bool>>();
                if (Has(r, rival)) tries.Add(() => Say(r, rival));
                if (p.Human || Random.value < 0.5f) tries.Add(() => Say(p, "passed"));
                if (p.Human && !r.Human) tries.Add(() => Say(r, "pass"));
                if (!p.Human) tries.Add(() => Say(p, "passed"));
                foreach (var t in tries) if (t()) break;
            }
        }
        /// <summary>The race's chatter, for the log (QF53RaceEnd).</summary>
        public static string Summary(GcGame g)
        {
            string ev = string.Join(", ", _byEvent.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"));
            string sp = string.Join(", ", _bySpeaker.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"));
            return $"GC LINES (QF55 33/35) {g.Track.Name}: {Played} lines played - by event: {(ev.Length > 0 ? ev : "none")}; by racer: {(sp.Length > 0 ? sp : "none")}; GC ENGINES (QF65): {GcEngineAudio.Made} engine loops made, boss beats {GcBossBeat.Played}";
        }
        // ---- QF53 (7): the racer select's quotes (event "select"), in each racer's own voice, on their own source (never cut by a race line)
        static AudioSource _q;
        static string KeyOf(int racer) => GcStats.Of(racer).VoiceKey;
        static Line QuoteLine(int racer) { Load(); var k = KeyOf(racer); foreach (var l in _bank.lines) if (l.speaker == k && l.@event == "select") return l; return null; }
        public static string Quote(int racer) => QuoteLine(racer)?.text ?? "";
        public static int QuotesSpoken;
        public static void SayQuote(int racer)
        {
            var l = QuoteLine(racer); if (l == null) return;
            var clip = ClipOf(l.id);
            if (_q == null) { _q = DialoguePlayer.MakeSource("GcQuoteVoice", false, false); Object.DontDestroyOnLoad(_q.gameObject); _q.priority = 0; AudioKit.Track(_q, AudioKit.Bus.Voice, 1f); }
            _q.Stop(); if (clip != null) { _q.clip = clip; _q.Play(); MusicSystem.DuckFor(clip.length + 0.3f); }
            QuotesSpoken++;
            GcGame.Log($"GC QUOTE (QF53 7 / QF55 32): {GcStats.Of(racer).Racer} - {l.id} '{l.text}' ({(clip != null ? $"{clip.length:0.0} s, {clip.loadState}" : "NO AUDIO")})");
        }
        /// <summary>QF55 (32): the menu loads every quote when the racer select opens, so the first one isn't a cold read.</summary>
        public static void PreloadQuotes() { Load(); foreach (var l in _bank.lines) if (l.@event == "select") ClipOf(l.id); }
        public static void StopQuote() { if (_q != null) _q.Stop(); }
        static bool Near(GcGame g, GcRacer r) { if (r.Human) return true; foreach (var h in g.Humans) if (Mathf.Abs(h.Distance - r.Distance) < 60f) return true; return false; }
    }
}
