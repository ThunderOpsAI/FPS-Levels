# AGENTS.md — Vanguard Breach (Graphics Quality Focus)

**Current and only focus: drastically improve visual quality on Android (Unity 6, URP).** Gameplay, netcode, and monetization are out of scope unless a visual change breaks them.

Read first: `./CONTEXT.md`.

## Rules
1. Work in small, verifiable passes (lighting -> materials -> post-FX -> VFX -> characters/weapons -> UI). Finish and verify one before the next.
2. Mobile budget is a hard constraint: target 60 fps on a mid-range Android device (Adreno 610-class / Mali-G57), ~100 draw-call batches, no realtime shadows beyond the main light's single cascade pair, no per-pixel additional-light spam (max 2 per object).
3. Prefer baked/cheap solutions: baked GI + light probes, reflection probes, SRP Batcher-compatible shaders, GPU instancing, texture atlases, ASTC compression, LODs.
4. Do not modify `FPS.Core` (pure C#, no UnityEngine). Visual code belongs in `FPS.View.*` assemblies, shaders in `Assets/Shaders`, pipeline assets in `Assets/Rendering`.
5. Keep the URP Render Graph path valid (Unity 6). No deprecated `OnRenderImage` / legacy post-processing.
6. Never remove existing gameplay components to achieve a look. Don't change gameplay stats, hitboxes, or NavMesh.
7. Keep Android baseline: minSdk 26, target/compile 36, IL2CPP arm64-v8a, 16 KB alignment.
8. Existing custom shaders (`VanguardArenaTrim`, `VanguardHoloBarrier`, `VanguardSilhouetteHighlight`, `VanguardWeaponSurface`) should be improved or replaced consistently, not duplicated.
9. After each pass: compile with zero errors, run EditMode tests (`FPS.Tests.Art.Editor` at minimum), and report before/after and measured cost.
10. No placeholder claims: state only what you actually verified.

## Definition of done (per pass)
- Visibly better in a Game-view screenshot compared with the previous state.
- No new compile errors/warnings; tests pass.
- Stays within the mobile budget above (note any trade-off).
