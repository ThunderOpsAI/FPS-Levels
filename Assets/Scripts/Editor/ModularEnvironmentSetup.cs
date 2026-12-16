using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Imports modular Blender FBX environment pieces, generates shared 1024x1024 PBR textures
    /// (BaseMap, Normal, MetallicSmoothness) with WebGL/Android compression overrides,
    /// wires URP/Lit materials by role, configures walk-safe colliders, builds BakedArenaGeometry
    /// + Directional Light + ReflectionProbe in MainScene.unity, and bakes lighting.
    /// </summary>
    public static class ModularEnvironmentSetup
    {
        private const string ModelsDir = "Assets/Art/Environment/Models";
        private const string TexturesDir = "Assets/Art/Environment/Textures";
        private const string PrefabsDir = "Assets/Resources/Environment";
        private const string MaterialPath = "Assets/Resources/Environment/M_ArenaModular.mat";
        private const string FloorMaterialPath = "Assets/Resources/Environment/M_ArenaConcreteFloor.mat";
        private const string MetalMaterialPath = "Assets/Resources/Environment/M_ArenaMetalTrim.mat";

        private static readonly string[] ModuleNames =
        {
            "env_wall_panel_4m",
            "env_pillar_structural",
            "env_catwalk_4m",
            "env_cover_barrier",
            "env_cargo_container"
        };

        [MenuItem("Tools/Vanguard/Setup Modular Environment & Bake MainScene")]
        public static void SetupAndBake()
        {
            if (!HasRequiredModelAssets(out string missingModels))
            {
                Debug.LogError($"[ModularEnvironmentSetup] Setup cancelled because required FBX assets are missing: {missingModels}");
                return;
            }

            if (Shader.Find("Universal Render Pipeline/Lit") == null)
            {
                Debug.LogError("[ModularEnvironmentSetup] Setup cancelled because Universal Render Pipeline/Lit could not be found. Confirm the active render pipeline is URP and the URP package is available.");
                return;
            }

            EnsureDirectories();
            GenerateSharedPbrTextures(out Texture2D baseMap, out Texture2D normalMap, out Texture2D metallicMap);
            Material modularMat = CreateOrUpdateUrpLitMaterial(MaterialPath, baseMap, normalMap, metallicMap, new Color(0.72f, 0.75f, 0.80f, 1f), 0.25f, 0.48f, 1.0f);
            Material floorMat = CreateOrUpdateUrpLitMaterial(FloorMaterialPath, baseMap, normalMap, metallicMap, new Color(0.55f, 0.58f, 0.62f, 1f), 0.1f, 0.35f, 0.8f);
            floorMat.mainTextureScale = new Vector2(24f, 24f);
            EditorUtility.SetDirty(floorMat);
            Material metalMat = CreateOrUpdateUrpLitMaterial(MetalMaterialPath, baseMap, normalMap, metallicMap, new Color(0.45f, 0.50f, 0.58f, 1f), 0.75f, 0.68f, 1.1f);

            ConfigureFbxImportsAndBuildPrefabs(modularMat, metalMat);

            if (!HasRequiredPrefabAssets(out string missingPrefabs))
            {
                Debug.LogError($"[ModularEnvironmentSetup] Setup stopped before modifying MainScene because required prefabs were not created: {missingPrefabs}");
                return;
            }

            BuildMainSceneBakedGeometryAndBake(floorMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ModularEnvironmentSetup] PBR textures, URP/Lit materials, BakedArenaGeometry, and Lightmap bake started.");
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(ModelsDir);
            Directory.CreateDirectory(TexturesDir);
            Directory.CreateDirectory(PrefabsDir);
        }

        private static bool HasRequiredModelAssets(out string missingAssets)
        {
            var missing = new System.Collections.Generic.List<string>();
            foreach (string moduleName in ModuleNames)
            {
                string path = $"{ModelsDir}/{moduleName}.fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    missing.Add(path);
                }
            }

            missingAssets = string.Join(", ", missing);
            return missing.Count == 0;
        }

        private static bool HasRequiredPrefabAssets(out string missingAssets)
        {
            var missing = new System.Collections.Generic.List<string>();
            foreach (string moduleName in ModuleNames)
            {
                string path = $"{PrefabsDir}/{moduleName}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    missing.Add(path);
                }
            }

            missingAssets = string.Join(", ", missing);
            return missing.Count == 0;
        }

        private static void GenerateSharedPbrTextures(out Texture2D baseTex, out Texture2D normalTex, out Texture2D metallicTex)
        {
            const int size = 1024;
            string basePath = $"{TexturesDir}/env_tactical_BaseMap.png";
            string normalPath = $"{TexturesDir}/env_tactical_Normal.png";
            string metalPath = $"{TexturesDir}/env_tactical_MetallicSmoothness.png";

            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var norm = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var metal = new Texture2D(size, size, TextureFormat.RGBA32, true, true);

            var albedoPixels = new Color32[size * size];
            var normPixels = new Color32[size * size];
            var metalPixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool seamX = x % 256 < 4;
                    bool seamY = y % 256 < 4;
                    bool seam = seamX || seamY;
                    float grain = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.12f + Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.05f;
                    float edgeWear = (x % 256 >= 4 && x % 256 < 10) || (y % 256 >= 4 && y % 256 < 10) ? 0.08f : 0f;

                    float lum = seam ? 0.10f : Mathf.Clamp01(0.24f + grain + edgeWear);
                    byte r = (byte)Mathf.RoundToInt(lum * 255f);
                    byte g = (byte)Mathf.RoundToInt(Mathf.Clamp01(lum * 1.03f) * 255f);
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(lum * 1.08f) * 255f);
                    albedoPixels[y * size + x] = new Color32(r, g, b, 255);

                    byte nx = seamX ? (byte)84 : (byte)128;
                    byte ny = seamY ? (byte)84 : (byte)128;
                    normPixels[y * size + x] = new Color32(nx, ny, 255, 255);

                    byte m = seam ? (byte)40 : (byte)96;
                    byte smooth = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.35f + grain + edgeWear * 2f) * 255f);
                    metalPixels[y * size + x] = new Color32(m, m, m, smooth);
                }
            }

            albedo.SetPixels32(albedoPixels);
            norm.SetPixels32(normPixels);
            metal.SetPixels32(metalPixels);

            File.WriteAllBytes(basePath, albedo.EncodeToPNG());
            File.WriteAllBytes(normalPath, norm.EncodeToPNG());
            File.WriteAllBytes(metalPath, metal.EncodeToPNG());

            Object.DestroyImmediate(albedo);
            Object.DestroyImmediate(norm);
            Object.DestroyImmediate(metal);

            AssetDatabase.Refresh();
            ConfigureTextureImporter(basePath, false);
            ConfigureTextureImporter(normalPath, true);
            ConfigureTextureImporter(metalPath, false);

            baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            metallicTex = AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath);
        }

        private static void ConfigureTextureImporter(string path, bool isNormal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal && path.EndsWith("BaseMap.png");
            importer.maxTextureSize = 1024;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WebGL",
                overridden = true,
                maxTextureSize = 1024,
                format = TextureImporterFormat.DXT5
            });
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 1024,
                format = isNormal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6
            });
            importer.SaveAndReimport();
        }

        private static Material CreateOrUpdateUrpLitMaterial(
            string path, Texture2D baseMap, Texture2D normalMap, Texture2D metallicMap,
            Color baseColor, float metallic, float smoothness, float bumpScale)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTexture("_BumpMap", normalMap);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.SetTexture("_MetallicGlossMap", metallicMap);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureFbxImportsAndBuildPrefabs(Material modularMat, Material metalMat)
        {
            foreach (string mod in ModuleNames)
            {
                string fbxPath = $"{ModelsDir}/{mod}.fbx";
                var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer == null) continue;

                importer.globalScale = 1f;
                importer.generateSecondaryUV = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();

                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset == null) continue;

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                bool isMetal = mod == "env_pillar_structural" || mod == "env_catwalk_4m" || mod == "env_cargo_container";
                Material assignedMat = isMetal ? metalMat : modularMat;

                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = assignedMat;
                }

                ConfigurePrefabColliders(instance, mod);
                GameObjectUtility.SetStaticEditorFlags(instance, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

                string prefabPath = $"{PrefabsDir}/{mod}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Object.DestroyImmediate(instance);
            }
        }

        private static void ConfigurePrefabColliders(GameObject instance, string mod)
        {
            if (mod == "env_catwalk_4m")
            {
                var deck = instance.AddComponent<BoxCollider>();
                deck.center = new Vector3(0f, 0.14f, 0f);
                deck.size = new Vector3(4f, 0.28f, 3f);

                var railL = instance.AddComponent<BoxCollider>();
                railL.center = new Vector3(0f, 0.72f, -1.45f);
                railL.size = new Vector3(4f, 0.9f, 0.1f);

                var railR = instance.AddComponent<BoxCollider>();
                railR.center = new Vector3(0f, 0.72f, 1.45f);
                railR.size = new Vector3(4f, 0.9f, 0.1f);
                return;
            }

            MeshFilter mf = instance.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.gameObject.GetComponent<Collider>() == null)
            {
                mf.gameObject.AddComponent<BoxCollider>();
            }
        }

        private static void BuildMainSceneBakedGeometryAndBake(Material floorMat)
        {
            if (!HasRequiredPrefabAssets(out string missingPrefabs))
            {
                Debug.LogError($"[ModularEnvironmentSetup] Baked geometry was not changed because required prefabs are missing: {missingPrefabs}");
                return;
            }

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

            GameObject existing = GameObject.Find("BakedArenaGeometry");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            var root = new GameObject("BakedArenaGeometry");
            GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

            // Baked static floor slab (144m x 144m), named L1_Floor for ArenaRuntimeSmokeTests
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.name = "L1_Floor";
            floorGo.transform.SetParent(root.transform, false);
            floorGo.transform.position = new Vector3(0f, -0.15f, 0f);
            floorGo.transform.localScale = new Vector3(144f, 0.3f, 144f);
            floorGo.GetComponent<Renderer>().sharedMaterial = floorMat;
            GameObjectUtility.SetStaticEditorFlags(floorGo, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

            // Ensure Directional Light exists for Lightmapping
            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Baked_DirectionalLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.rotation = Quaternion.Euler(48f, -36f, 0f);
                Light sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.lightmapBakeType = LightmapBakeType.Mixed;
                sun.shadows = LightShadows.Soft;
                sun.intensity = 1.25f;
                sun.color = new Color(1.0f, 0.96f, 0.90f);
            }

            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/env_pillar_structural.prefab");
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/env_wall_panel_4m.prefab");
            GameObject catwalkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/env_catwalk_4m.prefab");
            GameObject containerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/env_cargo_container.prefab");
            GameObject barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/env_cover_barrier.prefab");

            const float half = 72f;
            for (int i = -2; i <= 2; i++)
            {
                float pos = i * 28f;
                SpawnStatic(pillarPrefab, root.transform, new Vector3(pos, 0f, half - 1.5f), Quaternion.identity);
                SpawnStatic(pillarPrefab, root.transform, new Vector3(pos, 0f, -half + 1.5f), Quaternion.identity);
                SpawnStatic(pillarPrefab, root.transform, new Vector3(-half + 1.5f, 0f, pos), Quaternion.identity);
                SpawnStatic(pillarPrefab, root.transform, new Vector3(half - 1.5f, 0f, pos), Quaternion.identity);
            }

            SpawnStatic(wallPrefab, root.transform, new Vector3(-36f, 0f, -56f), Quaternion.Euler(0f, 90f, 0f));
            SpawnStatic(containerPrefab, root.transform, new Vector3(-24f, 0f, -48f), Quaternion.identity);
            SpawnStatic(containerPrefab, root.transform, new Vector3(-10f, 0f, -38f), Quaternion.Euler(0f, 90f, 0f));
            SpawnStatic(catwalkPrefab, root.transform, new Vector3(22f, 7.8f, 14f), Quaternion.identity);
            SpawnStatic(barrierPrefab, root.transform, new Vector3(-44f, 0f, -43f), Quaternion.identity);
            SpawnStatic(barrierPrefab, root.transform, new Vector3(0f, 0f, 0f), Quaternion.identity);

            if (GameObject.Find("Arena_ReflectionProbe_Center") == null)
            {
                var probeGo = new GameObject("Arena_ReflectionProbe_Center");
                probeGo.transform.position = new Vector3(0f, 6f, 0f);
                ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = new Vector3(160f, 32f, 160f);
                probe.resolution = 128;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            Lightmapping.BakeAsync();
        }

        private static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[ModularEnvironmentSetup] Lightmap bake completed and MainScene.unity saved.");
            }
        }

        private static void SpawnStatic(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
    }
}
