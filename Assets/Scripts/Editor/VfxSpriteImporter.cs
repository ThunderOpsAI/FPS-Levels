using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FPS.Editor
{
    public static class VfxSpriteImporter
    {
        private const string TexturesFolder = "Assets/Art/VFX/Textures";
        private const string MaterialsFolder = "Assets/Art/VFX/Materials";
        private const string ResourcesVfxFolder = "Assets/Resources/VFX";

        private struct VfxSpec
        {
            public string Id;
            public string ShaderName;
            public bool IsAdditive;
        }

        private static readonly VfxSpec[] Specs =
        {
            new VfxSpec { Id = "vfx_muzzle_flash", ShaderName = "Universal Render Pipeline/Particles/Unlit", IsAdditive = true },
            new VfxSpec { Id = "vfx_smoke_puff",   ShaderName = "Universal Render Pipeline/Particles/Unlit", IsAdditive = false },
            new VfxSpec { Id = "vfx_spark",        ShaderName = "Universal Render Pipeline/Particles/Unlit", IsAdditive = true },
            new VfxSpec { Id = "vfx_scorch_decal", ShaderName = "Universal Render Pipeline/Unlit",           IsAdditive = false },
        };

        [MenuItem("Vanguard/Art/Import VFX Sprites")]
        public static void ImportAll()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ResourcesVfxFolder);

            foreach (var spec in Specs)
            {
                var texPath = $"{TexturesFolder}/{spec.Id}.png";
                ConfigureTexture(texPath);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex == null)
                {
                    Debug.LogError($"[VfxSpriteImporter] Missing texture at {texPath}");
                    continue;
                }

                CreateOrUpdateMaterial(spec, tex, $"{MaterialsFolder}/M_{spec.Id}.mat");
                CreateOrUpdateMaterial(spec, tex, $"{ResourcesVfxFolder}/M_{spec.Id}.mat");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VfxSpriteImporter] Completed VFX texture import, Art materials, and Resources/VFX sync.");
        }

        [MenuItem("Vanguard/Art/Sync VFX Materials to Resources")]
        public static void EnsureResourcesVfxMaterials()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ResourcesVfxFolder);

            int synced = 0;
            foreach (var spec in Specs)
            {
                var texPath = $"{TexturesFolder}/{spec.Id}.png";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex == null)
                {
                    Debug.LogError($"[VfxSpriteImporter] Missing texture at {texPath}");
                    continue;
                }

                CreateOrUpdateMaterial(spec, tex, $"{MaterialsFolder}/M_{spec.Id}.mat");
                CreateOrUpdateMaterial(spec, tex, $"{ResourcesVfxFolder}/M_{spec.Id}.mat");
                synced++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VfxSpriteImporter] Synced {synced}/{Specs.Length} VFX materials into {ResourcesVfxFolder}.");
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                Directory.CreateDirectory(assetFolder);
                AssetDatabase.Refresh();
            }
        }

        private static void ConfigureTexture(string texPath)
        {
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[VfxSpriteImporter] TextureImporter not found for {texPath}");
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;

            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = 512;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(androidSettings);

            importer.SaveAndReimport();
            Debug.Log($"[VfxSpriteImporter] Imported {texPath} (512, Clamp, AlphaIsTransparency, Android ASTC_6x6)");
        }

        private static void CreateOrUpdateMaterial(VfxSpec spec, Texture2D tex, string matPath)
        {
            var shader = Shader.Find(spec.ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[VfxSpriteImporter] Shader not found: {spec.ShaderName}");
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", Color.white);
            }

            // Configure URP Transparent surface
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // 1 = Transparent
            }

            if (mat.HasProperty("_Blend"))
            {
                // URP BlendMode: 0 = Alpha, 2 = Additive
                mat.SetFloat("_Blend", spec.IsAdditive ? 2f : 0f);
            }

            if (spec.IsAdditive)
            {
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.One);
                mat.SetInt("_SrcBlendAlpha", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlendAlpha", (int)BlendMode.One);
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                mat.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }

            mat.SetInt("_ZWrite", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_FLIPBOOKBLENDING_OFF");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);

            Debug.Log($"[VfxSpriteImporter] Saved {matPath} ({spec.ShaderName}, {(spec.IsAdditive ? "Additive" : "Alpha")})");
        }
    }
}
