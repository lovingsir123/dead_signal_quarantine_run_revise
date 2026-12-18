using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DeadSignal.EditorTools
{
    public static partial class GameBuilder
    {
        private static readonly Vector2 SpawnPosition = new Vector2(3.5f, 4.5f);
        private static readonly Vector2 KeycardPosition = new Vector2(6.5f, 29.5f);
        private static readonly Vector2 RelayPosition = new Vector2(36.5f, 28.5f);
        private static readonly Vector2 GatePosition = new Vector2(37.5f, 5.0f);
        private static readonly Vector2 GateApproach = new Vector2(36.1f, 5.0f);

        private static readonly Vector2[] ZombieSpawns =
        {
            new Vector2(11.5f, 6.5f),
            new Vector2(7.0f, 16.5f),
            new Vector2(20.5f, 17.0f),
            new Vector2(24.0f, 11.5f),
            new Vector2(16.5f, 27.5f),
            new Vector2(39.0f, 16.0f),
            new Vector2(10.0f, 27.5f),
            new Vector2(33.0f, 6.5f)
        };

        private static readonly string[] ZombieIds =
        {
            "Z-01", "Z-02", "Z-03", "Z-04", "Z-05", "Z-06", "Z-07", "Z-08"
        };

        private static readonly float[] ZombieHearing =
        {
            9.5f, 9f, 10f, 9.5f, 10.5f, 9f, 11f, 9f
        };

        // Cells that render as destructible-looking cover crates instead of wall panels.
        private static readonly Vector2Int[] CrateCells =
        {
            new Vector2Int(16, 12),
            new Vector2Int(27, 12),
            new Vector2Int(15, 21),
            new Vector2Int(28, 21),
            new Vector2Int(18, 28),
            new Vector2Int(24, 30),
            new Vector2Int(16, 6),
            new Vector2Int(27, 7),
            new Vector2Int(33, 12),
            new Vector2Int(33, 21),
            new Vector2Int(8, 19),
            new Vector2Int(8, 20)
        };

        private static bool _navValidationPassed;

        private static void BuildGameplayScene()
        {
            _zoneTriggers.Clear();
            _navValidationPassed = false;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            char[,] map = BuildLevelMap();
            string[] rows = RowsFromMap(map);

            GameObject levelRoot = new GameObject("Level");
            GameObject gridObject = CreateChild("LevelGrid", levelRoot.transform);
            LevelGrid levelGrid = gridObject.AddComponent<LevelGrid>();
            levelGrid.width = MapWidth;
            levelGrid.height = MapHeight;
            levelGrid.cellSize = 1f;
            levelGrid.origin = Vector2.zero;
            levelGrid.rows = rows;

            BuildFloor(levelRoot.transform);
            BuildWalls(levelRoot.transform, map);
            GameObject propsRoot = BuildProps(levelRoot.transform);

            PropScatter scatter = propsRoot.AddComponent<PropScatter>();
            scatter.grid = levelGrid;
            Vector2[] avoid = new Vector2[ZombieSpawns.Length + 5];
            avoid[0] = SpawnPosition;
            avoid[1] = KeycardPosition;
            avoid[2] = RelayPosition;
            avoid[3] = GateApproach;
            avoid[4] = GatePosition;
            ZombieSpawns.CopyTo(avoid, 5);
            scatter.avoidPoints = avoid;

            BuildRoomLabels(levelRoot.transform);
            BuildLighting(levelRoot.transform);

            AudioManager audio = CreateAudioManager();

            GameObject systems = new GameObject("Systems");
            GameObject pathObject = CreateChild("Pathfinder", systems.transform);
            GridPathfinder2D pathfinder = pathObject.AddComponent<GridPathfinder2D>();
            pathfinder.levelGrid = levelGrid;
            pathfinder.cellSize = 0.5f;
            pathfinder.clearance = 1.15f;
            pathfinder.wallMask = WallMask;

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(_playerPrefab);
            player.name = "Player";
            player.transform.position = new Vector3(SpawnPosition.x, SpawnPosition.y, 0f);

            PlayerController2D controller = player.GetComponent<PlayerController2D>();
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
            controller.audioManager = audio;
            health.audioManager = audio;

            Camera camera = CreateCamera(new Vector3(SpawnPosition.x, SpawnPosition.y, -10f), 7.3f,
                new Color(0.006f, 0.010f, 0.008f), true);
            CameraFollow2D follow = camera.GetComponent<CameraFollow2D>();
            follow.target = player.transform;
            CameraShake2D shake = camera.GetComponent<CameraShake2D>();
            health.cameraShake = shake;
            follow.shake = shake;

            GameObject hudObject = new GameObject("HUD");
            HUDController hud = hudObject.AddComponent<HUDController>();
            BuildGameplayHUD(hud);
            hud.player = controller;
            hud.playerHealth = health;
            interactor.hud = hud;

            GameObject objectiveObject = new GameObject("Objectives");
            ObjectiveManager objectives = objectiveObject.AddComponent<ObjectiveManager>();
            objectives.hud = hud;
            objectives.audioManager = audio;

            GameObject keycard = (GameObject)PrefabUtility.InstantiatePrefab(_keycardPrefab);
            keycard.name = "Keycard";
            keycard.transform.position = new Vector3(KeycardPosition.x, KeycardPosition.y, 0f);
            KeycardPickup keycardPickup = keycard.GetComponent<KeycardPickup>();
            keycardPickup.objectives = objectives;
            keycardPickup.audioManager = audio;

            GameObject relayObject = (GameObject)PrefabUtility.InstantiatePrefab(_relayPrefab);
            relayObject.name = "RelayTerminal";
            relayObject.transform.position = new Vector3(RelayPosition.x, RelayPosition.y, 0f);
            RelayTerminal relay = relayObject.GetComponent<RelayTerminal>();
            relay.objectives = objectives;
            relay.audioManager = audio;

            ExtractionZone extraction = BuildExtractionGate(levelRoot.transform, objectives, audio);

            objectives.keycard = keycardPickup;
            objectives.relay = relay;
            objectives.extractionZone = extraction;

            List<ZombieBrain> zombies = new List<ZombieBrain>();
            for (int i = 0; i < ZombieSpawns.Length; i++)
            {
                Vector2 position = ZombieSpawns[i];
                GameObject zombie = (GameObject)PrefabUtility.InstantiatePrefab(_zombiePrefab);
                zombie.name = "Zombie_" + ZombieIds[i];
                zombie.transform.position = new Vector3(position.x, position.y, 0f);

                ZombieBrain brain = zombie.GetComponent<ZombieBrain>();
                brain.zombieId = ZombieIds[i];
                brain.pathfinder = pathfinder;
                brain.player = controller;
                brain.playerHealth = health;
                brain.audioManager = audio;
                brain.homePosition = position;
                brain.hearingRadius = ZombieHearing[i];
                brain.wanderRadius = 4.5f + (i % 3);
                if (brain.perception != null)
                {
                    brain.perception.player = controller;
                }

                zombies.Add(brain);
            }

            GameObject gameManagerObject = new GameObject("GameManager");
            GameManager gameManager = gameManagerObject.AddComponent<GameManager>();
            gameManager.player = controller;
            gameManager.playerHealth = health;
            gameManager.objectives = objectives;
            gameManager.hud = hud;
            gameManager.audioManager = audio;
            gameManager.cameraShake = shake;

            hud.objectives = objectives;
            hud.gameManager = gameManager;

            CreateZone(levelRoot.transform, "ZoneYardEntry", new Vector2(4.5f, 12.6f), new Vector2(5.5f, 3.4f),
                "ABANDONED STREET", "Keep moving. Stay quiet.", hud);
            CreateZone(levelRoot.transform, "ZoneSecurity", new Vector2(6.5f, 25.0f), new Vector2(5.4f, 2.6f),
                "SECURITY OFFICE", "Keycard logged. The relay needs it.", hud);
            CreateZone(levelRoot.transform, "ZoneNorthRoad", new Vector2(21.0f, 25.0f), new Vector2(8.5f, 3f),
                "NORTH SERVICE ROAD", "The control room is to the east.", hud);
            CreateZone(levelRoot.transform, "ZoneControl", new Vector2(34.5f, 25.0f), new Vector2(5.4f, 2.6f),
                "CONTROL ROOM", "Bring the uplink back online.", hud);
            CreateZone(levelRoot.transform, "ZoneExtractionHall", new Vector2(35.5f, 12.0f), new Vector2(5.5f, 3f),
                "EXTRACTION HALL", "Gate 07. No signal, no way out.", hud);
            CreateZone(levelRoot.transform, "ZoneBunker", new Vector2(21.5f, 16.4f), new Vector2(5.2f, 2.4f),
                "STORAGE BLOCK", "A shortcut through the dark.", hud);

            GameObject debugObject = new GameObject("AIDebug");
            AIDebugController debug = debugObject.AddComponent<AIDebugController>();
            debug.worldCamera = camera;
            debug.player = controller;
            debug.zombies = zombies.ToArray();

            Physics2D.SyncTransforms();
            pathfinder.BuildGrid();
            _navValidationPassed = ValidateNavMap(rows);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SceneGameplay);
            Debug.Log("[GameBuilder] Built QuarantineLevel.unity");
        }

        private static ExtractionZone BuildExtractionGate(Transform parent, ObjectiveManager objectives, AudioManager audio)
        {
            GameObject root = CreateChild("ExtractionGate", parent);
            root.layer = LayerWall;
            root.transform.position = new Vector3(GatePosition.x, GatePosition.y, 0f);

            BoxCollider2D barrier = root.AddComponent<BoxCollider2D>();
            barrier.size = new Vector2(0.55f, 2f);

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(3.1f, 5.4f);
            trigger.offset = new Vector2(-1.2f, 0f);

            SpriteRenderer glow = CreateSprite("GateGlow", root.transform, _uiCircle, new Color(1f, 0.3f, 0.16f, 0.3f), "FX", 7,
                new Vector3(0f, 0f, 0f), new Vector3(3.1f, 5.0f, 1f));

            Transform doorTop = CreateDoorPanel(root.transform, "DoorTop", new Vector3(0f, 0.52f, 0f));
            Transform doorBottom = CreateDoorPanel(root.transform, "DoorBottom", new Vector3(0f, -0.52f, 0f));

            CreateSprite("GateFrameTop", root.transform, _uiFlat, new Color(0.55f, 0.24f, 0.1f), "Props", 9,
                new Vector3(0f, 1.12f, 0f), new Vector3(1.2f, 0.12f, 1f));
            CreateSprite("GateFrameBottom", root.transform, _uiFlat, new Color(0.55f, 0.24f, 0.1f), "Props", 9,
                new Vector3(0f, -1.12f, 0f), new Vector3(1.2f, 0.12f, 1f));

            GameObject lightObject = CreateChild("GateLight", root.transform);
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.28f, 0.14f);
            light.intensity = 1.5f;
            light.pointLightInnerRadius = 0.5f;
            light.pointLightOuterRadius = 4.4f;
            light.shadowsEnabled = false;

            TextMesh label = CreateWorldLabel("GateLabel", root.transform, "EXTRACTION GATE // SEALED",
                new Vector3(0f, 2.25f, 0f), 0.058f, new Color(1f, 0.4f, 0.26f, 0.95f));

            ExtractionZone zone = root.AddComponent<ExtractionZone>();
            zone.objectives = objectives;
            zone.audioManager = audio;
            zone.barrierCollider = barrier;
            zone.extractionTrigger = trigger;
            zone.leftDoor = doorTop;
            zone.rightDoor = doorBottom;
            zone.glowRenderer = glow;
            zone.statusLight = light;
            zone.worldLabel = label;
            return zone;
        }

        private static Transform CreateDoorPanel(Transform parent, string name, Vector3 position)
        {
            SpriteRenderer panel = CreateSprite(name, parent, _uiFlat, new Color(0.42f, 0.44f, 0.4f), "Props", 8, position,
                new Vector3(0.98f, 0.96f, 1f));
            CreateSprite("Stripe", panel.transform, _uiFlat, new Color(0.9f, 0.5f, 0.12f, 0.9f), "Props", 9,
                new Vector3(0f, 0f, 0f), new Vector3(0.95f, 0.12f, 1f));
            return panel.transform;
        }

        private static void BuildFloor(Transform parent)
        {
            GameObject floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(parent, false);

            CreateFloorRect(floorRoot.transform, "GroundBase", 0, 0, MapWidth, MapHeight, _tileStreet,
                new Color(0.44f, 0.48f, 0.45f), -20);

            CreateFloorRect(floorRoot.transform, "MaintenanceFloor", 1, 1, 13, 9, _tileMaintenance,
                new Color(0.46f, 0.54f, 0.44f), -18);
            CreateFloorRect(floorRoot.transform, "SecurityFloor", 1, 24, 13, 9, _tileSecurity,
                new Color(0.62f, 0.68f, 0.7f), -17);
            CreateFloorRect(floorRoot.transform, "ControlFloor", 29, 24, 14, 9, _tileControl,
                new Color(0.42f, 0.54f, 0.62f), -17);
            CreateFloorRect(floorRoot.transform, "ExtractionFloor", 30, 1, 13, 9, _tileExtraction,
                new Color(0.64f, 0.68f, 0.68f), -17);
            CreateFloorRect(floorRoot.transform, "BunkerFloor", 18, 16, 8, 3, _tileCorridor,
                new Color(0.36f, 0.42f, 0.36f), -17);
            CreateFloorRect(floorRoot.transform, "NorthPlazaFloor", 15, 24, 13, 9, _tileCorridor,
                new Color(0.4f, 0.46f, 0.42f), -18);
            CreateFloorRect(floorRoot.transform, "YardStain", 18, 9, 9, 4, _tileMaintenance,
                new Color(0.3f, 0.34f, 0.3f), -19);
        }

        private static void CreateFloorRect(Transform parent, string name, int x, int y, int width, int height,
            Sprite sprite, Color tint, int order)
        {
            SpriteRenderer renderer = CreateSprite(name, parent, sprite, tint, "Ground", order,
                new Vector3(x + width * 0.5f, y + height * 0.5f, 0f), Vector3.one);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, height);
        }

        private static void BuildWalls(Transform parent, char[,] map)
        {
            GameObject walls = new GameObject("Walls");
            walls.transform.SetParent(parent, false);

            for (int y = 0; y < MapHeight; y++)
            {
                int x = 0;
                while (x < MapWidth)
                {
                    if (map[x, y] != '#')
                    {
                        x++;
                        continue;
                    }

                    int start = x;
                    while (x < MapWidth && map[x, y] == '#')
                    {
                        x++;
                    }

                    int length = x - start;
                    Color tint = ((start + y) % 3) switch
                    {
                        0 => new Color(0.4f, 0.42f, 0.4f),
                        1 => new Color(0.35f, 0.37f, 0.35f),
                        _ => new Color(0.44f, 0.45f, 0.42f)
                    };

                    SpriteRenderer renderer = CreateSprite($"Wall_{start}_{y}", walls.transform, _tileWall, tint, "Props", 6,
                        new Vector3(start + length * 0.5f, y + 0.5f, 0f), Vector3.one);
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.size = new Vector2(length, 1f);
                    renderer.gameObject.layer = LayerWall;

                    BoxCollider2D collider = renderer.gameObject.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(length, 1f);
                }
            }
        }

        private static GameObject BuildProps(Transform parent)
        {
            GameObject props = new GameObject("Props");
            props.transform.SetParent(parent, false);

            for (int i = 0; i < CrateCells.Length; i++)
            {
                Vector2Int cell = CrateCells[i];
                Sprite sprite = i % 2 == 0 ? _tileCrate : _tileCrate2;
                SpriteRenderer crate = CreateSprite("Crate_" + i, props.transform, sprite, new Color(0.82f, 0.78f, 0.7f),
                    "Props", 5, new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f), new Vector3(0.94f, 0.94f, 1f));
                crate.gameObject.layer = LayerWall;
                BoxCollider2D collider = crate.gameObject.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(0.9f, 0.9f);
            }

            AddProp(props.transform, "PalletA", _tilePallet, new Vector3(12.4f, 7.2f, 0f), 1.05f, 4);
            AddProp(props.transform, "PalletB", _tilePallet, new Vector3(31.6f, 29.6f, 0f), 1.1f, 4);
            AddProp(props.transform, "PalletC", _tilePallet, new Vector3(21.5f, 12.6f, 0f), 1f, 4);

            AddProp(props.transform, "PapersA", _tilePapers, new Vector3(5.8f, 3.1f, 0f), 0.78f, 3);
            AddProp(props.transform, "PapersB", _tilePapers, new Vector3(9.4f, 5.6f, 0f), 0.7f, 3);
            AddProp(props.transform, "PapersC", _tilePapers, new Vector3(33.2f, 8.4f, 0f), 0.8f, 3);
            AddProp(props.transform, "PapersD", _tilePapers, new Vector3(5.0f, 26.2f, 0f), 0.7f, 3);
            AddProp(props.transform, "PapersE", _tilePapers, new Vector3(38.2f, 17.0f, 0f), 0.75f, 3);

            AddProp(props.transform, "DebrisA", _tileDebris1, new Vector3(14.6f, 12.8f, 0f), 0.9f, 3);
            AddProp(props.transform, "DebrisB", _tileDebris2, new Vector3(26.2f, 18.4f, 0f), 0.9f, 3);
            AddProp(props.transform, "DebrisC", _tileDebris3, new Vector3(31.5f, 14.5f, 0f), 0.9f, 3);
            AddProp(props.transform, "DebrisD", _tileDebris1, new Vector3(7.8f, 21.2f, 0f), 0.8f, 3);
            AddProp(props.transform, "DebrisE", _tileDebris2, new Vector3(23.4f, 26.1f, 0f), 0.85f, 3);
            AddProp(props.transform, "DebrisF", _tileDebris3, new Vector3(19.2f, 4.8f, 0f), 0.8f, 3);

            AddProp(props.transform, "MossA", _tileBush, new Vector3(2.2f, 2.2f, 0f), 1.2f, 2, new Color(0.24f, 0.4f, 0.24f, 0.55f));
            AddProp(props.transform, "MossB", _tileBush2, new Vector3(12.8f, 8.9f, 0f), 1.05f, 2, new Color(0.34f, 0.3f, 0.14f, 0.5f));
            AddProp(props.transform, "MossC", _tileBush, new Vector3(31.0f, 26.8f, 0f), 1.15f, 2, new Color(0.24f, 0.4f, 0.24f, 0.5f));

            AddConsole(props.transform, "SecurityConsole", new Vector3(3.0f, 30.4f, 0f));
            AddConsole(props.transform, "ControlConsoleA", new Vector3(40.2f, 30.2f, 0f));
            AddConsole(props.transform, "ControlConsoleB", new Vector3(40.2f, 26.6f, 0f));
            AddConsole(props.transform, "ExtractionConsole", new Vector3(40.6f, 7.6f, 0f));

            CreateSprite("YardStripeA", props.transform, _uiFlat, new Color(0.92f, 0.6f, 0.12f, 0.35f), "Props", 2,
                new Vector3(22f, 13.5f, 0f), new Vector3(7f, 0.08f, 1f));
            CreateSprite("YardStripeB", props.transform, _uiFlat, new Color(0.06f, 0.06f, 0.05f, 0.4f), "Props", 2,
                new Vector3(22f, 13.35f, 0f), new Vector3(7f, 0.08f, 1f));

            return props;
        }

        private static void AddProp(Transform parent, string name, Sprite sprite, Vector3 position, float scale, int order,
            Color? tint = null)
        {
            CreateSprite(name, parent, sprite, tint ?? Color.white, "Props", order, position, new Vector3(scale, scale, 1f));
        }

        private static void AddConsole(Transform parent, string name, Vector3 position)
        {
            SpriteRenderer console = CreateSprite(name, parent, _tileConsole, new Color(0.82f, 0.84f, 0.82f), "Props", 5,
                position, new Vector3(1.55f, 1.55f, 1f));
            console.gameObject.layer = LayerWall;
            BoxCollider2D collider = console.gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.4f, 1.2f);
            collider.offset = new Vector2(0f, 0.1f);

            CreateSprite("ConsoleGlow", console.transform, _uiFlat, new Color(0.45f, 0.95f, 0.85f, 0.5f), "Props", 6,
                new Vector3(0f, -0.12f, 0f), new Vector3(0.62f, 0.18f, 1f));
        }

        private static void BuildRoomLabels(Transform parent)
        {
            GameObject labels = new GameObject("Signage");
            labels.transform.SetParent(parent, false);

            CreateWorldLabel("SignMaintenance", labels.transform, "MAINTENANCE ENTRANCE", new Vector3(7.2f, 9.0f, 0f),
                0.055f, new Color(0.66f, 0.78f, 0.62f, 0.8f));
            CreateWorldLabel("SignSecurity", labels.transform, "SECURITY OFFICE", new Vector3(8.6f, 31.4f, 0f),
                0.062f, new Color(0.5f, 0.95f, 0.95f, 0.9f));
            CreateWorldLabel("SignControl", labels.transform, "CONTROL ROOM", new Vector3(33.8f, 31.4f, 0f),
                0.062f, new Color(0.5f, 0.95f, 0.95f, 0.9f));
            CreateWorldLabel("SignExtraction", labels.transform, "EXTRACTION HALL 07", new Vector3(33.0f, 9.0f, 0f),
                0.058f, new Color(0.6f, 0.95f, 0.7f, 0.9f));
            CreateWorldLabel("SignYard", labels.transform, "SERVICE YARD", new Vector3(21.0f, 20.9f, 0f),
                0.075f, new Color(0.58f, 0.62f, 0.54f, 0.55f));
            CreateWorldLabel("SignNorth", labels.transform, "NORTH SERVICE ROAD", new Vector3(21.0f, 32.0f, 0f),
                0.05f, new Color(0.62f, 0.66f, 0.56f, 0.55f));
        }

        private static void BuildLighting(Transform parent)
        {
            CreateGlobalLight(new Color(0.37f, 0.47f, 0.52f), 0.58f);

            GameObject lights = new GameObject("Lights");
            lights.transform.SetParent(parent, false);

            AddRoomLight(lights.transform, "MaintenanceLight", new Vector3(4.2f, 7.4f, 0f), new Color(1f, 0.8f, 0.52f), 1.15f, 6.5f, true);
            AddRoomLight(lights.transform, "SecurityLight", new Vector3(6.5f, 27.8f, 0f), new Color(0.5f, 0.95f, 1f), 1.35f, 7.2f, false);
            AddRoomLight(lights.transform, "ControlLight", new Vector3(36.0f, 28.4f, 0f), new Color(0.45f, 0.95f, 1f), 1.5f, 7.4f, false);
            AddRoomLight(lights.transform, "GateLight", new Vector3(37.5f, 5.0f, 0f), new Color(0.55f, 1f, 0.62f), 1.6f, 6.2f, false);
            AddRoomLight(lights.transform, "YardLight", new Vector3(21.0f, 12.5f, 0f), new Color(1f, 0.74f, 0.44f), 1.0f, 10f, true);
            AddRoomLight(lights.transform, "NorthLight", new Vector3(21.0f, 27.5f, 0f), new Color(1f, 0.45f, 0.3f), 1.1f, 7.5f, true);
            AddRoomLight(lights.transform, "WestLight", new Vector3(7.0f, 17.0f, 0f), new Color(0.85f, 0.9f, 0.7f), 0.85f, 7f, true);
            AddRoomLight(lights.transform, "EastLight", new Vector3(36.0f, 17.0f, 0f), new Color(0.85f, 0.9f, 0.7f), 0.85f, 7f, true);
            AddRoomLight(lights.transform, "BunkerLight", new Vector3(21.5f, 17.2f, 0f), new Color(1f, 0.5f, 0.32f), 1.0f, 4.8f, true);
        }

        private static void AddRoomLight(Transform parent, string name, Vector3 position, Color color, float intensity,
            float radius, bool flicker)
        {
            CreateSprite(name + "Glow", parent, _uiCircle, new Color(color.r, color.g, color.b, 0.09f), "FX", 6,
                position, new Vector3(radius * 0.55f, radius * 0.55f, 1f));
            CreatePointLight(parent, name, position, color, intensity, radius, flicker);
        }

        private static void CreateZone(Transform parent, string name, Vector2 center, Vector2 size, string title,
            string subtitle, HUDController hud)
        {
            GameObject zoneObject = CreateChild(name, parent);
            zoneObject.transform.position = new Vector3(center.x, center.y, 0f);

            BoxCollider2D collider = zoneObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;

            ZoneTrigger zone = zoneObject.AddComponent<ZoneTrigger>();
            zone.zoneName = title;
            zone.zoneSubtitle = subtitle;
            zone.hud = hud;
            _zoneTriggers.Add(zone);
        }

        private static char[,] BuildLevelMap()
        {
            char[,] map = new char[MapWidth, MapHeight];
            for (int x = 0; x < MapWidth; x++)
            {
                for (int y = 0; y < MapHeight; y++)
                {
                    map[x, y] = '.';
                }
            }

            for (int x = 0; x < MapWidth; x++)
            {
                map[x, 0] = '#';
                map[x, MapHeight - 1] = '#';
            }

            for (int y = 0; y < MapHeight; y++)
            {
                map[0, y] = '#';
                map[MapWidth - 1, y] = '#';
            }

            // South-west maintenance entrance.
            WallH(map, 10, 1, 14, 4, 5);
            WallV(map, 14, 1, 9);

            // North-west security office.
            WallH(map, 23, 1, 14, 6, 7);
            WallV(map, 14, 24, 32);

            // North-east control room.
            WallH(map, 23, 29, 42, 34, 35);
            WallV(map, 28, 24, 32);

            // South-east extraction hall and gate chamber.
            WallH(map, 10, 29, 42, 35, 36);
            WallV(map, 29, 1, 9);
            WallV(map, 37, 1, 9, 4, 5);

            // Central storage bunker with north/south doorways.
            WallV(map, 17, 15, 19);
            WallV(map, 26, 15, 19);
            WallH(map, 19, 17, 26, 21, 22);
            WallH(map, 15, 17, 26, 21, 22);

            return map;
        }

        private static void WallH(char[,] map, int y, int x0, int x1, int gapStart, int gapEnd)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (x >= gapStart && x <= gapEnd)
                {
                    continue;
                }
                map[x, y] = '#';
            }
        }

        private static void WallV(char[,] map, int x, int y0, int y1, int gapStart = -1, int gapEnd = -1)
        {
            for (int y = y0; y <= y1; y++)
            {
                if (gapStart >= 0 && y >= gapStart && y <= gapEnd)
                {
                    continue;
                }
                map[x, y] = '#';
            }
        }

        private static string[] RowsFromMap(char[,] map)
        {
            string[] rows = new string[MapHeight];
            for (int y = 0; y < MapHeight; y++)
            {
                char[] line = new char[MapWidth];
                for (int x = 0; x < MapWidth; x++)
                {
                    line[x] = map[x, y];
                }
                rows[y] = new string(line);
            }
            return rows;
        }

        private static bool ValidateNavMap(string[] rows)
        {
            Vector2Int start = CellOf(SpawnPosition);
            Vector2Int key = CellOf(KeycardPosition);
            Vector2Int relay = CellOf(RelayPosition);
            Vector2Int gate = CellOf(GateApproach);

            bool ok = true;
            ok &= ValidateTarget(rows, start, key, "security keycard", KeycardPosition);
            ok &= ValidateTarget(rows, start, relay, "evacuation relay", RelayPosition);
            ok &= ValidateTarget(rows, start, gate, "extraction gate", GateApproach);

            for (int i = 0; i < ZombieSpawns.Length; i++)
            {
                Vector2Int cell = CellOf(ZombieSpawns[i]);
                if (!IsFloor(rows, cell.x, cell.y))
                {
                    Debug.LogError($"[GameBuilder] Zombie spawn {ZombieIds[i]} at {ZombieSpawns[i]} is inside a wall.");
                    ok = false;
                }
            }

            if (!ok)
            {
                Debug.LogError("[GameBuilder] Level navigation validation FAILED.");
            }

            return ok;
        }

        private static bool ValidateTarget(string[] rows, Vector2Int start, Vector2Int target, string label, Vector2 world)
        {
            if (!IsFloor(rows, target.x, target.y))
            {
                Debug.LogError($"[GameBuilder] Target '{label}' at {world} is inside a wall.");
                return false;
            }

            if (!IsReachable(rows, start, target))
            {
                Debug.LogError($"[GameBuilder] Target '{label}' at {world} is not reachable from the spawn.");
                return false;
            }

            Debug.Log($"[GameBuilder] Nav OK: spawn -> {label} ({target.x},{target.y}).");
            return true;
        }

        private static bool IsReachable(string[] rows, Vector2Int start, Vector2Int target)
        {
            if (!IsFloor(rows, start.x, start.y))
            {
                return false;
            }

            bool[,] visited = new bool[MapWidth, MapHeight];
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            visited[start.x, start.y] = true;

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == target)
                {
                    return true;
                }

                for (int i = 0; i < 4; i++)
                {
                    int nx = current.x + (i == 0 ? 1 : i == 1 ? -1 : 0);
                    int ny = current.y + (i == 2 ? 1 : i == 3 ? -1 : 0);
                    if (!IsFloor(rows, nx, ny) || visited[nx, ny])
                    {
                        continue;
                    }

                    visited[nx, ny] = true;
                    queue.Enqueue(new Vector2Int(nx, ny));
                }
            }

            return false;
        }

        private static bool IsFloor(string[] rows, int x, int y)
        {
            return rows != null && y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] != '#';
        }

        private static Vector2Int CellOf(Vector2 position)
        {
            return new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneMenu, true),
                new EditorBuildSettingsScene(SceneGameplay, true)
            };

            PlayerSettings.companyName = "ETs Intelligent Game";
            PlayerSettings.productName = "Dead Signal: Quarantine Run";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.ets.deadsignal");

            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            if (pipeline != null)
            {
                GraphicsSettings.defaultRenderPipeline = pipeline;
                int previousQuality = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                QualitySettings.SetQualityLevel(previousQuality, false);
                Debug.Log("[GameBuilder] URP 2D render pipeline assigned.");
            }
            else
            {
                Debug.LogWarning("[GameBuilder] URP asset not found; Light2D will not render correctly.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[GameBuilder] Build settings configured (MainMenu -> QuarantineLevel).");
        }

        private static bool ValidateLevelConnectivity()
        {
            return _navValidationPassed;
        }

        private static void BuildStandalone()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Debug.LogError("[GameBuilder] Windows 64-bit build support is not installed.");
                return;
            }

            string directory = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows");
            Directory.CreateDirectory(directory);
            string output = Path.Combine(directory, "DeadSignal.exe");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { SceneMenu, SceneGameplay },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            // Start from an empty scene so additive scene lighting analysis does not
            // run against the already-open gameplay scene (duplicate global light errors).
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[GameBuilder] Build {summary.result}: {summary.outputPath} " +
                      $"({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings)");

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Standalone build failed: " + summary.result);
            }
        }

        [MenuItem("Dead Signal/Build Windows Player", false, 20)]
        private static void BuildWindowsPlayerMenu()
        {
            try
            {
                ConfigureBuildSettings();
                BuildStandalone();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Dead Signal", "Build failed. Check the Console for details.", "OK");
            }
        }
    }
}
