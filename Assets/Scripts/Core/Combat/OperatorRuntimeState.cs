using System;
using FPS.Core.Models;

namespace FPS.Core.Combat
{
    /// <summary>
    /// Tracks an operator's runtime vitals, tactical cooldowns, spawn shield, and mechanical passive trait triggers
    /// across all 10 Vanguard Breach operators.
    /// </summary>
    public sealed class OperatorRuntimeState
    {
        // Core 4 Passives
        public const string PassiveAdrenalineSurge = "passive_adrenaline_surge";
        public const string PassiveGhostStep = "passive_ghost_step";
        public const string PassiveBlastPlating = "passive_blast_plating";
        public const string PassiveTriageLink = "passive_triage_link";

        // Expanded 6 Passives
        public const string PassiveBallisticFocus = "passive_ballistic_focus";
        public const string PassiveShrapnelSalvage = "passive_shrapnel_salvage";
        public const string PassiveSignalSpoof = "passive_signal_spoof";
        public const string PassiveThermalSink = "passive_thermal_sink";
        public const string PassiveScavengerRig = "passive_scavenger_rig";
        public const string PassiveFieldCommand = "passive_field_command";

        public const float AdrenalineHealAmount = 25.0f;
        public const float AdrenalineReloadBonus = 0.30f;
        public const float AdrenalineDurationSec = 4.0f;
        public const float BlastPlatingCooldownShaveSec = 0.5f;
        public const float TriageLinkRegenDelayReductionSec = 1.5f;
        public const float TriageLinkAllyReloadBonus = 0.15f;

        public const float BallisticFocusStabilizeDelaySec = 1.0f;
        public const float ShrapnelSalvageCooldownRefundFraction = 0.35f;
        public const float ThermalSinkFrostVentMultiplier = 1.40f;
        public const float ScavengerRigArmorRestore = 15.0f;
        public const float FieldCommandAssistCooldownShaveSec = 1.5f;
        public const float TacticalRallyCooldownRateBonus = 0.25f;

        public OperatorDefinition Definition { get; }
        public float CurrentHealth { get; private set; }
        public float CurrentArmor { get; private set; }
        public float MaxHealth => Definition.BaseMaxHealth;
        public float MaxArmor => Definition.BaseMaxArmor;
        public bool IsAlive { get; private set; }

        public float AbilityCooldownRemaining { get; private set; }
        public float AbilityActiveRemaining { get; private set; }
        public float ReloadSpeedBuffRemaining { get; private set; }
        public float ReloadSpeedBonus { get; private set; }
        public float SpawnShieldRemaining { get; private set; }
        public bool HasBrokenSpawnShield { get; private set; }
        public float TimeSinceLastDamage { get; private set; }

        // Mechanical passive runtime states
        public float ContinuousAdsDurationSec { get; private set; }
        public bool IsBallisticFocusLocked =>
            IsAlive &&
            HasPassive(PassiveBallisticFocus) &&
            ContinuousAdsDurationSec >= BallisticFocusStabilizeDelaySec;

        public int PendingHeadshotAmmoRefunds { get; private set; }
        public bool PendingStowedWeaponAutoReload { get; private set; }
        public float RallyCooldownAccelerationRemaining { get; private set; }

        public bool IsSpawnShieldActive =>
            IsAlive && !HasBrokenSpawnShield && SpawnShieldRemaining > 0f;

        public bool IsAbilityReady => IsAlive && AbilityCooldownRemaining <= 0f;

        public bool IsImmuneToCryoSlow => HasPassive(PassiveThermalSink);

        // Phase 1 Core Extensions: Passive Variants, Objective-Fed Ultimate Meter, & Temporary Overshield
        public const float MaxUltimateCharge = 100.0f;
        public OperatorPassiveVariant ActivePassiveVariant { get; set; }
        public float UltimateCharge { get; private set; }
        public float UltimateActiveRemaining { get; private set; }
        public bool IsUltimateReady => IsAlive && UltimateCharge >= MaxUltimateCharge && UltimateActiveRemaining <= 0f;

