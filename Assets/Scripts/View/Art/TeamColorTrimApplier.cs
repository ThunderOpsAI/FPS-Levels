using System;
using UnityEngine;

namespace VanguardBreach.View.Art
{
    /// <summary>
    /// Material-property-driven team-color trim system (Alpha = Cobalt Blue, Bravo = Crimson Amber).
    /// Applies per-slot MaterialPropertyBlocks so a single imported 3D operator model works cleanly
    /// for both Alpha and Bravo teams without duplicating materials.
    /// </summary>
    public static class TeamColorTrimApplier
    {
        /// <summary>Alpha team Cobalt Blue (#2D9CDB).</summary>
        public static readonly Color AlphaCobaltBlue = WeaponMasteryMaterialBuilder.AlphaCobaltColor;

        /// <summary>Bravo team Crimson Amber (#E8502C).</summary>
        public static readonly Color BravoCrimsonAmber = new Color(0.910f, 0.314f, 0.173f, 1.0f);

        private static readonly MaterialPropertyBlock SharedPropertyBlock = new MaterialPropertyBlock();

        public static Color GetTeamTrimColor(TeamAffiliation team)
        {
            return team == TeamAffiliation.Alpha ? AlphaCobaltBlue : BravoCrimsonAmber;
        }

        public static Color GetTeamTrimColor(bool isFriendly)
        {
            return isFriendly ? AlphaCobaltBlue : BravoCrimsonAmber;
        }

        /// <summary>
        /// Safely checks whether a renderer is eligible for character trim MaterialPropertyBlock updates.
        /// Skips null renderers, particle/trail effects, and 3D TextMeshPro nameplates.
        /// </summary>
        public static bool IsEligibleTrimRenderer(Renderer renderer)
        {
            if (renderer == null || renderer is ParticleSystemRenderer || renderer is TrailRenderer)
            {
                return false;
            }

            return renderer.GetComponent("TMP_Text") == null;
        }

        /// <summary>
        /// Resolves a safe material slot index for a renderer, clamping out-of-range indices to 0.
        /// Returns -1 if the renderer has no material slots.
        /// </summary>
        public static int ResolveMaterialSlotIndex(Renderer renderer, int materialSlotIndex)
        {
            if (renderer == null)
            {
                return -1;
            }

            Material[] sharedMaterials = renderer.sharedMaterials;
            int matCount = sharedMaterials != null ? sharedMaterials.Length : 0;
            if (matCount == 0)
            {
                return -1;
            }

            return (materialSlotIndex >= 0 && materialSlotIndex < matCount)
                ? materialSlotIndex
                : 0;
        }

        /// <summary>
        /// Applies the team trim color to a specific material slot on a renderer via MaterialPropertyBlock.
        /// Safely clamps out-of-range slot indices to 0 so single-material meshes and multi-material Tripo models both work.
        /// </summary>
        public static int ApplyToRenderer(
            Renderer renderer,
            TeamAffiliation team,
            int materialSlotIndex = 1,
            string propertyName = "_TeamAccent",
            bool tintBaseColorIfUrpLit = true)
        {
            return ApplyToRenderer(
                renderer,
                GetTeamTrimColor(team),
                materialSlotIndex,
                propertyName,
                tintBaseColorIfUrpLit);
        }

        /// <summary>
        /// Applies an explicit team/accent trim color to a specific material slot on a renderer via
        /// a reused MaterialPropertyBlock (zero per-call GC allocations, SRP-Batcher friendly).
        /// </summary>
        public static int ApplyToRenderer(
            Renderer renderer,
            Color trimColor,
            int materialSlotIndex = 1,
            string propertyName = "_TeamAccent",
            bool tintBaseColorIfUrpLit = true)
        {
            int resolvedSlot = ResolveMaterialSlotIndex(renderer, materialSlotIndex);
            if (resolvedSlot < 0)
            {
                return -1;
            }

            Material[] sharedMaterials = renderer.sharedMaterials;
            int customPropId = !string.IsNullOrEmpty(propertyName)
                ? Shader.PropertyToID(propertyName)
                : TacticalShaderIds.TeamAccent;

            Color opaqueTrim = new Color(
                Mathf.Clamp01(trimColor.r),
                Mathf.Clamp01(trimColor.g),
                Mathf.Clamp01(trimColor.b),
                1.0f);

            SharedPropertyBlock.Clear();
            renderer.GetPropertyBlock(SharedPropertyBlock, resolvedSlot);

            SharedPropertyBlock.SetColor(customPropId, opaqueTrim);
            SharedPropertyBlock.SetColor(TacticalShaderIds.TeamAccent, opaqueTrim);
            SharedPropertyBlock.SetColor(TacticalShaderIds.TeamColor, opaqueTrim);
            SharedPropertyBlock.SetColor(TacticalShaderIds.AccentColor, opaqueTrim);

            Material targetMat = sharedMaterials[resolvedSlot];
            if (tintBaseColorIfUrpLit && targetMat != null)
            {
                string shaderName = targetMat.shader != null ? targetMat.shader.name : string.Empty;
                bool isStandardUrpShader =
                    string.Equals(shaderName, TacticalShaderIds.UrpLitFallbackShaderName, StringComparison.Ordinal) ||
                    string.Equals(shaderName, TacticalShaderIds.UrpUnlitFallbackShaderName, StringComparison.Ordinal);

                if (isStandardUrpShader)
                {
                    SharedPropertyBlock.SetColor(TacticalShaderIds.BaseColor, opaqueTrim);
                    SharedPropertyBlock.SetColor(TacticalShaderIds.EmissionColor, opaqueTrim * 0.45f);
                }
            }

            renderer.SetPropertyBlock(SharedPropertyBlock, resolvedSlot);
            return resolvedSlot;
        }

