using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (8): THE guide light - one component for every chapter. Dan: "why do the orbs move now instead of being stationary?"
    /// QF40 had made one light that floated 5.5 m ahead of her and drifted as she moved; and passing an orb without touching it left
    /// the trail stuck on it. Now, as in the early levels (the glowing orb standing still at the next place, larger with distance):
    ///  - a trail of orbs that never move (a gentle bob and pulse only): every ~9 m on foot, ~24 m riding, at each turn and over the
    ///    objective, along the director's own route or a way found over the walkable ground - never inside anything;
    ///  - the next two ahead are lit, passed ones fade. She has passed one when she touches it or is further along the route than it
    ///    ("GUIDE SKIP"); going the wrong way or leaving the route never moves the trail on;
    ///  - the directors' own route steps use the same rule (<see cref="Past"/>): at or PAST each point, never only within 7 m of it;
    ///  - it fades out in cutscenes and comes back where it was. The on-screen marker (ChapterUI.SetMarker) is driven from here too.
    /// Directors call <see cref="Drive"/> from LateUpdate with their NextMarker, and <see cref="SetRoute"/> for a route.
    /// </summary>
    public class GuideOrb : MonoBehaviour
    {
        public static GuideOrb On(Transform orb)
        {
            if (orb == null) return null;
            return orb.GetComponent<GuideOrb>() ?? orb.gameObject.AddComponent<GuideOrb>();
        }

        /// <summary>A runtime orb (white emissive sphere + soft halo + a small point light) for a director whose scene has none.</summary>
        public static Transform Make(string scene, Material haloMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "GuideLight";
            Object.Destroy(go.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetColor("_BaseColor", Color.white);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = Vector3.one * 0.6f;
            if (haloMat != null)
            {
                var halo = GameObject.CreatePrimitive(PrimitiveType.Quad); halo.name = "GuideHalo"; Object.Destroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(go.transform, false); halo.transform.localScale = Vector3.one * 5.2f;
                var hm = new Material(haloMat);
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false); var px = new Color[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f; float a = Mathf.Clamp01(1f - r); px[y * 64 + x] = new Color(a * a * 0.55f, a * a * 0.55f, a * a * 0.55f, a * a * 0.55f); }
                tex.SetPixels(px); tex.Apply();
                if (hm.HasProperty("_BaseMap")) hm.SetTexture("_BaseMap", tex); if (hm.HasProperty("_MainTex")) hm.SetTexture("_MainTex", tex);
                halo.GetComponent<Renderer>().sharedMaterial = hm; halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var l = new GameObject("GuideLightLamp").AddComponent<UnityEngine.Light>(); l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.range = 24f; l.intensity = 3f; l.color = Color.white; l.shadows = LightShadows.None;
            go.SetActive(false);
            Debug.Log($"[Seven] GuideOrb (QF40 6): runtime guide light made for {scene}");
            return go.transform;
        }

        // ---------------------------------------------------------------- QF48 (8): a trail of orbs that stay where they are
        /// <summary>QF75 (4): the light she sees next (null = none lit).</summary>
        public static Vector3? Lead { get; private set; }
        public float Lift = 1.25f, MinScale = 0.6f, ScalePerM = 0.03f;
        /// <summary>The route the director is following right now (its waypoints), or null = the trail finds its own way.</summary>
        static Vector3[] _route;
        public static void SetRoute(Vector3[] pts) { _route = pts != null && pts.Length > 0 ? pts : null; }

        class Spot { public Vector3 P; public float S; public bool Passed; }
        class Light { public Transform T; public int Of = -1, WasOf = -1; public float Fade; public Vector3 Was; }
        readonly List<Spot> _spots = new List<Spot>(); readonly List<Vector3> _line = new List<Vector3>(); readonly List<float> _arc = new List<float>();
        readonly List<Light> _lights = new List<Light>();
        int _trail, _trailWas; Vector3? _built, _seen; float _seenAt, _progress, _offSince = -1f; bool _ride; Vector3 _herLast; float _herSpeed; bool _haveHer;
        public static int Drives, Shown, Placed, Touched, Skipped, Nudged, LeftOut, Moved, MaxLit; static readonly List<string> _skipLog = new List<string>();

        static Vector3 OnGround(Vector3 p)
        {
            if (Ground.Current != Ground.Shape.Zones || Ground.ZoneName(p.x, p.z) == null) return p;
            float h = Ground.Height(p.x, p.z); if (Mathf.Abs(h - p.y) < 3f) p.y = h;
            return p;
        }
        static bool Walkable(float x, float z)
        {
            if (Ground.ZoneName(x, z) == null) return false;
            foreach (var o in Ground.Obstacles) if ((new Vector2(x, z) - o.C).sqrMagnitude < o.R * o.R) return false;
            return true;
        }
        static bool Straight(Vector3 a, Vector3 b)
        {
            float len = Flat(b - a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.6f)); float hp = Ground.Height(a.x, a.z);
            for (int i = 1; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n); if (!Walkable(p.x, p.z)) return false;
                float h = Ground.Height(p.x, p.z); if (Mathf.Abs(h - hp) > 0.75f) return false; hp = h;
            }
            a.y = Ground.Height(a.x, a.z) + 1.2f; b.y = Ground.Height(b.x, b.z) + 1.2f;
            return Clear(a, b);
        }
        /// <summary>The way over the walkable ground (round walls and props, never off a ledge); just the two ends when there is none
        /// (a climb, open water, a place she cannot walk to yet).</summary>
        static List<Vector3> Way(Vector3 from, Vector3 to)
        {
            var two = new List<Vector3> { from, to };
            if (Ground.Current != Ground.Shape.Zones || Flat(to - from).magnitude < 4f || Ground.ZoneName(from.x, from.z) == null) return two;
            if (Straight(from, to)) return two;
            float cell = Mathf.Clamp(Flat(to - from).magnitude / 70f, 0.8f, 2.5f);
            Vector3 At(long k) => new Vector3(from.x + (int)(k >> 32) * cell, 0f, from.z + (int)(k & 0xffffffff) * cell);
            long Key(int x, int z) => ((long)x << 32) | (uint)z;
            var walk = new Dictionary<long, bool>();                      // each cell of ground is tested once
            bool W(int x, int z) { long c = Key(x, z); if (!walk.TryGetValue(c, out var ok)) { var q = At(c); walk[c] = ok = Walkable(q.x, q.z); } return ok; }
            var cost = new Dictionary<long, float>(); var back = new Dictionary<long, long>(); var hs = new Dictionary<long, float>();
            var open = new SortedDictionary<float, Queue<long>>(); int queued = 0;
            void Push(float f, long k) { if (!open.TryGetValue(f, out var q)) open[f] = q = new Queue<long>(); q.Enqueue(k); queued++; }
            long start = Key(0, 0), end = 0; bool found = false; cost[start] = 0f; hs[start] = Ground.Height(from.x, from.z); Push(Flat(to - from).magnitude, start); int seen = 0;
            while (queued > 0 && seen < 6000)
            {
                Queue<long> first = null; float key = 0f; foreach (var kv in open) { first = kv.Value; key = kv.Key; break; }
                long k = first.Dequeue(); queued--; if (first.Count == 0) open.Remove(key);
                seen++; var p = At(k);
                if (Flat(to - p).magnitude < cell * 1.5f) { end = k; found = true; break; }
                int kx = (int)(k >> 32), kz = (int)(k & 0xffffffff);
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    long n = Key(kx + dx, kz + dz); if (!W(kx + dx, kz + dz)) continue; var q = At(n);
                    float h = Ground.Height(q.x, q.z); if (Mathf.Abs(h - hs[k]) > 0.8f * cell) continue;
                    float c = cost[k] + cell * (dx != 0 && dz != 0 ? 1.42f : 1f);
                    if (!W(kx + dx + 1, kz + dz) || !W(kx + dx - 1, kz + dz) || !W(kx + dx, kz + dz + 1) || !W(kx + dx, kz + dz - 1)) c += cell * 1.5f;   // keep off the edges
                    if (cost.TryGetValue(n, out var old) && old <= c + 1e-4f) continue;
                    cost[n] = c; hs[n] = h; back[n] = k; Push(c + Flat(to - q).magnitude, n);
                }
            }
            if (!found) return two;
            var cells = new List<Vector3> { to }; for (long k = end; k != start; k = back[k]) { var p = At(k); p.y = hs[k]; cells.Add(p); }
            cells.Add(from); cells.Reverse();
            // pulled straight: each corner is the furthest point seen from the last one
            var way = new List<Vector3> { cells[0] };
            for (int i = 0; i < cells.Count - 1;)
            {
                int j = Mathf.Min(cells.Count - 1, i + 40); while (j > i + 1 && !Straight(cells[i], cells[j])) j--;
                way.Add(cells[j]); i = j;
            }
            return way;
        }

        void Build(Vector3 target, Vector3 her, bool ride)
        {
            _trail++; _built = target; _progress = 0f; _ride = ride; _offSince = -1f; _line.Clear(); _arc.Clear(); _spots.Clear();
            foreach (var l in _lights) l.Of = -1;                          // the old trail's lights fade where they are
            int at = -1; if (_route != null) for (int i = 0; i < _route.Length; i++) if ((_route[i] - target).sqrMagnitude < 0.3f) { at = i; break; }
            _line.Add(her);
            if (at >= 0) for (int i = at; i < _route.Length; i++) _line.Add(_route[i]);
            else { var w = Way(her, target); for (int i = 1; i < w.Count; i++) _line.Add(w[i]); }
            float s = 0f; _arc.Add(0f); for (int i = 1; i < _line.Count; i++) { s += Vector3.Distance(_line[i - 1], _line[i]); _arc.Add(s); }
            float gap = ride ? 24f : 9f, first = Mathf.Min(ride ? 16f : 6f, s);
            // every gap metres, at every turn, and over the objective
            var marks = new List<float>(); for (float d = first; d < s - gap * 0.5f; d += gap) marks.Add(d);
            for (int i = 1; i < _line.Count - 1; i++)
            {
                if (Vector3.Angle(_line[i] - _line[i - 1], _line[i + 1] - _line[i]) < 25f || _arc[i] < first * 0.6f || s - _arc[i] < gap * 0.4f) continue;
                float turn = _arc[i]; marks.RemoveAll(m => Mathf.Abs(m - turn) < gap * 0.45f); marks.Add(turn);
            }
            marks.Sort(); marks.Add(s);
            foreach (var m in marks)
            {
                var p = m >= s ? _line[_line.Count - 1] : OnGround(PointAt(m)); p += Vector3.up * Lift;
                if (RideProbe.Overlap(p, 0.3f, null, null, true))
                {
                    // never inside anything: the nearest clear place beside or above it - or no orb there at all
                    var dir = Dir(m); var side = Vector3.Cross(Vector3.up, dir); bool ok = false;
                    foreach (var o in new[] { Vector3.up * 0.7f, side, -side, side * 2f, -side * 2f, Vector3.up * 1.5f, -dir * 1.2f, -dir * 2.4f })
                        if (!RideProbe.Overlap(p + o, 0.3f, null, null, true) && Clear(p + o, p + o - dir * 0.8f)) { p += o; ok = true; break; }
                    if (!ok) { LeftOut++; if (m < s) continue; } else Nudged++;
                }
                _spots.Add(new Spot { P = p, S = m }); Placed++;
            }
            Shown++;
        }
        Vector3 PointAt(float s) { for (int i = 1; i < _line.Count; i++) if (s <= _arc[i] || i == _line.Count - 1) return Vector3.Lerp(_line[i - 1], _line[i], Mathf.InverseLerp(_arc[i - 1], _arc[i], s)); return _line[0]; }
        Vector3 Dir(float s) { for (int i = 1; i < _line.Count; i++) if (s <= _arc[i] || i == _line.Count - 1) { var d = Flat(_line[i] - _line[i - 1]); return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; } return Vector3.forward; }

        /// <summary>How far along the trail she is: the nearest point of it ahead of where she was - only while she is beside it, and
        /// only forward. Off the trail, or the wrong way, nothing moves on.</summary>
        void Advance(Vector3 her)
        {
            float limit = _ride ? 32f : 8f, ahead = _ride ? 70f : 22f, best = float.MaxValue, at = _progress;
            for (int i = 1; i < _line.Count; i++)
            {
                if (_arc[i] < _progress - 1f || _arc[i - 1] > _progress + ahead) continue;
                var ab = _line[i] - _line[i - 1]; float u = Mathf.Clamp01(Vector3.Dot(her - _line[i - 1], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                var q = _line[i - 1] + ab * u; float d = (her - q).magnitude; float s = Mathf.Lerp(_arc[i - 1], _arc[i], u);
                if (d < best - 0.01f) { best = d; at = s; }
            }
            if (best < limit) { _progress = Mathf.Max(_progress, at); _offSince = -1f; }
            else if (_offSince < 0f) _offSince = Time.time;
            float touch = _ride ? 5f : 2.2f;
            for (int i = 0; i < _spots.Count - 1; i++)                  // (the last one is over the objective: it stays until that is done)
            {
                var sp = _spots[i]; if (sp.Passed) continue;
                if ((Flat(her - sp.P)).magnitude < touch && Mathf.Abs(her.y - sp.P.y) < 6f) { sp.Passed = true; Touched++; continue; }
                if (_progress > sp.S + 0.5f)
                {
                    sp.Passed = true; Skipped++;
                    if (DemoBoot.CaptureDir != null && _skipLog.Count < 60) { _skipLog.Add("x"); ChapterCapture.I?.Log($"GUIDE SKIP (QF48 8): an orb at {sp.P:0.0} retired untouched - she is past it ({Flat(her - sp.P).magnitude:0.0} m to the side, {_progress - sp.S:0.0} m further along the route)"); }
                }
            }
        }

        /// <summary>Called every LateUpdate by the director. target = the objective's place (NextMarker).</summary>
        public static void Drive(Transform orb, Vector3? target, bool cut, Camera cam, Transform her, ChapterUI ui, float lift = 1.25f, float minScale = 0.6f, float perM = 0.03f, bool setMarker = true)
        {
            if (orb == null || cam == null) return;
            var g = On(orb); g.Lift = lift; g.MinScale = minScale; g.ScalePerM = perM;
            g.Step(target, cut, cam, her);
            if (setMarker && ui != null) ui.SetMarker(target.HasValue && !cut ? target : null);
        }

        void Step(Vector3? target, bool cut, Camera cam, Transform her)
        {
            Drives++; float dt = Mathf.Max(1e-4f, Time.deltaTime);
            bool want = target.HasValue && !cut && her != null;
            if (want)
            {
                if (_haveHer) _herSpeed = Mathf.Lerp(_herSpeed, Mathf.Min(40f, Vector3.Distance(her.position, _herLast) / dt), 1f - Mathf.Exp(-2f * dt));
                _herLast = her.position; _haveHer = true;
                var t = target.Value;
                // a new place = a new trail. A place that is moving (someone to follow) gets one each time it has moved 8 m, so the
                // orbs themselves never drift
                if (!_seen.HasValue || (_seen.Value - t).sqrMagnitude > 0.01f) { _seen = t; _seenAt = Time.time; }
                bool still = Time.time - _seenAt > 0.2f;
                bool onRoute = _route != null && _built.HasValue && System.Array.Exists(_route, p => (p - t).sqrMagnitude < 0.3f) && System.Array.Exists(_route, p => (p - _built.Value).sqrMagnitude < 0.3f);
                float moved = _built.HasValue ? (_built.Value - t).magnitude : 999f;
                bool lost = _offSince > 0f && Time.time - _offSince > 6f && still;                 // well off it for a while (a fall, a lift, a reload): from here again
                if (moved > 8f && !onRoute || moved > 0.5f && still && !onRoute || lost) Build(t, HerAt(her), _herSpeed > 8f || Riding(her));
                else if (onRoute && moved > 0.5f) _built = t;                                        // the next waypoint of the same route: the same trail
                Advance(HerAt(her));
            }
            else if (!target.HasValue) { _built = null; _spots.Clear(); foreach (var l in _lights) l.Of = -1; }

            // the next two ahead are lit; everything else fades where it is
            int a = -1, b = -1; if (want) for (int i = 0; i < _spots.Count; i++) { if (_spots[i].Passed) continue; if (a < 0) a = i; else { b = i; break; } }
            Lead = a >= 0 && a < _spots.Count ? _spots[a].P : (Vector3?)null;
            int litNow = 0;
            foreach (int k in new[] { a, b })
            {
                if (k < 0 || _lights.Exists(l => l.Of == k)) continue;
                var free = _lights.Find(l => l.Of < 0 && l.Fade <= 0.01f) ?? (_lights.Count < 5 ? NewLight() : null);
                if (free != null) { free.Of = k; free.T.position = _spots[k].P; }
            }
            foreach (var l in _lights)
            {
                bool lit = want && l.Of >= 0 && (l.Of == a || l.Of == b); bool last = l.Of >= 0 && l.Of == _spots.Count - 1;
                float w = lit ? (l.Of == a ? 1f : 0.72f) : 0f;
                if (lit && last) w *= Mathf.InverseLerp(1.0f, 2.0f, Flat(her.position - _spots[l.Of].P).magnitude);      // she has arrived
                l.Fade = Mathf.MoveTowards(l.Fade, w, dt * 1.8f);
                if (!lit && l.Of >= 0 && !want) { /* a cutscene: it comes back where it was */ }
                else if (!lit && l.Of >= 0) l.Of = -1;
                bool show = l.Fade > 0.01f; if (l.T.gameObject.activeSelf != show) l.T.gameObject.SetActive(show);
                if (!show) { l.WasOf = -2; continue; }
                litNow++;
                var at = l.Of >= 0 ? _spots[l.Of].P : l.T.position;
                float bob = l.Of >= 0 ? 0.05f * Mathf.Sin(Time.time * 1.6f + l.Of) : 0f;
                var p = l.Of >= 0 ? at + Vector3.up * bob : at;
                l.T.position = p;
                if (l.Of >= 0 && l.Of == l.WasOf && _trail == _trailWas && Flat(p - l.Was).magnitude > 0.02f) Moved++;      // (the same orb, somewhere else)
                l.Was = p; l.WasOf = l.Of;
                float d = Vector3.Distance(cam.transform.position, p);
                l.T.localScale = Vector3.one * Mathf.Max(MinScale, d * ScalePerM) * l.Fade * (1f + 0.06f * Mathf.Sin(Time.time * 3.1f + l.Of));
                l.T.rotation = Quaternion.LookRotation(p - cam.transform.position);
            }
            MaxLit = Mathf.Max(MaxLit, litNow); _trailWas = _trail;
        }
        /// <summary>QF48 (6): the guide's orb over a place that stays marked (a device still on): a still copy of it.</summary>
        public static GameObject Mark(Transform orb, Vector3 at)
        {
            var g = Instantiate(orb.gameObject); g.name = "GuideLightMark"; var go = g.GetComponent<GuideOrb>(); if (go != null) Destroy(go);
            g.transform.position = at; g.AddComponent<GuideOrbMark>(); g.SetActive(true); return g;
        }
        static Vector3 HerAt(Transform her) { var b = Bike(her); return b != null ? b.transform.position : her.position; }
        static HoverBike _bike; static float _bikeAt;
        static HoverBike Bike(Transform her)
        {
            if (Time.unscaledTime > _bikeAt || _bike == null && Time.unscaledTime > _bikeAt - 1f) { _bikeAt = Time.unscaledTime + 2f; _bike = FindAnyObjectByType<HoverBike>(); }
            return _bike != null && _bike.Riding ? _bike : null;
        }
        static bool Riding(Transform her) => Bike(her) != null;
        Light NewLight()
        {
            Light l;
            if (_lights.Count == 0) l = new Light { T = transform };          // the director's own orb is the first of them
            else
            {
                var g = Instantiate(_lights[0].T.gameObject, _lights[0].T.parent); g.name = "GuideLight" + _lights.Count;
                var go = g.GetComponent<GuideOrb>(); if (go != null) Destroy(go);
                l = new Light { T = g.transform };
            }
            l.T.gameObject.SetActive(false); _lights.Add(l); return l;
        }
        void OnDestroy() { _route = null; }

        /// <summary>QF48 (8): a route step counts as done when she is at OR PAST its point: further along the route than it, beside the
        /// route (on foot within foot m, riding within ride m) and with nothing between her and it. Never by going the wrong way.</summary>
        public static bool Past(Vector3[] pts, int k, Vector3 her, float beside)
        {
            if (pts == null || k < 0 || k >= pts.Length) return false;
            for (int j = k; j < Mathf.Min(pts.Length, k + 3); j++)      // (a route that comes back past itself never skips to its end)
            {
                var into = j > 0 ? pts[j] - pts[j - 1] : j + 1 < pts.Length ? pts[j + 1] - pts[j] : Vector3.zero; if (into.sqrMagnitude < 1e-3f) continue; into.Normalize();
                if (j + 1 < pts.Length)
                {
                    var ab = pts[j + 1] - pts[j]; float u = Vector3.Dot(her - pts[j], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude);
                    if (u < 0.02f || u > 1.1f || Vector3.Dot(her - pts[j], ab.normalized) < 1f) continue;
                    var q = pts[j] + ab * Mathf.Clamp01(u);
                    if ((her - q).magnitude < beside && Clear(her + Vector3.up * 1.2f, q + Vector3.up * 1.2f)) return true;
                }
                else if (Vector3.Dot(her - pts[j], into) > 0.5f && (her - pts[j]).magnitude < beside && Clear(her + Vector3.up * 1.2f, pts[j] + Vector3.up * 1.2f)) return true;
            }
            return false;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static bool Clear(Vector3 a, Vector3 b)
        {
            if (Physics.Linecast(a, b, out _, ~0, QueryTriggerInteraction.Ignore)) return false;
            return ChapterCamera.ClearLine(a, b);
        }
        public static string Summary() => $"GUIDE LIGHT (QF48 8): {Shown} trails, {Placed} orbs placed (they never move: {Moved} frames an orb drifted, must be 0; up to {MaxLit} showing at once, fading ones included); touched {Touched}, GUIDE SKIP (passed untouched, retired) {Skipped}; moved clear of geometry when placed {Nudged}, left out (no clear place) {LeftOut}";
    }
}