        public OperatorRuntimeState(
            OperatorDefinition definition,
            OperatorPassiveVariant passiveVariant = OperatorPassiveVariant.Standard)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            ActivePassiveVariant = passiveVariant;
            ResetForSpawn();
        }

        public bool HasPassive(string passiveId)
        {
            return string.Equals(Definition.PassiveId, passiveId, StringComparison.Ordinal);
        }

        public void ResetForSpawn(float spawnShieldDurationSec = DamageCalculator.DefaultSpawnShieldDurationSec)
        {
            CurrentHealth = Definition.BaseMaxHealth;
            CurrentArmor = Definition.BaseMaxArmor;
            IsAlive = true;
            AbilityActiveRemaining = 0f;
            ReloadSpeedBuffRemaining = 0f;
            ReloadSpeedBonus = 0f;
            SpawnShieldRemaining = Math.Max(0f, spawnShieldDurationSec);
            HasBrokenSpawnShield = SpawnShieldRemaining <= 0f;
            TimeSinceLastDamage = 0f;
            ContinuousAdsDurationSec = 0f;
            PendingHeadshotAmmoRefunds = 0;
            PendingStowedWeaponAutoReload = false;
            RallyCooldownAccelerationRemaining = 0f;
            UltimateActiveRemaining = 0f;
        }

        public void Tick(float deltaTimeSec, bool isAimingDownSights = false)
        {
            if (deltaTimeSec <= 0f)
            {
                return;
            }

            float cooldownTickRate = RallyCooldownAccelerationRemaining > 0f
                ? 1.0f + TacticalRallyCooldownRateBonus
                : 1.0f;

            if (AbilityCooldownRemaining > 0f)
            {
                AbilityCooldownRemaining = Math.Max(0f, AbilityCooldownRemaining - (deltaTimeSec * cooldownTickRate));
            }

            if (AbilityActiveRemaining > 0f)
            {
                AbilityActiveRemaining = Math.Max(0f, AbilityActiveRemaining - deltaTimeSec);
            }

            if (ReloadSpeedBuffRemaining > 0f)
            {
                ReloadSpeedBuffRemaining = Math.Max(0f, ReloadSpeedBuffRemaining - deltaTimeSec);
                if (ReloadSpeedBuffRemaining <= 0f)
                {
                    ReloadSpeedBonus = 0f;
                }
            }

            if (RallyCooldownAccelerationRemaining > 0f)
            {
                RallyCooldownAccelerationRemaining = Math.Max(0f, RallyCooldownAccelerationRemaining - deltaTimeSec);
            }

            if (UltimateActiveRemaining > 0f)
            {
                UltimateActiveRemaining = Math.Max(0f, UltimateActiveRemaining - deltaTimeSec);
            }

            if (SpawnShieldRemaining > 0f)
            {
                SpawnShieldRemaining = Math.Max(0f, SpawnShieldRemaining - deltaTimeSec);
            }

            if (IsAlive)
            {
                TimeSinceLastDamage += deltaTimeSec;
                ContinuousAdsDurationSec = isAimingDownSights ? ContinuousAdsDurationSec + deltaTimeSec : 0f;
            }
            else
            {
                ContinuousAdsDurationSec = 0f;
            }
        }

        public bool TryActivateTacticalAbility()
        {
            if (!IsAbilityReady)
            {
                return false;
            }

            BreakSpawnShield();
            AbilityActiveRemaining = Definition.TacticalAbility.DurationSeconds;
            AbilityCooldownRemaining = Definition.TacticalAbility.CooldownSeconds;

            if (ActivePassiveVariant == OperatorPassiveVariant.Alternate &&
                string.Equals(Definition.Id, "op_vanguard", StringComparison.Ordinal))
            {
                AddTemporaryOvershield(40.0f, MaxArmor + 40.0f);
            }

            return true;
        }

