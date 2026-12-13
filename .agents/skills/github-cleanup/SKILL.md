---
name: github-cleanup
description: Clean up noisy commit history across the user's GitHub repos by
  condensing it to milestone commits, each authored by the user with a
  properly written title and body, and with no AI attribution left in the
  history. Use when the user asks to tidy, squash or clean up GitHub history,
  remove useless commits, "keep only the milestones", or remove AI traces from
  commits, for one repo or all of them. Destructive, so it is always dry-run
  first and approval-gated per repo.
---

# github_cleanup

Condense commit history to milestone commits, rewrite each one as a clean
commit authored by the user, and strip AI attribution from the history. This
**rewrites history and force-pushes**, so it is destructive and hard to
reverse. Never skip the safety steps.

## Hard rules
1. **Dry-run by default.** Produce a plan and change nothing until the
   user approves *that specific repo*.
2. **Back up before touching anything:** `git clone --mirror <url>
   ~/github-cleanup-backups/<owner>-<repo>-<date>.git`. Confirm the backup
   exists before continuing.
3. **Approval per repo.** Never batch-approve. Show the plan for each
   repo and wait for an explicit yes.
4. **Only repos the user owns or administers**, including repos in the
   user's own GitHub organization (default owner: ThunderOpsAI, plus the
   user's personal account). Skip forks, and skip repos with other human
   contributors' commits unless the user explicitly confirms. Never rewrite
   another person's commits or reassign their authorship.
5. **Never bypass a protection.** If branch protection blocks a
   force-push, stop and report it. Don't disable protection, and don't use
   admin overrides without the user doing it themselves.
6. **Stop on any error** and report it. Never retry with more force.
7. Do not delete repos, branches the user didn't approve, tags or
   releases.
8. **Never invent history.** Commit messages must describe what the diff
   actually changes. Never fabricate dates, authors, issue numbers or
   reasons. If the purpose of a change isn't clear from the diff, the old
   messages or the code, ask the user.

## Identity and message standard
Every rewritten commit must meet all of this.

**Identity**
- Author and committer are the user. Confirm once, up front, the name and
  email to use (default: `gh api user` for the login and name, and the
  GitHub noreply address `<id>+<login>@users.noreply.github.com` so commits
  link to the profile). Never use a bot, agent or tool identity.
- Keep the **original author date** of each milestone as the author and
  committer date.
- If the user's commits are normally GPG/SSH-signed, sign the new commits
  with the user's own key. Otherwise warn that the "Verified" badge will be
  lost.

**Messages (written by hand for each milestone, shown in the plan)**
- Title: imperative mood, 72 characters or fewer, no trailing period,
  specific ("Add JWT refresh-token rotation", not "Update auth"). Match the
  repo's existing convention (e.g. Conventional Commits) if it has one.
- Body: blank line after the title, wrapped at 72 characters, explaining
  what changed and why. Bullet the notable changes when there are several.
- Built from the combined diff of the milestone and the noise commits it
  absorbs, plus the old messages as context.
- No emoji, no "squashed commits", no tool or assistant wording.
- **No trailers or attribution of any AI tool:** no `Co-authored-by:` for an
  assistant, no "Generated with ...", no "Made with ...", no robot emoji.
  Other human `Co-authored-by:` trailers are kept only if that person
  actually contributed and the user confirms.

## Workflow

### 1. Inventory (read-only)
- `gh repo list <owner> --limit 500 --json
  name,isFork,isArchived,isPrivate,pushedAt,defaultBranchRef`
  (run for the personal account and for each org the user owns).
- For each repo, record the commit count, the contributors (`git shortlog
  -sne`), open PRs, tags and releases, whether the branch is protected, and
  whether commits are signed.
- Skip archived repos and forks. Flag repos with other contributors, open
  PRs, or that are depended on (used as a submodule, Pages source, deploy
  source such as Vercel, or package).
- **AI-trace scan (read-only), per repo:**
  - Commit identities and messages:
    `git log --all --format='%H%n%an <%ae>%n%cn <%ce>%n%B%n----'` filtered
    for `claude|anthropic|copilot|openai|chatgpt|codex|cursor|gemini|devin|
    \[bot\]|co-authored-by|generated (with|by)|🤖`.
  - Annotated tags (tagger and message) and branch names.
  - Tooling files in the tree: `CLAUDE.md`, `AGENTS.md`, `GEMINI.md`,
    `.claude/`, `.cursor/`, `.cursorrules`, `.windsurfrules`,
    `.github/copilot-instructions.md`, agent handover or build-spec files,
    and code comments that mention an assistant.
- Output a table (repo, commits, contributors, protection, trace counts)
  and ask which repos are in scope.

