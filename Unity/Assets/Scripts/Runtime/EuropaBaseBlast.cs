using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (10, Dan: "a much bigger base explosion, seen from a safe distance"): the parts of Tunneler's base seen from outside (its
    /// superstructure - the core stack, the habitat drums, the masts anchoring it to the ice ceiling: FightDemoBuilderEuropaQF69) and the
    /// blast's own pieces, all hidden until it blows: the flash, the chain of secondary flashes, the expanding shockwave ring (a flat
    /// ring of churned water and light + a band of light round its edge), the cracks running across the ice ceiling. Driven by
    /// <see cref="EuropaDirector"/> (the staging, the camera, the bike); this only moves what is drawn. Monochrome: white light only.
    /// Nobody is in it (the Scree are on the transports, Tunneler has drilled away).
    /// </summary>
    public class EuropaBaseBlast : MonoBehaviour
    {
        public Transform Core;                    // the base's core (where it blows)
        public Transform[] Pieces;                // the superstructure: they lean, sink and drift apart as it breaks up
        public Renderer[] CoreLights;             // the stack's lit bands (dark after the blast)
        public Transform Flash; public Light FlashLight;
        public Transform[] Bursts;                // secondary flashes along the structure
        public Transform Ring; public Light RingLight;
        public GameObject[] Cracks;               // the ice ceiling cracking above the base (shown one after another)

        Vector3[] _p0; Quaternion[] _r0;
        void Awake()
        {
            if (Pieces != null) { _p0 = new Vector3[Pieces.Length]; _r0 = new Quaternion[Pieces.Length]; for (int i = 0; i < Pieces.Length; i++) if (Pieces[i] != null) { _p0[i] = Pieces[i].position; _r0[i] = Pieces[i].rotation; } }
            Hide();
        }
        public void Hide()
        {
            foreach (var t in new[] { Flash, Ring }) if (t != null) t.gameObject.SetActive(false);
            if (Bursts != null) foreach (var b in Bursts) if (b != null) b.gameObject.SetActive(false);
            if (Cracks != null) foreach (var c in Cracks) if (c != null) c.SetActive(false);
            if (FlashLight != null) FlashLight.intensity = 0f; if (RingLight != null) RingLight.intensity = 0f;
        }
        public Vector3 CorePos => Core != null ? Core.position : transform.position;

        /// <summary>The blinding flash: a halo (faces the camera) that swells and fades, the light blown out.</summary>
        public IEnumerator FlashOut(Camera cam, float secs = 1.6f)
        {
            if (Flash == null) yield break;
            Flash.gameObject.SetActive(true); Flash.position = CorePos;
            for (float t = 0f; t < secs; t += Time.deltaTime)
            {
                float u = t / secs;
                Flash.localScale = Vector3.one * (u < 0.55f ? Mathf.Lerp(40f, 150f, Mathf.Sqrt(u / 0.55f)) : Mathf.Lerp(150f, 0.01f, (u - 0.55f) / 0.45f));
                if (cam != null) Flash.rotation = Quaternion.LookRotation(Flash.position - cam.transform.position);
                if (FlashLight != null) FlashLight.intensity = Mathf.Lerp(60f, 0f, u);
                yield return null;
            }
            Flash.gameObject.SetActive(false); if (FlashLight != null) FlashLight.intensity = 0f;
        }

        /// <summary>One secondary flash at a piece of the structure.</summary>
        public IEnumerator Burst(int i, Vector3 at, Camera cam, float size)
        {
            if (Bursts == null || Bursts.Length == 0) yield break;
            var b = Bursts[i % Bursts.Length]; if (b == null) yield break;
            b.gameObject.SetActive(true); b.position = at;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float u = t / 0.9f; b.localScale = Vector3.one * size * Mathf.Sin(Mathf.Min(1f, u * 1.6f) * Mathf.PI * 0.5f) * (1f - u * u);
                if (cam != null) b.rotation = Quaternion.LookRotation(b.position - cam.transform.position);
                yield return null;
            }
            b.gameObject.SetActive(false);
        }

        /// <summary>The structure breaking up from the inside: each piece leans, sinks and drifts off the core (u 0..1).</summary>
        public void BreakUp(float u)
        {
            if (Pieces == null || _p0 == null) return;
            for (int i = 0; i < Pieces.Length; i++)
            {
                var p = Pieces[i]; if (p == null) continue;
                float k = Mathf.Clamp01(u * 1.3f - i * 0.05f); k = k * k * (3f - 2f * k);
                var away = _p0[i] - CorePos; away.y = 0f; away = away.sqrMagnitude > 1f ? away.normalized : Vector3.right;
                p.SetPositionAndRotation(_p0[i] + away * 9f * k + Vector3.down * (6f + i * 2f) * k,
                    _r0[i] * Quaternion.AngleAxis((12f + i * 5f) * k, Vector3.Cross(Vector3.up, away)));
            }
            if (CoreLights != null) foreach (var r in CoreLights) if (r != null) r.enabled = u < 0.02f;
        }

        /// <summary>The shockwave ring at radius r (m) round the core, at the given brightness (0..1); its light on the front nearest 'toward'.</summary>
        public void RingAt(float r, float bright, Vector3 toward, float height = 30f)
        {
            if (Ring == null) return;
            Ring.gameObject.SetActive(bright > 0.01f);
            Ring.position = new Vector3(CorePos.x, toward.y, CorePos.z);
            Ring.localScale = new Vector3(r, height * Mathf.Lerp(0.6f, 1f, bright), r);
            foreach (var rd in Ring.GetComponentsInChildren<Renderer>()) { var mp = new MaterialPropertyBlock(); rd.GetPropertyBlock(mp); mp.SetFloat("_Intensity", 1.8f * bright); rd.SetPropertyBlock(mp); }
            if (RingLight != null)
            {
                var d = toward - Ring.position; d.y = 0f; d = d.sqrMagnitude > 1e-3f ? d.normalized : Vector3.forward;
                RingLight.transform.position = Ring.position + d * r; RingLight.intensity = 14f * bright;
            }
        }

        /// <summary>The cracks across the ice ceiling: the first n shown.</summary>
        public void CracksTo(int n) { if (Cracks == null) return; for (int i = 0; i < Cracks.Length; i++) if (Cracks[i] != null) Cracks[i].SetActive(i < n); }
    }
}
