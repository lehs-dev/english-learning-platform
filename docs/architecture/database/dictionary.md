# Physical data dictionary — target M0–M7

Trạng thái Proposed cho physical mappings. Tên cột/bảng là target trừ nhóm M0. Khi lựa chọn cũ bên dưới khác [BR/AUTH](../../business/rules.md) hoặc [policy A01–H01](policies-rollout.md#1-decisions-đã-duyệt), áp dụng policy đã duyệt và reconcile mapping trong migration theo từng slice. Xem [ERD](erd.md) và [đặc tả](README.md).

## Ký hiệu

Mỗi dòng bảng là một nhóm cột: `Tên:Kiểu[?][=default]`. Không có ? nghĩa NOT NULL; ? nghĩa NULL (default NULL nếu không ghi). Không ghi default nghĩa caller/application cung cấp, không có SQL DEFAULT. `=0/1` là default đề xuất cho SQL và domain; `=UTC` là thời gian server application, không lấy client; không dùng DEFAULT cho policy chưa duyệt. G = uniqueidentifier; I = int; L = bigint; B = bit; T = datetimeoffset(7) UTC; D = date; S(n) = nvarchar(n); J = nvarchar(max) JSON; H = binary(32) SHA-256; P = decimal(18,6) điểm; R = decimal(9,6) phần trăm; K = S(128) opaque case-sensitive (BIN2 collation); Rev = G application-generated concurrency token; Id = G PK supplied by domain/application. JSON: CHECK ISJSON=1 khi nonnull, schema version/size validate application. PK/UQ/FK/CK/IX là primary/unique/foreign/check/index. FK default NO ACTION, trừ Identity framework cascade hiện có; thêm IX theo FK khi không được cover bởi leading key. Alternate key (AK) là UQ dùng làm FK target. Composite FK gồm tất cả cột NOT NULL trừ các quan hệ tùy chọn có quy tắc all-or-none rõ. Tất cả UTC lưu offset +00:00; DB CHECK hoặc converter + real provider test. Vị trí 1-based; timestamp start <= end; mọi count/bytes/duration không âm. GUID không default random SQL; giữ Revision M0, root thay mỗi mutation. Không tự tạo các bảng optional trước milestone.

## A. Identity / M0–M1

Giữ bảng dbo và API Identity; không custom password/token store. Identity baseline columns theo migration InitialCreate:

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| dbo.AspNetUsers | Id; UserName:S(256)?; NormalizedUserName:S(256)?; Email:S(256)?; NormalizedEmail:S(256)?; EmailConfirmed:B; PasswordHash:S(max)?; SecurityStamp:S(max)?; ConcurrencyStamp:S(max)?; PhoneNumber:S(max)?; PhoneNumberConfirmed:B; TwoFactorEnabled:B; LockoutEnd:T?; LockoutEnabled:B; AccessFailedCount:I | PK Id; filtered UQ NormalizedUserName, NormalizedEmail WHERE NOT NULL (M0); Learner registration requires email; Teacher username login approved, email nullable pending recovery policy; do not impose global email NOT NULL; no raw credentials |
| dbo.AspNetRoles | Id; Name:S(256)?; NormalizedName:S(256)?; ConcurrencyStamp:S(max)? | UQ normalized name filtered not null |
| dbo.AspNetUserRoles | UserId:G; RoleId:G | PK both; FK Users/Roles cascade per Identity; IX RoleId |
| dbo.AspNetRoleClaims | Id:I identity PK; RoleId:G; ClaimType:S(max)?; ClaimValue:S(max)? | FK Roles cascade; IX RoleId; permission hardening below |
| dbo.AspNetUserClaims | Id:I identity PK; UserId:G; ClaimType:S(max)?; ClaimValue:S(max)? | FK Users cascade; IX UserId; not source of business permissions |
| dbo.AspNetUserLogins | LoginProvider:S(128); ProviderKey:S(128); ProviderDisplayName:S(max)?; UserId:G | PK provider/key; FK Users cascade; IX UserId |
| dbo.AspNetUserTokens | UserId:G; LoginProvider:S(128); Name:S(128); Value:S(max)? | PK first three; FK Users cascade; restrict secrets |
| dbo.__EFMigrationsHistory | MigrationId:S(150); ProductVersion:S(32) | PK MigrationId, EF-owned metadata |

M1 proposed extensions:

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| identity.AccountStates | UserId:G PK; IsSuspended:B=0; SuspendedAt:T?; SuspendedBy:G?; Reason:S(1000)?; Rev; UpdatedAt:T | FK UserId/SuspendedBy Users; CK suspended => timestamp/reason; suspension independent of Identity lockout |
| identity.RoleStates | RoleId:G PK; IsActive:B=1; Rev; UpdatedAt:T | FK Roles; active roles only |
| identity.PermissionCatalog | Code:K PK; Description:S(300); IsActive:B=1 | canonical server whitelist seeded/versioned from approved catalogue; code stable |
| identity.DelegationScopes | GrantorUserId:G; PermissionCode:K; GrantedByUserId:G; GrantedAt:T | PK grantor+code; FK Users/PermissionCatalog; IX GrantedByUserId; explicit scope not permission grant; proposed P-09 |
| identity.LearningProfiles | UserId:G PK; Level:S(8); Goal:S(500); Accent:S(32)?; DailyMinutes:I; TimeZoneId:S(128); LeaderboardDisplayMode:S(16)=ShowName; LeaderboardDisplayName:S(40)?; Rev; UpdatedAt:T | FK Users; CK CEFR A1–C2, minutes 5–180, display mode ShowName/Anonymous; IANA validation app; no participation opt-out; default ShowName approved |
| identity.ConsentEvents (mục đích ngoài AI phải duyệt riêng và AI future-only) | Id; UserId:G; Purpose:K; NoticeVersion:K; Granted:B; OccurredAt:T; RequestKey:K; PayloadHash:H | FK Users; UQ UserId+RequestKey; IX UserId+Purpose+OccurredAt+Id; append-only; latest decision deterministically ordered (serialize per user/purpose) |

M1 permission mapping: keep dbo.AspNetRoleClaims as sole grant source. Proposed narrow ClaimType to S(64), ClaimValue to S(256) only after validate all Identity claims and extension compatibility; add nullable PermissionCode:K as persisted computed column if feasible (CASE WHEN ClaimType = 'permission' THEN CONVERT(nvarchar(128), ClaimValue) COLLATE Latin1_General_100_BIN2 END); alternative noncomputed column explicitly maintained with CK consistency. Prefer noncomputed column with FK PermissionCatalog, CK permission claim requires nonnull code, exact binary value equality and length <=128; non-permission requires NULL. UQ filtered RoleId+PermissionCode WHERE PermissionCode IS NOT NULL. Avoid computed column FK incompatibility; final implementation chooses noncomputed and verifies Identity adapter populates it atomically. Existing RoleManager paths must be integrated, not bypass checks. No duplicate RolePermissions table. Serialize security mutations (transaction-scoped sp_getapplock or locked singleton; chosen after real SQL proof). Revocation and session invalidation in same commit.

## B. Content / M2

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| content.Courses | Id; OwnerId:G; CreatedAt:T; ArchivedAt:T?; Rev | FK Users; IX OwnerId+Id |
| content.CourseContributors | CourseId:G; UserId:G; AddedAt:T; AddedBy:G | PK CourseId+UserId; FK Courses/Users; IX UserId+CourseId; current authoring access |
| content.CourseVersions | Id; CourseId:G; Number:I; AuthorId:G; Title:S(160); Level:S(8); Status:S(32); Summary:S(2000)?; Objective:S(1000)?; PassThresholdOverride:R?; CreatedAt:T; PublishedAt:T?; Revision:Rev | FK Courses/Users; UQ CourseId+Number; AK CourseId+Id; CK Number>=1, CEFR, lifecycle values, threshold NULL or 0–100; IX Status+PublishedAt; IX AuthorId; legacy ReviewerId/ReviewNote nullable retained until cutover |
| content.VersionContributors | CourseVersionId:G; UserId:G; FirstContributedAt:T | PK VersionId+UserId; FK CourseVersions/Users; append-only provenance; include author/owner snapshot and every editor; freeze on submit, append new provenance only on return/edit |
| content.LogicalLessons | Id; CourseId:G; CreatedAt:T | FK Courses; AK CourseId+Id; no mutable instructional data |
| content.Sections | Id; CourseVersionId:G; Title:S(160); Objective:S(1000)?; Position:I; IsDefault:B | FK CourseVersions; AK CourseVersionId+Id; UQ CourseVersionId+Position; CK position>=1 |
| content.Lessons | Id; CourseId:G; CourseVersionId:G; SectionId:G; LogicalLessonId:G; Title:S(160); Objective:S(1000)?; PassThresholdOverride:R?; Position:I | FK (CourseId,CourseVersionId)->CourseVersions(CourseId,Id), (CourseVersionId,SectionId)->Sections(VersionId,Id), (CourseId,LogicalLessonId)->LogicalLessons(CourseId,Id); AK CourseVersionId+Id; UQ CourseVersionId+LogicalLessonId; UQ SectionId+Position; CK positive position, threshold NULL or 0–100; Instruction converted to instruction blocks (UC-20) |
| content.ContentBlocks | Id; LessonId:G; Position:I; Type:S(32) (Instruction/Exercise); SchemaVersion:S(32); Payload:J | FK LessonId->Lessons, cascade; UQ LessonId+Position; CK position>=1; instruction payload {"text"}; exercise blocks own one Exercise (UC-20) |
| content.Exercises | Id; BlockId:G; EvaluatorVersion:S(32); AnswerJson:J; Feedback:S(2000)?; Required:B; MaxPoints:I | FK BlockId->ContentBlocks, cascade; UQ BlockId; CK MaxPoints 1–100 (UC-20) |
| content.Exercises | Id; CourseVersionId:G; LessonId:G; BlockId:G; EvaluatorCode:K; EvaluatorVersion:I; AnswerSchemaVersion:I; PrivateRubric:J; Required:B; MaxPoints:P | FK (CourseVersionId,LessonId,BlockId)->ContentBlocks; UQ BlockId (0..1 exercise/block); AK CourseVersionId+LessonId+Id; CK points>=0, versions>=1 |
| content.Topics | Id; Slug:K; Name:S(160) | UQ Slug; proposed for catalog topic filter |
| content.VersionTopics | CourseVersionId:G; TopicId:G | PK both; FK Versions/Topics; IX TopicId+VersionId |
| content.Publications | Id; CourseId:G; CourseVersionId:G; PublishedBy:G; StartedAt:T; EndedAt:T?; EndReason:S(1000)? | FK (CourseId,CourseVersionId)->Versions; FK Users; UQ filtered CourseId WHERE EndedAt IS NULL; CK end>=start and ended => reason; IX VersionId+StartedAt |
| content.ReviewRequests | Id; CourseVersionId:G; Round:I; Status:S(32); SubmittedBy:G; AssignedAdminId:G?; DecidedBy:G?; Reason:S(2000)?; SubmittedAt:T; DecidedAt:T?; Rev | FK Versions/Users; UQ VersionId+Round; filtered UQ VersionId WHERE DecidedAt IS NULL; CK Round>=1, Open iff no DecidedAt, Returned => reason, terminal => DecidedBy; IX Status+SubmittedAt+Id, AssignedAdminId+Status |

Status values CourseVersions: Draft/InReview/ChangesRequested/Approved/Published/Archived (M0 subset). ReviewRequests Open/Returned/Approved proposed representation. Publish requires approved version and active publication uniqueness. Version ownership author/editor/approval policy app/domain; cannot guarantee through FK alone. Position ordering/review lock/version clone transaction in spec. Topics rename policy not retroactive: tag labels are discovery metadata, not learning payload; immutable topic meaning or new slug.

## C. Media / M2 or M6 depending on authoring need

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| media.Assets | Id; OwnerId:G; ObjectKey:S(450); ContentHash:H; MimeType:S(128); ByteLength:L; LicenseCode:S(128); LicenseEvidence:S(1000); RightsConfirmedAt:T; Status:S(32); CreatedAt:T; Rev | FK Users; UQ ObjectKey (case-sensitive); CK bytes>0; status PendingScan/Ready/Quarantined/Retired proposed; IX OwnerId+CreatedAt |
| media.BlockAssets | BlockId:G; AssetId:G; Slot:K | PK BlockId+Slot; FK Blocks/Assets; IX AssetId; immutable when published |
| media.VocabularyAssets | EntryId:G; AssetId:G; Slot:K | PK EntryId+Slot; FK VocabularyEntries/Assets; IX AssetId; optional M4/M6 |

Ready assets only publish; no object overwrite; retire does not delete referenced bytes. Scan/rights enforce app workflow. No hardcoded public bucket URL; storage provider external, transactional metadata then durable cleanup only if no history.

## D. Learning / M3

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| learning.Enrollments | Id; UserId:G; CourseVersionId:G; Status:S(32); EnrolledAt:T; EndedAt:T?; Rev | FK Users/Versions; UQ UserId+CourseVersionId; AK Id+CourseVersionId; CK Active/Withdrawn/Completed; IX UserId+Status+EnrolledAt |
| learning.Sessions | Id; EnrollmentId:G; CourseVersionId:G; LessonId:G; Mode:K; Status:S(32); Cursor:I; Settings:J; ScorePolicyId:G; EffectivePassThreshold:R; ThresholdSource:S(16); StartedAt:T; LastActivityAt:T; PausedAt:T?; UpdatedAt:T; CompletedAt:T?; EndedAt:T?; EarnedPoints:P?; MaxPoints:P?; ScorePercent:R?; Passed:B?; Revision:Rev; StartRequestKey:K; StartPayloadHash:H | FK (EnrollmentId,CourseVersionId)->Enrollments(Id,VersionId), (CourseVersionId,LessonId)->Lessons, ScorePolicyId->ops.PolicyVersions; AK Id+CourseVersionId+LessonId; AK Id+EnrollmentId+LessonId; UQ EnrollmentId+StartRequestKey; filtered UQ EnrollmentId+LessonId WHERE EndedAt IS NULL; IX Status+LastActivityAt+Id for idle detection; IX EnrollmentId+LessonId+Status+UpdatedAt+Id; CK Cursor>=0, threshold 0–100, source Global/Course/Lesson, Active/Paused/Completed/Abandoned, complete iff CompletedAt not null; final points both present iff Completed, 0<=earned<=max; max=0 => score/pass null; score 0–100; terminal iff EndedAt not null, paused iff PausedAt not null (current pause), last activity>=start, ended>=start |
| learning.SessionActivities | SessionId:G; CourseVersionId:G; LessonId:G; ExerciseId:G; Position:I; Required:B; MaxPoints:P; EvaluatorCode:K; EvaluatorVersion:I; AnswerSchemaVersion:I; AcceptedSubmissionId:G?; State:S(32) | PK SessionId+ExerciseId; FK (SessionId,CourseVersionId,LessonId)->Sessions, (CourseVersionId,LessonId,ExerciseId)->Exercises; UQ SessionId+Position; optional composite FK (SessionId,ExerciseId,AcceptedSubmissionId)->AnswerSubmissions(SessionId,ExerciseId,Id); CK points>=0, position>=1, Pending/Done (PendingAssessment future AI only); frozen settings; state updated through session |
| learning.AnswerSubmissions | Id; SessionId:G; ExerciseId:G; RequestKey:K; PayloadHash:H; AttemptNumber:I; Response:J; HintUsed:B=0; Revealed:B=0; EvaluationState:S(32); EarnedPoints:P?; Feedback:J?; OccurredAt:T; EvaluatedAt:T? | FK (SessionId,ExerciseId)->SessionActivities; AK SessionId+ExerciseId+Id; UQ SessionId+RequestKey; UQ SessionId+ExerciseId+AttemptNumber; CK attempt>=1, state Final for deterministic grading; Pending/FailedRetryable reserved for future approved async assessment, earned>=0, final requires EvaluatedAt and points; IX SessionId+ExerciseId+OccurredAt; no mutable final result |
| learning.LessonProgress | EnrollmentId:G; CourseVersionId:G; LessonId:G; IsCompleted:B=0; HasPassed:B=0; BestScore:R?; LastSessionId:G?; FirstCompletedAt:T?; UpdatedAt:T; Rev | PK EnrollmentId+LessonId; FK enrollment/version, version/lesson; optional FK (LastSessionId,EnrollmentId,LessonId)->Sessions(Id,EnrollmentId,LessonId) (NULL means no session); CK best 0–100, completed iff first time nonnull, passed implies completed; last session ownership checked by composite FK |
| learning.StudyIntervals | Id; SessionId:G; Sequence:I; RequestKey:K; PayloadHash:H; StartedAt:T; EndedAt:T; ActiveSeconds:I; StudyDate:D; TimeZoneId:S(128) | FK Sessions; UQ SessionId+Sequence, SessionId+RequestKey; CK seconds>=0, end>=start; IX SessionId+StartedAt; server heartbeat/cap, split midnight, no overlap under learner lock per P-06 |

Sessions are attempts, not enrollment. Learner derived via enrollment (no duplicate owner field). Preview has no rows. SessionActivities carries settings snapshot; answer schema/rubric itself from immutable exercise. DB check cannot verify point against activity cap or completion required activity; root enforces. Complete retries derive original final result from session; if different mutable request payload introduced, add completion request hash/key before API implementation. Final ScorePercent is display/reporting rounded to 6 places only; pass compares unrounded exact fraction. HasPassed on progress means ever passed; nullable Passed remains on individual session. Non-scored instruction navigation completion semantics P-03. P-02 approved: one open session per enrollment+lesson. Auto-pause after 120s of server-observed inactivity; cap duration, preserve answers, resume explicitly. Latest final accepted attempt per exercise by server AttemptNumber (approved P-03), update AcceptedSubmissionId transactionally. Hint/reveal and acknowledgment still proposed.

## E. Retention / M4

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| retention.VocabularyEntries | Id; LanguageCode:S(16); NormalizedTerm:S(200); SenseKey:K; DisplayTerm:S(200); Meaning:S(2000); PartOfSpeech:S(32)?; Ipa:S(200)?; Example:S(2000)?; Source:S(1000); LicenseCode:S(128); RetiredAt:T?; Rev | UQ LanguageCode+NormalizedTerm+SenseKey; IX LanguageCode+NormalizedTerm; canonical sense immutable semantic identity |
| retention.LessonVocabulary | LessonId:G; EntryId:G; DisplayTerm:S(200); Meaning:S(2000); AutoAdd:B | PK LessonId+EntryId; FK Lessons/Entries; IX EntryId; snapshot fields immutable published |
| retention.LearnerVocabulary | Id; UserId:G; EntryId:G; Stage:I; DueAt:T; IsSuspended:B=0; LastReviewedAt:T?; PolicyId:G; AddedAt:T; Rev | FK Users/Entries/PolicyVersions; UQ UserId+EntryId; IX UserId+IsSuspended+DueAt+Id; CK stage>=0; upper bound by policy |
| retention.ReviewLogs | Id; LearnerVocabularyId:G; RequestKey:K; PayloadHash:H; Rating:S(16); PreviousStage:I; NextStage:I; PreviousDueAt:T; NextDueAt:T; WasDue:B; ReviewedAt:T; PolicyId:G | FK LearnerVocabulary/PolicyVersions; UQ LearnerVocabularyId+RequestKey; CK rating Again/Hard/Good/Easy, stages>=0, next due>=reviewed; IX LearnerVocabularyId+ReviewedAt+Id |

SRS schedule UTC per learner entry, prior/next captured, review logs append-only; policy version effective for next review approved at implementation. Review retry and schedule update same tx, no XP for early. Dictionary search initial prefix; full text only after measurements.

## F. Engagement / M5 (+ optional M6 leaderboard)

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| engagement.XpTransactions | Id; UserId:G; SourceKey:K; SourceType:K; Delta:I; PolicyId:G; ReversesId:G?; OccurredAt:T; StudyDate:D; TimeZoneId:S(128); Reason:S(1000)? | FK Users/PolicyVersions; AK UserId+Id; FK (UserId,ReversesId)->same; UQ UserId+SourceKey; filtered UQ ReversesId WHERE NOT NULL; CK delta<>0, grant positive/reversal negative; IX UserId+OccurredAt+Id |
| engagement.DailyActivities | UserId:G; StudyDate:D; TimeZoneId:S(128); ActiveSeconds:I=0; Qualified:B=0; GoalMinutes:I; GoalReachedAt:T?; PolicyId:G; UpdatedAt:T; Rev | PK UserId+StudyDate; FK Users/Policies; CK seconds>=0, goal 5–180; app consistency and threshold |
| engagement.LeaderboardExclusions | Id; UserId:G; ExcludedBy:G; Reason:S(1000); StartedAt:T; EndedAt:T? | FK Users; filtered UQ UserId WHERE EndedAt IS NULL; CK end>=start; audit tx |

No balance or streak second source: SUM(delta) as bigint and consecutive qualified StudyDate; projection later if measured. Goal/timezone snapshot captured first qualifying/recorded day per policy; no historical rewrite. Reversal exact negative of original grant, same user, cannot reverse reversal, unique and audited. Source key canonical e.g. lesson-complete:<LogicalLessonId>, not version. Do not allow client delta. Daily interval dedup and aggregation atomically with ingestion; migration M5 may reconstruct from M3 intervals if policy explicitly approved, not silently grant retroactive XP.

## G. Governance / M1 and M6

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| governance.AuditLogs | Id; ActorId:G?; Action:K; TargetType:K; TargetId:G?; Outcome:K; OccurredAt:T; CorrelationId:K; SafeDetails:J? | FK Actor Users optional for system; IX OccurredAt+Id, TargetType+TargetId+OccurredAt, ActorId+OccurredAt; append-only; polymorphic target intentionally no FK (history), allow-list target |
| governance.ModerationReports | Id; ReporterId:G; TargetCourseId:G?; TargetUserId:G?; Reason:S(2000); Status:S(32); AssignedAdminId:G?; Outcome:S(2000)?; CreatedAt:T; ResolvedAt:T?; Rev; RequestKey:K; PayloadHash:H | FK Users/Courses; exactly one target nonnull; UQ ReporterId+RequestKey; CK Open/Assigned/Resolved/Dismissed, terminal requires outcome+resolved; IX Status+AssignedAdminId+CreatedAt+Id |
| governance.CourseReviews | Id; UserId:G; CourseId:G; Rating:I; Body:S(2000)?; CreatedAt:T; UpdatedAt:T; Rev | FK Users/Courses; UQ UserId+CourseId; CK 1–5; IX CourseId+UpdatedAt+Id; app confirms enrollment in any eligible version (P-11) |

Audit captures role changes and publication moderation in same tx, no secrets. Report targets other than course/user need explicit spec and typed FK later; don't use unvalidated generic IDs. Creator analytics read aggregate only, no direct reports/PII.

## H. AI — future architecture reference only (deferred beyond current M0–M7)

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| ai.Requests | Id; UserId:G; Purpose:K; SubmissionId:G?; ConsentEventId:G; PolicyId:G; RequestKey:K; PayloadHash:H; Provider:K; ModelVersion:S(128); RubricVersion:I?; Status:S(32); ReservedUnits:L; UsedUnits:L?; ProviderResultKey:K?; CreatedAt:T; SettledAt:T?; CorrelationId:K; Rev | FK Users/Submissions/ConsentEvents/Policies; UQ UserId+RequestKey; filtered UQ Provider+ProviderResultKey when nonnull (confirm provider scope); CK units>=0, Pending/Running/Succeeded/FailedRetryable/Failed/Cancelled; IX Status+CreatedAt |
| ai.Feedback | Id; RequestId:G; Result:J; CreatedAt:T; ModelVersion:S(128); RubricVersion:I? | FK Requests; UQ RequestId; immutable final feedback, always labeled AI in projection |
| ai.QuotaBuckets | UserId:G; Purpose:K; PeriodStart:T; PeriodEnd:T; ReservedUnits:L=0; UsedUnits:L=0; LimitUnits:L; PolicyId:G; Rev | PK UserId+Purpose+PeriodStart; FK Users/Policies; CK end>start, nonnegative and reserved+used<=limit (safe integer range); reservation atomic |
| ai.QuotaReservations | RequestId:G PK; UserId:G; Purpose:K; PeriodStart:T; Units:L; Status:S(16); SettledAt:T?; ActualUnits:L? | FK Requests, composite FK QuotaBuckets; CK units>=0, actual>=0, Reserved/Consumed/Released; immutable final state |

Do not create AI tables, AI consent workflow, adapters, API, migrations or workers in current milestones. Future-only: Application verifies request user owns submission/enrollment and consent belongs to same user/purpose, latest grant remains valid before external send; cross-scope race policy P-12. Fixed answer no LLM. Pending/failure not incorrect. Raw prompt not durable by default; async work reconstruct minimum approved input from protected source; do not log prompt or raw provider exception. Provider idempotency when supported, reconcile ambiguous timeout; no guarantee exactly-once external side effect. Generated content must follow normal authoring review.

## I. Ops / policies M1+, outbox when needed

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| ops.PolicyVersions | Id; PolicyType:K; Number:I; Config:J; ConfigSchemaVersion:I; Status:S(16); CreatedBy:G; CreatedAt:T; ApprovedBy:G?; ApprovedAt:T?; EffectiveAt:T?; RetiredAt:T?; Rev | FK Users; UQ PolicyType+Number; filtered UQ PolicyType WHERE Status='Active'; CK positive version, Draft/Approved/Active/Retired, active requires approval/effective; immutable config after approval, no overlap active |
| ops.OutboxMessages | Id; EventId:G; EventType:K; PayloadVersion:I; Payload:J; OccurredAt:T; Status:S(16); Attempts:I=0; NextAttemptAt:T; LeaseUntil:T?; LeaseToken:G?; DispatchedAt:T?; LastErrorCode:K?; CorrelationId:K | UQ EventId; CK attempts>=0, version>=1; Pending/Leased/Dispatched/DeadLetter; lease token/time both or neither, dispatched timestamp when dispatched; IX Status+NextAttemptAt+Id, Status+LeaseUntil |
| ops.ProcessedEvents | Consumer:K; EventId:G; ProcessedAt:T | PK Consumer+EventId; same transaction with consumer effect; no FK outbox to permit archival |

Policy FK validates existence. Domain validates the expected PolicyType. The initial editable allowlist covers global pass threshold. SRS, XP and study-day policies remain fixed in the initial slice. AIQuota is future-only. Resolve the effective version once per command, pin the snapshot and keep historical references. Typed policy JSON validation and an activation lock protect each policy type. Outbox requires a durable consumer and minimal versioned payload with dedup retention through the redelivery horizon. [G01](policies-rollout.md#1-decisions-đã-duyệt)

## J. Cross-table invariants (not expressible with simple CHECK)

- No published payload edits, no review by any contributor, active publication points only approved/published eligible snapshot; lock/course root and application checks plus negative SQL/provider tests.
- Enrollment/user resource scope, session activity membership (composite FK), score bounds per exercise, completion and retry atomic; no guest writes.
- Permissions active union, delegation and last-admin count under shared lock; audit required.
- SRS/XP/daily policy type + bounds, identical idempotency payload, no XP duplicate across version, no double study time across sessions.
- Future AI only covers consent freshness and quota owner/purpose equality. Current content contract requires Active/Completed enrollment for reviews and a visible logical course for reports. Apply authorization and test DB concurrency through the application.
- Data deletion: all target FKs NO ACTION; explicit authorized cleanup of drafts only; privacy erasure workflow retains required pseudonymous facts after owner approval. Identity cascade limited by dependent target FKs.

## K. Conditional extensions for policy review (proposed, not base migration)

These definitions complete the design alternatives in P-03/P-04/P-07; deploy only with the corresponding approved policy. They use the same types and NO ACTION convention as above.

| Bảng / thay đổi | Columns | Keys / constraints / indexes |
|---|---|---|
| content.LogicalSections (P-04/P-08) | Id; CourseId:G; CreatedAt:T | FK Courses; AK CourseId+Id; stable section identity |
| content.Sections extension | CourseId:G; LogicalSectionId:G | FK (CourseId,CourseVersionId)->Versions; FK (CourseId,LogicalSectionId)->LogicalSections; UQ CourseVersionId+LogicalSectionId; backfill before NOT NULL |
| content.VersionAccessBlocks (P-07) | Id; CourseVersionId:G; BlockedBy:G; BlockedAt:T; Reason:S(1000); LiftedBy:G?; LiftedAt:T?; LiftReason:S(1000)? | FK Versions/Users; filtered UQ CourseVersionId WHERE LiftedAt IS NULL; CK lift fields all-or-none, lift time>=block; append audit, one active block; check with enroll/start/resume/submit/complete as approved |
| learning.RequiredBlockAcknowledgments (P-03) | SessionId:G; CourseVersionId:G; LessonId:G; BlockId:G; Position:I; AcknowledgedAt:T?; RequestKey:K?; PayloadHash:H? | PK SessionId+BlockId; FK (SessionId,CourseVersionId,LessonId)->Sessions; FK (CourseVersionId,LessonId,BlockId)->ContentBlocks; filtered UQ SessionId+RequestKey WHERE RequestKey IS NOT NULL; CK positive position, all acknowledgment fields present or absent; precreate rows for required unscored blocks at start |
| content.ContentBlocks extension (P-03) | RequiresAcknowledgment:B=0 | Apply only to unscored instructional blocks; publication validator prevents conflicting exercise+ack requirement |

For section XP, derive completion from all required lessons of the pinned section, use source key section-complete:<LogicalSectionId>, not version section ID. VersionAccessBlocks is distribution/access metadata and does not mutate published instructional payload; lock version/course consistently across guard and state changes. If approved P-07 requires blocking in-flight assessments, define explicit completion/reconciliation and user feedback in UC before release. Instruction acknowledgment is not a scored exercise. Session finalization checks required exercise states and required block acknowledgments; no score from acknowledgment. Optional AcceptedSubmissionId pins exact attempt; application validates it is Final. Cyclic optional FK on activity/submission requires insert activity first, then submission, then update activity within transaction; test EF ordering with real provider.

P-02 approved: enforce one open session per EnrollmentId+LessonId with filtered UQ WHERE EndedAt IS NULL; require terminal EndedAt, forbid it for Active/Paused. For P-09, no additional grant source: exact capability set and bootstrap procedure need owner decision, existing dictionary supports them. For AI, strengthen owner equality for consent with AK ConsentEvents(UserId,Purpose,Id) and FK Requests(UserId,Purpose,ConsentEventId) if notice purposes align exactly; quota reservation owner/purpose equality with AK Requests(UserId,Purpose,Id) and composite FK. Submission ownership still validated via enrollment in application.

## L. Approved scoring and leaderboard privacy

CourseVersion.PassThresholdOverride and Lessons.PassThresholdOverride are nullable decimal(9,6), NULL inherits; check 0–100. Teacher is a distinct end-user role; authoring is a Teacher responsibility in target (M0 Creator role legacy); draft-only editing enforced by application and aggregate. Teacher scoring permission plus course ownership/assignment is required; Teacher can create/own courses; only Admin assigns Teacher to another course. Exact permission codes and onboarding approval criteria remain proposed. EffectivePassThreshold and ThresholdSource (Global/Course/Lesson) are immutable session snapshot fields, resolved lesson > course > approved global policy (80%). Never compare rounded ScorePercent; compare exact earned*100 against max*effective threshold using sufficient decimal precision. Max=0 => Passed NULL. Existing M0 rows get NULL overrides. No historical sessions exist at M0; if later backfill is needed never reconstruct without evidence. XP amounts, 120s auto-pause, one open session per lesson and latest answer scoring approved; remaining eligibility/penalty choices still proposed (see review follow-up).

Leaderboard participation mandatory for eligible learners (BR-044 audited exclusion remains). No LeaderboardOptOut column. Display mode ShowName/Anonymous only controls visible name; absent name or Anonymous renders opaque anonymous label (never raw user ID or email). XP/rank unaffected by privacy toggle. Daily/weekly/monthly/all-time approved, shared timezone Asia/Ho_Chi_Minh and default ShowName approved. No rank table initially; query projection from XP ledger. Proposed period-scoped opaque alias mapping if needed: engagement.LeaderboardAliases (UserId:G, PeriodKind:K, PeriodKey:K, PublicAlias:K; PK UserId+PeriodKind+PeriodKey; FK Users; UQ PeriodKind+PeriodKey+PublicAlias), random alias, no public identity resolution. Only create if approved anonymity approach requires persistence. Cache invalidation and historical identity protection required.

## M. Teacher role, course scope and partnership onboarding

Teacher uses existing Identity store with a separate account ID and login; no shared learner credentials or role switch. Teacher may create and own a course; only authorized Admin assigns a Teacher to another course. Owner or assignment + permission required for scoped edits; no automatic admin/review/publish rights. CourseContributors remains a content authoring scope, not a separate end-user Creator role. Add Teacher editor to VersionContributors on mutation, audit. No class/cohort/payment tables until approved.

### Teacher partnership — approved workflow, proposed physical implementation M1/M2

| Bảng | Columns | Keys / constraints / indexes |
|---|---|---|
| identity.TeacherApplications | Id; ApplicantLearnerId:G; PreviousApplicationId:G?; FullName:S(160); Bio:S(2000); TeachingExperience:S(2000); Motivation:S(2000); QualificationSummary:S(2000); FormVersion:I; Status:S(16); SubmittedAt:T; DecidedAt:T?; DecidedBy:G?; DecisionReason:S(2000)?; RequestKey:K; PayloadHash:H; Rev | FK Users(applicant/decider); AK ApplicantLearnerId+Id; optional composite FK (ApplicantLearnerId,PreviousApplicationId)->same AK; UQ ApplicantLearnerId+RequestKey; filtered UQ ApplicantLearnerId WHERE Status='Pending'; IX Status+SubmittedAt+Id; CK Pending/Approved/Rejected, terminal iff decided actor/time present, Rejected => reason (proposed), FormVersion>=1; preserve prior reviewed submissions |
| identity.TeacherProfiles | TeacherUserId:G PK; ApplicantLearnerId:G; ApprovedApplicationId:G; DisplayName:S(160); CreatedAt:T; UpdatedAt:T; Rev | FK TeacherUserId/ApplicantLearnerId Users; UQ ApplicantLearnerId, ApprovedApplicationId; AK TeacherUserId+ApplicantLearnerId; composite FK (ApplicantLearnerId,ApprovedApplicationId)->TeacherApplications; CK TeacherUserId<>ApplicantLearnerId; profile/link not authorization source |
| content.CourseTeachers | CourseId:G; TeacherId:G; AssignedBy:G; AssignedAt:T; Rev | PK CourseId+TeacherId; FK Courses and Users; IX TeacherId+CourseId; only authorized Admin assigns/removes; audit transaction; owner stored separately in Courses.OwnerId |

Two distinct Identity accounts approved. Original Learner account retention approved: keep role, login, history, XP, vocabulary and notification access; no role conversion or disable. Teacher user gets Teacher role only; no learner data migration or cross-account implicit access. Form fields above approved; requiredness/lengths proposed, no ID/bank scans. Protect application PII, do not include form text or credentials in audit. Existing M0 Creator grants mapped only after owner review. SRS approved P-05 stage 0–6 and interval array 1/3/7/14/30/60/90; preserve policy version in schedule/log.

### Account kind, activation and notification (proposed physical contract)

| Table / extension | Columns | Keys / constraints / indexes |
|---|---|---|
| identity.AccountStates extension | AccountKind:S(16); ActivationState:S(24); ActivatedAt:T?; DisplayName:S(40)? | CK kind Learner/Teacher/Admin, state PendingActivation/Active, pending implies ActivatedAt NULL; existing accounts backfill only from verified scope; no role grants based solely on kind |
| identity.TeacherActivationGrants | Id; TeacherUserId:G; ApplicantLearnerId:G; IssuedAt:T; ExpiresAt:T; ConsumedAt:T?; RevokedAt:T?; Rev | composite FK (TeacherUserId,ApplicantLearnerId)->TeacherProfiles AK; filtered UQ TeacherUserId WHERE ConsumedAt IS NULL AND RevokedAt IS NULL; CK expiry>issued, consumed/revoked mutually exclusive, consumed<=expiry; expire/revoke old before reissue; authenticated learner binding, recent reauth; no plaintext secret |
| identity.Notifications | Id; RecipientUserId:G; Type:K; SourceKey:K; Title:S(160); Body:S(1000); TargetApplicationId:G?; CreatedAt:T; ReadAt:T? | FK Users; optional composite FK (RecipientUserId,TargetApplicationId)->TeacherApplications(ApplicantLearnerId,Id); UQ RecipientUserId+SourceKey; IX RecipientUserId+ReadAt+CreatedAt+Id; approval/rejection notifications no password, token or sensitive application text; target resolved server-side |

Approval writes application decision, separate Identity user and role, PendingActivation account state, TeacherProfile, activation grant, notification and audit in one DB transaction. No login until activation; unique profile/link protects concurrent approvals across applications. Activation consumes grant and sets the password chosen by Teacher via Identity, updates ActivationState and audit in one transaction; ensure current learner principal, recent reauth, not expired/revoked/consumed and expected revision. Failed activation does not consume grant. Notification read does not consume activation. Reissue policy/expiry pending; old grant revoked first. Future email uses notification delivery adapter/outbox only when approved, not a new dependency now. Do not store raw token, temporary password or credential in notification. Approved unique system-generated Teacher UserName and self-set password at activation; use existing Identity NormalizedUserName unique index, collision-safe retry under constraint, no caller-chosen username at provisioning. M0 normalized email unique remains; preserve Learner email sign-in. Teacher Email may remain NULL under proposed recovery contract until distinct verified address assigned; recovery details require approval. No reuse of original Learner email as Teacher email. Separate login cookies/security stamps, route by trusted account kind plus effective permissions; enforce workspace boundaries at API. Teacher course owner FK points to TeacherUserId, learner progress/XP remains tied to LearnerUserId. 

UC-01: AccountStates.DisplayName nullable, trimmed max 40, lưu trước onboarding; do người dùng chọn, không phải tên pháp lý. LeaderboardDisplayName có thể dùng alias riêng; fallback display name nếu được phép hiển thị, không fallback email/username. Chỉ registration tạo state Learner và baseline Learner role. Legacy M0 backfill/classification được review riêng; không tự cấp role.

UC-02: no schema/migration change. Reuse AspNetUsers.PasswordHash, SecurityStamp, ConcurrencyStamp, EmailConfirmed, LockoutEnd/AccessFailedCount, AccountStates and existing membership. Identity reset atomically changes hash/stamp; concurrency stamp rejects stale concurrent update. Reset tokens use existing persistent Data Protection key ring, distinct provider/purpose and 30m lifetime; no token table or session registry. Ticket validation checks security stamp/account state on every authenticated request. No role/profile/learning mutations. In-process throttle not persisted; distributed gate before public.

UC-03 implementation: identity.LearningProfiles matches target row above, Accent CHECK US/UK/null, no partial row before save, 15 and ShowName UI defaults only. Rev GUID concurrency, FK Users NO ACTION. Current settings owned here, daily snapshot later in M5. No consent/assessment/engagement tables in UC03. Placement Test extension pending design, no certified CEFR.
