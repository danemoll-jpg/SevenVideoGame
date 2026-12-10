using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF45 (9 / 15) - the ONE way a rune is collected. Dan (Europa, then the asteroid): "she leaves without taking the rune".
    /// What went wrong: each chapter's award was a saved flag plus a 7 cm copy switched on near her hand for about a second (no
    /// hold, no hand on it), while the real rune stayed on its pedestal - and the end-of-chapter check only asked whether the
    /// FLAG had been set once ("awards 1, must be 1"), so it passed while nothing on screen was taken.
    /// Now: she takes the rune itself in both hands (HoldPose - palms on its faces), lifts it clear of its holder
    /// (RuneHolderCheck: no clipping), it answers and draws itself in to the size of the other records, and the insert shows it
    /// settling into its place in her rune case beside the ones she already has. The holder stays empty from then on.
    /// QF50 (2 / 9): no rune changes size any more - each is RuneSizes.Span (15 cm) on its holder, in her hands and in the case
    /// (RUNE SIZE logs all three); Mars's "counterpart rising out of the great tetrahedron" is gone - she takes the tetrahedron itself.
    /// <see cref="Exit"/> is called by every chapter before its way home and fails when any of it did not happen on screen.
    /// </summary>
    public static class RuneTake
    {
        class State { public int HeldFrames; public float Gap = 9f, MaxGap; public bool Held, InCase, Awarded, Empty, HandsClear = true; public int Takes; }
        static readonly Dictionary<string, State> _got = new Dictionary<string, State>();
        static readonly List<string> _exits = new List<string>(); static int _failed;
        static State Of(string ch) { if (!_got.TryGetValue(ch, out var s)) _got[ch] = s = new State(); return s; }
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(s); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static IEnumerator Shot(string n) { if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) yield return ChapterCapture.I.Shot(n); }
        static Vector3 ClearCam(Vector3 look, params Vector3[] cands)
        {
            foreach (var c in cands) if (ChapterCamera.ClearLine(c, look) && !RideProbe.Overlap(c, 0.2f, null, null, false)) return c;
            return cands[0];
        }

        /// <summary>She takes <paramref name="rune"/> (index = its place in <see cref="RecordSet.All"/>). grow = it starts at no size
        /// (a counterpart rising out of the rune that stays). rise = how far it is lifted straight up before it comes to her.</summary>
        public static IEnumerator Take(string chapter, int index, ChapterSeven s, ChapterCamera cam, Transform rune, Transform holder, string prefix, Func<bool> award, float rise = 0.3f, bool grow = false, IEnumerator openHolder = null)
        {
            var st = Of(chapter); st.Takes++; grow = false;                      // QF50 (2): nothing rises out of a rune that stays
            float sizeHolder = RuneSizes.Measure(rune), sizeHands = 0f;
            if (rune == null) { if (award != null) award(); Log($"RUNE TAKEN (QF45 9/15) {chapter}: FAIL - no rune object in the scene"); yield break; }
            var rec = RecordSet.All[Mathf.Clamp(index, 0, RecordSet.All.Length - 1)];
            var fw = Flat(rune.position - s.transform.position).normalized; if (fw.sqrMagnitude < 0.01f) fw = Flat(s.transform.forward).normalized;
            var r = Vector3.Cross(Vector3.up, fw);
            // QF69 (14): she stands where the holder's real shape lets her (its meshes, not a fixed number): just outside it, facing it
            {
                var spot = StandSpot(rune, holder, fw, s.transform.position.y, out float need, out string why);
                float cur = Flat(rune.position - s.transform.position).magnitude;
                bool move = cur < need - 0.03f && need <= 0.8f;                  // only ever a step back out of the holder (never further than her reach)
                if (move) s.Place(spot, fw);
                Log($"STAND SPOT (QF69 14) {chapter}: the {rec.Name}'s holder needs her {need:0.00} m from its axis ({why}); she was at {cur:0.00} m{(move ? " - placed there" : " - kept")}");
            }
            s.Lock(true);
            for (float t = 0f; t < 0.8f && Vector3.Angle(Flat(s.transform.forward), fw) > 1f; t += Time.deltaTime) { s.transform.rotation = Quaternion.RotateTowards(s.transform.rotation, Quaternion.LookRotation(fw), 300f * Time.deltaTime); yield return null; }
            var feet = s.transform.position; var p0 = rune.position; var scale0 = rune.localScale;
            if (openHolder != null) yield return openHolder;
            rune.gameObject.SetActive(true);
            CrystalWatch.Track(chapter, rune);                                   // QF69 (6): takes / drops as seen on screen (home = here, its holder open)
            var mid = Vector3.Lerp(feet + Vector3.up * 1.25f, p0, 0.5f);
            cam.Subjects.Clear();
            cam.Shot(ClearCam(mid, mid + r * 2.0f - fw * 0.2f + Vector3.up * 0.25f, mid - r * 2.0f - fw * 0.2f + Vector3.up * 0.25f, mid + r * 1.5f - fw * 1.2f + Vector3.up * 0.5f, mid - r * 1.5f - fw * 1.2f + Vector3.up * 0.5f), mid, 0.01f, true, 40f);
            if (grow)
            {
                // the counterpart rises out of the rune toward her, growing to its size
                var from = p0; var to = feet + Vector3.up * 1.16f + fw * 0.5f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f) { float u = Mathf.SmoothStep(0f, 1f, t); rune.localScale = scale0 * Mathf.Clamp01(u * 1.6f); rune.position = Vector3.Lerp(from, to, u); yield return null; }
                rune.localScale = scale0; rune.position = to; p0 = to; rise = 0.04f;
            }
            // QF69 (14): her cupped hands go UNDER a small crystal's sides (HandHold.Cup) - while it still sat on its holder they went
            // into the holder's top (Mars: the pedestal's lip, 12-15 cm in radius, is wider than the tetrahedron's 7 cm base). It answers
            // her reach first: it rises just clear of the holder (the measured top + room for her hands under it), then her hands close.
            var chk = holder != null && !grow ? RuneHolderCheck.Watch(rune, holder, $"{chapter}: the {rec.Name} lifted out") : null;
            var hands = HandClearCheck.Watch(chapter, s.GetComponentInChildren<Animator>(), rune, holder, $"her hands on the {rec.Name}");
            {
                float bottom0 = RuneBottom(rune), top = HolderTop(rune, holder, RuneSizes.R + 0.16f), lift = 0f;
                if (top > -1e8f) lift = Mathf.Clamp(top + HandsUnder - bottom0, 0f, 0.25f);
                if (lift > 0.005f)
                {
                    AudioKit.Play("energy_point", p0, 0.45f);
                    var to = p0 + Vector3.up * lift;
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { rune.position = Vector3.Lerp(p0, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                    rune.position = to; p0 = to; rise = Mathf.Max(0.04f, rise - lift);
                }
                Log($"HAND ROOM (QF69 14) {chapter}: the holder's top {(top > -1e8f ? ((bottom0 - top) * 100f).ToString("0") + " cm under the crystal's base" : "not found under it")} - it rose {lift * 100f:0} cm (room for her hands {HandsUnder * 100f:0} cm) before her hands closed");
            }
            var hold = HoldPose.On(s.gameObject);
            hold.Hold(rune, true, true, $"the {rec.Name} ({chapter})");
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) yield return null;
            ImageGate.Expect(rune, $"her hands on the {rec.Name}", 0f, prefix + "_a");
            yield return Shot(prefix + "_a_her_hands_on_the_" + rec.Name);
            // QF69 (14): the proof frame - her hands on the crystal with its holder in view (from the side, a little low)
            {
                var lookP = rune.position + Vector3.down * 0.2f;
                cam.Shot(ClearCam(lookP, lookP + r * 1.4f + fw * 0.3f + Vector3.up * 0.3f, lookP - r * 1.4f + fw * 0.3f + Vector3.up * 0.3f, lookP + r * 1.1f - fw * 0.5f + Vector3.up * 0.45f, lookP - r * 1.1f - fw * 0.5f + Vector3.up * 0.45f), lookP, 0.01f, true, 42f);
                ImageGate.Expect(rune, $"her hands on the {rec.Name}, its holder in view", 0f, prefix + "_a2");
                for (float t = 0f; t < 0.25f; t += Time.deltaTime) yield return null;
                yield return Shot(prefix + "_a2_hands_on_the_" + rec.Name + "_holder_in_view");
            }
            // lifted straight up out of its holder, over to her at that height, then down between her hands (never back through it)
            AudioKit.Play("energy_point", p0, 0.6f);
            var up = p0 + Vector3.up * rise; var held = feet + Vector3.up * 1.16f + fw * 0.37f;
            if (holder != null && !grow)
            {
                // clear of the pedestal's top where the rune hangs over its edge
                var rb = rune.GetComponentInChildren<Renderer>(); float rr = rb != null ? Mathf.Min(rb.bounds.extents.x, rb.bounds.extents.y) : 0.2f, lift = 0f;
                foreach (var hr in holder.GetComponentsInChildren<Renderer>())
                {
                    if (rb != null && hr.transform.IsChildOf(rune)) continue;
                    var b = hr.bounds; var n = new Vector2(Mathf.Clamp(held.x, b.min.x, b.max.x) - held.x, Mathf.Clamp(held.z, b.min.z, b.max.z) - held.z);
                    if (n.magnitude < rr && b.max.y > held.y - rr && b.max.y < held.y + rr) lift = Mathf.Max(lift, b.max.y - (held.y - rr) + 0.02f);
                }
                held.y += Mathf.Min(lift, 0.15f);
            }
             var over = new Vector3(held.x, up.y, held.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { rune.position = Vector3.Lerp(p0, up, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { rune.position = Vector3.Lerp(up, over, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { rune.position = Vector3.Lerp(over, held, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            rune.position = held;
            if (chk != null) chk.Stop();
            if (hands != null) st.HandsClear = hands.Stop();
            st.Empty = true;
            var look = Vector3.Lerp(held, feet + Vector3.up * 1.5f, 0.4f);
            cam.Shot(ClearCam(look, look + r * 1.25f + fw * 0.75f + Vector3.up * 0.15f, look - r * 1.25f + fw * 0.75f + Vector3.up * 0.15f, look + r * 1.5f + Vector3.up * 0.2f, look - r * 1.5f + Vector3.up * 0.2f), look, 0.01f, true, 40f);
            ImageGate.Expect(rune, $"the {rec.Name} in her hands", 0f, prefix + "_b");
            var an = s.GetComponentInChildren<Animator>(); var mf = rune.GetComponentInChildren<MeshFilter>(); var surf = mf != null ? new HandHold.Surface(mf.transform, mf.sharedMesh) : null;
            bool shot = false;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                rune.position = held;
                if (!shot && t > 0.7f) { shot = true; yield return Shot(prefix + "_b_held_in_both_hands"); }
                yield return new WaitForEndOfFrame();                              // the pose as drawn (the hold runs in LateUpdate)
                if (an != null && surf != null && t > 0.5f && HandHold.Palm(an, false, out var pl, out _, out _) && HandHold.Palm(an, true, out var pr, out _, out _))
                {
                    float g = Mathf.Max(Mathf.Abs(surf.Dist(pl)), Mathf.Abs(surf.Dist(pr)));
                    st.Gap = Mathf.Min(st.Gap, g); st.MaxGap = Mathf.Max(st.MaxGap, g); if (g < 0.04f) st.HeldFrames++;
                }
                yield return null;
            }
            st.Held = st.HeldFrames >= 8; sizeHands = RuneSizes.Measure(rune);
            // it answers her: it draws itself in to the size of the other records, and goes into its place in the case
            bool first = award != null && award(); st.Awarded = true;
            CrystalWatch.Carry(rune, true);                                      // QF69 (6): it rises and goes into the case by itself
            hold.Release("the rune goes into the case");
            AudioKit.Play("energy_point", held, 0.7f);
            // QF50 (9): it keeps its size - the case's place is made for it
            var above = held + Vector3.up * 0.18f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { float u = Mathf.SmoothStep(0f, 1f, t); rune.position = Vector3.Lerp(held, above, u); yield return null; }
            var body = rune.GetComponentInChildren<Renderer>();
            var box = RuneCase.Make(held + Vector3.down * 0.03f, fw, index, body != null ? body.sharedMaterial : null, out var slot, out int others);
            hold.Hold(box.transform, true, true, "her rune case");
            cam.Shot(ClearCam(held, held + fw * 0.4f + Vector3.up * 0.5f + r * 0.08f, held + r * 0.45f + Vector3.up * 0.5f, held - r * 0.45f + Vector3.up * 0.5f), held, 0.01f, true, 38f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { rune.position = Vector3.Lerp(above, slot.position, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            rune.position = slot.position; st.InCase = true;
            RuneSizes.Report(chapter, sizeHolder, sizeHands, RuneSizes.Measure(rune));
            AudioKit.Play("release_click", held, 0.5f);
            ImageGate.Expect(rune, $"the {rec.Name} in her rune case beside the {others} other(s)", 0f, prefix + "_c_insert");
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
            yield return Shot(prefix + "_c_insert_in_the_case_beside_the_others");
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) yield return null;
            rune.gameObject.SetActive(false); rune.localScale = scale0; CrystalWatch.Carry(rune, false);
            hold.Release("the case is put away");
            foreach (var rr in box.GetComponentsInChildren<Renderer>()) rr.enabled = false;
            UnityEngine.Object.Destroy(box, 1.0f);
            Log($"RUNE TAKEN (QF45 9/15) {chapter}: the {rec.Name} - both palms on it in {st.HeldFrames} measured frames (gap {st.Gap * 100f:0.0}..{st.MaxGap * 100f:0.0} cm), lifted out of its holder, into the case beside {others} other(s); awarded {(first ? "now (first time)" : "ALREADY - no second award")}");
        }

        /// <summary>A chapter with its own lift (Venus's cube, QF43 20; Cattalus's sphere) reports here: one check covers them all.</summary>
        public static void Note(string chapter, bool held, bool awarded, bool empty) { var s = Of(chapter); s.Takes++; s.Held = held; s.InCase = true; s.Awarded = awarded; s.Empty = empty; }

        /// <summary>Called as the chapter's way home begins. saved = the award in the save; sceneHere = the rune's scene was played in
        /// this session (a start after it can only check the save); runeLeft = the rune object that must be gone from its holder.</summary>
        public static void Exit(string chapter, bool saved, bool sceneHere, Transform runeLeft)
        {
            bool left = runeLeft != null && runeLeft.gameObject.activeInHierarchy;
            var s = Of(chapter); bool ok = saved && !left && (!sceneHere || (s.Held && s.InCase && s.Awarded && s.Empty && s.Takes == 1));
            Log($"RUNE TAKES (QF48 17) {chapter}: {s.Takes}{(sceneHere ? " (must be 1)" : " (taken before this start)")} - {(!sceneHere || s.Takes == 1 ? "PASS" : "FAIL")}");
            // QF69 (6): what was SEEN - the crystal coming into her hands (rising edges of the hold) and never left loose / falling.
            // (QF48's count above counts calls: Venus's double take and drop passed it with 1.)
            bool watched = CrystalWatch.Tracked(chapter);
            if (watched)
            {
                CrystalWatch.Report(chapter, out int seen, out int drops, out string why);
                bool tOk = !sceneHere || seen == 1, dOk = drops == 0;
                Log($"RUNE TAKES (QF69 6) {chapter}: into her hands {seen} time(s) on screen{(sceneHere ? " (must be 1)" : " (taken before this start)")} - {(tOk ? "PASS" : "FAIL")}");
                Log($"CRYSTAL DROP (QF69 6) {chapter}: {drops} (must be 0){(drops > 0 ? " - " + why : "")} - {(dOk ? "PASS" : "FAIL")}");
                if (!tOk || !dOk) { ok = false; _qf69Failed++; }
            }
            else Log($"RUNE TAKES (QF69 6) {chapter}: its crystal was not watched in this session{(sceneHere ? " - FAIL (every take must be watched)" : " (taken before this start)")}; CRYSTAL DROP (QF69 6) {chapter}: -");
            if (sceneHere && !watched) { ok = false; _qf69Failed++; }
            if (sceneHere && !s.HandsClear) { ok = false; Log($"HAND CLEAR (QF69 14) {chapter}: a hand went into the holder during the take - FAIL"); }
            string l = $"{chapter}: {(sceneHere ? $"lifted in her hands {(s.Held ? "yes" : "NO")}, put away {(s.InCase ? "yes" : "NO")}" : "its scene was played before this start")}, in the save {(saved ? "yes" : "NO")}, its holder {(left ? "STILL HAS IT" : "as it must be")} - {(ok ? "PASS" : "FAIL")}";
            if (!ok) _failed++;
            _exits.Add(l); Log("RUNE COLLECTED (QF45 9/15) " + l);
            _got.Remove(chapter);
        }
        public static bool Any => _exits.Count > 0;
        static int _qf69Failed;
        public static string Summary() => $"RUNE COLLECTED (QF45 9/15) SUMMARY: {_exits.Count} chapter exit(s) checked, failed {_failed} (must be 0){(_failed > 0 ? ": " + string.Join(" | ", _exits.FindAll(x => x.EndsWith("FAIL"))) : "")}"
            + $" | RUNE TAKES / CRYSTAL DROP (QF69 6) SUMMARY: chapters failing {_qf69Failed} (must be 0) | " + HandClearCheck.Summary();

        // ---- QF69 (14): the holder's real shape -----------------------------------------------------------------------------
        /// <summary>Room under a cupped crystal for her hands (the palm under its side, the fingers round it).</summary>
        public const float HandsUnder = 0.10f;   // QF69: 0.13 tried - the wrist dipped lower (Mars 2.2 cm)
        static IEnumerable<Vector3> HolderPoints(Transform rune, Transform holder)
        {
            foreach (var mf in HandClearCheck.HolderMeshes(rune, holder))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) yield return m.MultiplyPoint3x4(v);
            }
        }
        /// <summary>The crystal's lowest drawn point.</summary>
        public static float RuneBottom(Transform rune)
        {
            float y = float.MaxValue; foreach (var rr in rune.GetComponentsInChildren<Renderer>()) if (rr.enabled) y = Mathf.Min(y, rr.bounds.min.y);
            return y == float.MaxValue ? rune.position.y - RuneSizes.R : y;
        }
        /// <summary>The highest point of the holder within <paramref name="radius"/> of the crystal's axis and not above its middle
        /// (-1e9 = nothing under it).</summary>
        public static float HolderTop(Transform rune, Transform holder, float radius)
        {
            float top = -1e9f; var a = rune.position;
            foreach (var w in HolderPoints(rune, holder)) { if (w.y > a.y) continue; if (Flat(w - a).magnitude <= radius) top = Mathf.Max(top, w.y); }
            return top;
        }
        /// <summary>Where she stands to take the crystal, facing <paramref name="fw"/>: from every holder vertex on her side below the
        /// crystal, its distance toward her plus her body's clearance at that height (the toes 17 cm, thighs / belly 16, chest 14);
        /// never under 0.42 m.</summary>
        public static Vector3 StandSpot(Transform rune, Transform holder, Vector3 fw, float floorY, out float need, out string why)
        {
            var a = rune.position; need = 0.42f; why = "her reach";
            float bottom = RuneBottom(rune);
            foreach (var w in HolderPoints(rune, holder))
            {
                float h = w.y - floorY; if (h < -0.05f || w.y > bottom) continue;
                var d = Flat(w - a); if (d.magnitude > 1.2f) continue;
                float toward = Vector3.Dot(d, -fw), lateral = (d + fw * toward).magnitude;
                if (lateral > 0.3f || toward < -0.05f) continue;
                float clr = h < 0.3f ? 0.17f : h < 1.05f ? 0.16f : 0.14f;
                if (toward + clr > need) { need = toward + clr; why = $"its edge {toward:0.00} m out at {h:0.00} m height + {clr:0.00}"; }
            }
            if (need > 0.75f) why += " - BEYOND HER COMFORTABLE REACH";
            return new Vector3(a.x, floorY, a.z) - fw * need;
        }
    }

    /// <summary>QF45 (9): her rune case, open - a shallow round box with a lit rim and a place for each record in
    /// <see cref="RecordSet.All"/>'s order (the records she already has are in theirs).</summary>
    public static class RuneCase
    {
        // QF50 (9): the places are made for the full-size runes (RuneSizes.R, 15 cm across) - the case is a 60 cm tray held in both hands
        public const float RecR = RuneSizes.R, R = 0.30f, Ring = 0.205f, H = 0.06f;
        static Material _shell, _well;
        public static readonly List<Transform> Live = new List<Transform>();
        static Material Mat(ref Material m, string n, float g, float metal, float smooth)
        {
            if (m != null) return m;
            m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }
        static GameObject Part(Transform parent, string n, Mesh mesh, Material mat, Vector3 local)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = local;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        /// <summary>A profile (radius, height) from the outside bottom up and over: faces out / up.</summary>
        static Mesh Lathe(Vector2[] prof, int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i + 1 < prof.Length; i++)
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    Vector3 P(Vector2 p, float a) => new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    var q = new[] { P(prof[i], a0), P(prof[i], a1), P(prof[i + 1], a0), P(prof[i + 1], a1) };
                    void Tri(int x, int y, int z) { if (Vector3.Cross(q[y] - q[x], q[z] - q[x]).sqrMagnitude < 1e-14f) return; int b = v.Count; v.Add(q[x]); v.Add(q[y]); v.Add(q[z]); t.Add(b); t.Add(b + 1); t.Add(b + 2); }
                    Tri(0, 2, 1); Tri(1, 2, 3);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        public static GameObject Make(Vector3 at, Vector3 fwd, int index, Material recordMat, out Transform slot, out int others)
        {
            var shell = Mat(ref _shell, "RuneCase", 0.16f, 0.5f, 0.6f); var well = Mat(ref _well, "RuneCaseWell", 0.05f, 0f, 0.25f);
            var go = new GameObject("RuneCase"); go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(fwd, Vector3.up));
            Live.RemoveAll(x => x == null); Live.Add(go.transform);              // QF69 (6): CrystalWatch - a crystal in / over it is put away
            go.AddComponent<MeshFilter>().sharedMesh = Lathe(new[] { new Vector2(0f, -H), new Vector2(R - 0.02f, -H), new Vector2(R, -H + 0.02f), new Vector2(R, 0.012f), new Vector2(R - 0.012f, 0.016f), new Vector2(R - 0.016f, -0.004f), new Vector2(0f, -0.004f) }, 48);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = shell; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Part(go.transform, "Rim", Markers.RingMesh(R - 0.014f, R - 0.009f, 0f), Markers.Additive(0.9f), Vector3.up * 0.018f);
            slot = go.transform; others = 0;
            for (int i = 0; i < RecordSet.All.Length; i++)
            {
                float a = (90f + i * 360f / RecordSet.All.Length) * Mathf.Deg2Rad; var l = new Vector3(Mathf.Cos(a) * Ring, 0f, Mathf.Sin(a) * Ring);
                Part(go.transform, "Well" + i, Lathe(new[] { new Vector2(RecR * 1.12f, -0.003f), new Vector2(RecR * 0.96f, 0.001f), new Vector2(0f, 0.001f) }, 24), well, l);
                var p = new GameObject("Place" + i).transform; p.SetParent(go.transform, false); p.localPosition = l + Vector3.up * (RecR * 0.8f);
                if (i == index) { slot = p; continue; }
                bool has = false; try { has = RecordSet.All[i].Has(); } catch { }
                if (!has) continue;
                others++;
                var rec = Part(go.transform, "Record_" + RecordSet.All[i].Name, RecordSet.All[i].Name == "cube" ? RecordSet.Cube(RecR) : RecordSet.All[i].Mesh(RecR), recordMat != null ? recordMat : shell, p.localPosition);
                rec.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            }
            return go;
        }
    }
}
