using UnityEngine;

namespace Seven
{
    /// <summary>QF48 (6): a copy of the guide's orb that marks one place: it faces the camera, grows with distance, pulses gently.</summary>
    public class GuideOrbMark : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            transform.localScale = Vector3.one * Mathf.Max(0.6f, d * 0.03f) * (1f + 0.06f * Mathf.Sin(Time.time * 3.1f));
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
