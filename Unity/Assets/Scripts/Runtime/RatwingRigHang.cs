using System.Collections;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (5) - Ratwing hangs like a bat. Dan: "hanging from the other side of the platform he is on". How the hang is made:
    ///  - the pose is his own authored one: the Round 4 wake "sequence" opens with him hanging asleep, his wings wrapped round him
    ///    as a cloak; the held frame is 4.2 s in (awake, eyes lit, wings still wrapped) - never his standing idle turned over;
    ///  - his body is placed every frame by his FEET: both feet come up behind the bar (his toes are one straight bone, 21 cm long,
    ///    so the balls of his feet stand exactly that far back along the line that touches it), each leg is solved onto its place
    ///    (two-bone IK), and the toes turn forward over the top until the claw tips rest on it, just past its crest. The gap of each claw to the bar is measured
    ///    every frame (RATWING HANG (QF46 5): both feet must stay within 1.5 cm of it, never more than 1 cm inside);
    ///  - life: a slow sway about the bar, breathing, the head (neck + skull) turned to look at <see cref="LookTo"/>, the jaw on
    ///    his voice, one wing flicking open (<see cref="FlickWing"/>);
    ///  - the exit (<see cref="LetGo"/>) is the same clip running on: the wings unfold (the claws still hold), he lets go, drops
    ///    head first, brakes and swings upright - then he flies on from exactly there (the hips' path is eased, never jumped).
    /// </summary>
    public partial class RatwingRig
    {
        /// <summary>The bar he hangs from: its middle, its half length and radius. It runs along his sideways axis.</summary>
        [System.NonSerialized] public Vector3 HangBar; [System.NonSerialized] public float BarRadius = 0.05f, BarHalf = 1.5f;
        [System.NonSerialized] public Vector3? LookTo;
        const float SeqLength = 10f, HangT = 4.2f, UnfurlT = 4.5f, LetGoT = 6.5f, UprightT = 7.62f;
        bool _seqOn; float _seqT = HangT, _hold = 1f, _flick, _flickTo; Vector3 _headAxis = Vector3.up, _hipsP, _hipsV; bool _hipsOk; float _smooth;
        class HangLeg { public Transform U, L, F, T; public Vector3 Tip; public float Side; }
        const float Hook = 20f * Mathf.Deg2Rad;         // how far past the crest the claws come down
        HangLeg[] _legs; Transform _eyes; Transform _wingTipL;

        // ---- the check
        static int _hFrames, _hBad; static float _hMin = 9f, _hMax = -9f; static string _hBadAt = "-";
        public static bool HangAny => _hFrames > 0;
        public static string HangSummary() => $"RATWING HANG (QF46 5) SUMMARY: {_hFrames} frames hanging - each claw's gap to the bar {_hMin * 100f:+0.0;-0.0} to {_hMax * 100f:+0.0;-0.0} cm (both feet), frames off it or inside it {_hBad} (must be 0){(_hBad > 0 ? "; first " + _hBadAt : "")}";
        public string HangReport()
        {
            if (_legs == null) return "RATWING HANG (QF46 5): no leg bones";
            var t = HangBar; float top = float.MinValue; foreach (var g in _legs) top = Mathf.Max(top, g.F.position.y);
            return $"RATWING HANG (QF46 5): left claw {Gap(_legs[0]) * 100f:+0.0;-0.0} cm, right claw {Gap(_legs[1]) * 100f:+0.0;-0.0} cm from the bar's surface (bar at {t}, radius {BarRadius * 100f:0.0} cm); ankles {(t.y - top) * 100f:0} cm below it, head {(t.y - (_head != null ? _head.position.y : t.y)):0.00} m below it, hips above his head: {(_hips != null && _head != null && _hips.position.y > _head.position.y ? "yes (upside down)" : "NO")}";
        }

        void HangBones(System.Func<string, Transform> f)
        {
            _eyes = f("eyes"); _wingTipL = f("wing_f1b.L");
            if (_neck != null && _head != null) { var a = _neck.InverseTransformPoint(_head.position); if (a.sqrMagnitude > 1e-10f) _headAxis = a.normalized; }
            var l = new HangLeg { U = f("thigh.L"), L = f("shin.L"), F = f("foot.L"), T = f("toes.L") };
            var r = new HangLeg { U = f("thigh.R"), L = f("shin.R"), F = f("foot.R"), T = f("toes.R") };
            foreach (var g in new[] { l, r }) { if (g.U == null || g.L == null || g.F == null || g.T == null) return; g.Tip = g.T.localPosition; }   // the toes bone is as long as the foot bone and lies along the same local axis
            _legs = new[] { l, r };
        }
        Vector3 TipOf(HangLeg g) => g.T.TransformPoint(g.Tip);
        Vector3 BarAxis => transform.right;
        float Gap(HangLeg g)
        {
            var d = TipOf(g) - HangBar; float along = Mathf.Clamp(Vector3.Dot(d, BarAxis), -BarHalf, BarHalf);
            return (d - BarAxis * along).magnitude - BarRadius;
        }

        /// <summary>Hang from a bar now (its middle; he faces <paramref name="face"/>, the bar runs across him).</summary>
        public void HangOn(Vector3 bar, Vector3 face, float radius, float half)
        {
            face.y = 0f; if (face.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(face);
            HangBar = bar; BarRadius = radius; BarHalf = half; transform.position = new Vector3(bar.x, 0f, bar.z); Height = bar.y - 3.93f;
            if (Body != null) { Body.localPosition = new Vector3(0f, Height, 0f); Body.localRotation = Quaternion.identity; }
            Now = Mode.Hang; _seqT = HangT; _hold = 1f; _seqOn = false; _smooth = 0f; _hipsOk = false; _flick = _flickTo = 0f;
        }
        /// <summary>One wing flicks open and folds round him again.</summary>
        public void FlickWing() { StartCoroutine(FlickRun()); }
        IEnumerator FlickRun()
        {
            _flickTo = 1f; AudioKit.Play("wing_flutter", HangBar + Vector3.down * 1.6f, 0.6f, 0.1f, AudioKit.Bus.Sfx, 40f);
            for (float t = 0f; t < 0.95f; t += Time.deltaTime) yield return null;
            _flickTo = 0f;
        }
        /// <summary>He unfolds his wings (still holding on), lets go, drops, brakes and swings upright; then he is flying (Mode.Fly)
        /// from exactly where he is. <paramref name="unfolded"/> = the wings are
        /// wide open; <paramref name="falling"/> = 0 he lets go, 1 he falls head first, 2 he swings upright (for the camera).</summary>
        public IEnumerator LetGo(System.Action unfolded = null, System.Action<int> falling = null)
        {
            if (Now != Mode.Hang) yield break;
            LookTo = null; _flickTo = 0f; AudioKit.Play("ratwing_flap", HangBar + Vector3.down, 0.9f, 0f, AudioKit.Bus.Sfx, 60f);
            for (_seqT = UnfurlT; _seqT < LetGoT; _seqT += Time.deltaTime * 1.55f) yield return null;
            _seqT = LetGoT; unfolded?.Invoke();
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) yield return null;       // (held open a moment: the shot)
            Now = Mode.Drop; int told = 0; falling?.Invoke(0);
            for (; _seqT < UprightT; _seqT += Time.deltaTime)
            {
                _hold = Mathf.MoveTowards(_hold, 0f, Time.deltaTime / 0.16f);
                if (told < 2 && _seqT > LetGoT + (told == 0 ? 0.48f : 0.86f)) falling?.Invoke(++told);
                yield return null;
            }
            // flying on from here: his ground spot and height follow his hips
            if (_hips != null && Body != null)
            {
                var at = _hips.position - transform.forward * 0.155f; var keep = Body.position;
                transform.position = new Vector3(at.x, 0f, at.z); Height = _hips.position.y - 1.10f; Body.position = keep;
                _lastPos = transform.position;
            }
            _hold = 0f; Now = Mode.Fly; SnapOpen(); _smooth = 1f;
            if (Anim != null) Anim.CrossFadeInFixedTime("idle", 0.35f, 0, Random.value);
            _seqOn = false; _seqT = HangT;
        }

        void Update()
        {
            bool want = Now == Mode.Hang || Now == Mode.Drop;
            if (Anim == null || !Anim.isActiveAndEnabled || Anim.runtimeAnimatorController == null) return;
            if (want) { _seqOn = true; Anim.Play("sequence", 0, _seqT / SeqLength); }
            else if (_seqOn) { _seqOn = false; Anim.CrossFadeInFixedTime("idle", 0.3f, 0, Random.value); _smooth = 1f; }
        }

        /// <summary>After a hang the clip's root and his flight meet: the hips' own path is eased from one to the other.</summary>
        void HipsSmooth(float dt)
        {
            if (_hips == null || Body == null) return;
            var raw = _hips.position;
            if (_smooth > 0f && _hipsOk)
            {
                _smooth = Mathf.Max(0f, _smooth - dt / 1.0f);
                _hipsP = Vector3.SmoothDamp(_hipsP, raw, ref _hipsV, 0.22f, Mathf.Infinity, dt);
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_smooth * 1.4f));
                Body.position += (_hipsP - raw) * w; return;
            }
            if (_hipsOk) _hipsV = (raw - _hipsP) / dt;
            _hipsP = raw; _hipsOk = true;
        }

        void HangFrame(float dt, float t)
        {
            if (Body == null || _legs == null) return;
            var right = BarAxis; var fwd = transform.forward;
            if (_hold > 0.001f)
            {
                // the sway about the bar, then his body hung from his feet: the balls of the feet just behind the bar, the toes over it
                float calm = Now == Mode.Hang && _seqT <= HangT + 0.01f ? 1f : 0.3f;
                Body.localRotation = Quaternion.Euler((Mathf.Sin(t * 1.15f) * 2.4f + Mathf.Sin(t * 2.3f + 1f) * 0.6f) * calm, 0f, Mathf.Sin(t * 0.83f + 0.6f) * 1.7f * calm);
                if (_chest != null) _chest.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.9f) * 1.8f * calm + _talk * 3f, right) * _chest.rotation;
                var mean = (_legs[0].T.position + _legs[1].T.position) * 0.5f;
                foreach (var g in _legs) if (g.Side == 0f) g.Side = Vector3.Dot(g.T.position - mean, right) > 0f ? 1f : -1f;       // (upside down his left foot is on the other side)
                Vector3 Want(HangLeg g)
                {
                    float r = BarRadius + 0.002f, len = (TipOf(g) - g.T.position).magnitude;
                    return HangBar + right * g.Side * 0.145f + fwd * (r * Mathf.Sin(Hook) - len * Mathf.Cos(Hook)) + Vector3.up * (r * Mathf.Cos(Hook) + len * Mathf.Sin(Hook));
                } var to = (Want(_legs[0]) + Want(_legs[1])) * 0.5f;
                if (Now == Mode.Hang) Body.position += to - mean;
                foreach (var g in _legs)
                {
                    var ball = Vector3.Lerp(g.T.position, Want(g), _hold);
                    Leg(g, g.F.position + (ball - g.T.position));
                    if (Now == Mode.Hang) Curl(g, right);
                }
                if (Now == Mode.Hang && DemoBoot.CaptureDir != null && Time.timeSinceLevelLoad > 1f) Sample();
            }
            // the wing that flicks open: turned out round his long axis, away from his body
            _flick = Mathf.MoveTowards(_flick, _flickTo, dt * 4.5f);
            if (_flick > 0.001f && _wrL != null && _wingTipL != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, _flick); var axis = Vector3.up; var c = _chest != null ? _chest.position : Body.position;
                Vector3 Off(float a) { var p = _wrL.position + Quaternion.AngleAxis(a, axis) * (_wingTipL.position - _wrL.position) - c; return p; }
                float sg = Mathf.Abs(Vector3.Dot(Off(40f), right)) + Vector3.Dot(Off(40f), -fwd) > Mathf.Abs(Vector3.Dot(Off(-40f), right)) + Vector3.Dot(Off(-40f), -fwd) ? 1f : -1f;
                _wrL.rotation = Quaternion.AngleAxis(62f * k * sg, axis) * _wrL.rotation;
                if (_wuL != null) _wuL.rotation = Quaternion.AngleAxis(16f * k * sg, axis) * _wuL.rotation;
            }
        }

        /// <summary>The toes turn over the bar until the claw tip rests on it.</summary>
        void Curl(HangLeg g, Vector3 right)
        {
            var q0 = g.T.rotation; float best = 0f, bestE = 99f;
            for (int pass = 0; pass < 2; pass++)
            {
                float lo = pass == 0 ? -120f : best - 5f, hi = pass == 0 ? 120f : best + 5f, st = pass == 0 ? 5f : 0.5f;
                for (float a = lo; a <= hi; a += st)
                {
                    g.T.rotation = Quaternion.AngleAxis(a, right) * q0;
                    var d = TipOf(g) - HangBar; d -= right * Vector3.Dot(d, right);
                    // on the surface; of the two places where it is, the one over the top (hooked), not underneath
                    float e = Mathf.Abs(d.magnitude - BarRadius - 0.002f) + (d.y < 0f ? 0.3f : 0f);
                    if (e < bestE) { bestE = e; best = a; }
                }
            }
            g.T.rotation = Quaternion.AngleAxis(best, right) * q0;
        }
        static void Leg(HangLeg g, Vector3 ankle)
        {
            Vector3 a = g.U.position, b = g.L.position, c = g.F.position; var fr = g.F.rotation;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude; var at = ankle - a; if (at.sqrMagnitude < 1e-8f) return;
            float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f); var dir = at.normalized;
            var pole = Vector3.ProjectOnPlane(b - a, dir); if (pole.sqrMagnitude < 1e-8f) pole = Vector3.ProjectOnPlane(Vector3.forward, dir); pole.Normalize();
            float ang = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f));
            var knee = a + dir * Mathf.Cos(ang) * l1 + pole * Mathf.Sin(ang) * l1;
            g.U.rotation = Quaternion.FromToRotation(b - a, knee - a) * g.U.rotation;
            g.L.rotation = Quaternion.FromToRotation(g.F.position - g.L.position, a + dir * d - g.L.position) * g.L.rotation;
            g.F.rotation = fr;
        }
        void Sample()
        {
            _hFrames++; bool bad = false;
            foreach (var g in _legs) { float k = Gap(g); _hMin = Mathf.Min(_hMin, k); _hMax = Mathf.Max(_hMax, k); if (k > 0.015f || k < -0.010f) bad = true; }
            if (bad) { _hBad++; if (_hBad == 1) _hBadAt = $"at {Time.timeSinceLevelLoad:0.0} s (seq {_seqT:0.00}): {Gap(_legs[0]) * 100f:+0.0;-0.0} / {Gap(_legs[1]) * 100f:+0.0;-0.0} cm"; }
        }

        /// <summary>His head while he hangs: turned (the neck a little, the skull the rest) so his face looks at her, with small
        /// quick cocks; the voice nods it. His face = the side of the skull his eyes are on.</summary>
        void HangHead(float t)
        {
            if (_head == null || _eyes == null) return;
            Vector3 Face() { var up = _head.TransformDirection(_headAxis); var f = Vector3.ProjectOnPlane(_eyes.position - _head.position, up); return f.sqrMagnitude > 1e-8f ? f.normalized : transform.forward; }
            if (Now == Mode.Hang && LookTo.HasValue)
            {
                void Turn(Transform b, float share, float max)
                {
                    if (b == null) return;
                    var q = Quaternion.FromToRotation(Face(), (LookTo.Value - _head.position).normalized); q.ToAngleAxis(out float a, out var ax); if (a > 180f) a -= 360f;
                    if (Mathf.Abs(a) > 0.1f && !float.IsNaN(ax.x)) b.rotation = Quaternion.AngleAxis(Mathf.Clamp(a * share, -max, max), ax) * b.rotation;
                }
                Turn(_neck, 0.45f, 30f); Turn(_head, 1f, 45f);
            }
            var face = Face();
            _head.rotation = Quaternion.AngleAxis(_cock * 0.35f + (Sneer || _talk > 0.05f ? 9f * Mathf.Max(_talk, Sneer ? 0.6f : 0f) : 0f), face) * _head.rotation;
        }
    }
}
