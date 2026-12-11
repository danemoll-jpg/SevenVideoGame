using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF70 (3): Dan - it isn't obvious Panther is distracted by the flyers. Why QF69 (4) didn't work: its flyer was an 80 cm copy that
    /// crossed the shot in 4 s about 5 m to the side and then circled on a 5 m orbit, so in the held two-shot for "Are you even listening?"
    /// it was small, brief and mostly out of frame - his "Mm? Yes. Dust. Machinery." sounded vague, and he never reacted like a cat at a bird.
    /// Now, on the landing ground (outside, no window): a bigger flyer flutters slowly down past them and hovers in a small circle about a
    /// metre over his face, between him and the camera; he locks on - head tracking it up and round, ears forward, a stalking front crouch,
    /// the tail tip twitching - and chatters at it (cat_chatter). Her question over the two-shot (she looks down at him, his head still up at
    /// the flyer), his answer without taking his eyes off it as a second flyer joins, her amused "Mm-hmm.", then the flyers drift off and he
    /// finally looks back at her. Logs FLYER WATCH (QF70 3) per line (his look on a flyer) + gated captures of the flyer close up and of his
    /// head following it.
    /// </summary>
    public partial class VenusDirector
    {
        readonly List<Transform> _c01Flyers = new List<Transform>();

        VenusFlyer CopyFlyer(string name, float span)
        {
            VenusFlyer src = null; foreach (var f in FindObjectsByType<VenusFlyer>(FindObjectsSortMode.None)) if (f.Flap > 0f && !f.name.StartsWith("QF")) { src = f; break; }
            if (src == null && Flyers != null && Flyers.Length > 0) src = Flyers[0].GetComponent<VenusFlyer>();
            if (src == null) return null;
            var b = Instantiate(src.gameObject, src.transform.parent).GetComponent<VenusFlyer>(); b.name = name;
            var rr = b.GetComponentInChildren<Renderer>(); float sz = rr != null ? Mathf.Max(rr.bounds.size.x, rr.bounds.size.z) : 1f;
            b.transform.localScale *= Mathf.Clamp(span / Mathf.Max(0.01f, sz), 0.05f, 60f);      // its wingspan, measured
            b.Flap = Mathf.Max(b.Flap, 4.5f); b.Phase = Random.value * 6.283f;
            return b;
        }

        IEnumerator C01FlyerDistractionQF70()
        {
            _c01Flyers.Clear();
            if (Cat == null) { yield return Say("VEN_C01", 5, 7); yield break; }
            var c = Cat.transform.position; var ax = Flat(c - P7); if (ax.sqrMagnitude < 0.04f) ax = Seven.transform.right; ax.Normalize();
            var side = Vector3.Cross(Vector3.up, ax);
            var catHead = c + Vector3.up * 0.3f;
            // QF70 (3) loop 2: the hover sits between him and her, off to one side, a metre up - inside the two-shot (the first try put it on
            // the camera's side of him, above the top of the frame) - and he turns his body to it, so his head never hits its turn limit
            float gap0 = Flat(c - P7).magnitude;
            var hover = c - ax * Mathf.Clamp(gap0 * 0.35f, 0.3f, 0.8f) + side * 0.6f + Vector3.up * 1.3f;
            // 1. the flyer flutters slowly down past them and settles into its hover
            var b1 = CopyFlyer("QF70_FlyerClose", 1.1f);
            if (b1 != null)
            {
                var from = P7 - ax * 2.5f + side * 3.5f + Vector3.up * 4.5f;
                b1.HoverC = hover; b1.HoverR = 0.3f; b1.Hover = true;
                b1.FlyPast(from, (from + hover) * 0.5f + Vector3.up * 0.4f - side * 1.5f, hover + new Vector3(0.3f, 0f, 0f), 3.4f);
                _c01Flyers.Add(b1.transform); _c01Bird = b1.transform;
            }
            // the shot while it comes down: low, in front of Panther, looking up past his head at it
            var cam1 = c + ax * 1.9f + side * 0.7f + Vector3.up * 0.25f;
            cam1.y = Mathf.Max(cam1.y, Mathf.Max(Ground.Height(cam1.x, cam1.z), VenusTerrain.Height(cam1.x, cam1.z)) + 0.3f);
            var look1 = Vector3.Lerp(catHead, hover, 0.55f);
            var pick = ViewPick.Ring(look1, ViewPick.Fan(ax + side * 0.35f, 18f, 3), new[] { 1.9f, 2.4f }, new[] { -0.35f, 0f });
            string how = "fixed";
            if (Camera.main != null) { ViewPick.Pick(Camera.main, pick, look1, 50f, out var p1, out how); cam1 = p1; }
            Shoot(cam1, look1, 50f, 0.01f);
            Log($"FLYER (QF70 3): a {1.1f:0.0} m flyer flutters down to hover {Vector3.Distance(hover, catHead):0.0} m over Panther's face; shot {how}");
            // 2. Panther locks on: head up and round after it, ears forward, a stalking crouch, the tail tip twitching, chattering
            // QF70 (3): the Venus level's Panther had no pose overlay - QF69's look fell back to turning his head bone after the frame was
            // drawn (WaitForEndOfFrame), so on screen his head never followed the flyer. He gets one for this moment.
            var ov = Cat.GetComponentInChildren<CatPoseOverlay>(); bool added = ov == null;
            if (added) { ov = Cat.gameObject.AddComponent<CatPoseOverlay>(); yield return null; }
            Log($"FLYER (QF70 3): Panther's pose overlay {(added ? "added for the moment (the level had none)" : "found")}, head bone {(ov.Head != null ? ov.Head.name : "MISSING")}");
            _c01Track = true;
            StartCoroutine(CatLockedOn(ov));
            yield return Wait(2.2f);
            AudioKit.Play("cat_chatter", catHead, 0.9f, 0.05f, AudioKit.Bus.Voice, 8f);
            yield return Wait(1.4f);
            if (b1 != null) ImageGate.Expect(b1.transform, "the flyer hovering close over Panther", 0f, "qf70_03a_");
            yield return Shot("qf70_03a_the_flyer_close_over_panther");
            yield return Wait(1.3f);
            ImageGate.Expect(Cat.transform, "Panther's head turned up after the flyer", 0f, "qf70_03b_");
            yield return Shot("qf70_03b_panther_locked_on_the_flyer");
            // 3. her question over the two-shot: she looks down at him; his head stays up on the flyer
            var ik = Seven.GetComponent<SevenTableIK>() ?? Seven.gameObject.AddComponent<SevenTableIK>();
            ik.enabled = true; ik.LookPos = catHead; ik.LookW = 0.85f;
            StartCoroutine(TurnHerTo(Cat.transform.position, 0.7f));            // loop 3: she turns to him (an animated turn) before asking
            C01NotListeningShot();
            if (ov != null && ov.Head != null) foreach (var id in new[] { "VEN_C01_05", "VEN_C01_06", "VEN_C01_07" }) LineLook.Check(id, "the flyer (Panther, not listening)", ov.Head, ov.HeadFwdLocal, b1 != null ? b1.transform : null);
            StartCoroutine(FlyerWatch(ov));
            yield return Say("VEN_C01", 5, 5);                                // Are you even listening?
            // 4. a second flyer joins the first; his answer without taking his eyes off them
            var b2 = CopyFlyer("QF70_FlyerSecond", 0.9f);
            if (b2 != null)
            {
                var from2 = hover - side * 4f + Vector3.up * 3f;
                b2.HoverC = hover + side * 0.45f + Vector3.up * 0.2f; b2.HoverR = 0.35f; b2.Hover = true;
                b2.FlyPast(from2, (from2 + b2.HoverC) * 0.5f + Vector3.up * 0.6f, b2.HoverC, 2.2f);
                _c01Flyers.Add(b2.transform);
            }
            yield return Say("VEN_C01", 6, 6);                                // Mm? Yes. Dust. Machinery.
            yield return Say("VEN_C01", 7, 7);                                // Mm-hmm.
            yield return Shot("qf70_03c_after_mm_hmm");
            // 5. the flyers drift off; he finally looks back at her
            foreach (var t in _c01Flyers)
            {
                var vf = t != null ? t.GetComponent<VenusFlyer>() : null; if (vf == null) continue;
                vf.Hover = false; var p0 = t.position; var away = p0 + ax * 9f + side * (vf == b2 ? -6f : 6f) + Vector3.up * 7f;
                vf.Radius = 6f; vf.Height = 4f; vf.Speed = 0.3f;
                vf.FlyPast(p0, (p0 + away) * 0.5f + Vector3.up * 1.5f, away, 3.5f);
            }
            _c01Track = false;
            yield return Wait(0.9f);
            if (ov != null) { ov.LookAt = Head7; ov.EarsForward = 0f; ov.Stalk = 0f; ov.TailTwitch = 0f; }
            yield return Wait(1.4f);
            yield return Shot("qf70_03d_he_looks_back_at_her");
            ik.LookW = 0f;
            if (ov != null) { ov.LookAt = null; ov.LookAbsolute = false; ov.LookUpMax = 35f; ov.LookDownMax = 20f; ov.NeckPitch = 0f; }
            if (added && ov != null) { yield return Wait(0.6f); Destroy(ov); }      // eased back first
            Log($"FLYER WATCH (QF70 3): {_fwSummary}");
        }

        IEnumerator CatLockedOn(CatPoseOverlay ov)
        {
            if (ov == null) yield break;
            ov.LookAbsolute = true; ov.EarsForward = 1f; ov.LookUpMax = 60f; ov.LookDownMax = 35f; ov.NeckPitch = 0.6f;
            float chat = 4.5f;
            while (_c01Track)
            {
                var t = NearestFlyer(ov.Head != null ? ov.Head.position : Cat.transform.position);
                if (t != null)
                {
                    ov.LookAt = t.position;
                    var d = Flat(t.position - Cat.transform.position);              // his body turns to it (after ChapterCat's Update)
                    if (d.sqrMagnitude > 0.01f) Cat.transform.rotation = Quaternion.RotateTowards(Cat.transform.rotation, Quaternion.LookRotation(d), 160f * Time.deltaTime);
                }
                ov.EarToward = null; ov.TailTwitch = 1f; ov.Stalk = 9f;
                chat -= Time.deltaTime;
                if (chat <= 0f && !Dlg.Busy) { chat = 5.5f; AudioKit.Play("cat_chatter", Cat.transform.position + Vector3.up * 0.3f, 0.7f, 0.06f, AudioKit.Bus.Voice, 8f); }
                yield return null;
            }
        }

        IEnumerator TurnHerTo(Vector3 p, float secs)
        {
            var d = Flat(p - P7); if (d.sqrMagnitude < 0.01f) yield break;
            var a = Seven.transform.rotation; var b = Quaternion.LookRotation(d.normalized);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secs) { Seven.transform.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Seven.transform.rotation = b;
        }

        Transform NearestFlyer(Vector3 from)
        {
            Transform best = null; float bd = float.MaxValue;
            foreach (var t in _c01Flyers) { if (t == null) continue; float d = (t.position - from).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            return best;
        }

        string _fwSummary = "not measured";
        /// <summary>FLYER WATCH (QF70 3): for VEN_C01_05-07, the share of frames his head's forward is within 25 deg of a flyer.</summary>
        IEnumerator FlyerWatch(CatPoseOverlay ov)
        {
            var n = new Dictionary<string, int>(); var ok = new Dictionary<string, int>(); var worst = new Dictionary<string, float>();
            while (_c01Track)
            {
                var cur = Dlg.Current != null ? Dlg.Current.Id : null;
                if (cur != null && cur.StartsWith("VEN_C01_0") && ov != null && ov.Head != null)
                {
                    var f = ov.Head.TransformDirection(ov.HeadFwdLocal); float best = 180f;
                    foreach (var t in _c01Flyers) if (t != null) best = Mathf.Min(best, Vector3.Angle(f, t.position - ov.Head.position));
                    n[cur] = (n.TryGetValue(cur, out var a) ? a : 0) + 1;
                    if (best <= 25f) ok[cur] = (ok.TryGetValue(cur, out var o) ? o : 0) + 1;
                    worst[cur] = Mathf.Max(worst.TryGetValue(cur, out var w) ? w : 0f, best);
                }
                yield return null;
            }
            var parts = new List<string>(); bool pass = n.Count > 0;
            foreach (var id in new[] { "VEN_C01_05", "VEN_C01_06", "VEN_C01_07" })
            {
                if (!n.TryGetValue(id, out var nn)) { parts.Add($"{id} not played"); pass = false; continue; }
                int oo = ok.TryGetValue(id, out var q) ? q : 0; float share = oo / (float)nn; if (share < 0.9f) pass = false;
                parts.Add($"{id} {oo}/{nn} frames on a flyer ({share * 100f:0} %, worst {worst[id]:0} deg)");
            }
            _fwSummary = string.Join("; ", parts) + (pass ? " - PASS" : " - FAIL (must be >= 90 % per line)");
        }
    }
}
