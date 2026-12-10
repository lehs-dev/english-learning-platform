> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Implementation backlog

Each milestone implement vertical slices, update traceability, include tests and acceptance. Agent reads AGENTS.md, relevant skills, rules, UC and ADR. No invented APIs or unapproved business rule changes.

Xem [kế hoạch tích hợp](integration-plan.md), [trạng thái UC-01–30](uc-status.md) và [prompt theo owner](chatgpt-pr-prompts.md) để chọn công việc và gate theo head hiện tại.

| Milestone | Deliverables / dependency | Exit criteria |
|---|---|---|
| M0 Foundation | four layers, EF migration, local Identity, React shell, docs, CI, content slice | Restore/build/test, SQL Server, demo and authorization checks recorded in the [M0 report](verification.md) |
| M1 Identity and governance | verify email/reset, role editor, delegation/last Super Admin/audit, Teacher Partnership, profile | AUTH tests including revoke/race, Admin MFA before public, separate account activation |
| M2 Authoring | course/sections/block schemas, edit/reorder/preview, immutable version snapshot, review history, media rights | owner/lock/approve/publish, versioning tests |
| M3 Learning engine | enroll, session, typing/MCQ/fill, score/feedback, progress, resume | idempotent submission/completion; version fixed; E2E learner |
| M4 Retention | vocabulary entry/sense, personal bank, due scheduling/log, daily plan | SRS due + ownership + retry tests |
| M5 Engagement/analytics | XP ledger, streak, goal, Teacher aggregate analytics | atomic/unique XP, timezone tests, small-cohort suppression |
| M6 Optional | grammar/dictionary/media, IPA, video, leaderboard, reports/reviews; AI architecture only (deferred integration) | individual AC; ranking privacy and licenses; AI-specific gates deferred |
| M7 QA/release | deployment ADR, security, real SQL integration, E2E, load/accessibility, recovery | NFR gates, demo, report |
| Teacher-guided | approved public Teacher profile → course offering/enrollment → scoped roster/progress → revoke/withdraw | [ADR 0002](../architecture/decisions/0002-teacher-guided-learning.md), effective authorization, verified E2E-13 on persisted relationships |

Use the [M0 report](verification.md) and the [local setup](../../README.md) to rerun the foundation checks. For later changes, list rule IDs, actor, permissions, invariants, transaction, API/UI, tests, migration and risks in each change plan.

Áp dụng [chính sách đã duyệt](../architecture/database/policies-rollout.md) cho Teacher Partnership, Legacy Creator, SRS, XP, leaderboard và AI. Ưu tiên một lát cắt Teacher-guided dùng chung learning engine. Việc giao bài, nhận xét cá nhân, lớp học và lịch dạy thuộc backlog sau ADR 0002. Payment, booking, live call, chat realtime và manual grading cần quyết định phạm vi riêng.

M1 / UC-01: registration + 24h email confirmation, resend, Learner account and AccountState, SMTP/Mailpit; see [UC-01 notes](uc01-registration.md). Password recovery, workspace isolation, Teacher provisioning and admin hardening remain separate M1 tasks.

M1 / UC-02: [đăng nhập, reset và session protection](uc02-authentication.md), Auth Modal chung UC-01/02, token reset 30m, session 8h/30d, stamp revocation và notification. No migration. Teacher login/recovery, Admin MFA, audit and broader workspace isolation remain separate tasks. Every implementation PR includes substantive src/, tests/, docs/ changes per AGENTS.md.

M1 / UC-03 [Learning Profile](uc03-learning-profile.md): mandatory onboarding before enroll/study, preferences and Settings. Muse 1 reuses guard and profile source; Placement Test extension pending skill coverage, item bank, scoring/calibration, retake and privacy. No assessment table now.

## Roadmap Phase 2

