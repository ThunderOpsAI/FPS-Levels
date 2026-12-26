using System;
using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Models;

namespace FPS.Core.Combat
{
    /// <summary>
    /// Pure-C# aggregator that combines a base WeaponDefinition with selected attachment deltas
    /// (both catalog WeaponAttachmentMods and AttachmentPreviewOptions) into clamped ResolvedWeaponStats.
    /// </summary>
    public static class AttachmentStatAggregator
    {
        public const int MaxClipSize = 120;
        public const float MaxDelayBetweenShots = 2.0f;
        public const float MaxBulletSpreadAngle = 15.0f;
        public const float MaxReloadDurationSec = 6.0f;
        public const float MinDamage = 1.0f;
        public const float MaxDamageBody = 300.0f;
        public const float MaxDamageHead = 600.0f;
        public const float MinRecoilForce = 0.1f;
        public const float MaxRecoilForce = 15.0f;
        public const float MaxRangeMeters = 150.0f;
        public const float MinMoveSpeedMultiplier = 0.50f;
        public const float MaxMoveSpeedMultiplier = 1.50f;

        public static ResolvedWeaponStats ResolveEffectiveStats(
            WeaponDefinition baseWeapon,
            IReadOnlyDictionary<AttachmentMountSlot, string> selectedAttachmentIds,
            DefaultCatalogRegistry catalog)
        {
            if (baseWeapon == null)
            {
                throw new ArgumentNullException(nameof(baseWeapon));
            }

            if (selectedAttachmentIds == null || selectedAttachmentIds.Count == 0)
            {
                return WeaponStatResolver.Resolve(baseWeapon);
            }

            var options = new List<AttachmentPreviewOption>(selectedAttachmentIds.Count);
            foreach (KeyValuePair<AttachmentMountSlot, string> pair in selectedAttachmentIds)
            {
                if (string.IsNullOrEmpty(pair.Value))
                {
                    continue;
                }

                List<AttachmentPreviewOption> slotOptions = AttachmentPreviewCatalog.GetOptionsForSlot(
                    catalog,
                    baseWeapon.Id,
                    pair.Key);

                for (int i = 0; i < slotOptions.Count; i++)
                {
                    if (string.Equals(slotOptions[i].Id, pair.Value, StringComparison.Ordinal))
                    {
                        options.Add(slotOptions[i]);
                        break;
                    }
                }
            }

            return ResolveEffectiveStats(baseWeapon, options, catalog);
        }

        public static ResolvedWeaponStats ResolveEffectiveStats(
            WeaponDefinition baseWeapon,
            IEnumerable<AttachmentPreviewOption> selectedOptions,
            DefaultCatalogRegistry catalog = null)
        {
            if (baseWeapon == null)
            {
                throw new ArgumentNullException(nameof(baseWeapon));
            }

            float damageBody = baseWeapon.BaseDamageBody;
            float damageHead = baseWeapon.BaseDamageHead;
            int bulletsPerShot = baseWeapon.BulletsPerShot;
            float delayMult = 1f;
            float spreadDelta = 0f;
            float rangeDelta = 0f;
            int clipDelta = 0;
            float reloadSpeedMult = 1f;
            float recoilMult = 1f;
            float moveSpeedMult = baseWeapon.MoveSpeedMultiplier;
            float aimZoomDelta = 0f;
            float projectileSpeedMult = 1f;
            bool suppressRadar = false;
            bool useHeatVent = false;
            SignatureBehavior sigBehavior = SignatureBehavior.None;
            float sigParamA = 0f;
            float sigParamB = 0f;
            var equippedIds = new List<string>();

            float headshotRatio = baseWeapon.BaseDamageBody > 0.01f
                ? baseWeapon.BaseDamageHead / baseWeapon.BaseDamageBody
                : 1.5f;

            if (selectedOptions != null)
            {
                foreach (AttachmentPreviewOption opt in selectedOptions)
                {
                    if (opt.IsNoneOption || string.IsNullOrEmpty(opt.Id))
                    {
                        continue;
                    }

                    equippedIds.Add(opt.Id);
                    AttachmentStatDelta delta = opt.StatDelta;
                    if (delta.DelayMultiplier <= 0f)
                    {
                        delta = AttachmentStatDelta.Identity;
                    }

                    // Apply catalog overrides (e.g. slug conversion, signature behavior) when available.
                    if (opt.IsCatalogMod && catalog != null && catalog.TryGetMod(opt.Id, out WeaponAttachmentMod mod))
                    {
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
                            sigBehavior = mod.SignatureBehavior;
                            sigParamA = mod.SignatureParamA;
                            sigParamB = mod.SignatureParamB;
                        }
                    }

                    damageBody += delta.DamageDelta;
                    damageHead += delta.DamageDelta * headshotRatio;
                    delayMult *= delta.DelayMultiplier;
                    spreadDelta += delta.SpreadDelta;
                    rangeDelta += delta.RangeDeltaMeters;
                    clipDelta += delta.ClipSizeDelta;
                    reloadSpeedMult *= delta.ReloadSpeedMultiplier;
                    recoilMult *= delta.RecoilMultiplier;
                    moveSpeedMult *= delta.MoveSpeedMultiplier;
                    aimZoomDelta += delta.AimZoomDelta;
                    projectileSpeedMult *= delta.ProjectileSpeedMultiplier;
                    suppressRadar |= delta.SuppressRadarBlip;
                }
            }

