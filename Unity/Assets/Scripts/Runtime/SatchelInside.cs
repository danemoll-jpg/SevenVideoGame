using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF73 (2): inside her pocket - a small, soft, glowing space that grows. Before a crystal comes in there is nothing to see for it: no
    /// slot, no outline, no count. As it settles the soft lining presses in under it and flows round its exact shape where it actually lands:
    /// the lining is one height field, pushed down by the crystal's own real faces as it sinks, so the impression always fits. With every new
    /// crystal the space is a little larger. A ripple of light runs from the new one through the others.
    /// A set of its own far below the level (as Panther's aboard cuts); the main camera goes there for the look.
    /// </summary>
    public class SatchelInside : MonoBehaviour
    {
        public static readonly Vector3 At = new Vector3(0f, -2600f, 0f);
        const float Step = 0.005f; const int N = 209; const float Half = Step * (N - 1) * 0.5f, Sink = 0.026f;
        class Body { public int Rec; public Transform T; public Light L; public Vector3[] Pn; public float[] Ph; public float Round; public Vector3 P; public Quaternion Q; public float RestY; }
        readonly List<Body> _in = new List<Body>(); Material _lining, _crystal; Mesh _mesh; Transform _room, _skirt; readonly Transform[] _ring = new Transform[2]; Light _key;
        readonly float[] _h = new float[N * N], _b0 = new float[N * N]; readonly Vector3[] _v = new Vector3[N * N], _n = new Vector3[N * N];
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        static IEnumerator Sh(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }

        /// <summary>-pocketcount n (check runs started at a checkpoint): this crystal is her n-th.</summary>
        static readonly int TestCount = Count0();
        static int Count0() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-pocketcount"); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int n) ? n : 0; }
        // ---- the checks
        static int _looks, _fitBad; static float _worstOff, _worstGap, _lastFloor; static int _lastCount; static bool _shrank; static readonly List<string> _sizes = new List<string>();
        public static bool Any => _looks > 0;
        public static string Summary() => $"IMPRESSION FIT (QF73 2) SUMMARY: {_looks} look(s), worst offset crystal vs its impression {_worstOff * 1000f:0.0} mm, worst gap of the pressed lining to the crystal's faces {_worstGap * 1000f:0.0} mm; the space: {string.Join(", ", _sizes)}{(_shrank ? " (did NOT grow)" : " (larger each time)")} - {(_fitBad == 0 && !_shrank ? "PASS" : "FAIL")}";

        public static SatchelInside Make()
        {
            var go = new GameObject("SatchelInside"); go.transform.position = At;
            var s = go.AddComponent<SatchelInside>(); s.Build(); go.SetActive(false); return s;
        }
        static Material M(string n, float g, float sm, float emit = 0f)
        {
            var m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g)); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            if (emit > 0f) { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * emit); }
            return m;
        }
        GameObject Piece(string n, Mesh m, Material mat) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g; }

        /// <summary>The space for n crystals: its floor's radius (m). It grows a little with each.</summary>
        public static float Floor(int n) => 0.22f + 0.037f * Mathf.Max(0, n - 1);
        static float WallH(int n) => 0.17f + 0.016f * Mathf.Max(0, n - 1);
        static Vector2 Place(int k)
        {
            if (k == 0) return Vector2.zero;
            float a = (18f + (k - 1) * 60f) * Mathf.Deg2Rad, r = 0.196f + 0.008f * ((k * 2) % 3);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        static Vector2 Centre(int n) { var lo = new Vector2(9, 9); var hi = -lo; for (int k = 0; k < Mathf.Min(7, n); k++) { var p = Place(k); lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } return (lo + hi) * 0.5f; }

        void Build()
        {
            _lining = M("PocketInside_lining", 0.21f, 0.18f, 0.035f); _crystal = M("PocketInside_crystal", 0.5f, 0.85f);
            var wall = M("PocketInside_wall", 0.19f, 0.35f, 0.11f);
            _room = Piece("Space", Walls(48), wall).transform;
            _skirt = Piece("SpaceOuter", Skirt(48), M("PocketInside_cloth", 0.05f, 0.1f)).transform;
            for (int k = 0; k < 2; k++) _ring[k] = Piece("SpaceLight" + k, Markers.RingMesh(0.985f, 1f, 0f), Markers.Additive(0.5f - 0.2f * k)).transform;
            _mesh = new Mesh { name = "PocketInside_Lining" }; _mesh.MarkDynamic();
            var t = new List<int>((N - 1) * (N - 1) * 6);
            for (int i = 0; i < N - 1; i++) for (int j = 0; j < N - 1; j++) { int a = i * N + j, b = a + 1, c = a + N, d = c + 1; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { _v[i * N + j] = new Vector3(i * Step - Half, 0f, j * Step - Half); _n[i * N + j] = Vector3.up; }
            _mesh.vertices = _v; _mesh.SetTriangles(t, 0); _mesh.normals = _n; _mesh.bounds = new Bounds(Vector3.zero, new Vector3(Half * 2f, 0.3f, Half * 2f));
            Piece("Lining", _mesh, _lining);
            _key = new GameObject("Key").AddComponent<Light>(); _key.transform.SetParent(transform, false); _key.transform.localPosition = new Vector3(-0.42f, 0.75f, -0.35f); _key.transform.LookAt(transform.position);
            _key.type = LightType.Spot; _key.spotAngle = 75f; _key.range = 3f; _key.intensity = 0.9f; _key.color = Color.white; _key.shadows = LightShadows.Soft;
        }
        /// <summary>The soft wall, 48 strips leaning out (floor radius 1, height 1), inner faces only.</summary>
        static Mesh Walls(int n)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var nr = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2f / n, a1 = (k + 1) * Mathf.PI * 2f / n; var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                var q0 = p0; var q1 = p1; var q2 = p1 * 1.3f + Vector3.up; var q3 = p0 * 1.3f + Vector3.up; q0.y = q1.y = -0.2f;
                var nn = Vector3.Cross(q1 - q0, q3 - q0).normalized; var mid = (q0 + q2) * 0.5f; if (Vector3.Dot(nn, new Vector3(0f, 0.5f, 0f) - mid) < 0f) nn = -nn;
                int b = v.Count; v.Add(q0); v.Add(q1); v.Add(q2); v.Add(q3); for (int i = 0; i < 4; i++) nr.Add(nn);
                if (Vector3.Dot(Vector3.Cross(q1 - q0, q2 - q0), nn) > 0f) { t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); } else { t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2); }
            }
            var m = new Mesh { name = "PocketInside_Space" }; m.SetVertices(v); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>The dark cloth round the space's rim (inner radius 1.25 .. 7, facing up): what is beyond it is only dark cloth.</summary>
        static Mesh Skirt(int n)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var nr = new List<Vector3>();
            for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * 1.25f); v.Add(d * 7f); nr.Add(Vector3.up); nr.Add(Vector3.up); }
            for (int k = 0; k < n; k++) { int q = k * 2; t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q + 1); t.Add(q + 2); t.Add(q + 3); }
            var m = new Mesh { name = "PocketInside_Cloth" }; m.SetVertices(v); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------------------------------------ the crystals and what they press
        Body MakeBody(int rec, int k)
        {
            var r = RecordSet.All[rec]; var mesh = r.Name == "cube" ? RecordSet.Cube(RuneSizes.R) : r.Mesh(r.Name == "sphere" ? RuneSizes.SphereR : RuneSizes.R);
            var b = new Body { Rec = rec }; var g = Piece("Crystal_" + r.Name, mesh, _crystal); b.T = g.transform; var p = Place(k);
            if (r.Name == "sphere") { b.Round = mesh.bounds.extents.x; b.Q = Quaternion.identity; b.RestY = b.Round - Sink; }
            else
            {
                // its real faces (merged by direction, with their areas); it lies on one of its largest
                var v = mesh.vertices; var tr = mesh.triangles; var pn = new List<Vector3>(); var ph = new List<float>(); var ar = new List<float>();
                for (int i = 0; i + 2 < tr.Length; i += 3)
                {
                    var c = Vector3.Cross(v[tr[i + 1]] - v[tr[i]], v[tr[i + 2]] - v[tr[i]]); float a = c.magnitude; if (a < 1e-10f) continue; var n = c / a; float h = Vector3.Dot(n, v[tr[i]]); if (h < 0f) { n = -n; h = -h; }
                    int f = -1; for (int q = 0; q < pn.Count; q++) if (Vector3.Dot(pn[q], n) > 0.999f && Mathf.Abs(ph[q] - h) < 5e-4f) { f = q; break; }
                    if (f < 0) { pn.Add(n); ph.Add(h); ar.Add(a); } else ar[f] += a;
                }
                int best = 0; for (int q = 1; q < pn.Count; q++) if (ar[q] > ar[best] * 1.02f) best = q;
                b.Q = Quaternion.AngleAxis(rec * 37f + 12f, Vector3.up) * Quaternion.FromToRotation(pn[best], Vector3.down); b.RestY = ph[best] - Sink;
                b.Pn = new Vector3[pn.Count]; b.Ph = ph.ToArray(); for (int q = 0; q < pn.Count; q++) b.Pn[q] = b.Q * pn[q];
            }
            b.P = new Vector3(p.x, b.RestY, p.y); b.T.localPosition = b.P; b.T.localRotation = b.Q;
            var l = new GameObject("Light_" + r.Name).AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = new Vector3(p.x, 0.32f, p.y); l.type = LightType.Point; l.range = 0.5f; l.intensity = 0f; l.color = Color.white; l.shadows = LightShadows.None; b.L = l;
            return b;
        }
        /// <summary>The height of the crystal's underside over (x, z) with its centre at c; rises steeply just outside its outline.</summary>
        static bool _in0;                                   // (the last Under: straight over the crystal, not beside its outline)
        static float Under(Body b, Vector3 c, float x, float z)
        {
            float dx = x - c.x, dz = z - c.z;
            if (b.Round > 0f) { float q = b.Round * b.Round - dx * dx - dz * dz; _in0 = q > 0f; return q > 0f ? c.y - Mathf.Sqrt(q) : c.y + (Mathf.Sqrt(dx * dx + dz * dz) - b.Round) * 8f; }
            float lo = -9f, hi = 9f, e = 0f;
            for (int i = 0; i < b.Pn.Length; i++)
            {
                var n = b.Pn[i]; float s = b.Ph[i] - n.x * dx - n.z * dz;
                if (n.y < -0.02f) lo = Mathf.Max(lo, s / n.y); else if (n.y > 0.02f) hi = Mathf.Min(hi, s / n.y); else if (s < 0f) e = Mathf.Max(e, -s);
            }
            _in0 = lo <= hi && e <= 0f; return c.y + lo + Mathf.Max(0f, lo - hi) + e * 8f;
        }
        void Base(float floor, Vector3 mid)
        {
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    float x = i * Step - Half, z = j * Step - Half; float d = Mathf.Sqrt((x - mid.x) * (x - mid.x) + (z - mid.z) * (z - mid.z)) / floor;
                    float quilt = 0.0022f * (Mathf.Abs(Mathf.Sin(x * 34f + z * 34f)) + Mathf.Abs(Mathf.Sin(x * 34f - z * 34f)));
                    float up = Mathf.Clamp01((d - 0.72f) / 0.5f); _b0[i * N + j] = quilt + 0.07f * up * up;
                }
        }
        /// <summary>The lining for the crystals as they lie now: pushed down to each one's underside, risen a little round it.</summary>
        void Press()
        {
            Array.Copy(_b0, _h, _h.Length);
            foreach (var b in _in)
            {
                var c = b.T.localPosition; float rad = RuneSizes.R * 1.75f; if (c.y - RuneSizes.R * 1.2f > 0.03f) continue;
                int i0 = Mathf.Clamp(Mathf.FloorToInt((c.x - rad + Half) / Step), 0, N - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((c.x + rad + Half) / Step), 0, N - 1), j0 = Mathf.Clamp(Mathf.FloorToInt((c.z - rad + Half) / Step), 0, N - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((c.z + rad + Half) / Step), 0, N - 1);
                float depth = Mathf.Clamp01((b.RestY + Sink - c.y) / Sink);
                for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
                    {
                        int q = i * N + j; float u = Under(b, c, i * Step - Half, j * Step - Half);
                        float g = Mathf.Max(0f, u - _b0[q]), lip = 0.009f * depth * Mathf.Exp(-(g * g) / (0.12f * 0.12f));      // the cloth pushed aside stands up round it
                        _h[q] = Mathf.Min(Mathf.Max(_h[q], Mathf.Min(_h[q], _b0[q]) + lip), u);
                    }
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    int q = i * N + j; _v[q].y = _h[q];
                    float hx = _h[Mathf.Min(N - 1, i + 1) * N + j] - _h[Mathf.Max(0, i - 1) * N + j], hz = _h[i * N + Mathf.Min(N - 1, j + 1)] - _h[i * N + Mathf.Max(0, j - 1)];
                    _n[q] = new Vector3(-hx, 2f * Step, -hz).normalized;
                }
            _mesh.vertices = _v; _mesh.normals = _n;
        }
        /// <summary>Measured on the lining as drawn against the crystal's own mesh: how far the pressed hollow's middle is from the crystal's, and the
        /// gap between the pressed lining and the crystal's faces.</summary>
        void Fit(Body b, out float off, out float gap, out int pts)
        {
            var mf = b.T.GetComponent<MeshFilter>(); var s = b.Round > 0f ? new HandHold.Surface(b.T, b.Round) : new HandHold.Surface(b.T, mf.sharedMesh);
            var sum = Vector3.zero; pts = 0; gap = 0f; var c = b.T.localPosition;
            for (int q = 0; q < _v.Length; q++)
            {
                if (_v[q].y > _b0[q] - 0.012f || new Vector2(_v[q].x - c.x, _v[q].z - c.z).magnitude > RuneSizes.R * 1.3f) continue;
                Under(b, c, _v[q].x, _v[q].z); if (!_in0) continue;                 // (the cloth standing up beside it is not its impression)
                sum += _v[q]; pts++; gap = Mathf.Max(gap, Mathf.Abs(s.Dist(transform.TransformPoint(_v[q]))));
            }
            off = pts > 0 ? new Vector2(sum.x / pts - c.x, sum.z / pts - c.z).magnitude : 9f;
        }

        Vector3 _mid; float _f;
        void Space(float n)                                 // n eased between whole counts as it grows
        {
            int a = Mathf.Max(1, Mathf.FloorToInt(n)), b = a + 1; float u = Mathf.Max(0f, n - a);
            _f = n < 1f ? Floor(1) * Mathf.Lerp(0.82f, 1f, n) : Mathf.Lerp(Floor(a), Floor(b), u); float h = n < 1f ? WallH(1) * Mathf.Lerp(0.85f, 1f, n) : Mathf.Lerp(WallH(a), WallH(b), u);
            var c = Vector2.Lerp(Centre(a), Centre(b), u); if (n <= 1f) c = Centre(1); _mid = new Vector3(c.x, 0f, c.y);
            _room.localPosition = _mid; _room.localScale = new Vector3(_f, h, _f);
            _skirt.localPosition = _mid + Vector3.up * (h * 0.97f); _skirt.localScale = new Vector3(_f, 1f, _f);
            for (int k = 0; k < 2; k++) { float y = 0.5f + 0.35f * k, rr = _f * Mathf.Lerp(1f, 1.3f, (h * y + 0.2f * h) / (1.2f * h)) * 0.985f; _ring[k].localPosition = _mid + Vector3.up * (h * y); _ring[k].localScale = new Vector3(rr, 1f, rr); }
        }

        /// <summary>The close-up: the crystals she has lying in the lining; the new one (index) comes down, its impression forms under it as it
        /// settles and the space grows a little; a ripple of light through the others. ~3 s.</summary>
        public IEnumerator Play(int index, string prefix)
        {
            foreach (var b in _in) { if (b.T != null) Destroy(b.T.gameObject); if (b.L != null) Destroy(b.L.gameObject); }
            _in.Clear();
            for (int i = 0; i < 7; i++) { if (i == index) continue; bool has = false; if (TestCount > 0) has = _in.Count < TestCount - 1; else try { has = RecordSet.All[i].Has(); } catch { } if (has) _in.Add(MakeBody(i, _in.Count)); }
            int before = _in.Count, n = before + 1; var neu = MakeBody(index, before); _in.Add(neu); string nm = RecordSet.All[index].Name;
            const float drop = 0.30f; neu.T.localPosition = neu.P + Vector3.up * drop;

            var main = Camera.main;
            Vector3 camPos0 = main != null ? main.transform.position : Vector3.zero; Quaternion camRot0 = main != null ? main.transform.rotation : Quaternion.identity; float fov0 = main != null ? main.fieldOfView : 50f, clip0 = main != null ? main.nearClipPlane : 0.1f;
            var atmo = FindAnyObjectByType<Atmosphere>(); float d0 = 0f, m0 = 0f, g0 = 0f, v0 = 0f;
            if (atmo != null) { d0 = atmo.DistanceDensity; m0 = atmo.MaxFog; g0 = atmo.GroundDensity; v0 = atmo.ValleyDensity; atmo.DistanceDensity = d0 * 0.02f; atmo.MaxFog = m0 * 0.1f; atmo.GroundDensity = 0f; atmo.ValleyDensity = 0f; }   // (the valley fog grows without end 2.6 km down)
            gameObject.SetActive(true);
            var cc = main != null ? main.GetComponent<ChapterCamera>() : null; bool ccWas = cc != null && cc.enabled; if (cc != null) cc.enabled = false;
            var sc = main != null ? main.GetComponent<SaucerCamera>() : null; bool scWas = sc != null && sc.enabled; if (sc != null) sc.enabled = false;
            void Cam(float k)
            {
                if (main == null) return;
                float f = 0.40f + 1.28f * _f, e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k)); var look = transform.position + _mid + new Vector3(0f, 0.03f, 0f);
                main.transform.position = look + Vector3.Lerp(new Vector3(0.05f, 0.80f, -0.52f), new Vector3(0.08f, 0.64f, -0.46f), e) * f;
                main.transform.rotation = Quaternion.LookRotation(look - main.transform.position, Vector3.up); main.fieldOfView = 42f; main.nearClipPlane = 0.05f;
            }
            foreach (var b in _in) b.L.intensity = b == neu ? 0.05f : 0.035f;
            Space(before); Base(_f, _mid); Press(); Cam(0f); float floorBefore = _f;
            AudioKit.Play("energy_point", null, 0.45f);
            // first only the space as it is: nothing there for the new one yet
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Cam(t); yield return null; }
            ImageGate.ExpectPoint(transform.TransformPoint(before > 0 ? _in[0].P : _mid), "the space in her pocket before the new crystal", 0f, prefix + "_c1");
            yield return Sh(prefix + "_c1_insert_before_nothing_waiting");
            // it comes down, touches, and sinks in: the lining gives way under it while the space grows
            float touch = neu.P.y + Sink + 0.004f; var at = neu.P; bool shot = false; const float T = 1.5f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / T)
            {
                at.y = t < 0.45f ? Mathf.Lerp(neu.P.y + drop, touch, Mathf.SmoothStep(0f, 1f, t / 0.45f)) : Mathf.Lerp(touch, neu.P.y, Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f));
                neu.T.localPosition = at; float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.3f) / 0.7f)); Space(before + g); Base(_f, _mid); Press();
                neu.L.intensity = 0.05f + 0.05f * g; Cam(0.35f + 0.4f * t);
                if (!shot && t > 0.7f) { shot = true; ImageGate.Expect(neu.T, $"the {nm} pressing its impression into the lining", 0f, prefix + "_c2"); yield return Sh(prefix + "_c2_insert_the_lining_presses_in"); }
                yield return null;
            }
            neu.T.localPosition = neu.P; Space(n); Base(_f, _mid); Press();
            _looks++; float worstOff = 0f, worstGap = 0f; string each = "";
            foreach (var b in _in) { Fit(b, out float off, out float gap, out int pts); worstOff = Mathf.Max(worstOff, off); worstGap = Mathf.Max(worstGap, gap); each += $" {RecordSet.All[b.Rec].Name} {off * 1000f:0.0} mm ({pts} pts)"; }
            bool ok = worstOff < 0.004f && worstGap < 0.004f; if (!ok) _fitBad++; _worstOff = Mathf.Max(_worstOff, worstOff); _worstGap = Mathf.Max(_worstGap, worstGap);
            if (n > _lastCount && _lastCount > 0 && _f <= _lastFloor) _shrank = true;
            if (_f <= floorBefore) _shrank = true;
            _lastFloor = _f; _lastCount = n; _sizes.Add($"{n} crystal(s) {_f * 200f:0} cm");
            Log($"IMPRESSION FIT (QF73 2) the {nm} ({n} now): crystal vs its impression{each}; pressed lining to the crystals' faces at most {worstGap * 1000f:0.0} mm - {(ok ? "PASS" : "FAIL")}; the space {floorBefore * 200f:0} -> {_f * 200f:0} cm across (grew as it settled); no slot, no outline for any other");
            // the ripple: each crystal glows in turn, from the new one outward
            var order = new List<Body>(_in); order.Sort((a, b) => (a.P - neu.P).sqrMagnitude.CompareTo((b.P - neu.P).sqrMagnitude)); bool s3 = false;
            float dur = 1.0f + 0.12f * n;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                for (int k = 0; k < order.Count; k++) { float ph = t - k * 0.15f; float pulse = ph > 0f ? Mathf.Exp(-ph * 4f) * Mathf.Clamp01(ph * 12f) : 0f; order[k].L.intensity = 0.035f + 0.15f * pulse; }
                Cam(0.75f + 0.25f * t / dur);
                if (!s3 && t > 0.45f) { s3 = true; ImageGate.Expect(neu.T, $"the {nm} in its impression beside {before} other(s)", 0f, prefix + "_c3"); yield return Sh(prefix + $"_c3_insert_settled_{n}_in_her_pocket"); }
                yield return null;
            }
            gameObject.SetActive(false);
            if (main != null) { main.transform.SetPositionAndRotation(camPos0, camRot0); main.fieldOfView = fov0; main.nearClipPlane = clip0; }
            if (cc != null) cc.enabled = ccWas;
            if (sc != null) sc.enabled = scWas;
            if (atmo != null) { atmo.DistanceDensity = d0; atmo.MaxFog = m0; atmo.GroundDensity = g0; atmo.ValleyDensity = v0; }
        }
    }
}
