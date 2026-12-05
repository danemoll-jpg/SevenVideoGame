using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF55 (8): Ratwing's eyes - his Blender-made glints (on his snout) are hidden; two glows are fitted to his sockets
    /// (<see cref="EyeFit"/>) on his head bone, and open / close with his "eyes" bone's scale (the wake in the cave).</summary>
    public class RatwingEyes : MonoBehaviour
    {
        // Ratwing's proportions (cleanup_ratwing.py, 2.2 m incl. wing hooks): the glints' centre is 30.6 deg above straight ahead
        // of the head bone (0.144 m ahead, 0.085 m up); the sockets (measured on the mesh, QF55) are ~0.05 m to each side,
        // ~0.14 m above the head bone; the glints' radius 0.013 m = the scale reference.
        const float GlintElev = 30.6f, HintLat = 0.052f, HintUp = 0.148f, GlintR = 0.013f;
        Transform _eyesBone, _l, _r; Vector3 _baseL, _baseR;
        void Awake()
        {
            var eyesSmr = GetComponent<SkinnedMeshRenderer>(); var an = GetComponentInParent<Animator>();
            var root = an != null ? an.transform : transform.parent;
            if (eyesSmr == null || root == null) return;
            Transform F(string n) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            var head = F("head"); var neck = F("neck"); _eyesBone = F("eyes");
            SkinnedMeshRenderer body = null; foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s != eyesSmr && s.sharedMesh != null && (body == null || s.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = s;
            if (head == null || body == null) { Debug.LogWarning("[Seven] EYE FIT (QF55 8) Ratwing: head bone / body not found - glints left as made"); return; }
            // the old glints: their two centres give the head-fixed frame and the model's scale
            var m = new Mesh(); eyesSmr.BakeMesh(m, true); var v = new List<Vector3>(); m.GetVertices(v);
            var mx = DrawnBody.Placement(eyesSmr, v); Destroy(m);
            if (v.Count < 8) { Debug.LogWarning("[Seven] EYE FIT (QF55 8) Ratwing: the glint mesh baked empty"); return; }
            var pts = new List<Vector3>(v.Count); foreach (var p in v) pts.Add(mx.MultiplyPoint3x4(p));
            // split the two spheres along their spread
            Vector3 c0 = Vector3.zero; foreach (var p in pts) c0 += p; c0 /= pts.Count;
            Vector3 far = pts[0]; foreach (var p in pts) if ((p - c0).sqrMagnitude > (far - c0).sqrMagnitude) far = p;
            var axis = (far - c0).normalized; Vector3 a = Vector3.zero, b = Vector3.zero; int na = 0, nb = 0;
            foreach (var p in pts) if (Vector3.Dot(p - c0, axis) < 0f) { a += p; na++; } else { b += p; nb++; }
            if (na == 0 || nb == 0) return;
            a /= na; b /= nb; float rr = 0f; foreach (var p in pts) rr += Mathf.Min((p - a).magnitude, (p - b).magnitude); rr /= pts.Count;
            float k = rr / GlintR;
            var X = (b - a).normalized; var mid = (a + b) * 0.5f;
            var aim = Vector3.ProjectOnPlane(mid - head.position, X).normalized;
            var W = Vector3.Cross(X, aim).normalized;
            var upish = neck != null ? head.position - neck.position : transform.root.up;
            if (Vector3.Dot(W, upish) < 0f) W = -W;
            float th = GlintElev * Mathf.Deg2Rad;
            var origin = head.position + X * Vector3.Dot(mid - head.position, X);      // on his midline (the glints are symmetric about it)
            var fr = new EyeFit.Frame { Head = origin, X = X, F = (Mathf.Cos(th) * aim - Mathf.Sin(th) * W).normalized, U = (Mathf.Sin(th) * aim + Mathf.Cos(th) * W).normalized };
            var fit = EyeFit.Place("Ratwing", root, body, head, fr, HintLat * k, HintUp * k, GlintR * k, eyesSmr.sharedMaterial, "RatwingEyeGlow");
            if (fit == null) return;
            eyesSmr.enabled = false;
            _l = fit.L; _r = fit.R; _baseL = _l.localScale; _baseR = _r.localScale;
        }
        void LateUpdate()
        {
            if (_l == null || _eyesBone == null) return;
            float s = Mathf.Clamp01(_eyesBone.localScale.x);
            _l.localScale = _baseL * s; _r.localScale = _baseR * s;
            bool on = s > 0.01f; if (_l.gameObject.activeSelf != on) { _l.gameObject.SetActive(on); _r.gameObject.SetActive(on); }
        }
    }
}
