using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DeadSignal.EditorTools
{
    public static partial class GameBuilder
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(name);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        private static RectTransform Place(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = go.AddComponent<RectTransform>();
            }

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, Image.Type type, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, bool raycast = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = raycast;
            Place(go, anchorMin, anchorMax, pivot, position, size);
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int fontSize, Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Font font = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.text = value;
            text.font = font != null ? font : _titleFont;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.12f;
            text.supportRichText = true;
            text.raycastTarget = false;
            Place(go, anchorMin, anchorMax, pivot, position, size);
            return text;
        }

        private static Button CreateButtonCore(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color background, Color accent, UnityAction action, int fontSize, bool showIndex, int index, bool centerText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go, anchorMin, anchorMax, pivot, position, size);

            Image image = go.AddComponent<Image>();
            image.sprite = _uiButton;
            image.type = Image.Type.Sliced;
            image.color = background;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            go.AddComponent<MenuButtonFeedback>();

            CreateImage(go.transform, "Accent", _uiFlat, accent, Image.Type.Simple, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(5f, 0f));
            Image accentImage = go.transform.Find("Accent").GetComponent<Image>();
            accentImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            accentImage.rectTransform.anchorMax = new Vector2(0f, 1f);
            accentImage.rectTransform.offsetMin = new Vector2(4f, 8f);
            accentImage.rectTransform.offsetMax = new Vector2(9f, -8f);

            Text text = CreateText(go.transform, "Label", label, fontSize, new Color(0.9f, 0.94f, 0.86f), centerText ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), showIndex ? new Vector2(12f, 0f) : Vector2.zero,
                showIndex ? new Vector2(-88f, 0f) : new Vector2(-32f, 0f));
            RectTransform textRect = text.rectTransform;
            textRect.offsetMin = new Vector2(centerText ? 0f : (showIndex ? 26f : 24f), 4f);
            textRect.offsetMax = new Vector2(centerText ? 0f : (showIndex ? -72f : -24f), -4f);

            if (showIndex)
            {
                CreateText(go.transform, "Index", $"{index:00}", 13, new Color(accent.r, accent.g, accent.b, 0.7f), TextAnchor.MiddleRight,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-26f, 0f));
            }

            if (action != null)
            {
                UnityEventTools.AddPersistentListener(button.onClick, action);
            }

            return button;
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color accent, UnityAction action, int index, bool highlighted)
        {
            Button button = CreateButtonCore(parent, name, label, TopLeft, TopLeft, TopLeft, position, size, background, accent, action, 24, true, index, false);
            if (highlighted)
            {
                Image image = button.GetComponent<Image>();
                image.color = new Color(background.r, background.g, background.b, background.a);
                Image accentImage = button.transform.Find("Accent").GetComponent<Image>();
                accentImage.color = accent;
            }
            return button;
        }

        private static Button CreateCenterButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color background, Color accent, UnityAction action, int fontSize = 22)
        {
            return CreateButtonCore(parent, name, label, Center, Center, Center, position, size, background, accent, action, fontSize, false, 0, true);
        }

        private static Button CreateCloseButton(Transform parent, UnityAction action)
        {
            Button button = CreateButtonCore(parent, "CloseButton", "X", TopRight, TopRight, TopRight, new Vector2(-18f, -18f), new Vector2(48f, 48f),
                new Color(0.16f, 0.08f, 0.06f, 0.95f), new Color(0.95f, 0.4f, 0.2f), action, 22, false, 0, true);
            return button;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 position, Vector2 size, out Text valueText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go, TopLeft, TopLeft, TopLeft, position, size);

            Slider slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            Image background = CreateImage(go.transform, "Background", _uiSliderBg, new Color(0.12f, 0.18f, 0.14f, 1f), Image.Type.Sliced,
                new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            background.rectTransform.offsetMin = Vector2.zero;
            background.rectTransform.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.3f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.7f);
            fillAreaRect.offsetMin = new Vector2(8f, 0f);
            fillAreaRect.offsetMax = new Vector2(-8f, 0f);

            Image fill = CreateImage(fillArea.transform, "Fill", _uiSliderFill, new Color(0.72f, 0.4f, 0.16f, 1f), Image.Type.Sliced,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(10f, 0f);
            handleAreaRect.offsetMax = new Vector2(-10f, 0f);

            Image handle = CreateImage(handleArea.transform, "Handle", _uiSliderHandle, new Color(0.95f, 0.9f, 0.75f, 1f), Image.Type.Simple,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 0f), true);
            handle.rectTransform.offsetMin = new Vector2(-13f, -8f);
            handle.rectTransform.offsetMax = new Vector2(13f, 8f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            valueText = CreateText(go.transform, "Value", "100%", 16, new Color(0.85f, 0.88f, 0.8f), TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(90f, 0f));

            return slider;
        }

        private static Toggle CreateToggle(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go, TopLeft, TopLeft, TopLeft, position, size);

            Toggle toggle = go.AddComponent<Toggle>();
            Image background = CreateImage(go.transform, "Background", _uiButton, new Color(0.1f, 0.14f, 0.11f, 1f), Image.Type.Sliced,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(34f, 34f), true);

            Image check = CreateImage(background.transform, "Checkmark", _uiCheck, new Color(0.75f, 1f, 0.65f, 1f), Image.Type.Simple,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), false);

            toggle.targetGraphic = background;
            toggle.graphic = check;
            toggle.isOn = true;
            return toggle;
        }

        private static GameObject CreateModal(Canvas canvas, string name, string title, Vector2 size, UnityAction closeAction, out Transform content)
        {
            Image overlay = CreateImage(canvas.transform, name, _uiButton, new Color(0.005f, 0.012f, 0.008f, 0.86f), Image.Type.Sliced,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, true);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            Image panel = CreateImage(overlay.transform, "Panel", _uiButton, new Color(0.035f, 0.055f, 0.043f, 0.98f), Image.Type.Sliced,
                Center, Center, Center, Vector2.zero, size, true);
            panel.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.55f);

            CreateImage(panel.transform, "TopAccent", _uiFlat, new Color(0.82f, 0.38f, 0.14f, 1f), Image.Type.Simple,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 4f));

            CreateText(panel.transform, "Title", title, 32, new Color(0.9f, 0.93f, 0.84f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(34f, -24f), new Vector2(size.x - 140f, 46f));
            CreateText(panel.transform, "Category", "DEAD SIGNAL // QUARANTINE RUN", 12, new Color(0.72f, 0.45f, 0.22f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(36f, -68f), new Vector2(size.x - 140f, 22f));

            CreateCloseButton(panel.transform, closeAction);

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(panel.transform, false);
            RectTransform rect = contentObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(36f, 40f);
            rect.offsetMax = new Vector2(-36f, -104f);
            content = contentObject.transform;

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static AudioManager CreateAudioManager()
        {
            GameObject go = new GameObject("AudioManager");

            AudioSource ambience = go.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.playOnAwake = false;
            ambience.volume = 0.62f;
            ambience.spatialBlend = 0f;

            AudioSource sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            AudioSource footstep = go.AddComponent<AudioSource>();
            footstep.playOnAwake = false;
            footstep.spatialBlend = 0f;

            AudioManager manager = go.AddComponent<AudioManager>();
            manager.ambienceSource = ambience;
            manager.sfxSource = sfx;
            manager.footstepSource = footstep;
            manager.ambienceClip = _ambience;
            manager.uiHoverClip = _uiHover;
            manager.uiClickClip = _uiClick;
            manager.keycardClip = _keycardSound;
            manager.relayClip = _relaySound;
            manager.relayPowerClip = _relayPowerSound;
            manager.gateOpenClip = _gateSound;
            manager.lockedClip = _lockedSound;
            manager.damageClip = _damageSound;
            manager.zombieAttackClip = _zombieAttackSound;
            manager.victoryClip = _victorySound;
            manager.defeatClip = _defeatSound;
            manager.footstepClip = _footstepSound;
            manager.zombieGroanClips = _groans;
            return manager;
        }

        private static Camera CreateCamera(Vector3 position, float orthographicSize, Color background, bool gameplay)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.backgroundColor = background;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.transform.position = position;
            go.AddComponent<AudioListener>();

            if (gameplay)
            {
                go.AddComponent<CameraShake2D>();
                CameraFollow2D follow = go.AddComponent<CameraFollow2D>();
                follow.smoothTime = 0.16f;
                follow.clampToBounds = true;
                follow.bounds = new Rect(0f, 0f, MapWidth, MapHeight);
            }

            return camera;
        }

        private static Light2D CreateGlobalLight(Color color, float intensity)
        {
            GameObject go = new GameObject("Global Light 2D");
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private static Light2D CreatePointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float radius, bool flicker)
        {
            GameObject go = CreateChild(name, parent);
            go.transform.position = position;
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = radius * 0.15f;
            light.pointLightOuterRadius = radius;
            light.shadowsEnabled = false;

            if (flicker)
            {
                FlickerLight2D flick = go.AddComponent<FlickerLight2D>();
                flick.light2D = light;
                flick.baseIntensity = intensity;
                flick.flickerAmount = intensity * 0.25f;
                flick.speed = 6f;
            }

            return light;
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera camera = CreateCamera(new Vector3(3.1f, 0.2f, -10f), 6.4f, new Color(0.008f, 0.014f, 0.011f), false);
            CreateGlobalLight(new Color(0.42f, 0.56f, 0.55f), 0.34f);

            BuildMenuDiorama();

            AudioManager audio = CreateAudioManager();

            GameObject controllerObject = new GameObject("MenuController");
            MainMenuController controller = controllerObject.AddComponent<MainMenuController>();
            controller.audioManager = audio;
            controller.gameplayScene = LevelCatalog.All[0].sceneName;

            Canvas canvas = CreateCanvas("MenuCanvas");
            BuildMenuUI(canvas, controller);

            EditorSceneManager.SaveScene(scene, SceneMenu);
            Debug.Log("[GameBuilder] Built MainMenu.unity");
        }

        private static void BuildMenuDiorama()
        {
            GameObject root = new GameObject("Menu Diorama");

            SpriteRenderer floor = CreateSprite("StreetFloor", root.transform, _tileStreet, new Color(0.5f, 0.53f, 0.5f), "Ground", -10, new Vector3(3f, 0f, 0f), Vector3.one);
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = new Vector2(28f, 15f);

            AddMenuWall(root.transform, new Vector3(3f, 7.2f, 0f), new Vector2(30f, 1f));
            AddMenuWall(root.transform, new Vector3(3f, -7.2f, 0f), new Vector2(30f, 1f));
            AddMenuWall(root.transform, new Vector3(-11.5f, 0f, 0f), new Vector2(1f, 15f));
            AddMenuWall(root.transform, new Vector3(17.5f, 0f, 0f), new Vector2(1f, 15f));
            AddMenuWall(root.transform, new Vector3(0.8f, 3.2f, 0f), new Vector2(7f, 1f));
            AddMenuWall(root.transform, new Vector3(9.5f, 3.2f, 0f), new Vector2(5f, 1f));

            CreateSprite("CrateA", root.transform, _tileCrate, Color.white, "Props", 4, new Vector3(1.2f, -3.2f, 0f), new Vector3(1f, 1f, 1f));
            CreateSprite("CrateB", root.transform, _tileCrate2, Color.white, "Props", 4, new Vector3(2.2f, -3.0f, 0f), new Vector3(0.8f, 0.8f, 1f));
            CreateSprite("Pallet", root.transform, _tilePallet, Color.white, "Props", 4, new Vector3(8.2f, -2.1f, 0f), new Vector3(1f, 1f, 1f));
            CreateSprite("Bush", root.transform, _tileBush, new Color(0.55f, 0.7f, 0.5f), "Props", 4, new Vector3(10.8f, -3.8f, 0f), new Vector3(1.15f, 1.15f, 1f));
            CreateSprite("Debris", root.transform, _tileDebris1, Color.white, "Props", 3, new Vector3(6.1f, -1.2f, 0f), new Vector3(0.8f, 0.8f, 1f));
            CreateSprite("Papers", root.transform, _tilePapers, new Color(0.9f, 0.9f, 0.82f), "Props", 3, new Vector3(4.3f, -3.7f, 0f), new Vector3(0.7f, 0.7f, 1f));

            SpriteRenderer zombie = CreateSprite("StreetZombie", root.transform, _zombieSprite, new Color(0.7f, 0.9f, 0.62f), "Characters", 10, new Vector3(5.6f, -1.3f, 0f), new Vector3(1.55f, 1.55f, 1f));
            zombie.flipX = true;
            CreateSprite("ZombieShadow", root.transform, _uiCircle, new Color(0f, 0f, 0f, 0.45f), "Shadows", 0, new Vector3(5.6f, -2.15f, 0f), new Vector3(1.6f, 0.8f, 1f));
            CreateSprite("FarZombie", root.transform, _zombieSprite, new Color(0.36f, 0.45f, 0.34f), "Characters", 9, new Vector3(9.7f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 1f));

            CreateSprite("WarningStripe", root.transform, _uiFlat, new Color(0.95f, 0.62f, 0.12f, 0.8f), "Props", 5, new Vector3(6.3f, 3.2f, 0f), new Vector3(5.6f, 0.09f, 1f));
            CreateSprite("WarningStripe2", root.transform, _uiFlat, new Color(0.1f, 0.1f, 0.08f, 0.9f), "Props", 5, new Vector3(6.3f, 3.36f, 0f), new Vector3(5.6f, 0.09f, 1f));

            CreateWorldLabel("MenuQuarantineSign", root.transform, "Q U A R A N T I N E   Z O N E   0 7", new Vector3(6.4f, 3.9f, 0f), 0.085f, new Color(0.9f, 0.44f, 0.18f, 0.85f));
            CreateWorldLabel("MenuSignalSign", root.transform, "SIGNAL LOST / EVAC OFFLINE", new Vector3(6.4f, 2.3f, 0f), 0.05f, new Color(0.7f, 0.28f, 0.18f, 0.55f));

            CreateSprite("EmergencyGlow", root.transform, _uiCircle, new Color(1f, 0.15f, 0.06f, 0.13f), "FX", 7, new Vector3(8.8f, 2.4f, 0f), new Vector3(3.6f, 3.6f, 1f));
            CreatePointLight(root.transform, "EmergencyLight", new Vector3(8.8f, 2.4f, 0f), new Color(1f, 0.16f, 0.08f), 1.5f, 7f, true);
            CreatePointLight(root.transform, "ColdLight", new Vector3(1.2f, 1.6f, 0f), new Color(0.3f, 0.75f, 1f), 0.55f, 6f, false);
        }

        private static void AddMenuWall(Transform parent, Vector3 position, Vector2 size)
        {
            SpriteRenderer renderer = CreateSprite("MenuWall", parent, _tileWall, new Color(0.32f, 0.35f, 0.33f), "Props", 5, position, Vector3.one);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;

            SpriteRenderer trim = CreateSprite("Trim", parent, _uiFlat, new Color(0.68f, 0.32f, 0.12f, 0.65f), "Props", 6, position + new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, 0.06f, 1f));
            trim.drawMode = SpriteDrawMode.Simple;
        }

        private static void BuildMenuUI(Canvas canvas, MainMenuController controller)
        {
            Image scrim = CreateImage(canvas.transform, "Scrim", _uiFlat, new Color(0.005f, 0.012f, 0.008f, 0.32f), Image.Type.Simple,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            scrim.rectTransform.offsetMin = Vector2.zero;
            scrim.rectTransform.offsetMax = Vector2.zero;

            Image panel = CreateImage(canvas.transform, "MenuPanel", _uiFlat, new Color(0.018f, 0.033f, 0.025f, 0.92f), Image.Type.Simple,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(690f, 0f), false);
            panel.rectTransform.offsetMin = new Vector2(0f, 0f);
            panel.rectTransform.offsetMax = new Vector2(690f, 0f);

            Image edge = CreateImage(panel.transform, "EdgeAccent", _uiFlat, new Color(0.86f, 0.4f, 0.14f, 0.85f), Image.Type.Simple,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(3f, 0f), false);
            edge.rectTransform.offsetMin = new Vector2(-3f, 0f);
            edge.rectTransform.offsetMax = Vector2.zero;

            CreateText(panel.transform, "Protocol", "QUARANTINE ZONE 07  //  SURVIVAL PROTOCOL", 13, new Color(0.62f, 0.67f, 0.55f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(62f, -54f), new Vector2(560f, 24f), _narrowFont);

            Text title = CreateText(panel.transform, "Title", "DEAD SIGNAL", 76, new Color(0.91f, 0.94f, 0.86f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(58f, -92f), new Vector2(624f, 104f));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Shadow titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            titleShadow.effectDistance = new Vector2(4f, -4f);

            CreateText(panel.transform, "SubTitle", "QUARANTINE RUN", 46, new Color(0.96f, 0.44f, 0.15f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(62f, -206f), new Vector2(580f, 60f), _narrowFont);

            CreateText(panel.transform, "Tagline", "NO RESCUE WITHOUT SURVIVAL", 15, new Color(0.66f, 0.72f, 0.63f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(63f, -276f), new Vector2(560f, 24f), _narrowFont);

            CreateImage(panel.transform, "Divider", _uiFlat, new Color(0.8f, 0.38f, 0.14f, 0.55f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(63f, -312f), new Vector2(470f, 2f), false);

            Color normalButton = new Color(0.055f, 0.084f, 0.066f, 0.96f);
            Color accent = new Color(0.82f, 0.42f, 0.17f, 1f);
            Color mutedAccent = new Color(0.58f, 0.64f, 0.46f, 0.85f);
            Color levelAccent = new Color(0.28f, 0.82f, 0.68f, 1f);

            CreateMenuButton(panel.transform, "StartButton", "START RUN", new Vector2(63f, -346f), new Vector2(466f, 64f),
                new Color(0.19f, 0.09f, 0.045f, 0.98f), accent, controller.OnStartRun, 1, true);
            CreateMenuButton(panel.transform, "LevelSelectButton", "LEVEL SELECT", new Vector2(63f, -418f), new Vector2(466f, 64f),
                normalButton, levelAccent, controller.OpenLevelSelect, 2, false);
            CreateMenuButton(panel.transform, "HowToButton", "HOW TO PLAY", new Vector2(63f, -490f), new Vector2(466f, 64f),
                normalButton, mutedAccent, controller.OpenHowTo, 3, false);
            CreateMenuButton(panel.transform, "SettingsButton", "SETTINGS", new Vector2(63f, -562f), new Vector2(466f, 64f),
                normalButton, mutedAccent, controller.OpenSettings, 4, false);
            CreateMenuButton(panel.transform, "CreditsButton", "CREDITS", new Vector2(63f, -634f), new Vector2(466f, 64f),
                normalButton, mutedAccent, controller.OpenCredits, 5, false);
            CreateMenuButton(panel.transform, "QuitButton", "QUIT", new Vector2(63f, -706f), new Vector2(466f, 64f),
                normalButton, mutedAccent, controller.OnQuit, 6, false);

            Text status = CreateText(panel.transform, "StatusText", string.Empty, 13, new Color(1f, 0.55f, 0.3f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(63f, -780f), new Vector2(560f, 44f), _narrowFont);
            controller.statusText = status;

            CreateText(panel.transform, "Footer", "UNITY 6.7  //  ETS INTELLIGENT GAME  //  v1.1", 12, new Color(0.5f, 0.56f, 0.48f), TextAnchor.MiddleLeft,
                BottomLeft, BottomLeft, BottomLeft, new Vector2(63f, 34f), new Vector2(560f, 22f), _narrowFont);

            CreateText(panel.transform, "ControlsFooter", "WASD MOVE   SHIFT RUN   E INTERACT   ESC PAUSE   F3 AI DEBUG", 11, new Color(0.44f, 0.5f, 0.42f), TextAnchor.MiddleLeft,
                BottomLeft, BottomLeft, BottomLeft, new Vector2(63f, 58f), new Vector2(590f, 22f), _narrowFont);

            Image statusPanel = CreateImage(canvas.transform, "SignalPanel", _uiButton, new Color(0.02f, 0.04f, 0.032f, 0.84f), Image.Type.Sliced,
                TopRight, TopRight, TopRight, new Vector2(-54f, -54f), new Vector2(344f, 118f), false);
            CreateText(statusPanel.transform, "SignalLabel", "SIGNAL STATUS", 12, new Color(0.6f, 0.66f, 0.56f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -14f), new Vector2(290f, 20f), _narrowFont);
            CreateText(statusPanel.transform, "SignalLost", "LOST", 36, new Color(1f, 0.27f, 0.2f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -34f), new Vector2(230f, 44f), _narrowFont);
            CreateText(statusPanel.transform, "SignalSub", "UPLINK OFFLINE  //  ZONE 07", 11, new Color(0.58f, 0.64f, 0.53f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -82f), new Vector2(290f, 20f), _narrowFont);

            Image dot = CreateImage(statusPanel.transform, "Dot", _uiCircle, new Color(1f, 0.2f, 0.14f, 0.9f), Image.Type.Simple,
                TopRight, TopRight, TopRight, new Vector2(-20f, -20f), new Vector2(14f, 14f), false);
            dot.raycastTarget = false;

            CreateText(canvas.transform, "RightHint", "STAY QUIET. KEEP MOVING. FIND THE RELAY.", 12, new Color(0.62f, 0.68f, 0.56f), TextAnchor.MiddleRight,
                BottomRight, BottomRight, BottomRight, new Vector2(-54f, 42f), new Vector2(620f, 24f), _narrowFont);

            BuildMenuModals(canvas, controller);

            Image fadeImage = CreateImage(canvas.transform, "FadeOverlay", _uiFlat, Color.black, Image.Type.Simple,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            fadeImage.rectTransform.offsetMin = Vector2.zero;
            fadeImage.rectTransform.offsetMax = Vector2.zero;
            CanvasGroup fadeGroup = fadeImage.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            controller.fadeOverlay = fadeGroup;
        }

        private static void BuildMenuModals(Canvas canvas, MainMenuController controller)
        {
            GameObject howTo = CreateModal(canvas, "HowToPanel", "HOW TO PLAY", new Vector2(980f, 700f), controller.CloseAllPanels, out Transform howToContent);
            CreateText(howToContent, "HowToText",
                "<b>THE RUN</b>\n\n" +
                "1.  Find the <color=#7fffc0>security keycard</color> in the Security Office (north-west).\n" +
                "2.  Reach the Control Room (north-east) and activate the <color=#ffb05a>evacuation relay</color>.\n" +
                "3.  Get to the <color=#7fffc0>extraction gate</color> in the south-east.\n\n" +
                "<b>CONTROLS</b>\n\n" +
                "WASD / ARROWS      MOVE\n" +
                "LEFT SHIFT         RUN (LOUDER)\n" +
                "E                  INTERACT\n" +
                "ESC                PAUSE\n" +
                "F3                 TOGGLE AI DEBUG\n\n" +
                "<b>FIELD NOTES</b>\n\n" +
                "Zombies see movement and hear footsteps. Walking is quieter than running.\n" +
                "Break line of sight, use the street cover, and do not let them surround you.\n" +
                "After losing you, they search your last known position instead of forgetting instantly.",
                17, new Color(0.82f, 0.86f, 0.78f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, Vector2.zero, new Vector2(900f, 560f), _narrowFont);
            controller.howToPanel = howTo;

            GameObject settings = CreateModal(canvas, "SettingsPanel", "SETTINGS", new Vector2(760f, 570f), controller.CloseAllPanels, out Transform settingsContent);
            controller.settingsPanel = settings;

            CreateText(settingsContent, "MasterLabel", "MASTER VOLUME", 14, new Color(0.78f, 0.82f, 0.72f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -10f), new Vector2(420f, 24f), _narrowFont);
            Text masterValue;
            Slider masterSlider = CreateSlider(settingsContent, "MasterSlider", new Vector2(0f, -42f), new Vector2(600f, 34f), out masterValue);
            masterValue.text = "82%";
            controller.masterSlider = masterSlider;
            controller.masterValueText = masterValue;
            UnityEventTools.AddPersistentListener(masterSlider.onValueChanged, controller.OnMasterVolumeChanged);

            CreateText(settingsContent, "MusicLabel", "MUSIC / AMBIENCE", 14, new Color(0.78f, 0.82f, 0.72f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -106f), new Vector2(420f, 24f), _narrowFont);
            Text musicValue;
            Slider musicSlider = CreateSlider(settingsContent, "MusicSlider", new Vector2(0f, -138f), new Vector2(600f, 34f), out musicValue);
            musicValue.text = "62%";
            controller.musicSlider = musicSlider;
            controller.musicValueText = musicValue;
            UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, controller.OnMusicVolumeChanged);

            Toggle muteToggle = CreateToggle(settingsContent, "MuteToggle", new Vector2(0f, -218f), new Vector2(44f, 44f));
            controller.muteToggle = muteToggle;
            UnityEventTools.AddPersistentListener(muteToggle.onValueChanged, controller.OnMuteChanged);
            CreateText(settingsContent, "MuteLabel", "MUTE ALL AUDIO", 15, new Color(0.82f, 0.86f, 0.78f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(52f, -218f), new Vector2(400f, 44f), _narrowFont);

            CreateText(settingsContent, "SettingsNote", "Settings are stored in PlayerPrefs and persist between sessions.", 12, new Color(0.5f, 0.57f, 0.48f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -300f), new Vector2(620f, 60f), _narrowFont);

            GameObject credits = CreateModal(canvas, "CreditsPanel", "CREDITS", new Vector2(1000f, 720f), controller.CloseAllPanels, out Transform creditsContent);
            CreateText(creditsContent, "CreditsText",
                "<b>VISUALS</b>\n" +
                "Kenney — Top-down Shooter (CC0)\n" +
                "https://kenney.nl/assets/top-down-shooter\n\n" +
                "Kenney — UI Pack (CC0)\n" +
                "https://kenney.nl/assets/ui-pack\n\n" +
                "<b>AUDIO</b>\n" +
                "Kenney — Interface Sounds (CC0)\n" +
                "https://kenney.nl/assets/interface-sounds\n\n" +
                "techiew — Ambient Horror (CC0)\n" +
                "https://opengameart.org/content/ambient-horror\n\n" +
                "ianzazz — Zombie Noises and Moans (CC0)\n" +
                "https://opengameart.org/content/zombie-noises-and-moans\n\n" +
                "All third-party assets are CC0. See ASSET_CREDITS.md in the project root\n" +
                "for the full license table and usage map.\n\n" +
                "<b>BUILT WITH</b>\n" +
                "Unity 6.7 (6000.7.1f1) — C# — Universal Render Pipeline 2D",
                16, new Color(0.82f, 0.86f, 0.78f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, Vector2.zero, new Vector2(920f, 580f), _narrowFont);
            controller.creditsPanel = credits;

            BuildLevelSelectModal(canvas, controller);
        }

        private static void BuildLevelSelectModal(Canvas canvas, MainMenuController controller)
        {
            GameObject levelSelect = CreateModal(canvas, "LevelSelectPanel", "LEVEL SELECT",
                new Vector2(1180f, 790f), controller.CloseAllPanels, out Transform content);
            controller.levelSelectPanel = levelSelect;

            Color[] accents =
            {
                new Color(0.92f, 0.56f, 0.22f, 1f),
                new Color(0.28f, 0.82f, 0.68f, 1f),
                new Color(0.94f, 0.68f, 0.26f, 1f),
                new Color(0.36f, 0.68f, 0.96f, 1f),
                new Color(0.95f, 0.38f, 0.26f, 1f)
            };

            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                CreateLevelRow(content, controller, LevelCatalog.All[i], i, accents[i % accents.Length], -i * 112f);
            }

            CreateText(content, "LevelSelectHint", "ALL SECTORS OPEN  //  CHOOSE WHERE TO DEPLOY", 12,
                new Color(0.58f, 0.66f, 0.56f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(2f, -582f), new Vector2(760f, 24f), _narrowFont);
            CreateText(content, "LevelSelectEsc", "ESC TO CLOSE", 12,
                new Color(0.52f, 0.58f, 0.5f), TextAnchor.MiddleRight,
                TopRight, TopRight, TopRight, new Vector2(0f, -582f), new Vector2(300f, 24f), _narrowFont);
        }

        private static void CreateLevelRow(Transform parent, MainMenuController controller, LevelDefinition level,
            int index, Color accent, float y)
        {
            GameObject row = new GameObject("LevelRow_" + level.sceneName, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            Place(row, TopLeft, TopLeft, TopLeft, new Vector2(0f, y), new Vector2(1108f, 102f));

            Image background = row.AddComponent<Image>();
            background.sprite = _uiButton;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.042f, 0.068f, 0.054f, 0.97f);

            Button button = row.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            row.AddComponent<MenuButtonFeedback>();

            LevelSelectEntry entry = row.AddComponent<LevelSelectEntry>();
            entry.menu = controller;
            entry.button = button;
            entry.sceneName = level.sceneName;

            Image accentBar = CreateImage(row.transform, "Accent", _uiFlat, accent, Image.Type.Simple,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f), false);
            accentBar.rectTransform.offsetMin = new Vector2(7f, 12f);
            accentBar.rectTransform.offsetMax = new Vector2(13f, -12f);

            CreateText(row.transform, "Index", (index + 1).ToString("00"), 32,
                new Color(accent.r, accent.g, accent.b, 0.9f), TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -18f), new Vector2(66f, 66f));

            CreateImage(row.transform, "Rule", _uiFlat, new Color(0.42f, 0.5f, 0.4f, 0.25f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(96f, -18f), new Vector2(2f, 66f), false);

            Text title = CreateText(row.transform, "Title", level.title, 26, new Color(0.93f, 0.95f, 0.88f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(116f, -10f), new Vector2(410f, 40f));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;

            CreateText(row.transform, "Sector", level.sector, 12, new Color(accent.r, accent.g, accent.b, 0.82f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(117f, -48f), new Vector2(410f, 22f), _narrowFont);

            CreateText(row.transform, "Summary", level.summary, 14, new Color(0.76f, 0.8f, 0.72f, 0.9f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(540f, -18f), new Vector2(348f, 66f), _narrowFont);

            CreateText(row.transform, "DifficultyLabel", "DIFFICULTY", 9, new Color(0.5f, 0.58f, 0.5f, 0.85f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(910f, -14f), new Vector2(118f, 18f), _narrowFont);
            CreateText(row.transform, "Difficulty", level.difficulty, 14, accent, TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(910f, -33f), new Vector2(118f, 22f), _narrowFont);
            CreateText(row.transform, "Zombies", level.zombieSpawns.Length.ToString("00") + " ZOMBIES", 12,
                new Color(0.82f, 0.84f, 0.76f, 0.88f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(910f, -62f), new Vector2(118f, 20f), _narrowFont);

            CreateImage(row.transform, "Arrow", _uiArrow, new Color(accent.r, accent.g, accent.b, 0.9f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(1054f, -37f), new Vector2(30f, 28f), false);
        }
    }
}
