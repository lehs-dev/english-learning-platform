> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Approved policies, migration roadmap and verification

Các quyết định A01–H01 đã được chủ dự án xác nhận ngày 03/12/2026. Bảng dẫn đến các quy tắc chuẩn và acceptance cho từng hợp đồng dữ liệu. Migrations, diagrams và dictionary vẫn cần thiết kế theo từng slice, kiểm tra trên SQL Server và đối chiếu [trạng thái runtime](../../delivery/uc-status.md).

## 1. Decisions đã duyệt

| Quyết định | Nguồn chuẩn | Hợp đồng dữ liệu và acceptance |
|---|---|---|
| A01 / P-09 — RBAC | [AUTH-001–012](../../business/rules.md#authorization-rules) · [Super Admin](../../business/authorization.md#a01--super-admin-và-delegation) | Serialize các security mutations trên cùng transaction boundary và lock contract. Grant hiện hành, target, audit và last-Super-Admin recheck trước commit. Exact capabilities, lifecycle, grantable scope và epoch theo GV01/GV02/GV04/GV08. |
| A02 — Suspend/reinstate | [Authorization](../../business/authorization.md#a02--suspend-và-reinstate) | Persist trạng thái riêng với lockout và revoke. Kiểm deny trên cookie cũ, account link isolation và admin scope. |
| A03 — Admin MFA | [Admin MFA](../../business/authorization.md#a03--admin-mfa) | TOTP 30 giây ±1 step, race-safe proof/recovery consumption, password step-up/rotation và authorization-epoch binding. GV05 chốt TTL/rate-limit/step-up; verify chống stale proof ở full flow. |
| A04 — Teacher Partnership | [Teacher Partnership](../../business/authorization.md#teacher-partnership) | Single pending, immutable reviewed submission, Teacher account riêng và tự đặt mật khẩu. Atomic provisioning, audit và in-app notice. Activation, TTL, reissue và recovery theo GV06/GV07. |
| B01 / P-03 — Modes | [Learning modes](../../business/rules.md#learning-modes-evaluator-và-scoring) · [ADR-0003](../decisions/0003-learning-attempt-modes.md) | Session activities phải biểu diễn required unscored instruction ACK. Pin Reveal state và phân biệt final retry theo mode với request replay. Test response giữ kín rubric trước Complete. |
| B02 / P-13 — Evaluator | [Evaluator](../../business/rules.md#learning-modes-evaluator-và-scoring) | Pin schema/evaluator versions, cất answer key riêng khỏi view. Test normalization, stable IDs, unknown version, wrong final và invalid schema không tạo attempt. |
| B03 / P-02/P-06 — Session và active time | [Lifecycle](../../business/rules.md#session-lifecycle-và-active-time) | Unique open session theo enrollment + lesson, explicit abandon. Enforce guard 120 giây từ server clock, lock/revision cho state race và loại interval overlap ở cấp Learner. |
| B04 / P-01 — Scoring/progress | [BR-022–029](../../business/rules.md#learning) | Threshold 0–100, pin value/source/policy version. Test 79.999… vs 80 trước round, max=0, owner/draft scope và atomic completion result/progress/fact. |
| C01 / P-08 — Logical identity | [Logical identity](../../business/rules.md#logical-identity-publication-và-review) | Mapping logical/physical dựa trên provenance, manual remediation khi ambiguous, stable logical section trước XP. |
| C02 / P-07 — Publication | [Publication](../../business/rules.md#logical-identity-publication-và-review) | Atomic unique active publication và explicit emergency access block. Kiểm quyền old enrollments trong supersession và preservation khi takedown. |
| C03 — Review governance | [Review](../../business/rules.md#logical-identity-publication-và-review) | Immutable closed rounds, bind approval với round/revision, bảo toàn contributor provenance và chặn lịch sử tự duyệt/tự publish. |
| D01 / P-14 — Dictionary rights | [Quyền nội dung](../../business/rules.md#quyền-nội-dung-và-media) · [Retention](../../business/rules.md#retention) | UC-10 sở hữu canonical bank và save. UC-11/12 reuse. Evidence quyền riêng cho từng loại asset trước ingest. |
| D02 / P-14 — Media | [Media](../../business/rules.md#quyền-nội-dung-và-media) | Immutable identity, private bytes, scan state, version entitlement và quarantine sau publish. Allowlist/size khởi điểm xác minh cùng infrastructure ADR. |
| E01 / P-04 — XP | [XP](../../business/rules.md#xp-daily-goal-và-streak) | Unique source keys, exact reversal liên kết original grant và logical lesson/section keys. Giữ +50 sau khi stable logical section mapping sẵn sàng. |
| E02 / P-06 — Daily goal/streak | [Study day](../../business/rules.md#xp-daily-goal-và-streak) | Snapshot goal/timezone, normalize UTC/local interval, validate DST và multi-device. Streak tính từ committed qualified facts. |
| P-05 — SRS | [Retention](../../business/rules.md#retention) | Pin P-05/v1, atomic schedule + log, lưu old/new stage/due và WasDue. Dùng UTC server, check boundary và retry. |
| E03 — Leaderboard | [Leaderboard](../../business/rules.md#leaderboard) | Kỳ half-open UTC từ timezone đã duyệt, projection chỉ dùng committed ledger, rank ties, alias opaque ổn định trong kỳ và privacy invalidation. |
| F01 / P-11 — Course reviews | [Reviews](../../business/rules.md#course-reviews-và-reports) | Unique Learner + logical course, eligible enrollment status, revisions/idempotency và public aggregates. |
| F02 — Reports | [Moderation](../../business/rules.md#course-reviews-và-reports) | Typed course FK, separate intake/mutation keys, scoped queue, assigned state và audited terminal outcome. |
| F03 / P-11 — Teacher analytics | [Teacher analytics](../../business/rules.md#teacher-analytics) | Pinned version, sealed closed UTC month, 5 distinct Learners trên từng denominator. Verify suppression/differencing và scope revoked. |
| G01 — Admin analytics/policy | [Admin analytics và policy](../../business/rules.md#admin-analytics-versioned-policy-và-privacy) | Read-only committed metrics và separate policy slice. Atomic active threshold version, approval immutability, pinned consumers và audit. |
| G02 / P-10 — Privacy/retention | [Privacy](../../business/rules.md#admin-analytics-versioned-policy-và-privacy) | Verified requests và pseudonymous retention theo căn cứ. Thị trường, độ tuổi, retention, legal hold và backup erasure cần chốt trước public. |
| H01 / P-12 — M6 và AI | [FR-23/24](../../requirements/functional.md) · [AI](#54-ai--deferred-architecture-only-approved) | Grammar reuse engine, IPA/Dictionary cần quyền nguồn, Video có thể dừng ở contract, leaderboard sau XP. AI ngoài runtime M0–M7. |

## 2. Migration roadmap

| Milestone | Expand / backfill / contract | Verification / dependency |
|---|---|---|
| M0 | Không đổi InitialCreate đã dùng. Snapshot và migration history là nguồn hiện hành. Inventory dữ liệu dev/shared trước M1. | Review schema SQL thực tế vs EF snapshot; backup restore nếu có dữ liệu cần giữ |
| M1 Identity | Thêm AccountStates/RoleStates/Profile/Audit/Catalog; consent ngoài AI cần purpose duyệt riêng; Teacher application/provisioning/activation and in-app notifications; backfill mỗi existing user/role, derive current claims, phát hiện unknown/duplicate, không tự nâng quyền. PermissionCode nullable trước, populate from exact whitelist; kiểm tra malformed/truncated/collation conflicts; thêm constraint/index sau. Role manager and adapter dual write trong transition. | FR01/02/20/21; email/recovery/MFA/revocation gates, last-admin race (2 separate contexts), delegation audit rollback. Block public deployment |
| M2 Content | Tạo Courses từ distinct CourseId, xác nhận owner consistency/author FK; stop on orphan or ambiguous owner. Thêm logical lesson per existing lesson, default section per version preserving order; tạo text block từ instruction, giữ original Ids; verify roundtrip. Backfill topics empty, review/publication rows từ facts có timestamp/actor thật; nếu thiếu evidence, giữ legacy projection và provenance hoặc manual remediation, không fabricate. Add composite keys/FKs after valid backfill. Dual reads/writes if mixed deployments; drop legacy only after verification and approval. | Compare counts, IDs, text hashes and published visibility before/after; no content rewritten; unique race, review/self-review provenance, clone, old API compatibility |
| M3 Learning | Add policy versions after approval, enrollment/session/activity/submission/progress/interval. No historical enrollment invented. New feature gated until snapshot schema and authoring invariants stable. | FK wrong version/lesson/exercise rejected, idempotency race, terminal session, complete no pass, preview no data, scoring deterministic |
| M4 Retention | Add vocabulary/sense, learner bank, logs, asset links as needed; licensed ingest only. No assumption existing persisted SRS. | UTC due, early, policy pin, wrong owner, duplicate review, concurrent schedule |
| M5 Engagement | Add ledger/daily activity, compute projection; approved policy for migration from intervals; no retroactive XP by default. Stable logical section mapping và provenance trước section rewards. | XP first logical lesson across versions, reversal race, nonoverlap intervals, timezone boundaries, small cohort privacy |
| M6 Optional | Media rights/scanning, review/report và leaderboard sau committed XP ledger. Grammar reuse existing exercises. Dictionary/IPA cần nguồn được duyệt. Video runtime tùy ưu tiên. AI architecture-only. | Moderation, ranking/privacy/permissions; AI-specific gates deferred to future approved integration |
| M7 QA/release | No automatic prod migration. Review idempotent script, plan backups/downtime/locks, deploy expand first then code/backfill/contract, verify restore and NFRs. | Real SQL performance/security, accessibility/API E2E, release checklist and rollback rehearsal |

Backfill is rerunnable, bounded batch, checkpointed for large datasets; record counts/checksums and orphan reports. No silent fixes: invalid data goes to manual remediation report, don't make up user IDs, publish time, reviewer history, or legal consent. For M0 small dev data, explicit user approval may permit clean rebuild, not assumption. Preserve old app compatibility across shared release; migrations are coordinated across ChatGPT/Muse, one owner per migration, no parallel snapshot rewrite. Roll-forward fix preferred; Down only if proven lossless; restore backup tested for destructive recovery. Do not run against production without authorization.

## 3. SQL Server verification matrix (future implementation)

| ID | Scenario | Expected result |
|---|---|---|
| DB-T01 | Concurrent registration same normalized email | One succeeds, one controlled conflict; no duplicate user |
| DB-T19 | Concurrent partnership approve/retry, failure before notification | One Teacher account/link, no privilege on Learner, no partial writes |
| DB-T20 | Foreign/expired/replayed activation, cross-workspace API access | Deny; no password disclosure; separate sessions; only intended Teacher active |
| DB-T21 | Rejected application edited/resubmitted | New pending revision linked to rejected evidence; one pending; no grants |
| DB-T02 | Two transactions revoke/suspend last qualifying admins | Serialize; at least one remains; rejected tx no audit of success |
| DB-T03 | Self-grant via role edit or removed contributor self-review | Deny including indirect change; no partial write |
| DB-T04 | Reorder concurrent draft edits / submit stale revision | One wins, other conflict; unique positions valid, revision changes |
| DB-T05 | Concurrent publication switch | One active row; old snapshot unchanged; old learner progress readable |
| DB-T06 | Enrollment points version A, session lesson version B; exercise mismatch | Composite FK rejects; ownership tests app-level too |
| DB-T07 | Same idempotency key same/different payload under race | Original response / 409; exactly one result and XP |
| DB-T08 | Complete required activity missing, all wrong, max=0, threshold boundary | Reject missing; completed not passed; passed null for zero max; exact threshold |
| DB-T09 | Mismatched progress last session or concurrent finalization | FK or optimistic conflict; one durable final outcome |
| DB-T10 | SRS duplicate key, early review, concurrent recall | One log/schedule; no early XP; no foreign learner writes |
| DB-T11 | Clone version and complete same logical lesson, reversal twice | First award only; one reversal, total accurate |
| DB-T12 | Server-observed activity giữa nhiều session/thiết bị, local midnight, DST và timezone change | No double active seconds/day; historical date remains |
| DB-T13 | Audit/ledger append-only, delete course/user with history | Reject unsafe delete; no secret in audit; privacy workflow only |
| DB-T14 (deferred until AI approval) | Quota parallel reserve/settle, provider timeout, revoke | No overspend; idempotent settle, pending not incorrect, consent gate |
| DB-T15 | Outbox two workers / lease expiry / duplicate event | Atomic claim, idempotent consumer, bounded retries, audited replay |
| DB-T16 | Fresh DB apply all, upgrade M0 fixture, script twice | Correct counts/keys, no pending model changes, data preserved |
| DB-T17 | Backup/restore isolated server | Restore tested; measured RPO/RTO, not target-only claim |
| DB-T22 | Test final submission, exact replay, Reveal, required acknowledge | Test chỉ ACK trước Complete. Không tạo attempt trùng. Reveal ghim 0 điểm và required instruction cần ACK riêng. |
| DB-T23 | Emergency takedown sau khi Learner đã enroll/start, media bị quarantine | Chặn access và learning mutations theo BR-016, giữ results/history và metadata. |
| DB-T24 | MFA replay/regrant, failed recovery consumption, concurrent verification | Old proof bị từ chối. Tối đa một lần dùng proof/recovery code. Rollback không để trạng thái mồ côi. |
| DB-T25 | Versioned policy activation đua với request pin threshold | Một Active version. Audit atomic. Consumer đã pin giữ dữ liệu cũ. |
| DB-T26 | Review/report uniqueness, withdrawn-only, moderator scope và terminal state | Không tạo duplicate. Visible course report không cần enrollment. Không lộ PII/raw reason ở queue. |
| DB-T18 | Catalog/due/progress/analytics load dataset per NFR01 | Actual p50/p95/error, plans/indexes reviewed; no PII in Teacher analytics |

Use actual commands from AGENTS.md/README/CI: dotnet restore/build/test/format; dotnet tool restore; EF migrations script --idempotent, database update, has-pending-model-changes with actual StudyDbContext paths; SQL Server 2022 real provider, separate transactions and contexts. No EF InMemory/SQLite substitute. Use integration fixtures and deterministic clocks, check failure leaves state unchanged; measure query plans and realistic dataset. Do not report these tests as run in this design PR.

## 4. Release sign-off checklist

- Reconcile BR/AUTH và ADR trước khi đổi schema hoặc behavior. Tạo migration bằng EF CLI và giữ lịch sử đã áp dụng. Một owner điều phối migration names/timestamps, shared model snapshot và lock contracts. Rà soát SQL script, fresh database và populated upgrade riêng.
- Ghi nhận bằng chứng trên đúng integration head cho SQL, HTTP authorization/CSRF, Chromium, rollback/concurrency và cross-feature acceptance. Kiểm security guards, service credentials, TLS, migration/restore, license, privacy và NFRs trước public.
- Kiểm chứng activation của catalogue GV08 và recovery controls, privacy/legal obligations và service/license approvals ở phần liên quan. Xác minh các mốc rate-limit và media sizing khởi điểm trước release.
- Teacher-guided relationship và access chi tiết đi theo [ADR-0002](../decisions/0002-teacher-guided-learning.md). Dùng enrollment, learning engine và history hiện có khi đủ authority và policy.

## 5. Review follow-up — quyết định chủ dự án 03/12/2026

### 5.1 Scoring và Teacher — approved

[BR-024 và BR-028](../../business/rules.md#learning) là nguồn chuẩn cho threshold/pinning và atomic completion. [Authorization](../../business/authorization.md) quy định Teacher scope và contributor provenance.

### 5.2 Learning Session — approved core

[BR-019–029](../../business/rules.md#learning) quy định lifecycle, exact replay, guard và mode-specific final attempt. Dictionary/ERD phải đủ cho required instruction ACK và Reveal state khi đưa vào migration.

### 5.3 Leaderboard — approved participation, periods, anonymity

[BR-043/044](../../business/rules.md#leaderboard) quyết định visibility, ranking, anonymity và reversal. Ví dụ kỳ ngày 03/12/2026 là UTC `[2026-12-02 17:00, 2026-12-03 17:00)`.

### 5.4 AI — deferred, architecture only (approved)

M0–M7 duy trì deterministic grading. AI port/adapter, provider/model SDK, external requests, credentials, endpoints/UI, migration/tables/worker, quota và consent gửi AI thuộc thiết kế tương lai. Giữ AI schema/ERD làm tài liệu tham chiếu.

Nếu được duyệt ở milestone sau, các candidate purposes là LearnerExplanation, OpenAnswerAssessment và TeacherDraftAssist. Recheck consent theo purpose trước dispatch. Reserve quota atomically trước external call, settle idempotently theo usage có căn cứ, giữ timeout ambiguous ở pending và review bởi người trước publish. Provider, units, retries, retention và appeal cần decision riêng.

### 5.5 Remaining questions

Chốt chính sách Teacher-guided trước release theo ADR-0002. Xác minh thị trường/độ tuổi, quyền nguồn, obligations/retention, backup erasure/legal hold, provider/region và phương án hỗ trợ đã phê duyệt trước khi bật các luồng tương ứng. Các chủ đề kỹ thuật cần chốt gồm triển khai capability/grantable scope đã duyệt, operational recovery authority/runbook, media limits/scanner và rate-limit integration. Các quyết định đã duyệt trong mục 1 áp dụng khi thiết kế cơ chế tương ứng.

## 6. Teacher partnership onboarding (Review 3 + partnership review)

[Contract Teacher Partnership](../../business/authorization.md#teacher-partnership) quy định review, cấp tài khoản riêng và workspace isolation. Activation, TTL/reissue và independent recovery channel theo GV06/GV07; lost-all-channel support giữ operational gate. Khi migrate, giữ Learner UserId, grants và dữ liệu. Backfill Creator legacy cần review và provenance. Username login cần đi cùng xác minh unique indexes và regression của Learner email login. Mở recovery route sau khi channel và authority đã đủ nghiệm thu.

## Phase 2 policy conflicts

A01–H01 ở mục 1 áp dụng cho runtime EStudy. Observations trong bảng nối tới [feature parity](../../product/feature-parity.csv). Owner decision chỉ cần khi đề xuất đổi hoặc mở rộng policy.

| Conflict | Evidence tham chiếu hoặc runtime | Policy EStudy và cách xử lý | Decision |
|---|---|---|---|
| PC-01 | README điểm danh, C23 §1.2 và ảnh 17 có nút/dãy ngày, tác giả chưa thử hiệu ứng XP/streak. | E01–E03. Check-in độc lập, XP và qualified study day chỉ từ facts được duyệt. Exact reversal và no retroactive grant. | Đã duyệt, giữ policy |
| PC-02 | Ảnh 14 có AI/data sharing và feed switch. C23 §7 có dán link/text, AI. | H01/P-12. M0–M7 AI architecture-only và deterministic grading. Consent mở theo purpose nếu có decision riêng. | AI hoãn, D10/D12/D16 theo scope |
| PC-03 | C23 §3.5 đề xuất auto-add, chưa nộp lần flashcard. | D01/P-14 và BR-030/031. Explicit Add từ authorized source, cùng canonical sense bank và SRS state. | D06 ghi rõ policy hiện có |
| PC-04 | C23 §§2.5–2.6, 4.1, 6.3 và 8 có UI hỗ trợ, điểm, ghi âm, thử thách và difficulty. | B01–B04. LearningMode chi phối retry/hint/reveal/feedback, Test chỉ ACK trước Complete. Không chấm phát âm/dịch mở hoặc pin gameplay chỉ từ query. | D05/D07/D09/D10 cho extension |
| PC-05 | C23 §9.3 ghi intro level-up 20 câu, 80%. Placement chỉ thấy intro. C23 §2.1 có khóa. | Lesson threshold Global 80% theo B04, override Lesson > CourseVersion > Global, pin effective policy. Curriculum prerequisite, Assessment threshold, attempts và chuyển CEFR có scope riêng. | D03/D08 |
| PC-06 | C23 §§1.6–1.7, 10 đề xuất Teacher xem lớp/streak/feed, rank link tới profile. | E03, F03, G02 và T05 đề xuất. Anonymous alias không link profile, scope trước projection, separate aggregate vs scoped relation. | D01/D12 |
| PC-07 | C23 §§3/5/6/7/8 có assets, Oxford, báo/dịch, âm thanh/video và attribution, video 3/ngày, 30 phút. | D01/D02 P-14, quyền từng asset, evidence nội bộ và attribution public. Quota/provider chỉ sau phê duyệt. | D11/D14 |
| PC-08 | C23 §§5.3/6.3/13/14.4 có form URL không đổi, IPA page_gone, redirects Home. | Route map chuẩn hóa q, resolve canonical deep link có kiểm quyền, 404 unknown và alias thật của EStudy. | Thiết kế UX đề xuất |
| PC-09 | C23 §§1.8/11 đề xuất chat, đặt lịch, bình luận, review Teacher, lớp. | Scope lock. Design pattern cards có thể dùng cho discovery. Disputes dùng typed moderation sau duyệt. | D01/D02/D13, chức năng ngoài scope hoãn |
| PC-10 | Terms AIO mô tả độ tuổi, SLA, auto-purge, locale, thẩm quyền và hiệu lực riêng. | G02. Legal copy cùng privacy/export/delete/hold/backup policies của EStudy cần owner review. | D16 trước public |
| PC-11 | Main M0/#42 cho author publish sau independent approve trong một số trường hợp, #44 dùng legacy detail/fallback. | C03 yêu cầu publisher độc lập cả historical contributor/linked accounts, gắn đúng active round và revision. DB không tạo reviewer/timestamp giả. | Đã duyệt, branch needs integration |
| PC-12 | #27 chưa khóa final theo Test đầy đủ và #45/#39 chưa cùng full heads. | B01–B04, #51 Test final và exact replay. Các biến thể ACK, result embargo, idle và atomic completion cần cùng head. | Đã duyệt, branch needs integration |

<a id="phase-2-owner-decisions"></a>

## Owner decisions D01–D16

Chủ dự án xác nhận D01–D16 trong Phase 3. Các mã này thuộc decision register Phase 2. Mục 1 tiếp tục định nghĩa policy A01–H01 và các mã D01/D02 về quyền học liệu. Trạng thái ở đây ghi mức phê duyệt. Trạng thái runtime theo [UC status](../../delivery/uc-status.md), [integration plan](../../delivery/integration-plan.md) và acceptance trên SHA đang xét.

| ID | Trạng thái Phase 3 | Hợp đồng đã xác nhận | Gate còn lại |
|---|---|---|---|
| D01 Teacher-guided | **Accepted T01–T08.** | Teacher Partnership cấp account riêng. Approved public profile có allowlist. Offering gắn logical Course, direct enrollment dùng lại Enrollment ghim CourseVersion và tạo Learning Relationship độc lập sau explicit sharing confirmation. Một active relationship mỗi Enrollment và optional capacity. Teacher chỉ xem committed facts trong exact relationship, loại session bắt đầu trước activation. End/revoke/suspend thu hồi quyền ngay và giữ self-learning history. Reinstate cần hành động chủ ý và consent mới để tạo quyền xem. | TG-01–04 sau Identity/RBAC/MFA, publication, progress và acceptance theo [ADR-0002](../decisions/0002-teacher-guided-learning.md). Payment, booking, live call và Teacher-exclusive content ngoài MVP. |
| D02 Assignment | **Accepted direction**, contract lát đầu đã xác nhận. | Một pinned Lesson của Enrollment trên active relation, instructions, optional due UTC và notice. Chỉ nhận committed fact từ session bắt đầu sau khi giao trong relation còn hợp lệ. Mặc định Completed, Passed nếu lesson có scored activities và capability. Late giữ fact, phân loại theo UTC. Cancel giữ audit/history, reassign tạo assignment có provenance mới. Nhận xét ngắn theo quyền, grade giữ nguyên. End/revoke chặn Teacher, Learner giữ history. | TG-05 sau TG-01–03, Daily Plan khi planner sẵn sàng. Typed chapter, collection và multi-activity để extension. [ADR-0007](../decisions/0007-teacher-assignment.md) |
| D03 Curriculum | **Accepted direction.** | Course cho track đơn module, composite Curriculum đa module có stable logical identity, versions, chapters và typed item references đã xếp. Learner selection pin composition version, chuyển path/version chủ ý và giữ history. Lát đầu cho chọn bài/chương hợp lệ và gợi ý next action. Progress dùng committed facts, takedown làm item unavailable. | Chốt schema theo slice và owner, E2E-17. [ADR-0004](../decisions/0004-curriculum.md) |
| D04 Daily Plan | **Accepted direction.** | Rule-based, một plan mỗi Learner/study day ghim date/zone/goal/algorithm. Ưu tiên resume → assignment gần hạn → due SRS → path item, trong budget và availability. Materialize có idempotency, GET đọc, regeneration giữ completed/in-progress hợp lệ và thay pending unavailable có lý do. Completion từ facts, estimate dùng cho planning. | Thuật toán version đầu và test cases trong ADR phải qua review trước code. [ADR-0005](../decisions/0005-daily-plan.md) |
| D05 Interaction Settings | **Accepted direction.** | Tách LearningMode, InteractionMode và Difficulty. Start ghim capability/variant đã version, Resume dùng snapshot. Thay đổi ảnh hưởng hành vi dùng restart chủ ý, unsupported combination từ chối trước mutation, legacy giữ behavior. ListenAndSpeak self-practice. Query chỉ preselect hợp lệ. | Non-default settings sau khi snapshot/learning stack ổn định. [ADR-0006](../decisions/0006-interaction-settings.md) |
| D06 Vocabulary Add | **Confirmed.** | Explicit Add và một bank entry cho một canonical sense của Learner. Retry giữ schedule, lesson completion không lưu từ tự động. | #48/#50/#33 phối hợp shared Add, rights và due review. |
| D07 Grammar Mastery | **Approved basic Grammar.** | Instruction + required ACK + MCQ/fill-blank/typing. Hiển thị Not started/In progress/Completed/Passed từ facts có thật. | Sau engine và E2E-20. Mastery nhiều bậc là extension. |
| D08 Assessment | **Approved roadmap.** | Placement khuyến nghị, Learner explicit accept hoặc giữ level tự khai. Level-up đánh giá progression eligibility. Hai purpose tách Lesson Test, bank versioned, lịch sử attempt riêng và threshold độc lập mặc định 80%. Retake tạo attempt, level đổi giữ history. | Exact blueprint, retake timing và question selection review trước runtime. Core Curriculum có thể đi trước. |
| D09 Pronunciation | **Approved direction.** | IPA, audio được cấp quyền, self-practice và local transient record/playback sau tương tác. Denied/unsupported có fallback, dừng mic khi thoát. | Rights/browsers/cleanup acceptance. Recording ở local transient, speech grading và external processing để ngoài MVP. |
| D10 Translation | **Approved direction.** | Original/licensed bilingual reading, sentence practice và authored sample. Deterministic grading chỉ cho authored accepted variants. | Rights và tests gồm free practice giữ unscored. AI semantic grading deferred. |
| D11 Content rights | **Confirmed P-14.** | Authored hoặc verified rights riêng cho text/example/IPA/audio/caption/video. Evidence nội bộ và public attribution. | Review nguồn cụ thể trước ingest, không suy quyền từ tên dataset hoặc nhãn open source. |
| D12 Social | **Deferred post-MVP.** | Friends, Public Profile và Activity Feed sau core learning/Teacher-guided. | Opt-in fields, block/report, limits và chống deanonymization của leaderboard trước mở. |
| D13 Product feedback | **Approved private intake.** | Typed content error, suggestion và abuse report dùng phù hợp workflow hiện có. | Private handling và quyền truy cập trước runtime. Public board/voting/comments hoãn. |
| D14 Storage/scanner | **Approved technical evaluation.** | S3-compatible abstraction, MinIO dev, scanner adapter như ClamAV, private objects và Pending/Ready/Quarantine. | Provider/region/quota/retention cần technical review. Không phát sinh dịch vụ trả phí hoặc config production. |
| D15 Recovery/support | **Approved principles.** | MFA recovery codes và verified audited support/break-glass khi mất mọi factor. Teacher dùng độc lập verified channel hoặc verified support. | Runbook, threat model, authority và acceptance trước mở recovery production. Password/email-only không cấp đường tắt MFA. |
| D16 Privacy/retention | **Approved architecture-first.** | Data minimization, verified export/delete, scoped disclosure, audit, backup/restore và legal hold. Giữ dữ liệu synthetic cho demo riêng. | Thị trường, age eligibility, legal notices, retention periods và production restore SLA là quyết định trước public release. Giữ no automatic purge. |

## Governance owner decisions GV01–GV08

Approved 05/12/2026. Canonical behavior ở [authorization.md](../../business/authorization.md); đây là decision register/acceptance trace, không phải specification thứ hai. Approval không đồng nghĩa implemented hoặc Verified.

| ID | Approved scope | Acceptance gate |
|---|---|---|
| GV01 | Seven-capability Super Admin union; structural vs operational; controlled bootstrap | Post-mutation structural eligibility, two-admin race, no zero-admin backfill |
| GV02 | Stable role lifecycle/revision; protected capabilities; explicit grantable allowlist; no self/transitive delegation | Active role projection, stale revision, self-edit/assign, dormant claims, audit rollback |
| GV03 | AllLearners/AllTeachers explicit scope; Admin protection by effective admin.access; suspend/reinstate | Stamp/epoch, old cookies, linked isolation, last-admin, current MFA/step-up |
| GV04 | Shared lock order and atomic affected-user epoch invalidation | Concurrent grant/revoke, stale proof, role edits across memberships, content revocation |
| GV05 | Exact MFA parameters, secure factor/recovery, bound session proof | SQL replay/race, HTTP and actual Chromium enrollment/rotation/step-up |
| GV06 | Actual reject/approve, separate Teacher, unique link, 72h one-use activation/reissue | Exact revision, no linked self-review, replay/expiry/rollback, separate login/workspace |
| GV07 | Controlled provisioning, independent verified Teacher recovery email; support/break-glass operational gate | Verified operator/runbook and audited recovery before public; no bypass |
| GV08 | Approved 29-code catalogue; activation distinct from membership | Exact matching, dormant claims reconciled, no automatic grants, per-action scope/MFA/tests/audit |
