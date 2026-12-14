using UnityEngine;

namespace Seven
{
    /// <summary>QF28 (5): 7 holds an object with both hands (or one) - the cupped grip of <see cref="HandHold.Cup"/>, eased in and out,
    /// after the animator and after SevenTableIK (which must not hold the same hands meanwhile).</summary>
    [DefaultExecutionOrder(260)]
    public class HoldPose : MonoBehaviour
    {
        public Transform Target; public bool Left, Right;
        HandHold.Surface _s; Animator _an; float _w, _want; string _what;
        public float Weight => _w;
        public static HoldPose On(GameObject seven) => seven.GetComponent<HoldPose>() ?? seven.AddComponent<HoldPose>();
        /// <summary>Hold <paramref name="t"/> (its mesh = the surface; radius &gt; 0 = a sphere of that radius).</summary>
        public void Hold(Transform t, bool left, bool right, string what, float radius = 0f)
        {
            // QF46 (7): a hand that lets go while the other still holds eases away from where it was (it used to be dropped in one frame:
            // 7.9 m/s at CAT_09, when her right hand leaves the sphere to trace the tree)
            if (_w > 0.5f && Right && !right && left) { _dropRight = true; _drop = 1f; _dropAt = _lastR; }
            else if (_w > 0.5f && Left && !left && right) { _dropRight = false; _drop = 1f; _dropAt = _lastL; }
            Target = t; Left = left; Right = right; _what = what; _want = 1f;
            // QF38 (1): one owner per hand - the table IK lets go of a hand the hold takes (eased by its own weights)
            var ik = GetComponent<SevenTableIK>(); if (ik != null) { if (left && ik.LeftW > 0.01f) ik.LeftW = 0f; if (right && ik.RightW > 0.01f) ik.RightW = 0f; }
            var mf = t != null ? t.GetComponentInChildren<MeshFilter>() : null;
            _s = radius > 0f ? new HandHold.Surface(t, radius) : mf != null ? new HandHold.Surface(mf.transform, mf.sharedMesh) : null;
        }
        public void Release(string why) { if (_want > 0f) Debug.Log($"[Seven] hold released ({why})"); _want = 0f; }
        bool _dropRight; float _drop; Vector3 _dropAt, _lastL, _lastR;
        float _freeFor; SevenTableIK _ik; Satchel _sat;
        void LateUpdate()
        {
            if (_an == null) _an = GetComponentInChildren<Animator>();
            // QF38 (1): a hold never survives control coming back (a scene that ended without releasing it)
            if (_ik == null) _ik = GetComponent<SevenTableIK>();
            if (_want > 0f && _ik != null && _ik.PlayerFree()) { _freeFor += Time.deltaTime; if (_freeFor > 1f) { SevenTableIK.AutoReleases++; Release("control came back with the hold still on (QF38 1)"); if (DemoBoot.CaptureDir != null && ChapterCapture.I != null) ChapterCapture.I.Log($"HAND AUDIT (QF38 1): control-back release - the hold on {_what}"); } }
            else _freeFor = 0f;
            _w = Mathf.MoveTowards(_w, Target != null && Target.gameObject.activeInHierarchy ? _want : 0f, Time.deltaTime * 2.5f);
            if (Target == null) _s = null;                   // QF45: what she held is gone (put away)
            if (_an == null || _s == null || _w <= 0.001f) return;
            if (_sat == null) _sat = GetComponent<Satchel>(); if (_sat != null) _sat.RideCrystal();      // QF75 (3)
            HandHold.Cup(_an, transform, _s, Left, Right, Mathf.SmoothStep(0f, 1f, _w));
            if (!Satchel.OldElbow) { if (Right) ArmNatural.Align(ArmNatural.Of(_an, true), Mathf.SmoothStep(0f, 1f, _w), transform.right, transform.forward); if (Left) ArmNatural.Align(ArmNatural.Of(_an, false), Mathf.SmoothStep(0f, 1f, _w), -transform.right, transform.forward); }      // QF75 (3)
            if (_drop > 0f)
            {
                _drop = Mathf.MoveTowards(_drop, 0f, Time.deltaTime / 0.9f);
                var el = _an.GetBoneTransform(_dropRight ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                if (el != null) HandHold.ArmTo(_an, _dropRight, transform.TransformPoint(_dropAt), el.position + Vector3.down * 0.15f, Mathf.SmoothStep(0f, 1f, _drop));
            }
            { var lh = _an.GetBoneTransform(HumanBodyBones.LeftHand); var rh = _an.GetBoneTransform(HumanBodyBones.RightHand); if (lh != null) _lastL = transform.InverseTransformPoint(lh.position); if (rh != null) _lastR = transform.InverseTransformPoint(rh.position); }
            if (_w > 0.99f && DemoBoot.CaptureDir != null)
            {
                if (Left) HandHold.Note(_what + " (left)", HandHold.Measure(_an, false, _s));
                if (Right) HandHold.Note(_what + " (right)", HandHold.Measure(_an, true, _s));
            }
        }
    }
}
