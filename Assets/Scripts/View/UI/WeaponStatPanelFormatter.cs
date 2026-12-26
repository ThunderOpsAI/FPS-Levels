using System.Text;
using FPS.Core.Combat;
using FPS.Core.Models;
using UnityEngine;

namespace VanguardBreach.View.UI
{
    /// <summary>
    /// Read-only formatted weapon stat readout for the loadout screen.
    /// </summary>
    public readonly struct WeaponStatReadout
    {
        public string RofText { get; }
        public float RofNormalized { get; }
        public string DamageText { get; }
        public float DamageNormalized { get; }
        public string RangeText { get; }
        public float RangeNormalized { get; }
        public string AccuracyText { get; }
        public float AccuracyNormalized { get; }
        public string RecoilText { get; }
        public float RecoilNormalized { get; }
        public string MagazineSizeText { get; }
        public float MagazineSizeNormalized { get; }

        public WeaponStatReadout(
            string rofText, float rofNormalized,
            string damageText, float damageNormalized,
            string rangeText, float rangeNormalized,
            string accuracyText, float accuracyNormalized,
            string recoilText, float recoilNormalized,
            string magazineSizeText, float magazineSizeNormalized)
        {
            RofText = rofText;
            RofNormalized = rofNormalized;
            DamageText = damageText;
            DamageNormalized = damageNormalized;
            RangeText = rangeText;
            RangeNormalized = rangeNormalized;
            AccuracyText = accuracyText;
            AccuracyNormalized = accuracyNormalized;
            RecoilText = recoilText;
            RecoilNormalized = recoilNormalized;
            MagazineSizeText = magazineSizeText;
            MagazineSizeNormalized = magazineSizeNormalized;
        }
    }

    /// <summary>
    /// Formats read-only WeaponDefinition data into display strings and normalized bar values.
    /// Missing or non-positive stats are reported as "N/A" without inventing values.
    /// </summary>
    public static class WeaponStatPanelFormatter
    {
        public const string NotAvailable = "N/A";

        public static WeaponStatReadout Format(WeaponDefinition def)
        {
            if (def == null)
            {
                return FormatEmpty();
            }

            return FormatValues(
                def.DelayBetweenShots,
                def.BaseDamageBody,
                def.BulletsPerShot,
                def.AutoFireMaxRangeMeters,
                def.BulletSpreadAngle,
                def.RecoilForce,
                def.ClipSize);
        }

        public static WeaponStatReadout Format(ResolvedWeaponStats stats)
        {
            if (stats == null)
            {
                return FormatEmpty();
            }

            return FormatValues(
                stats.DelayBetweenShots,
                stats.DamageBody,
                stats.BulletsPerShot,
                stats.AutoFireMaxRangeMeters,
                stats.BulletSpreadAngle,
                stats.RecoilForce,
                stats.ClipSize);
        }

        private static WeaponStatReadout FormatEmpty()
        {
            return new WeaponStatReadout(
                NotAvailable, 0f,
                NotAvailable, 0f,
                NotAvailable, 0f,
                NotAvailable, 0f,
                NotAvailable, 0f,
                NotAvailable, 0f);
        }

        private static WeaponStatReadout FormatValues(
            float delayBetweenShots,
            float damageBody,
            int bulletsPerShot,
            float autoFireMaxRangeMeters,
            float bulletSpreadAngle,
            float recoilForce,
            int clipSize)
        {
            string rofText = delayBetweenShots > 0f
                ? $"{Mathf.RoundToInt(60f / delayBetweenShots)} RPM"
                : NotAvailable;
            float rofNorm = delayBetweenShots > 0f
                ? Mathf.Clamp01((60f / delayBetweenShots) / 900f)
                : 0f;

            float totalDamage = damageBody * Mathf.Max(1, bulletsPerShot);
            string damageText = totalDamage > 0f
                ? Mathf.RoundToInt(totalDamage).ToString()
                : NotAvailable;
            float damageNorm = totalDamage > 0f
                ? Mathf.Clamp01(totalDamage / 105f)
                : 0f;

            string rangeText = autoFireMaxRangeMeters > 0f
                ? $"{Mathf.RoundToInt(autoFireMaxRangeMeters)} m"
                : NotAvailable;
            float rangeNorm = autoFireMaxRangeMeters > 0f
                ? Mathf.Clamp01(autoFireMaxRangeMeters / 95f)
                : 0f;

            float accuracyNorm = bulletSpreadAngle >= 0f
                ? Mathf.Clamp01(1f - (bulletSpreadAngle / 15f))
                : 0f;
            string accuracyText = bulletSpreadAngle >= 0f
                ? $"{Mathf.RoundToInt(accuracyNorm * 100f)}%"
                : NotAvailable;

            string recoilText = recoilForce >= 0f
                ? recoilForce.ToString("0.0")
                : NotAvailable;
            float recoilNorm = recoilForce >= 0f
                ? Mathf.Clamp01(recoilForce / 10f)
                : 0f;

            string magText = clipSize > 0
                ? clipSize.ToString()
                : NotAvailable;
            float magNorm = clipSize > 0
                ? Mathf.Clamp01(clipSize / 50f)
                : 0f;

            return new WeaponStatReadout(
                rofText, rofNorm,
                damageText, damageNorm,
                rangeText, rangeNorm,
                accuracyText, accuracyNorm,
                recoilText, recoilNorm,
                magText, magNorm);
        }

