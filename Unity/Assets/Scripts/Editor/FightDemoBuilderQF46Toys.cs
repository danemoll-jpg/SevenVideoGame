using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF46 (6): the giant cat toys beside the Grand Circuit's Cattalus jump. They were bare ellipsoids (a ball, three overlapping
    /// balls for yarn, a long one for a mouse) that read as blobs; now each is the thing it is: a banded jingle ball with its slots
    /// and seam, a wound yarn ball with a loose tail, a mouse with ears, eyes, nose, whiskers and a tail.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        static int _gcToy;
        static void GcToy(int kind, Vector3 at, float r, float yaw, Material pale, Material dark, Material mid, Transform parent)
        {
            int n = _gcToy++; var rnd = new System.Random(460 + n); float R() => (float)rnd.NextDouble();
            var q = Quaternion.Euler(0f, yaw, 0f);
            var root = new GameObject((kind == 0 ? "GcToy_JingleBall" : kind == 1 ? "GcToy_YarnBall" : "GcToy_Mouse") + n).transform;
            root.SetParent(parent, false); root.position = at;
            var core = new AK(); var fit = new AK();
            void Ring(Material m, Vector3 c, Vector3 axis, float rad, float tube)
            {
                var (v, t) = fit.Of(m);
                var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(axis, u).normalized;
                Sweep(v, t, Enumerable.Range(0, 40).Select(i => { float a = i * 9f * Mathf.Deg2Rad; return c + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * rad; }).ToList(), tube, true, 7);
            }
            if (kind == 0)
            {
                // the jingle ball: a raised seam, bands either side, long dark slots in both halves, a loop to hang it by
                var c = Vector3.up * r; var ax = (q * new Vector3(0.35f, 0.9f, 0.2f)).normalized; var tilt = Quaternion.FromToRotation(Vector3.up, ax);
                var (cv, ct) = core.Of(pale); Ellipsoid(cv, ct, c, Vector3.one * r, 22, 36);
                Ring(dark, c, ax, r * 1.012f, r * 0.05f);
                foreach (var s in new[] { -0.34f, 0.34f }) Ring(dark, c + ax * (s * r), ax, r * Mathf.Sqrt(1f - s * s) * 1.008f, r * 0.028f);
                foreach (var s in new[] { -0.8f, 0.8f }) Ring(mid, c + ax * (s * r), ax, r * Mathf.Sqrt(1f - s * s) * 1.01f, r * 0.045f);
                var (dv, dt) = fit.Of(dark);
                for (int h = 0; h < 2; h++)
                    for (int i = 0; i < 6; i++)
                    {
                        float az = i * 60f + h * 30f; // a flat dark inlay just over the shell, narrowing at both ends
                        Vector3 S(int k, float side) { float u = k / 8f, el = (h == 0 ? 1f : -1f) * Mathf.Lerp(24f, 50f, u), wd = 5.2f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(2f * u - 1f, 4f))); return c + tilt * (Quaternion.Euler(0f, az + side * wd / Mathf.Cos(el * Mathf.Deg2Rad), 0f) * Quaternion.Euler(-el, 0f, 0f) * Vector3.forward) * r * 1.008f; }
                        for (int k = 0; k < 8; k++) Q(dv, dt, S(k, -1f), S(k, 1f), S(k + 1, 1f), S(k + 1, -1f));
                    }
                Ring(mid, c + ax * r * 1.12f, Vector3.Cross(ax, Vector3.forward).normalized, r * 0.16f, r * 0.035f);
            }
            else if (kind == 1)
            {
                // the yarn ball: strands wound over the whole ball in crossing bundles, a loose end lying out over the ground
                var c = Vector3.up * r; var (cv, ct) = core.Of(dark); Ellipsoid(cv, ct, c, Vector3.one * r * 0.955f, 18, 28);
                for (int b = 0; b < 7; b++)
                {
                    var axis = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f).normalized; var m = b % 2 == 0 ? mid : pale;
                    for (int k = -4; k <= 4; k++) { float s = k * 0.085f; Ring(m, c + axis * (s * r), axis, r * Mathf.Sqrt(1f - s * s) * (0.965f + 0.006f * b), r * 0.042f); }
                }
                var (tv, tt) = fit.Of(mid); var fwd = q * Vector3.forward; var sd = Vector3.Cross(Vector3.up, fwd); var tail = new List<Vector3> { c + fwd * r * 0.98f };
                for (int k = 0; k <= 24; k++) { float u = k / 24f; tail.Add(fwd * r * (1.12f + u * 2.1f) + sd * (Mathf.Sin(u * 9f) * r * 0.42f * u) + Vector3.up * Mathf.Max(r * 0.045f, r * 0.75f * (1f - u * 5f))); }
                Sweep(tv, tt, tail, r * 0.042f, false, 7);
            }
            else
            {
                // the mouse: a tapering body low on the ground, round ears, bead eyes, a nose, whiskers, stitches down its back, a tail
                var f = q * Vector3.forward; var s0 = q * Vector3.right; float len = r * 1.5f;
                float Girth(float u) => 0.72f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.45f))), 0.72f);
                var prof = new List<Vector2>(); for (int i = 0; i <= 18; i++) { float u = i / 18f; prof.Add(new Vector2(r * Girth(u), Mathf.Lerp(-len, len, u))); }
                var (bv, bt) = core.Of(pale); Append(bv, bt, Lathe(prof, 0f, 360f, 28), Vector3.up * r * 0.7f, Quaternion.FromToRotation(Vector3.up, f));
                Vector3 P(float z, float x, float y) => f * (z * r) + s0 * (x * r) + Vector3.up * (y * r);
                float Back(float z) => 0.7f + Girth(Mathf.Clamp01((z + 1.5f) / 3f));       // the body's top at z
                var (nv, nt) = fit.Of(dark); var (ev, et) = fit.Of(mid);
                foreach (var e in new[] { -1f, 1f })
                {
                    var ear = P(0.62f, e * 0.46f, 1.42f); var face = Quaternion.FromToRotation(Vector3.up, (f * 0.8f + s0 * (e * 0.45f) + Vector3.up * 0.25f).normalized);
                    Append(ev, et, Lathe(new[] { new Vector2(0f, -0.06f * r), new Vector2(0.32f * r, -0.05f * r), new Vector2(0.4f * r, 0f), new Vector2(0.36f * r, 0.05f * r), new Vector2(0.28f * r, 0.02f * r), new Vector2(0f, 0f) }, 0f, 360f, 24), ear, face);
                    Append(nv, nt, Lathe(new[] { new Vector2(0.26f * r, 0.034f * r), new Vector2(0f, 0.026f * r) }, 0f, 360f, 20), ear, face);
                    Append(nv, nt, Lathe(new[] { new Vector2(0.085f * r, 0f), new Vector2(0.07f * r, 0.05f * r), new Vector2(0f, 0.075f * r) }, 0f, 360f, 14), P(1.14f, e * 0.27f, 0.93f), Quaternion.FromToRotation(Vector3.up, (f * 0.6f + s0 * (e * 0.7f) + Vector3.up * 0.45f).normalized));
                    for (int w = -1; w <= 1; w++) Sweep(nv, nt, new[] { P(1.36f, e * 0.08f, 0.66f), P(1.42f, e * 0.42f, 0.68f + w * 0.1f), P(1.34f, e * 0.78f, 0.66f + w * 0.2f) }, r * 0.012f, false, 4);
                }
                Append(nv, nt, Lathe(new[] { new Vector2(0f, -0.06f * r), new Vector2(0.12f * r, -0.03f * r), new Vector2(0.12f * r, 0.03f * r), new Vector2(0f, 0.1f * r) }, 0f, 360f, 16), P(1.47f, 0f, 0.7f), Quaternion.FromToRotation(Vector3.up, f));
                for (int k = 0; k < 9; k++) { float z = 0.4f - k * 0.17f, y = Back(z); Sweep(nv, nt, new[] { P(z, -0.09f, y - 0.005f), P(z + 0.05f, 0f, y + 0.012f), P(z, 0.09f, y - 0.005f) }, r * 0.016f, false, 5); }
                Sweep(ev, et, Enumerable.Range(0, 26).Select(k => { float u = k / 25f; return P(-1.44f - u * 1.9f, Mathf.Sin(u * 7f) * 0.5f * u, Mathf.Lerp(0.7f, 0.06f, Mathf.Clamp01(u * 2.2f))); }).ToList(), r * 0.055f, false, 8);
            }
            foreach (var g in core.Save(root.name + "_Core", root, true)) g.transform.localPosition = Vector3.zero;
            foreach (var g in fit.Save(root.name + "_Fit", root, true)) g.transform.localPosition = Vector3.zero;
        }
    }
}
