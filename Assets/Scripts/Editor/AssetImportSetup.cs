using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace VanguardBreach.Editor
{
    public static class AssetImportSetup
    {
        private const string GameReadyFolder = "Assets/Art/Weapons/3D weapon assets/_game_ready";
        private const string PropsGameReadyFolder = "Assets/Art/Props/_game_ready";
        private const string RiggedCharactersFolder = "Assets/Art/Characters/Rigged";
        private const string AttachmentsFolder = "Assets/Art/Attachments";
        private const string BuildingsFolder = "Assets/Art/Environment/Buildings";
        private const string FpArmsFolder = "Assets/Art/Characters/FPArms";
        private const string EnvironmentModelsFolder = "Assets/Art/Environment/Models";
        private const string ShaderName = "VanguardBreach/URP/WeaponSurface";

        private static readonly Color PlayerAccentColor = new Color(0.18f, 0.61f, 0.86f, 1.0f);
        private static readonly Color EnemyAccentColor = new Color(0.92f, 0.55f, 0.12f, 1.0f);

        [MenuItem("Tools/Vanguard/Import All New Assets")]
        public static void ImportAllNewAssets()
        {
            ImportHandheldAssets();
            ImportProps();
            ImportOperators();
        }

        [MenuItem("Tools/Vanguard/Import Props")]
        public static void ImportProps()
        {
            ImportStaticFolder(PropsGameReadyFolder, "Assets/Resources/Props");
        }

        [MenuItem("Tools/Vanguard/Import P1 Round 3 Assets")]
        public static void ImportAllRound3Assets()
        {
            ImportFpArms();
            ImportZiplineKit();
            ImportAttachments();
            ImportBuildings();
        }

        [MenuItem("Tools/Vanguard/Import FP Arms")]
        public static void ImportFpArms()
        {
            string fbxPath = $"{FpArmsFolder}/fp_arms.fbx";
            if (!File.Exists(fbxPath))
            {
                Debug.LogWarning($"FP arms FBX not found: {fbxPath}");
                return;
            }

            Shader weaponShader = Shader.Find(ShaderName);
            if (weaponShader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found.");
            }

            AssetDatabase.Refresh();
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = false;
                importer.maxBonesPerVertex = 4;
                importer.isReadable = false;
                importer.SaveAndReimport();
            }

            string baseMapPath = $"{FpArmsFolder}/fp_arms_BaseMap.png";
            string normalPath = $"{FpArmsFolder}/fp_arms_Normal.png";
            string maskPath = $"{FpArmsFolder}/fp_arms_Mask.png";
            ConfigureTextureImporter(baseMapPath, TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6, 2048);
            ConfigureTextureImporter(normalPath, TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_5x5, 2048);
            ConfigureTextureImporter(maskPath, TextureImporterType.Default, false, TextureImporterFormat.ASTC_6x6, 2048);

            Material mat = BuildOrUpdateMaterialInFolder(FpArmsFolder, "fp_arms", weaponShader, baseMapPath, normalPath, maskPath, PlayerAccentColor);
            Directory.CreateDirectory("Assets/Resources/Characters");
            BuildPrefab(fbxPath, "fp_arms", mat, "Assets/Resources/Characters/fp_arms.prefab");
            Debug.Log("Imported FP Arms -> Assets/Resources/Characters/fp_arms.prefab");
        }

        [MenuItem("Tools/Vanguard/Import Zipline Kit")]
        public static void ImportZiplineKit()
        {
            string fbxPath = $"{EnvironmentModelsFolder}/trv_zipline_kit.fbx";
            if (!File.Exists(fbxPath))
            {
                Debug.LogWarning($"Zipline kit FBX not found: {fbxPath}");
                return;
            }

            Shader weaponShader = Shader.Find(ShaderName);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Materials/M_ArenaModular.mat");
            if (mat == null && weaponShader != null)
            {
                mat = new Material(weaponShader) { name = "M_trv_zipline_kit" };
                mat.SetColor("_BaseColor", new Color(0.22f, 0.25f, 0.29f, 1.0f));
                mat.SetColor("_AccentColor", PlayerAccentColor);
                Directory.CreateDirectory("Assets/Art/Environment/Materials");
                AssetDatabase.CreateAsset(mat, "Assets/Art/Environment/Materials/M_trv_zipline_kit.mat");
            }

            AssetDatabase.Refresh();
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.importAnimation = false;
                importer.isReadable = false;
                importer.SaveAndReimport();
            }

            Directory.CreateDirectory("Assets/Resources/Environment");
            BuildPrefab(fbxPath, "trv_zipline_kit", mat, "Assets/Resources/Environment/trv_zipline_kit.prefab");
            Debug.Log("Imported Zipline Kit -> Assets/Resources/Environment/trv_zipline_kit.prefab");
        }

        [MenuItem("Tools/Vanguard/Import Weapon Attachments")]
        public static void ImportAttachments()
        {
            if (!Directory.Exists(AttachmentsFolder))
            {
                Debug.LogWarning($"Attachments folder not found: {AttachmentsFolder}");
                return;
            }

            Shader weaponShader = Shader.Find(ShaderName);
            if (weaponShader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found.");
            }

            string matPath = $"{AttachmentsFolder}/M_Attachments_Shared.mat";
            Material sharedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (sharedMat == null)
            {
                sharedMat = new Material(weaponShader) { name = "M_Attachments_Shared" };
                sharedMat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f, 1.0f));
                sharedMat.SetColor("_AccentColor", PlayerAccentColor);
                AssetDatabase.CreateAsset(sharedMat, matPath);
            }

            Directory.CreateDirectory("Assets/Resources/Attachments");
            AssetDatabase.Refresh();

            string[] fbxFiles = Directory.GetFiles(AttachmentsFolder, "*.fbx", SearchOption.TopDirectoryOnly);
            int count = 0;
            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(fbxPath);
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer != null)
                {
                    importer.globalScale = 1.0f;
                    importer.useFileScale = true;
                    importer.importAnimation = false;
                    importer.meshCompression = ModelImporterMeshCompression.Medium;
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }

                BuildPrefab(fbxPath, id, sharedMat, $"Assets/Resources/Attachments/{id}.prefab");
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {count} weapon attachment prefabs -> Assets/Resources/Attachments/");
        }

        [MenuItem("Tools/Vanguard/Import Modular Buildings")]
        public static void ImportBuildings()
        {
            if (!Directory.Exists(BuildingsFolder))
            {
                Debug.LogWarning($"Buildings folder not found: {BuildingsFolder}");
                return;
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find(ShaderName);
            string matPath = $"{BuildingsFolder}/M_Buildings_Shared.mat";
            Material sharedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (sharedMat == null && litShader != null)
            {
                sharedMat = new Material(litShader) { name = "M_Buildings_Shared" };
                sharedMat.SetColor("_BaseColor", new Color(0.24f, 0.26f, 0.29f, 1.0f));
                AssetDatabase.CreateAsset(sharedMat, matPath);
            }

            Directory.CreateDirectory("Assets/Resources/Environment");
            AssetDatabase.Refresh();

            string[] fbxFiles = Directory.GetFiles(BuildingsFolder, "bld_*.fbx", SearchOption.TopDirectoryOnly);
            int count = 0;
            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(fbxPath);
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer != null)
                {
                    importer.globalScale = 1.0f;
                    importer.useFileScale = true;
                    importer.importAnimation = false;
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }

                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (model == null) continue;
                GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (instance == null) continue;
                try
                {
                    instance.name = id;
                    foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name.Contains("_Col_"))
                        {
                            Renderer r = child.GetComponent<Renderer>();
                            if (r != null) r.enabled = false;
                            if (child.GetComponent<Collider>() == null)
                            {
                                child.gameObject.AddComponent<BoxCollider>();
                            }
                        }
                        else
                        {
                            Renderer r = child.GetComponent<Renderer>();
                            if (r != null && sharedMat != null)
                            {
                                Material[] mats = r.sharedMaterials;
                                for (int i = 0; i < mats.Length; i++) mats[i] = sharedMat;
                                r.sharedMaterials = mats;
                            }
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(instance, $"Assets/Resources/Environment/{id}.prefab");
                    count++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {count} building prefabs -> Assets/Resources/Environment/");
        }

        [MenuItem("Tools/Vanguard/Import Operators")]
        public static void ImportOperators()
        {
            if (!Directory.Exists(RiggedCharactersFolder))
            {
                throw new DirectoryNotFoundException($"Rigged characters folder not found: {RiggedCharactersFolder}");
            }

            Shader weaponShader = Shader.Find(ShaderName);
            if (weaponShader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found. Ensure VanguardWeaponSurface.shader compiles.");
            }

            Directory.CreateDirectory("Assets/Resources/Operators");
            AssetDatabase.Refresh();

            string[] fbxFiles = Directory.GetFiles(RiggedCharactersFolder, "op_*.fbx", SearchOption.TopDirectoryOnly);
            if (fbxFiles.Length == 0)
            {
                Debug.LogWarning($"No op_*.fbx files found in {RiggedCharactersFolder}.");
                return;
            }

            int importedCount = 0;
            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(fbxPath);

                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"Unity did not import '{fbxPath}' as a ModelImporter.");
                }

                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.optimizeGameObjects = false;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                importer.maxBonesPerVertex = 4;
                importer.isReadable = false;
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.loopTime = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();

                string baseMapPath = $"{RiggedCharactersFolder}/{id}_BaseMap.png";
                string normalPath = $"{RiggedCharactersFolder}/{id}_Normal.png";
                string maskPath = $"{RiggedCharactersFolder}/{id}_Mask.png";
                ConfigureTextureImporter(baseMapPath, TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6, 1024);
                ConfigureTextureImporter(normalPath, TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_5x5, 1024);
                ConfigureTextureImporter(maskPath, TextureImporterType.Default, false, TextureImporterFormat.ASTC_6x6, 1024);

                Material armorMat = BuildOrUpdateMaterialInFolder(RiggedCharactersFolder, id, weaponShader, baseMapPath, normalPath, maskPath, PlayerAccentColor);
                Material trimMat = BuildOrUpdateTrimMaterial(RiggedCharactersFolder, id, weaponShader, PlayerAccentColor);

                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                Animator modelAnimator = model != null ? model.GetComponent<Animator>() : null;
                Avatar avatar = modelAnimator != null ? modelAnimator.avatar : null;
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                {
                    throw new InvalidOperationException($"Unity could not create a valid Humanoid Avatar from {fbxPath}.");
                }

                AnimationClip idleClip = null;
                AnimationClip walkClip = null;
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                {
                    if (asset is AnimationClip clip)
                    {
                        if (clip.name.EndsWith("Idle", StringComparison.OrdinalIgnoreCase)) idleClip = clip;
                        if (clip.name.EndsWith("Walk", StringComparison.OrdinalIgnoreCase)) walkClip = clip;
                    }
                }

                AnimatorController controller = BuildOperatorAnimatorController(id, idleClip, walkClip);
                string prefabPath = $"Assets/Resources/Operators/{id}.prefab";
                GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (instance == null)
                {
                    throw new InvalidOperationException($"Unity could not instantiate '{fbxPath}'.");
                }

                try
                {
                    instance.name = id;
                    Animator animator = instance.GetComponent<Animator>();
                    if (animator != null)
                    {
                        animator.runtimeAnimatorController = controller;
                        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                    }

                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] mats = renderer.sharedMaterials;
                        if (mats.Length >= 2)
                        {
                            mats[0] = armorMat;
                            mats[1] = trimMat;
                            for (int i = 2; i < mats.Length; i++) mats[i] = armorMat;
                        }
                        else if (mats.Length == 1)
                        {
                            mats = new Material[] { armorMat, trimMat };
                        }
                        renderer.sharedMaterials = mats;
                    }

                    PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }

                importedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"AssetImportSetup: Imported and prefabbed {importedCount} operator(s) from {RiggedCharactersFolder}.");
        }

        private static void ImportStaticFolder(string sourceFolder, string targetPrefabFolder)
        {
            if (!Directory.Exists(sourceFolder))
            {
                throw new DirectoryNotFoundException($"Game-ready folder not found: {sourceFolder}");
            }

            Shader weaponShader = Shader.Find(ShaderName);
            if (weaponShader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found. Ensure VanguardWeaponSurface.shader compiles.");
            }

            AssetDatabase.Refresh();

            string[] fbxFiles = Directory.GetFiles(sourceFolder, "*.fbx", SearchOption.TopDirectoryOnly);
            if (fbxFiles.Length == 0)
            {
                Debug.LogWarning($"No .fbx files found in {sourceFolder}.");
                return;
            }

            int importedCount = 0;
            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(fbxPath);

                ConfigureModelImporter(fbxPath);

                string baseMapPath = $"{sourceFolder}/{id}_BaseMap.png";
                string normalPath = $"{sourceFolder}/{id}_Normal.png";
                string maskPath = $"{sourceFolder}/{id}_Mask.png";

                int maxTexSize = GetMaxTextureSize(id);
                ConfigureTextureImporter(baseMapPath, TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6, maxTexSize);
                ConfigureTextureImporter(normalPath, TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_5x5, maxTexSize);
                ConfigureTextureImporter(maskPath, TextureImporterType.Default, false, TextureImporterFormat.ASTC_6x6, maxTexSize);

                Color accent = id.StartsWith("enm_", StringComparison.OrdinalIgnoreCase)
                    ? EnemyAccentColor
                    : PlayerAccentColor;
                Material material = BuildOrUpdateMaterialInFolder(sourceFolder, id, weaponShader, baseMapPath, normalPath, maskPath, accent);
                string prefabPath = string.IsNullOrEmpty(targetPrefabFolder) ? GetPrefabPath(id) : $"{targetPrefabFolder}/{id}.prefab";
                BuildPrefab(fbxPath, id, material, prefabPath);

                importedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"AssetImportSetup: Imported and prefabbed {importedCount} asset(s) from {sourceFolder}.");
        }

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

        private static Material BuildOrUpdateMaterialInFolder(
            string folder,
            string id,
            Shader shader,
            string baseMapPath,
            string normalPath,
            string maskPath,
            Color accent)
        {
            string materialPath = $"{folder}/M_{id}.mat";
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

            material.SetColor("_AccentColor", accent);

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildOrUpdateTrimMaterial(string folder, string id, Shader shader, Color accent)
        {
            string materialPath = $"{folder}/M_{id}_Trim.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = $"M_{id}_Trim",
                    enableInstancing = true
                };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
                material.enableInstancing = true;
            }

            material.SetColor("_Color", accent);
            material.SetColor("_AccentColor", accent);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static AnimatorController BuildOperatorAnimatorController(string id, AnimationClip idleClip, AnimationClip walkClip)
        {
            string controllerPath = $"{RiggedCharactersFolder}/{id}.controller";
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (existing != null)
            {
                return existing;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            if (idleClip != null)
            {
                AnimatorState idle = sm.AddState("Idle");
                idle.motion = idleClip;
                sm.defaultState = idle;
                if (walkClip != null)
                {
                    AnimatorState walk = sm.AddState("Walk");
                    walk.motion = walkClip;
                }
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Material BuildOrUpdateMaterial(
            string id,
            Shader shader,
            string baseMapPath,
            string normalPath,
            string maskPath)
        {
            Color accent = id.StartsWith("enm_", StringComparison.OrdinalIgnoreCase)
                ? EnemyAccentColor
                : PlayerAccentColor;
            return BuildOrUpdateMaterialInFolder(GameReadyFolder, id, shader, baseMapPath, normalPath, maskPath, accent);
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
            if (string.Equals(id, "wpn_needle_pulse", StringComparison.OrdinalIgnoreCase))
            {
                return 1024;
            }

            if (id.StartsWith("wpn_", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "enm_hound", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "enm_overwatch_node", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(id, "enm_sentry_turret", StringComparison.OrdinalIgnoreCase))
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
                id.StartsWith("tac_", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("pickup_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Equipment/{id}.prefab";
            }

            if (id.StartsWith("enm_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Enemies/{id}.prefab";
            }

            if (id.StartsWith("prop_", StringComparison.OrdinalIgnoreCase))
            {
                return $"Assets/Resources/Props/{id}.prefab";
            }

            return $"Assets/Resources/Weapons/{id}.prefab";
        }
    }
}
