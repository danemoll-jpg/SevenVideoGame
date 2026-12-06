using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF59 (3) check run: -gcdifftest [-gcraces n] [-gcdifflist easy,normal,hard] [-gconly venus,mars] = the difficulty measured. On every
    /// track, at each difficulty, n races (3 laps, a full field) with player 1 played through a virtual pad by each of two test drivers:
    /// the human-like driver (Round 21: 0.16 s late, a little stick noise, lifts in the tight bends) and the casual driver (a step weaker:
    /// 0.24 s late, a shakier stick, lifts earlier, rarely the shortcut). Player 1's racer cycles through all seven. The views are switched
    /// off while racing (the race runs much faster than real time; one gated capture per difficulty). Logs one GC DIFFICULTY line per race
    /// and a summary per difficulty and driver: wins, top 3, average place (Hard = the AI as it was = the "before").
    /// </summary>
    public partial class GcCaptureRun
    {
        IEnumerator DiffRun()
        {
            MakePads(); GcPads.Device[0] = _pads[0]; GcPads.Device[1] = null;
            var drive = StartCoroutine(DriveHumans());
            GcGame.LapsOverride = 3;
            var levels = GcBoot.DiffList; var tracks = GcTrack.Ids.Where(id => GcBoot.Only == null || GcBoot.Only.Contains(id)).ToArray();
            var res = new List<(GcLevel lv, bool casual, string track, int place, bool dnf, int falls, int walls)>();
            var margins = new List<(GcLevel lv, bool casual, float m)>(); int aiMistakes = 0, spared = 0, boltsOnPlayer = 0, seekersOnPlayer = 0; float realT0 = Time.realtimeSinceStartup;
            foreach (var lv in levels)
            {
                GcDifficulty.Level = lv; bool shot = false; int mk0 = 0; Log("GC DIFFICULTY (QF59 3): " + GcDifficulty.Describe(lv));
                foreach (var id in tracks)
                    for (int d = 0; d < 2; d++)
                        for (int race = 0; race < GcBoot.Races; race++)
                        {
                            bool casual = d == 1; int k = (race * 3 + GcTrack.IndexOf(id) + d * 2) % GcStats.All.Length;
                            int seed = 5900 + race * 101 + GcTrack.IndexOf(id) * 17 + d * 7;
                            Random.InitState(seed);
                            _bots[0] = casual ? GcAI.CasualDriver(seed) : GcAI.Human(seed);
                            GcGame.NextMode = GcGame.Mode.Race; GcGame.NextTrack = id; GcGame.NextRacers = new[] { k }; GcGame.NextPads = new[] { 0 }; Game.Results = null;
                            StartCoroutine(Game.RaceRun());
                            while (!Game.Running) yield return null;
                            var cams = Game.Cams.Select(c => c.GetComponent<Camera>()).ToArray();
                            var me = Game.Humans[0]; int bolts = 0, seekers = 0;
                            me.Event += (x, e) => { if (e == "bolt_hit") bolts++; if (e == "seeker_hit") seekers++; };
                            if (!shot)
                            {
                                for (float gt = 0f; gt < 8f; gt += Time.deltaTime) yield return null;
                                shot = true; yield return Shot($"gc_difficulty_{GcDifficulty.Name(lv).ToLowerInvariant()}_{id}", Subj(me), $"player 1 racing on {GcDifficulty.Name(lv)}", cams);
                            }
                            foreach (var c in cams) if (c != null) c.enabled = false;
                            float t0 = Time.time; bool dnf = false;
                            while (!Game.Over) { if (Time.time - t0 > 720f) { dnf = true; break; } yield return null; }
                            if (dnf) { Log($"GC DIFFICULTY (QF59 3): {GcDifficulty.Name(lv)} {id} - the race ran 720 s of game time without player 1 finishing: counted last (DNF)"); Game.Quit(); yield return null; }
                            else while (Game.Results == null) yield return null;
                            int place = dnf ? Game.Racers.Count : me.Place;
                            int mk = Game.Racers.Where(r => !r.Human && r.AI != null).Sum(r => r.AI.Mistakes), sp = Game.Racers.Where(r => !r.Human && r.AI != null).Sum(r => r.AI.Spared);
                            aiMistakes += mk; spared += sp; boltsOnPlayer += bolts; seekersOnPlayer += seekers; mk0 += mk;
                            res.Add((lv, casual, id, place, dnf, me.Falls, me.WallHits));
                            Log($"GC DIFFICULTY (QF59 3): {GcDifficulty.Name(lv)}, {(casual ? "casual" : "human-like")} driver as {me.Label} on {Game.Track.Name}, {Game.Laps} laps: place {place} / {Game.Racers.Count}{(dnf ? " (DNF)" : "")}, {GcGame.Fmt(me.FinishTime)}, falls {me.Falls}, wall hits {me.WallHits}, bolts / seekers on the player {bolts} / {seekers}; AI mistakes {mk}, held back a Bolt / Seeker {sp}; winner {Game.Racers.OrderBy(r => r.Place).First().Label} {GcGame.Fmt(Game.Racers.OrderBy(r => r.Place).First().FinishTime)}, player 1 vs the best AI {me.FinishTime - Game.Racers.Where(r => !r.Human).Min(r => r.FinishTime):+0.0;-0.0} s");
                            margins.Add((lv, casual, dnf ? 99f : me.FinishTime - Game.Racers.Where(r => !r.Human).Min(r => r.FinishTime)));
                            if (!dnf) { foreach (var c in cams) if (c != null) c.enabled = true; Game.Results = null; Game.Quit(); yield return null; }
                        }
                Log($"GC DIFFICULTY (QF59 3): {GcDifficulty.Name(lv)} done - AI mistakes {mk0} in {tracks.Length * 2 * GcBoot.Races} races");
            }
            GcGame.LapsOverride = 0; StopCoroutine(drive); _want[0] = default;
            foreach (var lv in levels)
                foreach (var casual in new[] { false, true })
                {
                    var r = res.Where(x => x.lv == lv && x.casual == casual).ToList(); if (r.Count == 0) continue;
                    string per = string.Join(", ", tracks.Select(t => { var q = r.Where(x => x.track == t).ToList(); return $"{t} {q.Count(x => x.place == 1)}/{q.Count} avg {q.Average(x => x.place):0.0}"; }));
                    Log($"GC DIFFICULTY SUMMARY (QF59 3): {GcDifficulty.Name(lv)}, {(casual ? "casual" : "human-like")} driver: {r.Count} races, wins {r.Count(x => x.place == 1)} ({r.Count(x => x.place == 1) * 100f / r.Count:0} %), top 3 {r.Count(x => x.place <= 3) * 100f / r.Count:0} %, average place {r.Average(x => x.place):0.00} of {GcStats.All.Length}, DNF {r.Count(x => x.dnf)}, falls {r.Sum(x => x.falls)}, median vs the best AI {Median(margins.Where(x => x.lv == lv && x.casual == casual).Select(x => x.m)):+0.0;-0.0} s; per track: {per}");
                }
            Log($"GC DIFFICULTY (QF59 3): all {res.Count} races - AI mistakes {aiMistakes}, Bolts / Seekers held back from the player {spared}, Bolts / Seekers that hit the player {boltsOnPlayer} / {seekersOnPlayer}; {Time.realtimeSinceStartup - realT0:0} s real time");
        }
        static float Median(IEnumerable<float> v) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? 0f : l[l.Count / 2]; }
    }
}
