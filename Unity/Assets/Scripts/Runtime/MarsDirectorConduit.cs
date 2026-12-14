using System.Collections;
using UnityEngine;
using L = Seven.MarsLayout;

namespace Seven
{
    /// <summary>
    /// QF44 (4): "the power stops under the bridge" is the climb - the right place for it (Dan). QF43's drawbridge-winch climb is gone
    /// (the drawbridge is back to its lock + telekinesis). The way to the knocked-loose conduit is a real traversal under the old bridge,
    /// in Chapter 1's moves (QF40 3's rules: chalk-glow lips, the guide light, the camera never blocked, a fall = back at the section's
    /// start, two bots - precise in check runs, human timing in player-style runs):
    ///   1. the carved steps end broken - climb down into a hang (B) and drop onto ledge 1;
    ///   2. jump up to the carved frieze on the bank wall (A) and shimmy south over the stretch where the ledge has fallen away; let go
    ///      over ledge 2 (Panther's encouragement there);
    ///   3. jump the gap east onto the old pier's foot (A);
    ///   4. up the pier's handholds (A at its face) onto the cap - the loose conduit section is lying there;
    ///   5. telekinesis (RT) from the pier: the section rises, floats back to its sockets on the bank wall and the light runs on;
    ///   6. the way back: the old steps up from the cap - their grille opens from below.
    /// Logs PIER ROUTE (QF44 4) per step and a summary line per bot run.
    /// </summary>
    public partial class MarsDirector
    {
        public bool PierBotActive => _pierBotActive; bool _pierBotActive; Transform _pierGrille; bool _pierTk;
        int _pierFalls, _pierHidden, _pierFrames;

        void PierMoves(bool on)
        {
            if (!on) return;
            MoonTraversal.Use(new[] { L.BrokenStairLip, L.Frieze, L.PierLip }, new[] { L.PierGap, L.PierGapBack },
                new[] { L.BrokenStairGrab, L.FriezeGrab1, L.FriezeGrab2 }, new[] { L.PierClimb }, null, new[] { L.BrokenStairDown, L.PierDown });
        }
        bool OnPierZone(string n, float tol = 0.3f) { var z = Ground.FindZone(n); return z != null && z.Enabled && z.Contains(P7.x, P7.z) && Mathf.Abs(P7.y - z.HeightAt(P7.x, P7.z)) < tol && Seven.Current == ChapterSeven.Mode.Free; }

        /// <summary>The state for a save / checkpoint: the conduit back = the back steps open (their grille swung), else closed.</summary>
        void RestorePier(bool done)
        {
            if (_pierGrille == null) { var g = GameObject.Find("PierGrille"); _pierGrille = g != null ? g.transform : null; }
            SetZone("PierBackStair", done); SetZone("PierBackTop", done);
            if (_pierGrille != null) _pierGrille.localRotation = done ? Quaternion.Euler(0f, -100f, 0f) : Quaternion.identity;
            PierMoves(true);
        }

        IEnumerator PierFall(Vector3 at)
        {
            _pierFalls++;
            Log($"PIER ROUTE (QF44 4): a fall at ({at.x:0.0}, {at.y:0.0}, {at.z:0.0}) -> white fade, back at the section's start (the top of the steps)");
            AudioKit.Play("energy_point", null, 0.5f);
            yield return UI.Fade(1f, 0.45f, 1f);
            Seven.Place(L.PierStairTop, Vector3.back);
            Seven.Lock(true); Cam.SnapBehind();
            yield return Wait(0.3f);
            yield return UI.Fade(0f, 0.6f, 1f);
            Seven.Lock(false);
        }

