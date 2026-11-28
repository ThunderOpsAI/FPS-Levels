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

        public static Color GetTeamTrimColor(TeamAffiliation team)
        {
            return team == TeamAffiliation.Alpha ? AlphaCobaltBlue : BravoCrimsonAmber;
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

            int resolvedSlot = (materialSlotIndex >= 0 && materialSlotIndex < matCount)
                ? materialSlotIndex
                : 0;

            Color trimColor = GetTeamTrimColor(team);
            int customPropId = !string.IsNullOrEmpty(propertyName)
                ? Shader.PropertyToID(propertyName)
                : TacticalShaderIds.TeamAccent;

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block, resolvedSlot);

            block.SetColor(customPropId, trimColor);
            block.SetColor(TacticalShaderIds.TeamAccent, trimColor);
            block.SetColor(TacticalShaderIds.TeamColor, trimColor);
            block.SetColor(TacticalShaderIds.AccentColor, trimColor);

            Material targetMat = sharedMaterials[resolvedSlot];
            if (tintBaseColorIfUrpLit && targetMat != null)
            {
                string shaderName = targetMat.shader != null ? targetMat.shader.name : string.Empty;
                bool isStandardUrpShader =
                    string.Equals(shaderName, TacticalShaderIds.UrpLitFallbackShaderName, StringComparison.Ordinal) ||
                    string.Equals(shaderName, TacticalShaderIds.UrpUnlitFallbackShaderName, StringComparison.Ordinal);

                if (isStandardUrpShader)
                {
                    block.SetColor(TacticalShaderIds.BaseColor, trimColor);
                    block.SetColor(TacticalShaderIds.EmissionColor, trimColor * 0.45f);
                }
            }

            renderer.SetPropertyBlock(block, resolvedSlot);
            return resolvedSlot;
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

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
            int updatedCount = 0;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer)
                {
                    continue;
                }

                // Skip 3D TextMeshPro nameplate mesh renderers so text retains its own font material.
                if (r.GetComponent("TMP_Text") != null)
                {
                    continue;
                }

                if (ApplyToRenderer(r, team, materialSlotIndex, propertyName, tintBaseColorIfUrpLit) >= 0)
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
