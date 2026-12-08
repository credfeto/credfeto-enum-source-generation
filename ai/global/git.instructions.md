# Git Instructions

[Back to Global Instructions Index](index.md)

## Language/Runtime Prerequisites (MANDATORY before any work)

Verify all required languages and runtimes are installed. If any are missing, stop: do not scaffold code or make partial changes; ask the user to install them first.

## Environment Health (MANDATORY)

If the environment is too broken to work in without first fixing infrastructure or tooling, **stop** and demand it be fixed. Do not work around broken tooling.

## When to Run pre-commit-check (MANDATORY)

Run `pre-commit-check` only in these cases:

- **P1.** <a id="pre-commit-check-new-branch"></a>When starting work on a new branch: the [Pre-Work Baseline Check](#pre-work-baseline-check-mandatory-before-starting-any-work).
- **P2.** When rebasing: the [After Every Rebase](git-rebasing.instructions.md#after-every-rebase-mandatory) check.
- **P3.** When explicitly asked to, whether in an interactive session or in an issue.

There are no other times to run it. `git commit` runs the same hooks automatically, so running it separately before a commit only repeats work the commit does anyway and wastes time. The re-runs inside the rebase check in P2 are part of that check, not an extra trigger. When a commit fails on a hook, fix the cause and retry the commit: the retry runs the hooks again.

The Code Tester, Code Fixer and Code Writer roles are never a trigger: they never run `pre-commit-check` and never ask another role to run it. A hook failure on `git commit` goes back through the Committer. A role never runs two unbounded commands (build, test suite, `pre-commit-check`, commit) at the same time; it runs them one after another.

## Pre-Work Baseline Check (MANDATORY before starting any work)

This is trigger [P1](#pre-commit-check-new-branch) of [When to Run pre-commit-check](#when-to-run-pre-commit-check-mandatory).

If already on the correct, existing work branch for this task (i.e. resuming work rather than branching fresh from `main`), bring it up to date **before** running the check below; see [When to Rebase](git-rebasing.instructions.md#when-to-rebase) for the fetch/check/rebase procedure. If that procedure performed a rebase, it already ran `pre-commit-check` as its final step, and that satisfies this baseline gate too; do not run it again here.

If you're starting a fresh branch from `main`, run this now, before starting any work on an issue or PR, to verify the repo is clean. Resuming an existing branch that needed no rebase does not run it, because the commit hook covers it:

```bash
pre-commit-check
```

Always run this check in the background, because it is more likely than not to take a while to run; it is not an exception case to spot and handle specially. Backgrounding it does not mean walking away from it: you MUST then wait for it to finish and judge it by its exit code, in this same session, before doing anything else that depends on it. This is not optional and does not depend on how the check is invoked: see the mandatory [Background Tasks and Monitor Tool](task-workflow.instructions.md#background-tasks-and-monitor-tool-mandatory) rules for the waiting rules and the 30-minute deadline. A sub-agent may end its turn while the check runs, but must never report or hand back before its completion notification arrives. The main session of an unattended run must **not** end its turn while the check runs, because a fresh, single-phase invocation that is never resumed starts with no memory of the wait, and the backgrounded check is killed when the run ends, so the result is never seen. If your own session genuinely is interactive and resumable, confirm that explicitly before treating "come back to this later" as safe; absent that confirmation, assume it is not.

- **P1.** <a id="baseline-autofix-own-commit"></a>If the check **auto-fixes** files (e.g. trailing whitespace, end-of-file) and everything else passes: commit those fixes in **their own commit** on the work branch before any new work separate from the requested work, then proceed. If no work branch exists yet (for example a new issue still waiting for plan approval), discard the auto-fixes instead, only in files that had no uncommitted changes before the check ran (`git -C <dir> checkout -- <files>`, after the `git status` check [Destructive Commands](#destructive-commands-mandatory) requires; the check regenerates them) and re-run the check once the work branch is created, because committing on `main` is forbidden. Do not open a separate branch or issue for them or add `Blocked`, because only one branch/PR is open per user per repository at a time, so a separate base-fix branch could never be opened alongside the work; the dedicated commit keeps the baseline fix distinguishable from the work in CI and review.
- **P2.** <a id="baseline-manual-fix-then-proceed"></a>If the check **fails** with errors that require manual fixes: fix and commit them first, then proceed with the original work.
- **P3.** <a id="baseline-still-fails-escalate"></a>If the check **still fails** after all fixing attempts and it meets the [stop condition](code-quality.instructions.md#pre-commit-stop-condition) in Fixing Pre-Commit Failures (otherwise keep fixing, as P2 requires), cite that condition and:
  - For an issue: comment on the issue, label it `Blocked`, and do not start work.
  - For a PR: comment on the PR, label it `Blocked`, and do not continue work.

This ensures CI results are unambiguous: pre-existing failures are resolved before any new changes are introduced.

When picking up a **new issue** (branching fresh from `main`, not resuming an existing branch): once the baseline hook passes (or only auto-fixes, handled as in [P1](#baseline-autofix-own-commit)), check whether `COVERAGE.md` exists at the repo root. **A missing `COVERAGE.md` means the coverage ratchet has never been applied to this repo, not that it can be skipped.** If you are making changes, or have already made changes, to a repo without one, you **MUST** create it and then keep it maintained; this is not optional and does not depend on whether the requested work touches code coverage at all.

- If it exists, nothing further is needed here: the AI Coverage phase reads it live from `origin/main` every time it runs (see [coverage-ratchet.instructions.md](coverage-ratchet.instructions.md)), so there is no per-branch capture step and nothing to refresh after a rebase.
- If it does **not** exist, collect it now while still on `main` (run the [per-language extraction](coverage-ratchet.instructions.md#per-language-overall-coverage-extraction) procedure for each orchestrated language present: the build MCP `coverage` tool writes the .NET and Node sections, and Code Writer (docs only) writes only the sections no tool writes, per [Committed Coverage File](coverage-ratchet.instructions.md#committed-coverage-file-mandatory)), then create the work branch as normal and commit the resulting `COVERAGE.md` in **its own commit**, before starting the requested work. No separate branch or issue is needed for this, as for the auto-fix case above: only one branch/PR is allowed open per user per repository at a time, so there is no concurrent-bootstrap race to isolate against. The AI Coverage phase overwrites the file again with the branch's live numbers when it runs later in this same PR (see its [bootstrap rule](coverage-ratchet.instructions.md#committed-coverage-file-mandatory)), so `COVERAGE.md` ends up with two commits over the branch's lifetime, which is expected and not a conflict. Do not treat this as a nice-to-have or defer it to a later PR: bootstrapping `COVERAGE.md` is a precondition of the work being tracked by the ratchet at all, and skipping it leaves the repo permanently ungated.

## Pre-Commit Hook Verification (MANDATORY before blocking)

Never block work based on inspecting config files and deducing that a tool might be missing. Always verify empirically: stage your changes and run `git commit` as normal. The pre-commit hook runs automatically and aborts the commit cleanly if it fails, leaving your staged changes intact. Only block if that actually fails with a real error.

Inspecting `.pre-commit-config.yaml` and concluding a `language: system` tool is absent is not sufficient; the tool may be installed in a location not visible to `command -v` in the current shell context.

## Build and Test Verification (MANDATORY before any commit or push)

Build must pass and all tests must pass before committing or pushing. In a .NET repository, run them through the [build-dotnet MCP tools](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory); the raw `dotnet build` and `dotnet test` commands are denied in the agent container. If they fail and cannot be resolved, stop and ask. For pre-commit-specific failures (including ones requiring a fix to pre-commit itself or a component tool), see [Fixing Pre-Commit Failures](code-quality.instructions.md#fixing-pre-commit-failures-mandatory); new/unexpected failures there are your responsibility to fix, not a reason to stop.

## Pre-Commit Branch Check

- Run `git -C <dir> branch --show-current` and confirm it is the expected working branch before staging or committing.
- Never commit if the current branch is `main`.
- If the branch has switched to `main` and the upstream no longer exists (merged and deleted), create a new branch before continuing.

## GitHub Comment Bodies (MANDATORY)

For the HEREDOC rule for any body that contains or may contain newlines, see [github-cli.instructions.md](github-cli.instructions.md#comment-and-body-text-mandatory-heredoc-never-n).

## GitHub Issues

- If `cfwf` is available and authenticated (`cfwf auth status`), use it to manage issues for every piece of work.
- Before starting, either find a **100% matching** existing issue (confirm with user before linking) or create a new one with the original prompt and a clear description.
- The search itself is a normal, automatic part of this workflow: do not ask permission before running it. Any question is about what a match means once found (confirming a candidate before linking, as required above), never about whether to run the search itself.
- For complex or multi-component tasks, see [task-workflow.instructions.md](task-workflow.instructions.md).
- Reference issue numbers in commit messages and branch names.
- If work on an issue is abandoned, comment with findings before closing; do not abandon silently.

### AI-Initiated Issues (MANDATORY)

When raising a GitHub issue autonomously (not directly requested by a human):

- **P1.** Search for existing issues (both **open** and **closed**) covering the same topic before creating; do not create duplicates.
- **P2.** Add the `Blocked` label immediately after creating the issue so it is held for human review before being acted upon.

**Exceptions where `Blocked` is not added:**

- A human explicitly asked you to raise the issue: ask for the priority label instead, then apply it.
- The issue is raised by the dependency security detection rule (e.g. flagged during `npm install` or from a Dependabot advisory): use only the labels specified by that rule.

## GitHub API Proxy

For full proxy behaviour, see [github-cli.instructions.md](github-cli.instructions.md#github-api-proxy-mandatory). In short: commit and push never go through the proxy or the GitHub API; use `git` CLI directly for those.

## Running Git Commands in a Specific Directory

- Always use `git -C <dir> <command>`; never `cd <dir> && git <command>`.
- `git -C` runs the command in the specified directory without changing the shell's working directory, using a single invocation and avoiding leaving the shell in the wrong directory for subsequent commands.
- In Claude Code the `cd` form also triggers an unnecessary permission prompt for the directory change itself.
- This applies to all git subcommands: `git -C /path status`, `git -C /path add`, `git -C /path commit`, etc.
- For the read-only operations listed in [Read-Only Git via the git MCP](#read-only-git-via-the-git-mcp-mandatory-when-available), use the git MCP tools instead when the server is connected; `git -C <dir>` is their fallback.

## Read-Only Git via the git MCP (MANDATORY when available)

When the `git` MCP server is connected, run these read-only operations through its tools rather than the `git` command line. The tools work on the repository the server was started in, take structured input that is checked before git runs, and need no shell quoting or `-C <dir>`. They still run git against the real `github.com` remote, so they are not a route through the GitHub API.

<!-- Sort order: the order an agent usually needs them in a session -->

| Operation | git MCP tool | Replaces |
| --- | --- | --- |
| Branch, upstream ahead/behind, changed and untracked files, rebase or merge in progress | `mcp__git__status` | `git -C <dir> status` |
| Diff summary plus the path of a full patch file: `base: main` for the branch since it left `origin/main`, `staged`, `unstaged`, `head`, or `ref` with a `ref` | `mcp__git__diff` | `git -C <dir> diff origin/main...HEAD`, `git -C <dir> diff --cached`, `git -C <dir> diff` |
| Recent commits from a ref, optionally only those not on `main`, touching a path, or with signature status | `mcp__git__log` | `git -C <dir> log` |
| Fetch every branch of `origin`, pruning remote-tracking refs that are gone | `mcp__git__fetch` | `git -C <dir> fetch origin`, `git -C <dir> fetch origin <branch>` |

- **P1.** Use the tool whenever the server is connected. If it is listed but deferred, load it by name through tool search, then call it.
- **P2.** Fall back to `git -C <dir> <command>` only when the server is not connected in this session, or the operation needs an option the tool does not offer (for example `git -C <dir> fetch --all --prune` in [Deleting Local Branches](#deleting-local-branches), which needs every remote, and `git -C <dir> fetch origin pull/<number>/head` in [Reviewing a PR Locally](#reviewing-a-pr-locally), which needs a ref outside `origin`'s branches and the `FETCH_HEAD` it leaves). Say so in your report when you fall back because the server is not connected: a configured server that failed to connect is a fault to fix.
- **P3.** `mcp__git__fetch` has no ref parameter and always fetches every branch of `origin`, so it satisfies every rule that asks for `git -C <dir> fetch origin <branch>` (including `main`); it updates `origin/main` and `origin/<branch>` together. It does not fetch other refs such as `pull/<number>/head`.
- **P4.** This covers read-only operations only. Every operation that changes the repository (stage, commit, push, rebase, `git switch`, `git restore`) keeps the rules written for it in this file and in [git-commits.instructions.md](git-commits.instructions.md) and [git-rebasing.instructions.md](git-rebasing.instructions.md); deleting or renaming a tracked file is covered in [Deleting or Renaming Tracked Files](#deleting-or-renaming-tracked-files-mandatory).

## File Names and Git File Lists (MANDATORY)

- Name every file you create with ASCII characters only, because git, shells and CI tools quote, escape or mangle non-ASCII names and break the scripts that read them.
- Read git file lists NUL-separated, never split on newlines: files from elsewhere may have any name, and without `-z` git quotes and escapes non-ASCII or quote-containing paths, so the printed names no longer match the files:
  - Produce the list with `-z`: `git ls-files -z`, `git diff --name-only -z`.
  - Split captured output with `split('\0').filter(Boolean)`, because `-z` also ends the last entry with NUL and a plain split leaves a trailing empty name; for shell scripts see [Git File Lists](shell-scripts.instructions.md#git-file-lists).

## Deleting or Renaming Tracked Files (MANDATORY)

- When a git MCP server bound to the repository being worked on is connected, delete a tracked file with `mcp__git__rm` and rename or move one with `mcp__git__mv`, because the server checks every path before git sees it and acts only inside its own repository.
- Each of those tools changes the work tree and stages the change in one call; stage any other change with `mcp__git__add`, naming only the work item's own paths, never a moved or renamed folder as a whole.
- `mcp__git__rm` refuses a file with uncommitted changes. Recover in this order:
  - **P1.** Run the [delete checks](#tracked-file-delete-checks).
  - **P2.** Discard its edits with `mcp__git__restore` (`staged` and `worktree` both set), because deleting the file loses those edits anyway.
  - **P3.** Call `mcp__git__rm` again.
- `mcp__git__mv` refuses a destination that exists: run the [rename checks](#tracked-file-rename-checks).
- To rename or move a folder with `mcp__git__mv`, run the [folder move checks](#tracked-folder-move-checks), before the call and once it returns, because nothing refuses a folder that holds untracked or ignored files.
- Never fall back to plain `rm`/`mv` to get past either refusal, because the refusal is what stops uncommitted edits being lost or an existing file being overwritten, and the plain commands skip that guard.
- When no git MCP server bound to the repository is connected (none is connected, or its server instructions name a different repository), use the plain commands below. Nothing refuses an unsafe plain `rm` or `mv`, so run the checks below before every one, not only after a refusal.
- Delete a tracked file with `rm <path>`, after the [delete checks](#tracked-file-delete-checks), then stage the deletion with `git -C <dir> add -A <path>`.
- Delete only tracked files on the plain route, and never run `rm -r` or `rm -rf` on a folder, because that also deletes the folder's untracked and ignored files (such as `.env` or local config), which git cannot recover. To delete a tracked folder:
  - **P1.** Run the [delete checks](#tracked-file-delete-checks) and `git -C <dir> status --ignored -uall -- <path>`; if it lists any untracked or ignored file, stop and ask. Then list its tracked files with `git -C <dir> ls-files -z -- <path>`.
  - **P2.** `rm` the listed files, written out as literal operands (several per command is fine), never through `xargs`, a loop or `$(...)`, then stage the deletions with `git -C <dir> add -u -- <path>`, which stages only changes to tracked files, so nothing untracked under the folder is committed.
  - **P3.** If the folder itself must go, remove the folders left empty with `rm -d <folder>`, deepest first, which refuses a folder that is not empty.
- Rename or move a single tracked file with `mv <old> <new>`, after the [rename checks](#tracked-file-rename-checks), then stage both paths with `git -C <dir> add -A <old> <new>`, so that git records a rename rather than a deletion with an unrelated untracked file beside it.
- Never use that single-file route for a folder, because `mv` carries the folder's untracked files and the files ignored only by rules tied to the old path along with it, and staging the new path would commit them. To rename or move a tracked folder:
  - **P1.** Run the [rename checks](#tracked-file-rename-checks) and the [folder check before the move](#folder-move-check-before).
  - **P2.** `mv <old> <new>`.
  - **P3.** Stage with `git -C <dir> add -u -- <old>`, then `git -C <dir> add -- <new>`; after a clean P1, `<new>` holds only formerly tracked files. Then run the [folder check after the move](#folder-move-check-after).
- <a id="tracked-file-delete-checks"></a>The delete checks, for either route: run the `git status` check [Destructive Commands](#destructive-commands-mandatory) requires, and stash or commit as that section says any edits to the file you did not just create and intend to discard. `git status` does not list ignored files, so delete only paths git tracks (`mcp__git__rm` removes only tracked files, even with `recursive: true`).
- <a id="tracked-file-rename-checks"></a>The rename checks, for either route: the destination must not exist on disk, tracked, untracked or ignored (choose one that does not, or deal with the existing file first), and its folder must exist (create it if it is missing). `git status` does not list ignored files, so check the path itself.
- <a id="tracked-folder-move-checks"></a>The folder move checks, for either route, because a folder move carries the folder's untracked files and the files ignored only by rules tied to the old path to the new path, where staging could commit them. Run them with the git CLI, because `mcp__git__status` takes no path:
  - **P1.** <a id="folder-move-check-before"></a>Before the move, run `git -C <dir> status --ignored -uall -- <old>`; if it lists any untracked or ignored file, stop and ask.
  - **P2.** <a id="folder-move-check-after"></a>Once the move is staged, run `git -C <dir> status --ignored -uall -- <new>`; if it lists any untracked or ignored file, stop and ask (after a clean P1, an ignore rule matches the new path).
- Never use `git rm` or `git mv`, because the `enforce-git-policy` hook refuses them (see [Installed Hook Set](claude-hooks.instructions.md#reference-installed-hook-set)). The git MCP tools and, for a form that deletes or moves the file in the work tree, the plain `rm`/`mv` route are the sanctioned alternatives whichever hook version is installed, even an older one whose deny message says not to reach the same outcome another way, because, followed as this section gives them (the folder procedures included), they produce the same staged change as `git rm`/`git mv`, the MCP tools act only inside their own repository and `enforce-allowed-dirs` still checks every path given to `rm`/`mv`. This sanction is not a precedent for any other hook block; for those, follow [A Hook Block Is Not a Puzzle to Solve](claude-hooks.instructions.md#a-hook-block-is-not-a-puzzle-to-solve-never-work-around-it-mandatory).
- <a id="git-rm-no-plain-route"></a>The hook stops these forms outright when they come before the first `--` that ends the options (a `--` given as the value of `--pathspec-from-file` does not end them), and the plain `rm`/`mv` route does not apply to them:
  - `git rm --cached` (untrack a file but keep it): use `mcp__git__rm` with `cached: true` when a git MCP server bound to the repository is connected. Otherwise stop and report the block verbatim as [the hook is too strict](claude-hooks.instructions.md#hook-too-strict); never run plain `rm`, which deletes the file you meant to keep.
  - A dry run (`-n`, `--dry-run`): needs no replacement; do not run one.
  - An argument the hook cannot resolve (`$VAR`, `$(...)`, an escaped `$'...'` or an unquoted brace expansion): work out which form the command was (deleting or moving the file, or `--cached`) and follow that form's route, never assuming the plain `rm`/`mv` route.

## Destructive Commands (MANDATORY)

Before any command that can discard uncommitted work (`git reset --hard`, `git checkout`/`restore` over tracked files, `git clean`), run `git status` first. If it shows uncommitted changes you did not just create and intend to discard, stash them (`git -C <dir> stash -u`, `-u` to include untracked files) or commit them before proceeding. Running the destructive command directly on the assumption the tree is clean, without checking, silently discards any uncommitted work that is there; the check costs one command and is never skippable "because it should be clean".

Run that status check with `mcp__git__status` when the git MCP server is connected; see [Read-Only Git via the git MCP](#read-only-git-via-the-git-mcp-mandatory-when-available).

## Reviewing a PR Locally

Check a PR out with git, because commit, push and fetch always go through git (the `git` CLI, or the git MCP tools for a fetch) against the real `github.com` remote (see [GitHub API Proxy](github-cli.instructions.md#github-api-proxy-mandatory)). Run each step as its own command:

- For a review that makes no commits: `git -C <dir> fetch origin pull/<number>/head`, then `git -C <dir> switch --detach FETCH_HEAD`, run back to back so that no other fetch rewrites `FETCH_HEAD` in between. This checks out the PR head with no local branch, so nothing is left to delete, and it works for a fork PR too. When the review is done, switch back to the branch being worked on (`git -C <dir> switch <branch>`), so that later commits are not made on a detached HEAD.
- To add commits to a same-repository PR: fetch the head branch (`mcp__git__fetch` when the git MCP server is connected, otherwise `git -C <dir> fetch origin <headRefName>`; see [Read-Only Git via the git MCP](#read-only-git-via-the-git-mcp-mandatory-when-available)), then `git -C <dir> switch <headRefName>`, using the head branch name shown on the PR, then `git -C <dir> merge --ff-only origin/<headRefName>`. The merge is needed because a local branch that already exists can be behind the PR's current head; if it cannot fast-forward, stop and report it. Never create a separate review branch, because the head branch already exists and a copy only leaves a branch that later needs cleaning up.

A fork PR's commits live on the fork, so it can be reviewed detached but commits cannot be pushed to it through `origin`.

## Deleting Local Branches

An agent may delete a local branch without asking only when all of these hold:

- After `git -C <dir> fetch --all --prune` has succeeded, `git -C <dir> rev-list <branch> --not --remotes`, run as a separate command, prints nothing, so every commit on the branch is on some remote-tracking branch and nothing is lost by deleting it. Use `--all` because `--not --remotes` trusts the remote-tracking refs of every remote, while a fetch without it refreshes only the default remote. Use `--prune` because a fetch without it keeps the remote-tracking ref of a remote branch that has since been deleted, and that stale ref would make commits that are no longer on any remote look safe. Pass it explicitly even on a machine that sets `fetch.prune`, because the rule cannot rely on local git configuration.
- If `git -C <dir> fetch --all --prune` exits non-zero (for example because one stale or unreachable remote makes `--all` fail), do not delete any branch. Keep every branch and report the fetch failure output verbatim, so the human can fix or remove the broken remote. Do not retry with a narrower fetch (a single remote, or without `--all`), because that would bypass the check.
- The branch is not checked out in any worktree, including one a human created (`git -C <dir> worktree list`).
- It is not `main`, `master`, `develop` or `release/*`.

Then delete it with `git -C <dir> branch -d <branch>`; never use `-D`. `-d` checks the branch against its upstream, or against HEAD when it has none, so it can refuse a branch that passed the `rev-list` check. If it refuses, keep the branch and report it rather than setting an upstream or forcing the deletion. Deleting a remote branch, or a local branch that fails any of these checks, still needs human approval.

## Avoid `git worktree`

- Do not use `git worktree` or the native `EnterWorktree` tool to create additional working trees for a repo.
- Switch branches in the existing working directory (`git -C <dir> checkout <branch>` / `git -C <dir> switch <branch>`) instead.

## Branching

- All new work must be in a branch; never commit directly to `main`.
- Ensure `main` is up-to-date with `origin` before starting.
- Continue in the same branch until the task changes.
- Before continuing work on an existing branch, check if `origin/main` has advanced; if so, rebase first. This is done as part of the [Pre-Work Baseline Check](#pre-work-baseline-check-mandatory-before-starting-any-work) above, before the baseline hook runs; see [git-rebasing.instructions.md](git-rebasing.instructions.md) for the rebase procedure and version-conflict resolution.
- **Before creating a new branch for an issue, check whether one already exists for it**: a previous session may have pushed work and then been interrupted before ever opening a PR. This is the branch-only counterpart to the PR check in [task-workflow.instructions.md's "Bot-Created PRs" section](task-workflow.instructions.md#bot-created-prs-mandatory-treat-as-your-own) ("Checking for existing work before branching"). The glob matches the `<type>/<issue-number>-<name>` convention below (see [Branch Naming](#branch-naming)):

  ```bash
  git -C <dir> ls-remote --heads origin "*/<issue-number>-*"
  ```

  - No match: branch fresh from `main` as normal.
  - Match found: fetch it (`mcp__git__fetch` when the git MCP server is connected, per [Read-Only Git via the git MCP](#read-only-git-via-the-git-mcp-mandatory-when-available)) and compare against `main`:

    ```bash
    git -C <dir> fetch origin <branch>
    git -C <dir> rev-list --count origin/main..origin/<branch>
    ```

    - `0` (not ahead of `main`): branch fresh from `main` as normal.
    - `>0`: check it out and continue from there instead of branching again, rebasing first per the bullet above if `origin/main` has advanced.

## Pushing Branches

- **Always push a new branch with `-u`** to set up tracking: `git -C <repodir> push -u origin <branch>`.
- Subsequent pushes on a tracked branch can use `git -C <repodir> push`.
- **Never push without `-u` on the first push**: without it the branch has no upstream and later `git push` and `git pull` commands will fail.

## Command Failure Reporting (MANDATORY)

When any git command fails (push, rebase, fetch, etc.), you **must** quote the exact stdout and stderr output verbatim in any issue or PR comment before posting any explanation or diagnosis. Never substitute a narrative about why a command might have failed for the actual error output.

Run the failing command as its own call, then paste its output, unchanged, into the comment body as a separate call. Quote the heredoc delimiter (`'COMMENT'`) so the shell does not expand `$` or backticks that appear in the pasted output:

```bash
cfwf comment add --repo OWNER/REPO --pr NUMBER --body-file - <<'COMMENT'
git push failed with:

<exact stdout and stderr of the failed command>
COMMENT
```

This rule exists because AI-generated diagnoses of command failures are frequently wrong. The verbatim output is always correct; the explanation is not.

## Branch Naming

Format: `<type>/<name>` (mirroring Conventional Commits types):

- `feature/add-user-auth`
- `fix/null-pointer-on-login`
- `chore/update-dependencies`
- `refactor/simplify-payment-flow`

Include the issue number when applicable: `fix/123-null-pointer-on-login`.

For branches fixing multiple issues, reference each issue number in the individual commit message bodies.

## Commits

See [git-commits.instructions.md](git-commits.instructions.md); load when about to commit.

## Dependabot Vulnerability Warnings

After any push, if the remote reports vulnerabilities:

- Check for open Dependabot PRs covering them (`cfwf pr list --repo <owner/repo> --label dependencies`, which lists only the open PRs carrying the `dependencies` label), and for the advisories themselves (`cfwf repo advisories --repo <owner/repo>`).
- If none exist, visit the repo's Dependabot page and for any manually fixable advisory create a GitHub issue labelled `Security` and `AI-Work`, naming the package, severity, and fix steps.

## Pre-Commit Hook Known Incompatibilities

- **dotenv-linter**: use `entry: dotenv-linter check`; v3.x requires the `check` subcommand before the filename.

## Template Rule Escalation (Non-Template Repos Only)

When working outside `credfeto/cs-template` and a gap in the global template rules is found:

- **P1.** Do not apply the change locally.
- **P2.** Create an issue in `credfeto/cs-template`, titled per [Issue Titles](github-cli.instructions.md#issue-titles-mandatory) (a local title rule takes precedence where one exists); see [git.examples.md](git.examples.md) for the command template.
- **P3.** The issue must include: source repository, current behaviour/gap, proposed rule text, reason for template propagation.
- **P4.** Note the issue URL in any relevant commit or PR description.
- **P5.** Continue work without waiting for the template issue to be resolved.
