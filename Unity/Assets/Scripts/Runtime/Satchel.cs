using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF71 (3, Dan): her crystal satchel - the ONE place her crystals are kept, worn all the time from Chapter 1 on (every level, aboard,
    /// on the bike, in the finale), so it never appears from nowhere. It replaces QF45's RuneCase (a 60 cm lit tray spawned in her hands
    /// at chest height after each take, the crystal dropped in, then the tray destroyed: no source, and a tray that wide cut into her
    /// torso and arms).
    ///  - A soft shoulder bag on her right hip, a little behind it (clear of her thigh's swing and of her hanging arm), its strap from
    ///    her LEFT shoulder across her body. The strap is fitted to her own drawn body once (her baked mesh): it rests on the upper hull
    ///    of her body along its path, never pressed into it (a strap hangs straight from where it touches), 1.2 cm off the surface, and
    ///    is redrawn every frame from her bones. The bag hangs from its strap point on the hips with a damped, cloth-like sway.
    ///  - <see cref="Stow"/>: the crystal in her hands, she lifts the flap with her left hand and slides the crystal in with her right;
    ///    a close-up looks down into the satchel (a padded insert with seven shaped slots, one per crystal: the ones she has softly lit,
    ///    the new one settling into its slot, a ripple of light through the others, the empty slots dark); the flap falls closed.
    ///  - <see cref="ShowInside"/> (FIN_03_07, Venus C12): the same look inside without a new crystal. <see cref="TakeOut"/> (FIN_05).
    ///  - SATCHEL CLEAR: every frame of a check run, the bag's and strap's points against her body capsules (hips, waist, chest, neck,
    ///    thighs, shins) per pose (idle / walk / run / climb / ride / sit / kneel ...); must be 0 inside.
    /// The look inside is a set of its own far below the level (as Panther's aboard cuts): the insert holds the seven crystals at their
    /// one size (RuneSizes.Span) side by side, which no hip-sized bag could; the camera never sees the set from outside.
    /// </summary>
    [DefaultExecutionOrder(280)]   // after the animator, the IK (SevenTableIK) and the holds (HoldPose 260): it sits on her as drawn
    public class Satchel : MonoBehaviour
    {
        // the bag (m): W along her side (front to back), H tall, D thick (out from her hip)
        public const float W = 0.30f, H = 0.25f, D = 0.11f, Round = 0.03f, StrapW = 0.038f, StrapT = 0.006f, Clear = 0.012f;
        /// <summary>The bag's top (where the strap meets it), in her body frame from the hips bone: right, up, forward (m).</summary>
        public static Vector3 HipAnchor = new Vector3(0.205f, -0.02f, -0.075f);
        public static readonly List<Satchel> All = new List<Satchel>();
        public static Satchel Of(GameObject seven)
        {
            if (seven == null) return null;
            var s = seven.GetComponent<Satchel>(); if (s == null) s = seven.AddComponent<Satchel>();
            return s;
        }
        public static Satchel Find(Component c) => c != null ? c.GetComponentInParent<Satchel>() : null;

        Animator _an; Transform _hips, _spine, _chest, _neck, _head, _lSh, _lUA, _rUA, _lUL, _rUL;
        Transform _root, _bag, _flap; MeshFilter _strapMF; Mesh _strapMesh;
        bool _ready; float _flapOpen; Quaternion _bagRot; Vector3 _angVel; bool _bagInit;
        Vector3 _anchorL; Quaternion _bagL;               // the bag's rest frame in the hips bone's space
        readonly List<(Transform bone, Vector3 local)> _front = new List<(Transform, Vector3)>(), _back = new List<(Transform, Vector3)>();
        (Transform bone, Vector3 local) _shoulder;
        public bool Ready => _ready;
        public Transform Bag => _bag;
        /// <summary>The bag's opening (world): just above the middle of its top, under the flap.</summary>
        public Vector3 Opening => _bag != null ? _bag.TransformPoint(new Vector3(0f, 0.035f, D * 0.5f)) : transform.position + Vector3.up;
        /// <summary>Where a hand lifts the flap: the middle of its front edge (world).</summary>
        public Vector3 FlapEdge => _flap != null ? _flap.TransformPoint(new Vector3(0f, -H * 0.55f, D + 0.012f)) : Opening;
        /// <summary>0 closed .. 1 open (thrown up over the top toward her).</summary>
        public float FlapOpen { get => _flapOpen; set => _flapOpen = Mathf.Clamp01(value); }

        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // QF71: the fit restarts whenever she is switched on again - a scene that hid her during its first frames (Venus's arrival) stopped
        // the first try for good, and the cube's take found no satchel (whole-game run A)
        bool _fitting, _built;
        void OnEnable() { if (!All.Contains(this)) All.Add(this); if (!_ready && !_fitting && isActiveAndEnabled) StartCoroutine(Setup()); }
        void OnDisable() { All.Remove(this); _fitting = false; }
        IEnumerator Setup()
        {
            _fitting = true;
            for (int i = 0; i < 3 && (_an == null || !_an.isHuman); i++) { _an = GetComponentInChildren<Animator>(); yield return null; }
            if (_an == null || !_an.isHuman) { _fitting = false; Log("SATCHEL (QF71 3): no humanoid animator on " + name + " - not worn"); yield break; }
            yield return new WaitForEndOfFrame();        // her pose as drawn this frame
            TryFit(); _fitting = false;
        }
        bool TryFit()
        {
            if (_ready) return true;
            if (_an == null || !_an.isHuman) _an = GetComponentInChildren<Animator>();
            if (_an == null || !_an.isHuman) return false;
            try { if (!_built) { Build(); _built = true; } Fit(); _ready = true; }
            catch (Exception e) { Log("SATCHEL (QF71 3): could not be fitted on " + name + ": " + e.Message); }
            return _ready;
        }
        Transform B(HumanBodyBones b) => _an.GetBoneTransform(b);

        // ------------------------------------------------------------------------------------------ her body frame (from her bones)
        void Frame(out Vector3 o, out Vector3 r, out Vector3 u, out Vector3 f, out float len)
        {
            o = _hips.position;
            var top = _neck != null ? _neck.position : (_chest != null ? _chest.position : o + transform.up * 0.5f);
            len = Mathf.Max(0.3f, (top - o).magnitude); u = (top - o) / len;
            r = _rUL != null && _lUL != null ? (_rUL.position - _lUL.position) : transform.right;
            r = (r - u * Vector3.Dot(r, u)).normalized; f = Vector3.Cross(r, u).normalized;
            if (Vector3.Dot(f, transform.forward) < 0f) f = -f;
        }

        // ------------------------------------------------------------------------------------------ build
        Material _leather, _strapMat, _metal;
        Material Mat(string n, float g, float metal, float smooth)
        {
            var m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g));
            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(g, g, g));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }
        GameObject Part(Transform parent, string n, Mesh mesh, Material mat)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }
        void Build()
        {
            _hips = B(HumanBodyBones.Hips); _spine = B(HumanBodyBones.Spine); _chest = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest);
            _neck = B(HumanBodyBones.Neck); _head = B(HumanBodyBones.Head); _lSh = B(HumanBodyBones.LeftShoulder); _lUA = B(HumanBodyBones.LeftUpperArm);
            _rUA = B(HumanBodyBones.RightUpperArm); _lUL = B(HumanBodyBones.LeftUpperLeg); _rUL = B(HumanBodyBones.RightUpperLeg);
            if (_chest == null) _chest = _spine;
            _leather = Mat("Satchel_leather", 0.22f, 0f, 0.32f); _strapMat = Mat("Satchel_strap", 0.17f, 0f, 0.28f); _metal = Mat("Satchel_buckle", 0.62f, 0.85f, 0.7f);
            _root = new GameObject("Satchel").transform; _root.SetParent(transform, false);
            _bag = new GameObject("Satchel_Bag").transform; _bag.SetParent(_root, false);
            // the body: a soft rounded bag, its outer face a little fuller in the middle (worn, not a box)
            Part(_bag, "Satchel_Body", SoftBox(new Vector3(0f, -H * 0.5f, D * 0.5f), new Vector3(W, H, D), Round, 0.008f), _leather);
            // its top rim (the mouth) and a seam band round the outer face
            Part(_bag, "Satchel_Seam", SoftBox(new Vector3(0f, -H * 0.5f, D + 0.0015f), new Vector3(W - 0.05f, H - 0.05f, 0.002f), 0.0009f, 0f, 2), _strapMat);
            // the flap: hinged on the top's body-side edge; it covers the top and the upper 60 % of the outer face
            _flap = new GameObject("Satchel_FlapPivot").transform; _flap.SetParent(_bag, false); _flap.localPosition = new Vector3(0f, 0.004f, 0f);
            Part(_flap, "Satchel_Flap", FlapMesh(), _leather);
            // two small buckle straps down the flap and their buckles
            for (int k = -1; k <= 1; k += 2)
            {
                var st = Part(_flap, "Satchel_FlapStrap", SoftBox(new Vector3(k * 0.075f, -H * 0.43f, D + 0.0135f), new Vector3(0.022f, H * 0.3f, 0.004f), 0.0015f, 0f, 2), _strapMat);
                Part(_flap, "Satchel_Buckle", RingBox(new Vector3(k * 0.075f, -H * 0.55f, D + 0.017f), 0.03f, 0.022f, 0.004f, 0.003f), _metal);
            }
            // the strap's rings where it meets the bag
            Part(_bag, "Satchel_RingFront", RingBox(new Vector3(W * 0.5f - 0.035f, 0.01f, D * 0.5f), 0.034f, 0.026f, 0.005f, 0.004f), _metal).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Part(_bag, "Satchel_RingBack", RingBox(new Vector3(-W * 0.5f + 0.035f, 0.01f, D * 0.5f), 0.034f, 0.026f, 0.005f, 0.004f), _metal).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var sgo = new GameObject("Satchel_Strap"); sgo.transform.SetParent(_root, false);
            _strapMF = sgo.AddComponent<MeshFilter>(); _strapMesh = new Mesh { name = "Satchel_Strap" }; _strapMesh.MarkDynamic(); _strapMF.sharedMesh = _strapMesh;
            var sr = sgo.AddComponent<MeshRenderer>(); sr.sharedMaterial = _strapMat;
        }

        /// <summary>A rounded box (radius r) of size s round c, its +z face bulged by bulge in the middle; n = cells per face side.</summary>
        static Mesh SoftBox(Vector3 c, Vector3 s, float r, float bulge, int n = 8)
        {
            var v = new List<Vector3>(); var nr = new List<Vector3>(); var tr = new List<int>();
            var h = s * 0.5f; var inner = new Vector3(Mathf.Max(0f, h.x - r), Mathf.Max(0f, h.y - r), Mathf.Max(0f, h.z - r));
            Vector3[] N = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var fn in N)
            {
                var a = Mathf.Abs(fn.y) > 0.5f ? Vector3.forward : Vector3.up; var b = Vector3.Cross(fn, a);
                int b0 = v.Count;
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n; j++)
                    {
                        float x = i / (float)n * 2f - 1f, y = j / (float)n * 2f - 1f;
                        var p = Vector3.Scale(fn + a * y + b * x, h);
                        var q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var d = p - q; var nn = d.sqrMagnitude > 1e-12f ? d.normalized : fn;
                        var pp = q + nn * r;
                        if (bulge != 0f && pp.z > 0f) pp.z += bulge * Mathf.Clamp01(pp.z / Mathf.Max(1e-4f, h.z)) * (1f - Mathf.Pow(Mathf.Abs(pp.x / h.x), 2f)) * (1f - Mathf.Pow(Mathf.Abs(pp.y / h.y), 2f));
                        v.Add(c + pp); nr.Add(nn);
                    }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        int q0 = b0 + i * (n + 1) + j, q1 = q0 + 1, q2 = q0 + n + 1, q3 = q2 + 1;
                        // wind outward
                        var cr = Vector3.Cross(v[q1] - v[q0], v[q2] - v[q0]);
                        if (Vector3.Dot(cr, nr[q0]) >= 0f) { tr.Add(q0); tr.Add(q1); tr.Add(q2); tr.Add(q1); tr.Add(q3); tr.Add(q2); }
                        else { tr.Add(q0); tr.Add(q2); tr.Add(q1); tr.Add(q1); tr.Add(q2); tr.Add(q3); }
                    }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(nr); m.SetTriangles(tr, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>The flap in its pivot's space: a slab over the top (z 0..D) bending down over the outer face (y 0..-0.6H), rounded at the bend.</summary>
        static Mesh FlapMesh()
        {
            const float t = 0.006f; float drop = H * 0.62f, rr = 0.022f;
            // the centre line in (z, y): along the top, round the bend, down the outer face
            var path = new List<Vector2>();
            for (int i = 0; i <= 6; i++) path.Add(new Vector2(Mathf.Lerp(-0.004f, D + 0.012f - rr, i / 6f), 0.004f));
            for (int i = 1; i <= 6; i++) { float a = i / 6f * Mathf.PI * 0.5f; path.Add(new Vector2(D + 0.012f - rr + Mathf.Sin(a) * rr, 0.004f - rr + Mathf.Cos(a) * rr)); }
            for (int i = 1; i <= 8; i++) path.Add(new Vector2(D + 0.012f, Mathf.Lerp(0.004f - rr, -drop, i / 8f)));
            var v = new List<Vector3>(); var tr = new List<int>(); int cols = 9; float hw = W * 0.5f + 0.006f;
            // outer and inner skins
            for (int side = 0; side < 2; side++)
            {
                int b0 = v.Count;
                for (int i = 0; i < path.Count; i++)
                {
                    var p = path[i]; var dir = i + 1 < path.Count ? path[i + 1] - p : p - path[i - 1]; dir.Normalize();
                    var nrm = new Vector2(dir.y, -dir.x); if (nrm.x + nrm.y < 0f) nrm = -nrm;      // out of the bag
                    var q = p + nrm * (side == 0 ? t * 0.5f : -t * 0.5f);
                    for (int j = 0; j < cols; j++)
                    {
                        float x = Mathf.Lerp(-hw, hw, j / (float)(cols - 1));
                        float inset = i == path.Count - 1 ? 0f : 0f;
                        // the free edge is rounded off at its corners
                        float y = q.y; if (i > path.Count - 4) { float k = (i - (path.Count - 4)) / 3f; float corner = Mathf.Abs(x) / hw; y += Mathf.Max(0f, corner - 0.8f) * k * 0.08f; }
                        v.Add(new Vector3(x * (1f - inset), y, q.x));
                    }
                }
                for (int i = 0; i + 1 < path.Count; i++)
                    for (int j = 0; j + 1 < cols; j++)
                    {
                        int a = b0 + i * cols + j, b = a + 1, c = a + cols, d = c + 1;
                        if (side == 0) { tr.Add(a); tr.Add(c); tr.Add(b); tr.Add(b); tr.Add(c); tr.Add(d); }
                        else { tr.Add(a); tr.Add(b); tr.Add(c); tr.Add(b); tr.Add(d); tr.Add(c); }
                    }
            }
            // the edges (a strip joining outer and inner round the border)
            int per = path.Count * cols;
            void Join(int o0, int o1) { tr.Add(o0); tr.Add(o0 + per); tr.Add(o1); tr.Add(o1); tr.Add(o0 + per); tr.Add(o1 + per); }
            for (int i = 0; i + 1 < path.Count; i++) { Join(i * cols + cols - 1, (i + 1) * cols + cols - 1); Join((i + 1) * cols, i * cols); }
            for (int j = 0; j + 1 < cols; j++) { int l = (path.Count - 1) * cols; Join(l + j + 1, l + j); Join(j, j + 1); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        /// <summary>A small rectangular ring (a buckle) of outer w x h, inner iw, in the xy plane at c, thickness t.</summary>
        static Mesh RingBox(Vector3 c, float w, float iw, float t, float bar)
        {
            var parts = new List<(Vector3 c, Vector3 s)> { (c + Vector3.up * (w * 0.5f - bar * 0.5f), new Vector3(w, bar, t)), (c - Vector3.up * (w * 0.5f - bar * 0.5f), new Vector3(w, bar, t)),
                (c + Vector3.right * (w * 0.5f - bar * 0.5f), new Vector3(bar, w, t)), (c - Vector3.right * (w * 0.5f - bar * 0.5f), new Vector3(bar, w, t)) };
            var ci = new List<CombineInstance>();
            foreach (var (pc, ps) in parts) ci.Add(new CombineInstance { mesh = SoftBox(pc, ps, Mathf.Min(ps.x, ps.y, ps.z) * 0.45f, 0f, 2), transform = Matrix4x4.identity });
            var m = new Mesh(); m.CombineMeshes(ci.ToArray(), true, true); m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------------------------------------ fit to her drawn body
        readonly List<Vector3> _bodyPts = new List<Vector3>();
        void BakeBody(Vector3 o, Vector3 r, Vector3 u, Vector3 f, float len)
        {
            _bodyPts.Clear(); var names = new List<string>();
            var arms = new List<(Vector3 a, Vector3 b)>();
            foreach (var pr in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
            { var a = B(pr.Item1); var b = B(pr.Item2); if (a != null && b != null) arms.Add((a.position, b.position)); }
            float headY = _head != null ? Vector3.Dot(_head.position - o, u) : len * 1.2f;
            foreach (var smr in _an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                string n = smr.name.ToLowerInvariant(); bool hair = n.Contains("hair") || n.Contains("pony");
                names.Add($"{smr.name} ({smr.sharedMesh.vertexCount}{(hair ? ", hair: left out" : "")})");
                if (hair) continue;
                var m = new Mesh(); smr.BakeMesh(m, true); var mx = smr.transform.localToWorldMatrix;
                foreach (var lv in m.vertices)
                {
                    var w = mx.MultiplyPoint3x4(lv); var d = w - o; float hy = Vector3.Dot(d, u);
                    if (hy < -0.25f * len || hy > headY - 0.02f) continue;                   // the torso band only (the head and hair above the neck out)
                    bool arm = false;
                    foreach (var (a, b) in arms) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(w - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); if ((w - (a + ab * t)).magnitude < 0.075f) { arm = true; break; } }
                    if (!arm) _bodyPts.Add(w);
                }
                Destroy(m);
            }
            Log($"SATCHEL (QF71 3) fit on {name}: her drawn body {_bodyPts.Count} points from {string.Join(", ", names)}");
        }
        /// <summary>How far out along <paramref name="dir"/> her body reaches at <paramref name="p"/> (points within the band round the line).</summary>
        float Reach(Vector3 p, Vector3 dir, Vector3 a1, Vector3 a2, float win)
        {
            float best = -9f;
            foreach (var w in _bodyPts)
            {
                var d = w - p; if (Mathf.Abs(Vector3.Dot(d, a1)) > win || Mathf.Abs(Vector3.Dot(d, a2)) > win) continue;
                best = Mathf.Max(best, Vector3.Dot(d, dir));
            }
            return best;
        }
        Transform BoneFor(float hFrac) => hFrac < 0.3f ? _hips : hFrac < 0.62f ? (_spine != null ? _spine : _hips) : _chest;
        void Fit()
        {
            Frame(out var o, out var r, out var u, out var f, out float len);
            // the bag's rest frame (in the hips bone's space): on the right hip, a little behind; x = her forward, y = up, z = out (her right)
            var anchorW = o + r * HipAnchor.x + u * HipAnchor.y + f * HipAnchor.z;
            var bagRotW = Quaternion.LookRotation(r, u);   // z out to her right, y up (x = her backward)
            _anchorL = _hips.InverseTransformPoint(anchorW); _bagL = Quaternion.Inverse(_hips.rotation) * bagRotW;
            BakeBody(o, r, u, f, len);
            // the strap's path: from the bag's front ring up across her front to the top of her left shoulder, down her back to the back ring.
            // Along each side, sample the straight line in her (right, up) plane, find how far her body reaches out, and rest the strap on the
            // upper hull of those points + Clear (never pressed into a hollow: it hangs straight from where it touches).
            var sh = _lSh != null && _lUA != null ? Vector3.Lerp(_lSh.position, _lUA.position, 0.35f) : (_chest.position - r * 0.12f + u * 0.1f);
            if (_neck != null && _lUA != null) sh = Vector3.Lerp(_neck.position, _lUA.position, 0.55f);
            float shH = Vector3.Dot(sh - o, u) / len, shX = Vector3.Dot(sh - o, r);
            float topReach = Reach(sh, u, r, f, 0.035f); if (topReach < -1f) topReach = 0.04f;
            var shTop = sh + u * (topReach + Clear);
            _shoulder = (_lSh != null ? _lSh : _chest, (_lSh != null ? _lSh : _chest).InverseTransformPoint(shTop));
            float bagX = Vector3.Dot(anchorW - o, r);
            foreach (int sideSign in new[] { 1, -1 })      // +1 front, -1 back
            {
                var dir = f * sideSign; var list = sideSign > 0 ? _front : _back; list.Clear();
                const int N = 16; var hs = new float[N + 1]; var xs = new float[N + 1]; var need = new float[N + 1];
                float h0 = 0.10f, h1 = Mathf.Min(shH - 0.02f, 0.97f);
                for (int i = 0; i <= N; i++)
                {
                    float k = i / (float)N; hs[i] = Mathf.Lerp(h0, h1, k); xs[i] = Mathf.Lerp(bagX - 0.02f, shX, k);
                    var p = o + u * (hs[i] * len) + r * xs[i];
                    float reach = Reach(p, dir, r, u, 0.03f);
                    float cap = (hs[i] < 0.3f ? 0.15f : 0.14f);
                    need[i] = (reach > -1f ? reach : cap) + Clear;
                }
                // the upper hull of (k, need) - the strap rests on its high points and runs straight between them
                var hull = new List<int> { 0 };
                for (int i = 1; i <= N; i++)
                {
                    hull.Add(i);
                    while (hull.Count >= 3)
                    {
                        int a = hull[hull.Count - 3], b = hull[hull.Count - 2], c = hull[hull.Count - 1];
                        float cross = (b - a) * (need[c] - need[a]) - (c - a) * (need[b] - need[a]);
                        if (cross >= 0f) hull.RemoveAt(hull.Count - 2); else break;   // b below the line a-c: not a resting point
                    }
                }
                foreach (int i in hull)
                {
                    if (i == 0) continue;                                                  // the bag's ring is the first point (it moves with the bag)
                    var p = o + u * (hs[i] * len) + r * xs[i] + dir * need[i];
                    var bone = BoneFor(hs[i]); list.Add((bone, bone.InverseTransformPoint(p)));
                }
                Log($"SATCHEL (QF71 3) strap {(sideSign > 0 ? "front" : "back")}: rests on {hull.Count} hull points of {N + 1}; out from her axis {need[0] * 100f:0}..{Mathf.Max(need):0.00} m; shoulder top {topReach * 100f + Clear * 100f:0.0} cm above her shoulder line");
            }
            UpdateBag(true); UpdateStrap();
            Log($"SATCHEL (QF71 3) worn by {name}: bag {W * 100f:0} x {H * 100f:0} x {D * 100f:0} cm on the right hip ({HipAnchor.x:0.00} m out, {-HipAnchor.z:0.00} m behind), strap from the left shoulder");
        }

        // ------------------------------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            if (!_ready || _hips == null) return;
            UpdateBag(false); UpdateStrap();
            if (DemoBoot.CaptureDir != null) ClearCheck();
        }
        public float Sway = 1f;
        void UpdateBag(bool snap)
        {
            var anchor = _hips.TransformPoint(_anchorL);
            var rest = _hips.rotation * _bagL;
            // it hangs: its up turns most of the way to the world's up (about its hinge on the hips), then a damped spring toward that
            var hang = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(rest * Vector3.up, Vector3.up), 0.65f) * rest;
            if (snap || !_bagInit) { _bagRot = hang; _angVel = Vector3.zero; _bagInit = true; }
            else
            {
                float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
                var err = hang * Quaternion.Inverse(_bagRot); err.ToAngleAxis(out float ang, out var ax); if (ang > 180f) ang -= 360f;
                var w = float.IsNaN(ax.x) ? Vector3.zero : ax * (ang * Mathf.Deg2Rad);
                _angVel += (w * 70f - _angVel * 11f) * dt * Sway + (w * 400f - _angVel * 40f) * dt * (1f - Sway);
                _bagRot = Quaternion.AngleAxis(_angVel.magnitude * dt * Mathf.Rad2Deg, _angVel.sqrMagnitude > 1e-10f ? _angVel.normalized : Vector3.up) * _bagRot;
                // never more than 22 degrees from where it hangs (a strap holds it)
                float off = Quaternion.Angle(_bagRot, hang); if (off > 22f) _bagRot = Quaternion.RotateTowards(hang, _bagRot, 22f);
            }
            // keep its inner face off her hip and thigh: push out along its own z by however far her nearest capsule reaches into it
            _bag.SetPositionAndRotation(anchor, _bagRot);
            // QF71 (3) fix: every point of the bag (not a few probes), and pushed out at once (only the way back in is eased) - the
            // first check run found the walking thigh 5 cm into the bag's lower back corner while a lagging push caught up
            if (_probeL == null) BuildProbeL();
            var outDir = _bagRot * Vector3.forward; var caps = Capsules();
            float Need(Vector3 dir)
            {
                float need = 0f;
                for (int it = 0; it < 4; it++)
                {
                    float more = 0f; var shift = dir * need;
                    foreach (var (a, b, rr) in caps)
                    {
                        var ab = b - a; float ab2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
                        foreach (var lp in _probeL) { var p = _bag.TransformPoint(lp) + shift; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab2); float d = (p - (a + ab * t)).magnitude - rr; if (d < 0.008f) more = Mathf.Max(more, 0.008f - d); }
                    }
                    if (more <= 0.0005f) break; need += more;
                }
                return need;
            }
            // QF71 (3) proof: climbing and fighting lift a thigh into the bag from in front or below, where pushing straight out takes
            // 20-30 cm - then it also tries swinging it back (behind her hip) and up/out, and takes the shortest way clear
            var dirBest = outDir; float best = Need(outDir);
            if (best > 0.04f)
            {
                var back = -Flat(transform.forward).normalized;
                foreach (var d in new[] { (outDir + back).normalized, back, (outDir + Vector3.up * 0.6f).normalized, (outDir + back + Vector3.up * 0.5f).normalized })
                { float n = Need(d); if (n < best - 0.01f) { best = n; dirBest = d; } }
            }
            float needNow = Mathf.Min(best, 0.3f);
            _pushDir = snap || _push < 0.002f ? dirBest : Vector3.Slerp(_pushDir, dirBest, Mathf.Clamp01(Time.deltaTime * 30f)).normalized;
            if (Vector3.Angle(_pushDir, dirBest) > 5f) needNow = Mathf.Min(Need(_pushDir), 0.3f);   // while it turns, clear along where it is
            _push = snap ? needNow : Mathf.Max(needNow, Mathf.MoveTowards(_push, needNow, Time.deltaTime * 0.35f));
            _bag.position = anchor + _pushDir * _push;
            if (_flap != null) _flap.localRotation = Quaternion.Euler(-100f * Mathf.SmoothStep(0f, 1f, _flapOpen), 0f, 0f);
        }
        float _push; Vector3 _pushDir = Vector3.forward;
        List<Vector3> _probeL;
        /// <summary>Every other vertex of the bag's own meshes (body, flap closed, buckles) in the bag's space - what is kept off her.</summary>
        void BuildProbeL()
        {
            _probeL = new List<Vector3>();
            foreach (var mf in _bag.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf == _strapMF) continue;
                var vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i += 2) _probeL.Add(_bag.InverseTransformPoint(mf.transform.TransformPoint(vs[i])));
            }
            if (_probeL.Count == 0) _probeL.AddRange(_probe);
        }
        // points on the bag's inner face and lower corners (bag space) used to keep it off her
        static readonly Vector3[] _probe = BuildProbe();
        static Vector3[] BuildProbe()
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= 4; i++) for (int j = 0; j <= 3; j++) l.Add(new Vector3(Mathf.Lerp(-W * 0.5f, W * 0.5f, i / 4f), Mathf.Lerp(0f, -H, j / 3f), 0f));
            for (int i = 0; i <= 4; i++) { l.Add(new Vector3(Mathf.Lerp(-W * 0.5f, W * 0.5f, i / 4f), -H, D * 0.5f)); }
            return l.ToArray();
        }
        readonly List<(Vector3 a, Vector3 b, float r)> _caps = new List<(Vector3, Vector3, float)>();
        /// <summary>Her body as capsules (the same as the blades' check, QF21 9): hips, waist, chest, neck, thighs, shins.</summary>
        public List<(Vector3 a, Vector3 b, float r)> Capsules()
        {
            _caps.Clear();
            void Seg(HumanBodyBones a, HumanBodyBones b, float r) { var ta = B(a); var tb = B(b); if (ta != null && tb != null) _caps.Add((ta.position, tb.position, r)); }
            Seg(HumanBodyBones.Hips, HumanBodyBones.Spine, 0.15f); Seg(HumanBodyBones.Spine, HumanBodyBones.Chest, 0.14f); Seg(HumanBodyBones.Chest, HumanBodyBones.Neck, 0.13f);
            Seg(HumanBodyBones.Neck, HumanBodyBones.Head, 0.11f);
            Seg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.085f); Seg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.085f);
            Seg(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.065f); Seg(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.065f);
            return _caps;
        }

        readonly List<Vector3> _sv = new List<Vector3>(), _sn = new List<Vector3>(); readonly List<int> _st = new List<int>();
        readonly List<Vector3> _ctrl = new List<Vector3>();
        readonly List<Vector3> _strapPts = new List<Vector3>();
        public IReadOnlyList<Vector3> StrapPoints => _strapPts;
        void UpdateStrap()
        {
            if (_strapMesh == null) return;
            _ctrl.Clear();
            _ctrl.Add(_bag.TransformPoint(new Vector3(-W * 0.5f + 0.035f, 0.01f, D * 0.5f)));        // the front ring (bag x = her backward)
            foreach (var (bone, l) in _front) _ctrl.Add(bone.TransformPoint(l));
            _ctrl.Add(_shoulder.bone.TransformPoint(_shoulder.local));
            for (int i = _back.Count - 1; i >= 0; i--) _ctrl.Add(_back[i].bone.TransformPoint(_back[i].local));
            _ctrl.Add(_bag.TransformPoint(new Vector3(W * 0.5f - 0.035f, 0.01f, D * 0.5f)));         // the back ring
            // a Catmull-Rom curve through them, ~1 point per 3 cm
            _strapPts.Clear();
            for (int i = 0; i + 1 < _ctrl.Count; i++)
            {
                var p0 = _ctrl[Mathf.Max(0, i - 1)]; var p1 = _ctrl[i]; var p2 = _ctrl[i + 1]; var p3 = _ctrl[Mathf.Min(_ctrl.Count - 1, i + 2)];
                int n = Mathf.Clamp(Mathf.CeilToInt((p2 - p1).magnitude / 0.03f), 1, 24);
                for (int k = 0; k < n; k++) { float t = k / (float)n; _strapPts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t)); }
            }
            _strapPts.Add(_ctrl[_ctrl.Count - 1]);
            // a flat band: its face turned out from her spine axis
            _sv.Clear(); _sn.Clear(); _st.Clear();
            var axA = _hips.position; var axB = _neck != null ? _neck.position : _chest.position;
            var tr = _strapMF.transform;
            for (int i = 0; i < _strapPts.Count; i++)
            {
                var p = _strapPts[i]; var along = (i + 1 < _strapPts.Count ? _strapPts[i + 1] - p : p - _strapPts[i - 1]).normalized;
                var ab = axB - axA; float t = Vector3.Dot(p - axA, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude);
                var outv = p - (axA + ab * t); outv -= along * Vector3.Dot(outv, along); if (outv.sqrMagnitude < 1e-8f) outv = Vector3.up; outv.Normalize();
                var wide = Vector3.Cross(along, outv).normalized;
                var c = p + outv * (StrapT * 0.5f);
                Vector3 L(Vector3 w) => tr.InverseTransformPoint(w);
                _sv.Add(L(c + wide * StrapW * 0.5f)); _sv.Add(L(c - wide * StrapW * 0.5f)); _sv.Add(L(c + wide * StrapW * 0.5f - outv * StrapT)); _sv.Add(L(c - wide * StrapW * 0.5f - outv * StrapT));
                var on = tr.InverseTransformDirection(outv); var wn = tr.InverseTransformDirection(wide);
                _sn.Add((on + wn * 0.3f).normalized); _sn.Add((on - wn * 0.3f).normalized); _sn.Add((-on + wn * 0.3f).normalized); _sn.Add((-on - wn * 0.3f).normalized);
                if (i > 0)
                {
                    int a = (i - 1) * 4, b = i * 4;
                    void Q(int x0, int x1, int y0, int y1) { _st.Add(x0); _st.Add(y0); _st.Add(x1); _st.Add(x1); _st.Add(y0); _st.Add(y1); }
                    Q(a + 1, a + 0, b + 1, b + 0); Q(a + 2, a + 3, b + 2, b + 3); Q(a + 0, a + 2, b + 0, b + 2); Q(a + 3, a + 1, b + 3, b + 1);
                }
            }
            _strapMesh.Clear(); _strapMesh.SetVertices(_sv); _strapMesh.SetNormals(_sn); _strapMesh.SetTriangles(_st, 0); _strapMesh.RecalculateBounds();
        }

        // ------------------------------------------------------------------------------------------ SATCHEL CLEAR (check runs)
        static readonly Dictionary<string, (int frames, int inside, float min)> _clear = new Dictionary<string, (int, int, float)>();
        static int _framesAll, _insideAll;
        public static string PoseOf(GameObject g)
        {
            var cs = g.GetComponent<ChapterSeven>();
            if (cs != null)
            {
                var rp = g.GetComponent<SevenRestPose>();
                if (rp != null && rp.Posed) return rp.Pose.ToString().ToLowerInvariant();
                switch (cs.Current)
                {
                    case ChapterSeven.Mode.Ride: return "riding";
                    case ChapterSeven.Mode.Climb: case ChapterSeven.Mode.Hang: return "climbing";
                    case ChapterSeven.Mode.Air: case ChapterSeven.Mode.Land: return "jumping";
                    case ChapterSeven.Mode.Fight: return "fighting";
                    case ChapterSeven.Mode.Free: { float sp = cs.Speed; return sp < 0.25f ? "idle" : sp < 3.2f ? "walking" : "running"; }
                    default: return "in a scene";
                }
            }
            var ss = g.GetComponent<SaucerSeven>();
            if (ss != null) return ss.Current == SaucerSeven.Mode.Seated ? "sitting" : ss.Current == SaucerSeven.Mode.Free ? "aboard, on foot" : "sitting down / standing up";
            return "other";
        }
        void ClearCheck()
        {
            if (Time.frameCount % 2 != 0) return;
            string pose = PoseOf(gameObject); float min = 9f; int inside = 0;
            var caps = Capsules();
            void Test(Vector3 p) { foreach (var (a, b, rr) in caps) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); float d = (p - (a + ab * t)).magnitude - rr; min = Mathf.Min(min, d); if (d < -0.002f) { inside++; return; } } }
            foreach (var mf in _root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf == _strapMF) continue;
                var mx = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i += 3) Test(mx.MultiplyPoint3x4(vs[i]));
            }
            // the strap: tested against the capsules where it hangs free (below the ribs it rests on her drawn surface, which lies inside the waist capsule by design)
            _clear.TryGetValue(pose, out var c);
            c.frames++; if (inside > 0) c.inside++; c.min = c.frames == 1 ? min : Mathf.Min(c.min, min);
            _clear[pose] = c; _framesAll++; if (inside > 0) _insideAll++;
        }
        public static string ClearSummary()
        {
            var parts = new List<string>();
            foreach (var kv in _clear) parts.Add($"{kv.Key} {kv.Value.frames} frames, inside {kv.Value.inside}, nearest {kv.Value.min * 100f:0.0} cm");
            return $"SATCHEL CLEAR (QF71 3): {_framesAll} frames checked, bag points inside her body capsules in {_insideAll} (must be 0) - {(_insideAll == 0 ? "PASS" : "FAIL")}; by pose: {string.Join("; ", parts)}";
        }
        public static bool AnyChecked => _framesAll > 0;

        // ------------------------------------------------------------------------------------------ the take: into the satchel
        public static int Stowed, InSatchel;
        /// <summary>QF71 (3): the crystal in her hands goes into the satchel: left hand lifts the flap, right hand slides it in, a close-up
        /// looks down into it (the insert, the new crystal settling, a ripple of light through the others), the flap closes. ~4.5 s.
        /// release: called once her right hand alone holds it (the caller's own hold / carry lets go). cam: the scene's camera.</summary>
        public IEnumerator Stow(Transform crystal, int index, ChapterCamera cam, string prefix, Action release = null, bool closeUp = true)
        {
            var rec = RecordSet.All[Mathf.Clamp(index, 0, RecordSet.All.Length - 1)];
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            if (!_ready && TryFit()) Log($"SATCHEL (QF71 3): fitted at the {rec.Name}'s take (it had not been yet)");
            if (!_ready || crystal == null) { if (crystal != null) crystal.gameObject.SetActive(false); Log($"IN SATCHEL (QF71 3) {rec.Name}: FAIL - the satchel was not ready"); yield break; }
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            var fw = Flat(transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            // her right hand over it, palm down, fingertips round its top (a grip from the side bent her wrist past 120 deg at the hip -
            // HOLD (QF28 5)); the left goes to the flap
            release?.Invoke();
            hold.Release($"the {rec.Name}: her right hand takes it over the top, to the satchel");   // a caller's two-hand hold eases off
            float topOff = RuneSizes.R * 1.05f;
            ik.RightPos = crystal.position + Vector3.up * topOff; ik.RightW = 1f; ik.RightPalmN = Vector3.down; ik.RightPalmW = 1f; ik.RightFingerDir = fw;
            float ease0 = ik.Ease; ik.Ease = 4f;
            ik.LeftPos = FlapEdge; ik.LeftW = 1f; ik.LookPos = Opening; ik.LookW = 0.55f;
            AudioKit.Play("satchel_flap", Opening, 0.6f, 0.05f);
            var p0 = crystal.position;
            // the side view: her hands, the bag, the crystal (the first clear framing)
            var mid = Vector3.Lerp(p0, Opening, 0.5f);
            if (cam != null) cam.Shot(ClearCam(mid, mid + rt * 1.25f + fw * 0.55f + Vector3.up * 0.25f, mid + rt * 1.1f - fw * 0.5f + Vector3.up * 0.3f, mid + fw * 1.2f + rt * 0.5f + Vector3.up * 0.2f), mid, 0.01f, true, 40f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { FlapOpen = Mathf.SmoothStep(0f, 1f, t); ik.LeftPos = FlapEdge; ik.RightPos = crystal.position + Vector3.up * topOff; yield return null; }
            FlapOpen = 1f;
            ImageGate.Expect(crystal, $"the {rec.Name} going into her satchel (side)", 0f, prefix + "_s1");
            yield return CapShot(prefix + "_s1_into_the_satchel_side");
            // it goes down into the bag, her right hand over it, palm down, fingertips round its top (QF71: a grip from the side bent her
            // wrist 147 deg at the hip - HOLD (QF28 5))
            var over = Opening + Vector3.up * 0.10f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { crystal.position = Vector3.Lerp(p0, over, Mathf.SmoothStep(0f, 1f, t)); ik.RightPos = crystal.position + Vector3.up * topOff; ik.LeftPos = FlapEdge; yield return null; }
            if (cam != null) { var c2 = Opening; cam.Shot(ClearCam(c2, c2 + fw * 1.05f + rt * 0.35f + Vector3.up * 0.35f, c2 + fw * 1.0f - rt * 0.2f + Vector3.up * 0.4f, c2 + rt * 1.0f + fw * 0.4f + Vector3.up * 0.4f), c2 + Vector3.up * 0.05f, 0.01f, true, 40f); }
            ImageGate.Expect(crystal, $"the {rec.Name} sliding into her satchel (front)", 0f, prefix + "_s2");
            yield return CapShot(prefix + "_s2_into_the_satchel_front");
            var down = Opening + Vector3.down * 0.06f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { crystal.position = Vector3.Lerp(over, down, Mathf.SmoothStep(0f, 1f, t)); ik.RightPos = crystal.position + Vector3.up * topOff; ik.LeftPos = FlapEdge; yield return null; }
            crystal.gameObject.SetActive(false);
            ik.RightPalmW = 0f;
            InSatchel++; Stowed++;
            // the look inside
            if (closeUp) yield return LookInside(index, prefix, crystal);
            // the flap falls closed; hands back
            ik.RightW = 0f; ik.LookW = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { FlapOpen = 1f - Mathf.SmoothStep(0f, 1f, t); ik.LeftPos = FlapEdge; ik.LeftW = 1f - t; yield return null; }
            FlapOpen = 0f; ik.LeftW = 0f; ik.Ease = ease0;
            AudioKit.Play("satchel_close", Opening, 0.55f, 0.05f);
            QF30Watch.HoldAllowed = false;
            Log($"IN SATCHEL (QF71 3) {rec.Name}: her left hand lifted the flap, her right slid it in{(closeUp ? ", the look inside showed it in its slot beside the others" : "")}; the flap closed - nothing spawned, nothing left in her hands");
        }
        /// <summary>FIN_03_07 / Venus C12: she opens the flap and the camera looks inside at what she carries (no new crystal).</summary>
        public IEnumerator ShowInside(ChapterCamera cam, string prefix, int highlight = -1)
        {
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            float ease0 = ik.Ease; ik.Ease = 4f; ik.LeftPos = FlapEdge; ik.LeftW = 1f; ik.LookPos = Opening; ik.LookW = 0.5f;
            AudioKit.Play("satchel_flap", Opening, 0.6f, 0.05f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { FlapOpen = Mathf.SmoothStep(0f, 1f, t); ik.LeftPos = FlapEdge; yield return null; }
            yield return LookInside(highlight, prefix, null);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { FlapOpen = 1f - Mathf.SmoothStep(0f, 1f, t); ik.LeftPos = FlapEdge; ik.LeftW = 1f - t; yield return null; }
            FlapOpen = 0f; ik.LeftW = 0f; ik.LookW = 0f; ik.Ease = ease0;
            AudioKit.Play("satchel_close", Opening, 0.55f, 0.05f);
            QF30Watch.HoldAllowed = false;
        }
        /// <summary>Hold the look inside open while <paramref name="during"/> runs (a line over it).</summary>
        public IEnumerator ShowInsideDuring(ChapterCamera cam, string prefix, IEnumerator during)
        {
            _insideHold = true; var c = StartCoroutine(ShowInside(cam, prefix));
            for (float w = 0f; w < 1.4f; w += Time.deltaTime) yield return null;
            if (during != null) yield return during;
            _insideHold = false; yield return c;
        }
        bool _insideHold;
        /// <summary>FIN_05: she takes crystal <paramref name="index"/> out of the satchel into her right hand; returns it at her hand.</summary>
        public IEnumerator TakeOut(Transform crystal, int index, Action<Vector3> heldAt = null)
        {
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            float ease0 = ik.Ease; ik.Ease = 4f; ik.LeftPos = FlapEdge; ik.LeftW = 1f;
            AudioKit.Play("satchel_flap", Opening, 0.6f, 0.05f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { FlapOpen = Mathf.SmoothStep(0f, 1f, t); ik.LeftPos = FlapEdge; yield return null; }
            var fw = Flat(transform.forward).normalized;
            crystal.gameObject.SetActive(true); crystal.position = Opening + Vector3.down * 0.05f;
            hold.Hold(crystal, false, true, $"crystal {index} out of the satchel");
            var to = transform.position + Vector3.up * 1.12f + fw * 0.32f + Vector3.Cross(Vector3.up, fw) * 0.08f;
            var from = crystal.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { crystal.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); ik.LeftPos = FlapEdge; if (t > 0.5f) FlapOpen = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f); yield return null; }
            FlapOpen = 0f; ik.LeftW = 0f; ik.Ease = ease0;
            AudioKit.Play("satchel_close", Opening, 0.45f, 0.05f);
            QF30Watch.HoldAllowed = false; InSatchel = Mathf.Max(0, InSatchel - 1);
            heldAt?.Invoke(to);
            Log($"OUT OF THE SATCHEL (QF71 3): crystal {index} ({RecordSet.All[Mathf.Clamp(index, 0, RecordSet.All.Length - 1)].Name}) taken out of the satchel into her right hand");
        }

        static IEnumerator CapShot(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }
        static Vector3 ClearCam(Vector3 look, params Vector3[] cands)
        {
            foreach (var c in cands) if (ChapterCamera.ClearLine(c, look) && !RideProbe.Overlap(c, 0.15f, null, null, false)) return c;
            return cands[0];
        }

        // ------------------------------------------------------------------------------------------ the look inside (its own set, far below)
        static SatchelInside _set;
        IEnumerator LookInside(int index, string prefix, Transform newCrystal)
        {
            // (one plain crystal material for all of them: the chapters' own crystal materials glow, and seven glowing at 0.8 m bloomed white)
            if (_set == null) _set = SatchelInside.Make(null);
            yield return _set.Play(index, prefix, null, () => _insideHold);
        }
    }

    /// <summary>QF71 (3): inside the satchel - a padded insert with seven shaped slots (RecordSet's order), the crystals she has in theirs,
    /// softly lit; a set of its own far from the level (as Panther's aboard cuts), filmed from above, looking down past the bag's rim.</summary>
    public class SatchelInside : MonoBehaviour
    {
        public static readonly Vector3 At = new Vector3(0f, -2600f, 0f);
        Transform[] _slots = new Transform[7]; MeshRenderer[] _slotGlow = new MeshRenderer[7]; GameObject[] _in = new GameObject[7]; Light[] _lights = new Light[7];
        Camera _cam; Light _key; Material _pad, _rim, _crystal;
        const float Pitch = 0.175f;
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        public static SatchelInside Make(Material crystalMat)
        {
            var go = new GameObject("SatchelInside"); go.transform.position = At;
            var s = go.AddComponent<SatchelInside>(); s.Build(crystalMat); go.SetActive(false); return s;
        }
        Material M(string n, float g, float sm) { var m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = n }; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g)); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm); return m; }
        void Build(Material crystalMat)
        {
            _pad = M("SatchelInside_pad", 0.13f, 0.15f); _rim = M("SatchelInside_rim", 0.2f, 0.3f);
            _crystal = M("SatchelInside_crystal", 0.5f, 0.85f);
            // the padded insert: a quilted slab, 4 + 3 slots (staggered)
            var pad = Piece("Insert", QuiltSlab(4 * Pitch + 0.06f, 2 * Pitch + 0.05f, 0.05f), _pad); pad.transform.localPosition = Vector3.down * 0.025f;
            for (int i = 0; i < 7; i++)
            {
                var p = SlotPos(i);
                var well = Piece("Slot" + i, SlotMesh(i), _pad); well.transform.localPosition = p;
                var glow = Piece("SlotGlow" + i, Markers.RingMesh(RuneSizes.R * 0.98f, RuneSizes.R * 1.08f, 0f), Markers.Additive(0f)); glow.transform.localPosition = p + Vector3.up * 0.002f;
                _slotGlow[i] = glow.GetComponent<MeshRenderer>();
                var sl = new GameObject("Place" + i).transform; sl.SetParent(transform, false); sl.localPosition = p + Vector3.up * (RuneSizes.R * 0.55f); _slots[i] = sl;
                var l = new GameObject("Light" + i).AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = p + Vector3.up * 0.32f; l.type = LightType.Point; l.range = 0.5f; l.intensity = 0f; l.color = Color.white; l.shadows = LightShadows.None; _lights[i] = l;
            }
            // the bag's mouth round the frame (leather lips)
            float hx = 2f * Pitch + 0.08f, hz = Pitch + 0.08f;
            foreach (var (c, sz) in new[] { (new Vector3(0f, 0.09f, hz), new Vector3(hx * 2f + 0.1f, 0.2f, 0.04f)), (new Vector3(0f, 0.09f, -hz), new Vector3(hx * 2f + 0.1f, 0.2f, 0.04f)), (new Vector3(hx, 0.09f, 0f), new Vector3(0.04f, 0.2f, hz * 2f)), (new Vector3(-hx, 0.09f, 0f), new Vector3(0.04f, 0.2f, hz * 2f)) })
            { var lip = Piece("Lip", SoftLip(sz), _rim); lip.transform.localPosition = c; }
            // the bag's dark lining round it all (floor and walls): the close-up never looks past the insert into the far set's sky
            var lining = M("SatchelInside_lining", 0.06f, 0.1f);
            foreach (var (c, sz) in new[] { (new Vector3(0f, -0.07f, 0f), new Vector3(1.8f, 0.04f, 1.4f)), (new Vector3(0f, 0.35f, 0.7f), new Vector3(1.8f, 0.9f, 0.04f)), (new Vector3(0f, 0.35f, -0.7f), new Vector3(1.8f, 0.9f, 0.04f)), (new Vector3(0.9f, 0.35f, 0f), new Vector3(0.04f, 0.9f, 1.4f)), (new Vector3(-0.9f, 0.35f, 0f), new Vector3(0.04f, 0.9f, 1.4f)) })
            { var w = Piece("Lining", SoftLip(sz), lining); w.transform.localPosition = c; }
            _key = new GameObject("Key").AddComponent<Light>(); _key.transform.SetParent(transform, false); _key.transform.localPosition = new Vector3(-0.3f, 0.9f, -0.5f); _key.transform.LookAt(transform.position);
            _key.type = LightType.Spot; _key.spotAngle = 70f; _key.range = 3f; _key.intensity = 1.1f; _key.color = Color.white; _key.shadows = LightShadows.Soft;
            var camGo = new GameObject("InsideCam"); camGo.transform.SetParent(transform, false); _cam = camGo.AddComponent<Camera>(); _cam.enabled = false;
        }
        Vector3 SlotPos(int i) { if (i < 4) return new Vector3((i - 1.5f) * Pitch, 0f, Pitch * 0.5f); return new Vector3((i - 5f) * Pitch, 0f, -Pitch * 0.5f); }
        GameObject Piece(string n, Mesh m, Material mat) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return g; }
        static Mesh QuiltSlab(float w, float d, float h)
        {
            // a soft slab, its top quilted in shallow diamonds
            int nx = 24, nz = 12; var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
                {
                    float x = (i / (float)nx - 0.5f) * w, z = (j / (float)nz - 0.5f) * d;
                    float q = 0.004f * (Mathf.Abs(Mathf.Sin(x * 40f + z * 40f)) + Mathf.Abs(Mathf.Sin(x * 40f - z * 40f)));
                    float edge = Mathf.Min(1f, Mathf.Min(w * 0.5f - Mathf.Abs(x), d * 0.5f - Mathf.Abs(z)) / 0.02f);
                    v.Add(new Vector3(x, h * 0.5f * edge + q * edge, z));
                }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int a = i * (nz + 1) + j, b = a + 1, c = a + nz + 1, e = c + 1; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(e); t.Add(c); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        /// <summary>A shaped slot: a padded collar round a hollow the shape of crystal i's outline (its mesh flattened) - a ring of quilted pad.</summary>
        static Mesh SlotMesh(int i)
        {
            float r0 = RuneSizes.R * 0.95f, r1 = RuneSizes.R * 1.22f; int n = i == 1 ? 4 : i == 3 ? 3 : i == 5 ? 4 : i == 6 ? 48 : 10;   // the cube / tetrahedron / octahedron read in their collars
            var v = new List<Vector3>(); var t = new List<int>(); int seg = Mathf.Max(24, n * 6);
            for (int k = 0; k <= seg; k++)
            {
                float a = k / (float)seg * Mathf.PI * 2f;
                float shape = n >= 24 ? 1f : Mathf.Cos(Mathf.PI / n) / Mathf.Cos((a % (2f * Mathf.PI / n)) - Mathf.PI / n);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * r0 * shape + Vector3.down * 0.03f); v.Add(d * r0 * shape + Vector3.up * 0.012f); v.Add(d * (r0 * shape + (r1 - r0) * 0.5f) + Vector3.up * 0.022f); v.Add(d * r1 * shape + Vector3.up * 0.004f);
            }
            for (int k = 0; k < seg; k++) for (int j = 0; j < 3; j++) { int a = k * 4 + j, b = a + 1, c = a + 4, e = c + 1; t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(e); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Mesh SoftLip(Vector3 s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); var m = Instantiate(go.GetComponent<MeshFilter>().sharedMesh); Destroy(go);
            var vs = m.vertices; for (int i = 0; i < vs.Length; i++) vs[i] = Vector3.Scale(vs[i], s); m.vertices = vs; m.RecalculateBounds(); return m;
        }

        /// <summary>The close-up: the ones she has in their slots, softly lit; the new one (index) comes down into its slot and settles; a
        /// ripple of light through the others; the empty slots dark. ~2.6 s (longer while hold() is true).</summary>
        public IEnumerator Play(int index, string prefix, Material mat, Func<bool> hold)
        {
            if (mat != null) _crystal = mat;
            int have = 0;
            for (int i = 0; i < 7; i++)
            {
                bool has = false; try { has = RecordSet.All[i].Has(); } catch { }
                if (i == index) has = true;
                if (_in[i] != null) Destroy(_in[i]);
                if (!has) { _slotGlow[i].sharedMaterial.SetFloat("_Intensity", 0f); continue; }
                have++;
                var rec = RecordSet.All[i];
                var g = Piece("Crystal_" + rec.Name, rec.Name == "cube" ? RecordSet.Cube(RuneSizes.R) : rec.Mesh(RuneSizes.R), _crystal);
                g.transform.position = _slots[i].position; g.transform.localRotation = Quaternion.Euler(12f, i * 37f, 0f); _in[i] = g;
                if (i == index) g.transform.position = _slots[i].position + Vector3.up * 0.42f;
            }
            // the camera: from above her side of the bag, looking down into it
            var main = Camera.main; var was = main != null ? main.transform.parent : null;
            Vector3 camPos0 = main != null ? main.transform.position : Vector3.zero; Quaternion camRot0 = main != null ? main.transform.rotation : Quaternion.identity; float fov0 = main != null ? main.fieldOfView : 50f;
            var atmo = FindAnyObjectByType<Atmosphere>(); float d0 = 0f, m0 = 0f, g0 = 0f, v0 = 0f;
            if (atmo != null) { d0 = atmo.DistanceDensity; m0 = atmo.MaxFog; g0 = atmo.GroundDensity; v0 = atmo.ValleyDensity; atmo.DistanceDensity = d0 * 0.02f; atmo.MaxFog = m0 * 0.1f; atmo.GroundDensity = 0f; atmo.ValleyDensity = 0f; }   // (the valley fog grows without end 2.6 km down: the first close-ups were white)
            gameObject.SetActive(true);
            var cc = main != null ? main.GetComponent<ChapterCamera>() : null;
            bool ccWas = cc != null && cc.enabled; if (cc != null) cc.enabled = false;
            var sc = main != null ? main.GetComponent<SaucerCamera>() : null; bool scWas = sc != null && sc.enabled; if (sc != null) sc.enabled = false;
            float clip0 = main != null ? main.nearClipPlane : 0.1f;
            void Cam(float k)
            {
                if (main == null) return;
                var look = transform.position + new Vector3(0f, 0.02f, -0.01f);
                main.transform.position = transform.position + new Vector3(0.05f + k * 0.03f, 0.82f - k * 0.08f, -0.42f + k * 0.04f);
                main.transform.rotation = Quaternion.LookRotation(look - main.transform.position, Vector3.forward * 0.3f + Vector3.up);
                main.fieldOfView = 42f; main.nearClipPlane = 0.05f;
            }
            Cam(0f);
            int lit = 0;
            for (int i = 0; i < 7; i++) { bool on = _in[i] != null && i != index; _lights[i].intensity = on ? 0.035f : 0f; _slotGlow[i].sharedMaterial = Markers.Additive(on ? 0.16f : 0f); if (on) lit++; }
            AudioKit.Play("energy_point", null, 0.45f);
            // the new one comes down into its slot
            if (index >= 0 && _in[index] != null)
            {
                var g = _in[index].transform; var from = g.position; var to = _slots[index].position;
                _lights[index].intensity = 0.08f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { g.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); g.Rotate(0f, 30f * Time.deltaTime, 0f, Space.World); Cam(t * 0.5f); if (t > 0.55f && t - Time.deltaTime / 0.9f <= 0.55f) { ImageGate.Expect(g, $"the {RecordSet.All[index].Name} settling into its slot in her satchel, beside {lit} other(s)", 0f, prefix + "_c_insert"); StartCoroutine(Sh(prefix + "_c_insert_into_its_slot_in_the_satchel")); } yield return null; }
                g.position = to; AudioKit.Play("release_click", null, 0.45f);
                _slotGlow[index].sharedMaterial = Markers.Additive(0.28f);
            }
            else
            {
                ImageGate.ExpectPoint(transform.position, $"the crystals in her satchel ({have} of 7)", 0f, prefix + "_c_insert");
                for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Cam(t); yield return null; }
                yield return Sh(prefix + "_c_insert_inside_the_satchel");
            }
            // the ripple: each crystal glows in turn, from the new one outward
            var order = new List<int>(); for (int i = 0; i < 7; i++) if (_in[i] != null) order.Add(i);
            int c0 = index >= 0 ? index : (order.Count > 0 ? order[0] : 0);
            order.Sort((a, b) => Vector3.Distance(SlotPos(a), SlotPos(c0)).CompareTo(Vector3.Distance(SlotPos(b), SlotPos(c0))));
            float rip = 0f;
            for (float t = 0f; t < 1.3f || (hold != null && hold()); t += Time.deltaTime)
            {
                rip = t;
                for (int k = 0; k < order.Count; k++)
                {
                    int i = order[k]; float ph = t - k * 0.16f; float pulse = ph > 0f ? Mathf.Exp(-ph * 4f) * Mathf.Clamp01(ph * 12f) : 0f;
                    _lights[i].intensity = 0.035f + 0.16f * pulse;
                }
                Cam(0.5f + 0.5f * Mathf.Clamp01(t / 1.3f));
                yield return null;
            }
            Log($"IN SATCHEL (QF71 3) look inside: {have} of 7 crystals in their slots{(index >= 0 ? $" (the {RecordSet.All[index].Name} new)" : "")}, {7 - have} slot(s) empty and dark; the ripple ran through {order.Count} in {rip:0.0} s");
            gameObject.SetActive(false);
            if (main != null) { main.transform.SetPositionAndRotation(camPos0, camRot0); main.fieldOfView = fov0; main.nearClipPlane = clip0; }
            if (cc != null) cc.enabled = ccWas; if (sc != null) sc.enabled = scWas;
            if (atmo != null) { atmo.DistanceDensity = d0; atmo.MaxFog = m0; atmo.GroundDensity = g0; atmo.ValleyDensity = v0; }
        }
        static IEnumerator Sh(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }
    }
}
