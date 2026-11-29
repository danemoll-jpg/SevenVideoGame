using UnityEngine;

namespace Seven
{
    /// <summary>QF45: a soft white glow that faces the camera (see <see cref="QF45Fx.HaloOn"/>).</summary>
    public class Halo : MonoBehaviour
    {
        public float Size = 0.5f; [System.NonSerialized] public float Strength; public Renderer R;
        Material _m;
        void LateUpdate()
        {
            if (R == null) return;
            bool on = Strength > 0.01f; if (R.enabled != on) R.enabled = on;
            if (!on) return;
            if (_m == null) _m = R.material;
            if (_m.HasProperty("_Intensity")) _m.SetFloat("_Intensity", Strength);
            var c = Camera.main; if (c == null) return;
            var d = c.transform.position - transform.position; float len = d.magnitude;
            transform.rotation = Quaternion.LookRotation(-d / Mathf.Max(0.01f, len), c.transform.up);
            float s = Size * (0.85f + 0.15f * Mathf.Min(2f, Strength)) * Mathf.Clamp(len / 9f, 1f, 2.2f);       // still readable from across a hall
            var p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(s / Mathf.Max(1e-4f, p.x), s / Mathf.Max(1e-4f, p.y), s / Mathf.Max(1e-4f, p.z));
        }
    }
}
