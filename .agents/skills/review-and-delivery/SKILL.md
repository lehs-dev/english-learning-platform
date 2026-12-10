---
name: review-and-delivery
description: Practical review and delivery guidance for EStudy's local academic demo.
---

# review-and-delivery

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Prioritize visible defects, startup/build, real data and demo workflows; avoid style-only/production gate churn. Inspect diff, preserve unrelated work, report actual checks and limitations. Owner has approved breaking demo contracts and local demo DB recreation; no extra approval needed for routine choices. Do not merge/deploy/archive without explicit authorization. Docs-only work need not touch src/tests.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
