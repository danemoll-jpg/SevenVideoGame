using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF53 (Dan, 2026-12-04; Docs/RACING_MODE.md): the Grand Circuit tuning - pickups weighted by position and gap (the leaders defend,
    /// the back catches up: Comet, Seeker, Slick, Bolt are new; Push stays the short-range side shove), discrete boost pads (3-6 a lap +
    /// two inside each shortcut), shortcuts that are a real choice (signposted, narrow, two posts to weave between, two pads inside), the
    /// foundry's presses rewarding a gutsy pass, and the numbers the proof reports. Everything stays non-lethal: a slide, a wobble, a
    /// short stall - never a crash or a knock-out. Pickups are off in Time Trial. <see cref="Old"/> (-noqf53) = rc13's behaviour, for the
    /// before / after measurements only.
    /// </summary>
    public partial class GcGame
    {
        static int _old = -1;
        /// <summary>-noqf53: the rc13 rules (old pickups, continuous boost strips, no gate boost, old shortcut) - check runs only.</summary>
        public static bool Old { get { if (_old < 0) _old = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noqf53") >= 0 ? 1 : 0; return _old == 1; } }
        public bool Trial => NextMode == Mode.TimeTrial;

        // ------------------------------------------------------------------------------------------ the numbers for the proof
        /// <summary>Pickups handed out by the racer's place at the pad (place 1..7) - kept across the races of a check run.</summary>
        public static readonly Dictionary<int, Dictionary<GcPickup, int>> PickStats = new Dictionary<int, Dictionary<GcPickup, int>>();
        public static readonly List<string> RaceSummaries = new List<string>();
        public static int CatchUps, BackStarters, CometPlacesGained, CometsUsed;
        readonly Dictionary<GcRacer, int> _lap1Place = new Dictionary<GcRacer, int>(), _cometFrom = new Dictionary<GcRacer, int>();

        // ------------------------------------------------------------------------------------------ pickups
        /// <summary>QF53 (2): by place and by the gap to the leader. The leader: Shield / Slick / Boost; 2nd-3rd: mostly defence; the
        /// middle: Boost / Bolt / Push; the back (5th-7th of 7): Comet, Boost, Bolt, the rare Seeker. The further behind the leader, the more
        /// Comets. The Seeker only in the back half (one on the track at a time); the Comet only from 5th back, never in the last 15 % of the
        /// last lap.</summary>
        GcPickup RollQF53(GcRacer r)
        {
            int n = Racers.Count; float back = n > 1 ? (r.Place - 1f) / (n - 1f) : 0.5f;
            float lead = Racers.Max(o => o.Distance), gap = Mathf.Max(0f, lead - r.Distance);
            bool lateLast = r.Lap >= Laps && r.Progress > Track.Length * 0.85f;
            var w = new Dictionary<GcPickup, float>();
            void W(GcPickup p, float v) { w.TryGetValue(p, out var o); w[p] = o + v; }
            if (r.Place == 1) { W(GcPickup.Shield, 0.45f); W(GcPickup.Slick, 0.40f); W(GcPickup.Boost, 0.15f); }
            else if (back <= 0.34f) { W(GcPickup.Shield, 0.25f); W(GcPickup.Slick, 0.25f); W(GcPickup.Boost, 0.25f); W(GcPickup.Push, 0.15f); W(GcPickup.Bolt, 0.10f); }
            else if (back < 0.6f) { W(GcPickup.Boost, 0.30f); W(GcPickup.Bolt, 0.30f); W(GcPickup.Push, 0.20f); W(GcPickup.Slick, 0.10f); W(GcPickup.Shield, 0.10f); }
            else { W(GcPickup.Comet, 0.26f); W(GcPickup.Boost, 0.27f); W(GcPickup.Bolt, 0.22f); W(GcPickup.Seeker, 0.10f); W(GcPickup.Push, 0.10f); W(GcPickup.Shield, 0.05f); }
            if (back >= 0.6f && gap > 150f) { float k = Mathf.Clamp01((gap - 150f) / 300f); W(GcPickup.Comet, 0.15f * k); W(GcPickup.Seeker, 0.05f * k); }
            // the rules
            bool seekerOk = r.Place > n / 2f && !_shots.Any(s => s.Seeker) && !Racers.Any(o => o.Item == GcPickup.Seeker);
            bool cometOk = r.Place >= Mathf.Max(2, n - 2) && !lateLast && !Racers.Any(o => o.CometT > 0f || o.Item == GcPickup.Comet);   // one Comet on the track at a time
            if (!seekerOk && w.TryGetValue(GcPickup.Seeker, out var sw)) { w.Remove(GcPickup.Seeker); W(GcPickup.Boost, sw); }
            if (!cometOk && w.TryGetValue(GcPickup.Comet, out var cw)) { w.Remove(GcPickup.Comet); W(GcPickup.Boost, cw); }
            float u = Random.value * w.Values.Sum(), acc = 0f; var pick = GcPickup.Boost;
            foreach (var kv in w) { acc += kv.Value; if (u <= acc) { pick = kv.Key; break; } }
            if (!PickStats.TryGetValue(r.Place, out var d)) PickStats[r.Place] = d = new Dictionary<GcPickup, int>();
            d.TryGetValue(pick, out var c); d[pick] = c + 1;
            return pick;
        }

        // ------------------------------------------------------------------------------------------ Seeker / Bolt / Slick
        class Shot { public bool Seeker; public GcRacer From, Target; public float D, X, Life, Warn; public Vector3 Pos; public Transform T; }
        readonly List<Shot> _shots = new List<Shot>();
        class Slick { public GcTrack On; public float S, X, Life, Safe; public GcRacer Owner; public Transform T; }
        readonly List<Slick> _slicks = new List<Slick>();
        public const float SeekerSpeed = 105f, BoltSpeed = 130f, BoltRange = 90f, SlickLife = 20f;

        GcRacer Leader(GcRacer not) => Racers.Where(o => o != not && !o.Finished).OrderBy(o => o.Place).FirstOrDefault();
        Transform Orb(string name, float size, float light)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>()); go.name = name; go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * size; var mr = go.GetComponent<Renderer>(); mr.sharedMaterial = Glow; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(halo.GetComponent<Collider>()); halo.name = "Halo"; halo.transform.SetParent(go.transform, false); halo.transform.localScale = Vector3.one * 2.4f;
            halo.GetComponent<Renderer>().sharedMaterial = Shield; halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tr = go.AddComponent<TrailRenderer>(); tr.time = 0.45f; tr.startWidth = size * 0.8f; tr.endWidth = 0f; tr.sharedMaterial = Trail; tr.minVertexDistance = 0.4f; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (light > 0f) { var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Color.white; l.range = 14f; l.intensity = light; l.shadows = LightShadows.None; }
            return go.transform;
        }
        /// <summary>QF53 (3): a bright telekinesis orb races ahead along the track to whoever leads and stalls them ~1.5 s (a Shield takes it).</summary>
        public void FireSeeker(GcRacer from)
        {
            var target = Leader(from);
            var s = new Shot { Seeker = true, From = from, Target = target, D = from.Distance + 3f, X = from.X, Life = 30f, T = Orb("Seeker", 1.1f, 3f) };
            s.Pos = from.transform.position; s.T.position = s.Pos; _shots.Add(s);
            Log($"GC SEEKER (QF53 3): {from.Label} (place {from.Place}) fires the Seeker at the leader {(target != null ? target.Label : "-")} ({(target != null ? target.Distance - from.Distance : 0f):0} m ahead)");
        }
        /// <summary>QF53 (3): fired forward, homes onto the racer directly ahead (within 90 m on the same stretch) and staggers them ~1 s.</summary>
        public GcRacer FireBolt(GcRacer from)
        {
            GcRacer best = null; float bd = BoltRange;
            foreach (var o in Racers) { if (o == from || o.Untouchable) continue; if (o.On != from.On) continue; float d = o.Distance - from.Distance; if (d > 0f && d < bd) { bd = d; best = o; } }
            var s = new Shot { Seeker = false, From = from, Target = best, Life = best != null ? 2f : 0.8f, T = Orb("Bolt", 0.5f, 1.5f) };
            s.Pos = from.transform.position + from.transform.up * 1.2f + from.transform.forward * 2.5f; s.T.position = s.Pos; _shots.Add(s);
            return best;
        }
        /// <summary>QF53 (3): dropped behind - a racer over it loses grip and slides ~1 s; it lasts 20 s or until it is hit.</summary>
        public void DropSlick(GcRacer from)
        {
            var on = from.On; float s = on.Closed ? on.Wrap(from.S - 6f) : Mathf.Max(1f, from.S - 6f);
            var go = new GameObject("Slick"); go.transform.SetParent(transform, false);
            on.Frame(s, out var p, out var r, out _); go.transform.SetPositionAndRotation(p + r * new Vector3(from.X, 0.04f, 0f), r);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(disc.GetComponent<Collider>()); disc.name = "Puddle"; disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(3.6f, 0.01f, 4.6f); var mr = disc.GetComponent<Renderer>(); mr.sharedMaterial = Frame; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the sheen: a thin white ring on it (it reads as wet black on the road)
            var lr = go.AddComponent<LineRenderer>(); lr.loop = true; lr.positionCount = 28; lr.useWorldSpace = false; lr.sharedMaterial = Wave; lr.widthMultiplier = 0.12f; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2f; lr.SetPosition(i, new Vector3(Mathf.Cos(a) * 1.75f, 0.03f, Mathf.Sin(a) * 2.25f)); }
            _slicks.Add(new Slick { On = on, S = s, X = from.X, Life = SlickLife, Safe = 1.5f, Owner = from, T = go.transform });
        }
        /// <summary>For a HUD: the Seeker coming for this racer (m behind it), or -1.</summary>
        public float SeekerFor(GcRacer r) { foreach (var s in _shots) if (s.Seeker && s.Target == r) return Mathf.Max(0f, r.Distance - s.D); return -1f; }
        /// <summary>For the AI: is something about to hit this racer (a Seeker within 160 m, a Bolt on its way)?</summary>
        public bool Incoming(GcRacer r) => _shots.Any(s => s.Target == r && (!s.Seeker || r.Distance - s.D < 160f));

        void ShotsTick(float dt)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                var s = _shots[i]; s.Life -= dt; bool done = s.Life <= 0f, hit = false;
                if (s.Seeker)
                {
                    var lead = Leader(s.From); if (lead != null) s.Target = lead;   // it goes for whoever leads now
                    s.D += SeekerSpeed * dt;
                    float sMain = Track.Wrap(s.D);
                    if (s.Target != null) { float gapM = s.Target.Distance - s.D; if (gapM < 60f) s.X = Mathf.Lerp(s.X, s.Target.X, 1f - Mathf.Exp(-dt * 6f)); if (gapM <= 1.5f) hit = true; }
                    Track.Frame(sMain, out var p, out var r, out float hw); s.X = Mathf.Clamp(s.X, -(hw - 1f), hw - 1f);
                    s.Pos = p + r * new Vector3(s.X, 1.6f + Mathf.Sin(Time.time * 7f) * 0.15f, 0f);
                    // the warning: a tone for the leader as it closes in (faster the nearer), the HUD shows SEEKER + the distance
                    if (s.Target != null && s.Target.Human) { float gapM = s.Target.Distance - s.D; s.Warn -= dt; if (gapM < 220f && s.Warn <= 0f) { AudioKit.Play("signal_pulse", null, 0.55f); s.Warn = Mathf.Lerp(0.18f, 0.7f, gapM / 220f); } }
                    if (s.Target == null) done = true;
                }
                else
                {
                    if (s.Target != null && s.Target.Untouchable) s.Target = null;
                    var aim = s.Target != null ? s.Target.transform.position + s.Target.transform.up * 1f : s.Pos + (s.From != null ? s.From.transform.forward : Vector3.forward) * 10f;
                    s.Pos = Vector3.MoveTowards(s.Pos, aim, BoltSpeed * dt);
                    if (s.Target != null && (s.Pos - aim).sqrMagnitude < 2.5f * 2.5f) hit = true;
                }
                if (s.T != null) s.T.position = s.Pos;
                if (hit && s.Target != null)
                {
                    bool was = s.Target.ShieldT > 0f; s.Target.HitBy = s.From; s.Target.TakeStrike(s.Seeker);
                    AudioKit.Play(s.Seeker ? "vision_whoosh" : "fight_hit", s.Target.transform.position, Humans.Contains(s.Target) ? 0.8f : 0.45f, 0.05f); PushRing(s.Target, true);
                    Log($"GC {(s.Seeker ? "SEEKER" : "BOLT")} (QF53 3): {s.From?.Label} -> {s.Target.Label} (place {s.Target.Place}) {(was ? "blocked by its Shield" : s.Seeker ? "spun out ~1.5 s" : "staggered ~1 s")}");
                    done = true;
                }
                if (done) { if (s.T != null) Destroy(s.T.gameObject); _shots.RemoveAt(i); }
            }
            for (int i = _slicks.Count - 1; i >= 0; i--)
            {
                var k = _slicks[i]; k.Life -= dt; k.Safe -= dt; bool gone = k.Life <= 0f;
                if (!gone) foreach (var r in Racers)
                {
                    if (r.On != k.On || r.Air || (r == k.Owner && k.Safe > 0f)) continue;
                    float ds = k.On.Closed ? Ahead2(k.On, k.S, r.S) : r.S - k.S;
                    if (Mathf.Abs(ds) > 2.3f || Mathf.Abs(r.X - k.X) > 2.1f) continue;
                    r.HitBy = k.Owner; if (r.TakeSlick()) { gone = true; AudioKit.Play("water_slosh", r.transform.position, Humans.Contains(r) ? 0.7f : 0.35f, 0.05f); break; }
                }
                if (gone) { if (k.T != null) Destroy(k.T.gameObject); _slicks.RemoveAt(i); }
            }
        }
        static float Ahead2(GcTrack t, float a, float b) { float d = t.Ahead(a, b); return d > t.Length * 0.5f ? d - t.Length : d; }

        // ------------------------------------------------------------------------------------------ boost pads + the shortcut's signs / posts
        public class BoostPad { public GcTrack On; public float S, X, Len = 7f; public bool Shortcut; public int Taken; }
        public readonly List<BoostPad> BoostPads = new List<BoostPad>();
        readonly Dictionary<(GcRacer, BoostPad), float> _padUsed = new Dictionary<(GcRacer, BoostPad), float>();
        public class Post { public float S, X; }
        public readonly List<Post> Posts = new List<Post>();
        public static float PadBoostTime = 1.0f, PadKick = 7f, CutPadBoostTime = 1.6f, CutPadKick = 10f; public const float PostR = 1.6f;
        /// <summary>Check runs: tuning without a build (-gcpad t,kick -gccutpad t,kick).</summary>
        public static void ReadTuning()
        {
            var a = System.Environment.GetCommandLineArgs(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i + 1 < a.Length; i++)
            {
                var v = a[i + 1].Split(','); if (v.Length != 2) continue;
                if (a[i] == "-gcpad" && float.TryParse(v[0], System.Globalization.NumberStyles.Float, ci, out var t1) && float.TryParse(v[1], System.Globalization.NumberStyles.Float, ci, out var k1)) { PadBoostTime = t1; PadKick = k1; }
                if (a[i] == "-gccutpad" && float.TryParse(v[0], System.Globalization.NumberStyles.Float, ci, out var t2) && float.TryParse(v[1], System.Globalization.NumberStyles.Float, ci, out var k2)) { CutPadBoostTime = t2; CutPadKick = k2; }
            }
        }
        /// <summary>Check runs (the shortcut timing): the track's pads / posts / presses / shots for a racer stepped outside a race.</summary>
        public void TestTick(float dt) { BoostPadsTick(dt); ShotsTick(dt); }

        /// <summary>QF53 (6): chevron pads, 3-6 a lap on the main line (at the start of each boost stretch - straights, corner exits, the
        /// kickers - a second on a long straight), across the road in turn (centre / left / right: some off the ideal line), and two inside
        /// each shortcut. A short, strong burst.</summary>
        void BuildBoostPads()
        {
            BoostPads.Clear(); Posts.Clear(); if (Old || Track == null) return;
            var t = Track; int n = t.Count; int start = 0; while (start < n && (t.Flag[start] & GcTrack.F.Boost) != 0) start++;
            var runs = new List<(int a, int len)>();
            for (int k = 0; k < n; k++)
            {
                int i = (start + k) % n; if ((t.Flag[i] & GcTrack.F.Boost) == 0) continue;
                int prev = (i - 1 + n) % n; if ((t.Flag[prev] & GcTrack.F.Boost) != 0) continue;
                int len = 0; while (len < n && (t.Flag[(i + len) % n] & GcTrack.F.Boost) != 0) len++;
                runs.Add((i, len));
            }
            float[] xs = { 0f, -3.6f, 3.6f, 0f, 3.6f, -3.6f };
            var main = new List<BoostPad>(); var extra = new List<BoostPad>();
            foreach (var (a, len) in runs) { if (len < 12) continue; main.Add(new BoostPad { On = t, S = t.Wrap(a + Mathf.Min(10f, len * 0.3f)) }); if (len > 200) extra.Add(new BoostPad { On = t, S = t.Wrap(a + len * 0.55f) }); }
            foreach (var e in extra) if (main.Count < 6) main.Add(e);
            while (main.Count > 6) main.RemoveAt(main.Count - 1);
            main = main.OrderBy(p => p.S).ToList();
            for (int i = 0; i < main.Count; i++) main[i].X = xs[i % xs.Length];
            BoostPads.AddRange(main);
            if (t.Branch != null)
            {
                var b = t.Branch;
                BoostPads.Add(new BoostPad { On = b, S = b.Length * 0.33f, X = 0f, Shortcut = true });
                BoostPads.Add(new BoostPad { On = b, S = b.Length * 0.66f, X = 0f, Shortcut = true });
                // the risk: two posts to weave between (left, then right) - a post hit is a hard scrape, never a crash
                Posts.Add(new Post { S = b.Length * 0.45f, X = -2.4f }); Posts.Add(new Post { S = b.Length * 0.55f, X = 2.4f });
            }
            var root = new GameObject("BoostPads").transform; root.SetParent(_trackRoot, false);
            foreach (var p in BoostPads)
            {
                p.On.Frame(p.S, out var pos, out var rot, out _);
                var v = new List<Vector3>(); var tr = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
                GcMesh.Box(v, tr, new Vector3(p.X, 0.035f, 0f), new Vector3(3.4f, 0.05f, p.Len));
                for (int c = 0; c < 3; c++)
                {
                    float z = -p.Len * 0.3f + c * p.Len * 0.3f;
                    GcMesh.Box(gv, gt, new Vector3(p.X - 0.62f, 0.07f, z), new Vector3(0.32f, 0.04f, 1.7f), Quaternion.Euler(0f, 38f, 0f));
                    GcMesh.Box(gv, gt, new Vector3(p.X + 0.62f, 0.07f, z), new Vector3(0.32f, 0.04f, 1.7f), Quaternion.Euler(0f, -38f, 0f));
                }
                GcMesh.Box(gv, gt, new Vector3(p.X - 1.72f, 0.06f, 0f), new Vector3(0.1f, 0.05f, p.Len)); GcMesh.Box(gv, gt, new Vector3(p.X + 1.72f, 0.06f, 0f), new Vector3(0.1f, 0.05f, p.Len));
                var holder = new GameObject(p.Shortcut ? "ShortcutBoostPad" : "BoostPad").transform; holder.SetParent(root, false); holder.SetPositionAndRotation(pos, rot);
                GcMesh.Save("Base", v, tr, Frame, holder, false); GcMesh.Save("Chevrons", gv, gt, Pad, holder, false);
            }
            if (t.Branch != null)
            {
                var b = t.Branch;
                foreach (var post in Posts)
                {
                    b.Frame(post.S, out var pos, out var rot, out _);
                    var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(col.GetComponent<Collider>()); col.name = "ShortcutPost"; col.transform.SetParent(root, false);
                    col.transform.SetPositionAndRotation(pos + rot * new Vector3(post.X, 2f, 0f), rot); col.transform.localScale = new Vector3(0.9f, 2f, 0.9f); col.GetComponent<Renderer>().sharedMaterial = Frame;
                    for (int band = 0; band < 3; band++) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "Band"; g.transform.SetParent(col.transform, false); g.transform.localPosition = new Vector3(0f, -0.6f + band * 0.6f, 0f); g.transform.localScale = new Vector3(1.04f, 0.06f, 1.04f); g.GetComponent<Renderer>().sharedMaterial = Glow; }
                }
                // the signs: lit arrows on posts outside the wall 70 m and 35 m before the fork, pointing to the fork side, + an arch of
                // chevrons over the shortcut's mouth
                foreach (var before in new[] { 70f, 35f })
                {
                    float s0 = t.Wrap(b.JoinFrom - before); t.Frame(s0, out var pos, out var rot, out float hw);
                    var at = pos + rot * new Vector3(b.ForkSide * (hw + 1.4f), 0f, 0f);
                    var v = new List<Vector3>(); var tr = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
                    GcMesh.Box(v, tr, new Vector3(0f, 2.2f, 0f), new Vector3(0.3f, 4.4f, 0.3f)); GcMesh.Box(v, tr, new Vector3(-b.ForkSide * 1.2f, 4.6f, 0f), new Vector3(3.6f, 1.6f, 0.2f));
                    for (int c = 0; c < 3; c++)
                    {
                        float x = -b.ForkSide * (2.3f - c * 0.85f);
                        GcMesh.Box(gv, gt, new Vector3(x, 4.85f, -0.14f), new Vector3(0.18f, 0.75f, 0.04f), Quaternion.Euler(0f, 0f, b.ForkSide * 38f));
                        GcMesh.Box(gv, gt, new Vector3(x, 4.35f, -0.14f), new Vector3(0.18f, 0.75f, 0.04f), Quaternion.Euler(0f, 0f, -b.ForkSide * 38f));
                    }
                    var sign = new GameObject("ShortcutSign").transform; sign.SetParent(root, false); sign.SetPositionAndRotation(at, rot);
                    GcMesh.Save("Post", v, tr, Frame, sign); GcMesh.Save("Arrows", gv, gt, Glow, sign, false);
                }
                {
                    b.Frame(8f, out var pos, out var rot, out float hw);
                    var v = new List<Vector3>(); var tr = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>();
                    GcMesh.Box(v, tr, new Vector3(-hw - 0.4f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f)); GcMesh.Box(v, tr, new Vector3(hw + 0.4f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f)); GcMesh.Box(v, tr, new Vector3(0f, 6f, 0f), new Vector3(2f * hw + 1.3f, 0.6f, 0.5f));
                    for (int c = -2; c <= 2; c++) { GcMesh.Box(gv, gt, new Vector3(c * 1.6f - 0.3f, 5.3f, -0.28f), new Vector3(0.14f, 0.7f, 0.04f), Quaternion.Euler(0f, 0f, 40f)); GcMesh.Box(gv, gt, new Vector3(c * 1.6f + 0.3f, 5.3f, -0.28f), new Vector3(0.14f, 0.7f, 0.04f), Quaternion.Euler(0f, 0f, -40f)); }
                    var arch = new GameObject("ShortcutArch").transform; arch.SetParent(root, false); arch.SetPositionAndRotation(pos, rot);
                    GcMesh.Save("Frame", v, tr, Frame, arch); GcMesh.Save("Chevrons", gv, gt, Glow, arch, false);
                }
            }
            Log($"GC BOOST PADS (QF53 6): {Track.Name} - {BoostPads.Count(p => !p.Shortcut)} pads a lap on the main line (at s {string.Join(", ", BoostPads.Where(p => !p.Shortcut).Select(p => $"{p.S:0} x {p.X:+0.0;-0.0;0}"))}){(Track.Branch != null ? $", 2 inside the shortcut + 2 posts to weave between, signs 70 / 35 m before the fork" : "")}");
        }
        void BoostPadsTick(float dt)
        {
            if (BoostPads.Count == 0) return;
            foreach (var r in Racers)
            {
                if (r.Air || r.RespawnT > 0f) continue;
                foreach (var p in BoostPads)
                {
                    if (r.On != p.On) continue;
                    float ds = p.On.Closed ? Ahead2(p.On, p.S, r.S) : r.S - p.S;
                    if (Mathf.Abs(ds) > p.Len * 0.5f || Mathf.Abs(r.X - p.X) > 1.9f) continue;
                    if (_padUsed.TryGetValue((r, p), out var t) && Time.time - t < 1.5f) continue;
                    _padUsed[(r, p)] = Time.time; p.Taken++; r.PadBoosts++;
                    r.BoostT = Mathf.Max(r.BoostT, p.Shortcut ? CutPadBoostTime : PadBoostTime); r.V += p.Shortcut ? CutPadKick : PadKick;
                    OnEvent(r, "boostpad");
                }
                // the shortcut's posts: a hard scrape (speed lost, pushed off it) - never a crash
                if (r.OnShortcut) foreach (var post in Posts)
                {
                    if (Mathf.Abs(r.S - post.S) > 1.4f || Mathf.Abs(r.X - post.X) > PostR || r.Untouchable) continue;
                    if (_padUsed.TryGetValue((r, null), out var pt) && Time.time - pt < 0.8f) continue; _padUsed[(r, null)] = Time.time;
                    r.V *= 0.62f; r.X = post.X + (r.X >= post.X ? PostR : -PostR); r.StunLat += (r.X >= post.X ? 4f : -4f); r.WallHits++; r.WallKeptSum += 0.62f; r.PostHits++;
                    OnEvent(r, "wall");
                }
            }
        }
        /// <summary>For the AI: the next boost pad on its line within reach (its x), else NaN.</summary>
        public float PadAhead(GcRacer me, float within)
        {
            float best = float.NaN, bd = within;
            foreach (var p in BoostPads) { if (p.On != me.On) continue; float d = p.On.Closed ? p.On.Ahead(me.S, p.S) : p.S - me.S; if (d > 2f && d < bd) { bd = d; best = p.X; } }
            return best;
        }
        /// <summary>For the AI: a shortcut post ahead within reach (its x), else NaN.</summary>
        public float PostAhead(GcRacer me, float within)
        {
            if (!me.OnShortcut) return float.NaN;
            foreach (var p in Posts) { float d = p.S - me.S; if (d > -1f && d < within) return p.X; }
            return float.NaN;
        }

        // ------------------------------------------------------------------------------------------ the presses' gutsy pass (QF53 5)
        readonly Dictionary<GcRacer, float> _pressPrevS = new Dictionary<GcRacer, float>();
        public int GateBoostsThisRace, PressCaughtThisRace;
        /// <summary>Through a press in the last part of its closing (state 0.45 .. 0.95: the block more than half-way down) on its half of
        /// the road = an automatic boost (a flash, a whoosh, ~1.5 s of speed); open = nothing; caught as it shuts = a gentle bump back.</summary>
        void PressGateBoost(Press p, float st)
        {
            if (Old) return;
            foreach (var r in Racers)
            {
                if (r.Air || r.RespawnT > 0f || r.On != Track) continue;
                _pressPrevS.TryGetValue(r, out var prev);
                float moved = Track.Ahead(prev, r.S), to = Track.Ahead(prev, p.S);
                if (moved > 40f || to > moved || r.X * p.Side < 0.6f) continue;
                if (st >= 0.45f && st < 0.95f)
                {
                    r.BoostT = Mathf.Max(r.BoostT, 1.5f); r.V += 6f; r.GateBoosts++; p.Threads++; GateBoostsThisRace++;
                    OnEvent(r, "gateboost"); StartCoroutine(PressFlash(p));
                }
            }
        }
        /// <summary>For the AI: a press ahead it can thread as it closes (arrives in the gate window, leaves before it shuts) - taken by a
        /// share of the passes (its guts), the rest it rides the open half.</summary>
        public bool PressThread(GcRacer me, float lookAhead, int seed, float guts, out float pressS, out float side)
        {
            pressS = 0f; side = 0f; if (me.On != Track) return false;
            for (int i = 0; i < PressList.Count; i++)
            {
                var p = PressList[i]; float d = Track.Ahead(me.S, p.S); if (d > lookAhead) continue;
                float v = Mathf.Max(20f, me.V), arrive = PressClock + d / v, leave = PressClock + (d + 2.5f) / v;
                float sa = PressState(p, arrive), sl = PressState(p, leave);
                if (sa < 0.5f || sa > 0.74f || sl >= 0.84f || sl < sa) return false;
                if (((seed * 31 + i * 17) & 1023) / 1023f > guts) return false;
                pressS = p.S; side = p.Side; return true;
            }
            return false;
        }
        /// <summary>For the AI: is a press it committed to threading still going to let it through (else it drops the pass)?</summary>
        public bool ThreadStillOk(GcRacer me, float pressS)
        {
            foreach (var p in PressList)
            {
                if (Mathf.Abs(p.S - pressS) > 0.5f) continue;
                float d = Track.Ahead(me.S, p.S); if (d > 200f) return false;
                float v = Mathf.Max(20f, me.V); return PressState(p, PressClock + (d + 3f) / v) < 0.9f;
            }
            return false;
        }
        void PressesAfter() { foreach (var r in Racers) _pressPrevS[r] = r.S; }
        IEnumerator PressFlash(Press p)
        {
            var e = p.Block != null ? p.Block.Find("Edge") : null; if (e == null) yield break;
            var s0 = e.localScale; e.localScale = new Vector3(s0.x, s0.y * 6f, s0.z * 4f); yield return new WaitForSeconds(0.25f); if (e != null) e.localScale = s0;
        }

        // ------------------------------------------------------------------------------------------ the race's bookkeeping
        void QF53RaceStart()
        {
            foreach (var s in _shots) if (s.T != null) Destroy(s.T.gameObject); _shots.Clear();
            foreach (var k in _slicks) if (k.T != null) Destroy(k.T.gameObject); _slicks.Clear();
            _padUsed.Clear(); _pressPrevS.Clear(); _lap1Place.Clear(); _cometFrom.Clear(); GateBoostsThisRace = 0; PressCaughtThisRace = 0;
            foreach (var p in BoostPads) p.Taken = 0;
            foreach (var p in PressList) p.Threads = 0;
        }
        void QF53Event(GcRacer r, string e)
        {
            if (e == "lap" && r.Lap == 2) _lap1Place[r] = r.Place;
            if (e == "use:comet") _cometFrom[r] = r.Place;
            if (e == "comet_end" && _cometFrom.TryGetValue(r, out var from)) { CometPlacesGained += from - r.Place; CometsUsed++; Log($"GC COMET (QF53 2): {r.Label} {from}. -> {r.Place}. over the comet ({from - r.Place:+0;-0;0} places)"); _cometFrom.Remove(r); }
        }
        /// <summary>The proof's numbers for this race (the capture run adds them up): pickups by place, catch-ups from the back, gate
        /// boosts, pads, resets, lap times.</summary>
        void QF53RaceEnd(List<GcRacer> standing)
        {
            if (Trial) return;
            int n = Racers.Count, catches = 0, backs = 0;
            foreach (var r in Racers)
            {
                if (!_lap1Place.TryGetValue(r, out var p1)) continue;
                if (p1 >= n - 1) { backs++; if (r.Place <= p1 - 2) catches++; }
            }
            CatchUps += catches; BackStarters += backs;
            var laps = Racers.SelectMany(r => r.LapTimes).ToList();
            string s = $"GC RACE NUMBERS (QF53{(Old ? ", -noqf53 = rc13 rules" : "")}) {Track.Name}: from the back two after lap 1, {catches} of {backs} finished 2+ places higher; " +
                       $"comets {Racers.Sum(r => r.Comets)}, seekers {Racers.Sum(r => r.SeekersFired)} (hit {Racers.Sum(r => r.SeekersHit)}), slicks {Racers.Sum(r => r.SlicksDropped)} (slid on {Racers.Sum(r => r.SlicksHit)}), bolts {Racers.Sum(r => r.BoltsFired)} (hit {Racers.Sum(r => r.BoltsHit)}), pushes hit {Racers.Sum(r => r.PushesHit)}, shields held {Racers.Sum(r => r.Shielded)}; " +
                       $"boost pads taken {Racers.Sum(r => r.PadBoosts)}; gate boosts {Racers.Sum(r => r.GateBoosts)} (caught by a press {Racers.Sum(r => r.PressHits)}); shortcuts {Racers.Sum(r => r.Shortcuts)}; resets {Racers.Sum(r => r.Resets)} (automatic {Racers.Sum(r => r.AutoResets)}), falls {Racers.Sum(r => r.Falls)}; " +
                       $"lap times best {Fmt(laps.Count > 0 ? laps.Min() : -1f)}, mean {Fmt(laps.Count > 0 ? laps.Average() : -1f)}; winner {standing[0].Label} {Fmt(standing[0].FinishTime)}, spread {standing[standing.Count - 1].FinishTime - standing[0].FinishTime:0.0} s";
            Log(s); RaceSummaries.Add(s);
            { var gl = GcVoice.Summary(this); Log(gl); RaceSummaries.Add(gl); StartCoroutine(GcVoice.Drain(this)); }   // QF60 (2): his finish / winner calls play out over the results, then GC ANNOUNCER is logged
            { int wh = Racers.Sum(r => r.WallHits); float kept = wh > 0 ? Racers.Sum(r => r.WallKeptSum) / wh : 1f; var hum = Humans.Count > 0 ? Humans[0] : null;
              var wl = $"GC WALLS (QF55 34) {Track.Name}: {wh} wall / post hits in the race ({(hum != null ? $"{hum.Label} {hum.WallHits}" : "no player")}), average speed kept {kept * 100f:0} %{(Old ? " (-noqf53 = the rc13 / rc14 scrape)" : "")}";
              Log(wl); RaceSummaries.Add(wl); }
        }
        public static string PickStatsLine()
        {
            var sb = new System.Text.StringBuilder("GC PICKUPS BY PLACE (QF53 2/3): ");
            foreach (var kv in PickStats.OrderBy(k => k.Key))
            {
                int tot = kv.Value.Values.Sum();
                sb.Append($"{kv.Key}. ({tot}) {string.Join(" ", kv.Value.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value * 100f / Mathf.Max(1, tot):0}%"))}  |  ");
            }
            return sb.ToString();
        }
        public static void ResetProofStats() { PickStats.Clear(); RaceSummaries.Clear(); CatchUps = BackStarters = CometPlacesGained = CometsUsed = 0; }

        IEnumerator CometFx(GcRacer r)
        {
            var tr = r.GetComponent<TrailRenderer>(); float w = tr != null ? tr.startWidth : 0f, tt = tr != null ? tr.time : 0f;
            var aura = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(aura.GetComponent<Collider>()); aura.name = "CometAura"; aura.transform.SetParent(r.transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.9f, -0.6f); aura.transform.localScale = new Vector3(3.4f, 2.6f, 7.5f); aura.GetComponent<Renderer>().sharedMaterial = Shield; aura.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tr != null) { tr.startWidth = 1.5f; tr.time = 0.9f; tr.startColor = new Color(1f, 1f, 1f, 0.8f); }
            while (r != null && r.CometT > 0f) { aura.transform.localScale = new Vector3(3.4f, 2.6f, 7.5f) * (1f + Mathf.Sin(Time.time * 18f) * 0.05f); yield return null; }
            if (aura != null) Destroy(aura);
            if (tr != null) { tr.startWidth = w; tr.time = tt; tr.startColor = new Color(1f, 1f, 1f, 0.35f); }
        }
    }
}
