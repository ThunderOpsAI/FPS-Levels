---
id: map
title: Mission 01 (Breach Drill) Playable & Verified in PlayMode + WebGL
labels:
  - wayfinder:map
status: open
---

## Destination

Mission 01 (`Breach Drill`) verified in **both Unity PlayMode and a fresh WebGL build** (`Builds/WebGL` + Vercel redeploy), with all procedural walls, doors, cover, lighting, and weapon visibly lit and rendering properly, and the 3 checkpoints playable end-to-end.

## Notes

- **Domain:** Unity 6 (`6000.0.85f2`) URP 17.4 FPS (`Vanguard Breach`), Story Mode Mission 01 (`GameMode.Story`, `storyMissionIndex = 0`) running in `Assets/Scenes/MainScene.unity` via `ArenaLevelBuilder.BuildLevelOne4x`.
- **Read first every session:** `AGENTS.md`, `CONTEXT.md`, `docs/ASSET_STATUS.md`, `docs/AGENT_PITFALLS.md`.
- **Skills:** `/grilling`, `/domain-modeling`, `/prototype` (when checking/adjusting rendering or UI).
- **Environment note:** Unity CLI is blocked in the agent sandbox (`AGENTS.md` rule 12), so Unity Editor test runs, PlayMode checks, and WebGL builds are HITL tasks with exact checklists.

## Decisions so far

<!-- one line per closed ticket: [title](link) — gist -->

## Not yet specified

- **Shader / lighting fixes if defects remain after WebGL rebuild:** `docs/AGENT_PITFALLS.md` #7 notes the Dec 17 WebGL build had a black weapon and flat brown floor. Whether Dec 19 changes (`AlwaysIncludedShaders`, `ArenaLevelBuilder.cs`) fixed them is unknown until Ticket 3 runs; any remaining shader, material, or lighting fixes will graduate into tickets once observed.
- **MainScene `BakedArenaGeometry` cleanup:** Whether to keep the incomplete `BakedArenaGeometry` (`L1_Floor`) disabled at runtime by `ArenaLevelBuilder.BuildLevelOne4x` or remove/disable it directly in `Assets/Scenes/MainScene.unity`.
- **Vercel redeploy of `Builds/WebGL`:** Deploying the verified `Builds/WebGL` output to `https://fps-levels.vercel.app` once browser verification passes.

## Out of scope

- **Part H full modular baked kit (`BakedArenaGeometry`):** Replacing procedural `L1_*` geometry in `MainScene.unity` with the 5 modular FBX pieces + lightmap bake is deferred until after Mission 01 procedural PlayMode + WebGL is verified working.
- **Mission 02 (`Signal Blackout`), Enemy Robots (Part G), and Android APK builds:** Out of scope for this map.
