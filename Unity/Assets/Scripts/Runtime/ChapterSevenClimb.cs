using UnityEngine;
using T = Seven.MoonTraversal;

namespace Seven
{
    /// <summary>
    /// QF45 (12) - Dan: "she clips into the wall while climbing". The cause was in the shared climbing code, so it was the same in
    /// every chapter:
    ///  - the root sits 0.25 m (wall climb) / 0.28 m (hang) from the face, but the climb clips lean in: her knees and boots reach
    ///    0.35-0.5 m ahead of the root and her chest about 0.2 m;
    ///  - QF8's wall push, which should have covered that, measured bone CENTRES with a 5 cm skin - no body thickness (a chest is
    ///    14 cm deep) - cast from the root's own column (useless once a bone was already through the face), and was capped and
    ///    eased; and the step down over an edge slid her straight through the corner of the block.
    /// Now, whenever she hangs or climbs, each body point is measured along the wall's normal from OUTSIDE (a ray in from a metre
    /// out, against colliders and visual meshes) with that part's own thickness plus a small gap; her whole body is held that far
    /// off, and then her hands go back to their holds and the boots that are on the wall touch it (two-bone IK after everything
    /// else). Rendered only, like QF8's push: the climbing moves themselves are unchanged.
    /// </summary>
    public partial class ChapterSeven
    {
        Vector3 _climbF; string _climbWhere = "-"; float _climbPush;
        /// <summary>The wall she is on now (set by the climbing moves): the direction into it and its name.</summary>
        void OnWall(Vector3 fwd, string where) { _climbF = Flat3(fwd).normalized; _climbWhere = where; }
        /// <summary>She has come up onto the top: off the wall, on the real ground there (the ledge's nominal height can be a little
        /// under it - for the last two frames of the climb her shin was inside the top).</summary>
        void OnTop()
        {
            _climbF = Vector3.zero; _climbPush = 0f;
            float h = Ground.Height(transform.position.x, transform.position.z); var p = transform.position;
            if (!float.IsNaN(h) && h > p.y && h - p.y < 0.6f) { p.y = h; transform.position = p; }
        }
        static int _insideLogs, _pushLogs;
        const float ClimbGap = 0.025f;
        static readonly (HumanBodyBones b, float r)[] ClimbBody =
        {
            (HumanBodyBones.Head, 0.11f), (HumanBodyBones.UpperChest, 0.135f), (HumanBodyBones.Chest, 0.13f), (HumanBodyBones.Spine, 0.12f), (HumanBodyBones.Hips, 0.125f),
            (HumanBodyBones.LeftUpperLeg, 0.09f), (HumanBodyBones.RightUpperLeg, 0.09f), (HumanBodyBones.LeftLowerLeg, 0.075f), (HumanBodyBones.RightLowerLeg, 0.075f),
            (HumanBodyBones.LeftFoot, 0.05f), (HumanBodyBones.RightFoot, 0.05f), (HumanBodyBones.LeftToes, 0.03f), (HumanBodyBones.RightToes, 0.03f),
            (HumanBodyBones.LeftLowerArm, 0.045f), (HumanBodyBones.RightLowerArm, 0.045f),
        };

        /// <summary>How far the wall's surface is in front of a point (+ = in front of it, - = the point is inside); null = no wall there.</summary>
        float? WallAhead(Vector3 p)
        {
            const float back = 0.95f;
            var o = p - _climbF * back;
            for (int k = 0; k < 3; k++)
            {
                float done = Vector3.Dot(o - (p - _climbF * back), _climbF);
                // standing / crouching on the top: a surface just above the point is the top she rests on, not the wall's face
                if (k == 0 && CameraOccluders.AnyRay(p + Vector3.up * 0.14f, Vector3.down, 0.14f, WallMask, out _)) return null;
                if (!CameraOccluders.AnyRay(o, _climbF, back + 0.6f - done, WallMask, out float hit)) return null;
                float at = done + hit - back; if (at > (State == "jump_to_hang" ? -0.8f : -0.45f)) return at;      // only a jump's kick reaches that deep; anywhere else it is the carrier behind her
                o += _climbF * (hit + 0.3f);          // something behind her back (the moving carrier), not her wall: look past it
            }
            return null;
        }

