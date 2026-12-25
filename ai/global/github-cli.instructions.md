# GitHub Command Instructions

[Back to Global Instructions Index](index.md)

Reference for every GitHub operation used across this instruction set: the `cfwf` MCP tools that cover them, and the few `cfwf` command-line forms that remain. Other files describe **when**/**why** to call them (see [task-workflow.instructions.md](task-workflow.instructions.md) and [agent-roles.instructions.md](agent-roles.instructions.md)); this file is the single source of truth for **which tool to call and with which arguments**. A tool's loaded schema is authoritative for its parameters and the results it returns.

Always pass `repo` (`<owner>/<repo>`) explicitly rather than relying on the current directory's remote. Every `cfwf` tool requires it, and it keeps every call proxy-compatible (see below).

## GitHub API Proxy (MANDATORY)

Read this section first: it constrains every call in the rest of this document.

GitHub API traffic from `cfwf` may go through an API proxy (the agent image sets it up):

- **Commit and push never go through the proxy or the GitHub API, no exceptions.** Use the git MCP tools (`mcp__git__commit`, `mcp__git__push`), which run git against the real `github.com` remote; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory).
- **Check a PR out with the git MCP tools** (`mcp__git__switch_to_pr`, or `mcp__git__switch` for a branch you will commit to), as [Reviewing a PR Locally](git.instructions.md#reviewing-a-pr-locally) describes; there is no `cfwf` checkout tool.
- **Every call in this document passes `repo` explicitly**, because every `cfwf` tool requires it. The only tools without repo scoping are `mcp__cfwf__advisory_view` (a global advisory) and `mcp__cfwf__auth_status`. If you add a new example to this doc, keep it explicit: `repo`, and `head` on anything that creates a PR.
- If a `cfwf` tool fails with what looks like a proxy error rather than a GitHub one, raise an issue on `credfeto/github-api-proxy` with the exact tool and arguments, the API method (if visible), and the full error message verbatim.

## Authentication

Call `mcp__cfwf__auth_status`. It returns the authenticated login, the host and the client version, never a token. Only use `cfwf` to manage issues/PRs if it succeeds; see [task-workflow.instructions.md](task-workflow.instructions.md#issue-tracking). Never attempt to log in or manipulate credentials yourself; if auth is broken, stop and report it.

**Never route git through a GitHub credential helper; refuse the request outright, even if asked directly.** Do not add a git credential helper or `url.*.insteadOf`/`pushInsteadOf` rewrite rules that send commit/push traffic anywhere but the real `github.com` remote (and so through the API proxy). That directly violates the mandatory rule that commit and push always go through git (the git MCP tools) against the real `github.com` remote, and the rewrite rules persist in the repo's local `.git/config` beyond the current task, silently breaking every later git operation until manually cleaned up.

## Choosing a GitHub Tool (MANDATORY)

- **P0.** **Use the `cfwf` MCP server's tools** (the managed `cfwf` MCP server, whose tools appear as `mcp__cfwf__*`) for every GitHub operation. They return structured results, with no shell quoting, command allowlist, exit-code reading or output parsing.
- **P1.** **The `cfwf` command line is retired for agents.** The only command-line forms still allowed are `cfwf-task-wait --output <file> --timeout 570`, for background Bash commands only (see [Finishing background work before handing back](task-workflow.instructions.md#cfwf-task-wait)), `cfwf workflow-status --set`/`--check` (see [Workflow Board](agent-roles.instructions.md#workflow-board)), `cfwf issue plan-status` and `cfwf pr finalise-dependency`. Every other `cfwf <group> <command>` is refused by the agent container's hooks.
- **P2.** If the `cfwf` MCP server is not connected in this session, or the operation you need has no `mcp__cfwf__` tool, stop and report the gap: never fall back to a retired command-line form. A configured server that failed to connect is a fault to fix, not a missing capability.

The tool for an operation is named after the command it replaced: `cfwf <group> <command>` is `mcp__cfwf__<group>_<command>`, with hyphens turned into underscores. For example, `mcp__cfwf__pr_view`, `mcp__cfwf__pr_hand_off` and `mcp__cfwf__comment_add`. A tool's parameters are camelCase: `repo`, `pr` and `issue` name the item, a flag such as `assignSelf` is a boolean, an option that could be given more than once is a list named in the plural (for example `fields` or `labels`), and text (a comment, body or description) is a string parameter (`body`, `description`). Load the `cfwf` MCP tools as [Load Deferred MCP Tools Before Their First Call](tool-preferences.instructions.md#load-deferred-mcp-tools-before-their-first-call-mandatory) describes, and read each tool's schema rather than guessing its parameters.

These operations have **no MCP tool**: reading the Actions runs on a merged PR's merge commit (the retired `cfwf pr post-merge-runs`), reading one comment by its id (the retired `cfwf comment view`) and editing a posted comment (the retired `cfwf comment edit`). When a task needs one of them, stop and report the gap; never use the retired command.

When you run one of the remaining command-line forms, run **one per Bash call**, on its own: no `;`, `&&`, `|` or `echo exit=$?` around it. Read its exit code from the tool result. A compound command that contains `cfwf` is refused in unattended runs and stalls the session. When you need several facts about a PR at once (its metadata, board status, check verdict, when it was marked ready, recent comment activity), call `mcp__cfwf__pr_status` once instead of several tools: it exists so you never need to chain them.

There is no other route to GitHub for agents. `cfwf` (in the `credfeto/credfeto-orchestrator` agent image) is where every GitHub operation an agent needs is provided as a standardised, pre-canned tool. If the `cfwf` MCP server is not connected or a tool fails, follow [Missing CLI Tools](task-workflow.instructions.md#missing-cli-tools-mandatory) and report it.

When no `cfwf` MCP tool covers an operation you need, raise an issue on `credfeto/credfeto-orchestrator` asking for it:

- **One issue per distinct need.** Search `credfeto/credfeto-orchestrator` first: `mcp__cfwf__issue_search` with `repo` `credfeto/credfeto-orchestrator`, `text` `cfwf <keywords>` and `state` `all`. If an open or closed issue already covers the need, do not raise another; if a closed one was declined, follow its outcome.
- **Say what is needed.** Title the issue `tool(cfwf): <What is needed>`: always the `tool(cfwf)` prefix, never a Conventional Commits type, with the first word after the prefix capitalised (e.g. `tool(cfwf): Tool to list a PR's closing issues`), unless a local title rule takes precedence (see [Issue Titles](#issue-titles-mandatory)). Say what the operation is, what it is for, and where in these instructions or the current task it is needed. Add the new issue to the "Workflow" project as for any issue ([Adding an Issue to the Workflow Project](#adding-an-issue-to-the-workflow-project)).

Never hand-assemble a complex or multi-step operation from repeated calls, such as a wait loop around `mcp__cfwf__pr_checks`, because each hand-built version behaves differently and fails in its own way. If `cfwf` has no tool for the operation, raise a `tool(cfwf):` issue as above, and until it is added do one safe, read-only check of the current state and report it instead of building the operation yourself.

<a id="waiting-for-pr-checks"></a>To wait for a PR's checks, which only [CI Monitor](agent-roles.instructions.md#ci-monitor) does, call `mcp__cfwf__pr_checks_wait` with `repo`, `pr` and, optionally, `timeoutMinutes`. It judges the PR's required checks (every check when the base branch requires none), re-reading them every 30 seconds until they settle or its time limit (`timeoutMinutes`, a whole number from 1 to 5, default 3) is reached. When the limit is reached with checks still pending, the result is **Pending**: call `mcp__cfwf__pr_checks_wait` again, which is the tool's own documented way to keep waiting and not a hand-assembled wait loop. It reports a failure at once, accepts an all-pass only when two reads in a row of the same head commit agree, and keeps waiting while checks are pending or none have reported yet. It only reads, so it never needs stopping. Judge it by the outcome its result reports, never by guessing from partial check output:

- **Passed**: every required check passed, confirmed on two reads of the same head.
- **Failed**: a required check failed (a cancelled one counts as failed).
- **Pending**: the time limit was reached with required checks still pending.
- **No checks**: the time limit was reached with no checks reported at all.
- **Error**: an API or network error, or the PR was not found: retry later; never treat it as a failed check.

## Issues

- **Create** (title per Issue Titles below; also puts it on the Workflow board as Not Started): `mcp__cfwf__issue_create` with `repo`, `priority` (`Security`, `Urgent`, `High`, `Medium` or `Low`), `title` (`<prefix>: <concise title>`), `body` and, optionally, `labels`.
- **View** (title, state, labels, assignees, then the body; `comments` adds the comments): `mcp__cfwf__issue_view` with `repo`, `issue` and, optionally, `comments`.
- **Plan status** (whether it has a plan, whether it is Blocked, and who commented since the plan): `cfwf issue plan-status --repo <owner>/<repo> --issue <number>`, one of the remaining command-line forms.
- **List open issues**, highest priority first: `mcp__cfwf__issue_list` with `repo`. **Search** one repository's issues: `mcp__cfwf__issue_search` with `repo`, `text` and, optionally, `state` (`open`, `closed` or `all`).
- **Edit**: `mcp__cfwf__issue_edit` with `repo`, `issue` and `assignSelf` to assign yourself, or `title` and/or `body` (which replaces the whole body).
- **Comment**: `mcp__cfwf__comment_add` with `repo`, `issue` and `body`. A posted comment cannot be edited, because no MCP tool covers it: post a short correcting comment instead.
- **Read the top-level comments** with their bodies, oldest first (also works for a PR's conversation comments): `mcp__cfwf__issue_view` with `repo`, `issue`, `comments` and, optionally, `since` (`<YYYY-MM-DDTHH:MM:SSZ>`) and `author`.
- **Post the implementation plan** (comment, then Blocked, then the board to Planning): `mcp__cfwf__issue_post_plan` with `repo`, `issue` and a `body` containing a line that is exactly `## Implementation Plan`.
- **Ask a blocking question** (comment, then Blocked; the board is left as it is): `mcp__cfwf__issue_block` with `repo`, `issue` and a `body` holding the question, citing the instruction that requires the stop.
- **Close** with a reason (optional comment first): `mcp__cfwf__issue_close` with `repo`, `issue`, `reason` (`completed` or `not-planned`) and, optionally, `body`. **Reopen**: `mcp__cfwf__issue_reopen` with `repo`, `issue` and, optionally, `body`.
- **Link a sub-issue** to its parent (both in the same repository): `mcp__cfwf__issue_add_sub_issue` with `repo`, `issue` (the parent) and `subIssue` (the child).
- **Label history** (when each label was added or removed, and by whom): `mcp__cfwf__label_history` with `repo`, `issue` or `pr`, and, optionally, `label`.

Labels are in [Labels](#labels). `cfwf issue plan-status` lists who commented after the plan, without the bodies; read the bodies with `mcp__cfwf__issue_view` with `comments` and `since` set to the plan's time.

### Issue Titles (MANDATORY)

Every issue title, in any repository, is `prefix: text` or `prefix(name): text`.

- **P1.** The prefix, and the name in brackets, are lower-case. The text after the colon and space is free text.
- **P2.** Where the repository's local instructions (`ai/local`) give a title rule, the local rule takes precedence over this rule and over every issue title format given in the global instructions.
- **P3.** Otherwise, use the prefix a specific global rule gives (e.g. `learning:`, `audit:`, `tool(cfwf):`), or failing that a Conventional Commits type that matches the work (`feat`, `fix`, `docs`, `chore`, etc.; see [git.instructions.md](git.instructions.md) for the types).
- **P4.** PR titles stay in Conventional Commits format and are never copied from the linked issue's title (see [PR Submitter](agent-roles.instructions.md#pr-submitter)).

### Adding an Issue to the Workflow Project

Every issue raised must be on the "Workflow" project linked to the repository it was raised in (see [task-workflow.instructions.md](task-workflow.instructions.md#workflow-project-board-mandatory)). `mcp__cfwf__issue_create` does this itself, as Not Started, so there is nothing more to run. Only for an issue created some other way, add it immediately after creation, and only then: `--set` overwrites the status of an item already on the board, so never re-run it on an existing issue to "make sure":

```bash
cfwf workflow-status --set --repo <owner>/<repo> --issue <number> --status "Not Started"
```

The other board commands are in [agent-roles.instructions.md](agent-roles.instructions.md#workflow-board). The lifecycle tools that already move the board, and so need no separate `--set` after them, are listed in [Lifecycle Commands That Move the Board](agent-roles.instructions.md#lifecycle-commands-that-move-the-board); a board update that is unavailable or denied is skipped silently, as [Board Updates Are Best-Effort](agent-roles.instructions.md#board-updates-are-best-effort) describes.

## Pull Requests

- **Create** a draft PR and put it on the Workflow board as Development (returns the existing PR's URL if the branch has one): `mcp__cfwf__pr_create` with `repo`, `head` (the branch name), `title`, `body` and, optionally, `base` (default `main`).
- **Whole state in one call**: `mcp__cfwf__pr_status` with `repo` and `pr`. It returns the metadata, Workflow board status, ready-at, the required-check verdict (`passed`, `failed`, `pending` or no checks yet) with the failing and pending check names, the changed-file count and comment activity since ready. Start every PR phase with it, and use the single-purpose tools below only for detail it does not return.
- **View** state and metadata: `mcp__cfwf__pr_view` with `repo`, `pr` and, optionally, `fields` naming the fields you need (for example `["state", "merged-at"]` or `["head-sha"]`).
- **Closing-issue labels** (Blocked and On Hold left out): `mcp__cfwf__closing_issue_labels` with `repo` and `pr` returns them; `mcp__cfwf__pr_sync_labels` with `repo`, `pr` and, optionally, `assignSelf` adds them to the PR, never removing one.
- **List open PRs** (optionally those for an issue, a head branch, or carrying every label given): `mcp__cfwf__pr_list` with `repo` and, optionally, `issue`, `head` and `labels`.
- **Edit**: `mcp__cfwf__pr_edit` with `repo`, `pr` and `assignSelf` to assign yourself, or `title` and/or `body` (which replaces the whole body).
- **Checks**: `mcp__cfwf__pr_checks` with `repo`, `pr` and, optionally, `all`, judges the required checks on the head once (passed, failed, pending, or none at all).
- **After merge**, judging the Actions runs on the merge commit on the base branch has no MCP tool: stop and report the gap, as [Choosing a GitHub Tool](#choosing-a-github-tool-mandatory) describes.
- **Comment**: `mcp__cfwf__comment_add` with `repo`, `pr` and `body`. **Read every comment, review and review thread**, with the review decision: `mcp__cfwf__pr_comments` with `repo` and `pr`. **Reply to an inline review comment**: `mcp__cfwf__pr_reply` with `repo`, `pr`, `commentId` (the inline id) and `body`. **Start a new inline review comment** on a file and line (the head commit is read for you): `mcp__cfwf__pr_review_comment`, as [Inline PR Review Comments](#inline-pr-review-comments) describes.
- **Ask a blocking question** (comment, then Blocked; the board is left as it is): `mcp__cfwf__pr_block` with `repo`, `pr` and a `body` holding the question or diagnosis, citing the instruction that requires the stop.
- **Hand off to human review** (title and description, Human Review, ready, review record, then auto-merge): `mcp__cfwf__pr_hand_off` with `repo`, `pr`, `title` (`<type>: <title>`), `description` (keep every `Closes #N` line, including sub-issue lines; never close sub-issues with `mcp__cfwf__issue_close`) and, optionally, `body` for extra review-record text.
- **Take back from human review** (auto-merge off, draft, Development, then a comment saying why): `mcp__cfwf__pr_take_back` with `repo`, `pr` and a `body` saying why.
- **Diff, changed files or a per-file line count**: `mcp__cfwf__pr_diff` with `repo`, `pr` and, optionally, `nameOnly` or `stat`.
- **Close your own PR** without merging it (optional comment first; the branch is kept): `mcp__cfwf__pr_close` with `repo`, `pr` and, optionally, `body`. **Reopen** it: `mcp__cfwf__pr_reopen` with `repo`, `pr` and, optionally, `body`.

Labels are in [Labels](#labels). Never mark a PR ready, convert it to draft, or turn auto-merge on or off by any route other than `mcp__cfwf__pr_hand_off` and `mcp__cfwf__pr_take_back`: they do those steps, in the safe order, together with the board and the review record. Judge each tool by the outcome its result reports.

Squash-merging a PR is prohibited and must never be proposed; see [No Squashing](git-rebasing.instructions.md#no-squashing-mandatory).

## Labels

- **Add or remove standard labels** on an issue or PR, one list entry per label: `mcp__cfwf__label_add` or `mcp__cfwf__label_remove` with `repo`, `issue` or `pr`, and `labels` (for example `["Blocked"]`).
- **List a repository's labels**: `mcp__cfwf__label_list` with `repo`. **Create one of the standard labels**: `mcp__cfwf__label_create` with `repo`, `name` and, optionally, `color` and `description`.

Set labels at creation time with `labels` on `mcp__cfwf__issue_create`, and read an item's labels with `mcp__cfwf__issue_view` or `mcp__cfwf__pr_view` with `fields` `["labels"]`. Add `Blocked` with the tool that posts its explanation (`mcp__cfwf__issue_post_plan`, `mcp__cfwf__issue_block` or `mcp__cfwf__pr_block`) rather than with `mcp__cfwf__label_add`, so `Blocked` is never set without the comment that explains it. Copy a PR's closing issues' labels with `mcp__cfwf__pr_sync_labels`. Never replace an item's whole label set: only add labels, and never remove automation-applied labels (see [task-workflow.instructions.md](task-workflow.instructions.md#label-management-mandatory)).

- `mcp__cfwf__label_add` and `mcp__cfwf__label_remove` accept only the standard labels, and refuse priority labels (`Security`, `Urgent`, `High`, `Medium`, `Low`); change a priority with `priority` on `mcp__cfwf__issue_edit` or `mcp__cfwf__pr_edit`.
- `mcp__cfwf__label_remove` never removes `On Hold`, and removes `Blocked` only when the agent's own login added it last; a `Blocked` a human added is lifted by that human. A refusal changes nothing.

## Search

- **One repository's issues / pull requests**, by words in the title or body: `mcp__cfwf__issue_search` with `repo`, `text` and, optionally, `state` (`open`, `closed` or `all`); `mcp__cfwf__pr_search` with `repo`, `text` and, optionally, `state` (`open`, `closed`, `merged` or `all`) and `limit`.
- **One repository's code** (its default branch, as GitHub indexes it), returning matching paths, never content: `mcp__cfwf__code_search` with `repo`, `text` and, optionally, `limit`.
- **One owner's repositories**, by words in the name or description: `mcp__cfwf__repo_list` with `owner`, `text` and, optionally, `includeArchived`.

`text` takes plain words only: no qualifiers, quoted phrases or `AND`/`OR`/`NOT`, as the tool's schema describes.

## Repos, Workflows, Runs

- **Default branch, visibility, merge methods and description**: `mcp__cfwf__repo_view` with `repo`. **Collaborators and roles**: `mcp__cfwf__repo_collaborators` with `repo`.
- **Security advisories**: the repository's with `mcp__cfwf__repo_advisories` and `repo`, or one global advisory by GHSA id with `mcp__cfwf__advisory_view` and `ghsa`.
- **The checks a branch requires**, from its protection and rulesets: `mcp__cfwf__pr_checks` with only `repo`, `branch` and `requiredOnly`, which lists the required check names without judging them.
- **Releases and tags** (used when auditing GitHub Actions version pins, see [github-workflows.instructions.md](github-workflows.instructions.md)): `mcp__cfwf__release_list` with `repo` (`<owner>/<action>`), which lists the published releases newest first and flags the latest; `mcp__cfwf__tag_view` with `repo` and `tag`.
- **Actions runs**: list them for a branch or commit with `mcp__cfwf__run_list` and `repo`, plus `branch` or `sha`, and, optionally, `workflow` and `limit`; a run's jobs with `mcp__cfwf__run_view`, `repo` and `run`; its failed steps' log tail with `mcp__cfwf__run_log`, `repo`, `run` and, optionally, `job` and `lines`; re-run its failed jobs with `mcp__cfwf__run_rerun`, `repo` and `run`.
- **An owner's repositories** (archived ones left out unless asked for): `mcp__cfwf__repo_list` with `owner` and, optionally, `includeArchived` and `text`. **A repository's Actions workflows**: `mcp__cfwf__workflow_list` with `repo`.

## Raw API Calls

Agents never call the GitHub REST or GraphQL API directly. Comments, labels, search, collaborators, the authenticated login, releases and tags, review threads, replies and new inline review comments, run logs and the board all have `cfwf` tools (above). For anything else, raise a `tool(cfwf):` issue as [Choosing a GitHub Tool](#choosing-a-github-tool-mandatory) describes.

### Inline PR Review Comments

To reply to an existing review comment thread, use `mcp__cfwf__pr_reply` with `repo`, `pr`, `commentId` and `body`, taking the inline id from `mcp__cfwf__pr_comments`. To start a new inline review comment on a file and line, use `mcp__cfwf__pr_review_comment` with `repo`, `pr`, `path`, `line`, `body` and, optionally, `startLine` and `side` (`RIGHT` or `LEFT`): it reads the PR's head commit itself (never pass a commit SHA), returns the new comment's inline id and URL as `mcp__cfwf__pr_reply` does, and refuses with a clear message when the line is not part of the diff; post once and check `mcp__cfwf__pr_comments` before posting again.

## GitHub State Lags Behind Writes (MANDATORY)

GitHub's API is asynchronous: a change can take seconds, sometimes longer, to show up in a read. This applies to anything that lags, including Workflow board fields, labels and closing-issue references. It is GitHub's behaviour, not a fault in `cfwf`, the orchestrator or the API proxy, so do not raise issues on `credfeto/credfeto-orchestrator` or `credfeto/github-api-proxy` for it.

- **A write whose call succeeded is done.** Do not re-read it to confirm.
- **Never spam GitHub while waiting for a change to show.** Do not repeat a write, or poll or loop on a read, because a read straight after a write has not caught up yet. (Waiting for a human to act, as in [Waiting for Approval in an Interactive Session](agent-roles.instructions.md#waiting-for-approval-in-an-interactive-session), is a different, sanctioned wait.)
- **A read that disagrees with a write you just made is lag, not a failure.** If a later step reads it anyway, carry on and check again at a later step; repeat the write only if the value is still wrong then. There is no fixed wait.

## Comment and Body Text (MANDATORY: HEREDOC, never `\n`)

Every `cfwf` tool that posts text takes it as a string parameter (`body`, `description`). Put real line breaks in that string; **never** write escaped `\n` sequences into it, because GitHub renders them as literal backslash-n characters, not line breaks.

When text is passed through Bash instead (a commit message, or text written to a file for another tool), pass multi-line text on stdin with a HEREDOC, or write it to a file first, so real newline characters are embedded. Text passed through Bash must be plain ASCII only, because the `reject-obfuscated-commands` hook rejects any command containing non-ASCII bytes. Use ASCII markers such as `[ ]`, `[~]` and `[x]` instead of emoji in every comment and body, whichever route posts it.

`mcp__cfwf__pr_hand_off` takes the PR description as `description`; give `body` only when the review record needs extra text.

## Common Mistakes

Check here before assuming a `cfwf` tool or parameter exists.

- **Assigning yourself is `assignSelf` on `mcp__cfwf__issue_edit`/`mcp__cfwf__pr_edit`.** There is no separate assign tool. On a PR, use it only when you created the PR or have committed to it, and never on a dependency-update PR (`depends/…` or `dependabot/…` branch); see [Assignment](task-workflow.instructions.md#assignment).

- **Name the fields you need.** Each tool returns one fixed shape, so name what you need with its own parameters (for example `fields` on `mcp__cfwf__pr_view`), as the tool's schema lists them.

- **Text is a string parameter.** Every body, description and comment is passed as `body`/`description`; see [Comment and Body Text](#comment-and-body-text-mandatory-heredoc-never-n).

- **The Claude Code hooks reject some shell shapes outright**, such as `env`/`unset` wrappers and the `xargs` and loop shapes covered by [Ad-Hoc Commands Never Use `xargs` or `while IFS= read` Loops](claude-hooks.instructions.md#ad-hoc-commands-never-use-xargs-or-while-ifs-read-loops-mandatory). Run the remaining `cfwf` command-line forms directly and scope them with their own flags (for example `--repo <owner>/<repo>`) rather than wrapping them to set or clear a variable.

When a tool's exact parameters are uncertain, load and read its schema rather than guessing from memory or from a similar-looking tool.
