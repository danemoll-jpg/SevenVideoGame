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
            // QF70 (4): she lifts it with telekinesis - she stands back from the holder's whole visible footprint (every renderer under it,
            // all heights) far enough that her raised hand and the crystal's way to her stay outside it; it floats to her chest in front of
            // the holder and only then do her hands close on it. (QF69 14 stood her just outside the holder's edge below the crystal and
            // lifted it 10 cm before her hands cupped it: the cup still dipped a fingertip ~1 cm into the stone on a few frames.)
            var foot = Footprint.Of(rune, holder, s.transform.position.y);
            float edge = foot.Support(rune.position, -fw), standD = Mathf.Clamp(edge + TkStand, 0.6f, 1.9f);
            {
                float cur = Flat(rune.position - s.transform.position).magnitude;
                bool move = cur < standD - 0.03f;                                    // only ever a step back (never closer)
                if (move) s.Place(new Vector3(rune.position.x, s.transform.position.y, rune.position.z) - fw * standD, fw);
                Log($"TK STAND (QF70 4) {chapter}: the {rec.Name}'s holder footprint ({foot.Count} points) reaches {edge:0.00} m toward her; she stands {standD:0.00} m from its axis (was {cur:0.00} m{(move ? ", stepped back" : ", kept")})");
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
            var chk = holder != null && !grow ? RuneHolderCheck.Watch(rune, holder, $"{chapter}: the {rec.Name} lifted out") : null;
            var hands = HandClearCheck.Watch(chapter, s.GetComponentInChildren<Animator>(), rune, holder, $"her hands during the {rec.Name}'s telekinetic lift", foot);
            // QF70 (4): she raises a hand; the crystal rises off its holder in her glow, drifts to her at chest height in front of the holder
            // (outside its footprint) and only there do her hands close on it
            var held = feet + Vector3.up * 1.16f + fw * 0.30f;
            float heldOut = Flat(held - rune.position).magnitude;
            s.Gesture(p0);
            TkAudit.Watch(s, $"the {rec.Name} lifted off its holder ({chapter})", p0, rune);
            CrystalWatch.Carry(rune, true);                                      // her telekinesis carries it (never a drop)
            var halo = QF45Fx.HaloOn(rune, 0.42f); var glow = new GameObject("QF70_TkGlow").AddComponent<Light>();
            glow.type = LightType.Point; glow.color = Color.white; glow.range = 1.6f; glow.intensity = 0f; glow.shadows = LightShadows.None;
            AudioKit.Play("energy_point", p0, 0.6f);
            float topY = Mathf.Max(foot.Top + RuneSizes.R + 0.08f, p0.y + 0.12f);
            var up = new Vector3(p0.x, Mathf.Max(topY, held.y + 0.12f, p0.y + Mathf.Min(rise, 0.3f)), p0.z);
            var over = new Vector3(held.x, up.y, held.z);
            void Glow(float k) { if (s.Current == ChapterSeven.Mode.Free) s.Lock(true); if (halo != null) halo.Strength = k; if (glow != null) { glow.transform.position = rune.position; glow.intensity = 2.4f * k; } }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { Glow(t); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.0f) { rune.position = Vector3.Lerp(p0, up, Mathf.SmoothStep(0f, 1f, t)); rune.rotation *= Quaternion.Euler(0f, 40f * Time.deltaTime, 0f); Glow(1f); yield return null; }
            ImageGate.Expect(rune, $"the {rec.Name} rising off its holder in her glow", 0f, prefix + "_a");
            yield return Shot(prefix + "_a_the_" + rec.Name + "_rises_in_her_glow");
            // the front view: it drifts toward her over the holder's edge, the holder in view under it
            {
                var lookP = Vector3.Lerp(up, held, 0.5f) + Vector3.down * 0.15f;
                cam.Shot(ClearCam(lookP, lookP + fw * 2.2f + r * 0.5f + Vector3.up * 0.55f, lookP + r * 1.6f + fw * 0.6f + Vector3.up * 0.3f, lookP - r * 1.6f + fw * 0.6f + Vector3.up * 0.3f, lookP + r * 1.2f - fw * 0.6f + Vector3.up * 0.45f), lookP, 0.01f, true, 42f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                rune.position = Vector3.Lerp(up, over, Mathf.SmoothStep(0f, 1f, t)); rune.rotation *= Quaternion.Euler(0f, 40f * Time.deltaTime, 0f); Glow(1f);
                if (t > 0.45f && t - Time.deltaTime / 1.1f <= 0.45f) { ImageGate.Expect(rune, $"the {rec.Name} floating to her in front of its holder", 0f, prefix + "_a2"); yield return Shot(prefix + "_a2_the_" + rec.Name + "_floats_to_her_holder_in_view"); }
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { rune.position = Vector3.Lerp(over, held, Mathf.SmoothStep(0f, 1f, t)); Glow(1f - t * 0.4f); yield return null; }
            rune.position = held;
            // her hands close on it here, in front of the holder
            var hold = HoldPose.On(s.gameObject);
            hold.Hold(rune, true, true, $"the {rec.Name} ({chapter})");
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { rune.position = held; Glow(0.6f * (1f - t / 0.6f)); yield return null; }
            Glow(0f); if (halo != null) UnityEngine.Object.Destroy(halo.gameObject); if (glow != null) UnityEngine.Object.Destroy(glow.gameObject);
            CrystalWatch.Carry(rune, false);
            Log($"TK TAKE (QF70 4) {chapter}: the {rec.Name} rose {(up.y - p0.y) * 100f:0} cm off its holder in her glow and floated to her chest {heldOut:0.00} m out from its axis (footprint edge {edge:0.00} m) before her hands closed on it");
            rune.position = held;
            if (chk != null) chk.Stop();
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
            if (hands != null) st.HandsClear = hands.Stop();                  // QF70 (4): watched from the raised hand to her hands on it
            st.Held = st.HeldFrames >= 8; sizeHands = RuneSizes.Measure(rune);
            // QF71 (3): into her satchel (worn since Chapter 1): her left hand lifts the flap, her right slides it in, the look inside shows
            // it settling into its slot beside the others; nothing spawned in her hands (QF45's RuneCase tray is gone)
            bool first = award != null && award(); st.Awarded = true;
            CrystalWatch.Carry(rune, true);                                      // QF69 (6): it goes into the satchel in her hand
            int others = 0; for (int i = 0; i < RecordSet.All.Length; i++) { if (i == index) continue; bool h = false; try { h = RecordSet.All[i].Has(); } catch { } if (h) others++; }
            var sat = Satchel.Of(s.gameObject);
            yield return sat.Stow(rune, index, cam, prefix);                     // the same hold: its right hand alone carries it in
            hold.Release("the crystal is in her satchel");                     // (Stow lets it go already; never left on)
            st.InCase = true;
            RuneSizes.Report(chapter, sizeHolder, sizeHands, sizeHands);       // QF50 (9) / QF71: the satchel's slot is made for it - it keeps its size
            rune.localScale = scale0; CrystalWatch.Carry(rune, false);
            Log($"RUNE TAKEN (QF45 9/15) {chapter}: the {rec.Name} - both palms on it in {st.HeldFrames} measured frames (gap {st.Gap * 100f:0.0}..{st.MaxGap * 100f:0.0} cm), lifted out of its holder, into her satchel beside {others} other(s); awarded {(first ? "now (first time)" : "ALREADY - no second award")}");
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
            string l = $"{chapter}: {(sceneHere ? $"lifted in her hands {(s.Held ? "yes" : "NO")}, IN SATCHEL {(s.InCase ? "yes" : "NO")}" : "its scene was played before this start")}, in the save {(saved ? "yes" : "NO")}, its holder {(left ? "STILL HAS IT" : "as it must be")} - {(ok ? "PASS" : "FAIL")}";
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
        /// <summary>QF70 (4): how far past the holder's footprint edge she stands for the telekinetic take (her two-handed telekinesis push reaches ~0.95 m (QF70 first check run: 0.85 m left fingertips over the pedestal)).</summary>
        public const float TkStand = 1.2f;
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
}
