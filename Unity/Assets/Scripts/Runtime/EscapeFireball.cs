using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF76 (3) - Dan: "make the explosion chase her out of the tunnel". The fireball that fills Europa's escape tunnel and stays just
    /// behind her the whole way: a wall of boiling billows (Seven/Fireball) packed from wall to wall, tongues of flame that lunge along
    /// the walls past her, sparks and broken pieces thrown forward, the tunnel's lamps bursting as it reaches them, its light flickering
    /// on the walls and on her. At the mouth it blasts out into the open water (<see cref="Erupt"/>), cools to dark smoke and thins out.
    /// It is only ever moved by EuropaDirector (the gap is the director's); built by FightDemoBuilderEuropaQF76.
    /// </summary>
    public class EscapeFireball : MonoBehaviour
    {
        public Renderer[] Billows, Tongues, Strips;          // the packed wall, the tongues along the walls, the tunnel's wall lamps
        public Transform[] Shards;                           // broken pieces it throws past her
        public Light Glow, Bounce;                           // the fire itself; its light thrown back off the walls onto her face
        public ParticleSystem Sparks;
        public const float TubeR = 6.6f;

        float[] _stripS; bool[] _popped; Vector3[] _seat; float[] _size, _phase; Vector3[] _spin;
        struct Shard { public float s, v, life, age; public Vector2 off; public Vector3 spin; }
        readonly Dictionary<Transform, Shard> _fly = new Dictionary<Transform, Shard>();
        static readonly int Seed = Shader.PropertyToID("_Seed"), Heat = Shader.PropertyToID("_Heat"), Cut = Shader.PropertyToID("_Cut"), Boil = Shader.PropertyToID("_Speed");
        MaterialPropertyBlock _mpb; System.Random _rnd; float _sparkAt, _shardAt; int _shardNext;
        public int Popped { get; private set; }
        public System.Func<float, Vector3> Path;             // the tunnel's centre line by distance (the director's)
        public AudioSource Roar;

        float R01() => (float)_rnd.NextDouble();
        public void Begin(System.Func<float, Vector3> path, System.Func<Vector3, float> along)
        {
            Path = path; _rnd = new System.Random(76); _mpb ??= new MaterialPropertyBlock(); gameObject.SetActive(true); Popped = 0;
            int n = Billows.Length; _seat = new Vector3[n]; _size = new float[n]; _phase = new float[n]; _spin = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                // one great ball in the middle set back, a ring of eight against the walls, an inner ring in front of it, the rest behind (a deep wall, no gaps)
                float a, r, z, s;
                if (i == 0) { a = 0f; r = 0f; z = -5.2f; s = 5.6f; }
                else if (i <= 8) { a = (i - 1) * 45f + 8f; r = 5.5f; z = -2.2f - 0.8f * ((i * 5) % 3); s = 3.5f; }
                else if (i <= 13) { a = (i - 9) * 72f + 30f; r = 2.5f; z = -2.3f - 0.8f * (i % 2); s = 2.7f; }
                else { a = i * 137f; r = 2f + 3.5f * R01(); z = -6f - 4f * R01(); s = 4.2f; }
                _seat[i] = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r, Mathf.Sin(a * Mathf.Deg2Rad) * r, z); _size[i] = s; _phase[i] = R01() * 10f; _spin[i] = new Vector3(60f + 50f * R01(), 30f * (R01() - 0.5f), 40f * (R01() - 0.5f));
                Billows[i].transform.localRotation = Quaternion.Euler(360f * R01(), 360f * R01(), 360f * R01()); Set(Billows[i], i * 7.3f, 1f, 0f);
            }
            for (int i = 0; i < Tongues.Length; i++) Set(Tongues[i], 50f + i * 5.1f, 1.15f, 0f);
            _stripS = new float[Strips.Length]; _popped = new bool[Strips.Length];
            for (int i = 0; i < Strips.Length; i++) { _stripS[i] = along(Strips[i].bounds.center); Strips[i].enabled = true; }
            foreach (var s in Shards) s.gameObject.SetActive(false); _fly.Clear();
            Glow.enabled = Bounce.enabled = true; _erupt = -1f;
            Roar = AudioKit.Loop("europa_fire_roar", null, null, 0.5f);
        }
        void Set(Renderer r, float seed, float heat, float cut) { _mpb.SetFloat(Seed, seed); _mpb.SetFloat(Heat, heat); _mpb.SetFloat(Cut, cut); _mpb.SetFloat(Boil, 1.5f); r.SetPropertyBlock(_mpb); }

        static void Frame(Vector3 dir, out Vector3 right, out Vector3 up) { right = Vector3.Cross(Vector3.up, dir).normalized; up = Vector3.Cross(dir, right).normalized; }
        Vector3 Dir(float s) => (Path(s + 1f) - Path(s - 1f)).normalized;

        /// <summary>One frame of the chase. front = its distance along the tunnel; her = hers; build 0..1 = how far through the tunnel (the roar rises).</summary>
        public void Chase(float front, float her, Vector3 herAt, Vector3 camAt, Vector3 faceLight, float build)
        {
            float t = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < Billows.Length; i++)
            {
                float z = front + _seat[i].z + 0.7f * Mathf.Sin(t * 2.3f + _phase[i]); var d = Dir(z); Frame(d, out var r, out var u);
                float s = _size[i] * (1f + 0.10f * Mathf.Sin(t * 3.1f + _phase[i] * 2f));
                var tr = Billows[i].transform; tr.position = Path(z) + r * _seat[i].x + u * _seat[i].y; tr.localScale = Vector3.one * s; tr.Rotate(r, -_spin[i].x * dt, Space.World); tr.Rotate(_spin[i].y * dt, 0f, _spin[i].z * dt, Space.Self);
            }
            for (int i = 0; i < Tongues.Length; i++)
            {
                // a tongue leaps out of the wall of fire, races along the tunnel's side past her and burns out
                float c = Mathf.Repeat(t * 0.95f + i * 0.618f, 1f), a = (i * 137.5f + Mathf.Floor(t * 0.95f + i * 0.618f) * 71f) * Mathf.Deg2Rad;
                float z = front + Mathf.Lerp(-4.5f, 4.5f, Mathf.Sqrt(c)), fat = Mathf.Sin(Mathf.Clamp01(c * 1.1f) * Mathf.PI); var d = Dir(z); Frame(d, out var r, out var u);
                var off = (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * 5.9f; var p = Path(z) + off;
                var ha = herAt - p; ha -= d * Vector3.Dot(ha, d); if (ha.magnitude < 2.3f) fat *= Mathf.InverseLerp(1.4f, 2.3f, ha.magnitude);      // never through her
                var tr = Tongues[i].transform; tr.position = p; tr.rotation = Quaternion.LookRotation(d, off) * Quaternion.Euler(0f, 0f, t * 90f); tr.localScale = new Vector3(0.75f, 0.75f, 4.8f) * Mathf.Max(0.01f, fat);
            }
            for (int i = 0; i < Strips.Length; i++)
                if (!_popped[i] && _stripS[i] < her - 1.2f)
                {
                    _popped[i] = true; Popped++; Strips[i].enabled = false; var p = Strips[i].bounds.center; var d = Dir(_stripS[i]);
                    for (int k = 0; k < 16; k++) Spark(p, (Path(_stripS[i]) - p).normalized * (3f + 5f * R01()) + d * (14f + 16f * R01()) + Rand() * 4f, 0.45f, 0.10f);
                    AudioKit.Play("europa_lamp_burst", p, 0.75f, 0.15f, AudioKit.Bus.Sfx, 60f);
                }
            if (t > _sparkAt)
            {
                _sparkAt = t + 0.02f;
                for (int k = 0; k < 3; k++) { float a = R01() * 6.283f, rr = 2f + 4.2f * R01(); var d = Dir(front); Frame(d, out var r, out var u); Spark(Path(front - 0.5f) + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * rr, d * (27f + 18f * R01()) + Rand() * 2.5f, 0.5f + 0.4f * R01(), 0.05f + 0.08f * R01()); }
            }
            if (t > _shardAt) { _shardAt = t + 0.22f; Throw(front - 0.5f, 26f + 9f * R01()); }
            Fly(herAt, camAt);
            float fl = 0.75f + 0.5f * Mathf.PerlinNoise(t * 9f, 0.3f); var gd = Dir(front);
            Glow.transform.position = Path(front + 2.6f); Glow.intensity = 75f * fl; Bounce.transform.position = faceLight; Bounce.intensity = 1.25f * (0.75f + 0.5f * Mathf.PerlinNoise(t * 11f, 4.2f));
            if (Roar != null) { AudioKit.SetBaseVolume(Roar, Mathf.Lerp(0.45f, 1f, build)); Roar.pitch = Mathf.Lerp(0.85f, 1.12f, build); }
        }
        Vector3 Rand() => new Vector3(R01() - 0.5f, R01() - 0.5f, R01() - 0.5f) * 2f;
        void Spark(Vector3 p, Vector3 v, float life, float size) { var e = new ParticleSystem.EmitParams { position = p, velocity = v, startLifetime = life, startSize = size, startColor = Color.white }; Sparks.Emit(e, 1); }
        void Throw(float s, float v)
        {
            var x = Shards[_shardNext++ % Shards.Length]; if (_fly.ContainsKey(x)) return; float a = R01() * 6.283f, r = 3.6f + 1.7f * R01();
            _fly[x] = new Shard { s = s, v = v, life = 1.3f, off = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, spin = Rand() * 420f }; x.gameObject.SetActive(true);
        }
        readonly List<Transform> _done = new List<Transform>();
        void Fly(Vector3 herAt, Vector3 camAt)
        {
            float dt = Time.deltaTime; _done.Clear();
            foreach (var x in Shards)
            {
                if (!_fly.TryGetValue(x, out var f)) continue;
                f.age += dt; f.s += f.v * dt; f.v *= Mathf.Pow(0.8f, dt); var d = Dir(f.s); Frame(d, out var r, out var u); var p = Path(f.s) + r * f.off.x + u * f.off.y;
                // it goes past her and past the camera, never through either
                foreach (var (c, keep) in new[] { (herAt, 2.4f), (camAt, 1.9f) }) { var o = p - c; if (o.magnitude < keep) p = c + (o.sqrMagnitude > 1e-4f ? o.normalized : u) * keep; }
                x.position = p; x.Rotate(f.spin * dt, Space.World); if (f.age > f.life) { x.gameObject.SetActive(false); _done.Add(x); } else _fly[x] = f;
            }
            foreach (var x in _done) _fly.Remove(x);
        }

        // ------------------------------------------------------------------------------------------ out of the mouth
        float _erupt = -1f, _lead; Vector3 _mouth, _out; Vector3[] _from; float[] _size0;
        public float EruptAge => _erupt < 0f ? -1f : Time.time - _erupt;
        /// <summary>How far past the mouth the plume's edge reaches (m).</summary>
        public float Reach { get; private set; }
        /// <summary>The fireball blasts out of the mouth: the billows burst forward and swell, flames and pieces ahead of them.</summary>
        public void Erupt(Vector3 mouth, Vector3 outDir)
        {
            _erupt = Time.time; _mouth = mouth; _out = outDir.normalized; _lead = 0f; _from = new Vector3[Billows.Length]; _size0 = new float[Billows.Length];
            for (int i = 0; i < Billows.Length; i++) { _from[i] = Billows[i].transform.position; _size0[i] = Billows[i].transform.localScale.x; }
            Frame(_out, out var r, out var u);
            for (int k = 0; k < 260; k++) { float a = R01() * 6.283f, rr = 6f * R01(); Spark(_mouth + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * rr, _out * (14f + 34f * R01()) + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * (3f + 15f * R01()), 0.7f + 0.9f * R01(), 0.08f + 0.16f * R01()); }
            _burst.Clear(); for (int i = 0; i < Shards.Length; i++) { float a = R01() * 6.283f; Shards[i].gameObject.SetActive(true); Shards[i].position = _mouth + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * (2f + 3f * R01()); _burst.Add((_out * (12f + 20f * R01()) + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * (4f + 9f * R01()), Rand() * 300f)); }
            _fly.Clear();
            if (Roar != null) StartCoroutine(AudioKit.Fade(Roar, 0f, 3.2f, true)); Roar = null;
        }
        readonly List<(Vector3 v, Vector3 spin)> _burst = new List<(Vector3, Vector3)>();
        /// <summary>One frame outside: limit = the furthest the plume may reach past the mouth (it never catches her). False once it is gone.</summary>
        public bool Plume(float limit, Vector3 herAt, Vector3 camAt)
        {
            float t = Time.time - _erupt, dt = Time.deltaTime; Frame(_out, out var r, out var u);
            float e = 1f - Mathf.Exp(-2.0f * t), heat = Mathf.Lerp(1.1f, 0f, Mathf.InverseLerp(1.3f, 4.6f, t)), cut = Mathf.InverseLerp(3.6f, 8.6f, t) * 1.05f;
            _lead = Mathf.Max(_lead, Mathf.Min(27f * e + 1.0f * t, limit)); Reach = _lead;
            for (int i = 0; i < Billows.Length; i++)
            {
                // each one has its own place in the plume: the front ones to the tip, the wide ring out to the sides, rolling open like a flower
                float k = Mathf.Lerp(1f, 0.05f, i / (float)(Billows.Length - 1)), a = i * 137.5f * Mathf.Deg2Rad, s = _size0[i] * Mathf.Lerp(1f, i < 14 ? 2.3f : 1.9f, e) * (1f + 0.05f * Mathf.Sin(t * 3f + i));
                float wide = Mathf.Lerp(3.8f, 13.5f, e) * Mathf.Sqrt(Mathf.Clamp01(1f - k * 0.75f)) * (i == 0 ? 0f : 1f);
                var to = _mouth + _out * Mathf.Max(-2f, _lead * k - s) + (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * wide + Vector3.up * 0.45f * Mathf.Min(t, 4f) * Mathf.Min(t, 4f) * 0.4f;
                var tr = Billows[i].transform; tr.position = Vector3.Lerp(_from[i], to, Mathf.Clamp01(t / 0.35f)); tr.localScale = Vector3.one * s; tr.Rotate(Vector3.Cross(_out, to - _mouth - _out * 4f).normalized, 70f * Mathf.Exp(-t) * dt, Space.World);
                Set(Billows[i], i * 7.3f, heat, cut);
            }
            for (int i = 0; i < Tongues.Length; i++)
            {
                float c = Mathf.Clamp01(t / (0.5f + 0.06f * i)), a = i * 45f * Mathf.Deg2Rad; var dir = (_out * 1.5f + r * Mathf.Cos(a) + u * Mathf.Sin(a)).normalized; var tr = Tongues[i].transform;
                tr.position = _mouth + dir * Mathf.Min(limit, Mathf.Lerp(2f, 15f, c)); tr.rotation = Quaternion.LookRotation(dir); tr.localScale = new Vector3(1.1f, 1.1f, 3.6f) * Mathf.Max(0.01f, Mathf.Sin(Mathf.Lerp(0.35f, 1f, c) * Mathf.PI)); Tongues[i].enabled = c < 1f;
            }
            for (int i = 0; i < Shards.Length && i < _burst.Count; i++)
            {
                var (v, sp) = _burst[i]; v = v * Mathf.Pow(0.4f, dt) + Vector3.down * 2.5f * dt; var p = Shards[i].position + v * dt;
                foreach (var (c, keep) in new[] { (herAt, 2.6f), (camAt, 2.2f) }) { var o = p - c; if (o.magnitude < keep) p = c + (o.sqrMagnitude > 1e-4f ? o.normalized : u) * keep; }
                Shards[i].position = p; Shards[i].Rotate(sp * dt, Space.World); _burst[i] = (v, sp); if (t > 3.5f) Shards[i].gameObject.SetActive(false);
            }
            Glow.transform.position = _mouth + _out * _lead * 0.7f; Glow.range = 60f; Glow.intensity = Mathf.Lerp(60f, 0f, Mathf.InverseLerp(0.3f, 2.4f, t)); Bounce.intensity *= Mathf.Pow(0.2f, dt);
            if (t > 8.7f) { End(); return false; }
            return true;
        }
        public void End()
        {
            foreach (var s in Shards) s.gameObject.SetActive(false); _fly.Clear();
            if (Roar != null) { Roar.Stop(); Destroy(Roar.gameObject); Roar = null; }
            gameObject.SetActive(false);
        }
    }
}
