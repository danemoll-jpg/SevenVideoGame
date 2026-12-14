using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using L = Seven.FinaleLayout;

namespace Seven
{
    /// <summary>
    /// QF69 (Dan, 2026-12-10) - the Moon finale:
    /// (23) the world names under the chamber's visions are CARVED into the wall: a curved strip on the wall's own curve, inscriptional
    ///      capitals with a lit bevel (Tools/Model/make_wall_names.py), drawn with Seven/CarvedText - lit and depth-tested, so 7, Panther
    ///      or a pedestal in front hides them. (QF55 29's TextMesh used the font's own material, whose text shader ignores depth: "THE
    ///      MOON" drew over her.) Check WALL NAME DEPTH: a render test with her in front of the Moon's name.
    /// (24) the Moon's vision moved off the chamber's entrance (its socket faces the entrance: the screen hung across the doorway) onto
    ///      the solid wall beside it (FinaleLayout.ScreenYaw); captures from the placing spot and the wide shot.
    /// (25) ONE vehicle: his drill rig (the races' model) bores in, lifts off the breach and IS his fighting platform - mounted on the
    ///      craft's Hover (the fight's Body) with the TunnelerRig rules (footprint, the sag on a stun, the deck round his levers, the
    ///      couplings her blades strike); the old built rig is hidden. Check ONE RIG.
    /// </summary>
    public partial class FinaleDirector
    {
        /// <summary>QF69 (gate): a held framing on <paramref name="look"/> picked by rendering the candidates like the gate (ViewPick):
        /// a fan round <paramref name="toward"/> (the side the camera should be on) at a few distances and heights.</summary>
        Vector3 PickView(Vector3 look, Vector3 toward, float fov, float[] dist, string what)
        {
            var cam = Cam != null ? Cam.GetComponent<Camera>() : Camera.main;
            var cands = ViewPick.Ring(look, ViewPick.Fan(toward, 25f, 3), dist, new[] { 0.8f, 1.8f, 3.0f });
            ViewPick.Pick(cam, cands, look, fov, out var pos, out var how);
            Log($"VIEW PICK (QF69 gate) {what}: {how}");
            return pos;
        }
        void PickShot(Vector3 look, Vector3 toward, float fov, float[] dist, string what) => Shoot(PickView(look, toward, fov, dist, what), look, fov, 0.01f);

        // ================================================================================== (23) the carved names
        const float CarvedCapShare = 120f / 176f;          // make_wall_names.py: capitals CAP of the texture's H
        const float CarvedMaxW = 4.0f;                     // never wider than this along the wall (the longest name gets smaller letters)
        readonly Renderer[] _carved = new Renderer[7];
        readonly bool[] _carvedTried = new bool[7];
        static Shader _carvedShader;

