---
name: estudy-business-domain
description: Practical estudy business domain guidance for EStudy's local academic demo.
---

# estudy-business-domain

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

V6.2 defines target visible UI/features; V3 existing behavior is reusable. Old UC/BR/AUTH/ADR are reference, not production gates. Choose one coherent scoring/XP/SRS policy, maintain basic role separation and persisted results. A lightweight self-study module is permitted if Enrollment adaptation is costly. Use deterministic grading, local media, labeled simulations. Teacher/Admin flows can be simplified. Document important rule changes and test demo outcomes.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
