# ASSET_SOURCES.md — P1 Round 3 Provenance & Licences

Last updated: 2026-12-26 (Phase 0 staging). Free pipeline only — no Tripo.

## Characters & Animations
| Asset / File | Source | Author | Licence | Plan | Date |
|---|---|---|---|---|---|
| `fp_arms_source.fbx` | Mixamo (`SWAT GUY`, T-Pose, With Skin) | Adobe Mixamo | Mixamo Royalty-Free (confirm EULA before release) | Free | 2026-12-26 |
| `anim_idle.fbx` .. `anim_death.fbx` (10 core clips) | Mixamo | Adobe Mixamo | Mixamo Royalty-Free | Free | 2026-12-26 |
| `anim_death_dying.fbx`, `anim_death_dying_1.fbx`, `anim_death_backwards.fbx`, `anim_death_right.fbx`, `anim_death_headshot.fbx` (5 death variations) | Mixamo (`Ch15_nonPBR@*`) | Adobe Mixamo | Mixamo Royalty-Free | Free | 2026-12-26 |
| `Bonus/anim_bonus_*.fbx` (8 bonus clips) | Mixamo (`Ch15_nonPBR@*`) | Adobe Mixamo | Mixamo Royalty-Free | Free | 2026-12-26 |

## Weapons (Concept PNGs staged; 3D pending Phase 4)
| Asset / File | Source | Author | Licence | Plan | Date |
|---|---|---|---|---|---|
| `wpn_valkyrie_lmg.png`, `wpn_spectre_pdw.png`, `wpn_anvil_battle_rifle.png`, `wpn_viper_machine_pistol.png`, `wpn_talon_tac_9mm.png` (facing right) | User Downloads (AI concept PNG) | James / AI generator | Prototype — review before release | Free | 2026-12-26 |
| `wpn_helix_burst_ar.png`, `wpn_vortex_auto_shotgun.png`, `wpn_obsidian_amr.png` (facing LEFT — flip in Blender) | User Downloads (AI concept PNG) | James / AI generator | Prototype — review before release | Free | 2026-12-26 |

## Environment Textures (2 raw staged; 8 missing/PENDING)
| Asset / File | Source | Author | Licence | Plan | Date |
|---|---|---|---|---|---|
| `tex_cables_conduit_trim.png` | Meshy AI (`Meshy_AI_Conduit Cables Wall Texture.png`) | Meshy AI | Check Meshy free-tier licence before release | Free | 2026-12-26 |
| `tex_dirt_gravel_ground.png` | Meshy AI (`Meshy_AI_Dusty Gravel Dirt Texture.png`) | Meshy AI | Check Meshy free-tier licence before release | Free | 2026-12-26 |

## Audio (SFX — Freesound CC0 & Kenney CC0)
| Asset / File | Source | Author | Licence | Plan | Date |
|---|---|---|---|---|---|
| `sfx_reload_lmg.wav` | Freesound `363168` | samsterbirdies | CC0 | Free | 2026-12-26 |
| `sfx_reload_smg.wav` | Freesound `677160` | serutonin-deprivd | CC0 | Free | 2026-12-26 |
| `sfx_reload_heavy.wav` | Freesound `881369` | serutonin-deprivd | CC0 | Free | 2026-12-26 |
| `sfx_reload_pistol.wav` | Freesound `486165` | ruben_uitenweerde | CC0 | Free | 2026-12-26 |
| `sfx_dryfire_01.wav` | Freesound `399116` | fastson | CC0 | Free | 2026-12-26 |
| `sfx_dryfire_pistol.wav` | Freesound `486226` | ruben_uitenweerde | CC0 | Free | 2026-12-26 |
| `sfx_dryfire_9mm.wav` | Freesound `674568` | serutonin-deprivd | CC0 | Free | 2026-12-26 |
| `sfx_dryfire_trigger.wav` | Freesound `589848` | noonerbear | CC0 | Free | 2026-12-26 |
| `sfx_hurt_male_01.wav` | Freesound `547201` | mrfossy | CC0 | Free | 2026-12-26 |
| `sfx_hurt_male_02.wav` | Freesound `547202` | mrfossy | CC0 | Free | 2026-12-26 |
| `sfx_hurt_female_01.wav` | Freesound `368843` | skyraevoicing | CC0 | Free | 2026-12-26 |
| `sfx_tether_ratchet.wav` | Freesound `689528` | inmotionaudio | CC0 | Free | 2026-12-26 |
| `sfx_tether_pulley.wav` | Freesound `366757` | anandthethird | CC0 | Free | 2026-12-26 |
| `sfx_zipline_ride.ogg` | Freesound `654329` | phila014 | CC0 | Free | 2026-12-26 |
| `sfx_drone_uav_loop.ogg` | Freesound `552685` | andreauomogatto | CC0 | Free | 2026-12-26 |
| `sfx_cannon_boom.wav` | Freesound `186930` | readeonly | CC0 | Free | 2026-12-26 |
| `sfx_amb_metallic_drone_loop.ogg` | Freesound `854350` | kkenny101 | CC0 | Free | 2026-12-26 |
| `sfx_fire_temp_*.wav`, `sfx_explosion_crunch.wav`, `sfx_door_*.wav`, `sfx_shield_forcefield_loop.ogg`, `sfx_jetpack_thruster_loop.ogg` | `kenney_sci-fi-sounds.zip` | Kenney | CC0 | Free | 2026-12-26 |
| `sfx_footstep_*.wav`, `sfx_impact_*.wav` | `kenney_impact-sounds.zip` | Kenney | CC0 | Free | 2026-12-26 |
| `sfx_dash_vector.wav`, `sfx_pickup_powerup.wav`, `sfx_emp_zap.wav` | `kenney_digital-audio.zip` | Kenney | CC0 | Free | 2026-12-26 |
| `sfx_ui_*.wav` | `kenney_interface-sounds.zip` | Kenney | CC0 | Free | 2026-12-26 |

> **PENDING (Trimmed 2026-12-26):** `sfx_drone_uav_loop.ogg` (8.0s seamless loop, 75,522 B), `sfx_reload_pistol.wav` (2.022s, 178,386 B), `sfx_dryfire_pistol.wav` (0.2s, 17,684 B), and `sfx_dryfire_trigger.wav` (0.277s, 24,446 B) trimmed from untouched originals in `%USERPROFILE%\Downloads` via `Tools/trim_oversized_sfx.py`.
> **PENDING:** Real firearm gunshot SFX (rifle, SMG, pistol, shotgun, sniper/AMR) are NOT yet in `Downloads`. `sfx_fire_temp_*.wav` remain explicitly labeled temporary Kenney sci-fi sounds (`RealGunshotSfxAvailable = false`).
> **PENDING:** 8 environment textures remain missing from `Downloads` (`tex_wood_planks_weathered`, `tex_wood_plywood_osb`, `tex_concrete_bunker_ribbed`, `tex_concrete_cracked_asphalt`, `tex_corrugated_metal_rusted`, `tex_painted_plaster_scuffed`, `tex_brick_industrial`, `tex_reinforced_glass_wired`).
> **PENDING:** Hunyuan3D-2 outputs (Phase 4) remain PROTOTYPE until licence review (`docs/third-party-licenses/Hunyuan3D-2/README.md`). Release plan: Australia only.
