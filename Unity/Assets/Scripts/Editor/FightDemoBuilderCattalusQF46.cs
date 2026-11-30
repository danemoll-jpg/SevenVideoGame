using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using C = Seven.CattalusLayout;

namespace Seven.EditorTools
{
    /// <summary>
    /// QF46 - Cattalus's new set pieces, all from the cardboard kit (corrugation, tape, hand lettering):
    ///  - item 8: the sliding public gate (a panel on wheels on its track, the sleeve it rolls into);
    ///  - item 9: the crate she sits on and Panther's smaller box beside it;
    ///  - items 10 / 12: the podium as its own object (the prizes stand ON it) and the Deluxe Retreat as a real box: panels with a
    ///    cut entry, a den with the little shelf and packing paper, and above it an open-topped nest of crumpled paper;
    ///  - item 12: the quiet corner's screen of tall cat grass in cardboard planters.
    /// </summary>
    public static partial class FightDemoBuilder
    {
        // ---------------------------------------------------------------------------------------- small parts
        /// <summary>A flat piece of board with square corners (the kit's box body softens its top edge by 4 cm: too much for a panel).</summary>
        static void Sheet(List<Vector3> v, List<int> t, Vector3 c, Vector3 size, float yaw)
        {
            float h = size.y, ch = Mathf.Min(0.004f, h * 0.15f);
            Loft(v, t, c, size.x * 0.5f, size.z * 0.5f, yaw, new List<(float y, float inset)> { (-h * 0.5f, 0f), (h * 0.5f - ch, 0f), (h * 0.5f, ch) });
        }
        /// <summary>Hand-lettered capitals (marker strokes, a little uneven): origin = the left end of the base line.</summary>
        static void HandLetters(List<Vector3> v, List<int> t, string text, Vector3 origin, Vector3 right, Vector3 up, float h, float r, int seed)
        {
            var rnd = new System.Random(seed); float J() => ((float)rnd.NextDouble() - 0.5f) * 0.07f;
            float x = 0f;
            foreach (char ch in text)
            {
                if (ch == ' ') { x += 0.55f; continue; }
                foreach (var stroke in LetterStrokes(ch))
                {
                    var pts = stroke.Select(q => origin + (right * (x + q.x + J()) + up * (q.y + J())) * h).ToList();
                    Sweep(v, t, pts, r, false, 4);
                }
                x += 0.85f;
            }
        }
        static float LettersWidth(string text, float h) { float x = 0f; foreach (char ch in text) x += ch == ' ' ? 0.55f : 0.85f; return (x - 0.25f) * h; }
        static Vector2[][] LetterStrokes(char c)
        {
            Vector2 V(float x, float y) => new Vector2(x, y);
            switch (c)
            {
                case 'P': return new[] { new[] { V(0, 0), V(0, 1) }, new[] { V(0, 1), V(0.5f, 0.95f), V(0.55f, 0.72f), V(0.4f, 0.52f), V(0, 0.48f) } };
                case 'L': return new[] { new[] { V(0, 1), V(0, 0), V(0.5f, 0) } };
                case 'E': return new[] { new[] { V(0.5f, 1), V(0, 1), V(0, 0), V(0.5f, 0) }, new[] { V(0, 0.52f), V(0.4f, 0.52f) } };
                case 'A': return new[] { new[] { V(0, 0), V(0.3f, 1), V(0.6f, 0) }, new[] { V(0.13f, 0.4f), V(0.47f, 0.4f) } };
                case 'S': return new[] { new[] { V(0.52f, 0.88f), V(0.28f, 1), V(0.04f, 0.8f), V(0.28f, 0.54f), V(0.54f, 0.28f), V(0.3f, 0), V(0, 0.12f) } };
                case 'W': return new[] { new[] { V(0, 1), V(0.16f, 0), V(0.32f, 0.6f), V(0.48f, 0), V(0.64f, 1) } };
                case 'I': return new[] { new[] { V(0.25f, 0), V(0.25f, 1) } };
                case 'T': return new[] { new[] { V(0, 1), V(0.6f, 1) }, new[] { V(0.3f, 1), V(0.3f, 0) } };
                case 'D': return new[] { new[] { V(0, 0), V(0, 1), V(0.4f, 0.85f), V(0.55f, 0.5f), V(0.4f, 0.12f), V(0, 0) } };
                case 'U': return new[] { new[] { V(0, 1), V(0.04f, 0.2f), V(0.28f, 0), V(0.5f, 0.2f), V(0.55f, 1) } };
                case 'X': return new[] { new[] { V(0, 0), V(0.55f, 1) }, new[] { V(0, 1), V(0.55f, 0) } };
                case 'F': return new[] { new[] { V(0.5f, 1), V(0, 1), V(0, 0) }, new[] { V(0, 0.52f), V(0.4f, 0.52f) } };
                case 'R': return new[] { new[] { V(0, 0), V(0, 1), V(0.5f, 0.92f), V(0.5f, 0.6f), V(0, 0.5f), V(0.55f, 0) } };
                case 'G': return new[] { new[] { V(0.52f, 0.88f), V(0.26f, 1), V(0, 0.5f), V(0.26f, 0), V(0.54f, 0.14f), V(0.54f, 0.45f), V(0.32f, 0.45f) } };
                case 'H': return new[] { new[] { V(0, 0), V(0, 1) }, new[] { V(0.5f, 0), V(0.5f, 1) }, new[] { V(0, 0.5f), V(0.5f, 0.5f) } };
                default: return new[] { new[] { V(0, 0.5f), V(0.5f, 0.5f) } };
            }
        }
        /// <summary>A sheet of crumpled paper: facets at uneven heights; h(u, w) = its height over the sheet (u, w in -1..1).</summary>
        static void CrumpledSheet(List<Vector3> v, List<int> t, Vector3 c, float hx, float hz, int nx, int nz, System.Func<float, float, float> h, float rough, int seed)
        {
            var rnd = new System.Random(seed); var p = new Vector3[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
            {
                float u = i * 2f / nx - 1f, w = j * 2f / nz - 1f; bool edge = i == 0 || j == 0 || i == nx || j == nz;
                float jx = edge ? 0f : ((float)rnd.NextDouble() - 0.5f) * 1.1f * hx / nx, jz = edge ? 0f : ((float)rnd.NextDouble() - 0.5f) * 1.1f * hz / nz;
                p[i, j] = c + new Vector3(u * hx + jx, Mathf.Max(0.004f, h(u, w) + (float)rnd.NextDouble() * rough), w * hz + jz);
            }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                // two triangles per cell, each on its own vertices (hard creases), seen from both sides
                var a = p[i, j]; var b = p[i, j + 1]; var d = p[i + 1, j]; var e = p[i + 1, j + 1];
                void Tri(Vector3 q0, Vector3 q1, Vector3 q2) { int k = v.Count; v.Add(q0); v.Add(q1); v.Add(q2); t.Add(k); t.Add(k + 1); t.Add(k + 2); k = v.Count; v.Add(q0); v.Add(q1); v.Add(q2); t.Add(k); t.Add(k + 2); t.Add(k + 1); }
                if ((i + j) % 2 == 0) { Tri(a, b, e); Tri(a, e, d); } else { Tri(a, b, d); Tri(b, e, d); }
            }
        }
        /// <summary>Corrugation lines on one side of a box (face = its outward direction, along / up = the face's axes).</summary>
        static void Corrugation(AK k, CtMats m, Vector3 faceC, Vector3 along, float halfW, float h, float pitch, float r = 0.008f)
        {
            var (rv, rt) = k.Of(m.cardDark);
            for (float x = -halfW + pitch * 0.5f; x < halfW; x += pitch) Sweep(rv, rt, new[] { faceC + along * x + Vector3.up * 0.03f, faceC + along * x + Vector3.up * (h - 0.03f) }, r, false, 4);
        }
        /// <summary>A closed, taped shipping crate (a solid seat): corrugated sides, tape over the lid and down the ends, a printed stamp.</summary>
        static Transform TapedCrate(CtMats m, string name, Vector3 at, Vector3 size, float yaw, Transform parent, string stamp, int seed)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, false); root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var k = new AK(); var hx = size.x * 0.5f; var hz = size.z * 0.5f; float h = size.y;
            { var (v, t) = k.Of(m.card); Sheet(v, t, Vector3.up * h * 0.5f, size, 0f); }
            foreach (var s in new[] { -1f, 1f })
            {
                Corrugation(k, m, new Vector3(0f, 0f, s * (hz + 0.003f)), Vector3.right, hx, h * 0.86f, 0.055f, 0.004f);
                Corrugation(k, m, new Vector3(s * (hx + 0.003f), 0f, 0f), Vector3.forward, hz, h * 0.86f, 0.055f, 0.004f);
            }
            // the tape: along the lid's seam and down both ends, 1 mm proud (the lid stays the seat)
            var (tv, tt) = k.Of(m.tape); const float tw = 0.032f, pr = 0.0035f;
            Q(tv, tt, new Vector3(-hx, h + 0.001f, tw), new Vector3(hx, h + 0.001f, tw), new Vector3(hx, h + 0.001f, -tw), new Vector3(-hx, h + 0.001f, -tw));
            foreach (var s in new[] { -1f, 1f }) Q(tv, tt, new Vector3(s * (hx + 0.009f + pr), h * 0.62f, -tw), new Vector3(s * (hx + 0.009f + pr), h, -tw), new Vector3(s * (hx + 0.009f + pr), h, tw), new Vector3(s * (hx + 0.009f + pr), h * 0.62f, tw));
            // the printed stamp: lettering and a paw, on the two long sides
            var (lv, lt) = k.Of(m.cardDark); float lh = Mathf.Min(0.05f, h * 0.2f), lw = LettersWidth(stamp, lh);
            foreach (var s in new[] { -1f, 1f })
            {
                var right = s < 0f ? Vector3.right : Vector3.left; var fc = new Vector3(0f, h * 0.36f, s * (hz + 0.014f));
                HandLetters(lv, lt, stamp, fc - right * (lw * 0.5f + 0.05f), right, Vector3.up, lh, 0.0045f, seed);
                var pc = fc + right * (lw * 0.5f + 0.02f) + Vector3.up * lh * 0.35f;
                Ellipsoid(lv, lt, pc, new Vector3(lh * 0.34f, lh * 0.28f, 0.003f), 3, 8);
                for (int i = 0; i < 4; i++) Ellipsoid(lv, lt, pc + right * ((i - 1.5f) * lh * 0.24f) + Vector3.up * (lh * (i == 0 || i == 3 ? 0.36f : 0.5f)), new Vector3(lh * 0.1f, lh * 0.13f, 0.003f), 3, 6);
            }
            k.Save(name, root, false);
            return root;
        }

        // ---------------------------------------------------------------------------------------- item 8: the gate
        /// <summary>The sliding gate. Why the old one hit everybody: a 7.8 m leaf hinged at x -3.9 swung 100 degrees - its sweep is a
        /// quarter circle 7.8 m deep right over the marks where the waiting cat (2.4 m), 7 (5.4 m) and Panther (5 m) stood. This one is
        /// a panel on wheels on a track behind the posts; it rolls into a sleeve behind the wall. Its root moves along +x only.</summary>
        static Transform SlidingGate(CtMats m, Transform parent)
        {
            var o = C.GateAt + new Vector3(0f, 0f, C.GateTrack);
            var gate = new GameObject("GateLeaf").transform; gate.SetParent(parent, false); gate.position = o;
            float W = C.GateW, H = C.GateH, hw = W * 0.5f; const float y0 = 0.13f, th = 0.10f;
            var k = new AK();
            // the panel: corrugated sheets between a light card frame, taped seams, cat-height peep windows (real openings)
            float bottom = y0, top = y0 + H; int bays = 4; float bw = (W - 0.16f) / bays;
            { var (v, t) = k.Of(m.cardLight);
              Sheet(v, t, new Vector3(0f, bottom + 0.06f, 0f), new Vector3(W, 0.12f, th + 0.03f), 0f); Sheet(v, t, new Vector3(0f, top - 0.06f, 0f), new Vector3(W, 0.12f, th + 0.03f), 0f);
              for (int i = 0; i <= bays; i++) Sheet(v, t, new Vector3(-hw + 0.08f + i * bw, (bottom + top) * 0.5f, 0f), new Vector3(0.12f, H - 0.24f, th + 0.02f), 0f); }
            for (int i = 0; i < bays; i++)
            {
                float cx = -hw + 0.08f + (i + 0.5f) * bw, pw = bw - 0.12f, py0 = bottom + 0.12f, py1 = top - 0.12f, wy0 = 0.42f, wy1 = 0.80f, ww = 0.62f;
                var (v, t) = k.Of(i % 2 == 0 ? m.card : m.cardDark);
                Sheet(v, t, new Vector3(cx, (py0 + wy0) * 0.5f, 0f), new Vector3(pw, wy0 - py0, th * 0.7f), 0f);
                Sheet(v, t, new Vector3(cx, (wy1 + py1) * 0.5f, 0f), new Vector3(pw, py1 - wy1, th * 0.7f), 0f);
                foreach (var s in new[] { -1f, 1f }) Sheet(v, t, new Vector3(cx + s * (pw * 0.25f + ww * 0.25f), (wy0 + wy1) * 0.5f, 0f), new Vector3((pw - ww) * 0.5f, wy1 - wy0, th * 0.7f), 0f);
                foreach (var s in new[] { -1f, 1f })
                {
                    var (rv, rt) = k.Of(i % 2 == 0 ? m.cardDark : m.card);
                    for (float x = -pw * 0.5f + 0.07f; x < pw * 0.5f; x += 0.12f) Sweep(rv, rt, new[] { new Vector3(cx + x, wy1 + 0.05f, s * (th * 0.35f + 0.006f)), new Vector3(cx + x, py1 - 0.02f, s * (th * 0.35f + 0.006f)) }, 0.012f, false, 4);
                    var (tv, tt) = k.Of(m.tape); float tz = s * (th * 0.5f + 0.022f), tx = cx + pw * 0.5f + 0.06f;
                    if (i < bays - 1) Q(tv, tt, new Vector3(tx - 0.09f, py0, tz), new Vector3(tx - 0.09f, py0 + 0.26f, tz), new Vector3(tx + 0.09f, py0 + 0.30f, tz), new Vector3(tx + 0.09f, py0 + 0.04f, tz));
                }
            }
            // the hand-lettered sign, taped on at a slant (the side everyone waits on)
            {
                var (sv, st) = k.Of(m.paper); var sc = new Vector3(0f, 1.32f, -(th * 0.5f + 0.045f)); var q = Quaternion.Euler(0f, 0f, -2.5f);
                const string txt = "PLEASE WAIT"; float lh = 0.2f, lw = LettersWidth(txt, lh); var hs = new Vector2(lw * 0.5f + 0.16f, 0.21f);
                Vector3 S(float x, float y, float z = 0f) => sc + q * new Vector3(x, y, z);
                Q(sv, st, S(-hs.x, -hs.y), S(-hs.x, hs.y), S(hs.x, hs.y), S(hs.x, -hs.y));
                var (lv, lt) = k.Of(m.cardDark); HandLetters(lv, lt, txt, S(-lw * 0.5f, -lh * 0.5f, -0.012f), q * Vector3.right, q * Vector3.up, lh, 0.013f, 46);
                var (tv, tt) = k.Of(m.tape);
                foreach (var s in new[] { -1f, 1f }) Q(tv, tt, S(s * hs.x - 0.11f, hs.y - 0.06f, -0.006f), S(s * hs.x - 0.11f, hs.y + 0.05f, -0.006f), S(s * hs.x + 0.11f, hs.y + 0.05f, -0.006f), S(s * hs.x + 0.11f, hs.y - 0.06f, -0.006f));
            }
            k.Save("GateLeaf", gate, false);
            // the little wheels (they turn as it rolls: CattalusDirector.GateTo)
            for (int i = 0; i < 4; i++)
            {
                var wh = new GameObject("GateWheel" + i).transform; wh.SetParent(gate, false); wh.localPosition = new Vector3(Mathf.Lerp(-hw + 0.5f, hw - 0.5f, i / 3f), 0.10f, 0f);
                var wk = new AK(); var (wv, wt) = wk.Of(m.cardDark); const int n = 18; const float wr = 0.085f;
                var ring = new List<Vector3>(); for (int s = 0; s <= n; s++) { float a = s * Mathf.PI * 2f / n; ring.Add(new Vector3(Mathf.Cos(a) * wr, Mathf.Sin(a) * wr, 0f)); }
                Sweep(wv, wt, ring, 0.016f, false, 6);
                var (hv, ht) = wk.Of(m.cardLight); for (int s = 0; s < 3; s++) { float a = s * Mathf.PI / 3f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (wr - 0.01f); Sweep(hv, ht, new[] { -d, d }, 0.011f, false, 4); }
                Ellipsoid(hv, ht, Vector3.zero, new Vector3(0.026f, 0.026f, 0.045f), 4, 8);
                wk.Save("GateWheel" + i, wh, true);
            }
            // what stays: the track, the end stop and the sleeve behind the wall the panel rolls into
            var fk = new AK();
            { var (v, t) = fk.Of(m.metal); Sweep(v, t, new[] { o + new Vector3(-hw - 0.1f, 0.005f, 0f), o + new Vector3(hw + C.GateSlide + 0.1f, 0.005f, 0f) }, 0.014f, false, 6); }
            { var (v, t) = fk.Of(m.cardDark); Sheet(v, t, o + new Vector3(-hw - 0.2f, 0.5f, 0f), new Vector3(0.14f, 1.0f, 0.34f), 0f); }
            float sx0 = hw + 1.0f, sx1 = hw + C.GateSlide + 0.35f, sl = sx1 - sx0, scx = (sx0 + sx1) * 0.5f, sh = top + 0.18f;
            foreach (var s in new[] { -1f, 1f })
            {
                var (v, t) = fk.Of(s < 0f ? m.card : m.cardLight); var pc = o + new Vector3(scx, 0f, s * 0.24f);
                Sheet(v, t, pc + Vector3.up * sh * 0.5f, new Vector3(sl, sh, 0.10f), 0f);
                Corrugation(fk, m, pc + Vector3.forward * s * 0.058f, Vector3.right, sl * 0.5f, sh, 0.42f, 0.02f);
            }
            { var (v, t) = fk.Of(m.cardLight); Sheet(v, t, o + new Vector3(scx, sh + 0.04f, 0f), new Vector3(sl + 0.1f, 0.08f, 0.66f), 0f); Sheet(v, t, o + new Vector3(sx1 - 0.03f, sh * 0.5f, 0f), new Vector3(0.06f, sh, 0.36f), 0f); }
            { var (v, t) = fk.Of(m.tape); foreach (var fx in new[] { 0.2f, 0.5f, 0.8f }) { float x = Mathf.Lerp(sx0, sx1, fx); Q(v, t, o + new Vector3(x - 0.1f, sh + 0.087f, 0.33f), o + new Vector3(x + 0.1f, sh + 0.087f, 0.33f), o + new Vector3(x + 0.1f, sh + 0.087f, -0.33f), o + new Vector3(x - 0.1f, sh + 0.087f, -0.33f)); } }
            fk.Save("GateTrackAndSleeve", parent, false);
            // the ground either side of the gate (the wall and the sleeve stood 22 cm over the city's base ground)
            foreach (var sg in new[] { -1f, 1f }) MGround("Ground_GateVerge" + (sg < 0f ? "W" : "E"), new Vector3(sg < 0f ? -24f : 4.01f, -0.4f, 24.61f), new Vector3(sg < 0f ? -4.01f : 24f, 0f, 27.99f), m.ground, parent);
            return gate;
        }

        // ---------------------------------------------------------------------------------------- items 10 / 12: podium + box
        /// <summary>The podium, its own object (the resting checks name it): two upholstered steps, the upper one behind.</summary>
        static Transform BuildPodium(CtMats m, Transform parent)
        {
            var root = new GameObject("Podium").transform; root.SetParent(parent, false);
            var k = new AK(); Terrace(k, m, C.PodiumAt, 180f, C.PodiumW, C.PodiumD, 2); k.Save("Podium", root, false);
            return root;
        }
        /// <summary>The prize display's two stands, their own object (the trophy's plinth, the retreat's low platform).</summary>
        static Transform BuildPrizeStands(CtMats m, Transform parent)
        {
            var root = new GameObject("PrizeStands").transform; root.SetParent(parent, false);
            var k = new AK(); var (v, t) = k.Of(m.stone);
            Append(v, t, Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.9f, 0f), new Vector2(0.8f, 0.6f), new Vector2(0f, 0.6f) }, 0f, 360f, 20, null, C.TrophyAt));
            Append(v, t, Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.65f, 0f), new Vector2(1.6f, 0.2f), new Vector2(0f, 0.2f) }, 0f, 360f, 24, null, C.RetreatAt));
            k.Save("PrizeStands", root, false);
            return root;
        }

        /// <summary>The Deluxe Retreat (root at the middle of its underside, the entry on its +z side). Until QF46 it was a solid block
        /// with a door painted on - and the painted door faced away from the square, so "climbing in" meant walking out from inside
        /// the block and dropping back into it. Now: panels with a cut entry, a den with the little adjustable shelf and packing
        /// paper, and over it an open top: a nest of crumpled paper between folded-out flaps.</summary>
        static Transform BuildDeluxeRetreat(CtMats m, Transform parent, out Transform paper)
        {
            const float W = 1.3f, H = 0.95f, D = 1.0f, th = 0.03f, ew = 0.22f, ey = 0.27f, sill = 0.05f, deck = 0.61f;
            var root = new GameObject("DeluxeRetreat").transform; root.SetParent(parent, false);
            var k = new AK(); float hx = W * 0.5f, hz = D * 0.5f, zi = hz - th;
            {
                var (v, t) = k.Of(m.card);
                Sheet(v, t, new Vector3(0f, th * 0.5f, 0f), new Vector3(W, th, D), 0f);
                Sheet(v, t, new Vector3(0f, (H + th) * 0.5f, -hz + th * 0.5f), new Vector3(W, H - th, th), 0f);
                foreach (var s in new[] { -1f, 1f }) Sheet(v, t, new Vector3(s * (hx - th * 0.5f), (H + th) * 0.5f, 0f), new Vector3(th, H - th, D - th * 2f), 0f);
                // the front, with the entry really cut out: a piece each side, the sill, and the piece over the arch
                foreach (var s in new[] { -1f, 1f }) Sheet(v, t, new Vector3(s * (ew + hx) * 0.5f, (H + th) * 0.5f, hz - th * 0.5f), new Vector3(hx - ew, H - th, th), 0f);
                Sheet(v, t, new Vector3(0f, (sill + th) * 0.5f, hz - th * 0.5f), new Vector3(ew * 2f, sill - th, th), 0f);
                const int n = 14; var arch = new List<Vector3>();
                for (int i = 0; i <= n; i++) { float a = Mathf.PI * (1f - i / (float)n); arch.Add(new Vector3(Mathf.Cos(a) * ew, ey + Mathf.Sin(a) * ew, 0f)); }
                for (int i = 0; i < n; i++)
                {
                    var a = arch[i]; var b = arch[i + 1]; Vector3 Z(Vector3 p, float z) => new Vector3(p.x, p.y, z); Vector3 T(Vector3 p, float z) => new Vector3(p.x, H, z);
                    Q(v, t, Z(a, hz), T(a, hz), T(b, hz), Z(b, hz)); Q(v, t, Z(a, zi), T(a, zi), T(b, zi), Z(b, zi));
                    Q(v, t, Z(a, zi), Z(b, zi), Z(b, hz), Z(a, hz)); Q(v, t, T(a, zi), T(b, zi), T(b, hz), T(a, hz));
                }
                // the floor of the nest, and the little shelf (on pegs in two rows of holes: adjustable)
                Sheet(v, t, new Vector3(0f, deck - 0.0125f, 0f), new Vector3(W - th * 2f - 0.004f, 0.025f, D - th * 2f - 0.004f), 0f);
            }
            {
                var (v, t) = k.Of(m.cardLight); Sheet(v, t, new Vector3(0f, 0.29f, -hz + th + 0.16f), new Vector3(W - th * 2f - 0.01f, 0.026f, 0.32f), 0f);
                // a pale trim round the entry
                var trim = new List<Vector3> { new Vector3(-ew, sill, hz + 0.006f) }; for (int i = 0; i <= 14; i++) { float a = Mathf.PI * (1f - i / 14f); trim.Add(new Vector3(Mathf.Cos(a) * ew, ey + Mathf.Sin(a) * ew, hz + 0.006f)); } trim.Add(new Vector3(ew, sill, hz + 0.006f));
                Sweep(v, t, trim, 0.012f, false, 5);
            }
            { var (v, t) = k.Of(m.metal); foreach (var s in new[] { -1f, 1f }) foreach (var z in new[] { -hz + th + 0.05f, -hz + th + 0.27f }) Sweep(v, t, new[] { new Vector3(s * (hx - th), 0.27f, z), new Vector3(s * (hx - th - 0.06f), 0.27f, z) }, 0.009f, false, 6); }
            { var (v, t) = k.Of(m.cardDark); foreach (var s in new[] { -1f, 1f }) for (float y = 0.10f; y < 0.48f; y += 0.085f) foreach (var z in new[] { -hz + th + 0.05f, -hz + th + 0.27f }) Ellipsoid(v, t, new Vector3(s * (hx - th - 0.002f), y, z), new Vector3(0.003f, 0.011f, 0.011f), 3, 8); }
            // premium corrugation on the sides and the back; tape at the corners
            Corrugation(k, m, new Vector3(0f, 0f, -hz - 0.006f), Vector3.right, hx, H, 0.075f, 0.006f);
            foreach (var s in new[] { -1f, 1f }) Corrugation(k, m, new Vector3(s * (hx + 0.006f), 0f, 0f), Vector3.forward, hz, H, 0.075f, 0.006f);
            { var (v, t) = k.Of(m.tape); foreach (var s in new[] { -1f, 1f }) Q(v, t, new Vector3(s * (hx - 0.005f), 0.62f, hz + 0.008f), new Vector3(s * (hx - 0.005f), 0.74f, hz + 0.008f), new Vector3(s * (hx - 0.16f), 0.74f, hz + 0.008f), new Vector3(s * (hx - 0.16f), 0.62f, hz + 0.008f)); }
            // the flaps: the front one folded right down (the way in), the sides out, the back one up behind her with the name on it
            {
                var (v, t) = k.Of(m.card);
                void Flap(Vector3 a, Vector3 b, Vector3 outDir, float len, float deg) { var e = outDir * Mathf.Sin(deg * Mathf.Deg2Rad) * len + Vector3.up * Mathf.Cos(deg * Mathf.Deg2Rad) * len; Q(v, t, a, b, b + e, a + e); }
                Flap(new Vector3(-hx * 0.96f, H, hz), new Vector3(hx * 0.96f, H, hz), Vector3.forward, 0.22f, 168f);
                foreach (var s in new[] { -1f, 1f }) Flap(new Vector3(s * hx, H, -hz * 0.94f), new Vector3(s * hx, H, hz * 0.94f), Vector3.right * s, 0.34f, 104f);      // hanging a little: never between her face and 7
                const float bl = 0.38f, bd = 8f; Flap(new Vector3(hx * 0.96f, H, -hz), new Vector3(-hx * 0.96f, H, -hz), Vector3.back, bl, bd);
                var up = new Vector3(0f, Mathf.Cos(bd * Mathf.Deg2Rad), -Mathf.Sin(bd * Mathf.Deg2Rad)); var (lv, lt) = k.Of(m.cardDark);
                const string txt = "DELUXE"; float lh = 0.16f, lw = LettersWidth(txt, lh);
                // read from the front (+z side): its right is -x
                HandLetters(lv, lt, txt, new Vector3(lw * 0.5f, H, -hz) + up * 0.12f + Vector3.forward * 0.014f, Vector3.left, up, lh, 0.011f, 7);
            }
            foreach (var g in k.Save("Retreat", root, false)) g.transform.localPosition = Vector3.zero;
            // the packing paper: in the den, a sheet spilling out beside the entry, and the nest up top (deep at the edges, a hollow
            // in the middle: what she settles into)
            paper = new GameObject("Paper").transform; paper.SetParent(root, false);
            {
                var pv = new List<Vector3>(); var pt = new List<int>();
                CrumpledSheet(pv, pt, new Vector3(0f, 0f, 0f), hx - 0.07f, hz - 0.07f, 12, 9, (u, w) => th + 0.015f, 0.07f, 5);
                CrumpledSheet(pv, pt, new Vector3(0.38f, 0f, hz + 0.17f), 0.20f, 0.13f, 5, 4, (u, w) => 0.008f, 0.055f, 6);
                MeshObject("PaperCrinkle", SaveMesh(Finish(pv, pt), "Cat_PaperCrinkle"), m.paper, paper, true);
                // the nest: a hollow just wide enough for her (she sits on its floor, deck), the paper round it up to the rim. It is pressed flat
                // (NestFlat) until she lands, then it is fluffed up round her: only her head shows (checked in Blender with her
                // drawn mesh: Docs/Previews/qf46/duchess_in_the_box_blender_check.png)
                var nv = new List<Vector3>(); var nt = new List<int>(); float nx = hx - 0.045f, nz = hz - 0.045f;
                CrumpledSheet(nv, nt, Vector3.zero, nx, nz, 30, 23, (u, w) =>
                {
                    float q = Mathf.Sqrt(u * u * nx * nx + w * w * nz * nz), k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.07f, 0.135f, q)), hump = 0.035f * Mathf.Exp(-Mathf.Pow((q - 0.18f) / 0.07f, 2f));
                    return 0.01f + (H - 0.05f - deck - 0.01f + hump) * k;
                }, 0.035f, 8);
                // heights from the nest's floor: pressed flat = scaled down onto it (never through it into the den)
                var nest = new GameObject("NestPaper").transform; nest.SetParent(paper, false); nest.localPosition = Vector3.up * deck; nest.localScale = new Vector3(1f, C.NestFlat, 1f);
                MeshObject("PaperNest", SaveMesh(Finish(nv, nt), "Cat_PaperNest"), m.paper, nest, true);
            }
            // a soft light in the den, so the shelf reads through the entry
            var lamp = PointLight("RetreatLight", root.position, 0.8f, 0.28f, root); lamp.transform.localPosition = new Vector3(0f, 0.45f, 0.10f);
            // what people look at
            foreach (var (n, p) in new[] { ("EntryPoint", new Vector3(0f, 0.30f, hz)), ("ShelfPoint", new Vector3(0f, 0.31f, -0.2f)), ("PaperPoint", new Vector3(0.36f, 0.03f, hz + 0.15f)), ("NestPoint", new Vector3(0f, deck, 0f)), ("RimPoint", new Vector3(0f, H, 0f)), ("BoxPoint", new Vector3(0f, 0.55f, 0f)) })
            { var e = new GameObject(n).transform; e.SetParent(root, false); e.localPosition = p; }
            return root;
        }

        // ---------------------------------------------------------------------------------------- item 12: the quiet corner
        /// <summary>The quiet corner: three round planters (the trophy stands on the first one's rim) and, round them, a screen of tall
        /// cat grass in long cardboard planters on the crowd's side (north and east). The way in is from the south, out to the west.</summary>
        static Transform BuildQuietCorner(CtMats m, Transform parent)
        {
            var q0 = C.QuietCorner; var root = new GameObject("QuietPlanters").transform; root.SetParent(parent, false);
            var k = new AK();
            { var (v, t) = k.Of(m.cardLight); foreach (var p in new[] { q0 + new Vector3(0.9f, 0f, 1.2f), q0 + new Vector3(-2.4f, 0f, 1.6f), q0 + new Vector3(2.8f, 0f, -1.4f) }) Append(v, t, Lathe(new[] { new Vector2(0f, 0f), new Vector2(1.1f, 0f), new Vector2(1.2f, 0.62f), new Vector2(0f, 0.62f) }, 0f, 360f, 18, null, p)); }
            k.Save("QuietPlanters", root, true);
            var sk = new AK(); var (gv, gt) = sk.Of(m.leaf); var rnd = new System.Random(146);
            float R() => (float)rnd.NextDouble();
            // a blade: two bent, tapering segments (both sides drawn)
            void Blade(Vector3 p, float h, float w, float lean)
            {
                float a = R() * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var s = new Vector3(-d.z, 0f, d.x) * w * 0.5f;
                var p1 = p + Vector3.up * h * 0.62f + d * lean * 0.35f; var p2 = p + Vector3.up * h + d * lean;
                Q(gv, gt, p - s, p + s, p1 + s * 0.8f, p1 - s * 0.8f); Q(gv, gt, p1 - s * 0.8f, p1 + s * 0.8f, p2 + s * 0.12f, p2 - s * 0.12f);
            }
            void Hedge(Vector3 a, Vector3 b, int seed)
            {
                var d = b - a; float len = d.magnitude; d /= len; float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg; int boxes = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f)); float bl = len / boxes;
                for (int i = 0; i < boxes; i++)
                {
                    var c = a + d * (bl * (i + 0.5f)); var (v, t) = sk.Of((i + seed) % 2 == 0 ? m.card : m.cardLight);
                    Sheet(v, t, c + Vector3.up * 0.36f, new Vector3(bl - 0.05f, 0.72f, 0.8f), yaw);
                    var n = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    foreach (var s in new[] { -1f, 1f }) Corrugation(sk, m, c + n * s * 0.408f, d, bl * 0.5f - 0.04f, 0.72f, 0.16f, 0.012f);
                    var (tv, tt) = sk.Of(m.tape); foreach (var s in new[] { -1f, 1f }) { var tc = c + n * s * 0.424f; Q(tv, tt, tc - d * 0.07f + Vector3.up * 0.3f, tc - d * 0.07f + Vector3.up * 0.70f, tc + d * 0.07f + Vector3.up * 0.70f, tc + d * 0.07f + Vector3.up * 0.3f); }
                    for (int j = 0; j < 95; j++) { var bp = c + d * ((R() - 0.5f) * (bl - 0.15f)) + n * ((R() - 0.5f) * 0.62f) + Vector3.up * 0.70f; Blade(bp, 1.15f + R() * 0.65f, 0.055f + R() * 0.035f, 0.12f + R() * 0.3f); }
                }
            }
            Hedge(q0 + new Vector3(-2.6f, 0f, 3.5f), q0 + new Vector3(4.2f, 0f, 3.5f), 0);
            Hedge(q0 + new Vector3(4.9f, 0f, 3.2f), q0 + new Vector3(4.9f, 0f, -2.4f), 1);
            // the other two round planters: low tufts of the same grass
            foreach (var p in new[] { q0 + new Vector3(-2.4f, 0.6f, 1.6f), q0 + new Vector3(2.8f, 0.6f, -1.4f) })
                for (int j = 0; j < 110; j++) { float a = R() * Mathf.PI * 2f, r = Mathf.Sqrt(R()) * 1.0f; Blade(p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 0.45f + R() * 0.6f, 0.045f + R() * 0.03f, 0.1f + R() * 0.25f); }
            sk.Save("QuietScreen", parent, false);
            return root;
        }
    }
}
