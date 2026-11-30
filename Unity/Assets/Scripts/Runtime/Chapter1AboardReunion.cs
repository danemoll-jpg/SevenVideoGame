using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46: BIA_12, the reunion on the floor - Panther really in her lap. Her legs are out in front of her (SevenRestPose.LegReach),
    /// so her thighs are a lap; he comes up from beside her and is put on them by the chairs' own measure (both drawn bodies,
    /// CatCompanion.MeasureLap), and her palms ride on his drawn fur (FurPalm). Before, he stood at a fixed point 0.22 m over the
    /// floor between her raised shins and her hand went to a fixed point through him; the first rc10 builds raised her knees and
    /// made it plain. Every check run logs LAP ON THE FLOOR (QF46).
    /// </summary>
    public partial class Chapter1Aboard
    {
        bool _floorLap, _floorPress; float _floorT; Vector3 _floorCatAt; Quaternion _floorCatRot;
        Vector3 _fSmL, _fSmR, _fVelL, _fVelR; bool _fSmOn;
        static readonly System.Collections.Generic.List<float> _floorGaps = new System.Collections.Generic.List<float>();

        /// <summary>The middle of her lap (halfway along both thighs), from her bones as posed now.</summary>
        Vector3 FloorLapPoint()
        {
            var a = Seven.Bone(HumanBodyBones.LeftUpperLeg).position; var b = Seven.Bone(HumanBodyBones.LeftLowerLeg).position;
            var c = Seven.Bone(HumanBodyBones.RightUpperLeg).position; var d = Seven.Bone(HumanBodyBones.RightLowerLeg).position;
            return (Vector3.Lerp(a, b, 0.58f) + Vector3.Lerp(c, d, 0.58f)) * 0.5f + Up * 0.1f;
        }
        /// <summary>Lying across her lap, tilted with the slope of her thighs.</summary>
        Quaternion FloorLapRot(Vector3 side)
        {
            var d = (Seven.Bone(HumanBodyBones.LeftLowerLeg).position - Seven.Bone(HumanBodyBones.LeftUpperLeg).position + Seven.Bone(HumanBodyBones.RightLowerLeg).position - Seven.Bone(HumanBodyBones.RightUpperLeg).position).normalized;
            return Quaternion.LookRotation(-side, Vector3.Cross(d, side).normalized * Mathf.Sign(Vector3.Dot(Vector3.Cross(d, side), Up)));
        }
        Vector3 _floorNape;   // the back of his head, in his own space
        /// <summary>Onto her thighs: lifted / lowered until his drawn underside just touches them.</summary>
        void FloorSettle(string what, bool curled)
        {
            Cat.LapFrame = Seven.transform;
            for (int i = 0; i < 2; i++) { var m = Cat.MeasureLap(0.22f); if (m.Columns > 0) Cat.transform.position -= Up * Mathf.Clamp(curled ? m.LowGap : m.MinGap, -0.4f, 0.4f); }
            var c = Cat.MeasureLap(0.22f); bool ok = c.Columns >= 20 && c.MinGap > -0.04f && Mathf.Abs(curled ? c.LowGap : c.MinGap) < 0.01f && c.MedianGap < (curled ? 0.06f : 0.10f) && (!curled || Cat.LapMeshShown);   // resting on them, not only touching once
            // his drawn body against her trunk (the tail of the curled body went through her waist)
            int body = 0; { var h = Seven.Bone(HumanBodyBones.Hips); var ch = Seven.Bone(HumanBodyBones.Chest); if (h != null && ch != null) foreach (var q in CatCompanion.BakeWorld(Cat.transform)) { float t = Mathf.Clamp01(Vector3.Dot(q - h.position, ch.position - h.position) / (ch.position - h.position).sqrMagnitude); if ((q - Vector3.Lerp(h.position, ch.position, t)).magnitude < 0.105f) body++; } }
            ok &= body == 0;
            if (DemoBoot.CaptureDir != null) Cap?.Log($"LAP ON THE FLOOR (QF46) {what}: points of him inside her trunk {body}; his underside over her thighs in {c.Columns} columns, the nearest gap {c.MinGap * 100f:0.0} cm, the median {c.MedianGap * 100f:0.0} cm, the curled body shown {Cat.LapMeshShown}, {Cat.transform.position.y * 100f:0} cm up - {(ok ? "PASS" : "FAIL")}");
            _floorCatAt = Cat.transform.position; _floorCatRot = Cat.transform.rotation;
        }
        /// <summary>From beside her: he walks up and hops onto her lap.</summary>
        IEnumerator FloorComeIn(Vector3 from, Vector3 side)
        {
            var lap = FloorLapPoint(); var edge = new Vector3(lap.x, 0f, lap.z) + side * 0.62f;
            for (float t = 0f, T = Mathf.Max(0.6f, Vector3.Distance(from, edge) / 0.75f); t < 1f; t += Time.deltaTime / T)
            {
                Cat.transform.SetPositionAndRotation(Vector3.Lerp(from, edge, t), Quaternion.LookRotation(Flat(edge - from)));
                yield return null;
            }
            var r0 = Cat.transform.rotation; var r1 = Quaternion.LookRotation(-side, Up);
            CatClip("jump", 0.1f, 1f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.85f, t));
                Cat.transform.SetPositionAndRotation(Vector3.Lerp(edge, lap, u) + Up * (Mathf.Sin(u * Mathf.PI) * 0.16f), Quaternion.Slerp(r0, r1, t * 2f));
                yield return null;
            }
            Cat.transform.SetPositionAndRotation(lap, r1);           // (a sitting cat has no flat place on two sloping thighs: the cut as he lands shows him curled up)
        }
        /// <summary>On the next cut: curled up on her lap, her hands on him.</summary>
        void FloorCurl(Vector3 side)
        {
            CatState("sleep"); Cat.transform.SetPositionAndRotation(FloorLapPoint(), FloorLapRot(side)); Cat.ShowCurled(true);
            FloorSettle("curled up", true);
            // the back of his head: just behind the highest point of him (an ear), toward the middle of his body
            var mid = Cat.BackTop(0f, -side);
            if (FurContact.TopAt(Cat.transform, mid, 0.3f, out var ear, out _)) { var nape = ear + Flat(mid - ear).normalized * 0.055f; if (FurContact.TopAt(Cat.transform, nape, 0.015f, out var np, out _)) nape = np; mid = nape; }
            _floorNape = Cat.transform.InverseTransformPoint(mid);
            _floorLap = true; _floorPress = false; _floorT = 0f; _fSmOn = false; _floorGaps.Clear(); StartCoroutine(FloorHands(-side));
        }
        /// <summary>Her right hand rests on his side, her left strokes his back; when he presses up (<see cref="_floorPress"/>) it lies on
        /// his head. He breathes.</summary>
        IEnumerator FloorHands(Vector3 len)
        {
            var fwd = Seven.transform.forward; var right = Seven.transform.right; float alongL = 0.5f, vA = 0f, press = 0f; var shoulderL = Seven.Bone(HumanBodyBones.LeftUpperArm);
            var fp = FurPalm.On(Seven.gameObject); var hips = Seven.Bone(HumanBodyBones.Hips); var an = Seven.GetComponentInChildren<Animator>();
            _ik.OwnsArms = true;
            while (_floorLap && Cat != null)
            {
                _floorT += Time.deltaTime; float on = Mathf.SmoothStep(0f, 1f, _floorT / 1.2f);
                press = Mathf.MoveTowards(press, _floorPress ? 1f : 0f, Time.deltaTime / 0.9f); float pr = Mathf.SmoothStep(0f, 1f, press);
                float b = Mathf.Sin(_floorT * Mathf.PI * 2f / 3.6f);
                Cat.transform.localScale = new Vector3(1f + 0.006f * b, 1f + 0.012f * b, 1f + 0.006f * b);
                Cat.transform.SetPositionAndRotation(_floorCatAt + Up * (0.012f * pr), _floorCatRot * Quaternion.Euler(-5f * pr, 0f, 0f));   // his head end comes up into her hand
                float want = _floorPress ? 0f : 0.45f + 0.3f * Mathf.Cos(_floorT * Mathf.PI * 2f / 5.5f);
                alongL = Mathf.SmoothDamp(alongL, want, ref vA, 0.35f);
                var nape = Cat.transform.TransformPoint(_floorNape);
                // her left hand: from the back of his head along his shoulders to the middle of his back, and back again
                var l = Vector3.Lerp(nape, Cat.BackTop(0.05f, len), alongL); if (FurContact.TopAt(Cat.transform, l, 0.02f, out var lt, out _)) l = lt;
                var r = Cat.BackTop(-0.72f, len) - fwd * 0.03f;
                if (!_fSmOn) { _fSmOn = true; _fSmL = l; _fSmR = r; _fVelL = _fVelR = Vector3.zero; }
                _fSmL = Vector3.SmoothDamp(_fSmL, l, ref _fVelL, 0.12f); _fSmR = Vector3.SmoothDamp(_fSmR, r, ref _fVelR, 0.12f);
                var fl = shoulderL != null ? Flat(_fSmL - shoulderL.position).normalized : fwd; var fr = (fwd * 0.85f + len * 0.2f).normalized;
                _ik.LeftPos = _fSmL + Up * 0.024f - fl * 0.06f; _ik.LeftPalmN = Up; _ik.LeftFingerDir = fl; _ik.LeftPalmW = 1f;
                _ik.RightPos = _fSmR + Up * 0.024f - fr * 0.06f; _ik.RightPalmN = Up; _ik.RightFingerDir = fr; _ik.RightPalmW = 1f;
                var h = hips != null ? hips.position : Seven.transform.position + Up * 0.15f;
                _ik.LeftHint = h - right * 0.42f + Up * 0.14f; _ik.RightHint = h + right * 0.42f + Up * 0.14f; _ik.LeftHintW = _ik.RightHintW = 1f;
                _ik.LeftW = _ik.RightW = on;
                fp.Set(false, Cat.transform, "BIA_12 her hand on his back", on); fp.Set(true, Cat.transform, "BIA_12 her hand on his side", on);
                if (DemoBoot.CaptureDir != null && _floorT > 2.5f && Time.frameCount % 5 == 0) foreach (var rt in new[] { false, true }) if (HandHold.Palm(an, rt, out var pc, out _, out _) && FurContact.Nearest(Cat.transform, pc, out _, out _, out var sd)) _floorGaps.Add(sd);
                yield return null;
            }
        }
        void FloorEndLap()
        {
            if (!_floorLap) return;
            _floorLap = false; Seven.GetComponent<FurPalm>()?.Off();
            _ik.LeftPalmW = _ik.RightPalmW = 0f; _ik.LeftHintW = _ik.RightHintW = 0f; _ik.OwnsArms = false;
            if (DemoBoot.CaptureDir != null && _floorGaps.Count > 0) { _floorGaps.Sort(); Cap?.Log($"LAP ON THE FLOOR (QF46) hands: {_floorGaps.Count} samples, palm to fur {_floorGaps[0] * 100f:0.0} to {_floorGaps[_floorGaps.Count - 1] * 100f:0.0} cm, median {_floorGaps[_floorGaps.Count / 2] * 100f:0.0} cm"); }
        }
        /// <summary>Behind the fade: the curled body and the lap frame go back to what the next talk expects.</summary>
        void FloorLeave() { Cat.LapFrame = null; Cat.ShowCurled(false); Cat.transform.localScale = Vector3.one; }
    }
}
