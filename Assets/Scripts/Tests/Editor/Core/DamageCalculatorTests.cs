using FPS.Core.Combat;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class DamageCalculatorTests
    {
        [Test]
        public void Calculate_AbsorbsArmorBeforeHealth_AndDistinguishesHeadshot()
        {
            var bodyInput = new DamageInput
            {
                BaseBodyDamage = 22f,
                BaseHeadDamage = 36f,
                IsHeadshot = false,
                TargetCurrentHealth = 100f,
                TargetCurrentArmor = 15f
            };

            DamageResult bodyResult = DamageCalculator.Calculate(bodyInput);
            Assert.AreEqual(15f, bodyResult.ArmorDamageDealt, 0.001f);
            Assert.AreEqual(7f, bodyResult.HealthDamageDealt, 0.001f);
            Assert.AreEqual(0f, bodyResult.RemainingArmor, 0.001f);
            Assert.AreEqual(93f, bodyResult.RemainingHealth, 0.001f);
            Assert.IsFalse(bodyResult.IsLethal);

            var headInput = bodyInput;
            headInput.IsHeadshot = true;
            DamageResult headResult = DamageCalculator.Calculate(headInput);
            Assert.AreEqual(15f, headResult.ArmorDamageDealt, 0.001f);
            Assert.AreEqual(21f, headResult.HealthDamageDealt, 0.001f);
            Assert.AreEqual(79f, headResult.RemainingHealth, 0.001f);
        }

        [Test]
        public void Calculate_AegisExplosiveResistance_ReducesSplashDamageBy25Percent()
        {
            var input = new DamageInput
            {
                BaseBodyDamage = 100f,
                BaseHeadDamage = 100f,
                IsExplosive = true,
                TargetCurrentHealth = 120f,
                TargetCurrentArmor = 0f,
                TargetExplosiveDamageMultiplier = 0.75f
            };

            DamageResult result = DamageCalculator.Calculate(input);
            Assert.AreEqual(75f, result.EffectiveRawDamage, 0.001f);
            Assert.AreEqual(45f, result.RemainingHealth, 0.001f);
        }

        [Test]
        public void Calculate_SpawnShieldImmunity_BlocksDamageUntilExpiredOrCancelled()
        {
            Assert.IsTrue(DamageCalculator.IsSpawnShieldActive(0.5f, hasFiredOrUsedAbility: false));
            Assert.IsFalse(DamageCalculator.IsSpawnShieldActive(1.5f, hasFiredOrUsedAbility: false));
            Assert.IsFalse(DamageCalculator.IsSpawnShieldActive(0.2f, hasFiredOrUsedAbility: true));

            var shielded = new DamageInput
            {
                BaseBodyDamage = 125f,
                BaseHeadDamage = 125f,
                IsHeadshot = true,
                TargetCurrentHealth = 100f,
                TargetCurrentArmor = 25f,
                TargetSpawnShieldActive = true,
                TargetSpawnShieldActionCancelled = false
            };

            DamageResult blocked = DamageCalculator.Calculate(shielded);
            Assert.IsTrue(blocked.WasBlockedBySpawnShield);
            Assert.AreEqual(0f, blocked.TotalDamageDealt);
            Assert.AreEqual(100f, blocked.RemainingHealth);
            Assert.AreEqual(25f, blocked.RemainingArmor);

            shielded.TargetSpawnShieldActionCancelled = true;
            DamageResult unblocked = DamageCalculator.Calculate(shielded);
            Assert.IsFalse(unblocked.WasBlockedBySpawnShield);
            Assert.IsTrue(unblocked.IsLethal);
        }

        [Test]
        public void Calculate_EmpShieldPiercer_DrainsAllArmorBeforeHealthDamage()
        {
            var input = new DamageInput
            {
                BaseBodyDamage = 68f,
                BaseHeadDamage = 125f,
                IsHeadshot = false,
                SignatureBehavior = SignatureBehavior.ShieldPiercerEmp,
                SignatureParamA = 1.0f,
                TargetCurrentHealth = 120f,
                TargetCurrentArmor = 50f
            };

            DamageResult result = DamageCalculator.Calculate(input);
            Assert.AreEqual(50f, result.EmpArmorDrained, 0.001f);
            Assert.AreEqual(0f, result.RemainingArmor, 0.001f);
            Assert.AreEqual(68f, result.HealthDamageDealt, 0.001f);
            Assert.AreEqual(52f, result.RemainingHealth, 0.001f);
        }

        [Test]
        public void Calculate_CryoSlowAndRicochetBonus_TriggerAsSpecified()
        {
            var cryoHit3 = new DamageInput
            {
                BaseBodyDamage = 22f,
                BaseHeadDamage = 36f,
                ConsecutiveHitsOnTarget = 3,
                SignatureBehavior = SignatureBehavior.CryoSlowOnStack,
                SignatureParamA = 4f,
                SignatureParamB = 1.5f,
                TargetCurrentHealth = 100f
            };
            Assert.IsFalse(DamageCalculator.Calculate(cryoHit3).TriggeredCryoSlow);

            var cryoHit4 = cryoHit3;
            cryoHit4.ConsecutiveHitsOnTarget = 4;
            DamageResult cryoResult = DamageCalculator.Calculate(cryoHit4);
            Assert.IsTrue(cryoResult.TriggeredCryoSlow);
            Assert.AreEqual(0.30f, cryoResult.CryoSlowFactor, 0.001f);
            Assert.AreEqual(1.5f, cryoResult.CryoSlowDurationSec, 0.001f);

            var ricochetInput = new DamageInput
            {
                BaseBodyDamage = 20f,
                BaseHeadDamage = 36f,
                IsRicochetBounce = true,
                SignatureBehavior = SignatureBehavior.RicochetOnce,
                SignatureParamA = 1.25f,
                TargetCurrentHealth = 100f
            };
            DamageResult ricochetResult = DamageCalculator.Calculate(ricochetInput);
            Assert.IsTrue(ricochetResult.TriggeredRicochetBonus);
            Assert.AreEqual(25f, ricochetResult.EffectiveRawDamage, 0.001f);
            Assert.AreEqual(75f, ricochetResult.RemainingHealth, 0.001f);
        }
    }
}
