---
name: status
description: Use when the user requests /status, a Codex-like status check, current session or project status, usage/quota/context information, or a concise task handoff. Report only observable facts; distinguish current-session evidence from unavailable metrics.
---

# Session and Project Status

Give a concise but clear snapshot of the current agent session, active task, and project. This skill is read-only: do not edit files, install tools, or change configuration while reporting status.

## Collect only observable evidence

1. **Session and model:** Report the current agent/model, mode, or reasoning setting only if exposed in the active conversation or CLI. Do not guess. Gemini CLI's `/about` shows version information; its `/stats session` and `/stats model` provide Gemini's available usage and quota details. If those slash commands cannot be run from the agent turn, say they are the user's next command instead of pretending to have queried them.
2. **Context, quota, and usage:** Include counts, percentage, reset timing, or remaining quota only when actually exposed by the current runtime or its stats output. Mark unavailable fields as “not exposed to this agent.” Never extrapolate a percentage or infer remaining credits from previous turns.
3. **Workspace:** Use the current working directory and read-only VCS queries when tools are available (`git rev-parse --show-toplevel`, `git status --short --branch`). State branch and clean/modified status only from command output. If this is not a Git repository or the query fails, report that plainly.
4. **Task:** Summarize the user's current objective, what is demonstrably complete in this conversation or workspace, and the next action/blocker. Separate work verified in files/tools from work merely discussed or planned.
5. **Verification:** State the latest actual build/test/runtime result and when it was checked if that evidence is available. Otherwise use “not run” or “not verified”; do not assume success.
6. **Tools/access:** Mention only relevant tools or integrations that were visibly available, unavailable, or failed in this session. Do not expose credentials, tokens, private prompt data, or secrets.

## Response format

Use these headings, omitting a section only when there is genuinely no relevant information:

- **Session:** agent/model/mode if known; otherwise mark unavailable.
- **Usage:** session tokens, quota, context, or reset information if measured; distinguish exact figures from unavailable values. If appropriate, tell the user to run `/stats session` and `/stats model` in Gemini CLI.
- **Workspace:** project path, branch, and working-tree state when verified.
- **Current task:** objective, completed items, next step, blockers.
- **Verification:** exact latest tests/build/runtime evidence, or explicitly “not run/not verified.”

Keep it scannable. Be specific about uncertainty. Do not present a plan as completed work, a downloaded/generated artifact as integrated, or an imported asset as runtime-verified.
