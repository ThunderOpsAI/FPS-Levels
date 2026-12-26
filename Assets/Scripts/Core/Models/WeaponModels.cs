using System;
using System.Collections.Generic;

namespace FPS.Core.Models
{
    /// <summary>
    /// Loadout slot for a weapon.
    /// </summary>
    public enum WeaponSlotType
    {
        Primary = 0,
        Sidearm = 1
    }

    /// <summary>
    /// Firing cadence mode for a weapon.
    /// </summary>
    public enum WeaponShootType
    {
        Automatic = 0,
        Manual = 1,
        Charge = 2
    }

    /// <summary>
    /// Gunsmith attachment slot categories.
    /// </summary>
    public enum ModSlotType
    {
        Optic = 0,
        Barrel = 1,
        Magazine = 2,
        Signature = 3,
        Underbarrel = 4,
        Stock = 5
    }

    /// <summary>
    /// Behavior-changing weapon perks (12 active signature mods across the 6 MVP guns).
    /// </summary>
    public enum SignatureBehavior
    {
        None = 0,
        CryoSlowOnStack = 1,
        RicochetOnce = 2,
        RampFireRate = 3,
        KillRefundAmmo = 4,
        SlugConversion = 5,
        BurnIncendiary = 6,
        ChainArcLightning = 7,
        ShieldPiercerEmp = 8,
        QuickDrawBurst = 9,
        TrackerPing = 10,
        StickyProximityMine = 11,
        VortexPull = 12
    }

    /// <summary>
    /// Immutable base specification for one of the 6 Vanguard Breach weapons.
    /// </summary>
    [Serializable]
    public sealed class WeaponDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public WeaponSlotType SlotType { get; }
        public WeaponShootType ShootType { get; }
        public float BaseDamageBody { get; }
        public float BaseDamageHead { get; }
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
        public IReadOnlyList<string> AvailableModIds { get; }

        public WeaponDefinition(
            string id,
            string displayName,
            WeaponSlotType slotType,
            WeaponShootType shootType,
            float baseDamageBody,
            float baseDamageHead,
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
            IReadOnlyList<string> availableModIds,
            float moveSpeedMultiplier = 1.0f)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            SlotType = slotType;
            ShootType = shootType;
            BaseDamageBody = baseDamageBody;
            BaseDamageHead = baseDamageHead;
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
            AvailableModIds = availableModIds ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// Immutable definition for a Gunsmith attachment mod across Optic, Barrel, Magazine, or Signature slots.
    /// </summary>
    [Serializable]
    public sealed class WeaponAttachmentMod
    {
        public string Id { get; }
        public string WeaponId { get; }
        public ModSlotType Slot { get; }
        public string DisplayName { get; }
        public int ScrapCost { get; }
        public string Description { get; }
        public float SpreadDelta { get; }
        public float DelayBetweenShotsMultiplier { get; }
        public float AimZoomDelta { get; }
        public int ClipSizeDelta { get; }
        public float ReloadSpeedMultiplier { get; }
        public float ProjectileSpeedMultiplier { get; }
        public float MoveSpeedMultiplier { get; }
        public bool SuppressRadarBlip { get; }
        public bool UseHeatVentOverload { get; }
        public int OverrideBulletsPerShot { get; }
        public float OverrideDamageBody { get; }
        public float OverrideDamageHead { get; }
        public SignatureBehavior SignatureBehavior { get; }
        public float SignatureParamA { get; }
        public float SignatureParamB { get; }

        public WeaponAttachmentMod(
            string id,
            string weaponId,
            ModSlotType slot,
            string displayName,
            int scrapCost,
            string description,
            float spreadDelta = 0f,
            float delayBetweenShotsMultiplier = 1.0f,
            float aimZoomDelta = 0f,
            int clipSizeDelta = 0,
            float reloadSpeedMultiplier = 1.0f,
            float projectileSpeedMultiplier = 1.0f,
            float moveSpeedMultiplier = 1.0f,
            bool suppressRadarBlip = false,
            bool useHeatVentOverload = false,
            int overrideBulletsPerShot = 0,
            float overrideDamageBody = 0f,
            float overrideDamageHead = 0f,
            SignatureBehavior signatureBehavior = SignatureBehavior.None,
            float signatureParamA = 0f,
            float signatureParamB = 0f)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            WeaponId = weaponId ?? string.Empty;
            Slot = slot;
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            ScrapCost = scrapCost;
            Description = description ?? string.Empty;
            SpreadDelta = spreadDelta;
            DelayBetweenShotsMultiplier = delayBetweenShotsMultiplier;
            AimZoomDelta = aimZoomDelta;
            ClipSizeDelta = clipSizeDelta;
            ReloadSpeedMultiplier = reloadSpeedMultiplier;
            ProjectileSpeedMultiplier = projectileSpeedMultiplier;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            SuppressRadarBlip = suppressRadarBlip;
            UseHeatVentOverload = useHeatVentOverload;
            OverrideBulletsPerShot = overrideBulletsPerShot;
            OverrideDamageBody = overrideDamageBody;
            OverrideDamageHead = overrideDamageHead;
            SignatureBehavior = signatureBehavior;
            SignatureParamA = signatureParamA;
            SignatureParamB = signatureParamB;
        }
    }

    /// <summary>
    /// Category for melee weapons, grenades, and tactical equipment.
    /// </summary>
    public enum EquipmentCategory
    {
        Melee = 0,
        Grenade = 1,
        Tactical = 2
    }

    /// <summary>
    /// Immutable specification for a melee weapon, grenade, or tactical equipment item.
    /// </summary>
    [Serializable]
    public sealed class EquipmentDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public EquipmentCategory Category { get; }
        public string PrefabPath { get; }
        public float Damage { get; }
        public float RangeOrRadiusMeters { get; }
        public float CooldownSec { get; }
        public float FuseOrDurationSec { get; }
        public int MaxCharges { get; }
        public string AbilityOverlapNote { get; }

        public EquipmentDefinition(
            string id,
            string displayName,
            EquipmentCategory category,
            string prefabPath,
            float damage,
            float rangeOrRadiusMeters,
            float cooldownSec,
            float fuseOrDurationSec,
            int maxCharges,
            string abilityOverlapNote = "")
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Category = category;
            PrefabPath = prefabPath ?? throw new ArgumentNullException(nameof(prefabPath));
            Damage = damage;
            RangeOrRadiusMeters = rangeOrRadiusMeters;
            CooldownSec = cooldownSec;
            FuseOrDurationSec = fuseOrDurationSec;
            MaxCharges = maxCharges;
            AbilityOverlapNote = abilityOverlapNote ?? string.Empty;
        }
    }
}
