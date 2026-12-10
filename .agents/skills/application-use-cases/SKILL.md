---
name: application-use-cases
description: Practical application use cases guidance for EStudy's local academic demo.
---

# application-use-cases

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Reuse existing use cases if convenient. For new demo CRUD/read models a small service or direct EF projection is fine; no mandatory CQRS/ports/mediator/outbox. Derive actor from authentication, validate input/ownership and save once where practical. Return understandable errors and DTOs; do not report success before persistence.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
