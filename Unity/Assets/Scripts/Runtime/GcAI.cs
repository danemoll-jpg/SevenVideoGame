using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 20: the AI driver (also the test bot that plays a human slot through a virtual pad). It rides a racing line (toward the
    /// inside of the bends ahead, wide on the way in), steers with a feed-forward for the bend plus a correction to its line, uses the
    /// air-brakes in tight bends, takes the shortcut some of the time, uses its pickups (boost on a straight, push when someone is close
    /// ahead, shield when someone is close behind) and avoids the racer just ahead. Mild rubber band: a little faster when far behind the
    /// best human, a little slower when far ahead. Skill 0..1 (a good player beats skill 0.85).
    /// Round 21: the AI is tuned against a human-like driver (<see cref="HumanLike"/>, the test bot that plays the human slots in the
    /// check runs: it reacts 0.16 s late, looks less far ahead and rides a timid line, lifts in the tight bends, steers with a little
    /// noise, reaches for the air-brakes late). Skill sets the AI's pace (<see cref="Pace"/>: 0.95 .. 1.0 of the vehicle's top speed);
    /// the Python model (Tools/Model/gc_sim.py) puts a human-like lap within ~1 % of a perfect one on these wide tracks, so the field's
    /// quick AI (skill 0.95) races a human-like driver and the slower one (0.8) is beaten by one. The AI reads the foundry's presses
    /// (rides the open half, or eases off to arrive after one rises).
    /// </summary>
    public class GcAI
    {
        public float Skill = 0.85f; public float ShortcutChance = 0.5f;
        /// <summary>Round 21: the human-like test driver (see the class summary).</summary>
        public bool HumanLike;
        /// <summary>Round 21: the AI's top-speed factor from its skill (0.8 -> 0.95, 0.95 -> 1.0).</summary>
        public float Pace => HumanLike ? 1f : Tune != null ? Mathf.Lerp(Tune.PaceLo, Tune.PaceHi, Mathf.InverseLerp(0.8f, 0.95f, Skill)) : Mathf.Lerp(0.95f, 1f, Mathf.InverseLerp(0.8f, 0.95f, Skill));
        /// <summary>QF59 (3): the field AI's difficulty numbers (GcDifficulty; set in GcGame.SpawnField). Null = Hard / as before (the Comet's
        /// autopilot, a finished racer coasting, the test drivers).</summary>
        public GcDifficulty.Tuning Tune;
        /// <summary>QF59 (3): the "casual player" test driver - a human-like driver a step weaker (later reactions, a shakier stick, lifts
        /// earlier in the bends, rarely takes the shortcut): a person on a Steam Deck who knows the track, not a practised one.</summary>
        public bool Casual;
        public int Mistakes; float _mkNext = -1f, _mkT; int _mkKind; readonly Queue<float> _mkLag = new Queue<float>();
        readonly System.Random _rnd; bool _takeShortcut; int _shortcutLap = -1; float _itemHeld, _wobbleT, _wobble;
        readonly Queue<float> _lag = new Queue<float>(); float _noise, _noiseT; public int PressDodges;
        public GcAI(int seed, float skill) { _rnd = new System.Random(seed); Skill = skill; _seed = seed; }
        readonly int _seed; public int Threads; float _threadS = -1f, _threadSide; public float Guts => HumanLike ? 0.3f : Mathf.Lerp(0.25f, 0.6f, Mathf.InverseLerp(0.86f, 0.96f, Skill));
        public static GcAI Human(int seed) { var a = new GcAI(seed, 0.85f) { HumanLike = true, ShortcutChance = 0.35f }; return a; }
        public static GcAI CasualDriver(int seed) => new GcAI(seed, 0.8f) { HumanLike = true, Casual = true, ShortcutChance = 0.15f };

        public GcControls Drive(GcRacer me, List<GcRacer> all, float dt)
        {
            var c = new GcControls { Throttle = 1f };
            if (me.Air) { c.Steer = 0f; return c; }
            var t = me.On; float v = Mathf.Max(me.V, 8f);
            t.Frame(me.S, out _, out _, out float hw);
            // the racing line: toward the inside of the bend 25-45 m ahead
            float look = Mathf.Clamp(v * 0.7f, 18f, 40f) * (HumanLike ? 0.6f : 1f);
            float cAhead = (t.Curv(me.S + look * 0.6f) + t.Curv(me.S + look)) * 0.5f;
            float lineX = Mathf.Clamp(cAhead * 90f, -1f, 1f) * (hw - 2.2f) * (HumanLike ? 0.55f : 1f);
            // the shortcut: decided once per lap, a little before the fork: ride the fork side
            var b = me.Main.Branch;
            if (b != null && me.On == me.Main)
            {
                if (_shortcutLap != me.Lap) { _shortcutLap = me.Lap; _takeShortcut = _rnd.NextDouble() < ShortcutChance; }
                float toFork = me.Main.Ahead(me.S, b.JoinFrom);
                if (_takeShortcut && toFork < 90f) lineX = b.ForkSide * (me.Main.HalfW[me.Main.Idx(b.JoinFrom)] - 2f);
                else if (!_takeShortcut && toFork < 40f) lineX = -b.ForkSide * 2f;
            }
            // avoid the racer just ahead on the same line
            foreach (var o in all)
            {
                if (o == me || o.On != me.On || o.Air) continue;
                float d = o.S - me.S; if (t.Closed) { float L = t.Length; if (d < -L * 0.5f) d += L; if (d > L * 0.5f) d -= L; }
                if (d > 0f && d < 14f && Mathf.Abs(o.X - lineX) < 2.4f && me.V > o.V - 1f) lineX = o.X + (o.X > 0f ? -2.8f : 2.8f);
            }
            // Round 21: the foundry's presses - ride the open half; if both are a risk, ease off to arrive after it rises
            float ease = 1f;
            var g = GcGame.I;
            // QF53 (5): a skilled driver sometimes threads a press as it closes (the gate boost) when the timing works
            // (once decided it commits until it is through - a decision that flipped frame to frame put it under the block)
            if (_threadS >= 0f && (me.On != me.Main || me.Main.Ahead(me.S, _threadS) > 80f || (me.Main.Ahead(me.S, _threadS) > 4f && g != null && !g.ThreadStillOk(me, _threadS)))) _threadS = -1f;   // through it, or the timing went bad: drop the pass
            if (g != null && !GcGame.Old && g.PressList.Count > 0 && Skill >= 0.88f && _threadS < 0f && g.PressThread(me, Mathf.Clamp(v * 1.6f, 25f, 70f), _seed + me.Lap * 7, Guts, out var tps, out var tside))
            { _threadS = tps; _threadSide = tside; Threads++; }
            if (_threadS >= 0f) { lineX = _threadSide * Mathf.Min(3.2f, hw - 2f); }
            else if (_threadS < 0f && g != null && g.PressList.Count > 0 && g.PressAhead(me, Mathf.Clamp(v * 1.6f, 25f, 70f), out var ps, out var pside))
            {
                lineX = -pside * Mathf.Min(3.2f, hw - 2f); PressDodges++;
                if (Mathf.Abs(me.X - lineX) > 2.5f && me.On.Ahead(me.S, ps) < 18f) ease = 0.35f;
            }
            // QF53 (6): over a boost pad when it is near the line anyway (some pads sit off the ideal line - a choice); QF53 (4) weave the
            // shortcut's posts
            if (g != null && !GcGame.Old)
            {
                float px = g.PadAhead(me, Mathf.Clamp(v * 1.2f, 25f, 55f));
                if (!float.IsNaN(px) && Mathf.Abs(px - lineX) < (HumanLike ? 2.5f : 4.6f)) lineX = px;
                float post = g.PostAhead(me, Mathf.Clamp(v * 0.7f, 12f, 30f));
                if (!float.IsNaN(post)) lineX = post > 0f ? post - 3.1f : post + 3.1f;
            }
            // a little human wobble at lower skill
            _wobbleT -= dt; if (_wobbleT <= 0f) { _wobbleT = 0.6f + (float)_rnd.NextDouble(); _wobble = ((float)_rnd.NextDouble() - 0.5f) * (1f - Skill) * 3f; }
            lineX = Mathf.Clamp(lineX + _wobble, -(hw - 1.4f), hw - 1.4f);
            // QF59 (3): Easy / Normal - a person's mistakes now and then (a wide line out of the bend, a late lift, a slow reaction)
            MistakeTick(me, t, dt, hw);
            if (_mkT > 0f && _mkKind == 0) lineX = (cAhead >= 0f ? -1f : 1f) * (hw - 0.8f);
            // steering: feed-forward for the bend under it + a heading toward the line
            float rate = 62f * me.Stats.Handling * (1f - 0.35f * Mathf.Clamp01(me.V / 60f));
            float need = t.Curv(me.S + v * 0.12f) * me.V;                       // deg/s the bend turns the track
            float aim = Mathf.Atan2(lineX - me.X, Mathf.Max(10f, v * 0.9f)) * Mathf.Rad2Deg;
            float psiErr = aim - me.Psi;
            float want = need + psiErr * 3.2f;
            // beyond what the stick alone turns: the air-brake on that side, the stick trimming the rest (continuous, no hunting)
            float air = 48f * me.Stats.Handling;
            if (want > rate * 0.95f) c.AirR = true; else if (want < -rate * 0.95f) c.AirL = true;
            c.Steer = Mathf.Clamp((want - (c.AirR ? air : 0f) + (c.AirL ? air : 0f)) / rate, -1f, 1f);
            // brake only when a bend is far beyond what steering + air-brakes can take at this speed
            float max = rate + 48f * me.Stats.Handling;
            if (Mathf.Abs(need) > max * 1.08f) { c.Throttle = 0.2f; c.Brake = 0.5f; }
            c.Throttle *= ease;
            if (_mkT > 0f && _mkKind == 1) { c.Throttle = Mathf.Min(c.Throttle, 0.25f); c.Brake = Mathf.Max(c.Brake, 0.3f); c.AirL = c.AirR = false; }
            if (_mkT > 0f && _mkKind == 2)
            {
                _mkLag.Enqueue(c.Steer); while (_mkLag.Count > Mathf.Max(1, Mathf.RoundToInt(0.32f / Mathf.Max(0.005f, dt)))) _mkLag.Dequeue();
                c.Steer = _mkLag.Peek();
            }
            else _mkLag.Clear();
            if (HumanLike)
            {
                // a person: reacts a beat late, a little noise on the stick, lifts in the tight bends, the air-brakes only well past the limit
                _noiseT -= dt; if (_noiseT <= 0f) { _noiseT = 0.4f + (float)_rnd.NextDouble() * 0.6f; _noise = ((float)_rnd.NextDouble() - 0.5f) * (Casual ? 0.5f : 0.35f); }
                _lag.Enqueue(c.Steer + _noise); while (_lag.Count > Mathf.Max(1, Mathf.RoundToInt((Casual ? 0.24f : 0.16f) / Mathf.Max(0.005f, dt)))) _lag.Dequeue();
                c.Steer = Mathf.Clamp(_lag.Peek(), -1f, 1f);
                if (Mathf.Abs(need) > rate * (Casual ? 0.75f : 0.85f)) c.Throttle = Mathf.Min(c.Throttle, Casual ? 0.5f : 0.55f);
                if ((c.AirL || c.AirR) && Mathf.Abs(want) < rate * 1.3f) { c.AirL = c.AirR = false; }
            }
            // pickups
            if (me.Item != GcPickup.None)
            {
                _itemHeld += dt;
                bool straight = Mathf.Abs(t.Curv(me.S + 30f)) < 0.15f;
                GcRacer ahead = null, behind = null; float da = 999f, db = 999f;
                foreach (var o in all) { if (o == me) continue; float d = o.Distance - me.Distance; if (d > 0f && d < da) { da = d; ahead = o; } if (d < 0f && -d < db) { db = -d; behind = o; } }
                if (me.Item == GcPickup.Boost && (straight || _itemHeld > 4f)) c.Use = true;
                if (me.Item == GcPickup.Push && (da < 35f || _itemHeld > 8f)) c.Use = true;
                bool incoming = g != null && g.Incoming(me);
                if (me.Item == GcPickup.Shield && (db < 12f || incoming || _itemHeld > (GcGame.Old ? 7f : 12f))) c.Use = true;
                // QF53 (3): the Slick on a straight just ahead of a chaser, the Bolt when someone is close in front, the Seeker / Comet at once
                if (me.Item == GcPickup.Slick && ((straight && behind != null && behind.On == me.On && db > 5f && db < 45f) || _itemHeld > 9f)) c.Use = true;
                // QF59 (3): Easy / Normal - no Bolt / Seeker on a player in the last lap's second half (Easy: never the Seeker at a player);
                // held instead (a Bolt with nobody else in reach is never fired at the player)
                bool late = g != null && me.Lap >= g.Laps && me.Progress > me.Main.Length * 0.5f;
                GcRacer lead = null; foreach (var o in all) if (o != me && !o.Finished && (lead == null || o.Distance > lead.Distance)) lead = o;
                bool spareBolt = Tune != null && Tune.GentlePickups && ahead != null && ahead.Human && late;
                bool spareSeek = Tune != null && lead != null && lead.Human && (Tune.NoSeekerOnPlayer || (Tune.GentlePickups && late));
                if (me.Item == GcPickup.Bolt && !spareBolt && ((ahead != null && ahead.On == me.On && da < 60f && !ahead.Untouchable) || (_itemHeld > 9f && !(Tune != null && Tune.GentlePickups && ahead != null && ahead.Human && da < GcGame.BoltRange)))) c.Use = true;
                if (me.Item == GcPickup.Seeker && _itemHeld > 0.6f && !spareSeek) c.Use = true;
                if ((spareBolt || spareSeek) && (me.Item == GcPickup.Bolt || me.Item == GcPickup.Seeker) && !_sparedThis) { _sparedThis = true; Spared++; }
                if (me.Item == GcPickup.Comet && _itemHeld > 0.4f && !me.Air) c.Use = true;
                if (c.Use) { _itemHeld = 0f; _sparedThis = false; }
            }
            return c;
        }
        public int Spared; bool _sparedThis;

        /// <summary>QF59 (3): every MistakeMin..Max seconds (Easy / Normal only, never in the first seconds, in the air, on the shortcut, or
        /// within 70 m of a gap, a loop, a corkscrew, an assisted section, a press or a stretch without walls) one of: a wide line toward the
        /// outside of the bend for ~1.3 s (it can brush the wall), a late lift (~0.7 s off the throttle, on the brake), a slow reaction
        /// (~1.5 s with the steering 0.3 s late).</summary>
        void MistakeTick(GcRacer me, GcTrack t, float dt, float hw)
        {
            if (_mkT > 0f) { _mkT -= dt; return; }
            if (Tune == null || Tune.MistakeMax <= 0f || HumanLike) return;
            var g = GcGame.I; if (g == null || !g.Running) return;
            if (_mkNext < 0f) { _mkNext = Time.time + Mathf.Lerp(Tune.MistakeMin, Tune.MistakeMax, (float)_rnd.NextDouble()); return; }
            if (Time.time < _mkNext || Time.time - g.RaceT0 < 6f || me.Air || me.On != me.Main || me.CometT > 0f || me.Finished) return;
            for (float a = 0f; a <= 70f; a += 3f)
            {
                var f = t.Flags(t.Closed ? t.Wrap(me.S + a) : Mathf.Min(me.S + a, t.Length - 1f));
                if ((f & (GcTrack.F.Gap | GcTrack.F.Loop | GcTrack.F.Cork | GcTrack.F.Assist | GcTrack.F.Press)) != 0 || (f & GcTrack.F.Walls) == 0) { _mkNext = Time.time + 1.5f; return; }
            }
            double k = _rnd.NextDouble(); _mkKind = k < 0.4 ? 0 : k < 0.75 ? 1 : 2;
            _mkT = _mkKind == 0 ? 1.3f : _mkKind == 1 ? 0.7f : 1.5f; Mistakes++;
            _mkNext = Time.time + _mkT + Mathf.Lerp(Tune.MistakeMin, Tune.MistakeMax, (float)_rnd.NextDouble());
        }
    }
}
