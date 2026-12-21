using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VanguardBreach.Editor
{
    public static class AssetLineupPreview
    {
        private static readonly string OutputDir =
            @"C:\Users\james\.gemini\antigravity-cli\brain\32479951-835a-48bc-91ae-0d14eb9f5da3\scratch";

        [MenuItem("Tools/Vanguard/Render Asset Lineup Preview")]
        public static void RenderLineup()
        {
            Directory.CreateDirectory(OutputDir);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.color = Color.white;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            GameObject fillGo = new GameObject("Fill Light");
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.6f;
            fill.color = new Color(0.85f, 0.92f, 1.0f);
            fillGo.transform.rotation = Quaternion.Euler(25f, 140f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);

            // Shot 1: Operators + Weapons/Enemy/Equipment beside op_vanguard
            string[] row1 =
            {
                "Operators/op_vanguard",
                "Operators/op_phantom",
                "Operators/op_aegis",
                "Operators/op_marksman",
                "Operators/op_proxy",
                "Enemies/enm_sentry_turret",
                "Equipment/pickup_ablative_plate",
                "Weapons/wpn_proxy_carbine",
                "Weapons/wpn_lancer_ai",
                "Weapons/wpn_chorus_pulse",
                "Weapons/wpn_needle_pulse",
            };

            SpawnRow(row1, 1.35f, 0f);
            RenderCamera(
                new Vector3(0f, 2.5f, 14.5f),
                new Vector3(0f, 0.85f, 0f),
                Path.Combine(OutputDir, "unity_preview_operators_weapons.png"));

            // Clear spawned items for Shot 2: Props beside op_vanguard
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != lightGo && root != fillGo && root != ground)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            string[] row2 =
            {
                "Operators/op_vanguard",
                "Props/prop_container",
                "Props/prop_barrel",
                "Props/prop_barrier",
                "Props/prop_generator",
                "Props/prop_jump_pad",
                "Props/prop_crate",
            };

            SpawnRow(row2, 2.4f, 0f);
            RenderCamera(
                new Vector3(0f, 3.6f, 15.5f),
                new Vector3(0f, 0.9f, 0f),
                Path.Combine(OutputDir, "unity_preview_props.png"));

            Debug.Log($"AssetLineupPreview: Rendered 2 lineup screenshots to {OutputDir}");
        }

        private static void SpawnRow(string[] resourcePaths, float spacing, float zPos)
        {
            float startX = -0.5f * (resourcePaths.Length - 1) * spacing;
            for (int i = 0; i < resourcePaths.Length; i++)
            {
                GameObject prefab = Resources.Load<GameObject>(resourcePaths[i]);
                if (prefab == null)
                {
                    Debug.LogError($"AssetLineupPreview: Missing Resources/{resourcePaths[i]}");
                    continue;
                }

                GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (go == null) continue;

                float yOffset = resourcePaths[i].StartsWith("Weapons/", StringComparison.OrdinalIgnoreCase) ? 1.0f : 0f;
                go.transform.position = new Vector3(startX + i * spacing, yOffset, zPos);
                go.transform.rotation = Quaternion.identity;
            }
        }

        private static void RenderCamera(Vector3 pos, Vector3 lookAt, string outputPath)
        {
            GameObject camGo = new GameObject("PreviewCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f, 1f);
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);

            int width = 1920;
            int height = 1080;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;

            cam.Render();

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(outputPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
