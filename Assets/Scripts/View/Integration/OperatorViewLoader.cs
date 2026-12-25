using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;
using TMPro;
using UnityEngine;
using VanguardBreach.View.Art;

namespace VanguardBreach.View.Integration
{
    /// <summary>
    /// Runtime handle attached to a spawned operator character (either a 3D prefab or a procedural placeholder capsule).
    /// Supports dynamic Alpha/Bravo team switching via <see cref="TeamColorTrimController"/>.
    /// </summary>
    public sealed class OperatorCharacterInstance : MonoBehaviour
    {
        private readonly List<Material> _ownedRuntimeMaterials = new List<Material>();

        public OperatorDefinition Definition { get; private set; }
        public TeamAffiliation Team { get; private set; }
        public bool IsPlaceholderRig { get; private set; }
        public TeamColorTrimController TrimController { get; private set; }
        public TextMeshPro NameplateText { get; private set; }
        public Renderer BodyRenderer { get; private set; }
        public Renderer TrimBandRenderer { get; private set; }

        internal void Initialize(
            OperatorDefinition definition,
            TeamAffiliation team,
            bool isPlaceholderRig,
            TeamColorTrimController trimController,
            TextMeshPro nameplateText,
            Renderer bodyRenderer,
            Renderer trimBandRenderer,
            IEnumerable<Material> ownedRuntimeMaterials)
        {
            Definition = definition;
            Team = team;
            IsPlaceholderRig = isPlaceholderRig;
            TrimController = trimController;
            NameplateText = nameplateText;
            BodyRenderer = bodyRenderer;
            TrimBandRenderer = trimBandRenderer;

            if (ownedRuntimeMaterials != null)
            {
                _ownedRuntimeMaterials.AddRange(ownedRuntimeMaterials);
            }

            SetTeam(team);
        }

        public void SetTeam(TeamAffiliation newTeam)
        {
            Team = newTeam;
            if (TrimController != null)
            {
                TrimController.SetTeam(newTeam);
            }

            if (NameplateText != null && Definition != null)
            {
                Color teamColor = TeamColorTrimApplier.GetTeamTrimColor(newTeam);
                NameplateText.color = teamColor;
                string teamTag = newTeam == TeamAffiliation.Alpha ? "ALPHA" : "BRAVO";
                NameplateText.text = $"{Definition.DisplayName}\n<size=60%>[{teamTag}] {Definition.Role}</size>";
            }
        }

        private void LateUpdate()
        {
            if (NameplateText != null && Camera.main != null)
            {
                Transform cam = Camera.main.transform;
                NameplateText.transform.rotation = Quaternion.LookRotation(
                    NameplateText.transform.position - cam.position,
                    Vector3.up);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedRuntimeMaterials.Count; i++)
            {
                Material mat = _ownedRuntimeMaterials[i];
                if (mat == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(mat);
                }
                else
                {
                    DestroyImmediate(mat);
                }
            }

            _ownedRuntimeMaterials.Clear();
        }
    }

    /// <summary>
    /// Thin FPS.View loader that instantiates an operator's 3D prefab from <see cref="OperatorDefinition.ModelPrefabPath"/>
    /// and binds team-color trim material properties. When the 3D model is not yet imported, automatically builds a
    /// tactical placeholder capsule with a team-colored trim band and world-space nameplate so the game runs immediately.
    /// </summary>
    public static class OperatorViewLoader
    {
        public static OperatorCharacterInstance SpawnOperator(
            OperatorRegistry registry,
            string operatorId,
            TeamAffiliation team,
            Transform parent = null,
            Vector3 worldPosition = default,
            Quaternion? worldRotation = null,
            Func<string, GameObject> customPrefabResolver = null)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            if (!registry.TryGet(operatorId, out OperatorDefinition definition))
            {
                throw new KeyNotFoundException($"Cannot spawn unknown operator '{operatorId}'.");
            }

            return SpawnOperator(definition, team, parent, worldPosition, worldRotation, customPrefabResolver);
        }

        public static OperatorCharacterInstance SpawnOperator(
            OperatorDefinition definition,
            TeamAffiliation team,
            Transform parent = null,
            Vector3 worldPosition = default,
            Quaternion? worldRotation = null,
            Func<string, GameObject> customPrefabResolver = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Quaternion rotation = worldRotation ?? Quaternion.identity;
            GameObject prefab = ResolvePrefab(definition.ModelPrefabPath, customPrefabResolver);

            if (prefab != null)
            {
                return InstantiateFromPrefab(prefab, definition, team, parent, worldPosition, rotation);
            }

            return BuildPlaceholderOperatorRig(definition, team, parent, worldPosition, rotation);
        }

