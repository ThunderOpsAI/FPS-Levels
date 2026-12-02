# 3D Asset Generation Checklist

Use this checklist as a task record. Mark each item `done`, `not needed`, or `blocked`; keep evidence links or paths next to completed items.

## Intake

- [ ] Read project instructions and graphics/platform budget.
- [ ] Record asset type, intended camera distance, target engine/platform, desired style, and whether rigging/animation is required.
- [ ] Inspect PNG crop, alpha, resolution, silhouette, and view direction; preserve the original.
- [ ] Record intended provider, model/version, settings, credit cost, date, and license/terms review state.

## Image-to-3D and DCC

- [ ] Generate a raw model and preserve the untouched output.
- [ ] Check front, side, back, top, scale, facing direction, detached pieces, UVs, normals, and texture/material links.
- [ ] Fix mesh defects, origin, transforms, and material layout in a reversible working copy.
- [ ] Optimize for expected screen size; record triangles, submeshes/materials, texture sizes, and any LODs.
- [ ] For animated models, test weights and joint deformations; record unsupported geometry or artifacts.
- [ ] Name review and game-ready outputs so their purpose is clear.

## Unity integration

- [ ] Set model importer rig, Avatar, clip loops, compression, normals/tangents, and material remaps.
- [ ] Verify imported Avatar validity and expected clips; inspect the animation controller transitions.
- [ ] Build a reusable prefab and connect it through the game's catalog/loader.
- [ ] Set and verify the intended fallback/default asset ID and saved-selection behavior.
- [ ] Confirm local-player camera visibility/layers and enemy/team readability.
- [ ] Verify scene and Build Settings paths resolve in the intended startup flow.

## Verification and handoff

- [ ] Recompile with no new errors.
- [ ] Run relevant EditMode tests and record pass/fail/skip totals.
- [ ] Inspect a Game-view or Player capture at representative camera distance.
- [ ] Profile a representative target device or explicitly leave performance unverified.
- [ ] State exact changed paths, verification evidence, license status, limitations, and remaining work.

## Status vocabulary

- **Generated:** provider returned a 3D file.
- **Reviewed:** mesh and appearance were inspected in a DCC/viewer.
- **Rigged:** skeleton and weights exist; does not imply good deformation.
- **Animation-checked:** clips and joint motion were inspected in-engine.
- **Imported:** Unity imported the file with the intended importer settings.
- **Prefabbed:** a reusable prefab exists.
- **Integrated:** gameplay/UI resolves and uses the prefab through project code.
- **Defaulted:** intended selection/catalog fallback points to this asset.
- **Runtime-verified:** the target scene or Player spawned and displayed it.
- **Performance-verified:** measurements were collected on representative hardware.

