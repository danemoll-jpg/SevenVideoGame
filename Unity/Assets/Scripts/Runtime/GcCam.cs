using UnityEngine;

namespace Seven
{
    /// <summary>Round 20: a player's chase camera. Behind and above the vehicle in the TRACK's frame (it rolls with loops, banks and
    /// the corkscrew so "down" is always the road), lagging a little, looking ahead; the field of view opens with speed and kicks
    /// on a boost, a small shake on landings and wall hits. In the air it eases toward the world's up.</summary>
    public class GcCam : MonoBehaviour
    {
        public GcRacer Target; public bool Split;
        public float Back = 7.2f, Up = 2.4f, LookAhead = 7f;
        /// <summary>QF53 (9): the player's view - 0 far chase (the old one, a bit higher and further back), 1 close chase (low and tight),
        /// 2 cockpit (from the rider's eyes); Y / C cycles it (saved per player), the right stick's click / Tab holds a look behind.
        /// Check runs' observer cameras (Player &lt; 0) keep the old chase.</summary>
        public int Mode, Player = -1; public bool LookBack;
        public static readonly string[] ModeNames = { "far chase", "close chase", "cockpit" };
        Transform _eye; float _halfLen = -1f; GcTankSwimmer _swimmer; bool _swimLooked;
        Camera _cam; Vector3 _pos; Quaternion _rot; Vector3 _upS = Vector3.up; float _fov, _shake; float _kick; bool _snapNext;
        public float LastFov => _fov;
        void Awake() { _cam = GetComponent<Camera>(); }
        public void Snap()
        {
            if (Target == null) return; if (_cam == null) _cam = GetComponent<Camera>();
            Desired(out _pos, out _rot); _upS = Target.transform.up; transform.SetPositionAndRotation(_pos, _rot); _fov = 64f; if (_cam != null) _cam.fieldOfView = _fov;
            Target.Event += (r, e) => { if (e == "land") _shake = Mathf.Max(_shake, 0.35f); if (e == "wall") _shake = Mathf.Max(_shake, 0.2f); if (e == "use:boost" || e == "boostpad") _kick = 1f; if (e == "pushed") _shake = 0.4f; };
        }
        void Desired(out Vector3 p, out Quaternion r)
        {
            var t = Target.transform; var up = Target.Air ? Vector3.Slerp(_upS, Vector3.up, 0.5f) : t.up;
            var fwd = Vector3.ProjectOnPlane(Target.Air ? Target.WorldVel : t.forward, up); if (fwd.sqrMagnitude < 0.01f) fwd = t.forward; fwd.Normalize();
            // look along the track a little more than along the vehicle (the heading swings while steering)
            if (!Target.Air && Target.On != null) { var tf = Target.On.Rot(Target.S + 6f) * Vector3.forward; fwd = Vector3.Slerp(fwd, Vector3.ProjectOnPlane(tf, up).normalized, 0.45f); }
            int mode = Player >= 0 ? Mode : -1;
            if (mode == 2)
            {
                // the cockpit: just in front of the rider's eyes (the head stays behind the lens), the nose and the hands below the view
                var eye = Eye(); var vf = Vector3.ProjectOnPlane(t.forward, up).normalized; if (vf.sqrMagnitude < 0.01f) vf = fwd;
                // QF65 (Dan): the young Cetacean sees from inside its tank - the lens at its head, under the water, through the glass
                p = _swimmer != null ? eye : eye + vf * 0.28f + up * 0.06f;
                var look = LookBack ? -vf : Vector3.Slerp(vf, fwd, 0.35f);
                r = Quaternion.LookRotation(look * 10f - up * (LookBack ? 0.4f : _swimmer != null ? 0.5f : 2.4f), up);
                return;
            }
            float back = mode == 1 ? Mathf.Max(HalfLen() + 3.0f, 4.6f) : mode == 0 ? 8.6f : Back; float upH = mode == 1 ? 1.35f : mode == 0 ? 3.0f : Up, ahead = mode == 1 ? 10f : LookAhead;
            back += Mathf.Clamp01(Target.V / 60f) * (mode == 1 ? 0.6f : 1.4f);
            if (LookBack && mode >= 0) { p = t.position + fwd * back + up * upH; r = Quaternion.LookRotation((t.position - fwd * ahead + up * 0.8f) - p, up); return; }
            p = t.position - fwd * back + up * upH;
            r = Quaternion.LookRotation((t.position + fwd * ahead + up * (mode == 1 ? 0.9f : 1.1f)) - p, up);
        }
        /// <summary>QF53 (9): the rider's eyes - the humanoid head bone (7, Nela, Viper, the Scree), else a bone named "head" (Duchess,
        /// Ratwing), else a point above the seat.</summary>
        Vector3 Eye()
        {
            if (_swimmer == null && !_swimLooked && Target.Visual != null) { _swimLooked = true; _swimmer = Target.Visual.GetComponentInChildren<GcTankSwimmer>(); }
            if (_swimmer != null) return _swimmer.EyeInTank();
            if (_eye == null && Target.Visual != null)
            {
                foreach (var an in Target.Visual.GetComponentsInChildren<Animator>()) if (an.isHuman) { _eye = an.GetBoneTransform(HumanBodyBones.Head); if (_eye != null) break; }
                if (_eye == null) foreach (var c in Target.Visual.GetComponentsInChildren<Transform>()) if (c.name.ToLowerInvariant() == "head" || c.name.ToLowerInvariant().EndsWith(":head")) { _eye = c; break; }
            }
            return _eye != null ? _eye.position : Target.transform.position + Target.transform.up * 1.7f;
        }
        /// <summary>Half the vehicle's length (the close chase stays clear of its tail).</summary>
        float HalfLen()
        {
            if (_halfLen > 0f || Target.Visual == null) return Mathf.Max(_halfLen, 1.8f);
            float zmin = 0f; foreach (var rr in Target.Visual.GetComponentsInChildren<Renderer>()) { if (rr.name == "HoverGlow" || rr is TrailRenderer) continue; var b = rr.bounds; foreach (var c in new[] { b.min, b.max, new Vector3(b.min.x, b.min.y, b.max.z), new Vector3(b.max.x, b.max.y, b.min.z) }) zmin = Mathf.Min(zmin, Target.transform.InverseTransformPoint(c).z); }
            _halfLen = Mathf.Clamp(-zmin, 1.2f, 4f); return _halfLen;
        }
        /// <summary>QF53 (9): the next view (saved for this player).</summary>
        public void NextMode() { Mode = (Mode + 1) % ModeNames.Length; if (Player >= 0) GcSave.SetCam(Player, Mode); GcGame.Log($"GC CAMERA (QF53 9): player {Player + 1} -> {ModeNames[Mode]}"); }
        void LateUpdate()
        {
            if (Target == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _upS = Vector3.Slerp(_upS, Target.Air ? Vector3.up : Target.transform.up, 1f - Mathf.Exp(-dt * 8f));
            Desired(out var p, out var r);
            // follow tightly along the direction of travel (no lag at 50 m/s), softly across
            // QF53 (9): the player's own buttons (Y / C cycles; R3 / Tab held = look behind)
            if (Player >= 0 && Target.Human && GcGame.I != null && !GcGame.I.Paused) { if (Target.In.CamNext) NextMode(); bool lb = Target.In.LookBack; if (lb != LookBack) { LookBack = lb; _snapNext = true; } }
            if (Player >= 0 && Mode == 2 || _snapNext) { _pos = p; _rot = r; _snapNext = false; }   // the cockpit is fixed to the rider; a look behind cuts
            else
            {
            var vel = Target.WorldVel; _pos += vel * dt;
            _pos = Vector3.Lerp(_pos, p, 1f - Mathf.Exp(-dt * (Player >= 0 && Mode == 1 ? 14f : 9f)));
            _rot = Quaternion.Slerp(_rot, r, 1f - Mathf.Exp(-dt * (Player >= 0 && Mode == 1 ? 14f : 10f)));
            }
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 1.2f); _kick = Mathf.MoveTowards(_kick, 0f, dt * 0.8f);
            var sh = _shake > 0f ? new Vector3(Mathf.PerlinNoise(Time.time * 30f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 30f) - 0.5f, 0f) * _shake * 0.6f : Vector3.zero;
            transform.SetPositionAndRotation(_pos + _rot * sh, _rot);
            float baseFov = Split ? 58f : 64f;
            float want = baseFov + Mathf.Clamp01(Target.V / 60f) * 14f + (Target.BoostT > 0f ? 6f : 0f) + _kick * 4f;
            _fov = Mathf.Lerp(_fov, want, 1f - Mathf.Exp(-dt * 4f));
            if (_cam != null) _cam.fieldOfView = _fov;
            Streaks(dt);
        }
        // QF53 (6): speed streaks while boosting (a pad, a boost, a gate boost, the Comet) - thin white lines rushing past the edges of the view
        LineRenderer[] _streak; float[] _sz, _sa, _sr; float _streakW;
        void Streaks(float dt)
        {
            float want = Target != null && (Target.BoostT > 0f || Target.CometT > 0f) && !GcGame.Old ? (Target.CometT > 0f ? 1f : 0.7f) : 0f;
            _streakW = Mathf.MoveTowards(_streakW, want, dt * 3f);
            if (_streak == null)
            {
                if (_streakW <= 0f || GcGame.I == null) return;
                _streak = new LineRenderer[14]; _sz = new float[14]; _sa = new float[14]; _sr = new float[14];
                for (int i = 0; i < _streak.Length; i++)
                {
                    var go = new GameObject("Streak" + i); go.transform.SetParent(transform, false); var lr = go.AddComponent<LineRenderer>(); lr.useWorldSpace = false; lr.positionCount = 2; lr.sharedMaterial = GcGame.I.Trail;
                    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.startWidth = 0.035f; lr.endWidth = 0.0f; _streak[i] = lr; _sz[i] = Random.Range(2f, 14f); _sa[i] = Random.Range(0f, Mathf.PI * 2f); _sr[i] = Random.Range(1.4f, 2.6f);
                }
            }
            for (int i = 0; i < _streak.Length; i++)
            {
                var lr = _streak[i]; lr.enabled = _streakW > 0.01f; if (!lr.enabled) continue;
                _sz[i] -= dt * (60f + (Target != null ? Target.V : 0f)); if (_sz[i] < 0.6f) { _sz[i] = Random.Range(10f, 16f); _sa[i] = Random.Range(0f, Mathf.PI * 2f); _sr[i] = Random.Range(1.4f, 2.6f); }
                var o = new Vector3(Mathf.Cos(_sa[i]) * _sr[i] * (_cam != null ? _cam.aspect : 1.6f) * 0.7f, Mathf.Sin(_sa[i]) * _sr[i] * 0.8f, _sz[i]);
                lr.SetPosition(0, o); lr.SetPosition(1, o + Vector3.forward * 2.8f);
                var c = new Color(1f, 1f, 1f, 0.5f * _streakW); lr.startColor = c; lr.endColor = new Color(1f, 1f, 1f, 0f);
            }
        }
    }
}
