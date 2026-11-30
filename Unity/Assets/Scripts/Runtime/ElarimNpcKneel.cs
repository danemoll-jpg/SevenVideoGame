using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46: the Guardian's procedural kneel rests ON the ground. SEAT CONTACT found what the pictures show (ven3, 79 / 81): his
    /// front boot and the toes behind him were under the temple floor and the knee 14 cm into it. Round 12-14's kneel put the HIPS bone one
    /// thigh over the ground (the hip joints hang lower), aimed the shins by fixed angles and never asked where the feet ended up.
    /// Now: the hip joints are set from the knee's own height, the kneeling foot lies back along the floor on its instep, the
    /// front leg is solved to an ankle at standing height, and the knee, the instep and the sole are fitted to his drawn body
    /// (the vertices that belong to those bones - never the cape, which is part of the same mesh).
    /// </summary>
    public partial class ElarimNpc
    {
        // heights over the ground: the kneeling knee joint, the kneeling ankle, the front ankle (from his shin; then fitted)
        float _kKnee = -1f, _kInstep, _kSole, _kTo0, _kTo1, _kTo2, _kAt; int _kFits;
        float _standAnkle = -1f; Vector3 _standToe = new Vector3(0f, -0.45f, 0.9f);

        /// <summary>While he stands still: how high his ankle is and which way the foot lies.</summary>
        void NoteStanding(float gy)
        {
            if (_standAnkle > 0f || _state != "idle" && _state != "talk" || _anim.IsInTransition(0)) return;
            var f = _anim.GetBoneTransform(HumanBodyBones.RightFoot); var t = _anim.GetBoneTransform(HumanBodyBones.RightToes); if (f == null) return;
            _standAnkle = Mathf.Max(0.02f, f.position.y - gy);
            if (t != null) { var d = transform.InverseTransformDirection(t.position - f.position); d.x = 0f; if (d.sqrMagnitude > 1e-6f && d.z > 0f) _standToe = d.normalized; }
        }

        void KneelStart(float shin)
        {
            if (_kKnee > 0f) return;
            _kTo0 = _kKnee = shin * 0.2f; _kTo1 = _kInstep = shin * 0.2f; _kTo2 = _kSole = _standAnkle > 0f ? _standAnkle : shin * 0.22f;
        }

        void KneelLegs(Transform hips, float gy, float w)
        {
            Vector3 F = transform.forward, U = Vector3.up, R = transform.right;
            Transform B(HumanBodyBones b) => _anim.GetBoneTransform(b);
            var lUp = B(HumanBodyBones.LeftUpperLeg); var lLo = B(HumanBodyBones.LeftLowerLeg); var lFt = B(HumanBodyBones.LeftFoot); var lTo = B(HumanBodyBones.LeftToes);
            var rUp = B(HumanBodyBones.RightUpperLeg); var rLo = B(HumanBodyBones.RightLowerLeg); var rFt = B(HumanBodyBones.RightFoot); var rTo = B(HumanBodyBones.RightToes);
            if (lUp == null || lLo == null || lFt == null || rUp == null || rLo == null || rFt == null) return;
            float thigh = Vector3.Distance(lUp.position, lLo.position), shin = Vector3.Distance(lLo.position, lFt.position);
            KneelStart(shin);
            float step = Time.deltaTime * 0.5f;
            _kKnee = Mathf.MoveTowards(_kKnee, _kTo0, step); _kInstep = Mathf.MoveTowards(_kInstep, _kTo1, step); _kSole = Mathf.MoveTowards(_kSole, _kTo2, step);
            void Aim(Transform bone, Transform child, Vector3 dir)
            {
                if (bone == null || child == null) return;
                var cur = child.position - bone.position; if (cur.sqrMagnitude < 1e-6f) return;
                bone.rotation = Quaternion.Slerp(bone.rotation, Quaternion.FromToRotation(cur, dir.normalized) * bone.rotation, w);
            }
            // the hips: so that the kneeling thigh's knee joint comes to its height
            hips.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(4f, R), w) * hips.rotation;
            var down = (F * 0.18f - U - R * 0.10f).normalized;
            hips.position += U * ((gy + _kKnee - down.y * thigh - lUp.position.y) * w);
            // the kneeling leg: the thigh down, the shin back along the floor, the foot on its instep
            Aim(lUp, lLo, down);
            float dy = Mathf.Clamp(gy + _kInstep - (gy + _kKnee), -0.5f * shin, 0.5f * shin);
            Aim(lLo, lFt, -F * Mathf.Sqrt(shin * shin - dy * dy) + U * dy - R * 0.04f * shin);
            Aim(lFt, lTo, -F - U * 0.06f);
            // the front leg: the sole flat, its knee up and forward (two bones)
            float t2 = Vector3.Distance(rUp.position, rLo.position), s2 = Vector3.Distance(rLo.position, rFt.position);
            var to = rUp.position + F * (t2 * 1.02f) + R * (t2 * 0.12f); to.y = gy + _kSole;
            var d0 = to - rUp.position; float d = Mathf.Clamp(d0.magnitude, Mathf.Abs(t2 - s2) + 0.02f, (t2 + s2) * 0.998f); var dir = d0.normalized;
            var pole = Vector3.ProjectOnPlane(U + F * 0.6f, dir).normalized; float c = Mathf.Clamp((t2 * t2 + d * d - s2 * s2) / (2f * t2 * d), -1f, 1f);
            var knee = rUp.position + dir * (c * t2) + pole * (Mathf.Sqrt(1f - c * c) * t2); var ankle = rUp.position + dir * d;
            Aim(rUp, rLo, knee - rUp.position);
            Aim(rLo, rFt, ankle - rLo.position);
            Aim(rFt, rTo, F * _standToe.z + U * _standToe.y);
            if (w > 0.999f) KneelFit(gy, shin, lUp, lLo, lFt, lTo, rFt, rTo);
        }

        // ---------------------------------------------------------------- fitted to what is drawn
        Mesh _kMesh; SkinnedMeshRenderer _kSkin; BoneWeight[] _kW; readonly List<Vector3> _kV = new List<Vector3>();
        void KneelFit(float gy, float shin, Transform lUp, Transform lLo, Transform lFt, Transform lTo, Transform rFt, Transform rTo)
        {
            bool settled = Mathf.Abs(_kKnee - _kTo0) + Mathf.Abs(_kInstep - _kTo1) + Mathf.Abs(_kSole - _kTo2) < 1e-4f;
            _kAt = settled ? _kAt + Time.deltaTime : 0f;
            if (_kFits >= 3 || _kAt < 0.08f) return;
            _kFits++; _kAt = 0f;
            if (_kSkin == null || _kSkin.sharedMesh == null)
            {
                foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.sharedMesh != null && s.sharedMesh.isReadable && (_kSkin == null || s.sharedMesh.vertexCount > _kSkin.sharedMesh.vertexCount)) _kSkin = s;
                if (_kSkin == null) { _kFits = 3; return; }
                _kW = _kSkin.sharedMesh.boneWeights;
            }
            if (_kMesh == null) _kMesh = new Mesh { name = "KneelFit" };
            _kSkin.BakeMesh(_kMesh, true); _kMesh.GetVertices(_kV); var m = DrawnBody.Placement(_kSkin, _kV); var bones = _kSkin.bones;
            if (_kW == null || _kW.Length != _kV.Count || _kV.Count == 0) { _kFits = 3; return; }
            float kneeLow = 99f, instepLow = 99f, soleLow = 99f;
            for (int i = 0; i < _kV.Count; i++)
            {
                var bw = _kW[i]; if (bw.weight0 < 0.35f || bw.boneIndex0 >= bones.Length) continue;
                var b = bones[bw.boneIndex0]; if (b == null) continue;
                if (b == rFt || rTo != null && b.IsChildOf(rTo)) soleLow = Mathf.Min(soleLow, m.MultiplyPoint3x4(_kV[i]).y);
                else if (b == lFt || lTo != null && b.IsChildOf(lTo)) instepLow = Mathf.Min(instepLow, m.MultiplyPoint3x4(_kV[i]).y);
                else if (b == lLo || b == lUp) { var p = m.MultiplyPoint3x4(_kV[i]); if ((p - lLo.position).sqrMagnitude < 0.16f * shin * shin) kneeLow = Mathf.Min(kneeLow, p.y); }
            }
            if (kneeLow < 90f) _kTo0 = Mathf.Clamp(_kKnee - (kneeLow - gy), 0.02f, shin * 0.6f);
            if (instepLow < 90f) _kTo1 = Mathf.Clamp(_kInstep - (instepLow - gy), 0.02f, shin * 0.6f);
            if (soleLow < 90f) _kTo2 = Mathf.Clamp(_kSole - (soleLow - gy), 0.02f, shin * 0.6f);
            if (DemoBoot.CaptureDir != null) QF45Watch.Log($"guardian kneel (QF46) fit {_kFits}: his knee was {(kneeLow - gy) * 100f:0.0} cm, the instep behind {(instepLow - gy) * 100f:0.0} cm and the front sole {(soleLow - gy) * 100f:0.0} cm over the floor - joints now {_kTo0:0.00} / {_kTo1:0.00} / {_kTo2:0.00} m up");
        }
    }
}
