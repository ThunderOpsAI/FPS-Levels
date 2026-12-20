# Handover — Vanguard Breach (2026-12-20)

## Current State
- **Branch:** `main`
- **Unity Version:** `6000.0.85f2` (`C:\Program Files\Unity 6000.0.85f2\Editor\Unity.exe`)
- **Last EditMode Batchmode Test Run (2026-12-20):** 0 `error CS` compile errors; **42 / 45 tests passed**.
  - `FPS.Tests.FeelAndUi.Editor`: **13 / 13 PASSED** (`WeaponStatPanelFormatterTests`, `Level1ObjectivePresenterTests`)
  - `FPS.Tests.Integration.Editor`: **16 / 17 PASSED** (`Level1SectorDressingTests`, `AdsAndConsentTests` passed; 1 failure: `IntegrationSmokeTests.BootScene_ButtonsSerializePersistentListeners_IncludingSoloStoryMode`)
  - `FPS.Tests.Art.Editor`: **13 / 15 PASSED** (2 pre-existing failures: `MainSceneBakedGeometryTests.MainScene_IncompleteBakedGeometry_BuildsFourCollidablePerimeterWalls`, `ArtBuilderSmokeTests.Level1SectorLighting_AppliesDistinctMoodAndFogForAllFourSectors`)

## Completed Today
1. **Loadout Screen & Stats (Read-Only):**
   - `Assets/Scripts/View/UI/WeaponStatPanelFormatter.cs` — formats ROF (RPM), Damage, Range, Accuracy, Recoil, Magazine Size (`"N/A"` fallback).
   - `Assets/Scripts/View/Integration/CharacterLoadoutSelectionScreen.cs` — 6 stat bars + `SUPPLY AD` rewarded placement button (fixed duplicate `_rateValueText` / `_rangeValueText` fields).
2. **Main Menu & Loading Overlay:**
   - `Assets/Scripts/View/UI/MainMenuUpgradeController.cs` & `Assets/Scripts/View/UI/LoadingScreenOverlay.cs` wired in `StudioBootstrap.cs`.
3. **Level 1 Content, Dressing, Roof & Lighting:**
   - `Assets/Scripts/View/UI/Level1ContentTable.cs` & `Level1ObjectivePresenter.cs` — 6 blueprint-aligned sectors (`cp_entry_trench` → `cp_extraction_dock`), zero hardcoded strings.
   - `Assets/Scripts/View/Integration/Level1SectorDressingBuilder.cs` — 23 non-colliding `env_*` props (22,464 tris, shared `M_ArenaModular`, 0 extra realtime lights).
   - `Assets/Scripts/View/Integration/ArenaLevelBuilder.cs` — added `BuildLevelOneRoofAndSupports` (ceiling bays, wings, cross rafters, 16 deck support pillars) and `EnsureArenaReflectionProbe` + brighter Trilight ambient.
   - `Assets/Shaders/VanguardWeaponSurface.shader` — added ambient IBL fallback + viewmodel rim/fill term.
   - `Assets/Scripts/View/UI/TdmHudBuilder.cs` & `Level1SectorHudController.cs` — added `ObjectiveBeatText` wired to `Level1ObjectivePresenter`.
4. **Ads Scaffolding (LevelPlay):**
   - `Assets/Scripts/View/Integration/Ads/` (`IAdService.cs`, `NoOpAdService.cs`, `LevelPlayAdService.cs` behind `#if UNITY_SERVICES_LEVELPLAY`, `AdMediationConfig.cs`).
   - Package not yet added to `Packages/manifest.json` (manual step: add `"com.unity.services.levelplay": "9.7.1"` after verifying in Package Manager).

## Open Issues / UNVERIFIED
1. **4 Unity Editor Console errors** reported by user on close (UNVERIFIED — batchmode showed 0 `error CS`; capture exact Console text tomorrow).
2. **PlayMode visuals** for the 23:25 roof, gun lighting, and HUD objective text edits are UNVERIFIED.
3. **3 failing EditMode tests** listed above (`BootScene_ButtonsSerializePersistentListeners_IncludingSoloStoryMode`, `MainSceneBakedGeometryTests`, `Level1SectorLighting_AppliesDistinctMoodAndFogForAllFourSectors`).
4. **A-posed / floating enemies** observed in earlier PlayMode screenshots (not yet investigated).

## Tomorrow's First Step
1. Open Unity 6000.0.85f2, copy the exact 4 Console errors, and fix them first.
2. Enter PlayMode on `MainScene` (Story Mission 0) and verify roof coverage, weapon lighting, and HUD objective text.
3. Fix the 3 failing EditMode tests and investigate enemy A-pose / floating spawns.
