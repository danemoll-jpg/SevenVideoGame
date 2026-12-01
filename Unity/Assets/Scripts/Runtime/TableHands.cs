using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (3): her hands at the galley table. Dan: "her hands go through the table and her legs". Two causes: the old bites aimed her
    /// WRIST at 2 cm above the plate, so the hand beyond it was inside the plate and the table; and nothing held the left hand at all -
    /// the sitting clip, made without a table, left it in her lap, through her legs and the table's edge.
    /// Now each hand is always in one of two places, solved on the drawn arm after the clip and the table IK:
    ///  - at rest on the tabletop: the palm flat on it beside the plate, the fingers forward, the elbow out beside her;
    ///  - on the food she holds: the palms on its sides (from above while it is on the plate, so they never reach under it), the
    ///    fingers closed round it. A hand the story uses for something else (the dodecahedron) is left to it.
    /// Every fifth frame the drawn forearms, palms and fingertips are tested against the tabletop and her thighs: "MEAL HANDS (QF48 3)".
    /// </summary>
    [DefaultExecutionOrder(262)]
    public class TableHands : MonoBehaviour
    {
        public float TopY, TableR = 0.455f; public Vector3 Centre, RestL, RestR, FingersL, FingersR;      // the rests = where each palm lies (on the tabletop)
        public Transform Food; public float FoodLift;                                  // how far the food is off the plate (m)
        [System.NonSerialized] public bool Seated, Holding;
        float _rest, _hold; Animator _an; SevenTableIK _ik; HandHold.Surface _s; Transform _sOf; Mesh _sMesh;
        public float HoldNow => _hold;

        public static int Frames, InTable, InLegs, KneesHigh; public static float WorstTable, WorstLeg; static readonly Dictionary<string, int> _what = new Dictionary<string, int>(); static bool _report;

        void Start() { if (DemoBoot.CaptureDir != null && !_report) { _report = true; QF48Watch.Extra.Add(Summary); } }

        void LateUpdate()
        {
            if (_an == null) _an = GetComponentInChildren<Animator>(); if (_ik == null) _ik = GetComponent<SevenTableIK>();
            float dt = Time.deltaTime;
            _rest = Mathf.MoveTowards(_rest, Seated ? 1f : 0f, dt * 3f); _hold = Mathf.MoveTowards(_hold, Seated && Holding && Food != null ? 1f : 0f, dt * 2.2f);
            if (_an == null || !_an.isHuman || _rest <= 0.001f) return;
            if (Food != null)
            {
                var mf = Food.GetComponentInChildren<MeshFilter>();
                if (mf != null && (_sOf != mf.transform || _sMesh != mf.sharedMesh)) { _sOf = mf.transform; _sMesh = mf.sharedMesh; _s = new HandHold.Surface(mf.transform, mf.sharedMesh); }
            }
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1; float busy = _ik != null ? (right ? _ik.RightNow : _ik.LeftNow) : 0f;
                float wr = Mathf.SmoothStep(0f, 1f, _rest) * (1f - busy);
                var sh = _an.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); var h = _an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                if (sh == null || h == null) continue;
                float sd = right ? 1f : -1f; var r = transform.right * sd; var f = transform.forward;
                if (wr > 0.001f && _hold < 0.999f)
                {
                    // the palm on the tabletop: turn the hand flat first, then bring its palm (not its wrist) to the spot
                    var fingers = right ? FingersR : FingersL; var q = HandHold.HandRotation(_an, right, Vector3.down, fingers);
                    var spot = right ? RestR : RestL;
                    if (HandHold.Palm(_an, right, out var pc, out _, out _))
                    {
                        var off = q * Quaternion.Inverse(h.rotation) * (pc - h.position);
                        HandHold.ArmTo(_an, right, spot + Vector3.up * 0.006f - off, sh.position + r * 0.34f + Vector3.down * 0.26f - f * 0.02f, wr);
                        h.rotation = Quaternion.Slerp(h.rotation, q, wr);
                    }
                }
                if (_hold > 0.001f && _s != null)
                {
                    float up = 1f - Mathf.Clamp01(FoodLift / 0.1f);
                    HandHold.CupHand(_an, transform, right, _s, r + Vector3.up * 0.85f * up - Vector3.up * 0.12f * (1f - up), f + Vector3.up * (0.2f - 0.5f * up) - r * 0.12f, Mathf.SmoothStep(0f, 1f, _hold) * (1f - busy));
                }
            }
            for (int k = 0; k < 2; k++) { OutOfTop(k == 1); FingersUp(k == 1); }
            if (DemoBoot.CaptureDir != null && _rest > 0.99f && Time.frameCount % 5 == 0) Check();
        }

        /// <summary>A hand on its way past the table (out of her pocket, up to the plate) goes round its edge or over it, the shorter way.</summary>
        void OutOfTop(bool right)
        {
            var el = _an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm); var h = _an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var sh = _an.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); if (el == null || h == null || sh == null) return;
            for (int pass = 0; pass < 3; pass++)
            {
                var push = Vector3.zero; float most = 0.001f;
                void Test(Vector3 p, float r, float lever)
                {
                    var l = p - Centre; l.y = 0f; float m = l.magnitude; if (m > TableR || m < 0.01f || p.y < TopY - 0.06f) return;
                    float up = TopY + 0.001f - (p.y - r); if (up <= 0f) return; float side = TableR + 0.004f - m;
                    float d = Mathf.Min(up, side) / lever; if (d <= most) return; most = d; push = up <= side ? Vector3.up * d : l / m * d;
                }
                Test(h.position, 0.022f, 1f); Test(Vector3.Lerp(el.position, h.position, 0.67f), 0.022f, 0.67f); Test(Vector3.Lerp(el.position, h.position, 0.34f), 0.022f, 0.5f);
                if (HandHold.Palm(_an, right, out var pc, out _, out _)) Test(pc, 0.002f, 1f);
                if (push == Vector3.zero) return;
                var q = h.rotation; HandHold.ArmTo(_an, right, h.position + Vector3.ClampMagnitude(push, 0.12f), el.position, 1f); h.rotation = q;
            }
        }
        /// <summary>Whatever the hand is doing, no finger goes into the tabletop: a finger whose tip is below it is uncurled, joint by joint,
        /// until the tip lies on it (the clip's relaxed curl would put the tips 2 cm inside when the palm lies flat).</summary>
        void FingersUp(bool right)
        {
            foreach (var fg in HandHold.Fingers(_an, right))
            {
                if (fg == null || fg.Length < 2) continue; var tip = fg[fg.Length - 1]; if (tip == null) continue;
                for (int pass = 0; pass < 3; pass++)
                    for (int j = fg.Length - 2; j >= 0; j--)
                    {
                        if (fg[j] == null) continue; var p = tip.position; var l = p - Centre; l.y = 0f;
                        float low = TopY + 0.009f - p.y; if (low <= 0.0005f || l.magnitude > TableR || p.y < TopY - 0.06f) continue;
                        var d = p - fg[j].position; float flat = new Vector2(d.x, d.z).magnitude; if (flat < 0.004f) continue;
                        float a0 = Mathf.Atan2(d.y, flat), a1 = Mathf.Asin(Mathf.Clamp((d.y + low) / d.magnitude, -0.99f, 0.99f));
                        fg[j].rotation = Quaternion.AngleAxis(Mathf.Clamp((a1 - a0) * Mathf.Rad2Deg, 0f, 25f), Vector3.Cross(d, Vector3.up).normalized) * fg[j].rotation;
                    }
            }
        }
        void Check()
        {
            Frames++; bool table = false, legs = false;
            bool InTop(Vector3 p, float r, out float deep) { deep = 0f; var l = p - Centre; l.y = 0f; if (l.magnitude > TableR - 0.005f || p.y < TopY - 0.06f) return false; deep = TopY - (p.y - r); return deep > 0.006f; }
            var lu = new[] { (_an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), _an.GetBoneTransform(HumanBodyBones.LeftLowerLeg)), (_an.GetBoneTransform(HumanBodyBones.RightUpperLeg), _an.GetBoneTransform(HumanBodyBones.RightLowerLeg)) };
            void Test(Vector3 p, float r, string what)
            {
                if (InTop(p, r, out float d)) { table = true; if (d > WorstTable) WorstTable = d; _what.TryGetValue(what + " / table", out int n); _what[what + " / table"] = n + 1; }
                foreach (var (a, b) in lu)
                {
                    if (a == null || b == null) continue; var ab = b.position - a.position; var q = a.position + ab * Mathf.Clamp01(Vector3.Dot(p - a.position, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float depth = 0.068f + r - (p - q).magnitude; if (depth > 0.012f) { legs = true; if (depth > WorstLeg) WorstLeg = depth; _what.TryGetValue(what + " / thigh", out int n); _what[what + " / thigh"] = n + 1; }
                }
            }
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1; string s = right ? "right " : "left ";
                var el = _an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm); var h = _an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                if (el != null && h != null) for (int i = 1; i <= 3; i++) Test(Vector3.Lerp(el.position, h.position, i / 3f), 0.022f, s + (i == 3 ? "wrist" : "forearm"));
                if (HandHold.Palm(_an, right, out var pc, out _, out _)) Test(pc, 0.002f, s + "palm");
                foreach (var fg in HandHold.Fingers(_an, right)) if (fg != null && fg.Length > 0 && fg[fg.Length - 1] != null) Test(fg[fg.Length - 1].position, 0.004f, s + "finger");
            }
            foreach (var (a, b) in lu) if (b != null && b.position.y + 0.05f > TopY - 0.045f && (new Vector3(b.position.x, 0f, b.position.z) - new Vector3(Centre.x, 0f, Centre.z)).magnitude < TableR) { KneesHigh++; break; }
            if (table) InTable++; if (legs) InLegs++;
        }
        static string Summary()
        {
            if (Frames == 0) return null; var l = new List<string>(); foreach (var kv in _what) l.Add($"{kv.Key} {kv.Value}");
            return $"MEAL HANDS (QF48 3): {Frames} samples of both drawn arms at the galley table - through the tabletop in {InTable} (deepest {WorstTable * 100f:0.0} cm), through her thighs in {InLegs} (deepest {WorstLeg * 100f:0.0} cm), a knee up against the table in {KneesHigh}{(l.Count > 0 ? " (" + string.Join(", ", l) + ")" : "")} - {(InTable + InLegs <= Frames * 0.01f ? "PASS" : "FAIL")}";
        }
    }
}
