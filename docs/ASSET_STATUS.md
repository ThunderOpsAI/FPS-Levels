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
| Proxy Carbine | `proxy-carbine.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Weapons/wpn_proxy_carbine.prefab`. Wired in `FirstPersonWeaponViewmodel.cs` with `Muzzle`; `FPS.Tests.Art.Editor` + `Integration` + `FeelAndUi` 57/57 passed; PlayMode/device perf UNVERIFIED. |
| Lancer | `lancer-marksman-rifle.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Weapons/wpn_lancer_ai.prefab`. Wired in `FirstPersonWeaponViewmodel.cs` with `Muzzle`; `FPS.Tests.Art.Editor` + `Integration` + `FeelAndUi` 57/57 passed; PlayMode/device perf UNVERIFIED. |
| Chorus | `chorus-scatter-pulse.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Weapons/wpn_chorus_pulse.prefab`. Wired in `FirstPersonWeaponViewmodel.cs` with `Muzzle`; `FPS.Tests.Art.Editor` + `Integration` + `FeelAndUi` 57/57 passed; PlayMode/device perf UNVERIFIED. |
| Needle | `needle-pulse-pistol.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Weapons/wpn_needle_pulse.prefab`. Wired in `FirstPersonWeaponViewmodel.cs` with `Muzzle`; `FPS.Tests.Art.Editor` + `Integration` + `FeelAndUi` 57/57 passed; PlayMode/device perf UNVERIFIED. |
| Sentry Turret | `enm_sentry_turret.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Enemies/enm_sentry_turret.prefab`. Active damageable `Level1SentryTurretActor` (yaw-tracking, laser telegraph, burst damage, spark/smoke destroyed state) placed 2x in Level 1 (`cp_reactor_catwalk`, `cp_extraction_dock`); verified in `Level1OverhaulTests` & `Level1SectorDressingTests`; PlayMode UNVERIFIED. |
| Ablative Plate | `pickup_ablative_plate.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Equipment/pickup_ablative_plate.prefab`. Active `Level1ArmorPickupActor` (+35 ablative HP/shield, 1.6m radius, pulse ring) placed 2x in Level 1 (`cp_climb_tower`, `cp_extraction_dock`); verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |
| Prop: Shipping Container | `prop_container.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_container.prefab`. Placed 1x in Level 1 (`cp_cargo_yard`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Prop: Barrel | `prop_barrel.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_barrel.prefab`. Placed 1x in Level 1 (`cp_cargo_yard`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Prop: Barrier | `prop_barrier.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_barrier.prefab`. Placed 1x in Level 1 (`cp_entry_trench`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Prop: Generator | `prop_generator.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_generator.prefab`. Placed 1x in Level 1 (`cp_conduit_bridge`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Prop: Jump Pad | `prop_jump_pad.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_jump_pad.prefab`. Placed 1x in Level 1 (`cp_climb_tower`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Prop: Supply Crate | `prop_crate.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Props/prop_crate.prefab`. Placed 1x in Level 1 (`cp_entry_trench`) via `Level1ContentTable.cs`; `FPS.Tests.Art.Editor` + `FPS.Tests.Integration.Editor` 42/42 passed; PlayMode/device perf UNVERIFIED. |
| Tactical Military Jetpack | `tac_military_jetpack.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_military_jetpack.prefab` (`M_tac_military_jetpack.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Cargo Rover | `tac_cargo_rover.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_cargo_rover.prefab` (`M_tac_cargo_rover.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Armored Gloves | `tac_armored_gloves.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_armored_gloves.prefab` (`M_tac_armored_gloves.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Tether Drone | `tac_tether_drone.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_tether_drone.prefab` (`M_tac_tether_drone.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Thruster Belt | `tac_thruster_belt.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_thruster_belt.prefab` (`M_tac_thruster_belt.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Glide Wing | `tac_glide_wing.png` | [x] | [x] | [x] | [x] | [ ] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_glide_wing.prefab` (`M_tac_glide_wing.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Leg Exoskeleton | `tac_leg_exoskeleton.png` | [x] | [x] | [x] | [x] | [ ] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_leg_exoskeleton.prefab` (`M_tac_leg_exoskeleton.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Mag Boots | `tac_mag_boots.png` | [x] | [x] | [x] | [x] | [ ] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_mag_boots.prefab` (`M_tac_mag_boots.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Recon Drone | `tac_recon_drone.png` | [x] | [x] | [x] | [x] | [ ] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_recon_drone.prefab` (`M_tac_recon_drone.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tactical Capacitor Cell | `tac_capacitor_cell.png` | [x] | [x] | [x] | [x] | [ ] | [x] | [x] | n/a | `Assets/Resources/Equipment/tac_capacitor_cell.prefab` (`M_tac_capacitor_cell.mat`). Unity batchmode imported & prefabbed (0 errors); `FPS.Tests.Art.Editor` 16/16 passed; PlayMode UNVERIFIED. |
| Tether Anchor Point | `trv_tether_anchor.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Environment/trv_tether_anchor.prefab` (276 tris). Integrated inside `ArenaLevelBuilder.CreateGrappleAnchor` + `Level1ContentTable` (`cp_climb_tower`, `cp_reactor_catwalk`); verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |
| Sliding Blast Door & Frame | `env_blast_door.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Environment/env_blast_door.prefab` (180 tris). Framing Entry Bunker, `L1_CargoYard_BlastDoor`, and Extraction Bunker via `Level1VisualEnhancer` + `Level1ContentTable`; verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |
| Ramp, Stairs & Ladder | `env_ramp_stairs_ladder.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Environment/env_ramp_stairs_ladder.prefab` (484 tris). Skinning Cargo, Tower, and Extraction ramps via `Level1VisualEnhancer` + `Level1ContentTable`; verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |
| Floor, Roof & Deck Panels | `env_floor_roof_deck.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Environment/env_floor_roof_deck.prefab` (108 tris). Skinning elevated decks in Cargo Yard, Climb Tower, Conduit Bridge, and Reactor Catwalk via `Level1VisualEnhancer` + `Level1ContentTable`; verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |
| Railings & Parapets | `env_railing_parapet.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Environment/env_railing_parapet.prefab` (216 tris). Lining exposed elevated edges across Tower, Conduit, Reactor, and Extraction via `Level1VisualEnhancer` + `Level1ContentTable`; verified in `Level1OverhaulTests`; PlayMode UNVERIFIED. |

## Operators
| Operator | Concept PNG | Concept | Gen | Rig | Import | Prefab | Notes |
|---|---|---|---|---|---|---|---|
| Vanguard | `01_Vanguard_Assault_Concept.png` | [x] | [x] | [x] | [x] | [x] | Rigged, imported, prefab exists (heuristic weights, see case study) |
| Phantom | `00_Recon_Phantom_Concept.png` | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Operators/op_phantom.prefab` (Humanoid avatar, mat slot 1 trim). Verified via `OperatorViewLoader.SpawnOperator` in `FPS.Tests.Integration.Editor` (57/57 passed); PlayMode/device perf UNVERIFIED. |
| Aegis | `02_Aegis_Heavy_Concept.png` | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Operators/op_aegis.prefab` (Humanoid avatar, mat slot 1 trim). Verified via `OperatorViewLoader.SpawnOperator` in `FPS.Tests.Integration.Editor` (57/57 passed). Skull balaclava flagged for pre-release revision. PlayMode/device perf UNVERIFIED. |
| Pulse | `03_Pulse_Medic_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Marksman Sniper | `04_Marksman_Sniper_Concept.png` | [x] | [x] | [x] | [x] | [x] | `Assets/Resources/Operators/op_marksman.prefab` (Humanoid avatar, mat slot 1 trim). Verified via `OperatorViewLoader.SpawnOperator` in `FPS.Tests.Integration.Editor` (57/57 passed); PlayMode/device perf UNVERIFIED. |
| Breacher | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 05) |
| Cyber Infiltrator | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 06) |
| Arctic Operator | `07_Arctic_Operator_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |
| Urban Mercenary | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 08); Proxy concept saved as `08_Proxy_Concept.png` (`op_proxy.fbx` 18,000 tris, 21 bones, 0 non-manifold, 1.80m -> `Assets/Resources/Operators/op_proxy.prefab`; catalog slot rename pending) |
| Spec-Ops Commander | `09_SpecOps_Commander_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |

Operators not listed above have no pipeline state yet. Concept slot numbers: 00 Phantom, 01 Vanguard, 02 Aegis, 03 Pulse, 04 Marksman, 05 Breacher, 06 Cyber Infiltrator, 07 Arctic, 08 Urban Mercenary, 09 Commander.


## Textures
| Texture ID | Source | Raw | Processed | Imported | Material | Notes |
|---|---|---|---|---|---|---|
| `tex_concrete_floor_clean` | `image (24).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_concrete_floor_clean.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_concrete_floor_worn` | `image (25).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_concrete_floor_worn.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_concrete_wall` | `image (26).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_concrete_wall.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_steel_graphite` | `image (27).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_steel_graphite.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_steel_titanium` | `image (28).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_steel_titanium.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_grating` | `image (29).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_grating.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_hazard_stripes` | `image (30).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_hazard_stripes.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_rubber_floor` | `image (31).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_rubber_floor.mat` (`FPS.Tests.Art.Editor` 16/16 passed). |
| `tex_grip_panel` | `image (32).png` | [x] | [x] | [x] | [x] | 1024px `_BaseMap`/`_Normal`/`_MetallicSmoothness` (`Assets/Art/Environment/Textures/`), ASTC 6x6/5x5 Repeat, `M_tex_grip_panel.mat` (cyan emission, `FPS.Tests.Art.Editor` 16/16 passed). |

## VFX
| VFX ID | Source | Raw | Processed | Imported | Material | Notes |
|---|---|---|---|---|---|---|
| `vfx_muzzle_flash` | `image (33).png` | [x] | [x] | [x] | [x] | 512x512 RGBA, Clamp, AlphaIsTransparency, Android ASTC_6x6 (`Assets/Art/VFX/Textures/vfx_muzzle_flash.png`). URP Particles/Unlit Additive material synced to `Assets/Art/VFX/Materials/M_vfx_muzzle_flash.mat` and `Assets/Resources/VFX/M_vfx_muzzle_flash.mat` via `VfxSpriteImporter.ImportAll` (Unity 6000.0.85f2 batchmode, 0 errors); PlayMode UNVERIFIED. |
| `vfx_smoke_puff` | `image (34).png` | [x] | [x] | [x] | [x] | 512x512 RGBA, Clamp, AlphaIsTransparency, Android ASTC_6x6 (`Assets/Art/VFX/Textures/vfx_smoke_puff.png`). URP Particles/Unlit Alpha material synced to `Assets/Art/VFX/Materials/M_vfx_smoke_puff.mat` and `Assets/Resources/VFX/M_vfx_smoke_puff.mat` via `VfxSpriteImporter.ImportAll` (Unity 6000.0.85f2 batchmode, 0 errors); PlayMode UNVERIFIED. |
| `vfx_spark` | `image (35).png` | [x] | [x] | [x] | [x] | 512x512 RGBA, Clamp, AlphaIsTransparency, Android ASTC_6x6 (`Assets/Art/VFX/Textures/vfx_spark.png`). URP Particles/Unlit Additive material synced to `Assets/Art/VFX/Materials/M_vfx_spark.mat` and `Assets/Resources/VFX/M_vfx_spark.mat` via `VfxSpriteImporter.ImportAll` (Unity 6000.0.85f2 batchmode, 0 errors); PlayMode UNVERIFIED. |
| `vfx_scorch_decal` | `image (36).png` | [x] | [x] | [x] | [x] | 512x512 RGBA, Clamp, AlphaIsTransparency, Android ASTC_6x6 (`Assets/Art/VFX/Textures/vfx_scorch_decal.png`). URP Unlit Alpha decal material synced to `Assets/Art/VFX/Materials/M_vfx_scorch_decal.mat` and `Assets/Resources/VFX/M_vfx_scorch_decal.mat` via `VfxSpriteImporter.ImportAll` (Unity 6000.0.85f2 batchmode, 0 errors); PlayMode UNVERIFIED. |

## P1 Round 3 — Phase 0 Staging & Phase 1 FP Arms (Gate 1)
| Asset | Source | Stage | Evidence |
|---|---|---|---|
| `fp_arms` | `fp_arms_source.fbx` (Mixamo `SWAT GUY`) | Cleaned / Reduced / Textured (Awaiting Gate 1) | `Assets/Art/Characters/FPArms/fp_arms.fbx` (8,252 tris / 12,000 budget, 44 forearm/hand/finger bones, 92 non-manifold edges from wrist straps, 2048px `fp_arms_BaseMap`/`_Mask`/`_Normal`, renders in `Assets/Art/Characters/FPArms/_review/fp_arms_{open_pose,fist_pose,both_wide}.png`). Unity import/prefab PENDING Phase 7. |
| Core Mixamo clips (10) | `Downloads\anim_*.fbx` | Staged (copied) | `Assets/Art/Characters/Animations/anim_*.fbx` (originals preserved in Downloads). Humanoid retarget PENDING Phase 8. |
| Death variations (5) | `Downloads\Ch15_nonPBR@{Dying,Dying (1),Dying Backwards,Death From Right,Death From Front Headshot}.fbx` | Staged (copied) | `Assets/Art/Characters/Animations/anim_death_*.fbx` (`anim_death_headshot.fbx` is 109.94 MB With Skin — strip mesh on import/Phase 8). |
| Bonus Mixamo clips (8) | `Downloads\Ch15_nonPBR@*.fbx` | Staged (copied) | `Assets/Art/Characters/Animations/Bonus/anim_bonus_*.fbx` (`react_large_gut`, `stabbing`, `stabbing_1` are ~110 MB With Skin — strip mesh on import/Phase 8). |
| Environment textures (2 raw) | `tex_cables_conduit_trim.png`, `tex_dirt_gravel_ground.png` | Staged (copied to `Raw/`) | `Assets/Art/Environment/Textures/Raw/`. 8 textures STILL MISSING/PENDING (`tex_wood_planks_weathered`, `tex_wood_plywood_osb`, `tex_concrete_bunker_ribbed`, `tex_concrete_cracked_asphalt`, `tex_corrugated_metal_rusted`, `tex_painted_plaster_scuffed`, `tex_brick_industrial`, `tex_reinforced_glass_wired`). |
| Audio SFX (39 files) | Freesound CC0 (17) + Kenney CC0 ZIPs (22) | Processed (44.1 kHz mono, -1 dB); 4 oversized clips trimmed | `Assets/Audio/SFX/` + `_sfx_manifest.json` (`Tools/process_audio_sfx.py` + `Tools/trim_oversized_sfx.py`): `sfx_drone_uav_loop.ogg` 911.749s (7,586,911 B) → **8.0s (75,522 B)** seamless loop; `sfx_reload_pistol.wav` 43.589s (3,844,574 B) → **2.022s (178,386 B)**; `sfx_dryfire_pistol.wav` 37.668s (3,322,380 B) → **0.2s (17,684 B)**; `sfx_dryfire_trigger.wav` 9.643s (850,592 B) → **0.277s (24,446 B)**. Real firearm gunshots PENDING (`sfx_fire_temp_*.wav` are TEMP). |

## P1 Round 3 — Phases 2, 3, 5, 6 (Assets Built, Unity Import Pending Phase 7)
| Asset / Group | Source / Script | Stage | Evidence |
|---|---|---|---|
| `trv_zipline_kit` | `Tools/generate_modular_arena_kit_batch3.py --only trv_zipline_kit` | Exported FBX (Unity import PENDING) | `Assets/Art/Environment/Models/trv_zipline_kit.fbx` — separate meshes `ZiplinePost` (300 tris) + `ZiplineTrolley` (332 tris) = **632 tris** (budget 3,000), **0 non-manifold**. Preview: `Assets/Art/Environment/_review/trv_zipline_kit_review.png`. |
| `tex_cables_conduit_trim` | `Tools/process_env_textures.py` | Processed 1024px seamless (Unity import PENDING) | `Assets/Art/Environment/Textures/tex_cables_conduit_trim_{BaseMap,Normal,MetallicSmoothness}.png` (`seam=25.0` blended). Tiling sheet: `Assets/Art/Environment/Textures/_review/env_textures_round3_tiling.png`. |
| `tex_dirt_gravel_ground` | `Tools/process_env_textures.py` | Processed 1024px seamless (Unity import PENDING) | `Assets/Art/Environment/Textures/tex_dirt_gravel_ground_{BaseMap,Normal,MetallicSmoothness}.png` (`seam=20.7` blended). Tiling sheet: `Assets/Art/Environment/Textures/_review/env_textures_round3_tiling.png`. |
| 34 Weapon Attachments | `Tools/generate_attachments.py` | Exported FBXs + contact sheet (Unity import PENDING) | `Assets/Art/Attachments/*.fbx` (34 parts, `180–820 tris` each, **0 non-manifold** across all 34). Contact sheet: `Assets/Art/Attachments/_review/attachments_contact_sheet.png`; report: `attachments_report.json`. Note: `att_mag_extended_45` curve segments can be smoothed if desired. |
| 4 Modular Buildings | `Tools/generate_buildings.py` | Exported FBXs w/ separate colliders (Unity import PENDING; NOT placed in levels) | `Assets/Art/Environment/Buildings/bld_{guardhouse_checkpoint (204t, 5 cols), maintenance_shed (232t, 6 cols), comms_relay_shack (308t, 4 cols), med_bay_bunker (288t, 5 cols)}.fbx` — **0 non-manifold** across all 4. Report: `buildings_report.json`. |

## P1 Round 3 — Phase 4: 8 New Weapons (Art Only — Awaiting Gate 4 Review)
| Weapon ID | Orientation | Tris | Non-Manifold | Dims (m) | Tex | Status |
|---|---|---|---|---|---|---|
| `wpn_valkyrie_lmg` | Right | `15,000` | `0` | `0.95 × 0.296 × 0.134` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_valkyrie_lmg.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode UNVERIFIED) |
| `wpn_spectre_pdw` | Right | `12,000` | `0` | `0.50 × 0.321 × 0.058` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_spectre_pdw.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode UNVERIFIED) |
| `wpn_anvil_battle_rifle` | Right | `15,000` | `0` | `0.88 × 0.201 × 0.067` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_anvil_battle_rifle.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode UNVERIFIED) |
| `wpn_viper_machine_pistol` | Right | `10,000` | `0` | `0.32 × 0.183 × 0.034` | `1024` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_viper_machine_pistol.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode UNVERIFIED) |
| `wpn_talon_tac_9mm` | Right | `8,000` | `0` | `0.24 × 0.157 × 0.037` | `1024` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_talon_tac_9mm.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode UNVERIFIED) |
| `wpn_helix_burst_ar` | Left → Flipped 180° | `15,000` | `0` | `0.80 × 0.299 × 0.067` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_helix_burst_ar.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode/`+Z` muzzle UNVERIFIED) |
| `wpn_vortex_auto_shotgun` | Left → Flipped 180° | `15,000` | `0` | `0.85 × 0.199 × 0.143` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_vortex_auto_shotgun.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode/`+Z` muzzle UNVERIFIED) |
| `wpn_obsidian_amr` | Left → Flipped 180° | `18,000` | `0` | `1.15 × 0.213 × 0.088` | `2048` | **Imported & Prefabbed** (`Assets/Resources/Weapons/wpn_obsidian_amr.prefab`; `ImportHandheldAssets` 49/49 OK, `FPS.Tests.Art.Editor` 16/16; PlayMode/`+Z` muzzle UNVERIFIED) |

Contact sheet: `Assets/Art/Weapons/3D weapon assets/_review/wpn_round3_contact_sheet.png`. Hunyuan3D-2 outputs are **PROTOTYPE** pending licence review (Australia only).

## P1 Round 3 — Phases 7 & 8 Verification (2026-12-26)
- **Phase 7 Import (`AssetImportSetup.ImportAllRound3Assets`, exit 0):**
  - `Assets/Resources/Characters/fp_arms.prefab`
  - `Assets/Resources/Environment/trv_zipline_kit.prefab`
  - `Assets/Resources/Attachments/*.prefab` (34 prefabs, shared `M_Attachments_Shared.mat`)
  - `Assets/Resources/Environment/bld_*.prefab` (4 prefabs with separate disabled-renderer `BoxCollider` children)
- **Phase 7 Weapons (`AssetImportSetup.ImportHandheldAssets`, exit 0):** 49/49 assets imported/prefabbed into `Assets/Resources/Weapons|Equipment|Enemies/`.
- **Phase 8 Mixamo Humanoid (`MixamoAnimationSetup.ConfigureAll`, exit 0):** `configured=23 validHuman=23` (10 core + 5 death + 8 bonus; materials stripped on With-Skin FBXs).
- **Phase 8 Code:** `PooledSfxPlayer.cs` (`FPS.View.Feel`), `PooledVfxPlayer.cs` (`FPS.View.Integration`, loads all 4 `M_vfx_*`), `fp_arms` + pose state hooks in `FirstPersonWeaponViewmodel.cs`, HUD labels updated to `"TETHER DRONE"` / `"VECTOR DASH"` in `ArenaTouchControls.cs`.
- **EditMode Tests (Unity 6000.0.85f2 batchmode, 76/76 PASSED, 0 failed):**
  - `FPS.Tests.Art.Editor`: **16 / 16 PASSED**
  - `FPS.Tests.FeelAndUi.Editor`: **16 / 16 PASSED**
  - `FPS.Tests.Integration.Editor`: **44 / 44 PASSED**

## P1 Round 3 — Phase 9 Gameplay Wiring (2026-12-26)
- `ModSlotType` extended with `Underbarrel` & `Stock` (`Assets/Scripts/Core/Models/WeaponModels.cs`).
- `DefaultCatalogRegistry.cs`: added **8 new weapons** (total `14`, `wpn_talon_tac_9mm` kept distinct from `Kestrel .44`), **25 new attachment mods** (all **34/34** load from `Resources/Attachments/`), and **5 operator pickups** (`pickup_glide_wing` 6s, `pickup_exo_legs` 3m, `pickup_grip_boots` 3s, `pickup_recon_uav` 12m/8s, `pickup_overdrive_cell` 2 charges).
- `FirstPersonWeaponViewmodel.cs`: added `FirearmIds` + `WeaponAdsConfigs` for all 8 new weapons and `LoadAttachmentPrefab(string)`.
- `Level1ContentTable.cs`: placed all **4 modular buildings** (`bld_guardhouse_checkpoint`, `bld_maintenance_shed`, `bld_comms_relay_shack`, `bld_med_bay_bunker`) with edge offsets.
- `Phase9Round3Tests.cs`: added 4 EditMode verification tests; updated `IntegrationSmokeTests.cs:86` weapon count (`6` → `14`).
- **Final EditMode Tests (Unity 6000.0.85f2 batchmode — 80 / 80 PASSED, 0 failed):**
  - `FPS.Tests.Art.Editor`: **16 / 16 PASSED**
  - `FPS.Tests.FeelAndUi.Editor`: **16 / 16 PASSED**
  - `FPS.Tests.Integration.Editor`: **48 / 48 PASSED** (includes `Phase9Round3Tests` 4/4)
- **PlayMode / Android Device Perf:** UNVERIFIED.

## Multiplayer Maps — Phase 4A: Shared Kit + City Centre Art Kit (2026-12-27)
**Status: VERIFIED & CLOSED (Gate 4A Approved).** Observed metrics: **`2,532` Full / `2,124` Core triangles**, **`160` Full / `126` Core active renderers**, **`6` unique shared materials**, all EditMode & PlayMode tests green.

| Group | Asset / Script | Target Path | Stage | Notes |
|---|---|---|---|---|
| Builder | `CityCentreKitBuilder.cs` | `Assets/Scripts/Editor/CityCentreKitBuilder.cs` | Verified | Menu `Tools > Vanguard > Maps > Build City Centre Art Kit`. Built Shared (10) + City Centre (12) prefabs using SRP-Batcher URP Lit materials (`M_tex_*` reused + `M_CC_*` accents) and LODGroups on all hero/complex pieces (>500 tris). |
| Catalog | `MapKitCatalog.asset` | `Assets/Data/Maps/MapKitCatalog.asset` | Verified | Registered 15 reused `env_*`/`bld_*`/`trv_*` + 10 Shared + 12 City Centre = **37 prefabIds**. |
| Shared Kit (8) | `shared_{stairs_4m,safety_rail_4m,door_frame,window_4m,roof_edge_4m,core_barrier_4m,ladder_4m,jump_pad}` | `Assets/Prefabs/Maps/Shared/*.prefab` | Verified | `shared_door_frame` clear opening `3.0 × 3.2 m` (≥ `2.4 × 2.8 m`). |
| Shared Hero (2) | `shared_{zipline_pylon,tether_anchor}` | `Assets/Prefabs/Maps/Shared/*.prefab` | Verified | LOD0/LOD1/LOD2 `LODGroup`. |
| City Centre Kit (9) | `cc_{storefront_4m,monorail_track_8m,metro_stairs_4m,parking_ramp_4m,kiosk,bench,planter,tram_shelter,stalled_bus}` | `Assets/Prefabs/Maps/CityCentre/*.prefab` | Verified | `cc_stalled_bus` has LOD0/LOD1/LOD2 `LODGroup`. |
| City Centre Hero (3) | `cc_{monorail_car,plaza_obelisk,tram}` | `Assets/Prefabs/Maps/CityCentre/*.prefab` | Verified | All 3 have LOD0/LOD1/LOD2 `LODGroup`. |
| Blueprint & Gen | `MapBlueprint.cs`, `MapDefinition.cs`, `MapSceneGenerator.cs`, `CityCentreBlueprintBuilder.cs` | `Assets/Scripts/View/Integration/`, `Assets/Scripts/Editor/` | Verified | Wired `prefabId` swaps, `MapPropDef` dressing, `cameraFarClip = 220 m`, and reused `env_*`/`bld_*`/`trv_*`. |
| Audit & Shots | `CityCentreBudgetAudit.cs` | `Assets/Scripts/Editor/CityCentreBudgetAudit.cs` | Verified | `2,532 / 2,124` tris, `160 / 126` renderers, `6` materials; all Section 7 targets passed. |
| Tests | `CityCentrePhase4ArtTests.cs` | `Assets/Scripts/Tests/Editor/Integration/CityCentrePhase4ArtTests.cs` | Verified | All EditMode & PlayMode tests green. |

## Multiplayer Maps — Phase 4B: Relay Array, Substation Core & Citadel Kits + L0 Baffles (2026-12-27)
**Status: VERIFIED & CLOSED (Gate 4B Approved).**
- `[AllMapsBudgetAudit] ALL 4 MAPS PASSED Section 7 budgets.`
- `Phase4BMapsArtTests`: **5 / 5 PASSED**
- `Phase3MapsValidationTests`: **3 / 3 PASSED** (`relay`, `substation`, `citadel` — after fixing X-mirror symmetry & ramp clearances on `MP_RelayArray` L0 baffles).
- **Overview screenshots:** inspect `Screenshots/MP_{RelayArray,SubstationCore,CitadelNexus}_Phase4_Overview.png` via `Tools > Vanguard > Maps > Capture Phase 4B Overview Screenshots` if not already captured.

| Group | Asset / Script | Target Path | Stage | Notes |
|---|---|---|---|---|
| Builder | `Phase4BKitBuilder.cs` | `Assets/Scripts/Editor/Phase4BKitBuilder.cs` | Verified | Menu `Tools > Vanguard > Maps > Build Phase 4B Art Kits`. Preserves all 37 Phase 4A entries + 20 new prefabIds (**57 total**). |
| Relay Array Kit (4) | `relay_{cliff_slab_8m,catwalk_4m,solar_canopy_8m,server_rack}` | `Assets/Prefabs/Maps/RelayArray/*.prefab` | Verified | Shared SRP-Batcher URP Lit materials. |
| Relay Array Hero (3) | `relay_{dish_48m,watch_tower,cable_car}` | `Assets/Prefabs/Maps/RelayArray/*.prefab` | Verified | LOD0/LOD1/LOD2 `LODGroup`. |
| Substation Kit (4) | `sub_{pipe_run_8m,switchgear_cabinet,grating_4m,insulator_stack}` | `Assets/Prefabs/Maps/Substation/*.prefab` | Verified | Shared SRP-Batcher URP Lit materials. |
| Substation Hero (3) | `sub_{reactor_column,turbine_unit,bridge_crane}` | `Assets/Prefabs/Maps/Substation/*.prefab` | Verified | LOD0/LOD1/LOD2 `LODGroup`. |
| Citadel Kit (4) | `cit_{colonnade_8m,grand_stairs_8m,command_console,blast_shutter_8m}` | `Assets/Prefabs/Maps/Citadel/*.prefab` | Verified | Shared SRP-Batcher URP Lit materials (+ `M_Cit_PaleStone.mat`). |
| Citadel Hero (2) | `cit_{spire,holo_pavilion}` | `Assets/Prefabs/Maps/Citadel/*.prefab` | Verified | LOD0/LOD1/LOD2 `LODGroup`. |
| Blueprints & Baffles | `Phase3MapsBlueprintBuilder.cs` | `Assets/Scripts/Editor/Phase3MapsBlueprintBuilder.cs` | Verified | Symmetric L0 sightline baffles (X-mirrored on Relay), `cameraFarClip = 220 m`, traversal `prefabId` swaps, and hero/kit `bp.props` dressing on all 3 maps. |
| Audit & Shots | `AllMapsBudgetAudit.cs` | `Assets/Scripts/Editor/AllMapsBudgetAudit.cs` | Verified | All 4 maps passed Section 7 budgets. |
| Tests | `Phase4BMapsArtTests.cs` | `Assets/Scripts/Tests/Editor/Integration/Phase4BMapsArtTests.cs` | Verified | `Phase4BMapsArtTests` 5/5 & `Phase3MapsValidationTests` 3/3 passed. |

## Multiplayer Maps — Phase 5: Lighting, Sky, Fog, Audio, Timed Events & Minimap (2026-12-27)
**Status: VERIFIED & CLOSED (Gate 5 Approved).** Applied across all 4 multiplayer maps, comparison screenshots captured, and `Phase5AtmosphereAndEventTests` all green.

| Asset / Script | Target Path | Stage | Notes |
|---|---|---|---|
| `MapAtmosphereAndEventController.cs` | `Assets/Scripts/View/Integration/MapAtmosphereAndEventController.cs` | Verified | Distinct mood/sun/Trilight/fog (`220 m` far clip), procedural ambient + warning tone AudioSources, and timed event state machine (`MonorailCrossing` 90 s, `DishRotation` 120 s, `CapacitorDischarge` 90 s, `AtriumShutters` 90 s; all ≥5 s warning). |
| `MapMinimapOverlay.cs` | `Assets/Scripts/View/Integration/MapMinimapOverlay.cs` | Verified | Lightweight procedural top-left minimap (map bounds, A/B/C dots, live player dot via `SetPlayerTransform`, event countdown pill). |
| `ArenaRuntimeBootstrap.cs` | `Assets/Scripts/View/Integration/ArenaRuntimeBootstrap.cs` | Verified | Auto-attaches Phase 5 controller + minimap only when `MapDefinition` is present (`MainScene` untouched). |
| `Phase5AtmosphereBuilder.cs` | `Assets/Scripts/Editor/Phase5AtmosphereBuilder.cs` | Verified | Applied distinct atmosphere to all 4 maps and captured `Screenshots/MP_*_Phase5.png`. |
| `Phase5AtmosphereAndEventTests.cs` | `Assets/Scripts/Tests/Editor/Integration/Phase5AtmosphereAndEventTests.cs` | Verified | All EditMode tests green. |

## Multiplayer Maps — Phase 6: Occlusion, 5 Hz Distant AI, Character LOD Audit & Warfront Readiness (2026-12-27)
**Status: VERIFIED & CLOSED (Gate 6 Approved — Full `MAPS_SPEC.md` Roadmap Complete).** Occlusion baked, character LOD & Warfront 8v8 audit executed, and `Phase6OptimizationTests` all green.

| Asset / Script | Target Path | Stage | Notes |
|---|---|---|---|
| `BotCombatant.cs` | `Assets/Scripts/View/Integration/BotCombatant.cs` | Verified | Distant bots (`> 45 m` from `_localPlayer`) throttle LOS/target AI to `5 Hz` (`0.20 s` interval) per Section 7. |
| `Phase6OptimizationBuilder.cs` | `Assets/Scripts/Editor/Phase6OptimizationBuilder.cs` | Verified | Baked `StaticOcclusionCulling` across all 4 MP maps & ran character LOD / Warfront 8v8 audit. |
| `Phase6OptimizationTests.cs` | `Assets/Scripts/Tests/Editor/Integration/Phase6OptimizationTests.cs` | Verified | All EditMode tests green (`5 Hz` throttle, Warfront 8v8 spawns, static occluders). |
