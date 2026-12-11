using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>Round 11 — small pale gliding shapes high in the haze over the landing platform (C01: the cat's head
    /// follows them).
    /// <para>QF69 (3): they flew through the ground. Every orbit was baked at a fixed height over y = 0 (Centre.y 0 + Height, the gardens'
    /// birds 8-22 m, the big gliders 30-50 m) while the land under them rises in hills of 9-19 m and shelves, and the C01 bird that
    /// flutters past Panther then circled at its fly-past's end height (~1.9 m) +- the orbit's 3 m bob - into the platform. Now every orbit
    /// is lifted over what is under it: the ground (VenusTerrain / Ground) and the tops of the plants, buildings and the saucer (every
    /// drawn mesh under 60 m across: <see cref="Tops"/>), sampled all round the orbit with the flyer's own footprint, the lift spread a few
    /// samples ahead so it climbs before a hill instead of at it, and its height eased (never dropping below the ground's clearance under it).
    /// They never land: no flyer perches anywhere (none ever did - there are no perch points on Venus).</para></summary>
    public class VenusFlyer : MonoBehaviour
    {
        public Vector3 Centre; public float Radius = 30f, Height = 40f, Speed = 0.12f, Phase;
        /// <summary>Round 13 (0i): small birds flap (wing beats, then a glide); 0 = the old gliders.</summary>
        public float Flap;
        /// <summary>QF69 (3): the least height (m) of its body over whatever is under it.</summary>
        public float Clearance = -1f;
        Vector3 _scale0; bool _init;
        /// <summary>QF64 (3): Dan's flyer model - its two wing pairs on pivots at their roots (the builder's WingL / WingR): beaten about
        /// the body's long axis instead of the old kites' squash.</summary>
        Transform _wl, _wr; Quaternion _wl0, _wr0;
        bool Wings => _wl != null && _wr != null;
        void Beat(float beat)
        {
            if (Wings)
            {
                float a = 38f * beat + 6f;                                    // + up, a little dihedral at rest
                _wl.localRotation = _wl0 * Quaternion.AngleAxis(-a, Vector3.forward); _wr.localRotation = _wr0 * Quaternion.AngleAxis(a, Vector3.forward);
                return;
            }
            transform.localScale = new Vector3(_scale0.x * (0.55f + 0.45f * Mathf.Abs(beat)), _scale0.y + _scale0.x * 0.35f * beat, _scale0.z);
        }
        /// <summary>QF55 (5): a scripted fly-past (a quadratic curve a -> b -> c over PathDur s), then it circles Centre low.</summary>
        public Vector3 PathA, PathB, PathC; public float PathDur, PathT = -1f;
        public void FlyPast(Vector3 a, Vector3 b, Vector3 c, float secs) { PathA = a; PathB = b; PathC = c; PathDur = secs; PathT = 0f; transform.position = a; _y = float.NaN; }
        /// <summary>QF70 (3): a close hover - after its fly-past (or at once) it flutters in a small slow circle round HoverC (radius HoverR,
        /// a small bob), wings beating all the time; it eases onto the circle (1.5 m/s), never under its clearance.</summary>
        [System.NonSerialized] public bool Hover; [System.NonSerialized] public Vector3 HoverC; [System.NonSerialized] public float HoverR = 0.35f;

        // ---- QF69 (3): the lift table round the orbit
        const int N = 120;
        float[] _lift; Vector3 _bakedC; float _bakedR, _bakedH; bool _bakedTops; float _y = float.NaN, _span = 1f;
        float Clear => Clearance > 0f ? Clearance : Mathf.Max(1.6f, _span * 1.2f);

        void Update()
        {
            if (!_init)
            {
                _init = true; _scale0 = transform.localScale; _wl = transform.Find("WingL"); _wr = transform.Find("WingR");
                if (Wings) { _wl0 = _wl.localRotation; _wr0 = _wr.localRotation; }
                Bounds b = default; bool any = false;
                foreach (var r in GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                _span = any ? Mathf.Max(0.3f, Mathf.Max(b.size.x, b.size.z)) : 1f;
            }
            if (PathT >= 0f && PathT < 1f)
            {
                PathT = Mathf.Min(1f, PathT + Time.deltaTime / Mathf.Max(0.1f, PathDur)); float u = PathT;
                var q = (1 - u) * (1 - u) * PathA + 2f * (1 - u) * u * PathB + u * u * PathC;
                q.y = Mathf.Max(q.y, Tops.Under(q, _span * 0.5f) + 0.5f);                       // QF69 (3): the scripted pass stays over the ground too
                float beat0 = Mathf.Sin(Time.time * Mathf.Max(Flap, 4f) * 6.283f);
                Beat(beat0);
                // QF55 (5): the flat kites were banked toward the camera (invisible edge-on); Dan's flyer has a body: it flies level
                var cm = Camera.main; var up = cm != null && !Wings ? (cm.transform.position - q).normalized : Vector3.up;
                var fw = q - transform.position; if (fw.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.LookRotation(fw, Vector3.Slerp(Vector3.up, up, Wings ? 0f : 0.8f));
                transform.position = q; _y = q.y;
                if (PathT >= 1f && !Hover) { Centre = PathC - new Vector3(Mathf.Cos(Phase + Time.time * Speed) * Radius, Height, Mathf.Sin(Phase + Time.time * Speed) * Radius * 0.6f); }
                Watch();
                return;
            }
            if (Hover)
            {
                float ha = Phase + Time.time * 1.1f;
                var hp = HoverC + new Vector3(Mathf.Cos(ha) * HoverR, 0.12f * Mathf.Sin(ha * 2.3f), Mathf.Sin(ha) * HoverR);
                hp.y = Mathf.Max(hp.y, Tops.Under(hp, _span * 0.5f) + 0.5f);
                Beat(Mathf.Sin(Time.time * Mathf.Max(Flap, 4f) * 6.283f));
                var np = Vector3.MoveTowards(transform.position, hp, 1.5f * Time.deltaTime);
                var tg = new Vector3(-Mathf.Sin(ha), 0f, Mathf.Cos(ha));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(tg), 4f * Time.deltaTime);
                transform.position = np; _y = np.y;
                Watch();
                return;
            }
            if (Flap > 0f)
            {
                float cyc = Mathf.Repeat(Time.time * 0.35f + Phase, 1f);
                float beat = cyc < 0.55f ? Mathf.Sin(Time.time * Flap * 6.283f) : 0.15f;
                Beat(beat);
            }
            else if (Wings) Beat(0.12f + 0.08f * Mathf.Sin(Time.time * 0.7f + Phase));   // the high gliders: wings held out, a slow drift
            float a = Phase + Time.time * Speed;
            var p = Centre + new Vector3(Mathf.Cos(a) * Radius, Height + 3f * Mathf.Sin(a * 3.1f), Mathf.Sin(a) * Radius * 0.6f);
            p.y += Lift(a);
            // eased: it climbs / sinks at most 5 m/s (a jump in the table, the end of a fly-past), never below the clearance under it now
            if (float.IsNaN(_y)) _y = p.y;
            _y = Mathf.MoveTowards(_y, p.y, 5f * Time.deltaTime);
            p.y = Mathf.Max(_y, Tops.Under(p, _span * 0.5f) + Clear * 0.75f);
            _y = p.y;
            var fwd = (p - transform.position); if (fwd.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(a * 2f));
            transform.position = p;
            Watch();
        }

        /// <summary>How far the orbit is lifted at angle <paramref name="a"/> (the table is baked for the current Centre / Radius / Height,
        /// again once the level's meshes can be read).</summary>
        float Lift(float a)
        {
            bool topsNow = Tops.Ready;
            if (_lift == null || _bakedC != Centre || _bakedR != Radius || _bakedH != Height || topsNow && !_bakedTops) Bake(topsNow);
            float f = Mathf.Repeat(a, Mathf.PI * 2f) / (Mathf.PI * 2f) * N; int i = (int)f % N; float u = f - Mathf.Floor(f);
            return Mathf.Lerp(_lift[i], _lift[(i + 1) % N], u);
        }

        void Bake(bool tops)
        {
            _bakedC = Centre; _bakedR = Radius; _bakedH = Height; _bakedTops = tops;
            var need = new float[N]; _lift = new float[N];
            float pad = _span * 0.5f + 0.5f, low = Centre.y + Height - 3f;                     // the orbit's lowest bob
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var p = Centre + new Vector3(Mathf.Cos(a) * Radius, 0f, Mathf.Sin(a) * Radius * 0.6f);
                // what reaches up under its whole bob (6 m) at the height it would fly - again at the raised height (more may reach it there)
                float req = low;
                for (int it = 0; it < 4; it++) { p.y = Mathf.Max(low, req) + 6f; float r2 = Tops.Under(p, pad) + Clear; if (r2 <= req + 0.01f) break; req = r2; }
                need[i] = Mathf.Max(0f, req - low);
            }
            // spread each rise a few samples both ways (it climbs before the hill and comes down after it), then soften
            int k = Mathf.Clamp(Mathf.CeilToInt(N * 0.04f), 2, 8);
            var w = new float[N];
            for (int i = 0; i < N; i++) { float m = 0f; for (int j = -k; j <= k; j++) m = Mathf.Max(m, need[(i + j + N) % N]); w[i] = m; }
            for (int i = 0; i < N; i++) { float s = 0f, ws = 0f; for (int j = -2; j <= 2; j++) { float q = 1f / (1f + Mathf.Abs(j)); s += Mathf.Max(w[(i + j + N) % N], need[i]) * q; ws += q; } _lift[i] = Mathf.Max(need[i], s / ws); }
        }

        // ---- QF69 (3): the check (check runs): every frame, its body's height over what is under it
        public static int Frames, Under; public static float Worst = float.MaxValue; public static string WorstWho;
        void Watch()
        {
            if (DemoBoot.CaptureDir == null) return;
            float c = transform.position.y - Tops.Under(transform.position, _span * 0.3f);
            Frames++; if (c < 0.3f) Under++;
            if (c < Worst) { Worst = c; WorstWho = $"{name} at {transform.position}"; }
        }
        public static string Summary() => Frames == 0 ? null : $"FLYERS (QF69 3): {Frames} flyer frames, under 0.3 m over the ground / plants / buildings in {Under} (must be 0), lowest {Worst:0.00} m ({WorstWho}); no flyer perches (none land)";

        /// <summary>QF69 (3): the highest thing under a point - the ground (VenusTerrain / Ground) and the top of every drawn mesh under 60 m
        /// across (plants, buildings, the saucer, props), rasterised once per scene into 2 m cells.</summary>
        public static class Tops
        {
            const float Cell = 2f, MaxSpan = 60f;
            /// <summary>Per cell: each mesh's (bottom, top) - a mesh whose bottom is above the point (the hovering saucer, an arch over a
            /// path) is not "under" it.</summary>
            static Dictionary<long, List<Vector2>> _top; static int _scene = -1; static float _readyAt = -1f;
            /// <summary>The level's meshes are read 1.5 s after the scene starts (things placed at load are in by then).</summary>
            public static bool Ready
            {
                get
                {
                    int sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetHashCode();
                    if (sc != _scene) { _scene = sc; _top = null; _readyAt = Time.time + 1.5f; }
                    if (_top == null && Time.time >= _readyAt) Build();
                    return _top != null;
                }
            }
            static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;
            static void Build()
            {
                _top = new Dictionary<long, List<Vector2>>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.GetComponentInParent<VenusFlyer>() != null) continue;
                    if (r.gameObject.layer == 5) continue;
                    var b = r.bounds; if (b.size.x > MaxSpan || b.size.z > MaxSpan || b.size.y < 0.05f) continue;
                    if (Skip(r.transform)) continue;
                    var m = r.sharedMaterial; if (m != null && m.renderQueue >= 3000) continue;   // glows, haze cards, dust: nothing to hit
                    int i0 = Mathf.FloorToInt(b.min.x / Cell), i1 = Mathf.FloorToInt(b.max.x / Cell), j0 = Mathf.FloorToInt(b.min.z / Cell), j1 = Mathf.FloorToInt(b.max.z / Cell);
                    for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) { long k = Key(i, j); if (!_top.TryGetValue(k, out var l)) _top[k] = l = new List<Vector2>(2); l.Add(new Vector2(b.min.y, b.max.y)); }
                }
            }
            static bool Skip(Transform t)
            {
                for (; t != null; t = t.parent)
                {
                    var n = t.name;
                    if (n.StartsWith("Outside_") || n.StartsWith("Holo_") || n.Contains("Sky") || n.Contains("Cloud") || n.Contains("Haze") || n.Contains("Glow") || n.Contains("Beam") || n.Contains("Fog")) return true;
                }
                return false;
            }
            /// <summary>The highest ground, or top of a mesh that reaches down below <paramref name="p"/> (its bottom under p.y), within
            /// <paramref name="pad"/> m of p (x, z).</summary>
            public static float Under(Vector3 p, float pad)
            {
                float h = float.MinValue;
                for (int s = 0; s < 5; s++)
                {
                    float x = p.x + (s == 1 ? pad : s == 2 ? -pad : 0f), z = p.z + (s == 3 ? pad : s == 4 ? -pad : 0f);
                    h = Mathf.Max(h, Mathf.Max(VenusTerrain.Height(x, z), Ground.Height(x, z)));
                }
                if (Ready)
                {
                    int i0 = Mathf.FloorToInt((p.x - pad) / Cell), i1 = Mathf.FloorToInt((p.x + pad) / Cell), j0 = Mathf.FloorToInt((p.z - pad) / Cell), j1 = Mathf.FloorToInt((p.z + pad) / Cell);
                    for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
                            if (_top.TryGetValue(Key(i, j), out var l)) foreach (var t in l) if (t.x <= p.y && t.y > h) h = t.y;
                }
                return h;
            }
        }
    }
}
