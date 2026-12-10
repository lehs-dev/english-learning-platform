---
name: testing-dotnet-apps
description: Practical testing dotnet apps guidance for EStudy's local academic demo.
---

# testing-dotnet-apps

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Use existing test tools. Prioritize build, fresh real SQL Server seed, core persistence and live browser workflows for Guest/Learner/Teacher/Admin. Focused regression tests for defects; production load/race/exhaustive architecture coverage optional. Update obsolete assertions for intentional approved contract changes and explain; do not suppress actual failures or claim mocks prove SQL. Record actual results, blockers and demo limitations.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
