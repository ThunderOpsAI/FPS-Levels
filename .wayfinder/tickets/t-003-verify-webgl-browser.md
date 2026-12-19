---
id: t-003
parent: map
title: Verify rebuilt WebGL rendering and Mission 01 gameplay in browser
labels:
  - wayfinder:prototype
  - hitl
status: open
assignee: null
blocked_by:
  - t-002
---

## Question

In a real browser running the rebuilt `Builds/WebGL`, do Mission 01's walls, 5 doors, floor, lighting, and weapon render properly (no flat brown floor, floating slivers, or black weapon), and can you play through the 3 checkpoints?

### Verification steps
1. Serve `Builds/WebGL` locally (or via preview) and launch Mission 01 (`Breach Drill`).
2. Capture a screenshot / inspect browser console for WebGL/shader errors.
3. Confirm whether walls, doors, cover, floor, and weapon render correctly, or list exact visual defects to graduate into fix tickets.
