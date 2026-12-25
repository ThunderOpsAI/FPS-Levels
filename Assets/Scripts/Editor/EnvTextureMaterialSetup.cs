using System.IO;
using UnityEditor;
using UnityEngine;

namespace FPS.Editor
{
    public static class EnvTextureMaterialSetup
    {
        private const string TexturesFolder = "Assets/Art/Environment/Textures";
        private const string MaterialsFolder = "Assets/Art/Environment/Materials";

        private static readonly string[] TextureIds =
        {
            "tex_concrete_floor_clean",
            "tex_concrete_floor_worn",
            "tex_concrete_wall",
            "tex_steel_graphite",
            "tex_steel_titanium",
            "tex_grating",
            "tex_hazard_stripes",
            "tex_rubber_floor",
            "tex_grip_panel",
        };

        [MenuItem("Vanguard/Art/Import Environment Textures & Create Materials")]
        public static void ImportAndCreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                Directory.CreateDirectory(MaterialsFolder);
                AssetDatabase.Refresh();
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[EnvTextureMaterialSetup] Could not find 'Universal Render Pipeline/Lit' shader.");
                return;
            }

            foreach (string id in TextureIds)
            {
                string basePath = $"{TexturesFolder}/{id}_BaseMap.png";
                string normalPath = $"{TexturesFolder}/{id}_Normal.png";
                string msPath = $"{TexturesFolder}/{id}_MetallicSmoothness.png";

                ConfigureTexture(basePath, isNormal: false, androidFormat: TextureImporterFormat.ASTC_6x6, sRGB: true);
                ConfigureTexture(normalPath, isNormal: true, androidFormat: TextureImporterFormat.ASTC_5x5, sRGB: false);
                ConfigureTexture(msPath, isNormal: false, androidFormat: TextureImporterFormat.ASTC_6x6, sRGB: false);

                Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
                Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                Texture2D msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);

                string matPath = $"{MaterialsFolder}/M_{id}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = urpLit;
                }

                mat.SetTexture("_BaseMap", baseTex);
                mat.SetTexture("_BumpMap", normalTex);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", 1.0f);

                mat.SetTexture("_MetallicGlossMap", msTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", 1.0f);

                if (id == "tex_grip_panel")
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.0f, 0.35f, 0.45f, 1.0f));
                }

                EditorUtility.SetDirty(mat);
                Debug.Log($"[EnvTextureMaterialSetup] Configured {id} -> {matPath}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigureTexture(string assetPath, bool isNormal, TextureImporterFormat androidFormat, bool sRGB)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[EnvTextureMaterialSetup] Missing TextureImporter for {assetPath}");
                return;
            }

            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = sRGB;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = androidFormat;
            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();
        }
    }
}
