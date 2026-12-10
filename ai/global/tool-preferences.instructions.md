# Tool Preference Instructions

[Back to Global Instructions Index](index.md)

This file covers which tool to reach for when more than one could technically do the job - a
built-in Claude Code tool over an equivalent Bash command, or one Bash command over another. This
is distinct from [claude-hooks.instructions.md](claude-hooks.instructions.md), which covers how to
interpret a hook *denial* once a tool call has already been made; the rules here are about the
choice made before that call happens.

## Prefer Glob Over find for Simple File Listing (MANDATORY)

Use the `Glob` tool, not `find`, to list files matching a name/path pattern inside the workspace - it
is read-only by construction, always available, and does not go through the Bash-command hook chain
at all. Reach for `find` only when the need is something `Glob` cannot express: ownership/permission
predicates (`-user`, `-group`, `-perm`), time predicates (`-mtime`, `-newer`), or `-exec`.

## Exclude Secret-Bearing Files From Repo Searches (MANDATORY)

`.env`, `.env.*`, `*.env`, `.database`, any `.claude/` directory, and any file local instructions mark
as secret-bearing hold credentials or private configuration. Never let a repository-wide search read
them, whether via Bash or a built-in tool:

- `grep`/`rg`: add `--exclude='.env' --exclude='.env.*' --exclude='*.env' --exclude='.database' --exclude-dir='.claude'`
  (rg: `-g '!.env*' -g '!*.env' -g '!.database' -g '!.claude/'`).
- `find`: add `-not -path '*/.claude/*' -not -name '.env*' -not -name '*.env' -not -name '.database'`.
- `Glob`/`Grep` tools: use a pattern that cannot match them, or filter the result before reading any file.
- Never `cat`, `Read`, or print one of these files; if a value from it is genuinely needed, ask the user
  to run the command themselves.

The pre-execution deny hooks are the backstop for this rule, not the first line of defence: a denied
search means the command was written wrongly, not that the hook is over-strict.

## Load Deferred MCP Tools Before Their First Call (MANDATORY)

Some sessions list MCP tools (`mcp__<server>__<tool>`) by name only and load a tool's parameters on
request. A tool listed that way is available, not missing:

- Before the first call to such a tool in a session, load its schema by its exact name through the
  tool-search tool. One load covers the rest of the session; do not load it again.
- Load every tool you expect to use from one server in a single search, not one at a time.
- Never call an MCP tool with empty or guessed arguments to discover its parameters; load its schema
  instead.

## Prefer `cfwf` or a Local Clone Over Fetching GitHub URLs (MANDATORY)

When looking up content that lives on GitHub - a file, PR, issue, diff, commit, release, or repo
metadata - do not fetch a `github.com`, `raw.githubusercontent.com`, or other `*.githubusercontent.com`
URL (e.g. via `WebFetch`). Instead:

- If the repo is already cloned locally, read the file directly (e.g. the `Read`/`Glob`/`Grep` tools)
  rather than going over the network at all.
- Otherwise, use the `cfwf` MCP tool that covers it (`mcp__cfwf__pr_view`, `mcp__cfwf__pr_diff`,
  `mcp__cfwf__issue_view`, `mcp__cfwf__repo_view`, `mcp__cfwf__release_view`, etc.); see
  [github-cli.instructions.md](github-cli.instructions.md) for each tool's arguments and proxy handling.

This keeps lookups authenticated, respects the configured API proxy, and avoids relying on
public URL access the account may not actually have.
