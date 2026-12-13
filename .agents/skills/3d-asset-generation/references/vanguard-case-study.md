# Worked Example: Vanguard

This is a record of one successful prototype path. Treat paths, measurements, and solver behavior as specific to this asset and project; do not reuse them as universal defaults.

## Inputs and generated model

- Source concept image: `Assets/Art/Characters/ConceptArt/01_Vanguard_Assault_Concept.png`.
- Image-to-3D review outputs: `Assets/Art/Characters/RawModels/Vanguard/` (PNG references, source GLB, and FBX exports).
- The imported review FBX was a single static mesh with about 89,980 vertices and 30,000 triangles, approximately two metres tall, and one plain material. It had no joints or skin weights, so the raw model could not animate as received.
- Original/downloaded files remained under `RawModels/Vanguard`; the rigged output was written separately to `Assets/Art/Characters/Rigged/Vanguard_animated.fbx`.

## Rig and animation conversion

- `Tools/rig_vanguard.py` imports the review FBX in Blender, adds a lightweight humanoid skeleton, attempts automatic heat weights, and falls back to normalized distance-based weights when Blender's solver does not assign every vertex.
- It exports looping `Idle` and `Walk` actions with the model. Unity's model importer creates a Humanoid Avatar and imports the clips.
- Blender's automatic heat solver failed on this dense fused mesh, so the script used a heuristic fallback. That allowed every vertex to have weights and Unity reported a valid Humanoid Avatar, but it does not prove realistic joint deformation. Inspect shoulders/limbs and replace the fallback with retopology or manual weights before shipping if deformation is visibly poor.
- The animation clips are procedural prototype motions. The valid Avatar and clips establish an importable animation path, not polished animation quality.

## Unity integration

- `Assets/Scripts/Editor/VanguardOperatorAssetSetup.cs` configures importer settings, verifies the Avatar and the `Idle`/`Walk` clips, creates a `Speed`-driven controller and shared URP Lit material, then saves `Assets/Resources/Operators/op_vanguard.prefab`.
- `OperatorViewLoader` resolves operator prefab IDs from `Resources`. `ArenaRuntimeBootstrap` now uses `op_vanguard` as the local fallback and spawns Vanguard for arena bots. The local full-body model is placed on a camera-excluded layer for the first-person view.
- The Boot flow stores `op_vanguard` as the selected operator; the generated arena is `Assets/Scenes/MainScene.unity` and should be present in Build Settings for the load flow to reach it.
- `ArenaFirstPersonController` must use Unity's Input System package when `activeInputHandler` is set to Input System only. Legacy `UnityEngine.Input` calls caused a runtime exception and were replaced with Input System controls for keyboard/mouse.

## Observed verification and limits

- Unity logged: valid Humanoid Avatar, clips `Idle` and `Walk`, and 30,000 triangles.
- Unity EditMode suite result recorded after the integration: 98 passed, 0 failed, 0 skipped.
- Play Mode showed Vanguard bots in the generated arena. Android-device performance was not measured; do not claim a mobile frame-rate or memory budget pass from triangle count alone.
- The story destination `Story01_BreachDrill` was not present in Build Settings in this project state; selection UI alone did not make Story Mode playable.
- Unity showed existing warnings about duplicate audio listeners and missing Universal Render Pipeline global-settings types. Treat them as outstanding project issues unless independently fixed and retested.
