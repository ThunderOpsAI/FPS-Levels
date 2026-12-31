using System.Collections.Generic;
using NUnit.Framework;
using Studio.Core.Foundation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VanguardBreach.View.Feel;
using VanguardBreach.View.UI;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace VanguardBreach.Tests.FeelAndUi
{
    [TestFixture]
    public sealed class FeelAndUiSmokeTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Reset();
        }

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
            ServiceLocator.Reset();
        }

        [Test]
        public void HudLayoutValidator_ClampsBoundsScaleOpacity_AndSnapsTo16PxGrid()
        {
            var profile = new HudLayoutProfile
            {
                profileId = "custom",
                snapToGrid = true,
                controls = new List<HudControlLayout>
                {
                    new HudControlLayout(HudControlId.FireButton, -0.40f, 1.50f, 0.25f, 1.80f, true),
                    new HudControlLayout(HudControlId.MoveStick, 0.50f, 0.50f, 2.40f, 0.05f, true)
                }
            };

            HudLayoutProfile validated = HudLayoutValidator.ValidateAndNormalize(profile);

            Assert.AreEqual(9, validated.controls.Count);

            HudControlLayout fire = validated.FindControl(HudControlId.FireButton);
            Assert.NotNull(fire);
            Assert.GreaterOrEqual(fire.normalizedX, HudLayoutValidator.MinNormalizedX);
            Assert.LessOrEqual(fire.normalizedY, HudLayoutValidator.MaxNormalizedY);
            Assert.AreEqual(HudLayoutValidator.MinScale, fire.scale, 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MaxOpacity, fire.opacity, 0.0001f);

            HudControlLayout move = validated.FindControl(HudControlId.MoveStick);
            Assert.NotNull(move);
            Assert.AreEqual(HudLayoutValidator.MaxScale, move.scale, 0.0001f);
            Assert.AreEqual(HudLayoutValidator.MinOpacity, move.opacity, 0.0001f);

            Vector2 snapped = HudLayoutValidator.SnapToGridNormalized(0.3333f, 0.4444f);
            float expectedPxX = Mathf.Round((0.3333f * 1920f) / 16f) * 16f;
            float expectedPxY = Mathf.Round((0.4444f * 1080f) / 16f) * 16f;
            Assert.AreEqual(expectedPxX / 1920f, snapped.x, 0.0001f);
            Assert.AreEqual(expectedPxY / 1080f, snapped.y, 0.0001f);
        }

        [Test]
        public void HudLayoutValidator_SaveLoadRoundTrip_WithMemorySaveService()
        {
            var saveService = new MemorySaveService();
            saveService.InitializeAsync().GetAwaiter().GetResult();

            HudLayoutProfile original = HudLayoutValidator.CreateDefaultPreset2();
            original.snapToGrid = false;
            original.fireMode = "ManualFire";
            HudControlLayout ability = original.FindControl(HudControlId.AbilityButton);
            ability.normalizedX = 0.71f;
            ability.normalizedY = 0.37f;
            ability.scale = 1.35f;
            ability.opacity = 0.62f;

            HudLayoutValidator.SaveProfile(saveService, original);
            HudLayoutProfile reloaded = HudLayoutValidator.LoadProfile(saveService);

            Assert.AreEqual("preset_2", reloaded.profileId);
            Assert.AreEqual("ManualFire", reloaded.fireMode);
            Assert.IsFalse(reloaded.snapToGrid);
            Assert.AreEqual(9, reloaded.controls.Count);

            HudControlLayout reloadedAbility = reloaded.FindControl(HudControlId.AbilityButton);
            Assert.NotNull(reloadedAbility);
            Assert.AreEqual(0.71f, reloadedAbility.normalizedX, 0.0001f);
            Assert.AreEqual(0.37f, reloadedAbility.normalizedY, 0.0001f);
            Assert.AreEqual(1.35f, reloadedAbility.scale, 0.0001f);
            Assert.AreEqual(0.62f, reloadedAbility.opacity, 0.0001f);
        }

        [Test]
        public void AutoFireCoordinator_Enforces100msAcquireDelay_ResetsOnLoss_AndSupportsManualOverride()
        {
            var go = new GameObject("AutoFireTest");
            _createdObjects.Add(go);
            AutoFireCoordinator coordinator = go.AddComponent<AutoFireCoordinator>();
            coordinator.EnsureInitialized();
            coordinator.SetLocalAffiliation(0);
            coordinator.ConfigureWeapon(38f, autoFireAllowed: true, acquireDelaySec: 0.10f);
            coordinator.SetFireMode(FireMode.AutoFire);

            var hostileInRange = new TargetAcquisitionInfo(true, targetAffiliation: 1, distanceMeters: 15f, hasLineOfSight: true);

            // At 50ms: still acquiring, must not fire yet.
            Assert.IsFalse(coordinator.Tick(0.05f, hostileInRange));
            Assert.IsFalse(coordinator.ShouldFireAuto);
            Assert.IsFalse(coordinator.IsTargetAcquired);

            // At 110ms total: target acquired and auto-fire triggers.
            Assert.IsTrue(coordinator.Tick(0.06f, hostileInRange));
            Assert.IsTrue(coordinator.ShouldFireAuto);
            Assert.IsTrue(coordinator.IsTargetAcquired);

            // Losing target resets acquisition timer immediately.
            var lostTarget = new TargetAcquisitionInfo(false, targetAffiliation: -1, distanceMeters: 0f, hasLineOfSight: false);
            Assert.IsFalse(coordinator.Tick(0.01f, lostTarget));
            Assert.AreEqual(0f, coordinator.AcquireElapsedSec, 0.0001f);
            Assert.IsFalse(coordinator.ShouldFireAuto);

            // Re-acquiring for only 50ms must not fire immediately.
            Assert.IsFalse(coordinator.Tick(0.05f, hostileInRange));
            Assert.IsFalse(coordinator.ShouldFireAuto);

            // Manual trigger override works even with no target.
            coordinator.SetManualFireHeld(true);
            Assert.IsTrue(coordinator.Tick(0.01f, lostTarget));
            Assert.IsTrue(coordinator.ShouldFire);

            // Switching to ManualFire disables auto-fire even when hostile target is held >100ms.
            coordinator.SetManualFireHeld(false);
            coordinator.SetFireMode(FireMode.ManualFire);
            Assert.IsFalse(coordinator.Tick(0.25f, hostileInRange));
            Assert.IsFalse(coordinator.ShouldFireAuto);
            Assert.IsFalse(coordinator.ShouldFire);

            coordinator.SetManualFireHeld(true);
            Assert.IsTrue(coordinator.Tick(0.01f, hostileInRange));
            Assert.IsFalse(coordinator.ShouldFireAuto);
            Assert.IsTrue(coordinator.ShouldFire);
        }

        [Test]
        public void TouchInputBridge_LeftSprintLock_RightAimAssist_AndUiGuard()
        {
            var go = new GameObject("TouchBridgeTest");
            _createdObjects.Add(go);
            TouchInputBridge bridge = go.AddComponent<TouchInputBridge>();
            bridge.HorizontalSensitivity = 1.0f;
            bridge.VerticalSensitivity = 1.0f;
            bridge.AimAssistStrength = 1.0f;

            // Touch over UI must be ignored.
            bridge.ProcessTouchSample(1, InputTouchPhase.Began, new Vector2(200f, 300f), 1920f, isOverUi: true);
            Assert.IsFalse(bridge.HasActiveMoveTouch);

            // Left zone touch & drag >85% of 120px stick radius triggers sprint lock.
            bridge.ProcessTouchSample(2, InputTouchPhase.Began, new Vector2(200f, 300f), 1920f, isOverUi: false);
            Assert.IsTrue(bridge.HasActiveMoveTouch);

            bridge.ProcessTouchSample(2, InputTouchPhase.Moved, new Vector2(200f, 360f), 1920f, isOverUi: false);
            Assert.IsFalse(bridge.IsSprinting);
            Assert.Greater(bridge.MoveInput.y, 0.4f);

            bridge.ProcessTouchSample(2, InputTouchPhase.Moved, new Vector2(200f, 415f), 1920f, isOverUi: false);
            Assert.IsTrue(bridge.IsSprinting);

            // Right zone swipe with aim-assist active slows LookDelta.
            bridge.ProcessTouchSample(3, InputTouchPhase.Began, new Vector2(1400f, 500f), 1920f, isOverUi: false);
            Assert.IsTrue(bridge.HasActiveAimTouch);

            bridge.BeginSimulatedFrame();
            bridge.SetAimAssistTargetActive(false);
            bridge.ProcessTouchSample(3, InputTouchPhase.Moved, new Vector2(1500f, 500f), 1920f, isOverUi: false);
            float normalDeltaX = bridge.LookDelta.x;

            bridge.BeginSimulatedFrame();
            bridge.SetAimAssistTargetActive(true);
            bridge.ProcessTouchSample(3, InputTouchPhase.Moved, new Vector2(1600f, 500f), 1920f, isOverUi: false);
            float assistedDeltaX = bridge.LookDelta.x;

            Assert.Greater(normalDeltaX, 0f);
            Assert.Greater(assistedDeltaX, 0f);
            Assert.Less(assistedDeltaX, normalDeltaX);
        }

        [Test]
        public void CombatJuiceFeedback_DispatchesSfxViaServiceLocator_AndUpdatesCurves()
        {
            var mockAudio = new MockAudioService();
            mockAudio.InitializeAsync().GetAwaiter().GetResult();
            ServiceLocator.Register<IAudioService>(mockAudio);

            var go = new GameObject("CombatJuiceTest");
            _createdObjects.Add(go);
            CombatJuiceFeedback juice = go.AddComponent<CombatJuiceFeedback>();

            juice.TriggerHitmarker(HitmarkerKind.Headshot);
            Assert.AreEqual(HitmarkerKind.Headshot, juice.ActiveHitmarker);
            Assert.AreEqual(CombatJuiceFeedback.SfxHitmarkerHeadshot, mockAudio.LastPlayedSfx);

            juice.TriggerDirectionalDamage(90f, 0.8f);
            Assert.AreEqual(1, juice.ActiveDamageArcs.Count);
            Assert.AreEqual(CombatJuiceFeedback.SfxDamageTaken, mockAudio.LastPlayedSfx);

            juice.TriggerFireKick(1.0f, 3.0f);
            juice.Tick(0.04f);
            Assert.Greater(juice.CurrentRecoilOffset, 0f);
            Assert.Greater(juice.CurrentFovOffsetDegrees, 0f);

            juice.Tick(0.50f);
            Assert.AreEqual(HitmarkerKind.None, juice.ActiveHitmarker);
            Assert.AreEqual(0f, juice.CurrentRecoilOffset, 0.0001f);
            Assert.AreEqual(0f, juice.CurrentFovOffsetDegrees, 0.0001f);
        }

        [Test]
        public void TdmHudBuilder_ConstructsValidAdaptiveCanvas_ScrollRect_AndNineWidgetsInBounds()
        {
            TdmHudRefs refs = TdmHudBuilder.BuildHud();
            _createdObjects.Add(refs.Canvas.gameObject);

            Assert.NotNull(refs.Canvas);
            Assert.NotNull(refs.CanvasScaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, refs.CanvasScaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1920f, 1080f), refs.CanvasScaler.referenceResolution);

            Assert.NotNull(refs.SettingsScrollRect);
            Assert.NotNull(refs.SettingsScrollRect.viewport);
            Assert.NotNull(refs.SettingsScrollRect.content);

            Assert.NotNull(refs.TouchInputBridge);
            Assert.NotNull(refs.AutoFireCoordinator);
            Assert.NotNull(refs.CombatJuiceFeedback);
            Assert.NotNull(refs.EditorController);

            Assert.AreEqual(9, refs.Widgets.Count);
            foreach (HudControlId controlId in HudLayoutValidator.AllControlIds)
            {
                Assert.IsTrue(refs.Widgets.TryGetValue(controlId, out DraggableHudWidget widget), $"Missing widget {controlId}");
                Assert.NotNull(widget);
                Assert.NotNull(widget.CurrentLayout);
                Assert.GreaterOrEqual(widget.CurrentLayout.normalizedX, HudLayoutValidator.MinNormalizedX);
                Assert.LessOrEqual(widget.CurrentLayout.normalizedX, HudLayoutValidator.MaxNormalizedX);
                Assert.GreaterOrEqual(widget.CurrentLayout.normalizedY, HudLayoutValidator.MinNormalizedY);
                Assert.LessOrEqual(widget.CurrentLayout.normalizedY, HudLayoutValidator.MaxNormalizedY);
                Assert.GreaterOrEqual(widget.CurrentLayout.scale, HudLayoutValidator.MinScale);
                Assert.LessOrEqual(widget.CurrentLayout.scale, HudLayoutValidator.MaxScale);
                Assert.GreaterOrEqual(widget.CurrentLayout.opacity, HudLayoutValidator.MinOpacity);
                Assert.LessOrEqual(widget.CurrentLayout.opacity, HudLayoutValidator.MaxOpacity);
            }

            // Verify 0.50s long-press threshold on DraggableHudWidget in Edit Mode.
            refs.EditorController.EnterEditMode();
            DraggableHudWidget fireWidget = refs.Widgets[HudControlId.FireButton];
            Assert.IsTrue(fireWidget.IsEditModeEnabled);

            fireWidget.OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.IsTrue(fireWidget.IsSelected);
            Assert.IsTrue(fireWidget.SelectionRingImage.enabled);
            Assert.IsFalse(fireWidget.IsDragging);

            fireWidget.AdvanceHoldTimer(0.25f);
            Assert.IsFalse(fireWidget.IsDragging);

            fireWidget.AdvanceHoldTimer(0.26f);
            Assert.IsTrue(fireWidget.IsDragging);

            fireWidget.OnPointerUp(new PointerEventData(EventSystem.current));
            Assert.IsFalse(fireWidget.IsDragging);
        }

        [Test]
        public void TraversalJuiceFeedback_TriggersClimbMantleJumpPadAndHazardPulse_WithAudioDispatch()
        {
            var mockAudio = new MockAudioService();
            mockAudio.InitializeAsync().GetAwaiter().GetResult();
            ServiceLocator.Register<IAudioService>(mockAudio);

            var go = new GameObject("TraversalJuiceTest");
            _createdObjects.Add(go);
            TraversalJuiceFeedback traversal = go.AddComponent<TraversalJuiceFeedback>();

            traversal.TriggerClimbRungTick(1.0f);
            Assert.AreEqual(1, traversal.ClimbRungTickCount);
            Assert.AreEqual(TraversalJuiceFeedback.SfxClimbRungTick, mockAudio.LastPlayedSfx);
            traversal.Tick(0.04f);
            Assert.Greater(traversal.CurrentClimbBobOffset, 0f);

            traversal.TriggerMantleVault(isVault: true, strength: 1.0f);
            Assert.AreEqual(TraversalJuiceFeedback.SfxMantleVaultSurge, mockAudio.LastPlayedSfx);
            traversal.Tick(0.08f);
            Assert.Less(traversal.CurrentMantleDipOffset, 0f);
            traversal.Tick(0.14f);
            Assert.Greater(traversal.CurrentMantleDipOffset, 0f);

            traversal.TriggerJumpPadLaunch(1.2f, 6.0f);
            Assert.AreEqual(TraversalJuiceFeedback.SfxJumpPadLaunch, mockAudio.LastPlayedSfx);
            traversal.Tick(0.06f);
            Assert.Greater(traversal.CurrentJumpPadBurstOffset, 0f);
            Assert.Greater(traversal.CurrentTraversalFovOffsetDegrees, 0f);

            traversal.SetHazardZoneActive(true, 0.9f);
            Assert.IsTrue(traversal.IsHazardZoneActive);
            Assert.AreEqual(TraversalJuiceFeedback.SfxHazardZonePulse, mockAudio.LastPlayedSfx);
            traversal.Tick(0.10f);
            Assert.Greater(traversal.HazardPulseAlpha01, 0f);

            traversal.SetHazardZoneActive(false);
            traversal.Tick(1.00f);
            Assert.IsFalse(traversal.IsHazardZoneActive);
            Assert.AreEqual(0f, traversal.CurrentClimbBobOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentMantleDipOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.CurrentJumpPadBurstOffset, 0.0001f);
            Assert.AreEqual(0f, traversal.HazardPulseAlpha01, 0.0001f);
        }

        [Test]
        public void Level1SectorHud_UpdatesSectorProgress_AndTraversalPromptsWithoutBlockingCenterCrosshair()
        {
            TdmHudRefs refs = TdmHudBuilder.BuildHud();
            _createdObjects.Add(refs.Canvas.gameObject);

            Assert.NotNull(refs.TraversalJuiceFeedback);
            Assert.NotNull(refs.SectorHudController);
            Assert.NotNull(refs.TraversalPromptRoot);
            Assert.NotNull(refs.TraversalPromptText);
            Assert.NotNull(refs.SectorProgressRoot);
            Assert.NotNull(refs.SectorProgressText);
            Assert.NotNull(refs.SectorHintText);

            // Prompt starts hidden and never blocks center crosshair (anchorMax.y < 0.5).
            Assert.IsFalse(refs.SectorHudController.IsPromptVisible);
            RectTransform promptRt = refs.TraversalPromptRoot.GetComponent<RectTransform>();
            Assert.Less(promptRt.anchorMax.y, 0.5f);
            Assert.IsFalse(refs.TraversalPromptRoot.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(refs.TraversalPromptText.raycastTarget);

            // Sector panel stays above center crosshair (anchorMin.y > 0.5).
            RectTransform sectorRt = refs.SectorProgressRoot.GetComponent<RectTransform>();
            Assert.Greater(sectorRt.anchorMin.y, 0.5f);
            Assert.IsFalse(refs.SectorProgressRoot.GetComponent<Image>().raycastTarget);

            // Verify 6-sector readout and clamping.
            refs.SectorHudController.SetSectorProgress(4, 6, "USE JUMP PAD TO UPPER CATWALK");
            Assert.AreEqual(4, refs.SectorHudController.CurrentSector);
            Assert.AreEqual("SECTOR 4/6", refs.SectorProgressText.text);
            Assert.AreEqual("USE JUMP PAD TO UPPER CATWALK", refs.SectorHintText.text);

            refs.SectorHudController.SetSectorProgress(99, 6, "EXTRACTION");
            Assert.AreEqual(6, refs.SectorHudController.CurrentSector);
            Assert.AreEqual("SECTOR 6/6", refs.SectorProgressText.text);

            // Verify context-sensitive prompts & hazard warning.
            refs.SectorHudController.ShowTraversalPrompt(Level1SectorHudController.PromptClimbLadder);
            Assert.IsTrue(refs.SectorHudController.IsPromptVisible);
            Assert.IsFalse(refs.SectorHudController.IsHazardPromptActive);
            Assert.AreEqual("[F] CLIMB LADDER", refs.TraversalPromptText.text);

            refs.SectorHudController.ShowTraversalPrompt(Level1SectorHudController.PromptHazardZone, isHazardWarning: true);
            Assert.IsTrue(refs.SectorHudController.IsPromptVisible);
            Assert.IsTrue(refs.SectorHudController.IsHazardPromptActive);
            Assert.AreEqual("HAZARD ZONE", refs.TraversalPromptText.text);

            refs.SectorHudController.HideTraversalPrompt();
            Assert.IsFalse(refs.SectorHudController.IsPromptVisible);
        }

        [Test]
        public void SectorHud_TraversalPrompt_IsTappableWhenInteractive_AndIgnoredForHazardWarnings()
        {
            TdmHudRefs refs = TdmHudBuilder.BuildHud();
            int tapCount = 0;
            refs.SectorHudController.OnPromptTapped += () => tapCount++;

            refs.SectorHudController.ShowTraversalPrompt("[TAP] OPEN BLAST DOOR", isHazardWarning: false);
            refs.SectorHudController.TriggerPromptTapForTest();
            Assert.AreEqual(1, tapCount, "Tapping an interactive prompt banner must fire OnPromptTapped.");

            refs.SectorHudController.ShowTraversalPrompt(Level1SectorHudController.PromptHazardZone, isHazardWarning: true);
            refs.SectorHudController.TriggerPromptTapForTest();
            Assert.AreEqual(1, tapCount, "Tapping a hazard warning banner must not fire OnPromptTapped.");
        }
    }
}
