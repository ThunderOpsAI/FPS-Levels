using System;

namespace FPS.Core.Match
{
    /// <summary>
    /// Per-weapon bot engagement falloff parameters covering up to 75 m (MAPS_SPEC B12).
    /// Pure C# so curves are deterministically unit-testable in FPS.Tests.Core.Editor.
    /// </summary>
    public readonly struct BotWeaponFalloffProfile
    {
        public float EffectiveRangeMeters { get; }
        public float MaxFalloffRangeMeters { get; }
        public float BaseBotShotDamage { get; }
        public float MinDamageMultiplier { get; }
        public float BaseAccuracy { get; }
        public float FarAccuracy { get; }

        public BotWeaponFalloffProfile(
            float effectiveRangeMeters,
            float maxFalloffRangeMeters,
            float baseBotShotDamage,
            float minDamageMultiplier,
            float baseAccuracy,
            float farAccuracy)
        {
            EffectiveRangeMeters = effectiveRangeMeters;
            MaxFalloffRangeMeters = maxFalloffRangeMeters;
            BaseBotShotDamage = baseBotShotDamage;
            MinDamageMultiplier = minDamageMultiplier;
            BaseAccuracy = baseAccuracy;
            FarAccuracy = farAccuracy;
        }
    }

    /// <summary>
    /// Evaluates bot weapon accuracy and damage falloff across distances up to <see cref="MaxEngagementRangeMeters"/> (75 m).
    /// </summary>
    public static class BotWeaponFalloff
    {
        public const float MaxEngagementRangeMeters = 75.0f;

        private static readonly BotWeaponFalloffProfile DefaultProfile = new BotWeaponFalloffProfile(
            effectiveRangeMeters: 30f,
            maxFalloffRangeMeters: MaxEngagementRangeMeters,
            baseBotShotDamage: 10f,
            minDamageMultiplier: 0.45f,
            baseAccuracy: 0.48f,
            farAccuracy: 0.10f);

        public static BotWeaponFalloffProfile GetProfile(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return DefaultProfile;
            }

            switch (weaponId)
            {
                case "wpn_breacher12_shotgun":
                    return new BotWeaponFalloffProfile(8f, 30f, 14f, 0.15f, 0.56f, 0.02f);
                case "wpn_vectork_smg":
                    return new BotWeaponFalloffProfile(18f, 55f, 8f, 0.30f, 0.48f, 0.05f);
                case "wpn_spectre_pdw":
                    return new BotWeaponFalloffProfile(16f, 50f, 7.5f, 0.28f, 0.50f, 0.04f);
                case "wpn_magnum_sidearm":
                    return new BotWeaponFalloffProfile(22f, 60f, 12f, 0.40f, 0.52f, 0.08f);
                case "wpn_ar9_pulse":
                    return new BotWeaponFalloffProfile(35f, MaxEngagementRangeMeters, 10f, 0.50f, 0.50f, 0.12f);
                case "wpn_valkyrie_lmg":
                    return new BotWeaponFalloffProfile(36f, MaxEngagementRangeMeters, 9.5f, 0.48f, 0.44f, 0.11f);
                case "wpn_anvil_battle_rifle":
                    return new BotWeaponFalloffProfile(48f, MaxEngagementRangeMeters, 14f, 0.65f, 0.56f, 0.20f);
                case "wpn_thumper_plasma":
                    return new BotWeaponFalloffProfile(25f, 65f, 18f, 0.55f, 0.45f, 0.10f);
                case "wpn_longbow_rail":
                    return new BotWeaponFalloffProfile(60f, MaxEngagementRangeMeters, 24f, 0.85f, 0.62f, 0.30f);
                default:
                    return DefaultProfile;
            }
        }

        public static float EvaluateDamageMultiplier(string weaponId, float distanceMeters)
        {
            if (distanceMeters > MaxEngagementRangeMeters)
            {
                return 0f;
            }

            BotWeaponFalloffProfile p = GetProfile(weaponId);
            if (distanceMeters <= p.EffectiveRangeMeters)
            {
                return 1.0f;
            }

            float span = Math.Max(1f, p.MaxFalloffRangeMeters - p.EffectiveRangeMeters);
            float t = Clamp01((distanceMeters - p.EffectiveRangeMeters) / span);
            return p.MinDamageMultiplier + ((1.0f - p.MinDamageMultiplier) * (1.0f - t));
        }

        public static float EvaluateDamage(string weaponId, float distanceMeters)
        {
            BotWeaponFalloffProfile p = GetProfile(weaponId);
            return p.BaseBotShotDamage * EvaluateDamageMultiplier(weaponId, distanceMeters);
        }

        public static float EvaluateAccuracy(string weaponId, float distanceMeters)
        {
            if (distanceMeters > MaxEngagementRangeMeters)
            {
                return 0f;
            }

            BotWeaponFalloffProfile p = GetProfile(weaponId);
            if (distanceMeters <= p.EffectiveRangeMeters)
            {
                return p.BaseAccuracy;
            }

            float span = Math.Max(1f, p.MaxFalloffRangeMeters - p.EffectiveRangeMeters);
            float t = Clamp01((distanceMeters - p.EffectiveRangeMeters) / span);
            return p.FarAccuracy + ((p.BaseAccuracy - p.FarAccuracy) * (1.0f - t));
        }

        private static float Clamp01(float value)
        {
            if (value <= 0f) return 0f;
            return value >= 1f ? 1f : value;
        }
    }
}
