using System;
using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>QF69 (15): Nela's first words come straight into 7's mind with no warning (BIA_02_01, the telepathy treatment), so the
    /// apology that follows has its cause on screen - one cabin shot of her face: a start, a hand to her temple, a quick look round
    /// the cabin, Panther's ears up; her "Oh! Hello." still startled. Then the approach goes back to the exterior shots (QF51 2).</summary>
    public partial class Chapter1Aboard
    {
        IEnumerator NelaStartle(Func<bool> helloDone)
        {
            Win(true); CutPilot("her");
            yield return new WaitForSeconds(0.35f);
            var r = PilotRight; var f = PilotFwd; var head = PilotHead;
            if (_catPose != null) _catPose.EarsForward = 1f;
            int looks = 0; float t0 = Time.time;
            if (_ik != null)
            {
                _ik.RightPos = head + r * 0.1f + f * 0.06f + Up * 0.04f;      // her fingertips to her right temple
                _ik.RightW = 1f;
                _ik.LookW = 1f;
            }
            if (DemoBoot.CaptureDir != null) Cap?.Log("BIA_02 STARTLE (QF69 15): Nela speaks into her mind - 7 starts, hand to her temple, looks round the cabin; Panther's ears up");
            bool shot = false;
            var lookAt = new[] { head + r * 2.5f + f * 1.0f, head - r * 2.5f + f * 0.8f + Up * 0.3f, head + f * 3f + Up * 0.2f };
            for (float t = 0f; (!helloDone() || t < 1.6f) && t < 14f; t += Time.deltaTime)
            {
                int k = Mathf.Min(lookAt.Length - 1, (int)(t / 0.7f));
                if (_ik != null) { _ik.LookPos = lookAt[k]; if (k + 1 > looks) looks = k + 1; }
                if (_ik != null && t > 2.4f) _ik.RightW = 0f;                  // the hand comes down once the surprise passes
                if (!shot && t > 0.6f) { shot = true; yield return ShotV("bq69_15_7_startles_at_nelas_voice"); }
                yield return null;
            }
            if (_ik != null) { _ik.RightW = 0f; _ik.LookW = 0f; }
            if (_catPose != null) _catPose.EarsForward = 0f;
            if (DemoBoot.CaptureDir != null) Cap?.Log($"BIA_02 STARTLE (QF69 15): {looks} glances round the cabin over {Time.time - t0:0.0} s, hand released");
        }
    }
}
