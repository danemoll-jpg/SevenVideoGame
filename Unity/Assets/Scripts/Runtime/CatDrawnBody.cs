using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (10): a cat measured on its DRAWN body (the baked mesh, its vertices sorted by their real bone weights: face, ears, tail,
    /// paws) - Duchess. Her mesh is imported readable for this.
    ///  - once, standing: her paws are put exactly on the floor (the model's own height);
    ///  - walking / turning: her paws step by themselves, in time with the walk clip (<see cref="Gait"/>). The clip cannot be matched to
    ///    the ground by its speed alone: a carrying paw goes back at 0.05 - 0.5 m/s within one step (0.28 m/s of slide on average at
    ///    the best single speed), her front paws hover while they carry her and drag along the floor while they swing forward. So
    ///    each paw now stays exactly where it was set down while it carries her, then is lifted and set down ahead;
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
        readonly List<int> _face = new List<int>(), _mask = new List<int>(), _neckV = new List<int>(), _ears = new List<int>(), _tailV = new List<int>(); readonly List<int>[] _paw = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        static readonly string[] Feet = { "FL", "FR", "HL", "HR" };
        readonly Transform[] _u = new Transform[4], _l = new Transform[4], _f = new Transform[4]; readonly List<Transform> _tail = new List<Transform>();
        readonly float[] _rest = new float[4], _swing = new float[4]; readonly Vector3[] _home = new Vector3[4], _shown = new Vector3[4], _lock = new Vector3[4], _off = new Vector3[4]; readonly Quaternion[] _restRot = new Quaternion[4]; readonly bool[] _carry = new bool[4];
        bool _gait, _known; float _exit = 1f, _drop, _k, _modelY; Vector3 _lastRoot; float _lastYaw, _turnRate, _lead, _rate = 1f, _lastPhase;
        int _frames; bool _calibrated; float _tuck;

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
                float face = 0f, ear = 0f, tail = 0f, neck = 0f; var foot = new float[4];
                void Add(int bi, float k)
                {
                    if (k <= 0f || bi < 0 || bi >= b.Length || b[bi] == null) return; var n = b[bi].name;
                    if (n == "head") face += k; else if (n == "earL" || n == "earR") { ear += k; face += k; } else if (n.StartsWith("tail")) tail += k; else if (n == "neck") neck += k;
                    for (int q = 0; q < 4; q++) if (n == Feet[q] + "_foot") foot[q] += k;
                }
                Add(w[i].boneIndex0, w[i].weight0); Add(w[i].boneIndex1, w[i].weight1); Add(w[i].boneIndex2, w[i].weight2); Add(w[i].boneIndex3, w[i].weight3);
                if (face + neck > 0.2f) _neckV.Add(i);
                if (face > 0.2f) _mask.Add(i);
                if (face > 0.6f) _face.Add(i); if (ear > 0.5f) _ears.Add(i); if (tail > 0.5f) _tailV.Add(i);
                for (int q = 0; q < 4; q++) if (foot[q] > 0.5f) _paw[q].Add(i);
            }
            Ready = _face.Count > 20 && _tailV.Count > 20 && _paw[0].Count > 4;
            Log($"CAT BODY (QF46 10): {name}'s drawn body sorted by bone weights - face {_face.Count}, ears {_ears.Count}, tail {_tailV.Count}, paws {_paw[0].Count} / {_paw[1].Count} / {_paw[2].Count} / {_paw[3].Count} vertices{(Ready ? "" : " - FAIL")}");
        }

        /// <summary>Her body as it is drawn now, in the world. BakeMesh(useScale: true) gives the mesh at its ORIGINAL size (Unity's docs), so
        /// it needs the full matrix. Until build 3 it was placed with a scale of 1: every measure was of a cat 1 / 1.25 = 0.8 of her size
        /// (her chin, muzzle, ears and back all read 0.79 - 0.80 of Blender's, measured from her root). She was lifted 4 cm she did not
        /// need, and a paw that stood still "slid" at (1 - 0.8) x her speed = 0.084 m/s at 0.42 m/s (0.09 was logged).
        /// <see cref="BakeError"/> checks the placement against her bones.</summary>
        bool Bake()
        {
            if (!Ready || _smr == null) return false;
            _smr.BakeMesh(_bake, true); _bake.GetVertices(_v);
            var m = _smr.transform.localToWorldMatrix;
            for (int i = 0; i < _v.Count; i++) _v[i] = m.MultiplyPoint3x4(_v[i]);
            return true;
        }
        /// <summary>The baked body against her bones: a sample of vertices skinned by hand (bone x bind pose x vertex, all four weights), which
        /// does not depend on the bake or its scale. The average distance (m).</summary>
        float BakeError()
        {
            var sm = _smr.sharedMesh; var rest = sm.vertices; var w = sm.boneWeights; var bind = sm.bindposes; var b = _smr.bones; float sum = 0f; int n = 0;
            for (int i = 0; i < rest.Length && i < _v.Count; i += 41)
            {
                var p = Vector3.zero; bool ok = true;
                void Add(int k, float a) { if (a <= 0f) return; if (k < 0 || k >= b.Length || k >= bind.Length || b[k] == null) { ok = false; return; } p += b[k].localToWorldMatrix.MultiplyPoint3x4(bind[k].MultiplyPoint3x4(rest[i])) * a; }
                Add(w[i].boneIndex0, w[i].weight0); Add(w[i].boneIndex1, w[i].weight1); Add(w[i].boneIndex2, w[i].weight2); Add(w[i].boneIndex3, w[i].weight3);
                if (ok) { sum += (p - _v[i]).magnitude; n++; }
            }
            return n > 0 ? sum / n : float.MaxValue;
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
            if (_known) Gait(dt, free, free && Folk.State == "walk");
            _tuck = Mathf.MoveTowards(_tuck, Tuck, dt / 0.6f);
            if (_tuck > 0.001f) TuckTail(Mathf.SmoothStep(0f, 1f, _tuck));
            if (DemoBoot.CaptureDir != null && WatchPaws && free && (Folk.State == "walk" || Folk.State == "idle")) SamplePaws(dt); else _sampled = false;
        }

        /// <summary>Standing: the lowest point of her paws on her root's height (what she is placed and walks on).</summary>
        void Calibrate()
        {
            _calibrated = true; if (!Bake()) return;
            float low = float.MaxValue; for (int q = 0; q < 4; q++) low = Mathf.Min(low, PawLow(q, out _));
            float off = low - transform.position.y;
            if (Folk.Anim != null && Folk.Anim.transform != transform && Mathf.Abs(off) > 0.002f && Mathf.Abs(off) < 0.15f) Folk.Anim.transform.position += Vector3.down * off;
            if (!Bake()) return;                       // again: the model may just have been moved
            float err = BakeError();
            Log($"BAKE CHECK (QF46 10) {name}: her measured body is {err * 1000f:0.0} mm from where her bones put it on average (scale {_smr.transform.lossyScale.x:0.00}; must be < 10) - {(err < 0.01f ? "PASS" : "FAIL")}");
            for (int q = 0; q < 4; q++)
            {
                _rest[q] = _f[q] != null ? _f[q].position.y - PawLow(q, out _) : 0.04f; if (_f[q] == null) continue;
                _home[q] = transform.InverseTransformPoint(_f[q].position); _restRot[q] = Quaternion.Inverse(transform.rotation) * _f[q].rotation;
            }
            if (Folk.Anim != null) _modelY = Folk.Anim.transform.localPosition.y;
            _known = true;
            Log($"PAW CONTACT (QF46 10) {name}: standing, the model put her lowest paw {off * 100f:0.0} cm over her root{(Mathf.Abs(off) > 0.002f ? " - moved onto it" : "")}");
        }

        /// <summary>The length of one carry (m, for a cat of scale 1), the share of a step a paw carries her, how high a paw is lifted and how
        /// much lower she walks than she stands (so her legs reach: she stands with them nearly straight). Found in Blender on
        /// her rig: at these her legs never stretch past 0.97 of their length. Ground speed at clip speed 1 = Carry / Share = 0.194
        /// (CatFolk.StrideSpeed).</summary>
        public const float Carry = 0.136f, Share = 0.7f, Lift = 0.028f, Lower = 0.024f;
        /// <summary>When each paw is set down, in the walk clip's own phase (where it starts to go back): FL, FR, HL, HR.</summary>
        static readonly float[] SetDown = { 0f, 0.5f, 0.27f, 0.77f };

        void Gait(float dt, bool free, bool walking)
        {
            float sc = transform.lossyScale.x; var root = transform.position; float yaw = transform.eulerAngles.y;
            float speed = new Vector2(root.x - _lastRoot.x, root.z - _lastRoot.z).magnitude / dt; float turn = Mathf.DeltaAngle(_lastYaw, yaw) / dt; _turnRate = Mathf.Abs(turn); _lastRoot = root; _lastYaw = yaw;
            if (!free) { _gait = false; _exit = 1f; }                                                    // in the air / riding: her own clips
            if (speed > 4f || _turnRate > 900f) { _sampled = false; _lead = 0f; turn = 0f; _gait = false; _exit = 1f; }        // placed somewhere else: start afresh
            float phase = 0f; bool have = false;
            if (walking && Folk.Anim != null)
            {
                var st = Folk.Anim.GetCurrentAnimatorStateInfo(0); var nx = Folk.Anim.GetNextAnimatorStateInfo(0);
                if (Folk.Anim.IsInTransition(0) && nx.IsName("walk")) { phase = Mathf.Repeat(nx.normalizedTime, 1f); have = true; }
                else if (st.IsName("walk")) { phase = Mathf.Repeat(st.normalizedTime, 1f); have = true; }
            }
            bool on = walking && have;
            // only while she walks (and back up after it): the rest of the time the model's height is not this component's
            bool mine = _drop > 0f; var model = Folk.Anim != null && Folk.Anim.transform != transform ? Folk.Anim.transform : null;
            if (!mine && model != null) _modelY = model.localPosition.y;
            _drop = free ? Mathf.MoveTowards(_drop, on ? 1f : 0f, dt * 4f) : Mathf.MoveTowards(_drop, 0f, dt * 4f);
            if (model != null && (mine || _drop > 0f)) { var lp = Folk.Anim.transform.localPosition; lp.y = _modelY - Lower * Mathf.SmoothStep(0f, 1f, _drop); Folk.Anim.transform.localPosition = lp; }
            if (on)
            {
                float per = Mathf.Max(0.02f, Folk.Anim.speed * Carry / Share * sc);
                _k = _gait ? Mathf.MoveTowards(_k, Mathf.Clamp(speed / per, 0f, 1.25f), dt * 6f) : Mathf.Clamp(speed / per, 0f, 1.25f);
                // turning: each paw is set down half a carry's turn ahead (as it is half a carry's walk ahead), so it can stay where it is
                float adv = Mathf.Repeat(phase - _lastPhase, 1f) / dt; if (_gait && adv > 0.1f && adv < 6f) _rate = Mathf.Lerp(_rate, adv, 0.2f); _lastPhase = phase;
                _lead = Mathf.Lerp(_lead, Mathf.Clamp(turn * Share * 0.5f / Mathf.Max(0.5f, _rate), -30f, 30f), 1f - Mathf.Exp(-12f * dt));
                bool first = !_gait || _exit > 0f, fresh = !_gait; _gait = true; _exit = 0f;
                for (int q = 0; q < 4; q++)
                {
                    if (_u[q] == null || _l[q] == null || _f[q] == null) continue;
                    float ph = Mathf.Repeat(phase - SetDown[q], 1f); bool carry = ph < Share; float half = Carry * 0.5f * _k, ground = root.y + _rest[q];
                    // a walk starting: from where each paw is; one that is due to be in the air is lifted from there, never found half way
                    if (first) { var p0 = fresh ? _f[q].position : _shown[q]; _swing[q] = carry ? Share : Mathf.Min(ph, 0.9f); _shown[q] = new Vector3(p0.x, ground, p0.z); _carry[q] = carry; _lock[q] = _shown[q]; _off[q] = _shown[q]; }
                    else if (carry && !_carry[q]) _lock[q] = new Vector3(_shown[q].x, ground, _shown[q].z);
                    else if (!carry && _carry[q]) { _off[q] = _shown[q]; _swing[q] = Share; }
                    _carry[q] = carry;
                    Vector3 to; float flat = 1f;
                    if (carry)
                    {
                        // it stays where it is; only if she turns or speeds up so much that her leg would not reach does it give way
                        var ideal = transform.TransformPoint(Quaternion.Euler(0f, _lead * (1f - 2f * ph / Share), 0f) * _home[q] + Vector3.forward * (half * (1f - 2f * ph / Share))); var d = _lock[q] - ideal; d.y = 0f;
                        float most = 0.065f * sc; if (d.magnitude > most) { var l = ideal + d.normalized * most; _lock[q] = new Vector3(l.x, ground, l.z); }
                        _lock[q].y = ground; to = _lock[q];
                    }
                    else
                    {
                        float u = Mathf.Clamp01((ph - _swing[q]) / (1f - _swing[q])), h = Mathf.SmoothStep(0f, 1f, u);
                        var ahead = transform.TransformPoint(Quaternion.Euler(0f, _lead, 0f) * _home[q] + Vector3.forward * half); to = Vector3.Lerp(_off[q], ahead, h);
                        to.y = ground + Lift * sc * Mathf.Sin(u * Mathf.PI); flat = 1f - 0.6f * Mathf.Sin(u * Mathf.PI);
                    }
                    Set(q, to, flat);
                }
                return;
            }
            // she stops: each paw takes a last small step to where it stands
            if (!_gait) return;
            if (_exit <= 0f) for (int q = 0; q < 4; q++) _off[q] = _shown[q];
            _exit = Mathf.MoveTowards(_exit, 1f, dt / 0.3f);
            for (int q = 0; q < 4; q++)
            {
                if (_u[q] == null || _l[q] == null || _f[q] == null) continue;
                float u = Mathf.Clamp01(_exit * 1.6f - (q == 0 || q == 3 ? 0f : 0.6f)); var end = _f[q].position; end.y = root.y + _rest[q]; var a = _off[q]; a.y = root.y + _rest[q];
                var to = Vector3.Lerp(a, end, Mathf.SmoothStep(0f, 1f, u)); float far = Mathf.Clamp01((end - a).magnitude / (0.04f * sc));
                to.y += 0.6f * Lift * sc * far * Mathf.Sin(u * Mathf.PI);
                Set(q, to, 1f);
            }
            if (_exit >= 1f) _gait = false;
        }
        void Set(int q, Vector3 to, float flat)
        {
            Leg(q, to); _shown[q] = to;
            _f[q].rotation = Quaternion.Slerp(_f[q].rotation, transform.rotation * _restRot[q], flat);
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
        int _n, _bad; float _worst, _sum; string _worstAt = "-"; bool _sampled;
        /// <summary>Paws that touch the drawn floor in two frames running, [0] walking straight, [1] turning, [2] standing (the measure's own noise, log only): how fast they move over it.</summary>
        readonly List<float>[] _slide = { new List<float>(), new List<float>(), new List<float>() };
        readonly Vector3[] _lastPaw = new Vector3[4]; readonly bool[] _down = new bool[4]; readonly float[] _floor = new float[4], _floorNext = new float[4];
        static float Floor(Vector3 p, Transform self)
        {
            var near = DrawnMesh.Near(new Bounds(p, new Vector3(0.3f, 1.6f, 0.3f)), self);
            near.RemoveAll(r => r.name.StartsWith("Paper"));
            return DrawnMesh.Ray(near, p + Vector3.up * 0.22f, Vector3.down, 1.5f, out float d, out _) ? p.y + 0.22f - d : float.NaN;
        }
        /// <summary>Every frame of a watched walk. (The first version compared the foot BONES of paws under 12 mm up, 0.12 s apart: in that time a
        /// paw lifts, swings and lands again, and the clip's forward swing skims the floor, so swings counted as slides - 1.56 m/s is a
        /// swinging paw. The slide of the carrying paws was real too: 0.28 m/s in Blender. Now: the drawn paw itself, within 8 mm
        /// of the drawn floor in two consecutive frames.)</summary>
        void SamplePaws(float dt)
        {
            if (!Bake()) return;
            float best = float.MaxValue; bool turning = _turnRate > 25f;
            for (int q = 0; q < 4; q++)
            {
                float y = PawLow(q, out var at);
                // the drawn floor under each paw, looked up every 0.12 s (it searches the whole level)
                if (!_sampled || Time.time > _floorNext[q]) { _floor[q] = Floor(at, transform); _floorNext[q] = Time.time + 0.12f; }
                float fl = _floor[q]; if (float.IsNaN(fl)) { _down[q] = false; continue; }
                float gap = y - fl; if (Mathf.Abs(gap) < Mathf.Abs(best)) best = gap;
                // where the sole is: the middle of the paw's lowest 5 mm
                var sole = Vector3.zero; int n = 0; foreach (int i in _paw[q]) if (_v[i].y < y + 0.005f) { sole += _v[i]; n++; }
                sole /= Mathf.Max(1, n); sole.y = 0f;
                bool down = gap < 0.008f;
                if (down && _down[q] && _sampled && (Folk.State == "walk" || !_gait && !turning)) _slide[Folk.State != "walk" ? 2 : turning ? 1 : 0].Add((sole - _lastPaw[q]).magnitude / dt);
                _down[q] = down; _lastPaw[q] = sole;
            }
            _sampled = true;
            if (best == float.MaxValue) return;
            _n++; _sum += best; if (Mathf.Abs(best) > Mathf.Abs(_worst)) { _worst = best; _worstAt = $"{Folk.State} at {transform.position:0.00}"; }
            if (Mathf.Abs(best) > 0.02f) _bad++;
        }
        static string Slide(List<float> l, out float mean)
        {
            mean = 0f; if (l.Count == 0) return "none"; l.Sort(); foreach (var v in l) mean += v; mean /= l.Count;
            return $"{mean:0.00} m/s on average, p95 {l[Mathf.Min(l.Count - 1, (int)(l.Count * 0.95f))]:0.00}, worst {l[l.Count - 1]:0.00} ({l.Count} paw-frames)";
        }
        /// <summary>The paws against the drawn floor since the last report (the nearest paw of each frame; over 2 cm = a fail) and how far the
        /// paws that touch it slide (on average over 0.08 m/s walking straight, or over 0.15 turning = a fail).</summary>
        public void ReportPaws()
        {
            if (_n > 0)
            {
                string straight = Slide(_slide[0], out float m0), turn = Slide(_slide[1], out float m1); bool ok = _bad == 0 && _slide[0].Count > 10 && m0 <= 0.08f && m1 <= 0.15f;
                Log($"PAW CONTACT (QF46 10) {name} {Where}: {_n} frames, her nearest paw {_sum / _n * 100f:0.0} cm from the drawn surface on average, worst {_worst * 100f:0.0} cm ({_worstAt}); over 2 cm in {_bad} (must be 0). Touching paws slide, straight: {straight} (the average must be <= 0.08); turning: {turn} (<= 0.15); standing, for comparison: {Slide(_slide[2], out _)} - {(ok ? "PASS" : "FAIL")}");
            }
            else if (DemoBoot.CaptureDir != null) Log($"PAW CONTACT (QF46 10) {name} {Where}: no samples - FAIL");
            _n = _bad = 0; _worst = _sum = 0f; _worstAt = "-"; _sampled = false; foreach (var l in _slide) l.Clear();
        }
        /// <summary>Her drawn face: the tip of the ears, the muzzle (its foremost point), the chin; the highest point of the tail, and of
        /// the back (her body without her neck: the nape is as high as her muzzle when she sits, and it is not her back).</summary>
        public bool Face(out float ears, out float muzzle, out float chin, out float tail, out float back)
        {
            ears = muzzle = tail = back = float.MinValue; chin = float.MaxValue; if (!Bake()) return false;
            // the face's lower half is shared with the neck (head weight 0.2 - 0.6): with only the vertices over 0.6, the "chin" was really
            // her brow, 3 cm too high (checked against the drawn profile in Blender)
            float fore = float.MinValue;
            foreach (int i in _mask) { float a = Vector3.Dot(_v[i] - transform.position, transform.forward); if (a > fore) { fore = a; muzzle = _v[i].y; } }
            foreach (int i in _face) ears = Mathf.Max(ears, _v[i].y);
            foreach (int i in _mask) if (Vector3.Dot(_v[i] - transform.position, transform.forward) > fore - 0.06f * transform.lossyScale.x) chin = Mathf.Min(chin, _v[i].y);
            foreach (int i in _tailV) tail = Mathf.Max(tail, _v[i].y);
            var head = new HashSet<int>(_neckV); var tl = new HashSet<int>(_tailV);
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
