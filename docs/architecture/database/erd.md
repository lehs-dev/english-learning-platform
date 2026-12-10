# ERD — SQL Server target M0–M7

Trạng thái Proposed cho cardinality và mapping. Xem [dictionary](dictionary.md) cho physical columns, composite keys, FKs và indexes dự kiến. [BR/AUTH](../../business/rules.md), [policy A01–H01](policies-rollout.md#1-decisions-đã-duyệt) và [ADR Teacher-guided](../decisions/0002-teacher-guided-learning.md) ưu tiên khi diagram mô tả lựa chọn cũ. Quan hệ trong sơ đồ biểu diễn tham chiếu dữ liệu. Quyền thao tác theo account kind, grant và scope trong [authorization](../../business/authorization.md).

## 1. Overall context relationships

```mermaid
erDiagram
  USER ||--o{ COURSE : owns
  USER ||--o{ USER_ROLE : has
  ROLE ||--o{ USER_ROLE : grants
  ROLE ||--o{ ROLE_CLAIM : contains
  USER ||--o| PROFILE : configures
  COURSE ||--o{ COURSE_VERSION : versions
  COURSE_VERSION ||--o{ PUBLICATION : distributes
  COURSE_VERSION ||--o{ REVIEW_REQUEST : reviewed
  COURSE_VERSION ||--o{ SECTION : contains
  SECTION ||--o{ LESSON : contains
  LOGICAL_LESSON ||--o{ LESSON : snapshots
  LESSON ||--o{ CONTENT_BLOCK : contains
  CONTENT_BLOCK ||--o| EXERCISE : defines
  CONTENT_BLOCK ||--o{ BLOCK_ASSET : references
  ASSET ||--o{ BLOCK_ASSET : used
  USER ||--o{ ENROLLMENT : enrolls
  COURSE_VERSION ||--o{ ENROLLMENT : pinned
  ENROLLMENT ||--o{ SESSION : starts
  LESSON ||--o{ SESSION : practiced
  SESSION ||--o{ SESSION_ACTIVITY : freezes
  EXERCISE ||--o{ SESSION_ACTIVITY : referenced
  SESSION_ACTIVITY ||--o{ SUBMISSION : records
  ENROLLMENT ||--o{ PROGRESS : tracks
  USER ||--o{ LEARNER_VOCABULARY : owns
  VOCABULARY_ENTRY ||--o{ LEARNER_VOCABULARY : referenced
  LEARNER_VOCABULARY ||--o{ REVIEW_LOG : records
  USER ||--o{ XP_TRANSACTION : earns
  USER ||--o{ DAILY_ACTIVITY : records
  USER ||--o{ AI_REQUEST : initiates
  AI_REQUEST ||--o| AI_FEEDBACK : produces
  USER ||--o{ COURSE_REVIEW : writes
  COURSE ||--o{ COURSE_REVIEW : receives
```

## 2. Identity and access (dbo + identity)

```mermaid
erDiagram
  ASP_NET_USERS ||--o{ ASP_NET_USER_ROLES : member
  ASP_NET_ROLES ||--o{ ASP_NET_USER_ROLES : assigned
  ASP_NET_ROLES ||--o{ ASP_NET_ROLE_CLAIMS : grants
  PERMISSION_CATALOG o|--o{ ASP_NET_ROLE_CLAIMS : validates
  ASP_NET_USERS ||--o{ ASP_NET_USER_CLAIMS : contains
  ASP_NET_USERS ||--o{ ASP_NET_USER_LOGINS : authenticates
  ASP_NET_USERS ||--o{ ASP_NET_USER_TOKENS : owns
  ASP_NET_USERS ||--o| ACCOUNT_STATES : controls
  ASP_NET_ROLES ||--o| ROLE_STATES : controls
  ASP_NET_USERS ||--o{ DELEGATION_SCOPES : can_delegate
  PERMISSION_CATALOG ||--o{ DELEGATION_SCOPES : limits
  ASP_NET_USERS ||--o| LEARNING_PROFILES : owns
  ASP_NET_USERS ||--o{ CONSENT_EVENTS : decides
  ASP_NET_USER_ROLES {
    guid UserId PK,FK
    guid RoleId PK,FK
  }
  ASP_NET_ROLE_CLAIMS {
    int Id PK
    guid RoleId FK
    string ClaimType
    string ClaimValue
    string PermissionCode FK
  }
  PERMISSION_CATALOG {
    string Code PK
    bool IsActive
  }
  DELEGATION_SCOPES {
    guid GrantorUserId PK,FK
    string PermissionCode PK,FK
  }
```

PermissionCode NULL for non-permission claims. Account/Role state rows optional only for M1 migration/backfill; after enabling management, require state for every active account/role. No duplicated RolePermissions table.

## 3. Content and media

```mermaid
erDiagram
  USER ||--o{ COURSES : owns
  USER ||--o{ COURSE_CONTRIBUTORS : collaborates
  COURSES ||--o{ COURSE_CONTRIBUTORS : grants
  COURSES ||--o{ COURSE_VERSIONS : versions
  USER ||--o{ VERSION_CONTRIBUTORS : edits
  COURSE_VERSIONS ||--o{ VERSION_CONTRIBUTORS : provenance
  COURSES ||--o{ LOGICAL_LESSONS : identifies
  COURSE_VERSIONS ||--o{ SECTIONS : contains
  SECTIONS ||--o{ LESSONS : contains
  LOGICAL_LESSONS ||--o{ LESSONS : identifies
  COURSE_VERSIONS ||--o{ LESSONS : scopes
  LESSONS ||--o{ CONTENT_BLOCKS : contains
  CONTENT_BLOCKS ||--o| EXERCISES : defines
  COURSE_VERSIONS ||--o{ VERSION_TOPICS : tagged
  TOPICS ||--o{ VERSION_TOPICS : labels
  COURSES ||--o{ PUBLICATIONS : distributes
  COURSE_VERSIONS ||--o{ PUBLICATIONS : snapshot
  COURSE_VERSIONS ||--o{ REVIEW_REQUESTS : review_rounds
  USER ||--o{ ASSETS : owns
  ASSETS ||--o{ BLOCK_ASSETS : attached
  CONTENT_BLOCKS ||--o{ BLOCK_ASSETS : uses
  COURSE_VERSIONS {
    guid Id PK
    guid CourseId FK
    int Number
    string Status
    guid Revision
  }
  LESSONS {
    guid Id PK
    guid CourseId FK
    guid CourseVersionId FK
    guid SectionId FK
    guid LogicalLessonId FK
    int Position
  }
  PUBLICATIONS {
    guid Id PK
    guid CourseId FK
    guid CourseVersionId FK
    datetime StartedAt
    datetime EndedAt
  }
  REVIEW_REQUESTS {
    guid Id PK
    guid CourseVersionId FK
    int Round
    datetime DecidedAt
  }
```

Target CourseVersion requires at least one section/lesson for submit, not for draft. Publications has 0..N historical rows but at most one active per Course (filtered unique EndedAt IS NULL). ReviewRequests 0..N rounds, at most one open per version. VersionContributors preserves past editors, not mutable course membership. All lesson/course consistency edges are composite FK per dictionary. Media slot references immutable bytes once published.

## 4. Learning and assessment

```mermaid
erDiagram
  USER ||--o{ ENROLLMENTS : owns
  COURSE_VERSIONS ||--o{ ENROLLMENTS : pins
  ENROLLMENTS ||--o{ SESSIONS : starts
  LESSONS ||--o{ SESSIONS : practices
  POLICY_VERSIONS ||--o{ SESSIONS : scoring
  SESSIONS ||--o{ SESSION_ACTIVITIES : freezes
  EXERCISES ||--o{ SESSION_ACTIVITIES : pins
  SESSION_ACTIVITIES ||--o{ ANSWER_SUBMISSIONS : attempts
  SESSIONS ||--o{ STUDY_INTERVALS : records
  ENROLLMENTS ||--o{ LESSON_PROGRESS : tracks
  LESSONS ||--o{ LESSON_PROGRESS : progress_for
  SESSIONS o|--o{ LESSON_PROGRESS : last_session
  ENROLLMENTS {
    guid Id PK
    guid UserId FK
    guid CourseVersionId FK
  }
  SESSIONS {
    guid Id PK
    guid EnrollmentId FK
    guid CourseVersionId FK
    guid LessonId FK
    guid ScorePolicyId FK
    string Status
    decimal EarnedPoints
    decimal MaxPoints
    bool Passed
    guid Revision
  }
  SESSION_ACTIVITIES {
    guid SessionId PK,FK
    guid ExerciseId PK,FK
    guid CourseVersionId FK
    guid LessonId FK
    bool Required
    decimal MaxPoints
  }
  ANSWER_SUBMISSIONS {
    guid Id PK
    guid SessionId FK
    guid ExerciseId FK
    string RequestKey
    int AttemptNumber
  }
  LESSON_PROGRESS {
    guid EnrollmentId PK,FK
    guid LessonId PK,FK
    guid CourseVersionId FK
    guid LastSessionId FK
  }
```

Session must belong to enrollment version and lesson of that version. Activities must belong to same version/lesson. Submission FK targets session+exercise pair; progress last session composite also matches enrollment+lesson. No guest/preview session. Passed nullable when max=0.

## 5. Retention and engagement

```mermaid
erDiagram
  LESSONS ||--o{ LESSON_VOCABULARY : suggests
  VOCABULARY_ENTRIES ||--o{ LESSON_VOCABULARY : linked
  VOCABULARY_ENTRIES ||--o{ VOCABULARY_ASSETS : has
  ASSETS ||--o{ VOCABULARY_ASSETS : used
  USER ||--o{ LEARNER_VOCABULARY : owns
  VOCABULARY_ENTRIES ||--o{ LEARNER_VOCABULARY : sense
  LEARNER_VOCABULARY ||--o{ REVIEW_LOGS : attempts
  POLICY_VERSIONS ||--o{ LEARNER_VOCABULARY : schedule
  POLICY_VERSIONS ||--o{ REVIEW_LOGS : used
  USER ||--o{ XP_TRANSACTIONS : earns
  POLICY_VERSIONS ||--o{ XP_TRANSACTIONS : awarded
  XP_TRANSACTIONS o|--o| XP_TRANSACTIONS : reverses
  USER ||--o{ DAILY_ACTIVITIES : studies
  POLICY_VERSIONS ||--o{ DAILY_ACTIVITIES : rules
  USER ||--o{ LEADERBOARD_EXCLUSIONS : excluded
  LEARNER_VOCABULARY {
    guid Id PK
    guid UserId FK
    guid EntryId FK
    int Stage
    datetime DueAt
  }
  XP_TRANSACTIONS {
    guid Id PK
    guid UserId FK
    string SourceKey
    int Delta
    guid ReversesId FK
  }
  DAILY_ACTIVITIES {
    guid UserId PK,FK
    date StudyDate PK
    string TimeZoneId
    int ActiveSeconds
  }
```

XP is ledger, streak/leaderboard are projections. All eligible learners participate in daily/weekly/monthly/all-time ranking; anonymity changes displayed identity only. Only one award per user/source; reversal optional and at most once. A source key for first completion is logical lesson ID, not version ID. DailyActivities has unique UserId+StudyDate. ReviewLogs preserve old and new schedule.

## 6. Governance, AI and operations (AI future reference only; no AI runtime or migrations in M0–M7)

```mermaid
erDiagram
  USER o|--o{ AUDIT_LOGS : acts
  USER ||--o{ MODERATION_REPORTS : reports
  USER o|--o{ MODERATION_REPORTS : target_user
  COURSES o|--o{ MODERATION_REPORTS : target_course
  USER ||--o{ COURSE_REVIEWS : rates
  COURSES ||--o{ COURSE_REVIEWS : rated
  USER ||--o{ AI_REQUESTS : initiates
  CONSENT_EVENTS ||--o{ AI_REQUESTS : authorizes
  ANSWER_SUBMISSIONS o|--o{ AI_REQUESTS : assesses
  POLICY_VERSIONS ||--o{ AI_REQUESTS : configures
  AI_REQUESTS ||--o| AI_FEEDBACK : produces
  USER ||--o{ AI_QUOTA_BUCKETS : owns
  POLICY_VERSIONS ||--o{ AI_QUOTA_BUCKETS : limits
  AI_QUOTA_BUCKETS ||--o{ AI_QUOTA_RESERVATIONS : reserves
  AI_REQUESTS ||--o| AI_QUOTA_RESERVATIONS : charged
  AI_QUOTA_BUCKETS {
    guid UserId PK,FK
    string Purpose PK
    datetime PeriodStart PK
    long ReservedUnits
    long UsedUnits
    long LimitUnits
  }
  AI_REQUESTS {
    guid Id PK
    guid UserId FK
    guid ConsentEventId FK
    guid PolicyId FK
    string Status
    string RequestKey
  }
  OUTBOX_MESSAGES {
    guid Id PK
    guid EventId UK
    string Status
    datetime NextAttemptAt
  }
  PROCESSED_EVENTS {
    string Consumer PK
    guid EventId PK
  }
```

The moderation MVP uses a typed logical course target and a valid FK under F02. User reporting is future scope. AuditLog uses a polymorphic target. Outbox dedup uses the event ID and independent retention. The AI consent/quota relations describe future approved purposes only. [Rollout policy](policies-rollout.md)

## 7. Conditional policy extensions (not part of base migration)

```mermaid
erDiagram
  COURSES ||--o{ LOGICAL_SECTIONS : identifies
  LOGICAL_SECTIONS ||--o{ SECTIONS : snapshots
  COURSE_VERSIONS ||--o{ VERSION_ACCESS_BLOCKS : distribution_guard
  SESSIONS ||--o{ REQUIRED_BLOCK_ACKNOWLEDGMENTS : freezes
  CONTENT_BLOCKS ||--o{ REQUIRED_BLOCK_ACKNOWLEDGMENTS : acknowledged
  ANSWER_SUBMISSIONS o|--o| SESSION_ACTIVITIES : selected_attempt
```

AcceptedSubmissionId/latest attempt is approved and belongs to M3; acknowledgment and emergency access still conditional; stable logical section supports approved XP but mapping policy remains pending. Physical keys in dictionary sections D and K.

## 8. Teacher partnership and course scope (role/ownership approved; form and review details proposed)

```mermaid
erDiagram
  LEARNER_ACCOUNT ||--o{ TEACHER_APPLICATIONS : applies
  LEARNER_ACCOUNT ||--o| TEACHER_PROFILES : applicant_link
  TEACHER_ACCOUNT ||--o| TEACHER_PROFILES : partner_profile
  TEACHER_APPLICATIONS ||--o| TEACHER_PROFILES : approved_from
  TEACHER_PROFILES ||--o{ TEACHER_ACTIVATION_GRANTS : activates
  LEARNER_ACCOUNT ||--o{ NOTIFICATIONS : receives
  TEACHER_APPLICATIONS o|--o{ NOTIFICATIONS : decision
  TEACHER_ACCOUNT ||--o{ COURSES : owns
  TEACHER_ACCOUNT ||--o{ COURSE_TEACHERS : assigned_teacher
  COURSES ||--o{ COURSE_TEACHERS : scoped_scoring
```

Teacher is a distinct role and separate login account (approved partnership review). Admin assigns Teacher; Teachers may own courses. Separate login, Admin decision, form fields, reapply and notification approved; physical activation design proposed, review criteria and exact grants pending; see dictionary M. Course/lesson threshold and session effective threshold pin approved.

LearnerAccount and TeacherAccount in section 8 are two rows of dbo.AspNetUsers, not separate user tables; distinct IDs, credentials and workspace scope. Profile binds applicant to approved application and issued account. Pending activation prohibits login; notification has no password or bearer secret. Original Learner remains active with original role/history (approved). Teacher uses unique system-generated username and self-set password at activation (approved); recovery details pending.

## 9. Phase 2 domain và schema impact

Bảng mô tả conceptual boundaries và điều kiện tạo schema. Existing aggregates và history theo version tiếp tục là nguồn dữ liệu chính. EF CLI sinh một model snapshot trên candidate đã phối hợp. [Migration ownership](../../delivery/integration-dependencies.md#phase-2-migration-ordering) · [API gap inventory](../api-contract.md#phase-2-api-gap-inventory)

| Gap | Reuse / conceptual additions | Integrity và privacy | Upgrade/rollback |
|---|---|---|---|
| Shell, module catalogue, Grammar | Reuse Course → CourseVersion → Section → Lesson → ContentBlock → Exercise. Thêm projection theo Level/Topic/module, Grammar là authored Instruction/ACK + exercise. | Published version/entitlement checked. Legacy lesson IDs/pins giữ nguyên, one evaluator. | Có thể bắt đầu projection, không thêm schema khi metadata đủ. Migrate typed tags chỉ khi cổng mở. |
| Learning Path | LearningPath 1:N CurriculumVersion, version 1:N Chapter, Chapter 1:N Item, Item typed published reference. Optional LearnerPathEnrollment pins version. PathProgress projection. | Stable logical key có provenance, same lesson facts across entry points. Validate typed FKs/version and current visibility. | New structures sau D03, no invented mapping. Preserve enrollment history when disabling reads/writes. |
| Daily Plan, Goal | Reuse LearningProfile/DailyGoal, pending sessions và due SRS. Proposed DailyPlan(Learner,study day,zone,algorithm version,revision) 1:N Task(stable key,scope,estimate,state projection). | Unique per Learner/study day, facts source completion, daily data own. | D04 before migration, regenerate pending idempotently, no historical plan or XP backfill. |
| Interaction settings | Current Session/ActivitySnapshot and LearningMode pinned. Candidate capability and interaction/difficulty versioned snapshot fields. | Preserve Test scoring, schema/evaluator pin, validate unsupported combos before mutation. | Coordinate #45/#39/#27 as one owner. Safe legacy default or explicit restart if old record insufficient. No rewriting migrated snapshot. |
| VocabularyCollections | Reuse canonical VocabularyEntry sense and LearnerVocabulary, ReviewLog. Resource metadata projection first. When curated hierarchy needed, Collection 1:N Group and Group N:M sense via membership/order. | Group membership and bank state independent. Unique bank(Learner,sense) and one SRS schedule. | #48 owner, #50 projection/rights delta and #33 ReviewLogs once. Backfill from approved source evidence, no auto-add. |
| Teacher public profile | Active Teacher 1:N profile versions and 0:1 approved published version, private application/account link separate. | Public allowlist and hide/suspend immediate, review/audit with version and scope. | TG-01 after T01 and account gates, no copy of private application into public. |
| Offering and Learning Relationship | logical Course 1:N Offering, Teacher 1:N Offering, Enrollment 1:N historical Relationship and 0:1 active. Keep Enrollment pinned CourseVersion. | Atomic capacity, unique active, expected version, consent version, activation/cutoff and audit. | TG-02 after T02–06. Prior self-learning data remains private, create only with real confirm provenance. Rollback via feature boundary/roll-forward, preserve history. |
| Scoped Teacher progress and cohort | Two read projections, individual from matching committed session facts and current active relationship, aggregate UC-25 from sealed cohort. | Deny before-activation and foreign reads, min cohort and no answer/raw ID in projection. | No extra progress source until query evaluation requires it. Never backfill private history as guided. |
| Teacher Assignment | Relationship 1:N Assignment, authorized published lesson ref and optional result fact link. | Idempotent command/notification, no XP duplicates, result from shared engine, revoke scope. | ADR-0007/D02 after TG-01–03. No backfill of jobs not previously assigned. |
| Assessment | Assessment purpose 1:N version and versioned question bank, Learner attempts/results separate from lesson state. | Retake/threshold/CEFR transition D08, immutable results and answer secrecy. | Versioned templates only after policy. Old CEFR history stays intact. |
| Media, IPA and Reading | Reuse authored blocks and MediaAsset with rights/quarantine, optional attribution, cue/sense refs and accent taxonomy. | License by asset, all public playback verifies publication/rights, private recording deferred. | #24/#47 owner, no raw content imports. Source quarantined => unavailable while retaining evidence/history. |
| Social and notifications | Separate Social relations/visibility projections after D12. Notifications on approved Partnership/relationship events, outbox if durable delivery needed. | Opaque alias, scope first, consent withdrawal, per-event idempotency, no cascades across linked accounts. | Never infer friends, public identity, preferences or consent from source rows. Keep prod blocked pending G02. |
| Legal and privacy | Approved notice version and optional acceptance/verified request records. | Audit minimal and separate legal hold/backup, no automatic purge, no synthetic consent. | D16 before runtime data obligations, documented restore. |

[Target model boundaries](../../domain/model.md) · [Physical data dictionary](dictionary.md) · [Policy rollout](policies-rollout.md)
