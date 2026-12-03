using UnityEngine;

namespace Seven
{
    /// <summary>
    /// Round 15 — Chapter "Mars — The Divided Kingdoms" (Docs/CHAPTER_MARS.md): every number of the level in one place, for
    /// the builder (FightDemoBuilderMars) and the game (MarsDirector).
    /// An immense pale plain cut by walls, trenches and elevated roads; a deep ravine runs north-south through it (x -50..50,
    /// floor <see cref="FloorY"/>). The west bank: the landing site, the Reptilian settlement (main street, market, side
    /// streets), the checkpoint at the main crossing (the barrier, the stranded supply transport, the guard, the worker) and
    /// Viper's elevated platform. Under the main crossing: the old maintenance route down the west wall, across the ravine
    /// floor (a broken causeway, a sheltered passage, broad riding sections, lookouts) and up the east wall to its service
    /// gate. The east bank: the caretaker's post, the rim road north to the shared mechanism overlooking the temple and the
    /// east control. North in the ravine the temple stands on a central island of stone, older than everything round it;
    /// the ancient bridge's two spans (misaligned until section 6) join it to the west bluff (the west control, the pier
    /// walk) and the east bluff. Two fortress cities stand far off on either side (silhouettes in the haze).
    /// Riding = the bike zones (<see cref="BikeZone"/>); on foot = every enabled zone. Zones overlap >= 0.6 m where they join.
    /// </summary>
    public static class MarsLayout
    {
        public const float FloorY = -22f;                 // the ravine floor
        public const float RavineX = 50f;                 // the ravine's walls at x = +-50
        public const float SaucerHover = 3.35f;           // the shared design (CLAUDE.md "Saucer — fixed design")

        // ---- arrival
        public static readonly Vector3 SaucerAt = new Vector3(-205f, 0f, 0f);
        public static readonly Vector3 SevenDown = new Vector3(-205f, 0f, 0f);
        public static readonly Vector3 BikeDown = new Vector3(-196f, 0f, 6f);
        public static readonly Vector3[] ToCheckpoint = { new Vector3(-176f, 0f, 0f), new Vector3(-146f, 0f, 0f), new Vector3(-120f, 0f, 0f), new Vector3(-94f, 0f, 0f), new Vector3(-72f, 0f, 0f) };

        // ---- the settlement (west bank) and the checkpoint
        public static readonly Vector3 MarketAt = new Vector3(-120f, 0f, 0f);
        public static readonly Vector3 CheckStop = new Vector3(-70f, 0f, 2f);          // she stops the bike here (section 2)
        public static readonly Vector3 GuardAt = new Vector3(-55.5f, 0f, -2.5f);
        public static readonly Vector3 WorkerAt = new Vector3(-60.5f, 0f, 5.5f);
        public static readonly Vector3 TransportAt = new Vector3(-57.5f, 0f, 3.2f);    // the stranded supply transport behind the barrier
        public static readonly Vector3 BarrierAt = new Vector3(-51f, 0f, 0f);         // the closed barrier across the bridge head
        public static readonly Vector3 PlatformAt = new Vector3(-44f, 0f, 0f);        // Viper's elevated platform (rises to PlatformTop)
        public const float PlatformTop = 7.5f;

