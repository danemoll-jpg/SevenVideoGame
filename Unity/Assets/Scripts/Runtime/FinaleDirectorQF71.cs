using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using L = Seven.FinaleLayout;

namespace Seven
{
    /// <summary>
    /// QF71 (1, Dan's idea) - the tear crystal. The seven crystals hold memories other peoples chose to keep; her time with Panther is in
    /// no crystal, it lives only in her - so the last piece of the record is one she makes herself.
    ///  - FIN_10: a tear on her cheek (her face close, after the tiny laugh through tears at "I have eight more"), and it stays there.
    ///  - FIN_11 ("Final memory contribution"): the archive's light reaches her; the Archive: "Continue?" - 7: "Yes."; she leans out over
    ///    the archive's light beside him; the tear falls from her cheek (slow, catching the light) and where it lands it hardens into a
    ///    small clear teardrop crystal (a frost ripple spreading from the impact, a soft chime) - the only new crystal in the game; the
    ///    archive draws its light in and the Panther memories flow out of it (the montage, as before); the Archive: "Received." - 7:
    ///    "All of it." (her right hand settles on the surface beside the tear crystal).
    ///  - The tear crystal stays, glowing, through FIN_13: the last shot before the pale light is one held view of the eight lights, the
    ///    small one nearest Panther. TEAR CRYSTAL logs it formed and still there.
    /// </summary>
    public partial class FinaleDirector
    {
        Transform _tear; Vector3 _tearLocal; Quaternion _tearRotL; bool _tearCalib; Transform _tearCrystal; Vector3 _tearCrystalAt; Light _tearLight; Halo _tearHalo;
        static Material _tearMat, _tearCrystalMat;

        Animator SevenAnim => Seven != null ? Seven.GetComponentInChildren<Animator>() : null;
        Transform HeadBone => SevenAnim != null ? SevenAnim.GetBoneTransform(HumanBodyBones.Head) : null;

        /// <summary>QF72 (2): the way a tear runs down her left cheek, in the head bone's space: from the lower lid down her drawn face (baked
        /// mesh, the frontmost point at each height a little out toward the cheekbone) to the edge of her jaw, 1.6 mm off the skin. Measured
        /// once while she stands (before FIN_10's kneel). Also the two lower lids for FIN_10's glisten.</summary>
        readonly List<Vector3> _tearPath = new List<Vector3>(); Vector3 _lidL, _lidR;
        void CalibrateTear()
        {
            if (_tearCalib) return;
            var head = HeadBone; var an = SevenAnim; if (head == null || an == null) return;
            var F = Flat(Seven.transform.forward).normalized; var U = Vector3.up; var R = -Vector3.Cross(U, F);   // her LEFT cheek: her hair hangs over the right one when she bows her head
            var pts = new List<Vector3>();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                string nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue;
                var m = new Mesh(); smr.BakeMesh(m, true); var mx = smr.transform.localToWorldMatrix;
                foreach (var lv in m.vertices) { var w = mx.MultiplyPoint3x4(lv); if ((w - head.position).sqrMagnitude < 0.16f * 0.16f) pts.Add(w); }
                Destroy(m);
            }
            _tearPath.Clear(); float prevF = -9f; float firstH = 0.051f; int recede = 0;
            for (float h = firstH; h > -0.07f; h -= 0.003f)
            {
                float x = 0.033f + (firstH - h) * 0.05f;
                var g = head.position + U * h + R * x; Vector3 best = Vector3.zero; float bestF = -9f;
                foreach (var w in pts)
                {
                    var d = w - g; if (Mathf.Abs(Vector3.Dot(d, U)) > 0.005f || Mathf.Abs(Vector3.Dot(d, R)) > 0.009f) continue;
                    float f = Vector3.Dot(w - head.position, F); if (f > 0.16f) continue;       // the face, not a lock of hair in front of it
                    if (f > bestF) { bestF = f; best = w; }
                }
                if (bestF < -1f) { if (++recede >= 3) break; continue; }
                if (prevF > -1f && bestF < prevF - 0.022f) { if (++recede >= 3) break; continue; } // the jaw's edge (three steps falling away): below it the neck
                recede = 0; prevF = bestF; _tearPath.Add(head.InverseTransformPoint(best + F * 0.0016f));
            }
            for (int pass = 0; pass < 3 && _tearPath.Count > 4; pass++) { var sm = new List<Vector3>(_tearPath); for (int k = 1; k + 1 < _tearPath.Count; k++) sm[k] = (_tearPath[k - 1] + _tearPath[k] * 2f + _tearPath[k + 1]) * 0.25f; _tearPath.Clear(); _tearPath.AddRange(sm); }   // smooth: the frontmost vertex jumps sideways step to step
            if (_tearPath.Count < 4) { _tearPath.Clear(); for (int k = 0; k < 12; k++) _tearPath.Add(head.InverseTransformPoint(head.position + U * (0.06f - k * 0.006f) + F * 0.075f + R * 0.035f)); }
            float len = 0f; for (int k = 1; k < _tearPath.Count; k++) len += Vector3.Distance(_tearPath[k], _tearPath[k - 1]) * head.lossyScale.x;
            _tearLocal = _tearPath[0]; _tearRotL = Quaternion.Inverse(head.rotation) * Quaternion.LookRotation(F, U);
            var lid = head.TransformPoint(_tearPath[0]) + U * 0.0025f; _lidR = head.InverseTransformPoint(lid);
            var lidMirror = lid - 2f * R * Vector3.Dot(lid - head.position, R); _lidL = head.InverseTransformPoint(lidMirror);
            _tearCalib = true; Log($"TEAR CALIB (QF72 2): her head at calibration - head fwd·her fwd {Vector3.Dot(head.forward, F):0.00}, head up·up {Vector3.Dot(head.up, U):0.00}, first point {(head.TransformPoint(_tearPath[0]) - head.position).magnitude * 100f:0.0} cm from the head bone, face points {pts.Count}");
            Log($"TEAR (QF72 2): the way down her left cheek measured on her drawn face - {_tearPath.Count} points from the lower lid to the edge of her jaw, {len * 100f:0.0} cm, 1.6 mm off the skin");
        }

