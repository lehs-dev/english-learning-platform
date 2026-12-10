---
name: ef-core-persistence
description: Practical ef core persistence guidance for EStudy's local academic demo.
---

# ef-core-persistence

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

SQL Server and EF Core remain required. Prefer simple mapping, queries, one SaveChanges and necessary constraints. Query tuning, complex concurrency, upgrade compatibility and backfills are optional. Owner permits destructive schema change, migration consolidation and recreate only the explicitly verified isolated local EStudy demo DB; require explicit reset intent and never target unknown/remote/shared data. Seed deterministically; run fresh DB and verify real writes. Do not hand-edit generated migrations/snapshots when tools can generate them; no fake provider claims.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
