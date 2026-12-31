using System.Collections.Generic;
using FPS.Core.Models;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VanguardBreach.View.UI;

namespace VanguardBreach.Tests.FeelAndUi
{
    [TestFixture]
    public sealed class UiPolishAndAuditTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void WeaponStatPanelFormatter_NormalizeStat_ClampsAndHandlesInvalidValues()
        {
            Assert.AreEqual(0f, WeaponStatPanelFormatter.NormalizeStat(float.NaN, 100f), 0.0001f);
            Assert.AreEqual(0f, WeaponStatPanelFormatter.NormalizeStat(float.PositiveInfinity, 100f), 0.0001f);
            Assert.AreEqual(0f, WeaponStatPanelFormatter.NormalizeStat(50f, 0f), 0.0001f);
            Assert.AreEqual(0f, WeaponStatPanelFormatter.NormalizeStat(50f, -10f), 0.0001f);
            Assert.AreEqual(0f, WeaponStatPanelFormatter.NormalizeStat(-15f, 100f), 0.0001f);
            Assert.AreEqual(0.5f, WeaponStatPanelFormatter.NormalizeStat(50f, 100f), 0.0001f);
            Assert.AreEqual(1f, WeaponStatPanelFormatter.NormalizeStat(250f, 100f), 0.0001f);
        }

