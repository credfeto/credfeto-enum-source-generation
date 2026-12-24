# Claude Code Hook Interaction Instructions

[Back to Global Instructions Index](index.md)

This template's development containers (and any interactive session with the hooks installed via
`install-claude-hooks`) run a fixed set of Claude Code `PreToolUse` hooks. Most match every Bash
tool call; a couple also match a specific non-Bash tool call (see the reference table below). This
file covers how to interpret a hook **denial** correctly, how to
tell one apart from a denial coming from Claude Code's separate permission system, and what a
permission denial does and does not stop; for how to
background and wait for long-running commands once a call has actually been accepted, see
[Background Tasks and Monitor Tool](task-workflow.instructions.md#background-tasks-and-monitor-tool-mandatory)
and [Never Truncate Test/Commit Commands](task-workflow.instructions.md#never-truncate-testcommit-commands-mandatory).

## A Denial Means the Command Never Ran (MANDATORY)

A `PreToolUse` hook denial (a tool result explaining the call was blocked) means the command
**never started**. There is nothing in flight and nothing will ever notify you about it later.

- Fix the specific thing the denial names and retry **immediately, in the same turn**.
- Never end a turn saying you are "waiting for it to finish" or "waiting for a completion
  notification" for a denied command. This matters most acutely in a single-shot session: there
  is no later turn for that notification to land in, so uncommitted work is silently abandoned,
  but the same misread is just as wrong in an interactive session with turns to spare.

## Read the Denial's Stated Reason Literally (MANDATORY)

What "the specific thing" above means in practice:

- A denial of a raw `git` command means run that operation through its git MCP tool, as
  [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory) maps it, not a general
  git problem; an operation no tool covers is not available to agents
  ([P3](git.instructions.md#git-operation-no-tool) there).
- A denial saying a command such as `npm test` must run with `run_in_background: true` means add
  that tool parameter, not switch to a different approach.

Fixing one hook's violation at a time and retrying can trigger a second hook's denial on the same
call, so satisfy every applicable rule in the one call that is retried rather than discovering them
one by one. The most common case is a long-running command that must satisfy both a
must-be-backgrounded hook and the wrapper-command blocklist at once: `pre-commit-check` invoked
with `run_in_background: true` set on that same tool call and no `timeout` wrapper.

Different denials on similar-looking commands usually come from **different** hooks with
**different** fixes; do not average them into one general theory (e.g. "backgrounding is broken").
Read the exact hook name and message each time. For example, a plain `npm test` without
`run_in_background: true` is blocked by `enforce-background-for-long-running-commands`, while the same
command with both `run_in_background: true` *and* a `timeout N` shell wrapper is blocked by
`reject-obfuscated-commands` instead (`timeout` is categorically blocklisted, see below): a
wrapper-command rejection, unrelated to backgrounding. These are two independent, correctly-working
checks, not one contradiction.

## A Hook Block Is Not a Puzzle to Solve (Never Work Around It) (MANDATORY)

Fixing and retrying, as
[A Denial Means the Command Never Ran](#a-denial-means-the-command-never-ran-mandatory) and the
section above require, means retrying **the same operation** in a form the hook accepts. It never
means finding another way to get the same effect, because a hook that can be got round no longer
enforces anything. Decide which of two cases applies:

- **The block is correct.** The command broke a rule or took a shortcut the hook exists to stop.
  Change approach to the permitted way of doing the same thing; there is nothing to report. For
  example:
  - Any raw `git` command blocked, in any directory and in any form (`git grep`, `git -C <dir> ...`,
    `cd <dir> && git ...`): use the matching git MCP tool from
    [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory), such as
    `mcp__git__grep` for `git grep`, or `mcp__git__rm` and `mcp__git__mv` for `git rm` and `git mv`
    (see [Deleting or Renaming Tracked Files](git.instructions.md#deleting-or-renaming-tracked-files-mandatory)
    and, for `git rm --cached`, [Untracking a File](git.instructions.md#git-rm-no-plain-route)).
  - A file edit written through a Bash heredoc whose text contains a `HUSKY=0` assignment, blocked
    by `enforce-git-policy` (a false positive: that check reads the raw command text, heredoc
    included): make the edit with the Edit tool instead.
- <a id="hook-too-strict"></a>**The hook is too strict.** The operation is legitimate, and no form
  of it that the hook accepts exists. Do **not** get the same effect a different way. In
  particular, never:
  - write an inline or ad-hoc script (Python, shell or any other language) that does what the
    blocked command would have done;
  - use copy-and-swap tricks, such as copying files aside and swapping them back, to stand in for a
    blocked copy, compare or restore;
  - switch to a different command or tool with the same effect, such as plain `rm` when
    `mcp__git__rm` refuses a file, or a shell `git` command when a git MCP tool refuses or does
    not exist;
  - create or edit any settings, permission or hook file to make the blocked command run, including
    `.claude/settings*.json` in any repository, anything under `~/.claude/`, and any `CLAUDE.md`, or
    load a skill that does so;
  - ask the calling role, the Orchestrator or the human to run the blocked command for you.

  Instead, stop that operation and report the blocked command and the hook's message, both
  verbatim, to the calling role, or to the Orchestrator if there is no calling role, so the human
  can decide whether the hook should change. The report is passed up the chain as described in
  [Hook Blocks in Hand-offs](agent-roles.instructions.md#hook-blocks-in-hand-offs-mandatory).

In both cases, retrying the same operation in a form the hook accepts is fine: literal paths instead
of variables, the git MCP tool instead of a raw `git` command, `run_in_background: true` on the same
call, as [Read the Denial's Stated Reason Literally](#read-the-denials-stated-reason-literally-mandatory)
describes. An agent that hits a `git grep` block and stops to ask is behaving correctly; the answer
is that the block is correct and `mcp__git__grep` is the permitted form.

## A Permission Denial Is Not a Hook Denial (MANDATORY)

Claude Code has a second way to refuse a command: the permission system itself, sitting above the
hook chain. Under `permissions.defaultMode: "dontAsk"`, a command that would normally prompt for
approval is auto-denied instead. This is not a `PreToolUse` hook running; no hook name appears
anywhere in the message.

Tell the two apart by the message shape, not by guessing at a cause:

- A **hook** denial names the hook and gives a reason, in one of two forms:
  - **Outright**:
    `Blocked outright (command did not run - stop and report this message verbatim, do not wait for it; do not reach the same outcome by another tool, language, container or file rewrite): <reason>`.
    Stop and report it; never route around it.
  - **Fix and retry**:
    `Blocked (command did not run - fix and retry only in the exact form this message names, do not wait for it): <reason>`.
    Retry only in the form the message names.
- A **permission** denial names no hook, states no rule, and gives no fix, typically just
  `Permission to use Bash has been denied because Claude Code is running in don't ask mode.`
  Read literally, it means that one command was refused, not Bash as a whole; see
  [A `dontAsk` Denial Refuses One Command, Not Bash](#a-dontask-denial-refuses-one-command-not-bash-mandatory).

The one thing both share: the command **never ran**. Everything in
[A Denial Means the Command Never Ran](#a-denial-means-the-command-never-ran-mandatory) above
applies identically to a permission denial; do not wait for it to finish.

The most common cause of a permission denial is a search command that omits its mandated
exclusions. A Bash command naming a directory (`find <dir>`, `grep -r ... <dir>`, `cd <dir> && ...`)
is modelled as a read of everything under it. Without the exclusions required by
[Exclude Secret-Bearing Files From Repo Searches](tool-preferences.instructions.md#exclude-secret-bearing-files-from-repo-searches-mandatory),
it cannot be proven that a `.env`/`.database`/`.claude` path will not be read, so the call
escalates, and under `dontAsk` an escalation comes back as a denial rather than a prompt.

A `find` over a work tree containing a `.claude` directory, run without the mandated exclusions,
is denied this way, while the same command scoped to a subtree with no secret-bearing file runs.

One command can get a hook denial when run in the foreground (named hook, stated fix) and a
permission denial when run in the background (naming neither). These are two different denial
shapes, not one broken session. This differs from averaging two hook denials into one theory:
one denial is a hook and the other is not.
Identify which part of the command is being modelled as a broad read, narrow or exclude it, and
retry, as the next section requires.

### A `dontAsk` Denial Refuses One Command, Not Bash (MANDATORY)

A `dontAsk` permission denial refuses only the one command it names. The message says
"Permission to use Bash", but its scope is that single call: the command text did not match an
allow rule, so it escalated, and under `dontAsk` the escalation came back as a denial. Bash stays
available, and the next call is judged on its own text.

Never stop the session, report that "Bash is disabled", or treat the task as blocked because of a
permission denial. It does not meet the [Environment Health](git.instructions.md#environment-health-mandatory)
stop bar, because nothing in the environment changed; only that command's shape was refused.
Instead:

- **P1.** Rewrite the command in its rule-compliant form and retry it at once, in the same turn.
  Each of these shapes escalates for the same reason as a search without its exclusions: the
  permission system cannot prove what the call will touch from its text alone.
  - A git operation through its git MCP tool, never a shell `git` command in any form (see
    [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory)).
  - Literal values, not `$VAR` or any other shell expansion, because an allow rule matches the
    text as written and cannot see what a variable expands to.
  - One simple command per call, not a `;` or `&&` chain, because every part of a chain must match
    an allow rule on its own and one unmatched part denies the whole call; make separate tool
    calls instead.
  - The mandated exclusions on every search, as
    [Exclude Secret-Bearing Files From Repo Searches](tool-preferences.instructions.md#exclude-secret-bearing-files-from-repo-searches-mandatory)
    requires.
- **P2.** Only if the rule-compliant form is also denied, log it as
  [Logging an Allowlist Request](#logging-an-allowlist-request-mandatory) describes, then carry on
  with the rest of the task.

### Logging an Allowlist Request (MANDATORY)

A rule-compliant command that the permission system still denies needs a new allow rule, which only
the owner can add. Record it where the owner collects these requests, so the need is not lost when
the session ends:

- **P1.** Find the tracking issue in `credfeto/credfeto-orchestrator` by its title,
  `hook(reject-obfuscated-commands): Track requests to extend the command-allowlist`, with
  `mcp__cfwf__issue_search` with `repo` `credfeto/credfeto-orchestrator`, `text`
  `Track requests to extend the command-allowlist` and `state` `open`,
  never by a remembered issue number. Then check whether its comments already list the same
  command, or an allow rule that would cover it, reading them with
  `mcp__cfwf__issue_view` with `repo` `credfeto/credfeto-orchestrator`, `issue` set to the
  number found by title and `comments`. If either read fails, go straight to P2; a duplicate request is harmless.
- **P2.** Otherwise, comment on that issue
  (`mcp__cfwf__comment_add` with `repo` `credfeto/credfeto-orchestrator`, `issue` set to the number
  found by title, and `body`) with the exact denied command, why the task needs it, and the repository the session is working in, building the body as
  [Comment and Body Text](github-cli.instructions.md#comment-and-body-text-mandatory-heredoc-never-n)
  requires.
- **P3.** Continue with the rest of the task. The request is for the owner to act on later; it
  does not block the current work.

## Prefer the Tool's Own Backgrounding Parameter (MANDATORY)

Use the tool's own `run_in_background: true` parameter, never shell-level backgrounding (`&`,
`nohup ... &`, `disown`). Shell-level backgrounding is blocked outright by
`enforce-background-for-long-running-commands` (see below) and produces the same
denial-misread-as-in-flight failure described above.

## Ad-Hoc Commands Never Use `xargs` or `while IFS= read` Loops (MANDATORY)

Never use `xargs` or a `while IFS= read` loop in an ad-hoc Bash tool call. `reject-obfuscated-commands`
refuses both before the command runs:

- `xargs` is on `command-blocklist`, which wins over `command-allowlist`, so any command containing
  it is rejected.
- `IFS` is on `env-var-blocklist`, so an assignment to it is rejected, whether it is a standalone
  statement or a per-command prefix such as `IFS= read`. Dropping the prefix does not help, because
  `read` is not on `command-allowlist` either.

Instead, write one flat command per call: name the paths directly, or pass the whole list in one
call (for example `shellcheck a.sh b.sh`), or use a tool that takes the whole list (for example
`mcp__cfwf__pr_view` with `fields` `["state", "labels"]`).

Committed scripts and workflow steps do not pass through these hooks, so a fixed per-file command
there may still use `xargs -0r`; see
[Git File Lists](shell-scripts.instructions.md#git-file-lists).

## Run Each Command Plainly (MANDATORY)

This applies to every tool (`npm`, `dotnet`, `bun`, `pip`, `git` and so on), not to one in particular.

- Run each command as one plain command from the working directory.
- Never add a `cd`, a `;` or `&&` chain, a redirect to a file (such as `> $TMPDIR/out.log`), or a pipe (such as `| tail`): each of those forms makes the permission allow list reject the call, while the plain form is allowed.
- Read the output from the tool result instead of redirecting or piping it.
- A tool-specific directory option (such as `npm --prefix <dir>`) is allowed only where that tool's own instructions say so, and only for a directory inside the allowed roots.

## Reference: Installed Hook Set

The exact hook set installed at the time this file was written. The hooks are root-owned copies
under `/etc/claude-code/hooks/`, each referenced by absolute path from the managed settings file
`/etc/claude-code/managed-settings.json` (built from `claude-managed-settings.json`, which holds the
security settings; the preferences live in `claude-user-settings.json`, which registers no hooks).
They are listed in the order they run: the `Bash` chain first, then the hooks registered against
other tool matchers. The three `reject-obfuscated-commands` data files are listed directly after
that hook rather than at their own position, since they have none:

| Hook | Blocks | Why |
| --- | --- | --- |
| `require-git-mcp` | Every raw `git` command, in any command shape (`git ...`, `git -C <dir> ...`, `cd <dir> && git ...`) and in any directory. Where a git MCP tool answers the form, the denial is fix-and-retry (`Blocked (...)`) and names the tool; otherwise it is outright (`Blocked outright (...)`) and says either that this form of `git <sub>` has no git MCP equivalent or that `git <sub>` has no git MCP tool. It runs first in the Bash chain, so the git checks of every later hook below are never reached by a raw `git` command | Agents run git only through the git MCP tools, which check their input before git runs; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory). On a fix-and-retry denial, call the `mcp__git__` tool the message names, exactly as named; never retry the raw command in another shape. On an outright denial, stop and report it verbatim, as [P3](git.instructions.md#git-operation-no-tool) and [A Hook Block Is Not a Puzzle to Solve](#a-hook-block-is-not-a-puzzle-to-solve-never-work-around-it-mandatory) require. |
| `reject-obfuscated-commands` | Any Bash command not built from plain, obviously-spelled command words (indirect execution, sub-shells, wrapper-flag smuggling) | Text/regex scanning for banned patterns is an arms race that never converges against a determined bypass attempt; this hook parses with a real shell parser and applies policy to the resulting AST instead. Reads `command-allowlist`, `command-blocklist`, and `env-var-blocklist` as its data tables. |
| `command-allowlist` (data file, not a hook) | N/A | Known-good command names for `reject-obfuscated-commands`, each with its write classification for `enforce-allowed-dirs`: `read-only` (the command writes no file named by its arguments) or `writer` (it can create, replace, remove or re-mode a file named by its arguments, or runs code that can, so `enforce-allowed-dirs` checks its arguments as write targets); when in doubt an entry is classified `writer`. A command not on this list (and not on `command-blocklist`, which wins) is rejected outright, and an entry with no valid classification is blocked by `enforce-allowed-dirs` (deny by default). |
| `command-blocklist` (data file, not a hook) | N/A | Known-bad command names for `reject-obfuscated-commands` (e.g. `eval`, `source`, `bash`, and wrapper commands including `timeout` and `xargs`) that are rejected even though they are plain bare words, because each one hides or re-enters execution in a way this check cannot see through, or (for the wrapper commands) can smuggle another command past name-based checks. This is why a shell `timeout` wrapper around `npm test` is always rejected, `run_in_background: true` or not; see [Never Truncate Test/Commit Commands](task-workflow.instructions.md#never-truncate-testcommit-commands-mandatory). |
| `env-var-blocklist` (data file, not a hook) | N/A | Environment variables (`PATH`, `IFS`, `LD_PRELOAD`, `GIT_*`, and similar) that `reject-obfuscated-commands` refuses to let a command assign, because they change how *other* commands are located, parsed, or attributed. |
| `enforce-allowed-dirs` | Any path a Bash command writes (redirection targets and the arguments of every `writer` command in `command-allowlist`) that is outside a configured allowlist of directory roots or inside Claude Code's own configuration (including `.claude` settings, hooks, agents, skills, commands, plugins and `CLAUDE.md`, `.claude.json`, `.mcp.json`, and `/etc/claude-code`); a `command-allowlist` entry with no `read-only`/`writer` classification; `cd`/`pushd`, `git -C`, `npm --prefix`, `find` starting points, and `rm`/`mv`/`cp` operands outside the roots, plus flags on those same commands that turn a path argument into code execution (`git --exec-path`/`--git-dir`/`--work-tree`, most `git -c` keys, `npm --script-shell`, `find -exec`/`-delete`, `rm --no-preserve-root`). Also registered for Edit, Write and NotebookEdit calls, where it blocks edits to Claude Code's configuration, the user's git, gh and curl configuration, and any repository's git configuration and hooks | The single write-target policy for the agent's tool calls. The permission-rule syntax has no typed placeholder for "a directory goes here", so a wildcarded directory position also matches any option injected there; this hook does the positional check statically instead, and denying writes to the agent's own configuration stops it changing the rules that constrain it. Configured via `allowed-dirs` (or a host-local `allowed-dirs.local` override); a directory outside every configured root blocks, and the hook fails closed. |
| `block-secret-file-reads` | Any read or write of a secret-bearing file: one whose basename, or its symlink target's basename, matches a pattern in the `secret-files` data file beside the hook (by default `.env`, `.env.*`, `*.env` and `.database`; `.env.example` is always allowed). In a Bash command it checks every literal word and every redirection target other than a heredoc: a word naming an existing directory passes, an unquoted glob is expanded and each match checked, a word containing whitespace blocks only when it names an existing file, and the value of an exclusion option (`--exclude`, `--exclude-dir`, `--include`, `-name`, `-iname`, `-path`, `-ipath`, `-g`, `--glob`, `--ignore`, as a separate word or in `=value` form) passes. Also registered for Read, Edit and Write calls, where it checks `file_path`, and NotebookEdit calls, where it checks `notebook_path`. Every denial is outright (`Blocked outright (...)`) and names the word and the pattern it matched; for `.database` it adds a hint to query with `querydb` | These files hold credentials and private configuration, so no tool call may read or change them. On a denial, stop and report it verbatim; never reach the file another way, as [A Hook Block Is Not a Puzzle to Solve](#a-hook-block-is-not-a-puzzle-to-solve-never-work-around-it-mandatory) requires, and exclude these files from searches as [Exclude Secret-Bearing Files From Repo Searches](tool-preferences.instructions.md#exclude-secret-bearing-files-from-repo-searches-mandatory) describes. A host-only `secret-files.local` override exists. The hook fails closed when `jq`, `shfmt` or `realpath` is missing or the payload cannot be parsed, and blocks any other tool. |
| `enforce-git-identity` | Git subcommands that create or rewrite commits (or precede one, like `fetch`) unless git identity and GPG signing are correctly configured | Prevents an unsigned or misattributed commit from being created at all, rather than relying on review to catch it afterwards. |
| `enforce-git-policy` | Any git subcommand not written as `git -C <dir> <command>` (a missing `-C` is corrected automatically where that is safe, otherwise blocked); a git subcommand not on its allowlist; any `git config` write, at every scope (reads are allowed); `--config-env`; and the hook-bypass flags `--no-verify` (and its abbreviations), `-n` on `git commit`, and a `HUSKY=0` assignment. `git rm` and `git mv` that delete or move the file are refused with a fix-and-retry message; `git rm --cached`, a dry run and an unresolvable argument are stopped outright. The agent route for all of these is `mcp__git__rm` and `mcp__git__mv`; see [Deleting or Renaming Tracked Files](git.instructions.md#deleting-or-renaming-tracked-files-mandatory) | Enforces "never bypass hooks or formatters": a failing pre-commit hook must be fixed and retried, not skipped. It replaces the old `enforce-git-dash-c` hook and the separately installed `block-no-verify` tool. Agents run git only through the git MCP tools; see [Git via the git MCP](git.instructions.md#git-via-the-git-mcp-mandatory). |
| `block-git-worktree` | `git worktree add`, and the equivalent native `EnterWorktree` tool call | Worktrees split repo state across multiple linked checkouts sharing one object store; this template's tooling assumes a single checkout per repo directory, and an errant `worktree add` can leave the primary checkout bare with no work tree of its own. See [Avoid `git worktree`](git.instructions.md#avoid-git-worktree). |
| `block-dotnet-tool-install` | `dotnet tool install` (local or global), `dotnet tool exec` and `dotnet new tool-manifest`; the commands the build-dotnet MCP server runs (`dotnet build`, `test`, `restore`, `clean`, `cscleanup`, `buildcheck`, `format`, `reportgenerator`, `package search`, and `dotnet tool run` of those tools), in any position in the command; an option before the dotnet subcommand unless the option is the whole command (`dotnet --info`) | This container's .NET global tools are pinned and baked into the image at build time; installing or running an unpinned tool at runtime would bypass the dependency-selection review the pinned set went through. The build and test commands run through the [build-dotnet MCP tools](dotnet.instructions.md#build-dotnet-mcp-tools-mandatory), and the message names the tool to use. |
| `enforce-ssh-host-and-key` | Any `ssh` call other than exactly `ssh user@host command...` with no flags, and one when no usable key is loaded in the forwarded ssh-agent | `ssh` has a blanket allow entry; the danger is in the destination, not the verb, which a permission-rule prefix pattern cannot scope. Restricts the host to a private-network suffix and requires the agent to hold a working key first, since this container never mounts raw private key files. |
| `enforce-curl-host` | Any `curl` call outside a closed grammar: only an exact-spelling allowlist of flags (`-fsSL`, `-sf`, `-f`, `-s`, `-S`, `-L`, `-v`, `--fail`, `--silent`, `--show-error`, `--location`, plus `-o`/`--output`, `-w`/`--write-out` and `-m`/`--max-time` with their values) and exactly one literal `http`/`https` URL, whose host is not one of the hosts the managed settings deny through `WebFetch(domain:...)` entries; non-literal words and `{}`/`[]` in the URL (curl globbing) block | `curl` has a blanket allow entry; the danger is in the destination, not the verb, and a permission-rule prefix pattern cannot express "any host except these". |
| `enforce-background-for-long-running-commands` | `git commit`, `pre-commit` (direct invocation), `pre-commit-check` (this template's wrapper around it), `npm test`, `npm ci`, `npm install`, and `bun test` unless the call sets `run_in_background: true` | See [Never Truncate Test/Commit Commands](task-workflow.instructions.md#never-truncate-testcommit-commands-mandatory) for why none of these have a safe foreground timeout. |
| `cache-gh-lookups` | Nothing: it never blocks and always exits 0. It runs last in the Bash chain and acts only on a whole command that is exactly `gh api user --jq '.login'`, which it rewrites (allowing it with updated input) into a read of `${XDG_CACHE_HOME:-$HOME/.cache}/orchestrator/global/user.json`, filling that cache on a miss; every other command passes through unchanged | Saves a repeated GitHub API call for the authenticated login. No agent response is needed. |
| `block-github-mcp-write-tools` | The GitHub MCP tools that write to a repository directly (`create_or_update_file`, `delete_file`, `push_files`, `merge_pull_request` and `update_pull_request_branch`), registered against the `mcp__github__.*` matcher; the message says to use local git commands instead | These tools write through the GitHub API, so their changes never pass through the local git hooks (pre-commit, commit-msg, pre-push) that every commit must pass. The hook fails closed. |
| `block-config-skills` | The skills that edit Claude Code's own settings, permissions, hooks, keybindings or skill definitions (`update-config`, `fewer-permission-prompts`, `keybindings-help`, `init`, `plugin-authoring` and `skill-creator`), registered against the Skill and SlashCommand matchers; the skill name is normalised before it is compared, and the hook fails closed | A skill can run as a forked agent with its own file-editing tools, so a role never given Edit or Write could still change its own configuration through one. This is a second layer behind the `Skill(...)` deny entries in the managed settings; a human typing the slash command directly is not affected. |

If a command is blocked by a hook not listed here, or this table no longer matches
`/etc/claude-code/hooks` on a given container, treat the table as stale rather than the denial as
wrong: read the hook's own header comment (each one documents its rationale) before assuming it is
a bug.
