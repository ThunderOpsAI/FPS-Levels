> **This README describes the separate Three.js web prototype ("FPS Levels"), not the Unity game.**
> The Unity game docs are `AGENTS.md`, `CONTEXT.md` and `docs/ASSET_SPEC.md`.

# Handoff: FPS Levels — Visual Overhaul (Phase 4+)

**Repo:** `ThunderOpsAI/FPS-Levels` (`React 19 + TypeScript + Three.js r172 + Vite`)  
**Status:** Phases 1, 2, and 3 are **complete, approved, and verified** (`npm run lint` and `npm run build` pass with 0 errors).

---

## Completed Phases

### Phase 1 — Asset Pipeline (`src/game/assets/AssetManager.ts`)
- `AssetManager` using `GLTFLoader`, `DRACOLoader`, `MeshoptDecoder`, `KTX2Loader`, and `SkeletonUtils.clone`.
- `public/assets/manifest.json` (`{ "version": 1, "assets": {} }`) + `/public/assets/{weapons,characters,vehicles,props,buildings,textures}`.
- `preload(onProgress)` wired in `src/App.tsx` to `src/components/AssetLoadingBar.tsx` in `StartScreen.tsx` and `MissionBriefing.tsx`.
- `validateAssetScene()` checks required node names per asset category; `resolveOrFallback()` degrades to existing procedural factories if a GLB is missing or fails.

### Phase 2 — Rendering Pipeline (`src/game/rendering/` + `FpsEngine.ts`)
- **Per-Mission HDRI IBL:** `MissionEnvironmentManager` (`src/game/rendering/MissionEnvironment.ts`) replaces `RoomEnvironment` with per-mission PMREM environments (`mission_01` urban dusk, `mission_02` arctic overcast, `mission_03` desert noon) and blends `scene.environmentIntensity` with time-of-day and weather without altering gameplay/AI fog or visibility.
- **Cascaded Shadow Maps:** `CSM` (`three/addons/csm/CSM.js`, 3 cascades, `practical` split, `lightMargin: 80`, `shadowBias: -0.0005`, `shadowNormalBias: 0.02`) with single-map fallback on `low` tier.
- **Post-Processing:** `PostProcessingPipeline` (`src/game/rendering/PostProcessingPipeline.ts`) with `EffectComposer`, `RenderPass`, `GTAOPass` (High/Ultra), selective `UnrealBloomPass` (threshold `0.88`), per-mission color-grade + vignette + damage-driven chromatic aberration (`ShaderPass`), `SMAAPass`, and `OutputPass`.
- **Quality Tiers & Adaptive Scaler:** `QualitySettings.ts` (`low`/`medium`/`high`/`ultra` saved to `localStorage`, hardware auto-detect, `AdaptiveResolutionScaler` targeting 60 fps / `16.67 ms`) wired to `MenuOverlays.tsx` and `App.tsx`.

### Phase 3 — PBR Material System (`src/game/rendering/PbrMaterialSystem.ts` + `src/game/textures.ts`)
- `derivePbrSetFromCanvas()` procedurally derives tangent-space `normalMap` and ORM-packed (`R=AO, G=Roughness, B=Metalness`) `DataTexture`s for all 43 surface textures in `LevelTextures`.
- `loadKtx2PbrSet()` loads `/assets/textures/<id>/{albedo,normal,orm}.ktx2` with procedural fallback.
- `applyPbrShaderEnhancements()` (`onBeforeCompile`) adds world-space macro-variation, wet-surface response (`coastal_fog` / `siberian_blizzard`), and arctic snow accumulation on up-facing normals (`mission_02`), driven by `pbrUniforms` in `FpsEngine.ts`.
- `createTrimSheetMaterial()` provides a modular building trim-sheet material (`textures.trimSheetMaterial`), and `textures.gpuMemoryMB` reports GPU texture memory.

---

## Next Step: Phase 4
- **Do not modify gameplay** (weapon stats, enemy HP/damage/AI, hitboxes, collision, level layout, keybinds, mission logic).
- **Keep every exported function signature and rig interface intact** (`WeaponRig`, `EnemyRig`, `SquadAllyRig`, etc.) with automatic fallback to procedural models.
- **Verify** `npm run lint` (`tsc --noEmit`) and `npm run build` (`vite build`) pass with zero errors after changes.
