# Functional Requirements / Traceability

M = Must, S = Should, C = Could. Partial = starter subset; Planned = no implementation. See the [UC-01–30 status](../delivery/uc-status.md) and [verification evidence](../delivery/verification.md).

| FR | Capability | Priority | UC | Rules | Status |
|---|---|---|---|---|---|
| FR-01 | Register/login/logout, session protection | M | 01,02 | 001–004 | UC-01 and UC-02 complete for email accounts (PR #5, #10): confirmation/resend, login/Remember Me, password recovery and session stamp revocation. Admin MFA and Teacher account flows are separate release work. |
| FR-02 | Learning Profile/onboarding | M | 03,14 | 005–007 | UC-03 and UC-14 complete for the profile, onboarding and goal/timezone settings (PR #16). Daily progress/snapshots and placement assessment remain extensions. |
| FR-03 | Catalog public/filter/preview | M | 04 | 012 | Public list, title/Level/Topic filters, stable pagination và preview đã triển khai trên learning candidate. [UC-04](../delivery/uc04-catalog.md) |
| FR-04 | Version-pinned enrollment | M | 05 | 019–020 | UC-05 complete (PR #9): idempotent enrollment pinned to a Published version and my enrollments list. |
| FR-05 | Learning session start/resume | M | 06,09 | 019–020,024–025 | Learning candidate có Start/snapshot, một phiên mở, revision, idle/pause/resume và khôi phục activity/attempt. Scope hiện tại pin Global 80%. Emergency access guard áp dụng cho text lesson. Lesson/CourseVersion override còn mở. [Learning candidate](../delivery/phase3-learning-candidate.md) |
| FR-06 | Exercise engine: typing, MCQ, fill | M | 07 | 011,021,059 | Learning candidate có deterministic submit, explicit restart, Study/Practice feedback và Test final/ACK-only. Hint/Reveal B01 đã qua SQL/HTTP/Chromium cục bộ. Explicit restart và Test final đã đạt trên CI của candidate. [UC-07](../delivery/uc07-submit.md) · [Evidence](../delivery/verification.md#phase-3-learning-candidate) |
| FR-07 | Completion, score, progress | M | 08,13 | 022–029 | Learning candidate có required ACK, immutable result, durable fact và Progress theo Enrollment. Chuỗi register → verify → onboarding → enroll → pause/resume → Complete → Progress đã qua Chromium 390 px với API và SQL Server thật. [Learning candidate](../delivery/phase3-learning-candidate.md) · [Evidence](../delivery/verification.md#phase-3-learning-candidate) |
| FR-08 | Personal vocabulary + SRS | M | 10,11 | 030–036 | Candidate retention có canonical sense, lưu kho chủ ý, tự nhớ nghĩa và P-05/v1 với schedule/log nguyên tử. Collection/group và nội dung demo có quyền còn thiếu. [UC-10](../delivery/uc10-vocabulary.md) · [UC-11](../delivery/uc11-srs.md) |
| FR-09 | Dictionary and audio | S | 12 | 017,030 | Candidate hỗ trợ search/detail tiếng Anh trên lexicon EStudy và Add chung. Đã qua SQL/HTTP/Chromium. Audio và provider ngoài còn gate. [UC-12](../delivery/uc12-dictionary.md#candidate-hợp-nhất) |
| FR-10 | Goal, XP, streak | S | 14,15 | 037–044 | Candidate ghi XP cho first lesson, first perfect, due SRS và Daily Goal. Home đọc study day và streak. Check-in độc lập đã triển khai, chờ CI. Section XP và exact reversal còn mở. [XP ledger](../delivery/uc15-xp-ledger.md) · [Study day](../delivery/uc14-study-day.md) |
| FR-11 | AI assist | C | 16 | 053–059 | Deferred: architecture only, no integration M0–M7 |
| FR-12 | Logical course review và scoped reporting | C | 17,29 | 048–051 | Planned |
| FR-13 | Course draft | M | 18 | 010,013 | UC-18 complete in current Creator Studio (PR #8): draft with optional Summary/Objective and up to three predefined Topics. |
| FR-14 | Section/lesson/block builder | M | 19,20 | 008–011 | Partial. UC-19 merged (PR #13), with a SQL reorder regression. UC-20 merged (PR #18) with instruction blocks and MCQ/fill-blank/typing; [PR #26 follow-up](../delivery/uc19-20-regression.md) fixes reorder, malformed-answer validation and SQL fixtures; behavior commit `5852e827` verified by 159 xUnit tests and six SQL/Mailpit jobs. Pending integration; this does not claim completion of other authoring or learning-engine UCs. |
| FR-15 | Media management | S | 21 | 017 | Planned |
| FR-16 | Preview mode | M | 22 | 011,037 | Partial: Studio shows a visual preview. Shared learner renderer and evaluator pending. |
| FR-17 | Review lifecycle | M | 23,26,27 | 012,018,045–047 | Partial: ReviewRequest và submission audit đã lưu. Queue và detail theo vòng/revision đã qua SQL/HTTP/Chromium. Decision/publish ghi audit và kiểm actor độc lập với dữ liệu provenance hiện có. Mở assignment, linked identities, supersession và takedown ở các lát cắt phụ thuộc. [UC-26](../delivery/uc26-admin-queue.md#candidate-hợp-nhất) |
| FR-18 | Versioning, supersession và emergency takedown | M/S | 24 | 014–016 | Candidate có clone giữ logical IDs, một publication active, atomic supersession và Learner history ghim bản cũ. Emergency block đã có cho text lesson. Resolution, media access và quy trình đổi learning objective còn mở. [UC-24](../delivery/uc24-versioning.md) |
| FR-19 | Teacher-scoped course aggregate analytics | S | 25 | 052 | Planned |
| FR-20 | Dynamic role management, suspension và Admin MFA | M | 28 | AUTH-001–012 | Partial trên main. Có DB role grants, local seed và account-state kiểm tra ở login/requests. Role mutation, audit, suspend/reinstate và MFA là release gates |
| FR-21 | Admin audit, moderation, read-only analytics và versioned policy | M | 28–30 | AUTH-008,051 | Planned |
| FR-22 | Daily plan recommendation | S | 03,13,14 | 006,027 | Planned |
| FR-23 | Grammar content + quiz | S | 07,20 | 011,059 | Candidate có danh mục CEFR, required ACK, quiz và trạng thái từ Progress đã kiểm qua E2E-20. Mastery nhiều bậc là extension. [D07](../delivery/e2e20-basic-grammar.md) |
| FR-24 | IPA, video, translation, leaderboard | C | 07,15,21 | 017,043–044 | Leaderboard đọc XP ledger đã commit và áp dụng privacy hiện hành, còn fraud exclusion và reversal. IPA/video chờ quyền nguồn và ưu tiên. [E03](../delivery/uc15-leaderboard.md) |

Starter acceptance: register separate Creator and Admin accounts, grant permissions, create a draft with a text lesson, submit, return or approve, then publish. Public catalog shows only Published courses. The M0 report records checks for missing permissions, foreign ownership, self-review, stale revisions and missing CSRF tokens.

## Policy traceability

| Policy | FR liên quan | Nguồn chuẩn |
|---|---|---|
| A01–A04 | FR-01, FR-13, FR-20, FR-21 | [Authorization, Teacher Partnership và Admin MFA](../business/authorization.md) |
| B01–B04 | FR-05–07, FR-16 | [Learning modes, lifecycle và scoring](../business/rules.md#learning) |
| C01–C03 | FR-03, FR-04, FR-17, FR-18 | [Logical identity, review và publication](../business/rules.md#logical-identity-publication-và-review) |
| D01–D02 | FR-08, FR-09, FR-15, FR-24 | [Quyền nội dung/media](../business/rules.md#quyền-nội-dung-và-media) và [retention](../business/rules.md#retention) |
| E01–E03 và P-05 | FR-08, FR-10, FR-24 | [Engagement](../business/rules.md#engagement) và [SRS](../business/rules.md#retention) |
| F01–F03 | FR-12, FR-19, FR-21 | [Review, moderation và Teacher analytics](../business/rules.md#governance) |
| G01–G02 | FR-01, FR-02, FR-19, FR-21 | [Admin analytics, policy và privacy](../business/rules.md#admin-analytics-versioned-policy-và-privacy) |
| H01 và P-12 | FR-09, FR-11, FR-22–24 | [Policy rollout](../architecture/database/policies-rollout.md#1-decisions-đã-duyệt) |

### Scope M6

Grammar dùng instruction và MCQ/fill-blank/typing qua engine chung. Dictionary dùng bank/SRS sau UC-10/11 và quyền nguồn P-14. IPA cần licensed pronunciation data. Video có thể chuẩn bị contract và hoãn runtime theo ưu tiên. Placement Test là extension riêng. AI và consent gửi AI hoãn toàn bộ runtime M0–M7. Classroom, manual assessment, lịch dạy, booking và payment cần quyết định nghiệp vụ riêng.

### Teacher-guided learning

Self-learning sử dụng được độc lập. Target Teacher-guided cho phép khám phá Teacher đủ điều kiện, xem profile và course, đăng ký course có Teacher và học bằng cùng engine/history. Teacher chỉ xem Learner và scoped progress theo approved learning relationship. Teacher Partnership chỉ cấp Teacher account và phục vụ authoring/assignment. Xem [gap analysis, backlog và release gates](../architecture/decisions/0002-teacher-guided-learning.md).

## Phase 2 extensions

[Feature parity](../product/feature-parity.csv) là breakdown có Acceptance, state và dependency theo màn. Các FR dưới mở rộng target, không đổi M0–M7 hoặc policy đã duyệt.

| FR | Capability và outcome | Priority | UC và rule | Status / slice |
|---|---|---|---|---|
| FR-25 | Guest landing/demo, shared shell, Learner Home, route hydration, module navigation và focused workflow. | M | UC-01–09, E2E-14/15/23/24 | Partial. Auth aliases/profile/catalog hiện có. Slice 2 sau engine và API theo module. |
| FR-26 | Curriculum versioned cross-module, chapter và own projection từ reusable activities. | S | UC-X01, BR-014/019/027–029, D03 | Candidate có lộ trình ghim phiên bản và shared lesson progress. Takedown chặn mở lesson và giữ progress. [UC-X01](../delivery/ucx01-curriculum.md) |
| FR-27 | InteractionMode/Difficulty được allowed theo activity, pin setting và giữ LearningMode rules. | S | UC-X03, BR-021–029, D05 | Accepted direction D05. Non-default runtime sau learning stack và snapshot ownership. |
| FR-28 | Vocabulary collections theo level/topic/group qua canonical sense và explicit Add. | S | UC-X04/UC-10–12, BR-030–036, P-14 | Candidate có collection, group, Flashcard, Recall, Recognition và shared Add qua E2E-19. [Kiểm chứng](../delivery/ucx04-vocabulary-collections.md) |
| FR-29 | Teacher Partnership, approved public profile/offering, guided enrollment/relationship và scoped progress. | M | A04, UC-X06, AUTH và T01–T08 | Accepted D01 và T01–T08. Slice 4 theo gate Identity, publication và committed facts. |
| FR-30 | Scoped Teacher Assignment dùng chung Lesson, Session, Result và committed progress facts. | C | UC-X07, D02, ADR-0007 | Accepted lát đầu D02. Slice 5 sau acceptance TG-01–03. |
| FR-31 | Placement và Level-up Assessment riêng version/purpose, optional level transition theo policy. | C | UC-X05, D08 | Accepted roadmap D08. Slice 6 sau blueprint, selection và retake policy. |
| FR-32 | Social/visibility và product feedback extension sau privacy/moderation approval. | C | UC-X09, D12/D13, BR-043/044/048–051 | Deferred Slice 8. |
| FR-33 | Publish legal notices phiên bản hiệu lực, verified privacy/export/delete/backup obligations theo owner. | M trước public | UC-X10, G02/D16 | Accepted architecture-first D16. Các quyết định public release thuộc Slice 9. |

FR-22 nối UC-X02 và Daily Plan ADR-0005. FR-23 Grammar cơ bản dùng instruction/ACK/quiz, mastery D07. FR-24 IPA, video, Reading/Translation và leaderboard theo UC-X08, BR-017/043–044, #24/#47 và D09–D11, không bật automatic speech/translation grading. [Decision register](../architecture/database/policies-rollout.md#phase-2-owner-decisions)
