using UnityEngine;
using UnityEngine.UI;

namespace DeadSignal.EditorTools
{
    public static partial class GameBuilder
    {
        private static Canvas BuildGameplayHUD(HUDController hud)
        {
            Canvas canvas = CreateCanvas("HUDCanvas");
            canvas.sortingOrder = 20;

            BuildVitalsPanel(canvas, hud);
            BuildObjectivePanel(canvas, hud);
            BuildPrompt(canvas, hud);
            BuildMessageBanner(canvas, hud);

            CreateText(canvas.transform, "ControlsHint",
                "WASD MOVE    //    SHIFT RUN    //    E INTERACT    //    ESC PAUSE    //    F3 AI DEBUG",
                11, new Color(0.55f, 0.62f, 0.52f, 0.8f), TextAnchor.MiddleLeft,
                BottomLeft, BottomLeft, BottomLeft, new Vector2(40f, 26f), new Vector2(980f, 24f), _narrowFont);

            CreateText(canvas.transform, "DebugHint", "F3  AI DEBUG OVERLAY", 10,
                new Color(0.5f, 0.58f, 0.48f, 0.55f), TextAnchor.MiddleRight,
                BottomRight, BottomRight, BottomRight, new Vector2(-40f, 26f), new Vector2(420f, 24f), _narrowFont);

            hud.damageOverlay = BuildDamageOverlay(canvas);
            hud.pausePanel = BuildPauseScreen(canvas, hud);
            hud.victoryPanel = BuildVictoryScreen(canvas, hud);
            hud.defeatPanel = BuildDefeatScreen(canvas, hud);
            hud.fadeOverlay = BuildFadeOverlay(canvas);

            hud.pausePanel.SetActive(false);
            hud.victoryPanel.SetActive(false);
            hud.defeatPanel.SetActive(false);
            return canvas;
        }

        private static void BuildVitalsPanel(Canvas canvas, HUDController hud)
        {
            // Same footprint as the objective panel so the two HUD boxes read as a pair.
            Image panel = CreateImage(canvas.transform, "VitalsPanel", _uiButton,
                new Color(0.018f, 0.034f, 0.026f, 0.9f), Image.Type.Sliced,
                TopLeft, TopLeft, TopLeft, new Vector2(40f, -34f), new Vector2(616f, 214f), false);

            CreateImage(panel.transform, "Accent", _uiFlat, new Color(0.82f, 0.4f, 0.15f, 0.9f), Image.Type.Simple,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 0f), false);
            Image accent = panel.transform.Find("Accent").GetComponent<Image>();
            accent.rectTransform.offsetMin = new Vector2(5f, 9f);
            accent.rectTransform.offsetMax = new Vector2(9f, -9f);

            CreateText(panel.transform, "VitalsHeader", "VITAL SIGNS  //  OPERATIVE", 12,
                new Color(0.6f, 0.68f, 0.56f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -12f), new Vector2(360f, 20f), _narrowFont);

            Image bar = CreateImage(panel.transform, "HealthBar", _uiFlat,
                new Color(0.055f, 0.075f, 0.062f, 1f), Image.Type.Sliced,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -40f), new Vector2(460f, 30f), false);

