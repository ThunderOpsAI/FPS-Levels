using System;
using System.Collections.Generic;
using FPS.Core.Catalog;

namespace FPS.Core.Models
{
    /// <summary>
    /// Preview/loadout attachment categories covering both existing ModSlotType slots
    /// and upcoming modular weapon attachment mounts (Grip, Stock).
    /// </summary>
    public enum AttachmentMountSlot
    {
        Optic = 0,
        Barrel = 1,
        Grip = 2,
        Magazine = 3,
        Stock = 4,
        Signature = 5
    }

    /// <summary>
    /// Pure-C# trade-off stat modifiers carried by a weapon attachment.
    /// Multiplicative fields default to 1.0f (neutral); additive fields default to 0.
    /// </summary>
    public readonly struct AttachmentStatDelta
    {
        public float DamageDelta { get; }
        public float DelayMultiplier { get; }
        public float SpreadDelta { get; }
        public float RangeDeltaMeters { get; }
        public int ClipSizeDelta { get; }
        public float ReloadSpeedMultiplier { get; }
        public float RecoilMultiplier { get; }
        public float MoveSpeedMultiplier { get; }
        public float AimZoomDelta { get; }
        public float ProjectileSpeedMultiplier { get; }
        public bool SuppressRadarBlip { get; }

        public static AttachmentStatDelta Identity => new AttachmentStatDelta(
            damageDelta: 0f,
            delayMultiplier: 1f,
            spreadDelta: 0f,
            rangeDeltaMeters: 0f,
            clipSizeDelta: 0,
            reloadSpeedMultiplier: 1f,
            recoilMultiplier: 1f,
            moveSpeedMultiplier: 1f,
            aimZoomDelta: 0f,
            projectileSpeedMultiplier: 1f,
            suppressRadarBlip: false);

        public AttachmentStatDelta(
            float damageDelta = 0f,
            float delayMultiplier = 1f,
            float spreadDelta = 0f,
            float rangeDeltaMeters = 0f,
            int clipSizeDelta = 0,
            float reloadSpeedMultiplier = 1f,
            float recoilMultiplier = 1f,
            float moveSpeedMultiplier = 1f,
            float aimZoomDelta = 0f,
            float projectileSpeedMultiplier = 1f,
            bool suppressRadarBlip = false)
        {
            DamageDelta = damageDelta;
            DelayMultiplier = delayMultiplier > 0f ? delayMultiplier : 1f;
            SpreadDelta = spreadDelta;
            RangeDeltaMeters = rangeDeltaMeters;
            ClipSizeDelta = clipSizeDelta;
            ReloadSpeedMultiplier = reloadSpeedMultiplier > 0f ? reloadSpeedMultiplier : 1f;
            RecoilMultiplier = recoilMultiplier > 0f ? recoilMultiplier : 1f;
            MoveSpeedMultiplier = moveSpeedMultiplier > 0f ? moveSpeedMultiplier : 1f;
            AimZoomDelta = aimZoomDelta;
            ProjectileSpeedMultiplier = projectileSpeedMultiplier > 0f ? projectileSpeedMultiplier : 1f;
            SuppressRadarBlip = suppressRadarBlip;
        }

        public static AttachmentStatDelta FromCatalogMod(WeaponAttachmentMod mod)
        {
            if (mod == null)
            {
                return Identity;
            }

            float rangeDelta = 0f;
            float recoilMult = 1f;
            float moveMult = mod.MoveSpeedMultiplier > 0f ? mod.MoveSpeedMultiplier : 1f;
            float reloadMult = mod.ReloadSpeedMultiplier > 0f ? mod.ReloadSpeedMultiplier : 1f;

            // Ensure catalog mods reflect realistic trade-offs in preview/runtime without altering DefaultCatalogRegistry.
            if (mod.SuppressRadarBlip)
            {
                rangeDelta -= 5f;
                recoilMult = 1.04f;
            }
            else if (mod.SpreadDelta < -0.1f)
            {
                recoilMult = 0.92f;
                moveMult *= 0.98f;
            }
            else if (mod.ClipSizeDelta > 0 && Math.Abs(reloadMult - 1f) < 0.001f)
            {
                reloadMult = 0.92f;
                moveMult *= 0.97f;
            }
            else if (mod.ReloadSpeedMultiplier > 1.05f && mod.ClipSizeDelta == 0)
            {
                recoilMult = 1.03f;
            }

            return new AttachmentStatDelta(
                damageDelta: 0f,
                delayMultiplier: mod.DelayBetweenShotsMultiplier > 0f ? mod.DelayBetweenShotsMultiplier : 1f,
                spreadDelta: mod.SpreadDelta,
                rangeDeltaMeters: rangeDelta,
                clipSizeDelta: mod.ClipSizeDelta,
                reloadSpeedMultiplier: reloadMult,
                recoilMultiplier: recoilMult,
                moveSpeedMultiplier: moveMult,
                aimZoomDelta: mod.AimZoomDelta,
                projectileSpeedMultiplier: mod.ProjectileSpeedMultiplier > 0f ? mod.ProjectileSpeedMultiplier : 1f,
                suppressRadarBlip: mod.SuppressRadarBlip);
        }

        public string BuildSummary()
        {
            var parts = new List<string>(5);
            if (Math.Abs(DamageDelta) > 0.01f)
            {
                parts.Add($"{DamageDelta:+0.#;-0.#} DMG");
            }
            if (Math.Abs(DelayMultiplier - 1f) > 0.001f)
            {
                int rofPct = (int)Math.Round(((1f / DelayMultiplier) - 1f) * 100f);
                parts.Add($"{rofPct:+0;-0}% RPM");
            }
            if (Math.Abs(SpreadDelta) > 0.001f)
            {
                parts.Add($"{SpreadDelta:+0.##;-0.##} spread");
            }
            if (Math.Abs(RangeDeltaMeters) > 0.01f)
            {
                parts.Add($"{RangeDeltaMeters:+0.#;-0.#}m RNG");
            }
            if (ClipSizeDelta != 0)
            {
                parts.Add($"{ClipSizeDelta:+0;-0} mag");
            }
            if (Math.Abs(ReloadSpeedMultiplier - 1f) > 0.001f)
            {
                int pct = (int)Math.Round((ReloadSpeedMultiplier - 1f) * 100f);
                parts.Add($"{pct:+0;-0}% reload");
            }
            if (Math.Abs(RecoilMultiplier - 1f) > 0.001f)
            {
                int pct = (int)Math.Round((RecoilMultiplier - 1f) * 100f);
                parts.Add($"{pct:+0;-0}% recoil");
            }
            if (Math.Abs(MoveSpeedMultiplier - 1f) > 0.001f)
            {
                int pct = (int)Math.Round((MoveSpeedMultiplier - 1f) * 100f);
                parts.Add($"{pct:+0;-0}% move");
            }
            if (Math.Abs(AimZoomDelta) > 0.001f)
            {
                parts.Add($"{AimZoomDelta:+0.##;-0.##} zoom");
            }
            if (SuppressRadarBlip)
            {
                parts.Add("Stealth");
            }

            return parts.Count > 0 ? string.Join(" | ", parts) : "Base spec";
        }
    }

