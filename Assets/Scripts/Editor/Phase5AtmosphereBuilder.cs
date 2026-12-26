using System.IO;
using FPS.Core.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Phase 5 Atmosphere & Timed Events applicator for all 4 multiplayer maps.
    /// Applies distinct directional sun lighting, Trilight ambient, linear fog (220m far clip),
    /// wires MapAtmosphereAndEventController, and captures 4 distinct comparison screenshots.
    /// </summary>
    public static class Phase5AtmosphereBuilder
    {
        public static readonly (string MapId, string ScenePath, Vector3 CamPos, Vector3 LookAt)[] AllMaps =
        {
            ("arena_city_centre", CityCentreBlueprintBuilder.SceneAssetPath, new Vector3(0f, 128f, -148f), new Vector3(0f, 2f, 0f)),
            ("arena_relay", Phase3MapsBlueprintBuilder.RelayScenePath, new Vector3(0f, 142f, -162f), new Vector3(0f, 8f, 0f)),
            ("arena_substation", Phase3MapsBlueprintBuilder.SubstationScenePath, new Vector3(0f, 124f, -138f), new Vector3(0f, 4f, 0f)),
            ("arena_citadel", Phase3MapsBlueprintBuilder.CitadelScenePath, new Vector3(0f, 140f, -160f), new Vector3(0f, 6f, 0f))
        };

        [MenuItem("Tools/Vanguard/Maps/Apply Phase 5 Atmosphere")]
        public static void ApplyAllMapsMenu()
        {
            for (int i = 0; i < AllMaps.Length; i++)
            {
                ApplyToScene(AllMaps[i].MapId, AllMaps[i].ScenePath, saveScene: true);
            }
            Debug.Log("[Phase5AtmosphereBuilder] Applied distinct lighting, fog, audio & timed events to all 4 maps.");
        }

        [MenuItem("Tools/Vanguard/Maps/Capture Phase 5 Comparison Screenshots")]
        public static void CapturePhase5ScreenshotsMenu()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string screenshotsDir = Path.Combine(projectRoot, "Screenshots");
            Directory.CreateDirectory(screenshotsDir);

            for (int i = 0; i < AllMaps.Length; i++)
            {
                var m = AllMaps[i];
                Scene scene = EditorSceneManager.OpenScene(m.ScenePath, OpenSceneMode.Single);
                MapAtmosphereProfile profile = MapAtmosphereAndEventController.GetProfileForMap(m.MapId);
                MapAtmosphereAndEventController.ApplyAtmosphereToActiveScene(profile);

                MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
                if (mapDef != null) mapDef.ApplyLayoutVisibility(MapLayout.Full);

                string outPath = Path.Combine(screenshotsDir, $"{scene.name}_Phase5.png");
                RenderShot(outPath, m.CamPos, m.LookAt, profile.fogColor, profile.cameraFarClip + 80f, 1280, 720);
                Debug.Log($"[Phase5AtmosphereBuilder] Captured '{outPath}' ({profile.moodLabel}).");
            }
        }

        public static void ApplyToScene(string mapId, string scenePath, bool saveScene = true)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            MapAtmosphereProfile profile = MapAtmosphereAndEventController.GetProfileForMap(mapId);
            MapAtmosphereAndEventController.ApplyAtmosphereToActiveScene(profile);

            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            if (mapDef != null)
            {
                mapDef.SetCameraFarClip(profile.cameraFarClip);
            }

            // Attach or update MapAtmosphereAndEventController on _Lighting
            GameObject lightingRoot = GameObject.Find("_Lighting");
            if (lightingRoot == null) lightingRoot = new GameObject("_Lighting");

            MapAtmosphereAndEventController ctrl = lightingRoot.GetComponent<MapAtmosphereAndEventController>();
            if (ctrl == null) ctrl = lightingRoot.AddComponent<MapAtmosphereAndEventController>();
            ctrl.Initialize(mapId, applySceneAtmosphere: true);

            // Preserve Section 7 single directional light rule
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            int dirCount = 0;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    dirCount++;
                    if (dirCount > 1) Object.DestroyImmediate(lights[i].gameObject);
                }
            }

            if (saveScene)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
        }

        private static void RenderShot(string outputPath, Vector3 pos, Vector3 lookAt, Color bgColor, float farClip, int width, int height)
        {
            var camGo = new GameObject("__TempPhase5Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = farClip;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prev = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(camGo);
            }
        }
    }
}
