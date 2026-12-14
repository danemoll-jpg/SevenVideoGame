using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    public partial class Chapter1Director
    {
        /// <summary>QF75 (4) - Dan: "What is that light?" is said while nothing is there to see. Why: the guide's first light was placed six
        /// metres along the way, and here the way goes up the cracked wall: it hung behind the wall. Now its first appearance is a short
        /// shot of its own: it comes down over the wall in front of her, hangs there while he asks, and goes up over the edge on her
        /// "it's going where we need to go". Then she has control and the ordinary lights lead on the same way.</summary>
        IEnumerator FirstLight()
        {
            yield return Cutscene(true);
            var stand = new Vector3(16.5f, 0f, 1.75f); Seven.Place(stand, Vector3.back); Seven.Lock(true);
            for (float t = 0f; t < 1f && _guide == null; t += Time.deltaTime) yield return null;
            Vector3 over = new Vector3(16.1f, 3.35f, -0.75f), near = new Vector3(16.15f, 1.85f, 0.15f), gone = new Vector3(16.5f, 3.5f, -1.5f);
            var orb = _guide != null ? GuideOrb.Mark(_guide, over) : null; var at = over;
            if (orb != null) { var mk = orb.GetComponent<GuideOrbMark>(); if (mk != null) mk.enabled = false; orb.transform.localScale = Vector3.one * 0.3f; }      // (from this near its full size covered the wall)
            void Put(Vector3 p) { at = p; if (orb != null && Cam != null) orb.transform.rotation = Quaternion.LookRotation(orb.transform.position - Cam.transform.position); if (orb != null) orb.transform.position = p + Vector3.up * 0.04f * Mathf.Sin(Time.time * 1.6f); }
            var cam = Cam.GetComponent<Camera>(); var head = stand + Vector3.up * 1.55f; var look = new Vector3(16.35f, 1.75f, 0.4f);
            var l = new List<Vector3>();
            foreach (var b in new[] { 1.5f, 1.9f, 2.4f }) foreach (var sd in new[] { 0.6f, 0.85f, -0.6f, -0.85f }) foreach (var up in new[] { 1.45f, 1.7f })
            {
                var c = stand + new Vector3(sd, up, b);
                if (ChapterCamera.ClearLine(c, near) && ChapterCamera.ClearLine(c, over + Vector3.down * 0.3f) && ChapterCamera.ClearLine(c, head) && !RideProbe.Overlap(c, 0.25f, null, null, false)) l.Add(c);
            }
            if (l.Count == 0) l.Add(stand + new Vector3(0.75f, 1.55f, 1.6f));
            Cam.Subjects.Clear(); ViewPick.Pick(cam, l, look, 56f, out var pos, out _);
            Cam.Shot(pos, look, 0.01f, true, 56f);
            var ik = Seven.gameObject.GetComponent<SevenTableIK>(); if (ik != null) { ik.enabled = true; ik.LookPos = near; ik.LookW = 0.6f; }
            AudioKit.Play("energy_point", near, 0.35f, 0f, AudioKit.Bus.Sfx, 12f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { Put(Vector3.Lerp(over, near, Mathf.SmoothStep(0f, 1f, t))); yield return null; }
            foreach (var id in new[] { "s04_G1_cat", "s04_G2_7" }) SubjectLook.Set(id, "the guide light's first appearance", () => at, 0.6f);
            bool said = false; IEnumerator First() { yield return DialogueFraming.Over("the guide light in front of her", Dlg.PlayIds("s04_G1_cat")); said = true; }
            StartCoroutine(First());
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { Put(near); yield return null; }
            ImageGate.ExpectPoint(near, "the guide light, in view on 'What is that light?'", 0f, "qf75_04a");
            var shot = StartCoroutine(Shot("qf75_04a_what_is_that_light"));
            while (!said) { Put(near); yield return null; }
            yield return shot;
            said = false; IEnumerator Second() { yield return DialogueFraming.Over("the guide light going up over the wall", Dlg.PlayIds("s04_G2_7")); said = true; }
            StartCoroutine(Second());
            for (float t = 0f; !said || t < 2.2f; t += Time.deltaTime) { Put(Vector3.Lerp(near, gone, Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 1.7f))); yield return null; }
            if (orb != null) Destroy(orb);
            if (ik != null) ik.LookW = 0f;
            yield return Cutscene(false); Cam.SnapBehind();
            yield return Dlg.PlayIds("s04_G3_cat");                                 // Then I suppose we follow it.
        }
    }
}