            int resolvedClip = ClampInt(baseWeapon.ClipSize + clipDelta, WeaponStatResolver.MinClipSize, MaxClipSize);
            float resolvedDelay = Clamp(baseWeapon.DelayBetweenShots * delayMult, WeaponStatResolver.MinDelayBetweenShots, MaxDelayBetweenShots);
            float resolvedSpread = Clamp(baseWeapon.BulletSpreadAngle + spreadDelta, 0f, MaxBulletSpreadAngle);
            float resolvedReload = Clamp(
                baseWeapon.ReloadDurationSec / Math.Max(0.25f, reloadSpeedMult),
                WeaponStatResolver.MinReloadDurationSec,
                MaxReloadDurationSec);
            float resolvedZoom = Clamp(
                baseWeapon.AimZoomRatio + aimZoomDelta,
                WeaponStatResolver.MinAimZoomRatio,
                WeaponStatResolver.MaxAimZoomRatio);
            float resolvedDamageBody = Clamp(damageBody, MinDamage, MaxDamageBody);
            float resolvedDamageHead = Clamp(damageHead, resolvedDamageBody, MaxDamageHead);
            float resolvedRecoil = Clamp(baseWeapon.RecoilForce * recoilMult, MinRecoilForce, MaxRecoilForce);
            float resolvedProjSpeed = Math.Max(WeaponStatResolver.MinProjectileSpeed, baseWeapon.ProjectileSpeed * projectileSpeedMult);
            float resolvedMoveSpeed = Clamp(moveSpeedMult, MinMoveSpeedMultiplier, MaxMoveSpeedMultiplier);

            bool isSniperOrLauncher =
                baseWeapon.ShootType == WeaponShootType.Charge ||
                baseWeapon.SplashRadiusMeters > 0f;
            bool resolvedAutoFireAllowed = baseWeapon.AutoFireAllowed && !isSniperOrLauncher;
            float resolvedRange = resolvedAutoFireAllowed
                ? Clamp(baseWeapon.AutoFireMaxRangeMeters + rangeDelta, 0f, MaxRangeMeters)
                : 0f;

            return new ResolvedWeaponStats(
                weaponId: baseWeapon.Id,
                displayName: baseWeapon.DisplayName,
                slotType: baseWeapon.SlotType,
                shootType: baseWeapon.ShootType,
                damageBody: resolvedDamageBody,
                damageHead: resolvedDamageHead,
                delayBetweenShots: resolvedDelay,
                bulletSpreadAngle: resolvedSpread,
                bulletsPerShot: Math.Max(1, bulletsPerShot),
                clipSize: resolvedClip,
                reloadDurationSec: resolvedReload,
                aimZoomRatio: resolvedZoom,
                recoilForce: resolvedRecoil,
                autoFireMaxRangeMeters: resolvedRange,
                autoFireAllowed: resolvedAutoFireAllowed,
                projectileSpeed: resolvedProjSpeed,
                splashRadiusMeters: baseWeapon.SplashRadiusMeters,
                moveSpeedMultiplier: resolvedMoveSpeed,
                suppressRadarBlip: suppressRadar,
                useHeatVentOverload: useHeatVent,
                activeSignatureBehavior: sigBehavior,
                signatureParamA: sigParamA,
                signatureParamB: sigParamB,
                equippedModIds: equippedIds);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }
    }
}
