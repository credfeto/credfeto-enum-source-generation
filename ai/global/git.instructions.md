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

There are no other times to run it. A commit (`mcp__git__commit`) runs the same hooks automatically, so running it separately before a commit only repeats work the commit does anyway and wastes time. The re-runs inside the rebase check in P2 are part of that check, not an extra trigger. When a commit fails on a hook, fix the cause and retry the commit: the retry runs the hooks again.

The Code Tester, Code Fixer and Code Writer roles are never a trigger: they never run `pre-commit-check` and never ask another role to run it. A hook failure on a commit goes back through the Committer. A role never runs two unbounded commands (build, test suite, `pre-commit-check`, commit) at the same time; it runs them one after another.

## Pre-Work Baseline Check (MANDATORY before starting any work)

This is trigger [P1](#pre-commit-check-new-branch) of [When to Run pre-commit-check](#when-to-run-pre-commit-check-mandatory).

If already on the correct, existing work branch for this task (i.e. resuming work rather than branching fresh from `main`), bring it up to date **before** running the check below; see [When to Rebase](git-rebasing.instructions.md#when-to-rebase) for the fetch/check/rebase procedure. If that procedure performed a rebase, it already ran `pre-commit-check` as its final step, and that satisfies this baseline gate too; do not run it again here.

If you're starting a fresh branch from `main`, run this now, before starting any work on an issue or PR, to verify the repo is clean. Resuming an existing branch that needed no rebase does not run it, because the commit hook covers it:

```bash
pre-commit-check
```

Always run this check in the background, because it is more likely than not to take a while to run; it is not an exception case to spot and handle specially. Backgrounding it does not mean walking away from it: you MUST then wait for it to finish and judge it by its exit code, in this same session, before doing anything else that depends on it. This is not optional and does not depend on how the check is invoked: see the mandatory [Background Tasks and Monitor Tool](task-workflow.instructions.md#background-tasks-and-monitor-tool-mandatory) rules for the waiting rules and the 30-minute deadline. A sub-agent may end its turn while the check runs, but must never report or hand back before its completion notification arrives. The main session of an unattended run must **not** end its turn while the check runs, because a fresh, single-phase invocation that is never resumed starts with no memory of the wait, and the backgrounded check is killed when the run ends, so the result is never seen. If your own session genuinely is interactive and resumable, confirm that explicitly before treating "come back to this later" as safe; absent that confirmation, assume it is not.

- **P1.** <a id="baseline-autofix-own-commit"></a>If the check **auto-fixes** files (e.g. trailing whitespace, end-of-file) and everything else passes: commit those fixes in **their own commit** on the work branch before any new work separate from the requested work, then proceed. If no work branch exists yet (for example a new issue still waiting for plan approval), discard the auto-fixes instead, only in files that had no uncommitted changes before the check ran (`mcp__git__restore` with those `paths` and `worktree: true`, after the status check [Destructive Commands](#destructive-commands-mandatory) requires; the check regenerates them) and re-run the check once the work branch is created, because committing on `main` is forbidden. Do not open a separate branch or issue for them or add `Blocked`, because only one branch/PR is open per user per repository at a time, so a separate base-fix branch could never be opened alongside the work; the dedicated commit keeps the baseline fix distinguishable from the work in CI and review.
- **P2.** <a id="baseline-manual-fix-then-proceed"></a>If the check **fails** with errors that require manual fixes: fix and commit them first, then proceed with the original work.
- **P3.** <a id="baseline-still-fails-escalate"></a>If the check **still fails** after all fixing attempts and it meets the [stop condition](code-quality.instructions.md#pre-commit-stop-condition) in Fixing Pre-Commit Failures (otherwise keep fixing, as P2 requires), cite that condition and:
  - For an issue: comment on the issue, label it `Blocked`, and do not start work.
  - For a PR: comment on the PR, label it `Blocked`, and do not continue work.

This ensures CI results are unambiguous: pre-existing failures are resolved before any new changes are introduced.

When picking up a **new issue** (branching fresh from `main`, not resuming an existing branch): once the baseline hook passes (or only auto-fixes, handled as in [P1](#baseline-autofix-own-commit)), check whether `COVERAGE.md` exists at the repo root. **A missing `COVERAGE.md` means the coverage ratchet has never been applied to this repo, not that it can be skipped.** If you are making changes, or have already made changes, to a repo without one, you **MUST** create it and then keep it maintained; this is not optional and does not depend on whether the requested work touches code coverage at all.

- If it exists, nothing further is needed here: the AI Coverage phase reads it live from `origin/main` every time it runs (see [coverage-ratchet.instructions.md](coverage-ratchet.instructions.md)), so there is no per-branch capture step and nothing to refresh after a rebase.
- If it does **not** exist, collect it now while still on `main` (run the [per-language extraction](coverage-ratchet.instructions.md#per-language-overall-coverage-extraction) procedure for each orchestrated language present: the build MCP `coverage` tool writes the .NET and Node sections, and Code Writer (docs only) writes only the sections no tool writes, per [Committed Coverage File](coverage-ratchet.instructions.md#committed-coverage-file-mandatory)), then create the work branch as normal and commit the resulting `COVERAGE.md` in **its own commit**, before starting the requested work. No separate branch or issue is needed for this, as for the auto-fix case above: only one branch/PR is allowed open per user per repository at a time, so there is no concurrent-bootstrap race to isolate against. The AI Coverage phase overwrites the file again with the branch's live numbers when it runs later in this same PR (see its [bootstrap rule](coverage-ratchet.instructions.md#committed-coverage-file-mandatory)), so `COVERAGE.md` ends up with two commits over the branch's lifetime, which is expected and not a conflict. Do not treat this as a nice-to-have or defer it to a later PR: bootstrapping `COVERAGE.md` is a precondition of the work being tracked by the ratchet at all, and skipping it leaves the repo permanently ungated.

## Pre-Commit Hook Verification (MANDATORY before blocking)

Never block work based on inspecting config files and deducing that a tool might be missing. Always verify empirically: stage your changes with `mcp__git__add` and commit with `mcp__git__commit` as normal. The pre-commit hook runs automatically and aborts the commit cleanly if it fails, leaving your staged changes intact. Only block if that actually fails with a real error.

Inspecting `.pre-commit-config.yaml` and concluding a `language: system` tool is absent is not sufficient; the tool may be installed in a location not visible to `command -v` in the current shell context.

## Build and Test Verification (MANDATORY before any commit or push)

Build must pass and all tests must pass before committing or pushing. In a .NET repository, run them through the [build-dotnet MCP tools](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory); the raw `dotnet build` and `dotnet test` commands are denied in the agent container. If they fail and cannot be resolved, stop and ask. For pre-commit-specific failures (including ones requiring a fix to pre-commit itself or a component tool), see [Fixing Pre-Commit Failures](code-quality.instructions.md#fixing-pre-commit-failures-mandatory); new/unexpected failures there are your responsibility to fix, not a reason to stop.

## Pre-Commit Branch Check

- Run `mcp__git__status` and confirm its branch is the expected working branch before staging or committing.
- Never commit if the current branch is `main` (`mcp__git__commit` also refuses `main`, `master`, `develop`, `release/*` and a detached HEAD).
- If the branch has switched to `main` and the upstream no longer exists (merged and deleted), create a new branch before continuing.

## GitHub Comment Bodies (MANDATORY)

For the HEREDOC rule for any body that contains or may contain newlines, see [github-cli.instructions.md](github-cli.instructions.md#comment-and-body-text-mandatory-heredoc-never-n).

## GitHub Issues

- If the `cfwf` MCP server is connected and authenticated (`mcp__cfwf__auth_status` succeeds), use its tools to manage issues for every piece of work.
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

For full proxy behaviour, see [github-cli.instructions.md](github-cli.instructions.md#github-api-proxy-mandatory). In short: commit and push never go through the proxy or the GitHub API; use the git MCP tools (`mcp__git__commit`, `mcp__git__push`) for those.

## Git via the git MCP (MANDATORY)

Run every git operation through the `git` MCP server's tools (`mcp__git__*`). The raw `git` command line is denied to agents in every directory, so there is no fallback to it. The tools work on the repository the server was started in, take structured input that is checked before git runs, and need no shell quoting or directory option. They still run git against the real `github.com` remote, so they are not a route through the GitHub API.

<!-- Sort order: the order an agent usually needs them in a session -->

| Operation | git MCP tool | Replaces |
| --- | --- | --- |
| Branch, upstream ahead/behind, changed and untracked files (`include_ignored` adds ignored ones), rebase or merge in progress | `mcp__git__status` | `git status`, `git branch --show-current` |
| Diff summary plus the path of a full patch file: `base: main` for the branch since it left `origin/main`, `staged`, `unstaged`, `head`, or `ref` with a `ref`; `paths` limits it | `mcp__git__diff` | `git diff origin/main...HEAD`, `git diff --cached`, `git diff`, `git diff --name-only` |
| Recent commits from a ref, optionally only those not on `main`, touching a path, or with signature status | `mcp__git__log` | `git log` |
| Fetch every branch of `origin`, pruning remote-tracking refs that are gone | `mcp__git__fetch` | `git fetch origin`, `git fetch origin <branch>` |
| A file's content at a ref | `mcp__git__show_file` | `git show <ref>:<path>` |
| A commit's details and changed files, with the full patch in a file | `mcp__git__show_commit` | `git show <ref>` |
| The SHA a ref points at | `mcp__git__rev_parse` | `git rev-parse <ref>` |
| How far two refs are ahead of and behind each other, their merge base, and whether one is merged | `mcp__git__compare` | `git rev-list --count <base>..<head>`, `git merge-base` |
| Local or `origin` remote-tracking branches with ahead/behind counts, optionally only those for one issue number | `mcp__git__branches` | `git branch -vv`, `git branch -r` |
| Tracked files under a folder, optionally with untracked and ignored ones | `mcp__git__ls_files` | `git ls-files` |
| The entries in a folder at a ref | `mcp__git__ls_tree` | `git ls-tree` |
| Search tracked files, or the files at a ref | `mcp__git__grep` | `git grep` |
| Commit identity and signing settings | `mcp__git__identity` | `git config --get user.name` and similar reads |
| Host, owner and name of `origin` | `mcp__git__origin` | `git remote get-url origin` |
| Branches on `origin` without fetching (one exact name, or all) | `mcp__git__ls_remote` | `git ls-remote --heads origin` |
| Stage named paths or every change | `mcp__git__add` | `git add` |
| Restore paths in the index, the work tree or both, from the index, `HEAD` or a `source` ref | `mcp__git__restore` | `git restore`, `git checkout -- <path>` |
| Delete or untrack a tracked file or folder | `mcp__git__rm` | `git rm`, `git rm --cached` |
| Move or rename a tracked file or folder | `mcp__git__mv` | `git mv` |
| Apply a text patch, or only check that it applies | `mcp__git__apply` | `git apply` |
| Commit what is staged, signed, running the hooks | `mcp__git__commit` | `git commit` |
| Replace the message of an unpushed `HEAD` | `mcp__git__amend_message` | `git commit --amend` (message only) |
| Push the current branch to `origin`, setting the upstream; `force_with_lease` for a rebased branch | `mcp__git__push` | `git push -u origin <branch>`, `git push --force-with-lease` |
| Switch to an existing local branch, or create one tracking `origin`'s branch of that name | `mcp__git__switch` | `git switch <branch>` |
| Create a branch (from `origin/main` by default) and switch to it | `mcp__git__create_branch` | `git switch -c <branch> origin/main` |
| Check out a PR's head, detached | `mcp__git__switch_to_pr` | `git fetch origin pull/<number>/head`, `git switch --detach FETCH_HEAD` |
| Fast-forward the current branch to its upstream | `mcp__git__fast_forward` | `git merge --ff-only origin/<branch>`, `git pull --ff-only` |
| Delete a fully pushed and merged local branch | Only when `origin` is the only remote (otherwise ask): `mcp__git__fetch`, then `mcp__git__delete_branch` only if the fetch succeeded | `git fetch --all --prune`, `git branch -d <branch>` |
| Rebase the current branch onto `origin/main` | `mcp__git__rebase_on_main` | `git fetch origin main`, `git rebase origin/main` |
| Continue a rebase once its conflicts are resolved and staged | `mcp__git__rebase_continue` | `git rebase --continue` |
| Abort a rebase | `mcp__git__rebase_abort` | `git rebase --abort` |
| Stash changes, untracked files included by default | `mcp__git__stash_push` | `git stash -u` |
| List, show or pop stash entries | `mcp__git__stash_list`, `mcp__git__stash_show`, `mcp__git__stash_pop` | `git stash list`, `git stash show`, `git stash pop` |

- **P1.** Use the tool for every git operation. If it is listed but deferred, load it by name through tool search, then call it.
- **P2.** <a id="git-mcp-not-connected"></a>If the git MCP server is not connected in this session, or its server instructions name a different repository from the one being worked on, stop and report that the git MCP server is not connected (or is bound to another repository). Never run the `git` command line instead. A configured server that failed to connect is a fault to fix, not a missing capability.
- **P3.** <a id="git-operation-no-tool"></a>An operation no tool covers is not available to agents, for example `git reset`, `git clean`, `git cherry-pick`, a merge that is not a fast-forward, `git range-diff`, `git worktree`, a `git config` write, fetching a remote other than `origin`, and deleting a remote branch. Stop and report it, naming the operation, and leave it to the human; never get the same effect another way (see [A Hook Block Is Not a Puzzle to Solve](claude-hooks.instructions.md#a-hook-block-is-not-a-puzzle-to-solve-never-work-around-it-mandatory)).
- **P4.** `mcp__git__fetch` has no ref parameter and always fetches every branch of `origin`, so it satisfies every rule that asks for a fetch of `origin/<branch>` (including `main`); it updates `origin/main` and `origin/<branch>` together. It does not fetch other refs: use `mcp__git__switch_to_pr` for a PR's head.
- **P5.** A tool's refusal is its guard working, for example `mcp__git__push` refusing `main` or `mcp__git__rm` refusing a file with uncommitted changes. Follow the procedure written for that case, or report the refusal with its output verbatim as [Command Failure Reporting](#command-failure-reporting-mandatory) requires; never work around it.
- **P6.** Where a tool lists at most 200 entries, it writes the full list to a file and returns that file's path when there are more: read that file rather than treating the shortened list as complete.

## File Names and Git File Lists (MANDATORY)

- Name every file you create with ASCII characters only, because git, shells and CI tools quote, escape or mangle non-ASCII names and break the scripts that read them.
- Read git file lists NUL-separated, never split on newlines: files from elsewhere may have any name, and without `-z` git quotes and escapes non-ASCII or quote-containing paths, so the printed names no longer match the files:
  - In committed scripts and workflows, produce the list with `-z`: `git ls-files -z`, `git diff --name-only -z`. An agent lists files with `mcp__git__ls_files` or `mcp__git__diff` instead, which return structured paths.
  - Split captured output with `split('\0').filter(Boolean)`, because `-z` also ends the last entry with NUL and a plain split leaves a trailing empty name; for shell scripts see [Git File Lists](shell-scripts.instructions.md#git-file-lists).

## Deleting or Renaming Tracked Files (MANDATORY)

- Delete a tracked file with `mcp__git__rm` and rename or move one with `mcp__git__mv`, because the server checks every path before git sees it and acts only inside its own repository. When the git MCP server is not connected, or is bound to a different repository, stop and report it as [Git via the git MCP](#git-mcp-not-connected) P2 says.
- Each of those tools changes the work tree and stages the change in one call; stage any other change with `mcp__git__add`, naming only the work item's own paths, never a moved or renamed folder as a whole.
- `mcp__git__rm` refuses a file with uncommitted changes. Recover in this order:
  - **P1.** Run the [delete checks](#tracked-file-delete-checks).
  - **P2.** Discard its edits with `mcp__git__restore` (`staged` and `worktree` both set), because deleting the file loses those edits anyway.
  - **P3.** Call `mcp__git__rm` again.
- `mcp__git__mv` refuses a destination that exists: run the [rename checks](#tracked-file-rename-checks).
- To rename or move a folder with `mcp__git__mv`, run the [folder move checks](#tracked-folder-move-checks), before the call and once it returns, because nothing refuses a folder that holds untracked or ignored files.
- Never use plain `rm`/`mv`, or `rm -r` on a folder, to delete or move a tracked file, including to get past either refusal, because the refusal is what stops uncommitted edits being lost or an existing file being overwritten, the plain commands skip that guard, and `rm -r` also deletes the folder's untracked and ignored files (such as `.env` or local config), which git cannot recover. A hook's deny message for `git rm` or `git mv` that names a plain `rm`/`mv` route does not sanction it: use `mcp__git__rm` or `mcp__git__mv`.
- <a id="tracked-file-delete-checks"></a>The delete checks: run the status check [Destructive Commands](#destructive-commands-mandatory) requires, and stash or commit as that section says any edits to the file you did not just create and intend to discard. `mcp__git__status` lists ignored files only with `include_ignored`, so delete only paths git tracks (`mcp__git__rm` removes only tracked files, even with `recursive: true`).
- <a id="tracked-file-rename-checks"></a>The rename checks: the destination must not exist on disk, tracked, untracked or ignored (choose one that does not, or deal with the existing file first), and its folder must exist (create it if it is missing). `mcp__git__status` lists ignored files only with `include_ignored`, so check the path itself.
- <a id="tracked-folder-move-checks"></a>The folder move checks, because a folder move carries the folder's untracked files and the files ignored only by rules tied to the old path to the new path, where staging could commit them. Run them with `mcp__git__ls_files`, because `mcp__git__status` takes no path:
  - **P1.** Before the move, call `mcp__git__ls_files` with `path` `<old>`, `untracked: true` and `ignored: true`; if it lists any untracked or ignored entry, stop and ask.
  - **P2.** Once the move is staged, call `mcp__git__ls_files` with `path` `<new>`, `untracked: true` and `ignored: true`; if it lists any untracked or ignored entry, stop and ask (after a clean P1, an ignore rule matches the new path).
- <a id="git-rm-no-plain-route"></a>Untracking a file but keeping it (`git rm --cached`) is `mcp__git__rm` with `cached: true`; never run plain `rm`, which deletes the file you meant to keep. A dry run (`git rm -n`) needs no replacement; do not run one.

## Destructive Commands (MANDATORY)

Before any operation that can discard uncommitted work (`mcp__git__restore` with `worktree` over tracked files, or `mcp__git__rebase_abort`, which discards the conflict resolutions made so far), run `mcp__git__status` first. If it shows uncommitted changes you did not just create and intend to discard, stash them (`mcp__git__stash_push`, which includes untracked files by default) or commit them before proceeding. <a id="destructive-commands-rebase-exemption"></a>While a rebase is stopped on a conflict, the status check still runs, but restoring an unmerged path as [Resolving Rebase Conflicts](git-rebasing.instructions.md#resolving-rebase-conflicts) P1 says, and calling `mcp__git__rebase_abort` to abandon the rebase as its P4 says, are exempt from the stash-or-commit requirement: never stash or commit in the middle of a rebase, because a commit there becomes part of the rebased history and a stash takes away the resolutions the rebase needs to continue. Running the destructive operation directly on the assumption the tree is clean, without checking, silently discards any uncommitted work that is there; the check costs one call and is never skippable "because it should be clean". `git reset --hard` and `git clean` have no tool and are not available to agents, as [Git via the git MCP](#git-operation-no-tool) P3 says.

## Reviewing a PR Locally

Check a PR out with the git MCP tools, because commit, push and fetch always go through git against the real `github.com` remote (see [GitHub API Proxy](github-cli.instructions.md#github-api-proxy-mandatory)):

- For a review that makes no commits: `mcp__git__switch_to_pr` with the PR `number`, which fetches the PR's head and checks it out with HEAD detached, so no local branch is left to delete, and it works for a fork PR too. When the review is done, switch back to the branch being worked on (`mcp__git__switch` with that `branch`), so that later commits are not made on a detached HEAD.
- To add commits to a same-repository PR: `mcp__git__fetch`, then `mcp__git__switch` with the head branch name shown on the PR (it creates a local branch tracking `origin`'s branch when there is none), then `mcp__git__fast_forward`, which is needed because a local branch that already exists can be behind the PR's current head; if it refuses, the branch cannot fast-forward, so stop and report it. Never use `mcp__git__switch_to_pr` for this, because it leaves HEAD detached, and never create a separate review branch, because the head branch already exists and a copy only leaves a branch that later needs cleaning up.

A fork PR's commits live on the fork, so it can be reviewed detached but commits cannot be pushed to it through `origin`.

## Deleting Local Branches

An agent may delete a local branch without asking only when `origin` is the clone's only remote, and only by the sequence below. No git MCP tool lists a clone's remotes (`mcp__git__origin`, `mcp__git__ls_remote`, `mcp__git__branches` and `mcp__git__fetch` see `origin` alone), so treat `origin` as the only remote only when the agent cloned the repository itself or the setup is known to use `origin` alone; otherwise ask the human first. `mcp__git__delete_branch` fetches every remote and does not promise to refuse when one of those fetches fails, so a stale ref on another remote can make unpushed commits look safe.

- **P1.** Call `mcp__git__fetch`, which fetches `origin` and prunes its remote-tracking refs that are gone from it. If it fails, delete no branch: stop and report its output verbatim, because a stale remote-tracking ref can make a branch look pushed or merged when it is not.
- **P2.** Only once P1 has succeeded, call `mcp__git__delete_branch`, which applies the remaining checks itself: it fetches every remote with pruning first, then refuses `main`, `master`, `develop` and `release/*`, a branch checked out in any worktree (including one a human created), and a branch with commits that are on no remote-tracking branch, and deletes with `git branch -d`, which also refuses a branch that is not merged. It never force-deletes.

If it refuses, keep the branch and report the output verbatim, so the human can fix a broken remote or decide; never set an upstream, force the deletion or get round the refusal another way. Deleting a remote branch, or a local branch the tool refuses, still needs human approval.

## Avoid `git worktree`

- Do not use `git worktree` or the native `EnterWorktree` tool to create additional working trees for a repo.
- Switch branches in the existing working directory (`mcp__git__switch`) instead.

## Branching

- All new work must be in a branch; never commit directly to `main`.
- Ensure `main` is up-to-date with `origin` before starting.
- Continue in the same branch until the task changes.
- Before continuing work on an existing branch, check if `origin/main` has advanced; if so, rebase first. This is done as part of the [Pre-Work Baseline Check](#pre-work-baseline-check-mandatory-before-starting-any-work) above, before the baseline hook runs; see [git-rebasing.instructions.md](git-rebasing.instructions.md) for the rebase procedure and version-conflict resolution.
- **Before creating a new branch for an issue, check whether one already exists for it**: a previous session may have pushed work and then been interrupted before ever opening a PR. This is the branch-only counterpart to the PR check in [task-workflow.instructions.md's "Bot-Created PRs" section](task-workflow.instructions.md#bot-created-prs-mandatory-treat-as-your-own) ("Checking for existing work before branching"). Call `mcp__git__fetch`, then `mcp__git__branches` with `remote: true` and `issue` `<issue-number>`, which keeps only the branches named `<type>/<issue-number>-<name>` (see [Branch Naming](#branch-naming)):
  - No match: check the local branches too, with `mcp__git__branches` and the same `issue`, because a previous session whose push was denied leaves its branch only in this clone, and `mcp__git__create_branch` refuses a name that already exists locally. If one or more local branches match, neither switch to one nor branch fresh: stop and ask the human which, if any, to continue, naming each matching branch with what `mcp__git__branches` shows for it (its upstream, whether that upstream is gone, and how many commits it is ahead and behind), because nothing shows whether a local-only branch is still live work or which of several matches is the current one. Only when neither lists a match, branch fresh from `main` as normal, with `mcp__git__create_branch`.
  - Match found: compare it against `main` with `mcp__git__compare` (`head` `origin/<branch>`, `base` `origin/main`):
    - `ahead` is `0` (not ahead of `main`): use the existing branch rather than branching fresh, because `mcp__git__create_branch` refuses a name that already exists locally or on `origin`. Switch to it with `mcp__git__switch` (which creates a local branch tracking `origin`'s when there is none), then `mcp__git__fast_forward` to bring a local copy that already existed level with `origin`'s branch, then bring it level with `main` by the [When to Rebase](git-rebasing.instructions.md#when-to-rebase) procedure. If `mcp__git__fast_forward` or `mcp__git__rebase_on_main` refuses (for example a stale local copy holding commits `origin`'s branch lacks, which the comparison against `origin/<branch>` does not show), stop and report its output verbatim as [Command Failure Reporting](#command-failure-reporting-mandatory) requires; never pick another branch name or get round the refusal another way.
    - `ahead` is more than `0`: switch to it with `mcp__git__switch` and continue from there instead of branching again, rebasing first per the bullet above if `origin/main` has advanced.

## Pushing Branches

- Push with `mcp__git__push`. It pushes the current branch to the branch of the same name on `origin` and sets the upstream itself when the branch has none, so the first push needs nothing extra.
- It refuses `main`, `master`, `develop`, `release/*`, `origin`'s default branch, a detached HEAD and a rebase or merge in progress. Set `force_with_lease` only for a rebased branch, under [Force-Pushing a Rebased Branch](git-rebasing.instructions.md#force-pushing-a-rebased-branch-mandatory).

## Command Failure Reporting (MANDATORY)

When any git operation fails or a git MCP tool refuses it (push, rebase, fetch, etc.), you **must** quote the exact output verbatim in any issue or PR comment before posting any explanation or diagnosis: the git output the tool returns, or the content of the output file whose path it returns. Never substitute a narrative about why an operation might have failed for the actual error output.

Paste that output, unchanged, into the comment body of a separate `mcp__cfwf__comment_add` call:

```text
mcp__cfwf__comment_add  repo: OWNER/REPO  pr: NUMBER
  body:
  mcp__git__push failed with:

  <exact git output the tool returned>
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

- Check for open Dependabot PRs covering them (`mcp__cfwf__pr_list` with `repo` and `labels` `["dependencies"]`, which lists only the open PRs carrying the `dependencies` label), and for the advisories themselves (`mcp__cfwf__repo_advisories` with `repo`).
- If none exist, read the repo's Dependabot alerts with `mcp__cfwf__repo_dependabot_alerts` and for any manually fixable advisory create a GitHub issue labelled `Security` and `AI-Work`, naming the package, severity, and fix steps.

## Pre-Commit Hook Known Incompatibilities

- **dotenv-linter**: use `entry: dotenv-linter check`; v3.x requires the `check` subcommand before the filename.

## Template Rule Escalation (Non-Template Repos Only)

When working outside `credfeto/cs-template` and a gap in the global template rules is found:

- **P1.** Do not apply the change locally.
- **P2.** Create an issue in `credfeto/cs-template`, titled per [Issue Titles](github-cli.instructions.md#issue-titles-mandatory) (a local title rule takes precedence where one exists); see [git.examples.md](git.examples.md) for the command template.
- **P3.** The issue must include: source repository, current behaviour/gap, proposed rule text, reason for template propagation.
- **P4.** Note the issue URL in any relevant commit or PR description.
- **P5.** Continue work without waiting for the template issue to be resolved.
