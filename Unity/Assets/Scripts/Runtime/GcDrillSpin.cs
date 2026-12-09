using UnityEngine;

namespace Seven
{
    /// <summary>QF64 (5): the Tunneler's drill cone on his racing rig turns about its own axis (this pivot's +z, from the cone's base to its
    /// tip) with his speed - one way, never reversing (QF30 5's rule for his drill); idling slowly on the grid and in the showroom.</summary>
    public class GcDrillSpin : MonoBehaviour
    {
        public float IdleRpm = 40f, RpmPerMs = 7f;
        /// <summary>QF64 (5): a story scene drives the cone itself (rpm; below 0 = from the racer's speed).</summary>
        public float Rpm = -1f;
        GcRacer _r; float _a; Quaternion _base;
        void Start() { _r = GetComponentInParent<GcRacer>(); _base = transform.localRotation; }
        void LateUpdate()
        {
            float v = _r != null ? Mathf.Max(0f, _r.V) : 0f; float rpm = Rpm >= 0f ? Rpm : IdleRpm + v * RpmPerMs;
            _a = (_a + rpm * 6f * Time.deltaTime) % 360f;
            transform.localRotation = _base * Quaternion.AngleAxis(_a, Vector3.forward);
        }
    }
}
