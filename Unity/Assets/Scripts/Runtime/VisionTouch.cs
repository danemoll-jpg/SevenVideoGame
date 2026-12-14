using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF18 (20) - Dan: "it is almost not obvious that she is having a vision". ONE shared touch -> vision -> return sequence
    /// for every vision (the Moon door, Venus, Europa, Mars and later ones):
    ///  - the reach: a close insert of her hand reaching out and touching the shape (hand IK onto its surface, the gap
    ///    measured and logged), a breath;
    ///  - the shape answers: its glow surges, light runs up from her fingers along her hand and arm, her forehead energy point
    ///    lights bright, a rising tone / shimmer;
    ///  - into the vision: a quick push-in to her eyes (a steady gaze), the light blooms to white - then the caller plays the
    ///    vision video (from white);
    ///  - back (<see cref="Back"/>): the white fades back to her standing with her hand still on the shape, the glow settling,
    ///    then the insert of her hand leaving it.
    /// </summary>
    public static partial class VisionTouch
    {
        static ChapterCapture Cap => ChapterCapture.I;
        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) Cap?.Log(s); }
        static IEnumerator Shot(string n) { if (DemoBoot.CaptureDir != null && Cap != null) yield return Cap.Shot(n); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        /// <summary>QF26 (2): the first candidate camera position with a clear line to <paramref name="look"/> and room round it (the
        /// 0.18.0 step-2 shot stood inside a planter - an empty dark frame); the first one if none is clear.</summary>
        static Vector3 ClearCam(Vector3 look, params Vector3[] cands)
        {
            if (!CameraOccluders.Ready) return cands[0];
            var buf = new Collider[4];
            foreach (var c in cands)
            {
                var d = look - c; float len = d.magnitude; if (len < 0.05f) continue;
                if (CameraOccluders.AnyRay(c, d / len, Mathf.Max(0f, len - 0.25f), CameraOccluders.SolidMask, out _)) continue;
                if (CameraOccluders.OverlapSphere(c, 0.18f, buf, CameraOccluders.SolidMask) > 0) continue;
                return c;
            }
            return cands[0];
        }

        /// <summary>Up to the white. reach = her hand goes onto the shape (false while she rides: a reaching gesture).</summary>
        public static IEnumerator Into(string tag, ChapterSeven s, ChapterCamera cam, ChapterUI ui, Vector3 shape, float radius, System.Action<float> glow, bool reach = true, System.Action<Vector3> floatTo = null, bool surprise = false)
        {
            // QF24 (20): the music belongs to this shared sequence - it fades DOWN for the vision (suspended, its place kept)
            // and Back brings it back. Before, BIA_11 / AST_08 stopped it outright before the touch: the suspend then had no
            // track to keep, nothing resumed, and the chapter stayed silent to its end.
            // QF74 (2): surprise = the first vision in the game. She doesn't know one is coming: a slow, curious reach (fingers first, no breath
            // before, no look into her eyes), the music and the world carry on until the touch, then it takes her (a small start, white).
            if (!surprise)
            {
            QuietTime.Vision(true);                                  // QF48 (21): the world goes quiet with the touch
            if (!MusicSystem.IsSuspended) MusicSystem.Suspend(1.2f);
            }
            _musicTag = tag;
            Open = tag; Opened++;                                                       // QF38 (2): closed by Finish (Back calls it)
            var fwd = Flat(shape - s.transform.position).normalized; if (fwd.sqrMagnitude < 0.01f) fwd = s.transform.forward;
            var side = Vector3.Cross(Vector3.up, fwd);
            if (_lift != null && floatTo == null) floatTo = _lift.Move;                  // QF75 (1): risen, it hovers: the last centimetres are its own
            var tik = reach ? (s.GetComponent<SevenTableIK>() ?? s.gameObject.AddComponent<SevenTableIK>()) : null;
            var surf = RuneMesh(shape);                                                 // QF24 (20): the rune's REAL mesh (its surface, not a radius)
            var touch = shape - fwd * (radius + 0.07f) + Vector3.up * 0.01f;            // the wrist placed so the palm / fingers meet the near face
            // the reach - a close insert on her hand and the shape
            // QF23 (22) - the repeat (QF18 20): the sequence was shared, but nothing made sure the hand could ARRIVE: on the
            // mothership she was placed 1.4 m from the octahedron, the target was ~1 m from her shoulder, and the QF13 safety net
            // let the hand go (out of reach) - no contact. Now she steps into reach first, the palm faces the shape (fingers up),
            // and the fingertip gap is measured and corrected onto the surface (logged before / after: must end ~0).
            var tip = s.Bone(HumanBodyBones.RightMiddleDistal) ?? s.Bone(HumanBodyBones.RightMiddleIntermediate) ?? s.Bone(HumanBodyBones.RightHand);
            var hand = s.Bone(HumanBodyBones.RightHand); var shBone = s.Bone(HumanBodyBones.RightUpperArm); var lo = s.Bone(HumanBodyBones.RightLowerArm);
            float handLen = hand != null && tip != null ? Vector3.Distance(hand.position, tip.position) + 0.015f : 0.12f;
            touch = shape - fwd * (radius + handLen * 0.8f) - Vector3.up * handLen * 0.55f;   // QF24 (20): the wrist a little low so the fingers (pointing up) lie on the face at its middle, not above a small rune
            var pick = (fwd * 0.8f + Vector3.up * 0.5f).normalized;                      // QF74 (2): the fingers go out toward it, the palm open and relaxed
            if (surprise) touch = shape - fwd * radius * 0.8f + Vector3.up * radius * 0.35f - pick * handLen * 0.95f;
            if (tik != null && shBone != null && lo != null && hand != null)
            {
                float arm = Vector3.Distance(shBone.position, lo.position) + Vector3.Distance(lo.position, hand.position);
                float d = Flat(touch - shBone.position).magnitude, want = arm * 0.72f;
                if (d > want)
                {
                    var a0 = s.transform.position; float stepLen = d - want;
                    // P3 (3): never into the set - the step stops 0.32 m (her boots + a margin) short of anything solid ahead at foot / shin
                    // height (the asteroid's rune pedestal: she stepped into its wide base, her legs 11-73 cm inside the stone); the lean
                    // below covers what is left
                    foreach (float hy in new[] { 0.08f, 0.35f })
                    {
                        var o = a0 + Vector3.up * hy; float lim = stepLen + 0.32f;
                        if (Physics.Raycast(o, fwd, out var ph, lim, ~0, QueryTriggerInteraction.Ignore) && !ph.transform.IsChildOf(s.transform)) stepLen = Mathf.Min(stepLen, ph.distance - 0.32f);
                        if (CameraOccluders.Ready && CameraOccluders.Raycast(o, fwd, lim, out var oh, CameraOccluders.SolidMask)) stepLen = Mathf.Min(stepLen, oh.distance - 0.32f);
                    }
                    if (stepLen < d - want - 0.01f) Log($"vision touch (P3 3) {tag}: the step stops short of the set ({stepLen:0.00} of {d - want:0.00} m)");
                    stepLen = Mathf.Max(0f, stepLen);
                    var a1 = a0 + fwd * stepLen;
                    Log($"vision touch (QF23 22) {tag}: she steps {stepLen:0.00} m closer - the shape was {d:0.00} m from her shoulder (reach {arm:0.00} m)");
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { s.Place(Vector3.Lerp(a0, a1, Mathf.SmoothStep(0f, 1f, t)), fwd); s.Lock(true); yield return null; }
                    s.Place(a1, fwd); s.Lock(true);
                    for (float t = 0f; t < 0.1f; t += Time.deltaTime) yield return null;
                    Log($"vision touch (QF23 22) {tag}: after the step the shape is {Flat(touch - shBone.position).magnitude:0.00} m from her shoulder");
                }
                // still out of reach (the set keeps her back - a plinth, an altar): she leans in from the waist
                float short2 = Flat(touch - shBone.position).magnitude - arm * 0.8f;
                if (short2 > 0.01f)
                {
                    tik.Lean = Mathf.Clamp(Mathf.Asin(Mathf.Clamp01(short2 / 0.5f)) * Mathf.Rad2Deg * 1.15f, 0f, 38f); tik.LeanDir = fwd;
                    Log($"vision touch (QF23 22) {tag}: she leans in {tik.Lean:0} deg to reach it ({short2:0.00} m short at her shoulder)");
                }
            }
            // QF45 (9): the set keeps her further back than her arm and the shape floats (Venus, outside the cage): she holds her hand
            // OUT, within her reach, and the shape comes to it. (Her arm used to hang - the target was out of reach, the net let go -
            // and the cube flew 2 m into her back; the gap was measured to the hanging hand, so it read ~0.)
            if (tik != null && floatTo != null && shBone != null && lo != null && hand != null)
            {
                float armR = (Vector3.Distance(shBone.position, lo.position) + Vector3.Distance(lo.position, hand.position)) * 0.9f;
                var rel = touch - shBone.position; float along = Vector3.Dot(rel, fwd); float off = (rel - fwd * along).magnitude;
                if (rel.magnitude > armR * 1.35f && off < armR * 0.95f)
                {
                    float can = Mathf.Sqrt(armR * armR - off * off); touch -= fwd * (along - can); tik.Lean = 0f;
                    Log($"vision touch (QF45 9) {tag}: the shape is {along - can:0.00} m beyond her reach - she holds her hand out and it comes to her");
                }
            }
            cam.Shot(touch + side * 0.75f - fwd * 0.25f + Vector3.up * 0.18f, Vector3.Lerp(touch, shape, Mathf.Min(0.5f, 0.35f / Mathf.Max(0.35f, (shape - touch).magnitude))), 0.01f, true, 32f);
            bool comes = tik != null && floatTo != null && Vector3.Dot(shape - touch, fwd) > radius + handLen + 0.25f;
            if (tik != null)
            {
                tik.enabled = true; tik.Ease = 2.4f; tik.RightPos = touch; tik.RightW = 1f; tik.LookPos = shape; tik.LookW = 0.85f;
                tik.RightPalmN = -fwd; tik.RightFingerDir = (Vector3.up * 0.85f + fwd * 0.5f).normalized; tik.RightPalmW = 1f;
                tik.RightHint = s.transform.position + Vector3.up * 1.0f + side * 0.35f - fwd * 0.1f; tik.RightHintW = 0.8f;
                if (surprise) { tik.Ease = 0.75f; tik.RightPalmN = (Vector3.up * 0.8f - fwd * 0.5f).normalized; tik.Lean = Mathf.Min(tik.Lean, 10f); tik.RightFingerDir = pick; tik.RightPalmW = 0.85f; tik.LookW = 0.95f; }
            }
            else s.Gesture(shape);
            if (surprise)
            {
                // the reach, seen whole: her, her hand going out, the crystal
                var lookR = Vector3.Lerp(shape, s.transform.position + Vector3.up * 1.45f, 0.5f);
                cam.Shot(SideView(tag + " the reach", cam, s, shape, lookR, fwd, side, 42f), lookR, 0.01f, true, 42f);
                ImageGate.Expect(s.transform, "7 reaching for the crystal", 4f);
                for (float t = 0f; t < 1.0f; t += Time.deltaTime) yield return null;
                yield return Shot($"vision_{tag}_0_her_hand_goes_out");
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) yield return null;
                cam.Shot(touch + side * 0.75f - fwd * 0.25f + Vector3.up * 0.18f, Vector3.Lerp(touch, shape, 0.5f), 0.01f, true, 32f);
            }
            else
            for (float t = 0f; t < 1.0f; t += Time.deltaTime) yield return null;
            // QF24 (20) - the repeat (QF18 20 / QF23 22): the gap was measured to a SPHERE of the given radius (the vertex
            // radius for most runes), so "0 cm" still had her fingertips inside the faces (the octahedron's faces sit at r/sqrt 3).
            // Now it is measured along her reach to the rune's real mesh surface; + = short of the face, - = inside it.
            var surfs = RuneMeshes(shape);                                              // every mesh of the rune (its body, not only its edge lines)
            // the contact is the CLOSEST point of her hand to the surface: the middle fingertip, the index tip and the palm centre
            var idx = s.Bone(HumanBodyBones.RightIndexDistal); var palmB = s.Bone(HumanBodyBones.RightMiddleProximal);
            float Gap() { if (tip == null) return -1f; float g = 1f; foreach (var pt in new[] { tip, idx, palmB }) { if (pt == null) continue; foreach (var sm in surfs) g = Mathf.Min(g, SurfaceGap(sm, pt.position, fwd)); } return g < 0.99f ? g : Vector3.Dot(shape - tip.position, fwd) - radius; }
            float gap0 = Gap(), gap = gap0;
            // her shoulder stays well short of the hand's place (a lean past it would put her arm behind her)
            bool Room() => shBone != null && tik != null && Vector3.Dot(tik.RightPos - shBone.position, fwd) > 0.2f;
            if (tik != null && tip != null && !comes)
                for (int k = 0; k < 9 && Mathf.Abs(gap) > 0.006f; k++)
                {
                    // QF45 (9): never push the target past her arm (the hand IK's safety net then lets go of it altogether: Europa's
                    // hand ended 69 cm off) - the rest of the way is a lean
                    float armL = shBone != null && lo != null && hand != null ? Vector3.Distance(shBone.position, lo.position) + Vector3.Distance(lo.position, hand.position) : 0.5f;
                    if (shBone == null || Vector3.Distance(tik.RightPos + fwd * Mathf.Clamp(gap, -0.1f, 0.1f), shBone.position) < armL * 1.02f) tik.RightPos += fwd * Mathf.Clamp(gap, -0.1f, 0.1f);
                    else if (surprise) break;                                        // QF74 (2): she doesn't strain for it - the crystal drifts the last of the way to her fingers
                    else if (Room()) { tik.Lean = Mathf.Min(46f, tik.Lean + 9f); tik.LeanDir = fwd; }
                    // R18: the arm at full stretch and still short - she leans in from the waist a little more
                    if (!surprise && k >= 2 && gap > 0.01f && Room()) { tik.Lean = Mathf.Min(46f, tik.Lean + Mathf.Asin(Mathf.Clamp01(gap / 0.5f)) * Mathf.Rad2Deg * 1.3f); tik.LeanDir = fwd; }
                    for (float t = 0f; t < 0.3f; t += Time.deltaTime) yield return null;
                    gap = Gap();
                }
            // a FLOATING shape the set keeps beyond her full reach (the Moon's over its altar) drifts the last centimetres to
            // meet her fingertips - it answers her
            for (int it = 0; it < 4 && floatTo != null && (gap > 0.01f || gap < -0.004f) && tip != null; it++)      // (and back out again: never with her fingers inside it)
                  // QF24 (20): twice if needed (measured on the mesh)
            {
                var from = shape; var to = from - fwd * gap;
                float ds = Mathf.Max(0.6f, gap / 0.8f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / ds) { shape = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); floatTo(shape); yield return null; }
                shape = to; floatTo(shape); float g2 = Gap();
                // the insert again, on the hand and the shape where they meet now
                var meet = tip.position;
                cam.Shot(meet + side * 0.75f - fwd * 0.25f + Vector3.up * 0.18f, Vector3.Lerp(meet, shape, 0.3f), 0.01f, true, 34f);
                Log($"vision touch (QF23 22) {tag}: the floating shape drifts {gap * 100f:0.0} cm to meet her fingers (it answers her reach) - fingertips now {g2 * 100f:+0.0;-0.0} cm from its face");
                gap = g2;
            }
            Log($"vision touch (QF18 20 / QF23 22) {tag}: her fingertips {gap * 100f:+0.0;-0.0} cm from the shape's face (before the correction {gap0 * 100f:+0.0;-0.0} cm; must end within 1 cm){(reach ? "" : " - a reach from the bike")}; hand IK weight held (the net did not let go: {(SevenTableIK.LastNet ?? "none")}){(tik != null ? $"; lean {tik.LeanNow:0} deg, hand {Vector3.Distance(hand.position, tik.RightNowPos) * 100f:0.0} cm from its target" : "")}");
            yield return Shot($"vision_{tag}_1_the_reach");
            yield return SideFrame(tag, s, fwd, side);                                  // QF75 (1)
            if (surprise) { yield return TakenBySurprise(tag, s, cam, ui, shape, radius, fwd, side, tik, glow); yield break; }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;     // a breath
            // the shape answers: glow surges, light runs up her arm, her forehead point lights, a rising tone
            AudioKit.Play("energy_point", shape, 0.8f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (shimmer != null) s.StartCoroutine(AudioKit.Fade(shimmer, 0.7f, 1.6f));
            var runner = new GameObject("VisionArmLight"); var l = runner.AddComponent<Light>(); l.type = LightType.Point; l.color = Color.white; l.range = 0.9f; l.intensity = 0f; l.shadows = LightShadows.None;
            var dot = new GameObject("VisionArmGlow"); dot.AddComponent<MeshFilter>().sharedMesh = Markers.Dot(0.035f); var dr = dot.AddComponent<MeshRenderer>(); dr.sharedMaterial = Markers.Additive(2.2f); dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var path = new[] { HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightShoulder, HumanBodyBones.Neck, HumanBodyBones.Head };
            { var look2 = (touch + s.transform.position + Vector3.up * 1.4f) * 0.5f;
              cam.Shot(ClearCam(look2, touch + side * 1.5f - fwd * 0.9f + Vector3.up * 0.35f, touch - side * 1.5f - fwd * 0.9f + Vector3.up * 0.35f, touch + side * 1.1f - fwd * 1.6f + Vector3.up * 0.6f, touch - side * 1.1f - fwd * 1.6f + Vector3.up * 0.6f, touch - fwd * 2.2f + Vector3.up * 0.9f), look2, 0.01f, true, 40f);
              ImageGate.Expect(s.transform, "7 - the light running up her arm"); }
            bool shotMid = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
            {
                glow?.Invoke(Mathf.Lerp(1f, 4.5f, Mathf.Clamp01(t * 1.6f)));
                float f = t * (path.Length - 1); int i = Mathf.Min(path.Length - 2, Mathf.FloorToInt(f));
                var a = s.Bone(path[i]); var b = s.Bone(path[i + 1]);
                if (a != null && b != null) { var p = Vector3.Lerp(a.position, b.position, f - i); l.transform.position = p; dot.transform.position = p; }
                l.intensity = 3.5f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) + 1f;
                if (t > 0.6f) s.SetEnergyPoint(2.8f, 0.3f);
                if (!shotMid && t > 0.5f) { shotMid = true; s.StartCoroutine(Shot($"vision_{tag}_2_light_runs_up_her_arm")); }
                yield return null;
            }
            Object.Destroy(runner); Object.Destroy(dot);
            // into the vision: a quick push-in to her eyes (a steady gaze), the light blooms to white
            var head = s.Bone(HumanBodyBones.Head); var eyes = head != null ? head.position + Vector3.up * 0.06f + Flat(s.transform.forward).normalized * 0.08f : s.transform.position + Vector3.up * 1.62f;
            var face = Flat(s.transform.forward).normalized; var camFrom = eyes + face * 0.95f + side * 0.25f; var camTo = eyes + face * 0.34f + side * 0.06f;
            // QF24 (20): the push-in came straight in front of her face - exactly where the rune is - so the rune filled a third
            // of the frame. Swing the approach round her until the line to her eyes passes clear of the rune (its real bounds).
            {
                var rm = surf != null ? surf.GetComponent<Renderer>() : null; float rr = rm != null ? rm.bounds.extents.magnitude : radius;
                float Clear(Vector3 a2) { var seg = eyes - a2; float u = Mathf.Clamp01(Vector3.Dot(shape - a2, seg) / seg.sqrMagnitude); return (a2 + seg * u - shape).magnitude - rr; }
                float best = Mathf.Min(Clear(camFrom), Clear(camTo)); float bestA = 0f;
                if (best < 0.08f)
                    foreach (var ang in new[] { 35f, -35f, 55f, -55f, 75f, -75f, 95f, -95f })
                    {
                        var d2 = Quaternion.Euler(0f, ang, 0f) * face; var f2 = eyes + d2 * 0.95f + Vector3.up * 0.04f; var t2 = eyes + d2 * 0.34f;
                        float c = Mathf.Min(Clear(f2), Clear(t2)); if (c > best) { best = c; bestA = ang; camFrom = f2; camTo = t2; }
                        if (c >= 0.08f) break;
                    }
                Log($"vision push-in (QF24 20) {tag}: the line to her eyes passes {best * 100f:0} cm clear of the rune (approach swung {bestA:0} deg)");
            }
            AudioKit.Play("vision_whoosh", null, 0.9f);
            ui.SetFade(0f, 1f);
            bool shotEyes = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                cam.Shot(Vector3.Lerp(camFrom, camTo, Mathf.SmoothStep(0f, 1f, t)), eyes, 0.01f, true, 30f);
                if (!shotEyes && t > 0.45f) { shotEyes = true; s.StartCoroutine(Shot($"vision_{tag}_3_push_in_to_her_eyes")); }
                if (t > 0.55f) ui.SetFade(Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.45f), 1f);
                yield return null;
            }
            ui.SetFade(1f, 1f);
            if (shimmer != null) s.StartCoroutine(AudioKit.Fade(shimmer, 0f, 2.5f, true));
            Log($"vision touch (QF18 20) {tag}: the reach, the shape answering (glow x4.5, light up her arm, the forehead point bright), the push-in to her eyes, the bloom to white");
        }

        /// <summary>QF74 (2): a side view holding her head and the shape, both in clear view: the sides first, then a little behind her
        /// (the shape may stand in an alcove); picked by looking at it (ViewPick).</summary>
        static Vector3 SideView(string what, ChapterCamera cam, ChapterSeven s, Vector3 shape, Vector3 look, Vector3 fwd, Vector3 side, float fov)
        {
            var head = s.Bone(HumanBodyBones.Head); var hp = head != null ? head.position + Vector3.up * 0.05f : s.transform.position + Vector3.up * 1.6f;
            var l = new System.Collections.Generic.List<Vector3>();
            foreach (var r in new[] { 1.45f, 1.75f, 1.2f }) foreach (var a in new[] { 0f, 15f, -12f, 30f, 45f, 60f }) foreach (var sg in new[] { 1f, -1f }) foreach (var h in new[] { 0.08f, 0.3f })
            {
                var c = look + Quaternion.AngleAxis(a * sg, Vector3.up) * side * sg * r + Vector3.up * h;       // + a = toward her back
                if (Vector3.Dot(c - hp, fwd) > 0.75f) continue;
                if (ChapterCamera.ClearLine(c, hp) && ChapterCamera.ClearLine(c, shape) && !HolderBetween(c, hp) && !HolderBetween(c, shape)) l.Add(c);
            }
            if (l.Count == 0) { Log($"vision touch (QF74 2): no clear side view for {what}"); return ClearCam(look, look + side * 1.45f - fwd * 0.5f, look - side * 1.45f - fwd * 0.5f, look - fwd * 1.8f + Vector3.up * 0.4f); }
            if (l.Count > 16) l.RemoveRange(16, l.Count - 16);
            ViewPick.Pick(cam.GetComponent<Camera>(), l, look, fov, out var pos, out var how); Log($"vision touch (QF74 2): {what} - {l.Count} clear side views, {how}");
            return pos;
        }

        /// <summary>QF74 (2): the touch - and it takes her. The crystal flares at once, she starts (her head up, her shoulders back, her left hand
        /// up), light jumps up her arm, and the white has her within a second. Her hand stays on it: she can't let go.</summary>
        static IEnumerator TakenBySurprise(string tag, ChapterSeven s, ChapterCamera cam, ChapterUI ui, Vector3 shape, float radius, Vector3 fwd, Vector3 side, SevenTableIK tik, System.Action<float> glow)
        {
            var body = s.transform.position + Vector3.up * 1.42f; var look = Vector3.Lerp(body, shape, 0.35f);
            cam.Shot(SideView(tag + " the start", cam, s, shape, look, fwd, side, 40f), look, 0.01f, true, 40f);
            ImageGate.Expect(s.transform, "7 - the start as it takes her", 3f);
            QuietTime.Vision(true); if (!MusicSystem.IsSuspended) MusicSystem.Suspend(0.35f);
            AudioKit.Play("energy_point", shape, 1f); AudioKit.Play("vision_whoosh", null, 0.9f);
            var runner = new GameObject("VisionArmLight"); var l = runner.AddComponent<Light>(); l.type = LightType.Point; l.color = Color.white; l.range = 0.9f; l.intensity = 0f; l.shadows = LightShadows.None;
            var path = new[] { HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightShoulder, HumanBodyBones.Neck, HumanBodyBones.Head };
            var lh = s.Bone(HumanBodyBones.LeftHand); var lh0 = lh != null ? lh.position : body - side * 0.25f;
            if (tik != null)
            {
                tik.Ease = 5f; tik.Lean = 13f; tik.LeanDir = -fwd;                                        // back from it
                tik.LeftPos = lh0; tik.LeftW = 1f; tik.LookPos = shape + Vector3.up * 0.5f + fwd * 0.6f; tik.LookW = 1f;      // her head comes up
            }
            s.SetEnergyPoint(2.8f, 0.25f); bool shot = false;
            for (float t = 0f; t < 0.95f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.22f)), f = Mathf.Clamp01(t / 0.5f) * (path.Length - 1); int i = Mathf.Min(path.Length - 2, Mathf.FloorToInt(f));
                glow?.Invoke(Mathf.Lerp(2.3f, 5f, Mathf.Clamp01(t / 0.12f)));
                if (tik != null) tik.LeftPos = Vector3.Lerp(lh0, body - side * 0.3f + fwd * 0.2f - Vector3.up * 0.18f, k);
                var a = s.Bone(path[i]); var b = s.Bone(path[i + 1]); if (a != null && b != null) l.transform.position = Vector3.Lerp(a.position, b.position, f - i);
                l.intensity = 1f + 2.5f * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI);
                if (!shot && t > 0.45f) { shot = true; s.StartCoroutine(Shot($"vision_{tag}_2_it_takes_her_by_surprise")); }
                if (t > 0.6f) ui.SetFade(Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.33f), 1f);
                yield return null;
            }
            ui.SetFade(1f, 1f); Object.Destroy(runner);
            if (tik != null) { tik.Lean = 0f; tik.LeftW = 0f; }
            Log($"vision touch (QF74 2) {tag}: a slow reach, then the touch takes her by surprise - the flare, a start (lean {(tik != null ? tik.LeanNow : 0f):0} deg back, head up, left hand up), white after 0.95 s");
        }

        /// <summary>After the vision (the screen fading back from white): her hand still on the shape, the glow settling, then
        /// the insert of her hand leaving it.</summary>
        static string _musicTag;
        /// <summary>QF24 (20): the music comes back after every vision (the suspended track from where it left off; if none was
        /// playing, the area's theme) - never silent for the rest of the chapter.</summary>
        public static void MusicBack(string tag)
        {
            QuietTime.Vision(false);
            if (MusicSystem.IsSuspended) MusicSystem.Resume(3.5f);
            else if (MusicSystem.Current == null) { var th = MusicSystem.Theme(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); if (th != null) MusicSystem.Play(th, 3.5f); }
            Log($"MUSIC AFTER VISION (QF24 20) {tag}: '{MusicSystem.Current ?? "(none)"}' playing again");
        }
        public static IEnumerator Back(string tag, ChapterSeven s, ChapterCamera cam, Vector3 shape, float radius, System.Action<float> glow, bool reach = true)
        {
            MusicBack(tag);
            if (_lift != null && _lift.Rune != null) shape = _lift.Rune.position;        // QF75 (1): where it met her hand
            var fwd = Flat(shape - s.transform.position).normalized; if (fwd.sqrMagnitude < 0.01f) fwd = s.transform.forward;
            var side = Vector3.Cross(Vector3.up, fwd);
            // QF26 (2): back from the vision - her hand still on the shape, seen from a clear side (0.18.0 shot this from the push-in's
            // camera 34 cm from her eyes, through the fading white: a flat gray frame)
            { var touch0 = shape - fwd * (radius + 0.07f); var look4 = Vector3.Lerp(touch0, s.transform.position + Vector3.up * 1.3f, 0.45f);
              cam.Shot(ClearCam(look4, touch0 + side * 1.4f - fwd * 0.7f + Vector3.up * 0.3f, touch0 - side * 1.4f - fwd * 0.7f + Vector3.up * 0.3f, touch0 + side * 0.9f - fwd * 1.5f + Vector3.up * 0.5f, touch0 - side * 0.9f - fwd * 1.5f + Vector3.up * 0.5f), look4, 0.01f, true, 40f); }
            // QF46 (15): only now does the white lift - the return shot is placed under it. Before, every vision lifted it itself (1.2 s)
            // and Back came after: the push-in from before the clip (Cattalus: the insert of the box) was what came up out of the white
            { var ui = ChapterUI.Live; if (ui != null && ui.FadeAlpha > 0.5f) s.StartCoroutine(VideoHandoff.Reveal("vision (" + tag + ")", ui, 1.2f, 1f)); }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { glow?.Invoke(Mathf.Lerp(4.5f, 1f, t)); s.SetEnergyPoint(Mathf.Lerp(2.8f, 1f, t), 0.1f); yield return null; }
            for (float t = 0f; t < 3f && ChapterUI.Live != null && ChapterUI.Live.FadeAlpha > 0.08f; t += Time.deltaTime) yield return null;   // the white has cleared
            ImageGate.Expect(s.transform, "7 - her hand still on the shape");
            yield return Shot($"vision_{tag}_4_back_her_hand_still_on_it");
            var touch = shape - fwd * (radius + 0.07f);
            HideRuneFromFace(s, shape);                                                 // QF24 (20): never over her face afterwards
            cam.Shot(touch + side * 0.7f - fwd * 0.3f + Vector3.up * 0.16f, Vector3.Lerp(touch, shape, 0.4f), 0.01f, true, 32f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
            var tik = reach ? s.GetComponent<SevenTableIK>() : null;
            if (tik != null) { tik.RightPos = touch - fwd * 0.25f + Vector3.down * 0.12f; for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null; yield return Shot($"vision_{tag}_5_her_hand_leaves_it"); tik.ReleaseAll("the vision touch ends"); }
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) yield return null;
            yield return SettleBack(fwd, side);                                          // QF75 (1): and it goes back to its holder
            Log($"vision touch (QF18 20) {tag}: back - her hand on the shape as the white clears, the glow settling, the insert of her hand leaving it");
            Finish(tag, s);
        }

        /// <summary>QF38 (2): the touch -> vision -> return sequence is open from Into until this; the tag of the open one.</summary>
        public static string Open; public static int Opened, Finished;
        /// <summary>QF38 (2): the ONE end of every touch -> vision -> return (Back calls it; a chapter with its own return - Venus's
        /// match cut - calls it when its return is over): every hand / gaze / lean the touch set is released (eased), her head life
        /// is back on, the touch's pose state (touch_wall / gesture) goes back to idle. Logs what was still on.</summary>
        public static void Finish(string tag, ChapterSeven s)
        { QuietTime.Vision(false); EndLift(true);
            if (s == null) { Open = null; return; }
            var tik = s.GetComponent<SevenTableIK>();
            string left = tik != null ? $"right {tik.RightW:0.00} / left {tik.LeftW:0.00} / look {tik.LookW:0.00}, lean {Mathf.Max(tik.Lean, tik.LeanNow):0} deg, head life {(tik.Alive ? "on" : "OFF")}" : "no hand IK";
            if (tik != null) tik.ReleaseAll($"the {tag} vision touch ends (QF38 2)");
            var hp = s.GetComponent<HoldPose>(); if (hp != null) hp.Release($"the {tag} vision touch ends (QF38 2)");
            if (s.Current == ChapterSeven.Mode.Touch || s.Current == ChapterSeven.Mode.Gesture) { s.Release(); s.Lock(true); }   // back to idle, still in the scene (its Cutscene(false) frees her)
            Finished++; Open = null;
            Log($"VISION RELEASE (QF38 2) {tag}: the touch's hands released at its end (before: {left}); her mode now {s.Current}, state '{s.State}'");
        }

        // ---- QF24 (20): the rune's real surface ----------------------------------------------------------------------------
        /// <summary>The rune's body mesh at <paramref name="shape"/> (the closest MeshFilter whose bounds hold the point).</summary>
        static MeshFilter RuneMesh(Vector3 shape)
        {
            MeshFilter best = null; float bd = 0.6f;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.name.Contains("Ring") || mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled) continue;
                var b = r.bounds; if (!b.Contains(shape) || b.size.magnitude > 4.5f) continue;
                float d = (b.center - shape).magnitude; if (d < bd && mf.sharedMesh.isReadable) { bd = d; best = mf; }
            }
            return best;
        }
        /// <summary>QF24 (20): every readable mesh whose bounds hold the shape's centre (the body; the edge lines alone missed the ray).</summary>
        /// QF45: a holder's ring round it is NOT the rune (the asteroid's touch measured 0.1 cm with her hand on the turning ring).
        static System.Collections.Generic.List<MeshFilter> RuneMeshes(Vector3 shape)
        {
            var l = new System.Collections.Generic.List<MeshFilter>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.name.Contains("Ring") || mf.sharedMesh == null || !mf.gameObject.activeInHierarchy || !mf.sharedMesh.isReadable) continue;
                var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled) continue;
                var b = r.bounds; if (b.Contains(shape) && b.size.magnitude < 4.5f) l.Add(mf);
            }
            return l;
        }
        /// <summary>Distance from a point along a direction to the mesh surface (ray-triangle, both faces), minus nothing:
        /// + = the surface is ahead of the point (short of it), - = the point is already inside (behind the surface).</summary>
        public static float SurfaceGap(MeshFilter mf, Vector3 p, Vector3 dir)
        {
            var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var tr = mf.transform;
            var o = p - dir * 0.6f; float best = float.MaxValue;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var a = tr.TransformPoint(v[t[i]]); var b = tr.TransformPoint(v[t[i + 1]]); var c = tr.TransformPoint(v[t[i + 2]]);
                if (Ray(o, dir, a, b, c, out float d) && d < best) best = d;
            }
            return best == float.MaxValue ? 1f : best - 0.6f;
        }
        static bool Ray(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float dist)
        {
            dist = 0f; var e1 = b - a; var e2 = c - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float f = 1f / det; var s = o - a; float u = f * Vector3.Dot(s, h); if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, q); if (w < 0f || u + w > 1f) return false;
            dist = f * Vector3.Dot(e2, q); return dist > 0f;
        }
        /// <summary>The rune registered as a prop that must never cover a speaker's face (the post-vision talk's framings).</summary>
        static void HideRuneFromFace(ChapterSeven s, Vector3 shape)
        {
            var mf = RuneMesh(shape); if (mf == null) return;
            var root = mf.transform.parent != null ? mf.transform.parent : mf.transform;
            DialogueFraming.Props.RemoveAll(x => x.t == null || x.t == root);
            DialogueFraming.Props.Add((root, mf.GetComponent<Renderer>().bounds.extents.magnitude * 0.85f));
        }
    }
}
