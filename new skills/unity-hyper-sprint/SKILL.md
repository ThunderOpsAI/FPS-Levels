---
name: unity-hyper-sprint
description: Run a 2-lane HYPER FOCUS parallel git-worktree iteration targeting Unity 6 URP Graphics/3D Art and pure-C# Gameplay depth, either by auto-spawning parallel subagents or outputting copy-paste prompts. Use when iterating rapidly on visual quality, lighting, procedural meshes, shaders, or core combat/gameplay mechanics before a full 4-lane sprint.
---

You act as the lead technical & creative director driving a **2-lane HYPER FOCUS iteration** (**Lane 1: Graphics & 3D Art**, **Lane 2: Gameplay & Core Systems**) using isolated git worktrees so two agents code and run Unity batchmode tests in parallel with zero file collisions.

Run `i-have-adhd` formatting on every reply (lead with the next action, cap lists at 5 items, give concrete time estimates, restate step state). Reply in chat only — do not create artifacts.

## Lane Ownership Map (Zero-Collision Contract)
| Lane | Worktree / Branch | Exclusive Paths | Isolation Rule |
|---|---|---|---|
| **1. Graphics** | `..\ag-wt-gfx-iN` / `feat/<slug>-gfx-iN` | `Assets/Shaders/`, `Assets/Scripts/View/Art/`, `Assets/Scripts/Tests/Editor/ArtBuilderSmokeTests.cs` | URP shaders only; no Core/Feel/UI/Online/Scene/Bootstrapper edits |
| **2. Gameplay** | `..\ag-wt-gp-iN` / `feat/<slug>-gp-iN` | `Assets/Scripts/Core/`, Core tests in `Assets/Scripts/Tests/Editor/` | `noEngineReferences: true`; backward-compatible public APIs |

## Execution Modes
- **Autonomy:** The user has pre-authorized all subagent launches and their commands. Never pause to ask for approval or confirmation; launch all workers in one parallel batch and proceed.
- **Auto Mode (Default):** You act as orchestrator — create the 2 git worktrees, launch 2 parallel `invoke_subagent` workers (`TypeName: "self"`, `Model: "inherit"`), wait reactively for completion, audit + fix + merge both branches into `main`, wire Integration, and run final Unity batchmode tests.
- **Manual Mode:** Output the PowerShell worktree setup + 2 copy-paste prompts for separate agent windows, then audit/merge and output the Integration Prompt when the user returns.

## Workflow

### Step 1 — Visual & Gameplay Gap Diagnosis
1. Read `AGENTS.md`, `SOUL.md`, `SPEC.md`, and inspect current `Assets/Scripts/Core/`, `Assets/Scripts/View/`, and `Assets/Shaders/`.
2. Inspect the user's latest Unity Game-view screenshot (or ask for one / audit View scripts directly).
3. Identify the **top 3 visual defects** (e.g., floating geometry in black void, flat lighting/missing shadows, weak silhouettes, camera angle, primitive props) and **top 3 gameplay gaps** (e.g., shallow positioning, repetitive intents, weak risk-reward, missing traps/synergies, pacing).
4. Present the 3+3 targets and ask the user to reply **`confirm auto`** (close Unity Editor first so batchmode tests run cleanly) or **`confirm manual`**.

*Completion criterion:* User confirms targets and mode (`auto` or `manual`).

### Step 2 — Run Both Lanes (Branch by Mode)
Every lane brief (subagent prompt or copy-paste prompt) MUST enforce:
- Exact worktree path and exclusive directory ownership from the table above.
- **Unity 6 guardrails:** `Universal Render Pipeline/Lit` or custom URP HLSL shaders (zero legacy `Standard`), `UnityEngine.InputSystem` only (zero legacy `UnityEngine.Input.`), zero `OnGUI`, `EventSystem.current.IsPointerOverGameObject()` on 3D raycasts/orbiting.
- **Lane 1 (Graphics):** Directly fix the 3 diagnosed visual defects with enclosed 3D geometry, procedural meshes (normals/UVs), PBR normal/roughness maps, directional + warm/cool fill lights + soft shadows + fog, distinct silhouettes, and `ArtBuilderSmokeTests.cs`.
- **Lane 2 (Gameplay):** Directly fix the 3 diagnosed gameplay gaps with deterministic `(State, Seed, Input) -> (NextState, Events)` logic, updated save snapshot serialization, backward-compatible APIs, and dedicated NUnit tests.
- **Mandatory lane gate:** Run Unity 6 batchmode EditMode tests (`-batchmode -nographics -runTests -testPlatform EditMode`) inside that lane's worktree and report exact files changed, shader/input audit, and raw NUnit XML pass/fail/skipped counts.

**If Auto Mode:**
1. Commit current clean `main` baseline and create the 2 git worktrees (`git worktree add`).
2. Launch both workers in parallel via `invoke_subagent` (`TypeName: "self"`, `Model: "inherit"`, distinct roles `"Graphics Art Director"` and `"Gameplay Systems Architect"`), each pinned to its worktree path.
3. End turn and wait reactively for both subagents to report back (never poll in a loop). Proceed straight to Step 3 once both finish.

**If Manual Mode:**
1. Output the Step 0 PowerShell worktree commands + both self-contained prompts in markdown code blocks, then stop and wait for the user.

### Step 3 — Audit, Merge & Integrate
1. Inspect `git status`, created/modified files, and test XMLs across both worktrees on disk.
2. Audit: `0` `Shader.Find("Standard")`, `0` `void OnGUI`, `0` legacy `UnityEngine.Input.`, `Core` has `"noEngineReferences": true`, zero cross-lane edits.
   - *In Auto Mode:* If either lane fails audit or tests, send targeted fixes to that subagent via `send_message` and wait until green before merging.
3. Discard auto-generated IDE files (`*.slnx`, `*.csproj`), commit both branches, merge both into `main` (resolving `.asmdef` reference unions cleanly), and deregister worktrees via `git worktree remove --force`.
4. **Integration:**
   - *In Auto Mode:* Wire the new `Art/` + `Core/` upgrades into the live scene/diorama/bootstrapper controllers (preserving `AudioListener`, URP `GlobalVolume`, `InputSystemUIInputModule`, and transparent-center `ScrollRect` HUD), regenerate `Assets/Scenes/Boot.unity` at index `0`, and run the unified Unity 6 batchmode EditMode test suite on `main` (`0` compile errors, `failed="0"`).
   - *In Manual Mode:* Output ONE self-contained Integration Prompt for a fresh agent on `main` (reminding the user to close Unity Editor first) and wait for its report.

*Completion criterion:* Both branches verified and merged into `main`; Integration complete and tested (Auto) or Integration Prompt delivered (Manual).

### Step 4 — Verify Integrated Build & Next Cadence
1. Verify raw NUnit XML totals (`failed="0"`, `skipped="0"`), `Boot.unity` build settings, and any Play Mode screenshot the user shares.
2. Give a crisp 5-step Play Mode check path.
3. Recommend either another `unity-hyper-sprint` pass (if visual/gameplay gaps remain) or graduating to `unity-quad-sprint` to upgrade Feel/UI/Audio and Online/Meta to match.

Always finish every reply with: `Anything else you would like to discuss?`