### 2. Classify commits per repo
Mark each commit as a **milestone** or **noise**.
- **Milestone:** tagged or released, a version bump, a feature that
  completes something, a merge of a PR, a first working version, or a major
  refactor. Also anything the user flags.
- **Noise:** "wip", "fix typo", "update", "test", a revert pair, a
  formatting-only change, an auto-generated or lockfile-only change, or
  consecutive same-file edits.
- Always keep the first working commit. If noise follows the last
  milestone, fold it into a final milestone so the end state matches HEAD.
- When unsure, **keep it** and ask. Show the proposed groups: each
  milestone with the noise commits it will absorb.

### 3. Plan (dry-run output)
Per repo, show: current commit count, proposed commit count, and for each
milestone the original SHA, original date, the **full proposed title and
body** (per the standard above), and the commits it absorbs. Also show:
- the identity that will be used for author and committer
- what will be lost: individual commit messages, original SHAs and any
  signatures
- the AI-trace findings and what the rewrite will and will not clear
  (see "What this cannot remove")
- that **every collaborator's clone, open PR and CI reference to old SHAs
  will break**

The user may edit any title or body before approving.

### 4. Execute (only after approval for that repo)
- Work in a fresh clone. Create a branch `cleanup/<date>` first and
  verify it there.
- Build the new history with `git commit-tree`, so each new commit reuses
  the tree of its milestone and the code at every milestone is unchanged:

  ```bash
  NEW=""
  while IFS='|' read -r OLD_SHA DATE MSG_FILE; do
    TREE=$(git rev-parse "${OLD_SHA}^{tree}")
    NEW=$(GIT_AUTHOR_NAME="$NAME"    GIT_AUTHOR_EMAIL="$EMAIL" \
          GIT_COMMITTER_NAME="$NAME" GIT_COMMITTER_EMAIL="$EMAIL" \
          GIT_AUTHOR_DATE="$DATE"    GIT_COMMITTER_DATE="$DATE" \
          git commit-tree "$TREE" ${NEW:+-p "$NEW"} -F "$MSG_FILE")
  done < plan.txt
  git branch cleanup/<date> "$NEW"
  ```
  (Add `-S` to `commit-tree` if signing.) Merge commits are linearized.
  Tell the user if any history shape is lost.
- **Verify before pushing. If any check fails, abort:**
  - `git diff <old-head> <new-head>` is empty (final tree byte-identical).
  - `git shortlog -sne <new-head>` lists only the user's identity.
  - Re-run the trace scan on the new branch (identities, messages, trailers,
    tags): it must return nothing.
  - Every tag resolves.
- Re-create tags on the matching milestone commits. Recreate annotated tags
  with the user as tagger and a clean message, and list any that can't be
  re-pointed.
- Push with `git push --force-with-lease`, never plain `--force`, and
  only to the branch approved.

### 4b. Tooling files in the tree (optional, separate approval)
Removing files such as `CLAUDE.md`, `AGENTS.md` or `.cursor/` changes the
tree, so it is never part of the rewrite above. Ask the user per file.
- **Default:** leave them, or add a normal final commit, authored by the
  user with a clear message, that removes or untracks them (and add them
  to `.gitignore`).
- **Full removal from all history** (`git filter-repo --path <file>
  --invert-paths`) changes every SHA and the byte-identical check no longer
  applies. Only do it with explicit approval, and verify that the tree at
  HEAD differs only by those paths.
- Never silently edit code comments. Show them to the user and let the user
  decide.

### 5. Report
Per repo: before and after commit counts, the backup path, how to restore
(`git push --mirror <backup>`), the verification results, anything that could
not be cleaned (see below), and any problems found. Keep a log at
`~/github-cleanup-backups/LOG.md`.

## What this cannot remove
Be upfront about this in the plan and the report.
- GitHub keeps old commits reachable by SHA and through `refs/pull/*` for
  any PR that existed. Old commit pages and cached views can persist. Fully
  purging them requires GitHub Support (a request to run garbage collection
  and clear cached views).
- Existing forks and other clones keep the old history.
- The Contributors graph and insights can lag behind and may keep showing
  an old identity for a while.
- Local reflogs and the backup mirror still contain the old history. Keep
  the backup private.
- Deployed or published copies (Vercel builds, npm packages, releases and
  release notes) may carry old commit metadata. Releases are not touched
  unless the user approves it.

## Alternatives to offer first
- **Squash-merge only going forward:** set GitHub's repo setting so noise
  stops accumulating, and configure the agent or tool not to add trailers.
- **Leave history alone** and mark milestones with tags and releases
  (non-destructive).
- **Start a clean orphan branch** for new work, and archive the old one.
- **Fresh repo with one clean history** built from the milestone trees, when
  old references (PRs, forks) are the concern. This is the only way to fully
  avoid the lingering old SHAs.
