using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class OperatorRuntimeStateTests
    {
        private DefaultCatalogRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new DefaultCatalogRegistry();
        }

        [Test]
        public void Vanguard_AdrenalineSurge_HealsAndGrantsReloadBuffOnKill()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_vanguard", out OperatorDefinition vanguard));
            var state = new OperatorRuntimeState(vanguard);
            state.BreakSpawnShield();

            DamageResult hit = DamageCalculator.Calculate(new DamageInput
            {
                BaseBodyDamage = 65f,
                TargetCurrentHealth = state.CurrentHealth,
                TargetCurrentArmor = state.CurrentArmor
            });
            state.ApplyDamageResult(hit);
            Assert.AreEqual(60f, state.CurrentHealth, 0.001f);

            state.OnEliminationScored();
            Assert.AreEqual(85f, state.CurrentHealth, 0.001f);
            Assert.AreEqual(1.30f, state.GetEffectiveReloadSpeedMultiplier(), 0.001f);

            state.Tick(4.1f);
            Assert.AreEqual(1.0f, state.GetEffectiveReloadSpeedMultiplier(), 0.001f);
        }

        [Test]
        public void Aegis_BlastPlating_ShavesHalfSecondCooldownWhenArmorBlocksDamage()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_aegis", out OperatorDefinition aegis));
            var state = new OperatorRuntimeState(aegis);

            Assert.IsTrue(state.TryActivateTacticalAbility());
            Assert.AreEqual(20.0f, state.AbilityCooldownRemaining, 0.001f);
            Assert.IsFalse(state.IsSpawnShieldActive);

            DamageResult armorHit = DamageCalculator.Calculate(new DamageInput
            {
                BaseBodyDamage = 20f,
                TargetCurrentHealth = state.CurrentHealth,
                TargetCurrentArmor = state.CurrentArmor
            });
            state.ApplyDamageResult(armorHit);

            Assert.AreEqual(19.5f, state.AbilityCooldownRemaining, 0.001f);
        }

        [Test]
        public void Pulse_TriageLink_StartsPassiveRegenEarlierAndBoostsAllyReload()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_pulse", out OperatorDefinition pulse));
            Assert.IsTrue(_registry.TryGetOperator("op_vanguard", out OperatorDefinition vanguard));

            var pulseState = new OperatorRuntimeState(pulse);
            var vanguardState = new OperatorRuntimeState(vanguard);

            pulseState.BreakSpawnShield();
            pulseState.ApplyDamageResult(DamageCalculator.Calculate(new DamageInput
            {
                BaseBodyDamage = 40f,
                TargetCurrentHealth = pulseState.CurrentHealth,
                TargetCurrentArmor = pulseState.CurrentArmor
            }));

            pulseState.Tick(3.5f);
            Assert.IsTrue(pulseState.CanStartPassiveRegen(baseRegenDelaySec: 5.0f));
            Assert.AreEqual(1.15f, vanguardState.GetEffectiveReloadSpeedMultiplier(nearAlliedPulse: true), 0.001f);
        }

        [Test]
        public void TacticalCooldown_AndSpawnShield_BreakOnWeaponFire()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_phantom", out OperatorDefinition phantom));
            var state = new OperatorRuntimeState(phantom);

            Assert.IsTrue(state.IsSpawnShieldActive);
            state.NotifyWeaponFired();
            Assert.IsFalse(state.IsSpawnShieldActive);

            Assert.IsTrue(state.TryActivateTacticalAbility());
            Assert.IsFalse(state.TryActivateTacticalAbility());
            state.Tick(18.0f);
            Assert.IsTrue(state.IsAbilityReady);
        }

        [Test]
        public void Marksman_BallisticFocus_StabilizesAfterAdsAndRefundsHeadshotKillRound()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_marksman", out OperatorDefinition marksman));
            var state = new OperatorRuntimeState(marksman);

            state.Tick(0.5f, isAimingDownSights: true);
            Assert.IsFalse(state.IsBallisticFocusLocked);

            state.Tick(0.6f, isAimingDownSights: true);
            Assert.IsTrue(state.IsBallisticFocusLocked);

            state.Tick(0.1f, isAimingDownSights: false);
            Assert.IsFalse(state.IsBallisticFocusLocked);

            state.OnEliminationScored(wasHeadshot: true);
            Assert.AreEqual(1, state.ConsumeHeadshotAmmoRefunds());
            Assert.AreEqual(0, state.ConsumeHeadshotAmmoRefunds());
        }

        [Test]
        public void Breacher_ShrapnelSalvage_RefundsTacticalCooldownOnDeployableDestruction()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_breacher", out OperatorDefinition breacher));
            var state = new OperatorRuntimeState(breacher);

            Assert.IsTrue(state.TryActivateTacticalAbility());
            Assert.AreEqual(16.0f, state.AbilityCooldownRemaining, 0.001f);

            Assert.IsTrue(state.OnEnemyDeployableDestroyed());
            // 35% of 16s = 5.6s refunded -> 10.4s remaining
            Assert.AreEqual(10.4f, state.AbilityCooldownRemaining, 0.001f);
        }

        [Test]
        public void CyberInfiltrator_SignalSpoof_HidesFromSonarWhenCrouchedOrSprinting()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_infiltrator", out OperatorDefinition infiltrator));
            var state = new OperatorRuntimeState(infiltrator);

            Assert.IsFalse(state.IsHiddenFromSonarAndRadar(isCrouched: false, isSprinting: false));
            Assert.IsTrue(state.IsHiddenFromSonarAndRadar(isCrouched: true, isSprinting: false));
            Assert.IsTrue(state.IsHiddenFromSonarAndRadar(isCrouched: false, isSprinting: true));
        }

        [Test]
        public void Arctic_ThermalSink_GrantsCryoImmunityAndFasterFrostVenting()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_arctic", out OperatorDefinition arctic));
            var state = new OperatorRuntimeState(arctic);

            Assert.IsTrue(state.IsImmuneToCryoSlow);
            Assert.AreEqual(1.0f, state.GetOverheatVentRateMultiplier(isInsideFrostZone: false), 0.001f);
            Assert.AreEqual(1.40f, state.GetOverheatVentRateMultiplier(isInsideFrostZone: true), 0.001f);
        }

        [Test]
        public void UrbanMercenary_ScavengerRig_RestoresArmorAndQueuesStowedReload()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_mercenary", out OperatorDefinition mercenary));
            var state = new OperatorRuntimeState(mercenary);
            state.BreakSpawnShield();

            state.ApplyDamageResult(DamageCalculator.Calculate(new DamageInput
            {
                BaseBodyDamage = 20f,
                TargetCurrentHealth = state.CurrentHealth,
                TargetCurrentArmor = state.CurrentArmor
            }));
            Assert.AreEqual(5f, state.CurrentArmor, 0.001f);

            Assert.IsTrue(state.OnEliminatedEnemyScavenged());
            Assert.AreEqual(20f, state.CurrentArmor, 0.001f);
            Assert.IsTrue(state.ConsumeStowedWeaponAutoReload());
            Assert.IsFalse(state.ConsumeStowedWeaponAutoReload());
        }

        [Test]
        public void SpecOpsCommander_FieldCommandAndTacticalRally_AccelerateCooldowns()
        {
            Assert.IsTrue(_registry.TryGetOperator("op_commander", out OperatorDefinition commander));
            Assert.IsTrue(_registry.TryGetOperator("op_vanguard", out OperatorDefinition ally));
            var cmdState = new OperatorRuntimeState(commander);
            var allyState = new OperatorRuntimeState(ally);

            Assert.IsTrue(cmdState.TryActivateTacticalAbility());
            Assert.AreEqual(22.0f, cmdState.AbilityCooldownRemaining, 0.001f);

            cmdState.OnTeamAssistScored();
            Assert.AreEqual(20.5f, cmdState.AbilityCooldownRemaining, 0.001f);

            Assert.IsTrue(allyState.TryActivateTacticalAbility());
            allyState.ApplyTacticalRallyBuff(durationSec: 6.0f, bonusArmor: 15.0f);
            Assert.AreEqual(40.0f, allyState.CurrentArmor, 0.001f);

            // 4.0s elapsed at 1.25x recovery = 5.0s shaved off 14.0s -> 9.0s remaining
            allyState.Tick(4.0f);
            Assert.AreEqual(9.0f, allyState.AbilityCooldownRemaining, 0.001f);
        }
    }
}
