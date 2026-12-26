# AGENTS.md - Near-future FPS (working title TBD, codename "Vanguard Breach")

**Current focus:** make the game look dramatically better on Android (Unity 6, URP) and bring the new near-future art set into it: firearms, melee, grenades, tactical gear, enemy robots and operators. Gameplay, netcode and monetisation are out of scope unless a visual change breaks them.

> **Multiplayer maps workstream.** For tasks under `docs/MAPS_SPEC.md`, gameplay changes in `FPS.Core.Match`, `FPS.View.Integration` and `FPS.View.UI` are approved, limited to items B1 to B12 and B14 and the systems in that spec. Weapon stats, operator abilities, Story mode, `MainScene` and netcode stay out of scope.

**Working title:** not decided yet (setting is near-future, around 2046). Code identifiers keep `Vanguard` / `VanguardBreach` until a rename pass is explicitly approved. Do not rename namespaces, shaders or prefabs on your own.

## Read first, in this order
1. `CONTEXT.md` - what exists, where it lives, what is known to be missing.
2. `docs/ASSET_SPEC.md` - the conventions every imported asset must follow.
3. `docs/ASSET_STATUS.md` - what is actually done per asset. Update only with verified statuses.
4. `docs/AGENT_PITFALLS.md` - mistakes already made (asmdef refs, namespaces, test scene leaks). Read before touching code or tests.
5. For a 3D asset task: `new skills/3d-asset-generation/SKILL.md` and its `references/`.

## This repo holds more than one thing
- **Unity game (repo root: `Assets/`, `Packages/`, `ProjectSettings/`)** - THE GAME. Every rule below applies here.
- **Web prototype (Three.js: `src/`, `public/`, `package.json`, `README.md`, `HANDOFF_PHASE4.md`)** - a separate prototype. Do not edit it while working on the Unity game, and do not apply its docs to Unity.
- **`Tools/`** - Blender and Hunyuan scripts for the asset pipeline.
- **`new skills/`** - agent skill sources. Not game content. Do not import into Unity.
- **`docs/`** - project docs and third-party licence copies.
- **Do not create or restore** a nested Unity project (an old `fps levels/` template folder existed; it is not the game).

## Rules for every pass
1. Work in small passes, in this order: characters and weapons, then arena materials and lighting, then VFX, then UI polish, then post-processing, then LOD and performance.
2. Mobile first: mid-range Android at 60 fps is the budget. Prefer baked and cheap over realtime and expensive.
3. Keep gameplay code intact. Visual code lives in `FPS.View.*`. Editor tools live in `Assets/Scripts/Editor` (assembly `FPS.Editor`). Do not modify `FPS.Core` for art work.
4. Shaders must be URP, SRP Batcher compatible, and Render Graph friendly. Improve the existing shaders (for example `VanguardBreach/URP/WeaponSurface`) instead of duplicating them.
5. Android baseline as currently configured in ProjectSettings: IL2CPP, minSdk 25, targetSdk automatic. Older notes said minSdk 26, target 36, arm64 only and 16 KB alignment. Those were NOT verified. Do not change these settings; report any mismatch instead.
6. After every pass: make sure the project compiles, run the EditMode tests (at minimum `FPS.Tests.Art.Editor`), and report what you ran.
7. Never leave placeholder art or fake data and call it done. If something is unverified, say UNVERIFIED.

## Rules for imported assets (3D generation pipeline)
8. Follow `docs/ASSET_SPEC.md` for scale, forward axis, pivots, empties, budgets, textures and prefab paths.
9. Never overwrite or delete a source PNG or a raw generator output. Write new files with new names. Re-rolls go in `_rerolls/`.
10. Statuses (Generated, Reviewed, Cleaned, Reduced, Textured, Imported, Prefabbed, Integrated, Runtime-verified, Performance-verified) may be claimed only with evidence: a file path, a Unity Console line, a test result or a screenshot. A Blender export is not an import. A prefab is not integration.
11. Do not edit `DefaultCatalogRegistry.cs`, `OperatorRegistry.cs`, stats, hitboxes, abilities or AI for art tasks. Melee, grenades, tactical gear and enemy robots have NO catalog entries yet, so they stay prefab-only.
12. If Unity cannot be run from your environment, say exactly why, write the editor script anyway, and give the user a numbered manual checklist. Earlier agent runs reported the Unity CLI blocked ("no Pipeline package").
13. Licence: Hunyuan3D-2 outputs are PROTOTYPE assets until the licence is reviewed (see `docs/third-party-licenses/Hunyuan3D-2/README.md`). Never accept licence terms on the user's behalf. The planned release is Australia only; do not add builds or features targeting the EU, UK or South Korea.
14. Do not commit `node_modules/`, `dist/`, `Library/`, `Temp/`, `*.slnx` or Blender backup files (see `.gitignore`).

## Definition of done for one asset pass
- Files created (exact paths), what was checked, what is still unverified.
- `docs/ASSET_STATUS.md` updated for exactly the assets touched.
- Unity Console clean for the touched assets, or the errors listed.
- One next action, not a menu.
