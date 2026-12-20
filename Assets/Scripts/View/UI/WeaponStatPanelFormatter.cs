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
                return new WeaponStatReadout(
                    NotAvailable, 0f,
                    NotAvailable, 0f,
                    NotAvailable, 0f,
                    NotAvailable, 0f,
                    NotAvailable, 0f,
                    NotAvailable, 0f);
            }

            string rofText = def.DelayBetweenShots > 0f
                ? $"{Mathf.RoundToInt(60f / def.DelayBetweenShots)} RPM"
                : NotAvailable;
            float rofNorm = def.DelayBetweenShots > 0f
                ? Mathf.Clamp01((60f / def.DelayBetweenShots) / 900f)
                : 0f;

            float totalDamage = def.BaseDamageBody * Mathf.Max(1, def.BulletsPerShot);
            string damageText = totalDamage > 0f
                ? Mathf.RoundToInt(totalDamage).ToString()
                : NotAvailable;
            float damageNorm = totalDamage > 0f
                ? Mathf.Clamp01(totalDamage / 105f)
                : 0f;

            string rangeText = def.AutoFireMaxRangeMeters > 0f
                ? $"{Mathf.RoundToInt(def.AutoFireMaxRangeMeters)} m"
                : NotAvailable;
            float rangeNorm = def.AutoFireMaxRangeMeters > 0f
                ? Mathf.Clamp01(def.AutoFireMaxRangeMeters / 95f)
                : 0f;

            float accuracyNorm = def.BulletSpreadAngle >= 0f
                ? Mathf.Clamp01(1f - (def.BulletSpreadAngle / 15f))
                : 0f;
            string accuracyText = def.BulletSpreadAngle >= 0f
                ? $"{Mathf.RoundToInt(accuracyNorm * 100f)}%"
                : NotAvailable;

            string recoilText = def.RecoilForce >= 0f
                ? def.RecoilForce.ToString("0.0")
                : NotAvailable;
            float recoilNorm = def.RecoilForce >= 0f
                ? Mathf.Clamp01(def.RecoilForce / 10f)
                : 0f;

            string magText = def.ClipSize > 0
                ? def.ClipSize.ToString()
                : NotAvailable;
            float magNorm = def.ClipSize > 0
                ? Mathf.Clamp01(def.ClipSize / 50f)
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
