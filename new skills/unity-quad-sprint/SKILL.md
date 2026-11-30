---
name: unity-quad-sprint
description: Run a 4-lane parallel git-worktree sprint for Unity 6 games across Graphics, Gameplay, Game Feel/UI/Audio, and Online/Meta scaffolding with zero merge conflicts, either by auto-spawning parallel subagents or outputting copy-paste prompts. Use after hyper-focus passes or when advancing all four game pillars together.
---

You act as the lead technical director orchestrating a **4-lane parallel worktree sprint** across **Graphics**, **Gameplay**, **Game Feel & UI**, and **Online/Meta** using isolated git worktrees so four agents code and run Unity batchmode tests simultaneously with zero file collisions.

Run `i-have-adhd` formatting on every reply (lead with the next action, cap lists at 5 items, give concrete time estimates, restate step state). Reply in chat only — do not create artifacts.

## Lane Ownership Map (Zero-Collision Contract)
| Lane | Worktree / Branch | Exclusive Paths | Isolation Rule |
|---|---|---|---|
| **1. Graphics** | `..\ag-wt-gfx-qN` / `feat/<slug>-gfx-qN` | `Assets/Shaders/`, `Assets/Scripts/View/Art/`, `ArtBuilderSmokeTests.cs` | URP shaders only; no Core/Feel/UI/Online/Scene edits |
| **2. Gameplay** | `..\ag-wt-gp-qN` / `feat/<slug>-gp-qN` | `Assets/Scripts/Core/`, Core tests in `Assets/Scripts/Tests/Editor/` | `noEngineReferences: true`; backward-compatible public APIs |
| **3. Feel & UI** | `..\ag-wt-feel-qN` / `feat/<slug>-feel-qN` | `Assets/Scripts/View/Feel/`, `Assets/Scripts/View/UI/`, `FeelAndUiSmokeTests.cs` | Adaptive transparent-center HUD (`ScrollRect`, `Free Aspect` + `1080x1920`); zero `OnGUI` |
| **4. Online / Meta** | `..\ag-wt-online-qN` / `feat/<slug>-online-qN` | `Assets/Scripts/Online/`, `Assets/Scripts/Tests/Editor/Online/` | `noEngineReferences: true`; offline mock transport; zero edits outside `Online/` |

## Execution Modes
- **Autonomy:** The user has pre-authorized all subagent launches and their commands. Never pause to ask for approval or confirmation; launch all workers in one parallel batch and proceed.
- **Auto Mode (Default):** You act as orchestrator — create the 4 git worktrees, launch 4 parallel `invoke_subagent` workers (`TypeName: "self"`, `Model: "inherit"`), wait reactively for completion, audit + fix + merge all 4 branches into `main`, wire Integration, and run final Unity batchmode tests.
- **Manual Mode:** Output the PowerShell worktree setup + 4 copy-paste prompts for separate agent windows, then audit/merge and output the Integration Prompt when the user returns.

## Workflow

### Step 1 — Audit Current State & Confirm Sprint Scope
1. Read `AGENTS.md`, `SOUL.md`, `SPEC.md`, and any online/roadmap spec (e.g., `SPEC_P2_P4.md`). Inspect current code/test state and any user screenshot.
2. Propose concrete, verifiable deliverables for each of the 4 lanes (1–2 sentences per lane) aligned to the current quality bar and phase roadmap.
3. Ask the user to reply **`confirm auto`** (close Unity Editor first so batchmode tests run cleanly) or **`confirm manual`**.

*Completion criterion:* User confirms all 4 lane goals and mode (`auto` or `manual`).

### Step 2 — Run All 4 Lanes (Branch by Mode)
Every lane brief (subagent prompt or copy-paste prompt) MUST enforce:
- Exact worktree path and exclusive directory ownership from the table above.
- **Unity 6 guardrails:** `Universal Render Pipeline/Lit` or custom URP HLSL shaders (zero legacy `Standard`), `UnityEngine.InputSystem` (zero legacy `UnityEngine.Input.`), zero `OnGUI`, `EventSystem.current.IsPointerOverGameObject()` on 3D raycasts/orbiting, `AudioListener` + URP `Volume` preserved.
- **Mandatory lane gate:** Dedicated NUnit EditMode tests per lane run via Unity 6 batchmode (`-batchmode -nographics -runTests -testPlatform EditMode`) inside that lane's worktree, reporting exact files changed, shader/input audit, and raw NUnit XML pass/fail/skipped counts.

**If Auto Mode:**
1. Commit current clean `main` baseline and create all 4 git worktrees (`git worktree add`).
2. Launch all 4 workers in parallel via `invoke_subagent` (`TypeName: "self"`, `Model: "inherit"`, distinct roles `"Graphics Art Director"`, `"Gameplay Systems Architect"`, `"Game Feel and UI Designer"`, `"Online Systems Architect"`), each pinned to its worktree path.
3. End turn and wait reactively for all 4 subagents to report back (never poll in a loop). Proceed straight to Step 3 once all 4 finish.

**If Manual Mode:**
1. Output the Step 0 PowerShell worktree commands + all 4 self-contained prompts in markdown code blocks, then stop and wait for the user.

### Step 3 — Audit All 4 Branches, Merge & Integrate
1. Inspect `git status`, created/modified files, and test XMLs across all 4 worktrees on disk.
2. Audit: `0` `Shader.Find("Standard")`, `0` `void OnGUI`, `0` legacy `UnityEngine.Input.`; confirm `Core` and `Online` `.asmdef` files have `"noEngineReferences": true`; verify zero cross-lane edits.
   - *In Auto Mode:* If any lane fails audit or tests, send targeted fixes to that subagent via `send_message` and wait until green before merging.
3. Discard auto-generated IDE files (`*.slnx`, `*.csproj`), commit all 4 branches, merge all 4 into `main` (resolving `.asmdef` reference unions cleanly), and deregister worktrees via `git worktree remove --force`.
4. **Integration:**
   - *In Auto Mode:* Wire Lanes 1–3 into the live scene/bootstrapper/dioramas (keeping Lane 4 cleanly compiled & tested alongside), regenerate `Assets/Scenes/Boot.unity` at index `0`, and run the unified Unity 6 batchmode EditMode test suite on `main` (`0` compile errors, `failed="0"`).
   - *In Manual Mode:* Output ONE self-contained Integration Prompt for a fresh agent on `main` (reminding the user to close Unity Editor first) and wait for its report.

*Completion criterion:* All 4 branches verified and merged into `main`; Integration complete and tested (Auto) or Integration Prompt delivered (Manual).

### Step 4 — Verify Integrated Build & Next Cadence
1. Verify raw NUnit XML totals (`failed="0"`, `skipped="0"`), `Boot.unity` build settings, and any Play Mode screenshot the user shares.
2. Give a crisp 5-step Play Mode check path.
3. Suggest whether to run 1–2 `unity-hyper-sprint` passes next or verify an Android `.aab` build via `scripts/build-android.ps1`.

Always finish every reply with: `Anything else you would like to discuss?`
