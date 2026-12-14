using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = Seven.MarsLayout;

namespace Seven
{
    /// <summary>Round 15 — Mars, sections 7-11: Viper's intervention (a positioning-and-timing encounter, not Venus's creature
    /// fight), the temple, the vision, the route that stops, the ride back.</summary>
    public partial class MarsDirector
    {
        // ------------------------------------------------------------------------------------------ 7: Viper's intervention
        /// <summary>QF17 (1): the plaza is one open arena; the old lanes' barriers, moving section and fallen walkway are gone
        /// (done = after the fight: the pylons dark, his platform sunk).</summary>
        void SetEncounter(bool done)
        {
            SetZone("Arena", true);
            foreach (var z in new[] { "GateWC", "GateCE", "CentreBarrier", "SlideGate", "FallenWalkZ" }) SetZone(z, true);
            foreach (var g in new[] { BarrierWC, BarrierCE, BarrierCentre }) if (g != null) g.SetActive(false);
            if (FallenWalk != null) FallenWalk.gameObject.SetActive(false);
            if (SlideBlock != null) SlideBlock.gameObject.SetActive(false);
            if (Dais != null) Dais.position = ViperFight.DaisAt + Vector3.down * ViperFight.DaisTop;
            if (PylonObjs != null) { foreach (var po in PylonObjs) if (po != null) { if (done) po.Collapse(true); else po.Arm(false); } }
            else if (Pylons != null) { foreach (var pr in Pylons) Glow(pr, done ? 0f : 1.4f); }
        }
        public Transform Dais;
        ViperFight _viperFight;
        public BossFight BossNow => _viperFight != null && _viperFight.isActiveAndEnabled && !_viperFight.Over ? _viperFight : null;

