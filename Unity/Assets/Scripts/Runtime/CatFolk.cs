using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 18 — a Cattalus cat (citizens, Juniper, the Steward, the Announcer on the screen; Duchess on her own rig with the
    /// same bone names): Panther's rigged cat with its own fur, size and accessories, his clips (idle / walk / sit / wash / jump /
    /// sleep / stretch / lie_down) played at the speed that matches its real ground speed (never gliding - the NPC GLIDE probe
    /// counts cats too), plus the procedural layer of <see cref="CatPoseOverlay"/> for the vignettes (head look-at, drinking,
    /// a paw pushing). Cats speak telepathically: no mouth - the head lifts toward the listener, the ears twitch and the tail
    /// curls with the voice's loudness.
    /// </summary>
    public class CatFolk : MonoBehaviour
    {
        public Animator Anim;
        public CatPoseOverlay Pose;
        public string Role;
        /// <summary>Ground speed (m/s) of the walk clip at playback speed 1 for a cat of scale 1 (cat_v1: 0.16; Duchess sets hers).</summary>
        public float StrideSpeed = 0.16f;
        public AudioSource Voice;
        public Transform LookTarget;
        /// <summary>QF46 (10): what this cat looks at now (the box, the shelf, the paper) - always wins over <see cref="LookTarget"/>
        /// (the listener every line sets). Why Duchess never looked at the box: LateUpdate below wrote Pose.LookAt every frame from
        /// LookTarget, so every look the story set (Pose.LookAt = the box) was gone before it was drawn, and each line set
        /// LookTarget to 7. Set a Gaze instead; Pose.LookAt is now only touched by whoever set it.</summary>
        public Transform Gaze; public Vector3 GazeOffset;
        bool _myLook;
        /// <summary>The head bone and the direction its face points, in the bone's own space (taken from the bind pose).</summary>
        public Transform Head { get; private set; }
        public Vector3 HeadForward { get; private set; } = Vector3.forward;
        public string State { get; private set; } = "idle";
        /// <summary>Clips this cat plays as another ("sit=idle,wash=idle"): Duchess's auto-rig distorts some clips (for Dan).</summary>
        public string ClipMap;
        string Mapped(string clip) { if (string.IsNullOrEmpty(ClipMap)) return clip; foreach (var kv in ClipMap.Split(',')) { var p = kv.Split('='); if (p.Length == 2 && p[0].Trim() == clip) return p[1].Trim(); } return clip; }
        public bool Busy => _walk != null;
        /// <summary>QF46 (10): in the air (a hop / a leap).</summary>
        public bool Leaping { get; private set; }
        /// <summary>QF46 (10): this clip itself, whatever <see cref="ClipMap"/> says (Duchess sits in her box, her tail tucked round her).</summary>
        public void PlayRaw(string clip, float fade = 0.3f) { var m = ClipMap; ClipMap = null; Play(clip, fade); ClipMap = m; }
        Coroutine _walk; float _scale = 1f; readonly float[] _buf = new float[256];

        void Awake()
        {
            if (Anim == null) Anim = GetComponentInChildren<Animator>();
            if (Pose == null) Pose = GetComponent<CatPoseOverlay>() ?? gameObject.AddComponent<CatPoseOverlay>();
            _scale = transform.localScale.x;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "head") { Head = t; HeadForward = t.InverseTransformDirection(transform.forward).normalized; break; }
        }
        public void Play(string clip, float fade = 0.25f, float speed = 1f)
        {
            if (Anim == null || Anim.runtimeAnimatorController == null) return;
            clip = Mapped(clip); State = clip; Anim.speed = speed;
            if (Anim.HasState(0, Animator.StringToHash(clip))) Anim.CrossFadeInFixedTime(clip, fade, 0);
        }
        public void Place(Vector3 p, Vector3 facing) { if (_walk != null) { StopWalk(); Play("idle", 0.1f); } transform.position = p; var f = facing; f.y = 0f; if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f); }
        public void Face(Vector3 p) { var f = p - transform.position; f.y = 0f; if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f); }
        public void StopWalk() { if (_walk != null) { StopCoroutine(_walk); _walk = null; } }
        /// <summary>Walk (or trot) to a point at a speed; the walk clip's playback matches the real ground speed; then the hold clip.</summary>
        public Coroutine WalkTo(Vector3 to, float speed = 0.5f, string then = "idle") { StopWalk(); _walk = StartCoroutine(Walk(new List<Vector3> { to }, speed, then, false)); return _walk; }
        public Coroutine Path(List<Vector3> pts, float speed, string then = "idle", bool loop = false) { StopWalk(); _walk = StartCoroutine(Walk(pts, speed, then, loop)); return _walk; }
        /// <summary>QF46 (10): turn on the spot (the walk clip steps the paws round), never a snap.</summary>
        public IEnumerator TurnTo(Vector3 point, float degPerSec = 110f)
        {
            if (_walk != null) { StopWalk(); Play("idle", 0.15f); }
            var d = point - transform.position; d.y = 0f; if (d.sqrMagnitude < 1e-4f) yield break;
            var want = Quaternion.LookRotation(d); if (Quaternion.Angle(transform.rotation, want) < 4f) yield break;
            Play("walk", 0.15f, 2.2f);
            while (Quaternion.Angle(transform.rotation, want) > 0.5f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, want, degPerSec * Time.deltaTime); yield return null; }
            Play("idle", 0.2f);
        }
        /// <summary>QF46 (10): a jump that clears something in between: up and over an apex above both ends, the body pitching up on
        /// the way and down to land. Up first, then over: the forward speed is smoothed and the top is flat. (Tried in Blender on the drawn
        /// mesh with the jump clip: with even forward speed she reached the height too late - even an apex 27 cm over the
        /// rim took her paws through it. This path clears it by the apex's own margin.)</summary>
        public IEnumerator Leap(Vector3 to, float apexY, float duration)
        {
            Leaping = true; StopWalk(); var from = transform.position; Play("jump", 0.08f, 0.8f / Mathf.Max(0.2f, duration));
            var f = to - from; f.y = 0f; var face = f.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(f) : transform.rotation; transform.rotation = face;
            // y(u) = from + b u + c u^2, with its highest point at apexY
            float h1 = Mathf.Max(0.02f, apexY - from.y), h2 = Mathf.Max(0.02f, apexY - to.y);
            float top = Mathf.Sqrt(h1) / (Mathf.Sqrt(h1) + Mathf.Sqrt(h2));
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float q = t < top ? (top - t) / top : (t - top) / Mathf.Max(1e-3f, 1f - top);
                float y = apexY - (t < top ? h1 : h2) * Mathf.Pow(q, 2.8f);
                var p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); p.y = y; transform.position = p;
                transform.rotation = face * Quaternion.Euler(Mathf.Lerp(-40f, 10f, t) * Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI), 0f, 0f);
                yield return null;
            }
            transform.SetPositionAndRotation(to, face); Play("idle", 0.2f); Leaping = false;
        }
        IEnumerator Walk(List<Vector3> pts, float speed, string then, bool loop)
        {
            _scale = Mathf.Max(0.05f, transform.localScale.x);
            float stride = StrideSpeed * _scale;
            Play("walk", 0.2f, Mathf.Clamp(speed / Mathf.Max(0.01f, stride), 0.4f, 3.2f));
            // off the ground (a ledge, a bench): keep the height it walks at; else follow the ground
            bool onGround = Mathf.Abs(transform.position.y - Ground.Height(transform.position.x, transform.position.z)) < 0.15f;
            do
            {
                foreach (var target in pts)
                {
                    var to = target; to.y = transform.position.y;
                    // QF46 (10): she turns toward where she is going BEFORE she moves off (she used to set off at once and turn on the
                    // way: up to 0.75 s of walking backwards / sideways after a half turn)
                    { var d0 = to - transform.position; d0.y = 0f; if (d0.sqrMagnitude > 0.0025f * _scale) { var w0 = Quaternion.LookRotation(d0); while (Quaternion.Angle(transform.rotation, w0) > 25f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, w0, 130f * Time.deltaTime); yield return null; } } }
                    while ((to - transform.position).sqrMagnitude > 0.0025f * _scale)
                    {
                        var d = to - transform.position; d.y = 0f;
                        var step = Mathf.Min(d.magnitude, speed * Time.deltaTime);
                        var want = Quaternion.LookRotation(d.normalized);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 240f * Time.deltaTime);
                        transform.position += d.normalized * step;
                        if (onGround) { var p = transform.position; p.y = Ground.Height(p.x, p.z); transform.position = p; }
                        yield return null;
                    }
                }
            } while (loop);
            Play(then, 0.3f, 1f);
            _walk = null;
        }
        /// <summary>A hop (onto a low wall / into a box): the jump clip along an arc.</summary>
        public IEnumerator Hop(Vector3 to, float duration = 0.7f, float height = 0.4f)
        {
            Leaping = true; StopWalk(); var from = transform.position; Play("jump", 0.1f, 1f);
            var f = to - from; f.y = 0f; if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration) { transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * height; yield return null; }
            transform.position = to; Play("idle", 0.2f); Leaping = false;
        }

        void LateUpdate()
        {
            if (Pose == null) return;
            // the voice: head lifts toward the listener, an ear twitch on loud syllables (telepathic - no mouth)
            float lvl = 0f;
            if (Voice != null && Voice.isPlaying) { Voice.GetOutputData(_buf, 0); foreach (var s in _buf) lvl = Mathf.Max(lvl, Mathf.Abs(s)); }
            if (Gaze != null) { Pose.LookAt = Gaze.TransformPoint(GazeOffset); _myLook = true; }
            else if (LookTarget != null) { Pose.LookAt = LookTarget.position + Vector3.up * 1.4f; _myLook = true; }
            else if (_myLook) { Pose.LookAt = null; _myLook = false; }
            Pose.Tilt = Mathf.MoveTowards(Pose.Tilt, lvl > 0.08f ? 0.35f : 0f, Time.deltaTime * 2f);
            Pose.EarToward = lvl > 0.12f && LookTarget != null ? LookTarget.position : (Vector3?)null;
        }
    }
}
