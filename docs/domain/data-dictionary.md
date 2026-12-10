# Data dictionary — SQL Server

## Implemented EF model and InitialCreate migration
| Table | Key / columns | Constraints |
|---|---|---|
| AspNetUsers | Guid Id, UserName, Email, normalized fields, PasswordHash, SecurityStamp, Lockout | Unique indexes on non-null NormalizedUserName and NormalizedEmail; Identity validates unique email before writing |
| AspNetRoles | Guid Id, Name, NormalizedName | Identity unique normalized name |
| AspNetUserRoles | UserId + RoleId | Identity composite key |
| AspNetRoleClaims | Id, RoleId, ClaimType, ClaimValue | permission code whitelist during read |
| Other Identity tables | claims/logins/tokens | Identity keys with 128-character string limits on the login and token composite keys |
| content.CourseVersions | Id GUID PK, CourseId GUID, Number int, AuthorId GUID, Title nvarchar(160), Level nvarchar(8), Summary nvarchar(2000) nullable, Objective nvarchar(1000) nullable, Status nvarchar(32), ReviewNote nvarchar(2000) nullable, ReviewerId nullable GUID, PublishedAt datetimeoffset nullable, Revision GUID | unique CourseId+Number; status/published index, author index; Revision concurrency; logical author/reviewer IDs not DB FK yet |
| content.Topics | Id GUID PK, Slug nvarchar(160), Name nvarchar(160) | unique Slug; seeded with the 8 predefined topics (grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel) |
| content.VersionTopics | CourseVersionId GUID + TopicId GUID | composite PK; FKs to CourseVersions and Topics; at most 3 topics per version (enforced in Domain/Application, not by DB) |
| content.Lessons | Id GUID PK, CourseVersionId shadow GUID FK, Title nvarchar(160), Instruction nvarchar(4000), Position int | unique version+position; cascade only for aggregate child; no delete API |

The starter uses email as the username. SQL Server enforces email uniqueness independently of username. EF mappings live in Infrastructure.

## Target data model (not migrations)
| Table | Key fields / uniqueness |
|---|---|
| LearningProfiles | UserId unique; Level, Goal, Accent, DailyMinutes, TimeZoneId, consent flags |
| Courses | Id, OwnerId, ActivePublicationId, status |
| CourseVersions | CourseId + Number unique; snapshot policy; Revision |
| Sections | VersionId + Position unique; Title S(160), Objective S(1000)?, IsDefault (UC-19) |
| Lessons | SectionId + Position unique; SectionId bắt buộc, bài cũ vào section mặc định "Bài học" (UC-19); instruction cũ chuyển thành instruction block đầu tiên, cột Instruction bỏ (UC-20); logical lesson key (UC-24) |
| ContentBlocks | LessonId + Position unique; Type (Instruction/Exercise), SchemaVersion, payload JSON; instruction payload `{"text"}`; exercise block gắn một Exercise (UC-20) |
| Exercises | BlockId unique; evaluator version (= schema version), answer rubric JSON, feedback ≤2000?, required, max points 1–100 (UC-20) |
| MediaAssets | Id, OwnerId, object key unique, MIME, bytes, checksum, license, status |
| Enrollments | UserId + CourseVersionId unique, status, timestamps |
| LearningSessions | Id, enrollment/lesson refs, mode, status, cursor, revision, score policy snapshot |
| AnswerSubmissions | SessionId + RequestKey unique, ExerciseId, response, payload hash, result, occurred UTC |
| LessonProgress | UserId + version lesson unique, completed, passed, best score, last session |
| VocabularyEntries | Id, canonical term/sense, language, IPA, source/license |
| LearnerVocabulary | UserId + EntryId unique, Stage, DueAt, revision; index user+due |
| ReviewLogs | LearnerVocabularyId + RequestKey unique; rating, prior/next schedule, policy version |
| DailyActivities | UserId + StudyDate unique; timezone snapshot, active duration |
| XpTransactions | UserId + SourceKey unique; delta, source, occurred, reversal reference |
| ReviewRequests | CourseVersionId, status, assigned AdminId, reason, dates; unique active request |
| AuditLogs | Id, actor/action/target/outcome/time/correlation; append-only, no secrets |
| ModerationReports | Id, reporter, target type/id, status, assignee, outcome |
| CourseReviews | UserId + CourseId unique, rating 1–5, text |
| AIRequests | Id, user, purpose, consent, policy/model version, status, usage, correlation |
| Outbox | EventId unique, payload version, attempts, lease, next attempt, dispatchedAt |

Store UTC DateTimeOffset; local StudyDate DateOnly; EF SQL Server precision for decimal points; all text Unicode with length. Foreign keys/unique indexes guard races. Referential delete restrict when history exists. Snapshot migration between versions requires explicit policy; no automatic point rewrite. Use rowversion or application revision for concurrency; do not trust client timestamps. Audit/PII retention and deletion/anonymization policy must be approved before deployment.
