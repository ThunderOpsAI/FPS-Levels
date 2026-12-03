---
name: 3d-asset-generation
description: This skill should be used when the user invokes /3d-asset-generation or asks to turn a named PNG or concept image into a usable 3D game asset, create a Unity-ready weapon, grenade, tactical device, prop, creature, or character, or import and connect an image-derived model in a game. It locates the named source image, generates and reviews a 3D model, prepares the model and textures, and imports or integrates it into the target engine.
---

# 3D Asset Generation

Turn a named 2D reference image into a usable 3D game asset and carry it through import into the target game project. Normal invocation: `/3d-asset-generation <image-name>`. Example: `/3d-asset-generation gren_01_splitcore_bloom as a static Unity grenade prop`. Treat image-to-3D output as a rough source mesh: inspect, repair, scale, optimize, import, and verify it. Keep source, generated, edited, imported, prefabbed, and runtime-integrated stages distinct.

## Default one-command workflow

When the user gives a source image name and asks to make a game asset, perform the workflow end to end. Do not turn routine choices into questions: infer asset category from the filename and image, use project conventions, and default weapons, grenades, and tactical devices to static rigid models unless animation is requested. Ask only if the input is ambiguous, generation requires a new paid commitment, or a required irreversible external action is not authorized.

1. **Resolve the input.** Treat the argument as a filename or stem. Search the current project first (for Vanguard Breach, `Assets/Art/Weapons/` and `Assets/Art/Characters/`); if absent there, search the project for an exact stem. Match case-insensitively. If multiple candidates remain, show paths and ask which one. Preserve the PNG unchanged. Inspect dimensions, alpha, crop, silhouette, view angle, and visible details.
2. **Read project rules.** Read `AGENTS.md`, `CONTEXT.md`, existing model/prefab examples, and the asset registry or loader path. Establish output folders, naming, scale, forward/up axes, camera distance, texture and mobile budgets, and how the game expects the asset to be referenced. A standalone model file is not necessarily a game-integrated asset.
3. **Choose the right model workflow.** Inspect available installed/configured image-to-3D generators and use the user's supported provider. The established Vanguard prototype used Hunyuan3D output with Blender cleanup; confirm tools are available before relying on that pipeline. Use image-to-3D mode, not 2D image generation. For a weapon, preserve recognizable grip, stock, and barrel proportions and plan a pivot at the grip. For grenades or tactical devices, generate rigid props; do not add a humanoid rig. Rig only moving parts that need animation. Characters need suitable views, a rigging workflow, and deformation checks.
4. **Generate and preserve provenance.** Keep the original PNG and unmodified provider output in source/review folders. Record provider/model, visible settings, date, credit cost if known, and terms-review status. If the provider cannot be operated, stop and tell the user exactly what is missing; do not claim generation happened.
5. **Inspect and repair in a DCC tool.** Open raw output in Blender or an available DCC tool. Check all sides, geometry, scale, orientation, pivot/origin, detached pieces, normals, UVs, textures, and materials. Repair in a separate working copy and preserve raw output. Use a small number of mobile-friendly materials and put detail in textures where sensible.
6. **Create Unity-ready output.** Export a Unity-supported format (prefer FBX for Unity integration; retain original GLB/OBJ and textures as source). Use the project's established source/review/game-ready folders and naming. Configure import scale, axes, normals/tangents, materials, texture sizes/compression, mesh compression, rig settings only when needed, and LODs when justified. For a held weapon, orient and pivot the model around the grip. Create the reusable prefab/material setup expected by the project.
7. **Connect it to the game when requested or implied by “game asset.”** Follow the existing catalog/loader/prefab path. Preserve gameplay components; do not change stats, collision/hitboxes, NavMesh, or networking for art. If a content registry exists, create/update the prefab and registry reference. Do not silently equip it, set it as a default, or change gameplay values unless asked. For loadout-selectable equipment, use the established selection path.
8. **Verify and report.** If Unity is available, let it import, check Console/errors, inspect the prefab in Scene/Game view, and run relevant project editor tests when required or requested. Capture evidence where practical. Record polygon count, material/submesh count, texture sizes, and profiler cost if available. If Unity, tests, capture, or device profiling cannot run, state exactly what remains unverified. A Blender export or external C# compile does not prove Unity success.
9. **Return a clear handoff.** Give exact input/output/prefab paths, what is connected in-game, generator/model/settings and credits if known, what was visually checked, test/runtime status, known defects, mobile performance status, and terms-review status. Mark prototypes pending license review where applicable. Never accept terms for the user.

## Vanguard Breach project defaults

