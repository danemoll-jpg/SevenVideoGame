using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    public partial class EuropaDirector
    {
        // ------------------------------------------------------------------------------------------ 6: what the machinery is doing
        IEnumerator Machinery()
        {
            if (EuropaState.SceneDone("EUR_06")) yield break;
            Objective("Follow the keeper");
            if (Keeper != null) Keeper.GlideTo(EuropaLayout.DamagedPassage + new Vector3(-6f, 4f, -8f), 4.5f);
            ShowGuide(EuropaLayout.DamagedPassage + new Vector3(-12f, 0f, -14f));
            if (Auto) StartCoroutine(AutoSwim(new[] { EuropaLayout.DamagedPassage + new Vector3(-12f, 0f, -14f) }, 4f));
            yield return Until(() => Vector3.Distance(Bike.transform.position, EuropaLayout.DamagedPassage) < 22f, "the damaged migration route", 90f,
                "Follow the keeper toward the damaged passage", EuropaLayout.DamagedPassage, () => PlaceRiding(EuropaLayout.DamagedPassage + new Vector3(-12f, 0f, -14f)));
            HideGuide();
            yield return StopBike();
            yield return Cutscene(true);
            // over 7's shoulder: shattered supports, suspended debris, the sealed passage, creatures turning from the noise
            var to = Flat(EuropaLayout.DamagedPassage - Bike.transform.position).normalized; var r = Vector3.Cross(Vector3.up, to);
            Shoot(Bike.transform.position - to * 2.6f + r * 1.1f + Vector3.up * 2.0f, EuropaLayout.DamagedPassage, 46f, 0.01f);
            StartCoroutine(StageKeeper(-r, true, 4.6f, null, true));     // QF45 (2): beside her (off the shot), its face to her from its first line; over her shoulder: the passage
            if (Pod != null && Pod.Length > 0 && Pod[0] != null) { Pod[0].transform.position = EuropaLayout.DamagedPassage + new Vector3(4f, 6f, 4f); Pod[0].GlideTo(EuropaLayout.DamagedPassage + new Vector3(30f, 10f, -30f), 5f); }
            yield return Wait(0.8f);
            yield return Shot("e11_damaged_passage_over_her_shoulder");
            yield return DialogueFraming.Over("the shattered passage (what the keeper is showing her)", Say("EUR_06", 1, 1));   // Our young travel through here. Our calls guide them.
            // another pulse overwhelms a distant call
            AudioKit.Play("europa_call_answer", EuropaLayout.DamagedPassage + Vector3.forward * 60f, 0.5f, 0f, AudioKit.Bus.Sfx, 500f);
            yield return Wait(0.8f);
            AudioKit.Play("europa_extraction_pulse", null, 1f); CameraShake.Quake(0.7f, 0.5f);
            yield return Wait(1.2f);
            // QF45 (2): then it turns back to her, face to face
            KeeperFrame("two");
            yield return TalkWithKeeper("EUR_06", "qf45_02",
                (2, "two"),                 // Now they cannot hear us.
                (3, "her"),                 // Who built it?
                (4, "keeper"),              // He calls himself Tunneler.
                (5, "close"),               // Oh. Him. (Panther)
                (6, "her"),                 // We know the name.
                (7, "keeper"),              // He promised to take only what we would not miss.
                (8, "her"));                // Where is he?
            // the distant industrial structure embedded beneath the ice
            // P3 (1): the first spot behind / above the bike with a clear line to the structure (from the fixed spot the settlement's
            // ring stood in front of it: e12 "blocked")
            var e12Cam = Bike.transform.position + Vector3.up * 2.5f - to * 3f; var e12At = EuropaLayout.Approach[4];
            var e12Side = Vector3.Cross(Vector3.up, Flat(to).normalized);
            foreach (var (up, sd, back) in new[] { (2.5f, 0f, 3f), (5f, 0f, 3f), (4f, 3f, 3f), (4f, -3f, 3f), (8f, 0f, 5f), (7f, 5f, 4f), (7f, -5f, 4f), (9f, 9f, 2f), (9f, -9f, 2f), (12f, 0f, 2f) })
            { var c = Bike.transform.position + Vector3.up * up - to * back + e12Side * sd; if (ChapterCamera.ClearLine(c, e12At) && ChapterCamera.ClearLine(e12At, c) && !DialogueFraming.BodyAt(c, 1f, out _) && (Keeper == null || !Keeper.Blocks(c, e12At, 0.3f) && DialogueFraming.Coverage(Camera.main, c, e12At, 40f, Keeper.transform) < 0.12f) && CameraVolume(c)) { e12Cam = c; break; } }
            _pushId++; Shoot(e12Cam, e12At, 40f, 0.01f);
            yield return Wait(1.0f);
            // P3 (1): the declared point (a route waypoint) lies INSIDE the approach tunnel's tube - never visible by construction; the
            // subject is the structure itself (the tunnel, its pipes and intakes)
            var indT = GameObject.Find("IndustrialApproach");
            if (indT != null) ImageGate.Expect(indT.transform, "the distant industrial structure", 0f, "e12_"); else ImageGate.ExpectPoint(EuropaLayout.Approach[4], "the distant industrial structure", 0f, "e12_");   // QF26 (2)
            yield return Shot("e12_the_distant_industrial_structure");
            yield return DialogueFraming.Over("the structure below the old shelf", Say("EUR_06", 9, 9));      // Below the old shelf. He has brought workers who cannot leave.
            yield return TalkWithKeeper("EUR_06", "qf45_02",
                (10, "her"),                // The Scree?
                (11, "keeper"),             // Yes.
                (12, "close"),              // Show me the way in.
                (13, "keeper"));            // QF45 (4): Not through his doors. There is an old service tunnel below the shelf. ... Follow me.
            Complete("EUR_06");
            yield return Cutscene(false);
            yield return KeeperLeadsToTheTunnel();
            Objective("Investigate Tunneler's underwater base");
        }

        // ------------------------------------------------------------------------------------------ 7: approach - quiet observation
        IEnumerator Approach()
        {
            Objective("Investigate Tunneler's underwater base");
            if (!EuropaState.SceneDone("EUR_07"))
            {
                // the playful course geometry gives way to pipes, intake channels, industrial tunnels
                var leg1 = new[] { EuropaLayout.Approach[0], EuropaLayout.Approach[1], EuropaLayout.Approach[2], EuropaLayout.Approach[3], EuropaLayout.ObservePoint };
                yield return RideRoute(leg1, "the industrial approach", 9f);
                MusicSystem.Play("europa_base", 3f);                         // the base's cover of the underwater theme
                if (_drill == null) _drill = AudioKit.Loop("europa_drill", null, EuropaLayout.Approach[5], 0.6f, AudioKit.Bus.Sfx, 6f, 120f);
                yield return StopBike();
                yield return Cutscene(true);
                // she observes: Scree workers labouring near the equipment - fatigue, coercion
                Shoot(EuropaLayout.ObservePoint + new Vector3(-3f, 2.5f, -6f), EuropaLayout.Approach[5] + Vector3.up * 1f, 44f, 0.01f);
                yield return Wait(1.0f);
                yield return Shot("e13_scree_workers_labouring");
                yield return Say("EUR_07");
                Complete("EUR_07");
                yield return Cutscene(false);
            }
            Objective("Park in the access bay");
            yield return RideRoute(new[] { EuropaLayout.Approach[4], EuropaLayout.Approach[5], EuropaLayout.BayPark }, "the access bay", 4f);
            yield return StopBike(1.5f);
            // she parks in the sheltered access bay and goes in on foot (X)
            bool off = false;
            IEnumerator Prompt() { while (!off) { SetPrompt("Get off"); if (Auto || Input.Interact.WasPressedThisFrame()) off = true; yield return null; } SetPrompt(null); }
            StartCoroutine(Prompt());
            yield return Until(() => off, "get off at the dock", 30f, "X: get off onto the dock", EuropaLayout.DockStep, () => off = true);
            off = true;
            StopAutoSwim(); Bike.ScriptDriven = false;
            Bike.Place(EuropaLayout.BayPark, 270f);
            Bike.DismountTo(EuropaLayout.DockStep, Vector3.forward);
            FollowCamera(); Cam.SnapBehind();
            yield return Shot("e14_parked_in_the_access_bay");
            // the pressure chamber: the door cycles (hiss, locks, water drains); the music turns fully to the base
            Objective("Go in through the pressure chamber");
            if (Auto) StartCoroutine(WalkSeven(EuropaLayout.PressureIn, 12f)); ShowGuide(EuropaLayout.PressureIn + Vector3.up);
            yield return Until(() => P7.z > EuropaLayout.PressureIn.z - 0.5f, "into the pressure chamber", 40f, "Walk into the pressure chamber", EuropaLayout.PressureIn, () => Seven.Place(EuropaLayout.PressureIn, Vector3.forward));
            yield return Cutscene(true);
            AudioKit.Play("europa_pressure_door", P7, 0.9f);
            Shoot(P7 + new Vector3(1.8f, 1.6f, 2.6f), P7 + Vector3.up * 1.1f, 48f, 0.01f);
            yield return Wait(2.2f);
            yield return Shot("e15_pressure_chamber");
            yield return Cutscene(false);
            Log("pressure chamber cycled: inside the base on foot (helmet kept on - the air here isn't hers)");
        }

        // ------------------------------------------------------------------------------------------ 8: first contact with Tunneler
        IEnumerator BaseContact()
        {
            Objective("Find the workers");
            if (Shots) StartCoroutine(WalkInShots());
            if (Auto) StartCoroutine(WalkRoute(EuropaLayout.ControlSpot, 30f)); StartCoroutine(GuideTo(EuropaLayout.ControlSpot, () => P7.z > 481.5f));
            yield return Until(() => P7.z > 481.5f, "into the control area", 60f, "Follow the corridor to the control room", EuropaLayout.ControlSpot, () => Seven.Place(EuropaLayout.ControlSpot, Vector3.forward));
            yield return Cutscene(true);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(Flat(EuropaLayout.ScreenAt - P7)), 300f * Time.deltaTime); yield return null; }
            // QF45 (5): she stops before the wall screen (a cut), facing it
            { var st = EuropaLayout.ScreenAt + new Vector3(-0.9f, 0f, -3.9f); st.y = EuropaLayout.BaseY; Seven.Place(st, Flat(EuropaLayout.ScreenAt - st)); Seven.Lock(true); }
            // low-angle: Tunneler appears on the industrial display, machinery lighting his shape from below
            if (Tunneler != null) { Tunneler.gameObject.SetActive(true); }
            if (ScreenCam != null) ScreenCam.enabled = true;
            if (Screen != null) Screen.enabled = true;
            // P3 (1): while he speaks from the display, the display IS the speaker for the framing check - it used to find his studio
            // body (far off in the fog) and "reframed" the shot onto it: e16 was a grey void with a floating slab. A stand-in point
            // whose head is the screen's centre.
            var standIn = new GameObject("TunnelerOnTheDisplay").transform; standIn.position = EuropaLayout.ScreenAt + Vector3.down * 1.6f;
            DialogueFraming.Speaker = id => id == "tunneler" && Screen != null && Screen.enabled ? standIn : null;
            Shoot(P7 + Vector3.up * 1.05f - Flat(EuropaLayout.ScreenAt - P7).normalized * 1.5f + Seven.transform.right * -0.95f, EuropaLayout.ScreenAt + Vector3.down * 0.1f, 50f, 0.01f);
            yield return Wait(0.6f);
            yield return Say("EUR_08", 1, 1);                   // You.
            if (Screen != null) ImageGate.Expect(Screen.transform, "Tunneler on the display", 0f, "e16_");   // QF26 (2)
            yield return Shot("e16_tunneler_on_the_screen_low_angle");
            if (Shots && Screen != null) { ImageGate.Expect(Screen.transform, "the screen bank set into the control room's wall", 0f, "q46_01_front"); yield return Cap.ShotFrom("q46_01_front_the_screen_bank_in_its_wall", EuropaLayout.ScreenAt + new Vector3(-2.6f, 0.35f, -3.4f), EuropaLayout.ScreenAt, 52f); }
            // medium on 7: she stops, then looks directly at the display
            var hd = Seven.Bone(HumanBodyBones.Head); var hp = hd != null ? hd.position : P7 + Vector3.up * 1.6f;
            Shoot(hp + Flat(EuropaLayout.ScreenAt - P7).normalized * 1.6f + Seven.transform.right * 0.5f, hp - Vector3.up * 0.15f, 40f, 0.01f);
            yield return Say("EUR_08", 2, 9);
            // he leans closer to the camera
            Shoot(EuropaLayout.ScreenAt - Vector3.forward * 2.5f + Vector3.down * 0.35f, EuropaLayout.ScreenAt, 42f, 0.6f);
            yield return Say("EUR_08", 10, 11);
            // the screen goes dark; security barriers close
            if (Screen != null) Screen.enabled = false;
            if (ScreenCam != null) ScreenCam.enabled = false;
            if (Tunneler != null) Tunneler.gameObject.SetActive(false);
            DialogueFraming.Speaker = null; Destroy(standIn.gameObject);
            var alarm = AudioKit.Loop("europa_alarm", null, P7, 0.5f, AudioKit.Bus.Sfx, 4f, 60f);
            if (Barriers != null) foreach (var b in Barriers) if (b != null && !b.activeSelf) StartCoroutine(Drop(b));
            SetZone("Corridor", false);                         // the way back is barred for now (it reopens when the workers are out)
            Shoot(EuropaLayout.ControlSpot + new Vector3(3.5f, 1.9f, 4.5f), new Vector3(-181f, EuropaLayout.BaseY + 1.2f, 479.6f), 56f, 0.01f);
            yield return Wait(1.6f);
            {   // QF63 (gate): the shot is about the barrier closing the doorway in view - declare it (it was "no subject")
                var look17 = new Vector3(-181f, EuropaLayout.BaseY + 1.2f, 479.6f); GameObject near = null; float nd = float.MaxValue;
                if (Barriers != null) foreach (var b in Barriers) if (b != null && b.activeSelf) { float d = (b.transform.position - look17).sqrMagnitude; if (d < nd) { nd = d; near = b; } }
                if (near != null) { ImageGate.Expect(near.transform, "the security barrier closing the doorway", 0f, "e17_"); Log($"e17 (QF63 gate): subject = the barrier '{near.name}' {Mathf.Sqrt(nd):0.0} m from the shot's centre"); }
            }
            yield return Shot("e17_security_barriers_close");
            if (alarm != null) StartCoroutine(AudioKit.Fade(alarm, 0f, 3f, true));
            Complete("EUR_08");
            Log(Drill != null ? Drill.Report("Europa (Tunneler on the screen)") : "DRILL HEAD (QF30 5) Europa: he never spoke in this run");
            yield return Cutscene(false);
            // QF50 (12 / 13): the worker pen's door is opened in section 9 now - after she has learnt what breaking the drills will do
        }
        /// <summary>QF13 (7): the walk in, from the gameplay camera - the dock, the pressure chamber, the corridor, the
        /// control room door - one capture every 1.2 s with the cut-away / blocked state.</summary>
        IEnumerator WalkInShots()
        {
            for (int i = 0; i < 14 && P7.z < 482f; i++)
            {
                yield return Wait(1.2f);
                if (_cut) continue;
                Log($"walk in (QF13 7) #{i}: 7 at {P7:0.0}, camera {Cam.transform.position:0.0} ({Vector3.Distance(Cam.transform.position, P7 + Vector3.up * 1.45f):0.0} m from her head), walls cut away now {(_baseWalls != null ? System.Linq.Enumerable.Count(_baseWalls, r => r != null && r.forceRenderingOff) : 0)}");
                yield return Shot($"qf13_07_walk_in_{i:00}");
            }
        }

        IEnumerator Drop(GameObject g, bool open = false)
        {
            if (!open) g.SetActive(true);
            DoorSweep.Begin(g.name + (open ? " opens" : " closes"), g.transform, open ? 1.2f : 0.6f);      // QF46 (8)
            if (!open) { g.SetActive(true); var p1 = g.transform.position; var p0 = p1 + Vector3.up * 3f; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { g.transform.position = Vector3.Lerp(p0, p1, t * t); yield return null; } g.transform.position = p1; }
            else { var p0 = g.transform.position; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { g.transform.position = p0 + Vector3.up * 3.2f * Mathf.SmoothStep(0f, 1f, t); yield return null; } g.SetActive(false); g.transform.position = p0; }
        }

        // ------------------------------------------------------------------------------------------ 9-10: freeing the Scree, the devices
        IEnumerator Workers()
        {
            if (!EuropaState.SceneDone("EUR_09"))
            {
                // QF50 (13): THE SCHEMATIC FIRST - one worker alone at a maintenance terminal in the control room's west corner, kept
                // working between shifts under one of Tunneler's camera fixtures. Before, she freed the workers first and only then
                // learnt that breaking the drills would destroy the base (Dan: the stakes come first).
                var sw = Scree != null && Scree.Length > 1 ? Scree[1] : null;
                var term = EuropaLayout.TerminalAt;
                Transform screeSpeaking = sw;                                    // the shared speaker check finds the worker who speaks
                DialogueFraming.Speaker = id => id == "scree" ? screeSpeaking : null;
                if (sw != null) { sw.gameObject.SetActive(true); sw.position = term + new Vector3(0f, 0f, 1.05f); sw.rotation = Quaternion.LookRotation(Vector3.back); Anim(sw, "work"); }
                HuddleWorkers(false);
                Objective("Find a way to stop the drills");
                var meet = term + new Vector3(1.9f, 0f, 1.6f);
                if (Auto) StartCoroutine(WalkRoute(meet, 20f)); StartCoroutine(GuideTo(meet, () => Flat(P7 - meet).magnitude < 1.6f));
                yield return Until(() => Flat(P7 - meet).magnitude < 1.6f, "the worker at the terminal", 60f, "A worker alone at a terminal in the control room's west corner", meet, () => Seven.Place(meet, Vector3.left));
                yield return Cutscene(true);
                var swp = sw != null ? sw.position : term;
                Seven.transform.rotation = Quaternion.LookRotation(Flat(swp - P7));
                if (sw != null) { Anim(sw, "alert"); sw.rotation = Quaternion.LookRotation(Flat(P7 - swp)); }          // the worker freezes, turns to her
                Seven.Gesture(swp + Vector3.up * 1.2f);                                                                   // she shows open hands
                Shoot(P7 + Flat(swp - P7).normalized * -1.4f + Vector3.Cross(Vector3.up, Flat(swp - P7).normalized) * 1.1f + Vector3.up * 1.7f, swp + Vector3.up * 1.3f, 44f, 0.01f);
                yield return Wait(0.6f);
                yield return Shot("qf50_13a_the_worker_at_the_terminal");
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_S0"), false);                 // I'm here to stop the drills.
                Seven.Release();
                // the worker glances at the camera fixture, then brings up the schematic
                if (sw != null && CameraFixture != null) { var q0 = sw.rotation; var qc = Quaternion.LookRotation(Flat(CameraFixture.position - sw.position)); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { sw.rotation = Quaternion.Slerp(q0, qc, t); yield return null; } Shoot(sw.position + Vector3.up * 1.6f + Flat(P7 - sw.position).normalized * 1.6f, CameraFixture.position, 46f, 0.01f); if (CameraLens != null) Glow(CameraLens, 2.2f); yield return Wait(0.9f); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { sw.rotation = Quaternion.Slerp(qc, Quaternion.LookRotation(Vector3.back), t); yield return null; } }
                if (sw != null) Anim(sw, "work");
                if (SchematicTerminal != null) Glow(SchematicTerminal, 1.6f);
                AudioKit.Play("console_select", term, 0.6f);
                var scr = term + new Vector3(0f, 1.15f, 0.05f);
                Shoot(scr + new Vector3(0.9f, 0.55f, 1.6f), scr, 40f, 0.01f);
                ImageGate.ExpectPoint(scr, "the schematic on the terminal", 0f, "qf50_13b");
                yield return Wait(0.6f);
                yield return Shot("qf50_13b_the_schematic_on_the_terminal");
                yield return Say("EUR_09", 5, 6);                                                // These connections feed the drills... / What happens to the base?
                Shoot(scr + new Vector3(0.35f, 0.25f, 0.75f), scr + new Vector3(-0.1f, -0.05f, 0f), 30f, 0.8f);     // the section, on the schematic
                yield return Say("EUR_09", 7, 8);                                                // This section will not survive. / Then nobody stays in it.
                // Panther: count who's in it - the camera finds the barred door of the worker pen down the room (7 in the frame)
                var door = EuropaLayout.HoldingDoor + Vector3.up * 1.7f;
                { var dd = Flat(door - P7).normalized; for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(dd), 300f * Time.deltaTime); yield return null; }
                  Shoot(P7 - dd * 1.6f + Vector3.Cross(Vector3.up, dd) * 0.45f + Vector3.up * 1.85f, door, 42f, 0.01f); }
                ImageGate.ExpectPoint(door, "the barred door of the worker pen", 0f, "qf50_13c");
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_S1", "EUR_09_S2"), false);      // Then count who's in it... / My crew. He locks us in between shifts.
                yield return Shot("qf50_13c_the_barred_door_down_the_room");
                yield return Cutscene(false);

                // QF50 (12): THE RESCUE - they shrink back from the door like they would for a guard; she stops at the window
                Objective("Free the workers behind the door");
                var win = EuropaLayout.HoldingDoor + new Vector3(1.1f, 0f, 0f);
                if (Auto) StartCoroutine(WalkRoute(win, 20f)); StartCoroutine(GuideTo(win, () => Flat(P7 - win).magnitude < 1.4f));
                yield return Until(() => Flat(P7 - win).magnitude < 1.4f, "the window in the barred door", 60f, "The barred door on the west wall", win, () => Seven.Place(win, Vector3.left));
                yield return Cutscene(true);
                Seven.Place(win, Vector3.left); Seven.Lock(true);
                HuddleWorkers(true);
                var inside = EuropaLayout.HoldingDoor + new Vector3(-3.2f, 1.4f, 0.4f);
                Shoot(P7 + new Vector3(1.2f, 1.75f, -0.9f), inside, 44f, 0.01f);                                          // over her shoulder through the window
                ImageGate.ExpectPoint(inside, "the workers huddled back from the door", 0f, "qf50_12a");
                yield return Wait(1.4f);
                yield return Shot("qf50_12a_they_huddle_back_from_the_door");
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_P1"), false);                   // They think you're one of his.
                Shoot(EuropaLayout.HoldingDoor + new Vector3(-2.4f, 1.72f, 0.05f), P7 + Vector3.up * 1.6f, 42f, 0.01f);   // her face at the window, from the workers' side through the bars
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_P2"), false);                   // It's all right. I'm not with him.
                screeSpeaking = Scree != null && Scree.Length > 3 ? Scree[3] : sw;      // one of the crew answers from the back of the pen
                Shoot(P7 + new Vector3(0.9f, 1.7f, 0.7f), inside, 40f, 0.01f);
                yield return Shot("qf50_12b_the_window_line");
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_P3"), false);                   // Every time that door opens...
                yield return Cutscene(false);
                // she opens the door: the override panel beside it (no guard is ever harmed)
                yield return Interact(EuropaLayout.HoldingDoor + new Vector3(2.0f, 0f, -2.9f), "Open the door", "the worker pen's door", "The barred door's panel, beside it on the west wall");
                yield return Cutscene(true);
                if (DoorHolding != null) StartCoroutine(Drop(DoorHolding, true));
                SetZone("HoldingDoor", true);
                AudioKit.Play("europa_pressure_door", EuropaLayout.HoldingDoor, 0.7f);
                // she steps aside, leaving the doorway clear; the first worker stands beside her at the door
                var aside = EuropaLayout.HoldingDoor + new Vector3(1.4f, 0f, 1.6f);
                Seven.Place(aside, Vector3.left); Seven.Lock(true);
                if (sw != null) { sw.position = EuropaLayout.HoldingDoor + new Vector3(1.3f, 0f, -1.3f); sw.rotation = Quaternion.LookRotation(Vector3.left); Anim(sw, "idle"); }
                var w0 = Scree != null && Scree.Length > 0 ? Scree[0] : null;
                if (w0 != null) { w0.position = EuropaLayout.HoldingDoor + new Vector3(-1.4f, 0f, 0f); w0.rotation = Quaternion.LookRotation(Vector3.right); Anim(w0, "idle"); screeSpeaking = w0; }
                Shoot(EuropaLayout.HoldingDoor + new Vector3(4.2f, 1.7f, -1.2f), EuropaLayout.HoldingDoor + new Vector3(-0.6f, 1.2f, 0.2f), 50f, 0.01f);
                yield return Wait(1.3f);
                yield return Shot("qf50_12c_the_doorway_clear");
                yield return Say("EUR_09", 1, 4);                                                // Where are we being taken this time? / Out. / All of us? / All of you.
                // QF63 (QF62 "objectives after EUR_09_04"): the worker beside her says where the transports are and why the lift is dead,
                // right before that objective appears (an explicit id: never part of the Say range above)
                yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_T1"), false);             // The transports are in the north dock. The lift has no power - he cuts it between shifts.
                yield return Cutscene(false);
                // gameplay with agency: one worker opens the transport access, she restores power to the evacuation lift
                Objective("Get everyone to the transports - restore power to the evacuation lift");
                bool transportOpen = false;
                IEnumerator OpenTransport() { yield return WorkerOpensTransport(); transportOpen = true; }
                StartCoroutine(OpenTransport());
                yield return Interact(EuropaLayout.LiftPanel + new Vector3(0f, 0f, -0.95f), "Restore power", "the evacuation lift's power", "The lift's power panel is in the transport dock (north wall)");
                if (BasePanels != null && BasePanels.Length > 1) Glow(BasePanels[1], 1.6f);
                AudioKit.Play("energy_point", EuropaLayout.LiftPanel, 0.7f);
                // QF63: the worker who opened the transport access (in the same dock) turns to her and says where the charges are and what
                // they are for, right before the devices objective; she keeps control (no lock), the crew starts for the transports after it
                {
                    var tw = Scree != null && Scree.Length > 2 ? Scree[2] : null;
                    for (float t0 = Time.time; !transportOpen && Time.time - t0 < 6f;) yield return null;
                    if (tw != null) { Anim(tw, "idle"); var d = Flat(P7 - tw.position); if (d.sqrMagnitude > 1e-3f) tw.rotation = Quaternion.LookRotation(d); screeSpeaking = tw; }
                    yield return Dlg.PlayLines(EuropaDialogue.Ids("EUR_09_T2"), false);         // The charges for the shafts are in the machinery room. Set one on each connection.
                    Log($"QF63 EUR_09_T1 / T2: the transports + the lift set up before their objective, the charges before the devices (speaker {(tw != null ? $"{Flat(P7 - tw.position).magnitude:0.0} m from her" : "missing")})");
                }
                Log("evacuation lift powered; the workers walk to the transports (away from the extraction machinery)");
                StartCoroutine(WorkersToTransports());
                DialogueFraming.Speaker = null;
                Log("EUROPA ORDER (QF50 12/13): the schematic at the terminal first (the stakes), then the window, the door, the evacuation");
                Complete("EUR_09");
            }
            // section 10: the demolition devices (abstract), detonation only once everyone is clear - no timer
            Objective($"Place the demolition devices ({EuropaState.Devices.Count}/3)");
            if (DoorMachine != null && DoorMachine.activeSelf) { WorkerToMachineDoor(); Anim(_doorWorker, "work"); yield return Drop(DoorMachine, true); Anim(_doorWorker, "idle"); Log("a worker opens the machinery section for her (agency)"); }
            SetZone("MachineDoor", true);
            var panther = StartCoroutine(PantherTracksTransports());
            for (int i = 0; i < 3; i++)
            {
                if (EuropaState.HasDevice("dev_" + i)) continue;
                var spot = EuropaLayout.DeviceSpots[i];
                yield return Interact(spot + Flat(EuropaLayout.MachineDoor - spot).normalized * 0.9f, "Place the device", $"demolition device {i + 1}", "The machinery connections glow faintly: X at each one");
                Seven.Touch(spot + Vector3.up * 1.0f);
                yield return Wait(0.5f);
                if (DeviceSlots != null && i < DeviceSlots.Length && DeviceSlots[i] != null) DeviceSlots[i].gameObject.SetActive(true);
                AudioKit.Play("europa_device_place", spot, 0.8f);
                EuropaState.PlaceDevice("dev_" + i);
                Seven.Release();
                Objective($"Place the demolition devices ({EuropaState.Devices.Count}/3)");
                Log($"demolition device {i + 1} placed (saved)");
                if (i == 2)
                {
                    // insert: her hand on the last device - "Ready here."
                    yield return Cutscene(true);
                    // QF45: the insert is of the device (it was aimed at her hand from below and showed mostly her hip)
                    var dv = DeviceSlots != null && i < DeviceSlots.Length ? DeviceSlots[i] : null; var dp = dv != null ? dv.position : spot + Vector3.up * 1.2f; var df = dv != null ? dv.forward : Flat(P7 - spot).normalized;
                    var ic = dp + df * 1.15f + Vector3.up * 0.25f; foreach (var c in new[] { dp + df * 1.15f + Vector3.up * 0.25f, dp + df * 0.95f + Vector3.up * 0.5f, dp + Quaternion.Euler(0f, 35f, 0f) * df * 1.1f + Vector3.up * 0.3f, dp + Quaternion.Euler(0f, -35f, 0f) * df * 1.1f + Vector3.up * 0.3f }) if (ChapterCamera.ClearLine(c, dp) && !DialogueFraming.BodyAt(c, 0.4f, out _)) { ic = c; break; }
                    Shoot(ic, dp, 34f, 0.01f);
                    if (dv != null) ImageGate.Expect(dv, "the last device in place", 0f, "e20_insert");
                    yield return Wait(0.5f);
                    yield return Shot("e20_insert_hand_on_the_last_device");
                    yield return Cutscene(false);
                }
            }
            Seven.Release();
            yield return WaitForTransports();
            if (panther != null) StopCoroutine(panther);
            Complete("EUR_10");
            // the way back opens (the barriers lift): the evacuation is done
            if (Barriers != null) foreach (var b in Barriers) if (b != null && b.activeSelf) StartCoroutine(Drop(b, true));
            SetZone("Corridor", true); SetZone("WindowHall", true);
        }

        IEnumerator WorkerOpensTransport()
        {
            var w = Scree != null && Scree.Length > 2 ? Scree[2] : null;
            if (w != null)
            {
                Anim(w, "walk");
                var to = EuropaLayout.TransportPanel + new Vector3(1.75f, 0f, -0.4f);
                for (float t0 = Time.time; Flat(to - w.position).magnitude > 0.3f && Time.time - t0 < 12f;) { var d = Flat(to - w.position); w.position += d.normalized * Mathf.Min(d.magnitude, 1.1f * Time.deltaTime); w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(d), 300f * Time.deltaTime); yield return null; }
                Anim(w, "work");
                yield return Wait(1.2f);
            }
            if (BasePanels != null && BasePanels.Length > 0) Glow(BasePanels[0], 1.6f);
            if (DoorTransport != null && DoorTransport.activeSelf) StartCoroutine(Drop(DoorTransport, true));
            SetZone("TransportDoor", true);
            AudioKit.Play("europa_pressure_door", EuropaLayout.TransportPanel, 0.6f);
            Log("a worker opens the transport access himself (agency, section 9)");
        }

        IEnumerator WorkersToTransports()
        {
            if (Scree == null) yield break;
            for (int i = 0; i < Scree.Length; i++)
            {
                var w = Scree[i]; if (w == null) continue;              // QF50 (13): the schematic worker goes with his crew now
                StartCoroutine(WalkWorker(w, EuropaLayout.TransportDock + new Vector3(-1.5f * (i % 3), 0f, -2f + 1.5f * (i / 3)), 1.0f));
                yield return Wait(0.4f);
            }
        }
        IEnumerator WalkWorker(Transform w, Vector3 to, float speed)
        {
            Anim(w, "walk");
            for (float t0 = Time.time; Flat(to - w.position).magnitude > 0.3f && Time.time - t0 < 30f;)
            {
                if (w == _doorWorker) yield break;               // QF46 (8): he has gone to open the machinery door
                var d = Flat(to - w.position);
                w.position += d.normalized * Mathf.Min(d.magnitude, speed * Time.deltaTime);
                if (d.sqrMagnitude > 1e-3f) w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(d), 300f * Time.deltaTime);
                yield return null;
            }
            Anim(w, "idle");
        }
        /// <summary>QF50 (12): the crew in their pen - by the north wall (off the door line), or shrunk back from the door when she is at
        /// the window (heads down, together at the far side, the way they would for a guard).</summary>
        void HuddleWorkers(bool back)
        {
            if (Scree == null) return;
            for (int i = 0; i < Scree.Length; i++)
            {
                var w = Scree[i]; if (w == null || i == 1) continue;
                int k = i == 0 ? 0 : i - 1;
                var at = back ? EuropaLayout.HoldingDoor + new Vector3(-5.2f - 0.9f * (k % 3), 0f, -1.2f + 1.0f * (k / 3) + 0.35f * (k % 2)) : new Vector3(-197.5f - 2.2f * (k % 3), EuropaLayout.BaseY, 491.6f + 1.6f * (k / 3));
                if (back) StartCoroutine(ShrinkBack(w, at)); else { w.position = at; w.rotation = Quaternion.LookRotation(Vector3.back); Anim(w, "idle"); }
            }
        }
        IEnumerator ShrinkBack(Transform w, Vector3 at)
        {
            Anim(w, "walk");
            for (float t0 = Time.time; Flat(at - w.position).magnitude > 0.2f && Time.time - t0 < 4f;) { var d = Flat(at - w.position); w.position += d.normalized * Mathf.Min(d.magnitude, 1.4f * Time.deltaTime); if (d.sqrMagnitude > 1e-3f) w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(d), 360f * Time.deltaTime); yield return null; }
            var face = Flat(EuropaLayout.HoldingDoor - w.position);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(face), 300f * Time.deltaTime); yield return null; }
            Anim(w, "alert");                                                    // cowering, facing the door
        }
        void Anim(Transform w, string state)
        {
            var a = w != null ? w.GetComponentInChildren<Animator>() : null;
            if (a != null && a.HasState(0, Animator.StringToHash(state))) a.CrossFadeInFixedTime(state, 0.25f);
        }

        int _transportsAway;
        IEnumerator PantherTracksTransports()
        {
            // Panther follows the departing transports through the saucer's instruments
            yield return Wait(6f);
            DepartTransport(0);
            yield return Say("EUR_10", 1, 3);                   // First transport is away. / And the others? / Still boarding.
        }
        void DepartTransport(int i)
        {
            if (Transports == null || i >= Transports.Length || Transports[i] == null || !Transports[i].gameObject.activeSelf) return;
            _transportsAway = Mathf.Max(_transportsAway, i + 1);
            StartCoroutine(MoveAway(Transports[i], Vector3.left * 60f, 8f));
            if (Scree != null) foreach (var s in Scree) if (s != null && s.gameObject.activeSelf && Flat(s.position - EuropaLayout.TransportDock).magnitude < 6f && UnityEngine.Random.value < 0.6f) s.gameObject.SetActive(false);
            Log($"transport {i + 1} away");
        }
        IEnumerator MoveAway(Transform t, Vector3 by, float seconds)
        {
            var p0 = t.position;
            for (float u = 0f; u < 1f; u += Time.deltaTime / seconds) { t.position = p0 + by * (u * u); yield return null; }
            t.gameObject.SetActive(false);
        }
        IEnumerator WaitForTransports()
        {
            // she has reached the final objective: "Ready here." / "Then wait." - the alarm; tension, no timer; the last ones go
            yield return Say("EUR_10", 4, 5);
            var alarm = AudioKit.Loop("europa_alarm", null, P7, 0.45f, AudioKit.Bus.Sfx, 4f, 60f);
            Objective("Wait until everyone is clear");
            Shoot(P7 + new Vector3(3f, 2.2f, -3f), EuropaLayout.MachineDoor + Vector3.up * 1.2f, 50f, 1.0f);   // she looks toward the access tunnel
            yield return Wait(2.5f);
            for (int i = 1; Transports != null && i < Transports.Length; i++) { DepartTransport(i); yield return Wait(2.2f); }
            if (Scree != null) foreach (var s in Scree) if (s != null) s.gameObject.SetActive(false);
            yield return Say("EUR_10", 6, 6);                   // Last transport moving.
            yield return Wait(1.4f);                            // a pause
            yield return Say("EUR_10", 7, 7);                   // They're clear. (a relieved breath)
            if (alarm != null) StartCoroutine(AudioKit.Fade(alarm, 0.15f, 2f));
            _alarm = alarm;
            Log($"evacuation: every transport away ({_transportsAway}); workers in the base 0; detonation now available");
            FollowCamera();
        }
        AudioSource _alarm;

        /// <summary>QF46 (1): the way back past Tunneler's screen: the player's view in the window hall, at the control room's door and in the
        /// room, and from behind her looking to where the screen is (its wall between).</summary>
        IEnumerator ReturnPastTheScreen()
        {
            var at = new[] { 501.5f, 497.5f, 494.5f, 490.5f }; int n = 0;
            while (!Bike.Riding && n < at.Length && !EuropaState.SceneDone("EUR_12"))
            {
                if (!_cut && P7.z < at[n] && P7.z > 480f)
                {
                    n++; Log($"return route (QF46 1) {n}: 7 at {P7:0.0}, the camera at {Cam.transform.position:0.0}, walls cut away now {_cutUntil.Count}");
                    ImageGate.Expect(Seven.transform, "7 on the way back to the bike", 0f, "q46_01_return"); yield return Shot($"q46_01_return_{n}_the_players_view");
                    if (n <= 3)
                    {
                        var head = P7 + Vector3.up * 1.4f; var from = new Vector3(-182.5f, EuropaLayout.BaseY + 2.2f, P7.z + 2.8f);
                        ImageGate.Expect(Seven.transform, "7 in the window hall, the screen's wall beyond her", 0f, "q46_01_return");
                        yield return Cap.ShotFrom($"q46_01_return_{n}_toward_the_screen", from, Vector3.Lerp(head, EuropaLayout.ScreenAt, 0.2f), 60f);
                    }
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------------------------------ 11-13: Tunneler escapes, the escape, after the noise
        IEnumerator EscapeAll()
        {
            if (!EuropaState.SceneDone("EUR_11"))
            {
                Objective("Return to the bike");
                if (Auto) StartCoroutine(WalkRoute(EuropaLayout.ControlSpot, 40f)); StartCoroutine(GuideTo(EuropaLayout.ControlSpot, () => _cut || (P7.x > -191f && P7.x < -171f && P7.z > 481f && P7.z < 493f)));
                yield return Until(() => P7.x > -191f && P7.x < -171f && P7.z > 481f && P7.z < 493f, "back through the control room", 90f, "Back east through the holding area to the control room", EuropaLayout.ControlSpot, () => Seven.Place(EuropaLayout.ControlSpot, Vector3.forward));
                yield return Cutscene(true);
                // wide, separated docking chambers: across the sealed observation window (QF45 7: EuropaDirectorQF45.Confrontation)
                yield return Confrontation();
                Complete("EUR_11");
                yield return Cutscene(false);
                Log("Tunneler escapes (not a boss fight): he survives and will remember this");
            }
            // back to the bike (the dock)
            if (!EuropaState.SceneDone("EUR_12"))
            {
                Objective("Return to the bike");
                if (!Bike.Riding)
                {
                    if (Shots) StartCoroutine(ReturnPastTheScreen());      // QF46 (1)
                    if (Auto) StartCoroutine(WalkRoute(EuropaLayout.DockStep, 60f)); StartCoroutine(GuideTo(EuropaLayout.DockStep, () => Bike.Riding || Flat(EuropaLayout.DockStep - P7).magnitude < 2.2f));
                    bool on = false;
                    IEnumerator Prompt() { while (!on) { bool near = Flat(EuropaLayout.DockStep - P7).magnitude < 2.2f; SetPrompt(near ? "Ride" : null); if (near && (Auto || Input.Interact.WasPressedThisFrame())) on = true; yield return null; } SetPrompt(null); }
                    StartCoroutine(Prompt());
                    yield return Until(() => on, "back on the bike", 90f, "Back south down the corridor and through the pressure chamber to the dock: X to ride", EuropaLayout.DockStep, () => { Seven.Place(EuropaLayout.DockStep, Vector3.back); on = true; });
                    on = true;
                    Bike.Place(EuropaLayout.BayPark, 200f); Bike.Mount(); FollowCamera();
                }
                yield return Cutscene(true);
                { var g = Bike.GripR.position; Shoot(g + Bike.transform.right * 0.9f + Vector3.up * 0.35f + Bike.transform.forward * 0.5f, g, 32f, 0.01f); }
                yield return Wait(0.6f);
                yield return Shot("e23_insert_hands_settle_into_the_grips");
                yield return Say("EUR_12", 1, 4);                // Panther? / I'm here. / Everyone clear? / Everyone we brought out...
                // QF13 (14): the detonation is SHOWN - she triggers it; a wide shot of the base: the first blast erupts (a huge
                // white flash, a rolling boil of bubbles and debris, the structure buckling), the shockwave hits the camera
                if (_alarm != null) StartCoroutine(AudioKit.Fade(_alarm, 0f, 1f, true));
                if (_drill != null) { StartCoroutine(AudioKit.Fade(_drill, 0f, 1.5f, true)); _drill = null; }
                yield return Detonation();
                yield return EscapeRide();                        // QF38 (4): still in the cutscene - auto-driven; control back after EUR_13
                Complete("EUR_12");
            }
            if (!EuropaState.SceneDone("EUR_13")) yield return AfterTheNoise();
            else if (_cut) yield return EscapeHandBack();
        }
        IEnumerator Flash(Light l, float delay)
        {
            if (l == null) yield break;
            yield return Wait(delay);
            float i0 = l.intensity;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { l.intensity = i0 + 6f * (1f - t / 0.5f); yield return null; }
            l.intensity = 0f;                                   // power fails in that section
        }

        public Transform EscapeBlast; public Transform[] EscapeDebris;
        static Vector3 BaseCore => EuropaLayout.Approach[6] + Vector3.up * 2f;          // where the first blast erupts (the extraction structure at the bay)
        /// <summary>QF13 (14): the first blast, seen from outside the base.</summary>
        IEnumerator Detonation()
        {
            // the wide down the industrial approach tube (on its axis, so its walls never block the view), ~40 m from the bay
            var camAt = Vector3.Lerp(EuropaLayout.Approach[4], EuropaLayout.Approach[6], 0.7f) + Vector3.up * 3.5f;
            Shoot(camAt, BaseCore + Vector3.up * 2f, 54f, 0.01f);
            yield return Wait(0.6f);
            yield return Shot("qf13_14a_the_base_before_the_blast");
            AudioKit.Play("europa_demolition", null, 1f);
            for (int i = 0; BaseLights != null && i < BaseLights.Length; i++) StartCoroutine(Flash(BaseLights[i], i * 0.12f));
            var bl = EscapeBlast; Light bLight = bl != null ? bl.GetComponentInChildren<Light>(true) : null;
            if (bl != null) { bl.gameObject.SetActive(true); bl.position = BaseCore; bl.localScale = Vector3.one * 0.2f; }
            var buckle = new List<(Transform t, Vector3 p, Quaternion r)>();
            foreach (var n in new[] { "WorkPlatform", "PipesAndIntakes" }) { var g = GameObject.Find(n); if (g != null) buckle.Add((g.transform, g.transform.position, g.transform.rotation)); }
            StartCoroutine(UI.Fade(0.85f, 0.08f, 1f));
            if (Ruptures != null) { Ruptures.transform.position = BaseCore; Ruptures.Emit(500); }
            ThrowDebris(BaseCore, 22f, 16);
            bool shot = false, hit = false;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / 1.6f);
                if (bl != null) { bl.localScale = Vector3.one * Mathf.Lerp(0.2f, 2.8f, Mathf.SmoothStep(0f, 1f, u)); bl.rotation = Quaternion.LookRotation(bl.position - Cam.transform.position); }
                if (bLight != null) bLight.intensity = Mathf.Lerp(30f, 6f, u);
                if (t > 0.12f && t - Time.deltaTime <= 0.12f) StartCoroutine(UI.Fade(0f, 0.6f, 1f));
                foreach (var b in buckle) b.t.SetPositionAndRotation(b.p + Vector3.down * 2.5f * u * u, b.r * Quaternion.Euler(6f * u, 0f, -9f * u));
                if (Ruptures != null && Mathf.Repeat(t, 0.15f) < Time.deltaTime) { Ruptures.transform.position = BaseCore + UnityEngine.Random.insideUnitSphere * 10f; Ruptures.Emit(60); }
                if (!shot && t > 0.5f) { shot = true; StartCoroutine(Shot("qf13_14b_the_blast_erupts")); }
                if (!hit && t > 1.2f) { hit = true; AudioKit.Play("europa_pressure_wave", null, 0.9f); CameraShake.Quake(1.6f, 1.1f); Cam.Shot(camAt + (camAt - BaseCore).normalized * 3f, BaseCore + Vector3.up * 2f, 0.25f, false, 58f); StartCoroutine(Shot("qf13_14c_the_shockwave_hits")); }
                yield return null;
            }
            if (bl != null) bl.gameObject.SetActive(false);
            Log("escape (QF13 14): the detonation shown - wide on the base, the blast (white flash, boil of bubbles + debris), the structure buckling, the shockwave on the camera");
        }
        void ThrowDebris(Vector3 at, float speed, int n)
        {
            if (EscapeDebris == null) return;
            for (int i = 0; i < Mathf.Min(n, EscapeDebris.Length); i++) { var d = EscapeDebris[(i + _debrisNext) % EscapeDebris.Length]; if (d != null) StartCoroutine(Fly(d, at + UnityEngine.Random.insideUnitSphere * 3f, UnityEngine.Random.onUnitSphere * speed * UnityEngine.Random.Range(0.4f, 1f))); }
            _debrisNext += n;
        }
        int _debrisNext;
        IEnumerator Fly(Transform d, Vector3 from, Vector3 v)
        {
            d.gameObject.SetActive(true); d.position = from; var spin = UnityEngine.Random.onUnitSphere * 200f;
            // QF15 (2): a flying piece never passes into the bike - it glances off her bubble of space (the wall test found
            // debris moving through the bike: the bike's sweep only stops HER moving into things)
            var rd = d.GetComponentInChildren<Renderer>(); float rad = rd != null ? Mathf.Max(rd.bounds.extents.x, Mathf.Max(rd.bounds.extents.y, rd.bounds.extents.z)) : 1f;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                v *= Mathf.Pow(0.45f, Time.deltaTime); v += Vector3.down * 3f * Time.deltaTime; d.position += v * Time.deltaTime; d.Rotate(spin * Time.deltaTime, Space.World);
                if (Bike != null)
                {
                    var bc = Bike.transform.position + Vector3.up * 0.6f; var off = d.position - bc; float keep = HoverBike.BodyRadius + rad + 0.35f;
                    if (off.sqrMagnitude < keep * keep) { var n = off.sqrMagnitude > 1e-4f ? off.normalized : Vector3.up; d.position = bc + n * keep; if (Vector3.Dot(v, n) < 0f) v = Vector3.Reflect(v, n) * 0.5f; }
                }
                yield return null;
            }
            d.gameObject.SetActive(false);
        }

        /// <summary>Section 12: the chase out. The destruction advances behind her along the tunnel (a little slower than the
        /// bike at speed): readable steering past three broken supports, Panther's warnings, a collapsing narrow with a low
        /// tracking shot, the burst into open water, the pressure wave (she recovers - no cut). Fair and retryable: caught by
        /// the destruction or a crash into a support = a white flash and the ride restarts from its beginning.</summary>
        IEnumerator EscapeRide()
        {
            // QF38 (4): the chase is AUTO-DRIVEN. Dan (rc1): "leaving Europa's base you can't see where you're going" - the chase
            // framings look back at her (the front camera, the side tracking shot) while she had to steer past three falling
            // supports. Now control is taken for the stretch: the camera shows the blast racing behind her, the bike drives
            // itself on the guide line (the tunnel's centre, past each support on its open side - QF32's SafeLine) on rails, no
            // crash / retry; control comes back in the open water, facing the way on, the camera behind her (AfterTheNoise).
            Objective("Get out!");
            int tries = 1;
            _cut = true;                                        // control taken (no hints / skips; the player-style bot waits)
            Bike.Place(EuropaLayout.Escape[0], 200f);
            if (!Bike.Riding) Bike.Mount();
            StopAutoSwim(); Bike.ScriptDriven = true; Bike.ScriptSteer = 0f; Bike.ScriptThrottle = 0f; Bike.ScriptRise = 0f;
            FollowCamera(); Cam.SnapBehind();
            float front = -34f;                                 // the blast front's distance along the path (behind her start)
            var pts = EuropaLayout.Escape;
            float total = 0f; var seg = new float[pts.Length]; for (int i = 1; i < pts.Length; i++) { seg[i] = Vector3.Distance(pts[i - 1], pts[i]); total += seg[i]; }
            Vector3 OnPath(float s) { if (s <= 0f) return pts[0] + (pts[0] - pts[1]).normalized * -s; for (int i = 1; i < pts.Length; i++) { if (s <= seg[i]) return Vector3.Lerp(pts[i - 1], pts[i], s / seg[i]); s -= seg[i]; } return pts[pts.Length - 1]; }
            float Along(Vector3 p) { float best = float.MaxValue, acc0 = 0f, at = 0f; for (int i = 1; i < pts.Length; i++) { var ab = pts[i] - pts[i - 1]; float u = Mathf.Clamp01(Vector3.Dot(p - pts[i - 1], ab) / ab.sqrMagnitude); float d = (pts[i - 1] + ab * u - p).sqrMagnitude; if (d < best) { best = d; at = acc0 + u * seg[i]; } acc0 += seg[i]; } return at; }
            var safe = SafeLine();
            LogEscapeLine(safe);
            // the rail: the bay's exit, the guide line, the mouth and a little beyond - a Catmull-Rom curve sampled every 0.5 m
            var ctrl = new List<Vector3> { EuropaLayout.Escape[0] };
            foreach (var q in safe) if ((q - ctrl[ctrl.Count - 1]).magnitude > 2f && q.z < ctrl[ctrl.Count - 1].z + 0.5f && q.z > EuropaLayout.EscapeMouth.z) ctrl.Add(q);
            ctrl.Add(EuropaLayout.EscapeMouth); ctrl.Add(EuropaLayout.EscapeMouth + (EuropaLayout.OpenWaterStop - EuropaLayout.EscapeMouth).normalized * 8f);
            var rail = new List<Vector3>();
            for (int i = 0; i < ctrl.Count - 1; i++)
            {
                var p0 = ctrl[Mathf.Max(0, i - 1)]; var p1 = ctrl[i]; var p2 = ctrl[i + 1]; var p3 = ctrl[Mathf.Min(ctrl.Count - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.5f));
                for (int k = 0; k < n; k++) { float u = k / (float)n, u2 = u * u, u3 = u2 * u; rail.Add(EuropaLayout.SwimClamp(0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3), 1.3f)); }
            }
            rail.Add(ctrl[ctrl.Count - 1]);
            var racc = new float[rail.Count]; for (int i = 1; i < rail.Count; i++) racc[i] = racc[i - 1] + Vector3.Distance(rail[i - 1], rail[i]);
            float railLen = racc[rail.Count - 1];
            Vector3 RailAt(float s, out Vector3 dir) { int i = 1; while (i < rail.Count - 1 && racc[i] < s) i++; float u = Mathf.InverseLerp(racc[i - 1], racc[i], s); dir = (rail[i] - rail[i - 1]).normalized; return Vector3.Lerp(rail[i - 1], rail[i], u); }
            float worstSupport = float.MaxValue; foreach (var rp0 in rail) foreach (var sp in EuropaLayout.EscapeSupports) worstSupport = Mathf.Min(worstSupport, Vector3.Distance(rp0, sp));
            Log($"ESCAPE AUTODRIVE (QF38 4): control taken for the chase - the bike drives itself on the guide line ({rail.Count} rail points, {railLen:0} m, nearest support centre {worstSupport:0.0} m); the camera shows the blast behind her");
            Bike.Rails = true;
            float railS = 0f, railSpeed = Mathf.Max(8f, Bike.Speed);
            var chaseBl = EscapeBlast; Light chaseLight = chaseBl != null ? chaseBl.GetComponentInChildren<Light>(true) : null;
            if (chaseBl != null) { chaseBl.gameObject.SetActive(true); chaseBl.localScale = Vector3.one; }
            var fell = new bool[EscapeSupports != null ? EscapeSupports.Length : 0];
            if (EscapeSupports != null) foreach (var s in EscapeSupports) if (s != null) s.gameObject.SetActive(false);   // they fall in during the ride
            bool saidJunction = false, saidNext = false, saidNarrow = false, saidKeep = false, lowShot = false;
            float lastRupture = 0f, lastDebris = 0f; float t0 = Time.time;
            string frame = "";
            float minGap = 999f, maxGap = 0f; int inFrame = 0, frames = 0;
            while (railS < railLen - 0.5f && Time.time - t0 < 60f)
            {
                float me = Along(Bike.transform.position);
                float gap0 = me - front;
                float fs = Mathf.Lerp(17f, 22.5f, Mathf.Clamp01(me / total)) + Mathf.Clamp(gap0 - 22f, 0f, 24f) * 0.5f;
                front += fs * Time.deltaTime;
                // the bike keeps a dramatic but safe lead of ~14 m ahead of the front
                railSpeed = Mathf.MoveTowards(railSpeed, Mathf.Clamp(fs + (14f - gap0) * 0.6f, 12f, 25f), 14f * Time.deltaTime);
                railS += railSpeed * Time.deltaTime;
                var rp = RailAt(railS, out var rdir);
                Bike.RailSpeed = railSpeed;
                Bike.RailPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(rdir.y, -1f, 1f)) * Mathf.Rad2Deg, -HoverBike.MaxPitchDeg, HoverBike.MaxPitchDeg);
                var fl = Flat(rdir);
                float yawNow = Bike.transform.eulerAngles.y, yawWant = fl.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(fl).eulerAngles.y : yawNow;
                Bike.RailLean = Mathf.Clamp(-Mathf.DeltaAngle(yawNow, yawWant) * 6f, -18f, 18f);
                Bike.transform.SetPositionAndRotation(rp, Quaternion.Euler(0f, Mathf.MoveTowardsAngle(yawNow, yawWant, 160f * Time.deltaTime), 0f));
                var fp = OnPath(front); var fdir = (OnPath(front + 2f) - fp).normalized;
                if (chaseBl != null) { chaseBl.position = fp; chaseBl.rotation = Quaternion.LookRotation(fp - Cam.transform.position); }
                if (chaseLight != null) chaseLight.intensity = 9f + 3f * Mathf.PerlinNoise(Time.time * 6f, 0f);
                if (Time.time - lastRupture > 0.18f && Ruptures != null) { lastRupture = Time.time; Ruptures.transform.position = fp + fdir * 2f; Ruptures.Emit(45); }
                if (Time.time - lastDebris > 0.5f) { lastDebris = Time.time; ThrowDebris(fp + fdir * 3f + Vector3.up * 3f, 9f, 2); AudioKit.Play("europa_rupture", fp, 0.85f, 0.1f, AudioKit.Bus.Sfx, 80f); }
                float gap = me - front; minGap = Mathf.Min(minGap, gap); maxGap = Mathf.Max(maxGap, gap);
                // the supports fall in ahead of her, lit by the blast (she weaves past each one on its open side)
                for (int i = 0; EscapeSupports != null && i < EscapeSupports.Length; i++)
                    if (!fell[i] && EscapeSupports[i] != null && Vector3.Distance(Bike.transform.position, EuropaLayout.EscapeSupports[i]) < 48f) { fell[i] = true; StartCoroutine(SupportFalls(EscapeSupports[i])); }
                // the chase framing by where she is along the tunnel (short cuts; the blast behind her is the show - she is not steering)
                string want = me < 30f || (me > total * 0.72f && me < total * 0.8f) ? "front" : me > total * 0.42f && me < total * 0.56f ? "side" : "chase";
                {
                    var b = Bike.transform; Vector3 cp, lk; float fov;
                    if (want == "front") { cp = b.position + b.forward * 6f + Vector3.up * 0.8f + b.right * 1.0f; lk = b.position + Vector3.up * 0.8f - b.forward * 8f; fov = 60f; }
                    else if (want == "side")
                    {
                        var r1 = EuropaLayout.SwimClamp(b.position + b.right * 2.8f + Vector3.up * 1.0f - b.forward * 1.5f, 1.3f);
                        var r2 = EuropaLayout.SwimClamp(b.position - b.right * 2.8f + Vector3.up * 1.0f - b.forward * 1.5f, 1.3f);
                        cp = (r1 - b.position).magnitude >= (r2 - b.position).magnitude ? r1 : r2; lk = b.position + b.forward * 3f + Vector3.up * 0.5f; fov = 62f;
                        if ((cp - b.position).magnitude < 2.2f) { cp = b.position - b.forward * 6.5f + Vector3.up * 1.8f; lk = b.position + b.forward * 6f + Vector3.up * 0.5f; fov = 60f; }
                    }
                    else { cp = b.position - b.forward * 6.5f + Vector3.up * 1.8f; lk = b.position + b.forward * 6f + Vector3.up * 0.5f; fov = 60f; }
                    cp = EuropaLayout.SwimClamp(cp, 1.3f);
                    Cam.Shot(cp, lk, frame != want ? 0.01f : 0.12f, frame != want, fov);
                }
                if (frame != want) { Log($"escape (QF13 14): cut to the {want} framing at {me:0} m (blast {gap:0} m behind her; auto-driven)"); StartCoroutine(Shot($"qf13_14d_chase_{want}_{me:000}m")); }
                frame = want;
                if (Shots && Time.time > _seqAt) { _seqAt = Time.time + 0.4f; StartCoroutine(Shot($"qf13_14s_{_seqN++:00}_chase_{want}")); }
                frames++; if (chaseBl != null) { var vp = Cam.GetComponent<Camera>().WorldToViewportPoint(chaseBl.position); if (vp.z > 0f && vp.x > -0.2f && vp.x < 1.2f && vp.y > -0.2f && vp.y < 1.2f) inFrame++; }
                if (!saidJunction && Vector3.Distance(Bike.transform.position, EuropaLayout.EscapeJunction) < 22f) { saidJunction = true; StartCoroutine(Say("EUR_12", 5, 6)); }   // Left at the junction / I see it.
                if (!saidNext && me > total * 0.45f) { saidNext = true; StartCoroutine(Say("EUR_12", 7, 8)); }                                                         // The next opening- / I see it!
                if (!saidNarrow && Vector3.Distance(Bike.transform.position, EuropaLayout.EscapeNarrow) < 14f) { saidNarrow = true; if (EscapeCollapse != null) StartCoroutine(Narrowing()); }
                if (!lowShot && Vector3.Distance(Bike.transform.position, EuropaLayout.EscapeNarrow) < 4f) { lowShot = true; StartCoroutine(Shot("e25_low_tracking_bike_forks")); }
                if (!saidKeep && me > total * 0.8f) { saidKeep = true; StartCoroutine(Say("EUR_12", 9, 9)); }                                                         // Keep going.
                if (Shots && !_escShot && me > total * 0.25f) { _escShot = true; StartCoroutine(Shot("e25b_escape_ruptures_behind_her")); }
                yield return null;
            }
            Bike.Rails = false;
            HideGuide();
            Log($"escape (QF13 14): try {tries}, auto-driven: blast {minGap:0}..{maxGap:0} m behind her; the blast (or its light) in the frame in {inFrame} of {frames} frames; out at {Bike.transform.position} in {Time.time - t0:0.0} s");
            // QF13 (14): the money shot - she bursts out of the tunnel mouth a split second ahead of the blast; the fireball
            // erupts out of the opening behind her (slow motion for a moment), the pressure wave catches and spins the bike,
            // she wrestles it back under control - the player sees her recover; then the entrance collapses and it goes quiet
            {
                var bl = EscapeBlast; Light bLight = bl != null ? bl.GetComponentInChildren<Light>(true) : null;
                var mouth = EuropaLayout.EscapeMouth; var outDir = (EuropaLayout.OpenWaterStop - mouth).normalized;
                var wide = mouth + outDir * 28f + Vector3.Cross(Vector3.up, outDir) * 3f + Vector3.up * 1.5f;     // in the open water, looking straight back into the mouth: she bursts out toward the camera, the fireball behind her
                Shoot(wide, mouth, 50f, 0.01f);
                float ts0 = Time.timeScale;
                if (bl != null) { bl.gameObject.SetActive(true); bl.position = mouth - outDir * 6f; bl.localScale = Vector3.one; }
                AudioKit.Play("europa_demolition", mouth, 1f, 0f, AudioKit.Bus.Sfx, 300f);
                bool s1 = false, s2 = false, shoved = false;
                for (float t = 0f; t < 2.4f; t += Time.unscaledDeltaTime)
                {
                    Time.timeScale = ts0 * (t < 0.3f ? 1f : t < 1.5f ? 0.3f : Mathf.Lerp(0.3f, 1f, (t - 1.5f) / 0.9f));
                    float u = Mathf.Clamp01((t - 0.15f) / 1.6f);
                    if (bl != null) { bl.position = mouth + outDir * Mathf.Lerp(-6f, 1f, u); bl.localScale = Vector3.one * Mathf.Lerp(1f, 1.6f, u); bl.rotation = Quaternion.LookRotation(bl.position - Cam.transform.position); }
                    if (bLight != null) bLight.intensity = Mathf.Lerp(14f, 4f, u);
                    if (Ruptures != null && Mathf.Repeat(t, 0.1f) < Time.unscaledDeltaTime) { Ruptures.transform.position = mouth + outDir * 4f * u; Ruptures.Emit(70); }
                    if (!shoved && t > 0.45f) { shoved = true; AudioKit.Play("europa_pressure_wave", null, 1f); Bike.Shove(outDir * 9f + Vector3.up * 2f, 260f); CameraShake.Quake(1.4f, 1f); ThrowDebris(mouth, 14f, 10); }
                    if (!s1 && t > 0.7f) { s1 = true; StartCoroutine(Shot("qf13_14e_burst_out_fireball_behind_her")); }
                    if (Shots && Time.unscaledTime > _seqAt) { _seqAt = Time.unscaledTime + 0.3f; StartCoroutine(Shot($"qf13_14s_{_seqN++:00}_burst_out")); }
                    if (!s2 && t > 1.4f) { s2 = true; StartCoroutine(Shot("e26_the_pressure_wave")); }
                    yield return null;
                }
                Time.timeScale = ts0;
                if (bl != null) bl.gameObject.SetActive(false);
                if (EscapeCollapse != null) EscapeCollapse.gameObject.SetActive(true);
                // she wrestles it back under control - stay on her until she has
                var b = Bike.transform; Shoot(EuropaLayout.SwimClamp(b.position + outDir * 7f + Vector3.Cross(Vector3.up, outDir) * 3f + Vector3.up * 1.2f, 1.5f), b.position + Vector3.up * 0.8f, 50f, 0.6f);
                yield return Wait(1.4f);
                yield return Shot("e27_she_recovers");
                FollowCamera();
            }
            Log($"escape ride: out in open water after {tries} try/tries ({Crashes} crash(es) in total) - the pressure wave, she recovers");
        }
        bool _escShot; float _seqAt; int _seqN;
        Vector3[] SafeLine()
        {
            // the guide light's (and the autopilot's) line: the tunnel's centre, and past each support through the OPEN side of its
            // diagonal beam. QF32 (2): rc4's side-step was 3.2 m sideways in the horizontal - for the third support that point sat ~1.6 m
            // off the beam itself and the next centre point pulled the line back across it (the bot, which steers at the light, hit it
            // every try). Now: the beam's own direction (as built: c + (-5, 4, 1) -> c + (4, -4.5, -1)) x the tunnel's direction = the
            // way across that is clear of the beam; three points (before / beside / after) 3.6 m off its axis, the lower side
            // preferred (a falling support comes from above), the side the tunnel has room for; centre points within 9 m dropped.
            var l = new List<Vector3>();
            var pts = EuropaLayout.Escape;
            foreach (var p in pts) { bool near = false; foreach (var s in EuropaLayout.EscapeSupports) if (Vector3.Distance(p, s) < 9f) near = true; if (!near) l.Add(p); }
            foreach (var s in EuropaLayout.EscapeSupports)
            {
                // the tunnel's direction at the support
                int bi = 1; float bd = float.MaxValue;
                for (int i = 1; i < pts.Length; i++) { var ab = pts[i] - pts[i - 1]; float u = Mathf.Clamp01(Vector3.Dot(s - pts[i - 1], ab) / ab.sqrMagnitude); float d = (pts[i - 1] + ab * u - s).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
                var along = (pts[bi] - pts[bi - 1]).normalized;
                var beam = (new Vector3(4f, -4.5f, -1f) - new Vector3(-5f, 4f, 1f)).normalized;
                var n = Vector3.Cross(beam, along).normalized; if (n.y > 0f) n = -n;            // the lower open side first
                Vector3 Pick(Vector3 dir) => s + dir * EscapeClear;
                var lo = Pick(n); var hi = Pick(-n);
                float loMove = (EuropaLayout.SwimClamp(lo, 1.3f) - lo).magnitude, hiMove = (EuropaLayout.SwimClamp(hi, 1.3f) - hi).magnitude;
                var side = loMove <= hiMove + 0.3f ? n : -n;
                foreach (float k in new[] { -7f, 0f, 7f }) l.Add(EuropaLayout.SwimClamp(Pick(side) + along * k, 1.3f));
            }
            l.Sort((a, b) => b.z.CompareTo(a.z));
            return l.ToArray();
        }
        const float EscapeClear = 3.6f;
        /// <summary>QF32 (2): the nearest the guide line comes to each support's beam (axis distance minus its 0.55 m radius) - logged.</summary>
        void LogEscapeLine(Vector3[] line)
        {
            var beam = (new Vector3(4f, -4.5f, -1f) - new Vector3(-5f, 4f, 1f));
            for (int k = 0; k < EuropaLayout.EscapeSupports.Length; k++)
            {
                var c = EuropaLayout.EscapeSupports[k]; var a = c + new Vector3(-5f, 4f, 1f); float worst = float.MaxValue;
                for (int i = 1; i < line.Length; i++)
                    for (int j = 0; j <= 20; j++)
                    {
                        var p = Vector3.Lerp(line[i - 1], line[i], j / 20f);
                        float u = Mathf.Clamp01(Vector3.Dot(p - a, beam) / beam.sqrMagnitude);
                        worst = Mathf.Min(worst, (a + beam * u - p).magnitude - 0.55f);
                    }
                Log($"ESCAPE GUIDE (QF32 2): support {k} at {c} - the guide line passes {worst:0.00} m clear of its beam (rc4: through it); it falls when she is 48 m away (0.75 s), landed before she reaches it");
            }
        }
        /// <summary>QF13 (14): a broken support drops into the tunnel ahead of her (from the ceiling, tumbling), dust.</summary>
        IEnumerator SupportFalls(Transform s)
        {
            var p1 = s.position; var r1 = s.rotation; var p0 = p1 + Vector3.up * 7f; var r0 = r1 * Quaternion.Euler(0f, 0f, 35f);
            s.gameObject.SetActive(true);
            AudioKit.Play("europa_rupture", p1, 0.9f, 0.1f, AudioKit.Bus.Sfx, 80f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f) { float u = t * t; s.SetPositionAndRotation(Vector3.Lerp(p0, p1, u), Quaternion.Slerp(r0, r1, u)); yield return null; }
            s.SetPositionAndRotation(p1, r1);
            if (Ruptures != null) { Ruptures.transform.position = p1; Ruptures.Emit(40); }
        }

        IEnumerator Narrowing()
        {
            // a collapsing section narrows the route (a slab tilting in from the wall)
            var t = EscapeCollapse; if (t == null) yield break;
            yield break;
        }

        IEnumerator AfterTheNoise()
        {
            // she brings the bike to a stop in clear water; her breathing inside the helmet
            Objective(null);
            if (Auto) yield return AutoSwimOnce(EuropaLayout.OpenWaterStop);
            yield return StopBike(2.5f);
            yield return Cutscene(true);
            Shoot(Bike.transform.position + Bike.transform.forward * 4f + Bike.transform.right * 2f + Vector3.up * 1.2f, Bike.transform.position + Vector3.up * 1.2f, 46f, 0.01f);
            AudioKit.Play("europa_bubbles", P7 + Vector3.up * 1.6f, 0.5f);
            yield return Say("EUR_13", 1, 7);
            // close-up: her eyes through the helmet; her gaze softens
            var hd = Seven.Bone(HumanBodyBones.Head);
            if (hd != null) Shoot(hd.position + Bike.transform.forward * 0.55f + Bike.transform.right * 1.05f + Vector3.up * 0.22f, hd.position + Vector3.up * 0.03f, 34f, 0.01f);   // QF46: from the side - straight ahead the bike's fairing hid her face
            yield return Wait(0.6f);
            yield return Shot("e28_her_eyes_through_the_helmet");
            yield return Say("EUR_13", 8, 8);
            // before she answers: a Cetacean call travels through the water; another answers
            AudioKit.Play("europa_call_deep", EuropaLayout.OpenWaterStop + new Vector3(-80f, -10f, -60f), 0.9f, 0f, AudioKit.Bus.Sfx, 500f);
            // QF63 (QF62 EUR_13_09): "Listen." right after the first call, before the answer (it came after both calls had ended)
            yield return Wait(1.4f);
            float tl = Time.time;
            yield return Say("EUR_13", 9, 9);                    // Listen.
            yield return Wait(Mathf.Max(0.3f, 1.4f - (Time.time - tl)));
            AudioKit.Play("europa_call_answer", EuropaLayout.OpenWaterStop + new Vector3(90f, 0f, 40f), 0.8f, 0f, AudioKit.Bus.Sfx, 500f);
            {
                // QF45 (8): the wide shot's camera stays in the water she can swim in, with a clear line to her
                var bp = Bike.transform.position; var off = new Vector3(-30f, 10f, 30f);
                foreach (var o in new[] { new Vector3(-30f, 10f, 30f), new Vector3(30f, 10f, 30f), new Vector3(-30f, 6f, -30f), new Vector3(30f, 6f, -30f), new Vector3(-20f, 6f, 20f), new Vector3(20f, 6f, 20f), new Vector3(-14f, 4f, -14f), new Vector3(14f, 4f, -14f), new Vector3(-7f, 2.5f, 7f), new Vector3(5f, 1.8f, 4f) })
                    if (CameraVolume(bp + o) && ChapterCamera.ClearLine(bp + o, bp + Vector3.up * 1.2f)) { off = o; break; }
                Shoot(bp + off, bp + new Vector3(-off.x / 3f, -4f, -off.z), 60f, 2.5f);
            }
            yield return Wait(2.2f);
            yield return Shot("e29_wide_the_ocean_calls");
            yield return Wait(2.0f);                             // hold the moment (QF63: the calls carry; "Listen." came before the answer)
            MusicSystem.Play("europa_underwater", 4f);
            Complete("EUR_13");
            yield return EscapeHandBack();
        }
        /// <summary>QF38 (4): control comes back after the auto-driven escape - the bike turned (eased) to face the way on (the route
        /// to the temple), the riding camera snapped behind her looking forward, the way ahead checked clear; logged.</summary>
        IEnumerator EscapeHandBack()
        {
            var on = EuropaLayout.ToTemple[0]; var to = Flat(on - Bike.transform.position);
            if (to.sqrMagnitude > 1f)
            {
                float y0 = Bike.transform.eulerAngles.y, y1 = Quaternion.LookRotation(to).eulerAngles.y;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { Bike.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y0, y1, Mathf.SmoothStep(0f, 1f, t)), 0f); yield return null; }
                Bike.transform.rotation = Quaternion.Euler(0f, y1, 0f);
            }
            StopAutoSwim(); Bike.Rails = false; Bike.ScriptDriven = Auto;
            yield return Cutscene(false);
            Cam.SnapBehind();
            yield return null;
            var c = Bike.transform.position + Vector3.up * 0.6f; var f = Bike.transform.forward;
            bool blocked = RideProbe.Cast(c, HoverBike.BodyRadius, f, 25f, HoverBike.IgnoreRoots, null, out float free);
            float heading = Vector3.Angle(Flat(f), Flat(on - Bike.transform.position)), camOff = Vector3.Angle(Flat(Cam.transform.forward), Flat(f));
            Log($"ESCAPE AUTODRIVE (QF38 4): control back at {Bike.transform.position} - facing the way on {heading:0} deg off the route's heading (must be < 15), the camera {camOff:0} deg off her heading (behind her, looking forward; must be < 25), the way ahead {(blocked ? $"blocked at {free:0.0} m" : "clear for 25 m")}");
        }
        IEnumerator AutoSwimOnce(Vector3 p) { yield return AutoSwim(new[] { p }, 4f); }

        /// <summary>QF38 (3): she rode through the temple's entrance (not placed there by a skip).</summary>
        public bool TemplePassed { get; private set; }
        public bool TempleRouteSkipped { get; private set; }
        /// <summary>QF38 (3): watch the bike cross the temple's wall ring inside the entrance's gap (logged with the time), and take a
        /// gated frame from the player's own camera as she reaches the entrance (the doorway as its subject).</summary>
        IEnumerator TempleEntranceWatch()
        {
            float t0 = Time.time; bool shot = false; Vector3 last = Bike.transform.position;
            float WallR(Vector3 p) => Flat(p - EuropaLayout.TempleCentre).magnitude;
            while (!TemplePassed)
            {
                var p = Bike.transform.position;
                if (!shot && !_cut && Vector3.Distance(p, EuropaLayout.TempleDoor) < 22f && WallR(p) > 50f)
                {
                    shot = true;
                    ImageGate.ExpectPoint(EuropaLayout.TempleDoor, "the temple's lit entrance ahead", 0f, "qf38_europa_temple");
                    if (Cap != null && DemoBoot.CaptureDir != null) StartCoroutine(Cap.Shot("qf38_europa_temple_entrance_player_view"));
                    Log($"TEMPLE ENTRANCE (QF38 3): the player's view at the entrance - camera at {Cam.transform.position}, looking {Cam.transform.forward}, the doorway {Vector3.Distance(Cam.transform.position, EuropaLayout.TempleDoor):0} m ahead ({(Vector3.Angle(Cam.transform.forward, EuropaLayout.TempleDoor - Cam.transform.position)):0} deg off the view's centre)");
                }
                if (WallR(last) > 48.5f && WallR(p) <= 48.5f)
                {
                    float ang = Mathf.Atan2(p.z - EuropaLayout.TempleCentre.z, p.x - EuropaLayout.TempleCentre.x) * Mathf.Rad2Deg;
                    bool inGap = Mathf.Abs(Mathf.DeltaAngle(ang, EuropaLayout.TempleDoorDeg)) < EuropaLayout.TempleDoorHalf;
                    bool jumped = (p - last).magnitude > 6f;        // a skip's placement, not a ride
                    if (inGap && !jumped) { TemplePassed = true; Log($"TEMPLE ENTRANCE (QF38 3): passed at t={Time.time - t0:0.0} s after the route began - riding through the entrance at {p} ({Mathf.DeltaAngle(ang, EuropaLayout.TempleDoorDeg):0.0} deg from its centre)"); }
                    else Log($"TEMPLE ENTRANCE (QF38 3): crossed the wall ring {(jumped ? "by a placement (skip)" : $"outside the entrance ({Mathf.DeltaAngle(ang, EuropaLayout.TempleDoorDeg):0} deg off)")} at {p}");
                }
                last = p;
                yield return null;
            }
        }

        // ------------------------------------------------------------------------------------------ 14-15: the temple, the vision
        IEnumerator Temple()
        {
            Objective("Follow the keeper");
            if (Keeper != null) { Keeper.transform.position = EuropaLayout.OpenWaterStop + new Vector3(8f, 3f, -14f); Keeper.GlideTo(EuropaLayout.ToTemple[2] + new Vector3(6f, 6f, 0f), 5f); }
            // QF38 (3): the route goes through the temple's open entrance (the guide light waits in the doorway); watched + captured
            var templeWatch = StartCoroutine(TempleEntranceWatch());
            var route = new[] { EuropaLayout.ToTemple[0], EuropaLayout.TempleDoor, EuropaLayout.ToTemple[1], EuropaLayout.ToTemple[2] };
            int skips0 = Skips;
            yield return RideRoute(route, "the reopened route to the temple", 8f);
            if (Skips > skips0) { TempleRouteSkipped = true; Log($"TEMPLE ENTRANCE (QF38 3): SOFT-LOCK - the route into the temple needed a skip ({Skips - skips0}); she was at {Bike.transform.position}"); if (DemoBoot.CaptureDir != null && Cap != null) Cap.Soft++; }
            if (!TemplePassed) Log($"TEMPLE ENTRANCE (QF38 3): NOT passed riding (route ended at {Bike.transform.position}, skipped {TempleRouteSkipped})");
            if (templeWatch != null) StopCoroutine(templeWatch);
            yield return StopBike();
            yield return Cutscene(true);
            // the temple is built for its inhabitants: broad passages, enormous spaces
            Shoot(EuropaLayout.TempleCentre + new Vector3(-30f, 18f, 30f), EuropaLayout.TempleCentre + Vector3.up * 4f, 58f, 0.01f);
            if (Keeper != null) Keeper.TalkTo(HerEyes, HerEyes() + Vector3.back * 6f);
            yield return Wait(1.0f);
            yield return Shot("e30_wide_the_cetacean_temple");
            yield return StageKeeper(Vector3.back, true);
            yield return TalkWithKeeper("EUR_14", "qf45_02", (1, "keeper"), (2, "her"), (3, "keeper"), (4, "two"));   // We can hear the young again. / The workers are safe? / They are being welcomed. / Come. ...
            Complete("EUR_14");
            yield return Cutscene(false);
            // the keeper brings her to Europa's rune; the vision plays as she reaches it (no button)
            Objective("Go to the crystal");
            if (Keeper != null) Keeper.TalkTo(() => EuropaLayout.DaisRune + Vector3.up * 1.6f, EuropaLayout.KeeperRuneNose);      // QF45: to its place across the rune
            ShowGuide(EuropaLayout.RuneView);
            if (Auto) StartCoroutine(AutoSwim(new[] { EuropaLayout.RuneView }, 1.5f));
            yield return Until(() => Vector3.Distance(Bike.transform.position, EuropaLayout.RuneView) < 3f || Bike.transform.position.z < EuropaLayout.RuneView.z, "reach the rune", 60f, "The glowing icosahedron at the temple's heart", EuropaLayout.RuneView, () => PlaceRiding(EuropaLayout.RuneView));
            HideGuide(); StopAutoSwim();
            yield return StopBike(1f);
            yield return Cutscene(true);
            _runeHere = true;
            yield return RuneAndConversation();                  // QF45 (8 / 9)
            Complete("EUR_15");
            yield return Cutscene(false);
        }

        bool _runeHere;
        UnityEngine.Video.VideoPlayer _vp3; RenderTexture _vp3RT;
        IEnumerator Vision3Play()
        {
            // as the Venus vision: music suspended, the shimmer in and out; the video is nearly silent - the learning call carries it
            MusicSystem.Suspend(1.2f);
            AudioKit.Play("vision_whoosh", null, 0.9f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0.5f, 1.5f));
            yield return UI.Fade(1f, 0.9f, 1f);
            bool video = false;
            if (Vision3 != null && !DemoBoot.NoVideo)
            {
                var vgo = new GameObject("Vision3Video");
                _vp3 = vgo.AddComponent<UnityEngine.Video.VideoPlayer>();
                _vp3.playOnAwake = false; _vp3.isLooping = false; _vp3.clip = Vision3; _vp3.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                _vp3RT = new RenderTexture((int)Vision3.width, (int)Vision3.height, 0); _vp3.targetTexture = _vp3RT;
                _vp3.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; _vp3.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                _vp3.Prepare();
                for (float t = 0f; t < 3f && !_vp3.isPrepared; t += Time.deltaTime) yield return null;
                video = _vp3.isPrepared;
            }
            float aspect = Vision3 != null ? Vision3.width / (float)Mathf.Max(1u, Vision3.height) : 16f / 9f;
            AudioKit.Play("europa_call_learning", null, 0.9f);
            if (video)
            {
                Log($"vision 3: video {Vision3.name} ({Vision3.length:0.0}s) full-screen; the learning call carries it");
                _vp3.time = 0; _vp3.Play();
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(_vp3RT, aspect, t / 0.7f); yield return null; }
                UI.SetVideo(_vp3RT, aspect, 1f);
                bool shot = false; float len = (float)Vision3.length;
                for (float vt0 = Time.time; Time.time - vt0 < len - 0.12f && (_vp3.isPlaying || Time.time - vt0 < 1f);)
                {
                    if (!shot && Time.time - vt0 > 5f) { shot = true; yield return Shot("e31b_vision_video_frame"); }
                    if (Time.time - vt0 > 0.8f && SkipButton()) break;
                    yield return null;
                }
                _vp3.Pause();
            }
            else
            {
                var still = Resources.Load<Texture2D>("Europa/vision_03_still");
                Log($"vision 3: VIDEO NOT AVAILABLE - still fallback {(still != null ? "shown" : "missing")}");
                if (still != null) for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(still, still.width / (float)still.height, t / 0.7f); yield return null; }
                for (float t = 0f; t < 8f && !(t > 0.8f && SkipButton()); t += Time.deltaTime) yield return null;
                yield return Shot("e31b_vision_still_fallback");
            }
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0f, 1.0f, true));
            yield return VideoHandoff.Cover("vision 3 (Europa)", UI, 1f, 0.35f);      // QF46 (15): the white stays up; VisionTouch.Back places the return shot under it, then lifts it
            if (_vp3 != null) { _vp3.Stop(); Destroy(_vp3.gameObject); }
            MusicSystem.Resume(3.5f);
        }

        // ------------------------------------------------------------------------------------------ 16: home - the bike recovered in the beam
        IEnumerator Home()
        {
            RuneTake.Exit("Europa", EuropaState.RecordAwarded, _runeHere, Rune);       // QF45 (9)
            Objective("Return to the saucer");
            if (!Bike.Riding) { Bike.Place(EuropaLayout.Home[0], 40f); Bike.Mount(); FollowCamera(); }
            // a short ride toward the way home, then the cut to the shelf (the keeper's people show her the short way up)
            ShowGuide(EuropaLayout.Home[0]);
            if (Auto) StartCoroutine(AutoSwim(new[] { EuropaLayout.Home[0] }, 8f));
            yield return Until(() => Vector3.Distance(Bike.transform.position, EuropaLayout.Home[0]) < 14f || Bike.transform.position.x > EuropaLayout.Home[0].x, "the way home", 90f, "Follow the light: the keeper's people show you the way up", EuropaLayout.Home[0], () => PlaceRiding(EuropaLayout.Home[0]));
            HideGuide(); StopAutoSwim();
            yield return Cutscene(true);
            yield return UI.Fade(1f, 1.0f);
            yield return RideOutOfTheWater();                    // QF45 (9): out of the water, over the ice, below the saucer
            var land = EuropaLayout.SaucerAt;
            // QF13 (5): the bike rises back into the bike hold, which closes seamlessly; the beam is only for her
            yield return HoldBikeIn();
            Shoot(land + new Vector3(8.5f, 1.9f, 6.5f), land + new Vector3(0.3f, 2.0f, 0f), 50f, 0.01f);
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            // she boards through the beam - no ramp
            yield return WalkSeven(EuropaLayout.SevenDown, 6f);
            Seven.Lock(true); Seven.BeginFloat();
            bool s = false;
            if (SaucerBeam != null) yield return SaucerBeam.Rise(Seven.transform, 3.8f, 40f, t => { if (!s && t > 0.45f) { s = true; StartCoroutine(Shot("e34_she_boards_in_the_beam")); } });
            if (SaucerBeam != null) yield return SaucerBeam.Open(false);
            yield return UI.Fade(1f, 1.0f);
            ChapterDone = true;
            Log("Europa (sections 2-16 in the Europa scene) done - aboard for the reunion and the debrief");
            EuropaState.HomeAboard = true; Chapter1State.Aboard = true;
            SceneManager.LoadScene("Saucer");
        }
    }

    static class ListExt { public static T LastOrDefault<T>(this List<T> l, T d) => l.Count > 0 ? l[l.Count - 1] : d; }
}
