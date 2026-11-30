using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (16): the one landing guide for the guided descents (FIN_01's service berth, CAT_01's public berth): a ring round the pad and
    /// a thin beam over it. It is there for landing only: on while the player guides the craft down, its brightness fading with
    /// the craft's distance to nothing at <see cref="None"/> metres - never on in an approach or space shot, so no glow or bloom far off.
    /// </summary>
    public class LandingRing : MonoBehaviour
    {
        /// <summary>Full brightness within this distance of the pad (m), none beyond.</summary>
        public float Full = 200f, None = 330f;
        /// <summary>The craft being guided down (null = not landing: off).</summary>
        public Transform Craft;
        public float Level { get; private set; }
        Renderer[] _r; float[] _k; MaterialPropertyBlock _b;

        public static LandingRing Build(string name, Vector3 at)
        {
            var go = new GameObject(name); go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = Markers.RingMesh(9f, 10.5f, 0f);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Markers.Additive(1.4f); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beam.GetComponent<Collider>()); beam.name = name + "_Beam";
            beam.transform.SetParent(go.transform, false); beam.transform.localPosition = Vector3.up * 40f; beam.transform.localScale = new Vector3(1.2f, 40f, 1.2f);
            var br = beam.GetComponent<Renderer>(); br.sharedMaterial = Markers.Additive(0.35f); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<LandingRing>(); l._r = new Renderer[] { mr, br }; l._k = new[] { 1.4f, 0.35f }; l._b = new MaterialPropertyBlock(); l.Apply();
            return l;
        }
        void LateUpdate() => Apply();
        void Apply()
        {
            if (_r == null) return;
            float d = Craft != null ? Vector3.Distance(Craft.position, transform.position) : float.MaxValue;
            Level = Craft != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(None, Full, d)) : 0f;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 4f);
            for (int i = 0; i < _r.Length; i++)
            {
                if (_r[i] == null) continue;
                bool on = Level > 0.01f; if (_r[i].enabled != on) _r[i].enabled = on;
                if (on) { _b.SetFloat("_Intensity", _k[i] * Level * pulse); _r[i].SetPropertyBlock(_b); }
            }
        }
    }
}