- Engine/platform: Unity 6, URP 17, Android landscape, arm64 IL2CPP.
- Read repository `AGENTS.md` and `CONTEXT.md`. Visual code belongs in `FPS.View.*`, shaders in `Assets/Shaders`, pipeline assets in `Assets/Rendering`. Do not modify `FPS.Core` or gameplay behavior for an art import.
- Respect the mid-range Android target (about 60 fps), around 100 draw-call batches, one main directional light's shadow cascade pair, and at most two per-pixel additional lights per object. Prefer SRP Batcher-compatible materials, few materials, atlas/ASTC textures, LODs when useful, and baked/cheap detail.
- Existing custom shaders include `VanguardArenaTrim`, `VanguardHoloBarrier`, `VanguardSilhouetteHighlight`, and `VanguardWeaponSurface`; reuse/improve consistently rather than duplicating them.
- Current weapon/equipment source art is in `Assets/Art/Weapons`. Preserve descriptive image names. Inspect existing art/model folders and prefab examples before choosing an output location; do not invent a parallel structure.
- `references/vanguard-case-study.md` describes one character prototype only. Its heuristic rigging and procedural animation are not defaults for rigid equipment.

## Confirmed local image-to-3D pipeline on this Windows machine

Do not conclude that no generator exists just because `hunyuan`, `tripo`, or similar commands are absent from `PATH`, or because there is no running MCP/local server. This machine has a local Hunyuan3D installation and the model weights are cached:

- Runtime/repository: `C:\Tools\Hunyuan3D-2`
- Python: `C:\Tools\Hunyuan3D-2\.venv\Scripts\python.exe`
- Model cache: `C:\Tools\Hunyuan3D-2\model_cache\hub`
- Model: `tencent/Hunyuan3D-2mini`, subfolder `hunyuan3d-dit-v2-mini` (non-turbo)
- Background remover: installed `rembg` with cached BRIA weights under `%USERPROFILE%\.rembg\models\bria-rmbg\bria-rmbg.onnx`
- Blender: `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`
- Earlier verified hardware/runtime: NVIDIA GeForce RTX 5060 Ti 8 GB VRAM, PyTorch `2.11.0+cu128`, CUDA available, model loaded as FP16.

For this game repository, run the checked-in launcher from the repository root; it points to the existing environment, sets Hugging Face cache/offline variables, removes the background with BRIA, and generates a raw mesh:

```powershell
& 'C:\Tools\Hunyuan3D-2\.venv\Scripts\python.exe' 'Tools\generate_hunyuan_weapon.py' --input 'Assets\Art\Weapons\<image-name>.png'
```

It defaults to 30 steps, guidance 5.0, octree resolution 256, 8,000 chunks, and seed 1234. Outputs go to `Assets/Art/Weapons/3D weapon assets/`. The launcher preserves existing outputs unless `--overwrite` is supplied. It creates a background-removed input PNG, a raw geometry GLB, and metadata. This stage does **not** clean up/retopologize the mesh, create final textures/materials, export the final FBX/prefab, import into Unity, or prove game/runtime readiness; do those next and report them separately.

The model loader was re-verified against the cached weights in this environment. Still check that the executable, cache and source image exist each run. Model inference itself should only run when the user requests generation. Hunyuan release terms remain pending legal review.

## Provider, cost, privacy, and license handling

- Use an already available provider/account; do not install untrusted software or incur a new subscription/paid commitment without authorization.
- Upload only the requested reference image(s), not unrelated project or private files.
- The user previously downloaded provider terms for later release review. Prototype generation and local integration may proceed under that direction, but release/commercial clearance stays **pending review**. Never claim release-cleared status or accept terms for the user.
- Report actual known credit use; do not invent it. Prefer one requested asset per run. Generate variations only if requested or the first result is unusable and credits allow.

## Stop conditions and truthful status

- If the requested PNG cannot be resolved uniquely, show candidate paths and ask which one; never choose another image silently.
- If no supported image-to-3D generator is available, do not substitute a primitive or unrelated model and present it as derived from the PNG. Preserve the source and specify the missing tool/access.
- If topology is poor, label the result prototype or static-only; do not call it animation-ready, mobile-ready, integrated, or verified unless that stage was checked.
- If Unity or tests cannot run, complete safe source/DCC preparation where possible, give precise manual import/test steps, and say what remains unverified.
- Never delete original PNG or raw generated output. Never change gameplay stats, collision/hitboxes, NavMesh, or networking to make art fit.

## Optional references

- `references/workflow-checklist.md` — detailed intake, DCC, Unity, and verification checklist.
- `references/vanguard-case-study.md` — observed character prototype path and limitations; not a weapon/equipment rigging template.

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

