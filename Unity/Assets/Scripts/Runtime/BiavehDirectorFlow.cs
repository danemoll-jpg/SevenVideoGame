using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Seven.BiavehLayout;

namespace Seven
{
    /// <summary>Round 17 — the mothership: the flow, BIA_03-BIA_08 (BIA_09-BIA_11 + the way home: BiavehDirectorTemple).</summary>
    public partial class BiavehDirector
    {
        int RelaysDone => (BiavehState.StepDone("relay1") ? 1 : 0) + (BiavehState.StepDone("relay2") ? 1 : 0) + (BiavehState.StepDone("relay3") ? 1 : 0);
        string RelayLine => $"\nRelays {RelaysDone} / 3";

        IEnumerator Flow(int cp)
        {
            Restore(cp);
            yield return null; yield return null;
            if (cp <= L.CpBerth) { BikeHoldWatch.Begin("biaveh", Hold, Bike, Saucer); yield return Berth(); Checkpoint(L.CpRelay1); }
            else yield return UI.Fade(0f, 1.2f);
            if (BiavehState.Checkpoint <= L.CpRelay1) { yield return Relay1(); Checkpoint(L.CpRelay2); }
            if (BiavehState.Checkpoint <= L.CpRelay2) { yield return Garden(); Checkpoint(L.CpRelay3); }
            if (BiavehState.Checkpoint <= L.CpRelay3) { yield return Passage(); Checkpoint(L.CpFight); }
            if (BiavehState.Checkpoint <= L.CpFight) { yield return Cornering(); Checkpoint(L.CpTemple); }
            if (DemoBoot.BossCheck || DemoBoot.BossIdle) yield break;
            if (BiavehState.Checkpoint <= L.CpTemple) { yield return Temple(); Checkpoint(L.CpHome); }
            yield return Home();
        }

