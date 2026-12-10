> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Non-functional Requirements — Academic Demo

Active: visual fidelity/responsive, successful build/start, working SQL Server persistence/reset/seed, basic auth/role/ownership, safe errors, local permitted assets, stable demo and actual browser rehearsal. No throughput/SLA/production accessibility certification, security rollout, monitoring or RPO/RTO target. Preserve existing protections where practical. See [demo policy](../integration/DEMO-FIRST.md) and [checklist](../integration/DEMO-CHECKLIST.md).

## Historical production-oriented NFRs (superseded where conflicting)

# Non-functional Requirements

Mục tiêu đề xuất, chưa được đo.
| ID | Requirement | Verification |
|---|---|---|
| NFR-01 | p95 API thông thường <500ms ở 20 concurrent users, DB local có 1000 courses/10000 lessons; không tính AI/media | Load test ghi cấu hình, dataset, p50/p95/errors |
| NFR-02 | Responsive 360/768/1280px, không overflow ngang | Playwright/device/manual |
| NFR-03 | Hướng WCAG 2.2 AA; contrast 4.5:1 text thường, keyboard/focus/labels, reduced motion | axe + manual keyboard/reader |
| NFR-04 | Auth server, deny default, ownership, CSRF, rate limits, TLS prod, secret store | security integration tests |
| NFR-05 | No duplicate progress/XP/review, atomic constraints | SQL Server race tests |
| NFR-06 | Resume persisted session, retry idempotency | network interruption E2E |
| NFR-07 | Data minimization, consent, export/delete policy, no PII logs | privacy review |
| NFR-08 | Inward dependencies; domain isolated | architecture tests |
| NFR-09 | Unit/integration/E2E cover rules and negatives | trace matrix |
| NFR-10 | New exercise type does not break others | registry/contract tests |
| NFR-11 | Correlation id, audit, failed requests, usage metrics, alerting | operational test |
| NFR-12 | Restore backup on isolated SQL Server; target RPO 24h/RTO 4h for demo | recovery drill |

Public release additionally requires identity confirmation/recovery, admin MFA, session revocation, role escalation safeguards, audit and moderation, media licensing/security, dependency audit, deployment HTTPS/secrets, backup restore, accessibility and privacy review. Starter explicitly blocks non-Development startup; no public deployment supported.
