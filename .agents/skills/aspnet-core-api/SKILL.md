---
name: aspnet-core-api
description: Practical aspnet core api guidance for EStudy's local academic demo.
---

# aspnet-core-api

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Keep ASP.NET Core Minimal APIs and /api/v1 where useful. UI-shaped routes, aggregate endpoints, breaking DTO changes and direct simple EF queries via services/endpoints are authorized for the demo. Preserve working cookie/CSRF and basic role/owner checks, parameterized queries, meaningful HTTP errors, no secrets or stack traces in responses. Test real calls on core paths.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
