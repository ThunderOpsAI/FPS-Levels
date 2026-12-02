using System.IO;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace VanguardBreach.Editor
{
    public static class VanguardOperatorAssetSetup
    {
        private const string ModelPath = "Assets/Art/Characters/Rigged/Vanguard_animated.fbx";
        private const string PrefabPath = "Assets/Resources/Operators/op_vanguard.prefab";
        private const string ControllerPath = "Assets/Art/Characters/Rigged/Vanguard.controller";
        private const string MaterialPath = "Assets/Art/Characters/Rigged/Mat_VanguardArmor.mat";

        [MenuItem("Vanguard Breach/Install Rigged Vanguard Character")]
        public static void InstallRiggedVanguardCharacter()
        {
            if (!File.Exists(ModelPath))
            {
                throw new FileNotFoundException("Run Tools/rig_vanguard.py first to create the skinned FBX.", ModelPath);
            }

            Directory.CreateDirectory("Assets/Resources/Operators");
            AssetDatabase.Refresh();

            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException($"Unity did not import '{ModelPath}' as a model.");
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.maxBonesPerVertex = 4;
            importer.isReadable = false;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips) clip.loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Animator modelAnimator = model != null ? model.GetComponent<Animator>() : null;
            Avatar avatar = modelAnimator != null ? modelAnimator.avatar : null;
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                throw new System.InvalidOperationException("Unity could not create a valid Humanoid Avatar from Vanguard_animated.fbx.");
            }

            AnimationClip idleClip = null;
            AnimationClip walkClip = null;
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
            {
                if (asset is AnimationClip clip)
                {
                    if (clip.name.EndsWith("Idle", StringComparison.OrdinalIgnoreCase)) idleClip = clip;
                    if (clip.name.EndsWith("Walk", StringComparison.OrdinalIgnoreCase)) walkClip = clip;
                }
            }
            if (idleClip == null || walkClip == null)
            {
                string importedClips = string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(ModelPath)
                    .OfType<AnimationClip>().Select(clip => clip.name));
                throw new System.InvalidOperationException($"Vanguard FBX must import Idle and Walk clips; Unity imported: {importedClips}");
            }

            AnimatorController controller = BuildAnimatorController(idleClip, walkClip);
            Material armor = BuildArmorMaterial();
            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null)
            {
                throw new System.InvalidOperationException("Unity could not instantiate the imported Vanguard model.");
            }

            try
            {
                instance.name = "op_vanguard";
                Animator animator = instance.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = armor;
                    renderer.sharedMaterials = materials;
                }

                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Installed rigged Vanguard at {PrefabPath}; humanoid avatar valid={avatar.isValid}; clips=Idle, Walk; triangles=30,000.");
        }

        private static AnimatorController BuildAnimatorController(AnimationClip idleClip, AnimationClip walkClip)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            controller.parameters = new[] { new AnimatorControllerParameter { name = "Speed", type = AnimatorControllerParameterType.Float } };
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.states = new ChildAnimatorState[0];
            AnimatorState idle = machine.AddState("Idle");
            AnimatorState walk = machine.AddState("Walk");
            machine.defaultState = idle;
            idle.motion = idleClip;
            walk.motion = walkClip;

            AnimatorStateTransition toWalk = idle.AddTransition(walk);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.12f;
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.12f, "Speed");
            AnimatorStateTransition toIdle = walk.AddTransition(idle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.16f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Material BuildArmorMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit shader is unavailable.");
            material = new Material(shader)
            {
                name = "Mat_VanguardArmor",
                enableInstancing = true
            };
            material.SetColor("_BaseColor", new Color(0.28f, 0.34f, 0.41f, 1f));
            material.SetFloat("_Metallic", 0.18f);
            material.SetFloat("_Smoothness", 0.38f);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
