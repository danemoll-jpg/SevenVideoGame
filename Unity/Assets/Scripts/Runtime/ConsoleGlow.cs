using UnityEngine;

namespace Seven
{
    /// <summary>QF45 (6): the states of one of Tunneler's terminals - idle (a dim picture, its lamp low), the objective (the picture
    /// and lamp pulse), done (steady and bright), off (dark). The director sets <see cref="Now"/>.</summary>
    public class ConsoleGlow : MonoBehaviour
    {
        public enum State { Idle, Objective, Done, Off }
        public Renderer Screen, Lamp; public Light Light;
        [System.NonSerialized] public State Now = State.Idle;
        float _k = 0.25f; Material _sm, _lm;
        void Update()
        {
            float want = Now == State.Off ? 0f : Now == State.Done ? 1.1f : Now == State.Objective ? 0.75f + 0.55f * Mathf.Sin(Time.time * 3.4f) : 0.25f;
            _k = Mathf.MoveTowards(_k, want, Time.deltaTime * 2.5f);
            if (Screen != null) { if (_sm == null) _sm = Screen.material; _sm.SetColor("_EmissionColor", Color.white * _k); _sm.SetFloat("_Bright", Now == State.Off ? 0.05f : 0.5f); }
            if (Lamp != null) { if (_lm == null) { _lm = Lamp.material; _lm.EnableKeyword("_EMISSION"); } _lm.SetColor("_EmissionColor", Color.white * (0.3f + _k * 1.4f)); }
            if (Light != null) Light.intensity = 0.25f + _k * 0.9f;
        }
        /// <summary>The terminal nearest to a place (within reach of an interaction there).</summary>
        public static ConsoleGlow Near(Vector3 at, float r = 2.4f)
        {
            ConsoleGlow best = null;
            foreach (var c in FindObjectsByType<ConsoleGlow>(FindObjectsSortMode.None)) { float d = Vector3.Distance(c.transform.position, at); if (d < r) { r = d; best = c; } }
            return best;
        }
    }
}