        IEnumerator Encounter()
        {
            FreeBike = true;
            Objective("Cross the aligned bridge to the temple");
            if (Worker != null) Worker.Place(L.WestControl + new Vector3(-1.6f, 0f, 0f), Vector3.right);
            if (Caretaker != null) Caretaker.Place(L.EastControl + new Vector3(1.6f, 0f, 0f), Vector3.left);
            if (P7.y < -1f) yield return GuideWalk(new[] { L.PierGrille + Vector3.forward * 1.0f, new Vector3(-41.7f, 0f, 169.0f), new Vector3(-44.5f, 0f, 170.6f), L.PierWalkTop, new Vector3(-57f, 0f, 165f), new Vector3(-56f, 0f, 150f) }, "up from the pier (QF44 4: the old steps)");
            ShowGuide(L.ArenaEntry);
            if (Auto) { if (!Riding) { yield return WalkPath(new[] { new Vector3(-56f, 0f, 150f), L.SpanWestFoot, new Vector3(-24f, 0f, 150f), L.ArenaEntry }, 40f); } }
            yield return Until(() => P7.x > L.ArenaEntry.x - 5f && Flat(P7 - L.ArenaEntry).magnitude < 14f, "across the span to the temple approach", 90f, "Walk (or ride) east over the aligned span", L.ArenaEntry, () => { if (Riding) Bike.Dismount(true); Seven.Place(L.ArenaEntry, Vector3.right); });
            HideGuide();
            if (Riding) { yield return StopBike(1f); Bike.DismountTo(P7 + Vector3.right * 1.5f, Vector3.right); FollowCamera(); }
            FreeBike = false;
            yield return Cutscene(true);
            // WIDE - TEMPLE APPROACH: Viper moves to seize the restored crossing; he blocks her path
            if (Viper != null) { Viper.gameObject.SetActive(true); Viper.Place(L.ViperBlocks + Vector3.forward * 4f, Vector3.back); Viper.WalkTo(L.ViperBlocks + Vector3.back * 7f, 1.6f); }
            Shoot(L.IslandC + new Vector3(-26f, 9f, -18f), L.ViperBlocks + Vector3.up * 2f, 54f, 0.01f);
            // QF24 (18): the kingdoms' music carries the approach and the talk; Viper's track starts with the fight (BossFight.Begin)
            yield return Wait(2.6f);
            yield return Shot("m24_wide_temple_approach_viper_blocks_her");
            // QF17 (6): she walks up to him first (from 19 m apart the two-shot found no clear framing and showed a wall)
            { var vq = Viper != null ? Viper.transform.position : L.ViperBlocks; var near = vq + Flat(P7 - vq).normalized * 6.5f; Seven.Place(near, Flat(vq - near)); }
            var vp = Viper != null ? Viper.transform.position : L.ViperBlocks; var mid = (P7 + vp) * 0.5f; var side = Vector3.Cross(Vector3.up, Flat(vp - P7).normalized);
            Seven.transform.rotation = Quaternion.LookRotation(Flat(vp - P7)); if (Viper != null) Viper.Face(P7);
            TwoShot(mid, side, 9f, 2.4f, 1.8f, 46f, 0.6f);
            yield return Wait(0.6f);
            // QF18 (8): his lines on Viper himself, her replies over her shoulder
            StartCoroutine(FogThin(0.6f, 1.5f, 1f));
            ViperCloseUp(true);
            yield return Say("MAR_07", 1, 1);                    // Do you know what you've opened?
            OverHerShoulderUp(HeadOf(Viper));
            yield return Say("MAR_07", 2, 2);                    // A bridge.
            ViperCloseUp();
            yield return Say("MAR_07", 3, 3);                    // A way for them to come through.
            OverHerShoulderUp(HeadOf(Viper));
            yield return Say("MAR_07", 4, 4);                    // It goes both ways.
            ViperCloseUp();
            yield return Say("MAR_07", 5, 5);                    // That is what concerns me.
            yield return Shot("m25_it_goes_both_ways");
            // QF17 (1): he raises his platform out of the plaza and springs onto it; his machinery arms (the pylons light)
            if (Viper != null) { Viper.Stop(); Viper.Play("roar"); Viper.Flare = 1f; }
            AudioKit.Play("mars_defense_arm", L.IslandC, 1f, 0.02f, AudioKit.Bus.Sfx, 200f);
            AudioKit.Play("mars_platform_rise", ViperFight.DaisAt, 1f, 0f, AudioKit.Bus.Sfx, 120f);
            CameraShake.Quake(0.8f, 0.3f);
            Shoot(ViperFight.DaisAt + new Vector3(9f, 4.5f, -14f), ViperFight.DaisAt + Vector3.up * 2.4f, 50f, 0.5f);
            var from = Viper != null ? Viper.transform.position : ViperFight.DaisAt;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                if (Dais != null) Dais.position = ViperFight.DaisAt + Vector3.down * ViperFight.DaisTop * (1f - u);
                if (Viper != null && t > 0.35f) { float k = Mathf.Clamp01((t - 0.35f) / 0.4f); Viper.transform.position = Vector3.Lerp(from, ViperFight.DaisAt + Vector3.up * ViperFight.DaisTop * u, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f; }
                yield return null;
            }
            if (PylonObjs != null) { foreach (var po in PylonObjs) if (po != null) { po.FeedTo = ViperFight.DaisAt + Vector3.up * (ViperFight.DaisTop - 2.1f); po.Arm(true); } } else if (Pylons != null) foreach (var pr in Pylons) Glow(pr, 1.4f);
            foreach (var g in new[] { BarrierWC, BarrierCE, BarrierCentre }) if (g != null) g.SetActive(false);
            if (FallenWalk != null) FallenWalk.gameObject.SetActive(false);
            if (SlideBlock != null) SlideBlock.gameObject.SetActive(false);
            SetZone("Arena", true);
            yield return Wait(0.6f);
            yield return Shot("m26_viper_on_his_platform_the_machinery_arms");
            yield return ThreePylons();                            // QF48 (10): what they are and why
            yield return Gatehouse();                              // QF50 (17): the old gatehouse whose gate still drops - set up before it is used
            // the fight
            _viperFight = Viper.GetComponent<ViperFight>() ?? Viper.gameObject.AddComponent<ViperFight>();
            var deck = GameObject.Find("PlazaDeckW");
            var rockMat = deck != null && deck.GetComponent<Renderer>() != null ? deck.GetComponent<Renderer>().sharedMaterial : Markers.DarkGloss();
            _viperFight.Setup(Viper, Dais, Pylons, rockMat);
            _viperFight.PylonObjs = PylonObjs;
            _viperFight.PylonCount = n => UI.Hint($"Pylons {n} / {ViperFight.Required}", 2.5f);   // QF39 (2): the objective's counter updates itself (BossFight.Run)
            _viperFight.PlaceStart();
            // QF19: she starts in the middle of the plaza - each pylon is a run of ~12 m under his fire, never a step away
            if (Flat(P7 - ViperFight.HerStart).magnitude > 2f) Seven.Place(ViperFight.HerStart, Flat(ViperFight.DaisAt - ViperFight.HerStart));
            _viperFight.UI = UI; _viperFight.AutoPilot = Auto;
            _viperFight.Beat = ViperComesDown;
            _viperFight.PhaseObjective = null;                 // QF39 (2): the text + its counter from BossObjectives (one table, build-checked)
            yield return Cutscene(false);
            // QF23 (17): the controls box at the start of the fight is gone - small prompts at the moment instead (BossFight.Tip)
            _viperFight.Begin(BossFight.Load("viper"), Seven, Cam);
            StartCoroutine(FightPrompts(_viperFight));
            yield return _viperFight.Run(Objective);
            if (DemoBoot.BossIdle) yield break;
            _viperFight.End();
            yield return Shot("m28b_viper_pinned");
            yield return Subdue();
        }
        /// <summary>QF48 (10): nobody said why she has to shut the three pylons down. A quick pan over them, each humming, its beam running
        /// up to his platform, as Panther says what they do and why (MAR_07_P0 / P0b) - before she needs it.</summary>
        IEnumerator ThreePylons()
        {
            bool done = false; var dais = ViperFight.DaisAt + Vector3.up * 2.2f;
            IEnumerator Talk()
            {
                yield return DialogueFraming.Over("the three pylons and his platform (QF48 10)", SayIds("MAR_07_P0"));
                var f = Flat(ViperFight.DaisAt - P7).normalized; var hd = P7 + Vector3.up * 1.55f;
                Shoot(hd + f * 1.9f + Vector3.Cross(Vector3.up, f) * 0.7f + Vector3.up * 0.1f, hd - Vector3.up * 0.05f, 38f, 0.01f);
                yield return SayIds("MAR_07_P0b"); done = true;
            }
            bool panning = true;
            for (int i = 0; i < L.Pylons.Length; i++)
            {
                var head = L.Pylons[i] + Vector3.up * 2.4f; var away = Flat(L.Pylons[i] - ViperFight.DaisAt).normalized; var side = Vector3.Cross(Vector3.up, away);
                var cam = head + away * 6f + side * 3f + Vector3.up * 0.6f;
                foreach (var c in new[] { cam, head + away * 6f - side * 3f + Vector3.up * 0.6f, head + away * 4.5f + Vector3.up * 1.6f, head + side * 7f + Vector3.up * 1f, head - side * 7f + Vector3.up * 1f })
                    if (!RideProbe.Overlap(c, 0.35f, null, null, false) && ChapterCamera.ClearLine(c, head)) { cam = c; break; }
                Shoot(cam, Vector3.Lerp(head, dais, 0.35f), 52f, 0.01f);
                AudioKit.Play("mars_defense_arm", head, 0.5f, 0.05f, AudioKit.Bus.Sfx, 60f);
                if (i == 0) StartCoroutine(Talk());
                ImageGate.ExpectPoint(head, $"pylon {i + 1} and its beam to his platform", 0f, "qf48_10");
                yield return Wait(0.5f); if (panning) yield return Shot($"qf48_10_pylon_{i + 1}_feeds_his_platform");
                yield return Wait(1.2f);
                if (done) break;
            }
            for (float t = 0f; t < 14f && !done; t += Time.deltaTime) yield return null;
            Log("MAR_07 (QF48 10): the three pylons shown, their beams to his platform, as Panther explains them (MAR_07_P0 / P0b)");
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
        /// <summary>QF50 (17): before the fight the camera passes the old gatehouse at the plaza's east edge, its portcullis raised in its
        /// slot - Panther notes it (MAR_07_P1), so the containment at the end is no surprise.</summary>
        IEnumerator Gatehouse()
        {
            var gc = L.GateCell + Vector3.up * 1.7f; var front = new Vector3(L.GateX, 0f, L.GateCell.z);
            Shoot(front + new Vector3(-7.5f, 2.6f, -4.5f), gc + Vector3.up * 0.6f, 46f, 0.01f);
            ImageGate.ExpectPoint(gc, "the old gatehouse, its portcullis raised", 0f, "qf50_17a");
            yield return Wait(0.5f);
            yield return Shot("qf50_17a_the_old_gatehouse_before_the_fight");
            yield return DialogueFraming.Over("the old gatehouse (QF50 17)", SayIds("MAR_07_P1"));   // That old gatehouse - its gate still drops. If he ends up under it, it'll hold him. (QF63)
            Log("GATEHOUSE (QF50 17): shown before the fight, the gate raised in its slot; Panther: 'That old gatehouse. Its gate still drops.'");
        }
        /// <summary>QF55 (18, Dan: "Viper's entry into the gatehouse jail is awkward"). rc14 (QF50 17) floated his whole lying body
        /// 3.4 s in a slow arc from wherever the fight ended (a stiff float, his pose frozen), then slid him upright to the bars and back
        /// while a standing "dazed" clip played (a glide). Now one short physical beat, ~7 s: a wide with both in frame - her hand up, one
        /// strong telekinetic SHOVE - he is knocked down and skids / tumbles the last metres inside (the knock-down clip, his body turning
        /// as he slides, slowing on the stone); cut inside the bay, low, looking out through the bars as the portcullis slams; then from
        /// outside: he gets up (the get-up clip), walks to the bars (his walk at its speed), tests them once (a swipe + the rattle) and
        /// sinks back onto one knee. Nobody walks in or out of frame; contained and alive.</summary>
        IEnumerator IntoTheGatehouse()
        {
            bool af0 = ChapterCamera.AutoFollowOff; ChapterCamera.AutoFollowOff = true;   // this beat's shots are held on purpose (rc15 build 1: the auto-follow took the wide to chase his skid)
            var from = Viper != null ? Viper.transform.position : L.ViperBlocks; from.y = 0f;
            var to = L.GateCell; var mouth = new Vector3(L.GateX - 1.2f, 0f, Mathf.Clamp(from.z, L.GateZ0 + 1.2f, L.GateZ1 - 1.2f));
            var dir = Flat(to - from).normalized; var side = Vector3.Cross(Vector3.up, dir);
            var stand = from - dir * 3.4f; Seven.Place(stand, dir); Seven.Lock(true);
            float dist = Vector3.Distance(from, mouth) + Vector3.Distance(mouth, to);
            // the wide: both in frame, from the side, a little behind her
            var mid = (stand + to) * 0.5f;
            Shoot(mid + side * Mathf.Max(12f, dist * 1.1f) + Vector3.up * 3.8f - dir * 1f, mid + Vector3.up * 0.9f, 58f, 0.01f);
            ImageGate.Expect(Viper != null ? Viper.transform : null, "Viper shoved by her telekinesis toward the gatehouse", 0f, "qf55_18a");
            if (Viper != null) BossEndMove.Begin("viper (shoved into the gatehouse, QF55 18)", Viper.transform, 8f);
            Objective(null);
            Seven.Gesture(from + Vector3.up * 1.2f);
            AudioKit.Play("tk_gather", from, 0.7f, 0.05f, AudioKit.Bus.Sfx, 40f);
            yield return Wait(0.45f);                                              // the hand comes up, the glow gathers on him
            AudioKit.Play("tk_push", from, 1f, 0.05f, AudioKit.Bus.Sfx, 50f); CameraShake.Quake(0.25f, 0.2f);
            if (Viper != null) { Viper.Flare = 0f; Viper.Play("down", 0.25f); }
            float dur = Mathf.Clamp(dist / 6.5f, 1.2f, 2.3f), maxSpeed = 0f; var last = from; bool shot = false;   // QF55: peak ~2 x dist / dur, under ~14 m/s - never read as a jump (BOSS END MOVE) var last = from; bool shot = false;
            var r0 = Viper != null ? Viper.transform.rotation : Quaternion.identity; var r1 = Quaternion.LookRotation(Vector3.left);
            for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
            {
                float u = t < 0.12f ? 0.5f * t * t / 0.12f : 0.06f + (1f - 0.06f) * (1f - (1f - (t - 0.12f) / 0.88f) * (1f - (t - 0.12f) / 0.88f));   // a 0.12 ramp off her hand (no jump from standing), then slowing on the stone
                var p = (1 - u) * (1 - u) * from + 2f * (1 - u) * u * mouth + u * u * to;
                p.y = Mathf.Sin(Mathf.Clamp01(t * 3f) * Mathf.PI) * 0.35f;           // a short hop as the shove lands, then a skid
                if (Viper != null) { Viper.transform.position = p; Viper.transform.rotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0f, 1f, t)) * Quaternion.Euler(0f, 35f * Mathf.Sin(t * Mathf.PI), 0f); }
                if (Time.deltaTime > 0f) maxSpeed = Mathf.Max(maxSpeed, (p - last).magnitude / Time.deltaTime); last = p;
                if (!shot && t > 0.35f) { shot = true; yield return Shot("qf55_18a_the_shove"); }
                yield return null;
            }
            if (Viper != null) { Viper.transform.position = to; Viper.transform.rotation = r1; }
            AudioKit.Play("body_fall", to, 0.8f, 0.05f, AudioKit.Bus.Sfx, 40f);
            Seven.Release(); Seven.Lock(true);
            // the gate slams - low, from inside the bay behind him, looking out through the bars
            var front = new Vector3(L.GateX, 0f, L.GateCell.z); var gc = L.GateCell + Vector3.up * 1.2f;
            Shoot(new Vector3(20.75f, 1.15f, L.GateCell.z + 1.9f), new Vector3(L.GateX - 0.2f, 0.55f, L.GateCell.z - 0.8f), 56f, 0.01f);   // him on the floor in the foreground, the gate beyond
            ImageGate.ExpectPoint(new Vector3(L.GateX, 1.4f, L.GateCell.z), "the portcullis slamming, seen from inside the bay", 0f, "qf55_18b");
            yield return Wait(0.2f);
            AudioKit.Play("mars_portcullis", front + Vector3.up * 2f, 1f, 0.02f, AudioKit.Bus.Sfx, 60f);
            float g0 = ViperGate != null ? ViperGate.localPosition.y : 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { if (ViperGate != null) ViperGate.localPosition = Vector3.up * g0 * (1f - t * t); yield return null; }
            if (ViperGate != null) ViperGate.localPosition = Vector3.zero;
            CameraShake.Quake(0.6f, 0.25f);
            var lk = ViperGate != null ? ViperGate.parent.Find("ViperGate_Lock") : null;
            if (lk != null) { var l0 = lk.localPosition; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f) { lk.localPosition = l0 + Vector3.back * 0.45f * t; yield return null; } }
            yield return Shot("qf55_18b_the_gate_slams");
            // from outside, through the bars: he gets up, tests the bars once, sinks back (aimed at where he really is)
            { var vp0 = Viper != null ? Viper.transform.position : L.GateCell; Shoot(new Vector3(L.GateX - 4.2f, 1.6f, vp0.z - 1.6f), new Vector3(L.GateX + 1.2f, 1.0f, vp0.z), 40f, 0.01f); }
            ImageGate.Expect(Viper != null ? Viper.transform : null, "Viper behind the bars", 0f, "qf55_18c");
            if (Viper != null)
            {
                Viper.Play("dazed", 0.9f); yield return Wait(1.2f);   // he rises into his dazed stance (the YBot get_up clip lifted his body 5 m off the floor)
                var bars = new Vector3(L.GateX + 0.85f, 0f, Viper.transform.position.z);
                yield return Viper.WalkTo(bars, 1.2f, "idle");
                Viper.Play("swipe", 0.12f); yield return Wait(0.35f);
                AudioKit.Play("mars_restraint", bars + Vector3.up * 1.4f, 0.6f, 0.04f, AudioKit.Bus.Sfx, 30f);
                if (ViperGate != null) StartCoroutine(GateRattle());
                yield return Wait(0.6f);
                Viper.Play("dazed", 0.5f);   // (the borrowed kneel pose lifted his body 5 m off the floor)
            }
            yield return Wait(1.0f);
            if (Viper != null) { var smr = Viper.GetComponentInChildren<SkinnedMeshRenderer>(); Log($"VIPER IN THE BAY (QF55 18): root {Viper.transform.position:0.00}, body bounds centre {(smr != null ? smr.bounds.center.ToString("0.00") : "none")}, renderer {(smr != null && smr.enabled && smr.gameObject.activeInHierarchy ? "on" : "OFF")}"); }
            yield return Shot("qf55_18c_him_inside_contained");
            ChapterCamera.AutoFollowOff = af0;
            bool inside = Viper != null && Viper.transform.position.x > L.GateX + 0.3f && Viper.transform.position.x < 21f && Viper.transform.position.z > L.GateZ0 && Viper.transform.position.z < L.GateZ1;
            float open = ViperGate != null ? Mathf.Clamp01(ViperGate.localPosition.y / L.GateTop) : 1f;
            Log($"CONTAINMENT (QF50 17 / QF55 18): one telekinetic shove from {from:0.0} ({dist:0.0} m, {dur:0.0} s skid, top speed {maxSpeed:0.0} m/s - on screen, never a jump) into the gatehouse; the portcullis slammed from inside the bay and locked: open share {open:0.00} (must be 0); him inside {(inside ? "yes" : "NO")}; he got up, tested the bars once, knelt - alive");
        }
        IEnumerator GateRattle() { var p = ViperGate.localPosition; for (int i = 0; i < 6; i++) { ViperGate.localPosition = p + Vector3.right * (i % 2 == 0 ? 0.03f : -0.03f); yield return Wait(0.05f); } ViperGate.localPosition = p; }
        IEnumerator ViperComesDown()
        {
            // a short beat from the side: the platform sinks, he drops onto the plaza
            Shoot(ViperFight.DaisAt + new Vector3(-12f, 3.5f, -9f), ViperFight.DaisAt + Vector3.up * 1.6f, 48f, 0.4f);
            yield return Wait(0.8f);
            yield return Shot("m27_his_platform_sinks_he_comes_down");
            yield return Wait(1.6f);
            FollowCamera();
        }

        IEnumerator Subdue()
        {
            yield return Cutscene(true);
            var vp = Viper != null ? Viper.transform.position : L.ViperBlocks;
            { var back = Flat(P7 - vp); if (back.sqrMagnitude < 0.01f) back = Vector3.back; if (back.magnitude < 2f || back.magnitude > 4f) Seven.Place(vp + back.normalized * 2.8f, -back); }
            Seven.transform.rotation = Quaternion.LookRotation(Flat(vp - P7));
            TwoShot((P7 + vp) * 0.5f, Vector3.Cross(Vector3.up, Flat(vp - P7).normalized), 3.6f, 1.5f, 1.4f, 44f, 0.01f);
            if (Viper != null) Viper.Play("down", 0.3f);                 // pinned - alive, contained where he lies
            Seven.SetEnergyPoint(2.2f, 0.4f);
            yield return Wait(0.9f);
            // QF50 (17): contained in something real, set up before the fight and closed on camera. Before, three small glowing rings
            // (0.75 m across, smaller than he is) were switched on round him where he lay - nothing moved them there, nothing closed.
            // Her telekinesis lifts the dazed Viper (his body moved by something on screen - BOSS END MOVE) into the old gatehouse; the
            // portcullis drops, the lock engages.
            yield return IntoTheGatehouse();
            vp = Viper != null ? Viper.transform.position : L.GateCell;
            Seven.SetEnergyPoint(1f, 1f);
            yield return Shot("m29_viper_subdued_and_contained");
            Log("Viper subdued and contained (alive - left secured for local custody)");
            MusicSystem.Play("mars_kingdoms", 4f);
            // LEVEL TWO-SHOT - after the fight; the worker and the caretaker approach from opposite sides
            // QF50 (17): the two sides come to see him caught, together, in front of the gate
            var gfront = new Vector3(L.GateX - 3.2f, 0f, L.GateCell.z);
            if (Worker != null) { Worker.Place(new Vector3(-12f, 0f, 150f), Vector3.right); Worker.WalkTo(gfront + new Vector3(-1.2f, 0f, -2.4f), 1.3f); }
            if (Caretaker != null) { Caretaker.Place(new Vector3(18f, 0f, 160f), Vector3.back); Caretaker.WalkTo(gfront + new Vector3(-1.2f, 0f, 2.4f), 1.3f); }
            var mid = (P7 + vp) * 0.5f; var side = Vector3.Cross(Vector3.up, Flat(vp - P7).normalized);
            TwoShot(mid, side, 3.4f, 1.1f, 1.1f, 42f, 0.5f);
            yield return Say("MAR_07", 6, 6);                    // They'll turn on each other again.
            // 7 looks toward the worker and the caretaker approaching from opposite sides
            Shoot(P7 - Flat(vp - P7).normalized * 2.4f + Vector3.up * 1.7f + side * 0.6f, vp + Vector3.back * 4f + Vector3.up * 1.2f, 50f, 0.5f);
            yield return Wait(1.2f);
            yield return Shot("m30_the_worker_and_the_caretaker_from_opposite_sides");
            TwoShot(mid, side, 3.4f, 1.1f, 1.1f, 42f, 0.5f);
            yield return SayIds("MAR_07_06b");                   // QF50 (16): You're not from either side. You just profit while they stay apart.
            yield return Say("MAR_07", 7, 7);                    // That's their choice. You don't get to make it for them.
            Complete("MAR_07");
            SetEncounter(true);
            if (Viper != null) Viper.Play("dazed");
            yield return Cutscene(false);
            yield return CellTest();                              // QF75 (2), check runs only
            if (DemoBoot.BossCheck && DemoBoot.CaptureDir != null) Cap.Finish("boss check (QF17): Viper's fight done - " + (_viperFight != null ? _viperFight.Summary() : ""));
        }

        // ------------------------------------------------------------------------------------------ 8-10: the temple, the vision, the leads
        IEnumerator Temple()
        {
            SetZone("TempleHall", true);
            if (Viper != null && !Viper.gameObject.activeSelf) { Viper.gameObject.SetActive(true); Viper.Place(L.ViperBlocks + new Vector3(4f, 0f, -1f), Vector3.back); Viper.Play("dazed"); }
            if (Viper != null) { Viper.Place(L.GateCell, Vector3.left); Viper.Play("dazed"); }      // QF50 (17): in the gatehouse
            if (ViperGate != null) ViperGate.localPosition = Vector3.zero;
            yield return Cutscene(true);
            yield return UI.Fade(1f, 0.6f);
            // the worker and the caretaker enter with 7
            // QF23 (9): a cut, not a long walk in - they are already inside, by the markings
            if (Worker != null) { Worker.Stop(); Worker.Place(L.RuneView + new Vector3(-2.4f, 0f, 1.5f), Vector3.forward); }
            if (Caretaker != null) { Caretaker.Stop(); Caretaker.Place(L.RuneView + new Vector3(2.4f, 0f, 1.5f), Vector3.forward); }
            Seven.Place(L.RuneView + new Vector3(0f, 0f, -1.4f), Vector3.forward); Seven.Lock(true);
            Shoot(L.TempleDoor + new Vector3(0f, 2.2f, -3f), L.SymbolWall, 52f, 0.01f);
            yield return UI.Fade(0f, 0.8f);                    // QF45 (7): everyone is in place BEFORE the picture comes up (they jumped 11 m after it)
            Log("WALK CUT (QF23 9): MAR_08 - the walk into the temple is a cut");
            Seven.Lock(true);
            yield return Shot("m31_inside_the_temple_markings_of_both_kingdoms");
            // QF44 (8): two DIFFERENT symbols - the worker walks to one (his kingdom's) and points, it lights on "That's ours."; the
            // caretaker turns to the other side of the design and points at a different one, it lights on "And that one is ours.";
            // on 7's "They're part of the same design." the camera pulls back and the lines between them light, joining them
            Glow(SymbolW, 0.15f); Glow(SymbolE, 0.15f); Glow(SymbolJoin, 0f);
            Shoot(L.SymbolWall + new Vector3(0f, -0.2f, -6.4f), L.SymbolWall, 50f, 0.01f);
            yield return Wait(0.6f);
            ImageGate.ExpectPoint(L.SymbolWall, "the two kingdoms' symbols on the wall", 0f, "m32_");
            yield return Shot("m32_insert_the_symbols_together");
            var mW = L.SymbolWall + Vector3.left * L.SymbolApart; var mE = L.SymbolWall + Vector3.right * L.SymbolApart;
            var standW = new Vector3(mW.x - 0.4f, 0f, L.SymbolWall.z - 2.2f); var standE = new Vector3(mE.x + 0.4f, 0f, L.SymbolWall.z - 2.2f);
            if (Worker != null) { Worker.Place(standW + Vector3.back * 2.6f, Vector3.forward); Worker.WalkTo(standW, 1.4f); }
            Shoot(standW + new Vector3(2.4f, 1.5f, -3.4f), (mW + standW + Vector3.up * 1.5f) * 0.5f, 46f, 0.01f);
            for (float t = 0f; t < 2.2f && Worker != null && Flat(Worker.transform.position - standW).magnitude > 0.15f; t += Time.deltaTime) yield return null;
            if (Worker != null) { Worker.Stop(); Worker.Face(mW); Worker.Play("point"); }
            StartCoroutine(GlowUp(SymbolW, 1.4f, 0.6f));
            yield return Say("MAR_08", 1, 1);                    // That's ours.
            yield return Shot("qf44_08a_his_symbol_lit");
            if (Worker != null) Worker.Play("idle");
            if (Caretaker != null) { Caretaker.Place(standE + Vector3.back * 1.2f, Vector3.left); Caretaker.Face(mE); }
            Shoot(standE + new Vector3(-2.4f, 1.5f, -3.4f), (mE + standE + Vector3.up * 1.5f) * 0.5f, 46f, 0.01f);
            if (Caretaker != null) { Caretaker.WalkTo(standE, 1.2f); for (float t = 0f; t < 1.4f && Flat(Caretaker.transform.position - standE).magnitude > 0.15f; t += Time.deltaTime) yield return null; Caretaker.Stop(); Caretaker.Face(mE); Caretaker.Play("point"); }
            StartCoroutine(GlowUp(SymbolE, 1.4f, 0.6f));
            yield return Say("MAR_08", 2, 2);                    // And that one is ours.
            yield return Shot("qf44_08b_their_symbol_lit");
            if (Caretaker != null) Caretaker.Play("idle");
            // the pull back: both lit marks, the joining lines lighting between them - one complete pattern
            Shoot(new Vector3(1.3f, 2.5f, L.SymbolWall.z - 17.2f), L.SymbolWall + Vector3.down * 0.6f, 44f, 2.2f);   // far enough back that 7 (the speaker) is in the frame too
            StartCoroutine(GlowUp(SymbolJoin, 1.3f, 2.0f));
            yield return Say("MAR_08", 3, 3);                    // They're part of the same design.
            ImageGate.ExpectPoint(L.SymbolWall, "both symbols joined into one pattern", 0f, "m33_");
            yield return Wait(2.0f);                              // hold on the complete pattern
            yield return Shot("m33_hold_the_complete_pattern");
            Log("SYMBOLS (QF44 8): the worker's mark lit on 'That is ours.', the caretaker's (2 x " + L.SymbolApart.ToString("0.0") + " m apart) on 'And that one is ours.', the joining lines on 7's line");
            Complete("MAR_08");
            yield return Cutscene(false);
            // they approach Mars's rune - the tetrahedron; the vision plays as she reaches it (no button)
            Objective("Go to the crystal");
            ShowGuide(L.RuneView);
            if (Auto) StartCoroutine(WalkSeven(L.RuneView, 10f));
            yield return Until(() => Flat(P7 - L.RuneView).magnitude < 1.4f || P7.z > L.RuneView.z, "reach the rune", 60f, "The glowing tetrahedron at the temple's heart", L.RuneView, () => Seven.Place(L.RuneView, Vector3.forward));
            HideGuide();
            yield return Cutscene(true);
            // QF18 (20): the shared touch -> vision -> return - she steps to arm's reach and touches the rune
            if (Rune != null) { Seven.Place(VisionTouch.TouchSpot("mars", Rune, RuneHolder, Vector3.back, P7.y, RuneSizes.R), Vector3.forward); Seven.Lock(true); }   // QF75 (1): outside the pedestal's whole footprint
            else StandAtRuneQF69("the touch");
            Shoot(L.RuneView + new Vector3(2.2f, 1.6f, 0.6f), L.RuneAt, 38f, 0.01f);
            yield return Wait(0.5f);
            yield return Shot("m34_she_touches_the_rune");
            System.Action<float> runeGlow = k => { if (Rune != null) foreach (var rr in Rune.GetComponentsInChildren<Renderer>()) if (rr.name == "Edges") Glow(rr, 1.1f * k); };
            yield return VisionTouch.Rise("mars", Seven, Cam, Rune, RuneHolder, RuneSizes.R, 0.22f);
            yield return VisionTouch.Into("mars", Seven, Cam, UI, Rune != null ? Rune.position : L.RuneAt, RuneSizes.TetraR * 0.356f, runeGlow);
            yield return Vision4Play();
            // RETURN - her hand still on the rune as the white clears, the glow settling, the insert of her hand leaving it
            yield return VisionTouch.Back("mars", Seven, Cam, L.RuneAt, RuneSizes.TetraR * 0.356f, runeGlow);
            yield return Shot("m35_insert_her_hand_leaving_the_rune");
            var mid = L.RuneView + Vector3.up * 1.3f;
            Shoot(mid + new Vector3(0f, 0.6f, 4.2f), mid, 50f, 0.5f);
            yield return Say("MAR_09", 1, 3);                    // They built it together. / The temple? / The bridge. Both sides.
            // the worker looks toward the entrance
            if (Worker != null) Worker.Face(L.TempleDoor);
            yield return Say("MAR_09", 4, 5);                    // We were taught it was taken from us. / So were we.
            yield return Wait(2.2f);                              // let the silence carry the discovery
            yield return Shot("m36_let_the_silence_carry_it");
            yield return Say("MAR_09", 6, 6);                    // Then people should see this.
            // they agree to preserve and share the record; she takes it
            // QF50 (2): she lifts the tetrahedron itself off its pedestal (like every other rune: QF43 20, the Venus cube), it goes into her
            // case beside the others and the pedestal stays empty - QF45 9 read "a counterpart while the original remains" into the spec
            // and kept a 1.8 m tetrahedron on the pedestal with a copy rising out of it
            StandAtRuneQF69("the take");                        // QF69 (14): RuneTake checks it again (STAND SPOT) and watches her hands (HAND CLEAR)
            _runeHere = true;
            yield return RuneTake.Take("Mars", 3, Seven, Cam, Rune, RuneHolder, "m37", MarsState.AwardRecord, 0.3f, false);
            Log($"Mars's record: awards {MarsState.RecordAwards} (must be 1)");
            Complete("MAR_09");
            // section 10 (revised): the temple systems reactivate; a display shows its old connections - OVER 7's SHOULDER, A
            // ROUTE leading out from Mars beyond the edge of the solar system, breaking off partway. No new destinations here.
            if (Display != null) Glow(Display, 1.4f);
            if (DisplayLeads != null) DisplayLeads.SetActive(true);
            AudioKit.Play("mars_control_on", L.DisplayAt, 0.8f, 0.03f, AudioKit.Bus.Sfx, 30f);
            Seven.transform.rotation = Quaternion.LookRotation(Flat(L.DisplayAt - P7));
            var f = Flat(L.DisplayAt - P7).normalized;
            Shoot(P7 + Vector3.up * 1.65f - f * 1.0f + Vector3.Cross(Vector3.up, f) * 0.5f, L.DisplayAt, 42f, 0.6f);
            yield return Wait(0.8f);
            yield return Shot("m38_the_display_a_route_that_stops");
            yield return Say("MAR_10", 1, 4);                    // Our keepers traded records along this route. / It stops. / The rest was never kept here... / What do you expect to find?
            // 7 looks at the record in her hands
            { var lh2 = Seven.Bone(HumanBodyBones.LeftHand); Shoot(P7 + Seven.transform.right * 1.1f + Seven.transform.forward * 0.9f + Vector3.up * 1.5f, (lh2 != null ? lh2.position : P7 + Vector3.up * 1.1f), 34f, 0.4f); }
            yield return Say("MAR_10", 5, 5);                    // I'm trying not to decide before I get there.
            // she sends the route to the saucer
            MarsState.SendRoute();
            Log("section 10: the route (it stops partway) sent to the saucer - no new destinations unlock here");
            yield return Say("MAR_10", 6, 7);                    // Received. Part of a route. / We'll look at it together.
            Complete("MAR_10");
            yield return Cutscene(false);
        }

        UnityEngine.Video.VideoPlayer _vp4; RenderTexture _vp4RT;
        IEnumerator Vision4Play()
        {
            // as the other visions: music suspended, the shimmer in and out; the video is nearly silent - soft stone and wind, no music
            MusicSystem.Suspend(1.2f);
            AudioKit.Play("vision_whoosh", null, 0.9f);
            var shimmer = AudioKit.Loop("vision_shimmer", null, null, 0f, AudioKit.Bus.Sfx);
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0.35f, 1.5f));
            yield return UI.Fade(1f, 0.9f, 1f);
            bool video = false;
            if (Vision4 != null && !DemoBoot.NoVideo)
            {
                var vgo = new GameObject("Vision4Video");
                _vp4 = vgo.AddComponent<UnityEngine.Video.VideoPlayer>();
                _vp4.playOnAwake = false; _vp4.isLooping = false; _vp4.clip = Vision4; _vp4.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                _vp4RT = new RenderTexture((int)Vision4.width, (int)Vision4.height, 0); _vp4.targetTexture = _vp4RT;
                _vp4.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; _vp4.timeUpdateMode = UnityEngine.Video.VideoTimeUpdateMode.GameTime;
                _vp4.Prepare();
                for (float t = 0f; t < 3f && !_vp4.isPrepared; t += Time.deltaTime) yield return null;
                video = _vp4.isPrepared;
            }
            float aspect = Vision4 != null ? Vision4.width / (float)Mathf.Max(1u, Vision4.height) : 16f / 9f;
            AudioKit.Play("mars_vision_stone", null, 1f);
            var wind = AudioKit.Loop("mars_amb_wind", null, null, 0.35f, AudioKit.Bus.Sfx);
            if (video)
            {
                Log($"vision 4: video {Vision4.name} ({Vision4.length:0.0}s) full-screen; soft stone and wind under it, no music");
                _vp4.time = 0; _vp4.Play();
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(_vp4RT, aspect, t / 0.7f); yield return null; }
                UI.SetVideo(_vp4RT, aspect, 1f);
                bool shot = false; float len = (float)Vision4.length;
                for (float vt0 = Time.time; Time.time - vt0 < len - 0.12f && (_vp4.isPlaying || Time.time - vt0 < 1f);)
                {
                    if (!shot && Time.time - vt0 > 6f) { shot = true; yield return Shot("m34b_vision_video_frame"); }
                    if (Time.time - vt0 > 0.8f && SkipButton()) break;
                    yield return null;
                }
                _vp4.Pause();
            }
            else
            {
                var still = Resources.Load<Texture2D>("Mars/vision_04_still");
                Log($"vision 4: VIDEO NOT AVAILABLE - still fallback {(still != null ? "shown" : "missing")}");
                if (still != null) for (float t = 0f; t < 0.7f; t += Time.deltaTime) { UI.SetVideo(still, still.width / (float)still.height, t / 0.7f); yield return null; }
                for (float t = 0f; t < 8f && !(t > 0.8f && SkipButton()); t += Time.deltaTime) yield return null;
                yield return Shot("m34b_vision_still_fallback");
            }
            if (shimmer != null) StartCoroutine(AudioKit.Fade(shimmer, 0f, 1.0f, true));
            if (wind != null) StartCoroutine(AudioKit.Fade(wind, 0f, 1.2f, true));
            yield return VideoHandoff.Cover("vision 4 (Mars)", UI, 1f, 0.35f);      // QF46 (15): the white stays up; VisionTouch.Back places the return shot under it, then lifts it
            if (_vp4 != null) { _vp4.Stop(); Destroy(_vp4.gameObject); }
            MusicSystem.Resume(3.5f);
        }

        // ------------------------------------------------------------------------------------------ 11: the ride back
        IEnumerator RideBack()
        {
            // out of the temple to the bike at the west span head (a short cut)
            yield return Cutscene(true);
            yield return UI.Fade(1f, 0.7f);
            if (Viper != null) Viper.gameObject.SetActive(false);                           // left secured for local custody
            if (Restraint != null) Restraint.SetActive(false);
            // the crossing is open: the guard and the caretaker by the barrier, working; the transport crosses openly
            SetZone("Bridge", true); if (Barrier != null) Barrier.SetActive(false);
            if (Guard != null) { Guard.Place(L.GuardAt + new Vector3(-3f, 0f, -6f), Vector3.back); Guard.Play("talk"); }
            if (Caretaker != null) { Caretaker.Place(L.GuardAt + new Vector3(-3f, 0f, -8.6f), Vector3.forward); Caretaker.Play("talk"); }
            if (Worker != null) Worker.Place(L.TransportCrossFrom + new Vector3(-3f, 0f, -2.4f), Vector3.right);
            if (Transport != null) { var tp = L.TransportCrossFrom; tp.y = 0f; Transport.SetPositionAndRotation(tp, Quaternion.Euler(0f, 90f, 0f)); Transport.gameObject.SetActive(true); }
            PlaceRiding(new Vector3(-58f, 0f, 146f), 180f);
            yield return UI.Fade(0f, 0.7f);
            yield return Cutscene(false);
            FreeBike = true;
            Objective("Ride back to the saucer");
            yield return RideRoute(new[] { L.Back[1], L.Back[2], L.Back[3], new Vector3(-66f, 0f, 14f) }, "back along the west rim", 8f);
            // 7 slows to let the transport pass - it crosses openly; the guard and the caretaker exchange a few practical words
            StartCoroutine(TransportCrosses());
            yield return StopBike(2.5f);
            Shoot(P7 + new Vector3(-4f, 2.4f, 4f), L.TransportCrossFrom + new Vector3(10f, 1f, 0f), 50f, 0.8f);
            _cut = true;
            yield return Wait(1.2f);
            yield return Shot("m39_the_transport_crosses_openly");
            // she watches the crossing - QF18 (14): the guard and the caretaker's few practical words (spoken, not mimed)
            Shoot(L.GuardAt + new Vector3(-8f, 1.8f, -12f), (L.GuardAt + new Vector3(-3f, 0f, -7.3f)) + Vector3.up * 1.3f, 42f, 0.6f);
            if (Guard != null && Caretaker != null) { Guard.Face(Caretaker.transform.position); Caretaker.Face(Guard.transform.position); }
            yield return Wait(0.8f);
            yield return SayIds("MAR_11_P1", "MAR_11_P2", "MAR_11_P3");   // The next load comes at dusk. / We'll have the gate open. / ...Good.
            yield return Shot("m40_the_guard_and_the_caretaker_working");
            Shoot(P7 + new Vector3(-4f, 2.4f, 4f), L.TransportCrossFrom + new Vector3(10f, 1f, 0f), 50f, 0.8f);
            yield return Say("MAR_11", 1, 2);                    // Did you settle their differences? / No.
            yield return Say("MAR_11", 3, 4);                    // Got them talking. / A productive afternoon, then.
            Complete("MAR_11");
            _cut = false; FollowCamera();
            // she gives a quiet chuckle and continues toward the saucer
            yield return RideRoute(new[] { L.Back[4], L.Back[5], L.Back[6], L.HomeStop }, "back to the saucer", 8f);
            yield return StopBike(2f);
            yield return Home();
        }

        IEnumerator TransportCrosses()
        {
            if (Transport == null) yield break;
            var a = L.TransportCrossFrom; var b = L.TransportCrossTo; float len = Vector3.Distance(a, b);
            var hum = AudioKit.Loop("mars_transport_hum", Transport, null, 0.6f, AudioKit.Bus.Sfx, 4f, 60f);
            // QF44 (2): it follows the ground (it ran at a fixed y = 0, level) and is checked against the level all the way
            for (float d = 0f; d < len; d += 5f * Time.deltaTime)
            {
                var p = Vector3.Lerp(a, b, d / len);
                var q = VehicleProbe.Pose(p, b - a, 2.9f, 1.1f, out float gy); p.y = gy;
                Transport.SetPositionAndRotation(p, d < 0.01f ? q : Quaternion.Slerp(Transport.rotation, q, Time.deltaTime * 7f));
                VehicleProbe.Sample("Mars MAR_13 the transport crossing openly", Transport, TransportBoxC, TransportBoxH);
                yield return null;
            }
            VehicleProbe.Report("Mars MAR_13 the transport crossing openly");
            if (hum != null) StartCoroutine(AudioKit.Fade(hum, 0f, 1.5f, true));
            Transport.gameObject.SetActive(false);
        }

        IEnumerator GlowUp(Renderer r, float to, float secs) { if (r == null) yield break; for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { Glow(r, Mathf.Lerp(0.15f, to, Mathf.SmoothStep(0f, 1f, t))); yield return null; } Glow(r, to); }

        bool _runeHere;
        IEnumerator Home()
        {
            CellReport("to the way home"); RuneTake.Exit("Mars", MarsState.RecordAwarded, _runeHere, Rune);        // QF45 (9) / QF50 (2): its pedestal must be empty
            yield return Cutscene(true);
            Checkpoint(L.CpHome);
            var land = L.SaucerAt;
            Shoot(land + new Vector3(18f, 5f, 16f), land + new Vector3(0f, 2.5f, 0f), 50f, 0.6f);
            if (Riding) Bike.DismountTo(L.SevenDown + new Vector3(2.6f, 0f, 0f), Vector3.left);
            yield return Wait(0.6f);
            yield return Shot("m41_wide_back_at_the_saucer");
            // the bike rises back into the bike hold; 7 boards in the beam (no ramp)
            yield return HoldBikeIn();
            if (SaucerBeam != null) { yield return SaucerBeam.Iris(true); yield return SaucerBeam.BeamOn(true); }
            yield return WalkSeven(L.SevenDown, 6f);
            Seven.Lock(true); Seven.BeginFloat();
            bool s = false;
            if (SaucerBeam != null) yield return SaucerBeam.Rise(Seven.transform, 3.8f, 40f, t => { if (!s && t > 0.45f) { s = true; StartCoroutine(Shot("m42_she_boards_in_the_beam")); } });
            if (SaucerBeam != null) yield return SaucerBeam.Open(false);
            yield return UI.Fade(1f, 1.0f);
            ChapterDone = true;
            Log("Mars (sections 1-11 in the Mars scene) done - aboard for the debrief and the destination choice");
            MarsState.HomeAboard = true; Chapter1State.Aboard = true;
            SceneManager.LoadScene("Saucer");
        }
    }
}
