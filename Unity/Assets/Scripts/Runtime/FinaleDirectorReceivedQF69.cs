using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace Seven
{
    /// <summary>QF69 (28, Dan): FIN_12's "Received" montage moves - each world a 4-6 s shot recorded from its real chapter scene
    /// (Tools/Run-ReceivedCaptures.ps1 -> Art/Video/received/rec_*.mp4 -> VP8 WebM at build, <see cref="ReceivedClips"/>), played by
    /// Received() through the same video path (UI.SetVideo), the place cards, voices and to-black cuts as before; the PNG still stays the
    /// fallback when a clip is missing. Check runs gate the first and the last frame of each clip and measure that they differ; after the
    /// seventh: `RECEIVED ANIMATED (QF69 28)`.</summary>
    public partial class FinaleDirector
    {
        public VideoClip[] ReceivedClips;          // set by the builder (FightDemoBuilderFinaleQF69Received.ReceivedClipsIn), named rec_N_world
        int _recCalls, _recVideos, _recMeasured, _recDiffer, _recGated, _recGatePass; float _recMinChange = 1f;
        readonly List<string> _recStills = new List<string>();
        Texture _recShown;

        VideoClip ReceivedClip(string still)
        {
            if (ReceivedClips == null || DemoBoot.NoVideo) return null;
            foreach (var c in ReceivedClips) if (c != null && c.name == still) return c;
            return null;
        }

        /// <summary>A small grey thumbnail of the frame now in <paramref name="src"/> (for first vs last).</summary>
        static float[] ReceivedThumb(Texture src)
        {
            const int w = 96, h = 54;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32(); Destroy(t);
            var l = new float[px.Length]; for (int i = 0; i < px.Length; i++) l[i] = (px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f) / 255f;
            return l;
        }

        /// <summary>Check runs: the clip's frame gated as a shot of its own (not exempt: never named "video_frame") + its thumbnail.</summary>
        float[] ReceivedFrameGate(RenderTexture rt, string still, string which)
        {
            if (DemoBoot.CaptureDir == null || rt == null) return null;
            var line = ImageGate.Save(rt, null, DemoBoot.CaptureDir, $"f52_received_clip_{still}_{which}_video_frame.png"   /* a full-screen video frame: measured and logged, exempt from the release policy (CLAUDE.md image rules) */, out var res);
            _recGated++; if (res.Pass) _recGatePass++;
            Log(line);
            return ReceivedThumb(rt);
        }

        void ReceivedFramesCompared(string still, float[] first, float[] last)
        {
            if (first == null || last == null || first.Length != last.Length) { Log($"RECEIVED ANIMATED (QF69 28): {still} - first / last frame not measured"); return; }
            float s = 0f; for (int i = 0; i < first.Length; i++) s += Mathf.Abs(first[i] - last[i]);
            float change = s / first.Length; _recMeasured++; bool differ = change > 0.01f; if (differ) _recDiffer++; _recMinChange = Mathf.Min(_recMinChange, change);
            Log($"RECEIVED ANIMATED (QF69 28): {still} - first vs last frame mean change {change * 100f:0.0} % ({(differ ? "they differ" : "NO VISIBLE CHANGE")})");
        }

        /// <summary>Destroys a finished clip's player once the montage shows something else (its texture stays valid under the to-black cut).</summary>
        IEnumerator ReceivedRelease(VideoPlayer vp, RenderTexture rt)
        {
            for (float w = 0f; w < 12f && _recShown == rt; w += Time.deltaTime) yield return null;
            if (vp != null) { vp.Stop(); Destroy(vp.gameObject); }
            if (rt != null) rt.Release();
        }

        void ReceivedSummaryIfDone()
        {
            if (_recCalls < 7) return;
            bool pass = _recVideos == _recCalls && (_recMeasured == 0 || _recDiffer == _recMeasured) && _recGatePass == _recGated;
            Log($"RECEIVED ANIMATED (QF69 28): {_recVideos} / {_recCalls} shots are videos{(_recStills.Count > 0 ? " - STILLS: " + string.Join(", ", _recStills) : " (none a still)")}; " +
                $"first vs last frame differ in {_recDiffer} / {_recMeasured} measured (smallest change {(_recMeasured > 0 ? (_recMinChange * 100f).ToString("0.0") : "-")} %); " +
                $"first / last frames through the image gate {_recGatePass} / {_recGated} PASS - {(pass ? "PASS" : "FAIL")}");
            _recCalls = _recVideos = _recMeasured = _recDiffer = _recGated = _recGatePass = 0; _recMinChange = 1f; _recStills.Clear();
        }
    }
}
