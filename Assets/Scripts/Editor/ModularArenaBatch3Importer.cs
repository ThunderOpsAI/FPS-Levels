using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ModularArenaBatch3Importer
{
    private static readonly string[] AssetIds =
    {
        "trv_tether_anchor",
        "env_blast_door",
        "env_ramp_stairs_ladder",
        "env_floor_roof_deck",
        "env_railing_parapet",
    };

    [MenuItem("Vanguard/Art/Import Modular Arena Batch 3")]
    public static void ImportBatch3()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Material sharedMat = null;
        string[] matGuids = AssetDatabase.FindAssets("M_ArenaModular t:Material");
        if (matGuids.Length > 0)
        {
            sharedMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(matGuids[0]));
        }

        if (sharedMat == null)
        {
            throw new InvalidOperationException("M_ArenaModular.mat not found in Assets.");
        }

        const string prefabFolder = "Assets/Resources/Environment";
        if (!AssetDatabase.IsValidFolder(prefabFolder))
        {
            Directory.CreateDirectory(prefabFolder);
            AssetDatabase.Refresh();
        }

        foreach (string id in AssetIds)
        {
            string fbxPath = $"Assets/Art/Environment/Models/{id}.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"ModelImporter not found for {fbxPath}");
            }

            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.SaveAndReimport();

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                throw new InvalidOperationException($"Failed to load FBX GameObject at {fbxPath}");
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = sharedMat;
                }

                string prefabPath = $"{prefabFolder}/{id}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Debug.Log($"[Batch3] Saved prefab: {prefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Batch3] Modular Arena Batch 3 import & prefabbing complete.");
    }
}
