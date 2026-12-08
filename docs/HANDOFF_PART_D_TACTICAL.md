# Handoff: Part D - Tactical Equipment (5 items)

**Date:** 2026-12-08
**Repo:** `C:\Users\james\Documents\Workspace\01_Projects\android-games\games\fps-levels`
**Branch / HEAD:** `main` @ `48d22f1` (Part C pushed). Part D has nothing committed yet.
**Guide:** `C:\Users\james\Downloads\FPS_Asset_Guide.pdf` (Part D)

Read first: `docs/ASSET_SPEC.md`, `docs/ASSET_STATUS.md`, `AGENTS.md`.

## Done so far
- Part A Firearms (6), Part B Melee (4, `a4864e4`), Part C Grenades (5, `48d22f1`): imported, prefabbed, `FPS.Tests.Art.Editor` 7/7, pushed.
- Part D Sprint 1-2 DONE and REVIEWED (verifier opened the contact sheet). All 5 raw GLBs exist in `Assets/Art/Weapons/3D weapon assets/`, untracked in git (correct, never commit them):
  `tac_01_viper_lattice`, `tac_02_wisp_decoy`, `tac_03_palisade_projector`, `tac_04_seeker_eye`, `tac_05_firefly_drone` (each `_hunyuan3d-2mini_raw.glb`, `_input_rgba.png`, `_metadata.json`).
- Contact sheet: `_review/contact_tactical_20261203.png` (untracked, do not commit).
- Verdict: **KEEP all 5.** Silhouettes match the concepts.

## Remaining: Sprints 3-6 (not started)
Items (`Assets\Art\Weapons\` source PNGs):

| Item | Asset ID | Size (longest) | Pivot | Tris | Tex | Watch out |
|---|---|---|---|---|---|---|
| Viper Lattice | `tac_viper_lattice` | 0.25 m | bottom centre | 6k | 1024 | Front (+Z) = the grille/emitter face. Legs must stay on y=0. |
| Wisp Decoy | `tac_wisp_decoy` | 0.10 m | bottom centre | 4k | 1024 | Thin legs and antenna may thin out or snap when reduced. |
| Palisade Projector | `tac_palisade_projector` | 0.45 m | bottom centre | 8k | 1024 | Wide thin top bar. Front (+Z) = the face the bar projects toward. |
| Seeker Eye | `tac_seeker_eye` | 0.07 m | bottom centre | 3k | 1024 | Tiny. Keep the lens and side nubs readable. |
| Firefly Drone | `tac_firefly_drone` | 0.14 m | CENTRE | 6k | 1024 | Thin rotor rings and arms. Front (+Z) = the nose end. |

## Rules that differ from earlier parts
- **Tactical pivot = bottom centre**, so the item sits flat on y = 0. Firefly Drone is the exception: pivot at its centre.
- **No empties** (no Muzzle, no HitEdge).
- **Orientation is per item, not "longest axis".** The grenade script aligned the longest axis. Tactical items are not long and thin, so aim each one by its function (front = the direction it faces or fires). Use the verified FBX settings from `ASSET_SPEC.md`: `axis_forward="-Z"`, `axis_up="Y"`, `bake_space_transform=True`, `apply_scale_options="FBX_SCALE_ALL"`; in Blender the front is `-Y`, up is `+Z`. Compute the rotation once from the raw mesh. Never stack incremental rotations on an existing FBX.
- Prefab folder: `Assets/Resources/Equipment/<id>.prefab`, material `M_<id>.mat` (shader `VanguardBreach/URP/WeaponSurface`). Equipment.meta already exists from Part C.
- Do NOT touch `DefaultCatalogRegistry`, `OperatorRegistry`, `FPS.Core`, stats, hitboxes, NavMesh, networking.

## Known pitfalls (from Parts A-C)
1. Never overwrite raw GLBs or source PNGs.
2. Textures must be real Cycles bakes at 1024: `_BaseMap.png` and `_Normal.png` with real detail and distinct non-flat sizes. `_Mask.png` is the 14,357 B black fallback (accepted).
3. Orientation was wrong twice in Part B. Check the FBX axes in Blender BEFORE importing to Unity. In Unity, at rotation (0,0,0): +Y up, +Z = the item's front.
4. If an FBX needs a quick orientation fix, rotate the mesh in Blender once and re-export. UVs and baked textures survive a pure rotation, so no re-bake.
5. Unity cannot run in batchmode while the Editor is open. Close the Editor first, or ask the user to run `Tools > Vanguard > Import Hand-held Assets`.
6. Git hygiene: commit ONLY `_game_ready/tac_*`, `_game_ready/M_tac_*`, `Assets/Resources/Equipment/tac_*` (plus `.meta`), changed `Tools/*.py`, and `docs/ASSET_STATUS.md`. Never commit raw GLBs, `_input_rgba.png`, `_metadata.json`, `_work/`, `_review/`, `Assets/Art/Videos*`, or `ProjectSettings/Packages/com.unity.probuilder/Settings.json`.

## Sprint plan
- **Sprint 3:** clean, orient, reduce to budget, UV, Cycles bake into `_game_ready/`. Report tris, non-manifold (must be 0), bounding box, texture sizes. Stop for review.
- **Sprint 4-5:** Unity import, prefabs, materials, `FPS.Tests.Art.Editor`, visual check beside `op_vanguard`, update `docs/ASSET_STATUS.md` with evidence.
- **Sprint 6:** commit and push, report hash and `git status --short`.

## Verifier checklist (per sprint)
- Files exist with non-zero, distinct sizes.
- Open the baked `_BaseMap.png` and `_Normal.png` with `read_file`. Reject flat or solid colour.
- FBX bounding box in Blender matches target size, item sits on y=0 (or centred for the drone), and no empties are present.
- Unity gizmo check: +Y up, front on +Z.
- Triangles within budget, 0 non-manifold, textures 1024.
- `git status` and `git diff`: no stray files, no raw overwrites.