        /// <summary>
        /// Builds a rich-text multi-line weapon stat sheet with live green (+) / red (-) delta indicators
        /// comparing a base WeaponDefinition against its effective ResolvedWeaponStats.
        /// </summary>
        public static string FormatFullComparisonRichText(WeaponDefinition baseDef, ResolvedWeaponStats effective)
        {
            if (baseDef == null || effective == null)
            {
                return "STATS: N/A";
            }

            float baseDmg = baseDef.BaseDamageBody * Mathf.Max(1, baseDef.BulletsPerShot);
            float effDmg = effective.DamageBody * Mathf.Max(1, effective.BulletsPerShot);

            float baseRpm = baseDef.DelayBetweenShots > 0f ? 60f / baseDef.DelayBetweenShots : 0f;
            float effRpm = effective.DelayBetweenShots > 0f ? 60f / effective.DelayBetweenShots : 0f;

            float baseAcc = Mathf.Clamp01(1f - (baseDef.BulletSpreadAngle / 15f)) * 100f;
            float effAcc = Mathf.Clamp01(1f - (effective.BulletSpreadAngle / 15f)) * 100f;

            float baseRange = baseDef.AutoFireMaxRangeMeters;
            float effRange = effective.AutoFireMaxRangeMeters;

            int baseClip = baseDef.ClipSize;
            int effClip = effective.ClipSize;

            float baseReload = baseDef.ReloadDurationSec;
            float effReload = effective.ReloadDurationSec;

            float baseMob = baseDef.MoveSpeedMultiplier * 100f;
            float effMob = effective.MoveSpeedMultiplier * 100f;

            float baseRecoil = baseDef.RecoilForce;
            float effRecoil = effective.RecoilForce;

            var sb = new StringBuilder(256);
            AppendStatLine(sb, "DMG", $"{effDmg:0}", effDmg - baseDmg, "0.#", higherIsBetter: true);
            AppendStatLine(sb, "RPM", $"{effRpm:0}", effRpm - baseRpm, "0", higherIsBetter: true);
            AppendStatLine(sb, "ACC", $"{effAcc:0}%", effAcc - baseAcc, "0.#", higherIsBetter: true, suffix: "%");
            AppendStatLine(sb, "RNG", baseRange > 0f || effRange > 0f ? $"{effRange:0}m" : NotAvailable, effRange - baseRange, "0.#", higherIsBetter: true, suffix: "m");
            AppendStatLine(sb, "CLIP", $"{effClip}", effClip - baseClip, "0", higherIsBetter: true);
            AppendStatLine(sb, "RLD", $"{effReload:0.00}s", effReload - baseReload, "0.00", higherIsBetter: false, suffix: "s");
            AppendStatLine(sb, "RCL", $"{effRecoil:0.0}", effRecoil - baseRecoil, "0.0", higherIsBetter: false);
            AppendStatLine(sb, "MOB", $"{effMob:0}%", effMob - baseMob, "0.#", higherIsBetter: true, suffix: "%");
            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// Formats real catalog stats for Melee, Grenade, and Tactical equipment items.
        /// </summary>
        public static string FormatEquipmentStats(EquipmentDefinition def)
        {
            if (def == null)
            {
                return NotAvailable;
            }

            switch (def.Category)
            {
                case EquipmentCategory.Melee:
                    return $"DMG {def.Damage:0} | RNG {def.RangeOrRadiusMeters:0.0}m | CD {def.CooldownSec:0.0}s";
                case EquipmentCategory.Grenade:
                    return $"DMG {def.Damage:0} | RAD {def.RangeOrRadiusMeters:0.0}m | FUSE {def.FuseOrDurationSec:0.0}s | CD {def.CooldownSec:0.0}s | x{Mathf.Max(1, def.MaxCharges)}";
                case EquipmentCategory.Tactical:
                    string dmgPart = def.Damage > 0f ? $"DMG {def.Damage:0} | " : string.Empty;
                    return $"{dmgPart}RAD {def.RangeOrRadiusMeters:0.0}m | DUR {def.FuseOrDurationSec:0.0}s | CD {def.CooldownSec:0.0}s | x{Mathf.Max(1, def.MaxCharges)}";
                default:
                    return $"DMG {def.Damage:0} | RNG {def.RangeOrRadiusMeters:0.0}m | CD {def.CooldownSec:0.0}s";
            }
        }

        private static void AppendStatLine(
            StringBuilder sb,
            string label,
            string valueText,
            float delta,
            string deltaFormat,
            bool higherIsBetter,
            string suffix = "")
        {
            sb.Append(label).Append(": ").Append(valueText);
            if (Mathf.Abs(delta) >= 0.01f)
            {
                bool isImprovement = higherIsBetter ? delta > 0f : delta < 0f;
                string colorHex = isImprovement ? "#3EF58A" : "#FF6B6B";
                string sign = delta > 0f ? "+" : "-";
                sb.Append("  <color=").Append(colorHex).Append(">(")
                  .Append(sign)
                  .Append(Mathf.Abs(delta).ToString(deltaFormat))
                  .Append(suffix)
                  .Append(")</color>");
            }
            sb.AppendLine();
        }
    }
}
