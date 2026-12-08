using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF24 (10) - the mothership's communication relays, redesigned as Biavian technology for a telepathic people: a slender
    /// pearly pylon rising from the floor, a glowing crystal NODE at the top inside a ring of smooth petals, a small resonance
    /// PLATE on its front where she lays her palm. Damaged (Ratwing's work) = the node dark and cracked, the petals jammed
    /// half-open at odd angles, faint white sparks. Restored = the node lights, the cracks fade, the petals open fully and a wave
    /// of light runs out along the floor channel toward the district it reconnects (the payoff).
    /// Built by FightDemoBuilderBiavehQF24.RelayPylon; driven by the director (BiavehDirector.RelayTouch).
    /// </summary>
    public class RelayDevice : MonoBehaviour
    {
        public Renderer Node, PlateGlow; public GameObject Cracks; public Transform Plate;
        public Transform[] Petals; public float[] JamDeg; public float OpenDeg = 62f;
        public Renderer[] Channel;
        public bool Restored { get; private set; }
        float _spark;
        public Vector3 PlateNormal => Plate != null ? Plate.forward : transform.forward;
        public Vector3 PlateUp => Plate != null ? Plate.up : Vector3.up;

        // ---- QF63 (QF62 BIA_10_N1): each relay's MARK - a glyph of white light on its plate that flares at her touch and stays lit
        // once the relay is restored; the archive control (BIA_10) takes the three marks in the order she restored them.
        /// <summary>Which mark this relay carries (0 ring, 1 wave, 2 triangle; -1 none). Set by the director.</summary>
        [System.NonSerialized] public int GlyphKind = -1;
        public static readonly string[] GlyphNames = { "ring", "wave", "triangle" };
        LineRenderer[] _glyph; Material _glyphMat;
        public Vector3 GlyphAt => (Plate != null ? Plate.position : transform.position + Vector3.up * 1.02f) + PlateNormal * 0.022f;   // on the plate's face (1.5 cm thick)
        /// <summary>The strokes of a mark, in its own plane (x right, y up), radius about 1.</summary>
        public static List<Vector3[]> GlyphStrokes(int kind)
        {
            var l = new List<Vector3[]>();
            Vector3[] Circle(float r, int n) { var c = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f; c[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); } return c; }
            if (kind == 0) { l.Add(Circle(1f, 32)); l.Add(Circle(0.28f, 12)); }                                  // the ring: a circle round a small one
            else if (kind == 1)                                                                                         // the wave: two waves, one above the other
                foreach (var y in new[] { 0.32f, -0.32f }) { var w = new Vector3[25]; for (int i = 0; i < 25; i++) { float u = i / 24f; w[i] = new Vector3(-1f + 2f * u, y + Mathf.Sin(u * Mathf.PI * 3f) * 0.3f, 0f); } l.Add(w); }
            else                                                                                                         // the triangle: point up, a bar across its middle
            {
                var t = new Vector3[4]; for (int i = 0; i <= 3; i++) { float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 3f; t[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); }
                l.Add(t); l.Add(new[] { new Vector3(-0.45f, -0.1f, 0f), new Vector3(0.45f, -0.1f, 0f) });
            }
            return l;
        }
        /// <summary>A mark of white light at <paramref name="at"/> facing <paramref name="normal"/> (radius in metres) on a dark inlay disc so it
        /// reads against the pale surfaces. Monochrome: white emission only.</summary>
        public static GameObject MakeGlyph(int kind, string name, Transform parent, Vector3 at, Vector3 normal, Vector3 up, float radius, out LineRenderer[] lines, out Material mat)
        {
            var root = new GameObject(name); if (parent != null) root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-normal, up));      // local -z = out of the surface; the strokes in local xy
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(disc.GetComponent<Collider>()); disc.name = name + "_Inlay";
            disc.transform.SetParent(root.transform, false); disc.transform.localPosition = new Vector3(0f, 0f, 0.003f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); disc.transform.localScale = new Vector3(radius * 2.6f, 0.001f, radius * 2.6f);
            var dm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); if (dm.HasProperty("_BaseColor")) dm.SetColor("_BaseColor", new Color(0.07f, 0.07f, 0.07f, 1f));
            var dr = disc.GetComponent<Renderer>(); dr.sharedMaterial = dm; dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mat = Markers.Additive(0f);
            var strokes = GlyphStrokes(kind); lines = new LineRenderer[strokes.Count];
            for (int i = 0; i < strokes.Count; i++)
            {
                var g = new GameObject(name + "_Stroke" + i); g.transform.SetParent(root.transform, false);
                var lr = g.AddComponent<LineRenderer>(); lr.useWorldSpace = false; lr.alignment = LineAlignment.TransformZ;
                lr.positionCount = strokes[i].Length; for (int k = 0; k < strokes[i].Length; k++) lr.SetPosition(k, strokes[i][k] * radius);
                lr.widthMultiplier = radius * 0.14f; lr.numCapVertices = 2; lr.numCornerVertices = 2; lr.sharedMaterial = mat;
                lr.startColor = lr.endColor = Color.white; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
                lines[i] = lr;
            }
            return root;
        }
        /// <summary>A mark's brightness (0 = dark).</summary>
        public static void GlyphGlow(Material mat, float k)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", k);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white * k);
        }
        void EnsureGlyph()
        {
            if (_glyph != null || GlyphKind < 0) return;
            MakeGlyph(GlyphKind, name + "_Mark", transform, GlyphAt, PlateNormal, PlateUp, 0.045f, out _glyph, out _glyphMat);
        }
        /// <summary>The mark shown steadily (k) or hidden (k = 0).</summary>
        public void ShowGlyph(float k) { if (GlyphKind < 0) return; EnsureGlyph(); GlyphGlow(_glyphMat, k); if (_glyph != null && _glyph.Length > 0) _glyph[0].transform.parent.gameObject.SetActive(k > 0f); }
        public bool GlyphShown => _glyph != null && _glyph.Length > 0 && _glyph[0].transform.parent.gameObject.activeSelf;
        /// <summary>At her touch: the mark flares (bright, then settles to a steady glow).</summary>
        public IEnumerator FlareGlyph()
        {
            if (GlyphKind < 0) yield break;
            ShowGlyph(0.01f);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { float k = t < 0.25f ? Mathf.Lerp(0.2f, 3.2f, t / 0.25f) : Mathf.Lerp(3.2f, 1.1f, Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 1.05f)); GlyphGlow(_glyphMat, k); yield return null; }
            GlyphGlow(_glyphMat, 1.1f);
        }

        void Start() { if (!Restored) Set(false); }

        static void Glow(Renderer r, float v) { if (r != null) Glowing.Set(r, v); }
        void PetalsTo(float k)
        {
            if (Petals == null) return;
            for (int i = 0; i < Petals.Length; i++)
                if (Petals[i] != null)
                {
                    Petals[i].localRotation = Quaternion.Euler(0f, i * 360f / Petals.Length, 0f);
                    if (Petals[i].childCount > 0) Petals[i].GetChild(0).localRotation = Quaternion.Euler(Mathf.Lerp(JamDeg != null && i < JamDeg.Length ? JamDeg[i] : 20f, OpenDeg, k), 0f, 0f);
                }
        }
        /// <summary>At once: broken (false) or restored (true) - for checkpoints / revisits.</summary>
        public void Set(bool restored)
        {
            Restored = restored;
            Glow(Node, restored ? 1.8f : 0.12f); Glow(PlateGlow, restored ? 0.6f : 0.25f);
            if (Cracks != null) Cracks.SetActive(!restored);
            PetalsTo(restored ? 1f : 0f);
            if (Channel != null) foreach (var c in Channel) Glow(c, restored ? 0.7f : 0.05f);
            ShowGlyph(restored ? 1.1f : 0f);                                  // QF63: a restored relay keeps its mark lit
        }
        /// <summary>The payoff: the node lights (the cracks fade), the petals open, a wave of light runs along the floor channel.</summary>
        public IEnumerator Restore()
        {
            if (Restored) yield break;
            Restored = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                Glow(Node, Mathf.Lerp(0.12f, 2.6f, u)); Glow(PlateGlow, Mathf.Lerp(0.25f, 1.2f, u));
                PetalsTo(u);
                if (Cracks != null && t > 0.45f) Cracks.SetActive(false);
                yield return null;
            }
            if (Channel != null)
                for (float t = 0f; t < 1.6f; t += Time.deltaTime)
                {
                    float front = t / 1.6f * (Channel.Length + 3);
                    for (int i = 0; i < Channel.Length; i++) { float d = front - i; Glow(Channel[i], d < 0f ? 0.05f : d < 1.5f ? Mathf.Lerp(2.4f, 0.7f, d / 1.5f) : 0.7f); }
                    yield return null;
                }
            Glow(Node, 1.8f); Glow(PlateGlow, 0.6f);
            if (Channel != null) foreach (var c in Channel) Glow(c, 0.7f);
            if (!GlyphShown) ShowGlyph(1.1f);                                  // QF63: its mark stays lit
        }
        /// <summary>Broken: faint white sparks round the jammed petals every so often, a flicker in the dead node.</summary>
        void Update()
        {
            if (Restored || Node == null) return;
            _spark -= Time.deltaTime;
            if (_spark <= 0f)
            {
                _spark = Random.Range(1.4f, 3.2f);
                StartCoroutine(Spark());
            }
        }
        IEnumerator Spark()
        {
            var at = Node.transform.position + Random.insideUnitSphere * 0.14f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>());
            go.name = "RelaySpark"; go.transform.position = at; go.transform.localScale = Vector3.one * 0.03f;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Markers.Additive(2.5f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Glow(Node, 0.5f);
            if (Random.value < 0.5f) AudioKit.Play("spark", at, 0.25f, 0.1f, AudioKit.Bus.Sfx, 8f);
            var v = Random.onUnitSphere * 0.6f + Vector3.up * 0.3f;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { go.transform.position += v * Time.deltaTime; go.transform.localScale = Vector3.one * Mathf.Lerp(0.03f, 0.005f, t / 0.25f); yield return null; }
            Destroy(go); if (!Restored) Glow(Node, 0.12f);
        }
    }
}
