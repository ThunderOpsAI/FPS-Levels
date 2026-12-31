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

        public static WeaponStatReadout FormatValuesSafe(
            float delayBetweenShots,
            float damageBody,
            int bulletsPerShot,
            float autoFireMaxRangeMeters,
            float bulletSpreadAngle,
            float recoilForce,
            int clipSize)
        {
            return FormatValues(
                delayBetweenShots,
                damageBody,
                bulletsPerShot,
                autoFireMaxRangeMeters,
                bulletSpreadAngle,
                recoilForce,
                clipSize);
        }

        /// <summary>
        /// Normalizes a stat against a positive reference maximum and clamps to [0, 1].
        /// Non-finite values or non-positive references return 0.
        /// </summary>
        public static float NormalizeStat(float value, float maxReference)
        {
            if (!IsFinite(value) || !IsFinite(maxReference) || maxReference <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(value / maxReference);
        }

        /// <summary>
        /// Formats a relative percentage change for loadout swap comparisons (e.g. "+12%", "-5%", "0%").
        /// Returns "N/A" when inputs are non-finite or baseline is negative/zero with a non-zero candidate.
        /// </summary>
        public static string FormatPercentDelta(float baseline, float candidate, int decimalPlaces = 0)
        {
            if (!IsFinite(baseline) || !IsFinite(candidate))
            {
                return NotAvailable;
            }

            if (Mathf.Approximately(baseline, 0f))
            {
                return Mathf.Approximately(candidate, 0f) ? "0%" : NotAvailable;
            }

            if (baseline < 0f)
            {
                return NotAvailable;
            }

            float pct = ((candidate - baseline) / baseline) * 100f;
            if (!IsFinite(pct))
            {
                return NotAvailable;
            }

            int places = Mathf.Clamp(decimalPlaces, 0, 2);
            float threshold = places == 0 ? 0.5f : (places == 1 ? 0.05f : 0.005f);
            if (Mathf.Abs(pct) < threshold)
            {
                return "0%";
            }

            string format = places == 0 ? "0" : (places == 1 ? "0.0" : "0.00");
            string sign = pct > 0f ? "+" : "-";
            return sign + Mathf.Abs(pct).ToString(format) + "%";
        }

        /// <summary>
        /// Formats a signed numeric delta (e.g. "+4", "-1.5s"). Returns empty string for noise below 0.005.
        /// </summary>
        public static string FormatSignedDelta(float delta, string format = "0.#", string suffix = "")
        {
            if (!IsFinite(delta) || Mathf.Abs(delta) < 0.005f)
            {
                return string.Empty;
            }

            string sign = delta > 0f ? "+" : "-";
            return sign + Mathf.Abs(delta).ToString(string.IsNullOrEmpty(format) ? "0.#" : format) + (suffix ?? string.Empty);
        }

        /// <summary>
        /// Builds a mobile-readable rich-text comparison between a currently equipped weapon and a candidate swap.
        /// </summary>
        public static string FormatLoadoutSwapComparisonRichText(WeaponDefinition currentWeapon, WeaponDefinition candidateWeapon)
        {
            if (currentWeapon == null || candidateWeapon == null)
            {
                return NotAvailable;
            }

            float curDmg = currentWeapon.BaseDamageBody * Mathf.Max(1, currentWeapon.BulletsPerShot);
            float candDmg = candidateWeapon.BaseDamageBody * Mathf.Max(1, candidateWeapon.BulletsPerShot);

            float curRpm = IsFinite(currentWeapon.DelayBetweenShots) && currentWeapon.DelayBetweenShots > 0f
                ? 60f / currentWeapon.DelayBetweenShots
                : 0f;
            float candRpm = IsFinite(candidateWeapon.DelayBetweenShots) && candidateWeapon.DelayBetweenShots > 0f
                ? 60f / candidateWeapon.DelayBetweenShots
                : 0f;

            float curAcc = IsFinite(currentWeapon.BulletSpreadAngle) && currentWeapon.BulletSpreadAngle >= 0f
                ? Mathf.Clamp01(1f - (currentWeapon.BulletSpreadAngle / 15f)) * 100f
                : 0f;
            float candAcc = IsFinite(candidateWeapon.BulletSpreadAngle) && candidateWeapon.BulletSpreadAngle >= 0f
                ? Mathf.Clamp01(1f - (candidateWeapon.BulletSpreadAngle / 15f)) * 100f
                : 0f;

            var sb = new StringBuilder(192);
            AppendSwapLine(sb, "DMG", $"{Mathf.RoundToInt(candDmg)}", curDmg, candDmg, higherIsBetter: true);
            AppendSwapLine(sb, "RPM", $"{Mathf.RoundToInt(candRpm)}", curRpm, candRpm, higherIsBetter: true);
            AppendSwapLine(sb, "ACC", $"{Mathf.RoundToInt(candAcc)}%", curAcc, candAcc, higherIsBetter: true);
            AppendSwapLine(sb, "RNG", candidateWeapon.AutoFireMaxRangeMeters > 0f ? $"{Mathf.RoundToInt(candidateWeapon.AutoFireMaxRangeMeters)}m" : NotAvailable, currentWeapon.AutoFireMaxRangeMeters, candidateWeapon.AutoFireMaxRangeMeters, higherIsBetter: true);
            AppendSwapLine(sb, "CLIP", candidateWeapon.ClipSize > 0 ? candidateWeapon.ClipSize.ToString() : NotAvailable, currentWeapon.ClipSize, candidateWeapon.ClipSize, higherIsBetter: true);
            AppendSwapLine(sb, "RCL", candidateWeapon.RecoilForce >= 0f ? candidateWeapon.RecoilForce.ToString("0.0") : NotAvailable, currentWeapon.RecoilForce, candidateWeapon.RecoilForce, higherIsBetter: false);
            return sb.ToString().TrimEnd();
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
            bool validDelay = IsFinite(delayBetweenShots) && delayBetweenShots > 0f;
            float rpm = validDelay ? (60f / delayBetweenShots) : 0f;
            string rofText = validDelay && IsFinite(rpm)
                ? $"{Mathf.RoundToInt(rpm)} RPM"
                : NotAvailable;
            float rofNorm = validDelay
                ? NormalizeStat(rpm, 900f)
                : 0f;

            float totalDamage = IsFinite(damageBody) ? damageBody * Mathf.Max(1, bulletsPerShot) : 0f;
            string damageText = IsFinite(totalDamage) && totalDamage > 0f
                ? Mathf.RoundToInt(totalDamage).ToString()
                : NotAvailable;
            float damageNorm = totalDamage > 0f
                ? NormalizeStat(totalDamage, 105f)
                : 0f;

            bool validRange = IsFinite(autoFireMaxRangeMeters) && autoFireMaxRangeMeters > 0f;
            string rangeText = validRange
                ? $"{Mathf.RoundToInt(autoFireMaxRangeMeters)} m"
                : NotAvailable;
            float rangeNorm = validRange
                ? NormalizeStat(autoFireMaxRangeMeters, 95f)
                : 0f;

            bool validSpread = IsFinite(bulletSpreadAngle) && bulletSpreadAngle >= 0f;
            float accuracyNorm = validSpread
                ? Mathf.Clamp01(1f - (bulletSpreadAngle / 15f))
                : 0f;
            string accuracyText = validSpread
                ? $"{Mathf.RoundToInt(accuracyNorm * 100f)}%"
                : NotAvailable;

            bool validRecoil = IsFinite(recoilForce) && recoilForce >= 0f;
            string recoilText = validRecoil
                ? recoilForce.ToString("0.0")
                : NotAvailable;
            float recoilNorm = validRecoil
                ? NormalizeStat(recoilForce, 10f)
                : 0f;

            string magText = clipSize > 0
                ? clipSize.ToString()
                : NotAvailable;
            float magNorm = clipSize > 0
                ? NormalizeStat(clipSize, 50f)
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
            if (IsFinite(delta) && Mathf.Abs(delta) >= 0.01f)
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

        private static void AppendSwapLine(
            StringBuilder sb,
            string label,
            string candidateValueText,
            float baselineValue,
            float candidateValue,
            bool higherIsBetter)
        {
            sb.Append(label).Append(": ").Append(candidateValueText);
            string pctDelta = FormatPercentDelta(baselineValue, candidateValue, decimalPlaces: 0);
            if (pctDelta != NotAvailable && pctDelta != "0%")
            {
                float diff = candidateValue - baselineValue;
                bool isImprovement = higherIsBetter ? diff > 0f : diff < 0f;
                string colorHex = isImprovement ? "#3EF58A" : "#FF6B6B";
                sb.Append("  <color=").Append(colorHex).Append(">(").Append(pctDelta).Append(")</color>");
            }
            sb.AppendLine();
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
