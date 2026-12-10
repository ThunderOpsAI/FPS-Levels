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
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(HudLayoutValidator.ReferenceWidthPx, HudLayoutValidator.ReferenceHeightPx);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            CreateTitleLabel(canvasGo.transform);
            CreateButton(canvasGo.transform, "Btn_PlaySoloStory", "PLAY SOLO / STORY", new Vector2(0f, 115f), bootstrap.LaunchStoryMode);
            CreateButton(canvasGo.transform, "Btn_PlayBotTdm", "PLAY 4v4 BOT TDM", new Vector2(0f, 40f), bootstrap.LaunchBotTdmArena);
            CreateButton(canvasGo.transform, "Btn_PlayBotFFA", "PLAY BOT FREE-FOR-ALL", new Vector2(0f, -35f), bootstrap.LaunchBotFreeForAllArena);
            CreateButton(canvasGo.transform, "Btn_PlayBotDomination", "PLAY BOT DOMINATION", new Vector2(0f, -110f), bootstrap.LaunchBotDominationArena);
            CreateButton(canvasGo.transform, "Btn_PrivacyOptions", "PRIVACY OPTIONS", new Vector2(0f, -185f), bootstrap.OpenPrivacyOptionsForm);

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

        private static void CreateTitleLabel(Transform parent)
        {
            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(parent, false);
            RectTransform rt = titleGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 200f);
            rt.sizeDelta = new Vector2(900f, 90f);

            TMP_Text tmp = titleGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "VANGUARD BREACH — 4v4 TDM";
            tmp.fontSize = 48f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
        }

        private static void CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            UnityEngine.Events.UnityAction onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(360f, 68f);

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(0.14f, 0.42f, 0.68f, 0.95f);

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
            tmp.fontSize = 24f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }
    }
}
