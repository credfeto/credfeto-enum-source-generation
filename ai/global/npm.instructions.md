# NPM Package Version Instructions

> Load when: adding, updating, installing, or reviewing npm/JavaScript/TypeScript package dependencies.

[Back to Global Instructions Index](index.md)

- Adding any new npm package requires explicit human approval after a full security review; see [packages.instructions.md](packages.instructions.md#third-party-packages-require-human-approval-mandatory). Exception: a package a pre-commit component tool's own output (e.g. `npm audit`) demands as the specific fix for its failure; see [Conflict Resolution](packages.instructions.md#conflict-resolution-pre-commitcomponent-tool-mandated-package-changes-mandatory).

## Registry Lookup

- Before searching for, adding or updating a package, check which registry is actually configured: `npm config get registry`. Use that registry for lookups rather than assuming the public npm registry, since it may point at a private feed, proxy, or mirror.

## Running npm Commands (MANDATORY)

- Run every npm command as one plain command, as [Run Each Command Plainly](claude-hooks.instructions.md#run-each-command-plainly-mandatory) requires for every tool. When `package-lock.json` is not at the repo root, add `--prefix <dir>`, where `<dir>` is the relative path inside the repo holding it (e.g. `src`).
- Run `npm ci` and `npm install` with the tool's `run_in_background`, then wait for them and read their output as [Background Tasks and Monitor Tool](task-workflow.instructions.md#background-tasks-and-monitor-tool-mandatory) describes.
- Never use a `--prefix` outside the allowed directories: the `enforce-allowed-dirs` hook blocks it.
- When a `package.json` has no `package-lock.json` beside it, run no npm command for that folder; follow [Missing Lockfile](#missing-lockfile-mandatory) instead.

## Installing Dependencies (MANDATORY)

- This covers installing from an existing lockfile; regenerating or updating `package-lock.json` follows [Fixed Package Versions](#fixed-package-versions), and a `package.json` with no lockfile follows [Missing Lockfile](#missing-lockfile-mandatory).
- Install with exactly `npm ci --ignore-scripts`, plus `--prefix` where [Running npm Commands](#running-npm-commands-mandatory) requires it.
- Never install without `--ignore-scripts`, and never run `npm rebuild`: CI installs without scripts too, so builds must not depend on them.
- When `node_modules` is missing (it is absent at the start of every session), run `npm ci --ignore-scripts` before committing: the lint and test pre-commit hooks load packages from it and fail without it.

## Missing Lockfile (MANDATORY)

- When a `package.json` has no `package-lock.json` in the same folder (for example the first package in a new folder), do not run `npm install` or `npm ci`, do not create a lockfile with `--package-lock-only` or any other command, and do not run npm from the repo root as a workaround: `npm ci` needs an existing lockfile, a generated one would be unreviewed, and a root run leaves a stray `package.json`, `package-lock.json` or `node_modules` at the repo root.
- Stop, post a comment naming the folder that lacks a lockfile, add the `Blocked` label with `mcp__cfwf__issue_block` or `mcp__cfwf__pr_block` as [Blocked Label](agent-roles.instructions.md#blocked-label) describes, and ask the human to create and commit the lockfile manually.

## Fixed Package Versions

- Always use **exact (pinned) version numbers** in `package.json`, no `^` or `~` prefixes.
- New packages must be added with `npm install --save-exact --ignore-scripts` (or `npm install -E --ignore-scripts`) to avoid range specifiers.
- Dev dependencies must also use exact versions: `npm install --save-dev --save-exact --ignore-scripts`.
- When a `package-lock.json` already exists, regenerate it with `npm install --package-lock-only --ignore-scripts`.
- Do not use `*`, `latest`, or any semver range expressions.
- Updates to existing packages must be **explicit and intentional**: specify the target version directly rather than relying on range resolution.
- When updating a package, update only that package (and its required peer dependencies); do not allow transitive upgrades to pull in unreviewed version changes.
- To move a transitive dependency (one not listed in `package.json`, for example for a security fix) to a newer version, run exactly `npm update <package> --package-lock-only --ignore-scripts`, plus `--prefix` after the subcommand where [Running npm Commands](#running-npm-commands-mandatory) requires it, then check `package-lock.json` resolves the intended version. Never hand-edit `package-lock.json`: the integrity hash can only come from the registry.
- When a merge or rebase produces conflicting versions of the same package, take the latest secure candidate and regenerate `package-lock.json` rather than hand-merging it; see [git-rebasing.instructions.md](git-rebasing.instructions.md#resolving-version-conflicts-when-merging-or-rebasing).
