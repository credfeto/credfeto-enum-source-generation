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

## Property-Based and Fuzz Testing (MANDATORY)

This section gives the JavaScript and TypeScript tools for [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory), which sets the policy: what to cover, the time boxes, and how findings become regression tests. Adding either package as a dev dependency follows the approval rule at the top of this file.

### Property-Based Tests with fast-check

- Write properties with `fc.assert(fc.property(<arbitraries>, <predicate>))` inside the normal test files, so the normal test run runs them.
- Keep the default 100 runs or set an explicit `numRuns`; never a time-based limit.
- A failure prints the shrunk counterexample and an object such as `{ seed: -1819918769, path: "0:1:3", endOnFailure: true }`. Pass that object as the second argument to `fc.assert` to replay the failure while fixing it, then remove it.
- Pin the shrunk counterexample as an example-based regression test, or add it to the property's `examples` option, which runs the listed inputs on every run. Each entry in `examples` is the tuple of the property's arguments, so a one-argument property takes `[["input"]]`.

```js
import fc from "fast-check";
import { test } from "vitest";

test("decode reverses encode", () => {
    fc.assert(fc.property(fc.string(), (text) => decode(encode(text)) === text));
});
```

### Coverage-Guided Fuzzing with Jazzer.js

- Put each harness in a `fuzz/` folder that the test runner's file pattern does not match, exporting `fuzz(data)` where `data` is a `Buffer`.
- `@jazzer.js/core` ships prebuilt native binaries and needs no install script, so it installs with `npm ci --ignore-scripts` like every other package. Its binaries cover Linux, macOS and Windows on x64, and Linux and macOS on arm64; it does not run on other platforms.
- Run a harness with its time box, keeping crash files out of the working directory: `npx jazzer fuzz/parser.fuzz.js fuzz/corpus/parser -- -max_total_time=60 -artifact_prefix=fuzz/artifacts/`. The CI job uses `-max_total_time=600`.
- Reproduce a crash by passing its file in place of the corpus: `npx jazzer fuzz/parser.fuzz.js fuzz/artifacts/crash-<hash>`.
- Add `fuzz/artifacts/` and any folder a run grows its corpus into to `.gitignore`.

```js
const { parse, ParseError } = require("../src/parser");

module.exports.fuzz = function (data) {
    try {
        parse(data.toString("utf8"));
    } catch (error) {
        if (!(error instanceof ParseError)) {
            throw error;
        }
    }
};
```

Catch only the documented rejection (`ParseError` here); any other exception, a hang or a crash is a finding.

## Mutation Testing (MANDATORY)

This section gives the JavaScript and TypeScript tool for [Mutation Testing](code-quality.instructions.md#mutation-testing-mandatory), which sets the policy: the scope, the time box, and how surviving mutants are handled. Adding `@stryker-mutator/core` and the runner plugin for the repository's test runner (for example `@stryker-mutator/vitest-runner`) as dev dependencies follows the approval rule at the top of this file. The commands and options below are guidance: check them against the StrykerJS version the repository pins.

- Use StrykerJS, configured in a `stryker.config.mjs` at the package root and run with `npx stryker run`.
- Set `mutate` to the production source only, excluding test files, `fuzz/` harnesses and generated code, so the policy's scope holds on every run.
- On a work item, mutate only the changed files: pass the production files `git diff --name-only origin/main...HEAD` lists as a comma-separated `--mutate` argument. Keep `incremental: true` as well, so a rerun on the same branch reuses the results for mutants whose code and tests have not changed. The scheduled full run uses the configured `mutate` patterns.
- Add the incremental file (`reports/stryker-incremental.json` by default) and the `reports/` folder the reporters write to `.gitignore`.
- Read the mutation score and the surviving mutants from the JSON or HTML report; the console summary omits each survivor's replacement.
- Suppress a mutant that cannot be killed only with a `// Stryker disable next-line <mutator>: <reason>` comment giving the reason, as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) requires.

```js
/** @type {import("@stryker-mutator/api/core").PartialStrykerOptions} */
export default {
    incremental: true,
    // Sort order: the include pattern first, because exclusions apply to it, then exclusions alphabetical, ascending, case-insensitive
    mutate: ["src/**/*.ts", "!src/**/*.generated.ts", "!src/**/*.test.ts"],
    // Sort order: alphabetical, ascending, case-insensitive
    reporters: ["html", "json", "progress"],
    testRunner: "vitest",
    thresholds: { break: 0, high: 80, low: 60 },
};
```

`break` stays at 0, because the score is gated by the [Mutation Score Ratchet](coverage-ratchet.instructions.md#mutation-score-ratchet), not by a fixed threshold in the tool.
