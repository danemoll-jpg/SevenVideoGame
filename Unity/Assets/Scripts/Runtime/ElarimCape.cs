using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF43 (8): the Elarim's cape - attached at the shoulders and flowing. Dan: "they hang below the shoulders and are very rigid".
    /// QF10-QF13's cape hung on two (then four) bones of its own and was swung like a board to clear the legs. Now, at load, the
    /// cape part of the skinned mesh (the vertices weighted to the CapeA / CapeB / CapeA2 / CapeB2 bones of cleanup_r11.py) is
    /// re-skinned onto a cloth grid of its own - Rows x Cols points spread over the cape (top edge to hem, left to right):
    ///  - the attachment (QF48 5): the cape is fastened across the TOPS of the shoulders and behind the collar. QF43 lined its single
    ///    highest point up with the shoulder JOINT (well under the top of these shoulders), pinned each column at the mean of a band
    ///    of vertices (its own check printed "0.09 m below the shoulders" on every sample, and nothing failed on it), and tied it
    ///    to the spine. Now, per model, at load: the body's own surface is measured; each column's top edge goes onto it (the
    ///    shoulder's top, its back side; the collar in the middle), the cape stretched up from where its hem was; and each pin is a
    ///    point of the body's SKIN, moved every frame by that point's own bone weights - the top row cannot drop. "CAPE PIN";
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
        public const int Rows = 6, Cols = 7;
        public float Margin = 0.03f;
        public float Damping = 0.06f;           // per-frame velocity loss (60 fps reference)
        public float Breeze = 0.35f;            // m/s^2 of slow gusting wind
        class P { public Transform Bone; public Vector3 Rest, Pos, Prev; public Vector3 BindPos; public int R, C; }
        readonly P[] _p = new P[Rows * Cols];
        Animator _anim; SkinnedMeshRenderer _smr; Transform _chest, _hips, _neck;
        // each pin = a point of the body's skin: its bones, weights, its place in each of them, and the cape's small step off the skin
        class Pin { public Transform[] B = new Transform[4]; public float[] W = new float[4]; public Vector3[] L = new Vector3[4]; public Vector3 Off; public int Vertex; }
        readonly Pin[] _pin = new Pin[Cols];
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
            float top = -1e9f, hem = 1e9f, lat0 = 1e9f, lat1 = -1e9f; var mid = Vector3.zero;
            foreach (var p in cw) { top = Mathf.Max(top, p.y); hem = Mathf.Min(hem, p.y); mid += p; }
            mid /= cw.Count;
            foreach (var p in cw) { float l = Vector3.Dot(p - mid, side); lat0 = Mathf.Min(lat0, l); lat1 = Mathf.Max(lat1, l); }
            _s = Mathf.Max(1e-3f, transform.lossyScale.y);
            // ---- QF48 (5): fit it to this body's own shoulders
            var capeSet = new HashSet<int>(cape); var body = new List<Vector3>(); var bodyI = new List<int>();
            for (int i = 0; i < verts.Length; i++) if (!capeSet.Contains(i)) { body.Add(M0.MultiplyPoint3x4(verts[i])); bodyI.Add(i); }
            float sc = _s; var neckP = BoneBindPos(HumanBodyBones.Neck); var chestP = chestBind.MultiplyPoint3x4(Vector3.zero);
            var backDir = -Vector3.Cross(side, Vector3.up); if (Vector3.Dot(mid - chestP, backDir) < 0f) backDir = -backDir;
            var centre = (lArm + rArm) * 0.5f; float half = Mathf.Abs(Vector3.Dot(rArm - lArm, side)) * 0.5f;
            float Lat(Vector3 q) => Vector3.Dot(q - centre, side); float Back(Vector3 q) => Vector3.Dot(q - centre, backDir);
            var target = new Vector3[Cols]; var skin = new int[Cols];
            for (int c = 0; c < Cols; c++)
            {
                float l = Mathf.Lerp(-0.94f, 0.94f, c / (float)(Cols - 1)) * half; bool collar = Mathf.Abs(l) < 0.2f * half;
                float hi = -1e9f;
                for (int k = 0; k < body.Count; k++) { var q = body[k]; if (q.y > neckP.y - 0.01f * sc || Mathf.Abs(Lat(q) - l) > 0.03f * sc || Mathf.Abs(Back(q)) > 0.25f * sc) continue; if (q.y > hi) hi = q.y; }
                int best = -1; float bk = -1e9f;
                for (int k = 0; k < body.Count; k++)
                {
                    var q = body[k]; if (q.y > neckP.y - 0.01f * sc || q.y < hi - (collar ? 0.03f : 0.022f) * sc || Mathf.Abs(Lat(q) - l) > 0.03f * sc || Mathf.Abs(Back(q)) > 0.25f * sc) continue;
                    if (Back(q) > bk) { bk = Back(q); best = k; }
                }
                if (best < 0) { Debug.LogWarning($"[Seven] {name} cape (QF48 5): no shoulder surface at column {c} - the cape stays as modelled"); return; }
                skin[c] = bodyI[best]; target[c] = body[best] + (Vector3.up * 0.6f + backDir).normalized * 0.012f * sc;
            }
            // the cape's own top edge and its width, column by column
            const int Bins = 24; var topAt = new float[Bins]; var depthAt = new float[Bins]; for (int i = 0; i < Bins; i++) topAt[i] = -1e9f;
            float W = Mathf.Max(0.1f, lat1 - lat0); float U(Vector3 q) => Mathf.Clamp01((Vector3.Dot(q - mid, side) - lat0) / W);
            foreach (var q in cw) { int i = Mathf.Min(Bins - 1, (int)(U(q) * Bins)); if (q.y > topAt[i]) { topAt[i] = q.y; depthAt[i] = Back(q); } }
            for (int i = 0; i < Bins; i++) if (topAt[i] < -1e8f) { int j = i; while (j > 0 && topAt[j] < -1e8f) j--; topAt[i] = topAt[j] > -1e8f ? topAt[j] : top; depthAt[i] = depthAt[j]; }
            float AtBin(float[] t, float u) { float f = Mathf.Clamp(u * Bins - 0.5f, 0f, Bins - 1.001f); int i = (int)f; return Mathf.Lerp(t[i], t[Mathf.Min(Bins - 1, i + 1)], f - i); }
            Vector3 Target(float u) { float f = Mathf.Clamp01(u) * (Cols - 1); int i = Mathf.Min(Cols - 2, (int)f); return Vector3.Lerp(target[i], target[i + 1], f - i); }
            // how far back the body reaches at each place (so the cape's upper part lies outside it, never through it)
            const int Gx = 28, Gy = 30; float gy0 = centre.y - 0.75f * sc, gyH = neckP.y + 0.02f * sc - gy0; var backAt = new float[Gx, Gy]; for (int x = 0; x < Gx; x++) for (int y = 0; y < Gy; y++) backAt[x, y] = -1e9f;
            foreach (var q in body)
            {
                float fx = (Lat(q) / (half * 1.3f) + 1f) * 0.5f * Gx, fy = (q.y - gy0) / gyH * Gy; int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy);
                for (int ox = -1; ox <= 1; ox++) for (int oy = -1; oy <= 1; oy++) { int xx = x + ox, yy = y + oy; if (xx >= 0 && xx < Gx && yy >= 0 && yy < Gy && Mathf.Abs(Back(q)) < 0.45f * sc) backAt[xx, yy] = Mathf.Max(backAt[xx, yy], Back(q)); }
            }
            float hemWas = hem, liftMean = 0f; var us = new float[cw.Count]; var vs = new float[cw.Count];
            for (int c = 0; c < Cols; c++) _edge[c] = new List<int>();
            for (int i = 0; i < cw.Count; i++)
            {
                var q = cw[i]; float u = U(q), t0 = AtBin(topAt, u), v01 = Mathf.Clamp01((t0 - q.y) / Mathf.Max(0.1f, t0 - hemWas));
                us[i] = u; vs[i] = v01; var tg = Target(u);
                float k = 1f - v01, near = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - v01 / 0.45f));
                float oldLift = 0.23f * sc;                                   // the hem stays where QF43 had it (clear of the ground)
                float lift = Mathf.Lerp(oldLift, tg.y - t0, k); liftMean += tg.y - t0;
                var n = q + Vector3.up * lift;
                n += side * (Lat(tg) - Lat(q)) * near;                        // the top as wide as the shoulders, easing to its own width
                n += backDir * (Back(tg) - AtBin(depthAt, u)) * near;         // and on them, not behind them
                int gx = Mathf.Clamp(Mathf.FloorToInt((Lat(n) / (half * 1.3f) + 1f) * 0.5f * Gx), 0, Gx - 1), gy = Mathf.FloorToInt((n.y - gy0) / gyH * Gy);
                if (v01 > 0.015f && gy >= 0 && gy < Gy && backAt[gx, gy] > -1e8f) { float need = backAt[gx, gy] + 0.02f * sc - Back(n); if (need > 0f && need < 0.4f * sc) n += backDir * need * Mathf.Clamp01(v01 / 0.06f); }
                cw[i] = n;
                if (v01 < 0.02f) _edge[Mathf.RoundToInt(u * (Cols - 1))].Add(cape[i]);
            }
            SeatShift = liftMean / cw.Count / _s; top = -1e9f; hem = 1e9f; foreach (var q in cw) { top = Mathf.Max(top, q.y); hem = Mathf.Min(hem, q.y); }
            float RowOf(int i) => vs[i] * (Rows - 1); float ColOf(int i) => us[i] * (Cols - 1);
            // the grid: row = how far down the cape, col = across; a point's rest = the mean of the vertices close round it
            var sum = new Vector3[Rows * Cols]; var cnt = new float[Rows * Cols];
            for (int i = 0; i < cw.Count; i++)
            {
                float rf = RowOf(i), cf = ColOf(i); int r = Mathf.RoundToInt(rf), c = Mathf.RoundToInt(cf); float wt = Mathf.Max(0f, 1f - Mathf.Abs(rf - r) * 4f) * Mathf.Max(0f, 1f - Mathf.Abs(cf - c) * 3f);
                if (wt > 0f) { sum[r * Cols + c] += cw[i] * wt; cnt[r * Cols + c] += wt; }
            }
            var newBones = new List<Transform>(bones); var newBind = new List<Matrix4x4>(bp);
            var gridRoot = new GameObject("CapeCloth").transform; gridRoot.SetParent(transform, false);
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int k = r * Cols + c; var tg = target[c];
                    Vector3 rest = r == 0 ? tg : cnt[k] > 1e-4f ? sum[k] / cnt[k] : new Vector3(tg.x, Mathf.Lerp(tg.y, hem, r / (float)(Rows - 1)), tg.z) + backDir * 0.05f * sc;
                    var go = new GameObject($"Cloth_{r}_{c}").transform; go.SetParent(gridRoot, false);
                    go.SetPositionAndRotation(rest, _chestBindRot);
                    _p[k] = new P { Bone = go, Rest = rest, BindPos = rest, Pos = rest, Prev = rest, R = r, C = c };
                    newBones.Add(go);
                    newBind.Add(go.worldToLocalMatrix * M0);          // bind: mesh space -> the point's space at rest
                }
            // the pins: points of the body's skin
            for (int c = 0; c < Cols; c++)
            {
                var q = w[skin[c]]; var pin = new Pin { Vertex = skin[c] }; var vb = verts[skin[c]];
                int[] bi = { q.boneIndex0, q.boneIndex1, q.boneIndex2, q.boneIndex3 }; float[] wi = { q.weight0, q.weight1, q.weight2, q.weight3 }; float sumW = 0f;
                for (int i = 0; i < 4; i++) { if (wi[i] <= 0f || bones[bi[i]] == null) continue; pin.B[i] = bones[bi[i]]; pin.W[i] = wi[i]; pin.L[i] = bp[bi[i]].MultiplyPoint3x4(vb); sumW += wi[i]; }
                for (int i = 0; i < 4; i++) pin.W[i] = sumW > 0f ? pin.W[i] / sumW : 0f;
                pin.Off = target[c] - M0.MultiplyPoint3x4(vb); _pin[c] = pin;
            }
            _lClav = _anim.GetBoneTransform(HumanBodyBones.LeftShoulder); _rClav = _anim.GetBoneTransform(HumanBodyBones.RightShoulder); _lUp = _anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); _rUp = _anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            // the shoulders' own thickness (the cloth below the edge lies outside them)
            { var ds = new List<float>(); foreach (var q in body) { float dl = Vector3.Distance(q, lArm); if (dl < 0.3f * sc && Back(q) > 0f) ds.Add(dl); } ds.Sort(); _shoulderR = ds.Count > 10 ? Mathf.Min(ds[ds.Count / 2], 0.2f * sc) : 0.12f * sc; }
            // re-skin: the cape's vertices to the grid (bilinear: up to 4 points)
            var mesh = Instantiate(src); mesh.name = src.name + "_cloth";
            var nv = mesh.vertices; var nw = mesh.boneWeights; var invM0 = M0.inverse;
            int baseIdx = bones.Length;
            for (int j = 0; j < cape.Count; j++)
            {
                int i = cape[j]; nv[i] = invM0.MultiplyPoint3x4(cw[j]);
                float rf = RowOf(j), cf = ColOf(j);
                int r0 = Mathf.Min(Rows - 2, Mathf.FloorToInt(rf)), c0 = Mathf.Min(Cols - 2, Mathf.FloorToInt(cf));
                float ur = Mathf.Clamp01(rf - r0), uc = Mathf.Clamp01(cf - c0);
                nw[i] = new BoneWeight
                {
                    boneIndex0 = baseIdx + r0 * Cols + c0, weight0 = (1f - ur) * (1f - uc),
                    boneIndex1 = baseIdx + r0 * Cols + c0 + 1, weight1 = (1f - ur) * uc,
                    boneIndex2 = baseIdx + (r0 + 1) * Cols + c0, weight2 = ur * (1f - uc),
                    boneIndex3 = baseIdx + (r0 + 1) * Cols + c0 + 1, weight3 = ur * uc,
                };
            }
            mesh.vertices = nv; mesh.boneWeights = nw; mesh.bindposes = newBind.ToArray(); mesh.RecalculateBounds();
            _smr.sharedMesh = mesh; _smr.bones = newBones.ToArray(); _smr.updateWhenOffscreen = true;
            // link rest lengths
            _restDown = new float[Rows, Cols]; _restAcross = new float[Rows, Cols];
            for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++)
                {
                    if (r > 0) _restDown[r, c] = Vector3.Distance(At(r, c).Rest, At(r - 1, c).Rest);
                    if (c > 0) _restAcross[r, c] = Vector3.Distance(At(r, c).Rest, At(r, c - 1).Rest);
                }
            RefHemAboveGround = (hem - transform.position.y) / _s;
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
                if (p.R == 0) { p.Prev = p.Pos; p.Pos = PinAt(p.C, chestRot); continue; }
                var v = (p.Pos - p.Prev) * damp; p.Prev = p.Pos;
                p.Pos += v + (Physics.gravity + wind) * dt * dt;
            }
            // constraints: links (down, across, two-down for soft stiffness), then the body / legs / ground
            for (int it = 0; it < 6; it++)
            {
                for (int r = 1; r < Rows; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        Link(At(r, c), At(r - 1, c), _restDown[r, c], r - 1 == 0 ? 1f : 0.5f);
                        if (c > 0) Link(At(r, c), At(r, c - 1), _restAcross[r, c], 0.5f);
                        if (r > 1) Link(At(r, c), At(r - 2, c), _restDown[r, c] + _restDown[r - 1, c], r - 2 == 0 ? 0.6f : 0.25f, true);
                    }
                foreach (var p in _p)
                {
                    if (p.R == 0) continue;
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
            foreach (var p in _p) foreach (var cp in _caps) { float d = cp.R - (p.Pos - Closest(p.Pos, cp.A, cp.B)).magnitude; if (d > WorstDepth) WorstDepth = d; }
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
                    var skinAt = M.MultiplyPoint3x4(vs[_pin[c].Vertex]); float near = 9f; foreach (var i in _edge[c]) near = Mathf.Min(near, (M.MultiplyPoint3x4(vs[i]) - skinAt).magnitude);
                    worst = Mathf.Max(worst, near / _s);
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
            bool pinned = b.R == 0;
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
