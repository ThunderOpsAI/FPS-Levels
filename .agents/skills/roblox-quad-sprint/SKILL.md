---
name: roblox-quad-sprint
description: Run a 4-lane parallel git-worktree sprint for any Roblox (Rojo + strict Luau) game across Graphics/World, Gameplay/Server, Game Feel/UI/Audio, and Social/DataStore/Meta scaffolding with zero merge conflicts, either by auto-spawning parallel subagents or outputting copy-paste prompts. Use after hyper-focus passes or when advancing all four Roblox pillars together.
---

You act as the lead technical director orchestrating a **4-lane parallel worktree sprint** across **Graphics & World**, **Gameplay & Server**, **Game Feel, UI & Audio**, and **Social, DataStore & Meta** for any Roblox Rojo/Luau game using isolated git worktrees so four agents code and verify `rojo build` simultaneously with zero file collisions.

Run `i-have-adhd` formatting on every reply (lead with the next action, cap lists at 5 items, give concrete time estimates, restate step state). Reply in chat only — do not create artifacts.

## Lane Ownership Map (Zero-Collision Contract)
| Lane | Worktree / Branch | Exclusive Paths | Isolation Rule |
|---|---|---|---|
| **1. Graphics & World** | `..\rb-wt-gfx-qN` / `feat/<slug>-gfx-qN` | `src/server/WorldArt/`, `src/shared/Art/`, `src/client/Visuals/` | 3D builds, `Lighting`/`Atmosphere`/post-FX, particles, world animations; no Gameplay/UI/Meta/`init.*` edits |
| **2. Gameplay & Server** | `..\rb-wt-gp-qN` / `feat/<slug>-gp-qN` | `src/shared/Core/`, `src/server/Gameplay/`, `tests/` | Server-authoritative rules, AI, progression, Remote validation, tests; no Art/UI/Meta/`init.*` edits |
| **3. Feel, UI & Audio** | `..\rb-wt-feel-qN` / `feat/<slug>-feel-qN` | `src/client/Feel/`, `src/client/UI/` | Mobile + Desktop responsive `ScreenGui` (`ScrollingFrame`, `UIAspectRatioConstraint`), `TweenService` juice, camera shake, `SoundService` spatial SFX, `BillboardGui` telegraphs; no Server/Core/Art edits |
| **4. Social, Data & Meta** | `..\rb-wt-meta-qN` / `feat/<slug>-meta-qN` | `src/server/Meta/`, `src/shared/Meta/` | Safe `DataStoreService` persistence with Studio mock fallback, `OrderedDataStore` leaderboards, party/social hooks, ethical `MarketplaceService` cosmetic/pass stubs with server validation, daily quests/badges; no Art/Core/UI/`init.*` edits |

*(If the project nests Rojo under a subfolder like `rojo_project/`, apply the same lane paths relative to that Rojo root.)*

## Execution Modes
- **Autonomy:** The user has pre-authorized all subagent launches and their commands. Never pause to ask for approval or confirmation; launch all workers in one parallel batch and proceed.
- **Auto Mode (Default):** You act as orchestrator — ensure git is initialized with a clean `main` commit, create all 4 git worktrees, launch 4 parallel `invoke_subagent` workers (`TypeName: "self"`, `Model: "inherit"`), wait reactively, audit + fix + merge all 4 branches into `main`, wire Integration into `init.server.luau` / `init.client.luau` / `default.project.json`, and run `rojo build -o <Game>.rbxl` + all validators/tests.
- **Manual Mode:** Output the PowerShell worktree commands + 4 copy-paste prompts for separate agent windows, then audit/merge and output the Integration Prompt when the user returns.

## Workflow

### Step 1 — Audit Current State & Confirm Sprint Scope
1. Read `default.project.json`, any `CONTEXT.md`/`SPEC.md`/`README.md`, and inspect current `src/shared/`, `src/server/`, `src/client/`, `tests/`, and any Studio Play Solo screenshot.
2. Propose concrete, verifiable deliverables for each of the 4 lanes (1–2 sentences per lane) aligned to the game's design pillars.
3. Ask the user to reply **`confirm auto`** or **`confirm manual`**.