        /// <summary>The end of a climbing frame: held off the wall, hands and boots on it. False = not on a wall.</summary>
        bool ClimbClearanceFrame()
        {
            bool on = (Current == Mode.Hang || Current == Mode.Climb) && _climbF.sqrMagnitude > 0.5f;
            // QF46: on a curved ledge the wall turns as she goes. The direction into it was only set when the hang began: at the far
            // end of the airlock's ledge it was 90 degrees off, and she was pushed along the wall instead of off it
            if (on && Current == Mode.Hang && HangLedge != null) OnWall(HangLedge.Fwd, HangLedge.Name);
            if (!on) { _climbPush = 0f; if (Current != Mode.Hang && Current != Mode.Climb) _climbF = Vector3.zero; return false; }
            // what each body part needs
            float need = 0f;
            foreach (var (bb, r) in ClimbBody)
            {
                // her feet are not a reason to push all of her out: they are bent back and braced on the wall below (a jump's kick reaches 0.6 m in)
                if (bb == HumanBodyBones.LeftFoot || bb == HumanBodyBones.RightFoot || bb == HumanBodyBones.LeftToes || bb == HumanBodyBones.RightToes) continue;
                var b = Bone(bb); if (b == null) continue;
                var w = WallAhead(b.position); if (!w.HasValue) continue;
                need = Mathf.Max(need, r + ClimbGap - w.Value);
            }
            need = Mathf.Min(need, 0.8f);
            // out at once (never a frame inside), back slowly
            _climbPush = need > _climbPush ? need : Mathf.MoveTowards(_climbPush, need, 0.5f * Time.deltaTime);
            _wallPush = -_climbF * _climbPush;
            transform.position += _wallPush; _pushApplied = _wallPush;
            HoldsIK();
            // what a bent leg could not take out (a knee at its limit): the rest is the body's
            for (int k = 0; k < 2; k++)
            {
                float left = 0f;
                foreach (var (bb, r) in ClimbBody) { var b = Bone(bb); if (b == null) continue; var w = WallAhead(b.position); if (w.HasValue) left = Mathf.Max(left, 0.005f - w.Value); }
                if (left <= 0f) break;
                if (left > 0.12f && DemoBoot.CaptureDir != null && _pushLogs < 14)
                {
                    // (QF46: which part, and what it is measured against - the frame that starts a push of over 70 cm)
                    string by = ""; foreach (var (bb, r) in ClimbBody) { var b = Bone(bb); if (b == null) continue; var w = WallAhead(b.position); if (!w.HasValue || w.Value > -0.1f) continue; string what = "-"; if (CameraOccluders.Raycast(b.position - _climbF * 0.95f, _climbF, 1.55f, out var ho, CameraOccluders.SolidMask)) what = $"{ho.collider.name} at {ho.point}"; by += $" {bb} {w.Value * 100f:0} cm at {b.position} ({what});"; }
                    ChapterCapture.I?.Log($"CLIMB PUSH START (QF46) {_climbWhere} {State} Tn {Tn:0.00}: {left * 100f:0} cm more on top of {_climbPush * 100f:0}, root {transform.position}, into the wall {_climbF}:{by}");
                }
                var more = -_climbF * (left + 0.02f); _climbPush += left + 0.02f;
                transform.position += more; _wallPush += more; _pushApplied = _wallPush; HoldsIK();
            }
            if (DemoBoot.CaptureDir != null)
            {
                float worst = 9f; string by = "-";
                foreach (var (bb, r) in ClimbBody) { var b = Bone(bb); if (b == null) continue; var w = WallAhead(b.position); if (w.HasValue && w.Value < worst) { worst = w.Value; by = bb.ToString(); } }
                if (_climbPush > 0.7f && _pushLogs++ < 14)
                {
                    string all = ""; foreach (var (bb, r) in ClimbBody) { var b = Bone(bb); if (b == null) continue; var w = WallAhead(b.position); all += $" {bb} {(w.HasValue ? (w.Value * 100f).ToString("0") : "-")}"; }
                    ChapterCapture.I?.Log($"CLIMB PUSH (QF45 12) {_climbWhere} {State} Tn {Tn:0.00}: {_climbPush * 100f:0} cm (body need {need * 100f:0}), root {transform.position}; now:{all}");
                }
                if (worst < 0f && _insideLogs++ < 12)
                {
                    var wb = Bone((HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), by)).position; string what = "-"; float dP = -1f, dO = -1f; var o1 = wb - _climbF * 0.95f;
                    if (Physics.Raycast(o1, _climbF, out var hp, 1.55f, WallMask, QueryTriggerInteraction.Ignore)) { what = hp.collider.name; dP = hp.distance - 0.95f; }
                    if (CameraOccluders.Raycast(o1, _climbF, 1.55f, out var ho, CameraOccluders.SolidMask)) { dO = ho.distance - 0.95f; what += " / " + ho.collider.name; }
                    ChapterCapture.I?.Log($"CLIMB INSIDE (QF45 12) {_climbWhere} {State} Tn {Tn:0.00}: {by} {worst * 100f:0.0} cm at {wb}, root {transform.position}, push {_climbPush * 100f:0} cm, collider {dP * 100f:0.0} / mesh {dO * 100f:0.0} cm ({what})");
                }
                if (worst < 5f) ClimbClearance.Note($"{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}: {_climbWhere}", State, worst, by, _climbPush);
            }
            return true;
        }