        /// <summary>Put everything where the checkpoint says (reload, Continue, Scene Select).</summary>
        void Restore(int cp)
        {
            foreach (var z in L.Zones) SetZone(z.Name, z.On);
            bool r1 = BiavehState.StepDone("relay1") || cp > L.CpRelay1, r2 = BiavehState.StepDone("relay2") || cp > L.CpRelay2, r3 = BiavehState.StepDone("relay3") || cp > L.CpRelay3;
            bool bridge = cp > L.CpRelay1 || BiavehState.StepDone("bridge");
            SetZone("Bridge", bridge); PlaceSegments(bridge ? 1f : 0f);
            if (EchoBridge != null) EchoBridge.SetNow(false); if (EchoBerth != null) EchoBerth.SetNow(false); if (EchoGarden != null) EchoGarden.SetNow(false);
            Glow(Relay1Lamp, r1 ? 1.8f : 0.15f); Glow(Relay2Lamp, r2 ? 1.8f : 0.15f); Glow(Relay3Lamp, r3 ? 1.8f : 0.15f);
            TagGlyphs();                                            // QF63: each relay's mark (ring, wave, triangle)
            Dev(Relay1Lamp)?.Set(r1); Dev(Relay2Lamp)?.Set(r2); Dev(Relay3Lamp)?.Set(r3);   // QF24 (10): the devices' broken / restored look
            Lights(DistrictLights1, r1); Lights(DistrictLights2, r2); Lights(DistrictLights3, r3);
            Off(PartitionA, r1 ? Vector3.zero : new Vector3(0f, 26f, 0f)); Off(PartitionC, r3 ? Vector3.zero : new Vector3(0f, 26f, 0f));       // QF46 (4)
            Network(); Cable(cp > L.CpRelay1 || BiavehState.SceneDone("BIA_05"));
            if (EchoRelay3 != null) EchoRelay3.SetNow(false);
            LockPower(r3 || BiavehState.StepDone("lockcoupling"));                      // QF46 (7)
            Off(SeamPanel, r2 || BiavehState.StepDone("seam") ? new Vector3(1.9f, 0f, 0f) : Vector3.zero);
            Off(UpperShutter, r2 ? Vector3.zero : new Vector3(0f, 3.2f, 0f));
            bool passageOpen = r3;
            Seven.FellOff = null; _lockClimb = false;
            Door(PassageDoor, passageOpen); Door(LockDoorA, passageOpen); Door(LockDoorB, passageOpen);
            SetZone("LockDoorA", passageOpen); SetZone("LockDoorB", passageOpen);
            bool fightDone = cp > L.CpFight;
            if (ChamberPartitions != null) for (int i = 0; i < ChamberPartitions.Length; i++) Off(ChamberPartitions[i], new Vector3(0f, 14f, 0f));   // raised before the fight and again after it (QF23)
            Off(OuterBarrier, fightDone ? Vector3.zero : new Vector3(0f, 6f, 0f));
            Off(InnerBarrier, fightDone ? Vector3.zero : new Vector3(0f, 6f, 0f));
            bool archiveOpen = cp >= L.CpTemple;
            SetZone("ArchiveDoorZ", archiveOpen); SetZone("Temple", archiveOpen); Off(ArchiveDoor, archiveOpen ? new Vector3(0f, 7f, 0f) : Vector3.zero);
            Glow(RoutingLamp, archiveOpen ? 1.6f : 0.2f);
            if (RecordOcta != null) RecordOcta.gameObject.SetActive(false);
            if (Octa != null && BiavehState.SceneDone("BIA_11")) Octa.gameObject.SetActive(false);       // QF45 (9)
            if (CityLights != null) foreach (var c in CityLights) Glow(c, archiveOpen ? 1.2f : 0.35f);
            // the people
            if (Nela != null) { Nela.gameObject.SetActive(cp <= L.CpBerth || cp >= L.CpTemple); if (cp <= L.CpBerth) Nela.Place(L.NelaAt, Vector3.back); else Nela.Place(L.TempleDoor + new Vector3(-2f, 0f, -2.5f), Vector3.back); Nela.Play("idle"); }
            if (ResidentA != null) { ResidentA.gameObject.SetActive(cp <= L.CpBerth); ResidentA.Place(L.ResidentAAt, Vector3.left); }
            if (Crossers != null) for (int i = 0; i < Crossers.Length; i++) if (Crossers[i] != null)
            {
                var c = Crossers[i];
                if (bridge) { c.Place(new Vector3(120f - i * 2.4f, 0f, 3.2f + (i % 2) * 1.2f), Vector3.left); c.Loop(new[] { new Vector3(60f - i * 3f, 0f, 3.5f), new Vector3(190f + i * 3f, 0f, -3.2f) }, 3f, 1.2f); }
                else c.Place(L.FarSide + new Vector3(2f + i * 1.4f, 0f, -2f + i * 1.2f), Vector3.left);
            }
            if (Seedlings != null) Seedlings.gameObject.SetActive(!bridge);
            // QF23 (13e): a voice matches the look - the seedlings resident keeps the (female) Biavian look and a female voice;
            // another resident gets the masculine variant (broader shoulders, a squarer head, taller)
            if (Crossers != null && Crossers.Length > 1 && Crossers[1] != null) Crossers[1].MakeMasculine();
            if (Crossers != null && Crossers.Length > 0 && Crossers[0] != null && Seedlings != null && !bridge) { Crossers[0].CarryItem = Seedlings; Crossers[0].Carry = true; }
            PlaceRatwing(cp);
            // 7 and the bike
            Vector3 at; float yaw = 90f; bool riding = true;
            switch (cp)
            {
                case L.CpBerth: at = L.BikePad; riding = false; break;
                case L.CpRelay1: at = new Vector3(30f, 0f, 0f); break;
                case L.CpRelay2: at = new Vector3(198f, 0f, 0f); break;
                case L.CpRelay3: at = L.GardenPark + new Vector3(0f, 0f, -2f); yaw = 180f; break;
                case L.CpFight: at = new Vector3(210f, 0f, 76f); yaw = 0f; break;
                default: at = L.RoutingView + new Vector3(0f, 0f, -4f); riding = false; yaw = 0f; break;
            }
            if (cp >= L.CpTemple) Bike.Place(L.ChamberEntry, 0f); else Bike.Place(at, yaw);
            if (cp <= L.CpBerth) { Bike.gameObject.SetActive(false); Seven.gameObject.SetActive(false); }
            else if (riding) { Seven.gameObject.SetActive(true); Bike.Mount(); }
            else { Seven.gameObject.SetActive(true); Seven.Place(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward); }
            MusicSystem.Play(cp <= L.CpBerth ? null : "biaveh_mothership", 2.5f);   // QF24 (18): even from the fight's checkpoint the boss track waits for the fight
            FollowCamera(); Cam.SnapBehind();
            Log($"restore: {BiavehState.Summary()} -> {(riding ? "riding" : "on foot")} at {at}");
        }
        void Lights(Renderer[] rs, bool on) { if (rs != null) foreach (var r in rs) Glow(r, on ? 1.3f : 0.2f); }
        void Door(Transform d, bool open) => Off(d, open ? new Vector3(0f, 4.2f, 0f) : Vector3.zero);
        IEnumerator DoorMove(Transform d, bool open, float secs = 0.9f)
        {
            if (d == null) yield break;
            DoorSweep.Begin($"mothership {d.name} {(open ? "opens" : "shuts")}", d, secs);      // QF46 (8)
            AudioKit.Play("bia_airlock", d.position + Vector3.up * 1.5f, 0.9f, 0.04f, AudioKit.Bus.Sfx, 30f);
            var a = d.localPosition; var b = Home(d) + (open ? new Vector3(0f, 4.2f, 0f) : Vector3.zero);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { d.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            d.localPosition = b;
        }
        void PlaceSegments(float k)
        {
            if (BridgeSegments == null || SegmentParked == null || SegmentAligned == null) return;
            for (int i = 0; i < BridgeSegments.Length; i++) if (BridgeSegments[i] != null) BridgeSegments[i].localRotation = Quaternion.Slerp(Quaternion.Euler(SegmentParked[i]), Quaternion.Euler(SegmentAligned[i]), k);
        }
        void PlaceRatwing(int cp)
        {
            if (Ratwing == null) return;
            Ratwing.gameObject.SetActive(true);
            if (cp <= L.CpRelay1) { if (RRig != null) RRig.HangOn(L.RatwingPerch, Vector3.left, L.RatBarR, L.RatBarHalf); if (BiavehState.SceneDone("BIA_05")) Ratwing.gameObject.SetActive(false); }      // QF46 (5): by his claws, under the platform (gone again once he has left)
            else if (cp == L.CpRelay2) { Ratwing.gameObject.SetActive(false); }
            else if (cp <= L.CpFight) { SetRat(new Vector3(L.ArchiveEntrance.x, 0f, L.ArchiveEntrance.z - 3f), 0f, RatwingRig.Mode.Perched, Vector3.forward); if (cp < L.CpFight) Ratwing.gameObject.SetActive(false); }
            else { SetRat(L.CompartmentIn, 0f, RatwingRig.Mode.Perched, Vector3.right); }
        }
        void SetRat(Vector3 ground, float h, RatwingRig.Mode m, Vector3 face)
        {
            Ratwing.position = ground; if (face.sqrMagnitude > 0.01f) Ratwing.rotation = Quaternion.LookRotation(Flat(face));
            if (RRig != null) { RRig.Height = h; RRig.Now = m; if (RRig.Body != null) RRig.Body.localPosition = new Vector3(0f, h, 0f); }
        }
        /// <summary>He flies from where he is to a point (ground position + height), wings beating; ends perched / clinging.</summary>
        IEnumerator FlyRat(Vector3 to, float toH, float secs, RatwingRig.Mode end = RatwingRig.Mode.Perched)
        {
            if (Ratwing == null || RRig == null) yield break;
            var a = Ratwing.position; float h0 = RRig.Height; var b = new Vector3(to.x, 0f, to.z);
            RRig.Now = RatwingRig.Mode.Fly; AudioKit.Play("ratwing_flap", Ratwing.position + Vector3.up * h0, 0.9f, 0.05f, AudioKit.Bus.Sfx, 60f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Ratwing.position = Vector3.Lerp(a, b, u);
                RRig.Height = Mathf.Lerp(h0, toH, u) + Mathf.Sin(u * Mathf.PI) * 3f;
                var d = Flat(b - a); if (d.sqrMagnitude > 0.01f) Ratwing.rotation = Quaternion.Slerp(Ratwing.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
                yield return null;
            }
            RRig.Height = toH; RRig.Now = end;
        }

        /// <summary>QF24 (13): a warm close-up of 7's face (three-quarter front, eye level; a touch closer for the smile).</summary>
        void HerFaceCloseUp(bool closer = false)
        {
            var h = Seven.Bone(HumanBodyBones.Head) != null ? Seven.Bone(HumanBodyBones.Head).position : P7 + Vector3.up * 1.6f;
            var f = Flat(Seven.transform.forward).normalized; var r = Vector3.Cross(Vector3.up, f);
            foreach (var a in new[] { 30f, -30f, 50f, -50f, 10f })
            {
                var d = Quaternion.Euler(0f, a, 0f) * f; var pos = h + d * (closer ? 1.05f : 1.4f) + Vector3.up * 0.02f;
                if (RideProbe.Overlap(pos, 0.2f, null, null, false) || !ChapterCamera.ClearLine(pos, h)) continue;
                Shoot(pos, h - Vector3.up * 0.04f, closer ? 30f : 34f, 0.01f); return;
            }
            Shoot(h + f * 1.4f + r * 0.4f, h, 34f, 0.01f);
        }

        // ------------------------------------------------------------------------------------------ BIA_03: a world inside
        IEnumerator Berth()
        {
            yield return Cutscene(true);
            MusicSystem.Play("biaveh_mothership", 3f);
            // the saucer has docked at the receiving berth: the bike lowers out of the bike hold, 7 comes down the beam
            Shoot(new Vector3(16f, 7f, -16f), new Vector3(0f, 2.5f, 4f), 52f, 0.01f);
            StartCoroutine(UI.Fade(0f, 1.6f));
            yield return Wait(1.4f);
            if (Saucer != null) ImageGate.Expect(Saucer, "the saucer in the receiving berth", 0f, "b01_"); else ImageGate.ExpectPoint(new Vector3(0f, 2.5f, 4f), "the receiving berth", 0f, "b01_");   // QF26 (2)
            yield return Shot("b01_the_receiving_berth");
            // QF69 (18): one order on every world (ArrivalOrder.Run) - 7 down the beam first, THEN the bike out of the hold onto its pad
            yield return ArrivalOrder.Run("the mothership", BiaSevenDown(), HoldBikeOut(L.BikePad, 90f));
            // Nela waits beside the overlook (BIA_02_14: "Follow the lights to the receiving berth")
            Shoot(P7 + new Vector3(-2.2f, 1.7f, -2.4f), L.NelaAt + Vector3.up * 1.3f, 44f, 0.5f);
            yield return Wait(1.2f);
            yield return Shot("b03_nela_waits_beside_the_overlook");
            yield return Cutscene(false);
            Objective("Join Nela at the overlook");
            yield return GuideWalk(new[] { L.OverlookAt + new Vector3(0.8f, 0f, -1.6f) }, "to the overlook");
            yield return Cutscene(true);
            Seven.Place(L.OverlookAt + new Vector3(0.6f, 0f, 0.9f), Vector3.left); Seven.Lock(true);
            if (Nela != null) Nela.Face(P7);
            // WIDE REVEAL: the interior city curves up the shell; the camera follows her upward gaze
            var c0 = P7 + new Vector3(2.6f, 1.6f, 1.2f); var c1 = P7 + new Vector3(1.6f, 1.18f, 0.85f);      // QF46: it ends close behind her, low: her dark figure against the bright city (from 6 m up it was one mid-gray)
            Shoot(c0, P7 + new Vector3(-20f, 2f, 0f), 52f, 0.01f);
            StartCoroutine(RevealAir(true));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 5f) { float u = Mathf.SmoothStep(0f, 1f, t); Cam.Shot(Vector3.Lerp(c0, c1, u), Vector3.Lerp(P7 + new Vector3(-20f, 2f, 0f), new Vector3(-230f, 120f, 10f), u), 1.2f, false, Mathf.Lerp(52f, 66f, u)); yield return null; }
            {
                // QF46: the subject is the city the camera sees on the shell (the old point lay behind a tower): the first of these
                // places up the curve that is in open view
                var from = Cam.transform.position; var city = new Vector3(-230f, 120f, 10f);
                foreach (var q in new[] { new Vector3(-190f, 70f, 10f), new Vector3(-190f, 70f, 45f), new Vector3(-190f, 70f, -30f), new Vector3(-150f, 45f, 25f), new Vector3(-150f, 45f, -15f), new Vector3(-120f, 30f, 5f) }) { var up = new Vector3(q.x, L.ShellRise(q.x, q.z) + 6f, q.z); if (ChapterCamera.ClearLine(from, up)) { city = up; break; } }
                ImageGate.ExpectPoint(city, "the city curving up the shell", 0f, "b04_");
            }
            yield return Shot("b04_the_city_curves_up_the_shell");
            yield return Say("BIA_03", 1, 3);                    // People live all the way up there? / Yes. Most of us never visit every district. / I can believe that.
            TwoShot((P7 + L.NelaAt) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.NelaAt - P7).normalized), 3.0f, 1.3f, 1.3f, 44f, 0.5f);
            yield return Say("BIA_03", 4, 5);                    // Remember where we parked. / It's the only saucer in the bay. I think I'll manage.
            // the memory echo across the passage: seated figures in a room that no longer exists; a resident stops, disoriented
            // QF24 (7) - Dan: she asked "What was that?" while the shot showed her looking away from it. Now she turns to the
            // echo, and the line plays OVER a shot of the memory itself (the fading seated figures, the disoriented resident)
            Seven.transform.rotation = Quaternion.LookRotation(Flat(L.EchoAt - P7));
            if (EchoBerth != null) EchoBerth.Set(true);
            // QF46 (9): the resident STOPS, a hand to their head, swaying (the script). The "kneel" clip never kneels: its whole body
            // hung 31-46 cm over the floor (SEAT CONTACT was right)
            if (ResidentA != null) { ResidentA.Face(L.EchoAt); ResidentA.Play("idle", 0.5f); BiavehDazed.On(ResidentA, true); }
            var toHer = Flat(P7 - L.EchoAt).normalized; var echoSide = Vector3.Cross(Vector3.up, toHer);
            Shoot(L.EchoAt + toHer * 3.4f + echoSide * 1.3f + Vector3.up * 1.5f, (L.EchoAt + (ResidentA != null ? ResidentA.transform.position : L.EchoAt)) * 0.5f + Vector3.up * 0.9f, 46f, 0.6f);
            yield return Wait(1.6f);
            yield return Shot("b05_the_memory_echo_a_resident_stops");
            yield return DialogueFraming.Over("the memory echo she asks about (QF24 7)", Say("BIA_03", 6, 6));   // What was that? (her voice over the memory)
            yield return Shot("qf24_07_what_was_that_over_the_memory");
            // QF23 (9): never hold 7 still while someone walks - a cut: Nela is already beside the resident
            if (Nela != null) { Nela.Stop(); var nAt = L.ResidentAAt + new Vector3(-0.9f, 0f, 0.6f); Nela.Place(nAt, L.ResidentAAt - nAt); Nela.Play("idle", 0.2f); Log("WALK CUT (QF23 9): BIA_03 - Nela is already beside the resident (no walk on screen)"); }
            Seven.Release(); Seven.Lock(true);
            Seven.transform.rotation = Quaternion.LookRotation(Flat(L.ResidentAAt - P7));
            TwoShot((P7 + L.ResidentAAt) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.ResidentAAt - P7).normalized), 3.4f, 1.1f, 1.0f, 44f, 0.5f);
            yield return Say("BIA_03", 7, 7);                    // A memory from the archive. The damaged relays are carrying it into our shared connection.
            if (EchoBerth != null) EchoBerth.Set(false);
            yield return Say("BIA_03", 8, 9);                    // The intruder did this? / Yes. Ratwing. He cuts one district off...
            Shoot(P7 + new Vector3(-1.2f, 1.6f, -1.6f), L.SealedGate, 40f, 0.5f);
            yield return Wait(0.6f);
            yield return Shot("b06_the_sealed_gate");
            yield return Cutaway("b06b_aboard_ratwing_his_ears_snap_forward", AboardCut.Mood.Watch, "him", 0.6f, "BIA_03_10");   // QF23 (10): Ratwing? - his ears snap forward
            yield return Say("BIA_03", 11, 12);                  // You heard that part, then. / I'm listening to all of it.
            BiavehDazed.On(ResidentA, false);
            if (Nela != null) { Nela.Play("idle", 0.2f); Nela.Place(L.NelaAt, L.DisplayAt - L.NelaAt); }      // QF23 (9): a cut, not a walk
            Complete("BIA_03");
            // ------------------------------------------------------------------ BIA_04: something worth stealing (at the display)
            if (Nela != null) Nela.Face(L.DisplayAt, true);
            Seven.Place(L.DisplayAt + new Vector3(1.6f, 0f, -0.4f), Vector3.left); Seven.Lock(true);
            Shoot(L.DisplayAt + new Vector3(2.6f, 1.9f, 2.4f), L.DisplayAt + Vector3.up * 1.1f, 44f, 0.01f);
            // (QF46 4: only the light above it - this lit the first renderer it found, the table itself: the white disc)
            if (RouteDisplay != null) foreach (var rr in RouteDisplay.GetComponentsInChildren<Renderer>()) if (rr.name == "RouteDisplay_Holo") Glow(rr, 0.9f);
            Glow(RouteLine, 0.12f); if (RouteMarks != null) foreach (var rr in RouteMarks) Glow(rr, 0.15f);
            yield return Wait(0.6f);
            yield return Shot("b07_the_temple_route_on_the_display");
            yield return Say("BIA_04", 1, 4);                    // He wants the archive... / To sell? / Or to make us pay... / Why the relays?
            // three routes illuminate: the three relays round the protected archive (shown, not captioned)
            if (RouteMarks != null) for (int i = 0; i < RouteMarks.Length; i++) { Glow(RouteMarks[i], 1.8f); AudioKit.Play("console_select", L.DisplayAt, 0.4f); yield return Wait(0.35f); }
            Glow(RouteLine, 1.2f);
            Shoot(L.DisplayAt + new Vector3(0.95f, 2.15f, 1.05f), L.DisplayAt + Vector3.up * 1.03f, 46f, 0.01f);
            ImageGate.ExpectPoint(L.DisplayAt + Vector3.up * 1.12f, "the three relays and their routes on the display", 4f, "_relays_");      // (both shots of it are named "..._relays_..."; without the name the cut aboard after them took it too)
            // QF46 (4): by id - the numbered range 5 also takes the inserted 05b / 05c
            StartCoroutine(ShotSoonB("q46_4_why_the_relays_the_three_routes", 1.0f));
            yield return DialogueFraming.Over("the three relays on the display (QF46 4)", SayIds("BIA_04_05"));   // They carry our thoughts between the districts. He broke them...
            yield return Shot("b08_three_relays_light_on_the_display");
            TwoShot((P7 + L.NelaAt) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.NelaAt - P7).normalized), 3.0f, 1.3f, 1.3f, 44f, 0.4f);
            if (Nela != null) Nela.Face(P7);
            yield return SayIds("BIA_04_05c");                   // So we fix all three, and he has nowhere left to hide. (QF63: BIA_04_05b cut - BIA_03_07 already said it)
            yield return Say("BIA_04", 6, 7);                    // That sounds promising. / You're enjoying this already.
            yield return Cutaway("b09_aboard_his_ear_flicks", AboardCut.Mood.Twitch, "ears", 1.8f, "BIA_04_08");   // I appreciate a well-defined problem.
            TwoShot((P7 + L.NelaAt) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.NelaAt - P7).normalized), 2.8f, 1.3f, 1.3f, 42f, 0.4f);
            if (Nela != null) { Nela.Face(P7); Nela.Play(Nela.HasState("point") ? "point" : "idle", 0.4f); }      // an open hand; she does not touch her
            yield return Say("BIA_04", 9, 12);                   // May I share the way with you? / Would you see my thoughts? / Only what you choose... / All right. Just the route.
            yield return RouteShare();
            // QF23 (15): how Panther sees in here - the hull would block the saucer's scanners, so Nela links them
            TwoShot((P7 + L.NelaAt) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.NelaAt - P7).normalized), 3.0f, 1.3f, 1.3f, 44f, 0.01f);
            yield return SayIds("BIA_04_N1");                    // I've linked your ship to our inner sensors. Your companion will be able to follow him.
            _ratLinked = true;
            yield return Cutaway("b10b_aboard_the_display_her_marker_and_ratwings", AboardCut.Mood.Hunt, "screen", 1.6f, "BIA_04_N2");   // Delighted. (far too pleased: glued to the screen)
            Complete("BIA_04");
            StartCoroutine(RevealAir(false));
            yield return Cutscene(false);
            // the objective comes from the story: the three relays she was shown
            if (Nela != null) Nela.Play("idle", 0.4f);
            Objective(RelayGoal("The first is east, past the service junction"));
            FreeBike = true;
        }
        /// <summary>BIA_04: the one-way route sharing - a navigation impression, distinct from her visions (those are films):
        /// in the world, a soft line of light runs out from her feet along the roads to the three relay districts, a high shot
        /// follows it, then it settles to three faint beacons over the city.</summary>
        IEnumerator RouteShare()
        {
            AudioKit.Play("bia_route_share", P7 + Vector3.up, 0.9f);
            var pts = new[] { P7, new Vector3(40f, 0f, 0f), new Vector3(120f, 0f, 0f), L.CabinetAt, new Vector3(200f, 0f, 0f), new Vector3(260f, 0f, 30f), L.Relay2At, new Vector3(230f, 0f, 66f), L.Relay3At };
            var dots = new System.Collections.Generic.List<GameObject>();
            var mat = Markers.Additive(1.6f);
            // QF46: the place that sees most of the three relays' beacons and the road to them (from the old spot a tower stood before them)
            var view = P7 + new Vector3(-8f, 36f, -20f); var relays = new[] { L.CabinetAt, L.Relay2At, L.Relay3At }; var seenRelay = L.Relay2At; int most = -1; float bestV = 1e9f;
            foreach (var x in new[] { -25f, 0f, 30f, 60f, 85f }) foreach (var z in new[] { -22f, -45f, -70f, 20f, 40f }) foreach (var y in new[] { 36f, 50f, 66f })
            {
                var c = new Vector3(x, y, z); if (RideProbe.Overlap(c, 0.6f, null, null, false)) continue;
                int n = 0; var first = L.Relay2At; foreach (var q in relays) if (ChapterCamera.ClearLine(c, q + Vector3.up * 14f)) { n++; first = q; }
                if (ChapterCamera.ClearLine(c, new Vector3(90f, 1f, 0f))) n++;
                float score = (c - view).magnitude; if (n > most || n == most && score < bestV) { most = n; bestV = score; view = c; seenRelay = first; }
            }
            Log($"b10 (QF46): camera {view}, {most} of 4 (the three relays' beacons, the road) in open view");
            Shoot(view, new Vector3(170f, 0f, 35f), 58f, 0.01f);
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                int n = Mathf.CeilToInt(Vector3.Distance(pts[i], pts[i + 1]) / 4f);
                for (int k = 0; k < n; k++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.transform.position = Vector3.Lerp(pts[i], pts[i + 1], k / (float)n) + Vector3.up * 0.4f; g.transform.localScale = Vector3.one * 0.55f; g.GetComponent<Renderer>().sharedMaterial = mat; dots.Add(g);
                    if (k % 3 == 0) yield return null;
                }
            }
            var beacons = new System.Collections.Generic.List<GameObject>();
            foreach (var p in new[] { L.CabinetAt, L.Relay2At, L.Relay3At })
            { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.transform.position = p + Vector3.up * 30f; g.transform.localScale = new Vector3(0.6f, 30f, 0.6f); g.GetComponent<Renderer>().sharedMaterial = Markers.Additive(0.8f); beacons.Add(g); }
            yield return Wait(1.2f);
            ImageGate.ExpectPoint(seenRelay + Vector3.up * 14f, "the relays and the line of light", 0f, "b10_");   // QF26 (2)
            yield return Shot("b10_the_shared_route_a_line_of_light_to_the_three_relays");
            Log("BIA_04: the route shared one way - a line of light along the roads to the three relays (a navigation impression, not a vision)");
            foreach (var g in dots) Destroy(g, 0.6f);
            _beacons = beacons;
            yield return Wait(0.6f);
        }
        System.Collections.Generic.List<GameObject> _beacons;
        void Beacon(int i, bool on) { if (_beacons != null && i < _beacons.Count && _beacons[i] != null) _beacons[i].SetActive(on); }

        // ------------------------------------------------------------------------------------------ BIA_05 + BIA_06: the first relay
        IEnumerator Relay1()
        {
            FreeBike = true;
            if (!BiavehState.SceneDone("BIA_05"))
            {
                Objective(RelayGoal("The first is east, past the service junction"));
                if (!Riding) yield return GetBackOn();
                yield return RideRoute(L.RideToJunction, "to the service junction", 7f);
                yield return StopBike(1.6f);
                yield return Cutscene(true);
                // QF46 (5): Panther sees his marker right over her on the display - "There. Above you." - and the camera looks up from her
                // and finds him: hanging upside down under the service platform, claws hooked over its bar, wings wrapped round him, half
                // hidden by its supports, his head turned down to her. He talks from there.
                _ratSeen = true; Cable(false);
                if (RRig != null) { RRig.HangOn(L.RatwingPerch, Vector3.left, L.RatBarR, L.RatBarHalf); RRig.LookTo = HerHeadB(); }
                var hangAt = L.RatwingPerch + Vector3.down * 1.35f;
                yield return Cutaway("b11a_aboard_the_display_he_has_him", AboardCut.Mood.Watch, "screen", 0.9f);
                // a LOW spot by her with a clear line BOTH ways to him (a ray from inside a one-sided face passes out unseen; the
                // reverse ray catches it)
                var lowCam = P7 + new Vector3(-2.6f, 0f, 1.4f); bool found = false; float bestLow = 1e9f;
                for (int ci = 0; ci < 60; ci++)
                {
                    float ang = ci % 12 * 30f, dist = 5.5f + ci / 12 * 1.5f;
                    var c = new Vector3(L.RatwingPerch.x, 0f, L.RatwingPerch.z) + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist; c.y = Mathf.Max(Ground.Height(c.x, c.z), L.ShellRise(c.x, c.z)) + 1.0f;
                    if (Vector3.Dot(Flat(c - L.RatwingPerch).normalized, Vector3.left) < 0.35f) continue;       // his face is toward her (west)
                    if (RideProbe.Overlap(c, 0.3f, HoverBike.IgnoreRoots, null, false) || !ChapterCamera.ClearLine(c, hangAt) || !ChapterCamera.ClearLine(hangAt, c) || !ChapterCamera.ClearLine(c, L.RatwingPerch + Vector3.down * 0.5f)) continue;
                    float score = Flat(c - P7).magnitude + Mathf.Abs(dist - 7f); if (score < bestLow) { bestLow = score; lowCam = c; found = true; }
                }
                if (!found) lowCam.y = Mathf.Max(Ground.Height(lowCam.x, lowCam.z), L.ShellRise(lowCam.x, lowCam.z)) + 1.0f;
                Log($"b11 low angle (QF46 5): camera {lowCam} - {(found ? "clear both ways" : "no clear spot")}, {Vector3.Angle(Vector3.ProjectOnPlane(hangAt - lowCam, Vector3.up), hangAt - lowCam):0} deg up to him");
                StartCoroutine(FogThin(0.6f, 0.3f));
                Shoot(lowCam, new Vector3(Mathf.Lerp(lowCam.x, hangAt.x, 0.8f), lowCam.y + 0.9f, Mathf.Lerp(lowCam.z, hangAt.z, 0.8f)), 44f, 0.01f);
                yield return Wait(0.3f);
                Cam.Shot(lowCam, hangAt, 1.1f, false, 36f); _lastShot = (lowCam, hangAt, 36f);      // the look up
                AudioKit.Play("ratwing_flap", L.RatwingPerch, 0.4f, 0f, AudioKit.Bus.Sfx, 50f);
                yield return DialogueFraming.Over("the look up at Ratwing hanging under the platform (QF46 5)", SayIds("BIA_05_01"));   // There. Above you.
                for (float t = 0f; t < 1.2f && !Cam.Settled; t += Time.deltaTime) yield return null;
                yield return Wait(0.5f);
                if (Ratwing != null) ImageGate.Expect(Ratwing, "Ratwing hanging under the platform", 0f, "b11_");   // QF26 (2)
                yield return Shot("b11_low_angle_ratwing_beneath_the_bridge");
                if (Ratwing != null) ImageGate.Expect(Ratwing, "Ratwing hanging under the platform", 0f, "q46_5");
                yield return Shot("q46_5_the_look_up_he_hangs_under_the_platform");
                if (RRig != null) Log(RRig.HangReport());
                if (Shots) { ImageGate.ExpectPoint(L.RatwingPerch + new Vector3(-0.02f, 0.06f, -0.145f), "his claws over the bar", 0f, "q46_5_his_claws"); yield return Cap.ShotFrom("q46_5_his_claws_over_the_bar", L.RatwingPerch + new Vector3(-1.15f, 0.12f, -1.25f), L.RatwingPerch + new Vector3(0.05f, -0.12f, 0f), 40f); }
                yield return Say("BIA_05", 2, 2);                // I see him.
                StartCoroutine(FogThin(0.35f, 1.0f));
                yield return Say("BIA_05", 3, 3);                // They've found someone to run their errands. (upside down, his face in frame)
                if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); }
                Seven.Lock(true); Seven.transform.rotation = Quaternion.LookRotation(Flat(L.RatwingPerch - P7));
                if (RRig != null) RRig.LookTo = HerHeadB();
                yield return Say("BIA_05", 4, 7);                // You've made quite a mess. / They can tidy up... (a wing flicks open) / For their own archive? / They seem very attached to it.
                RatKey(false);
                // he unfolds his wings, lets go and drops, swoops past cutting the junction's control cable, and launches into the shaft
                // (4) close enough to read: the wings opening from in front of him under the platform, then the fall from below it
                // (the camera stays on his chest through the drop and the swing upright), then the cable from beside it
                var wings = L.RatwingPerch + new Vector3(-4.3f, -2.7f, 1.1f); var fall = L.RatwingPerch + new Vector3(-4.6f, -6.0f, 2.3f);
                Vector3 Chest() => RRig != null && RRig.ChestBone != null ? RRig.ChestBone.position : hangAt;
                Shoot(wings, L.RatwingPerch + Vector3.down * 1.35f, 56f, 0.01f);
                if (RRig != null)
                {
                    bool falling = false; var track = StartCoroutine(TrackRat(() => falling ? fall : wings, () => falling ? Chest() : L.RatwingPerch + Vector3.down * 1.35f, 50f));
                    yield return RRig.LetGo(() =>
                    {
                        ImageGate.Expect(Ratwing, "Ratwing's wings wide open under the platform", 0f, "q46_5_he_unfolds"); StartCoroutine(Shot("q46_5_he_unfolds_his_wings"));
                    }, u =>
                    {
                        if (u == 0) { falling = true; Shoot(fall, Chest(), 50f, 0.01f); }
                        else { ImageGate.Expect(Ratwing, u == 1 ? "Ratwing falling head first" : "Ratwing swinging upright", 0f, u == 1 ? "q46_5_the_drop" : "q46_5_he_swings"); StartCoroutine(Shot(u == 1 ? "q46_5_the_drop_head_first" : "q46_5_he_swings_upright")); }
                    });
                    StopCoroutine(track);
                    var cutAt = Vector3.Lerp(L.ControlCableA, L.ControlCableB, 0.3f); bool done = false;
                    var by = new Vector3(135.6f, 5.2f, 5.6f); Shoot(by, cutAt + Vector3.down * 0.8f, 58f, 0.01f);
                    yield return SwoopPath(new[] { new Vector3(132.4f, 5.0f, -2.6f), new Vector3(131.0f, 5.3f, -0.6f), new Vector3(cutAt.x, cutAt.y - 1.15f, cutAt.z), new Vector3(137.4f, 8.6f, 3.6f), new Vector3(143f, 13f, 6f) }, 2.3f, u =>      // (round in front of her, up through the cable, clear of the pillar, the platform's legs and the bridge)
                    {
                        Cam.Shot(by, Vector3.Lerp(cutAt, Chest(), 0.75f), 0.25f, false, 58f);
                        if (done || (Chest() - cutAt).magnitude > 1.5f && u < 0.7f) return;
                        done = true; Cable(true); Sparks(cutAt, 110); AudioKit.Play("ast_power_down", cutAt, 0.8f, 0f, AudioKit.Bus.Sfx, 60f); CameraShake.Quake(0.08f, 0.15f);
                        ImageGate.Expect(Ratwing, "Ratwing tearing through the control cable", 0f, "q46_5_he_cuts"); StartCoroutine(ShotSoonB("q46_5_he_cuts_the_control_cable", 0.04f));
                    });
                    StartCoroutine(SwoopPath(new[] { new Vector3(148f, 24f, 3f), new Vector3(158f, 36f, -16f), L.ShaftTop }, 3.6f));
                    Log("BIA_05 (QF46 5): he let go, dropped, swung upright, cut the control cable and flew for the shaft - " + RatwingRig.HangSummary());
                }
                StartCoroutine(FogThin(0f, 1.0f));
                { var d = Flat(new Vector3(150f, 0f, -8f) - P7).normalized; Shoot(P7 - d * 3.6f + Vector3.Cross(Vector3.up, d) * 1.4f + Vector3.up * 1.2f, P7 + d * 8f + Vector3.up * 4.2f, 54f, 0.01f); }
                yield return Say("BIA_05", 8, 11);               // Follow him. / Panther. / We should establish where he's going. / Is your ear doing that little twitch?
                for (float t = 0f; t < 4f && RRig != null && RRig.Height < 45f; t += Time.deltaTime) yield return null;      // (never switched off while he is still in view)
                if (Ratwing != null) Ratwing.gameObject.SetActive(false);
                yield return Cutaway("b13_aboard_his_ear_twitches_then_still", AboardCut.Mood.Twitch, "ears", 2.6f);
                yield return Cutaway("b13b_aboard_composed_repair_the_relay", AboardCut.Mood.Composed, "him", 0.4f, "BIA_05_13");   // Repair the relay. (sits up straight)
                yield return Say("BIA_05", 14, 14);              // Thought so.
                yield return SayIds("BIA_05_N1");                // QF23 (12): what's wrong + what she'll do; QF63: "...once its district is whole again, they'll hear us." (they do only after the bridge)
                Complete("BIA_05");
                yield return Cutscene(false);
            }
            if (!BiavehState.StepDone("relay1"))
            {
                Objective("Repair the relay - the damaged one at the junction (X)" + RelayLine);
                yield return Interact(L.CabinetView, "Repair the relay", "repair relay 1", "The damaged relay at the junction, east side", new[] { L.CabinetView });
                yield return Cutscene(true);
                Shoot(L.CabinetAt + new Vector3(-2.2f, 1.8f, -2.4f), L.CabinetAt + Vector3.up * 1.2f, 40f, 0.01f);
                Beacon(0, false);                                                 // QF46: the beacon's light column stood over the relay and filled a third of these shots
                yield return RelayTouch(Relay1Lamp, "relay 1");                   // QF24 (10): her palm on the plate, the node lights, the petals open, the light runs out
                Glow(Relay1Lamp, 1.8f);
                yield return Wait(0.6f);
                yield return Shot("b14_relay_one_repaired_its_light_returns");
                Seven.Release();
                yield return Cutscene(false);
            }
            // BIA_06: the relay controls a suspended bridge - stranded residents on the far side
            if (!BiavehState.StepDone("bridge"))
            {
                yield return Cutscene(true);
                Shoot(new Vector3(146f, 6f, 10f), new Vector3(178f, -2f, -1f), 50f, 0.01f);
                if (EchoBridge != null) EchoBridge.Set(true);
                yield return Wait(1.4f);
                ImageGate.ExpectPoint(BridgeSegments != null && BridgeSegments.Length > 1 && BridgeSegments[1] != null ? BridgeSegments[1].position + Vector3.up * 0.5f : new Vector3(170f, 0f, 0f), "the bridge out of line", 0f, "b15_"); yield return Shot("b15_the_bridge_out_of_line_the_echo_of_an_old_span");
                yield return SayIds("BIA_06_N1");                // QF63: He cut the cable that held our bridge in line (the cable his swoop cut in BIA_05) - our people are stranded
                Shoot(new Vector3(150f, 2f, 4f), L.FarSide + new Vector3(3f, 1.2f, -0.6f), 13f, 0.01f);       // (QF46: a long lens - they were specks)
                if (Crossers != null && Crossers.Length > 0 && Crossers[0] != null) Crossers[0].Play(Crossers[0].HasState("wave") ? "wave" : "idle", 0.3f);
                yield return Wait(1.2f);
                yield return Shot("b16_residents_stranded_on_the_far_side");
                yield return SayIds("BIA_06_N2");                // the bridge's service controls are at the chasm's edge
                yield return Cutscene(false);
                // QF43 (15): the climb with a purpose - the alignment controls are up on the relay housing by the junction
                var cs = ClimbSection.Current;
                if (cs != null && cs.Placed && cs.S.Lever && cs.gameObject.scene == gameObject.scene)
                {
                    Objective("Align the bridge - climb the relay housing to its controls" + RelayLine);
                    cs.Arm();
                    if (Auto || DemoBoot.PlayerSim) StartCoroutine(cs.RunBot(DemoBoot.PlayerSim));
                    yield return Until(() => cs.LeverPulled, "climb the relay housing and align the bridge", 150f,
                        "The relay housing beside the junction: jump up to its ledge (A), shimmy along, climb up, up the step - the controls are on top (X)", cs.LeverAt, () => cs.StartCoroutine(cs.Pull()));
                    while (ClimbSection.BotActive) yield return null;
                    StartCoroutine(cs.SayDone());
                }
                else
                {
                    Objective("Align the bridge - the service controls by the chasm (X)" + RelayLine);
                    yield return Interact(L.BridgeControlView, "Align the bridge", "align the bridge", "The service controls at the chasm's edge, north of the road", new[] { L.BridgeControlView });
                }
                yield return Cutscene(true);
                Shoot(new Vector3(152f, 9f, -16f), new Vector3(170f, 0f, 0f), 54f, 0.01f);
                if (BridgeLever != null) StartCoroutine(Swing(BridgeLever, -70f, 0.5f, true));
                AudioKit.Play("bia_bridge", new Vector3(170f, 0f, 0f), 1f, 0f, AudioKit.Bus.Sfx, 90f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 3f) { PlaceSegments(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                PlaceSegments(1f); SetZone("Bridge", true); BiavehState.DoStep("bridge");
                CameraShake.Quake(0.25f, 0.25f);
                ImageGate.ExpectPoint(new Vector3(170f, 0.6f, 0f), "the bridge in line", 0f, "b17_"); yield return Shot("b17_the_bridge_settles_into_line");
                // the waiting residents cross; one struggles with a container of seedlings
                // QF23 (13c, 9): no long wait - a cut: the residents are already most of the way across; the one with the
                // seedlings walks the last couple of metres to her (a carrying walk: legs stepping, the tray held in both arms)
                Seven.Place(new Vector3(149f, 0f, -2.6f), Vector3.right); Seven.Lock(true);
                var r1 = Crossers != null && Crossers.Length > 0 ? Crossers[0] : null;
                if (Crossers != null) for (int i = 1; i < Crossers.Length; i++) if (Crossers[i] != null) { Crossers[i].Place(new Vector3(152.5f + i * 1.8f, 0f, 1.6f - i * 0.8f), Vector3.left); Crossers[i].WalkTo(new Vector3(60f - i * 3f, 0f, 3.6f), 1.6f); }
                if (r1 != null) { r1.CarryItem = Seedlings; r1.Carry = true; if (Seedlings != null) Seedlings.gameObject.SetActive(true); r1.Place(new Vector3(153.8f, 0f, -2.0f), Vector3.left); r1.WalkTo(new Vector3(151.0f, 0f, -2.2f), 1.45f); }
                Shoot(new Vector3(146f, 1.6f, -7f), new Vector3(155f, 1.2f, -1f), 46f, 0.01f);
                Log("WALK CUT (QF23 9, 13c): the residents are already most of the way across - the seedlings resident walks the last 2.8 m (a carrying walk)");
                for (float t = 0f; t < 2.5f && r1 != null && r1.Busy; t += Time.deltaTime) yield return null;
                yield return Shot("b17b_she_carries_the_tray_legs_stepping");
                if (r1 != null) { r1.Face(P7); Seven.transform.rotation = Quaternion.LookRotation(Flat(r1.transform.position - P7)); TwoShot((P7 + r1.transform.position) * 0.5f, Vector3.Cross(Vector3.up, Flat(r1.transform.position - P7).normalized), 3.0f, 1.2f, 1.2f, 42f, 0.4f); }
                yield return Shot("b18_the_seedlings_resident");
                yield return Say("BIA_06", 1, 1);                // Thank you. We thought we might be here all day.
                // QF24 (11): "What are you carrying?" - the shot SHOWS the overflowing tray (over her shoulder onto it), then the
                // resident explains (seedlings for the upper gardens: every district grows a few for the others)
                var tray = Seedlings != null ? Seedlings.position : (r1 != null ? r1.transform.position + Vector3.up * 1.1f : P7);
                { var d = Flat(tray - P7).normalized; var sd = Vector3.Cross(Vector3.up, d); Shoot(P7 + Vector3.up * 1.55f - d * 0.55f + sd * 0.45f, tray, 34f, 0.01f); }
                yield return DialogueFraming.Over("the overflowing tray of seedlings (QF24 11)", SayIds("BIA_06_02"));   // What are you carrying? (QF25 3: the id alone - Say(2, 2) also took the inserted 02a / 02b, which then played again)
                yield return Shot("qf24_11_what_are_you_carrying_the_tray");
                if (r1 != null) TwoShot((P7 + r1.transform.position) * 0.5f, Vector3.Cross(Vector3.up, Flat(r1.transform.position - P7).normalized), 3.0f, 1.2f, 1.2f, 42f, 0.4f);
                yield return SayIds("BIA_06_02a", "BIA_06_02b");   // Seedlings for the upper gardens... / They look a bit big for seedlings.
                StartCoroutine(LeafFlop(0.9f));                    // QF69 (16): a leaf flops onto the resident's face on the punchline
                yield return Say("BIA_06", 3, 4);                  // They were seeds when the bridge broke. / Heh. Then you'd better get them up there.
                if (r1 != null) r1.WalkTo(new Vector3(60f, 0f, 3.6f), 1.2f);   // she carries on, the tray in her arms
                // the first district reconnects: distant lights return; a security partition closes across one of his routes
                // QF46 (4): the pay-off - its lights come back one after another, the memory of the old span fades, Nela says what it
                // did; then the barrier it can work again closes across his way, and lights on the sensor map
                BiavehState.DoStep("relay1"); Network();
                yield return Say("BIA_06", 5, 5);                // We have the crossing. Everyone is through.
                Shoot(new Vector3(152f, 3.2f, -9f), new Vector3(146f, 6.5f, 14f), 62f, 0.01f);
                yield return Wait(0.3f);
                if (EchoBridge != null) EchoBridge.Set(false, false);
                StartCoroutine(DistrictBack(DistrictLights1, L.CabinetAt));
                yield return DialogueFraming.Over("the first district's lights coming back (QF46 4)", SayIds("BIA_06_N3"));   // That district can hear us again.
                ImageGate.ExpectPoint(new Vector3(146f, 7f, 14f), "the first district's lights", 0f, "q46_4"); yield return Wait(0.5f);
                yield return Shot("q46_4_relay_1_the_districts_lights_return");
                ShootFace("the barrier closing across his way", L.PartitionA, Vector3.forward, 15f, 12f, 42f, null, "b19_");
                if (PartitionA != null) StartCoroutine(Drop(PartitionA, 26f, 0f, 2.2f));
                AudioKit.Play("bia_partition", L.PartitionA, 1f, 0f, AudioKit.Bus.Sfx, 200f);
                yield return Wait(2.4f);
                yield return Shot("b19_district_lights_return_a_partition_closes_his_route");
                yield return Cutaway("b19b_aboard_watching_his_marker", AboardCut.Mood.Hunt, "screen", 1.4f, "BIA_06_06");   // And he's lost that passage. (glued to his marker: the barrier lit on the map, his trail turning back)
                yield return Say("BIA_06", 7, 7);                // Still watching him?
                yield return Cutaway("b19c_aboard_batting_a_cable_then_composed", AboardCut.Mood.Bat, "wide", 1.4f);
                yield return Cutaway("b19d_aboard_someone_should", AboardCut.Mood.Composed, "him", 0.3f, "BIA_06_08");   // Someone should. (snaps back to dignity)
                Complete("BIA_06");
                Log($"relay 1 restored: the bridge aligned, the residents crossed, partition A closed his route - Relays {RelaysDone} / 3");
                yield return Cutscene(false);
            }
        }
        IEnumerator Swing(Transform t, float deg, float secs, bool x = false) { var a = t.localRotation; var b = a * (x ? Quaternion.Euler(deg, 0f, 0f) : Quaternion.Euler(0f, deg, 0f)); for (float k = 0f; k < 1f; k += Time.deltaTime / secs) { t.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, k)); yield return null; } }
        IEnumerator Drop(Transform t, float fromY, float toY, float secs) { DoorSweep.Begin($"mothership {t.name} {(toY < fromY ? "shuts" : "opens")}", t, secs); var h = Home(t); for (float k = 0f; k < 1f; k += Time.deltaTime / secs) { t.localPosition = h + new Vector3(0f, Mathf.Lerp(fromY, toY, k * k), 0f); yield return null; } t.localPosition = h + new Vector3(0f, toY, 0f); CameraShake.Quake(0.2f, 0.2f); }

        // ------------------------------------------------------------------------------------------ BIA_07: the overlapping garden
        IEnumerator Garden()
        {
            FreeBike = true;
            Objective(RelayGoal("The second is in the garden district, north"));
            if (!Riding) yield return GetBackOn();
            yield return RideRoute(L.RideToGarden, "to the garden", 7f);
            yield return GetOff();
            Objective("Find the second relay in the garden" + RelayLine);
            if (EchoGarden != null) EchoGarden.Set(true);
            StartCoroutine(SayIds("BIA_07_N1", "BIA_07_N2"));     // QF23 (14): the garden is remembering itself... / Look for what's real. (she keeps control)
            yield return GuideWalk(new[] { new Vector3(260f, 0f, 70f), L.EchoDoor + new Vector3(0f, -1.6f, -3f) }, "into the garden");
            if (Shots)
            {
                // QF46 (6): the garden from the player's camera, then each kind of bed close up
                ImageGate.Expect(Seven.transform, "7 in the garden", 0f, "q46_6"); yield return Shot("q46_6_the_garden_the_players_view");
                var beds = L.GardenPlanters(); var kinds = new[] { "tree", "clipped_shrub", "nursery", "ring_sculpture", "bench_and_flowers" };
                for (int b = 0; b < 5 && b < beds.Count; b++) { ImageGate.ExpectPoint(beds[b] + new Vector3(1.0f, 0.62f, -1.07f), "a garden bed: " + kinds[b], 0f, "q46_6_bed_"); yield return Cap.ShotFrom("q46_6_bed_" + kinds[b], beds[b] + new Vector3(2.9f, 2.0f, -3.1f), beds[b] + Vector3.up * (b == 0 ? 2.2f : 0.9f), b == 0 ? 60f : 46f); }
            }
            yield return Cutscene(true);
            Seven.Place(L.EchoDoor + new Vector3(0.6f, -1.6f, -2.2f), Vector3.forward); Seven.Lock(true);
            // an old garden overlays the current one: a remembered doorway in the wall
            Shoot(P7 + new Vector3(-2.6f, 1.7f, -2.8f), L.EchoDoor, 46f, 0.01f);
            yield return Wait(0.8f);
            yield return Shot("b20_the_overlapping_garden_a_remembered_doorway");
            while (Dlg.Busy) yield return null;
            yield return SayIds("BIA_07_N3");                    // QF23 (12): the second relay is behind the garden wall - its old door was sealed
            SubjectLook.Set("BIA_07_01", "the remembered doorway in the wall", () => L.EchoDoor, 2.6f);
            yield return Say("BIA_07", 1, 1);                    // QF63: I can see it. The old door, right through the wall. (the echo shows where it was)
            Shoot(P7 + new Vector3(1.6f, 1.2f, -1.4f), L.SeamAt, 36f, 0.5f);
            yield return Say("BIA_07", 2, 2);                    // There's a seam. Lower down.
            yield return Shot("b21_the_seam_lower_down");
            yield return Cutscene(false);
            // the remembered door itself can't be walked through - find its physical release
            if (!BiavehState.StepDone("seam"))
            {
                Objective("Open the seam's release (X)" + RelayLine);
                yield return Interact(L.SeamView, "Open the release", "the seam's release", "The seam low in the wall, right of the remembered doorway", new[] { L.SeamView });
                yield return Cutscene(true);
                Seven.Place(L.SeamView, Vector3.forward); Seven.PlayAnim("crouch_idle", 0.3f);
                yield return Say("BIA_07", 3, 3);                // Mm. Found it.
                AudioKit.Play("bia_seam", L.SeamAt, 1f, 0f, AudioKit.Bus.Sfx, 30f);
                if (SeamPanel != null) { DoorSweep.Begin("mothership SeamPanel opens", SeamPanel, 1.2f); var a = SeamPanel.localPosition; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { SeamPanel.localPosition = Vector3.Lerp(a, Home(SeamPanel) + new Vector3(1.9f, 0f, 0f), Mathf.SmoothStep(0f, 1f, t)); yield return null; } }
                BiavehState.DoStep("seam"); Beacon(1, false);       // (QF46: the beacon's light column stood over the very relay this shot shows)
                Shoot(L.Relay2At + new Vector3(-2.4f, 1.8f, -3f), L.Relay2At + Vector3.up * 1.2f, 42f, 0.01f);
                yield return Wait(0.5f);
                ImageGate.ExpectPoint(L.Relay2At + new Vector3(-0.12f, 1.35f, -0.32f), "the relay behind the panel", 0f, "b22_"); yield return Shot("b22_the_panel_slides_back_the_relay_behind_it");
                Seven.Release();
                yield return Cutscene(false);
            }
            Objective("Reconnect the second relay (X)" + RelayLine);
            yield return Interact(L.Relay2View, "Reconnect the relay", "reconnect relay 2", "Behind the panel that slid back, right of the seam", new[] { L.Relay2View });
            yield return Cutscene(true);
            yield return RelayTouch(Relay2Lamp, "relay 2", false, 0.2f);       // QF24 (10): her palm on its plate - then Ratwing interrupts
            // Ratwing returns: he lands beyond the glass partition and tries to reach its external controls
            if (Ratwing != null) { Ratwing.gameObject.SetActive(true); SetRat(L.RatwingGarden + new Vector3(10f, 0f, 14f), 9f, RatwingRig.Mode.Fly, Vector3.back); }
            StartCoroutine(FlyRat(new Vector3(L.RatwingGarden.x, 0f, L.RatwingGarden.z), 0f, 1.8f));
            Shoot(P7 + new Vector3(-1.4f, 1.6f, -2.2f), L.RatwingGarden + Vector3.up * 1.4f, 46f, 0.01f);
            yield return Wait(1.9f);
            AudioKit.Play("ratwing_strike", L.GlassAt + Vector3.up * 1.6f, 1f, 0f, AudioKit.Bus.Sfx, 40f); CameraShake.Quake(0.2f, 0.2f);
            yield return Shot("b23_ratwing_beyond_the_glass");
            yield return Say("BIA_07", 4, 5);                    // Leave it alone. / You first.
            // QF23 (15b): set the threat up - the service opening above the glass (a beat on it), the control beside her (lit)
            Shoot(P7 + new Vector3(-1.6f, 1.3f, -2.8f), L.UpperOpening, 40f, 0.5f);
            Glow(OpeningLamp, 1.4f);
            SubjectLook.Set("BIA_07_N4", "the service opening above the glass", () => L.UpperOpening, 2f);
            var line = StartCoroutine(SayIds("BIA_07_N4"));       // There's a service opening above the glass. The control's beside you. (QF63: no longer answers BIA_07_07 before she asks)
            yield return Wait(1.6f);
            ImageGate.ExpectPoint(L.UpperOpening, "the service opening above the glass"); yield return Shot("b24_the_upper_opening");
            yield return line;                                    // QF76 (6): the shot stays on the opening until she has finished saying it
            Shoot(L.OpeningControl + new Vector3(-1.6f, 1.4f, -1.8f), L.OpeningControl + Vector3.up * 1.0f, 36f, 0.4f);
            yield return Wait(1.0f);
            yield return Shot("b24b_the_control_beside_her_lit");
            // he glances up at the gap and gathers his feet under him (a clear close shot) - what Panther reads
            if (Ratwing != null) Shoot(Ratwing.position + Ratwing.forward * 3.2f + Ratwing.right * 1.4f + Vector3.up * 1.6f, Ratwing.position + Vector3.up * 1.4f, 34f, 0.01f);
            if (RRig != null) { RRig.Now = RatwingRig.Mode.Perched; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { RRig.LookUp = Mathf.SmoothStep(0f, 1f, t); yield return null; } }
            yield return Wait(0.5f);
            if (RRig != null) for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { RRig.Gather = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            yield return Shot("b24c_he_glances_up_and_gathers_his_feet");
            Shoot(P7 + new Vector3(-1.6f, 1.3f, -2.8f), L.UpperOpening, 40f, 0.3f);
            yield return Say("BIA_07", 6, 8);                    // He's looking at the upper opening. / Can he get through? / Yes. Close it now.
            Seven.Release();
            yield return Cutscene(false);
            Objective("Close the upper opening - now (X at its control)" + RelayLine);
            Glow(OpeningLamp, 1.4f);
            yield return Interact(L.OpeningControlView, "Close the opening", "close the upper opening", "The control beside the relay, right", new[] { L.OpeningControlView });
            if (RRig != null) { RRig.LookUp = 0f; RRig.Gather = 0f; }
            yield return Cutscene(true);
            AudioKit.Play("bia_partition", L.UpperOpening, 0.9f, 0f, AudioKit.Bus.Sfx, 60f);
            Shoot(P7 + new Vector3(-2f, 1.2f, -3.2f), L.UpperOpening + Vector3.down * 2f, 46f, 0.01f);
            if (UpperShutter != null) StartCoroutine(Drop(UpperShutter, 3.2f, 0f, 0.8f));
            // he finds it blocked and launches away along the only remaining route
            if (Ratwing != null) { yield return Wait(0.6f); RRig.Now = RatwingRig.Mode.Fly; StartCoroutine(FlyRat(new Vector3(L.UpperOpening.x, 0f, L.UpperOpening.z + 3f), 7f, 0.8f, RatwingRig.Mode.Fly)); yield return Wait(0.9f); AudioKit.Play("ratwing_strike", L.UpperOpening, 0.8f, 0f, AudioKit.Bus.Sfx, 40f); }
            yield return Shot("b25_the_opening_shut_he_finds_it_blocked");
            if (Ratwing != null) { yield return FlyRat(new Vector3(230f, 0f, 140f), 30f, 2.2f, RatwingRig.Mode.Fly); Ratwing.gameObject.SetActive(false); }
            Seven.Release(); Seven.Lock(true);
            TwoShot(P7 + Vector3.forward * 2f, Vector3.right, 3.2f, 1.2f, 1.3f, 44f, 0.5f);
            yield return Say("BIA_07", 9, 12);                   // How did you know? / He looked at the gap... / You really have been watching. / Mm-hmm.
            // the second district reconnects, the garden echo fades
            BiavehState.DoStep("relay2"); Network(); if (Dev(Relay2Lamp) != null) StartCoroutine(Dev(Relay2Lamp).Restore()); else Glow(Relay2Lamp, 1.8f); Beacon(1, false);
            AudioKit.Play("bia_relay_on", L.Relay2At, 1f, 0f, AudioKit.Bus.Sfx, 60f);
            // QF46 (4): the garden as it is comes back - its lights one after another, the remembered one fading, Nela's line over it
            Shoot(new Vector3(251f, 6.5f, 66f), new Vector3(264f, 2.2f, 91f), 56f, 0.01f);
            yield return Wait(0.4f);
            ImageGate.ExpectPoint(new Vector3(262f, 2f, 88f), "the garden district", 0f, "q46_4"); yield return Shot("q46_4_relay_2_the_echo_before_it_fades");
            if (EchoGarden != null) EchoGarden.Set(false);
            StartCoroutine(DistrictBack(DistrictLights2, L.Relay2At));
            yield return DialogueFraming.Over("the garden district coming back (QF46 4)", SayIds("BIA_07_N5"));   // Two districts. He's running out of room.
            yield return Wait(0.8f);
            ImageGate.ExpectPoint(new Vector3(262f, 2f, 88f), "the garden district", 0f, "q46_4"); yield return Shot("q46_4_relay_2_the_garden_is_back");
            ImageGate.ExpectPoint(new Vector3(262f, 2f, 88f), "the garden, clear again", 0f, "b26_"); yield return Shot("b26_the_garden_clears_district_two_reconnects");
            Complete("BIA_07");
            Log($"relay 2 restored: the seam found, the upper opening shut on him - Relays {RelaysDone} / 3");
            yield return Cutscene(false);
        }

        // ------------------------------------------------------------------------------------------ BIA_08: the quiet passage
        public bool QuietInside { get; private set; }
        IEnumerator Passage()
        {
            FreeBike = true;
            Objective(RelayGoal("The third is beyond the shielded passage, west of the garden"));
            if (!Riding) yield return GetBackOn();
            yield return RideRoute(L.RideToPassage, "to the quiet passage", 6f);
            yield return StopBike(1.4f);
            // she parks the bike at its entrance (QF23: never rolled through into the passage entry)
            if (Riding && Bike.transform.position.x < 209f) Bike.Place(L.PassagePark, 270f);
            if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); FollowCamera(); }
            yield return Cutscene(true);
            Seven.Place(L.PassageDoor + new Vector3(2.2f, 0f, 0f), Vector3.left); Seven.Lock(true);
            TwoShot(L.PassageDoor + new Vector3(3f, 0f, 0f), Vector3.forward, 3.4f, 1.3f, 1.3f, 44f, 0.01f);
            yield return Shot("b27_the_shielded_passage_the_bike_parked");
            yield return SayIds("BIA_08_N1");                    // QF23 (16a): the relay sits inside the archive's shielding - nothing reaches through it
            yield return Say("BIA_08", 1, 2);                    // I'll lose you beyond that door. / Only until I reach the other side.
            // QF63 (Dan): BIA_08_03 is a silent beat - his long look at her, no word (it was "Hmm."), so "You did the pause." is true
            yield return Cutaway("b28a_aboard_his_long_look_no_word", AboardCut.Mood.Watch, "him", 1.5f);
            Log("BIA_08_03 (QF63): the pause - Panther's long look at her aboard, 1.5 s, no line");
            yield return Say("BIA_08", 4, 5);                    // I know. I'll be careful. / I hadn't said anything.
            yield return SayIds("BIA_08_06");                    // You did the pause.
            yield return Cutaway("b28_aboard_my_paws_he_lifts_one", AboardCut.Mood.Paws, "him", 1.2f, "BIA_08_06a");   // My... paws? (looks down at his front paws, lifts one)
            yield return SayIds("BIA_08_06b");                   // Pause. The silence. (a laugh she can't hold in)
            yield return Cutaway("b28b_aboard_an_expressive_pause_paw_down", AboardCut.Mood.Composed, "him", 0.3f, "BIA_08_07");   // Ah. An expressive pause. (the paw set down very neatly)
            yield return SayIds("BIA_08_08");                    // See you on the other side.
            yield return Cutscene(false);
            FreeBike = false;
            Objective("Open the shielded door (X)" + RelayLine);
            yield return Interact(L.PassageDoor + new Vector3(1.4f, 0f, 0f), "Open the door", "open the shielded door", "The door at the end of the road, west", new[] { L.PassageDoor + new Vector3(1.4f, 0f, 0f) });
            yield return DoorMove(PassageDoor, true);
            ShieldThreshold(L.PassageDoor);                      // QF23 (16a): the shielding shows - a shimmering threshold, the link drops
            QuietInside = true; MusicSystem.Silence("the shielded quiet passage (the link and the music drop inside)", 180f);   // QF24 (21): a declared silence
            Log("BIA_08: inside the shielded passage - no Panther (no telepathy lines play in here), music down");
            // QF46 (7): panel A opens the outer door; inside, the climb to the loose coupling (Airlock) opens the inner one
            StartCoroutine(SayIds("BIA_08_N2"));                 // QF23 (12): An airlock. One door at a time.
            Objective("Get through the airlock" + RelayLine);
            yield return Interact(L.LockPanelA + new Vector3(0f, 0f, 1.2f), "Open the airlock", "airlock door A", "The panel beside the first airlock door", new[] { L.LockPanelA + new Vector3(0f, 0f, 1.2f) });
            Glow(PanelALamp, 1.4f);
            StartCoroutine(DoorMove(LockDoorA, true)); SetZone("LockDoorA", true);
            yield return Wait(0.6f);
            yield return Shot("b29_airlock_door_a_opens");
            yield return GuideWalk(new[] { new Vector3(191f, 0f, 66f) }, "into the airlock");
            yield return Airlock();                              // QF46 (7): the tall chamber, the climb, the coupling pushed home by hand
            yield return Shot("b31_door_a_shut_behind_her_door_b_open");
            if (EchoRelay3 != null) EchoRelay3.Set(true);        // QF46 (4): the break here leaks a memory too
            Objective("Restore the third relay (X)" + RelayLine);
            yield return Interact(L.Relay3View, "Restore the relay", "restore relay 3", "At the end of the passage", new[] { L.Relay3View });
            yield return Cutscene(true);
            Beacon(2, false);                                                     // (as at relay 1)
            yield return RelayTouch(Relay3Lamp, "relay 3");                       // QF24 (10)
            AudioKit.Play("bia_relay_on", L.Relay3At, 1f, 0f, AudioKit.Bus.Sfx, 60f);
            BiavehState.DoStep("relay3"); Network(); Glow(Relay3Lamp, 1.8f);
            Shoot(L.Relay3At + new Vector3(3f, 1.7f, 2.4f), L.Relay3At + Vector3.up * 1.2f, 42f, 0.01f);
            yield return Wait(1.2f);
            yield return Shot("b32_relay_three_restored");
            // QF46 (4): the pay-off - the remembered figures fade, the room's lights return, Nela speaks out of the relay itself (it
            // carries the districts' thoughts; Panther's own link still can't get in here); then the third barrier closes over the city
            Shoot(L.Relay3At + new Vector3(8.5f, 2.6f, -5.2f), L.Relay3At + new Vector3(0.6f, 1.6f, 1.6f), 56f, 0.01f);
            yield return Wait(0.3f);
            if (EchoRelay3 != null) EchoRelay3.Set(false, false);
            StartCoroutine(DistrictBack(DistrictLights3, L.Relay3At));
            yield return Wait(2.2f);                             // QF63: BIA_08_N4 cut - the relay's lights, the district and the barrier say it
            ImageGate.ExpectPoint(L.Relay3At + Vector3.up * 1.2f, "the third relay", 0f, "q46_4"); yield return Shot("q46_4_relay_3_the_memory_fades_the_lights_return");
            if (PartitionC != null)
            {
                ShootFace("the third barrier", L.PartitionC + Vector3.up * 3f, Vector3.right, 15f, 14f, 42f, null, "q46_4_relay_3_the_third"); StartCoroutine(ShotSoonB("q46_4_relay_3_the_third_barrier_coming_down", 1.1f));
                StartCoroutine(Drop(PartitionC, 26f, 0f, 1.8f)); AudioKit.Play("bia_partition", L.PartitionC, 1f, 0f, AudioKit.Bus.Sfx, 200f);
                yield return Wait(2.3f);
                ImageGate.ExpectPoint(L.PartitionC + (Cam.transform.position - L.PartitionC).normalized * 1.8f, "the third barrier closed", 0f, "q46_4"); yield return Shot("q46_4_relay_3_the_third_barrier_closes");
            }
            // she opens the exit: the doors stand open back to the road
            StartCoroutine(DoorMove(LockDoorA, true)); SetZone("LockDoorA", true);
            QuietInside = false;
            Seven.Release(); Seven.Lock(true);
            // QF24 (13) - Dan: "a long shot of just a wall". A telepathic exchange used to sit on whatever the camera faced (the
            // speaker check exempted Panther's lines). Now: a warm close-up of HER face as she steps out (the relief, the small
            // smile on "Overrated."), and for his lines the cutaway to him aboard, in the pilot's chair
            HerFaceCloseUp();
            yield return Say("BIA_08", 9, 9);                    // Panther?
            yield return Cutaway("qf24_13a_aboard_here", AboardCut.Mood.Composed, "him", 0.3f, "BIA_08_10");   // Here.
            HerFaceCloseUp();
            yield return Say("BIA_08", 11, 11);                  // Good.
            yield return Cutaway("qf24_13b_aboard_how_was_the_silence", AboardCut.Mood.Watch, "him", 0.3f, "BIA_08_12");   // How was the silence?
            HerFaceCloseUp(true);
            yield return Say("BIA_08", 13, 13);                  // Overrated. (the small smile)
            yield return Shot("qf24_13c_overrated_her_face");
            yield return Wait(1.2f);                             // a pause before Nela interrupts
            yield return Say("BIA_08", 14, 14);                  // All three districts are connected. Ratwing is moving toward the archive.
            yield return Cutaway("b33_aboard_he_turns_to_the_moving_marker", AboardCut.Mood.Watch, "screen", 1.0f, "BIA_08_15");   // I have him.
            yield return Say("BIA_08", 16, 16);                  // Let's keep it that way.
            Complete("BIA_08");
            Log($"relay 3 restored in the quiet passage - Relays {RelaysDone} / 3");
            // QF24 (18) - Dan: "the mothership music should continue until we actually start the Ratwing fight". Before, the boss
            // track started HERE (after the third relay, long before the archive). The mothership's theme comes back instead.
            MusicSystem.EndSilence(); MusicSystem.Play("biaveh_mothership", 2.5f);
            yield return Cutscene(false);
            Objective("Back to the bike - Ratwing is moving toward the archive");
            FreeBike = true;
            Seven.ScriptRun = Auto;
            if (Auto) { yield return WalkPath(new[] { new Vector3(191f, 0f, 66f), new Vector3(204f, 0f, 66f), Bike.transform.position - Bike.transform.right * 1.1f }, 40f); PlaceRiding(Bike.transform.position); }
            yield return Until(() => Riding, "back on the bike", 60f, "Back through the passage to the bike at its entrance", Bike.transform.position, () => PlaceRiding(Bike.transform.position));
            Seven.ScriptRun = false;
        }

        // ------------------------------------------------------------------------------------------ the bike hold (as the asteroid)
        IEnumerator BiaSevenDown()
        {
            Shoot(L.SaucerAt + new Vector3(9f, 2.4f, -9f), L.SaucerAt + new Vector3(0f, 2.2f, 0f), 46f, 0.01f);
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            Seven.gameObject.SetActive(true); Seven.Lock(true); Seven.BeginFloat();
            bool s3 = false;
            if (SaucerBeam != null) yield return SaucerBeam.Lower(Seven.transform, 3.4f, Vector3.forward, t => { if (!s3 && t > 0.5f) { s3 = true; StartCoroutine(Shot("b02_7_down_the_beam")); } });
            Seven.EndFloat(); Seven.Place(L.SevenDown, Vector3.forward); Seven.Lock(true);
            if (SaucerBeam != null) StartCoroutine(SaucerBeam.Open(false));
        }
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
            if (Hold != null) ImageGate.Expect(Hold.transform, "the open bike hold", 0f, "b01b_");   // QF26 (2)
            yield return Shot("b01b_the_bike_hold_open");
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
            Log("the bike came out of the bike hold onto its pad; the hold closed seamlessly (7 comes down in the beam)");
        }
        IEnumerator CloseHoldLater(float s) { yield return Wait(s); yield return Hold.Close(); }
        void ShowBike(bool on)
        {
            foreach (var r in Bike.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var l in Bike.GetComponentsInChildren<Light>(true)) l.enabled = on;
        }
        IEnumerator HoldBikeIn()
        {
            if (Riding) Bike.DismountTo(P7 + Vector3.left * 2f, Vector3.right);
            yield return BikeExit.IntoHold("the mothership", Hold, Bike, Cam, ShowBike, "qf45_exit_bia");   // QF45 (9): the one shared exit
        }

        // ------------------------------------------------------------------------------------------ Panther aboard (a cut)
        public Transform InsetCam, InsetCat; public CatPoseOverlay InsetPose;
        /// <summary>A cut aboard the saucer: Panther at the console (the small set far below the city - his seat, the console
        /// arc, the window glow). twitch = his tail-tip twitches, then stops (BIA_04_08 / BIA_05_12).</summary>
        IEnumerator AboardInset(string shot, bool twitch)
        {
            if (InsetCam == null || InsetCat == null) yield break;
            Shoot(InsetCam.position, InsetCat.position + Vector3.up * 0.25f, 34f, 0.01f);
            if (twitch && InsetPose != null) InsetPose.TailTwitch = 1f;
            yield return Wait(0.5f);
            yield return Shot(shot);
            yield return Wait(twitch ? 1.0f : 0.6f);
            if (InsetPose != null) InsetPose.TailTwitch = 0f;        // it stops
            Log($"cut aboard: Panther at the console{(twitch ? " - his tail-tip twitches, then stops" : "")}");
        }

        // ------------------------------------------------------------------------------------------ the fog round the action
        float _fog0Dist = -1f, _fog0Max, _fog0Ground;
        float _rvD, _rvM, _rvG, _rvF;
        /// <summary>BIA_03's wide reveal: the haze thins a lot for the moment the city is shown curving up the shell.</summary>
        IEnumerator RevealAir(bool on)
        {
            if (Atmo == null) yield break;
            if (on) { _rvD = Atmo.DistanceDensity; _rvM = Atmo.MaxFog; _rvG = Atmo.GroundDensity; _rvF = Atmo.FarBrightness; }
            float d0 = Atmo.DistanceDensity, m0 = Atmo.MaxFog, g0 = Atmo.GroundDensity, f0 = Atmo.FarBrightness;
            float d1 = on ? _rvD * 0.13f : _rvD, m1 = on ? _rvM * 0.38f : _rvM, g1 = on ? _rvG * 0.2f : _rvG, f1 = on ? _rvF * 0.92f : _rvF;       // (QF46: b04 was one flat tone)
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Atmo.DistanceDensity = Mathf.Lerp(d0, d1, u); Atmo.MaxFog = Mathf.Lerp(m0, m1, u); Atmo.GroundDensity = Mathf.Lerp(g0, g1, u); Atmo.FarBrightness = Mathf.Lerp(f0, f1, u);
                yield return null;
            }
        }
        IEnumerator FogThin(float k, float secs = 1.2f)
        {
            if (Atmo == null) yield break;
            if (_fog0Dist < 0f) { _fog0Dist = Atmo.DistanceDensity; _fog0Max = Atmo.MaxFog; _fog0Ground = Atmo.GroundDensity; }
            float d0 = Atmo.DistanceDensity, m0 = Atmo.MaxFog, g0 = Atmo.GroundDensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, secs))
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Atmo.DistanceDensity = Mathf.Lerp(d0, _fog0Dist * (1f - 0.55f * k), u); Atmo.MaxFog = Mathf.Lerp(m0, _fog0Max * (1f - 0.25f * k), u);
                Atmo.GroundDensity = Mathf.Lerp(g0, _fog0Ground * (1f - 0.5f * k), u);
                yield return null;
            }
        }

        /// <summary>QF23 (16a): the archive's shielding made visible - a shimmering white sheet across the doorway as she passes
        /// through, and the guide marker flickering out (the link drops: Panther can't reach her in here).</summary>
        void ShieldThreshold(Vector3 at)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "ShieldThreshold";
            g.transform.position = at + Vector3.up * 2.1f; g.transform.rotation = Quaternion.LookRotation(Vector3.right); g.transform.localScale = new Vector3(5.2f, 4.2f, 1f);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = Markers.Additive(0.25f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(Shimmer(r));
            Log("BIA_08 (QF23 16a): the shielding - a shimmering threshold across the doorway; the marker drops out inside");
        }
        IEnumerator Shimmer(Renderer r)
        {
            var mpb = new MaterialPropertyBlock();
            for (float t = 0f; r != null && (QuietInside || t < 2f); t += Time.deltaTime)
            {
                r.GetPropertyBlock(mpb); mpb.SetFloat("_Intensity", 0.18f + 0.12f * Mathf.Sin(t * 5f) + 0.05f * Mathf.PerlinNoise(t * 7f, 0f)); r.SetPropertyBlock(mpb);
                if (QuietInside && t < 1.2f && NextMarker.HasValue) UI.SetMarker(Mathf.Repeat(t, 0.3f) < 0.15f ? NextMarker : null);   // the marker flickers out
                yield return null;
            }
        }
    
        /// <summary>QF69 (16): the long leaf on the seedling tray swings down onto the carrier's face, then hangs there.</summary>
        IEnumerator LeafFlop(float delay)
        {
            yield return Wait(delay);
            var f = Seedlings != null ? Seedlings.Find("SeedlingsFlop") : null;
            Log($"LEAF FLOP (QF69 16): the long leaf {(f != null ? "found" : "NOT FOUND")} on the seedling tray");
            if (f == null) yield break;
            var from = f.localRotation; var to = from * Quaternion.Euler(0f, 0f, -55f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { float k = 1f - (1f - t) * (1f - t); f.localRotation = Quaternion.SlerpUnclamped(from, to, k + Mathf.Sin(t * Mathf.PI) * 0.15f); yield return null; }
            f.localRotation = to;
        }
}
}