        // ---- the maintenance route (section 4) - down the west wall, across the floor, up the east wall
        public static readonly Vector3[] Maint =
        {
            new Vector3(-55.4f, -0.6f, -16f), new Vector3(-55.4f, -10f, -34f), new Vector3(-56f, FloorY, -62f), new Vector3(-34f, FloorY, -72f),
            new Vector3(-12f, FloorY, -67f), new Vector3(12f, FloorY, -67f), new Vector3(30f, FloorY, -67.25f), new Vector3(46f, FloorY, -68f),   // QF46: straight through one bay of the arcade (its columns stand at x 18.5 / 41.5, z -64, -70.5, -77 ...) and clear of the bank's corner (50, -72): the bike hung up on both
            new Vector3(56f, FloorY, -62f), new Vector3(56f, -10f, -34f), new Vector3(58f, 0f, -16f),
        };
        // QF18 (10, 12a): both ramps run from the bank top down to RampFootZ, then a flat landing RampLanding m long opens onto the floor
        public const float RampFootZ = -56f, RampLanding = 16f;
        // QF18 (11): the channel down the middle of the ravine floor (x -7..7, ChannelDepth deep, z ChannelZ0..ChannelZ1)
        public const float ChannelZ0 = -300f, ChannelZ1 = 110f, ChannelDepth = 4f;
        // QF18 (11): the drawbridge - raised and chained by one kingdom during the division; hinged on the west abutment
        public static readonly Vector3 DrawHinge = new Vector3(-7.3f, FloorY, -67f);
        public const float DrawLen = 14.6f, DrawWidth = 7f, DrawRaisedDeg = 74f;
        public static readonly Vector3 DrawTower = new Vector3(-12.5f, FloorY, -73.5f);         // the winding tower (the chain's pulley on top, the drum at its foot)
        public const float DrawPulleyH = 15f;
        public static readonly Vector3 DrawPulleyOff = new Vector3(2.6f, DrawPulleyH, 1.0f), DrawDrumOff = new Vector3(2.6f, 1.0f, 1.0f);
        public static readonly Vector3 DrawLock = new Vector3(-9.9f, FloorY + 1.35f, -71.55f);   // the lock clamped on the drum (TK)
        public static readonly Vector3 CausewaySlabRest = DrawLock;
        public static readonly Vector3 RampEntryW = new Vector3(-55.4f, 0f, -4f), RampEntryE = new Vector3(55.2f, 0f, -5f);   // QF18: in line with the ramps' gateways                               // (old name: the TK target)
        public static readonly Vector3 CausewayGap = new Vector3(0f, FloorY, -67f);            // the broken causeway over the channel
        public static readonly Vector3 CausewayStop = new Vector3(-14f, FloorY, -67f);
        public const float SlabTkRange = 15f;
        public static readonly Vector3[] Lookouts = { new Vector3(-40f, FloorY, -85f), new Vector3(40f, FloorY, -86f) };   // clear stopping points
        // QF18 (12): the service gate at the east ramp's top (a 7 m gateway), its power line down the ramp's inner wall, cut at GateBreakZ
        public static readonly Vector3 ServiceGateAt = new Vector3(55.2f, 0f, -12.6f);
        public const float GateSpan = 7f, GateBreakZ = -40f;
        public static readonly Vector3 GateBreak = new Vector3(59.72f, -12.6f, GateBreakZ);          // the cut (the joint, ~1.3 m above the ramp)
        public static readonly Vector3 GateBreakView = new Vector3(55.5f, -13.9f, GateBreakZ - 1.5f); // where she stands to pull the ends together
        public static readonly Vector3 ServiceGatePanel = GateBreakView;
        public static readonly Vector3 CaretakerAt = new Vector3(63f, 0f, -2f);
        public static readonly Vector3 EastStop = new Vector3(60f, 0f, -8f);

