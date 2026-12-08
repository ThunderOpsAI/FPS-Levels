# Handoff: Part B — Melee (4 Items)

**Date:** 2026-12-03  
**Repo:** `C:\Users\james\Documents\Workspace\01_Projects\android-games\games\fps-levels`  
**Branch / HEAD:** `main` @ `75dca56`  
**Guide:** `C:\Users\james\Downloads\FPS_Asset_Guide.pdf` (Part B, Page 11)

---

## Completed: Part A — Firearms (6/6 Verified & Pushed)

- **Sprint 0 (`6f250b1`, `ad46a7a`):** Repo cleaned, `node_modules`/`dist`/`.slnx`/`fps levels/` removed, docs installed, all 23 source PNGs in `Assets/Art/Weapons/` verified.
- **Sprint 1–3 (`54f23a1`):** All 6 firearms (`wpn_ar9_pulse`, `wpn_vectork_smg`, `wpn_breacher12_shotgun`, `wpn_longbow_rail`, `wpn_thumper_plasma`, `wpn_magnum_sidearm`) generated, reviewed, cleaned (0 non-manifold edges), reduced, and Cycles-baked (`_BaseMap.png`, `_Normal.png`, `_Mask.png` black fallback).
- **Sprint 4–5 (`54f23a1`, `75dca56`):**
  - `Assets/Scripts/Editor/AssetImportSetup.cs` (`Tools > Vanguard > Import Hand-held Assets`) created and verified.
  - All 6 prefabs in `Assets/Resources/Weapons/` + materials `M_wpn_*.mat` in `_game_ready/`.
  - `FPS.Tests.Art.Editor.dll`: **7/7 passed**.
  - Visual check in Unity next to `op_vanguard` passed: upright (`+Y` up), forward (`+Z` down barrel), scale accurate, dark graphite/titanium normal-mapped material.
  - `docs/ASSET_SPEC.md` updated to **APPROVED** with verified Blender FBX export axis settings.

---

## Environment & Tooling (Verified)

- **Python + Hunyuan3D-2:** `C:\Tools\Hunyuan3D-2\.venv\Scripts\python.exe` (cache: `C:\Tools\Hunyuan3D-2\model_cache\hub`)
- **Blender 5.3:** `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`
- **Unity 6:** `C:\Program Files\Unity 6000.0.85f2\Editor\Unity.exe` *(Note: NOT under `Unity\Hub\Editor\`)*
- **Pipeline Scripts in `Tools/`:**
  - `Tools/generate_hunyuan_weapon.py`
  - `Tools/make_contact_sheet.py`
  - `Tools/clean_asset_exchange.py`
  - `Tools/prepare_weapon_mobile.py`
  - `Tools/bake_asset_textures.py`

---

## Next Batch: Part B — Melee (4 Items)

| Item | Source PNG (`Assets\Art\Weapons\`) | Asset ID | Size | Pivot | Tris | Tex | Watch Out |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Arc Tomahawk | `arc-tomahawk.png` | `mel_arc_tomahawk` | 0.40 m | handle grip | 7k | 1024 | Thin handle may come out fat or bent |
| Fang Karambit | `fang-karambit.png` | `mel_fang_karambit` | 0.20 m | finger ring/grip | 5k | 1024 | Finger-ring hole may fill in; thin tip |
| Ironclad Maul | `ironclad-maul.png` | `mel_ironclad_maul` | 0.60 m | handle grip | 8k | 1024 | Easiest melee item |
| Sentinel Shock Baton | `sentinel-shock-baton.png` | `mel_sentinel_baton` | 0.50 m | grip | 6k | 1024 | Prongs may fuse |

### Key Differences from Firearms (Part B, Page 11)
- **Pivot:** At the grip where the hand holds it.
- **Forward (`+Z`):** Striking end (blade tip, axe head, maul face, emitter head). **Up (`+Y`)** upright.
- **Empty:** `HitEdge` at the striking point (instead of `Muzzle`).
- **Budgets:** 5–8k triangles, **1024** textures (`_BaseMap.png`, `_Normal.png`, `_Mask.png`).
- **Prefab folder:** `Assets/Resources/Weapons/` (same folder as firearms; IDs start with `mel_`).
- **Do NOT touch:** `DefaultCatalogRegistry`, `OperatorRegistry`, `FPS.Core`, stats, hitboxes, NavMesh, or networking.

### Known Pitfalls to Watch (from Part A)
1. **Never overwrite** existing raw GLBs or source PNGs.
2. **Real Cycles baking:** Verify `_BaseMap.png` and `_Normal.png` have real per-asset detail (distinct non-flat file sizes), not flat solid placeholders.
3. **Orientation:** Always use the verified Blender FBX export settings in `docs/ASSET_SPEC.md` (`+Z` forward, `+Y` up in Unity) and never compound incremental X/Y rotations.
4. **Git hygiene:** Do not commit raw GLBs, `_work/`, or unrelated files.
