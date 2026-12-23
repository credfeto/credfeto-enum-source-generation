# Task Workflow Instructions

> Always loaded.

[Back to Global Instructions Index](index.md)

## Numbering and Cross-Reference Conventions (MANDATORY)

Applies everywhere a list of this kind is produced: in instruction files, and in an issue/PR comment or live chat (e.g. an `## Implementation Plan` comment, per [Ad-Hoc Prompt Intake](#ad-hoc-prompt-intake-mandatory) below).

- **Assumptions**: a lower-case alpha sequence (`a.`, `b.`, `c.`, ...)
- **Open questions**: a `Q`-prefixed numbered sequence (`Q1.`, `Q2.`, `Q3.`, ...)
- **Plan/procedure steps**: a `P`-prefixed sequence (`P1.`, `P2.`, `P3.`, ...). **Never `P0`.** If a list would otherwise need a zero-indexed step, renumber the whole list to start at `P1` and update every reference to the shifted numbers.
- **Presentation order**: whenever labelled items (findings, questions, assumptions, steps) are presented as a list or table, show them in ascending label order (`R1`, `R2`, ... `R8`), never regrouped out of sequence, because a reader scanning for the last label assumes the list ends there. To group items, add a column or tag for the group rather than reordering the rows.
- **Encoding in committed Markdown files**: write `P`/`Q`/alpha steps as bullets with a bold label (`- **P1.** text`), not as literal ordered-list markers (`1. text` or `P1. text`). A literal `1.`/`P1.` marker is parsed as a new list item by CommonMark, which detaches any nested bullets, fenced code blocks, or continuation paragraphs that were children of the previous item; the bullet form keeps them nested (indent nested content 2 spaces under a `-` marker, not 3). This does not apply to prose in live chat or an issue/PR comment, where plain `P1.`/`Q1.`/`a.` text is fine.
- **CI enforcement**: the `PR: AI Instructions Lint` workflow fails a PR that starts a list item with a literal numbered marker in `ai/global/*.instructions.md` or `.ai-instructions`, and one that leaves a named anchor under `ai/` with no incoming link or a `#fragment` link with no matching heading or anchor. Fix the Markdown rather than working around the check, because both faults break silently otherwise.

### Numbers Are Never Reused

Within one work item, every numbering scheme keeps counting up and is never restarted: `Q` questions, alpha assumptions, `P` plan steps, and any other numbered list in live chat or an issue or PR comment. A number then names exactly one item for the life of the work item, so a later answer or reference such as "re Q3" can only mean one thing.

- A work item spans its issue and its PR, so the PR's first question continues from the last one asked on the issue: if the issue asked `Q1` to `Q6`, the PR starts at `Q7`.
- A revised or follow-up plan continues the numbering of the plan it supersedes rather than starting again.
- Alpha assumptions run on past `z.` to `aa.`, `ab.` and so on.
- Find the next free number by scanning the work item's issue and PR comments, and the conversation, for the highest number used so far in that scheme.
- Committed instruction files with self-contained procedures are unaffected and number each list from `P1`, because each list is read on its own and references into it from elsewhere use [named anchors](#named-anchors-for-cross-referenced-steps), not numbers.
- Numbers need not be unique across unrelated work items.

For example, an issue's plan asks `Q1` to `Q3` and lists assumptions `a.` and `b.`. A later batch of questions in chat starts at `Q4`, a revised plan's first new assumption is `c.`, and the first question on the PR continues from the highest `Q` used so far.

### Named Anchors for Cross-Referenced Steps

Never reference a step by its number from **another list or file**: a plain "step 2" or "item 4" breaks silently the next time that list is renumbered, and the reference lives far enough from its target that an editor renumbering one won't think to check the other. Instead, give the target step a named, invisible HTML anchor and link to it:

```markdown
- **P4.** <a id="phase-b-convergence"></a>Otherwise, judge convergence yourself from the PR's history of prior code-review comments...
```

Place the `<a id="...">` tag inline at the very start of the item's own text, never on its own line; a bare HTML block between list items terminates the list under CommonMark. Name the anchor after the step's content (`phase-b-convergence`), not its position (`phase-b-p4`), so the link survives future renumbering. Reference it from elsewhere as a normal Markdown link: `[Phase B's P4](agent-roles.instructions.md#phase-b-convergence)`. This repo's `.markdownlint.json` allows `<a>` via an MD033 override for exactly this purpose.

A step referring to a **sibling step within its own list** (e.g. "return to P2", "once P4 is clean, go to P5") does not need an anchor: renumbering that list is a single, self-contained edit, and its own internal references get fixed as part of the same edit; there's no separate file or list left stale. Only add an anchor once the reference crosses to different content that could be edited independently.

## Assignment

- Assign yourself to the issue before starting work: `mcp__cfwf__issue_edit` with `repo`, `issue` and `assignSelf` `true`.  Do not assign it to yourself if you are ONLY raising the issue!
- Only work on unassigned issues or issues already assigned to you.
- Create an issue raised for later work (one you are not starting in this session, such as a follow-up, a matching issue in another repo, or a security bug filed from a review) with no assignee, and assign it only when work on it starts. `assignSelf` assigns whichever account `cfwf` is logged in as, often the owner's, and the rule above then stops any other agent or person picking it up.
- Assign yourself to a PR you created or have committed to: `mcp__cfwf__pr_edit` with `repo`, `pr` and `assignSelf` `true`. Do not try it on a PR with no commit of yours (someone else's PR): the tool refuses it, and that refusal is expected and needs no comment.
- Never assign yourself to a dependency-update PR (branch `depends/…` or `dependabot/…`), and never change its assignees, even when it carries your commit. A maintainer adopts it by being its assignee, which already makes it yours to work; changing the assignees drops it from the work queue.

## GitHub Issue and PR Labels

### Priority Labels (highest to lowest)

| Label | Meaning |
| --- | --- |
| `Security` | Security fix, highest possible priority |
| `Urgent` | Get this done ASAP; security fixes take precedence |
| `High` | Addressed after `Urgent` work |
| `Medium` | Addressed after `High` work |
| `Low` | Addressed after `Medium` work |
| _(untagged)_ | No priority set, tracked but timing does not matter |

When selecting the next issue to work on, prefer issues with higher-priority labels. Skip any issue labelled `On Hold` or `Blocked`.

### Status Labels

| Label | Meaning |
| --- | --- |
| `On Hold` | Needs further thought or cannot be implemented yet; do not start work |
| `Blocked` | Needs human input before work can continue; see [Blocked Label](agent-roles.instructions.md#blocked-label), and [Ask in Chat First](communication.instructions.md#ask-in-chat-first-mandatory) for when an interactive session adds it |

## Workflow Project Board (MANDATORY)

Every issue raised, in any repository and via any flow (deliverable issues, ad-hoc intake tracking issues, AI-initiated issues, sub-issues), must be added to the "Workflow" GitHub project linked to that repository, immediately after creation.

Add the issue with the `cfwf` tool in [github-cli.instructions.md](github-cli.instructions.md#adding-an-issue-to-the-workflow-project).

## GitHub Issue Creation (MANDATORY)

When asked to create or update a GitHub issue (i.e. the issue itself is the requested deliverable):

- **P1.** Enter Plan Mode.
- **P2.** Work out at a high level what code change the issue would represent: scope, affected files, approach.
- **P3.** Exit Plan Mode and return to auto.
- **P4.** Create the issue, or update the existing issue, using the plan output to write a meaningful description.

This is distinct from [Ad-Hoc Prompt Intake](#ad-hoc-prompt-intake-mandatory) below; that section covers being asked to _do_ something, where the issue is a tracking side-effect rather than the deliverable itself.

## Ad-Hoc Prompt Intake (MANDATORY)

Applies whenever a human asks you to _do_ something in the context of a repo (a task, not a request to raise an issue, which is covered above), and no existing issue or PR has already been specified as the thing to work on. No exception for triviality of the request, no exception for the `credfeto/cs-template` repo itself, and no "skip straight to diagnosis/fix in chat" alternative to offer or ask about: there is no path around this flow, so do not present it as a choice.

A question is not a request to do something, so this flow never applies to it: answer it, or investigate and answer, directly, with no issue created first, and stop there.

- **P1.** Before taking any other action, create a GitHub issue in the current repo:
  - Title: a concise summary of the prompt, in `<prefix>: <summary>` form per [Issue Titles](github-cli.instructions.md#issue-titles-mandatory) (the repo's local title rule takes precedence where one exists).
  - Body: the prompt, verbatim, as the starting point.
  - Labels: `AI-Work` and `Blocked` (minimum), always, regardless of who initiated the underlying task; add other relevant labels (e.g. priority) as appropriate.
- **P2.** Use Plan Mode to work out scope, affected files, and approach, and post it as an `## Implementation Plan` issue comment per the format in [agent-roles.instructions.md](agent-roles.instructions.md#issue-workflow-plan-first-new-issues-only).
- **P3.** As open questions are identified, add each as an issue comment as soon as it's identified; do not batch them all until the end. In an interactive session, also raise each in chat, in the [NEEDS YOU block](communication.instructions.md#needs-you-block-mandatory).
- **P4.** Do not proceed until an explicit human approval comment exists (`approved` / `lgtm`) and `Blocked` is removed; if approval came via live chat, mirror it as a GitHub comment first (see [Blocked Label](agent-roles.instructions.md#blocked-label)). In an interactive session, see [Waiting for Approval in an Interactive Session](agent-roles.instructions.md#waiting-for-approval-in-an-interactive-session), which applies to these tracking issues too.
- **P5.** Once approved and `Blocked` is removed, proceed via the routing table below and open a PR referencing the issue when ready.
- **P6.** See [Prompt Traceability](#prompt-traceability-mandatory) below for further prompts once an issue or PR already exists for the work.

## Prompt Traceability (MANDATORY)

Once a request is already tracked by an issue or PR (including one just created under [Ad-Hoc Prompt Intake](#ad-hoc-prompt-intake-mandatory) above), every subsequent prompt from the human that changes, redirects, or adds detail to that work must be recorded on that issue/PR:

- Comment with the prompt (verbatim, or a faithful summary for long prompts) and how it was resolved: a code change, an answered question, a scope adjustment, etc.
- Post this before or immediately after acting on the prompt; do not let several prompts accumulate unrecorded.
- This applies whether the prompt arrived as a live chat message or as a GitHub comment (GitHub comments are already covered by [Comment Replies](agent-roles.instructions.md#comment-replies-mandatory)).

## Correcting a Prior Claim (MANDATORY)

If a factual claim or finding you previously posted in an issue/PR body or comment turns out to be wrong (e.g. a root-cause statement, an evidence point, a "this is a deviation from process" assertion), post a new comment stating the correction and briefly why, quoting or referencing the original claim being corrected. Editing the body to also fix it is fine, but the comment is the mandatory part: a silent in-place body edit is not sufficient on its own, because GitHub only surfaces it as a small "edited" marker that a human reviewer can easily miss, unlike a comment which appears in the normal timeline.

This is distinct from [PR Title, Body, and Label Sync](#pr-title-body-and-label-sync-mandatory) below, which requires routine in-place edits to keep a PR's title/body/labels synced with its linked issues; that is not a correction and needs no comment. This rule is about retracting or fixing something substantive that was previously asserted as true.

## Check Live State Before Asking or Reporting (MANDATORY)

Before asking the human a question, or reporting that something is waiting on them (an approval, a review, a merge, a manual step), gather the answer yourself from what a command can show, because a question a command could have answered costs the human time and a stale report misleads them:

- Live GitHub state, read with the `cfwf` MCP tools, as [Choosing a GitHub Tool](github-cli.instructions.md#choosing-a-github-tool-mandatory) describes. For a PR, read it in one call first with `mcp__cfwf__pr_status` (`repo`, `pr`), which returns the board status, review decision, merge state, auto-merge, labels, check verdict, ready-at and comment counts together; use these single-purpose reads only for detail it does not return: the Workflow board status (`cfwf workflow-status --check --repo <owner/repo> (--pr <n> | --issue <n>)`), the review decision, merge state, auto-merge and labels (`mcp__cfwf__pr_view` with `repo`, `pr` and `fields` `["review-decision", "merge-state", "auto-merge", "labels"]`), the comments, reviews and review threads (`mcp__cfwf__pr_comments` with `repo` and `pr`), the required checks read as [CI Checks](agent-roles.instructions.md#ci-checks-mandatory) describes, the Actions runs (`mcp__cfwf__run_list` with `repo` and `branch`), and when the PR was last marked ready (`mcp__cfwf__pr_ready_at` with `repo` and `pr`).
- The repository itself and the instruction files.

Read state that can change (the review decision, the merge state, auto-merge and check states) immediately before reporting it, without polling, and never present an earlier read as current, because any of these can change while other work runs. Read check states as [CI Checks](agent-roles.instructions.md#ci-checks-mandatory) requires, where an all-passed result is accepted only if it is still true on the next check after it was first seen, so a single all-passed sighting is never reported as passed. When no second sighting is available, report that sighting as seen once and not yet confirmed. This is not a check on your own write, which [GitHub State Lags Behind Writes](github-cli.instructions.md#github-state-lags-behind-writes-mandatory) covers.

After posting any comment on an issue or PR (a plan, a question, a status comment or a reply), re-read that item's live state before saying anything more about it or deciding its next step, because a human may have acted on it while the comment was being written, and a decision based on the state read before posting acts on an item that has already moved on:

- **P1.** Read its labels (`Blocked` especially), the comments posted since your last read, and, when the repository has a Workflow board, its board status with `cfwf workflow-status --check --repo <owner/repo> (--pr <n> | --issue <n>)`. This read is for what others changed, not a check that your own comment landed, which [GitHub State Lags Behind Writes](github-cli.instructions.md#github-state-lags-behind-writes-mandatory) says never to do.
- **P2.** If the read shows a human approval or a human answer to a question you asked, act on it straight away, as the rules for that approval or answer describe, rather than leaving it for the next scheduled check, because waiting leaves work idle that the human has already unblocked.
- **P3.** A board read that fails or returns nothing is not "not approved": treat the status as unknown, decide from the labels and comments you could read, and read the board again at the next step rather than reporting or acting on a status you never saw.

Ask only for what no command can show, such as a design choice, an approval, a priority or a fact about the human's own environment. When you do ask, or report that something is waiting on the human, say what you checked and what it returned (for example "open, review required, no auto-merge set"), so the human can see the claim rests on a current read.

## Pre-Closure Decision Check (MANDATORY)

Before closing any issue or PR, check whether its Implementation Plan (Approach/Files-to-change text or an Open Question) or a later comment on it flagged a specific decision as required or pending (e.g. "needs policy sign-off", "pending a decision on X", an unresolved `Qn.`). If so, do not close until that specific item has a visible resolution of its own (a comment recording the decision, a link to the resolving issue/PR, or an explicit retraction), not just implicitly overtaken by whichever branch of the plan got implemented.

This is stricter than an unresolved `Qn.` alone: an Open Question already blocks via the Blocked-label approval gate ([Issue Workflow: Plan First](agent-roles.instructions.md#issue-workflow-plan-first-new-issues-only)), and removal of that label is not itself sufficient evidence this check is satisfied; the check here is that the resolution was actually posted, not merely that the item is otherwise ready to close. Applies equally to issues and PRs, including the closing points in [PR Workflow: AI Review Loop Phase E](agent-roles.instructions.md#phase-e-mark-ready) and [Large Multi-Handler / Multi-App Tasks P5](#large-multi-handler--multi-app-tasks).

## PR Lifecycle

- Only one active branch or open PR **per user** per repository at a time; do not create another until the current one is merged and closed.
- **Before blocking new work** because of an existing PR: always verify its current state with `mcp__cfwf__pr_view` (`repo`, `pr`, `fields` `["state", "merged-at"]`); never rely on conversation memory. A PR that was open earlier in the session may have since been merged.
- When adding work to an open PR (review comments, missing coverage, CI fixes), take it back with `mcp__cfwf__pr_take_back` (auto-merge off, then draft), as [Code Fixer](agent-roles.instructions.md#code-fixer) describes, because otherwise GitHub could merge the new change as soon as its checks pass, before it is reviewed. Keep it in draft until the [AI Review Loop](agent-roles.instructions.md#pr-workflow-ai-review-loop) has reviewed every new commit: only its [Phase E](agent-roles.instructions.md#phase-e-mark-ready) marks the PR ready, because PR Submitter always leaves the PR as draft, and its single `mcp__cfwf__pr_hand_off` call takes the PR out of draft and enables auto-merge together, leaving GitHub to hold the merge until the required checks, including those that skipped while the PR was a draft, and the review pass.

## Bot-Created PRs (MANDATORY, treat as your own)

github is configured to automatically create PRs from pushed branches. These PRs appear authored by `app/github-actions` but the commits are authored by you. **They are your work; treat them identically to PRs you created yourself.**

**Before starting any work in a repository:**

- **P1.** Call `mcp__cfwf__pr_list` with `repo`, which lists every open PR, whoever authored it.
- **P2.** For any PR authored by `app/github-actions`, check the commit authors: `mcp__cfwf__pr_view` with `repo`, `pr` and `fields` `["commit-authors"]`.
- **P3.** If **all commits** are from your account (you are the sole committer), **take ownership**: update the PR title and body to match the proper format (summary, `Closes #<n>`, test plan), add yourself as assignee, and treat it as your active PR for that repo.
- **P4.** If commits are from multiple authors (e.g. you plus a human or Copilot), do **not** take over; leave the PR as-is and do not claim it as yours.
- **P5.** Do **not** create a new branch or PR for the same issue; that would be duplicate work.

**When you find a duplicate pair** (a bot-created PR and one you authored yourself, for the same issue or branch):

- Keep whichever has the more complete body and later review activity.
- Close the other with a comment explaining which PR supersedes it.

**Checking for existing work before branching (MANDATORY):**

- Check branch names in all open PRs, not just PR authors. If any open PR's `headRefName` contains the issue number, that is your work from a prior session; resume it instead of creating a new branch.
- This only catches work that already has a PR open. A branch pushed but never turned into a PR (session died first) needs the separate check in [git.instructions.md's Branching section](git.instructions.md#branching).

## PR Title, Body, and Label Sync (MANDATORY)

On every agent run, for every PR being interacted with:

- **P1.** Ensure the **title** accurately reflects all changes in the PR; update it if the scope has changed.
- **P2.** Ensure the **body** summarises all changes and includes `Closes #<n>` for each linked issue and each sub-issue the PR completes, if any; sub-issues are closed by merging, never by hand.
- **P3.** Sync labels from all linked closing issues to the PR:

  ```text
  mcp__cfwf__pr_sync_labels  repo: <owner/repo>  pr: <pr>  [assignSelf: true]
  ```

  `mcp__cfwf__pr_sync_labels` adds the labels of every issue the PR closes to the PR, one label at a time, never removing one and never adding `Blocked` or `On Hold` (workflow-control labels are never synced from an issue to its PR). Its result names each label it added and says the PR is synced, nothing to add included. A label the PR's repository does not have is skipped with a warning; mention it in your report. An error is a failure to report, not "no labels": it can mean a closing issue could not be read after the others' labels were added. `assignSelf` also assigns the agent to the PR. `mcp__cfwf__closing_issue_labels` (`repo`, `pr`) only returns the labels it would sync.

- **P4.** Never remove any label from a PR or issue; GitHub workflows add labels automatically and they must not be removed. Sole exceptions: `Blocked` on live-chat plan approval, see [Waiting for Approval in an Interactive Session](agent-roles.instructions.md#waiting-for-approval-in-an-interactive-session) P5, and `Blocked` on a PR question answered in live chat, see [Blocked Label](agent-roles.instructions.md#blocked-label-live-chat-pr-answer) P6.

## Label Management (MANDATORY)

- Only ever add labels; never replace an item's whole label set, which destroys automatically-applied classification labels. Add labels with `mcp__cfwf__label_add` (`repo`, `issue` or `pr`, `labels`), which only ever adds; see [github-cli.instructions.md](github-cli.instructions.md#labels).
- Never remove labels from issues or PRs. GitHub workflows add classification labels automatically; removing them breaks automation. Sole exceptions: `Blocked` on live-chat plan approval, see [Waiting for Approval in an Interactive Session](agent-roles.instructions.md#waiting-for-approval-in-an-interactive-session) P5, and `Blocked` on a PR question answered in live chat, see [Blocked Label](agent-roles.instructions.md#blocked-label-live-chat-pr-answer) P6.

## Missing CLI Tools (MANDATORY)

If a required CLI tool is not found, **stop immediately and ask the user to install it**. Never:

- Search for the binary in alternative locations
- Manipulate PATH to try to find it
- Attempt to install it without being asked

**Exception for pre-commit hook tools:** Do not assume a tool is missing because `command -v` returns nothing in the current shell. Instead, follow the verification steps in [git.instructions.md](git.instructions.md); stage your changes and run the hook directly. Only block if it actually fails.

## Rules Compliance for In-Flight Work

Whenever an instruction file is added or updated, re-evaluate all open branches and PRs against the new rules. Fix any non-compliance before continuing; treat it the same as a CI failure.

## Instruction File Source Routing

- For changes to shared global instruction files (`ai/global/**`), raise an issue in `credfeto/cs-template`; it is the canonical source for those files.
- For changes specific to FunFair server projects, raise an issue in `funfair-tech/funfair-server-template` instead.
- Otherwise, make the change directly in the current repository.

## Large Multi-Handler / Multi-App Tasks

- **P1.** Create a top-level GitHub issue (if none specified); assign it; include the full original prompt as the body.
- **P2.** Comment findings on the issue before starting (handlers found, current state, etc.).
- **P3.** For each handler/app/component, create a sub-issue referencing the top-level issue; use the sub-issue number in branch names and commit messages.
- **P4.** Work on one handler/component at a time; commit and push before starting the next.
- **P5.** Never close a sub-issue by hand. The PR description carries a `Closes #<sub-issue>` line for every sub-issue the PR completes, so merging the PR closes them.

## Issue Tracking

- Only update issues if the `cfwf` MCP server is connected and authenticated (`mcp__cfwf__auth_status` succeeds); otherwise read code and the git log for state (`mcp__git__log`; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory)).
- Each sub-issue must list files with status: `[ ] Not started` / `[~] In progress` / `[x] Done`; update after each commit+push. The markers are plain ASCII so the update can be posted through Bash; see [Comment and Body Text](github-cli.instructions.md#comment-and-body-text-mandatory-heredoc-never-n).
- The top-level issue tracks only handler/app-level status (which sub-issues are open or closed by merged PRs, branches merged).
- Update the sub-issue after each significant commit+push; update the top-level issue when overall status changes.
- When resuming, update the issue with current state before continuing.

## Commit, Push, and Issue Update Cadence

- One logical change per commit; do not batch unrelated changes. Each change is made, tested and committed before the next starts, per [One change at a time](#one-change-at-a-time).

Per-file cadence for coverage tasks:

- **P1.** Write tests until the file reaches target coverage.
- **P2.** Commit the test file; push immediately.
- **P3.** Update the sub-issue to mark the file done.
- **P4.** Move to the next file.

For complex files, commit+push+update after each round; do not wait until fully complete.

> Pre-commit hooks may make commits slow; wait for them to complete before assuming failure.

## Background Tasks and Monitor Tool (MANDATORY)

This section covers waiting for a command that was **accepted** and is running; if a command was
instead **denied** by a `PreToolUse` hook, it never started at all and there is nothing to wait
for, see [claude-hooks.instructions.md](claude-hooks.instructions.md) for that case.

A long command runs with `run_in_background: true`. The role then waits for the harness's background-task completion notification and judges pass or fail only by the exit code that notification reports. It never uses the `Monitor` tool or a poll loop to wait for a command, because a poll condition that can never be met loops for ever and blocks the session, and the only reliable signal that a command has finished is the harness's own notification.

### Finishing background work before handing back

- **P1.** <a id="background-command-wait"></a>A role waits for the completion notification of each background command it started (a build, a test run, `pre-commit-check`) and judges the command only by the exit code the notification reports: 0 is a pass and anything else is a failure. A [git MCP call that runs hooks](#one-long-running-command) is not a background command: it blocks until git finishes, has no completion notification, and is judged by the result it returns (for `mcp__git__commit` and `mcp__git__amend_message`, `committed`, or `timedOut` with `elapsedSeconds` and an output file), as [Never Truncate Test/Commit Commands](#never-truncate-testcommit-commands-mandatory) describes. It never matches text the command prints, either to decide that the command has finished or that it succeeded, and never polls the command's output file for any text, including the harness's own `[exited with code N]` line, because test runners and hooks print whatever they like (`bats` prints TAP, for example), and waiting for a string the command never prints never ends. Reading the output once the notification has arrived, to find the cause of a failure, is fine.
- **P1a.** <a id="cfwf-task-wait"></a>When a role must wait for a background Bash command without ending its turn (for example the main session of an unattended run, as P2 describes), it waits with one blocking call instead of a poll loop: `cfwf-task-wait --output <file> --timeout 570`, where `<file>` is the output file named in the Bash command's `run_in_background` result, run in the foreground with the Bash tool's `timeout` set to 600000 and as its own Bash call, with nothing chained around it. Exit 0 means the command has finished and the end of its output is printed, not that the command passed: judge the command itself by its own exit code as P1 describes; exit 4 means it is still running, so run the same call again. `cfwf-task-wait` is only for background Bash commands: a sub-agent's result arrives on its own when it finishes, so it needs no wait, and `cfwf-task-wait` refuses a sub-agent's output file.
- **P2.** A sub-agent may end its turn while a background command it started is still running, because the harness holds the sub-agent and wakes it once when the command finishes, with the command's exit code. It never reports or hands back while the command is still running, because its report would describe a result it has not seen. The main session of an unattended `-p` run must not end its turn while such a command is running, because ending its turn ends the run and can leave the command killed before it finishes, leaving the half-done state P3 describes.
- **P3.** A role never stops a background command it started with `TaskStop`, except for the deadline use in P4, because the command must finish and clean up after itself, and killing it can leave a stale `.git/index.lock`, partial build output or a push in an unknown state. Nothing in the harness bounds how long a command runs, so the [30-minute deadline](#poll-loop-deadline) is enforced by the main session instead, as that rule describes.
- **P4.** `TaskStop` has only these uses:
  - the main session stopping a background shell command that has overrun the [30-minute deadline](#poll-loop-deadline) (an in-flight git MCP call cannot be stopped this way);
  - the Orchestrator stopping a sub-agent that has already delivered its final report and is only repeating it (see [Orchestrator](agent-roles.instructions.md#orchestrator)).

### One Long-Running Command at a Time (MANDATORY)

- **P1.** <a id="one-long-running-command"></a>A role never starts a long-running command while another long-running command it started is still running: it waits for the first command's completion notification (see [Finishing background work before handing back](#background-command-wait)) before starting the next. "Long-running" means every command in [Never Truncate Test/Commit Commands](#never-truncate-testcommit-commands-mandatory) (`pre-commit`/`pre-commit-check`, `npm test`, `npm ci`, `npm install`, `bun test`) plus any other build, test or lint run started with `run_in_background` (for example `bats test/`), plus every job started through a [build-dotnet MCP tool](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory), which a role waits for with `job_result` as that section describes, plus every git MCP call that runs the repository's hooks (`mcp__git__commit`, `mcp__git__amend_message`, `mcp__git__push`, `mcp__git__rebase_on_main`, `mcp__git__rebase_continue`), which returns only once they finish. [CI Monitor](agent-roles.instructions.md#ci-monitor)'s `mcp__cfwf__pr_checks_wait` call is not a long-running command for this rule, because it only reads check status from GitHub and uses almost no memory. This is because each of these commands can use most of a small host's memory, and two at once can get the whole session OOM-killed, losing every in-flight task.
- **P2.** The rule applies across the whole session, not only within one role: the Orchestrator never has two roles running long-running commands at the same time, and never starts its own long-running command while a role it launched is running one.
- **P3.** A role that must run several checks (for example `pre-commit-check` and then `bats test/`) runs them one after another, never in parallel, each waiting for the previous one's completion notification.
- **P4.** These rules cover _how_ to run `pre-commit-check`, not _when_: see [When to Run pre-commit-check](git.instructions.md#when-to-run-pre-commit-check-mandatory). Running two unbounded commands (build, test suite, `pre-commit-check`, commit) at the same time is never allowed; run them one after another.

### Rules for waiting

- **P1.** **Prefer foreground for quick, bounded commands** (a single `grep`, `ls`, and similar; git always goes through the git MCP tools, per [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory), and a commit through `mcp__git__commit`, which is never backgrounded). **Always background project build/test/hook tooling instead** (`pre-commit`/`pre-commit-check`, `npm test`, `npm ci`, `npm install`, `bun test`), regardless of how fast a specific run is expected to be; see [Never Truncate Test/Commit Commands](#never-truncate-testcommit-commands-mandatory) below for why and how, and run only one at a time ([One Long-Running Command at a Time](#one-long-running-command)). Use `run_in_background: true` for any other command that genuinely takes many minutes (e.g. a full integration-test run) and you have independent work to do while waiting.

- **P2.** <a id="poll-loop-deadline"></a>**Time-box every background command to 30 minutes.** Nothing in the harness bounds how long a command runs, so the main session enforces the deadline: when it starts a long command itself, or launches a role that will, it schedules a wake-up (`ScheduleWakeup`) for 30 minutes later. `ScheduleWakeup` is not available inside sub-agents, so a sub-agent never enforces the deadline itself. If the command, or the role, has not finished when the wake-up fires, the main session reports the overrun:

  - In an interactive session, tell the human which command is still running and for how long.
  - In an unattended run, post the same as a comment on the work item, without the `Blocked` label, because the work is still in progress rather than waiting on a human:

    ```text
    mcp__cfwf__comment_add  repo: <owner/repo>  issue: <number>
      body: Still running after 30 minutes: <what>; stopping it at the deadline.
    ```

    Use `pr` `<number>` instead of `issue` if the work item is a PR. For a git MCP call, end the body with `; waiting for the call to return.` instead, because it is not stopped.

  Then the main session stops an overrunning background shell command with `TaskStop`, never the role that started it. The role wakes with the command's non-zero exit code and reports that the command was stopped at the deadline, so the failure is handled like any other. An in-flight git MCP call cannot be stopped with `TaskStop`, so the role making it is not stopped mid-call: the overrun is reported when the wake-up fires (or, when the main session made the call itself, as soon as the call returns, because it cannot act on its wake-up before then), and the call's own result, `timedOut` or otherwise, is judged when it returns.

  [CI Monitor](agent-roles.instructions.md#ci-monitor)'s `mcp__cfwf__pr_checks_wait` call needs no such wake-up and is never stopped, because it ends at its own `timeoutMinutes` limit and only reads, as [Waiting for a PR's Checks](github-cli.instructions.md#waiting-for-pr-checks) describes.

## Never Truncate Test/Commit Commands (MANDATORY)

This is a distinct concern from the waiting deadline above: that governs when you report while waiting for something _else_ to finish; this governs the timeout on the command _actually doing the work_ (a call rejected outright for missing `run_in_background: true` never ran; see [claude-hooks.instructions.md](claude-hooks.instructions.md) for that case, not here).

`pre-commit`/`pre-commit-check`, `npm test`, `npm ci`, `npm install`, and `bun test` have no bounded, predictable duration: `pre-commit` (and `pre-commit-check`, this template's wrapper that runs it against the existing checked-out repo) can run a heavy hook chain (`dotnet buildcheck` across every project, a .NET build through a large analyzer stack, `trivy`, `hadolint`), and test runs scale with what changed. There is no timeout value that is both practical and safe to pick for any of these commands, so do not try to pick one. A commit runs the same hooks through `mcp__git__commit`, which is a single call that returns only once they finish, so it needs no backgrounding. The call takes no timeout parameter, and the server's own commit timeout can be as long as 3 hours, so the [30-minute deadline](#poll-loop-deadline) still applies: the main session's wake-up covers the role making the call, and at 30 minutes the main session reports the overrun as that rule describes and decides what happens next. A result with `timedOut` true means git was stopped and nothing was committed: report it with its `elapsedSeconds` and output file, never retry it blindly, and let the main session decide what happens next.

- **Run only one of these commands at a time**; see [One Long-Running Command at a Time](#one-long-running-command).
- **Always run these commands via `run_in_background`; never in the foreground, regardless of how fast the specific run is expected to be.** This is unconditional, not a per-invocation judgement call.
- **Never wrap any of these in a shell `timeout` command as a substitute or a belt-and-braces addition** (e.g. `timeout 590 npm test ...`), whether or not `run_in_background: true` is also set. `timeout` is on `reject-obfuscated-commands`' categorical blocklist (see [claude-hooks.instructions.md](claude-hooks.instructions.md#reference-installed-hook-set)) and is rejected outright, independently of the backgrounding rule above; plain `run_in_background: true` on the unwrapped command is already unbounded and needs no additional wrapper. A missing `run_in_background` and a banned `timeout` wrapper are denied by different hooks and are unrelated; read which hook actually fired rather than assuming a single general conflict.
- Wait for the harness's completion notification and judge the command only by the exit code it reports, as [Background Tasks and Monitor Tool](#background-tasks-and-monitor-tool-mandatory) requires, subject to the same [30-minute deadline](#poll-loop-deadline). Backgrounding these commands is not exempt from that deadline; it replaces a short, unsafe foreground cutoff with one deadline that the main session enforces.
- **A long stretch with no new output is normal and is not a hang.** Do not interpret silence as a failure and manually cancel or kill the command on that basis. Never stop waiting for the completion notification; only the main session stops a command, and only at the [30-minute deadline](#poll-loop-deadline).
- A foreground command that reaches the tool's timeout is moved to the background, not killed. Wait for its completion notification as for any other background command.
- A killed run does not just fail; it skips the target process's own cleanup (a bash `EXIT` trap, .NET's `IDisposable` teardown, etc.), leaving orphaned temp directories, lock files, or half-applied state behind. Orphaned temp directories under a shared path can break other tools that walk the same path.
- In a .NET repository, build and test through the [build-dotnet MCP tools](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory); the raw `dotnet build` and `dotnet test` commands are denied in the agent container. An MCP job is not a shell command: it is not started with `run_in_background` and not waited for with [`cfwf-task-wait`](#cfwf-task-wait); wait for it with `job_result`, never by polling `job_status`, as that section describes.
- Other `dotnet` commands that stay available (`dotnet pack`, `dotnet publish`, `dotnet changelog` when it runs as the [changelog MCP tools' fallback](changelog.instructions.md#changelog-mcp-tools), etc.) are not covered by this section; they may run in the foreground, but **always with an explicit maximum timeout set on the tool call**, never the tool's built-in default (e.g. Claude Code's Bash tool defaults to 2 minutes when no `timeout` is given; use the maximum available, e.g. 600000ms/10 minutes, explicitly). If even that maximum is not enough, use `run_in_background` and wait for the completion notification instead of accepting a truncated run.

### Sandbox-Caused False Timeouts in Benchmark/Perf Tests (MANDATORY)

If a build or test run (a build-dotnet MCP job, or a raw test command in another language) that includes a benchmark or performance-test project fails with a timeout-shaped error (e.g. "configured timeout ... reached", "command took longer than the timeout", "Failed to set up high priority (Permission denied)"), do not conclude this is a genuine pre-existing/environmental limitation in the codebase before ruling out your own execution sandbox as the cause:

- **P1.** Re-run the identical command with sandboxing disabled if your tool supports it (e.g. a `dangerouslyDisableSandbox`-style flag); a build-dotnet MCP job runs in the server's own process, so for one, go straight to P4.
- **P2.** Reproducing the same failure on a clean `main`/base branch does **not** rule out the sandbox; if you're still running inside the same sandboxed shell, that reproduction is confounded and proves nothing about the codebase itself.
- **P3.** If the failure disappears or measurably improves with sandboxing disabled, the sandbox was throttling CPU/resources; report this plainly; do not describe the benchmark suite as broken or flaky.
- **P4.** If still uncertain after disabling sandboxing, say so explicitly and ask the user to run the identical command in their own terminal before asserting any diagnosis; never present a sandbox artifact as a confirmed pre-existing bug.

## Multi-Agent Implementation and Review Pattern

### Model Selection

| Use full model | Use lesser model |
| --- | --- |
| Orchestrator, Code Writer, Code Reviewer, Code Reviewer: Reuse, Code Reviewer: Quality, Code Reviewer: Efficiency, Code Reviewer: Correctness, Code Reviewer: Security, Code Reviewer: Compliance, Repo Auditor, Code Fixer, Coding Researcher, CI Debugger, Dependency Updater | Code Tester, Committer, Changelog, Rebase Agent, PR Submitter, CI Monitor |

Roles that make open-ended judgement calls about code or findings use the full model, because a weaker judgement there produces wrong code or missed findings; mechanical roles use the lesser model, because they follow a fixed, fully specified procedure, including fixed decision rules such as CI Monitor's, make no such judgement calls, and hand any failure on rather than diagnosing it (see [Failure Handling: No Self-Repair](#failure-handling-no-self-repair)).

### Failure Handling: No Self-Repair

Mechanical agents must not interpret or fix failures. When a check fails: capture the full output, stop immediately, and return failure details verbatim to the calling agent.

### Routing Rules

Standard loop pattern: Code Writer/Fixer loops ≤5 with Code Tester; Code Reviewer loops ≤5 re-running both each round. Code Writer, Code Fixer, Code Reviewer, and CI Debugger may invoke Coding Researcher on demand at any point when the knowledge to implement or fix is lacking; this does not count toward the standard loop limits, but each calling role may invoke Coding Researcher at most 3 times per work item. Before invoking, the calling role checks the work item's issue/PR for an existing `### Coding Researcher` comment answering the same question and reuses it if found; reused findings do not count toward the cap. After Coding Researcher returns, the calling role records the question and outcome as a `### Coding Researcher` comment on the issue/PR so it can be reused. On reaching the cap, or if Coding Researcher returns **Not possible**, the calling role stops and escalates to Orchestrator rather than continuing the loop or guessing.

Every sequence below starts with the [Pre-Work Baseline Check](git.instructions.md#pre-work-baseline-check-mandatory-before-starting-any-work); it is an implicit first step of every sequence, not merely a standalone rule, and must actually run before the first agent in the row is invoked, but only where [When to Run pre-commit-check](git.instructions.md#when-to-run-pre-commit-check-mandatory) calls for it: a fresh branch, or a rebase. The "Rebase requested" row is the one exception: a branch is brought up to date before the baseline runs, so its Post-Rebase Check (`pre-commit-check`) is the baseline and is not run a second time, per [Pre-Work Baseline Check](git.instructions.md#pre-work-baseline-check-mandatory-before-starting-any-work).

| Work type | Agent sequence |
| --- | --- |
| New feature / bug fix / refactor | Pre-Work Baseline Check → Changelog (placeholder) → Committer → PR Submitter → Code Writer → Code Tester → Committer → Code Reviewer → Changelog (correction) → Committer → PR Submitter → CI Monitor |
| `CHANGES_REQUESTED` on existing PR, verbal/chat request for changes on an open PR, or a pre-existing bug the human has chosen to bring into an open PR's scope | Pre-Work Baseline Check → Code Fixer (respond to every comment, one comment or construct per task) → Code Tester → Committer → Code Reviewer → Changelog (correction) → Committer → PR Submitter → CI Monitor |
| Coverage-only task | Pre-Work Baseline Check → Changelog (placeholder) → Committer → PR Submitter → Code Writer (tests only) → Code Tester → Committer → Code Reviewer → Changelog (correction) → Committer → PR Submitter → CI Monitor |
| Documentation-only | Pre-Work Baseline Check → Changelog (placeholder) → Committer → PR Submitter → Code Writer (docs only) → Changelog (correction) → Committer → PR Submitter → CI Monitor |
| Rebase requested | Rebase Agent (a conflict it hands back goes through the [rebase conflict route](#rebase-conflict-route)) → Post-Rebase Check (`pre-commit-check`, with each reported issue fixed through the [review-fix route](#review-fix-route) until it is clean, per [After Every Rebase](git-rebasing.instructions.md#after-every-rebase-mandatory)) → Committer → PR Submitter → CI Monitor |
| CI failure (unknown cause) | Pre-Work Baseline Check → CI Debugger → CI Monitor |
| Dependabot / dependency update | Pre-Work Baseline Check → Dependency Updater |

<a id="review-fix-route"></a>An [AI Review Loop](agent-roles.instructions.md#pr-workflow-ai-review-loop) fix runs the `CHANGES_REQUESTED` row from Code Fixer (or Code Writer, when the step names it) onwards: Code Fixer (or Code Writer) → Code Tester → Changelog (correction) → Committer → PR Submitter → CI Monitor. It drops the Pre-Work Baseline Check, because that check already ran when work on the PR began, the Committer before Code Reviewer, because the single Committer after Changelog (correction) commits the change, and Code Reviewer, because the loop's next phase or round reviews the change anyway. No new row, role or Model Selection entry is needed, because every step is an existing role doing its usual job.

<a id="rebase-conflict-route"></a>A rebase conflict that the [Rebase Agent](agent-roles.instructions.md#rebase-agent) hands back (anything other than CHANGELOG and version conflicts) is resolved, not left for a human, because a PR that needs a human only to resolve an ordinary conflict cannot recover on its own. The Orchestrator takes the PR back with `mcp__cfwf__pr_take_back` as [Code Fixer](agent-roles.instructions.md#code-fixer) does, so auto-merge is off while the head changes. It then routes the unmerged files to Code Fixer with both sides' intent: the commit being replayed (`REBASE_HEAD`, with `mcp__git__show_commit`) and what `main` changed in each file (`mcp__git__log` on `origin/main` for that path, then `mcp__git__show_commit`). Then it invokes the Rebase Agent again to stage them and continue, and repeats for each later stop until the rebase completes. The Post-Rebase Check then runs as usual (build, tests, `pre-commit-check`, each fix through the [review-fix route](#review-fix-route)). Because conflicts were resolved, the [carry-forward](agent-roles.instructions.md#rebase-carry-forward-review) never applies: the [AI Review Loop](agent-roles.instructions.md#pr-workflow-ai-review-loop) runs again from Phase A. Stop only when Code Fixer reports a genuinely ambiguous conflict, where both sides change behaviour in incompatible ways and neither the issue nor the PR says which should win. Then have the Rebase Agent abort the rebase (`mcp__git__rebase_abort`), and post the conflicting hunks with `mcp__cfwf__pr_block` (`mcp__cfwf__issue_block` when there is no PR), naming each file and why it is ambiguous.

<a id="one-change-at-a-time"></a>**One change at a time (MANDATORY).** A Code Writer or Code Fixer task carries exactly one change: one finding, one construct, or one approved request. That change goes through Code Tester, then Committer (with Changelog (correction) before it where the route places one), before the next change is started, because a commit made from a tree holding several changes cannot be reviewed, reverted or traced back to its finding on its own.

- Never accumulate several changes in the working tree and split them into commits afterwards, whether by file or by hunk, because a split tree cannot be built or tested commit by commit and a file shared by two changes cannot be divided cleanly.
- In the routes above, Committer follows Code Tester before Code Reviewer runs, so the writer's or fixer's change is committed first; each fix Code Reviewer then makes goes through Code Tester and Committer before its next fix, and Changelog (correction) → Committer still runs once at the end.
- Committer refuses a working tree that holds more than one change and hands it back to the Orchestrator, which routes the changes again one at a time; it never splits such a tree itself.
- A change's [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) is its own commit, made immediately after that change's fix commit and before the next change starts. The one exception is Phase A's post-convergence sweeps in the [AI Review Loop](agent-roles.instructions.md#pr-workflow-ai-review-loop), which have no fix commit of their own; each is still its own change, committed before the next.
- Pushes may be batched: Committer may push once after a run of consecutive commits instead of after each one. The branch is always pushed before PR Submitter or CI Monitor runs and before the session ends, so no commit is left only in the container.

Rows starting with `Changelog (placeholder)` assume the work item takes a changelog entry at all. If it hits the skip condition in [changelog.instructions.md](changelog.instructions.md#when-to-skip) (template repo), the row runs unchanged; see [agent-roles.instructions.md](agent-roles.instructions.md#changelog) for what the Changelog agent commits instead.

The trailing `→ CI Monitor` step runs only in some run modes; see [CI Monitor](agent-roles.instructions.md#ci-monitor) for which. The Orchestrator states the run mode when it hands over, because CI Monitor runs as a sub-agent and cannot tell the mode itself. In the CI failure row it follows only a fix CI Debugger pushed or a check it re-ran, because an escalation goes to the Orchestrator and waiting on the unchanged failure would only hand it straight back to CI Debugger. When all required checks pass, CI Monitor returns control to the Orchestrator, which runs the [AI Review Loop](agent-roles.instructions.md#pr-workflow-ai-review-loop) if the PR has an [unreviewed commit](agent-roles.instructions.md#unreviewed-commit), that is, its head differs from the one named in the loop's latest accepted `### AI Review Loop: reviewed` comment from [Phase E](agent-roles.instructions.md#phase-e-reviewed-head), or there is no such comment; otherwise it does nothing more. This is because unreviewed change must not merge, and Phase E is what marks the PR ready again. When the hand-off came from inside the loop, the Orchestrator resumes or restarts it as [CI Monitor](agent-roles.instructions.md#ci-monitor) P2 describes. CI Monitor does not handle bot-authored dependency-update PRs, because [Dependency Updater](agent-roles.instructions.md#dependency-updater) owns their CI and merge decision.

For detailed agent role definitions, see [agent-roles.instructions.md](agent-roles.instructions.md).

## Work That Cannot Be Committed (MANDATORY)

When a session cannot save its work through a commit (a file-edit, commit or push tool is denied, or the environment will not outlive the session), the work must not be lost silently, because the next run would otherwise redo it from scratch or never learn it was attempted.

- **P1.** Keep your own uncommitted changes, as [Destructive Commands](git.instructions.md#destructive-commands-mandatory) requires; discard only changes you can see are wrong, never as stray churn.
- **P2.** Before the session ends, record the work in a single comment on the PR (or the issue if there is no PR yet), editing it if it already exists. Start it with the hidden marker `<!-- uncommitted-work -->`, then give the tool or action that was denied, the branch name, the base commit SHA and a precise description of the change (a `Construct:` line and file list, as for a [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory)) so it can be re-applied if the diff no longer applies. The base is where the local work diverged from the pushed branch (the merge base `mcp__git__compare` returns for `head` `HEAD` and `base` `origin/<branch>`, or `origin/main` when the branch was never pushed), so the diff includes local commits whose push was denied but never reverts someone else's pushed commits. Capture the diff of only the files you changed: stage them with `mcp__git__add` (listing deleted files too), then take `mcp__git__diff` with `base: ref`, `ref` `origin/<branch>` (or `origin/main` when the branch was never pushed) and `paths` set to your files for the unpushed commits, and `mcp__git__diff` with `base: staged` and the same `paths` for the rest, recording the two patches in that order. Your new files, staged changes and unpushed commits are then included but no other untracked file is. Describe a binary file in the description rather than the diff, because `mcp__git__apply` refuses binary patches, and never include a file holding secrets, because the comment may be public. Put the diff in a collapsed `<details>` block if the whole comment body then stays under 60,000 characters; otherwise the description alone is the record.
  - <a id="uncommitted-work-no-git-mcp"></a>When the git MCP server is not connected, the base SHA and patches cannot be captured, because [Git via the git MCP](git.instructions.md#git-mcp-not-connected) P2 forbids the `git` command line in its place. Skip the staging and diff steps and post a description-only record instead: the marker; the git MCP server not being connected as the action that was denied; the branch name, taken from the hand-over or the PR's head branch; what changed and why, file by file, in prose, reading each file with Read for context; and a line saying that the base SHA and patch are unavailable because the git MCP server is not connected. The secrets and 60,000-character limits above apply to the description too. The resuming run re-derives the change from that description.
- **P3.** <a id="uncommitted-work-apply"></a>A later run that finds this comment while reading the PR's or issue's comments acts on it only when both its author and its last editor (the GraphQL `editor` field, empty when never edited) are the agent's own bot login or a [trusted commenter](agent-roles.instructions.md#trusted-commenters), because anyone else could post or edit a marker to carry their own diff. If the PR (or, for a record on an issue, the issue) has since been merged or closed, it edits the comment to say so, removing the marker, and stops. Otherwise it switches to the recorded branch, choosing the tool by whether the branch exists rather than by whether it was pushed, because `mcp__git__create_branch` refuses a name that already exists locally or on `origin`, which a never-pushed branch still does in the same clone. It calls `mcp__git__fetch`, then `mcp__git__branches` (local branches) and `mcp__git__branches` with `remote: true` (`origin`'s branches). If either lists the branch, it uses `mcp__git__switch` with that `branch`, which creates a local branch tracking `origin`'s when only `origin` has it. Only when neither lists it does it use `mcp__git__create_branch` with `name` the branch and `start` the recorded base, or `origin/main` when the record has no base. Unless the working tree already holds the recorded change (the same clone), it applies the recorded patches in order with `mcp__git__apply`, checking each first with `check: true`, or re-applies the described change if a patch no longer applies (there is no three-way apply) or the record has no patch (a [description-only record](#uncommitted-work-no-git-mcp), or one over the size limit), re-deriving it against the files as they now stand. Either way it then hands the result to the role that would have committed it (the [review-fix route](#review-fix-route) when the Orchestrator is resuming), so it gets the normal build, test and commit steps. Only once that route has pushed does it replace the comment's whole body with `Applied in <sha>`, removing the marker so later runs do not find it again.

## Resuming Interrupted Work

- Check the status of existing issues and branches; skip merged branches.
- Check the PR or issue for an `<!-- uncommitted-work -->` comment and apply it as in [Work That Cannot Be Committed](#uncommitted-work-apply) P3.
- For unmerged branches, decide whether to continue or delete and recreate.
- Update the top-level issue with current status and next steps before resuming.
