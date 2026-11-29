using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 14 — a Cetacean of Europa (Tools/Blender/cleanup_cetacean.py: Spine0 (head) … Spine7 (flukes), FinL, FinR; no
    /// clips). The swim is procedural: an up-and-down wave runs from the head to the flukes (stronger toward the tail, faster
    /// with speed), the body bends into its turns, the pectoral fins sway slowly. It moves along a loop of points, follows a
    /// target (the guide escorting the bike), glides to a spot and holds there (the keeper), or is placed by a scene.
    /// <see cref="Voice"/>: while that source plays, the head nods and the fins lift with its loudness (the keeper speaks -
    /// no mouth). <see cref="Call"/> plays one of its calls from where it is.
    /// </summary>
    public class Cetacean : MonoBehaviour
    {
        public enum Mode { Hold, Loop, Follow, GlideTo, Talk }
        public Mode Current = Mode.Hold;
        public Vector3[] Points;
        public float Speed = 4f, TurnRate = 40f, Wave = 7f, WaveRate = 0.9f;
        public Transform FollowTarget; public Vector3 FollowOffset;
        public AudioSource Voice;
        public float Talk { get; private set; }
        Transform[] _spine; Transform _finL, _finR;
        Quaternion[] _rest; Quaternion _restL, _restR;
        Vector3 _holdAt, _glideTo; float _glideSpeed; int _i; float _phase, _turn, _speedNow;
        readonly float[] _buf = new float[256];

        // ---------------------------------------------------------------- QF45 (2 / 8): its real body, from its mesh
        /// <summary>Every Cetacean in the scene (the dialogue-camera check, DialogueFraming).</summary>
        public static readonly List<Cetacean> All = new List<Cetacean>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        /// <summary>Body measurements in root space, from the mesh as made: the nose tip, the middle of the head (0.12 of the body's
        /// length back from the nose), its radius there, and the half-height of twelve slices from nose to flukes.</summary>
        public Vector3 NoseLocal { get; private set; } public Vector3 HeadLocal { get; private set; }
        public float HeadRadius { get; private set; } = 1f; public float Length { get; private set; } = 10f;
        Vector3[] _slice; float[] _sliceR;
        public Vector3 Nose => transform.TransformPoint(NoseLocal);
        /// <summary>The middle of the head - what a camera looks at (never the pivot, which is in the middle of a 16 m body).</summary>
        public Vector3 HeadPoint => transform.TransformPoint(HeadLocal);
        void MeasureBody()
        {
            NoseLocal = Vector3.forward * 5f; HeadLocal = Vector3.forward * 4f; _slice = new Vector3[0]; _sliceR = new float[0];
            var smr = GetComponentInChildren<SkinnedMeshRenderer>(true); if (smr == null || smr.sharedMesh == null) return;
            var m = new Mesh(); smr.BakeMesh(m, true);
            var v = m.vertices; var w2l = transform.worldToLocalMatrix;
            // the bake's scale convention differs per import (QF32): the placement whose length fits its own spine is the right one
            float span = _spine[0] != null && _spine[7] != null ? Vector3.Distance(transform.InverseTransformPoint(_spine[0].position), transform.InverseTransformPoint(_spine[7].position)) : 0f;
            Matrix4x4 to = w2l * smr.transform.localToWorldMatrix, alt = w2l * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            float LenOf(Matrix4x4 q) { float a0 = float.MaxValue, a1 = float.MinValue; for (int i = 0; i < v.Length; i += 5) { float z = q.MultiplyPoint3x4(v[i]).z; a0 = Mathf.Min(a0, z); a1 = Mathf.Max(a1, z); } return a1 - a0; }
            if (span > 0.1f && Mathf.Abs(Mathf.Log(Mathf.Max(0.01f, LenOf(alt) / (span * 1.2f)))) < Mathf.Abs(Mathf.Log(Mathf.Max(0.01f, LenOf(to) / (span * 1.2f))))) to = alt;
            float z0 = float.MaxValue, z1 = float.MinValue;
            for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); z0 = Mathf.Min(z0, v[i].z); z1 = Mathf.Max(z1, v[i].z); }
            Destroy(m); if (v.Length == 0) return;
            Length = z1 - z0;
            const int N = 12; _slice = new Vector3[N]; _sliceR = new float[N];
            for (int k = 0; k < N; k++)
            {
                // (the pectoral fins are not the body: a slice is measured by its height)
                float a = z1 - Length * k / N, b = z1 - Length * (k + 1) / N, lo = float.MaxValue, hi = float.MinValue, x = 0f; int n = 0;
                for (int i = 0; i < v.Length; i++) if (v[i].z <= a && v[i].z > b) { n++; lo = Mathf.Min(lo, v[i].y); hi = Mathf.Max(hi, v[i].y); x += v[i].x; }
                if (n == 0) { _slice[k] = new Vector3(0f, 0f, (a + b) * 0.5f); _sliceR[k] = 0.1f; continue; }
                _slice[k] = new Vector3(x / n, (lo + hi) * 0.5f, (a + b) * 0.5f); _sliceR[k] = (hi - lo) * 0.5f;
            }
            NoseLocal = new Vector3(_slice[0].x, _slice[0].y, z1);
            HeadLocal = new Vector3(_slice[1].x, _slice[1].y, z1 - Length * 0.12f); HeadRadius = Mathf.Max(0.2f, _sliceR[1]);
        }
        public string BodyReport() => $"{name}: {Length:0.0} m long, nose {NoseLocal.z:0.0} m ahead of its pivot, head radius {HeadRadius:0.00} m";
        /// <summary>Is a point inside its body (plus a margin)? Along the slices from nose to flukes.</summary>
        public bool Inside(Vector3 world, float margin)
        {
            if (_slice == null) return false;
            for (int k = 0; k + 1 < _slice.Length; k++)
            {
                var a = transform.TransformPoint(_slice[k]); var b = transform.TransformPoint(_slice[k + 1]); var ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(world - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                if ((a + ab * u - world).magnitude < Mathf.Lerp(_sliceR[k], _sliceR[k + 1], u) * transform.lossyScale.x + margin) return true;
            }
            return false;
        }
        /// <summary>Does the segment a - b pass through its body?</summary>
        public bool Blocks(Vector3 a, Vector3 b, float margin = 0f) { float len = Vector3.Distance(a, b); int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.35f), 2, 80); for (int i = 1; i < n; i++) if (Inside(Vector3.Lerp(a, b, i / (float)n), margin)) return true; return false; }

        // ---------------------------------------------------------------- QF45 (2): it talks to somebody's face
        System.Func<Vector3> _listener; Vector3 _noseAt, _talkVel;
        /// <summary>It slows, banks round and holds with its nose at <paramref name="noseAt"/>, its face toward the listener's eyes
        /// (a gentle hover, the flukes and fins still moving), until another order.</summary>
        public void TalkTo(System.Func<Vector3> listenerEyes, Vector3 noseAt) { if (Current != Mode.Talk) { _level = Quaternion.LookRotation(transform.forward); _talkVel = transform.forward * _speedNow; } _listener = listenerEyes; _noseAt = noseAt; Current = Mode.Talk; }
        /// <summary>At a cut (never on screen): already close and half turned, so the shot sees it bank the last of the way round.</summary>
        public void StageTalk(System.Func<Vector3> listenerEyes, Vector3 noseAt, float turnLeft = 28f)
        {
            TalkTo(listenerEyes, noseAt);
            var q = TalkRotation(); _level = q * Quaternion.Euler(0f, turnLeft, 0f); transform.rotation = _level;
            transform.position = noseAt - q * NoseLocal * transform.lossyScale.x - (q * Vector3.forward) * 1.2f; _talkVel = Vector3.zero; _speedNow = 0f; _turn = 0f;
        }
        Quaternion _level = Quaternion.identity; float _bank;
        Quaternion TalkRotation()
        {
            var d = (_listener != null ? _listener() : _noseAt + Vector3.forward) - _noseAt; if (d.sqrMagnitude < 0.01f) return _level;
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, -10f, 10f); d.y = 0f;
            return d.sqrMagnitude < 1e-4f ? _level : Quaternion.LookRotation(d.normalized) * Quaternion.Euler(pitch, 0f, 0f);
        }
        /// <summary>How far its face is turned from the listener (degrees), and how far its nose is from its mark (m).</summary>
        public float FacingError => _listener == null ? 180f : Vector3.Angle(transform.forward, _listener() - HeadPoint);
        public float MarkError => Vector3.Distance(Nose, _noseAt);
        public bool Talking => Current == Mode.Talk;

        void Awake()
        {
            var all = GetComponentsInChildren<Transform>(true);
            _spine = new Transform[8];
            foreach (var t in all)
            {
                for (int i = 0; i < 8; i++) if (t.name == "Spine" + i) _spine[i] = t;
                if (t.name == "FinL") _finL = t; if (t.name == "FinR") _finR = t;
            }
            _rest = new Quaternion[8];
            for (int i = 0; i < 8; i++) if (_spine[i] != null) _rest[i] = _spine[i].localRotation;
            if (_finL != null) _restL = _finL.localRotation; if (_finR != null) _restR = _finR.localRotation;
            _holdAt = transform.position; _phase = Random.value * 10f;
            MeasureBody();
        }

        public void Hold(Vector3 at) { Current = Mode.Hold; _holdAt = at; }
        public void HoldHere() => Hold(transform.position);
        public void Loop(Vector3[] pts, float speed) { Points = pts; Speed = speed; Current = Mode.Loop; _i = 0; }
        public void Follow(Transform t, Vector3 offset, float speed) { FollowTarget = t; FollowOffset = offset; Speed = speed; Current = Mode.Follow; }
        public void GlideTo(Vector3 p, float speed) { _glideTo = p; _glideSpeed = speed; Current = Mode.GlideTo; }
        public bool Arrived => Current != Mode.GlideTo || (transform.position - _glideTo).magnitude < 0.6f;

        public void Call(string sfx, float volume = 0.8f, float range = 400f) => AudioKit.Play(sfx, transform.position, volume, 0.05f, AudioKit.Bus.Sfx, range);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (Current == Mode.Talk) { TalkUpdate(dt); return; }
            Vector3 want; float sp;
            switch (Current)
            {
                case Mode.Loop:
                    if (Points == null || Points.Length == 0) { want = transform.position; sp = 0f; break; }
                    want = Points[_i]; sp = Speed;
                    if ((want - transform.position).magnitude < Mathf.Max(2f, Speed * 0.8f)) _i = (_i + 1) % Points.Length;
                    break;
                case Mode.Follow:
                    if (FollowTarget == null) { want = transform.position; sp = 0f; break; }
                    var off = FollowTarget.right * FollowOffset.x + Vector3.up * FollowOffset.y + FollowTarget.forward * FollowOffset.z;
                    want = FollowTarget.position + off;
                    float dist = (want - transform.position).magnitude;
                    sp = Mathf.Clamp(dist * 0.9f, 0f, Speed);
                    break;
                case Mode.GlideTo:
                    want = _glideTo; sp = Mathf.Min(_glideSpeed, (want - transform.position).magnitude * 1.2f);
                    break;
                default:
                    want = _holdAt + new Vector3(Mathf.Sin(_phase * 0.21f), Mathf.Sin(_phase * 0.17f) * 0.5f, Mathf.Cos(_phase * 0.19f)) * 0.6f;
                    sp = Mathf.Min(1.2f, (want - transform.position).magnitude);
                    break;
            }
            _speedNow = Mathf.MoveTowards(_speedNow, sp, dt * Mathf.Max(1f, Speed * 0.5f));
            var to = want - transform.position;
            if (to.sqrMagnitude > 0.04f && _speedNow > 0.05f)
            {
                var q = Quaternion.LookRotation(to.normalized, Vector3.up);
                float before = transform.eulerAngles.y;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, q, TurnRate * dt);
                _turn = Mathf.Lerp(_turn, Mathf.DeltaAngle(before, transform.eulerAngles.y) / dt, dt * 3f);
                transform.position += transform.forward * _speedNow * dt;
            }
            else { _turn = Mathf.Lerp(_turn, 0f, dt * 2f); if (Current == Mode.Hold) transform.position = Vector3.Lerp(transform.position, want, dt * 0.5f); }
            Beat(dt);
        }
        void TalkUpdate(float dt)
        {
            var q = TalkRotation(); float k = transform.lossyScale.x;
            var mark = _noseAt - q * NoseLocal * k + new Vector3(Mathf.Sin(_phase * 0.23f) * 0.12f, Mathf.Sin(_phase * 0.31f) * 0.16f, 0f);
            var to = mark - transform.position; float far = to.magnitude;
            // far from its mark it swims there nose first; the last few metres it banks round to face her and drifts in
            var want = far > 9f ? Quaternion.LookRotation(to.normalized) : far > 4f ? Quaternion.Slerp(q, Quaternion.LookRotation(to.normalized), (far - 4f) / 5f) : q;
            float before = _level.eulerAngles.y, ang = Quaternion.Angle(_level, want);
            _level = Quaternion.RotateTowards(_level, want, Mathf.Min(TurnRate * 1.3f, 4f + ang * 1.6f) * dt);          // eases out as it comes round
            _turn = Mathf.Lerp(_turn, Mathf.DeltaAngle(before, _level.eulerAngles.y) / dt, dt * 3f);
            _bank = Mathf.Lerp(_bank, Mathf.Clamp(-_turn * 0.45f, -18f, 18f), dt * 2.5f);
            transform.rotation = _level * Quaternion.Euler(0f, 0f, _bank);
            var p0 = transform.position;
            transform.position = Vector3.SmoothDamp(p0, mark, ref _talkVel, 0.9f, Mathf.Max(6f, Speed * 1.6f), dt);
            _speedNow = Mathf.Lerp(_speedNow, (transform.position - p0).magnitude / dt, dt * 3f);
            Beat(dt);
        }
        void Beat(float dt)
        {
            _phase += dt * WaveRate * (1f + _speedNow / Mathf.Max(1f, Speed)) * Mathf.PI * 2f * 0.5f;
            // the voice's loudness (the keeper speaks)
            float lvl = 0f;
            if (Voice != null && Voice.isPlaying) { Voice.GetOutputData(_buf, 0); foreach (var v in _buf) lvl = Mathf.Max(lvl, Mathf.Abs(v)); }
            Talk = Mathf.Lerp(Talk, Mathf.Clamp01(lvl * 3f), dt * 8f);
        }

        void LateUpdate()
        {
            if (_spine == null) return;
            var right = transform.right; var up = transform.up;
            for (int i = 0; i < 8; i++)
            {
                var b = _spine[i]; if (b == null) continue;
                b.localRotation = _rest[i];
                float k = (i + 1) / 8f;
                float pitch = Wave * k * k * Mathf.Sin(_phase - i * 0.75f);                         // the up-and-down beat, strongest at the flukes
                if (i == 0) pitch += -Talk * 9f + Mathf.Sin(_phase * 0.5f) * 1.5f;                   // the head nods with its voice
                float yaw = Mathf.Clamp(_turn * 0.06f, -6f, 6f) * (k - 0.3f);                         // the body bends into the turn
                b.rotation = Quaternion.AngleAxis(pitch, right) * Quaternion.AngleAxis(yaw, up) * b.rotation;
            }
            float fin = 8f * Mathf.Sin(_phase * 0.6f) + Talk * 14f;
            if (_finL != null) { _finL.localRotation = _restL; _finL.rotation = Quaternion.AngleAxis(fin, transform.forward) * _finL.rotation; }
            if (_finR != null) { _finR.localRotation = _restR; _finR.rotation = Quaternion.AngleAxis(-fin, transform.forward) * _finR.rotation; }
        }
    }
}