Giữ milestone M0–M7 để trace delivery. Slice biểu diễn thứ tự tích hợp theo phụ thuộc sản phẩm. Core MVP gồm luồng tự học có thể chạy độc lập và lát guided sau phê duyệt. Public release có cổng vận hành và security riêng. [Integration gates](integration-plan.md) · [Owner decisions](../architecture/database/policies-rollout.md#phase-2-owner-decisions)

| Slice | Milestones liên quan | Scope và dependency | Cổng nghiệm thu |
|---|---|---|---|
| 0 Foundation | M0/M1/M2 | #26/#53, #43 theo baseline, CI, model migration coordination, #52/#34 canonical policies, guard, current RBAC/MFA. | Exact head Release/SQL/HTTP, Studio/Catalog regression, no pending model changes. Security baseline trước khi bật privilege. |
| 1 Learning foundation | M2/M3 | #31 → #44 → #42 → #25 content lifecycle. #45 → #39 → #27 + #51/#32 → #36 → #40 engine. | Create/edit/preview/submit/review/publish/clone, start/ACK/answer/pause/complete/progress và Test secrecy. E2E-05–08. |
| 2 Self-learning UX | M1–M4, M6 basic Grammar | Guest/auth/onboarding, Learner Home, sidebar và focused shell, typing, Vocabulary/SRS, basic Grammar. #48/#50/#33 và committed facts. | E2E-14/15/19/20/23/24. Module nav gate theo actual API, học liệu EStudy. |
| 3 Structured learning | M3–M5/M6 ranks | Curriculum D03, Daily Plan D04, Goal/Progress, #38 XP/streak trước #37 leaderboard. | E2E-10/16/17, no duplicate facts và privacy. |
| 4 Teacher-guided MVP | M1/M2/M3 | #20/#22 protection, #21 separate activation, TG-01 profile → TG-02 Offering/Enrollment/Relationship → TG-03 scoped progress. | D01/T01–T08 theo feature, E2E-04/13/22/25 và capacity/cutoff/revoke. |
| 5 Guided extensions | M3–M6 | TG-05 Assignment, Teacher feedback, notifications và Day Plan integration khi D02/D04 được duyệt. | E2E-21 own scope, shared session and one fact/XP. |
| 6 Additional tools | M6 | #41/P-14, IPA, Reading/Translation, #24/#47 video, placement/level-up, approved Interaction/Difficulty. | D05/D08–D11, caption/permission/lexical rights, actual API/Chromium khi có UI. |
| 7 Extended governance | M2/M6/M7 | #46 intake → #23 moderation/TG-04, #35 aggregate và Issue #19 policy, privacy controls. | E2E-11/12, private no-store, suppression và audit atomic. |
| 8 Optional/social | Post-MVP | Friends/profile/feed, product feedback board, personal video import sau decisions. | D11/D12/D13, opt-in, rights, rate limits và removal of stale exposure. |
| 9 Release readiness | M7 | Security/data/QoS, SQL upgrade, accessibility/performance, restore, privacy/legal, production guard release decision. | Evidence trên exact final SHA, backup/restore thực, DPI/retention/rights được xác nhận, owner release approval. |

**Core MVP.** Slice 0–2 tạo vòng học ổn định với vài bài gõ câu, Grammar và SRS. Scope guided MVP của Slice 4 giữ engine chung. Mở các phần Home/progress dựa dữ liệu thật dần theo Slice 3. Leaderboard và extensions mở khi dependency đạt từng phần.

**Đồ án demo.** Fixture hợp pháp, dùng email local qua Mailpit và một course có lesson tương tác. Demo Guest → Learner → published lesson và content Studio → Admin → publication trên DB cô lập. Chỉ demo guided với bản tích hợp có policy đã duyệt và E2E-13. Nếu còn chờ, dùng bản đặc tả để trình bày scope và ghi rõ phần demo đang chạy.

**Post-MVP.** Deferred social, advanced media/assessment, board và personalization tùy nhu cầu. Payment/fees/commission/payout/subscription, booking/calendars, live call/chat, classroom, grading mở, AI runtime, teacher-exclusive content và ingest chưa có quyền cần quyết định đổi scope.

**Public release.** Governance, MFA/recovery, account isolation, scoped audit, D11 và D16, E2E/SQL fresh/populated, backup/restore và operability. Deploy/migration production là phê duyệt riêng. [E2E](../testing/acceptance-test-plan.md)
