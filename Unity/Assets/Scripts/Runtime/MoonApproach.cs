using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF30 (1): what is outside when the hull vanishes in FIN_01 - the Moon, large ahead of the window (Chapter 1's opening composition
    /// reversed: they are coming back to it), its lit face and bright limb, the lunar entrance they will fly into (a small dark opening
    /// on its near face - QF46 16: no light on it; from space nothing on the Moon glows), Earth beyond it, the stars round them (SaucerOutside's open space). Built at runtime, monochrome:
    /// the shading is baked into the textures (unlit), so it reads the same whatever the cabin's lights do.
    /// </summary>
    public class MoonApproach : MonoBehaviour
    {
        public static MoonApproach Current { get; private set; }
        public Transform Moon, Entrance, Earth;
        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>The view from <paramref name="eye"/> along <paramref name="dir"/>: the Moon's centre at <paramref name="dist"/>, radius <paramref name="r"/>.</summary>
        public static MoonApproach Build(Vector3 eye, Vector3 dir, float dist = 1250f, float r = 420f)
        {
            if (Current != null) Destroy(Current.gameObject);
            var root = new GameObject("MoonApproach"); var m = root.AddComponent<MoonApproach>(); Current = m;
            dir = dir.normalized;
            var centre = eye + dir * dist + Vector3.down * r * 0.18f;
            var moonT = new Texture2D(1024, 512, TextureFormat.RGBA32, true) { name = "MoonFace", wrapMode = TextureWrapMode.Clamp };
            var L = SunL;                                                      // the sun: high to one side of the viewer - a lit face, the shadow line down the other side
            Bake(moonT, L, MoonAlbedo, 0.08f, CraterNormal);
            m.Moon = Sphere("ApproachMoon", root.transform, centre, r, Quaternion.LookRotation(-dir), moonT);
            // the lunar entrance: a small dark opening on the near face, a little left of and below the centre. QF46 (16): it had
            // "EntranceRingGlow" round it - a flat ring 0.085-0.11 of the Moon's radius on an additive material (1.4: it bloomed), with
            // no fade: Dan's bright ring on the Moon. The landing guide is LandingRing, at the berth, only while landing.
            var nLocal = new Vector3(-0.22f, -0.18f, 0.96f).normalized; var nWorld = m.Moon.rotation * nLocal;
            var at = centre + nWorld * (r + 0.5f);
            var ent = new GameObject("ApproachEntrance").transform; ent.SetParent(root.transform, false); ent.position = at; ent.rotation = Quaternion.LookRotation(nWorld);
            var disc = new GameObject("EntranceDark"); disc.transform.SetParent(ent, false); disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.AddComponent<MeshFilter>().sharedMesh = Markers.DiscMesh(r * 0.05f, 32); var dm = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "EntranceDark" }; dm.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.03f)); if (dm.HasProperty("_Cull")) dm.SetFloat("_Cull", 0f); disc.AddComponent<MeshRenderer>().sharedMaterial = dm;
            m.Entrance = ent;
            // Earth beyond, smaller, upper right
            var earthT = new Texture2D(256, 128, TextureFormat.RGBA32, true) { name = "EarthFace", wrapMode = TextureWrapMode.Clamp };
            Bake(earthT, L, EarthAlbedo, 0.04f);
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            m.Earth = Sphere("ApproachEarth", root.transform, eye + dir * (dist * 2.4f) + side * dist * 0.95f + Vector3.up * dist * 0.55f, r * 0.42f, Quaternion.LookRotation(-dir), earthT);
            Debug.Log($"[Seven] FIN_01 (QF30 1): the Moon ahead of the window ({dist:0} m, radius {r:0} m: {Mathf.Atan(r / dist) * Mathf.Rad2Deg * 2f:0} deg across), the lunar entrance a small dark opening on its near face (no light on it, QF46 16), Earth beyond");
            return m;
        }
        // ---- QF55 (27, Dan): ONE Moon from space everywhere - the finale's look (Dan prefers it). The opening's disc (MoonOpening) and the
        // galley porthole's Moon (SaucerOutside) are made from the same albedo, craters and sun as FIN_01's approach.
        static readonly Vector3 SunL = new Vector3(-0.82f, 0.36f, 0.34f).normalized;
        static Texture2D _face; static Material _faceMat;
        /// <summary>The finale's Moon face (its UV sphere map, lit as in FIN_01), cached.</summary>
        public static Texture2D FaceTexture() { if (_face == null) { _face = new Texture2D(1024, 512, TextureFormat.RGBA32, true) { name = "MoonFace_shared", wrapMode = TextureWrapMode.Clamp }; Bake(_face, SunL, MoonAlbedo, 0.08f, CraterNormal); } return _face; }
        /// <summary>The same Moon as a flat disc seen face-on (alpha outside it) - for screen-space views (the opening).</summary>
        public static Texture2D DiscTexture(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var px = new Color[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                float x = i / (n - 1f) * 2f - 1f, y = j / (n - 1f) * 2f - 1f, rr = x * x + y * y;
                if (rr > 1f) { px[j * n + i] = new Color(0, 0, 0, 0); continue; }
                var nn = new Vector3(x, y, Mathf.Sqrt(1f - rr));
                float lam = Mathf.Clamp01(Vector3.Dot(CraterNormal(nn), SunL)) * Mathf.Clamp01(Vector3.Dot(nn, SunL) * 6f + 0.4f); float limb = Mathf.Pow(1f - Mathf.Clamp01(nn.z), 3f) * 0.35f * Mathf.Clamp01(lam * 3f);
                float v = Mathf.Clamp01((MoonAlbedo(nn) * (0.08f + lam * 0.95f) + limb) * 1.45f);
                px[j * n + i] = new Color(v, v, v, Mathf.SmoothStep(1f, 0.985f, rr));
            }
            t.SetPixels(px); t.Apply(true); return t;
        }
        /// <summary>Dress an existing sphere (radius 0.5 x scale, e.g. a primitive) as the shared Moon, its lit face toward <paramref name="viewer"/>.</summary>
        public static void Dress(Transform sphere, Vector3 viewer)
        {
            if (sphere == null) return;
            var mf = sphere.GetComponent<MeshFilter>(); var mr = sphere.GetComponent<MeshRenderer>(); if (mf == null || mr == null) return;
            if (mf.sharedMesh == null || mf.sharedMesh.name != "UVSphere") { mf.sharedMesh = UVSphere(96, 48); sphere.localScale *= 0.5f; }
            if (_faceMat == null) { _faceMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Moon_shared" }; _faceMat.SetTexture("_BaseMap", FaceTexture()); _faceMat.SetColor("_BaseColor", Color.white * 1.45f); }
            mr.sharedMaterial = _faceMat;
            var to = viewer - sphere.position; if (to.sqrMagnitude > 1e-4f) sphere.rotation = Quaternion.LookRotation(to.normalized);
        }
        static Transform Sphere(string name, Transform parent, Vector3 at, float r, Quaternion rot, Texture2D tex)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, rot); go.transform.localScale = Vector3.one * r;
            go.AddComponent<MeshFilter>().sharedMesh = UVSphere(96, 48);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name + "_mat" }; mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white * 1.45f);      // QF46 (16): in sunlight it is brighter than the haze behind it (it was the same gray)
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
        /// <summary>A UV sphere (radius 1) whose texture coordinates are (longitude, latitude) - so Bake knows each texel's normal.</summary>
        static Mesh UVSphere(int lon, int lat)
        {
            var v = new Vector3[(lon + 1) * (lat + 1)]; var uv = new Vector2[v.Length]; var t = new int[lon * lat * 6]; int k = 0;
            for (int j = 0; j <= lat; j++) for (int i = 0; i <= lon; i++)
            {
                float u = i / (float)lon, w = j / (float)lat; v[j * (lon + 1) + i] = N(u, w); uv[j * (lon + 1) + i] = new Vector2(u, w);
            }
            for (int j = 0; j < lat; j++) for (int i = 0; i < lon; i++)
            {
                int a = j * (lon + 1) + i, b = a + 1, c = a + lon + 1, d = c + 1;
                // QF46 (16): facing out. Until rc9 they faced in, so what showed was the inside of the FAR side: nearly all in shadow
                t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = b; t[k++] = d; t[k++] = c;
            }
            var m = new Mesh { name = "UVSphere", vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Vector3 N(float u, float w) { float lo = u * Mathf.PI * 2f, la = (w - 0.5f) * Mathf.PI; return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Cos(lo)); }
        static void Bake(Texture2D tex, Vector3 L, System.Func<Vector3, float> albedo, float ambient, System.Func<Vector3, Vector3> bump = null)
        {
            int W = tex.width, H = tex.height; var px = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                var n = N((x + 0.5f) / W, (y + 0.5f) / H);
                if (n.z < -0.25f) { px[y * W + x] = new Color(0.03f, 0.03f, 0.03f, 1f); continue; }          // the far side is never seen
                float lam = Mathf.Clamp01(Vector3.Dot(bump != null ? bump(n) : n, L)) * Mathf.Clamp01(Vector3.Dot(n, L) * 6f + 0.4f); float limb = Mathf.Pow(1f - Mathf.Clamp01(n.z), 3f) * 0.35f * Mathf.Clamp01(lam * 3f);
                float v = Mathf.Clamp01(albedo(n) * (ambient + lam * 0.95f) + limb);
                px[y * W + x] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(px); tex.Apply(true);
        }
        struct Crater { public Vector3 c; public float r, cosFar; public bool fresh; }
        static Crater[] _craters;
        /// <summary>A few large craters and many small ones over the near side.</summary>
        static Crater[] Craters
        {
            get
            {
                if (_craters != null) return _craters;
                var rnd = new System.Random(19); float R() => (float)rnd.NextDouble(); var l = new System.Collections.Generic.List<Crater>();
                for (int i = 0; i < 130; i++)
                {
                    var c = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 1.2f - 0.1f).normalized; float r = i < 9 ? 0.12f + R() * 0.07f : i < 40 ? 0.05f + R() * 0.05f : 0.018f + R() * 0.025f;
                    l.Add(new Crater { c = c, r = r, cosFar = Mathf.Cos(r * 1.6f), fresh = i % 7 == 0 });
                }
                return _craters = l.ToArray();
            }
        }
        /// <summary>QF46 (16): the craters as relief: each bowl's wall faces its middle, its rim falls away outside, so the sun draws them.</summary>
        static Vector3 CraterNormal(Vector3 n)
        {
            var m = n;
            foreach (var k in Craters)
            {
                float cs = Vector3.Dot(n, k.c); if (cs < k.cosFar) continue;
                float u = Mathf.Acos(Mathf.Clamp(cs, -1f, 1f)) / k.r; var away = n - k.c * cs; if (away.sqrMagnitude < 1e-8f) continue; away.Normalize();
                float tilt = u < 0.35f ? 0f : u < 1f ? -Mathf.SmoothStep(0f, 0.85f, (u - 0.35f) / 0.45f) * Mathf.Clamp01((1f - u) / 0.1f) : 0.55f * Mathf.Clamp01((u - 1f) / 0.08f) * Mathf.Clamp01((1.6f - u) / 0.5f);
                m += away * tilt;
            }
            m += new Vector3(Mathf.PerlinNoise(n.y * 9f + n.x * 5f + 3f, n.z * 11f + n.x * 4f + 8f) - 0.5f, Mathf.PerlinNoise(n.z * 9f + n.y * 6f + 21f, n.x * 11f - n.y * 4f + 30f) - 0.5f, 0f) * 0.12f;
            return m.normalized;
        }
        static float MoonAlbedo(Vector3 n)
        {
            float a = 0.72f;
            a -= 0.22f * Mathf.Clamp01((Mathf.PerlinNoise(n.x * 2.1f + 7f, n.y * 2.1f + n.z * 1.3f + 3f) - 0.45f) * 3f);        // the darker maria
            // the craters' floors a little darker, the fresh ones' rims and rays brighter (their relief is CraterNormal's)
            foreach (var k in Craters)
            {
                float cs = Vector3.Dot(n, k.c); if (cs < k.cosFar) continue;
                float u = Mathf.Acos(Mathf.Clamp(cs, -1f, 1f)) / k.r;
                if (u < 0.8f) a -= 0.06f; else if (u < 1.1f) a += k.fresh ? 0.12f : 0.04f; else if (k.fresh) a += 0.05f * (1.6f - u) / 0.5f;
            }
            a += (Mathf.PerlinNoise(n.x * 14f + n.y * 9f + 40f, n.y * 15f - n.x * 8f + n.z * 13f + 9f) - 0.5f) * 0.08f;
            return Mathf.Clamp(a, 0.25f, 0.9f);
        }
        static float EarthAlbedo(Vector3 n)
        {
            float land = Mathf.PerlinNoise(n.x * 2.6f + 11f, n.y * 2.6f + n.z * 1.7f) > 0.52f ? 0.48f : 0.3f;
            float cloud = Mathf.Clamp01((Mathf.PerlinNoise(n.x * 5f + 3f, n.y * 5f + n.z * 4f + 1f) - 0.55f) * 3f);
            return Mathf.Lerp(land, 0.95f, cloud * 0.8f);
        }
    }
}
