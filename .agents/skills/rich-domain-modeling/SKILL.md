---
name: rich-domain-modeling
description: Practical rich domain modeling guidance for EStudy's local academic demo.
---

# rich-domain-modeling

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Reuse rich aggregates that work; do not force factories, value objects, domain events or aggregate repositories for every new CRUD entity. Simple validated models and services are acceptable. Keep important session/results/XP/role/content states consistent. If simplifying invariants, document deliberate change and test visible behavior. Historical model is a reference, not a veto.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
