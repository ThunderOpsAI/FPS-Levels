# CONTEXT.md — Vanguard Breach Graphics Context

**Engine:** Unity 6 (6000.0.85f2), URP 17.4, Render Graph. **Platform:** Android landscape, arm64, IL2CPP.
**Game:** 4v4 hero TDM, 3–5 min matches, 4 operators (Vanguard, Phantom, Aegis, Pulse), 6 weapons, 2 arenas, sci-fi tactical tone. Built on the Unity FPS Microgame (`fps.Game`, `fps.Gameplay`, `fps.AI`, `fps.UI`).

## Visual goals
- Readability first: teams, enemies, and projectiles must be instantly clear at small phone size.
- Distinct look per operator (silhouette + accent colour) and per arena (palette, lighting mood).
- Polished "premium mobile shooter" feel: strong lighting, contrast, clean materials, satisfying VFX.

## Where graphics live
| Area | Location |
|---|---|
| Pipeline assets / post-FX | `Assets/Rendering` (`Default_PipelineAsset*`, `PostProcessingProfile`) |
| Custom shaders | `Assets/Shaders` (ArenaTrim, HoloBarrier, SilhouetteHighlight, WeaponSurface) |
| Character art | `Assets/Art/Characters` |
| Weapons | `Assets/WeaponArmory` |
| Scenes | `Assets/Scenes` |
| Visual code | `FPS.View.Art`, `FPS.View.Feel`, `FPS.View.UI` assemblies |
| Art tests | `FPS.Tests.Art.Editor` |

## Mobile constraints
- 60 fps target mid-range; 30 fps floor on low-end.
- Single main directional light with shadows; baked lighting + light probes for everything else; reflection probes for metals.
- SRP Batcher compatible shaders, few variants, half precision where possible.
- ASTC textures, atlased materials, mesh LODs, particle overdraw kept low.
- Post-FX: lightweight only (tonemapping, subtle bloom, colour grading, vignette); no SSAO/DoF by default; render scale and quality tiers configurable.
- Maintain a quality-tier system (Low/Medium/High) so improvements degrade gracefully.

## Improvement areas (in order)
1. Lighting & atmosphere: baked GI, skybox/fog, light probes, per-arena mood.
2. Materials & shaders: PBR consistency, emissive accents, team colours, trim/detail.
3. Post-processing & colour grading.
4. VFX: muzzle flashes, tracers, impacts, explosions, ability effects, hit feedback.
5. Characters & weapons: materials, silhouettes, rim/outline readability, first-person weapon look.
6. Arena art: props, decals, dressing, detail density within budget.
7. UI polish: HUD clarity, icons, consistent style (touch-friendly).
8. Performance profiling and quality tiers.

## Constraints
- `FPS.Core` stays engine-free. Do not alter gameplay logic, stats, NavMesh, or networking.
- Verify by Game-view screenshots and Profiler/Frame Debugger numbers, not assumption.
