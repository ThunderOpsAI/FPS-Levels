using System.IO;
using UnityEditor;
using UnityEngine;

namespace FPS.Editor
{
    public static class TacticalEquipmentBatchImporter
    {
        private const string ReadyDir = "Assets/Art/Weapons/3D weapon assets/_game_ready";
        private const string MaterialDir = "Assets/Art/Weapons/Materials";
        private const string PrefabDir = "Assets/Resources/Equipment";
        private const string ShaderName = "VanguardBreach/URP/WeaponSurface";

        private static readonly string[] AssetIds =
        {
            "tac_military_jetpack",
            "tac_cargo_rover",
            "tac_armored_gloves",
            "tac_tether_drone",
            "tac_thruster_belt",
        };

        private static readonly string[] Batch2AssetIds =
        {
            "tac_glide_wing",
            "tac_leg_exoskeleton",
            "tac_mag_boots",
            "tac_recon_drone",
            "tac_capacitor_cell",
        };

        [MenuItem("Vanguard/Art/Import 5 New Tactical Equipment")]
        public static void ImportAll()
        {
            ImportList(AssetIds, "5 tactical assets");
        }

        [MenuItem("Vanguard/Art/Import Batch 2 Tactical Equipment (5)")]
        public static void ImportBatch2()
        {
            ImportList(Batch2AssetIds, "Batch 2 tactical assets (5)");
        }

        private static void ImportList(string[] ids, string label)
        {
            EnsureFolder(MaterialDir);
            EnsureFolder(PrefabDir);

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[TacticalEquipmentBatchImporter] Shader not found: {ShaderName}");
                return;
            }

            foreach (string id in ids)
            {
                ConfigureTextures(id);
                Material mat = CreateOrUpdateMaterial(id, shader);
                CreateOrUpdatePrefab(id, mat);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TacticalEquipmentBatchImporter] Completed import & prefab creation for {label}.");
        }

        private static void ConfigureTextures(string id)
        {
            ConfigureTexture($"{ReadyDir}/{id}_BaseMap.png", isNormal: false, astcBlock: TextureImporterFormat.ASTC_6x6);
            ConfigureTexture($"{ReadyDir}/{id}_Mask.png", isNormal: false, astcBlock: TextureImporterFormat.ASTC_6x6);
            ConfigureTexture($"{ReadyDir}/{id}_Normal.png", isNormal: true, astcBlock: TextureImporterFormat.ASTC_5x5);
        }

        private static void ConfigureTexture(string path, bool isNormal, TextureImporterFormat astcBlock)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.maxTextureSize = 1024;

            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = astcBlock;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        private static Material CreateOrUpdateMaterial(string id, Shader shader)
        {
            string matPath = $"{MaterialDir}/M_{id}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ReadyDir}/{id}_BaseMap.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ReadyDir}/{id}_Normal.png"));
            mat.SetTexture("_CamoMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ReadyDir}/{id}_Mask.png"));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateOrUpdatePrefab(string id, Material mat)
        {
            string fbxPath = $"{ReadyDir}/{id}.fbx";
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[TacticalEquipmentBatchImporter] Missing FBX: {fbxPath}");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
            }

            string prefabPath = $"{PrefabDir}/{id}.prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
