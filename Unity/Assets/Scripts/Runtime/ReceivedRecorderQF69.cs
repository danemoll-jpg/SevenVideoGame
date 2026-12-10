using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF69 (28, Dan): FIN_12's "Received" montage as moving shots, recorded from the real chapter scenes (check runs, like the trailer
    /// clips). ClipRecorder key "<c>shot-or-line-id=rec_N_world@rec:SECONDS</c>" (Tools/Run-ReceivedCaptures.ps1) hands the clip to
    /// <see cref="Record"/>: its own camera (the scene's framing at the trigger when the world's people are in it, else a clear framing
    /// composed on them), a slow orbit + push-in, 7 / Panther / their bike / the saucer hidden every frame (counted: must stay 0), no
    /// screen text, no guide light; the record ARRIVING = a soft white light coming up at the world's focus (Venus: pulsing on the
    /// Guardian; Mars: the temple display; the Cattalus square: the Cat-a-tron screen) while the speakers turn their heads to it and the
    /// speaker nods as if talking. 1920x1080 JPG frames at 30 fps (with -trailerfps: game time stepped at 1/60 s) into
    /// &lt;capture dir&gt;/received/&lt;name&gt;/ + clip.json; Tools/Video/encode_received.py makes Art/Video/received/&lt;name&gt;.mp4 (grayscale),
    /// which Build everything copies and converts to VP8 WebM for FinaleDirector.ReceivedClips.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class ReceivedRecorderQF69 : MonoBehaviour
    {
        // ---- the head turns (after every other LateUpdate: the animator's / the characters' own head code has run)
        class Head { public Transform bone, root; public Quaternion lastOut, lastBase; public bool main; }
        readonly List<Head> _heads = new List<Head>();
        Vector3 _focus; float _u, _t;
        public int HeadFrames { get; private set; }

        void LateUpdate()
        {
            float turnW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.45f, _u));
            float talkW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.55f, _u));
            foreach (var h in _heads)
            {
                if (h.bone == null || h.root == null) continue;
                // a bone nobody re-posed this frame still holds our last output: start from the base we turned, never add up (QF48 rule)
                var cur = h.bone.localRotation;
                var bas = Quaternion.Angle(cur, h.lastOut) < 0.01f ? h.lastBase : cur;
                h.bone.localRotation = bas;
                var to = _focus - h.bone.position; var toF = new Vector3(to.x, 0f, to.z); var rf = new Vector3(h.root.forward.x, 0f, h.root.forward.z);
                float yaw = toF.sqrMagnitude > 1e-4f && rf.sqrMagnitude > 1e-4f ? Mathf.Clamp(Vector3.SignedAngle(rf, toF, Vector3.up), -55f, 55f) : 0f;
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.3f, toF.magnitude)) * Mathf.Rad2Deg, -20f, 20f) * 0.5f;
                float nod = h.main ? (Mathf.Sin(_t * Mathf.PI * 2f * 2.6f) * 2.2f + Mathf.Sin(_t * Mathf.PI * 2f * 0.9f) * 1.4f) * talkW : 0f;
                var right = Vector3.Cross(Vector3.up, toF.sqrMagnitude > 1e-4f ? toF.normalized : rf.normalized);
                h.bone.rotation = Quaternion.AngleAxis(yaw * turnW, Vector3.up) * Quaternion.AngleAxis((pitch * turnW) + nod, right) * h.bone.rotation;
                h.lastBase = bas; h.lastOut = h.bone.localRotation; HeadFrames++;
            }
        }

        static Transform HeadOf(Transform root)
        {
            var an = root.GetComponentInChildren<Animator>();
            if (an != null && an.isHuman) { var b = an.GetBoneTransform(HumanBodyBones.Head); if (b != null) return b; }
            Transform best = null;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                var n = t.name.ToLowerInvariant();
                if (n == "head" || n.EndsWith(":head") || n == "mixamorig:head") return t;
                if (best == null && n.Contains("head") && !n.Contains("top") && !n.Contains("end") && !n.Contains("tip") && !n.Contains("drill")) best = t;
            }
            return best;
        }
        static bool BoundsOf(Transform t, out Bounds b)
        {
            b = default; bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                // a skinned body's renderer bounds are loose (often metres too big): measure it from its bones
                if (r is SkinnedMeshRenderer sk && sk.bones != null && sk.bones.Length > 2)
                {
                    foreach (var bone in sk.bones) { if (bone == null) continue; if (!any) { b = new Bounds(bone.position, Vector3.one * 0.1f); any = true; } else b.Encapsulate(bone.position); }
                    continue;
                }
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) b.Expand(0.15f);
            return any;
        }
        static bool Clear(Vector3 a, Vector3 b)
        {
            bool c = true; try { c = ChapterCamera.ClearLine(a, b); } catch { }
            var d = b - a; float len = d.magnitude; if (len < 0.5f) return c;
            return c && !Physics.Linecast(a, b - d / len * 0.6f, ~0, QueryTriggerInteraction.Ignore);
        }
        static bool InsideAny(Vector3 p, IEnumerable<Transform> skip)
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || skip.Any(s => s != null && r.transform.IsChildOf(s))) continue;
                var b = r.bounds; if (b.size.magnitude > 40f || b.size.magnitude < 0.3f) continue;
                b.Expand(0.3f); if (b.Contains(p)) return true;
            }
            return false;
        }
        static bool InView(Camera c, Vector3 p) { var v = c.WorldToViewportPoint(p); return v.z > 0.3f && v.x > 0.08f && v.x < 0.92f && v.y > 0.08f && v.y < 0.92f; }

        /// <summary>The world, from the clip's name (rec_1_venus ... rec_7_cattalus_meadow) or else the scene.</summary>
        static string WorldOf(string name)
        {
            var n = name.ToLowerInvariant();
            foreach (var w in new[] { "meadow", "venus", "mars", "europa", "asteroid", "mothership", "cattalus" }) if (n.Contains(w)) return w;
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant();
            if (s.Contains("biaveh")) return "mothership";
            foreach (var w in new[] { "venus", "mars", "europa", "asteroid", "cattalus" }) if (s.Contains(w)) return w;
            return "other";
        }

        /// <summary>The world's people (nearest the camera's look first) and where the record arrives (the focus).</summary>
        static List<Transform> Speakers(string world, Camera cam, out Vector3 focus, out string focusWhat)
        {
            var look = cam.transform.position + cam.transform.forward * 12f;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) look = hit.point;
            focus = look; focusWhat = "the scene camera's look";
            List<Transform> l = new List<Transform>();
            // the nearest k within 30 m of the place (a world's people far off in another district never pull the framing away)
            System.Func<IEnumerable<Component>, Vector3, int, List<Transform>> near = (cs, at, k) => cs.Where(c => c != null && c.gameObject.activeInHierarchy).Select(c => c.transform)
                .Where(t => (t.position - at).magnitude < 30f).OrderBy(t => (t.position - at).sqrMagnitude).Take(k).ToList();
            switch (world)
            {
                case "venus":
                    l = near(Object.FindObjectsByType<ElarimNpc>(FindObjectsSortMode.None), look, 1);
                    if (l.Count > 0 && BoundsOf(l[0], out var gb)) { focus = gb.center + l[0].forward * 0.45f + Vector3.up * gb.extents.y * 0.15f; focusWhat = "the Guardian's light (pulsing)"; }
                    break;
                case "mars":
                    focus = MarsLayout.DisplayAt; focusWhat = "the temple display";
                    l = near(Object.FindObjectsByType<MarsFolk>(FindObjectsSortMode.None).Where(f => !f.name.ToLowerInvariant().Contains("viper")), focus, 2);
                    break;
                case "europa":
                    l = Object.FindObjectsByType<Cetacean>(FindObjectsSortMode.None).Where(c => c != null && c.gameObject.activeInHierarchy).Select(c => c.transform)
                        .Where(t => (t.position - cam.transform.position).magnitude < 160f).OrderBy(t => (t.position - cam.transform.position).sqrMagnitude).Take(3).ToList();
                    if (l.Count > 0) { focus = l.Aggregate(Vector3.zero, (a, t) => a + t.position) / l.Count + Vector3.up * 2f; focusWhat = "the Cetaceans gathering"; }
                    break;
                case "asteroid":
                    l = near(Object.FindObjectsByType<MachinistRig>(FindObjectsSortMode.None), look, 1);
                    if (l.Count > 0 && BoundsOf(l[0], out var mb)) { focus = mb.center + l[0].forward * 2.2f + Vector3.up * mb.extents.y * 0.4f; focusWhat = "the archive beside the Machinist"; }
                    break;
                case "mothership":
                    l = near(Object.FindObjectsByType<MarsFolk>(FindObjectsSortMode.None), look, 2);
                    if (l.Count > 0 && BoundsOf(l[0], out var nb)) { focus = nb.center + l[0].forward * 2.0f + Vector3.up * nb.extents.y * 0.6f; focusWhat = "the memory structures in front of Nela"; }
                    break;
                case "cattalus":
                    var scr = Object.FindAnyObjectByType<CatatronScreen>();
                    if (scr != null) { focus = BoundsOf(scr.transform, out var sb) ? sb.center : scr.transform.position; focusWhat = "the Cat-a-tron screen"; }
                    l = near(Object.FindObjectsByType<CatFolk>(FindObjectsSortMode.None), focus, 1);   // the cat nearest the screen, framed close (small bodies; two far apart kept the camera 15 m out)
                    break;
            }
            return l;
        }

        /// <summary>A framing of the speakers + the focus: the scene's own at the trigger when they are in it and clear, else the first
        /// clear side (toward the scene camera first).</summary>
        static (Vector3 pos, Vector3 pivot, string how) Frame(Camera cam, List<Transform> speakers, Vector3 focus, List<GameObject> theirs)
        {
            var p0 = cam.transform.position; var skip = speakers.Concat(theirs.Select(g => g.transform)).ToList();
            if (speakers.Count == 0) return (p0, focus, "the scene's framing (no speaker in this world's shot)");
            // the people first; the focus joins the framing only when it is near them (a far screen never pulls the camera 40 m back)
            Bounds b = new Bounds(speakers[0].position, Vector3.one * 0.5f);
            foreach (var s in speakers) if (BoundsOf(s, out var sb)) b.Encapsulate(sb);
            if ((focus - b.center).magnitude < 8f) b.Encapsulate(focus);
            var c = b.center;
            // the scene's own framing only when the people are a readable size in it (the main speaker at least 12 % of the frame's height)
            float big = 9f; foreach (var sp in speakers) { float h = 0f; if (BoundsOf(sp, out var mb0)) { var d0 = Vector3.Distance(p0, mb0.center); h = mb0.size.y / Mathf.Max(0.1f, 2f * d0 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)); } big = Mathf.Min(big, h); }
            bool sceneOk = big >= 0.12f && speakers.All(s => InView(cam, BoundsOf(s, out var sb) ? sb.center : s.position)) && speakers.All(s => Clear(p0, BoundsOf(s, out var sb2) ? sb2.center : s.position));
            if (sceneOk) return (p0, c, "the scene's framing at the trigger (the people in it, clear)");
            float r = Mathf.Max(0.8f, b.extents.magnitude);
            float dist = Mathf.Max(2.6f, r / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.15f);
            var away = new Vector3(p0.x - c.x, 0f, p0.z - c.z); if (away.sqrMagnitude < 1e-3f) away = -speakers[0].forward; away.Normalize();
            // prefer the side the main speaker faces (his face, not his back)
            var face = new Vector3(speakers[0].forward.x, 0f, speakers[0].forward.z).normalized;
            var cands = new List<Vector3>(); foreach (var a in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 130f, -130f, 180f }) cands.Add(Quaternion.Euler(0f, a, 0f) * away);
            cands.Sort((x, y) => (Vector3.Dot(y, face) + 0.6f * Vector3.Dot(y, away)).CompareTo(Vector3.Dot(x, face) + 0.6f * Vector3.Dot(x, away)));
            foreach (var d in cands)
                for (float k = 1f; k >= 0.55f; k -= 0.15f)
                {
                    var p = c + d * dist * k + Vector3.up * Mathf.Max(0.5f, b.extents.y * 0.35f);
                    if (Clear(p, c) && speakers.All(s => Clear(p, BoundsOf(s, out var sb) ? sb.center : s.position)) && !InsideAny(p, skip))
                        return (p, c, $"composed on the people ({Vector3.SignedAngle(away, d, Vector3.up):0} deg from the scene camera's side, {dist * k:0.0} m)");
                }
            return (p0, c, "the scene's framing (no clear side found - LOOK AT THE CLIP)");
        }

        public static IEnumerator Record(ChapterCapture cap, Camera cam, string name, float secs)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) { cap.Log($"RECEIVED CLIP (QF69 28): {name} - NO CAMERA, not recorded"); yield break; }
            const int W = 1920, H = 1080; const float fps = 30f;
            string world = WorldOf(name);
            var dir = Path.Combine(DemoBoot.CaptureDir, "received", name); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
            var theirs = ClipRecorder.Theirs();
            var speakers = Speakers(world, cam, out var focus, out var focusWhat);
            var frame = Frame(cam, speakers, focus, theirs);

            var go = new GameObject("ReceivedRecorder_" + name); var me = go.AddComponent<ReceivedRecorderQF69>(); me._focus = focus;
            for (int i = 0; i < speakers.Count; i++) { var hb = HeadOf(speakers[i]); if (hb != null) me._heads.Add(new Head { bone = hb, root = speakers[i], lastOut = new Quaternion(0, 0, 0, 0), main = i == 0 }); }
            // the camera: a copy of the scene's look on its own placement; the player's camera is untouched
            var cgo = new GameObject("ReceivedCamera"); cgo.transform.SetParent(go.transform, false);
            var mc = cgo.AddComponent<Camera>(); mc.CopyFrom(cam); mc.rect = new Rect(0, 0, 1, 1); mc.depth = cam.depth - 1f; mc.fieldOfView = Mathf.Clamp(cam.fieldOfView, 34f, 60f);
            var ud = cgo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; ud.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var hdr = ImageGate.NewRT(W, H); var ldr = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            mc.targetTexture = hdr;
            // the record arriving: a soft white light at the focus (monochrome: white only), up between 15 % and 55 % of the clip
            var lgo = new GameObject("ReceivedLight"); lgo.transform.SetParent(go.transform, false); lgo.transform.position = focus;
            var lt = lgo.AddComponent<Light>(); lt.type = LightType.Point; lt.color = Color.white; lt.shadows = LightShadows.None; lt.intensity = 0f;
            float range = world == "europa" ? 40f : world == "asteroid" ? 12f : world == "meadow" ? 0f : 7f, peak = world == "europa" ? 8f : world == "venus" ? 5f : 4f, hz = world == "venus" ? 1.1f : 0.6f;
            lt.range = Mathf.Max(0.1f, range); lt.enabled = range > 0f;
            var guideOff = new List<Renderer>();
            foreach (var g in Object.FindObjectsByType<GuideOrb>(FindObjectsSortMode.None)) foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; guideOff.Add(r); }
            var canv = ClipRecorder.TextOff();
            var hidden = new List<Renderer>();

            // the move: a slow orbit (7 deg) round the pivot + a push-in (9 %) + a slight rise, eased
            var pivot = frame.pivot; var start = frame.pos; var off0 = start - pivot;
            float orbit = (Mathf.Abs(Vector3.Dot(off0.normalized, Vector3.up)) > 0.9f ? 0f : 7f) * (name.Length % 2 == 0 ? 1f : -1f);
            // the scene camera may cut away during the clip: the free drift uses its pose at the trigger
            var rot0 = cam.transform.rotation; var fwd0 = cam.transform.forward; var side0 = Vector3.Cross(Vector3.up, fwd0); side0 = side0.sqrMagnitude > 1e-4f ? side0.normalized : Vector3.right;
            bool free = world == "meadow" || speakers.Count == 0;          // no people: a slow drift across the place (the meadow's grass in the breeze)
            float t0 = Time.time, next = 0f; int n = 0, usMax = 0, subjSeen = 0, subjChecked = 0;
            while (Time.time - t0 < secs)
            {
                float t = Time.time - t0, u = Mathf.Clamp01(t / secs), e = u * u * (3f - 2f * u);
                me._u = u; me._t = t;
                if (free) { mc.transform.position = start + side0 * 0.9f * e + fwd0 * 0.6f * e + Vector3.up * 0.1f * e; mc.transform.rotation = Quaternion.AngleAxis(orbit * 0.4f * e, Vector3.up) * rot0; }
                else { var off = Quaternion.AngleAxis(orbit * e, Vector3.up) * off0 * Mathf.Lerp(1f, 0.91f, e) + Vector3.up * 0.18f * e; mc.transform.position = pivot + off; mc.transform.rotation = Quaternion.LookRotation(pivot - mc.transform.position); }
                float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.55f, u));
                lt.intensity = peak * ramp * (1f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f * hz));
                // 7 / Panther / bike / saucer: hidden every frame (anything that switched one back on is switched off again)
                foreach (var g in theirs) if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
                yield return new WaitForEndOfFrame();
                if (t + 1e-4f < next) continue;
                next += 1f / fps;
                int us = 0; var planes = GeometryUtility.CalculateFrustumPlanes(mc);
                foreach (var g in theirs) if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(planes, r.bounds)) us++;
                usMax = Mathf.Max(usMax, us);
                if (speakers.Count > 0) { subjChecked++; if (speakers.Any(s => s != null && InView(mc, BoundsOf(s, out var sb) ? sb.center : s.position))) subjSeen++; }
                Graphics.Blit(hdr, ldr);
                var prev = RenderTexture.active; RenderTexture.active = ldr; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(false); RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(dir, $"f{++n:0000}.jpg"), tex.EncodeToJPG(93));
            }
            foreach (var r in hidden) if (r != null) r.enabled = true;
            foreach (var c in canv) if (c != null) c.enabled = true;
            foreach (var r in guideOff) if (r != null) r.enabled = true;
            int heads = me._heads.Count, headFrames = me.HeadFrames;
            mc.targetTexture = null; hdr.Release(); ldr.Release(); Object.Destroy(tex); Object.Destroy(go);
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string spk = string.Join(", ", speakers.Where(s => s != null).Select(s => s.name));
            string JsonText(string s) => (s ?? "").Replace("\\", "/").Replace("\"", "'");
            File.WriteAllText(Path.Combine(dir, "clip.json"),
                "{\n" + $"  \"name\": \"{name}\", \"world\": \"{world}\", \"frames\": {n}, \"fps\": {fps:0}, \"us_in_frame\": {usMax},\n" +
                $"  \"speakers\": \"{JsonText(spk)}\", \"subject_frames\": {subjSeen}, \"subject_checked\": {subjChecked}, \"heads\": {heads},\n" +
                $"  \"source\": \"{JsonText(scene)} check run, {JsonText(frame.how)}; the record arrives at {JsonText(focusWhat)}; 7 / Panther / bike / saucer hidden\"\n}}\n");
            cap.Log($"RECEIVED CLIP (QF69 28): {name} ({world}) - {n} frames ({n / fps:0.0} s at {fps:0} fps, {W}x{H}, no screen text) from {scene}: camera {frame.how}; " +
                    $"the record arrives at {focusWhat}; speakers {speakers.Count} ({spk}) in frame {subjSeen} / {subjChecked}, heads turning {heads}; " +
                    $"7 / Panther / bike / saucer renderers in frame max {usMax} (must be 0) -> received/{name}/");
        }
    }
}
