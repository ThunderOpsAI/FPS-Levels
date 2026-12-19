---
id: t-001
parent: map
title: Verify EditMode tests and PlayMode Mission 01 in Unity Editor
labels:
  - wayfinder:task
  - hitl
status: open
assignee: user
blocked_by: []
---

## Question

Does Mission 01 (`Breach Drill`) pass EditMode tests (`FPS.Tests.Art.Editor` and `FPS.Tests.Integration.Editor`) and render/play cleanly in Unity Editor PlayMode (walls, 5 doors, cover, lighting, weapon, and 3 checkpoints)?

### HITL Checklist (Unity CLI is unavailable in agent sandbox)
1. Open the project in Unity (`6000.0.85f2`) and confirm no Console compile errors.
2. Open **Window > General > Test Runner > EditMode** and run `FPS.Tests.Art.Editor` (including `MainSceneBakedGeometryTests`) and `FPS.Tests.Integration.Editor`.
3. Open `Assets/Scenes/Boot.unity`, enter **PlayMode**, click **PLAY SOLO / STORY**, select **MISSION 01**, and enter `MainScene`.
4. Verify in PlayMode:
   - `BakedArenaGeometry` is disabled and procedural `L1_Floor`, 4 perimeter walls (`L1_Wall_North/South/West/East`), 5 operable doors (`L1_EntryBunker_*`, `L1_CargoYard_BlastDoor`, `L1_ExtractBunker_*`), and cover are visible.
   - Directional lighting and weapon viewmodel are properly lit (not black/unlit).
   - You can open doors and reach all 3 checkpoints.
5. Report Console output, test counts, and any visual/gameplay issues found.
