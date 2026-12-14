using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF71 (2, Dan): the great tree outside the temple - the second vision's sapling, grown.
    ///  - B04 (her arrival at the court): the camera starts low at its roots behind her and lifts up the trunk to the canopy while she
    ///    looks up; 7: "That tree's older than everything around it." (VEN_B04_01); Panther (telepathic, 7 in the frame): "The gardens
    ///    grew out from it, by the look of it." (VEN_B04_02).
    ///  - C09: the vision's last frame (the sapling in the fresh earth, lower right) cuts to the great tree framed the same way (its trunk
    ///    on the right third, rising), then back to her empty palm; on VEN_C09_01 ("That sapling... it was the great tree outside.") she
    ///    turns her head toward the entrance, where it stands.
    /// Logs FIRST TREE (QF71 2).
    /// </summary>
    public partial class VenusDirector
    {
        string _treeApproach = "not played", _treeMatch = "not played", _treeLook = "not played";
        Vector3 TreeTrunk => VenusLayout.GreatTreeTrunk;      // (the GreatTree object sits at the origin: its meshes are built in world space)
        Vector3 TreeCrown => VenusLayout.GreatTreeCrown;

        /// <summary>B04: she has parked; the camera lifts up the great tree as she looks up at it.</summary>
        IEnumerator GreatTreeArrival()
        {
            if (GreatTree == null) { _treeApproach = "FAIL - the great tree is not wired (GreatTree null)"; Log("FIRST TREE (QF71 2): " + _treeApproach); yield break; }
            // the guardian waits by the doors for now (out of this view; he comes to meet her after it)
            if (Guardian != null) { Guardian.Stop(); Guardian.transform.position = new Vector3(32.2f, 0f, 233.6f); Guardian.Face(new Vector3(30f, 0f, 216f)); }
            // she stands at the start of the walk in, facing the tree
            var stand = new Vector3(28.4f, 0f, 213.2f);
            var toT = Flat(TreeTrunk - stand).normalized; var r = Vector3.Cross(Vector3.up, toT);
            Seven.Place(stand, toT); Seven.Lock(true);
            var ik = Seven.gameObject.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
            ik.enabled = true; ik.Ease = 1.4f; ik.Alive = false;
            // low behind her, at the roots (her head from where she now stands: the bones move a frame after Place)
            var head = stand + Vector3.up * 1.55f;
            Shoot(stand - toT * 2.4f + r * 0.85f + Vector3.up * 0.55f, Vector3.Lerp(VenusLayout.GreatTreeAt + Vector3.up * 0.6f, head, 0.15f), 52f, 0.01f);
            ImageGate.ExpectPoint(TrunkFace(stand, 1.5f), "the great tree's roots and trunk ahead of her", 0f, "qf71_02a");
            yield return Wait(0.5f);
            yield return Shot("qf71_02a_the_great_tree_its_roots");
            // the lift: up the trunk to the canopy; she looks up with it
            ik.LookPos = TreeCrown; ik.LookW = 0.85f;
            Shoot(stand - toT * 4.6f + r * 1.4f + Vector3.up * 1.8f, TreeCrown + Vector3.down * 4.5f, 62f, 3.2f);
            yield return Wait(1.7f);
            ImageGate.ExpectPoint(TrunkFace(stand, 9f), "the camera lifting up the great tree's trunk", 0f, "qf71_02b");
            yield return Shot("qf71_02b_the_camera_lifts_up_the_trunk");
            yield return Wait(Auto ? 0.6f : 1.4f);
            bool inView = InFrame(TreeTrunk) || InFrame(TreeCrown);
            SubjectLook.Set("VEN_B04_01", "the great tree", () => TreeTrunk + Vector3.up * 5f, 12f);
            yield return Say("VEN_B04", 1, 1, false);                    // That tree's older than everything around it.
            // Panther (telepathic, from the ship): her profile looking up, the tree beyond
            Shoot(head + r * 2.4f - toT * 2.4f - Vector3.up * 0.35f, Vector3.Lerp(head, TreeTrunk + Vector3.up * 4f, 0.16f), 58f, 0.01f);
            ImageGate.Expect(Seven.transform, "7 looking up at the great tree", 0f, "qf71_02c");
            yield return Wait(0.35f);
            yield return Shot("qf71_02c_she_looks_up_at_the_great_tree");
            bool herIn = InFrame(Head7);
            yield return Say("VEN_B04", 2, 2, false);                    // The gardens grew out from it, by the look of it.
            ik.LookW = 0f; ik.Alive = true;
            _treeApproach = $"{(inView ? "PASS" : "FAIL")} - shown on her arrival (roots -> the lift up the trunk, the tree {(inView ? "IN" : "OUT OF")} the frame on VEN_B04_01; she {(herIn ? "in" : "OUT OF")} the frame on Panther's VEN_B04_02)";
            Log("FIRST TREE (QF71 2) approach: " + _treeApproach);
        }

        /// <summary>C09: placed while the vision's last frame still covers the screen - the great tree framed like the vision's sapling
        /// (lower right, rising), from the walk outside.</summary>
        void GreatTreeMatchFraming()
        {
            var cam = new Vector3(33.2f, 1.25f, 200.5f);
            var dirT = Flat(TreeTrunk - cam).normalized;
            var look = Quaternion.AngleAxis(-24f, Vector3.up) * dirT; look.y = 0.2f;
            Shoot(cam, cam + look.normalized * 12f, 60f, 0.01f);
        }

        /// <summary>The match cut (after the vision): hold on the great tree, then the log.</summary>
        IEnumerator GreatTreeMatchHold()
        {
            if (GreatTree == null) { _treeMatch = "FAIL - no great tree"; yield break; }
            ImageGate.ExpectPoint(TrunkFace(new Vector3(33.2f, 0f, 200.5f), 5f), "the great tree, framed like the vision's sapling", 0f, "qf71_02d");
            yield return null;
            var v = Cam.GetComponent<Camera>().WorldToViewportPoint(VenusLayout.GreatTreeAt + Vector3.up * 2f);
            yield return Shot("qf71_02d_match_cut_the_sapling_to_the_great_tree");
            yield return Wait(Auto ? 1.0f : 2.2f);
            bool right = v.z > 0f && v.x > 0.55f && v.x < 0.92f;
            _treeMatch = $"{(right ? "PASS" : "FAIL")} - the vision's last frame cut straight to the great tree, its trunk at x {v.x:0.00} of the frame (the sapling sits at ~0.73)";
            Log("FIRST TREE (QF71 2) match cut: " + _treeMatch);
        }

        /// <summary>VEN_C09_01: she turns round toward the entrance (an animated turn), where the tree stands beyond the doors; the shot from
        /// the doorway's side shows her face turned to its light. Returns her facing to turn back to after the line.</summary>
        Quaternion _faceBefore;
        IEnumerator LookTowardTheTree(SevenTableIK ik)
        {
            _faceBefore = Seven.transform.rotation;
            var toDoor = Flat(new Vector3(30f, 0f, VenusLayout.DoorZ) - P7).normalized;
            var toTree = Flat(TreeTrunk - P7).normalized;
            var face = Quaternion.LookRotation(Vector3.Slerp(toDoor, toTree, 0.4f));
            for (float t = 0f; t < 1.4f && Quaternion.Angle(Seven.transform.rotation, face) > 1f; t += Time.deltaTime)
            { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, face, 200f * Time.deltaTime); yield return null; }
            ik.LookPos = Head7 + toTree * 8f + Vector3.up * 1.2f; ik.LookW = 0.7f; ik.Ease = 1.6f;
            var h = P7 + Vector3.up * 1.55f; var fd = face * Vector3.forward; var r = Vector3.Cross(Vector3.up, fd);
            Shoot(h + fd * 1.3f + r * 0.6f - Vector3.up * 0.08f, h - Vector3.up * 0.04f, 40f, 0.01f);
            ImageGate.Expect(Seven.transform, "7 turned toward the great tree outside the doors", 0f, "qf71_02e");
            yield return Wait(0.6f);
            yield return Shot("qf71_02e_c09_01_she_looks_toward_the_great_tree");
            float off = Vector3.Angle(Flat(Seven.transform.forward), toTree);
            _treeLook = $"{(off < 35f ? "PASS" : "FAIL")} - on VEN_C09_01 she has turned to the doors, the tree beyond them ({off:0} deg off its bearing)";
            Log("FIRST TREE (QF71 2) look: " + _treeLook);
        }
        /// <summary>After VEN_C09_01: an animated turn back to where she faced (the guardian, the cube).</summary>
        IEnumerator TurnBackFromTheTree()
        {
            for (float t = 0f; t < 1.4f && Quaternion.Angle(Seven.transform.rotation, _faceBefore) > 1f; t += Time.deltaTime)
            { Seven.transform.rotation = Quaternion.RotateTowards(Seven.transform.rotation, _faceBefore, 200f * Time.deltaTime); yield return null; }
        }

        static Vector3 TrunkFace(Vector3 from, float h) { var c = VenusLayout.GreatTreeAt; var d = new Vector3(from.x - c.x, 0f, from.z - c.z).normalized; return c + d * 3.1f + Vector3.up * h; }

        void FirstTreeSummary() => Log($"FIRST TREE (QF71 2): approach {_treeApproach}; match cut {_treeMatch}; VEN_C09_01 {_treeLook}");
    }
}
