# Agent pitfalls (read before editing code or tests)

Lessons from the Sector 2/6 WebGL rendering pass (2026-12). Statuses: VERIFIED = seen in Unity, UNVERIFIED = read from code only.

## 1. Test assemblies need explicit asmdef references (VERIFIED)
`Assets/Scripts/Tests/Editor/*` use asmdefs with `overrideReferences`. A new test that uses another namespace fails with CS0234 until the asmdef references it.
- Before writing a test, open its `.asmdef` and add every assembly the test uses (`FPS.Core`, `FPS.View.Integration`, ...).
- Unity safe-mode prompt on open = compile errors. Fix them, do not choose Ignore.

## 2. Namespaces are not uniform (VERIFIED)
- `FPS.Core.*` for core (e.g. `FPS.Core.Match.GameMode`).
- `VanguardBreach.View.*` for view code (e.g. `VanguardBreach.View.Integration.ArenaLevelBuilder`), even though the assembly is named `FPS.View.*`.
- Do not guess a namespace from an assembly name. Grep for `^namespace` in the source file.

## 3. Check the real method signature (VERIFIED)
`ArenaLevelBuilder.Build(float arenaHalfSize, GameMode mode, int storyMissionIndex = 0)`. Read the signature before calling it from a test.

## 4. EditMode tests must not leak scene state (VERIFIED)
A test that opens `MainScene` leaves `BakedArenaGeometry` loaded. `ArenaRuntimeSmokeTests` then runs against baked geometry and fails, because the builder skips the procedural floor, ladders and so on when baked geometry is valid.
- Any test that opens a scene needs a `[TearDown]` that resets to an empty scene.
- Baked children are named `L1_*` too (e.g. `L1_Floor`). A test asserting "no `L1_*`" must exclude children of `BakedArenaGeometry`.

## 5. Builder rule: complete baked set or complete procedural set
`ArenaLevelBuilder.BuildLevelOne4x` may skip procedural geometry only when `BakedArenaGeometry` contains a collidable, rendered `L1_Floor`, all four collidable, rendered perimeter walls (`L1_Wall_North/South/West/East`), and at least one collidable, rendered child named for cover or a barrier. An incomplete active baked root is disabled before the full procedural layout is built. Do not use the existence of arbitrary renderers as proof that a level is complete. The directional light is created whenever none is active.

## 6. Story mission 0 geometry regression
The procedural sector geometry (including the lane strip, decks, ramps, bunkers, obstacles and grapple anchors) is inside the `if (!hasBakedGeometry)` block. Spawn/checkpoint/patrol data is outside it; there are no stray `L1_*` slabs created outside the conditional. `MainSceneBakedGeometryTests` should build Story mission 0 and raycast from the arena centre toward all four sides, then reset to an empty scene in `[TearDown]`.

Story mission 0 needs an operable Cargo Yard gate as part of the Cargo-to-Tower route, in addition to the Entry and Extraction bunker doors. Keep an `ArenaDoor`, visible sliding leaf renderers and colliders together so proximity prompts correspond to real geometry.

## 7. WebGL rendering — invisible walls/floor/roofs (CODE-FIXED, WEBGL REBUILD PENDING)
The broken level in the browser (flat brown skybox lower hemisphere, floating red/cyan `ArenaTrim` slivers, invisible walls/floor/roofs) was caused by `WebGLShaderVariantStripper` (order 100) stripping `EVALUATE_SH_VERTEX`, `EVALUATE_SH_MIXED`, and `_REFLECTION_PROBE_BLENDING` after URP's own `ShaderScriptableStripper` (order 0) had already selected them for `WebGL_URP_Asset` (`m_ShEvalMode: 0` Auto, `m_ReflectionProbeBlending: 1`), leaving `Universal Render Pipeline/Lit` `ForwardLit` with **0 variants**.
- **Permanent guard:** `WebGLShaderVariantStripper.cs` no longer strips `EVALUATE_SH_*` or `_REFLECTION_PROBE_BLENDING` and includes a zero-variant fallback guard for `URP/Lit` `ForwardLit`; `WebGL_URP_Asset.asset` disables `m_ReflectionProbeBlending`, `m_SupportsLightCookies`, and `m_EnableLODCrossFade`; `EnvironmentLightingSmokeTests.WebGLShaderStripper_DoesNotStripRequiredUrpLitKeywordsOrConflictWithUrpAsset` enforces this.
- Still requires a fresh `Tools > Vanguard > Build WebGL for Vercel` + Vercel deploy + browser screenshot before marking Runtime-verified.

## 8. Working method
- Do not claim a fix without compile + EditMode results (AGENTS.md rules 6, 10).
- If Unity cannot run in your environment, say UNVERIFIED and give the manual steps.
- Never read the whole level from scene YAML guesses; if prefab/child resolution matters, open it in Unity.

## 9. `ArenaLevelBuilder.CreateBox` sets world position, not localPosition (VERIFIED)
`CreateBox(parent, name, position, scale, mat)` sets `transform.position = position` in world space. When attaching child parts under a positioned/rotated parent (e.g., `LeftLeaf`, `RightLeaf`, `StatusStrip` under `doorRoot` in `CreateDoorwayWall`), you MUST explicitly set `transform.localPosition` and `transform.localRotation = Quaternion.identity` afterward, or the children will spawn at world coordinates far outside the doorway.