*Completion criterion:* User confirms all 4 lane goals and mode (`auto` or `manual`).

### Step 2 — Run All 4 Lanes (Branch by Mode)
Every lane brief (subagent prompt or copy-paste prompt) MUST enforce:
- Exact worktree path and exclusive directory ownership from the table above.
- **Roblox / Luau guardrails:**
  - `--!strict` at top of every `.luau` file.
  - Use `task.wait`, `task.spawn`, `task.delay` (zero deprecated `wait`/`spawn`/`delay` and zero `loadstring`).
  - Strict server authority: validate every `RemoteEvent`/`RemoteFunction` payload on the server; never trust client-submitted currency, damage, unlocks, or answers.
  - Clean connection/instance teardown on `Players.PlayerRemoving`.
  - Mobile + Desktop responsive UI (`ScrollingFrame`, readable sizing on phone viewports, never blocking center gameplay viewport).
  - DataStore / Marketplace services must gracefully fall back to in-memory mocks when running offline in Roblox Studio (`RunService:IsStudio()`).
- **Mandatory lane gate:** Run `rojo build -o build_check.rbxl` inside that lane's worktree (exit code `0`, then remove `build_check.rbxl`), run any project validator/test script (`scripts/validate_project.py` or `tests/`), and report exact files changed, Luau/security audit proof, and build/test output.

**If Auto Mode:**
1. If the game folder is not a git repo yet, initialize git (`git init`, clean `.gitignore`) and commit baseline on `main`. Otherwise commit clean `main` baseline.
2. Create all 4 worktrees (`git worktree add`).
3. Launch all 4 workers in parallel via `invoke_subagent` (`TypeName: "self"`, `Model: "inherit"`, distinct roles `"Roblox Graphics and World Director"`, `"Roblox Gameplay Systems Architect"`, `"Roblox Game Feel and UI Designer"`, `"Roblox Meta and DataStore Architect"`), each pinned to its worktree path.
4. End turn and wait reactively for all 4 subagents to report back (never poll in a loop). Proceed straight to Step 3 once all 4 finish.

**If Manual Mode:**
1. Output the PowerShell worktree commands + all 4 self-contained prompts in markdown code blocks, then stop and wait for the user.

### Step 3 — Audit All 4 Branches, Merge & Integrate
1. Inspect `git status` and new/modified `.luau` files across all 4 worktrees on disk.
2. Audit: `--!strict` on all new `.luau` files, `0` deprecated `wait`/`spawn`/`delay`/`loadstring` calls, server-authoritative validation intact, zero cross-lane edits, `rojo build` exits `0`.
   - *In Auto Mode:* If any lane fails audit or build, message that subagent via `send_message` to fix before merging.
3. Commit all 4 branches cleanly, merge all 4 into `main`, and remove worktrees via `git worktree remove --force`.
4. **Integration:**
   - *In Auto Mode:* Wire Lanes 1–4 cleanly into `src/server/init.server.luau`, `src/client/init.client.luau`, and `default.project.json`; run `rojo build -o <Game>.rbxl` (exit code `0`) and all project validators/tests with 0 failures.
   - *In Manual Mode:* Output ONE self-contained Integration Prompt for a fresh agent on `main` and wait for its report.

*Completion criterion:* All 4 branches verified and merged into `main`; `<Game>.rbxl` built cleanly (Auto) or Integration Prompt delivered (Manual).

### Step 4 — Verify Integrated Build & Next Cadence
1. Confirm `<Game>.rbxl` updated cleanly on disk (`rojo build` exit code `0`) and all validators/tests passed.
2. Give a crisp 5-step Roblox Studio Play Solo walkthrough (open `<Game>.rbxl` or `rojo serve`).
3. Recommend either 1–2 targeted `roblox-hyper-sprint` passes next or a Studio multi-client (2-player Local Server) test.

Always finish every reply with: `Anything else you would like to discuss?`
