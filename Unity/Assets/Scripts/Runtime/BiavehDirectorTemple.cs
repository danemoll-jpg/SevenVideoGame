using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Seven.BiavehLayout;

namespace Seven
{
    /// <summary>Round 17 — the mothership: BIA_09 (cornering Ratwing: the fight, then stage three - the compartment and
    /// Panther's timing), BIA_10 (restoring the archive), BIA_11 (the octahedron, the vision) and the way home.</summary>
    public partial class BiavehDirector
    {
        RatwingFight _fight;
        public int Mistimed { get; private set; }
        public float SealedAt { get; private set; } = -1f;

        // ------------------------------------------------------------------------------------------ BIA_09
        IEnumerator Cornering()
        {
            FreeBike = true;
            if (!BiavehState.SceneDone("BIA_09_lines"))
            {
                Objective("To the temple's transfer chamber - Ratwing is at the archive");
                if (!Riding) yield return GetBackOn();
                // QF23: if the bike stands inside the passage entry (it rolled through the doorway when parked), the way out runs
                // back through the middle of the doorway first - a diagonal from in there catches the doorway's jamb
                var route = L.RideToChamber;
                if (Riding && Bike.transform.position.x < 209f && Mathf.Abs(Bike.transform.position.z - 66f) < 5f) route = new[] { new Vector3(214f, 0f, 66f) }.Concat(L.RideToChamber).ToArray();
                yield return RideRoute(route, "to the transfer chamber", 6f);
                // ARRIVAL: she brakes the bike behind cover; Ratwing turns from the damaged entrance
                yield return StopBike(1.6f);
                if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); }
                yield return Cutscene(true);
                if (Ratwing != null) { Ratwing.gameObject.SetActive(true); SetRat(new Vector3(L.ArchiveEntrance.x, 0f, L.ArchiveEntrance.z - 3f), 0f, RatwingRig.Mode.Perched, Vector3.forward); }
                Seven.Place(L.ChamberCover, Vector3.left); Seven.Lock(true);
                StartCoroutine(FogThin(0.55f, 1.0f));               // QF24 (16): the chamber reads as a place - its detail out of the haze (the fight thins it further)
                Shoot(L.ChamberCover + new Vector3(2.2f, 1.5f, -2f), L.ArchiveEntrance + Vector3.up * 2f, 46f, 0.01f);
                yield return Wait(0.6f);
                if (Ratwing != null) StartCoroutine(TurnRat(P7, 0.8f));
                yield return Wait(0.8f);
                yield return Shot("b34_the_transfer_chamber_ratwing_at_the_damaged_entrance");
                yield return Say("BIA_09", 1, 1);                // Do you have any idea what's in there?
                Seven.Place(L.HerFightStart, Flat(L.ArchiveEntrance - L.HerFightStart));
                TwoShot((L.HerFightStart + Ratwing.position) * 0.5f, Vector3.right, 8f, 1.8f, 2.2f, 48f, 0.4f);
                yield return Say("BIA_09", 2, 2);                // Enough to know it isn't yours.
                if (RRig != null) RRig.Now = RatwingRig.Mode.Fly;     // he spreads his wings
                yield return Say("BIA_09", 3, 4);                // They leave it sitting here. I could make it worth something. / It already is.
                // QF23 (19): the partitions explained before the fight
                ShootFace("the partition waiting above the shaft", L.Partitions[0] + Vector3.up * 18f, Vector3.forward, 20f, 7f, 26f, InArena, "b35a_");       // (QF46: the old camera stood outside the chamber)
                Network(0.9f);                                   // QF46 (4): the links from the three districts run in across the floor, lit
                PanelLight(L.Partitions[0] + Vector3.up * 19f + Vector3.forward * 5.5f, true);
                yield return DialogueFraming.Over("the partition waiting above the shaft (QF46)", SayIds("BIA_09_N1"));                // Our partitions can wall off sections of this shaft...
                yield return Shot("b35a_the_partitions_explained");
                PanelLight(Vector3.zero, false);
                yield return Cutaway("b35b_aboard_a_smaller_room", AboardCut.Mood.Hunt, "him", 0.3f, "BIA_09_N2");   // A smaller room. My favourite kind of hunt.
                BiavehState.CompleteScene("BIA_09_lines");
                yield return Cutscene(false);
            }
            // the fight (the Decisions): his passes, the throw that brings him down, her strikes, the partitions
            // QF24 (18): the boss track starts with the fight itself (BossFight.Begin), not here
            StartCoroutine(FogThin(0.8f, 1.5f));                 // the shaft: clear enough to read him in the air
            _fight = Ratwing.GetComponent<RatwingFight>() ?? Ratwing.gameObject.AddComponent<RatwingFight>();
            _fight.HomeOf = Home; _fight.Setup(RRig, ChamberPartitions, StationLamps, DebrisMeshes, DebrisMat);
            _fight.PlaceStart();
            if (Flat(P7 - L.HerFightStart).magnitude > 2f) Seven.Place(L.HerFightStart, Vector3.forward);
            _fight.UI = UI; _fight.AutoPilot = Auto;
            _fight.Beat = PhaseBeatShot;
            // QF24 (17): no general controls - the one button prompt is "Close the partition (X)" at a station in reach;
            // Nela's lines and the lit station say where to go
            _fight.PhaseObjective = null;                 // QF39 (2): the text + its counter from BossObjectives (one table, build-checked)
            // QF23 (17): the controls box at the start of the fight is gone - small prompts at the moment instead (BossFight.Tip)
            _fight.Begin(BossFight.Load("ratwing"), Seven, Cam);
            if (Auto && Seven.BladesOwned) Seven.DrawBlades(true);
            StartCoroutine(FightPrompts(_fight));
            _fight.Moment += FightMoment; StartCoroutine(StationWatch(_fight));
            var run = StartCoroutine(_fight.Run(s => { if (s != null && !s.StartsWith("He is dazed")) Objective(s); }));
            // exhausted (his stamina spent) he FLEES - stage three instead of a takedown
            while (!_fight.Over && !_fight.Dazed) yield return null;
            if (DemoBoot.BossIdle) yield break;
            StopCoroutine(run);
            _fight.Moment -= FightMoment; _fight.StationBeam(false);
            Log(_fight.Summary());
            Log($"RATWING FIGHT (QF23 19, 21): Panther's stun calls {_stunCalls}, partition calls {_partCalls}, station beams {_beams}; arc-blade shocks {_fight.BladeShocks}, swoop counters (shocked out of the air) {_fight.SwoopCounters}; fight tips shown {_fight.TipsShown}");
            _fight.End(); _fight.enabled = false; UI.HideBossBar(); BossEndMove.Begin("ratwing", Ratwing, 90f);      // QF45 (15): his flight, the compartment, the glass - to the end
            yield return HeFlees();
            yield return StageThree();
            if (DemoBoot.BossCheck && DemoBoot.CaptureDir != null) { Cap.Finish("boss check (Round 17): Ratwing contained - " + _fight.Summary() + $"; CONTAINMENT: mistimed tries {Mistimed}, sealed at {SealedAt:0.0} s after stage three began"); yield break; }
        }
        IEnumerator TurnRat(Vector3 at, float secs) { var a = Ratwing.rotation; var b = Quaternion.LookRotation(Flat(at - Ratwing.position)); for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { Ratwing.rotation = Quaternion.Slerp(a, b, t); yield return null; } }
        IEnumerator FightPrompts(BossFight f)
        {
            while (f != null && !f.Over && !f.Dazed && f.isActiveAndEnabled)
            {
                if (!_cut) { var l = f.PromptLabel; SetPrompt(l, f.PromptIsTk ? ControlsLegend.Btn.Tk : ControlsLegend.Btn.Interact); }
                yield return null;
            }
            SetPrompt(null);
        }
        IEnumerator PhaseBeatShot(int ended)
        {
            // the partition she just closed, from the side: his space is smaller now
            var p = L.Partitions[Mathf.Clamp(ended, 0, 1)];
            ShootFace("the partition she has closed", p + Vector3.up * 6f, ended == 0 ? Vector3.forward : Vector3.left, 12f, 7f, 24f, InArena, "b36_");       // (QF46: from in front of it - it was a blank wall at a grazing angle)
            PanelLight(p + Vector3.up * 8f + (ended == 0 ? Vector3.forward : Vector3.left) * 5.5f, true);      // QF46: its own light comes up as it closes (a flat mid-gray wall before)
            yield return Wait(1.6f);
            yield return Shot($"b36_phase{ended + 1}_ends_a_partition_shrinks_his_space");
            PanelLight(Vector3.zero, false);
            FollowCamera();
        }

        /// <summary>Stage three (the script): he appears to retreat - Panther reads him circling toward the last service
        /// opening. Seal the outer barrier only once he is INSIDE the empty maintenance compartment (the barrier never closes
        /// on his body or wings: in the doorway it stops and he slips out - the chance resets; outside, he sees it and circles
        /// again). A second barrier then seals behind him: contained, alive, in a spacious enclosure.</summary>
        IEnumerator StageThree()
        {
            yield return Cutscene(true);
            SetZone("Compartment", false);
            Seven.Place(L.CoverRight + new Vector3(1.2f, 0f, -2f), Vector3.left); Seven.Lock(true); Seven.PlayAnim("crouch_idle", 0.3f);
            if (RRig != null) { RRig.Now = RatwingRig.Mode.Fly; }
            StartCoroutine(FlyRat(new Vector3(175f, 0f, 135f), 9f, 1.8f, RatwingRig.Mode.Fly));
            Shoot(L.CoverRight + new Vector3(2.4f, 1.2f, -2.6f), L.OuterBarrier + Vector3.up * 2.5f, 46f, 0.01f);
            SubjectLook.Set("BIA_09_05", "the opening on her right", () => L.OuterBarrier + Vector3.up * 2f, 4f); SubjectLook.Set("BIA_09_08", "Ratwing coming back", () => Ratwing != null ? Ratwing.position + Vector3.up : (Vector3?)null, 3f);
            yield return Say("BIA_09", 5, 7);                    // Don't follow him. Watch the opening on your right. / I thought following him was the plan. / It was an early draft.
            yield return Shot("b37_the_opening_on_her_right_the_empty_compartment");
            Seven.Release();
            yield return Cutscene(false);
            Objective("Wait for him to go into the compartment - then seal it (X at the barrier control)");
            ShowGuide(L.BarrierControlView);
            if (Auto) yield return WalkSeven(L.BarrierControlView, 10f);
            float t0 = Time.time; bool sealedOk = false; int cycle = 0; bool spokeBack = false, demoMistime = Auto;
            while (!sealedOk)
            {
                cycle++;
                // circle the shaft (high), then come back down toward the opening, in, a moment inside, out again
                // QF23 (19): the closed partitions leave him very little room - his only way runs past the compartment, so he
                // goes there within a few seconds (one short arc, not laps of the shaft)
                if (cycle == 1 && Cam != null) Cam.Glance(() => Ratwing != null ? Ratwing.position + Vector3.up : (Vector3?)null, 9f);      // QF75 (4): the camera is on him when Panther says it
                yield return FlyRat(cycle == 1 ? new Vector3(172f, 0f, 132f) : new Vector3(166f, 0f, 128f), 6f, 1.3f, RatwingRig.Mode.Fly);
                if (!spokeBack) { spokeBack = true; StartCoroutine(SayIds("BIA_09_08", "BIA_09_09")); }      // There. He's coming back. / Ready. (QF51 5)
                // the doorway (the barrier must not close now)
                _ratPhase = 1; StartCoroutine(SayIds("BIA_09_10"));                                             // Wait...
                yield return FlyRat(L.OuterBarrier + new Vector3(0.4f, 0f, 0f), 2.2f, 1.3f, RatwingRig.Mode.Fly);
                yield return WaitPress(0.7f, 1);
                if (_pressed == 1) { yield return Mistime("in the doorway - the barrier stops for him"); continue; }
                // inside the compartment: NOW
                _ratPhase = 2; StartCoroutine(SayIds("BIA_09_11"));                                             // Now.
                yield return FlyRat(L.CompartmentIn, 1.4f, 0.9f, RatwingRig.Mode.Fly);
                yield return WaitPress(Auto && demoMistime ? 0.1f : 2.6f, 2);
                if (Auto && demoMistime) { demoMistime = false; yield return FlyRat(L.OuterBarrier + new Vector3(1.5f, 0f, 0f), 3f, 0.8f, RatwingRig.Mode.Fly); yield return Mistime("(check run: pressed while he flew back out through the doorway)"); continue; }
                if (_pressed == 2) { sealedOk = true; break; }
                // he leaves again (no press in time) - the chance comes round again
                _ratPhase = 0;
                Log("stage three: he came out of the compartment again (not sealed in time) - he circles round once more");
                if (cycle > 6 && !Auto) { UI.Hint("Seal it while he is INSIDE the compartment - after Panther's 'Now.'", 5f); }
                if (cycle > 8) { Log("stage three: SKIP (fairness) - sealed for her"); sealedOk = true; }
            }
            _ratPhase = 0; HideGuide(); SetPrompt(null);
            SealedAt = Time.time - t0;
            Log($"STAGE THREE (QF23 19): he fled -> sealed in {SealedAt:0.0} s (target well under 15 s), {cycle} pass(es), mistimed {Mistimed}");
            // QF46 (4): it closes because the three relays are whole - the light arrives from each district, mark by mark, then it falls.
            // the compartment seals safely; a second barrier behind him; he strikes the barrier, tests the other exit - both hold
            yield return Cutscene(true);
            Shoot(L.OuterBarrier + new Vector3(8.5f, 4.2f, -4.5f), L.OuterBarrier + new Vector3(0f, 1.6f, 1.6f), 56f, 0.01f);
            yield return NetworkCloses();
            AudioKit.Play("bia_barrier", L.OuterBarrier, 1f, 0f, AudioKit.Bus.Sfx, 60f);
            if (OuterBarrier != null) StartCoroutine(Drop(OuterBarrier, 6f, 0f, 0.6f));
            ImageGate.ExpectPoint(L.OuterBarrier + Vector3.up * 2f, "the barrier closing as the three marks light", 0f, "q46_4"); StartCoroutine(ShotSoonB("q46_4_three_districts_close_the_barrier", 0.35f));
            yield return Wait(0.5f);
            AudioKit.Play("bia_barrier", L.InnerBarrier, 0.8f, 0f, AudioKit.Bus.Sfx, 60f);
            if (InnerBarrier != null) StartCoroutine(Drop(InnerBarrier, 6f, 0f, 0.6f));
            Glow(BarrierLamp, 1.8f);
            yield return Wait(0.6f);
            yield return Shot("b38_sealed_the_compartment_holds_him");
            if (Ratwing != null) { yield return FlyRat(L.OuterBarrier + new Vector3(-1.2f, 0f, 0f), 1.6f, 0.5f, RatwingRig.Mode.Fly); AudioKit.Play("ratwing_strike", L.OuterBarrier + Vector3.up * 1.6f, 1f, 0f, AudioKit.Bus.Sfx, 40f); CameraShake.Quake(0.2f, 0.2f); }
            if (Ratwing != null) { yield return FlyRat(L.InnerBarrier + new Vector3(1.2f, 0f, 0f), 1.6f, 0.8f, RatwingRig.Mode.Fly); AudioKit.Play("ratwing_strike", L.InnerBarrier + Vector3.up * 1.6f, 0.8f, 0f, AudioKit.Bus.Sfx, 40f); }
            if (Ratwing != null) { yield return FlyRat(L.CompartmentIn, 0f, 0.9f, RatwingRig.Mode.Perched); }
            yield return Shot("b39_he_tests_both_barriers_both_hold");
            yield return Cutaway("b39b_aboard_every_barrier_closed_round_his_marker", AboardCut.Mood.Watch, "screen", 1.3f);      // QF46 (4): on the map - three relays lit, every barrier closed, his marker inside
            // QF24 (19): through the viewing window - 7 and the pane, then Ratwing close up behind the glass for his line, then
            // back to her. He lands and presses up to the glass.
            {
                var paneAt = L.OuterBarrier + Vector3.up * 2.6f;
                if (Ratwing != null) { yield return FlyRat(L.OuterBarrier + new Vector3(-0.8f, 0f, 0f), 0f, 0.7f, RatwingRig.Mode.Perched); if (Ratwing != null) Ratwing.rotation = Quaternion.LookRotation(Vector3.right); if (RRig != null) RRig.Sneer = true; }   // landed, pressed up to the glass, facing her
                Seven.Place(L.OuterBarrier + new Vector3(2.6f, 0f, 0.4f), Vector3.left); Seven.Lock(true);
                Shoot(P7 + new Vector3(1.5f, 1.75f, 0.9f), paneAt, 44f, 0.01f);               // 7 and the pane, over her shoulder
                yield return Wait(1.0f);
                yield return Shot("qf24_19a_seven_and_the_viewing_window");
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) yield return null;
                var rh = RRig != null && RRig.HeadBone != null ? RRig.HeadBone.position : paneAt + Vector3.left * 0.8f;
                rh.y = Mathf.Clamp(rh.y, 1.5f, 3.6f);                                         // through the window (1.3 - 3.9 m)
                _ratGlassShot = true;
                Shoot(L.OuterBarrier + new Vector3(1.3f, 0f, 0.15f) + Vector3.up * (rh.y - 0.25f), rh, 30f, 0.01f);   // close on him THROUGH the glass, a little low
                RatKey(true, L.OuterBarrier + new Vector3(1.3f, rh.y, 0.2f), rh);
                yield return DialogueFraming.Over("Ratwing close up through the viewing window (QF24 19)", SayIds("BIA_09_11a"));   // Fine. But this whole ship remembers everything. They'll never let me live this down. (QF63)
                yield return Shot("qf24_19b_ratwing_through_the_glass");
                _ratGlassShot = false; RatKey(false); if (RRig != null) RRig.Sneer = false;
                Log("BIA_09 (QF24 19): the viewing window - 7 and the pane, Ratwing pressed to the glass for BIA_09_11a, back to her");
            }
            BossEndMove.End();
            Log($"BIA_09: RATWING CONTAINED alive in the maintenance compartment (outer + inner barrier) - stage three took {SealedAt:0.0} s, mistimed tries {Mistimed} (each reset the chance; the barrier never closed on him)");
            Seven.Release(); Seven.Lock(true);
            TwoShot(P7 + Vector3.left * 2f, Vector3.forward, 3.2f, 1.2f, 1.3f, 44f, 0.4f);
            yield return Say("BIA_09", 12, 15);                  // Ha! Got him. / Mm. / That was a very pleased noise. / A successful joint effort.
            // QF23 (11): the purr is playing - loud - BEFORE she mentions it, and carries over the link through both lines
            var purr = Purr.Loop(null, 1f); if (purr != null) purr.spatialBlend = 0f;
            yield return Cutaway("b40_aboard_purring", AboardCut.Mood.Purr, "him", 1.4f);
            Log("PURR (QF23 11): BIA_09_16 - " + Purr.Level());
            yield return Say("BIA_09", 16, 17);                  // You're purring. / The ship is vibrating.
            if (purr != null) StartCoroutine(AudioKit.Fade(purr, 0f, 1.5f, true));
            // Biavian security takes the enclosure (its lamp, the light along the barrier) - he remains alive, contained
            Shoot(L.OuterBarrier + new Vector3(5f, 3f, 5f), L.CompartmentIn + Vector3.up * 1.2f, 46f, 0.01f);
            Glow(BarrierLamp, 2.2f);
            // QF23: he is contained - the shaft's partitions rise again (the way out of the chamber is open)
            if (ChamberPartitions != null) foreach (var p in ChamberPartitions) if (p != null) StartCoroutine(Drop(p, 0f, 14f, 2.4f));
            AudioKit.Play("bia_partition", L.Partitions[0] + Vector3.up * 6f, 0.8f, 0f, AudioKit.Bus.Sfx, 120f);
            yield return Wait(1.0f);
            yield return Shot("b41_biavian_security_holds_the_enclosure");
            MusicSystem.Play("biaveh_mothership", 3f);
            StartCoroutine(FogThin(0f, 2f));
            Complete("BIA_09");
            yield return Cutscene(false);
        }
        int _ratPhase, _pressed;
        /// <summary>Panther has just said "Now." - he is inside the compartment (what a player hears).</summary>
        public bool SaidNow => _ratPhase == 2;
        /// <summary>Wait up to secs for X at the barrier control (in reach); _pressed = the phase it was pressed in (0 = none).</summary>
        IEnumerator WaitPress(float secs, int phase)
        {
            _pressed = 0;
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                bool near = Flat(L.BarrierControlView - P7).magnitude < 2.2f && Seven.Current == ChapterSeven.Mode.Free;
                SetPrompt(near ? "Seal the compartment" : null);
                if (near && (Auto ? (phase == 2 && t > 0.6f) : Input.Interact.WasPressedThisFrame())) { _pressed = phase; yield break; }
                yield return null;
            }
        }
        IEnumerator Mistime(string why)
        {
            Mistimed++;
            Log($"stage three: MISTIMED ({Mistimed}x) - {why}; the barrier stops (never on his body or wings) and he slips out - the chance resets");
            AudioKit.Play("bia_barrier", L.OuterBarrier, 0.5f, 0f, AudioKit.Bus.Sfx, 40f);
            // (QF46: it stops at 5.4 m - it used to come down to 3.2 m, lower than his head as he flew through)
            if (OuterBarrier != null) { StartCoroutine(Drop(OuterBarrier, 6f, 5.4f, 0.3f)); }
            yield return FlyRat(new Vector3(168f, 0f, 126f), 6f, 0.9f, RatwingRig.Mode.Fly);
            if (OuterBarrier != null) yield return Drop(OuterBarrier, 5.4f, 6f, 0.5f);
            UI.Hint("Too soon - wait until he is inside", 3f);
            if (Mistimed == 1) yield return Shot("b37b_mistimed_the_barrier_stops_for_him");
        }

        // ------------------------------------------------------------------------------------------ BIA_10 + BIA_11
        IEnumerator Temple()
        {
            if (!BiavehState.SceneDone("BIA_10"))
            {
                // the final routing control: the three relays' marks (the glyphs that flared on their plates), in the order she restored them
                yield return SayIds("BIA_10_N1");                // QF23 (12): ...The control at its entrance takes each relay's mark, in the order you restored them.
                yield return RoutingKeys();                      // QF63 (QF62 BIA_10_N1): she enters them - ring, wave, triangle
                yield return Cutscene(true);
                Shoot(L.RoutingControl + new Vector3(1.8f, 1.7f, -2f), L.RoutingControl + Vector3.up * 1.2f, 38f, 0.01f);
                // done: the three marks flare together, the control's crown lights steady
                for (int k = 0; k < 3; k++) RelayDevice.GlyphGlow(_keyMats != null ? _keyMats[k] : null, 2.6f);
                Glow(RoutingLamp, 1.8f); AudioKit.Play("bia_relay_on", L.RoutingControl, 1f, 0f, AudioKit.Bus.Sfx, 80f);
                yield return Wait(0.5f);
                for (int k = 0; k < 3; k++) RelayDevice.GlyphGlow(_keyMats != null ? _keyMats[k] : null, 1.2f);
                yield return Shot("b42_the_routing_control_the_three_symbols_set");
                // WIDE: stable lights ripple through the distant city; residents move through reopened passages
                // QF46: the lights are on the western curve of the shell - the old shot looked north, into the side of the transfer
                // chamber. From high over the eastern district, between the chamber and the shaft
                CityView(out var cityCam, out var cityLook, out var cityLight, out int cityN);
                Shoot(cityCam, cityLook, 62f, 0.01f);
                Log($"VIEW (QF46) the city's lights: camera {cityCam}, {cityN} of {(CityLights != null ? CityLights.Length : 0)} lights in open view, the subject at {cityLight}");
                StartCoroutine(RevealAir(true));
                if (CityLights != null) StartCoroutine(Ripple());
                yield return Wait(2.6f);
                ImageGate.ExpectPoint(cityLight, "the city's lights", 0f, "b43_");
                yield return Shot("b43_lights_ripple_through_the_city");
                StartCoroutine(AirBack());
                Seven.Release(); Seven.Lock(true);
                if (Nela != null) { Nela.gameObject.SetActive(true); Nela.Place(L.TempleDoor + new Vector3(-2.4f, 0f, -4f), Vector3.back); }
                TwoShot(P7 + Vector3.left * 1.2f, Vector3.right, 3.2f, 1.3f, 1.3f, 44f, 0.01f);
                yield return Say("BIA_10", 1, 5);                // QF63: Every district can hear the others. Even the quiet ones. / Everyone...? / Yes. Thank you. Both of you. / You're welcome. / He was particularly invested.
                yield return Wait(1.4f);                         // let the humour settle
                SetZone("ArchiveDoorZ", true); SetZone("Temple", true);
                if (ArchiveDoor != null) StartCoroutine(Drop(ArchiveDoor, 0f, 7f, 2f));
                Complete("BIA_10");
                yield return Cutscene(false);
            }
            // BIA_11: Nela accompanies her into the quiet chamber
            Objective("Into the archive with Nela");
            if (Nela != null) { Nela.gameObject.SetActive(true); Nela.WalkTo(L.OctaView + new Vector3(-2.4f, 0f, -1.4f), 1.1f); }
            yield return GuideWalk(new[] { L.TempleDoor + new Vector3(0f, 0f, 3f), L.OctaView + new Vector3(0f, 0f, -3.6f) }, "into the archive");
            yield return Cutscene(true);
            // ESTABLISHING: suspended memory structures round the octahedron - its eight faces readable from here
            Shoot(L.TempleDoor + new Vector3(6f, 3.2f, 6f), L.OctaAt, 50f, 0.01f);
            yield return Wait(1.2f);
            yield return Shot("b44_the_memory_chamber_the_octahedron");
            if (Nela != null) { if (Nela.Busy) { Nela.Stop(); Nela.Place(L.OctaView + new Vector3(-2.4f, 0f, -1.4f), P7 - Nela.transform.position); Log("WALK CUT (QF23 9): BIA_11 - Nela is already in the chamber"); } Nela.Face(P7, true); }
            Seven.Place(L.OctaView + new Vector3(0f, 0f, -2.2f), Vector3.forward); Seven.Lock(true);
            TwoShot((P7 + (Nela != null ? Nela.transform.position : P7)) * 0.5f, Vector3.right, 3.4f, 1.3f, 1.3f, 44f, 0.4f);
            yield return Say("BIA_11", 1, 5);                    // These are memories people chose to leave... / All their memories? / No... / And some were lost. / Yes.
            yield return Cutscene(false);
            Objective("Touch the crystal");
            ShowGuide(L.OctaView);
            if (Auto) StartCoroutine(WalkSeven(L.OctaView, 20f));
            yield return Until(() => Flat(P7 - L.OctaView).magnitude < 1.2f, "reach the octahedron", 60f, "The octahedron at the centre of the chamber", L.OctaView, () => Seven.Place(L.OctaView, Vector3.forward));
            HideGuide();
            yield return Cutscene(true);
            Seven.Place(Octa != null ? VisionTouch.TouchSpot("biaveh", Octa, null, Vector3.back, P7.y, RuneSizes.R) : L.OctaView, Vector3.forward); Seven.Lock(true);
            Shoot(L.OctaView + new Vector3(1.6f, 1.6f, -1.2f), L.OctaAt, 38f, 0.01f);
            yield return Wait(0.4f);
            yield return Shot("b45_she_touches_the_octahedron");
            // QF24 (20): no MusicSystem.Stop here any more - the shared vision sequence fades the music down and brings it back
            System.Action<float> glow = k => { if (Octa != null) foreach (var rr in Octa.GetComponentsInChildren<Renderer>()) if (rr.name == "Edges") Glow(rr, 1.1f * k); };
            yield return VisionTouch.Rise("biaveh", Seven, Cam, Octa, null, RuneSizes.R, 0.22f);
            yield return VisionTouch.Into("biaveh", Seven, Cam, UI, Octa != null ? Octa.position : L.OctaAt, OctaFace, glow, true, p => { if (Octa != null) Octa.position = p; });   // QF24 (20): the hovering octahedron drifts the last centimetres to meet her fingers (it answers her), measured on its mesh   // QF23 (22): the face distance of the 0.45 m octahedron
            yield return Vision6Play();
            yield return VisionTouch.Back("biaveh", Seven, Cam, Octa != null ? Octa.position : L.OctaAt, OctaFace, glow);
            yield return Shot("b46_her_fingers_lift_slowly_from_the_octahedron");
            Shoot(P7 + new Vector3(-1.75f, 1.6f, 1.05f), HerHead() + Vector3.down * 0.18f, 40f, 0.5f);   // QF24 (20): from her left - the octahedron (in front of her, +z) no longer between the camera and her face
            yield return Say("BIA_11", 6, 9);                    // They weren't sure they wanted to leave it. / What did you see? / Someone recording a memory... / I remember waiting with them.
            yield return Wait(1.8f);                             // BIA_11_10: hold on her still posture
            yield return Shot("b47_hold_on_her_still_posture");
            TwoShot((P7 + (Nela != null ? Nela.transform.position : P7)) * 0.5f, Vector3.right, 3.2f, 1.3f, 1.3f, 42f, 0.5f);
            yield return Say("BIA_11", 11, 13);                  // Would you like to share what you saw? / Not yet. / Then not yet.
            // the octahedron key and the preserved Biavian history (once) - the same collection as the other temples
            WorldFlags.MarkMothershipKnown();
            // QF45 (9): she takes the octahedron itself (it hovers over its plinth), into her case beside the others
            _runeHere = true;
            yield return RuneTake.Take("the mothership", 5, Seven, Cam, Octa, null, "b48", BiavehState.AwardRecord, 0.12f);
            Log($"the mothership's record + its octahedron: awards {BiavehState.RecordAwards} (must be 1); the destination is now named '{WorldFlags.ContactName}'");
            Complete("BIA_11");
            yield return Cutscene(false);
        }
        bool _runeHere;
        const float OctaFace = RuneSizes.OctaR * 0.7071f;   /* QF24 (20): at her hand height the nearest surface of a vertex-up octahedron is an EDGE at r/sqrt 2 - the QF23 r/sqrt 3 (a face along a diagonal) put her fingertips 1.6 cm inside it */   // QF24 (20): the smaller octahedron (faces at r / sqrt 3); the contact itself is measured on its mesh
        Vector3 HerHead() => Seven.Bone(HumanBodyBones.Head) != null ? Seven.Bone(HumanBodyBones.Head).position : P7 + Vector3.up * 1.6f;
        IEnumerator Ripple()
        {
            for (int i = 0; i < CityLights.Length; i++) { Glow(CityLights[i], 1.6f); if (i % 4 == 3) yield return Wait(0.08f); }
        }
        UnityEngine.Video.VideoPlayer _vp6; RenderTexture _vp6RT;
        /// <summary>BIA_11's vision: Art/Video/vision_06_mothership.mp4 (12 s; the still fallback Resources/Biaveh/vision_06_still).
        /// Silent but for a soft hum as the light travels into the archive and a faint chime - no music.</summary>
        IEnumerator Vision6Play()
        {
            MusicSystem.Suspend(1.2f);
            AudioKit.Play("vision_whoosh", null, 0.9f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0.3f, 1.5f));
            yield return UI.Fade(1f, 0.9f, 1f);
            bool video = false;
            if (Vision6 != null && !DemoBoot.NoVideo)
            {
                var vgo = new GameObject("Vision6Video"); _vp6 = vgo.AddComponent<UnityEngine.Video.VideoPlayer>();
                _vp6.playOnAwake = false; _vp6.isLooping = false; _vp6.clip = Vision6; _vp6.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                _vp6RT = new RenderTexture((int)Vision6.width, (int)Vision6.height, 0); _vp6.targetTexture = _vp6RT;
                _vp6.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; _vp6.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                _vp6.Prepare(); for (float t = 0f; t < 3f && !_vp6.isPrepared; t += Time.deltaTime) yield return null;
                video = _vp6.isPrepared;
            }
            float aspect = Vision6 != null ? Vision6.width / (float)Mathf.Max(1u, Vision6.height) : 16f / 9f;
            float len = video ? (float)Vision6.length : 10f;
            if (video)
            {
                Log($"vision 6: video {Vision6.name} ({Vision6.length:0.0}s) full-screen; a soft hum as the light travels into the archive, a faint chime - no music");
                _vp6.time = 0; _vp6.Play();
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(_vp6RT, aspect, t / 0.7f); yield return null; }
                UI.SetVideo(_vp6RT, aspect, 1f);
            }
            else
            {
                var still = Resources.Load<Texture2D>("Biaveh/vision_06_still");
                Log($"vision 6: VIDEO NOT AVAILABLE - still fallback {(still != null ? "shown" : "missing")}");
                if (still != null) for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(still, still.width / (float)still.height, t / 0.7f); yield return null; }
            }
            bool shot = false, hum = false, chime = false; AudioSource humSrc = null;
            for (float vt0 = Time.time; Time.time - vt0 < len - 0.12f && (!video || _vp6.isPlaying || Time.time - vt0 < 1f);)
            {
                float e = Time.time - vt0;
                if (!hum && e > len * 0.45f) { hum = true; humSrc = AudioKit.Loop("bia_route_share", null, null, 0.35f, AudioKit.Bus.Sfx); }   // the light travels into the archive
                if (!chime && e > len * 0.72f) { chime = true; AudioKit.Play("console_select", null, 0.35f); }                             // a faint chime
                if (!shot && e > 4f) { shot = true; yield return Shot(video ? "b45b_vision_video_frame" : "b45b_vision_still_fallback"); }
                if (e > 0.8f && SkipButton()) break;
                yield return null;
            }
            if (_vp6 != null) _vp6.Pause();
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0f, 1.0f, true));
            if (humSrc != null) StartCoroutine(AudioKit.Fade(humSrc, 0f, 1.0f, true));
            yield return VideoHandoff.Cover("vision 6 (the mothership)", UI, 1f, 0.35f);      // QF46 (15): the white stays up; VisionTouch.Back places the return shot under it, then lifts it
            if (_vp6 != null) { _vp6.Stop(); Destroy(_vp6.gameObject); }
        }

        // ------------------------------------------------------------------------------------------ BIA_12: the ride back, the beam
        IEnumerator Home()
        {
            RuneTake.Exit("the mothership", BiavehState.RecordAwarded, _runeHere, Octa);       // QF45 (9)
            FreeBike = true;
            Objective("Ride back to the saucer on the bike - through the restored districts");
            // QF48 (14): no walk back to the bike (Venus's way, QF43 22) - a fade, and she is on it at the chamber's entrance, facing the way out
            yield return Cutscene(true);
            yield return UI.Fade(1f, 0.9f);
            if (Nela != null) Nela.gameObject.SetActive(false);
            PlaceRiding(L.ChamberEntry + new Vector3(2f, 0f, -4f), 180f);
            Seven.Lock(false);
            yield return Cutscene(false); Cam.SnapBehind();
            yield return Wait(0.3f);
            yield return UI.Fade(0f, 0.8f);
            Log($"ON THE BIKE (QF48 14): after the rune she is {(Bike.Riding ? "on her bike" : "NOT on her bike")} at the chamber's entrance, facing the way out - {(Bike.Riding ? "PASS" : "FAIL")}");
            ImageGate.Expect(Bike.transform, "7 on her bike, facing the way out", 0f, "qf48_14"); yield return Shot("qf48_14_on_her_bike_facing_the_way_out");
            // the player sees the bridge open, the garden clear, residents moving freely
            if (Crossers != null) for (int i = 0; i < Crossers.Length; i++) if (Crossers[i] != null) Crossers[i].Loop(new[] { new Vector3(196f - i * 3f, 0f, -2.2f), new Vector3(120f - i * 3f, 0f, 3.2f) }, 2f, 1.2f);
            Lights(DistrictLights1, true); Lights(DistrictLights2, true); Lights(DistrictLights3, true);
            // QF23: out through the middle of the chamber's doorway first (tight radius) - from inside the chamber the route's
            // next point lies diagonally through the wall south of the door (the bike pressed against it: a skip in the playtest)
            if (Riding && Bike.transform.position.x < 206.5f) yield return RideRoute(new[] { new Vector3(208.5f, 0f, 112f) }, "out of the transfer chamber", 2.5f);
            yield return RideRoute(L.RideHome.Skip(1).ToArray(), "back through the restored districts", 8f);
            yield return StopBike(1.6f);
            yield return Cutscene(true);
            Checkpoint(L.CpHome);
            Shoot(new Vector3(16f, 6f, -14f), L.SaucerAt + Vector3.up * 2f, 50f, 0.01f);
            if (Saucer != null) ImageGate.Expect(Saucer, "the saucer at its berth", 0f, "b49_");
            yield return Shot("b49_back_at_the_berth");
            if (Riding) { if (!Bike.Dismount()) Bike.Dismount(true); }
            Seven.Place(L.SaucerHome + new Vector3(-2.5f, 0f, 0f), Vector3.right);
            yield return HoldBikeIn();
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            yield return WalkSeven(L.SaucerHome, 6f);
            Seven.Lock(true); Seven.BeginFloat();
            bool s = false;
            Shoot(L.SaucerHome + new Vector3(14f, 4f, 12f), L.SaucerHome + new Vector3(0f, 2.5f, 0f), 50f, 0.01f);
            if (SaucerBeam != null) yield return SaucerBeam.Rise(Seven.transform, 3.8f, 40f, t => { if (!s && t > 0.45f) { s = true; StartCoroutine(Shot("b50_she_boards_in_the_beam")); } });
            if (SaucerBeam != null) yield return SaucerBeam.Open(false);
            yield return UI.Fade(1f, 0.6f);
            ChapterDone = true;
            Log("the Mothership (BIA_03-BIA_11 in the Biaveh scene) done - aboard: the reunion straight from the beam-up, BIA_13");
            BiavehState.HomeAboard = true; Chapter1State.Aboard = true;
            SceneManager.LoadScene("Saucer");
        }

        // ------------------------------------------------------------------------------------------ QF23 (19, 21): the fight's voice
        int _stunCalls, _partCalls, _beams, _stunsSeen; bool _bladeLine, _c1Said, _c2Said; float _lastCall = -9f;
        void FightMoment(string m)
        {
            if (m == "stagger")
            {
                _stunsSeen++;
                // QF51 (5): each stun call plays ONCE per fight (S1, S2, S3 on the first stuns), like the other set-up lines - the old
                // "every third stun" cycle replayed S1 / S2 later in the fight and after a retry (the count survives a retry)
                if (_stunCalls < 3 && Time.time - _lastCall > 3f && !Dlg.Busy)
                { _lastCall = Time.time; _stunCalls++; StartCoroutine(SayIds(new[] { "BIA_09_S1", "BIA_09_S2", "BIA_09_S3" }[_stunCalls - 1])); }
            }
            else if (m == "blade_shock" && !_bladeLine && !Dlg.Busy) { _bladeLine = true; StartCoroutine(SayIds("BIA_09_B1", "BIA_09_B2")); }   // He doesn't like those. / That's the idea. (QF51 5)
        }
        /// <summary>QF45 (16): the call comes once the beam is lit and the marker is up (a moment after the mark is reached).</summary>
        IEnumerator StationCall(RatwingFight f, string id)
        {
            yield return Wait(0.35f);
            if (f == null || !f.BeamNow) yield break;
            LineTarget.Check(id, "the lit partition station", f.BeamFoot, f.BeamNow);
            yield return SayIds(id);
        }
        /// <summary>While his energy waits at a phase mark: the station lit from above (a beam, the partition's edge glowing),
        /// Panther calls it (again after 12 s if she hasn't gone), and the bar's mark pulses (BossFight).</summary>
        IEnumerator StationWatch(RatwingFight f)
        {
            float since = -1f; int called = 0;
            while (f != null && !f.Over && !f.Dazed)
            {
                bool w = f.WaitingOnObjective && !f.Paused;
                if (w) { if (since < 0f) { since = Time.time; called = 0; _beams++; } f.StationBeam(true); if (f.BeamFoot.HasValue) ShowGuide(f.BeamFoot.Value); if ((called == 0 || (called == 1 && Time.time - since > 12f)) && !Dlg.Busy)
                    {
                        // QF51 (5): each call ONCE per fight (C1 at the first wait, C2 at the next wait or as the reminder) - C1 used to
                        // open every wait, so a fight that waited at two phase marks played "Close the partition!" twice (whole-game run B)
                        string id = !_c1Said ? "BIA_09_C1" : !_c2Said ? "BIA_09_C2" : null;
                        if (id != null) { _partCalls++; if (id == "BIA_09_C1") _c1Said = true; else _c2Said = true; StartCoroutine(StationCall(f, id)); }
                        if (called == 0 && _beams == 1) StartCoroutine(Shot("b36a_the_beam_over_the_station_close_the_partition"));
                        called++;
                    } }
                else if (since >= 0f) { since = -1f; f.StationBeam(false); HideGuide(); }
                yield return null;
            }
            f?.StationBeam(false); HideGuide();
        }
        // ---- QF63 (QF62 BIA_10_N1): the archive control takes the relays' marks in the order she restored them --------------------------
        /// <summary>Left to right on the control's face: which mark each key carries (not the relays' order - she has to know it).</summary>
        static readonly int[] KeyMark = { 2, 0, 1 };
        Material[] _keyMats; Vector3[] _keyAt;
        /// <summary>While she is at the control: the key she has chosen (slot, left to right) and the slot of the mark wanted next; -1 = not at it.</summary>
        public int RoutingSel { get; private set; } = -1;
        public int RoutingWantSlot { get; private set; } = -1;
        static string MarksGoal(int n) => $"Enter the relay marks at the archive control, in order: ring, wave, triangle ({n}/3)";
        void BuildKeys()
        {
            if (_keyMats != null) return;
            _keyMats = new Material[3]; _keyAt = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                // on the pedestal's curved face toward her (r ~0.26 m at this height), each key facing straight out of the surface
                float x = (i - 1) * 0.16f, r = 0.26f; float z = -Mathf.Sqrt(r * r - x * x);
                var outN = new Vector3(x, 0f, z).normalized;
                var at = L.RoutingControl + new Vector3(0f, 1.3f, 0f) + outN * (r + 0.012f);
                _keyAt[i] = at;
                RelayDevice.MakeGlyph(KeyMark[i], "RoutingKey" + i, null, at, outN, Vector3.up, 0.045f, out _, out _keyMats[i]);
                RelayDevice.GlyphGlow(_keyMats[i], 0.35f);
            }
        }
        IEnumerator RoutingKeys()
        {
            BuildKeys();
            Objective(MarksGoal(0));
            yield return Interact(L.RoutingView, "Use the archive control", "the final routing control", "At the archive entrance, north end of the chamber", new[] { L.RoutingView });
            Seven.Place(L.RoutingView, Vector3.forward); Seven.Lock(true);
            var face = L.RoutingControl + new Vector3(0f, 1.3f, -0.2f);
            Shoot(new Vector3(178.8f, 1.62f, 145.75f), face + Vector3.up * 0.0f, 40f, 0.4f);   // QF63 fast loop: nearly square-on (from her right, the curve hid the triangle), between her and the control
            ImageGate.ExpectPoint(face + Vector3.back * 0.1f, "the archive control's three marks", 0f, "qf63_bia10");
            yield return Wait(0.5f);
            yield return Shot("qf63_bia10_insert_the_three_marks_at_the_archive_control");
            UI.Hint("Left stick or d-pad: choose a mark", 4f);
            bool bot = Auto || DemoBoot.PlayerSim;
            int sel = 1, done = 0, wrong = 0; bool armed = true; float t0 = Time.time, tSel = Time.time;
            bool[] lit = new bool[3];
            while (done < 3)
            {
                int wantSlot = System.Array.IndexOf(KeyMark, done);
                RoutingSel = sel; RoutingWantSlot = wantSlot;
                int dir = 0;
                float x = Input.Move.ReadValue<Vector2>().x;
                if (Mathf.Abs(x) < 0.3f) armed = true; else if (armed && Mathf.Abs(x) > 0.6f) { dir = x > 0f ? 1 : -1; armed = false; }
                foreach (var gp in UnityEngine.InputSystem.Gamepad.all) { if (gp.dpad.left.wasPressedThisFrame) dir = -1; if (gp.dpad.right.wasPressedThisFrame) dir = 1; }
                if (Auto && Time.time - tSel > 0.5f && sel != wantSlot) dir = wantSlot > sel ? 1 : -1;   // the check run's own choice (no pad)
                if (dir != 0) { int ns = Mathf.Clamp(sel + dir, 0, 2); if (ns != sel) { sel = ns; tSel = Time.time; AudioKit.Play("console_move", _keyAt[sel], 0.4f, 0.02f, AudioKit.Bus.Sfx, 10f); } }
                for (int k = 0; k < 3; k++) RelayDevice.GlyphGlow(_keyMats[k], lit[k] ? 1.4f : k == sel ? 0.9f + 0.35f * Mathf.Sin((Time.time - tSel) * 6f) : 0.35f);
                SetPrompt("Enter the " + RelayDevice.GlyphNames[KeyMark[sel]]);
                bool press = (Auto && Time.time - tSel > 0.7f && sel == wantSlot) || Input.Interact.WasPressedThisFrame();
                if (!press && !bot && Time.time - t0 > 150f) { Log("ROUTING MARKS (QF63): 150 s at the control - the rest entered for her (skip)"); while (done < 3) lit[System.Array.IndexOf(KeyMark, done++)] = true; break; }
                if (press)
                {
                    SetPrompt(null);
                    Seven.Touch(_keyAt[sel]);
                    if (KeyMark[sel] == done)
                    {
                        lit[sel] = true; done++;
                        RelayDevice.GlyphGlow(_keyMats[sel], 3f);
                        AudioKit.Play("console_select", _keyAt[sel], 0.7f, 0f, AudioKit.Bus.Sfx, 12f);
                        Objective(MarksGoal(done));
                        Log($"ROUTING MARKS (QF63): the {RelayDevice.GlyphNames[KeyMark[sel]]} entered ({done} / 3)");
                    }
                    else
                    {
                        wrong++;
                        for (int k = 0; k < 3; k++) { lit[k] = false; RelayDevice.GlyphGlow(_keyMats[k], 0.05f); }
                        AudioKit.Play("console_move", _keyAt[sel], 0.8f, 0f, AudioKit.Bus.Sfx, 12f);
                        done = 0; Objective(MarksGoal(0));
                        UI.Hint("The marks went dark - start again with the ring, the junction's mark", 3.5f);
                        Log($"ROUTING MARKS (QF63): the {RelayDevice.GlyphNames[KeyMark[sel]]} out of order - the control resets ({wrong}x)");
                    }
                    for (float t = 0f; t < 0.55f; t += Time.deltaTime) yield return null;
                    tSel = Time.time;
                    continue;
                }
                yield return null;
            }
            SetPrompt(null); RoutingSel = RoutingWantSlot = -1;
            for (int k = 0; k < 3; k++) RelayDevice.GlyphGlow(_keyMats[k], 1.4f);
            Log($"ROUTING MARKS (QF63): ring, wave, triangle entered at the archive control in {Time.time - t0:0.0} s, out of order {wrong}x - the control's done state: the marks lit steady, its crown lit, the archive door opens");
        }
    }
}
