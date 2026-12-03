using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 11 — a burrowing creature (not menacing in itself; the creatures are victims, driven by a signal). It
    /// travels along its route: surfacing in long arcs (rise / wriggle / dive), ground ripples + dust where it
    /// breaks the surface. <see cref="Drive"/> (the signal pulse) turns it toward a point - visibly changing direction.
    /// Round 12: <see cref="BaseY"/> = the ground it moves under (the basin, or the control chamber's floor);
    /// <see cref="Telegraph"/> = a rumble + dust running ahead before it surfaces (the player always gets a warning);
    /// <see cref="Withdraw"/> = it sinks into a burrow and is gone (alive - it goes home); <see cref="Calm"/> = it no
    /// longer follows a control route (after the threat is stopped it wanders slowly, away from the foundations).
    /// Creatures never die and are never hurt.
    /// </summary>
    public class WormCreature : MonoBehaviour
    {
        public Vector3[] Route;
        public float Speed = 2.6f, Depth = 2.2f, Surface = 0.6f, Period = 9f;
        public ParticleSystem Dust;
        [System.NonSerialized] public float BaseY = float.NaN;
        /// <summary>Round 12: back and forth along the route (a trough) instead of a loop.</summary>
        public bool PingPong;
        public bool Telegraph;
        public string Group;                         // the control device that drives it (chamber creatures)
        /// <summary>QF50 (8): one of the herd in the feeding grounds below the overlook - it grazes on the surface (head down, slow,
        /// in a small patch round <see cref="GrazeAt"/>), and on a pulse it stops, lifts its head, turns to the call and slithers a few
        /// metres toward it with the others, then goes back to grazing.</summary>
        public bool Herd; public Vector3 GrazeAt; public float GrazeR = 3.5f;
        public int HerdTurns { get; private set; }
        enum HerdStep { Graze, Stop, Lift, Turn, Go, Settle }
        HerdStep _hs = HerdStep.Graze; float _hsT; Vector3 _callAt, _goFrom; Quaternion _turnFrom; Vector3 _grazeTo; float _lift;
        /// <summary>QF50 (8): the pulse reaches the herd - stop, look up, turn to <paramref name="at"/>, slither toward it.</summary>
        public void HerdPulse(Vector3 at, float delay) { if (!Herd || Calm || Withdrawn) return; _callAt = at; _hs = HerdStep.Stop; _hsT = -delay; HerdTurns++; Turns++; }
        float TerrainY(Vector3 p) => VenusTerrain.Height(p.x, p.z);
        void HerdUpdate()
        {
            float dt = Time.deltaTime; _t += dt; _hsT += dt;
            var p = transform.position;
            var toCall = _callAt - p; toCall.y = 0f;
            switch (_hs)
            {
                case HerdStep.Graze:
                {
                    if ((_grazeTo - p).sqrMagnitude < 1f || _grazeTo == Vector3.zero)
                    { var r = Random.insideUnitCircle * GrazeR; _grazeTo = GrazeAt + new Vector3(r.x, 0f, r.y); }
                    var d = _grazeTo - p; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 20f * dt);
                    p += transform.forward * 0.45f * dt;
                    _lift = Mathf.MoveTowards(_lift, 0f, dt * 0.6f);
                    break;
                }
                case HerdStep.Stop: if (_hsT > 0.5f) { _hs = HerdStep.Lift; _hsT = 0f; } break;
                case HerdStep.Lift: _lift = Mathf.MoveTowards(_lift, 1f, dt * 1.6f); if (_hsT > 0.8f) { _hs = HerdStep.Turn; _hsT = 0f; _turnFrom = transform.rotation; } break;
                case HerdStep.Turn:
                    if (toCall.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(_turnFrom, Quaternion.LookRotation(toCall), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_hsT / 1.1f)));
                    if (_hsT > 1.2f) { _hs = HerdStep.Go; _hsT = 0f; _goFrom = p; }
                    break;
                case HerdStep.Go:
                    if (toCall.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toCall), 60f * dt);
                    p += transform.forward * 1.9f * Mathf.Sin(Mathf.Clamp01(_hsT / 2.4f) * Mathf.PI) * 1.4f * dt;
                    _lift = Mathf.MoveTowards(_lift, 0.35f, dt);
                    if (_hsT > 2.4f) { _hs = HerdStep.Settle; _hsT = 0f; GrazeAt = Vector3.Lerp(GrazeAt, p, 0.5f); _grazeTo = Vector3.zero; }
                    break;
                case HerdStep.Settle: _lift = Mathf.MoveTowards(_lift, 0f, dt * 0.8f); if (_hsT > 1.5f) _hs = HerdStep.Graze; break;
            }
            Heading = transform.forward;
            float bob = 0.06f * Mathf.Sin(_t * 1.7f);
            p.y = TerrainY(p) + Surface * 0.75f + bob + 0.45f * _lift;
            transform.position = p;
            var model = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (model != null && model.name == "WormModel") model.localRotation = Quaternion.Euler(-22f * _lift + 6f * (1f - _lift), 0f, 0f);
            if (Dust != null) { var em = Dust.emission; em.enabled = _hs == HerdStep.Go; Dust.transform.position = new Vector3(p.x, TerrainY(p), p.z) + transform.forward * 1.5f; }
        }

        Animator _anim; int _i = 0, _dir = 1; float _t; Vector3? _driven; float _drivenUntil;
        public int Turns { get; private set; }
        public Vector3 Heading { get; private set; }
        public bool Withdrawn { get; private set; }
        public bool Calm { get; private set; }
        /// <summary>Above ground (it can bump into 7).</summary>
        public bool Surfaced => !Withdrawn && transform.position.y > GroundY - 0.35f;
        float GroundY => float.IsNaN(BaseY) ? VenusLayout.BasinCentre.y : BaseY;
        AudioSource _rumble;
        Vector3? _hole; float _sink;

        void Awake() { _anim = GetComponentInChildren<Animator>(); if (_anim != null) _anim.Play("wriggle", 0, Random.value); _t = Random.value * Period; }

        /// <summary>The signal: head for <paramref name="at"/> for a while (a clear turn, logged for the check run).</summary>
        public void Drive(Vector3 at, float seconds) { if (Calm || Withdrawn) return; _driven = at; _drivenUntil = Time.time + seconds; Turns++; }

        /// <summary>Its control is gone: it heads for the nearest burrow, sinks into it and leaves (alive).</summary>
        public void Withdraw(Vector3 hole) { if (Withdrawn || _hole.HasValue) return; _hole = hole; _driven = null; }

        /// <summary>The threat is stopped: free of the signal, it wanders slowly (its route now leads away from the foundations).</summary>
        public void SetCalm(Vector3[] route) { Calm = true; _driven = null; if (route != null && route.Length > 0) { Route = route; _i = 0; } Speed *= 0.55f; Period *= 1.4f; }

        // ---- Round 13 (0f): the Wormmaster sends them at her - a lunge (surfaced, fast, at her), and her telekinesis can
        // push one aside and stun it (it sinks and lies still, then recovers and goes back to its route - never harmed).
        float _lungeUntil = -1f, _stunUntil = -1f; Vector3 _stunPush;
        public bool Lunging => Time.time < _lungeUntil;
        public bool Stunned => Time.time < _stunUntil;
        public int Lunges { get; private set; }
        public int Stuns { get; private set; }
        public void Lunge(Vector3 at, float seconds) { if (Calm || Withdrawn || _hole.HasValue || Stunned) return; _driven = at; _drivenUntil = Time.time + seconds; _lungeUntil = Time.time + seconds; Lunges++; Turns++; }
        /// <summary>QF12 (8): a soft white light rides with it for a while (the control chamber is dark - a lunging creature
        /// must be readable).</summary>
        public void Highlight(float seconds)
        {
            if (_hl == null)
            {
                _hl = new GameObject("ThreatLight").AddComponent<Light>(); _hl.transform.SetParent(transform, false);
                _hl.transform.localPosition = new Vector3(0f, 2.2f, 0f); _hl.type = LightType.Point; _hl.color = Color.white; _hl.range = 7f; _hl.shadows = LightShadows.None;
            }
            _hlUntil = Time.time + seconds;
        }
        Light _hl; float _hlUntil;
        void LateUpdate() { if (_hl != null) _hl.intensity = Mathf.MoveTowards(_hl.intensity, Time.time < _hlUntil && !Withdrawn ? 3.5f : 0f, Time.deltaTime * 6f); }
        public void Stun(float seconds, Vector3 push) { if (Withdrawn || _hole.HasValue) return; _stunUntil = Time.time + seconds; _stunPush = new Vector3(push.x, 0f, push.z).normalized * 3f; _driven = null; _lungeUntil = -1f; Stuns++; }

        void Update()
        {
            if (Herd && !Calm && !Withdrawn && !_hole.HasValue && !Stunned) { HerdUpdate(); return; }
            if (Withdrawn || Route == null || Route.Length == 0) return;
            _t += Time.deltaTime;
            if (Stunned)
            {
                // pushed aside, it slides back and sinks under the floor, still, until it recovers
                var sp = transform.position + _stunPush * Time.deltaTime * 1.4f; _stunPush = Vector3.MoveTowards(_stunPush, Vector3.zero, Time.deltaTime * 3f);
                sp.y = Mathf.MoveTowards(transform.position.y, GroundY - Depth, Time.deltaTime * 2.2f);
                transform.position = sp;
                if (Dust != null) { var e0 = Dust.emission; e0.enabled = false; }
                return;
            }
            Vector3 target;
            if (_hole.HasValue) target = _hole.Value;
            else target = _driven.HasValue && Time.time < _drivenUntil ? _driven.Value : Route[_i];
            if (!_driven.HasValue || Time.time >= _drivenUntil) _driven = null;
            var d = target - transform.position; d.y = 0f;
            if (!_hole.HasValue && d.magnitude < 2f && _driven == null)
            {
                if (PingPong && Route.Length > 1) { if (_i + _dir >= Route.Length || _i + _dir < 0) _dir = -_dir; _i += _dir; }
                else _i = (_i + 1) % Route.Length;
            }
            if (d.sqrMagnitude > 1e-3f)
            {
                var want = Quaternion.LookRotation(d);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, (_driven.HasValue || PingPong || _hole.HasValue ? 90f : 25f) * Time.deltaTime);
            }
            Heading = transform.forward;
            var p = transform.position + transform.forward * Speed * Time.deltaTime;
            float phase = Mathf.Sin(_t / Period * Mathf.PI * 2f);
            float y = GroundY + Mathf.Lerp(-Depth, Surface, (phase + 1f) * 0.5f);
            if (Lunging) { y = Mathf.Lerp(transform.position.y, GroundY + Surface * 0.9f, Time.deltaTime * 4f); p = transform.position + transform.forward * Speed * 1.6f * Time.deltaTime; }
            if (_hole.HasValue)
            {
                // going home: it surfaces once more, then sinks into the burrow and is gone
                if (d.magnitude < 1.5f) _sink += Time.deltaTime / 1.6f;
                y = Mathf.Lerp(Mathf.Max(y, GroundY + Surface * 0.5f), GroundY - Depth - 1.5f, _sink);
                if (_sink >= 1f) { Withdrawn = true; if (Dust != null) { var e = Dust.emission; e.enabled = false; } if (_rumble != null) _rumble.Stop(); gameObject.SetActive(false); return; }
            }
            p.y = y;
            transform.position = p;
            if (Dust != null)
            {
                // Round 12 telegraph: dust and a rumble run ahead of it while it is under the floor, about to surface
                bool near = Mathf.Abs(p.y - GroundY) < 0.8f;
                bool coming = Telegraph && phase < 0f && (phase > -0.55f) && Mathf.Cos(_t / Period * Mathf.PI * 2f) > 0f;
                var em = Dust.emission; em.enabled = near || coming;
                Dust.transform.position = new Vector3(p.x, GroundY, p.z) + transform.forward * (coming && !near ? 2.2f : 3f);
                if (Telegraph)
                {
                    if (_rumble == null) _rumble = AudioKit.Loop("creature_rumble", transform, null, 0f, AudioKit.Bus.Sfx, 1f, 22f);
                    if (_rumble != null) _rumble.volume = Mathf.MoveTowards(_rumble.volume, near || coming ? 0.55f : 0.08f, Time.deltaTime * 1.5f);
                }
            }
        }

        void OnDisable() { if (_rumble != null) _rumble.Stop(); }
    }
}
