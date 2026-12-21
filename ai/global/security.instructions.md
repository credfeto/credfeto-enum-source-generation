# Security Instructions

> Always loaded.

[Back to Global Instructions Index](index.md)

## Secrets and Credentials

- Never commit secrets, credentials, API keys, tokens, or passwords.
- If accidentally committed, treat it as compromised immediately: rotate and purge from history.
- Use environment variables, secrets managers, or platform vaults for all runtime secrets.
- Refer to local AI instructions for the project-specific secrets management approach.
- Never read or print secret-bearing files (`.env`, `.database`, `.claude/`) and write repo searches to exclude them; see [Exclude Secret-Bearing Files From Repo Searches](tool-preferences.instructions.md#exclude-secret-bearing-files-from-repo-searches-mandatory).

## Keep Secrets Out of AI Reach (MANDATORY)

Agents with shell or API access read configuration, environment files and logs as a matter of course, so a secret they can read is a secret they can leak. Design every feature that handles a secret so that no AI agent can obtain its plaintext through the filesystem or any API it can call.

- Where only a check is needed (a bearer token, API key or password that a client presents), store only a hash of it and compare hashes in constant time. Use SHA-256 for long random tokens and a slow password hash (bcrypt or Argon2) for human-chosen passwords. Never store the usable secret, not even in a secrets file or rendered configuration.
- Generate a secret on the human's own machine and give the plaintext only to the client that presents it; the service side receives only the hash.
- When raising an issue or reviewing a change, flag any design that keeps a usable secret where a hash would do, and say which hash-only alternative fits.
- Raise a security issue on the repository (labelled `Security`) for any design in which an agent could obtain a secret's plaintext, for example from a configuration file, an environment file, a log, a dump of rendered configuration or an admin API. Describe where the secret is exposed; never include its value.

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
