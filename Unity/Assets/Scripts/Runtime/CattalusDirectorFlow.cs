using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using L = Seven.CattalusLayout;

namespace Seven
{
    /// <summary>Round 18 — Cattalus: the flow, CAT_02-CAT_06 (the race and CAT_08-CAT_11: CattalusDirectorEnd).</summary>
    public partial class CattalusDirector
    {
        IEnumerator Flow(int cp)
        {
            Restore(cp);
            yield return null; yield return null;
            if (DemoBoot.QF28Holds) { yield return HoldCheck(); yield break; }       // QF28 (5)
            StartCoroutine(Vignettes());
            if (cp <= L.CpCity) { BikeHoldWatch.Begin("cattalus", Hold, Bike, Saucer); yield return Arrive(); yield return City(); Checkpoint(L.CpScreen); }
            else yield return UI.Fade(0f, 1.2f);
            if (CattalusState.Checkpoint <= L.CpScreen) { yield return Catatron(); Checkpoint(L.CpRace); }
            if (CattalusState.Checkpoint <= L.CpRace) { yield return BeforeTheStart(); yield return TheRace(); Checkpoint(L.CpSphere); }
            if (CattalusState.Checkpoint <= L.CpSphere) { yield return FinalMemory(); Checkpoint(L.CpMeadow); }
            if (CattalusState.Checkpoint <= L.CpMeadow) { yield return TheField(); }
            yield return TravelSize();
        }

        /// <summary>Put everything where the checkpoint says (reload, Continue, Scene Select).</summary>
        void Restore(int cp)
        {
            foreach (var z in L.Zones) SetZone(z.Name, z.On);
            SetZone("GateZ", cp > L.CpCity || CattalusState.StepDone("gate"));
            GateTo(cp > L.CpCity || CattalusState.StepDone("gate") ? 1f : 0f);          // QF46 (8)
            bool raced = cp > L.CpRace, won = CattalusState.RaceResult == CattalusState.Result.Won;
            // the prizes: on the display before the race; after it the retreat is Duchess's (she is in it) and the trophy hers
            if (Trophy != null) { Trophy.gameObject.SetActive(cp <= L.CpSphere); if (raced) Trophy.position = L.TrophyLedge; }
            if (Sphere != null) Sphere.gameObject.SetActive(cp <= L.CpSphere);
            if (Duchess != null) { Duchess.gameObject.SetActive(true); Duchess.Gaze = null; if (!raced) { Duchess.Place(L.DuchessWait, Vector3.forward); Duchess.Play("sit"); } }
            if (DuchessRacer != null) { DuchessRacer.gameObject.SetActive(true); DuchessRacer.position = CattalusCourse.StartAt + new Vector3(3.5f, 0.65f, 8f); DuchessRacer.rotation = Quaternion.LookRotation(Vector3.back); }
            // QF46 (10 / 12): the box on its display's platform (it was sunk 20 cm into it) - or on the podium with Duchess in its nest
            if (raced) { DuchessInNest(won); if (Race != null) Race.ParkDuchess(L.PodiumAt + new Vector3(6.4f, 0f, -4.6f), new Vector3(-1f, 0f, 0.35f)); }
            else
            {
                PutDown("the Deluxe Retreat on its display", Retreat, L.RetreatAt, 0.6f, 0.2f, PrizeStands);
                if (Trophy != null && cp <= L.CpRace) SeatContact.Prop("the trophy on its display", Trophy, PrizeStands);
            }
            if (SitCrate != null) SeatContact.Prop("CAT_03 the crate", SitCrate, null);
            if (CatBox != null) SeatContact.Prop("CAT_03 Panther's box", CatBox, null);
            if (Steward != null) { Steward.Place(L.StewardAt, Vector3.back); Steward.Play("sit"); }
            if (Juniper != null) { Juniper.gameObject.SetActive(cp <= L.CpCity); Juniper.Place(L.JuniperMeet + new Vector3(-6f, 0f, 10f), Vector3.back); Juniper.Play("idle"); }
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Ads);          // QF41: the commercials, before and after CAT_04
            // 7, Panther and the bike
            Vector3 at; Vector3 face = Vector3.forward;
            switch (cp)
            {
                case L.CpCity: at = L.SaucerAt + new Vector3(0f, 0f, 2f); break;
                case L.CpScreen: at = new Vector3(0f, 0f, 108f); break;
                case L.CpRace: at = L.DeskView + new Vector3(2f, 0f, -2f); break;
                case L.CpSphere: at = L.PodiumAt + new Vector3(-2f, 0f, -3f); break;
                default: at = L.QuietCorner + new Vector3(0f, 0f, 6f); face = Vector3.left; break;
            }
            if (cp <= L.CpCity) { Bike.gameObject.SetActive(false); Seven.gameObject.SetActive(false); if (Cat != null) Cat.gameObject.SetActive(false); }
            else
            {
                Seven.gameObject.SetActive(true); Seven.Place(at, face);
                Bike.gameObject.SetActive(true); Bike.Place(cp <= L.CpRace ? L.BikeCheck : L.BikeCheck + new Vector3(0f, 0f, -3f), 180f);
                if (Cat != null) { Cat.gameObject.SetActive(true); Cat.Place(at - face * 1.2f + Vector3.right * 0.6f, face); Cat.Follow(); }
            }
            MusicSystem.Play(cp <= L.CpCity ? null : cp >= L.CpMeadow ? "cattalus_meadow" : "cattalus_city", 2.5f);
            FollowCamera(); Cam.SnapBehind();
            Log($"restore: {CattalusState.Summary()} -> at {at}");
        }

