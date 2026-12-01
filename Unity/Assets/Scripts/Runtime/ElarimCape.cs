using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF43 (8): the Elarim's cape - attached at the shoulders and flowing. Dan: "they hang below the shoulders and are very rigid".
    /// QF10-QF13's cape hung on two (then four) bones of its own and was swung like a board to clear the legs. Now, at load, the
    /// cape part of the skinned mesh (the vertices weighted to the CapeA / CapeB / CapeA2 / CapeB2 bones of cleanup_r11.py) is
    /// replaced (QF48 5) by a clean cape on a cloth grid of its own - Rows x Cols points (top edge to hem, left to right). Why the lifts
    /// of QF42 / QF43 never held: when the cape was cut off the model (Round 13, cleanup_r11.py split_cape) its top 45 cm, fused to the
    /// upper back, STAYED WITH THE BODY ("a yoke"), in the body's own pale armour, with a ragged lower edge 12 cm out from the back. The
    /// separate cape began under that edge, so wherever it was lifted it went in under the yoke and still showed only below it.
    ///  - the attachment: the cape is fastened across the TOPS of the shoulders and behind the collar. QF43 lined its single
    ///    highest point up with the shoulder JOINT, and its own check printed "0.09 m below the shoulders" on every sample with nothing
    ///    failing on it. Now, per model, at load: the body's own surface is measured (the yoke included) and the cape is laid on it,
    ///    from the tops of the shoulders and behind the collar down past the yoke, outside everything under it; the first PinRows
    ///    rows are points over the body's SKIN, moved every frame by that point's own bone weights - they cannot drop. "CAPE PIN";
    ///  - the flow: the rows below are a verlet cloth (gravity, damping, distance links down / across / two rows down for a soft
    ///    stiffness), with the body's own motion, a little breeze, swaying with walking, turning and gestures and settling when
    ///    they stand;
    ///  - never through the body or the legs: every point is pushed out of capsules round the torso (hips -> chest), the thighs,
    ///    shins and feet, and kept above the ground (the hem may rest on it when kneeling).
    /// Each grid point is a bone (bilinear weights, up to four per vertex); its rotation follows the body (the chest's turn) and
    /// the cloth's bend, so the cape's thickness turns with him. Check runs read <see cref="WorstDepth"/> (deepest body / leg
    /// contact after the solve), <see cref="TopBelowShoulder"/> (the top edge's height under the shoulder line) and
    /// <see cref="MaxAngle"/> (the hem's swing from hanging straight down, degrees).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ElarimCape : MonoBehaviour
    {
        public const int Rows = 10, Cols = 13, PinRows = 4;
        public float Margin = 0.03f;
        public float Damping = 0.06f;           // per-frame velocity loss (60 fps reference)
        public float Breeze = 0.35f;            // m/s^2 of slow gusting wind
        class P { public Transform Bone; public Vector3 Rest, Pos, Prev; public Vector3 BindPos; public int R, C; }
        readonly P[] _p = new P[Rows * Cols];
        Animator _anim; SkinnedMeshRenderer _smr; Transform _chest, _hips, _neck;
        // each pin = a point of the body's skin: its bones, weights, its place in each of them, and the cape's small step off the skin
        class Pin { public Transform[] B = new Transform[4]; public float[] W = new float[4]; public Vector3[] L = new Vector3[4]; public Vector3 Off; public int Vertex; }
        readonly Pin[] _pin = new Pin[PinRows * Cols]; int[] _bodyVerts;
        Vector3 PinAt(int c, Quaternion chestRot) { var q = _pin[c]; var v = Vector3.zero; for (int i = 0; i < 4; i++) if (q.W[i] > 0f) v += q.B[i].TransformPoint(q.L[i]) * q.W[i]; return v + chestRot * q.Off; }
        readonly List<int>[] _edge = new List<int>[Cols]; float _shoulderR; Transform _lClav, _rClav, _lUp, _rUp;
        Quaternion _chestBindRot; float _s = 1f;
        float[,] _restDown, _restAcross;                 // link rest lengths
        bool _ready;
        public bool Ready => _ready;
        public float WorstDepth { get; private set; }
        public float MaxAngle { get; private set; }
        public float TopBelowShoulder { get; private set; }
        public float RefTopBelowShoulder => 0f;
        public float HemAboveGround { get; private set; }
        public float RefHemAboveGround { get; private set; }
        public float SeatShift { get; private set; }

        void Start()
        {
            _anim = GetComponentInChildren<Animator>();
            _smr = GetComponentInChildren<SkinnedMeshRenderer>();
            if (_smr == null || _smr.sharedMesh == null || _anim == null || !_anim.isHuman) { Debug.Log("[Seven] ElarimCape: no skinned humanoid on " + name); return; }
            var src = _smr.sharedMesh;
            if (!src.isReadable) { Debug.LogWarning($"[Seven] {name}: cape mesh NOT readable (Read/Write must be on) - the cape stays as modelled"); return; }
            var bones = _smr.bones; var bp = src.bindposes;
            _chest = _anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? _anim.GetBoneTransform(HumanBodyBones.Chest);
            _hips = _anim.GetBoneTransform(HumanBodyBones.Hips); _neck = _anim.GetBoneTransform(HumanBodyBones.Neck);
            int chestI = System.Array.IndexOf(bones, _chest);
            if (_chest == null || chestI < 0) { Debug.Log("[Seven] ElarimCape: no chest bone in the skin on " + name); return; }
            var capeIdx = new HashSet<int>();
            for (int b = 0; b < bones.Length; b++) if (bones[b] != null && (bones[b].name.EndsWith("CapeA") || bones[b].name.EndsWith("CapeB") || bones[b].name.EndsWith("CapeA2") || bones[b].name.EndsWith("CapeB2"))) capeIdx.Add(b);
            if (capeIdx.Count == 0) { Debug.Log("[Seven] ElarimCape: no cape bones on " + name + " (old export?)"); return; }
            var verts = src.vertices; var w = src.boneWeights;
            // bind space -> world at bind: the renderer's transform (the skin's mesh space)
            var M0 = _smr.transform.localToWorldMatrix;
            var chestBind = M0 * bp[chestI].inverse;
            _chestBindRot = chestBind.rotation;
            Vector3 BoneBindPos(HumanBodyBones hb) { var t = _anim.GetBoneTransform(hb); int i = t != null ? System.Array.IndexOf(bones, t) : -1; return i >= 0 ? (M0 * bp[i].inverse).MultiplyPoint3x4(Vector3.zero) : Vector3.zero; }
            var lArm = BoneBindPos(HumanBodyBones.LeftUpperArm); var rArm = BoneBindPos(HumanBodyBones.RightUpperArm);
            float shoulderY = (lArm.y + rArm.y) * 0.5f;
            var side = (rArm - lArm); side.y = 0f; side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            // the cape's vertices (mostly weighted to a cape bone) in bind world
            var cape = new List<int>(); var cw = new List<Vector3>();
            for (int i = 0; i < verts.Length; i++)
            {
                var bw = w[i]; float k = 0f;
                if (capeIdx.Contains(bw.boneIndex0)) k += bw.weight0; if (capeIdx.Contains(bw.boneIndex1)) k += bw.weight1;
                if (capeIdx.Contains(bw.boneIndex2)) k += bw.weight2; if (capeIdx.Contains(bw.boneIndex3)) k += bw.weight3;
                if (k < 0.5f) continue;
                cape.Add(i); cw.Add(M0.MultiplyPoint3x4(verts[i]));
            }
            if (cape.Count < 20) { Debug.Log($"[Seven] ElarimCape: only {cape.Count} cape vertices on {name}"); return; }
            float top = -1e9f, hem = 1e9f; var mid = Vector3.zero;
            foreach (var p in cw) { top = Mathf.Max(top, p.y); hem = Mathf.Min(hem, p.y); mid += p; }
            mid /= cw.Count;
            _s = Mathf.Max(1e-3f, transform.lossyScale.y);
            // ---- QF48 (5): the old cape's part of the mesh (its own submesh, torn where it was cut off) is left out; a clean one is made
            // over the body's own shoulders, collar and back - the piece of the old cape still on the upper back (the "yoke") included
            int capeSub = 0, most = -1; var capeSet = new HashSet<int>(cape);
            for (int m0 = 0; m0 < src.subMeshCount; m0++) { int n = 0; foreach (var i in src.GetTriangles(m0)) if (capeSet.Contains(i)) n++; if (n > most) { most = n; capeSub = m0; } }
            if (src.subMeshCount < 2) { Debug.LogWarning($"[Seven] {name} cape (QF48 5): the cape has no submesh of its own - it stays as modelled"); return; }
            var bodySet = new HashSet<int>(); for (int m0 = 0; m0 < src.subMeshCount; m0++) if (m0 != capeSub) foreach (var i in src.GetTriangles(m0)) bodySet.Add(i);
            var body = new List<Vector3>(); var bodyI = new List<int>(); foreach (var i in bodySet) { body.Add(M0.MultiplyPoint3x4(verts[i])); bodyI.Add(i); }
            float sc = _s; var neckP = BoneBindPos(HumanBodyBones.Neck); var chestP = chestBind.MultiplyPoint3x4(Vector3.zero);
            var backDir = -Vector3.Cross(side, Vector3.up); if (Vector3.Dot(mid - chestP, backDir) < 0f) backDir = -backDir;
            var centre = (lArm + rArm) * 0.5f; float half = Mathf.Abs(Vector3.Dot(rArm - lArm, side)) * 0.5f;
            float Lat(Vector3 q) => Vector3.Dot(q - centre, side); float Back(Vector3 q) => Vector3.Dot(q - centre, backDir);
            Vector3 World(float lat, float back, float y) { var q = centre + side * lat + backDir * back; q.y = y; return q; }
            // how far back the body reaches at each place across and up, and the top of the shoulders across
            const int Gx = 48, Gy = 60; const float None = -1e9f; float gw = half * 2.1f, gyTop = neckP.y + 0.02f * sc, gyH = 1.1f * sc, gy0 = gyTop - gyH;
            var far = new float[Gx, Gy]; var crestY = new float[Gx]; var crestB = new float[Gx];
            for (int x = 0; x < Gx; x++) { crestY[x] = None; for (int y = 0; y < Gy; y++) far[x, y] = None; }
            foreach (var q in body)
            {
                float lt = Lat(q), bk = Back(q); if (Mathf.Abs(bk) > 0.5f * sc) continue; int x = Mathf.FloorToInt((lt / gw + 1f) * 0.5f * Gx), y = Mathf.FloorToInt((q.y - gy0) / gyH * Gy);
                if (x < 0 || x >= Gx) continue;
                if (q.y < gyTop + 0.04f * sc && q.y > centre.y - 0.35f * sc && Mathf.Abs(bk) < 0.25f * sc && q.y > crestY[x]) { crestY[x] = q.y; crestB[x] = bk; }
                for (int ox = -1; ox <= 1; ox++) for (int oy = -1; oy <= 1; oy++) { int xx = x + ox, yy = y + oy; if (xx >= 0 && xx < Gx && yy >= 0 && yy < Gy) far[xx, yy] = Mathf.Max(far[xx, yy], bk); }
            }
            float Far(float lat, float y)
            {
                float fx = Mathf.Clamp((lat / gw + 1f) * 0.5f * Gx - 0.5f, 0f, Gx - 1.001f), fy = Mathf.Clamp((y - gy0) / gyH * Gy - 0.5f, 0f, Gy - 1.001f), s1 = 0f, w1 = 0f; int xi = Mathf.RoundToInt(fx), yi = Mathf.RoundToInt(fy);
                for (int ox = -1; ox <= 1; ox++) for (int oy = -1; oy <= 1; oy++) { int xx = xi + ox, yy = yi + oy; if (xx < 0 || xx >= Gx || yy < 0 || yy >= Gy || far[xx, yy] <= None) continue; float ww = 1.6f - Mathf.Abs(fx - xx) * 0.5f - Mathf.Abs(fy - yy) * 0.5f; if (ww > 0f) { s1 += far[xx, yy] * ww; w1 += ww; } }
                return w1 > 0f ? s1 / w1 : None;
            }
            // the yoke's lower edge: the biggest step in, going down the middle of the back
            float yokeY = centre.y - 0.26f * sc, step = 0.04f * sc;
            for (float y = centre.y - 0.1f * sc; y > centre.y - 0.45f * sc; y -= 0.02f * sc)
            {
                float a = 0f, b = 0f; int n = 0; foreach (var k in new[] { -0.5f, -0.25f, 0.25f, 0.5f }) { float fa = Far(k * half, y), fb = Far(k * half, y - 0.1f * sc); if (fa > None && fb > None) { a += fa; b += fb; n++; } }
                if (n > 0 && (a - b) / n > step) { step = (a - b) / n; yokeY = y - 0.05f * sc; }
            }
            yokeY -= 0.05f * sc; float hemY = hem + 0.1f * sc, off = 0.022f * sc;
            var arm = new HashSet<int>(); foreach (var hb in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }) { var t = _anim.GetBoneTransform(hb); if (t != null) for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].IsChildOf(t)) arm.Add(i); }
            float ArmOf0(BoneWeight q) => (arm.Contains(q.boneIndex0) ? q.weight0 : 0f) + (arm.Contains(q.boneIndex1) ? q.weight1 : 0f) + (arm.Contains(q.boneIndex2) ? q.weight2 : 0f) + (arm.Contains(q.boneIndex3) ? q.weight3 : 0f);
            // a column of the cape: from the top of the shoulder (behind the collar in the middle) back over it, down outside everything
            // under it, then straight down from where it stands out furthest
            const int Nu = 73, Nv = 64, Nup = 24; var sheet = new Vector3[Nu, Nv]; float wy = 0.36f;
            for (int iu = 0; iu < Nu; iu++)
            {
                float u = iu / (float)(Nu - 1), k = u * 2f - 1f, latTop = k * half * 1.38f, latYoke = k * half * 1.66f, latHem = k * half * 1.95f;
                int cx = Mathf.Clamp(Mathf.FloorToInt((latTop / gw + 1f) * 0.5f * Gx), 0, Gx - 1); float cy = 0f, cb = 0f, cn = 0f;
                for (int ox = -2; ox <= 2; ox++) { int xx = Mathf.Clamp(cx + ox, 0, Gx - 1); if (crestY[xx] > None) { cy += crestY[xx]; cb += crestB[xx]; cn += 1f; } }
                float y0 = cn > 0f ? cy / cn : centre.y + 0.1f * sc, b0 = cn > 0f ? cb / cn : 0f;
                float collar = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(latTop) / half - 0.42f) / 0.3f));      // the neck and its collar stand here: behind them
                float yc = neckP.y - 0.025f * sc, bc = Far(latTop, yc); if (bc > None) { y0 = Mathf.Lerp(y0, yc, collar); b0 = Mathf.Lerp(b0, bc, collar); }
                var path = new List<Vector3> { World(latTop, b0 + off * 0.4f, y0 + off * (1f - collar * 0.5f)) };
                float run = b0 + off * 0.4f;
                for (int j = 1; j <= 40; j++)
                {
                    float t = j / 40f, y = Mathf.Lerp(y0, yokeY, t), lt = Mathf.Lerp(latTop, latYoke, Mathf.SmoothStep(0f, 1f, t)); float f = Far(lt, y); if (f > None) run = Mathf.Max(run, f + off);
                    path.Add(World(lt, run, y + off * (1f - t)));
                }
                var len = new float[path.Count]; for (int j = 1; j < path.Count; j++) len[j] = len[j - 1] + (path[j] - path[j - 1]).magnitude;
                for (int iv = 0; iv < Nv; iv++)
                {
                    if (iv < Nup)
                    {
                        float want = len[len.Length - 1] * iv / (Nup - 1f); int j = 1; while (j < len.Length - 1 && len[j] < want) j++;
                        sheet[iu, iv] = Vector3.Lerp(path[j - 1], path[j], Mathf.InverseLerp(len[j - 1], len[j], want));
                    }
                    else
                    {
                        float t = (iv - Nup + 1f) / (Nv - Nup), y = Mathf.Lerp(yokeY, hemY, t);
                        sheet[iu, iv] = World(Mathf.Lerp(latYoke, latHem, t), Mathf.Max(run, Mathf.Lerp(run, 0.36f * sc, t)), y);
                    }
                }
            }
            // smooth across (the plates and folds of the armour must not print through), never inward
            for (int pass = 0; pass < 10; pass++)
            {
                var o = (Vector3[,])sheet.Clone();
                for (int iu = 1; iu < Nu - 1; iu++) for (int iv = 0; iv < Nv; iv++)
                    {
                        var avg = (o[iu - 1, iv] + o[iu + 1, iv]) * 0.25f + o[iu, iv] * 0.5f; if (iv > 0 && iv < Nv - 1) avg = avg * 0.6f + (o[iu, iv - 1] + o[iu, iv + 1]) * 0.2f;
                        var d = avg - o[iu, iv]; sheet[iu, iv] = o[iu, iv] + (iv == 0 ? Vector3.up * Mathf.Max(0f, d.y) * 0.5f : Vector3.zero) + backDir * Mathf.Max(0f, Vector3.Dot(d, backDir)) * (iv == 0 ? 0.3f : 1f);
                    }
            }
            // the top edge lies on the skin itself (1.2 cm off it, its whole length), the rows under it ease into it, outside the body
            {
                var norms = src.normals; var upper = new List<int>(); for (int k = 0; k < body.Count; k++) if (body[k].y > yokeY && ArmOf0(w[bodyI[k]]) < 0.6f) upper.Add(k);
                int Nearest(Vector3 q) { int b = -1; float bd = 1e9f; foreach (var k in upper) { float d = (body[k] - q).sqrMagnitude; if (d < bd) { bd = d; b = k; } } return b; }
                Vector3 N(int k) => M0.MultiplyVector(norms[bodyI[k]]).normalized;
                var edge = new Vector3[Nu]; for (int iu = 0; iu < Nu; iu++) edge[iu] = sheet[iu, 0];
                for (int it = 0; it < 4; it++)
                {
                    var o = (Vector3[])edge.Clone(); if (it > 0) for (int iu = 1; iu < Nu - 1; iu++) edge[iu] = o[iu] * 0.5f + (o[iu - 1] + o[iu + 1]) * 0.25f;
                    for (int iu = 0; iu < Nu; iu++) { int k = Nearest(edge[iu]); if (k < 0) continue; var d = edge[iu] - body[k]; var nk = N(k); var dir = Vector3.Dot(d, nk) > 0f ? (d.normalized + nk).normalized : nk; edge[iu] = body[k] + dir * 0.012f * sc; }
                }
                const int Ease = 9;
                for (int iu = 0; iu < Nu; iu++)
                {
                    var delta = edge[iu] - sheet[iu, 0]; sheet[iu, 0] = edge[iu];
                    for (int iv = 1; iv < Ease; iv++)
                    {
                        var q = sheet[iu, iv] + delta * Mathf.SmoothStep(1f, 0f, iv / (float)Ease); int k = Nearest(q);
                        if (k >= 0) { var nk = N(k); float sd = Vector3.Dot(q - body[k], nk), need = Mathf.Lerp(0.013f, 0.022f, iv / (float)Ease) * sc; if (sd < need && sd > -0.12f * sc) q += nk * (need - sd); }
                        sheet[iu, iv] = q;
                    }
                }
                // (the armour under it is uneven: the wrinkles that leaves are ironed out, the edge itself stays)
                for (int pass = 0; pass < 14; pass++)
                {
                    var o = (Vector3[,])sheet.Clone();
                    for (int iu = 0; iu < Nu; iu++) for (int iv = 1; iv < Ease + 4; iv++)
                        { int l = Mathf.Max(0, iu - 1), r = Mathf.Min(Nu - 1, iu + 1); sheet[iu, iv] = o[iu, iv] * 0.4f + (o[l, iv] + o[r, iv] + o[iu, iv - 1] + o[iu, iv + 1]) * 0.15f; }
                }
                for (int iu = 0; iu < Nu; iu++) for (int iv = 1; iv < Ease + 4; iv++)
                    {
                        // still outside the back where it is level: never deeper than the body reaches there
                        float f = Far(Lat(sheet[iu, iv]), sheet[iu, iv].y); if (f > None && iv >= Ease - 2) { float need = f + off * 0.6f - Back(sheet[iu, iv]); if (need > 0f && need < 0.08f * sc) sheet[iu, iv] += backDir * need * Mathf.Clamp01((iv - Ease + 3) / 4f); }
                    }
            }
            // the folds: none over the shoulders, deeper toward the hem
            float W01(int iv) => iv < Nup ? wy * iv / (Nup - 1f) : Mathf.Lerp(wy, 1f, (iv - Nup + 1f) / (Nv - Nup));
            var outer = new Vector3[Nu * Nv]; var normal = new Vector3[Nu * Nv];
            for (int iu = 0; iu < Nu; iu++) for (int iv = 0; iv < Nv; iv++)
                {
                    float u = iu / (float)(Nu - 1), depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((W01(iv) - 0.1f) / 0.75f));
                    float fold = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f * 9f + 0.5f * Mathf.Sin(u * 11f));
                    outer[iv * Nu + iu] = sheet[iu, iv] + backDir * fold * depth * 0.075f * sc;
                }
            for (int iu = 0; iu < Nu; iu++) for (int iv = 0; iv < Nv; iv++)
                {
                    var du = outer[iv * Nu + Mathf.Min(Nu - 1, iu + 1)] - outer[iv * Nu + Mathf.Max(0, iu - 1)]; var dv = outer[Mathf.Min(Nv - 1, iv + 1) * Nu + iu] - outer[Mathf.Max(0, iv - 1) * Nu + iu];
                    var nn = Vector3.Cross(du, dv).normalized; if (nn.sqrMagnitude < 0.5f) nn = backDir; if (Vector3.Dot(nn, backDir + Vector3.up * 0.4f) < 0f) nn = -nn; normal[iv * Nu + iu] = nn;
                }
            SeatShift = (outer[Nu / 2].y - top) / _s; top = outer[Nu / 2].y; hem = hemY; RefHemAboveGround = (hem - transform.position.y) / _s;
            // ---- the grid of points: the first rows lie on the body (pins), the rest is cloth
            var rowW = new float[Rows]; for (int r = 0; r < Rows; r++) rowW[r] = r < PinRows ? wy * r / (PinRows - 1f) : Mathf.Lerp(wy, 1f, (r - PinRows + 1f) / (Rows - PinRows));
            Vector3 SheetAt(float u, float ww)
            {
                float fu = Mathf.Clamp01(u) * (Nu - 1); int i0 = Mathf.Min(Nu - 2, (int)fu); int iv = 0; while (iv < Nv - 2 && W01(iv + 1) < ww) iv++;
                float tv = Mathf.InverseLerp(W01(iv), W01(iv + 1), ww); return Vector3.Lerp(Vector3.Lerp(outer[iv * Nu + i0], outer[iv * Nu + i0 + 1], fu - i0), Vector3.Lerp(outer[(iv + 1) * Nu + i0], outer[(iv + 1) * Nu + i0 + 1], fu - i0), tv);
            }
            float RowOf(float ww) { int r = 0; while (r < Rows - 2 && rowW[r + 1] < ww) r++; return r + Mathf.InverseLerp(rowW[r], rowW[r + 1], ww); }
            var newBones = new List<Transform>(bones); var newBind = new List<Matrix4x4>(bp);
            var gridRoot = new GameObject("CapeCloth").transform; gridRoot.SetParent(transform, false);
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int k = r * Cols + c; var rest = SheetAt(c / (float)(Cols - 1), rowW[r]);
                    var go = new GameObject($"Cloth_{r}_{c}").transform; go.SetParent(gridRoot, false);
                    go.SetPositionAndRotation(rest, _chestBindRot);
                    _p[k] = new P { Bone = go, Rest = rest, BindPos = rest, Pos = rest, Prev = rest, R = r, C = c };
                    newBones.Add(go);
                    newBind.Add(go.worldToLocalMatrix * M0);          // bind: mesh space -> the point's space at rest
                }
            // the pins: each lies over the nearest point of the body's skin that is not the arm (the arms swing), and moves with it
            float ArmOf(BoneWeight q) => ArmOf0(q);
            var trunk = new List<int>(); for (int k = 0; k < body.Count; k++) if (body[k].y > yokeY - 0.2f * sc && ArmOf(w[bodyI[k]]) < 0.4f) trunk.Add(k);
            var onEdge = new List<int>(); for (int k = 0; k < body.Count; k++) if (body[k].y > yokeY && ArmOf(w[bodyI[k]]) < 0.6f) onEdge.Add(k);      // the very skin the edge lies on
            for (int n = 0; n < _pin.Length; n++)
            {
                var rest = _p[n].Rest; int best = -1; float bd = 1e9f; foreach (var k in _p[n].R == 0 ? onEdge : trunk) { float d = (body[k] - rest).sqrMagnitude; if (d < bd) { bd = d; best = k; } }
                if (best < 0) { Debug.LogWarning($"[Seven] {name} cape (QF48 5): no body under the shoulders"); return; }
                int vi = bodyI[best]; var q = w[vi]; var pin = new Pin { Vertex = vi }; var vb = verts[vi];
                int[] bi = { q.boneIndex0, q.boneIndex1, q.boneIndex2, q.boneIndex3 }; float[] wi = { q.weight0, q.weight1, q.weight2, q.weight3 }; float sumW = 0f;
                for (int i = 0; i < 4; i++) { if (wi[i] <= 0f || bones[bi[i]] == null) continue; pin.B[i] = bones[bi[i]]; pin.W[i] = wi[i]; pin.L[i] = bp[bi[i]].MultiplyPoint3x4(vb); sumW += wi[i]; }
                for (int i = 0; i < 4; i++) pin.W[i] = sumW > 0f ? pin.W[i] / sumW : 0f;
                pin.Off = rest - M0.MultiplyPoint3x4(vb); _pin[n] = pin;
            }
            _bodyVerts = bodyI.ToArray();
            _lClav = _anim.GetBoneTransform(HumanBodyBones.LeftShoulder); _rClav = _anim.GetBoneTransform(HumanBodyBones.RightShoulder); _lUp = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); _rUp = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            // the shoulders' own thickness (the cloth below the yoke lies outside them)
            { var ds = new List<float>(); foreach (var q in body) { float dl = Vector3.Distance(q, lArm); if (dl < 0.3f * sc && Back(q) > 0f) ds.Add(dl); } ds.Sort(); _shoulderR = ds.Count > 10 ? Mathf.Min(ds[ds.Count / 2], 0.2f * sc) : 0.12f * sc; }
            // ---- the drawn cape: the outer face, the lining 1.2 cm inside it, and the edge between them all round
            var mesh = Instantiate(src); mesh.name = src.name + "_cloth"; var keep = new int[src.subMeshCount][]; for (int m0 = 0; m0 < keep.Length; m0++) keep[m0] = src.GetTriangles(m0);
            mesh.Clear(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;      // (a new index format drops the triangles: every part is set again below)
            var invM0 = M0.inverse; int baseIdx = bones.Length;
            var nv = new List<Vector3>(verts); var nn2 = new List<Vector3>(src.normals); var nt = new List<Vector4>(src.tangents); var uv = new List<Vector2>(src.uv); var nw = new List<BoneWeight>(w); var tri = new List<int>();
            for (int c = 0; c < Cols; c++) _edge[c] = new List<int>();
            int AddV(int iu, int iv, float inside, Vector3 nrm)
            {
                int k = iv * Nu + iu; var at = outer[k] - normal[k] * inside; nv.Add(invM0.MultiplyPoint3x4(at)); if (nn2.Count == nv.Count - 1) nn2.Add(invM0.MultiplyVector(nrm).normalized);
                if (nt.Count == nv.Count - 1) nt.Add(new Vector4(1f, 0f, 0f, 1f)); if (uv.Count == nv.Count - 1) uv.Add(new Vector2(iu / (float)(Nu - 1), iv / (float)(Nv - 1)));
                float rf = RowOf(W01(iv)), cf = iu / (float)(Nu - 1) * (Cols - 1); int r0 = Mathf.Min(Rows - 2, (int)rf), c0 = Mathf.Min(Cols - 2, (int)cf); float ur = Mathf.Clamp01(rf - r0), uc = Mathf.Clamp01(cf - c0);
                nw.Add(new BoneWeight
                {
                    boneIndex0 = baseIdx + r0 * Cols + c0, weight0 = (1f - ur) * (1f - uc), boneIndex1 = baseIdx + r0 * Cols + c0 + 1, weight1 = (1f - ur) * uc,
                    boneIndex2 = baseIdx + (r0 + 1) * Cols + c0, weight2 = ur * (1f - uc), boneIndex3 = baseIdx + (r0 + 1) * Cols + c0 + 1, weight3 = ur * uc,
                });
                return nv.Count - 1;
            }
            void Tri(int a, int b, int c) { var f = Vector3.Cross(nv[b] - nv[a], nv[c] - nv[a]); if (Vector3.Dot(f, nn2[a] + nn2[b] + nn2[c]) < 0f) (b, c) = (c, b); tri.Add(a); tri.Add(b); tri.Add(c); }
            void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(b, d, c); }
            foreach (var inner in new[] { false, true })
            {
                int b0 = nv.Count;
                for (int iv = 0; iv < Nv; iv++) for (int iu = 0; iu < Nu; iu++) { int id = AddV(iu, iv, inner ? 0.012f * sc : 0f, inner ? -normal[iv * Nu + iu] : normal[iv * Nu + iu]); if (!inner && iv == 0) _edge[Mathf.RoundToInt(iu / (float)(Nu - 1) * (Cols - 1))].Add(id); }
                for (int iv = 0; iv < Nv - 1; iv++) for (int iu = 0; iu < Nu - 1; iu++) { int a = b0 + iv * Nu + iu; Quad(a, a + 1, a + Nu, a + Nu + 1); }
            }
            void Rim(System.Func<int, (int, int)> at, int n, System.Func<int, Vector3> dir)
            {
                int b0 = nv.Count; for (int i = 0; i < n; i++) { var (iu, iv) = at(i); AddV(iu, iv, 0f, dir(i)); AddV(iu, iv, 0.012f * sc, dir(i)); }
                for (int i = 0; i < n - 1; i++) { int a = b0 + i * 2; Quad(a, a + 1, a + 2, a + 3); }
            }
            Rim(i => (i, 0), Nu, i => (outer[i] - outer[Nu + i]).normalized); Rim(i => (i, Nv - 1), Nu, _ => Vector3.down);
            Rim(i => (0, i), Nv, i => (outer[i * Nu] - outer[i * Nu + 1]).normalized); Rim(i => (Nu - 1, i), Nv, i => (outer[i * Nu + Nu - 1] - outer[i * Nu + Nu - 2]).normalized);
            mesh.vertices = nv.ToArray(); mesh.normals = nn2.ToArray(); if (nt.Count == nv.Count) mesh.tangents = nt.ToArray(); if (uv.Count == nv.Count) mesh.uv = uv.ToArray();
            mesh.boneWeights = nw.ToArray(); mesh.bindposes = newBind.ToArray(); mesh.subMeshCount = keep.Length;
            for (int m0 = 0; m0 < keep.Length; m0++) { if (m0 == capeSub) mesh.SetTriangles(tri, m0); else mesh.SetTriangles(keep[m0], m0); }
            mesh.RecalculateBounds();
            _smr.sharedMesh = mesh; _smr.bones = newBones.ToArray(); _smr.updateWhenOffscreen = true;
            // plain dark cloth (the old part's texture has the torn piece's own folds baked in)
            var mats = _smr.sharedMaterials;
            if (capeSub < mats.Length)
            {
                var cm = new Material(mats[capeSub] != null ? mats[capeSub] : mats[0]) { name = "ElarimCapeCloth" };
                foreach (var t in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_EmissionMap" }) if (cm.HasProperty(t)) cm.SetTexture(t, null);
                if (cm.HasProperty("_BaseColor")) cm.SetColor("_BaseColor", new Color(0.29f, 0.29f, 0.29f)); if (cm.HasProperty("_Smoothness")) cm.SetFloat("_Smoothness", 0.22f); if (cm.HasProperty("_Metallic")) cm.SetFloat("_Metallic", 0f);
                mats[capeSub] = cm; _smr.sharedMaterials = mats;
            }
            Debug.Log($"[Seven] {name} cape (QF48 5): a new cape over {body.Count} body points, the old part (submesh {capeSub}) left out; the old yoke ends at {(yokeY + 0.05f * sc - transform.position.y):0.00} m (a step of {step * 100f:0} cm in), the new cape is fastened to the body down to {(yokeY - transform.position.y):0.00} m");
            // link rest lengths
            _restDown = new float[Rows, Cols]; _restAcross = new float[Rows, Cols];
            for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++)
                {
                    if (r > 0) _restDown[r, c] = Vector3.Distance(At(r, c).Rest, At(r - 1, c).Rest);
                    if (c > 0) _restAcross[r, c] = Vector3.Distance(At(r, c).Rest, At(r, c - 1).Rest);
                }
            // start the cloth where the body is now (not at the bind pose's place)
            Settle();
            _ready = true;
            Debug.Log($"[Seven] {name} cape (QF43 8): {cape.Count} cape vertices re-skinned onto a {Rows}x{Cols} cloth; QF48 (5): top edge raised {SeatShift:+0.00;-0.00} m onto the tops of the shoulders, {Cols} pins on the skin, shoulder thickness {_shoulderR / _s:0.00} m");
            if (DemoBoot.CaptureDir != null) StartCoroutine(PinCheck());
        }
        P At(int r, int c) => _p[r * Cols + c];

        void Settle()
        {
            var chestRot = _chest.rotation * Quaternion.Inverse(_chestBindRot);
            var pin0 = PinAt(Cols / 2, chestRot);
            var restPin = _p[Cols / 2].Rest;
            foreach (var p in _p) { var q = pin0 + chestRot * (p.Rest - restPin); p.Pos = p.Prev = q; }
            for (int i = 0; i < _pin.Length; i++) _p[i].Pos = _p[i].Prev = PinAt(i, chestRot);
        }

        struct Cap { public Vector3 A, B; public float R; }
        readonly List<Cap> _caps = new List<Cap>();
        void Body()
        {
            _caps.Clear();
            float s = _s;
            if (_hips != null && _chest != null) _caps.Add(new Cap { A = _hips.position, B = (_neck != null ? _neck.position : _chest.position), R = 0.24f * s });
            if (_lClav != null && _lUp != null) _caps.Add(new Cap { A = _lClav.position, B = _lUp.position, R = _shoulderR * 0.85f });      // QF48 (5)
            if (_rClav != null && _rUp != null) _caps.Add(new Cap { A = _rClav.position, B = _rUp.position, R = _shoulderR * 0.85f });
            foreach (var side in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes),
                                         (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes) })
            {
                var up = _anim.GetBoneTransform(side.Item1); var kn = _anim.GetBoneTransform(side.Item2);
                var ft = _anim.GetBoneTransform(side.Item3); var to = _anim.GetBoneTransform(side.Item4);
                if (up == null || kn == null || ft == null) continue;
                _caps.Add(new Cap { A = up.position, B = kn.position, R = 0.19f * s });
                _caps.Add(new Cap { A = kn.position, B = ft.position, R = 0.15f * s });
                var toe = to != null ? to.position + (to.position - ft.position) * 0.6f : ft.position + transform.forward * 0.25f * s;
                _caps.Add(new Cap { A = ft.position, B = toe, R = 0.11f * s });
            }
        }
        static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); return a + ab * t; }

        void LateUpdate()
        {
            if (!_ready) return;
            float dt = Mathf.Clamp(Time.deltaTime, 1e-4f, 0.05f);
            if (_smr != null && !_smr.isVisible && DemoBoot.CaptureDir == null) { Settle(); ApplyBones(); return; }
            Body();
            var chestRot = _chest.rotation * Quaternion.Inverse(_chestBindRot);
            // a pose jump (a placement / a cut): start the cloth again where the body is
            if ((PinAt(Cols / 2, chestRot) - At(0, Cols / 2).Pos).magnitude > 1.5f * _s) Settle();
            float ground = Ground.Height(transform.position.x, transform.position.z);
            if (float.IsNaN(ground)) ground = transform.position.y;
            var wind = (transform.right * Mathf.Sin(Time.time * 0.7f) * 0.6f - transform.forward * (0.6f + 0.4f * Mathf.Sin(Time.time * 0.43f))) * Breeze;
            float damp = Mathf.Pow(1f - Damping, dt * 60f);
            // integrate (the top row is pinned)
            for (int i = 0; i < _p.Length; i++)
            {
                var p = _p[i];
                if (p.R < PinRows) { p.Prev = p.Pos; p.Pos = PinAt(i, chestRot); continue; }
                var v = (p.Pos - p.Prev) * damp; p.Prev = p.Pos;
                p.Pos += v + (Physics.gravity + wind) * dt * dt;
            }
            // constraints: links (down, across, two-down for soft stiffness), then the body / legs / ground
            for (int it = 0; it < 6; it++)
            {
                for (int r = PinRows; r < Rows; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        Link(At(r, c), At(r - 1, c), _restDown[r, c], 0.5f);
                        if (c > 0) Link(At(r, c), At(r, c - 1), _restAcross[r, c], 0.5f);
                        if (r > 1) Link(At(r, c), At(r - 2, c), _restDown[r, c] + _restDown[r - 1, c], 0.25f, true);
                    }
                foreach (var p in _p)
                {
                    if (p.R < PinRows) continue;
                    foreach (var cp in _caps)
                    {
                        var q = Closest(p.Pos, cp.A, cp.B); var d = p.Pos - q; float m = d.magnitude, need = cp.R + Margin * _s;
                        if (m < need) p.Pos = q + (m > 1e-5f ? d / m : -transform.forward) * need;
                    }
                    if (p.Pos.y < ground + 0.02f) p.Pos.y = ground + 0.02f;
                }
            }
            // measures
            WorstDepth = 0f;
            foreach (var p in _p) if (p.R >= PinRows) foreach (var cp in _caps) { float d = cp.R - (p.Pos - Closest(p.Pos, cp.A, cp.B)).magnitude; if (d > WorstDepth) WorstDepth = d; }
            var la = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); var ra = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            float topY = -1e9f, hemY = 1e9f; for (int c = 0; c < Cols; c++) { topY = Mathf.Max(topY, At(0, c).Pos.y); hemY = Mathf.Min(hemY, At(Rows - 1, c).Pos.y); }
            if (la != null && ra != null) TopBelowShoulder = ((la.position.y + ra.position.y) * 0.5f - topY) / _s;
            HemAboveGround = (hemY - ground) / _s;
            var hang = At(Rows - 1, Cols / 2).Pos - At(0, Cols / 2).Pos;
            MaxAngle = Vector3.Angle(hang, Vector3.down);
            ApplyBones(chestRot);
        }
        // ---------------------------------------------------------------- QF48 (5): CAPE PIN - the drawn top edge against the drawn shoulders
        static int _pinSamples, _pinBad; static float _pinWorst; static readonly Dictionary<string, (int n, float worst)> _pinBy = new Dictionary<string, (int, float)>(); static bool _pinReport; static readonly HashSet<string> _pinShots = new HashSet<string>();
        System.Collections.IEnumerator PinCheck()
        {
            if (!_pinReport) { _pinReport = true; QF48Watch.Extra.Add(PinSummary); }
            var m = new Mesh(); var vs = new List<Vector3>(); float next = Time.time + 2f + Random.value * 3f;
            while (this != null)
            {
                yield return new WaitForEndOfFrame();
                var cam = Camera.main; if (Time.time < next || cam == null || !_ready || (cam.transform.position - transform.position).magnitude > 30f) continue;
                next = Time.time + 2.5f; _smr.BakeMesh(m, true); m.GetVertices(vs); var M = Matrix4x4.TRS(_smr.transform.position, _smr.transform.rotation, Vector3.one);
                float worst = 0f;
                for (int c = 0; c < Cols; c++)
                {
                    if (_edge[c] == null || _edge[c].Count == 0) continue;
                    var e = vs[_edge[c][_edge[c].Count / 2]]; float near = 9f; foreach (var i in _bodyVerts) { float d = (vs[i] - e).sqrMagnitude; if (d < near) near = d; }
                    worst = Mathf.Max(worst, Mathf.Sqrt(near) / _s);
                }
                _pinSamples++; if (worst > 0.035f) _pinBad++; _pinWorst = Mathf.Max(_pinWorst, worst);
                string kind = name.Contains("Guardian") ? "guardian" : name.Contains("Attendant") ? "attendant" : name.Contains("Worker") ? "worker" : null;
                if (kind != null && ChapterCapture.I != null && _pinShots.Add(kind))
                {
                    var at = _chest.position; var f = transform.forward; var rr = transform.right;
                    foreach (var (nm, d) in new[] { ("back", -f), ("side", rr * 0.9f - f * 0.4f), ("front", f + rr * 0.25f) })
                    {
                        ImageGate.ExpectSide("qf48_5", transform, "the " + kind + "'s cape");
                        yield return ChapterCapture.I.ShotFrom($"qf48_5_cape_{kind}_{nm}", at + d.normalized * 3.0f * _s + Vector3.up * 0.35f * _s, at - Vector3.up * 0.35f * _s, 46f);
                    }
                }
                _pinBy.TryGetValue(name, out var by); _pinBy[name] = (by.n + 1, Mathf.Max(by.worst, worst));
            }
        }
        static string PinSummary()
        {
            if (_pinSamples == 0) return null; var l = new List<string>(); foreach (var kv in _pinBy) l.Add($"{kv.Key} {kv.Value.worst * 100f:0.0} cm ({kv.Value.n})");
            return $"CAPE PIN (QF48 5): the drawn top edge to the drawn skin of the shoulders / collar, {_pinSamples} samples of {_pinBy.Count} Elarim: worst {_pinWorst * 100f:0.0} cm (the edge lies 1.2 cm off the skin; limit 3.5), over it {_pinBad} - {(_pinBad == 0 ? "PASS" : "FAIL")}; per Elarim: {string.Join(", ", l)}";
        }
        void Link(P a, P b, float rest, float wb, bool onlyStretch = false)
        {
            var d = a.Pos - b.Pos; float m = d.magnitude; if (m < 1e-6f) return;
            if (onlyStretch && m < rest * 0.92f) { /* a soft bend limit: only stops folding up */ rest *= 0.92f; }
            else if (onlyStretch) return;
            float diff = (m - rest) / m;
            bool pinned = b.R < PinRows;
            if (pinned) a.Pos -= d * diff;
            else { a.Pos -= d * diff * (1f - wb); b.Pos += d * diff * wb; }
        }
        void ApplyBones(Quaternion? chestRotIn = null)
        {
            var chestRot = chestRotIn ?? _chest.rotation * Quaternion.Inverse(_chestBindRot);
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    var p = At(r, c);
                    // the body's turn, then the cloth's bend (the rest direction toward the row below -> the current one)
                    var rot = chestRot * _chestBindRot;
                    int rn = Mathf.Min(Rows - 1, r + 1), rp = Mathf.Max(0, r - 1);
                    if (rn != rp)
                    {
                        var restDir = chestRot * (At(rn, c).Rest - At(rp, c).Rest); var nowDir = At(rn, c).Pos - At(rp, c).Pos;
                        if (restDir.sqrMagnitude > 1e-6f && nowDir.sqrMagnitude > 1e-6f) rot = Quaternion.FromToRotation(restDir, nowDir) * rot;
                    }
                    p.Bone.SetPositionAndRotation(p.Pos, rot);
                }
        }
    }
}