        // ---- the shared door (section 5) and the two controls (section 6)
        public static readonly Vector3 MechanismAt = new Vector3(60f, 0f, 122f);               // overlooking the temple
        public static readonly Vector3 MechanismView = new Vector3(64f, 0f, 118f);
        public static readonly Vector3 WestControl = new Vector3(-60f, 0f, 152f);
        public static readonly Vector3 EastControl = new Vector3(60f, 0f, 152f);
        public static readonly Vector3 RelayWest = new Vector3(-64f, 0f, 104f);                // ride to it, X: reconnect
        // QF18 (16): the pier walk - steps down the outside of the bank wall north of the west span, a ledge walk along the
        // wall under it; the conduit runs along the wall (y -3) and its displaced section lies on the walk under the span
        // QF44 (4): the carved steps now END BROKEN at z PierStairZ0 (y PierStairBotY); below them the traversal under the old bridge
        // (Chapter 1's moves): hang + drop onto ledge 1, a jump up to the carved frieze and a shimmy south over the gap where the ledge has
        // fallen away, let go onto ledge 2, a jump east across the gap onto the old pier's foot, up the pier's handholds (a wall climb) onto
        // its cap - the loose conduit section is lying there; telekinesis puts it back into its sockets on the bluff wall. The way back =
        // the old steps up from the pier cap (their grille opens from below).
        public const float PierStairZ0 = 165.0f, PierStairZ1 = 169.4f, PierWalkZ0 = 157.6f, PierStairBotY = -2.0f;
        public const float LedgeY = -4.4f, Ledge1Z0 = 162.4f, Ledge2Z1 = 160.8f, PierX0 = -45.8f, PierFaceX = -43.0f, PierX1 = -40.4f, PierCapY = -1.6f, PierZ0 = 157.0f, PierZ1 = 161.0f, BackStairZ1 = 169.6f;
        public static readonly Vector3 PierConduit = new Vector3(-50.3f, -3.0f, 157.4f);             // installed (along the wall, axis z)
        public static readonly Vector3 PierConduitRest = new Vector3(-41.75f, -1.36f, 159.7f);       // QF44 (4): knocked loose onto the old pier's cap
        public static readonly Quaternion PierConduitRestRot = Quaternion.Euler(3f, 63f, 8f);
        public static readonly Vector3 PierWalkTop = new Vector3(-53f, 0f, 171f);
        public static readonly Vector3 PierStairTop = new Vector3(-48.7f, 0f, 170.4f);               // the section's start (a fall returns her here)
        public static readonly MoonTraversal.Ledge BrokenStairLip = new MoonTraversal.Ledge { Name = "the broken stair's end", A = new Vector3(-49.45f, PierStairBotY, PierStairZ0), B = new Vector3(-47.9f, PierStairBotY, PierStairZ0), Fwd = Vector3.forward };
        public static readonly MoonTraversal.HangDown BrokenStairDown = new MoonTraversal.HangDown { Name = "the broken stair", Spot = new Vector3(-48.7f, PierStairBotY, PierStairZ0 + 0.45f), Radius = 0.75f, Ledge = BrokenStairLip };
        public static readonly MoonTraversal.JumpGrab BrokenStairGrab = new MoonTraversal.JumpGrab { Name = "back up to the broken stair", From = new Vector3(-48.7f, LedgeY, PierStairZ0 - 0.45f), Radius = 0.8f, Ledge = BrokenStairLip };
        public static readonly MoonTraversal.Ledge Frieze = new MoonTraversal.Ledge { Name = "the carved frieze under the bridge", A = new Vector3(-49.95f, LedgeY + 2.4f, 163.4f), B = new Vector3(-49.95f, LedgeY + 2.4f, 160.3f), Fwd = Vector3.left, ClimbFrom = 99f, ClimbTo = -1f };
        public static readonly MoonTraversal.JumpGrab FriezeGrab1 = new MoonTraversal.JumpGrab { Name = "the frieze (from ledge 1)", From = new Vector3(-49.4f, LedgeY, 163.1f), Radius = 0.75f, Ledge = Frieze };
        public static readonly MoonTraversal.JumpGrab FriezeGrab2 = new MoonTraversal.JumpGrab { Name = "the frieze (from ledge 2)", From = new Vector3(-49.4f, LedgeY, 160.45f), Radius = 0.6f, Ledge = Frieze };
        public static readonly MoonTraversal.JumpLink PierGap = new MoonTraversal.JumpLink { Name = "the gap to the old pier", From = new Vector3(-48.05f, LedgeY, 158.8f), To = new Vector3(-45.35f, LedgeY, 158.8f), Radius = 0.85f, KeepLateral = true, LateralClamp = new Vector2(157.9f, 159.7f) };
        public static readonly MoonTraversal.JumpLink PierGapBack = new MoonTraversal.JumpLink { Name = "the gap back from the pier", From = new Vector3(-45.35f, LedgeY, 158.8f), To = new Vector3(-48.05f, LedgeY, 158.8f), Radius = 0.7f, KeepLateral = true, LateralClamp = new Vector2(157.9f, 159.7f) };
        public static readonly MoonTraversal.Ledge PierLip = new MoonTraversal.Ledge { Name = "the old pier's cap", A = new Vector3(PierFaceX, PierCapY, 158.0f), B = new Vector3(PierFaceX, PierCapY, 160.0f), Fwd = Vector3.right };
        public static readonly MoonTraversal.WallClimb PierClimb = new MoonTraversal.WallClimb { Name = "the old pier's handholds", Base = new Vector3(PierFaceX - 0.3f, LedgeY, 159.0f), Radius = 0.8f, Ledge = PierLip, Cycles = 1 };
        public static readonly MoonTraversal.HangDown PierDown = new MoonTraversal.HangDown { Name = "down off the pier", Spot = new Vector3(PierFaceX + 0.45f, PierCapY, 159.0f), Radius = 0.7f, Ledge = PierLip };
        public static readonly Vector3 PierGrille = new Vector3(-41.7f, PierCapY, PierZ1 - 0.2f);    // the old steps' grille (opens from below)
        public static readonly Vector3 PierConduitView = new Vector3(-42.6f, PierCapY, 158.4f);      // QF44 (4): on the pier cap, where she lifts it back
        public static readonly Vector3 SwingSegment = new Vector3(-36f, -1f, 150f);           // "Not that one!" - the span section that moves
        public static readonly Vector3 FaceAt = new Vector3(-270f, 0f, 480f);                  // QF18 (21): the Cydonia mesa (reads as a face from above)
        public static readonly Vector3 ViperHornAt = new Vector3(-66f, 0f, 160f);                // QF18 (17): his loudspeaker mast by the west control
        public static readonly Vector3[] JammerFrom = { new Vector3(-80f, 6f, 176f), new Vector3(-44f, 7f, 182f), new Vector3(-86f, 5f, 136f) };

