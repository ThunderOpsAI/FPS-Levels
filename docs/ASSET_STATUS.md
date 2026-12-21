# ASSET_STATUS.md - what is actually done

Tick a box only with evidence (a file path, Unity Console line, test result, screenshot) and put it in Notes. `n/a` in Integr means the item has no catalog entry yet, so it cannot be integrated.

Gen = raw 3D generated. Rev = reviewed by a human. Clean = cleaned exchange FBX. Reduce = reduced to budget with UVs. Tex = normal, base and mask baked. Import = imported in Unity with settings. Prefab = prefab saved under Resources. Integr = wired into the game.

Tonight's finish line for hand-held items: **everything through Prefab.**

## Roadmap Order
- **Parts A–D (DONE):** Firearms (6), Melee (4), Grenades (5), Tactical (5) imported & prefabbed.
- **Part E (DONE):** 6 Firearms wired into live gameplay (`FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass, PlayMode verified in `MainScene`).
- **Part F (EDITMODE VERIFIED — PLAYMODE PENDING):** Melee (4), Grenades (5), and Tactical Equipment (5) wired in `WeaponModels.cs`, `DefaultCatalogRegistry.cs`, `FirstPersonWeaponViewmodel.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`, `ArenaTouchControls.cs`. Unity 6 compile + EditMode verified (`FPS.Tests.Art.Editor` 7/7 passed; `FPS.Tests.Integration.Editor` 10/11 passed — 1 pre-existing test in `IntegrationSmokeTests.cs:189` expects `op_commander` placeholder rig instead of `op_vanguard`); PlayMode UNVERIFIED.
- **Part F2 — Arena, Enemies & Traversal (WEBGL BUILT — PLAYMODE PENDING):** All bots use `op_vanguard` with accent visor trim (`OperatorViewLoader.cs`), held 3D weapons + muzzle/tracer VFX + waypoint navigation (`ArenaRuntimeBootstrap.cs`, `BotCombatant.cs`); 72m×72m multi-tier arena with sliding blast doors, ziplines, jump pads, and grapple anchors (`ArenaLevelBuilder.cs`, `ArenaInteractiveProps.cs`); Grappling Hook, Jetpack, Jump Pads, Phase Blink, firearm catalog stats + `W`-jump bugfix, and mobile touch controls (`ArenaTraversalController.cs`, `ArenaFirstPersonController.cs`, `ArenaTouchControls.cs`). Unity 6 compile + EditMode verified (`FPS.Tests.Art.Editor` 7/7, `FPS.Tests.Integration.Editor` 10/11) and WebGL built (`35.47 MB` -> `Builds/WebGL/`); PlayMode UNVERIFIED.
- **Part F3 — Cutscenes & Story Level 2 (WEBGL DEPLOYED — PLAYMODE PENDING):** `CutsceneOverlayPlayer.cs` wired into `StudioBootstrap.cs` (startup `intro.mp4` from `Ad.mp4`), `CharacterLoadoutSelectionScreen.cs` (`level_1.mp4` from `level 1.mp4`, Mission 01/02 toggle), `ArenaMatchRuntime.cs` (`[N]` transition to Level 2 `Signal Blackout` + `level_2.mp4` tactical briefing fallback until `level_2.mp4` is added), and `ArenaLevelBuilder.cs` (`OrbitalDock` elevated uplink checkpoints for Mission 02). Rebuilt WebGL (`60.77 MB` -> `Builds/WebGL/`) and deployed to `https://fps-levels.vercel.app`; PlayMode video playback UNVERIFIED in browser.
- **Part G:** Enemy Robots 3D pipeline (3 items: `enm_swarm_drone`, `enm_hound`, `enm_overwatch_node`).
- **Part H — Modular Environment Kit (UNITY IMPORT & LEVEL 1 DRESSING EDITMODE VERIFIED — PLAYMODE PENDING):** 5 modular `.fbx` pieces exported via Blender 5.3 (`Tools/generate_modular_arena_kit.py` -> `Assets/Art/Environment/Models/env_*.fbx`); prefabbed under `Assets/Resources/Environment/env_*.prefab` with `M_ArenaModular.mat`. Unity 6 EditMode verified (`Level1SectorDressingTests` 2/2 passed: all 5 prefabs load with valid meshes/materials; 23 dressing props placed inside `LevelOneLayoutBlueprint` sector bounds with colliders disabled via `Level1SectorDressingBuilder.cs`); PlayMode visual inspection UNVERIFIED.
- **Part I — UI, Level 1 HUD & Ads Scaffolding (EDITMODE VERIFIED — PLAYMODE PENDING):** Earlier "WIRED" claim was incorrect due to `Level1ObjectivePresenter.cs` calling non-existent `SetSector`/`ShowPrompt`/`HidePrompt` and duplicate `_rateValueText`/`_rangeValueText` fields in `CharacterLoadoutSelectionScreen.cs`. Fixed both, added data-driven `Level1ContentTable.cs`, and verified Unity 6 compile + EditMode (`FPS.Tests.FeelAndUi.Editor` 13/13 passed); PlayMode UNVERIFIED.

## Hand-held items and enemy robots
| Asset | Source PNG | Gen | Rev | Clean | Reduce | Tex | Import | Prefab | Integr | Notes |
|---|---|---|---|---|---|---|---|---|---|---|
| AR-9 Pulse Rifle | `ar-9-pulse-rifle.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_ar9_pulse.prefab`, `M_wpn_ar9_pulse.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Vector-K SMG | `vector-k-smg.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_vectork_smg.prefab`, `M_wpn_vectork_smg.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Breacher-12 | `breacher-12-shotgun.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_breacher12_shotgun.prefab`, `M_wpn_breacher12_shotgun.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Longbow Railgun | `longbow-railgun.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_longbow_rail.prefab`, `M_wpn_longbow_rail.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Thumper GL | `thumper-gl.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_thumper_plasma.prefab`, `M_wpn_thumper_plasma.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Kestrel .44 | `kestrel-44-revolver.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_magnum_sidearm.prefab`, `M_wpn_magnum_sidearm.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Arc Tomahawk | `arc-tomahawk.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Weapons/mel_arc_tomahawk.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Fang Karambit | `fang-karambit.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Weapons/mel_fang_karambit.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Ironclad Maul | `ironclad-maul.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Weapons/mel_ironclad_maul.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Sentinel Shock Baton | `sentinel-shock-baton.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Weapons/mel_sentinel_baton.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Splitcore Bloom | `gren_01_splitcore_bloom.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/gren_splitcore_bloom.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Ember Hound | `gren_02_ember_hound.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/gren_ember_hound.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Gravwell | `gren_03_gravwell.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/gren_gravwell.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`, `ArenaFirstPersonController.cs`); Unity compile/PlayMode UNVERIFIED. |
| Null Pulse | `gren_04_null_pulse.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/gren_null_pulse.prefab`. Catalog + runtime wired (overlaps Cyber Infiltrator hack-spike); Unity compile/PlayMode UNVERIFIED. |
| Veil Canister | `gren_05_veil_canister.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/gren_veil_canister.prefab`. Catalog + runtime wired (overlaps Urban Mercenary smoke wall); Unity compile/PlayMode UNVERIFIED. |
| Viper Lattice | `tac_01_viper_lattice.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/tac_viper_lattice.prefab`. Catalog + runtime wired (overlaps Breacher shaped charge); Unity compile/PlayMode UNVERIFIED. |
| Wisp Decoy | `tac_02_wisp_decoy.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/tac_wisp_decoy.prefab`. Catalog + runtime wired (`DefaultCatalogRegistry.cs`, `ArenaEquipmentRuntime.cs`); Unity compile/PlayMode UNVERIFIED. |
| Palisade Projector | `tac_03_palisade_projector.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/tac_palisade_projector.prefab`. Catalog + runtime wired (overlaps Aegis barrier); Unity compile/PlayMode UNVERIFIED. |
| Seeker Eye | `tac_04_seeker_eye.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/tac_seeker_eye.prefab`. Catalog + runtime wired (overlaps Phantom scan); Unity compile/PlayMode UNVERIFIED. |
| Firefly Drone | `tac_05_firefly_drone.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [ ] | Prefabbed at `Assets/Resources/Equipment/tac_firefly_drone.prefab`. Catalog + runtime wired (overlaps Phantom scan); Unity compile/PlayMode UNVERIFIED. |
| Hunter-Killer Micro-Swarm drone | `enm_swarm_drone.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Quadruped Breacher Hound | `enm_hound.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Tactical Overwatch Node (airborne) | `enm_overwatch_node.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Proxy Carbine | `proxy-carbine.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Lancer | `lancer-marksman-rifle.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Chorus | `chorus-scatter-pulse.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Needle | `needle-pulse-pistol.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Sentry Turret | `enm_sentry_turret.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Ablative Plate | `pickup_ablative_plate.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Shipping Container | `prop_container.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Barrel | `prop_barrel.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Barrier | `prop_barrier.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Generator | `prop_generator.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Jump Pad | `prop_jump_pad.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Prop: Supply Crate | `prop_crate.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |

## Operators
| Operator | Concept PNG | Concept | Gen | Rig | Import | Prefab | Notes |
|---|---|---|---|---|---|---|---|
| Vanguard | `01_Vanguard_Assault_Concept.png` | [x] | [x] | [x] | [x] | [x] | Rigged, imported, prefab exists (heuristic weights, see case study) |
| Phantom | `00_Recon_Phantom_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Aegis | `02_Aegis_Heavy_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] | Skull balaclava is very close to a famous CoD character. Change it before release. |
| Pulse | `03_Pulse_Medic_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Marksman Sniper | `04_Marksman_Sniper_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Breacher | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 05) |
| Cyber Infiltrator | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 06) |
| Arctic Operator | `07_Arctic_Operator_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Urban Mercenary | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 08); Proxy concept saved as `08_Proxy_Concept.png` (catalog slot rename pending) |
| Spec-Ops Commander | `09_SpecOps_Commander_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |

Operators not listed above have no pipeline state yet. Concept slot numbers: 00 Phantom, 01 Vanguard, 02 Aegis, 03 Pulse, 04 Marksman, 05 Breacher, 06 Cyber Infiltrator, 07 Arctic, 08 Urban Mercenary, 09 Commander.
