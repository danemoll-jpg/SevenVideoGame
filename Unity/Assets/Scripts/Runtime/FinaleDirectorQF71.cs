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

        /// <summary>Where a tear sits on her right cheek, in the head bone's space: her drawn face (baked mesh) under the right eye, 3 mm
        /// out. Measured once while she stands (before FIN_10's kneel).</summary>
        void CalibrateTear()
        {
            if (_tearCalib) return;
            var head = HeadBone; var an = SevenAnim; if (head == null || an == null) return;
            var F = Flat(Seven.transform.forward).normalized; var U = Vector3.up; var R = Vector3.Cross(U, F);
            var guess = head.position + U * 0.055f + F * 0.07f + R * 0.034f;
            Vector3 best = guess + F * 0.02f; float bestF = -9f; int n = 0;
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled || smr.sharedMesh == null) continue;
                string nm = smr.name.ToLowerInvariant(); if (nm.Contains("hair") || nm.Contains("pony")) continue;
                var m = new Mesh(); smr.BakeMesh(m, true); var mx = smr.transform.localToWorldMatrix;
                foreach (var lv in m.vertices)
                {
                    var w = mx.MultiplyPoint3x4(lv); var d = w - guess;
                    if (Mathf.Abs(Vector3.Dot(d, U)) > 0.009f || Mathf.Abs(Vector3.Dot(d, R)) > 0.009f) continue;
                    float f = Vector3.Dot(w - head.position, F); if (f > 0.16f) continue;       // the face, not a lock of hair in front of it
                    n++; if (f > bestF) { bestF = f; best = w; }
                }
                Destroy(m);
            }
            var at = best + F * 0.0035f;
            _tearLocal = head.InverseTransformPoint(at); _tearRotL = Quaternion.Inverse(head.rotation) * Quaternion.LookRotation(F, U);
            _tearCalib = true;
            Log($"TEAR (QF71 1): her right cheek measured on her drawn face ({n} points under the eye; {bestF * 100f:0.0} cm in front of the head bone) - the tear sits 3.5 mm off it");
        }

        static Material TearMat()
        {
            if (_tearMat != null) return _tearMat;
            _tearMat = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = "Tear" };
            if (_tearMat.HasProperty("_BaseColor")) _tearMat.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.92f));
            if (_tearMat.HasProperty("_Smoothness")) _tearMat.SetFloat("_Smoothness", 0.97f);
            _tearMat.EnableKeyword("_EMISSION"); if (_tearMat.HasProperty("_EmissionColor")) _tearMat.SetColor("_EmissionColor", Color.white * 0.55f);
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

        /// <summary>FIN_10: the tear wells on her right cheek (and a wet line under it), parented to her head; it stays until it falls in FIN_11.</summary>
        void TearOnCheek()
        {
            CalibrateTear();
            var head = HeadBone; if (head == null || _tear != null) return;
            var go = new GameObject("Tear"); _tear = go.transform; _tear.SetParent(head, false);
            _tear.localPosition = _tearLocal; _tear.localRotation = _tearRotL;
            var drop = new GameObject("Tear_Drop"); drop.transform.SetParent(_tear, false);
            drop.AddComponent<MeshFilter>().sharedMesh = DropMesh(0.0034f, 0.009f); var mr = drop.AddComponent<MeshRenderer>(); mr.sharedMaterial = TearMat(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the wet line it left: a thin bright streak up the cheek toward the eye
            var streak = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(streak.GetComponent<Collider>()); streak.name = "Tear_Streak"; streak.transform.SetParent(_tear, false);
            streak.transform.localPosition = new Vector3(0f, 0.014f, -0.001f); streak.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); streak.transform.localScale = new Vector3(0.0016f, 0.024f, 1f);
            streak.GetComponent<Renderer>().sharedMaterial = Markers.Additive(0.35f); streak.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(TearWells());
            Log("TEAR (QF71 1): a tear on her right cheek (FIN_10, with \"I have eight more\")");
        }
        IEnumerator TearWells()
        {
            var t0 = _tear; if (t0 == null) yield break;
            var drop = t0.Find("Tear_Drop");
            for (float t = 0f; t < 1f && drop != null; t += Time.deltaTime / 1.2f) { drop.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, t); drop.localPosition = Vector3.down * 0.004f * t; yield return null; }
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
            if (_tear == null) TearOnCheek();                       // a start at the ending's checkpoint: the tear is there already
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
                var below = _tear != null ? new Vector3(_tear.position.x, floorY, _tear.position.z) : P7 + lean * 0.4f;
                ik.LookPos = below; ik.LookW = 0.85f * u;
                yield return null;
            }
            // the tear on her cheek, close, as she leans over the light
            TearCloseUp(24f);
            ImageGate.Expect(_tear != null ? _tear : Seven.transform, "a tear on her cheek as she leans over the archive's light", 0f, "f51c_");
            yield return Wait(0.7f);
            yield return Shot("f51c_insert_the_tear_on_her_cheek");
            // it slides to her jaw and falls: slow, catching the light
            var drop = _tear != null ? _tear.Find("Tear_Drop") : null;
            Vector3 from = _tear != null ? _tear.position : HerHead;
            if (_tear != null) _tear.SetParent(null, true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { var head = HeadBone; if (head != null && _tear != null) _tear.position = head.TransformPoint(_tearLocal) + Vector3.down * 0.022f * Mathf.SmoothStep(0f, 1f, t); yield return null; }
            from = _tear != null ? _tear.position : from;
            var land = new Vector3(from.x, floorY, from.z);
            // never onto him: slide the landing out of his body's footprint, away from him
            if (Cat != null) { var b = CatBounds(); b.Expand(new Vector3(0.08f, 1f, 0.08f)); for (int k = 0; k < 12 && b.Contains(new Vector3(land.x, b.center.y, land.z)); k++) land += lean * 0.04f; }
            var streak = _tear != null ? _tear.Find("Tear_Streak") : null; if (streak != null) streak.gameObject.SetActive(false);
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
