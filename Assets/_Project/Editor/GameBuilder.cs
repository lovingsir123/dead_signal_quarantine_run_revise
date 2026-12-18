using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Unity.Scripting.LifecycleManagement;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Generates all Dead Signal scenes, prefabs, UI and build settings from scratch.
    /// Run "Dead Signal/Rebuild Game" or call BuildAll from Unity batchmode.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class GameBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SceneMenu = Root + "/Scenes/MainMenu.unity";
        private const string SceneGameplay = Root + "/Scenes/QuarantineLevel.unity";
        private const string PrefabPlayerPath = Root + "/Prefabs/Player.prefab";
        private const string PrefabZombiePath = Root + "/Prefabs/Zombie.prefab";
        private const string PrefabKeycardPath = Root + "/Prefabs/Keycard.prefab";
        private const string PrefabRelayPath = Root + "/Prefabs/RelayTerminal.prefab";
        private const string MaterialPath = Root + "/Settings/SpriteLit.mat";

        private const int MapWidth = 44;
        private const int MapHeight = 34;

        // Runtime references resolved after assets are configured.
        private static Material _spriteMaterial;
        private static Font _titleFont;
        private static Font _narrowFont;

        private static Sprite _playerSprite;
        private static Sprite _playerHoldSprite;
        private static Sprite _zombieSprite;
        private static Sprite _zombieHoldSprite;
        private static Sprite _tileStreet;
        private static Sprite _tileMaintenance;
        private static Sprite _tileCorridor;
        private static Sprite _tileControl;
        private static Sprite _tileExtraction;
        private static Sprite _tileSecurity;
        private static Sprite _tileWall;
        private static Sprite _tileCrate;
        private static Sprite _tileCrate2;
        private static Sprite _tilePallet;
        private static Sprite _tilePapers;
        private static Sprite _tileBush;
        private static Sprite _tileBush2;
        private static Sprite _tileDebris1;
        private static Sprite _tileDebris2;
        private static Sprite _tileDebris3;
        private static Sprite _tileConsole;

        private static Sprite _uiButton;
        private static Sprite _uiFlat;
        private static Sprite _uiSliderBg;
        private static Sprite _uiSliderFill;
        private static Sprite _uiSliderHandle;
        private static Sprite _uiCheck;
        private static Sprite _uiCircle;
        private static Sprite _uiArrow;

        private static AudioClip _ambience;
        private static AudioClip _uiHover;
        private static AudioClip _uiClick;
        private static AudioClip _keycardSound;
        private static AudioClip _relaySound;
        private static AudioClip _relayPowerSound;
        private static AudioClip _gateSound;
        private static AudioClip _lockedSound;
        private static AudioClip _damageSound;
        private static AudioClip _zombieAttackSound;
        private static AudioClip _victorySound;
        private static AudioClip _defeatSound;
        private static AudioClip _footstepSound;
        private static AudioClip[] _groans;

        private static GameObject _playerPrefab;
        private static GameObject _zombiePrefab;
        private static GameObject _keycardPrefab;
        private static GameObject _relayPrefab;

        private static readonly List<ZoneTrigger> _zoneTriggers = new List<ZoneTrigger>();

        [MenuItem("Dead Signal/Rebuild Game", false, 1)]
        public static void BuildAll()
        {
            try
            {
                ResetState();
                EnsureFolders();
                EnsureLayersAndSortingLayers();
                ConfigureAssets();
                CreateSharedMaterial();
                CreatePrefabs();
                BuildMainMenuScene();
                _navValidationPassed = true;
                foreach (LevelDefinition level in LevelCatalog.All)
                {
                    BuildGameplayScene(level);
                }
                ConfigureBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                bool navOk = ValidateLevelConnectivity();
                Debug.Log($"[GameBuilder] Scene build complete. Navigation validation: {(navOk ? "PASS" : "FAIL")} ({LevelCatalog.Count} levels)");

                if (Application.isBatchMode)
                {
                    if (navOk)
                    {
                        BuildStandalone();
                    }
                    else
                    {
                        Debug.LogError("[GameBuilder] Skipping standalone build because navigation validation failed.");
                    }

                    EditorApplication.Exit(navOk ? 0 : 1);
                }
                else
                {
                    Debug.Log("[GameBuilder] Scenes rebuilt. Use Dead Signal/Build Windows Player to produce an executable.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void ResetState()
        {
            _zoneTriggers.Clear();
            _playerPrefab = null;
            _zombiePrefab = null;
            _keycardPrefab = null;
            _relayPrefab = null;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                Root,
                Root + "/Scenes",
                Root + "/Prefabs",
                Root + "/Art",
                Root + "/Art/Characters",
                Root + "/Art/Characters/Player",
                Root + "/Art/Characters/Zombie",
                Root + "/Art/Tiles",
                Root + "/Art/UI",
                Root + "/Audio",
                Root + "/Audio/Ambience",
                Root + "/Audio/Zombie",
                Root + "/Audio/UI",
                Root + "/Settings",
                Root + "/Scripts",
                Root + "/Editor"
            };

            foreach (string folder in folders)
            {
                Directory.CreateDirectory(folder);
            }

            AssetDatabase.Refresh();
        }

        private static void EnsureLayersAndSortingLayers()
        {
            Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            SerializedObject serialized = new SerializedObject(tagManager);

            SerializedProperty layers = serialized.FindProperty("layers");
            EnsureLayer(layers, "Wall");
            EnsureLayer(layers, "Player");
            EnsureLayer(layers, "Zombie");
            EnsureLayer(layers, "Interactable");

            SerializedProperty sortingLayers = serialized.FindProperty("m_SortingLayers");
            EnsureSortingLayer(sortingLayers, "Ground");
            EnsureSortingLayer(sortingLayers, "Shadows");
            EnsureSortingLayer(sortingLayers, "Props");
            EnsureSortingLayer(sortingLayers, "Characters");
            EnsureSortingLayer(sortingLayers, "FX");

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GameBuilder] Layers ready: Wall={LayerMask.NameToLayer("Wall")}, Player={LayerMask.NameToLayer("Player")}, Zombie={LayerMask.NameToLayer("Zombie")}, Interactable={LayerMask.NameToLayer("Interactable")}");
        }

        private static void EnsureLayer(SerializedProperty layers, string name)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                SerializedProperty element = layers.GetArrayElementAtIndex(i);
                if (element.stringValue == name)
                {
                    return;
                }
            }

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty element = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(element.stringValue))
                {
                    element.stringValue = name;
                    return;
                }
            }

            throw new InvalidOperationException("No free user layer slot for " + name);
        }

        private static void EnsureSortingLayer(SerializedProperty sortingLayers, string name)
        {
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty element = sortingLayers.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("name").stringValue == name)
                {
                    return;
                }
            }

            int index = sortingLayers.arraySize;
            sortingLayers.InsertArrayElementAtIndex(index);
            SerializedProperty added = sortingLayers.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("name").stringValue = name;
            added.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(name.GetHashCode()) & 0x7fffffff;
            added.FindPropertyRelative("locked").boolValue = false;
        }

        private static void ConfigureAssets()
        {
            ConfigureSprite(Root + "/Art/Characters/Player/survivor1_stand.png", 32f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(Root + "/Art/Characters/Player/survivor1_hold.png", 32f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(Root + "/Art/Characters/Zombie/zoimbie1_stand.png", 32f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(Root + "/Art/Characters/Zombie/zoimbie1_hold.png", 32f, true, 0f, FilterMode.Bilinear);

            string tiles = Root + "/Art/Tiles/";
            ConfigureSprite(tiles + "tile_07.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_09.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_10.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_11.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_12.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_32.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_42.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_44.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_129.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_130.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_156.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_159.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_160.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_181.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_184.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_263.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_264.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_292.png", 64f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(tiles + "tile_315.png", 64f, true, 0f, FilterMode.Bilinear);

            string ui = Root + "/Art/UI/";
            ConfigureSprite(ui + "button_rectangle_depth_border.png", 100f, true, 18f, FilterMode.Bilinear);
            ConfigureSprite(ui + "button_rectangle_flat.png", 100f, true, 10f, FilterMode.Bilinear);
            ConfigureSprite(ui + "slide_horizontal_grey.png", 100f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(ui + "slide_horizontal_color_section.png", 100f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(ui + "slide_hangle.png", 100f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(ui + "icon_checkmark.png", 100f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(ui + "icon_circle.png", 100f, true, 0f, FilterMode.Bilinear);
            ConfigureSprite(ui + "arrow_basic_e.png", 100f, true, 0f, FilterMode.Bilinear);

            AssetDatabase.Refresh();
            LoadAssets();

            if (_titleFont == null || _narrowFont == null || _playerSprite == null || _zombieSprite == null || _uiButton == null)
            {
                throw new InvalidOperationException("One or more required assets failed to import.");
            }
        }

        private static void ConfigureSprite(string path, float ppu, bool fullRect, float border, FilterMode filter)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Texture importer missing for " + path);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spriteBorder = border > 0f ? new Vector4(border, border, border, border) : Vector4.zero;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteExtrude = 1;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void LoadAssets()
        {
            _playerSprite = LoadSprite(Root + "/Art/Characters/Player/survivor1_stand.png");
            _playerHoldSprite = LoadSprite(Root + "/Art/Characters/Player/survivor1_hold.png");
            _zombieSprite = LoadSprite(Root + "/Art/Characters/Zombie/zoimbie1_stand.png");
            _zombieHoldSprite = LoadSprite(Root + "/Art/Characters/Zombie/zoimbie1_hold.png");

            _tileStreet = LoadSprite(Root + "/Art/Tiles/tile_07.png");
            _tileMaintenance = LoadSprite(Root + "/Art/Tiles/tile_09.png");
            _tileCorridor = LoadSprite(Root + "/Art/Tiles/tile_10.png");
            _tileControl = LoadSprite(Root + "/Art/Tiles/tile_11.png");
            _tileExtraction = LoadSprite(Root + "/Art/Tiles/tile_12.png");
            _tileSecurity = LoadSprite(Root + "/Art/Tiles/tile_42.png");
            _tileWall = LoadSprite(Root + "/Art/Tiles/tile_32.png");
            _tileCrate = LoadSprite(Root + "/Art/Tiles/tile_129.png");
            _tileCrate2 = LoadSprite(Root + "/Art/Tiles/tile_130.png");
            _tilePallet = LoadSprite(Root + "/Art/Tiles/tile_156.png");
            _tilePapers = LoadSprite(Root + "/Art/Tiles/tile_159.png");
            _tileBush = LoadSprite(Root + "/Art/Tiles/tile_181.png");
            _tileBush2 = LoadSprite(Root + "/Art/Tiles/tile_184.png");
            _tileDebris1 = LoadSprite(Root + "/Art/Tiles/tile_263.png");
            _tileDebris2 = LoadSprite(Root + "/Art/Tiles/tile_264.png");
            _tileDebris3 = LoadSprite(Root + "/Art/Tiles/tile_292.png");
            _tileConsole = LoadSprite(Root + "/Art/Tiles/tile_315.png");

            _uiButton = LoadSprite(Root + "/Art/UI/button_rectangle_depth_border.png");
            _uiFlat = LoadSprite(Root + "/Art/UI/button_rectangle_flat.png");
            _uiSliderBg = LoadSprite(Root + "/Art/UI/slide_horizontal_grey.png");
            _uiSliderFill = LoadSprite(Root + "/Art/UI/slide_horizontal_color_section.png");
            _uiSliderHandle = LoadSprite(Root + "/Art/UI/slide_hangle.png");
            _uiCheck = LoadSprite(Root + "/Art/UI/icon_checkmark.png");
            _uiCircle = LoadSprite(Root + "/Art/UI/icon_circle.png");
            _uiArrow = LoadSprite(Root + "/Art/UI/arrow_basic_e.png");

            _titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/UI/KenneyFuture.ttf");
            _narrowFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/UI/KenneyFutureNarrow.ttf");

            _ambience = LoadClip(Root + "/Audio/Ambience/ambient_horror.ogg");
            _uiHover = LoadClip(Root + "/Audio/UI/ui_hover.ogg");
            _uiClick = LoadClip(Root + "/Audio/UI/ui_click.ogg");
            _keycardSound = LoadClip(Root + "/Audio/UI/keycard.ogg");
            _relaySound = LoadClip(Root + "/Audio/UI/relay.ogg");
            _relayPowerSound = LoadClip(Root + "/Audio/UI/relay_power.ogg");
            _gateSound = LoadClip(Root + "/Audio/UI/gate_open.ogg");
            _lockedSound = LoadClip(Root + "/Audio/UI/locked.ogg");
            _damageSound = LoadClip(Root + "/Audio/UI/damage.ogg");
            _zombieAttackSound = LoadClip(Root + "/Audio/UI/zombie_attack.ogg");
            _victorySound = LoadClip(Root + "/Audio/UI/victory.ogg");
            _defeatSound = LoadClip(Root + "/Audio/UI/defeat.ogg");
            _footstepSound = LoadClip(Root + "/Audio/UI/footstep.ogg");

            _groans = new[]
            {
                LoadClip(Root + "/Audio/Zombie/groan_01.ogg"),
                LoadClip(Root + "/Audio/Zombie/groan_02.ogg"),
                LoadClip(Root + "/Audio/Zombie/groan_03.ogg"),
                LoadClip(Root + "/Audio/Zombie/groan_04.ogg")
            };
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning("[GameBuilder] Missing sprite: " + path);
            }
            return sprite;
        }

        private static AudioClip LoadClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[GameBuilder] Missing audio clip: " + path);
            }
            return clip;
        }

        private static void CreateSharedMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "SpriteLit" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            _spriteMaterial = material;
        }

        private static int LayerWall => LayerMask.NameToLayer("Wall");
        private static int LayerPlayer => LayerMask.NameToLayer("Player");
        private static int LayerZombie => LayerMask.NameToLayer("Zombie");
        private static int LayerInteractable => LayerMask.NameToLayer("Interactable");
        private static LayerMask WallMask => 1 << LayerWall;
        private static LayerMask InteractableMask => 1 << LayerInteractable;

        private static GameObject CreateChild(string name, Transform parent)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, Color color, string sortingLayer, int order, Vector3 localPosition, Vector3 localScale)
        {
            GameObject go = CreateChild(name, parent);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = order;
            if (_spriteMaterial != null)
            {
                renderer.sharedMaterial = _spriteMaterial;
            }
            return renderer;
        }

        private static void CreatePrefabs()
        {
            CreatePlayerPrefab();
            CreateZombiePrefab();
            CreateKeycardPrefab();
            CreateRelayPrefab();
            AssetDatabase.SaveAssets();
        }

        private static void CreatePlayerPrefab()
        {
            GameObject root = new GameObject("Player");
            root.tag = "Player";
            root.layer = LayerPlayer;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.mass = 1f;
            rb.linearDamping = 0f;

            // Circular footprint keeps the body solid no matter which of the eight
            // directions the artwork is rotated toward.
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.36f;
            collider.offset = new Vector2(0f, -0.08f);

            SpriteRenderer shadow = CreateSprite("Shadow", root.transform, _uiCircle, new Color(0f, 0f, 0f, 0.4f), "Shadows", 0, new Vector3(0f, -0.48f, 0f), new Vector3(0.95f, 0.52f, 1f));

            SpriteRenderer visual = CreateSprite("Visual", root.transform, _playerSprite, Color.white, "Characters", 10, new Vector3(0f, -0.05f, 0f), new Vector3(0.9f, 0.9f, 1f));

            GameObject lightObject = CreateChild("PlayerLight", root.transform);
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.88f, 0.66f);
            light.intensity = 0.75f;
            light.pointLightInnerRadius = 0.7f;
            light.pointLightOuterRadius = 5.2f;
            light.shadowsEnabled = false;

            PlayerController2D controller = root.AddComponent<PlayerController2D>();
            controller.visual = visual.transform;
            controller.visualRenderer = visual;

            CharacterAnimator2D animator = root.AddComponent<CharacterAnimator2D>();
            animator.spriteRenderer = visual;
            animator.idleSprite = _playerSprite;
            animator.walkSprite = _playerHoldSprite;
            animator.shadow = shadow.transform;
            animator.footstepDriven = true;
            animator.rotationStep = 45f;
            animator.rotationSpeed = 15f;
            animator.bobAmount = 0.038f;
            animator.bobSpeed = 11.5f;
            animator.walkFrameInterval = 0.16f;
            controller.animator = animator;

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            health.maxHealth = 100;
            health.startingHealth = 100;
            health.damageCooldown = 0.65f;
            health.bodyRenderer = visual;

            PlayerInteractor interactor = root.AddComponent<PlayerInteractor>();
            interactor.interactRange = 1.9f;
            interactor.interactableMask = InteractableMask;
            interactor.wallMask = WallMask;
            interactor.probeOrigin = root.transform;

            _playerPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPlayerPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateZombiePrefab()
        {
            GameObject root = new GameObject("Zombie");
            root.layer = LayerZombie;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.mass = 1.25f;
            rb.linearDamping = 0f;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.38f;
            collider.offset = new Vector2(0f, -0.05f);

            SpriteRenderer shadow = CreateSprite("Shadow", root.transform, _uiCircle, new Color(0f, 0f, 0f, 0.38f), "Shadows", 0, new Vector3(0f, -0.47f, 0f), new Vector3(0.9f, 0.5f, 1f));
            SpriteRenderer visual = CreateSprite("Visual", root.transform, _zombieSprite, new Color(0.8f, 0.95f, 0.72f), "Characters", 9, new Vector3(0f, -0.05f, 0f), new Vector3(0.86f, 0.86f, 1f));

            CharacterAnimator2D animator = root.AddComponent<CharacterAnimator2D>();
            animator.spriteRenderer = visual;
            animator.idleSprite = _zombieSprite;
            animator.walkSprite = _zombieHoldSprite;
            animator.shadow = shadow.transform;
            animator.footstepDriven = false;
            animator.rotationStep = 45f;
            animator.rotationSpeed = 9f;
            animator.bobAmount = 0.03f;
            animator.bobSpeed = 8.5f;
            animator.walkFrameInterval = 0.24f;

            TextMesh alert = CreateWorldLabel("AlertMarker", root.transform, "!", new Vector3(0f, 0.82f, 0f), 0.13f, new Color(1f, 0.24f, 0.14f, 0.95f));
            alert.gameObject.SetActive(false);

            ZombiePerception perception = root.AddComponent<ZombiePerception>();
            perception.visionRadius = 9.5f;
            perception.fieldOfView = 120f;
            perception.occlusionMask = WallMask;
            perception.facingDirection = Vector2.down;

            ZombieSeparation separation = root.AddComponent<ZombieSeparation>();
            separation.radius = 1.25f;
            separation.strength = 0.9f;
            separation.wallMask = WallMask;

            ZombieBrain brain = root.AddComponent<ZombieBrain>();
            brain.perception = perception;
            brain.separation = separation;
            brain.wallMask = WallMask;
            brain.visualRenderer = visual;
            brain.animator = animator;
            brain.alertMarker = alert.gameObject;
            brain.wanderRadius = 5f;
            brain.hearingRadius = 9f;
            brain.attackDamage = 10;
            brain.attackCooldown = 1.2f;
            brain.contactDamage = 7;
            brain.contactBiteCooldown = 0.75f;

            _zombiePrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabZombiePath);
            Object.DestroyImmediate(root);
        }

        private static void CreateKeycardPrefab()
        {
            GameObject root = new GameObject("Keycard");
            root.layer = LayerInteractable;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.62f;
            collider.isTrigger = true;

            GameObject visualRoot = CreateChild("Visual", root.transform);
            SpriteRenderer card = CreateSprite("Card", visualRoot.transform, _uiFlat, new Color(0.18f, 0.94f, 0.98f), "Characters", 12, Vector3.zero, new Vector3(0.58f, 0.36f, 1f));
            FloatingItem floating = card.gameObject.AddComponent<FloatingItem>();
            floating.amplitude = 0.08f;
            floating.speed = 1.9f;
            floating.rotationSpeed = 7f;

            CreateSprite("Stripe", card.transform, _uiFlat, new Color(0.92f, 1f, 1f, 0.95f), "Characters", 13, new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.16f, 1f));
            CreateSprite("Chip", card.transform, _uiFlat, new Color(0.05f, 0.4f, 0.36f), "Characters", 13, new Vector3(-0.22f, -0.08f, 0f), new Vector3(0.22f, 0.28f, 1f));

            SpriteRenderer ring = CreateSprite("GlowRing", visualRoot.transform, _uiCircle, new Color(0.2f, 0.95f, 1f, 0.28f), "FX", 8, Vector3.zero, Vector3.one * 1.35f);
            PulseRing pulse = ring.gameObject.AddComponent<PulseRing>();
            pulse.minScale = 0.9f;
            pulse.maxScale = 1.6f;
            pulse.speed = 1.8f;

            GameObject lightObject = CreateChild("KeycardLight", root.transform);
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.2f, 0.95f, 1f);
            light.intensity = 1.15f;
            light.pointLightInnerRadius = 0.2f;
            light.pointLightOuterRadius = 3.2f;
            light.shadowsEnabled = false;

            TextMesh label = CreateWorldLabel("KeycardLabel", root.transform, "SECURITY KEYCARD", new Vector3(0f, 0.95f, 0f), 0.055f, new Color(0.35f, 1f, 0.95f, 0.9f));

            KeycardPickup pickup = root.AddComponent<KeycardPickup>();
            pickup.visualRoot = visualRoot;
            pickup.cardRenderer = card;
            pickup.glow = light;
            pickup.worldLabel = label;

            _keycardPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabKeycardPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateRelayPrefab()
        {
            GameObject root = new GameObject("RelayTerminal");
            root.layer = LayerInteractable;

            SpriteRenderer console = CreateSprite("Console", root.transform, _tileConsole, Color.white, "Props", 7, Vector3.zero, new Vector3(1.55f, 1.55f, 1f));
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.45f, 1.2f);
            collider.offset = new Vector2(0f, 0.08f);

            SpriteRenderer ring = CreateSprite("StatusRing", root.transform, _uiCircle, new Color(1f, 0.2f, 0.14f, 0.2f), "FX", 8, new Vector3(0f, 0.05f, 0f), Vector3.one * 2.1f);
            PulseRing pulse = ring.gameObject.AddComponent<PulseRing>();
            pulse.minScale = 0.9f;
            pulse.maxScale = 1.35f;
            pulse.speed = 1.1f;

            GameObject lightObject = CreateChild("RelayLight", root.transform);
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.22f, 0.15f);
            light.intensity = 1.2f;
            light.pointLightInnerRadius = 0.4f;
            light.pointLightOuterRadius = 4.2f;
            light.shadowsEnabled = false;

            TextMesh label = CreateWorldLabel("RelayLabel", root.transform, "EVAC RELAY // OFFLINE", new Vector3(0f, 1.25f, 0f), 0.06f, new Color(1f, 0.4f, 0.28f, 0.95f));

            RelayTerminal relay = root.AddComponent<RelayTerminal>();
            relay.consoleRenderer = console;
            relay.statusLight = light;
            relay.worldLabel = label;

            _relayPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabRelayPath);
            Object.DestroyImmediate(root);
        }

        private static TextMesh CreateWorldLabel(string name, Transform parent, string text, Vector3 localPosition, float characterSize, Color color)
        {
            GameObject go = CreateChild(name, parent);
            go.transform.localPosition = localPosition;
            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = _titleFont != null ? _titleFont : _narrowFont;
            mesh.fontSize = 50;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                // TextMesh keeps the default font material, which samples the wrong atlas for our font.
                if (mesh.font != null && mesh.font.material != null)
                {
                    renderer.sharedMaterial = mesh.font.material;
                }

                renderer.sortingLayerName = "FX";
                renderer.sortingOrder = 20;
            }
            return mesh;
        }
    }
}