            Image fill = CreateImage(bar.transform, "HealthFill", _uiFlat,
                new Color(0.55f, 0.95f, 0.55f), Image.Type.Filled,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            hud.healthFill = fill;

            hud.healthText = CreateText(panel.transform, "HealthText", "100 / 100", 20,
                new Color(0.88f, 0.94f, 0.84f), TextAnchor.MiddleRight,
                TopLeft, TopLeft, TopLeft, new Vector2(494f, -38f), new Vector2(100f, 30f), _narrowFont);
            hud.healthText.horizontalOverflow = HorizontalWrapMode.Overflow;
            hud.healthText.verticalOverflow = VerticalWrapMode.Overflow;

            CreateText(panel.transform, "VitalsSub", "TRAUMA CARE  //  NONE      BLEEDING  //  NO", 10,
                new Color(0.5f, 0.58f, 0.48f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -80f), new Vector2(560f, 20f), _narrowFont);

            CreateText(panel.transform, "FatigueLabel", "FATIGUE", 10,
                new Color(0.62f, 0.68f, 0.56f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -104f), new Vector2(92f, 18f), _narrowFont);

            Image fatigueBar = CreateImage(panel.transform, "FatigueBar", _uiFlat,
                new Color(0.055f, 0.075f, 0.062f, 1f), Image.Type.Sliced,
                TopLeft, TopLeft, TopLeft, new Vector2(120f, -104f), new Vector2(462f, 18f), false);

            Image fatigueFill = CreateImage(fatigueBar.transform, "FatigueFill", _uiFlat,
                new Color(0.95f, 0.78f, 0.35f), Image.Type.Filled,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            fatigueFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fatigueFill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fatigueFill.fillMethod = Image.FillMethod.Horizontal;
            fatigueFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fatigueFill.fillAmount = 1f;

            hud.staminaFill = fatigueFill;

            CreateImage(panel.transform, "Divider", _uiFlat, new Color(0.42f, 0.5f, 0.4f, 0.35f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -132f), new Vector2(560f, 1f), false);

            hud.conditionText = CreateStatusLine(panel.transform, "ConditionStatus", -142);
            hud.movementText = CreateStatusLine(panel.transform, "MovementStatus", -162);
            hud.threatText = CreateStatusLine(panel.transform, "ThreatStatus", -182);
        }

        private static void BuildObjectivePanel(Canvas canvas, HUDController hud)
        {
            Image panel = CreateImage(canvas.transform, "ObjectivePanel", _uiButton,
                new Color(0.018f, 0.034f, 0.026f, 0.9f), Image.Type.Sliced,
                TopRight, TopRight, TopRight, new Vector2(-40f, -34f), new Vector2(616f, 214f), false);

            CreateImage(panel.transform, "Accent", _uiFlat, new Color(0.3f, 0.9f, 0.72f, 0.8f), Image.Type.Simple,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(4f, 0f), false);
            Image accent = panel.transform.Find("Accent").GetComponent<Image>();
            accent.rectTransform.offsetMin = new Vector2(-9f, 9f);
            accent.rectTransform.offsetMax = new Vector2(-5f, -9f);

            CreateText(panel.transform, "ObjectiveHeader", "CURRENT OBJECTIVE", 12,
                new Color(0.55f, 0.9f, 0.68f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -12f), new Vector2(400f, 20f), _narrowFont);

            hud.objectiveText = CreateText(panel.transform, "ObjectiveText", string.Empty, 18,
                new Color(0.9f, 0.93f, 0.84f), TextAnchor.UpperLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -40f), new Vector2(472f, 84f));

            hud.objectiveDistanceText = CreateText(panel.transform, "DistanceText", "-- m", 27,
                new Color(0.95f, 0.72f, 0.35f), TextAnchor.MiddleRight,
                TopRight, TopRight, TopRight, new Vector2(-22f, -34f), new Vector2(120f, 40f), _narrowFont);

            CreateImage(panel.transform, "Divider", _uiFlat, new Color(0.42f, 0.5f, 0.4f, 0.35f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(22f, -132f), new Vector2(556f, 1f), false);

            hud.keycardText = CreateStatusLine(panel.transform, "KeycardStatus", -142);
            hud.relayText = CreateStatusLine(panel.transform, "RelayStatus", -162);
            hud.extractionText = CreateStatusLine(panel.transform, "ExtractionStatus", -182);
        }

        private static Text CreateStatusLine(Transform parent, string name, float y)
        {
            return CreateText(parent, name, string.Empty, 12, new Color(0.68f, 0.72f, 0.64f), TextAnchor.MiddleLeft,
                TopLeft, TopLeft, TopLeft, new Vector2(24f, y), new Vector2(560f, 18f), _narrowFont);
        }

        private static void BuildPrompt(Canvas canvas, HUDController hud)
        {
            Image panel = CreateImage(canvas.transform, "PromptPanel", _uiButton,
                new Color(0.024f, 0.045f, 0.032f, 0.95f), Image.Type.Sliced,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(720f, 58f), false);

            CreateImage(panel.transform, "Accent", _uiFlat, new Color(0.95f, 0.58f, 0.18f, 0.95f), Image.Type.Simple,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 0f), false);
            Image accent = panel.transform.Find("Accent").GetComponent<Image>();
            accent.rectTransform.offsetMin = new Vector2(5f, 7f);
            accent.rectTransform.offsetMax = new Vector2(11f, -7f);

            hud.promptText = CreateText(panel.transform, "PromptText", string.Empty, 18,
                new Color(0.94f, 0.88f, 0.68f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, _narrowFont);
            hud.promptText.rectTransform.offsetMin = new Vector2(20f, 4f);
            hud.promptText.rectTransform.offsetMax = new Vector2(-16f, -4f);

            hud.promptPanel = panel.gameObject;
            hud.promptPanel.SetActive(false);
        }

        private static void BuildMessageBanner(Canvas canvas, HUDController hud)
        {
            GameObject banner = new GameObject("MessageBanner", typeof(RectTransform), typeof(CanvasGroup));
            banner.transform.SetParent(canvas.transform, false);
            RectTransform rect = banner.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -292f);
            rect.sizeDelta = new Vector2(1120f, 96f);

            CanvasGroup group = banner.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            hud.messageText = CreateText(banner.transform, "MessageText", string.Empty, 38,
                new Color(0.9f, 0.94f, 0.84f), TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, 0f), new Vector2(1120f, 62f));

