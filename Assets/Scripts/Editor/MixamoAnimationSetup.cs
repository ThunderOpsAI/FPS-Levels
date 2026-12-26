using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VanguardBreach.Editor
{
    /// <summary>
    /// Configures all staged Mixamo FBX clips under Assets/Art/Characters/Animations/
    /// as Unity Humanoid animations (stripping heavy materials on With-Skin FBXs).
    /// </summary>
    public static class MixamoAnimationSetup
    {
        private const string AnimationsRoot = "Assets/Art/Characters/Animations";

        private static readonly string[] LoopingClipTokens =
        {
            "idle", "run", "strafe", "walk", "climb", "prone"
        };

        [MenuItem("Tools/Vanguard/Configure Mixamo Humanoid Animations")]
        public static void ConfigureAll()
        {
            if (!Directory.Exists(AnimationsRoot))
            {
                Debug.LogWarning($"Animations folder not found: {AnimationsRoot}");
                return;
            }

            string[] fbxFiles = Directory.GetFiles(AnimationsRoot, "*.fbx", SearchOption.AllDirectories);
            int configured = 0;
            int validHuman = 0;

            foreach (string rawPath in fbxFiles)
            {
                string fbxPath = rawPath.Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.meshCompression = ModelImporterMeshCompression.High;
                importer.isReadable = false;

                string lowerName = Path.GetFileNameWithoutExtension(fbxPath).ToLowerInvariant();
                bool shouldLoop = false;
                for (int i = 0; i < LoopingClipTokens.Length; i++)
                {
                    if (lowerName.Contains(LoopingClipTokens[i]))
                    {
                        shouldLoop = true;
                        break;
                    }
                }

                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        clips[i].name = Path.GetFileNameWithoutExtension(fbxPath);
                        clips[i].loopTime = shouldLoop;
                        clips[i].lockRootRotation = true;
                        clips[i].lockRootHeightY = true;
                        clips[i].keepOriginalOrientation = true;
                        clips[i].keepOriginalPositionY = true;
                    }
                    importer.clipAnimations = clips;
                }

                importer.SaveAndReimport();
                configured++;

                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                Animator anim = go != null ? go.GetComponent<Animator>() : null;
                if (anim != null && anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman)
                {
                    validHuman++;
                }
                else
                {
                    Debug.LogWarning($"Humanoid Avatar invalid for clip: {fbxPath}");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"MIXAMO_HUMANOID_DONE: configured={configured} validHuman={validHuman}");
        }
    }
}
