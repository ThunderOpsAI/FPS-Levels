using System;
using System.Collections.Generic;
using FPS.Core.Models;

namespace FPS.Core.Combat
{
    /// <summary>
    /// Per-weapon handling characteristics governing sprint-to-fire, slide accuracy, sway,
    /// swap speed, reload cancellation windows, and active rhythm reload sweet spots.
    /// </summary>
    public readonly struct WeaponHandlingProfile
    {
        public string WeaponId { get; }
        public float SprintToFireDelaySec { get; }
        public float SlideSpreadMultiplier { get; }
        public float AirSpreadMultiplier { get; }
        public float MoveSwayFactor { get; }
        public float SwapInDurationSec { get; }
        public float ReloadCancelCommitNormalized { get; }
        public float ActiveReloadSweetStart { get; }
        public float ActiveReloadSweetEnd { get; }

        public WeaponHandlingProfile(
            string weaponId,
            float sprintToFireDelaySec,
            float slideSpreadMultiplier,
            float airSpreadMultiplier,
            float moveSwayFactor,
            float swapInDurationSec,
            float reloadCancelCommitNormalized,
            float activeReloadSweetStart,
            float activeReloadSweetEnd)
        {
            WeaponId = weaponId ?? string.Empty;
            SprintToFireDelaySec = sprintToFireDelaySec;
            SlideSpreadMultiplier = slideSpreadMultiplier;
            AirSpreadMultiplier = airSpreadMultiplier;
            MoveSwayFactor = moveSwayFactor;
            SwapInDurationSec = swapInDurationSec;
            ReloadCancelCommitNormalized = reloadCancelCommitNormalized;
            ActiveReloadSweetStart = activeReloadSweetStart;
            ActiveReloadSweetEnd = activeReloadSweetEnd;
        }
    }

    public static class WeaponHandlingResolver
    {
        public static WeaponHandlingProfile Resolve(ResolvedWeaponStats stats)
        {
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            switch (stats.WeaponId)
            {
                case "wpn_vectork_smg":
                    return new WeaponHandlingProfile(stats.WeaponId, 0.11f, 0.85f, 1.25f, 0.75f, 0.30f, 0.72f, 0.50f, 0.68f);
                case "wpn_breacher12_shotgun":
                    return new WeaponHandlingProfile(stats.WeaponId, 0.14f, 0.90f, 1.20f, 0.90f, 0.42f, 0.65f, 0.45f, 0.65f);
                case "wpn_longbow_rail":
                    return new WeaponHandlingProfile(stats.WeaponId, 0.28f, 1.45f, 1.85f, 1.35f, 0.60f, 0.78f, 0.55f, 0.70f);
                case "wpn_magnum_sidearm":
                    return new WeaponHandlingProfile(stats.WeaponId, 0.08f, 0.80f, 1.15f, 0.65f, 0.20f, 0.68f, 0.48f, 0.66f);
                case "wpn_thumper_plasma":
                    return new WeaponHandlingProfile(stats.WeaponId, 0.24f, 1.15f, 1.35f, 1.15f, 0.55f, 0.75f, 0.52f, 0.68f);
                default: // AR-9 Pulse Rifle & future primaries
                    return new WeaponHandlingProfile(stats.WeaponId, 0.16f, 0.95f, 1.40f, 1.00f, 0.40f, 0.75f, 0.50f, 0.66f);
            }
        }

