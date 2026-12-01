using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (20): 7 lifts the trophy off the podium, carries it and sets it down - the real one, always on screen. Until rc10 it was
    /// switched off at the podium and back on at the planters. Her right hand is under its base, her left round its stem (both measured
    /// on its own mesh); it leans across her, so her face stays clear. After the walk clip, so her legs keep stepping.
    /// </summary>
    [DefaultExecutionOrder(270)]
    public class TrophyCarry : MonoBehaviour
    {
        public Transform Trophy;
        [System.NonSerialized] public float Grip, Carry, Lean;
        float _g, _lean; Vector3 _fromP; Quaternion _fromR = Quaternion.identity; Animator _an; Transform _stem, _base; HandHold.Surface _sStem, _sBase;
        float _stemH, _stemR, _baseR;
        public static int Frames; public static float WorstGap, MaxStep; static Vector3 _lastP; static bool _hasLast, _report;
        public static bool Lifted, SetDownDone;

        public static TrophyCarry On(GameObject seven, Transform trophy)
        {
            var c = seven.GetComponent<TrophyCarry>() ?? seven.AddComponent<TrophyCarry>(); c.Use(trophy);
            if (DemoBoot.CaptureDir != null && !_report) { _report = true; QF48Watch.Extra.Add(Summary); }
            return c;
        }
        void Use(Transform t)
        {
            if (Trophy == t && _stem != null) return; Trophy = t;
            // its own shape: the base's radius, and the stem = the slimmest part between a fifth and three fifths of its height
            var Sph = t.Find("Sphere"); var pts = new List<Vector3>(); float h = 0f;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || Sph != null && mf.transform.IsChildOf(Sph)) continue;
                var m = t.worldToLocalMatrix * mf.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) { var p = m.MultiplyPoint3x4(v); pts.Add(p); h = Mathf.Max(h, p.y); }
            }
            float k = t.lossyScale.y; _baseR = 0.12f; _stemH = 0.3f * h; _stemR = 0.05f; float best = 9f;
            float Rad(float y0, float y1) { float r = 0f; foreach (var p in pts) if (p.y >= y0 && p.y < y1) r = Mathf.Max(r, new Vector2(p.x, p.z).magnitude); return r; }
            if (pts.Count > 10)
            {
                _baseR = Rad(0f, 0.08f * h);
                for (float y = 0.2f * h; y < 0.55f * h; y += 0.03f * h) { float r = Rad(y, y + 0.05f * h); if (r > 0.004f && r < best) { best = r; _stemH = y + 0.025f * h; _stemR = r; } }
            }
            _stemR *= k; _baseR *= k;
            _stem = new GameObject("TrophyStemGrip").transform; _stem.SetParent(t, false); _stem.localPosition = Vector3.up * _stemH;
            _base = new GameObject("TrophyBaseGrip").transform; _base.SetParent(t, false); _base.localPosition = Vector3.up * (0.05f / k);
            _sStem = new HandHold.Surface(_stem, _stemR); _sBase = new HandHold.Surface(_base, 0.05f);
            Debug.Log($"[Seven] trophy (QF48 20): {h * k:0.00} m tall, base radius {_baseR * 100f:0} cm, the stem {_stemR * 100f:0.0} cm at {_stemH * k:0.00} m");
        }
        void CarryPose(out Vector3 p, out Quaternion r)
        {
            var f = transform.forward; var rt = transform.right; float bob = _an != null ? 0.5f * (Hips() - 0.95f) : 0f;
            p = transform.position + rt * 0.13f + f * (0.27f + Mathf.Min(_baseR, 0.16f) * 0.5f) + Vector3.up * (0.83f + Mathf.Clamp(bob, -0.06f, 0.06f));
            r = Quaternion.LookRotation(f) * Quaternion.Euler(0f, 0f, 27f) * Quaternion.Euler(14f, 180f, 0f);
        }
        float Hips() { var h = _an.GetBoneTransform(HumanBodyBones.Hips); return h != null ? h.position.y - transform.position.y : 0.95f; }

        void LateUpdate()
        {
            if (_an == null) _an = GetComponentInChildren<Animator>(); if (_an == null || !_an.isHuman || Trophy == null || !Trophy.gameObject.activeInHierarchy) return;
            float dt = Time.deltaTime; _g = Mathf.MoveTowards(_g, Grip, dt * 1.8f); _lean = Mathf.MoveTowards(_lean, Lean, dt * 40f);
            if (_lean > 0.1f)
                foreach (var (b, w) in new[] { (HumanBodyBones.Spine, 0.55f), (HumanBodyBones.Chest, 0.45f) }) { var t = _an.GetBoneTransform(b); if (t != null) t.rotation = Quaternion.AngleAxis(_lean * w, transform.right) * t.rotation; }
            if (Carry > 0.001f) { CarryPose(out var cp, out var cr); float u = Mathf.SmoothStep(0f, 1f, Carry); Trophy.SetPositionAndRotation(Vector3.Lerp(_fromP, cp, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.12f, Quaternion.Slerp(_fromR, cr, u)); }
            if (_g > 0.001f)
            {
                float w = Mathf.SmoothStep(0f, 1f, _g); var f = transform.forward; var rt = transform.right; var up = Trophy.up;
                // while it stands on something the right hand holds the side of the base; once it is up, it is under it
                float under = Mathf.Clamp01(Carry * 3f);
                HandHold.CupHand(_an, transform, true, _sBase, Vector3.Slerp(rt * 0.8f + up * 0.6f - f * 0.1f, -up + rt * 0.1f, under), f * 0.9f - rt * 0.4f, w);
                HandHold.CupHand(_an, transform, false, _sStem, -rt * 0.85f - f * 0.35f + up * 0.05f, f + rt * 0.25f + up * 0.1f, w);
            }
            if (DemoBoot.CaptureDir != null && Carry > 0.999f && _g > 0.99f && Time.frameCount % 4 == 0)
            {
                Frames++;
                foreach (var right in new[] { false, true })
                    if (HandHold.Palm(_an, right, out var pc, out _, out _)) WorstGap = Mathf.Max(WorstGap, Mathf.Abs((right ? _sBase : _sStem).Dist(pc)));
            }
            if (DemoBoot.CaptureDir != null && Lifted && !SetDownDone) { if (_hasLast) MaxStep = Mathf.Max(MaxStep, (Trophy.position - _lastP).magnitude); _lastP = Trophy.position; _hasLast = true; }
        }
        /// <summary>The camera cuts now and she is placed with it: not a jump.</summary>
        public void Cut() => _hasLast = false;
        /// <summary>From where it stands into her arms.</summary>
        public IEnumerator Lift()
        {
            _fromP = Trophy.position; _fromR = Trophy.rotation; Carry = 0f; Grip = 1f; Lean = 26f; _hasLast = false;
            for (float t = 0f; t < 1.0f; t += Time.deltaTime) yield return null;
            AudioKit.Play("release_click", Trophy.position, 0.5f); Lifted = true; SetDownDone = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { Carry = t; Lean = 26f * (1f - t); yield return null; }
            Carry = 1f; Lean = 0f;
        }
        /// <summary>Out of her arms onto a spot (its standing place there).</summary>
        public IEnumerator SetDown(Vector3 at, Quaternion rot)
        {
            _fromP = at; _fromR = rot;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f) { Carry = 1f - t; Lean = 26f * t; yield return null; }
            Carry = 0f; Trophy.SetPositionAndRotation(at, rot);
            AudioKit.Play("release_click", at, 0.6f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) yield return null;
            Grip = 0f; Lean = 0f; SetDownDone = true;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) yield return null;
        }
        static string Summary() => !Lifted ? null : $"TROPHY CARRIED (QF48 20): lifted off the podium and {(SetDownDone ? "set down at the planters" : "NOT set down")}, in her hands in between ({Frames} samples, worst palm gap {WorstGap * 100f:0.0} cm), the biggest step of the trophy in one frame {MaxStep:0.00} m - {(SetDownDone && Frames > 10 && WorstGap < 0.06f && MaxStep < 1.0f ? "PASS" : "FAIL")}";
    }
}
