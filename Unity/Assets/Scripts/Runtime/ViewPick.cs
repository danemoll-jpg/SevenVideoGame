using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Seven
{
    /// <summary>QF50: picks a held framing by LOOKING at it - each candidate is rendered small (HDR, the real post-processing) and
    /// measured the way the image gate measures a capture (tonal range, edge density, white share). The first candidate that would
    /// pass wins (the candidates come in order of preference); none = the best-scoring one. A clear line to the subject
    /// (CameraOccluders) is tested first, so a framing behind a chair back or inside a table never wins on texture alone.
    /// Made after QF50's own fixes: three monitor / records framings chosen by numbers only showed a chair back and a flat grey.</summary>
    public static class ViewPick
    {
        static RenderTexture _rt; static Texture2D _tex;
        const int W = 384, H = 216;

        public struct Score { public float Range, Edges, White; public bool Clear; public bool Pass => Clear && White <= 0.18f && Edges >= 0.015f && (Range >= 0.32f && Edges >= 0.07f || Range >= 0.47f); }

        /// <summary>Candidates round <paramref name="look"/>: <paramref name="dirs"/> (horizontal directions from the subject toward the
        /// camera, in order of preference) x distances x heights.</summary>
        public static List<Vector3> Ring(Vector3 look, IList<Vector3> dirs, float[] dist, float[] up)
        {
            var l = new List<Vector3>();
            foreach (var d in dirs) foreach (var r in dist) foreach (var h in up) l.Add(look + d.normalized * r + Vector3.up * h);
            return l;
        }
        /// <summary>Horizontal directions fanned round <paramref name="toward"/> (0, +-step, +-2 step ...).</summary>
        public static List<Vector3> Fan(Vector3 toward, float step, int each)
        {
            toward.y = 0f; toward.Normalize(); var l = new List<Vector3> { toward };
            for (int i = 1; i <= each; i++) { l.Add(Quaternion.AngleAxis(i * step, Vector3.up) * toward); l.Add(Quaternion.AngleAxis(-i * step, Vector3.up) * toward); }
            return l;
        }

        public static bool Pick(Camera cam, IList<Vector3> cands, Vector3 look, float fov, out Vector3 pos, out string how)
        {
            pos = cands.Count > 0 ? cands[0] : look - Vector3.forward; how = "no candidates";
            if (cam == null || cands.Count == 0) return false;
            if (_rt == null) { _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf) { name = "ViewPickRT" }; _tex = new Texture2D(W, H, TextureFormat.RGBAHalf, false, true); }
            var p0 = cam.transform.position; var r0 = cam.transform.rotation; float f0 = cam.fieldOfView; var t0 = cam.targetTexture;
            int bestI = -1; float best = -1f; Score bs = default; int tried = 0; var buf = new Collider[4];
            // the screen-text overlay (fades, subtitles) is stacked on the main camera: leave it out, the picture is what is measured
            var data = cam.GetUniversalAdditionalCameraData(); var stack = data != null && data.cameraStack != null ? new List<Camera>(data.cameraStack) : null;
            if (stack != null) data.cameraStack.Clear();
            try
            {
                for (int i = 0; i < cands.Count; i++)
                {
                    var c = cands[i]; var to = look - c; if (to.sqrMagnitude < 0.01f) continue;
                    bool clear = !CameraOccluders.Ready || !(CameraOccluders.AnyRay(c, to.normalized, to.magnitude - 0.1f, CameraOccluders.SolidMask, out _)
                                                            || CameraOccluders.OverlapSphere(c, 0.12f, buf, CameraOccluders.SolidMask) > 0);
                    if (!clear) continue;
                    tried++;
                    cam.transform.SetPositionAndRotation(c, Quaternion.LookRotation(to, Vector3.up)); cam.fieldOfView = fov; cam.targetTexture = _rt;
                    cam.Render();
                    var s = Measure(); s.Clear = true;
                    if (s.Pass) { bestI = i; bs = s; break; }
                    float sc = s.Range + s.Edges * 3f - Mathf.Max(0f, s.White - 0.18f) * 4f;
                    if (sc > best) { best = sc; bestI = i; bs = s; }
                }
            }
            finally { if (stack != null) data.cameraStack.AddRange(stack); cam.targetTexture = t0; cam.transform.SetPositionAndRotation(p0, r0); cam.fieldOfView = f0; }
            if (bestI < 0) { how = $"no clear candidate of {cands.Count}"; return false; }
            pos = cands[bestI];
            how = $"candidate {bestI + 1} of {cands.Count} ({tried} rendered): range {bs.Range:0.00}, edges {bs.Edges * 100f:0.0} %, white {bs.White * 100f:0.0} % - {(bs.Pass ? "passes" : "the best there is")}";
            return bs.Pass;
        }

        static Score Measure()
        {
            var prev = RenderTexture.active; RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); _tex.Apply(); RenderTexture.active = prev;
            var px = _tex.GetPixels(); bool lin = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var L = new float[W * H]; var hist = new int[256]; int white = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; float v = Mathf.Clamp01(c.r * 0.299f + c.g * 0.587f + c.b * 0.114f); if (float.IsNaN(v)) v = 0f;
                if (lin) v = Mathf.LinearToGammaSpace(v);
                L[i] = v; hist[Mathf.Clamp((int)(v * 255f), 0, 255)]++; if (v >= 0.92f) white++;
            }
            int edges = 0;
            for (int y = 0; y < H - 1; y++) for (int x = 0; x < W - 1; x++) { float a = L[y * W + x]; if (Mathf.Abs(L[(y + 1) * W + x] - a) + Mathf.Abs(L[y * W + x + 1] - a) > 0.03f) edges++; }
            int n = W * H;
            return new Score { White = white / (float)n, Edges = edges / (float)((W - 1) * (H - 1)), Range = Pct(hist, n, 0.95f) - Pct(hist, n, 0.05f) };
        }
        static float Pct(int[] hist, int n, float q) { int acc = 0, k = Mathf.RoundToInt(n * q); for (int i = 0; i < 256; i++) { acc += hist[i]; if (acc >= k) return i / 255f; } return 1f; }
    }
}
