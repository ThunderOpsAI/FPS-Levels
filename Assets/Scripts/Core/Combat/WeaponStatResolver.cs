using System;
using System.Collections.Generic;
using FPS.Core.Models;

namespace FPS.Core.Combat
{
    /// <summary>
    /// Immutable resolved weapon configuration after applying up to 4 Gunsmith attachment mods.
    /// </summary>
    public sealed class ResolvedWeaponStats
    {
        public string WeaponId { get; }
        public string DisplayName { get; }
        public WeaponSlotType SlotType { get; }
        public WeaponShootType ShootType { get; }
        public float DamageBody { get; }
        public float DamageHead { get; }
        public float DelayBetweenShots { get; }
        public float BulletSpreadAngle { get; }
        public int BulletsPerShot { get; }
        public int ClipSize { get; }
        public float ReloadDurationSec { get; }
        public float AimZoomRatio { get; }
        public float RecoilForce { get; }
        public float AutoFireMaxRangeMeters { get; }
        public bool AutoFireAllowed { get; }
        public float ProjectileSpeed { get; }
        public float SplashRadiusMeters { get; }
        public float MoveSpeedMultiplier { get; }
        public bool SuppressRadarBlip { get; }
        public bool UseHeatVentOverload { get; }
        public SignatureBehavior ActiveSignatureBehavior { get; }
        public float SignatureParamA { get; }
        public float SignatureParamB { get; }
        public IReadOnlyList<string> EquippedModIds { get; }

        public ResolvedWeaponStats(
            string weaponId,
            string displayName,
            WeaponSlotType slotType,
            WeaponShootType shootType,
            float damageBody,
            float damageHead,
            float delayBetweenShots,
            float bulletSpreadAngle,
            int bulletsPerShot,
            int clipSize,
            float reloadDurationSec,
            float aimZoomRatio,
            float recoilForce,
            float autoFireMaxRangeMeters,
            bool autoFireAllowed,
            float projectileSpeed,
            float splashRadiusMeters,
            float moveSpeedMultiplier,
            bool suppressRadarBlip,
            bool useHeatVentOverload,
            SignatureBehavior activeSignatureBehavior,
            float signatureParamA,
            float signatureParamB,
            IReadOnlyList<string> equippedModIds)
        {
            WeaponId = weaponId;
            DisplayName = displayName;
            SlotType = slotType;
            ShootType = shootType;
            DamageBody = damageBody;
            DamageHead = damageHead;
            DelayBetweenShots = delayBetweenShots;
            BulletSpreadAngle = bulletSpreadAngle;
            BulletsPerShot = bulletsPerShot;
            ClipSize = clipSize;
            ReloadDurationSec = reloadDurationSec;
            AimZoomRatio = aimZoomRatio;
            RecoilForce = recoilForce;
            AutoFireMaxRangeMeters = autoFireMaxRangeMeters;
            AutoFireAllowed = autoFireAllowed;
            ProjectileSpeed = projectileSpeed;
            SplashRadiusMeters = splashRadiusMeters;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            SuppressRadarBlip = suppressRadarBlip;
            UseHeatVentOverload = useHeatVentOverload;
            ActiveSignatureBehavior = activeSignatureBehavior;
            SignatureParamA = signatureParamA;
            SignatureParamB = signatureParamB;
            EquippedModIds = equippedModIds;
        }
    }

    /// <summary>
    /// Deterministically resolves a base <see cref="WeaponDefinition"/> and up to 4 equipped
    /// <see cref="WeaponAttachmentMod"/> instances into safe <see cref="ResolvedWeaponStats"/>.
    /// </summary>
    public static class WeaponStatResolver
    {
        public const int MinClipSize = 1;
        public const float MinDelayBetweenShots = 0.03f;
        public const float MinReloadDurationSec = 0.15f;
        public const float MinAimZoomRatio = 0.20f;
        public const float MaxAimZoomRatio = 1.00f;
        public const float MinProjectileSpeed = 5.0f;