        private static GameObject ResolvePrefab(string modelPrefabPath, Func<string, GameObject> customPrefabResolver)
        {
            if (string.IsNullOrWhiteSpace(modelPrefabPath))
            {
                return null;
            }

            if (customPrefabResolver != null)
            {
                return customPrefabResolver(modelPrefabPath);
            }

            GameObject prefab = Resources.Load<GameObject>(modelPrefabPath);
            if (prefab == null && !string.Equals(modelPrefabPath, "Operators/op_vanguard", StringComparison.Ordinal))
            {
                prefab = Resources.Load<GameObject>("Operators/op_vanguard");
            }

            return prefab;
        }

        private static OperatorCharacterInstance InstantiateFromPrefab(
            GameObject prefab,
            OperatorDefinition definition,
            TeamAffiliation team,
            Transform parent,
            Vector3 worldPosition,
            Quaternion rotation)
        {
            // Non-animated wrapper root holds transform/ground position and collider.
            // The prefab (with its Animator) lives on a child so Animator root/hips updates
            // cannot overwrite the grounding offset when the bot moves or respawns.
            GameObject instanceRoot = new GameObject($"Operator_{definition.Id}_{team}");
            if (parent != null)
            {
                instanceRoot.transform.SetParent(parent, false);
            }
            instanceRoot.transform.position = worldPosition;
            instanceRoot.transform.rotation = rotation;
            instanceRoot.transform.localScale = Vector3.one;

            GameObject visualRoot = UnityEngine.Object.Instantiate(prefab, instanceRoot.transform, false);
            visualRoot.name = "VisualRoot";
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

            Animator animator = visualRoot.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.applyRootMotion = false;
                if (Application.isPlaying && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    animator.Update(0f);
                }
            }

            NormalizeStandingHeightAndGround(instanceRoot, visualRoot, worldPosition.y, 1.88f);

            TeamColorTrimController trimController = instanceRoot.GetComponent<TeamColorTrimController>();
            if (trimController == null)
            {
                trimController = instanceRoot.AddComponent<TeamColorTrimController>();
            }

            List<Material> ownedMaterials = new List<Material>(4);
            ConvertUrpLitMaterialsToWeaponSurface(instanceRoot, ownedMaterials);

            Renderer primaryRenderer = instanceRoot.GetComponentInChildren<Renderer>();
            Renderer trimBandRenderer = primaryRenderer;
            Renderer[] explicitTrimRenderers = null;

            bool singleMaterialArmor = primaryRenderer != null
                && primaryRenderer.sharedMaterials != null
                && primaryRenderer.sharedMaterials.Length <= definition.TeamColorTrimMaterialSlot;
            if (singleMaterialArmor)
            {
                // Preserve the character's dark armor material instead of tinting the whole body solid blue/red.
                Renderer visorTrim = AttachAccentVisorTrim(instanceRoot.transform, definition.Id, team, ownedMaterials);
                if (visorTrim != null)
                {
                    trimBandRenderer = visorTrim;
                    explicitTrimRenderers = new[] { visorTrim };
                }
            }

            trimController.Configure(
                initialTeam: team,
                materialSlot: definition.TeamColorTrimMaterialSlot,
                propertyName: definition.TeamColorTrimPropertyName,
                trimRenderers: explicitTrimRenderers,
                tintUrpLit: true);

            TextMeshPro nameplate = CreateNameplate(instanceRoot.transform, definition, team, localHeight: 2.15f);

            OperatorCharacterInstance handle = instanceRoot.GetComponent<OperatorCharacterInstance>();
            if (handle == null)
            {
                handle = instanceRoot.AddComponent<OperatorCharacterInstance>();
            }

            handle.Initialize(
                definition: definition,
                team: team,
                isPlaceholderRig: false,
                trimController: trimController,
                nameplateText: nameplate,
                bodyRenderer: primaryRenderer,
                trimBandRenderer: trimBandRenderer,
                ownedRuntimeMaterials: ownedMaterials);