    /// <summary>
    /// Pure-C# data contract describing one selectable attachment option for the 3D Armoury preview.
    /// </summary>
    public readonly struct AttachmentPreviewOption
    {
        public string Id { get; }
        public string DisplayName { get; }
        public AttachmentMountSlot Slot { get; }
        public string MountPointName { get; }
        public string ResourcePath { get; }
        public string StatDeltaSummary { get; }
        public bool IsCatalogMod { get; }
        public bool IsNoneOption { get; }
        public float ProxyColorR { get; }
        public float ProxyColorG { get; }
        public float ProxyColorB { get; }
        public AttachmentStatDelta StatDelta { get; }

        public AttachmentPreviewOption(
            string id,
            string displayName,
            AttachmentMountSlot slot,
            string mountPointName,
            string statDeltaSummary,
            bool isCatalogMod,
            bool isNoneOption,
            float proxyColorR,
            float proxyColorG,
            float proxyColorB,
            AttachmentStatDelta statDelta = default)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Slot = slot;
            MountPointName = mountPointName ?? string.Empty;
            ResourcePath = string.IsNullOrEmpty(id) ? string.Empty : "Attachments/" + id;
            StatDeltaSummary = statDeltaSummary ?? string.Empty;
            IsCatalogMod = isCatalogMod;
            IsNoneOption = isNoneOption;
            ProxyColorR = proxyColorR;
            ProxyColorG = proxyColorG;
            ProxyColorB = proxyColorB;
            StatDelta = statDelta.DelayMultiplier > 0f ? statDelta : AttachmentStatDelta.Identity;
        }
    }

    /// <summary>
    /// Combines existing DefaultCatalogRegistry mods with clean upcoming attachment slots
    /// (att_opt_*, att_brl_*, att_grp_*, att_mag_*, att_stk_*, att_sig_*) without modifying catalog stats.
    /// </summary>
    public static class AttachmentPreviewCatalog
    {
        public static string GetMountPointName(AttachmentMountSlot slot)
        {
            switch (slot)
            {
                case AttachmentMountSlot.Optic: return "OpticMount";
                case AttachmentMountSlot.Barrel: return "MuzzleMount";
                case AttachmentMountSlot.Grip: return "GripMount";
                case AttachmentMountSlot.Magazine: return "MagMount";
                case AttachmentMountSlot.Stock: return "StockMount";
                case AttachmentMountSlot.Signature: return "OpticMount";
                default: return "OpticMount";
            }
        }

        public static string GetSlotLabel(AttachmentMountSlot slot)
        {
            switch (slot)
            {
                case AttachmentMountSlot.Optic: return "OPTIC";
                case AttachmentMountSlot.Barrel: return "BARREL";
                case AttachmentMountSlot.Grip: return "GRIP";
                case AttachmentMountSlot.Magazine: return "MAGAZINE";
                case AttachmentMountSlot.Stock: return "STOCK";
                case AttachmentMountSlot.Signature: return "SIGNATURE";
                default: return slot.ToString().ToUpperInvariant();
            }
        }

        public static List<AttachmentPreviewOption> GetOptionsForSlot(
            DefaultCatalogRegistry catalog,
            string weaponId,
            AttachmentMountSlot slot)
        {
            var options = new List<AttachmentPreviewOption>();
            string mountName = GetMountPointName(slot);
            GetSlotProxyColor(slot, out float r, out float g, out float b);

            options.Add(new AttachmentPreviewOption(
                id: string.Empty,
                displayName: "Standard",
                slot: slot,
                mountPointName: mountName,
                statDeltaSummary: "Base spec",
                isCatalogMod: false,
                isNoneOption: true,
                r, g, b,
                AttachmentStatDelta.Identity));

            if (catalog != null && TryMapToModSlot(slot, out ModSlotType modSlot))
            {
                IReadOnlyList<WeaponAttachmentMod> mods = catalog.GetModsForWeaponSlot(weaponId ?? string.Empty, modSlot);
                for (int i = 0; i < mods.Count; i++)
                {
                    WeaponAttachmentMod mod = mods[i];
                    if (mod == null) continue;
                    AttachmentStatDelta modDelta = AttachmentStatDelta.FromCatalogMod(mod);
                    string summary = BuildModStatDelta(mod, modDelta);
                    options.Add(new AttachmentPreviewOption(
                        id: mod.Id,
                        displayName: mod.DisplayName,
                        slot: slot,
                        mountPointName: mountName,
                        statDeltaSummary: summary,
                        isCatalogMod: true,
                        isNoneOption: false,
                        r, g, b,
                        modDelta));
                }
            }

            AppendUpcomingPlaceholders(options, slot, mountName, r, g, b);
            return options;
        }

        private static bool TryMapToModSlot(AttachmentMountSlot slot, out ModSlotType modSlot)
        {
            switch (slot)
            {
                case AttachmentMountSlot.Optic:
                    modSlot = ModSlotType.Optic;
                    return true;
                case AttachmentMountSlot.Barrel:
                    modSlot = ModSlotType.Barrel;
                    return true;
                case AttachmentMountSlot.Magazine:
                    modSlot = ModSlotType.Magazine;
                    return true;
                case AttachmentMountSlot.Signature:
                    modSlot = ModSlotType.Signature;
                    return true;
                default:
                    modSlot = ModSlotType.Optic;
                    return false;
            }
        }

        private static void AppendUpcomingPlaceholders(
            List<AttachmentPreviewOption> options,
            AttachmentMountSlot slot,
            string mountName,
            float r, float g, float b)
        {
            switch (slot)
            {
                case AttachmentMountSlot.Optic:
                    AddOption(options, "att_opt_holo_mk2", "Holo Mk2 [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.12f, rangeDeltaMeters: -2f, aimZoomDelta: -0.08f, moveSpeedMultiplier: 1.02f));
                    AddOption(options, "att_opt_acog_3x", "ACOG 3x [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.30f, rangeDeltaMeters: 12f, aimZoomDelta: -0.25f, moveSpeedMultiplier: 0.95f, delayMultiplier: 1.06f));
                    break;
                case AttachmentMountSlot.Barrel:
                    AddOption(options, "att_brl_comp_v2", "Compensator V2 [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.08f, rangeDeltaMeters: -3f, recoilMultiplier: 0.85f, moveSpeedMultiplier: 0.97f, projectileSpeedMultiplier: 1.04f));
                    AddOption(options, "att_brl_silencer_tac", "Tac Suppressor [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.15f, rangeDeltaMeters: -6f, recoilMultiplier: 1.05f, suppressRadarBlip: true));
                    break;
                case AttachmentMountSlot.Grip:
                    AddOption(options, "att_grp_angled", "Angled Grip [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.06f, recoilMultiplier: 1.08f, moveSpeedMultiplier: 1.04f, aimZoomDelta: -0.04f));
                    AddOption(options, "att_grp_vertical", "Vertical Foregrip [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.10f, recoilMultiplier: 0.82f, moveSpeedMultiplier: 0.95f));
                    break;
                case AttachmentMountSlot.Magazine:
                    AddOption(options, "att_mag_fast_clip", "Fast-Clip Mag [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(clipSizeDelta: -4, reloadSpeedMultiplier: 1.25f, moveSpeedMultiplier: 1.02f));
                    AddOption(options, "att_mag_ext_45", "Extended 45rd [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(clipSizeDelta: 15, reloadSpeedMultiplier: 0.86f, moveSpeedMultiplier: 0.95f));
                    break;
                case AttachmentMountSlot.Stock:
                    AddOption(options, "att_stk_cqb_fold", "CQB Fold Stock [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(rangeDeltaMeters: -4f, recoilMultiplier: 1.12f, moveSpeedMultiplier: 1.07f, aimZoomDelta: -0.05f));
                    AddOption(options, "att_stk_marksman", "Marksman Stock [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(spreadDelta: -0.12f, rangeDeltaMeters: 6f, recoilMultiplier: 0.84f, moveSpeedMultiplier: 0.94f));
                    break;
                case AttachmentMountSlot.Signature:
                    AddOption(options, "att_sig_pulse_core", "Pulse Overclock [ASSET]", slot, mountName, r, g, b,
                        new AttachmentStatDelta(damageDelta: 4f, delayMultiplier: 0.93f, reloadSpeedMultiplier: 0.92f, recoilMultiplier: 1.14f, projectileSpeedMultiplier: 1.08f));
                    break;
            }
        }

        private static void AddOption(
            List<AttachmentPreviewOption> options,
            string id,
            string displayName,
            AttachmentMountSlot slot,
            string mountName,
            float r, float g, float b,
            AttachmentStatDelta delta)
        {
            options.Add(new AttachmentPreviewOption(
                id,
                displayName,
                slot,
                mountName,
                delta.BuildSummary(),
                isCatalogMod: false,
                isNoneOption: false,
                r, g, b,
                delta));
        }

        private static string BuildModStatDelta(WeaponAttachmentMod mod, AttachmentStatDelta delta)
        {
            string summary = delta.BuildSummary();
            if (summary == "Base spec" && mod != null && mod.SignatureBehavior != SignatureBehavior.None)
            {
                return mod.SignatureBehavior.ToString();
            }
            return summary;
        }

        private static void GetSlotProxyColor(AttachmentMountSlot slot, out float r, out float g, out float b)
        {
            switch (slot)
            {
                case AttachmentMountSlot.Optic:     r = 0.20f; g = 0.85f; b = 1.00f; break; // Cyan
                case AttachmentMountSlot.Barrel:    r = 1.00f; g = 0.52f; b = 0.16f; break; // Amber
                case AttachmentMountSlot.Grip:      r = 0.25f; g = 0.92f; b = 0.48f; break; // Emerald
                case AttachmentMountSlot.Magazine:  r = 0.98f; g = 0.82f; b = 0.18f; break; // Gold
                case AttachmentMountSlot.Stock:     r = 0.72f; g = 0.42f; b = 1.00f; break; // Violet
                case AttachmentMountSlot.Signature: r = 1.00f; g = 0.28f; b = 0.45f; break; // Crimson
                default:                            r = 0.75f; g = 0.80f; b = 0.85f; break;
            }
        }
    }
}