        static Material TearMat()
        {
            if (_tearMat != null) return _tearMat;
            _tearMat = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = "Tear" };
            if (_tearMat.HasProperty("_BaseColor")) _tearMat.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.7f));
            if (_tearMat.HasProperty("_Smoothness")) _tearMat.SetFloat("_Smoothness", 0.98f);
            if (_tearMat.HasProperty("_Metallic")) _tearMat.SetFloat("_Metallic", 0.2f);
            _tearMat.EnableKeyword("_EMISSION"); if (_tearMat.HasProperty("_EmissionColor")) _tearMat.SetColor("_EmissionColor", Color.white * 0.2f);   // QF72 (2): clear water, not a lamp
            return _tearMat;
        }
        /// <summary>A drop of water: a lathed teardrop (point up), r = its radius.</summary>
        static Mesh DropMesh(float r, float len, int seg = 14)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= 10; i++) { float a = i / 10f * Mathf.PI; prof.Add(new Vector2(Mathf.Sin(a) * r * (i <= 5 ? 1f : 1f), -Mathf.Cos(a) * r)); }   // the round bottom
            for (int i = 1; i <= 6; i++) { float k = i / 6f; prof.Add(new Vector2(r * (1f - k) * (1f - k * 0.2f), r + (len - r) * k)); }                       // tapering to the tip
            return Lathe(prof, seg, false);
        }
        static Mesh Lathe(List<Vector2> prof, int seg, bool flat)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i + 1 < prof.Count; i++)
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    Vector3 P(Vector2 p, float a) => new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    var q = new[] { P(prof[i], a0), P(prof[i], a1), P(prof[i + 1], a0), P(prof[i + 1], a1) };
                    void Tri(int x, int y, int z) { if (Vector3.Cross(q[y] - q[x], q[z] - q[x]).sqrMagnitude < 1e-16f) return; int b = v.Count; v.Add(q[x]); v.Add(q[y]); v.Add(q[z]); t.Add(b); t.Add(b + 2); t.Add(b + 1); }
                    Tri(0, 2, 1); Tri(1, 2, 3);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            // faces out: flip if the first triangle faces in
            var n0 = m.normals[0]; var c0 = (v[0] + v[1] + v[2]) / 3f; if (Vector3.Dot(n0, new Vector3(c0.x, 0f, c0.z)) < 0f) { var tr = m.triangles; for (int i = 0; i < tr.Length; i += 3) { int s = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = s; } m.triangles = tr; m.RecalculateNormals(); }
            return m;
        }

        /// <summary>QF72 (2): FIN_10 - no drop on her face: at most a glisten in her eyes, a faint wet highlight along both lower lids.</summary>
        Transform _glisten; static bool GlistenOn = false;
        void EyesGlisten()
        {
            CalibrateTear();
            var head = HeadBone; if (head == null || _glisten != null) return;
            // QF72 (2) first check run: the lid highlights read as two white sticks at her eye and brow (the "weird thing on her eye" again) -
            // nothing is drawn on her face in FIN_10; her crying voice and posture carry it
            if (!GlistenOn) { Log("TEAR (QF72 2): FIN_10 - nothing on her face (no drop, no lid highlight); the tear comes in FIN_11"); return; }
            _glisten = new GameObject("EyesGlisten").transform; _glisten.SetParent(head, false);
            var mat = Markers.Additive(0.16f);
            foreach (var lp in new[] { _lidL, _lidR })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Glisten"; q.transform.SetParent(_glisten, false);
                q.transform.localPosition = lp; q.transform.localRotation = _tearRotL * Quaternion.Euler(0f, 180f, 0f);
                var ls = head.lossyScale.x; q.transform.localScale = new Vector3(0.011f / ls, 0.0011f / ls, 1f);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Log("TEAR (QF72 2): FIN_10 - a glisten along her lower lids (no drop on her cheek)");
        }
        Vector3 TearAt(float s01, out Vector3 along)
        {
            var head = HeadBone; along = Vector3.down;
            if (head == null || _tearPath.Count == 0) return HerHead;
            float f = Mathf.Clamp01(s01) * (_tearPath.Count - 1); int i = Mathf.Min(_tearPath.Count - 2, Mathf.FloorToInt(f)); float u = f - i;
            var a = head.TransformPoint(_tearPath[i]); var b = head.TransformPoint(_tearPath[i + 1]);
            along = (b - a).sqrMagnitude > 1e-10f ? (b - a).normalized : Vector3.down;
            return Vector3.Lerp(a, b, u);
        }
        LineRenderer _trail;
        readonly List<SkinnedMeshRenderer> _faceSmr = new List<SkinnedMeshRenderer>(); Mesh _faceBake; int _faceBakeFrame = -1; readonly List<Vector3> _faceV = new List<Vector3>(), _faceN = new List<Vector3>();
        /// <summary>QF72 (2) fast loop: her drawn skin where the tear is NOW (baked this frame) - the nearest vertex to the path point and its
        /// normal. The path alone (measured once, 1.6 mm off the skin) put the drop under her skin between vertices: it never showed.</summary>
        bool SkinAt(Vector3 p, out Vector3 at, out Vector3 n)
        {
            at = p; n = Vector3.zero;
            var an = SevenAnim; if (an == null) return false;
            if (_faceSmr.Count == 0) foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (smr == null || !smr.enabled || smr.sharedMesh == null) continue; var nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue; _faceSmr.Add(smr); }
            if (_faceBakeFrame != Time.frameCount)
            {
                _faceBakeFrame = Time.frameCount; _faceV.Clear(); _faceN.Clear(); if (_faceBake == null) _faceBake = new Mesh();
                foreach (var smr in _faceSmr)
                {
                    if (smr == null) continue; smr.BakeMesh(_faceBake, true); var mx = smr.transform.localToWorldMatrix; var vs = _faceBake.vertices; var ns = _faceBake.normals;
                    var hp = HeadBone != null ? HeadBone.position : p;
                    for (int i = 0; i < vs.Length; i++) { var w = mx.MultiplyPoint3x4(vs[i]); if ((w - hp).sqrMagnitude < 0.16f * 0.16f) { _faceV.Add(w); _faceN.Add(i < ns.Length ? mx.MultiplyVector(ns[i]).normalized : Vector3.zero); } }
                }
            }
            float best = 0.025f * 0.025f; int bi = -1;
            for (int i = 0; i < _faceV.Count; i++) { float d = (_faceV[i] - p).sqrMagnitude; if (d < best) { best = d; bi = i; } }
            if (bi < 0) return false;
            at = _faceV[bi]; n = _faceN[bi]; return n.sqrMagnitude > 0.5f;
        }
        float _tearSkinGap = -1f;
        /// <summary>QF72 (2): FIN_11, after "Yes." - a tear wells up at her lower lid, rolls down her cheek following her face (~1.5 s, small,
        /// clear and glistening, a faint wet trail behind it that fades) and hangs at her jaw. Five frames of the roll are captured.</summary>
        IEnumerator TearRolls()
        {
            CalibrateTear();
            var go = new GameObject("Tear"); _tear = go.transform;
            var drop = new GameObject("Tear_Drop"); drop.transform.SetParent(_tear, false);
            drop.AddComponent<MeshFilter>().sharedMesh = DropMesh(0.0018f, 0.0052f); var mr = drop.AddComponent<MeshRenderer>(); mr.sharedMaterial = TearMat(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the highlight: one tiny bright point on it (the light it catches)
            var hl = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(hl.GetComponent<Collider>()); hl.name = "Tear_Highlight"; hl.transform.SetParent(drop.transform, false);
            hl.transform.localPosition = new Vector3(0.0005f, 0.0008f, 0.0022f); hl.transform.localScale = Vector3.one * 0.0012f; hl.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            hl.GetComponent<Renderer>().sharedMaterial = Markers.Additive(1.1f); hl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the wet trail it leaves
            _trail = new GameObject("Tear_Trail").AddComponent<LineRenderer>(); _trail.useWorldSpace = true; _trail.widthMultiplier = 0.0009f; _trail.numCapVertices = 2;
            var trailMat = Markers.Additive(0.13f); _trail.sharedMaterial = trailMat; _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _trail.positionCount = 0;
            void Place(float s01, float scale)
            {
                var p = TearAt(s01, out var along);
                var outN = Vector3.Cross(along, Vector3.Cross(Flat(Seven.transform.forward).normalized, along)).normalized; if (Vector3.Dot(outN, Seven.transform.forward) < 0f) outN = -outN;
                var basePt = p;
                if (SkinAt(p, out var skin, out var sn)) { outN = sn; basePt = p + sn * Vector3.Dot(skin - p, sn); along = Vector3.ProjectOnPlane(along, sn).normalized; if (along.sqrMagnitude < 0.5f) along = Vector3.down; }
                _tear.position = basePt + outN * (0.0018f * scale + 0.0009f); _tear.rotation = Quaternion.LookRotation(outN, -along); drop.transform.localScale = Vector3.one * scale;
                _tearSkinGap = Vector3.Distance(_tear.position, basePt);
            }
            // her face close: the cheek and the eye above it (from a little below and to her left)
            { var mid = TearAt(0.45f, out _); var F = Flat(Seven.transform.forward).normalized; var R = -Vector3.Cross(Vector3.up, F);
              var cands = new[] { mid + F * 0.3f + R * 0.22f - Vector3.up * 0.16f, mid + F * 0.34f + R * 0.24f - Vector3.up * 0.06f, mid + F * 0.3f + R * 0.32f, mid + R * 0.4f + F * 0.16f + Vector3.up * 0.02f, mid + F * 0.42f - Vector3.up * 0.12f };
              var pick = cands[0]; foreach (var c in cands) if (ChapterCamera.ClearLine(c, mid)) { pick = c; break; }
              Shoot(pick, mid + Vector3.up * 0.006f, 22f, 0.01f); }
            ImageGate.Expect(Seven.transform, "her face, the tear welling at her lower lid (a 4 mm drop: the subject is her face)", 0f, "f51c_");
            // it wells up at the lid
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { Place(0f, Mathf.SmoothStep(0.15f, 1f, t)); yield return null; }
            var strip = new[] { 0.06f, 0.28f, 0.5f, 0.72f, 0.94f }; int si = 0;
            // it rolls down her cheek, following her face: slow to start, then running
            var trailPts = new List<Vector3>();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                float s01 = t < 0.18f ? t * t / 0.18f * 0.5f : 0.09f + (t - 0.18f) / 0.82f * 0.91f;
                Place(s01, 1f);
                int n = Mathf.Max(2, Mathf.CeilToInt(s01 * (_tearPath.Count - 1)) + 1); trailPts.Clear();
                for (int k = 0; k < n; k++) { var tp = TearAt(Mathf.Min(s01, k / (float)(_tearPath.Count - 1)), out _); trailPts.Add(SkinAt(tp, out var ts, out var tn) ? tp + tn * (Vector3.Dot(ts - tp, tn) + 0.0007f) : tp); }
                _trail.positionCount = trailPts.Count; _trail.SetPositions(trailPts.ToArray());
                if (si < strip.Length && t >= strip[si]) { ImageGate.Expect(Seven.transform, $"her face, the tear rolling down her cheek ({si + 1} of 5)", 0f, $"f51c{si + 1}_"); StartCoroutine(Shot($"f51c{si + 1}_insert_the_tear_rolls_{si + 1}_of_5")); var camT = Camera.main; if (camT != null) { var vp = camT.WorldToViewportPoint(_tear.position); var dr = drop.GetComponent<Renderer>(); var hd = HeadBone; Log($"TEAR VIEW (QF72 2) {si + 1}/5: at the frame's ({vp.x:0.00}, {vp.y:0.00}), {vp.z * 100f:0} cm from the camera, drop {dr.bounds.size.magnitude * 1000f:0.0} mm, {_tearSkinGap * 1000f:0.0} mm out from her skin vertex, drawn {dr.isVisible}; head fwd·her fwd {(hd != null ? Vector3.Dot(hd.forward, Seven.transform.forward) : 0f):0.00}, head up·up {(hd != null ? Vector3.Dot(hd.up, Vector3.up) : 0f):0.00}"); } si++; }
                yield return null;
            }
            Place(1f, 1.1f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Place(1f, 1.1f + t * 0.4f); yield return null; }   // it gathers at her jaw
            StartCoroutine(TrailFades(trailMat, 2.5f));
            Log($"TEAR (QF72 2): welled at her lower lid, rolled down her cheek along her face ({_tearPath.Count} points, 1.5 s) and gathered at her jaw - 5 frames of the roll captured; the wet trail fades over 2.5 s");
        }
        IEnumerator TrailFades(Material m, float secs)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { if (m != null) m.SetFloat("_Intensity", 0.13f * (1f - t)); if (_trail != null && HeadBone != null) { var n = _trail.positionCount; var pts = new Vector3[n]; for (int k = 0; k < n; k++) { var tp = TearAt(k / (float)Mathf.Max(1, _tearPath.Count - 1), out _); pts[k] = SkinAt(tp, out var ts, out var tn) ? tp + tn * (Vector3.Dot(ts - tp, tn) + 0.0007f) : tp; } _trail.SetPositions(pts); } yield return null; }
            if (_trail != null) Destroy(_trail.gameObject);
        }
        /// <summary>Her face, close, from a little below and to her right (her cheek and the tear), the first clear one.</summary>
        void TearCloseUp(float fov = 26f)
        {
            var head = HeadBone; var face = _tear != null ? _tear.position : HerHead;
            var F = Flat(Seven.transform.forward).normalized; var R = Vector3.Cross(Vector3.up, F);
            var cands = new[] { face + F * 0.42f + R * 0.30f - Vector3.up * 0.10f, face + F * 0.36f + R * 0.40f, face + R * 0.48f + F * 0.18f + Vector3.up * 0.02f, face + F * 0.5f - Vector3.up * 0.16f };
            var pick = cands[0]; foreach (var c in cands) if (ChapterCamera.ClearLine(c, face)) { pick = c; break; }
            Shoot(pick, face + Vector3.up * 0.015f, fov, 0.01f);
        }

        // ------------------------------------------------------------------------------------------ FIN_11: the tear falls and becomes a crystal
        static Material TearCrystalMat()
        {
            if (_tearCrystalMat != null) return _tearCrystalMat;
            _tearCrystalMat = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = "TearCrystal" };
            if (_tearCrystalMat.HasProperty("_BaseColor")) _tearCrystalMat.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.9f));
            if (_tearCrystalMat.HasProperty("_Smoothness")) _tearCrystalMat.SetFloat("_Smoothness", 0.95f);
            if (_tearCrystalMat.HasProperty("_Metallic")) _tearCrystalMat.SetFloat("_Metallic", 0.2f);
            _tearCrystalMat.EnableKeyword("_EMISSION"); if (_tearCrystalMat.HasProperty("_EmissionColor")) _tearCrystalMat.SetColor("_EmissionColor", Color.white * 0.6f);
            return _tearCrystalMat;
        }
        /// <summary>The teardrop crystal: faceted (8 sides), point up, ~4.5 cm tall.</summary>
        static Mesh TearCrystalMesh()
        {
            const float r = 0.0145f, len = 0.045f;
            var prof = new List<Vector2> { new Vector2(0f, 0f), new Vector2(r * 0.55f, 0.002f), new Vector2(r * 0.92f, 0.007f), new Vector2(r, 0.0145f), new Vector2(r * 0.86f, 0.024f), new Vector2(r * 0.5f, 0.034f), new Vector2(r * 0.16f, 0.041f), new Vector2(0f, len) };
            return Lathe(prof, 8, true);
        }
        void EnsureTearCrystal(Vector3 at, string why)
        {
            if (_tearCrystal != null) return;
            var go = new GameObject("TearCrystal"); _tearCrystal = go.transform; _tearCrystal.position = at; _tearCrystalAt = at;
            var body = new GameObject("TearCrystal_Body"); body.transform.SetParent(_tearCrystal, false);
            body.AddComponent<MeshFilter>().sharedMesh = TearCrystalMesh(); var mr = body.AddComponent<MeshRenderer>(); mr.sharedMaterial = TearCrystalMat();
            var pool = new GameObject("TearCrystal_Pool"); pool.transform.SetParent(_tearCrystal, false); pool.transform.localPosition = Vector3.up * 0.002f;
            pool.AddComponent<MeshFilter>().sharedMesh = Markers.DiscMesh(0.07f, 32); pool.AddComponent<MeshRenderer>().sharedMaterial = Markers.Additive(0.22f);
            _tearLight = new GameObject("TearCrystal_Light").AddComponent<Light>(); _tearLight.transform.SetParent(_tearCrystal, false); _tearLight.transform.localPosition = Vector3.up * 0.05f;
            _tearLight.type = LightType.Point; _tearLight.color = Color.white; _tearLight.range = 0.9f; _tearLight.intensity = 0.9f; _tearLight.shadows = LightShadows.None;
            _tearHalo = QF45Fx.HaloOn(_tearCrystal, 0.16f); if (_tearHalo != null) { _tearHalo.transform.localPosition = Vector3.up * 0.022f; _tearHalo.Strength = 0.7f; }
            if (why != null) Log($"TEAR CRYSTAL (QF71 1): {why} at ({at.x:0.00}, {at.y:0.00}, {at.z:0.00})");
        }

        IEnumerator TearBecomesCrystal()
        {
            var rest = Seven.GetComponent<SevenRestPose>(); var ik = IK;
            CalibrateTear();
            var F = Flat(Seven.transform.forward).normalized; var R = Vector3.Cross(Vector3.up, F);
            // she leans out over the archive's light, away from him (the side his body is not on), and looks down at it
            HandsOff("FIN_11: she leans out over the archive's light (QF71 1)");
            var cb = CatBounds(); var toCat = Flat(cb.center - P7); float catSide = Vector3.Dot(toCat, R);
            var lean = catSide > 0f ? -R : R;
            var floorY = L.Y + 0.006f;
            ik.LeanDir = (lean * 0.75f + F * 0.25f).normalized; ik.Lean = 0f;
            if (rest != null) { rest.Sob = 0.15f; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t); ik.Lean = 24f * u; if (rest != null) rest.Bow = Mathf.Lerp(26f, 34f, u);
                var jaw = TearAt(1f, out _); var below = _tearPath.Count > 0 ? new Vector3(jaw.x, floorY, jaw.z) : P7 + lean * 0.4f;
                ik.LookPos = below; ik.LookW = 0.85f * u;
                yield return null;
            }
            // QF72 (2): the tear wells at her lower lid and rolls down her cheek to her jaw (no tear was sitting on her face before this)
            yield return TearRolls();
            var drop = _tear != null ? _tear.Find("Tear_Drop") : null;
            Vector3 from = _tear != null ? _tear.position : HerHead;
            from = _tear != null ? _tear.position : from;
            var land = new Vector3(from.x, floorY, from.z);
            // never onto him: slide the landing out of his body's footprint, away from him
            if (Cat != null) { var b = CatBounds(); b.Expand(new Vector3(0.08f, 1f, 0.08f)); for (int k = 0; k < 12 && b.Contains(new Vector3(land.x, b.center.y, land.z)); k++) land += lean * 0.04f; }
            // QF72 (2): and clear of her own legs (QF71's crystal formed against her knee, hidden by her shin) - pushed out from her thighs,
            // shins and feet as seen from above, never back onto him; the slow fall drifts the few cm
            { var an = SevenAnim; var land0 = land;
              if (an != null)
                  for (int it = 0; it < 16; it++)
                  {
                      Vector3 push = Vector3.zero; float worst = 0f;
                      foreach (var (ba, bb) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg), (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot), (HumanBodyBones.RightFoot, HumanBodyBones.RightToes) })
                      {
                          var ta = an.GetBoneTransform(ba); var tb = an.GetBoneTransform(bb); if (ta == null || tb == null) continue;
                          var a2 = Flat(ta.position); var b2 = Flat(tb.position); var l2 = Flat(land); var ab = b2 - a2; float tt = Mathf.Clamp01(Vector3.Dot(l2 - a2, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                          var d = l2 - (a2 + ab * tt); float need = 0.15f - d.magnitude; if (need > worst) { worst = need; push = d.sqrMagnitude > 1e-6f ? d.normalized : lean; }
                      }
                      if (worst <= 0f) break;
                      var nl = land + push * (worst + 0.01f);
                      if (Cat != null) { var b = CatBounds(); b.Expand(new Vector3(0.06f, 1f, 0.06f)); if (b.Contains(new Vector3(nl.x, b.center.y, nl.z))) nl = land + lean * 0.04f; }
                      land = nl;
                  }
              Log($"TEAR (QF72 2): it lands {Flat(land - land0).magnitude * 100f:0} cm out from under her jaw, clear of her legs (15 cm) and of him");
            }
            if (_glisten != null) { Destroy(_glisten.gameObject); _glisten = null; }
            // the fall, from beside her face, the drop small and bright against the dark
            var mid = Vector3.Lerp(from, land, 0.5f);
            // the archive's light under them dims while the tear falls and hardens (QF71: at full it filled the close-ups white); it
            // comes back as the archive draws its light in
            foreach (var n in new[] { "ArchiveLight_Pool", "ArchiveLight_Strip" })
            { var g = GameObject.Find(n); var mm = g != null ? g.GetComponent<Renderer>()?.sharedMaterial : null; if (mm != null && mm.HasProperty("_Intensity")) mm.SetFloat("_Intensity", Mathf.Min(mm.GetFloat("_Intensity"), 0.1f)); }
            // from her side, level with the fall: her face above, the drop, the floor and Panther below (QF71: from in front her hands hid it)
            { var toL = Flat(land - P7); var sd = Vector3.Cross(Vector3.up, toL.sqrMagnitude > 0.001f ? toL.normalized : F); if (Vector3.Dot(sd, R) < 0f) sd = -sd;
              Shoot(mid + sd * 0.95f - (toL.sqrMagnitude > 0.001f ? toL.normalized : F) * 0.1f + Vector3.up * 0.05f, mid, 44f, 0.01f); }
            AudioKit.Play("seven_breath_shaky", HerHead, 0.35f, 0.03f, AudioKit.Bus.Voice, 8f);
            bool shotFall = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                float u = t * t;                                     // falls faster as it goes (slowed down: the moment is held)
                if (_tear != null) { _tear.position = Vector3.Lerp(from, land + Vector3.up * 0.004f, u); _tear.rotation = Quaternion.LookRotation(F, Vector3.up); if (drop != null) drop.localScale = Vector3.one * Mathf.Lerp(1f, 1.5f, t); }
                if (!shotFall && t > 0.35f) { shotFall = true; ImageGate.Expect(Seven.transform, "7 and the tear falling from her cheek (a 1 cm drop: the subject is her)", 0f, "f51d_"); StartCoroutine(Shot("f51d_insert_the_tear_falls")); }
                if (t > 0.62f && t - Time.deltaTime / 1.5f <= 0.62f)   // closer on where it lands, from her side (the same side as "Received.")
                { var toL = Flat(land - P7); var sd = Vector3.Cross(Vector3.up, toL.sqrMagnitude > 0.001f ? toL.normalized : F); if (Vector3.Dot(sd, R) < 0f) sd = -sd;
                  Shoot(land + sd * 0.62f - (toL.sqrMagnitude > 0.001f ? toL.normalized : F) * 0.08f + Vector3.up * 0.38f, land + Vector3.up * 0.06f, 40f, 0.01f); }
                yield return null;
            }
            if (_tear != null) { Destroy(_tear.gameObject); _tear = null; }
            // where it lands it hardens: a crystallising ripple / frost spreading from the impact, a soft chime
            AudioKit.Play("tear_crystal", land, 0.8f);
            AudioKit.Play("fin_chime_a", land, 0.45f);
            EnsureTearCrystal(land, null);
            var body = _tearCrystal.Find("TearCrystal_Body");
            var ring = new GameObject("TearRipple"); ring.transform.position = land + Vector3.up * 0.003f;
            ring.AddComponent<MeshFilter>().sharedMesh = Markers.RingMesh(0.9f, 1f, 0f); var rm = Markers.Additive(0f); ring.AddComponent<MeshRenderer>().sharedMaterial = rm;
            var frost = new List<(Transform t, float a, float len)>();
            var fm = Markers.Additive(0f);
            for (int k = 0; k < 14; k++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "TearFrost"; q.GetComponent<Renderer>().sharedMaterial = fm;
                float a = k * 360f / 14f + Random.Range(-9f, 9f); frost.Add((q.transform, a, Random.Range(0.12f, 0.24f)));
            }
            ImageGate.Expect(_tearCrystal, "the tear hardening into a small clear crystal where it landed", 0f, "f51e_");
            bool shotForm = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                if (body != null) body.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, u), Mathf.Lerp(0.15f, 1f, u), Mathf.Lerp(0.3f, 1f, u));
                ring.transform.localScale = Vector3.one * Mathf.Lerp(0.02f, 0.34f, Mathf.Sqrt(t)); rm.SetFloat("_Intensity", 0.4f * (1f - t));
                fm.SetFloat("_Intensity", 0.5f * Mathf.Sin(Mathf.Clamp01(t * 1.3f) * Mathf.PI) + 0.06f * t);
                foreach (var (q, a, len) in frost)
                {
                    float l = len * Mathf.Sqrt(Mathf.Clamp01(t * 1.4f)); var d = Quaternion.AngleAxis(a, Vector3.up) * Vector3.forward;
                    q.position = land + d * (0.02f + l * 0.5f) + Vector3.up * 0.0025f; q.rotation = Quaternion.LookRotation(Vector3.down, d); q.localScale = new Vector3(0.004f, l, 1f);
                }
                if (_tearLight != null) _tearLight.intensity = 0.25f + 0.35f * Mathf.Sin(t * Mathf.PI);
                if (_tearHalo != null) _tearHalo.Strength = 0.25f + 0.2f * u;
                if (!shotForm && t > 0.7f) { shotForm = true; StartCoroutine(Shot("f51e_insert_the_tear_crystal_forms")); }
                yield return null;
            }
            Destroy(ring);
            // the frost stays faintly in the light round it
            fm.SetFloat("_Intensity", 0.05f);
            foreach (var (q, _, _) in frost) q.SetParent(_tearCrystal, true);
            Log($"TEAR CRYSTAL (QF71 1): formed on the archive's light where her tear landed at ({land.x:0.00}, {land.y:0.00}, {land.z:0.00}), {Flat(land - (Cat != null ? CatBounds().center : land)).magnitude:0.00} m from Panther - a clear teardrop crystal, 4.5 cm, glowing");
            _tearCrystalAt = land;
            // QF72 (2): closer on the teardrop crystal so its shape reads (QF71's was a glow beside her knee): low, a hand's length away,
            // against the dimmed floor
            {
                var toL = Flat(land - P7); var dirC = toL.sqrMagnitude > 0.001f ? toL.normalized : F; var sd = Vector3.Cross(Vector3.up, dirC);
                var look = land + Vector3.up * 0.022f;
                var cands = new List<Vector3>();
                foreach (float a in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 115f, -115f })
                    cands.Add(look + Quaternion.AngleAxis(a, Vector3.up) * dirC * 0.2f + Vector3.up * 0.13f);   // looking down onto it: the dimmed floor behind, not the bright chamber
                var cbx = Cat != null ? CatBounds() : new Bounds(Vector3.one * 1e6f, Vector3.zero); cbx.Expand(0.06f);
                var an2 = SevenAnim; Vector3 pick = cands[0]; bool found = false;
                foreach (var c in cands)
                {
                    if (cbx.Contains(c) || !ChapterCamera.ClearLine(c, look) || RideProbe.Overlap(c, 0.04f, null, null, false)) continue;
                    bool inHer = false;
                    if (an2 != null) foreach (var hb in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                        { var bt = an2.GetBoneTransform(hb); if (bt != null && Vector3.Distance(bt.position, c) < 0.16f) { inHer = true; break; } }
                    if (inHer) continue;
                    // nothing of him or her between the camera and the crystal
                    var seg = look - c; bool blocked = false;
                    if (cbx.IntersectRay(new Ray(c, seg.normalized), out float dist) && dist < seg.magnitude - 0.03f) blocked = true;
                    if (blocked) continue;
                    pick = c; found = true; break;
                }
                if (_tearLight != null) _tearLight.intensity = 0f;   // 5 cm off the floor even 0.04 lit a white pool round it
                // the archive's light under it dimmed for the insert (a glowing thing on a lit floor whites out - QF71's rule)
                var poolGo = GameObject.Find("ArchiveLight_Pool"); var stripGo = GameObject.Find("ArchiveLight_Strip");
                var pmD = poolGo != null ? poolGo.GetComponent<Renderer>().sharedMaterial : null; var smD = stripGo != null ? stripGo.GetComponent<Renderer>().sharedMaterial : null;
                float pI = pmD != null && pmD.HasProperty("_Intensity") ? pmD.GetFloat("_Intensity") : -1f, sI = smD != null && smD.HasProperty("_Intensity") ? smD.GetFloat("_Intensity") : -1f;
                if (pI >= 0f) pmD.SetFloat("_Intensity", pI * 0.2f); if (sI >= 0f) smD.SetFloat("_Intensity", sI * 0.2f);
                float haloWas = _tearHalo != null ? _tearHalo.Strength : 0f; if (_tearHalo != null) _tearHalo.Strength = 0f;
                var poolT = _tearCrystal.Find("TearCrystal_Pool"); var poolM = poolT != null ? poolT.GetComponent<Renderer>().sharedMaterial : null; float poolWas = poolM != null && poolM.HasProperty("_Intensity") ? poolM.GetFloat("_Intensity") : -1f; if (poolWas >= 0f) poolM.SetFloat("_Intensity", 0.02f);
                var dimmed = new List<(Light l, float i)>(); foreach (var lt in FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (!lt.enabled || lt.type == LightType.Directional || lt == _tearLight) continue; if (Vector3.Distance(lt.transform.position, land) > Mathf.Max(1.2f, lt.range * 0.6f)) continue; dimmed.Add((lt, lt.intensity)); lt.intensity *= 0.15f; }
                Log($"TEAR CRYSTAL CLOSE (QF72 2): {dimmed.Count} light(s) near it dimmed for the insert: {string.Join(", ", dimmed.ConvertAll(d => $"{d.l.name} {d.i:0.00} r{d.l.range:0.0}"))}");
                var cmD = _tearCrystal.GetComponentInChildren<Renderer>() != null ? _tearCrystal.GetComponentInChildren<Renderer>().sharedMaterial : null; Color ceWas = cmD != null && cmD.HasProperty("_EmissionColor") ? cmD.GetColor("_EmissionColor") : Color.black; if (cmD != null && cmD.HasProperty("_EmissionColor")) cmD.SetColor("_EmissionColor", Color.white * 0.06f); Color cbWas = cmD != null && cmD.HasProperty("_BaseColor") ? cmD.GetColor("_BaseColor") : Color.white; if (cmD != null && cmD.HasProperty("_BaseColor")) cmD.SetColor("_BaseColor", new Color(0.64f, 0.64f, 0.64f));   // its facets, not a bloom
                Shoot(pick, look, 30f, 0.01f);
                ImageGate.Expect(_tearCrystal, "the teardrop crystal close: its shape (point up, faceted)", 0f, "f51e2_");
                yield return Wait(0.5f);
                { var lst = new List<string>(); foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue; var bb = r.bounds; if (bb.SqrDistance(land) > 0.35f * 0.35f) continue; lst.Add($"{r.name}[{(r.sharedMaterial != null ? r.sharedMaterial.shader.name : "-")}{(r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Intensity") ? " i" + r.sharedMaterial.GetFloat("_Intensity").ToString("0.00") : "")}] {bb.size.magnitude:0.00}m"); } Log("TEAR CRYSTAL CLOSE (QF72 2) renderers within 35 cm: " + string.Join(", ", lst)); }
                yield return Shot("f51e2_insert_the_teardrop_crystal_close");
                yield return Wait(Auto ? 0.6f : 1.6f);
                if (pI >= 0f) pmD.SetFloat("_Intensity", pI); if (sI >= 0f) smD.SetFloat("_Intensity", sI); foreach (var (l, i) in dimmed) if (l != null) l.intensity = i; if (_tearHalo != null) _tearHalo.Strength = haloWas; if (poolWas >= 0f) poolM.SetFloat("_Intensity", poolWas); if (cmD != null && cmD.HasProperty("_EmissionColor")) cmD.SetColor("_EmissionColor", ceWas); if (cmD != null && cmD.HasProperty("_BaseColor")) cmD.SetColor("_BaseColor", cbWas);
                Log($"TEAR CRYSTAL (QF72 2): the close shot of the teardrop crystal - 24 cm away, low{(found ? "" : " (NO clear spot found - first candidate)")}, {Vector3.Distance(pick, P7) * 100f:0} cm from her");
            }
            // she stays leaning over it a moment, then the archive draws its light in
            ik.LookPos = land; ik.LookW = 0.7f;
        }

        /// <summary>The archive draws its light in (the pool and the strip brighten and pull toward the well) - the memories come out of it next.</summary>
        IEnumerator ArchiveDrawsIn()
        {
            var pool = GameObject.Find("ArchiveLight_Pool"); var strip = GameObject.Find("ArchiveLight_Strip");
            var pm = pool != null ? pool.GetComponent<Renderer>().sharedMaterial : null; var sm = strip != null ? strip.GetComponent<Renderer>().sharedMaterial : null;
            Glow(WellRim, 2.2f); Glow(PlatformSurface, 1.6f);
            AudioKit.Play("europa_seal_tone", L.PlatformAt + Vector3.up, 0.5f);
            Shoot(_tearCrystalAt + Flat(L.PlatformAt - _tearCrystalAt).normalized * -1.6f + Vector3.up * 0.9f, Vector3.Lerp(_tearCrystalAt, L.PlatformAt, 0.35f) + Vector3.up * 0.1f, 46f, 0.01f);
            ImageGate.Expect(_tearCrystal, "the archive drawing its light in past the tear crystal", 0f, "f51f_");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
            {
                if (pm != null && pm.HasProperty("_Intensity")) pm.SetFloat("_Intensity", 0.32f + 0.3f * Mathf.Sin(t * Mathf.PI));
                if (sm != null && sm.HasProperty("_Intensity")) sm.SetFloat("_Intensity", 0.45f + 0.5f * Mathf.Sin(t * Mathf.PI));
                if (_tearLight != null) _tearLight.intensity = 0.9f + 0.8f * Mathf.Sin(t * Mathf.PI);
                if (t > 0.5f && t - Time.deltaTime / 1.4f <= 0.5f) StartCoroutine(Shot("f51f_the_archive_draws_its_light_in"));
                yield return null;
            }
        }

        /// <summary>"All of it." - her right hand settles on the surface beside the tear crystal.</summary>
        IEnumerator HandBesideTheCrystal()
        {
            var ik = IK; var F = Flat(Seven.transform.forward).normalized;
            var toC = Flat(_tearCrystalAt - P7); var side = toC.sqrMagnitude > 0.001f ? toC.normalized : F;
            var spot = _tearCrystalAt - side * 0.09f + Vector3.Cross(Vector3.up, side) * 0.05f + Vector3.up * 0.018f;
            ik.Ease = 1.6f; ik.RightPos = spot; ik.RightW = 1f; ik.RightPalmN = Vector3.up; ik.RightPalmW = 1f; ik.RightFingerDir = side;
            ik.LookPos = _tearCrystalAt; ik.LookW = 0.6f;
            yield return Wait(0.9f);
            var hr = HandR(); Log($"FIN_11_08 (QF71 1): her right hand settles on the surface beside the tear crystal - {Vector3.Distance(hr, spot) * 100f:0.0} cm from its mark, {Flat(hr - _tearCrystalAt).magnitude * 100f:0} cm from the crystal");
        }

        /// <summary>After "All of it.": her hand lifts off the surface again (eased).</summary>
        void HandOffTheSurface() { var ik = IK; if (ik == null) return; ik.RightW = 0f; ik.RightPalmW = 0f; ik.LookW = 0f; }

        /// <summary>FIN_13: before the pale light, one held view of the eight lights - the seven round the chamber and the small one nearest Panther.</summary>
        IEnumerator EightLights()
        {
            if (_tearCrystal == null) EnsureTearCrystal(TearSpotForContinue(), "restored on a start at the ending (it formed in FIN_11)");
            for (int i = 0; i < 7; i++) Glow(SocketLights != null && i < SocketLights.Length ? SocketLights[i] : null, 2.0f);
            var away = Flat(L.ChamberC - _tearCrystalAt); if (away.sqrMagnitude < 0.01f) away = Vector3.forward; away.Normalize();
            var camAt = L.ChamberC + away * 5.5f + Vector3.up * 8.2f;
            var look = Vector3.Lerp(L.ChamberC, _tearCrystalAt, 0.45f);
            Shoot(camAt, look, 64f, 0.01f);
            if (_tearLight != null) _tearLight.intensity = 1.6f;
            if (_tearHalo != null) _tearHalo.Strength = 1f;
            ImageGate.ExpectPoint(_tearCrystalAt + Vector3.up * 0.03f, "the eight lights: the seven round the chamber and the tear crystal nearest Panther", 0f, "f54b_");
            yield return Wait(1.0f);
            yield return Shot("f54b_the_eight_lights");
            yield return Wait(Auto ? 1.0f : 2.6f);
            bool there = _tearCrystal != null && _tearCrystal.gameObject.activeInHierarchy && Vector3.Distance(_tearCrystal.position, _tearCrystalAt) < 0.01f;
            Log($"TEAR CRYSTAL (QF71 1) at FIN_13: {(there ? "still on the archive's light, glowing" : "MISSING")} - {(there ? "PASS" : "FAIL")}; the last shot before the pale light held on the eight lights");
        }
        Vector3 TearSpotForContinue()
        {
            var F = Flat(Seven.transform.forward).normalized; var R = Vector3.Cross(Vector3.up, F);
            var cb = Cat != null ? CatBounds() : new Bounds(P7 + F, Vector3.one * 0.3f); var lean = Vector3.Dot(Flat(cb.center - P7), R) > 0f ? -R : R;
            return new Vector3(P7.x, L.Y + 0.006f, P7.z) + lean * 0.42f + F * 0.25f;
        }
    }
}