        public static ResolvedWeaponStats Resolve(
            WeaponDefinition baseWeapon,
            IEnumerable<WeaponAttachmentMod> equippedMods = null)
        {
            if (baseWeapon == null)
            {
                throw new ArgumentNullException(nameof(baseWeapon));
            }

            float damageBody = baseWeapon.BaseDamageBody;
            float damageHead = baseWeapon.BaseDamageHead;
            int bulletsPerShot = baseWeapon.BulletsPerShot;
            int clipDelta = 0;
            float spreadDelta = 0f;
            float delayMult = 1.0f;
            float aimZoomDelta = 0f;
            float reloadSpeedMult = 1.0f;
            float projectileSpeedMult = 1.0f;
            float moveSpeedMult = baseWeapon.MoveSpeedMultiplier;
            bool suppressRadar = false;
            bool useHeatVent = false;
            SignatureBehavior signatureBehavior = SignatureBehavior.None;
            float sigParamA = 0f;
            float sigParamB = 0f;

            var seenSlots = new HashSet<ModSlotType>();
            var modIds = new List<string>();

            if (equippedMods != null)
            {
                foreach (WeaponAttachmentMod mod in equippedMods)
                {
                    if (mod == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(mod.WeaponId) &&
                        !string.Equals(mod.WeaponId, baseWeapon.Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException(
                            $"Mod '{mod.Id}' belongs to weapon '{mod.WeaponId}' and cannot be equipped on '{baseWeapon.Id}'.",
                            nameof(equippedMods));
                    }

                    if (!seenSlots.Add(mod.Slot))
                    {
                        throw new ArgumentException(
                            $"Duplicate attachment mod for slot '{mod.Slot}' on weapon '{baseWeapon.Id}'.",
                            nameof(equippedMods));
                    }

                    modIds.Add(mod.Id);
                    spreadDelta += mod.SpreadDelta;
                    delayMult *= mod.DelayBetweenShotsMultiplier > 0f ? mod.DelayBetweenShotsMultiplier : 1.0f;
                    aimZoomDelta += mod.AimZoomDelta;
                    clipDelta += mod.ClipSizeDelta;
                    reloadSpeedMult *= mod.ReloadSpeedMultiplier > 0f ? mod.ReloadSpeedMultiplier : 1.0f;
                    projectileSpeedMult *= mod.ProjectileSpeedMultiplier > 0f ? mod.ProjectileSpeedMultiplier : 1.0f;
                    moveSpeedMult *= mod.MoveSpeedMultiplier > 0f ? mod.MoveSpeedMultiplier : 1.0f;
                    suppressRadar |= mod.SuppressRadarBlip;
                    useHeatVent |= mod.UseHeatVentOverload;

                    if (mod.OverrideBulletsPerShot > 0)
                    {
                        bulletsPerShot = mod.OverrideBulletsPerShot;
                    }

                    if (mod.OverrideDamageBody > 0f)
                    {
                        damageBody = mod.OverrideDamageBody;
                    }

                    if (mod.OverrideDamageHead > 0f)
                    {
                        damageHead = mod.OverrideDamageHead;
                    }

                    if (mod.Slot == ModSlotType.Signature)
                    {
                        signatureBehavior = mod.SignatureBehavior;
                        sigParamA = mod.SignatureParamA;
                        sigParamB = mod.SignatureParamB;
                    }
                }
            }

            int resolvedClipSize = Math.Max(MinClipSize, baseWeapon.ClipSize + clipDelta);
            float resolvedDelay = Math.Max(MinDelayBetweenShots, baseWeapon.DelayBetweenShots * delayMult);
            float resolvedSpread = Math.Max(0f, baseWeapon.BulletSpreadAngle + spreadDelta);
            int resolvedBullets = Math.Max(1, bulletsPerShot);
            float resolvedReload = Math.Max(MinReloadDurationSec, baseWeapon.ReloadDurationSec / Math.Max(0.25f, reloadSpeedMult));
            float resolvedZoom = Clamp(baseWeapon.AimZoomRatio + aimZoomDelta, MinAimZoomRatio, MaxAimZoomRatio);
            float resolvedProjSpeed = Math.Max(MinProjectileSpeed, baseWeapon.ProjectileSpeed * projectileSpeedMult);
            float resolvedMoveSpeed = Clamp(moveSpeedMult, 0.50f, 1.50f);

            // Kill Criteria #2: Sniper (Charge) and Launcher (SplashRadius > 0) must NEVER auto-fire.
            bool isSniperOrLauncher =
                baseWeapon.ShootType == WeaponShootType.Charge ||
                baseWeapon.SplashRadiusMeters > 0f;
            bool resolvedAutoFireAllowed = baseWeapon.AutoFireAllowed && !isSniperOrLauncher;
            float resolvedAutoFireRange = resolvedAutoFireAllowed
                ? Math.Max(0f, baseWeapon.AutoFireMaxRangeMeters)
                : 0f;

            return new ResolvedWeaponStats(
                weaponId: baseWeapon.Id,
                displayName: baseWeapon.DisplayName,
                slotType: baseWeapon.SlotType,
                shootType: baseWeapon.ShootType,
                damageBody: damageBody,
                damageHead: damageHead,
                delayBetweenShots: resolvedDelay,
                bulletSpreadAngle: resolvedSpread,
                bulletsPerShot: resolvedBullets,
                clipSize: resolvedClipSize,
                reloadDurationSec: resolvedReload,
                aimZoomRatio: resolvedZoom,
                recoilForce: baseWeapon.RecoilForce,
                autoFireMaxRangeMeters: resolvedAutoFireRange,
                autoFireAllowed: resolvedAutoFireAllowed,
                projectileSpeed: resolvedProjSpeed,
                splashRadiusMeters: baseWeapon.SplashRadiusMeters,
                moveSpeedMultiplier: resolvedMoveSpeed,
                suppressRadarBlip: suppressRadar,
                useHeatVentOverload: useHeatVent,
                activeSignatureBehavior: signatureBehavior,
                signatureParamA: sigParamA,
                signatureParamB: sigParamB,
                equippedModIds: modIds);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
