# CONTEXT.md - project snapshot

Last verified against the repo on 2026-12-11. Anything marked (verify) was reported by earlier agent runs and not re-checked.

## What this is
A near-future 4v4 hero-based tactical shooter for Android, built in Unity 6 (`6000.0.85f2`) with URP 17.4. The repo is called `FPS-Levels`; the Unity `productName` is still "FPS Game"; docs and code use "Vanguard Breach". **The final title is not decided** (near-future setting, around 2046). Treat all three names as the same Unity project.

The game already has an operator roster with abilities, a weapon catalog, bot opponents and a main arena scene. This phase is about visuals and the asset pipeline, not gameplay.

## Naming map
| Name | Where it appears | Means |
|---|---|---|
| FPS-Levels / FPS Levels | GitHub repo, web prototype README | repo name; the web prototype |
| FPS Game | Unity ProjectSettings productName, old `.slnx` | the Unity project (template default name) |
| Vanguard Breach | AGENTS/CONTEXT, shader and namespace prefixes, licence note | working codename of the Unity game |
| (title TBD, ~2046) | not in the repo yet | the near-future title it is becoming |

## Where things live (Unity project)
| Path | What |
|---|---|
| `Assets/Scripts/Core/` | gameplay core (`FPS.Core`). Do not touch for art. |
| `Assets/Scripts/Core/Catalog/DefaultCatalogRegistry.cs` | weapon catalog (6 weapons) + equipment catalog (4 melee, 5 grenades, 5 tacticals; `TUNING-UNVERIFIED`) |
| `Assets/Scripts/Core/Catalog/OperatorRegistry.cs` | operator catalog (10 operators, abilities, accent colours, `modelPrefabPath`) |
| `Assets/Scripts/Editor/` | editor tools: `VanguardOperatorAssetSetup.cs`, `BootSceneGenerator.cs` |
| `Assets/Shaders/` | URP shaders, including `VanguardWeaponSurface` |
| `Assets/Art/Characters/ConceptArt/` | operator concept PNGs (7 of 10 exist) |
| `Assets/Art/Characters/RawModels/` and `Rigged/` | Vanguard pilot model and rigged FBX |
| `Assets/Art/Weapons/` | concept PNGs for weapons, melee, grenades, tactical, enemy robots |
| `Assets/Art/Weapons/3D weapon assets/` | generated 3D outputs (so far AR-9 only) |
| `Assets/Resources/Operators/` | operator prefabs (only `op_vanguard` exists) |
| `Assets/Resources/Weapons|Equipment/` | 6 firearm prefabs, 4 melee prefabs, 5 grenade prefabs, 5 tactical prefabs |
| `Assets/Scenes/` | `Boot` and `MainScene` (one arena scene found; an older note said two arenas, not verified) |
| `Tools/` | `generate_hunyuan_weapon.py` (accepts several `--input`), `prepare_weapon_mobile.py`, `rig_vanguard.py` (Vanguard paths hard-coded) |
| `docs/` | spec, status, third-party licences |

Assemblies: `FPS.Core`, `FPS.Editor`, `FPS.Online`, `FPS.View.Art`, `FPS.View.Feel`, `FPS.View.Integration`, `FPS.View.UI`, plus test assemblies (`FPS.Tests.Art.Editor` and others). The old Unity FPS Microgame assemblies (`fps.Game`, `fps.Gameplay`, `fps.AI`, `fps.UI`) are gone.

## Art inventory
- **Operators:** 10 in the registry. Concept art exists for 7 (Phantom, Vanguard, Aegis, Pulse, Marksman, Arctic, Commander). Missing: Breacher (05), Cyber Infiltrator (06), Urban Mercenary (08). One 3D prefab exists (`op_vanguard`); `OperatorViewLoader` falls back to `Operators/op_vanguard` for all operators until individual prefabs are added.
- **Weapons in the registry (6):** `wpn_ar9_pulse`, `wpn_vectork_smg`, `wpn_breacher12_shotgun`, `wpn_longbow_rail`, `wpn_thumper_plasma`, `wpn_magnum_sidearm`. All 6 prefabbed and wired (`FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`).
- **Melee (4), Grenades (5), Tactical (5):** All 14 prefabbed and wired in `DefaultCatalogRegistry.cs` (`TUNING-UNVERIFIED`), `ArenaEquipmentRuntime.cs`, `FirstPersonWeaponViewmodel.cs`, and `ArenaTouchControls.cs` (Unity compile & PlayMode pending). Enemy robots (3) remain concept-only.
- **Shader:** `VanguardBreach/URP/WeaponSurface` takes `_BaseMap`, `_BumpMap`, `_CamoMap` (mask: R = circuit/accent, G = panel, B = heat vent), `_AccentColor`, emission, and has heat, frost and burn states. Metallic and smoothness are plain values, so no roughness or metal map is needed.
- **Deployment:** `vercel.json` points to prebuilt `Builds/WebGL` with Brotli headers (Three.js `src/` retired from deploy, kept in repo).

## Asset pipeline in one line
Concept PNG (Gemini) -> `Tools/generate_hunyuan_weapon.py` (local Hunyuan3D-2mini, ~30 s per asset) -> Blender 5.3 cleanup and reduction -> textures -> Unity FBX import -> prefab. Details: `new skills/3d-asset-generation/` and `docs/ASSET_SPEC.md`.

## Constraints that matter
- Mid-range Android, 60 fps target. Budgets are in `docs/ASSET_SPEC.md` and are starting points until profiled on a device.
- GLB cannot be imported by Unity here (no glTF package installed). Use FBX.
- Hunyuan3D-2 licence: territory excludes EU, UK and South Korea; acceptable-use policy lists "military purposes" (needs review for a combat game); over 1M monthly users needs a separate licence. Outputs are prototype only until reviewed. Release plan: Australia only.
- Design overlap to watch: several new items duplicate operator abilities (Palisade Projector vs Aegis barrier, Veil Canister vs Mercenary smoke wall, Seeker Eye and Firefly Drone vs Phantom scan, Null Pulse vs Cyber Infiltrator hack-spike, Viper Lattice vs Breacher shaped charge). This is a design decision, not an art task.

## Improvement areas, in order
1. Weapons and operators (this phase)
2. Arena materials and lighting
3. VFX
4. UI polish
5. Post-processing
6. LOD and performance

## Known issues (verify before relying on them)
- `Assets/Art/Weapons/*` has no committed `.meta` files yet; Unity creates them on first open. Commit them afterwards.
- AR-9 exchange FBX has 3 non-manifold edges that come from the cleanup step (the raw mesh had none).
- Vanguard skinning used automatic heuristic weights; deformation was not fully reviewed.
- Earlier runs noted Unity Console warnings and a blocked Unity CLI. Re-run the tests to get the current state.
- Unity `companyName` and `applicationIdentifier` are still template defaults. Set them before any store build.
- The web prototype's `README.md` and `HANDOFF_PHASE4.md` describe that prototype, not this game.
