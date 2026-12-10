using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (21): the proof that the Machinist's two exhaust stacks stay up. The stacks are the model's own, skinned rigidly to
    /// Spine2 since QF69 (MachinistStacksPostprocessor); a marker sits in each stack's mouth on that bone (built by
    /// FightDemoBuilderAsteroid.StackSteam). Every frame after the animator and MachinistRig: are both mouths above the shoulder
    /// bones (must be, every frame), how far from vertical do the stacks lean, is a mouth ever in front of his head bone (over
    /// his face / chest). Summary line STACKS UP (QF69 21) in every check run that has him.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class MachinistStacks : MonoBehaviour
    {
        public Animator Anim;
        public Transform TopL, TopR;
        public static int Frames, Below, InFront;
        public static float MinMargin = 99f, MaxLean;
        static string _worstState = "";
        Transform _shL, _shR, _head;

        void Start()
        {
            if (Anim == null) Anim = GetComponentInChildren<Animator>();
            if (Anim != null && Anim.isHuman)
            {
                _shL = Anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); _shR = Anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                _head = Anim.GetBoneTransform(HumanBodyBones.Head);
            }
            if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log($"STACKS UP (QF69 21): watching '{name}' - stack mouths {(TopL != null ? "L" : "-")}{(TopR != null ? "R" : "-")}, shoulders {(_shL != null && _shR != null ? "found" : "MISSING")}");
        }

        void LateUpdate()
        {
            if (DemoBoot.CaptureDir == null || _shL == null || _shR == null || !isActiveAndEnabled) return;
            if (TopL == null && TopR == null) return;
            float sh = Mathf.Max(_shL.position.y, _shR.position.y);
            float margin = 99f, lean = 0f; bool front = false;
            foreach (var t in new[] { TopL, TopR })
            {
                if (t == null) continue;
                margin = Mathf.Min(margin, t.position.y - sh);
                lean = Mathf.Max(lean, Vector3.Angle(t.forward, Vector3.up));          // the marker's +z runs up the stack
                if (_head != null && Vector3.Dot(t.position - _head.position, transform.forward) > 0.15f * Mathf.Max(0.3f, transform.lossyScale.y)) front = true;   // a mouth 15 cm+ ahead of the head = over his face / chest
            }
            Frames++;
            if (margin < 0f) Below++;
            if (front) InFront++;
            if (margin < MinMargin) MinMargin = margin;
            if (lean > MaxLean) { MaxLean = lean; _worstState = StateName(); }
            if (DemoBoot.Qf69) CaptureOnce();
        }

        // -qf69: the stacks from the front, the side and the back, the first time he is in each kind of clip (idle / walk / an attack)
        readonly System.Collections.Generic.HashSet<string> _shot = new System.Collections.Generic.HashSet<string>();
        float _shotCd;
        void CaptureOnce()
        {
            _shotCd -= Time.deltaTime;
            if (_shotCd > 0f || ChapterCapture.I == null) return;
            string clip = StateName().ToLowerInvariant(), kind = null;
            if (clip.Contains("idle")) kind = clip.Contains("fight") ? "fight_idle" : "idle";
            else if (clip.Contains("walk")) kind = "walk";
            else if (clip.Contains("swipe") || clip.Contains("punch") || clip.Contains("roar")) kind = "attack_" + (clip.Contains("swipe") ? "swipe" : clip.Contains("punch") ? "punch" : "roar");
            else if (clip.Contains("down") || clip.Contains("dazed") || clip.Contains("kneel") || clip.Contains("hit")) kind = "stunned_" + (clip.Contains("dazed") ? "dazed" : clip.Contains("kneel") ? "kneel" : clip.Contains("hit") ? "hit" : "down");
            if (kind == null || !_shot.Add(kind)) return;
            _shotCd = 1.5f;
            StartCoroutine(Views(kind));
        }
        System.Collections.IEnumerator Views(string kind)
        {
            float h = Mathf.Max(0.3f, transform.lossyScale.y) * 4f;           // he is 4 m tall
            var c = transform.position + Vector3.up * h * 0.78f;
            var f = transform.forward; var r = transform.right;
            foreach (var (view, dir) in new[] { ("front", f), ("side", r), ("back", -f) })
            {
                var pos = c + dir * h * 2.1f + Vector3.up * h * 0.1f;
                ImageGate.Expect(transform, "the Machinist's exhaust stacks (QF69 21)", 0f, "qf69_stacks_" + kind + "_" + view);
                ChapterCapture.I.Log($"STACKS UP (QF69 21) {kind} {view}: mouths {(TopL != null && _shL != null ? TopL.position.y - _shL.position.y : 0f):+0.00;-0.00} / {(TopR != null && _shR != null ? TopR.position.y - _shR.position.y : 0f):+0.00;-0.00} m above the shoulder bones, lean {(TopL != null ? Vector3.Angle(TopL.forward, Vector3.up) : 0f):0} / {(TopR != null ? Vector3.Angle(TopR.forward, Vector3.up) : 0f):0} deg");
                yield return ChapterCapture.I.ShotFrom("qf69_stacks_" + kind + "_" + view, pos, c, 40f);
            }
        }

        string StateName()
        {
            if (Anim == null || Anim.runtimeAnimatorController == null) return "?";
            var ci = Anim.GetCurrentAnimatorClipInfo(0);
            return ci.Length > 0 && ci[0].clip != null ? ci[0].clip.name : "?";
        }

        public static string Summary() =>
            $"STACKS UP (QF69 21): {Frames} frames - stack mouths below his shoulder bones in {Below} (must be 0), smallest margin {MinMargin:+0.00;-0.00} m above them, " +
            $"a mouth in front of his head bone (over his face / chest) in {InFront} (must be 0), largest lean from vertical {MaxLean:0} deg (in '{_worstState}')";
    }
}
