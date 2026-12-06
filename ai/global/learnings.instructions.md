# Learnings Instructions

[Back to Global Instructions Index](index.md)

Load this file whenever a memory file (`ai/global` or `ai/local`) is created or updated to record something learned during work, and whenever a build, test, analyzer, restore, lint or commit-hook step fails or such a failure has been fixed.

## Learning Capture (Human Notes)

MANDATORY: Memory files are AI-rule text: terse, procedural, written for a model to follow. They are not written for people. Whenever one is created or updated to record something learned, also record a human-readable note summarising it for people in the knowledge-base MCP (the `kb` server, tools `mcp__kb__*`). Never copy rule wording verbatim into that note.

- **P1.** Write the note in plain prose: what was learned, why it mattered, and what prompted it.
- **P2.** Explain it as you would to a person unfamiliar with the AI rule files; do not restate instruction-file rule syntax.
- **P3.** Add it with the knowledge-base MCP server's tool for adding a note, titled `learning: <description>`, after searching the knowledge base for an existing note on the same thing and updating that one instead if there is one; see [learnings.examples.md](learnings.examples.md) for the note template. If the server is not connected, put the note text in your hand-off or final report instead, so it is not lost.
- **P4.** Note the note's title in the commit message that updates the memory file.
- **P5.** This is additional to, not a replacement for, the memory-file update itself (see the Management Rules in `.ai-instructions`).

## Tooling Problems: Search First, Record Every Fix (MANDATORY)

Tooling and build fixes are recorded in the knowledge-base MCP (the `kb` server, tools `mcp__kb__*`) so that every agent finds them without searching other repositories' code. A tooling failure is any failing build, test, analyzer, restore, lint or commit-hook step, including an SDK incompatibility, an analyzer conflict or a hook quirk; a genuine design question is not one. The same errors recur across repositories, so a fix found once saves the next agent from working it out again.

- **P1.** When a build, test, analyzer, restore, lint or commit-hook step fails, search the knowledge base before attempting a fix: for the error text (the diagnostic ID or message), the project type and the setting involved. If a recorded fix matches, apply it and cite the note in the PR or hand-off report, because working out a recorded fix again wastes the session and may reach a worse one.
- **P2.** After fixing such a failure, add or update a knowledge-base note in the same phase, before handing off or ending the session; this is required, not optional. Search for an existing note on the same thing first and update that one instead of adding a duplicate. The note holds the symptom (the exact error text), the exact fix, why it works and where it was proven, using the tooling template in [learnings.examples.md](learnings.examples.md). If the server is not connected, put the note text in your hand-off or final report instead, so it is not lost.
- **P3.** As a final check before blocking for a human on a tooling failure, search the knowledge base again for anything P1 did not cover. Block only when no recorded fix applies, and list every search made in the block comment ([Blocked Label](agent-roles.instructions.md#blocked-label) P8), because the human can then see what was already tried.
