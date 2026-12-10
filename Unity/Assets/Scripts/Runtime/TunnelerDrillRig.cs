using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF64 (5, Dan): the Tunneler's own drill rig in the story (Dan's art -> Meshy -> the same model as his Grand Circuit racer):
    /// Europa §11 he boards it across the sealed window and it bores away into the ice wall; the finale FIN_08 it bores in through the
    /// side bay's back wall with him at its levers, he steps down onto his mining craft and the rig stays parked as scenery.
    /// Built by FightDemoBuilder.StoryDrillRig (its Stand / the DrillCone pivot / the spray at the nose).
    /// </summary>
    public class TunnelerDrillRig : MonoBehaviour
    {
        public Transform Stand, Nose;
        public GcDrillSpin Cone;
        public ParticleSystem Spray;
        /// <summary>His height standing at the levers as a share of the rig's length (the Grand Circuit's: 2.1 m on 5.2 m).</summary>
        public const float HeightShare = 0.4f;
        /// <summary>The rig's length as built (m, along +z).</summary>
        public float Length = 5.2f;

        /// <summary>Sizes the rig to him: he stands HeightShare of its length tall at its levers.</summary>
        public void Fit(Transform him, float maxLength = 9f)
        {
            float h = Height(him); if (h < 0.5f) return;
            float k = Mathf.Min(h / HeightShare, maxLength) / Mathf.Max(0.5f, Length);
            transform.localScale = Vector3.one * k; Length *= k;
            Debug.Log($"[Seven] TUNNELER RIG (QF64 5): sized to him - he is {h:0.00} m, the rig {Length:0.0} m long (scale {k:0.00})");
        }
        static float Height(Transform t)
        {
            if (t == null) return 0f; var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return 0f;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b.size.y;
        }

        Transform _homeParent; Vector3 _homePos; Quaternion _homeRot; Vector3 _homeScale;
        /// <summary>He stands at the levers (facing the way the rig drives). Remembers where he came from for StepDown.</summary>
        public void Board(Transform him)
        {
            if (him == null || Stand == null) return;
            _homeParent = him.parent; _homePos = him.localPosition; _homeRot = him.localRotation; _homeScale = him.localScale;
            var ws = him.lossyScale; him.SetParent(Stand, false);
            var ps = Stand.lossyScale; him.localScale = new Vector3(ws.x / ps.x, ws.y / ps.y, ws.z / ps.z);
            him.localPosition = Vector3.zero; him.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
        }
        /// <summary>Back where he was before Board (the finale: his mining craft's deck) - only ever behind a camera cut.</summary>
        public void StepDown(Transform him)
        {
            if (him == null || _homeParent == null) return;
            him.SetParent(_homeParent, false); him.localPosition = _homePos; him.localRotation = _homeRot; him.localScale = _homeScale;
        }

        /// <summary>QF65: his work lamps - a white flood over the cone (it lights the face it bores into) and a small lamp over the levers
        /// (him) - on while it bores, then dimmed. Monochrome white, no shadows; sized to the rig.</summary>
        Light _flood, _cab;
        public void WorkLamps(bool on, float dim = 1f)
        {
            float k = Mathf.Max(1f, Length / 6f);
            if (_flood == null)
            {
                _flood = new GameObject("WorkFlood").AddComponent<Light>(); _flood.transform.SetParent(transform, false);
                _flood.type = LightType.Spot; _flood.color = Color.white; _flood.spotAngle = 70f; _flood.shadows = LightShadows.None;
                var at = Nose != null ? transform.InverseTransformPoint(Nose.position) : new Vector3(0f, 1f, Length * 0.5f);
                _flood.transform.localPosition = new Vector3(0f, at.y + 1.6f * k / transform.lossyScale.y, at.z - 1.2f * k / transform.lossyScale.z);
                _flood.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                _cab = new GameObject("WorkCab").AddComponent<Light>(); _cab.transform.SetParent(Stand != null ? Stand : transform, false);
                _cab.type = LightType.Point; _cab.color = Color.white; _cab.shadows = LightShadows.None;
                _cab.transform.position = (Stand != null ? Stand.position : transform.position) + transform.up * 3.4f * k + transform.forward * 0.6f * k;
            }
            _flood.range = 16f * k; _cab.range = 5f * k;
            _flood.intensity = on ? 7f : 7f * dim; _cab.intensity = on ? 2.2f : 2.2f * dim;
            _flood.enabled = on || dim > 0f; _cab.enabled = on || dim > 0f;
        }

        /// <summary>The drill spins up (and down at the end), ice / stone spraying from the nose, the rig driven from a to b over secs.
        /// shake = the camera's shake while it grinds; onWall(t) is told when the nose reaches wallAt (along the drive).</summary>
        public IEnumerator Bore(Vector3 a, Vector3 b, float secs, float spinUp = 0.8f, float stopRpm = 30f, float wallAlong = -1f, System.Action onWall = null)
        {
            if (Cone != null) Cone.Rpm = 40f;
            WorkLamps(true);
            AudioKit.Play("drill_grind_rock", Nose != null ? Nose.position : transform.position, 1f, 0f, AudioKit.Bus.Sfx, 60f);
            for (float t = 0f; t < spinUp; t += Time.deltaTime) { if (Cone != null) Cone.Rpm = Mathf.Lerp(40f, 520f, t / spinUp); yield return null; }
            if (Spray != null) Spray.Play(true);
            bool hit = false; var face = Quaternion.LookRotation(b - a == Vector3.zero ? transform.forward : (b - a).normalized, Vector3.up);
            transform.rotation = face;
            var fit = BoreFit.Begin(this, a, b);              // QF69 (9): the rig (and him) vs the opening, every frame - BORE FIT
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.1f, secs))
            {
                float u = Mathf.SmoothStep(0f, 1f, t); transform.position = Vector3.Lerp(a, b, u) + Random.insideUnitSphere * 0.015f;
                if (!hit && wallAlong >= 0f && Vector3.Distance(a, b) * u + Length * 0.5f >= wallAlong) { hit = true; CameraShake.Quake(0.5f, 1.2f); onWall?.Invoke(); }
                fit?.Step();
                yield return null;
            }
            transform.position = b;
            fit?.Step(); fit?.End();
            if (Spray != null) Spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { if (Cone != null) Cone.Rpm = Mathf.Lerp(520f, stopRpm, t / 0.7f); yield return null; }
            if (Cone != null) Cone.Rpm = stopRpm;
            WorkLamps(false, 0.35f);
            Debug.Log($"[Seven] TUNNELER RIG (QF64 5): bored {Vector3.Distance(a, b):0.0} m in {secs:0.0} s, the cone spun up and down about its own axis{(wallAlong >= 0f ? $", the nose reached the wall: {hit}" : "")}");
        }
    }
}
