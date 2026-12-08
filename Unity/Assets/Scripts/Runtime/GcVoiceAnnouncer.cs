using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>QF60 (2, Dan): the Cat-a-tron's sports announcer from the story race (speaker "announcer", the saved voice "TeedOff Barker"
    /// = the Announcer of CAT_07) calls every Grand Circuit race: the track on the grid, "Racers ready!" with the lights, "GO!", lead
    /// changes, laps, the finish and the winner (the big moments, always played: they wait in a short queue for a line already playing,
    /// and drop if they get stale), plus now-and-then calls (hits, the Seeker on the leader, a Slick, the Comet, a wall, a reset, a
    /// shortcut, the press gate) that only play when nothing is talking and his cooldown (<see cref="AnnGap"/>) is over. Same source as
    /// the racers' lines (one line at a time, never over another); while a call of his is queued the racers' chatter waits (a racer's
    /// start / win line is queued behind him, the rest is skipped). Every line is loaded at the grid with the field's (QF55 33).
    /// Logs `GC ANNOUNCER (QF60 2)` per race.</summary>
    public static partial class GcVoice
    {
        class Queued { public System.Func<bool> Play; public float Until; public string What; }
        static readonly List<Queued> _queue = new List<Queued>();
        static readonly Dictionary<string, int> _annBy = new Dictionary<string, int>();
        static float _annNext, _lineEnd, _leadCallNext; static bool _lap2Called, _finalCalled, _winCalled, _fromQueue, _introPlayed;
        static int _annPlayed, _annQueued, _annDropped, _overlaps; static string _lastAnn;
        public const float AnnGap = 9f;
        public const string Announcer = "announcer";
        static float Now => Time.unscaledTime;   // the queue runs on the audio's clock (check runs race faster than real time)
        static bool SrcFree => _src == null || !_src.isPlaying;
        static bool HasAnn(string ev) { Load(); foreach (var l in _bank.lines) if (l.speaker == Announcer && l.@event == ev) return true; return false; }

        static void AnnReset()
        {
            if (_sumGame != null) { GcGame.Log(AnnSummary(_sumGame) + " (logged as the next race began)"); _sumGame = null; }
            _raceSerial++;
            _queue.Clear(); _annBy.Clear(); _annNext = 0f; _lineEnd = 0f; _leadCallNext = 0f; _lap2Called = _finalCalled = _winCalled = _fromQueue = _introPlayed = false;
            _annPlayed = _annQueued = _annDropped = _overlaps = 0; _lastAnn = null;
        }

        /// <summary>One announcer line now (a random take of that event) - only if the voice source is free.</summary>
        static bool Ann(string ev)
        {
            Load(); if (!SrcFree) return false;
            var opts = _bank.lines.Where(l => l.speaker == Announcer && l.@event == ev).ToList(); if (opts.Count == 0) return false;
            var pool = opts.Where(o => o.id != _lastAnn).ToList(); if (pool.Count == 0) pool = opts;
            var pick = pool[Random.Range(0, pool.Count)];
            var clip = ClipOf(pick.id);
            if (_q != null && _q.isPlaying) _overlaps++;
            if (clip != null) { var s = Src(); s.Stop(); s.clip = clip; s.Play(); MusicSystem.DuckFor(clip.length + 0.3f); }
            float len = clip != null ? clip.length : 1.6f;
            LastSubtitle = $"Announcer: {pick.text}"; SubtitleUntil = Time.time + Mathf.Max(1.4f, len + 0.4f);
            _lineEnd = Now + len; _gapUntil = Mathf.Max(_gapUntil, Time.time + len + 0.8f); _lastAnn = pick.id;
            _annPlayed++; string k = ev.StartsWith("intro_") ? "intro" : ev.StartsWith("lead_") ? "lead" : ev.StartsWith("win_") ? "win" : ev;
            _annBy[k] = (_annBy.TryGetValue(k, out var a) ? a : 0) + 1;
            GcGame.Log($"GC VOICE (QF60 2): {pick.id} [announcer {ev}] '{pick.text}' ({(clip != null ? $"{clip.length:0.0} s, {clip.loadState}" : "subtitle only - NO AUDIO")})");
            return true;
        }
        /// <summary>A big moment: now if nothing is talking, else queued (dropped after <paramref name="wait"/> s).</summary>
        static void Big(string ev, float wait)
        {
            if (!HasAnn(ev)) return;
            if (_queue.Count == 0 && SrcFree && Now >= _lineEnd + 0.2f && Ann(ev)) return;
            _queue.Add(new Queued { Play = () => Ann(ev), Until = Now + wait, What = ev }); _annQueued++;
        }
        /// <summary>A now-and-then call: only if nothing is talking or queued and his cooldown is over.</summary>
        static void Small(string ev, float chance)
        {
            if (Time.time - _raceT0 < 6f || Time.time < _annNext || _queue.Count > 0 || Busy || Random.value > chance) return;
            if (Ann(ev)) _annNext = Time.time + AnnGap;
        }
        /// <summary>A racer's start / win line behind the announcer (Say with force while he talks or has a call queued).</summary>
        static bool QueueRacer(GcRacer r, string ev)
        {
            if (_fromQueue || (_queue.Count == 0 && SrcFree)) return false;
            _queue.Add(new Queued { Play = () => Say(r, ev, true), Until = Now + 8f, What = Key(r) + " " + ev }); return true;
        }
        /// <summary>Every frame (Tick): the next queued line once the source is free.</summary>
        static void Pump()
        {
            while (_queue.Count > 0 && Now > _queue[0].Until) { GcGame.Log($"GC VOICE (QF60 2): dropped a stale '{_queue[0].What}'"); _queue.RemoveAt(0); _annDropped++; }
            if (_queue.Count == 0 || !SrcFree || Now < _lineEnd + 0.2f) return;
            var q = _queue[0]; _queue.RemoveAt(0); _fromQueue = true; try { q.Play(); } finally { _fromQueue = false; }
        }

        /// <summary>On the grid, before the lights: "Welcome to ...!" (its clip loaded first, at most 1.5 s), then the lights start as
        /// he finishes (at most 3.5 s on the grid).</summary>
        public static IEnumerator GridIntro(GcGame g)
        {
            AnnReset(); string ev = "intro_" + g.Track.Id; if (!HasAnn(ev)) yield break;
            var line = _bank.lines.First(l => l.speaker == Announcer && l.@event == ev); var clip = ClipOf(line.id);
            // QF61: a deterministic check run (fixed game-time steps, faster than real time) waits a FIXED game time here - waiting on the
            // audio's real-time clock started each race at a different game time, so the AI races (the slide wobble and the mistake timer
            // run on Time.time) and the gate's corkscrew shots came out differently every run. Real play (and -nodeterministic) is unchanged.
            if (DemoBoot.Deterministic)
            {
                _raceT0 = Time.time; _trackName = g.Track.Name; _introPlayed = Ann(ev);
                float g0 = Time.time; while (Time.time - g0 < 2.5f) yield return null;
                yield break;
            }
            float t0 = Time.unscaledTime;
            while (clip != null && clip.loadState == AudioDataLoadState.Loading && Time.unscaledTime - t0 < 1.5f) yield return null;
            _raceT0 = Time.time; _trackName = g.Track.Name; _introPlayed = Ann(ev);
            float t1 = Now; while (((_src != null && _src.isPlaying) || Now < _lineEnd + 0.25f) && Now - t1 < 4.5f) yield return null;
        }
        /// <summary>With the first light.</summary>
        public static void Ready() => Big("ready", 3f);
        /// <summary>Every frame of the countdown (the race's Tick isn't running yet).</summary>
        public static void Countdown() => Pump();

        static void AnnOn(GcGame g, GcRacer r, string e)
        {
            bool solo = g.Racers.Count < 2;
            if (e == "lap")
            {
                if (r.Lap == 2 && g.Laps > 2 && !_lap2Called) { _lap2Called = true; Big("lap2", 6f); }
                else if (r.Lap == g.Laps && g.Laps > 1 && !_finalCalled) { _finalCalled = true; Big("final_lap", 6f); }
                else if (r.Lap == g.Laps + 1 && !_winCalled)
                {
                    _winCalled = true; Big("finish", 6f);
                    if (!solo)
                    {
                        Big("win_" + Key(r), 8f);
                        // the runner-up's time to the line (its own distance left; the winner's Distance jumps a lap at the line)
                        var second = g.Racers.Where(o => o != r && !o.Finished).OrderByDescending(o => o.Distance).FirstOrDefault();
                        float gap = second != null ? Mathf.Max(0f, g.Laps * r.Main.Length - second.Distance) / Mathf.Max(5f, second.V) : 99f;
                        GcGame.Log($"GC FINISH (QF60 2): {r.Label} first over the line, {second?.Label ?? "nobody"} {gap:0.00} s behind{(gap < 0.4f ? " - a photo finish" : "")}");
                        if (gap < 0.4f) Big("whisker", 9f);
                    }
                }
                return;
            }
            if (solo) return;
            bool near = Near(g, r);
            switch (e)
            {
                case "seeker_hit": if (near || (r.HitBy != null && Near(g, r.HitBy))) { if (r.Place == 1) Small("seeker_leader", 1f); else Small("hit", 0.6f); } break;
                case "bolt_hit": case "pushed": if (near) Small("hit", 0.35f); break;
                case "use:slick": if (near) Small("slick", 0.7f); break;
                case "use:comet": if (near) Small("comet", 0.9f); break;
                case "wall": if (r.Human) Small("wall", 0.15f); break;
                case "shortcut": if (near) Small("shortcut", 0.6f); break;
                case "gateboost": if (near) Small("press", 0.7f); break;
                default: if (e.StartsWith("reset:") && near) Small("reset", 0.8f); break;
            }
        }
        /// <summary>The lead changed (Tick, after the start's shuffle): a human in it = always (queued briefly), else now and then.</summary>
        static bool AnnLead(GcGame g, GcRacer lead, GcRacer was)
        {
            if (g.Racers.Count < 2 || lead.Finished || _winCalled || Time.time < _leadCallNext) return false;
            bool human = lead.Human || (was != null && was.Human);
            if (human) { Big("lead_" + Key(lead), 4f); _leadCallNext = Time.time + 12f; return true; }   // 12 s: a close race swapped the lead 9 times in 2 minutes
            if (Near(g, lead) && Time.time >= _annNext && _queue.Count == 0 && !Busy && Random.value < 0.5f && Ann("lead_" + Key(lead))) { _annNext = Time.time + AnnGap; _leadCallNext = Time.time + 6f; return true; }
            return false;
        }
        /// <summary>After the race (QF53RaceEnd): the queued finish / winner calls play over the results (at most 12 s; a new race
        /// stops it), then the race's `GC ANNOUNCER` line.</summary>
        public static IEnumerator Drain(GcGame g)
        {
            int race = _raceSerial; float t0 = Time.unscaledTime; _sumGame = g;
            while (_raceSerial == race && (_queue.Count > 0 || !SrcFree) && Time.unscaledTime - t0 < 12f) { Pump(); yield return null; }
            if (_raceSerial == race && _sumGame == g) { GcGame.Log(AnnSummary(g)); _sumGame = null; }
        }
        static int _raceSerial; static GcGame _sumGame; static string _trackName;
        /// <summary>The finish / winner calls are still playing out over the results (check runs wait for it before leaving).</summary>
        public static bool Draining => _sumGame != null;
        static string AnnSummary(GcGame g)
        {
            string by = string.Join(", ", _annBy.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"));
            bool solo = g.Racers.Count < 2;
            bool ok = _introPlayed && _annBy.ContainsKey("go") && _annBy.ContainsKey("finish") && (solo || _annBy.ContainsKey("win")) && _overlaps == 0;
            return $"GC ANNOUNCER (QF60 2) {_trackName ?? g.Track.Name}: {_annPlayed} calls - {(by.Length > 0 ? by : "none")}; queued {_annQueued}, dropped stale {_annDropped}, over another line {_overlaps} - {(ok ? "PASS" : "CHECK (intro / go / finish" + (solo ? "" : " / winner") + " missing or an overlap)")}";
        }
    }
}
