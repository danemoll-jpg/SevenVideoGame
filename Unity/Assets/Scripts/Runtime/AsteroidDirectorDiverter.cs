using System;
using System.Collections;
using UnityEngine;
using L = Seven.AsteroidLayout;

namespace Seven
{
    /// <summary>
    /// QF45 (12) - control 3, the archive diverter, is up on the west works' terrace: the archive panels' lift carriers and the
    /// storage loop fill the floor in front of it, so the way up is the maintenance climb (four beats, ~40 s):
    ///  1. the rungs up the wall onto the first landing;
    ///  2. down into a hang on the pipe along the wall, and a shimmy past a panel carrier that keeps dropping down its
    ///     guides across the pipe (wait for it to rise - if it catches her she is knocked off and drops to the floor, unhurt);
    ///  3. up onto the second landing and a jump across the gap to the terrace's edge (a grab);
    ///  4. the pull-up onto the terrace, beside the diverter's gearbox.
    /// Every lip she can use has a lit strip, the guide light leads, the camera sits back so the next hold is in view. Nothing is
    /// one-way: any hold can be let go of, a fall lands her on the works' floor below (an open way back to the rungs), and from the
    /// terrace she can hang down off its east edge. Panther: AST_05_P5.
    /// </summary>
    public partial class AsteroidDirector
    {
        public Transform DivCarrier; bool _divClimb; int _divKnocks, _divFrames, _divHidden; float _divT0;
        static bool On(string zone, Vector3 p) { var z = Ground.FindZone(zone); return z != null && z.Contains(p.x, p.z) && Mathf.Abs(z.HeightAt(p.x, p.z) - p.y) < 0.4f; }
        bool OnTerrace => On("DivTerrace", P7);
        /// <summary>The carrier's height: up (clear of the pipe) for 4.4 s, down across it for 1.6 s, 1 s each way.</summary>
        static float CarrierY(float t) { t = Mathf.Repeat(t, 8f); return t < 4.4f ? 7.4f : t < 5.4f ? Mathf.Lerp(7.4f, 3.6f, Mathf.SmoothStep(0f, 1f, t - 4.4f)) : t < 7f ? 3.6f : Mathf.Lerp(3.6f, 7.4f, Mathf.SmoothStep(0f, 1f, t - 7f)); }
        /// <summary>Seconds until it starts down (0 = it is down / moving).</summary>
        static float CarrierClear(float t) { t = Mathf.Repeat(t, 8f); return t < 4.4f ? 4.4f - t : 0f; }

        /// <summary>The carrier runs the whole time she is in the works; while she climbs it can knock her off the pipe.</summary>
        IEnumerator DivCarrierRun()
        {
            float lastY = 0f, hiss = 0f;
            while (DivCarrier != null)
            {
                float y = CarrierY(Time.time); var p = DivCarrier.position; p.y = y; DivCarrier.position = p;
                if (lastY > y + 0.005f && Time.time > hiss && (P7 - p).magnitude < 25f) { hiss = Time.time + 6f; AudioKit.Play("ast_steam_hiss", p, 0.7f, 0.05f, AudioKit.Bus.Sfx, 30f); }
                lastY = y;
                if (Seven.Current == ChapterSeven.Mode.Hang && Seven.HangLedge == L.DivPipe && Mathf.Abs(P7.z - L.DivCarrierZ) < 0.62f && y < 6.2f)
                {
                    _divKnocks++; AudioKit.Play("ast_clamp", P7 + Vector3.up * 2f, 0.6f, 0f, AudioKit.Bus.Sfx, 20f);
                    Log($"DIVERTER CLIMB (QF45 12): the carrier came down on her at z {P7.z:0.0} - knocked off the pipe, she drops to the floor ({_divKnocks}x)");
                    Seven.KnockOff();
                }
                yield return null;
            }
        }