        // ---- the temple approach + the encounter (section 7) - the island plaza
        public static readonly Vector3 IslandC = new Vector3(0f, 0f, 150f);
        public const float SpanZ0 = 146f, SpanZ1 = 154f;                                         // both spans: z 146..154
        public static readonly Vector3 SpanWestFoot = new Vector3(-46f, 0f, 150f), SpanEastFoot = new Vector3(46f, 0f, 150f);
        public static readonly Vector3 ViperBlocks = new Vector3(0f, 0f, 165f);                // in front of the temple entrance
        public static readonly Vector3 ArenaEntry = new Vector3(-18f, 0f, 150f);
        public static readonly Vector3[] Pylons = { new Vector3(-12f, 0f, 129f), new Vector3(14f, 0f, 132f), new Vector3(12f, 0f, 160f) };
        public static readonly Vector3 FallenWalk = new Vector3(14f, 0f, 146.5f);              // a walkway section to lift into place (TK)
        public static readonly Vector3 FallenWalkRest = new Vector3(19.5f, -1.4f, 141f);
        public const float SlideGateZ = 143f;                                                    // the moving section (timing)

        // ---- the temple (sections 8-10)
        public static readonly Vector3 TempleDoor = new Vector3(0f, 0f, 170f);
        /// <summary>QF50 (17): the old gatehouse at the plaza's east edge - a stone bay (inside x 16.8..21, z 143.4..148.6, 3.8 m high) whose
        /// portcullis (the plane x = GateX) still drops. Viper ends the fight inside it.</summary>
        public static readonly Vector3 GateCell = new Vector3(19.1f, 0f, 146f);
        public const float GateX = 16.9f, GateZ0 = 143.4f, GateZ1 = 148.6f, GateTop = 3.8f, GateRaised = 3.5f;
        public static readonly Vector3 SymbolWall = new Vector3(0f, 2.6f, 189.6f);
        public const float SymbolApart = 2.6f;                                                    // QF44 (8): each kingdom's mark this far either side
        public static readonly Vector3 RuneAt = new Vector3(0f, 1.25f, 183f);
        public static readonly Vector3 RuneView = new Vector3(0f, 0f, 180.4f);
        public static readonly Vector3 DisplayAt = new Vector3(-6.5f, 1.8f, 184f);

