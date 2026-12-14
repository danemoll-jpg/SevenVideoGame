using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF17: how a player plays a boss fight - used by the check runs (Auto: 7's script flags) and by the player-style runs
    /// (a virtual gamepad on the real input actions). It reads only what a player sees: his wind-up and the white marker on
    /// the ground (where it will land, when it locks), the burning puddles, whether he is open (the debris glows), whether
    /// he is staggered or dazed, and the objective's light. Like a real player it does not answer every attack: a fixed
    /// share of reads are late or wrong (<see cref="Skill"/>), so the log shows her taking hits too. With -bossidle nobody
    /// presses anything (the idle test: the boss must put her down on his own within ~60 s).
    /// </summary>
    public static class BossPilot
    {
        /// <summary>QF31 (10) proof only (-stuntest): the pilot answers each stun as a player who wants to hit him (no objective detours).</summary>
        public static bool StunTestMode;
        public struct Intent { public Vector3 Move; public bool Run, Dodge, Hop, Tk, Attack, Kick, Use, Takedown, Block, Skip, Blades; public string Why; }
        // QF55 (36): the new moves, as a player uses them - a second side-dash when one was not enough, the dash strike out of a dash
        // into his opening, the jump attack now and then on a stunned boss, the arc blades drawn for the fight when she owns them
        // (the X X Y pattern above already gives the heavy blow / the spinning slash)
        static float _pressAt; static int _chainN, _jumpFor = -1; static bool _jumpGo; static BossFight _bladesFor;
        public static int DashChains, DashStrikeTries, JumpAttackTries;
        /// <summary>QF20 (2): a player mixes the buttons - X, X, Y, X, Y, Y ... (punch, punch, kick ...): one combo.</summary>
        static int _seq;
        static readonly bool[] KickAt = { false, false, true, false, true, true };
        static void Strike(ref Intent I) { if (KickAt[_seq++ % KickAt.Length]) I.Kick = true; else I.Attack = true; }
        public static float Skill = 0.82f;
        /// <summary>-bossnovice: a first-time player - reads fewer attacks in time, misses many of his openings, keeps
        /// pressing on an objective while being shot at (the fight length a new player gets).</summary>
        static bool Novice => DemoBoot.BossNovice;
        static int _openSeen = -1; static bool _openTake;
        static int _decidedFor = -1; static string _answer; static bool _pressed;
        static float _nextStrike, _tkAt, _useAt;
        static Vector3 _useFor = new Vector3(1e6f, 0f, 0f);
        /// <summary>QF19 proof: X presses the pilot made at objectives, and how many were second presses (must be 0).</summary>
        public static int UsePresses, UseRepeats;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 boss0(BossFight f) => f.transform.position;

        // QF75 (4): OBJECTIVE FOLLOWED - how long from an objective appearing to the test player going for it, and to it being done
        static readonly bool Trace = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-pilottrace") >= 0; static float _trAt;      // (check runs: what the pilot is doing, twice a second)
        static BossFight _foFor; static Vector3? _foAt; static float _foT0, _foStart, _foWorst, _foWorstDone; static int _foN; static bool _foGone; static readonly System.Collections.Generic.List<string> _fo = new System.Collections.Generic.List<string>();
        public static Intent Think(BossFight f, ChapterSeven s)
        {
            var I = Think0(f, s);
            if (Trace && f != null && s != null && Time.time > _trAt) { _trAt = Time.time + 0.5f; ChapterCapture.I?.Log($"PILOT {f.State} open {f.Open} out {f.IsOut} d {Flat(f.transform.position - s.transform.position).magnitude:0.0} her {s.transform.position:0.0} {s.Current} '{s.State}' move {I.Move:0.0} run {I.Run} why '{I.Why}' debris near {f.DebrisNear} nearest {(f.NearestDebrisAt.HasValue ? Flat(f.NearestDebrisAt.Value - s.transform.position).magnitude.ToString("0.0") : "-")}"); }
            if (f == null || f.Paused && _foAt == null) return I;
            if (_foFor != f) { _foFor = f; _foAt = null; _foN = 0; _foWorst = _foWorstDone = 0f; _fo.Clear(); }
            var o = f.Over ? null : f.PilotObjective();
            if (_foAt.HasValue && (!o.HasValue || Flat(o.Value.at - _foAt.Value).magnitude > 1f)) EndFollow();
            if (o.HasValue && !_foAt.HasValue && !f.Paused) { _foAt = o.Value.at; _foT0 = Time.time; _foGone = false; }
            if (_foAt.HasValue && !_foGone && I.Why != null && (I.Why.StartsWith("objective") || I.Why.StartsWith("X ") || I.Why.StartsWith("waits "))) { _foGone = true; _foStart = Time.time - _foT0; }
            return I;
        }
        static void EndFollow()
        {
            float done = Time.time - _foT0, st = _foGone ? _foStart : done; _foN++; _foWorst = Mathf.Max(_foWorst, st); _foWorstDone = Mathf.Max(_foWorstDone, done);
            _fo.Add($"went for it after {st:0.0} s, done after {done:0.0} s"); _foAt = null;
        }
        public static string FollowSummary(BossFight f)
        {
            if (_foFor != f) return null; if (_foAt.HasValue) EndFollow();
            return $"OBJECTIVE FOLLOWED (QF75 4) {f.Def.id}: {_foN} objective(s): {string.Join(" | ", _fo)}; slowest start {_foWorst:0.0} s (must be under 6 s: an attack may have to be answered first), slowest done {_foWorstDone:0.0} s (must be under 45 s) - {(_foN > 0 && _foWorst < 6f && _foWorstDone < 45f ? "PASS" : "FAIL")}";
        }

        static Intent Think0(BossFight f, ChapterSeven s)
        {
            var I = new Intent();
            if (f == null || s == null || f.Over || f.Paused || s.FightDown || DemoBoot.BossIdle) return I;
            // stuck: after five knockdowns in one part a player takes the offered skip (Y) - counted in the log
            if (f.DownsThisPhase >= 5 && f.State != BossFight.St.Dazed) { I.Skip = Time.frameCount % 20 < 3; I.Why = "takes the skip"; return I; }
            // QF20 (3) proof (-bossdownonce): once, mid-fight (phase 2+, some damage done), the pilot stops answering him
            // until she goes down - then plays on (his energy before / after the retry is logged)
            if (DemoBoot.BossDownOnce && f.Knockdowns == 0 && f.Phase >= 1 && f.Energy < 0.85f && f.State != BossFight.St.Dazed) { I.Move = Flat(boss0(f) - s.transform.position).normalized * 0.3f; I.Why = "lets him hit her (the retry test)"; return I; }
            var her = s.transform.position; var boss = f.transform.position;
            // QF55 (36): the arc blades out for the fight (once; a player draws them when he has them)
            if (s.BladesOwned && !s.BladesDrawn && _bladesFor != f && f.State != BossFight.St.Telegraph && f.State != BossFight.St.Active) { _bladesFor = f; I.Blades = true; I.Why = "draws the arc blades"; return I; }
            var toB = Flat(boss - her); float d = toB.magnitude; var toBn = d > 0.01f ? toB / d : Vector3.forward;
            d = Mathf.Max(0f, d - f.ReachPad);                                       // QF31 (10): distances to a big body's edge, as a player judges them

            // 0) QF39 (1) proof (-usefiretest): at a switch, press X DURING his attacks - each attack at its telegraph and at its
            // active moment, and once mid-dodge and once mid-jump - at distances from close to past the prompt's edge (a knockback
            // carried her out); the press must go to the switch every time (BossFight logs each, PadUseToEvade must stay 0)
            if (BossFight.UseFireTest && !f.UnderFireFinal) { var t = UnderFire(f, s, her, ref I); if (t) return I; }
            // 1) an attack coming: read it once per attack (a player's read), then answer at the right moment
            if ((f.State == BossFight.St.Telegraph || f.State == BossFight.St.Active) && f.Cur != null)
            {
                var a = f.Cur;
                if (_decidedFor != f.Attacks)
                {
                    _decidedFor = f.Attacks; _pressed = false; _chainN = 0;
                    if (Random.value > (Novice ? 0.66f : Skill)) _answer = "late";
                    else if (a.kind == "spit") _answer = "step";
                    else if (a.jumpable && (a.kind == "wave" || a.kind == "ring" || a.kind == "beam" || Random.value < 0.4f)) _answer = "hop";
                    else if (a.dodgeable) _answer = "dodge";
                    else if (a.blockable) _answer = "block";
                    else _answer = "away";
                }
                bool danger = f.Danger(her);
                float tth = f.TimeToHit;
                if (danger && _answer != "late")
                {
                    I.Why = $"{a.id}: {_answer} ({tth:0.00}s)";
                    switch (_answer)
                    {
                        case "hop": if (!_pressed && tth <= 0.2f && tth > -0.3f) { I.Hop = true; _pressed = true; } break;
                        case "dodge":
                        {
                            var side = Vector3.Cross(Vector3.up, f.AimDir);
                            if (Vector3.Dot(side, Flat(her - f.From)) < 0f) side = -side;
                            I.Move = a.kind == "sweep" ? -toBn : side;
                            // QF45 (14): a player also rolls forward past a straight attack now and then
                            if (a.kind == "lunge" && f.Attacks % 3 == 0 && d > 3.5f) I.Move = (side * 0.72f + toBn * 0.69f).normalized;
                            else if (f.Attacks % 4 == 1 && d > 2.5f && a.kind != "spit") I.Move = (side * 0.6f + toBn * 0.8f).normalized;
                            if (!_pressed && tth <= 0.2f && tth > -0.3f) { I.Dodge = true; _pressed = true; _pressAt = Time.time; }
                            // QF55 (36): still in its path after the first side-dash - a second one, chained
                            else if (_pressed && _chainN < 1 && s.IsDash && Time.time - _pressAt > 0.15f && Time.time - _pressAt < 0.45f && tth > -0.3f) { I.Dodge = true; _chainN++; DashChains++; I.Why += " - chains a second dash"; }
                            break;
                        }
                        case "block": I.Block = tth < 0.6f; I.Move = Vector3.zero; break;
                        case "step":
                        {
                            // walk out from between the marked spots (sideways to his aim), dodge if still in one at the end
                            var side = Vector3.Cross(Vector3.up, f.AimDir); if (Mathf.Sin(f.Attacks * 1.7f) < 0f) side = -side;
                            I.Move = side; I.Run = true;
                            if (!_pressed && tth <= 0.22f) { I.Dodge = true; _pressed = true; }
                            break;
                        }
                        default: I.Move = -toBn; I.Run = true; break;
                    }
                    return I;
                }
            }
            // 2) the burning puddles: never stand in one
            foreach (var pd in f.Puddles)
                if (Flat(her - pd.p).magnitude < pd.r + 0.4f) { I.Move = Flat(her - pd.p).normalized; I.Run = true; I.Why = "out of a puddle"; return I; }
            foreach (var hz in f.Hazards())
                if (Flat(her - hz).magnitude < 2.4f) { I.Move = Flat(her - hz).normalized; I.Run = true; I.Why = "round a creature"; return I; }
            // 3) caged: wait for it (the next attack inside it is answered above)
            // 4) the finish: dazed -> takedown
            if (f.State == BossFight.St.Dazed)
            {
                I.Why = "takedown";
                if (d > 1.6f) { I.Move = toBn; I.Run = true; }
                else I.Takedown = true;
                return I;
            }
            // 4b) QF29: his bar waits at its mark for an objective (it pulses, the place is lit, a companion calls it) - a player goes
            // there now instead of stunning him again and again (the Moon finale's run stalled here: 1400 stuns, never the barrier)
            // QF75 (4): not only when his bar waits - as soon as it is given (Dan: he watched her hit Tunneler at 0 % for 25 s beside a cut conduit)
            if (f.PilotObjective().HasValue && !StunTestMode && !f.Paused) goto objective;
            // 5) staggered: press the advantage (strikes)
            if (f.State == BossFight.St.Staggered && !f.IsOut)
            {
                I.Why = "strikes while he reels";
                // QF30 (8): his rig sits on the floor - a player jumps up onto its deck at the rim, then closes in
                if (f.StepUp > 0f && d > f.StepUp - 0.45f && d < f.StepUp + 1.6f && s.transform.position.y < f.transform.position.y + 0.2f) { I.Move = toBn; I.Hop = d < f.StepUp + 0.9f; I.Why = "jumps up onto his rig"; return I; }
                if (d > 1.5f) { I.Move = Around(her, boss); I.Run = true; }   // QF31 (10): round the well / a prop in the way, as a player steers
                // QF55 (36): now and then the jump attack (jump, then X in the air) on a stunned boss
                else if (_jumpFor != f.Staggers && f.StepUp <= 0f && f.Def.stunTime > 2.5f) { _jumpFor = f.Staggers; _jumpGo = Random.value < 0.35f; if (_jumpGo) { I.Hop = true; JumpAttackTries++; I.Why = "jump attack: up"; } }
                else if (_jumpGo && s.IsAirborne) { _jumpGo = false; I.Attack = true; I.Why = "jump attack: X in the air"; }
                else if (Time.time >= _nextStrike && !s.IsAirborne) { Strike(ref I); _nextStrike = Time.time + 0.28f; }
                return I;
            }
            // 6) open: the telekinetic throw (debris in reach), else close in for three strikes
            if (f.Open && !f.IsOut && Novice)
            {
                // a new player notices only some of his openings
                if (_openSeen != f.Attacks) { _openSeen = f.Attacks; _openTake = Random.value < 0.6f; }
            }
            if (f.Open && !f.IsOut && (!Novice || _openTake))
            {
                // QF55 (36): straight out of the side-dash that made him miss - the dash strike into his opening
                if (s.DashStrikeReady && d < 3.6f) { I.Attack = true; DashStrikeTries++; I.Why = "dash strike out of the side-dash"; return I; }
                if (f.DebrisNear && Time.time - _tkAt > 1.2f) { I.Tk = true; _tkAt = Time.time; I.Why = "he is open - throw"; return I; }
                var deb = f.NearestDebrisAt;
                if (deb.HasValue && Flat(deb.Value - her).magnitude < 9f && Flat(deb.Value - her).magnitude > f.Def.tkRange - 1f) { I.Move = Flat(deb.Value - her).normalized; I.Run = true; I.Why = "toward debris"; return I; }
                if (d < 1.6f && Time.time >= _nextStrike) { Strike(ref I); _nextStrike = Time.time + 0.28f; I.Why = "strike while open"; return I; }
                if (d < 6f) { I.Move = Around(her, boss); I.Run = true; I.Why = "close in while open"; return I; }
            }
            // 7) an objective of this phase (a pylon, a device)
            objective:
            var obj = f.PilotObjective();
            if (obj.HasValue)
            {
                var (at, how) = obj.Value; var to = Flat(at - her); float od = to.magnitude;
                I.Why = "objective " + how;
                // QF45: like a player - RT once the prompt is up, else keep walking (it stopped 9 m from its own standing spot, 11.4 m from the
                // ledge device, out of the device's 9.5 m reach: whole-game run B stood there pressing RT at nothing)
                if (how == "tk" && f.ObjectiveTkInReach) { if (Time.time - _tkAt > 1.0f) { I.Tk = true; _tkAt = Time.time; } return I; }
                // QF19: like a player - walk up until the X prompt shows, press X ONCE; it must go down on that press.
                // (A second press at the same objective is counted as a failure in the log: UseRepeats must stay 0.)
                if (how == "use" && f.PromptLabel != null && !f.PromptIsTk && f.PromptLabel != "Takedown")
                {
                    if (_useFor != at) { _useFor = at; _useAt = Time.time; I.Use = true; UsePresses++; I.Why = $"X once at '{f.PromptLabel}' ({od:0.0} m)"; return I; }
                    if (Time.time - _useAt > 1.0f) { _useAt = Time.time; I.Use = true; UsePresses++; UseRepeats++; I.Why = $"X AGAIN at '{f.PromptLabel}' - the first press did nothing"; return I; }
                    I.Why = "waits after the press"; return I;
                }
                if (how == "bait" && od < 0.6f) { I.Move = Vector3.zero; I.Why = "waits in the lit ring for his swing"; return I; }      // QF45 (13)
                // QF75 (4): he keeps getting between her and it (Tunneler's rig in front of the barrier's control: 257 s of walking into him) - once
                // she has been at it a while, his next opening is a throw: stunned, he stands still and she goes round him
                if (_foAt.HasValue && Time.time - _foT0 > 7f && f.Open && !f.IsOut && f.State != BossFight.St.Staggered && f.DebrisNear && od > 4f && Time.time - _tkAt > 1.2f) { I.Tk = true; _tkAt = Time.time; I.Why = "objective: stuns him out of the way"; return I; }
                I.Move = how == "bait" ? Around(her, at) : Steer(her, at, f.transform.position, f.ReachPad + 0.9f); I.Run = od > 2.5f; return I;
            }
            // 8) otherwise: keep his distance, circle him, stay near something to throw
            {
                float keep = Mathf.Max(3.5f, f.P.keep);
                var deb = f.NearestDebrisAt;
                Vector3 m;
                if (d > keep + 2.5f) m = toBn;
                else if (d < keep - 1f) m = -toBn;
                else m = Vector3.Cross(Vector3.up, toBn) * (Mathf.Sin(Time.time * 0.3f) > 0f ? 0.6f : -0.6f);
                if (deb.HasValue && Flat(deb.Value - her).magnitude > f.Def.tkRange * 0.7f) m = (m + Flat(deb.Value - her).normalized * 0.8f).normalized * 0.8f;
                I.Move = m; I.Why = "spacing";
            }
            return I;
        }

        // ---- QF39 (1): the under-fire switch test
        static Vector3 _ufObj = new Vector3(1e6f, 0f, 0f); static float _ufSince, _ufLast, _ufStep; static int _ufN; static string _ufPend;
        static readonly float[] UfDist = { 2f, 2f, 3.7f };
        static bool UnderFire(BossFight f, ChapterSeven s, Vector3 her, ref Intent I)
        {
            var obj = f.PilotObjective();
            if (!obj.HasValue || obj.Value.how != "use") return false;
            var at = obj.Value.at;
            if (Flat(at - _ufObj).magnitude > 0.5f) { _ufObj = at; _ufSince = Time.time; _ufN = 0; _ufPend = null; }
            // every attack of this phase met at its telegraph and its active moment, plus mid-dodge and mid-jump - or 75 s here
            bool all = true;
            foreach (var id in f.P.attacks) if (!f.UnderFireCovered.Contains($"{id} Telegraph") || !f.UnderFireCovered.Contains($"{id} Active")) all = false;
            bool states = Has(f, "/ her dodging") && Has(f, "/ her airborne");
            if (all && states || Time.time - _ufSince > 90f)
            {
                f.UnderFireFinal = true;
                ChapterCapture.I?.Log($"boss {f.Def.id}: UNDER FIRE (QF39 1) coverage at this switch {(all && states ? "complete" : "timed out (90 s) - attacks he never aimed here are listed as not met")}: {string.Join(", ", f.UnderFireCovered)} - next press is the real one");
                return false;
            }
            var to = Flat(at - her); float od = to.magnitude; float want = UfDist[_ufN % UfDist.Length];
            I.Why = $"under fire: at the switch ({od:0.0} m, wants {want:0.0} m)";
            // a two-step case in progress: X a moment after the dodge / jump began
            if (_ufPend != null)
            {
                if (Time.time - _ufStep >= (_ufPend == "dodge" ? 0.1f : 0.22f)) { I.Use = true; _ufPend = null; _ufLast = Time.time; _ufN++; I.Why = "under fire: X mid-" + (s.IsAirborne ? "jump" : "dodge"); }
                return true;
            }
            bool danger = (f.State == BossFight.St.Telegraph || f.State == BossFight.St.Active) && f.Danger(her);
            // two places to press from: inside the prompt (< 3 m, as close as the switch lets her) and just past its edge (3.3 - 4.1 m:
            // where a knockback leaves her after she saw the prompt)
            bool edge = want > 3f, placed = edge ? od > 3.3f && od < 4.1f : od < 2.9f;
            if (!placed) { if (danger && od > 4.4f) return false; I.Move = od > (edge ? 3.7f : 2.0f) ? to.normalized : -to.normalized; I.Run = od > 6f; return true; }
            if (Time.time - _ufLast < 0.7f) return true;
            string key = f.Cur != null && (f.State == BossFight.St.Telegraph || f.State == BossFight.St.Active) ? $"{f.Cur.id} {f.State}" : null;
            if (key != null && !f.UnderFireCovered.Contains(key)) { I.Use = true; _ufLast = Time.time; _ufN++; I.Why = $"under fire: X during '{key}'"; return true; }
            // she is safe and he is winding up something already covered: the her-state cases
            if (key != null && !Has(f, "/ her dodging")) { I.Dodge = true; _ufPend = "dodge"; _ufStep = Time.time; return true; }
            if (key != null && !Has(f, "/ her airborne")) { I.Hop = true; _ufPend = "hop"; _ufStep = Time.time; return true; }
            return false;      // nothing uncovered right now: play on (answer him) and come back
        }
        static bool Has(BossFight f, string part) { foreach (var k in f.UnderFireCovered) if (k.Contains(part)) return true; return false; }

        /// <summary>Check runs: the intent through 7's script flags.</summary>
        /// <summary>QF31 (10): the way to <paramref name="to"/>, steering round any ground obstacle (the light well, a prop) that the straight line
        /// would run into - a player walks round it; the straight line pinned her against the well's rim.</summary>
        // QF75 (4): the way to an objective round him and the props, as a player sees it: the shortest way over a half-metre grid of the arena
        // (planned again three times a second, he moves); if he stands right on the way in, closer past him, then past his very edge
        static float _wayAt = -9f; static Vector3 _wayTo; static readonly System.Collections.Generic.List<Vector3> _way = new System.Collections.Generic.List<Vector3>();
        static Vector3 Steer(Vector3 her, Vector3 to, Vector3 boss, float pad)
        {
            if (Time.time - _wayAt > 0.33f || Time.time < _wayAt || (_wayTo - to).sqrMagnitude > 0.04f)
            {
                _wayAt = Time.time; _wayTo = to; _way.Clear();
                foreach (float p in new[] { pad, pad - 0.6f, pad - 1.2f }) if (Plan(her, to, boss, Mathf.Max(0f, p))) break;
            }
            while (_way.Count > 1 && Flat(_way[0] - her).magnitude < 0.6f) _way.RemoveAt(0);
            return _way.Count > 0 ? Flat(_way[0] - her).normalized : Around(her, to);
        }
        static bool Plan(Vector3 her, Vector3 to, Vector3 boss, float pad)
        {
            const float C = 0.5f; const int N = 81; int mid = N / 2; var from = new int[N * N]; var cost = new float[N * N]; var open = new System.Collections.Generic.List<int>(); var shut = new bool[N * N];
            for (int i = 0; i < cost.Length; i++) { cost[i] = 1e9f; from[i] = -1; }
            Vector3 At(int i) => new Vector3(her.x + (i % N - mid) * C, her.y, her.z + (i / N - mid) * C);
            float nowB = Flat(her - boss).magnitude; int start = mid * N + mid, goal = -1; cost[start] = 0f; open.Add(start);
            while (open.Count > 0)
            {
                int k = 0; float best = 1e9f; for (int i = 0; i < open.Count; i++) { float f = cost[open[i]] + Flat(At(open[i]) - to).magnitude; if (f < best) { best = f; k = i; } }
                int n = open[k]; open[k] = open[open.Count - 1]; open.RemoveAt(open.Count - 1); if (shut[n]) continue; shut[n] = true; var pn = At(n);
                if (Flat(pn - to).magnitude < 2.2f) { goal = n; break; }                        // (the switch's own reach: the prompt shows from 3 m)
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue; int x = n % N + dx, z = n / N + dz; if (x < 0 || z < 0 || x >= N || z >= N) continue; int m = z * N + x; if (shut[m]) continue;
                    float c = cost[n] + C * (dx != 0 && dz != 0 ? 1.414f : 1f); if (c >= cost[m]) continue; var q = At(m);
                    float bn = Flat(q - boss).magnitude; if (bn < pad && bn < Mathf.Max(nowB, Flat(pn - boss).magnitude)) continue;
                    if (Flat(Ground.ClampToArena(q) - q).magnitude > 0.12f) continue;
                    cost[m] = c; from[m] = n; open.Add(m);
                }
            }
            if (goal < 0) return false;
            for (int n = goal; n >= 0 && n != start; n = from[n]) _way.Insert(0, At(n));
            _way.Add(to); return true;
        }
        public static Vector3 Around(Vector3 her, Vector3 to)
        {
            var dir = Flat(to - her); float len = dir.magnitude; if (len < 0.01f) return Vector3.forward; dir /= len;
            foreach (var o in Ground.Obstacles)
            {
                var c = new Vector3(o.C.x, 0f, o.C.y); var hc = c - Flat(her); float t = Vector3.Dot(hc, dir); if (t < 0f || t > len) continue;
                float need = o.R + 0.5f; if ((hc - dir * t).magnitude >= need) continue;
                if ((Flat(to) - c).magnitude < o.R + 0.3f) continue;              // the target itself (his rig)
                var side = Vector3.Cross(Vector3.up, dir); if (Vector3.Dot(side, hc) > 0f) side = -side;
                return (dir * 0.45f + side).normalized;
            }
            return dir;
        }
        public static string LastWhy; public static Vector3 LastMove;
        public static void ApplyAuto(Intent I, ChapterSeven s)
        {
            LastWhy = I.Why; LastMove = I.Move;
            s.ScriptDriven = true;
            s.ScriptMove = I.Move; s.ScriptRun = I.Run;
            if (I.Dodge) s.AutoDodge = true; if (I.Hop) s.AutoHop = true; if (I.Tk) s.AutoTk = true;
            if (I.Blades) s.AutoBlades = true;
            if (I.Attack) s.AutoAttack = true; if (I.Kick) s.AutoKick = true; if (I.Takedown) s.AutoTakedown = true; if (I.Use) s.AutoUse = true;
            s.AutoBlockHeld = I.Block;
        }

        /// <summary>Player-style runs: the intent as a pad state (stick relative to the camera, the real buttons).</summary>
        public static Vector2 Stick(Vector3 world)
        {
            var cam = Camera.main != null ? Camera.main.transform : null;
            if (cam == null || world.sqrMagnitude < 0.0001f) return Vector2.zero;
            var cf = Flat(cam.forward).normalized; var cr = new Vector3(cf.z, 0f, -cf.x);
            var v = new Vector2(Vector3.Dot(world, cr), Vector3.Dot(world, cf));
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }
    }
}
