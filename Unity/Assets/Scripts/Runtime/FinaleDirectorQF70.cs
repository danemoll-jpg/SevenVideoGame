using System.Collections;
using UnityEngine;
using L = Seven.FinaleLayout;

namespace Seven
{
    /// <summary>
    /// QF70 (6): Dan - "there is no other crystal". FIN_06's Archive run said "Living testimony available." and "Testimony withheld until
    /// all crystals returned.", which read as "go and find another crystal" though all seven are in. The living testimony is 7 herself:
    /// after "Record incomplete." (the camera on the gaps) the archive's light turns to her - a soft scan band passes down over her and a
    /// white light stays on her - and the run is 08a, 09 "A living witness is present.", 10a "Observer: witness to every age. Your memories
    /// were sealed until the seven crystals came home. They have.", and 10 "Permission to preserve and share your memories?" LAST, so her
    /// later "Yes. Share it." answers it. Logs ARCHIVE RUN (QF70 6).
    /// </summary>
    public partial class FinaleDirector
    {
        Light _scanLight; GameObject _scanBand;

        IEnumerator ArchiveRunQF70()
        {
            // 1. "Record incomplete." over the held shot of the gaps (the shot is set by the caller)
            yield return DialogueFraming.Over("the display (the Archive's voice)", SayIds("FIN_06_08a"));
            yield return Shot("f27_the_display_the_gaps");
            // 2. the archive's light turns to her
            var src = L.PlatformAt + Vector3.up * 4.2f;
            var chest = P7 + Vector3.up * 1.15f;
            var side = Vector3.Cross(Vector3.up, Flat(L.PlatformAt - P7).normalized);
            Shoot(P7 + side * 3.0f + Flat(P7 - L.PlatformAt).normalized * 1.2f + Vector3.up * 1.35f, chest, 44f, 0.01f);
            ImageGate.Expect(Seven.transform, "7 under the archive's light", 0f, "qf70_06_");
            var lgo = new GameObject("QF70_ArchiveScanLight"); lgo.transform.position = src;
            _scanLight = lgo.AddComponent<Light>(); _scanLight.type = LightType.Spot; _scanLight.color = Color.white; _scanLight.range = 12f;
            _scanLight.spotAngle = 24f; _scanLight.innerSpotAngle = 12f; _scanLight.intensity = 0f; _scanLight.shadows = LightShadows.None;
            _scanBand = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(_scanBand.GetComponent<Collider>()); _scanBand.name = "QF70_ArchiveScanBand";
            var br = _scanBand.GetComponent<Renderer>(); br.sharedMaterial = Markers.Additive(0.9f); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _scanBand.transform.localScale = new Vector3(0.95f, 0.03f, 0.95f);      // loop 4: thicker + brighter (rc29's first was too faint to see)
            AudioKit.Play("ast_scanner_turn", src, 0.7f, 0f, AudioKit.Bus.Sfx, 30f);
            // the light swings from the display onto her, then the band passes down over her: head -> feet, and back up to her chest
            var from = L.PlatformAt + Vector3.up * 1.2f + Flat(L.PlatformAt - P7).normalized * 2f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                var aim = Vector3.Lerp(from, chest, Mathf.SmoothStep(0f, 1f, t));
                lgo.transform.rotation = Quaternion.LookRotation(aim - src); _scanLight.intensity = Mathf.Lerp(0f, 28f, t);
                _scanBand.transform.position = new Vector3(P7.x, -100f, P7.z); yield return null;
            }
            float top = HerHead.y + 0.12f, bottom = P7.y + 0.03f, mid = P7.y + 1.15f;
            bool shot = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                _scanBand.transform.position = new Vector3(P7.x, Mathf.Lerp(top, bottom, Mathf.SmoothStep(0f, 1f, t)), P7.z);
                if (!shot && t >= 0.4f) { shot = true; StartCoroutine(Shot("qf70_06_the_archive_scans_her")); }     // the band across her body
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { _scanBand.transform.position = new Vector3(P7.x, Mathf.Lerp(bottom, mid, Mathf.SmoothStep(0f, 1f, t)), P7.z); yield return null; }
            Log("ARCHIVE RUN (QF70 6): the archive's light turned to her (scan band over her, head to feet); its light stays on her");
            // 3. the rest of the run with its light on her: 09, 10a, then 10 last
            StartCoroutine(BandFade());
            yield return DialogueFraming.Over("7 under the archive's light (the Archive's voice)", SayIds("FIN_06_09"));      // A living witness is present.
            yield return DialogueFraming.Over("7 under the archive's light (the Archive's voice)", SayIds("FIN_06_10a"));     // Observer: witness to every age. Your memories were sealed ...
            HerFaceCloseUp();
            yield return DialogueFraming.Over("her face, the archive's question (the Archive's voice)", SayIds("FIN_06_10"));   // Permission to preserve and share your memories?
            Log("ARCHIVE RUN (QF70 6): order FIN_06_08a, 09, 10a, 10 - the question last, answered by her 'Yes. Share it.'");
        }
        IEnumerator BandFade()
        {
            var r = _scanBand != null ? _scanBand.GetComponent<Renderer>() : null;
            for (float t = 0f; t < 1f && _scanBand != null; t += Time.deltaTime / 2.5f) { _scanBand.transform.localScale = new Vector3(0.95f + t * 0.4f, 0.03f, 0.95f + t * 0.4f); if (r != null) { var m = r.sharedMaterial; float k = 0.9f * (1f - t); if (m.HasProperty("_Intensity")) m.SetFloat("_Intensity", k); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white * k); } yield return null; }
            if (_scanBand != null) Destroy(_scanBand);
        }
        /// <summary>The archive's light on her goes out with her answer.</summary>
        IEnumerator ScanLightOff()
        {
            if (_scanLight == null) yield break;
            float i0 = _scanLight.intensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { if (_scanLight == null) yield break; _scanLight.intensity = Mathf.Lerp(i0, 0f, t); yield return null; }
            if (_scanLight != null) Destroy(_scanLight.gameObject);
        }
    }
}
