using System.Collections.Generic;
using FPS.Core.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanguardBreach.View.Integration;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Phase 6 final optimization & Warfront 8v8 readiness tools (MAPS_SPEC Sections 7 & 9):
    /// - Marks static occluders/occludees and bakes StaticOcclusionCulling on all 4 MP scenes.
    /// - Audits character LODs (8k near / 3k far target) across Assets/Resources/Operators/.
    /// - Verifies Warfront (8v8, 16-player) spawn counts on all 4 multiplayer maps.
    /// </summary>
    public static class Phase6OptimizationBuilder
    {
        public const int CharacterNearTriBudget = 8000;
        public const int CharacterFarTriBudget = 3000;

        public static readonly (string Name, string ScenePath)[] MpScenes =
        {
            ("MP_CityCentre", CityCentreBlueprintBuilder.SceneAssetPath),
            ("MP_RelayArray", Phase3MapsBlueprintBuilder.RelayScenePath),
            ("MP_SubstationCore", Phase3MapsBlueprintBuilder.SubstationScenePath),
            ("MP_CitadelNexus", Phase3MapsBlueprintBuilder.CitadelScenePath)
        };

        [MenuItem("Tools/Vanguard/Maps/Bake Occlusion All Maps")]
        public static void BakeOcclusionAllMapsMenu()
        {
            for (int i = 0; i < MpScenes.Length; i++)
            {
                BakeOcclusionForScene(MpScenes[i].ScenePath);
            }
            Debug.Log("[Phase6OptimizationBuilder] Occlusion flags applied and StaticOcclusionCulling baked for all 4 MP maps.");
        }

        [MenuItem("Tools/Vanguard/Maps/Audit Character LODs & Warfront Readiness")]
        public static void AuditCharacterLodsAndWarfrontMenu()
        {
            string report = BuildCharacterAndWarfrontReport();
            Debug.Log(report);
        }

        public static int MarkStaticOccludersInActiveScene()
        {
            int marked = 0;
            StaticEditorFlags flags = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic;
            foreach (string rootName in new[] { "_Geo", "_Props" })
            {
                GameObject root = GameObject.Find(rootName);
                if (root == null) continue;
                foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null) continue;
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, flags);
                    marked++;
                }
            }
            return marked;
        }

        public static void BakeOcclusionForScene(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
            if (mapDef != null)
            {
                mapDef.ApplyLayoutVisibility(MapLayout.Full);
            }

            int marked = MarkStaticOccludersInActiveScene();
            StaticOcclusionCulling.smallestOccluder = 4.0f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100.0f;
            StaticOcclusionCulling.Compute();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[Phase6OptimizationBuilder] Baked occlusion for '{scene.name}' (marked {marked} static renderers).");
        }

        public static string BuildCharacterAndWarfrontReport()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Phase 6 Character LOD Audit (Target: <=8k near, <=3k far) ===");

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Operators" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                int tris = 0;
                foreach (SkinnedMeshRenderer smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh != null) tris += CityCentreKitBuilder.CountTriangles(smr.sharedMesh);
                }
                foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh != null) tris += CityCentreKitBuilder.CountTriangles(mf.sharedMesh);
                }

                bool hasLod = prefab.GetComponent<LODGroup>() != null;
                string status = (tris <= CharacterNearTriBudget && hasLod) ? "PASS" : "REVIEW (add LODGroup / reduce)";
                sb.AppendLine($"  {prefab.name}: {tris:N0} tris | LODGroup={hasLod} | {status}");
            }

            sb.AppendLine("=== Phase 6 Warfront (8v8 / 16-player) Spawn Readiness ===");
            for (int i = 0; i < MpScenes.Length; i++)
            {
                EditorSceneManager.OpenScene(MpScenes[i].ScenePath, OpenSceneMode.Single);
                MapDefinition mapDef = Object.FindFirstObjectByType<MapDefinition>();
                if (mapDef == null) continue;

                var a = new List<Vector3>();
                var b = new List<Vector3>();
                var ffa = new List<Vector3>();
                mapDef.CopyAlphaHomeSpawns(MapLayout.Warfront, a);
                mapDef.CopyBravoHomeSpawns(MapLayout.Warfront, b);
                mapDef.CopyFfaSpawns(MapLayout.Warfront, ffa);

                bool ready = a.Count >= 8 && b.Count >= 8 && ffa.Count >= 40;
                sb.AppendLine($"  {MpScenes[i].Name}: Alpha={a.Count}, Bravo={b.Count}, FFA={ffa.Count} | WarfrontReady={ready}");
            }

            return sb.ToString();
        }
    }
}