        /// <summary>QF70 (2): Dan - the reason for the climb didn't come across (only shown). At the top of the old steps the camera looks
        /// past her at the power line dying into the dark under the bridge; Panther (over the link): "The line goes dark under the
        /// bridge. Whatever broke it is down there." 7 (light, turning to the steps): "And I can't move what I can't see. Down we go."
        /// (the telekinesis rule, Docs/STORY.md). Logs WHY CLIMB (QF70 2).</summary>
        IEnumerator WhyClimb()
        {
            yield return Cutscene(true);
            var end = ChannelWA != null ? ChannelWA.Point(ChannelWA.Count - 1) : L.PierConduit;
            if (ChannelWA != null) StartCoroutine(ChannelWA.Flicker(ChannelWA.Count - 1, 5f));
            var toEnd = Flat(end - P7); if (toEnd.sqrMagnitude < 0.01f) toEnd = Vector3.back;
            var r0 = Seven.transform.rotation; var r1 = Quaternion.LookRotation(toEnd.normalized);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { Seven.transform.rotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            // QF70 (2): from out over the ravine, east of the rim - her at the bridge edge on one side of the frame, the line running down
            // the bank wall and vanishing into the dark under the bridge on the other (the first try, from behind her, showed only the rim)
            var look = Vector3.Lerp(P7 + Vector3.up * 1.0f, end, 0.5f);
            var cands = new System.Collections.Generic.List<Vector3>();
            // loop 2: first a ring round the middle of the shot, side-on to her line of sight (both sides), then the fixed spots
            var sideA = Vector3.Cross(Vector3.up, toEnd.normalized);
            cands.AddRange(ViewPick.Ring(look, ViewPick.Fan(sideA, 20f, 2), new[] { 7f, 10f, 13f }, new[] { 1.5f, 3.5f }));
            cands.AddRange(ViewPick.Ring(look, ViewPick.Fan(-sideA, 20f, 2), new[] { 7f, 10f, 13f }, new[] { 1.5f, 3.5f }));
            foreach (var x in new[] { -34f, -36.5f, -39f }) foreach (var z in new[] { 163f, 166f, 160f }) foreach (var y in new[] { 1.8f, 0.6f, 3.2f }) cands.Add(new Vector3(x, y, z));
            string how = "no camera"; var camAt = cands[0];
            camAt = new Vector3(-34f, 1.8f, 163f);                                // loop 1's frame (gate PASS) if nothing scores clear
            if (Camera.main != null && ViewPick.Pick(Camera.main, cands, look, 52f, out var at, out how)) camAt = at;
            Shoot(camAt, look, 52f, 0.01f);
            Log($"WHY CLIMB (QF70 2): at the bridge edge, 7 at ({P7.x:0.0}, {P7.y:0.0}, {P7.z:0.0}), the line ends at ({end.x:0.0}, {end.y:0.0}, {end.z:0.0}); shot {how}");
            ImageGate.ExpectPoint(end, "the power line dying under the bridge", 0f, "qf70_02_");
            yield return Wait(0.5f);
            yield return Shot("qf70_02_the_line_goes_dark_under_the_bridge");
            yield return SayIds("MAR_06_P1a");                   // The line goes dark under the bridge. Whatever broke it is down there.
            // her answer, light, already turning to the steps
            var r2 = Seven.transform.rotation; var r3 = Quaternion.LookRotation(Vector3.back);
            StartCoroutine(TurnSeven(r2, r3, 0.8f));
            yield return SayIds("MAR_06_P1b");                   // And I can't move what I can't see. Down we go.
            Log("WHY CLIMB (QF70 2): MAR_06_P1a + MAR_06_P1b played before the climb down");
            yield return Cutscene(false);
        }
        IEnumerator TurnSeven(Quaternion a, Quaternion b, float secs)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { Seven.transform.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        }

        /// <summary>The route to the conduit and back (replaces the plain walk down the steps + the ledge walk).</summary>
        IEnumerator PierRoute()
        {
            RestorePier(false);
            float t0 = Time.time;
            Seven.FellOff = at => StartCoroutine(PierFall(at));
            Objective("Climb down under the old bridge to the pier - the loose conduit section is lying on top of it");
            if (Auto || DemoBoot.PlayerSim) StartCoroutine(PierBot(DemoBoot.PlayerSim));
            StartCoroutine(PierWatch());
            // QF70 (2): at the bridge edge, before the climb down - why she climbs (she can't move what she can't see)
            ShowGuide(L.PierStairTop);
            yield return Until(() => Flat(P7 - L.PierStairTop).magnitude < 2.4f || P7.y < -0.6f || OnPierZone("PierLedge1") || OnPierZone("PierLedge2") || OnPierZone("PierFoot") || OnPierZone("PierCap"),
                "pier route: at the bridge edge", 150f, "Walk to the old steps at the bridge edge", L.PierStairTop, () => Seven.Place(L.PierStairTop, Vector3.back));
            yield return WhyClimb();
            // 1. the broken steps -> ledge 1
            ShowGuide(L.BrokenStairDown.Spot);
            yield return Until(() => OnPierZone("PierLedge1") || OnPierZone("PierLedge2") || OnPierZone("PierFoot") || OnPierZone("PierCap"), "pier route: down off the broken steps", 150f,
                "The steps end broken: at their end crouch (B) to climb down into a hang, then let go", L.BrokenStairDown.Spot, () => Seven.Place(new Vector3(-48.7f, L.LedgeY, 163.6f), Vector3.back));
            Log($"PIER ROUTE (QF44 4): down off the broken steps onto ledge 1 ({Time.time - t0:0} s)");
            yield return Shot("qf44_04a_on_ledge_1_under_the_steps");
            // 2. the frieze over the fallen stretch -> ledge 2
            ShowGuide(L.FriezeGrab1.From);
            yield return Until(() => OnPierZone("PierLedge2") || OnPierZone("PierFoot") || OnPierZone("PierCap"), "pier route: along the frieze over the gap", 150f,
                "Jump up to the carved frieze on the wall (A), shimmy along it over the gap and let go above the next ledge", L.FriezeGrab1.From, () => Seven.Place(new Vector3(-48.7f, L.LedgeY, 159.4f), Vector3.back));
            Log($"PIER ROUTE (QF44 4): along the frieze over the fallen stretch onto ledge 2 ({Time.time - t0:0} s)");
            yield return Shot("qf44_04b_on_ledge_2_after_the_frieze");
            var enc = MarsDialogue.Ids("MAR_06_P2"); if (enc.Count > 0) StartCoroutine(Dlg.PlayLines(enc, false));   // Good. Now the pier - the loose section's on top of it.
            // 3. the gap to the pier's foot
            ShowGuide(L.PierGap.From);
            yield return Until(() => OnPierZone("PierFoot") || OnPierZone("PierCap"), "pier route: the jump across to the old pier", 150f,
                "Jump the gap to the old pier (A)", L.PierGap.From, () => Seven.Place(new Vector3(-44.4f, L.LedgeY, 159f), Vector3.right));
            Log($"PIER ROUTE (QF44 4): across the gap onto the pier's foot ({Time.time - t0:0} s)");
            // 4. up the handholds onto the cap
            ShowGuide(L.PierClimb.Base);
            yield return Until(() => OnPierZone("PierCap"), "pier route: up the pier's handholds", 150f,
                "Climb the pier's handholds (A at its face)", L.PierClimb.Base, () => Seven.Place(L.PierConduitView, Vector3.right));
            Log($"PIER ROUTE (QF44 4): up the pier's handholds onto its cap ({Time.time - t0:0} s)");
            ImageGate.Expect(Seven.transform, "7 on the old pier's cap");
            if (Shots) yield return Cap.ShotFrom("qf44_04c_on_the_pier_cap", new Vector3(-36.5f, 1.2f, 155.0f), P7 + Vector3.up * 0.9f, 48f);
            HideGuide();
            // 5. the telekinesis from the pier
            Objective("Lift the conduit section back into its sockets on the wall (telekinesis)");
            yield return Telekinesis(L.PierConduitRest, 5f, "the pier conduit (telekinesis)", "On the pier's cap: look at the loose conduit section and use telekinesis (RT)", null, null);
            yield return PushConduit();
            // 6. the way back: the old steps from the cap; their grille opens from below
            yield return OpenPierGrille();
            Seven.FellOff = null;
            _pierDone = true;
            Log($"PIER ROUTE (QF44 4): the route took {Time.time - t0:0} s; falls {_pierFalls}; 7 hidden from the player's camera {_pierHidden} of {_pierFrames} frames");
        }
        bool _pierDone;

        IEnumerator OpenPierGrille()
        {
            SetZone("PierBackStair", true); SetZone("PierBackTop", true);
            if (_pierGrille == null) yield break;
            AudioKit.Play("lever_pull", _pierGrille.position, 0.7f, 0.05f, AudioKit.Bus.Sfx, 30f);
            var q0 = _pierGrille.localRotation; var q1 = Quaternion.Euler(0f, -100f, 0f);
            DoorSweep.Begin("the pier steps' grille", _pierGrille, 0.9f);      // QF46 (8)
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { _pierGrille.localRotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            AudioKit.Play("stone_door", _pierGrille.position, 0.4f, 0.05f, AudioKit.Bus.Sfx, 30f);
            Log("PIER ROUTE (QF44 4): the old steps' grille swung open from below - the short way back up");
        }

        /// <summary>Every frame of the route: is 7 visible from the player's camera (in frame, nothing between)?</summary>
        IEnumerator PierWatch()
        {
            while (!_pierDone)
            {
                var cam = Camera.main;
                if (cam != null && !_cut && Seven.Current != ChapterSeven.Mode.Touch)
                {
                    _pierFrames++;
                    int seen = 0;
                    foreach (var b in new[] { Seven.Bone(HumanBodyBones.Head), Seven.Bone(HumanBodyBones.Chest) })
                    { if (b == null) continue; var vp = cam.WorldToViewportPoint(b.position); if (vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f && ChapterCamera.ClearLine(cam.transform.position, b.position)) seen++; }
                    if (seen == 0) _pierHidden++;
                }
                yield return new WaitForEndOfFrame();
            }
        }

        /// <summary>Check runs (precise) / player-style runs (human timing - late / early presses, overshooting the shimmy).</summary>
        IEnumerator PierBot(bool human)
        {
            _pierBotActive = true; float t0 = Time.time; int retries = 0;
            var s7 = Seven; s7.ScriptDriven = true; var rnd = new System.Random(human ? 44 : 4);
            float J() => human ? (float)(rnd.NextDouble() * 0.5 - 0.15) : 0f;
            IEnumerator Walk(Vector3 to, float tol = 0.3f, float max = 14f) { float leg = Flat(to - P7).magnitude; for (float t = 0f; t < max; t += Time.deltaTime) { var d = Flat(to - P7); if (d.magnitude < tol) break; s7.ScriptRun = s7.Current == ChapterSeven.Mode.Free && d.magnitude > 2.5f && leg > 6f; s7.ScriptMove = s7.Current == ChapterSeven.Mode.Free ? d.normalized * Mathf.Clamp01(d.magnitude * 1.5f + 0.25f) : Vector3.zero; yield return null; } s7.ScriptMove = Vector3.zero; }
            IEnumerator Face(Vector3 dir) { for (float t = 0f; t < 0.4f; t += Time.deltaTime) { s7.transform.rotation = Quaternion.RotateTowards(s7.transform.rotation, Quaternion.LookRotation(dir), 400f * Time.deltaTime); yield return null; } }
            IEnumerator Late() { float l = J(); if (l > 0f) yield return new WaitForSeconds(l); }
            while (_cut || Dlg.Busy) yield return null;
            if (Riding) yield return GetOff();
            // to the top of the steps, then down them to the broken end
            yield return Walk(new Vector3(-57f, 0f, 165f), 0.8f, 30f);
            yield return Walk(L.PierWalkTop, 0.6f, 20f);
            yield return Walk(L.PierStairTop, 0.4f, 12f);
            // 1. hang + drop
            for (int tries = 0; tries < 4 && !OnPierZone("PierLedge1"); tries++)
            {
                yield return Walk(L.BrokenStairDown.Spot, 0.22f);
                yield return Face(Vector3.back);
                yield return Late(); s7.ScriptCrouch = true;
                for (float t = 0f; t < 3f && s7.Current != ChapterSeven.Mode.Hang; t += Time.deltaTime) yield return null;
                if (s7.Current != ChapterSeven.Mode.Hang) { retries++; continue; }
                yield return new WaitForSeconds(0.5f);
                yield return Late(); s7.ScriptLetGo = true;
                for (float t = 0f; t < 3f && !OnPierZone("PierLedge1"); t += Time.deltaTime) yield return null;
                if (!OnPierZone("PierLedge1")) retries++;
            }
            Log($"PIER BOT (QF44 4) [{(human ? "human-timed" : "precise")}]: ledge 1 {(OnPierZone("PierLedge1") ? "reached" : "NOT reached")}");
            // 2. the frieze: jump up, shimmy south (human: overshoots to the end, then lets go), let go over ledge 2
            for (int tries = 0; tries < 4 && !OnPierZone("PierLedge2"); tries++)
            {
                if (!OnPierZone("PierLedge1")) break;
                yield return Walk(L.FriezeGrab1.From, 0.22f);
                yield return Face(Vector3.left);
                yield return Late(); s7.ScriptJump = true;
                for (float t = 0f; t < 3f && !(s7.Current == ChapterSeven.Mode.Hang && s7.HangLedge == L.Frieze); t += Time.deltaTime) yield return null;
                if (!(s7.Current == ChapterSeven.Mode.Hang && s7.HangLedge == L.Frieze)) { retries++; continue; }
                float goal = L.Frieze.U(new Vector3(-49.95f, 0f, 160.45f)) + (human ? 0.4f : 0f);
                for (float t = 0f; t < 12f && Mathf.Abs(s7.HangU - goal) > 0.1f && s7.Current == ChapterSeven.Mode.Hang; t += Time.deltaTime) { s7.ScriptMove = L.Frieze.Dir * Mathf.Sign(goal - s7.HangU); yield return null; }
                s7.ScriptMove = Vector3.zero;
                yield return Late(); s7.ScriptLetGo = true;
                for (float t = 0f; t < 3f && !OnPierZone("PierLedge2") && !(s7.Current == ChapterSeven.Mode.Free && OnPierZone("PierLedge1")); t += Time.deltaTime) yield return null;
                if (!OnPierZone("PierLedge2")) { retries++; for (float t = 0f; t < 3f && !(s7.Current == ChapterSeven.Mode.Free && (OnPierZone("PierLedge1") || Flat(P7 - L.PierStairTop).magnitude < 1.5f)); t += Time.deltaTime) yield return null; if (Flat(P7 - L.PierStairTop).magnitude < 1.5f) { yield return Walk(L.BrokenStairDown.Spot, 0.22f); yield return Face(Vector3.back); s7.ScriptCrouch = true; yield return new WaitForSeconds(1.2f); s7.ScriptLetGo = true; yield return new WaitForSeconds(1.2f); } }
            }
            Log($"PIER BOT (QF44 4): ledge 2 {(OnPierZone("PierLedge2") ? "reached along the frieze" : "NOT reached")}");
            while (Dlg.Busy && human) yield return null;
            // 3. the gap east to the pier's foot
            for (int tries = 0; tries < 4 && !OnPierZone("PierFoot"); tries++)
            {
                if (!OnPierZone("PierLedge2")) break;
                yield return Walk(L.PierGap.From, 0.25f);
                yield return Face(Vector3.right);
                yield return Late(); s7.ScriptJump = true;
                for (float t = 0f; t < 3f && !OnPierZone("PierFoot"); t += Time.deltaTime) yield return null;
                if (!OnPierZone("PierFoot")) retries++;
            }
            // 4. the handholds
            for (int tries = 0; tries < 4 && !OnPierZone("PierCap"); tries++)
            {
                if (!OnPierZone("PierFoot")) break;
                yield return Walk(L.PierClimb.Base, 0.22f);
                yield return Face(Vector3.right);
                yield return Late(); s7.ScriptJump = true;
                for (float t = 0f; t < 6f && !OnPierZone("PierCap"); t += Time.deltaTime) yield return null;
                if (!OnPierZone("PierCap")) retries++;
            }
            Log($"PIER BOT (QF44 4): the pier's cap {(OnPierZone("PierCap") ? "reached" : "NOT reached")}");
            // 5. the telekinesis + the way back: the player (the player-style run's pad: RT at the prompt, then the guide light up the old
            // steps) / the autopilot takes over from here
            yield return Walk(L.PierConduitView, 0.3f);
            yield return Face(Flat(L.PierConduit - P7).normalized);
            s7.ScriptMove = Vector3.zero; s7.ScriptRun = false; s7.ScriptJump = s7.ScriptCrouch = s7.ScriptLetGo = false;
            if (!Auto) s7.ScriptDriven = false;
            _pierBotActive = false;
            Log($"PIER ROUTE BOT (QF44 4) [{(human ? "human-timed bot" : "precise bot")}]: {(OnPierZone("PierCap") || OnPierZone("PierBackStair") ? "PASS" : "FAIL")} in {Time.time - t0:0} s, retries {retries}, falls {_pierFalls}");
        }
    }
}
