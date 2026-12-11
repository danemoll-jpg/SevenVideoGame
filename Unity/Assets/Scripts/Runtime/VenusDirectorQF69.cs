using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (6) - Venus, taking the cube: ONE clean sequence (Dan, rc24+ walkthrough: "she has it, puts it back, takes it again, then
    /// drops both crystals on the floor").
    /// What caused it (rc24's 02_venus.mp4, 11:07-11:22, and the code):
    ///  - two takes: C10 lifted the cube into her hands (HoldPose), released the hold and simply switched the cube off in front of her
    ///    ("secured"), then GAVE CONTROL BACK (Cutscene(false), "Return to the saucer"); C12 started a moment later as a new cutscene
    ///    and BothInHands made the cube appear in her hands again with a copy of the dodecahedron - a second take;
    ///  - the drop: C12 locked her (Seven.Lock) BEFORE Seven.Place, and Place frees her (ChapterSeven.Place -> Release). She had walked
    ///    more than 3 m in the control gap, so she was placed - and left free: the player / pilot walked on, the HoldPose let go after
    ///    1 s of "control" (HAND AUDIT 7.6 m/s) and the two crystals hung on in the air where her hands had been, at her knees in the
    ///    insert, with nobody holding them, then blinked out. No physics body was involved (nothing in the game has a Rigidbody).
    /// Now: the touch leaves the cube in its cage (it drifts to her fingertips for the vision and is back in its cup under the white);
    /// after the offer and his nod it rises out of its cup and comes to her hands ONCE; it goes into her case beside the dodecahedron
    /// (the close-up) and she keeps the case in her hands, still in the cutscene, straight into C12 - "These came from different
    /// worlds." plays over the two in the case - then the case is put away, her hands empty and relaxed. Checks: RUNE TAKES (QF69 6)
    /// = 1, CRYSTAL DROP (QF69 6) = 0 (CrystalWatch), HAND CLEAR (QF69 14), captures qf69_06_*.
    /// </summary>
    public partial class VenusDirector
    {
        GameObject _cubeCase; Transform _cubeSlot; Transform _cubeParent0;

        /// <summary>C10: she lifts the cube out once (it rises out of its cup and comes to her), then into her case beside the
        /// dodecahedron. Leaves her holding the case (C12 follows at once; <see cref="PutCaseAwayQF69"/> ends it).</summary>
        IEnumerator CubeTakeQF69()
        {
            if (Cube != null) { CrystalWatch.Track("Venus", Cube); CrystalWatch.Carry(Cube, true); }   // its rise, the move to her hands and into the case are scripted
            // the vision touch's hands, lean and head are let go BEFORE the take (VisionTouch.Finish also releases any HoldPose)
            VisionTouch.Finish("venus", Seven); Seven.Lock(true);
            if (Cube == null) { Log("C10 (QF69 6): NO CUBE in the scene"); yield break; }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, Quaternion.LookRotation(Flat(VenusLayout.CubeAt - P7)), 300f * Time.deltaTime); yield return null; }
            var fw = Flat(Seven.transform.forward).normalized; var rt = Vector3.Cross(Vector3.up, fw);
            var heldAt = P7 + Vector3.up * 1.12f + fw * 0.42f;
            _cubeSize0 = RuneSizes.Measure(Cube);
            _cubeParent0 = Cube.parent;
            QF30Watch.HoldAllowed = true;                        // a scripted hold through C10 -> C12 (never "control came back")
            var hold = HoldPose.On(Seven.gameObject);
            var rhc = CubeCage != null ? RuneHolderCheck.Watch(Cube, CubeCage, "Venus: the cube lifted out of its cage (QF69 6)") : null;
            // it answers her: up out of its cup (clear of the cup's rim), then across to her hands through the open cage
            var c0 = Cube.position; var up = c0 + Vector3.up * 0.18f;
            AudioKit.Play("energy_point", c0, 0.6f);
            { var look = Vector3.Lerp(c0, heldAt, 0.5f); Shoot(look + rt * 2.4f - fw * 0.3f + Vector3.up * 0.35f, look, 44f, 0.01f); }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { Cube.position = Vector3.Lerp(c0, up, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            HandClearCheck hands = null; bool holding = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
            {
                Cube.position = Vector3.Lerp(up, heldAt, Mathf.SmoothStep(0f, 1f, t));
                if (!holding && Vector3.Distance(Cube.position, heldAt) < 0.6f)
                {
                    holding = true; hold.Hold(Cube, true, true, "the Elarim cube (QF69 6: the one take)");
                    hands = HandClearCheck.Watch("Venus", SevenAnim, Cube, CubeCage, "her hands on the cube");
                }
                yield return null;
            }
            Cube.position = heldAt;
            if (!holding) { hold.Hold(Cube, true, true, "the Elarim cube (QF69 6: the one take)"); hands = HandClearCheck.Watch("Venus", SevenAnim, Cube, CubeCage, "her hands on the cube"); }
            if (rhc != null) rhc.Stop();
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Cube.position = heldAt; yield return null; }
            if (hands != null) hands.Stop();
            ImageGate.Expect(Cube, "the cube in her hands", 0f, "qf43_20");
            Shoot(Head7 + fw * 1.6f + rt * 0.9f + Vector3.up * 0.1f, Vector3.Lerp(heldAt, Head7, 0.35f), 40f, 0.01f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Cube.position = heldAt; yield return null; }
            yield return Shot("qf43_20_c10_she_lifts_the_cube_out");
            ImageGate.Expect(Cube, "the cube in her hands, close", 0f, "qf69_06_a");
            Shoot(heldAt + fw * 1.1f + rt * 0.55f + Vector3.up * 0.3f, heldAt + Vector3.up * 0.05f, 40f, 0.01f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { Cube.position = heldAt; yield return null; }
            yield return Shot("qf69_06_a_c10_the_cube_in_her_hands_close");
            bool first = VenusState.AwardRecord();
            RuneTake.Note("Venus", true, true, true); _runeHere = true;          // QF45 (9)
            // QF71 (3): into her satchel (worn since the Moon), beside the dodecahedron: the flap, the slide in, the look inside
            hold.Release("C10: her right hand alone takes the cube to the satchel (QF71 3)");
            Cube.SetParent(_cubeParent0, true);
            yield return Satchel.Of(Seven.gameObject).Stow(Cube, 1, Cam, "qf69_06_b");
            float inCase = RuneSizes.Measure(Cube); RuneSizes.Report("Venus", _cubeSize0, inCase, inCase);
            CrystalWatch.Carry(Cube, false);
            Log($"C10 (QF69 6 / QF71 3): ONE take - the cube rose out of its cup, came to her hands (in them {(hold.Weight > 0.5f ? "yes" : "eased")}), into her satchel beside the dodecahedron; awarded {(first ? "now (first time)" : "ALREADY (no second award)")}, awards {VenusState.RecordAwards} (must be 1)");
        }

        /// <summary>C12_01 "These came from different worlds." over the two crystals in her case; then it is put away. If C12 starts
        /// on its own (a reload / Scene Select after C10) she takes the case out first - the cube already in it (not a second take).</summary>
        IEnumerator BothInCaseQF69(SevenTableIK ik)
        {
            // QF71 (3): she opens her satchel and the look inside shows the two (the cube already in it - never a second take)
            if (Cube != null) { Cube.gameObject.SetActive(false); }
            Log("C12 (QF63 4 / QF71 3): before 'These came from different worlds.' she opens her satchel - the dodecahedron and the cube in their slots");
            yield return Satchel.Of(Seven.gameObject).ShowInsideDuring(Cam, "qf63_c12", DialogueFraming.Over("VEN_C12_01: the dodecahedron and the cube in her satchel (QF71 3)", Dlg.PlayLines(Lines("VEN_C12", 1, 1), false)));
            yield return PutCaseAwayQF69("C12: the satchel closed");
            if (ik != null) { ik.RightW = 0f; ik.LeftW = 0f; ik.LookW = 0f; ik.Alive = true; }
            yield return Wait(0.3f);
        }

        /// <summary>The case (and the cube in it) is put away in one frame - nothing is left in the air - and her hands ease down empty.</summary>
        IEnumerator PutCaseAwayQF69(string why)
        {
            AudioKit.Play("release_click", P7 + Vector3.up * 1.1f, 0.4f);
            if (Cube != null) { if (_cubeParent0 != null) Cube.SetParent(_cubeParent0, true); Cube.gameObject.SetActive(false); }
            _cubeCase = null; _cubeSlot = null;
            HoldPose.On(Seven.gameObject).Release(why);
            yield return Wait(0.5f);
            QF30Watch.HoldAllowed = false;
            Log($"C12 (QF69 6): {why} - the cube and the case gone in the same frame, her hands easing down empty");
        }
    }
}
