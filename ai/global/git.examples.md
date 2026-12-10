# Git Examples

[Back to Git Instructions](git.instructions.md) | [Back to Global Instructions Index](index.md)

## Template Rule Escalation: Issue Call

Call `mcp__cfwf__issue_create` with these arguments:

```text
repo: credfeto/cs-template
priority: Medium
title: <prefix>: <short description of the rule change>
labels: ["AI-Work"]
body:
**Source repository**: <repo where need was discovered>

**Current behaviour / gap**: <what is missing or inconsistent>

**Proposed rule text**: <concrete rule update or new instruction text>

**Reason for template propagation**: <why this should apply across all repos>
```
