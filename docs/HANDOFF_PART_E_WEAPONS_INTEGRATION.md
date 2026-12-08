# Handoff: Part E - Wire Firearms Into Gameplay (6 weapons)

**Date:** 2026-12-09
**Repo:** `C:\Users\james\Documents\Workspace\01_Projects\android-games\games\fps-levels`
**Branch / HEAD:** `main` @ `e1830b4` (Part D pushed).

Read first: `docs/ASSET_SPEC.md`, `docs/ASSET_STATUS.md`, `AGENTS.md`, `CONTEXT.md`.

## Roadmap Order (Updated 2026-12-09)
- **Part A (DONE):** Firearms 3D import & prefabs (6 items)
- **Part B (DONE):** Melee 3D import & prefabs (4 items, `a4864e4`)
- **Part C (DONE):** Grenades 3D import & prefabs (5 items, `48d22f1`)
- **Part D (DONE):** Tactical Equipment 3D import & prefabs (5 items, `e1830b4`)
- **Part E (THIS HANDOFF):** Wire the 6 Firearms into live gameplay (`FPS.View.*` viewmodel, weapon switching, `Muzzle` empty for muzzle flash / tracer origin)
- **Part F (NEXT):** Wire Melee (4), Grenades (5), and Tactical Equipment (5) into gameplay (catalog entries + equip / throw / deploy visuals)
- **Part G (AFTER F):** Enemy Robots 3D generation, import & prefabs (3 items: `enm_swarm_drone`, `enm_hound`, `enm_overwatch_node`)

## Scope of Part E (6 Firearms)
All 6 firearms are already registered in `Assets/Scripts/Core/Catalog/DefaultCatalogRegistry.cs` and prefabbed at `Assets/Resources/Weapons/<id>.prefab` with a `Muzzle` empty child:

1. `wpn_ar9_pulse` — AR-9 Pulse Rifle
2. `wpn_vectork_smg` — Vector-K SMG
3. `wpn_breacher12_shotgun` — Breacher-12
4. `wpn_longbow_rail` — Longbow Railgun
5. `wpn_thumper_plasma` — Thumper GL
6. `wpn_magnum_sidearm` — Kestrel .44

## Implementation Goals
1. **First-person weapon viewmodel controller** in `FPS.View.*` (do not break `FPS.Core` or netcode):
   - Load `Assets/Resources/Weapons/<weaponId>.prefab` for the currently equipped weapon.
   - Attach to a first-person camera/hand socket with clean hip-fire offset, scale `(1,1,1)`, `+Z` forward, `+Y` up.
   - Swap cleanly when the player switches weapons (destroy/pool previous instance, no leaks).
2. **Muzzle socket wiring:**
   - Resolve the `Muzzle` child transform on the instantiated weapon prefab.
   - Route muzzle flash VFX and tracer/projectile visual spawn origins to `Muzzle.position` / `Muzzle.forward` (with safe fallback if missing).
3. **Verification:**
   - All EditMode tests pass (`FPS.Tests.Art.Editor`, `FPS.Tests.Core.Editor`, `FPS.Tests.FeelAndUi.Editor`, `FPS.Tests.Integration.Editor`).
   - PlayMode check in `MainScene`: all 6 weapons visibly render in first-person, orient forward, and fire VFX from the `Muzzle` tip with clean Console.
   - Update `docs/ASSET_STATUS.md` `Integr` column to `[x]` for all 6 firearms with evidence.
