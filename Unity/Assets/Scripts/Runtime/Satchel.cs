using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF73 (1, Dan: just a plain pocket): her right hip POCKET - the one place her crystals are kept, bigger on the inside than the outside.
    ///  - Outside: nothing but a hair-thin pocket seam in her outfit at the side of her right hip (no clasp, no iris, no opening or closing,
    ///    no sound of one).
    ///  - <see cref="Stow"/>: her RIGHT hand alone carries the crystal down beside her right hip and pushes it in - a short down-and-in, like
    ///    pocketing keys - and it disappears through the pocket's mouth (the DissolveLit shader's _PortalClip). Her left arm only hangs.
    ///    Then the look inside (<see cref="SatchelInside"/>). QF71 / QF72 had her LEFT hand cross her body to the right hip to lift the flap /
    ///    touch the clasp: that arm went through her own waist every time (tested by nothing: see <see cref="SelfClip"/>).
    ///  - <see cref="TakeOut"/> (FIN_05): the same motion backwards, the same one hand.
    ///  - The arm is solved HERE, after the animator, the table IK and the holds (order 280): the crystal rides in her palm.
    ///  - <see cref="PocketGlow"/> (FIN_04): light through the cloth from inside.
    /// The class keeps QF71's name (Satchel) so every chapter's take calls it as before.
    /// </summary>
    [DefaultExecutionOrder(280)]
    public class Satchel : MonoBehaviour
    {
        /// <summary>Where the pocket's mouth is: height above the hips bone (fraction of hips-to-neck), the direction out of her body (right, forward).</summary>
        public static float BeltH = -0.06f; public static Vector2 BeltDir = new Vector2(0.97f, 0.24f);
        const float Off = 0.0015f;
        public static readonly List<Satchel> All = new List<Satchel>();
        /// <summary>-oldstow (check runs): her left hand crosses to the right hip as it did in QF71 / QF72 - SELF CLIP must FAIL on it.</summary>
        /// <summary>QF75 (3): QF73's arm (the elbow thrown out sideways), for proving ELBOW NATURAL.</summary>
        public static readonly bool OldElbow = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldelbow") >= 0;
        /// <summary>-elbow back,out,downOut,turn,beside,rest,wrist,restOut,upright,fingersOut: where her elbow points (check runs; to tune without a build).</summary>
        static readonly float[] Elb = ElbowArgs();
        static float[] ElbowArgs()
        {
            var d = new[] { 0.50f, 0.46f, 0.30f, 10f, 0.0f, 0.0f, 35f, 0.08f, 22f, 0.25f }; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-elbow"); if (i < 0 || i + 1 >= a.Length) return d;
            var p = a[i + 1].Split(','); for (int k = 0; k < d.Length && k < p.Length; k++) if (float.TryParse(p[k], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) d[k] = v;
            return d;
        }
        public static readonly bool OldStow = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldstow") >= 0;
        public static Satchel Of(GameObject seven)
        {
            if (seven == null) return null;
            var s = seven.GetComponent<Satchel>(); if (s == null) s = seven.AddComponent<Satchel>();
            return s;
        }
        public static Satchel Find(Component c) => c != null ? c.GetComponentInParent<Satchel>() : null;

        Animator _an; Transform _hips, _spine, _chest, _neck, _lUL, _rUL;
        Transform _root, _mouth; Light _glow; Halo _halo; Material _seamMat;
        bool _ready; Vector3 _anchorL; Quaternion _rotL;
        public bool Ready => _ready;
        /// <summary>Her right arm is at the pocket: it never counts for the wall push (her whole body slid 25 cm aside in mid-motion).</summary>
        public float Fill;                                    // a soft fill light on her while she pockets it (a dark place only)
        public bool ArmBusy => _armW > 0.001f;
        /// <summary>Out of her body at the pocket (world).</summary>
        public Vector3 Normal => _mouth != null ? _mouth.forward : transform.right;
        /// <summary>The pocket's mouth (world), on her drawn hip.</summary>
        public Vector3 Opening => _mouth != null ? _mouth.position : transform.position + Vector3.up;

        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log(s); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // QF71: the fit restarts whenever she is switched on again - a scene that hid her during its first frames (Venus's arrival) stopped
        // the first try for good
        bool _fitting, _built;
        void OnEnable() { if (!All.Contains(this)) All.Add(this); if (!_ready && !_fitting && isActiveAndEnabled) StartCoroutine(Setup()); }
        void OnDisable() { All.Remove(this); _fitting = false; _armW = 0f; _inHand = null; }
        IEnumerator Setup()
        {
            _fitting = true;
            for (int i = 0; i < 3 && (_an == null || !_an.isHuman); i++) { _an = GetComponentInChildren<Animator>(); yield return null; }
            if (_an == null || !_an.isHuman) { _fitting = false; Log("POCKET (QF73 1): no humanoid animator on " + name + " - none"); yield break; }
            yield return new WaitForEndOfFrame();        // her pose as drawn this frame
            TryFit(); _fitting = false;
        }
        bool TryFit()
        {
            if (_ready) return true;
            if (_an == null || !_an.isHuman) _an = GetComponentInChildren<Animator>();
            if (_an == null || !_an.isHuman) return false;
            try { if (!_built) { Build(); _built = true; } Fit(); _ready = true; }
            catch (Exception e) { Log("POCKET (QF73 1): could not be fitted on " + name + ": " + e.Message); }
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
            _neck = B(HumanBodyBones.Neck); _lUL = B(HumanBodyBones.LeftUpperLeg); _rUL = B(HumanBodyBones.RightUpperLeg);
            if (_chest == null) _chest = _spine;
            // the root sits under her root (scale 1) and is posed from her hips bone every frame (a Mixamo hips bone can carry a 0.01 scale)
            _root = new GameObject("Pouch").transform; _root.SetParent(transform, false);
            _mouth = new GameObject("Pouch_Mouth").transform; _mouth.SetParent(_root, false);
            _glow = new GameObject("Pouch_Glow").AddComponent<Light>(); _glow.transform.SetParent(_mouth, false); _glow.transform.localPosition = new Vector3(0f, -0.03f, 0.10f);
            _glow.type = LightType.Point; _glow.color = Color.white; _glow.range = 0.36f; _glow.intensity = 0f; _glow.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------------------------------ fit to her drawn body
        List<Vector3> _skin;
        void BakeSkin()
        {
            _skin = new List<Vector3>();
            var arms = new List<(Vector3 a, Vector3 b)>();
            foreach (var pr in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleDistal), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand), (HumanBodyBones.RightHand, HumanBodyBones.RightMiddleDistal) })
            { var a = B(pr.Item1); var b = B(pr.Item2); if (a != null && b != null) arms.Add((a.position, b.position)); }
            var c = _hips.position;
            foreach (var smr in _an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                string nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue;
                var m = new Mesh(); smr.BakeMesh(m, true); var mx = smr.transform.localToWorldMatrix;
                // QF73: an arm's vertices by their bone - her hand hangs right beside the pocket (its fingers were fitted as her hip in Venus,
                // Europa and Mars, and the pocket stood 20 cm out from her)
                var lvs = m.vertices; bool[] armV = null; var bw = smr.sharedMesh.isReadable ? smr.sharedMesh.boneWeights : null;
                if (bw != null && bw.Length == lvs.Length)
                {
                    var ls = B(HumanBodyBones.LeftUpperArm); var rs = B(HumanBodyBones.RightUpperArm); var bones = smr.bones; var isArm = new bool[bones.Length];
                    for (int i = 0; i < bones.Length; i++) isArm[i] = bones[i] != null && ((ls != null && bones[i].IsChildOf(ls)) || (rs != null && bones[i].IsChildOf(rs)));
                    armV = new bool[lvs.Length]; for (int i = 0; i < lvs.Length; i++) armV[i] = isArm[bw[i].boneIndex0] || (bw[i].weight1 > 0.2f && isArm[bw[i].boneIndex1]);
                }
                for (int vi = 0; vi < lvs.Length; vi++)
                {
                    if (armV != null && armV[vi]) continue; var lv = lvs[vi];
                    var w = mx.MultiplyPoint3x4(lv); if ((w - c).sqrMagnitude > 0.16f) continue;
                    bool arm = false; foreach (var (a, b) in arms) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(w - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); if ((w - (a + ab * t)).magnitude < 0.05f) { arm = true; break; } }
                    if (!arm) _skin.Add(w);
                }
                Destroy(m);
            }
        }
        /// <summary>Her drawn surface along dir from p (the furthest vertex within 1.4 cm of the line); -1 = none there.</summary>
        float SkinAlong(Vector3 p, Vector3 dir)
        {
            float best = -1f; foreach (var w in _skin) { var d = w - p; float k = Vector3.Dot(d, dir); if (k > best && (d - dir * k).sqrMagnitude < 0.014f * 0.014f) best = k; }
            return best;
        }
        void Fit()
        {
            Frame(out var o, out var r, out var u, out var f, out float len); BakeSkin();
            var dir = (r * BeltDir.x + f * BeltDir.y).normalized;
            var p = o + u * (BeltH * len); float best = SkinAlong(p, dir); if (best < 0f) best = 0.15f;
            var at = p + dir * (best + Off);
            _anchorL = _hips.InverseTransformPoint(at); _rotL = Quaternion.Inverse(_hips.rotation) * Quaternion.LookRotation(dir, u);
            UpdateMouth();
            // the pocket's seam: a hair-thin dark line in the cloth, slanting down and back as a side pocket's does, every point on her skin
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); const int K = 14; var inv = _mouth.worldToLocalMatrix; int got = 0;
            for (int k = 0; k <= K; k++)
            {
                float s = k / (float)K - 0.5f; float ang = Mathf.Lerp(34f, -6f, k / (float)K);                 // toward her front at the top
                var pp = p + u * (-0.09f * s + 0.005f); var q = Vector3.ProjectOnPlane(Quaternion.AngleAxis(-ang, u) * dir, u).normalized;
                float b2 = SkinAlong(pp, q); if (b2 > 0f) got++; else b2 = best;
                var w = pp + q * (b2 + Off); float th = 0.0011f * Mathf.Sin(Mathf.Clamp01((s + 0.5f) * 0.94f + 0.03f) * Mathf.PI) + 0.0003f; var side = Vector3.Cross(q, u).normalized;
                v.Add(inv.MultiplyPoint3x4(w + side * th)); v.Add(inv.MultiplyPoint3x4(w - side * th)); n.Add(inv.MultiplyVector(q).normalized); n.Add(inv.MultiplyVector(q).normalized);
            }
            for (int k = 0; k < K; k++) { int q = k * 2; var c = Vector3.Cross(v[q + 1] - v[q], v[q + 2] - v[q]); if (Vector3.Dot(c, n[q]) >= 0f) { t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); t.Add(q + 2); } else { t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q + 1); t.Add(q + 2); t.Add(q + 3); } }
            if (got > K / 2)
            {
                var sm = new Mesh { name = "Pouch_Seam" }; sm.SetVertices(v); sm.SetNormals(n); sm.SetTriangles(t, 0); sm.RecalculateBounds();
                _seamMat = Mat("Pouch_seam", 0.05f, 0f, 0.2f); Part(_mouth, "Pouch_Seam", sm, _seamMat);
            }
            Log($"POCKET (QF73 1) on {name}: the right hip pocket's mouth {BeltH * len * 100f:0} cm above the hips bone, on her drawn body ({_skin.Count} points), {best * 100f:0.0} cm out from her middle, a 2 mm seam ({got} of {K + 1} points on the skin); no clasp, no iris");
            _skin = null;
        }

        // ------------------------------------------------------------------------------------------ every frame
        void UpdateMouth() { _mouth.SetPositionAndRotation(_hips.TransformPoint(_anchorL), _hips.rotation * _rotL); }
        void LateUpdate()
        {
            if (!_ready || _hips == null) return;
            UpdateMouth();
            if (_portalOn) PortalPlane(true);
            ArmLate();
            GlowLate();
        }

        // ------------------------------------------------------------------------------------------ through the pocket's mouth
        static readonly int PortalId = Shader.PropertyToID("_SevenPortalPlane");
        void PortalPlane(bool on)
        {
            _portalOn = on;
            if (on) { var n = MouthN; Shader.SetGlobalVector(PortalId, new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, Opening))); }
            else Shader.SetGlobalVector(PortalId, new Vector4(0f, 1f, 0f, 1e6f));
        }
        /// <summary>The crystal's renderers swapped to one portal-clipped crystal material while it passes through the pocket's mouth.</summary>
        static Material _portalMat;
        static List<(Renderer r, Material[] m)> PortalOn(Transform crystal)
        {
            if (_portalMat == null)
            {
                _portalMat = Mat("Pouch_CrystalThrough", 0.82f, 0.05f, 0.35f);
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

        // ------------------------------------------------------------------------------------------ the pocketing arm (her right, only)
        float _armW, _glueW; Vector3 _palmAt, _palmN = Vector3.down, _finger = Vector3.forward; Transform _inHand; HandHold.Surface _surf; float _curl;
        // QF73 (rc33): the scene code runs BEFORE the wall push moves her (ChapterSevenWalls, up to 25 cm), the arm after it: every target
        // beside her hip rides with her. rc32 kept them where her hip was without the push, so 13 cm of push put her hand in her hip.
        Vector3 _palmRoot, _cryAt, _cryRoot, _lateRoot; float _palmRide, _cryRide; bool _crySet, _portalOn;
        /// <summary>The palm's target; ride = how much of it moves with her body (0 = a place in the world, 1 = beside her hip).</summary>
        void PalmTo(Vector3 at, float ride) { _palmAt = at; _palmRide = ride; _palmRoot = transform.position; }
        /// <summary>The crystal's own place while the palm doesn't hold it.</summary>
        void CryTo(Vector3 at, float ride) { _cryAt = at; _cryRide = ride; _cryRoot = transform.position; _crySet = true; if (_inHand != null) _inHand.position = Vector3.Lerp(at, After(at), ride); }
        /// <summary>A place as drawn last frame (her body pushed) as this frame's scene code sees it (the push not yet applied).</summary>
        Vector3 Before(Vector3 w) { var d = transform.position - _lateRoot; return _lateRoot != Vector3.zero && d.magnitude < 0.35f ? w + d : w; }
        /// <summary>The other way: where it will be drawn, by last frame's push (the old hold's hands read the crystal before <see cref="ArmLate"/>).</summary>
        Vector3 After(Vector3 w) { var d = _lateRoot - transform.position; return _lateRoot != Vector3.zero && d.magnitude < 0.35f ? w + d : w; }
        /// <summary>A target as it stands with her body where it is now.</summary>
        Vector3 PalmNow => _palmAt + (transform.position - _palmRoot) * _palmRide;
        /// <summary>The crystal's centre from the palm: its own thickness along the palm's normal.</summary>
        float Reach(Vector3 n) => _surf != null ? _surf.Along(-n) + 0.004f : RuneSizes.R;
        float _wider;                                                 // the cube (flat faces, her leaning into Venus's pose): the elbow a little further out, off her ribs
        /// <summary>The crystal in her hand rides with her body when a wall moves her - before the hold's hands go to it (they reached for where it had been a frame ago).</summary>
        public void RideCrystal() { if (_inHand != null && _crySet) _inHand.position = _cryAt + (transform.position - _cryRoot) * _cryRide; }
        void ArmLate()
        {
            _lateRoot = transform.position; var palmAt = PalmNow; RideCrystal();
            if (_armW <= 0.001f && _inHand == null || _an == null) return;
            var h = B(HumanBodyBones.RightHand); var sh = B(HumanBodyBones.RightUpperArm); if (h == null || sh == null) return;
            var fw = Flat(transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            // her other arm just hangs: the idle rests its fingers a few mm in her thigh - the whole arm a little out, eased back with the rest
            var lu = B(HumanBodyBones.LeftUpperArm); var lh = B(HumanBodyBones.LeftHand);
            if (!OldStow && lu != null && lh != null) { float hang = Mathf.InverseLerp(0.30f, 0.45f, lu.position.y - lh.position.y); lu.rotation = Quaternion.AngleAxis(-5f * hang * Mathf.SmoothStep(0f, 1f, _inHand != null ? 1f : _armW), fw) * lu.rotation; }
            // the elbow: out to the side while the crystal is still in front of her (clear of her ribs), back and low once her hand is down by her hip
            float down = Mathf.Clamp01(Mathf.InverseLerp(0.22f, 0.42f, sh.position.y - palmAt.y));
            var pole = sh.position - fw * Mathf.Lerp(0.25f, 0.6f, down) + rt * Mathf.Lerp(0.85f, 0.26f, down) - Vector3.up * 0.45f;
            float w = Mathf.SmoothStep(0f, 1f, _armW); ArmNatural.Owns = w > 0.5f;
            var rig = OldElbow ? null : ArmNatural.Of(_an);
            if (rig != null && rig.Ok)
            {
                // QF75 (3): her elbow behind her and a little out, folding only forward, the upper arm by her side; her chest turns a few
                // degrees toward the pocket; her fingers follow her forearm
                if (_spine != null) _spine.rotation = Quaternion.AngleAxis(-Elb[8] * w * down, rt) * _spine.rotation;       // she straightens up to reach it (her idle leans forward: the hand was behind her shoulder)
                if (_chest != null) _chest.rotation = Quaternion.AngleAxis(Elb[3] * w * Mathf.Lerp(0.4f, 1f, down), Vector3.up) * _chest.rotation;
                // while a big crystal is still in front of her, before it goes down: her elbow was only 16 degrees out, brushing her ribs as she breathed
                var low = B(HumanBodyBones.RightLowerArm); float len = low != null ? Vector3.Distance(sh.position, low.position) + Vector3.Distance(low.position, h.position) : 0.5f;
                float still = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.80f, 0.95f, Vector3.Distance(sh.position, palmAt) / len)) * (1f - down); ArmNatural.Note = $"down {down:0.00} reach {Vector3.Distance(sh.position, palmAt) / len:0.00} still {still:0.00}";
                pole = sh.position - fw * Mathf.Lerp(0.3f, Elb[0], down) + rt * (Mathf.Lerp(Elb[1], Elb[2], down) + _wider * (1f - down * 0.5f) + (_wider - 0.04f) * 1.8f * still) - Vector3.up * (Mathf.Lerp(0.5f, 0.25f, down) - (_wider - 0.04f) * 1.8f * still);
                // the big crystals (the cube, the sphere): the elbow a few cm further out while the pocket takes the arm over, eased in (rc35 run A: her upper arm 9 mm in her ribs for two frames)
                float more = (_wider - 0.04f) * 0.35f * Mathf.SmoothStep(0f, 1f, _armW * 3.5f);
                if (w < 0.999f) ArmNatural.Align(rig, 1f, rt, fw, more);             // where it starts from (the hold she had it in) is a natural arm too
                Quaternion u0 = rig.U.localRotation, l0 = rig.L.localRotation, h0 = rig.H.localRotation; var finger = _finger; var q = h.rotation; var wrist = h.position;
                for (int pass = 0; pass < 4; pass++)
                {
                    if (!HandHold.Palm(_an, true, out var pc, out _, out _)) return;
                    // the fingers decide (they follow the forearm); the palm turns round them as near as it can to what it holds
                    var n = Vector3.ProjectOnPlane(_palmN, finger).normalized; if (n.sqrMagnitude < 0.01f) n = _palmN;
                    q = HandHold.HandRotation(_an, true, n, finger);
                    var at = _surf != null && _glueW > 0f ? palmAt + (_palmN - n) * Reach(_palmN) : palmAt;          // (the crystal stays on its way)
                    wrist = at - q * Quaternion.Inverse(h.rotation) * (pc - h.position);
                    ArmNatural.Solve(rig, wrist, pole, q, 1f);
                    var fore = (h.position - rig.L.position).normalized; finger = Vector3.RotateTowards(fore, _finger, Elb[6] * Mathf.Deg2Rad, 0f);      // a wrist bends this much at ease
                }
                if (w < 0.999f)
                {
                    // on its way there: the hand goes from where it was to where it is wanted and the arm is solved for it (turning the joints
                    // half way between the two poses lifted the elbow over her shoulder or drew it into her ribs for a frame)
                    rig.U.localRotation = u0; rig.L.localRotation = l0; rig.H.localRotation = h0;
                    // (an empty hand leaves / comes back to the idle's place, its fingers brushing her thigh: a few mm further out on the way)
                    var clear = _inHand == null ? rt * 0.012f * Mathf.Min(1f, w * 8f) * (1f - w) : Vector3.zero;
                    ArmNatural.Solve(rig, Vector3.Lerp(h.position, wrist, w) + clear, pole, Quaternion.Slerp(h.rotation, q, w), 1f);
                    ArmNatural.Align(rig, 1f - w, rt, fw, more);
                }
            }
            else for (int pass = 0; pass < 2; pass++)
            {
                if (!HandHold.Palm(_an, true, out var pc, out _, out _)) return;
                var q = HandHold.HandRotation(_an, true, _palmN, _finger);
                var off = q * Quaternion.Inverse(h.rotation) * (pc - h.position);
                HandHold.ArmTo(_an, true, palmAt - off, pole, w); h.rotation = Quaternion.Slerp(h.rotation, q, w);
            }
            if (_inHand != null)
            {
                if (_glueW > 0f && HandHold.Palm(_an, true, out var pc2, out var pn, out _)) _inHand.position = Vector3.Lerp(_inHand.position, pc2 + pn * Reach(_palmN), _glueW);
                if (_surf != null && _curl > 0f) HandHold.CurlTo(_an, true, _surf, _curl * w);
            }
        }
        static HandHold.Surface SurfaceOf(Transform c)
        {
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.GetComponent<Halo>() != null || mf.sharedMesh.vertexCount <= 8 || mf.sharedMesh.vertexCount > 1500) continue;
                return new HandHold.Surface(mf.transform, mf.sharedMesh);
            }
            return new HandHold.Surface(c, RuneSizes.R / Mathf.Max(0.01f, c.lossyScale.x));
        }

        // the pocket's mouth as a plane the crystal goes through: leaning (it slips down and in), through the mouth
        Vector3 MouthN => (Normal * 0.86f + Vector3.up * 0.5f).normalized;
        Vector3 Beside => Opening + Normal * (OldElbow ? 0.145f : 0.12f) + Vector3.up * (OldElbow ? 0.10f : Elb[4]);          // the crystal's centre, held beside her hip
        Vector3 Within => Opening - Normal * 0.125f - Vector3.up * 0.06f;          // and inside, past the plane
        Vector3 PalmIn => (-Normal * 0.97f - Vector3.up * 0.12f).normalized;       // her palm faces her hip
        Vector3 FingersDown => (Vector3.down + Flat(transform.forward).normalized * 0.16f + Normal * (OldElbow ? 0f : Elb[9])).normalized;
        Vector3 HandRest => Opening + Normal * (OldElbow ? 0.066f : Elb[7]) + Vector3.up * (OldElbow ? 0.025f : Elb[5]);        // where her palm stops: flat by the pocket, not in her hip
        static Vector3 Bez(Vector3 a, Vector3 c, Vector3 b, float t) => Vector3.Lerp(Vector3.Lerp(a, c, t), Vector3.Lerp(c, b, t), t);
        Vector3 Round(Vector3 rt, Vector3 fw) => OldElbow ? Opening + rt * 0.24f + fw * 0.24f + Vector3.up * 0.18f : Opening + rt * 0.17f + fw * 0.25f + Vector3.up * 0.17f;

        /// <summary>QF73 (1): the crystal in her hands goes into her right hip pocket: her right hand alone takes it, carries it down beside her
        /// hip and slips it in; the look inside. ~2.2 s + the look. release: the caller's own carry lets go. cam: the scene's camera.</summary>
        public IEnumerator Stow(Transform crystal, int index, ChapterCamera cam, string prefix, Action release = null, bool closeUp = true)
        {
            index = Mathf.Clamp(index, 0, RecordSet.All.Length - 1); var rec = RecordSet.All[index]; _wider = index == 1 ? 0.15f : index == 6 ? 0.12f : 0.04f;
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            if (!_ready && TryFit()) Log($"POCKET (QF73 1): fitted at the {rec.Name}'s take (it had not been yet)");
            if (!_ready || crystal == null) { if (crystal != null) crystal.gameObject.SetActive(false); Log($"IN POCKET (QF73 1) {rec.Name}: FAIL - the pocket was not ready"); yield break; }
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            bool ha = QF30Watch.HoldAllowed; QF30Watch.HoldAllowed = true;
            var fw = Flat(transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            release?.Invoke(); CrystalWatch.Carry(crystal, true);
            Log($"POCKETING (QF73 1) {rec.Name}: her right hand takes it down to her right hip pocket");
            SelfClip.Begin(_an, $"the {rec.Name} into her pocket ({prefix})");
            ik.LookPos = Opening; ik.LookW = 0.45f;
            // her whole upper body from her right side, the crystal and the pocket in it
            var feet = transform.position; var look = feet + Vector3.up * 1.17f + rt * 0.1f;
            SeeHer(rt, fw); if (cam != null) cam.Shot(ClearCam(look, look + rt * 1.55f + fw * 0.95f + Vector3.up * 0.12f, look + rt * 1.85f + fw * 0.2f + Vector3.up * 0.12f, look + rt * 0.9f + fw * 1.6f + Vector3.up * 0.12f, look + fw * 1.85f + rt * 0.35f + Vector3.up * 0.12f, look + rt * 1.2f + fw * 0.7f + Vector3.up * 0.1f), look, 0.01f, true, 42f); _alsoSee.Clear();
            var p0 = Before(crystal.position); _crySet = false; _inHand = crystal; _surf = SurfaceOf(crystal); _glueW = 0f; _curl = 1f;
            var side = (-rt * 0.9f - fw * 0.1f - Vector3.up * 0.15f).normalized;                    // her palm against its right side
            Light fill = null; if (Fill > 0f) { fill = new GameObject("QF73_PocketFill").AddComponent<Light>(); fill.type = LightType.Point; fill.color = Color.white; fill.range = 4.5f; fill.intensity = Fill; fill.shadows = LightShadows.None; fill.transform.position = feet + Vector3.up * 1.9f + rt * 1.3f + fw * 1.0f; }
            bool letGo = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                _armW = OldElbow ? 1f : Mathf.Clamp01(t / 0.35f); _palmN = side; _finger = (fw + Vector3.up * 0.1f).normalized; PalmTo(p0 - side * Reach(side), 1f); CryTo(p0, 1f); _glueW = Mathf.Clamp01((t - 0.7f) / 0.3f);
                // the hold before it lets go only once the pocket arm has the whole arm (its elbow drew into her ribs in between: SELF CLIP)
                if (t > 0.4f && !letGo) { letGo = true; hold.Release($"the {rec.Name}: her right hand takes it, down to her pocket"); ik.RightW = 0f; ik.RightPalmW = 0f; ik.LeftW = 0f; ik.LeftPalmW = 0f; }
                if (OldStow) OldLeft(ik); yield return null;
            }
            _armW = 1f; _glueW = 1f;
            // down beside her hip
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t); var c = Bez(p0, Round(rt, fw), Beside, u);
                _palmN = Vector3.Slerp(side, PalmIn, u).normalized; _finger = Vector3.Slerp(fw, FingersDown, u).normalized; PalmTo(c - _palmN * Reach(_palmN), 1f); CryTo(c, 1f);
                if (OldStow) OldLeft(ik); yield return null;
            }
            ImageGate.Expect(crystal, $"the {rec.Name} in her right hand beside her pocket", 0f, prefix + "_s1");
            yield return Two(prefix + "_s1_at_her_pocket", crystal, $"the {rec.Name} in her right hand beside her pocket (front)", rt, fw);
            // down and in: it slips through the pocket's mouth, her hand pushing after it until her palm lies by the pocket
            var swap = PortalOn(crystal); var r0 = crystal.rotation; bool shot = false; _glueW = 0f; bool stopped = false; var c0 = Before(crystal.position);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                float u = t * t * (3f - 2f * t); var c = Vector3.Lerp(Vector3.Lerp(c0, Beside, u), Within, u);
                CryTo(c, 1f); crystal.rotation = r0; PortalPlane(true);
                _palmN = PalmIn; _finger = FingersDown; _curl = Mathf.Min(_curl, Mathf.Clamp01(1f - t * 2f));
                var want = c - _palmN * Reach(_palmN); if (Vector3.Dot(want - HandRest, Normal) <= 0f) stopped = true;
                if (!stopped) PalmTo(want, 1f); else { PalmTo(Vector3.Lerp(PalmNow, HandRest, 1f - Mathf.Exp(-14f * Time.deltaTime)), 1f); _curl = 0f; }
                if (OldStow) OldLeft(ik);
                if (!shot && t > 0.5f) { shot = true; ImageGate.Expect(transform, $"7 slipping the {rec.Name} into her pocket", 0f, prefix + "_s2"); yield return Two(prefix + "_s2_into_her_pocket", transform, $"7 slipping the {rec.Name} into her pocket (front)", rt, fw); }
                yield return null;
            }
            crystal.gameObject.SetActive(false); crystal.rotation = r0; PortalOff(swap); PortalPlane(false); _inHand = null; _crySet = false; _surf = null;
            for (float t = 0f; t < 0.12f; t += Time.deltaTime) { PalmTo(Vector3.Lerp(PalmNow, HandRest, 1f - Mathf.Exp(-14f * Time.deltaTime)), 1f); if (OldStow) OldLeft(ik); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { _armW = 1f - t; PalmTo(HandRest + Normal * 0.02f * t, 1f); if (OldStow) OldLeft(ik); yield return null; }
            _armW = 0f; ik.LookW = 0f; if (OldStow) ik.LeftW = 0f;
            StowedOf[index]++; if (fill != null) Destroy(fill.gameObject); Fill = 0f;
            CrystalWatch.Carry(crystal, false);
            SelfClip.End();
            if (closeUp) yield return LookInside(index, prefix);
            QF30Watch.HoldAllowed = ha;
            Log($"IN POCKET (QF73 1) {rec.Name}: her right hand alone carried it down beside her right hip and slipped it in; nothing left in her hands");
        }
        /// <summary>QF71 / QF72's motion, for proving the check (-oldstow).</summary>
        void OldLeft(SevenTableIK ik) { ik.LeftPos = Opening + Normal * 0.05f + Vector3.up * 0.06f; ik.LeftW = 1f; ik.LeftPalmN = (-Normal * 0.8f + Vector3.down * 0.2f).normalized; ik.LeftPalmW = 0.8f; ik.LeftFingerDir = (Vector3.down * 0.8f - Normal * 0.4f).normalized; }

        /// <summary>FIN_05: crystal <paramref name="index"/> comes out of her pocket in her right hand, up in front of her. Once each.</summary>
        public IEnumerator TakeOut(Transform crystal, int index, Action<Vector3> heldAt = null)
        {
            if (!_ready) { for (float w = 0f; w < 1f && !_ready; w += Time.deltaTime) yield return null; }
            if (!_ready) TryFit();
            index = Mathf.Clamp(index, 0, 6);
            var hold = HoldPose.On(gameObject); var ik = GetComponent<SevenTableIK>() ?? gameObject.AddComponent<SevenTableIK>(); ik.enabled = true;
            bool ha = QF30Watch.HoldAllowed; QF30Watch.HoldAllowed = true; ik.RightW = 0f; ik.LeftW = 0f; ik.LookPos = Opening; ik.LookW = 0.4f;
            var fw = Flat(transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            string nm = RecordSet.All[index].Name;
            SelfClip.Begin(_an, $"the {nm} out of her pocket");
            _inHand = null; _surf = null; _curl = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { _armW = t; _palmN = PalmIn; _finger = FingersDown; PalmTo(HandRest, 1f); yield return null; }
            _armW = 1f; OutOf[index]++;
            crystal.gameObject.SetActive(true); _inHand = crystal; CryTo(Within, 1f); _surf = SurfaceOf(crystal); _glueW = 0f;
            var swap = PortalOn(crystal); PortalPlane(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                var c = Vector3.Lerp(Within, Beside, Mathf.SmoothStep(0f, 1f, t)); CryTo(c, 1f); PortalPlane(true); _palmN = PalmIn; _finger = FingersDown;
                var want = c - _palmN * Reach(_palmN); PalmTo(Vector3.Dot(want - HandRest, Normal) > 0f ? want : HandRest, 1f); _curl = Mathf.Clamp01((t - 0.5f) * 2f);
                yield return null;
            }
            PortalOff(swap); PortalPlane(false);
            if (DemoBoot.CaptureDir != null && ChapterCapture.I != null)
            {   // QF75 (3): mid-take-out from her side and her front
                var l75 = transform.position + Vector3.up * 1.17f + rt * 0.08f; string n75 = $"qf75_03_out_{index + 1}"; ChapterCapture.I.Log("QF75 3: " + nm + " coming out of her pocket - side and front frames");
                SeeHer(rt, fw);
                ImageGate.ExpectSide(n75 + "_side", transform, $"7 taking the {nm} out of her pocket (side)"); yield return ChapterCapture.I.ShotFrom(n75 + "_side", ClearCam(l75, l75 + rt * 1.75f + fw * 0.35f + Vector3.up * 0.12f, l75 + rt * 1.5f + fw * 0.8f + Vector3.up * 0.12f), l75, 42f);
                ImageGate.ExpectSide(n75 + "_front", transform, $"7 taking the {nm} out of her pocket (front)"); yield return ChapterCapture.I.ShotFrom(n75 + "_front", FrontCam(l75, rt, fw), l75, 42f);
            }
            var to = transform.position + Vector3.up * 1.12f + fw * 0.34f + rt * 0.08f; var side = (-rt * 0.9f - fw * 0.1f - Vector3.up * 0.15f).normalized; ik.LookPos = to;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.65f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t); var c = Bez(Beside, Round(rt, fw), to, u); CryTo(c, 1f);
                _palmN = Vector3.Slerp(PalmIn, side, u).normalized; _finger = Vector3.Slerp(FingersDown, fw, u).normalized; PalmTo(c - _palmN * Reach(_palmN), 1f); _glueW = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 5f);
                yield return null;
            }
            to = After(to); _crySet = false; crystal.position = to; _glueW = 0f; _inHand = null;
            hold.Hold(crystal, false, true, $"crystal {index} out of her pocket");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f) { _armW = 1f - t; yield return null; }
            _armW = 0f; _surf = null; ik.LookW = 0f;
            SelfClip.End();
            QF30Watch.HoldAllowed = ha;
            heldAt?.Invoke(to);
            Log($"OUT OF HER POCKET (QF73 1 / 3): crystal {index} ({nm}) came out in her right hand (time {OutOf[index]})");
        }

        // ------------------------------------------------------------------------------------------ FIN_04: the light through the cloth
        float _pg, _pgWant, _pgRate = 1f;
        /// <summary>QF73 (3): a crystal answers from inside the pocket: a soft light through the cloth at her hip (0 = off).</summary>
        public void PocketGlow(float level, float secs)
        {
            _pgWant = level; _pgRate = 1f / Mathf.Max(0.05f, secs);
            if (_halo == null && _mouth != null && level > 0f) { _halo = QF45Fx.HaloOn(_mouth, 0.16f); _halo.transform.localPosition = new Vector3(0f, -0.045f, 0.02f); }
        }
        public float GlowLevel => _pg;
        void GlowLate()
        {
            if (_pg <= 0f && _pgWant <= 0f) return;
            _pg = Mathf.MoveTowards(_pg, _pgWant, _pgRate * Time.deltaTime);
            float beat = _pg * (0.85f + 0.15f * Mathf.Sin(Time.time * 3.1f));
            var rh = _an != null ? _an.GetBoneTransform(HumanBodyBones.RightHand) : null; float near = rh != null ? Mathf.InverseLerp(0.06f, 0.36f, Vector3.Distance(rh.position, _glow.transform.position)) : 1f;
            _glow.intensity = 0.07f * beat * Mathf.Lerp(0.04f, 1f, near * near);          // (a few cm from her hanging hand it whited the hand out)
            if (_halo != null) _halo.Strength = 0.5f * beat;
            if (_seamMat != null) { _seamMat.EnableKeyword("_EMISSION"); if (_seamMat.HasProperty("_EmissionColor")) _seamMat.SetColor("_EmissionColor", Color.white * 1.1f * beat); }
        }

        /// <summary>A capture of this moment from the scene's camera and from her front (check runs).</summary>
        IEnumerator Two(string n, Transform subject, string what, Vector3 rt, Vector3 fw)
        {
            if (DemoBoot.CaptureDir == null || ChapterCapture.I == null) yield break;
            yield return ChapterCapture.I.Shot(n + "_side");
            var look = transform.position + Vector3.up * 1.17f + rt * 0.08f; var at = ClearCam(look, look + fw * 1.55f + rt * 0.68f + Vector3.up * 0.12f, look + fw * 1.5f + rt * 0.6f + Vector3.up * 0.15f, look + fw * 1.3f + Vector3.up * 0.2f, look + fw * 1.2f + rt * 1.0f + Vector3.up * 0.2f);
            ImageGate.ExpectSide(n + "_front", transform, "7: " + what);
            yield return ChapterCapture.I.ShotFrom(n + "_front", at, look, 42f);
        }
        static readonly List<Vector3> _alsoSee = new List<Vector3>();              // (her head, her elbow and the pocket: a rib column hid her arm in Venus)
        static bool Sees(Vector3 c, Vector3 look) { if (!ChapterCamera.ClearLine(c, look)) return false; foreach (var p in _alsoSee) if (!ChapterCamera.ClearLine(c, p)) return false; return true; }
        void SeeHer(Vector3 rt, Vector3 fw) { _alsoSee.Clear(); _alsoSee.Add(transform.position + Vector3.up * 1.62f); _alsoSee.Add(Opening + Normal * 0.22f + Vector3.up * 0.12f); _alsoSee.Add(Opening + rt * 0.36f + Vector3.up * 0.3f); }
        /// <summary>QF75 (3): in front of her with her head, her chest, her elbow and her hand all in the clear (over a pedestal if one stands there).</summary>
        Vector3 FrontCam(Vector3 look, Vector3 rt, Vector3 fw)
        {
            var el = B(HumanBodyBones.RightLowerArm); var ha = B(HumanBodyBones.RightHand); var hd = B(HumanBodyBones.Head); Vector3 best = look + fw * 1.65f; int bestN = -1;
            foreach (float up in new[] { 0.12f, 0.5f, 0.9f, 1.3f }) foreach (float m in new[] { 1.7f, 1.4f, 2.1f }) foreach (float a in new[] { 50f, 58f, 42f, 28f, 12f })
            {
                var c = look + Quaternion.AngleAxis(a, Vector3.up) * fw * m + Vector3.up * up; if (RideProbe.Overlap(c, 0.2f, null, null, false)) continue;
                int n = 0; foreach (var p in new[] { look, hd.position, el.position, ha.position, ha.position - Vector3.up * 0.12f, look - Vector3.up * 0.35f }) if (Sees(c, p)) n++;
                if (n == 6) return c; if (n > bestN) { bestN = n; best = c; }
            }
            return best;
        }
        public static Vector3 ClearCam(Vector3 look, params Vector3[] cands)
        {
            foreach (var c in cands) if (Sees(c, look) && !RideProbe.Overlap(c, 0.2f, null, null, false)) return c;
            // (QF73: none of the caller's spots is clear - Chapter 1's alcove had the camera in a column) round her at shorter distances, from
            // the first one's side outward
            var d0 = cands[0] - look; float y = d0.y; d0.y = 0f; float m = d0.magnitude; d0 /= Mathf.Max(1e-3f, m);
            foreach (float k in new[] { 1f, 0.8f, 0.62f }) foreach (float a in new[] { -25f, 25f, -50f, 50f, -75f, 75f, -100f })
                { var c = look + Quaternion.AngleAxis(a, Vector3.up) * d0 * (m * k) + Vector3.up * y; if (Sees(c, look) && !RideProbe.Overlap(c, 0.2f, null, null, false)) return c; }
            return look + d0 * (m * 0.5f) + Vector3.up * y;
        }

        // ------------------------------------------------------------------------------------------ the look inside (its own set, far below)
        static SatchelInside _set;
        IEnumerator LookInside(int index, string prefix)
        {
            if (_set == null) _set = SatchelInside.Make();
            LooksOf[index]++; Log($"LOOK INSIDE (QF73 2) {RecordSet.All[index].Name}: as it goes in");
            ChapterUI.HoldObjective(true, "the look inside her pocket");
            try { yield return _set.Play(index, prefix); }
            finally { ChapterUI.HoldObjective(false, "back from the look inside her pocket"); }
        }

        // ------------------------------------------------------------------------------------------ the counts (check runs)
        public static readonly int[] StowedOf = new int[7], LooksOf = new int[7], OutOf = new int[7];
        public static bool AnyStow { get { foreach (var k in StowedOf) if (k > 0) return true; return false; } }
        /// <summary>QF73 (4): one look inside per crystal stowed, none anywhere else.</summary>
        public static string LookSummary()
        {
            int s = 0, l = 0; bool ok = true; var b = new System.Text.StringBuilder();
            for (int i = 0; i < 7; i++) { s += StowedOf[i]; l += LooksOf[i]; if (StowedOf[i] != LooksOf[i] || StowedOf[i] > 1) ok = false; if (StowedOf[i] > 0 || LooksOf[i] > 0) b.Append($" {RecordSet.All[i].Name} {StowedOf[i]}/{LooksOf[i]}"); }
            return $"LOOK INSIDE COUNT (QF73 4): {s} crystal(s) stowed, {l} look(s) inside (stowed/looks:{(b.Length > 0 ? b.ToString() : " none")}) - {(ok ? "PASS" : "FAIL (one per crystal as it goes in, none anywhere else)")}";
        }
    }
}
