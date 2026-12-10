---
name: react-frontend
description: Practical react frontend guidance for EStudy's local academic demo.
---

# react-frontend

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Adopt actual V6.2 into client/; preserve JSX/CSS/assets/mascot/interaction and responsive visuals. JS/JSX and TS/TSX may coexist. Do not rebuild from old V3 shell for architectural purity. Use real API adapter, existing auth/CSRF if practical, loading/empty/error, no silent mock fallback; local UI preferences and documented simulations allowed. Build and compare desktop/mobile screenshots; run real browser demo.

**16 GB local guard:** Read docs/integration/RESOURCE-LIMITS-16GB.md before any build/test/runtime. One heavy workload, sequential only; no solution-wide tests, local CI/act, SQL/Chromium matrices or production gates. Focused one-project/class tests with tests/demo-light.runsettings. This guard overrides any conflicting historical advice. Manual browser smoke with recorded results is acceptable. Do not claim skipped tests passed.
