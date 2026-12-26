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
    public sealed class CityCentreBudgetReport
    {
        public int FullActiveRenderers;
        public int CoreActiveRenderers;
        public int TotalTrianglesFull;
        public int TotalTrianglesCore;
        public int UniqueSharedMaterials;
        public int RealtimeDirectionalLights;
        public int RealtimeOtherLights;
        public int PrefabsChecked;
        public int PrefabsOver500Tris;
        public int PrefabsOver500WithLod;
        public float CameraFarClip;
        public readonly List<string> Failures = new List<string>();

        public bool Passes => Failures.Count == 0;

        public override string ToString()
        {
            return
                $"[CityCentreBudgetAudit] Passes={Passes}\n" +
                $"  Triangles: Full={TotalTrianglesFull:N0} / Core={TotalTrianglesCore:N0} (budget 500,000)\n" +
                $"  Active Renderers (Draw Calls proxy): Full={FullActiveRenderers} / Core={CoreActiveRenderers} (budget 300)\n" +
                $"  Unique Shared Materials (SetPass proxy): {UniqueSharedMaterials} (budget 100)\n" +
                $"  Realtime Lights: Directional={RealtimeDirectionalLights} (max 1), Other={RealtimeOtherLights} (max 0)\n" +
                $"  LOD Coverage (>500 tris): {PrefabsOver500WithLod}/{PrefabsOver500Tris} (total prefabs checked: {PrefabsChecked})\n" +
                $"  Camera Far Clip: {CameraFarClip:F1} m (target 220 m)\n" +
                (Failures.Count > 0 ? "  Failures:\n    - " + string.Join("\n    - ", Failures) : "  Failures: none");
        }
    }

    /// <summary>
    /// Section 7 Budget Audit & Phase 4A screenshot capture helper for MP_CityCentre.
    /// </summary>
    public static class CityCentreBudgetAudit
    {
        public const int MaxTrianglesBudget = 500_000;
        public const int MaxDrawCallsProxyBudget = 300;
        public const int MaxSetPassProxyBudget = 100;
        public const float TargetCameraFarClip = 220f;

        [MenuItem("Tools/Vanguard/Maps/Audit Budget")]
        public static void AuditBudgetMenu()
        {
            CityCentreBudgetReport report = RunAuditOnCityCentreScene(openSceneIfNeeded: true);
            if (report.Passes)
            {
                Debug.Log(report.ToString());
            }
            else
            {
                Debug.LogError(report.ToString());
            }
        }

        [MenuItem("Tools/Vanguard/Maps/Capture City Centre Screenshots")]
        public static void CaptureScreenshotsMenu()
        {
            CaptureScreenshots(CityCentreBlueprintBuilder.SceneAssetPath);
        }

        public static CityCentreBudgetReport RunAuditOnCityCentreScene(bool openSceneIfNeeded = false)
        {
            var report = new CityCentreBudgetReport();

            if (openSceneIfNeeded)
            {
                EditorSceneManager.OpenScene(CityCentreBlueprintBuilder.SceneAssetPath, OpenSceneMode.Single);
            }

            MapDefinition mapDef = UnityEngine.Object.FindFirstObjectByType<MapDefinition>();
            if (mapDef == null)
            {
                report.Failures.Add("MapDefinition missing in active scene.");
                return report;
            }

            report.CameraFarClip = mapDef.CameraFarClip;
            if (Mathf.Abs(mapDef.CameraFarClip - TargetCameraFarClip) > 0.5f)
            {
                report.Failures.Add($"Camera far clip is {mapDef.CameraFarClip:F1}m; expected {TargetCameraFarClip:F1}m.");
            }

            // Full layout stats
            mapDef.ApplyLayoutVisibility(MapLayout.Full);
            MeasureActiveSceneGeometry(out report.FullActiveRenderers, out report.TotalTrianglesFull, out HashSet<Material> mats);
            report.UniqueSharedMaterials = mats.Count;

            // Core layout stats
            mapDef.ApplyLayoutVisibility(MapLayout.Core);
            MeasureActiveSceneGeometry(out report.CoreActiveRenderers, out report.TotalTrianglesCore, out _);

            // Restore Full default visibility for clean inspection
            mapDef.ApplyLayoutVisibility(MapLayout.Full);

            // Lights check
            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || !l.gameObject.activeInHierarchy) continue;
                if (l.lightmapBakeType == LightmapBakeType.Baked) continue;
                if (l.type == LightType.Directional) report.RealtimeDirectionalLights++;
                else report.RealtimeOtherLights++;
            }

            // Budget assertions
            if (report.TotalTrianglesFull > MaxTrianglesBudget)
            {
                report.Failures.Add($"Full triangle count {report.TotalTrianglesFull:N0} exceeds {MaxTrianglesBudget:N0}.");
            }
            if (report.UniqueSharedMaterials > MaxSetPassProxyBudget)
            {
                report.Failures.Add($"Unique shared materials {report.UniqueSharedMaterials} exceeds {MaxSetPassProxyBudget}.");
            }
            if (report.FullActiveRenderers > MaxDrawCallsProxyBudget)
            {
                report.Failures.Add($"Full active renderer count {report.FullActiveRenderers} exceeds {MaxDrawCallsProxyBudget}.");
            }
            if (report.RealtimeDirectionalLights > 1 || report.RealtimeOtherLights > 0)
            {
                report.Failures.Add($"Realtime lights exceed budget (Dir={report.RealtimeDirectionalLights}, Other={report.RealtimeOtherLights}).");
            }

            // Prefab LOD audit (Shared + CityCentre)
            AuditPrefabFolderLod(CityCentreKitBuilder.SharedPrefabsDir, report);
            AuditPrefabFolderLod(CityCentreKitBuilder.CityPrefabsDir, report);

            return report;
        }

        private static void MeasureActiveSceneGeometry(out int activeRenderers, out int totalTriangles, out HashSet<Material> sharedMaterials)
        {
            activeRenderers = 0;
            totalTriangles = 0;
            sharedMaterials = new HashSet<Material>();

            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var skipLodChildren = new HashSet<Renderer>();
            LODGroup[] lodGroups = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int g = 0; g < lodGroups.Length; g++)
            {
                LOD[] lods = lodGroups[g].GetLODs();
                for (int l = 1; l < lods.Length; l++)
                {
                    if (lods[l].renderers == null) continue;
                    for (int r = 0; r < lods[l].renderers.Length; r++)
                    {
                        if (lods[l].renderers[r] != null) skipLodChildren.Add(lods[l].renderers[r]);
                    }
                }
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null || !mr.enabled || skipLodChildren.Contains(mr)) continue;
                activeRenderers++;

                if (mr.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                {
                    totalTriangles += CityCentreKitBuilder.CountTriangles(mf.sharedMesh);
                }

                Material[] mats = mr.sharedMaterials;
                if (mats != null)
                {
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] != null) sharedMaterials.Add(mats[m]);
                    }
                }
            }
        }

        private static void AuditPrefabFolderLod(string folderPath, CityCentreBudgetReport report)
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
                    if (lodGroup != null && lodGroup.lodCount >= 2)
                    {
                        report.PrefabsOver500WithLod++;
                    }
                    else
                    {
                        report.Failures.Add($"Prefab '{path}' has {tris} tris (>500) without an LODGroup (>=2 LODs).");
                    }
                }
            }
        }

        public static void CaptureScreenshots(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            MapDefinition mapDef = UnityEngine.Object.FindFirstObjectByType<MapDefinition>();
            if (mapDef != null)
            {
                mapDef.ApplyLayoutVisibility(MapLayout.Full);
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string screenshotsDir = Path.Combine(projectRoot, "Screenshots");
            Directory.CreateDirectory(screenshotsDir);

            RenderShot(
                Path.Combine(screenshotsDir, "MP_CityCentre_Phase4_Overview.png"),
                new Vector3(0f, 138f, -152f),
                new Vector3(0f, 2f, 0f),
                farClip: TargetCameraFarClip + 80f,
                width: 1280,
                height: 720);

            RenderShot(
                Path.Combine(screenshotsDir, "MP_CityCentre_Phase4_Street.png"),
                new Vector3(0f, 1.8f, -38f),
                new Vector3(0f, 2.2f, 10f),
                farClip: TargetCameraFarClip,
                width: 1280,
                height: 720);

            Debug.Log($"[CityCentreBudgetAudit] Captured Phase 4A screenshots in '{screenshotsDir}' for scene '{scene.name}'.");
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
