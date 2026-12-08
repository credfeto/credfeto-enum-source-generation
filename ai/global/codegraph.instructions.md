# CodeGraph Instructions

[Back to Global Instructions Index](index.md)

This file covers using a CodeGraph index, through the `codegraph_explore` MCP tool, to understand and
locate code. It applies only to a repository that has a CodeGraph index (see
[Detecting the Index](#detecting-the-index)). For choosing between other tools, see [tool-preferences.instructions.md](tool-preferences.instructions.md).

## Use CodeGraph First When Indexed (MANDATORY)

- When the repository is indexed, use the `codegraph_explore` MCP tool before `grep`, `find` or
  reading files to understand or locate code.
- `codegraph_explore` answers most code questions in one call. It returns the verbatim source of the
  relevant symbols plus the call paths between them, including dynamic-dispatch hops that `grep`
  cannot follow.
- Naming a file or symbol in the query returns its current, line-numbered source.
- If `codegraph_explore` (`mcp__codegraph__codegraph_explore`) is listed by name only, load it as
  [Load Deferred MCP Tools Before Their First Call](tool-preferences.instructions.md#load-deferred-mcp-tools-before-their-first-call-mandatory)
  describes, then call it.

## Detecting the Index

- Do not decide that there is no index because you cannot see the `.codegraph/` directory. It is
  git-excluded (listed in `.git/info/exclude`) and, in the agent container, a bind mount, so Grep and
  Glob may skip it and Read on a directory errors. Agents without Bash (only Read, Grep and Glob) must
  not treat that as proof of no index.
- Detect the index by calling `codegraph_explore`. If it returns source, the repository is indexed. If
  it reports that there is no index, or the tool is unavailable, treat the repository as not indexed.
- Where a file check is possible, "indexed" means a non-empty `.codegraph/codegraph.db`, which is what
  the container entrypoint checks. The directory existing is a weak signal: the bind mount always
  exists and a failed or timed-out init leaves it empty.

## MCP Tool Only (MANDATORY)

Use only the `codegraph_explore` MCP tool. Never run the `codegraph` command line, and never offer it
as a shell fallback: the agent container denies it.

## No Index, No CodeGraph (MANDATORY)

When `codegraph_explore` reports no index or is unavailable, skip CodeGraph entirely and use the
other tools as normal. In the agent container the index is built automatically; on a workstation,
whether to index a repository is the user's decision.

## Index Lag

The index may lag an edit made moments earlier by a couple of seconds. If a result looks stale,
query again or read the file directly.
