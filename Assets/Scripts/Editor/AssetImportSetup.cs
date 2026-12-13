using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VanguardBreach.Editor
{
    public static class AssetImportSetup
    {
        private const string GameReadyFolder = "Assets/Art/Weapons/3D weapon assets/_game_ready";
        private const string ShaderName = "VanguardBreach/URP/WeaponSurface";

        private static readonly Color PlayerAccentColor = new Color(0.18f, 0.61f, 0.86f, 1.0f);
        private static readonly Color EnemyAccentColor = new Color(0.92f, 0.55f, 0.12f, 1.0f);

        [MenuItem("Tools/Vanguard/Import Hand-held Assets")]
        public static void ImportHandheldAssets()
        {
            if (!Directory.Exists(GameReadyFolder))
            {
                throw new DirectoryNotFoundException($"Game-ready folder not found: {GameReadyFolder}");
            }

            Shader weaponShader = Shader.Find(ShaderName);
            if (weaponShader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found. Ensure VanguardWeaponSurface.shader compiles.");
            }

            AssetDatabase.Refresh();

            string[] fbxFiles = Directory.GetFiles(GameReadyFolder, "*.fbx", SearchOption.TopDirectoryOnly);
            if (fbxFiles.Length == 0)
            {
                Debug.LogWarning($"No .fbx files found in {GameReadyFolder}.");
                return;
            }

            int importedCount = 0;
            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(fbxPath);

                ConfigureModelImporter(fbxPath);

                string baseMapPath = $"{GameReadyFolder}/{id}_BaseMap.png";
                string normalPath = $"{GameReadyFolder}/{id}_Normal.png";
                string maskPath = $"{GameReadyFolder}/{id}_Mask.png";

                int maxTexSize = GetMaxTextureSize(id);
                ConfigureTextureImporter(baseMapPath, TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6, maxTexSize);
                ConfigureTextureImporter(normalPath, TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_5x5, maxTexSize);
                ConfigureTextureImporter(maskPath, TextureImporterType.Default, false, TextureImporterFormat.ASTC_6x6, maxTexSize);

                Material material = BuildOrUpdateMaterial(id, weaponShader, baseMapPath, normalPath, maskPath);
                string prefabPath = GetPrefabPath(id);
                BuildPrefab(fbxPath, id, material, prefabPath);

                importedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"AssetImportSetup: Imported and prefabbed {importedCount} asset(s) from {GameReadyFolder}.");
        }

        private static void ConfigureModelImporter(string fbxPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Unity did not import '{fbxPath}' as a ModelImporter.");
            }

            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
        }

        private static void ConfigureTextureImporter(
            string texturePath,
            TextureImporterType textureType,
            bool sRGB,
            TextureImporterFormat androidFormat,
            int maxSize)
        {
            if (!File.Exists(texturePath))
            {
                Debug.LogWarning($"Texture not found, skipping: {texturePath}");
                return;
            }

            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"Unity did not import '{texturePath}' as a TextureImporter.");
                return;
            }

            importer.textureType = textureType;
            importer.sRGBTexture = sRGB;
            importer.maxTextureSize = maxSize;

            TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = maxSize;
            androidSettings.format = androidFormat;
            importer.SetPlatformTextureSettings(androidSettings);

            int webMaxSize = maxSize > 1024 ? 1024 : 512;
            TextureImporterPlatformSettings webSettings = importer.GetPlatformTextureSettings("WebGL");
            webSettings.overridden = true;
            webSettings.maxTextureSize = webMaxSize;
            webSettings.format = TextureImporterFormat.Automatic;
            webSettings.textureCompression = TextureImporterCompression.Compressed;
            webSettings.crunchedCompression = textureType != TextureImporterType.NormalMap;
            webSettings.compressionQuality = 50;
            importer.SetPlatformTextureSettings(webSettings);

            importer.SaveAndReimport();
        }

        private static Material BuildOrUpdateMaterial(
            string id,
            Shader shader,
            string baseMapPath,
            string normalPath,
            string maskPath)
        {
            string materialPath = $"{GameReadyFolder}/M_{id}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = $"M_{id}",
                    enableInstancing = true
                };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
                material.enableInstancing = true;
            }

            Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);
            Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            Texture2D maskMap = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);

            if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
            if (normalMap != null) material.SetTexture("_BumpMap", normalMap);
            if (maskMap != null) material.SetTexture("_CamoMap", maskMap);

            Color accent = id.StartsWith("enm_", StringComparison.OrdinalIgnoreCase)
                ? EnemyAccentColor
                : PlayerAccentColor;
            material.SetColor("_AccentColor", accent);

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildPrefab(string fbxPath, string id, Material material, string prefabPath)
        {
            string prefabDir = Path.GetDirectoryName(prefabPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
            }

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
            {
                throw new InvalidOperationException($"Could not load model at '{fbxPath}'.");
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException($"Could not instantiate '{fbxPath}'.");
            }

            try
            {
                instance.name = id;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = renderer.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        mats[i] = material;
                    }
                    renderer.sharedMaterials = mats;
                }

                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static int GetMaxTextureSize(string id)
        {
            if (id.StartsWith("wpn_", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "enm_hound", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "enm_overwatch_node", StringComparison.OrdinalIgnoreCase))
            {
                return 2048;
            }
            return 1024;
        }

        private static string GetPrefabPath(string id)
        {
            if (id.StartsWith("wpn_", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("mel_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Weapons/{id}.prefab";
            }

            if (id.StartsWith("gren_", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("tac_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Equipment/{id}.prefab";
            }

            if (id.StartsWith("enm_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Enemies/{id}.prefab";
            }

            return $"Assets/Resources/Weapons/{id}.prefab";
        }
    }
}
