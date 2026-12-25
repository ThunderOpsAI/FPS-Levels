# ASSET_SPEC.md - conventions for imported assets

**Status: APPROVED (2026-12-03).** Verified in Unity 6 (`wpn_ar9_pulse` imported, prefabbed, and checked next to `op_vanguard`).

## Two tiers
- **Tier A - static (do first, for everything).** One mesh, one material, correct scale, forward axis and pivot, the minimum empties, textures, prefab. Fast, and enough to see every asset in the game.
- **Tier B - parts (later, per asset, when the game needs it).** Separate moving parts, sockets and hinge pivots, for reloads, attachments and animation. Do not start Tier B for an asset until its Tier A prefab works in Unity.

## Units, axes, pivots
Units: metres. Unity axes: +Y up, +Z forward. Blender export settings must be chosen so that, after Unity import, the model's front points along +Z with rotation (0,0,0) and scale (1,1,1). Blender FBX exporter settings: `axis_forward="-Z"`, `axis_up="Y"`, `bake_space_transform=True`, `apply_scale_options="FBX_SCALE_ALL"` (with the model's front aligned to Blender `-Y`). `[x] export settings verified in Unity`.

| Category | Pivot (origin) | Front (+Z) | Empties (Tier A) |
|---|---|---|---|
| Firearm | at the pistol grip, where the palm sits | muzzle | `Muzzle` at the barrel tip |
| Melee | at the grip centre | striking end (blade tip, axe head, maul face) | `HitEdge` at the striking point |
| Grenade | centre of the body | top of the grenade | none |
| Tactical | bottom centre (sits flat on y = 0) | the direction it faces or fires (Viper Lattice emitter face) | none (Firefly Drone: pivot at centre) |
| Enemy robot | drones: centre. Hound: centre between the feet | front of the robot | none |

## Assets, sizes and budgets
Sizes are targets from the concept proportions. Triangle budgets are starting points until profiled on a real mid-range Android device.