            return handle;
        }

        private static void NormalizeStandingHeightAndGround(
            GameObject instanceRoot,
            GameObject visualRoot,
            float targetFootY,
            float targetHeightMeters)
        {
            if (instanceRoot == null || visualRoot == null)
            {
                return;
            }

            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            if (!TryComputeRendererBounds(renderers, out Bounds combined, out float skinnedMinY, out bool hasSkinned))
            {
                return;
            }

            float beforeMinY = hasSkinned ? skinnedMinY : combined.min.y;
            float beforeRootY = instanceRoot.transform.position.y;

            if (combined.size.y <= 0.001f)
            {
                return;
            }

            // Apply scale and grounding offset on visualRoot (at/above the Animator GameObject),
            // never on animated child bones underneath the Animator.
            float scaleFactor = targetHeightMeters / combined.size.y;
            visualRoot.transform.localScale *= scaleFactor;

            if (!TryComputeRendererBounds(renderers, out combined, out skinnedMinY, out hasSkinned))
            {
                return;
            }

            float deltaY = targetFootY - combined.min.y;
            visualRoot.transform.position += new Vector3(0f, deltaY, 0f);

            Vector3 rootPos = instanceRoot.transform.position;
            instanceRoot.transform.position = new Vector3(rootPos.x, targetFootY, rootPos.z);

            TryComputeRendererBounds(renderers, out Bounds afterBounds, out float afterSkinnedMinY, out bool afterHasSkinned);
            float afterMinY = afterHasSkinned ? afterSkinnedMinY : afterBounds.min.y;
            Debug.Log(
                $"[OperatorViewLoader] Grounded '{instanceRoot.name}' (skinned={afterHasSkinned}): " +
                $"before(minY={beforeMinY:F4}, rootY={beforeRootY:F4}, diff={beforeMinY - beforeRootY:F4}) -> " +
                $"after(minY={afterMinY:F4}, rootY={instanceRoot.transform.position.y:F4}, diff={afterMinY - instanceRoot.transform.position.y:F4}, " +
                $"height={afterBounds.size.y:F3}m, deltaY={deltaY:F4})");
        }

        private static bool TryComputeRendererBounds(
            Renderer[] renderers,
            out Bounds combined,
            out float skinnedMinY,
            out bool hasSkinned)
        {
            combined = default;
            skinnedMinY = float.MaxValue;
            hasSkinned = false;
            bool hasBounds = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }

                if (r is SkinnedMeshRenderer)
                {
                    if (!hasSkinned || r.bounds.min.y < skinnedMinY)
                    {
                        skinnedMinY = r.bounds.min.y;
                        hasSkinned = true;
                    }
                }
            }

            return hasBounds;
        }

        private static void ConvertUrpLitMaterialsToWeaponSurface(GameObject root, List<Material> ownedMaterials)
        {
            if (root == null)
            {
                return;
            }

            Shader weaponSurface = Shader.Find("VanguardBreach/URP/WeaponSurface");
            if (weaponSurface == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    continue;
                }

                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null || src.shader == null || src.shader.name != "Universal Render Pipeline/Lit")
                    {
                        continue;
                    }

                    Material converted = new Material(weaponSurface)
                    {
                        name = src.name + "_WebGLWeaponSurface"
                    };
                    if (src.HasProperty("_BaseMap"))
                    {
                        converted.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                    }

                    Color baseColor = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                    if (converted.HasProperty("_BaseColor"))
                    {
                        converted.SetColor("_BaseColor", baseColor);
                    }

                    converted.color = baseColor;
                    mats[m] = converted;
                    ownedMaterials?.Add(converted);
                    changed = true;
                }

                if (changed)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static Renderer AttachAccentVisorTrim(
            Transform root,
            string operatorId,
            TeamAffiliation team,
            List<Material> ownedMaterials)
        {
            Transform anchor = null;
            Animator animator = root.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                anchor = animator.GetBoneTransform(HumanBodyBones.Head);
            }

            GameObject trimObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimObj.name = "VanguardTeamTrim";
            if (anchor != null)
            {
                Vector3 parentScale = anchor.lossyScale;
                float invX = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x));
                float invY = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
                float invZ = 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.z));

                trimObj.transform.SetParent(anchor, worldPositionStays: false);
                trimObj.transform.localPosition = new Vector3(0f, 0.06f * invY, 0.11f * invZ);
                trimObj.transform.localScale = new Vector3(0.18f * invX, 0.045f * invY, 0.08f * invZ);
            }
            else
            {
                trimObj.transform.SetParent(root, worldPositionStays: false);
                trimObj.transform.localPosition = new Vector3(0f, 1.54f, 0.14f);
                trimObj.transform.localScale = new Vector3(0.18f, 0.045f, 0.08f);
            }

            Collider trimCollider = trimObj.GetComponent<Collider>();
            if (trimCollider != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(trimCollider);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(trimCollider);
                }
            }

            Shader trimShader = TacticalShaderIds.FindUrpShaderOrFallback(
                TacticalShaderIds.UrpUnlitFallbackShaderName,
                useUnlitFallback: true);
            var trimMat = new Material(trimShader)
            {
                name = $"Mat_VanguardTeamTrim_{operatorId}"
            };
            trimMat.SetColor(TacticalShaderIds.BaseColor, TeamColorTrimApplier.GetTeamTrimColor(team));
            ownedMaterials.Add(trimMat);

            Renderer trimRenderer = trimObj.GetComponent<Renderer>();
            if (trimRenderer != null)
            {
                trimRenderer.sharedMaterial = trimMat;
            }

            return trimRenderer;
        }

        private static OperatorCharacterInstance BuildPlaceholderOperatorRig(
            OperatorDefinition definition,
            TeamAffiliation team,
            Transform parent,
            Vector3 worldPosition,
            Quaternion rotation)
        {
            var ownedMaterials = new List<Material>(2);
            var root = new GameObject($"OperatorPlaceholder_{definition.Id}_{team}");
            if (parent != null)
            {
                root.transform.SetParent(parent, worldPositionStays: false);
            }

            root.transform.SetPositionAndRotation(worldPosition, rotation);

            // Body capsule with URP silhouette material (operator chassis color + team rim)
            GameObject bodyObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyObj.name = "PlaceholderBody";
            bodyObj.transform.SetParent(root.transform, worldPositionStays: false);
            bodyObj.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            bodyObj.transform.localScale = new Vector3(0.72f, 0.90f, 0.72f);

            Material bodyMat = WeaponMasteryMaterialBuilder.CreateOperatorSilhouetteMaterial(definition.Id, team);
            ownedMaterials.Add(bodyMat);

            Renderer bodyRenderer = bodyObj.GetComponent<Renderer>();
            if (bodyRenderer != null)
            {
                bodyRenderer.sharedMaterial = bodyMat;
            }

            // Colored team-trim visor / chest collar band driven by TeamColorTrimController
            GameObject trimObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimObj.name = "TeamTrimVisor";
            trimObj.transform.SetParent(root.transform, worldPositionStays: false);
            trimObj.transform.localPosition = new Vector3(0f, 1.38f, 0.24f);
            trimObj.transform.localScale = new Vector3(0.56f, 0.18f, 0.26f);

            Collider trimCollider = trimObj.GetComponent<Collider>();
            if (trimCollider != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(trimCollider);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(trimCollider);
                }
            }

            Shader trimShader = TacticalShaderIds.FindUrpShaderOrFallback(
                TacticalShaderIds.UrpLitFallbackShaderName,
                useUnlitFallback: false);
            var trimMat = new Material(trimShader)
            {
                name = $"Mat_PlaceholderTrim_{definition.Id}"
            };
            trimMat.SetColor(TacticalShaderIds.BaseColor, TeamColorTrimApplier.GetTeamTrimColor(team));
            ownedMaterials.Add(trimMat);

            Renderer trimRenderer = trimObj.GetComponent<Renderer>();
            if (trimRenderer != null)
            {
                trimRenderer.sharedMaterial = trimMat;
            }

            // Bind TeamColorTrimController to both body rim and visor band
            TeamColorTrimController trimController = root.AddComponent<TeamColorTrimController>();
            trimController.Configure(
                initialTeam: team,
                materialSlot: definition.TeamColorTrimMaterialSlot,
                propertyName: definition.TeamColorTrimPropertyName,
                trimRenderers: new[] { bodyRenderer, trimRenderer },
                tintUrpLit: true);

            // Floating world-space nameplate
            TextMeshPro nameplate = CreateNameplate(root.transform, definition, team, localHeight: 2.15f);

            OperatorCharacterInstance handle = root.AddComponent<OperatorCharacterInstance>();
            handle.Initialize(
                definition: definition,
                team: team,
                isPlaceholderRig: true,
                trimController: trimController,
                nameplateText: nameplate,
                bodyRenderer: bodyRenderer,
                trimBandRenderer: trimRenderer,
                ownedRuntimeMaterials: ownedMaterials);

            return handle;
        }

        private static TextMeshPro CreateNameplate(
            Transform root,
            OperatorDefinition definition,
            TeamAffiliation team,
            float localHeight)
        {
            var plateObj = new GameObject("OperatorNameplate");
            plateObj.transform.SetParent(root, worldPositionStays: false);
            plateObj.transform.localPosition = new Vector3(0f, localHeight, 0f);

            TextMeshPro tmp = plateObj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 2.6f;
            tmp.color = TeamColorTrimApplier.GetTeamTrimColor(team);
            string teamTag = team == TeamAffiliation.Alpha ? "ALPHA" : "BRAVO";
            tmp.text = $"{definition.DisplayName}\n<size=60%>[{teamTag}] {definition.Role}</size>";

            RectTransform rt = tmp.rectTransform;
            rt.sizeDelta = new Vector2(3.6f, 0.9f);
            return tmp;
        }
    }
}
