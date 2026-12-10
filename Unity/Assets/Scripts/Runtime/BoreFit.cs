using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Seven
{
    /// <summary>
    /// QF69 (9, Dan: "the hole is far too small for the rig"): the check that the Tunneler's drill rig - and him at its levers - fits the
    /// opening it drives through, at every frame of the drive (<see cref="TunnelerDrillRig.Bore"/> steps it). Why rc27's bore was too small:
    /// it was a fixed 2.9 m ring built round the old craft's nose height, while the rig is sized to him at runtime (TunnelerDrillRig.Fit:
    /// ~6.5 m long, 2.3 m wide, him standing ~3.8 m tall on it) - its body and he slid through solid ice round a hole half their size, and
    /// nothing measured it.
    /// The opening is either round (Europa's bore: the hole's radius now + the tunnel behind it) or a rectangle (the finale's side-bay
    /// portal: <see cref="FinaleLayout"/>'s BayX +- BayHalf, floor to BayClear, at BayRearZ). Points: the rig's own mesh vertices (sampled)
    /// and, for skinned bodies (him), their bounds' corners - every frame. Log: BORE FIT (QF69 9).
    /// </summary>
    public static class BoreFit
    {
        public class Opening
        {
            public string Where;
            public Vector3 Point;                    // on the wall plane: the hole's centre / the rectangle's origin (floor, centre line)
            public Vector3 Axis = Vector3.forward;   // the way the rig drives through it
            public bool Round;
            public System.Func<float> Open;          // round: the hole's radius now
            public float Tube, TubeDepth;            // round: the tunnel behind the hole (radius, depth; 0 = none)
            public float U0, U1, V0, V1, Slab = 0.6f; // rectangle: across (right of the drive) / up, metres from Point; the wall's half depth
            public System.Action<float> Grow;        // round: told the radius the rig needs through the plane this frame (the hole grows with it)
        }
        /// <summary>Set by a scene just before its rig bores (Europa); without it the finale's portal is used in the Finale scene.</summary>
        public static Opening Next;
        /// <summary>The last finished check (the director logs / reads it).</summary>
        public static Watch Last { get; private set; }

        static void Log(string s) { Debug.Log("[Seven] " + s); if (DemoBoot.CaptureDir != null) ChapterCapture.I?.Log(s); }

        /// <summary>The finale (FIN_08): his rig breaks in through the side bay's rear portal (posts at BayX +- BayHalf, the beam at BayClear).</summary>
        static Opening FinalePortal(Vector3 a, Vector3 b)
        {
            if (SceneManager.GetActiveScene().name != "Finale") return null;
            var ax = b - a; ax.y = 0f; ax = ax.sqrMagnitude > 1e-4f ? ax.normalized : Vector3.forward;
            return new Opening
            {
                Where = "Finale: the side bay's rear portal (FIN_08)", Point = new Vector3(FinaleLayout.BayX, FinaleLayout.Y, FinaleLayout.BayRearZ), Axis = ax,
                Round = false, U0 = -FinaleLayout.BayHalf, U1 = FinaleLayout.BayHalf, V0 = -0.05f, V1 = FinaleLayout.BayClear, Slab = 0.6f,
            };
        }

        public static Watch Begin(TunnelerDrillRig rig, Vector3 a, Vector3 b)
        {
            var op = Next ?? FinalePortal(a, b); Next = null;
            if (rig == null || op == null) return null;
            return new Watch(rig, op);
        }

        /// <summary>The rig's (and his) cross-section along an axis: u = right of the drive, v = up, a = along. World points.</summary>
        public struct Extent { public float U0, U1, V0, V1, A0, A1; public Vector2 Mid => new Vector2((U0 + U1) * 0.5f, (V0 + V1) * 0.5f); public float W => U1 - U0; public float H => V1 - V0; public float L => A1 - A0; }
        public static Extent Measure(TunnelerDrillRig rig, Vector3 origin, Vector3 axis, out float rNeed)
        {
            var w = new Watch(rig, new Opening { Point = origin, Axis = axis, Round = true });
            var e = new Extent { U0 = float.MaxValue, V0 = float.MaxValue, A0 = float.MaxValue, U1 = float.MinValue, V1 = float.MinValue, A1 = float.MinValue };
            var pts = w.Points();
            foreach (var (p, _) in pts) { w.Frame(p, out float u, out float v, out float al); e.U0 = Mathf.Min(e.U0, u); e.U1 = Mathf.Max(e.U1, u); e.V0 = Mathf.Min(e.V0, v); e.V1 = Mathf.Max(e.V1, v); e.A0 = Mathf.Min(e.A0, al); e.A1 = Mathf.Max(e.A1, al); }
            rNeed = 0f; var mid = e.Mid;
            foreach (var (p, _) in pts) { w.Frame(p, out float u, out float v, out _); rNeed = Mathf.Max(rNeed, new Vector2(u - mid.x, v - mid.y).magnitude); }
            return e;
        }

        public class Watch
        {
            readonly TunnelerDrillRig _rig; readonly Opening _op;
            readonly Vector3 _ax, _right, _up;
            struct Src { public Transform t; public Vector3[] local; public Renderer r; public string name; }
            readonly List<Src> _src = new List<Src>();
            public int Frames, Bad, Through; public float Worst, NeedMax, OpenMin = float.MaxValue; public string WorstPart = "-";
            public Extent Size;

            public Watch(TunnelerDrillRig rig, Opening op)
            {
                _rig = rig; _op = op;
                _ax = op.Axis.sqrMagnitude > 1e-6f ? op.Axis.normalized : Vector3.forward;
                _right = Vector3.Cross(Vector3.up, _ax); if (_right.sqrMagnitude < 1e-4f) _right = Vector3.right; _right.Normalize();
                _up = Vector3.Cross(_ax, _right).normalized;
                foreach (var r in rig.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    var s = new Src { t = r.transform, r = r, name = r.name };
                    var mf = r is MeshRenderer ? r.GetComponent<MeshFilter>() : null;
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                    {
                        var v = mf.sharedMesh.vertices; int step = Mathf.Max(1, v.Length / 500); var l = new List<Vector3>();
                        for (int i = 0; i < v.Length; i += step) l.Add(v[i]);
                        s.local = l.ToArray();
                    }
                    _src.Add(s);                                     // (no readable mesh / skinned: its bounds' corners every frame)
                }
            }
            public void Frame(Vector3 p, out float u, out float v, out float along) { var d = p - _op.Point; u = Vector3.Dot(d, _right); v = Vector3.Dot(d, _up); along = Vector3.Dot(d, _ax); }

            readonly List<(Vector3, int)> _pts = new List<(Vector3, int)>();
            public List<(Vector3, int)> Points()
            {
                _pts.Clear();
                for (int k = 0; k < _src.Count; k++)
                {
                    var s = _src[k]; if (s.t == null || s.r == null || !s.r.enabled || !s.t.gameObject.activeInHierarchy) continue;
                    if (s.local != null) { var m = s.t.localToWorldMatrix; foreach (var q in s.local) _pts.Add((m.MultiplyPoint3x4(q), k)); }
                    else { var b = s.r.bounds; for (int c = 0; c < 8; c++) _pts.Add((b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)), k)); }
                }
                return _pts;
            }

            /// <summary>One frame of the drive: grow the hole to what the rig needs (round), then test every point near / past the wall.</summary>
            public void Step()
            {
                var pts = Points(); if (pts.Count == 0) return;
                Frames++;
                if (Frames == 1)
                {
                    Size = new Extent { U0 = float.MaxValue, V0 = float.MaxValue, A0 = float.MaxValue, U1 = float.MinValue, V1 = float.MinValue, A1 = float.MinValue };
                    foreach (var (p, _) in pts) { Frame(p, out float u, out float v, out float al); Size.U0 = Mathf.Min(Size.U0, u); Size.U1 = Mathf.Max(Size.U1, u); Size.V0 = Mathf.Min(Size.V0, v); Size.V1 = Mathf.Max(Size.V1, v); Size.A0 = Mathf.Min(Size.A0, al); Size.A1 = Mathf.Max(Size.A1, al); }
                }
                float need = 0f; bool any = false;
                if (_op.Round) foreach (var (p, _) in pts) { Frame(p, out float u, out float v, out float al); if (al > -0.05f) { any = true; need = Mathf.Max(need, Mathf.Sqrt(u * u + v * v)); } }
                if (any) { Through++; NeedMax = Mathf.Max(NeedMax, need); _op.Grow?.Invoke(need); }
                float open = _op.Round && _op.Open != null ? _op.Open() : 0f;
                if (any && _op.Round) OpenMin = Mathf.Min(OpenMin, open - need);
                float worst = 0f; int wk = -1;
                foreach (var (p, k) in pts)
                {
                    Frame(p, out float u, out float v, out float al); float over;
                    if (_op.Round)
                    {
                        float rad = Mathf.Sqrt(u * u + v * v);
                        if (al > -0.05f && al < 0.6f) over = rad - open;                                           // through the hole in the wall
                        else if (al >= 0.6f && _op.Tube > 0f && al < _op.TubeDepth) over = rad - _op.Tube;         // inside the tunnel
                        else continue;
                    }
                    else
                    {
                        if (Mathf.Abs(al) >= _op.Slab) continue;
                        over = Mathf.Max(Mathf.Max(_op.U0 - u, u - _op.U1), Mathf.Max(_op.V0 - v, v - _op.V1));
                    }
                    if (over > worst) { worst = over; wk = k; }
                }
                if (worst > 0.01f) { Bad++; if (worst > Worst) { Worst = worst; WorstPart = wk >= 0 && wk < _src.Count ? _src[wk].name : "?"; } }
            }

            public bool Pass => Frames > 0 && Bad == 0;
            public void End()
            {
                Last = this;
                string shape = _op.Round ? $"a round bore, open r {(_op.Open != null ? _op.Open() : 0f):0.00} m, the tunnel r {_op.Tube:0.00} m x {_op.TubeDepth:0.0} m deep (the rig needed r {NeedMax:0.00} m through the wall; the hole kept {(OpenMin < float.MaxValue ? OpenMin : 0f):0.00} m ahead of it at its tightest)"
                                         : $"a {_op.U1 - _op.U0:0.0} x {_op.V1 - _op.V0:0.0} m opening";
                Log($"BORE FIT (QF69 9) {_op.Where}: rig {Size.W:0.0} m wide x {Size.H:0.0} m tall x {Size.L:0.0} m long (him at the levers included), {shape}; {Frames} frames checked, {Through} with the rig through the wall - inside the wall / tunnel in {Bad} frames{(Bad > 0 ? $" (worst {Worst:0.00} m, '{WorstPart}')" : "")}: {(Pass ? "PASS" : Frames == 0 ? "NOT MEASURED" : "FAIL")}");
            }
        }
    }
}
