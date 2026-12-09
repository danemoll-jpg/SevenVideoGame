using UnityEngine;

namespace Seven
{
    /// <summary>Round 20: a racer's vehicle + rider from the scene's templates (built once by the builder: forward +z, the underside
    /// at y 0, about 3-4 m long). 7 sits her bike in her real ride pose (<see cref="GcSevenRider"/>: hips on the saddle, palms in
    /// the grips, feet on the panels - the story game's contact points); Duchess crouches in her racer's padded bed (her ride pose
    /// from the story race); Tunneler stands on his drill rig as in the finale. A soft white hover glow under each.</summary>
    public static class GcVehicles
    {
        public static Transform Make(GcGame g, int racer, Transform parent, bool ghost = false)
        {
            var root = new GameObject("Vehicle").transform; root.SetParent(parent, false);
            GameObject Clone(GameObject tpl, string name) { if (tpl == null) return null; var c = Object.Instantiate(tpl, root); c.name = name; c.SetActive(true); c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity; return c; }
            var own = g.OwnTpl != null && racer < g.OwnTpl.Length ? g.OwnTpl[racer] : null;
            if (own != null) MakeOwn(g, racer, root, own, Clone);
            else switch (racer)
            {
                case 0:
                {
                    var bike = Clone(g.BikeTpl, "Bike");
                    var seven = Clone(g.SevenTpl, "Seven");
                    if (bike != null && seven != null)
                    {
                        var an = seven.GetComponentInChildren<Animator>();
                        if (an != null)
                        {
                            var rd = an.gameObject.AddComponent<GcSevenRider>();
                            rd.Seat = bike.transform.Find("Seat") ?? Deep(bike.transform, "Seat"); rd.GripL = Deep(bike.transform, "GripL"); rd.GripR = Deep(bike.transform, "GripR"); rd.FootL = Deep(bike.transform, "FootL"); rd.FootR = Deep(bike.transform, "FootR");
                            rd.Root = seven.transform;
                        }
                    }
                    break;
                }
                case 1:
                {
                    var car = Clone(g.RacerTpl, "Racer8");
                    var d = Clone(g.DuchessTpl, "Duchess");
                    if (car != null && d != null)
                    {
                        var seat = Deep(car.transform, "DuchessSeat");
                        if (seat != null) { d.transform.SetParent(seat, false); d.transform.localPosition = Vector3.zero; d.transform.localRotation = Quaternion.identity; }
                        d.AddComponent<GcCatRider>();
                    }
                    break;
                }
                case 3: case 4: case 5: case 8: case 10: case 12:
                {
                    // Round 22 / QF37: Nela, Viper, a Scree astride the Scrambler jet - the bike sized to its rider (7's bike reach x the
                    // rider's height against hers), the rider in the same riding pose as 7 (GcSevenRider: hips on the saddle, palms on
                    // the grips, feet on the wing roots). QF64: the Wormmaster, an Elarim and the Machinist on it too, upright - until Dan
                    // approves their own Meshy vehicles (Docs/Previews/qf64), which replace the Scrambler for each of them
                    var tpl = racer == 3 ? g.NelaTpl : racer == 4 ? g.ViperTpl : racer == 5 ? g.ScreeTpl : racer == 8 ? g.WormmasterTpl : racer == 10 ? g.ElarimTpl : g.MachinistTpl;
                    bool upright = racer >= 8;
                    var sb = Astride(g, racer, tpl, root, Clone, "sitting_idle", upright ? 14f : 18f, out _);
                    // the Wormmaster's arms don't reach the Scrambler's bar (43 cm short in the first check run): his hands rest in his lap
                    // on the stand-in, never stretched at the grips - his own sled (Dan's OK) puts the controls in his reach
                    if (racer == 8 && sb != null) foreach (var rd in sb.transform.parent.GetComponentsInChildren<GcSevenRider>(true)) { rd.GripL = null; rd.GripR = null; }
                    break;
                }
                case 7:
                {
                    // QF64 (2): Panther, small, curled in a cat-bed racer - for now a smaller copy of Duchess's racer #8 (his own pod after Dan's OK)
                    var car = Clone(g.RacerTpl, "PantherPod");
                    var cat = Clone(g.PantherTpl, "Panther");
                    if (car != null) car.transform.localScale = Vector3.one * PantherPodScale;
                    if (car != null && cat != null)
                    {
                        var seat = Deep(car.transform, "DuchessSeat");
                        if (seat != null) { cat.transform.SetParent(seat, false); cat.transform.localPosition = Vector3.zero; cat.transform.localRotation = Quaternion.identity; cat.transform.localScale = Vector3.one * (1f / PantherPodScale) * PantherSize; }
                        cat.AddComponent<GcCatRider>();
                    }
                    break;
                }
                case 9:
                {
                    // QF64 (7): the Bridge Crew - the Worker steers at the front, the Caretaker rides behind her (hands on the saddle's sides,
                    // working the boost) on one machine: for now the Scrambler jet stretched to two seats (their tandem after Dan's OK)
                    var bike = Astride(g, racer, g.WorkerTpl, root, Clone, "sitting_idle", 16f, out var seat);
                    var back = Clone(g.CaretakerTpl, "Caretaker");
                    if (bike != null && seat != null && back != null)
                    {
                        float k = bike.transform.localScale.x / ScramblerFit;
                        bike.transform.localScale = new Vector3(bike.transform.localScale.x, bike.transform.localScale.y, bike.transform.localScale.z * TandemStretch);
                        Transform Pt(string n, Vector3 world) { var x = new GameObject(n).transform; x.SetParent(seat.parent, true); x.position = world; x.rotation = seat.rotation; return x; }
                        var fw = seat.forward; var up = seat.up; var rt = seat.right;
                        var s2 = Pt("Seat2", seat.position - fw * TandemGap * k + up * 0.06f * k);
                        var an = back.GetComponentInChildren<Animator>();
                        if (an != null)
                        {
                            var rd = an.gameObject.AddComponent<GcSevenRider>(); rd.K = k; rd.Who = "the Caretaker"; rd.KneeWidth = 0.26f; rd.Tuck = 8f; rd.Pose = "sitting_idle";
                            rd.Seat = s2; rd.GripL = Pt("Grip2L", s2.position - rt * 0.26f * k + fw * 0.12f * k + up * 0.04f * k); rd.GripR = Pt("Grip2R", s2.position + rt * 0.26f * k + fw * 0.12f * k + up * 0.04f * k);
                            rd.FootL = Pt("Foot2L", s2.position + (fw * 0.22f - up * 0.16f - rt * 0.36f) * k); rd.FootR = Pt("Foot2R", s2.position + (fw * 0.22f - up * 0.16f + rt * 0.36f) * k);
                            rd.Root = back.transform;
                        }
                    }
                    break;
                }
                case 11:
                {
                    // QF64 (9): a young Cetacean swimming inside a glass tank on a hover chassis, steering with its fins (GcTankSwimmer: it leans
                    // into the turns, the water sloshes) - the code-built tank stands in for Dan's hover aquarium until he approves it
                    var tank = Clone(g.TankTpl, "HoverAquarium");
                    var whale = Clone(g.CetaceanTpl, "YoungCetacean");
                    if (tank != null && whale != null)
                    {
                        var inside = Deep(tank.transform, "SwimSpace");
                        if (inside != null) { whale.transform.SetParent(inside, false); whale.transform.localPosition = Vector3.zero; whale.transform.localRotation = Quaternion.identity; }
                        var sw = whale.GetComponent<GcTankSwimmer>() ?? whale.AddComponent<GcTankSwimmer>(); sw.Water = Deep(tank.transform, "Water");
                    }
                    break;
                }
                case 6:
                {
                    // QF37: Ratwing in the Jetstream's open cockpit (was Juniper) - seated, wings folded along his sides, claws on the controls
                    var jet = Clone(g.JetTpl, "Jetstream");
                    var rw = Clone(g.RatwingTpl, "Ratwing");
                    if (jet != null && rw != null)
                    {
                        var rd = rw.GetComponent<GcRatRider>();
                        if (rd != null) { rd.Seat = Deep(jet.transform, "CatSeat"); rd.Jet = jet.transform; }
                    }
                    break;
                }
                default:
                {
                    var rig = Clone(g.RigTpl, "DrillRig");
                    // his rig's floor dust and exhaust are for hovering over rock in the finale - at racing speed they would trail a white
                    // cloud across the track: off here (the hover glow below stays)
                    var tr = rig != null ? rig.GetComponentInChildren<TunnelerRig>() : null; if (tr != null) tr.ThrustersOn = false;
                    break;
                }
            }
            if (!ghost)
            {
                // a soft round pool of white light on the road under it (additive, a soft dot - never a slab); QF64: sized to the vehicle's footprint
                float gw = 2.0f, gl = 3.2f;
                if (own != null) { var rs = root.GetComponentsInChildren<Renderer>(true); if (rs.Length > 0) { var b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds); var sz = root.InverseTransformVector(b.size); gw = Mathf.Clamp(Mathf.Abs(sz.x) * 1.1f, 1.2f, 2.8f); gl = Mathf.Clamp(Mathf.Abs(sz.z) * 0.8f, 1.2f, 4.4f); } }
                var glow = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(glow.GetComponent<Collider>()); glow.name = "HoverGlow"; glow.transform.SetParent(root, false);
                glow.transform.localPosition = new Vector3(0f, -0.4f, 0f); glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); glow.transform.localScale = new Vector3(gw, gl, 1f);
                glow.GetComponent<Renderer>().sharedMaterial = g.HoverMat; glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                root.gameObject.AddComponent<GcEngineAudio>().Racer = racer;   // QF65 (Dan): its own engine sound
            }
            return root;
        }
        /// <summary>Round 22: 7's standing height (the riders' sizes are taken against it) and the Scrambler jet's scale for a 7-sized rider
        /// (the model's own size: a 7-sized rider reaches its grips 0.66 m from the hips sitting a little taller than on her bike;
        /// 1.2x, 7's bike's reach, made every rider look small, flat on an oversized tank).</summary>
        public const float SevenHeight = 1.75f, ScramblerFit = 1.0f;
        /// <summary>QF64: Panther's stand-in pod (Duchess's racer at this size) and his size in it; the Bridge Crew's tandem stand-in (the
        /// Scrambler stretched, the Caretaker's saddle this far behind the Worker's, x the rider scale).</summary>
        public const float PantherPodScale = 0.72f, PantherSize = 1.05f, TandemStretch = 1.35f, TandemGap = 0.62f;

        /// <summary>QF64 (Dan approved the Meshy models): a racer on their own vehicle - the rider seated on its measured points (humanoids in
        /// 7's riding pose, GcSevenRider; Panther curled in his pod, GcCatRider; Ratwing in the jet's cockpit, GcRatRider), the Tunneler
        /// standing at his rig's levers, the young Cetacean swimming in the aquarium's glass tank (GcTankSwimmer), the Bridge Crew on both
        /// of the tandem's seats.</summary>
        static void MakeOwn(GcGame g, int racer, Transform root, GameObject ownTpl, System.Func<GameObject, string, GameObject> clone)
        {
            var veh = clone(ownTpl, "Own_" + GcStats.Of(racer).Racer.Replace(' ', '_')); if (veh == null) return;
            var vt = veh.transform;
            float H(int i) => i < g.RiderHeight.Length && g.RiderHeight[i] > 0.5f ? g.RiderHeight[i] : 1.75f;
            void Humanoid(GameObject tpl, string name, float k, float tuck, string sfx)
            {
                var rider = clone(tpl, name); if (rider == null) return;
                var an = rider.GetComponentInChildren<Animator>();
                if (an != null && an.avatar != null && an.avatar.isHuman)
                {
                    var rd = an.gameObject.AddComponent<GcSevenRider>(); rd.K = k; rd.Who = name; rd.KneeWidth = 0.24f; rd.Tuck = tuck; rd.Pose = "sitting_idle";
                    rd.Seat = Deep(vt, "Seat" + sfx); rd.GripL = Deep(vt, "Grip" + sfx + "L"); rd.GripR = Deep(vt, "Grip" + sfx + "R"); rd.FootL = Deep(vt, "Foot" + sfx + "L"); rd.FootR = Deep(vt, "Foot" + sfx + "R");
                    rd.Root = rider.transform;
                    var sr = rider.GetComponentInChildren<ScreeRig>(); if (sr != null) sr.Brace = 1f;
                }
                else { var seat = Deep(vt, "Seat" + sfx); if (seat != null) { rider.transform.SetParent(seat, false); rider.transform.localPosition = Vector3.zero; rider.transform.localRotation = Quaternion.identity; } }
            }
            switch (racer)
            {
                case 2:
                {
                    // his figure from the old rig's template, standing at the new rig's levers (the old rig itself is not used)
                    var old = clone(g.RigTpl, "OldRig"); var tun = old != null ? Deep(old.transform, "Tunneler") : null; var stand = Deep(vt, "Stand");
                    if (tun != null && stand != null)
                    {
                        // QF65 (Dan): he faces his drill - the old rig's turn had him at the levers backwards
                        tun.SetParent(stand, true); tun.localPosition = Vector3.zero; tun.rotation = Quaternion.LookRotation(vt.forward, vt.up);
                        // standing at the levers he is brought to TunnelerStand tall (the old rig's scale made him twice the rig's height)
                        var trs = tun.GetComponentsInChildren<Renderer>(true);
                        if (trs.Length > 0) { var b = trs[0].bounds; foreach (var rr in trs) b.Encapsulate(rr.bounds); float h = vt.InverseTransformVector(Vector3.up * b.size.y).magnitude; if (h > 0.3f) tun.localScale *= TunnelerStand / h; }
                    }
                    if (old != null) Object.Destroy(old);
                    break;
                }
                case 3: Humanoid(g.NelaTpl, "Nela", H(3) / SevenHeight, 12f, ""); break;
                case 4: Humanoid(g.ViperTpl, "Viper", H(4) / SevenHeight, 20f, ""); break;
                case 5: Humanoid(g.ScreeTpl, "Scree", H(5) / SevenHeight, 30f, ""); break;
                // QF65 (Dan): seated back in his throne (not standing on its step), the sled brought up to his size, hands on the side consoles
                case 8: vt.localScale *= WormSledScale; Humanoid(g.WormmasterTpl, "Wormmaster", H(8) / SevenHeight, 4f, ""); break;
                case 10: Humanoid(g.ElarimTpl, "Elarim", H(10) / SevenHeight, 8f, ""); break;
                case 12: Humanoid(g.MachinistTpl, "Machinist", H(12) / SevenHeight, 8f, ""); break;
                case 9:
                    // QF65 (Dan): their heads stood out through the canopy - the tandem up to their size, the crew leaning into the ride
                    vt.localScale *= TandemScale;
                    Humanoid(g.WorkerTpl, "Worker", H(9) * CrewScale / SevenHeight, 24f, "");
                    Humanoid(g.CaretakerTpl, "Caretaker", H(9) * 1.05f * CrewScale / SevenHeight, 20f, "2");
                    break;
                case 6:
                {
                    var rw = clone(g.RatwingTpl, "Ratwing"); var rd = rw != null ? rw.GetComponent<GcRatRider>() : null;
                    if (rd != null) { rd.Seat = Deep(vt, "CatSeat"); rd.Jet = vt; }
                    break;
                }
                case 7:
                {
                    var cat = clone(g.PantherTpl, "Panther"); var seat = Deep(vt, "DuchessSeat");
                    if (cat != null && seat != null) { cat.transform.SetParent(seat, false); cat.transform.localPosition = Vector3.zero; cat.transform.localRotation = Quaternion.identity; cat.transform.localScale = Vector3.one * PantherSize; cat.AddComponent<GcCatRider>(); }
                    break;
                }
                case 11:
                {
                    var whale = clone(g.CetaceanTpl, "YoungCetacean"); var inside = Deep(vt, "SwimSpace");
                    if (whale != null && inside != null)
                    {
                        whale.transform.SetParent(inside, false); whale.transform.localPosition = Vector3.zero; whale.transform.localRotation = Quaternion.identity; whale.transform.localScale = Vector3.one * WhaleInTank;
                        var sw = whale.GetComponent<GcTankSwimmer>() ?? whale.AddComponent<GcTankSwimmer>(); sw.Water = Deep(vt, "Water");
                    }
                    break;
                }
            }
        }
        /// <summary>QF64: the young Cetacean's size in Dan's aquarium (its tank is 1.28 m across inside: the 2.0 m whale's 1.44 m flippers
        /// at 0.75 = 1.08 m, clear of the glass with its lean).</summary>
        public const float WhaleInTank = 0.75f;
        /// <summary>QF65: the Wormmaster's sled at his 2.3 m size; the Bridge Crew's tandem and the crew sized so their heads clear its canopy.</summary>
        public const float WormSledScale = 1.2f, TandemScale = 1.3f, CrewScale = 0.9f;
        /// <summary>QF64: the Tunneler's height standing at his own rig's levers.</summary>
        public const float TunnelerStand = 2.1f;

        /// <summary>A rider astride the Scrambler jet sized to them (Round 22's rule): returns the bike, its saddle.</summary>
        static GameObject Astride(GcGame g, int racer, GameObject tpl, Transform root, System.Func<GameObject, string, GameObject> clone, string pose, float tuck, out Transform seat)
        {
            seat = null;
            float h = racer < g.RiderHeight.Length && g.RiderHeight[racer] > 0.5f ? g.RiderHeight[racer] : 1.75f, k = h / SevenHeight;
            var bike = clone(g.ScramblerTpl, "Scrambler"); if (bike != null) bike.transform.localScale = Vector3.one * ScramblerFit * k;
            var rider = clone(tpl, GcStats.Of(racer).Racer);
            if (bike == null) return null;
            seat = Deep(bike.transform, "Seat");
            if (rider == null) return bike;
            var an = rider.GetComponentInChildren<Animator>();
            if (an != null && an.avatar != null && an.avatar.isHuman)
            {
                var rd = an.gameObject.AddComponent<GcSevenRider>(); rd.K = k; rd.Who = GcStats.Of(racer).Racer; rd.KneeWidth = 0.24f; rd.Tuck = tuck; rd.Pose = pose;   // upright on the saddle, leaning in a little (7's racing tuck curled the Machinist's long spine out of sight)
                rd.Seat = seat; rd.GripL = Deep(bike.transform, "GripL"); rd.GripR = Deep(bike.transform, "GripR"); rd.FootL = Deep(bike.transform, "FootL"); rd.FootR = Deep(bike.transform, "FootR");
                rd.Root = rider.transform;
                var sr = rider.GetComponentInChildren<ScreeRig>(); if (sr != null) sr.Brace = 1f;   // the Scree's lower arms forward along the tank
            }
            else if (seat != null) { rider.transform.SetParent(seat, true); rider.transform.localPosition = Vector3.zero; rider.transform.localRotation = Quaternion.identity; }   // a generic rig (the Wormmaster if his avatar isn't human): standing on the saddle
            return bike;
        }
        public static Transform Deep(Transform t, string name) { foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c; return null; }
    }
}
