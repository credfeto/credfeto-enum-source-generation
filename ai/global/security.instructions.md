# Security Instructions

> Always loaded.

[Back to Global Instructions Index](index.md)

## Secrets and Credentials

- Never commit secrets, credentials, API keys, tokens, or passwords.
- If accidentally committed, treat it as compromised immediately: rotate and purge from history.
- Use environment variables, secrets managers, or platform vaults for all runtime secrets.
- Refer to local AI instructions for the project-specific secrets management approach.
- Never read or print secret-bearing files (`.env`, `.database`, `.claude/`) and write repo searches to exclude them; see [Exclude Secret-Bearing Files From Repo Searches](tool-preferences.instructions.md#exclude-secret-bearing-files-from-repo-searches-mandatory).

## Reporting Security Bugs Found by Agents

- Raise a security bug an agent finds as an ordinary public GitHub issue; it never needs a private-disclosure route, because anything an AI can find is effectively public already.

## Input Validation

- Validate all external input (user input, API requests, file contents, env vars, message queues) at the entry boundary before use.
- Reject input that does not conform to the expected shape, type, range, or format; never silently fix or guess malformed input.
- Cover the code that parses or validates external input with property-based tests, and with a coverage-guided fuzz harness where the input is complex or binary, as [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory) describes.

### Fuzz Findings on Untrusted Input

- A crash, hang, unbounded memory use or unexpected exception that a property-based test or fuzz run finds in code reachable from untrusted input is a security bug, not only a correctness bug: it is at least a denial of service.
- Fix it as [Fuzz Findings Become Regression Tests](code-quality.instructions.md#fuzz-findings-become-regression-tests) describes. When it is outside the current change, raise it as [Reporting Security Bugs Found by Agents](#reporting-security-bugs-found-by-agents) describes, with the minimised input and the seed or crash file name needed to reproduce it.

## Output Sanitisation

- Sanitise all output containing external data for its context (HTML encoding, parameterised queries, shell escaping).
- Never construct queries, commands, or markup by string-concatenating untrusted input.

## Threat Modelling

- For any new feature handling data, exposing an endpoint, or introducing a trust boundary: model threats before writing code (who can call it, what can they send, what can go wrong). Document significant threats and mitigations.

## Dependency Vulnerability Scanning

- Scan dependencies for known vulnerabilities in CI; assess and resolve promptly.
- Refer to local AI instructions for the project-specific scanning tool.

## GitHub Actions Workflow Scanning

- Scan GitHub Actions workflows and composite actions with zizmor in CI; a clean run is required, and any finding fails the check (see [zizmor](github-workflows.instructions.md#zizmor-mandatory)).
