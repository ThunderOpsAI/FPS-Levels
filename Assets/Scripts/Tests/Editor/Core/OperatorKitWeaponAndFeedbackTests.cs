using System.Collections.Generic;
using FPS.Core.Catalog;
using FPS.Core.Combat;
using FPS.Core.Match;
using FPS.Core.Models;
using NUnit.Framework;

namespace FPS.Tests.Core
{
    [TestFixture]
    public sealed class OperatorKitWeaponAndFeedbackTests
    {
        [Test]
        public void OperatorRuntimeState_SupportsPassiveVariantUltimateAndCooldownRebate()
        {
            var registry = OperatorRegistry.CreateDefault();
            OperatorDefinition vanguard = registry.GetRequired("op_vanguard");
            var state = new OperatorRuntimeState(vanguard, OperatorPassiveVariant.Alternate);

            Assert.IsTrue(state.TryActivateTacticalAbility());
            // Alternate passive grants +40 frontal dash overshield above base 25 armor.
            Assert.AreEqual(65f, state.CurrentArmor, 0.01f);

            float cdBefore = state.AbilityCooldownRemaining;
            state.ApplyCooldownRebate(3.0f);
            Assert.AreEqual(cdBefore - 3.0f, state.AbilityCooldownRemaining, 0.01f);

            Assert.IsFalse(state.TryActivateUltimate());
            for (int i = 0; i < 12; i++)
            {
                state.AddUltimateChargeFromSource(UltimateChargeSource.Assist);
            }

            Assert.IsTrue(state.IsUltimateReady);
            Assert.IsTrue(state.TryActivateUltimate());
            Assert.AreEqual(0f, state.UltimateCharge);
            Assert.Greater(state.UltimateActiveRemaining, 0f);
        }

        [Test]
        public void AbilitySynergyAndSquadComposition_ResolveExpectedCorePairings()
        {
            AbilitySynergyOutcome markBreach = AbilitySynergyResolver.EvaluatePair("op_phantom", "op_vanguard");
            Assert.AreEqual(AbilitySynergyKind.MarkAndBreach, markBreach.Kind);
            Assert.Greater(markBreach.CooldownRebateSec, 0f);

            AbilitySynergyOutcome bastionTriage = AbilitySynergyResolver.EvaluatePair("op_aegis", "op_pulse");
            Assert.AreEqual(AbilitySynergyKind.BastionTriage, bastionTriage.Kind);
            Assert.Greater(bastionTriage.BonusSquadOvershield, 0f);

            SquadCompositionBonus fullSquad = SquadCompositionEvaluator.EvaluateTeam(
                new[] { "op_vanguard", "op_phantom", "op_aegis", "op_pulse" });
            Assert.IsTrue(fullSquad.IsFullCoreSquad);
            Assert.Greater(fullSquad.ObjectiveUltimateBonusMultiplier, 1.1f);
            Assert.Greater(fullSquad.StabilizeAndBeaconRadiusBonus, 0f);
            Assert.Greater(fullSquad.MarkDurationBonusSec, 0f);
        }

        [Test]
        public void WeaponCadenceState_SupportsReloadCancelRhythmReloadAndHeatVent()
        {
            var catalog = new DefaultCatalogRegistry();
            catalog.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9);
            ResolvedWeaponStats stats = WeaponStatResolver.Resolve(ar9);
            WeaponHandlingProfile profile = WeaponHandlingResolver.Resolve(stats);

            var cadence = new WeaponCadenceState();
            cadence.BeginReload(stats.ReloadDurationSec);
            cadence.Tick(stats.ReloadDurationSec * 0.30f);
            Assert.IsTrue(cadence.TryCancelReload(profile));
            Assert.IsFalse(cadence.IsReloading);

            // Rhythm reload sweet spot test
            cadence.BeginReload(stats.ReloadDurationSec);
            cadence.Tick(stats.ReloadDurationSec * 0.56f);
            Assert.AreEqual(ReloadAttemptOutcome.RhythmPerfect, cadence.TryTriggerRhythmReload(profile));
            Assert.IsFalse(cadence.IsReloading);
            Assert.IsTrue(cadence.HasRhythmBonus);

            // Heat vent overheat & cooling
            Assert.IsTrue(cadence.AddHeatFromShot(1.0f));
            Assert.IsTrue(cadence.IsOverheated);
            Assert.IsFalse(cadence.CanFireNow);
            cadence.Tick(WeaponCadenceState.OverheatPenaltyLockSec + 0.1f);
            Assert.IsFalse(cadence.IsOverheated);
            Assert.IsTrue(cadence.CanFireNow);
        }

        [Test]
        public void MidMatchModSwapRules_EnforcesStationCombatCooldownAndScrapGates()
        {
            var catalog = new DefaultCatalogRegistry();
            catalog.TryGetWeapon("wpn_ar9_pulse", out WeaponDefinition ar9);
            catalog.TryGetMod("sig_ar9_ricochet", out WeaponAttachmentMod ricochet);

            MidMatchModSwapResult deniedFar = MidMatchModSwapRules.ValidateSwap(
                ar9, ricochet, isAtModStationOrSpawn: false, secondsSinceLastCombat: 10f,
                remainingSwapCooldownSec: 0f, availableMatchScrap: 100, isModUnlocked: true);
            Assert.IsFalse(deniedFar.IsAllowed);
            Assert.AreEqual(MidMatchModSwapDenialReason.NotAtModStationOrSpawn, deniedFar.DenialReason);

            MidMatchModSwapResult deniedScrap = MidMatchModSwapRules.ValidateSwap(
                ar9, ricochet, isAtModStationOrSpawn: true, secondsSinceLastCombat: 5f,
                remainingSwapCooldownSec: 0f, availableMatchScrap: 10, isModUnlocked: true);
            Assert.IsFalse(deniedScrap.IsAllowed);
            Assert.AreEqual(MidMatchModSwapDenialReason.InsufficientScrap, deniedScrap.DenialReason);

            MidMatchModSwapResult allowed = MidMatchModSwapRules.ValidateSwap(
                ar9, ricochet, isAtModStationOrSpawn: true, secondsSinceLastCombat: 5f,
                remainingSwapCooldownSec: 0f, availableMatchScrap: 50, isModUnlocked: true);
            Assert.IsTrue(allowed.IsAllowed);
            Assert.AreEqual(MidMatchModSwapRules.SignatureSlotSwapScrapCost, allowed.ScrapCostCharged);
            Assert.Greater(allowed.ChannelDurationSec, 0f);
        }

        [Test]
        public void CombatFeedbackBus_PublishesAndDrainsEventsCleanly()
        {
            var bus = new CombatFeedbackBus();
            int liveCallbacks = 0;
            bus.HitPublished += _ => liveCallbacks++;

            bus.PublishHit(new HitFeedbackEvent(0, 4, CombatHitCategory.Headshot, 15f, 25f, true, false, false, CoreVector3.Zero));
            bus.PublishPing(new TeamPingEvent(0, TeamId.Alpha, TeamPingCategory.EnemySpotted, new CoreVector3(5f, 0f, 8f), "Flank", 12.5f));

            Assert.AreEqual(1, liveCallbacks);
            Assert.AreEqual(1, bus.PendingHitCount);
            Assert.AreEqual(1, bus.PendingPingCount);

            var hits = new List<HitFeedbackEvent>();
            bus.DrainHits(hits);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(0, bus.PendingHitCount);
        }
    }
}
