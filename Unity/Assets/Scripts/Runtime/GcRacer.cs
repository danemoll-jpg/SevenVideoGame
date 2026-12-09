using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>Round 20: one racer's controls for a frame (a pad, the keyboard, the AI or the test bot fill it).</summary>
    public struct GcControls { public float Steer, Throttle, Brake; public bool AirL, AirR, Use, Reset, CamNext, LookBack; }

    /// <summary>Per-vehicle numbers (Docs/RACING_MODE.md "Racers and vehicles").</summary>
    [System.Serializable]
    public class GcStats
    {
        public string Racer, Vehicle; public float Top, Accel, Handling, Weight, Grip;
        public static readonly GcStats Seven = new GcStats { Racer = "7", Vehicle = "her hover bike", Top = 51.8f, Accel = 15.5f, Handling = 1.0f, Weight = 1.0f, Grip = 1.0f };   // QF60 (1, Dan): the true all-rounder - Top = the field's average (was 51.4, the lowest). P3 (3): 50 / 15 was the slowest of seven (as the player: 6.1 of 7 on average)
        public static readonly GcStats Duchess = new GcStats { Racer = "Duchess", Vehicle = "her racer #8", Top = 51.5f, Accel = 17f, Handling = 0.9f, Weight = 0.7f, Grip = 0.82f };
        public static readonly GcStats Tunneler = new GcStats { Racer = "Tunneler", Vehicle = "his drill rig", Top = 52f, Accel = 11f, Handling = 0.85f, Weight = 1.7f, Grip = 1.1f };
        // Round 22: the new racers on Dan's ShiftStorm jets - Nela and Viper astride the Scrambler jet (Nela light and quick
        // to turn, Viper aggressive).
        public static readonly GcStats Nela = new GcStats { Racer = "Nela", Vehicle = "the Scrambler jet", Top = 51.5f, Accel = 16f, Handling = 1.05f, Weight = 0.85f, Grip = 1.05f };
        public static readonly GcStats Viper = new GcStats { Racer = "Viper", Vehicle = "the Scrambler jet", Top = 52f, Accel = 14f, Handling = 0.92f, Weight = 1.25f, Grip = 0.95f };
        // QF37 (Dan: "use the Scree and Ratwing as opposed to the Machinist and Juniper"): slots 5 / 6 are now a Scree astride the
        // Scrambler jet (nimble, quick off the line) and Ratwing in the Jetstream's cockpit (the fastest at the top, light: loses bumps).
        public static readonly GcStats Scree = new GcStats { Racer = "Scree", Vehicle = "the Scrambler jet", Top = 51.6f, Accel = 17.5f, Handling = 1.06f, Weight = 0.9f, Grip = 1.05f };
        // P3 (3): Ratwing 53.2 / 14.5 won 5 of 7 races as the player (average 1.7) - still the fastest at the top
        public static readonly GcStats Ratwing = new GcStats { Racer = "Ratwing", Vehicle = "the Jetstream jet", Top = 52.3f, Accel = 13.8f, Handling = 0.88f, Weight = 0.6f, Grip = 0.85f };
        // QF64 (Dan: Panther joins; the Wormmaster, the Bridge Crew, an Elarim, a young Cetacean and the Machinist so every world races):
        // Panther light, quick, the best handling, loses bumps, an average top speed; the Wormmaster heavy and strong in bumps, slow to
        // start, a good top speed; the Bridge Crew (the Worker + the Caretaker on one tandem) balanced, good acceleration, slightly heavy;
        // an Elarim graceful, good handling, light; a young Cetacean in a hover aquarium heavy, wins bumps, a steady top speed; the
        // Machinist slow off the line, tough, wins bumps.
        public static readonly GcStats Panther = new GcStats { Racer = "Panther", Vehicle = "his hover pod", Top = 51.8f, Accel = 17.2f, Handling = 1.1f, Weight = 0.55f, Grip = 1.05f };
        public static readonly GcStats Wormmaster = new GcStats { Racer = "Wormmaster", Vehicle = "his pulse sled", Top = 52.4f, Accel = 11.5f, Handling = 0.86f, Weight = 1.6f, Grip = 1.05f };
        public static readonly GcStats BridgeCrew = new GcStats { Racer = "Bridge Crew", Vehicle = "their tandem", Top = 51.7f, Accel = 16.5f, Handling = 0.98f, Weight = 1.2f, Grip = 1.0f };
        public static readonly GcStats Elarim = new GcStats { Racer = "Elarim", Vehicle = "a garden glider", Top = 51.6f, Accel = 15.5f, Handling = 1.08f, Weight = 0.7f, Grip = 1.08f };
        public static readonly GcStats Cetacean = new GcStats { Racer = "Cetacean", Vehicle = "a hover aquarium", Top = 52.0f, Accel = 12.5f, Handling = 0.88f, Weight = 1.65f, Grip = 0.95f };
        public static readonly GcStats Machinist = new GcStats { Racer = "Machinist", Vehicle = "his repair rig", Top = 52.1f, Accel = 11.0f, Handling = 0.84f, Weight = 1.75f, Grip = 1.1f };
        public static readonly GcStats[] All = { Seven, Duchess, Tunneler, Nela, Viper, Scree, Ratwing, Panther, Wormmaster, BridgeCrew, Elarim, Cetacean, Machinist };
        /// <summary>QF37: racers that left the roster (a saved pick / best time / ghost of theirs falls back to 7). QF64: the Machinist is back.</summary>
        public static readonly string[] Retired = { "Juniper" };
        /// <summary>QF64: how many race at once - picked from the 13 (the players' racers + AI drawn for each race; one of each, never twice).</summary>
        public const int FieldSize = 8;
        /// <summary>QF67: the "Racers per race" choices on the Grand Circuit menu (humans included; 13 = everyone).</summary>
        public static readonly int[] FieldChoices = { 6, 8, 13 };
        /// <summary>QF67 (Dan): each track's home-world racers - one of them races there every time (the first one a player didn't take).</summary>
        public static string[] Home(string track) => track switch
        {
            "cattalus" => new[] { "Duchess" }, "lunar" => new[] { "Tunneler", "Scree" }, "venus" => new[] { "Wormmaster" },
            "mars" => new[] { "Bridge Crew", "Viper" }, "europa" => new[] { "Cetacean" }, "asteroid" => new[] { "Machinist" },
            "biaveh" => new[] { "Nela", "Ratwing" }, _ => new string[0]
        };
        /// <summary>The racer's key in gc_lines.json (speaker, lead_ / win_ / pass_ events): 7 = "seven", else the name in lower case,
        /// spaces as underscores ("bridge_crew").</summary>
        public string VoiceKey => this == Seven ? "seven" : Racer.ToLowerInvariant().Replace(' ', '_');
        /// <summary>QF60 (1): the largest value of each stat in the field - the racer-select bars run from 0 to these (honest: a 2 % gap looks like 2 %).</summary>
        public static float MaxTop => Mx(x => x.Top); public static float MaxAccel => Mx(x => x.Accel); public static float MaxHandling => Mx(x => x.Handling); public static float MaxWeight => Mx(x => x.Weight);
        static float Mx(System.Func<GcStats, float> f) { float m = 0f; foreach (var x in All) m = Mathf.Max(m, f(x)); return m; }
        public static int IndexOf(string racer) { int i = System.Array.FindIndex(All, s => s.Racer == racer); return i < 0 ? 0 : i; }
        public static GcStats Of(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];
    }

    /// <summary>
    /// Round 20: an anti-grav racer, simulated in track coordinates: s (metres along the lap), x (across, 0 = the centre line),
    /// psi (heading relative to the track, degrees), v (speed). It hovers on the surface and sticks to it whatever its "down" is
    /// (loops, the corkscrew, banks); the track's curvature turns the track under it, so the player steers through every bend.
    /// Walls scrape speed; an edge without a wall (the jump gaps) = airborne with world gravity until it lands on the track again
    /// (or misses it: back on at the last gate, a short penalty). Loops / the corkscrew hold a minimum speed (the assist) so
    /// nobody falls off upside down. Bumps push by weight, never wreck. Pickups: Push / Shield / Boost (non-lethal).
    /// </summary>
    public class GcRacer : MonoBehaviour
    {
        public GcStats Stats; public int Slot; public bool Human; public int PadIndex = -1; public string Label;
        public GcTrack Main; public GcTrack On;                 // the track it is on (the main line or the shortcut)
        public float S, X, Psi, V, Hover = 0.55f;
        public bool Air; Vector3 _airPos, _airVel; Quaternion _airRot; float _airT;
        public GcControls In;
        public Transform Visual;                              // the vehicle + rider (its local up = the track's up)
        public int Lap, NextGate = 1, Gates; public float Progress; public bool Finished; public float FinishTime; public int Place;
        /// <summary>QF46 (12): where it came to rest after its last lap (-1 = not yet).</summary>
        public float StoppedS = -1f;
        public bool Started; public float LapStart, BestLap = -1f, LastLap = -1f; public List<float> LapTimes = new List<float>();
        public float LastGateS; public int Falls, WallHits, Bumps, PushesHit, Shielded, Boosts, PadsTaken, Landings, FallThroughs, Respawns, PressHits;
        public GcPickup Item = GcPickup.None; public float ShieldT, SlowT, BoostT, StunLat, RespawnT;
        // ---- QF53 (Docs/RACING_MODE.md "Pickups" + "Reset"): the Comet's autopilot, the ghosting after a reset, a slide on a Slick, the
        // stall / stagger wobble of a Seeker / Bolt hit (all non-lethal: a slide, a wobble, a short speed cut - never a crash)
        public float CometT, GhostT, SlideT, WobbleT, WobbleDur = 1f, ResetCool; public bool WobbleSpin; public GcAI CometAI;
        public int Comets, SeekersFired, SlicksDropped, BoltsFired, SlicksHit, BoltsHit, SeekersHit, GateBoosts, PadBoosts, Resets, AutoResets, PostHits, Shortcuts;
        public const float CometTime = 7f, CometTop = 1.26f, ResetCooldown = 4f;
        float _progCheckT, _progAt; float _lastGroundS; GcTrack _lastGroundOn; float _fellAt = -1f; string _fallWhy; public float LastResetTook; public float TestStuck;
        /// <summary>QF53 (8) test: off the side of a jump on purpose (a hard shove sideways in the air).</summary>
        public void TestMissJump() { if (Air) _airVel += Quaternion.LookRotation(Vector3.ProjectOnPlane(_airVel, Vector3.up).normalized + Vector3.forward * 1e-4f, Vector3.up) * Vector3.right * 28f; }
        public const float MinAssistSpeed = 26f;
        public float AirTime; public bool OnShortcut => On != null && On != Main;
        public float LeanVis; Vector3 _lastWorld; public Vector3 WorldVel { get; private set; }
        public System.Action<GcRacer, string> Event;
        public GcAI AI;
        public float TopScale = 1f;                           // the AI's mild rubber band
        public float Distance => (Lap - 1) * Main.Length + Progress + (Lap == 0 && Progress < Main.Length * 0.5f ? Main.Length : 0f); // total race progress (for positions)
        public Vector3 WorldPos { get; private set; }
        public Quaternion WorldRot { get; private set; }

        public const float G = 16f;                            // gravity in the air (floaty arcade jumps)
        public const int GatesPerLap = 8;

        public void Init(GcTrack t, float s, float x)
        {
            // the grid is just behind the line: every gate counts as passed, so crossing the line starts lap 1 (Lap 0 -> 1 = "on lap 1")
            Main = t; On = t; S = s; X = x; Psi = 0f; V = 0f; Air = false; Lap = 0; NextGate = GatesPerLap; Progress = s; LastGateS = s; Started = false;
            Place3D(); _lastWorld = WorldPos;
        }

        // ------------------------------------------------------------------------------------------ the step
        public void Step(float dt, List<GcRacer> all)
        {
            if (Finished && AI == null && !Human) return;
            if (RespawnT > 0f) { RespawnT -= dt; if (RespawnT <= 0f) Respawn(); Place3D(); return; }
            ShieldT = Mathf.Max(0f, ShieldT - dt); SlowT = Mathf.Max(0f, SlowT - dt); BoostT = Mathf.Max(0f, BoostT - dt);
            GhostT = Mathf.Max(0f, GhostT - dt); SlideT = Mathf.Max(0f, SlideT - dt); WobbleT = Mathf.Max(0f, WobbleT - dt); ResetCool = Mathf.Max(0f, ResetCool - dt);
            if (CometT > 0f) { CometT -= dt; if (CometT <= 0f) { CometT = 0f; BoostT = Mathf.Max(BoostT, 1.2f); Event?.Invoke(this, "comet_end"); } }
            if (Air) { StepAir(dt); Place3D(); return; }
            On.Frame(S, out _, out _, out float hw);
            var fl = On.Flags(S);
            // speed: throttle toward the top speed (boost lifts it), brake, drag; air-brakes bleed a little
            float top = CometT > 0f ? Stats.Top * CometTop : Stats.Top * TopScale * (SlowT > 0f ? 0.72f : 1f) + (BoostT > 0f ? 16f : 0f);
            float acc = Stats.Accel * (V < top * 0.5f ? 1.25f : 1f);
            if (In.Throttle > 0.05f && V < top) V = Mathf.Min(top, V + acc * In.Throttle * dt);
            else if (V > top) V = Mathf.MoveTowards(V, top, 9f * dt);
            if (In.Brake > 0.05f) V = Mathf.Max(0f, V - 30f * In.Brake * dt);
            V -= (0.012f * V + (In.Throttle < 0.05f ? 3f : 0f)) * dt;
            if (In.AirL || In.AirR) V -= 3.5f * dt;
            if ((fl & GcTrack.F.Assist) != 0 && V < MinAssistSpeed) V = Mathf.MoveTowards(V, MinAssistSpeed, 40f * dt);   // nobody falls off a loop
            if (GcGame.Old && (fl & GcTrack.F.Boost) != 0 && Mathf.Abs(X) < 2.6f) { if (BoostT < 0.6f) { Event?.Invoke(this, "boostpad"); } BoostT = Mathf.Max(BoostT, 1.1f); }
            if (TestStuck > 0f) { TestStuck -= dt; V = 0f; }   // QF53 (8) test: pinned against scenery
            V = Mathf.Max(0f, V);
            // steering: the heading relative to the track; the track's own bend turns it the other way
            float steer = Mathf.Clamp(In.Steer, -1f, 1f) * (SlideT > 0f ? 0.25f : 1f);   // QF53: on a Slick the stick barely bites
            WallCool = Mathf.Max(0f, WallCool - dt);
            if (BounceT > 0f) { BounceT -= dt; if (steer * Mathf.Sign(X) > 0f) steer *= 0.3f; }   // QF55 (34): just off a wall, steering back into it barely bites
            float rate = 62f * Stats.Handling * (1f - 0.35f * Mathf.Clamp01(V / 60f));
            float turn = steer * rate;
            if (In.AirL) turn -= 48f * Stats.Handling; if (In.AirR) turn += 48f * Stats.Handling;
            float curv = On.Curv(S);
            float ds = V * Mathf.Cos(Psi * Mathf.Deg2Rad) * dt;
            Psi += turn * dt - curv * ds;
            // grip: the heading relaxes back toward the travel direction a little when not steering (anti-grav slide feel)
            if (Mathf.Abs(steer) < 0.1f && !In.AirL && !In.AirR && SlideT <= 0f) Psi = Mathf.MoveTowards(Psi, 0f, 6f * Stats.Grip * dt);
            if (BounceT > 0f && !GcGame.Old) Psi = Mathf.MoveTowards(Psi, 0f, 70f * dt);   // QF55 (34): the nose eases back along the track after a bounce
            if (SlideT > 0f) Psi += Mathf.Sin(Time.time * 9f + Slot) * 70f * dt;   // QF53: the slide - the tail swings, grip comes back as it ends
            Psi = Mathf.Clamp(Psi, -80f, 80f);
            X += V * Mathf.Sin(Psi * Mathf.Deg2Rad) * dt + StunLat * dt; StunLat = Mathf.MoveTowards(StunLat, 0f, 14f * dt);
            Advance(ds);
            On.Frame(S, out _, out _, out hw);
            fl = On.Flags(S);
            // the jump: the ribbon stops - airborne from here
            if ((fl & GcTrack.F.Gap) != 0) { TakeOff(); Place3D(); return; }
            // walls (or the edge)
            float lim = hw - 0.9f;
            if (Mathf.Abs(X) > lim)
            {
                if ((fl & GcTrack.F.Walls) != 0 || (fl & (GcTrack.F.Loop | GcTrack.F.Cork)) != 0)
                {
                    float sg = Mathf.Sign(X); X = sg * lim;
                    if (GcGame.Old) { if (Psi * sg > 0f) { float hit0 = Mathf.Sin(Mathf.Abs(Psi) * Mathf.Deg2Rad); float k0 = CometT <= 0f ? 1f - Mathf.Clamp01(hit0 * 0.9f) * 0.5f : 1f; V *= k0; WallKeptSum += k0; Psi = -Psi * 0.25f; WallHits++; Event?.Invoke(this, "wall"); } else V -= 2f * dt; }
                    else if (Psi * sg > 0f || StunLat * sg > 0f)
                    {
                        // QF55 (34, Dan): the wall DEFLECTS - the heading reflects off it, a push back toward the middle, a modest speed
                        // loss by the angle (a glancing touch keeps ~96 %, a head-on hit ~70 %), the nose eased back along the track. One
                        // bounce per contact (0.3 s), so pressing into the wall never grinds the speed away frame after frame.
                        float ang = Mathf.Abs(Psi), hit = Mathf.Sin(ang * Mathf.Deg2Rad);
                        if (WallCool <= 0f)
                        {
                            float keep = Mathf.Lerp(0.96f, 0.70f, Mathf.Clamp01((ang - 6f) / 54f));
                            if (CometT <= 0f) V *= keep; else keep = 1f;
                            WallHits++; WallKeptSum += keep; WallCool = 0.3f; Event?.Invoke(this, "wall");
                        }
                        Psi = -Psi * 0.55f; StunLat = -sg * Mathf.Lerp(3f, 10f, hit); BounceT = 0.4f;
                    }
                    else V -= 1f * dt;
                }
                else if (Mathf.Abs(X) > hw + 0.4f) { FallOff("off the edge"); Place3D(); return; }
            }
            Bump(all);
            _lastGroundS = S; _lastGroundOn = On;
            NoProgressCheck(dt);
            Place3D();
        }

        void Advance(float ds)
        {
            float before = S;
            S += ds;
            if (On == Main)
            {
                // the shortcut: at the fork, on the fork side of the track -> onto the branch
                var b = Main.Branch;
                if (b != null && ds > 0f)
                {
                    float a0 = Main.Ahead(b.JoinFrom, before), a1 = Main.Ahead(b.JoinFrom, S);
                    if (a1 < a0 && X * b.ForkSide > 3.5f) { On = b; S = a1; X = X - b.ForkSide * (Main.HalfW[Main.Idx(b.JoinFrom)] - 5f); X = Mathf.Clamp(X, -3f, 3f); Shortcuts++; Event?.Invoke(this, "shortcut"); }
                }
                if (On == Main && S >= Main.Length) S -= Main.Length;
                if (On == Main && S < 0f) S += Main.Length;
            }
            else
            {
                if (S >= On.Length - 0.5f) { var b = On; S = b.JoinTo + (S - b.Length); On = Main; X = Mathf.Clamp(X + b.ForkSide * 1.5f, -5f, 5f); Event?.Invoke(this, "rejoin"); }
                if (S < 0f) { S = Main.Branch.JoinFrom; On = Main; }
            }
            // progress along the MAIN line (the shortcut counts linearly from its fork to its join)
            float prog = On == Main ? S : Main.Wrap(Main.Branch.JoinFrom + (S / On.Length) * Main.Ahead(Main.Branch.JoinFrom, Main.Branch.JoinTo));
            // gates, in order; the lap counts at the line with every gate passed
            float gateLen = Main.Length / GatesPerLap;
            int gNow = Mathf.FloorToInt(prog / gateLen);
            while (NextGate < GatesPerLap && gNow >= NextGate && gNow - NextGate < 2) { NextGate++; Gates++; LastGateS = Main.Wrap((NextGate - 1) * gateLen + 2f); Event?.Invoke(this, "gate"); }
            if (NextGate >= GatesPerLap && prog < gateLen * 0.5f && Progress > Main.Length - gateLen)
            {
                Lap++; NextGate = 1; LastGateS = 2f;
                float now = Time.time;
                if (Started) { LastLap = now - LapStart; LapTimes.Add(LastLap); if (BestLap < 0f || LastLap < BestLap) BestLap = LastLap; }
                Started = true; LapStart = now;
                Event?.Invoke(this, "lap");
            }
            Progress = prog;
        }

        void TakeOff()
        {
            Air = true; AirTime = 0f; _airT = 0f; _wasAbove = true;
            On.Frame(S, out var p, out var r, out _);
            // launch along the kicker's lip (the track at the gap's start is pitched up); the jump assist: at least the speed that carries
            // the racer to the far side's surface (a slow racer still makes it - a fast one lands further down the landing ramp)
            var launchDir = (r * Quaternion.Euler(0f, Psi * 0.5f, 0f) * Vector3.forward).normalized;
            int i0 = On.Idx(S), i1 = i0; while ((On.Flag[i1 % On.Count] & GcTrack.F.Gap) != 0 && i1 - i0 < 400) i1++;
            var land = On.P[i1 % On.Count] + On.R[i1 % On.Count] * new Vector3(X, Hover, 0f);
            var start = p + r * new Vector3(X, Hover, 0f);
            var flat = land - start; float dh = flat.y; flat.y = 0f; float D = flat.magnitude;
            float th = Mathf.Asin(Mathf.Clamp(launchDir.y, -0.9f, 0.9f)); float cos = Mathf.Cos(th), tan = Mathf.Tan(th);
            float need = (D * tan - dh) > 0.5f ? Mathf.Sqrt(G * D * D / (2f * cos * cos * (D * tan - dh))) : 40f;
            // Round 21: and at most the speed that still comes down on the landing ramp (~35 m past the gap's end): the longer Stage 2
            // gaps (65-75 m, 14-15 deg kickers) threw a boosted Duchess past the landing (the Python model: 51 falls on the asteroid)
            int i2 = Mathf.Min(i1 + 35, i1 + 400); var land2 = On.P[i2 % On.Count] + On.R[i2 % On.Count] * new Vector3(X, Hover, 0f);
            var flat2 = land2 - start; float dh2 = flat2.y; flat2.y = 0f; float D2 = flat2.magnitude;
            float most = (D2 * tan - dh2) > 0.5f ? Mathf.Sqrt(G * D2 * D2 / (2f * cos * cos * (D2 * tan - dh2))) : 999f;
            float v = Mathf.Clamp(V, need * 1.04f, Mathf.Max(need * 1.08f, most * 0.97f)); if (V < need) JumpAssists++; if (V > v + 0.5f) JumpCaps++;
            _airPos = start; _airVel = launchDir * v; _airRot = Quaternion.LookRotation(launchDir, r * Vector3.up);
            _gapEnd = i1 % On.Count;
            Event?.Invoke(this, "jump");
        }
        bool _wasAbove; int _gapEnd; public int JumpAssists, JumpCaps;

        void StepAir(float dt)
        {
            AirTime += dt; _airT += dt;
            _airVel += Vector3.down * G * dt;
            if (In.AirL) _airVel = Quaternion.AngleAxis(-25f * dt, Vector3.up) * _airVel; if (In.AirR) _airVel = Quaternion.AngleAxis(25f * dt, Vector3.up) * _airVel;
            _airVel += Vector3.ProjectOnPlane(_airRot * Vector3.right, Vector3.up) * (In.Steer * 6f * dt);
            var next = _airPos + _airVel * dt;
            // landing: the nearest ribbon sample past the gap; land when the racer comes down THROUGH its surface level from above
            int ni = On.Nearest(next, _gapEnd + 30, 60);
            On.Frame(ni * GcTrack.Step, out var tp, out var tr, out var hw);
            var loc = Quaternion.Inverse(tr) * (next - tp);
            bool overRoad = (On.Flag[ni] & GcTrack.F.Gap) == 0 && Mathf.Abs(loc.x) < hw + 0.3f && Mathf.Abs(loc.z) < 1.5f;
            if (overRoad && loc.y <= Hover)
            {
                if (!_wasAbove || loc.y < -2.5f) FallThroughs++;   // came up from under the surface (or deep below it): counted, must stay 0
                // landed: back into track coordinates; the speed into the surface is lost (a landing thump)
                S = ni * GcTrack.Step; X = Mathf.Clamp(loc.x, -(hw - 1f), hw - 1f);
                var lv = Quaternion.Inverse(tr) * _airVel; V = Mathf.Max(0f, new Vector2(lv.x, lv.z).magnitude * 0.96f);
                Psi = Mathf.Clamp(Mathf.Atan2(lv.x, lv.z) * Mathf.Rad2Deg, -40f, 40f);
                Air = false; Landings++; Event?.Invoke(this, "land");
                return;
            }
            if (overRoad) _wasAbove = loc.y > Hover;
            // QF53 (8): a racer that has missed the landing is seen at once (under the landing surface, or well wide of it and below it)
            //  - before, it fell for up to 6 s (or 44 m under the track's lowest point) before anything happened
            if (!GcGame.Old && _airVel.y < 0f && ((Mathf.Abs(loc.z) < 3f && loc.y < -5f && Mathf.Abs(loc.x) < hw + 8f) || (Mathf.Abs(loc.x) > hw + 6f && loc.y < -3f))) { FallOff("missed the landing"); return; }
            _airPos = next; _airRot = Quaternion.Slerp(_airRot, Quaternion.LookRotation(_airVel.sqrMagnitude > 1f ? _airVel.normalized : _airRot * Vector3.forward, Vector3.up), dt * 2f);
            if (_airT > (GcGame.Old ? 6f : 4f) || _airPos.y < LowestY - (GcGame.Old ? 40f : 12f)) FallOff("missed the landing");
        }
        public static float LowestY = -60f;

        void FallOff(string why)
        {
            Falls++; Air = false; RespawnT = GcGame.Old ? 1.4f : 0.7f; V = 0f; _fellAt = Time.time; _fallWhy = why;
            Event?.Invoke(this, "fall:" + why);
        }
        void Respawn()
        {
            if (GcGame.Old) { On = Main; S = LastGateS; X = 0f; Psi = 0f; V = 18f; Air = false; Respawns++; ShieldT = Mathf.Max(ShieldT, 1.5f); Event?.Invoke(this, "respawn"); return; }
            // QF53 (8): back on the line just before the kicker it fell from (not the last of the eight gates, up to 1/8 lap behind), at a
            // speed the jump assist carries over the gap, ghosted for a moment
            float from = (_lastGroundOn ?? Main) == Main ? _lastGroundS : Main.Branch != null ? Main.Branch.JoinTo : LastGateS;
            int gi = Main.Idx(from); for (int k = 0; k < 200 && (Main.Flag[gi] & GcTrack.F.Gap) != 0; k++) gi = (gi - 1 + Main.Count) % Main.Count;
            float back = Mathf.Max(0.5f, gi * GcTrack.Step - 45f);   // never back across the line (it would undo a lap)
            On = Main; S = back; X = 0f; Psi = 0f; V = 34f; Air = false; Respawns++; GhostT = 1.2f; ShieldT = Mathf.Max(ShieldT, 0.6f);
            Advance(0f); _progAt = Distance; _progCheckT = 0f;
            float took = _fellAt > 0f ? Time.time - _fellAt : 0f; LastResetTook = took;
            GcGame.Log($"GC RESET (QF53 8): {Label} {(Human ? "(player) " : "")}fell - {_fallWhy}; back on the line at s {S:0} (before the kicker), {took:0.0} s after leaving the track");
            Event?.Invoke(this, "respawn");
        }

        void Bump(List<GcRacer> all)
        {
            foreach (var o in all)
            {
                if (o == this || o.Air || Air || o.RespawnT > 0f || o.On != On || CometT > 0f || o.CometT > 0f || GhostT > 0f || o.GhostT > 0f) continue;   // QF53: a comet / a ghosted racer passes through
                float ds = On.Closed ? Mathf.DeltaAngle(0f, 0f) + (o.S - S) : o.S - S;
                if (On.Closed) { float L = On.Length; if (ds > L * 0.5f) ds -= L; if (ds < -L * 0.5f) ds += L; }
                float dx = o.X - X;
                if (Mathf.Abs(ds) < 3.2f && Mathf.Abs(dx) < 1.9f)
                {
                    // push apart across the track by weight (the heavier one moves less), trade a little speed
                    float wSum = Stats.Weight + o.Stats.Weight; float mine = o.Stats.Weight / wSum;
                    float sep = 1.9f - Mathf.Abs(dx); float sg = dx >= 0f ? -1f : 1f;
                    if (ShieldT <= 0f) { X += sg * sep * mine; StunLat += sg * 4f * mine; }
                    if (o.ShieldT <= 0f) { o.X -= sg * sep * (1f - mine); o.StunLat -= sg * 4f * (1f - mine); }
                    if (ds > 0f && ds < 3.2f && V > o.V) { float dv = (V - o.V) * 0.5f; V -= dv * (o.Stats.Weight / wSum); o.V += dv * (Stats.Weight / wSum); }
                    if (Slot < o.Slot) { Bumps++; Event?.Invoke(this, "bump"); }
                }
            }
        }

        // ------------------------------------------------------------------------------------------ QF53 (8): reset to the track
        /// <summary>Not moving along the track while trying to (throttle on) for 3 s = stuck: put back on the line.</summary>
        void NoProgressCheck(float dt)
        {
            if (GcGame.Old || Finished || GcGame.I == null || !GcGame.I.Running) { _progCheckT = 0f; _progAt = Distance; return; }
            if (In.Throttle < 0.3f || CometT > 0f) { _progCheckT = 0f; _progAt = Distance; return; }
            // rolling: 3 s since it last made 6 m of headway
            if (Distance - _progAt >= 6f) { _progAt = Distance; _progCheckT = 0f; return; }
            _progCheckT += dt;
            if (_progCheckT >= 3f) { ResetToTrack("no progress for 3 s", true); _progCheckT = 0f; _progAt = Distance; }
        }
        /// <summary>The reset button (and the automatic reset): back on the racing line a little BEHIND where it is (never ahead, never back
        /// across the line), facing forward at a moderate speed, ghosted ~1.2 s so nobody hits it; a 4 s cooldown for the button.</summary>
        public bool ResetToTrack(string cause, bool auto = false)
        {
            if (Finished || RespawnT > 0f) return false;
            if (!auto && ResetCool > 0f) return false;
            float t0 = Time.time;
            var on = Air ? (_lastGroundOn ?? On) : On; float s = Air ? _lastGroundS : S;
            if (on == Main)
            {
                if (Air) { int gi = Main.Idx(s); for (int k = 0; k < 200 && (Main.Flag[gi] & GcTrack.F.Gap) != 0; k++) gi = (gi - 1 + Main.Count) % Main.Count; s = gi * GcTrack.Step - 45f; }
                else s -= 12f;
                if (s < 0.5f) s = Mathf.Min(Air ? _lastGroundS : S, 0.5f);   // never back across the line (it would undo a lap)
                s = Main.Wrap(s);
            }
            else s = Mathf.Max(1f, s - 12f);
            TestStuck = 0f; On = on; S = s; X = 0f; Psi = 0f; V = 26f; Air = false; SlideT = 0f; WobbleT = 0f; StunLat = 0f; GhostT = 1.2f; ResetCool = ResetCooldown;
            Resets++; if (auto) AutoResets++;
            Advance(0f); _progAt = Distance; _progCheckT = 0f; LastResetTook = 0f;
            GcGame.Log($"GC RESET (QF53 8): {Label} {(Human ? "(player) " : "")}{cause} - back on the line at s {S:0}{(On != Main ? " (the shortcut)" : "")}, facing forward at {V * 3.6f:0} km/h, ghosted 1.2 s");
            Event?.Invoke(this, "reset:" + cause);
            Place3D();
            return true;
        }

        // ------------------------------------------------------------------------------------------ pickups
        public void Give(GcPickup p) { if (Item != GcPickup.None) return; Item = p; PadsTaken++; Event?.Invoke(this, "pickup:" + p); }
        public GcRacer UseItem(List<GcRacer> all)
        {
            var it = Item; if (it == GcPickup.None) return null; Item = GcPickup.None;
            switch (it)
            {
                case GcPickup.Boost: BoostT = 2.2f; V += 8f; Boosts++; Event?.Invoke(this, "use:boost"); return null;
                case GcPickup.Shield: ShieldT = 5f; Event?.Invoke(this, "use:shield"); return null;
                case GcPickup.Comet:
                    // QF53 (2): never in the final ~15 % of the last lap - held that long, it is a plain boost
                    if (GcGame.I != null && Lap >= GcGame.I.Laps && Progress > Main.Length * 0.85f) { BoostT = 2.2f; V += 8f; Boosts++; Event?.Invoke(this, "use:boost"); return null; }
                    CometT = CometTime; Comets++; CometAI = new GcAI(4000 + Slot, 1f) { ShortcutChance = 0f }; SlideT = 0f; WobbleT = 0f; Event?.Invoke(this, "use:comet"); return null;
                case GcPickup.Seeker: SeekersFired++; Event?.Invoke(this, "use:seeker"); GcGame.I?.FireSeeker(this); return null;
                case GcPickup.Slick: SlicksDropped++; Event?.Invoke(this, "use:slick"); GcGame.I?.DropSlick(this); return null;
                case GcPickup.Bolt: BoltsFired++; Event?.Invoke(this, "use:bolt"); return GcGame.I?.FireBolt(this);
                case GcPickup.Push:
                {
                    // the telekinesis wave: the nearest racer ahead within 45 m (same line) is nudged off its line and slowed
                    GcRacer best = null; float bd = 45f;
                    foreach (var o in all) { if (o == this || o.RespawnT > 0f) continue; float d = o.Distance - Distance; if (d > 0f && d < bd) { bd = d; best = o; } }
                    Event?.Invoke(this, "use:push");
                    if (best != null) best.TakePush(this);
                    return best;
                }
            }
            return null;
        }
        /// <summary>QF53: is it safe from hits right now (a comet phases through; a reset racer is ghosted)?</summary>
        /// <summary>QF55 (33/35): who hit it last (a Push, Bolt, Seeker or Slick) - GcVoice's hit_other / got_hit.</summary>
        public GcRacer HitBy;
        /// <summary>QF55 (34): wall bounces - the cooldown per contact, the bounce's ease-back, the speed kept (for the average).</summary>
        public float WallCool, BounceT, WallKeptSum;
        public bool Untouchable => CometT > 0f || GhostT > 0f || RespawnT > 0f || Finished;
        /// <summary>QF53 (3): a Slick under it - grip goes, it slides ~1 s (a Shield takes it once).</summary>
        public bool TakeSlick()
        {
            if (Untouchable || Air) return false;
            if (ShieldT > 0f) { ShieldT = 0f; Shielded++; Event?.Invoke(this, "shielded"); return true; }
            SlicksHit++; SlideT = 1.0f; V *= 0.9f; Event?.Invoke(this, "slid"); return true;
        }
        /// <summary>QF53 (3): a Bolt (a ~1 s stagger) or the Seeker (a ~1.5 s spin-out stall) - a wobble and a speed cut, never a crash.</summary>
        public void TakeStrike(bool seeker)
        {
            if (Untouchable) return;
            if (ShieldT > 0f) { ShieldT = 0f; Shielded++; Event?.Invoke(this, "shielded"); return; }
            if (seeker) { SeekersHit++; WobbleT = WobbleDur = 1.5f; WobbleSpin = true; SlowT = Mathf.Max(SlowT, 1.5f); V *= 0.55f; BoostT = 0f; Event?.Invoke(this, "seeker_hit"); }
            else { BoltsHit++; WobbleT = WobbleDur = 1.0f; WobbleSpin = false; SlowT = Mathf.Max(SlowT, 1.0f); V *= 0.8f; StunLat += (X > 0f ? -1f : 1f) * 5f; Event?.Invoke(this, "bolt_hit"); }
        }
        public void TakePush(GcRacer from)
        {
            HitBy = from;
            if (Untouchable) return;
            if (ShieldT > 0f) { Shielded++; Event?.Invoke(this, "shielded"); return; }
            PushesHit++; SlowT = 1.3f; V *= 0.88f; StunLat += (X > 0f ? -1f : 1f) * 9f; if (!Air) Psi += (X > 0f ? -1f : 1f) * 8f;
            Event?.Invoke(this, "pushed");
        }

        // ------------------------------------------------------------------------------------------ the 3D placement
        void Place3D()
        {
            if (Air) { WorldPos = _airPos; WorldRot = _airRot; }
            else if (RespawnT > 0f) { /* hold where it fell (dropping) */ WorldPos += Vector3.down * 9f * Time.deltaTime; }
            else
            {
                On.Frame(S, out var p, out var r, out _);
                float bob = Mathf.Sin(Time.time * 3.1f + Slot) * 0.05f;
                WorldPos = p + r * new Vector3(X, Hover + bob, 0f);
                LeanVis = Mathf.Lerp(LeanVis, -Mathf.Clamp(In.Steer + (In.AirR ? 0.8f : 0f) - (In.AirL ? 0.8f : 0f), -1.2f, 1.2f) * 16f, Time.deltaTime * 6f);
                WorldRot = r * Quaternion.Euler(0f, Psi, 0f) * Quaternion.Euler(0f, 0f, LeanVis);
            }
            float dt = Mathf.Max(1e-4f, Time.deltaTime); WorldVel = (WorldPos - _lastWorld) / dt; _lastWorld = WorldPos;
            transform.SetPositionAndRotation(WorldPos, WorldRot);
            // QF53: the stall / stagger / slide shown on the vehicle only (the racer's own frame - and the camera on it - stays steady)
            if (Visual != null)
            {
                float yaw = 0f;
                if (WobbleT > 0f) { float k = 1f - WobbleT / Mathf.Max(0.01f, WobbleDur); yaw = WobbleSpin ? 360f * Mathf.SmoothStep(0f, 1f, k) : Mathf.Sin(k * Mathf.PI * 4f) * 22f * (1f - k); }
                if (SlideT > 0f) yaw += Mathf.Sin(Time.time * 9f + Slot) * 18f * SlideT;
                Visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
        public void Snap() => Place3D();
    }

    public enum GcPickup { None, Push, Shield, Boost, Comet, Seeker, Slick, Bolt }   // QF53: Comet / Seeker / Slick / Bolt added
}
