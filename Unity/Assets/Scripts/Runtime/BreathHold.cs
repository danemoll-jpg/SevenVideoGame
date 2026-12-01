using UnityEngine;

namespace Seven
{
    /// <summary>QF48 (12): she holds her breath - her shoulders come up and her chest fills, and stay there; then they drop as she lets it
    /// out. After the clip, on her own bones (her face has no mouth shapes: the held breath is in her shoulders, the release is heard).</summary>
    [DefaultExecutionOrder(300)]
    public class BreathHold : MonoBehaviour
    {
        [System.NonSerialized] public float Level;
        float _l, _sign = 0f; Animator _an;
        public static BreathHold On(GameObject seven) => seven.GetComponent<BreathHold>() ?? seven.AddComponent<BreathHold>();
        public float Now => _l;
        void LateUpdate()
        {
            _l = Mathf.MoveTowards(_l, Level, Time.deltaTime * (Level < _l ? 1.1f : 2.6f));
            if (_l < 0.001f) return;
            if (_an == null) _an = GetComponentInChildren<Animator>(); if (_an == null || !_an.isHuman) return;
            var ch = _an.GetBoneTransform(HumanBodyBones.UpperChest) ?? _an.GetBoneTransform(HumanBodyBones.Chest);
            var l = _an.GetBoneTransform(HumanBodyBones.LeftShoulder); var r = _an.GetBoneTransform(HumanBodyBones.RightShoulder);
            var lu = _an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var head = _an.GetBoneTransform(HumanBodyBones.Head);
            if (ch == null || l == null || r == null || lu == null) return;
            var f = transform.forward; var hq = head != null ? head.rotation : Quaternion.identity;
            ch.rotation = Quaternion.AngleAxis(-4f * _l, transform.right) * ch.rotation;
            if (head != null) head.rotation = hq;                                  // (her head stays where it was)
            if (_sign == 0f) { var q = Quaternion.AngleAxis(5f, f) * (lu.position - l.position); _sign = q.y > (lu.position - l.position).y ? 1f : -1f; }
            l.rotation = Quaternion.AngleAxis(_sign * 13f * _l, f) * l.rotation;
            r.rotation = Quaternion.AngleAxis(-_sign * 13f * _l, f) * r.rotation;
        }
    }
}
