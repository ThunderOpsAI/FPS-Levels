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
    }
}