        [Test]
        public void WeaponStatPanelFormatter_FormatPercentDelta_FormatsSwapDeltasCleanly()
        {
            Assert.AreEqual("+12%", WeaponStatPanelFormatter.FormatPercentDelta(100f, 112f));
            Assert.AreEqual("-5%", WeaponStatPanelFormatter.FormatPercentDelta(100f, 95f));
            Assert.AreEqual("0%", WeaponStatPanelFormatter.FormatPercentDelta(100f, 100.2f));
            Assert.AreEqual("0%", WeaponStatPanelFormatter.FormatPercentDelta(0f, 0f));
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, WeaponStatPanelFormatter.FormatPercentDelta(0f, 25f));
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, WeaponStatPanelFormatter.FormatPercentDelta(-10f, 25f));
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, WeaponStatPanelFormatter.FormatPercentDelta(float.NaN, 25f));
        }

        [Test]
        public void WeaponStatPanelFormatter_FormatSignedDelta_FormatsAndSuppressesNoise()
        {
            Assert.AreEqual("+4.5", WeaponStatPanelFormatter.FormatSignedDelta(4.5f));
            Assert.AreEqual("-1.2s", WeaponStatPanelFormatter.FormatSignedDelta(-1.2f, "0.0", "s"));
            Assert.AreEqual(string.Empty, WeaponStatPanelFormatter.FormatSignedDelta(0.001f));
            Assert.AreEqual(string.Empty, WeaponStatPanelFormatter.FormatSignedDelta(float.NaN));
        }

        [Test]
        public void WeaponStatPanelFormatter_FormatNullDefinitions_ReturnsNotAvailable()
        {
            WeaponStatReadout nullDef = WeaponStatPanelFormatter.Format((WeaponDefinition)null);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, nullDef.DamageText);
            Assert.AreEqual(0f, nullDef.DamageNormalized, 0.0001f);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, nullDef.RofText);
            Assert.AreEqual(0f, nullDef.RofNormalized, 0.0001f);

            WeaponStatReadout invalidValues = WeaponStatPanelFormatter.FormatValuesSafe(
                delayBetweenShots: 0f,
                damageBody: float.NaN,
                bulletsPerShot: 1,
                autoFireMaxRangeMeters: -5f,
                bulletSpreadAngle: float.PositiveInfinity,
                recoilForce: -1f,
                clipSize: 0);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.RofText);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.DamageText);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.RangeText);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.AccuracyText);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.RecoilText);
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, invalidValues.MagazineSizeText);
        }

        [Test]
        public void WeaponStatPanelFormatter_FormatLoadoutSwapComparison_HandlesNull()
        {
            Assert.AreEqual(WeaponStatPanelFormatter.NotAvailable, WeaponStatPanelFormatter.FormatLoadoutSwapComparisonRichText(null, null));
        }

        [Test]
        public void OperatorAbilityHudController_ClampFillAmount_ClampsAndHandlesNaN()
        {
            Assert.AreEqual(0f, OperatorAbilityHudController.ClampFillAmount(float.NaN), 0.0001f);
            Assert.AreEqual(0f, OperatorAbilityHudController.ClampFillAmount(float.NegativeInfinity), 0.0001f);
            Assert.AreEqual(0f, OperatorAbilityHudController.ClampFillAmount(-0.25f), 0.0001f);
            Assert.AreEqual(0.6f, OperatorAbilityHudController.ClampFillAmount(0.6f), 0.0001f);
            Assert.AreEqual(1f, OperatorAbilityHudController.ClampFillAmount(1.8f), 0.0001f);
        }

        [Test]
        public void OperatorAbilityHudController_FormatCooldownSeconds_RoundsUpWithoutFlicker()
        {
            Assert.AreEqual(0, OperatorAbilityHudController.FormatCooldownSeconds(0f));
            Assert.AreEqual(0, OperatorAbilityHudController.FormatCooldownSeconds(0.04f));
            Assert.AreEqual(0, OperatorAbilityHudController.FormatCooldownSeconds(-2f));
            Assert.AreEqual(0, OperatorAbilityHudController.FormatCooldownSeconds(float.NaN));
            Assert.AreEqual(1, OperatorAbilityHudController.FormatCooldownSeconds(0.06f));
            Assert.AreEqual(1, OperatorAbilityHudController.FormatCooldownSeconds(0.99f));
            Assert.AreEqual(4, OperatorAbilityHudController.FormatCooldownSeconds(3.2f));
        }

        [Test]
        public void OperatorAbilityHudController_CachedStrings_ReturnSameReference()
        {
            string s1 = OperatorAbilityHudController.GetCachedSecondsString(5);
            string s2 = OperatorAbilityHudController.GetCachedSecondsString(5);
            Assert.AreSame(s1, s2);
            Assert.AreEqual("5", s1);

            string p1 = OperatorAbilityHudController.GetCachedPercentString(42);
            string p2 = OperatorAbilityHudController.GetCachedPercentString(42);
            Assert.AreSame(p1, p2);
            Assert.AreEqual("42%", p1);

            Assert.AreEqual("0%", OperatorAbilityHudController.GetCachedPercentString(-10));
            Assert.AreEqual("100%", OperatorAbilityHudController.GetCachedPercentString(150));
        }

        [Test]
        public void OperatorAbilityHudController_NullState_AppliesSafeDefaults()
        {
            var root = new GameObject("AbilityHudTest");
            _createdObjects.Add(root);

            var controller = root.AddComponent<OperatorAbilityHudController>();
            Image tacRing = CreateImage(root.transform, "TacRing");
            TMP_Text tacText = CreateTmpText(root.transform, "TacText");
            Image ultRing = CreateImage(root.transform, "UltRing");
            TMP_Text ultText = CreateTmpText(root.transform, "UltText");

            controller.ConfigureWidgets(tacRing, null, tacText, ultRing, null, ultText);
            controller.BindState(null);

            Assert.AreEqual(AbilitySlotVisualState.Ready, controller.TacticalState);
            Assert.AreEqual(AbilitySlotVisualState.CooldownOrCharging, controller.UltimateState);
            Assert.AreEqual(1f, tacRing.fillAmount, 0.0001f);
            Assert.AreEqual(0f, ultRing.fillAmount, 0.0001f);
            Assert.IsFalse(tacText.enabled);
            Assert.IsTrue(ultText.enabled);
            Assert.AreEqual("0%", ultText.text);
        }

        [Test]
        public void CombatHudFormatter_ClampRatio_HandlesZeroNegativeAndNaN()
        {
            Assert.AreEqual(0f, CombatHudFormatter.ClampRatio(50f, 0f), 0.0001f);
            Assert.AreEqual(0f, CombatHudFormatter.ClampRatio(50f, -100f), 0.0001f);
            Assert.AreEqual(0f, CombatHudFormatter.ClampRatio(float.NaN, 100f), 0.0001f);
            Assert.AreEqual(0f, CombatHudFormatter.ClampRatio(-20f, 100f), 0.0001f);
            Assert.AreEqual(0.4f, CombatHudFormatter.ClampRatio(40f, 100f), 0.0001f);
            Assert.AreEqual(1f, CombatHudFormatter.ClampRatio(140f, 100f), 0.0001f);
        }

        [Test]
        public void CombatHudFormatter_HealthAndAmmoWarningThresholds_EvaluateCorrectly()
        {
            Assert.AreEqual(HudWarningLevel.Normal, CombatHudFormatter.EvaluateHealthWarning(80f, 100f));
            Assert.AreEqual(HudWarningLevel.Warning, CombatHudFormatter.EvaluateHealthWarning(50f, 100f));
            Assert.AreEqual(HudWarningLevel.Critical, CombatHudFormatter.EvaluateHealthWarning(30f, 100f));
            Assert.AreEqual(HudWarningLevel.Critical, CombatHudFormatter.EvaluateHealthWarning(0f, 100f));

            Assert.AreEqual(HudWarningLevel.Normal, CombatHudFormatter.EvaluateAmmoWarning(20, 30, isReloading: false));
            Assert.AreEqual(HudWarningLevel.Warning, CombatHudFormatter.EvaluateAmmoWarning(7, 30, isReloading: false));
            Assert.AreEqual(HudWarningLevel.Critical, CombatHudFormatter.EvaluateAmmoWarning(0, 30, isReloading: false));
            Assert.AreEqual(HudWarningLevel.Normal, CombatHudFormatter.EvaluateAmmoWarning(0, 30, isReloading: true));
        }

        [Test]
        public void CombatHudFormatter_FormatsSafeReadouts_WithClampingAndReloadStates()
        {
            Assert.AreEqual("HP 000/100", CombatHudFormatter.FormatHealth(-15f, 100f));
            Assert.AreEqual("HP 100/100", CombatHudFormatter.FormatHealth(250f, 100f));
            Assert.AreEqual("ARMOUR 00/50", CombatHudFormatter.FormatArmour(float.NaN, 50f));
            Assert.AreEqual("AR-9  |  30/30", CombatHudFormatter.FormatWeaponAmmo("ar-9", 99, 30, isReloading: false, 0f));
            Assert.AreEqual("AR-9  |  RELOADING 1.4s", CombatHudFormatter.FormatWeaponAmmo("ar-9", 0, 30, isReloading: true, 1.4f));
            Assert.AreEqual("READY", CombatHudFormatter.FormatCooldown(0.01f));
            Assert.AreEqual("2.5s", CombatHudFormatter.FormatCooldown(2.5f));
        }

        [Test]
        public void CombatHudView_Apply_UpdatesAndCachesWithoutThrowing()
        {
            var canvasGo = new GameObject("CombatHudTestCanvas");
            _createdObjects.Add(canvasGo);

            CombatHudView view = canvasGo.AddComponent<CombatHudView>();
            view.Build(canvasGo.transform);

            var snap = new CombatHudSnapshot(
                health: 45f,
                maxHealth: 100f,
                armour: 20f,
                maxArmour: 50f,
                weaponName: "AR-9",
                currentAmmo: 5,
                clipSize: 30,
                isReloading: false,
                reloadProgress: 0f,
                reloadRemainingSec: 0f,
                meleeName: "Baton",
                meleeCooldownRemaining: 0f,
                meleeMaxCooldown: 1f,
                grenadeName: "Bloom",
                grenadeCharges: 1,
                grenadeMaxCharges: 2,
                grenadeCooldownRemaining: 2.3f,
                grenadeMaxCooldown: 6f,
                tacticalName: "Decoy",
                tacticalCharges: 1,
                tacticalMaxCharges: 1,
                tacticalCooldownRemaining: 0f,
                tacticalMaxCooldown: 8f);

            Assert.DoesNotThrow(() => view.Apply(in snap));
            Assert.DoesNotThrow(() => view.Apply(in snap));
        }

        private Image CreateImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            _createdObjects.Add(go);
            return go.GetComponent<Image>();
        }

        private TMP_Text CreateTmpText(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            _createdObjects.Add(go);
            return go.GetComponent<TextMeshProUGUI>();
        }
    }
}
