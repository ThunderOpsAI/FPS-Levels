# FPS-Levels P1 round 3: agent instructions (free pipeline only)

No Tripo. 3D comes from local Hunyuan, Blender scripts and Mixamo.

Repo: `C:\Users\james\Documents\Workspace\01_Projects\android-games\games\fps-levels`
Source folder: `%USERPROFILE%\Downloads`
Read first: `AGENTS.md`, `HANDOVER.md`, `docs/ASSET_SPEC.md`, `docs/ASSET_STATUS.md`, `docs/AGENT_PITFALLS.md`, `new skills/3d-asset-generation/SKILL.md`.

## Already done (do not remake)
Jetpack, cargo rover, tether drone, thruster belt, glide wing, exo-legs, mag boots, recon drone, capacitor cell, tether anchor, blast door, ramp and stairs, floor and deck, railings, 9 textures, 4 VFX images. PlayMode is UNVERIFIED for these.
`tac_armored_gloves` has no fingers and cannot be used as first-person hands. Keep the files; replace it with `fp_arms`.

## Roles
- **Orch:** phases, editor scripts, docs, gates.
- **Hydrogen Worker:** Hunyuan, Blender, rigging, baking.
- **James:** approves gates and accepts licences.

## Do not
- Do not overwrite or delete existing files or raw models.
- Do not edit `FPS.Core`, catalogs, stats, colliders or level layout before phase 9.
- Do not make the level 1 outro or level 2 intro cutscenes.
- Do not claim Imported, Prefabbed or verified without evidence.

## Phase 0: preflight and move files
1. Report current Console errors, failing tests, and the open issues in `HANDOVER.md`.
2. Downloads are often named `image (N).png`. Open each new file, match it to the guide, rename it in Downloads to the name below, show James the old-to-new table and **wait for approval**. Never guess.
3. Run from the repo root (missing optional images are fine):

```powershell
$dl = Join-Path $env:USERPROFILE 'Downloads'
$map = [ordered]@{
  'fp_arms_source.fbx' = 'Assets\Art\Characters\FPArms\RawModels'
  'trv_zipline_kit.png' = 'Assets\Art\Environment\ConceptArt'
  'wpn_valkyrie_lmg.png' = 'Assets\Art\Weapons'
  'wpn_spectre_pdw.png' = 'Assets\Art\Weapons'
  'wpn_anvil_battle_rifle.png' = 'Assets\Art\Weapons'
  'wpn_helix_burst_ar.png' = 'Assets\Art\Weapons'
  'wpn_vortex_auto_shotgun.png' = 'Assets\Art\Weapons'
  'wpn_obsidian_amr.png' = 'Assets\Art\Weapons'
  'wpn_viper_machine_pistol.png' = 'Assets\Art\Weapons'
  'wpn_talon_tac_9mm.png' = 'Assets\Art\Weapons'
  'bld_guardhouse_checkpoint.png' = 'Assets\Art\Environment\ConceptArt'
  'bld_maintenance_shed.png' = 'Assets\Art\Environment\ConceptArt'
  'bld_comms_relay_shack.png' = 'Assets\Art\Environment\ConceptArt'
  'bld_med_bay_bunker.png' = 'Assets\Art\Environment\ConceptArt'
  'tex_wood_planks_weathered.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_wood_plywood_osb.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_concrete_bunker_ribbed.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_concrete_cracked_asphalt.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_corrugated_metal_rusted.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_painted_plaster_scuffed.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_brick_industrial.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_reinforced_glass_wired.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_cables_conduit_trim.png' = 'Assets\Art\Environment\Textures\Raw'
  'tex_dirt_gravel_ground.png' = 'Assets\Art\Environment\Textures\Raw'
  'anim_idle.fbx' = 'Assets\Art\Characters\Animations'
  'anim_run.fbx' = 'Assets\Art\Characters\Animations'
  'anim_strafe_left.fbx' = 'Assets\Art\Characters\Animations'
  'anim_strafe_right.fbx' = 'Assets\Art\Characters\Animations'
  'anim_jump.fbx' = 'Assets\Art\Characters\Animations'
  'anim_crouch_idle.fbx' = 'Assets\Art\Characters\Animations'
  'anim_shoot_rifle.fbx' = 'Assets\Art\Characters\Animations'
  'anim_reload.fbx' = 'Assets\Art\Characters\Animations'
  'anim_hit.fbx' = 'Assets\Art\Characters\Animations'
  'anim_death.fbx' = 'Assets\Art\Characters\Animations'
}
foreach ($f in $map.Keys) {
  $src = Join-Path $dl $f
  if (-not (Test-Path $src)) { Write-Host "MISSING  $f"; continue }
  New-Item -ItemType Directory -Force $map[$f] | Out-Null
  $to = Join-Path $map[$f] $f
  if (Test-Path $to) { Write-Host "SKIPPED (exists)  $to"; continue }
  Move-Item $src $to
  Write-Host "MOVED  $to"
}
New-Item -ItemType Directory -Force 'Assets\Audio\SFX' | Out-Null
Get-ChildItem $dl -File | Where-Object { $_.Name -match '^sfx_.*\.(wav|ogg)$' } | ForEach-Object {
  $to = Join-Path 'Assets\Audio\SFX' $_.Name
  if (Test-Path $to) { Write-Host "SKIPPED (exists)  $to" } else { Move-Item $_.FullName $to; Write-Host "MOVED  $to" }
}
```

4. Log each file in `docs/ASSET_SOURCES.md`: source URL, author, licence, plan (free or paid), date.

