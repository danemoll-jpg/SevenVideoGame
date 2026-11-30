using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (18): a Scree worker's arms in the finale's "Don't move" beat, after the animator and ScreeRig: the right arm raises the
    /// tool in its hand (<see cref="Raise"/>), the left hand lies on the alarm lever (<see cref="Reach"/>). Both ease in and out, so
    /// the tool comes down and the hand comes off the lever when they recognise her. Off = the clips as they are.
    /// </summary>
    [DefaultExecutionOrder(140)]
    public class ScreePose : MonoBehaviour
    {
        public Transform Tool;
        [System.NonSerialized] public bool Raise;
        [System.NonSerialized] public Transform Reach;
        public float RaiseW { get; private set; }
        public float ReachW { get; private set; }
        /// <summary>The gap between the hand and the lever (m), measured each frame while it reaches.</summary>
        public float ReachGap { get; private set; } = 9f;
        Transform _up, _fore, _hand, _upL, _foreL, _handL, _reach;

        void Awake()
        {
            var an = GetComponentInChildren<Animator>(); if (an == null || !an.isHuman) return;
            _up = an.GetBoneTransform(HumanBodyBones.RightUpperArm); _fore = an.GetBoneTransform(HumanBodyBones.RightLowerArm); _hand = an.GetBoneTransform(HumanBodyBones.RightHand);
            _upL = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); _foreL = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); _handL = an.GetBoneTransform(HumanBodyBones.LeftHand);
            if (Tool != null) Tool.gameObject.SetActive(false);
        }
        public void Snap(bool raise, Transform reach) { Raise = raise; Reach = reach; RaiseW = raise ? 1f : 0f; ReachW = reach != null ? 1f : 0f; if (reach != null) _reach = reach; }
        void LateUpdate()
        {
            RaiseW = Mathf.MoveTowards(RaiseW, Raise ? 1f : 0f, Time.deltaTime * 1.1f);
            ReachW = Mathf.MoveTowards(ReachW, Reach != null ? 1f : 0f, Time.deltaTime * 1.1f);
            if (Reach != null) _reach = Reach;
            if (Tool != null) { bool on = RaiseW > 0.01f; if (Tool.gameObject.activeSelf != on) Tool.gameObject.SetActive(on); }
            float w = Mathf.SmoothStep(0f, 1f, RaiseW);
            if (w > 0.001f && _hand != null)
            {
                var f = transform.forward; var r = transform.right;
                Aim(_up, _fore, (f * 0.75f + r * 0.55f + Vector3.up * 0.1f).normalized, w);
                Aim(_fore, _hand, (Vector3.up * 0.85f + f * 0.5f - r * 0.12f).normalized, w);
                if (Tool != null) { Tool.position = _hand.position + f * 0.03f; Tool.rotation = Quaternion.LookRotation((f * 0.55f + Vector3.up * 0.9f).normalized, -f); }
            }
            float q = Mathf.SmoothStep(0f, 1f, ReachW);
            if (q > 0.001f && _handL != null && _reach != null)
            {
                // two bones to the lever's grip, the elbow out and down
                var grip = _reach.position - (_reach.position - _foreL.position).normalized * 0.1f;   // the palm on the grip: the wrist a palm short of it
                var s = _upL.position; float a = (_foreL.position - s).magnitude, b = (_handL.position - _foreL.position).magnitude;
                var to = grip - s; float d = Mathf.Clamp(to.magnitude, 0.05f, a + b - 0.004f); var dir = to.normalized;
                float ca = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f); var pole = Vector3.ProjectOnPlane(-transform.right * 0.6f + Vector3.down, dir).normalized;
                var elbow = s + dir * (a * ca) + pole * (a * Mathf.Sqrt(Mathf.Max(0f, 1f - ca * ca)));
                Aim(_upL, _foreL, (elbow - s).normalized, q);
                Aim(_foreL, _handL, (grip - _foreL.position).normalized, q);
                ReachGap = (_handL.position - grip).magnitude;
            }
        }
        static void Aim(Transform bone, Transform child, Vector3 dir, float w)
        {
            var cur = (child.position - bone.position).normalized;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, dir), w) * bone.rotation;
        }
    }
}