        void QF69WallName(int i, float a)
        {
            if (i >= 7 || ProjectionWalls == null || i >= ProjectionWalls.Length || ProjectionWalls[i] == null) return;
            var r = ProjectionWalls[i];
            if (_carved[i] == null)
            {
                if (a <= 0.01f || _carvedTried[i]) return;
                _carvedTried[i] = true;
                var tex = Resources.Load<Texture2D>("Finale/WallNames/wallname_" + i);
                if (_carvedShader == null) _carvedShader = Shader.Find("Seven/CarvedText");
                if (tex == null || _carvedShader == null || !_carvedShader.isSupported)
                {
                    Log($"WALL NAME (QF69 23): '{WorldNames[i]}' NOT carved - {(tex == null ? "Resources/Finale/WallNames/wallname_" + i + " missing (python Tools/Model/make_wall_names.py)" : "the Seven/CarvedText shader is missing / unsupported")}");
                    return;
                }
                tex.wrapMode = TextureWrapMode.Clamp;
                var b = r.bounds;
                float oldH = Mathf.Max(0.22f, b.size.y * 0.09f);                       // QF55's letter height
                float capH = oldH * 0.67f;                                              // two-thirds of it (Dan)
                float hs = capH / CarvedCapShare, ws = hs * tex.width / Mathf.Max(1f, tex.height);
                if (ws > CarvedMaxW) { hs *= CarvedMaxW / ws; capH *= CarvedMaxW / ws; ws = CarvedMaxW; }
                // on the wall's own curve, 3 cm in front of its inner face (the panels' chords are further out: it never floats)
                var c = L.ChamberC; float R = L.ChamberR - 0.03f;
                var d = Flat(b.center - c); float yaw0 = Mathf.Atan2(d.x, d.z); float span = ws / R;
                float yMid = b.min.y - hs * 0.5f - 0.08f;
                const int N = 24;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int s = 0; s <= N; s++)
                {
                    float u = s / (float)N, ang = yaw0 + (u - 0.5f) * span;
                    var o = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                    v.Add(Flat(c) + o * R + Vector3.up * (yMid - hs * 0.5f)); uv.Add(new Vector2(u, 0f)); n.Add(-o);
                    v.Add(Flat(c) + o * R + Vector3.up * (yMid + hs * 0.5f)); uv.Add(new Vector2(u, 1f)); n.Add(-o);
                    if (s < N) { int k = s * 2; t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }   // clockwise seen from inside the chamber
                }
                var mesh = new Mesh { name = "QF69_WallName_" + (i + 1) }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                var go = new GameObject("QF69_WallName_" + (i + 1));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = new Material(_carvedShader) { name = "Fin_carved_name_" + (i + 1) };
                mat.SetTexture("_BaseMap", tex);
                mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                go.transform.SetParent(r.transform.parent, true);
                _carved[i] = mr;
                Log($"WALL NAME (QF69 23): '{WorldNames[i]}' carved into the wall under its vision - capitals {capH:0.00} m (QF55: {oldH:0.00} m bold Arial), a {ws:0.00} x {hs:0.00} m strip on the wall's curve (r {R:0.00} m), {mat.shader.name} (lit, depth-tested, queue {mat.renderQueue})");
            }
            var m = _carved[i].sharedMaterial;
            m.SetFloat("_Alpha", Mathf.Clamp01(a)); m.SetFloat("_Glow", 0.18f * Mathf.Clamp01(a));
            _carved[i].gameObject.SetActive(a > 0.01f);
        }

