---
id: t-002
parent: map
title: Rebuild WebGL into Builds/WebGL from Unity
labels:
  - wayfinder:task
  - hitl
status: open
assignee: null
blocked_by:
  - t-001
---

## Question

With PlayMode Mission 01 verified (or any blocking PlayMode fixes applied), what is the result of rebuilding `Builds/WebGL` from Unity so it includes the Dec 19 `ArenaLevelBuilder.cs` and `GraphicsSettings.asset` fixes?

### HITL Checklist
1. In Unity Editor, confirm **Build Profiles / Build Settings** targets WebGL with `Assets/Scenes/Boot.unity` (0) and `Assets/Scenes/MainScene.unity` (1).
2. Build WebGL to `Builds/WebGL/` (replacing the stale `17/12/2026` build).
3. Record build result (success/errors, output size, any shader/strip warnings in Console).