        public static float ComputeDynamicSpread(
            ResolvedWeaponStats stats,
            in WeaponHandlingProfile profile,
            bool isAimingDownSights,
            bool isSliding,
            bool isAirborne,
            bool isMoving)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));

            float spread = stats.BulletSpreadAngle;
            if (isAimingDownSights)
            {
                spread *= 0.45f;
            }

            if (isSliding)
            {
                spread *= profile.SlideSpreadMultiplier;
            }
            else if (isAirborne)
            {
                spread *= profile.AirSpreadMultiplier;
            }
            else if (isMoving && !isAimingDownSights)
            {
                spread *= 1.0f + (0.20f * profile.MoveSwayFactor);
            }

            return Math.Max(0f, spread);
        }
    }

    public enum ReloadAttemptOutcome
    {
        NotReloading = 0,
        TooEarlyPenalty = 1,
        RhythmPerfect = 2,
        TooLate = 3
    }

    /// <summary>
    /// Pure C# state machine tracking reload progress, reload cancellation windows,
    /// active rhythm reload sweet-spot bonuses, sprint-to-fire readiness, and Heat-Vent thermal cooling.
    /// </summary>
    public sealed class WeaponCadenceState
    {
        public const float RhythmBuffDurationSec = 2.5f;
        public const float RhythmSwapAndAdsBonus = 0.20f;
        public const float OverheatVentRatePerSec = 0.34f;
        public const float OverheatPenaltyLockSec = 1.6f;

        public bool IsReloading { get; private set; }
        public float ReloadElapsedSec { get; private set; }
        public float ReloadTotalSec { get; private set; }
        public bool RhythmAttemptUsed { get; private set; }
        public float RhythmBonusRemainingSec { get; private set; }

        public float SprintRecoveryRemainingSec { get; private set; }
        public float SwapEquipRemainingSec { get; private set; }

        public float HeatNormalized { get; private set; }
        public float OverheatLockRemainingSec { get; private set; }

        public float ReloadNormalized => ReloadTotalSec > 0f ? Math.Min(1f, ReloadElapsedSec / ReloadTotalSec) : 0f;
        public bool HasRhythmBonus => RhythmBonusRemainingSec > 0f;
        public bool IsOverheated => OverheatLockRemainingSec > 0f;
        public bool CanFireNow => !IsReloading && SprintRecoveryRemainingSec <= 0f && SwapEquipRemainingSec <= 0f && !IsOverheated;

        public void BeginReload(float reloadDurationSec)
        {
            IsReloading = true;
            ReloadElapsedSec = 0f;
            ReloadTotalSec = Math.Max(WeaponStatResolver.MinReloadDurationSec, reloadDurationSec);
            RhythmAttemptUsed = false;
        }

        public bool TryCancelReload(in WeaponHandlingProfile profile)
        {
            if (!IsReloading)
            {
                return false;
            }

            // Once past the commit threshold, the magazine is already seated — let reload finish cleanly.
            if (ReloadNormalized >= profile.ReloadCancelCommitNormalized)
            {
                return false;
            }

            IsReloading = false;
            ReloadElapsedSec = 0f;
            RhythmAttemptUsed = false;
            return true;
        }

        public ReloadAttemptOutcome TryTriggerRhythmReload(in WeaponHandlingProfile profile)
        {
            if (!IsReloading || RhythmAttemptUsed)
            {
                return ReloadAttemptOutcome.NotReloading;
            }

            RhythmAttemptUsed = true;
            float progress = ReloadNormalized;

            if (progress >= profile.ActiveReloadSweetStart && progress <= profile.ActiveReloadSweetEnd)
            {
                // Complete reload immediately with rhythm handling buff.
                IsReloading = false;
                ReloadElapsedSec = ReloadTotalSec;
                RhythmBonusRemainingSec = RhythmBuffDurationSec;
                return ReloadAttemptOutcome.RhythmPerfect;
            }

            if (progress < profile.ActiveReloadSweetStart)
            {
                // Jammed slightly: +20% remaining reload time.
                ReloadTotalSec *= 1.20f;
                return ReloadAttemptOutcome.TooEarlyPenalty;
            }

            return ReloadAttemptOutcome.TooLate;
        }

        public void NotifySprintEnded(in WeaponHandlingProfile profile)
        {
            float delay = HasRhythmBonus
                ? profile.SprintToFireDelaySec * (1.0f - RhythmSwapAndAdsBonus)
                : profile.SprintToFireDelaySec;
            if (delay > SprintRecoveryRemainingSec)
            {
                SprintRecoveryRemainingSec = delay;
            }
        }

        public void NotifyWeaponEquipped(in WeaponHandlingProfile profile)
        {
            IsReloading = false;
            ReloadElapsedSec = 0f;
            float swap = HasRhythmBonus
                ? profile.SwapInDurationSec * (1.0f - RhythmSwapAndAdsBonus)
                : profile.SwapInDurationSec;
            SwapEquipRemainingSec = Math.Max(0.05f, swap);
        }

        public bool AddHeatFromShot(float heatPerShotNormalized)
        {
            if (heatPerShotNormalized <= 0f) return false;
            HeatNormalized = Math.Min(1.0f, HeatNormalized + heatPerShotNormalized);
            if (HeatNormalized >= 1.0f)
            {
                OverheatLockRemainingSec = OverheatPenaltyLockSec;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Advances reload, sprint-to-fire, equip, rhythm buff, and heat-vent cooling timers.
        /// Returns true on the exact tick a reload completes.
        /// </summary>
        public bool Tick(float deltaTimeSec, float thermalVentRateMultiplier = 1.0f)
        {
            if (deltaTimeSec <= 0f)
            {
                return false;
            }

            bool completedReload = false;
            if (IsReloading)
            {
                ReloadElapsedSec += deltaTimeSec;
                if (ReloadElapsedSec >= ReloadTotalSec)
                {
                    IsReloading = false;
                    ReloadElapsedSec = ReloadTotalSec;
                    completedReload = true;
                }
            }

            if (SprintRecoveryRemainingSec > 0f)
            {
                SprintRecoveryRemainingSec = Math.Max(0f, SprintRecoveryRemainingSec - deltaTimeSec);
            }

            if (SwapEquipRemainingSec > 0f)
            {
                SwapEquipRemainingSec = Math.Max(0f, SwapEquipRemainingSec - deltaTimeSec);
            }

            if (RhythmBonusRemainingSec > 0f)
            {
                RhythmBonusRemainingSec = Math.Max(0f, RhythmBonusRemainingSec - deltaTimeSec);
            }

            if (OverheatLockRemainingSec > 0f)
            {
                OverheatLockRemainingSec = Math.Max(0f, OverheatLockRemainingSec - deltaTimeSec);
                if (OverheatLockRemainingSec <= 0f)
                {
                    HeatNormalized = 0f;
                }
            }
            else if (HeatNormalized > 0f)
            {
                float ventRate = OverheatVentRatePerSec * Math.Max(0.5f, thermalVentRateMultiplier);
                HeatNormalized = Math.Max(0f, HeatNormalized - (ventRate * deltaTimeSec));
            }

            return completedReload;
        }
    }

    public enum ModSynergyKind
    {
        None = 0,
        StealthReconSuppressor = 1,   // Suppressor + Phantom Ghost Step or Tracker Dart -> +1.5s mark duration
        ThermalOverventRhythm = 2,    // Heat-Vent Core + Kinetic Ramp -> 20% faster thermal cooling
        VampiricShieldOverflow = 3,   // Vampiric Siphon -> converts overflow kill siphon into +12 temporary shield
        PierceAndPullCombo = 4,       // EMP Shield-Piercer + Vortex Pull team follow-up -> bonus armor strip
        CryoShatterArc = 5            // Cryo-Lock slow + Chain-Arc lightning -> +1.5m arc radius
    }

    public readonly struct ModSynergyEvaluation
    {
        public ModSynergyKind Kind { get; }
        public float BonusShieldOnKill { get; }
        public float BonusThermalVentMultiplier { get; }
        public float BonusMarkDurationSec { get; }
        public float BonusChainArcRadiusMeters { get; }

        public ModSynergyEvaluation(
            ModSynergyKind kind,
            float bonusShieldOnKill = 0f,
            float bonusThermalVentMultiplier = 1.0f,
            float bonusMarkDurationSec = 0f,
            float bonusChainArcRadiusMeters = 0f)
        {
            Kind = kind;
            BonusShieldOnKill = bonusShieldOnKill;
            BonusThermalVentMultiplier = bonusThermalVentMultiplier;
            BonusMarkDurationSec = bonusMarkDurationSec;
            BonusChainArcRadiusMeters = bonusChainArcRadiusMeters;
        }

        public static ModSynergyEvaluation None => new ModSynergyEvaluation(ModSynergyKind.None);
    }

    public static class ModSynergyResolver
    {
        public static ModSynergyEvaluation Evaluate(ResolvedWeaponStats stats, string operatorId)
        {
            if (stats == null)
            {
                return ModSynergyEvaluation.None;
            }

            if (stats.ActiveSignatureBehavior == SignatureBehavior.KillRefundAmmo)
            {
                return new ModSynergyEvaluation(ModSynergyKind.VampiricShieldOverflow, bonusShieldOnKill: 12.0f);
            }

            if (stats.UseHeatVentOverload && stats.ActiveSignatureBehavior == SignatureBehavior.RampFireRate)
            {
                return new ModSynergyEvaluation(ModSynergyKind.ThermalOverventRhythm, bonusThermalVentMultiplier: 1.20f);
            }

            if (stats.SuppressRadarBlip &&
                (string.Equals(operatorId, "op_phantom", StringComparison.Ordinal) ||
                 stats.ActiveSignatureBehavior == SignatureBehavior.TrackerPing))
            {
                return new ModSynergyEvaluation(ModSynergyKind.StealthReconSuppressor, bonusMarkDurationSec: 1.5f);
            }

            if (stats.ActiveSignatureBehavior == SignatureBehavior.ChainArcLightning)
            {
                return new ModSynergyEvaluation(ModSynergyKind.CryoShatterArc, bonusChainArcRadiusMeters: 1.5f);
            }

            if (stats.ActiveSignatureBehavior == SignatureBehavior.ShieldPiercerEmp ||
                stats.ActiveSignatureBehavior == SignatureBehavior.VortexPull)
            {
                return new ModSynergyEvaluation(ModSynergyKind.PierceAndPullCombo);
            }

            return ModSynergyEvaluation.None;
        }
    }

    public enum MidMatchModSwapDenialReason
    {
        Allowed = 0,
        NotAtModStationOrSpawn = 1,
        InCombatRecently = 2,
        OnSwapCooldown = 3,
        InsufficientScrap = 4,
        ModNotUnlocked = 5,
        IncompatibleWeapon = 6
    }

    public readonly struct MidMatchModSwapResult
    {
        public bool IsAllowed { get; }
        public MidMatchModSwapDenialReason DenialReason { get; }
        public int ScrapCostCharged { get; }
        public float ChannelDurationSec { get; }
        public float CooldownAppliedSec { get; }

        public MidMatchModSwapResult(
            bool isAllowed,
            MidMatchModSwapDenialReason denialReason,
            int scrapCostCharged,
            float channelDurationSec,
            float cooldownAppliedSec)
        {
            IsAllowed = isAllowed;
            DenialReason = denialReason;
            ScrapCostCharged = scrapCostCharged;
            ChannelDurationSec = channelDurationSec;
            CooldownAppliedSec = cooldownAppliedSec;
        }
    }

    /// <summary>
    /// Enforces balanced mid-match Gunsmith mod swaps (requires Mod Station/spawn proximity,
    /// out-of-combat window, channel delay, and Scrap or cooldown gate).
    /// </summary>
    public static class MidMatchModSwapRules
    {
        public const int StandardSlotSwapScrapCost = 15;
        public const int SignatureSlotSwapScrapCost = 30;
        public const float DefaultChannelDurationSec = 1.8f;
        public const float DefaultSwapCooldownSec = 25.0f;
        public const float MinOutOfCombatSec = 3.0f;

        public static MidMatchModSwapResult ValidateSwap(
            WeaponDefinition targetWeapon,
            WeaponAttachmentMod newMod,
            bool isAtModStationOrSpawn,
            float secondsSinceLastCombat,
            float remainingSwapCooldownSec,
            int availableMatchScrap,
            bool isModUnlocked,
            bool freeInterRoundWindow = false)
        {
            if (targetWeapon == null || newMod == null)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.IncompatibleWeapon, 0, 0f, 0f);
            }

            if (!string.IsNullOrEmpty(newMod.WeaponId) &&
                !string.Equals(newMod.WeaponId, targetWeapon.Id, StringComparison.Ordinal))
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.IncompatibleWeapon, 0, 0f, 0f);
            }

            if (!isModUnlocked)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.ModNotUnlocked, 0, 0f, 0f);
            }

            if (freeInterRoundWindow)
            {
                return new MidMatchModSwapResult(true, MidMatchModSwapDenialReason.Allowed, 0, 0.5f, 0f);
            }

            if (!isAtModStationOrSpawn)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.NotAtModStationOrSpawn, 0, 0f, 0f);
            }

            if (secondsSinceLastCombat < MinOutOfCombatSec)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.InCombatRecently, 0, 0f, 0f);
            }

            if (remainingSwapCooldownSec > 0f)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.OnSwapCooldown, 0, 0f, 0f);
            }

            int cost = newMod.Slot == ModSlotType.Signature
                ? SignatureSlotSwapScrapCost
                : StandardSlotSwapScrapCost;

            if (availableMatchScrap < cost)
            {
                return new MidMatchModSwapResult(false, MidMatchModSwapDenialReason.InsufficientScrap, cost, 0f, 0f);
            }

            return new MidMatchModSwapResult(
                isAllowed: true,
                denialReason: MidMatchModSwapDenialReason.Allowed,
                scrapCostCharged: cost,
                channelDurationSec: DefaultChannelDurationSec,
                cooldownAppliedSec: DefaultSwapCooldownSec);
        }
    }
}
