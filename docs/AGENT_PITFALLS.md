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

## 5. Builder rule: all baked or all procedural
`ArenaLevelBuilder.BuildLevelOne4x` must not mix baked and procedural level geometry. `HasValidBakedGeometry()` decides; the directional light is created whenever none is active.

## 6. WebGL rendering (UNVERIFIED)
The broken level in the browser (flat brown floor, floating red/cyan slivers, black weapon) is NOT confirmed fixed. Suspected causes: half-baked/half-procedural geometry, no light, `Universal Render Pipeline/Lit` stripped (now in Always Included Shaders), weapon shader ambient fallback. Confirm with a real WebGL build plus a screenshot before marking anything Runtime-verified.

## 7. Working method
- Do not claim a fix without compile + EditMode results (AGENTS.md rules 6, 10).
- If Unity cannot run in your environment, say UNVERIFIED and give the manual steps.
- Never read the whole level from scene YAML guesses; if prefab/child resolution matters, open it in Unity.
