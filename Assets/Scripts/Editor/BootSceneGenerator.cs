using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanguardBreach.View.Integration;
using VanguardBreach.View.UI;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Generates Assets/Scenes/Boot.unity and pins it to Build Settings index 0
    /// with StudioBootstrap, AudioListener, URP Camera, InputSystemUIInputModule EventSystem,
    /// and a responsive Landscape Hub Canvas.
    /// </summary>
    public static class BootSceneGenerator
    {
        public const string BootScenePath = "Assets/Scenes/Boot.unity";

        private static readonly string[] AdditionalScenePaths =
        {
            "Assets/Scenes/MainScene.unity"
        };

        [MenuItem("Vanguard Breach/Generate Boot Scene")]
        public static void GenerateBootSceneBatchmode()
        {
            GenerateBootSceneAndBuildSettings();
        }

        [MenuItem("Vanguard Breach/Generate Multiplayer Arena")]
        public static void GenerateMultiplayerArena()
        {
            const string arenaPath = "Assets/Scenes/MainScene.unity";
            Scene arenaScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 24f, -30f);
            cameraGo.transform.rotation = Quaternion.Euler(38f, 0f, 0f);

            new GameObject("ArenaRuntimeBootstrap", typeof(ArenaRuntimeBootstrap));
            new GameObject("ArenaMatchRuntime", typeof(ArenaMatchRuntime));
            new GameObject("VanguardTdmDirector", typeof(VanguardTdmDirector));

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.MarkSceneDirty(arenaScene);
            EditorSceneManager.SaveScene(arenaScene, arenaPath);
            AssetDatabase.Refresh();

            UpdateEditorBuildSettings();
        }

        public static void GenerateBootSceneAndBuildSettings()
        {
            string sceneDir = Path.GetDirectoryName(BootScenePath);
            if (!string.IsNullOrEmpty(sceneDir) && !Directory.Exists(sceneDir))
            {
                Directory.CreateDirectory(sceneDir);
            }

            Scene bootScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // URP Camera + AudioListener
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1.0f);

            // EventSystem with InputSystemUIInputModule (zero legacy StandaloneInputModule)
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemGo.transform.position = Vector3.zero;

            // StudioBootstrap
            var bootstrapGo = new GameObject("StudioBootstrap", typeof(StudioBootstrap));
            StudioBootstrap bootstrap = bootstrapGo.GetComponent<StudioBootstrap>();

            // Adaptive Landscape Hub Canvas
            var canvasGo = new GameObject("BootHubCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.localScale = Vector3.one;
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(HudLayoutValidator.ReferenceWidthPx, HudLayoutValidator.ReferenceHeightPx);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Top Header Bar
            CreateHeaderBar(canvasGo.transform, bootstrap);

            // Featured Campaign Card (Left)
            CreateModeCard(
                canvasGo.transform,
                "CampaignCardPanel",
                new Vector2(0.06f, 0.14f),
                new Vector2(0.46f, 0.78f),
                new Color(0.03f, 0.06f, 0.10f, 0.86f),
                new Color(0.18f, 0.76f, 1.0f, 0.95f),
                "SOLO CAMPAIGN",
                "SECTOR 04 // BREACH DRILL",
                "Deploy solo into Sector 04. Infiltrate the Cargo Yard, breach bunker defenses, and reach extraction.",
                "Btn_PlaySoloStory",
                "PLAY SOLO / STORY",
                new Color(0.10f, 0.48f, 0.76f, 0.96f),
                bootstrap.LaunchStoryMode);

            // Multiplayer Modes Panel (Right)
            CreateMultiplayerPanel(canvasGo.transform, bootstrap);

            EditorSceneManager.MarkSceneDirty(bootScene);
            EditorSceneManager.SaveScene(bootScene, BootScenePath);
            AssetDatabase.Refresh();

            UpdateEditorBuildSettings();
        }

        public static void UpdateEditorBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootScenePath, true)
            };

            foreach (string path in AdditionalScenePaths)
            {
                if (File.Exists(path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateHeaderBar(Transform parent, StudioBootstrap bootstrap)
        {
            var headerGo = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(parent, false);
            RectTransform rt = headerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, 0.82f);
            rt.anchorMax = new Vector2(0.94f, 0.94f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            headerGo.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.82f);

            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(headerGo.transform, false);
            RectTransform trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.02f, 0.36f);
            trt.anchorMax = new Vector2(0.75f, 0.92f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TMP_Text tmp = titleGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "VANGUARD BREACH  //  SECTOR 04  [2046]";
            tmp.fontSize = 38f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            var subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(headerGo.transform, false);
            RectTransform srt = subGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.02f, 0.06f);
            srt.anchorMax = new Vector2(0.75f, 0.38f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            TMP_Text stmp = subGo.GetComponent<TextMeshProUGUI>();
            stmp.text = "TACTICAL OPERATIONS HUB  //  SELECT DEPLOYMENT";
            stmp.fontSize = 18f;
            stmp.alignment = TextAlignmentOptions.Left;
            stmp.color = new Color(0.25f, 0.78f, 1f, 0.95f);
            stmp.raycastTarget = false;

            CreateAnchoredButton(
                headerGo.transform,
                "Btn_PrivacyOptions",
                "PRIVACY OPTIONS",
                new Vector2(0.78f, 0.18f),
                new Vector2(0.98f, 0.82f),
                new Color(0.10f, 0.16f, 0.24f, 0.95f),
                20f,
                bootstrap.OpenPrivacyOptionsForm);
        }

        private static void CreateModeCard(
            Transform parent,
            string panelName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            Color accentColor,
            string eyebrow,
            string title,
            string description,
            string buttonName,
            string buttonLabel,
            Color buttonColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var panelGo = new GameObject(panelName, typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(parent, false);
            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            panelGo.GetComponent<Image>().color = bgColor;

            var accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(panelGo.transform, false);
            RectTransform art = accentGo.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0.97f);
            art.anchorMax = Vector2.one;
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;
            accentGo.GetComponent<Image>().color = accentColor;

            CreateCardText(panelGo.transform, "Eyebrow", eyebrow, 18f, accentColor,
                new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.92f));
            CreateCardText(panelGo.transform, "Title", title, 34f, Color.white,
                new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.82f), FontStyles.Bold);
            CreateCardText(panelGo.transform, "Description", description, 20f, new Color(0.75f, 0.82f, 0.88f, 1f),
                new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.64f));

            CreateAnchoredButton(
                panelGo.transform,
                buttonName,
                buttonLabel,
                new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.24f),
                buttonColor,
                26f,
                onClick);
        }

        private static void CreateMultiplayerPanel(Transform parent, StudioBootstrap bootstrap)
        {
            var panelGo = new GameObject("MultiplayerCardPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(parent, false);
            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.49f, 0.14f);
            rt.anchorMax = new Vector2(0.94f, 0.78f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            panelGo.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.10f, 0.86f);

            var accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(panelGo.transform, false);
            RectTransform art = accentGo.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0.97f);
            art.anchorMax = Vector2.one;
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;
            accentGo.GetComponent<Image>().color = new Color(0.28f, 0.62f, 0.95f, 0.95f);

            CreateCardText(panelGo.transform, "Eyebrow", "COMBAT SIMULATIONS", 18f, new Color(0.28f, 0.62f, 0.95f, 0.95f),
                new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.94f));
            CreateCardText(panelGo.transform, "Title", "MULTIPLAYER ARENA", 32f, Color.white,
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.86f), FontStyles.Bold);

            CreateAnchoredButton(
                panelGo.transform,
                "Btn_PlayBotTdm",
                "PLAY 4V4 TDM  //  4V4 TACTICAL",
                new Vector2(0.06f, 0.52f),
                new Vector2(0.94f, 0.68f),
                new Color(0.12f, 0.36f, 0.58f, 0.95f),
                22f,
                bootstrap.LaunchBotTdmArena);

            CreateAnchoredButton(
                panelGo.transform,
                "Btn_PlayBotDomination",
                "PLAY DOMINATION  //  CAPTURE & HOLD",
                new Vector2(0.06f, 0.30f),
                new Vector2(0.94f, 0.46f),
                new Color(0.12f, 0.30f, 0.48f, 0.95f),
                22f,
                bootstrap.LaunchBotDominationArena);

            CreateAnchoredButton(
                panelGo.transform,
                "Btn_PlayBotFFA",
                "PLAY FREE-FOR-ALL  //  LONE WOLF",
                new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.24f),
                new Color(0.12f, 0.26f, 0.42f, 0.95f),
                22f,
                bootstrap.LaunchBotFreeForAllArena);
        }

        private static void CreateCardText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;
        }

        private static void CreateAnchoredButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color bgColor,
            float fontSize,
            UnityEngine.Events.UnityAction onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = btnGo.GetComponent<Image>();
            img.color = bgColor;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            UnityEventTools.AddPersistentListener(btn.onClick, onClick);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            TMP_Text tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }
    }
}
