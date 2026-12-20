using System;

namespace FPS.Core.Models
{
    /// <summary>
    /// Categorizes the mechanical effect type of an operator's tactical ability.
    /// Every operator ability alters combat mechanics rather than granting flat stat inflation.
    /// </summary>
    public enum TacticalEffectType
    {
        DirectionalDash = 0,
        SonarScan = 1,
        DeployBarricade = 2,
        HealingBeacon = 3,
        HoloDecoy = 4,
        BreachCharge = 5,
        EmpDisruptor = 6,
        CryoField = 7,
        SmokeScreen = 8,
        TacticalRally = 9
    }

    public enum TraversalGadgetType
    {
        None = 0,
        Jetpack = 1,
        GrapplingHook = 2,
        JumpPad = 3,
        PhaseBlink = 4
    }

    public static class TraversalGadgetEnvelope
    {
        public const float JetpackMaxVerticalLiftMeters = 4.2f;
        public const float JumpPadVerticalLiftMeters = 9.0f;
        public const float GrappleMaxRangeMeters = 22.0f;
        public const float PhaseBlinkDistanceMeters = 9.0f;

        public static string GetBadgeLabel(TraversalGadgetType gadget)
        {
            switch (gadget)
            {
                case TraversalGadgetType.Jetpack: return "JETPACK — 4.2M BURST";
                case TraversalGadgetType.GrapplingHook: return "GRAPPLING HOOK — 22M TETHER";
                case TraversalGadgetType.JumpPad: return "JUMP PAD — 9M LAUNCH";
                case TraversalGadgetType.PhaseBlink: return "PHASE BLINK — 9M WARP";
                default: return "NO SIGNATURE GADGET";
            }
        }
    }

    /// <summary>
    /// Immutable definition of an operator's active tactical ability.
    /// </summary>
    [Serializable]
    public sealed class OperatorTacticalAbility
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public float CooldownSeconds { get; }
        public float DurationSeconds { get; }
        public TacticalEffectType EffectType { get; }
        public float PowerValue { get; }
        public float RadiusMeters { get; }

        public OperatorTacticalAbility(
            string id,
            string displayName,
            float cooldownSeconds,
            float durationSeconds,
            TacticalEffectType effectType,
            float powerValue,
            float radiusMeters,
            string description = "")
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Description = description ?? string.Empty;
            CooldownSeconds = cooldownSeconds;
            DurationSeconds = durationSeconds;
            EffectType = effectType;
            PowerValue = powerValue;
            RadiusMeters = radiusMeters;
        }
    }

    /// <summary>
    /// Immutable data-driven definition for one of the playable Vanguard Breach operators.
    /// Loaded from Assets/StreamingAssets/Catalogs/operators.json into FPS.Core.Catalog.OperatorRegistry.
    /// </summary>
    [Serializable]
    public sealed class OperatorDefinition
    {
        public const int DefaultTeamColorTrimMaterialSlot = 1;
        public const string DefaultTeamColorTrimPropertyName = "_TeamAccent";

        public string Id { get; }
        public string DisplayName { get; }
        public string Role { get; }
        public int UnlockLevel { get; }
        public float BaseMaxHealth { get; }
        public float BaseMaxArmor { get; }
        public float MoveSpeedMultiplier { get; }
        public float ExplosiveDamageMultiplier { get; }
        public string PassiveId { get; }
        public string PassiveName { get; }
        public string PassiveDescription { get; }
        public OperatorTacticalAbility TacticalAbility { get; }
        public string PortraitPath { get; }
        public string ModelPrefabPath { get; }
        public int TeamColorTrimMaterialSlot { get; }
        public string TeamColorTrimPropertyName { get; }
        public string AccentColorHex { get; }
        public bool IsDefaultEnemyFactionLook { get; }
        public bool IsStoryCharacter { get; }

        public OperatorDefinition(
            string id,
            string displayName,
            string role,
            int unlockLevel,
            float baseMaxHealth,
            float baseMaxArmor,
            float moveSpeedMultiplier,
            float explosiveDamageMultiplier,
            string passiveId,
            string passiveName,
            string passiveDescription,
            OperatorTacticalAbility tacticalAbility,
            string accentColorHex,
            string portraitPath = "",
            string modelPrefabPath = "",
            int teamColorTrimMaterialSlot = DefaultTeamColorTrimMaterialSlot,
            string teamColorTrimPropertyName = DefaultTeamColorTrimPropertyName,
            bool isDefaultEnemyFactionLook = false,
            bool isStoryCharacter = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Role = role ?? throw new ArgumentNullException(nameof(role));
            UnlockLevel = unlockLevel;
            BaseMaxHealth = baseMaxHealth;
            BaseMaxArmor = baseMaxArmor;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            ExplosiveDamageMultiplier = explosiveDamageMultiplier;
            PassiveId = passiveId ?? throw new ArgumentNullException(nameof(passiveId));
            PassiveName = passiveName ?? throw new ArgumentNullException(nameof(passiveName));
            PassiveDescription = passiveDescription ?? throw new ArgumentNullException(nameof(passiveDescription));
            TacticalAbility = tacticalAbility ?? throw new ArgumentNullException(nameof(tacticalAbility));
            AccentColorHex = string.IsNullOrEmpty(accentColorHex) ? "#FFFFFF" : accentColorHex;
            PortraitPath = portraitPath ?? string.Empty;
            ModelPrefabPath = modelPrefabPath ?? string.Empty;
            TeamColorTrimMaterialSlot = teamColorTrimMaterialSlot < 0 ? 0 : teamColorTrimMaterialSlot;
            TeamColorTrimPropertyName = string.IsNullOrEmpty(teamColorTrimPropertyName)
                ? DefaultTeamColorTrimPropertyName
                : teamColorTrimPropertyName;
            IsDefaultEnemyFactionLook = isDefaultEnemyFactionLook;
            IsStoryCharacter = isStoryCharacter;
        }
    }
}
