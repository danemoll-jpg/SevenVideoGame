using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven
{
    // QF46: the new standing checks. Every chapter calls this shared API; QF46Probe (check runs only) does the per-frame work and
    // QF45Watch.Report prints the summaries (chapter check runs and whole-game runs). All of it measures what is DRAWN
    // (QF46Geometry: the level's triangles, the characters' baked bodies), never a flag or the ground-height function.
    // VideoHandoff is in QF46VideoHandoff.cs (the game itself uses its hand-off), SeatContact in QF46SeatContact.cs,
    // the screens in ScreenMountCheck.cs, OrbitClean in QF46OrbitClean.cs.

    /// <summary>DOOR SWEEP (QF46 8): call when a door / gate / shutter starts to move; no character's body may be in its path.</summary>
    public static class DoorSweep
    {
        class Part { public MeshFilter F; public Renderer R; public DrawnMesh.Tris D; public Vector3 P, S; public Quaternion Q; }
        class Run
        {
            public string Id, Where; public Transform Leaf; public bool Auto, Moved; public float T0, Until, Still; public int Frames, HitFrames;
            public readonly List<Part> Parts = new List<Part>(); public readonly Dictionary<string, float> Who = new Dictionary<string, float>();
        }
        static readonly List<Run> _runs = new List<Run>(); static readonly List<Vector3> _pts = new List<Vector3>();
        public static int Declared, Undeclared, Checked, Hit; static readonly List<string> _bad = new List<string>(); static readonly SortedSet<string> _auto = new SortedSet<string>();
        /// <summary>Deeper than this (m) is a hit: a hand resting on a leaf is not.</summary>
        public const float Touch = 0.01f;

        public static void Begin(string id, Transform leaf, float seconds) => Start(id, leaf, seconds, false);
        /// <summary>Is this door (or what it is part of) being watched now?</summary>
        public static bool Watching(Transform t) { foreach (var r in _runs) if (r.Leaf != null && (t.IsChildOf(r.Leaf) || r.Leaf.IsChildOf(t))) return true; return false; }
        internal static void Start(string id, Transform leaf, float seconds, bool auto)
        {
            if (DemoBoot.CaptureDir == null || leaf == null) return;
            foreach (var x in _runs) if (x.Leaf == leaf)
            {
                if (!auto) { x.Id = id; if (x.Auto) { x.Auto = false; Undeclared--; Declared++; } }
                x.Until = Mathf.Max(x.Until, Time.time + seconds + 0.5f); return;
            }
            var run = new Run { Id = id, Leaf = leaf, Auto = auto, T0 = Time.time, Until = Time.time + seconds + 0.5f, Where = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name };
            foreach (var f in leaf.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || f.sharedMesh == null || !DrawnMesh.Surface(r)) continue;
                run.Parts.Add(new Part { F = f, R = r, D = DrawnMesh.Of(f.sharedMesh), P = f.transform.position, Q = f.transform.rotation, S = f.transform.lossyScale });
            }
            _runs.Add(run); if (auto) { Undeclared++; _auto.Add(run.Where + ": " + leaf.name); } else Declared++;
        }

        internal static void Tick(List<(Transform root, Animator anim)> people)
        {
            for (int i = _runs.Count - 1; i >= 0; i--)
            {
                var r = _runs[i];
                bool over = Time.time > r.Until && r.Still > 0.3f || r.Moved && r.Still > 1.2f && Time.time > r.T0 + 2f || Time.time - r.T0 > 40f;
                if (r.Leaf == null || !r.Leaf.gameObject.activeInHierarchy && Time.time > r.T0 + 0.5f || over) { End(r); _runs.RemoveAt(i); continue; }
                Frame(r, people);
            }
        }
        static void Frame(Run r, List<(Transform root, Animator anim)> people)
        {
            bool moving = false, any = false; Bounds b = default;
            foreach (var p in r.Parts)
            {
                if (p.F == null) continue;
                var t = p.F.transform;
                if ((t.position - p.P).sqrMagnitude > 1e-8f || Quaternion.Angle(t.rotation, p.Q) > 0.02f) moving = true;
                if (!DrawnMesh.Drawn(p.R)) continue;
                if (!any) { b = p.R.bounds; any = true; } else b.Encapsulate(p.R.bounds);
            }
            r.Still = moving ? 0f : r.Still + Time.deltaTime;
            if (moving) { r.Moved = true; r.Frames++; }
            if (moving && any)
            {
                b.Expand(0.5f); bool hit = false;
                foreach (var (root, anim) in people)
                {
                    if (root == null || !root.gameObject.activeInHierarchy || root.IsChildOf(r.Leaf) || r.Leaf.IsChildOf(root)) continue;
                    if (b.SqrDistance(root.position) > 100f || !Body(root, out var bb) || !b.Intersects(bb)) continue;
                    DrawnBody.Sample(root, _pts, 900);
                    float deep = Deepest(r);
                    if (deep > Touch) { hit = true; r.Who.TryGetValue(root.name, out float w); if (deep > w) r.Who[root.name] = deep; }
                }
                if (hit) r.HitFrames++;
            }
            foreach (var p in r.Parts) if (p.F != null) { var t = p.F.transform; p.P = t.position; p.Q = t.rotation; p.S = t.lossyScale; }
        }
        static bool Body(Transform root, out Bounds b)
        {
            b = default; bool any = false;
            foreach (var s in root.GetComponentsInChildren<Renderer>())
            {
                if (!DrawnMesh.Drawn(s) || s is ParticleSystemRenderer) continue;
                if (!any) { b = s.bounds; any = true; } else b.Encapsulate(s.bounds);
            }
            return any;
        }
        static float Deepest(Run r)
        {
            float deep = 0f;
            foreach (var p in r.Parts)
            {
                if (p.F == null || p.D == null || !DrawnMesh.Drawn(p.R)) continue;
                var t = p.F.transform;
                float step = (t.position - p.P).magnitude + Quaternion.Angle(t.rotation, p.Q) * Mathf.Deg2Rad * p.R.bounds.size.magnitude;
                bool placed = (t.position - p.P).sqrMagnitude > 1f;                          // put there (a closing door set to its open place first): no sweep
                int sub = placed ? 1 : Mathf.Clamp(Mathf.CeilToInt(step / 0.04f), 1, 6);     // the swept volume: the leaf between the last frame and this one, every 4 cm
                for (int k = 1; k <= sub; k++)
                {
                    float u = k / (float)sub;
                    var inv = Matrix4x4.TRS(Vector3.Lerp(p.P, t.position, u), Quaternion.Slerp(p.Q, t.rotation, u), Vector3.Lerp(p.S, t.lossyScale, u)).inverse;
                    foreach (var q in _pts) { var l = inv.MultiplyPoint3x4(q); if (p.D.B.Contains(l)) deep = Mathf.Max(deep, Depth(p.D, l, t.lossyScale)); }
                }
            }
            return deep;
        }
        /// <summary>How deep a point (in the mesh's space) is inside the solid: along its thinnest axis, both ways, more faces are left
        /// than entered (so overlapping boxes count, an open sheet does not).</summary>
        static float Depth(DrawnMesh.Tris d, Vector3 l, Vector3 scale)
        {
            var abs = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)); var sz = Vector3.Scale(d.B.size, abs);
            int ax = sz.x <= sz.y && sz.x <= sz.z ? 0 : sz.y <= sz.z ? 1 : 2;
            var dir = (ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward) + new Vector3(1.3e-4f, 2.1e-4f, 1.7e-4f);
            float near = float.MaxValue;
            for (int s = 0; s < 2; s++)
            {
                var dd = s == 0 ? dir : -dir; int net = 0;
                for (int i = 0; i + 2 < d.T.Length; i += 3)
                {
                    var a = d.V[d.T[i]]; var b = d.V[d.T[i + 1]]; var c = d.V[d.T[i + 2]];
                    if (!DrawnMesh.RayTri(l, dd, a, b, c, out float t)) continue;
                    if (!d.Exact) net = 1; else net += Vector3.Dot(Vector3.Cross(b - a, c - a), dd) > 0f ? 1 : -1;
                    near = Mathf.Min(near, t);
                }
                if (net <= 0) return 0f;
            }
            return near * abs[ax];
        }
        static void End(Run r)
        {
            if (!r.Moved) return;                                        // asked to move but did not (already open)
            Checked++; bool ok = r.HitFrames == 0; if (!ok) { Hit++; _bad.Add($"{r.Where} {r.Id}"); }
            string who = string.Join(", ", r.Who.Select(w => $"{w.Key} {w.Value * 100f:0.0} cm deep"));
            QF45Watch.Log($"DOOR SWEEP (QF46 8) {r.Where} {r.Id}{(r.Auto ? " (found moving, not declared)" : "")}: {r.Parts.Count} parts, {r.Frames} frames moving, a body in its path in {r.HitFrames} (must be 0){(ok ? "" : ": " + who)} - {(ok ? "PASS" : "FAIL")}");
        }
        internal static void Flush() { foreach (var r in _runs) End(r); _runs.Clear(); }
        public static string Summary() => $"DOOR SWEEP (QF46 8) SUMMARY: {Checked} door moves checked ({Declared} declared, {Undeclared} found by the probe), a character's body in the path of {Hit} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}{(_auto.Count > 0 ? "; undeclared: " + string.Join(", ", _auto.Take(20)) : "")}";
    }

    /// <summary>WALK FACING (QF46 10): whoever walks faces where they go (within ~30 degrees), read off the body's bones (an animal:
    /// from its pelvis to its head; a person: across the shoulders and hips), not transform.forward.</summary>
    public static class WalkFacing
    {
        public const float MaxDeg = 30f, MaxFor = 0.45f;
        class T { public readonly List<(float t, Vector3 p)> Last = new List<(float, Vector3)>(); public float Deg, For, Worst; public bool InBad; }
        static readonly Dictionary<Transform, T> _t = new Dictionary<Transform, T>();
        public static int Samples, Episodes; static readonly List<string> _bad = new List<string>(); static readonly SortedSet<string> _noFront = new SortedSet<string>();
        static readonly Dictionary<Transform, float> _allowed = new Dictionary<Transform, float>();
        /// <summary>Someone who moves another way on purpose (a scripted step back, a shove): not checked for a while.</summary>
        public static void Allow(Transform who, float seconds) { if (who != null && DemoBoot.CaptureDir != null) _allowed[who] = Time.time + seconds; }
        static readonly string[] Walk = { "walk", "run", "jog", "carry", "sneak", "sneak_walk", "walk_v2", "trot", "sprint" };
        static readonly string[] Other = { "strafe", "strafe_left", "strafe_right", "walk_back", "back", "step", "step_back", "dodge", "jump", "hop", "hit", "stun", "climb", "hang" };
        internal static void Forget() { _t.Clear(); _allowed.Clear(); }

        internal static void Tick(List<(Transform root, Animator anim)> people)
        {
            float dt = Time.deltaTime; if (dt <= 0f || Time.timeSinceLevelLoad < 3f) return;
            foreach (var (root, a) in people)
            {
                if (root == null || !root.gameObject.activeInHierarchy) continue;
                if (!_t.TryGetValue(root, out var x)) { x = new T(); _t[root] = x; }
                var p = root.position; var l = x.Last;
                if (l.Count > 0 && (p - l[l.Count - 1].p).magnitude > Mathf.Max(0.25f, 14f * dt)) { l.Clear(); Done(root, x); }        // placed
                l.Add((Time.time, p)); while (l.Count > 2 && Time.time - l[1].t > 0.2f) l.RemoveAt(0);
                float span = Time.time - l[0].t; if (span < 0.15f) continue;
                var v = (p - l[0].p) / span; v.y = 0f; float sp = v.magnitude;
                if (sp < 0.25f || sp > 9f || !Walking(root, a)) { Done(root, x); continue; }
                if (!DrawnBody.Front(root, a, out var f)) { _noFront.Add(root.name); continue; }
                // walking free along a wall or round a prop she faces the way she is steered while the surface slides her: judged by that
                var me = root.GetComponentInChildren<ChapterSeven>(); if (me != null && me.Current == ChapterSeven.Mode.Free && me.WantMove.sqrMagnitude > 0.04f && Vector3.Angle(me.WantMove, v) > 15f) v = me.WantMove;
                var sa = me == null ? root.GetComponentInChildren<SaucerSeven>() : null; if (sa != null && sa.Current == SaucerSeven.Mode.Free && sa.WantMove.sqrMagnitude > 0.04f && Vector3.Angle(sa.WantMove, v) > 15f) v = sa.WantMove;
                Samples++; float deg = Vector3.Angle(f, v);
                bool turning = deg < x.Deg - 30f * dt;                                    // turning into its way: fine while it keeps turning
                x.Deg = deg;
                if (deg > MaxDeg && !turning) { x.For += dt; x.Worst = Mathf.Max(x.Worst, deg); }
                else if (deg <= MaxDeg) Done(root, x);
                if (x.For > MaxFor && !x.InBad)
                {
                    x.InBad = true; Episodes++; string where = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                    if (_bad.Count < 24) _bad.Add($"{where} {root.name} {deg:0} deg");
                    float rootOff = Vector3.Angle(Vector3.ProjectOnPlane(root.forward, Vector3.up), f);
                    QF45Watch.Log($"WALK FACING (QF46 10) {where}: '{root.name}' walks at {sp:0.0} m/s with its body turned {deg:0} deg from where it goes ({(rootOff > 45f ? $"its transform.forward is {rootOff:0} deg off its real front" : "its transform.forward agrees with its body")}) at {p:0.0} - FAIL");
                }
            }
        }
        static void Done(Transform root, T x)
        {
            if (x.InBad) QF45Watch.Log($"WALK FACING (QF46 10): '{root.name}' - that walk: {x.For:0.0} s off, worst {x.Worst:0} deg");
            x.For = 0f; x.Worst = 0f; x.InBad = false; x.Deg = 0f;
        }
        static bool Walking(Transform root, Animator a)
        {
            if (_allowed.TryGetValue(root, out float until) && Time.time < until) return false;
            if (DrawnBody.Rides(root)) return false;
            if (a == null) return false;                                 // a swimmer / a craft: its own checks (KEEPER FACING, VEHICLE FRONT)
            var s = root.GetComponentInChildren<ChapterSeven>();
            if (s != null && (s.Riding || s.Current == ChapterSeven.Mode.Fight || s.Current == ChapterSeven.Mode.Hang || s.Current == ChapterSeven.Mode.Climb || s.Current == ChapterSeven.Mode.Air || s.Current == ChapterSeven.Mode.Land || s.Current == ChapterSeven.Mode.Float)) return false;
            var boss = BossFight.Active;
            if (boss != null && !boss.Over && (root.IsChildOf(boss.transform) || boss.transform.IsChildOf(root))) return false;
            var fb = root.GetComponentInChildren<FighterBase>(); if (fb != null && fb.Sliding) return false;
            var sg = root.GetComponentInChildren<ScreeGuard>(); if (sg != null && sg.InFight) return false;      // gives ground facing her in the fight, like the bosses
            var st = a.GetCurrentAnimatorStateInfo(0); if (a.IsInTransition(0)) st = a.GetNextAnimatorStateInfo(0);
            foreach (var n in Other) if (st.IsName(n)) return false;
            foreach (var n in Walk) if (st.IsName(n)) return true;
            var cf = root.GetComponent<CatFolk>(); if (cf != null) return cf.State == "walk";
            var mf = root.GetComponent<MarsFolk>(); if (mf != null && mf.State != null) foreach (var n in Walk) if (mf.State.Contains(n)) return true;
            return false;
        }
        public static string Summary() => $"WALK FACING (QF46 10) SUMMARY: {Samples} walking samples, walks with the body over {MaxDeg:0} deg off its way for more than {MaxFor:0.00} s {Episodes} (must be 0){(_bad.Count > 0 ? ": " + string.Join("; ", _bad) : "")}{(_noFront.Count > 0 ? "; no readable front: " + string.Join(", ", _noFront.Take(8)) : "")}";
    }

    /// <summary>LINE LOOK (QF46 10): a line that names an object has the speaker's head turned to it (within ~30 degrees).</summary>
    public static class LineLook
    {
        public const float MaxDeg = 30f, Settle = 0.6f, Share = 0.6f;
        class C { public string Id, What; public Transform Head, Target; public Vector3 Fwd; public float T0, Live; public bool Started; public int N, Ok; public float Sum, Worst, LastDeg = -1f; }
        static readonly List<C> _c = new List<C>();
        public static int Checked, Failed; static readonly List<string> _bad = new List<string>();
        /// <summary>Call as the line starts: samples head / its forward against the target until the line ends.</summary>
        public static void Check(string lineId, string what, Transform head, Vector3 headForwardLocal, Transform target)
        {
            if (DemoBoot.CaptureDir == null) return;
            if (head == null || target == null) { Checked++; Failed++; _bad.Add(lineId); QF45Watch.Log($"LINE LOOK (QF46 10) {lineId}: {what} - {(head == null ? "no head" : "no target")} - FAIL"); return; }
            foreach (var o in _c) if (o.Id == lineId && o.Head == head && o.Target == target) return;
            _c.Add(new C { Id = lineId, What = what, Head = head, Target = target, Fwd = headForwardLocal.sqrMagnitude > 1e-6f ? headForwardLocal.normalized : Vector3.forward, T0 = Time.time });
        }
        /// <summary><paramref name="line"/> = the line playing now (or null).</summary>
        internal static void Tick(string line)
        {
            for (int i = _c.Count - 1; i >= 0; i--)
            {
                var c = _c[i]; if (c.Head == null || c.Target == null) { End(c); _c.RemoveAt(i); continue; }
                bool on = line == c.Id; if (on && !c.Started) { c.Started = true; c.Live = Time.time; }
                if (c.Started && !on || !c.Started && Time.time - c.T0 > 15f || Time.time - c.T0 > 40f) { End(c); _c.RemoveAt(i); continue; }
                if (!c.Started) continue;
                float deg = Angle(c); c.LastDeg = deg;
                if (Time.time - c.Live < Settle) continue;
                c.N++; c.Sum += deg; c.Worst = Mathf.Max(c.Worst, deg); if (deg <= MaxDeg) c.Ok++;
            }
        }
        static float Angle(C c)
        {
            var h = c.Head.position; var f = c.Head.TransformDirection(c.Fwd).normalized; float deg = Vector3.Angle(f, c.Target.position - h);
            // the object's drawn extent: looking anywhere on it counts (the point of it nearest to where the head points)
            Bounds b = default; bool any = false;
            foreach (var r in c.Target.GetComponentsInChildren<Renderer>()) if (DrawnMesh.Drawn(r) && !(r is ParticleSystemRenderer)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return deg;
            b.extents *= 0.85f; deg = Vector3.Angle(f, b.center - h);
            var q = b.ClosestPoint(h + f * Vector3.Distance(h, b.center)); if ((q - h).sqrMagnitude > 1e-4f) deg = Mathf.Min(deg, Vector3.Angle(f, q - h));
            return deg;
        }
        static void End(C c)
        {
            if (!c.Started) { QF45Watch.Log($"LINE LOOK (QF46 10) {c.Id}: {c.What} - the line did not play within 15 s of the call: not checked"); return; }
            Checked++; if (c.N == 0 && c.LastDeg >= 0f) { c.N = 1; c.Sum = c.Worst = c.LastDeg; c.Ok = c.LastDeg <= MaxDeg ? 1 : 0; }      // a line shorter than the settling time (check runs cut lines short): its last frame
            bool ok = c.N > 0 && c.Ok >= c.N * Share; if (!ok) { Failed++; _bad.Add(c.Id); }
            QF45Watch.Log($"LINE LOOK (QF46 10) {c.Id}: {c.What} - the head within {MaxDeg:0} deg of it in {c.Ok} of {c.N} frames ({(c.N > 0 ? c.Sum / c.N : -1f):0} deg on average, worst {c.Worst:0}) - {(ok ? "PASS" : "FAIL")}");
        }
        internal static void Flush() { foreach (var c in _c) End(c); _c.Clear(); }
        public static string Summary() => $"LINE LOOK (QF46 10) SUMMARY: {Checked} lines that name an object, the speaker not looking at it in {Failed} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }

    /// <summary>BIKE PARK CLEAR (QF46 11): the parked bike's drawn body does not touch level geometry at the start of a conversation.</summary>
    public static class BikePark
    {
        public static int Checked, Failed; static readonly List<string> _bad = new List<string>(); static float _last = -99f; static string _lastId; static Vector3 _lastAt;
        /// <summary>QF46Probe calls it at the start of every conversation; a scene that parks the bike on a mark calls it too.</summary>
        public static void Check(string id)
        {
            if (DemoBoot.CaptureDir == null) return;
            var cam = Camera.main;
            foreach (var bike in Object.FindObjectsByType<HoverBike>(FindObjectsSortMode.None))
            {
                var at = bike.transform.position;
                if (!bike.gameObject.activeInHierarchy || bike.Riding || Mathf.Abs(bike.Speed) > 0.2f) continue;
                if (Time.time - _last < 1f && (at - _lastAt).magnitude < 0.05f && _lastId != id) continue;      // the scene's own call and the automatic one
                if (cam != null && (cam.transform.position - at).magnitude > 70f) continue;
                if (InHold(at)) continue;
                _last = Time.time; _lastId = id; _lastAt = at; Measure(id, bike);
            }
        }
        static bool InHold(Vector3 at)
        {
            foreach (var h in Object.FindObjectsByType<SaucerHold>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if ((h.transform.position - at).magnitude < 14f && at.y > Ground.Height(at.x, at.z) + 1.4f) return true;
            return false;
        }
        static readonly float[] Steps = { -0.005f, 0.1f, 0.25f, 0.5f, 0.75f };
        static void Measure(string id, HoverBike bike)
        {
            // its drawn mesh in ten slices along its length: ten tight boxes, not one big one
            var vis = bike.Visual != null ? bike.Visual : bike.transform; var fr = Matrix4x4.TRS(vis.position, vis.rotation, Vector3.one); var inv = fr.inverse; var v = new List<Vector3>();
            foreach (var f in vis.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || f.sharedMesh == null || !DrawnMesh.Drawn(r) || !DrawnMesh.Surface(r)) continue;
                var m = inv * f.transform.localToWorldMatrix; foreach (var q in DrawnMesh.Of(f.sharedMesh).V) v.Add(m.MultiplyPoint3x4(q));
            }
            if (v.Count < 8) return;
            var all = new Bounds(v[0], Vector3.zero); foreach (var q in v) all.Encapsulate(q);
            int ax = all.size.x > all.size.z ? 0 : 2; const int N = 10; var box = new Bounds[N]; var has = new bool[N];
            foreach (var q in v)
            {
                int k = Mathf.Clamp((int)((q[ax] - all.min[ax]) / Mathf.Max(1e-4f, all.size[ax]) * N), 0, N - 1);
                if (!has[k]) { box[k] = new Bounds(q, Vector3.zero); has[k] = true; } else box[k].Encapsulate(q);
            }
            var c = fr.MultiplyPoint3x4(all.center); float bottom = c.y - all.extents.y;
            var without = new List<Transform> { bike.transform }; foreach (var (root, _) in DrawnBody.Everyone()) without.Add(root);
            var near = DrawnMesh.Near(new Bounds(c, Vector3.one * (Mathf.Max(all.size.x, all.size.z) + 2f)), without.ToArray());
            string into = null, nearest = null; float clear = 99f;
            foreach (var r in near)
            {
                var t = DrawnMesh.Of(r.GetComponent<MeshFilter>().sharedMesh); var m = inv * r.transform.localToWorldMatrix;
                for (int i = 0; i + 2 < t.T.Length && clear > 0f; i += 3)
                {
                    var p0 = m.MultiplyPoint3x4(t.V[t.T[i]]); var p1 = m.MultiplyPoint3x4(t.V[t.T[i + 1]]); var p2 = m.MultiplyPoint3x4(t.V[t.T[i + 2]]);
                    float lim = 1f; if (Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)) > all.max.x + lim || Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x)) < all.min.x - lim || Mathf.Min(p0.z, Mathf.Min(p1.z, p2.z)) > all.max.z + lim || Mathf.Max(p0.z, Mathf.Max(p1.z, p2.z)) < all.min.z - lim) continue;
                    var nw = fr.MultiplyVector(Vector3.Cross(p1 - p0, p2 - p0)).normalized;
                    float topY = Mathf.Max(fr.MultiplyPoint3x4(p0).y, Mathf.Max(fr.MultiplyPoint3x4(p1).y, fr.MultiplyPoint3x4(p2).y));
                    if (Mathf.Abs(nw.y) > 0.7f && topY < bottom + 0.2f) continue;                       // the floor
                    foreach (float grow in Steps)
                    {
                        if (grow >= clear) break;
                        bool hit = false;
                        for (int k = 0; k < N && !hit; k++) if (has[k]) { var h = box[k].extents + new Vector3(grow, Mathf.Min(0f, grow), grow); hit = DrawnMesh.TriBox(h, p0 - box[k].center, p1 - box[k].center, p2 - box[k].center); }
                        if (!hit) continue;
                        if (grow < 0f) { into = r.name; clear = 0f; } else { clear = grow; nearest = r.name; }
                        break;
                    }
                }
            }
            Checked++; bool ok = into == null; string where = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!ok) { Failed++; if (_bad.Count < 20) _bad.Add($"{where} {id} ({into})"); }
            QF45Watch.Log($"BIKE PARK CLEAR (QF46 11) {where} {id}: the parked bike at {bike.transform.position:0.0} {(into != null ? $"passes through '{into}'" : clear > 1f ? "has at least 0.75 m clear on every side" : $"touches nothing ('{nearest}' is the nearest, within {clear:0.00} m)")} ({near.Count} drawn meshes near it) - {(ok ? "PASS" : "FAIL")}");
        }
        public static string Summary() => $"BIKE PARK CLEAR (QF46 11) SUMMARY: the parked bike checked at {Checked} conversations, touching level geometry in {Failed} (must be 0){(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }

    /// <summary>KIT CARRIED (QF46 21): what of her kit a fight offers, checked against what her save owns.</summary>
    public static class KitCarried
    {
        public static int Fights, Failed, Before; static readonly List<string> _bad = new List<string>();
        public static void Fight(string id, bool owned, bool offered)
        {
            // the blades are found on the asteroid: the Venus and Mars fights always come first (a replay on a later save owns them, but
            // those fights never offer them)
            if (id == "wormmaster" || id == "viper") { Before++; QF45Watch.Log($"KIT CARRIED (QF46 21) {id}: before the blades (they are found on the asteroid) - not judged (in this save {(owned ? "yes" : "no")}, offered {(offered ? "yes" : "no")})"); return; }
            Fights++; bool ok = owned == offered; if (!ok) { Failed++; _bad.Add(id); }
            QF45Watch.Log($"KIT CARRIED (QF46 21) {id}: the arc blades - in her save {(owned ? "yes" : "no")}, offered in the fight {(offered ? "yes" : "no")} - {(ok ? "PASS" : "FAIL")}");
        }
        public static string Summary() => $"KIT CARRIED (QF46 21) SUMMARY: {Fights} fights after the blades are found, not as her save has them in {Failed} (must be 0); {Before} before them, not judged{(_bad.Count > 0 ? ": " + string.Join(", ", _bad) : "")}";
    }
}
