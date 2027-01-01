# GitHub Workflows Instructions

[Back to Global Instructions Index](index.md)

## Third-Party Action Policy

Classify every `uses:` reference before adding or reviewing:

- **Always allowed**: `actions/*` and `github/*`
- **Convert to github-script or local action**: all other third-party actions
- **Acceptable as-is**: actions requiring specialised external tooling not expressible via the GitHub API or bash; see [Cannot Convert](#actions-that-cannot-be-converted)

When encountering existing third-party actions (including `credfeto/*`), replace with local equivalents where practical.

## Converting to github-script (wrap in local composite action)

Use `actions/github-script` to replace actions that:

- Read a file from the workspace
- Create, find, approve, or merge a pull request
- Delete a branch
- Add or sync labels on a PR or issue
- Assign a user to a PR or issue
- Enable auto-merge on a PR (via GraphQL)
- Check PR commits for merge commits
- Check repository visibility (public vs private)

Wrap the `actions/github-script` step in a **local composite action** at `.github/actions/<name>/action.yml`, never inline the script in workflow files.

Always write the script inline in the action's `script:` (or `run:`) block. Never put it in a separate file (`.js`, `.awk`, `.sh` or similar) beside `action.yml` or load it by path, because only `action.yml` is carried to other repos, so a separate script file is missing there and the action fails.

The local action must:

- Mirror inputs and outputs of the replaced action so callers only change the `uses:` line
- Use `runs.using: composite`
- Pin `actions/github-script` to a specific version (e.g. `@v9.0.0`)
- Pass file paths or user-controlled strings via `env:` rather than string-interpolating into the `script:` body

### Minimal local action template

See [github-workflows.examples.md](github-workflows.examples.md) for the composite action scaffold, explicit inputs declaration, and env-var validation step template.

## Simple Bash Replacements

Replace these with a bash step; no `github-script` needed. Each runs under the mandatory `shell: bash` (see [Step Field Ordering](#step-field-ordering)), which sets `-eo pipefail`, so a git failure fails the step. A pipeline that lists offending files exits 0 even when it finds some, so a check built on one must capture its output and fail the step when it is non-empty: `[ -z "$out" ] || { printf '%s\n' "$out"; exit 1; }`. For other per-file loops over git file lists, use the forms in [Git File Lists](shell-scripts.instructions.md#git-file-lists):

- **Merge conflict markers**: `rc=0; git grep -l -e '^<<<<<<< ' -e '^>>>>>>> ' -- || rc=$?; [ "$rc" -eq 1 ]`; passes only when `git grep` exits 1 (no match), so found markers (exit 0, files listed) or a git error (exit above 1) fail the step. `=======` is left out because it also matches Markdown and reStructuredText heading underlines
- **Case sensitivity conflicts**: `out=$(git ls-files -z | LC_ALL=C sort -zf | LC_ALL=C uniq -zDi | tr '\0' '\n')`, then the check above; lists all names that differ only by the case of ASCII letters; `LC_ALL=C` folds ASCII letters only, so it misses names that differ only by the case of a non-ASCII letter (`É`/`é`), which also clash on case-insensitive file systems; when tracked names may be non-ASCII, use a `github-script` step instead that reads the list with `git ls-files -z`, splits it with `split('\0').filter(Boolean)` and compares `toLowerCase()` names, because without `-z` git quotes and escapes non-ASCII names so they never compare equal; see [File Names and Git File Lists](git.instructions.md#file-names-and-git-file-lists-mandatory)
- **Tracked files matching `.gitignore`**: `out=$(git ls-files -z --cached -i --exclude-standard | tr '\0' '\n')`, then the check above; `-i` needs `--cached` (git rejects `-i` alone)
- **Dotnet SDK version from global.json**: `jq -r '.sdk.version' src/global.json`; set `DOTNET_VERSION`; fall back to a default if absent

Keep step names consistent with the original so PR history is legible.

## Actions That Cannot Be Converted

Do not replace these; specialised tooling required:

- **Docker toolchain**: `docker/build-push-action`, `docker/login-action`, `docker/setup-buildx-action`, `docker/setup-qemu-action`
- **AWS credential management**: `aws-actions/configure-aws-credentials`
- **Git operations** (rebase, auto-commit): `stefanzweifel/git-auto-commit-action`, `bbeesley/gha-auto-dependabot-rebase`
- **Security scanning**: `trufflesecurity/trufflehog`, `aquasecurity/trivy-action`, `anchore/sbom-action`
- **Signing**: `sigstore/cosign-installer`
- **Complex config-driven label sync**: `crazy-max/ghaction-github-labeler`

`anchore/sbom-action` is allowlisted as the specialised tooling for Syft-based SBOM generation: verified publisher (Anchore, Inc.), actively maintained, and the canonical purpose-built SBOM tool. A hand-rolled `curl`-based Syft binary install is not an acceptable substitute: it has no retry logic and fails transiently. `anchore/scan-action` (Grype-based vulnerability scanning) is deliberately **not** allowlisted: it duplicates `aquasecurity/trivy-action`'s already-allowlisted vulnerability-scanning role, with no demonstrated need for a second scanner or Grype's separate vulnerability feed; revisit if a concrete need emerges.

Linting does not use `super-linter/super-linter`. Use per-tool composite actions that install each linter inline (pip, npm, or verified GitHub release binaries) at versions pinned as `action.yml` input defaults, kept current by a scheduled bump workflow. The tool set mirrors the "Super-linter equivalent" table in credfeto-global-pre-commit's README.

`sigstore/cosign-installer` is allowlisted as the specialised tooling for signing container images: verified publisher (Sigstore), actively maintained, and the canonical way to install a verified `cosign` binary. A hand-rolled `curl`-based `cosign` install is not an acceptable substitute, because it skips the verification the action performs. Pin the `cosign-release` input explicitly: cosign v3.1.5 deprecates `--tlog-upload` and `--use-signing-config`, which key-based private signing depends on, so an unpinned release can change signing behaviour without a workflow change.

## Version Pinning

Never use `@latest`, `@main`, `@master`, bare major tags (e.g. `@v6`), or branch refs.

**Preferred form: full commit SHA with a trailing version comment**, when the repo's `.github/dependabot.yml` has the `github-actions` ecosystem configured (`package-ecosystem: github-actions`): Dependabot resolves a new release to its commit SHA and opens the same kind of update PR it would for a tag, keeping the version comment in sync, so SHA pinning does not lose auto-update coverage.

Correct: `uses: actions/github-script@3a2844b7e9c422d3c10d287c895573f7108da1b3 # v9.0.0` (the SHA shown is an example only and may be stale by the time you read this; resolve the current release's SHA before pinning, see below)

**Fallback form: released version tag**, when the repo has no `github-actions` Dependabot ecosystem configured (or for a local composite action reference, `uses: ./.github/actions/<name>`, which is never SHA-pinned):

Correct: `uses: actions/github-script@v9.0.0`
Wrong (either form): `@latest`, `@v6`, branch refs

This preference is opportunistic: switch a `uses:` line to SHA pinning when you are already touching that line for another reason; it is not a mandate to mass-migrate every workflow in one pass.

Resolve a tag to its commit SHA with `mcp__cfwf__tag_view` (`repo` `<owner>/<action>`, `tag` `<tag>`).

When a merge or rebase produces conflicting pins for the same action (or for runtime versions such as `setup-node`/`setup-dotnet` versions), take the latest secure candidate; see [git-rebasing.instructions.md](git-rebasing.instructions.md#resolving-version-conflicts-when-merging-or-rebasing).

## Keeping Actions Up to Date

Whenever you add or modify a `uses:` reference, check all actions in that file are on the latest released version:

- **P1.** For each `uses:`, call `mcp__cfwf__release_list` with `repo` `<owner>/<action>` and read the tag of the release flagged latest.
- **P2.** If behind, update in the same commit: for a SHA-pinned action, resolve the new tag to its commit SHA (see above) and update both the SHA and the trailing version comment; for a tag-pinned action, update the tag directly.
- **P3.** Never leave a file with a mix of updated and stale versions after touching it.

## Handling Node.js Deprecation Warnings

When reviewing a PR run and you see a message similar to:

> Node.js 20 actions are deprecated. The following actions are running on Node.js 20 and may not work as expected: `<action>@<version>`. Actions will be forced to run with Node.js 24 by default starting June 2nd, 2026.

Take the following steps:

- **P1.** **Identify the action** named in the warning (e.g. `azure/sql-action@v2.3`).
- **P2.** **Locate the workflow file** that references it; it could live in `funfair-tech/funfair-server-template`, `credfeto/cs-template`, or the current repo. Search `.github/workflows/` in each.
- **P3.** **Find the minimum compliant version**: enumerate candidate releases with `mcp__cfwf__release_list` (`repo` `<owner>/<action>`) (or browse the action's releases), then inspect tagged `action.yml`/`action.yaml` `runs.using` values to confirm the earliest release that ships a Node.js 24 runtime.
- **P4.** **Raise an issue in the repo that owns the workflow file**, with:
  - **Title**: `chore: update <action> to a Node.js 24 compatible version`, unless the owning repo's local title rule says otherwise, which takes precedence (see [Issue Titles](github-cli.instructions.md#issue-titles-mandatory))
  - **Labels**: `AI-Work`, `dependencies`, `github-actions`, `High`
  - **Body**: include the current version, the minimum compliant version (if one exists), a link to the upstream release, and the deprecation deadline.
- **P5.** Do **not** silently ignore the warning or defer it; raise the issue even if no compliant version is available yet (note that in the issue body).

## Bash Steps vs github-script

**Default to `actions/github-script`** for any step doing more than a single command.

Use `actions/github-script` for:

- Any step calling the GitHub REST or GraphQL API
- Any step processing git log output to make API decisions (e.g. creating branches, detecting missing releases)
- Any step reading or writing files as part of a workflow (not a build tool)
- Any step manipulating PR metadata (labels, assignees, draft state)
- Any step with conditional logic: `if/else` in JavaScript is clearer than nested bash conditionals
- Any step reading structured data (JSON, YAML): use `JSON.parse` rather than `jq` pipelines

Bash is acceptable only for steps meeting **all** of:

- Single command or small sequence with no branching logic
- No GitHub API calls
- No structured data parsing
- Intent immediately obvious without comments (e.g. `sudo chown -R "$USER:$USER" "$GITHUB_WORKSPACE"`, `rm -fr "$HOME/.dotnet"`)

Extract non-trivial bash logic appearing in more than one workflow or composite action (after checkout) into a local composite action at `.github/actions/<name>/action.yml`.

## github-script API Client (MANDATORY)

In `actions/github-script` steps, always use the `github` object for API calls:

- REST API: `github.rest.*`
- Pagination: `github.paginate`
- GraphQL: `github.graphql`

Never use `octokit`; it is not a valid variable in the `actions/github-script` context and will cause runtime failures.

## Step Field Ordering

Use this consistent field order; omit fields not needed. `name:` is always first.

### `run` steps

> **`shell:` is mandatory on every `run:` step. A `run:` step without `shell:` is invalid.**

```yaml
      - name: "Step Name"
        id: step-id           # only when output is referenced downstream
        if: <condition>       # only when conditionally run
        shell: bash
        run: |
          <commands>
        env:
          VARIABLE: "value"   # only when step-level env vars are needed
```

### `uses` steps

```yaml
      - name: "Step Name"
        id: step-id           # only when output is referenced downstream
        if: <condition>       # only when conditionally run
        uses: owner/action@vX.Y.Z
        env:
          MY_VAR: "${{inputs.some-input}}"  # pass user-controlled values via env to prevent injection
        with:
          setting: "value"
```

**Rules:**

- `id:` follows `name:`, only when output is referenced downstream.
- `if:` follows `id:` (or `name:` when no `id:`).
- **`shell: bash` is mandatory on every `run:` step.**
- `env:` and `with:` values are **maps**, never list syntax.
- Quote these string values with double quotes: every value under `with:` and `env:`, `name:`, `description:`, `using:`, branch and path list items, and `concurrency.group`.
- Leave these unquoted: `id:`, `shell:`, `if:`, `runs-on:`, `uses:`, booleans, numbers, block scalars (`run: |`, `script: |`) and one-line `run:` commands.
- Indentation: 2 spaces per YAML level; steps under `steps:` indented 6 spaces, fields within a step 8 spaces.

Correct:

```yaml
      - name: "Step Name"
        id: step-id
        uses: owner/action@vX.Y.Z
        with:
          setting: "value"
          enabled: true
```

Wrong (`name:` and `with:` string unquoted, `id:` quoted):

```yaml
      - name: Step Name
        id: "step-id"
        uses: owner/action@vX.Y.Z
        with:
          setting: value
```

## Step Output Formatting

> Applies to **GitHub Actions workflow steps only**. Standalone shell scripts use ANSI-coloured `✓`/`✗`; see [shell-scripts.instructions.md](shell-scripts.instructions.md#output-helpers).

| State | Character | Usage |
| --- | --- | --- |
| Pass / found / enabled | `✅` | Present, correct, or succeeded |
| Fail / missing / disabled | `❌` | Absent, wrong, or failed |
| Warning / skipped | `⚠️` | Skipped or needs attention |
| Info / in-progress | `ℹ️` | Neutral informational output |

These are required emoji: write them as the literal characters, as [Required Emoji](communication.instructions.md#required-emoji-mandatory) describes.

See [github-workflows.examples.md](github-workflows.examples.md) for `core.info`/`core.setFailed` and bash `echo` usage examples.

Use `echo "::error::..."` (bash) or `core.setFailed(...)` (github-script) only for conditions that must fail the step.

### Surfacing key values without log diving

Emit important values (version numbers, PR URLs, branch names) with **both** `core.info` and `core.notice`. `core.notice` creates a job annotation visible in the run summary, no log scrolling needed.

See [github-workflows.examples.md](github-workflows.examples.md) for the `core.info` + `core.notice` pattern with ANSI colouring.

> **ANSI escape sequences: use the literal string, never the raw byte.**
> Write `\u001b` as six characters (`\`, `u`, `0`, `0`, `1`, `b`) inside JavaScript strings. Never insert the actual ESC byte (0x1B) into a YAML file; YAML forbids control characters and the workflow will be rejected.

Use `core.notice` for values a human would want to see first: build version, deployment target, branch created. Not for internal diagnostics.

## Dead Steps

Remove a step only if **both** are true:

- Its output is never referenced by any subsequent step or job output.
- It has no meaningful side effect: does not configure the environment, install tools, run a check that can fail the job, or produce an artifact.

Steps with side effects are never dead:

- `aws-actions/configure-aws-credentials`: configures shell environment with credentials
- `actions/setup-dotnet` / `actions/setup-node`: installs a runtime
- `trufflesecurity/trufflehog`: fails the job if secrets are found
- `aquasecurity/trivy-action`: fails the job if vulnerabilities are found
- Linter steps (per-tool composite actions): fail the job on lint errors
- Any step writing to `$GITHUB_ENV` as its primary purpose

## Checkout Configuration

Use the minimum depth and tag fetching the job requires:

- **Default**: `fetch-depth: 1`, sufficient for read, build, or scan
- **Full history** (`fetch-depth: 0`): required only for `git diff --merge-base`, `git log`, `git rev-list`, or history traversal (changelog diffs, trufflehog, missing-release detection)
- **`fetch-tags: true`**: required only when the job reads, creates, or compares tags
- **`clean: true`**: include on self-hosted runners; may be omitted on GitHub-hosted

## zizmor (MANDATORY)

- Any change to a workflow or composite action must leave a zizmor run clean: any finding fails the required `zizmor` check.
- Fix findings rather than suppress them: `persist-credentials: false` on checkouts, untrusted values passed through `env:` rather than expression expansion inside scripts, actions pinned by SHA (see [Version Pinning](#version-pinning)), and minimal `permissions:` (see [Permissions](#permissions)).
- Add an inline `# zizmor: ignore[<rule>] <reason>` only when a finding cannot be fixed, and always give the reason.

## Permissions

- Declare `permissions:` at workflow level (default: `contents: read`).
- Override at job level as needed.
- Never rely on default `GITHUB_TOKEN` write permissions without an explicit `permissions:` declaration.

## Workflow Structure

- Use `concurrency:` with `cancel-in-progress: true` on push-triggered feature-branch workflows.
- Use `cancel-in-progress: false` on release or dependency-merge workflows.
- Check required secrets with an explicit `run:` step before any dependent operation; fail fast with a clear error.
- YAML lists in workflow and action files follow [List Sort Order Comments](code-quality.instructions.md#list-sort-order-comments-mandatory).

## Scheduled Fuzz Job

A repository with coverage-guided fuzz harnesses may add a scheduled workflow that runs them for longer than a local run can. The job is optional; the policy it serves is [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory).

- Trigger it on `schedule:` and `workflow_dispatch:` only, never on `push:` or `pull_request:`, so it never runs as a PR check.
- Never make it a required check; a fuzz run never gates merge.
- Run each harness with libFuzzer's `-max_total_time=600` (10 minutes) and `-artifact_prefix=fuzz/artifacts/`, and set the job's `timeout-minutes:` to the total of the harness time boxes plus the build time, so a hang cannot hold a runner.
- Upload crash files with `actions/upload-artifact` in a step with `if: failure()`, so a finding can be reproduced locally.
- Keep `permissions:` at `contents: read`. The job never pushes, opens a PR or raises an issue itself: whoever reads the failed run turns the finding into a regression test as [Fuzz Findings Become Regression Tests](code-quality.instructions.md#fuzz-findings-become-regression-tests) describes.

```yaml
name: "Fuzz"

on:
  schedule:
    # Sort order: alphabetical, ascending, case-insensitive
    - cron: "17 3 * * 1"
  workflow_dispatch:

permissions:
  contents: read

jobs:
  fuzz:
    runs-on: ubuntu-latest
    timeout-minutes: 20
    # Sort order: execution order
    steps:
      - name: "Checkout"
        uses: actions/checkout@<sha> # vX.Y.Z
        with:
          fetch-depth: 1

      - name: "Run fuzz harness"
        shell: bash
        run: |
          <runtime setup, build and harness command with -max_total_time=600 -artifact_prefix=fuzz/artifacts/>

      - name: "Upload crash files"
        if: failure()
        uses: actions/upload-artifact@<sha> # vX.Y.Z
        with:
          name: "fuzz-crashes"
          path: "fuzz/artifacts/"
          if-no-files-found: "ignore"
```

Replace each `<sha> # vX.Y.Z` with the current release as [Version Pinning](#version-pinning) describes.

## Scheduled Mutation Testing Job

A repository that configures a mutation testing tool may add a scheduled workflow that runs it over the whole repository and reports the whole-repo mutation score between PRs. The job is optional; the policy it serves is [Mutation Testing](code-quality.instructions.md#mutation-testing-mandatory). See [Scheduled Mutation Testing Workflow](github-workflows.examples.md#scheduled-mutation-testing-workflow) for an example.

- Trigger it on `schedule:` and `workflow_dispatch:` only, never on `push:` or `pull_request:`. The per-PR run on the diff is a Code Tester step ([Code Tester](agent-roles.instructions.md#code-tester)), not a CI job, so no mutation testing workflow runs as a PR check.
- Never make it a required check; its score is gated only by the [Mutation Score Ratchet](coverage-ratchet.instructions.md#mutation-score-ratchet) in the AI Coverage phase.
- Run the tool over the whole repository, without its diff option, so `fetch-depth: 1` is enough.
- Set the job's `timeout-minutes:` to the build time plus the mutation run's expected time with a margin, so a hang cannot hold a runner; a run the timeout stops is incomplete and its score is not used.
- Upload the tool's HTML and JSON reports with `actions/upload-artifact` in a step with `if: always()`, so the score and the surviving mutants can be read from the run.
- Keep `permissions:` at `contents: read`. The job never commits `COVERAGE.md`, pushes, opens a PR or raises an issue itself: the score is recorded only by the AI Coverage phase, and whoever reads the run handles the survivors as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) describes.

## Collapsing Multi-Step Groups

Before extracting into a composite action, consider collapsing into a **single `actions/github-script` step**. If the logic fits in 20 to 30 lines with no reuse value, collapsing is preferable.

Collapse when:

- Steps are conditional variants of the same operation
- No external tool requirements, only API calls or env-var writes
- Script body is readable without comments

Extract to a composite action when:

- Same sequence appears in two or more workflows or actions
- Non-trivial inputs/outputs callers need to vary
- Steps mix `actions/github-script` with other `uses:` steps

## Composite Action Placement

All local composite actions live under `.github/actions/<name>/action.yml`. Extract any step pattern that appears in more than one workflow or action; do not copy-paste.

> **Any `uses:` step, local or remote, must only appear after `actions/checkout` has run.** Keep pre-checkout steps as inline `run:` bash steps (secret checks, workspace ownership fixes, env setup).

### Infrastructure steps that repeat across every job

Boilerplate setup blocks are high-value extraction targets. Examples:

- Secret presence check → thin local action or inline `github-script` step failing with ❌ if empty
- Workspace ownership fix (`sudo chown`) and active env var setup → keep as inline `run:` bash steps

When extracting pure-infrastructure steps, the action may have no `outputs:` and only optional inputs for minor variants.

### Unifying invocations that differ only in value source

When the same action is called in multiple places with identical parameters except one value sourced differently, extract into a local action requiring that value as an explicit input. See [github-workflows.examples.md](github-workflows.examples.md) for the caller pattern.

## Composite Action Inputs vs Environment Variables

Composite actions must never silently depend on caller-set env vars; invisible contracts cause obscure failures.

### Prefer explicit inputs

Declare every required value as a named input with `required: true`. See [github-workflows.examples.md](github-workflows.examples.md) for a full action.yml + caller example.

### When env vars cannot be avoided

Add a validation step as the **first step**, checking each required env var and failing immediately with a clear ❌ naming the missing variable. See [github-workflows.examples.md](github-workflows.examples.md) for the template.

**Rules:**

- Prefer `inputs:` over env var dependencies: explicit over implicit.
- Never read an env var without declaring it as an input or validating its presence first.
- Validation must be the first step.
- Error messages must name every missing variable.
