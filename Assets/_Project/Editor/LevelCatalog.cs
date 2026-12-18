using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// All playable maps. Add a level here and the builder emits its scene, navigation
    /// validation, build settings entry and level-select row.
    /// </summary>
    public static class LevelCatalog
    {
        private static readonly Vector2 RelayPosition = new Vector2(36.5f, 28.5f);
        private static readonly Vector2 GatePosition = new Vector2(37.5f, 5f);
        private static readonly Vector2 GateApproach = new Vector2(36.1f, 5f);

        public static IReadOnlyList<LevelDefinition> All { get; } = new List<LevelDefinition>
        {
            BuildQuarantineRun(),
            BuildTriageWard(),
            BuildDeadMarket(),
            BuildTransitHub(),
            BuildBlackArchive()
        }.AsReadOnly();

        public static int Count => All.Count;

        private static Vector2 P(float x, float y)
        {
            return new Vector2(x, y);
        }

        private static Color C(float r, float g, float b, float a = 1f)
        {
            return new Color(r, g, b, a);
        }

        /// <summary>Map blocks are authored top row first for readability; runtime rows are bottom first.</summary>
        private static string[] TopFirst(string rows)
        {
            var list = new List<string>();
            foreach (string raw in rows.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.Length > 0)
                {
                    list.Add(line);
                }
            }

            list.Reverse();
            return list.ToArray();
        }

        // ------------------------------------------------------------------
        // 01 — QUARANTINE RUN (original level, geometry and tuning unchanged)
        // ------------------------------------------------------------------
        private static LevelDefinition BuildQuarantineRun()
        {
            return new LevelDefinition
            {
                sceneName = "QuarantineLevel",
                title = "QUARANTINE RUN",
                sector = "ZONE 07 // MAINTENANCE ENTRANCE",
                summary = "The original outbreak run. Learn the streets, lift the keycard, light the relay.",
                difficulty = "BASELINE",
                introBanner = "MAINTENANCE ENTRANCE  //  FIND A WAY OUT",
                hudTag = "QUARANTINE ZONE 07  //  SIGNAL RELAY",
                mapRows = TopFirst(@"
                    ############################################
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    #.............#.............#..............#
                    ######..#######..............#####..########
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #................#........#................#
                    #................#........#................#
                    #................#.##..####................#
                    #................#........#................#
                    #................####..####................#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    ####..#########..............######..#######
                    #.............#..............#.......#.....#
                    #.............#..............#.......#.....#
                    #.............#..............#.......#.....#
                    #.............#..............#.......#.....#
                    #.............#..............#.............#
                    #.............#..............#.............#
                    #.............#..............#.......#.....#
                    #.............#..............#.......#.....#
                    #.............#..............#.......#.....#
                    ############################################"),
                spawnPosition = P(3.5f, 4.5f),
                keycardPosition = P(6.5f, 29.5f),
                relayPosition = RelayPosition,
                gatePosition = GatePosition,
                gateApproach = GateApproach,
                zombieSpawns = new[]
                {
                    P(11.5f, 6.5f), P(7.0f, 16.5f), P(21.5f, 17.5f), P(24.0f, 11.5f),
                    P(16.5f, 27.5f), P(39.0f, 16.0f), P(10.0f, 27.5f), P(33.0f, 6.5f)
                },
                zombieHearing = new[] { 9.5f, 9f, 10f, 9.5f, 10.5f, 9f, 11f, 9f },
                crateCells = new[]
                {
                    new Vector2Int(16, 12), new Vector2Int(27, 12), new Vector2Int(15, 21), new Vector2Int(28, 21),
                    new Vector2Int(18, 28), new Vector2Int(24, 30), new Vector2Int(16, 6), new Vector2Int(27, 7),
                    new Vector2Int(33, 12), new Vector2Int(33, 21), new Vector2Int(8, 19), new Vector2Int(8, 20)
                },
                floors = new[]
                {
                    new FloorRegion("GroundBase", 0, 0, 44, 34, FloorTile.Street, C(.44f, .48f, .45f), -20),
                    new FloorRegion("MaintenanceFloor", 1, 1, 13, 9, FloorTile.Maintenance, C(.46f, .54f, .44f), -18),
                    new FloorRegion("SecurityFloor", 1, 24, 13, 9, FloorTile.Security, C(.62f, .68f, .7f), -17),
                    new FloorRegion("ControlFloor", 29, 24, 14, 9, FloorTile.Control, C(.42f, .54f, .62f), -17),
                    new FloorRegion("ExtractionFloor", 30, 1, 13, 9, FloorTile.Extraction, C(.64f, .68f, .68f), -17),
                    new FloorRegion("BunkerFloor", 18, 16, 8, 3, FloorTile.Corridor, C(.36f, .42f, .36f), -17),
                    new FloorRegion("NorthPlazaFloor", 15, 24, 13, 9, FloorTile.Corridor, C(.4f, .46f, .42f), -18),
                    new FloorRegion("YardStain", 18, 9, 9, 4, FloorTile.Maintenance, C(.3f, .34f, .3f), -19)
                },
                props = new[]
                {
                    new PropDef("PalletA", DecorSprite.Pallet, 12.4f, 7.2f, 1.05f, 4),
                    new PropDef("PalletB", DecorSprite.Pallet, 31.6f, 29.6f, 1.1f, 4),
                    new PropDef("PalletC", DecorSprite.Pallet, 21.5f, 12.6f, 1.0f, 4),
                    new PropDef("PapersA", DecorSprite.Papers, 5.8f, 3.1f, .78f, 3),
                    new PropDef("PapersB", DecorSprite.Papers, 9.4f, 5.6f, .7f, 3),
                    new PropDef("PapersC", DecorSprite.Papers, 33.2f, 8.4f, .8f, 3),
                    new PropDef("PapersD", DecorSprite.Papers, 5.0f, 26.2f, .7f, 3),
                    new PropDef("PapersE", DecorSprite.Papers, 38.2f, 17.0f, .75f, 3),
                    new PropDef("DebrisA", DecorSprite.Debris1, 14.6f, 12.8f, .9f, 3),
                    new PropDef("DebrisB", DecorSprite.Debris2, 26.2f, 18.4f, .9f, 3),
                    new PropDef("DebrisC", DecorSprite.Debris3, 31.5f, 14.5f, .9f, 3),
                    new PropDef("DebrisD", DecorSprite.Debris1, 7.8f, 21.2f, .8f, 3),
                    new PropDef("DebrisE", DecorSprite.Debris2, 23.4f, 26.1f, .85f, 3),
                    new PropDef("DebrisF", DecorSprite.Debris3, 19.2f, 4.8f, .8f, 3),
                    new PropDef("MossA", DecorSprite.Bush, 2.2f, 2.2f, 1.2f, 2, C(.24f, .4f, .24f, .55f)),
                    new PropDef("MossB", DecorSprite.Bush2, 12.8f, 8.9f, 1.05f, 2, C(.34f, .3f, .14f, .5f)),
                    new PropDef("MossC", DecorSprite.Bush, 31.0f, 26.8f, 1.15f, 2, C(.24f, .4f, .24f, .5f)),
                    PropDef.Flat("YardStripeA", 22f, 13.5f, 7f, .08f, C(.92f, .6f, .12f, .35f), 2),
                    PropDef.Flat("YardStripeB", 22f, 13.35f, 7f, .08f, C(.06f, .06f, .05f, .4f), 2)
                },
                consoles = new[] { P(3.0f, 30.4f), P(40.2f, 30.2f), P(40.2f, 26.6f), P(40.6f, 7.6f) },
                labels = new[]
                {
                    new LabelDef("MAINTENANCE ENTRANCE", 7.2f, 9.0f, .055f, C(.66f, .78f, .62f, .8f)),
                    new LabelDef("SECURITY OFFICE", 8.6f, 31.4f, .062f, C(.5f, .95f, .95f, .9f)),
                    new LabelDef("CONTROL ROOM", 33.8f, 31.4f, .062f, C(.5f, .95f, .95f, .9f)),
                    new LabelDef("EXTRACTION HALL 07", 33.0f, 9.0f, .058f, C(.6f, .95f, .7f, .9f)),
                    new LabelDef("SERVICE YARD", 21.0f, 20.9f, .075f, C(.58f, .62f, .54f, .55f)),
                    new LabelDef("NORTH SERVICE ROAD", 21.0f, 32.0f, .05f, C(.62f, .66f, .56f, .55f))
                },
                zones = new[]
                {
                    new ZoneDef("ZoneYardEntry", 4.5f, 12.6f, 5.5f, 3.4f, "ABANDONED STREET", "Keep moving. Stay quiet."),
                    new ZoneDef("ZoneSecurity", 6.5f, 25.0f, 5.4f, 2.6f, "SECURITY OFFICE", "Keycard logged. The relay needs it."),
                    new ZoneDef("ZoneNorthRoad", 21.0f, 25.0f, 8.5f, 3f, "NORTH SERVICE ROAD", "The control room is to the east."),
                    new ZoneDef("ZoneControl", 34.5f, 25.0f, 5.4f, 2.6f, "CONTROL ROOM", "Bring the uplink back online."),
                    new ZoneDef("ZoneExtractionHall", 35.5f, 12.0f, 5.5f, 3f, "EXTRACTION HALL", "Gate 07. No signal, no way out."),
                    new ZoneDef("ZoneBunker", 21.5f, 16.4f, 5.2f, 2.4f, "STORAGE BLOCK", "A shortcut through the dark.")
                },
                lights = new[]
                {
                    new LightDef("MaintenanceLight", 4.2f, 7.4f, C(1f, .8f, .52f), 1.15f, 6.5f, true),
                    new LightDef("SecurityLight", 6.5f, 27.8f, C(.5f, .95f, 1f), 1.35f, 7.2f, false),
                    new LightDef("ControlLight", 36.0f, 28.4f, C(.45f, .95f, 1f), 1.5f, 7.4f, false),
                    new LightDef("GateLight", 37.5f, 5.0f, C(.55f, 1f, .62f), 1.6f, 6.2f, false),
                    new LightDef("YardLight", 21.0f, 12.5f, C(1f, .74f, .44f), 1.0f, 10f, true),
                    new LightDef("NorthLight", 21.0f, 27.5f, C(1f, .45f, .3f), 1.1f, 7.5f, true),
                    new LightDef("WestLight", 7.0f, 17.0f, C(.85f, .9f, .7f), .85f, 7f, true),
                    new LightDef("EastLight", 36.0f, 17.0f, C(.85f, .9f, .7f), .85f, 7f, true),
                    new LightDef("BunkerLight", 21.5f, 17.2f, C(1f, .5f, .32f), 1.0f, 4.8f, true)
                },
                globalLight = C(.37f, .47f, .52f),
                globalIntensity = .58f,
                cameraBackground = C(.006f, .010f, .008f)
            };
        }

        // ------------------------------------------------------------------
        // 02 — TRIAGE WARD
        // ------------------------------------------------------------------
        private static LevelDefinition BuildTriageWard()
        {
            return new LevelDefinition
            {
                sceneName = "Level2_TriageWard",
                title = "TRIAGE WARD",
                sector = "ZONE 07 // MEDICAL WING",
                summary = "Cramped clinic rooms and short sightlines. Little room to run, plenty of doors to watch.",
                difficulty = "STANDARD",
                introBanner = "TRIAGE WARD  //  FIND THE SECURITY KEYCARD",
                hudTag = "TRIAGE WARD  //  QUARANTINE ZONE 07",
                mapRows = TopFirst(@"
                    ############################################
                    #.......#......#.............#.............#
                    #.......#......#....#...#....#.............#
                    #.......#......#....#...#....#.............#
                    #.......#......#....#...#....#.............#
                    #..............#....#...#....#.............#
                    #..............#....#...#....#.............#
                    #.......#......#....#...#....#.............#
                    #.......#...........#...#....#.............#
                    #.......#...........#...#....#.............#
                    ####..#####..###....#...#....#####...#######
                    #..............#...........................#
                    #..............#...........................#
                    #..............#...........................#
                    ##########..########..############..########
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    ####..##############..############..########
                    #.............#.............#..............#
                    #.............#............................#
                    #.............#............................#
                    #.............#.............######...#######
                    #.............#.............##.......#.....#
                    #.............#.............##.......#.....#
                    #...............####...####.##.......#.....#
                    #...........................##.......#.....#
                    #.............#.............##.............#
                    #.............#.............##.............#
                    #.............#.............##.......#.....#
                    #.............#.............##.......#.....#
                    #.............#.............##.......#.....#
                    ############################################"),
                spawnPosition = P(4.5f, 4.5f),
                keycardPosition = P(4.0f, 28.5f),
                relayPosition = RelayPosition,
                gatePosition = GatePosition,
                gateApproach = GateApproach,
                zombieSpawns = new[]
                {
                    P(10.5f, 2.5f), P(20.5f, 4.5f), P(34.5f, 12.5f), P(10.5f, 27.5f),
                    P(22.5f, 29.5f), P(38.5f, 26.0f), P(32.5f, 20.5f)
                },
                zombieHearing = new[] { 9.5f, 9f, 9.5f, 10f, 10f, 9.5f, 9f },
                crateCells = new[]
                {
                    new Vector2Int(6, 5), new Vector2Int(11, 11), new Vector2Int(18, 5), new Vector2Int(25, 2),
                    new Vector2Int(31, 12), new Vector2Int(40, 12), new Vector2Int(3, 21), new Vector2Int(12, 27),
                    new Vector2Int(31, 30), new Vector2Int(40, 26)
                },
                floors = new[]
                {
                    new FloorRegion("TriageBase", 0, 0, 44, 34, FloorTile.Corridor, C(.36f, .45f, .43f), -20),
                    new FloorRegion("IntakeFloor", 1, 1, 13, 13, FloorTile.Maintenance, C(.4f, .56f, .5f), -18),
                    new FloorRegion("PharmacyFloor", 15, 1, 13, 13, FloorTile.Corridor, C(.34f, .5f, .46f), -17),
                    new FloorRegion("WardHallFloor", 1, 15, 42, 4, FloorTile.Maintenance, C(.46f, .56f, .52f), -16),
                    new FloorRegion("TriageBayFloor", 16, 20, 12, 13, FloorTile.Maintenance, C(.38f, .56f, .52f), -17),
                    new FloorRegion("IsolationFloor", 1, 24, 7, 9, FloorTile.Security, C(.56f, .68f, .72f), -16),
                    new FloorRegion("ExamFloor", 9, 24, 6, 9, FloorTile.Security, C(.5f, .62f, .66f), -17),
                    new FloorRegion("WaitingFloor", 1, 20, 14, 3, FloorTile.Maintenance, C(.42f, .54f, .5f), -17),
                    new FloorRegion("ControlFloor", 30, 24, 12, 9, FloorTile.Control, C(.4f, .56f, .62f), -16),
                    new FloorRegion("ExtractionFloor", 30, 1, 12, 9, FloorTile.Extraction, C(.56f, .68f, .66f), -17),
                    new FloorRegion("PrepFloor", 30, 10, 12, 5, FloorTile.Maintenance, C(.42f, .56f, .52f), -18),
                    new FloorRegion("ControlLobbyFloor", 30, 20, 12, 3, FloorTile.Maintenance, C(.4f, .52f, .52f), -17)
                },
                props = new[]
                {
                    new PropDef("PalletA", DecorSprite.Pallet, 7.0f, 2.4f, 1.0f, 4),
                    new PropDef("PalletB", DecorSprite.Pallet, 26.0f, 11.0f, 1.05f, 4),
                    new PropDef("PalletC", DecorSprite.Pallet, 41.0f, 12.5f, 1.0f, 4),
                    new PropDef("PapersA", DecorSprite.Papers, 8.8f, 9.0f, .75f, 3),
                    new PropDef("PapersB", DecorSprite.Papers, 21.0f, 11.2f, .75f, 3),
                    new PropDef("PapersC", DecorSprite.Papers, 33.0f, 12.0f, .7f, 3),
                    new PropDef("PapersD", DecorSprite.Papers, 5.5f, 21.0f, .7f, 3),
                    new PropDef("PapersE", DecorSprite.Papers, 37.5f, 21.0f, .75f, 3),
                    new PropDef("DebrisA", DecorSprite.Debris1, 9.5f, 5.0f, .8f, 3),
                    new PropDef("DebrisB", DecorSprite.Debris2, 24.5f, 9.0f, .8f, 3),
                    new PropDef("DebrisC", DecorSprite.Debris3, 39.5f, 12.0f, .8f, 3),
                    new PropDef("DebrisD", DecorSprite.Debris1, 12.5f, 21.0f, .75f, 3),
                    new PropDef("DebrisE", DecorSprite.Debris2, 25.5f, 21.0f, .8f, 3),
                    new PropDef("MossA", DecorSprite.Bush, 2.0f, 2.5f, 1.1f, 2, C(.24f, .4f, .3f, .45f)),
                    new PropDef("MossB", DecorSprite.Bush2, 41.0f, 13.5f, 1.0f, 2, C(.3f, .4f, .28f, .42f)),
                    PropDef.Flat("IntakeStripeA", 7.5f, 13.4f, 8f, .06f, C(.45f, .9f, .8f, .3f), 2),
                    PropDef.Flat("BayStripeA", 21.5f, 20.2f, 8f, .06f, C(.45f, .9f, .8f, .25f), 2)
                },
                consoles = new[] { P(2.0f, 31.2f), P(40.2f, 30.2f), P(40.2f, 26.6f), P(32.0f, 2.2f) },
                labels = new[]
                {
                    new LabelDef("TRIAGE INTAKE", 7.0f, 13.35f, .055f, C(.62f, .9f, .8f, .8f)),
                    new LabelDef("SECURITY OFFICE", 4.0f, 31.25f, .055f, C(.5f, .95f, .95f, .9f)),
                    new LabelDef("TRIAGE BAY", 22.0f, 32.25f, .05f, C(.62f, .95f, .84f, .8f)),
                    new LabelDef("PHARMACY", 24.5f, 13.25f, .05f, C(.62f, .9f, .78f, .7f)),
                    new LabelDef("CONTROL ROOM", 33.8f, 31.4f, .06f, C(.5f, .95f, 1f, .9f)),
                    new LabelDef("EXTRACTION HALL 07", 33.0f, 9.2f, .058f, C(.6f, .95f, .75f, .9f))
                },
                zones = new[]
                {
                    new ZoneDef("ZoneTriageIntake", 5.0f, 8.0f, 6.0f, 4.0f, "TRIAGE INTAKE", "Keep moving. Keep quiet."),
                    new ZoneDef("ZoneWardHall", 21.0f, 16.5f, 10.0f, 2.6f, "TRIAGE WARD", "Short corridors. Short sightlines."),
                    new ZoneDef("ZoneSecurity", 5.5f, 21.0f, 8.0f, 2.2f, "SECURITY OFFICE", "Keycard logged. The relay needs it."),
                    new ZoneDef("ZoneControl", 36.0f, 21.0f, 8.0f, 2.2f, "CONTROL ROOM", "Bring the uplink back online."),
                    new ZoneDef("ZoneExtractionHall", 35.5f, 12.0f, 8.0f, 3.0f, "EXTRACTION HALL", "Gate 07. No signal, no way out.")
                },
                lights = new[]
                {
                    new LightDef("IntakeLight", 5.0f, 6.5f, C(1f, .82f, .62f), 1.0f, 6.0f, true),
                    new LightDef("PharmacyLight", 21.5f, 6.5f, C(.45f, 1f, .78f), 1.05f, 6.5f, false),
                    new LightDef("CorridorLight", 21.0f, 16.5f, C(.52f, .92f, .9f), 1.15f, 8.0f, true),
                    new LightDef("IsolationLight", 4.0f, 28.5f, C(.45f, .95f, 1f), 1.35f, 6.4f, false),
                    new LightDef("BayLight", 22.0f, 26.5f, C(.6f, 1f, .82f), 1.15f, 7.0f, true),
                    new LightDef("ControlLight", 36.0f, 28.4f, C(.4f, .95f, 1f), 1.5f, 7.4f, false),
                    new LightDef("PrepLight", 35.5f, 12.0f, C(.5f, 1f, .68f), 1.3f, 6.5f, false),
                    new LightDef("GateLight", 37.5f, 5.0f, C(.55f, 1f, .62f), 1.55f, 6.0f, false)
                },
                globalLight = C(.34f, .48f, .48f),
                globalIntensity = .55f,
                cameraBackground = C(.004f, .012f, .012f)
            };
        }

        // ------------------------------------------------------------------
        // 03 — DEAD MARKET
        // ------------------------------------------------------------------
        private static LevelDefinition BuildDeadMarket()
        {
            return new LevelDefinition
            {
                sceneName = "Level3_DeadMarket",
                title = "DEAD MARKET",
                sector = "ZONE 07 // BAZAAR DISTRICT",
                summary = "An open bazaar packed with cover and cross-alleys. More infected, more angles.",
                difficulty = "ELEVATED",
                introBanner = "DEAD MARKET  //  FIND THE SECURITY KEYCARD",
                hudTag = "DEAD MARKET  //  QUARANTINE ZONE 07",
                mapRows = TopFirst(@"
                    ############################################
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #...........#................#.............#
                    #####..######................######...######
                    #..........................................#
                    #..........................................#
                    #........###......###...###................#
                    #........###......###...###................#
                    #........###..........................###..#
                    #.....................................###..#
                    #.....................................###..#
                    #.....................####.................#
                    #.....###.....####....####......####.......#
                    #.....###.....####....####......####.......#
                    #.....###.....####..............####.......#
                    #.....###..................................#
                    #..........................................#
                    #............................#####...#######
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #.........####...........###.#.......#.....#
                    #.........####...........###.#.......#.....#
                    #.........####....####...###.#.............#
                    #.................####.......#.............#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    ############################################"),
                spawnPosition = P(3.5f, 4.5f),
                keycardPosition = P(6.0f, 28.5f),
                relayPosition = RelayPosition,
                gatePosition = GatePosition,
                gateApproach = GateApproach,
                zombieSpawns = new[]
                {
                    P(8.5f, 10.5f), P(22.5f, 8.5f), P(40.5f, 11.5f), P(4.5f, 17.5f), P(16.5f, 18.5f),
                    P(29.5f, 18.5f), P(8.5f, 23.5f), P(27.5f, 23.5f), P(38.5f, 28.5f)
                },
                zombieHearing = new[] { 10f, 10f, 9.5f, 10.5f, 10f, 10f, 9.5f, 10.5f, 10f },
                crateCells = new[]
                {
                    new Vector2Int(5, 3), new Vector2Int(9, 9), new Vector2Int(15, 2), new Vector2Int(23, 2),
                    new Vector2Int(31, 11), new Vector2Int(40, 12), new Vector2Int(13, 17), new Vector2Int(22, 18),
                    new Vector2Int(30, 21), new Vector2Int(37, 22), new Vector2Int(4, 21)
                },
                floors = new[]
                {
                    new FloorRegion("MarketBase", 0, 0, 44, 34, FloorTile.Street, C(.38f, .33f, .25f), -20),
                    new FloorRegion("CentralBazaar", 1, 11, 42, 13, FloorTile.Maintenance, C(.44f, .38f, .28f), -18),
                    new FloorRegion("SouthBazaar", 1, 1, 28, 9, FloorTile.Street, C(.4f, .35f, .26f), -17),
                    new FloorRegion("SecurityFloor", 1, 25, 11, 8, FloorTile.Security, C(.56f, .54f, .44f), -17),
                    new FloorRegion("ControlFloor", 30, 25, 12, 8, FloorTile.Control, C(.38f, .46f, .5f), -17),
                    new FloorRegion("ExtractionFloor", 30, 1, 12, 9, FloorTile.Extraction, C(.58f, .52f, .42f), -17)
                },
                props = new[]
                {
                    new PropDef("PalletA", DecorSprite.Pallet, 12.0f, 9.0f, 1.0f, 4),
                    new PropDef("PalletB", DecorSprite.Pallet, 28.0f, 12.5f, 1.05f, 4),
                    new PropDef("PalletC", DecorSprite.Pallet, 34.0f, 22.0f, 1.0f, 4),
                    new PropDef("PapersA", DecorSprite.Papers, 11.5f, 9.5f, .75f, 3),
                    new PropDef("PapersB", DecorSprite.Papers, 20.0f, 11.0f, .75f, 3),
                    new PropDef("PapersC", DecorSprite.Papers, 31.0f, 18.4f, .7f, 3),
                    new PropDef("PapersD", DecorSprite.Papers, 6.0f, 11.0f, .7f, 3),
                    new PropDef("PapersE", DecorSprite.Papers, 37.5f, 21.0f, .75f, 3),
                    new PropDef("DebrisA", DecorSprite.Debris1, 17.5f, 7.6f, .85f, 3),
                    new PropDef("DebrisB", DecorSprite.Debris2, 26.5f, 10.2f, .8f, 3),
                    new PropDef("DebrisC", DecorSprite.Debris3, 8.5f, 16.8f, .8f, 3),
                    new PropDef("DebrisD", DecorSprite.Debris1, 33.5f, 11.8f, .8f, 3),
                    new PropDef("DebrisE", DecorSprite.Debris2, 22.5f, 22.0f, .8f, 3),
                    new PropDef("MossA", DecorSprite.Bush, 2.0f, 3.2f, 1.15f, 2, C(.3f, .34f, .2f, .5f)),
                    new PropDef("MossB", DecorSprite.Bush2, 41.4f, 21.5f, 1.05f, 2, C(.3f, .26f, .12f, .5f)),
                    new PropDef("MossC", DecorSprite.Bush, 14.5f, 22.8f, 1.05f, 2, C(.26f, .34f, .2f, .45f)),
                    PropDef.Flat("MarketCanopyA", 11.5f, 4.8f, 3.8f, .08f, C(.86f, .32f, .16f, .55f), 4),
                    PropDef.Flat("MarketCanopyB", 15.5f, 12.8f, 3.8f, .08f, C(.2f, .72f, .62f, .5f), 4),
                    PropDef.Flat("MarketCanopyC", 33.5f, 12.8f, 3.8f, .08f, C(.86f, .58f, .18f, .5f), 4)
                },
                consoles = new[] { P(2.2f, 31.3f), P(40.2f, 30.2f), P(40.2f, 26.6f), P(31.5f, 2.0f) },
                labels = new[]
                {
                    new LabelDef("DEAD MARKET", 21.0f, 23.2f, .075f, C(.92f, .66f, .38f, .7f)),
                    new LabelDef("SECURITY OFFICE", 6.0f, 31.3f, .055f, C(.5f, .95f, .95f, .9f)),
                    new LabelDef("CONTROL ROOM", 33.8f, 31.4f, .06f, C(.5f, .95f, 1f, .9f)),
                    new LabelDef("EXTRACTION HALL 07", 33.2f, 9.25f, .058f, C(.6f, .95f, .75f, .9f)),
                    new LabelDef("MARKET STALLS", 16.5f, 16.8f, .05f, C(.92f, .7f, .42f, .55f)),
                    new LabelDef("WEST AISLE", 4.5f, 18.0f, .05f, C(.85f, .68f, .45f, .55f)),
                    new LabelDef("EAST ARCADE", 40.5f, 15.0f, .05f, C(.85f, .68f, .45f, .55f))
                },
                zones = new[]
                {
                    new ZoneDef("ZoneMarketEntry", 4.5f, 12.5f, 5.0f, 4.0f, "ABANDONED STREET", "Keep moving. Stay quiet."),
                    new ZoneDef("ZoneMarketAisle", 21.5f, 17.0f, 12.0f, 3.0f, "DEAD MARKET", "Cover is everywhere. So are the infected."),
                    new ZoneDef("ZoneSecurity", 6.0f, 23.0f, 8.0f, 2.0f, "SECURITY OFFICE", "Keycard logged. The relay needs it."),
                    new ZoneDef("ZoneControl", 36.0f, 23.0f, 10.0f, 2.0f, "CONTROL ROOM", "Bring the uplink back online."),
                    new ZoneDef("ZoneExtractionHall", 35.5f, 12.0f, 8.0f, 3.0f, "EXTRACTION HALL", "Gate 07. No signal, no way out."),
                    new ZoneDef("ZoneWestAisle", 4.5f, 18.5f, 5.0f, 3.0f, "WEST AISLE", "Long sightlines. Watch the stalls.")
                },
                lights = new[]
                {
                    new LightDef("MarketEntryLight", 8.0f, 7.0f, C(1f, .76f, .46f), 1.1f, 7.0f, true),
                    new LightDef("WestAisleLight", 4.5f, 17.5f, C(1f, .68f, .38f), .95f, 6.5f, true),
                    new LightDef("CentralStallLight", 21.5f, 12.0f, C(1f, .78f, .48f), 1.15f, 9.0f, true),
                    new LightDef("EastArcadeLight", 39.5f, 15.5f, C(1f, .62f, .34f), .95f, 7.0f, true),
                    new LightDef("SecurityLight", 6.0f, 28.5f, C(.55f, .95f, 1f), 1.3f, 6.6f, false),
                    new LightDef("ControlLight", 36.0f, 28.4f, C(.5f, .95f, 1f), 1.45f, 7.4f, false),
                    new LightDef("GateLight", 37.5f, 5.0f, C(.55f, 1f, .62f), 1.6f, 6.2f, false),
                    new LightDef("NorthAisleLight", 21.0f, 23.0f, C(1f, .7f, .42f), 1.05f, 8.0f, true)
                },
                globalLight = C(.52f, .38f, .24f),
                globalIntensity = .55f,
                cameraBackground = C(.014f, .009f, .005f)
            };
        }

        // ------------------------------------------------------------------
        // 04 — TRANSIT HUB
        // ------------------------------------------------------------------
        private static LevelDefinition BuildTransitHub()
        {
            return new LevelDefinition
            {
                sceneName = "Level4_TransitHub",
                title = "TRANSIT HUB",
                sector = "ZONE 07 // CENTRAL STATION",
                summary = "A looping concourse around a sealed ticket hall. Long lanes, distant exits.",
                difficulty = "ELEVATED",
                introBanner = "TRANSIT HUB  //  FIND THE SECURITY KEYCARD",
                hudTag = "TRANSIT HUB  //  QUARANTINE ZONE 07",
                mapRows = TopFirst(@"
                    ############################################
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #####..#####.................######...######
                    #..........................................#
                    #..............#####...######..............#
                    #..............#............#..............#
                    #..............#............#..............#
                    #..............#............#........###...#
                    #..............#............#........###...#
                    #..............#....####....#..............#
                    #...................####...................#
                    #...................####...................#
                    #....###.......#............#..............#
                    #....###.......#............#..............#
                    #..............#............#..............#
                    #..............#............#..............#
                    #..............#####...###########...#######
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #.......###..................#.......#.....#
                    #.......###..................#.............#
                    #............................#.............#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    ############################################"),
                spawnPosition = P(4.5f, 4.5f),
                keycardPosition = P(5.5f, 28.5f),
                relayPosition = RelayPosition,
                gatePosition = GatePosition,
                gateApproach = GateApproach,
                zombieSpawns = new[]
                {
                    P(11.5f, 7.5f), P(21.5f, 5.5f), P(12.5f, 17.5f), P(21.5f, 12.5f), P(25.5f, 19.5f),
                    P(32.5f, 19.5f), P(35.5f, 12.5f), P(8.5f, 22.5f), P(38.5f, 26.0f)
                },
                zombieHearing = new[] { 10f, 10.5f, 10f, 10.5f, 10f, 10f, 10.5f, 10f, 10f },
                crateCells = new[]
                {
                    new Vector2Int(4, 2), new Vector2Int(15, 2), new Vector2Int(25, 3), new Vector2Int(13, 8),
                    new Vector2Int(3, 17), new Vector2Int(11, 21), new Vector2Int(18, 12), new Vector2Int(25, 20),
                    new Vector2Int(39, 12), new Vector2Int(31, 22)
                },
                floors = new[]
                {
                    new FloorRegion("HubBase", 0, 0, 44, 34, FloorTile.Corridor, C(.3f, .36f, .44f), -20),
                    new FloorRegion("LowerLaneFloor", 1, 1, 28, 9, FloorTile.Street, C(.36f, .42f, .5f), -18),
                    new FloorRegion("WestArcadeFloor", 1, 11, 14, 11, FloorTile.Maintenance, C(.36f, .46f, .54f), -17),
                    new FloorRegion("EastArcadeFloor", 29, 11, 13, 12, FloorTile.Maintenance, C(.38f, .48f, .58f), -17),
                    new FloorRegion("CentralHallFloor", 16, 11, 12, 11, FloorTile.Corridor, C(.42f, .52f, .64f), -16),
                    new FloorRegion("NorthConcourseFloor", 1, 23, 42, 2, FloorTile.Street, C(.32f, .38f, .46f), -17),
                    new FloorRegion("SecurityFloor", 1, 25, 10, 8, FloorTile.Security, C(.5f, .62f, .74f), -18),
                    new FloorRegion("ControlFloor", 30, 25, 12, 8, FloorTile.Control, C(.38f, .52f, .66f), -18),
                    new FloorRegion("ExtractionFloor", 30, 1, 12, 9, FloorTile.Extraction, C(.52f, .62f, .72f), -17)
                },
                props = new[]
                {
                    new PropDef("PalletA", DecorSprite.Pallet, 9.0f, 8.0f, 1.0f, 4),
                    new PropDef("PalletB", DecorSprite.Pallet, 31.0f, 21.0f, 1.05f, 4),
                    new PropDef("PalletC", DecorSprite.Pallet, 21.5f, 19.0f, 1.0f, 4),
                    new PropDef("PapersA", DecorSprite.Papers, 6.5f, 8.0f, .75f, 3),
                    new PropDef("PapersB", DecorSprite.Papers, 18.0f, 13.0f, .75f, 3),
                    new PropDef("PapersC", DecorSprite.Papers, 34.0f, 21.5f, .75f, 3),
                    new PropDef("PapersD", DecorSprite.Papers, 6.0f, 23.5f, .7f, 3),
                    new PropDef("PapersE", DecorSprite.Papers, 39.0f, 16.5f, .75f, 3),
                    new PropDef("DebrisA", DecorSprite.Debris1, 24.0f, 8.5f, .85f, 3),
                    new PropDef("DebrisB", DecorSprite.Debris2, 12.0f, 13.5f, .8f, 3),
                    new PropDef("DebrisC", DecorSprite.Debris3, 30.5f, 13.0f, .8f, 3),
                    new PropDef("DebrisD", DecorSprite.Debris1, 22.5f, 23.0f, .8f, 3),
                    new PropDef("DebrisE", DecorSprite.Debris2, 17.0f, 2.5f, .8f, 3),
                    new PropDef("MossA", DecorSprite.Bush, 2.0f, 8.5f, 1.05f, 2, C(.28f, .32f, .2f, .5f)),
                    PropDef.Flat("PlatformLineA", 7.0f, 3.0f, 6f, .06f, C(.55f, .8f, 1f, .3f), 2),
                    PropDef.Flat("PlatformLineB", 36.0f, 22.0f, 6f, .06f, C(.55f, .8f, 1f, .25f), 2)
                },
                consoles = new[] { P(2.0f, 31.3f), P(40.2f, 30.2f), P(40.2f, 26.6f), P(40.6f, 7.6f) },
                labels = new[]
                {
                    new LabelDef("TRANSIT HUB", 21.0f, 8.6f, .07f, C(.62f, .82f, .96f, .65f)),
                    new LabelDef("SECURITY OFFICE", 5.5f, 31.25f, .05f, C(.55f, .88f, 1f, .9f)),
                    new LabelDef("CONTROL ROOM", 33.8f, 31.4f, .06f, C(.5f, .92f, 1f, .9f)),
                    new LabelDef("EXTRACTION HALL 07", 33.2f, 9.25f, .058f, C(.6f, .95f, .78f, .9f)),
                    new LabelDef("CENTRAL CONCOURSE", 21.0f, 20.9f, .05f, C(.62f, .82f, .96f, .6f)),
                    new LabelDef("WEST ARCADE", 7.5f, 16.0f, .045f, C(.55f, .72f, .9f, .55f)),
                    new LabelDef("EAST ARCADE", 35.5f, 16.5f, .045f, C(.55f, .72f, .9f, .55f)),
                    new LabelDef("NORTH CONCOURSE", 21.0f, 23.7f, .045f, C(.55f, .72f, .9f, .55f))
                },
                zones = new[]
                {
                    new ZoneDef("ZoneHubEntry", 9.0f, 7.5f, 7.0f, 4.0f, "TRANSIT HUB", "Keep moving. Stay quiet."),
                    new ZoneDef("ZoneWestArcade", 7.0f, 16.5f, 6.0f, 3.0f, "WEST ARCADE", "Long lanes. Watch the corners."),
                    new ZoneDef("ZoneSecurity", 6.0f, 23.2f, 8.0f, 1.8f, "SECURITY OFFICE", "Keycard logged. The relay needs it."),
                    new ZoneDef("ZoneControl", 36.0f, 23.2f, 10.0f, 1.8f, "CONTROL ROOM", "Bring the uplink back online."),
                    new ZoneDef("ZoneCentralConcourse", 21.5f, 12.0f, 8.0f, 3.0f, "CENTRAL CONCOURSE", "The loop is the only way round."),
                    new ZoneDef("ZoneExtractionHall", 35.5f, 13.0f, 8.0f, 3.0f, "EXTRACTION HALL", "Gate 07. No signal, no way out.")
                },
                lights = new[]
                {
                    new LightDef("HubEntryLight", 8.0f, 6.5f, C(1f, .8f, .52f), 1.0f, 6.5f, true),
                    new LightDef("SouthLaneLight", 21.0f, 5.0f, C(1f, .62f, .4f), .9f, 7.5f, true),
                    new LightDef("WestArcadeLight", 7.0f, 16.5f, C(.55f, .82f, 1f), .95f, 7.0f, true),
                    new LightDef("EastArcadeLight", 36.0f, 17.5f, C(.55f, .82f, 1f), 1.05f, 7.0f, true),
                    new LightDef("SecurityLight", 5.5f, 28.5f, C(.5f, .92f, 1f), 1.3f, 6.6f, false),
                    new LightDef("ControlLight", 36.0f, 28.4f, C(.42f, .95f, 1f), 1.5f, 7.4f, false),
                    new LightDef("CentralConcourseLight", 21.5f, 12.5f, C(.8f, .9f, 1f), 1.2f, 8.0f, false),
                    new LightDef("NorthConcourseLight", 21.0f, 23.5f, C(.8f, .88f, 1f), 1.0f, 7.5f, true),
                    new LightDef("GateLight", 37.5f, 5.0f, C(.55f, 1f, .62f), 1.6f, 6.2f, false)
                },
                globalLight = C(.32f, .42f, .58f),
                globalIntensity = .62f,
                cameraBackground = C(.006f, .010f, .018f)
            };
        }

        // ------------------------------------------------------------------
        // 05 — BLACK ARCHIVE
        // ------------------------------------------------------------------
        private static LevelDefinition BuildBlackArchive()
        {
            return new LevelDefinition
            {
                sceneName = "Level5_BlackArchive",
                title = "BLACK ARCHIVE",
                sector = "ZONE 07 // RECORDS VAULT",
                summary = "A sealed records vault. Red emergency light, dense stacks and ten infected between you and the gate.",
                difficulty = "SEVERE",
                introBanner = "BLACK ARCHIVE  //  FIND THE SECURITY KEYCARD",
                hudTag = "BLACK ARCHIVE  //  QUARANTINE ZONE 07",
                mapRows = TopFirst(@"
                    ############################################
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #..........#.................#.............#
                    #####..#####.................######...######
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #....#######...#######...#######...#####...#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #.......#######...#######...#######........#
                    #..........................................#
                    #..........................................#
                    #..........................................#
                    #....#######...#######...#######.......##..#
                    #............................#####...#######
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #.....#######...#######...####.......#.....#
                    #............................#.......#.....#
                    #............................#.............#
                    #...........#######...########.............#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    #............................#.......#.....#
                    ############################################"),
                spawnPosition = P(4.5f, 4.5f),
                keycardPosition = P(5.0f, 28.5f),
                relayPosition = RelayPosition,
                gatePosition = GatePosition,
                gateApproach = GateApproach,
                zombieSpawns = new[]
                {
                    P(20.5f, 2.5f), P(24.5f, 5.5f), P(17.5f, 9.5f), P(3.5f, 13.5f), P(13.5f, 13.5f),
                    P(23.5f, 17.5f), P(31.5f, 13.5f), P(37.5f, 17.5f), P(6.5f, 22.5f), P(38.5f, 26.0f)
                },
                zombieHearing = new[] { 10.5f, 10.5f, 10.5f, 11f, 10.5f, 11f, 11f, 10.5f, 11f, 10.5f },
                crateCells = new[]
                {
                    new Vector2Int(3, 2), new Vector2Int(15, 2), new Vector2Int(26, 5), new Vector2Int(3, 9),
                    new Vector2Int(20, 9), new Vector2Int(28, 13), new Vector2Int(12, 17), new Vector2Int(26, 17),
                    new Vector2Int(32, 17), new Vector2Int(41, 21), new Vector2Int(22, 22)
                },
                floors = new[]
                {
                    new FloorRegion("ArchiveBase", 0, 0, 44, 34, FloorTile.Corridor, C(.27f, .23f, .22f), -20),
                    new FloorRegion("LowerStacksFloor", 1, 1, 28, 9, FloorTile.Maintenance, C(.32f, .27f, .25f), -17),
                    new FloorRegion("StackHallFloor", 1, 11, 42, 9, FloorTile.Corridor, C(.3f, .25f, .23f), -17),
                    new FloorRegion("NorthVaultWalkFloor", 1, 20, 42, 4, FloorTile.Security, C(.36f, .3f, .27f), -17),
                    new FloorRegion("SecurityFloor", 1, 25, 10, 8, FloorTile.Security, C(.48f, .42f, .38f), -16),
                    new FloorRegion("ControlFloor", 30, 25, 12, 8, FloorTile.Control, C(.38f, .32f, .3f), -16),
                    new FloorRegion("ExtractionFloor", 30, 1, 12, 9, FloorTile.Extraction, C(.48f, .4f, .36f), -16)
                },
                props = new[]
                {
                    new PropDef("PalletA", DecorSprite.Pallet, 9.0f, 9.0f, 1.0f, 4),
                    new PropDef("PalletB", DecorSprite.Pallet, 22.0f, 13.0f, 1.05f, 4),
                    new PropDef("PalletC", DecorSprite.Pallet, 34.5f, 13.0f, 1.0f, 4),
                    new PropDef("PapersA", DecorSprite.Papers, 10.5f, 5.0f, .75f, 3),
                    new PropDef("PapersB", DecorSprite.Papers, 21.0f, 9.0f, .75f, 3),
                    new PropDef("PapersC", DecorSprite.Papers, 7.0f, 13.0f, .7f, 3),
                    new PropDef("PapersD", DecorSprite.Papers, 30.0f, 17.0f, .75f, 3),
                    new PropDef("PapersE", DecorSprite.Papers, 38.5f, 22.0f, .7f, 3),
                    new PropDef("DebrisA", DecorSprite.Debris1, 24.0f, 9.0f, .85f, 3),
                    new PropDef("DebrisB", DecorSprite.Debris2, 16.0f, 13.0f, .8f, 3),
                    new PropDef("DebrisC", DecorSprite.Debris3, 36.5f, 13.0f, .8f, 3),
                    new PropDef("DebrisD", DecorSprite.Debris1, 3.0f, 21.0f, .8f, 3),
                    new PropDef("DebrisE", DecorSprite.Debris2, 27.5f, 9.0f, .8f, 3),
                    new PropDef("MossA", DecorSprite.Bush, 2.0f, 5.5f, 1.05f, 2, C(.28f, .3f, .18f, .5f)),
                    new PropDef("MossB", DecorSprite.Bush2, 41.5f, 21.5f, 1.0f, 2, C(.3f, .22f, .14f, .55f)),
                    new PropDef("MossC", DecorSprite.Bush, 20.5f, 21.5f, 1.0f, 2, C(.26f, .28f, .2f, .45f)),
                    PropDef.Flat("ArchiveLineA", 21.0f, 22.1f, 10f, .06f, C(.8f, .2f, .1f, .3f), 2),
                    PropDef.Flat("ArchiveLineB", 21.0f, 21.95f, 10f, .06f, C(.05f, .04f, .03f, .4f), 2)
                },
                consoles = new[] { P(2.0f, 31.3f), P(40.2f, 30.2f), P(40.2f, 26.6f), P(40.6f, 7.6f) },
                labels = new[]
                {
                    new LabelDef("BLACK ARCHIVE", 21.0f, 9.55f, .07f, C(.95f, .45f, .32f, .65f)),
                    new LabelDef("SECURITY OFFICE", 5.0f, 31.3f, .05f, C(.95f, .58f, .38f, .9f)),
                    new LabelDef("CONTROL ROOM", 33.8f, 31.4f, .06f, C(.95f, .58f, .38f, .9f)),
                    new LabelDef("EXTRACTION HALL 07", 33.2f, 9.25f, .058f, C(.95f, .58f, .38f, .9f)),
                    new LabelDef("NORTH VAULT WALK", 21.0f, 22.7f, .05f, C(.82f, .56f, .4f, .55f)),
                    new LabelDef("STACK HALL", 21.0f, 13.8f, .05f, C(.82f, .56f, .4f, .5f))
                },
                zones = new[]
                {
                    new ZoneDef("ZoneArchiveEntry", 5.0f, 9.0f, 6.0f, 3.0f, "BLACK ARCHIVE", "Keep moving. Stay quiet."),
                    new ZoneDef("ZoneStackHall", 21.5f, 13.2f, 10.0f, 3.0f, "ARCHIVE STACKS", "Red light. Long aisles. No shortcuts."),
                    new ZoneDef("ZoneSecurity", 6.0f, 23.2f, 8.0f, 1.8f, "SECURITY OFFICE", "Keycard logged. The relay needs it."),
                    new ZoneDef("ZoneControl", 36.0f, 23.2f, 10.0f, 1.8f, "CONTROL ROOM", "Bring the uplink back online."),
                    new ZoneDef("ZoneExtractionHall", 35.0f, 13.0f, 8.0f, 3.0f, "EXTRACTION HALL", "Gate 07. No signal, no way out.")
                },
                lights = new[]
                {
                    new LightDef("ArchiveEntryLight", 7.0f, 7.5f, C(1f, .35f, .22f), 1.15f, 7.0f, true),
                    new LightDef("LowerVaultLight", 20.0f, 9.5f, C(1f, .42f, .28f), .9f, 7.0f, true),
                    new LightDef("CentralVaultLight", 21.0f, 13.0f, C(1f, .4f, .26f), .95f, 8.0f, true),
                    new LightDef("WestVaultLight", 6.0f, 17.5f, C(1f, .62f, .38f), .85f, 6.5f, true),
                    new LightDef("EastVaultLight", 37.0f, 17.0f, C(1f, .38f, .26f), .9f, 7.0f, true),
                    new LightDef("SecurityLight", 5.0f, 28.5f, C(1f, .52f, .32f), 1.3f, 6.4f, false),
                    new LightDef("ControlLight", 36.0f, 28.4f, C(1f, .45f, .3f), 1.45f, 7.2f, false),
                    new LightDef("GateLight", 37.5f, 5.0f, C(.55f, 1f, .62f), 1.65f, 6.2f, false),
                    new LightDef("NorthVaultLight", 21.0f, 22.0f, C(1f, .55f, .35f), .8f, 7.0f, true)
                },
                globalLight = C(.42f, .28f, .28f),
                globalIntensity = .46f,
                cameraBackground = C(.012f, .004f, .004f)
            };
        }
    }
}
