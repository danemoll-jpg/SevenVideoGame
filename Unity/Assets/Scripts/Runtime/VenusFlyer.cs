using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>Round 11 — small pale gliding shapes high in the haze over the landing platform (C01: the cat's head
    /// follows them).</summary>
    public class VenusFlyer : MonoBehaviour
    {
        public Vector3 Centre; public float Radius = 30f, Height = 40f, Speed = 0.12f, Phase;
        /// <summary>Round 13 (0i): small birds flap (wing beats, then a glide); 0 = the old gliders.</summary>
        public float Flap;
        Vector3 _scale0; bool _init;
        /// <summary>QF64 (3): Dan's flyer model - its two wing pairs on pivots at their roots (the builder's WingL / WingR): beaten about
        /// the body's long axis instead of the old kites' squash.</summary>
        Transform _wl, _wr; Quaternion _wl0, _wr0;
        bool Wings => _wl != null && _wr != null;
        void Beat(float beat)
        {
            if (Wings)
            {
                float a = 38f * beat + 6f;                                    // + up, a little dihedral at rest
                _wl.localRotation = _wl0 * Quaternion.AngleAxis(-a, Vector3.forward); _wr.localRotation = _wr0 * Quaternion.AngleAxis(a, Vector3.forward);
                return;
            }
            transform.localScale = new Vector3(_scale0.x * (0.55f + 0.45f * Mathf.Abs(beat)), _scale0.y + _scale0.x * 0.35f * beat, _scale0.z);
        }
        /// <summary>QF55 (5): a scripted fly-past (a quadratic curve a -> b -> c over PathDur s), then it circles Centre low.</summary>
        public Vector3 PathA, PathB, PathC; public float PathDur, PathT = -1f;
        public void FlyPast(Vector3 a, Vector3 b, Vector3 c, float secs) { PathA = a; PathB = b; PathC = c; PathDur = secs; PathT = 0f; transform.position = a; }
        void Update()
        {
            if (!_init)
            {
                _init = true; _scale0 = transform.localScale; _wl = transform.Find("WingL"); _wr = transform.Find("WingR");
                if (Wings) { _wl0 = _wl.localRotation; _wr0 = _wr.localRotation; }
            }
            if (PathT >= 0f && PathT < 1f)
            {
                PathT = Mathf.Min(1f, PathT + Time.deltaTime / Mathf.Max(0.1f, PathDur)); float u = PathT;
                var q = (1 - u) * (1 - u) * PathA + 2f * (1 - u) * u * PathB + u * u * PathC;
                float beat0 = Mathf.Sin(Time.time * Mathf.Max(Flap, 4f) * 6.283f);
                Beat(beat0);
                // QF55 (5): the flat kites were banked toward the camera (invisible edge-on); Dan's flyer has a body: it flies level
                var cm = Camera.main; var up = cm != null && !Wings ? (cm.transform.position - q).normalized : Vector3.up;
                var fw = q - transform.position; if (fw.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.LookRotation(fw, Vector3.Slerp(Vector3.up, up, Wings ? 0f : 0.8f));
                transform.position = q;
                if (PathT >= 1f) { Centre = PathC - new Vector3(Mathf.Cos(Phase + Time.time * Speed) * Radius, Height, Mathf.Sin(Phase + Time.time * Speed) * Radius * 0.6f); }
                return;
            }
            if (Flap > 0f)
            {
                float cyc = Mathf.Repeat(Time.time * 0.35f + Phase, 1f);
                float beat = cyc < 0.55f ? Mathf.Sin(Time.time * Flap * 6.283f) : 0.15f;
                Beat(beat);
            }
            else if (Wings) Beat(0.12f + 0.08f * Mathf.Sin(Time.time * 0.7f + Phase));   // the high gliders: wings held out, a slow drift
            float a = Phase + Time.time * Speed;
            var p = Centre + new Vector3(Mathf.Cos(a) * Radius, Height + 3f * Mathf.Sin(a * 3.1f), Mathf.Sin(a) * Radius * 0.6f);
            var fwd = (p - transform.position); if (fwd.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(a * 2f));
            transform.position = p;
        }
    }
}
