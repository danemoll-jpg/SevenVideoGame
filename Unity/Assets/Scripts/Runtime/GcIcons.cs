using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>QF53 (3): one white icon per pickup for the HUD, drawn once at run time (monochrome: white shapes, soft edges) -
    /// Boost = a double chevron, Shield = a ring, Push = three arcs (the wave), Comet = a ball with a streaming tail, Seeker = an orb in
    /// two orbits, Slick = a puddle with a sheen, Bolt = a zig-zag.</summary>
    public static class GcIcons
    {
        static readonly Dictionary<GcPickup, Sprite> _cache = new Dictionary<GcPickup, Sprite>();
        const int N = 96;
        public static Sprite Get(GcPickup p)
        {
            if (p == GcPickup.None) return null;
            if (_cache.TryGetValue(p, out var s) && s != null) return s;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "GcIcon_" + p, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var q = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);   // -1..1
                float d = Dist(p, q);                                                 // signed distance-ish (< 0 inside), in icon units
                float a = Mathf.Clamp01(0.5f - d * N * 0.5f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f); _cache[p] = s; return s;
        }
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { var pa = p - a; var ba = b - a; float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude); return (pa - ba * h).magnitude - r; }
        static float Ring(Vector2 p, Vector2 c, float rad, float w) => Mathf.Abs((p - c).magnitude - rad) - w;
        static float Disc(Vector2 p, Vector2 c, float rad) => (p - c).magnitude - rad;
        static float Arc(Vector2 p, Vector2 c, float rad, float w, float a0, float a1) { var d = p - c; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; if (ang < a0 || ang > a1) return 1f; return Mathf.Abs(d.magnitude - rad) - w; }
        static float Dist(GcPickup k, Vector2 p)
        {
            switch (k)
            {
                case GcPickup.Boost:
                    return Mathf.Min(Mathf.Min(Seg(p, new Vector2(-0.55f, -0.55f), new Vector2(-0.05f, 0f), 0.1f), Seg(p, new Vector2(-0.55f, 0.55f), new Vector2(-0.05f, 0f), 0.1f)),
                                     Mathf.Min(Seg(p, new Vector2(0.0f, -0.55f), new Vector2(0.5f, 0f), 0.1f), Seg(p, new Vector2(0.0f, 0.55f), new Vector2(0.5f, 0f), 0.1f)));
                case GcPickup.Shield: return Mathf.Min(Ring(p, Vector2.zero, 0.62f, 0.09f), Disc(p, Vector2.zero, 0.16f));
                case GcPickup.Push: return Mathf.Min(Mathf.Min(Arc(p, new Vector2(-0.6f, 0f), 0.45f, 0.07f, -50f, 50f), Arc(p, new Vector2(-0.6f, 0f), 0.85f, 0.07f, -45f, 45f)), Arc(p, new Vector2(-0.6f, 0f), 1.25f, 0.07f, -40f, 40f));
                case GcPickup.Comet:
                {
                    float ball = Disc(p, new Vector2(0.42f, 0.42f), 0.3f);
                    float tail = Mathf.Min(Mathf.Min(Seg(p, new Vector2(0.3f, 0.3f), new Vector2(-0.7f, -0.7f), 0.08f), Seg(p, new Vector2(0.5f, 0.15f), new Vector2(-0.35f, -0.75f), 0.05f)), Seg(p, new Vector2(0.15f, 0.5f), new Vector2(-0.75f, -0.35f), 0.05f));
                    return Mathf.Min(ball, tail);
                }
                case GcPickup.Seeker:
                {
                    var e1 = new Vector2(p.x, p.y * 2.4f); var e2 = new Vector2(p.x * 2.4f, p.y);
                    return Mathf.Min(Disc(p, Vector2.zero, 0.22f), Mathf.Min(Mathf.Abs(e1.magnitude - 0.72f) - 0.13f, Mathf.Abs(e2.magnitude - 0.72f) - 0.13f));
                }
                case GcPickup.Slick:
                {
                    var e = new Vector2(p.x, (p.y + 0.15f) * 1.8f); float puddle = e.magnitude - 0.78f;
                    float sheen = Ring(new Vector2(p.x + 0.2f, (p.y + 0.05f) * 1.8f), Vector2.zero, 0.3f, 0.05f);
                    return Mathf.Max(puddle, -sheen);                                    // the puddle with a dark sheen line cut into it
                }
                case GcPickup.Bolt:
                    return Mathf.Min(Mathf.Min(Seg(p, new Vector2(0.25f, 0.8f), new Vector2(-0.25f, 0.05f), 0.1f), Seg(p, new Vector2(-0.25f, 0.05f), new Vector2(0.25f, 0.0f), 0.1f)), Seg(p, new Vector2(0.25f, 0f), new Vector2(-0.2f, -0.8f), 0.1f));
            }
            return 1f;
        }
        /// <summary>The name the HUD shows beside the icon.</summary>
        public static string Name(GcPickup p) => p.ToString().ToUpperInvariant();
    }
}
