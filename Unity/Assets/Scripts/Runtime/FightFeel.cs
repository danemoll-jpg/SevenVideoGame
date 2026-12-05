using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF55 (36): the fight's impact feel, shared. <see cref="HitStop"/> = a few frames' pause on impact (Time.timeScale dipped and
    /// always restored: its own watchdog puts the scale back even if a pause menu saved the dipped value; -testspeed is kept, it is
    /// the scale it restores). <see cref="Afterimage"/> = fading white ghost copies of 7 behind a dash (baked skinned meshes, a small
    /// pool, cheap). Strictly monochrome: white only.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        static HitStop _i;
        static float _base = 1f, _dipped = -1f, _untilReal; static int _untilFrame; static bool _on;
        public static int Count { get; private set; }
        public static float Longest { get; private set; }
        const float Dip = 0.06f;

        /// <summary>Pause the game for about <paramref name="seconds"/> of real time (0.04 - 0.08 typical).</summary>
        public static void Do(float seconds)
        {
            if (seconds <= 0f || PauseMenu.IsOpen) return;
            if (_i == null) { var g = new GameObject("HitStop"); DontDestroyOnLoad(g); _i = g.AddComponent<HitStop>(); }
            float now = Time.timeScale;
            if (!_on)
            {
                if (now < 0.2f) return;                   // something else holds the game nearly still (a slow-motion beat): leave it alone
                _base = now; _dipped = now * Dip; Time.timeScale = _dipped; _on = true;
            }
            Count++; Longest = Mathf.Max(Longest, seconds);
            // QF29: frame-counted in check runs (deterministic steps), real time for a player
            if (DemoBoot.Deterministic) _untilFrame = Mathf.Max(_untilFrame, Time.frameCount + Mathf.Max(1, Mathf.RoundToInt(seconds / DemoBoot.CaptureStep)));
            else _untilReal = Mathf.Max(_untilReal, Time.unscaledTime + seconds);
        }

        void LateUpdate()
        {
            if (_on)
            {
                bool done = DemoBoot.Deterministic ? Time.frameCount >= _untilFrame : Time.unscaledTime >= _untilReal;
                if (!done || PauseMenu.IsOpen) return;
                _on = false;
                if (Mathf.Approximately(Time.timeScale, _dipped)) Time.timeScale = _base;
                return;
            }
            // the watchdog: the dipped scale is never left behind (a pause menu opened mid-stop restores what it saved = the dip)
            if (_dipped > 0f && !PauseMenu.IsOpen && Mathf.Approximately(Time.timeScale, _dipped)) { Time.timeScale = _base; Debug.Log("[Seven] HIT STOP (QF55 36): a dipped time scale was left behind - restored"); }
        }
    }

    /// <summary>QF55 (36): white afterimages of 7 behind her dashes (a fading ghost every ~0.05 s while the dash lasts).</summary>
    public class Afterimage : MonoBehaviour
    {
        const int Pool = 6; const float Life = 0.26f, Glow = 0.16f;
        class Ghost { public GameObject Root; public List<MeshFilter> Parts = new List<MeshFilter>(); public Material Mat; public float Born = -9f; }
        readonly List<Ghost> _ghosts = new List<Ghost>();
        SkinnedMeshRenderer[] _skins; float _until, _next; int _made;
        public static int Made { get; private set; }

        public static Afterimage For(Component who) { var a = who.GetComponent<Afterimage>(); return a != null ? a : who.gameObject.AddComponent<Afterimage>(); }

        /// <summary>Leave ghosts behind for the next <paramref name="seconds"/>.</summary>
        public void Trail(float seconds) { _until = Mathf.Max(_until, Time.time + seconds); if (Time.time >= _next) Spawn(); }

        void LateUpdate()
        {
            if (Time.time < _until && Time.time >= _next) Spawn();
            foreach (var g in _ghosts)
            {
                if (g.Root == null || !g.Root.activeSelf) continue;
                float k = 1f - (Time.time - g.Born) / Life;
                if (k <= 0f) { g.Root.SetActive(false); continue; }
                float v = Glow * k * k;
                if (g.Mat.HasProperty("_Intensity")) g.Mat.SetFloat("_Intensity", v);
                if (g.Mat.HasProperty("_BaseColor")) g.Mat.SetColor("_BaseColor", Color.white * v);
            }
        }

        void Spawn()
        {
            _next = Time.time + 0.05f;
            if (_skins == null) _skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Ghost g = null; float oldest = float.MaxValue;
            foreach (var x in _ghosts) { if (x.Root != null && !x.Root.activeSelf) { g = x; break; } if (x.Born < oldest) { oldest = x.Born; g = x; } }
            if (_ghosts.Count < Pool && (g == null || g.Root.activeSelf)) { g = new Ghost { Mat = Markers.Additive(Glow) }; g.Root = new GameObject("SevenAfterimage"); _ghosts.Add(g); }
            if (g == null) return;
            int n = 0;
            foreach (var s in _skins)
            {
                if (s == null || !s.enabled || !s.gameObject.activeInHierarchy || s.sharedMesh == null) continue;
                if (n >= g.Parts.Count)
                {
                    var p = new GameObject("Part").AddComponent<MeshFilter>(); p.transform.SetParent(g.Root.transform, false);
                    p.sharedMesh = new Mesh { name = "AfterimageBake" };
                    var r = p.gameObject.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    g.Parts.Add(p);
                }
                var part = g.Parts[n++];
                part.gameObject.SetActive(true);
                s.BakeMesh(part.sharedMesh, true);                      // QF46: BakeMesh(true) already has the scale in it
                part.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation); part.transform.localScale = Vector3.one;
                var mats = new Material[Mathf.Max(1, part.sharedMesh.subMeshCount)]; for (int i = 0; i < mats.Length; i++) mats[i] = g.Mat;
                part.GetComponent<MeshRenderer>().sharedMaterials = mats;
            }
            for (int i = n; i < g.Parts.Count; i++) g.Parts[i].gameObject.SetActive(false);
            g.Born = Time.time; g.Root.SetActive(true); _made++; Made++;
        }

        void OnDestroy() { foreach (var g in _ghosts) if (g.Root != null) Destroy(g.Root); }
    }
}
