using System;
using System.Collections.Generic;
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
    /// Section 7 Budget Audit across all 4 multiplayer maps + Phase 4B overview screenshot capture.
    /// </summary>
    public static class AllMapsBudgetAudit
    {
        public static readonly (string Key, string ScenePath, Vector3 CamPos, Vector3 LookAt)[] Phase4BMaps =
        {
            ("MP_RelayArray", Phase3MapsBlueprintBuilder.RelayScenePath, new Vector3(0f, 152f, -168f), new Vector3(0f, 8f, 0f)),
            ("MP_SubstationCore", Phase3MapsBlueprintBuilder.SubstationScenePath, new Vector3(0f, 130f, -142f), new Vector3(0f, 4f, 0f)),
            ("MP_CitadelNexus", Phase3MapsBlueprintBuilder.CitadelScenePath, new Vector3(0f, 148f, -166f), new Vector3(0f, 6f, 0f))
        };

        [MenuItem("Tools/Vanguard/Maps/Audit All Map Budgets")]
        public static void AuditAllMapBudgetsMenu()
        {
            var allMaps = new (string Name, string Path)[]
            {
                ("MP_CityCentre", CityCentreBlueprintBuilder.SceneAssetPath),
                ("MP_RelayArray", Phase3MapsBlueprintBuilder.RelayScenePath),
                ("MP_SubstationCore", Phase3MapsBlueprintBuilder.SubstationScenePath),
                ("MP_CitadelNexus", Phase3MapsBlueprintBuilder.CitadelScenePath)
            };

            bool allPass = true;
            for (int i = 0; i < allMaps.Length; i++)
            {
                CityCentreBudgetReport report = RunAuditForScene(allMaps[i].Path, openScene: true);
                string header = $"=== {allMaps[i].Name} ===\n{report}";
                if (report.Passes) Debug.Log(header);
                else { Debug.LogError(header); allPass = false; }
            }

            if (allPass) Debug.Log("[AllMapsBudgetAudit] ALL 4 MAPS PASSED Section 7 budgets.");
            else Debug.LogError("[AllMapsBudgetAudit] One or more maps exceeded Section 7 budgets.");
        }

        [MenuItem("Tools/Vanguard/Maps/Capture Phase 4B Overview Screenshots")]
        public static void CapturePhase4BOverviewsMenu()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string screenshotsDir = Path.Combine(projectRoot, "Screenshots");
            Directory.CreateDirectory(screenshotsDir);

            for (int i = 0; i < Phase4BMaps.Length; i++)
            {
                var m = Phase4BMaps[i];
                Scene scene = EditorSceneManager.OpenScene(m.ScenePath, OpenSceneMode.Single);
                MapDefinition mapDef = UnityEngine.Object.FindFirstObjectByType<MapDefinition>();
                if (mapDef != null) mapDef.ApplyLayoutVisibility(MapLayout.Full);

                string outPath = Path.Combine(screenshotsDir, $"{m.Key}_Phase4_Overview.png");
                RenderShot(outPath, m.CamPos, m.LookAt, CityCentreBudgetAudit.TargetCameraFarClip + 120f, 1280, 720);
                Debug.Log($"[AllMapsBudgetAudit] Captured '{outPath}' for '{scene.name}'.");
            }
        }

        public static CityCentreBudgetReport RunAuditForScene(string scenePath, bool openScene = true)
        {
            if (openScene)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            CityCentreBudgetReport report = CityCentreBudgetAudit.RunAuditOnCityCentreScene(openSceneIfNeeded: false);

            // Also verify Phase 4B prefab folders for LODGroup compliance (>500 tris)
            AuditFolderLod(Phase4BKitBuilder.RelayPrefabsDir, report);
            AuditFolderLod(Phase4BKitBuilder.SubstationPrefabsDir, report);
            AuditFolderLod(Phase4BKitBuilder.CitadelPrefabsDir, report);

            return report;
        }

        private static void AuditFolderLod(string folderPath, CityCentreBudgetReport report)
        {
            if (!AssetDatabase.IsValidFolder(folderPath)) return;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                report.PrefabsChecked++;

                int tris = 0;
                LODGroup lodGroup = prefab.GetComponent<LODGroup>();
                if (lodGroup != null)
                {
                    LOD[] lods = lodGroup.GetLODs();
                    if (lods.Length > 0 && lods[0].renderers != null)
                    {
                        for (int r = 0; r < lods[0].renderers.Length; r++)
                        {
                            if (lods[0].renderers[r] != null && lods[0].renderers[r].TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                            {
                                tris += CityCentreKitBuilder.CountTriangles(mf.sharedMesh);
                            }
                        }
                    }
                }
                else
                {
                    foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh != null) tris += CityCentreKitBuilder.CountTriangles(mf.sharedMesh);
                    }
                }

                if (tris > 500)
                {
                    report.PrefabsOver500Tris++;
                    if (lodGroup != null && lodGroup.lodCount >= 2) report.PrefabsOver500WithLod++;
                    else report.Failures.Add($"Prefab '{path}' has {tris} tris (>500) without an LODGroup (>=2 LODs).");
                }
            }
        }

        private static void RenderShot(string outputPath, Vector3 pos, Vector3 lookAt, float farClip, int width, int height)
        {
            var camGo = new GameObject("__TempCaptureCam");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = farClip;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.62f, 0.68f, 1f);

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
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }
    }
}