        IEnumerator ClimbToTheDiverter()
        {
            _divT0 = Time.time; _divClimb = true; _divFrames = _divHidden = 0;
            Objective("Control 3: climb to the archive diverter on the terrace" + ControlsLine);
            // what is up there and why not by the floor: the diverter on its terrace, the carriers across the floor below it
            yield return Cutscene(true);
            Shoot(new Vector3(-400.5f, 3.4f, 12.5f), new Vector3(-409f, 5.2f, 22.5f), 58f, 0.01f);
            ImageGate.ExpectPoint(L.DiverterAt + Vector3.up * 0.8f, "the diverter up on its terrace", 0f, "qf45_12a");
            yield return Wait(1.2f);
            yield return Shot("qf45_12a_the_diverter_on_its_terrace");
            yield return Wait(0.6f);
            yield return Cutscene(false);
            StartCoroutine(SayIds("AST_05_P5"));                  // QF63: No stairs, I'm afraid. The diverter's up on that terrace. Rungs on the west wall.
            StartCoroutine(DivWatch());
            if (Auto || DemoBoot.PlayerSim) StartCoroutine(DivBot(DemoBoot.PlayerSim));
            ShowGuide(L.DivClimb.Base + Vector3.up * 0.4f);
            yield return Until(() => On("DivLanding1", P7) || Seven.HangLedge == L.DivPipe || On("DivLanding2", P7) || OnTerrace, "diverter climb: up the rungs", 120f,
                "Climb the lit rungs on the west wall (A)", L.DivClimb.Base, () => Seven.Place(new Vector3(-411.1f, L.DivY1, 8.4f), Vector3.forward));
            yield return Shot("qf45_12b_on_the_first_landing");
            ShowGuide(L.DivDown.Spot + Vector3.up * 0.6f);
            yield return Until(() => On("DivLanding2", P7) || OnTerrace, "diverter climb: along the pipe past the carrier", 150f,
                "At the landing's end climb down (B) into a hang on the pipe, wait for the carrier to rise, shimmy past it and climb up (A)", L.DivDown.Spot, () => Seven.Place(new Vector3(-411.1f, L.DivY1, 17.8f), Vector3.forward));
            yield return Shot("qf45_12d_on_the_second_landing");
            ShowGuide(L.DivGrab.From + Vector3.up * 2.6f + Vector3.forward * 1.4f);
            yield return Until(() => Seven.HangLedge == L.DivEdge || OnTerrace, "diverter climb: the jump to the terrace edge", 120f,
                "Jump across to the terrace's lit edge (A)", L.DivGrab.From, () => Seven.Place(L.DiverterAt + new Vector3(1.2f, 0f, -1.5f), Vector3.forward));
            ShowGuide(L.DiverterAt + new Vector3(1f, 0.4f, -2.4f));
            yield return Until(() => OnTerrace && Seven.Current == ChapterSeven.Mode.Free, "diverter climb: up onto the terrace", 90f, "Climb up onto the terrace (A)", L.DiverterAt, () => Seven.Place(L.DiverterAt + new Vector3(1.2f, 0f, -1.5f), Vector3.forward));
            HideGuide(); _divClimb = false; FollowCamera();
            yield return Shot("qf45_12f_on_the_terrace_by_the_gearbox");
            Log($"DIVERTER CLIMB (QF45 12): up in {Time.time - _divT0:0} s, knocked off by the carrier {_divKnocks}x; 7 hidden from the player's camera {_divHidden} of {_divFrames} frames");
        }
        IEnumerator DivWatch()
        {
            bool hang = false, jump = false;
            while (_divClimb)
            {
                if (!_cut) { Cam.Distance = Mathf.MoveTowards(Cam.Distance, 5.6f, Time.deltaTime * 2.5f); }
                var cam = Camera.main;
                if (cam != null && !_cut)
                {
                    _divFrames++; int seen = 0;
                    foreach (var b in new[] { Seven.Bone(HumanBodyBones.Head), Seven.Bone(HumanBodyBones.Chest) })
                    { if (b == null) continue; var vp = cam.WorldToViewportPoint(b.position); if (vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f && ChapterCamera.ClearLine(cam.transform.position, b.position)) seen++; }
                    if (seen == 0) _divHidden++;
                }
                // a side view in the middle of the rungs, of the shimmy and of the jump (the clearance, for the eye)
                if (Shots && Seven.Current == ChapterSeven.Mode.Climb && Seven.State == "wall_climb" && !jump && P7.y > 0.6f) { jump = true; ImageGate.ExpectSide("qf45_12b_side", Seven.transform, "7 on the rungs"); StartCoroutine(Cap.ShotFrom("qf45_12b_side_view_on_the_rungs", P7 + new Vector3(0.5f, 1.2f, 2.9f), P7 + new Vector3(-0.15f, 1.1f, 0f), 46f)); }
                if (Shots && Seven.HangLedge == L.DivPipe && Seven.State.StartsWith("shimmy") && !hang) { hang = true; ImageGate.ExpectSide("qf45_12c_side", Seven.transform, "7 shimmying along the pipe"); StartCoroutine(Cap.ShotFrom("qf45_12c_side_view_on_the_pipe", P7 + new Vector3(0.8f, 1.4f, -3.2f), P7 + new Vector3(-0.2f, 1.3f, 0f), 46f)); StartCoroutine(ShotSoon("qf45_12c_the_shimmy_player_view", 0.3f)); }
                if (Shots && Seven.HangLedge == L.DivEdge && hang) { hang = false; StartCoroutine(ShotSoon("qf45_12e_on_the_terrace_edge", 0.2f)); }
                yield return new WaitForEndOfFrame();
            }
        }
        IEnumerator ShotSoon(string n, float s) { yield return Wait(s); yield return Shot(n); }