| Asset | Source PNG | Game ID | Longest side | Pivot | LOD0 tris | Tex | Prefab folder |
|---|---|---|---|---|---|---|---|
| AR-9 Pulse Rifle | `ar-9-pulse-rifle.png` | `wpn_ar9_pulse` | 0.80 m | pistol grip | 15k | 2048 | Resources/Weapons |
| Vector-K SMG | `vector-k-smg.png` | `wpn_vectork_smg` | 0.48 m | pistol grip | 12k | 2048 | Resources/Weapons |
| Breacher-12 | `breacher-12-shotgun.png` | `wpn_breacher12_shotgun` | 0.90 m | pistol grip | 15k | 2048 | Resources/Weapons |
| Longbow Railgun | `longbow-railgun.png` | `wpn_longbow_rail` | 1.05 m | pistol grip | 18k | 2048 | Resources/Weapons |
| Thumper GL | `thumper-gl.png` | `wpn_thumper_plasma` | 0.62 m | foregrip/pistol grip | 14k | 2048 | Resources/Weapons |
| Kestrel .44 | `kestrel-44-revolver.png` | `wpn_magnum_sidearm` | 0.27 m | grip | 8k | 1024 | Resources/Weapons |
| Arc Tomahawk | `arc-tomahawk.png` | `mel_arc_tomahawk` | 0.40 m | handle grip | 7k | 1024 | Resources/Weapons |
| Fang Karambit | `fang-karambit.png` | `mel_fang_karambit` | 0.20 m | finger ring/grip | 5k | 1024 | Resources/Weapons |
| Ironclad Maul | `ironclad-maul.png` | `mel_ironclad_maul` | 0.60 m | handle grip | 8k | 1024 | Resources/Weapons |
| Sentinel Shock Baton | `sentinel-shock-baton.png` | `mel_sentinel_baton` | 0.50 m | grip | 6k | 1024 | Resources/Weapons |
| Splitcore Bloom | `gren_01_splitcore_bloom.png` | `gren_splitcore_bloom` | 0.09 m | centre | 3k | 1024 | Resources/Equipment |
| Ember Hound | `gren_02_ember_hound.png` | `gren_ember_hound` | 0.14 m | centre | 4k | 1024 | Resources/Equipment |
| Gravwell | `gren_03_gravwell.png` | `gren_gravwell` | 0.10 m | centre | 4k | 1024 | Resources/Equipment |
| Null Pulse | `gren_04_null_pulse.png` | `gren_null_pulse` | 0.12 m | centre | 4k | 1024 | Resources/Equipment |
| Veil Canister | `gren_05_veil_canister.png` | `gren_veil_canister` | 0.14 m | centre | 4k | 1024 | Resources/Equipment |
| Viper Lattice | `tac_01_viper_lattice.png` | `tac_viper_lattice` | 0.18 m | bottom centre | 6k | 1024 | Resources/Equipment |
| Wisp Decoy | `tac_02_wisp_decoy.png` | `tac_wisp_decoy` | 0.10 m | bottom centre | 4k | 1024 | Resources/Equipment |
| Palisade Projector | `tac_03_palisade_projector.png` | `tac_palisade_projector` | 0.24 m | bottom centre | 8k | 1024 | Resources/Equipment |
| Seeker Eye | `tac_04_seeker_eye.png` | `tac_seeker_eye` | 0.10 m | bottom centre | 3k | 1024 | Resources/Equipment |
| Firefly Drone | `tac_05_firefly_drone.png` | `tac_firefly_drone` | 0.20 m | centre | 6k | 1024 | Resources/Equipment |
| Hunter-Killer Micro-Swarm drone | `enm_swarm_drone.png` | `enm_swarm_drone` | 0.28 m | centre | 7k | 1024 | Resources/Enemies |
| Quadruped Breacher Hound | `enm_hound.png` | `enm_hound` | 0.80 m | feet centre | 12k | 2048 | Resources/Enemies |
| Tactical Overwatch Node (airborne) | `enm_overwatch_node.png` | `enm_overwatch_node` | 0.90 m | centre | 10k | 2048 | Resources/Enemies |
| Proxy Carbine (PROPOSED) | `proxy-carbine.png` | `wpn_proxy_carbine` | 0.62 m | pistol grip | 12k | 2048 | Resources/Weapons |
| Lancer (PROPOSED) | `lancer-marksman-rifle.png` | `wpn_lancer_ai` | 0.95 m | pistol grip | 16k | 2048 | Resources/Weapons |
| Chorus (PROPOSED) | `chorus-scatter-pulse.png` | `wpn_chorus_pulse` | 0.55 m | pistol grip | 11k | 2048 | Resources/Weapons |
| Needle (PROPOSED) | `needle-pulse-pistol.png` | `wpn_needle_pulse` | 0.22 m | grip | 7k | 1024 | Resources/Weapons |
| Sentry Turret (PROPOSED) | `enm_sentry_turret.png` | `enm_sentry_turret` | 0.90 m tall | bottom centre | 12k | 2048 | Resources/Enemies |
| Ablative Plate (PROPOSED) | `pickup_ablative_plate.png` | `pickup_ablative_plate` | 0.30 m | bottom centre | 4k | 1024 | Resources/Equipment |
| Tactical Military Jetpack (PROPOSED) | `tac_military_jetpack.png` | `tac_military_jetpack` | 0.55 m | centre | 8k | 1024 | Resources/Equipment |
| Tactical Cargo Rover (PROPOSED) | `tac_cargo_rover.png` | `tac_cargo_rover` | 0.70 m | bottom centre | 10k | 1024 | Resources/Equipment |
| Tactical Armored Gloves (PROPOSED) | `tac_armored_gloves.png` | `tac_armored_gloves` | 0.25 m | centre | 6k | 1024 | Resources/Equipment |
| Tactical Tether Drone (PROPOSED) | `tac_tether_drone.png` | `tac_tether_drone` | 0.30 m | centre | 7k | 1024 | Resources/Equipment |
| Tactical Thruster Belt (PROPOSED) | `tac_thruster_belt.png` | `tac_thruster_belt` | 0.45 m | centre | 7k | 1024 | Resources/Equipment |
| Tactical Glide Wing (PROPOSED) | `tac_glide_wing.png` | `tac_glide_wing` | 1.10 m | centre | 8k | 1024 | Resources/Equipment |
| Tactical Leg Exoskeleton (PROPOSED) | `tac_leg_exoskeleton.png` | `tac_leg_exoskeleton` | 0.90 m | bottom centre | 10k | 1024 | Resources/Equipment |
| Tactical Mag Boots (PROPOSED) | `tac_mag_boots.png` | `tac_mag_boots` | 0.35 m | bottom centre | 6k | 1024 | Resources/Equipment |
| Tactical Recon Drone (PROPOSED) | `tac_recon_drone.png` | `tac_recon_drone` | 0.30 m | centre | 7k | 1024 | Resources/Equipment |
| Tactical Capacitor Cell (PROPOSED) | `tac_capacitor_cell.png` | `tac_capacitor_cell` | 0.25 m | bottom centre | 5k | 1024 | Resources/Equipment |
| Tether Anchor Point (PROPOSED) | `trv_tether_anchor.png` | `trv_tether_anchor` | 0.60 m | wall back-centre | 4k | 1024 | Resources/Environment |
| Sliding Blast Door & Frame (PROPOSED) | `env_blast_door.png` | `env_blast_door` | 4.00 m | bottom centre | 8k | 1024 | Resources/Environment |
| Ramp, Stairs & Ladder (PROPOSED) | `env_ramp_stairs_ladder.png` | `env_ramp_stairs_ladder` | 4.00 m | bottom centre | 8k | 1024 | Resources/Environment |
| Floor, Roof & Deck Panels (PROPOSED) | `env_floor_roof_deck.png` | `env_floor_roof_deck` | 4.00 m | bottom centre | 6k | 1024 | Resources/Environment |
| Railings & Parapets (PROPOSED) | `env_railing_parapet.png` | `env_railing_parapet` | 4.00 m | bottom centre | 6k | 1024 | Resources/Environment |

