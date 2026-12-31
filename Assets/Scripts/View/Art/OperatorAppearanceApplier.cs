using System;
using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Lightweight, SRP-Batcher-friendly applier for <see cref="OperatorAppearanceProfile"/>.
    /// Uses a single reused MaterialPropertyBlock (zero per-frame allocations, zero material cloning)
    /// and preserves friendly/hostile team readability via <see cref="TeamColorTrimApplier"/>.
    /// </summary>
    public sealed class OperatorAppearanceApplier : MonoBehaviour
    {
        public static readonly int VisorTintPropertyId = Shader.PropertyToID("_VisorTint");
        public static readonly int WearAmountPropertyId = Shader.PropertyToID("_WearAmount");
        public static readonly int WeatheringPropertyId = Shader.PropertyToID("_Weathering");
        public static readonly int ShoulderVariantPropertyId = Shader.PropertyToID("_ShoulderVariant");
        public static readonly int BadgeVariantPropertyId = Shader.PropertyToID("_BadgeVariant");
        public static readonly int HelmetTrimVariantPropertyId = Shader.PropertyToID("_HelmetTrimVariant");

        public const float DefaultTeamReadabilityStrength = 0.78f;

        private static readonly MaterialPropertyBlock SharedBlock = new MaterialPropertyBlock();

        [Header("Appearance Binding")]
        [SerializeField] private int chassisMaterialSlot = 0;
        [SerializeField] private int trimMaterialSlot = 1;
        [SerializeField] private float teamReadabilityStrength = DefaultTeamReadabilityStrength;
        [SerializeField] private bool tintBaseColorIfUrpLit = true;
        [SerializeField] private Transform visualScaleRoot;
        [SerializeField] private Transform shoulderRoot;
        [SerializeField] private Transform postureRoot;
        [SerializeField] private Renderer[] explicitRenderers = Array.Empty<Renderer>();
        [SerializeField] private GameObject[] shoulderVariantObjects = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] badgeVariantObjects = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] helmetTrimVariantObjects = Array.Empty<GameObject>();

        private OperatorAppearanceProfile m_ActiveProfile;
        private bool m_HasProfile;

        public OperatorAppearanceProfile ActiveProfile => m_ActiveProfile;
        public bool HasProfile => m_HasProfile;
        public float TeamReadabilityStrength => teamReadabilityStrength;

        /// <summary>
        /// Resolves the final team-readable trim color by blending the profile's trim accent
        /// toward the authoritative friendly/hostile color from <see cref="TeamColorTrimApplier"/>.
        /// </summary>
        public static Color ResolveReadableTrimColor(
            in OperatorAppearanceProfile profile,
            float readabilityStrength = DefaultTeamReadabilityStrength)
        {
            float t = Mathf.Clamp01(readabilityStrength);
            Color teamColor = TeamColorTrimApplier.GetTeamTrimColor(profile.IsFriendly);
            Color resolved = Color.Lerp(profile.TrimAccent, teamColor, t);
            resolved.a = 1.0f;
            return resolved;
        }

        /// <summary>
        /// Applies an appearance profile to a single renderer using a reused MaterialPropertyBlock.
        /// Never clones materials and safely clamps out-of-range slot indices.
        /// </summary>
        public static int ApplyToRenderer(
            Renderer renderer,
            in OperatorAppearanceProfile profile,
            int materialSlotIndex = 0,
            float readabilityStrength = DefaultTeamReadabilityStrength,
            bool tintBaseColorIfUrpLit = true)
        {
            if (!TeamColorTrimApplier.IsEligibleTrimRenderer(renderer))
            {
                return -1;
            }

            int resolvedSlot = TeamColorTrimApplier.ResolveMaterialSlotIndex(renderer, materialSlotIndex);
            if (resolvedSlot < 0)
            {
                return -1;
            }

            Color resolvedTrim = ResolveReadableTrimColor(in profile, readabilityStrength);
            Color opaqueChassis = new Color(
                Mathf.Clamp01(profile.ChassisTint.r),
                Mathf.Clamp01(profile.ChassisTint.g),
                Mathf.Clamp01(profile.ChassisTint.b),
                1.0f);
            Color opaqueVisor = new Color(
                Mathf.Clamp01(profile.VisorTint.r),
                Mathf.Clamp01(profile.VisorTint.g),
                Mathf.Clamp01(profile.VisorTint.b),
                1.0f);

            SharedBlock.Clear();
            renderer.GetPropertyBlock(SharedBlock, resolvedSlot);

            SharedBlock.SetColor(TacticalShaderIds.TeamAccent, resolvedTrim);
            SharedBlock.SetColor(TacticalShaderIds.TeamColor, resolvedTrim);
            SharedBlock.SetColor(TacticalShaderIds.AccentColor, resolvedTrim);
            SharedBlock.SetColor(VisorTintPropertyId, opaqueVisor);
            SharedBlock.SetFloat(TacticalShaderIds.Metallic, Mathf.Clamp(profile.Metallic, OperatorAppearanceProfile.MinMetallic, OperatorAppearanceProfile.MaxMetallic));
            SharedBlock.SetFloat(TacticalShaderIds.Smoothness, Mathf.Clamp(profile.Smoothness, OperatorAppearanceProfile.MinSmoothness, OperatorAppearanceProfile.MaxSmoothness));
            SharedBlock.SetFloat(WearAmountPropertyId, Mathf.Clamp(profile.WearAmount, OperatorAppearanceProfile.MinWearAmount, OperatorAppearanceProfile.MaxWearAmount));
            SharedBlock.SetFloat(WeatheringPropertyId, Mathf.Clamp(profile.WearAmount, OperatorAppearanceProfile.MinWearAmount, OperatorAppearanceProfile.MaxWearAmount));
            SharedBlock.SetFloat(ShoulderVariantPropertyId, profile.ShoulderVariantIndex);
            SharedBlock.SetFloat(BadgeVariantPropertyId, profile.BadgeVariantIndex);
            SharedBlock.SetFloat(HelmetTrimVariantPropertyId, profile.HelmetTrimVariantIndex);

            Material[] sharedMaterials = renderer.sharedMaterials;
            Material targetMat = sharedMaterials[resolvedSlot];
            if (tintBaseColorIfUrpLit && targetMat != null)
            {
                string shaderName = targetMat.shader != null ? targetMat.shader.name : string.Empty;
                bool isUrpLitOrUnlit =
                    string.Equals(shaderName, TacticalShaderIds.UrpLitFallbackShaderName, StringComparison.Ordinal) ||
                    string.Equals(shaderName, TacticalShaderIds.UrpUnlitFallbackShaderName, StringComparison.Ordinal);

                if (isUrpLitOrUnlit)
                {
                    SharedBlock.SetColor(TacticalShaderIds.BaseColor, opaqueChassis);
                    SharedBlock.SetColor(TacticalShaderIds.EmissionColor, resolvedTrim * 0.28f);
                }
            }

            renderer.SetPropertyBlock(SharedBlock, resolvedSlot);
            return resolvedSlot;
        }

        /// <summary>
        /// Applies chassis/surface properties and team-readable trim across all eligible renderers
        /// under <paramref name="root"/> via MaterialPropertyBlock (zero material cloning).
        /// </summary>
        public static int ApplyToHierarchy(
            GameObject root,
            in OperatorAppearanceProfile profile,
            int chassisSlotIndex = 0,
            int trimSlotIndex = 1,
            float readabilityStrength = DefaultTeamReadabilityStrength,
            bool tintBaseColorIfUrpLit = true)
        {
            if (root == null)
            {
                return 0;
            }

            Color resolvedTrim = ResolveReadableTrimColor(in profile, readabilityStrength);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
            int updatedCount = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!TeamColorTrimApplier.IsEligibleTrimRenderer(r))
                {
                    continue;
                }

                int appliedChassis = ApplyToRenderer(
                    r,
                    in profile,
                    chassisSlotIndex,
                    readabilityStrength,
                    tintBaseColorIfUrpLit);

                // If the renderer has a distinct trim slot, stamp authoritative team readability there too.
                Material[] sharedMaterials = r.sharedMaterials;
                if (sharedMaterials != null && trimSlotIndex >= 0 && trimSlotIndex < sharedMaterials.Length && trimSlotIndex != appliedChassis)
                {
                    TeamColorTrimApplier.ApplyToRenderer(
                        r,
                        resolvedTrim,
                        trimSlotIndex,
                        "_TeamAccent",
                        tintBaseColorIfUrpLit);
                }

                if (appliedChassis >= 0)
                {
                    updatedCount++;
                }
            }

            return updatedCount;
        }

        /// <summary>
        /// Applies clamped competitive silhouette scale and posture nuance onto visual-only transforms.
        /// Never modifies colliders or physics bounds.
        /// </summary>
        public static void ApplyPostureAndScale(
            in OperatorAppearanceProfile profile,
            Transform scaleRoot,
            Transform shoulderRootTransform = null,
            Transform postureRootTransform = null)
        {
            float clampedScale = Mathf.Clamp(
                profile.SilhouetteScale,
                OperatorAppearanceProfile.MinSilhouetteScale,
                OperatorAppearanceProfile.MaxSilhouetteScale);

            if (scaleRoot != null)
            {
                scaleRoot.localScale = new Vector3(clampedScale, clampedScale, clampedScale);
            }

            if (shoulderRootTransform != null)
            {
                float clampedShoulder = Mathf.Clamp(
                    profile.ShoulderWidthScale,
                    OperatorAppearanceProfile.MinShoulderWidthScale,
                    OperatorAppearanceProfile.MaxShoulderWidthScale);
                Vector3 current = shoulderRootTransform.localScale;
                shoulderRootTransform.localScale = new Vector3(clampedShoulder, current.y, current.z);
            }

            if (postureRootTransform != null)
            {
                float clampedTilt = Mathf.Clamp(
                    profile.PostureTiltDegrees,
                    OperatorAppearanceProfile.MinPostureTiltDegrees,
                    OperatorAppearanceProfile.MaxPostureTiltDegrees);
                postureRootTransform.localRotation = Quaternion.Euler(0f, 0f, clampedTilt);
            }
        }

        /// <summary>
        /// Clears MaterialPropertyBlock overrides from all eligible renderers under <paramref name="root"/>.
        /// </summary>
        public static int ClearFromHierarchy(GameObject root, int chassisSlotIndex = 0, int trimSlotIndex = 1)
        {
            if (root == null)
            {
                return 0;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
            int clearedCount = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!TeamColorTrimApplier.IsEligibleTrimRenderer(r))
                {
                    continue;
                }

                int resolvedChassis = TeamColorTrimApplier.ResolveMaterialSlotIndex(r, chassisSlotIndex);
                if (resolvedChassis >= 0)
                {
                    r.SetPropertyBlock(null, resolvedChassis);
                    clearedCount++;
                }

                Material[] sharedMaterials = r.sharedMaterials;
                if (sharedMaterials != null && trimSlotIndex >= 0 && trimSlotIndex < sharedMaterials.Length && trimSlotIndex != resolvedChassis)
                {
                    r.SetPropertyBlock(null, trimSlotIndex);
                }
            }

            return clearedCount;
        }

        public int ApplyProfile(string operatorId, int seed, bool isFriendly)
        {
            OperatorAppearanceProfile profile = OperatorAppearanceProfile.BuildForOperator(operatorId, seed, isFriendly);
            return ApplyProfile(in profile);
        }

        public int ApplyProfile(in OperatorAppearanceProfile profile)
        {
            m_ActiveProfile = profile;
            m_HasProfile = true;

            ApplyPostureAndScale(in profile, visualScaleRoot, shoulderRoot, postureRoot);
            ToggleVariantSet(shoulderVariantObjects, profile.ShoulderVariantIndex);
            ToggleVariantSet(badgeVariantObjects, profile.BadgeVariantIndex);
            ToggleVariantSet(helmetTrimVariantObjects, profile.HelmetTrimVariantIndex);

            if (explicitRenderers != null && explicitRenderers.Length > 0)
            {
                Color resolvedTrim = ResolveReadableTrimColor(in profile, teamReadabilityStrength);
                int count = 0;
                for (int i = 0; i < explicitRenderers.Length; i++)
                {
                    Renderer r = explicitRenderers[i];
                    if (!TeamColorTrimApplier.IsEligibleTrimRenderer(r))
                    {
                        continue;
                    }

                    int appliedChassis = ApplyToRenderer(
                        r,
                        in profile,
                        chassisMaterialSlot,
                        teamReadabilityStrength,
                        tintBaseColorIfUrpLit);

                    Material[] sharedMaterials = r.sharedMaterials;
                    if (sharedMaterials != null && trimMaterialSlot >= 0 && trimMaterialSlot < sharedMaterials.Length && trimMaterialSlot != appliedChassis)
                    {
                        TeamColorTrimApplier.ApplyToRenderer(
                            r,
                            resolvedTrim,
                            trimMaterialSlot,
                            "_TeamAccent",
                            tintBaseColorIfUrpLit);
                    }

                    if (appliedChassis >= 0)
                    {
                        count++;
                    }
                }

                return count;
            }

            return ApplyToHierarchy(
                gameObject,
                in profile,
                chassisMaterialSlot,
                trimMaterialSlot,
                teamReadabilityStrength,
                tintBaseColorIfUrpLit);
        }

        private static void ToggleVariantSet(GameObject[] variants, int activeIndex)
        {
            if (variants == null || variants.Length == 0)
            {
                return;
            }

            int clampedIndex = Mathf.Abs(activeIndex) % variants.Length;
            for (int i = 0; i < variants.Length; i++)
            {
                if (variants[i] != null)
                {
                    variants[i].SetActive(i == clampedIndex);
                }
            }
        }
    }
}