        public void AddUltimateCharge(float amount, float multiplier = 1.0f)
        {
            if (amount <= 0f || multiplier <= 0f)
            {
                return;
            }

            UltimateCharge = Math.Min(MaxUltimateCharge, UltimateCharge + (amount * multiplier));
        }

        public void AddUltimateChargeFromSource(UltimateChargeSource source, float multiplier = 1.0f)
        {
            AddUltimateCharge(OperatorKitCatalog.GetUltimateChargeAmount(source), multiplier);
        }

        public bool TryActivateUltimate()
        {
            if (!IsUltimateReady)
            {
                return false;
            }

            BreakSpawnShield();
            OperatorKitExtension kit = OperatorKitCatalog.GetForOperator(Definition.Id);
            UltimateCharge = 0f;
            UltimateActiveRemaining = kit.UltimateDurationSec;
            return true;
        }

        public void ApplyCooldownRebate(float seconds)
        {
            if (seconds <= 0f || AbilityCooldownRemaining <= 0f)
            {
                return;
            }

            AbilityCooldownRemaining = Math.Max(0f, AbilityCooldownRemaining - seconds);
        }

        public void AddTemporaryOvershield(float amount, float maxTotalArmorCap)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            float cap = Math.Max(MaxArmor, maxTotalArmorCap);
            CurrentArmor = Math.Min(cap, CurrentArmor + amount);
        }

        public void NotifyWeaponFired()
        {
            BreakSpawnShield();
        }

        public void BreakSpawnShield()
        {
            HasBrokenSpawnShield = true;
            SpawnShieldRemaining = 0f;
        }

        public void OnEliminationScored(bool wasHeadshot = false)
        {
            if (!IsAlive)
            {
                return;
            }

            if (HasPassive(PassiveAdrenalineSurge))
            {
                CurrentHealth = Math.Min(MaxHealth, CurrentHealth + AdrenalineHealAmount);
                ReloadSpeedBonus = AdrenalineReloadBonus;
                ReloadSpeedBuffRemaining = AdrenalineDurationSec;
            }

            if (wasHeadshot && HasPassive(PassiveBallisticFocus))
            {
                PendingHeadshotAmmoRefunds++;
            }
        }

        public int ConsumeHeadshotAmmoRefunds()
        {
            int count = PendingHeadshotAmmoRefunds;
            PendingHeadshotAmmoRefunds = 0;
            return count;
        }

        /// <summary>
        /// Breacher passive (Shrapnel Salvage): destroying an enemy deployable refunds 35% of tactical cooldown
        /// and triggers a 3.5m concussive knockback wave.
        /// </summary>
        public bool OnEnemyDeployableDestroyed()
        {
            if (!IsAlive || !HasPassive(PassiveShrapnelSalvage))
            {
                return false;
            }

            if (AbilityCooldownRemaining > 0f)
            {
                float refund = Definition.TacticalAbility.CooldownSeconds * ShrapnelSalvageCooldownRefundFraction;
                AbilityCooldownRemaining = Math.Max(0f, AbilityCooldownRemaining - refund);
            }

            return true;
        }

        /// <summary>
        /// Cyber Infiltrator passive (Signal Spoof): immune to enemy Sonar Scans and minimap pings while crouched or sprinting.
        /// </summary>
        public bool IsHiddenFromSonarAndRadar(bool isCrouched, bool isSprinting)
        {
            return IsAlive && HasPassive(PassiveSignalSpoof) && (isCrouched || isSprinting);
        }

        /// <summary>
        /// Arctic Operator passive (Thermal Sink): vents weapon overheat 40% faster while standing in frost zones.
        /// </summary>
        public float GetOverheatVentRateMultiplier(bool isInsideFrostZone)
        {
            return IsAlive && HasPassive(PassiveThermalSink) && isInsideFrostZone
                ? ThermalSinkFrostVentMultiplier
                : 1.0f;
        }

        /// <summary>
        /// Urban Mercenary passive (Scavenger Rig): crossing an eliminated enemy restores +15 Armor (clamped to MaxArmor)
        /// and queues an automatic reload of the stowed weapon.
        /// </summary>
        public bool OnEliminatedEnemyScavenged()
        {
            if (!IsAlive || !HasPassive(PassiveScavengerRig))
            {
                return false;
            }

            CurrentArmor = Math.Min(MaxArmor, CurrentArmor + ScavengerRigArmorRestore);
            PendingStowedWeaponAutoReload = true;
            return true;
        }

        public bool ConsumeStowedWeaponAutoReload()
        {
            bool pending = PendingStowedWeaponAutoReload;
            PendingStowedWeaponAutoReload = false;
            return pending;
        }

        /// <summary>
        /// Spec-Ops Commander passive (Field Command): every team assist shaves 1.5s off tactical cooldown.
        /// </summary>
        public void OnTeamAssistScored()
        {
            if (!IsAlive || !HasPassive(PassiveFieldCommand) || AbilityCooldownRemaining <= 0f)
            {
                return;
            }

            AbilityCooldownRemaining = Math.Max(0f, AbilityCooldownRemaining - FieldCommandAssistCooldownShaveSec);
        }

        /// <summary>
        /// Applies Spec-Ops Commander's Tactical Uplink Rally pulse to an allied operator.
        /// </summary>
        public void ApplyTacticalRallyBuff(float durationSec, float bonusArmor = 15.0f)
        {
            if (!IsAlive)
            {
                return;
            }

            if (bonusArmor > 0f)
            {
                CurrentArmor = Math.Min(MaxArmor + bonusArmor, CurrentArmor + bonusArmor);
            }

            if (durationSec > RallyCooldownAccelerationRemaining)
            {
                RallyCooldownAccelerationRemaining = durationSec;
            }
        }

        public void OnShieldBlockedDamage(float blockedAmount)
        {
            if (blockedAmount <= 0f)
            {
                return;
            }

            if (HasPassive(PassiveBlastPlating) && AbilityCooldownRemaining > 0f)
            {
                AbilityCooldownRemaining = Math.Max(0f, AbilityCooldownRemaining - BlastPlatingCooldownShaveSec);
            }
        }

        public void ApplyDamageResult(in DamageResult result)
        {
            if (result.WasBlockedBySpawnShield)
            {
                return;
            }

            CurrentArmor = result.RemainingArmor;
            CurrentHealth = result.RemainingHealth;

            if (result.TotalDamageDealt > 0f || result.EmpArmorDrained > 0f)
            {
                TimeSinceLastDamage = 0f;
            }

            if (result.ArmorDamageDealt > 0f)
            {
                OnShieldBlockedDamage(result.ArmorDamageDealt);
            }

            if (result.IsLethal)
            {
                IsAlive = false;
                AbilityActiveRemaining = 0f;
                ReloadSpeedBuffRemaining = 0f;
                ReloadSpeedBonus = 0f;
                SpawnShieldRemaining = 0f;
                ContinuousAdsDurationSec = 0f;
                RallyCooldownAccelerationRemaining = 0f;
                UltimateActiveRemaining = 0f;
            }
        }

        public float GetEffectiveRegenDelay(float baseRegenDelaySec)
        {
            if (HasPassive(PassiveTriageLink))
            {
                return Math.Max(0f, baseRegenDelaySec - TriageLinkRegenDelayReductionSec);
            }

            return Math.Max(0f, baseRegenDelaySec);
        }

        public bool CanStartPassiveRegen(float baseRegenDelaySec)
        {
            return IsAlive &&
                   CurrentHealth < MaxHealth &&
                   TimeSinceLastDamage >= GetEffectiveRegenDelay(baseRegenDelaySec);
        }

        public float GetEffectiveReloadSpeedMultiplier(bool nearAlliedPulse = false)
        {
            float bonus = ReloadSpeedBuffRemaining > 0f ? ReloadSpeedBonus : 0f;
            if (nearAlliedPulse)
            {
                bonus += TriageLinkAllyReloadBonus;
            }

            return 1.0f + bonus;
        }
    }
}