        // ------------------------------------------------------------------------------------------ CAT_02: a door problem
        IEnumerator CatSevenDown()
        {
            Shoot(L.SaucerAt + new Vector3(9f, 2.4f, -9f), L.SaucerAt + new Vector3(0f, 2.2f, 0f), 46f, 0.01f);
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            Seven.gameObject.SetActive(true); Seven.Lock(true); Seven.BeginFloat();
            if (Cat != null) { Cat.gameObject.SetActive(true); Cat.Place(L.SaucerAt + new Vector3(0.8f, 1.4f, 0.3f), Vector3.forward); Cat.Floating(); }
            bool s3 = false;
            if (SaucerBeam != null) yield return SaucerBeam.Lower(Seven.transform, 3.4f, Vector3.forward, t => { if (Cat != null) Cat.transform.position = Seven.transform.position + new Vector3(0.8f, -0.2f + 0.4f * (1f - t), 0.3f); if (!s3 && t > 0.5f) { s3 = true; StartCoroutine(Shot("c02_7_and_panther_down_the_beam")); } });
            Seven.EndFloat(); Seven.Place(L.SaucerAt + new Vector3(0f, 0f, 2f), Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.SaucerAt + new Vector3(1.1f, 0f, 2.4f), Vector3.forward); Cat.Follow(); }
            if (SaucerBeam != null) StartCoroutine(SaucerBeam.Open(false));
        }
        IEnumerator Arrive()
        {
            yield return Cutscene(true);
            MusicSystem.Play("cattalus_city", 3f);
            // the saucer is secured at the public berth: the bike lowers out of the bike hold, 7 and Panther come down the beam
            Shoot(new Vector3(18f, 8f, -18f), new Vector3(0f, 2.5f, 6f), 54f, 0.01f);
            StartCoroutine(UI.Fade(0f, 1.6f));
            yield return Wait(1.4f);
            if (Saucer != null) ImageGate.Expect(Saucer, "the saucer at the public berth");   // QF26 (2)
            yield return Shot("c01_the_public_berth");
            // QF69 (18): one order on every world (ArrivalOrder.Run) - 7 and Panther down the beam first, THEN the bike out of the hold
            yield return ArrivalOrder.Run("Cattalus", CatSevenDown(), HoldBikeOut(L.BikePad, 90f));
            // the public gate: a cat waits for the attendant to open it
            yield return Cutscene(false);
            Objective(null);
            yield return GuideWalk(new[] { L.GateAt + new Vector3(-1.6f, 0f, -6f) }, "to the public gate");
            yield return Cutscene(true);
            // QF46 (8): everyone clear of the panel's track, the camera on all three and the gate
            Seven.Place(L.GateAt + new Vector3(-2.1f, 0f, -2.1f), new Vector3(0.6f, 0f, 1f)); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.GateAt + new Vector3(-0.95f, 0f, -1.75f), Vector3.forward); Cat.Hold(L.GateCatAt, "sit"); }
            // low and close beside the waiting cat: he reads, 7 and Panther stand behind him, the panel runs across behind them all
            Shoot(L.GateCatAt + new Vector3(1.75f, 0.62f, -1.45f), L.GateCatAt + new Vector3(-0.95f, 0.72f, 0.25f), 46f, 0.01f);
            yield return Wait(0.8f);
            if (GateCat != null) ImageGate.Expect(GateCat.transform, "the waiting cat at the closed gate", 0f, "c03_");
            yield return Shot("c03_a_cat_waits_at_the_public_gate");
            if (GateCat != null) ImageGate.Expect(GateCat.transform, "7, Panther and the waiting cat, the gate closed", 0f, "q46_08_1");
            yield return Shot("q46_08_1_the_gate_closed_everyone_clear_of_its_track");
            if (Attendant != null) { Attendant.Play("stretch"); yield return Wait(0.8f); }
            yield return GateOpens();
            if (Shots) { if (GateCat != null) ImageGate.Expect(GateCat.transform, "the waiting cat, the gate open", 0f, "q46_08_3"); yield return Shot("q46_08_3_the_gate_open"); }
            // the cat looks through, considers, and sits down
            if (GateCat != null) { GateCat.LookTarget = null; GateCat.Pose.LookAt = L.GateAt + new Vector3(0f, 0.4f, 6f); yield return Wait(1.0f); GateCat.Play("sit"); }
            Shoot(L.GateCatAt + new Vector3(2.0f, 0.75f, -2.0f), L.GateCatAt + Vector3.up * 0.3f, 36f, 0.6f);
            yield return Wait(1.2f);
            yield return Shot("c04_the_gate_open_he_sits_down");
            TwoShot((P7 + (Cat != null ? Cat.transform.position : P7)) * 0.5f, Vector3.right, 2.2f, 0.7f, 0.7f, 40f, 0.4f);
            yield return Say("CAT_02", 1, 5);                     // Is he going in? / He wanted it open. / Oh. Not to go through. / That's a separate decision. / Right. I'll try to keep up.
            SetZone("GateZ", true); CattalusState.DoStep("gate");
            yield return SayIds("CAT_02_P1", "CAT_02_P1b", "CAT_02_P1c");   // QF69 22: the records point to Cattalus, not a street - the Steward keeps the old things; his desk is on the square
            if (Cat != null) Cat.Follow();
            Complete("CAT_02");
            yield return Cutscene(false);
            FreeBike = false;
        }

        // ------------------------------------------------------------------------------------------ the city, CAT_03: Juniper
        IEnumerator City()
        {
            // free exploration toward the square (the seven vignettes along the avenue loop on their own; no prompts, no text)
            Objective("Find the Steward in the square");   // QF69 22
            bool box = false;
            StartCoroutine(BoxInspection(() => box = true));
            yield return GuideWalk(new[] { new Vector3(0f, 0f, 44f), L.JuniperMeet + new Vector3(0f, 0f, -5f) }, "along the avenue", 3.5f);
            // CAT_03: Juniper recognizes Panther (fires at or past the meeting point)
            yield return Cutscene(true);
            Seven.Place(L.JuniperMeet + new Vector3(-0.6f, 0f, -3.6f), Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.JuniperMeet + new Vector3(0.5f, 0f, -3.5f), Vector3.forward); Cat.Hold(L.JuniperMeet + Vector3.forward * 3f, "sit"); }
            // a cut (QF23 9): she is already a few steps away, tail raised, walking the last of it on screen
            if (Juniper != null) { Juniper.Place(L.JuniperMeet + new Vector3(1.2f, 0f, 1.4f), Vector3.back); Juniper.WalkTo(L.JuniperMeet + new Vector3(0.9f, 0f, -2.6f), 0.45f, "sit"); }
            Shoot(L.JuniperMeet + new Vector3(3.4f, 0.8f, -5.2f), L.JuniperMeet + new Vector3(0.6f, 0.35f, -2.4f), 40f, 0.01f);
            Log("WALK CUT (QF23 9): CAT_03 - Juniper already a few steps away (about 1.5 s of walking on screen)");
            yield return Wait(1.6f);
            yield return Shot("c05_juniper_approaches_tail_raised");
            yield return Say("CAT_03", 1, 3);                     // Panther? Well, look who finally came back. / Hello. / And you found her.
            yield return CrateTalk();                             // QF46 (9): lines 04-20 on the crate
            Complete("CAT_03");
            yield return Cutscene(false);
            Objective("Find the Steward in the square");   // QF69 22
        }
        public CloseUpFocus Focus;
        Vector3 HerHead() => Seven.Bone(HumanBodyBones.Head) != null ? Seven.Bone(HumanBodyBones.Head).position : P7 + Vector3.up * 1.6f;

        /// <summary>CAT_02 optional: Panther stops beside a box that looks too small (only if she walks past it); he shrinks to fit.</summary>
        IEnumerator BoxInspection(System.Action done)
        {
            if (SmallBox == null || Cat == null || CattalusState.StepDone("box")) yield break;
            while (Flat(P7 - L.SmallBoxAt).magnitude > 4.5f || _cut) { if (CattalusState.Checkpoint > L.CpCity || CattalusState.SceneDone("CAT_03")) yield break; yield return null; }
            yield return Cutscene(true);
            Seven.transform.rotation = Quaternion.LookRotation(Flat(L.SmallBoxAt - P7)); Seven.Lock(true);
            Cat.Place(L.SmallBoxAt + new Vector3(0.9f, 0f, -0.2f), Vector3.left); Cat.Hold(L.SmallBoxAt, "idle");
            Shoot(L.SmallBoxAt + new Vector3(1.8f, 0.7f, -2.2f), L.SmallBoxAt + Vector3.up * 0.2f, 34f, 0.01f);
            yield return Wait(0.6f);
            yield return Shot("c09_panther_beside_a_box_too_small");
            yield return Say("CAT_02", 6, 7);                     // Don't even think about it. / I'm assessing the workmanship.
            var pose = Cat.GetComponent<CatPoseOverlay>();
            if (pose != null) { pose.PawTo = SmallBoxAt(0.05f); pose.PawW = 1f; }   // one paw inside
            yield return Say("CAT_02", 8, 9);                     // With your feet? / Thoroughly. (a second paw)
            // he briefly shrinks to fit and settles in with obvious satisfaction
            var s0 = Cat.transform.localScale.x;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { Cat.transform.localScale = Vector3.one * Mathf.Lerp(s0, 0.55f, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            if (pose != null) pose.PawW = 0f;
            Cat.Place(L.SmallBoxAt + Vector3.up * 0.04f, Vector3.left); Cat.Scripted("lie_down");
            AudioKit.Play("cardboard_rustle", L.SmallBoxAt, 0.8f);
            yield return Wait(1.6f);
            yield return Shot("c10_he_shrinks_to_fit_and_settles");
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { Cat.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, s0, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Cat.Place(L.SmallBoxAt + new Vector3(1.0f, 0f, 0f), Vector3.forward); Cat.Follow();
            CattalusState.DoStep("box"); Log("CAT_02 optional: the box inspection (he shrank to fit, settled, resumed the walk)");
            done();
            yield return Cutscene(false);
        }
        Vector3 SmallBoxAt(float up) => L.SmallBoxAt + Vector3.up * up;

        // ------------------------------------------------------------------------------------------ CAT_04 + CAT_05: the Cat-a-tron
        IEnumerator Catatron()
        {
            if (Cat != null) Cat.Follow();
            Objective("Find the Steward in the square");   // QF69 22
            yield return GuideWalk(P7.z > 100f ? new[] { L.ScreenView } : P7.z > 66f ? new[] { new Vector3(0f, 0f, 110f), L.ScreenView } : L.WalkToSquare, "to the Cat-a-tron square", 3f);
            // QF42 (Dan: no glitch): the screen is running its commercials; she keeps control while the ad on now plays to its end
            // (no new one starts), THEN the race ad plays once - the announcer, the trophy with the sphere, the mark, the Deluxe
            // Retreat (no race highlights: Dan) - and the CAT_04 scene starts with it. If she has wandered off, the race ad still
            // plays and Panther calls her back ("Seven. The screen."); the scene picks her up either way (never a soft-lock).
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Ads);
            if (Shots && Screen != null && Screen.Ads != null)
            {
                // check runs: every commercial on the screen, framed close (the screen filling the frame)
                yield return Cutscene(true);
                Seven.Place(L.ScreenView, Vector3.forward); Seven.Lock(true);
                Shoot(L.ScreenView + new Vector3(0.4f, 1.6f, -2f), L.ScreenAt, 17f, 0.01f);
                for (int i = 0; i < Screen.Ads.Length; i++)
                {
                    Screen.PlayAdNow(i); yield return Wait(3.5f);
                    ImageGate.ExpectPoint(L.ScreenAt, "the Cat-a-tron playing a commercial", 0f, "c10_");
                    yield return Shot("c10_ad_" + (Screen.AdNames != null && i < Screen.AdNames.Length ? Screen.AdNames[i] : i.ToString()));
                }
                Log($"CAT-A-TRON ADS (QF41): {Screen.Ads.Length} commercials on the screen, each with its own track ({(Screen.AdAudio != null ? Screen.AdAudio.Length : 0)} mixed tracks); played so far: {string.Join(", ", CatatronScreen.Played)}");
                Screen.Show(CatatronScreen.Mode.Idle); Screen.Show(CatatronScreen.Mode.Ads);   // back to the shuffled rotation
                // QF42: wait until a fresh ad is really on (as a player finds it) so the run shows one playing to its end
                for (float t = 0f; t < 4f && Screen.AdLeft <= 0f; t += Time.deltaTime) yield return null;
                yield return Cutscene(false);
            }
            bool jingled = false;
            if (Screen != null)
            {
                Objective(null);                                                // she is there: the walk is done (the screen holds her)
                QF30Watch.Free("the ad on the Cat-a-tron playing to its end (QF42)");
                float t0 = Time.time, left0 = Screen.AdLeft; string ad = Screen.CurrentAd ?? "(loading)";
                var fin = StartCoroutine(Screen.FinishAd(13f));
                bool shotEnd = false, shotArrive = false;
                while (Screen.Rotating)
                {
                    if (Shots && !shotArrive && Time.time - t0 > 0.6f)
                    { shotArrive = true; ImageGate.ExpectPoint(L.ScreenAt, "a commercial on the Cat-a-tron as she arrives", 0f, "c11a_");
                      yield return Cap.ShotFrom("c11a_a_commercial_as_she_arrives", L.ScreenView + new Vector3(-3f, 1.2f, -6f), L.ScreenAt + Vector3.down * 2f, 50f); }
                    if (Shots && !shotEnd && Screen.AdLeft > 0f && Screen.AdLeft < 0.9f)
                    { shotEnd = true; ImageGate.ExpectPoint(L.ScreenAt, "the commercial's last moment on the Cat-a-tron", 0f, "c11b_");
                      yield return Cap.ShotFrom("c11b_the_commercial_finishing", L.ScreenView + new Vector3(0.4f, 1.6f, -2f), L.ScreenAt, 24f); }
                    yield return null;
                }
                yield return fin;
                QF30Watch.EndFree();
                float waited = Time.time - t0, away = Flat(P7 - L.ScreenView).magnitude;
                Screen.Show(CatatronScreen.Mode.Announcer);
                Log($"CAT-A-TRON (QF42): ad '{ad}' had {left0:0.0} s left as she arrived, played to its end ({waited:0.0} s, she kept control) -> the race ad, no glitch; she was {away:0.0} m from the screen");
                if (away > 9f)
                {
                    AudioKit.Play("cat_screen_jingle", L.ScreenAt, 0.8f); jingled = true;
                    yield return SayIds("CAT_04_P2");                                   // Seven. The screen.
                    for (float t = 0f; t < 5f && Flat(P7 - L.ScreenView).magnitude > 7f; t += Time.deltaTime) yield return null;
                    Log($"CAT-A-TRON (QF42): Panther called her back - {Flat(P7 - L.ScreenView).magnitude:0.0} m from the screen when the scene picked her up");
                }
            }
            yield return Cutscene(true);
            Seven.Place(L.ScreenView, Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.ScreenView + new Vector3(1.0f, 0f, 0.3f), Vector3.forward); Cat.Hold(L.ScreenAt, "sit"); }
            if (Screen != null && Screen.Now != CatatronScreen.Mode.Announcer) Screen.Show(CatatronScreen.Mode.Announcer);
            Shoot(L.ScreenView + new Vector3(-3f, 1.2f, -6f), L.ScreenAt + Vector3.down * 2f, 50f, 0.01f);
            if (!jingled) AudioKit.Play("cat_screen_jingle", L.ScreenAt, 0.8f);
            yield return Wait(0.8f);
            yield return Shot("c11_the_race_ad_starts_the_announcer");
            yield return DialogueFraming.Over("the Cat-a-tron screen (the announcer)", SayIds("CAT_04_01"));   // The Cattalus Grand Circuit! Registration closes this afternoon!
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Trophy);
            Shoot(L.ScreenView + new Vector3(1.2f, 1.0f, -3f), L.ScreenAt, 34f, 0.4f);
            yield return DialogueFraming.Over("the trophy rotating on the screen", SayIds("CAT_04_02"));      // One champion. One magnificent trophy!
            CatVocals.Cheer(L.ScreenAt, 0.25f);                                // QF55 (25): a polite murmur for the trophy
            yield return Shot("c12_the_trophy_rotates_on_the_screen_the_sphere_in_its_cradle");
            // QF28 (2): the advert really shows the sphere in the trophy's ring - measured on the screen's own camera, plus a close look
            if (Shots && Screen != null)
            {
                Log(Screen.SphereReport());
                Shoot(L.ScreenView + new Vector3(0.4f, 1.6f, -2f), L.ScreenAt, 17f, 0.01f); yield return Wait(0.6f);
                ImageGate.ExpectPoint(L.ScreenAt, "the Cat-a-tron's trophy advert", 0f, "c12b_");
                yield return Shot("c12b_the_advert_close_the_sphere_crowns_the_trophy");
                Log(Screen.SphereReport());
            }
            // she stops; Panther steps closer
            HerFaceCloseUp();
            SubjectLook.Set("CAT_04_04", "the trophy on the Cat-a-tron", () => L.ScreenAt, 8f);
            yield return Say("CAT_04", 3, 4);                     // Panther. / I see it.
            if (Cat != null) Cat.GoTo(L.ScreenView + new Vector3(1.2f, 0f, 1.6f), 0.6f, L.ScreenAt);
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Mark);
            Shoot(L.ScreenView + new Vector3(0.6f, 1.3f, -1.6f), L.ScreenAt + Vector3.down * 1.5f, 26f, 0.4f);
            AudioKit.Play("console_select", L.ScreenAt, 0.6f);                 // QF55 (24): the soft shared chime (again on the match cut)
            yield return DialogueFraming.Over("the mark on the trophy's setting, on the screen (QF24 7)", Say("CAT_04", 5, 5));   // The setting. That mark…
            // QF55 (24, Dan: the match wasn't obvious): hold close on the screen's mark ~1.5 s (the ad's camera pushing in on the cradle),
            // then a match cut to the same mark on the Moon's dodecahedron, the two lined up the same way, the chime on both
            // the screen's own picture full-frame (its camera pushing in on the cradle's mark) - from her spot a cat tree stood in the way
            if (Screen != null && Screen.Feed != null)
            {
                for (float t = 0f; t < 0.25f; t += Time.deltaTime) { UI.SetVideo(Screen.Feed, Screen.Feed.width / (float)Screen.Feed.height, t / 0.25f); yield return null; }
                UI.SetVideo(Screen.Feed, Screen.Feed.width / (float)Screen.Feed.height, 1f);
                yield return Wait(0.8f);
                yield return Shot("c13_the_mark_on_the_setting_screen_insert");
                yield return Wait(0.6f);
                UI.SetVideo(null, 1f, 0f);
            }
            yield return MarkMatchCut();
            TwoShot((P7 + Cat.transform.position) * 0.5f, Vector3.right, 2.4f, 0.9f, 0.8f, 42f, 0.4f);
            yield return Say("CAT_04", 6, 8);                     // The last piece. / In a racing trophy? / Apparently.
            // the runner-up ad: the Deluxe Retreat (the real box on its display, rotating on the screen)
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Retreat);
            Shoot(L.ScreenView + new Vector3(-1.6f, 1.1f, -3.4f), L.ScreenAt, 40f, 0.4f);
            yield return DialogueFraming.Over("the Deluxe Retreat ad on the screen", SayIds("CAT_04_09"));   // And for our runner-up: the Deluxe Retreat!...
            yield return Shot("c14_the_deluxe_retreat_ad");
            yield return CrowdWantsTheBox(L.ScreenAt, "c14b_the_square_oohs_for_the_box");   // QF55 (25): the square wants the box, louder than for the trophy
            // CAT_04_10: Panther's eyes follow the rotating box
            var pose = Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null;
            if (pose != null) pose.LookAt = L.ScreenAt + Vector3.left * 4f;
            var pc = Cat != null ? Cat.transform.position : P7;
            Shoot(pc + new Vector3(0.7f, 0.35f, 0.9f), pc + Vector3.up * 0.25f, 30f, 0.01f);
            for (float t = 0f; t < 2.4f; t += Time.deltaTime) { if (pose != null) pose.LookAt = L.ScreenAt + new Vector3(Mathf.Sin(t * 1.4f) * 6f, -2f, 0f); yield return null; }
            yield return Shot("c15_panthers_eyes_follow_the_rotating_box");
            HerFaceCloseUp();
            yield return Say("CAT_04", 11, 12);                   // Panther. The sphere. / Yes. Of course.
            yield return SayIds("CAT_04_12b", "CAT_04_12c");      // QF55 (25): You were looking at the box. / Everyone was looking at the box. On Cattalus, second place gets the good prize.
            yield return Say("CAT_04", 13, 13);                   // Heh. Come on.
            if (pose != null) pose.LookAt = null;
            yield return SayIds("CAT_04_P1");                    // Registration is at the steward's desk, under the screen.
            if (Screen != null) Screen.Show(CatatronScreen.Mode.Ads);           // QF41: the commercials resume (ducked under every line)
            CattalusState.DoStep("race_ad_played");                             // QF42: the race ad plays once, ever (never again on a revisit)
            if (Cat != null) Cat.Follow();
            Complete("CAT_04");
            yield return Cutscene(false);
            // ---- CAT_05: registration (X at the desk)
            Objective("Register for the Grand Circuit at the steward's desk");
            yield return Interact(L.DeskView, "Register", "register at the desk", "The steward's desk is under the big screen, on the left", new[] { L.DeskView });
            yield return Cutscene(true);
            Seven.Place(L.DeskView, Vector3.forward); Seven.Lock(true);
            if (Cat != null) { Cat.Place(L.DeskView + new Vector3(1.1f, 0f, 0.2f), Vector3.forward); Cat.Hold(L.StewardAt, "sit"); }
            if (Steward != null) { Steward.Face(P7); Steward.Play("sit"); }
            // QF26 (2): an explicit two-shot across the desk from the side with a clear line (the 0.18.0 TwoShot ended up facing
            // away from both of them - the gate's "no subject" caught it)
            { var mid = (P7 + L.StewardAt) * 0.5f + Vector3.up * 0.7f; var dd = L.StewardAt - P7; dd.y = 0f; var dn = dd.sqrMagnitude > 0.01f ? dd.normalized : Vector3.forward; var pp = Vector3.Cross(Vector3.up, dn);
              var best = mid + pp * 3.4f + Vector3.up * 0.7f - dn * 0.6f;
              foreach (var sg in new[] { 1f, -1f }) { var c = mid + pp * sg * 3.6f + Vector3.up * 1.1f; /* a side view across the desk: her in front, the steward behind it */ var to = mid - c; if (!CameraOccluders.Ready || !CameraOccluders.AnyRay(c, to.normalized, to.magnitude - 0.6f, CameraOccluders.AllMask, out _)) { best = c; break; } }
              if (Steward != null) { var sp = Steward.transform.position; var back = sp - P7; back.y = 0f; back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward; var sx = Vector3.Cross(Vector3.up, back);
                  best = sp + back * 1.9f + sx * 0.9f + Vector3.up * 1.15f; mid = Vector3.Lerp(sp, P7, 0.55f) + Vector3.up * 0.9f; }   // from behind the steward: him in the foreground, her across the desk
              Shoot(best, mid, 46f, 0.01f); }
            yield return Wait(0.5f);
            if (Steward != null) ImageGate.Expect(Steward.transform, "the steward at his desk");
            yield return Shot("c16_the_stewards_desk");
            yield return Say("CAT_05", 1, 5);                     // The sphere in the trophy... / A very old, very beautiful ball. / It's more than that. / You'll have to speak to its owner after the race. / And until then?
            yield return Say("CAT_05", 6, 6);                     // We have one place left in the final.
            if (Steward != null) Steward.Play("stretch", 0.3f);   // (QF48 19: after his line - it took his face under the subtitle)
            HerFaceCloseUp(true);
            yield return Say("CAT_05", 7, 7);                     // Well. We did bring transportation.
            TwoShot((P7 + Cat.transform.position) * 0.5f, Vector3.right, 2.2f, 0.8f, 0.7f, 40f, 0.4f);
            yield return Say("CAT_05", 8, 10);                    // Try to keep all of it. / You make one dramatic exit... / I remember it very clearly.
            // the champion inspects the trophy, then the cardboard prize
            if (Duchess != null) { Duchess.Place(L.TrophyAt + new Vector3(-1.4f, 0f, -1.6f), Vector3.right); Duchess.Play("idle"); Duchess.LookTarget = null; Duchess.Gaze = Trophy; Duchess.GazeOffset = Vector3.up * 0.5f; }
            Shoot(L.TrophyAt + new Vector3(-4.2f, 1.4f, -4.4f), L.TrophyAt + new Vector3(1.6f, 0.8f, 0f), 42f, 0.4f);
            yield return Wait(1.0f);
            yield return Shot("c17_duchess_inspects_the_trophy");
            if (Duchess != null) { Duchess.Gaze = BoxPoint("BoxPoint"); Duchess.GazeOffset = Vector3.zero; Duchess.WalkTo(L.TrophyAt + new Vector3(0.4f, 0f, -1.9f), 0.45f, "idle"); }
            yield return Wait(1.0f);
            // QF46 (10): a cut - she is up on the box's platform, her face at its entry (the entry faces the square now)
            if (Duchess != null)
            {
                float pt = TopAt(L.RetreatAt + new Vector3(0f, 0f, -1.1f), 0.6f, 0.2f); var peek = new Vector3(L.RetreatAt.x, pt, L.RetreatAt.z - L.RetreatHalf - 0.18f);
                Duchess.Place(peek + Vector3.back * 0.4f, Vector3.forward); Duchess.WalkTo(peek, 0.45f);
                Shoot(L.RetreatAt + new Vector3(1.7f, 0.85f, -2.5f), L.RetreatAt + new Vector3(0f, 0.5f, -0.75f), 40f, 0.01f);
                for (float t = 0f; t < 1.4f && Duchess.Busy; t += Time.deltaTime) yield return null;
                Duchess.Gaze = BoxPoint("ShelfPoint"); Duchess.Pose.Lean = 0.55f;
            }
            if (Steward != null) Steward.Place(L.RetreatAt + new Vector3(2.0f, 0f, -1.7f), new Vector3(-1f, 0f, 0.4f));   // a cut: the steward beside the prizes
            yield return Wait(0.4f);
            yield return Say("CAT_05", 11, 13);                   // Is the little shelf removable? / Adjustable. / Oh.
            yield return Shot("c18_duchess_peers_into_the_retreat");
            if (Duchess != null) { Duchess.Pose.Lean = 0f; Duchess.Gaze = null; Duchess.LookTarget = null; Duchess.Place(L.DuchessWait, Vector3.forward); }
            if (Steward != null) Steward.Place(L.StewardAt, Vector3.back);
            Seven.transform.rotation = Quaternion.LookRotation(Flat(L.StewardAt - P7));
            TwoShot((P7 + L.StewardAt) * 0.5f, Vector3.right, 2.8f, 1.1f, 1.0f, 42f, 0.4f);
            yield return SayIds("CAT_05_P1", "CAT_05_P2");       // The course is open for a practice lap... / Your vehicle will be brought to the start line...
            Complete("CAT_05");
            if (Cat != null) Cat.Follow();
            yield return Cutscene(false);
        }

        // ------------------------------------------------------------------------------------------ CAT_06: before the start
        IEnumerator BeforeTheStart()
        {
            if (Duchess != null) { Duchess.gameObject.SetActive(true); Duchess.Place(L.DuchessWait, Vector3.forward); Duchess.Play("sit"); }
            Bike.gameObject.SetActive(true); if (!Riding) Bike.Place(L.BikeCheck, 180f);
            Objective("Race the Grand Circuit - your bike waits at the start, beside the square");
            yield return GuideWalk(new[] { new Vector3(39.4f, 0f, 150.6f), L.BikeCheck + new Vector3(-1.3f, 0f, -1.4f) }, "to the bike at the start", 2.2f);
            if (!CattalusState.SceneDone("CAT_06"))
            {
                yield return Cutscene(true);
                // QF46 (11): a cut - the bike is on its marked spot whatever she was doing with it. Why it clipped: its spot itself stood in
                // the rail (it was never her last position); BIKE vs GEOMETRY only measures the bike while it is ridden.
                ParkForCat06();
                var wallSpot = L.LowWall + new Vector3(0.12f, L.LowWallH, -0.1f);
                Seven.Place(L.BikeCheck + new Vector3(-1.25f, 0f, -0.1f), Vector3.right); Seven.Lock(true);
                // Panther on the low wall beside her
                if (Cat != null) { Cat.Place(L.LowWall + new Vector3(0.75f, 0f, -0.9f), Vector3.left); yield return null; Cat.Hop(wallSpot, 0.6f, 0.5f); }
                // she checks the bike: her eyes go along it
                Look7(Bike.Fairing != null ? Bike.Fairing : Bike.transform);
                {
                    // QF45 (8): the fixed spot stands inside a scratching post of the city set - the first one round her that is in the open
                    var look = L.BikeCheck + new Vector3(-1.3f, 0.75f, 0f); var spot = L.BikeCheck + new Vector3(-1.2f, 1.35f, -4.6f);
                    foreach (var o in new[] { new Vector3(-1.2f, 1.35f, -4.6f), new Vector3(-1.6f, 1.35f, -4.2f), new Vector3(-0.7f, 1.4f, -4.4f), new Vector3(-1.3f, 1.35f, 4.8f), new Vector3(-0.8f, 1.4f, 4.4f), new Vector3(-2.0f, 1.5f, 5.0f) })
                    { var c = L.BikeCheck + o; if (!RideProbe.Overlap(c, 0.22f, null, null, true) && ChapterCamera.ClearLine(c, look + Vector3.up * 0.4f)) { spot = c; break; } }
                    Shoot(spot, look, 42f, 0.01f);
                }
                yield return Wait(0.8f);
                yield return Shot("c19_she_checks_the_bike_panther_on_the_low_wall");
                if (Shots)
                {
                    ImageGate.Expect(Bike.transform, "the parked bike, clear of the rail and the wall", 0f, "q46_11_1");
                    yield return Cap.ShotFrom("q46_11_1_the_bike_clear_on_every_side_7_and_panther", L.BikeCheck + new Vector3(-0.9f, 2.6f, -6.2f), L.BikeCheck + new Vector3(-0.9f, 0.5f, 0f), 48f);
                    ImageGate.Expect(Bike.transform, "the parked bike from the course side", 0f, "q46_11_2");
                    yield return Cap.ShotFrom("q46_11_2_from_the_course_side", L.BikeCheck + new Vector3(5.2f, 1.7f, -2.6f), L.BikeCheck + new Vector3(0f, 0.6f, 0f), 46f);
                }
                yield return Say("CAT_06", 1, 4);                     // The high turn after the market... / You know the course? / I know the streets. / Going to talk me around it?
                // a cut: she has stepped over to him (within reach of his nose; she used to stand 10 m from his wall)
                Seven.Place(new Vector3(wallSpot.x + 0.64f, 0f, wallSpot.z - 0.14f), Vector3.left); Seven.Lock(true); Look7(_catHead);
                if (Cat != null) { Cat.Place(wallSpot, Vector3.right); Cat.Hop(wallSpot, 0.02f, 0f); }
                TwoShot((P7 + L.LowWall) * 0.5f, Vector3.back, 2.4f, 0.9f, 0.9f, 40f, 0.01f);
                yield return Say("CAT_06", 5, 8);                     // If you'll let me help. / Mm. No promises. / Comforting. / I'd like your help.
                // he touches his nose to her fingers
                var tik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
                var nose = Cat != null ? Cat.GetComponent<CatPoseOverlay>()?.Muzzle ?? (L.LowWall + Vector3.up * 0.9f) : L.LowWall + Vector3.up * 0.9f;
                Look7(null);
                // QF46 (7): her hand never got there (c20 shows it hanging at her side): the wrist was sent to his nose itself, out of her
                // reach, so the IK's out-of-reach net let go at 4/s - the 4.6 m/s jitter (5.9 in rc9). She stands closer, leans a
                // little, and the WRIST stops a hand's length short of his nose, the fingers pointing at it; then the drawn gap closes it.
                var toHer = Flat(P7 + Seven.transform.right * 0.14f - nose).normalized;
                tik.enabled = true; tik.Ease = 1.1f; tik.Lean = 12f; tik.LeanDir = -toHer; tik.RightPos = nose + toHer * 0.15f + Vector3.up * 0.11f; tik.RightW = 1f;
                var fdir = (nose - tik.RightPos).normalized; tik.RightPalmN = Vector3.ProjectOnPlane(Vector3.up, fdir).normalized; tik.RightFingerDir = fdir; tik.RightPalmW = 1f; tik.LookPos = nose; tik.LookW = 0.7f;
                Shoot(nose + new Vector3(0.35f, 0.2f, -0.95f), nose + Vector3.right * 0.08f, 34f, 0.01f);
                yield return Wait(1.2f);
                var tipB = Seven.Bone(HumanBodyBones.RightMiddleDistal); var muzzle = Cat != null ? Cat.GetComponent<CatPoseOverlay>() : null;
                float gap0 = -1f, gap1 = -1f, reach = -1f; var shB = Seven.Bone(HumanBodyBones.RightUpperArm);
                if (tipB != null && muzzle != null)
                {
                    Vector3 Tip() => tipB.childCount > 0 ? tipB.GetChild(0).position : tipB.position;
                    gap0 = Vector3.Distance(Tip(), muzzle.Muzzle);
                    for (int it = 0; it < 2; it++) 
                    {
                        // eased: a jump of the target is a jerk of the hand
                        var a = tik.RightPos; var b = a + Vector3.ClampMagnitude(muzzle.Muzzle + toHer * 0.008f - Tip(), 0.08f);
                        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { tik.RightPos = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                        tik.RightPos = b; yield return Wait(0.25f);
                    }
                    gap1 = Vector3.Distance(Tip(), muzzle.Muzzle); if (shB != null) reach = Vector3.Distance(shB.position, tik.RightPos);
                }
                Log($"NOSE TO FINGERS (QF46 7): her fingertip {gap0 * 100f:0.0} cm from his nose, then {gap1 * 100f:0.0} cm; her wrist {reach:0.00} m from her shoulder; hand IK {tik.RightNow:0.00} (1 = held, the reach net did not let go) - {(gap1 >= 0f && gap1 < 0.03f && tik.RightNow > 0.9f ? "PASS" : "FAIL")}");
                yield return Shot("c20_he_touches_his_nose_to_her_fingers");
                tik.ReleaseAll("CAT_06 nose to fingers");
                Complete("CAT_06");
                // mount before the ride: she gets on and rolls to the grid
                Bike.Mount(); FollowCamera(); Cam.SnapBehind();
                yield return Cutscene(false);
            }
            if (!Riding)
            {
                // mount before the ride: X at the bike (free mounting is off in the city - Panther walks with her)
                Objective("Get on your bike at the start");
                yield return Interact(Bike.transform.position + Bike.transform.right * 1.25f, "Ride", "on the bike at the start", "Your bike waits beside the square, at the start", null, null, 2.6f);
                if (!Riding) Bike.Mount(); FollowCamera(); Cam.SnapBehind();
            }
        }

        /// <summary>QF55 (24): the match cut - the Moon's dodecahedron (ElarimShape's own meshes, the same mark material as the vision's
        /// insert) on a small insert stage high above the square, its marked face square to the camera the way the cradle's mark sat on
        /// the screen; the chime; ~1.3 s; then back.</summary>
        IEnumerator MarkMatchCut()
        {
            var markMat = VisionInsert != null && VisionInsert.Find("Mark") != null ? VisionInsert.Find("Mark").GetComponent<Renderer>()?.sharedMaterial : null;
            if (markMat == null) { Log("MARK MATCH (QF55 24): no mark material - the match cut skipped"); yield break; }
            var stage = new GameObject("QF55_MarkInsert").transform; stage.position = L.ScreenView + Vector3.down * 60f;   // under the square: dark round it, so the white of the sky doesn't wash the mark out
            var body = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.42f, 0.42f, 0.42f) };
            var edge = new Material(Shader.Find("Universal Render Pipeline/Unlit")); edge.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.7f));
            void Part(string n, Mesh m, Material mat) { var g = new GameObject(n); g.transform.SetParent(stage, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            float rad = 0.075f;
            Part("Body", ElarimShape.BodyMesh(rad), body); Part("Edges", ElarimShape.EdgeMesh(rad, 0.004f), edge); Part("Mark", ElarimShape.MarkMesh(rad), markMat);
            var camDir = Vector3.back;                                           // the camera sits on -z of the shape, looking +z
            stage.rotation = ElarimShape.FaceToward(camDir, Vector3.up);       // the marked face turned toward the camera
            var lt = new GameObject("QF55_MarkLight").AddComponent<Light>(); lt.transform.SetParent(stage, false); lt.transform.localPosition = Vector3.zero; lt.transform.position = stage.position + camDir * 0.5f + Vector3.up * 0.2f;
            lt.type = LightType.Point; lt.color = Color.white; lt.range = 2f; lt.intensity = 0.45f; lt.shadows = LightShadows.None;
            var face = stage.position + stage.rotation * ElarimShape.MarkNormal * rad * 0.8f;
            Shoot(face + camDir * 0.32f, face, 30f, 0.01f);
            AudioKit.Play("console_select", null, 0.6f);
            ImageGate.ExpectPoint(face, "the same mark on the Moon's dodecahedron (the match cut)", 0f, "qf55_24");
            yield return null; yield return Shot("qf55_24_match_cut_the_mark_on_the_dodecahedron");
            yield return Wait(1.2f);
            Log("MARK MATCH (QF55 24): the screen's close-up of the cradle's mark held ~1.5 s (the ad pushing in), then the match cut to the same mark on the dodecahedron (1.3 s), a chime on both");
            Destroy(stage.gameObject);
        }
    }
}