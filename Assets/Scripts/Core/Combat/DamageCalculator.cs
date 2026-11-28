using System;
using FPS.Core.Models;

namespace FPS.Core.Combat
{
    /// <summary>
    /// Input parameters for deterministic damage calculation.
    /// </summary>
    public struct DamageInput
    {
        public float BaseBodyDamage;
        public float BaseHeadDamage;
        public bool IsHeadshot;
        public bool IsExplosive;
        public bool IsRicochetBounce;
        public int ConsecutiveHitsOnTarget;
        public SignatureBehavior SignatureBehavior;
        public float SignatureParamA;
        public float SignatureParamB;
        public float TargetCurrentHealth;
        public float TargetCurrentArmor;
        public float TargetExplosiveDamageMultiplier;
        public bool TargetSpawnShieldActive;
        public bool TargetSpawnShieldActionCancelled;
    }

    /// <summary>
    /// Deterministic output produced by <see cref="DamageCalculator"/>.
    /// </summary>
    public struct DamageResult
    {
        public bool WasBlockedBySpawnShield;
        public float EffectiveRawDamage;
        public float ArmorDamageDealt;
        public float HealthDamageDealt;
        public float TotalDamageDealt;
        public float RemainingArmor;
        public float RemainingHealth;
        public bool IsLethal;
        public float EmpArmorDrained;
        public bool TriggeredCryoSlow;
        public float CryoSlowFactor;
        public float CryoSlowDurationSec;
        public bool TriggeredRicochetBonus;
        public bool TriggeredBurn;
        public float BurnTotalDamage;
        public float BurnDurationSec;
        public bool TriggeredChainArc;
        public float ChainArcDamage;
        public float ChainArcRadiusMeters;
        public bool TriggeredTrackerPing;
        public float TrackerDurationSec;
    }

    /// <summary>
    /// Pure C# damage math covering body/headshots, Aegis explosive resistance, armor-before-HP absorption,
    /// 1.5s spawn shield immunity, EMP armor drain, Cryo slow stack triggers, and Ricochet 1.25x bank bonus.
    /// </summary>
    public static class DamageCalculator
    {
        public const float DefaultSpawnShieldDurationSec = 1.5f;
        public const float DefaultRicochetMultiplier = 1.25f;
        public const float DefaultCryoSlowFactor = 0.30f;
        public const float DefaultCryoDurationSec = 1.5f;
        public const int DefaultCryoHitThreshold = 4;

        /// <summary>
        /// Evaluates whether a combatant's 1.5s spawn shield is currently active.
        /// Firing or activating an ability immediately cancels spawn shield protection.
        /// </summary>
        public static bool IsSpawnShieldActive(
            float timeSinceSpawnSec,
            bool hasFiredOrUsedAbility,
            float spawnShieldDurationSec = DefaultSpawnShieldDurationSec)
        {
            if (hasFiredOrUsedAbility)
            {
                return false;
            }

            return timeSinceSpawnSec >= 0f && timeSinceSpawnSec < spawnShieldDurationSec;
        }

        public static DamageResult Calculate(in DamageInput input)
        {
            float initialHealth = Math.Max(0f, input.TargetCurrentHealth);
            float initialArmor = Math.Max(0f, input.TargetCurrentArmor);

            var result = new DamageResult
            {
                RemainingHealth = initialHealth,
                RemainingArmor = initialArmor
            };

            if (input.TargetSpawnShieldActive && !input.TargetSpawnShieldActionCancelled)
            {
                result.WasBlockedBySpawnShield = true;
                return result;
            }

            float rawDamage = input.IsHeadshot
                ? Math.Max(0f, input.BaseHeadDamage)
                : Math.Max(0f, input.BaseBodyDamage);

            if (input.SignatureBehavior == SignatureBehavior.RicochetOnce && input.IsRicochetBounce)
            {
                float ricochetMult = input.SignatureParamA > 0f ? input.SignatureParamA : DefaultRicochetMultiplier;
                rawDamage *= ricochetMult;
                result.TriggeredRicochetBonus = true;
            }

            if (input.IsExplosive)
            {
                float explosiveMult = input.TargetExplosiveDamageMultiplier > 0f
                    ? input.TargetExplosiveDamageMultiplier
                    : 1.0f;
                rawDamage *= explosiveMult;
            }

            result.EffectiveRawDamage = rawDamage;

            float armorAfterEmp = initialArmor;
            if (input.SignatureBehavior == SignatureBehavior.ShieldPiercerEmp && initialArmor > 0f)
            {
                float drainRatio = input.SignatureParamA > 0f ? Math.Min(1.0f, input.SignatureParamA) : 1.0f;
                float drained = initialArmor * drainRatio;
                armorAfterEmp = Math.Max(0f, initialArmor - drained);
                result.EmpArmorDrained = drained;
            }

            float armorDamage = Math.Min(armorAfterEmp, rawDamage);
            float remainingArmor = armorAfterEmp - armorDamage;
            float overflowToHealth = rawDamage - armorDamage;
            float healthDamage = Math.Min(initialHealth, overflowToHealth);
            float remainingHealth = initialHealth - healthDamage;

            result.ArmorDamageDealt = armorDamage;
            result.HealthDamageDealt = healthDamage;
            result.TotalDamageDealt = armorDamage + healthDamage;
            result.RemainingArmor = remainingArmor;
            result.RemainingHealth = remainingHealth;
            result.IsLethal = remainingHealth <= 0f;

            if (input.SignatureBehavior == SignatureBehavior.CryoSlowOnStack)
            {
                int threshold = input.SignatureParamA >= 1.0f
                    ? (int)Math.Round(input.SignatureParamA)
                    : DefaultCryoHitThreshold;
                if (threshold > 0 && input.ConsecutiveHitsOnTarget > 0 && input.ConsecutiveHitsOnTarget % threshold == 0)
                {
                    result.TriggeredCryoSlow = true;
                    result.CryoSlowFactor = DefaultCryoSlowFactor;
                    result.CryoSlowDurationSec = input.SignatureParamB > 0f ? input.SignatureParamB : DefaultCryoDurationSec;
                }
            }
            else if (input.SignatureBehavior == SignatureBehavior.BurnIncendiary)
            {
                result.TriggeredBurn = true;
                result.BurnTotalDamage = input.SignatureParamA > 0f ? input.SignatureParamA : 18.0f;
                result.BurnDurationSec = input.SignatureParamB > 0f ? input.SignatureParamB : 2.0f;
            }
            else if (input.SignatureBehavior == SignatureBehavior.ChainArcLightning)
            {
                result.TriggeredChainArc = true;
                result.ChainArcDamage = input.SignatureParamA > 0f ? input.SignatureParamA : 40.0f;
                result.ChainArcRadiusMeters = input.SignatureParamB > 0f ? input.SignatureParamB : 4.5f;
            }
            else if (input.SignatureBehavior == SignatureBehavior.TrackerPing)
            {
                result.TriggeredTrackerPing = true;
                result.TrackerDurationSec = input.SignatureParamA > 0f ? input.SignatureParamA : 4.0f;
            }

            return result;
        }
    }
}
