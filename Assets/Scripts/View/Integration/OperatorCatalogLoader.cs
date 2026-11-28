using System;
using System.IO;
using FPS.Core.Catalog;
using UnityEngine;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Thin Unity loader that reads Assets/StreamingAssets/Catalogs/operators.json into FPS.Core.Catalog.OperatorRegistry,
    /// falling back gracefully to OperatorRegistry.CreateDefault() if the file is unavailable.
    /// </summary>
    public static class OperatorCatalogLoader
    {
        public static string GetOperatorsCatalogFullPath()
        {
            return Path.Combine(Application.streamingAssetsPath, OperatorRegistry.DefaultCatalogRelativePath);
        }

        public static OperatorRegistry LoadOrDefault(out bool loadedFromDisk)
        {
            string fullPath = GetOperatorsCatalogFullPath();
            if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
            {
                try
                {
                    OperatorRegistry registry = OperatorRegistry.LoadFromFile(fullPath);
                    loadedFromDisk = true;
                    return registry;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[OperatorCatalogLoader] Failed to parse '{fullPath}', using default catalog: {ex.Message}");
                }
            }

            loadedFromDisk = false;
            return OperatorRegistry.CreateDefault();
        }

        public static OperatorRegistry LoadOrDefault()
        {
            return LoadOrDefault(out _);
        }
    }
}
