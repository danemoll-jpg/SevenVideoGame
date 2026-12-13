using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF74 (Dan), Chapter 1:
    ///  1 - the fallen grate between the cell and the bulkhead: 7's FIRST telekinesis, done by the player, with the cat watching (ears up,
    ///      then a slow look from the grate to her). So "Couldn't you just float up there?" at the bulkhead comes after he has seen it.
    ///  2 - the Moon crystal calls attention to itself: it brightens and hums as she nears it and dims when she steps back; three lines on
    ///      the approach; she reaches for it slowly and the vision takes her by surprise (VisionTouch.Into, surprise).
    /// </summary>
    public partial class Chapter1Director
    {
        // ------------------------------------------------------------------------------------------ 1: the fallen grate
        [Tooltip("QF74 (1): the fallen overhead grate wedged across the cell corridor (FightDemoBuilderTraversal.FallenGrate).")]
        public Transform Grate;
        /// <summary>QF74: where she holds the Moon's crystal after the vision (to her right, ahead; metres from under her chin). QF73's 0.16 / 0.30 was only clear
        /// of her ribs because a wall happened to push her 12 cm aside there: standing free, her upper arm went 1-2 cm into her torso as the pocket took it
        /// (SELF CLIP). -moonhold right,ahead tries another place (check runs).</summary>
        static readonly Vector2 MoonHold = MoonHoldArg();
        static Vector2 MoonHoldArg()
        {
            var v = new Vector2(0.26f, 0.34f); var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-moonhold");
            if (i < 0 || i + 1 >= a.Length) return v;
            var b = a[i + 1].Split(','); var c = System.Globalization.CultureInfo.InvariantCulture;
            return b.Length == 2 && float.TryParse(b[0], System.Globalization.NumberStyles.Float, c, out float x) && float.TryParse(b[1], System.Globalization.NumberStyles.Float, c, out float y) ? new Vector2(x, y) : v;
        }
        bool _moveLessonOver;
        bool _grateMoved, _grateLifting; float _grateTkAt = -1f, _catSawDeg = -1f; bool _catLookedAtHer;
        public bool GrateMoved => _grateMoved;
        Vector3 CatWatchSpot => Flat(Seven.transform.position - new Vector3(2.05f, 0f, 3.7f)).magnitude > 0.8f ? new Vector3(2.05f, 0f, 3.7f) : new Vector3(1.75f, 0f, 2.4f);

        void SetGrate(bool moved)
        {
            _grateMoved = moved; _grateLifting = false;
            var z = Ground.FindZone("Corridor"); if (z != null) z.Max = new Vector2(moved ? MoonTraversal.GapX.x : MoonTraversal.GrateStopX, z.Max.y);
            if (Grate == null) return;
            Grate.SetPositionAndRotation(moved ? MoonTraversal.GrateAway : MoonTraversal.GrateRest, moved ? MoonTraversal.GrateAwayRot : MoonTraversal.GrateRestRot);
            foreach (var r in Grate.GetComponentsInChildren<Renderer>()) Glow(r, 0f);
        }

        Transform BoneOfCat(string n) { foreach (var t in Cat.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return Cat.transform; }
        CatPoseOverlay CatPose() => Cat.GetComponentInChildren<CatPoseOverlay>() ?? Cat.gameObject.AddComponent<CatPoseOverlay>();

        IEnumerator GrateInTheWay()
        {
            if (Grate == null || _grateMoved) yield break;
            Step("move the fallen grate (her first telekinesis)", 1, new Vector3(1.6f, 0f, 3.3f), false);   // the grate itself is the way on
            // what is wrong, seen: the cat trots off along the corridor and stops at it
            yield return Cutscene(true); _moveLessonOver = true;
            Objective(null);
            Cat.GoTo(CatWatchSpot, Cat.TrotSpeed, MoonTraversal.GrateRest);
            var to = Flat(MoonTraversal.GrateRest - Seven.transform.position);
            FrameGroup("the grate across the corridor", new[] { (MoonTraversal.GrateRest, false), (CatWatchSpot + Vector3.up * 0.3f, true) }, -to, new[] { 2.5f, 2.9f, 3.4f, 4.2f }, new[] { 0.2f, 0.5f }, 54f, 0.9f, 60f);
            for (float t = 0f; t < 1.9f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(to), 240f * Time.deltaTime); yield return null; }
            ImageGate.Expect(Grate, "the fallen grate across the corridor", 0f, "qf74_01");
            yield return Shot("qf74_01_grate_blocks_the_corridor");
            yield return Cutscene(false);
            Cam.SnapBehind();

            Objective("Clear the fallen grate");
            Prompt("Telekinesis", MoonTraversal.GrateRest, 5f, true);
            var rends = Grate.GetComponentsInChildren<Renderer>(); bool pulsing = true;
            IEnumerator Pulse() { for (float t = 0f; pulsing; t += Time.deltaTime) { foreach (var r in rends) Glow(r, 0.14f + 0.12f * Mathf.Sin(t * 3f)); yield return null; } foreach (var r in rends) Glow(r, 0f); }
            StartCoroutine(Pulse());
            if (Auto) { yield return Until(() => PromptNear, "grate in telekinesis range", 20f); yield return AwaitTeach("tk"); yield return Shot("qf74_02_grate_prompt"); }
            yield return WaitPrompt("lift the fallen grate");
            _grateLifting = true; pulsing = false;

            // ---- the lift, the cat watching
            yield return Cutscene(true);
            Objective(null);
            var catSpot = CatWatchSpot;
            if (Flat(Cat.transform.position - catSpot).magnitude > 0.4f && Cat.Current != ChapterCat.Mode.GoTo) Cat.GoTo(catSpot, Cat.SprintSpeed, MoonTraversal.GrateRest);
            for (float t = 0f; t < 1.2f && Cat.Current == ChapterCat.Mode.GoTo; t += Time.deltaTime) yield return null;
            Cat.Hold(MoonTraversal.GrateRest);
            var pose = CatPose(); pose.LookUpMax = 60f; pose.LookAbsolute = true; pose.EarsForward = 1f; pose.EarsStill = true;
            var catHead = BoneOfCat("head"); var herHead = Seven.Bone(HumanBodyBones.Head);
            var mid = MoonTraversal.GrateLift;
            FrameGroup("the lift, the cat watching", new[] { (herHead != null ? herHead.position : SevenHead, true), (Cat.transform.position + Vector3.up * 0.15f, false), (mid + Vector3.up * 0.85f, false), (mid + Vector3.right * 0.7f, false) },
                Vector3.forward, new[] { 3.4f, 4.0f, 4.8f, 5.6f, 6.4f }, new[] { 0.9f, 0.7f, 0.5f }, 46f, 0.01f, 50f);
            Seven.Gesture(MoonTraversal.GrateRest); TkAudit.Watch(this, "the Moon: the fallen grate", MoonTraversal.GrateRest, Grate);
            Seven.SetEnergyPoint(1.9f, 0.25f);
            for (float t = 0f; t < 2f && Seven.Current == ChapterSeven.Mode.Gesture && !Seven.GesturePeak; t += Time.deltaTime) yield return null;
            TkStream(MoonTraversal.GrateRest);
            AudioKit.Play("grate_lift", MoonTraversal.GrateRest, 0.85f, 0.04f, AudioKit.Bus.Sfx, 25f);
            _grateTkAt = Time.time;
            var a = Grate.position; var ra = Grate.rotation; var b = MoonTraversal.GrateLift; var c = MoonTraversal.GrateAway + Vector3.up * 1.15f; var d = MoonTraversal.GrateAway;
            float degSum = 0f; int degN = 0; bool shot = false, stream2 = false, near = false;
            ImageGate.Expect(Cat.transform, "the cat watching her move the grate", 0f, "qf74_03");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.0f)
            {
                float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f)), over = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.3f) / 0.45f)), down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.78f) / 0.22f));
                Grate.position = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(a, b, up), c, over), d, down) + Vector3.up * Mathf.Sin(t * 20f) * 0.012f * (1f - down);
                Grate.rotation = Quaternion.Slerp(ra, MoonTraversal.GrateAwayRot, over);
                foreach (var r in rends) Glow(r, 0.5f * up * (1f - down));
                pose.LookAt = Grate.position;
                if (!stream2 && t > 0.3f) { stream2 = true; TkStream(Grate.position); }
                if (t > 0.25f) { var e = pose.LookError; if (e >= 0f) { degSum += e; degN++; } }
                if (!near && t > 0.46f)
                {
                    // closer: him in front, the grate floating over and down behind him
                    near = true; StartCoroutine(Shot("qf74_03a_the_lift"));
                }
                if (near && !shot && t > 0.5f)
                {
                    shot = true;
                    FrameGroup("the cat, the grate coming down", new[] { (catHead.position, true), (Cat.transform.position, false), (d + Vector3.left * 0.4f + Vector3.up * 0.9f, false) }, new Vector3(-0.5f, 0f, -0.85f), new[] { 1.5f, 1.8f, 2.1f, 1.3f }, new[] { -0.25f, -0.1f, 0.1f }, 62f, 0.01f, 60f);
                    ImageGate.Expect(Cat.transform, "the cat watching her move the grate", 0f, "qf74_03");
                    StartCoroutine(ShotLater("qf74_03b_cat_watches_the_telekinesis", 0.25f));
                }
                yield return null;
            }
            Grate.SetPositionAndRotation(MoonTraversal.GrateAway, MoonTraversal.GrateAwayRot);
            foreach (var r in rends) Glow(r, 0f);
            AudioKit.Play("grate_down", MoonTraversal.GrateAway, 0.8f, 0.05f, AudioKit.Bus.Sfx, 20f);
            Burst(new Vector3(d.x, 0.1f, d.z), 24, 0.9f);
            SetGrate(true);
            Seven.SetEnergyPoint(1f, 1.2f);
            Seven.Release(); Seven.Lock(true);
            _catSawDeg = degN > 0 ? degSum / degN : -1f;

            // ---- his face: still on the grate, then slowly round to her
            var eye = Seven.Bone(HumanBodyBones.Head) != null ? Seven.Bone(HumanBodyBones.Head).position : SevenHead;
            var cp = Cat.transform.position; var gl = MoonTraversal.GrateAway;
            FrameGroup("the cat's slow look", new[] { (catHead.position, true) }, new Vector3(-0.35f, 0f, -0.9f), new[] { 1.25f, 1.0f, 1.5f }, new[] { 0.02f, 0.15f, -0.08f }, 38f, 0.01f, 60f);
            ImageGate.Expect(Cat.transform, "the cat looking from the grate to her", 0f, "qf74_04");
            yield return Wait(0.7f);
            yield return Shot("qf74_04a_cat_still_on_the_grate");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                var dir = Vector3.Slerp((gl - cp).normalized, (eye - cp).normalized, Mathf.SmoothStep(0f, 1f, t));
                var at = cp + dir * Mathf.Lerp((gl - cp).magnitude, (eye - cp).magnitude, t);
                pose.LookAt = at; Cat.Hold(at); yield return null;
            }
            Cat.Hold(eye); pose.LookAt = eye;
            yield return Wait(0.9f);
            _catLookedAtHer = pose.LookError >= 0f && pose.LookError < 30f;
            yield return Shot("qf74_04b_cat_looks_at_her");
            if (Auto || DemoBoot.PlayerSim) Cap?.Log($"GRATE (QF74 1): moved by telekinesis in front of the cat - his eyes {_catSawDeg:0} deg off it on average during the lift, then {pose.LookError:0} deg off her at the end of the slow look; he sat {Flat(cp - MoonTraversal.GrateRest).magnitude:0.0} m from it");
            yield return Wait(0.35f);
            pose.LookAt = null; pose.EarsForward = 0f; pose.EarsStill = false; pose.LookAbsolute = false; pose.LookUpMax = 35f;
            yield return Cutscene(false);
            Cam.SnapBehind();
        }

        /// <summary>The check behind the joke: a telekinesis move happened in front of the cat before s03_C1 plays.</summary>
        void FloatJokeLog(string where)
        {
            if (!Auto && !DemoBoot.PlayerSim) return;
            bool ok = _grateTkAt > 0f && _catSawDeg >= 0f && _catSawDeg < 30f && _catLookedAtHer;
            Cap?.Log($"FLOAT JOKE (QF69 12 / QF74 1): {where}; " + (_grateTkAt > 0f ? $"he saw her telekinesis {Time.time - _grateTkAt:0.0} s before s03_C1 (eyes {_catSawDeg:0} deg off the grate, then on her: {(_catLookedAtHer ? "yes" : "NO")})" : "NO telekinesis in front of him before it") + (ok ? " - PASS" : " - FAIL"));
        }

        // ------------------------------------------------------------------------------------------ 2: the crystal answers
        bool _nearOn; float _nearMin = 99f, _nearMax; AudioSource _crystalHum;
        const float NearFar = 0.28f, NearFull = 2.3f;
        static float NearU(float d) => Mathf.Pow(Mathf.InverseLerp(6.0f, 1.1f, d), 1.35f);
        /// <summary>Every frame while the crystal waits: its light and its hum follow how near she is.</summary>
        void CrystalAnswers()
        {
            if (!_nearOn) return;
            float u = NearU(Dist7(MoonLayout.ShapeAt));
            _shapeGlow = Mathf.Lerp(_shapeGlow, Mathf.Lerp(NearFar, NearFull, u), 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            _nearMin = Mathf.Min(_nearMin, _shapeGlow); _nearMax = Mathf.Max(_nearMax, _shapeGlow);
            if (_crystalHum == null) _crystalHum = AudioKit.Loop("crystal_hum", null, MoonLayout.ShapeAt, 0f, AudioKit.Bus.Sfx, 1.5f, 12f);
            if (_crystalHum != null) { AudioKit.SetBaseVolume(_crystalHum, Mathf.Lerp(0.06f, 0.9f, u)); _crystalHum.pitch = Mathf.Lerp(0.92f, 1.1f, u); }
        }
        void CrystalQuiet(float seconds)
        {
            _nearOn = false;
            if (_crystalHum != null) { StartCoroutine(AudioKit.Fade(_crystalHum, 0f, seconds, true)); _crystalHum = null; }
        }

        /// <summary>From her first sight of it to control back: a short look from her point of view as she comes nearer and it brightens
        /// ("It's getting brighter."), then her ("Only when I come closer.") as it swells with her next step.</summary>
        IEnumerator CrystalCallsHer()
        {
            yield return Cutscene(true); _moveLessonOver = true;
            Cam.Subjects.Clear();
            var dir = Flat(MoonLayout.ShapeAt - Seven.transform.position).normalized; var side = Vector3.Cross(Vector3.up, dir);
            var westOfHer = Vector3.Dot(side, Vector3.left) > 0f ? side : -side;
            Cat.GoTo(Seven.transform.position + westOfHer * 0.9f + dir * 0.7f, Cat.StrollSpeed, MoonLayout.ShapeAt);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(dir), 420f * Time.deltaTime); yield return null; }
            float g0 = _shapeGlow, d0 = Dist7(MoonLayout.ShapeAt); float eyeY = Seven.transform.position.y + 1.6f;
            bool sd = Seven.ScriptDriven; Seven.ScriptDriven = true;
            ImageGate.ExpectPoint(MoonLayout.ShapeAt + (Cam.transform.position - MoonLayout.ShapeAt).normalized * 0.15f, "the crystal, seen from her eyes", 12f, "qf74_1");
            bool talk = false, s1 = false; Coroutine say = null;
            void Eyes() { var p = Flat(Seven.transform.position) + Vector3.up * eyeY + dir * 0.6f; Cam.Shot(p, Vector3.Lerp(p + dir * 2f, MoonLayout.ShapeAt, 0.9f), 0.01f, true, 27f); }
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { Eyes(); if (!s1 && t > 0.3f) { s1 = true; StartCoroutine(Shot("qf74_10_insert_crystal_dim_from_her_eyes")); } yield return null; }
            Seven.Lock(false);
            for (float t = 0f; t < 4.5f && Dist7(MoonLayout.ShapeAt) > 3.0f; t += Time.deltaTime)
            {
                Seven.ScriptMove = Flat(MoonLayout.ShapeAt - Seven.transform.position).normalized * 0.45f; Eyes();
                if (!talk && (_shapeGlow > g0 + 0.25f || t > 1.4f)) { talk = true; LineTarget.Check("s06_A1_cat", "the crystal, brightening", MoonLayout.ShapeAt, true); say = StartCoroutine(DialogueFraming.Over("the crystal brightening as she nears it", Dlg.PlayIds("s06_A1_cat"))); }
                yield return null;
            }
            Seven.ScriptMove = Vector3.zero; Seven.Lock(true);
            if (!talk) { LineTarget.Check("s06_A1_cat", "the crystal, brightening", MoonLayout.ShapeAt, true); say = StartCoroutine(DialogueFraming.Over("the crystal brightening as she nears it", Dlg.PlayIds("s06_A1_cat"))); }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Eyes(); yield return null; }
            yield return Shot("qf74_11_crystal_brighter_from_her_eyes");
            if (Auto || DemoBoot.PlayerSim) Cap?.Log($"CRYSTAL ANSWERS (QF74 2): from {d0:0.0} m to {Dist7(MoonLayout.ShapeAt):0.0} m its light went {g0:0.00} -> {_shapeGlow:0.00} ({(_shapeGlow > g0 * 1.4f ? "PASS" : "FAIL")})");
            if (say != null) yield return say;
            for (float t0 = Time.time; Dlg.Busy && Time.time - t0 < 4f;) yield return null;

            // her: one slow step, and it swells again
            var hp = Seven.Bone(HumanBodyBones.Head) != null ? Seven.Bone(HumanBodyBones.Head).position : SevenHead;
            FrameGroup("only when I come closer", new[] { (hp + dir * 0.2f, true), (MoonLayout.ShapeAt, true) }, westOfHer, new[] { 1.9f, 2.3f, 2.8f }, new[] { 0.1f, 0.3f }, 44f, 0.01f, 80f);
            var tik = Seven.gameObject.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>(); tik.enabled = true; tik.LookPos = MoonLayout.ShapeAt; tik.LookW = 0.8f;
            yield return Wait(0.25f);
            Seven.Lock(false);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Seven.ScriptMove = dir * 0.4f; yield return null; }
            Seven.ScriptMove = Vector3.zero; Seven.Lock(true);
            yield return Wait(0.35f);
            ImageGate.Expect(Seven.transform, "7 - the crystal brighter as she comes closer", 0f, "qf74_12");
            StartCoroutine(ShotLater("qf74_12_only_when_i_come_closer", 0.7f));
            yield return Dlg.PlayIds("s06_A2_7");
            tik.LookW = 0f;
            Seven.ScriptDriven = sd;
            yield return Cutscene(false);
            Cam.SnapBehind();
        }

        /// <summary>Check runs: she steps back - it dims; she comes near again - it brightens.</summary>
        IEnumerator CrystalStepBackCheck()
        {
            float near = _shapeGlow; var back = MoonLayout.ShapeSpot + Flat(new Vector3(16.5f, 0f, -31f) - MoonLayout.ShapeSpot).normalized * 3.8f; back.y = MoonLayout.Lower;
            yield return AutoWalk(back); yield return Wait(1.2f);
            float far = _shapeGlow; yield return Shot("qf74_13_it_dims_when_she_steps_back");
            Cap.Log($"CRYSTAL DIMS (QF74 2): she steps back, {near:0.00} -> {far:0.00} ({(far < near * 0.75f ? "PASS" : "FAIL")})");
        }

        /// <summary>A framing that holds every point: candidates round <paramref name="toward"/> (the direction from the group to the camera),
        /// nearest first; nothing solid round the camera, a clear line to each point marked so, all inside the frame, 7 never right in front
        /// of the lens. None = the follow view stays.</summary>
        bool FrameGroup(string what, (Vector3 p, bool clear)[] pts, Vector3 toward, float[] dists, float[] heights, float fov, float ease, float spread)
        {
            var bd = new Bounds(pts[0].p, Vector3.zero); foreach (var (p, _) in pts) bd.Encapsulate(p);
            var look = bd.center; var cam = Cam.GetComponent<Camera>(); float ty = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), tx = ty * (cam != null && cam.aspect > 0.5f ? cam.aspect : 16f / 9f);
            toward = Flat(toward).normalized; var ok2 = new List<(float s, Vector3 p, float a)>(); float best = float.MaxValue; Vector3 pos = look; float bestA = 0f; int solid = 0, line = 0, frame = 0, her = 0;
            foreach (var d in dists)
                for (float a = -spread; a <= spread + 0.1f; a += spread / 5f)
                    foreach (var h in heights)
                    {
                        var c = look + Quaternion.AngleAxis(a, Vector3.up) * toward * d + Vector3.up * h;
                        if (c.y < Ground.Height(c.x, c.z) + 0.2f && Ground.Height(c.x, c.z) > -50f && Mathf.Abs(Ground.Height(c.x, c.z) - look.y) < 2.5f) c.y = Ground.Height(c.x, c.z) + 0.25f;
                        if (Physics.CheckSphere(c, 0.2f, ~((1 << 20) | (1 << 5)), QueryTriggerInteraction.Ignore)) { solid++; continue; }
                        var q = Quaternion.Inverse(Quaternion.LookRotation(look - c)); bool ok = true;
                        foreach (var (p, clear) in pts)
                        {
                            var v = q * (p - c); if (v.z < 0.3f || Mathf.Abs(v.x) / v.z > tx * 0.86f || Mathf.Abs(v.y) / v.z > ty * 0.82f) { frame++; ok = false; break; }
                            if (clear && (!ChapterCamera.ClearLine(c, p) || Cam.PropBetween(c, p))) { line++; ok = false; break; }
                        }
                        if (!ok) continue;
                        // her body is not scenery for the line tests: keep it off the lens and off the line to the others
                        var h7 = Flat(Seven.transform.position); bool blocked = Flat(c - h7).magnitude < 0.6f;
                        foreach (var (p, _) in pts) { var s = Flat(p - c); float u = Mathf.Clamp01(Vector3.Dot(h7 - Flat(c), s) / Mathf.Max(0.01f, s.sqrMagnitude)); if (u < 0.9f && Flat(p - h7).magnitude > 0.4f && (Flat(c) + s * u - h7).magnitude < 0.32f) blocked = true; }
                        if (blocked) { her++; continue; }
                        float score = Mathf.Abs(a) * 0.012f + System.Array.IndexOf(dists, d) * 0.5f + System.Array.IndexOf(heights, h) * 0.15f;
                        ok2.Add((score, c, a)); if (score < best) { best = score; pos = c; bestA = a; }
                    }
            bool found = best < float.MaxValue; string how = "";
            // a cut: look at the best few and take the first that reads clearly (ViewPick, the image gate's measures)
            if (found && ease <= 0.05f && cam != null)
            {
                ok2.Sort((x, y) => x.s.CompareTo(y.s)); var top = ok2.ConvertAll(x => x.p); if (top.Count > 14) top.RemoveRange(14, top.Count - 14);
                if (ViewPick.Pick(cam, top, look, fov, out var vp, out how)) { pos = vp; bestA = ok2.Find(x => x.p == vp).a; }
                how = " - " + how;
            }
            if (found) Cam.Shot(pos, look, ease, ease <= 0.05f, fov);
            if (Auto || DemoBoot.PlayerSim) Cap?.Log($"framing '{what}' (QF74): " + (found ? $"camera {pos}, {bestA:0} deg, {Vector3.Distance(pos, look):0.0} m{how}" : "NONE FOUND") + $" (rejected: solid {solid}, line {line}, out of frame {frame}, 7 in the way {her})");
            return found;
        }
    }
}