        // ---- the ride back (section 11)
        public static readonly Vector3[] Back = { new Vector3(-30f, 0f, 150f), new Vector3(-60f, 0f, 120f), new Vector3(-60f, 0f, 92f), new Vector3(-64f, 0f, 30f), new Vector3(-80f, 0f, 0f), new Vector3(-130f, 0f, 0f), new Vector3(-190f, 0f, 2f) };
        public static readonly Vector3 TransportCrossFrom = new Vector3(-62f, 0f, -1f), TransportCrossTo = new Vector3(66f, 0f, -1f);
        public static readonly Vector3 HomeStop = new Vector3(-196f, 0f, 6f);

        // ---- zones (order matters: the first zone containing a point gives its height)
        public struct ZoneDef { public string Name; public float X0, Z0, X1, Z1, Y0, Y1; public int Axis; public bool On, Bike; }
        static ZoneDef R(string n, float x0, float z0, float x1, float z1, float y, bool bike = true, bool on = true) => new ZoneDef { Name = n, X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Y0 = y, Y1 = y, Axis = 0, On = on, Bike = bike };
        /// <summary>A ramp: y0 at the low end of its axis (x or z), y1 at the high end.</summary>
        static ZoneDef S(string n, float x0, float z0, float x1, float z1, float y0, float y1, int axis, bool bike = true, bool on = true) => new ZoneDef { Name = n, X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Y0 = y0, Y1 = y1, Axis = axis, On = on, Bike = bike };
        public static readonly ZoneDef[] Zones =
        {
            // the temple, the island plaza and the spans (raised over the ravine)
            R("TempleHall", -9f, 169f, 9f, 191f, 0f, false, false),
            R("TempleSteps", -6f, 162f, 6f, 169.8f, 0f, false),
            // QF17 (1): the plaza is one open arena for Viper's fight (and after it) - the lanes below stay for old saves
            R("Arena", -21f, 124f, 21f, 168f, 0f, false),
            // the encounter's three lanes (low ancient walls between them, gaps = gates): west, centre (split by Viper's
            // barrier), east (split by a broken strip the fallen walkway section bridges once she lifts it back)
            R("PlazaW", -21f, 124f, -7f, 168f, 0f, false),
            R("PlazaC_S", -6.4f, 124f, 6.4f, 150f, 0f, false),
            R("CentreBarrier", -6.4f, 149.4f, 6.4f, 151.6f, 0f, false),  // Viper's barrier across the centre lane (open = on)
            R("PlazaC_N", -6.4f, 151f, 6.4f, 168f, 0f, false),
            R("PlazaE_S", 7f, 124f, 21f, 144.5f, 0f, false),
            R("PlazaE_N", 7f, 148.5f, 21f, 168f, 0f, false),
            R("FallenWalkZ", 9f, 143.8f, 19f, 149.2f, 0f, false, false),     // the walkway section she lifts back (TK)
            R("GateWC", -7.6f, 136f, -5.8f, 140f, 0f, false),             // gaps in the low walls (Viper's barriers close them)
            R("GateCE", 5.8f, 156f, 7.6f, 160f, 0f, false),
            R("SlideGate", 5.8f, 141f, 7.6f, 145f, 0f, false),           // the moving section opens / closes it (timing)
            R("SpanW", -47.2f, SpanZ0, -20.4f, SpanZ1, 0f, true, false),    // the west span (aligned in section 6)
            R("SpanE", 20.4f, SpanZ0, 47.2f, SpanZ1, 0f, true, false),
            // the west bluff + the pier walk (on foot)
            S("PierStair", -49.75f, PierStairZ0, -47.6f, PierStairZ1, PierStairBotY, 0f, 1, false),
            // QF44 (4): the traversal under the old bridge (no zone joins the ledges: only the moves do; the gaps have nothing below = a fall)
            R("PierLedge1", -49.75f, Ledge1Z0, -47.6f, PierStairZ0, LedgeY, false),
            R("PierLedge2", -49.75f, PierWalkZ0, -47.6f, Ledge2Z1, LedgeY, false),
            R("PierFoot", PierX0, PierZ0 + 0.6f, PierFaceX, PierZ1 - 0.4f, LedgeY, false),
            R("PierCap", PierFaceX, PierZ0, PierX1, PierZ1, PierCapY, false),
            S("PierBackStair", PierFaceX, PierZ1 - 0.6f, PierX1, BackStairZ1, PierCapY, 0f, 1, false, false),     // opens from below (the grille)
            R("PierBackTop", -48.2f, BackStairZ1 - 0.6f, PierX1, PierStairZ1 + 2.6f, 0f, false, false),
            R("PierTop", -56f, 167.4f, -47.6f, PierStairZ1 + 2.6f, 0f, false),          // overlaps the west bluff (ends z 168) by 0.6 m
            R("SpanHeadW", -55f, 145f, -46.6f, 155f, 0f),
            R("SpanHeadE", 46.6f, 145f, 55f, 155f, 0f),
            R("WestBluff", -78f, 136f, -54f, 168f, 0f),
            R("WestRim", -76f, 4f, -56f, 137f, 0f),
            R("EastBluff", 54f, 136f, 78f, 168f, 0f),
            R("EastRim", 56f, 4f, 76f, 137f, 0f),
            R("Overlook", 50f, 108f, 76f, 132f, 0f),
            // the maintenance route (down the west wall, the ravine floor, up the east wall)
            S("MaintRampW", -60f, RampFootZ, -50f, -11f, FloorY, 0f, 1),
            R("MaintLandW", -60f, RampFootZ - RampLanding, -49.4f, RampFootZ + 0.6f, FloorY),
            R("FloorW", -50f, -92f, -7f, -59.4f, FloorY),          // QF18 (13): ends at the bank wall (it overhung 0.6 m into it)
            R("Causeway", -8f, -70f, 8f, -64f, FloorY, true, false),      // the broken causeway (the slab, section 4)
            R("FloorE", 7f, -92f, 50f, -59.4f, FloorY),
            S("MaintRampE", 50f, RampFootZ, 60f, -12.6f, FloorY, 0f, 1),
            R("MaintLandE", 49.4f, RampFootZ - RampLanding, 60f, RampFootZ + 0.6f, FloorY),
            R("ServiceGateZ", 52.1f, -13.6f, 58.3f, -10.6f, 0f, true, false),     // the east service gate (opened from its panel)
            // the banks: the checkpoint plazas, the roads, the settlement, the landing site
            R("CheckW", -70f, -12f, -51.6f, 12f, 0f),
            R("Bridge", -52f, -4.5f, 52f, 4.5f, 0f, true, false),        // the main crossing (barred until the ride back)
            R("CheckE", 51.6f, -12f, 70f, 12f, 0f),
            R("EastRoad", 68f, -6f, 150f, 6f, 0f),
            R("Market", -136f, -16f, -104f, 16f, 0f),
            R("StreetN", -126f, 14f, -114f, 40f, 0f),
            R("StreetS", -146f, -40f, -134f, -4.5f, 0f),
            R("WestRoad", -184f, -6f, -68f, 6f, 0f),
            R("Landing", -232f, -26f, -182f, 26f, 0f),
        };
        public static bool IsBikeZone(string name) { foreach (var z in Zones) if (z.Name == name) return z.Bike; return false; }
        /// <summary>Is a point on one of the zones the bike may use?</summary>
        public static bool BikeZone(Vector3 p, float pad = 0.6f)
        {
            foreach (var z in Ground.Zones) if (z.Enabled && z.Contains(p.x, p.z, pad) && IsBikeZone(z.Name)) return true;
            return false;
        }
        public static string ZoneAt(Vector3 p) => Ground.ZoneName(p.x, p.z) ?? "-";

        // ---- the checkpoints (Continue / Scene Select)
        public const int CpArrival = 0, CpCrossing = 1, CpMaint = 2, CpSharedDoor = 3, CpControls = 4, CpViper = 5, CpTemple = 6, CpReturn = 7, CpHome = 8, CpDone = 9;
        public static readonly string[] CpNames =
        {
            "Mars: arrival", "Mars: the crossing + Viper", "Mars: the maintenance route", "Mars: the shared door", "Mars: the two controls",
            "Mars: Viper's intervention", "Mars: the temple + the vision", "Mars: the ride back", "Mars: aboard - the debrief + the choice", "Mars: done",
        };
    }
}
