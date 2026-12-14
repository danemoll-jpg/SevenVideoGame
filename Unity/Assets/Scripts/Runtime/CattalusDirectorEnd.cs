using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Seven.CattalusLayout;

namespace Seven
{
    /// <summary>Round 18 — Cattalus: CAT_07 (the race), CAT_08W / CAT_08L, CAT_09 (the sphere, vision 7), CAT_10 (the field and its
    /// cinematic), CAT_11 (travel size, the beam home); the vignettes; the bike hold.</summary>
    public partial class CattalusDirector
    {
        // ------------------------------------------------------------------------------------------ CAT_07: the Grand Circuit
        public bool AutoLose => DemoBoot.CatLose;
        public bool WantsPractice { get; private set; }
        /// <summary>The playtest: the step wants her on the bike (the race grid).</summary>
        public bool WantsBike => _objective != null && (_objective.Contains("Race") || _objective.Contains("bike"));
        IEnumerator TheRace()
        {
            if (Race == null) { Log("RACE: no race object - skipped"); yield break; }
            Race.Moment = RaceMoment;
            bool practiced = false;
            while (true)
            {
                // at the grid, on the bike: X = race; A = a practice lap first (offered by the steward), the first time only
                var grid = CattalusCourse.AtDist(-16f);
                if (!practiced) Race.DuchessToGrid();                          // QF28 (4): she waits at the grid in her racer
                CattalusCourse.Around(CattalusCourse.IndexAtDist(-16f));      // the course round the grid is open to ride onto
                Objective("Race the Grand Circuit - ride to the start line");
                bool go = false, practice = false;
                if (Auto) { StartCoroutine(AutoRide(new[] { grid }, 3f)); }
                ShowGuide(grid);
                float t0 = Time.time;
                while (!go)
                {
                    bool at = Riding && Flat(Bike.transform.position - grid).magnitude < 9f;
                    if (!at && !Riding && Flat(P7 - L.BikeCheck).magnitude < 4f && !_cut) { SetPrompt("Ride"); if (Input.Interact.WasPressedThisFrame() || Auto) { Bike.Mount(); FollowCamera(); } }
                    else SetPrompt(at ? "Start the race" : null);
                    if (at && !practiced && Time.time - t0 > 0.5f) UI.Hint("A: a practice lap first (optional)", 0.2f);
                    if (at && (Input.Interact.WasPressedThisFrame() || (Auto && Time.time - t0 > 1.5f))) go = true;
                    if (at && !practiced && Input.Jump.WasPressedThisFrame()) { go = true; practice = true; }
                    if (Time.time - t0 > 600f && Auto) { Cap.Soft++; Log("SOFT-LOCK? the grid"); go = true; }
                    yield return null;
                }
                SetPrompt(null); HideGuide(); _autoRide = false;
                Objective(practice ? "Practice lap - the same gates, nobody to beat" : null);
                _race = true; _practice = practice;
                if (Auto) StartCoroutine(AutoRace());
                if (practice) { CattalusState.CountPractice(); Log("RACE: practice lap (no opponent)"); }
                else { CattalusState.CountRace(); Log($"RACE: the Grand Circuit starts (race {CattalusState.Races})"); }
                yield return Race.Run(practice, id => SayIds(id));
                _race = false;
                Log($"RACE {(practice ? "practice" : "result")}: {Race.Log}");
                yield return Shot(practice ? "c25_practice_lap_finished" : "c26_over_the_line");
                if (practice) { practiced = true; MusicSystem.Play("cattalus_city", 2f); continue; }
                break;
            }
            // the result (kept as it was: a loss is never rewritten)
            bool won = Race.HerTime <= Race.DuchessTime;
            CattalusState.SetResult(won ? CattalusState.Result.Won : CattalusState.Result.RunnerUp, Race.HerTime, Race.DuchessTime);
            Log($"RACE RESULT: {(won ? "WON" : "RUNNER-UP")} - her {CattalusState.Fmt(Race.HerTime)} vs Duchess {CattalusState.Fmt(Race.DuchessTime)}; saved: {CattalusState.ResultText}");
            MusicSystem.Play("cattalus_city", 3f);
            Complete("CAT_07");
            yield return won ? Champion() : RunnerUp();
            Complete("CAT_08");
        }
        bool _race, _practice; int _raceLines;
        int _sec1Crashes; bool _sec1Seen, _praised;                       // QF63: CAT_07_06 only after a clean section 1
        IEnumerator AutoRace() { while (_race) { Race.Autopilot(AutoLose && !_practice); yield return null; } Bike.ScriptSteer = 0f; Bike.ScriptThrottle = 0f; }
        /// <summary>Panther's race lines, tied to where she is and whether she leads (telepathic; the race camera stays on her).</summary>
        void RaceMoment(string m)
        {
            if (Race.Practice)
            {
                if (m == "section:0" && CattalusState.Practices <= 1) StartCoroutine(SayIds("CAT_06_01"));      // the tip: the climb out of the cardboard quarter
                return;
            }
            switch (m)
            {
                case "start": _sec1Seen = false; _praised = false; StartCoroutine(SayIds("CAT_07_02", "CAT_07_03")); break;          // All right. Here we go. / Smoothly off the line.
                case "section:1": _sec1Crashes = Race.Crashes; _sec1Seen = true; StartCoroutine(SayIds("CAT_07_04", "CAT_07_05")); break;   // Tight turn ahead... / I'm remembering!
                case "section:2":
                    // QF63 (QF62): "Excellent. Keep that up." only once section 1 (the climb out of the cardboard quarter) is cleared with no crash
                    if (_sec1Seen && !_praised && Race.Crashes == _sec1Crashes) { _praised = true; StartCoroutine(SayIds("CAT_07_06", "CAT_07_07", "CAT_07_08")); }
                    else StartCoroutine(SayIds("CAT_07_07", "CAT_07_08"));        // Oh, that's a view! / Admire it afterward.
                    break;
                case "lead": StartCoroutine(SayIds("CAT_07_09", "CAT_07_10", "CAT_07_11")); break;
                case "behind": StartCoroutine(SayIds("CAT_07_12", "CAT_07_13")); break;
                case "duchess_finished": case "finished": if (_raceLines++ == 0) StartCoroutine(SayIds("CAT_07_CALL3")); break;
            }
            if (m.StartsWith("section:") || m == "lead" || m == "behind" || m == "crash") Log($"race moment: {m} at {Race.HerDist:0} m ({(Race.Leading ? "leading" : "behind")}, {CattalusState.Fmt(Race.ClockNow)})");
            DuchessShots(m);                                                   // QF28 (4)
            if (m == "section:3" || m == "section:2" || m == "section:1") StartCoroutine(Shot($"c2{m.Substring(8)}_race_{CattalusCourse.SectionNames[int.Parse(m.Substring(8))].Replace(' ', '_').Replace("-", "_")}"));
        }

