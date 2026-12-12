using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF72 (1, Dan: "the satchel is way too big - make it mostly invisible, bigger on the inside"): her crystal POUCH - the saucer's tech,
    /// bigger on the inside than the outside. The ONE place her crystals are kept, worn all the time from Chapter 1 on.
    ///  - Outside: only a small flat clasp on her belt at the right hip (5 cm across, 4 mm thick, the saucer's iris pattern of six blades,
    ///    in her outfit's grey), fitted to her own drawn body once (baked mesh) 2.5 mm off it and carried by her hips bone. No bag, no strap
    ///    (QF71 3's 30 cm bag on her hip and its strap across her body were always in view, a kick could reach the bag and her hand went into
    ///    it lifting the flap).
    ///  - <see cref="Stow"/>: the crystal in her right hand, her left fingertips touch the clasp; it opens like the saucer's iris into a small
    ///    glowing aperture; the crystal, held over it, is drawn in (it slips through the aperture plane into the space beyond - the
    ///    DissolveLit shader's _PortalClip cuts it off at the plane, a thin white band at the cut); the look inside follows (the camera
    ///    goes in through the iris: a roomy glowing space with the seven shaped slots, the ones she has lit, the new one settling, the
    ///    ripple of light, the empty slots dark; the objective text hidden meanwhile); the iris closes.
    ///  - <see cref="ShowInside"/> (FIN_03_07, Venus C12): the same look inside without a new crystal. <see cref="TakeOut"/> (FIN_05): out of
    ///    the same aperture.
    ///  - POUCH SMALL (check runs): the clasp's size, how far it sits off her body, and how big it is on screen in play.
    /// The class keeps QF71's name (Satchel) so every chapter's take calls it as before.
    /// </summary>
    [DefaultExecutionOrder(280)]   // after the animator, the IK (SevenTableIK) and the holds (HoldPose 260): it sits on her as drawn
    public class Satchel : MonoBehaviour
    {
        /// <summary>The clasp (m): radius, thickness, gap off her drawn body; the aperture's radius when the iris is open.</summary>
        public const float ClaspR = 0.025f, ClaspT = 0.004f, Off = 0.0025f, HoleR = 0.011f;
        /// <summary>Where on her the clasp sits: height above the hips bone (fraction of hips-to-neck), and the direction out of her body
        /// (right, forward) - the belt, at the front of her right hip.</summary>
        public static float BeltH = 0.10f; public static Vector2 BeltDir = new Vector2(0.86f, 0.5f);
        public static readonly List<Satchel> All = new List<Satchel>();
        public static Satchel Of(GameObject seven)
        {
            if (seven == null) return null;
            var s = seven.GetComponent<Satchel>(); if (s == null) s = seven.AddComponent<Satchel>();
            return s;
        }
        public static Satchel Find(Component c) => c != null ? c.GetComponentInParent<Satchel>() : null;

        Animator _an; Transform _hips, _spine, _chest, _neck, _head, _lUL, _rUL;
        Transform _root, _clasp; readonly Transform[] _blades = new Transform[6]; Material _glowMat; Light _light; Halo _halo;
        bool _ready; float _open; Vector3 _anchorL; Quaternion _rotL; float _surfGap;
        public bool Ready => _ready;
        /// <summary>The clasp (QF71's callers called it the bag).</summary>
        public Transform Bag => _clasp;
        public Transform Clasp => _clasp;
        /// <summary>Out of her body through the clasp (world).</summary>
        public Vector3 Normal => _clasp != null ? _clasp.forward : transform.right;
        /// <summary>The aperture's centre (world): the clasp's face.</summary>
        public Vector3 Opening => _clasp != null ? _clasp.TransformPoint(new Vector3(0f, 0f, ClaspT)) : transform.position + Vector3.up;
        /// <summary>Where her fingertips touch it to open it (world).</summary>
        public Vector3 FlapEdge => Opening + Normal * 0.006f;
        /// <summary>The iris: 0 shut .. 1 open (QF71's flap, same name for its callers).</summary>
        public float FlapOpen { get => _open; set => _open = Mathf.Clamp01(value); }

        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // QF71: the fit restarts whenever she is switched on again - a scene that hid her during its first frames (Venus's arrival) stopped
        // the first try for good
        bool _fitting, _built;
        void OnEnable() { if (!All.Contains(this)) All.Add(this); if (!_ready && !_fitting && isActiveAndEnabled) StartCoroutine(Setup()); }
        void OnDisable() { All.Remove(this); _fitting = false; }
        IEnumerator Setup()
        {
            _fitting = true;
            for (int i = 0; i < 3 && (_an == null || !_an.isHuman); i++) { _an = GetComponentInChildren<Animator>(); yield return null; }
            if (_an == null || !_an.isHuman) { _fitting = false; Log("POUCH (QF72 1): no humanoid animator on " + name + " - not worn"); yield break; }
            yield return new WaitForEndOfFrame();        // her pose as drawn this frame
            TryFit(); _fitting = false;
        }
        bool TryFit()
        {
            if (_ready) return true;
            if (_an == null || !_an.isHuman) _an = GetComponentInChildren<Animator>();
            if (_an == null || !_an.isHuman) return false;
            try { if (!_built) { Build(); _built = true; } Fit(); _ready = true; }
            catch (Exception e) { Log("POUCH (QF72 1): could not be fitted on " + name + ": " + e.Message); }
            return _ready;
        }
        Transform B(HumanBodyBones b) => _an.GetBoneTransform(b);

        void Frame(out Vector3 o, out Vector3 r, out Vector3 u, out Vector3 f, out float len)
        {
            o = _hips.position;
            var top = _neck != null ? _neck.position : (_chest != null ? _chest.position : o + transform.up * 0.5f);
            len = Mathf.Max(0.3f, (top - o).magnitude); u = (top - o) / len;
            r = _rUL != null && _lUL != null ? (_rUL.position - _lUL.position) : transform.right;
            r = (r - u * Vector3.Dot(r, u)).normalized; f = Vector3.Cross(r, u).normalized;
            if (Vector3.Dot(f, transform.forward) < 0f) f = -f;
        }

        // ------------------------------------------------------------------------------------------ build: the clasp
        static Material Mat(string n, float g, float metal, float smooth)
        {
            var m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g));
            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(g, g, g));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Dissolvable")) m.SetFloat("_Dissolvable", 0f);
            return m;
        }
        static GameObject Part(Transform parent, string n, Mesh mesh, Material mat, bool shadow = false)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        void Build()
        {
            _hips = B(HumanBodyBones.Hips); _spine = B(HumanBodyBones.Spine); _chest = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest);
            _neck = B(HumanBodyBones.Neck); _head = B(HumanBodyBones.Head); _lUL = B(HumanBodyBones.LeftUpperLeg); _rUL = B(HumanBodyBones.RightUpperLeg);
            if (_chest == null) _chest = _spine;
            var rim = Mat("Pouch_rim", 0.34f, 0.55f, 0.62f); var blade = Mat("Pouch_blade", 0.27f, 0.5f, 0.58f); var dark = Mat("Pouch_well", 0.04f, 0f, 0.2f);
            // the root sits under her root (scale 1) and is posed from her hips bone every frame (a Mixamo hips bone can carry a 0.01 scale)
            _root = new GameObject("Pouch").transform; _root.SetParent(transform, false);
            _clasp = new GameObject("Pouch_Clasp").transform; _clasp.SetParent(_root, false);
            // the rim: a flat ring, bevelled, its face at z = ClaspT
            Part(_clasp, "Pouch_Rim", RingMesh(ClaspR * 0.78f, ClaspR, ClaspT, 48), rim);
            // the well behind the blades (dark) and the light of the space beyond (additive, shown as the iris opens)
            Part(_clasp, "Pouch_Well", Disc(ClaspR * 0.8f, 0.0006f, 32), dark);
            _glowMat = Markers.Additive(0f);
            Part(_clasp, "Pouch_Light", Disc(ClaspR * 0.76f, 0.0012f, 32), _glowMat);
            // six iris blades (the saucer's pattern): wedges with a hair of gap between them (the seams read as engraved lines)
            for (int i = 0; i < 6; i++)
            {
                var piv = new GameObject("Pouch_BladePivot" + i).transform; piv.SetParent(_clasp, false);
                Part(piv, "Pouch_Blade", Wedge(i * 60f + 1.2f, i * 60f + 58.8f, ClaspR * 0.79f, 0.0011f, 0.0021f + 0.00012f * i), blade);
                _blades[i] = piv;
            }
            _light = new GameObject("Pouch_Glow").AddComponent<Light>(); _light.transform.SetParent(_clasp, false); _light.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            _light.type = LightType.Point; _light.color = Color.white; _light.range = 0.45f; _light.intensity = 0f; _light.shadows = LightShadows.None;
        }
        /// <summary>A flat ring (in the xy plane, face toward +z at height t) with its outer edge bevelled and its own back face.</summary>
        static Mesh RingMesh(float r0, float r1, float t, int seg)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            float bev = Mathf.Min(0.0015f, t * 0.4f);
            // profile (r, z) and its normal, each face on its own vertices
            var faces = new[] {
                (new Vector2(r0, t), new Vector2(r1 - bev, t), new Vector3(0, 0, 1)),            // the face
                (new Vector2(r1 - bev, t), new Vector2(r1, t - bev), new Vector3(0.7f, 0, 0.7f)),   // the bevel
                (new Vector2(r1, t - bev), new Vector2(r1, 0f), new Vector3(1, 0, 0)),             // the outer side
                (new Vector2(r0, 0f), new Vector2(r0, t), new Vector3(-1, 0, 0)),                  // the inner side (toward the aperture)
                (new Vector2(r1, 0f), new Vector2(r0, 0f), new Vector3(0, 0, -1)) };               // the back
            foreach (var (a, b, nn) in faces)
            {
                int b0 = v.Count;
                for (int k = 0; k <= seg; k++)
                {
                    float ang = k / (float)seg * Mathf.PI * 2f; float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                    var nw = new Vector3(nn.x * c, nn.x * s, nn.z).normalized;
                    v.Add(new Vector3(a.x * c, a.x * s, a.y)); n.Add(nw); v.Add(new Vector3(b.x * c, b.x * s, b.y)); n.Add(nw);
                }
                for (int k = 0; k < seg; k++)
                {
                    int q = b0 + k * 2; var cr = Vector3.Cross(v[q + 1] - v[q], v[q + 2] - v[q]);
                    if (Vector3.Dot(cr, n[q]) >= 0f) { tr.Add(q); tr.Add(q + 1); tr.Add(q + 2); tr.Add(q + 1); tr.Add(q + 3); tr.Add(q + 2); }
                    else { tr.Add(q); tr.Add(q + 2); tr.Add(q + 1); tr.Add(q + 1); tr.Add(q + 2); tr.Add(q + 3); }
                }
            }
            var m = new Mesh { name = "Pouch_Ring" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>A flat disc at height z facing +z (front only: it is seen from outside her body).</summary>
        static Mesh Disc(float r, float z, int seg)
        {
            var v = new List<Vector3> { new Vector3(0f, 0f, z) }; var n = new List<Vector3> { Vector3.forward }; var tr = new List<int>();
            for (int k = 0; k <= seg; k++) { float a = k / (float)seg * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); n.Add(Vector3.forward); }
            for (int k = 1; k <= seg; k++) { tr.Add(0); tr.Add(k + 1); tr.Add(k); }
            var m = new Mesh { name = "Pouch_Disc" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>An iris blade: a thin wedge from the centre to radius r between angles a0..a1 (deg), its face at z, t thick, its leading
        /// edge curved (the iris's spiral).</summary>
        static Mesh Wedge(float a0, float a1, float r, float t, float z)
        {
            var outline = new List<Vector2>();
            const int arc = 10, edge = 8;
            for (int k = 0; k <= arc; k++) { float a = Mathf.Lerp(a0, a1, k / (float)arc) * Mathf.Deg2Rad; outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            for (int k = 1; k < edge; k++) { float s = 1f - k / (float)edge; float a = (a1 - 14f * Mathf.Sin(s * Mathf.PI)) * Mathf.Deg2Rad; outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * s)); }
            outline.Add(Vector2.zero);
            for (int k = 1; k < edge; k++) { float s = k / (float)edge; float a = (a0 - 14f * Mathf.Sin(s * Mathf.PI) * 0f) * Mathf.Deg2Rad; outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * s)); }
            var c = Vector2.zero; foreach (var p in outline) c += p; c /= outline.Count;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int b0 = v.Count; float zz = side == 0 ? z : z - t; var nn = side == 0 ? Vector3.forward : Vector3.back;
                v.Add(new Vector3(c.x, c.y, zz)); n.Add(nn);
                foreach (var p in outline) { v.Add(new Vector3(p.x, p.y, zz)); n.Add(nn); }
                for (int k = 0; k < outline.Count; k++)
                {
                    int i0 = b0 + 1 + k, i1 = b0 + 1 + (k + 1) % outline.Count;
                    if (side == 0) { tr.Add(b0); tr.Add(i1); tr.Add(i0); } else { tr.Add(b0); tr.Add(i0); tr.Add(i1); }
                }
            }
            // the edge band
            for (int k = 0; k < outline.Count; k++)
            {
                var p0 = outline[k]; var p1 = outline[(k + 1) % outline.Count]; var d = p1 - p0; if (d.sqrMagnitude < 1e-12f) continue;
                var nn = new Vector3(d.y, -d.x, 0f).normalized; int b0 = v.Count;
                v.Add(new Vector3(p0.x, p0.y, z)); v.Add(new Vector3(p1.x, p1.y, z)); v.Add(new Vector3(p0.x, p0.y, z - t)); v.Add(new Vector3(p1.x, p1.y, z - t));
                for (int q = 0; q < 4; q++) n.Add(nn);
                var cr = Vector3.Cross(v[b0 + 1] - v[b0], v[b0 + 2] - v[b0]);
                if (Vector3.Dot(cr, nn) >= 0f) { tr.Add(b0); tr.Add(b0 + 1); tr.Add(b0 + 2); tr.Add(b0 + 1); tr.Add(b0 + 3); tr.Add(b0 + 2); }
                else { tr.Add(b0); tr.Add(b0 + 2); tr.Add(b0 + 1); tr.Add(b0 + 1); tr.Add(b0 + 2); tr.Add(b0 + 3); }
            }
            var m = new Mesh { name = "Pouch_Blade" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------------------------------------ fit to her drawn body
        void Fit()
        {
            Frame(out var o, out var r, out var u, out var f, out float len);
            var dir = (r * BeltDir.x + f * BeltDir.y).normalized; var side = Vector3.Cross(u, dir).normalized;
            var p = o + u * (BeltH * len);
            // her drawn surface along dir at that point: the furthest baked vertex within 1.2 cm of the line (hair and arms left out)
            var arms = new List<(Vector3 a, Vector3 b)>();
            foreach (var pr in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
            { var a = B(pr.Item1); var b = B(pr.Item2); if (a != null && b != null) arms.Add((a.position, b.position)); }
            float best = -9f; int pts = 0; var names = new List<string>();
            foreach (var smr in _an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                string nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue;
                names.Add(smr.name);
                var m = new Mesh(); smr.BakeMesh(m, true); var mx = smr.transform.localToWorldMatrix;
                foreach (var lv in m.vertices)
                {
                    var w = mx.MultiplyPoint3x4(lv); var d = w - p;
                    if (Mathf.Abs(Vector3.Dot(d, u)) > 0.012f || Mathf.Abs(Vector3.Dot(d, side)) > 0.012f) continue;
                    bool arm = false; foreach (var (a, b) in arms) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(w - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); if ((w - (a + ab * t)).magnitude < 0.06f) { arm = true; break; } }
                    if (arm) continue;
                    pts++; best = Mathf.Max(best, Vector3.Dot(d, dir));
                }
                Destroy(m);
            }
            if (best < 0f) best = 0.15f;
            var at = p + dir * (best + Off);
            _anchorL = _hips.InverseTransformPoint(at); _rotL = Quaternion.Inverse(_hips.rotation) * Quaternion.LookRotation(dir, u);
            _surfGap = Off;
            UpdateClasp();
            Log($"POUCH (QF72 1) worn by {name}: a clasp {ClaspR * 200f:0.0} cm across, {ClaspT * 1000f:0} mm thick, on her belt at the right hip ({BeltH * len * 100f:0} cm above the hips bone), "
                + $"{Off * 1000f:0.0} mm off her drawn body ({pts} surface points of {string.Join(", ", names)}); no bag, no strap");
        }

        // ------------------------------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            if (!_ready || _hips == null) return;
            UpdateClasp();
            if (DemoBoot.CaptureDir != null) ScreenCheck();
        }
        void UpdateClasp()
        {
            _clasp.SetPositionAndRotation(_hips.TransformPoint(_anchorL), _hips.rotation * _rotL);
            float k = Mathf.SmoothStep(0f, 1f, _open);
            for (int i = 0; i < 6; i++)
            {
                var b = _blades[i]; if (b == null) continue;
                float mid = (i * 60f + 30f) * Mathf.Deg2Rad; var dirB = new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f);
                b.localRotation = Quaternion.Euler(0f, 0f, 34f * k);
                b.localPosition = dirB * (HoleR * k);
                b.localScale = new Vector3(1f - 0.52f * k, 1f - 0.52f * k, 1f);
            }
            // QF72 (1) first check run: at 1.6 / a halo the open aperture bloomed into a white disc filling the close shot - a small glow
            if (_glowMat != null) _glowMat.SetFloat("_Intensity", 0.5f * k + 0.15f * _flare);
            if (_light != null) _light.intensity = 0.08f * k + _flare * 0.14f;
        }
        float _flare;

        // ------------------------------------------------------------------------------------------ POUCH SMALL (check runs)
        static readonly List<float> _px = new List<float>(); static int _pxFrames, _pxSeen; static float _pxMax;
        static string _fitLine;
        void ScreenCheck()
        {
            if (Time.frameCount % 3 != 0) return;
            string pose = PoseOf(gameObject);
            if (pose != "idle" && pose != "walking" && pose != "running" && pose != "riding" && pose != "climbing" && pose != "jumping" && pose != "aboard, on foot") return;
            var cam = Camera.main; if (cam == null) return;
            _pxFrames++;
            var c = Opening; var sp = cam.WorldToScreenPoint(c); if (sp.z <= 0f || sp.x < 0 || sp.y < 0 || sp.x > cam.pixelWidth || sp.y > cam.pixelHeight) return;
            if (!ChapterCamera.ClearLine(cam.transform.position, c + Normal * 0.01f)) return;
            // its facing matters: seen edge-on it is a sliver; the long axis on screen is its full width
            var a = cam.WorldToScreenPoint(c + cam.transform.right * ClaspR); var b = cam.WorldToScreenPoint(c - cam.transform.right * ClaspR);
            float px = (a - b).magnitude * 720f / Mathf.Max(1f, cam.pixelHeight);
            _pxSeen++; _pxMax = Mathf.Max(_pxMax, px); if (_px.Count < 20000) _px.Add(px);
        }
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
        /// <summary>QF72 (1): replaces QF71's SATCHEL CLEAR (there is no bag to clip any more).</summary>
        public static string ClearSummary()
        {
            if (_pxFrames == 0) return "POUCH SMALL (QF72 1): she was not seen in play";
            var s = new List<float>(_px); s.Sort(); float med = s.Count > 0 ? s[s.Count / 2] : 0f, p95 = s.Count > 0 ? s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.95f))] : 0f;
            bool ok = med <= 24f;
            return $"POUCH SMALL (QF72 1): the clasp is {ClaspR * 200f:0.0} cm across, {ClaspT * 1000f:0} mm thick, {Off * 1000f:0.0} mm off her hip (no bag, no strap); in play {_pxFrames} frames sampled, "
                + $"in view (unblocked) in {_pxSeen}: {med:0.0} px across on a 720-line screen (median), 95 % under {p95:0.0} px, largest {_pxMax:0.0} px - {(ok ? "PASS (easy to miss)" : "CHECK (larger than 24 px - 3 % of the screen height - in a typical frame)")}";
        }
        public static bool AnyChecked => _pxFrames > 0;

        // ------------------------------------------------------------------------------------------ the iris and the draw-in
        public static int Stowed, InSatchel;
        static readonly int PortalId = Shader.PropertyToID("_SevenPortalPlane");
        void PortalPlane(bool on)
        {
            if (on) { var n = Normal; Shader.SetGlobalVector(PortalId, new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, Opening))); }
            else Shader.SetGlobalVector(PortalId, new Vector4(0f, 1f, 0f, 1e6f));
        }
        /// <summary>The crystal's renderers swapped to one portal-clipped crystal material while it passes through the aperture.</summary>
        static Material _portalMat;
        static List<(Renderer r, Material[] m)> PortalOn(Transform crystal)
        {
            if (_portalMat == null)
            {
                _portalMat = Mat("Pouch_CrystalThrough", 0.82f, 0.15f, 0.95f);
                _portalMat.EnableKeyword("_EMISSION"); if (_portalMat.HasProperty("_EmissionColor")) _portalMat.SetColor("_EmissionColor", Color.white * 0.45f);
                if (_portalMat.HasProperty("_PortalClip")) _portalMat.SetFloat("_PortalClip", 1f);
            }
            var l = new List<(Renderer, Material[])>();
            // its glow sprite (a Halo's billboard) goes out while it passes through - given the solid see-through material it drew a
            // big white disc over the frame (Venus's cube, QF72 fast loop)
            var haloRs = new HashSet<Renderer>();
            foreach (var h in crystal.GetComponentsInChildren<Halo>(true)) { if (h.R != null) { haloRs.Add(h.R); h.R.enabled = false; } h.enabled = false; }
            foreach (var lt in crystal.GetComponentsInChildren<Light>(true)) lt.enabled = false;   // and its own light (it lit her hip white from 2 cm)
            foreach (var r in crystal.GetComponentsInChildren<Renderer>(true))
            {
                if (haloRs.Contains(r)) continue;
                if (r is ParticleSystemRenderer) { l.Add((r, null)); r.enabled = false; continue; }
                var ms = r.sharedMaterials; l.Add((r, ms));
                var nm = new Material[ms.Length]; for (int i = 0; i < nm.Length; i++) nm[i] = _portalMat; r.sharedMaterials = nm;
            }
            return l;
        }
        static void PortalOff(List<(Renderer r, Material[] m)> l) { if (l == null) return; foreach (var (r, m) in l) { if (r == null) continue; if (m == null) r.enabled = true; else r.sharedMaterials = m; } }

        IEnumerator Iris(bool open, float secs)
        {
            AudioKit.Play(open ? "pouch_iris_open" : "pouch_iris_close", Opening, 0.5f, 0.04f);
            float a = _open, b = open ? 1f : 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { FlapOpen = Mathf.Lerp(a, b, t); yield return null; }
            FlapOpen = b;
        }
        /// <summary>Her left fingertips go to the clasp and touch it (palm toward it, fingers down onto it).</summary>
        void TouchClasp(SevenTableIK ik)
        {
            var up = Vector3.up; var n = Normal;
            ik.LeftPos = Opening + n * 0.05f + up * 0.06f; ik.LeftW = 1f; ik.LeftPalmN = (-n * 0.8f + Vector3.down * 0.2f).normalized; ik.LeftPalmW = 0.8f;
            ik.LeftFingerDir = (Vector3.down * 0.8f - n * 0.4f).normalized;
        }

        /// <summary>QF72 (1): the crystal in her hands goes into the pouch: her left fingertips touch the clasp, the iris opens into a small
        /// glowing aperture, the crystal is drawn in through it, the look inside, the iris closes. ~5 s.
        /// release: called once her right hand alone holds it (the caller's own hold / carry lets go). cam: the scene's camera.</summary>
        public IEnumerator Stow(Transform crystal, int index, ChapterCamera cam, string prefix, Action release = null, bool closeUp = true)
        {
            var rec = RecordSet.All[Mathf.Clamp(index, 0, RecordSet.All.Length - 1)];
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            if (!_ready && TryFit()) Log($"POUCH (QF72 1): fitted at the {rec.Name}'s take (it had not been yet)");
            if (!_ready || crystal == null) { if (crystal != null) crystal.gameObject.SetActive(false); Log($"IN POUCH (QF72 1) {rec.Name}: FAIL - the pouch was not ready"); yield break; }
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            var fw = Flat(transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            release?.Invoke();
            hold.Release($"the {rec.Name}: her right hand takes it over the top, to the pouch");
            float topOff = RuneSizes.R * 1.05f;
            ik.RightPos = crystal.position + Vector3.up * topOff; ik.RightW = 1f; ik.RightPalmN = Vector3.down; ik.RightPalmW = 1f; ik.RightFingerDir = fw;
            float ease0 = ik.Ease; ik.Ease = 4f;
            TouchClasp(ik); ik.LookPos = Opening; ik.LookW = 0.55f;
            var p0 = crystal.position;
            // where it is held, just out from the aperture (the crystal's own radius + a little), level with it
            var front = Opening + Normal * (RuneSizes.R * 1.6f + 0.05f) + Vector3.up * 0.02f;
            // the side view: her hand at the clasp, the crystal (the first clear framing)
            var mid = Vector3.Lerp(front, Opening, 0.4f);
            if (cam != null) cam.Shot(ClearCam(mid, mid + Normal * 0.75f + fw * 0.55f + Vector3.up * 0.18f, mid + Normal * 0.8f - fw * 0.45f + Vector3.up * 0.22f, mid + fw * 0.95f + Normal * 0.35f + Vector3.up * 0.15f), mid, 0.01f, true, 38f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { crystal.position = Vector3.Lerp(p0, front, Mathf.SmoothStep(0f, 1f, t)); ik.RightPos = crystal.position + Vector3.up * topOff; TouchClasp(ik); yield return null; }
            // the touch: the iris opens into a small glowing aperture; her left hand comes away
            var irisCo = StartCoroutine(Iris(true, 0.55f));
            for (float t = 0f; t < 0.55f; t += Time.deltaTime) { ik.LeftW = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01((t - 0.2f) / 0.35f)); crystal.position = front; ik.RightPos = front + Vector3.up * topOff; yield return null; }
            yield return irisCo;
            ImageGate.Expect(crystal, $"the {rec.Name} held over her pouch's open aperture (side)", 0f, prefix + "_s1");
            yield return CapShot(prefix + "_s1_over_the_pouch_aperture_side");
            // her hand lets it go: it is drawn in through the aperture - into a space far bigger than the opening
            ik.RightW = 0f; ik.RightPalmW = 0f; ik.LeftW = 0f;
            if (cam != null) { var c2 = Opening + Normal * 0.06f; cam.Shot(ClearCam(c2, c2 + Normal * 0.55f + fw * 0.35f + Vector3.up * 0.16f, c2 + Normal * 0.5f - fw * 0.3f + Vector3.up * 0.2f, c2 + fw * 0.6f + Normal * 0.3f + Vector3.up * 0.2f), c2, 0.01f, true, 36f); }
            var swap = PortalOn(crystal); PortalPlane(true);
            AudioKit.Play("energy_point", Opening, 0.4f);
            var inside = Opening - Normal * (RuneSizes.R * 1.6f);
            var r0 = crystal.rotation; bool shot = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                float u = t * t * (3f - 2f * t);
                crystal.position = Vector3.Lerp(front, inside, u) ; crystal.rotation = r0 * Quaternion.Euler(0f, 160f * u, 0f);
                _flare = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI);
                PortalPlane(true);
                if (!shot && t > 0.42f) { shot = true; ImageGate.Expect(_clasp, $"the {rec.Name} slipping into her pouch's aperture (front)", 0f, prefix + "_s2"); StartCoroutine(CapShot(prefix + "_s2_into_the_pouch_front")); }
                yield return null;
            }
            crystal.gameObject.SetActive(false); PortalOff(swap); PortalPlane(false); _flare = 0f;
            InSatchel++; Stowed++;
            if (closeUp) yield return LookInside(index, prefix, crystal);
            ik.LookW = 0f;
            yield return Iris(false, 0.45f);
            ik.Ease = ease0;
            QF30Watch.HoldAllowed = false;
            Log($"IN POUCH (QF72 1) {rec.Name}: her fingertips touched the clasp, the iris opened ({HoleR * 200f:0.0} cm aperture), the crystal was drawn in through it{(closeUp ? ", the look inside showed it in its slot beside the others" : "")}; the iris closed - nothing spawned, nothing left in her hands, nothing worn but the clasp");
        }
        /// <summary>FIN_03_07 / Venus C12: she touches the clasp and the camera looks inside at what she carries (no new crystal).</summary>
        public IEnumerator ShowInside(ChapterCamera cam, string prefix, int highlight = -1)
        {
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            float ease0 = ik.Ease; ik.Ease = 4f; TouchClasp(ik); ik.LookPos = Opening; ik.LookW = 0.5f;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime) { TouchClasp(ik); yield return null; }
            yield return Iris(true, 0.5f);
            ik.LeftW = 0f;
            yield return LookInside(highlight, prefix, null);
            yield return Iris(false, 0.4f);
            ik.LookW = 0f; ik.Ease = ease0;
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
        /// <summary>FIN_05: she takes crystal <paramref name="index"/> out of the pouch's aperture into her right hand; returns it at her hand.</summary>
        public IEnumerator TakeOut(Transform crystal, int index, Action<Vector3> heldAt = null)
        {
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            QF30Watch.HoldAllowed = true;
            float ease0 = ik.Ease; ik.Ease = 4f; TouchClasp(ik);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { TouchClasp(ik); yield return null; }
            yield return Iris(true, 0.45f);
            ik.LeftW = 0f;
            var fw = Flat(transform.forward).normalized;
            // it comes out of the aperture (cut off at its plane until it is through), into the air in front of it, where her hand takes it
            crystal.gameObject.SetActive(true);
            var inside = Opening - Normal * (RuneSizes.R * 1.6f); var outAt = Opening + Normal * (RuneSizes.R * 1.6f + 0.05f) + Vector3.up * 0.02f;
            crystal.position = inside;
            var swap = PortalOn(crystal); PortalPlane(true);
            float topOff = RuneSizes.R * 1.05f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                crystal.position = Vector3.Lerp(inside, outAt, Mathf.SmoothStep(0f, 1f, t)); _flare = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI); PortalPlane(true);
                if (t > 0.5f) { ik.RightPos = crystal.position + Vector3.up * topOff; ik.RightW = 1f; ik.RightPalmN = Vector3.down; ik.RightPalmW = 1f; ik.RightFingerDir = fw; }
                yield return null;
            }
            PortalOff(swap); PortalPlane(false); _flare = 0f;
            hold.Hold(crystal, false, true, $"crystal {index} out of the pouch");
            ik.RightW = 0f; ik.RightPalmW = 0f;
            var irisCo = StartCoroutine(Iris(false, 0.45f));
            var to = transform.position + Vector3.up * 1.12f + fw * 0.32f + Vector3.Cross(Vector3.up, fw) * 0.08f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { crystal.position = Vector3.Lerp(outAt, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            yield return irisCo;
            ik.Ease = ease0;
            QF30Watch.HoldAllowed = false; InSatchel = Mathf.Max(0, InSatchel - 1);
            heldAt?.Invoke(to);
            Log($"OUT OF THE POUCH (QF72 1): crystal {index} ({RecordSet.All[Mathf.Clamp(index, 0, RecordSet.All.Length - 1)].Name}) came out of the clasp's aperture into her right hand");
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
            if (_set == null) _set = SatchelInside.Make(null);
            ChapterUI.HoldObjective(true, "the look inside her pouch");
            try { yield return _set.Play(index, prefix, null, () => _insideHold); }
            finally { ChapterUI.HoldObjective(false, "back from the look inside her pouch"); }
        }
    }

    /// <summary>QF71 (3) / QF72 (1): inside the pouch - bigger on the inside: a roomy space glowing softly round a padded insert with seven
    /// shaped slots (RecordSet's order), the crystals she has in theirs, softly lit; a set of its own far from the level (as Panther's aboard
    /// cuts). The camera comes in through the clasp's open iris (seen from inside, the blades round the frame) and looks down at the insert.</summary>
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
            // QF72 (1): the space round it - far bigger than the opening: a wide bowl that glows softly from within (the saucer's light), rings
            // of light round it at three heights; the close-up never looks past it into the far set's sky
            var wall = M("PouchInside_wall", 0.2f, 0.4f); wall.EnableKeyword("_EMISSION"); if (wall.HasProperty("_EmissionColor")) wall.SetColor("_EmissionColor", Color.white * 0.12f);
            Piece("Space", Room(1.25f, 0.95f, 12), wall).transform.localPosition = Vector3.down * 0.08f;   // twelve flat panels (a smooth bowl failed BLOB PROPS)
            for (int k = 0; k < 3; k++)
            {
                float rr = 0.62f + k * 0.2f;
                var ring = Piece("SpaceLight" + k, Markers.RingMesh(rr - 0.006f, rr + 0.006f, 0f), Markers.Additive(0.55f - k * 0.12f));
                ring.transform.localPosition = Vector3.up * (0.02f + k * 0.16f);
            }
            // the bed the insert rests on: a soft glowing pool under it
            var pool = Piece("InsertPool", Markers.DiscMesh(4f * Pitch * 0.62f, 48), Markers.Additive(0.09f)); pool.transform.localPosition = Vector3.down * 0.05f;
            // the clasp's iris seen from inside: the blades open round the way in (the camera passes down through it)
            _iris = new GameObject("WayIn").transform; _iris.SetParent(transform, false); _iris.localPosition = new Vector3(0.06f, 0.72f, -0.36f);
            var irisMat = M("PouchInside_iris", 0.3f, 0.6f); irisMat.SetFloat("_Metallic", 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * 60f, a1 = a0 + 58f; var blade = Piece("WayInBlade" + i, Annulus(0.085f, 0.42f, a0, a1, 10), irisMat); blade.transform.SetParent(_iris, false);
                blade.transform.localRotation = Quaternion.Euler(0f, 6f * i, 0f); blade.transform.localPosition = Vector3.up * (0.002f * i);
            }
            var edge = Piece("WayInEdge", Markers.RingMesh(0.083f, 0.09f, 0f), Markers.Additive(0.8f)); edge.transform.SetParent(_iris, false); edge.transform.localPosition = Vector3.down * 0.002f;
            _key = new GameObject("Key").AddComponent<Light>(); _key.transform.SetParent(transform, false); _key.transform.localPosition = new Vector3(-0.3f, 0.9f, -0.5f); _key.transform.LookAt(transform.position);
            _key.type = LightType.Spot; _key.spotAngle = 70f; _key.range = 3f; _key.intensity = 1.1f; _key.color = Color.white; _key.shadows = LightShadows.Soft;
            var camGo = new GameObject("InsideCam"); camGo.transform.SetParent(transform, false); _cam = camGo.AddComponent<Camera>(); _cam.enabled = false;
        }
        Transform _iris;
        /// <summary>A twelve-sided room (radius r, height h): flat floor and flat wall panels leaning out a little, inner faces only.</summary>
        static Mesh Room(float r, float h, int n)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var nr = new List<Vector3>();
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2f / n, a1 = (k + 1) * Mathf.PI * 2f / n;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                // floor wedge (facing up)
                int b = v.Count; v.Add(Vector3.zero); v.Add(p0 * r * 0.8f); v.Add(p1 * r * 0.8f); nr.Add(Vector3.up); nr.Add(Vector3.up); nr.Add(Vector3.up); t.Add(b); t.Add(b + 2); t.Add(b + 1);
                // wall panel (facing in), from the floor's edge up and out
                var q0 = p0 * r * 0.8f; var q1 = p1 * r * 0.8f; var q2 = p1 * r + Vector3.up * h; var q3 = p0 * r + Vector3.up * h;
                var nn = Vector3.Cross(q1 - q0, q3 - q0).normalized; var mid = (q0 + q2) * 0.5f; if (Vector3.Dot(nn, new Vector3(0f, h * 0.5f, 0f) - mid) < 0f) nn = -nn;
                b = v.Count; v.Add(q0); v.Add(q1); v.Add(q2); v.Add(q3); for (int i = 0; i < 4; i++) nr.Add(nn);
                if (Vector3.Dot(Vector3.Cross(q1 - q0, q2 - q0), nn) > 0f) { t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); }
                else { t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2); }
            }
            var m = new Mesh { name = "PouchInside_Space" }; m.SetVertices(v); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>A wide bowl (radius r, height h), inner face only (seen from inside).</summary>
        static Mesh Bowl(float r, float h, int seg, int rings)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= rings; j++) for (int k = 0; k <= seg; k++)
                {
                    float a = j / (float)rings * Mathf.PI * 0.5f, b = k / (float)seg * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(b) * Mathf.Sin(a) * r, h - Mathf.Cos(a) * h + 0f, Mathf.Sin(b) * Mathf.Sin(a) * r) - Vector3.up * 0f);
                }
            for (int j = 0; j < rings; j++) for (int k = 0; k < seg; k++) { int a = j * (seg + 1) + k, b = a + 1, c = a + seg + 1, d = c + 1; t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d); }
            // flipped to the inside: the bowl rises from the floor at its centre (y 0) to its rim (y h)
            var m = new Mesh { name = "PouchInside_Space" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            var nr = m.normals; var cen = new Vector3(0f, h * 1.2f, 0f); for (int i = 0; i < nr.Length; i++) if (Vector3.Dot(nr[i], cen - v[i]) < 0f) { nr[i] = -nr[i]; }
            bool flip = Vector3.Dot(Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]), cen - v[t[0]]) < 0f;
            if (flip) { for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; } m.SetTriangles(t, 0); }
            m.normals = nr; m.RecalculateBounds(); return m;
        }
        /// <summary>A flat sector of a ring (y up), both faces on their own vertices.</summary>
        static Mesh Annulus(float r0, float r1, float a0, float a1, int seg)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int b0 = v.Count; var nn = side == 0 ? Vector3.up : Vector3.down;
                for (int k = 0; k <= seg; k++) { float a = Mathf.Lerp(a0, a1, k / (float)seg) * Mathf.Deg2Rad; float inner = r0 * (1f + 0.35f * (k / (float)seg)); v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * inner); v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r1); n.Add(nn); n.Add(nn); }
                for (int k = 0; k < seg; k++) { int q = b0 + k * 2; if (side == 0) { t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); t.Add(q + 2); } else { t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q + 1); t.Add(q + 2); t.Add(q + 3); } }
            }
            var m = new Mesh { name = "PouchInside_Blade" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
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
            // QF72 (1): the camera comes in through the iris (k 0..0.25: from above the way in down past it), then settles over the insert
            void Cam(float k)
            {
                if (main == null) return;
                var look = transform.position + new Vector3(0f, 0.02f, -0.01f);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.3f));
                var a = transform.position + new Vector3(0.06f, 0.98f, -0.47f); var b = transform.position + new Vector3(0.07f, 0.70f, -0.36f); var c = transform.position + new Vector3(0.08f, 0.66f, -0.34f);
                main.transform.position = k < 0.3f ? Vector3.Lerp(a, b, e) : Vector3.Lerp(b, c, (k - 0.3f) / 0.7f);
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
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { g.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); g.Rotate(0f, 30f * Time.deltaTime, 0f, Space.World); Cam(t * 0.5f); if (t > 0.55f && t - Time.deltaTime / 0.9f <= 0.55f) { ImageGate.Expect(g, $"the {RecordSet.All[index].Name} settling into its slot in her pouch, beside {lit} other(s)", 0f, prefix + "_c_insert"); StartCoroutine(Sh(prefix + "_c_insert_into_its_slot_in_the_pouch")); } yield return null; }
                g.position = to; AudioKit.Play("release_click", null, 0.45f);
                _slotGlow[index].sharedMaterial = Markers.Additive(0.28f);
            }
            else
            {
                ImageGate.ExpectPoint(transform.position, $"the crystals in her pouch ({have} of 7)", 0f, prefix + "_c_insert");
                for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Cam(t); yield return null; }
                yield return Sh(prefix + "_c_insert_inside_the_pouch");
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
            Log($"IN POUCH (QF72 1) look inside: {have} of 7 crystals in their slots{(index >= 0 ? $" (the {RecordSet.All[index].Name} new)" : "")}, {7 - have} slot(s) empty and dark; the ripple ran through {order.Count} in {rip:0.0} s");
            gameObject.SetActive(false);
            if (main != null) { main.transform.SetPositionAndRotation(camPos0, camRot0); main.fieldOfView = fov0; main.nearClipPlane = clip0; }
            if (cc != null) cc.enabled = ccWas; if (sc != null) sc.enabled = scWas;
            if (atmo != null) { atmo.DistanceDensity = d0; atmo.MaxFog = m0; atmo.GroundDensity = g0; atmo.ValleyDensity = v0; }
        }
        static IEnumerator Sh(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }
    }
}
