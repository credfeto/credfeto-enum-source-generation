# Python Instructions

> Load when: any `pyproject.toml`, `requirements.txt`, `setup.py`, `setup.cfg`, or `.py` file is present, or Python work is needed.

[Back to Global Instructions Index](index.md)

## Virtual Environments (MANDATORY)

- Every Python project must use an isolated virtual environment (e.g. `venv`, `virtualenv`, or an equivalent tool-managed environment such as `poetry` or `pipenv`); never install packages into, or otherwise modify, the system Python installation.
- Create the virtual environment inside the project (e.g. `.venv`) and activate it before installing dependencies or running any Python command.
- Never install packages outside an active virtual environment; never pass `--user` or `--break-system-packages` to `pip install` to bypass this.
- Add the virtual environment directory to `.gitignore`; never commit it.

## Python Version (MANDATORY)

- Python 2 is prohibited: never write new Python 2 code, and never add Python 2 tooling, syntax, or dependencies to a project.
- If Python 2 code is encountered, migrate it to Python 3 as part of the current work rather than maintaining or extending it as-is.
- Always target the latest stable Python 3 release available at the time of writing; do not pin to an older Python 3 minor version without a specific, stated justification (e.g. a dependency or runtime constraint).

## Code Style (MANDATORY)

- Generated code must be **Pythonic**: follow PEP 8 and use idiomatic constructs (context managers, comprehensions, generators, dataclasses, `enumerate`/`zip`, f-strings, etc.) rather than direct translations of patterns from other languages.
- Code must be **highly modular**: small, single-responsibility functions, classes, and modules rather than large monolithic ones.
- Code must be written to be **easily testable and mockable**: prefer dependency injection over hard-coded globals/singletons, and keep I/O, network, and filesystem access at the edges so business logic can be tested and mocked in isolation.
- List, tuple and set literals follow [List Sort Order Comments](code-quality.instructions.md#list-sort-order-comments-mandatory).

## Property-Based and Fuzz Testing (MANDATORY)

This section gives the Python tools for [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory), which sets the policy: what to cover, the time boxes, and how findings become regression tests. Adding either package follows [Third-Party Packages Require Human Approval](packages.instructions.md#third-party-packages-require-human-approval-mandatory).

### Property-Based Tests with Hypothesis

- Write properties with `@given(<strategies>)` in the normal test modules, so the normal test run runs them.
- Keep the default `max_examples` (100) or set it in a settings profile; never a time-based limit.
- Hypothesis turns on a built-in `ci` profile when the `CI` environment variable is set, which makes the run derandomised, turns off the example database and prints a `@reproduce_failure` line on failure. Register a profile of your own only to change the example count.
- A failure reports the shrunk failing input. Pin it with `@example(...)` on the property and, for a bug, an example-based regression test as well. `@reproduce_failure` only works with the Hypothesis version that printed it, so use it only while fixing and never commit it.
- Add the `.hypothesis/` folder to `.gitignore`.

```python
from hypothesis import example, given, strategies as st


@given(st.text())
@example("")
def test_decode_reverses_encode(text: str) -> None:
    assert decode(encode(text)) == text
```

### Coverage-Guided Fuzzing with Atheris

- Put each harness in a `fuzz/` folder that the test runner does not collect.
- Atheris supports Python 3.11 to 3.14 on Linux and macOS. Prebuilt wheels exist only for CPython 3.12 to 3.14 on x86-64 Linux; anywhere else it builds from source and needs clang with libFuzzer. A project whose target Python or platform it does not support has no coverage-guided fuzzing and relies on Hypothesis.
- Run a harness with its time box, keeping crash files out of the working directory: `python fuzz/parser_fuzz.py fuzz/corpus/parser -max_total_time=60 -artifact_prefix=fuzz/artifacts/`. The CI job uses `-max_total_time=600`.
- Reproduce a crash by passing its file in place of the corpus: `python fuzz/parser_fuzz.py fuzz/artifacts/crash-<hash>`.
- Add `fuzz/artifacts/` and any folder a run grows its corpus into to `.gitignore`.

```python
import sys

import atheris

with atheris.instrument_imports():
    from mylib.parser import ParseError, parse


def test_one_input(data: bytes) -> None:
    provider = atheris.FuzzedDataProvider(data)
    try:
        parse(provider.ConsumeUnicodeNoSurrogates(4096))
    except ParseError:
        pass


atheris.Setup(sys.argv, test_one_input)
atheris.Fuzz()
```

Catch only the documented rejection (`ParseError` here); any other exception, a hang or a crash is a finding.

## Mutation Testing (MANDATORY)

This section gives the Python tools for [Mutation Testing](code-quality.instructions.md#mutation-testing-mandatory), which sets the policy: the scope, the time box, and how surviving mutants are handled. Adding either package follows [Third-Party Packages Require Human Approval](packages.instructions.md#third-party-packages-require-human-approval-mandatory). The commands and settings below are guidance: check them against the version the repository pins.

- Use mutmut, configured in a `[tool.mutmut]` table in `pyproject.toml` and run with `mutmut run`. mutmut needs `fork`, so it does not run natively on Windows; there, or wherever mutmut cannot run the project's tests, use cosmic-ray instead.
- Set `paths_to_mutate` to the production package only and `tests_dir` to the unit tests only, so `fuzz/` harnesses, integration tests and generated code are never mutated or run.
- On a work item, mutate only the changed files: pass `mutmut run` the mutant name patterns for the modules `git diff --name-only origin/main...HEAD` lists (for example `mutmut run "mylib.parser.*"`). The scheduled full run passes no pattern.
- List the surviving mutants with `mutmut results` and show each one's change with `mutmut show <mutant name>`; the mutation score is the killed mutants (timeouts included) divided by the killed and survived mutants.
- Suppress a line that cannot be killed only with `# pragma: no mutate` followed by the reason, as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) requires.
- Add the `mutants/` folder mutmut writes, and cosmic-ray's session database, to `.gitignore`.
- With cosmic-ray, keep its configuration in a committed TOML file, create a session with `cosmic-ray init <config> <session>`, run it with `cosmic-ray exec <config> <session>`, and report it with `cr-report <session>`. List only the changed modules as `module-path` on a work item.

```toml
[tool.mutmut]
# Sort order: alphabetical, ascending, case-insensitive
paths_to_mutate = [
    "src/mylib/",
]
# Sort order: alphabetical, ascending, case-insensitive
tests_dir = [
    "tests/unit/",
]
```