        // ------------------------------------------------------------------------------------------ CAT_08W: championship
        IEnumerator Champion()
        {
            yield return Cutscene(true);
            yield return StopBike(1.5f);
            if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); }
            // she stops beside Panther (at the low wall by the line)
            PlacePrizes(true);                                     // QF46 (12): the prizes are out on the podium
            var at = L.LowWall + new Vector3(-1.1f, 0f, -0.4f);
            Seven.Place(at, Vector3.right); Seven.Lock(true);
            PerchCat(L.LowWall + Vector3.up * L.LowWallH, Vector3.left);
            TwoShot((P7 + L.LowWall) * 0.5f, Vector3.back, 2.4f, 0.9f, 0.9f, 40f, 0.01f);
            CatVocals.Cheer(P7, 0.8f);
            yield return Wait(0.6f);
            yield return Shot("c30w_she_stops_beside_panther_breathless");
            yield return Say("CAT_08W", 1, 3);                    // Ha! Did you see that? / I was supervising most of it. / Supervising?
            var pose = Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null; if (pose != null) { pose.Lean = 0.6f; pose.LookAt = HerHead(); }
            yield return Say("CAT_08W", 4, 4);                    // Expertly. (leans into her hand)
            if (pose != null) { pose.Lean = 0f; pose.LookAt = null; }
            // the presentation: the steward presents the trophy with its sphere; Duchess receives the box and climbs in
            yield return Presentation(true);
            yield return Say("CAT_08W", 5, 5);                    // Oh, this is excellent.
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, Vector3.right, 2.4f, 0.9f, 0.8f, 40f, 0.4f);
            yield return Say("CAT_08W", 6, 9);                    // I think everyone's happy. / Some of us are still evaluating... / You have a whole saucer. / It came furnished.
            yield return Shot("c34w_champion_the_trophy_hers");
            yield return Cutscene(false);
        }
        // ------------------------------------------------------------------------------------------ CAT_08L: runner-up
        IEnumerator RunnerUp()
        {
            yield return Cutscene(true);
            yield return StopBike(1.5f);
            Seven.Lock(true);
            // she exhales against the fairing, still in the saddle
            var bp = Bike.transform.position; var bf = Flat(Bike.transform.forward).normalized; var br = Vector3.Cross(Vector3.up, bf);
            Shoot(bp + bf * 2.2f + br * 1.3f + Vector3.up * 1.4f, bp + Vector3.up * 1.2f, 38f, 0.01f);
            yield return Wait(0.5f);
            yield return Shot("c30l_she_exhales_against_the_fairing");
            yield return Say("CAT_08L", 1, 1);                    // Oh… I nearly had it.
            if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); }
            PlacePrizes(false);                                    // QF46 (12): the prizes are out on the podium
            Seven.Place(L.LowWall + new Vector3(-1.1f, 0f, -0.4f), Vector3.right); Seven.Lock(true);
            PerchCat(L.LowWall + Vector3.up * L.LowWallH, Vector3.left);
            TwoShot((P7 + L.LowWall) * 0.5f, Vector3.back, 2.4f, 0.9f, 0.9f, 40f, 0.01f);
            yield return Say("CAT_08L", 2, 2);                    // You did.
            yield return Turn7(BoxPoint("BoxPoint") != null ? BoxPoint("BoxPoint").position : L.PodiumAt);   // QF46 (10): both look over at the box
            yield return Say("CAT_08L", 3, 4);                    // Now we have a box. / A very good box.
            Look7(_catHead); if (CatPose != null) CatPose.LookAt = null;
            yield return Turn7(L.LowWall);
            yield return Say("CAT_08L", 5, 6);                    // Panther. / We'll speak to the winner.
            Look7(null);
            yield return Presentation(false);
            // the champion barely looks at the trophy; her attention stays on 7's prize
            yield return DuchessAtTheBox();                       // QF46 (10): 07-13
            // CAT_08L_14: 7 glances at Panther; he gives a small approving nod
            yield return Turn7(Cat != null ? Cat.transform.position : P7 + Vector3.right);
            var pose = Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null;
            var pc = Cat != null ? Cat.transform.position : P7;
            Shoot(pc + new Vector3(-0.9f, 0.45f, -0.9f), pc + Vector3.up * 0.3f, 32f, 0.01f);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { if (pose != null) pose.Lean = Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI) * 0.5f; yield return null; }
            if (pose != null) pose.Lean = 0f;
            yield return Shot("c34l_panther_gives_a_small_approving_nod");
            yield return Turn7(L.PodiumAt);
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, Vector3.right, 2.6f, 1.0f, 0.8f, 42f, 0.4f);
            yield return Say("CAT_08L", 15, 17);                  // Yes. I think we can arrange that. / Ahem. Are we certain about the paper? / We're certain.
            yield return DuchessClimbsIn();
            Log("CAT_08L: the runner-up result stays recorded; the trophy (and the sphere) by a voluntary trade");
            yield return Cutscene(false);
        }
        // (the presentation and Duchess at the box: CattalusDirectorQF46)
        IEnumerator Crinkle() { var p0 = RetreatPaper.localPosition; for (float t = 0f; t < 2f; t += Time.deltaTime) { RetreatPaper.localPosition = p0 + new Vector3(Mathf.Sin(t * 13f) * 0.01f, 0f, Mathf.Cos(t * 11f) * 0.01f); yield return null; } RetreatPaper.localPosition = p0; }

        TrophyCarry _carry;
        IEnumerator LiftTheTrophy()
        {
            if (Trophy == null) yield break;
            bool won = CattalusState.RaceResult == CattalusState.Result.Won;
            if (!Trophy.gameObject.activeInHierarchy) { Trophy.gameObject.SetActive(true); Trophy.rotation = Quaternion.LookRotation(Vector3.back); PutDown("CAT_09 the trophy on the podium (a save loaded after the race)", Trophy, new Vector3(TrophyX(won), 0f, TrophyZ), 0.85f, L.PodiumLow, Podium); }
            var t = Trophy.position; Seven.Place(new Vector3(t.x - 0.06f, 0f, L.PodiumAt.z - L.PodiumD * 0.5f - 0.27f), Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(P7 + new Vector3(-1.0f, 0f, -0.5f), Vector3.forward); Cat.Hold(t + Vector3.up * 0.5f, "sit"); }
            yield return null;
            var mid = (P7 + t) * 0.5f + Vector3.up * 0.75f;
            foreach (var c in new[] { new Vector3(2.3f, 0.35f, -1.0f), new Vector3(-2.3f, 0.35f, -1.0f), new Vector3(1.6f, 0.5f, -2.2f) })
                if (!RideProbe.Overlap(mid + c, 0.25f, HoverBike.IgnoreRoots, null, false) && ChapterCamera.ClearLine(mid + c, mid)) { Shoot(mid + c, mid, 46f, 0.01f); break; }
            _carry = TrophyCarry.On(Seven.gameObject, Trophy);
            yield return Wait(0.3f);
            StartCoroutine(LaterShot("qf48_20a_she_lifts_the_trophy", 1.5f, "7 lifting the trophy"));
            yield return _carry.Lift();
            yield return Wait(0.5f);
        }
        IEnumerator LaterShot(string n, float after, string what) { yield return Wait(after); if (Trophy != null) ImageGate.Expect(Trophy, what, 0f, n); yield return Shot(n); }
        IEnumerator CarryShot()
        {
            var a = P7; while (Flat(P7 - a).magnitude < 9f && !_cut) yield return null;
            if (_cut || Cap == null || Trophy == null) yield break;
            var f = Seven.transform.forward; var r = Seven.transform.right;
            ImageGate.ExpectSide("qf48_20b", Trophy, "the trophy in her arms");
            yield return Cap.ShotFrom("qf48_20b_she_carries_it_front", P7 + f * 2.4f + r * 0.9f + Vector3.up * 1.5f, P7 + Vector3.up * 1.15f, 42f);
            ImageGate.Expect(Trophy, "the trophy in her arms, the player's view", 0f, "qf48_20c"); yield return Shot("qf48_20c_she_carries_it_player_view");
        }
        IEnumerator SetTheTrophyDown(Vector3 ledge)
        {
            if (Trophy == null) yield break;
            bool inArms = _carry != null && _carry.Carry > 0.99f; var p = Trophy.position; var q = Trophy.rotation;
            if (!Trophy.gameObject.activeInHierarchy) Trophy.gameObject.SetActive(true);
            Seven.Place(new Vector3(ledge.x, 0f, ledge.z - 0.62f), Vector3.forward); Seven.Lock(true);
            Trophy.rotation = Quaternion.LookRotation(Vector3.back); PutDown("CAT_09 the trophy on the planter's rim", Trophy, ledge, 1.1f, 0.62f, QuietPlanters, !inArms);     // (measured in place, then back in her arms before anything is drawn)
            var at = Trophy.position; var rot = Trophy.rotation;
            if (!inArms) yield break;
            Trophy.SetPositionAndRotation(p, q); _carry.Cut();              // (she steps up to it on the camera cut below)
            var mid = new Vector3(ledge.x, 1.0f, ledge.z - 0.3f);
            foreach (var c in new[] { new Vector3(-2.1f, 0.3f, -0.5f), new Vector3(2.1f, 0.3f, -0.5f), new Vector3(-1.5f, 0.6f, -1.9f), new Vector3(1.5f, 0.6f, -1.9f) })
                if (!RideProbe.Overlap(mid + c, 0.25f, HoverBike.IgnoreRoots, null, false) && ChapterCamera.ClearLine(mid + c, mid)) { Shoot(mid + c, mid, 46f, 0.01f); break; }
            yield return Wait(0.4f);
            StartCoroutine(LaterShot("qf48_20d_she_sets_it_down", 1.1f, "7 setting the trophy down"));
            yield return _carry.SetDown(at, rot);
            SeatContact.Prop("CAT_09 the trophy on the planter's rim", Trophy, QuietPlanters);
        }
        // ------------------------------------------------------------------------------------------ CAT_09: the final memory
        IEnumerator FinalMemory()
        {
            yield return Cutscene(true);
            // QF46 (12): the reason first - the crowd round the podium, then the screened corner he means
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, Vector3.right, 2.4f, 0.9f, 0.8f, 42f, 0.01f);
            SubjectLook.Set("CAT_09_P1", "the corner behind the planters", () => L.QuietCorner + new Vector3(0f, 1.2f, 3.5f), 4f);
            yield return SayIds("CAT_09_P1", "CAT_09_P2");        // Not out here, with everyone watching. Over there, behind the planters... / Away from prying eyes. Got it.
            if (Shots)
            {
                ImageGate.ExpectPoint(L.QuietCorner + new Vector3(0f, 1.2f, 3.5f), "the planters' screen from the square", 0f, "q46_12_2");
                yield return Cap.ShotFrom("q46_12_2_the_quiet_corner_screened_from_the_square", L.QuietCorner + new Vector3(8.5f, 1.8f, 12f), L.QuietCorner + new Vector3(0.5f, 1.0f, 2f), 46f);
            }
            yield return LiftTheTrophy();
            yield return Cutscene(false);
            Objective("Take the trophy somewhere quiet - behind the planters");
            // QF48 (20): she really carries it (LiftTheTrophy ran first): off the podium, in both arms all the way, down at the planters
            RouteClear("to the quiet corner", P7, L.WalkToCorner);
            if (Shots) StartCoroutine(CarryShot());
            yield return GuideWalk(L.WalkToCorner, "to the quiet corner", 2f);
            yield return Cutscene(true);
            var ledge = L.TrophyLedge;
            yield return SetTheTrophyDown(ledge);
            var sp = Sphere != null ? Sphere.position : ledge + Vector3.up * 1.2f;
            Seven.Place(Sphere != null ? VisionTouch.TouchSpot("cattalus", Sphere, Trophy, new Vector3(-0.05f, 0f, -0.85f), P7.y, RuneSizes.SphereR) : Flat(sp) + new Vector3(-0.05f, 0f, -0.85f), Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(Flat(sp) + new Vector3(-0.9f, 0f, -0.6f), Vector3.forward); Cat.Hold(sp, "sit"); }
            Shoot(sp + new Vector3(-1.9f, 0.25f, 0.35f), sp + Vector3.down * 0.15f, 40f, 0.01f);   // from the side: the sphere in its setting, her in profile, Panther below
            yield return Wait(0.8f);
            yield return Shot("c40_the_sphere_almost_unmarked");
            // the touch (the shared rune touch -> vision -> return): fine lines emerge across it, the cradle releases
            System.Action<float> glow = k => { if (SphereLines != null) Glowing.Set(SphereLines, k); };
            if (Shots)
            {
                if (Trophy != null) ImageGate.Expect(Trophy, "the trophy in the screened corner", 0f, "q46_12_3");
                yield return Cap.ShotFrom("q46_12_3_behind_the_planters", sp + new Vector3(-3.2f, 1.0f, -3.4f), sp + Vector3.down * 0.2f, 48f);
            }
            _noVocals = true;                                      // QF46 (13): nothing over the vision
            // QF75 (1): the prongs part, the sphere comes up and out to her hand; after the vision it settles back and they close on it
            System.Action<float> prongs = k => { if (Prongs != null) foreach (var p in Prongs) if (p != null) p.localRotation = Quaternion.Euler(-Mathf.SmoothStep(0f, 22f, k), 0f, 0f); };
            yield return VisionTouch.Rise("cattalus", Seven, Cam, Sphere, Trophy, RuneSizes.SphereR, 0.2f, null, prongs);
            yield return VisionTouch.Into("cattalus", Seven, Cam, UI, Sphere != null ? Sphere.position : sp, RuneSizes.SphereR, glow, true);
            AudioKit.Play("sphere_lines", sp, 0.9f);
            yield return Vision7Play();
            yield return VisionTouch.Back("cattalus", Seven, Cam, sp, RuneSizes.SphereR, glow);
            _noVocals = false;
            // the cradle releases: the prongs open, the sphere rests between her hands (the close-up)
            AudioKit.Play("cradle_release", sp, 0.9f);
            if (Prongs != null) for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { foreach (var p in Prongs) if (p != null) p.localRotation = Quaternion.Euler(-Mathf.SmoothStep(0f, 22f, t), 0f, 0f); yield return null; }
            var tik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
            var f = Flat(Seven.transform.forward).normalized; var r = Vector3.Cross(Vector3.up, f);
            Seven.Place(P7 - f * 0.45f, f); Seven.Lock(true);                         // a step back from the trophy
            var held = P7 + Vector3.up * 1.18f + f * 0.34f;
            // QF28 (5): her hands cup it - both palms under and round its real surface, fingers curled until they touch it (never
            // through it), the wrists natural (HandHold; was: palms pushed at its sides with the clip's wrists and fixed curls)
            tik.enabled = true; tik.Ease = 2.5f; tik.LeftW = 0f; tik.RightW = 0f; tik.LeftPalmW = 0f; tik.RightPalmW = 0f;
            tik.LookPos = held; tik.LookW = 0.8f;
            float size0 = RuneSizes.Measure(Sphere), size1 = 0f;                     // QF50 (9)
            if (Sphere != null) Sphere.SetParent(null, true);                         // released from the cradle
            var hold = HoldPose.On(Seven.gameObject);
            CrystalWatch.Track("Cattalus", Sphere);                                 // QF69 (6): RUNE TAKES / CRYSTAL DROP as seen
            if (Sphere != null) hold.Hold(Sphere, true, true, "the sphere (both hands)", RuneSizes.SphereR);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { if (Sphere != null) Sphere.position = Vector3.Lerp(sp, held, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            yield return Wait(0.5f);
            Shoot(held + r * 0.8f + f * 0.25f + Vector3.up * 0.06f, held, 30f, 0.01f);
            yield return Wait(0.3f);
            if (Sphere != null) ImageGate.Expect(Sphere, "the sphere between her hands", 0f, "c43_");
            yield return Shot("c43_the_sphere_rests_between_her_hands_lines_across_it");
            // the player's view of the hold, close (her hands from in front and a little above)
            Shoot(held + f * 0.75f + Vector3.up * 0.28f - r * 0.2f, held, 34f, 0.01f);
            yield return Wait(0.3f);
            if (Sphere != null) ImageGate.Expect(Sphere, "the sphere cupped in her hands", 0f, "c43b_");
            yield return Shot("c43b_hold_close_her_hands_cup_the_sphere");
            LogHold("CAT_09 the sphere, both hands", hold); size1 = RuneSizes.Measure(Sphere);
            Log($"CAT_09: the sphere between her hands - {RuneSizes.SphereR * 200f:0} cm across (hand-sized), the lines lit, the cradle released");
            // the return
            HerFaceCloseUp();
            yield return Say("CAT_09", 1, 5);                     // Seven? / They were given this... / We did keep it. / In a trophy. / A very important trophy.
            yield return Wait(1.2f);                             // CAT_09_06: a small laugh, then she studies the sphere again
            yield return Say("CAT_09", 7, 8);                     // The same mark as on the trophy... / We can compare it with the crystals...
            // she traces the tree's shape in the air
            // QF28 (5): the sphere rests in her LEFT palm (cupped under it) while the right hand traces the shape
            if (Sphere != null) { var lp = held - r * 0.04f - Vector3.up * 0.02f; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { Sphere.position = Vector3.Lerp(held, lp, Mathf.SmoothStep(0f, 1f, t)); yield return null; } hold.Hold(Sphere, true, false, "the sphere (left palm)", RuneSizes.SphereR); }
            tik.Ease = 1.1f; tik.RightPos = P7 + Vector3.up * 1.5f + f * 0.45f + r * 0.2f; tik.RightW = 1f;   // QF46 (7): her hand leaves the sphere at an ordinary speed
            yield return Say("CAT_09", 9, 9);                     // And a tree. Out in a field. Leaning over, with a low branch like this.
            var pose = Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null; if (pose != null) pose.EarToward = P7;
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, Vector3.right, 2.2f, 0.8f, 0.8f, 40f, 0.3f);
            yield return Say("CAT_09", 10, 12);                   // I know that place. / It's still here? / Come with me.
            if (pose != null) pose.EarToward = null;
            // QF71 (3): QF73: she puts the sphere away in her pocket beside the others (the look inside)
            LogHold("CAT_09 the sphere, left palm", hold);
            RuneSizes.Report("Cattalus", size0, size1, RuneSizes.Measure(Sphere));   // QF50 (9): put away as it is
            // QF75 (3): her hand comes back from tracing the tree to the sphere first (the pocketing used to start with it still up in the air)
            if (Sphere != null) { tik.Ease = 0.6f; tik.RightPos = Sphere.position + r * (RuneSizes.SphereR + 0.05f); yield return Wait(0.8f); } else tik.RightW = 0f;
            if (Sphere != null) yield return Satchel.Of(Seven.gameObject).Stow(Sphere, 6, Cam, "c44_satchel");
            hold.Release("CAT_09 the sphere put away"); tik.ReleaseAll("CAT_09 the sphere put away");
            if (Sphere != null) Sphere.gameObject.SetActive(false);
            if (Trophy != null) Trophy.gameObject.SetActive(false);
            bool first = CattalusState.AwardRecord();
            RuneTake.Note("Cattalus", true, true, true); _runeHere = true;          // QF45 (9): the sphere, held in both hands and put away (QF28)
            Log($"the Cattalus record + its sphere: awarded {(first ? "now (first time)" : "ALREADY - no second award")} (awards {CattalusState.RecordAwards}, must be 1)");
            Complete("CAT_09");
            yield return Cutscene(false);
        }
        /// <summary>QF28 (5): the hold measured now (each hand: the deepest finger point vs the surface, the wrist bend).</summary>
        void LogHold(string what, HoldPose h)
        {
            var an = Seven.GetComponentInChildren<Animator>(); if (an == null || Sphere == null) return;
            var s = new HandHold.Surface(Sphere, RuneSizes.SphereR);
            foreach (var right in new[] { false, true }) { if (right ? !h.Right : !h.Left) continue; var rep = HandHold.Measure(an, right, s); Log($"HOLD (QF28 5) {what}, {(right ? "right" : "left")} hand: deepest finger point {rep.Deepest * 1000f:0.0} mm ({rep.Where}), fingertips touching {rep.Touching} of 5, wrist bend {rep.Wrist:0} deg - {(rep.Deepest >= HandHold.InsideMax && rep.Wrist <= HandHold.WristMax ? "ok" : "FAIL")}"); }
        }
        UnityEngine.Video.VideoPlayer _vp; RenderTexture _vpRT;
        /// <summary>Vision 7: Art/Video/vision_07_cattalus.mp4 (12 s) with the in-engine insert of the dodecahedron's mark on the box
        /// cut in around 4-5 s (a close-up matching the box), a soft shimmer and breeze, no music.</summary>
        IEnumerator Vision7Play()
        {
            AudioKit.Play("vision_whoosh", null, 0.9f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx); if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0.3f, 1.5f));
            var breeze = AudioKit.Loop("cat_meadow_breeze", null, null, 0f, AudioKit.Bus.Ambience); if (breeze != null) StartCoroutine(AudioKit.Fade(breeze, 0.25f, 2f));
            yield return UI.Fade(1f, 0.9f, 1f);
            bool video = false;
            if (Vision7 != null && !DemoBoot.NoVideo)
            {
                var vgo = new GameObject("Vision7Video"); _vp = vgo.AddComponent<UnityEngine.Video.VideoPlayer>();
                _vp.playOnAwake = false; _vp.isLooping = false; _vp.clip = Vision7; _vp.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                _vpRT = new RenderTexture((int)Vision7.width, (int)Vision7.height, 0); _vp.targetTexture = _vpRT;
                _vp.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; _vp.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                _vp.Prepare(); for (float t = 0f; t < 3f && !_vp.isPrepared; t += Time.deltaTime) yield return null;
                video = _vp.isPrepared;
            }
            float aspect = Vision7 != null ? Vision7.width / (float)Mathf.Max(1u, Vision7.height) : 16f / 9f;
            float len = video ? (float)Vision7.length : 10f;
            Texture still = null;
            if (video) { _vp.time = 0; _vp.Play(); for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(_vpRT, aspect, t / 0.7f); yield return null; } UI.SetVideo(_vpRT, aspect, 1f); }
            else { still = Resources.Load<Texture2D>("Cattalus/vision_07_still"); if (still != null) for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(still, still.width / (float)still.height, t / 0.7f); yield return null; } }
            Log($"vision 7: {(video ? $"video {Vision7.name} ({Vision7.length:0.0}s)" : "VIDEO NOT AVAILABLE - the still")} full-screen; the insert of the mark on the box at ~4.2 s; shimmer + breeze, no music");
            bool shot = false, insert = false;
            for (float vt0 = Time.time; Time.time - vt0 < len - 0.12f && (!video || _vp.isPlaying || Time.time - vt0 < 1f);)
            {
                float e = Time.time - vt0;
                if (!shot && e > 2.5f) { shot = true; yield return Shot(video ? "c41_vision_7_video_frame" : "c41_vision_7_still"); }
                if (!insert && e > 4.2f && VisionInsert != null)
                {
                    insert = true;
                    // the readable insert: the dodecahedron's mark on the box (in-engine, a close-up matching the box), ~1 s
                    if (_vp != null) _vp.Pause();
                    UI.SetVideo(null, aspect, 0f);
                    var cam = Cam.GetComponent<Camera>();
                    var was = (Cam.transform.position, Cam.transform.rotation, cam.fieldOfView);
                    VisionInsert.gameObject.SetActive(true);
                    var face = VisionInsert.Find("Mark") != null ? VisionInsert.Find("Mark") : VisionInsert;
                    Shoot(face.position - face.forward * 1.1f + Vector3.right * 0.35f + Vector3.up * 0.3f, face.position + Vector3.down * 0.08f, 30f, 0.01f);   // QF26 (2): the mark's side (a Quad faces -z; +z looked through the box), the box and its setting round it
                    // QF26 (2): the vision's white fade is still up under the video - lift it for the insert (0.18.0 showed 1.1 s of
                    // pure white here instead of the mark), put it back for the rest of the clip
                    float fadeWas = UI.FadeAlpha; UI.SetFade(0f, 1f);
                    ImageGate.Expect(face, "the dodecahedron's mark on the box");
                    yield return null; yield return Shot("c42_vision_insert_the_dodecahedrons_mark_on_the_box");
                    for (float t = 0f; t < 1.1f; t += Time.deltaTime) yield return null;
                    UI.SetFade(fadeWas, 1f);
                    VisionInsert.gameObject.SetActive(false);
                    Log("vision 7: the in-engine insert - the Moon dodecahedron's mark on the open box (1.1 s)");
                    if (_vp != null) { _vp.Play(); UI.SetVideo(_vpRT, aspect, 1f); } else if (still != null) UI.SetVideo(still, still.width / (float)still.height, 1f);
                }
                if (e > 0.8f && SkipButton()) break;
                yield return null;
            }
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0f, 1.0f, true));
            if (breeze != null) StartCoroutine(AudioKit.Fade(breeze, 0f, 1.5f, true));
            yield return VideoHandoff.Cover("vision 7 (Cattalus)", UI, 1f, 0.35f);      // QF46 (15): the white stays up; VisionTouch.Back places the return shot under it, then lifts it
            if (_vp != null) { _vp.Stop(); Destroy(_vp.gameObject); }
        }

        // ------------------------------------------------------------------------------------------ CAT_10: the field
        IEnumerator TheField()
        {
            // follow Panther to the meadow (on foot): he leads, waits when she falls behind
            Objective("Follow Panther");
            // QF46 (12): out of the quiet corner round the west end of its screen first
            var way = new List<Vector3>(); if (P7.z < L.QuietCorner.z + 3.5f && Mathf.Abs(P7.x - L.QuietCorner.x) < 7f) way.AddRange(L.QuietWayOut); way.AddRange(L.WalkToMeadow);
            RouteClear("from the quiet corner to the meadow", P7, way);
            if (Cat != null) { Cat.gameObject.SetActive(true); Cat.transform.localScale = Vector3.one; Cat.Lead(new List<Vector3>(way), 6f); }
            if (Race != null) CattalusCourse.Around(-1);
            yield return GuideWalk(way.ToArray(), "following Panther to the meadow", 3f);
            _noVocals = true; QuietTime.Begin("the meadow");       // QF46 (13): the meadow; QF48 (21): the whole of it, until the berth
            yield return Cutscene(true);
            Objective(null);                                       // she is there (it was still up in the first shot after the clip)
            bool video = MeadowClips != null && MeadowClips.Length > 0 && MeadowClips[0] != null && !DemoBoot.NoVideo;
            if (!video) MusicSystem.Play("cattalus_meadow", 3f);   // QF27: with the video, the meadow track starts WITH the clip
            if (_amb != null) StartCoroutine(AudioKit.Fade(_amb, 0f, 2f));
            var breeze = AudioKit.Loop("cat_meadow_breeze", null, null, 0f, AudioKit.Bus.Ambience); if (breeze != null) StartCoroutine(AudioKit.Fade(breeze, 0.5f, 2f));
            // the city path opens onto the meadow: the leaning tree, older and larger, the low hills
            Seven.Place(L.TreeView, Flat(L.TreeAt - L.TreeView)); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.TreeView + new Vector3(0.8f, 0f, -0.9f), Flat(L.TreeAt - L.TreeView)); Cat.Hold(L.TreeAt, "sit"); }
            var toTree = Flat(L.TreeAt - L.TreeView).normalized; var side = Vector3.Cross(Vector3.up, toTree);
            Shoot(L.TreeView - toTree * 3.4f + side * 1.2f + Vector3.up * 1.7f, L.TreeAt + Vector3.up * 6f, 50f, 0.01f);
            yield return Wait(1.6f);
            yield return Shot("c50_the_meadow_the_leaning_tree");
            yield return DialogueFraming.Over("the leaning tree she recognizes (QF24 7)", Say("CAT_10", 1, 1));   // That's it.
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, side, 2.4f, 0.9f, 0.8f, 42f, 0.4f);
            yield return Say("CAT_10", 2, 3);                     // I used to come here often. / I can see why.
            Complete("CAT_10a");
            // QF27: Dan's edited clip (Art/Video/cattalus_meadow.mp4); the in-engine stand-in only if it is missing / -novideo
            Log($"CAT_10 cinematic: {(video ? "Dan's meadow clip (78.8 s), the lines and sounds timed to it" : "the in-engine stand-in (no clip)")}");
            if (video) yield return MeadowVideo(); else yield return MeadowInEngine();
            if (breeze != null) StartCoroutine(AudioKit.Fade(breeze, 0f, 3f, true));
            if (!video) MusicSystem.Stop(3.5f);                   // (with the video the track has already faded over the clip's last 6 s)
            if (!video) yield return UI.Fade(1f, 2.2f);           // (the clip has faded to black itself, the berth staged under it)
            Complete("CAT_10");                                    // QF46 (15): no hand-back here - the next scene follows at once (control under the black put the follow camera back)
        }
        bool _berthStaged;
        /// <summary>QF46 (15): CAT_11's first shot, placed while the picture is covered: everyone at the berth, the two-shot.</summary>
        void StageBerth()
        {
            _berthStaged = true;
            if (Cat != null) { Cat.transform.localScale = Vector3.one; Cat.gameObject.SetActive(true); }
            Bike.gameObject.SetActive(true); if (Riding) Bike.Dismount(true); Bike.Place(L.BikePad, 90f);
            Seven.Place(L.SaucerAt + new Vector3(-2.4f, 0f, 2.2f), Vector3.right); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.SaucerAt + new Vector3(-1.4f, 0f, 2.4f), Vector3.left); Cat.Hold(P7, "sit"); }
            if (_objective != null) Objective(null);
            // both of them whole, feet to crown (the two-shot cut 7 off at the eyes)
            FullTwoShot(P7, 1.72f, Cat != null ? Cat.transform.position : P7 + Vector3.right, 0.45f, new Vector3(0.35f, 0f, 1f), 3.7f);
        }

        // QF27: what is on screen when (Dan's clip, 78.8 s): 0-13 she stands by the leaning tree, small Panther chases a seedhead,
        // 13-17 he bounds off; 18-23 the giant Panther walks in; 24-35 her hand on his face; 36-58 they walk away side by side through
        // the grass; 59-65 he lies down, she sits against him; 66-79 the final hold, her head on his fur, his lowered to hers.
        // Each line on its action; 7's lines where her face is small, turned away or hidden; CAT_10_16-18 over the final hold.
        float _meadowT = -1f;
        static readonly (float t, string what)[] MeadowCues =
        {
            (1.5f, "line:CAT_10_04"), (2.2f, "sfx:grass_rustle:0.35"), (4.0f, "line:CAT_10_05"), (5.8f, "line:CAT_10_06"),
            (8.5f, "sfx:paw_1:0.3"), (10.0f, "sfx:grass_rustle:0.4"), (13.4f, "sfx:grass_run:0.55"), (16.5f, "shot:small_panther_bounds_off"),
            (19.2f, "sfx:land_hard:0.28"), (20.0f, "line:CAT_10_07"), (21.3f, "sfx:land_hard:0.3"), (22.6f, "line:CAT_10_08"),
            (24.4f, "sfx:giant_purr:0.45"), (25.4f, "line:CAT_10_09"), (27.4f, "line:CAT_10_10"), (30.0f, "line:CAT_10_11"),
            // QF46 (14): the play-bow. He steps back from her hand at 33.0-34.0 s and drops into the crouch at 34.5-35.5; she turns away at
            // 36.0-36.5, walks on, and runs from 39.5 (to ~48). 12 is over at 34.3; "Race you to the tree." on the crouch (34.5-36.0); her
            // answer as she turns (36.15: the words end at 38.9, its laugh at 40.3 - she is running). Until QF46 her "Oh, really?"
            // came at 44.0, 8-9 s after the crouch and in the middle of the run, with nothing said before it.
            (32.4f, "line:CAT_10_12"), (34.5f, "line:CAT_10_12b"), (35.2f, "shot:q46_14_the_crouch"), (36.15f, "line:CAT_10_13"), (37.6f, "shot:q46_14_she_turns_away_to_run"),
            (39.4f, "sfx:grass_run:0.7"), (41.0f, "shot:side_by_side_through_the_grass"), (41.6f, "react:seven:laugh_soft"), (43.0f, "react:cat:chuckle"), (46.0f, "sfx:grass_run:0.6"),
            (52.0f, "sfx:grass_run:0.5"), (57.2f, "react:seven:sigh"), (60.5f, "sfx:grass_rustle:0.5"), (62.0f, "sfx:land_soft:0.4"),
            (63.0f, "purr"), (64.5f, "react:seven:sigh"), (66.0f, "line:CAT_10_14"), (68.5f, "line:CAT_10_15"),
            (71.0f, "line:CAT_10_16"), (73.8f, "line:CAT_10_17"), (75.8f, "line:CAT_10_18"),
        };
        /// <summary>QF27: the meadow as Dan's one clip; the meadow track from its first frame, faded out over its last 6 s.</summary>
        IEnumerator MeadowVideo()
        {
            var clip = MeadowClips[0];
            yield return UI.Fade(1f, 0.8f);
            DialogueFraming.VoiceOver = "the meadow cinematic (video)";
            Reactions.Suppress = true;       // the laughter / breathing are placed on the picture
            var go = new GameObject("MeadowVideo"); var vp = go.AddComponent<UnityEngine.Video.VideoPlayer>();
            vp.playOnAwake = false; vp.clip = clip; vp.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture; vp.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; vp.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
            var rt = new RenderTexture((int)clip.width, (int)clip.height, 0); vp.targetTexture = rt;
            vp.Prepare(); for (float w = 0f; w < 4f && !vp.isPrepared; w += Time.deltaTime) yield return null;
            float len = (float)clip.length;
            MusicSystem.Play("cattalus_meadow", 0.4f);                         // from the start of the clip
            vp.Play(); UI.SetVideo(rt, clip.width / (float)clip.height, 1f);
            StartCoroutine(UI.Fade(0f, 1.0f));
            AudioSource purr = null; bool fading = false; int ci = 0; float t0 = Time.time, drift = 0f; int lines = 0;
            Log($"MEADOW VIDEO (QF27): {len:0.0} s, {MeadowCues.Length} cues, the meadow track from the first frame");
            while (true)
            {
                float t = vp.isPlaying ? (float)vp.time : Time.time - t0; _meadowT = t;
                while (ci < MeadowCues.Length && t >= MeadowCues[ci].t)
                {
                    var (ct, what) = MeadowCues[ci++]; var part = what.Split(':');
                    if (part[0] == "line") { lines++; StartCoroutine(SayIds(part[1])); StartCoroutine(MeadowShot($"c5_meadow_video_frame_{part[1]}", 0.6f)); drift = Mathf.Max(drift, t - ct); Log($"meadow cue {ct:0.0} s: {part[1]} at {t:0.00} s of the clip"); }
                    else if (part[0] == "sfx") AudioKit.Play(part[1], null, float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture), 0.03f, AudioKit.Bus.Sfx);
                    else if (part[0] == "react") MeadowReaction(part[1], part[2]);
                    else if (part[0] == "purr") { purr = Purr.Loop(Seven.transform, 0.8f); }
                    else if (part[0] == "shot") StartCoroutine(MeadowShot($"c5_meadow_video_frame_{part[1]}", 0f));
                }
                if (!fading && t >= len - 6f) { fading = true; MusicSystem.Stop(6f); Log($"meadow track fading out over the clip's last 6 s (from {t:0.0} s)"); }
                if (t >= len - 0.05f || (!vp.isPlaying && Time.time - t0 > len + 1f)) break;
                yield return null;
            }
            _meadowT = -1f;
            Log($"MEADOW VIDEO (QF27): {lines} lines placed on the picture (latest start {drift * 1000f:0} ms after its cue), the music faded over the last 6 s");
            while (Dlg.Busy) yield return null;
            if (purr != null) StartCoroutine(AudioKit.Fade(purr, 0f, 2f, true));
            Reactions.Suppress = false;
            DialogueFraming.VoiceOver = null;
            // QF46 (15): the gap was here - the video was hidden with nothing under it, and the 2.2 s fade to black started after that, over
            // the two-shot from before the clip. Now black goes up UNDER the clip's last frame, the next scene (the berth) is staged and framed
            // there, and the clip itself fades to black.
            vp.Pause();
            yield return VideoHandoff.Cover("the meadow (CAT_10)", UI, 0f, 1.6f, StageBerth);
            vp.Stop(); Destroy(go); rt.Release();
        }
        IEnumerator MeadowShot(string name, float after) { for (float w = 0f; w < after; w += Time.deltaTime) yield return null; yield return Shot(name); }
        void MeadowReaction(string who, string kind)
        {
            var c = Reactions.Pick(who, kind, out _); if (c == null) return;
            var go = new GameObject("MeadowReaction_" + who + "_" + kind); var a = go.AddComponent<AudioSource>(); a.spatialBlend = 0f; a.clip = c; a.volume = 0.8f * AudioKit.Gain(AudioKit.Bus.Voice); a.Play();
            Destroy(go, c.length + 0.2f); Log($"meadow reaction: {who} {kind}");
        }

        /// <summary>The TEMPORARY in-engine version of the six segments (until Dan's clips are in): giant Panther = his model scaled
        /// up so his shoulder stands above her head; the transformation hidden behind the grassy rise.</summary>
        IEnumerator MeadowInEngine()
        {
            var cat = Cat; if (cat == null) yield break;
            var pose = cat.GetComponent<CatPoseOverlay>();
            var tree = L.TreeAt; var walkIn = L.TreeView + new Vector3(-6f, 0f, 2f);
            var rise = L.TreeView + new Vector3(-30f, 0f, 14f);                                      // the grassy rise
            float giant = 7.2f;                                                                    // shoulder 0.25 m x 7.2 = 1.8 m (above her head)
            // ---- 1: room to run (wide); a seedhead drifts past his nose, his eyes follow it
            Seven.Place(walkIn, Flat(rise - walkIn)); cat.Place(walkIn + new Vector3(0.7f, 0f, -0.8f), Flat(rise - walkIn)); cat.transform.localScale = Vector3.one;
            var seed = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(seed.GetComponent<Collider>()); seed.transform.localScale = Vector3.one * 0.04f; seed.GetComponent<Renderer>().sharedMaterial = Markers.Additive(1.5f);
            StartCoroutine(WalkSeven(walkIn + Flat(rise - walkIn).normalized * 5f, 8f));
            cat.GoTo(walkIn + Flat(rise - walkIn).normalized * 5f + new Vector3(0.8f, 0f, -0.8f), 0.9f, rise);
            Shoot(walkIn + new Vector3(4f, 2.6f, -9f), walkIn + Flat(rise - walkIn).normalized * 3f + Vector3.up * 0.8f, 46f, 0.01f);
            for (float t = 0f; t < 3f; t += Time.deltaTime) { var np = cat.transform.position + Vector3.up * 0.32f + cat.transform.forward * 0.25f; seed.transform.position = np + new Vector3(Mathf.Sin(t * 1.3f) * 0.4f, 0.15f + Mathf.Sin(t * 2.1f) * 0.08f, 0.2f); if (pose != null) pose.LookAt = seed.transform.position; yield return null; }
            yield return Shot("c51_meadow_seg1_room_to_run_a_seedhead_past_his_nose");
            yield return Say("CAT_10", 4, 6);                     // Go on. Nobody's watching. / You are. / I'll be discreet.
            // he springs after it; she jogs a few steps alongside
            Destroy(seed); if (pose != null) pose.LookAt = null;
            Seven.ScriptRun = true; StartCoroutine(WalkSeven(rise + new Vector3(4f, 0f, -3f), 6f));
            cat.TrotSpeed = 3.2f; cat.GoTo(rise, 3.2f, rise + Vector3.forward);
            Shoot(walkIn + new Vector3(-2f, 2f, -10f), (walkIn + rise) * 0.5f, 48f, 0.8f);
            for (float t = 0f; t < 3.4f; t += Time.deltaTime) yield return null;
            Seven.ScriptRun = false;
            // ---- 2: his greatest form (wide enough to show their scale together)
            cat.gameObject.SetActive(false);                                                       // he is behind the rise
            var herAt = rise + new Vector3(6f, 0f, -5f); Seven.Place(herAt, Flat(rise - herAt)); Seven.Lock(true);
            Shoot(herAt + new Vector3(4f, 2.2f, -12f), (herAt + rise) * 0.5f + Vector3.up * 1.5f, 48f, 0.01f);
            yield return Wait(1.0f);
            cat.transform.localScale = Vector3.one * giant; cat.Place(rise + new Vector3(-3f, 0f, 3f), Flat(herAt - rise)); cat.gameObject.SetActive(true); cat.StrollSpeed = 1.3f;
            AudioKit.Play("giant_purr", rise, 0.5f);
            cat.GoTo(herAt + Flat(rise - herAt).normalized * 3.2f, 1.3f, HerHead());
            for (float t = 0f; t < 2.8f; t += Time.deltaTime) yield return null;
            yield return Shot("c52_meadow_seg2_his_greatest_form_his_shoulder_above_her_head");
            Log($"CAT_10 seg 2: giant Panther x{giant:0.0} - shoulder {0.25f * giant:0.00} m vs her head {HerHead().y - P7.y:0.00} m");
            yield return Say("CAT_10", 7, 8);                     // Oh! / You have been holding out on me.
            TwoShot((P7 + cat.transform.position) * 0.5f, Vector3.Cross(Vector3.up, Flat(cat.transform.position - P7).normalized), 7.5f, 1.4f, 1.6f, 46f, 0.5f);
            yield return Say("CAT_10", 9, 12);                    // There's more room here. / I'm still not getting you a bigger bowl. / We could discuss a trough. / Ha! No.
            // ---- 3: an invitation - he lowers his head, her palm on his cheek, both hands; he steps back into a playful crouch
            if (pose != null) { pose.Eat = 0.6f; pose.EatGain = 0.5f; }
            var tik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
            yield return Wait(0.8f);
            var cheek = pose != null ? pose.Eyes + Vector3.down * 0.25f : cat.transform.position + Vector3.up * 1.4f;
            var toCat = Flat(cheek - P7).normalized; var cside = Vector3.Cross(Vector3.up, toCat);
            tik.enabled = true; tik.Ease = 2.4f; tik.RightPos = cheek - toCat * 0.18f + cside * 0.12f; tik.RightW = 1f; tik.RightPalmN = toCat; tik.RightPalmW = 1f; tik.LookPos = cheek; tik.LookW = 0.8f;
            var fpm = FurPalm.On(Seven.gameObject); fpm.Set(true, cat.transform, "CAT_10 her palm on his cheek", 1f);   // P2 (8): on his fur, not 18 cm short of it
            Shoot(P7 + cside * 2.2f + toCat * 0.4f + Vector3.up * 1.5f, (HerHead() + cheek) * 0.5f, 40f, 0.01f);
            yield return Wait(1.2f);
            yield return Shot("c53_meadow_seg3_her_palm_against_his_cheek");
            fpm.Set(false, cat.transform, "CAT_10 both palms on his cheeks", 1f);
            tik.LeftPos = cheek - toCat * 0.18f - cside * 0.12f; tik.LeftW = 1f; tik.LeftPalmN = toCat; tik.LeftPalmW = 1f;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { tik.RightPos = cheek - toCat * 0.18f + cside * (0.12f + Mathf.Sin(t * 6f) * 0.05f); yield return null; }
            tik.ReleaseAll("CAT_10 seg 3"); fpm.Off();
            if (pose != null) pose.Eat = 0f;
            cat.Scripted("stretch");                                                                // a playful crouch
            yield return SayIds("CAT_10_12b", "CAT_10_13");      // Race you to the tree. / Oh, really? You're on!
            // ---- 4: running together (broad side-on), laughter, heavy soft footfalls, grass
            AudioKit.Play("grass_run", P7, 0.9f);
            var runTo = tree + new Vector3(10f, 0f, -12f);
            Seven.Lock(false); Seven.ScriptRun = true; StartCoroutine(WalkSeven(runTo, 9f));
            cat.TrotSpeed = 5.2f; cat.Follow();
            for (float t = 0f; t < 6.5f; t += Time.deltaTime)
            {
                var mid = (P7 + cat.transform.position) * 0.5f; var dir = Flat(runTo - P7).normalized; var sd = Vector3.Cross(Vector3.up, dir);
                Cam.Shot(mid + sd * 13f + Vector3.up * 2.4f, mid + Vector3.up * 1.2f, 0.6f, false, 46f);
                if (t > 3f && t - Time.deltaTime <= 3f) yield return Shot("c54_meadow_seg4_running_together_side_on");
                yield return null;
            }
            Seven.ScriptRun = false; Seven.Lock(true);
            // ---- 5: slowing down at the tree; he lowers himself onto his belly; she sits beside him, a hand on his shoulder
            var lie = tree + new Vector3(2f, 0f, -9f);
            cat.Place(lie, Vector3.left); cat.Scripted("lie_down");
            StartCoroutine(HoldDown(cat));                                             // he stays down (the clip loops)
            var sitAt = lie + new Vector3(0.2f, 0f, -2.4f);
            Seven.Place(sitAt, Vector3.left); SevenRestPose.On(Seven.gameObject, SevenRestPose.Kind.SitFloor); Seven.Lock(true);
            var purr = Purr.Loop(cat.transform, 0.9f);
            Shoot(sitAt + new Vector3(-1.5f, 1.2f, -5.6f), (sitAt + lie) * 0.5f + Vector3.up * 1.1f, 44f, 0.01f);
            yield return Wait(1.2f);
            yield return Shot("c55_meadow_seg5_he_lies_down_she_sits_beside_him");
            yield return Say("CAT_10", 14, 15);                   // Mm… I needed that. / So did I.
            // ---- 6: the image we remember - low three-quarter view; her head against his fur, a hand on his foreleg, eyes closed
            var cf = Flat(cat.transform.forward).normalized; var cr = Vector3.Cross(Vector3.up, cf); float gs = cat.transform.localScale.x;
            var seat = cat.transform.position + cf * 0.12f * gs - cr * (0.13f * gs + 0.35f);             // against his shoulder, on the side toward the camera
            Seven.Place(seat, -cr); SevenRestPose.On(Seven.gameObject, SevenRestPose.Kind.SitFloor);
            var shoulder = seat + Vector3.up * 0.9f;
            if (pose != null) { pose.Eat = 0.35f; pose.EatGain = 0.6f; pose.LookAt = HerHead(); pose.TailToward = P7 + Vector3.left * 2f; }
            var lowCam = P7 - cr * 3.8f + cf * 1.6f + Vector3.up * 0.55f;
            Shoot(lowCam, (P7 + shoulder) * 0.5f + Vector3.up * 0.4f, 46f, 0.01f);
            yield return Wait(2.0f);
            yield return Shot("c56_meadow_seg6_the_image_we_remember");
            yield return Say("CAT_10", 16, 18);                   // When we're finished, can we come back? / I'd like that. / Good.
            yield return Wait(3.0f);                             // hold the image: only breathing, an ear, the breeze
            if (purr != null) StartCoroutine(AudioKit.Fade(purr, 0f, 3f, true));
            SevenRestPose.On(Seven.gameObject, SevenRestPose.Kind.None);
            if (pose != null) { pose.Eat = 0f; pose.LookAt = null; pose.TailToward = null; }
        }

        // ------------------------------------------------------------------------------------------ CAT_11: travel size; the beam home
        IEnumerator TravelSize()
        {
            // back at the berth (a cut at dusk): Panther has returned to his small form; the bike was brought back
            Checkpoint(L.CpHome);
            yield return Cutscene(true);
            if (!_berthStaged) StageBerth();                       // (after the meadow clip it is already there, staged under it)
            MusicSystem.Play("cattalus_city", 2f);
            _noVocals = false;
            QuietTime.End("the meadow");
            yield return VideoHandoff.Reveal("CAT_11 at the berth", UI, 1.4f, 0f);      // QF46 (15): framed first, then the picture (it faded in on the old camera)
            if (Shots) { ImageGate.Expect(Seven.transform, "7 and Panther at the berth: the first picture after the meadow clip", 0f, "q46_15"); yield return Shot("q46_15_the_first_shot_after_the_meadow_clip"); }
            yield return Wait(0.6f);
            yield return Shot("c60_back_at_the_berth_travel_size");
            yield return Say("CAT_11", 1, 3);                     // Back to travel size? / Your lap has limitations. / Heh. Come on.
            RuneTake.Exit("Cattalus", CattalusState.RecordAwarded, _runeHere, _runeHere ? Sphere : null);
            yield return HoldBikeIn();
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            yield return WalkSeven(L.SaucerAt, 6f);
            Seven.Lock(true); Seven.BeginFloat();
            if (Cat != null) { Cat.Place(L.SaucerAt + new Vector3(0.7f, 0f, 0.2f), Vector3.forward); Cat.Floating(); }
            bool s = false;
            Shoot(L.SaucerAt + new Vector3(14f, 4f, 12f), L.SaucerAt + new Vector3(0f, 2.5f, 0f), 50f, 0.01f);
            if (SaucerBeam != null) yield return SaucerBeam.Rise(Seven.transform, 3.8f, 40f, t => { if (Cat != null) Cat.transform.position = Seven.transform.position + new Vector3(0.7f, 0.2f, 0.2f); if (!s && t > 0.45f) { s = true; StartCoroutine(Shot("c61_she_and_panther_board_in_the_beam")); } });
            if (SaucerBeam != null) yield return SaucerBeam.Open(false);
            Complete("CAT_11");
            Log(CatVocals.Summary());                              // QF46 (13)
            yield return UI.Fade(1f, 0.6f);
            ChapterDone = true;
            Log("Cattalus (CAT_02-CAT_11 in the Cattalus scene) done - aboard: CAT_12 at the pilot's chair");
            CattalusState.HomeAboard = true; Chapter1State.Aboard = true;
            SceneManager.LoadScene("Saucer");
        }

        // ------------------------------------------------------------------------------------------ the vignettes (CAT_02, ambient)
        /// <summary>The seven city jokes, looping where the player walks past them - no prompts, no text (shown, not captioned).</summary>
        IEnumerator Vignettes()
        {
            var cats = VignetteCats; var props = VignetteProps;
            if (cats == null || cats.Length < 9) yield break;
            CatFolk C(int i) => i < cats.Length ? cats[i] : null; Transform P(int i) => props != null && i < props.Length ? props[i] : null;
            StartCoroutine(Loop(() => MansionBox(C(0)))); StartCoroutine(Loop(() => Trickle(C(1)))); StartCoroutine(Loop(() => Carton(C(2), C(3), P(0))));
            StartCoroutine(Loop(() => SunBench(C(4), C(5), C(6)))); StartCoroutine(Loop(() => Ledge(C(7)))); StartCoroutine(Loop(() => Meeting(C(8), P(1))));
            if (cats.Length > 9) StartCoroutine(Loop(() => Counter(C(9), P(2))));
            // the citizens: the meeting sits; the others stroll the avenue or occupy the sunlit patches
            if (Citizens != null) for (int i = 3; i < Citizens.Length; i++)
            {
                var c = Citizens[i]; if (c == null) continue;
                if (i % 2 == 1 && (i / 2) < L.SunPatches.Length) { c.Place(L.SunPatches[i / 2], Quaternion.Euler(0f, i * 53f, 0f) * Vector3.forward); c.Play(i % 4 == 1 ? "lie_down" : "sleep"); }
                else { float x = (i % 4 == 0 ? -1f : 1f) * (5f + i * 0.6f); c.Place(new Vector3(x, 0f, 34f + i * 4f), Vector3.forward); c.Path(new List<Vector3> { new Vector3(x, 0f, 112f), new Vector3(-x * 0.8f, 0f, 112f), new Vector3(-x * 0.8f, 0f, 34f), new Vector3(x, 0f, 34f) }, 0.5f + (i % 3) * 0.1f, "idle", true); }
            }
            Log("VIGNETTES (CAT_02): 7 ambient loops - the mansion's tiny box, the fountain trickle, the carton, the sunny bench, the narrow ledge, the meeting and the ornament, the counter push");
            yield break;
        }
        IEnumerator Loop(System.Func<IEnumerator> f) { while (true) { yield return f(); yield return null; } }
        /// <summary>The meadow: once he has lowered himself onto his belly, the pose holds (the lie-down clip would stand him up again).</summary>
        IEnumerator HoldDown(ChapterCat cat) { for (float t = 0f; t < 3.6f; t += Time.deltaTime) yield return null; if (cat != null && cat.Anim != null && cat.Current == ChapterCat.Mode.Scripted) cat.Anim.speed = 0f; while (cat != null && cat.Current == ChapterCat.Mode.Scripted && cat.transform.localScale.x > 2f) yield return null; if (cat != null && cat.Anim != null) cat.Anim.speed = 1f; }
        IEnumerator MansionBox(CatFolk c) { if (c == null) yield break; c.Play("sleep"); yield return Wait(14f); c.Play("wash"); yield return Wait(4f); }
        IEnumerator Trickle(CatFolk c) { if (c == null) yield break; c.Pose.Eat = 0.9f; c.Pose.Chewing = true; c.Play("idle"); yield return Wait(6f); c.Pose.Eat = 0f; c.Pose.Chewing = false; c.Pose.LookAt = L.FountainAt + Vector3.up * 2.6f; yield return Wait(2.5f); c.Pose.LookAt = null; }
        IEnumerator Carton(CatFolk courier, CatFolk sitter, Transform carton)
        {
            if (courier == null || sitter == null || carton == null) yield break;
            var home = L.Vignettes[2].at; var a = home + new Vector3(-4f, 0f, -3f);
            carton.gameObject.SetActive(false); courier.Place(a, Vector3.right); sitter.Place(home + new Vector3(3.2f, 0f, 1.2f), Vector3.left); sitter.Play("sit");
            yield return courier.WalkTo(home + new Vector3(-0.8f, 0f, 0f), 0.5f);
            carton.gameObject.SetActive(true); carton.position = home; AudioKit.Play("cardboard_rustle", home, 0.4f, 0.05f, AudioKit.Bus.Sfx, 18f);
            courier.WalkTo(a, 0.5f);
            yield return sitter.WalkTo(home + new Vector3(0.6f, 0f, 0f), 0.6f);
            yield return sitter.Hop(home + Vector3.up * 0.12f, 0.5f, 0.3f); sitter.Play("sit");
            yield return Wait(8f);
            yield return sitter.Hop(home + new Vector3(3.2f, 0f, 1.2f), 0.6f, 0.3f); sitter.Play("sit");
            yield return Wait(2f);
        }
        IEnumerator SunBench(CatFolk a, CatFolk b, CatFolk c)
        {
            if (a == null || b == null || c == null) yield break;
            var spot = L.Vignettes[3].at + Vector3.up * 0.5f;
            a.Place(spot + new Vector3(0f, 0f, -0.18f), Vector3.right); a.Play("lie_down"); b.Place(spot + new Vector3(0.1f, 0f, 0.2f), Vector3.left); b.Play("sleep"); c.Place(spot + new Vector3(-0.2f, 0f, 0.05f), Vector3.forward); c.Play("sit");
            yield return Wait(12f); c.Play("wash"); yield return Wait(3f);
        }
        IEnumerator Ledge(CatFolk c)
        {
            if (c == null) yield break;
            var a = L.Vignettes[4].at + new Vector3(0f, 0.9f, -8f); var b = L.Vignettes[4].at + new Vector3(0f, 0.9f, 8f);
            c.Place(a, Vector3.forward); yield return c.Path(new List<Vector3> { b }, 0.45f, "idle"); yield return Wait(1f);
            c.Place(b, Vector3.back); yield return c.Path(new List<Vector3> { a }, 0.45f, "idle"); yield return Wait(1f);
        }
        IEnumerator Meeting(CatFolk chair, Transform ornament)
        {
            if (chair == null) yield break;
            chair.Play("sit"); chair.Pose.LookAt = null; yield return Wait(6f);
            for (float t = 0f; t < 4f; t += Time.deltaTime) { if (ornament != null) { ornament.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f) * 25f); chair.Pose.LookAt = ornament.position + ornament.up * -1.2f; } yield return null; }
            chair.Pose.LookAt = null; yield return Wait(2f);
        }
        IEnumerator Counter(CatFolk c, Transform obj)
        {
            if (c == null || obj == null) yield break;
            var home = obj.localPosition; c.Play("sit"); c.Pose.LookAt = obj.position + Vector3.right * 3f;   // pretending not to watch it
            for (float t = 0f; t < 6f; t += Time.deltaTime) { c.Pose.PawTo = obj.position; c.Pose.PawW = 0.8f; obj.localPosition = home + Vector3.right * Mathf.Min(0.35f, t * 0.06f); yield return null; }
            c.Pose.PawW = 0f; yield return Wait(3f); obj.localPosition = home;
        }

        // ------------------------------------------------------------------------------------------ the bike hold (as the mothership)
        IEnumerator HoldBikeOut(Vector3 settle, float settleYaw)
        {
            if (Hold == null) { Bike.gameObject.SetActive(true); Bike.Place(settle, settleYaw); yield break; }
            var dir = Hold.Dir; var tan = Vector3.Cross(Vector3.up, dir); var mouth = Hold.Mouth;
            float yawOut = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, bottomIn = Hold.transform.position.y + Hold.BottomIn;
            Bike.gameObject.SetActive(true); ShowBike(false);
            Bike.Glide(Hold.Inside, yawOut, bottomIn);
            var camAt = mouth + dir * 6.2f + tan * 2.6f - Vector3.up * 0.3f;
            Shoot(camAt, mouth - Vector3.up * 0.1f, 42f, 0.01f);
            yield return Wait(0.8f);
            yield return Hold.Open(null, s => { if (s > 0.02f) ShowBike(true); });
            ShowBike(true);
            if (Saucer != null) ImageGate.Expect(Saucer, "the saucer's open bike hold");   // QF26 (2)
            yield return Shot("c01b_the_bike_hold_open");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.8f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Bike.Glide(Vector3.Lerp(Hold.Inside, Hold.Outside, u), yawOut, bottomIn);
                Cam.Shot(camAt + dir * 1.5f * u, Bike.transform.position + Vector3.up * (bottomIn - Bike.transform.position.y + 0.4f), 0.8f, false, 42f);
                yield return null;
            }
            StartCoroutine(CloseHoldLater(1.2f));
            float settleBottom = settle.y + Bike.HoverHeight - 0.12f; var outAt = Hold.Outside;
            Shoot((outAt + settle) * 0.5f + Vector3.Cross(Vector3.up, Flat(settle - outAt).normalized) * -7.5f + Vector3.up * 1.6f, (outAt + settle) * 0.5f + Vector3.up * 0.6f, 48f, 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.0f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Bike.Glide(Vector3.Lerp(outAt, settle, u), Mathf.LerpAngle(yawOut, settleYaw, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.2f))), Mathf.Lerp(bottomIn, settleBottom, u * u));
                yield return null;
            }
            Bike.EndGlide(); Bike.Place(settle, settleYaw);
            while (Hold.IsOpen) yield return null;
            Log("the bike came out of the bike hold onto its pad; the hold closed seamlessly (7 and Panther come down in the beam)");
        }
        IEnumerator CloseHoldLater(float s) { yield return Wait(s); yield return Hold.Close(); }
        void ShowBike(bool on)
        {
            foreach (var r in Bike.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var l in Bike.GetComponentsInChildren<Light>(true)) l.enabled = on;
        }
        bool _runeHere;
        IEnumerator HoldBikeIn()
        {
            if (Riding) Bike.DismountTo(P7 + Vector3.left * 2f, Vector3.right);
            yield return BikeExit.IntoHold("Cattalus", Hold, Bike, Cam, ShowBike, "qf45_exit_cat");   // QF45 (9): the one shared exit
        }

        /// <summary>Panther perched on something (a wall, a ledge): placed there and held perched - ChapterCat's Hold would put him
        /// back on the ground.</summary>
        void PerchCat(Vector3 at, Vector3 face) { if (Cat == null) return; Cat.Place(at - face * 0.05f, face); Cat.Hop(at, 0.02f, 0f); }
        /// <summary>A warm close-up of 7's face (three-quarter front, eye level).</summary>
        void HerFaceCloseUp(bool closer = false)
        {
            var h = HerHead();
            var f = Flat(Seven.transform.forward).normalized; var r = Vector3.Cross(Vector3.up, f);
            foreach (var a in new[] { 30f, -30f, 50f, -50f, 10f })
            {
                var d = Quaternion.Euler(0f, a, 0f) * f; var pos = h + d * (closer ? 1.05f : 1.4f) + Vector3.up * 0.02f;
                if (RideProbe.Overlap(pos, 0.2f, null, null, false) || !ChapterCamera.ClearLine(pos, h)) continue;
                Shoot(pos, h - Vector3.up * 0.04f, closer ? 30f : 34f, 0.01f); return;
            }
            Shoot(h + f * 1.4f + r * 0.4f, h, 34f, 0.01f);
        }
    }
}
