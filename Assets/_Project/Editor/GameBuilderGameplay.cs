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
        private static bool _navValidationPassed;

        private static string ScenePathFor(LevelDefinition level)
        {
            return Root + "/Scenes/" + level.sceneName + ".unity";
        }

        private static string[] BuildScenePaths()
        {
            var paths = new List<string> { SceneMenu };
            foreach (LevelDefinition level in LevelCatalog.All)
            {
                paths.Add(ScenePathFor(level));
            }
            return paths.ToArray();
        }

        private static void BuildGameplayScene(LevelDefinition level)
        {
            _zoneTriggers.Clear();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            string[] rows = level.mapRows;

            GameObject levelRoot = new GameObject("Level");
            GameObject gridObject = CreateChild("LevelGrid", levelRoot.transform);
            LevelGrid levelGrid = gridObject.AddComponent<LevelGrid>();
            levelGrid.width = MapWidth;
            levelGrid.height = MapHeight;
            levelGrid.cellSize = 1f;
            levelGrid.origin = Vector2.zero;
            levelGrid.rows = rows;

            BuildFloor(levelRoot.transform, level.floors);
            BuildWalls(levelRoot.transform, rows);
            GameObject propsRoot = BuildProps(levelRoot.transform, level);

            PropScatter scatter = propsRoot.AddComponent<PropScatter>();
            scatter.grid = levelGrid;
            Vector2[] avoid = new Vector2[level.zombieSpawns.Length + 5];
            avoid[0] = level.spawnPosition;
            avoid[1] = level.keycardPosition;
            avoid[2] = level.relayPosition;
            avoid[3] = level.gateApproach;
            avoid[4] = level.gatePosition;
            level.zombieSpawns.CopyTo(avoid, 5);
            scatter.avoidPoints = avoid;

            BuildRoomLabels(levelRoot.transform, level.labels);
            BuildLighting(levelRoot.transform, level.globalLight, level.globalIntensity, level.lights);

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
            player.transform.position = new Vector3(level.spawnPosition.x, level.spawnPosition.y, 0f);

            PlayerController2D controller = player.GetComponent<PlayerController2D>();
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
            controller.audioManager = audio;
            health.audioManager = audio;

            Camera camera = CreateCamera(new Vector3(level.spawnPosition.x, level.spawnPosition.y, -10f), 7.3f,
                level.cameraBackground, true);
            CameraFollow2D follow = camera.GetComponent<CameraFollow2D>();
            follow.target = player.transform;
            follow.bounds = new Rect(0f, 0f, MapWidth, MapHeight);
            CameraShake2D shake = camera.GetComponent<CameraShake2D>();
            health.cameraShake = shake;
            follow.shake = shake;

            GameObject hudObject = new GameObject("HUD");
            HUDController hud = hudObject.AddComponent<HUDController>();
            BuildGameplayHUD(hud);
            hud.player = controller;
            hud.playerHealth = health;
            hud.signalTag = level.hudTag;
            interactor.hud = hud;

            GameObject objectiveObject = new GameObject("Objectives");
            ObjectiveManager objectives = objectiveObject.AddComponent<ObjectiveManager>();
            objectives.hud = hud;
            objectives.audioManager = audio;

            GameObject keycard = (GameObject)PrefabUtility.InstantiatePrefab(_keycardPrefab);
            keycard.name = "Keycard";
            keycard.transform.position = new Vector3(level.keycardPosition.x, level.keycardPosition.y, 0f);
            KeycardPickup keycardPickup = keycard.GetComponent<KeycardPickup>();
            keycardPickup.objectives = objectives;
            keycardPickup.audioManager = audio;

            GameObject relayObject = (GameObject)PrefabUtility.InstantiatePrefab(_relayPrefab);
            relayObject.name = "RelayTerminal";
            relayObject.transform.position = new Vector3(level.relayPosition.x, level.relayPosition.y, 0f);
            RelayTerminal relay = relayObject.GetComponent<RelayTerminal>();
            relay.objectives = objectives;
            relay.audioManager = audio;

            ExtractionZone extraction = BuildExtractionGate(levelRoot.transform, objectives, audio, level.gatePosition);

            objectives.keycard = keycardPickup;
            objectives.relay = relay;
            objectives.extractionZone = extraction;

            List<ZombieBrain> zombies = new List<ZombieBrain>();
            for (int i = 0; i < level.zombieSpawns.Length; i++)
            {
                Vector2 position = level.zombieSpawns[i];
                GameObject zombie = (GameObject)PrefabUtility.InstantiatePrefab(_zombiePrefab);
                zombie.name = "Zombie_Z-" + (i + 1).ToString("00");
                zombie.transform.position = new Vector3(position.x, position.y, 0f);

                ZombieBrain brain = zombie.GetComponent<ZombieBrain>();
                brain.zombieId = "Z-" + (i + 1).ToString("00");
                brain.pathfinder = pathfinder;
                brain.player = controller;
                brain.playerHealth = health;
                brain.audioManager = audio;
                brain.homePosition = position;
                brain.hearingRadius = level.zombieHearing[i];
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
            gameManager.gameplayScene = level.sceneName;
            gameManager.introMessage = level.introBanner;

            hud.objectives = objectives;
            hud.gameManager = gameManager;

            foreach (ZoneDef zone in level.zones)
            {
                CreateZone(levelRoot.transform, zone.name, zone.center, zone.size, zone.title, zone.subtitle, hud);
            }

            GameObject debugObject = new GameObject("AIDebug");
            AIDebugController debug = debugObject.AddComponent<AIDebugController>();
            debug.worldCamera = camera;
            debug.player = controller;
            debug.zombies = zombies.ToArray();

            Physics2D.SyncTransforms();
            pathfinder.BuildGrid();
            if (!ValidateNavMap(rows, level))
            {
                _navValidationPassed = false;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePathFor(level));
            Debug.Log("[GameBuilder] Built " + level.sceneName + ".unity (" + level.title + ")");
        }

        private static ExtractionZone BuildExtractionGate(Transform parent, ObjectiveManager objectives, AudioManager audio, Vector2 gatePosition)
        {
            GameObject root = CreateChild("ExtractionGate", parent);
            root.layer = LayerWall;
            root.transform.position = new Vector3(gatePosition.x, gatePosition.y, 0f);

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

        private static void BuildFloor(Transform parent, FloorRegion[] regions)
        {
            GameObject floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(parent, false);

            foreach (FloorRegion region in regions)
            {
                CreateFloorRect(floorRoot.transform, region.name, region.x, region.y, region.width, region.height,
                    FloorSprite(region.tile), region.tint, region.order);
            }
        }

        private static Sprite FloorSprite(FloorTile tile)
        {
            switch (tile)
            {
                case FloorTile.Maintenance: return _tileMaintenance;
                case FloorTile.Corridor: return _tileCorridor;
                case FloorTile.Control: return _tileControl;
                case FloorTile.Extraction: return _tileExtraction;
                case FloorTile.Security: return _tileSecurity;
                default: return _tileStreet;
            }
        }

        private static void CreateFloorRect(Transform parent, string name, int x, int y, int width, int height,
            Sprite sprite, Color tint, int order)
        {
            SpriteRenderer renderer = CreateSprite(name, parent, sprite, tint, "Ground", order,
                new Vector3(x + width * 0.5f, y + height * 0.5f, 0f), Vector3.one);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, height);
        }

        private static void BuildWalls(Transform parent, string[] rows)
        {
            GameObject walls = new GameObject("Walls");
            walls.transform.SetParent(parent, false);

            for (int y = 0; y < MapHeight; y++)
            {
                int x = 0;
                while (x < MapWidth)
                {
                    if (rows[y][x] != '#')
                    {
                        x++;
                        continue;
                    }

                    int start = x;
                    while (x < MapWidth && rows[y][x] == '#')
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

        private static GameObject BuildProps(Transform parent, LevelDefinition level)
        {
            GameObject props = new GameObject("Props");
            props.transform.SetParent(parent, false);

            for (int i = 0; i < level.crateCells.Length; i++)
            {
                Vector2Int cell = level.crateCells[i];
                Sprite sprite = i % 2 == 0 ? _tileCrate : _tileCrate2;
                SpriteRenderer crate = CreateSprite("Crate_" + i, props.transform, sprite, new Color(0.82f, 0.78f, 0.7f),
                    "Props", 5, new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f), new Vector3(0.94f, 0.94f, 1f));
                crate.gameObject.layer = LayerWall;
                BoxCollider2D collider = crate.gameObject.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(0.9f, 0.9f);
            }

            foreach (PropDef prop in level.props)
            {
                AddDecorProp(props.transform, prop);
            }

            for (int i = 0; i < level.consoles.Length; i++)
            {
                AddConsole(props.transform, "Console_" + i, new Vector3(level.consoles[i].x, level.consoles[i].y, 0f));
            }

            return props;
        }

        private static void AddDecorProp(Transform parent, PropDef prop)
        {
            CreateSprite(prop.name, parent, DecorSpriteFor(prop.sprite), prop.tint, "Props", prop.order,
                new Vector3(prop.position.x, prop.position.y, 0f), new Vector3(prop.scale.x, prop.scale.y, 1f));
        }

        private static Sprite DecorSpriteFor(DecorSprite sprite)
        {
            switch (sprite)
            {
                case DecorSprite.Pallet: return _tilePallet;
                case DecorSprite.Papers: return _tilePapers;
                case DecorSprite.Debris1: return _tileDebris1;
                case DecorSprite.Debris2: return _tileDebris2;
                case DecorSprite.Debris3: return _tileDebris3;
                case DecorSprite.Bush: return _tileBush;
                case DecorSprite.Bush2: return _tileBush2;
                default: return _uiFlat;
            }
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

        private static void BuildRoomLabels(Transform parent, LabelDef[] labels)
        {
            GameObject labelsRoot = new GameObject("Signage");
            labelsRoot.transform.SetParent(parent, false);

            foreach (LabelDef label in labels)
            {
                CreateWorldLabel(label.text, labelsRoot.transform, label.text,
                    new Vector3(label.position.x, label.position.y, 0f), label.size, label.color);
            }
        }

        private static void BuildLighting(Transform parent, Color globalLight, float globalIntensity, LightDef[] lights)
        {
            CreateGlobalLight(globalLight, globalIntensity);

            GameObject lightsRoot = new GameObject("Lights");
            lightsRoot.transform.SetParent(parent, false);

            foreach (LightDef light in lights)
            {
                AddRoomLight(lightsRoot.transform, light.name, new Vector3(light.position.x, light.position.y, 0f),
                    light.color, light.intensity, light.radius, light.flicker);
            }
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

        private static bool ValidateNavMap(string[] rows, LevelDefinition level)
        {
            bool ok = true;

            if (rows == null || rows.Length != MapHeight)
            {
                Debug.LogError($"[GameBuilder] {level.sceneName}: map must have {MapHeight} rows.");
                return false;
            }

            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y] == null || rows[y].Length != MapWidth)
                {
                    Debug.LogError($"[GameBuilder] {level.sceneName}: map row {y} must have {MapWidth} columns.");
                    return false;
                }
            }

            Vector2Int start = CellOf(level.spawnPosition);
            if (!IsFloor(rows, start.x, start.y))
            {
                Debug.LogError($"[GameBuilder] {level.sceneName}: player spawn at {level.spawnPosition} is inside a wall.");
                ok = false;
            }

            Vector2Int key = CellOf(level.keycardPosition);
            Vector2Int relay = CellOf(level.relayPosition);
            Vector2Int gate = CellOf(level.gateApproach);

            ok &= ValidateTarget(rows, start, key, "security keycard", level.keycardPosition, level.sceneName);
            ok &= ValidateTarget(rows, start, relay, "evacuation relay", level.relayPosition, level.sceneName);
            ok &= ValidateTarget(rows, start, gate, "extraction gate", level.gateApproach, level.sceneName);

            if (level.zombieHearing == null || level.zombieHearing.Length != level.zombieSpawns.Length)
            {
                Debug.LogError($"[GameBuilder] {level.sceneName}: zombie hearing array must match zombie spawn count.");
                ok = false;
            }

            for (int i = 0; i < level.zombieSpawns.Length; i++)
            {
                Vector2Int cell = CellOf(level.zombieSpawns[i]);
                if (!IsFloor(rows, cell.x, cell.y))
                {
                    Debug.LogError($"[GameBuilder] {level.sceneName}: zombie spawn Z-{(i + 1):00} at {level.zombieSpawns[i]} is inside a wall.");
                    ok = false;
                }
            }

            if (!ok)
            {
                Debug.LogError($"[GameBuilder] {level.sceneName}: level navigation validation FAILED.");
            }

            return ok;
        }

        private static bool ValidateTarget(string[] rows, Vector2Int start, Vector2Int target, string label, Vector2 world, string sceneName)
        {
            if (!IsFloor(rows, target.x, target.y))
            {
                Debug.LogError($"[GameBuilder] {sceneName}: Target '{label}' at {world} is inside a wall.");
                return false;
            }

            if (!IsReachable(rows, start, target))
            {
                Debug.LogError($"[GameBuilder] {sceneName}: Target '{label}' at {world} is not reachable from the spawn.");
                return false;
            }

            Debug.Log($"[GameBuilder] Nav OK: {sceneName} spawn -> {label} ({target.x},{target.y}).");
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
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(SceneMenu, true) };
            foreach (string path in BuildScenePaths())
            {
                if (path != SceneMenu)
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }
            EditorBuildSettings.scenes = scenes.ToArray();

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
            Debug.Log($"[GameBuilder] Build settings configured (MainMenu + {LevelCatalog.Count} gameplay scenes).");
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
                scenes = BuildScenePaths(),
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
