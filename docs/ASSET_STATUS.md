# ASSET_STATUS.md - what is actually done

Tick a box only with evidence (a file path, Unity Console line, test result, screenshot) and put it in Notes. `n/a` in Integr means the item has no catalog entry yet, so it cannot be integrated.

Gen = raw 3D generated. Rev = reviewed by a human. Clean = cleaned exchange FBX. Reduce = reduced to budget with UVs. Tex = normal, base and mask baked. Import = imported in Unity with settings. Prefab = prefab saved under Resources. Integr = wired into the game.

Tonight's finish line for hand-held items: **everything through Prefab.**

## Roadmap Order
- **Parts A–D (DONE):** Firearms (6), Melee (4), Grenades (5), Tactical (5) imported & prefabbed.
- **Part E (DONE):** 6 Firearms wired into live gameplay (`FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass, PlayMode verified in `MainScene`).
- **Part F (NEXT):** Wire Melee (4), Grenades (5), and Tactical Equipment (5) into gameplay.
- **Part G:** Enemy Robots 3D pipeline (3 items: `enm_swarm_drone`, `enm_hound`, `enm_overwatch_node`).

## Hand-held items and enemy robots
| Asset | Source PNG | Gen | Rev | Clean | Reduce | Tex | Import | Prefab | Integr | Notes |
|---|---|---|---|---|---|---|---|---|---|---|
| AR-9 Pulse Rifle | `ar-9-pulse-rifle.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_ar9_pulse.prefab`, `M_wpn_ar9_pulse.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Vector-K SMG | `vector-k-smg.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_vectork_smg.prefab`, `M_wpn_vectork_smg.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Breacher-12 | `breacher-12-shotgun.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_breacher12_shotgun.prefab`, `M_wpn_breacher12_shotgun.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Longbow Railgun | `longbow-railgun.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_longbow_rail.prefab`, `M_wpn_longbow_rail.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Thumper GL | `thumper-gl.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_thumper_plasma.prefab`, `M_wpn_thumper_plasma.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Kestrel .44 | `kestrel-44-revolver.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | [x] | Prefabbed (`wpn_magnum_sidearm.prefab`, `M_wpn_magnum_sidearm.mat`). Wired via `FirstPersonWeaponViewmodel.cs`, `WeaponMuzzleVfx.cs`, `ArenaFirstPersonController.cs`; 99/99 EditMode tests pass (`FPS.Tests.Integration.Editor` 9/9, `FPS.Tests.Art.Editor` 7/7), PlayMode verified in `MainScene`. |
| Arc Tomahawk | `arc-tomahawk.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Weapons/mel_arc_tomahawk.prefab` (`M_mel_arc_tomahawk.mat`, `mel_arc_tomahawk.fbx`, 1024 Cycles-baked textures). Visual check passed; verified via `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.125s). |
| Fang Karambit | `fang-karambit.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Weapons/mel_fang_karambit.prefab` (`M_mel_fang_karambit.mat`, `mel_fang_karambit.fbx`, 1024 Cycles-baked textures). Visual check passed; verified via `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.125s). |
| Ironclad Maul | `ironclad-maul.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Weapons/mel_ironclad_maul.prefab` (`M_mel_ironclad_maul.mat`, `mel_ironclad_maul.fbx`, 1024 Cycles-baked textures). Visual check passed; verified via `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.125s). |
| Sentinel Shock Baton | `sentinel-shock-baton.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Weapons/mel_sentinel_baton.prefab` (`M_mel_sentinel_baton.mat`, `mel_sentinel_baton.fbx`, 1024 Cycles-baked textures). Visual check passed; verified via `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.125s). |
| Splitcore Bloom | `gren_01_splitcore_bloom.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/gren_splitcore_bloom.prefab` (`M_gren_splitcore_bloom.mat`, `gren_splitcore_bloom.fbx`, 3,000 tris, 1024 Cycles-baked textures). Verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.117s). |
| Ember Hound | `gren_02_ember_hound.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/gren_ember_hound.prefab` (`M_gren_ember_hound.mat`, `gren_ember_hound.fbx`, 4,000 tris, 1024 Cycles-baked textures). Verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.117s). |
| Gravwell | `gren_03_gravwell.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/gren_gravwell.prefab` (`M_gren_gravwell.mat`, `gren_gravwell.fbx`, 4,000 tris, 1024 Cycles-baked textures). Verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.117s). |
| Null Pulse | `gren_04_null_pulse.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/gren_null_pulse.prefab` (`M_gren_null_pulse.mat`, `gren_null_pulse.fbx`, 4,000 tris, 1024 Cycles-baked textures). Verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.117s). |
| Veil Canister | `gren_05_veil_canister.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/gren_veil_canister.prefab` (`M_gren_veil_canister.mat`, `gren_veil_canister.fbx`, 3,998 tris, 1024 Cycles-baked textures). Verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass, 0.117s). |
| Viper Lattice | `tac_01_viper_lattice.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/tac_viper_lattice.prefab` (`M_tac_viper_lattice.mat`, `tac_viper_lattice.fbx`, 5,992 tris, 0 non-manifold, 1024 Cycles-baked textures). Visual check passed; verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass). |
| Wisp Decoy | `tac_02_wisp_decoy.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/tac_wisp_decoy.prefab` (`M_tac_wisp_decoy.mat`, `tac_wisp_decoy.fbx`, 3,998 tris, 0 non-manifold, 1024 Cycles-baked textures). Visual check passed; verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass). |
| Palisade Projector | `tac_03_palisade_projector.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/tac_palisade_projector.prefab` (`M_tac_palisade_projector.mat`, `tac_palisade_projector.fbx`, 8,000 tris, 0 non-manifold, 1024 Cycles-baked textures). Visual check passed; verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass). |
| Seeker Eye | `tac_04_seeker_eye.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/tac_seeker_eye.prefab` (`M_tac_seeker_eye.mat`, `tac_seeker_eye.fbx`, 3,000 tris, 0 non-manifold, 1024 Cycles-baked textures). Visual check passed; verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass). |
| Firefly Drone | `tac_05_firefly_drone.png` | [x] | [x] | [x] | [x] | [x] | [x] | [x] | n/a | Imported & prefabbed at `Assets/Resources/Equipment/tac_firefly_drone.prefab` (`M_tac_firefly_drone.mat`, `tac_firefly_drone.fbx`, 6,000 tris, 0 non-manifold, 1024 Cycles-baked textures). Visual check passed; verified via `ImportHandheldAssets` and `FPS.Tests.Art.Editor.dll` (7/7 pass). |
| Hunter-Killer Micro-Swarm drone | `enm_swarm_drone.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Quadruped Breacher Hound | `enm_hound.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |
| Tactical Overwatch Node (airborne) | `enm_overwatch_node.png` | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | [ ] | n/a | |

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
| Urban Mercenary | - | [ ] | [ ] | [ ] | [ ] | [ ] | NO CONCEPT ART YET (slot 08) |
| Spec-Ops Commander | `09_SpecOps_Commander_Concept.png` | [x] | [ ] | [ ] | [ ] | [ ] |  |

Operators not listed above have no pipeline state yet. Concept slot numbers: 00 Phantom, 01 Vanguard, 02 Aegis, 03 Pulse, 04 Marksman, 05 Breacher, 06 Cyber Infiltrator, 07 Arctic, 08 Urban Mercenary, 09 Commander.
