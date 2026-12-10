---
name: writing-dotnet-apps
description: Practical writing dotnet apps guidance for EStudy's local academic demo.
---

# writing-dotnet-apps

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Keep .NET 10/C#14 and actual package versions; inspect global.json/project files and SDK before using APIs. Prefer idiomatic simple code, existing DI/logging and async I/O. Avoid unnecessary dependency updates or abstractions. Build affected projects; fix real errors, keep generated artifacts from actual tools. No production engineering requirement.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
