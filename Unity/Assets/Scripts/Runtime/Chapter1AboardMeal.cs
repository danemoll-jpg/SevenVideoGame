using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Seven
{
    /// <summary>
    /// QF48 (3): the first meal. She really eats: a sandwich on her plate - she takes it in both hands, lifts it, takes a bite (it comes
    /// away with a bite out of it), chews, and sets it down again; between bites, and whenever she talks, her hands lie on the table
    /// (<see cref="TableHands"/>). The old fork was a few millimetres thick and never carried anything. Panther's dish has his chicken.
    /// </summary>
    public partial class Chapter1Aboard
    {
        TableHands _hands; Transform _sandwich; MeshFilter _sandwichMesh; readonly List<Mesh> _sandwichBites = new List<Mesh>(); int _bitten; bool _foodUp;
        const float SandW = 0.062f, SandD = 0.055f, SandH = 0.046f;          // half width, half depth, height
        Vector3 SandwichHome => Plate.position + Up * (TableTopY + 0.009f);

        static Material MealMat(float g, float smooth)
        {
            var m = new Material(Shader.Find("Seven/DissolveLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(g, g, g)); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m;
        }
        /// <summary>A slice: a rounded rectangle, flat top and bottom with its own hard edge; bites = round bites out of its far edge.</summary>
        static void Slice(List<Vector3> v, List<int> t, float y0, float y1, float w, float d, int bites, float wave)
        {
            const int N = 56; var ring = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, c = Mathf.Cos(a), s = Mathf.Sin(a), e = 0.42f;
                var p = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * w, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * d) * (1f + wave * Mathf.Sin(i * 1.9f));
                // bites come out of the edge toward her (-z here), one beside another
                for (int b = 0; b < bites; b++)
                {
                    var at = new Vector2((b % 3 - 1) * 0.034f * (b < 3 ? 1f : 0.8f), -d - 0.004f + (b / 3) * 0.02f); float r = 0.027f; var q = p - at;
                    if (q.magnitude < r) { float depth = Mathf.Sqrt(Mathf.Max(0f, r * r - q.x * q.x)); p.y = Mathf.Max(p.y, at.y + depth); }
                }
                ring[i] = p;
            }
            Vector3 P(int i, float y) => new Vector3(ring[i % N].x, y, ring[i % N].y);
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(k); t.Add(k + 1); t.Add(k + 2); }
            var top = new Vector3(0f, y1, 0.012f); var bot = new Vector3(0f, y0, 0.012f);
            for (int i = 0; i < N; i++)
            {
                Tri(top, P(i + 1, y1), P(i, y1)); Tri(bot, P(i, y0), P(i + 1, y0));
                Tri(P(i, y0), P(i, y1), P(i + 1, y1)); Tri(P(i, y0), P(i + 1, y1), P(i + 1, y0));
            }
        }
        static Mesh Sandwich(int bites)
        {
            var m = new Mesh { name = "GallerySandwich" + bites }; var v = new List<Vector3>(); var bread = new List<int>(); var fill = new List<int>();
            Slice(v, bread, 0f, 0.016f, SandW, SandD, bites, 0f); Slice(v, bread, 0.030f, SandH, SandW, SandD, bites, 0f);
            Slice(v, fill, 0.0165f, 0.0225f, SandW * 1.05f, SandD * 1.05f, bites, 0.035f); Slice(v, fill, 0.0235f, 0.0295f, SandW * 0.97f, SandD * 0.97f, bites, 0.012f);
            m.SetVertices(v); m.subMeshCount = 2; m.SetTriangles(bread, 0); m.SetTriangles(fill, 1); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        /// <summary>The table is laid: her sandwich on the plate (the fork, the knife and the old lumps gone), his chicken in the dish.</summary>
        void LayTheTable()
        {
            if (_sandwich != null || Plate == null) return;
            foreach (var r in Plate.GetComponentsInChildren<Renderer>()) if (r.name == "PlateFood") r.enabled = false;
            foreach (var c in new[] { Fork, Knife }) if (c != null) foreach (var r in c.GetComponentsInChildren<Renderer>()) r.enabled = false;
            for (int i = 0; i <= 5; i++) _sandwichBites.Add(Sandwich(i));
            var g = new GameObject("GalleySandwich"); g.transform.SetPositionAndRotation(SandwichHome, Quaternion.LookRotation(-TableAlong)); _sandwich = g.transform;
            _sandwichMesh = g.AddComponent<MeshFilter>(); _sandwichMesh.sharedMesh = _sandwichBites[0];
            g.AddComponent<MeshRenderer>().sharedMaterials = new[] { MealMat(0.62f, 0.12f), MealMat(0.2f, 0.35f) };
            if (Bowl != null)
            {
                // strips of chicken on the mound in his dish
                var v = new List<Vector3>(); var t = new List<int>(); var rnd = new System.Random(48);
                for (int i = 0; i < 12; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, rr = 0.05f * Mathf.Sqrt((float)rnd.NextDouble()); var at = new Vector3(Mathf.Cos(a) * rr, TableTopY + 0.024f + 0.004f * (i % 3), Mathf.Sin(a) * rr);
                    Markers.ChippedBlock(v, t, at, new Vector3(0.011f, 0.005f, 0.026f), Quaternion.Euler((float)rnd.NextDouble() * 16f - 8f, (float)rnd.NextDouble() * 360f, 0f), 480 + i, 2);
                }
                var mm = new Mesh { name = "BowlChicken" }; mm.SetVertices(v); mm.SetTriangles(t, 0); mm.RecalculateNormals(); mm.RecalculateBounds();
                var cg = new GameObject("BowlChicken"); cg.transform.SetParent(Bowl, false); cg.AddComponent<MeshFilter>().sharedMesh = mm; cg.AddComponent<MeshRenderer>().sharedMaterial = MealMat(0.55f, 0.3f);
            }
        }
        void MealSeated(bool on)
        {
            LayTheTable();
            if (_hands == null) _hands = Seven.gameObject.GetComponent<TableHands>() ?? Seven.gameObject.AddComponent<TableHands>();
            _hands.TopY = TableTopY; _hands.Centre = TableCentre; _hands.Food = _sandwich; _hands.Seated = on; if (!on) _hands.Holding = false;
            // her right palm beside the plate (her right is the deck side); her left forearm along the table's edge, the hand lying in
            // front of the plate (the dodecahedron has its place on that side)
            _hands.RestR = Flat(TableCentre) + TableAlong * 0.265f - TableOut * 0.215f + Up * TableTopY;
            _hands.RestL = Flat(TableCentre) + TableAlong * 0.408f + TableOut * 0.075f + Up * TableTopY;
            _hands.FingersR = -TableAlong + TableOut * 0.2f; _hands.FingersL = -TableOut - TableAlong * 0.12f;
            if (!on && _sandwich != null) { _sandwich.SetPositionAndRotation(SandwichHome, Quaternion.LookRotation(-TableAlong)); _foodUp = false; }
        }
        Vector3 SandwichLow => Plate.position + Up * (TableTopY + 0.15f) + TableAlong * 0.05f;
        /// <summary>At her mouth: its bitten edge (toward her) just at her lips.</summary>
        Vector3 SandwichAtMouth => Mouth() + Seven.transform.forward * (SandD - 0.004f) + Vector3.down * (SandH * 0.5f);
        IEnumerator MoveFood(System.Func<Vector3> to, float tiltTo, float seconds)
        {
            var a = _sandwich.position; var qa = _sandwich.rotation; var q0 = Quaternion.LookRotation(-TableAlong);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float u = Mathf.SmoothStep(0f, 1f, t);
                _sandwich.SetPositionAndRotation(Vector3.Lerp(a, to(), u), Quaternion.Slerp(qa, q0 * Quaternion.Euler(tiltTo, 0f, 0f), u));
                _hands.FoodLift = _sandwich.position.y - SandwichHome.y; yield return null;
            }
            _sandwich.position = to(); _hands.FoodLift = _sandwich.position.y - SandwichHome.y;
        }
        IEnumerator FoodUp()
        {
            if (_foodUp) yield break; _foodUp = true;
            _ik.LookPos = SandwichHome; _ik.LookW = 0.7f; _hands.Holding = true;
            for (float t = 0f; t < 1.2f && _hands.HoldNow < 0.98f; t += Time.deltaTime) yield return null;
            yield return MoveFood(() => SandwichLow, 0f, 0.8f);
        }
        IEnumerator FoodDown()
        {
            if (!_foodUp || _sandwich == null) yield break;
            yield return MoveFood(() => SandwichHome, 0f, 0.9f);
            _hands.Holding = false; _foodUp = false;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
        }
        Coroutine _foodDown;
        /// <summary>She is about to talk / stops eating: the sandwich goes back on the plate, her hands to the table.</summary>
        void SetFoodDown() { if (_sandwich != null && _foodUp) { if (_foodDown != null) StopCoroutine(_foodDown); _foodDown = StartCoroutine(FoodDown()); } }
        IEnumerator EatMeal(int maxBites)
        {
            int n = 0; if (_foodDown != null) { while (_foodUp) yield return null; _foodDown = null; }
            while (_eating && n < maxBites)
            {
                yield return FoodUp();
                _ik.LookPos = Mouth() + Seven.transform.forward * 0.6f; _ik.LookW = 0.35f;
                yield return MoveFood(() => SandwichAtMouth, -14f, 0.95f);
                if (_bites == 0 && (Auto || DemoBoot.PlayerSim)) { ImageGate.Expect(Seven.transform, "7 biting the sandwich", 0f, "qf48_3b"); StartCoroutine(ShotLater("qf48_3b_a_bite")); }
                AudioKit.Play("sandwich_bite", Mouth(), 0.8f, 0.06f, AudioKit.Bus.Sfx, 8f);
                yield return Wait(0.3f);
                _bites++; n++; _bitten = Mathf.Min(_bitten + 1, _sandwichBites.Count - 1); _sandwichMesh.sharedMesh = _sandwichBites[_bitten];
                yield return Wait(0.15f);
                yield return MoveFood(() => SandwichLow, 0f, 0.8f);
                _ik.Talk = 0.3f; yield return Wait(1.5f); _ik.Talk = 0f;                      // she chews
                if (n % 2 == 0 || n >= maxBites) { yield return FoodDown(); yield return Wait(1.2f + Random.Range(0.2f, 1.0f)); }
                else yield return Wait(0.6f);
            }
            yield return FoodDown();
        }
    }
}
