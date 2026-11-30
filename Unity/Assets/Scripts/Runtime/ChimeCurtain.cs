using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF46 (20): the curtain of ancient chimes across the finale's side bay. Long thin rune-etched rods hang on fine bead chains from
    /// the bay's beam; each is its own small pendulum. Air moving (<see cref="Gust"/>: the door opening, 7 or Panther passing, Panther
    /// speaking of the bay) sways them, and rods that swing far enough ring softly. Tunneler breaks through it (<see cref="Shatter"/>):
    /// rods and chains fall and scatter, the few at the sides keep swinging and chiming through the fight; <see cref="Settle"/> lets
    /// them come to rest and go quiet once he is sealed in.
    /// </summary>
    public class ChimeCurtain : MonoBehaviour
    {
        public Transform[] Pivots;       // at the beam
        public Transform[] Chains;       // child of its pivot (hangs down)
        public Transform[] Rods;         // child of its pivot, below its chain
        public Renderer[] Etchings;      // the rods' rune lines
        public float KeepBeyond = 3.25f; // rods further out than this from the middle survive the breach
        public float Floor = -10f;
        public Transform[] Watch;        // who stirs the air near it (7, Panther)
        public bool Broken { get; private set; }
        public int Rings { get; private set; }

        Vector2[] _a, _v; bool[] _gone; float[] _len;
        Vector3[] _last; float _nextRing, _stir, _damp = 0.55f, _glow = 0.12f, _glowWant = 0.12f; bool _quiet;
        readonly List<Transform> _fallen = new List<Transform>();
        readonly string[] _tones = { "fin_chime_a", "fin_chime_b", "fin_chime_c" }; int _tone;

        void Ensure()
        {
            if (_a != null || Pivots == null) return;
            int n = Pivots.Length; _a = new Vector2[n]; _v = new Vector2[n]; _gone = new bool[n]; _len = new float[n];
            for (int i = 0; i < n; i++) _len[i] = Mathf.Max(1.2f, -Rods[i].localPosition.y + 1.4f);
            _last = new Vector3[Watch != null ? Watch.Length : 0]; for (int i = 0; i < _last.Length; i++) _last[i] = Watch[i] != null ? Watch[i].position : Vector3.zero;
        }
        /// <summary>Air moves across the curtain from <paramref name="from"/> (strength 0.1 = a breath, 1 = a hard blast).</summary>
        public void Gust(Vector3 from, float strength, bool ring = true)
        {
            Ensure(); if (_a == null || !gameObject.activeInHierarchy) return;
            for (int i = 0; i < Pivots.Length; i++)
            {
                if (_gone[i]) continue;
                var d = Pivots[i].position - from; d.y = 0f; float k = strength * (0.6f + 0.8f * Random.value) / (1f + d.magnitude * 0.08f); d = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back;
                var l = transform.InverseTransformDirection(d);
                _v[i] += new Vector2(l.x, l.z) * k + Random.insideUnitCircle * k * 0.35f;
            }
            _glowWant = Mathf.Max(_glowWant, 0.12f + strength * 0.5f);
            if (ring && Time.time > _nextRing - 0.5f) Ring(Mathf.Clamp01(0.25f + strength * 0.6f));
        }
        void Ring(float vol)
        {
            _nextRing = Time.time + Random.Range(1.6f, 3.4f); Rings++;
            _tone = (_tone + 1 + Random.Range(0, 2)) % _tones.Length;
            AudioKit.Play(_tones[_tone], transform.position + Vector3.up * 2.5f + transform.right * Random.Range(-3f, 3f), vol, 0.12f, AudioKit.Bus.Sfx, 30f);
        }
        void Update()
        {
            Ensure(); if (_a == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // someone walking past stirs it
            for (int w = 0; w < _last.Length; w++)
            {
                if (Watch[w] == null) continue;
                var p = Watch[w].position; float sp = (p - _last[w]).magnitude / Mathf.Max(dt, 1e-4f); _last[w] = p;
                var d = p - transform.position; d.y = 0f;
                if (!_quiet && d.magnitude < 6.5f && sp > 0.8f && sp < 12f && Time.time > _stir) { _stir = Time.time + 1.3f; Gust(p, 0.22f * (1.3f - d.magnitude / 6.5f)); }
            }
            float far = 0f;
            for (int i = 0; i < Pivots.Length; i++)
            {
                if (_gone[i]) continue;
                var drift = _quiet ? Vector2.zero : new Vector2(Mathf.PerlinNoise(i * 1.7f, Time.time * 0.25f) - 0.5f, Mathf.PerlinNoise(Time.time * 0.22f, i * 2.3f) - 0.5f) * 0.05f;
                _v[i] += (-9.8f / _len[i] * _a[i] - _damp * _v[i] + drift) * dt;
                _a[i] = Vector2.ClampMagnitude(_a[i] + _v[i] * dt, 0.6f);
                if (_a[i].magnitude > 0.6f - 1e-3f) _v[i] *= 0.6f;
                far = Mathf.Max(far, _v[i].magnitude);
                Pivots[i].localRotation = Quaternion.Euler(-_a[i].y * Mathf.Rad2Deg, 0f, _a[i].x * Mathf.Rad2Deg);
            }
            if (!_quiet && far > 0.22f && Time.time > _nextRing) Ring(Mathf.Clamp(far * 0.5f, 0.08f, Broken ? 0.3f : 0.4f));
            _glow = Mathf.MoveTowards(_glow, _glowWant, dt * 0.6f); _glowWant = Mathf.MoveTowards(_glowWant, _quiet ? 0.04f : 0.12f, dt * 0.08f);
            if (Etchings != null && Etchings.Length > 0 && Time.frameCount % 3 == 0) foreach (var e in Etchings) if (e != null) Glowing.Set(e, _glow);
        }

        /// <summary>He drills through: everything but the side rods is torn down, flying the way he came (<paramref name="dir"/>).</summary>
        public void Shatter(Vector3 dir)
        {
            Ensure(); if (_a == null || Broken) return; Broken = true;
            AudioKit.Play("fin_chime_shatter", transform.position + Vector3.up * 2f, 1f, 0f, AudioKit.Bus.Sfx, 45f);
            int torn = 0;
            for (int i = 0; i < Pivots.Length; i++)
            {
                float x = transform.InverseTransformPoint(Pivots[i].position).x;
                if (Mathf.Abs(x) > KeepBeyond) { _v[i] += new Vector2(Mathf.Sign(x) * 1.6f, Random.Range(0.6f, 1.4f)); continue; }
                _gone[i] = true; torn++;
                var out_ = (dir.normalized + transform.right * (x * 0.22f)).normalized;
                StartCoroutine(Fall(Rods[i], out_ * Random.Range(1.5f, 4.5f) + Vector3.up * Random.Range(0f, 2f), 0.04f, 14f));
                StartCoroutine(Fall(Chains[i], out_ * Random.Range(0.6f, 2.4f) + Vector3.up * Random.Range(0.4f, 1.8f), 0.02f, 8f));
            }
            _nextRing = Time.time + 3f;
            Debug.Log($"[Seven] CHIME CURTAIN (QF46 20): {torn} of {Pivots.Length} rods torn down, {Pivots.Length - torn} left swinging at the sides");
        }
        /// <summary>A restart past the breach: the torn rods are gone, the side rods hang.</summary>
        public void ShatterNow()
        {
            Ensure(); if (_a == null || Broken) return; Broken = true;
            for (int i = 0; i < Pivots.Length; i++)
                if (Mathf.Abs(transform.InverseTransformPoint(Pivots[i].position).x) <= KeepBeyond) { _gone[i] = true; Rods[i].gameObject.SetActive(false); Chains[i].gameObject.SetActive(false); }
        }
        IEnumerator Fall(Transform t, Vector3 v, float rest, float spin)
        {
            t.SetParent(null, true); _fallen.Add(t);
            var mf = t.GetComponentInChildren<MeshFilter>(); float half = mf != null ? mf.sharedMesh.bounds.extents.y * t.lossyScale.y : 1f;
            // falls about its middle (the mesh hangs down from its origin)
            var mid = t.position - t.up * half; var rot = t.rotation; var axis = Vector3.Cross(Vector3.up, v).normalized; if (axis.sqrMagnitude < 0.1f) axis = Vector3.right;
            axis = (axis + Random.insideUnitSphere * 0.3f).normalized;
            float w = spin * Random.Range(6f, 14f); bool hit = false;
            for (float time = 0f; time < 3.5f; time += Time.deltaTime)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                v.y -= 9.8f * dt; mid += v * dt; rot = Quaternion.AngleAxis(w * dt, axis) * rot;
                float low = Mathf.Abs((rot * Vector3.up).y) * half + rest;
                if (mid.y < Floor + low)
                {
                    mid.y = Floor + low;
                    if (!hit) { hit = true; if (Random.value < 0.12f) AudioKit.Play(_tones[Random.Range(0, 2)], mid, 0.25f, 0.2f, AudioKit.Bus.Sfx, 25f); }
                    v = new Vector3(v.x * 0.82f, Mathf.Abs(v.y) * 0.18f, v.z * 0.82f); w *= 0.8f;
                    // lies down flat where it lands
                    var up = rot * Vector3.up; var flat = new Vector3(up.x, 0f, up.z); if (flat.sqrMagnitude < 1e-4f) flat = Vector3.right;
                    rot = Quaternion.RotateTowards(rot, Quaternion.FromToRotation(up, flat.normalized) * rot, 260f * dt);
                    if (low < rest + 0.03f && new Vector2(v.x, v.z).magnitude < 0.05f) break;
                }
                t.SetPositionAndRotation(mid + rot * Vector3.up * half, rot);
                yield return null;
            }
            var u2 = rot * Vector3.up; var f2 = new Vector3(u2.x, 0f, u2.z); if (f2.sqrMagnitude < 1e-4f) f2 = Vector3.right;
            rot = Quaternion.FromToRotation(u2, f2.normalized) * rot; mid.y = Floor + rest;
            t.SetPositionAndRotation(mid + rot * Vector3.up * half, rot);
        }
        /// <summary>After he is sealed in: the last rods come to rest and go quiet.</summary>
        public void Settle() { _damp = 1.6f; _quiet = true; Debug.Log("[Seven] CHIME CURTAIN (QF46 20): the last rods settle and go quiet"); }
    }
}
