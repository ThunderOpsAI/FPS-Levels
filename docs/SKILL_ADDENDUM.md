# Addendum for new skills/3d-asset-generation/SKILL.md

Paste these changes into the skill. Nothing else in the skill needs to change.

## 1. Batch mode (replaces the one-asset-per-run advice for LOCAL generation)
`Tools/generate_hunyuan_weapon.py` accepts several `--input` files and processes them one after another, loading the model once. Local generation costs nothing per asset, so batch by STAGE, not by asset:
1. Generate all raws in one run.
2. Make one contact sheet and let the user review.
3. Clean, reduce and texture the keepers in one batch.
4. Import and prefab in one Unity run.
Keep "one asset per run" only for paid or credit-based providers.

## 2. Read these before any asset task
`docs/ASSET_SPEC.md` (categories, scale, pivot, budgets, textures, prefab paths) and `docs/ASSET_STATUS.md` (current state). Update the status file at the end, with evidence.

## 3. Tier A / Tier B
Default is Tier A (static mesh, minimum empties). Tier B (separate parts, sockets) only when the user asks for one named asset and its Tier A prefab already works.

## 4. Corrections to old paths
- There is no `Assets/WeaponArmory`. Source art is `Assets/Art/Weapons`; generated output is `Assets/Art/Weapons/3D weapon assets`; prefabs go to `Assets/Resources/<Weapons|Equipment|Enemies>/`.
- `Tools/rig_vanguard.py` has Vanguard's paths hard-coded. Operators need `Tools/rig_operator.py` with arguments.
- The cleanup script that creates `<stem>_unity_exchange.fbx` was not saved to `Tools/`. Save it as `Tools/clean_asset_exchange.py`.

## 5. New statuses
Add `Reduced` (decimated with UVs) and `Textured` (normal, base, mask baked) between Cleaned and Imported. Never claim Imported or Prefabbed without a Unity run.
