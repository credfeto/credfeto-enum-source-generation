# Shell Script Instructions

> Load when: any `.sh` file is present or shell script work is needed.

[Back to Global Instructions Index](index.md)

## Shebang

- Prefer `#!/bin/sh`; only use `#!/bin/bash` if bash-specific functionality is genuinely required.
- All `#!/bin/sh` scripts must pass `shellcheck` and `checkbashisms` before committing.

## Output Helpers

> Applies to **standalone shell scripts only**. GitHub Actions `run:` steps use emoji indicators; see [github-workflows.instructions.md](github-workflows.instructions.md#step-output-formatting).

Use `die`, `success`, and `info` for all user-facing output; never bare `echo` or `printf`. See [shell-scripts.examples.md](shell-scripts.examples.md) for implementations and usage examples.

- `die`: fatal error, red `✗` to stderr, exits non-zero
- `success`: completion, green `✓`
- `info`: progress/step announcement, green `→`

## AI Agent Detection

Scripts that behave differently when invoked by an AI agent must use the standard `is_ai_agent` helper; see [shell-scripts.examples.md](shell-scripts.examples.md).

## Git File Lists

Read git file lists NUL-separated per [File Names and Git File Lists](git.instructions.md#file-names-and-git-file-lists-mandatory):

- In a committed script or workflow step whose per-file work is a single fixed command, pipe the list to `xargs -0r`, for example `git ls-files -z -- '*.sh' | xargs -0r shellcheck --`, with a pathspec so the command only sees the files it applies to; `-r` skips the run when the list is empty. This is the preferred form in `#!/bin/sh` scripts.
- Every form in this list is for committed scripts and workflow steps only; for an agent's own ad-hoc commands see [Ad-Hoc Commands Never Use `xargs` or `while IFS= read` Loops](claude-hooks.instructions.md#ad-hoc-commands-never-use-xargs-or-while-ifs-read-loops-mandatory).
- Where the per-file work is shell logic rather than a single command, make the script `#!/bin/bash` and loop with `while IFS= read -r -d '' f; do ...; done < <(git ls-files -z)`, because process substitution is bash-only and fails `checkbashisms`. Use `mapfile -d '' files < <(git ls-files -z)` only where bash 4.4 or later is guaranteed, because `mapfile -d` needs bash 4.4 and macOS `/bin/bash` is 3.2.
- Only where such a script cannot be switched to bash, use `git ls-files -z | tr '\0' '\n' | while IFS= read -r f; do ...; done`. This splits a name containing a newline into two, and files from elsewhere may have such names, so use it only where they cannot occur; and the loop runs in a subshell, so variables it sets are lost after `done`.
- None of these forms surfaces a `git ls-files` failure (`#!/bin/sh` has no `pipefail`, so a pipeline returns the status of its last command, and bash discards a process substitution's exit status even under `set -e`). A failing git, for example one refusing a checkout with `detected dubious ownership`, yields an empty list and the script exits 0 having checked nothing. Where an empty list would silently pass, run git on its own first and check its status, for example `git ls-files -z >"$tmp" || die "git ls-files failed"`, then read the list from `"$tmp"`.

## Argument Size Limits

Never pass a value of unbounded or externally-sourced size (an API response, accumulated log/comment data, file contents, etc.) as a single command-line argument to an external command. Use stdin (piping), or a temp file with a flag designed for it (e.g. `jq --slurpfile`/`--rawfile` instead of `--argjson`/`--arg`), instead.

- This applies even when the total combined argument list looks well under `ARG_MAX`: a single argv string is separately capped at `MAX_ARG_STRLEN` (128KiB on Linux), and that per-string ceiling is the one that actually gets hit in practice with growing data.
- Values that are inherently small and bounded (flags, IDs, short fixed strings, scalars) are fine as regular arguments.

## Edge-Case Input Tests

[Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory) applies to shell scripts, but no property-based or coverage-guided fuzzing tool is used for them. Cover a script's input handling with parameterised tests instead, one case for each input class the policy's generators would produce:

- An empty argument, a missing argument and an extra argument.
- Values containing spaces, quotes, glob characters (`*`, `?`, `[`), a leading `-`, a newline and non-ASCII text.
- File names with the same characters, read from git file lists as [Git File Lists](#git-file-lists) describes.
- A value large enough to reach [Argument Size Limits](#argument-size-limits).

A script that does its real input handling in another language leaves that handling to the language's own tools.