        /// <summary>The climb, driven: precise (check runs) or with a person's timing (player-style runs).</summary>
        IEnumerator DivBot(bool human)
        {
            ClimbSection.BotActive = true; float t0 = Time.time; int tries = 0; var s7 = Seven; var rnd = new System.Random(human ? 45 : 4);
            float Late() => human ? (float)rnd.NextDouble() * 0.4f : 0f;
            IEnumerator Walk(Vector3 to, float tol = 0.3f, float max = 14f) { for (float t = 0f; t < max && Flat(to - P7).magnitude > tol; t += Time.deltaTime) { s7.ScriptDriven = true; s7.ScriptMove = s7.Current == ChapterSeven.Mode.Free ? Flat(to - P7).normalized * 0.9f : Vector3.zero; yield return null; } s7.ScriptMove = Vector3.zero; }
            IEnumerator Settle(float max = 8f) { for (float t = 0f; t < max && s7.Current != ChapterSeven.Mode.Free && s7.Current != ChapterSeven.Mode.Hang; t += Time.deltaTime) { s7.ScriptMove = Vector3.zero; yield return null; } }
            while (_divClimb && !OnTerrace && tries < 8 && Time.time - t0 < 180f)
            {
                s7.ScriptDriven = true; s7.ScriptMove = Vector3.zero; tries++;
                yield return Settle();
                if (s7.Current == ChapterSeven.Mode.Free && !On("DivLanding1", P7) && !On("DivLanding2", P7) && !OnTerrace)
                {
                    yield return Walk(new Vector3(-406f, 0f, Mathf.Clamp(P7.z, 8f, 20f)), 0.6f, 6f);
                    yield return Walk(L.DivClimb.Base + Vector3.right * 1.4f, 0.4f); yield return Walk(L.DivClimb.Base, 0.35f);
                    yield return Wait(Late()); s7.ScriptJump = true; yield return Wait(0.5f); yield return Settle();
                }
                if (s7.Current == ChapterSeven.Mode.Free && On("DivLanding1", P7))
                {
                    yield return Walk(L.DivDown.Spot, 0.25f, 6f); yield return Wait(0.2f + Late());
                    s7.ScriptCrouch = true; yield return Wait(0.6f); yield return Settle();
                }
                if (s7.Current == ChapterSeven.Mode.Hang && s7.HangLedge == L.DivPipe)
                {
                    // up to just before the carrier, wait for it to rise, then past it
                    for (float t = 0f; t < 20f && s7.Current == ChapterSeven.Mode.Hang && P7.z < L.DivCarrierZ - 1.0f; t += Time.deltaTime) { s7.ScriptMove = Vector3.forward; yield return null; }
                    s7.ScriptMove = Vector3.zero;
                    for (float t = 0f; t < 12f && s7.Current == ChapterSeven.Mode.Hang && CarrierClear(Time.time) < 4.0f - Late(); t += Time.deltaTime) yield return null;
                    for (float t = 0f; t < 20f && s7.Current == ChapterSeven.Mode.Hang && P7.z < 17.7f; t += Time.deltaTime) { s7.ScriptMove = Vector3.forward; yield return null; }
                    s7.ScriptMove = Vector3.zero;
                    if (s7.Current == ChapterSeven.Mode.Hang) { yield return Wait(0.2f + Late()); s7.ScriptJump = true; yield return Wait(0.6f); yield return Settle(); }
                }
                if (s7.Current == ChapterSeven.Mode.Free && On("DivLanding2", P7))
                {
                    yield return Walk(L.DivGrab.From, 0.3f, 6f); yield return Wait(0.2f + Late());
                    s7.ScriptJump = true; yield return Wait(0.8f); yield return Settle();
                }
                if (s7.Current == ChapterSeven.Mode.Hang && s7.HangLedge == L.DivEdge) { yield return Wait(0.5f + Late()); s7.ScriptJump = true; yield return Wait(0.6f); yield return Settle(); }
                yield return Wait(0.3f);
            }
            Log($"CLIMB TEST (QF45 12) the diverter climb [{(human ? "human-timed bot" : "precise bot")}]: {(OnTerrace ? "PASS" : "FAIL")} in {Time.time - t0:0} s, rounds {tries}, knocked off {_divKnocks}x (at {P7})");
            s7.ScriptMove = Vector3.zero; s7.ScriptDriven = Auto; ClimbSection.BotActive = false;
        }
    }
}
