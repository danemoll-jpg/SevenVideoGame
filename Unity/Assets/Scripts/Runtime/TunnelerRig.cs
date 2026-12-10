using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF30 (6/7/8): Tunneler's mining rig (built by the finale's builder: ring-segmented hull, riveted plates, the spiral-drilled
    /// rim, hover thrusters underneath, work lights, cables into him, two articulated arms with small spiral drills, the yoke he
    /// grips) - the same rig at his entrance, in the fight and in the barrier. At runtime: the thrusters' exhaust + the dust they
    /// kick up, the arm drills (spinning when he attacks), the work lights, and the solid footprint the others can't pass
    /// (<see cref="Radius"/>: 7, Panther and the camera stay outside it; <see cref="DeckZone"/>: while it sits on the floor after a
    /// stun she can jump up onto its low deck).
    /// </summary>
    public class TunnelerRig : MonoBehaviour
    {
        public Transform Hull;                  // the part that bobs / tilts (the fight's Body)
        public Transform[] ArmDrills;           // the small spiral drills at the arms' ends
        public Transform[] Arms;                // the arms (they swing forward on a strike)
        public Light[] WorkLights;
        public Transform[] Thrusters;           // nozzle mouths (pointing down)
        public float Radius = 2.35f;            // the rim (the footprint nobody passes)
        public float DeckTop = 0.62f;           // the deck's height above the hull's base
        public float DeckR = 1.85f;             // the walkable deck inside the rim
        public float ArmDrillWant;              // deg/s (0 = stopped)
        public bool ThrustersOn = true;
        /// <summary>QF31 (10): settled flush after a stun - the whole rig (to its rim) is walkable, no jump needed.</summary>
        public bool WalkOn;
        /// <summary>QF69 (25, Dan): his drill rig (TunnelerDrillRig, the races' model) IS this platform - mounted on the Hull by
        /// FinaleDirector.MountDrillRig. Long, not round: the footprint is a capsule along the hull's forward (HalfLen / HalfWidth),
        /// the deck is the real one round the levers (DeckCentre, raised: she jumps up onto it, never walks onto a high plane), the
        /// tilt is scaled so its nose never digs into the floor.</summary>
        public bool HighDeck;
        public Transform DeckCentre;
        public float HalfLen, HalfWidth, TiltScale = 1f;
        public Vector3 DeckC => DeckCentre != null ? new Vector3(DeckCentre.position.x, transform.position.y, DeckCentre.position.z) : transform.position;
        /// <summary>QF69 (25): the solid footprint on the ground (the old round rim, or three circles along the long rig).</summary>
        public void Footprint(System.Collections.Generic.List<Ground.Circle> into)
        {
            var c = transform.position;
            if (HalfLen <= 0.01f) { into.Add(new Ground.Circle { C = new Vector2(c.x, c.z), R = Radius }); return; }
            var h = Hull != null ? Hull : transform; var f = h.forward; f.y = 0f; f = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            float step = Mathf.Max(0f, HalfLen - HalfWidth);
            foreach (var k in new[] { -1f, 0f, 1f }) { var p = c + f * (k * step); into.Add(new Ground.Circle { C = new Vector2(p.x, p.z), R = HalfWidth + 0.08f }); }
        }
        public bool Dropped { get; private set; }
        public float ArmDrillSpeed { get; private set; }
        public int ArmDrillReversals { get; private set; }
        readonly List<ParticleSystem> _exhaust = new List<ParticleSystem>();
        ParticleSystem _dust;
        AudioSource _hum;
        Ground.Zone _deck;
        public Ground.Zone DeckZone => _deck;
        float _armAngle;

        void Start()
        {
            if (Thrusters != null) foreach (var t in Thrusters) if (t != null) _exhaust.Add(Exhaust(t));
            _dust = Dust();
            _hum = AudioKit.Loop("europa_drill", transform, null, 0.12f, AudioKit.Bus.Sfx, 2f, 22f);
            if (_hum != null) _hum.pitch = 0.55f;
        }
        ParticleSystem Exhaust(Transform at)
        {
            var go = new GameObject("Exhaust"); go.transform.SetParent(at, false); go.transform.localRotation = Quaternion.identity;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 0.35f; m.startSpeed = 4f; m.startSize = 0.28f; m.startColor = new Color(1f, 1f, 1f, 0.35f); m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.12f;
            go.transform.rotation = Quaternion.LookRotation(Vector3.down);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.AdditiveMatTex(0.6f);
            ps.Play(); return ps;
        }
        ParticleSystem Dust()
        {
            var go = new GameObject("RigDust"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.05f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 1.6f; m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.2f); m.startColor = new Color(0.62f, 0.62f, 0.62f, 0.22f); m.maxParticles = 220; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Radius * 0.9f; sh.radiusThickness = 0.2f; go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local; vel.radial = new ParticleSystem.MinMaxCurve(1.4f);
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.0f, 0f), new GradientAlphaKey(0.25f, 0.2f), new GradientAlphaKey(0f, 1f) }); col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.AdditiveMatTex(0.25f);
            ps.Play(); return ps;
        }

        /// <summary>Stunned: the thrusters sputter out and the rig drops onto the floor, tilted toward her - its low deck is a step she can
        /// jump onto. Back up: the thrusters fire and it rises.</summary>
        public void Drop(bool down)
        {
            if (Dropped == down) return;
            Dropped = down; ThrustersOn = !down;
            AudioKit.Play(down ? "mars_barrier_off" : "ast_steam_whistle", transform.position + Vector3.up, down ? 0.8f : 0.45f);
            if (down) AudioKit.Play("land_hard", transform.position, 1f);
            Debug.Log($"[Seven] Tunneler's rig (QF30 8): {(down ? "the thrusters sputter out - it drops onto the floor, tilted toward her (its deck is in reach)" : "the thrusters fire - it rises")}");
        }
        public void PowerDown()
        {
            ThrustersOn = false; ArmDrillWant = 0f;
            if (WorkLights != null) foreach (var l in WorkLights) if (l != null) l.enabled = false;
            if (_hum != null) StartCoroutine(AudioKit.Fade(_hum, 0f, 2.5f, true));
        }
        /// <summary>Every sound of the rig stops now (QF30 22: nothing carries into the ending).</summary>
        public void Silence() { if (_hum != null) _hum.Stop(); foreach (var e in _exhaust) if (e != null) e.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); if (_dust != null) _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }

        void LateUpdate()
        {
            foreach (var e in _exhaust) if (e != null) { var em = e.emission; em.rateOverTime = ThrustersOn ? 40f : (Dropped && Random.value < 0.04f ? 300f : 0f); }   // a sputter now and then when dropped
            if (_dust != null) { var em = _dust.emission; em.rateOverTime = ThrustersOn ? 26f : 0f; }
            float dt = Time.deltaTime;
            ArmDrillSpeed = Mathf.MoveTowards(ArmDrillSpeed, Mathf.Max(0f, ArmDrillWant), (ArmDrillWant > ArmDrillSpeed ? 2600f : 420f) * dt);
            float step = ArmDrillSpeed * dt; if (step < 0f) ArmDrillReversals++;
            _armAngle += step;
            if (ArmDrills != null) foreach (var d in ArmDrills) if (d != null) d.localRotation = Quaternion.AngleAxis(_armAngle % 360f, Vector3.forward);
            if (_hum != null) _hum.pitch = Mathf.Lerp(0.55f, 1.1f, Mathf.Clamp01(ArmDrillSpeed / 1400f));
        }

        // ---------------------------------------------------------------- the footprint and the deck (QF30 7 / 8)
        /// <summary>The deck as a walkable zone (masked to its circle, its height following the tilt), switched on only while the rig sits
        /// on the floor; inserted first so it wins over the chamber floor.</summary>
        public void UpdateDeck(bool on)
        {
            if (_deck == null)
            {
                _deck = new Ground.Zone { Name = "RigDeck", Enabled = false };
                _deck.Mask = (x, z) => { var c = DeckC; float r = WalkOn ? Radius + 0.05f : DeckR; return (new Vector2(x - c.x, z - c.z)).sqrMagnitude < r * r; };
                _deck.Field = (x, z) => DeckHeight(new Vector3(x, 0f, z));
                Ground.Zones.Insert(0, _deck);
            }
            var p = DeckC;
            float rr = WalkOn ? Radius + 0.05f : DeckR;
            _deck.Min = new Vector2(p.x - rr, p.z - rr); _deck.Max = new Vector2(p.x + rr, p.z + rr);
            _deck.Enabled = on;
        }
        /// <summary>The deck's surface under (x, z): the hull's deck plane (it tilts with the hull).</summary>
        public float DeckHeight(Vector3 q)
        {
            var h = Hull != null ? Hull : transform;
            var top = h.TransformPoint(Vector3.up * DeckTop); var n = h.up;
            if (Mathf.Abs(n.y) < 0.2f) return top.y;
            // plane through top with normal n: n.(p - top) = 0 -> y (never below the floor under it)
            float y = top.y - (n.x * (q.x - top.x) + n.z * (q.z - top.z)) / n.y;
            return Mathf.Max(y, transform.position.y + 0.01f);
        }
        void OnDestroy() { if (_deck != null) Ground.Zones.Remove(_deck); }

        // ---------------------------------------------------------------- QF46 (21): the power couplings her arc blades strike
        public Renderer[] Couplings;
        Halo[] _halos; Light _litLight; int _lit = -1; float _level, _flare, _pickAt;
        public Transform LitCoupling => _lit >= 0 && Couplings != null && _lit < Couplings.Length && Couplings[_lit] != null ? Couplings[_lit].transform : null;
        /// <summary>Every frame of the fight: exposed 1 = stunned (the coupling nearest her burns), 0.4 = open, 0 = guarded.</summary>
        public void TickCouplings(float exposed, Vector3 striker)
        {
            if (Couplings == null || Couplings.Length == 0) return;
            if (_halos == null) { _halos = new Halo[Couplings.Length]; for (int i = 0; i < _halos.Length; i++) if (Couplings[i] != null) _halos[i] = QF45Fx.HaloOn(Couplings[i].transform, 0.75f); }
            float dt = Time.deltaTime; _level = Mathf.MoveTowards(_level, exposed, dt * 4f); _flare = Mathf.MoveTowards(_flare, 0f, dt * 2.5f);
            if (exposed > 0.9f && Time.time > _pickAt)
            {
                _pickAt = Time.time + 0.5f; float best = 1e9f; int pick = _lit;
                for (int i = 0; i < Couplings.Length; i++)
                {
                    if (Couplings[i] == null) continue; var t = Couplings[i].transform; var to = striker - t.position;
                    float s = to.magnitude + (Vector3.Dot(t.forward, to.normalized) < 0.1f ? 2.5f : 0f) + (i == _lit ? -0.3f : 0f);
                    if (s < best) { best = s; pick = i; }
                }
                if (pick != _lit) { _lit = pick; if (DemoBoot.CaptureDir != null && LitCoupling != null) ChapterCapture.I?.Log($"COUPLING LIT (QF46 21): '{Couplings[_lit].name}' - {Vector3.Distance(striker, LitCoupling.position):0.0} m from her"); }
            }
            if (exposed < 0.1f && _level < 0.05f) _lit = -1;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
            for (int i = 0; i < Couplings.Length; i++)
            {
                if (Couplings[i] == null) continue; bool lit = i == _lit;
                Glowing.Set(Couplings[i], lit ? 0.6f + _level * 4.2f * pulse + _flare * 4f : Mathf.Lerp(0.3f, 0.08f, _level));
                if (_halos[i] != null) _halos[i].Strength = lit ? _level * (0.6f + 0.4f * pulse) + _flare : 0f;
            }
            var l = LitCoupling;
            if (_litLight == null) { _litLight = new GameObject("RigCouplingLight").AddComponent<Light>(); _litLight.type = LightType.Point; _litLight.range = 4f; _litLight.shadows = LightShadows.None; _litLight.transform.SetParent(transform, false); }
            _litLight.enabled = l != null && _level > 0.05f; if (l != null) { _litLight.transform.position = l.position + l.forward * 0.4f; _litLight.intensity = 2.6f * _level * pulse + _flare * 5f; }
        }
        /// <summary>A blade's strike: sparks off the burning coupling (or the one nearest her).</summary>
        public void CouplingStruck(Vector3 from)
        {
            var t = LitCoupling; if (t == null && Couplings != null) { float b = 1e9f; foreach (var c in Couplings) if (c != null && (c.transform.position - from).sqrMagnitude < b) { b = (c.transform.position - from).sqrMagnitude; t = c.transform; } }
            if (t == null) return; _flare = 1f;
            var go = new GameObject("CouplingSparks"); go.transform.SetPositionAndRotation(t.position, Quaternion.LookRotation(t.forward));
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 0.3f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f); m.startSize = 0.045f; m.gravityModifier = 1.2f; m.startColor = Color.white; m.maxParticles = 120;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 38f; sh.radius = 0.05f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Markers.Additive(2f); ps.Play(); Destroy(go, 1.5f);
        }
    }
}
