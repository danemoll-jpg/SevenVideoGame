using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (17): a working mining crane over the finale's city. It was four "MiningDrills" turned by the drill code (QF34 5 changed the
    /// model from a drill to a crane, the director kept rotating the whole head endlessly at up to 7 deg/s). Now each crane runs a real
    /// cycle of about 28 s, offset per crane: the jib slews (easing in and out) over the rock it digs, the bucket goes down on its
    /// cable, bites (a puff of dust) and comes up full and heavier; the jib slews to the hopper, the bucket tips and empties, rights
    /// itself, and the jib goes back. The bucket sways behind the jib like the pendulum it is; the work light follows it.
    /// <see cref="Working"/> = false: it finishes the motion it is in, then stands still with the bucket hanging.
    /// </summary>
    public class MiningCrane : MonoBehaviour
    {
        public Transform Head;            // slews about its own up axis (0 = over the dig)
        public Transform Trolley;         // on the jib: the cable hangs from here
        public Transform Cable;           // unit-length mesh hanging down (scaled in y)
        public Transform Bucket;          // pivot at its bail (the cable's end); tips about local x
        public Transform Ore;             // the heap in the bucket (hidden when empty)
        public Light Work;
        public Mesh OrePiece; public Material OreMat;
        public float DumpYaw = 56f;       // where the hopper is, from the dig (degrees)
        public float Up = 8.5f, Down = 14.5f;   // cable lengths
        public float Offset;              // seconds into the cycle at the start
        public bool Working = true;
        public int Step { get; private set; }
        public bool Still => _halted && _sway.magnitude < 0.004f && _swayV.magnitude < 0.004f;
        public float SlewRate { get; private set; }   // deg/s now

        // slew to dig | lower | bite | raise | slew to dump | tip | right itself
        static readonly float[] Secs = { 8.5f, 3.2f, 1.3f, 4.2f, 8.5f, 2.2f, 1.2f };
        public static float Cycle { get { float s = 0f; foreach (var x in Secs) s += x; return s; } }
        float _t, _yaw, _prevYaw, _rate, _len, _tip; bool _full, _halted, _did; Vector2 _sway, _swayV; ParticleSystem _dust, _ore;

        void Start()
        {
            float o = Mathf.Repeat(Offset, Cycle); Step = 0;
            while (o > Secs[Step]) { o -= Secs[Step]; Step++; }
            _t = o / Secs[Step]; _full = Step >= 3 && Step <= 5; _did = _t > 0.3f;
            Pose(); _prevYaw = _yaw;
            _dust = Puff("CraneDust", 46, 1.6f, 0.22f); _ore = OreFall();
        }
        static float E(float u) => Mathf.SmoothStep(0f, 1f, u);
        void Pose()
        {
            float u = Mathf.Clamp01(_t);
            switch (Step)
            {
                case 0: _yaw = Mathf.Lerp(DumpYaw, 0f, E(u)); _len = Up; _tip = 0f; break;
                case 1: _yaw = 0f; _len = Mathf.Lerp(Up, Down, E(u)); _tip = 0f; break;
                case 2: _yaw = 0f; _len = Down; _tip = Mathf.Sin(u * Mathf.PI) * 14f; break;
                case 3: _yaw = 0f; _len = Mathf.Lerp(Down, Up, E(u)); _tip = 0f; break;
                case 4: _yaw = Mathf.Lerp(0f, DumpYaw, E(u)); _len = Up; _tip = 0f; break;
                case 5: _yaw = DumpYaw; _len = Up; _tip = Mathf.Lerp(0f, 118f, E(u * 1.4f)); break;
                case 6: _yaw = DumpYaw; _len = Up; _tip = Mathf.Lerp(118f, 0f, E(u)); break;
            }
        }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (!_halted)
            {
                _t += dt / Secs[Step];
                if (Step == 2 && !_did && _t > 0.15f) { _did = true; _full = true; Emit(_dust, Bucket.position, 40); }
                if (Step == 5 && !_did && _t > 0.35f) { _did = true; _full = false; Emit(_ore, Bucket.position, 26); Emit(_dust, Bucket.position + Vector3.down * 2.5f, 26); }
                if (_t >= 1f)
                {
                    _t = 1f; Pose();
                    if (!Working) _halted = true;                        // the motion it was in is finished: it stops there
                    else { Step = (Step + 1) % Secs.Length; _t = 0f; _did = false; }
                }
            }
            else if (Working) { _halted = false; Step = (Step + 1) % Secs.Length; _t = 0f; _did = false; }
            Pose();
            if (Head == null || Trolley == null || Bucket == null) return;
            Head.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            // the pendulum: the trolley's sideways acceleration drags the bucket behind it (a full bucket swings wider and longer)
            float r = Trolley.localPosition.z, rate = (_yaw - _prevYaw) * Mathf.Deg2Rad / Mathf.Max(dt, 1e-4f); _prevYaw = _yaw;
            float acc = Mathf.Clamp((rate - _rate) / Mathf.Max(dt, 1e-4f), -1f, 1f) * r; _rate = rate; SlewRate = rate * Mathf.Rad2Deg;
            float damp = _halted ? 0.9f : _full ? 0.22f : 0.4f;
            _swayV.x += (-9.8f / _len * _sway.x - damp * _swayV.x - acc / _len * (_full ? 1.25f : 1f)) * dt;
            _swayV.y += (-9.8f / _len * _sway.y - damp * _swayV.y + rate * rate * r / _len) * dt;
            _sway = Vector2.ClampMagnitude(_sway + _swayV * dt, 0.2f);
            var hang = Head.rotation * Quaternion.Euler(-_sway.y * Mathf.Rad2Deg, 0f, _sway.x * Mathf.Rad2Deg);
            if (Cable != null) { Cable.position = Trolley.position; Cable.rotation = hang; Cable.localScale = new Vector3(1f, _len, 1f); }
            Bucket.position = Trolley.position + hang * Vector3.down * _len;
            Bucket.rotation = hang * Quaternion.Euler(_tip, 0f, 0f);
            if (Ore != null && Ore.gameObject.activeSelf != _full) Ore.gameObject.SetActive(_full);
            if (Work != null) Work.transform.rotation = Quaternion.LookRotation(Bucket.position + Vector3.down - Work.transform.position);
        }
        static void Emit(ParticleSystem ps, Vector3 at, int n) { if (ps == null) return; ps.transform.position = at; ps.Emit(n); }
        ParticleSystem Puff(string name, int max, float size, float alpha)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f); m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.5f); m.startColor = new Color(0.7f, 0.7f, 0.7f, alpha); m.maxParticles = max * 2; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 1.2f; go.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.15f), new GradientAlphaKey(0f, 1f) }); col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.AdditiveMatTex(0.25f);
            return ps;
        }
        ParticleSystem OreFall()
        {
            if (OrePiece == null || OreMat == null) return null;
            var go = new GameObject("CraneOreFall"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = 0.95f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f); m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); m.startColor = Color.white; m.gravityModifier = 1f; m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startRotation3D = true; m.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6f); m.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6f); m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6f);
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.7f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = OrePiece; r.sharedMaterial = OreMat;
            return ps;
        }
    }
}
