using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (10): a cat measured on its DRAWN body (the baked mesh, its vertices sorted by their real bone weights: face, ears, tail,
    /// paws) - Duchess. Her mesh is imported readable for this.
    ///  - once, standing: her paws are put exactly on the floor (the model's own height);
    ///  - walking: a paw that is moving back under her is planted on the floor (the walk clip leaves her front paws 10-16 mm up while
    ///    they carry her), so only lifted paws are in the air;
    ///  - <see cref="Tuck"/>: the tail wrapped round her side close to the floor (sitting: it would run straight back through a wall);
    ///  - check runs: paws against what is drawn under them (PAW CONTACT), the face against a rim, her lowest point in a leap.
    /// </summary>
    [DefaultExecutionOrder(215)]
    public class CatDrawnBody : MonoBehaviour
    {
        public CatFolk Folk;
        /// <summary>The tail wrapped round her side (0..1, eased).</summary>
        public float Tuck;
        /// <summary>Check runs: sample the paws against the drawn floor (while she walks / stands in a scene).</summary>
        public bool WatchPaws; public string Where = "";
        public bool Ready { get; private set; }

        SkinnedMeshRenderer _smr; Mesh _bake; readonly List<Vector3> _v = new List<Vector3>();
        readonly List<int> _face = new List<int>(), _ears = new List<int>(), _tailV = new List<int>(); readonly List<int>[] _paw = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        static readonly string[] Feet = { "FL", "FR", "HL", "HR" };
        readonly Transform[] _u = new Transform[4], _l = new Transform[4], _f = new Transform[4]; readonly List<Transform> _tail = new List<Transform>();
        readonly float[] _rest = new float[4], _plant = new float[4], _lastZ = new float[4]; readonly bool[] _have = new bool[4];
        int _frames; bool _calibrated; float _tuck, _next;

        void Start()
        {
            if (Folk == null) Folk = GetComponent<CatFolk>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                for (int i = 0; i < 4; i++) { if (t.name == Feet[i] + "_upper") _u[i] = t; else if (t.name == Feet[i] + "_lower") _l[i] = t; else if (t.name == Feet[i] + "_foot") _f[i] = t; }
                if (t.name.StartsWith("tail")) _tail.Add(t);
            }
            _tail.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh != null && (_smr == null || s.sharedMesh.vertexCount > _smr.sharedMesh.vertexCount)) _smr = s;
            if (_smr == null || !_smr.sharedMesh.isReadable) { Log("CAT BODY (QF46 10): her mesh is not readable - not measured (FAIL)"); return; }
            var w = _smr.sharedMesh.boneWeights; var b = _smr.bones; _bake = new Mesh { name = "CatBaked" };
            for (int i = 0; i < w.Length; i++)
            {
                float face = 0f, ear = 0f, tail = 0f; var foot = new float[4];
                void Add(int bi, float k)
                {
                    if (k <= 0f || bi < 0 || bi >= b.Length || b[bi] == null) return; var n = b[bi].name;
                    if (n == "head") face += k; else if (n == "earL" || n == "earR") { ear += k; face += k; } else if (n.StartsWith("tail")) tail += k;
                    for (int q = 0; q < 4; q++) if (n == Feet[q] + "_foot") foot[q] += k;
                }
                Add(w[i].boneIndex0, w[i].weight0); Add(w[i].boneIndex1, w[i].weight1); Add(w[i].boneIndex2, w[i].weight2); Add(w[i].boneIndex3, w[i].weight3);
                if (face > 0.6f) _face.Add(i); if (ear > 0.5f) _ears.Add(i); if (tail > 0.5f) _tailV.Add(i);
                for (int q = 0; q < 4; q++) if (foot[q] > 0.5f) _paw[q].Add(i);
            }
            Ready = _face.Count > 20 && _tailV.Count > 20 && _paw[0].Count > 4;
            Log($"CAT BODY (QF46 10): {name}'s drawn body sorted by bone weights - face {_face.Count}, ears {_ears.Count}, tail {_tailV.Count}, paws {_paw[0].Count} / {_paw[1].Count} / {_paw[2].Count} / {_paw[3].Count} vertices{(Ready ? "" : " - FAIL")}");
        }

        /// <summary>Her body as it is drawn now, in the world.</summary>
        bool Bake()
        {
            if (!Ready || _smr == null) return false;
            _smr.BakeMesh(_bake, true); _bake.GetVertices(_v);
            var m = Matrix4x4.TRS(_smr.transform.position, _smr.transform.rotation, Vector3.one);
            for (int i = 0; i < _v.Count; i++) _v[i] = m.MultiplyPoint3x4(_v[i]);
            return true;
        }
        float PawLow(int q, out Vector3 at)
        {
            at = Vector3.zero; float y = float.MaxValue;
            foreach (int i in _paw[q]) if (_v[i].y < y) { y = _v[i].y; at = _v[i]; }
            return y;
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            bool free = Folk != null && (Folk.Pose == null || Folk.Pose.Ride < 0.01f) && !Folk.Leaping;
            if (!_calibrated && Ready && free && Folk.State == "idle" && !Folk.Busy && ++_frames > 25) Calibrate();
            if (_calibrated) PlantPaws(dt, free && Folk.State == "walk" && Folk.Busy);
            _tuck = Mathf.MoveTowards(_tuck, Tuck, dt / 0.6f);
            if (_tuck > 0.001f) TuckTail(Mathf.SmoothStep(0f, 1f, _tuck));
            if (DemoBoot.CaptureDir != null && WatchPaws && free && (Folk.State == "walk" || Folk.State == "idle") && Time.time > _next) { _next = Time.time + 0.12f; SamplePaws(); }
        }

        /// <summary>Standing: the lowest point of her paws on her root's height (what she is placed and walks on).</summary>
        void Calibrate()
        {
            _calibrated = true; if (!Bake()) return;
            float low = float.MaxValue; for (int q = 0; q < 4; q++) low = Mathf.Min(low, PawLow(q, out _));
            float off = low - transform.position.y;
            if (Folk.Anim != null && Folk.Anim.transform != transform && Mathf.Abs(off) > 0.002f && Mathf.Abs(off) < 0.15f) Folk.Anim.transform.position += Vector3.down * off;
            for (int q = 0; q < 4; q++) _rest[q] = _f[q] != null ? _f[q].position.y - PawLow(q, out _) : 0.04f;
            Log($"PAW CONTACT (QF46 10) {name}: standing, the model put her lowest paw {off * 100f:0.0} cm over her root{(Mathf.Abs(off) > 0.002f ? " - moved onto it" : "")}");
        }

        void PlantPaws(float dt, bool walking)
        {
            for (int q = 0; q < 4; q++)
            {
                if (_u[q] == null || _l[q] == null || _f[q] == null) continue;
                float z = transform.InverseTransformPoint(_f[q].position).z * transform.lossyScale.x;
                // the paw carrying her = the one going back under her body
                bool carry = walking && _have[q] && (z - _lastZ[q]) / dt < -0.03f; _lastZ[q] = z; _have[q] = walking;
                _plant[q] = Mathf.MoveTowards(_plant[q], carry ? 1f : 0f, dt * 12f);
                if (_plant[q] < 0.01f) continue;
                var p = _f[q].position; float want = transform.position.y + _rest[q]; if (p.y <= want) continue;
                // never more than 3 cm: it closes the clip's hover, it does not walk for her
                p.y = Mathf.Max(want, p.y - 0.03f * transform.lossyScale.x); Leg(q, Vector3.Lerp(_f[q].position, p, _plant[q]));
            }
        }
        void Leg(int q, Vector3 target)
        {
            Transform u = _u[q], l = _l[q], f = _f[q]; var fr = f.rotation;
            Vector3 a = u.position, b = l.position, c = f.position; float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            var at = target - a; float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f); var dir = at.normalized;
            var n = Vector3.Cross(c - a, b - a); if (n.sqrMagnitude < 1e-10f) n = transform.right; n.Normalize();
            float ang = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f)) * Mathf.Rad2Deg;
            var k1 = a + Quaternion.AngleAxis(ang, n) * dir * l1; var k2 = a + Quaternion.AngleAxis(-ang, n) * dir * l1;
            var knee = (k1 - b).sqrMagnitude < (k2 - b).sqrMagnitude ? k1 : k2;
            u.rotation = Quaternion.FromToRotation(b - a, knee - a) * u.rotation;
            l.rotation = Quaternion.FromToRotation(f.position - l.position, target - l.position) * l.rotation;
            f.rotation = fr;
        }
        void TuckTail(float w)
        {
            // an arc on the floor: straight back first, then round her right side toward the front (tried in Blender on her sit)
            var back = -transform.forward; var right = transform.right;
            for (int i = 0; i < _tail.Count; i++)
            {
                var t = _tail[i]; if (t == null || t.childCount == 0 && i == 0) continue;
                var child = i + 1 < _tail.Count ? _tail[i + 1] : t.childCount > 0 ? t.GetChild(0) : null; if (child == null) continue;
                var cur = child.position - t.position; if (cur.sqrMagnitude < 1e-8f) continue;
                float a = (20f + 32f * i) * Mathf.Deg2Rad; var want = (back * Mathf.Cos(a) + right * Mathf.Sin(a) + Vector3.up * (i > 0 ? 0.10f : 0.05f)).normalized;
                t.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur.normalized, want), w) * t.rotation;
            }
        }

        // ------------------------------------------------------------------------------------------ check runs
        int _n, _bad, _slideN; float _worst, _sum, _slideSum, _slideWorst; string _worstAt = "-";
        readonly Vector3[] _lastPaw = new Vector3[4]; readonly bool[] _down = new bool[4]; float _lastT = -1f;
        static float Floor(Vector3 p, Transform self)
        {
            var near = DrawnMesh.Near(new Bounds(p, new Vector3(0.3f, 1.6f, 0.3f)), self);
            near.RemoveAll(r => r.name.StartsWith("Paper"));
            return DrawnMesh.Ray(near, p + Vector3.up * 0.22f, Vector3.down, 1.5f, out float d, out _) ? p.y + 0.22f - d : float.NaN;
        }
        void SamplePaws()
        {
            if (!Bake()) return;
            float best = float.MaxValue; float dt = _lastT > 0f ? Time.time - _lastT : 0f; _lastT = Time.time;
            for (int q = 0; q < 4; q++)
            {
                float y = PawLow(q, out var at); float fl = Floor(at, transform); if (float.IsNaN(fl)) { _down[q] = false; continue; }
                float gap = y - fl; if (Mathf.Abs(gap) < Mathf.Abs(best)) best = gap;
                // a paw that stays down between two samples must not travel
                bool down = gap < 0.012f; var fp = _f[q] != null ? _f[q].position : at; fp.y = 0f;
                if (down && _down[q] && dt > 0f && dt < 0.3f && Folk.State == "walk") { float v = (fp - _lastPaw[q]).magnitude / dt; _slideN++; _slideSum += v; _slideWorst = Mathf.Max(_slideWorst, v); }
                _down[q] = down; _lastPaw[q] = fp;
            }
            if (best == float.MaxValue) return;
            _n++; _sum += best; if (Mathf.Abs(best) > Mathf.Abs(_worst)) { _worst = best; _worstAt = $"{Folk.State} at {transform.position:0.00}"; }
            if (Mathf.Abs(best) > 0.02f) _bad++;
        }
        /// <summary>The paws against the drawn floor since the last report (the nearest paw of each sample; over 2 cm = a fail).</summary>
        public void ReportPaws()
        {
            if (_n > 0) Log($"PAW CONTACT (QF46 10) {name} {Where}: {_n} samples, her nearest paw {_sum / _n * 100f:0.0} cm from the drawn surface on average, worst {_worst * 100f:0.0} cm ({_worstAt}); over 2 cm in {_bad} (must be 0); planted paws slide {(_slideN > 0 ? _slideSum / _slideN : 0f):0.00} m/s on average, worst {_slideWorst:0.00} - {(_bad == 0 ? "PASS" : "FAIL")}");
            else if (DemoBoot.CaptureDir != null) Log($"PAW CONTACT (QF46 10) {name} {Where}: no samples - FAIL");
            _n = _bad = _slideN = 0; _worst = _sum = _slideSum = _slideWorst = 0f; _worstAt = "-"; _lastT = -1f;
        }
        /// <summary>Her drawn face: the tip of the ears, the muzzle (its foremost point), the chin; the highest point of the tail.</summary>
        public bool Face(out float ears, out float muzzle, out float chin, out float tail, out float back)
        {
            ears = muzzle = tail = back = float.MinValue; chin = float.MaxValue; if (!Bake()) return false;
            float fore = float.MinValue; var ys = new List<float>();
            foreach (int i in _face) { float a = Vector3.Dot(_v[i] - transform.position, transform.forward); if (a > fore) { fore = a; muzzle = _v[i].y; } ears = Mathf.Max(ears, _v[i].y); }
            // the chin: the lowest of the face's front half
            foreach (int i in _face) if (Vector3.Dot(_v[i] - transform.position, transform.forward) > fore - 0.06f * transform.lossyScale.x) ys.Add(_v[i].y);
            ys.Sort(); if (ys.Count > 0) chin = ys[Mathf.Min(ys.Count - 1, ys.Count / 50)];
            foreach (int i in _tailV) tail = Mathf.Max(tail, _v[i].y);
            var head = new HashSet<int>(_face); var tl = new HashSet<int>(_tailV);
            for (int i = 0; i < _v.Count; i++) if (!head.Contains(i) && !tl.Contains(i)) back = Mathf.Max(back, _v[i].y);
            return true;
        }
        /// <summary>Her lowest drawn point inside a thin upright slab (a rim she is jumping over): true when part of her is over it.</summary>
        public bool LowestOver(Vector3 centre, Vector3 half, out float y)
        {
            y = float.MaxValue; if (!Bake()) return false;
            foreach (var p in _v) if (Mathf.Abs(p.x - centre.x) < half.x && Mathf.Abs(p.z - centre.z) < half.z) y = Mathf.Min(y, p.y);
            return y < float.MaxValue;
        }
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
    }
}