            hud.messageSubText = CreateText(banner.transform, "MessageSub", string.Empty, 12,
                new Color(0.62f, 0.7f, 0.58f), TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, 66f), new Vector2(1120f, 22f), _narrowFont);

            CreateImage(banner.transform, "Rule", _uiFlat, new Color(0.9f, 0.55f, 0.2f, 0.9f), Image.Type.Simple,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(300f, 2f), false);

            hud.messageGroup = group;
        }

        private static CanvasGroup BuildDamageOverlay(Canvas canvas)
        {
            Image overlay = CreateImage(canvas.transform, "DamageOverlay", _uiFlat,
                new Color(0.62f, 0.03f, 0.02f, 0.9f), Image.Type.Simple,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            CanvasGroup group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static GameObject BuildPauseScreen(Canvas canvas, HUDController hud)
        {
            GameObject root = CreateGameplayScreen(canvas, "PausePanel", "PAUSED",
                "QUARANTINE ZONE 07  //  RUN SUSPENDED", new Color(0.85f, 0.5f, 0.2f), out Text detail);
            detail.text = "TAKE A BREATH. THE STREET WILL WAIT.";

            CreateCenterButton(root.transform, "ResumeButton", "RESUME RUN", new Vector2(0f, 6f), new Vector2(440f, 60f),
                new Color(0.16f, 0.09f, 0.045f, 0.98f), new Color(0.9f, 0.5f, 0.18f), hud.OnResumePressed);
            CreateCenterButton(root.transform, "RestartButton", "RESTART RUN", new Vector2(0f, -66f), new Vector2(440f, 60f),
                new Color(0.05f, 0.08f, 0.062f, 0.98f), new Color(0.55f, 0.65f, 0.48f), hud.OnRestartPressed, 20);
            CreateCenterButton(root.transform, "MenuButton", "MAIN MENU", new Vector2(0f, -134f), new Vector2(440f, 60f),
                new Color(0.05f, 0.08f, 0.062f, 0.98f), new Color(0.55f, 0.65f, 0.48f), hud.OnMainMenuPressed, 20);

            CreateText(root.transform, "PauseHint", "ESC TO RESUME", 11,
                new Color(0.55f, 0.62f, 0.52f), TextAnchor.MiddleCenter,
                Center, Center, Center, new Vector2(0f, -222f), new Vector2(500f, 22f), _narrowFont);
            return root;
        }

        private static GameObject BuildVictoryScreen(Canvas canvas, HUDController hud)
        {
            GameObject root = CreateGameplayScreen(canvas, "VictoryPanel", "EXTRACTION COMPLETE",
                "YOU MADE IT OUT OF QUARANTINE ZONE 07", new Color(0.42f, 0.95f, 0.6f), out Text detail);

            hud.victoryTimeText = detail;
            detail.fontSize = 20;
            detail.text = "EXTRACTION TIME  00:00";

            CreateText(root.transform, "VictoryLine", "SIGNAL RELAY ACTIVE  //  OPERATOR ALIVE  //  EVAC CONFIRMED", 12,
                new Color(0.68f, 0.78f, 0.62f), TextAnchor.MiddleCenter,
                Center, Center, Center, new Vector2(0f, 32f), new Vector2(640f, 22f), _narrowFont);

            CreateCenterButton(root.transform, "VictoryRestartButton", "RUN AGAIN", new Vector2(0f, -8f), new Vector2(440f, 60f),
                new Color(0.09f, 0.16f, 0.1f, 0.98f), new Color(0.42f, 0.95f, 0.6f), hud.OnRestartPressed);
            CreateCenterButton(root.transform, "VictoryMenuButton", "MAIN MENU", new Vector2(0f, -80f), new Vector2(440f, 60f),
                new Color(0.05f, 0.08f, 0.062f, 0.98f), new Color(0.55f, 0.65f, 0.48f), hud.OnMainMenuPressed, 20);
            return root;
        }

        private static GameObject BuildDefeatScreen(Canvas canvas, HUDController hud)
        {
            GameObject root = CreateGameplayScreen(canvas, "DefeatPanel", "SIGNAL LOST",
                "THE QUARANTINE CLAIMED ANOTHER OPERATIVE", new Color(0.95f, 0.3f, 0.22f), out Text detail);
            detail.text = "NO EXTRACTION  //  NO RESCUE  //  ZONE 07 KEEPS ITS DEAD";
            detail.fontSize = 14;

            CreateText(root.transform, "DefeatLine", "THE RELAY WAS NEVER REACHED. TRY A QUIETER ROUTE.", 12,
                new Color(0.7f, 0.66f, 0.58f), TextAnchor.MiddleCenter,
                Center, Center, Center, new Vector2(0f, 32f), new Vector2(620f, 22f), _narrowFont);

            CreateCenterButton(root.transform, "DefeatRestartButton", "RETRY RUN", new Vector2(0f, -8f), new Vector2(440f, 60f),
                new Color(0.2f, 0.06f, 0.045f, 0.98f), new Color(0.95f, 0.4f, 0.26f), hud.OnRestartPressed);
            CreateCenterButton(root.transform, "DefeatMenuButton", "MAIN MENU", new Vector2(0f, -80f), new Vector2(440f, 60f),
                new Color(0.05f, 0.08f, 0.062f, 0.98f), new Color(0.55f, 0.65f, 0.48f), hud.OnMainMenuPressed, 20);
            return root;
        }

        private static GameObject CreateGameplayScreen(Canvas canvas, string name, string title, string subtitle,
            Color accent, out Text detail)
        {
            Image overlay = CreateImage(canvas.transform, name, _uiFlat, new Color(0.004f, 0.009f, 0.007f, 0.84f),
                Image.Type.Simple, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, true);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            Image panel = CreateImage(overlay.transform, "Panel", _uiButton,
                new Color(0.026f, 0.045f, 0.034f, 0.985f), Image.Type.Sliced,
                Center, Center, Center, Vector2.zero, new Vector2(700f, 560f), true);
            panel.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.65f);

            Image topAccent = CreateImage(panel.transform, "TopAccent", _uiFlat, accent, Image.Type.Simple,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -5f), new Vector2(0f, 5f), false);
            topAccent.rectTransform.offsetMin = new Vector2(18f, 0f);
            topAccent.rectTransform.offsetMax = new Vector2(-18f, 0f);

            CreateText(panel.transform, "ScreenCategory", "DEAD SIGNAL  //  QUARANTINE RUN", 11,
                new Color(0.55f, 0.62f, 0.52f), TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -30f), new Vector2(700f, 20f), _narrowFont);

            CreateText(panel.transform, "ScreenTitle", title, 42, new Color(0.92f, 0.95f, 0.86f), TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -58f), new Vector2(700f, 58f));

            CreateText(panel.transform, "ScreenSubtitle", subtitle, 12, accent, TextAnchor.MiddleCenter,
                TopLeft, TopLeft, TopLeft, new Vector2(0f, -124f), new Vector2(700f, 22f), _narrowFont);

            detail = CreateText(panel.transform, "ScreenDetail", string.Empty, 18, new Color(0.88f, 0.9f, 0.8f),
                TextAnchor.MiddleCenter, TopLeft, TopLeft, TopLeft, new Vector2(0f, -166f), new Vector2(700f, 30f), _narrowFont);

            CreateImage(panel.transform, "ScreenDivider", _uiFlat, new Color(0.45f, 0.52f, 0.42f, 0.4f), Image.Type.Simple,
                TopLeft, TopLeft, TopLeft, new Vector2(120f, -214f), new Vector2(460f, 1f), false);

            return overlay.gameObject;
        }

        private static CanvasGroup BuildFadeOverlay(Canvas canvas)
        {
            Image overlay = CreateImage(canvas.transform, "FadeOverlay", _uiFlat, Color.black, Image.Type.Simple,
                Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero, false);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;

            CanvasGroup group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }
    }
}