**Gate: James approves the move report.**

## Phase 1: first-person arms (from a Mixamo character)
Input `fp_arms_source.fbx`, a rigged Mixamo character. In Blender keep only the forearm, hand and finger geometry and bones (select by vertex weight), cap the open elbow ends, max 12,000 tris, replace materials with graphite and titanium with cyan trim, 2048 textures. Put this in `Tools/make_fp_arms.py`. Render an open pose and a fist pose. If the source has no finger bones, stop and ask James for another character. Do not use Hunyuan for hands.
**Gate: James checks both renders.**

## Phase 2: zipline kit
Add `trv_zipline_kit` (post and trolley, separate) to the modular kit script. Max 3,000 tris.

## Phase 3: textures
Extend `Tools/process_env_textures.py` for the 10 new `tex_` files. 1024 px, seamless, BaseMap, Normal, MetallicSmoothness. Glass keeps alpha.
**Gate: tiling contact sheet.**

## Phase 4: weapons (art only)
Eight `wpn_` images through Hunyuan, then the existing clean, reduce and bake scripts, category `firearm`. Follow ASSET_SPEC sizes and budgets. Do not add stats yet.
**Gate: James marks each Keep / Reroll / Reject.**

## Phase 5: attachments
Write `Tools/generate_attachments.py` (no images needed). Build all 34 parts from the table, 500 to 1,500 tris, pivot at the mount point, +Z forward.

| ID | Shape |
|---|---|
| att_opt_reflex_dot | open window red-dot sight |
| optic_holo_reflex | boxy holographic sight |
| optic_recon_25x | short 2.5x prism scope |
| att_opt_lpvo_6x | slim variable scope with throw lever |
| att_opt_sniper_10x | long scope with turrets and sunshade |
| optic_thermal_threat | chunky thermal sight with square lens |
| att_opt_canted_iron | offset folding iron sights |
| barrel_suppressor | plain tube suppressor |
| att_brl_suppressor_hex | hexagonal suppressor |
| att_brl_compensator | short muzzle with top ports |
| att_brl_muzzle_brake | wide three-chamber brake |
| att_brl_flash_hider | three open prongs |
| barrel_rifled_choke | shotgun choke with toothed tip |
| barrel_accelerator | long barrel with cyan accelerator rings |
| att_brl_short_cqb | short fluted barrel |
| att_grp_vertical_foregrip | straight ribbed grip |
| att_grp_angled_foregrip | wedge-shaped grip |
| att_grp_stubby_grip | very short ribbed grip |
| att_grp_bipod_folded | two legs folded flat |
| att_grp_laser_peq | flat rectangular laser module |
| att_grp_tac_flashlight | cylindrical torch with rail clamp |
| att_grp_underbarrel_gl | short single-tube launcher |
| att_mag_extended_45 | long curved magazine |
| mag_extended_drum | twin drum magazine |
| mag_speed_pull | magazine with pull loop |
| mag_heat_vent | magazine with vent slots |
| att_mag_coupled | two magazines clamped side by side |
| att_mag_battery_cell | rectangular power cell with cyan window |
| att_stk_skeleton | open frame stock |
| att_stk_heavy_cheek | solid stock with raised cheek rest |
| att_stk_collapsed_wire | two-rod wire stock |
| att_sig_cryo_coil | frosted coil around a short sleeve |
| att_sig_arc_capacitor | capacitor with two arc prongs |
| att_sig_emp_core | caged glowing core module |

**Gate: contact sheet.**

## Phase 6: buildings
Script-build the four `bld_` structures (images optional) in the modular style, with simple separate collision meshes. Do not place them in levels yet.

## Phase 7: Unity import
Extend `AssetImportSetup.cs`: attachments to `Assets/Resources/Attachments/`, weapons as the existing weapon prefabs, buildings to `Resources/Environment/`, arms to `Resources/Characters/`. James runs the import menu. Run the Art tests.

## Phase 8: animation, audio, effects
- Retarget `anim_` clips through Unity Humanoid. Fix any A-pose.
- Show the rigged arms in `FirstPersonWeaponViewmodel.cs`; key idle, fire, reload, sprint, ADS, melee, throw.
- Add a pooled audio player in `FPS.View.Feel` for `Assets/Audio/SFX`. Report missing sounds.
- Wire the four existing `M_vfx_` materials into pooled particles.
- HUD labels: "Grappling Hook" to "Tether Drone", "Phase Blink" to "Vector Dash" (if the label is outside `FPS.Core`).

## Phase 9: gameplay (needs "approve phase 9")
Show a plan and tests first.
1. Pickups: Glide Wing (Vanguard, 6 s glide), Exo-Legs (Aegis, double jump and 3 m landing shockwave), Grip Boots (Phantom, 3 s wall run), Recon UAV (Marksman, marks enemies within 12 m for 8 s), Overdrive Cell (Pulse, two dash charges).
2. Catalog entries and stats for the 8 new weapons. `wpn_talon_tac_9mm` avoids a clash with Kestrel .44.
3. These 9 attachment IDs already exist, so only wire the art: optic_holo_reflex, optic_recon_25x, optic_thermal_threat, barrel_suppressor, barrel_rifled_choke, barrel_accelerator, mag_extended_drum, mag_speed_pull, mag_heat_vent.
4. The other 25 are new entries. Underbarrel and stock slots need designing first.
5. Place the buildings in Level 1 with collision; re-test spawns and routes.

## After every phase
Update `docs/ASSET_STATUS.md` with evidence, commit with `.meta` files, and report what is UNVERIFIED and one next action.
