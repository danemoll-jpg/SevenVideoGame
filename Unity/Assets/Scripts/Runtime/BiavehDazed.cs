using UnityEngine;

namespace Seven
{
    /// <summary>QF46 (9) - the disoriented resident of BIA_03: standing still, head bowed, one hand at the temple, swaying a little (after
    /// the clip; eased in and out). It replaces the "kneel" clip, which held the whole body in the air.</summary>
    [DefaultExecutionOrder(90)]
    public class BiavehDazed : MonoBehaviour
    {
        Animator _a; float _w, _to;
        public static void On(MarsFolk who, bool on)
        {
            if (who == null) return;
            var d = who.GetComponent<BiavehDazed>(); if (d == null) { if (!on) return; d = who.gameObject.AddComponent<BiavehDazed>(); d._a = who.Anim != null ? who.Anim : who.GetComponentInChildren<Animator>(); }
            d._to = on ? 1f : 0f;
        }
        void LateUpdate()
        {
            _w = Mathf.MoveTowards(_w, _to, Time.deltaTime / 0.8f);
            if (_w < 0.001f || _a == null || !_a.isHuman) return;
            float k = Mathf.SmoothStep(0f, 1f, _w), t = Time.time; var right = transform.right; var fwd = transform.forward;
            void Rot(HumanBodyBones b, Vector3 axis, float deg) { var x = _a.GetBoneTransform(b); if (x != null) x.rotation = Quaternion.AngleAxis(deg * k, axis) * x.rotation; }
            Rot(HumanBodyBones.Spine, right, 7f); Rot(HumanBodyBones.Spine, fwd, 2.2f * Mathf.Sin(t * 0.9f)); Rot(HumanBodyBones.Chest, right, 5f);
            Rot(HumanBodyBones.Neck, right, 8f); Rot(HumanBodyBones.Head, right, 11f + 3f * Mathf.Sin(t * 0.6f));
            var head = _a.GetBoneTransform(HumanBodyBones.Head); var hand = _a.GetBoneTransform(HumanBodyBones.RightHand); var sh = _a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (head == null || hand == null || sh == null) return;
            // the wrist just outside and below the temple, the elbow down and out
            float s = transform.lossyScale.y; var at = head.position + (right * 0.20f + fwd * 0.12f + transform.up * 0.02f) * s;
            HandHold.ArmTo(_a, true, Vector3.Lerp(hand.position, at, k), sh.position + (right * 0.45f - transform.up * 0.35f + fwd * 0.15f) * s, 1f);
        }
    }
}
