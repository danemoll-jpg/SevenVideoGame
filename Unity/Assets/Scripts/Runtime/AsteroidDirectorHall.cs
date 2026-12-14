using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Seven.AsteroidLayout;

namespace Seven
{
    /// <summary>Round 16 — the Asteroid: AST_05 (the alcove, the arc blades, the three controls), AST_06 (a missed answer),
    /// AST_07 (the Machinist's fight), AST_08 (the archive + the vision), AST_09 (a different instruction) and the way home.</summary>
    public partial class AsteroidDirector
    {
        // ------------------------------------------------------------------------------------------ AST_05: keeping the wrong thing alive
        IEnumerator Controls()
        {
            if (!AsteroidState.SceneDone("AST_05_lines"))
            {
                Objective("Follow the maintenance passage");
                yield return GuideWalk(new[] { new Vector3(-328f, 0f, 58f), new Vector3(-331f, 0f, 46f) }, "to the observation alcove");
                yield return Cutscene(true);
                // CLOSE on her hand resting against the glass, then the panels moving below
                Seven.Place(new Vector3(L.AlcoveWindow.x + 0.85f, 0f, L.AlcoveWindow.z), Vector3.left); Seven.Lock(true);
                Seven.Touch(L.AlcoveWindow + Vector3.left * 0.3f);
                Shoot(new Vector3(-333.2f, 1.8f, 47.6f), L.AlcoveWindow + new Vector3(-0.6f, -0.2f, -0.6f), 42f, 0.01f);
                yield return Wait(1.2f);
                yield return Shot("a23_her_hand_against_the_glass");
                Shoot(L.AlcoveWindow + new Vector3(0.6f, 1.2f, 0.8f), new Vector3(-344f, -5f, 36f), 44f, 0.6f);
                yield return Wait(1.0f);
                yield return Shot("a23b_the_archive_panels_moving_below");
                yield return Say("AST_05", 1, 2);                 // He's taking the place apart to keep it running. / The archive feed goes directly to the foundry.
                Seven.Release(); Seven.Lock(true);
                Seven.transform.rotation = Quaternion.LookRotation(Flat(L.AlcoveTerminal - P7));
                TwoShot((P7 + L.AlcoveTerminal) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.AlcoveTerminal - P7).normalized), 2.8f, 1.3f, 1.2f, 46f, 0.4f);
                yield return Say("AST_05", 3, 5);                 // Can we stop it? / The whole foundry? Not safely... / All right. Just the archive line.
                // a route appears on her display: the bypass, three local controls
                if (AlcoveScreen != null) Glow(AlcoveScreen, 1.5f);
                Shoot(L.AlcoveTerminal + new Vector3(0.9f, 1.75f, 1.9f), L.AlcoveTerminal + new Vector3(0f, 1.45f, -0.3f), 36f, 0.4f);
                yield return Say("AST_05", 6, 6);                 // There's a maintenance bypass. Three local controls.
                yield return Shot("a25_the_bypass_route_on_the_display");
                TwoShot((P7 + L.AlcoveTerminal) * 0.5f, Vector3.Cross(Vector3.up, Flat(L.AlcoveTerminal - P7).normalized), 2.8f, 1.3f, 1.2f, 46f, 0.4f);
                yield return Say("AST_05", 7, 9);                 // Of course there are. / Only three. I counted for you. / Three. I can do three.
                yield return SayIds("AST_05_P1");                 // The bypass wants a maintenance tool. The locker beside the terminal.
                Complete("AST_05_lines");
                yield return Cutscene(false);
            }
            if (!AsteroidState.StepDone("blades"))
            {
                Objective("Open the maintenance locker beside the terminal (X)");
                if (LockerLamp != null) Glow(LockerLamp, 1.2f);
                yield return Interact(L.LockerView, "Open the locker", "open the locker", "The sealed locker on the wall beside the terminal", new[] { L.LockerView });
                yield return Cutscene(true);
                Seven.Place(L.LockerView, Vector3.right); Seven.Lock(true);
                AudioKit.Play("ast_vault_open", L.LockerAt, 0.7f, 0f, AudioKit.Bus.Sfx, 20f);
                if (LockerDoor != null) StartCoroutine(SwingDoor(LockerDoor, -100f, 1.0f));
                Shoot(L.LockerView + new Vector3(-1.4f, 1.6f, -1.6f), L.LockerAt + Vector3.up * 1.2f, 40f, 0.01f);
                yield return Wait(1.1f);
                yield return Shot("a26_the_locker_the_arc_blades");
                // she takes them as if she knew them: the hilts into her hands, the light grows out of them (first draw)
                if (LockerBlades != null) LockerBlades.gameObject.SetActive(false);
                AsteroidState.GiveBlades(); AsteroidState.DoStep("blades");
                Seven.SetBladesOwned(true); Seven.DrawBlades(true);
                Seven.transform.rotation = Quaternion.LookRotation(Vector3.left);                  // she turns back into the alcove with them
                Shoot(P7 + Vector3.left * 2.3f + Vector3.up * 1.4f + Vector3.forward * 0.5f, P7 + Vector3.up * 1.15f, 40f, 0.01f);
                yield return Wait(1.0f);
                yield return Shot("a27_she_holds_the_arc_blades");
                yield return SayIds("AST_05_10");                 // You've done that before.
                Shoot(HerHead + Vector3.left * 1.1f + Vector3.down * 0.15f, HerHead + Vector3.down * 0.35f, 36f, 0.01f);
                yield return SayIds("AST_05_11");                 // I... don't know.
                yield return Wait(0.8f);
                Seven.DrawBlades(false);
                Log("AST_05: the arc blades are hers (she keeps them: RB / G draws, X cuts while drawn)");
                yield return Cutscene(false);
                UI.Hint("RB: draw or sheathe the arc blades  ·  X while drawn: cut", 7f);     // QF24 (17): controller buttons only (taught once, where she finds them)
            }
            Complete("AST_05_blades");
            // the three controls in the compact factory area; the security machines are about
            SecurityActive(true);
            StartCoroutine(SecurityLines());
            yield return ControlTransport();
            yield return ControlCooling();
            Objective("Cross the last transport assembly to the archive diverter");
        }
        IEnumerator SwingDoor(Transform t, float deg, float secs) { DoorSweep.Begin(t.name, t, secs); var a = t.localRotation; var b = Quaternion.Euler(0f, deg, 0f); for (float k = 0f; k < 1f; k += Time.deltaTime / secs) { t.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, k)); yield return null; } }
        IEnumerator SecurityLines()
        {
            // the first time one comes for her: Panther's warning (spoken while she plays)
            while (Security != null)
            {
                foreach (var s in Security) if (s != null && s.State == AstSecurity.St.Chase) { yield return SayIds("AST_05_P2", "AST_05_P3"); yield break; }
                yield return null;
            }
        }
        int ControlsDone => (AsteroidState.StepDone("control_transport") ? 1 : 0) + (AsteroidState.StepDone("control_cooling") ? 1 : 0) + (AsteroidState.StepDone("control_diverter") ? 1 : 0);
        string ControlsLine => $"\nControls {ControlsDone} / 3";
        IEnumerator ControlTransport()
        {
            if (AsteroidState.StepDone("control_transport")) yield break;
            Objective("Control 1: reposition the cargo platforms across the pit" + ControlsLine);
            yield return Interact(L.TransportControl, "Reposition the platforms", "the transport control", "The lever by the pit's edge, east side", new[] { new Vector3(-330f, 0f, 30f), L.TransportControl + new Vector3(1.2f, 0f, 0f) });
            yield return Cutscene(true);
            if (TransportLever != null) StartCoroutine(Spin(TransportLever, Vector3.right, -70f, 0.5f));
            AudioKit.Play("mars_section_slide", new Vector3(-344f, 0f, 17f), 1f, 0f, AudioKit.Bus.Sfx, 60f);
            Shoot(new Vector3(-330f, 6f, 26f), new Vector3(-344f, -1f, 16f), 52f, 0.01f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f) { PlacePlatforms(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            PlacePlatforms(1f); SetZone("Platforms1", true);
            CameraShake.Quake(0.2f, 0.2f);
            yield return Shot("a28_control1_the_platforms_line_up");
            AsteroidState.DoStep("control_transport"); if (ControlLamps != null && ControlLamps.Length > 0) Glow(ControlLamps[0], 1.8f);
            // the central hall changes: the feed to the cutter halts (the panels wait short of the saw)
            if (ArchiveLine != null) ArchiveLine.Stopped = true;
            yield return HallInsert("a29_hall_the_feed_halts");
            Log($"control 1 (transport): the cargo platforms lined up across the pit; in the hall the feed to the cutter stopped - Controls {ControlsDone} / 3");
            yield return Cutscene(false);
        }
        IEnumerator ControlCooling()
        {
            if (AsteroidState.StepDone("control_cooling")) yield break;
            Objective("Control 2: redirect the coolant - the valve beyond the platforms" + ControlsLine);
            yield return GuideWalk(new[] { new Vector3(-337f, 0f, 17f), new Vector3(-354f, 0f, 17f), new Vector3(-364f, 0f, 26f) }, "across the platforms");
            // the valve is held by a powered clamp; the new tool cuts power lines
            yield return SayIds("AST_05_P4");
            Objective("Cut the clamp's power line with the arc blades (RB, then X)" + ControlsLine);
            yield return BladeCut(L.ClampLine, "Cut the power line", "cut the clamp's power line", "Draw the arc blades (RB) and cut the glowing line feeding the clamp on the valve (X)", new[] { new Vector3(-365.5f, 0f, 31.2f) }, 3.0f);
            if (ClampPower != null) ClampPower.All(false);
            if (ClampJaw != null) StartCoroutine(SwingDoor(ClampJaw, 60f, 0.4f));
            AudioKit.Play("ast_power_down", L.ClampLine, 0.8f, 0f, AudioKit.Bus.Sfx, 30f);
            yield return Shot("a30_the_clamp_power_line_cut");
            Objective("Control 2: turn the coolant valve (X)" + ControlsLine);
            yield return Interact(L.CoolingValve + new Vector3(1.0f, 0f, -0.6f), "Turn the valve", "the cooling valve", "The valve wheel the clamp was holding", new[] { L.CoolingValve + new Vector3(1.0f, 0f, -0.6f) });
            yield return Cutscene(true);
            Shoot(new Vector3(-362f, 4f, 24f), new Vector3(-378f, 1f, 14f), 50f, 0.01f);
            if (ValveWheel != null) StartCoroutine(Spin(ValveWheel, Vector3.forward, 540f, 1.6f));
            AudioKit.Play("ast_coolant", L.CoolingValve, 1f, 0f, AudioKit.Bus.Sfx, 50f);
            if (Coolant != null) StartCoroutine(Coolant.Run(0, Coolant.Count - 1, 2.0f));
            yield return Wait(1.4f);
            SteamOn(false); SetZone("CoolPass", true);
            yield return Wait(1.0f);
            yield return Shot("a31_control2_coolant_runs_the_steam_dies");
            AsteroidState.DoStep("control_cooling"); if (ControlLamps != null && ControlLamps.Length > 1) Glow(ControlLamps[1], 1.8f);
            // the central hall changes: coolant floods the cutting mechanism - its saw slows and goes dark
            if (ArchiveLine != null && ArchiveLine.SawLight != null) ArchiveLine.SawLight.enabled = false;
            yield return HallInsert("a32_hall_the_cutter_cools_and_stops");
            Log($"control 2 (cooling): the clamp's power cut with the blades, the coolant valve turned, the passage clear; the cutter cooled - Controls {ControlsDone} / 3");
            yield return Cutscene(false);
        }
        /// <summary>Each control visibly changes the central hall: a short look at it (the archive getting closer to safety).</summary>
        IEnumerator HallInsert(string shot)
        {
            if (shot.Contains("storage")) Shoot(new Vector3(-386f, 6f, 117f), new Vector3(-389f, 0.6f, 132f), 50f, 0.01f);              // the panels turn onto the storage loop
            else if (shot.Contains("cutter")) Shoot(new Vector3(-381f, 2.4f, 116.5f), L.CutterAt + new Vector3(-2.3f, 1.4f, 0f), 40f, 0.01f);   // the saw cools and goes dark
            else Shoot(new Vector3(-386f, 2.6f, 114f), new Vector3(-380f, 1f, 122.5f), 46f, 0.01f);                                           // the feed waits short of the saw
            yield return Wait(1.6f);
            yield return Shot(shot);
            yield return Wait(0.6f);
        }

        // ------------------------------------------------------------------------------------------ AST_06: a missed answer
        IEnumerator Drop()
        {
            SecurityActive(true);
            if (!AsteroidState.SceneDone("AST_06"))
            {
                Objective("Cross the last transport assembly to the archive diverter" + ControlsLine);
                yield return GuideWalk(new[] { new Vector3(-374f, 0f, 14f), new Vector3(-386f, 0f, 14f), new Vector3(-390f, 0f, 14f) }, "onto the final transport assembly", 1.4f);
                // the platform unexpectedly retracts - she drops onto the maintenance ledge
                yield return Cutscene(true);
                SecurityActive(false);
                AudioKit.Play("ast_platform_retract", L.FinalPlatC, 1f, 0f, AudioKit.Bus.Sfx, 40f);
                var p0 = P7;
                StartCoroutine(SayIds("AST_06_01"));               // Oh-!
                if (FinalPlat != null) StartCoroutine(SlidePlat(true));
                SetZone("FinalPlat", false); SetZone("LowLedge", true);
                Shoot(new Vector3(-383.5f, 4f, 14f), new Vector3(-392f, -3f, 14f), 56f, 0.01f);
                Seven.PlayAnim("fall_idle", 0.1f);
                var land = new Vector3(Mathf.Clamp(p0.x, -396f, -387f), L.LedgeY, Mathf.Clamp(p0.z, 8f, 20f));
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { Seven.transform.position = Vector3.Lerp(p0, land, t * t); yield return null; }
                Seven.Place(land, Vector3.left); Seven.Lock(true);
                Seven.PlayAnim("landing_hard", 0.05f);
                CameraShake.Quake(0.45f, 0.3f); AudioKit.Play("land_hard", land, 1f, 0.03f);
                yield return Shot("a33_she_drops_to_the_maintenance_ledge");
                // the connection breaks: static, then silence
                var stat = AudioKit.Play("ast_static", null, 0.8f);
                yield return SayIds("AST_06_02");                  // Seven?
                MusicSystem.Stop(1.5f);
                yield return Wait(2.6f);                           // AST_06_03: the machinery drowns out the connection
                yield return SayIds("AST_06_04");                  // Seven. Answer me.
                yield return Cutscene(false);
                // the player keeps control while she climbs to safety (the wall up to the west works: A at its foot)
                Objective("Climb back up (A at the wall)");
                ShowGuide(L.ClimbBase);
                if (Auto) { yield return WalkSeven(L.ClimbBase, 10f); Seven.Place(L.ClimbBase, Vector3.left); }
                bool spoke = false;
                float tClimb = Time.time;
                while (!(P7.y > -0.6f && P7.x < -398.2f))
                {
                    if (!spoke && (Seven.Current == ChapterSeven.Mode.Climb || Seven.Current == ChapterSeven.Mode.Hang)) { spoke = true; StartCoroutine(SayIds("AST_06_05")); }    // Here. I'm here. (hauling herself up)
                    if (Auto && Time.time - tClimb > 1f && Seven.Current == ChapterSeven.Mode.Free && Time.frameCount % 30 == 0) { Seven.Place(L.ClimbBase, Vector3.left); Seven.ScriptJump = true; }   // the check run presses A at the wall
                    if (Time.time - tClimb > (Auto ? 30f : 150f)) { Log("AST_06: the climb took too long - she is helped up (skip)"); Seven.Place(new Vector3(-400f, 0f, 14f), Vector3.left); break; }
                    yield return null;
                }
                HideGuide();
                if (!spoke) yield return SayIds("AST_06_05");
                Log($"AST_06: she climbed back up the maintenance wall ({Time.time - tClimb:0.0} s; climb mode seen {spoke})");
                yield return Shot("a34_she_hauls_herself_up");
                // the full exchange, unhurried - no combat: she sits back briefly, steadies her breathing
                yield return Cutscene(true);
                Seven.PlayAnim(Seven.HasState("crouch_idle") ? "crouch_idle" : "idle", 0.4f);
                TwoShot(P7 + Vector3.up * 0.2f, Vector3.forward, 2.6f, 0.9f, 0.9f, 42f, 0.5f);
                yield return Say("AST_06", 6, 8);                  // Are you hurt? / Just... give me a second. / Take it.
                yield return Wait(1.2f);
                Seven.Release(); Seven.Lock(true);
                yield return Say("AST_06", 9, 11);                 // I'm all right. / Good. / I heard you. I just couldn't answer. (QF63)
                Shoot(P7 + new Vector3(1.2f, 1.6f, 2.2f), P7 + new Vector3(8f, 3f, -6f), 44f, 0.8f);   // she looks toward the distant saucer marker
                yield return Say("AST_06", 12, 12);                // I noticed. (QF63)
                yield return Wait(1.2f);                           // a beat of silence
                TwoShot(P7 + Vector3.up * 0.2f, Vector3.forward, 2.6f, 1.1f, 1.2f, 42f, 0.5f);
                yield return Say("AST_06", 13, 15);                // I'll keep talking. / An unusual thing... / Heh. There you are.
                yield return Shot("a35_there_you_are");
                MusicSystem.Play("asteroid_city", 4f);
                Complete("AST_06");
                // the platform slides back out (no point of no return)
                if (FinalPlat != null) StartCoroutine(SlidePlat(false));
                SetZone("FinalPlat", true); SetZone("LowLedge", false);
                yield return Cutscene(false);
                SecurityActive(true);
            }
            yield return ControlDiverter();
        }
        IEnumerator SlidePlat(bool retract) { var a = FinalPlat.localPosition; var b = retract ? new Vector3(0f, 0f, -13f) : Vector3.zero; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { FinalPlat.localPosition = Vector3.Lerp(a, b, t); yield return null; } FinalPlat.localPosition = b; }
        IEnumerator ControlDiverter()
        {
            if (!AsteroidState.StepDone("control_diverter"))
            {
                if (!OnTerrace) yield return ClimbToTheDiverter();            // QF45 (12)
                while (ClimbSection.BotActive) yield return null;
                Objective("Control 3: set the archive diverter (X)" + ControlsLine);
                yield return Interact(L.DiverterAt + new Vector3(1.2f, 0f, 0f), "Set the diverter", "the archive diverter", "The diverter's lever, on the terrace", new[] { L.DiverterAt + new Vector3(1.2f, 0f, 0f) });
                yield return Cutscene(true);
                if (DiverterLever != null) StartCoroutine(Spin(DiverterLever, Vector3.right, -80f, 0.5f));
                AudioKit.Play("mars_control_on", L.DiverterAt, 0.9f, 0f, AudioKit.Bus.Sfx, 40f);
                AsteroidState.DoStep("control_diverter"); if (ControlLamps != null && ControlLamps.Length > 2) Glow(ControlLamps[2], 1.8f);
                // the archive conveyor diverts successfully: the intact panels turn onto the storage loop
                if (ArchiveLine != null) { ArchiveLine.Stopped = false; ArchiveLine.Diverted = true; }
                yield return HallInsert("a36_hall_the_panels_turn_onto_the_storage_loop");
                Log($"control 3 (diverter): the intact archive panels turned onto the storage loop - Controls {ControlsDone} / 3");
                // she is back down on the works' floor when the hall shots end (off its east edge)
                Seven.Place(new Vector3(-404.6f, 0f, 25f), Vector3.right); Seven.Lock(true);
                // the Machinist enters the central hall and begins overriding the changes
                if (Machinist != null) { Machinist.Place(L.HallDoor + new Vector3(-8f, 0f, -6f), Vector3.left); Machinist.WalkTo(L.TerminalAt + new Vector3(2.5f, 0f, 2.5f), 1.3f); }
                Shoot(L.TerminalAt + new Vector3(-9f, 4f, -10f), L.TerminalAt + new Vector3(8f, 2f, 2f), 50f, 0.01f);
                yield return Wait(1.8f);
                yield return Shot("a37_the_machinist_comes_to_override");
                yield return Cutscene(false);
            }
            SecurityActive(false);
            if (Security != null) foreach (var s in Security) if (s != null) s.gameObject.SetActive(false);
            // the west passage opens back into the hall
            SetZone("WestPass", true); if (WestShutter != null) StartCoroutine(WestShutter.Move(false, 1.6f));
            Objective("Stop him at the terminal - the west passage back to the hall");
        }

        // ------------------------------------------------------------------------------------------ AST_07: the caretaker's objection
        MachinistFight _fight;
        IEnumerator Objection()
        {
            SetZone("WestPass", true); if (WestShutter != null) WestShutter.Set(false);
            yield return GuideWalk(new[] { new Vector3(-396f, 0f, 27f), new Vector3(-396f, 0f, 46f), new Vector3(-396f, 0f, 72f), L.TerminalView + new Vector3(-6f, 0f, -4f) }, "back into the hall");
            yield return Cutscene(true);
            // he is at the override; she stands between him and the terminal
            if (Machinist != null) { Machinist.Stop(); Machinist.Place(L.TerminalAt + new Vector3(0f, 0f, 4.4f), Vector3.back); }
            Seven.Place(L.TerminalAt + new Vector3(0f, 0f, 1.6f), Vector3.forward); Seven.Lock(true);
            // QF24 (18): the city's music carries the confrontation talk; the Machinist's track starts with the fight (BossFight.Begin)
            yield return Line("AST_07_01");                       // You are interfering with restoration.
            yield return Line("AST_07_02");                       // I'm saving the archive.
            Gesture("point", 2.6f);                               // QF21 (8): his one restrained gesture - he reaches past her toward the override
            yield return Line("AST_07_03");                       // That material is required.
            yield return Line("AST_07_04");                       // For what? There's no one here using any of this.
            yield return Line("AST_07_05");                       // It must be ready when they return.
            if (Machinist != null) Machinist.Play("idle", 0.4f);  // his hand stops over the control
            // AST_07_06: hold on 7 - the answer changes how she sees him
            Shoot(HerHead + Seven.transform.forward * 1.2f + Vector3.down * 0.15f + Seven.transform.right * 0.2f, HerHead, 34f, 0.01f);
            yield return Wait(2.2f);
            yield return Shot("a38_hold_on_her_the_answer");
            yield return Line("AST_07_07");                       // You're waiting for them.
            yield return Line("AST_07_08");                       // Stand aside.
            yield return Line("AST_07_09");                       // I can't let you destroy what they left.
            yield return ClampsExplained();                       // QF48 (10): what the clamps are and why
            Complete("AST_07_lines");
            _talkCalm = false; if (MRig != null) MRig.Calm = false;
            // the fight
            _fight = Machinist.GetComponent<MachinistFight>() ?? Machinist.gameObject.AddComponent<MachinistFight>();
            _fight.DebrisKit = DebrisMeshes;
            _fight.Setup(Machinist, MRig, Stations, Terminal, ScrapMat != null ? ScrapMat : Markers.DarkGloss(), CanisterMat != null ? CanisterMat : Markers.DarkGloss(), CanisterMesh);
            _fight.PlaceStart();
            if (Flat(P7 - L.HerFightStart).magnitude > 2f) Seven.Place(L.HerFightStart, Vector3.forward);
            _fight.UI = UI; _fight.AutoPilot = Auto;
            _fight.ClampMoment = ClampMoment;
            _fight.PhaseObjective = null;                 // QF39 (2): the text + its counter from BossObjectives (one table, build-checked)
            yield return Cutscene(false);
            // QF23 (17): the controls box at the start of the fight is gone - small prompts at the moment instead (BossFight.Tip)
            _fight.Begin(BossFight.Load("machinist"), Seven, Cam);
            if (Auto) Seven.DrawBlades(true);
            StartCoroutine(FightPrompts(_fight));
            StartCoroutine(FightBanter(_fight));
            yield return _fight.Run(Objective);
            if (DemoBoot.BossIdle) yield break;
            _fight.End();
            yield return Shot("a42_he_is_dazed_her_takedown");
            yield return CradleEnd();
            if (DemoBoot.BossCheck && DemoBoot.CaptureDir != null) Cap.Finish("boss check (Round 16): the Machinist's fight done - " + _fight.Summary());
        }
        /// <summary>QF48 (10): before she needs them, the three clamps on screen while Panther says what they are for (AST_07_P2 / P3). In
        /// the fight the couplings' line says what those are for (AST_07_P1).</summary>
        IEnumerator ClampsExplained()
        {
            if (Stations == null || Stations.Length == 0) yield break;
            bool done = false;
            IEnumerator Talk() { yield return DialogueFraming.Over("the three service clamps (QF48 10)", SayIds("AST_07_P2")); done = true; }
            for (int i = 0; i < Mathf.Min(3, Stations.Length) && !done; i++)
            {
                var st = Stations[i]; if (st == null || st.Grip == null) continue;
                var at = st.Grip.position; var cam = st.StandAt(8f) + Vector3.up * 2.6f;
                foreach (var d in new[] { 8f, 6.5f, 10f }) foreach (var y in new[] { 0f, 30f, -30f }) { var c = at + Quaternion.Euler(0f, y, 0f) * st.Front * d + Vector3.down * 1.5f; if (!RideProbe.Overlap(c, 0.35f, null, null, false) && ChapterCamera.ClearLine(c, at)) { cam = c; goto found; } }
                found:
                Shoot(cam, at + Vector3.down * 0.6f, 48f, 0.01f);
                if (st.Lamp != null) Glowing.Set(st.Lamp, 2.6f);
                AudioKit.Play("ast_clamp", at, 0.4f, 0.05f, AudioKit.Bus.Sfx, 60f);
                if (i == 0) StartCoroutine(Talk());
                ImageGate.ExpectPoint(at, $"service clamp {i + 1}", 0f, "qf48_10");
                yield return Wait(0.5f); yield return Shot($"qf48_10_clamp_{i + 1}");
                yield return Wait(1.4f);
            }
            for (float t = 0f; t < 12f && !done; t += Time.deltaTime) yield return null;
            Shoot(HerHead + Seven.transform.forward * 1.5f + Vector3.down * 0.1f + Seven.transform.right * 0.4f, HerHead, 36f, 0.01f);
            yield return SayIds("AST_07_P3");                     // So we hold him still. Nobody gets hurt.
            foreach (var st in Stations) if (st != null && st.Lamp != null) Glowing.Set(st.Lamp, 0.4f);
            Log("AST_07 (QF48 10): the three clamps shown and explained before the fight (AST_07_P2 / P3)");
        }
        IEnumerator FightPrompts(BossFight f)
        {
            while (f != null && !f.Over && f.isActiveAndEnabled)
            {
                if (!_cut) { var l = f.PromptLabel; SetPrompt(l, f.PromptIsTk ? ControlsLegend.Btn.Tk : l == "Takedown" ? ControlsLegend.Btn.Takedown : ControlsLegend.Btn.Interact); }
                yield return null;
            }
            SetPrompt(null);
        }
        /// <summary>Panther during the fight. QF45 (16): the couplings line plays only while one is really lit (the first stun - or, when
        /// she has not stunned him for a while, the next time he is open) and after its glow has started.</summary>
        IEnumerator FightBanter(MachinistFight f)
        {
            float since = Time.time; int st = f.Staggers, said = 0;
            while (!f.Over)
            {
                if (f.Staggers != st) { st = f.Staggers; since = Time.time; if (said == 0) since = -99f; }
                bool due = said == 0 ? f.Staggers > 0 || Time.time - since > 35f : Time.time - since > 60f;
                if (due && !f.Paused && !f.Luring && MRig != null && MRig.LitCoupling != null && MRig.LitLevel > 0.35f)
                {
                    for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;        // the glow first, then the line
                    if (f.Over || MRig.LitCoupling == null || MRig.LitLevel <= 0.3f) continue;   // QF46: it went out in that moment - the line waits for the next one
                    LineTarget.Check("AST_07_P1", "the glowing coupling", MRig.LitCoupling, MRig.LitLevel > 0.3f);
                    if (DemoBoot.CaptureDir != null && Cap != null && said == 0) StartCoroutine(CouplingShot());
                    said++; since = Time.time + 30f;
                    yield return SayIds("AST_07_P1");             // When he overreaches, he's open. Stun him, then go for the glowing couplings.
                }
                yield return null;
            }
        }
        IEnumerator CouplingShot()
        {
            var t = MRig.LitCoupling; if (t == null) yield break;
            ImageGate.Expect(t, "the lit coupling", 0f, "qf45_16");
            yield return Cap.Shot("qf45_16_stunned_the_coupling_burns_player_view");
            if (t != null) { var d = Flat(t.forward).normalized; if (d.sqrMagnitude < 0.1f) d = -Machinist.transform.forward; ImageGate.ExpectSide("qf45_16_the_coupling", t, "the lit coupling"); yield return Cap.ShotFrom("qf45_16_the_coupling_from_her_side", t.position + d * 4.5f + Vector3.up * 0.3f, t.position, 46f); }
        }
        /// <summary>QF45 (13): the clamps' moments. The "That one's lit" exchange (QF63) plays as the first station lights - about something on
        /// screen; the second half as his arm slams in beside her.</summary>
        void ClampMoment(string what, int i)
        {
            if (what == "lit" && i >= 0 && _fight != null && _fight.ClampsEngaged == 0 && !_armTalk) { _armTalk = true; StartCoroutine(ArmTalk()); }
        }
        bool _armTalk;
        IEnumerator ArmTalk()
        {
            var st = _fight != null ? _fight.LureStation : null;
            yield return Wait(0.5f);
            if (st != null && st.Grip != null && _fight != null) _fight.LookToward(st.Grip.position);      // QF75 (4)
            if (st != null && st.Grip != null) LineTarget.Check("AST_07_10", "the lit clamp station", st.Grip, true);
            if (DemoBoot.CaptureDir != null && Cap != null && st != null) { ImageGate.ExpectSide("qf45_13_the_first", st.transform, "the lit station"); StartCoroutine(Cap.ShotFrom("qf45_13_the_first_station_lights", st.StandAt(8f) + Vector3.up * 2.6f + Vector3.Cross(Vector3.up, st.Front) * 3f, st.transform.position + Vector3.up * 2f, 50f)); }
            yield return SayIds("AST_07_10", "AST_07_11", "AST_07_12");   // QF63: That one's lit. Bring him to it. / Bring him? He's bringing himself! / Then step aside at the last moment. (AST_07_13 cut)
        }
        /// <summary>The final action: her takedown engages the maintenance cradle - he is immobilized, not destroyed.</summary>
        IEnumerator CradleEnd()
        {
            // QF45 (15): he is never moved to the cradle - it comes to him. What jumped before: a white fade hid a Place() that put him
            // 30 m away inside it (a teleport behind a fade; nothing on screen moved him). Now the gantry rolls out of its bay on its
            // rails to where the third clamp holds him, its padded arms close round him, and only then does the clamp let go.
            yield return Cutscene(true);
            BossEndMove.Begin("machinist", Machinist.transform);
            Seven.DrawBlades(false);
            var mp = Machinist.transform.position; var home = L.CradleAt; var at = new Vector3(home.x, home.y, mp.z);
            Log($"cradle (QF45 15): he is held by the third clamp at {mp}; the cradle rolls {Vector3.Distance(home, at):0.0} m out to him (off its rails' line by {Mathf.Abs(mp.x - home.x) * 100f:0} cm)");
            if (Cradle != null)
            {
                Cradle.Set(false);
                var look0 = Vector3.Lerp(mp, home, 0.45f) + Vector3.up * 2.6f;
                var c0 = mp + new Vector3(11f, 3.4f, 4f); foreach (var c in new[] { mp + new Vector3(11f, 3.4f, 4f), mp + new Vector3(-11f, 3.4f, 4f), mp + new Vector3(9f, 4f, -5f) }) if (ChapterCamera.ClearLine(c, mp + Vector3.up * 2.5f)) { c0 = c; break; }
                Shoot(c0, look0, 56f, 0.01f);
                AudioKit.Play("ast_rail_carrier", home, 0.9f, 0f, AudioKit.Bus.Sfx, 80f);
                bool sh = false;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 5.2f)
                {
                    Cradle.transform.position = Vector3.Lerp(home, at, Mathf.SmoothStep(0f, 1f, t));
                    Cam.Shot(c0, Vector3.Lerp(look0, mp + Vector3.up * 2.6f, t), 0.3f, false, 56f);
                    if (!sh && t > 0.5f) { sh = true; ImageGate.Expect(Cradle.transform, "the cradle rolling out to him", 0f, "qf45_15a"); StartCoroutine(Shot("qf45_15a_the_cradle_rolls_out_to_him")); }
                    yield return null;
                }
                Cradle.transform.position = at;
                Shoot(at + new Vector3(6f, 2.6f, -7.5f), at + Vector3.up * 2.6f, 48f, 0.01f);
                yield return Wait(0.3f);
                yield return Cradle.Close(0.8f);
                ImageGate.Expect(Machinist.transform, "the cradle's arms closed round him", 0f, "a43_");
                yield return Shot("a43_the_maintenance_cradle_holds_him");
            }
            Seven.Place(at + new Vector3(-1.5f, 0f, -5f) + Vector3.left * 2.2f, Flat(at - (at + new Vector3(-3.7f, 0f, -5f)))); Seven.Lock(true);
            if (_fight != null) { if (_fight.LureStation != null) StartCoroutine(_fight.LureStation.OpenUp(0.8f)); _fight.ReleaseArm(); }
            yield return Wait(0.5f);
            if (MRig != null) MRig.LookAt = HerHead;
            MachinistUp();
            Machinist.Play("idle", 0.2f); yield return Wait(0.3f); Machinist.Play("dazed", 0.3f);      // he tries once to move, then stops
            StartCoroutine(RestrainAfter(0.6f));                  // QF21 (11): from here he is held still in the cradle
            yield return SayIds("AST_07_14");                     // Maintenance interruption.
            HerFromHisSide();                                     // QF21 (7): her line from his side, pulled back - not his armour
            yield return SayIds("AST_07_15");                     // Yes. You need one.
            MusicSystem.Play("asteroid_city", 4f);
            Complete("AST_07");
            Log("the Machinist is immobilized in his maintenance cradle (not destroyed); his two tool assemblies are locked in the service stations");
            BossEndMove.End();
            StartCoroutine(CradleHome());
            // the hall's security lets go: the shutters lift, the temple archive is open
            SetZone("HallDoorZ", true); SetZone("MaintHatchZ", true); SetZone("Archive", true);
            if (HallDoorShutter != null) StartCoroutine(HallDoorShutter.Move(false, 2f));
            if (HatchShutter != null) StartCoroutine(HatchShutter.Move(false, 2f));
            if (ArchiveShutter != null) StartCoroutine(ArchiveShutter.Move(false, 2.4f));
            yield return Cutscene(false);
        }

        // ------------------------------------------------------------------------------------------ AST_08: what the machines were for
        IEnumerator ArchiveVision()
        {
            SetZone("Archive", true); if (ArchiveShutter != null && ArchiveShutter.Closed) StartCoroutine(ArchiveShutter.Move(false, 2f));
            Objective("Open the temple archive - through the west door");
            yield return GuideWalk(new[] { L.ArchiveDoor + new Vector3(4f, 0f, 0f), L.ArchiveDoor + new Vector3(-6f, 0f, 0f) }, "into the temple archive");
            yield return Cutscene(true);
            // the archive's central mechanism round the rune; the empty mounting points show what has been lost
            Shoot(L.ArchiveDoor + new Vector3(-5f, 2.6f, 5f), L.RuneAt + new Vector3(0f, 1f, -2f), 54f, 0.01f);
            yield return Wait(1.2f);
            yield return Shot("a44_the_archive_mechanism_the_empty_mountings");
            yield return Cutscene(false);
            Objective("Touch the crystal");
            ShowGuide(L.RuneView);
            if (Auto) StartCoroutine(WalkSeven(L.RuneView, 30f));
            yield return Until(() => Flat(P7 - L.RuneView).magnitude < 1.4f || P7.x < L.RuneView.x, "reach the rune", 60f, "The glowing cuboctahedron at the heart of the archive", L.RuneView, () => Seven.Place(L.RuneView, Vector3.left));
            HideGuide();
            yield return Cutscene(true);
            { var rf = new Vector3(L.RuneAt.x, 0f, L.RuneAt.z); Seven.Place(Rune != null ? VisionTouch.TouchSpot("asteroid", Rune, RuneHolder(), Vector3.right, P7.y, RuneSizes.R) : rf + Vector3.right * 0.95f, Vector3.left); Seven.Lock(true); }   // QF45 (15): the slimmer pedestal (0.42 m foot)
            Shoot(L.RuneView + new Vector3(0.6f, 1.6f, 2.2f), L.RuneAt, 38f, 0.01f);
            yield return Wait(0.5f);
            yield return OpenMechanism(2.0f);                    // QF45 (9/15): the turning rings give the rune free before she touches it (her hand landed on a ring)
            yield return Shot("a45_she_touches_the_rune");
            // QF24 (20): no Stop before the vision - the shared sequence suspends and resumes the music
            System.Action<float> runeGlow = k => { if (Rune != null) foreach (var rr in Rune.GetComponentsInChildren<Renderer>()) if (rr.name == "Edges") Glow(rr, 1.1f * k); };
            var runeAt = Rune != null ? Rune.position : L.RuneAt;
            yield return VisionTouch.Rise("asteroid", Seven, Cam, Rune, RuneHolder(), RuneSizes.R, 0.22f);
            if (Rune != null) runeAt = Rune.position;
            yield return VisionTouch.Into("asteroid", Seven, Cam, UI, runeAt, RuneSizes.CuboR * 0.78f, runeGlow);
            yield return Vision5Play();
            yield return VisionTouch.Back("asteroid", Seven, Cam, runeAt, RuneSizes.CuboR * 0.78f, runeGlow);
            yield return Shot("a46_insert_her_fingers_lift_from_the_rune");
            // QF48 (17): it stays. QF45 (15) let the rings sink right down before the touch, so the rune stood loose and free and the touch
            // looked like picking it up - and later she really took it, so there seemed to be two. Her fingers lift and the archive's
            // rings rise and close round it again; she takes it once, when the Machinist has agreed to keep the rest safe.
            Shoot(L.RuneView + new Vector3(0.6f, 1.6f, 2.2f), L.RuneAt, 40f, 0.01f);
            yield return CloseMechanism(1.6f);
            ImageGate.ExpectPoint(L.RuneAt, "the rune still in the archive, its rings closed round it", 0f, "qf48_17");
            yield return Shot("qf48_17_the_rune_stays_the_rings_close");
            Shoot(P7 + new Vector3(-0.4f, 1.7f, 1.9f), L.RuneAt + Vector3.up * 0.2f, 44f, 0.5f);
            yield return Say("AST_08", 1, 4);                    // Seven? What did you see? (QF63) / They stopped the line. / What line? / All of this. Just to mend a little bird.
            if (AsteroidState.BirdSeen) yield return Say("AST_08", 5, 6);                       // The one you found? / I think so.
            else yield return SayIds("AST_08_05S", "AST_08_05T");                               // A bird? / A toy. Someone loved it.
            Seven.transform.rotation = Quaternion.LookRotation(Vector3.right);                 // she looks back toward the workshop passage
            Shoot(HerHead + Vector3.right * 2.4f + Vector3.forward * 0.7f + Vector3.down * 0.1f, HerHead - Vector3.up * 0.2f, 36f, 0.6f);   // QF21: a clear medium shot
            yield return Say("AST_08", 7, 7);                    // I knew what it would sound like. Before it moved.
            yield return Wait(1.6f);                              // hold the shot
            yield return Shot("a47_i_knew_what_it_would_sound_like");
            Complete("AST_08");
            yield return Cutscene(false);
        }
        UnityEngine.Video.VideoPlayer _vp5; RenderTexture _vp5RT;
        IEnumerator Vision5Play()
        {
            // silent: the machine winding down, tool sounds, the bird's uneven chirp and wing flap (the same sound as AST_03_08)
            MusicSystem.Suspend(1.2f);
            AudioKit.Play("vision_whoosh", null, 0.9f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0.35f, 1.5f));
            yield return UI.Fade(1f, 0.9f, 1f);
            bool video = false;
            if (Vision5 != null && !DemoBoot.NoVideo)
            {
                var vgo = new GameObject("Vision5Video");
                _vp5 = vgo.AddComponent<UnityEngine.Video.VideoPlayer>();
                _vp5.playOnAwake = false; _vp5.isLooping = false; _vp5.clip = Vision5; _vp5.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                _vp5RT = new RenderTexture((int)Vision5.width, (int)Vision5.height, 0); _vp5.targetTexture = _vp5RT;
                _vp5.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; _vp5.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                _vp5.Prepare();
                for (float t = 0f; t < 3f && !_vp5.isPrepared; t += Time.deltaTime) yield return null;
                video = _vp5.isPrepared;
            }
            float aspect = Vision5 != null ? Vision5.width / (float)Mathf.Max(1u, Vision5.height) : 16f / 9f;
            var hum = AudioKit.Loop("ast_amb_factory", null, null, 0.25f, AudioKit.Bus.Sfx);
            float len = video ? (float)Vision5.length : 9f;
            if (video)
            {
                Log($"vision 5: video {Vision5.name} ({Vision5.length:0.0}s) full-screen; the machine winding down, tool sounds, the bird's chirp - no music");
                _vp5.time = 0; _vp5.Play();
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(_vp5RT, aspect, t / 0.7f); yield return null; }
                UI.SetVideo(_vp5RT, aspect, 1f);
            }
            else
            {
                var still = Resources.Load<Texture2D>("Asteroid/vision_05_still");
                Log($"vision 5: VIDEO NOT AVAILABLE - still fallback {(still != null ? "shown" : "missing")}");
                if (still != null) for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(still, still.width / (float)still.height, t / 0.7f); yield return null; }
            }
            bool shot = false, chirp = false, wound = false;
            for (float vt0 = Time.time; Time.time - vt0 < len - 0.12f && (!video || _vp5.isPlaying || Time.time - vt0 < 1f);)
            {
                float e = Time.time - vt0;
                if (!wound && e > len * 0.3f) { wound = true; if (hum != null) StartCoroutine(AudioKit.Fade(hum, 0.05f, 2.5f)); AudioKit.Play("ast_power_down", null, 0.5f); }    // the great machine stops
                if (!chirp && e > len * 0.62f) { chirp = true; AudioKit.Play("ast_bird_chirp", null, 0.9f); }                                                              // the bird flutters unevenly
                if (!shot && e > 4f) { shot = true; yield return Shot(video ? "a45b_vision_video_frame" : "a45b_vision_still_fallback"); }
                if (e > 0.8f && SkipButton()) break;
                yield return null;
            }
            if (_vp5 != null) _vp5.Pause();
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0f, 1.0f, true));
            if (hum != null) StartCoroutine(AudioKit.Fade(hum, 0f, 1.0f, true));
            yield return VideoHandoff.Cover("vision 5 (the asteroid)", UI, 1f, 0.35f);      // QF46 (15): the white stays up; VisionTouch.Back places the return shot under it, then lifts it
            if (_vp5 != null) { _vp5.Stop(); Destroy(_vp5.gameObject); }
        }

        // ------------------------------------------------------------------------------------------ AST_09: a different instruction
        IEnumerator Instruction()
        {
            MusicSystem.Stop(2f);
            // QF55 (20, Dan: "she walks away from it, then goes back to get it"). QF48 17 moved the one take to after "Start there.", but
            // the talk was out at his cradle in the hall, 80 m from the archive: after the vision she walked out to him ("Back to the
            // Machinist") and a fade put her back at the mechanism for the take. Now the talk happens AT the archive mechanism: the
            // maintenance line rolls his cradle in through the archive door (a cut - he is already there, the cradle settling), the
            // memory plays on the archive's north wall beside them, and right after "Start there." she turns and lifts the crystal out.
            // No walk away and back, no control handed back in between.
            var herSpot = new Vector3(L.RuneAt.x, 0f, L.RuneAt.z) + Vector3.right * 0.78f;
            var hisSpot = new Vector3(L.RuneAt.x + 11.5f, 0f, L.RuneAt.z + 0.6f);
            var mem = new Vector3(L.RuneAt.x + 6.2f, 2.8f, 115.0f);
            if (Cradle != null) { Cradle.transform.RotateAround(L.CradleAt, Vector3.up, 90f); Cradle.transform.position += hisSpot - L.CradleAt; Cradle.Set(true); }
            if (Machinist != null) { Machinist.Place(hisSpot, Vector3.left); Machinist.Play("dazed", 0f); }
            if (MRig != null && !MRig.Restrained) StartCoroutine(RestrainAfter(0.1f));   // QF21 (11b): locked in the cradle
            if (MemoryScreen != null) MemoryScreen.transform.position += mem - MemoryScreen.bounds.center;   // its mesh is in world space, front already -z (toward the room): moved by its bounds, onto the archive's north wall
            Objective(null);
            yield return Cutscene(true);
            Seven.Place(herSpot, Vector3.right); Seven.Lock(true);
            // he is wheeled in through the archive door (seen arriving: the cradle settles, ~1.5 s)
            Shoot(L.ArchiveDoor + new Vector3(-9f, 3.2f, -6.5f), hisSpot + Vector3.up * 2.4f, 52f, 0.01f);
            ImageGate.Expect(Machinist != null ? Machinist.transform : null, "the Machinist's cradle rolled into the archive", 0f, "qf55_20a");
            AudioKit.Play("machinist_servo", hisSpot, 0.8f, 0.05f, AudioKit.Bus.Sfx, 60f);
            yield return Wait(1.4f);
            yield return Shot("qf55_20a_his_cradle_in_the_archive");
            if (MRig != null) MRig.LookAt = mem;     // QF21 (11b): no idle clip - only his head turns to the image
            // she shows the recovered workshop memory on the archive wall beside them
            yield return MemoryOn();
            // CAMERA: the enormous caretaker beside the tiny recorded bird
            Shoot(new Vector3(L.RuneAt.x + 3.0f, 3.0f, 96.8f), new Vector3(L.RuneAt.x + 7.0f, 2.2f, 112.0f), 56f, 0.01f);   // her (left), the image (middle), him in his cradle (right)
            yield return Wait(1.2f);
            yield return Shot("a48_the_caretaker_beside_the_recorded_bird");
            yield return Line("AST_09_01");                      // That assembly was discontinued.
            yield return Line("AST_09_02");                      // Someone kept repairing it.
            yield return Line("AST_09_03");                      // Replacement would have been more efficient.
            yield return Line("AST_09_04");                      // Mm. But they wanted that one.
            Shoot(mem + new Vector3(-1f, -0.4f, -4.5f), mem, 36f, 0.4f);
            MemoryPhase(1);                                      // AST_09_05: the recorded production line stops (on the surface)
            yield return Wait(2.4f);
            yield return Shot("a49_the_recorded_line_stops");
            yield return Wait(0.8f);                             // a longer pause than before
            MemoryPhase(2);                                      // the bird flutters on the surface while they talk
            if (MRig != null) MRig.Twitch();                     // QF21 (11b): the claw twitches once
            yield return Line("AST_09_06");                      // They interrupted production.
            yield return Line("AST_09_07");                      // They were allowed to. It belonged to them.
            if (MRig != null) MRig.LookAt = HerHead;             // he turns from the image to her
            yield return Line("AST_09_08");                      // What is required of me?
            yield return Line("AST_09_09");                      // Keep what's left safe. The records. The things they made.
            yield return Line("AST_09_10");                      // And the restoration?
            yield return Line("AST_09_11");                      // Start there.
            // QF63: the caretaker she just asked to guard the records gives her the archive's own crystal - his head turns to the mechanism
            { var runeAt = Rune != null ? Rune.position : L.RuneAt; if (MRig != null) MRig.LookAt = runeAt; LineTarget.Check("AST_09_12", "the crystal in the archive's mechanism", runeAt, true); }
            yield return Line("AST_09_12");                      // That crystal was set aside for whoever came asking. Take it.
            if (MRig != null) MRig.LookAt = HerHead;
            yield return Line("AST_09_13");                      // Thank you.
            Complete("AST_09_lines");
            _talkCalm = false;
            Log(ClampSummary());
            MemoryOff();
            // QF48 (17) / QF55 (20): only now - he has just agreed to keep the rest safe - she turns round and takes the cuboctahedron out of
            // the archive's mechanism right beside her (its rings let it out), into her case beside the others. Once, without a step away.
            if (!AsteroidState.RecordAwarded)
            {
                { var q0 = Seven.transform.rotation; var q1 = Quaternion.LookRotation(Vector3.left); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { Seven.transform.rotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, t)); yield return null; } Seven.transform.rotation = q1; }   // an animated turn (QF30 14)
                Shoot(L.RuneView + new Vector3(0.6f, 1.6f, 2.2f), L.RuneAt, 40f, 0.4f);
                _runeHere = true;
                yield return RuneTake.Take("the asteroid", 4, Seven, Cam, Rune, RuneHolder(), "qf45_15_rune", AsteroidState.AwardRecord, 0.62f, false, OpenMechanism(2.0f));
                Log($"the asteroid's record + its cuboctahedron: awards {AsteroidState.RecordAwards} (must be 1); the mechanism is empty from now on; RUNE WALK BACK (QF55 20): taken where she stood for the talk, 0 m walked between the talk and the take");
                MachinistUp();
            }
            else if (Rune != null) Rune.gameObject.SetActive(false);
            yield return Cutscene(false);
            // GAMEPLAY: she sets the facility to preservation mode (essential power and the stabilizers stay; production stops)
            Objective("Set the facility to preservation mode (X at the terminal)");
            yield return Interact(L.TerminalView, "Preservation mode", "preservation mode", "The override terminal in the middle of the hall", new[] { L.TerminalView });
            yield return Cutscene(true);
            Shoot(L.TerminalAt + new Vector3(2.2f, 1.9f, -2.4f), L.TerminalAt + Vector3.up * 1.2f, 40f, 0.01f);
            if (TerminalScreen != null) Glow(TerminalScreen, 0.6f);
            AstProduction.Target = 0.04f;
            AudioKit.Play("ast_power_down", L.TerminalAt, 1f, 0f, AudioKit.Bus.Sfx, 200f);
            if (_factory != null) StartCoroutine(AudioKit.Fade(_factory, 0f, 6f));
            if (_quiet != null) StartCoroutine(AudioKit.Fade(_quiet, 0.5f, 6f));
            StartCoroutine(DimProduction(6f));
            yield return Wait(0.8f);
            MachinistUp();
            yield return SayIds("AST_09_P1");                    // Preservation mode. Essential systems only.
            // released only now, after he accepts the task: the cradle opens; he opens protected storage for the surviving panels
            // QF21 (11): the padded arms open visibly first, then he moves; the camera goes with him to protected storage
            // (keeping 7 in the shot where it can) - never a hold on the empty cradle
            Shoot(L.CradleAt + new Vector3(7.5f, 2.8f, -8.5f), L.CradleAt + Vector3.up * 3f, 50f, 0.01f);
            if (Cradle != null) yield return Cradle.OpenUp(1.4f);
            yield return Shot("a49b_the_cradle_opens_first");
            yield return Wait(0.5f);
            if (MRig != null) MRig.Restrained = false;
            if (Machinist != null) { yield return TrackWalk(Machinist, L.StorageAt + new Vector3(4f, 0f, -3f), 1.1f, "a49c_he_walks_to_protected_storage", P7, 6f, 7f); Machinist.Face(L.StorageAt); Gesture("point", 2.4f); }
            AudioKit.Play("ast_vault_open", L.StorageAt, 1f, 0f, AudioKit.Bus.Sfx, 80f);
            if (StorageDoor != null) StartCoroutine(SwingDoor(StorageDoor, -95f, 2.6f));
            yield return SayIds("AST_09_P2");                    // Protected storage is open.
            StartCoroutine(PanelsIntoStorage());
            yield return Wait(1.6f);
            yield return Shot("a50_protected_storage_open_the_panels_go_in");
            // WIDE: most factory lines slow to a stop; essential lights remain; for the first time, the cavern is quiet
            Shoot(new Vector3(-296f, 9f, 128f), new Vector3(-180f, -10f, 40f), 62f, 0.01f);
            yield return Wait(3.2f);
            yield return Shot("a52_wide_the_cavern_falls_quiet");
            Log($"preservation mode: production rate {AstProduction.Rate:0.00} -> {AstProduction.Target:0.00} (essential machinery + lights kept)");
            Complete("AST_09");
            yield return Home();
        }
        /// <summary>QF45 (15): the cradle rolls back to its bay with him held in it (while she moves on).</summary>
        IEnumerator CradleHome()
        {
            if (Cradle == null || Machinist == null) yield break;
            var a = Cradle.transform.position; var off = Machinist.transform.position - a; float secs = Mathf.Max(0.5f, Vector3.Distance(a, L.CradleAt) / 2.2f);
            AudioKit.Play("ast_rail_carrier", a, 0.7f, 0f, AudioKit.Bus.Sfx, 60f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                Cradle.transform.position = Vector3.Lerp(a, L.CradleAt, Mathf.SmoothStep(0f, 1f, t)); Machinist.transform.position = Cradle.transform.position + off; yield return null;
            }
            Cradle.transform.position = L.CradleAt; Machinist.transform.position = L.CradleAt + off;
        }
        bool _runeHere; Transform _runeHolder;
        /// <summary>The archive mechanism's parts as one holder (the pedestal and the three gimbal rings).</summary>
        Transform RuneHolder()
        {
            if (_runeHolder != null) return _runeHolder;
            _runeHolder = new GameObject("AsteroidRuneHolder").transform;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("ArchiveMechanism_Ring") || r.name.StartsWith("Archive_RunePedestal")) r.transform.SetParent(_runeHolder, true);
            return _runeHolder;
        }
        /// <summary>The gimbal rings stop turning, lie flat and sink round the pedestal's stem: the rune stands free.</summary>
        bool _mechOpen;
        readonly System.Collections.Generic.List<(Transform t, Quaternion q, Vector3 p, AstSpin sp)> _ringsWere = new System.Collections.Generic.List<(Transform, Quaternion, Vector3, AstSpin)>();
        /// <summary>QF48 (17): the rings rise and turn round the rune again.</summary>
        IEnumerator CloseMechanism(float secs)
        {
            if (!_mechOpen) yield break;
            AudioKit.Play("ast_servo_small", L.RuneAt, 1f, 0f, AudioKit.Bus.Sfx, 30f);
            var from = new System.Collections.Generic.List<(Quaternion q, Vector3 p)>(); foreach (var r in _ringsWere) from.Add((r.t.rotation, r.t.position));
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                for (int i = 0; i < _ringsWere.Count; i++) { var r = _ringsWere[i]; r.t.SetPositionAndRotation(Vector3.Lerp(from[i].p, r.p, u), Quaternion.Slerp(from[i].q, r.q, u)); }
                yield return null;
            }
            foreach (var r in _ringsWere) { r.t.SetPositionAndRotation(r.p, r.q); if (r.sp != null) r.sp.enabled = true; }
            _ringsWere.Clear(); _mechOpen = false;
        }
        IEnumerator OpenMechanism(float secs)
        {
            if (_mechOpen) yield break;
            _mechOpen = true; _ringsWere.Clear();
            foreach (Transform c in RuneHolder()) if (c.name.StartsWith("ArchiveMechanism_Ring")) _ringsWere.Add((c, c.rotation, c.position, c.GetComponent<AstSpin>()));
            var rings = new System.Collections.Generic.List<Transform>(); var q0 = new System.Collections.Generic.List<Quaternion>(); var p0 = new System.Collections.Generic.List<Vector3>();
            foreach (Transform c in RuneHolder()) if (c.name.StartsWith("ArchiveMechanism_Ring")) { var sp = c.GetComponent<AstSpin>(); if (sp != null) sp.enabled = false; rings.Add(c); q0.Add(c.rotation); p0.Add(c.position); }
            AudioKit.Play("ast_servo_small", L.RuneAt, 1f, 0f, AudioKit.Bus.Sfx, 30f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                for (int i = 0; i < rings.Count; i++) { float u = Mathf.SmoothStep(0f, 1f, t); rings[i].rotation = Quaternion.Slerp(q0[i], Quaternion.Euler(0f, rings[i].eulerAngles.y, 0f), u); rings[i].position = p0[i] + Vector3.down * (0.62f + i * 0.05f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.45f) / 0.55f)); }
                yield return null;
            }
            for (int i = 0; i < rings.Count; i++) { rings[i].rotation = Quaternion.Euler(0f, rings[i].eulerAngles.y, 0f); rings[i].position = p0[i] + Vector3.down * (0.62f + i * 0.05f); }
        }
        IEnumerator DimProduction(float secs)
        {
            var i0 = new float[ProductionLights != null ? ProductionLights.Length : 0];
            for (int i = 0; i < i0.Length; i++) if (ProductionLights[i] != null) i0[i] = ProductionLights[i].intensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs)
            {
                for (int i = 0; i < i0.Length; i++) if (ProductionLights[i] != null) ProductionLights[i].intensity = Mathf.Lerp(i0[i], i0[i] * 0.12f, t);
                if (ProductionLamps != null) foreach (var r in ProductionLamps) Glow(r, Mathf.Lerp(1.4f, 0.12f, t));
                yield return null;
            }
        }
        IEnumerator PanelsIntoStorage()
        {
            if (StoredPanels == null) yield break;
            foreach (var p in StoredPanels)
            {
                if (p == null) continue;
                var a = p.position; var b = L.StorageAt + new Vector3(-1f, 1f, 0f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { p.position = Vector3.Lerp(a, b, t); yield return null; }
                p.gameObject.SetActive(false);
            }
            if (ArchiveLine != null) foreach (var p in ArchiveLine.Panels) if (p != null) p.gameObject.SetActive(false);
        }
        // ------------------------------------------------------------------------------------------ home: the saucer comes in, the beam
        IEnumerator Home()
        {
            RuneTake.Exit("the asteroid", AsteroidState.RecordAwarded, _runeHere, Rune);       // QF45 (15)
            yield return Cutscene(true);
            yield return SayIds("AST_09_P3");                    // I'm bringing the ship in.
            Checkpoint(L.CpHome);
            // the saucer glides down through the quiet cavern and holds over the plaza by the hall
            var land = L.SaucerHome; var from = land + new Vector3(140f, 60f, -60f);
            if (Saucer != null) Saucer.position = from;
            Shoot(new Vector3(-292f, 4f, 132f), from, 56f, 0.01f);
            AudioKit.Play("saucer_descent", null, 0.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 6f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                if (Saucer != null) Saucer.position = Vector3.Lerp(from, land, u);
                Cam.Shot(new Vector3(-292f, 4f, 132f), Saucer != null ? Saucer.position + Vector3.up * 2f : land, 1.4f, false, 56f);
                yield return null;
            }
            yield return Shot("a53_the_saucer_comes_in_over_the_plaza");
            // 7 at the plaza; the bike rises back into the bike hold; she boards in the beam (no ramp)
            Seven.Place(land + new Vector3(-2.5f, 0f, 0f), Vector3.right);
            Bike.Place(L.HallPlazaStop + new Vector3(0f, 0f, -8f), 90f);
            yield return HoldBikeIn();
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            yield return WalkSeven(land, 6f);
            Seven.Lock(true); Seven.BeginFloat();
            bool s = false;
            Shoot(land + new Vector3(14f, 4f, 12f), land + new Vector3(0f, 2.5f, 0f), 50f, 0.01f);
            if (SaucerBeam != null) yield return SaucerBeam.Rise(Seven.transform, 3.8f, 40f, t => { if (!s && t > 0.45f) { s = true; StartCoroutine(Shot("a54_she_boards_in_the_beam")); } });
            if (SaucerBeam != null) yield return SaucerBeam.Open(false);
            yield return UI.Fade(1f, 0.6f);
            ChapterDone = true;
            Log("the Asteroid (AST_02-AST_09 in the Asteroid scene) done - aboard: the reunion straight from the beam-up, the chair talk, the next destination");
            AsteroidState.HomeAboard = true; Chapter1State.Aboard = true;
            SceneManager.LoadScene("Saucer");
        }
        IEnumerator HoldBikeIn()
        {
            if (Riding) Bike.DismountTo(P7 + Vector3.left * 2f, Vector3.right);
            yield return BikeExit.IntoHold("the asteroid", Hold, Bike, Cam, ShowBike, "qf45_exit_ast");   // QF45 (9): the one shared exit
        }

        // ------------------------------------------------------------------------------------------ the fog round the action
        float _fog0Dist = -1f, _fog0Max, _fog0Ground, _fog0Far, _fog0Zen;
        IEnumerator FogThin(float k, float secs = 1.2f)
        {
            if (Atmo == null) yield break;
            if (_fog0Dist < 0f) { _fog0Dist = Atmo.DistanceDensity; _fog0Max = Atmo.MaxFog; _fog0Ground = Atmo.GroundDensity; _fog0Far = Atmo.FarBrightness; _fog0Zen = Atmo.ZenithBrightness; }
            float d0 = Atmo.DistanceDensity, m0 = Atmo.MaxFog, g0 = Atmo.GroundDensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, secs))
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Atmo.DistanceDensity = Mathf.Lerp(d0, _fog0Dist * (1f - 0.55f * k), u); Atmo.MaxFog = Mathf.Lerp(m0, _fog0Max * (1f - 0.25f * k), u);
                Atmo.GroundDensity = Mathf.Lerp(g0, _fog0Ground * (1f - 0.5f * k), u);
                yield return null;
            }
        }
    }
}