        /// <summary>Hands back on the lip / on the face where the clip has them, boots that are on the wall touching it.</summary>
        void HoldsIK()
        {
            foreach (var right in new[] { false, true })
            {
                var h = Bone(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand); var sh = Bone(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                if (h == null || sh == null) continue;
                var pole = sh.position + transform.right * (right ? 0.35f : -0.35f) - _climbF * 0.25f + Vector3.down * 0.3f;
                if (_ikW > 0.05f && _ikLedge != null)
                {
                    float centre = HangLedge != null ? HangU : _ikLedge.U(transform.position);
                    var q = _ikLedge.At(Mathf.Clamp(_ikLedge.U(h.position), centre - 0.42f, centre + 0.42f)) + _ikLedge.Fwd * 0.04f + Vector3.up * 0.035f;
                    HandHold.ArmTo(Anim, right, Vector3.Lerp(h.position, q, _ikW), pole, 1f); ClimbClearance.HandTouch++;
                }
                else
                {
                    // on the face: a hand the clip has at the wall goes onto it (its palm's depth off the surface)
                    var w = WallAhead(h.position + _climbF * _climbPush); if (!w.HasValue) continue;
                    var now = WallAhead(h.position); if (!now.HasValue) continue;
                    if (w.Value < 0.16f && now.Value > 0.06f || now.Value < 0.045f) { HandHold.ArmTo(Anim, right, h.position + _climbF * (now.Value - 0.05f), pole, 1f); ClimbClearance.HandTouch++; }
                }
            }
            foreach (var right in new[] { false, true })
            {
                var f = Bone(right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot); var up = Bone(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg); var lo = Bone(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
                var toe = Bone(right ? HumanBodyBones.RightToes : HumanBodyBones.LeftToes);
                if (f == null || up == null || lo == null) continue;
                var tip = toe != null ? toe.position : f.position;
                // QF46 (7): the leg as the clip has it (the body's push already keeps its knee out of the wall)
                Quaternion qu = up.rotation, ql = lo.rotation, qf = f.rotation;
                float Worst() { float m = 9f; foreach (var b in new[] { lo.position, f.position, toe != null ? toe.position : f.position }) { var d = WallAhead(b); if (d.HasValue) m = Mathf.Min(m, d.Value); } return m; }
                float asClip = Worst();
                var w = WallAhead(tip + _climbF * _climbPush); var now = WallAhead(tip);
                if (w.HasValue && now.HasValue && w.Value < 0.12f && now.Value > 0.05f && now.Value < 0.45f)
                {
                    // QF46 (7): only as far as the knee stays clear of the wall. Before, a knee that went in was swung 0.4 m out to the side:
                    // on the airlock's round wall both knees stood out like a frog's
                    var pole = lo.position - _climbF * 0.2f + transform.right * (right ? 0.15f : -0.15f); var from = f.position; bool braced = false;
                    foreach (var k in new[] { 1f, 0.7f, 0.4f })
                    {
                        up.rotation = qu; lo.rotation = ql; f.rotation = qf;
                        LegTo(up, lo, f, from + _climbF * (now.Value - 0.045f) * k, pole);
                        var kw = WallAhead(lo.position); if (!kw.HasValue || kw.Value >= 0.07f) { braced = k > 0.99f; break; }
                        if (k < 0.5f) { up.rotation = qu; lo.rotation = ql; f.rotation = qf; }
                    }
                    if (braced) ClimbClearance.FootTouch++;
                }
                // whatever was done: toes and sole end outside
                for (int k = 0; k < 5; k++)
                {
                    var tw = WallAhead(toe != null ? toe.position : f.position); var sw = WallAhead(f.position);
                    float inw = Mathf.Max(tw.HasValue ? 0.02f - tw.Value : 0f, sw.HasValue ? 0.03f - sw.Value : 0f); if (inw <= 0f) break;
                    LegTo(up, lo, f, f.position - _climbF * (inw + 0.02f), lo.position - _climbF * 0.3f + transform.right * (right ? 0.2f : -0.2f));
                }
                // QF46 (7): a solve that turned the leg through the wall (then the whole body was pushed 82 cm off it for that one leg)
                // is never kept: the clip's own leg is nearer the truth
                { float after = Worst(); if (after < -0.02f && after < asClip - 0.01f) { up.rotation = qu; lo.rotation = ql; f.rotation = qf; } }
            }
        }
        static void LegTo(Transform u, Transform lo, Transform f, Vector3 target, Vector3 pole)
        {
            var fr = f.rotation; float la = Vector3.Distance(u.position, lo.position), lb = Vector3.Distance(lo.position, f.position);
            var to = target - u.position; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(la - lb) + 0.02f, (la + lb) * 0.998f); var dir = to.normalized;
            var pn = Vector3.ProjectOnPlane(pole - u.position, dir).normalized; if (pn.sqrMagnitude < 1e-4f) return;
            float a = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f));
            var knee = u.position + dir * Mathf.Cos(a) * la + pn * Mathf.Sin(a) * la;
            u.rotation = Quaternion.FromToRotation(lo.position - u.position, knee - u.position) * u.rotation;
            lo.rotation = Quaternion.FromToRotation(f.position - lo.position, u.position + dir * d - lo.position) * lo.rotation;
            f.rotation = fr;
        }

        /// <summary>Something knocks her off the hold (a moving carrier): she lets go and drops, unhurt.</summary>
        public void KnockOff() { if (Current == Mode.Hang && HangLedge != null) LetGo(T.ZoneUnder(transform.position)); }
    }
}
