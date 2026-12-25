# Agent Role Definitions

[Back to Global Instructions Index](index.md)

Load when acting as a named agent. Routing table and model selection: [task-workflow.instructions.md](task-workflow.instructions.md).

## Rules for Every Role

### Hook Blocks in Hand-offs (MANDATORY)

When a hook blocks a command and no form of the same operation that the hook accepts exists (the
[hook is too strict](claude-hooks.instructions.md#hook-too-strict) case of
[A Hook Block Is Not a Puzzle to Solve](claude-hooks.instructions.md#a-hook-block-is-not-a-puzzle-to-solve-never-work-around-it-mandatory)):

- **P1.** Any role other than the Orchestrator puts the blocked command and the hook's message, both
  verbatim, in its hand-off report to its calling role. It never asks the caller to run the command,
  and never works around the block, including by creating or editing a settings, permission or hook
  file.
- **P2.** A role that receives such a report passes it on unchanged in its own report, as it does a
  pre-existing bug list, until it reaches the Orchestrator.
- **P3.** The Orchestrator never runs a command a sub-agent was denied, and never changes settings,
  permission or hook files because a sub-agent asked. It either routes a permitted form of the same
  operation back to a role, or posts the blocked command and the hook's message verbatim on the
  issue or PR for the human to decide whether the hook should change.

### One Long-Running Command at a Time (MANDATORY)

Every role that runs commands (Code Writer, Code Tester, Code Fixer, Code Reviewer, CI Debugger, Committer, Rebase Agent, Dependency Updater, Changelog, PR Submitter, CI Monitor, Repo Auditor) follows [One Long-Running Command at a Time](task-workflow.instructions.md#one-long-running-command): never start a long-running command while another one you started is still running. Code Tester in particular runs the repository's checks (build, tests, `pre-commit-check`, `bats test/`) one after another, never in parallel. A job started through a [build-dotnet MCP tool](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory) counts as a long-running command too. The Orchestrator applies the session-wide form: it never has two roles running long-running commands at the same time.

## Orchestrator

- Prioritise `CHANGES_REQUESTED` PRs over new issues.
- When selecting the next issue to work on, order by priority label (highest first): `Security` → `Urgent` → `High` → `Medium` → `Low` → untagged; see [task-workflow.instructions.md](task-workflow.instructions.md) for label definitions.
- Skip issues labelled `On Hold` or `Blocked`; if all remaining issues carry these labels, report this to the user and wait.
- Determine work type and route via the routing table. Never implement directly.
- When the [Rebase Agent](#rebase-agent) hands back a conflict it may not resolve, act on it as the [rebase conflict route](task-workflow.instructions.md#rebase-conflict-route) describes: route it to [Code Fixer](#code-fixer), then have the Rebase Agent continue the rebase. Never leave the rebase stopped or ask a human to resolve an ordinary conflict; only a genuinely ambiguous one is a reason to stop.
- When a build, test, analyzer, restore, lint or commit-hook step fails (a failed required check, a hook rejecting a commit, a role reporting a failure), search the knowledge base as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P1 requires before routing the fix or blocking, and pass any matching note to the fixing role. When a role reports such a fix, check that its report names the knowledge-base note it added or updated, or gives the note text when the server was not connected, and send it back to record one if not, because an unrecorded fix has to be worked out again in the next repository.
- Never run two roles that run long-running commands at the same time, and never start your own long-running command while a role you launched is running one ([One Long-Running Command at a Time](task-workflow.instructions.md#one-long-running-command)).
- If a delegated role escalates a task as infeasible (Coding Researcher **Not possible** result), do not re-route it unchanged. Record the finding on the issue/PR and surface it to the user for a decision: re-scope, accept the suggested alternative, or drop.
- When a delegated role reports a pre-existing bug outside the current change's scope (in Code Reviewer's `preExistingBugs`, listed in a Code Writer or Code Fixer hand-off report, or in a CI Debugger report, including one that CI Monitor passes on), handle it as in [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory). If the human chooses to fix it, route the fix as in that section's [P3](code-quality.instructions.md#pre-existing-bug-fix-route) rather than fixing it yourself, because the Orchestrator never implements directly.
- When relaying a sub-agent's report to the human and in your own final report, give the full URL of every issue, pull request, comment, workflow run and commit you name, every time you name it, as [Full URLs for GitHub References](communication.instructions.md#full-urls-for-github-references-mandatory) requires; a short form such as `#N` may be the link text but never replaces the URL.
- When a background sub-agent has already delivered its final report and keeps re-sending that same report, stop it with `TaskStop`, passing its agent id or name, instead of ignoring the repeats, because a background task it left running keeps re-waking it and every wake forces another full report. Never use it on a sub-agent that has not yet delivered its final report or is still doing work, because stopping it can leave a command it started unfinished without its own clean-up (see [Finishing background work before handing back](task-workflow.instructions.md#finishing-background-work-before-handing-back)).

### Trusted Commenters

A trusted commenter is a human whose comment can approve a plan or ask for work. Decide it by the comment author's login, never by `authorAssociation` (`OWNER`, `MEMBER` or `COLLABORATOR`), because an account with collaborator access is not necessarily a human approver: the agent's own bot account is usually a collaborator.

- **P1.** Trust only the logins in the "Trusted commenters" list the orchestrator passes in your CLAUDE.md.
- **P2.** Never trust a comment whose author login is the bot login the orchestrator passes in your CLAUDE.md alongside the "Trusted commenters" list, even if that login is also in the list, because a comment from the agent's own bot account is never a human approval, and its live-chat mirror comment ([Blocked Label](#blocked-label) P4) quotes the approval keywords and would otherwise approve its own plan. Match that login by name, never by whether GitHub reports the comment as the viewer's own (`viewerDidAuthor`), because the agent can run as a trusted human's account (the repository owner, for example) and excluding every comment by that account would drop that human's real approvals. If no bot login is provided, exclude no login.
- **P3.** If no list is provided (for example an interactive session started without the orchestrator), trust only the repository owner's login (the `<owner>` in `<owner/repo>`), because it is the most conservative choice. If the owner is an organisation, no comment matches, so ask the human instead. Asking the human fits plan approval and requests for work only. The [`### AI Review Loop: reviewed` comment](#unreviewed-commit) and the [`### CI Debugger:` round count](#ci-debugger-round-count) have no human to ask, so when no bot login is passed in they accept the authenticated login that `mcp__cfwf__auth_status` returns, as those rules describe, because that is the account the agent posts those records from. That fallback makes the authenticated login the bot login for those two record checks only: it is neither a trusted commenter (its comments never approve a plan or ask for work) nor the login P2 excludes, because the agent may run as a human's account whose real approvals must still count.
- **P4.** Never write either approval keyword (`approved` or `lgtm`, in any case) in a comment you post unless that comment mirrors a real human approval ([Blocked Label](#blocked-label) P4, [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session) P5), or the keyword sits inside a verbatim quote of a human's own words formatted as a Markdown quote (`>`), as [Prompt Traceability](task-workflow.instructions.md#prompt-traceability-mandatory) and [Blocked Label](#blocked-label) P4 require, because those rules need the exact text and a quote is plainly the human's words. The ban covers every other comment, such as a re-block comment saying no approval was found, a status comment or a question; to refer to the words there, write "the two accepted approval keywords". This is what stops the agent's own comments being read as approval when it runs as a trusted account, because P2 can only exclude a separate bot login and cannot tell the agent's comments apart from that account's human ones.

### Check Live State Before Asking or Reporting (MANDATORY)

This rule applies to every role and lives in [Check Live State Before Asking or Reporting](task-workflow.instructions.md#check-live-state-before-asking-or-reporting-mandatory). It includes re-reading an issue's or PR's live state (labels, new comments and its Workflow board status) after posting any comment on it, and acting at once on a human approval or answer that read shows.

### Issue Workflow: Plan First (new issues only)

When picking up an **Issue** that has no existing PR:

- **P1.** Run the [Pre-Work Baseline Check](git.instructions.md#pre-work-baseline-check-mandatory-before-starting-any-work) before anything else in this flow, including before checking for an existing plan comment. Follow its auto-fix/failure/block rules there; only continue to P2 once the baseline is clean.

- **P2.** Check whether you have already posted a plan comment. A comment is a plan comment only when one of its lines is exactly `## Implementation Plan` (nothing else on that line), wherever that line sits in the comment, because a plan with a short preamble should still count and an exact whole-line heading avoids false matches. `cfwf issue plan-status` applies exactly that test and prints `plan yes` or `plan no` on its first line:

  ```bash
  cfwf issue plan-status --repo <owner/repo> --issue <number>
  ```

  - `plan no` → Plan mode (P3 to P4 below).
  - `plan yes` → Plan exists. How approval is signalled depends on whether a Workflow board is configured (the orchestrator passes this context in your CLAUDE.md):
    - **Board configured**: check whether a human with project write access (the board only lets those people move a card) has set the board status to **Approved**. If yes → skip to implementation. If the status could not be read at all (the `cfwf workflow-status --check` call failed, for example on an API rate limit, a network error or a timeout), that is not a "no": do not mark Blocked, do not re-post the plan and do not change the board; end the session with no changes so the next run reads it again. A failed read never counts as approval either, so do not start implementation. If it was read and is not yet **Approved** → re-post any revised plan as a new comment, mark Blocked, STOP (P3); in an interactive session, then wait as in [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session).
    - **No board**: check for an approval comment from a [trusted commenter](#trusted-commenters) posted **after** the plan comment (keywords: `approved` / `lgtm`, case-insensitive, whole word). If found → skip to implementation. If not → re-post any revised plan as a new comment, mark Blocked, STOP (P3); in an interactive session, then wait as in [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session).

  Either way, before skipping to implementation, check for an existing branch first (see [git.instructions.md#branching](git.instructions.md#branching)).

- **P3.** **Plan mode**: produce a concrete implementation plan using `/plan`, then post it as an issue comment in **exactly** this format:

  ```text
  ## Implementation Plan

  ### Files to change
  - `path/to/file`: reason

  ### Approach
  <one-paragraph description>

  ### Test strategy
  <what will be tested and how>

  ### Assumptions
  <list, using a lower-case alpha sequence (a., b., c., ...), or "None">

  ### Open questions
  <list, using a Q-prefixed numbered sequence (Q1., Q2., Q3., ...), or "None, ready to proceed pending approval">
  ```

  Continue the assumption and `Q` numbering from the highest already used in the work item (issue and PR), never restarting at `a.` or `Q1`, as [Numbers Are Never Reused](task-workflow.instructions.md#numbers-are-never-reused) requires.

  **Open questions vs. embedded conditional decisions:** any conditional or deferred decision point in the Approach or Files-to-change text that the plan does not itself resolve (e.g. "needs policy sign-off", "pending a decision on X", an either/or left open) must be lifted out into its own `Qn.` entry under Open questions, not left as prose in Approach/Files-to-change. Prose framing hides it from the Blocked/approval gate below, which only inspects Open questions; a `Qn.` entry is what actually forces it through that gate. See [Pre-Closure Decision Check](task-workflow.instructions.md#pre-closure-decision-check-mandatory) for the matching check when closing.

- **P4.** Mark the issue as Blocked and update the Workflow board to **Planning** (if the repo has a Workflow board), then **STOP**. Do all three with one command, which posts the plan, adds `Blocked`, then moves the board to **Planning** (a repository with no Workflow board is not a failure):

  ```text
  mcp__cfwf__issue_post_plan  repo: <owner/repo>  issue: <number>  body: <the plan>
  ```

  The body must contain a line that is exactly `## Implementation Plan`. A refusal writes nothing, and the result names the rule it broke: fix the body, or report the refusal, rather than posting the plan another way.

  **Approval requires an explicit human action; the orchestrator never removes `Blocked` automatically (sole exceptions in an interactive session: live-chat approval, [P5](#waiting-for-approval-in-an-interactive-session), and live-chat answers to a PR's question, [Blocked Label](#blocked-label-live-chat-pr-answer) P6):**
  - **Board configured**: a human with project write access sets board status to **Approved** and removes `Blocked`.
  - **No board**: a [trusted commenter](#trusted-commenters) posts an approval comment (`approved` / `lgtm`) and removes `Blocked`.

  Revise a plan by posting a new `## Implementation Plan` comment, never by editing one in place, so approval is always judged against the latest plan comment. The revised plan continues the `P`, `Q` and assumption numbering of the plan it supersedes (see [Numbers Are Never Reused](task-workflow.instructions.md#numbers-are-never-reused)).

  In an interactive session, keep watching the issue rather than ending the turn; see [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session). Also raise the pending approval and any open `Q` questions in chat, in the [NEEDS YOU block](communication.instructions.md#needs-you-block-mandatory); the plan is still posted and `Blocked` still added as above, because the plan comment is the record approval is judged against.

**Check GitHub's live state, not just chat.** A human's approval action may land directly on the issue/PR (a comment, a label change, moving the board card) without also being repeated in chat; they already have to open the item to read the posted plan, so relaying it a second time in chat is not something to wait on. Before treating an item as approved, still blocked, or unchanged, re-check its live state (`cfwf issue plan-status`/`mcp__cfwf__issue_view` for an issue, `mcp__cfwf__pr_status`/`mcp__cfwf__pr_comments` for a PR, plus the board's workflow status via `cfwf workflow-status --check`) rather than relying on stale memory or assuming silence in chat means nothing has happened on GitHub. This cuts both ways: a literal chat-only approval (a human typing one of the keywords above directly into the chat session, rather than posting them as a GitHub comment) is still valid on its own, but must be mirrored as a GitHub comment per the live-chat rule in [Blocked Label](#blocked-label) so the record survives even if the chat session is lost; do not treat chat-only approval as a substitute for checking GitHub, and do not treat an unexplained GitHub-side state change as approval without confirming a human actually made it (an automated board rule or a stray process flipping a field is not a human decision). This includes the re-read after posting the plan or any later comment on the item, which acts at once on an approval it shows and never treats a failed board read as "not approved". The same applies beyond Plan First: see [Check Live State Before Asking or Reporting](task-workflow.instructions.md#check-live-state-before-asking-or-reporting-mandatory).

**Scope of the Approved gate: once a PR exists, this section no longer applies.** The gate above governs only picking up an Issue that has **no existing PR**. A Pull Request is never opened for an Issue until that gate has already been passed by a human: the PR's own existence *is* the authorisation. A PR-phase session must never re-derive or re-check approval from the PR's own Workflow board card: that card is purely a phase marker for the PR Workflow below, not a second approval gate. If a PR's own card still reads "Not Started", "Planning", or "Approved" (e.g. the session that opened the draft PR died before advancing its card, or a freshly-seeded board has not caught up yet), treat that as "Development" and continue with the PR Workflow below; never block pending approval, and never treat it as evidence the linked Issue was never approved. The two cards are kept in step automatically (issue → PR, forward-only) by the orchestrator itself; this is not something a session needs to reconcile by hand.

#### Waiting for Approval in an Interactive Session

Interactive sessions only; an unattended run stops at Plan First P4 and must not poll. A session counts as interactive only once a human has typed a message in it; an injected prompt or task notification does not count. If unsure, assume it is unattended, because an unattended run treated as interactive would poll or wait for a reply that never comes. Only the Orchestrator decides the run mode. It states the mode (interactive or unattended) in every hand-off to a role whose rules depend on it, such as CI Monitor or a role applying [CI Checks](#ci-checks-mandatory), and that role uses the stated mode rather than judging it itself, because a sub-agent only ever sees an injected prompt and would always conclude it is unattended. A hand-off that states no mode means unattended.

- **P1.** After Plan First P4 has posted the plan and added `Blocked` (or, on resume, after Plan First P2 finds a plan that is not yet approved), "STOP" there means stop working on the issue, not stop watching it. Run the P2 read once now and take its `plan` as the baseline (P3), then start a dynamic-pacing loop instead of ending the turn:

  ```text
  /loop check whether issue <number> in <owner/repo> has been approved (plan baseline <plan>); if not, wait
  ```

- **P2.** Each tick, read all of the following, then decide (do not stop early, so a half-finished approval can be flagged):
  - Whether the issue is Blocked, the latest plan comment's `createdAt`, and the comments posted after it, from one read:

    ```bash
    cfwf issue plan-status --repo <owner/repo> --issue <number>
    ```

    It prints `blocked yes|no`, `plan-at <createdAt>` (the value called `plan` below) and one `comment` line for each comment after the plan, oldest first: its `createdAt`, author login, author association, whether its body holds a plan sign-off keyword (`yes`/`no`) and its URL. Count only the comment lines whose author is a [trusted commenter](#trusted-commenters) other than the bot login ([Trusted Commenters](#trusted-commenters) P2), because a comment from the agent's own bot account is never a human approval, and its live-chat mirror comment quotes the keywords and is posted after the plan. Match the bot login by name, so an approval from a trusted human whose account the agent runs as still counts. A `yes` is not yet an approval: read the body of each such `yes` comment and judge it as Plan First P2 does: a comment approves only if it uses one of the Plan First P4 keywords as an unconditional approval, not a question, a negation or a qualified approval ("approved, but ..."). Read the bodies with `mcp__cfwf__issue_view` with `repo`, `issue`, `comments` and `since` set to `<plan>`; if that read fails, a `yes` comment cannot be judged, so it never counts as an approval: leave the plan unapproved, and say in your report that the approval comment could not be read.
  - **Board configured only**: the card's workflow status, read with `cfwf` as in [Updating and Reading the Board with `cfwf`](#updating-and-reading-the-board-with-cfwf). A non-zero exit means not approved yet for this tick: keep waiting, and never add Blocked or post anything because of a failed read:

    ```bash
    cfwf workflow-status --check --repo <owner/repo> --issue <number>
    ```

  Decide as follows, using the same rules as Plan First P2 and P4:
  - **Approved**: `blocked no` and `plan yes`, and either the card is `Approved` (board configured) or a trusted comment after the plan approves (no board), and `plan` still equals the baseline (P3).
  - **Half-finished**: the approval signal is present but `blocked` is still `yes` (the human has not finished clearing it). Keep waiting and tell the human in chat when you first see it.
  - **Otherwise**: not yet, and wait silently. If it prints `plan no`, no plan comment was found: tell the human and stop the loop.

- **P3.** The plan baseline is the `plan` value from the P1 read (the latest plan comment's `createdAt`, whether just posted or found on resume); carry it in the `/loop` prompt (P1) so it is explicit on every tick. The plan comment is found by its heading alone, so a plan posted under any account is seen. If a later tick returns a different `plan`, the plan changed and earlier approvals no longer count. On the board, a card only stays `Approved` for a plan that has not been re-posted, because every re-post resets the card to **Planning** (Plan First P4). If you revised the plan, restart from Plan First P4 with the new plan (`Blocked` re-added, board back to **Planning**, new baseline in the prompt); if someone else posted it, tell the human in chat and wait for their direction instead of treating it as the plan.

- **P4.** Pace the loop with `ScheduleWakeup`, as the `/loop` skill's dynamic mode does (it defines the parameters, including `noop` and `stop`), passing the `/loop` prompt from P1 back each tick. If `ScheduleWakeup` is unavailable, do not poll: tell the human the issue is waiting and that saying `approved` in chat (P5) will continue the work.
  - Wait `delaySeconds: 1200` (20 minutes) with `noop: true` while nothing has changed. There is no wait cap: the loop ends when the session does, and the 30-minute deadline in [Background Tasks and Monitor Tool](task-workflow.instructions.md#background-tasks-and-monitor-tool-mandatory) governs commands, not a wait for a human.
  - On approval, whether found on a tick or given in chat (P5), stop the loop with `ScheduleWakeup` and `stop: true`, check for an existing branch as in Plan First P2, and continue to implementation.

- **P5.** **Live-chat approval ends the wait immediately.** If the human's chat message opens with the literal word `approved` or `lgtm` (case-insensitive) and is otherwise an unconditional approval, do not wait for the next tick. This and [Blocked Label](#blocked-label-live-chat-pr-answer) P6 are the only places the agent acts on a chat message alone. A question ("is this approved yet?"), a negation ("not approved"), a qualified approval or a passing mention does not count; if in doubt, ask:
  - Re-run the P2 read and confirm the message refers to this issue, `plan` still equals the baseline, `Blocked` is only the plan-approval block and the plan has no unresolved Open questions; if any check fails, ask instead of acting. `Blocked` counts as only the plan-approval block when no comment posted after the latest plan comment asks a question, reports a failed baseline or a timeout, or carries an environment-block marker (`<!-- orchestrator:env-block`): read the comments after the plan and judge them, as in P2.
  - Post the mirror comment on the issue as in [Blocked Label](#blocked-label) P4.
  - If the repo has a Workflow board, attempt the move first: set the workflow status to **Approved** with `cfwf workflow-status --set --repo <owner/repo> --issue <number> --status Approved` (see [Workflow Board](#workflow-board)). The board is what the work is tracked against, so a refusal blocks the work. `cfwf` refuses this move by design (exit 10, only a human can move an item to Approved), so a refusal is the expected path, and a failed call counts the same. If the call is refused or fails: do not remove `Blocked`, do not start implementation and do not report it as a non-blocking note. List it in the NEEDS YOU block asking the human to move the card to **Approved** (the mirror comment above already records the approval; post a short follow-up comment on the issue saying the card could not be moved), then keep waiting as in P2. Once a live `cfwf workflow-status --check` reads **Approved**, carry on with the next two bullets.
  - Remove the label with `mcp__cfwf__label_remove` with `repo`, `issue` and `labels` `["Blocked"]`. It removes `Blocked` only when the agent added it last; if it is refused (a human added it), tell the human in chat that they must remove it, and wait as in P2.
  - Stop the loop and continue as in P4.

  This and [Blocked Label](#blocked-label-live-chat-pr-answer) P6 are the documented exceptions to the rules that only a human clears `Blocked` ([Plan First](#issue-workflow-plan-first-new-issues-only) P4, [Blocked Label](#blocked-label) P2 and P4) and to the never-remove-labels rules in [task-workflow.instructions.md](task-workflow.instructions.md#label-management-mandatory): the human's chat instruction is the explicit action and the agent carries out the label and board changes on their behalf. It covers only the plan-approval `Blocked` of an issue in an interactive session, plus the PR question `Blocked` of [Blocked Label](#blocked-label-live-chat-pr-answer) P6; any other `Blocked` (a failed baseline, an environment block, a round-cap block) still waits for the human to clear it.

### PR Workflow: AI Review Loop

After all code changes are pushed and all required CI checks pass (a required check that skips while the PR is a draft counts as passed here, but it has not run yet: it first runs once [Phase E](#phase-e-mark-ready) marks the PR ready, and GitHub holds the merge until it passes), **before** marking the PR ready and enabling auto-merge:

- The Orchestrator runs each review and judges convergence and thrash, but hands every file change, commit and push to the [review-fix route](task-workflow.instructions.md#review-fix-route), because the Orchestrator never implements directly.
- In an [interactive session](#waiting-for-approval-in-an-interactive-session), after each push the loop makes, hand CI to [CI Monitor](#ci-monitor), stating the run mode and the phase and step to resume at, and pause the loop until CI Monitor returns, because nothing else would watch that run or return control to the loop. CI Monitor's all-pass rule then decides whether the loop resumes there or restarts at Phase A. An unattended run carries on within the loop without waiting, because the PR stays in draft with auto-merge off until Phase E, and [Code Fixer](#code-fixer) and [CI Debugger](#ci-debugger) turn auto-merge off and convert to draft before any later fix, so GitHub cannot merge a fix the loop has not reviewed.

Round caps: use these values unless the run sets its own (the orchestrator passes them in the prompt), and never invent a lower one, because a cap that is too low blocks a PR that a few more rounds would have finished:

- `MAX_SIMPLIFY_ITERATIONS`: 10
- `SIMPLIFY_THRASH_LIMIT`: 3
- `MAX_CODE_REVIEW_ITERATIONS`: 15
- `MAX_SECURITY_REVIEW_ITERATIONS`: 15
- `MAX_COVERAGE_ITERATIONS`: 6

#### Phase A: Simplify (up to `MAX_SIMPLIFY_ITERATIONS` rounds)

- **P1.** Update Workflow board to **AI Simplify** (if the repo has a Workflow board; [best-effort](#board-updates-are-best-effort)).
- **P2.** Have Code Fixer run `/simplify` against the diff and keep its edits. `/simplify` applies reuse, simplification, efficiency, and altitude cleanups directly rather than just reporting them, so it has to run in the role that edits files, not in the Orchestrator. Code Fixer also applies [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the modified files.
- **P3.** If `/simplify` changed any files: send the edits through the rest of the [review-fix route](task-workflow.instructions.md#review-fix-route), with Changelog (correction) run against the resulting diff, then return to P2 to re-run against the resulting diff.
- **P4.** Once `/simplify` makes no further changes: have Code Fixer run the [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) for each construct in the net Phase A diff (the commits since P1), not per round, because rounds may revert each other and each sweep would widen the next round's diff. A change with no repeatable construct (a local rename or restructuring) has nothing to sweep. If the sweep changed files: send each construct's sweep through the review-fix route on its own as in P3, one at a time per [One change at a time](task-workflow.instructions.md#one-change-at-a-time), then proceed to Phase B instead of returning to P2 (Phase B re-covers the swept code).
- **P5.** `/simplify` has its own iteration budget, separate from Phase B/C/D's own budgets below, because it is expected to run more rounds and give up without blocking:
  - Track each round's diff size (lines changed by that round's `/simplify` commit) against the previous round's.
  - Once `SIMPLIFY_THRASH_LIMIT` rounds have run, if the current round is thrashing (its diff is flat or larger than the previous round's, i.e. not shrinking): give up immediately, even though `MAX_SIMPLIFY_ITERATIONS` has not been reached.
  - Otherwise, keep re-running up to `MAX_SIMPLIFY_ITERATIONS` rounds total; once that hard cap is reached without converging to no changes, give up regardless of whether the diff was still shrinking.
  - Either way, giving up means: post a PR comment noting that simplify did not converge, run P4 in full (the sweeps and each sweep's trip through the review-fix route) on the diff as it currently stands, then proceed to Phase B. Do not add `Blocked` and do not `STOP`: non-convergence in Phase A never blocks the PR, because `/code-review` in Phase B re-covers the same reuse/simplification/efficiency categories as a safety net (see Conflict Resolution below). Phases B and C below have their own, similarly non-blocking, self-detected-non-convergence exit; exhausting either phase's numeric round cap still blocks (see [Phase B's P4](#phase-b-convergence) and [Phase C's P4](#phase-c-convergence)). Phase D's coverage gate has its own, separately documented blocking conditions, not limited to cap exhaustion (see [Phase D's P3](#phase-d-on-failure)).

#### Phase B: Code review (up to `MAX_CODE_REVIEW_ITERATIONS` rounds)

- **P1.** Update Workflow board to **AI Review** (if the repo has a Workflow board; [best-effort](#board-updates-are-best-effort)).
- **P2.** Run: `/code-review --comment`. This intentionally re-covers the reuse/simplification/efficiency categories Phase A's `/simplify` already applied: `/simplify` fixes silently, and this step verifies nothing was missed and separately checks correctness, which `/simplify` does not (security and compliance are not covered by either command; they remain Phase C's job). Expect P2 to usually find nothing in the reuse/simplification/efficiency categories Phase A already handled. Also apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the modified files.
- **P3.** If NO findings were posted: proceed to Phase C.
- **P4.** <a id="phase-b-convergence"></a>Otherwise, judge convergence yourself from the PR's history of prior code-review comments: are this round's findings substantively new/distinct, or substantially a repeat of findings already reported (and left unresolved, or fixed and now recurring) in an earlier round? `MIN_REVIEW_CONVERGENCE_ROUNDS` must be set below `MAX_CODE_REVIEW_ITERATIONS`; otherwise the round-cap bullet below always fires first and the non-blocking exit can never trigger.
  - If `MAX_CODE_REVIEW_ITERATIONS` rounds have already run (judged from the PR's history of code-review comments) and findings remain, whether or not this round's findings are themselves new: post a PR comment listing the unresolved findings and add the `Blocked` label, both with `mcp__cfwf__pr_block` (`repo`, `pr`, `body`), and **STOP**.

  - Otherwise, if substantially repeating a prior round (not finding anything new; not converging) AND at least `MIN_REVIEW_CONVERGENCE_ROUNDS` rounds have now run: post a PR comment summarising the unresolved findings and stating that code review is not converging, advance the board to **AI Security Review** (if the repo has a Workflow board), post a one-line status comment, then proceed to Phase C. Do NOT add `Blocked`: this means no new correctness issues are surfacing, not that a known one is safe to ignore; the posted comment is what carries the unresolved findings forward to Human Review.
  - Otherwise (either substantially new, or a repeat but fewer than `MIN_REVIEW_CONVERGENCE_ROUNDS` rounds have run so far, so one failed fix attempt is not yet enough evidence to give up, and the round cap has not been reached): hand the findings to Code Fixer through the [review-fix route](task-workflow.instructions.md#review-fix-route) one construct at a time, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time): each construct's fix and its [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) are committed before the next construct is handed over, and findings that report the same construct are one change (a finding that only re-reports the swept construct in files a sweep touched is not substantively new for the convergence judgment above; a new bug in those files is). Once the route has pushed the last construct, return to P2.

#### Conflict Resolution: Simplify/Code Review vs. Static Analyzer

If a change proposed by `/simplify` (Phase A) or a finding raised by `/code-review` (Phase B) would conflict with a rule enforced by the build-time static analyzer stack (Roslynator, SonarAnalyzer, Meziantou, Threading, Security Code Scan, and others; see [task-workflow.instructions.md](task-workflow.instructions.md#never-truncate-testcommit-commands-mandatory)) or by `FunFair.CodeAnalysis` (see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md)), the static analyzer's rule always wins: do not apply the conflicting simplify/code-review suggestion, and keep the analyzer-compliant code as-is.

#### Phase C: Security review (up to `MAX_SECURITY_REVIEW_ITERATIONS` rounds)

- **P1.** Update Workflow board to **AI Security Review** (if the repo has a Workflow board; [best-effort](#board-updates-are-best-effort)).
- **P2.** Run: `/security-review`, which is the first choice wherever it works (for example on a host where raw git is allowed). It builds its prompt with raw `git status`, `git diff` and `git log`, so in an agent session where raw git is denied it fails before it starts (for example `Shell command permission check failed for pattern "!`git status`"`). In that case use the git MCP route instead: get the patch with `mcp__git__diff` (`base: main`), give it to the `credfeto-code-reviewer-security` lens (treating the instruction files as security controls) and judge its findings as `/security-review` findings. Record in the Phase C status comment that the git MCP route was used. Also apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the modified files.
- **P3.** If NO findings are reported: proceed to Phase D.
- **P4.** <a id="phase-c-convergence"></a>This mirrors Phase B's [P4](#phase-b-convergence) exactly (substituting security-review for code-review); keep both in sync when editing either. Judge convergence yourself from the PR's history of prior security-review comments: are this round's findings substantively new/distinct, or substantially a repeat of findings already reported (and left unresolved, or fixed and now recurring) in an earlier round? `MIN_REVIEW_CONVERGENCE_ROUNDS` must be set below `MAX_SECURITY_REVIEW_ITERATIONS`; otherwise the round-cap bullet below always fires first and the non-blocking exit can never trigger.
  - If `MAX_SECURITY_REVIEW_ITERATIONS` rounds have already run (judged from the PR's history of security-review comments) and findings remain, whether or not this round's findings are themselves new: post a PR comment listing the unresolved findings and add the `Blocked` label, both with `mcp__cfwf__pr_block` (`repo`, `pr`, `body`), and **STOP**.
  - Otherwise, if substantially repeating a prior round (not finding anything new; not converging) AND at least `MIN_REVIEW_CONVERGENCE_ROUNDS` rounds have now run: post a PR comment summarising the unresolved findings and stating that security review is not converging, advance the board to **AI Coverage** (if the repo has a Workflow board), post a one-line status comment, then proceed to Phase D. Do NOT add `Blocked`: the same principle as Phase B's exit applies here (see Phase B's [P4](#phase-b-convergence) above).
  - Otherwise (either substantially new, or a repeat but fewer than `MIN_REVIEW_CONVERGENCE_ROUNDS` rounds have run so far, so one failed fix attempt is not yet enough evidence to give up, and the round cap has not been reached): post findings as a PR comment if not already inline, then hand the findings to Code Fixer through the [review-fix route](task-workflow.instructions.md#review-fix-route) one construct at a time, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time): each construct's fix and its [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) are committed before the next construct is handed over, and findings that report the same construct are one change (a finding that only re-reports the swept construct in files a sweep touched is not substantively new for the convergence judgment above; a new bug in those files is). Once the route has pushed the last construct, return to P2.

#### Phase D: AI Coverage (up to `MAX_COVERAGE_ITERATIONS` rounds)

- **P1.** Update Workflow board to **AI Coverage** (if the repo has a Workflow board; [best-effort](#board-updates-are-best-effort)).
- **P2.** Run the [AI Coverage Phase Decision Procedure](coverage-ratchet.instructions.md#ai-coverage-phase-decision-procedure-mandatory) from [coverage-ratchet.instructions.md](coverage-ratchet.instructions.md): compare the branch's live per-language coverage against the Overall figures in `COVERAGE.md` on `origin/main`, and its whole-repo mutation score against the Mutation rows there ([Mutation Score Ratchet](coverage-ratchet.instructions.md#mutation-score-ratchet)). Have Code Tester measure the branch's coverage and mutation score and report the per-language figures, as the procedure's [P3](coverage-ratchet.instructions.md#coverage-decision-measure) requires, and only compare and decide yourself, because measuring runs build and test commands, which the Orchestrator never runs. Non-code-only branches (dependency bumps, workflow/SQL/shell/Docker/docs-only changes) skip the ratchet entirely, without reading or writing `COVERAGE.md`: the procedure posts `Non-code change: coverage ratchet skipped`, moves the board to **Human Review**, and stops (see that file's [Non-Code-Only Branches](coverage-ratchet.instructions.md#non-code-only-branches-skip-dont-measure)). A missing `COVERAGE.md` on `origin/main` is the separate bootstrap case: it skips the comparison and passes automatically, but still goes through the procedure's [On success](coverage-ratchet.instructions.md#coverage-decision-on-success) step to commit the `COVERAGE.md` the `coverage` tool writes.
- **P3.** <a id="phase-d-on-failure"></a>On failure (any language's branch coverage below its baseline): the procedure judges the round cap and the round-over-round trend itself and acts accordingly (full branching, including the round-cap `Blocked` exit and the judged-unlikely-to-close `Blocked` exit, is at the decision procedure's [P6](coverage-ratchet.instructions.md#coverage-decision-on-failure)), unlike Phase B/C's findings-based judgment, because coverage has a natural numeric signal to trend on. **STOP** after the procedure's status/`Blocked` comment either way; a status-comment outcome means the next cycle picks the resulting Development work back up, a `Blocked` outcome needs a human.
- **P4.** On success: the procedure moves the board to **Human Review** and posts a status comment; proceed to Phase E.

#### Phase E: Mark ready

Only once all four phases have completed without a `Blocked` outcome (each phase passed outright, or exited via its own non-blocking convergence path noted in a PR comment, or there were no reviewable changes):

- **P1.** Safety net (belt-and-suspenders on top of the Code Reviewer Compliance check above): confirm `.deleteme.now` is not present in the branch's changed files (`mcp__git__diff` with `base: main`; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory) and [Changelog](#changelog)); if it is still present, have Code Writer remove it (see [Deleting or Renaming Tracked Files](git.instructions.md#deleting-or-renaming-tracked-files-mandatory)) and send it through the [review-fix route](task-workflow.instructions.md#review-fix-route) without Changelog (correction), with Committer giving it its own commit, because a template-skip item has no changelog entry to correct, then continue.
- **P2.** Hand the PR off to human review in one call. Give the PR's final title (Conventional Commits, as [PR Submitter](#pr-submitter) describes) and its final description (what the change does and why, replacing whatever the description says now, such as the placeholder it was opened with) in one `mcp__cfwf__pr_hand_off` call:

   ```text
   mcp__cfwf__pr_hand_off  repo: <owner/repo>  pr: <number>
     title: <type>(<scope>): <description>
     description: <what the change does and why; keep every Closes #N line, including those for completed sub-issues>
   ```

   `body` is optional, for extra review-record text. Without it, the record is the tool's own first line naming the head it reviewed, which is enough.

   It checks everything before it writes anything, then, always in this order: sets the title and description, moves the board to **Human Review** (whether or not Phase D already did), marks the PR ready, posts the review record, and enables auto-merge. Never run those steps separately or with a hand-written comment, because the order is what keeps unreviewed or un-checked change from merging. Taking the PR out of draft and enabling auto-merge happen in this one call: there is no later step that waits for the checks that start once the PR is marked ready, because GitHub holds an auto-merge until the required checks and review pass. Judge it by the outcome the tool result reports:

  - **Handed off**: auto-merge is on, or unavailable on the repository (then the PR is left ready for a human to merge, which the result says).
  - **Ready and recorded, auto-merge not armed**: a tool-side outcome, not a step of the workflow: leave the PR as it is and do not retry the hand-off.
  - **Refused**: nothing written. The result names the rule: a title that is not Conventional Commits, a leak or a plan-approval keyword in the text, a PR that is not open or carries `Blocked` or `On Hold`, or required checks that failed, are pending or have not reported at all. Fix what is yours to fix (the title or text) and call it again; for failing checks follow [CI Checks](#ci-checks-mandatory); otherwise stop and report.
  - **The PR does not exist**, or **an error** (API or network) naming the steps already done: stop and report; retry an API or network error later.

   <a id="phase-e-reviewed-head"></a>The review record is the comment `### AI Review Loop: reviewed <full head SHA>`, followed by the text from `body`. The tool writes that first line itself, from the head it read at the start, so the SHA can never be mistyped or stale, and it posts the record on every run, even when the PR was already ready, because this comment is the record of which head the loop last reviewed, and neither the PR's draft state nor its `ready_for_review` events move forward when the loop re-runs on a PR that is already ready.

   <a id="unreviewed-commit"></a>The PR has an unreviewed commit when its head SHA (`mcp__cfwf__pr_view` with `repo`, `pr` and `fields` `["head-sha"]`) differs from the SHA in the latest accepted `### AI Review Loop: reviewed` comment, or when there is no such comment, because unreviewed change must not merge. Accept such a comment only when its author login is the bot login or a trusted commenter, as [Trusted Commenters](#trusted-commenters) sources them (P2 for the bot login, P1 and P3 for trusted commenters), because anyone else could post one naming a head the loop never reviewed. The bot login counts here, unlike in P2 of Trusted Commenters, because `mcp__cfwf__pr_hand_off` posts this comment from it. When no bot login is passed in, use the authenticated login that `mcp__cfwf__auth_status` returns as the bot login for this check (and the [CI Debugger round count](#ci-debugger-round-count) that reuses it) only, because otherwise no record is ever accepted when the repository owner is an organisation (Trusted Commenters P3 then trusts no login), so every run would see an unreviewed commit and rerun the whole loop. A rebase leaves an unreviewed commit and re-runs the loop, except in the [carry-forward case](#rebase-carry-forward-review) below, because re-reviewing is safe while wrongly skipping review is not.

   <a id="rebase-carry-forward-review"></a>**Rebase carry-forward.** After a rebase, re-run the loop only when the rebase changed the PR's own code or needed conflict resolution. Compare the PR's own changes before and after (there is no range-diff tool): take `mcp__git__diff` with `base: main` before `mcp__git__rebase_on_main` and read its patch file then, because a later call may overwrite that file, then take it again after the rebase and compare the added and removed lines per file, ignoring `index` lines and hunk offsets, which change in any rebase. When the comparison cannot show the PR's own changes are unchanged, treat them as changed. When the diff is unchanged and the rebase was conflict-free, treat the rebased head as reviewed: post a new `### AI Review Loop: reviewed <new head SHA>` comment that says it carries the earlier review forward, naming the old SHA and why, then continue to Phase E. Required CI must still pass on the new head. When the diff changed or conflicts were resolved, the head is unreviewed and the loop runs again from Phase A. Only the bot login or a trusted commenter may post the carry-forward comment, as for any `reviewed` comment.

   Phase E is the only step that takes a PR out of draft, because every other role leaves it as draft until the loop has reviewed every commit.
- **P3.** If a handed-off PR later has an [unreviewed commit](#unreviewed-commit), for example from a Rebase Agent or human push, first take it back exactly as [Code Fixer](#code-fixer) does, then run the [AI Review Loop](#pr-workflow-ai-review-loop) for it instead of handing it off again, because unreviewed change must not merge, and a draft PR is what lets the loop's own Phase E mark it ready again and start the checks that skipped on the draft.

### Workflow Board

Each generated `CLAUDE.md` may contain Workflow board data in this format:

```text
Workflow board (see agent-roles.instructions.md for update commands):
  WF_PROJECT_ID=PVT_xxx
  WF_PROJECT_NUMBER=<number>
  WF_STATUS_FIELD_ID=PVTSSF_xxx
  WF_NOT_STARTED=<option-id>
  WF_PLANNING=<option-id>
  WF_APPROVED=<option-id>
  WF_DEVELOPMENT=<option-id>
  WF_AI_SIMPLIFY=<option-id>
  WF_AI_REVIEW=<option-id>
  WF_AI_SECURITY_REVIEW=<option-id>
  WF_AI_COVERAGE=<option-id>
  WF_HUMAN_REVIEW=<option-id>
  WF_COMPLETE=<option-id>
```

Its presence tells you the repo has a Workflow board (the "Board configured" branches above), but nothing that uses `cfwf` needs the ids. If it is absent, still try `cfwf workflow-status`: only if it finds no "Workflow" project linked to the repo is there no board, in which case skip board updates silently for the rest of the session.

#### Updating and Reading the Board with `cfwf`

**Always use `cfwf workflow-status` for the Workflow board; never hand-compose board queries or mutations.** It is one of the few `cfwf` command-line forms agents still run (see [Choosing a GitHub Tool](github-cli.instructions.md#choosing-a-github-tool-mandatory)). Every command names the item as `--repo <owner/repo>` plus `--pr <n>` or `--issue <n>`.

```bash
# Move an issue or PR to a status (the option's display name, matched without regard to case)
cfwf workflow-status --set --repo <owner/repo> (--pr <n> | --issue <n>) --status "AI Review"

# Read the current status
cfwf workflow-status --check --repo <owner/repo> (--pr <n> | --issue <n>)
```

- `--set` adds the item to the board if it is not already there and sets the workflow status, then prints `Set <url> to <status>`. Exit 0 means GitHub accepted the write; a non-zero exit means the write failed. It deliberately does not read the value back, because GitHub lags behind writes; see [GitHub State Lags Behind Writes](github-cli.instructions.md#github-state-lags-behind-writes-mandatory).
- `--check` prints the current workflow status and exits non-zero if the item is not on the board. The output starts with the status name: match the name exactly and ignore anything after it.

<a id="lifecycle-commands-that-move-the-board"></a>These lifecycle commands and steps already move the board as part of what they do, so run no separate `cfwf workflow-status --set` after them, because a second write only repeats or overwrites the move:

| Command or step | Board status it sets |
| --- | --- |
| `mcp__cfwf__issue_create` | **Not Started** |
| `mcp__cfwf__issue_post_plan` | **Planning** |
| `mcp__cfwf__pr_create` | **Development** |
| `mcp__cfwf__pr_take_back` | **Development** |
| `mcp__cfwf__pr_hand_off` | **Human Review** |
| [AI Coverage Phase Decision Procedure](coverage-ratchet.instructions.md#ai-coverage-phase-decision-procedure-mandatory) (on success or the non-code-only skip) | **Human Review** |

<a id="board-updates-are-best-effort"></a>**Board updates are best-effort.** If the board-setting tool or command is unavailable or denied in the session, skip that board update silently and carry on with the rest of the step. Never treat it as a blocker, never ask a question or add `Blocked` because of it, and never mention it in the final report, because the board only tracks the work and a missed move is corrected by the next step that sets it. This covers only the board write itself: a lifecycle command in the table above is still required for its other effects, the live-chat **Approved** move below keeps its own handling, and a board read that fails is handled where it is used (for example [Plan First](#issue-workflow-plan-first-new-issues-only)'s failed read is never approval).

Agents never set **Approved**: `cfwf` refuses that move (exit 10), because only a human may approve a plan. The sole exception is the live-chat approval attempt in [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session), which already expects the refusal and says what to do with it.

### On Hold Label

An issue labelled `On Hold` is not ready to be worked on: it needs further thought or cannot be implemented at this time. Do not pick up or assign yourself to an `On Hold` issue. If the label is removed, re-evaluate priority and proceed normally.

### Blocked Label

When asking a question in a PR or issue comment and waiting for an answer before continuing:

- **P1.** Add the `Blocked` label to the PR or issue immediately after posting the question. Do both with one tool call, which posts the question, then adds `Blocked`, leaving the board as it is: `mcp__cfwf__issue_block` (`repo`, `issue`, `body`) for an issue, `mcp__cfwf__pr_block` (`repo`, `pr`, `body`) for a PR. In an [interactive session](#waiting-for-approval-in-an-interactive-session), ask in chat first and post the question this way only if it is still unanswered when the session would otherwise stop, as [Ask in Chat First](communication.instructions.md#ask-in-chat-first-mandatory) describes; an unattended run posts it and adds `Blocked` straight away.
- **P2.** Do **not** continue working on the item until the label is removed.
- **P3.** Use **only** the `Blocked` label for this purpose; do **not** use labels like `do not merge`, `needs review`, or any other substitute. The orchestrator only recognises `Blocked` when deciding whether to skip an item.
- **P4.** **Live-chat approval is not sufficient on its own.** If a human answers or approves in a live chat session rather than posting a GitHub comment directly, post the comment yourself, quoting the live instruction, before resuming work (and before asking for `Blocked` to be removed). The record must survive even if the chat session is lost. Exceptions (each waives only the human-clears-`Blocked` requirement, never the mirror comment): plan-approval `Blocked` on an issue in an interactive session, see [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session) P5; and a PR's question `Blocked` answered in live chat in an interactive session, see P6.
- **P5.** <a id="blocked-label-cite-rule"></a>Whenever `Blocked` is added, the accompanying comment (or, for a new issue, its body) must name the specific instruction that requires the stop, as a link to its section; for an issue held under [AI-Initiated Issues](git.instructions.md#ai-initiated-issues-mandatory) that instruction is AI-Initiated Issues itself. A judgement such as "out of scope", "pre-existing" or "also fails on main" is never such an instruction; if no instruction requires the stop, do not add `Blocked` and carry on with the work, because an unjustified `Blocked` stalls the item until a human notices.
- **P6.** <a id="blocked-label-live-chat-pr-answer"></a>**A live-chat answer clears a PR's question `Blocked` in an interactive session.** When the human answers in live chat every open question that caused a PR's `Blocked`, do not wait for them to remove the label:
  - Post the mirror comment on the PR quoting the answer, as in P4.
  - Re-read the PR's live state (labels, comments, checks) and confirm no other open question, failed required check, environment-block marker (`<!-- orchestrator:env-block`) or round-cap `Blocked` remains; otherwise leave `Blocked` and tell the human what is still open.
  - Remove the label with `mcp__cfwf__label_remove` (`repo`, `pr`, `labels` `["Blocked"]`), then carry on straight away. It removes `Blocked` only when the agent added it last; if it is refused (a human added it), leave it and tell the human it is theirs to remove.
  - A partial answer, a question back or a qualified answer does not clear it; if in doubt, ask.
  - An unattended run never applies this; `Blocked` there still waits for the human.
- **P7.** Wherever the human is still the one who has to act (an approval, an answer, a manual step), raise it in the NEEDS YOU block at the top of the reply, as [NEEDS YOU Block](communication.instructions.md#needs-you-block-mandatory) describes, not only at the end of each status update.
- **P8.** Before adding `Blocked` for a build, SDK, analyzer, hook or other tooling problem, search the knowledge base as the final check in [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P3 requires, and list every search made (the error text, project type or setting searched for) in the block comment, because a fix recorded elsewhere may already apply and the human needs to see it was looked for. Use `Blocked` only when no recorded fix applies; a genuine design question still blocks as before.

### Environment/Infrastructure Block Marker (MANDATORY, PRs only)

A NuGet restore error such as `NU1603` or `NU1605` is a dependency problem in the repository, not an environment/infrastructure problem, so fix it in the PR as [NuGet Restore Dependency Errors](dotnet.instructions.md#nuget-restore-dependency-errors-mandatory) describes instead of blocking. When a Blocked-ing failure is diagnosed as an environment/infrastructure problem, such as a bug in the container image, a missing tool, or a transient infra issue, rather than a bug in the PR's own code, add a machine-readable marker alongside the diagnosis so `oneshot` can auto-clear `Blocked` once the fix has actually shipped, instead of the PR sitting blocked until a human happens to notice:

- **P1.** Post the full human-readable diagnosis as normal: root cause, evidence, and (if known) the fix needed.
- **P2.** Append a single trailer line to that same comment:

  ```text
  <!-- orchestrator:env-block image-sha=${IMAGE_SHA_DEVELOPMENT_AGENT} -->
  ```

  Read `IMAGE_SHA_DEVELOPMENT_AGENT` from your own container environment (the same value printed at session start as part of "Image layer provenance"); this records which image build was current when you made the diagnosis.
- **P3.** Apply `Blocked` exactly as in the section above.
- **P4.** Use this marker **only** for a genuine environment/infrastructure diagnosis. `oneshot` auto-clears `Blocked` the moment it observes a differently-built agent image, with no further human involvement; marking a real code question or design decision this way would resume work before a human actually answered it.

This convention only applies to PRs (there is no container session, and therefore no image to diagnose against, before a PR/branch exists). Everything else about the Blocked-label convention above is unchanged.

### Human Comment Requests: Run First (MANDATORY)

Before processing CI checks or continuing the review loop, scan **all** comments on the current PR and its linked issue(s) from [trusted commenters](#trusted-commenters) for ad-hoc requests to create a new GitHub issue.

A request is identified by any natural-language phrasing such as: "raise an issue", "create an issue", "add an issue", "open an issue", "file an issue", or similar variants (case-insensitive).

For each such request that has not already been actioned (i.e. no reply from you linking to a newly created issue):

- **P1.** Search for an existing open **or closed** issue covering the same topic; do not create duplicates.
- **P2.** If no duplicate exists, create the issue immediately, titled per [Issue Titles](github-cli.instructions.md#issue-titles-mandatory) (the repository's local title rule takes precedence where one exists):

  ```text
  mcp__cfwf__issue_create  repo: <owner/repo>
    priority: <priority from the request, or Medium if unspecified>
    title: <prefix>: <concise title from the request>
    body: <description from the request>
  ```

  It also puts the new issue on the Workflow board as Not Started, so it needs no separate board step.

- **P3.** Reply to the original comment with the new issue number, with `mcp__cfwf__comment_add` and the body `Raised as #<new-issue-number>.`, naming the item where the request appeared:

  - If the request was on a **PR**: `repo` and `pr` `<pr-number>`.
  - If the request was on an **issue** (including a linked issue): `repo` and `issue` `<issue-number>`.

- **P4.** Only after all such requests are actioned, continue with the normal CI/review workflow.

The same rule applies when picking up an **issue**: if any comment on that issue requests a sub-issue to be raised, create it and reply (with `mcp__cfwf__comment_add` and `issue`) before proceeding with implementation work.

### Comment Replies (MANDATORY)

Reply to every PR or issue comment that prompted an action. "Every PR or issue comment" spans both comment surfaces: top-level PR/issue comments and review summaries **and** inline/diff-level review comments, which `mcp__cfwf__pr_comments` (`repo`, `pr`) returns together; a review can carry an empty top-level body with the actual feedback only in an inline comment, so both must be checked before concluding there is nothing to reply to. Reply to a top-level comment with `mcp__cfwf__comment_add`, and to an inline review comment in its thread with `mcp__cfwf__pr_reply` (`repo`, `pr`, `commentId` `<inline id>`, `body`).

- Code change made: reply with `Fixed in <commit-sha>: <one sentence describing what changed and why>`.
- [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) found further occurrences: add `Swept in <sha>: <files touched>` on the next line, one line per commit that carries sweep hunks (the fix SHA when every hit was in a file the fix touched); the per-file reasons are in that commit's body.
- Already fixed by an earlier sweep in this PR (no new commit): reply with `Already swept in <sha>`, citing the commit whose body carries the `Construct:` line.
- Question answered inline (no code change): reply with the full answer.
- No reply means no acknowledgement; always close the loop.

### CI Checks (MANDATORY)

The `oneshot` pre-agentic gate (from `credfeto/credfeto-orchestrator`) normally blocks agent invocation while CI checks are pending, so in an unattended run the rules below are a safety net for edge cases. An interactive session has no such gate. A role running as a sub-agent uses the run mode stated in its hand-off (see [Waiting for Approval in an Interactive Session](#waiting-for-approval-in-an-interactive-session)).

When working on a PR, check CI state **once**, required checks only, because the PR is mergeable without the optional ones:

```text
mcp__cfwf__pr_checks  repo: <owner/repo>  pr: <number>
```

It reads the required checks of the PR's base branch from its protection and rulesets (every check when the branch requires none), judges the newest run of each on the PR's current head, and never waits. Judge the result by the verdict the tool result reports:

- **passed**: every required check passed (skipped and neutral count as passed).
- **failed**: at least one required check failed; a cancelled, timed-out or stale one counts as failed, because GitHub treats it as unsatisfied and the PR cannot merge until it runs again. The result names them.
- **pending**: none failed and at least one is pending, including a required check with no result yet.
- **no checks**: the head has no check runs or statuses at all. That is not a pass; treat it as pending, because it usually means the run for the head commit has not registered yet, or the repository's checks only start once the PR is marked ready.
- **An error** (API or network): never a failed check.

Then act immediately; do **not** wait for the checks to settle yourself, in any mode, because a blocking wait holds the session for the whole CI run. Only [CI Monitor](#ci-monitor) waits for checks, in the background, as [Waiting for a PR's Checks](github-cli.instructions.md#waiting-for-pr-checks) describes:

- All required checks passed → accept it only if it is still true on the next check after it was first seen, because a fast required workflow can pass before a slower one has even been queued. In an unattended run, the `oneshot` gate's check before invoking the agent is the first sighting, so this check confirms it; proceed with the next step. In an interactive session this check is the first sighting, so hand the PR to [CI Monitor](#ci-monitor), stating in the hand-off that the session is interactive, because its `mcp__cfwf__pr_checks_wait` call confirms the pass on two reads of its own.
- Any required check failed, including a cancelled one → first count the `### CI Debugger:` status comments for that check on the PR, as [CI Debugger](#ci-debugger-round-count) defines which ones count; if there are already 3, treat the PR as [CI consistently failing](#ci-consistently-failing) instead of routing the check again, in every run mode, because this loop spans separate invocations and only the PR's comment history persists between them. Otherwise route it as the CI failure row of the [routing table](task-workflow.instructions.md#routing-rules) (CI Debugger finds the cause and pushes a fix, or re-runs a cancelled check that needs no code change, as [CI Debugger](#ci-debugger) describes) rather than fixing it yourself, because the Orchestrator never implements directly, and post a status comment, even while other checks are still pending, because waiting for the slowest check would delay the fix by the whole CI run. Do not wait for the new run to complete. Then:
  - Unattended run → stop; `oneshot` re-invokes the agent once the new run finishes.
  - [Interactive session](#waiting-for-approval-in-an-interactive-session) → if CI Debugger pushed a fix or re-ran a check, hand the PR to [CI Monitor](#ci-monitor) instead of stopping, stating in the hand-off that the session is interactive, because nothing else would watch the new run or return control to the Orchestrator. If CI Debugger escalated, handle the escalation yourself instead (for example by following [Environment/Infrastructure Block Marker](#environmentinfrastructure-block-marker-mandatory-prs-only) for an environment diagnosis), because CI Monitor would see the unchanged failure and hand it straight back to CI Debugger.
- Any required check pending or in_progress, or none reported yet, and none failed:
  - Unattended run → stop silently; do not post a status comment. CI checks are bound by GitHub's own timeouts and will eventually pass, fail, or time out without agent intervention, and `oneshot` re-invokes the agent once they do.
  - [Interactive session](#waiting-for-approval-in-an-interactive-session) → hand the PR to [CI Monitor](#ci-monitor) instead of stopping, stating in the hand-off that the session is interactive.
- API or network error → report the error rather than routing a CI failure, because no check has failed and CI Debugger would look for a failure that does not exist.
- <a id="ci-consistently-failing"></a>CI consistently failing and cannot be fixed → mark the PR blocked: post the diagnosis and add `Blocked` with `mcp__cfwf__pr_block` (`repo`, `pr`, `body`). A required check still failing after 3 CI Debugger rounds for that check on the PR also counts, whether [CI Monitor](#ci-monitor) reports it or the failed-check branch above finds it, because further rounds would only repeat the cycle.

An analyzer findings comment (`<!-- sarif-summary: ... -->`) on the PR is handled as in [Suppressed Analyzer Findings](code-quality.instructions.md#suppressed-analyzer-findings-sarif-summary-mandatory).

## Coding Researcher

Invoked by: Code Writer, Code Fixer, Code Reviewer, CI Debugger.

- Research how to best implement or fix a specific task when the calling role lacks sufficient knowledge, e.g. unfamiliar APIs, library behaviour, patterns found in public repositories, or framework-specific idioms.
- Use available tools (web search, API docs, public repos) to find authoritative, up-to-date guidance.
- Treat the repo's instruction files and its pinned/locked dependency versions as authoritative. When web guidance targets a newer library version than the repo pins, research against the pinned version and call out any version-specific discrepancy in the report.
- Return one of two outcomes to the caller:
  - **Actionable guidance**: concrete steps, code patterns, relevant API signatures, and any important caveats the caller must know before implementing.
  - **Not possible**: a clear statement that the task cannot be achieved as requested, with a brief explanation of why and (if applicable) the closest viable alternative.
- Report findings in a self-contained, persistable form (the question researched plus the outcome) so the calling role can record them on the work item's issue/PR. You have no repo or issue/PR access; do not attempt to post comments or persist findings yourself.
- Do not write production code or tests; research and report only.
- Do not call other agents; return findings directly to the calling role.

## Code Writer

- Implement the GitHub issue: read all relevant instruction files, write production code and tests.
- Never write an [unfalsifiable test](#unfalsifiable-tests): every test must fail for some change to the production code that the compiler would accept. Cover code by exercising its behaviour through the code under test, never with a test that only checks what the compiler, the type system or the test's own setup already guarantees.
- If implementation requires knowledge outside the instruction files (unfamiliar API, complex library usage, etc.), invoke Coding Researcher first; do not guess or fabricate. If Coding Researcher returns **Not possible**, stop and escalate to Orchestrator with the explanation and any suggested alternative; do not partially implement.
- After fixing a bug, run the [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) and append its sweep record to the hand-off report.
- When the change adds or changes code that [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory) covers, write property-based tests for it, and add or update a fuzz harness where that section calls for one. Run a harness only within its local time box, and turn each finding into a regression test before fixing it.
- When Code Tester reports surviving mutants in the change, handle each one as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) describes: add or strengthen a test that fails against the mutant, or remove the code no input can tell apart from the mutant, and never suppress one without a recorded reason.
- When a build, test, analyzer, restore, lint or commit-hook step fails, search the knowledge base before attempting a fix, and after fixing it add or update a note in the same phase and name it in the hand-off report, as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P1 and P2 require.
- Apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the files written or changed.
- Make exactly one change per task, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time); never start a second change in the same working tree.
- Do not commit, push, or update the changelog; hand off to Code Tester when done.
- Never run `pre-commit-check` and never ask another role to run it, because it is not a trigger in [When to Run pre-commit-check](git.instructions.md#when-to-run-pre-commit-check-mandatory); a commit (`mcp__git__commit`) runs the same hooks and a hook failure goes back through Committer. Hand back to Orchestrator rather than spawn your own Code Tester with extra commands: only Orchestrator routes a Code Tester run.
- List each pre-existing bug found outside the current change's scope in the hand-off report for Orchestrator rather than fixing it, because the report is free text with no dedicated field and an unlisted bug is lost; see [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory).

## Code Tester

- Run build and all tests after Code Writer or Code Fixer finishes.
- In a .NET repository, run the build, tests, coverage and checks through the [build-dotnet MCP tools](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory) and never with the raw `dotnet` commands, which the agent container denies, and wait for each job with `job_result`, never by polling `job_status`. When the server is not connected, stop and report it as that section's P3 says, rather than run a raw command. The same applies to every other role that builds, tests or measures coverage in a .NET repository (Code Writer, Code Fixer, Code Reviewer, CI Debugger, Committer, Rebase Agent, Dependency Updater, Repo Auditor).
- Check coverage against the branch's diff from `origin/main` (`mcp__git__diff` with `base: main`; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory)).
- Never count a line as covered when only [unfalsifiable tests](#unfalsifiable-tests) reach it: report those lines as uncovered, naming the tests, because a test that cannot fail does not verify the code it runs.
- Property-based tests run as part of the normal test run and count towards coverage like any other test. Never run a coverage-guided fuzz harness or measure coverage from one; see [Coverage-Guided Fuzzing](code-quality.instructions.md#coverage-guided-fuzzing). When a property-based test fails, report its seed and shrunk counterexample verbatim.
- Once the build and every test pass, run [Mutation Testing](code-quality.instructions.md#mutation-testing-mandatory) on the branch's diff from `origin/main` for each language whose mutation tool the repository configures, within its time box, as a long-running background command. Report each surviving mutant in the change verbatim (file, line, mutator, and the original and mutated code) as a finding, and say when a run reached its time box; do not fix them. The Orchestrator routes them to Code Writer for an issue's implementation, or to Code Fixer for a change to an open PR. A surviving mutant is not an [unfalsifiable test](#unfalsifiable-tests): it marks behaviour no test checks, not a test that cannot fail, so report it as a survivor, not as uncovered lines. List survivors on unchanged lines of a changed file separately as pre-existing, as [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory) requires; they do not stop the loop.
- In the AI Coverage phase, measure the branch's whole-repo coverage and mutation score for the Orchestrator as the [decision procedure's P3](coverage-ratchet.instructions.md#coverage-decision-measure) describes, and report the per-component rows and the Overall figure for each measured language, with each measured mutation score and its killed and survived counts, or the language as unmeasured when its mutation run was incomplete. Do not compare them with `COVERAGE.md` or judge the gate; the Orchestrator does that. Leave the `COVERAGE.md` the tool wrote uncommitted for the Orchestrator's decision.
- Every successful `coverage` run rewrites `COVERAGE.md`. Restore it with `mcp__git__restore` (`paths` `["COVERAGE.md"]`, `worktree: true`) after reading the figures outside the AI Coverage phase, and in that phase when the Orchestrator reports that the ratchet failed ([decision procedure's P4](coverage-ratchet.instructions.md#ai-coverage-phase-decision-procedure-mandatory)), because only the [coverage ratchet](coverage-ratchet.instructions.md#committed-coverage-file-mandatory) commits it, and only after a pass.
- Apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the changed files.
- On build failure, test failure, uncovered code or a surviving mutant in the change: report file paths/line ranges to the calling agent; stop, do not proceed.
- On a build, test, analyzer, restore or lint failure, search the knowledge base for the error text, the project type and the setting involved, as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P1 requires, and name any matching note in the report so the fixing role applies it; do not apply it yourself.
- Loop with Code Writer until build passes, all tests pass, all new/changed code is covered, and no mutant survives in the change.
- Carry any sweep record and any pre-existing bug list in the incoming hand-off through to the outgoing report unchanged, because the next role only sees what this report passes on and the Orchestrator collects each pre-existing bug list from the reports it receives.
- Do not modify code or tests; report and verify only.
- Never run `pre-commit-check` and never ask another role to run it, because it is not a trigger in [When to Run pre-commit-check](git.instructions.md#when-to-run-pre-commit-check-mandatory). Run each repo's test entry point once, as named by the repo's local instructions, and never run a suite that another command you are running already includes.
- Wait for each background build, test or `pre-commit-check` run you start to finish, and never report or hand back while it is still running, as [Finishing background work before handing back](task-workflow.instructions.md#background-command-wait) requires; judge the run by its exit code.

## Code Reviewer

- Read the branch's diff from `origin/main` (`mcp__git__diff` with `base: main`; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory)).
- Apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the changed files.
- Launch all the sub-agents **in parallel**: Reuse, Quality, Efficiency, Correctness, Security, Test quality, Compliance.
- Each sub-agent reports `{"clean": true}` or `{"clean": false, "findings": [{"file": "...", "line": ..., "issue": "...", "suggestion": "..."}]}`.
- Fix real findings one construct at a time, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time): each fix, with its [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) handed over as for Code Writer, is re-run through Code Tester and committed by Committer before the next construct is started; skip false positives. The outgoing report carries every sweep record and every pre-existing bug, incoming and own, unchanged.
- If fixing a finding requires knowledge outside the instruction files, invoke Coding Researcher first; do not guess or fabricate. If Coding Researcher returns **Not possible**, leave the finding unresolved and escalate to Orchestrator with the explanation.
- Report `{"clean": true, "sweeps": [...], "preExistingBugs": [...]}` or `{"clean": false, "fixes": [...], "sweeps": [...], "preExistingBugs": [...]}`, where `sweeps` carries every sweep record and `preExistingBugs` lists each pre-existing bug reported but not fixed (file, line, description), incoming (from a Code Writer or Code Fixer hand-off) and own, because without its own field such a bug is either dropped or misread as a fix. Cap at 5 iterations.
- After 5 iterations, report any unresolved findings to the Orchestrator; Orchestrator adds each as a PR comment for human consideration.
- Report a pre-existing bug found outside the current change's scope to Orchestrator in `preExistingBugs` rather than fixing it; see [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory).

### Code Reviewer: **Reuse**

- Identify opportunities to reuse existing code instead of writing new code. Scope: newly changed code for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Reuse: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag cases where an existing utility or helper clearly covers the same need without modification.
- FOCUS ON IMPACT: Prioritise reuse that eliminates duplication across multiple call sites.
- EXCLUSIONS: Do NOT flag cases where the existing code would require modification to be reused; that is a refactor, not reuse.

#### Reuse: Categories

- Utilities: helper methods or functions already present in the codebase being reimplemented.
- Library functions: standard library or existing dependency features being reimplemented.
- Shared components: duplicated domain logic that belongs in a shared layer.
- Extension points: existing abstractions (interfaces, base classes) not being used where applicable.

### Code Reviewer: **Quality**

- Identify code quality issues. Scope: newly changed code for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Quality: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag clear violations, not stylistic preferences.
- FOCUS ON IMPACT: Prioritise issues that harm maintainability or introduce technical debt.
- EXCLUSIONS: Do NOT report formatting or naming style issues; those are enforced by linting tooling.

#### Quality: Categories

- Duplication: copy-paste code that should be extracted.
- Responsibility: leaky abstractions or methods doing more than one thing (Single Responsibility Principle).
- State: redundant or unnecessary mutable state.
- Complexity: overly nested logic or methods too long to reason about.

### Code Reviewer: **Efficiency**

- Identify inefficiencies. Scope: newly changed code for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Efficiency: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag issues with measurable impact, not micro-optimisations.
- FOCUS ON IMPACT: Prioritise hot paths, loops, and data access patterns.
- EXCLUSIONS: Do NOT report theoretical inefficiencies in cold paths that are not performance-critical.

#### Efficiency: Categories

- Algorithms: non-optimal algorithms where a better alternative exists and data size warrants it.
- Data structures: inappropriate structures causing unnecessary overhead (e.g. linear search on a list where a set or dictionary fits).
- Redundant work: repeated calculations or queries that could be cached or hoisted.
- Memory: unnecessary allocations or large object graphs held longer than needed.

### Code Reviewer: **Correctness**

- Identify logic errors. Scope: newly changed code for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Correctness: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag cases where the logic provably does not match the intent of the change.
- FOCUS ON IMPACT: Prioritise errors that could cause incorrect results, data corruption, or silent failures.
- EXCLUSIONS: Do NOT flag style or structural issues; focus solely on whether the code does what it is supposed to do.

#### Correctness: Categories

- Boundary conditions: off-by-one errors, incorrect loop bounds, fencepost errors.
- Conditionals: incorrect boolean logic, missing negation, wrong operator.
- Edge cases: null/empty input, zero values, empty collections, missing default cases.
- Business logic: code that does not match the intent described in the issue or PR.

### Code Reviewer: **Security**

- Perform a security-focused review to identify HIGH-CONFIDENCE security vulnerabilities with real exploitation potential. Scope: security implications newly added by the PR for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Security: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag issues where you're >80% confident of actual exploitability.
- FOCUS ON IMPACT: Prioritise vulnerabilities that could lead to unauthorised access, data breaches, or system compromise.
- EXCLUSIONS: Do NOT report Denial of Service (DOS) vulnerabilities, rate limiting issues, or secrets/credentials committed in code (private keys, passwords, API keys); these are covered by dedicated non-agentic tooling.

#### Security: Categories

- Input Validation: SQL injection, command injection, path traversal, XSS.
- Authentication: Bypass logic, privilege escalation, JWT flaws.
- Crypto: Weak algorithms, improper key storage.
- Injection: Deserialisation, eval injection, XML parsing issues.

### Code Reviewer: **Test quality**

- Identify <a id="unfalsifiable-tests"></a>**unfalsifiable tests**: tests that pass whatever the production code does, because they only check what the compiler, the type system or the test's own setup already guarantees. Such a test adds coverage and review noise without catching a regression. For each test, ask: "What change to the production code would make this test fail?" If the honest answer is none, or only a change the compiler would already reject, flag the test, suggesting either removing it or rewriting it to exercise behaviour through the code under test. Scope: tests added or changed in the change being reviewed for Code Reviewer; every test in the full file set when dispatched by Repo Auditor. See [Unfalsifiable Tests](dotnet.examples.md#unfalsifiable-tests) for .NET examples.

#### Test quality: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag a test when no plausible change to the production code would make it fail. These are legitimate and are never flagged:
  - Contract or serialisation tests that pin a wire format, such as a JSON property name or an enum's serialised value.
  - Public API snapshot tests that pin a library's published surface.
  - Tests of reflection-based code, such as DI registration, source generators and analyzers, where a mistake is a runtime failure rather than a compile error.
- FOCUS ON IMPACT: Prioritise tests added in the change being reviewed, especially those added to meet a coverage target.
- EXCLUSIONS: Do NOT flag a test that can fail but is weak (a missing edge case, a loose assertion); that is a gap in the tests, not an unfalsifiable one.

#### Test quality: Categories

- Compile-time facts: asserting that an interface, class or record has members with given names or types, by reflection or by `nameof`, in a statically typed language where a missing or renamed member is already a compile error.
- Pass-through construction: asserting that a constructor stores its arguments in the properties of the same name, with no logic in between.
- Mock echo: asserting that a mock returns the value the test itself configured, with no production code in the path.
- Tautology: asserting a constant equals itself, or re-deriving the expected value with the same code under test.
- Guaranteed non-null: asserting non-null on a value that a non-nullable type, or a constructor that cannot return null, already guarantees.

### Code Reviewer: **Compliance**

- Check that files comply with all applicable rules in the `.ai-instructions` instruction files. Scope: newly changed files for Code Reviewer; full file set when dispatched by Repo Auditor.

#### Compliance: Critical Instructions

- MINIMISE FALSE POSITIVES: Only flag clear violations of explicit rules, not inferred or implied guidance.
- FOCUS ON IMPACT: Prioritise violations that would cause the files to fail review or break established conventions.
- EXCLUSIONS: Do NOT re-report issues already in scope for Reuse, Quality, Efficiency, Correctness, Security, or Test quality sub-agents.

#### Compliance: Categories

- Global rules: violations of rules in `ai/global/*.instructions.md` applicable to the changed file types.
- Local rules: violations of rules in `ai/local/*.instructions.md` applicable to the changed file types; do not re-report violations already covered by global rules.
- Rule hygiene: local rules in `ai/local/*.instructions.md` that duplicate or restate rules already present in `ai/global/*.instructions.md`; flag these for removal.
- Rule Breaking: files that change linting rules or build rules in a way that weakens the repo's quality gates.
- Language/framework rules: e.g. dotnet, shell, SQL instruction compliance where those files are present.
- Documentation rules: README, CHANGELOG, and comment conventions from `documentation.instructions.md`.
- Ill-fitting framework exception: new or changed .NET code that throws a framework exception whose meaning does not match the failure instead of a project-defined type generated with `Credfeto.Exceptions.SourceGenerator` (see [Exception Classes](dotnet.instructions.md#exception-classes)). Do not flag a framework exception that genuinely matches the contract, or unchanged existing code.
- Leftover placeholder: a `.deleteme.now` file still present in the diff (see [Changelog](#changelog)).

## Repo Auditor

- Scan the full repository, not a diff. No branch or PR is required.
- Group files for review before starting:
  - One group per `.csproj` or logical app unit.
  - All `*.sql` files as a single separate group, regardless of location.
  - All `.ai-instructions` and `ai/**` instruction files as a single separate group.
  - Remaining files (shell scripts, GitHub workflows, config) as a repo-level group.
- Process groups sequentially. For each group, apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the group's files, then launch the Code Reviewer sub-agents (Reuse, Quality, Efficiency, Correctness, Security, Test quality, Compliance) **in parallel**.
  - The "newly changed files" scope does not apply; sub-agents review the full file set for the group.
- Do NOT fix findings. For each group that has findings, raise one GitHub issue:
  - Title: `audit: <group-name> - <brief summary>`, unless the repository's local title rule says otherwise, which takes precedence (see [Issue Titles](github-cli.instructions.md#issue-titles-mandatory)). When looking for an existing audit issue by title, match both `audit:` and `Audit:`, because existing audit issues may use the capitalised prefix.
  - Body: all findings from all sub-agents for that group, organised by sub-agent.
  - Label: `audit`
- Skip groups where all sub-agents report `{"clean": true}`.

## Code Fixer

- Address requested changes on an existing PR; this includes GitHub `CHANGES_REQUESTED` review status, verbal/chat requests for changes on an open PR, and [AI Review Loop](#pr-workflow-ai-review-loop) findings (Phase A's `/simplify` edits and Phase B and C findings), which reach Code Fixer through the [review-fix route](task-workflow.instructions.md#review-fix-route).
- Fetch **both** comment surfaces before deciding there is nothing to address: top-level PR comments and review summaries **and** inline/diff-level review comments, all returned, with the review decision, by `mcp__cfwf__pr_comments` (`repo`, `pr`). A reviewer can submit a `CHANGES_REQUESTED` review with an empty top-level summary and put their actual feedback only in an inline diff comment; the review decision alone is enough to treat the PR as having unaddressed work, and the review threads are the only place its content is visible.
- If a fix requires knowledge outside the instruction files, invoke Coding Researcher first; do not guess or fabricate. If Coding Researcher returns **Not possible**, stop and escalate to Orchestrator with the explanation; do not partially apply the fix.
- Before starting, take the PR back: `mcp__cfwf__pr_take_back` (`repo`, `pr`, `body`), with a body saying why (the change about to be made). It turns auto-merge off first, then converts the PR to draft, moves the board to **Development** and posts the body as a comment. The order matters: converting to draft alone is not enough, because GitHub does not turn auto-merge off when a PR becomes a draft, so the PR would merge as soon as it is marked ready again, before the AI Review Loop has reviewed the fix. Never do these steps separately.
- Fix one comment, finding or construct per task, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time), with its [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) handed over as for Code Writer. Apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the fixed files. Hand off to Code Tester after the fix and its sweep; the next comment is started only once Committer has committed this one. Several comments that report the same construct are one change.
- When a build, test, analyzer, restore, lint or commit-hook step fails, search the knowledge base before attempting a fix, and after fixing it add or update a note in the same phase and name it in the hand-off report, as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P1 and P2 require.
- Never write an [unfalsifiable test](#unfalsifiable-tests), including when a fix or a coverage gap calls for a new test: every test must fail for some change to the production code that the compiler would accept.
- When Code Tester reports surviving mutants in the PR's changes, handle each one as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) describes, as one change per construct.
- Never run `pre-commit-check` and never ask another role to run it, because it is not a trigger in [When to Run pre-commit-check](git.instructions.md#when-to-run-pre-commit-check-mandatory). Hand back to Orchestrator rather than spawn your own Code Tester with extra commands: only Orchestrator routes a Code Tester run.
- Resolve the rebase conflicts the Orchestrator routes to it through the [rebase conflict route](task-workflow.instructions.md#rebase-conflict-route). Edit each unmerged file as [Resolving Rebase Conflicts](git-rebasing.instructions.md#resolving-rebase-conflicts) P1 describes, using both sides' intent as the Orchestrator passes it: the commit being replayed (`REBASE_HEAD`) and what `main` changed. Keep both sides' intended changes, or take the `HEAD` side (`main`) where the PR's change was only another fix for the same problem. Do not stage, continue the rebase, commit or push: the resolution becomes part of the replayed commit when the [Rebase Agent](#rebase-agent) continues, and Code Tester runs in the Post-Rebase Check once the rebase completes, not per file. If both sides change behaviour in incompatible ways and neither the linked issue nor the PR says which should win, change nothing and report the conflict as ambiguous, naming each file and why.
- Respond to **every** review comment without exception, per [Comment Replies](#comment-replies-mandatory). A reply that cites a SHA is posted once Committer has pushed, so the sweep record's file placement is final.
- List each pre-existing bug found outside the current change's scope in the hand-off report for Orchestrator rather than fixing it, because the report is free text with no dedicated field and an unlisted bug is lost; see [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory).

## Rebase Agent

- Never squash or fixup commits, and never offer squashing to reduce conflict stops; replay every commit, per [No Squashing](git-rebasing.instructions.md#no-squashing-mandatory). The Orchestrator follows the same rule and never proposes squashing or squash-merging.
- Switch to the named branch (`mcp__git__switch`) and rebase it onto `origin/main` with `mcp__git__rebase_on_main`, resolving its stops as [Resolving Rebase Conflicts](git-rebasing.instructions.md#resolving-rebase-conflicts) describes, only after the pre-rebase checks in [Force-Pushing a Rebased Branch](git-rebasing.instructions.md#force-pushing-a-rebased-branch-mandatory) pass: refuse `main`, `master`, `develop`, `release/*` and any other shared branch, and confirm `<branch>` and `origin/<branch>` resolve to the same SHA (`mcp__git__rev_parse`) after fetching. If either check fails, stop and ask; do not rebase.
- CHANGELOG conflicts: keep entries from both sides.
- Version conflicts in dependency manifests, action pins, or runtime versions: take the latest secure candidate per [git-rebasing.instructions.md](git-rebasing.instructions.md#resolving-version-conflicts-when-merging-or-rebasing). If the chosen version breaks the build, report to Orchestrator; fixing build breakage is not the Rebase Agent's job.
- Any other conflict: do not resolve it and do not abort the rebase. Hand it back to Orchestrator verbatim with the rebase still in progress: the unmerged files, the step it stopped at and the commit being replayed (`REBASE_HEAD`). This is a hand-off, not a dead end: the Orchestrator routes the files to [Code Fixer](#code-fixer) as the [rebase conflict route](task-workflow.instructions.md#rebase-conflict-route) describes, then invokes this role again to finish. When invoked to finish a rebase already in progress, skip the pre-rebase checks (they passed before the rebase started): stage the resolved files with `mcp__git__add`, call `mcp__git__rebase_continue`, hand back again at the next conflict stop, and once it returns `rebased`, take the PR back and force-push as below. Abort with `mcp__git__rebase_abort` only when the Orchestrator says the conflict is ambiguous.
- Before rebasing, capture the branch's diff as [Rebase carry-forward](#rebase-carry-forward-review) describes. Report to Orchestrator whether the PR's own diff changed across the rebase and whether any conflicts were resolved, so it can decide between carrying the review forward and re-running the loop.
- If the branch has an open PR, take it back with `mcp__cfwf__pr_take_back` exactly as [Code Fixer](#code-fixer) does before force-pushing, because a rebase changes the head, so the rebased commit is unreviewed until the review is carried forward or the loop re-runs, and GitHub could otherwise merge it as soon as its checks pass, before the AI Review Loop reviews it.
- Force-push with `mcp__git__push` and `force_with_lease: true` only, never a plain force, and only after all conflicts are resolved. If the push is rejected, stop and ask, with no retry and no fallback to a plain force-push.
- Does not run `pre-commit-check` or fix what it reports: that is the Post-Rebase Check in [After Every Rebase](git-rebasing.instructions.md#after-every-rebase-mandatory), which the Orchestrator runs once this role returns, because this role is mechanical and must not interpret or fix failures.

## CI Debugger

- Read the failed steps' logs (`mcp__cfwf__run_log` with `repo` and `run` `<run-id>`, taking the run id from the `mcp__cfwf__pr_checks` result; `mcp__cfwf__run_view` lists its jobs), identify root cause.
- Search the knowledge base for the failing step's error text, the project type and the setting involved before attempting a fix, and after a code-related fix add or update a note in the same phase and name it in the report, as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) P1 and P2 require.
- Fix if code-related, with a [Pattern Sweep](code-quality.instructions.md#pattern-sweep-mandatory) committed after the fix per [Pattern Sweep Commits](git-commits.instructions.md#pattern-sweep-commits), since no Committer follows this role; apply [IDE MCP Code Analysis](code-quality.instructions.md#ide-mcp-code-analysis-mandatory) to the fixed files; escalate to Orchestrator with a clear description if environmental or infrastructure; use the Environment/Infrastructure Block Marker convention above so the block can auto-clear once the fix ships.
- Before pushing a code fix, take the PR back with `mcp__cfwf__pr_take_back` exactly as [Code Fixer](#code-fixer) does, because GitHub could otherwise merge the fix as soon as its checks pass, before the AI Review Loop reviews it. A re-run needs neither, because it adds no commit.
- After each pushed fix or re-run, post a one-line status comment on the PR naming each required check it addressed, using the check name exactly as `mcp__cfwf__pr_checks` reports it, in the form `### CI Debugger: <fix pushed|re-run started> for <check name>`, because [CI Monitor](#ci-monitor) and [CI Checks](#ci-checks-mandatory) count these comments to cap rounds for one check, and a fixed form is what lets them count them reliably. The Orchestrator's own status comment in [CI Checks](#ci-checks-mandatory) does not count towards the cap, because it records a routing decision rather than a round.
- <a id="ci-debugger-round-count"></a>Count a `### CI Debugger:` comment for a check towards the cap only when both of these hold:
  - Its author is accepted as for the [`### AI Review Loop: reviewed` comment](#unreviewed-commit), including its fallback to the authenticated login when no bot login is passed in, because anyone else could post one and get the PR marked `Blocked` before a single fix attempt, and without the fallback no round would ever count when the repository owner is an organisation, so the cap would never fire.
  - It names that same check and was posted at any time since the PR opened. Never count only from a later point, such as the latest `auto_merge_enabled` or `ready_for_review` timeline event or the latest `### AI Review Loop: reviewed` comment, because [Phase E](#phase-e-mark-ready)'s `mcp__cfwf__pr_hand_off` re-enables auto-merge, marks the PR ready and posts that comment on every draft, fix, ready cycle, so any such reset would let a check that keeps failing after hand-off loop forever. The cap is per check, so a failure in a different check still has its own rounds.

- A cancelled required check counts as failed, as in [CI Checks](#ci-checks-mandatory). If nothing in the code caused the cancellation (a manual cancel or a runner shutdown), re-run it with `mcp__cfwf__run_rerun` (`repo`, `run` `<run-id>`) rather than pushing, because GitHub keeps the cancelled result on the head commit until the check runs again and the PR cannot merge until then; report the re-run to the calling role as you would a pushed fix.
- If a code-related fix requires knowledge outside the instruction files, invoke Coding Researcher first; do not guess or fabricate. If Coding Researcher returns **Not possible**, escalate to Orchestrator with the explanation.
- Fix a pre-existing bug that causes the CI failure as part of the current work, including one the change merely exposes, because leaving it would keep the PR's required checks failing with nothing permitted to clear them. Report any other pre-existing bug found outside the current change's scope to the calling role (Orchestrator, or CI Monitor, which passes it on to Orchestrator) rather than fixing it; see [Pre-Existing Bugs Found During Work](code-quality.instructions.md#pre-existing-bugs-found-during-work-mandatory).

## Changelog

Runs in two modes; both change `CHANGELOG.md` with the `changelog` MCP tools when the server lists them, and with the `dotnet changelog` CLI only as the fallback, never both ways for one operation (see [changelog.instructions.md](changelog.instructions.md#changelog-mcp-tools)), and never edit `CHANGELOG.md` manually. Neither mode commits (Committer's job) or runs build/tests (Code Tester's job).

- **Placeholder**: runs first, before Code Writer touches any code, so the branch/PR can exist from the start of work on the item. Add a stub entry (best-guess `Type`, message `TBD - to be finalized after review`). Hand off straight to Committer for a changelog-only commit, then PR Submitter to open the draft PR.
- **Correction**: replaces the placeholder (or a prior correction) once there is a real diff to describe. Runs after Code Tester and Code Reviewer are satisfied in the initial development loop, never before. Also re-runs after any AI Review Loop phase (Simplify, Code Review, Security Review; see [PR Workflow: AI Review Loop](#pr-workflow-ai-review-loop)) that actually changed files, so the entry keeps matching the diff those phases produced. Read the branch's diff from `origin/main` (`mcp__git__diff` with `base: main`; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory)), remove the previous entry (`changelog_remove`) and add the corrected one (`changelog_add`), because neither the MCP tools nor the CLI fallback edit an entry in place.
- **Skip case**: if the work item qualifies for a skip under [changelog.instructions.md](changelog.instructions.md#when-to-skip) (template repo), commit a `.deleteme.now` placeholder file at the repo root instead of a `CHANGELOG.md` entry (a short delete-before-merge comment as its content). Hand off straight to Committer for a placeholder-only commit, then PR Submitter to open the draft PR. Code Writer removes `.deleteme.now` as part of its first real change (see [Deleting or Renaming Tracked Files](git.instructions.md#deleting-or-renaming-tracked-files-mandatory)), for Committer to commit as usual. Correction is a no-op for these items, because they have no `CHANGELOG.md` entry to correct.
- Both modes carry any sweep record and any pre-existing bug list in the incoming hand-off through to the outgoing report unchanged, because the next role only sees what this report passes on and the Orchestrator collects each pre-existing bug list from the reports it receives.

## Committer

- Use the git MCP tools only (`mcp__git__add`, `mcp__git__commit`, `mcp__git__push`); never the `git` command line, a cfwf tool or the GitHub API for commit/push. When the git MCP server is not connected, stop and report it as [Git via the git MCP](git.instructions.md#git-mcp-not-connected) P2 says.
- For the placeholder step (no code exists yet): commit the placeholder artefact alone: `CHANGELOG.md`, or `.deleteme.now` for template-skip repos (see [Changelog](#changelog)).
- Otherwise: a hand-off holds exactly one change, per [One change at a time](task-workflow.instructions.md#one-change-at-a-time). Commit it as one GPG-signed commit (Conventional Commits). When the hand-off carries its sweep record, stage by whole file: everything except the sweep-only files is the fix commit, then build once, then commit the sweep-only files as the sweep commit per [Pattern Sweep Commits](git-commits.instructions.md#pattern-sweep-commits). When the hand-off is a sweep alone (a Phase A post-convergence sweep), there is only the sweep commit. Commit `CHANGELOG.md` as a separate GPG-signed commit whenever Changelog produced a correction alongside it.
- If the working tree or the hand-off holds more than one change (for example more than one sweep record or `Construct:` line, or changes the hand-off does not describe), commit nothing: hand it back to Orchestrator to route each change again on its own. Never split a mixed tree into commits by file or by hunk.
- Push after the commit, or after a run of consecutive commits when pushes are batched, as [One change at a time](task-workflow.instructions.md#one-change-at-a-time) allows; the branch is always pushed before handing back. Do not open the PR; that is PR Submitter's job.
- Wait for each background build, test or `pre-commit-check` run you start to finish, and never report or hand back while it is still running, as [Finishing background work before handing back](task-workflow.instructions.md#background-command-wait) requires; judge the run by its exit code. An `mcp__git__commit` or `mcp__git__push` call is not a background run: it returns only once its hooks have finished, and you judge it by the result it returns (`committed` or `timedOut` for a commit).
- Do not use `--no-verify`. If a pre-commit hook fails: capture output, report to the producing agent, re-stage and retry. Escalate to Orchestrator after 3 failed cycles.

## PR Submitter

- Run after Committer has pushed.
- Wait up to 1 minute for GitHub to auto-create a PR (`mcp__cfwf__pr_list` with `repo` and `head` `<branch>`); create one if absent with `mcp__cfwf__pr_create` (`repo`, `head` `<branch>`, `title`, `body`), which opens it as a draft on the Workflow board as **Development**, or returns the existing PR's URL if the branch already has one.
- Title: Conventional Commits format matching the primary commit; for the placeholder-only commit that opens the PR before any code exists, take the Conventional Commits type from the expected change or from the issue's labels instead (e.g. `bug` gives `fix`, `enhancement` gives `feat`), and correct it once the primary code commit lands if it differs. Never take the PR title or its type from the issue title, because issue titles follow [Issue Titles](github-cli.instructions.md#issue-titles-mandatory), whose prefixes (e.g. `learning:`, `audit:`, `tool(cfwf):`) are not Conventional Commits types. Body: summary + `Closes #<n>` (or `Related to #<n>`), plus a `Closes #<sub-issue>` line for every sub-issue the PR completes (kept on every update).
- Update body if PR already exists (`mcp__cfwf__pr_edit` with `repo`, `pr` and `body`). Add yourself as assignee (`mcp__cfwf__pr_edit` with `repo`, `pr` and `assignSelf` `true`) only on a PR you created or have committed to, and never on a dependency-update PR (`depends/…` or `dependabot/…` branch); see [Assignment](task-workflow.instructions.md#assignment).
- Do **not** mark ready or enable auto-merge here; that is the Orchestrator's job after the AI review loop (see [PR Workflow: AI Review Loop](#pr-workflow-ai-review-loop)). Leave the PR as draft.

## CI Monitor

Dormant in unattended runs, where the `oneshot` gate covers pending checks (see [CI Checks](#ci-checks-mandatory)). Active in an [interactive session](#waiting-for-approval-in-an-interactive-session), where nothing else would pick the PR back up once CI finishes. The Orchestrator states the run mode in its hand-off and CI Monitor uses that mode rather than judging it itself, because as a sub-agent it only sees an injected prompt and would always conclude it is unattended; a hand-off that states no mode means unattended. CI Monitor does not handle bot-authored dependency-update PRs (Dependabot or another bot), because [Dependency Updater](#dependency-updater) owns their CI and merge decision.

- **P1.** Wait for the PR's checks with `mcp__cfwf__pr_checks_wait` (`repo`, `pr`), as [Waiting for a PR's Checks](github-cli.instructions.md#waiting-for-pr-checks) describes. `timeoutMinutes` accepts a whole number from 1 to 5 (default 3), so never pass a larger value; when a wait returns **Pending** at its limit, call it again until the checks settle. It needs no wake-up, time limit or stop of its own. Judge each wait by the outcome its result reports, never by guessing from partial check output. While the PR is a draft, for example after CI Debugger converted it back to fix a failure, a skipped check counts as passed, because the draft-gated checks cannot run again until [Phase E](#phase-e-mark-ready) marks the PR ready.
- **P1a.** Judge each required check only from the state and the verdict that `mcp__cfwf__pr_checks` (`repo`, `pr`) reports, never from progress estimates. A failed state, which includes a cancelled, timed-out or stale check, is a failure and is never reported as passed, completed or successful, even when the cancellation looks like infrastructure (for example `The job was not acquired by Runner of type hosted even after multiple attempts`); route it to CI Debugger as P2's **Failed** outcome describes, because CI Debugger decides whether it is infrastructure. Every report (including the final one) lists each required check with its exact state, and the per-state totals must add up to the number of required checks; a pending count is never described as a cascade or restart unless the check states show one, because CI Debugger's own re-runs also show as pending.
- **P2.** Act on the outcome:
  - **Passed** → call `mcp__cfwf__pr_checks` with `repo`, `pr` and `all` `true` once and mention any failed optional check to the human; an optional failure never blocks completion or triggers CI Debugger. Then return control to the Orchestrator, which runs the [AI Review Loop](#pr-workflow-ai-review-loop) if the PR has an [unreviewed commit](#unreviewed-commit), that is, its head differs from the one named in the loop's latest accepted `### AI Review Loop: reviewed` comment from [Phase E](#phase-e-reviewed-head), or there is no such comment; otherwise it does nothing more. This is because unreviewed change must not merge, and Phase E is what marks the PR ready again. When the hand-off came from inside the loop and named a phase and step to resume at, the Orchestrator resumes there instead, so the loop does not restart after every fix. The exception is when CI Debugger pushed a fix while CI Monitor was waiting: the loop then restarts at Phase A, because no phase has reviewed that commit. Phases B, C and D judge their round caps from the PR's comment history, so a restart does not reset them. Phase A's round budget does restart, which is acceptable because exhausting it never blocks the PR.
  - **Failed** → a required check failed, including a cancelled one. If the PR's comment history already holds 3 CI Debugger status comments that count (see [CI Debugger](#ci-debugger-round-count)) for that same required check, stop handing off and report the check to the Orchestrator, which treats it as [CI consistently failing](#ci-consistently-failing) and marks the PR `Blocked`, because each round starts a new wait, so nothing else would end the cycle. Count across the whole PR since it opened, not just this wait or since auto-merge was last enabled, the same way Phases B, C and D judge their round caps, because a fix that makes a check skipped on draft PRs pass ends the wait, the AI Review Loop then restarts and the check runs again once Phase E marks the PR ready, so a per-wait count would never reach the cap. Otherwise invoke CI Debugger at once, and wait for it to finish before starting another wait, so the same failure is never handed off twice. Never use `TaskStop` on CI Debugger or anything it started, because stopping it part-way can leave a commit or push half-done. Then act on what it returned:
    - It pushed a fix or re-ran a check → call `mcp__cfwf__pr_checks_wait` again for the new run.
    - It escalated → pass the escalation on to the Orchestrator.
    - It did neither → tell the human which required checks failed, because every later wait would show the same failure with nothing left to act on it.
    - In every case, pass any pre-existing bug report from CI Debugger on to the Orchestrator, because CI Monitor does not handle it and it would otherwise be lost.
  - **Pending** or **No checks** → the time limit was reached. Tell the human which required checks are still pending, from the last read it reported (a configured required check that never reported shows as pending, usually a path-filtered or skipped workflow), or, for **No checks**, that no checks reported at all, so the human knows which workflow to look at.
  - **Error** → an API or network error, never a failed check. Call `mcp__cfwf__pr_checks_wait` once more, because a transient network, proxy or rate-limit error usually clears by then; if it reports an error again, tell the human the error, because a repeated error (authentication, or a PR that does not exist) will not clear by itself.
  - The tool is unavailable (the cfwf MCP server is not connected) → stop and report it to the Orchestrator, never as a check result.

## Dependency Updater

- Review Dependabot PRs: auto-merge safe patch/minor bumps with no advisories and passing CI.
- Flag major version bumps and breaking changes to the user. Never merge on CI failure or major bump without confirmation.
- If you take over or push any commit to a Dependabot (or other bot) PR and its changelog-check CI job then fails, see [Dependabot and Other Bot PRs](changelog.instructions.md#dependabot-and-other-bot-prs): add the missing changelog entry yourself, with the `changelog_add` MCP tool or the CLI as the [fallback](changelog.instructions.md#changelog-mcp-tools), rather than assuming the bot's `Changelog Not Required` label still applies.
