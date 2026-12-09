using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Seven
{
    /// <summary>
    /// QF53 (7): the racer select's 3D view - the highlighted racer ON their vehicle (the rider in their ride pose, made exactly as in a
    /// race: <see cref="GcVehicles.Make"/>), slowly turning on a lit turntable in their world's style, filmed by its own camera into a
    /// texture the menu shows. One per player (split screen: each player sees their own pick). The set stands far from every track
    /// (8 km out, 600 m up) and its camera uses the plain renderer (no world fog).
    /// Worlds: 7 = the Moon, Duchess = Cattalus, Tunneler = Europa, Nela = the mothership, Viper = Mars, the Scree = the Moon's
    /// prison, Ratwing = the mothership's dark. Each world = the studio's tone, the turntable's rim pattern and the light pillars round it.
    /// </summary>
    public class GcShowroom : MonoBehaviour
    {
        public RenderTexture Rt { get; private set; }
        public int Racer = -1;
        Camera _cam; Transform _table, _vehicle, _world; GcGame _game; float _spin;
        static readonly string[] World = { "the Moon", "Cattalus", "Europa", "the mothership", "Mars", "the Moon's prison", "the mothership's dark", "the saucer", "Venus's depths", "Mars's bridge", "Venus's gardens", "Europa's sea", "the asteroid" };   // QF64: + Panther, the Wormmaster, the Bridge Crew, an Elarim, a young Cetacean, the Machinist
        // per racer: background tone, rim segments, pillar count, pillar height
        static readonly float[] Tone = { 0.10f, 0.30f, 0.16f, 0.24f, 0.20f, 0.08f, 0.05f, 0.13f, 0.06f, 0.22f, 0.27f, 0.15f, 0.11f };
        static readonly int[] Rim = { 24, 12, 40, 6, 16, 8, 3, 20, 10, 14, 18, 36, 12 };
        static readonly int[] Pillars = { 6, 9, 5, 7, 4, 8, 3, 6, 4, 5, 7, 5, 6 };

        public static GcShowroom Make(GcGame g, int player, int w, int h)
        {
            var go = new GameObject("Showroom" + (player + 1)); go.transform.SetParent(g.transform, false);
            go.transform.position = new Vector3(8000f + player * 600f, 600f, 8000f);
            var s = go.AddComponent<GcShowroom>(); s._game = g; s.Build(w, h); return s;
        }
        void Build(int w, int h)
        {
            Rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = name + "_RT", antiAliasing = 2 }; Rt.Create();
            var cg = new GameObject("ShowroomCam"); cg.transform.SetParent(transform, false);
            _cam = cg.AddComponent<Camera>(); _cam.targetTexture = Rt; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.fieldOfView = 30f; _cam.nearClipPlane = 0.2f; _cam.farClipPlane = 120f; _cam.depth = -5f;
            var cd = _cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; if (UiOverlay.RendererIndex >= 0) cd.SetRenderer(UiOverlay.RendererIndex);
            cg.transform.localPosition = new Vector3(0f, 3.2f, -12.5f); cg.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            // the turntable: a dark disc on a stepped plinth with a glowing rim
            _table = new GameObject("Turntable").transform; _table.SetParent(transform, false);
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(plinth.GetComponent<Collider>()); plinth.name = "Plinth"; plinth.transform.SetParent(transform, false); plinth.transform.localPosition = new Vector3(0f, -0.35f, 0f); plinth.transform.localScale = new Vector3(8.6f, 0.25f, 8.6f); plinth.GetComponent<Renderer>().sharedMaterial = _game.Under;
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(disc.GetComponent<Collider>()); disc.name = "Disc"; disc.transform.SetParent(_table, false); disc.transform.localPosition = new Vector3(0f, -0.1f, 0f); disc.transform.localScale = new Vector3(7.6f, 0.1f, 7.6f); disc.GetComponent<Renderer>().sharedMaterial = _game.Road;
            // lights: a white key from the front-left, a rim from behind, a soft fill
            Light L(string n, Vector3 at, float range, float inten, LightType type = LightType.Point) { var lg = new GameObject(n); lg.transform.SetParent(transform, false); lg.transform.localPosition = at; var l = lg.AddComponent<Light>(); l.type = type; l.color = Color.white; l.range = range; l.intensity = inten; l.shadows = LightShadows.Soft; return l; }
            var key = L("Key", new Vector3(-5f, 6f, -6f), 30f, 40f, LightType.Spot); key.transform.LookAt(transform.position + Vector3.up * 1f); key.spotAngle = 55f;
            L("Rim", new Vector3(3f, 4f, 6f), 20f, 6f); L("Fill", new Vector3(5f, 2f, -5f), 20f, 2.5f).shadows = LightShadows.None;
            _world = new GameObject("World").transform; _world.SetParent(transform, false);
        }
        public void Show(int racer)
        {
            if (racer == Racer && _vehicle != null) return;
            Racer = racer;
            if (_vehicle != null) Destroy(_vehicle.gameObject);
            foreach (Transform c in _world) Destroy(c.gameObject);
            int k = Mathf.Clamp(racer, 0, Tone.Length - 1);
            _cam.backgroundColor = new Color(Tone[k], Tone[k], Tone[k]);
            // the world's style: rim lights round the turntable and light pillars behind it
            for (int i = 0; i < Rim[k]; i++)
            {
                float a = (i + 0.5f) / Rim[k] * Mathf.PI * 2f, len = Mathf.PI * 7.7f / Rim[k] * 0.6f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(seg.GetComponent<Collider>()); seg.name = "RimLight"; seg.transform.SetParent(_world, false);
                seg.transform.localPosition = new Vector3(Mathf.Sin(a) * 3.9f, -0.12f, Mathf.Cos(a) * 3.9f); seg.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f); seg.transform.localScale = new Vector3(len, 0.06f, 0.12f);
                seg.GetComponent<Renderer>().sharedMaterial = _game.Glow; seg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < Pillars[k]; i++)
            {
                float a = Mathf.Lerp(-70f, 70f, Pillars[k] == 1 ? 0.5f : i / (Pillars[k] - 1f)) * Mathf.Deg2Rad; float hgt = 6f + (i % 2) * 2.5f;
                var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(col.GetComponent<Collider>()); col.name = "LightPillar"; col.transform.SetParent(_world, false);
                col.transform.localPosition = new Vector3(Mathf.Sin(a) * 14f, hgt * 0.5f - 0.4f, Mathf.Cos(a) * 14f); col.transform.localScale = new Vector3(0.35f, hgt * 0.5f, 0.35f);
                col.GetComponent<Renderer>().sharedMaterial = k == 1 || k == 3 || k == 10 ? _game.GlowSoft : _game.Glow; col.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the racer on the vehicle, as in a race (the turntable turns it)
            var holder = new GameObject("RacerOnVehicle").transform; holder.SetParent(_table, false); holder.localPosition = new Vector3(0f, 0.25f, 0f);
            GcVehicles.Make(_game, racer, holder); _vehicle = holder;
            // frame it: its size from its renderers (the big ones - Viper, Ratwing - pull the camera back)
            var rs = holder.GetComponentsInChildren<Renderer>(); var b = new Bounds(holder.position + Vector3.up, Vector3.one);
            foreach (var r in rs) if (r.name != "HoverGlow") b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y * 1.4f, b.size.z);
            _cam.fieldOfView = 26f;
            float dist = Mathf.Clamp(size * 1.45f + 1.6f, 5.6f, 15f);
            _cam.transform.position = b.center + new Vector3(0f, 0.9f + dist * 0.24f, -dist); _cam.transform.LookAt(b.center + Vector3.down * 0.15f);
        }
        public string WorldName => Racer >= 0 && Racer < World.Length ? World[Racer] : "";
        void LateUpdate() { if (_table == null) return; _spin += Time.unscaledDeltaTime * 22f; _table.localRotation = Quaternion.Euler(0f, 150f + _spin, 0f); }
        void OnDestroy() { if (Rt != null) { Rt.Release(); Destroy(Rt); } }
    }
}