        /// <summary>WALL NAME DEPTH (QF69 23): she stands in front of the Moon's carved name; four renders of the same frame (as it is /
        /// without the name / without her / without either) find the pixels where she covers the name's letters - in them the frame
        /// must show HER (as it is == without the name). Plus the material's own depth test.</summary>
        IEnumerator WallNameDepth(int i)
        {
            var nm = i < 7 ? _carved[i] : null;
            if (nm == null || !nm.gameObject.activeInHierarchy) { Log($"WALL NAME DEPTH (QF69 23): FAIL - no carved name under vision {i + 1} to test"); yield break; }
            var mat = nm.sharedMaterial;
            bool depthTested = mat != null && mat.shader != null && mat.shader.name == "Seven/CarvedText";
            var N = nm.bounds.center; var inward = Flat(L.ChamberC - N).normalized;
            var keepAt = P7; var keepF = Seven.transform.forward;
            var spot = new Vector3(N.x, L.Y, N.z) + inward * 2.0f;
            Seven.Place(spot, inward); Seven.Lock(true);
            Vector3? catKeep = null; if (Cat != null) { catKeep = Cat.transform.position; Cat.Place(spot + Vector3.Cross(Vector3.up, inward) * 1.6f + inward * 0.6f, inward); }
            var camPos = new Vector3(N.x, L.Y + 1.0f, N.z) + inward * 6.5f;
            Shoot(camPos, N, 40f, 0.01f);
            yield return Wait(0.4f);
            var cam = Cam != null ? Cam.GetComponent<Camera>() : Camera.main;
            int overlap = 0, leaks = 0, herPx = 0, namePx = 0;
            if (cam != null)
            {
                var her = new List<Renderer>(); foreach (var rr in Seven.GetComponentsInChildren<Renderer>()) if (rr.enabled) her.Add(rr);
                var A = Grab(cam);                                         // as it is
                nm.enabled = false; var B = Grab(cam);                      // without the name
                // "without her" keeps her shadow (ShadowsOnly): only her body is compared, never her shadow on the wall over the letters
                var modes = new ShadowCastingMode[her.Count]; for (int q = 0; q < her.Count; q++) { modes[q] = her[q].shadowCastingMode; if (modes[q] == ShadowCastingMode.Off) her[q].enabled = false; else her[q].shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
                var D = Grab(cam);                                          // without either
                nm.enabled = true; var C = Grab(cam);                       // without her
                for (int q = 0; q < her.Count; q++) { her[q].shadowCastingMode = modes[q]; her[q].enabled = true; }
                const float T = 0.02f; int w = 640, h = 360;
                bool Her(int k) => Mathf.Abs(A[k] - C[k]) > T || Mathf.Abs(B[k] - D[k]) > T;
                bool Name(int k) => Mathf.Abs(C[k] - D[k]) > T;
                for (int y = 2; y < h - 2; y++) for (int x = 2; x < w - 2; x++)
                {
                    int k = y * w + x; bool hr = Her(k), nmk = Name(k); if (hr) herPx++; if (nmk) namePx++;
                    // inside both, two pixels in from her outline (her edge's antialiasing is not a leak)
                    if (!hr || !nmk || !Her(k - 2) || !Her(k + 2) || !Her(k - 2 * w) || !Her(k + 2 * w)) continue;
                    overlap++; if (Mathf.Abs(A[k] - B[k]) > T) leaks++;
                }
            }
            bool pass = depthTested && overlap > 0 && leaks <= overlap / 100;
            Log($"WALL NAME DEPTH (QF69 23): {(pass ? "PASS" : "FAIL")} - '{WorldNames[i]}' with 7 in front: material {(mat != null ? mat.shader.name : "none")} ({(depthTested ? "depth-tested, ZTest LEqual" : "NOT depth-tested")}); her pixels {herPx}, the name's {namePx}, where she covers the letters {overlap}: the name drawn over her in {leaks} (must be 0)");
            ImageGate.Expect(Seven.transform, "7 standing in front of the Moon's carved name (it must not draw over her)");
            yield return Shot("q69_23a_her_in_front_of_the_moon_name");
            Seven.Place(keepAt, keepF); Seven.Lock(true); if (Cat != null && catKeep.HasValue) Cat.Place(catKeep.Value, keepF);
        }
        RenderTexture _depthRT; Texture2D _depthTex;
        float[] Grab(Camera cam)
        {
            if (_depthRT == null) _depthRT = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGBHalf) { name = "QF69WallNameDepthRT" };
            if (_depthTex == null) _depthTex = new Texture2D(640, 360, TextureFormat.RGBAHalf, false, true);
            var ad = cam.GetComponent<UniversalAdditionalCameraData>(); bool pp = ad != null && ad.renderPostProcessing;
            if (ad != null) ad.renderPostProcessing = false;                                     // bloom would spread the letters' glow onto her
            try
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = _depthRT };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
                else { var tt = cam.targetTexture; cam.targetTexture = _depthRT; cam.Render(); cam.targetTexture = tt; }
            }
            finally { if (ad != null) ad.renderPostProcessing = pp; }
            var prev = RenderTexture.active; RenderTexture.active = _depthRT;
            _depthTex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); _depthTex.Apply(false);
            RenderTexture.active = prev;
            var px = _depthTex.GetPixels(); var l = new float[px.Length];
            for (int k = 0; k < px.Length; k++) l[k] = Mathf.Clamp(px[k].r * 0.2126f + px[k].g * 0.7152f + px[k].b * 0.0722f, 0f, 4f);
            return l;
        }

        /// <summary>(23 / 24) after the Moon crystal goes in: its vision on the solid wall from where she placed it and from the wide
        /// shot, then the depth test of its carved name.</summary>
        IEnumerator QF69MoonChecks(Vector3 stand, Vector3 toS)
        {
            var wall = ProjectionWalls != null && ProjectionWalls.Length > 0 ? ProjectionWalls[0] : null;
            if (wall == null) yield break;
            var wc = wall.bounds.center; var inward = Flat(L.ChamberC - wc).normalized;
            float yaw = Mathf.Atan2(wc.x - L.ChamberC.x, wc.z - L.ChamberC.z) * Mathf.Rad2Deg; if (yaw < 0f) yaw += 360f;
            Log($"MOON SCREEN (QF69 24): the Moon's vision at {yaw:0.0} deg on the chamber wall - {(L.ScreenOnSolidWall(yaw, 3.2f) ? "solid wall behind it (clear of the entrance 348-12 deg and the side bay)" : "OVER AN OPENING")}");
            if (!Shots) yield break;
            Shoot(stand - toS * 1.3f + Vector3.up * 1.75f, wc, 50f, 0.01f);
            ImageGate.ExpectPoint(wc + inward * 0.05f, "the Moon's vision on a solid wall (from where she placed the dodecahedron)");
            yield return Wait(0.3f);
            yield return Shot("q69_24a_moon_vision_from_the_placing_spot");
            ImageGate.ExpectPoint(wc + inward * 0.05f, "the Moon's vision on a solid wall (wide)");
            yield return Cap.ShotFrom("q69_24b_moon_vision_wide", L.ChamberC - inward * 3.0f + Vector3.up * 3.6f + Vector3.Cross(Vector3.up, inward) * 2.0f, wc + Vector3.down * 0.6f, 60f);
            yield return WallNameDepth(0);
        }
        /// <summary>(23) all seven lit: two wide frames across the chamber (the names carved under each vision).</summary>
        IEnumerator QF69AllNames()
        {
            if (!Shots) yield break;
            int lit = 0; foreach (var r in _carved) if (r != null && r.gameObject.activeInHierarchy) lit++;
            Log($"WALL NAMES (QF69 23): {lit} / 7 carved names lit with their visions");
            ImageGate.ExpectPoint(L.ChamberC + new Vector3(0f, 2.6f, -8f), "the chamber's walls, the visions lit, their names carved under them (south)");
            yield return Cap.ShotFrom("q69_23b_all_seven_names_wide_south", L.ChamberC + new Vector3(0f, 4.4f, 11.5f), L.ChamberC + new Vector3(0f, 2.4f, -6f), 80f);
            ImageGate.ExpectPoint(L.ChamberC + new Vector3(0f, 2.6f, 8f), "the chamber's walls, the visions lit, their names carved under them (north)");
            yield return Cap.ShotFrom("q69_23c_all_seven_names_wide_north", L.ChamberC + new Vector3(0f, 4.4f, -11.5f), L.ChamberC + new Vector3(0f, 2.4f, 6f), 80f);
        }

        // ================================================================================== (25) one rig
        const float RigLen = 5.2f;                 // the races' rig as modelled (it fits the side bay between its shutters)
        bool _rigFit, _rigMounted;
        readonly List<Renderer> _oldRig = new List<Renderer>();
        void FitRig() { if (DrillRig == null || _rigFit) return; DrillRig.gameObject.SetActive(true); DrillRig.Fit(Tunneler, RigLen); _rigFit = true; }
        bool OldRigPart(Renderer r) => r != null && !(r is ParticleSystemRenderer) && !(DrillRig != null && r.transform.IsChildOf(DrillRig.transform)) && !(Tunneler != null && r.transform.IsChildOf(Tunneler));
        /// <summary>Every piece of the old built rig (its hull, arms, thrusters, lights' housings, couplings until they move) is hidden.</summary>
        void HideOldRig()
        {
            if (DrillRig == null || TunnelerCraft == null) return;
            foreach (var r in TunnelerCraft.GetComponentsInChildren<Renderer>(true)) if (OldRigPart(r) && r.enabled) { r.enabled = false; if (!_oldRig.Contains(r)) _oldRig.Add(r); }
            if (Rig != null && Rig.WorkLights != null) foreach (var l in Rig.WorkLights) if (l != null && !l.transform.IsChildOf(DrillRig.transform)) l.enabled = false;
        }
        /// <summary>The drill rig becomes the fighting platform: on the craft's Hull (it bobs, tilts, sags with the fight's Body), him at
        /// its levers, the rules of TunnelerRig sized to it. craftToRig: the craft comes to where the rig stopped (FIN_08's breach);
        /// else the rig goes onto the craft where it stands (a checkpoint).</summary>
        void MountDrillRig(bool craftToRig)
        {
            if (DrillRig == null || TunnelerCraft == null || Rig == null) return;
            EnsureHover(); FitRig(); TunnelerCraft.gameObject.SetActive(true); DrillRig.gameObject.SetActive(true);
            if (craftToRig)
            {
                var p = DrillRig.transform.position; var f = Flat(DrillRig.transform.forward); if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
                TunnelerCraft.SetPositionAndRotation(new Vector3(p.x, L.Y, p.z) - f.normalized * 0.2f, Quaternion.LookRotation(f));
                if (_hover != null) { _hover.localPosition = Vector3.zero; _hover.localRotation = Quaternion.identity; }   // it lifts off from the floor (TickRig)
            }
            var hull = Rig.Hull != null ? Rig.Hull : _hover;
            DrillRig.transform.SetParent(hull, false); DrillRig.transform.localPosition = new Vector3(0f, 0f, 0.2f); DrillRig.transform.localRotation = Quaternion.identity;
            if (Tunneler != null && DrillRig.Stand != null && !Tunneler.IsChildOf(DrillRig.Stand)) DrillRig.Board(Tunneler);
            HideOldRig();
            // the rig's surface (its readable meshes, the cone left out) in its own space
            var verts = new List<Vector3>();
            foreach (var mf in DrillRig.GetComponentsInChildren<MeshFilter>(true))
            {
                if (DrillRig.Cone != null && mf.transform.IsChildOf(DrillRig.Cone.transform)) continue;
                var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                var vs = m.vertices; var tr = mf.transform;
                for (int k = 0; k < vs.Length; k += 2) verts.Add(DrillRig.transform.InverseTransformPoint(tr.TransformPoint(vs[k])));
            }
            float halfW = 0f; foreach (var q in verts) halfW = Mathf.Max(halfW, Mathf.Abs(q.x)); if (halfW < 0.3f) halfW = 0.93f;
            float k0 = DrillRig.transform.lossyScale.x;
            Rig.HighDeck = true; Rig.DeckCentre = DrillRig.Stand; Rig.TiltScale = 0.6f;
            Rig.HalfLen = DrillRig.Length * 0.5f; Rig.HalfWidth = halfW * k0;
            Rig.Radius = Rig.HalfLen + 0.08f;
            Rig.DeckTop = DrillRig.Stand != null ? hull.InverseTransformPoint(DrillRig.Stand.position).y : 1.2f * k0;
            Rig.DeckR = Mathf.Clamp(Rig.HalfWidth - 0.08f, 0.5f, 0.85f);
            // the thrusters' exhaust under its belly (four corners)
            if (Rig.Thrusters != null) for (int i = 0; i < Rig.Thrusters.Length; i++) if (Rig.Thrusters[i] != null)
            {
                var lp = new Vector3((i % 2 == 0 ? -1f : 1f) * halfW * 0.6f, 0.04f, (i < 2 ? -1f : 1f) * 1.5f);
                Rig.Thrusters[i].position = DrillRig.transform.TransformPoint(lp);
            }
            // the power couplings her arc blades strike: onto its flanks and its front plate, on the surface
            int placed = 0;
            if (Rig.Couplings != null)
            {
                var targets = new List<(Vector3 at, Vector3 outw)>();
                foreach (var s in new[] { -1f, 1f })
                    foreach (var zt in new[] { -1.5f, 0.2f })
                    {
                        Vector3 best = new Vector3(s * halfW, 0.75f, zt); float bs = -1e9f;
                        foreach (var q in verts) if (Mathf.Abs(q.z - zt) < 0.3f && q.y > 0.35f && q.y < 1.15f && s * q.x > bs) { bs = s * q.x; best = q; }
                        targets.Add((best, new Vector3(s, 0f, 0f)));
                    }
                foreach (var s in new[] { -1f, 1f })
                {
                    Vector3 best = new Vector3(s * 0.45f, 0.8f, 0.95f); float bz = -1e9f;
                    foreach (var q in verts) if (q.z < 1.05f && s * q.x > 0.2f && s * q.x < 0.75f && q.y > 0.45f && q.y < 1.2f && q.z > bz) { bz = q.z; best = q; }
                    targets.Add((best, new Vector3(s * 0.25f, 0.2f, 1f).normalized));
                }
                for (int i = 0; i < Rig.Couplings.Length && i < targets.Count; i++)
                {
                    var cr = Rig.Couplings[i]; if (cr == null) continue; var root = cr.transform.parent != null ? cr.transform.parent : cr.transform;
                    var wo = DrillRig.transform.TransformDirection(targets[i].outw).normalized;
                    root.SetParent(DrillRig.transform, true);
                    root.SetPositionAndRotation(DrillRig.transform.TransformPoint(targets[i].at) + wo * 0.03f, Quaternion.LookRotation(wo, Vector3.up));
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; _oldRig.Remove(r); }
                    placed++;
                }
            }
            // its own work lamps are the rig's lights now (PowerDown puts them out)
            DrillRig.WorkLamps(true);
            var lamps = new List<Light>(); foreach (var l in DrillRig.GetComponentsInChildren<Light>(true)) if (l.name == "WorkFlood" || l.name == "WorkCab") lamps.Add(l);
            if (lamps.Count > 0) Rig.WorkLights = lamps.ToArray();
            if (DrillRig.Cone != null) DrillRig.Cone.Rpm = 40f;
            L.RigProps = new Vector3[0];                                                    // nothing parked: the rig is him
            CameraBodyGuard.Extra.Clear(); CameraBodyGuard.Extra.AddRange(TunnelerCraft.GetComponentsInChildren<Renderer>());
            _rigMounted = true;
            Log($"ONE RIG (QF69 25): his drill rig is his fighting platform - {DrillRig.Length:0.0} m long, {Rig.HalfWidth * 2f:0.0} m wide, him at its levers (deck {Rig.DeckTop:0.00} m up, r {Rig.DeckR:0.00}), footprint 3 circles r {Rig.HalfWidth + 0.08f:0.00}, {placed} power couplings on its surface ({verts.Count} surface points), the old built rig hidden ({_oldRig.Count} renderers){(craftToRig ? " - it lifts off the breach" : " - mounted at a checkpoint")}");
        }

        /// <summary>Every frame (TickRig): the cone spins with the fight's drill, grit sprays on an attack; ONE RIG is sampled.</summary>
        void TickQF69Rig()
        {
            if (_rigMounted && DrillRig != null && Rig != null)
            {
                if (DrillRig.Cone != null) DrillRig.Cone.Rpm = Mathf.Max(0f, Rig.ArmDrillSpeed) / 6f;
                bool spray = _fight != null && !_fight.Over && _fight.State == BossFight.St.Active;
                if (DrillRig.Spray != null) { if (spray && !DrillRig.Spray.isEmitting) DrillRig.Spray.Play(true); else if (!spray && DrillRig.Spray.isEmitting) DrillRig.Spray.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            }
            if (_oneRigOn && TunnelerCraft != null && TunnelerCraft.gameObject.activeInHierarchy && (Time.frameCount % 5) == 0)
            {
                _oneRigFrames++; bool bad = false;
                // the old rig's pieces: everything it was built from (under its Hull) and every renderer hidden at the mount
                var hullT = Rig != null && Rig.Hull != null ? Rig.Hull : TunnelerCraft;
                foreach (var r in hullT.GetComponentsInChildren<Renderer>()) if (r.enabled && OldRigPart(r)) { bad = true; if (_oneRigWhat.Count < 6 && !_oneRigWhat.Contains(r.name)) _oneRigWhat.Add(r.name); }
                foreach (var r in _oldRig) if (r != null && r.enabled && r.gameObject.activeInHierarchy && OldRigPart(r)) { bad = true; if (_oneRigWhat.Count < 6 && !_oneRigWhat.Contains(r.name)) _oneRigWhat.Add(r.name); }
                if (bad) _oneRigBad++;
                if (DrillRig != null && DrillRig.gameObject.activeInHierarchy) _oneRigShown++; else _oneRigMissing++;
            }
        }
        bool _oneRigOn; int _oneRigFrames, _oneRigBad, _oneRigShown, _oneRigMissing; readonly List<string> _oneRigWhat = new List<string>();
        void OneRigStart() { if (DrillRig == null) { Log("ONE RIG (QF69 25): no drill rig in this build (the model's export is missing) - the old built rig fights"); return; } _oneRigOn = true; }
        void OneRigReport(string at)
        {
            if (!_oneRigOn) return; _oneRigOn = false;
            bool pass = _oneRigBad == 0 && _oneRigMissing == 0 && _oneRigFrames > 0;
            Log($"ONE RIG (QF69 25): {(pass ? "PASS" : "FAIL")} - from his entrance to {at}: {_oneRigFrames} frames sampled, the old built rig visible in {_oneRigBad} (must be 0){(_oneRigWhat.Count > 0 ? " - " + string.Join(", ", _oneRigWhat) : "")}, his drill rig shown in {_oneRigShown}, missing in {_oneRigMissing} (must be 0)");
        }

        /// <summary>(25) the fight on the new rig, from the side: him at the levers mid-attack, the sag on a stun, her on its deck.</summary>
        IEnumerator QF69FightShots()
        {
            if (!Shots || _fight == null || DrillRig == null) yield break;
            bool levers = false, sag = false, deck = false;
            while (_fight != null && !_fight.Over && !_fight.Dazed && (!levers || !sag || !deck))
            {
                var c = TunnelerCraft.position; var f = Flat(TunnelerCraft.forward).normalized; var sd = Vector3.Cross(Vector3.up, f);
                Vector3 SideCam(float dist) { var p = c + sd * dist + f * 1.2f + Vector3.up * 2.0f; var q = L.ClampArena(p, 1.2f, 0f); return new Vector3(q.x, p.y, q.z); }
                if (!levers && _fight.State == BossFight.St.Active)
                {
                    levers = true;
                    ImageGate.Expect(Tunneler != null ? Tunneler : TunnelerCraft, "Tunneler at his drill rig's levers, mid-attack");
                    yield return Cap.ShotFrom("q69_25a_at_the_levers_mid_fight", SideCam(6.5f), (Tunneler != null ? Tunneler.position : c) + Vector3.up * 1.4f, 50f);
                }
                if (!sag && Rig != null && Rig.Dropped)
                {
                    sag = true; yield return Wait(0.9f);
                    ImageGate.Expect(DrillRig.transform, "his drill rig sagging onto the floor, stunned");
                    yield return Cap.ShotFrom("q69_25b_stun_sag", SideCam(6.5f), c + Vector3.up * 0.9f, 52f);
                }
                if (!deck && Rig != null && Rig.Dropped && Rig.DeckZone != null && Rig.DeckZone.Enabled && _fight.AutoPilot)
                {
                    deck = true;
                    // (staged for the capture, check runs only: the autopilot strikes from the floor; a player jumps up)
                    var at = Rig.DeckC + f * Mathf.Min(0.7f, Rig.DeckR - 0.1f);
                    Seven.transform.SetPositionAndRotation(new Vector3(at.x, Ground.Height(at.x, at.z), at.z), Quaternion.LookRotation(-f));      // QF75: not Place(): it took her out of the fight for good (the pilot's throws and blows did nothing from here on)
                    yield return Wait(0.3f);
                    bool up = P7.y > L.Y + 0.3f;
                    Log($"ONE RIG (QF69 25): 7 on its deck (staged for the capture) - {(up ? $"standing {P7.y - L.Y:0.00} m up on it" : "NOT on it (the deck zone did not take her)")}");
                    ImageGate.Expect(Seven.transform, "7 on the drill rig's deck beside Tunneler");
                    yield return Cap.ShotFrom("q69_25c_her_on_its_deck", SideCam(6.0f), P7 + Vector3.up * 1.2f, 50f);
                }
                yield return null;
            }
        }
    }
}