Texture sizes: 2048 for firearms, Hound and Node; 1024 for everything else. Import as ASTC for Android (6x6 for base and mask, 5x5 for normal).

## Material and textures
One material per asset, named `M_<id>`, using shader `VanguardBreach/URP/WeaponSurface`.
- `<id>_BaseMap.png` colour (graphite polymer and dark titanium, wear from curvature and AO)
- `<id>_Normal.png` tangent-space normal, baked from the raw generated mesh onto the reduced mesh
- `<id>_Mask.png` packed mask: R = accent/circuit (cyan on player gear, amber on enemy robots), G = panel lines, B = heat vents
Unique, non-overlapping UVs are required (the mask needs them). No roughness or metal map: those are shader values.

## Prefab convention
`Assets/Resources/Weapons/<id>.prefab` for firearms and melee, `Assets/Resources/Equipment/<id>.prefab` for grenades and tactical, `Assets/Resources/Enemies/<id>.prefab` for robots. This mirrors the existing `Assets/Resources/Operators/op_<name>.prefab`. Operator prefabs keep `modelPrefabPath` from `OperatorRegistry.cs`, material slot 1 = team-colour trim.
Firearm IDs match `DefaultCatalogRegistry.cs`. All other IDs here are NEW and not registered anywhere.

## Folders (inside `Assets/Art/Weapons/3D weapon assets/`)
- `<stem>_hunyuan3d-2mini_raw.glb`, `_input_rgba.png`, `_metadata.json` - generator output, never edited
- `_rerolls/seedNNN/` - re-rolls
- `_review/` - contact sheets
- `_work/` - exchange and reduced FBX plus reports
- `_game_ready/` - final `<id>.fbx` plus its three textures

## Tier B part lists (when you get there)
| Asset | Separate parts | Sockets / empties |
|---|---|---|
| AR-9 | Mag, ChargingHandle, Selector | EjectPort, Grip_Left, Sight_Anchor, Socket_Optic, Socket_Muzzle, Socket_Underbarrel |
| Vector-K | Mag, FoldingStock, ChargingHandle, ForwardGrip | as AR-9 |
| Breacher-12 | PumpForend (slides on barrel axis), SideSaddle, Safety | EjectPort, Grip_Left, Sight_Anchor |
| Longbow | Mag, Bolt, Scope | Socket_Optic, Socket_Muzzle, Sight_Anchor |
| Thumper | Drum (pivot on drum axis), ForeGrip | Grip_Left, Sight_Anchor |
| Kestrel | Cylinder (pivot on axis), Hammer, Trigger | Grip_Left, Sight_Anchor |
| Melee | none needed | HitEdge |
| Drones | rotors as separate nodes | none |

## Never in an art pass
Catalog entries, stats, hitboxes, abilities, AI, netcode, `FPS.Core`. Never overwrite a source or raw file. Never mark a stage done without evidence.

## Per-asset checklist
- [ ] Source PNG and raw GLB untouched
- [ ] Silhouette matches the concept (side view)
- [ ] Size, forward axis and pivot as in the table
- [ ] Triangles within budget, 0 non-manifold edges, UVs unique
- [ ] Imported in Unity: scale looks right beside `op_vanguard` (about 1.8 m tall)
- [ ] Material not pink, normal map looks right, accent shows
- [ ] Console clean, `FPS.Tests.Art.Editor` passes
- [ ] `docs/ASSET_STATUS.md` updated with evidence
