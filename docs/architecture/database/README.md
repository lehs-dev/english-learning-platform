# Đặc tả thiết kế cơ sở dữ liệu EStudy V3 (M0–M7)

**Trạng thái thiết kế vật lý là Proposed.** [Policy A01–H01 đã duyệt](policies-rollout.md#1-decisions-đã-duyệt) và BR/AUTH là nguồn chuẩn, ưu tiên khi mapping/diagram cũ mô tả lựa chọn khác. Baseline M0 ở commit `9e5006f5dd82d9f1bedb15164642f43ff6f52f07`. Runtime được xác minh theo migration/EF snapshot và [UC status](../../delivery/uc-status.md). SQL Server 2022, EF Core 10.0.14 và .NET 10/C# 14 theo ADR-0001 tại baseline.

## 1. Mục tiêu và tiêu chí nghiệm thu

- Bao phủ FR-01–24, UC-01–30 và milestones M0–M7; phân biệt must/optional theo backlog, không triển khai tất cả cùng lúc.
- [Physical data dictionary](dictionary.md) định nghĩa cột, kiểu, nullability, default, PK, FK, unique/check/index; [ERD](erd.md) thể hiện cardinality, [policy & rollout](policies-rollout.md) ánh xạ policy đã duyệt tới thiết kế và acceptance gates.
- Bảo toàn dữ liệu M0, không sửa migration đã áp dụng; mọi đề xuất destructive hoặc breaking cần duyệt riêng. Mỗi milestone triển khai vertical slice với migration EF sinh từ model và kiểm thử trên SQL Server thật.
- Giữ bất biến của published snapshot, enrollment pinning, authorization, self-review, idempotency, lịch sử học và audit; không coi FK là thay thế kiểm tra nghiệp vụ.
- Nguồn chuẩn: [BR/AUTH](../../business/rules.md), [authorization](../../business/authorization.md), [UC](../../business/use-cases.md), [workflows](../../business/workflows.md), [FR](../../requirements/functional.md), [US](../../requirements/user-stories.md), [NFR](../../requirements/non-functional.md), [domain model](../../domain/model.md), [ADR-0001](../decisions/0001-baseline.md). Nếu có xung đột, BR/AUTH và ADR đã duyệt ưu tiên; mở ADR trước khi đổi hành vi.

## 2. Kiến trúc lưu trữ và phạm vi

Một database, một modular monolith, một StudyDbContext ở Infrastructure (có thể tách mapping theo feature). Domain không tham chiếu EF, không phụ thuộc tên bảng, không thao tác SQL. Application sở hữu authorization, orchestration và unit of work; query ports trả DTO projection. Không cross-context mutation tùy ý, không generic repository, event sourcing, DB riêng từng module hay service mới.

| Schema | Chủ sở hữu dữ liệu | Milestone |
|---|---|---|
| dbo (Identity), identity | Account, role grants, delegation, profile, Teacher partnership applications, separate account provisioning, activation, notifications, consent | M0–M1 |
| content | Course identity, contributor, version, logical lesson, section, block, exercise, publication, review | M0–M2 |
| media | Immutable media metadata và references | M2/M6 |
| learning | Enrollment, session, activities, submissions, progress, study interval | M3 |
| retention | Dictionary/sense, learner vocabulary, SRS history | M4 |
| engagement | XP ledger, daily activity/goal, leaderboard exclusion | M5/M6 |
| governance | Audit, reports, course reviews | M1/M6 |
| ai | Future reference: request, feedback, quota | Deferred beyond current M0–M7 |
| ops | Versioned policy, outbox khi cần durable external work | M1–M7 |

Catalog, dashboard, daily plan và creator analytics ban đầu là query projections, không có bảng nguồn thứ hai. Cache/read model chỉ thêm khi đo được nhu cầu; có thể rebuild từ nguồn chuẩn. Guest không tạo enrollment/session/progress. Không giả định multi-tenant: owner và learner scope bắt buộc; thêm tenant là ADR riêng.

## 3. Đối chiếu M0 và thiết kế target

M0 có 7 bảng Identity, content.CourseVersions, content.Lessons và lịch sử migration; unique filtered email/username, unique CourseId+Number, version+lesson position, GUID Revision, FK lesson cascade. AuthorId/ReviewerId chưa có FK DB. Identity role claims Type=permission là nguồn quyền. SRS chỉ pure policy. Xem migration InitialCreate, StudyDbContext và [M0 verification](../../delivery/verification.md); đây là bằng chứng của M0, không phải kết quả chạy mới.

| Hiện tại | Target / lý do | Tương thích |
|---|---|---|
| CourseId chỉ là GUID trên CourseVersions | Courses giữ identity/owner; tạo FK rõ ràng | Giữ GUID cũ; backfill, kiểm tra orphan |
| Lessons trực thuộc CourseVersion | Thêm Sections và LogicalLessons; lesson version mang cùng logical ID giữa các bản sao | Giữ Id, title/instruction/position; section mặc định có provenance, chuyển instruction sang block trước khi bỏ cột |
| ReviewerId, ReviewNote hiện hành | ReviewRequests lưu từng vòng; Version có thể giữ projection trong giai đoạn chuyển tiếp | Không suy diễn vòng duyệt đã mất; chỉ backfill bằng chứng hiện có |
| PublishedAt/Status trên version | Publications lịch sử phân phối, tối đa một active mỗi course | Backfill publication từ version Published; ngừng active không sửa payload |
| AspNetRoleClaims không giới hạn value | Giữ Identity framework, ràng buộc permission claim bằng thiết kế mở rộng | Không tạo bảng quyền thứ hai làm nguồn grant |
| Child cascade | Target NO ACTION cho history, explicit delete draft aggregate | Đổi behavior bằng migration sau khi kiểm thử |

## 4. Quy tắc dữ liệu và snapshot

Course là identity ổn định; CourseVersion giữ bản sao hoàn chỉnh. Section/lesson/block/exercise ID của snapshot mới phải khác; LogicalLessonId được giữ khi clone cùng bài, không tái sử dụng khi thay nghĩa/mục tiêu thành bài khác (policy P-08). FK composite ở dictionary chặn ghép version sai, kể cả khi application có lỗi. ContentVersion lifecycle: Draft/ChangesRequested edit; InReview khóa; Approved không edit; Published/Archived payload immutable. Status/metadata phân phối được chuyển theo workflow, không sửa nội dung/đáp án. PublishedAt là thời điểm publish đầu tiên, không ghi đè; Publication lưu cửa sổ phân phối. Media bytes được định danh bằng object key immutable/checksum, không overwrite nội dung đã tham chiếu. Vocabulary sense thay nghĩa phải tạo entry mới; sửa typo không hồi tố snapshot: lesson-vocabulary link pin label/meaning nếu hiển thị trong bài.

Lesson session luôn pin Enrollment+CourseVersion+Lesson, tập activity/điểm/policy copy lúc start; không lấy policy hiện hành khi chấm lại. Submission append-only; latest valid final AttemptNumber quyết định điểm exercise; lưu AcceptedSubmissionId, không đổi score của submission đã final. Một open session mỗi enrollment+lesson, tự Pause sau 120 giây inactivity; không xóa answers. AI pending chỉ là future design, không tích hợp M0–M7. Ngưỡng Passed mặc định 80%, Teacher (role riêng) có permission và phạm vi course được cấp cấu hình tại CourseVersion hoặc Lesson khi còn draft; ưu tiên Lesson > CourseVersion > global; pin effective threshold và source trong Session. Published snapshot không sửa trực tiếp. Session Completed độc lập Passed; no assessment => Passed NULL. LessonProgress là projection rebuild được, không thay lịch sử. XP append-only có source unique theo logical lesson, không theo version; reversal riêng. Leaderboard ngày/tuần/tháng/all-time tham gia bắt buộc với learner đủ điều kiện, ẩn danh chỉ đổi display identity, không đổi rank. StudyDate lưu timezone tại lúc ghi, không tính lại khi user đổi timezone.

## 5. Authorization và PII

Server derive Actor/UserId từ principal; permission union active roles, default deny; lookup grants hiện thời, không tin UI/cookie role. Scope ownership ở mọi use case/query; không cho gán quyền vượt grantable scope hoặc tự nâng quyền. Last-super-admin safeguard dùng một serialization lock chung cho mọi thay đổi ảnh hưởng effective grants, account suspension và role active; query lại sau lock trong transaction, từ chối nếu mất admin cuối cùng. Định nghĩa tập quyền Super Admin và delegation P-09 phải duyệt trước M1.

Self-review phải kiểm tra author/owner và toàn bộ người biên soạn snapshot (không chỉ contributor hiện hành); giữ ContributorSnapshot immutable từ submit; remove collaborator không xóa provenance. Review assignment nếu bật là điều kiện thêm, không thay permission. Public catalog chỉ active published, không expose answers/rubric, creator analytics chỉ aggregate, không PII.

PII: dbo.AspNetUsers, profile, submission text, media, consent, AI data, audit actor IDs. Không log password/token/answer/prompt nhạy cảm, không gửi PII AI khi thiếu consent. Payload ở provider phải qua minimization; object store private, access URL ngắn hạn theo scope. TLS, least-privilege DB user; deployment identity khác runtime identity; runtime không DDL, audit/ledger không update/delete thông thường (DB grant/operational controls + app). Export/xóa/anonymize theo policy P-10; account disable/tombstone thay hard delete khi còn history, không tự quyết thời hạn pháp lý.

## 6. Transaction và concurrency

| Use case | Cùng transaction | Conflict / recovery |
|---|---|---|
| Grant/revoke/disable | Identity grants/state, serialized last-admin check, audit, security stamp/version | Recheck effective permissions trong lock; rollback toàn bộ |
| Draft edit/reorder | Root Revision + children, provenance | Expected Revision mismatch 409; reorder dùng hai bước vị trí tạm hợp lệ hoặc offset trong cùng tx, không transient duplicate |
| Submit/return/approve | Version state, revision, ReviewRequest, contributor snapshot, audit | Chỉ một active request, self-review check cùng tx; stale 409 |
| Publish/unpublish | Course/Version revision, close old Publication, insert new active, audit | Unique filtered active course; serialize per course; retry chỉ sau re-read |
| Enroll | Verify active publication, enrollment unique | Duplicate trả enrollment hiện có; serialize với unpublish khi cần |
| Start/submit | Enrollment/lesson scope, session snapshot hoặc submission, activity và session revision | Unique session+key, compare hash; same returns original, khác payload 409 |
| Complete | Session result, progress, XP/vocab/daily changes nếu enabled, outbox nếu cần | Unique source; rollback cả tx; retry returns persisted result |
| Rate recall | LearnerVocabulary revision, review log, due XP nếu enabled | Same key same result, different payload 409; stale 409 |
| AI request/settle (future only) | Consent+quota reserve, request state/outbox; sau external call finalize feedback/usage | No external call trong tx; dedup provider result; failure pending/retry |
| Moderate | Report state, audit, publication nếu có quyền | Revision + authorization recheck; no partial success |

Revision GUID application-generated thay đổi ở root ngay cả khi child-only edit. Ledger/log append-only không cần Revision; unique constraints authoritative dưới race. SQL unique violations chỉ map 409 theo known constraint, không swallow mọi DB error. Idempotency key opaque case-sensitive, hash SHA-256 canonical request gồm operation/scope + payload; không tái sử dụng key cho intent khác, giữ response snapshot cần replay. No blind retry user intent; execution strategy retry toàn DB unit với idempotency; external work ngoài transaction. Outbox chỉ khi consumer tồn tại, lease/attempt/dedup event ID, dead letter và operator replay có audit.

## 7. Physical storage và query strategy

SQL Server Unicode NVARCHAR, GUID application-generated, datetimeoffset(7) UTC, date local StudyDate, decimal exact (không float cho điểm), bit flags. Dictionary ghi lengths đề xuất; domain validate input và JSON schema. JSON cho type-dependent prompt/rubric/settings, không nhét relational refs/permissions vào JSON. ISJSON chỉ kiểm syntax; typed validator kiểm schema. Phân tách prompt khỏi answer trong projection, không serialize aggregate ra client. Không index NVARCHAR(MAX), không lưu audio/video binary trong SQL. FK default NO ACTION, có index FK phù hợp access path; cluster PK mặc định theo EF baseline; theo dõi GUID fragmentation trước khi đổi sequential/cluster strategy. Chỉ thêm covering indexes theo actual plans, no speculative partitioning.

| Query | Leading index / ordering |
|---|---|
| Public catalog | active Publication + CourseVersion level/status; tie-break by Id; keyset |
| Studio | Course owner+Id; Version course+Number; contributor user+course |
| Admin review | ReviewRequest status+SubmittedAt+Id, assignee nếu filter |
| Resume | Enrollment+Lesson+Status+UpdatedAt+Id |
| Progress | Enrollment+Lesson unique; learner history via Enrollment |
| Due review | UserId+IsSuspended+DueAt+Id, server UTC |
| XP/history | UserId+OccurredAt+Id; unique UserId+SourceKey |
| Study days | UserId+StudyDate |
| Audit / reports | occurred time+Id; status+assignee+created time |
| AI quota (future only) | UserId+PeriodStart+Purpose; reserve atomic |
| Outbox claim | Status+NextAttemptAt+Id; lease expiry reclaim |

Use no tracking projections, bounded pagination, stable tie-breaker; no N+1, parameterized SQL. NFR-01 proposed p95 <500 ms (20 concurrent, 1000 courses/10000 lessons, exclude AI/media); measure with actual SQL and execution plans. NFR-12 demo RPO 24h/RTO 4h target only; encrypted backup, isolated restore drill, record results before release. No production auto-migration.

## 8. Traceability

| FR / UC | BR/AUTH | Primary tables | Gate |
|---|---|---|---|
| FR01–02 / UC01–03,14 | BR001–007, AUTH001–009 | Identity, AccountStates, Profiles, Consents | M1 duplicate email, revoke, race, recovery |
| FR03,13–18 / UC04,18–24,26–27 | BR008–018,045–047, AUTH010–011 | Courses/Versions/Sections/Lessons/Blocks/Exercises, Publications, ReviewRequests, Media | M2 no self-review, immutable clone, reorder |
| FR04–07,16,23 / UC05–09,13,20,22 | BR019–029,011,037,059 | Enrollments, Sessions, Activities, Submissions, Progress, Policies | M3 wrong snapshot, concurrent retry, complete≠pass, preview no write |
| FR08–09,22 / UC10–12,14 | BR030–036,017,027 | VocabularyEntries, LearnerVocabulary, ReviewLogs, DailyActivities | M4 owner, due, early review |
| FR10,19,24 / UC15,25 | BR037–044,052 | XP, DailyActivities, Profiles, Exclusions, projections | M5 no farm, timezone, privacy |
| FR12,20–21 / UC17,28–30 | BR048–052, AUTH001–012 | Roles/Claims, AccountStates, Audit, Reports, CourseReviews | M1/M6 last admin, delegation, audit |
| FR11,24 / UC16,30 | BR053–059 | Consents, AIRequests, AIQuotaBuckets, feedback, Outbox | M6 quota/consent, provider retry, deterministic fixed answers |
| All / M7 | NFR01–12 | all | real SQL race, migration, restore, performance, privacy/security |

## 9. Verification status

Design-only: source inspection and cross-document review; no runtime/schema changes, no migration or live SQL execution. M0 verification is historical. Before accepting physical implementation, run repository CI, real-provider integration, FK mismatch, unique races, immutable snapshot, permission revocation, retention/security, migration backfill and restore tests. See rollout for expected failures. Các policy chưa được chủ dự án xác nhận vẫn là proposed; no feature status changed.

Target: hai nhóm — platform end users (Learner, Teacher), platform management (Admin dynamic permissions). Teacher role riêng, Learner đăng ký đối tác qua Settings, Teacher được tự tạo/sở hữu khóa học, Admin phân công course. Creator là trách nhiệm authoring của Teacher, legacy role M0 cần migration được duyệt. Approved Admin decision, form fields, rejected reapply, distinct Teacher login and in-app notification (email future). Proposed secure activation and account link in dictionary M and policies section 6; original Learner retained, Teacher generated username and self-set password approved; recovery/activation TTL pending. Leaderboard Asia/Ho_Chi_Minh, default ShowName, anonymous option, no opt-out; guest visibility pending. SRS 7 stages approved. AI architecture-only, no AI runtime/migrations.

Teacher approval transaction: application decision + separate Identity account/Teacher role + pending activation + partner link + notification + audit; rollback together. Activation authenticates original Learner, requires recent reauth and unexpired one-time grant, sets Teacher password through Identity and consumes grant atomically. No credentials in notification. No implicit authorization from account link; Teacher owns content, original Learner retains learning facts. Teacher login by system-generated username approved, self-set password during activation; preserve Learner email login and unique normalized username/email indexes. Exact recovery contract pending. Current release no mail provider.