        /// <summary>
        /// Clears any MaterialPropertyBlock overrides from all eligible renderers under a root object.
        /// </summary>
        public static int ClearFromHierarchy(GameObject root, int materialSlotIndex = 1)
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
                if (!IsEligibleTrimRenderer(r))
                {
                    continue;
                }

                int resolvedSlot = ResolveMaterialSlotIndex(r, materialSlotIndex);
                if (resolvedSlot < 0)
                {
                    continue;
                }

                r.SetPropertyBlock(null, resolvedSlot);
                clearedCount++;
            }

            return clearedCount;
        }

        /// <summary>
        /// Applies team-color trim across all mesh/skinned renderers under a character root.
        /// </summary>
        public static int ApplyToHierarchy(
            GameObject root,
            TeamAffiliation team,
            int materialSlotIndex = 1,
            string propertyName = "_TeamAccent",
            bool tintBaseColorIfUrpLit = true)
        {
            if (root == null)
            {
                return 0;
            }

            Color trimColor = GetTeamTrimColor(team);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
            int updatedCount = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!IsEligibleTrimRenderer(r))
                {
                    continue;
                }

                if (ApplyToRenderer(r, trimColor, materialSlotIndex, propertyName, tintBaseColorIfUrpLit) >= 0)
                {
                    updatedCount++;
                }
            }

            return updatedCount;
        }
    }

    /// <summary>
    /// Attached to spawned operator instances to drive runtime Alpha/Bravo team-color trim updates
    /// without duplicating meshes or materials.
    /// </summary>
    public sealed class TeamColorTrimController : MonoBehaviour
    {
        [SerializeField] private TeamAffiliation team = TeamAffiliation.Alpha;
        [SerializeField] private int trimMaterialSlot = 1;
        [SerializeField] private string trimPropertyName = "_TeamAccent";
        [SerializeField] private Renderer[] explicitTrimRenderers = Array.Empty<Renderer>();
        [SerializeField] private bool tintUrpLitBaseColor = true;

        public TeamAffiliation Team => team;
        public int TrimMaterialSlot => trimMaterialSlot;
        public string TrimPropertyName => trimPropertyName;
        public Color ActiveTrimColor => TeamColorTrimApplier.GetTeamTrimColor(team);

        public void Configure(
            TeamAffiliation initialTeam,
            int materialSlot,
            string propertyName = "_TeamAccent",
            Renderer[] trimRenderers = null,
            bool tintUrpLit = true)
        {
            team = initialTeam;
            trimMaterialSlot = materialSlot < 0 ? 0 : materialSlot;
            trimPropertyName = string.IsNullOrEmpty(propertyName) ? "_TeamAccent" : propertyName;
            explicitTrimRenderers = trimRenderers ?? Array.Empty<Renderer>();
            tintUrpLitBaseColor = tintUrpLit;
            ApplyTeamColor();
        }

        public void SetTeam(TeamAffiliation newTeam)
        {
            team = newTeam;
            ApplyTeamColor();
        }

        public int ApplyTeamColor()
        {
            if (explicitTrimRenderers != null && explicitTrimRenderers.Length > 0)
            {
                int count = 0;
                for (int i = 0; i < explicitTrimRenderers.Length; i++)
                {
                    if (TeamColorTrimApplier.ApplyToRenderer(
                        explicitTrimRenderers[i],
                        team,
                        trimMaterialSlot,
                        trimPropertyName,
                        tintUrpLitBaseColor) >= 0)
                    {
                        count++;
                    }
                }

                return count;
            }

            return TeamColorTrimApplier.ApplyToHierarchy(
                gameObject,
                team,
                trimMaterialSlot,
                trimPropertyName,
                tintUrpLitBaseColor);
        }
    }
}
