---
name: auth-and-authorization
description: Practical auth and authorization guidance for EStudy's local academic demo.
---

# auth-and-authorization

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Use existing ASP.NET Core Identity, password hashing, cookie/CSRF and server-derived actor. Basic role/owner checks for important actions; never grant admin from public registration. Keep local-only startup guard. Advanced MFA, email and recovery can be simplified with clearly labeled Development-only mechanisms. No production security rollout, real secrets, external authentication dependencies or bypass in public deployment. Verify login and role separation.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
